using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace R2Trainer.Tests
{
    internal static class DpiSmoke
    {
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();
        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDpiAwarenessContext();
        [DllImport("user32.dll")]
        private static extern int GetAwarenessFromDpiAwarenessContext(IntPtr context);

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidDataException(message);
        }

        private static void RequireNear(int actual, int expected, int tolerance, string label)
        {
            Require(Math.Abs(actual - expected) <= tolerance, String.Format(
                "{0} 缩放异常：actual={1} expected={2} tolerance={3}", label, actual, expected, tolerance));
        }

        private static T GetPrivateField<T>(object instance, string name) where T : class
        {
            FieldInfo field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Require(field != null, "缺少字段：" + name);
            return field.GetValue(instance) as T;
        }

        private static string ControlLabel(Control control)
        {
            string text = control.Text;
            if (!String.IsNullOrEmpty(text))
                text = text.Replace("\r", " ").Replace("\n", " ");
            if (text.Length > 24)
                text = text.Substring(0, 24);
            return control.GetType().Name + (text.Length > 0 ? "[" + text + "]" : String.Empty);
        }

        private static void VerifyVisibleChildren(Control parent, string path)
        {
            for (int i = 0; i < parent.Controls.Count; i++)
            {
                Control child = parent.Controls[i];
                if (!child.Visible)
                    continue;
                string childPath = path + "/" + ControlLabel(child);
                Require(child.Width > 0 && child.Height > 0, "控件尺寸为零：" + childPath);
                if (child.Left < 0 || child.Top < 0 ||
                    child.Right > parent.ClientSize.Width + 1 ||
                    child.Bottom > parent.ClientSize.Height + 1)
                {
                    string extra = String.Empty;
                    TableLayoutPanel table = parent as TableLayoutPanel;
                    if (table != null)
                    {
                        extra = String.Format(" cols={0} rows={1} pos={2}",
                            String.Join(",", Array.ConvertAll(table.GetColumnWidths(), delegate(int value) { return value.ToString(); })),
                            String.Join(",", Array.ConvertAll(table.GetRowHeights(), delegate(int value) { return value.ToString(); })),
                            table.GetPositionFromControl(child));
                    }
                    throw new InvalidDataException(String.Format(
                        "控件超出父容器：{0} bounds={1} parent={2}{3}",
                        childPath, child.Bounds, parent.ClientSize, extra));
                }
                VerifyVisibleChildren(child, childPath);
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length != 4)
                return 2;

            string resultPath = args[3];
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                int systemDpi = (int)GetDpiForSystem();
                int awareness = GetAwarenessFromDpiAwarenessContext(GetThreadDpiAwarenessContext());
                Require(awareness != 0, "DPI 测试进程不是 DPI 感知进程。");
                Require(systemDpi >= 96, "系统 DPI 无效。");
                double scale = systemDpi / 96.0;
                Require(DpiLayout.ScaleForDpi(115, 96) == 115, "96 DPI 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 120) == 144, "125% 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 144) == 172, "150% 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 168) == 201, "175% 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 192) == 230, "200% 缩放计算异常。");

                using (MainForm form = new MainForm())
                {
                    form.ConfigureStartup(args[0], 0);
                    form.Show();
                    Application.DoEvents();
                    NumericUpDown money = GetPrivateField<NumericUpDown>(form, "numMoney");
                    RequireNear(money.Width, (int)Math.Round(66 * scale), 2, "金钱输入框宽度");

                    int windowDpi = (int)GetDpiForWindow(form.Handle);
                    Require(windowDpi > 0, "主窗体 DPI 无效。");
                    Require(form.AutoScaleMode == AutoScaleMode.None &&
                        form.AutoScaleDimensions == new SizeF(96F, 96F),
                        "主窗体没有使用 96 DPI 设计基准的自定义缩放。");
                    RequireNear(form.ClientSize.Width, (int)Math.Round(860 * scale), 4, "主窗体宽度");
                    RequireNear(form.ClientSize.Height, (int)Math.Round(650 * scale), 4, "主窗体高度");

                    TableLayoutPanel shell = form.Controls[0] as TableLayoutPanel;
                    Require(shell != null, "主窗体根布局不是 TableLayoutPanel。");
                    Control top = shell.GetControlFromPosition(0, 0);
                    TabControl tabs = shell.GetControlFromPosition(0, 1) as TabControl;
                    Control bottom = shell.GetControlFromPosition(0, 2);
                    Require(top != null && tabs != null && bottom != null, "主窗体三段布局不完整。");
                    Require(top.Bottom <= tabs.Top + 1, "顶部区域与标签页发生重叠。");
                    Require(tabs.Bottom <= bottom.Top + 1, "标签页与底部按钮区发生重叠。");
                    RequireNear(top.Height, (int)Math.Round(106 * scale), 4, "顶部区域高度");
                    RequireNear(bottom.Height, (int)Math.Round(54 * scale), 4, "底部区域高度");

                    TextBox gameDir = GetPrivateField<TextBox>(form, "txtGameDir");
                    ComboBox saveSlot = GetPrivateField<ComboBox>(form, "cmbSave");
                    Button reload = GetPrivateField<Button>(form, "btnReload");
                    Require(gameDir.Right <= top.ClientSize.Width + 1 && saveSlot.Right <= top.ClientSize.Width + 1 &&
                        reload.Right <= top.ClientSize.Width + 1, "顶部输入控件超出区域。");

                    Button undo = GetPrivateField<Button>(form, "btnUndo");
                    Button apply = GetPrivateField<Button>(form, "btnApply");
                    Require(undo.Right <= bottom.ClientSize.Width + 1 && apply.Right <= bottom.ClientSize.Width + 1,
                        "底部按钮超出区域。");

                    DataGridView combatGrid = GetPrivateField<DataGridView>(form, "gridCombat");
                    DataGridView varsGrid = GetPrivateField<DataGridView>(form, "gridVars");
                    ListView issueList = GetPrivateField<ListView>(form, "lvIssues");
                    ListView backupList = GetPrivateField<ListView>(form, "lvBackups");
                    if (Math.Abs(combatGrid.Columns[0].Width - (int)Math.Round(90 * scale)) > 2)
                        throw new InvalidDataException(String.Format(
                            "装备表格列宽缩放异常：actual={0} expected={1} dpiLayout={2} windowDpi={3} gridDpi={4}",
                            combatGrid.Columns[0].Width, (int)Math.Round(90 * scale),
                            DpiLayout.ScaleLogical(combatGrid, 90), windowDpi,
                            (int)GetDpiForWindow(combatGrid.Handle)));
                    RequireNear(issueList.Columns[1].Width, (int)Math.Round(80 * scale), 2, "体检列表当前值列宽");
                    RequireNear(issueList.Columns[2].Width, (int)Math.Round(100 * scale), 2, "体检列表建议值列宽");
                    RequireNear(backupList.Columns[0].Width, (int)Math.Round(150 * scale), 2, "备份列表时间列宽");
                    Require(issueList.Columns[0].Width > issueList.Columns[1].Width, "体检列表主列没有自适应宽度。");
                    Require(combatGrid.ColumnHeadersHeight >= combatGrid.Font.Height + 6,
                        "装备表格列标题高度不足以显示文字。");
                    Require(varsGrid.ColumnHeadersHeight >= varsGrid.Font.Height + 6,
                        "变量表格列标题高度不足以显示文字。");

                    if (!String.IsNullOrEmpty(args[2]))
                    {
                        int originalTab = tabs.SelectedIndex;
                        for (int i = 0; i < tabs.TabPages.Count; i++)
                        {
                            tabs.SelectedIndex = i;
                            form.Refresh();
                            Application.DoEvents();
                            VerifyVisibleChildren(tabs.TabPages[i], "Tab" + i);
                            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                            {
                                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
                                bitmap.Save(args[2] + "-tab" + i + ".png", ImageFormat.Png);
                            }
                        }
                        tabs.SelectedIndex = originalTab;
                    }

                    List<FieldChange> changes = new List<FieldChange>();
                    changes.Add(new FieldChange
                    {
                        Index = GameVars.Money,
                        Name = "钱包 A（VAR94）",
                        OldValue = 240,
                        NewValue = 60000
                    });
                    using (ChangePreviewDialog dialog = new ChangePreviewDialog(args[1], changes))
                    {
                        dialog.Show();
                        Application.DoEvents();
                        Require(dialog.AutoScaleMode == AutoScaleMode.None &&
                            dialog.AutoScaleDimensions == new SizeF(96F, 96F),
                            "改动预览窗口没有使用 96 DPI 设计基准的自定义缩放。");
                        RequireNear(dialog.ClientSize.Width, (int)Math.Round(600 * scale), 4, "改动预览窗口宽度");
                        RequireNear(dialog.ClientSize.Height, (int)Math.Round(452 * scale), 4, "改动预览窗口高度");
                        ListView changeList = GetPrivateField<ListView>(dialog, "changeList");
                        RequireNear(changeList.Columns[0].Width, (int)Math.Round(320 * scale), 2, "改动预览项目列宽");
                        dialog.Close();
                    }

                    TextBox promptText;
                    using (Form prompt = PromptDialog.CreateForm("测试提示", "请输入备注：", "ABC", out promptText))
                    {
                        prompt.Show();
                        Application.DoEvents();
                        RequireNear(prompt.ClientSize.Width, (int)Math.Round(420 * scale), 4, "提示对话框宽度");
                        RequireNear(prompt.ClientSize.Height, (int)Math.Round(132 * scale), 4, "提示对话框高度");
                        RequireNear(promptText.Width, (int)Math.Round(390 * scale), 4, "提示对话框输入框宽度");
                        VerifyVisibleChildren(prompt, "Prompt");
                        prompt.Close();
                    }

                    File.WriteAllText(resultPath, String.Format(
                        "dpi.layout=OK\r\nawareness={0}\r\nsystemDpi={1}\r\nwindowDpi={2}\r\nclient={3}",
                        awareness, systemDpi, windowDpi, form.ClientSize));
                }
                return 0;
            }
            catch (Exception ex)
            {
                File.WriteAllText(resultPath, "FAILED: " + ex.Message);
                return 1;
            }
        }
    }
}
