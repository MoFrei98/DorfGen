namespace DorfGen.Cards
{
    /// <summary>Kartenarten, die das Panel anbietet.</summary>
    public enum CardType
    {
        Natur,
        Haus,
        Feld,
    }

    public static class CardTypeExtensions
    {
        /// <summary>
        /// Kennung fuer Ordnernamen und die Live-Schnittstelle. Klein geschrieben,
        /// damit sie auf Python-Seite ohne Umwandlung passt ("natur", "haus", "feld").
        /// </summary>
        public static string Id(this CardType type) => type.ToString().ToLowerInvariant();
    }
}
