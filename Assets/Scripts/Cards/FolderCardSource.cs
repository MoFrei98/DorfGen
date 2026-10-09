using System;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace DorfGen.Cards
{
    /// <summary>
    /// Vorgenerierte Karten: waehlt zufaellig ein Bild aus
    /// <c>&lt;Ordner&gt;/&lt;kartenart&gt;/</c>, z. B. <c>Cards/natur/</c>.
    /// Python kann seine Ergebnisse direkt dort ablegen - neue Dateien werden
    /// beim naechsten Anlegen ohne Neustart gefunden.
    /// </summary>
    public sealed class FolderCardSource : ICardSource
    {
        static readonly string[] Extensions = { ".png", ".jpg", ".jpeg" };

        readonly string root;
        readonly System.Random random = new();

        public FolderCardSource(string root)
        {
            this.root = root;
        }

        public async Awaitable<byte[]> LoadAsync(CardType type, CancellationToken cancellationToken)
        {
            string folder = Path.Combine(root, type.Id());

            // Dateisystem nicht im Hauptthread anfassen, sonst ruckelt das Spielfeld.
            await Awaitable.BackgroundThreadAsync();
            try
            {
                if (!Directory.Exists(folder))
                    throw new CardSourceException($"Ordner fuer vorgenerierte Karten fehlt: {folder}");

                var files = Directory.GetFiles(folder)
                    .Where(file => Extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    .ToArray();

                if (files.Length == 0)
                    throw new CardSourceException($"Keine vorgenerierten {type}-Karten in {folder}");

                cancellationToken.ThrowIfCancellationRequested();

                int index;
                lock (random)
                    index = random.Next(files.Length);

                return File.ReadAllBytes(files[index]);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new CardSourceException($"Karte konnte nicht gelesen werden: {e.Message}", e);
            }
            finally
            {
                await Awaitable.MainThreadAsync();
            }
        }
    }
}
