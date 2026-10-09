using System;

namespace DorfGen.Cards
{
    /// <summary>Fehler einer Kartenquelle. Die Meldung ist so formuliert, dass das Panel sie direkt anzeigen kann.</summary>
    public sealed class CardSourceException : Exception
    {
        public CardSourceException(string message, Exception inner = null) : base(message, inner)
        {
        }
    }
}
