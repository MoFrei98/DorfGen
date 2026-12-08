using System;

namespace DorfGen.Cards
{
    /// <summary>
    /// Was card-server mit den mitgeschickten Nachbarkarten gemacht hat, gelesen aus
    /// den Antwortkoepfen X-Neighbor-Mode (inpaint, ignored, none) und X-Neighbors
    /// (die Richtungen, die ankamen, durch Komma getrennt).
    /// </summary>
    public readonly struct NeighborUse
    {
        /// <summary>Keine Nachbarn mitgeschickt, etwa bei vorgenerierten Karten.</summary>
        public static readonly NeighborUse NotSent = new(null, 0);

        public NeighborUse(string mode, int count)
        {
            Mode = mode;
            Count = count;
        }

        /// <summary>inpaint, ignored oder none. Null: nichts geschickt oder der Server sagt es nicht.</summary>
        public string Mode { get; }

        /// <summary>So viele Nachbarn kamen beim Server an.</summary>
        public int Count { get; }

        /// <summary>Das LoRA hat die Karte in die Raender der Nachbarn hineingemalt.</summary>
        public bool Inpainted => Mode == "inpaint" && Count > 0;

        /// <summary>Die Nachbarn kamen an, das Modell nutzt sie aber nicht (etwa das GAN).</summary>
        public bool Ignored => Mode == "ignored";

        /// <summary>
        /// Liest die Antwortkoepfe. Fehlt X-Neighbors, zaehlt, was geschickt wurde:
        /// Aeltere Fassungen eines Servers nennen die Richtungen womoeglich nicht.
        /// </summary>
        public static NeighborUse FromHeaders(string mode, string directions, int sent)
        {
            if (sent == 0)
                return NotSent;

            int count = directions == null
                ? sent
                : directions.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;

            return new NeighborUse(string.IsNullOrWhiteSpace(mode) ? null : mode.Trim().ToLowerInvariant(), count);
        }
    }
}
