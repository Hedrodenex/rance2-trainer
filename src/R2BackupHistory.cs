using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace R2Trainer
{
    internal enum SnapshotKind
    {
        Original,
        Auto,
        Manual
    }

    internal sealed class BackupEntry
    {
        public string FilePath;
        public string FileName;
        public DateTime Timestamp;
        public SnapshotKind Kind;
        public string Note;
        public long Size;
        public bool IsValid;
        public string ValidationError;

        public string KindLabel
        {
            get
            {
                if (Kind == SnapshotKind.Original)
                    return "原始";
                if (Kind == SnapshotKind.Manual)
                    return "手动";
                return "自动";
            }
        }
    }

    internal static class BackupHistory
    {
        public const int MaxAutoSnapshots = 20;
        public const int MaxManualSnapshots = 20;
        private const int MaxNoteLength = 120;
        private const string TimestampFormat = "yyyyMMdd-HHmmss-fff";

        public static string GetBackupDirectory(string savePath)
        {
            if (String.IsNullOrEmpty(savePath))
                throw new ArgumentException("没有指定存档路径。", "savePath");
            string fullPath = Path.GetFullPath(savePath);
            string directory = Path.GetDirectoryName(fullPath);
            string baseName = Path.GetFileNameWithoutExtension(fullPath);
            return Path.Combine(Path.Combine(directory, "backups"), baseName);
        }

        public static BackupEntry CreateSnapshot(string savePath, SnapshotKind requestedKind, string note)
        {
            SaveFile save = SaveFile.Load(savePath);
            return CreateSnapshotCore(
                savePath,
                save.ToArray(),
                requestedKind,
                note);
        }

        private static BackupEntry CreateSnapshotCore(
            string savePath,
            byte[] bytes,
            SnapshotKind requestedKind,
            string note)
        {
            string backupDir = GetBackupDirectory(savePath);
            Directory.CreateDirectory(backupDir);

            SnapshotKind kind = requestedKind;
            if (!HasOriginal(backupDir))
                kind = SnapshotKind.Original;
            else if (kind == SnapshotKind.Original)
                kind = SnapshotKind.Auto;

            string cleanNote = CleanNote(note);
            DateTime stamp = DateTime.Now;
            string prefix = PrefixFor(kind);
            string targetPath = null;
            for (int attempt = 0; attempt < 5000; attempt++)
            {
                string name = prefix + "-"
                    + stamp.ToString(TimestampFormat, CultureInfo.InvariantCulture)
                    + ".asd";
                stamp = stamp.AddMilliseconds(1);
                string candidate = Path.Combine(backupDir, name);
                if (File.Exists(candidate))
                    continue;

                string tempPath = Path.Combine(
                    backupDir,
                    "." + name + "." + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    WriteAndFlush(tempPath, bytes);
                    SaveFile.ValidateFile(tempPath);
                    try
                    {
                        File.Move(tempPath, candidate);
                        targetPath = candidate;
                        break;
                    }
                    catch (IOException)
                    {
                        if (!File.Exists(candidate))
                            throw;
                    }
                }
                finally
                {
                    TryDelete(tempPath);
                }
            }
            if (targetPath == null)
                throw new IOException("无法生成唯一的快照文件名。");

            if (cleanNote.Length > 0)
                WriteNoteFile(targetPath, cleanNote);
            Prune(backupDir);
            return ReadEntry(targetPath);
        }

        public static List<BackupEntry> List(string savePath)
        {
            List<BackupEntry> entries = new List<BackupEntry>();
            if (String.IsNullOrEmpty(savePath))
                return entries;
            string backupDir = GetBackupDirectory(savePath);
            if (!Directory.Exists(backupDir))
                return entries;
            foreach (string pattern in new[] { "original-*.asd", "auto-*.asd", "manual-*.asd" })
            {
                foreach (string file in Directory.GetFiles(backupDir, pattern))
                    entries.Add(ReadEntry(file));
            }
            entries.Sort(delegate(BackupEntry left, BackupEntry right)
            {
                int result = right.Timestamp.CompareTo(left.Timestamp);
                if (result != 0)
                    return result;
                return String.CompareOrdinal(right.FileName, left.FileName);
            });
            return entries;
        }

        public static void SaveNote(string snapshotPath, string note)
        {
            string cleanNote = CleanNote(note);
            if (cleanNote.Length > 0)
                WriteNoteFile(snapshotPath, cleanNote);
            else
            {
                string notePath = NotePathFor(snapshotPath);
                if (File.Exists(notePath))
                    File.Delete(notePath);
            }
        }

        private static bool HasOriginal(string backupDir)
        {
            string[] files = Directory.GetFiles(backupDir, "original-*.asd");
            for (int index = 0; index < files.Length; index++)
            {
                string error;
                if (TryValidateSnapshot(files[index], out error))
                    return true;
            }
            return false;
        }

        private static void Prune(string backupDir)
        {
            try
            {
                PruneKind(backupDir, "auto-*.asd", MaxAutoSnapshots);
                PruneKind(backupDir, "manual-*.asd", MaxManualSnapshots);
            }
            catch
            {
            }
        }

        private static void PruneKind(string backupDir, string pattern, int maxKeep)
        {
            string[] files = Directory.GetFiles(backupDir, pattern);
            if (files.Length <= maxKeep)
                return;
            List<BackupEntry> entries = new List<BackupEntry>();
            for (int i = 0; i < files.Length; i++)
                entries.Add(ReadEntry(files[i]));
            entries.Sort(delegate(BackupEntry left, BackupEntry right)
            {
                return right.Timestamp.CompareTo(left.Timestamp);
            });
            for (int i = maxKeep; i < entries.Count; i++)
            {
                try
                {
                    File.Delete(entries[i].FilePath);
                    string notePath = NotePathFor(entries[i].FilePath);
                    if (File.Exists(notePath))
                        File.Delete(notePath);
                }
                catch
                {
                }
            }
        }

        private static BackupEntry ReadEntry(string filePath)
        {
            string fileName = Path.GetFileName(filePath);
            int dash = fileName.IndexOf('-');
            string prefix = dash > 0 ? fileName.Substring(0, dash) : String.Empty;
            SnapshotKind kind = SnapshotKind.Auto;
            if (prefix == "original")
                kind = SnapshotKind.Original;
            else if (prefix == "manual")
                kind = SnapshotKind.Manual;

            DateTime timestamp;
            string timestampText = dash > 0 ? fileName.Substring(dash + 1) : fileName;
            if (timestampText.EndsWith(".asd", StringComparison.OrdinalIgnoreCase))
                timestampText = timestampText.Substring(0, timestampText.Length - 4);
            if (!DateTime.TryParseExact(timestampText, TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out timestamp))
                timestamp = File.GetLastWriteTime(filePath);

            FileInfo info = new FileInfo(filePath);
            string validationError;
            bool isValid = TryValidateSnapshot(filePath, out validationError);
            return new BackupEntry
            {
                FilePath = filePath,
                FileName = fileName,
                Timestamp = timestamp,
                Kind = kind,
                Note = ReadNote(filePath),
                Size = info.Length,
                IsValid = isValid,
                ValidationError = validationError
            };
        }

        private static string PrefixFor(SnapshotKind kind)
        {
            if (kind == SnapshotKind.Original)
                return "original";
            if (kind == SnapshotKind.Manual)
                return "manual";
            return "auto";
        }

        private static string ReadNote(string snapshotPath)
        {
            string notePath = NotePathFor(snapshotPath);
            if (!File.Exists(notePath))
                return String.Empty;
            try
            {
                return CleanNote(File.ReadAllText(notePath, Encoding.UTF8));
            }
            catch
            {
                return String.Empty;
            }
        }

        private static void WriteNoteFile(string snapshotPath, string cleanNote)
        {
            string notePath = NotePathFor(snapshotPath);
            string tempPath = notePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tempPath, cleanNote, new UTF8Encoding(false));
                if (File.Exists(notePath))
                    File.Replace(tempPath, notePath, null);
                else
                    File.Move(tempPath, notePath);
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        private static string NotePathFor(string snapshotPath)
        {
            return snapshotPath + ".note.txt";
        }

        private static string CleanNote(string note)
        {
            if (String.IsNullOrEmpty(note))
                return String.Empty;
            string clean = note.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            if (clean.Length > MaxNoteLength)
                clean = clean.Substring(0, MaxNoteLength);
            return clean;
        }

        private static bool TryValidateSnapshot(string path, out string error)
        {
            try
            {
                SaveFile.ValidateFile(path);
                error = String.Empty;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void WriteAndFlush(string path, byte[] bytes)
        {
            using (FileStream stream = new FileStream(
                path,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }
    }
}
