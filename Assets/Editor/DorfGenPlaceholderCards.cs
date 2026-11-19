using System.IO;
using System.Linq;
using DorfGen.Cards;
using DorfGen.Playfield;
using UnityEditor;
using UnityEngine;

namespace DorfGen.EditorTools
{
    /// <summary>
    /// Legt einfache Platzhalter-Karten fuer den Modus "Vorgeneriert" an, damit das
    /// Spielfeld auch ohne Python-Ausgabe etwas zeigt. Sie liegen dort, wo auch die
    /// generierten Karten hingehoeren: StreamingAssets/Cards/&lt;modell&gt;/&lt;art&gt;/.
    /// Ein Abzeichen oben in der Wabe zeigt das Modell - blau fuer LoRA, terrakotta
    /// fuer GAN -, damit der Modellwechsel auch mit Platzhaltern sichtbar ist.
    /// </summary>
    public static class DorfGenPlaceholderCards
    {
        public const string Folder = "Assets/StreamingAssets/Cards";

        const int Size = 256;
        const int VariantsPerType = 3;
        const int Samples = 2;
        const string FilePrefix = "platzhalter_";

        static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

        static readonly Color Grass = new Color32(0x86, 0xAD, 0x68, 0xFF);
        static readonly Color GrassDark = new Color32(0x71, 0x9A, 0x57, 0xFF);
        static readonly Color BlossomWhite = new Color32(0xF3, 0xEE, 0xDC, 0xFF);
        static readonly Color BlossomYellow = new Color32(0xE8, 0xC6, 0x5A, 0xFF);
        static readonly Color ForestFloor = new Color32(0x6B, 0x8F, 0x4E, 0xFF);
        static readonly Color Crown = new Color32(0x55, 0x7F, 0x3F, 0xFF);
        static readonly Color CrownLight = new Color32(0x6A, 0x96, 0x50, 0xFF);
        static readonly Color Wheat = new Color32(0xD9, 0xB4, 0x4E, 0xFF);
        static readonly Color Furrow = new Color32(0xBF, 0x96, 0x32, 0xFF);
        static readonly Color Ground = new Color32(0xE3, 0xD3, 0xAE, 0xFF);
        static readonly Color Wall = new Color32(0xF5, 0xED, 0xDC, 0xFF);
        static readonly Color Door = new Color32(0x7A, 0x52, 0x36, 0xFF);
        static readonly Color LoraMark = new Color32(0x5B, 0x7F, 0xA3, 0xFF);

        /// <summary>Lage und Groesse des Modell-Abzeichens in Bildkoordinaten (0..1).</summary>
        static readonly Vector2 BadgeCenter = new Vector2(0.5f, 0.8f);
        const float BadgeHeight = 0.14f;
        const float BadgeRim = 0.015f;

        /// <summary>Baumkronen je Wald-Variante: Mittelpunkt und Radius in Bildkoordinaten (0..1).</summary>
        static readonly (Vector2 Center, float Radius)[][] TreeLayouts =
        {
            new[] { (new Vector2(0.30f, 0.65f), 0.17f), (new Vector2(0.68f, 0.58f), 0.20f), (new Vector2(0.45f, 0.27f), 0.15f) },
            new[] { (new Vector2(0.25f, 0.30f), 0.16f), (new Vector2(0.55f, 0.70f), 0.21f), (new Vector2(0.75f, 0.30f), 0.14f) },
            new[] { (new Vector2(0.50f, 0.50f), 0.24f), (new Vector2(0.20f, 0.78f), 0.12f), (new Vector2(0.80f, 0.22f), 0.13f) },
        };

        [MenuItem("DorfGen/Platzhalter-Karten neu erzeugen", false, 22)]
        public static void Regenerate()
        {
            Write(overwrite: true);
            Debug.Log($"[DorfGen] Platzhalter-Karten neu erzeugt unter {Folder}.");
        }

        /// <summary>
        /// Legt Platzhalter nur in Ordnern an, die noch gar keine Bilder enthalten.
        /// Echte Karten werden so weder ueberschrieben noch verwaessert.
        /// </summary>
        public static void EnsureExist()
        {
            Write(overwrite: false);
        }

        static void Write(bool overwrite)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            bool wroteAny = false;

            foreach (CardModel model in System.Enum.GetValues(typeof(CardModel)))
            foreach (CardType type in System.Enum.GetValues(typeof(CardType)))
            {
                string folder = Path.Combine(projectRoot, Folder, model.Id(), type.Id());
                Directory.CreateDirectory(folder);

                if (!overwrite && ContainsImages(folder))
                    continue;

                for (int variant = 0; variant < VariantsPerType; variant++)
                {
                    var texture = Paint(model, type, variant);
                    string file = Path.Combine(folder, $"{FilePrefix}{variant + 1:00}.png");
                    File.WriteAllBytes(file, texture.EncodeToPNG());
                    Object.DestroyImmediate(texture);
                    wroteAny = true;
                }
            }

            if (wroteAny)
                AssetDatabase.Refresh();
        }

        static bool ContainsImages(string folder) =>
            Directory.EnumerateFiles(folder)
                .Any(file => ImageExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()));

        // ---------------------------------------------------------------- Malen

        static Texture2D Paint(CardModel model, CardType type, int variant)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color[Size * Size];

            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var sum = Color.clear;

                for (int sy = 0; sy < Samples; sy++)
                for (int sx = 0; sx < Samples; sx++)
                {
                    var uv = new Vector2(
                        (x + (sx + 0.5f) / Samples) / Size,
                        (y + (sy + 0.5f) / Samples) / Size);
                    sum += Shade(model, type, variant, uv);
                }

                pixels[y * Size + x] = sum / (Samples * Samples);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        static Color Shade(CardModel model, CardType type, int variant, Vector2 uv)
        {
            // Modell-Abzeichen: kleine Wabe mit hellem Rand.
            float badge = HexGeometry.SignedDistance(uv - BadgeCenter, BadgeHeight);
            if (badge <= 0f)
            {
                if (badge > -BadgeRim)
                    return DorfGenPalette.Cream;
                return model == CardModel.Lora ? LoraMark : DorfGenPalette.Terracotta;
            }

            var color = type switch
            {
                CardType.Wiese => Wiese(variant, uv),
                CardType.Wald => Wald(variant, uv),
                CardType.Feld => Feld(variant, uv),
                _ => Haus(variant, uv),
            };

            // Schmaler, etwas dunklerer Rand entlang der Wabe, die Unity aus dem
            // Bild schneidet, damit benachbarte Platzhalter unterscheidbar bleiben.
            // Echte Karten sollen nahtlos anschliessen.
            float edge = -HexGeometry.SignedDistance(uv - new Vector2(0.5f, 0.5f), 1f);
            float shade = edge < 0.015f ? 0.88f : 1f;

            return new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
        }

        static Color Wiese(int variant, Vector2 uv)
        {
            // Variante 1 ist schlichtes Gras, 2 und 3 bluehen zunehmend.
            if (variant > 0 && Speckle(uv, 7, 100 + variant, 0.12f * variant, 0.16f, out bool yellow))
                return yellow ? BlossomYellow : BlossomWhite;

            return Speckle(uv, 9, variant, 0.55f, 0.22f, out _) ? GrassDark : Grass;
        }

        static Color Wald(int variant, Vector2 uv)
        {
            foreach (var (center, radius) in TreeLayouts[variant % TreeLayouts.Length])
            {
                if (Vector2.Distance(uv, center) >= radius)
                    continue;

                // Hellerer Fleck oben links deutet Licht auf der Krone an.
                var highlight = center + new Vector2(-0.3f, 0.3f) * radius;
                return Vector2.Distance(uv, highlight) < radius * 0.45f ? CrownLight : Crown;
            }

            return ForestFloor;
        }

        static Color Feld(int variant, Vector2 uv)
        {
            // Ackerfurchen, je Variante in anderer Richtung und Dichte.
            float angle = variant * 30f * Mathf.Deg2Rad;
            float along = uv.x * Mathf.Sin(angle) + uv.y * Mathf.Cos(angle);
            float rows = 7f + variant * 2f;

            return Mathf.Repeat(along * rows, 1f) < 0.3f ? Furrow : Wheat;
        }

        static Color Haus(int variant, Vector2 uv)
        {
            // Ein einzelnes Gebaeude (Forschungsdesign, 09.11.2026), je Variante etwas
            // nach links bzw. rechts versetzt. Das Dach endet unter dem Modell-Abzeichen.
            float centerX = 0.5f + (variant - 1) * 0.12f;

            const float wallHalf = 0.22f;
            const float wallBottom = 0.14f;
            const float wallTop = 0.42f;
            const float roofHalf = 0.28f;
            const float roofTop = 0.66f;

            if (uv.y >= wallTop && uv.y <= roofTop)
            {
                float half = roofHalf * (roofTop - uv.y) / (roofTop - wallTop);
                if (Mathf.Abs(uv.x - centerX) <= half)
                    return DorfGenPalette.Terracotta;
            }

            if (Mathf.Abs(uv.x - centerX) <= wallHalf && uv.y >= wallBottom && uv.y < wallTop)
            {
                bool isDoor = Mathf.Abs(uv.x - centerX) < 0.06f && uv.y < wallBottom + 0.15f;
                return isDoor ? Door : Wall;
            }

            return Ground;
        }

        /// <summary>
        /// Verstreute runde Flecken: Das Bild wird in <paramref name="cells"/> mal
        /// <paramref name="cells"/> Felder geteilt, jedes traegt mit Wahrscheinlichkeit
        /// <paramref name="chance"/> einen zufaellig versetzten Fleck. Reproduzierbar ueber den Seed.
        /// </summary>
        static bool Speckle(Vector2 uv, int cells, int seed, float chance, float radius, out bool alternate)
        {
            int cx = Mathf.FloorToInt(uv.x * cells);
            int cy = Mathf.FloorToInt(uv.y * cells);
            alternate = Hash(cx, cy, seed + 2) > 0.5f;

            if (Hash(cx, cy, seed) > chance)
                return false;

            var local = new Vector2(uv.x * cells - cx, uv.y * cells - cy);
            var center = new Vector2(0.25f + 0.5f * Hash(cx, cy, seed + 1), 0.25f + 0.5f * Hash(cy, cx, seed + 1));
            return Vector2.Distance(local, center) < radius;
        }

        /// <summary>Ganzzahl-Hash auf 0..1, damit die Platzhalter bei jedem Neuaufbau gleich aussehen.</summary>
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h ^ (h >> 16)) / (float)uint.MaxValue;
            }
        }
    }
}
