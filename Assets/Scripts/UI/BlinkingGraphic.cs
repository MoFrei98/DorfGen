using UnityEngine;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Laesst eine Grafik blinken - fuer die Live-Lampe im Kartenpanel. Weiche
    /// Flanken statt hartem An-Aus, damit es nicht flackert.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BlinkingGraphic : MonoBehaviour
    {
        [SerializeField] Graphic target;
        [SerializeField, Min(0.1f)] float period = 1.2f;
        [SerializeField, Range(0f, 1f)] float dimAlpha = 0.15f;

        Color baseColor;

        void Awake()
        {
            baseColor = target.color;
        }

        void OnDisable()
        {
            if (target != null)
                target.color = baseColor;
        }

        void Update()
        {
            // Kosinus, steil gemacht: lange an, lange aus, kurz dazwischen.
            float phase = Mathf.Repeat(Time.unscaledTime / period, 1f);
            float on = Mathf.Clamp01(Mathf.Cos(phase * 2f * Mathf.PI) * 3f + 0.5f);

            var color = baseColor;
            color.a = baseColor.a * Mathf.Lerp(dimAlpha, 1f, on);
            target.color = color;
        }
    }
}
