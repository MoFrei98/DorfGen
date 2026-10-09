using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DorfGen.Cards
{
    /// <summary>
    /// Macht aus den Bildern der Kartenquellen Tiles fuers Spielfeld. Jedes Bild
    /// wird unabhaengig von seiner Aufloesung genau in eine Zelle eingepasst -
    /// Python muss nur das Bild liefern, Unity-Importeinstellungen spielen keine Rolle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CardGenerator : MonoBehaviour
    {
        [Header("Vorgeneriert")]
        [Tooltip("Ordner mit je einem Unterordner pro Kartenart (natur, haus, feld). " +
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

            // Pixel pro Unit = laengste Seite: So fuellt jedes Bild genau eine
            // Zelle (1 x 1 Unit), egal ob es 128 oder 1024 Pixel gross ist.
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), Mathf.Max(texture.width, texture.height));
            sprite.name = spriteName;
            created.Add(sprite);

            return sprite;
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
