using System;
using System.IO;

namespace R2Trainer
{
    internal static class SaveWriter
    {
        public static string Write(SaveFile save, string currentPath)
        {
            string temp = currentPath + ".tmp";
            string backup = currentPath + ".bak";
            try
            {
                File.WriteAllBytes(temp, save.ToArray());
                SaveFile.ValidateFile(temp);
                File.Copy(currentPath, backup, true);
                try
                {
                    File.Replace(temp, currentPath, null);
                }
                catch (PlatformNotSupportedException)
                {
                    File.Copy(temp, currentPath, true);
                    File.Delete(temp);
                }
                catch (IOException)
                {
                    File.Copy(temp, currentPath, true);
                    File.Delete(temp);
                }
                return backup;
            }
            finally
            {
                if (File.Exists(temp))
                {
                    try { File.Delete(temp); } catch { }
                }
            }
        }
    }
}
