using UnityEngine;

namespace DorfGen.Cards
{
    /// <summary>
    /// Woher die Kartenquelle ihre Bilder holt: Kartenordner, Server-Adressen und
    /// Zeitlimit. Liegt als eigenes Asset (Assets/Settings/Kartenquelle.asset)
    /// statt in der Szene, weil der Szenen-Builder die Szene bei jedem Neuaufbau
    /// ueberschreibt.
    /// </summary>
    /// <remarks>
    /// Die Adressen passen zu card-server aus SpriteGenLM: LoRA auf Port 8000,
    /// GAN auf Port 8001. Live laeuft dort immer nur einer der beiden Server.
    /// Ob vorgeneriert oder live, waehlt der Schalter im Kartenpanel: Er steht an,
    /// wenn der Server des gewaehlten Modells antwortet.
    /// </remarks>
    [CreateAssetMenu(fileName = "Kartenquelle", menuName = "DorfGen/Kartenquelle")]
    public sealed class CardSourceSettings : ScriptableObject
    {
        [Header("Vorgeneriert")]
        [Tooltip("Ordner mit je einem Unterordner pro Modell (lora, gan) und darin pro " +
                 "Kartenart (wiese, wald, feld). Relativ zu StreamingAssets oder als absoluter Pfad.")]
        [SerializeField] string pregeneratedFolder = "Cards";

        [Header("Live")]
        [Tooltip("Server mit dem LoRA-Modell: card-server --run <lauf>. Unity haengt ?type=<kartenart> an, " +
                 "mit 'An Nachbarn anpassen' geht ein POST mit den Nachbarkarten an dieselbe Adresse.")]
        [SerializeField] string loraEndpoint = "http://127.0.0.1:8000/generate";

        [Tooltip("Server mit dem GAN: card-server --run <lauf> --port 8001. Unity haengt ?type=<kartenart> an.")]
        [SerializeField] string ganEndpoint = "http://127.0.0.1:8001/generate";

        [Tooltip("So lange wartet das Spiel hoechstens auf eine Karte.")]
        [SerializeField, Min(1)] int liveTimeoutSeconds = 120;

        public string PregeneratedFolder => pregeneratedFolder;
        public int LiveTimeoutSeconds => liveTimeoutSeconds;

        public string Endpoint(CardModel model) => model == CardModel.Lora ? loraEndpoint : ganEndpoint;
    }
}
