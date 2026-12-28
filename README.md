# DorfGen

Unity-Demonstrator zur Bachelorarbeit **„Stilkonsistente Generierung von 2D-Pixel-Art-Tile-Sprites:
LoRA-Finetuning im Vergleich zu einer GAN-Baseline“**.

In DorfGen entsteht Karte für Karte eine Landschaft aus Waben. Die Bilder der Karten liefern die beiden Modelle der
Arbeit, ein mit LoRA feinabgestimmtes Stable Diffusion 1.5 und ein cDCGAN, live beim Legen oder vorab erzeugt.
Der Demonstrator zeigt, dass sich beide Modelle über dieselbe Schnittstelle in ein Spiel einbinden lassen
(Abschnitt 4.3 der Arbeit). Er ist nicht Teil der wissenschaftlichen Auswertung.

| LoRA-Diffusion | GAN-Baseline (cDCGAN) |
|---|---|
| ![Spielfeld mit Karten des LoRA](anhang/spielfeld_lora.png) | ![Spielfeld mit Karten des cDCGAN](anhang/spielfeld_gan.png) |

*Abb. 1 der Arbeit: alle Karten live erzeugt, Spalten von links Wiese, Wald, Feld und Haus.*

## Wegweiser

| Gesucht | Wo |
|---|---|
| Spiel starten | [Schnellstart](#schnellstart) |
| Echte Karten ansehen, ohne Modelle und Server | [Gespeicherte Spielfelder](anhang/README.md#spielfelder-ansehen) |
| Bedienung | [Bedienung](#bedienung) |
| Wie die Karten ins Spiel kommen | [Kartenquellen](#kartenquellen) |
| Material zur Arbeit: Bildschirmfotos aus Abb. 1, gespeicherte Spielfelder | [`anhang/`](anhang/README.md) |
| Entscheidungen, Verlauf, Abweichungen vom GDD, offene Punkte | [PROJEKTVERLAUF.md](PROJEKTVERLAUF.md) |
| HTTP-Schnittstelle, Kartenordner, Dateiformat der Spielfelder | [Tools/README.md](Tools/README.md) |
| Quellcode | [Aufbau](#aufbau) |
| Training, Auswertung, Kartenserver | [SpriteGen](https://github.com/MoFrei98/SpriteGen) |

## Die drei Projekte der Arbeit

| Projekt | Aufgabe |
|---|---|
| [TrainDataGen](https://github.com/MoFrei98/TrainDataGen) | Rohbilder mit einem Diffusionsmodell erzeugen und ihre Farben angleichen |
| [SpriteGen](https://github.com/MoFrei98/SpriteGen) | Datensatz, Training von LoRA und cDCGAN, Auswertung, Kartenserver `card-server` und Export `export-cards` |
| **DorfGen** (dieses Repository) | Spiel in Unity. Es lädt keine Modelle, sondern holt die Karten über HTTP vom Kartenserver oder aus Ordnern |

SpriteGen hieß früher SpriteGenLM, so steht es noch in älteren Commit-Nachrichten.

## Schnellstart

Voraussetzungen: Unity **6000.5.7f1** (über den Unity Hub) und [Git LFS](https://git-lfs.com/).

1. Mit Git LFS klonen: `git lfs install`, dann `git clone https://github.com/MoFrei98/DorfGen.git`. Ohne LFS kommen
   statt Grafiken und Schrift nur Textzeiger an.
2. Im Unity Hub **Add → Add project from disk** wählen und den Ordner des Repositorys auswählen. Beim ersten Öffnen
   baut Unity den Ordner `Library` auf, das dauert einige Minuten.
3. `Assets/Scenes/MainMenu.unity` öffnen und Play drücken.

Ohne Kartenserver kommen die Karten aus den Kartenordnern. Dort liegen nur Platzhalter, ein Abzeichen zeigt das
Modell (blau für LoRA, terrakotta für GAN). Echte Karten gibt es auf drei Wegen:

- **Gespeicherte Spielfelder:** im Hauptmenü „Spielfeld laden“ und eine JSON-Datei aus [`anhang/`](anhang/README.md)
  wählen. Dafür sind kein Server und kein Modell nötig.
- **Live mit den Modellen:** `card-server` aus SpriteGen starten, für LoRA `card-server --run <lauf>` (Port 8000),
  für GAN `card-server --run <lauf> --port 8001`. Das braucht trainierte Modelle, und die sind nicht veröffentlicht.
- **Live ohne Modelle:** `python Tools/card_server_example.py --model lora` (oder `--model gan`) startet einen
  Beispielserver ohne Abhängigkeiten. Er liefert die Bilder aus den Kartenordnern und zeigt so den Ablauf, nicht die
  Modelle.

## Bedienung

| Hauptmenü | Spielfeld mit Panel, noch leer |
|---|---|
| ![Hauptmenü mit Starten, Spielfeld laden und Beenden](docs/hauptmenue.png) | ![Leeres Spielfeld mit dem Panel links](docs/spielfeld_panel.png) |

| Eingabe | Wirkung |
|---|---|
| Linksklick auf ein freies Feld | Karte legen. Die erste Karte darf überall liegen, jede weitere muss an eine vorhandene grenzen |
| Rechtsklick auf eine Karte | Karte entfernen, auch während sie noch lädt |
| Rechte oder mittlere Maustaste ziehen | Spielfeld verschieben |
| Mausrad | zum Mauszeiger hin zoomen |
| Esc | im Spielfeld Pausemenü, im Hauptmenü beenden |
| × oben rechts | Anwendung beenden |

Das Panel links, von oben nach unten:

- **Modell:** LoRA-Diffusion oder GAN-Baseline, beide lassen sich direkt nebeneinander legen.
- **Kartenart:** Wiese, Wald, Feld oder Haus, wie die Klassen der Modelle (Kennungen `wiese`, `wald`, `feld`, `haus`).
- **Speichern, Laden, Alles zurücksetzen:** Spielfeld als JSON-Datei sichern oder laden, über den Dateidialog von
  Windows. Zurücksetzen fragt einmal nach.
- **Live-Generierung:** aus heißt vorgeneriert aus dem Ordner, an heißt live vom Server. Der Schalter steht von
  selbst an, sobald der Server des gewählten Modells antwortet.
- **An Nachbarn anpassen:** nur bei LoRA live, siehe [Kartenquellen](#kartenquellen).
- **Status:** was beim letzten Legen, Speichern oder Laden passiert ist. Ist Live an, blinkt daneben eine rote
  Lampe.

## Kartenquellen

| Modell | Vorgeneriert: Ordner | Live: Server |
|---|---|---|
| LoRA-Diffusion (`lora`) | `Assets/StreamingAssets/Cards/lora/<kennung>/` | `http://127.0.0.1:8000/generate` |
| GAN-Baseline (`gan`) | `Assets/StreamingAssets/Cards/gan/<kennung>/` | `http://127.0.0.1:8001/generate` |

- **Vorgeneriert:** ein zufälliges Bild aus dem Ordner von Modell und Kartenart. `export-cards` aus SpriteGen legt
  Karten dort ab. Neue Dateien findet das Spiel ohne Neustart.
- **Live:** `GET <server>?type=<kennung>` an den Server des gewählten Modells. Es läuft immer nur einer der beiden
  Server, damit sich die Modelle nicht die GPU teilen und die Latenz je Modell messbar bleibt. Vor jeder Karte liest
  das Spiel die Statusseite des Servers und lehnt die Karte ab, wenn dort das andere Modell läuft. So landet keine
  GAN-Karte unter LoRA.
- **An Nachbarn anpassen (nur LoRA):** Das Spiel schickt die Bilder der angrenzenden Karten per `POST` mit, und
  `card-server` malt die neue Karte in deren Ränder hinein (Inpainting). Der Schalter steht zu Beginn aus, damit
  beide Modelle unter denselben Bedingungen erzeugen. Er zeigt den Ausblick der Arbeit, nicht den Vergleich.
- **Spielfelder speichern:** Die JSON-Datei enthält je Karte Zelle, Kartenart, Modell, Quelle und das Bild als
  Base64, dazu die Ansicht. So lassen sich auch live erzeugte Karten wiederherstellen.

Aus jedem PNG oder JPG schneidet das Spiel die größte Wabe, die hineinpasst. Unverschlüsseltes HTTP erlaubt es nur
zu `127.0.0.1` und `localhost`. Ordner, Server-Adressen und Zeitlimit stehen in `Assets/Settings/Kartenquelle.asset`.
Schnittstelle, Statusseite und Dateiformat im Einzelnen: [Tools/README.md](Tools/README.md).

## Aufbau

```
Assets/
  Scripts/
    Core/        Szenenwechsel, Beenden, Dateidialog
    Playfield/   Spielfeld-Zustand, Wabengeometrie, Kamera, Speichern und Laden
    Cards/       Kartenarten, Modelle, Kartenquellen (Ordner, HTTP), Zuschnitt auf die Wabe
    UI/          Hauptmenü, Kartenpanel, Pausemenü
  Editor/        Szenen-Builder, UI-Grafiken, Platzhalter-Karten, Farbpalette
  Scenes/        MainMenu und Playfield, aus Code erzeugt
  Settings/      Kartenquelle.asset, Render-Pipeline, Eingaben
  StreamingAssets/Cards/   Kartenordner je Modell und Kartenart
Tools/           Doku der Schnittstelle und Beispielserver
anhang/          Material zur Arbeit: Bildschirmfotos und gespeicherte Spielfelder
docs/            Bilder für diese README
```

Einstieg in den Code:

| Klasse | Aufgabe |
|---|---|
| [`PlayfieldController`](Assets/Scripts/Playfield/PlayfieldController.cs) | Mausklicks, Karten legen und entfernen, Speichern und Laden |
| [`PlayfieldState`](Assets/Scripts/Playfield/PlayfieldState.cs) | Regeln: belegte Zellen, Nachbarn, wo eine Karte liegen darf |
| [`CardGenerator`](Assets/Scripts/Cards/CardGenerator.cs) | holt die Bildbytes von der Kartenquelle und baut daraus die Kachel |
| [`HttpCardSource`](Assets/Scripts/Cards/HttpCardSource.cs), [`FolderCardSource`](Assets/Scripts/Cards/FolderCardSource.cs) | Live-Server und Kartenordner |
| [`DorfGenSceneBuilder`](Assets/Editor/DorfGenSceneBuilder.cs) | baut beide Szenen aus Code |

Beide Szenen und die UI-Grafiken entstehen aus Code, so bleiben sie reproduzierbar und jede Änderung steht im Diff.
In Unity baut sie das Menü **DorfGen → Szenen neu aufbauen** neu auf. Änderungen von Hand an den Szenen gehen dabei
verloren.

Technik: Universal Render Pipeline mit 2D-Renderer, Input System, uGUI und TextMeshPro, Tilemap im Layout
„Hexagon Point Top“, Referenzauflösung 1920 × 1080. Der Dateidialog kommt von Windows über `comdlg32`, Speichern und
Laden gibt es deshalb nur unter Windows. Das Paket `com.unity.pipeline` dient nur zum Prüfen im Editor von der
Kommandozeile, das Spiel nutzt es nicht.

## Entstehung

Verlauf, Entscheidungen mit Begründung, Abweichungen vom Game Design Document und offene Punkte stehen im
[Projektverlauf](PROJEKTVERLAUF.md). Geplant wurde über [Issues](https://github.com/MoFrei98/DorfGen/issues) und
[Milestones](https://github.com/MoFrei98/DorfGen/milestones).

Code und Dokumentation sind überwiegend mit Claude (Claude Code) entstanden, wie in Anhang A der Arbeit angegeben.
Alle Commits nach dem leeren Ausgangsprojekt tragen eine Zeile `Co-Authored-By`.
