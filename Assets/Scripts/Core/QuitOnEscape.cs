using UnityEngine;
using UnityEngine.InputSystem;

namespace DorfGen.Core
{
    /// <summary>
    /// Escape beendet die Anwendung (GDD Abschnitt 4). Gehoert genau einmal auf
    /// das Systems-Objekt des Hauptmenues - im Spielfeld oeffnet Esc stattdessen
    /// das Pausemenue (<see cref="UI.PauseMenu"/>).
    /// </summary>
    /// <remarks>
    /// Das Projekt laeuft auf "Input System Package (New)", deshalb wird die
    /// Tastatur ueber <see cref="Keyboard.current"/> abgefragt und nicht ueber
    /// die alte <c>Input</c>-Klasse - die wuerde zur Laufzeit eine Exception werfen.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class QuitOnEscape : MonoBehaviour
    {
        [SerializeField, Min(0f)]
        [Tooltip("Kurze Sperre nach dem Szenenstart, damit ein noch gehaltener " +
                 "Tastendruck aus der vorherigen Szene nicht sofort beendet.")]
        float armDelay = 0.25f;

        float armedAt;

        void OnEnable()
        {
            armedAt = Time.unscaledTime + armDelay;
        }

        void Update()
        {
            if (Time.unscaledTime < armedAt)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                AppQuit.Quit();
        }
    }
}
