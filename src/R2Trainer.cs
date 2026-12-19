using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace R2Trainer
{
    internal sealed class SlotInfo
    {
        public readonly string Label;
        public readonly string Path;

        public SlotInfo(string label, string path)
        {
            Label = label;
            Path = path;
        }

        public override string ToString()
        {
            return Label;
        }
    }

    internal sealed class StartupOptions
    {
        public readonly string GameDirectory;
        public readonly int TabIndex;

        public StartupOptions(string gameDirectory, int tabIndex)
        {
            GameDirectory = gameDirectory;
            TabIndex = tabIndex;
        }
    }

    internal static class StartupOptionsParser
    {
        public static StartupOptions Parse(string[] args)
        {
            string gameDirectory = null;
            int tabIndex = 0;
            if (args != null)
            {
                for (int i = 1; i < args.Length; i++)
                {
                    if (args[i] == "--game" && i + 1 < args.Length)
                        gameDirectory = args[++i];
                    else if (args[i] == "--tab=combat")
                        tabIndex = 2;
                    else if (args[i] == "--tab=story")
                        tabIndex = 3;
                    else if (args[i] == "--tab=checkup")
                        tabIndex = 4;
                    else if (args[i] == "--tab=advanced")
                        tabIndex = 5;
                    else if (args[i] == "--tab=history")
                        tabIndex = 6;
                }
            }
            return new StartupOptions(gameDirectory, tabIndex);
        }
    }

    internal static class DpiLayout
    {
        public const float DesignDpi = 96F;

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();

        public static void PrepareForm(Form form)
        {
            form.AutoScaleDimensions = new SizeF(DesignDpi, DesignDpi);
            form.AutoScaleMode = AutoScaleMode.None;
        }

        public static void ApplyToForm(Form form)
        {
            if (form == null)
                return;
            float scale = GetScale(form);
            if (Math.Abs(scale - 1F) < 0.001F)
                return;
            SuspendTree(form);
            try
            {
                ScaleTree(form, scale);
            }
            finally
            {
                ResumeTree(form);
            }
            form.PerformLayout();
        }

        public static int ScaleLogical(Control control, int logicalPixels)
        {
            return ScaleForDpi(logicalPixels, GetDpi(control));
        }

        internal static int ScaleForDpi(int logicalPixels, int dpi)
        {
            if (dpi <= 0)
                dpi = 96;
            return (int)Math.Round(logicalPixels * (dpi / DesignDpi));
        }

        private static float GetScale(Control control)
        {
            return GetDpi(control) / DesignDpi;
        }

        private static int GetDpi(Control control)
        {
            Control current = control;
            while (current != null && !current.IsHandleCreated)
                current = current.Parent;
            int dpi = 0;
            if (current != null)
                dpi = (int)GetDpiForWindow(current.Handle);
            if (dpi <= 0)
            {
                try
                {
                    dpi = (int)GetDpiForSystem();
                }
                catch (EntryPointNotFoundException)
                {
                    using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                        dpi = (int)Math.Round(graphics.DpiX);
                }
            }
            if (dpi <= 0)
                dpi = 96;
            return dpi;
        }

        private static int ScaleInt(int value, float scale)
        {
            return (int)Math.Round(value * scale);
        }

        private static Size ScaleSize(Size size, float scale)
        {
            if (size.IsEmpty)
                return size;
            return new Size(ScaleInt(size.Width, scale), ScaleInt(size.Height, scale));
        }

        private static Padding ScalePadding(Padding padding, float scale)
        {
            if (padding.All == 0)
                return padding;
            return new Padding(
                ScaleInt(padding.Left, scale),
                ScaleInt(padding.Top, scale),
                ScaleInt(padding.Right, scale),
                ScaleInt(padding.Bottom, scale));
        }

        private static void SuspendTree(Control control)
        {
            control.SuspendLayout();
            for (int i = 0; i < control.Controls.Count; i++)
                SuspendTree(control.Controls[i]);
        }

        private static void ResumeTree(Control control)
        {
            for (int i = 0; i < control.Controls.Count; i++)
                ResumeTree(control.Controls[i]);
            control.ResumeLayout(false);
        }

        private static bool HasInternalChildren(Control control)
        {
            return control is NumericUpDown || control is ComboBox || control is TextBoxBase ||
                control is ListView || control is DataGridView || control is ButtonBase || control is Label;
        }

        private static void ScaleTree(Control control, float scale)
        {
            TableLayoutPanel table = control as TableLayoutPanel;
            if (table != null)
            {
                for (int i = 0; i < table.ColumnStyles.Count; i++)
                {
                    ColumnStyle column = table.ColumnStyles[i];
                    if (column.SizeType == SizeType.Absolute)
                        column.Width *= scale;
                }
                for (int i = 0; i < table.RowStyles.Count; i++)
                {
                    RowStyle row = table.RowStyles[i];
                    if (row.SizeType == SizeType.Absolute)
                        row.Height *= scale;
                }
            }

            control.Padding = ScalePadding(control.Padding, scale);
            Form form = control as Form;
            if (form != null)
            {
                form.ClientSize = ScaleSize(form.ClientSize, scale);
                if (!form.MinimumSize.IsEmpty)
                    form.MinimumSize = ScaleSize(form.MinimumSize, scale);
                if (!form.MaximumSize.IsEmpty)
                    form.MaximumSize = ScaleSize(form.MaximumSize, scale);
            }
            else
            {
                control.Margin = ScalePadding(control.Margin, scale);
                if (!control.MinimumSize.IsEmpty)
                    control.MinimumSize = ScaleSize(control.MinimumSize, scale);
                if (!control.MaximumSize.IsEmpty)
                    control.MaximumSize = ScaleSize(control.MaximumSize, scale);
                ScaleControlBounds(control, scale);
                ScaleSpecialMetrics(control, scale);
            }

            if (!HasInternalChildren(control))
            {
                for (int i = 0; i < control.Controls.Count; i++)
                    ScaleTree(control.Controls[i], scale);
            }
        }

        private static void ScaleControlBounds(Control control, float scale)
        {
            if (control is TabPage || control.Dock == DockStyle.Fill)
                return;
            if (control.Dock == DockStyle.Top || control.Dock == DockStyle.Bottom)
            {
                control.Height = ScaleInt(control.Height, scale);
                return;
            }
            if (control.Dock == DockStyle.Left || control.Dock == DockStyle.Right)
            {
                control.Width = ScaleInt(control.Width, scale);
                return;
            }
            if (control.AutoSize)
            {
                control.Location = new Point(ScaleInt(control.Left, scale), ScaleInt(control.Top, scale));
                TextBoxBase text = control as TextBoxBase;
                if (text != null)
                    text.Width = ScaleInt(text.Width, scale);
                return;
            }
            control.Bounds = new Rectangle(
                ScaleInt(control.Left, scale),
                ScaleInt(control.Top, scale),
                ScaleInt(control.Width, scale),
                ScaleInt(control.Height, scale));
        }

        private static void ScaleSpecialMetrics(Control control, float scale)
        {
            ListView list = control as ListView;
            if (list != null)
            {
                for (int i = 0; i < list.Columns.Count; i++)
                    list.Columns[i].Width = ScaleInt(list.Columns[i].Width, scale);
                return;
            }
            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                if (grid.ColumnHeadersHeight > 0 &&
                    grid.ColumnHeadersHeightSizeMode != DataGridViewColumnHeadersHeightSizeMode.AutoSize)
                    grid.ColumnHeadersHeight = ScaleInt(grid.ColumnHeadersHeight, scale);
                if (grid.AutoSizeColumnsMode == DataGridViewAutoSizeColumnsMode.None)
                {
                    for (int i = 0; i < grid.Columns.Count; i++)
                    {
                        DataGridViewColumn column = grid.Columns[i];
                        if (column.Width > 0)
                            column.Width = ScaleInt(column.Width, scale);
                    }
                }
            }
        }
    }

    internal sealed class CharacterFields
    {
        public NumericUpDown Level;
        public NumericUpDown Hp;
        public NumericUpDown HpMax;
        public NumericUpDown Sp;
        public NumericUpDown SpMax;
        public NumericUpDown Exp;
    }

    internal enum UnsavedChangesDecision
    {
        Cancel,
        Discard,
        Save
    }

    internal sealed class MainForm : Form
    {
        private const string AppVersion = "1.2.2";

        private sealed class PreparedLoadout
        {
            public int CharacterIndex;
            public int[] Stats;
            public BestLoadout Loadout;
        }

        private TextBox txtGameDir;
        private ComboBox cmbSave;
        private TabControl tabs;
        private Label lblSaveState;
        private Label lblRunState;
        private Button btnApply;
        private Button btnUndo;
        private Button btnReload;
        private Button btnBrowse;
        private Timer processTimer;

        private NumericUpDown numMoney;
        private NumericUpDown numMoney2;
        private NumericUpDown numItem1;
        private NumericUpDown numItem2;
        private NumericUpDown numItem3;

        private readonly CharacterFields[] characters = new CharacterFields[5];
        private NumericUpDown numVarIndex;
        private NumericUpDown numVarValue;
        private Label lblVarCurrent;
        private TextBox txtFindValue;
        private ListBox lstFindResults;
        private DataGridView gridVars;
        private DataGridView gridCombat;

        private CheckBox chkMoneySync;
        private CheckBox chkAutoBattle;
        private CheckBox chkSkipEncounters;
        private CheckBox chkDebugMenu;
        private ComboBox cmbLevelChar;
        private NumericUpDown numLevelTarget;
        private Label lblLevelSummary;
        private ListView lvBackups;
        private TextBox txtBackupNote;
        private Button btnSaveNote;
        private Button btnSnapshotNow;
        private Button btnRestoreSnapshot;
        private ComboBox cmbEquipChar;
        private ComboBox cmbWeapon;
        private ComboBox cmbArmor;
        private ComboBox cmbItem;
        private readonly ComboBox[] storyCombos = new ComboBox[StoryItemCatalog.Fields.Length];
        private NumericUpDown numReturnWood;
        private ToolTip storyToolTip;
        private Label lblStoryStage;
        private Label lblProgress;
        private Label lblCheckSummary;
        private ListView lvIssues;
        private Button btnFixAll;
        private bool syncingMoney;
        private bool populating;
        private bool updatingBackupSelection;
        private bool updatingEquipControls;
        private bool updatingStoryControls;

        private SaveFile save;
        private byte[] loadedBytes;
        private string currentPath;
        private bool scanning;
        private string startupGameDir = String.Empty;
        private int startupTab;
        private UnsavedChangesDecision? testUnsavedDecision;
        private Func<bool> testSaveForUnsavedPrompt;

        public MainForm()
        {
            SuspendLayout();
            DpiLayout.PrepareForm(this);
            BuildUi();
            ResumeLayout(false);
            PerformLayout();
            Load += delegate { DpiLayout.ApplyToForm(this); };
            Load += MainForm_Load;
            FormClosing += MainForm_FormClosing;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyDpiColumnLayout();
        }

        private void ApplyDpiColumnLayout()
        {
            ResizeIssueColumns();
            ResizeBackupColumns();
        }

        private void BuildUi()
        {
            Text = "兰斯2 存档修改器 " + AppVersion;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(860, 650);
            MinimumSize = new Size(780, 560);
            Font = new Font("Microsoft YaHei UI", 9F);

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 3;
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 106F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            Controls.Add(shell);

            TableLayoutPanel top = new TableLayoutPanel();
            top.Dock = DockStyle.Fill;
            top.Margin = new Padding(0);
            top.Padding = new Padding(10, 8, 20, 1);
            top.ColumnCount = 3;
            top.RowCount = 3;
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            top.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            shell.Controls.Add(top, 0, 0);

            Label gameLabel = new Label();
            gameLabel.Text = "游戏目录";
            gameLabel.AutoSize = false;
            gameLabel.Dock = DockStyle.Fill;
            gameLabel.TextAlign = ContentAlignment.MiddleLeft;
            gameLabel.Margin = new Padding(0, 3, 0, 3);
            top.Controls.Add(gameLabel, 0, 0);

            txtGameDir = new TextBox();
            txtGameDir.Dock = DockStyle.Fill;
            txtGameDir.Margin = new Padding(0, 4, 10, 4);
            top.Controls.Add(txtGameDir, 1, 0);

            btnBrowse = new Button();
            btnBrowse.Text = "浏览...";
            btnBrowse.Dock = DockStyle.Fill;
            btnBrowse.Margin = new Padding(0, 2, 0, 3);
            btnBrowse.Click += Browse_Click;
            top.Controls.Add(btnBrowse, 2, 0);

            Label saveLabel = new Label();
            saveLabel.Text = "存档槽";
            saveLabel.AutoSize = false;
            saveLabel.Dock = DockStyle.Fill;
            saveLabel.TextAlign = ContentAlignment.MiddleLeft;
            saveLabel.Margin = new Padding(0, 3, 0, 3);
            top.Controls.Add(saveLabel, 0, 1);

            cmbSave = new ComboBox();
            cmbSave.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSave.Dock = DockStyle.Fill;
            cmbSave.Margin = new Padding(0, 6, 10, 6);
            cmbSave.SelectedIndexChanged += SaveSlot_Changed;
            top.Controls.Add(cmbSave, 1, 1);

            btnReload = new Button();
            btnReload.Text = "重新读取";
            btnReload.Dock = DockStyle.Fill;
            btnReload.Margin = new Padding(0, 3, 0, 6);
            btnReload.Click += Reload_Click;
            top.Controls.Add(btnReload, 2, 1);

            TableLayoutPanel statusRow = new TableLayoutPanel();
            statusRow.Dock = DockStyle.Fill;
            statusRow.Margin = new Padding(0);
            statusRow.ColumnCount = 2;
            statusRow.RowCount = 1;
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            top.Controls.Add(statusRow, 0, 2);
            top.SetColumnSpan(statusRow, 3);

            lblSaveState = new Label();
            lblSaveState.Text = "尚未读取存档";
            lblSaveState.AutoSize = false;
            lblSaveState.Dock = DockStyle.Fill;
            lblSaveState.TextAlign = ContentAlignment.MiddleLeft;
            lblSaveState.Margin = new Padding(0, 4, 10, 2);
            statusRow.Controls.Add(lblSaveState, 0, 0);

            lblRunState = new Label();
            lblRunState.Text = "";
            lblRunState.AutoSize = false;
            lblRunState.Dock = DockStyle.Fill;
            lblRunState.TextAlign = ContentAlignment.MiddleLeft;
            lblRunState.Margin = new Padding(20, 4, 0, 2);
            statusRow.Controls.Add(lblRunState, 1, 0);

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            shell.Controls.Add(tabs, 0, 1);

            TabPage common = new TabPage("常用");
            tabs.TabPages.Add(common);
            BuildCommonTab(common);

            TabPage charactersTab = new TabPage("角色");
            tabs.TabPages.Add(charactersTab);
            BuildCharacterTab(charactersTab);

            TabPage combatTab = new TabPage("装备与属性");
            tabs.TabPages.Add(combatTab);
            BuildCombatTab(combatTab);

            TabPage storyTab = new TabPage("剧情物品");
            tabs.TabPages.Add(storyTab);
            BuildStoryTab(storyTab);

            TabPage checkupTab = new TabPage("体检与进度");
            tabs.TabPages.Add(checkupTab);
            BuildCheckupTab(checkupTab);

            TabPage advanced = new TabPage("高级变量");
            tabs.TabPages.Add(advanced);
            BuildAdvancedTab(advanced);

            TabPage historyTab = new TabPage("备份与恢复");
            tabs.TabPages.Add(historyTab);
            BuildHistoryTab(historyTab);
            tabs.SelectedIndexChanged += delegate { RefreshProgressAndCheckup(); };

            TableLayoutPanel bottom = new TableLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.Padding = new Padding(10, 8, 10, 8);
            bottom.Margin = new Padding(0);
            bottom.ColumnCount = 4;
            bottom.RowCount = 1;
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115F));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 5F));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            shell.Controls.Add(bottom, 0, 2);

            Label warning = new Label();
            warning.Text = "写入前请关闭游戏；程序会自动生成 .bak 与历史快照。";
            warning.AutoSize = false;
            warning.Dock = DockStyle.Fill;
            warning.TextAlign = ContentAlignment.MiddleLeft;
            warning.Margin = new Padding(0, 4, 10, 4);
            bottom.Controls.Add(warning, 0, 0);

            btnUndo = new Button();
            btnUndo.Text = "撤销上次备份";
            btnUndo.Dock = DockStyle.Fill;
            btnUndo.Margin = new Padding(0, 4, 0, 4);
            btnUndo.Click += Undo_Click;
            bottom.Controls.Add(btnUndo, 1, 0);

            btnApply = new Button();
            btnApply.Text = "应用并保存";
            btnApply.Dock = DockStyle.Fill;
            btnApply.Margin = new Padding(0, 4, 0, 4);
            btnApply.Click += Apply_Click;
            bottom.Controls.Add(btnApply, 3, 0);

            processTimer = new Timer();
            processTimer.Interval = 1500;
            processTimer.Tick += ProcessTimer_Tick;
            processTimer.Start();
        }

        private void BuildCommonTab(TabPage page)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 2;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 180F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 130F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(root);

            GroupBox moneyBox = new GroupBox();
            moneyBox.Text = "金钱";
            moneyBox.Dock = DockStyle.Fill;
            root.Controls.Add(moneyBox, 0, 0);
            BuildMoneyBox(moneyBox);

            GroupBox itemBox = new GroupBox();
            itemBox.Text = "消耗品";
            itemBox.Dock = DockStyle.Fill;
            root.Controls.Add(itemBox, 1, 0);
            BuildItemBox(itemBox);

            GroupBox quickBox = new GroupBox();
            quickBox.Text = "一键操作";
            quickBox.Dock = DockStyle.Fill;
            root.SetColumnSpan(quickBox, 2);
            root.Controls.Add(quickBox, 0, 1);
            BuildQuickBox(quickBox);

            GroupBox comfortBox = new GroupBox();
            comfortBox.Text = "省时开关（原版隐藏设置）";
            comfortBox.Dock = DockStyle.Fill;
            root.SetColumnSpan(comfortBox, 2);
            root.Controls.Add(comfortBox, 0, 2);
            BuildComfortBox(comfortBox);
        }

        private void BuildComfortBox(GroupBox box)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10, 6, 10, 4);
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            box.Controls.Add(layout);

            FlowLayoutPanel row = new FlowLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.Margin = new Padding(0);
            row.WrapContents = false;
            row.Padding = new Padding(0);
            layout.Controls.Add(row, 0, 0);

            chkAutoBattle = new CheckBox();
            chkAutoBattle.Text = "自动战斗";
            chkAutoBattle.AutoSize = true;
            chkAutoBattle.Margin = new Padding(3, 6, 18, 3);
            row.Controls.Add(chkAutoBattle);

            chkSkipEncounters = new CheckBox();
            chkSkipEncounters.Text = "关闭随机杂兵战";
            chkSkipEncounters.AutoSize = true;
            chkSkipEncounters.Margin = new Padding(3, 6, 18, 3);
            row.Controls.Add(chkSkipEncounters);

            chkDebugMenu = new CheckBox();
            chkDebugMenu.Text = "显示原版调试菜单";
            chkDebugMenu.AutoSize = true;
            chkDebugMenu.Margin = new Padding(3, 6, 18, 3);
            row.Controls.Add(chkDebugMenu);

            Button all = MakeActionButton("一键开启省时模式");
            all.Width = 150;
            all.Height = 28;
            all.Margin = new Padding(3, 2, 3, 2);
            all.Click += delegate
            {
                chkAutoBattle.Checked = true;
                chkSkipEncounters.Checked = true;
                chkDebugMenu.Checked = true;
                SetState("已勾选全部省时开关，点击“应用并保存”写入存档。");
            };
            row.Controls.Add(all);

            Label note = new Label();
            note.Dock = DockStyle.Fill;
            note.AutoSize = false;
            note.Text = "对应 VAR195 / VAR196 / VAR187：自动战斗；迷宫移动不再触发随机杂兵战（主动“寻找怪物”仍可战斗）；营地/设置出现原版「デバッグ」与「雑魚処理」项，可在游戏内改回。";
            layout.Controls.Add(note, 0, 1);
        }

        private void BuildMoneyBox(GroupBox box)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10, 6, 10, 4);
            layout.ColumnCount = 2;
            layout.RowCount = 4;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            box.Controls.Add(layout);

            layout.Controls.Add(MakeLabel("钱包 A · VAR94"), 0, 0);
            numMoney = MakeNumber();
            numMoney.Margin = new Padding(3, 2, 8, 2);
            layout.Controls.Add(numMoney, 1, 0);

            layout.Controls.Add(MakeLabel("钱包 B · VAR198"), 0, 1);
            numMoney2 = MakeNumber();
            numMoney2.Margin = new Padding(3, 2, 8, 2);
            layout.Controls.Add(numMoney2, 1, 1);

            chkMoneySync = new CheckBox();
            chkMoneySync.Text = "两栏同步（改一栏时另一栏跟随）";
            chkMoneySync.AutoSize = true;
            chkMoneySync.Margin = new Padding(3, 3, 3, 2);
            chkMoneySync.CheckedChanged += delegate
            {
                if (chkMoneySync.Checked)
                    SyncMoney(numMoney, numMoney2);
            };
            layout.SetColumnSpan(chkMoneySync, 2);
            layout.Controls.Add(chkMoneySync, 0, 2);

            Label note = new Label();
            note.Dock = DockStyle.Fill;
            note.AutoSize = false;
            note.Text = "A、B 为分章节使用的两个钱袋（STAGE6 才合并），不确定就两栏同步；上限 65535。";
            note.Margin = new Padding(3, 2, 3, 2);
            layout.SetColumnSpan(note, 2);
            layout.Controls.Add(note, 0, 3);

            numMoney.ValueChanged += delegate { SyncMoney(numMoney, numMoney2); };
            numMoney2.ValueChanged += delegate { SyncMoney(numMoney2, numMoney); };
        }

        private void SyncMoney(NumericUpDown source, NumericUpDown target)
        {
            if (syncingMoney || chkMoneySync == null || !chkMoneySync.Checked)
                return;
            syncingMoney = true;
            try
            {
                SetNum(target, (int)source.Value);
            }
            finally
            {
                syncingMoney = false;
            }
        }

        private void BuildItemBox(GroupBox box)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(12);
            layout.ColumnCount = 2;
            layout.RowCount = 4;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 172F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            box.Controls.Add(layout);

            string[] labels = { "世色癌 VAR95（+10HP）", "おかし VAR241（回满HP）", "元気の薬 VAR243（回满HP）" };
            NumericUpDown[] fields = new NumericUpDown[3];
            for (int i = 0; i < 3; i++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
                layout.Controls.Add(MakeLabel(labels[i]), 0, i);
                fields[i] = MakeNumber();
                layout.Controls.Add(fields[i], 1, i);
            }
            numItem1 = fields[0];
            numItem2 = fields[1];
            numItem3 = fields[2];

            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Label note = new Label();
            note.Dock = DockStyle.Fill;
            note.AutoSize = false;
            note.Margin = new Padding(3, 2, 3, 2);
            note.Text = "世色癌：+10HP；おかし：D 章回满HP；元気の薬：Y 章回满HP。";
            layout.SetColumnSpan(note, 2);
            layout.Controls.Add(note, 0, 3);
        }

        private void BuildQuickBox(GroupBox box)
        {
            FlowLayoutPanel layout = new FlowLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Margin = new Padding(0);
            layout.Padding = new Padding(12);
            layout.WrapContents = true;
            box.Controls.Add(layout);

            Button money = MakeActionButton("金钱设为 60000");
            money.Click += delegate
            {
                SetNum(numMoney, 60000);
                SetNum(numMoney2, 60000);
                SetState("已填入 60000，点击“应用并保存”写入存档。");
            };
            layout.Controls.Add(money);

            Button hp = MakeActionButton("全员 HP/SP 回满");
            hp.Click += delegate
            {
                for (int i = 0; i < characters.Length; i++)
                {
                    int hpMax = (int)characters[i].HpMax.Value;
                    int spMax = (int)characters[i].SpMax.Value;
                    SetNum(characters[i].Hp, hpMax);
                    SetNum(characters[i].Sp, spMax);
                }
                SetState("已把当前 HP/SP 填成各自上限，点击“应用并保存”写入存档。");
            };
            layout.Controls.Add(hp);

            Button items = MakeActionButton("消耗品各 99");
            items.Click += delegate
            {
                SetNum(numItem1, 99);
                SetNum(numItem2, 99);
                SetNum(numItem3, 99);
                SetState("已把三个消耗品槽位填成 99，点击“应用并保存”写入存档。");
            };
            layout.Controls.Add(items);
        }

        private void BuildCharacterTab(TabPage page)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(10, 8, 10, 8);
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 108F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(root);

            GroupBox levelBox = new GroupBox();
            levelBox.Text = "按原版规则升级（需求 =(等级−9)×100；每级 HP/SP 上限 +5、六维各 +1）";
            levelBox.Dock = DockStyle.Fill;
            root.Controls.Add(levelBox, 0, 0);
            BuildLevelHelperBox(levelBox);

            GroupBox box = new GroupBox();
            box.Text = "角色属性（16 位变量，写入前请确认游戏已关闭）";
            box.Dock = DockStyle.Fill;
            box.Padding = new Padding(12);
            root.Controls.Add(box, 0, 1);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 7;
            layout.RowCount = 7;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
            for (int i = 0; i < 7; i++)
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            box.Controls.Add(layout);

            string[] headers = { "角色", "等级", "当前HP", "HP上限", "当前SP", "SP上限", "经验值" };
            for (int i = 0; i < headers.Length; i++)
                layout.Controls.Add(MakeHeader(headers[i]), i, 0);

            for (int r = 0; r < GameVars.Characters.Length; r++)
            {
                CharacterDef def = GameVars.Characters[r];
                layout.Controls.Add(MakeLabel(def.Name), 0, r + 1);

                CharacterFields fields = new CharacterFields();
                fields.Level = MakeNumber();
                fields.Hp = MakeNumber();
                fields.HpMax = MakeNumber();
                fields.Sp = MakeNumber();
                fields.SpMax = MakeNumber();
                fields.Exp = MakeNumber();
                characters[r] = fields;
                fields.Level.ValueChanged += LevelValueChanged;
                fields.Exp.ValueChanged += LevelValueChanged;

                layout.Controls.Add(fields.Level, 1, r + 1);
                layout.Controls.Add(fields.Hp, 2, r + 1);
                layout.Controls.Add(fields.HpMax, 3, r + 1);
                layout.Controls.Add(fields.Sp, 4, r + 1);
                layout.Controls.Add(fields.SpMax, 5, r + 1);
                layout.Controls.Add(fields.Exp, 6, r + 1);
            }

            Label note = new Label();
            note.Text = "提示：直接改等级不会自动补成长，建议用上方升级助手；当前 HP/SP 不能大于各自上限。";
            note.AutoSize = true;
            layout.SetColumnSpan(note, 7);
            layout.Controls.Add(note, 0, 6);
        }

        private void BuildLevelHelperBox(GroupBox box)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10, 5, 10, 3);
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            box.Controls.Add(layout);

            FlowLayoutPanel row = new FlowLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.Margin = new Padding(0);
            row.WrapContents = false;
            row.Padding = new Padding(0);
            layout.Controls.Add(row, 0, 0);

            Label charLabel = MakeLabel("角色");
            charLabel.Margin = new Padding(3, 7, 3, 3);
            row.Controls.Add(charLabel);

            cmbLevelChar = new ComboBox();
            cmbLevelChar.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLevelChar.Width = 96;
            cmbLevelChar.Margin = new Padding(3, 4, 12, 3);
            for (int i = 0; i < GameVars.Characters.Length; i++)
                cmbLevelChar.Items.Add(GameVars.Characters[i].Name);
            cmbLevelChar.SelectedIndexChanged += LevelChar_Changed;
            row.Controls.Add(cmbLevelChar);

            Button one = MakeActionButton("升一级（扣经验）");
            one.Width = 126;
            one.Height = 27;
            one.Margin = new Padding(3, 2, 8, 2);
            one.Click += LevelOne_Click;
            row.Controls.Add(one);

            Label targetLabel = MakeLabel("直升到 Lv");
            targetLabel.Margin = new Padding(3, 7, 3, 3);
            row.Controls.Add(targetLabel);

            numLevelTarget = MakeNumber();
            numLevelTarget.Width = 58;
            numLevelTarget.Margin = new Padding(3, 4, 6, 3);
            row.Controls.Add(numLevelTarget);

            Button jump = MakeActionButton("直升并清零经验");
            jump.Width = 122;
            jump.Height = 27;
            jump.Margin = new Padding(3, 2, 8, 2);
            jump.Click += LevelJump_Click;
            row.Controls.Add(jump);

            Button fill = MakeActionButton("补足下一级经验");
            fill.Width = 118;
            fill.Height = 27;
            fill.Margin = new Padding(3, 2, 3, 2);
            fill.Click += LevelFillExp_Click;
            row.Controls.Add(fill);

            lblLevelSummary = new Label();
            lblLevelSummary.Dock = DockStyle.Fill;
            lblLevelSummary.AutoSize = false;
            lblLevelSummary.TextAlign = ContentAlignment.MiddleLeft;
            lblLevelSummary.Text = "";
            layout.Controls.Add(lblLevelSummary, 0, 1);
        }

        private void LevelChar_Changed(object sender, EventArgs e)
        {
            if (populating || cmbLevelChar == null || cmbLevelChar.SelectedIndex < 0)
                return;
            SetLevelTargetDefault();
            UpdateLevelHelper();
        }

        private void LevelValueChanged(object sender, EventArgs e)
        {
            if (!populating)
                UpdateLevelHelper();
        }

        private void SetLevelTargetDefault()
        {
            if (cmbLevelChar == null || cmbLevelChar.SelectedIndex < 0 || numLevelTarget == null)
                return;
            int i = cmbLevelChar.SelectedIndex;
            if (i >= characters.Length || characters[i] == null)
                return;
            int level = (int)characters[i].Level.Value;
            SetNum(numLevelTarget, level < 65535 ? level + 1 : 65535);
        }

        private GrowthState ReadGrowthState(int index)
        {
            CharacterFields fields = characters[index];
            DataGridViewRow row = gridCombat.Rows[index];
            GrowthState state = new GrowthState();
            state.Level = (int)fields.Level.Value;
            state.Exp = (int)fields.Exp.Value;
            state.HpMax = (int)fields.HpMax.Value;
            state.SpMax = (int)fields.SpMax.Value;
            state.Attack = GridInt(row, 1);
            state.Evade = GridInt(row, 2);
            state.Damage = GridInt(row, 3);
            state.Endurance = GridInt(row, 4);
            state.Knowledge = GridInt(row, 5);
            state.Luck = GridInt(row, 6);
            return state;
        }

        private void WriteGrowthState(int index, GrowthState state)
        {
            CharacterFields fields = characters[index];
            SetNum(fields.Level, state.Level);
            SetNum(fields.Exp, state.Exp);
            SetNum(fields.HpMax, state.HpMax);
            SetNum(fields.SpMax, state.SpMax);
            DataGridViewRow row = gridCombat.Rows[index];
            updatingEquipControls = true;
            try
            {
                row.Cells[1].Value = state.Attack;
                row.Cells[2].Value = state.Evade;
                row.Cells[3].Value = state.Damage;
                row.Cells[4].Value = state.Endurance;
                row.Cells[5].Value = state.Knowledge;
                row.Cells[6].Value = state.Luck;
            }
            finally
            {
                updatingEquipControls = false;
            }
        }

        private void UpdateLevelHelper()
        {
            if (cmbLevelChar == null || lblLevelSummary == null || cmbLevelChar.SelectedIndex < 0)
                return;
            int i = cmbLevelChar.SelectedIndex;
            if (i >= characters.Length || characters[i] == null || gridCombat == null || gridCombat.Rows.Count <= i)
                return;
            try
            {
                GrowthState state = ReadGrowthState(i);
                long cost = GrowthRules.LevelUpCost(state.Level);
                string status;
                if (cost <= 0)
                    status = "下一级无需经验";
                else if (cost > GrowthRules.MaxStat)
                    status = "下一级所需经验超过上限 65535，无法用经验升级";
                else if (state.Exp >= cost)
                    status = "下一级需 " + cost + " 经验（已足够）";
                else
                    status = "下一级需 " + cost + " 经验（还差 " + (cost - state.Exp) + "）";
                int can = GrowthRules.AvailableLevelUps(state);
                int maxTarget = GrowthRules.MaxTargetLevel(state);
                lblLevelSummary.Text = String.Format(
                    "{0}：Lv {1}，经验 {2}；{3}；按经验可升 {4} 级，最高直升 Lv {5}。",
                    GameVars.Characters[i].Name, state.Level, state.Exp, status, can, maxTarget);
            }
            catch
            {
                lblLevelSummary.Text = "请先确认该角色的等级、经验与六维都为 0–65535 的整数。";
            }
        }

        private void LevelOne_Click(object sender, EventArgs e)
        {
            if (cmbLevelChar.SelectedIndex < 0)
                return;
            int i = cmbLevelChar.SelectedIndex;
            try
            {
                GrowthState before = ReadGrowthState(i);
                GrowthState after = GrowthRules.NaturalLevelUp(before);
                WriteGrowthState(i, after);
                SetLevelTargetDefault();
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                SetState(GameVars.Characters[i].Name + "：已预填升一级到 Lv " + after.Level + "（已扣经验，上限与六维按规则补齐，当前 HP/SP 不变），点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "升级失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LevelJump_Click(object sender, EventArgs e)
        {
            if (cmbLevelChar.SelectedIndex < 0)
                return;
            int i = cmbLevelChar.SelectedIndex;
            try
            {
                GrowthState before = ReadGrowthState(i);
                int target = (int)numLevelTarget.Value;
                GrowthState after = GrowthRules.JumpToLevel(before, target);
                WriteGrowthState(i, after);
                SetLevelTargetDefault();
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                SetState(GameVars.Characters[i].Name + "：已预填直升 Lv " + after.Level + "（每级成长已补齐，经验清零，当前 HP/SP 不变），点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "直升失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LevelFillExp_Click(object sender, EventArgs e)
        {
            if (cmbLevelChar.SelectedIndex < 0)
                return;
            int i = cmbLevelChar.SelectedIndex;
            try
            {
                GrowthState before = ReadGrowthState(i);
                GrowthState after = GrowthRules.FillExpForNext(before);
                if (after.Exp == before.Exp)
                {
                    MessageBox.Show(this, "当前经验已经足够升下一级，可直接点击“升一级（扣经验）”。", "经验已足够", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                WriteGrowthState(i, after);
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                SetState(GameVars.Characters[i].Name + "：已把经验补到 " + after.Exp + "（刚好够升下一级，等级不变），点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "补足经验失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BuildCombatTab(TabPage page)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(10, 8, 10, 8);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(root);

            GroupBox equipBox = new GroupBox();
            equipBox.Text = "按名称配装（选择后自动同步联动数值，仍需“应用并保存”）";
            equipBox.Dock = DockStyle.Fill;
            root.Controls.Add(equipBox, 0, 0);
            BuildEquipBox(equipBox);

            Label note = new Label();
            note.Dock = DockStyle.Fill;
            note.AutoSize = false;
            note.Text = "下方表格为原始 16 位数值，可直接编辑。“一键最强配装”为输出向（饰品选破壊のマウス），会用到圣剣/聖鎧等后期装备，可能影响剧情体验；Maria 的チューリップ１需先在“剧情物品”页确认修复标志为 1 才能攻击。";
            root.Controls.Add(note, 0, 1);

            gridCombat = new DataGridView();
            gridCombat.Dock = DockStyle.Fill;
            gridCombat.AllowUserToAddRows = false;
            gridCombat.AllowUserToDeleteRows = false;
            gridCombat.RowHeadersVisible = false;
            gridCombat.MultiSelect = false;
            gridCombat.SelectionMode = DataGridViewSelectionMode.CellSelect;
            gridCombat.EditMode = DataGridViewEditMode.EditOnEnter;
            gridCombat.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            gridCombat.ScrollBars = ScrollBars.Both;

            AddCombatColumn("角色", 90, true);
            AddCombatColumn("命中", 58, false);
            AddCombatColumn("回避", 58, false);
            AddCombatColumn("破坏", 58, false);
            AddCombatColumn("耐久", 58, false);
            AddCombatColumn("知识", 58, false);
            AddCombatColumn("好运", 58, false);
            AddCombatColumn("武器", 58, false);
            AddCombatColumn("武器破坏", 76, false);
            AddCombatColumn("武器SP", 64, false);
            AddCombatColumn("防具", 58, false);
            AddCombatColumn("防御", 58, false);
            AddCombatColumn("道具", 58, false);
            gridCombat.CellValueChanged += CombatGrid_CellValueChanged;
            root.Controls.Add(gridCombat, 0, 2);
        }

        private void BuildEquipBox(GroupBox box)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(8, 4, 8, 4);
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            box.Controls.Add(layout);

            FlowLayoutPanel row1 = new FlowLayoutPanel();
            row1.Dock = DockStyle.Fill;
            row1.Margin = new Padding(0);
            row1.WrapContents = false;
            row1.Padding = new Padding(0);
            layout.Controls.Add(row1, 0, 0);

            Label charLabel = MakeLabel("角色");
            charLabel.Margin = new Padding(3, 7, 3, 3);
            row1.Controls.Add(charLabel);

            cmbEquipChar = new ComboBox();
            cmbEquipChar.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbEquipChar.Width = 96;
            cmbEquipChar.Margin = new Padding(3, 4, 10, 3);
            for (int i = 0; i < GameVars.Characters.Length; i++)
                cmbEquipChar.Items.Add(GameVars.Characters[i].Name);
            cmbEquipChar.SelectedIndexChanged += EquipChar_Changed;
            row1.Controls.Add(cmbEquipChar);

            Label weaponLabel = MakeLabel("武器");
            weaponLabel.Margin = new Padding(3, 7, 3, 3);
            row1.Controls.Add(weaponLabel);

            cmbWeapon = new ComboBox();
            cmbWeapon.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbWeapon.Width = 252;
            cmbWeapon.DropDownWidth = 390;
            cmbWeapon.Margin = new Padding(3, 4, 10, 3);
            cmbWeapon.SelectedIndexChanged += EquipWeapon_Changed;
            row1.Controls.Add(cmbWeapon);

            Label armorLabel = MakeLabel("防具");
            armorLabel.Margin = new Padding(3, 7, 3, 3);
            row1.Controls.Add(armorLabel);

            cmbArmor = new ComboBox();
            cmbArmor.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbArmor.Width = 196;
            cmbArmor.DropDownWidth = 360;
            cmbArmor.Margin = new Padding(3, 4, 3, 3);
            cmbArmor.SelectedIndexChanged += EquipArmor_Changed;
            row1.Controls.Add(cmbArmor);

            FlowLayoutPanel row2 = new FlowLayoutPanel();
            row2.Dock = DockStyle.Fill;
            row2.Margin = new Padding(0);
            row2.WrapContents = false;
            row2.Padding = new Padding(0);
            layout.Controls.Add(row2, 0, 1);

            Label itemLabel = MakeLabel("饰品");
            itemLabel.Margin = new Padding(3, 7, 3, 3);
            row2.Controls.Add(itemLabel);

            cmbItem = new ComboBox();
            cmbItem.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbItem.Width = 252;
            cmbItem.DropDownWidth = 340;
            cmbItem.Margin = new Padding(3, 4, 10, 3);
            cmbItem.SelectedIndexChanged += EquipItem_Changed;
            row2.Controls.Add(cmbItem);

            Button bestOne = MakeActionButton("当前角色最强配装");
            bestOne.Width = 142;
            bestOne.Height = 27;
            bestOne.Margin = new Padding(3, 2, 8, 2);
            bestOne.Click += BestLoadoutOne_Click;
            row2.Controls.Add(bestOne);

            Button bestAll = MakeActionButton("全员最强配装");
            bestAll.Width = 118;
            bestAll.Height = 27;
            bestAll.Margin = new Padding(3, 2, 3, 2);
            bestAll.Click += BestLoadoutAll_Click;
            row2.Controls.Add(bestAll);
        }

        private void EquipChar_Changed(object sender, EventArgs e)
        {
            if (populating || updatingEquipControls)
                return;
            PopulateEquipControls();
        }

        private void EquipWeapon_Changed(object sender, EventArgs e)
        {
            if (populating || updatingEquipControls)
                return;
            int index = cmbEquipChar.SelectedIndex;
            EquipmentChoice choice = cmbWeapon.SelectedItem as EquipmentChoice;
            if (index < 0 || choice == null)
                return;
            WeaponDef weapon = EquipmentCatalog.FindWeapon(index, choice.Id);
            if (weapon == null)
                return;
            try
            {
                updatingEquipControls = true;
                try
                {
                    DataGridViewRow row = gridCombat.Rows[index];
                    row.Cells[7].Value = weapon.Id;
                    row.Cells[8].Value = weapon.Damage;
                    row.Cells[9].Value = weapon.Stamina;
                }
                finally
                {
                    updatingEquipControls = false;
                }
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                SetState(GameVars.Characters[index].Name + "：已选武器 " + weapon.Name + "（联动值已同步到界面），点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "装备选择失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EquipArmor_Changed(object sender, EventArgs e)
        {
            if (populating || updatingEquipControls)
                return;
            int index = cmbEquipChar.SelectedIndex;
            EquipmentChoice choice = cmbArmor.SelectedItem as EquipmentChoice;
            if (index < 0 || choice == null)
                return;
            ArmorDef armor = EquipmentCatalog.FindArmor(index, choice.Id);
            if (armor == null)
                return;
            try
            {
                updatingEquipControls = true;
                try
                {
                    DataGridViewRow row = gridCombat.Rows[index];
                    row.Cells[10].Value = armor.Id;
                    row.Cells[11].Value = armor.Defense;
                }
                finally
                {
                    updatingEquipControls = false;
                }
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                SetState(GameVars.Characters[index].Name + "：已选防具 " + armor.Name + "（防御已同步到界面），点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "装备选择失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EquipItem_Changed(object sender, EventArgs e)
        {
            if (populating || updatingEquipControls)
                return;
            int index = cmbEquipChar.SelectedIndex;
            EquipmentChoice choice = cmbItem.SelectedItem as EquipmentChoice;
            if (index < 0 || choice == null)
                return;
            try
            {
                updatingEquipControls = true;
                try
                {
                    ApplyItemChangeCore(index, choice.Id);
                }
                finally
                {
                    updatingEquipControls = false;
                }
                ItemDef newItem = EquipmentCatalog.FindItem(choice.Id);
                if (newItem == null)
                    throw new InvalidOperationException("目标饰品不在已确认目录中。");
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                SetState(GameVars.Characters[index].Name + "：已选饰品 " + newItem.Name + "（六维已按原版 ±2 规则调整），点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                PopulateEquipControls();
                MessageBox.Show(this, ex.Message, "饰品调整失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ApplyItemChangeCore(int index, int newItemId)
        {
            DataGridViewRow row = gridCombat.Rows[index];
            int oldItemId = GridInt(row, 12);
            if (oldItemId == newItemId)
                return;

            long[] stats = new long[EquipmentCatalog.StatCount];
            for (int s = 0; s < stats.Length; s++)
                stats[s] = GridInt(row, s + 1);
            string itemError;
            if (!EquipmentCatalog.TryApplyItemChange(
                oldItemId,
                newItemId,
                stats,
                out itemError))
            {
                throw new InvalidOperationException(
                    GameVars.Characters[index].Name + "：" + itemError);
            }
            for (int s = 0; s < stats.Length; s++)
            {
                if (stats[s] < 0 || stats[s] > GrowthRules.MaxStat)
                    throw new InvalidOperationException(
                        "饰品调整后的六维超出 0–65535 范围。");
            }

            for (int s = 0; s < stats.Length; s++)
                row.Cells[s + 1].Value = (int)stats[s];
            row.Cells[12].Value = newItemId;
        }

        private void BestLoadoutOne_Click(object sender, EventArgs e)
        {
            int index = cmbEquipChar.SelectedIndex;
            if (index < 0)
                return;
            try
            {
                updatingEquipControls = true;
                try
                {
                    ApplyBestLoadoutCore(index);
                }
                finally
                {
                    updatingEquipControls = false;
                }
                PopulateEquipControls();
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                string extra = index == 2 ? "（Maria 需在“剧情物品”页确认チューリップ修复标志为 1）" : String.Empty;
                SetState(GameVars.Characters[index].Name + "：已预填最强配装（输出向，含后期装备）" + extra + "，点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                PopulateEquipControls();
                MessageBox.Show(this, ex.Message, "配装失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BestLoadoutAll_Click(object sender, EventArgs e)
        {
            try
            {
                updatingEquipControls = true;
                try
                {
                    List<PreparedLoadout> prepared = PrepareBestLoadouts();
                    for (int i = 0; i < prepared.Count; i++)
                        WritePreparedLoadout(prepared[i]);
                }
                finally
                {
                    updatingEquipControls = false;
                }
                PopulateEquipControls();
                UpdateLevelHelper();
                RefreshProgressAndCheckup();
                SetState("已为全员预填最强配装（输出向，含圣剣/聖鎧等后期装备）。Maria 需确认“剧情物品”页的チューリップ修复标志为 1；点击“应用并保存”写入存档。");
            }
            catch (Exception ex)
            {
                PopulateEquipControls();
                MessageBox.Show(this, ex.Message, "配装失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private List<PreparedLoadout> PrepareBestLoadouts()
        {
            List<PreparedLoadout> prepared = new List<PreparedLoadout>();
            for (int index = 0; index < GameVars.Characters.Length; index++)
                prepared.Add(PrepareBestLoadout(index));
            return prepared;
        }

        private void ApplyBestLoadoutCore(int index)
        {
            WritePreparedLoadout(PrepareBestLoadout(index));
        }

        private PreparedLoadout PrepareBestLoadout(int index)
        {
            DataGridViewRow row = gridCombat.Rows[index];
            BestLoadout best = EquipmentCatalog.GetBestLoadout(index);
            int oldItemId = GridInt(row, 12);
            long[] stats = new long[EquipmentCatalog.StatCount];
            for (int s = 0; s < stats.Length; s++)
                stats[s] = GridInt(row, s + 1);
            string itemError;
            if (!EquipmentCatalog.TryApplyItemChange(
                oldItemId,
                best.ItemId,
                stats,
                out itemError))
            {
                throw new InvalidOperationException(
                    GameVars.Characters[index].Name + "：" + itemError);
            }
            for (int s = 0; s < stats.Length; s++)
            {
                if (stats[s] < 0 || stats[s] > GrowthRules.MaxStat)
                    throw new InvalidOperationException("配装调整后的六维超出 0–65535 范围。");
            }
            int[] finalStats = new int[EquipmentCatalog.StatCount];
            for (int s = 0; s < finalStats.Length; s++)
                finalStats[s] = (int)stats[s];
            return new PreparedLoadout
            {
                CharacterIndex = index,
                Stats = finalStats,
                Loadout = best
            };
        }

        private void WritePreparedLoadout(PreparedLoadout prepared)
        {
            DataGridViewRow row = gridCombat.Rows[prepared.CharacterIndex];
            for (int s = 0; s < prepared.Stats.Length; s++)
                row.Cells[s + 1].Value = prepared.Stats[s];
            BestLoadout best = prepared.Loadout;
            row.Cells[7].Value = best.WeaponId;
            row.Cells[8].Value = best.WeaponDamage;
            row.Cells[9].Value = best.Stamina;
            row.Cells[10].Value = best.ArmorId;
            row.Cells[11].Value = best.Defense;
            row.Cells[12].Value = best.ItemId;
        }

        private void PopulateEquipControls()
        {
            if (cmbEquipChar == null || gridCombat == null || gridCombat.Rows.Count == 0)
                return;
            int index = cmbEquipChar.SelectedIndex;
            if (index < 0 || index >= gridCombat.Rows.Count)
                return;
            updatingEquipControls = true;
            try
            {
                DataGridViewRow row = gridCombat.Rows[index];
                SetEquipCombo(cmbWeapon, EquipmentCatalog.GetWeaponChoices(index), GridInt(row, 7));
                SetEquipCombo(cmbArmor, EquipmentCatalog.GetArmorChoices(index), GridInt(row, 10));
                SetEquipCombo(cmbItem, EquipmentCatalog.GetItemChoices(), GridInt(row, 12));
            }
            catch
            {
            }
            finally
            {
                updatingEquipControls = false;
            }
        }

        private void SetEquipCombo(ComboBox combo, EquipmentChoice[] choices, int currentId)
        {
            if (combo == null)
                return;
            combo.Items.Clear();
            EquipmentChoice selected = null;
            for (int i = 0; i < choices.Length; i++)
            {
                combo.Items.Add(choices[i]);
                if (choices[i].Id == currentId)
                    selected = choices[i];
            }
            if (selected == null)
            {
                selected = new EquipmentChoice(currentId, "未知编号 " + currentId + "（保持原值）");
                combo.Items.Add(selected);
            }
            combo.SelectedItem = selected;
        }

        private void CombatGrid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (populating || updatingEquipControls || e.RowIndex < 0 || e.ColumnIndex < 1)
                return;
            PopulateEquipControls();
            UpdateLevelHelper();
            RefreshProgressAndCheckup();
        }

        private void AddCombatColumn(string header, int width, bool readOnly)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.HeaderText = header;
            column.Width = width;
            column.Tag = width;
            column.ReadOnly = readOnly;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            gridCombat.Columns.Add(column);
        }

        private static void AddTaggedListColumn(ListView list, string header, int width)
        {
            ColumnHeader column = list.Columns.Add(header, width);
            column.Tag = width;
        }

        private void BuildStoryTab(TabPage page)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(10, 8, 10, 8);
            root.ColumnCount = 2;
            root.RowCount = 9;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            for (int r = 0; r < 7; r++)
                root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            page.Controls.Add(root);

            Label warning = new Label();
            warning.Dock = DockStyle.Fill;
            warning.AutoSize = false;
            warning.Margin = new Padding(3, 0, 3, 4);
            warning.Text = "注意：部分变量是分章节复用的剧情标志（标注“R 章”的只对 Stage 2/4 有效；B/D/Y 等章节中同名变量含义不同）。这里只开放已核实的取值，改错可能让事件卡住，建议先创建快照。";
            root.SetColumnSpan(warning, 2);
            root.Controls.Add(warning, 0, 0);

            lblStoryStage = new Label();
            lblStoryStage.Dock = DockStyle.Fill;
            lblStoryStage.AutoSize = false;
            lblStoryStage.TextAlign = ContentAlignment.MiddleLeft;
            lblStoryStage.Font = new Font(Font, FontStyle.Bold);
            lblStoryStage.Text = "";
            root.SetColumnSpan(lblStoryStage, 2);
            root.Controls.Add(lblStoryStage, 0, 1);

            storyToolTip = new ToolTip();
            ToolTip tip = storyToolTip;
            tip.AutoPopDelay = 12000;
            for (int i = 0; i < StoryItemCatalog.Fields.Length; i++)
            {
                StoryFieldDef field = StoryItemCatalog.Fields[i];
                int row = 2 + (i % 7);
                int col = i / 7;
                FlowLayoutPanel cell = new FlowLayoutPanel();
                cell.Dock = DockStyle.Fill;
                cell.Margin = new Padding(0);
                cell.WrapContents = false;
                cell.Padding = new Padding(0);
                root.Controls.Add(cell, col, row);

                Label label = new Label();
                label.Text = field.Title;
                label.AutoSize = false;
                label.Width = 164;
                label.Height = 24;
                label.TextAlign = ContentAlignment.MiddleLeft;
                label.Margin = new Padding(3, 4, 3, 3);
                cell.Controls.Add(label);

                if (field.IsNumeric)
                {
                    numReturnWood = MakeNumber();
                    numReturnWood.Maximum = field.NumericMax;
                    numReturnWood.Width = 80;
                    numReturnWood.Margin = new Padding(3, 4, 3, 3);
                    numReturnWood.ValueChanged += StoryControl_Changed;
                    cell.Controls.Add(numReturnWood);
                    tip.SetToolTip(numReturnWood, field.Explanation + "\r\n" + field.ScopeDetail);
                }
                else
                {
                    ComboBox combo = new ComboBox();
                    combo.DropDownStyle = ComboBoxStyle.DropDownList;
                    combo.Width = 166;
                    combo.DropDownWidth = 260;
                    combo.Margin = new Padding(3, 4, 3, 3);
                    combo.SelectedIndexChanged += StoryControl_Changed;
                    cell.Controls.Add(combo);
                    storyCombos[i] = combo;
                    tip.SetToolTip(combo, field.Explanation + "\r\n" + field.ScopeDetail + (field.IsRisky ? "\r\n注意：分章节复用，改错可能卡事件。" : ""));
                }
            }
        }

        private void BuildCheckupTab(TabPage page)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(10, 8, 10, 8);
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(root);

            GroupBox progressBox = new GroupBox();
            progressBox.Text = "进度概览（只读）";
            progressBox.Dock = DockStyle.Fill;
            root.Controls.Add(progressBox, 0, 0);

            lblProgress = new Label();
            lblProgress.Dock = DockStyle.Fill;
            lblProgress.AutoSize = false;
            lblProgress.Padding = new Padding(10, 4, 10, 2);
            lblProgress.Text = "";
            progressBox.Controls.Add(lblProgress);

            GroupBox checkBox = new GroupBox();
            checkBox.Text = "存档体检（基于原版成长/装备表，检查当前界面值）";
            checkBox.Dock = DockStyle.Fill;
            root.Controls.Add(checkBox, 0, 1);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(8, 4, 8, 6);
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            checkBox.Controls.Add(layout);

            lblCheckSummary = new Label();
            lblCheckSummary.Dock = DockStyle.Fill;
            lblCheckSummary.AutoSize = false;
            lblCheckSummary.TextAlign = ContentAlignment.MiddleLeft;
            lblCheckSummary.Text = "";
            layout.Controls.Add(lblCheckSummary, 0, 0);

            lvIssues = new ListView();
            lvIssues.Dock = DockStyle.Fill;
            lvIssues.View = View.Details;
            lvIssues.FullRowSelect = true;
            lvIssues.GridLines = true;
            lvIssues.HideSelection = false;
            lvIssues.MultiSelect = false;
            AddTaggedListColumn(lvIssues, "角色 · 项目", 330);
            AddTaggedListColumn(lvIssues, "当前值", 80);
            AddTaggedListColumn(lvIssues, "建议值", 100);
            AddTaggedListColumn(lvIssues, "处理", 84);
            lvIssues.Resize += delegate { ResizeIssueColumns(); };
            layout.Controls.Add(lvIssues, 0, 1);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.Margin = new Padding(0);
            actions.WrapContents = false;
            actions.Padding = new Padding(0, 4, 0, 0);
            layout.Controls.Add(actions, 0, 2);

            Button run = MakeActionButton("重新体检");
            run.Width = 100;
            run.Height = 27;
            run.Margin = new Padding(3, 2, 8, 2);
            run.Click += delegate
            {
                RefreshProgressAndCheckup();
                SetState("已按当前界面值重新体检。");
            };
            actions.Controls.Add(run);

            btnFixAll = MakeActionButton("一键修复可修复项");
            btnFixAll.Width = 148;
            btnFixAll.Height = 27;
            btnFixAll.Margin = new Padding(3, 2, 8, 2);
            btnFixAll.Click += FixAll_Click;
            actions.Controls.Add(btnFixAll);

            Label note = MakeLabel("仅预填界面待保存值；不改经验/剧情，未知编号需手动处理。");
            note.Margin = new Padding(3, 8, 3, 3);
            actions.Controls.Add(note);
        }

        private void ResizeIssueColumns()
        {
            if (lvIssues == null || lvIssues.Columns.Count < 4)
                return;
            int other = lvIssues.Columns[1].Width + lvIssues.Columns[2].Width + lvIssues.Columns[3].Width
                + SystemInformation.VerticalScrollBarWidth + DpiLayout.ScaleLogical(lvIssues, 8);
            int width = lvIssues.ClientSize.Width - other;
            int minimum = DpiLayout.ScaleLogical(lvIssues, 220);
            if (width < minimum)
                width = minimum;
            lvIssues.Columns[0].Width = width;
        }

        private void PopulateStoryControls()
        {
            if (save == null)
                return;
            updatingStoryControls = true;
            try
            {
                for (int i = 0; i < StoryItemCatalog.Fields.Length; i++)
                {
                    StoryFieldDef field = StoryItemCatalog.Fields[i];
                    int value = save.Get(field.VarIndex);
                    if (field.IsNumeric)
                    {
                        if (numReturnWood != null)
                            SetNum(numReturnWood, value);
                    }
                    else
                    {
                        ComboBox combo = storyCombos[i];
                        if (combo == null)
                            continue;
                        combo.Items.Clear();
                        StoryEnumOption selected = null;
                        for (int j = 0; j < field.Options.Length; j++)
                        {
                            combo.Items.Add(field.Options[j]);
                            if (field.Options[j].Value == value)
                                selected = field.Options[j];
                        }
                        if (selected == null)
                        {
                            selected = new StoryEnumOption(value, "未识别值（保持原值）");
                            combo.Items.Add(selected);
                        }
                        combo.SelectedItem = selected;
                    }
                }
            }
            finally
            {
                updatingStoryControls = false;
            }
        }

        private void StoryControl_Changed(object sender, EventArgs e)
        {
            if (populating || updatingStoryControls)
                return;
            RefreshProgressAndCheckup();
        }

        private int GetStoryValue(int varIndex)
        {
            int index = StoryItemCatalog.IndexOfVar(varIndex);
            if (index < 0)
                return 0;
            StoryFieldDef field = StoryItemCatalog.Fields[index];
            if (field.IsNumeric)
                return numReturnWood != null ? (int)numReturnWood.Value : 0;
            ComboBox combo = storyCombos[index];
            if (combo == null)
                return 0;
            StoryEnumOption option = combo.SelectedItem as StoryEnumOption;
            return option != null ? option.Value : 0;
        }

        private CharacterFullState ReadFullState(int index)
        {
            CharacterFields fields = characters[index];
            DataGridViewRow row = gridCombat.Rows[index];
            CharacterFullState state = new CharacterFullState();
            state.Hp = (int)fields.Hp.Value;
            state.HpMax = (int)fields.HpMax.Value;
            state.Sp = (int)fields.Sp.Value;
            state.SpMax = (int)fields.SpMax.Value;
            state.Level = (int)fields.Level.Value;
            state.Exp = (int)fields.Exp.Value;
            state.Attack = GridInt(row, 1);
            state.Evade = GridInt(row, 2);
            state.Damage = GridInt(row, 3);
            state.Endurance = GridInt(row, 4);
            state.Knowledge = GridInt(row, 5);
            state.Luck = GridInt(row, 6);
            state.Weapon = GridInt(row, 7);
            state.WeaponDamage = GridInt(row, 8);
            state.Stamina = GridInt(row, 9);
            state.Armor = GridInt(row, 10);
            state.Defense = GridInt(row, 11);
            state.Item = GridInt(row, 12);
            return state;
        }

        private void WriteRepairedState(int index, CharacterFullState state)
        {
            CharacterFields fields = characters[index];
            SetNum(fields.Hp, state.Hp);
            SetNum(fields.HpMax, state.HpMax);
            SetNum(fields.Sp, state.Sp);
            SetNum(fields.SpMax, state.SpMax);
            DataGridViewRow row = gridCombat.Rows[index];
            updatingEquipControls = true;
            try
            {
                row.Cells[1].Value = state.Attack;
                row.Cells[2].Value = state.Evade;
                row.Cells[3].Value = state.Damage;
                row.Cells[4].Value = state.Endurance;
                row.Cells[5].Value = state.Knowledge;
                row.Cells[6].Value = state.Luck;
                row.Cells[8].Value = state.WeaponDamage;
                row.Cells[9].Value = state.Stamina;
                row.Cells[11].Value = state.Defense;
            }
            finally
            {
                updatingEquipControls = false;
            }
        }

        private void RefreshProgressAndCheckup()
        {
            if (save == null)
                return;
            ProgressInfo info;
            try
            {
                SaveFile snapshot = save.Clone();
                ApplyUiTo(snapshot);
                info = SaveProgress.Describe(snapshot);
            }
            catch
            {
                info = SaveProgress.Describe(save);
            }
            if (lblProgress != null)
                lblProgress.Text = info.ToDisplayText();
            if (lblStoryStage != null)
                lblStoryStage.Text = info.ToStageHint();
            if (lvIssues == null || lblCheckSummary == null || btnFixAll == null)
                return;

            bool robotRepaired = true;
            int repairIndex = StoryItemCatalog.IndexOfVar(GameVars.TienRepair);
            if (repairIndex >= 0 && repairIndex < storyCombos.Length && storyCombos[repairIndex] != null)
            {
                StoryEnumOption option = storyCombos[repairIndex].SelectedItem as StoryEnumOption;
                robotRepaired = option != null && option.Value == 1;
            }

            lvIssues.BeginUpdate();
            lvIssues.Items.Clear();
            int fixable = 0;
            int manual = 0;
            try
            {
                for (int i = 0; i < GameVars.Characters.Length; i++)
                {
                    CharacterFullState state = ReadFullState(i);
                    List<CheckIssue> issues = CharacterDiagnostics.Evaluate(i, state, robotRepaired);
                    for (int j = 0; j < issues.Count; j++)
                    {
                        CheckIssue issue = issues[j];
                        ListViewItem item = new ListViewItem(issue.DisplayField);
                        item.SubItems.Add(issue.Current);
                        item.SubItems.Add(issue.Expected);
                        item.SubItems.Add(issue.AutoFixable ? "自动修复" : "需手动");
                        if (!issue.AutoFixable)
                            item.ForeColor = Color.Firebrick;
                        lvIssues.Items.Add(item);
                        if (issue.AutoFixable)
                            fixable++;
                        else
                            manual++;
                    }
                }
                if (fixable + manual == 0)
                    lblCheckSummary.Text = "未发现明显的数据不一致。";
                else
                    lblCheckSummary.Text = String.Format("发现 {0} 项问题：{1} 项可自动修复，{2} 项需手动确认。", fixable + manual, fixable, manual);
                btnFixAll.Enabled = fixable > 0;
            }
            catch (Exception ex)
            {
                lblCheckSummary.Text = "体检无法完成：" + ex.Message;
                btnFixAll.Enabled = false;
            }
            finally
            {
                lvIssues.EndUpdate();
            }
        }

        private void FixAll_Click(object sender, EventArgs e)
        {
            if (save == null || gridCombat == null)
                return;
            int changed = 0;
            populating = true;
            updatingEquipControls = true;
            try
            {
                CharacterFullState[] repaired = new CharacterFullState[GameVars.Characters.Length];
                int[] differences = new int[GameVars.Characters.Length];
                for (int i = 0; i < GameVars.Characters.Length; i++)
                {
                    CharacterFullState before = ReadFullState(i);
                    CharacterFullState after = before.Clone();
                    CharacterDiagnostics.Repair(i, after);
                    repaired[i] = after;
                    differences[i] = CharacterDiagnostics.CountDifferences(before, after);
                }
                for (int i = 0; i < GameVars.Characters.Length; i++)
                {
                    if (differences[i] > 0)
                    {
                        WriteRepairedState(i, repaired[i]);
                        changed += differences[i];
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "修复失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            finally
            {
                populating = false;
                updatingEquipControls = false;
            }
            PopulateEquipControls();
            UpdateLevelHelper();
            RefreshProgressAndCheckup();
            if (changed == 0)
            {
                MessageBox.Show(this, "没有可自动修复的项目（或当前体检无法完成）。", "无需修复", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SetState("体检修复：已预填 " + changed + " 项修正（仅界面待保存值），请检查后点击“应用并保存”写入存档。");
        }

        private void BuildAdvancedTab(TabPage page)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 118F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            page.Controls.Add(root);

            GroupBox indexBox = new GroupBox();
            indexBox.Text = "按索引读写变量";
            indexBox.Dock = DockStyle.Fill;
            root.Controls.Add(indexBox, 0, 0);

            TableLayoutPanel indexLayout = new TableLayoutPanel();
            indexLayout.Dock = DockStyle.Fill;
            indexLayout.Padding = new Padding(10);
            indexLayout.ColumnCount = 8;
            indexLayout.RowCount = 1;
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
            indexLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            indexBox.Controls.Add(indexLayout);

            indexLayout.Controls.Add(MakeLabel("索引"), 0, 0);
            numVarIndex = MakeNumber();
            numVarIndex.Maximum = 65535;
            numVarIndex.ValueChanged += VarIndex_Changed;
            indexLayout.Controls.Add(numVarIndex, 1, 0);

            indexLayout.Controls.Add(MakeLabel("当前值"), 2, 0);
            lblVarCurrent = MakeLabel("--");
            lblVarCurrent.Font = new Font(Font, FontStyle.Bold);
            indexLayout.Controls.Add(lblVarCurrent, 3, 0);

            indexLayout.Controls.Add(MakeLabel("新值"), 4, 0);
            numVarValue = MakeNumber();
            indexLayout.Controls.Add(numVarValue, 5, 0);

            Button readVar = MakeActionButton("读取");
            readVar.Click += delegate { ReadVariable(); };
            indexLayout.Controls.Add(readVar, 6, 0);

            Button writeVar = MakeActionButton("写入待保存值");
            writeVar.Click += WriteVariable_Click;
            indexLayout.Controls.Add(writeVar, 7, 0);

            GroupBox findBox = new GroupBox();
            findBox.Text = "按数值查找变量";
            findBox.Dock = DockStyle.Fill;
            root.Controls.Add(findBox, 0, 1);

            TableLayoutPanel findLayout = new TableLayoutPanel();
            findLayout.Dock = DockStyle.Fill;
            findLayout.Padding = new Padding(10);
            findLayout.ColumnCount = 3;
            findLayout.RowCount = 1;
            findLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
            findLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
            findLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            findBox.Controls.Add(findLayout);

            findLayout.Controls.Add(MakeLabel("数值"), 0, 0);
            txtFindValue = new TextBox();
            txtFindValue.Text = "0";
            findLayout.Controls.Add(txtFindValue, 1, 0);

            Button find = MakeActionButton("查找并填入索引");
            find.Click += FindValue_Click;
            findLayout.Controls.Add(find, 2, 0);

            GroupBox listBox = new GroupBox();
            listBox.Text = "当前存档非零变量（只读浏览；按数值查找更直观）";
            listBox.Dock = DockStyle.Fill;
            root.Controls.Add(listBox, 0, 2);

            Panel listTop = new Panel();
            listTop.Dock = DockStyle.Top;
            listTop.Height = 42;

            gridVars = new DataGridView();
            gridVars.Dock = DockStyle.Fill;
            gridVars.ReadOnly = true;
            gridVars.AllowUserToAddRows = false;
            gridVars.AllowUserToDeleteRows = false;
            gridVars.RowHeadersVisible = false;
            gridVars.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridVars.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridVars.MultiSelect = false;
            gridVars.Columns.Add("Index", "VAR 索引");
            gridVars.Columns.Add("Value", "值");
            listBox.Controls.Add(gridVars);

            lstFindResults = new ListBox();
            lstFindResults.Dock = DockStyle.Right;
            lstFindResults.Width = 210;
            lstFindResults.Visible = false;
            lstFindResults.SelectedIndexChanged += FindResult_Selected;
            listBox.Controls.Add(lstFindResults);

            Button list = MakeActionButton("刷新非零变量");
            list.Click += delegate { RefreshVariableGrid(); };
            list.Location = new Point(8, 5);
            listTop.Controls.Add(list);
            listBox.Controls.Add(listTop);
        }

        private void BuildHistoryTab(TabPage page)
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            page.Controls.Add(root);

            Label desc = new Label();
            desc.Dock = DockStyle.Fill;
            desc.Text = "每次保存前会自动创建快照；首次快照标记为“原始”并永久保留，自动与手动快照各保留最近 20 份。\n恢复快照前会先备份当前存档，游戏运行时禁止恢复。";
            root.Controls.Add(desc, 0, 0);

            lvBackups = new ListView();
            lvBackups.Dock = DockStyle.Fill;
            lvBackups.View = View.Details;
            lvBackups.FullRowSelect = true;
            lvBackups.MultiSelect = false;
            lvBackups.HideSelection = false;
            lvBackups.GridLines = true;
            AddTaggedListColumn(lvBackups, "时间", 150);
            AddTaggedListColumn(lvBackups, "类型", 58);
            AddTaggedListColumn(lvBackups, "大小", 72);
            AddTaggedListColumn(lvBackups, "备注", 340);
            lvBackups.SelectedIndexChanged += BackupSelection_Changed;
            lvBackups.Resize += delegate { ResizeBackupColumns(); };
            root.Controls.Add(lvBackups, 0, 1);

            TableLayoutPanel noteLayout = new TableLayoutPanel();
            noteLayout.Dock = DockStyle.Fill;
            noteLayout.ColumnCount = 4;
            noteLayout.RowCount = 1;
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            noteLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 172F));
            root.Controls.Add(noteLayout, 0, 2);

            Label noteLabel = MakeLabel("备注");
            noteLabel.Margin = new Padding(3, 8, 3, 3);
            noteLayout.Controls.Add(noteLabel, 0, 0);

            txtBackupNote = new TextBox();
            txtBackupNote.Dock = DockStyle.Fill;
            txtBackupNote.MaxLength = 120;
            txtBackupNote.Margin = new Padding(3, 6, 6, 3);
            noteLayout.Controls.Add(txtBackupNote, 1, 0);

            btnSaveNote = MakeActionButton("保存备注");
            btnSaveNote.Dock = DockStyle.Fill;
            btnSaveNote.Height = 28;
            btnSaveNote.Margin = new Padding(3, 4, 6, 4);
            btnSaveNote.Click += SaveBackupNote_Click;
            noteLayout.Controls.Add(btnSaveNote, 2, 0);

            btnSnapshotNow = MakeActionButton("立即备份（可备注）");
            btnSnapshotNow.Dock = DockStyle.Fill;
            btnSnapshotNow.Height = 28;
            btnSnapshotNow.Margin = new Padding(3, 4, 3, 4);
            btnSnapshotNow.Click += SnapshotNow_Click;
            noteLayout.Controls.Add(btnSnapshotNow, 3, 0);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.Margin = new Padding(0);
            actions.WrapContents = false;
            actions.Padding = new Padding(0, 4, 0, 0);
            root.Controls.Add(actions, 0, 3);

            btnRestoreSnapshot = MakeActionButton("恢复选中的快照");
            btnRestoreSnapshot.Width = 150;
            btnRestoreSnapshot.Height = 28;
            btnRestoreSnapshot.Margin = new Padding(3, 2, 8, 2);
            btnRestoreSnapshot.Click += RestoreBackup_Click;
            actions.Controls.Add(btnRestoreSnapshot);

            Button refresh = MakeActionButton("刷新列表");
            refresh.Width = 100;
            refresh.Height = 28;
            refresh.Margin = new Padding(3, 2, 8, 2);
            refresh.Click += delegate { RefreshBackupList(); };
            actions.Controls.Add(refresh);
        }

        private void ResizeBackupColumns()
        {
            if (lvBackups == null || lvBackups.Columns.Count < 4)
                return;
            int width = lvBackups.ClientSize.Width
                - lvBackups.Columns[0].Width
                - lvBackups.Columns[1].Width
                - lvBackups.Columns[2].Width
                - SystemInformation.VerticalScrollBarWidth
                - DpiLayout.ScaleLogical(lvBackups, 8);
            int minimum = DpiLayout.ScaleLogical(lvBackups, 120);
            if (width < minimum)
                width = minimum;
            lvBackups.Columns[3].Width = width;
        }

        private Label MakeLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Margin = new Padding(3, 8, 3, 3);
            return label;
        }

        private Label MakeHeader(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Font = new Font(Font, FontStyle.Bold);
            label.Margin = new Padding(3, 8, 3, 3);
            return label;
        }

        private NumericUpDown MakeNumber()
        {
            NumericUpDown number = new NumericUpDown();
            number.Minimum = 0;
            number.Maximum = 65535;
            number.Width = 66;
            number.Margin = new Padding(3, 4, 8, 4);
            return number;
        }

        private Button MakeActionButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = 130;
            button.Height = 32;
            button.Margin = new Padding(3, 6, 8, 6);
            return button;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            txtGameDir.Text = startupGameDir;
            ScanSlots();
            if (startupTab >= 0 && startupTab < tabs.TabPages.Count)
                tabs.SelectedIndex = startupTab;
        }

        public void ConfigureStartup(string gameDirectory, int tabIndex)
        {
            if (!String.IsNullOrEmpty(gameDirectory))
                startupGameDir = gameDirectory;
            startupTab = tabIndex;
        }

        private bool HasUnsavedChanges()
        {
            if (save == null || loadedBytes == null)
                return false;
            try
            {
                SaveFile proposed = save.Clone();
                ApplyUiTo(proposed);
                return !BytesEqual(proposed.ToArray(), loadedBytes);
            }
            catch
            {
                return true;
            }
        }

        internal bool HasUnsavedChangesForTest()
        {
            return HasUnsavedChanges();
        }

        internal void SetUnsavedDecisionForTest(UnsavedChangesDecision decision)
        {
            testUnsavedDecision = decision;
        }

        internal void SetSaveForUnsavedPromptForTest(Func<bool> saveHandler)
        {
            testSaveForUnsavedPrompt = saveHandler;
        }

        private bool TryContinueAfterUnsavedPrompt(string action)
        {
            if (!HasUnsavedChanges())
                return true;

            bool allowSave = !IsGameRunning();
            UnsavedChangesDecision decision =
                AskUnsavedChangesDecision(action, allowSave);
            if (decision == UnsavedChangesDecision.Cancel)
                return false;
            if (decision == UnsavedChangesDecision.Discard)
                return true;

            if (!allowSave)
                return false;
            Func<bool> testSave = testSaveForUnsavedPrompt;
            if (testSave != null)
            {
                testSaveForUnsavedPrompt = null;
                return testSave();
            }
            return TrySaveChanges();
        }

        private UnsavedChangesDecision AskUnsavedChangesDecision(
            string action,
            bool allowSave)
        {
            if (testUnsavedDecision.HasValue)
            {
                UnsavedChangesDecision testDecision = testUnsavedDecision.Value;
                testUnsavedDecision = null;
                if (!allowSave && testDecision == UnsavedChangesDecision.Save)
                    return UnsavedChangesDecision.Cancel;
                return testDecision;
            }

            if (allowSave)
            {
                DialogResult result = MessageBox.Show(
                    this,
                    "当前存档有未保存的改动。\r\n\r\n"
                        + "选择“是”：先保存，再" + action + "。\r\n"
                        + "选择“否”：放弃改动并" + action + "。\r\n"
                        + "选择“取消”：留在当前界面。",
                    "未保存改动",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button3);
                if (result == DialogResult.Yes)
                    return UnsavedChangesDecision.Save;
                if (result == DialogResult.No)
                    return UnsavedChangesDecision.Discard;
                return UnsavedChangesDecision.Cancel;
            }

            DialogResult discard = MessageBox.Show(
                this,
                "当前存档有未保存的改动。继续" + action + "会丢弃这些改动。\r\n\r\n"
                    + "是否放弃改动并继续？",
                "未保存改动",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            return discard == DialogResult.Yes
                ? UnsavedChangesDecision.Discard
                : UnsavedChangesDecision.Cancel;
        }

        private void MainForm_FormClosing(
            object sender,
            FormClosingEventArgs e)
        {
            if (!TryContinueAfterUnsavedPrompt("关闭程序"))
                e.Cancel = true;
        }

        private void RestoreCurrentSlotSelection()
        {
            if (String.IsNullOrEmpty(currentPath))
                return;
            scanning = true;
            try
            {
                for (int index = 0; index < cmbSave.Items.Count; index++)
                {
                    SlotInfo slot = cmbSave.Items[index] as SlotInfo;
                    if (slot != null && String.Equals(
                        Path.GetFullPath(slot.Path),
                        Path.GetFullPath(currentPath),
                        StringComparison.OrdinalIgnoreCase))
                    {
                        cmbSave.SelectedIndex = index;
                        break;
                    }
                }
            }
            finally
            {
                scanning = false;
            }
            SetState("已取消切换存档槽。");
            UpdateProcessState();
        }

        private void Browse_Click(object sender, EventArgs e)
        {
            if (ProcessGuard.IsGameRunning())
            {
                SetState("游戏正在运行，不能切换游戏目录。");
                UpdateProcessState();
                return;
            }
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择包含 RANCE2.exe 和 .ALD 文件的游戏目录";
                dialog.SelectedPath = txtGameDir.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (!TryContinueAfterUnsavedPrompt("切换游戏目录"))
                        return;
                    txtGameDir.Text = dialog.SelectedPath;
                    ScanSlots();
                }
            }
        }

        private void ScanSlots()
        {
            if (scanning)
                return;
            if (ProcessGuard.IsGameRunning())
            {
                SetState("游戏正在运行，不能扫描或重新加载存档。");
                UpdateProcessState();
                return;
            }
            scanning = true;
            try
            {
                cmbSave.Items.Clear();
                string directory = txtGameDir.Text.Trim();
                if (directory.Length == 0)
                {
                    SetState("请先选择包含 RANCE2.exe 的游戏目录。");
                    save = null;
                    loadedBytes = null;
                    currentPath = null;
                    RefreshBackupList();
                    UpdateProcessState();
                    return;
                }
                if (!Directory.Exists(directory))
                {
                    SetState("找不到游戏目录：" + directory);
                    save = null;
                    loadedBytes = null;
                    currentPath = null;
                    RefreshBackupList();
                    UpdateProcessState();
                    return;
                }

                for (char c = 'a'; c <= 'z'; c++)
                {
                    string path = Path.Combine(directory, c + "sleep.asd");
                    if (File.Exists(path))
                    {
                        string number = (c - 'a').ToString();
                        cmbSave.Items.Add(new SlotInfo(number + " - " + Path.GetFileName(path), path));
                    }
                }

                if (cmbSave.Items.Count == 0)
                {
                    SetState("目录中没有找到 [a-z]sleep.asd 存档。");
                    save = null;
                    loadedBytes = null;
                    currentPath = null;
                    RefreshBackupList();
                    UpdateProcessState();
                    return;
                }

                cmbSave.SelectedIndex = 0;
                LoadCurrentSave();
            }
            finally
            {
                scanning = false;
            }
        }

        private void SaveSlot_Changed(object sender, EventArgs e)
        {
            if (scanning)
                return;
            if (!TryContinueAfterUnsavedPrompt("切换存档槽"))
            {
                RestoreCurrentSlotSelection();
                return;
            }
            LoadCurrentSave();
        }

        private void Reload_Click(object sender, EventArgs e)
        {
            if (!TryContinueAfterUnsavedPrompt("重新读取存档"))
                return;
            LoadCurrentSave();
        }

        private void LoadCurrentSave()
        {
            SlotInfo slot = cmbSave.SelectedItem as SlotInfo;
            if (slot == null)
                return;
            if (ProcessGuard.IsGameRunning())
            {
                SetState("游戏正在运行，不能读取或重新读取存档。");
                UpdateProcessState();
                return;
            }

            try
            {
                save = SaveFile.Load(slot.Path);
                loadedBytes = save.ToArray();
                currentPath = slot.Path;
                PopulateFields();
                RefreshBackupList();
                SetState("已读取 " + Path.GetFileName(slot.Path) + "（页 0，变量数 " + save.ValueCount + "）");
                UpdateProcessState();
            }
            catch (Exception ex)
            {
                save = null;
                loadedBytes = null;
                currentPath = null;
                SetState("读取失败：" + ex.Message);
                RefreshBackupList();
                UpdateProcessState();
                MessageBox.Show(this, ex.Message, "读取失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateFields()
        {
            populating = true;
            syncingMoney = true;
            try
            {
                chkMoneySync.Checked = false;
                SetNum(numMoney, save.Get(GameVars.Money));
                SetNum(numMoney2, save.Get(GameVars.Money2));
                SetNum(numItem1, save.Get(GameVars.Item1));
                SetNum(numItem2, save.Get(GameVars.Item2));
                SetNum(numItem3, save.Get(GameVars.Item3));
                chkAutoBattle.Checked = save.Get(GameVars.AutoBattle) != 0;
                chkSkipEncounters.Checked = save.Get(GameVars.SkipEncounters) != 0;
                chkDebugMenu.Checked = save.Get(GameVars.DebugMenu) != 0;

                for (int i = 0; i < GameVars.Characters.Length; i++)
                {
                    CharacterDef def = GameVars.Characters[i];
                    CharacterFields fields = characters[i];
                    SetNum(fields.Level, save.Get(def.Level));
                    SetNum(fields.Hp, save.Get(def.Hp));
                    SetNum(fields.HpMax, save.Get(def.HpMax));
                    SetNum(fields.Sp, save.Get(def.Sp));
                    SetNum(fields.SpMax, save.Get(def.SpMax));
                    SetNum(fields.Exp, save.Get(def.Exp));
                }

                SetNum(numVarIndex, 0);
                ReadVariable();
                RefreshVariableGrid();
                PopulateCombatGrid();
                if (cmbLevelChar.SelectedIndex < 0)
                    cmbLevelChar.SelectedIndex = 0;
                if (cmbEquipChar.SelectedIndex < 0)
                    cmbEquipChar.SelectedIndex = 0;
            }
            finally
            {
                syncingMoney = false;
                populating = false;
            }
            SetLevelTargetDefault();
            UpdateLevelHelper();
            PopulateEquipControls();
            PopulateStoryControls();
            RefreshProgressAndCheckup();
        }

        private void PopulateCombatGrid()
        {
            gridCombat.Rows.Clear();
            if (save == null)
                return;

            for (int i = 0; i < GameVars.Characters.Length; i++)
            {
                CharacterDef def = GameVars.Characters[i];
                gridCombat.Rows.Add(
                    def.Name,
                    save.Get(def.Attack),
                    save.Get(def.Evade),
                    save.Get(def.Damage),
                    save.Get(def.Endurance),
                    save.Get(def.Knowledge),
                    save.Get(def.Luck),
                    save.Get(def.Weapon),
                    save.Get(def.WeaponDamage),
                    save.Get(def.Stamina),
                    save.Get(def.Armor),
                    save.Get(def.Defense),
                    save.Get(def.Item));
            }
        }

        private void ReadVariable()
        {
            if (save == null)
                return;
            int index = (int)numVarIndex.Value;
            if (index >= save.ValueCount)
            {
                lblVarCurrent.Text = "超出范围";
                return;
            }
            lblVarCurrent.Text = save.Get(index).ToString();
        }

        private void VarIndex_Changed(object sender, EventArgs e)
        {
            ReadVariable();
        }

        private void WriteVariable_Click(object sender, EventArgs e)
        {
            if (save == null)
                return;
            try
            {
                int index = (int)numVarIndex.Value;
                save.Set(index, (int)numVarValue.Value);
                lblVarCurrent.Text = save.Get(index).ToString();
                SetState("VAR" + index + " 已在内存中改为 " + numVarValue.Value + "，点击“应用并保存”写入存档。");
                RefreshVariableGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "变量写入失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FindValue_Click(object sender, EventArgs e)
        {
            if (save == null)
                return;
            int value;
            if (!Int32.TryParse(txtFindValue.Text.Trim(), out value) || value < 0 || value > 65535)
            {
                MessageBox.Show(this, "请输入 0 到 65535 之间的数值。", "数值无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            lstFindResults.Items.Clear();
            int found = 0;
            for (int i = 0; i < save.ValueCount; i++)
            {
                if (save.Get(i) == value)
                {
                    lstFindResults.Items.Add("VAR" + i);
                    found++;
                    if (found >= 500)
                        break;
                }
            }
            lstFindResults.Visible = found > 0;
            if (found == 0)
            {
                MessageBox.Show(this, "当前存档中没有找到该数值。", "未找到", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SetState("找到 " + found + " 个值为 " + value + " 的变量，点击结果可填入索引。");
        }

        private void FindResult_Selected(object sender, EventArgs e)
        {
            if (lstFindResults.SelectedItem == null)
                return;
            string text = lstFindResults.SelectedItem.ToString();
            int index;
            if (text.StartsWith("VAR") && Int32.TryParse(text.Substring(3), out index))
            {
                SetNum(numVarIndex, index);
                ReadVariable();
            }
        }

        private void RefreshVariableGrid()
        {
            if (gridVars == null)
                return;
            gridVars.Rows.Clear();
            if (save == null)
                return;

            List<KeyValuePair<int, ushort>> values = save.GetNonZeroValues();
            for (int i = 0; i < values.Count; i++)
            {
                gridVars.Rows.Add(values[i].Key, values[i].Value);
            }
        }

        private void Apply_Click(object sender, EventArgs e)
        {
            TrySaveChanges();
        }

        private bool TrySaveChanges()
        {
            if (save == null || currentPath == null || loadedBytes == null)
            {
                MessageBox.Show(this, "请先读取存档。", "没有存档", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (IsGameRunning())
            {
                MessageBox.Show(this, "游戏正在运行，请先关闭游戏再写入存档。", "游戏未关闭", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            for (int i = 0; i < GameVars.Characters.Length; i++)
            {
                CharacterFields fields = characters[i];
                if (fields.Hp.Value > fields.HpMax.Value)
                {
                    MessageBox.Show(this, GameVars.Characters[i].Name + " 的当前 HP 大于上限。", "数值无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                if (fields.Sp.Value > fields.SpMax.Value)
                {
                    MessageBox.Show(this, GameVars.Characters[i].Name + " 的当前 SP 大于上限。", "数值无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            SaveFile proposed;
            try
            {
                proposed = save.Clone();
                ApplyUiTo(proposed);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "数值无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            List<FieldChange> changes;
            try
            {
                SaveFile onDisk = SaveFile.Load(currentPath);
                if (!BytesEqual(onDisk.ToArray(), loadedBytes))
                    throw new IOException("存档在加载后已被其他程序修改。请重新读取后再操作。");
                changes = SaveDiff.Compute(onDisk, proposed, GameVars.GetFieldLabels());
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "读取或校验当前存档失败：" + ex.Message, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            if (changes.Count == 0)
            {
                MessageBox.Show(this, "界面数值与当前存档一致，没有需要写入的改动。", "没有改动", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }

            List<string> riskyNames = new List<string>();
            for (int i = 0; i < changes.Count; i++)
            {
                if (StoryItemCatalog.IsRiskyVar(changes[i].Index))
                    riskyNames.Add(changes[i].Name);
            }
            if (riskyNames.Count > 0)
            {
                DialogResult storyAnswer = MessageBox.Show(this,
                    "本次改动包含分章节复用的剧情物品/事件变量：\r\n" + String.Join("、", riskyNames.ToArray()) +
                    "\r\n\r\n这些变量在其他章节可能代表不同事件，改错可能导致事件卡住。\r\n请确认当前章节与取值正确后再继续。",
                    "剧情变量警告",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (storyAnswer != DialogResult.Yes)
                    return false;
            }

            using (ChangePreviewDialog preview = new ChangePreviewDialog(currentPath, changes))
            {
                if (preview.ShowDialog(this) != DialogResult.OK)
                    return false;
            }

            try
            {
                BackupHistory.CreateSnapshot(currentPath, SnapshotKind.Auto, String.Empty);
                WriteSaveWithBackup(proposed);
                save = SaveFile.Load(currentPath);
                loadedBytes = save.ToArray();
                PopulateFields();
                RefreshBackupList();
                SetState("保存成功：" + Path.GetFileName(currentPath) + "（" + changes.Count + " 项改动；已创建 .bak 与历史快照）");
                UpdateProcessState();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ApplyUiTo(SaveFile target)
        {
            target.Set(GameVars.Money, (int)numMoney.Value);
            target.Set(GameVars.Money2, (int)numMoney2.Value);
            target.Set(GameVars.Item1, (int)numItem1.Value);
            target.Set(GameVars.Item2, (int)numItem2.Value);
            target.Set(GameVars.Item3, (int)numItem3.Value);
            target.Set(GameVars.AutoBattle, chkAutoBattle.Checked ? 1 : 0);
            target.Set(GameVars.SkipEncounters, chkSkipEncounters.Checked ? 1 : 0);
            target.Set(GameVars.DebugMenu, chkDebugMenu.Checked ? 1 : 0);
            for (int i = 0; i < StoryItemCatalog.Fields.Length; i++)
            {
                StoryFieldDef field = StoryItemCatalog.Fields[i];
                target.Set(field.VarIndex, GetStoryValue(field.VarIndex));
            }

            for (int i = 0; i < GameVars.Characters.Length; i++)
            {
                CharacterDef def = GameVars.Characters[i];
                CharacterFields fields = characters[i];
                target.Set(def.Level, (int)fields.Level.Value);
                target.Set(def.Hp, (int)fields.Hp.Value);
                target.Set(def.HpMax, (int)fields.HpMax.Value);
                target.Set(def.Sp, (int)fields.Sp.Value);
                target.Set(def.SpMax, (int)fields.SpMax.Value);
                target.Set(def.Exp, (int)fields.Exp.Value);

                DataGridViewRow row = gridCombat.Rows[i];
                target.Set(def.Attack, GridInt(row, 1));
                target.Set(def.Evade, GridInt(row, 2));
                target.Set(def.Damage, GridInt(row, 3));
                target.Set(def.Endurance, GridInt(row, 4));
                target.Set(def.Knowledge, GridInt(row, 5));
                target.Set(def.Luck, GridInt(row, 6));
                target.Set(def.Weapon, GridInt(row, 7));
                target.Set(def.WeaponDamage, GridInt(row, 8));
                target.Set(def.Stamina, GridInt(row, 9));
                target.Set(def.Armor, GridInt(row, 10));
                target.Set(def.Defense, GridInt(row, 11));
                target.Set(def.Item, GridInt(row, 12));
            }
        }

        private int GridInt(DataGridViewRow row, int column)
        {
            object value = row.Cells[column].Value;
            int result;
            if (value == null || !Int32.TryParse(value.ToString().Trim(), out result) || result < 0 || result > 65535)
                throw new FormatException("战斗属性单元格必须填写 0 到 65535 的整数。");
            return result;
        }

        private void WriteSaveWithBackup(SaveFile proposed)
        {
            SaveWriter.Write(proposed, currentPath, loadedBytes);
        }

        private void Undo_Click(object sender, EventArgs e)
        {
            if (currentPath == null || loadedBytes == null)
                return;
            string backup = currentPath + ".bak";
            if (!File.Exists(backup))
            {
                MessageBox.Show(this, "当前存档没有 .bak 备份。", "没有备份", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (IsGameRunning())
            {
                MessageBox.Show(this, "游戏正在运行，请先关闭游戏。", "游戏未关闭", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string undoMessage =
                "用 .bak 备份覆盖当前存档？\r\n\r\n恢复前会把当前状态另存为历史快照。";
            if (HasUnsavedChanges())
                undoMessage += "\r\n\r\n当前界面有未保存改动，继续将丢弃这些改动。";
            if (MessageBox.Show(
                this,
                undoMessage,
                "撤销修改",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                SaveFile.ValidateFile(backup);
                BackupHistory.CreateSnapshot(currentPath, SnapshotKind.Auto, "撤销前自动备份");
                SaveWriter.RestoreBackup(currentPath, loadedBytes);
                save = SaveFile.Load(currentPath);
                loadedBytes = save.ToArray();
                PopulateFields();
                RefreshBackupList();
                SetState("已从 .bak 恢复（恢复前状态已存入历史快照）。");
                UpdateProcessState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "恢复失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshBackupList()
        {
            RefreshBackupList(null);
        }

        private void RefreshBackupList(string selectPath)
        {
            if (lvBackups == null)
                return;
            updatingBackupSelection = true;
            ListViewItem selectItem = null;
            try
            {
                lvBackups.BeginUpdate();
                lvBackups.Items.Clear();
                if (currentPath != null)
                {
                    List<BackupEntry> entries = BackupHistory.List(currentPath);
                    for (int i = 0; i < entries.Count; i++)
                    {
                        BackupEntry entry = entries[i];
                        ListViewItem item = new ListViewItem(entry.Timestamp == DateTime.MinValue
                            ? String.Empty
                            : entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
                        item.SubItems.Add(entry.IsValid ? entry.KindLabel : "损坏");
                        item.SubItems.Add(FormatSize(entry.Size));
                        item.SubItems.Add(entry.IsValid
                            ? entry.Note
                            : "无法读取：" + entry.ValidationError);
                        item.Tag = entry;
                        lvBackups.Items.Add(item);
                        if (selectPath != null && String.Equals(entry.FilePath, selectPath, StringComparison.OrdinalIgnoreCase))
                            selectItem = item;
                    }
                }
                if (selectItem != null)
                {
                    selectItem.Selected = true;
                    selectItem.EnsureVisible();
                }
                lvBackups.EndUpdate();
            }
            finally
            {
                updatingBackupSelection = false;
            }
            BackupEntry selected = SelectedBackup();
            txtBackupNote.Text = selected != null ? selected.Note : String.Empty;
            UpdateHistoryButtons();
        }

        private BackupEntry SelectedBackup()
        {
            if (lvBackups == null || lvBackups.SelectedItems.Count == 0)
                return null;
            return lvBackups.SelectedItems[0].Tag as BackupEntry;
        }

        private void BackupSelection_Changed(object sender, EventArgs e)
        {
            if (updatingBackupSelection)
                return;
            BackupEntry entry = SelectedBackup();
            txtBackupNote.Text = entry != null ? entry.Note : String.Empty;
            UpdateHistoryButtons();
        }

        private void UpdateHistoryButtons()
        {
            if (btnSaveNote == null)
                return;
            BackupEntry entry = SelectedBackup();
            bool hasSave = save != null && currentPath != null;
            txtBackupNote.Enabled = entry != null && entry.IsValid;
            btnSaveNote.Enabled = entry != null && entry.IsValid;
            bool running = ProcessGuard.IsGameRunning();
            btnSnapshotNow.Enabled = hasSave && !running;
            btnRestoreSnapshot.Enabled =
                entry != null && entry.IsValid && hasSave && !running;
        }

        private void SaveBackupNote_Click(object sender, EventArgs e)
        {
            BackupEntry entry = SelectedBackup();
            if (entry == null)
            {
                MessageBox.Show(this, "请先在列表中选中一个快照。", "没有选中快照", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!entry.IsValid)
            {
                MessageBox.Show(this, "该快照已损坏，不能编辑备注。", "快照损坏", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                BackupHistory.SaveNote(entry.FilePath, txtBackupNote.Text);
                RefreshBackupList(entry.FilePath);
                SetState("已保存快照备注。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "保存备注失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SnapshotNow_Click(object sender, EventArgs e)
        {
            if (currentPath == null || save == null || loadedBytes == null)
            {
                MessageBox.Show(this, "请先读取存档。", "没有存档", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (IsGameRunning())
            {
                MessageBox.Show(this, "游戏正在运行，请先关闭游戏再创建快照。", "游戏未关闭", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                UpdateProcessState();
                return;
            }
            string note = PromptDialog.Ask(this, "立即备份当前存档", "为这份快照写一个备注（可留空，例如“Boss 前”）：", String.Empty);
            if (note == null)
                return;
            try
            {
                BackupEntry entry = BackupHistory.CreateSnapshot(currentPath, SnapshotKind.Manual, note);
                RefreshBackupList(entry.FilePath);
                SetState("已创建手动快照：" + entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "（备份的是磁盘上的当前存档，不含未保存的界面改动）。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "备份失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RestoreBackup_Click(object sender, EventArgs e)
        {
            BackupEntry entry = SelectedBackup();
            if (entry == null)
            {
                MessageBox.Show(this, "请先在列表中选中一个快照。", "没有选中快照", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!entry.IsValid)
            {
                MessageBox.Show(this, "该快照已损坏，无法安全恢复。", "快照损坏", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (currentPath == null || save == null)
            {
                MessageBox.Show(this, "请先读取存档。", "没有存档", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (IsGameRunning())
            {
                MessageBox.Show(this, "游戏正在运行，请先关闭游戏再恢复存档。", "游戏未关闭", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                SaveFile snapshot = SaveFile.Load(entry.FilePath);
                if (FilesEqual(currentPath, entry.FilePath))
                {
                    MessageBox.Show(this, "当前存档与该快照内容一致，无需恢复。", "无需恢复", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string notePart = String.IsNullOrEmpty(entry.Note) ? String.Empty : "\r\n备注：" + entry.Note;
                string dirtyPart = HasUnsavedChanges()
                    ? "\r\n\r\n当前界面有未保存改动，继续将丢弃这些改动。"
                    : String.Empty;
                DialogResult answer = MessageBox.Show(this,
                    "将用以下快照覆盖当前存档：\r\n" + entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "（" + entry.KindLabel + "）" + notePart +
                    "\r\n\r\n恢复前会先把当前存档另存为新的自动快照，可再次回退。" + dirtyPart + "\r\n\r\n是否继续？",
                    "恢复快照",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                    return;

                BackupHistory.CreateSnapshot(currentPath, SnapshotKind.Auto, "恢复前自动备份");
                SaveWriter.Write(snapshot, currentPath, loadedBytes);
                save = SaveFile.Load(currentPath);
                loadedBytes = save.ToArray();
                PopulateFields();
                RefreshBackupList();
                SetState("已恢复快照：" + entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "（恢复前状态已另存为自动快照）。");
                UpdateProcessState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "恢复失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static bool FilesEqual(string leftPath, string rightPath)
        {
            return BytesEqual(File.ReadAllBytes(leftPath), File.ReadAllBytes(rightPath));
        }

        private static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null)
                return false;
            if (left.Length != right.Length)
                return false;
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] != right[i])
                    return false;
            }
            return true;
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024)
                return bytes + " B";
            return (bytes / 1024.0).ToString("0.0") + " KB";
        }

        private void ProcessTimer_Tick(object sender, EventArgs e)
        {
            UpdateProcessState();
        }

        private void UpdateProcessState()
        {
            bool running = IsGameRunning();
            bool hasSave = save != null && currentPath != null;
            btnApply.Enabled = hasSave && !running;
            if (cmbSave != null)
                cmbSave.Enabled = !running;
            if (btnBrowse != null)
                btnBrowse.Enabled = !running;
            if (btnReload != null)
                btnReload.Enabled = !running;
            if (btnUndo != null)
                btnUndo.Enabled = !running;
            lblRunState.Text = running ? "● 游戏运行中，禁止加载、备份与写入" : "● 游戏未运行";
            lblRunState.ForeColor = running ? Color.Firebrick : Color.ForestGreen;
            if (btnRestoreSnapshot != null)
            {
                BackupEntry entry = SelectedBackup();
                btnSnapshotNow.Enabled = hasSave && !running;
                btnRestoreSnapshot.Enabled =
                    entry != null && entry.IsValid && hasSave && !running;
            }
        }

        private bool IsGameRunning()
        {
            return ProcessGuard.IsGameRunning();
        }

        private void SetState(string text)
        {
            lblSaveState.Text = text;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && storyToolTip != null)
            {
                storyToolTip.Dispose();
                storyToolTip = null;
            }
            base.Dispose(disposing);
        }

        private void SetNum(NumericUpDown number, int value)
        {
            if (value < number.Minimum)
                value = (int)number.Minimum;
            if (value > number.Maximum)
                value = (int)number.Maximum;
            number.Value = value;
        }
    }

    internal sealed class ChangePreviewDialog : Form
    {
        private ListView changeList;

        public ChangePreviewDialog(string savePath, IList<FieldChange> changes)
        {
            SuspendLayout();
            DpiLayout.PrepareForm(this);
            Text = "确认写入 — 改动预览";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(600, 452);
            MinimumSize = new Size(520, 360);
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Microsoft YaHei UI", 9F);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            Controls.Add(root);

            Label info = new Label();
            info.Dock = DockStyle.Fill;
            info.Text = "将写入：" + savePath + "\n共 " + changes.Count + " 项改动。确认后写入，并自动生成 .bak 与历史快照：";
            root.Controls.Add(info, 0, 0);

            ListView list = new ListView();
            changeList = list;
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.GridLines = true;
            list.HideSelection = false;
            list.MultiSelect = false;
            ColumnHeader projectColumn = list.Columns.Add("项目", 320);
            projectColumn.Tag = 320;
            ColumnHeader oldColumn = list.Columns.Add("原值", 100);
            oldColumn.Tag = 100;
            ColumnHeader newColumn = list.Columns.Add("新值", 100);
            newColumn.Tag = 100;
            for (int i = 0; i < changes.Count; i++)
            {
                FieldChange change = changes[i];
                ListViewItem item = new ListViewItem(change.Name);
                item.SubItems.Add(change.OldValue.ToString());
                item.SubItems.Add(change.NewValue.ToString());
                list.Items.Add(item);
            }
            root.Controls.Add(list, 0, 1);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.Margin = new Padding(0);
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.WrapContents = false;
            buttons.Padding = new Padding(0, 4, 0, 0);
            root.Controls.Add(buttons, 0, 2);

            Button ok = new Button();
            ok.Text = "写入存档";
            ok.Width = 104;
            ok.Height = 28;
            ok.DialogResult = DialogResult.OK;
            buttons.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Width = 84;
            cancel.Height = 28;
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
            ResumeLayout(false);
            PerformLayout();
            Load += delegate { DpiLayout.ApplyToForm(this); };
        }
    }

    internal static class PromptDialog
    {
        public static string Ask(IWin32Window owner, string title, string prompt, string initial)
        {
            TextBox text;
            using (Form form = CreateForm(title, prompt, initial, out text))
            {
                if (form.ShowDialog(owner) != DialogResult.OK)
                    return null;
                return text.Text.Trim();
            }
        }

        internal static Form CreateForm(string title, string prompt, string initial, out TextBox text)
        {
            Form form = new Form();
            form.SuspendLayout();
            DpiLayout.PrepareForm(form);
            form.Text = title;
            form.StartPosition = FormStartPosition.CenterParent;
            form.Font = new Font("Microsoft YaHei UI", 9F);
            form.ClientSize = new Size(420, 132);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MinimizeBox = false;
            form.MaximizeBox = false;
            form.ShowInTaskbar = false;

            Label label = new Label();
            label.Text = prompt;
            label.AutoSize = true;
            label.Location = new Point(14, 14);
            form.Controls.Add(label);

            text = new TextBox();
            text.Location = new Point(14, 44);
            text.Width = 390;
            text.MaxLength = 120;
            text.Text = initial ?? String.Empty;
            form.Controls.Add(text);

            Button ok = new Button();
            ok.Text = "确定";
            ok.Width = 84;
            ok.Height = 28;
            ok.Location = new Point(224, 90);
            ok.DialogResult = DialogResult.OK;
            form.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Width = 84;
            cancel.Height = 28;
            cancel.Location = new Point(320, 90);
            cancel.DialogResult = DialogResult.Cancel;
            form.Controls.Add(cancel);

            form.AcceptButton = ok;
            form.CancelButton = cancel;
            form.ResumeLayout(false);
            form.PerformLayout();
            form.Load += delegate { DpiLayout.ApplyToForm(form); };
            return form;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MainForm form = new MainForm();
            StartupOptions options = StartupOptionsParser.Parse(Environment.GetCommandLineArgs());
            form.ConfigureStartup(options.GameDirectory, options.TabIndex);
            Application.Run(form);
        }
    }
}
