using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EmojiFolderIcon.Core
{
    public class ShellManager
    {
        private const string StateName = ".EmojiFolderIcon.restore.json";
        private const int StateVersion = 1;

        private sealed class RestoreState
        {
            public int Version { get; set; }
            public bool OriginalExists { get; set; }
            public byte[]? OriginalBytes { get; set; }
            public bool OriginalIniHidden { get; set; }
            public bool OriginalFolderReadOnly { get; set; }
            public bool HasPrevious { get; set; }
            public byte[]? PreviousBytes { get; set; }
            public List<byte[]?>? History { get; set; }
            public List<byte[]?>? PendingHistory { get; set; }
            public byte[]?[] Expected { get; set; } = Array.Empty<byte[]?>();
        }

        /// <summary>Applies an icon, keeping a persistent restore record in the selected folder.</summary>
        public void SetFolderIcon(string folderPath, string iconPath) => SetFolderIcon(folderPath, iconPath, false);

        /// <summary>
        /// Applies an icon. If portable is true, a uniquely named copy is stored in the folder
        /// and referenced relatively. Generated copies are deliberately not deleted on restore.
        /// </summary>
        public void SetFolderIcon(string folderPath, string iconPath, bool portable)
        {
            string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
            if (!Directory.Exists(folder)) throw new DirectoryNotFoundException(folder);
            string source = Path.GetFullPath(iconPath);
            if (!File.Exists(source)) throw new FileNotFoundException("Icon file not found.", source);
            string ini = Path.Combine(folder, "desktop.ini");
            string statePath = Path.Combine(folder, StateName);
            byte[]? current = File.Exists(ini) ? File.ReadAllBytes(ini) : null;
            RestoreState state;
            if (File.Exists(statePath))
            {
                state = ReadState(statePath);
                EnsureExpected(state, current);
                ResolveHistory(state, current);
            }
            else
            {
                state = new RestoreState
                {
                    Version = StateVersion,
                    OriginalExists = current != null,
                    OriginalBytes = current,
                    OriginalIniHidden = current != null && (File.GetAttributes(ini) & FileAttributes.Hidden) != 0,
                    OriginalFolderReadOnly = (File.GetAttributes(folder) & FileAttributes.ReadOnly) != 0,
                    History = new List<byte[]?>()
                };
            }

            string reference = source;
            bool relative = string.Equals(Path.GetDirectoryName(source), folder, StringComparison.OrdinalIgnoreCase);
            if (portable && !relative)
            {
                reference = Path.Combine(folder, $"EmojiFolderIcon_{Guid.NewGuid():N}.ico");
                File.Copy(source, reference, false);
                File.SetAttributes(reference, File.GetAttributes(reference) | FileAttributes.Hidden);
                relative = true;
            }
            if (relative) reference = Path.GetFileName(reference);
            if (reference.IndexOfAny(new[] { '\r', '\n' }) >= 0)
                throw new ArgumentException("Icon paths cannot contain line breaks.", nameof(iconPath));
            byte[] updated = UpdateIni(current, reference, relative);

            // Record both sides before changing desktop.ini so interrupted writes remain recoverable.
            var history = new List<byte[]?>(state.History!);
            history.Add(current);
            state.PendingHistory = history;
            state.Expected = new byte[]?[] { current, updated };
            WriteState(statePath, state);
            ReplaceBytes(ini, updated);
            File.SetAttributes(ini, File.GetAttributes(ini) | FileAttributes.Hidden);
            SetReadOnly(folder, true);
            state.History = history;
            state.PendingHistory = null;
            state.Expected = new byte[]?[] { updated };
            WriteState(statePath, state);
        }

        /// <summary>
        /// Undoes the most recent application. If that application was the first, this
        /// restores the original state. Earlier applications can also be undone.
        /// Returns false when no undo history exists.
        /// </summary>
        public bool UndoFolderIcon(string folderPath)
        {
            string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
            string statePath = Path.Combine(folder, StateName);
            if (!File.Exists(statePath)) return false;
            RestoreState state = ReadState(statePath);
            string ini = Path.Combine(folder, "desktop.ini");
            byte[]? current = File.Exists(ini) ? File.ReadAllBytes(ini) : null;
            EnsureExpected(state, current);
            ResolveHistory(state, current);
            if (state.History!.Count == 0) return false;
            byte[]? previous = state.History[^1];
            if (state.History.Count == 1 && SameBytes(previous, state.OriginalBytes))
            {
                return RemoveFolderIcon(folder);
            }
            if (previous == null) throw new InvalidDataException("The previous icon state is invalid.");
            var history = new List<byte[]?>(state.History);
            history.RemoveAt(history.Count - 1);
            state.Expected = new byte[]?[] { current, previous };
            state.PendingHistory = history;
            WriteState(statePath, state);
            ReplaceBytes(ini, previous);
            state.History = history;
            state.PendingHistory = null;
            state.Expected = new byte[]?[] { previous };
            WriteState(statePath, state);
            return true;
        }

        /// <summary>
        /// Restores the original desktop.ini only if it still matches an applied version.
        /// Returns false without a restore record, including legacy installations.
        /// </summary>
        public bool RemoveFolderIcon(string folderPath)
        {
            string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
            string ini = Path.Combine(folder, "desktop.ini");
            string statePath = Path.Combine(folder, StateName);
            if (!File.Exists(statePath)) return false;
            RestoreState state = ReadState(statePath);
            byte[]? current = File.Exists(ini) ? File.ReadAllBytes(ini) : null;
            EnsureExpected(state, current);
            ResolveHistory(state, current);
            state.Expected = new byte[]?[] { current, state.OriginalBytes };
            WriteState(statePath, state);
            if (state.OriginalExists)
            {
                ReplaceBytes(ini, state.OriginalBytes!);
                FileAttributes attributes = File.GetAttributes(ini);
                if (!state.OriginalIniHidden && (attributes & FileAttributes.Hidden) != 0)
                    File.SetAttributes(ini, attributes & ~FileAttributes.Hidden);
            }
            else if (current != null)
            {
                File.SetAttributes(ini, File.GetAttributes(ini) & ~FileAttributes.ReadOnly);
                File.Delete(ini);
            }
            if (!state.OriginalFolderReadOnly) SetReadOnly(folder, false);
            File.Delete(statePath);
            return true;
        }

        /// <summary>Refreshes the shell folder attribute without changing its final state.</summary>
        public void RefreshCache(string folderPath)
        {
            bool wasReadOnly = (File.GetAttributes(folderPath) & FileAttributes.ReadOnly) != 0;
            try { SetReadOnly(folderPath, false); Thread.Sleep(150); }
            finally { SetReadOnly(folderPath, wasReadOnly); }
        }

        private static RestoreState ReadState(string path)
        {
            try
            {
                RestoreState? state = JsonSerializer.Deserialize<RestoreState>(File.ReadAllBytes(path));
                if (state == null || state.Version != StateVersion || state.Expected == null || state.Expected.Length == 0 ||
                    state.OriginalExists != (state.OriginalBytes != null)) throw new InvalidDataException();
                return state;
            }
            catch (Exception ex) when (ex is JsonException || ex is InvalidDataException || ex is NotSupportedException)
            {
                throw new InvalidDataException("The icon restore record is invalid; no files were changed.", ex);
            }
        }

        private static void EnsureExpected(RestoreState state, byte[]? current)
        {
            if (!state.Expected.Any(expected => SameBytes(expected, current)))
                throw new IOException("desktop.ini changed since the icon was applied; refusing to overwrite it.");
        }

        private static void ResolveHistory(RestoreState state, byte[]? current)
        {
            state.History ??= state.HasPrevious ? new List<byte[]?> { state.PreviousBytes } : new List<byte[]?>();
            if (state.PendingHistory != null)
            {
                if (state.Expected.Length != 2)
                    throw new InvalidDataException("The pending icon history is invalid.");
                if (SameBytes(current, state.Expected[1]))
                    state.History = state.PendingHistory;
                state.PendingHistory = null;
            }
            state.HasPrevious = false;
            state.PreviousBytes = null;
        }

        private static bool SameBytes(byte[]? a, byte[]? b) =>
            a == null ? b == null : b != null && a.AsSpan().SequenceEqual(b);

        private static void WriteState(string path, RestoreState state)
        {
            ReplaceBytes(path, JsonSerializer.SerializeToUtf8Bytes(state));
            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.Hidden);
        }

        private static void ReplaceBytes(string path, byte[] bytes)
        {
            string temp = Path.Combine(Path.GetDirectoryName(path)!, ".EmojiFolderIcon-" + Guid.NewGuid().ToString("N") + ".tmp");
            FileAttributes? attributes = File.Exists(path) ? File.GetAttributes(path) : null;
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes);
                    stream.Flush(true);
                }
                if (attributes.HasValue)
                {
                    if ((attributes.Value & FileAttributes.ReadOnly) != 0)
                        File.SetAttributes(path, attributes.Value & ~FileAttributes.ReadOnly);
                    try { File.Replace(temp, path, null); }
                    catch
                    {
                        if (File.Exists(path)) File.SetAttributes(path, attributes.Value);
                        throw;
                    }
                    File.SetAttributes(path, attributes.Value);
                }
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        private static byte[] UpdateIni(byte[]? bytes, string reference, bool relative)
        {
            Encoding encoding;
            int preamble;
            if (bytes == null) { encoding = new UTF8Encoding(false, true); preamble = 0; }
            else if (bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE })) { encoding = new UnicodeEncoding(false, true, true); preamble = 2; }
            else if (bytes.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF })) { encoding = new UnicodeEncoding(true, true, true); preamble = 2; }
            else if (bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) { encoding = new UTF8Encoding(true, true); preamble = 3; }
            else { encoding = new UTF8Encoding(false, true); preamble = 0; }
            string text;
            try { text = bytes == null ? "" : encoding.GetString(bytes, preamble, bytes.Length - preamble); }
            catch (DecoderFallbackException) when (preamble == 0)
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                encoding = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.ANSICodePage,
                    EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
                text = encoding.GetString(bytes!);
            }
            string newline = text.Contains("\r\n") ? "\r\n" : text.Contains('\n') ? "\n" : "\r\n";
            string entries = relative ? $"IconFile={reference}{newline}IconIndex=0{newline}" : $"IconResource={reference}{newline}";
            var output = new StringBuilder();
            bool inShell = false, inserted = false;
            foreach (Match match in Regex.Matches(text, @"[^\r\n]+(?:\r\n|\r|\n)?|\r\n|\r|\n"))
            {
                string line = match.Value;
                string trimmed = line.Trim();
                if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                {
                    inShell = string.Equals(trimmed, "[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase);
                    output.Append(line);
                    if (inShell && !inserted)
                    {
                        if (!line.EndsWith("\n") && !line.EndsWith("\r")) output.Append(newline);
                        output.Append(entries);
                        inserted = true;
                    }
                    continue;
                }
                if (inShell && Regex.IsMatch(trimmed, @"^(IconResource|IconFile|IconIndex)\s*=", RegexOptions.IgnoreCase)) continue;
                output.Append(line);
            }
            if (!inserted)
            {
                if (output.Length > 0 && output[output.Length - 1] != '\n' && output[output.Length - 1] != '\r') output.Append(newline);
                output.Append("[.ShellClassInfo]").Append(newline).Append(entries);
            }
            byte[] body = encoding.GetBytes(output.ToString());
            byte[] prefix = preamble == 0 ? Array.Empty<byte>() : encoding.GetPreamble();
            return prefix.Concat(body).ToArray();
        }

        private static void SetReadOnly(string folderPath, bool readOnly)
        {
            FileAttributes attributes = File.GetAttributes(folderPath);
            File.SetAttributes(folderPath, readOnly ? attributes | FileAttributes.ReadOnly : attributes & ~FileAttributes.ReadOnly);
        }
    }
}
