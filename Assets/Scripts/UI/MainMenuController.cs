using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Praesentation des Hauptmenues: sanftes Einblenden beim Start und
    /// Setzen des Tastatur-/Gamepad-Fokus. Was die Buttons tun, haengt an
    /// <see cref="Core.AppActions"/> - dieses Skript kennt nur die Optik.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Referenzen")]
        [SerializeField] CanvasGroup fadeGroup;
        [SerializeField] RectTransform content;
        [SerializeField] Selectable firstSelected;

        [Header("Einblenden")]
        [SerializeField, Min(0f)] float fadeDuration = 0.5f;
        [SerializeField] float riseDistance = 36f;

        void Reset()
        {
            fadeGroup = GetComponent<CanvasGroup>();
        }

        void Awake()
        {
            // Erst hier auf unsichtbar setzen, nicht schon in der gespeicherten
            // Szene: sonst steht das Menü im Editor auf Deckkraft 0 und man
            // bearbeitet ein leeres Canvas.
            if (fadeGroup != null && fadeDuration > 0f)
                fadeGroup.alpha = 0f;
        }

        IEnumerator Start()
        {
            if (firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);

            Vector2 target = content != null ? content.anchoredPosition : Vector2.zero;

            if (fadeGroup == null || fadeDuration <= 0f)
            {
                Show(1f, target);
                yield break;
            }

            Vector2 from = target + Vector2.down * riseDistance;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / fadeDuration;
                float eased = EaseOutCubic(Mathf.Clamp01(t));
                Show(eased, Vector2.LerpUnclamped(from, target, eased));
                yield return null;
            }

            Show(1f, target);
        }

        void Show(float alpha, Vector2 position)
        {
            if (fadeGroup != null) fadeGroup.alpha = alpha;
            if (content != null) content.anchoredPosition = position;
        }

        static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }
    }
}
