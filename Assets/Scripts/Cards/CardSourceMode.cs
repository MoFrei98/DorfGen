namespace DorfGen.Cards
{
    /// <summary>Woher eine neue Karte kommt.</summary>
    public enum CardSourceMode
    {
        /// <summary>Bereits von Python erzeugte Bilder aus einem Ordner.</summary>
        Pregenerated,

        /// <summary>Wird beim Anlegen von einem laufenden Python-Server erzeugt.</summary>
        Live,
    }
}
