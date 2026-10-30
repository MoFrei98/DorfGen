# Karten aus Python anzeigen

Im Spielfeld wählst du links die Kartenart (Wiese, Wald, Feld) und die Quelle.
Die Kartenarten entsprechen den Klassen der Modelle laut Forschungsdesign
(Stand 28.10.2026). Haus ist dort vorerst gestrichen.
Ein Klick auf ein freies Feld holt ein Bild aus der gewählten Quelle und legt es
als Karte ab. Unity schneidet aus jedem PNG oder JPG die größte Wabe (Sechseck
mit Spitze oben) aus, die hineinpasst, und setzt sie genau in eine Zelle – egal
wie groß das Bild ist.

Bei quadratischen Bildern fallen dabei die vier Ecken weg und links und rechts
je ein Streifen von knapp 7 % der Breite. Wichtige Motive gehören deshalb in
die Bildmitte.

## Vorgeneriert

Unity wählt zufällig ein Bild aus

```
Assets/StreamingAssets/Cards/wiese/
Assets/StreamingAssets/Cards/wald/
Assets/StreamingAssets/Cards/feld/
```

Python legt seine Ergebnisse einfach dort ab. Neue Dateien findet Unity beim
nächsten Klick, ohne Neustart. Die `platzhalter_*.png` kannst du löschen,
sobald echte Karten da sind. Ein Neuaufbau der Szenen legt sie nur wieder an,
wenn ein Ordner ganz leer ist.

Einen anderen Ordner, zum Beispiel direkt den Ausgabeordner deines
Python-Projekts, stellst du am Objekt **Kartenquelle** unter
*Pregenerated Folder* ein: relativ zu StreamingAssets oder als absoluter Pfad.

## Live

Unity schickt pro Karte eine Anfrage an einen laufenden Python-Server:

```
GET http://127.0.0.1:8000/generate?type=wiese
```

- **Erfolg:** Status 200 mit dem Bild (PNG oder JPG) als Antwort.
- **Fehler:** Status ab 400 und eine kurze Fehlermeldung als Klartext. Sie erscheint im Panel.
- **Zeitlimit:** 120 Sekunden, einstellbar am Objekt **Kartenquelle**. Dort steht auch die Adresse.
- **Nur lokal:** Unverschlüsseltes HTTP lässt Unity nur zu `localhost` bzw. `127.0.0.1` zu.
  Für einen Server auf einem anderen Rechner braucht es HTTPS.

Zum Ausprobieren gibt es einen Beispielserver. Er liefert nach einer Sekunde
Wartezeit ein vorgeneriertes Bild:

```
python Tools/card_server_example.py
```

Für den echten Generator ersetzt du darin nur `generate_card()`.
