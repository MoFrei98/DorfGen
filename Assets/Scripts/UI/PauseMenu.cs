using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Esc pausiert das Spielfeld und oeffnet das Pausemenue mit "Weiter" und
    /// "Zum Hauptmenue". Ein zweites Esc setzt das Spiel fort.
    /// </summary>
    /// <remarks>
    /// Liegt auf einem immer aktiven Objekt, weil das Overlay selbst waehrend
    /// des Spiels ausgeblendet ist und dann kein Esc mitbekaeme.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameObject overlay;
        [SerializeField] Selectable firstSelected;

        [Tooltip("Wird waehrend der Pause deaktiviert, damit Klicks nicht auf dem Spielfeld landen.")]
        [SerializeField] Behaviour gameplay;

        public bool IsPaused { get; private set; }

        void Start()
        {
            SetPaused(false);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetPaused(!IsPaused);
        }

        public void Pause() => SetPaused(true);

        public void Resume() => SetPaused(false);

        void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;

            if (overlay != null)
                overlay.SetActive(paused);
            if (gameplay != null)
                gameplay.enabled = !paused;

            if (paused && firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        void OnDestroy()
        {
            // Beim Wechsel ins Hauptmenue nicht im angehaltenen Zustand zuruecklassen.
            Time.timeScale = 1f;
        }
    }
}
