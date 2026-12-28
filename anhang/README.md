# Anhang: Material zur Arbeit

Dieser Ordner enthält das Material zum Demonstrator, das die Bachelorarbeit zeigt oder auf das sie sich bezieht.
Die Arbeit beschreibt DorfGen in Abschnitt 4.3.

| Datei | Inhalt |
|---|---|
| [`spielfeld_lora.png`](spielfeld_lora.png) | Bildschirmfoto aus Abb. 1 der Arbeit: Spielfeld mit Karten des LoRA |
| [`spielfeld_gan.png`](spielfeld_gan.png) | Bildschirmfoto aus Abb. 1 der Arbeit: Spielfeld mit Karten des cDCGAN |
| [`spielfeld_lora_2026-12-26_23-39.json`](spielfeld_lora_2026-12-26_23-39.json) | gespeichertes Spielfeld mit 69 Karten des LoRA |
| [`spielfeld_gan_2026-12-26_23-39.json`](spielfeld_gan_2026-12-26_23-39.json) | gespeichertes Spielfeld mit 99 Karten des cDCGAN |

Auf beiden Bildschirmfotos und in beiden Spielfeldern sind alle Karten beim Legen live über den
Kartenserver `card-server` aus [SpriteGen](https://github.com/MoFrei98/SpriteGen) entstanden. Die Spielfelder
sind am 26.12.2026 gespeichert und zeigen eine andere Landschaft als die Bildschirmfotos.

## Spielfelder ansehen

Im Hauptmenü auf „Spielfeld laden“ klicken und eine der beiden JSON-Dateien wählen. Jede Karte steckt samt Bild in der
Datei. Modelle, Server und GPU sind dafür nicht nötig. Die trainierten Modelle sind nicht veröffentlicht, deshalb
sind die Spielfelder der einfachste Weg, echte Karten im Spiel zu sehen. Das Dateiformat beschreibt
[Tools/README.md](../Tools/README.md#gespeicherte-spielfelder).

## Bezug zum digitalen Anhang

Der digitale Anhang der Arbeit (Anhang C) enthält den Quellcode der drei Projekte als ZIP-Archive und das
Material der Auswertung. Davon gehört nur `DorfGen.zip` zu diesem Repository, und zwar als ZIP-Archiv des
Repositorys selbst.

| Im digitalen Anhang | Wo es hingehört |
|---|---|
| `DorfGen.zip` | dieses Repository |
| `SpriteGen.zip`, `Auswertung/`, `Motivzahlen/`, `anhang_lizenzen_lpc.md` | [SpriteGen](https://github.com/MoFrei98/SpriteGen): Training, Messwerte, Abbildungen der Auswertung, Lizenzen der LPC-Grafiken |
| `TrainDataGen.zip` | [TrainDataGen](https://github.com/MoFrei98/TrainDataGen): Rohbilder erzeugen und Farben angleichen |
