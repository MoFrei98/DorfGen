using System.Collections.Generic;
using System.IO;
using System.Threading;
using DorfGen.Playfield;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DorfGen.Cards
{
    /// <summary>
    /// Macht aus den Bildern der Kartenquellen Tiles fuers Spielfeld. Aus jedem
    /// Bild wird unabhaengig von seiner Aufloesung die groesste Wabe geschnitten,
    /// die hineinpasst - Python muss nur das Bild liefern, Unity-Importeinstellungen
    /// spielen keine Rolle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CardGenerator : MonoBehaviour
    {
        /// <summary>Dreiecksfaecher ueber die sechs Ecken aus <see cref="HexGeometry.Corners"/>.</summary>
        static readonly ushort[] HexTriangles = { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };

        [Tooltip("Kartenordner, Server-Adressen und Zeitlimit. Liegt als Asset ausserhalb " +
                 "der Szene, damit die Einstellungen den Neuaufbau der Szene ueberstehen.")]
        [SerializeField] CardSourceSettings settings;

        readonly Dictionary<CardModel, ICardSource> pregenerated = new();
        readonly Dictionary<CardModel, HttpCardSource> live = new();

        // Zur Laufzeit erzeugte Objekte gehoeren sonst niemandem. Entfernte Karten
        // gibt Release frei, alle uebrigen das Verlassen der Szene.
        readonly HashSet<Object> created = new();

        // Das Bild, aus dem eine Karte entstand, und woher sie kam - fuer die Nachbarn
        // an card-server und fuers Speichern. Die Textur selbst ist nach dem Laden nicht
        // mehr lesbar, und so bekommt der Server genau die Bytes zurueck, die er
        // geliefert hat.
        readonly Dictionary<Tile, CardInfo> infos = new();

        public string PregeneratedPath => Path.IsPathRooted(settings.PregeneratedFolder)
            ? settings.PregeneratedFolder
            : Path.Combine(Application.streamingAssetsPath, settings.PregeneratedFolder);

        void Awake()
        {
            if (settings == null)
            {
                Debug.LogWarning("[DorfGen] Der Kartenquelle fehlt ihr Einstellungs-Asset, es gelten die " +
                                 "Standardwerte. Bitte 'DorfGen > Szenen neu aufbauen' ausfuehren.", this);
                settings = ScriptableObject.CreateInstance<CardSourceSettings>();
                created.Add(settings);
            }

            foreach (CardModel model in System.Enum.GetValues(typeof(CardModel)))
            {
                pregenerated[model] = new FolderCardSource(Path.Combine(PregeneratedPath, model.Id()));
                live[model] = new HttpCardSource(settings.Endpoint(model), settings.LiveTimeoutSeconds, model);
            }
        }

        /// <summary>
        /// Antwortet der Server dieses Modells, und welche Kartenarten kann er? Fuer den
        /// Schalter "Live-Generierung" und die Kennzeichnung der Kartenarten im Panel.
        /// </summary>
        public Awaitable<LiveServerStatus> ProbeLiveAsync(CardModel model, CancellationToken cancellationToken)
        {
            return live[model].ProbeAsync(cancellationToken);
        }

        /// <summary>
        /// Laedt eine Karte und macht daraus ein Tile. <paramref name="neighbors"/> gehen
        /// nur bei Live mit, je Richtung das Bild der angrenzenden Karte (siehe
        /// <see cref="TryGetCard"/>); vorgeneriert spielen sie keine Rolle.
        /// </summary>
        /// <exception cref="CardSourceException">Wenn die Quelle kein gueltiges Bild liefert.</exception>
        public async Awaitable<(TileBase Tile, NeighborUse Neighbors)> CreateTileAsync(CardType type,
            CardModel model, CardSourceMode source, IReadOnlyDictionary<HexDirection, byte[]> neighbors,
            CancellationToken cancellationToken)
        {
            byte[] image;
            var neighborUse = NeighborUse.NotSent;

            if (source == CardSourceMode.Live)
                (image, neighborUse) = await live[model].GenerateAsync(type, neighbors, cancellationToken);
            else
                image = await pregenerated[model].LoadAsync(type, cancellationToken);

            // Wurde die Karte waehrend des Ladens entfernt oder die Szene verlassen,
            // keine Objekte mehr anlegen.
            cancellationToken.ThrowIfCancellationRequested();

            return (CreateTile(new CardInfo(image, type, model, source)), neighborUse);
        }

        /// <summary>
        /// Macht aus einem vorhandenen Bild ein Tile, etwa aus einem gespeicherten Spielfeld.
        /// </summary>
        /// <exception cref="CardSourceException">Wenn das Bild kein gueltiges PNG oder JPG ist.</exception>
        public Tile CreateTile(CardInfo info)
        {
            string tileName = $"Karte_{info.Model}_{info.Type}";
            var sprite = CreateSprite(info.Image, tileName);

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = tileName;
            tile.sprite = sprite;
            created.Add(tile);
            infos[tile] = info;

            return tile;
        }

        /// <summary>
        /// Bild und Herkunft dieser Karte. Nein fuer Kacheln, die nicht von hier
        /// stammen, etwa den Platzhalter einer Karte, die noch laedt.
        /// </summary>
        public bool TryGetCard(TileBase tileBase, out CardInfo info)
        {
            info = default;
            return tileBase is Tile tile && infos.TryGetValue(tile, out info);
        }

        /// <summary>
        /// Gibt eine entfernte Karte samt Sprite und Textur frei. Sonst blieben
        /// entfernte Karten bis zum Verlassen der Szene im Grafikspeicher, bei 512 px
        /// rund 1,4 MB je Karte. Kacheln, die nicht von hier stammen - etwa der
        /// Platzhalter einer Karte, die noch laedt -, bleiben unangetastet.
        /// </summary>
        public void Release(TileBase tileBase)
        {
            if (tileBase is not Tile tile || !created.Remove(tile))
                return;

            infos.Remove(tile);
            var sprite = tile.sprite;
            if (sprite != null)
            {
                var texture = sprite.texture;
                created.Remove(sprite);
                Destroy(sprite);

                if (texture != null)
                {
                    created.Remove(texture);
                    Destroy(texture);
                }
            }

            Destroy(tile);
        }

        Sprite CreateSprite(byte[] image, string spriteName)
        {
            // Mipmaps, weil generierte Bilder oft deutlich groesser sind als ihre
            // Zelle am Bildschirm - ohne flimmern sie beim Verkleinern.
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
            {
                name = spriteName,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            if (!texture.LoadImage(image, true))
            {
                Destroy(texture);
                throw new CardSourceException("Die Quelle hat kein gueltiges PNG oder JPG geliefert.");
            }

            created.Add(texture);

            // Die groesste Wabe, die ins Bild passt. Bei quadratischen Bildern
            // fallen die vier Ecken und links und rechts je ein schmaler Streifen weg.
            float hexHeight = Mathf.Min(texture.height, texture.width / HexGeometry.WidthPerHeight);

            // Pixel pro Unit = Hoehe der Wabe: So fuellt jede Karte genau eine
            // Zelle (1 Unit hoch), egal ob das Bild 32 oder 1024 Pixel gross ist.
            var rect = new Rect(0f, 0f, texture.width, texture.height);
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), hexHeight,
                0, SpriteMeshType.FullRect);
            sprite.name = spriteName;
            created.Add(sprite);

            // Als Geometrie zuschneiden statt per Alphamaske: Benachbarte Karten
            // teilen sich dann exakt dieselbe Kante. Bei einer Maske ueberlappen sich
            // die halbtransparenten Randpixel, und der Hintergrund scheint als
            // helle Fuge durch.
            sprite.OverrideGeometry(HexCorners(rect.size, hexHeight), HexTriangles);

            return sprite;
        }

        /// <summary>Ecken der Wabe in Pixeln, bezogen auf die linke untere Bildecke.</summary>
        static Vector2[] HexCorners(Vector2 size, float hexHeight)
        {
            var corners = HexGeometry.Corners(size * 0.5f, hexHeight);

            // Unity lehnt Ecken ausserhalb des Bilds ab - auch um Rundungsfehler.
            for (int i = 0; i < corners.Length; i++)
                corners[i] = Vector2.Min(Vector2.Max(corners[i], Vector2.zero), size);

            return corners;
        }

        void OnDestroy()
        {
            foreach (var obj in created)
            {
                if (obj != null)
                    Destroy(obj);
            }

            created.Clear();
            infos.Clear();
        }
    }
}
