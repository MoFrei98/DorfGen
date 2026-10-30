namespace DorfGen.Cards
{
    /// <summary>
    /// Kartenarten, die das Panel anbietet. Entsprechen den Klassen der Modelle
    /// laut Forschungsdesign (Stand 28.10.2026): Wiese, Wald, Feld. Haus ist dort
    /// vorerst gestrichen, Dorf nicht Teil der Auswahl.
    /// </summary>
    public enum CardType
    {
        Wiese,
        Wald,
        Feld,
    }

    public static class CardTypeExtensions
    {
        /// <summary>
        /// Kennung fuer Ordnernamen und die Live-Schnittstelle. Klein geschrieben,
        /// damit sie auf Python-Seite ohne Umwandlung passt ("wiese", "wald", "feld").
        /// </summary>
        public static string Id(this CardType type) => type.ToString().ToLowerInvariant();
    }
}
