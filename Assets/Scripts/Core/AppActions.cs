using System.IO;
using DorfGen.Playfield;
using DorfGen.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DorfGen.Core
{
    /// <summary>
    /// Sammelstelle fuer die Aktionen, die UI-Buttons ausloesen. Liegt in jeder
    /// Szene auf dem Systems-Objekt, damit Buttons im Inspector sichtbar darauf
    /// verweisen koennen statt die Verdrahtung in Code zu verstecken.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AppActions : MonoBehaviour
    {
        [Tooltip("Nur im Hauptmenue: zeigt, warum ein Spielfeld nicht geladen wurde.")]
        [SerializeField] MainMenuController menu;

        public void StartGame()
        {
            SceneManager.LoadScene(GameScenes.Playfield);
        }

        /// <summary>
        /// Button "Spielfeld laden" im Hauptmenue: fragt nach der Datei, liest sie und
        /// startet das Spielfeld damit. Laesst sie sich nicht lesen, bleibt das Menue
        /// stehen und nennt den Grund.
        /// </summary>
        public void LoadPlayfield()
        {
            if (!FileDialog.Supported)
            {
                Report("Laden gibt es nur unter Windows.");
                return;
            }

            string path = PlayfieldFile.AskOpenPath();
            if (path == null)
                return;

            PlayfieldFile.Content content;
            try
            {
                content = PlayfieldFile.Read(path);
            }
            catch (PlayfieldFileException e)
            {
                Debug.LogWarning($"[DorfGen] {e.Message}\n{e.InnerException}", this);
                Report(e.Message);
                return;
            }

            string fileName = Path.GetFileName(path);
            if (content.Cards.Count == 0)
            {
                Report($"Laden fehlgeschlagen: In {fileName} ist keine Karte brauchbar.");
                return;
            }

            PendingPlayfield.Set(content, fileName);
            SceneManager.LoadScene(GameScenes.Playfield);
        }

        public void OpenMainMenu()
        {
            SceneManager.LoadScene(GameScenes.MainMenu);
        }

        public void QuitApplication()
        {
            AppQuit.Quit();
        }

        void Report(string message)
        {
            if (menu != null)
                menu.ShowMessage(message);
        }
    }
}
