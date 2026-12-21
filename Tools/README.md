# Karten aus Python anzeigen

Im Spielfeld wählst du links die Kartenart (Wiese, Wald, Feld, Haus) und das Modell (LoRA-Diffusion
oder GAN-Baseline). Die Kartenarten entsprechen den Klassen der Modelle laut Forschungsdesign
(Entscheidung vom 09.11.2026).
Live liefert `card-server` aus SpriteGenLM Haus seit dem 19.11.2026 (`haus` in `configs/game.yaml`),
sofern der Lauf die Klasse kennt: ab `gan-sdxl-001` und `lora-sdxl-001`. Ältere Läufe kennen Haus nicht.
Das liest das Spiel aus der Statusseite des Servers und schreibt im Live-Modus „nur vorgeneriert“ unter
Haus; ein Klick legt dann eine vorgenerierte Haus-Karte. Vorgeneriert liegen für Haus Platzhalter, bis
`export-cards` echte Karten ablegt.
Ein Klick auf ein freies Feld holt ein Bild des gewählten Modells und legt es
als Karte ab. Unity schneidet aus jedem PNG oder JPG die größte Wabe (Sechseck
mit Spitze oben) aus, die hineinpasst, und setzt sie genau in eine Zelle – egal
wie groß das Bild ist.

Bei quadratischen Bildern fallen dabei die vier Ecken weg und links und rechts
je ein Streifen von knapp 7 % der Breite. Wichtige Motive gehören deshalb in
die Bildmitte.

Ob die Modelle ihre Karten vorgeneriert aus Ordnern oder live von einem Server
liefern, wählt im Spiel der Schalter **Live-Generierung** im Kartenpanel. Beim
Start, bei jedem Modellwechsel und danach alle 3 s prüft das Spiel kurz die
Statusseite des Servers (höchstens 2 s): Antwortet der Server des gewählten
Modells, steht der Schalter an, sonst aus. Ein Server darf also auch erst nach
dem Spiel starten. Kartenordner, Server-Adressen und Zeitlimit stehen im
Asset `Assets/Settings/Kartenquelle.asset`. Das Asset liegt außerhalb der Szene
und übersteht deshalb den Neuaufbau der Szenen.

## Vorgeneriert

Unity wählt zufällig ein Bild aus dem Ordner von Modell und Kartenart:

```
Assets/StreamingAssets/Cards/lora/wiese/
Assets/StreamingAssets/Cards/lora/wald/
Assets/StreamingAssets/Cards/lora/feld/
Assets/StreamingAssets/Cards/lora/haus/
Assets/StreamingAssets/Cards/gan/wiese/
Assets/StreamingAssets/Cards/gan/wald/
Assets/StreamingAssets/Cards/gan/feld/
Assets/StreamingAssets/Cards/gan/haus/
```

Python legt seine Ergebnisse einfach dort ab, je Modell in dessen Ordner. Mit
SpriteGenLM etwa:

```
export-cards --run lora-001 --out <Spiel>/Assets/StreamingAssets/Cards/lora
export-cards --run gan-001  --out <Spiel>/Assets/StreamingAssets/Cards/gan
```

Neue Dateien findet Unity beim nächsten Klick, ohne Neustart. Die
`platzhalter_*.png` kannst du löschen, sobald echte Karten da sind. Ein
Neuaufbau der Szenen legt sie nur wieder an, wenn ein Ordner ganz leer ist. Ein
Abzeichen oben in der Wabe zeigt, zu welchem Modell ein Platzhalter gehört:
blau für LoRA, terrakotta für GAN.

Einen anderen Ordner, zum Beispiel direkt den Ausgabeordner deines
Python-Projekts, stellst du im Asset **Kartenquelle** unter
*Pregenerated Folder* ein: relativ zu StreamingAssets oder als absoluter Pfad.
Darin erwartet Unity dieselben Unterordner `lora/` und `gan/`.

## Live

Jedes Modell hat einen eigenen Port. Unity schickt pro Karte eine Anfrage an
den Server des gewählten Modells:

```
GET http://127.0.0.1:8000/generate?type=wiese    LoRA-Diffusion
GET http://127.0.0.1:8001/generate?type=wiese    GAN-Baseline
```

- **Erfolg:** Status 200 mit dem Bild (PNG oder JPG) als Antwort.
- **Fehler:** Status ab 400 und eine kurze Fehlermeldung als Klartext. Sie erscheint im Panel,
  zusammen mit dem Namen des Modells.
- **Zeitlimit:** 120 Sekunden, einstellbar im Asset **Kartenquelle**. Dort stehen auch die Adressen.
- **Nur lokal:** Unverschlüsseltes HTTP lässt das Spiel nur zu `localhost` bzw. `127.0.0.1` zu.
  Für einen Server auf einem anderen Rechner braucht es HTTPS. „Szenen neu aufbauen“ stellt dafür
  in den Player Settings *Allow downloads over HTTP* auf *Always allowed*, denn laut Unity-Doku
  sperrt „Not allowed“ HTTP ohne Ausnahme, also auch zu localhost.

Mit SpriteGenLM läuft immer nur einer der beiden Server (Entscheidung dort vom
04.11.2026), damit sich die Modelle nicht GPU und Grafikspeicher teilen:

```
card-server --run lora-hex-001              LoRA auf Port 8000
card-server --run gan-hex-001 --port 8001   GAN auf Port 8001
```

Zum Wechseln den laufenden Server mit Strg+C beenden, den anderen starten und im
Panel dasselbe Modell wählen. Läuft für das gewählte Modell kein Server, nennt
das Panel den Befehl, der ihn startet.

### Statusseite: welches Modell läuft?

Vor jeder Karte fragt das Spiel `GET /` ab. `card-server` antwortet dort mit
einer Zeile wie

```
SpriteGen-Kartenserver: Lauf gan-hex-001 (gan), Schritt 5000
```

Steht in den Klammern ein anderes Modell als das gewählte, lehnt das Spiel die
Karte ab. Das passiert etwa, wenn ein GAN-Server ohne `--port 8001` auf dem
LoRA-Port gestartet wurde – sonst läge unbemerkt eine GAN-Karte unter LoRA.
Server ohne diese Zeile (`card-server --solid`, fremde Server) werden nicht
geprüft. Ändert sich das Format der Zeile in SpriteGenLM, muss `StatusPattern`
in `HttpCardSource.cs` mitziehen.

Darunter listet `card-server` je Kartenart eine eingerückte Zeile, etwa
`  wiese: wiese`, ohne passende Klasse `  haus: kein Modell`. Kartenarten, die
fehlen oder „kein Modell“ haben, kennzeichnet das Panel im Live-Modus mit „nur
vorgeneriert“ und legt sie vorgeneriert. Das Spiel liest die Liste beim Start,
bei jedem Modellwechsel und danach alle 3 s. Ein Neustart mit einem Lauf, der
Haus kennt, kommt also ohne Modellwechsel an. Server ohne diese Zeilen, etwa der
Beispielserver, werden nicht eingeschränkt.

Hält ein Server später beide Modelle, reicht es, die beiden Adressen im Asset
**Kartenquelle** auf denselben Server zu setzen, etwa
`http://127.0.0.1:8000/generate?model=lora` und `…?model=gan`. Unity hängt
`type` dann mit `&` an.

Zum Ausprobieren ohne Modell gibt es einen Beispielserver. Er liefert nach einer
Sekunde Wartezeit ein vorgeneriertes Bild des Modells, wählt den Port passend
dazu und hat dieselbe Statusseite wie `card-server`. Nachbarn nimmt er per
`POST` an, nutzt sie aber nicht (`X-Neighbor-Mode: ignored`):

```
python Tools/card_server_example.py --model lora
python Tools/card_server_example.py --model gan
```

Für den echten Generator ersetzt du darin nur `generate_card()`.

### Nachbarn: nur LoRA

Steht im Panel **An Nachbarn anpassen** an (nur bei LoRA live), schickt das
Spiel die Bilder der angrenzenden Karten mit. Statt `GET` geht dann ein `POST`
an dieselbe Adresse:

```
POST http://127.0.0.1:8000/generate
Content-Type: application/json

{"type": "wald", "neighbors": {"e": "<PNG base64>", "nw": "<PNG base64>"}}
```

- **Richtungen:** `e`, `ne`, `nw`, `w`, `sw`, `se`, gegen den Uhrzeigersinn ab
  rechts, Norden oben (`HexDirection.cs`, in SpriteGenLM `DIRECTIONS` in
  `neighbors.py`). Nur belegte Zellen, jede höchstens einmal.
- **Bilder:** je Nachbar genau die Bytes, aus denen seine Karte entstand, also
  PNG oder JPG wie geliefert. Karten, die noch laden, fehlen. Liegt daneben
  keine fertige Karte, etwa bei der ersten auf dem leeren Spielfeld, bleibt es
  beim `GET`.
- **Antwort:** das Bild wie beim `GET`, dazu die Köpfe `X-Neighbor-Mode`
  (`inpaint`: angepasst, `ignored`: angekommen, aber nicht genutzt, `none`) und
  `X-Neighbors` mit den Richtungen, die ankamen. Daraus schreibt das Spiel
  „an 2 Nachbarn angepasst“ bzw. „Der Server hat die Nachbarn nicht genutzt“.
- **Ältere Server:** Antwortet ein Server auf `POST` mit 405 oder 501, nennt das
  Panel, dass er keine Nachbarn annimmt.

`card-server` malt die Karte beim LoRA in die Ränder der Nachbarn hinein
(Inpainting). Das GAN kann das nicht, im Spiel ist der Schalter dort ausgegraut.

## Gespeicherte Spielfelder

„Speichern“ im Panel schreibt das Spielfeld als JSON (UTF-8,
`PlayfieldFile.cs`). So lassen sich gelegte Landschaften auch in Python
auswerten, etwa wie LoRA- und GAN-Karten nebeneinander wirken.

```json
{
    "format": "dorfgen-spielfeld",
    "version": 1,
    "saved": "2026-12-21T17:37:36+01:00",
    "view": { "x": 4.5, "y": -2.0, "size": 4.0 },
    "cards": [
        { "x": 5, "y": -3, "type": "haus", "model": "gan", "source": "pregenerated", "image": "iVBORw0KGgo…" }
    ]
}
```

- **`x`, `y`:** Zelle im Wabengitter mit Spitze oben. Ungerade Zeilen (`y`)
  sind um eine halbe Wabe nach rechts versetzt, wie in Unity
  (`PlayfieldState.cs`). Die Nachbarn liegen also je nach Zeile verschieden.
- **`type`, `model`, `source`:** Kennungen klein geschrieben: `type` `wiese`,
  `wald`, `feld` oder `haus`, `model` `lora` oder `gan`, `source` `live` oder
  `pregenerated`.
- **`image`:** genau die Bytes, aus denen die Karte entstand (PNG oder JPG),
  als Base64.
- **`view`:** Mitte und halbe Bildhöhe der Ansicht in Waben. Beim Laden stellt
  das Spiel sie wieder her.

Karten, die beim Speichern noch laden, fehlen. Beim Laden überspringt das Spiel
Karten mit unbekannter Kennung, kaputtem Bild oder einer schon belegten Zelle.
Dateien mit höherer `version` lehnt es ab.

```python
import base64, json
from pathlib import Path

feld = json.loads(Path("spielfeld.json").read_text(encoding="utf-8"))
for karte in feld["cards"]:
    name = f"{karte['x']}_{karte['y']}_{karte['model']}_{karte['type']}.png"
    Path(name).write_bytes(base64.b64decode(karte["image"]))
```
