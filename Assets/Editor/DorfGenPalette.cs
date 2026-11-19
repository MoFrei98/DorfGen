using UnityEngine;

namespace DorfGen.EditorTools
{
    /// <summary>
    /// Farbwerte des Prototyps an einer Stelle. Ruhig und warm gehalten -
    /// das UI-Chrome soll laut GDD (Abschnitt 3) neutral bleiben, damit der
    /// Blick auf den generierten Kacheln liegt.
    /// </summary>
    public static class DorfGenPalette
    {
        /// <summary>Dunkles Waldgruen - Ueberschriften und Text auf hellem Grund.</summary>
        public static readonly Color Forest = Hex("#3B4A38");

        /// <summary>Gedaempftes Graugruen - Sekundaertext.</summary>
        public static readonly Color Slate = Hex("#6E7A6A");

        /// <summary>Moosgruen - Primaeraktion.</summary>
        public static readonly Color Moss = Hex("#6E9A57");

        public static readonly Color MossLight = Hex("#82AE68");
        public static readonly Color MossDark = Hex("#587F45");

        /// <summary>Warmes Cremeweiss - Text auf gruenem Grund.</summary>
        public static readonly Color Cream = Hex("#F7F3E7");

        /// <summary>Zurueckhaltende Linien- und Rahmenfarbe.</summary>
        public static readonly Color Line = Hex("#AEBFA2");

        /// <summary>Akzent aus dem Mockup (Dachfarbe), auch der Bogen des Ladekreises.</summary>
        public static readonly Color Terracotta = Hex("#C87F4E");

        /// <summary>Signalrot der Live-Lampe - die einzige kraeftige Farbe im UI.</summary>
        public static readonly Color LiveRed = Hex("#D7443E");

        /// <summary>Ring des Ladekreises, wie im Mockup ein helles Grau.</summary>
        public static readonly Color SpinnerTrack = Hex("#C3C8C0");

        /// <summary>Hintergrundverlauf von oben nach unten: Himmel, Wiese, Pergament.</summary>
        public static readonly Color[] BackdropStops =
        {
            Hex("#CFE3EA"),
            Hex("#E7EFE0"),
            Hex("#F6F1E3"),
        };

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.magenta;
        }
    }
}
