using UnityEngine;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Masse der Wabe: regelmaessiges Sechseck mit Spitze oben, 1 Unit hoch
    /// (Spitze zu Spitze). Gitter, Marker-Grafiken und Kartenzuschnitt rechnen
    /// alle mit diesen Werten - nur so liegen die Waben ohne Fugen aneinander.
    /// </summary>
    public static class HexGeometry
    {
        /// <summary>Breite (Kante zu Kante) pro Hoehe (Spitze zu Spitze): sqrt(3) / 2.</summary>
        public const float WidthPerHeight = 0.8660254f;

        /// <summary>Zellgroesse fuer das Unity-Grid im Layout Hexagon mit Swizzle XYZ.</summary>
        public static readonly Vector3 CellSize = new Vector3(WidthPerHeight, 1f, 1f);

        /// <summary>Die sechs Ecken im Uhrzeigersinn, beginnend mit der oberen Spitze.</summary>
        public static Vector2[] Corners(Vector2 center, float height)
        {
            float halfHeight = height * 0.5f;
            float quarterHeight = height * 0.25f;
            float halfWidth = height * WidthPerHeight * 0.5f;

            return new[]
            {
                center + new Vector2(0f, halfHeight),
                center + new Vector2(halfWidth, quarterHeight),
                center + new Vector2(halfWidth, -quarterHeight),
                center + new Vector2(0f, -halfHeight),
                center + new Vector2(-halfWidth, -quarterHeight),
                center + new Vector2(-halfWidth, quarterHeight),
            };
        }

        /// <summary>
        /// Abstand eines Punkts zum Rand einer Wabe der Hoehe <paramref name="height"/>
        /// um den Ursprung - negativ innen, positiv aussen.
        /// </summary>
        public static float SignedDistance(Vector2 point, float height)
        {
            // Innenkreisradius, also die halbe Breite.
            float apothem = height * WidthPerHeight * 0.5f;

            // Die bekannte Formel fuer das flache Sechseck (Inigo Quilez) liefert
            // mit vertauschten Achsen das Sechseck mit Spitze oben.
            var p = new Vector2(Mathf.Abs(point.y), Mathf.Abs(point.x));

            const float kx = -0.8660254f;
            const float ky = 0.5f;
            const float kz = 0.57735027f;

            float fold = 2f * Mathf.Min(kx * p.x + ky * p.y, 0f);
            p -= new Vector2(fold * kx, fold * ky);
            p -= new Vector2(Mathf.Clamp(p.x, -kz * apothem, kz * apothem), apothem);

            return p.magnitude * Mathf.Sign(p.y);
        }
    }
}
