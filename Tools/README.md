# Karten aus Python anzeigen

Im Spielfeld wählst du links die Kartenart (Wiese, Wald, Feld) und das Modell (LoRA-Diffusion oder
GAN-Baseline). Die Kartenarten entsprechen den Klassen der Modelle laut Forschungsdesign
(Stand 28.10.2026). Haus ist dort vorerst gestrichen.
Ein Klick auf ein freies Feld holt ein Bild des gewählten Modells und legt es
als Karte ab. Unity schneidet aus jedem PNG oder JPG die größte Wabe (Sechseck
mit Spitze oben) aus, die hineinpasst, und setzt sie genau in eine Zelle – egal
wie groß das Bild ist.

Bei quadratischen Bildern fallen dabei die vier Ecken weg und links und rechts
je ein Streifen von knapp 7 % der Breite. Wichtige Motive gehören deshalb in
die Bildmitte.

Ob die Modelle ihre Karten vorgeneriert aus Ordnern oder live von einem Server
liefern, stellst du am Objekt **Kartenquelle** in der Szene `Playfield` unter
*Source* ein. Standard ist „Vorgeneriert“.

## Vorgeneriert

Unity wählt zufällig ein Bild aus dem Ordner von Modell und Kartenart:

```
Assets/StreamingAssets/Cards/lora/wiese/
Assets/StreamingAssets/Cards/lora/wald/
Assets/StreamingAssets/Cards/lora/feld/
Assets/StreamingAssets/Cards/gan/wiese/
Assets/StreamingAssets/Cards/gan/wald/
Assets/StreamingAssets/Cards/gan/feld/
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
Python-Projekts, stellst du am Objekt **Kartenquelle** unter
*Pregenerated Folder* ein: relativ zu StreamingAssets oder als absoluter Pfad.
Darin erwartet Unity dieselben Unterordner `lora/` und `gan/`.

## Live

Jedes Modell hat einen eigenen Server. Unity schickt pro Karte eine Anfrage an
den Server des gewählten Modells:

```
GET http://127.0.0.1:8000/generate?type=wiese    LoRA-Diffusion
GET http://127.0.0.1:8001/generate?type=wiese    GAN-Baseline
```

- **Erfolg:** Status 200 mit dem Bild (PNG oder JPG) als Antwort.
- **Fehler:** Status ab 400 und eine kurze Fehlermeldung als Klartext. Sie erscheint im Panel,
  zusammen mit dem Namen des Modells.
- **Zeitlimit:** 120 Sekunden, einstellbar am Objekt **Kartenquelle**. Dort stehen auch die Adressen.
- **Nur lokal:** Unverschlüsseltes HTTP lässt Unity nur zu `localhost` bzw. `127.0.0.1` zu.
  Für einen Server auf einem anderen Rechner braucht es HTTPS.

Mit SpriteGenLM laufen dafür zwei Server nebeneinander:

```
card-server --run lora-001
card-server --run gan-001 --port 8001
```

Hält ein Server später beide Modelle, reicht es, die beiden Adressen am Objekt
**Kartenquelle** auf denselben Server zu setzen, etwa
`http://127.0.0.1:8000/generate?model=lora` und `…?model=gan`. Unity hängt
`type` dann mit `&` an.

Zum Ausprobieren gibt es einen Beispielserver. Er liefert nach einer Sekunde
Wartezeit ein vorgeneriertes Bild des Modells, den Port wählt er passend dazu:

```
python Tools/card_server_example.py --model lora
python Tools/card_server_example.py --model gan
```

Für den echten Generator ersetzt du darin nur `generate_card()`.
