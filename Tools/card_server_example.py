"""Beispiel-Server fuer den Live-Modus von DorfGen.

Unity fragt pro Karte  GET http://127.0.0.1:<port>/generate?type=<wiese|wald|feld|haus>
und erwartet als Antwort ein PNG oder JPG. Jedes Modell hat einen eigenen Server:
LoRA auf Port 8000, GAN auf Port 8001 (Adressen am Objekt Kartenquelle im Spiel).
Dieser Server liefert zum Testen zufaellig eines der vorgenerierten Bilder des
Modells - den echten Generator haengst du in generate_card() ein, der Rest kann
so bleiben.

Steht im Spiel "An Nachbarn anpassen" an (nur LoRA), kommt die Anfrage als
POST /generate mit JSON: {"type": "wald", "neighbors": {"e": "<PNG base64>", ...}},
Richtungen e, ne, nw, w, sw, se. Dieser Server nimmt sie an, nutzt die Nachbarn
aber nicht und sagt das im Antwortkopf X-Neighbor-Mode: ignored. card-server aus
SpriteGenLM malt die Karte beim LoRA in die Raender der Nachbarn hinein (inpaint).

    python Tools/card_server_example.py [--model lora|gan] [--port <port>] [--delay 1.0] [--cards <ordner>]

Nur Python-Standardbibliothek, keine Installation noetig.
"""

import argparse
import base64
import binascii
import json
import random
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlparse

CARD_TYPES = ("wiese", "wald", "feld", "haus")
DIRECTIONS = ("e", "ne", "nw", "w", "sw", "se")  # wie HexDirection.cs im Spiel
MAX_BODY = 32 * 1024 * 1024  # sechs Nachbarn als PNG, auch bei grossen Karten weit darunter
MODEL_PORTS = {"lora": 8000, "gan": 8001}  # wie die Adressen am Objekt Kartenquelle
IMAGE_TYPES = {".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg"}
DEFAULT_CARDS_DIR = Path(__file__).resolve().parent.parent / "Assets" / "StreamingAssets" / "Cards"


def generate_card(card_type: str, cards_dir: Path) -> tuple[bytes, str]:
    """Liefert (Bilddaten, Content-Type) fuer eine Karte der Art card_type.

    Hier den echten Generator einhaengen, etwa so:

        image = pipeline(prompt_for(card_type)).images[0]   # PIL.Image
        buffer = io.BytesIO()
        image.save(buffer, format="PNG")
        return buffer.getvalue(), "image/png"
    """
    folder = cards_dir / card_type
    candidates = [p for p in folder.glob("*") if p.suffix.lower() in IMAGE_TYPES]
    if not candidates:
        raise FileNotFoundError(f"keine Bilder in {folder}")

    path = random.choice(candidates)
    return path.read_bytes(), IMAGE_TYPES[path.suffix.lower()]


class CardRequestHandler(BaseHTTPRequestHandler):
    cards_dir = DEFAULT_CARDS_DIR
    model = "lora"
    delay = 0.0

    def do_GET(self):
        url = urlparse(self.path)
        if url.path == "/":
            # Statusseite im Format von card-server (SpriteGenLM). Unity liest daraus
            # das Modell und lehnt Karten ab, wenn auf dem Port das falsche laeuft.
            self._send_text(200, f"SpriteGen-Kartenserver: Lauf beispiel ({self.model}), Schritt 0")
            return
        if url.path != "/generate":
            self._send_text(404, "Unbekannter Pfad - erwartet wird /generate?type=<kartenart>")
            return

        self._send_card(parse_qs(url.query).get("type", [""])[0], {})

    def do_POST(self):
        """Karte mit den Bildern der Nachbarzellen, wie card-server aus SpriteGenLM."""
        if urlparse(self.path).path != "/generate":
            self._send_text(404, "Unbekannter Pfad - erwartet wird POST /generate")
            return

        length = int(self.headers.get("Content-Length") or 0)
        if length > MAX_BODY:
            self._send_text(413, f"Anfrage zu gross ({length} Bytes)")
            return
        try:
            body = json.loads(self.rfile.read(length) or b"{}")
            neighbors = {direction: base64.b64decode(text, validate=True)
                         for direction, text in (body.get("neighbors") or {}).items()}
        except (ValueError, AttributeError, TypeError, binascii.Error) as error:
            self._send_text(400, f"Anfrage ist kein gueltiges JSON mit PNG-Nachbarn: {error}")
            return

        unknown = sorted(set(neighbors) - set(DIRECTIONS))
        if unknown:
            self._send_text(400, f"Unbekannte Richtung {', '.join(unknown)}, erlaubt: {', '.join(DIRECTIONS)}")
            return

        self._send_card(str(body.get("type") or ""), neighbors)

    def _send_card(self, card_type: str, neighbors: dict[str, bytes]):
        if card_type not in CARD_TYPES:
            self._send_text(400, f"Unbekannte Kartenart '{card_type}', erlaubt: {', '.join(CARD_TYPES)}")
            return

        try:
            time.sleep(self.delay)  # simuliert die Rechenzeit eines echten Modells
            data, content_type = generate_card(card_type, self.cards_dir)
        except Exception as error:  # Unity zeigt den Text im Panel an
            self._send_text(500, f"Generierung fehlgeschlagen: {error}")
            return

        # Die Nachbarn kommen an, dieser Server nutzt sie aber nicht. Das Spiel zeigt
        # dann "Der Server hat die Nachbarn nicht genutzt".
        arrived = [direction for direction in DIRECTIONS if direction in neighbors]
        if arrived:
            print(f"{card_type}: Nachbarn {','.join(arrived)} angekommen, nicht genutzt")

        self.send_response(200)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("X-Neighbor-Mode", "ignored" if arrived else "none")
        self.send_header("X-Neighbors", ",".join(arrived))
        self.end_headers()
        self.wfile.write(data)

    def _send_text(self, status: int, message: str):
        body = message.encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "text/plain; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)


def main():
    parser = argparse.ArgumentParser(description="Beispiel-Server fuer den Live-Modus von DorfGen.")
    parser.add_argument("--model", choices=sorted(MODEL_PORTS), default="lora",
                        help="liefert die vorgenerierten Bilder dieses Modells, Standard lora")
    parser.add_argument("--port", type=int, help="Standard 8000 fuer lora, 8001 fuer gan")
    parser.add_argument("--delay", type=float, default=1.0, help="kuenstliche Wartezeit in Sekunden")
    parser.add_argument("--cards", type=Path, default=DEFAULT_CARDS_DIR,
                        help="Ordner mit je einem Unterordner pro Modell und darin pro Kartenart")
    args = parser.parse_args()
    port = args.port or MODEL_PORTS[args.model]

    CardRequestHandler.cards_dir = args.cards / args.model
    CardRequestHandler.model = args.model
    CardRequestHandler.delay = args.delay

    server = ThreadingHTTPServer(("127.0.0.1", port), CardRequestHandler)
    print(f"DorfGen-Kartenserver ({args.model}): http://127.0.0.1:{port}/generate?type=wiese  (Strg+C beendet)")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
