using UnityEngine;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Bringt ein im Hauptmenue geladenes Spielfeld in die Spielfeld-Szene. Das
    /// Hauptmenue liest die Datei selbst, damit es Fehler dort meldet, wo geklickt
    /// wurde. Die Karten baut erst der <see cref="PlayfieldController"/>, denn nur dort
    /// gibt es den <see cref="Cards.CardGenerator"/>.
    /// </summary>
    public static class PendingPlayfield
    {
        static PlayfieldFile.Content content;
        static string fileName;

        public static void Set(PlayfieldFile.Content loaded, string name)
        {
            content = loaded;
            fileName = name;
        }

        /// <summary>Gibt den Stand genau einmal heraus.</summary>
        public static bool TryTake(out PlayfieldFile.Content loaded, out string name)
        {
            loaded = content;
            name = fileName;
            Clear();
            return loaded != null;
        }

        // Ohne Domain-Reload im Editor laege ein nicht abgeholter Stand sonst noch
        // im naechsten Play-Modus.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear()
        {
            content = null;
            fileName = null;
        }
    }
}
