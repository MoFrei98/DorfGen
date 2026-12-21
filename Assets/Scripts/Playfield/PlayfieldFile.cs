using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DorfGen.Cards;
using DorfGen.Core;
using UnityEngine;

namespace DorfGen.Playfield
{
    /// <summary>
    /// Ein gespeichertes Spielfeld als JSON: je Karte Zelle, Kartenart, Modell, Quelle
    /// und das Bild, aus dem sie entstand, dazu die Ansicht. Die Bilder stehen mit in
    /// der Datei, denn live erzeugte Karten gibt es sonst nirgends - ein geladenes
    /// Spielfeld sieht so genau aus wie beim Speichern. Das Format beschreibt
    /// Tools/README.md, damit sich gespeicherte Spielfelder auch in Python auswerten lassen.
    /// </summary>
    public static class PlayfieldFile
    {
        public const string Extension = "json";

        const string Description = "DorfGen-Spielfeld";
        const string FormatId = "dorfgen-spielfeld";
        const int FormatVersion = 1;

        /// <summary>Eine Karte auf ihrer Zelle.</summary>
        public readonly struct Entry
        {
            public readonly Vector3Int Cell;
            public readonly CardInfo Card;

            public Entry(Vector3Int cell, CardInfo card)
            {
                Cell = cell;
                Card = card;
            }
        }

        /// <summary>Was eine Datei enthielt.</summary>
        public sealed class Content
        {
            public readonly List<Entry> Cards = new();

            /// <summary>Karten, die sich nicht lesen liessen oder eine schon belegte Zelle nennen.</summary>
            public int Skipped;

            /// <summary>Nein bei Dateien ohne Ansicht, dann bleibt die aktuelle stehen.</summary>
            public bool HasView;
            public Vector2 ViewCenter;
            public float ViewSize;
        }

        // Aufbau der Datei. JsonUtility schreibt die Felder in dieser Reihenfolge,
        // das Bild steht deshalb als Letztes jeder Karte.
        [Serializable]
        sealed class FileData
        {
            public string format;
            public int version;
            public string saved;
            public ViewData view = new();
            public List<CardData> cards = new();
        }

        [Serializable]
        sealed class ViewData
        {
            public float x;
            public float y;
            public float size;
        }

        [Serializable]
        sealed class CardData
        {
            public int x;
            public int y;
            public string type;
            public string model;
            public string source;
            public string image;
        }

        /// <param name="viewSize">Halbe Bildhoehe in Units, 0 fuer keine Ansicht.</param>
        /// <exception cref="PlayfieldFileException">Wenn sich die Datei nicht schreiben laesst.</exception>
        public static void Write(string path, IEnumerable<Entry> cards, Vector2 viewCenter, float viewSize)
        {
            var data = new FileData
            {
                format = FormatId,
                version = FormatVersion,
                saved = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
                view = new ViewData { x = viewCenter.x, y = viewCenter.y, size = viewSize },
            };

            foreach (var entry in cards)
            {
                data.cards.Add(new CardData
                {
                    x = entry.Cell.x,
                    y = entry.Cell.y,
                    type = Id(entry.Card.Type),
                    model = Id(entry.Card.Model),
                    source = Id(entry.Card.Source),
                    image = Convert.ToBase64String(entry.Card.Image),
                });
            }

            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new PlayfieldFileException($"Speichern fehlgeschlagen: {Describe(e)}", e);
            }
        }

        /// <summary>
        /// Dateifehler fuer die Statuszeile. Die Meldungen von .NET sind englisch, sie
        /// stehen weiter im Log (<see cref="Exception.InnerException"/>).
        /// </summary>
        static string Describe(Exception e) => e switch
        {
            FileNotFoundException or DirectoryNotFoundException => "Die Datei oder ihr Ordner fehlt.",
            UnauthorizedAccessException => "Kein Zugriff auf die Datei.",
            PathTooLongException => "Der Pfad ist zu lang.",
            _ => "Die Datei ist gesperrt oder nicht erreichbar.",
        };

        /// <summary>Fragt, wohin gespeichert wird. Null bei Abbruch oder ausserhalb von Windows.</summary>
        public static string AskSavePath() =>
            FileDialog.Save("Spielfeld speichern", $"spielfeld_{DateTime.Now:yyyy-MM-dd_HH-mm}", Extension, Description);

        /// <summary>Fragt nach der Datei zum Laden. Null bei Abbruch oder ausserhalb von Windows.</summary>
        public static string AskOpenPath() => FileDialog.Open("Spielfeld laden", Extension, Description);

        /// <exception cref="PlayfieldFileException">
        /// Wenn sich die Datei nicht lesen laesst oder kein Spielfeld von DorfGen ist.
        /// </exception>
        public static Content Read(string path)
        {
            string json;
            try
            {
                json = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new PlayfieldFileException($"Laden fehlgeschlagen: {Describe(e)}", e);
            }

            FileData data;
            try
            {
                data = JsonUtility.FromJson<FileData>(json);
            }
            catch (ArgumentException e)
            {
                throw new PlayfieldFileException("Laden fehlgeschlagen: Die Datei ist kein gueltiges JSON.", e);
            }

            if (data == null || data.format != FormatId)
                throw new PlayfieldFileException("Laden fehlgeschlagen: Das ist kein gespeichertes Spielfeld von DorfGen.");
            if (data.version > FormatVersion)
                throw new PlayfieldFileException(
                    $"Laden fehlgeschlagen: Die Datei hat Format {data.version}, dieses Spiel kennt nur bis {FormatVersion}.");

            var content = new Content();
            var cells = new HashSet<Vector3Int>();
            foreach (var card in data.cards ?? new List<CardData>())
            {
                var cell = new Vector3Int(card.x, card.y, 0);
                if (TryRead(card, out var info) && cells.Add(cell))
                    content.Cards.Add(new Entry(cell, info));
                else
                    content.Skipped++;
            }

            if (data.view != null && data.view.size > 0f)
            {
                content.HasView = true;
                content.ViewCenter = new Vector2(data.view.x, data.view.y);
                content.ViewSize = data.view.size;
            }

            return content;
        }

        static bool TryRead(CardData card, out CardInfo info)
        {
            info = default;
            if (card == null || string.IsNullOrEmpty(card.image) ||
                !TryParseId(card.type, out CardType type) ||
                !TryParseId(card.model, out CardModel model) ||
                !TryParseId(card.source, out CardSourceMode source))
                return false;

            try
            {
                info = new CardInfo(Convert.FromBase64String(card.image), type, model, source);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Kennungen wie im restlichen Spiel klein geschrieben: "wiese", "lora", "live".
        static string Id<T>(T value) where T : struct, Enum => value.ToString().ToLowerInvariant();

        static bool TryParseId<T>(string id, out T value) where T : struct, Enum =>
            Enum.TryParse(id, true, out value) && Enum.IsDefined(typeof(T), value);
    }

    /// <summary>Speichern oder Laden ging schief. Die Meldung ist fuer die Statuszeile gedacht.</summary>
    public sealed class PlayfieldFileException : Exception
    {
        public PlayfieldFileException(string message, Exception inner = null) : base(message, inner)
        {
        }
    }
}
