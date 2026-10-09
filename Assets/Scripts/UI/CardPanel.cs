using DorfGen.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Panel am linken Rand: Kartenart und Quelle waehlen, Status der letzten
    /// Karte lesen. Kennt nur die Auswahl - angelegt wird im PlayfieldController.
    /// </summary>
    /// <remarks>
    /// Natur und "Vorgeneriert" sind die Vorauswahl ihrer ToggleGroup: Ist keiner
    /// der anderen Schalter an, gilt die Vorauswahl.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CardPanel : MonoBehaviour
    {
        [Header("Kartenart")]
        [SerializeField] Toggle haus;
        [SerializeField] Toggle feld;

        [Header("Quelle")]
        [SerializeField] Toggle live;

        [SerializeField] TMP_Text status;

        public CardType SelectedType
        {
            get
            {
                if (haus != null && haus.isOn) return CardType.Haus;
                if (feld != null && feld.isOn) return CardType.Feld;
                return CardType.Natur;
            }
        }

        public CardSourceMode SelectedSource =>
            live != null && live.isOn ? CardSourceMode.Live : CardSourceMode.Pregenerated;

        public void ShowStatus(string message)
        {
            if (status != null)
                status.text = message;
        }
    }
}
