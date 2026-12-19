using System;
using System.IO;

namespace R2Trainer
{
    internal static class SaveWriter
    {
        public static string Write(SaveFile save, string currentPath, byte[] expectedOriginalBytes)
        {
            if (save == null)
                throw new ArgumentNullException("save");
            if (String.IsNullOrWhiteSpace(currentPath))
                throw new ArgumentException("没有指定存档路径。", "currentPath");
            if (expectedOriginalBytes == null)
                throw new ArgumentNullException("expectedOriginalBytes");

            string fullPath = Path.GetFullPath(currentPath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("当前存档不存在。", fullPath);

            byte[] candidateBytes = save.ToArray();
            string tempPath = fullPath + ".tmp";
            string backupPath = fullPath + ".bak";
            string backupTempPath = fullPath + ".bak.tmp";
            bool replaced = false;

            EnsureCurrentMatches(fullPath, expectedOriginalBytes);
            try
            {
                WriteAndFlush(tempPath, candidateBytes);
                if (!BytesEqual(File.ReadAllBytes(tempPath), candidateBytes))
                    throw new IOException("临时文件写入后校验不一致。");
                SaveFile.ValidateFile(tempPath);

                WriteAndFlush(backupTempPath, expectedOriginalBytes);
                if (!BytesEqual(File.ReadAllBytes(backupTempPath), expectedOriginalBytes))
                    throw new IOException("备份临时文件写入后校验不一致。");
                SaveFile.ValidateFile(backupTempPath);

                EnsureCurrentMatches(fullPath, expectedOriginalBytes);
                ReplaceBackup(backupTempPath, backupPath);
                if (!BytesEqual(File.ReadAllBytes(backupPath), expectedOriginalBytes))
                    throw new IOException("自动备份与已加载的原存档不一致。");
                SaveFile.ValidateFile(backupPath);

                EnsureCurrentMatches(fullPath, expectedOriginalBytes);
                File.Replace(tempPath, fullPath, null);
                replaced = true;

                byte[] writtenBytes = File.ReadAllBytes(fullPath);
                if (!BytesEqual(writtenBytes, candidateBytes))
                    throw new IOException("替换后的存档与候选字节不一致。");
                SaveFile.ValidateFile(fullPath);
                return backupPath;
            }
            catch (PlatformNotSupportedException ex)
            {
                throw new IOException("当前文件系统不支持安全原子替换，存档未改动。", ex);
            }
            catch (Exception ex)
            {
                if (replaced)
                {
                    Exception rollbackError;
                    if (!TryRestore(fullPath, expectedOriginalBytes, out rollbackError))
                    {
                        throw new IOException(
                            "写入后校验失败，且自动回滚失败。请从备份恢复：" + backupPath,
                            new AggregateException(ex, rollbackError));
                    }
                }
                throw;
            }
            finally
            {
                TryDelete(tempPath);
                TryDelete(backupTempPath);
            }
        }

        public static void RestoreBackup(string currentPath, byte[] expectedCurrentBytes)
        {
            if (String.IsNullOrWhiteSpace(currentPath))
                throw new ArgumentException("没有指定存档路径。", "currentPath");
            if (expectedCurrentBytes == null)
                throw new ArgumentNullException("expectedCurrentBytes");

            string fullPath = Path.GetFullPath(currentPath);
            string backupPath = fullPath + ".bak";
            string tempPath = fullPath + ".restore.tmp";
            bool replaced = false;

            if (!File.Exists(backupPath))
                throw new FileNotFoundException("当前存档没有 .bak 备份。", backupPath);
            byte[] backupBytes = File.ReadAllBytes(backupPath);
            SaveFile.ValidateFile(backupPath);
            EnsureCurrentMatches(fullPath, expectedCurrentBytes);

            try
            {
                WriteAndFlush(tempPath, backupBytes);
                if (!BytesEqual(File.ReadAllBytes(tempPath), backupBytes))
                    throw new IOException("恢复临时文件写入后校验不一致。");
                SaveFile.ValidateFile(tempPath);

                EnsureCurrentMatches(fullPath, expectedCurrentBytes);
                File.Replace(tempPath, fullPath, null);
                replaced = true;

                byte[] restoredBytes = File.ReadAllBytes(fullPath);
                if (!BytesEqual(restoredBytes, backupBytes))
                    throw new IOException("恢复后的存档与 .bak 不一致。");
                SaveFile.ValidateFile(fullPath);
            }
            catch (PlatformNotSupportedException ex)
            {
                throw new IOException("当前文件系统不支持安全原子替换，存档未恢复。", ex);
            }
            catch (Exception ex)
            {
                if (replaced)
                {
                    Exception rollbackError;
                    if (!TryRestore(fullPath, expectedCurrentBytes, out rollbackError))
                    {
                        throw new IOException(
                            "恢复后校验失败，且自动回滚失败。请从备份恢复：" + backupPath,
                            new AggregateException(ex, rollbackError));
                    }
                }
                throw;
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        private static void ReplaceBackup(string tempPath, string backupPath)
        {
            if (File.Exists(backupPath))
                File.Replace(tempPath, backupPath, null);
            else
                File.Move(tempPath, backupPath);
        }

        private static void EnsureCurrentMatches(string fullPath, byte[] expectedBytes)
        {
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("当前存档不存在。", fullPath);
            if (!BytesEqual(File.ReadAllBytes(fullPath), expectedBytes))
                throw new IOException("存档在加载后已被其他程序修改。请重新读取后再操作。");
        }

        private static bool TryRestore(string fullPath, byte[] desiredBytes, out Exception failure)
        {
            failure = null;
            string rollbackTemp = fullPath + ".rollback.tmp";
            try
            {
                WriteAndFlush(rollbackTemp, desiredBytes);
                if (!BytesEqual(File.ReadAllBytes(rollbackTemp), desiredBytes))
                    throw new IOException("回滚临时文件写入后校验不一致。");
                SaveFile.ValidateFile(rollbackTemp);
                if (File.Exists(fullPath))
                    File.Replace(rollbackTemp, fullPath, null);
                else
                    File.Move(rollbackTemp, fullPath);
                if (!BytesEqual(File.ReadAllBytes(fullPath), desiredBytes))
                    throw new IOException("回滚后的存档与预期字节不一致。");
                return true;
            }
            catch (Exception ex)
            {
                failure = ex;
                return false;
            }
            finally
            {
                TryDelete(rollbackTemp);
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

        private static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;
            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                    return false;
            }
            return true;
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
