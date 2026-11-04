using System;
using System.Collections.Generic;
using DorfGen.Cards;
using DorfGen.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Verbindet den Spielfeld-Zustand mit der Anzeige: baut das Startfeld auf,
    /// legt per Klick Karten der im Panel gewaehlten Art an, markiert, wo als
    /// Naechstes angelegt werden darf, und hebt die Zelle unter der Maus hervor.
    /// Die Regeln selbst stehen in <see cref="PlayfieldState"/>.
    /// </summary>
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

        PlayfieldState state;
        Camera cam;
        Vector3Int? hoveredCell;
        TileBase hoveredTile;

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
            CreatePlayfield();
            Debug.Log("[DorfGen] Spielfeld erstellt.");
        }

        void OnDisable()
        {
            // Beim Pausieren soll keine Markierung unter der Maus stehen bleiben.
            if (hover != null)
                UpdateHover(null);
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (state == null || mouse == null)
                return;

            var cell = CellUnderPointer(mouse);
            UpdateHover(cell);

            if (cell.HasValue && mouse.leftButton.wasPressedThisFrame && state.CanPlace(cell.Value))
                _ = PlaceCardAsync(cell.Value, panel.SelectedType, panel.SelectedModel);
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
        /// Uebernimmt die Kacheln, die schon auf der Tilemap liegen, als
        /// Ausgangszustand und markiert die freien Felder dazu. Laeuft auch im
        /// Editor - so malt der Szenen-Builder die Startaufstellung in die Szene.
        /// </summary>
        public void CreatePlayfield()
        {
            state = new PlayfieldState(OccupiedCells());
            RefreshFreeCells();
        }

        IEnumerable<Vector3Int> OccupiedCells()
        {
            foreach (var cell in tiles.cellBounds.allPositionsWithin)
            {
                if (tiles.HasTile(cell))
                    yield return cell;
            }
        }

        async Awaitable PlaceCardAsync(Vector3Int cell, CardType type, CardModel model)
        {
            // Sofort reservieren: Waehrend die Karte laedt, ist das Feld belegt
            // und zaehlt schon als Nachbar fuer die naechste Karte.
            state.Place(cell);
            tiles.SetTile(cell, previewTile);
            RefreshFreeCells();

            panel.ShowStatus(cards.Source == CardSourceMode.Live
                ? $"{type}-Karte wird mit {model.Label()} generiert ..."
                : $"{type}-Karte von {model.Label()} wird geladen ...");

            try
            {
                var tile = await cards.CreateTileAsync(type, model, destroyCancellationToken);
                tiles.SetTile(cell, tile);
                panel.ShowStatus(string.Empty);
            }
            catch (OperationCanceledException)
            {
                // Die Szene wird verlassen - es gibt nichts mehr anzuzeigen.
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
        }

        void RefreshFreeCells()
        {
            freeCells.ClearAllTiles();
            foreach (var cell in state.FreeCells())
                freeCells.SetTile(cell, freeCellTile);
        }
    }
}
