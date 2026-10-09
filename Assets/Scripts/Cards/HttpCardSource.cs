using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace DorfGen.Cards
{
    /// <summary>
    /// Live-Karten von einem lokalen Python-Server: <c>GET &lt;endpoint&gt;?type=natur</c>
    /// muss mit einem PNG oder JPG antworten. Ein lauffaehiges Beispiel liegt
    /// unter <c>Tools/card_server_example.py</c>.
    /// </summary>
    /// <remarks>
    /// Unity erlaubt unverschluesseltes HTTP nur zu localhost bzw. 127.0.0.1.
    /// Fuer einen Server auf einem anderen Rechner braucht es HTTPS oder die
    /// Player-Einstellung "Allow downloads over HTTP".
    /// </remarks>
    public sealed class HttpCardSource : ICardSource
    {
        /// <summary>So viel einer Fehlerantwort landet hoechstens in der Meldung.</summary>
        const int MaxErrorBodyLength = 200;

        readonly string endpoint;
        readonly int timeoutSeconds;

        public HttpCardSource(string endpoint, int timeoutSeconds)
        {
            this.endpoint = endpoint;
            this.timeoutSeconds = timeoutSeconds;
        }

        public async Awaitable<byte[]> LoadAsync(CardType type, CancellationToken cancellationToken)
        {
            char separator = endpoint.Contains('?') ? '&' : '?';
            string url = $"{endpoint}{separator}type={UnityWebRequest.EscapeURL(type.Id())}";

            using var request = UnityWebRequest.Get(url);
            request.timeout = timeoutSeconds;

            using (cancellationToken.Register(request.Abort))
                await request.SendWebRequest();

            cancellationToken.ThrowIfCancellationRequested();

            if (request.result == UnityWebRequest.Result.ConnectionError)
                throw new CardSourceException($"Live-Generator nicht erreichbar ({endpoint}): {request.error}");

            if (request.result != UnityWebRequest.Result.Success)
            {
                string body = request.downloadHandler.text ?? string.Empty;
                if (body.Length > MaxErrorBodyLength)
                    body = body.Substring(0, MaxErrorBodyLength) + "...";

                throw new CardSourceException($"Live-Generator meldet Fehler {request.responseCode}: {body}");
            }

            var data = request.downloadHandler.data;
            if (data == null || data.Length == 0)
                throw new CardSourceException("Live-Generator hat ein leeres Bild geliefert.");

            return data;
        }
    }
}
