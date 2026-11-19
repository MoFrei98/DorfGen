using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Zweistufiger Button fuer folgenreiche Aktionen: Der erste Klick fragt nach,
    /// erst ein zweiter innerhalb weniger Sekunden loest <see cref="OnConfirmed"/>
    /// aus. Ein versehentlicher Klick waehrend der Vorfuehrung kostet so nicht das
    /// ganze Spielfeld.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ConfirmButton : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] string confirmText = "Wirklich?";
        [SerializeField] Color confirmColor = Color.red;

        [Tooltip("So lange wartet der Button auf den zweiten Klick, dann gilt der erste als verworfen.")]
        [SerializeField, Min(0.5f)] float confirmWindow = 3f;

        [SerializeField] UnityEvent onConfirmed = new();

        string idleText;
        Color idleColor;
        float armedUntil = -1f;

        public UnityEvent OnConfirmed => onConfirmed;

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OnClick);
            if (label != null)
            {
                idleText = label.text;
                idleColor = label.color;
            }
        }

        void OnDisable()
        {
            Disarm();
        }

        void Update()
        {
            if (armedUntil >= 0f && Time.unscaledTime > armedUntil)
                Disarm();
        }

        void OnClick()
        {
            if (armedUntil < 0f)
            {
                armedUntil = Time.unscaledTime + confirmWindow;
                if (label != null)
                {
                    label.text = confirmText;
                    label.color = confirmColor;
                }
                return;
            }

            Disarm();
            onConfirmed.Invoke();
        }

        void Disarm()
        {
            armedUntil = -1f;
            if (label != null && idleText != null)
            {
                label.text = idleText;
                label.color = idleColor;
            }
        }
    }
}
