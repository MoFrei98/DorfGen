namespace DorfGen.Cards
{
    /// <summary>
    /// Was zu einer erzeugten Karte gehoert: das Bild, aus dem sie entstand, und
    /// woher sie kam. Das Bild geht als Nachbar an card-server mit und landet beim
    /// Speichern in der Datei, die Angaben dazu ebenfalls.
    /// </summary>
    public readonly struct CardInfo
    {
        /// <summary>PNG oder JPG, genau wie von der Quelle geliefert.</summary>
        public readonly byte[] Image;
        public readonly CardType Type;
        public readonly CardModel Model;
        public readonly CardSourceMode Source;

        public CardInfo(byte[] image, CardType type, CardModel model, CardSourceMode source)
        {
            Image = image;
            Type = type;
            Model = model;
            Source = source;
        }
    }
}
