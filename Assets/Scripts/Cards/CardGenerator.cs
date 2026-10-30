using System.Collections.Generic;
using System.IO;
using System.Threading;
using DorfGen.Playfield;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DorfGen.Cards
{
    /// <summary>
    /// Macht aus den Bildern der Kartenquellen Tiles fuers Spielfeld. Aus jedem
    /// Bild wird unabhaengig von seiner Aufloesung die groesste Wabe geschnitten,
    /// die hineinpasst - Python muss nur das Bild liefern, Unity-Importeinstellungen
    /// spielen keine Rolle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CardGenerator : MonoBehaviour
    {
        /// <summary>Dreiecksfaecher ueber die sechs Ecken aus <see cref="HexGeometry.Corners"/>.</summary>
        static readonly ushort[] HexTriangles = { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };

        [Header("Vorgeneriert")]
        [Tooltip("Ordner mit je einem Unterordner pro Kartenart (wiese, wald, feld). " +
                 "Relativ zu StreamingAssets oder als absoluter Pfad.")]
        [SerializeField] string pregeneratedFolder = "Cards";

        [Header("Live")]
        [Tooltip("Adresse des Python-Servers. Unity haengt ?type=<kartenart> an.")]
        [SerializeField] string liveEndpoint = "http://127.0.0.1:8000/generate";

        [SerializeField, Min(1)] int liveTimeoutSeconds = 120;

        ICardSource pregenerated;
        ICardSource live;

        // Zur Laufzeit erzeugte Objekte gehoeren sonst niemandem und werden
        // beim Verlassen der Szene hier wieder freigegeben.
        readonly List<Object> created = new();

        public string PregeneratedPath => Path.IsPathRooted(pregeneratedFolder)
            ? pregeneratedFolder
            : Path.Combine(Application.streamingAssetsPath, pregeneratedFolder);

        void Awake()
        {
            pregenerated = new FolderCardSource(PregeneratedPath);
            live = new HttpCardSource(liveEndpoint, liveTimeoutSeconds);
        }

        /// <exception cref="CardSourceException">Wenn die Quelle kein gueltiges Bild liefert.</exception>
        public async Awaitable<TileBase> CreateTileAsync(CardType type, CardSourceMode mode,
            CancellationToken cancellationToken)
        {
            var source = mode == CardSourceMode.Live ? live : pregenerated;
            byte[] image = await source.LoadAsync(type, cancellationToken);

            // Wurde die Szene waehrend des Ladens verlassen, keine Objekte mehr anlegen.
            cancellationToken.ThrowIfCancellationRequested();

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = $"Karte_{type}";
            tile.sprite = CreateSprite(image, tile.name);
            created.Add(tile);

            return tile;
        }

        Sprite CreateSprite(byte[] image, string spriteName)
        {
            // Mipmaps, weil generierte Bilder oft deutlich groesser sind als ihre
            // Zelle am Bildschirm - ohne flimmern sie beim Verkleinern.
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
            {
                name = spriteName,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            if (!texture.LoadImage(image, true))
            {
                Destroy(texture);
                throw new CardSourceException("Die Quelle hat kein gueltiges PNG oder JPG geliefert.");
            }

            created.Add(texture);

            // Die groesste Wabe, die ins Bild passt. Bei quadratischen Bildern
            // fallen die vier Ecken und links und rechts je ein schmaler Streifen weg.
            float hexHeight = Mathf.Min(texture.height, texture.width / HexGeometry.WidthPerHeight);

            // Pixel pro Unit = Hoehe der Wabe: So fuellt jede Karte genau eine
            // Zelle (1 Unit hoch), egal ob das Bild 32 oder 1024 Pixel gross ist.
            var rect = new Rect(0f, 0f, texture.width, texture.height);
            var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), hexHeight,
                0, SpriteMeshType.FullRect);
            sprite.name = spriteName;
            created.Add(sprite);

            // Als Geometrie zuschneiden statt per Alphamaske: Benachbarte Karten
            // teilen sich dann exakt dieselbe Kante. Bei einer Maske ueberlappen sich
            // die halbtransparenten Randpixel, und der Hintergrund scheint als
            // helle Fuge durch.
            sprite.OverrideGeometry(HexCorners(rect.size, hexHeight), HexTriangles);

            return sprite;
        }

        /// <summary>Ecken der Wabe in Pixeln, bezogen auf die linke untere Bildecke.</summary>
        static Vector2[] HexCorners(Vector2 size, float hexHeight)
        {
            var corners = HexGeometry.Corners(size * 0.5f, hexHeight);

            // Unity lehnt Ecken ausserhalb des Bilds ab - auch um Rundungsfehler.
            for (int i = 0; i < corners.Length; i++)
                corners[i] = Vector2.Min(Vector2.Max(corners[i], Vector2.zero), size);

            return corners;
        }

        void OnDestroy()
        {
            foreach (var obj in created)
            {
                if (obj != null)
                    Destroy(obj);
            }

            created.Clear();
        }
    }
}
