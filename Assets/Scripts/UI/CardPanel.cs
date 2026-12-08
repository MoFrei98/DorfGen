using System;
using System.Collections.Generic;
using DorfGen.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DorfGen.UI
{
    /// <summary>
    /// Panel am linken Rand: Modell, Kartenart und Quelle waehlen, LoRA-Karten an
    /// ihre Nachbarn anpassen lassen, Status der letzten Karte lesen. Kennt nur die
    /// Auswahl - angelegt wird im PlayfieldController.
    /// </summary>
    /// <remarks>
    /// Wiese und LoRA sind die Vorauswahl ihrer ToggleGroup: Ist keiner der
    /// anderen Schalter an, gilt die Vorauswahl. Den Schalter "Live-Generierung"
    /// stellt der PlayfieldController nach der Erreichbarkeit des Servers. "An
    /// Nachbarn anpassen" steht zu Beginn aus: Ohne ihn entstehen LoRA- und GAN-Karten
    /// unter denselben Bedingungen.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CardPanel : MonoBehaviour
    {
        [Header("Kartenart")]
        [SerializeField] Toggle wiese;
        [SerializeField] Toggle wald;
        [SerializeField] Toggle feld;
        [SerializeField] Toggle haus;

        [Tooltip("Beschriftung einer Kartenart, die der laufende Server nicht live erzeugen kann. " +
                 "{0} ist der Name der Kartenart.")]
        [SerializeField] string pregeneratedOnlyFormat = "{0}\n<size=55%>nur vorgeneriert</size>";

        [Header("Modell")]
        [SerializeField] Toggle gan;

        [Header("Quelle")]
        [Tooltip("An: Karten kommen live vom Server des Modells. Aus: aus seinem Kartenordner.")]
        [SerializeField] Toggle live;

        [Tooltip("Blinkende Lampe neben dem Status, sichtbar nur bei Live-Generierung.")]
        [SerializeField] GameObject liveLamp;

        [Header("Nachbarn")]
        [Tooltip("An: Die LoRA-Diffusion bekommt live die Bilder der angrenzenden Karten mit und " +
                 "malt die neue Karte in deren Raender hinein. Das GAN kann das nicht.")]
        [SerializeField] Toggle neighbors;

        [Tooltip("Zeile des Schalters: ausgegraut und gesperrt, solange er nicht wirkt.")]
        [SerializeField] CanvasGroup neighborsRow;

        [SerializeField] TMP_Text neighborsLabel;

        [Tooltip("Beschriftung des Schalters, solange er nicht wirkt. {0} ist der Name, {1} der Grund.")]
        [SerializeField] string neighborsHintFormat = "{0}\n<size=60%>{1}</size>";

        [SerializeField] TMP_Text status;

        readonly Dictionary<CardType, (TMP_Text Label, string Name)> typeLabels = new();
        LiveServerStatus liveServer;
        string neighborsName;

        /// <summary>Das Modell wurde im Panel gewechselt.</summary>
        public event Action<CardModel> ModelChanged;

        /// <summary>Jemand hat den Schalter "Live-Generierung" selbst umgelegt.</summary>
        public event Action SourceChangedByUser;

        public CardType SelectedType
        {
            get
            {
                if (wald != null && wald.isOn) return CardType.Wald;
                if (feld != null && feld.isOn) return CardType.Feld;
                if (haus != null && haus.isOn) return CardType.Haus;
                return CardType.Wiese;
            }
        }

        public CardModel SelectedModel => gan != null && gan.isOn ? CardModel.Gan : CardModel.Lora;

        public CardSourceMode SelectedSource =>
            live != null && live.isOn ? CardSourceMode.Live : CardSourceMode.Pregenerated;

        /// <summary>
        /// Kann der Schalter "An Nachbarn anpassen" gerade wirken? Nur bei LoRA und live:
        /// card-server nutzt die Nachbarn nur fuer das LoRA (Inpainting, SpriteGenLM
        /// vom 07.12.2026), vorgenerierte Karten stehen schon fest.
        /// </summary>
        public bool NeighborsAvailable =>
            SelectedModel == CardModel.Lora && SelectedSource == CardSourceMode.Live;

        /// <summary>Sollen beim Legen die Bilder der angrenzenden Karten mitgehen?</summary>
        public bool UseNeighbors => neighbors != null && neighbors.isOn && NeighborsAvailable;

        void Awake()
        {
            RememberLabel(CardType.Wiese, wiese);
            RememberLabel(CardType.Wald, wald);
            RememberLabel(CardType.Feld, feld);
            RememberLabel(CardType.Haus, haus);
            neighborsName = neighborsLabel != null ? neighborsLabel.text : string.Empty;

            // Die ToggleGroup schaltet GAN beim Wechsel zu LoRA aus und umgekehrt -
            // der GAN-Schalter meldet also jeden Modellwechsel.
            if (gan != null)
            {
                gan.onValueChanged.AddListener(_ =>
                {
                    UpdateSourceDisplay();
                    ModelChanged?.Invoke(SelectedModel);
                });
            }

            // SetSource stellt den Schalter ohne Ereignis - was hier ankommt, kam vom Nutzer.
            if (live != null)
            {
                live.onValueChanged.AddListener(_ =>
                {
                    UpdateSourceDisplay();
                    SourceChangedByUser?.Invoke();
                });
            }

            UpdateSourceDisplay();
        }

        /// <summary>Stellt den Quellen-Schalter, ohne <see cref="SourceChangedByUser"/> auszuloesen.</summary>
        public void SetSource(CardSourceMode source)
        {
            if (live != null)
                live.SetIsOnWithoutNotify(source == CardSourceMode.Live);
            UpdateSourceDisplay();
        }

        /// <summary>Was der Server des gewaehlten Modells kann - fuer die Kennzeichnung der Kartenarten.</summary>
        public void SetLiveServer(LiveServerStatus server)
        {
            liveServer = server;
            UpdateSourceDisplay();
        }

        /// <summary>
        /// Kommt eine Karte dieser Art bei der aktuellen Auswahl wirklich live? Nein,
        /// wenn die Quelle aus ist oder der Server die Art nicht kennt - dann wird sie
        /// vorgeneriert gelegt, wie die Beschriftung ankuendigt.
        /// </summary>
        public bool IsLive(CardType type) =>
            SelectedSource == CardSourceMode.Live && liveServer.Offers(type);

        public void ShowStatus(string message)
        {
            if (status != null)
                status.text = message;
        }

        void RememberLabel(CardType type, Toggle toggle)
        {
            var label = toggle != null ? toggle.GetComponentInChildren<TMP_Text>() : null;
            if (label != null)
                typeLabels[type] = (label, label.text);
        }

        void UpdateSourceDisplay()
        {
            bool liveMode = SelectedSource == CardSourceMode.Live;

            // Ausgeblendet statt nur unsichtbar: Dann bekommt der Status die volle Breite.
            if (liveLamp != null)
                liveLamp.SetActive(liveMode);

            foreach (var (type, (label, name)) in typeLabels)
            {
                label.text = liveMode && !liveServer.Offers(type)
                    ? string.Format(pregeneratedOnlyFormat, name)
                    : name;
            }

            UpdateNeighborsDisplay();
        }

        /// <summary>
        /// Der Nachbar-Schalter behaelt seinen Zustand, ist aber nur bei LoRA und live
        /// bedienbar. Sonst ist er ausgegraut, und darunter steht, warum.
        /// </summary>
        void UpdateNeighborsDisplay()
        {
            bool available = NeighborsAvailable;

            if (neighborsRow != null)
            {
                neighborsRow.interactable = available;
                neighborsRow.alpha = available ? 1f : 0.5f;
            }

            if (neighborsLabel == null)
                return;

            string reason = available ? null
                : SelectedModel != CardModel.Lora ? "nur " + CardModel.Lora.Label()
                : "nur bei Live-Generierung";

            neighborsLabel.text = reason == null
                ? neighborsName
                : string.Format(neighborsHintFormat, neighborsName, reason);
        }
    }
}
