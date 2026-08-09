using UnityEngine;
using UnityEngine.EventSystems;

namespace DorfGen.UI
{
    /// <summary>
    /// Weiches Anwachsen bei Hover bzw. Fokus, leichtes Eindruecken beim Klick.
    /// Der Farbwechsel selbst kommt vom Button (Transition: Color Tint) - hier
    /// kommt nur die Bewegung dazu, die dem Menue den ruhigen Charakter gibt.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIButtonMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] float hoverScale = 1.04f;
        [SerializeField] float pressScale = 0.97f;
        [SerializeField, Min(0.1f)] float responsiveness = 14f;

        RectTransform rect;
        bool hovered;
        bool pressed;

        void Awake()
        {
            rect = (RectTransform)transform;
        }

        void OnDisable()
        {
            hovered = false;
            pressed = false;
            if (rect != null) rect.localScale = Vector3.one;
        }

        void Update()
        {
            float target = pressed ? pressScale : hovered ? hoverScale : 1f;

            // Zeitunabhaengige Annaeherung: gleiches Gefuehl bei jeder Framerate.
            float t = 1f - Mathf.Exp(-responsiveness * Time.unscaledDeltaTime);
            rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one * target, t);
        }

        public void OnPointerEnter(PointerEventData eventData) => hovered = true;

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => pressed = true;

        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        public void OnSelect(BaseEventData eventData) => hovered = true;

        public void OnDeselect(BaseEventData eventData) => hovered = false;
    }
}
