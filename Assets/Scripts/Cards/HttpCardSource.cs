using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using DorfGen.Playfield;
using UnityEngine;
using UnityEngine.Networking;

namespace DorfGen.Cards
{
    /// <summary>
    /// Live-Karten von einem lokalen Python-Server, passend zu card-server aus
    /// SpriteGenLM: <c>GET &lt;endpoint&gt;?type=wiese</c> muss mit einem PNG oder JPG
    /// antworten. Mit Nachbarkarten geht die Anfrage als <c>POST</c> mit JSON an
    /// dieselbe Adresse. Ein lauffaehiges Beispiel ohne Modell liegt unter
    /// <c>Tools/card_server_example.py</c>.
    /// </summary>
    /// <remarks>
    /// Vor jeder Karte fragt die Quelle die Statusseite des Servers ab (<c>GET /</c>).
    /// Meldet sie ein anderes Modell als erwartet - etwa einen GAN-Server, der ohne
    /// <c>--port 8001</c> auf dem LoRA-Port gestartet wurde -, wird die Karte
    /// abgelehnt. Sonst laege im Spiel unbemerkt eine GAN-Karte unter LoRA.
    ///
    /// Unverschluesseltes HTTP nur zu localhost bzw. 127.0.0.1. Fuer einen Server auf
    /// einem anderen Rechner braucht es HTTPS.
    /// </remarks>
    public sealed class HttpCardSource : ICardSource
    {
        /// <summary>So viel einer Fehlerantwort landet hoechstens in der Meldung.</summary>
        const int MaxErrorBodyLength = 200;

        /// <summary>Standardport von card-server (server.port in configs/game.yaml von SpriteGenLM).</summary>
        const int DefaultServerPort = 8000;

        /// <summary>
        /// So lange wartet die Pruefung "laeuft der Server?" hoechstens. Auf localhost
        /// antwortet card-server in Millisekunden, laenger hiesse: Er laedt noch.
        /// </summary>
        const int ProbeTimeoutSeconds = 2;

        /// <summary>
        /// Erste Zeile der Statusseite von card-server, etwa
        /// "SpriteGen-Kartenserver: Lauf lora-hex-001 (lora), Schritt 4000".
        /// </summary>
        static readonly Regex StatusPattern = new(@"Lauf (?<run>\S+) \((?<model>\w+)\), Schritt (?<step>\d+)");

        /// <summary>
        /// Eingerueckte Zeile der Statusseite je Kartenart: "  wiese: wiese". Das "\r?"
        /// laesst auch Windows-Zeilenenden zu - "$" greift in .NET nur vor "\n".
        /// </summary>
        static readonly Regex CardTypeLine =
            new(@"^[ \t]+(?<type>[\w-]+):[ \t]*(?<classes>[^\r\n]*)\r?$", RegexOptions.Multiline);

        /// <summary>So nennt card-server eine Kartenart, fuer die der Lauf keine Klasse hat.</summary>
        const string NoModel = "kein Modell";

        readonly string endpoint;
        readonly string statusUrl;
        readonly int port;
        readonly int timeoutSeconds;
        readonly CardModel model;
        readonly string configError;

        public HttpCardSource(string endpoint, int timeoutSeconds, CardModel model)
        {
            this.endpoint = endpoint;
            this.timeoutSeconds = timeoutSeconds;
            this.model = model;

            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
            {
                configError = $"Ungueltige Server-Adresse '{endpoint}'.";
                return;
            }

            port = uri.Port;
            statusUrl = $"{uri.Scheme}://{uri.Authority}/";

            // Die Player-Einstellung erlaubt HTTP, damit 127.0.0.1 erreichbar ist.
            // Fremde Rechner bleiben trotzdem nur ueber HTTPS zugelassen.
            if (uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback)
                configError = $"Unverschluesseltes HTTP nur zu 127.0.0.1 oder localhost, nicht zu {uri.Host}. " +
                              "Fuer andere Rechner HTTPS verwenden.";
        }

        public async Awaitable<byte[]> LoadAsync(CardType type, CancellationToken cancellationToken)
        {
            var (image, _) = await GenerateAsync(type, null, cancellationToken);
            return image;
        }

        /// <summary>
        /// Holt eine Karte vom Server. Mit <paramref name="neighbors"/> gehen die Bilder
        /// der angrenzenden Karten mit (<c>POST</c>, JSON wie in <see cref="BuildRequestBody"/>),
        /// damit das LoRA die neue Karte in deren Raender hineinmalt. Ohne Nachbarn
        /// bleibt es beim <c>GET</c> - so geht es auch mit Servern, die kein POST kennen.
        /// </summary>
        /// <exception cref="CardSourceException">Wenn der Server kein Bild liefert.</exception>
        public async Awaitable<(byte[] Image, NeighborUse Neighbors)> GenerateAsync(CardType type,
            IReadOnlyDictionary<HexDirection, byte[]> neighbors, CancellationToken cancellationToken)
        {
            if (configError != null)
                throw new CardSourceException(configError);

            await CheckServerAsync(cancellationToken);

            int sent = CountImages(neighbors);
            using var request = sent > 0 ? NeighborRequest(type, neighbors) : TypeRequest(type);
            request.timeout = timeoutSeconds;
            await SendAsync(request, cancellationToken);

            if (request.result == UnityWebRequest.Result.ConnectionError)
                throw new CardSourceException(Unreachable(request.error));

            if (request.result != UnityWebRequest.Result.Success)
            {
                // http.server antwortet ohne do_POST mit 501: card-server vor dem 07.12.2026.
                if (sent > 0 && request.responseCode is 405 or 501)
                    throw new CardSourceException(
                        $"Server auf Port {port} nimmt keine Nachbarn an (Fehler {request.responseCode}). " +
                        "card-server aus SpriteGenLM aktualisieren oder 'An Nachbarn anpassen' ausschalten.");

                string body = request.downloadHandler.text ?? string.Empty;
                if (body.Length > MaxErrorBodyLength)
                    body = body.Substring(0, MaxErrorBodyLength) + "...";

                throw new CardSourceException($"Server meldet Fehler {request.responseCode}: {body}");
            }

            var data = request.downloadHandler.data;
            if (data == null || data.Length == 0)
                throw new CardSourceException("Server hat ein leeres Bild geliefert.");

            var use = NeighborUse.FromHeaders(request.GetResponseHeader("X-Neighbor-Mode"),
                request.GetResponseHeader("X-Neighbors"), sent);
            return (data, use);
        }

        UnityWebRequest TypeRequest(CardType type)
        {
            char separator = endpoint.Contains('?') ? '&' : '?';
            return UnityWebRequest.Get($"{endpoint}{separator}type={UnityWebRequest.EscapeURL(type.Id())}");
        }

        UnityWebRequest NeighborRequest(CardType type, IReadOnlyDictionary<HexDirection, byte[]> neighbors)
        {
            var body = Encoding.UTF8.GetBytes(BuildRequestBody(type, neighbors));
            var request = new UnityWebRequest(endpoint, UnityWebRequest.kHttpVerbPOST,
                new DownloadHandlerBuffer(), new UploadHandlerRaw(body));
            request.SetRequestHeader("Content-Type", "application/json");
            return request;
        }

        /// <summary>
        /// Rumpf fuer <c>POST /generate</c> wie in server.py von SpriteGenLM:
        /// <c>{"type":"wald","neighbors":{"e":"&lt;PNG base64&gt;","nw":"..."}}</c>. Je Richtung
        /// die Bytes, aus denen die Nachbarkarte entstand - PNG oder JPG, card-server
        /// schneidet daraus wie das Spiel die groesste Wabe. Leere Eintraege fehlen.
        /// </summary>
        public static string BuildRequestBody(CardType type, IReadOnlyDictionary<HexDirection, byte[]> neighbors)
        {
            var json = new StringBuilder();
            json.Append("{\"type\":\"").Append(type.Id()).Append("\",\"neighbors\":{");

            bool first = true;
            foreach (HexDirection direction in Enum.GetValues(typeof(HexDirection)))
            {
                if (neighbors == null || !neighbors.TryGetValue(direction, out var image) || image is not { Length: > 0 })
                    continue;

                if (!first)
                    json.Append(',');
                first = false;

                json.Append('"').Append(direction.Id()).Append("\":\"")
                    .Append(Convert.ToBase64String(image)).Append('"');
            }

            return json.Append("}}").ToString();
        }

        static int CountImages(IReadOnlyDictionary<HexDirection, byte[]> neighbors) =>
            neighbors?.Values.Count(image => image is { Length: > 0 }) ?? 0;

        /// <summary>
        /// Antwortet auf diesem Port ein Server mit dem erwarteten Modell, und welche
        /// Kartenarten kann er? Fuer den Schalter "Live-Generierung" und die Kennzeichnung
        /// der Kartenarten im Panel. Wartet nur kurz: Ein Server, der gerade noch sein
        /// Modell laedt, gilt als nicht erreichbar.
        /// </summary>
        public async Awaitable<LiveServerStatus> ProbeAsync(CancellationToken cancellationToken)
        {
            if (configError != null)
                return LiveServerStatus.Unreachable;

            using var request = UnityWebRequest.Get(statusUrl);
            request.timeout = ProbeTimeoutSeconds;

            try
            {
                await SendAsync(request, cancellationToken);
            }
            catch (CardSourceException)
            {
                return LiveServerStatus.Unreachable;
            }

            switch (request.result)
            {
                case UnityWebRequest.Result.Success:
                    string status = request.downloadHandler.text;

                    // Laeuft auf dem Port das andere Modell, ist "unser" Server nicht da.
                    if (TryParseStatus(status, out string running, out _) && running != model.Id())
                        return LiveServerStatus.Unreachable;

                    return new LiveServerStatus(true, ParseCardTypes(status));

                case UnityWebRequest.Result.ProtocolError:
                    // Antwortet, nur ohne Statusseite - etwa ein eigener Server.
                    return new LiveServerStatus(true, null);

                default:
                    return LiveServerStatus.Unreachable;
            }
        }

        /// <summary>
        /// Liest aus der Statusseite von card-server, welche Kartenarten der laufende
        /// Lauf erzeugen kann. Je Art steht dort eine eingerueckte Zeile, etwa
        /// "  wiese: wiese", ohne Modell "  haus: kein Modell". Arten, die in game.yaml
        /// fehlen, stehen gar nicht da. Ohne solche Zeilen null: Dann ist unbekannt,
        /// was der Server kann.
        /// </summary>
        public static IReadOnlyCollection<string> ParseCardTypes(string status)
        {
            var offered = new HashSet<string>();
            bool listed = false;

            foreach (Match line in CardTypeLine.Matches(status ?? string.Empty))
            {
                listed = true;
                if (line.Groups["classes"].Value.Trim() != NoModel)
                    offered.Add(line.Groups["type"].Value);
            }

            return listed ? offered : null;
        }

        /// <summary>
        /// Prueft ueber die Statusseite, ob auf diesem Port das erwartete Modell
        /// laeuft. Server ohne lesbare Statusseite (Beispielserver aelterer Fassung,
        /// card-server --solid) werden durchgelassen.
        /// </summary>
        async Awaitable CheckServerAsync(CancellationToken cancellationToken)
        {
            using var request = UnityWebRequest.Get(statusUrl);
            request.timeout = timeoutSeconds;
            await SendAsync(request, cancellationToken);

            if (request.result == UnityWebRequest.Result.ConnectionError)
                throw new CardSourceException(Unreachable(request.error));

            if (request.result != UnityWebRequest.Result.Success)
                return;

            if (TryParseStatus(request.downloadHandler.text, out string running, out string run)
                && running != model.Id())
            {
                throw new CardSourceException(
                    $"Auf Port {port} laeuft {ModelName(running)} (Lauf {run}), nicht {ModelName(model.Id())}. " +
                    $"Server beenden und card-server --run <lauf>{PortArgument} starten.");
            }
        }

        /// <summary>Liest Modell und Lauf aus der Statusseite von card-server.</summary>
        public static bool TryParseStatus(string status, out string model, out string run)
        {
            var match = StatusPattern.Match(status ?? string.Empty);
            model = match.Success ? match.Groups["model"].Value : null;
            run = match.Success ? match.Groups["run"].Value : null;
            return match.Success;
        }

        static async Awaitable SendAsync(UnityWebRequest request, CancellationToken cancellationToken)
        {
            try
            {
                using (cancellationToken.Register(request.Abort))
                    await request.SendWebRequest();
            }
            catch (InvalidOperationException e) when (e.Message.Contains("Insecure connection"))
            {
                throw new CardSourceException("Unity blockiert unverschluesseltes HTTP. " +
                                              "'DorfGen > Szenen neu aufbauen' erlaubt es.", e);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

        string PortArgument => port == DefaultServerPort ? string.Empty : $" --port {port}";

        string Unreachable(string error)
        {
            if (error != null && error.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0)
                return $"Server auf Port {port} antwortet nicht innerhalb von {timeoutSeconds} s.";

            return $"Kein Server auf Port {port}. Live laeuft immer nur ein Server: " +
                   $"laufenden beenden, dann card-server --run <lauf>{PortArgument} starten.";
        }

        static string ModelName(string id) => id switch
        {
            "lora" => "LoRA",
            "gan" => "GAN",
            _ => id,
        };
    }
}
