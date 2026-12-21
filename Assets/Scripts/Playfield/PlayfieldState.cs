using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Zustand des Spielfelds: welche Zellen belegt sind und wo angelegt werden
    /// darf. Kennt weder Tilemap noch Szene - die Anzeige liest nur von hier.
    /// </summary>
    /// <remarks>
    /// Wabengitter mit Spitze oben, sechs Nachbarn je Zelle. Unity verschiebt
    /// jede ungerade Zeile um eine halbe Zelle nach rechts - dieselbe Konvention
    /// wie HexagonalRuleTile in den 2D Tilemap Extras. Welche Zellen schraeg
    /// darueber und darunter liegen, haengt deshalb davon ab, ob die Zeile
    /// gerade oder ungerade ist.
    /// </remarks>
    public sealed class PlayfieldState
    {
        // Je Zeilenart: rechts, oben rechts, oben links, links, unten links, unten rechts -
        // in der Reihenfolge von HexDirection.
        static readonly Vector3Int[] EvenRowOffsets =
        {
            new(1, 0, 0), new(0, 1, 0), new(-1, 1, 0),
            new(-1, 0, 0), new(-1, -1, 0), new(0, -1, 0),
        };

        static readonly Vector3Int[] OddRowOffsets =
        {
            new(1, 0, 0), new(1, 1, 0), new(0, 1, 0),
            new(-1, 0, 0), new(0, -1, 0), new(1, -1, 0),
        };

        readonly HashSet<Vector3Int> occupied = new();

        public PlayfieldState()
        {
        }

        /// <summary>
        /// Uebernimmt einen geladenen Stand. Die Karten muessen nicht aneinander
        /// grenzen: Wer im Spiel eine Karte entfernt, kann das Spielfeld teilen.
        /// </summary>
        public PlayfieldState(IEnumerable<Vector3Int> cells)
        {
            occupied.UnionWith(cells);
        }

        public bool IsOccupied(Vector3Int cell) => occupied.Contains(cell);

        /// <summary>Anzahl belegter Zellen, einschliesslich Karten, die noch laden.</summary>
        public int Count => occupied.Count;

        /// <summary>Die erste Kachel darf ueberall liegen, jede weitere muss an eine vorhandene grenzen.</summary>
        public bool CanPlace(Vector3Int cell) =>
            !occupied.Contains(cell) &&
            (occupied.Count == 0 || Neighbors(cell).Any(occupied.Contains));

        public void Place(Vector3Int cell)
        {
            if (!CanPlace(cell))
                throw new System.InvalidOperationException($"Zelle {cell} ist belegt oder grenzt an keine Kachel.");

            occupied.Add(cell);
        }

        public void Remove(Vector3Int cell)
        {
            occupied.Remove(cell);
        }

        /// <summary>Leere Zellen, die an mindestens eine Kachel grenzen.</summary>
        public IEnumerable<Vector3Int> FreeCells() =>
            occupied.SelectMany(Neighbors).Where(cell => !occupied.Contains(cell)).Distinct();

        public static IEnumerable<Vector3Int> Neighbors(Vector3Int cell)
        {
            var offsets = OffsetsFor(cell);
            return offsets.Select(offset => cell + offset);
        }

        /// <summary>Die Nachbarzelle in einer bestimmten Richtung.</summary>
        public static Vector3Int Neighbor(Vector3Int cell, HexDirection direction) =>
            cell + OffsetsFor(cell)[(int)direction];

        // Bitweise statt "% 2": -1 % 2 ist in C# -1, -1 & 1 dagegen 1.
        static Vector3Int[] OffsetsFor(Vector3Int cell) => (cell.y & 1) == 0 ? EvenRowOffsets : OddRowOffsets;
    }
}
