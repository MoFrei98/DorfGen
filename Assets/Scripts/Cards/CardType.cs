namespace DorfGen.Cards
{
    /// <summary>
    /// Kartenarten, die das Panel anbietet. Entsprechen den Klassen der Modelle
    /// laut Forschungsdesign (Entscheidung vom 09.11.2026): Wiese, Wald, Feld und
    /// Haus. Haus ist ein einzelnes Gebaeude, Dorf und Wasser sind nicht dabei.
    /// </summary>
    public enum CardType
    {
        Wiese,
        Wald,
        Feld,
        Haus,
    }

    public static class CardTypeExtensions
    {
        /// <summary>
        /// Kennung fuer Ordnernamen und die Live-Schnittstelle. Klein geschrieben,
        /// damit sie auf Python-Seite ohne Umwandlung passt ("wiese", "wald", "feld", "haus").
        /// </summary>
        public static string Id(this CardType type) => type.ToString().ToLowerInvariant();
    }
}
