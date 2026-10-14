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
    /// generierten Karten hingehoeren: StreamingAssets/Cards/&lt;art&gt;/.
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
        static readonly Color Crown = new Color32(0x55, 0x7F, 0x3F, 0xFF);
        static readonly Color CrownLight = new Color32(0x6A, 0x96, 0x50, 0xFF);
        static readonly Color Ground = new Color32(0xE3, 0xD3, 0xAE, 0xFF);
        static readonly Color Wall = new Color32(0xF5, 0xED, 0xDC, 0xFF);
        static readonly Color Door = new Color32(0x7A, 0x52, 0x36, 0xFF);
        static readonly Color Wheat = new Color32(0xD9, 0xB4, 0x4E, 0xFF);
        static readonly Color Furrow = new Color32(0xBF, 0x96, 0x32, 0xFF);

        /// <summary>Baumkronen je Natur-Variante: Mittelpunkt und Radius in Bildkoordinaten (0..1).</summary>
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
        /// Legt Platzhalter nur fuer Kartenarten an, deren Ordner noch gar keine
        /// Bilder enthaelt. Echte Karten werden so weder ueberschrieben noch verwaessert.
        /// </summary>
        public static void EnsureExist()
        {
            Write(overwrite: false);
        }

        static void Write(bool overwrite)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            bool wroteAny = false;

            foreach (CardType type in System.Enum.GetValues(typeof(CardType)))
            {
                string folder = Path.Combine(projectRoot, Folder, type.Id());
                Directory.CreateDirectory(folder);

                if (!overwrite && ContainsImages(folder))
                    continue;

                for (int variant = 0; variant < VariantsPerType; variant++)
                {
                    var texture = Paint(type, variant);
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

        static Texture2D Paint(CardType type, int variant)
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
                    sum += Shade(type, variant, uv);
                }

                pixels[y * Size + x] = sum / (Samples * Samples);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        static Color Shade(CardType type, int variant, Vector2 uv)
        {
            var color = type switch
            {
                CardType.Natur => Natur(variant, uv),
                CardType.Haus => Haus(variant, uv),
                _ => Feld(variant, uv),
            };

            // Schmaler, etwas dunklerer Rand entlang der Wabe, die Unity aus dem
            // Bild schneidet, damit benachbarte Platzhalter unterscheidbar bleiben.
            // Echte Karten sollen nahtlos anschliessen.
            float edge = -HexGeometry.SignedDistance(uv - new Vector2(0.5f, 0.5f), 1f);
            float shade = edge < 0.015f ? 0.88f : 1f;

            return new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
        }

        static Color Natur(int variant, Vector2 uv)
        {
            foreach (var (center, radius) in TreeLayouts[variant % TreeLayouts.Length])
            {
                if (Vector2.Distance(uv, center) >= radius)
                    continue;

                // Hellerer Fleck oben links deutet Licht auf der Krone an.
                var highlight = center + new Vector2(-0.3f, 0.3f) * radius;
                return Vector2.Distance(uv, highlight) < radius * 0.45f ? CrownLight : Crown;
            }

            return Grass;
        }

        static Color Haus(int variant, Vector2 uv)
        {
            // Je Variante etwas nach links bzw. rechts versetzt.
            float centerX = 0.5f + (variant - 1) * 0.12f;

            const float wallHalf = 0.22f;
            const float wallBottom = 0.2f;
            const float wallTop = 0.52f;
            const float roofHalf = 0.28f;
            const float roofTop = 0.8f;

            if (uv.y >= wallTop && uv.y <= roofTop)
            {
                float half = roofHalf * (roofTop - uv.y) / (roofTop - wallTop);
                if (Mathf.Abs(uv.x - centerX) <= half)
                    return DorfGenPalette.Terracotta;
            }

            if (Mathf.Abs(uv.x - centerX) <= wallHalf && uv.y >= wallBottom && uv.y < wallTop)
            {
                bool isDoor = Mathf.Abs(uv.x - centerX) < 0.06f && uv.y < wallBottom + 0.17f;
                return isDoor ? Door : Wall;
            }

            return Ground;
        }

        static Color Feld(int variant, Vector2 uv)
        {
            // Ackerfurchen, je Variante in anderer Richtung und Dichte.
            float angle = variant * 30f * Mathf.Deg2Rad;
            float along = uv.x * Mathf.Sin(angle) + uv.y * Mathf.Cos(angle);
            float rows = 7f + variant * 2f;

            return Mathf.Repeat(along * rows, 1f) < 0.3f ? Furrow : Wheat;
        }
    }
}
