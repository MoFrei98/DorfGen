using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Kamera des Spielfelds: Ziehen mit gedrueckter rechter oder mittlerer
    /// Maustaste verschiebt das Spielfeld, das Mausrad zoomt zum Mauszeiger hin.
    /// Das Spielfeld waechst in alle Richtungen - mit fester Kamera laegen neue
    /// Felder irgendwann ausserhalb des Bilds.
    /// </summary>
    /// <remarks>
    /// Waehrend der Pause schaltet <see cref="UI.PauseMenu"/> diese Komponente ab.
    /// Bewegt wird in LateUpdate: So waehlt der <see cref="PlayfieldController"/>
    /// im naechsten Update die Zelle mit genau der Kamera, die zuletzt zu sehen war.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class PlayfieldCamera : MonoBehaviour
    {
        [Header("Zoom")]
        [Tooltip("Halbe Bildhoehe in Units, ganz hineingezoomt. 2.5 zeigt etwa 5 Waben uebereinander.")]
        [SerializeField, Min(0.5f)] float minSize = 2.5f;

        [Tooltip("Halbe Bildhoehe in Units, ganz herausgezoomt. 16 zeigt etwa 32 Waben uebereinander.")]
        [SerializeField, Min(0.5f)] float maxSize = 16f;

        [Tooltip("Zoomfaktor je Raste des Mausrads.")]
        [SerializeField, Min(1.01f)] float zoomStep = 1.15f;

        Camera cam;
        bool dragging;
        Vector2 grabPoint;
        Vector3 startPosition;
        float startSize;

        void Awake()
        {
            cam = GetComponent<Camera>();
            startPosition = transform.position;
            startSize = cam.orthographicSize;
        }

        /// <summary>Zurueck zur Ansicht beim Start, etwa nach "Alles zuruecksetzen".</summary>
        public void ResetView()
        {
            dragging = false;
            transform.position = startPosition;
            cam.orthographicSize = startSize;
        }

        /// <summary>Mitte der Ansicht in Weltkoordinaten. Gespeicherte Spielfelder merken sie sich.</summary>
        public Vector2 Center => transform.position;

        /// <summary>Halbe Bildhoehe in Units, wie die Zoom-Grenzen.</summary>
        public float Size => cam.orthographicSize;

        /// <summary>Stellt eine gespeicherte Ansicht wieder her, innerhalb der Zoom-Grenzen.</summary>
        public void ShowView(Vector2 center, float size)
        {
            dragging = false;
            transform.position = new Vector3(center.x, center.y, transform.position.z);
            cam.orthographicSize = Mathf.Clamp(size, minSize, maxSize);
        }

        void OnValidate()
        {
            maxSize = Mathf.Max(maxSize, minSize);
        }

        void OnDisable()
        {
            // Wer waehrend des Ziehens pausiert, muss danach neu greifen -
            // sonst springt die Ansicht beim Fortsetzen zur Maus.
            dragging = false;
        }

        void LateUpdate()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return;

            Vector2 pointer = mouse.position.ReadValue();

            // Ueber dem Kartenpanel gehoert die Maus der UI, nicht dem Spielfeld.
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            Zoom(mouse.scroll.ReadValue().y, pointer, overUi);
            Pan(mouse, pointer, overUi);
        }

        void Zoom(float scroll, Vector2 pointer, bool overUi)
        {
            if (scroll == 0f || overUi)
                return;

            // Das Input System liefert je Raste +-1 auf jeder Plattform
            // (ScrollDeltaBehavior.UniformAcrossAllPlatforms), Touchpads Bruchteile davon.
            Vector2 before = ScreenToWorld(pointer);
            float size = cam.orthographicSize * Mathf.Pow(zoomStep, -scroll);
            cam.orthographicSize = Mathf.Clamp(size, minSize, maxSize);

            // Zum Mauszeiger hin zoomen: Der Punkt darunter bleibt stehen.
            MoveBy(before - ScreenToWorld(pointer));
        }

        void Pan(Mouse mouse, Vector2 pointer, bool overUi)
        {
            bool held = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            if (!held)
            {
                dragging = false;
                return;
            }

            bool pressed = mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
            if (pressed && !overUi)
            {
                dragging = true;
                grabPoint = ScreenToWorld(pointer);
            }

            // Der gegriffene Punkt bleibt unter dem Mauszeiger: Das Spielfeld
            // klebt an der Maus, unabhaengig von Zoom und Bildrate.
            if (dragging)
                MoveBy(grabPoint - ScreenToWorld(pointer));
        }

        Vector2 ScreenToWorld(Vector2 screen) => cam.ScreenToWorldPoint(screen);

        void MoveBy(Vector2 offset)
        {
            transform.position += (Vector3)offset;
        }
    }
}
