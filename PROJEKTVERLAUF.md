# DorfGen – Projektverlauf und Entscheidungen

Stand: 28.12.2026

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

Zur Arbeit gehören drei Projekte: TrainDataGen erzeugt die Rohbilder, SpriteGen trainiert und bewertet die
Modelle und stellt den Kartenserver `card-server`, DorfGen ist das Spiel. SpriteGen hieß früher SpriteGenLM.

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
| 04.11.2026 | `22aa0be` | – | Projektverlauf und Entscheidungen dokumentiert |
| 04.11.2026 | `93dc43d` | #3 | Live-Anbindung an `card-server`: Einstellungen als Asset, Modellprüfung über die Statusseite, HTTP zu localhost erlaubt, Schalter „Live-Generierung“ im Panel. Eingecheckt erst am 19.11.2026, zusammen mit der nächsten Zeile |
| 19.11.2026 | `93dc43d` | – | Karten per Rechtsklick entfernen, „Alles zurücksetzen“, Live-Schalter folgt der Erreichbarkeit des Servers, Live-Lampe, Ladekreis, Kartenart Haus, Panel neu geordnet, Kartenarten ohne Live-Modell als „nur vorgeneriert“ |
| 07.12.2026 | `f15624a` | – | Spiel fragt den Server alle 3 s ab, Häuser von `gan-sdxl-001` und `lora-sdxl-001` live im Spiel geprüft. Schalter „An Nachbarn anpassen“ für LoRA: Bilder der Nachbarkarten gehen per `POST` an `card-server` |
| 08.12.2026 | `1d596a2` | – | Paket `com.unity.pipeline` für die Unity CLI: Kompilieren, Play-Modus, Karten legen und Spielansicht aufnehmen ohne Maus |
| 08.12.2026 | `959e593` | – | Zweck des Beispielservers dokumentiert |
| 21.12.2026 | `599776d` | #5 | Spielfeld beginnt leer, die erste Karte darf überall liegen. Spielfeld als JSON speichern und laden, samt Kartenbildern und Ansicht, über den Dateidialog von Windows |
| 21.12.2026 | `8bb995c` | – | „Spielfeld laden“ im Hauptmenü |
| 27.12.2026 | `5a80894` | – | Aktueller Titel der Arbeit im Hauptmenü, Abweichung vom GDD zu „An Nachbarn anpassen“ nachgetragen |
| 28.12.2026 | noch offen | – | Repository öffentlich und für die Abgabe aufgeräumt: README neu gegliedert, Ordner `anhang/` mit Bildschirmfotos und gespeicherten Spielfeldern, Bilder der README in `docs/`, alter Name SpriteGenLM ersetzt (Entscheidung 43) |

### Issues

| Issue | Titel | Stand |
|---|---|---|
| #1 | Spielfeld | geschlossen mit `48be016` |
| #2 | Hauptmenü | geschlossen am 14.10.2026 per Kommentar, umgesetzt in `92db410` |
| #3 | Live-Generierung: echten Python-Generator anbinden | geschlossen am 04.11.2026 per Kommentar mit Messwerten; erledigt durch `card-server` aus SpriteGen, der optionale Punkt bleibt offen |
| #4 | Kamera: Spielfeld verschieben und zoomen | geschlossen mit `d3cfe4c` |
| #5 | Startkarte durch echte Karte ersetzen | erledigt anders als geplant: Es gibt keine Startkarte mehr (Entscheidung 37), geschlossen mit `599776d` |
| #6 | Spielfeld: lückenloses Wabenmuster statt Rechteckraster | nachträglich angelegt, geschlossen mit `30e2fdb` |
| #7 | Einstellungen: eigene Szene für Kartenquelle, Server und Anzeige | offen, für nach dem MVP vorgemerkt |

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
15. **Live:** `GET <server>?type=<kennung>` mit 120 Sekunden Zeitlimit, ein Port je Modell (LoRA auf
    8000, GAN auf 8001). Es läuft immer nur einer der beiden Server, so hat es SpriteGen am
    04.11.2026 entschieden: Die Modelle teilen sich dann nicht GPU und Grafikspeicher, und die Latenz
    je Karte bleibt je Modell messbar. Der echte Server ist `card-server` aus SpriteGen. Der
    Beispielserver in `Tools/` kommt ohne Abhängigkeiten aus und bleibt bewusst im Repository
    (08.12.2026): Wer nur DorfGen hat, etwa aus dem Anhang der Arbeit, kann damit den Live-Modus ohne
    SpriteGen, Modelle und GPU durchspielen. Er liefert nur vorhandene Bilder aus den Kartenordnern,
    nutzt keine Nachbarn und muss bei jeder Änderung am Protokoll mitgezogen werden. Gemessen am
    04.11.2026 (RTX 5070 Ti): eine LoRA-Karte braucht 1,15 bis 1,45 s, eine GAN-Karte 8 bis 19 ms,
    der Start bis zur Bereitschaft 10,1 s bzw. 4,3 s. Das Zeitlimit von 120 s reicht damit deutlich.
16. **Jedes Bild passt unabhängig von seiner Auflösung in eine Zelle.** Die Pixel pro Unit entsprechen
    der Wabenhöhe im Bild. Damit die Pixelart scharf bleibt, liefert SpriteGen jede Karte per
    Nearest-Neighbor auf 512 px vergrößert. Unity verkleinert dann nur noch.
17. **Zuschnitt auf die Wabe über die Sprite-Form, nicht über Transparenz.** Bei einer Alphamaske
    überlagern sich die halbtransparenten Randpixel zweier Nachbarn, und der Hintergrund scheint als
    helle Fuge durch. Mit der Sprite-Form teilen sich Nachbarn exakt dieselbe Kante. Damit diese
    Kanten nicht treppig wirken, steht MSAA auf 4x. Ein quadratisches Bild verliert beim Zuschnitt
    rund 35 % seiner Fläche: die vier Ecken und links und rechts je knapp 7 % der Breite. Weil
    SpriteGen die Sprites inzwischen selbst als Waben erzeugt und bewertet (`b4355fb`), und zwar auf
    dieselbe Wabe, die das Spiel ausschneidet, geht dabei nichts verloren.
18. **Kartenarten Wiese, Wald, Feld und Haus.** Sie entsprechen den Klassen der Modelle laut
    Forschungsdesign. Am 28.10.2026 fiel Haus weg und Natur wurde in Wiese und Wald aufgeteilt, seit der
    Entscheidung vom 09.11.2026 ist Haus als einzelnes Gebäude wieder dabei (seit 19.11.2026 auch im
    Spiel und live über `card-server`, mit den Läufen `gan-sdxl-001` und `lora-sdxl-001`). Die Kennungen sind dieselben wie in SpriteGen (`configs/game.yaml`).
19. **Im Panel stehen Modell und Quelle.** Der Demonstrator soll LoRA-Diffusion und GAN-Baseline
    direkt gegenüberstellen, deshalb steht die Modellwahl obenan. Die Quelle stand zunächst nur im
    Asset Kartenquelle und war im Spiel nicht umschaltbar. Seit dem 04.11.2026 wählt sie ein
    Schiebeschalter „Live-Generierung“ im Panel, wie er steht, regelt Entscheidung 32. Eine eigene
    Einstellungen-Szene ist als #7 vorgemerkt.
20. **Kartenordner und Server je Modell.** So passt das Spiel zu SpriteGen, ohne dass dort etwas
    geändert werden muss: `export-cards --out …/Cards/<modell>` und `card-server` mit dem Port des
    Modells. Hält ein Server später beide Modelle, reichen andere Adressen, etwa
    `…/generate?model=gan`.
21. **Platzhalter tragen ein Modell-Abzeichen** (blau für LoRA, terrakotta für GAN). Sonst sähe man
    ohne echte Karten nicht, dass der Modellwechsel wirkt.
22. **Einstellungen der Kartenquelle als Asset.** Kartenordner, Server-Adressen und Zeitlimit stehen in
    `Assets/Settings/Kartenquelle.asset`, nicht in der Szene. Die Szene überschreibt der Builder bei
    jedem Neuaufbau, dort gesetzte Werte gingen also verloren. Das Asset legt der Builder nur an, wenn
    es fehlt. Bis zum 19.11.2026 stand darin auch der Startwert der Quelle, seitdem stellt den
    Schalter die Erreichbarkeit des Servers (Entscheidung 32).
23. **Vor jeder Live-Karte prüft das Spiel, welches Modell auf dem Port läuft.** Es liest die
    Statusseite von `card-server` (`GET /`, „Lauf … (gan), Schritt …“). Passt das Modell nicht zur
    Auswahl im Panel, wird die Karte abgelehnt. Der häufigste Fehler beim Serverwechsel ist ein
    GAN-Server ohne `--port 8001`: Er lauscht auf dem LoRA-Port, und ohne Prüfung läge unbemerkt
    eine GAN-Karte unter LoRA – genau der Vergleich, den der Demonstrator zeigen soll, wäre verfälscht.
    Die Prüfung liest eine Klartextzeile. Ein eigener Antwortkopf in `card-server` wäre robuster,
    hätte aber eine Änderung an SpriteGen gebraucht.
24. **HTTP ist erlaubt, aber nur zu localhost.** Laut Unity-Doku sperrt die Player-Einstellung
    „Allow downloads over HTTP: Not allowed“ HTTP ohne Ausnahme, also auch zu `127.0.0.1`. Der
    Builder stellt sie deshalb auf „Always allowed“. Damit das keine Lücke öffnet, lehnt
    `HttpCardSource` unverschlüsseltes HTTP zu anderen Rechnern selbst ab.

### Kamera und Bedienung

25. **Verschieben durch Greifen.** Wer mit rechter oder mittlerer Maustaste zieht, greift den Punkt
    unter der Maus, und das Spielfeld bleibt exakt daran kleben – unabhängig von Zoom und Bildrate.
26. **Zoom zum Mauszeiger hin, mit Grenzen.** Der Punkt unter dem Cursor bleibt stehen. Die sichtbare
    Höhe liegt zwischen etwa 5 und 32 Wabenhöhen (`orthographicSize` 2,5 bis 16), einstellbar im
    Inspector. Über dem Kartenpanel wird weder gegriffen noch gezoomt.
27. **Die Pause schaltet Komponenten ab, statt sich auf die Spielzeit zu verlassen.** Mauseingaben
    hängen nicht an `Time.timeScale`, die Kamera würde sich sonst trotz Pause bewegen. Das Pausemenü
    schaltet deshalb eine Liste von Komponenten ab: Kartenlegen und Kamera.
28. **Esc pausiert im Spielfeld und beendet nur im Hauptmenü.** Laut GDD beendet Esc überall. In einer
    Vorführung würde ein versehentliches Esc dann die Demo beenden. Das × oben rechts beendet immer,
    auch bei geöffnetem Pausemenü.
29. **Rechtsklick entfernt, Ziehen verschiebt.** Die rechte Maustaste verschiebt seit #4 das
    Spielfeld. Als Klick zählt deshalb nur, was sich zwischen Drücken und Loslassen höchstens 6
    Bildschirmpixel bewegt hat, alles darüber bleibt Verschieben. Entfernt werden darf jede Karte.
    Ein leergeräumtes Spielfeld verhält sich wie zu Beginn (Entscheidung 37): Die erste Karte darf
    überall liegen. Entsteht durch das Entfernen eine Insel, ist das erlaubt. Neue Karten brauchen
    weiterhin nur einen Nachbarn.
30. **Entfernen bricht Laden ab und gibt Speicher frei.** Lädt eine Karte noch, wird ihr Ladevorgang
    abgebrochen, sonst setzte die fertige Karte das Feld später wieder. Textur und Sprite einer
    entfernten Karte werden sofort freigegeben, bei 512 px rund 1,4 MB je Karte, statt erst beim
    Verlassen der Szene.
31. **„Alles zurücksetzen“ fragt einmal nach.** Der erste Klick zeigt „Wirklich zurücksetzen?“, erst
    ein zweiter innerhalb von 3 s räumt ab. Danach ist das Spielfeld leer und die Ansicht wie zu
    Beginn, die Auswahl im Panel bleibt. Ein versehentlicher Klick während der
    Vorführung kostet so nicht das ganze Spielfeld.
32. **Der Live-Schalter folgt der Erreichbarkeit des Servers.** Beim Start und bei jedem Modellwechsel
    fragt das Spiel die Statusseite des Servers ab, höchstens 2 s lang. Antwortet der Server des
    gewählten Modells, steht der Schalter an, sonst aus. Von Hand umgelegt gilt bis zum nächsten
    Modellwechsel. Ein Server, der gerade noch sein Modell lädt, zählt als nicht erreichbar.
    Seit dem 07.12.2026 fragt das Spiel außerdem alle 3 s nach und meldet nur Änderungen. Vorher blieb
    der Stand vom Start stehen: Ein Server, der nach dem Spiel startete, blieb aus, und nach einem
    Neustart mit einem Lauf, der Haus kennt, stand unter Haus weiter „nur vorgeneriert“. In beiden
    Fällen kamen Platzhalter statt Karten vom Server. Abgeschaltet wird Live erst nach zwei
    ausbleibenden Antworten in Folge, und solange Karten laden, fragt das Spiel nicht nach: Ein Server,
    der gerade rechnet, soll nicht kurz als weg gelten.
33. **Live-Lampe und Ladekreis.** Steht die Quelle auf Live, blinkt neben dem Status eine rote Lampe
    „LIVE“. Im Publikum sieht man so, dass die Karten in diesem Moment entstehen. Auf jeder Wabe,
    deren Karte gerade lädt, dreht sich ein Ladekreis wie im GDD-Mockup: grauer Ring, terrakottafarbener
    Bogen. Er erscheint erst nach 0,15 s, damit er bei vorgenerierten Karten nicht aufblitzt, und
    dreht in der Pause weiter, weil der Server weiterrechnet.
34. **Panel von oben nach unten: Modell, Kartenart, Spielfeld, Quelle mit Status.** Das Modell
    steht oben, wie im GDD und weil es um diesen Vergleich geht. Die Kartenart folgt als 2×2-Raster
    für den nächsten Klick. Abgesetzt darunter steht, was das ganze Spielfeld betrifft: „Speichern“
    und „Laden“ nebeneinander, darunter „Alles zurücksetzen“. Ganz unten stehen Quelle und Status:
    Live-Lampe und Meldung gehören zum Schalter direkt darüber. Auch Speichern und Laden melden
    sich in dieser Statuszeile.
35. **Kartenarten ohne Live-Modell kommen vorgeneriert.** Die Statusseite von `card-server` listet,
    welche Kartenarten der laufende Lauf kann. Fehlt eine oder steht dort „kein Modell“, schreibt
    das Panel im Live-Modus „nur vorgeneriert“ darunter, und ein Klick legt eine vorgenerierte
    Karte. Das ist kein stiller Ersatz: Die Beschriftung kündigt es vorher an, der Status nennt es
    beim Legen. Ohne diese Angabe würde erst nach dem Klick ein Fehler erscheinen.
36. **„An Nachbarn anpassen“ nur für LoRA, zu Beginn aus.** Laut Entscheidung in SpriteGen vom
    07.12.2026 nutzt `card-server` die Nachbarn nur beim LoRA, es malt die neue Karte per Inpainting
    in deren Ränder hinein. Das GAN kann das nicht. Der Schalter steht unter „Live-Generierung“ und
    ist bei GAN und bei vorgenerierten Karten ausgegraut, darunter steht der Grund. Er steht zu
    Beginn aus, damit LoRA- und GAN-Karten unter denselben Bedingungen entstehen. Eingeschaltet
    zeigt er in der Vorführung, was das LoRA mit Kontext kann. Mit geht je
    Nachbar genau das Bild, aus dem seine Karte entstand: Das Spiel hält die Bytes jeder Karte bis
    zum Entfernen, denn die Textur ist nach dem Laden nicht mehr lesbar. Karten, die noch laden,
    haben kein Bild und fehlen. Ohne fertigen Nachbarn bleibt es beim `GET`, etwa bei der ersten
    Karte, so laufen ältere Server weiter. Der Status liest aus den Antwortköpfen, was der Server tatsächlich
    getan hat, statt es aus der Anfrage zu schließen. Geprüft am 07.12.2026 mit `lora-sdxl-001`: zwei
    Häuser, darunter eine Wiese, der Server meldet `ne,nw (Inpainting)`.
37. **Das Spielfeld beginnt leer.** Bis zum 21.12.2026 lag in der Mitte eine grüne Platzhalter-
    Startkarte. #5 wollte sie durch eine echte Karte ersetzen. Sie blieb aber dauerhaft stehen und
    störte, deshalb fällt sie ganz weg: Die erste Karte darf überall liegen, jede weitere muss an eine
    vorhandene grenzen. So steht es auch im GDD, dort ist keine feste Startkachel vorgesehen. Die
    Regel dafür gab es schon für ein leergeräumtes Spielfeld (Entscheidung 29). Auf dem leeren
    Spielfeld sind keine Felder markiert, die Vorschau unter der Maus zeigt, wo die Karte landet.
    „Alles zurücksetzen“ führt ebenfalls zum leeren Spielfeld. Der Controller leert die Tilemaps beim
    Start, so beginnt auch eine noch mit Startkarte gebaute Szene leer.
38. **Spielfelder als JSON speichern, mit den Bildern.** „Speichern“ schreibt je Karte Zelle,
    Kartenart, Modell, Quelle und das Bild, aus dem sie entstand, als Base64, dazu die Ansicht
    (`PlayfieldFile`). Die Bilder gehören in die Datei: Live erzeugte Karten gibt es sonst nirgends,
    und Verweise auf einzelne Bilddateien brächen beim Weitergeben. Das Spiel hält die Bytes ohnehin
    schon für „An Nachbarn anpassen“ (Entscheidung 36). Die Datei nutzt Kennungen wie `wiese` und
    `lora` statt Enum-Zahlen, damit sie lesbar bleibt und sich in Python auswerten lässt, und trägt
    `format` und `version`. Geschrieben wird mit `JsonUtility`, ohne zusätzliches Paket. Karten, die
    noch laden, fehlen. Beim Laden entstehen erst alle neuen Karten, dann räumt das Spiel das alte
    Spielfeld ab: Taugt keine Karte der Datei, bleibt das alte stehen. Unbrauchbare Karten fallen
    einzeln weg, der Status nennt ihre Zahl. Ein durch Entfernen geteiltes Spielfeld lädt ebenfalls,
    die Regel „muss angrenzen“ gilt nur beim Legen. Laden fragt nicht nach, denn die Auswahl im
    Dateidialog ist schon die bewusste Entscheidung.
    Seit dem 21.12.2026 lädt auch „Spielfeld laden“ im Hauptmenü, so lässt sich ein vorbereitetes
    Spielfeld ohne Umweg vorführen. Das Menü liest die Datei selbst und meldet Fehler dort, wo
    geklickt wurde: ein paar Sekunden lang statt des Esc-Hinweises. Erst eine lesbare Datei mit
    mindestens einer Karte startet das Spielfeld. Die Karten baut dann der Controller aus dem
    übergebenen Stand (`PendingPlayfield`), denn nur in der Spielfeld-Szene gibt es den
    Kartengenerator. Seine Meldung „Geladen: …“ überschreibt die erste Serverprüfung nicht, Schalter
    und Live-Lampe zeigen deren Ergebnis trotzdem.
39. **Dateidialog von Windows über `comdlg32`.** Unity hat zur Laufzeit keinen Dateidialog,
    `EditorUtility.SaveFilePanel` gibt es nur im Editor, und ein fremdes Paket widerspräche
    Entscheidung 2. `FileDialog` ruft deshalb `GetSaveFileNameW` und `GetOpenFileNameW` direkt auf,
    im Editor wie im Build, nur unter Windows. Der Dialog startet im zuletzt benutzten Ordner, beim
    ersten Mal in den Dokumenten. Windows nimmt mitunter den Ordner, den es sich selbst für das
    Programm gemerkt hat. Im Editor teilt sich DorfGen diese Erinnerung mit Unitys eigenen Dialogen.
    Nach dem Dialog legt ein Klick 0,3 s lang keine Karte, damit der Doppelklick auf die Datei nicht
    zugleich eine Karte setzt. Geprüft am 21.12.2026 im Editor: drei Karten über beide Dialoge
    gespeichert und wieder geladen, aus dem Hauptmenü per Doppelklick auf die Datei, ohne dass dabei
    eine Karte entstand. Ein echtes Esc schließt nur den Dialog: Es kommt im Spiel nicht an und
    beendet es im Hauptmenü nicht.

### Repository

40. **Offizielle Unity-Vorlagen für `.gitignore` und `.gitattributes`.** Ergänzt sind nur VS Code,
    Visual-Studio-Berichte und die lokalen Claude-Einstellungen. Grafiken und Schriften liegen in
    Git LFS.
41. **Planung über GitHub-Issues.** Commits schließen ihr Issue über `Closes #N` und begründen in der
    Nachricht, warum etwas so umgesetzt ist. Seit dem 28.12.2026 ist das Repository öffentlich, damit die
    Arbeit darauf verweisen kann.
42. **Paket `com.unity.pipeline` für Prüfungen ohne Maus.** Seit 08.12.2026 steuert die Unity CLI den
    offenen Editor: neu kompilieren, Play-Modus starten, per `script eval` Karten legen, die
    Spielansicht als PNG aufnehmen und die Konsole auf Fehler prüfen. Vorher lief das per
    Bildschirmsteuerung, und Fenster, die immer im Vordergrund liegen, verdeckten Teile der
    Spielansicht. Das Paket ist nur ein Werkzeug, das Spiel nutzt es nicht. Es zieht
    `com.unity.nuget.newtonsoft-json` mit.
43. **Material zur Arbeit liegt in `anhang/`.** Dort stehen die Bildschirmfotos aus Abb. 1 der Arbeit und zwei
    gespeicherte Spielfelder mit live erzeugten Karten. Die Modelle sind nicht veröffentlicht, mit den
    Spielfeldern sieht man echte Karten trotzdem im Spiel. Aus dem digitalen Anhang der Arbeit gehört nur
    `DorfGen.zip` hierher, und das ist dieses Repository als ZIP-Archiv. Auswertung, Motivzahlen und
    Lizenzangaben gehören zu SpriteGen. Bilder, die nur die README braucht, liegen in `docs/`.

## Abweichungen vom GDD

| GDD | Umsetzung | Grund oder Stand |
|---|---|---|
| Dropdown oben links zum Umschalten zwischen LoRA-Diffusion und GAN-Baseline | Umschalter im Panel links | gleiche Funktion, alle Auswahlen an einer Stelle. Siehe Entscheidung 19 |
| Auswahl des Kacheltyps unten | Panel am linken Rand | Platz für Kartenart, Modell und Statusmeldungen |
| Kacheltypen Wald, Dorf, Wasser, Wiese, Feld | Wiese, Wald, Feld, Haus | Forschungsdesign, Entscheidung vom 09.11.2026 |
| Kacheln entstehen isoliert, nahtlose Übergänge (Inpainting mit den Nachbarkanten) sind bewusst ausgeklammert und für den Ausblick vorgemerkt: Beim GAN gingen sie nur mit größerem Umbau, und mit Kontext für nur ein Modell prüfte der Vergleich nicht mehr dieselbe Aufgabe | Schalter „An Nachbarn anpassen“: Das LoRA malt die neue Karte in die Ränder der Nachbarn hinein | nur für LoRA, zu Beginn aus und ausdrücklich zuschaltbar. Der Modellvergleich nutzt weiter isoliert erzeugte Karten, der Schalter zeigt in der Vorführung den Ausblick des GDD. Siehe Entscheidung 36 |
| Platzierung ohne Regeln | die erste Karte liegt frei, jede weitere muss an eine vorhandene grenzen, ohne Passungsprüfung | hält die Landschaft zusammenhängend |
| Ein Server startet einmal und hält beide Modelle geladen | je Modell ein Server, live läuft immer nur einer | keine Konkurrenz um GPU und Grafikspeicher, Latenz je Modell messbar (SpriteGen, 04.11.2026) |
| Esc beendet auf jedem Screen | Esc pausiert im Spielfeld, × beendet | siehe Entscheidung 28 |
| Hauptmenü mit „Starten“ und „Beenden“ | dazu „Spielfeld laden“ | vorbereitete Spielfelder ohne Umweg vorführen, siehe Entscheidung 38 |
| Keine Speicherstände | Spielfeld als JSON speichern und laden | Wunsch vom 21.12.2026: gelegte Landschaften festhalten, vorführen und in Python auswerten. Siehe Entscheidung 38 |

## Vorgehen bei Änderungen

1. Änderung im Code. Szenen und Grafiken werden nur über den Builder geändert.
2. Prüfung außerhalb von Unity: Die Skripte werden gegen die Unity-Assemblies kompiliert,
   Geometrie wie Nachbarn und Zuschnitt wird numerisch nachgerechnet.
3. Prüfung in Unity: Kompilieren abwarten, Szenen neu aufbauen, im Play-Modus nach einer kurzen
   Checkliste testen. Rendering und Eingabe lassen sich nur dort zuverlässig prüfen. Das geht auch
   von der Kommandozeile (Entscheidung 42), etwa:
   ```powershell
   $env:UNITY_PROJECT_PATH = (Get-Location).Path   # im Ordner des Repositorys
   unity recompile
   unity command editor.playmode start
   unity command capture game_view --output-path "$env:TEMP\dorfgen.png"
   unity command console status
   unity command editor.playmode stop
   ```
4. Commit mit Begründung und `Closes #N`, dann Push.

Code, Commit-Nachrichten und Dokumentation sind überwiegend mit Claude (Claude Code) entstanden, wie in
Anhang A der Arbeit angegeben. Alle Commits nach dem leeren Ausgangsprojekt tragen eine Zeile `Co-Authored-By`.

### Fallstricke

- **Erst kompilieren lassen, dann neu aufbauen.** Am 14.10.2026 wurde die Szene 13 Sekunden vor dem
  Ende des Kompilierens gebaut, noch mit dem alten Builder. Die Kamera-Komponente fehlte, und die
  Pause sperrte gar nichts mehr.
- **Nach Änderungen an gespeicherten Feldern und nach einem Pull die Szenen neu aufbauen.** Unity
  übernimmt alte Verknüpfungen nicht, wenn ein Feld umbenannt wird oder seinen Typ wechselt.
  Beispiele: `gameplay` wurde von einem Einzelwert zur Liste, `haus` wurde zu `wald`, `live` zu `gan`.
- **Szenen nicht dauerhaft per Hand ändern.** Der nächste Aufbau überschreibt sie. Einstellungen,
  die bleiben sollen, gehören in ein Asset wie `Kartenquelle.asset`.
- **GAN-Server immer mit `--port 8001` starten.** Ohne lauscht er auf dem LoRA-Port. Das Spiel lehnt
  die Karten dann ab und nennt im Panel den richtigen Befehl.
- **Unity kompiliert im Hintergrund nicht von selbst.** Am 07.12.2026 lief das Spiel noch mit den
  Assemblies vom 19.11.2026, weil das Editor-Fenster keinen Fokus bekommen hatte. Abhilfe: Strg+R im
  Editor oder `unity recompile`.
- **Spielfeld per CLI nur in der Spielschleife laden.** `LoadFrom` direkt aus `script eval`
  meldete am 21.12.2026 „Not allowed to override geometry on sprite“, und „Error Pause“ hielt den
  Play-Modus an. Nach `await Awaitable.NextFrameAsync()` lädt es fehlerfrei, ebenso über den Button.
- **Git LFS ist Pflicht.** Ohne LFS fehlen nach dem Klonen Grafiken und Schriften.

## Offene Punkte

- **Dateidialog im Build:** Speichern und Laden sind im Editor geprüft, in einem Windows-Build noch
  nicht.
- **Kamera:** Das Spielfeld lässt sich ganz aus dem Bild schieben. Eine Begrenzung oder eine Taste
  „zurück zur Mitte“ wäre für Vorführungen hilfreich.
- **Vorgenerierte Karten:** Für alle Kartenarten liegen nur Platzhalter (angelegt von „Szenen neu
  aufbauen“). Echte Karten schreibt `export-cards` aus SpriteGen, etwa aus `gan-sdxl-001` und
  `lora-sdxl-001`. Live kommen alle vier Arten einschließlich Haus vom Server, geprüft am 07.12.2026.
  Echte Karten ohne Modelle zeigen die gespeicherten Spielfelder in `anhang/`.
