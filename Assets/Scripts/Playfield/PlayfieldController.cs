using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using DorfGen.Cards;
using DorfGen.Core;
using DorfGen.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Verbindet den Spielfeld-Zustand mit der Anzeige: legt per Klick Karten der
    /// im Panel gewaehlten Art an, entfernt sie per Rechtsklick wieder, markiert,
    /// wo als Naechstes angelegt werden darf, und hebt die Zelle unter der Maus
    /// hervor. Die Regeln selbst stehen in <see cref="PlayfieldState"/>.
    /// </summary>
    /// <remarks>
    /// Das Spielfeld beginnt leer: Die erste Karte darf ueberall liegen, wie im GDD
    /// vorgesehen. Eine feste Startkarte gibt es nicht mehr.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayfieldController : MonoBehaviour
    {
        [Header("Spielfeld")]
        [SerializeField] Tilemap tiles;
        [SerializeField] Tilemap freeCells;
        [SerializeField] Tilemap hover;

        [Header("Karten")]
        [SerializeField] CardGenerator cards;
        [SerializeField] CardPanel panel;

        [Header("Markierungen")]
        [SerializeField] TileBase freeCellTile;

        [Tooltip("Liegt ueber einer gesetzten Karte, solange die Maus darauf zeigt.")]
        [SerializeField] TileBase hoverTile;

        [Tooltip("Vorschau auf einem freien Feld - und Platzhalter, solange eine Karte noch laedt.")]
        [SerializeField] TileBase previewTile;

        [Tooltip("Vorlage fuer den Ladekreis auf einer Wabe, deren Karte gerade entsteht.")]
        [SerializeField] LoadingSpinner spinnerTemplate;

        [Header("Entfernen")]
        [Tooltip("So weit (in Bildschirmpixeln) darf sich die Maus zwischen Druecken und Loslassen " +
                 "der rechten Taste bewegen, damit es als Klick zaehlt. Weiter gezogen verschiebt " +
                 "die rechte Taste nur das Spielfeld.")]
        [SerializeField, Min(0f)] float removeClickTolerance = 6f;

        [Header("Server")]
        [Tooltip("So oft (in Sekunden) fragt das Spiel nach, ob der Server des gewaehlten Modells " +
                 "antwortet und welche Kartenarten er kann. So kommt ein Server an, der erst nach " +
                 "der Szene startet oder mit einem anderen Lauf neu gestartet wird.")]
        [SerializeField, Min(1f)] float serverCheckInterval = 3f;

        [Header("Speichern und Laden")]
        [Tooltip("Ihre Ansicht wird mitgespeichert und beim Laden wiederhergestellt.")]
        [SerializeField] PlayfieldCamera view;

        [Tooltip("So lange (in Sekunden) legt ein Klick nach dem Datei-Dialog keine Karte. Sonst " +
                 "koennte der Doppelklick auf die Datei zugleich eine Karte setzen.")]
        [SerializeField, Min(0f)] float clickLockAfterDialog = 0.3f;

        PlayfieldState state;
        float clicksLockedUntil;

        // Ein im Hauptmenue geladenes Spielfeld meldet sich in der Statuszeile. Die
        // erste Serverpruefung ueberschreibt das nicht, Schalter und Lampe zeigen ihr
        // Ergebnis trotzdem.
        bool keepStatusOnce;
        Camera cam;
        Vector3Int? hoveredCell;
        TileBase hoveredTile;
        Vector2? rightPressPosition;

        /// <summary>Eine Karte, die gerade entsteht: zum Abbrechen und mit ihrem Ladekreis.</summary>
        sealed class PendingCard
        {
            public readonly CancellationTokenSource Cancel;
            public readonly LoadingSpinner Spinner;

            public PendingCard(CancellationTokenSource cancel, LoadingSpinner spinner)
            {
                Cancel = cancel;
                Spinner = spinner;
            }

            public void Abort()
            {
                Cancel.Cancel();
                HideSpinner();
            }

            public void HideSpinner()
            {
                if (Spinner != null)
                    UnityEngine.Object.Destroy(Spinner.gameObject);
            }
        }

        // Laufende Ladevorgaenge je Zelle. Entfernen und Zuruecksetzen brechen sie ab,
        // sonst setzte eine fertig geladene Karte das Feld spaeter wieder.
        readonly Dictionary<Vector3Int, PendingCard> loading = new();

        // Laufende Pruefung nach einem Modellwechsel, ob der Server des Modells antwortet.
        CancellationTokenSource serverCheck;

        // Was die letzte Pruefung ergab, und wie oft der Server seitdem nicht antwortete.
        LiveServerStatus lastServer;
        int missedServerChecks;

        // Seit dem letzten Modellwechsel von Hand umgelegt? Dann stellt die Pruefung
        // den Schalter nicht mehr, meldet aber weiter, welche Kartenarten live gehen.
        bool sourceSetByUser;

        void Start()
        {
            if (tiles == null || freeCells == null || hover == null ||
                cards == null || panel == null ||
                freeCellTile == null || hoverTile == null || previewTile == null)
            {
                Debug.LogError("[DorfGen] Dem Spielfeld fehlen Referenzen. " +
                               "Bitte 'DorfGen > Szenen neu aufbauen' ausfuehren.", this);
                enabled = false;
                return;
            }

            cam = Camera.main;

            // Auch eine Szene, die noch mit Startkarte gebaut wurde, beginnt leer.
            ShowPlayfield(Array.Empty<(Vector3Int, Tile)>());

            // "Spielfeld laden" im Hauptmenue: Die Datei ist dort schon gelesen.
            if (PendingPlayfield.TryTake(out var loaded, out string fileName))
            {
                ShowLoaded(loaded, fileName);
                keepStatusOnce = true;
                LockClicksAfterDialog();
            }

            panel.ModelChanged += OnModelChanged;
            panel.SourceChangedByUser += OnSourceChangedByUser;
            _ = FollowServerAsync(panel.SelectedModel);
            _ = WatchServerAsync();

            Debug.Log("[DorfGen] Spielfeld erstellt.");
        }

        void OnDestroy()
        {
            if (panel == null)
                return;

            panel.ModelChanged -= OnModelChanged;
            panel.SourceChangedByUser -= OnSourceChangedByUser;
        }

        void OnDisable()
        {
            // Beim Pausieren soll keine Markierung unter der Maus stehen bleiben,
            // und ein Rechtsklick ueber die Pause hinweg zaehlt nicht.
            if (hover != null && state != null)
                UpdateHover(null);
            rightPressPosition = null;
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (state == null || mouse == null)
                return;

            var cell = CellUnderPointer(mouse);
            UpdateHover(cell);

            if (cell.HasValue && mouse.leftButton.wasPressedThisFrame && state.CanPlace(cell.Value) &&
                Time.realtimeSinceStartup >= clicksLockedUntil)
            {
                // Kann der Server die Kartenart nicht, kommt die Karte vorgeneriert -
                // das Panel kuendigt es an der Kartenart mit "nur vorgeneriert" an.
                var type = panel.SelectedType;
                var source = panel.IsLive(type) ? CardSourceMode.Live : CardSourceMode.Pregenerated;

                // Die erste Karte hat keine Nachbarn. Jede weitere grenzt an mindestens eine.
                var neighbors = source == CardSourceMode.Live && panel.UseNeighbors && state.Count > 0
                    ? NeighborImages(cell.Value)
                    : null;
                _ = PlaceCardAsync(cell.Value, type, panel.SelectedModel, source, neighbors);
            }

            HandleRemoveClick(mouse, cell);
        }

        /// <summary>Zelle unter dem Mauszeiger, oder null, solange er ueber der UI liegt.</summary>
        Vector3Int? CellUnderPointer(Mouse mouse)
        {
            // Ueber der UI (Panel, Beenden-Button) gehoert die Maus nicht dem Spielfeld.
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return null;

            Vector3 world = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            world.z = 0f;

            return tiles.WorldToCell(world);
        }

        /// <summary>
        /// Hebt eine gesetzte Karte hervor bzw. zeigt auf einem freien Feld die
        /// Vorschau. Ueber leerem Hintergrund bleibt alles unmarkiert.
        /// </summary>
        void UpdateHover(Vector3Int? cell)
        {
            TileBase tile = null;
            if (cell.HasValue)
            {
                if (state.IsOccupied(cell.Value))
                    tile = hoverTile;
                else if (state.CanPlace(cell.Value))
                    tile = previewTile;
            }

            // Nur bei Aenderungen anfassen, sonst baut die Tilemap jeden Frame neu.
            if (cell == hoveredCell && tile == hoveredTile)
                return;

            if (hoveredCell.HasValue)
                hover.SetTile(hoveredCell.Value, null);
            if (tile != null)
                hover.SetTile(cell.Value, tile);

            hoveredCell = cell;
            hoveredTile = tile;
        }

        /// <summary>
        /// Ersetzt alles auf dem Spielfeld durch diese Karten, leer zu Beginn und nach
        /// dem Zuruecksetzen. Laufende Ladevorgaenge bricht <see cref="ClearCards"/> ab.
        /// </summary>
        void ShowPlayfield(IReadOnlyCollection<(Vector3Int Cell, Tile Tile)> layout)
        {
            tiles.ClearAllTiles();
            hover.ClearAllTiles();
            hoveredCell = null;
            hoveredTile = null;

            foreach (var (cell, tile) in layout)
                tiles.SetTile(cell, tile);

            state = new PlayfieldState(layout.Select(card => card.Cell));
            RefreshFreeCells();
        }

        /// <summary>Bricht laufende Ladevorgaenge ab und gibt alle gelegten Karten frei.</summary>
        void ClearCards()
        {
            foreach (var pending in loading.Values)
                pending.Abort();
            loading.Clear();

            foreach (var cell in OccupiedCells().ToList())
                cards.Release(tiles.GetTile(cell));
        }

        IEnumerable<Vector3Int> OccupiedCells()
        {
            foreach (var cell in tiles.cellBounds.allPositionsWithin)
            {
                if (tiles.HasTile(cell))
                    yield return cell;
            }
        }

        /// <param name="neighbors">
        /// Bilder der angrenzenden Karten fuer das LoRA, oder null, wenn der Schalter
        /// "An Nachbarn anpassen" nicht wirkt. Leer heisst: Schalter an, aber daneben
        /// liegt noch keine fertige Karte.
        /// </param>
        async Awaitable PlaceCardAsync(Vector3Int cell, CardType type, CardModel model, CardSourceMode source,
            IReadOnlyDictionary<HexDirection, byte[]> neighbors)
        {
            // Sofort reservieren: Waehrend die Karte laedt, ist das Feld belegt
            // und zaehlt schon als Nachbar fuer die naechste Karte.
            state.Place(cell);
            tiles.SetTile(cell, previewTile);
            RefreshFreeCells();

            panel.ShowStatus(source == CardSourceMode.Live
                ? neighbors is { Count: > 0 }
                    ? $"{type}-Karte wird mit {model.Label()} passend zu {NeighborCount(neighbors.Count, true)} generiert ..."
                    : $"{type}-Karte wird mit {model.Label()} generiert ..."
                : panel.SelectedSource == CardSourceMode.Live
                    ? $"{type} gibt es live noch nicht, die Karte kommt vorgeneriert ..."
                    : $"{type}-Karte von {model.Label()} wird geladen ...");

            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            var pending = new PendingCard(cancel, ShowSpinner(cell));
            loading[cell] = pending;

            try
            {
                var (tile, used) = await cards.CreateTileAsync(type, model, source, neighbors, cancel.Token);

                // Kam das Entfernen genau zwischen Fertigstellung und dieser Zeile,
                // die Karte nicht mehr setzen, sondern gleich freigeben.
                if (cancel.IsCancellationRequested)
                {
                    cards.Release(tile);
                    return;
                }

                tiles.SetTile(cell, tile);
                panel.ShowStatus(DescribeNeighbors(type, model, neighbors, used));
            }
            catch (OperationCanceledException)
            {
                // Szene verlassen, Karte entfernt oder Spielfeld zurueckgesetzt -
                // das Feld ist schon aufgeraeumt.
            }
            catch (Exception e)
            {
                state.Remove(cell);
                tiles.SetTile(cell, null);
                RefreshFreeCells();

                string reason = e is CardSourceException ? e.Message : "Karte konnte nicht erzeugt werden.";
                string message = $"{model.Label()}: {reason}";
                panel.ShowStatus(message);
                Debug.LogWarning($"[DorfGen] {message}\n{e}", this);
            }
            finally
            {
                // Nur den eigenen Eintrag austragen - auf derselben Zelle kann
                // inzwischen schon eine neue Karte laden.
                if (loading.TryGetValue(cell, out var current) && current == pending)
                    loading.Remove(cell);
                pending.HideSpinner();
            }
        }

        /// <summary>
        /// Bilder der fertigen Karten rund um die Zelle, je Richtung. Karten, die noch
        /// laden, haben kein Bild und fehlen.
        /// </summary>
        Dictionary<HexDirection, byte[]> NeighborImages(Vector3Int cell)
        {
            var images = new Dictionary<HexDirection, byte[]>();
            foreach (HexDirection direction in Enum.GetValues(typeof(HexDirection)))
            {
                var tile = tiles.GetTile(PlayfieldState.Neighbor(cell, direction));
                if (cards.TryGetCard(tile, out var card))
                    images[direction] = card.Image;
            }

            return images;
        }

        /// <summary>Statuszeile nach dem Legen: leer, ausser es ging um Nachbarn.</summary>
        static string DescribeNeighbors(CardType type, CardModel model,
            IReadOnlyDictionary<HexDirection, byte[]> sent, NeighborUse used)
        {
            if (sent == null)
                return string.Empty;
            if (sent.Count == 0)
                return $"{type}-Karte nicht angepasst: Die Karten daneben laden noch.";
            if (used.Inpainted)
                return $"{type}-Karte an {NeighborCount(used.Count, false)} angepasst.";
            if (used.Ignored)
                return $"{model.Label()}: Der Server hat die Nachbarn nicht genutzt.";

            return string.Empty;
        }

        /// <summary>"einem Nachbarn" bzw. "einen Nachbarn", sonst "3 Nachbarn".</summary>
        static string NeighborCount(int count, bool dative) =>
            count == 1 ? (dative ? "einem Nachbarn" : "einen Nachbarn") : $"{count} Nachbarn";

        LoadingSpinner ShowSpinner(Vector3Int cell)
        {
            if (spinnerTemplate == null)
                return null;

            var spinner = Instantiate(spinnerTemplate, tiles.GetCellCenterWorld(cell), Quaternion.identity,
                spinnerTemplate.transform.parent);
            spinner.name = $"Ladekreis_{cell.x}_{cell.y}";
            spinner.gameObject.SetActive(true);
            return spinner;
        }

        /// <summary>
        /// Rechtsklick entfernt die Karte unter der Maus. Mit gedrueckter rechter
        /// Taste gezogen verschiebt <see cref="PlayfieldCamera"/> dagegen das
        /// Spielfeld - deshalb zaehlt nur, was sich zwischen Druecken und Loslassen
        /// kaum bewegt hat.
        /// </summary>
        void HandleRemoveClick(Mouse mouse, Vector3Int? cell)
        {
            Vector2 pointer = mouse.position.ReadValue();

            // Ueber dem Panel gedrueckt (cell == null) entfernt nichts.
            if (mouse.rightButton.wasPressedThisFrame)
                rightPressPosition = cell.HasValue ? pointer : null;

            if (!mouse.rightButton.wasReleasedThisFrame || !rightPressPosition.HasValue)
                return;

            bool isClick = Vector2.Distance(pointer, rightPressPosition.Value) <= removeClickTolerance;
            rightPressPosition = null;

            if (isClick && cell.HasValue && state.IsOccupied(cell.Value))
                RemoveCard(cell.Value);
        }

        void RemoveCard(Vector3Int cell)
        {
            if (loading.Remove(cell, out var pending))
                pending.Abort();

            var tile = tiles.GetTile(cell);
            tiles.SetTile(cell, null);
            cards.Release(tile);

            state.Remove(cell);
            RefreshFreeCells();

            panel.ShowStatus(state.Count == 0
                ? "Spielfeld leer: Die erste Karte darf ueberall liegen."
                : string.Empty);
        }

        /// <summary>
        /// Raeumt das Spielfeld ganz ab: bricht laufende Ladevorgaenge ab und gibt
        /// alle gelegten Karten frei. Die Auswahl im Panel bleibt, wie sie ist. Die
        /// Ansicht setzt <see cref="PlayfieldCamera"/> zurueck, beide haengen am
        /// selben Button.
        /// </summary>
        public void ResetPlayfield()
        {
            ClearCards();
            ShowPlayfield(Array.Empty<(Vector3Int, Tile)>());
            panel.ShowStatus("Spielfeld geleert: Die erste Karte darf ueberall liegen.");
        }

        /// <summary>
        /// Button "Speichern": fragt nach der Datei und schreibt alle fertigen Karten
        /// samt Bild und die Ansicht hinein (<see cref="PlayfieldFile"/>).
        /// </summary>
        public void SavePlayfield()
        {
            if (FinishedCards().Count == 0)
            {
                panel.ShowStatus("Nichts zu speichern: Es liegt noch keine fertige Karte.");
                return;
            }

            if (!CheckFileDialog())
                return;

            string path = PlayfieldFile.AskSavePath();
            LockClicksAfterDialog();

            if (path != null)
                SaveTo(path);
        }

        /// <summary>Schreibt das Spielfeld ohne Dialog in diese Datei.</summary>
        public void SaveTo(string path)
        {
            var finished = FinishedCards();
            try
            {
                PlayfieldFile.Write(path, finished, view != null ? view.Center : Vector2.zero,
                    view != null ? view.Size : 0f);
            }
            catch (PlayfieldFileException e)
            {
                ReportFileError(e);
                return;
            }

            string message = $"Gespeichert: {Path.GetFileName(path)} mit {CardCount(finished.Count)}.";
            if (loading.Count > 0)
                message += loading.Count == 1
                    ? " Eine Karte laedt noch und fehlt darin."
                    : $" {loading.Count} Karten laden noch und fehlen darin.";
            panel.ShowStatus(message);
        }

        /// <summary>
        /// Button "Laden": fragt nach der Datei und ersetzt das Spielfeld durch ihren
        /// Inhalt. Die Auswahl im Panel bleibt, die Ansicht kommt aus der Datei.
        /// </summary>
        public void LoadPlayfield()
        {
            if (!CheckFileDialog())
                return;

            string path = PlayfieldFile.AskOpenPath();
            LockClicksAfterDialog();

            if (path != null)
                LoadFrom(path);
        }

        /// <summary>Laedt das Spielfeld ohne Dialog aus dieser Datei.</summary>
        public void LoadFrom(string path)
        {
            PlayfieldFile.Content content;
            try
            {
                content = PlayfieldFile.Read(path);
            }
            catch (PlayfieldFileException e)
            {
                ReportFileError(e);
                return;
            }

            ShowLoaded(content, Path.GetFileName(path));
        }

        /// <summary>
        /// Legt die Karten eines gelesenen Spielfelds aus, aus dem Panel oder dem
        /// Hauptmenue (<see cref="PendingPlayfield"/>).
        /// </summary>
        void ShowLoaded(PlayfieldFile.Content content, string fileName)
        {
            // Erst die neuen Karten bauen, dann das alte Spielfeld abraeumen: Taugt
            // keine Karte der Datei, bleibt das alte stehen.
            var layout = new List<(Vector3Int Cell, Tile Tile)>();
            int unusable = content.Skipped;
            foreach (var entry in content.Cards)
            {
                try
                {
                    layout.Add((entry.Cell, cards.CreateTile(entry.Card)));
                }
                catch (CardSourceException)
                {
                    unusable++;
                }
            }

            if (layout.Count == 0)
            {
                panel.ShowStatus($"Laden fehlgeschlagen: In {fileName} ist keine Karte brauchbar.");
                return;
            }

            ClearCards();
            ShowPlayfield(layout);
            if (content.HasView && view != null)
                view.ShowView(content.ViewCenter, content.ViewSize);

            string message = $"Geladen: {fileName} mit {CardCount(layout.Count)}.";
            if (unusable > 0)
                message += unusable == 1
                    ? " Eine Karte war unbrauchbar und fehlt."
                    : $" {unusable} Karten waren unbrauchbar und fehlen.";
            panel.ShowStatus(message);
        }

        /// <summary>Fertige Karten mit Bild. Karten, die noch laden, fehlen.</summary>
        List<PlayfieldFile.Entry> FinishedCards()
        {
            var finished = new List<PlayfieldFile.Entry>();
            foreach (var cell in OccupiedCells())
            {
                if (cards.TryGetCard(tiles.GetTile(cell), out var card))
                    finished.Add(new PlayfieldFile.Entry(cell, card));
            }

            return finished;
        }

        bool CheckFileDialog()
        {
            if (FileDialog.Supported)
                return true;

            panel.ShowStatus("Speichern und Laden gibt es nur unter Windows.");
            return false;
        }

        void LockClicksAfterDialog()
        {
            clicksLockedUntil = Time.realtimeSinceStartup + clickLockAfterDialog;
        }

        void ReportFileError(PlayfieldFileException e)
        {
            panel.ShowStatus(e.Message);
            Debug.LogWarning($"[DorfGen] {e.Message}\n{e.InnerException}", this);
        }

        /// <summary>Nach "mit": "einer Karte", sonst "3 Karten".</summary>
        static string CardCount(int count) => count == 1 ? "einer Karte" : $"{count} Karten";

        void OnModelChanged(CardModel model)
        {
            // Wer das Modell wechselt, will dessen Server sehen, nicht mehr die Lade-Meldung.
            keepStatusOnce = false;
            _ = FollowServerAsync(model);
        }

        void OnSourceChangedByUser()
        {
            // Die Wahl von Hand gilt bis zum naechsten Modellwechsel.
            sourceSetByUser = true;
        }

        /// <summary>
        /// Stellt den Schalter "Live-Generierung" an, wenn der Server des Modells
        /// antwortet, sonst aus. Laeuft beim Start und bei jedem Modellwechsel.
        /// </summary>
        async Awaitable FollowServerAsync(CardModel model)
        {
            serverCheck?.Cancel();
            using var check = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            serverCheck = check;
            sourceSetByUser = false;

            // Was der Server des vorigen Modells konnte, gilt fuer dieses nicht.
            panel.SetLiveServer(default);

            try
            {
                var server = await cards.ProbeLiveAsync(model, check.Token);

                // Inzwischen schon das naechste Modell gewaehlt.
                if (check.IsCancellationRequested)
                    return;

                ApplyServer(model, server);
            }
            catch (OperationCanceledException)
            {
                // Abgeloest durch einen neueren Check oder die Szene wird verlassen.
            }
            finally
            {
                if (serverCheck == check)
                    serverCheck = null;
            }
        }

        /// <summary>
        /// Fragt alle paar Sekunden nach, ob der Server des gewaehlten Modells antwortet
        /// und welche Kartenarten er kann. Ohne das bliebe der Stand vom Start oder vom
        /// letzten Modellwechsel stehen: Ein spaeter gestarteter Server bliebe aus, und
        /// nach dem Neustart mit einem Lauf, der Haus kennt, stuende unter Haus weiter
        /// "nur vorgeneriert". Gemeldet wird nur, was sich aendert.
        /// </summary>
        async Awaitable WatchServerAsync()
        {
            var token = destroyCancellationToken;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Awaitable.WaitForSecondsAsync(serverCheckInterval, token);

                    // Nach einem Modellwechsel prueft FollowServerAsync. Und solange Karten
                    // laden, nicht dazwischenfragen: Ein Server, der gerade rechnet, kann die
                    // kurze Frist der Pruefung verpassen und schiene dann weg.
                    if (serverCheck != null || loading.Count > 0)
                        continue;

                    var model = panel.SelectedModel;
                    var server = await cards.ProbeLiveAsync(model, token);
                    if (serverCheck != null || model != panel.SelectedModel)
                        continue;

                    if (server.Reachable)
                    {
                        missedServerChecks = 0;
                    }
                    else if (lastServer.Reachable && ++missedServerChecks < 2)
                    {
                        // Einmal keine Antwort reicht nicht, um Live abzuschalten.
                        continue;
                    }

                    if (!server.SameAs(lastServer))
                        ApplyServer(model, server);
                }
            }
            catch (OperationCanceledException)
            {
                // Szene wird verlassen.
            }
        }

        /// <summary>
        /// Uebernimmt das Ergebnis einer Pruefung: Kennzeichnung der Kartenarten, den
        /// Schalter (solange ihn niemand von Hand umgelegt hat) und die Statuszeile.
        /// </summary>
        void ApplyServer(CardModel model, LiveServerStatus server)
        {
            lastServer = server;
            missedServerChecks = 0;

            panel.SetLiveServer(server);
            if (!sourceSetByUser)
                panel.SetSource(server.Reachable ? CardSourceMode.Live : CardSourceMode.Pregenerated);

            if (keepStatusOnce)
                keepStatusOnce = false;
            else
                panel.ShowStatus(DescribeServer(model, server, panel.SelectedSource));
        }

        static string DescribeServer(CardModel model, LiveServerStatus server, CardSourceMode source)
        {
            if (!server.Reachable)
                return source == CardSourceMode.Live
                    ? $"{model.Label()}: kein Server erreichbar."
                    : $"{model.Label()}: kein Server, Karten kommen aus dem Ordner.";

            if (source != CardSourceMode.Live)
                return $"{model.Label()}: Server erreichbar, Live-Generierung ist aus.";

            var missing = Enum.GetValues(typeof(CardType)).Cast<CardType>()
                .Where(type => !server.Offers(type))
                .ToList();

            return missing.Count == 0
                ? $"{model.Label()}: Server erreichbar, Karten kommen live."
                : $"{model.Label()}: Server erreichbar, Karten kommen live. " +
                  $"Nur vorgeneriert: {string.Join(", ", missing)}.";
        }

        void RefreshFreeCells()
        {
            freeCells.ClearAllTiles();
            foreach (var cell in state.FreeCells())
                freeCells.SetTile(cell, freeCellTile);
        }
    }
}
