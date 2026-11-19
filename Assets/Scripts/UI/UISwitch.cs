using UnityEngine;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Optik eines Schiebeschalters fuer einen Toggle: Die Schiene faerbt sich
    /// zwischen Aus- und An-Farbe, der Knopf gleitet von links nach rechts. Der
    /// Zustand selbst bleibt beim Toggle - dieses Skript zeigt ihn nur an.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Toggle))]
    public sealed class UISwitch : MonoBehaviour
    {
        [SerializeField] Graphic track;
        [SerializeField] RectTransform knob;
        [SerializeField] Color offColor = Color.gray;
        [SerializeField] Color onColor = Color.green;
        [SerializeField, Min(0.1f)] float responsiveness = 16f;

        Toggle toggle;
        float position = -1f;
        Vector2 trackSize;

        void Awake()
        {
            toggle = GetComponent<Toggle>();
        }

        void OnEnable()
        {
            // Beim Einblenden ohne Gleiten im richtigen Zustand stehen.
            position = -1f;
        }

        void Update()
        {
            float target = toggle.isOn ? 1f : 0f;
            var size = ((RectTransform)track.transform).rect.size;

            // Nur bei Aenderungen anfassen, sonst baut der Canvas jeden Frame neu.
            if (Mathf.Approximately(position, target) && size == trackSize)
                return;

            position = position < 0f
                ? target
                : Mathf.Lerp(position, target, 1f - Mathf.Exp(-responsiveness * Time.unscaledDeltaTime));
            if (Mathf.Abs(position - target) < 0.001f)
                position = target;

            trackSize = size;
            Apply();
        }

        void Apply()
        {
            track.color = Color.Lerp(offColor, onColor, position);

            // Knopf mittig in der Schiene, mit gleichem Abstand zu Rand und Enden.
            float inset = (trackSize.y - knob.rect.height) * 0.5f;
            float left = inset + knob.rect.width * 0.5f;
            float right = trackSize.x - left;
            knob.anchoredPosition = new Vector2(Mathf.Lerp(left, right, position), 0f);
        }
    }
}
