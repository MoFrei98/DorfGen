namespace DorfGen.Cards
{
    /// <summary>
    /// Die beiden Modelle der Arbeit. Das Panel schaltet zwischen ihnen um, damit
    /// sich beide Ansaetze im Spiel direkt gegenueberstellen lassen (GDD Abschnitt 4).
    /// </summary>
    public enum CardModel
    {
        Lora,
        Gan,
    }

    public static class CardModelExtensions
    {
        /// <summary>
        /// Kennung fuer Ordnernamen: Vorgenerierte Karten liegen unter
        /// Cards/&lt;modell&gt;/&lt;kartenart&gt;/, etwa Cards/lora/wiese/.
        /// </summary>
        public static string Id(this CardModel model) => model.ToString().ToLowerInvariant();

        /// <summary>Name im Panel und in Statusmeldungen, wie im GDD.</summary>
        public static string Label(this CardModel model) => model switch
        {
            CardModel.Lora => "LoRA-Diffusion",
            _ => "GAN-Baseline",
        };
    }
}
