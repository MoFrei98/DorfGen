# DorfGen

Unity-Demonstrator zur Bachelorarbeit **„Stilkonsistente Generierung von 2D-Pixel-Art-Tile-Sprites:
LoRA-Finetuning im Vergleich zu einer GAN-Baseline“**.

Im Spiel legst du Karte für Karte eine Landschaft aus Waben an. Die Bilder der Karten stammen
aus den Modellen der Arbeit (LoRA auf SD 1.5 und cDCGAN), entweder vorab erzeugt oder live beim Legen.
DorfGen ist der Demonstrator, nicht der wissenschaftliche Kern. Training, Erzeugung und Auswertung
liegen im Repo [SpriteGenLM](https://github.com/MoFrei98/SpriteGenLM).

## Spielablauf

1. **Hauptmenü:** „Starten“ öffnet ein leeres Spielfeld, „Spielfeld laden“ ein gespeichertes,
   „Beenden“ schließt die Anwendung.
2. **Spielfeld:** Die Karten liegen als Sechsecke mit Spitze oben ohne Fugen aneinander. Das
   Spielfeld beginnt leer: Die erste Karte legst du, wo du willst.
3. **Karte legen:** Links im Panel wählst du oben das Modell, LoRA-Diffusion oder GAN-Baseline, und
   darunter die Kartenart. So lassen sich beide Ansätze direkt nebeneinander legen. Ganz unten
   wählt der Schalter „Live-Generierung“, ob die Karte vorgeneriert aus dem Ordner kommt oder live
   vom Server. Bei LoRA live passt „An Nachbarn anpassen“ die neue Karte an die angrenzenden Karten
   an, darunter steht der Status. Ein Klick auf ein freies Feld legt dort eine Karte dieser Art aus
   dem gewählten Modell ab. Jede weitere Karte muss an eine vorhandene grenzen, jede Wabe hat sechs
   Nachbarn. Freie Felder sind als Umriss markiert.
4. **Entfernen und neu anfangen:** Ein Rechtsklick entfernt eine Karte, auch eine, die gerade noch
   lädt. „Alles zurücksetzen“ im Panel stellt nach einer Rückfrage den Anfang wieder her: leeres
   Spielfeld, Ansicht zentriert. Die Auswahl im Panel bleibt.
5. **Speichern und Laden:** „Speichern“ im Panel sichert das Spielfeld als JSON-Datei, samt der
   Bilder aller Karten und der Ansicht. „Laden“ ersetzt das Spielfeld durch den Inhalt einer solchen
   Datei. Beide öffnen den Dateidialog von Windows. Laden geht auch direkt aus dem Hauptmenü.
6. **Ladekreis:** Solange eine Karte lädt, dreht sich auf ihrer Wabe ein Ladekreis wie im GDD-Mockup.
   Schlägt das Laden fehl, wird das Feld wieder frei und der Grund steht im Panel. Ist die
   Live-Generierung an, blinkt neben dem Status eine rote Lampe „LIVE“.

### Steuerung

| Eingabe | Wirkung |
|---|---|
| Linksklick auf ein freies Feld | Karte der gewählten Art legen. Auf dem leeren Spielfeld ist jedes Feld frei |
| Rechtsklick auf eine Karte | Karte entfernen |
| Rechte oder mittlere Maustaste ziehen | Spielfeld verschieben. Erst ab ein paar Pixeln Bewegung, darunter zählt es als Rechtsklick |
| Mausrad | zum Mauszeiger hin zoomen |
| Schalter „Live-Generierung“ im Panel | aus: vorgenerierte Karten, an: live vom Server des Modells. Steht von selbst an, wenn der Server antwortet, auch wenn er erst nach dem Spiel startet |
| Schalter „An Nachbarn anpassen“ im Panel | nur LoRA-Diffusion und live: Die Bilder der angrenzenden Karten gehen mit, das LoRA malt die neue Karte in deren Ränder hinein. Steht zu Beginn aus |
| „Spielfeld laden“ im Hauptmenü | gespeichertes Spielfeld laden und gleich damit starten. Lässt sich die Datei nicht lesen, steht der Grund ein paar Sekunden unter den Buttons |
| „Speichern“ im Panel | Spielfeld als JSON speichern. Karten, die noch laden, fehlen darin |
| „Laden“ im Panel | gespeichertes Spielfeld laden, es ersetzt das aktuelle. Die Ansicht kommt aus der Datei |
| „Alles zurücksetzen“ im Panel | zweimal klicken: alle gelegten Karten entfernen, leeres Spielfeld und Ansicht wie zu Beginn |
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
| Haus | `haus` |

Die Kartenarten entsprechen den Klassen der Modelle laut Forschungsdesign (Entscheidung vom
09.11.2026). Haus ist ein einzelnes Gebäude, Dorf und Wasser sind nicht Teil der Auswahl. Die
Kennungen sind dieselben wie in SpriteGenLM (`configs/game.yaml`).

Live liefert `card-server` aus SpriteGenLM Haus seit dem 19.11.2026 (`haus` in `configs/game.yaml`),
sofern der Lauf die Klasse kennt: ab `gan-sdxl-001` und `lora-sdxl-001`. Mit beiden Läufen ist
am 07.12.2026 im Spiel geprüft, dass Häuser live ankommen. Ältere Läufe kennen Haus nicht.
Das liest das Spiel aus der Statusseite des Servers und schreibt im Live-Modus „nur vorgeneriert“ unter
Haus; ein Klick legt dann eine vorgenerierte Haus-Karte. Das Spiel fragt alle 3 s nach, ein Neustart
mit einem Lauf, der Haus kennt, kommt also ohne Modellwechsel an. Vorgeneriert liegen für alle
Kartenarten noch Platzhalter, bis `export-cards` echte Karten ablegt.

## Modelle und Kartenquellen

Im Panel wählst du das Modell und mit dem Schalter **Live-Generierung**, woher es seine Karten
bekommt: aus heißt vorgeneriert, an heißt live. Beim Start, bei jedem Modellwechsel und danach alle
3 s fragt das Spiel kurz den Server des gewählten Modells an (höchstens 2 s). Antwortet er, steht der
Schalter an, sonst aus. Ein Server, der erst nach dem Spiel startet, kommt so von selbst an. Von Hand
umgelegt gilt der Schalter bis zum nächsten Modellwechsel. Ein Server, der gerade noch sein Modell
lädt, zählt als nicht erreichbar, und erst zwei ausbleibende Antworten in Folge schalten Live ab.
Solange Karten laden, fragt das Spiel nicht nach.

Kartenordner, Server-Adressen und Zeitlimit stehen im Asset `Assets/Settings/Kartenquelle.asset`.
Es liegt bewusst außerhalb der Szene und übersteht deshalb den Neuaufbau.
Eine eigene Einstellungen-Szene ist als [#7](https://github.com/MoFrei98/DorfGen/issues/7)
vorgemerkt.

| Modell | Vorgeneriert: Ordner | Live: Server |
|---|---|---|
| LoRA-Diffusion (`lora`) | `Assets/StreamingAssets/Cards/lora/<kennung>/` | `http://127.0.0.1:8000/generate` |
| GAN-Baseline (`gan`) | `Assets/StreamingAssets/Cards/gan/<kennung>/` | `http://127.0.0.1:8001/generate` |

- **Vorgeneriert:** ein zufälliges Bild aus dem Ordner von Modell und Kartenart. SpriteGenLM legt
  die Karten mit `export-cards` ab, je Modell in seinen Ordner, z. B.
  `export-cards --run lora-001 --out <Spiel>/Assets/StreamingAssets/Cards/lora`.
- **Live:** `GET <server>?type=<kennung>` an den Server des gewählten Modells, also `card-server`
  aus SpriteGenLM. Es läuft immer nur einer der beiden Server (Entscheidung in SpriteGenLM vom
  04.11.2026): für LoRA `card-server --run <lauf>` (Port 8000), für GAN
  `card-server --run <lauf> --port 8001`. Zum Wechseln den laufenden Server beenden, den anderen
  starten und im Panel dasselbe Modell wählen.
- **Prüfung:** Vor jeder Live-Karte liest das Spiel die Statusseite des Servers (`GET /`). Läuft auf
  dem Port ein anderes Modell, etwa ein GAN-Server, der ohne `--port 8001` gestartet wurde, lehnt es
  die Karte ab und nennt im Panel den richtigen Befehl. So landet keine GAN-Karte unter LoRA.

Aus jedem PNG oder JPG schneidet das Spiel die größte Wabe, die hineinpasst, und setzt sie genau in
eine Zelle, unabhängig von der Bildgröße. Neue Dateien im Ordner findet das Spiel beim nächsten Klick,
ohne Neustart. Ordner, Server-Adressen und Zeitlimit stehen im selben Asset. Unverschlüsseltes HTTP
erlaubt das Spiel nur zu `127.0.0.1` und `localhost`, für einen Server auf einem anderen Rechner
braucht es HTTPS.

Solange keine echten Karten da sind, liegen in den Ordnern Platzhalter (`platzhalter_*.png`). Ein
Abzeichen oben in der Wabe zeigt das Modell: blau für LoRA, terrakotta für GAN.
Schnittstelle, Ordnerstruktur und einen Beispielserver ohne Abhängigkeiten beschreibt
[Tools/README.md](Tools/README.md).

### An Nachbarn anpassen (nur LoRA)

Mit dem Schalter **An Nachbarn anpassen** schickt das Spiel bei LoRA live die Bilder der angrenzenden
Karten mit: `POST <server>` mit JSON `{"type": "wald", "neighbors": {"e": "<PNG base64>", …}}`,
Richtungen `e`, `ne`, `nw`, `w`, `sw`, `se` mit Norden oben. `card-server` malt die neue Karte dann in
die Ränder der Nachbarn hinein (Inpainting, Entscheidung in SpriteGenLM vom 07.12.2026). Je Nachbar
geht genau das Bild mit, aus dem seine Karte entstand. Karten, die noch laden, haben keins und fehlen. Der Status nennt danach, an wie viele Nachbarn die Karte angepasst ist, gelesen aus
den Antwortköpfen `X-Neighbor-Mode` und `X-Neighbors`.

Der Schalter steht zu Beginn aus, damit LoRA- und GAN-Karten unter denselben Bedingungen entstehen.
Bei GAN und bei vorgenerierten Karten ist er ausgegraut, darunter steht, warum: Das GAN kann die
Nachbarn nicht nutzen.

### Spielfelder speichern

Eine gespeicherte Datei enthält je Karte Zelle, Kartenart, Modell, Quelle (vorgeneriert oder live) und
das Bild, aus dem die Karte entstand, als Base64. Ohne die Bilder ließe sich ein Spielfeld mit
live erzeugten Karten nicht wiederherstellen, denn die gibt es sonst nirgends. Die Datei wächst je
Karte um ihr Bild plus ein Drittel für Base64, bei den Platzhaltern rund 10 KB. Dazu kommt die
Ansicht beim Speichern. Das Format beschreibt
[Tools/README.md](Tools/README.md#gespeicherte-spielfelder), damit sich Spielfelder auch in Python
auswerten lassen.

Beim Laden fallen Karten weg, die sich nicht lesen lassen, etwa mit unbekannter Kartenart oder
kaputtem Bild. Der Status nennt, wie viele. Taugt keine Karte, bleibt das bisherige Spielfeld stehen.
Den Dialog gibt es nur unter Windows. Er startet im zuletzt benutzten Ordner, beim ersten Mal in den
Dokumenten. Windows wählt mitunter selbst den Ordner, den es sich für das Programm gemerkt hat.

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
- Paket `com.unity.pipeline` für die Unity CLI: Prüfen im Editor von der Kommandozeile, im Spiel nicht genutzt
- Dateidialog von Windows über `comdlg32`, ohne fremdes Paket

## Stand

Aufgaben und Planung stehen in den [Issues](https://github.com/MoFrei98/DorfGen/issues) und
[Milestones](https://github.com/MoFrei98/DorfGen/milestones).
