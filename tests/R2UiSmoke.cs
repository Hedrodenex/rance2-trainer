using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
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
            if (args.Length < 2 || args.Length > 3)
            {
                Console.Error.WriteLine("Usage: R2UiSmoke <gameDir> <expectedSave> [screenshotPrefix]");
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

                    TabControl tabs = (TabControl)typeof(MainForm).GetField("tabs", privateInstance).GetValue(form);
                    if (tabs == null || tabs.TabPages.Count != 5 || tabs.TabPages[4].Text != "备份与恢复")
                        throw new InvalidDataException("备份与恢复标签页没有正确创建。");
                    ComboBox levelChar = (ComboBox)typeof(MainForm).GetField("cmbLevelChar", privateInstance).GetValue(form);
                    if (levelChar == null || levelChar.Items.Count != 5)
                        throw new InvalidDataException("升级助手角色列表不完整。");
                    Label summary = (Label)typeof(MainForm).GetField("lblLevelSummary", privateInstance).GetValue(form);
                    if (summary == null || String.IsNullOrEmpty(summary.Text))
                        throw new InvalidDataException("升级摘要没有刷新。");
                    CheckBox autoBattle = (CheckBox)typeof(MainForm).GetField("chkAutoBattle", privateInstance).GetValue(form);
                    CheckBox skipEncounters = (CheckBox)typeof(MainForm).GetField("chkSkipEncounters", privateInstance).GetValue(form);
                    CheckBox debugMenu = (CheckBox)typeof(MainForm).GetField("chkDebugMenu", privateInstance).GetValue(form);
                    if (autoBattle == null || skipEncounters == null || debugMenu == null)
                        throw new InvalidDataException("省时开关控件没有创建。");
                    ListView backups = (ListView)typeof(MainForm).GetField("lvBackups", privateInstance).GetValue(form);
                    if (backups == null || backups.Columns.Count != 4)
                        throw new InvalidDataException("历史快照列表没有正确创建。");

                    CharacterFields first = ((CharacterFields[])typeof(MainForm).GetField("characters", privateInstance).GetValue(form))[0];
                    DataGridView grid = (DataGridView)typeof(MainForm).GetField("gridCombat", privateInstance).GetValue(form);
                    NumericUpDown target = (NumericUpDown)typeof(MainForm).GetField("numLevelTarget", privateInstance).GetValue(form);
                    if (first == null || grid == null || grid.Rows.Count == 0 || target == null)
                        throw new InvalidDataException("升级助手控件引用缺失。");

                    first.Level.Value = 10;
                    first.Exp.Value = 0;
                    first.HpMax.Value = 28;
                    first.SpMax.Value = 100;
                    int[] initialStats = { 12, 12, 12, 10, 10, 10 };
                    for (int c = 0; c < initialStats.Length; c++)
                        grid.Rows[0].Cells[c + 1].Value = initialStats[c];

                    MethodInfo fill = typeof(MainForm).GetMethod("LevelFillExp_Click", privateInstance);
                    MethodInfo one = typeof(MainForm).GetMethod("LevelOne_Click", privateInstance);
                    MethodInfo jump = typeof(MainForm).GetMethod("LevelJump_Click", privateInstance);
                    if (fill == null || one == null || jump == null)
                        throw new MissingMethodException("升级助手处理方法缺失。");

                    fill.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (first.Exp.Value != 100 || first.Level.Value != 10)
                        throw new InvalidDataException("补足下一级经验结果不符合预期。");

                    one.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (first.Level.Value != 11 || first.Exp.Value != 0 ||
                        first.HpMax.Value != 33 || first.SpMax.Value != 105)
                        throw new InvalidDataException("按经验升一级结果不符合预期。");
                    if (Convert.ToInt32(grid.Rows[0].Cells[1].Value) != 13 ||
                        Convert.ToInt32(grid.Rows[0].Cells[4].Value) != 11 ||
                        Convert.ToInt32(grid.Rows[0].Cells[6].Value) != 11)
                        throw new InvalidDataException("升一级后六维成长不符合预期。");

                    target.Value = 13;
                    jump.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (first.Level.Value != 13 || first.Exp.Value != 0 ||
                        first.HpMax.Value != 43 || first.SpMax.Value != 115)
                        throw new InvalidDataException("直升到目标等级结果不符合预期。");
                    if (Convert.ToInt32(grid.Rows[0].Cells[1].Value) != 15 ||
                        Convert.ToInt32(grid.Rows[0].Cells[6].Value) != 13)
                        throw new InvalidDataException("直升后六维成长不符合预期。");

                    autoBattle.Checked = true;
                    skipEncounters.Checked = true;
                    debugMenu.Checked = true;
                    SaveFile formSave = (SaveFile)typeof(MainForm).GetField("save", privateInstance).GetValue(form);
                    SaveFile proposed = formSave.Clone();
                    MethodInfo applyUi = typeof(MainForm).GetMethod("ApplyUiTo", privateInstance);
                    if (applyUi == null)
                        throw new MissingMethodException("MainForm", "ApplyUiTo");
                    applyUi.Invoke(form, new object[] { proposed });
                    if (proposed.Get(GameVars.AutoBattle) != 1 ||
                        proposed.Get(GameVars.SkipEncounters) != 1 ||
                        proposed.Get(GameVars.DebugMenu) != 1)
                        throw new InvalidDataException("省时开关没有写入待保存值。");
                    List<FieldChange> diff = SaveDiff.Compute(formSave, proposed, GameVars.GetFieldLabels());
                    if (diff.Count < 12)
                        throw new InvalidDataException("改动预览没有覆盖升级与省时开关变更。");
                    using (ChangePreviewDialog dialog = new ChangePreviewDialog(expectedSave, diff))
                    {
                        if (dialog.Controls.Count == 0)
                            throw new InvalidDataException("改动预览弹窗没有正常构建。");
                    }
                }

                if (args.Length == 3)
                {
                    string prefix = args[2];
                    using (MainForm form = new MainForm())
                    {
                        form.ConfigureStartup(args[0], 0);
                        form.Show();
                        Application.DoEvents();
                        BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                        TabControl tabs = (TabControl)typeof(MainForm).GetField("tabs", privateInstance).GetValue(form);
                        for (int i = 0; i < tabs.TabPages.Count; i++)
                        {
                            tabs.SelectedIndex = i;
                            form.Refresh();
                            Application.DoEvents();
                            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                            {
                                form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
                                bitmap.Save(prefix + "-tab" + i + ".png", ImageFormat.Png);
                            }
                        }
                        form.Close();
                    }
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
