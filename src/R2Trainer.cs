using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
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

    internal sealed class CharacterFields
    {
        public NumericUpDown Level;
        public NumericUpDown Hp;
        public NumericUpDown HpMax;
        public NumericUpDown Sp;
        public NumericUpDown SpMax;
        public NumericUpDown Exp;
    }

    internal sealed class MainForm : Form
    {
        private const string AppVersion = "1.0.0";

        private TextBox txtGameDir;
        private ComboBox cmbSave;
        private TabControl tabs;
        private Label lblSaveState;
        private Label lblRunState;
        private Button btnApply;
        private Button btnUndo;
        private Button btnReload;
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

        private SaveFile save;
        private string currentPath;
        private bool scanning;
        private string startupGameDir = String.Empty;
        private int startupTab;

        public MainForm()
        {
            BuildUi();
            Load += MainForm_Load;
        }

        private void BuildUi()
        {
            Text = "兰斯2 存档修改器 " + AppVersion;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(860, 650);
            MinimumSize = new Size(780, 560);
            Font = new Font("Microsoft YaHei UI", 9F);
            AutoScaleMode = AutoScaleMode.Dpi;

            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 3;
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 106F));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            Controls.Add(shell);

            Panel top = new Panel();
            top.Dock = DockStyle.Fill;
            top.Padding = new Padding(10, 8, 10, 4);
            shell.Controls.Add(top, 0, 0);

            Label gameLabel = new Label();
            gameLabel.Text = "游戏目录";
            gameLabel.AutoSize = true;
            gameLabel.Location = new Point(10, 14);
            top.Controls.Add(gameLabel);

            txtGameDir = new TextBox();
            txtGameDir.Location = new Point(80, 11);
            txtGameDir.Width = 645;
            txtGameDir.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            top.Controls.Add(txtGameDir);

            Button browse = new Button();
            browse.Text = "浏览...";
            browse.Location = new Point(735, 9);
            browse.Width = 105;
            browse.Height = 27;
            browse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            browse.Click += Browse_Click;
            top.Controls.Add(browse);

            Label saveLabel = new Label();
            saveLabel.Text = "存档槽";
            saveLabel.AutoSize = true;
            saveLabel.Location = new Point(10, 51);
            top.Controls.Add(saveLabel);

            cmbSave = new ComboBox();
            cmbSave.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSave.Location = new Point(80, 48);
            cmbSave.Width = 645;
            cmbSave.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            cmbSave.SelectedIndexChanged += SaveSlot_Changed;
            top.Controls.Add(cmbSave);

            btnReload = new Button();
            btnReload.Text = "重新读取";
            btnReload.Location = new Point(735, 46);
            btnReload.Width = 105;
            btnReload.Height = 27;
            btnReload.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnReload.Click += Reload_Click;
            top.Controls.Add(btnReload);

            lblSaveState = new Label();
            lblSaveState.Text = "尚未读取存档";
            lblSaveState.AutoSize = true;
            lblSaveState.Location = new Point(10, 82);
            top.Controls.Add(lblSaveState);

            lblRunState = new Label();
            lblRunState.Text = "";
            lblRunState.AutoSize = true;
            lblRunState.Location = new Point(490, 82);
            lblRunState.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            top.Controls.Add(lblRunState);

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            shell.Controls.Add(tabs, 0, 1);

            TabPage common = new TabPage("常用");
            tabs.TabPages.Add(common);
            BuildCommonTab(common);

            TabPage charactersTab = new TabPage("角色");
            tabs.TabPages.Add(charactersTab);
            BuildCharacterTab(charactersTab);

            TabPage combatTab = new TabPage("战斗属性");
            tabs.TabPages.Add(combatTab);
            BuildCombatTab(combatTab);

            TabPage advanced = new TabPage("高级变量");
            tabs.TabPages.Add(advanced);
            BuildAdvancedTab(advanced);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            bottom.Padding = new Padding(10, 8, 10, 8);
            shell.Controls.Add(bottom, 0, 2);

            Label warning = new Label();
            warning.Text = "写入前请关闭游戏；程序会自动备份当前存档。";
            warning.AutoSize = true;
            warning.Location = new Point(10, 18);
            bottom.Controls.Add(warning);

            btnUndo = new Button();
            btnUndo.Text = "撤销上次备份";
            btnUndo.Width = 115;
            btnUndo.Height = 30;
            btnUndo.Location = new Point(615, 12);
            btnUndo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnUndo.Click += Undo_Click;
            bottom.Controls.Add(btnUndo);

            btnApply = new Button();
            btnApply.Text = "应用并保存";
            btnApply.Width = 115;
            btnApply.Height = 30;
            btnApply.Location = new Point(735, 12);
            btnApply.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnApply.Click += Apply_Click;
            bottom.Controls.Add(btnApply);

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
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 180F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 130F));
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
        }

        private void BuildMoneyBox(GroupBox box)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(12);
            layout.ColumnCount = 2;
            layout.RowCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            box.Controls.Add(layout);

            layout.Controls.Add(MakeLabel("金钱 VAR94"), 0, 0);
            numMoney = MakeNumber();
            layout.Controls.Add(numMoney, 1, 0);

            layout.Controls.Add(MakeLabel("副金钱 VAR198"), 0, 1);
            numMoney2 = MakeNumber();
            layout.Controls.Add(numMoney2, 1, 1);
        }

        private void BuildItemBox(GroupBox box)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(12);
            layout.ColumnCount = 2;
            layout.RowCount = 3;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            box.Controls.Add(layout);

            string[] labels = { "回复道具 VAR95", "糖果 VAR241", "元气药 VAR243" };
            NumericUpDown[] fields = new NumericUpDown[3];
            for (int i = 0; i < 3; i++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
                layout.Controls.Add(MakeLabel(labels[i]), 0, i);
                fields[i] = MakeNumber();
                layout.Controls.Add(fields[i], 1, i);
            }
            numItem1 = fields[0];
            numItem2 = fields[1];
            numItem3 = fields[2];
        }

        private void BuildQuickBox(GroupBox box)
        {
            FlowLayoutPanel layout = new FlowLayoutPanel();
            layout.Dock = DockStyle.Fill;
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
            GroupBox box = new GroupBox();
            box.Text = "角色属性（16 位变量，写入前请确认游戏已关闭）";
            box.Dock = DockStyle.Fill;
            box.Padding = new Padding(12);
            page.Controls.Add(box);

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

                layout.Controls.Add(fields.Level, 1, r + 1);
                layout.Controls.Add(fields.Hp, 2, r + 1);
                layout.Controls.Add(fields.HpMax, 3, r + 1);
                layout.Controls.Add(fields.Sp, 4, r + 1);
                layout.Controls.Add(fields.SpMax, 5, r + 1);
                layout.Controls.Add(fields.Exp, 6, r + 1);
            }

            Label note = new Label();
            note.Text = "提示：只改当前 HP/SP 最安全；等级和上限改动可能影响战斗数值计算。";
            note.AutoSize = true;
            layout.SetColumnSpan(note, 7);
            layout.Controls.Add(note, 0, 6);
        }

        private void BuildCombatTab(TabPage page)
        {
            GroupBox box = new GroupBox();
            box.Text = "战斗属性 / 装备编号（16 位变量）";
            box.Dock = DockStyle.Fill;
            box.Padding = new Padding(10);
            page.Controls.Add(box);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.RowCount = 2;
            layout.ColumnCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            box.Controls.Add(layout);

            Label note = new Label();
            note.Text = "装备和物品列是游戏内部编号；不知道编号时只改命中、回避、破坏、耐久即可。";
            note.AutoSize = true;
            note.Margin = new Padding(3, 8, 3, 3);
            layout.Controls.Add(note, 0, 0);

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
            layout.Controls.Add(gridCombat, 0, 1);
        }

        private void AddCombatColumn(string header, int width, bool readOnly)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.HeaderText = header;
            column.Width = width;
            column.ReadOnly = readOnly;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            gridCombat.Columns.Add(column);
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
            listBox.Controls.Add(listTop);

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

        private void Browse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择包含 RANCE2.exe 和 .ALD 文件的游戏目录";
                dialog.SelectedPath = txtGameDir.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    txtGameDir.Text = dialog.SelectedPath;
                    ScanSlots();
                }
            }
        }

        private void ScanSlots()
        {
            if (scanning)
                return;
            scanning = true;
            try
            {
                cmbSave.Items.Clear();
                string directory = txtGameDir.Text.Trim();
                if (directory.Length == 0)
                {
                    SetState("请先选择包含 RANCE2.exe 的游戏目录。");
                    save = null;
                    currentPath = null;
                    UpdateProcessState();
                    return;
                }
                if (!Directory.Exists(directory))
                {
                    SetState("找不到游戏目录：" + directory);
                    save = null;
                    currentPath = null;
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
                    currentPath = null;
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
            if (!scanning)
                LoadCurrentSave();
        }

        private void Reload_Click(object sender, EventArgs e)
        {
            LoadCurrentSave();
        }

        private void LoadCurrentSave()
        {
            SlotInfo slot = cmbSave.SelectedItem as SlotInfo;
            if (slot == null)
                return;

            try
            {
                save = SaveFile.Load(slot.Path);
                currentPath = slot.Path;
                PopulateFields();
                SetState("已读取 " + Path.GetFileName(slot.Path) + "（页 0，变量数 " + save.ValueCount + "）");
                UpdateProcessState();
            }
            catch (Exception ex)
            {
                save = null;
                currentPath = null;
                SetState("读取失败：" + ex.Message);
                UpdateProcessState();
                MessageBox.Show(this, ex.Message, "读取失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateFields()
        {
            SetNum(numMoney, save.Get(GameVars.Money));
            SetNum(numMoney2, save.Get(GameVars.Money2));
            SetNum(numItem1, save.Get(GameVars.Item1));
            SetNum(numItem2, save.Get(GameVars.Item2));
            SetNum(numItem3, save.Get(GameVars.Item3));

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
            if (save == null || currentPath == null)
            {
                MessageBox.Show(this, "请先读取存档。", "没有存档", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (IsGameRunning())
            {
                MessageBox.Show(this, "游戏正在运行，请先关闭游戏再写入存档。", "游戏未关闭", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            for (int i = 0; i < GameVars.Characters.Length; i++)
            {
                CharacterFields fields = characters[i];
                if (fields.Hp.Value > fields.HpMax.Value)
                {
                    MessageBox.Show(this, GameVars.Characters[i].Name + " 的当前 HP 大于上限。", "数值无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (fields.Sp.Value > fields.SpMax.Value)
                {
                    MessageBox.Show(this, GameVars.Characters[i].Name + " 的当前 SP 大于上限。", "数值无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            DialogResult answer = MessageBox.Show(this,
                "将把界面数值写入：\r\n" + currentPath + "\r\n\r\n原文件会备份为 .bak，是否继续？",
                "确认写入",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
                return;

            try
            {
                ReadUiIntoMemory();
                WriteSaveWithBackup();
                save = SaveFile.Load(currentPath);
                PopulateFields();
                SetState("保存成功：" + Path.GetFileName(currentPath) + "（备份 " + Path.GetFileName(currentPath) + ".bak）");
                UpdateProcessState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReadUiIntoMemory()
        {
            save.Set(GameVars.Money, (int)numMoney.Value);
            save.Set(GameVars.Money2, (int)numMoney2.Value);
            save.Set(GameVars.Item1, (int)numItem1.Value);
            save.Set(GameVars.Item2, (int)numItem2.Value);
            save.Set(GameVars.Item3, (int)numItem3.Value);

            for (int i = 0; i < GameVars.Characters.Length; i++)
            {
                CharacterDef def = GameVars.Characters[i];
                CharacterFields fields = characters[i];
                save.Set(def.Level, (int)fields.Level.Value);
                save.Set(def.Hp, (int)fields.Hp.Value);
                save.Set(def.HpMax, (int)fields.HpMax.Value);
                save.Set(def.Sp, (int)fields.Sp.Value);
                save.Set(def.SpMax, (int)fields.SpMax.Value);
                save.Set(def.Exp, (int)fields.Exp.Value);

                DataGridViewRow row = gridCombat.Rows[i];
                save.Set(def.Attack, GridInt(row, 1));
                save.Set(def.Evade, GridInt(row, 2));
                save.Set(def.Damage, GridInt(row, 3));
                save.Set(def.Endurance, GridInt(row, 4));
                save.Set(def.Knowledge, GridInt(row, 5));
                save.Set(def.Luck, GridInt(row, 6));
                save.Set(def.Weapon, GridInt(row, 7));
                save.Set(def.WeaponDamage, GridInt(row, 8));
                save.Set(def.Stamina, GridInt(row, 9));
                save.Set(def.Armor, GridInt(row, 10));
                save.Set(def.Defense, GridInt(row, 11));
                save.Set(def.Item, GridInt(row, 12));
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

        private void WriteSaveWithBackup()
        {
            SaveWriter.Write(save, currentPath);
        }

        private void Undo_Click(object sender, EventArgs e)
        {
            if (currentPath == null)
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

            if (MessageBox.Show(this, "用备份覆盖当前存档？", "撤销修改", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                SaveFile.ValidateFile(backup);
                File.Copy(backup, currentPath, true);
                save = SaveFile.Load(currentPath);
                PopulateFields();
                SetState("已从 .bak 恢复。");
                UpdateProcessState();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "恢复失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ProcessTimer_Tick(object sender, EventArgs e)
        {
            UpdateProcessState();
        }

        private void UpdateProcessState()
        {
            bool running = IsGameRunning();
            btnApply.Enabled = save != null && currentPath != null && !running;
            lblRunState.Text = running ? "● 游戏运行中，禁止写入" : "● 游戏未运行";
            lblRunState.ForeColor = running ? Color.Firebrick : Color.ForestGreen;
        }

        private bool IsGameRunning()
        {
            Process[] processes = null;
            try
            {
                processes = Process.GetProcessesByName("RANCE2");
                return processes.Length > 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (processes != null)
                {
                    for (int i = 0; i < processes.Length; i++)
                        processes[i].Dispose();
                }
            }
        }

        private void SetState(string text)
        {
            lblSaveState.Text = text;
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

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MainForm form = new MainForm();
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--game" && i + 1 < args.Length)
                    form.ConfigureStartup(args[++i], 0);
                else if (args[i] == "--tab=combat")
                    form.ConfigureStartup(null, 2);
                else if (args[i] == "--tab=advanced")
                    form.ConfigureStartup(null, 3);
            }
            Application.Run(form);
        }
    }
}
