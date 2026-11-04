# DorfGen

Unity-Demonstrator zur Bachelorarbeit **„Stilkonsistente Generierung von 2D-Pixel-Art-Tile-Sprites:
LoRA-Finetuning im Vergleich zu einer GAN-Baseline“**.

Im Spiel legst du Karte für Karte eine Landschaft aus Waben an. Die Bilder der Karten stammen
aus den Modellen der Arbeit (LoRA auf SD 1.5 und cDCGAN), entweder vorab erzeugt oder live beim Legen.
DorfGen ist der Demonstrator, nicht der wissenschaftliche Kern. Training, Erzeugung und Auswertung
liegen im Repo [SpriteGenLM](https://github.com/MoFrei98/SpriteGenLM).

## Spielablauf

1. **Hauptmenü:** „Starten“ öffnet das Spielfeld, „Beenden“ schließt die Anwendung.
2. **Spielfeld:** Die Karten liegen als Sechsecke mit Spitze oben ohne Fugen aneinander. In der
   Mitte liegt eine Startkarte.
3. **Karte legen:** Links im Panel wählst du die Kartenart und das Modell, LoRA-Diffusion oder
   GAN-Baseline. So lassen sich beide Ansätze direkt nebeneinander legen. Ein Klick auf ein freies
   Feld legt dort eine Karte dieser Art aus dem gewählten Modell ab. Neue Karten müssen an eine vorhandene grenzen, jede Wabe
   hat sechs Nachbarn. Freie Felder sind als Umriss markiert.
4. **Laden:** Solange eine Karte lädt, steht ein Platzhalter im Feld. Schlägt das Laden fehl, wird
   das Feld wieder frei und der Grund steht im Panel.

### Steuerung

| Eingabe | Wirkung |
|---|---|
| Linksklick auf ein freies Feld | Karte der gewählten Art legen |
| Rechte oder mittlere Maustaste ziehen | Spielfeld verschieben |
| Mausrad | zum Mauszeiger hin zoomen |
| Mauszeiger über einer Karte | Karte wird aufgehellt, auf freien Feldern erscheint eine Vorschau |
| Esc im Spielfeld | Pausemenü mit „Weiter“ und „Zum Hauptmenü“, ein zweites Esc setzt fort |
| Esc im Hauptmenü | Anwendung beenden |
| × oben rechts | Anwendung beenden, auch bei geöffnetem Pausemenü |

## Kartenarten

| Kartenart | Kennung |
|---|---|
| Wiese | `wiese` |
| Wald | `wald` |
| Feld | `feld` |

Die Kartenarten entsprechen den Klassen der Modelle laut Forschungsdesign (Stand 28.10.2026).
Haus ist dort vorerst gestrichen, Dorf ist nicht Teil der Auswahl. Die Kennungen sind dieselben wie
in SpriteGenLM (`configs/game.yaml`).

## Modelle und Kartenquellen

Im Panel wählst du das Modell. Woher es seine Karten bekommt, legt die Einstellung **Source** am
Objekt **Kartenquelle** in der Szene `Playfield` fest. Standard ist „Vorgeneriert“, das läuft auch
ohne Server.

| Modell | Vorgeneriert: Ordner | Live: Server |
|---|---|---|
| LoRA-Diffusion (`lora`) | `Assets/StreamingAssets/Cards/lora/<kennung>/` | `http://127.0.0.1:8000/generate` |
| GAN-Baseline (`gan`) | `Assets/StreamingAssets/Cards/gan/<kennung>/` | `http://127.0.0.1:8001/generate` |

- **Vorgeneriert:** ein zufälliges Bild aus dem Ordner von Modell und Kartenart. SpriteGenLM legt
  die Karten mit `export-cards` ab, je Modell in seinen Ordner, z. B.
  `export-cards --run lora-001 --out <Spiel>/Assets/StreamingAssets/Cards/lora`.
- **Live:** `GET <server>?type=<kennung>` an einen lokalen Server je Modell, z. B.
  `card-server --run lora-001` (Port 8000) und `card-server --run gan-001 --port 8001`.

Aus jedem PNG oder JPG schneidet das Spiel die größte Wabe, die hineinpasst, und setzt sie genau in
eine Zelle, unabhängig von der Bildgröße. Neue Dateien im Ordner findet das Spiel beim nächsten Klick,
ohne Neustart. Ordner, Server-Adressen und Zeitlimit stellst du ebenfalls am Objekt **Kartenquelle**
ein.

Solange keine echten Karten da sind, liegen in den Ordnern Platzhalter (`platzhalter_*.png`). Ein
Abzeichen oben in der Wabe zeigt das Modell: blau für LoRA, terrakotta für GAN.
Schnittstelle, Ordnerstruktur und einen Beispielserver ohne Abhängigkeiten beschreibt
[Tools/README.md](Tools/README.md).

## Einrichtung

**Voraussetzungen:**
- Unity **6000.5.7f1** (über den Unity Hub)
- [Git LFS](https://git-lfs.com/): Grafiken und Schriften liegen in LFS

**Schritte:**
1. Repo klonen, mit installiertem Git LFS.
2. Im Unity Hub **Add → Add project from disk** wählen und den Ordner des Repos auswählen.
3. `Assets/Scenes/MainMenu.unity` öffnen und Play drücken.

Beim ersten Öffnen baut Unity den Ordner `Library` auf, das dauert ein paar Minuten.

## Szenen und Grafiken aus Code

Beide Szenen und die UI-Grafiken entstehen aus Code. So bleiben sie reproduzierbar, und Änderungen
lassen sich im Diff nachvollziehen. Dafür gibt es in Unity das Menü **DorfGen**:

| Menüpunkt | Wirkung |
|---|---|
| Szenen neu aufbauen (Hauptmenü + Spielfeld) | erzeugt `MainMenu` und `Playfield` neu und trägt beide in die Build Settings ein. Legt fehlende Platzhalter-Karten an. |
| Nur UI-Grafiken neu erzeugen | erzeugt Waben, Rahmen und Hintergrund unter `Assets/Art/` neu |
| Platzhalter-Karten neu erzeugen | überschreibt die `platzhalter_*.png` aller Modelle und Kartenarten. Andere Bilder bleiben. |

Änderungen, die du per Hand an den Szenen machst, gehen beim Neuaufbau verloren. Dauerhafte
Änderungen gehören in [DorfGenSceneBuilder.cs](Assets/Editor/DorfGenSceneBuilder.cs).

## Projektstruktur

```
Assets/
  Scripts/
    Core/        Szenenwechsel, Beenden, Esc im Hauptmenü
    Playfield/   Spielfeld-Zustand, Wabengeometrie, Kartenlogik, Kamera
    Cards/       Kartenarten, Modelle und Kartenquellen (Ordner, HTTP), Zuschnitt auf die Wabe
    UI/          Hauptmenü, Kartenpanel, Pausemenü
  Editor/        Szenen-Builder, UI-Grafiken, Platzhalter-Karten, Farbpalette
  Scenes/        MainMenu und Playfield (aus Code erzeugt)
  StreamingAssets/Cards/   Karten je Modell und Kartenart, vorgeneriert oder Platzhalter
Tools/           Doku der Python-Schnittstelle und Beispielserver
```

## Technik

- Universal Render Pipeline mit 2D-Renderer
- Input System (neues Eingabesystem)
- uGUI und TextMeshPro
- Tilemap im Layout „Hexagon Point Top“
- Referenzauflösung 1920 × 1080

## Stand

Aufgaben und Planung stehen in den [Issues](https://github.com/MoFrei98/DorfGen/issues) und
[Milestones](https://github.com/MoFrei98/DorfGen/milestones). Offen ist zum Beispiel, die Startkarte
aus einer echten Kartenquelle zu laden ([#5](https://github.com/MoFrei98/DorfGen/issues/5)).
Bisher ist sie ein grüner Platzhalter.
