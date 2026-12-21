using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DorfGen.Core
{
    /// <summary>
    /// Die Dialoge "Speichern unter" und "Oeffnen" von Windows. Unity bringt zur
    /// Laufzeit keinen Dateidialog mit, und fremde Pakete braucht das Projekt nicht
    /// (Entscheidung 2) - also direkt ueber comdlg32, im Editor wie im Build. Der
    /// Dialog ist modal: Solange er offen ist, steht das Spiel.
    /// </summary>
    /// <remarks>
    /// Der Dialog startet im zuletzt benutzten Ordner, beim ersten Mal in den Dokumenten.
    /// Windows nimmt mitunter stattdessen den Ordner, den es sich selbst fuer das Programm
    /// gemerkt hat. Im Editor teilt sich DorfGen diese Erinnerung mit Unitys eigenen
    /// Dialogen und landet dann etwa im Projektordner (geprueft am 21.12.2026).
    /// </remarks>
    public static class FileDialog
    {
        const string FolderKey = "DorfGen.Dateiordner";

        /// <summary>Nur Windows hat diesen Dialog, andere Plattformen bekommen immer null.</summary>
        public static bool Supported =>
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            true;
#else
            false;
#endif

        /// <summary>Fragt, wohin gespeichert werden soll. Fragt selbst nach, bevor er eine Datei ersetzt.</summary>
        /// <param name="fileName">Vorschlag ohne Endung.</param>
        /// <returns>Der gewaehlte Pfad, oder null bei Abbruch.</returns>
        public static string Save(string title, string fileName, string extension, string description) =>
            Show(title, fileName, extension, description, save: true);

        /// <returns>Der gewaehlte Pfad, oder null bei Abbruch.</returns>
        public static string Open(string title, string extension, string description) =>
            Show(title, string.Empty, extension, description, save: false);

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        const int OverwritePrompt = 0x2;
        const int NoChangeDir = 0x8;
        const int PathMustExist = 0x800;
        const int FileMustExist = 0x1000;
        const int Explorer = 0x80000;

        // Puffer fuer den gewaehlten Pfad, in Zeichen.
        const int PathCapacity = 1024;

        static string Show(string title, string fileName, string extension, string description, bool save)
        {
            // Der Marshaller gibt den Puffer so gross weiter, wie der String lang ist.
            var dialog = new OpenFileName
            {
                owner = GetActiveWindow(),
                filter = $"{description} (*.{extension})\0*.{extension}\0\0",
                file = fileName + new string('\0', PathCapacity - fileName.Length),
                maxFile = PathCapacity,
                initialDir = LastFolder(),
                title = title,
                defaultExtension = extension,
                flags = Explorer | NoChangeDir | PathMustExist | (save ? OverwritePrompt : FileMustExist),
            };
            dialog.structSize = Marshal.SizeOf(dialog);

            bool chosen = save ? GetSaveFileName(dialog) : GetOpenFileName(dialog);
            if (!chosen || string.IsNullOrEmpty(dialog.file))
                return null;

            PlayerPrefs.SetString(FolderKey, Path.GetDirectoryName(dialog.file));
            return dialog.file;
        }

        /// <summary>Wo zuletzt gespeichert oder geladen wurde, sonst die Dokumente.</summary>
        static string LastFolder()
        {
            string folder = PlayerPrefs.GetString(FolderKey, string.Empty);
            return Directory.Exists(folder)
                ? folder
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        // OPENFILENAMEW aus commdlg.h, Feld fuer Feld.
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        sealed class OpenFileName
        {
            public int structSize;
            public IntPtr owner;
            public IntPtr instance;
            public string filter;
            public string customFilter;
            public int maxCustomFilter;
            public int filterIndex;
            public string file;
            public int maxFile;
            public string fileTitle;
            public int maxFileTitle;
            public string initialDir;
            public string title;
            public int flags;
            public short fileOffset;
            public short fileExtension;
            public string defaultExtension;
            public IntPtr customData;
            public IntPtr hook;
            public string templateName;
            public IntPtr reservedPointer;
            public int reservedInt;
            public int flagsEx;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetSaveFileNameW")]
        static extern bool GetSaveFileName([In, Out] OpenFileName dialog);

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetOpenFileNameW")]
        static extern bool GetOpenFileName([In, Out] OpenFileName dialog);

        [DllImport("user32.dll")]
        static extern IntPtr GetActiveWindow();
#else
        static string Show(string title, string fileName, string extension, string description, bool save) => null;
#endif
    }
}
