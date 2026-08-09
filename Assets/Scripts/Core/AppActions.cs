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
        public void StartGame()
        {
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
    }
}
