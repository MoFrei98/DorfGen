using DorfGen.Cards;
using DorfGen.Core;
using DorfGen.Playfield;
using DorfGen.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace DorfGen.EditorTools
{
    /// <summary>
    /// Baut Hauptmenü und Spielfeld-Szene aus Code auf. Die Szenen sind damit
    /// jederzeit reproduzierbar - statt eines binären Artefakts, das man im
    /// Diff nicht nachvollziehen kann.
    /// </summary>
    public static class DorfGenSceneBuilder
    {
        const string ScenesFolder = "Assets/Scenes";
        const string MainMenuPath = ScenesFolder + "/MainMenu.unity";
        const string PlayfieldPath = ScenesFolder + "/Playfield.unity";
        const string CardSettingsPath = "Assets/Settings/Kartenquelle.asset";

        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        /// <summary>Breite und Innenabstand des Kartenpanels.</summary>
        const float PanelWidth = 360f;
        const int PanelPadding = 28;

        /// <summary>Deko-Sechsecke im Hintergrund: x, y, Höhe, Deckkraft, gefüllt.</summary>
        static readonly (float X, float Y, float Height, float Alpha, bool Filled)[] DecorHexes =
        {
            (-660f, 250f, 240f, 0.10f, false),
            (-500f, -70f, 150f, 0.13f, true),
            (640f, 300f, 190f, 0.09f, true),
            (720f, -60f, 260f, 0.10f, false),
            (-760f, -330f, 170f, 0.08f, true),
            (520f, -360f, 210f, 0.11f, false),
            (180f, 430f, 130f, 0.07f, true),
            (-230f, -430f, 140f, 0.08f, false),
        };

        /// <summary>Seitenverhältnis des erzeugten Sechsecks (Breite zu Höhe).</summary>
        const float HexAspect = 222f / 256f;

        static TMP_FontAsset font;
        static Sprite roundedFill;
        static Sprite roundedOutline;
        static Sprite backdrop;
        static Sprite hexFill;
        static Sprite hexOutline;
        static Sprite tileFill;
        static Sprite tileOutline;
        static Sprite circle;
        static Sprite spinnerRing;
        static Sprite spinnerArc;

        [MenuItem("DorfGen/Szenen neu aufbauen (Hauptmenü + Spielfeld)", false, 20)]
        public static void RebuildScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!EnsureFont())
            {
                // Nach dem Paketimport stehen die Assets erst im nächsten Frame in
                // der Datenbank. Dann selbst weiterbauen, statt den Nutzer nochmal
                // klicken zu lassen.
                EditorApplication.delayCall += ContinueAfterImport;
                return;
            }

            BuildEverything();
        }

        static void ContinueAfterImport()
        {
            font = ResolveFont();
            if (font == null)
            {
                Debug.LogError("[DorfGen] Die TextMeshPro Essential Resources ließen sich nicht laden. " +
                               "Bitte einmal 'Window > TextMeshPro > Import TMP Essential Resources' " +
                               "ausführen und den Menüpunkt erneut starten.");
                return;
            }

            BuildEverything();
        }

        static void BuildEverything()
        {
            DorfGenUIArt.EnsureGenerated();
            DorfGenPlaceholderCards.EnsureExist();
            LoadSprites();

            DorfGenUIArt.EnsureFolder(ScenesFolder);
            BuildMainMenu();
            BuildPlayfield();
            RegisterBuildScenes();
            AllowLocalHttp();

            EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

            // Die neue Szene im Project-Fenster markieren, damit sichtbar ist,
            // dass tatsächlich etwas entstanden ist.
            var mainMenuAsset = AssetDatabase.LoadAssetAtPath<Object>(MainMenuPath);
            Selection.activeObject = mainMenuAsset;
            EditorGUIUtility.PingObject(mainMenuAsset);

            Debug.Log($"[DorfGen] Szenen erzeugt: {MainMenuPath} und {PlayfieldPath}. " +
                      "Beide sind in den Build Settings eingetragen, MainMenu als Startszene.");
        }

        [MenuItem("DorfGen/Nur UI-Grafiken neu erzeugen", false, 21)]
        public static void RebuildArtOnly()
        {
            DorfGenUIArt.EnsureGenerated();
            Debug.Log($"[DorfGen] UI-Grafiken neu erzeugt unter {DorfGenUIArt.Folder}.");
        }

        // ------------------------------------------------------------ Hauptmenü

        static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var actions = CreateSystems();
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("MainMenuCanvas");
            var root = (RectTransform)canvas.transform;

            // Sichtbar speichern - MainMenuController blendet zur Laufzeit selbst aus.
            var fadeGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 1f;

            CreateBackdrop(root);
            CreateDecor(root);

            var content = CreateContentColumn(root);
            CreateLogo(content);

            var title = NewText("Titel", content, "DorfGen", 116f, DorfGenPalette.Forest,
                TextAlignmentOptions.Center, FontStyles.Bold);
            title.characterSpacing = 4f;
            AddLayout(title.rectTransform, -1f, 126f);

            var tagline = NewText("Untertitel", content,
                "Kachel für Kachel eine Landschaft wachsen lassen.",
                30f, DorfGenPalette.Slate);
            AddLayout(tagline.rectTransform, -1f, 42f);

            AddSpacer(content, "Abstand", 28f);

            var buttons = CreateButtonStack(content);
            var startButton = CreatePrimaryButton(buttons, "Button_Starten", "Starten");
            var loadButton = CreateSecondaryButton(buttons, "Button_Laden", "Spielfeld laden");
            var quitButton = CreateSecondaryButton(buttons, "Button_Beenden", "Beenden");

            UnityEventTools.AddPersistentListener(startButton.onClick, actions.StartGame);
            UnityEventTools.AddPersistentListener(loadButton.onClick, actions.LoadPlayfield);
            UnityEventTools.AddPersistentListener(quitButton.onClick, actions.QuitApplication);

            AddSpacer(content, "Abstand_Hinweis", 10f);

            // Zugleich die Meldungszeile: Laesst sich ein Spielfeld nicht laden, steht
            // hier eine Weile der Grund.
            var hint = NewText("Hinweis_Escape", content, "Esc beendet die Anwendung", 19f,
                DorfGenPalette.WithAlpha(DorfGenPalette.Slate, 0.75f));
            AddLayout(hint.rectTransform, -1f, 26f);

            CreateFooter(root);

            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            Wire(controller, ("fadeGroup", fadeGroup), ("content", content), ("firstSelected", startButton),
                ("hint", hint));
            Wire(actions, ("menu", controller));

            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        static RectTransform CreateContentColumn(RectTransform root)
        {
            var content = NewRect("Content", root);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = new Vector2(0f, 24f);
            content.sizeDelta = new Vector2(900f, 0f);

            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.MiddleCenter;
            column.spacing = 12f;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            // Höhe folgt dem Inhalt, Breite bleibt bei den gesetzten 900.
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            return content;
        }

        static RectTransform CreateButtonStack(RectTransform content)
        {
            var buttons = NewRect("Buttons", content);

            var stack = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.childAlignment = TextAnchor.MiddleCenter;
            stack.spacing = 16f;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = false;
            stack.childForceExpandHeight = false;

            return buttons;
        }

        static void CreateLogo(RectTransform content)
        {
            var holder = NewRect("Logo", content);
            AddLayout(holder, -1f, 132f);

            var mark = NewImage("Wabe", holder, hexFill, DorfGenPalette.Moss);
            mark.raycastTarget = false;
            Center(mark.rectTransform, new Vector2(132f * HexAspect, 132f));

            var inner = NewImage("Wabe_Innen", mark.transform, hexOutline,
                DorfGenPalette.WithAlpha(DorfGenPalette.Cream, 0.8f));
            inner.raycastTarget = false;
            Center(inner.rectTransform, new Vector2(74f * HexAspect, 74f));
        }

        static void CreateBackdrop(RectTransform root)
        {
            var image = NewImage("Hintergrund", root, backdrop, Color.white);
            image.raycastTarget = false;
            Stretch(image.rectTransform);
        }

        static void CreateDecor(RectTransform root)
        {
            var decor = NewRect("Deko", root);
            Stretch(decor);

            for (int i = 0; i < DecorHexes.Length; i++)
            {
                var spec = DecorHexes[i];
                var sprite = spec.Filled ? hexFill : hexOutline;

                var hex = NewImage($"Wabe_{i + 1:00}", decor, sprite,
                    DorfGenPalette.WithAlpha(DorfGenPalette.Moss, spec.Alpha));
                hex.raycastTarget = false;

                Center(hex.rectTransform, new Vector2(spec.Height * HexAspect, spec.Height));
                hex.rectTransform.anchoredPosition = new Vector2(spec.X, spec.Y);
            }
        }

        static void CreateFooter(RectTransform root)
        {
            var note = NewText("Fusszeile_Thesis", root,
                "Demonstrator zur Bachelorarbeit · Stilkonsistente Generierung von 2D-Pixel-Art-Tile-Sprites",
                19f, DorfGenPalette.WithAlpha(DorfGenPalette.Slate, 0.9f),
                TextAlignmentOptions.Left);
            AnchorTo(note.rectTransform, new Vector2(0f, 0f), new Vector2(48f, 34f), new Vector2(1100f, 30f));

            var version = NewText("Fusszeile_Version", root, "Prototyp (MVP)", 19f,
                DorfGenPalette.WithAlpha(DorfGenPalette.Slate, 0.9f), TextAlignmentOptions.Right);
            AnchorTo(version.rectTransform, new Vector2(1f, 0f), new Vector2(-48f, 34f), new Vector2(420f, 30f));
            version.gameObject.AddComponent<VersionLabel>();
        }

        // ----------------------------------------------------------- Spielfeld

        static void BuildPlayfield()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Esc beendet hier nicht, sondern öffnet das Pausemenü.
            var actions = CreateSystems(quitOnEscape: false);
            var camera = CreateCamera();
            CreateEventSystem();
            CreateGlobalLight();

            // Verschieben und Zoomen - das Spielfeld wächst über den Bildrand hinaus.
            var cameraControl = camera.gameObject.AddComponent<PlayfieldCamera>();

            // Der Hintergrund braucht einen eigenen Canvas hinter der Spielwelt:
            // im Overlay-HUD läge er über dem Spielfeld und würde es verdecken.
            var background = CreateCanvas("HintergrundCanvas");
            background.renderMode = RenderMode.ScreenSpaceCamera;
            background.worldCamera = camera;
            background.planeDistance = 50f;
            background.sortingOrder = -100;
            CreateBackdrop((RectTransform)background.transform);

            var cards = new GameObject("Kartenquelle").AddComponent<CardGenerator>();
            Wire(cards, ("settings", LoadOrCreateCardSettings()));

            var canvas = CreateCanvas("HudCanvas");
            var root = (RectTransform)canvas.transform;

            var panel = CreateCardPanel(root);
            var controller = CreateBoard(cards, panel, cameraControl);

            // "Alles zurücksetzen" räumt das Spielfeld ab und holt die Ansicht zurück.
            var reset = panel.GetComponentInChildren<ConfirmButton>();
            UnityEventTools.AddPersistentListener(reset.OnConfirmed, controller.ResetPlayfield);
            UnityEventTools.AddPersistentListener(reset.OnConfirmed, cameraControl.ResetView);

            var files = panel.transform.Find("Spielfeld_Datei");
            UnityEventTools.AddPersistentListener(files.Find("Button_Speichern").GetComponent<Button>().onClick,
                controller.SavePlayfield);
            UnityEventTools.AddPersistentListener(files.Find("Button_Laden").GetComponent<Button>().onClick,
                controller.LoadPlayfield);

            var hint = NewText("Hinweis", root,
                "Linksklick: Karte legen · Rechtsklick: Karte entfernen · Rechts oder Mitte ziehen: verschieben · " +
                "Mausrad: zoomen · Esc: Pause",
                19f, DorfGenPalette.WithAlpha(DorfGenPalette.Slate, 0.75f));
            AnchorTo(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1400f, 28f));

            CreatePauseMenu(root, actions, controller, cameraControl);

            // Beenden oben rechts, auf jedem Screen erreichbar (GDD Abschnitt 4) -
            // als Letztes angelegt, damit er auch über dem Pausemenü klickbar bleibt.
            var quitButton = CreateIconButton(root, "Button_Beenden", "×");
            AnchorTo(quitButton.image.rectTransform, new Vector2(1f, 1f),
                new Vector2(-36f, -36f), new Vector2(72f, 72f));
            UnityEventTools.AddPersistentListener(quitButton.onClick, actions.QuitApplication);

            EditorSceneManager.SaveScene(scene, PlayfieldPath);
        }

        static PlayfieldController CreateBoard(CardGenerator cards, CardPanel panel, PlayfieldCamera view)
        {
            var freeCellTile = CreateTileAsset("tile_free_cell", tileOutline,
                DorfGenPalette.WithAlpha(DorfGenPalette.Moss, 0.5f));
            var hoverTile = CreateTileAsset("tile_hover", tileFill, new Color(1f, 1f, 1f, 0.3f));
            var previewTile = CreateTileAsset("tile_preview", tileFill,
                DorfGenPalette.WithAlpha(DorfGenPalette.Moss, 0.4f));

            // Lückenlose Waben mit Spitze oben ("Hexagon Point Top"). Der
            // Mittelpunkt von Zelle (0,0) liegt im Ursprung, also in der Bildmitte.
            // Das Spielfeld beginnt leer, die erste Karte darf überall liegen.
            var go = new GameObject("Spielfeld", typeof(Grid));
            var grid = go.GetComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Hexagon;
            grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;
            grid.cellSize = HexGeometry.CellSize;

            var freeCells = CreateTilemap("Freie_Felder", go.transform);
            var tiles = CreateTilemap("Kacheln", go.transform);

            // Die Mouse-over-Markierung liegt über den Karten.
            var hover = CreateTilemap("Hover", go.transform);
            hover.GetComponent<TilemapRenderer>().sortingOrder = 1;

            var spinner = CreateSpinnerTemplate(go.transform);

            var controller = go.AddComponent<PlayfieldController>();
            Wire(controller, ("tiles", tiles), ("freeCells", freeCells), ("hover", hover),
                ("cards", cards), ("panel", panel), ("view", view),
                ("freeCellTile", freeCellTile), ("hoverTile", hoverTile), ("previewTile", previewTile),
                ("spinnerTemplate", spinner));

            return controller;
        }

        // --------------------------------------------------------- Kartenpanel

        static CardPanel CreateCardPanel(RectTransform root)
        {
            // Das Panel nimmt Klicks selbst an, damit sie nicht aufs Spielfeld darunter fallen.
            var background = NewImage("Kartenpanel", root, roundedFill,
                new Color(1f, 1f, 1f, 0.6f), Image.Type.Sliced);
            var rect = background.rectTransform;
            AnchorTo(rect, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(PanelWidth, 0f));

            var column = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(PanelPadding, PanelPadding, PanelPadding, PanelPadding);
            column.spacing = 12f;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            // Höhe folgt dem Inhalt, die Breite bleibt fest.
            var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var outline = NewImage("Rahmen", rect, roundedOutline,
                DorfGenPalette.WithAlpha(DorfGenPalette.Line, 0.95f), Image.Type.Sliced);
            outline.raycastTarget = false;
            Stretch(outline.rectTransform);
            outline.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // Oben das Modell - der Vergleich, um den es geht, im GDD ebenfalls oben.
            // Darunter die Kartenart fuer den naechsten Klick und, abgesetzt, was das ganze
            // Spielfeld betrifft: Speichern, Laden, Zuruecksetzen. Ganz unten die Quelle mit
            // der Rueckmeldung dazu: Live-Lampe und Status gehoeren zum Schalter direkt
            // darueber. In der Statuszeile melden sich auch Speichern und Laden.
            AddHeading(rect, "Überschrift_Modell", "Modell");
            var models = CreateToggleGroup(rect, "Modelle");
            CreateToggle(models, "Toggle_LoRA", CardModel.Lora.Label(), true);
            var gan = CreateToggle(models, "Toggle_GAN", CardModel.Gan.Label(), false);

            AddDivider(rect, "Trenner_Kartenart");

            // Kann der laufende Server eine Art nicht, schreibt das Panel im Live-Modus
            // "nur vorgeneriert" darunter - deshalb sind die Zellen zweizeilig hoch.
            AddHeading(rect, "Überschrift_Kartenart", "Kartenart");
            var types = CreateToggleGrid(rect, "Kartenarten", 2, 60f);
            var wiese = CreateToggle(types, "Toggle_Wiese", "Wiese", true);
            var wald = CreateToggle(types, "Toggle_Wald", "Wald", false);
            var feld = CreateToggle(types, "Toggle_Feld", "Feld", false);
            var haus = CreateToggle(types, "Toggle_Haus", "Haus", false);

            AddDivider(rect, "Trenner_Spielfeld");

            // Spielfeld als JSON samt Kartenbildern sichern und wieder laden, ueber den
            // Dateidialog von Windows. Verdrahtet wird ebenfalls in BuildPlayfield.
            var files = NewRect("Spielfeld_Datei", rect);
            AddLayout(files, -1f, 52f);
            var filesLayout = files.gameObject.AddComponent<HorizontalLayoutGroup>();
            filesLayout.spacing = 12f;
            filesLayout.childControlWidth = true;
            filesLayout.childControlHeight = true;
            filesLayout.childForceExpandWidth = true;
            filesLayout.childForceExpandHeight = true;
            CreateSecondaryButton(files, "Button_Speichern", "Speichern", -1f, 52f, 22f);
            CreateSecondaryButton(files, "Button_Laden", "Laden", -1f, 52f, 22f);

            // Zweistufig: Der erste Klick fragt nach, erst der zweite setzt zurueck.
            // Verdrahtet wird in BuildPlayfield, wenn Spielfeld und Kamera stehen.
            var reset = CreateSecondaryButton(rect, "Button_Zuruecksetzen", "Alles zurücksetzen",
                -1f, 52f, 22f);
            var confirm = reset.gameObject.AddComponent<ConfirmButton>();
            Wire(confirm, ("label", reset.GetComponentInChildren<TMP_Text>()));

            var confirmSettings = new SerializedObject(confirm);
            confirmSettings.FindProperty("confirmText").stringValue = "Wirklich zurücksetzen?";
            confirmSettings.FindProperty("confirmColor").colorValue = DorfGenPalette.Terracotta;
            confirmSettings.ApplyModifiedPropertiesWithoutUndo();

            AddDivider(rect, "Trenner_Quelle");

            // Aus: vorgenerierte Karten aus dem Ordner des Modells, an: live vom Server
            // des Modells. Stellt sich bei jedem Modellwechsel nach dem Server.
            AddHeading(rect, "Überschrift_Quelle", "Quelle");
            var live = CreateSwitchRow(rect, "Schalter_Live", "Live-Generierung");

            // Unterpunkt von Live, nur für die LoRA-Diffusion: Die Bilder der angrenzenden
            // Karten gehen mit, und das LoRA malt die neue Karte in deren Ränder hinein.
            // Steht zu Beginn aus, sonst entstünden LoRA- und GAN-Karten unter
            // ungleichen Bedingungen. Zwei Zeilen hoch: Wirkt der Schalter nicht, steht
            // darunter, warum. Etwas kleiner, damit die Beschriftung neben den Schalter passt.
            var neighbors = CreateSwitchRow(rect, "Schalter_Nachbarn", "An Nachbarn anpassen", 20f, 52f);
            var neighborsRow = neighbors.transform.parent.gameObject.AddComponent<CanvasGroup>();
            var neighborsLabel = neighborsRow.GetComponentInChildren<TMP_Text>();

            // Statuszeile: links die Live-Lampe (nur bei Live sichtbar), rechts die Meldung.
            var statusRow = NewRect("Statuszeile", rect);
            var statusLayout = statusRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            statusLayout.childAlignment = TextAnchor.UpperLeft;
            statusLayout.spacing = 10f;
            statusLayout.childControlWidth = true;
            statusLayout.childControlHeight = true;
            statusLayout.childForceExpandWidth = false;
            statusLayout.childForceExpandHeight = false;

            var lamp = CreateLiveLamp(statusRow);

            var status = NewText("Status", statusRow, string.Empty, 18f,
                DorfGenPalette.WithAlpha(DorfGenPalette.Slate, 0.95f), TextAlignmentOptions.TopLeft);
            status.textWrappingMode = TextWrappingModes.Normal;

            // Mindesthöhe statt fester Höhe: Längere Meldungen, etwa welcher Server
            // zu starten ist, lassen das Panel wachsen, statt über den Rand zu laufen.
            // Bevorzugte Breite 0: Sonst meldet der Text die Länge einer einzigen Zeile,
            // und das Layout staucht die Lampe daneben zusammen.
            var statusSize = AddLayout(status.rectTransform, -1f, -1f);
            statusSize.preferredWidth = 0f;
            statusSize.flexibleWidth = 1f;
            statusSize.minHeight = 66f;

            var panel = rect.gameObject.AddComponent<CardPanel>();
            Wire(panel, ("wiese", wiese), ("wald", wald), ("feld", feld), ("haus", haus), ("gan", gan),
                ("live", live), ("liveLamp", lamp), ("neighbors", neighbors), ("neighborsRow", neighborsRow),
                ("neighborsLabel", neighborsLabel), ("status", status));
            return panel;
        }

        /// <summary>
        /// Rote, blinkende Lampe mit "LIVE" - zeigt neben dem Status, dass Karten
        /// gerade live vom Server kommen. Das Panel blendet sie ein und aus.
        /// </summary>
        static GameObject CreateLiveLamp(RectTransform parent)
        {
            var lamp = NewRect("Live_Lampe", parent);
            var layout = lamp.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var dot = NewImage("Punkt", lamp, circle, DorfGenPalette.LiveRed);
            dot.raycastTarget = false;
            dot.preserveAspect = true;
            FixedSize(dot.rectTransform, 14f, 14f);

            var label = NewText("Beschriftung", lamp, "LIVE", 16f, DorfGenPalette.LiveRed,
                TextAlignmentOptions.Left, FontStyles.Bold);
            FixedSize(label.rectTransform, 46f, 22f);

            var blink = lamp.gameObject.AddComponent<BlinkingGraphic>();
            Wire(blink, ("target", dot));

            lamp.gameObject.SetActive(false);
            return lamp.gameObject;
        }

        /// <summary>
        /// Zeile mit Beschriftung links und Schiebeschalter rechts. Der Schalter
        /// ist ein Toggle, Schiene und gleitenden Knopf übernimmt UISwitch.
        /// </summary>
        static Toggle CreateSwitchRow(RectTransform parent, string name, string label,
            float fontSize = 22f, float height = 44f)
        {
            const float trackWidth = 60f;
            const float trackHeight = 32f;
            const float knobSize = 24f;

            var row = NewRect(name, parent);
            AddLayout(row, -1f, height);

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var text = NewText("Beschriftung", row, label, fontSize, DorfGenPalette.Forest, TextAlignmentOptions.Left);
            AddLayout(text.rectTransform, -1f, height).flexibleWidth = 1f;

            // Der Kreis gesliced ergibt eine Pille. Der Multiplikator verkleinert den
            // Rand auf die halbe Schienenhöhe, damit die Enden genau halbrund sind.
            var track = NewImage("Schiene", row, circle, Color.white, Image.Type.Sliced);
            track.pixelsPerUnitMultiplier = DorfGenUIArt.CircleBorder / (trackHeight * 0.5f);
            AddLayout(track.rectTransform, trackWidth, trackHeight);

            var knob = NewImage("Knopf", track.transform, circle, DorfGenPalette.Cream);
            knob.raycastTarget = false;
            var knobRect = knob.rectTransform;
            knobRect.anchorMin = knobRect.anchorMax = new Vector2(0f, 0.5f);
            knobRect.pivot = new Vector2(0.5f, 0.5f);
            knobRect.sizeDelta = new Vector2(knobSize, knobSize);

            // Die Farbe der Schiene setzt UISwitch je nach Zustand, der Toggle
            // dunkelt sie bei Hover und Klick nur leicht ab.
            var toggle = track.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = track;
            toggle.transition = Selectable.Transition.ColorTint;

            var colors = toggle.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.93f, 0.93f, 0.93f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            // Gesperrt graut eine CanvasGroup die ganze Zeile aus, nicht nur die Schiene.
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.12f;
            toggle.colors = colors;
            toggle.isOn = false;

            var visual = track.gameObject.AddComponent<UISwitch>();
            Wire(visual, ("track", track), ("knob", knobRect));

            var serialized = new SerializedObject(visual);
            serialized.FindProperty("offColor").colorValue = DorfGenPalette.Line;
            serialized.FindProperty("onColor").colorValue = DorfGenPalette.Moss;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return toggle;
        }

        /// <summary>Dünne Linie zwischen den Bereichen des Panels.</summary>
        static void AddDivider(RectTransform parent, string name)
        {
            var line = NewImage(name, parent, null, DorfGenPalette.WithAlpha(DorfGenPalette.Line, 0.7f));
            line.raycastTarget = false;
            AddLayout(line.rectTransform, -1f, 2f);
        }

        /// <summary>
        /// Auswahlgruppe als Raster mit <paramref name="columns"/> Spalten. Die Zellen
        /// teilen sich die Innenbreite des Panels.
        /// </summary>
        static RectTransform CreateToggleGrid(RectTransform parent, string name, int columns, float cellHeight)
        {
            const float gap = 10f;
            float contentWidth = PanelWidth - 2f * PanelPadding;

            var rect = NewRect(name, parent);
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.spacing = new Vector2(gap, gap);
            grid.cellSize = new Vector2((contentWidth - gap * (columns - 1)) / columns, cellHeight);

            // Genau eine Option ist immer gewählt.
            rect.gameObject.AddComponent<ToggleGroup>().allowSwitchOff = false;
            return rect;
        }

        static void AddHeading(RectTransform parent, string name, string text)
        {
            var heading = NewText(name, parent, text, 24f, DorfGenPalette.Forest,
                TextAlignmentOptions.Left, FontStyles.Bold);
            AddLayout(heading.rectTransform, -1f, 32f);
        }

        static RectTransform CreateToggleGroup(RectTransform parent, string name)
        {
            var rect = NewRect(name, parent);

            var stack = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = 10f;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            // Genau eine Option ist immer gewählt.
            rect.gameObject.AddComponent<ToggleGroup>().allowSwitchOff = false;
            return rect;
        }

        /// <summary>
        /// Auswahlschalter im Stil der sekundären Buttons. Die gewählte Option
        /// bekommt eine moosgrüne Fläche, die der Toggle selbst ein- und ausblendet.
        /// </summary>
        static Toggle CreateToggle(RectTransform group, string name, string label, bool isOn)
        {
            var background = NewImage(name, group, roundedFill, Color.white, Image.Type.Sliced);
            AddLayout(background.rectTransform, -1f, 56f);

            var toggle = background.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.transition = Selectable.Transition.ColorTint;

            var colors = toggle.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.55f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.95f);
            colors.pressedColor = DorfGenPalette.WithAlpha(DorfGenPalette.Line, 0.9f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0.95f);
            colors.fadeDuration = 0.12f;
            toggle.colors = colors;

            var check = NewImage("Auswahl", background.transform, roundedFill,
                DorfGenPalette.WithAlpha(DorfGenPalette.Moss, 0.45f), Image.Type.Sliced);
            check.raycastTarget = false;
            Stretch(check.rectTransform);
            toggle.graphic = check;

            var outline = NewImage("Rahmen", background.transform, roundedOutline,
                DorfGenPalette.WithAlpha(DorfGenPalette.Line, 0.95f), Image.Type.Sliced);
            outline.raycastTarget = false;
            Stretch(outline.rectTransform);

            var text = NewText("Beschriftung", background.transform, label, 26f, DorfGenPalette.Forest);
            Stretch(text.rectTransform);

            background.gameObject.AddComponent<UIButtonMotion>();

            // Erst den Zustand, dann die Gruppe setzen - sonst schaltet die Gruppe
            // beim Zuweisen die zuerst angelegte Option wieder aus.
            toggle.isOn = isOn;
            toggle.group = group.GetComponent<ToggleGroup>();
            return toggle;
        }

        // ----------------------------------------------------------- Pausemenü

        static void CreatePauseMenu(RectTransform root, AppActions actions, params Behaviour[] gameplay)
        {
            // Abdunkelung über dem Spielfeld; fängt alle Klicks ab, solange pausiert ist.
            var overlay = NewImage("Pause", root, null, DorfGenPalette.WithAlpha(DorfGenPalette.Forest, 0.35f));
            Stretch(overlay.rectTransform);

            var window = NewImage("Pausefenster", overlay.transform, roundedFill,
                DorfGenPalette.WithAlpha(DorfGenPalette.Cream, 0.97f), Image.Type.Sliced);
            var rect = window.rectTransform;
            Center(rect, Vector2.zero);

            var column = window.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(56, 56, 44, 52);
            column.spacing = 12f;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            var fitter = window.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var title = NewText("Titel", rect, "Pause", 56f, DorfGenPalette.Forest,
                TextAlignmentOptions.Center, FontStyles.Bold);
            AddLayout(title.rectTransform, -1f, 72f);

            AddSpacer(rect, "Abstand", 12f);

            var buttons = CreateButtonStack(rect);
            var resumeButton = CreatePrimaryButton(buttons, "Button_Weiter", "Weiter");
            var mainMenuButton = CreateSecondaryButton(buttons, "Button_Hauptmenue", "Zum Hauptmenü");

            // Liegt auf dem immer aktiven HUD, damit Esc auch bei ausgeblendetem Overlay ankommt.
            var pauseMenu = root.gameObject.AddComponent<PauseMenu>();
            Wire(pauseMenu, ("overlay", overlay.gameObject), ("firstSelected", resumeButton));
            WireArray(pauseMenu, "gameplay", gameplay);

            UnityEventTools.AddPersistentListener(resumeButton.onClick, pauseMenu.Resume);
            UnityEventTools.AddPersistentListener(mainMenuButton.onClick, actions.OpenMainMenu);

            // Ausgeblendet speichern, sonst verdeckt es im Editor die ganze Szene.
            overlay.gameObject.SetActive(false);
        }

        /// <summary>
        /// Vorlage für den Ladekreis, ausgeblendet in der Szene. Der Controller
        /// kopiert sie auf jede Wabe, deren Karte gerade entsteht.
        /// </summary>
        static LoadingSpinner CreateSpinnerTemplate(Transform parent)
        {
            var root = new GameObject("Ladekreis_Vorlage");
            root.transform.SetParent(parent, false);

            // Über Karten (0) und Hover (1), damit er auf der Wabe sichtbar bleibt.
            var ring = CreateSpriteChild("Ring", root.transform, spinnerRing, DorfGenPalette.SpinnerTrack, 2);
            var arc = CreateSpriteChild("Bogen", root.transform, spinnerArc, DorfGenPalette.Terracotta, 3);

            var spinner = root.AddComponent<LoadingSpinner>();
            Wire(spinner, ("arc", arc.transform));
            WireArray(spinner, "renderers", ring, arc);

            root.SetActive(false);
            return spinner;
        }

        static SpriteRenderer CreateSpriteChild(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);

            var spriteRenderer = go.GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = order;
            return spriteRenderer;
        }

        static Tilemap CreateTilemap(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(parent, false);

            // Waben sind mittig verankert. Der Standard (0.5, 0.5) gilt für
            // Rechteckzellen und würde jede Kachel um eine halbe Zelle verschieben.
            var tilemap = go.GetComponent<Tilemap>();
            tilemap.tileAnchor = Vector3.zero;
            return tilemap;
        }

        /// <summary>
        /// Legt das Tile-Asset an oder aktualisiert ein vorhandenes. So bleibt die
        /// GUID stabil und Verweise darauf gehen beim Neuaufbau nicht verloren.
        /// </summary>
        static Tile CreateTileAsset(string name, Sprite sprite, Color color)
        {
            string path = $"{DorfGenUIArt.TileFolder}/{name}.asset";

            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            tile.sprite = sprite;
            tile.color = color;
            EditorUtility.SetDirty(tile);
            AssetDatabase.SaveAssetIfDirty(tile);

            return tile;
        }

        // ------------------------------------------------------------- Bausteine

        static AppActions CreateSystems(bool quitOnEscape = true)
        {
            var go = new GameObject("Systems", typeof(AppActions));
            if (quitOnEscape)
                go.AddComponent<QuitOnEscape>();
            return go.GetComponent<AppActions>();
        }

        static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener))
            {
                tag = "MainCamera"
            };
            go.transform.position = new Vector3(0f, 0f, -10f);

            var camera = go.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DorfGenPalette.BackdropStops[1];
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            // URP hängt seine Kameradaten sonst erst zur Laufzeit an - explizit
            // gesetzt bleibt die Szene auch im Inspector vollständig.
            go.AddComponent<UniversalAdditionalCameraData>();

            return camera;
        }

        static void CreateGlobalLight()
        {
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
        }

        static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();

            // Greift auf die projektweiten Actions zu (Assets/Settings/InputSystem_Actions).
            module.AssignDefaultActions();
        }

        static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        static Button CreatePrimaryButton(RectTransform parent, string name, string label)
        {
            var button = CreateButtonShell(parent, name);

            var colors = button.colors;
            colors.normalColor = DorfGenPalette.Moss;
            colors.highlightedColor = DorfGenPalette.MossLight;
            colors.pressedColor = DorfGenPalette.MossDark;
            colors.selectedColor = DorfGenPalette.MossLight;
            colors.disabledColor = DorfGenPalette.Line;
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            var text = NewText("Beschriftung", button.transform, label, 34f,
                DorfGenPalette.Cream, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(text.rectTransform);

            return button;
        }

        static Button CreateSecondaryButton(RectTransform parent, string name, string label,
            float width = 380f, float height = 84f, float fontSize = 32f)
        {
            var button = CreateButtonShell(parent, name, width, height);

            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.5f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = DorfGenPalette.WithAlpha(DorfGenPalette.Line, 0.9f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.25f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            var outline = NewImage("Rahmen", button.transform, roundedOutline,
                DorfGenPalette.WithAlpha(DorfGenPalette.Line, 0.95f), Image.Type.Sliced);
            outline.raycastTarget = false;
            Stretch(outline.rectTransform);

            var text = NewText("Beschriftung", button.transform, label, fontSize,
                DorfGenPalette.Forest, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);

            return button;
        }

        /// <summary>
        /// Der Button färbt sein Image über die Color-Tint-Zustände. Deshalb bleibt
        /// die Bildfarbe weiß - so stehen die echten Farben im Inspector und nicht
        /// als Produkt aus zwei Werten. Eine Breite unter 0 überlässt sie dem Layout.
        /// </summary>
        static Button CreateButtonShell(RectTransform parent, string name, float width = 380f, float height = 84f)
        {
            var image = NewImage(name, parent, roundedFill, Color.white, Image.Type.Sliced);
            AddLayout(image.rectTransform, width, height);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            image.gameObject.AddComponent<UIButtonMotion>();

            return button;
        }

        static Button CreateIconButton(RectTransform parent, string name, string glyph)
        {
            var image = NewImage(name, parent, roundedFill, Color.white, Image.Type.Sliced);

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.75f);
            colors.highlightedColor = DorfGenPalette.WithAlpha(DorfGenPalette.Terracotta, 0.95f);
            colors.pressedColor = DorfGenPalette.Terracotta;
            colors.selectedColor = new Color(1f, 1f, 1f, 0.9f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;

            image.gameObject.AddComponent<UIButtonMotion>();

            var text = NewText("Beschriftung", button.transform, glyph, 40f,
                DorfGenPalette.Forest, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(text.rectTransform);

            return button;
        }

        // --------------------------------------------------------------- Helfer

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color,
            Image.Type type = Image.Type.Simple)
        {
            var rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();

            image.sprite = sprite;
            image.color = color;
            image.type = type;
            if (type == Image.Type.Sliced)
                image.pixelsPerUnitMultiplier = 1f;

            return image;
        }

        static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Normal)
        {
            var rect = NewRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();

            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;

            return label;
        }

        static void AddSpacer(RectTransform parent, string name, float height)
        {
            AddLayout(NewRect(name, parent), -1f, height);
        }

        static LayoutElement AddLayout(RectTransform rect, float preferredWidth, float preferredHeight)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            if (preferredWidth > 0f) element.preferredWidth = preferredWidth;
            if (preferredHeight > 0f) element.preferredHeight = preferredHeight;
            return element;
        }

        /// <summary>
        /// Feste Größe im Layout: Mindest- gleich Wunschgröße, damit eine Layout-Gruppe
        /// das Element bei Platzmangel nicht zusammendrückt.
        /// </summary>
        static void FixedSize(RectTransform rect, float width, float height)
        {
            var element = AddLayout(rect, width, height);
            element.minWidth = width;
            element.minHeight = height;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void Center(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
        }

        static void AnchorTo(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        /// <summary>
        /// Setzt private [SerializeField]-Referenzen, ohne sie öffentlich machen
        /// zu müssen - im Inspector sind sie danach ganz normal sichtbar.
        /// </summary>
        static void Wire(Object target, params (string Field, Object Value)[] references)
        {
            var serialized = new SerializedObject(target);

            foreach (var (field, value) in references)
            {
                var property = serialized.FindProperty(field);
                if (property == null)
                {
                    Debug.LogError($"[DorfGen] Feld '{field}' an {target.GetType().Name} nicht gefunden.");
                    continue;
                }

                property.objectReferenceValue = value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Wie <see cref="Wire"/>, aber für ein Array-Feld.</summary>
        static void WireArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null || !property.isArray)
            {
                Debug.LogError($"[DorfGen] Array-Feld '{field}' an {target.GetType().Name} nicht gefunden.");
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void LoadSprites()
        {
            roundedFill = DorfGenUIArt.Load(DorfGenUIArt.RoundedFill);
            roundedOutline = DorfGenUIArt.Load(DorfGenUIArt.RoundedOutline);
            backdrop = DorfGenUIArt.Load(DorfGenUIArt.Backdrop);
            hexFill = DorfGenUIArt.Load(DorfGenUIArt.HexFill);
            hexOutline = DorfGenUIArt.Load(DorfGenUIArt.HexOutline);
            tileFill = DorfGenUIArt.Load(DorfGenUIArt.TileFill, DorfGenUIArt.TileFolder);
            tileOutline = DorfGenUIArt.Load(DorfGenUIArt.TileOutline, DorfGenUIArt.TileFolder);
            circle = DorfGenUIArt.Load(DorfGenUIArt.Circle);
            spinnerRing = DorfGenUIArt.Load(DorfGenUIArt.SpinnerRing, DorfGenUIArt.TileFolder);
            spinnerArc = DorfGenUIArt.Load(DorfGenUIArt.SpinnerArc, DorfGenUIArt.TileFolder);
        }

        /// <summary>
        /// Lädt das Einstellungs-Asset der Kartenquelle oder legt es mit
        /// Standardwerten an. Ein vorhandenes bleibt unangetastet - dort steht
        /// etwa, ob vorgeneriert oder live gespielt wird.
        /// </summary>
        static CardSourceSettings LoadOrCreateCardSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CardSourceSettings>(CardSettingsPath);
            if (settings != null)
                return settings;

            settings = ScriptableObject.CreateInstance<CardSourceSettings>();
            AssetDatabase.CreateAsset(settings, CardSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// <summary>
        /// Der Live-Modus spricht card-server per HTTP auf 127.0.0.1 an. Laut
        /// Unity-Doku sperrt "Not allowed" HTTP ohne Ausnahme, deshalb erlauben.
        /// Andere Rechner lässt HttpCardSource trotzdem nur über HTTPS zu.
        /// </summary>
        static void AllowLocalHttp()
        {
            if (PlayerSettings.insecureHttpOption == InsecureHttpOption.AlwaysAllowed)
                return;

            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            AssetDatabase.SaveAssets();
            Debug.Log("[DorfGen] Player Settings: 'Allow downloads over HTTP' steht jetzt auf 'Always allowed', " +
                      "damit der Live-Modus card-server auf 127.0.0.1 erreicht.");
        }

        static void RegisterBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(PlayfieldPath, true),
            };
        }

        /// <summary>
        /// Sorgt dafür, dass eine TMP-Schrift bereitsteht, und importiert die
        /// Essential Resources notfalls selbst. Liefert false, wenn der Import
        /// erst noch verarbeitet werden muss.
        /// </summary>
        static bool EnsureFont()
        {
            font = ResolveFont();
            if (font != null)
                return true;

            Debug.Log("[DorfGen] TextMeshPro Essential Resources fehlen und werden importiert.");
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();

            font = ResolveFont();
            return font != null;
        }

        static TMP_FontAsset ResolveFont()
        {
            // TMP_Settings.defaultFontAsset greift auf instance zu und wirft,
            // solange die Essential Resources fehlen - deshalb vorher prüfen.
            if (Resources.Load<TMP_Settings>("TMP Settings") != null && TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;

            foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                var candidate = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (candidate != null)
                    return candidate;
            }

            return null;
        }
    }
}
