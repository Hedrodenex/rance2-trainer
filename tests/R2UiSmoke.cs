using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace R2Trainer.Tests
{
    internal static class UiSmoke
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length != 2)
            {
                Console.Error.WriteLine("Usage: R2UiSmoke <gameDir> <expectedSave>");
                return 2;
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string expectedSave = Path.GetFullPath(args[1]);
                using (MainForm form = new MainForm())
                {
                    form.ConfigureStartup(args[0], 0);
                    MethodInfo load = typeof(MainForm).GetMethod(
                        "MainForm_Load",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    if (load == null)
                        throw new MissingMethodException("MainForm", "MainForm_Load");

                    load.Invoke(form, new object[] { EventArgs.Empty, EventArgs.Empty });

                    BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                    object save = typeof(MainForm).GetField("save", privateInstance).GetValue(form);
                    string currentPath = (string)typeof(MainForm).GetField("currentPath", privateInstance).GetValue(form);
                    ComboBox saves = (ComboBox)typeof(MainForm).GetField("cmbSave", privateInstance).GetValue(form);

                    if (save == null)
                        throw new InvalidDataException("修改器没有载入合成存档。");
                    if (saves == null || saves.Items.Count != 1)
                        throw new InvalidDataException("修改器没有扫描到唯一的合成存档槽。");
                    if (!String.Equals(Path.GetFullPath(currentPath), expectedSave, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("修改器载入了错误的存档路径。");
                }

                Console.WriteLine("ui=OK");
                return 0;
            }
            catch (Exception ex)
            {
                Exception root = ex is TargetInvocationException && ex.InnerException != null
                    ? ex.InnerException
                    : ex;
                Console.Error.WriteLine("FAILED: " + root.Message);
                return 1;
            }
        }
    }
}
