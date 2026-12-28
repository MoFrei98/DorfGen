namespace DorfGen.Playfield
{
    /// <summary>
    /// Die sechs Nachbarn einer Wabe mit Spitze oben, gegen den Uhrzeigersinn ab
    /// rechts. Oben ist Norden, wie im Bild einer Karte. Die Reihenfolge ist die der
    /// Versatz-Tabellen in <see cref="PlayfieldState"/>.
    /// </summary>
    public enum HexDirection
    {
        East,
        NorthEast,
        NorthWest,
        West,
        SouthWest,
        SouthEast,
    }

    public static class HexDirectionExtensions
    {
        /// <summary>
        /// Kennung im Protokoll von card-server, wie DIRECTIONS in
        /// src/spritegen/generation/neighbors.py (SpriteGen): e, ne, nw, w, sw, se.
        /// </summary>
        public static string Id(this HexDirection direction) => direction switch
        {
            HexDirection.East => "e",
            HexDirection.NorthEast => "ne",
            HexDirection.NorthWest => "nw",
            HexDirection.West => "w",
            HexDirection.SouthWest => "sw",
            _ => "se",
        };
    }
}
