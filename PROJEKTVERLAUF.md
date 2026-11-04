# DorfGen – Projektverlauf und Entscheidungen

Stand: 04.11.2026

Dieses Dokument hält fest, wie DorfGen bisher entstanden ist, welche Entscheidungen dabei gefallen
sind und warum, wo die Umsetzung vom Game Design Document (GDD) abweicht und was offen ist. Was das
Spiel ist, wie man es bedient und einrichtet, steht in der [README](README.md).

## Ausgangslage

DorfGen ist der Unity-Demonstrator zur Bachelorarbeit „Stilkonsistente Generierung von
2D-Pixel-Art-Tile-Sprites: LoRA-Finetuning im Vergleich zu einer GAN-Baseline“. Grundlage ist das GDD
„DorfGen – Prototyp (MVP)“. Daran richtet sich die Umsetzung bisher aus:

- Ruhiger Kachel-Bausatz nach dem Prinzip von Dorfromantik, ohne Gewinnen, Verlieren oder Zeitdruck
- Sechseckige Kacheln in lückenloser Wabenanordnung
- Die Bilder der Kacheln stammen aus den beiden Modellen der Arbeit. Unity ist reines Frontend, ein
  lokaler Python-Server erzeugt die Bilder.
- Hauptmenü mit „Starten“ und „Beenden“, ein Beenden-Weg auf jedem Screen
- Bewusst ausgeschlossen: Punkte und Ziele, Einstellungen, Speicherstände, ein Regelwerk für
  Nachbarschaften, nahtlose Übergänge zwischen Kacheln, Sound und Feinschliff
- Der Prototyp ist ein Proof of Concept für den Anhang, kein eigener wissenschaftlicher Beitrag.
  Bewertet wird der Modellvergleich.

Technische Basis ist Unity 6000.5.7f1 aus der 2D-Vorlage mit Universal Render Pipeline. Eingaben
laufen ausschließlich über das neue Input System, die Oberfläche über uGUI und TextMeshPro.

## Verlauf

| Datum | Commit | Issue | Inhalt |
|---|---|---|---|
| 09.08.2026 | `89391f6` | – | Leeres Unity-Projekt aus der 2D-Vorlage |
| 09.08.2026 | `92db410` | #2 | Hauptmenü mit „Starten“ und „Beenden“, Spielfeld als leere Platzhalterszene. Szenen-Builder und prozedurale UI-Grafiken eingeführt, `.gitignore` ergänzt |
| 08.10.2026 | `0be3e3d` | #1 (Teil) | Erstes Spielfeld als Rechteckraster mit Startkarte und markierten freien Feldern |
| 09.10.2026 | `48be016` | #1 | Kartenpanel für Kartenart und Quelle, Kartenquellen „Vorgeneriert“ und „Live“, Pausemenü, Platzhalter-Karten, Beispielserver und Doku in `Tools/` |
| 14.10.2026 | `30e2fdb` | #6 | Spielfeld auf lückenloses Wabenmuster umgestellt |
| 14.10.2026 | `d3cfe4c` | #4 | Kamera: Spielfeld verschieben und zoomen |
| 30.10.2026 | `2897577` | – | Kartenarten auf Wiese, Wald und Feld umgestellt |
| 30.10.2026 | `232b1dc` | – | README ergänzt |
| 04.11.2026 | `e3d9271` | – | Panel wählt das Modell (LoRA-Diffusion oder GAN-Baseline) statt der Quelle, Kartenordner und Server je Modell |

### Issues

| Issue | Titel | Stand |
|---|---|---|
| #1 | Spielfeld | geschlossen mit `48be016` |
| #2 | Hauptmenü | geschlossen am 14.10.2026 per Kommentar, umgesetzt in `92db410` |
| #3 | Live-Generierung: echten Python-Generator anbinden | offen |
| #4 | Kamera: Spielfeld verschieben und zoomen | geschlossen mit `d3cfe4c` |
| #5 | Startkarte durch echte Karte ersetzen | offen |
| #6 | Spielfeld: lückenloses Wabenmuster statt Rechteckraster | nachträglich angelegt, geschlossen mit `30e2fdb` |

## Entscheidungen

### Aufbau und Arbeitsweise

1. **Szenen entstehen aus Code.** `DorfGenSceneBuilder` baut `MainMenu` und `Playfield` vollständig
   neu auf. So sind die Szenen reproduzierbar, und jede Änderung steht lesbar im Diff statt in einer
   Szenendatei mit Tausenden neu nummerierten Zeilen. Der Preis: Handänderungen an den Szenen gehen
   beim nächsten Aufbau verloren. Der Builder ist die Quelle der Wahrheit.
2. **Grafiken entstehen prozedural.** Waben, abgerundete Rahmen, Hintergrundverlauf und
   Platzhalter-Karten zeichnen `DorfGenUIArt` und `DorfGenPlaceholderCards`. Das Projekt braucht
   damit keine fremden Assets und keine Lizenzklärung, und die Optik ist reproduzierbar – wichtig, weil
   der Prototyp Teil des Anhangs ist.
3. **uGUI mit TextMeshPro statt UI Toolkit.** Das GDD nennt einen UI-Canvas. Fehlen die TextMeshPro-
   Ressourcen, importiert der Builder sie selbst und baut danach weiter.
4. **Nur das neue Input System.** Das Projekt steht auf „Input System Package (New)“. Die alte
   `Input`-Klasse würde zur Laufzeit eine Exception werfen, deshalb fragen alle Skripte
   `Keyboard.current` und `Mouse.current` ab.
5. **Was Buttons auslösen, liegt in `AppActions`.** Die Buttons verweisen über persistente Listener
   darauf, die Verdrahtung ist also im Inspector sichtbar. Optik wie Einblenden und Fokus steckt
   getrennt davon in `MainMenuController`.
6. **Ein einziger Beenden-Weg.** `AppQuit` beendet im Editor den Play-Modus und im Build die
   Anwendung.
7. **Szenen werden sichtbar gespeichert.** Das Hauptmenü blendet beim Start ein. Die Deckkraft wird
   erst zur Laufzeit auf null gesetzt – zuerst war sie in der Szene gespeichert, und das Menü war im
   Editor unsichtbar.

### Spielfeld

8. **Regeln und Anzeige sind getrennt.** `PlayfieldState` kennt nur belegte Zellen und Nachbarn, keine
   Tilemap und keine Szene. `PlayfieldController` übersetzt Mausklicks und zeichnet.
9. **Neue Karten müssen an eine vorhandene grenzen.** Die erste Karte darf überall liegen. Inhalte
   werden nicht geprüft – es gibt keine Passungsprüfung wie bei Dorfromantik, nur
   Zusammenhang.
10. **Ein Feld wird beim Klick sofort reserviert.** Solange die Karte lädt, steht dort ein Platzhalter,
    und das Feld zählt schon als Nachbar. Schlägt das Laden fehl, wird es wieder frei und der Grund
    erscheint im Panel. Das erfüllt den Ladezustand aus dem GDD und verhindert doppeltes Legen.
11. **Waben mit Spitze oben im Unity-Layout „Hexagon Point Top“.** Zellgröße 0,866 × 1, Kachelanker
    in der Zellmitte. Unity versetzt ungerade Zeilen um eine halbe Zelle nach rechts, deshalb hängen
    die schrägen Nachbarn davon ab, ob die Zeile gerade oder ungerade ist. Die Konvention stammt aus
    Unitys eigenem `HexagonalRuleTile`. Sie wurde numerisch gegen Unitys Positionsformel geprüft:
    121 Zellen einschließlich negativer Zeilen, keine Abweichung, Nachbarschaft symmetrisch.
12. **Alle Wabenmaße kommen aus `HexGeometry`.** Gitter, Marker, Kartenzuschnitt und Menügrafiken
    rechnen mit denselben Werten. Nur so liegen die Waben ohne Fugen aneinander.

### Karten

13. **Kartenquellen hinter einer Schnittstelle.** `ICardSource` liefert nur Bildbytes. Daraus baut
    `CardGenerator` zentral Sprite und Kachel. Unity bleibt damit Frontend, wie im GDD vorgesehen.
14. **Vorgeneriert:** ein zufälliges Bild aus `StreamingAssets/Cards/<modell>/<kennung>/`. Neue
    Dateien findet das Spiel beim nächsten Klick, ohne Neustart. Python kann seine Ergebnisse direkt
    dort ablegen.
15. **Live:** `GET <server>?type=<kennung>` mit 120 Sekunden Zeitlimit, ein Server je Modell (LoRA auf
    Port 8000, GAN auf 8001). Unity erlaubt unverschlüsseltes HTTP nur zu localhost. Der
    Beispielserver in `Tools/` kommt ohne Abhängigkeiten aus, der echte Server ist `card-server` aus
    SpriteGenLM.
16. **Jedes Bild passt unabhängig von seiner Auflösung in eine Zelle.** Die Pixel pro Unit entsprechen
    der Wabenhöhe im Bild. Damit die Pixelart scharf bleibt, liefert SpriteGenLM jede Karte per
    Nearest-Neighbor auf 512 px vergrößert. Unity verkleinert dann nur noch.
17. **Zuschnitt auf die Wabe über die Sprite-Form, nicht über Transparenz.** Bei einer Alphamaske
    überlagern sich die halbtransparenten Randpixel zweier Nachbarn, und der Hintergrund scheint als
    helle Fuge durch. Mit der Sprite-Form teilen sich Nachbarn exakt dieselbe Kante. Damit diese
    Kanten nicht treppig wirken, steht MSAA auf 4x. Ein quadratisches Bild verliert beim Zuschnitt
    rund 35 % seiner Fläche: die vier Ecken und links und rechts je knapp 7 % der Breite. Weil
    SpriteGenLM die Sprites inzwischen selbst als Waben erzeugt und bewertet (`b4355fb`), und zwar auf
    dieselbe Wabe, die das Spiel ausschneidet, geht dabei nichts verloren.
18. **Kartenarten Wiese, Wald und Feld.** Sie entsprechen den Klassen der Modelle laut
    Forschungsdesign (Nachtrag vom 28.10.2026). Haus entfällt vorerst, Natur ist in Wiese und Wald
    aufgeteilt. Die Kennungen sind dieselben wie in SpriteGenLM (`configs/game.yaml`).
19. **Im Panel wählt man das Modell, nicht die Quelle.** Der Demonstrator soll LoRA-Diffusion und
    GAN-Baseline direkt gegenüberstellen. Ob die Karten vorgeneriert oder live kommen, ist dafür
    Nebensache und steht deshalb als Einstellung *Source* am Objekt Kartenquelle, Standard
    „Vorgeneriert“.
20. **Kartenordner und Server je Modell.** So passt das Spiel zu SpriteGenLM, ohne dass dort etwas
    geändert werden muss: `export-cards --out …/Cards/<modell>` und zwei `card-server` auf
    verschiedenen Ports. Hält ein Server später beide Modelle, reichen andere Adressen, etwa
    `…/generate?model=gan`.
21. **Platzhalter tragen ein Modell-Abzeichen** (blau für LoRA, terrakotta für GAN). Sonst sähe man
    ohne echte Karten nicht, dass der Modellwechsel wirkt.

### Kamera und Bedienung

22. **Verschieben durch Greifen.** Wer mit rechter oder mittlerer Maustaste zieht, greift den Punkt
    unter der Maus, und das Spielfeld bleibt exakt daran kleben – unabhängig von Zoom und Bildrate.
23. **Zoom zum Mauszeiger hin, mit Grenzen.** Der Punkt unter dem Cursor bleibt stehen. Die sichtbare
    Höhe liegt zwischen etwa 5 und 32 Wabenhöhen (`orthographicSize` 2,5 bis 16), einstellbar im
    Inspector. Über dem Kartenpanel wird weder gegriffen noch gezoomt.
24. **Die Pause schaltet Komponenten ab, statt sich auf die Spielzeit zu verlassen.** Mauseingaben
    hängen nicht an `Time.timeScale`, die Kamera würde sich sonst trotz Pause bewegen. Das Pausemenü
    schaltet deshalb eine Liste von Komponenten ab: Kartenlegen und Kamera.
25. **Esc pausiert im Spielfeld und beendet nur im Hauptmenü.** Laut GDD beendet Esc überall. In einer
    Vorführung würde ein versehentliches Esc dann die Demo beenden. Das × oben rechts beendet immer,
    auch bei geöffnetem Pausemenü.

### Repository

26. **Offizielle Unity-Vorlagen für `.gitignore` und `.gitattributes`.** Ergänzt sind nur VS Code,
    Visual-Studio-Berichte und die lokalen Claude-Einstellungen. Grafiken und Schriften liegen in
    Git LFS.
27. **Planung über GitHub-Issues.** Commits schließen ihr Issue über `Closes #N` und begründen in der
    Nachricht, warum etwas so umgesetzt ist. Das Repository ist privat.

## Abweichungen vom GDD

| GDD | Umsetzung | Grund oder Stand |
|---|---|---|
| Dropdown oben links zum Umschalten zwischen LoRA-Diffusion und GAN-Baseline | Umschalter im Panel links | gleiche Funktion, alle Auswahlen an einer Stelle. Siehe Entscheidung 19 |
| Auch die erste Kachel wird generiert, keine feste Startkachel | grüne Platzhalter-Startkarte | offen, #5 |
| Auswahl des Kacheltyps unten | Panel am linken Rand | Platz für Kartenart, Modell und Statusmeldungen |
| Kacheltypen Wald, Dorf, Wasser, Wiese, Feld | Wiese, Wald, Feld | Forschungsdesign vom 28.10.2026 |
| Platzierung ohne Regeln | neue Karten müssen an eine vorhandene grenzen, ohne Passungsprüfung | hält die Landschaft zusammenhängend |
| Esc beendet auf jedem Screen | Esc pausiert im Spielfeld, × beendet | siehe Entscheidung 25 |

## Vorgehen bei Änderungen

1. Änderung im Code. Szenen und Grafiken werden nur über den Builder geändert.
2. Prüfung außerhalb von Unity: Die Skripte werden gegen die Unity-Assemblies kompiliert,
   Geometrie wie Nachbarn und Zuschnitt wird numerisch nachgerechnet.
3. Prüfung in Unity: Kompilieren abwarten, Szenen neu aufbauen, im Play-Modus nach einer kurzen
   Checkliste testen. Rendering und Eingabe lassen sich nur dort zuverlässig prüfen.
4. Commit mit Begründung und `Closes #N`, dann Push.

Code, Commit-Nachrichten und Dokumentation sind teilweise mit Claude (Claude Code) entstanden.
Solche Commits tragen eine Zeile `Co-Authored-By`, das lässt sich über die Historie nachvollziehen.

### Fallstricke

- **Erst kompilieren lassen, dann neu aufbauen.** Am 14.10.2026 wurde die Szene 13 Sekunden vor dem
  Ende des Kompilierens gebaut, noch mit dem alten Builder. Die Kamera-Komponente fehlte, und die
  Pause sperrte gar nichts mehr.
- **Nach Änderungen an gespeicherten Feldern und nach einem Pull die Szenen neu aufbauen.** Unity
  übernimmt alte Verknüpfungen nicht, wenn ein Feld umbenannt wird oder seinen Typ wechselt.
  Beispiele: `gameplay` wurde von einem Einzelwert zur Liste, `haus` wurde zu `wald`, `live` zu `gan`.
- **Szenen nicht dauerhaft per Hand ändern.** Der nächste Aufbau überschreibt sie.
- **Git LFS ist Pflicht.** Ohne LFS fehlen nach dem Klonen Grafiken und Schriften.

## Offene Punkte

- **#3 Live-Generierung:** den echten Python-Generator anbinden.
- **#5 Startkarte:** die grüne Platzhalter-Startkarte durch eine echte Karte des gewählten Modells
  ersetzen, wie im GDD vorgesehen.
- **Ein Server für beide Modelle:** Laut GDD hält ein Server beide Modelle im Speicher. `card-server`
  aus SpriteGenLM lädt bisher genau eins, für den Vergleich laufen deshalb zwei Server nebeneinander.
  Das Spiel ist für beides vorbereitet (Entscheidung 20).
- **Kartenordner in SpriteGenLM:** `cards_dir` in `configs/game.yaml` zeigt auf
  `C:/Users/morri/Documents/Unity Projects/DorfGen/…`. Diesen Pfad gibt es auf dem Arbeitsrechner nicht,
  das Spiel liegt unter `F:/Unity/Projects/DorfGen`. Außerdem fehlt dort die Modell-Ebene. Bis das
  angepasst ist, braucht `export-cards` die Angabe `--out …/Cards/<modell>`.
- **Kamera:** Das Spielfeld lässt sich ganz aus dem Bild schieben. Eine Begrenzung oder eine Taste
  „zurück zur Mitte“ wäre für Vorführungen hilfreich.
- **Arbeitstitel im Hauptmenü:** Die Fußzeile nennt noch „Stilkontrollierte Generierung von
  2D-Tile-Sprites“, die README den aktuellen Titel.
