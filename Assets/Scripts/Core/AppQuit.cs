using UnityEngine;

namespace DorfGen.Core
{
    /// <summary>
    /// Einziger Weg, die Anwendung zu beenden. Laut GDD (Abschnitt 4) ist
    /// dieser Weg auf jedem Screen erreichbar - ueber den Beenden-Button und im
    /// Hauptmenue zusaetzlich ueber die Escape-Taste.
    /// </summary>
    public static class AppQuit
    {
        public static void Quit()
        {
            Debug.Log("[DorfGen] Anwendung wird beendet.");

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
