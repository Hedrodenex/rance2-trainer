using System;
using System.Diagnostics;
using System.IO;

namespace R2Trainer
{
    internal static class ProcessGuard
    {
        public const string GameProcessName = "RANCE2";

        internal static bool IsGameRunning()
        {
            return IsGameRunning(Process.GetProcessesByName);
        }

        internal static bool IsGameRunning(Func<string, Process[]> getProcesses)
        {
            return IsProcessRunning(GameProcessName, getProcesses);
        }

        internal static bool IsProcessRunning(string processName)
        {
            return IsProcessRunning(processName, Process.GetProcessesByName);
        }

        internal static bool IsProcessRunning(
            string processName,
            Func<string, Process[]> getProcesses)
        {
            if (String.IsNullOrWhiteSpace(processName))
                return false;

            Process[] processes = null;
            try
            {
                if (getProcesses == null)
                    return true;
                processes = getProcesses(processName);
                return processes != null && processes.Length > 0;
            }
            catch
            {
                return true;
            }
            finally
            {
                if (processes != null)
                {
                    for (int index = 0; index < processes.Length; index++)
                    {
                        if (processes[index] != null)
                            processes[index].Dispose();
                    }
                }
            }
        }

        internal static void ThrowIfGameRunning()
        {
            ThrowIfGameRunning(IsGameRunning);
        }

        internal static void ThrowIfGameRunning(Func<bool> detector)
        {
            if (detector == null)
                throw new IOException("无法确认游戏进程状态，已按游戏运行中处理。");
            if (detector())
                throw new IOException("检测到 RANCE2 正在运行。请先关闭游戏，再加载、备份、保存或恢复存档。");
        }
    }
}
