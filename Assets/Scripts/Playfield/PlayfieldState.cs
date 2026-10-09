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
    /// Rechteckiges Gitter mit vier Nachbarn je Zelle (oben, rechts, unten, links).
    /// Diagonal beruehrende Zellen gelten nicht als angrenzend.
    /// </remarks>
    public sealed class PlayfieldState
    {
        static readonly Vector3Int[] Directions =
        {
            Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left,
        };

        readonly HashSet<Vector3Int> occupied = new();

        public PlayfieldState()
        {
        }

        /// <summary>
        /// Uebernimmt eine vorhandene Startaufstellung, etwa aus der Szene.
        /// Diese Kacheln muessen nicht aneinander grenzen.
        /// </summary>
        public PlayfieldState(IEnumerable<Vector3Int> startCells)
        {
            occupied.UnionWith(startCells);
        }

        public bool IsOccupied(Vector3Int cell) => occupied.Contains(cell);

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

        public static IEnumerable<Vector3Int> Neighbors(Vector3Int cell) =>
            Directions.Select(direction => cell + direction);
    }
}
