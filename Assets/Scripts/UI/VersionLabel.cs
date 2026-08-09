using TMPro;
using UnityEngine;

namespace DorfGen.UI
{
    /// <summary>
    /// Schreibt die Projektversion in ein Textfeld, damit in der Vorfuehrung
    /// immer sichtbar ist, welcher Stand gerade laeuft.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class VersionLabel : MonoBehaviour
    {
        [SerializeField] string format = "Prototyp (MVP) · v{0}";

        void Awake()
        {
            GetComponent<TMP_Text>().text = string.Format(format, Application.version);
        }
    }
}
