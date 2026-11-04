using DorfGen.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Panel am linken Rand: Kartenart und Modell waehlen, Status der letzten
    /// Karte lesen. Kennt nur die Auswahl - angelegt wird im PlayfieldController.
    /// </summary>
    /// <remarks>
    /// Wiese und LoRA sind die Vorauswahl ihrer ToggleGroup: Ist keiner der
    /// anderen Schalter an, gilt die Vorauswahl. Ob die Karten vorgeneriert oder
    /// live kommen, ist eine Einstellung am Objekt Kartenquelle, nicht im Panel.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CardPanel : MonoBehaviour
    {
        [Header("Kartenart")]
        [SerializeField] Toggle wald;
        [SerializeField] Toggle feld;

        [Header("Modell")]
        [SerializeField] Toggle gan;

        [SerializeField] TMP_Text status;

        public CardType SelectedType
        {
            get
            {
                if (wald != null && wald.isOn) return CardType.Wald;
                if (feld != null && feld.isOn) return CardType.Feld;
                return CardType.Wiese;
            }
        }

        public CardModel SelectedModel => gan != null && gan.isOn ? CardModel.Gan : CardModel.Lora;

        public void ShowStatus(string message)
        {
            if (status != null)
                status.text = message;
        }
    }
}
