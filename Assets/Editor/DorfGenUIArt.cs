using System.IO;
using DorfGen.Playfield;
using UnityEditor;
using UnityEngine;

namespace DorfGen.EditorTools
{
    /// <summary>
    /// Erzeugt die wenigen UI-Grafiken des Prototyps und die Platzhalter-Kacheln
    /// des Spielfelds prozedural als PNG-Assets.
    /// So kommt das Repository ohne zugekaufte Assets aus und die Optik bleibt
    /// reproduzierbar - relevant, weil der Prototyp Anhang der Thesis ist.
    /// </summary>
    public static class DorfGenUIArt
    {
        public const string Folder = "Assets/Art/UI/Generated";

        public const string RoundedFill = "ui_rounded_fill";
        public const string RoundedOutline = "ui_rounded_outline";
        public const string Backdrop = "ui_backdrop_gradient";
        public const string HexFill = "hex_fill";
        public const string HexOutline = "hex_outline";

        public const string TileFolder = "Assets/Art/Tiles/Generated";

        public const string TileFill = "tile_fill";
        public const string TileOutline = "tile_outline";

        /// <summary>
        /// Hoehe einer Kachel in Pixeln (Spitze zu Spitze) - zugleich Pixel pro
        /// Unit, damit eine Kachel genau eine Wabe (1 Unit hoch) fuellt.
        /// </summary>
        public const int TilePixels = 128;

        /// <summary>Kantenglaettung: Unterabtastungen je Achse und Pixel.</summary>
        const int Samples = 4;

        public static void EnsureGenerated()
        {
            EnsureFolder(Folder);

            const int box = 64;
            const float radius = 20f;
            const float stroke = 4f;

            // Rand fuer das 9-Slicing muss groesser als der Eckradius sein,
            // sonst wird die Rundung beim Strecken verzerrt.
            var border = Vector4.one * (radius + 2f);

            WriteSprite(RoundedFill, RoundedRect(box, box, radius, -1f), border);
            WriteSprite(RoundedOutline, RoundedRect(box, box, radius, stroke), border);
            WriteSprite(Backdrop, VerticalGradient(8, 512, DorfGenPalette.BackdropStops), Vector4.zero);

            // Spitzes Sechseck (Ecke oben) - passt zum Layout "Hexagon Point Top"
            // der Unity-Tilemap und damit zur lueckenlosen Wabenanordnung.
            WriteSprite(HexFill, Hexagon(222, 256, -1f), Vector4.zero);
            WriteSprite(HexOutline, Hexagon(222, 256, 7f), Vector4.zero);

            // Marker-Kacheln als Waben: fuellen ihre Zelle bis auf einen Pixel Luft
            // je Seite. Die echten Karten gehen nahtlos ineinander ueber - bei den
            // einfarbigen Markern bleibt so gerade noch jede Zelle erkennbar.
            EnsureFolder(TileFolder);

            const float tileGap = 1f;
            const float tileStroke = 3f;

            WriteSprite(TileFill, HexTile(TilePixels, -1f, tileGap),
                Vector4.zero, TilePixels, TileFolder);
            WriteSprite(TileOutline, HexTile(TilePixels, tileStroke, tileGap),
                Vector4.zero, TilePixels, TileFolder);

            AssetDatabase.SaveAssets();
        }

        public static Sprite Load(string spriteName, string folder = Folder)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{spriteName}.png");
            if (sprite == null)
                Debug.LogError($"[DorfGen] Sprite '{spriteName}' konnte nicht geladen werden.");
            return sprite;
        }

        // ---------------------------------------------------------------- Formen

        /// <summary>
        /// Abgerundetes Rechteck. <paramref name="stroke"/> kleiner 0 fuellt die
        /// Flaeche, sonst wird nur ein Rand dieser Breite gezeichnet.
        /// </summary>
        static Texture2D RoundedRect(int width, int height, float radius, float stroke)
        {
            var half = new Vector2(width, height) * 0.5f;
            var inner = half - Vector2.one * radius;

            return Rasterize(width, height, p =>
            {
                var d = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - inner;
                var outside = new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f));
                return outside.magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - radius;
            }, stroke);
        }

        /// <summary>Sechseck mit Spitze oben, eingepasst in die Texturbreite.</summary>
        static Texture2D Hexagon(int width, int height, float stroke)
        {
            // Ein Pixel Luft je Seite laesst die Kantenglaettung ausklingen.
            float hexHeight = (width - 2f) / HexGeometry.WidthPerHeight;
            return Rasterize(width, height, p => HexGeometry.SignedDistance(p, hexHeight), stroke);
        }

        /// <summary>
        /// Wabe fuers Spielfeld: <paramref name="height"/> Pixel hoch und so breit,
        /// wie das Sechseck es verlangt. Mit Hoehe = Pixel pro Unit fuellt sie
        /// genau eine Gitterzelle. <paramref name="inset"/> laesst rundum Luft.
        /// </summary>
        static Texture2D HexTile(int height, float stroke, float inset)
        {
            int width = Mathf.CeilToInt(height * HexGeometry.WidthPerHeight);
            float hexHeight = height - 2f * inset;
            return Rasterize(width, height, p => HexGeometry.SignedDistance(p, hexHeight), stroke);
        }

        static Texture2D VerticalGradient(int width, int height, Color[] stops)
        {
            var texture = NewTexture(width, height);
            var pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                // Texturen zaehlen von unten, die Stops von oben.
                float t = 1f - (y + 0.5f) / height;
                var color = SampleStops(stops, t);

                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = color;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        // ------------------------------------------------------------ Rasterung

        /// <summary>
        /// Zeichnet eine Form aus ihrer Distanzfunktion in eine weisse Textur,
        /// die Deckung landet im Alphakanal. Gefaerbt wird spaeter ueber die
        /// Farbe der Image-Komponente.
        /// </summary>
        static Texture2D Rasterize(int width, int height, System.Func<Vector2, float> distance, float stroke)
        {
            var texture = NewTexture(width, height);
            var pixels = new Color[width * height];
            var center = new Vector2(width, height) * 0.5f;

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int covered = 0;

                for (int sy = 0; sy < Samples; sy++)
                for (int sx = 0; sx < Samples; sx++)
                {
                    var point = new Vector2(
                        x + (sx + 0.5f) / Samples,
                        y + (sy + 0.5f) / Samples) - center;

                    float d = distance(point);
                    bool inside = stroke < 0f ? d <= 0f : d <= 0f && d >= -stroke;
                    if (inside) covered++;
                }

                pixels[y * width + x] = new Color(1f, 1f, 1f, covered / (float)(Samples * Samples));
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        static Color SampleStops(Color[] stops, float t)
        {
            if (stops.Length == 1) return stops[0];

            float scaled = Mathf.Clamp01(t) * (stops.Length - 1);
            int index = Mathf.Min(Mathf.FloorToInt(scaled), stops.Length - 2);
            float blend = Mathf.SmoothStep(0f, 1f, scaled - index);

            return Color.Lerp(stops[index], stops[index + 1], blend);
        }

        static Texture2D NewTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false);
        }

        // ------------------------------------------------------------- Speichern

        static void WriteSprite(string spriteName, Texture2D texture, Vector4 border,
            float pixelsPerUnit = 100f, string folder = Folder)
        {
            string assetPath = $"{folder}/{spriteName}.png";
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string absolutePath = Path.Combine(projectRoot, assetPath);

            File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[DorfGen] Kein TextureImporter fuer '{assetPath}'.");
                return;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            settings.spritePixelsPerUnit = pixelsPerUnit;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.readable = false;
            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = TextureWrapMode.Clamp;

            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }

        internal static void EnsureFolder(string folder)
        {
            var parts = folder.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
