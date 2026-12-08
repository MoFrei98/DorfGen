using System.Collections.Generic;
using System.Linq;

namespace DorfGen.Cards
{
    /// <summary>
    /// Ergebnis der Pruefung, ob der Server eines Modells laeuft und welche
    /// Kartenarten er live erzeugen kann.
    /// </summary>
    public readonly struct LiveServerStatus
    {
        public static readonly LiveServerStatus Unreachable = new(false, null);

        public LiveServerStatus(bool reachable, IReadOnlyCollection<string> cardTypes)
        {
            Reachable = reachable;
            CardTypes = cardTypes;
        }

        public bool Reachable { get; }

        /// <summary>
        /// Kennungen der Kartenarten, die der Server anbietet. Null heisst: unbekannt,
        /// etwa beim Beispielserver ohne diese Angabe - dann gilt jede Art als live moeglich.
        /// </summary>
        public IReadOnlyCollection<string> CardTypes { get; }

        public bool Offers(CardType type) => CardTypes == null || CardTypes.Contains(type.Id());

        /// <summary>
        /// Gleich erreichbar und dieselben Kartenarten? Die laufende Pruefung meldet
        /// nur Aenderungen, etwa einen Server, der mit einem anderen Lauf neu gestartet wurde.
        /// </summary>
        public bool SameAs(LiveServerStatus other)
        {
            if (Reachable != other.Reachable)
                return false;
            if (CardTypes == null || other.CardTypes == null)
                return CardTypes == null && other.CardTypes == null;

            return CardTypes.Count == other.CardTypes.Count && CardTypes.All(other.CardTypes.Contains);
        }
    }
}
