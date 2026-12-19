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
        private static void SelectEquipmentChoice(ComboBox combo, int id)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                EquipmentChoice choice = combo.Items[i] as EquipmentChoice;
                if (choice != null && choice.Id == id)
                {
                    combo.SelectedItem = choice;
                    return;
                }
            }
            throw new InvalidDataException("装备下拉缺少编号 " + id);
        }

        private static void SelectStoryChoice(ComboBox combo, int value)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                StoryEnumOption option = combo.Items[i] as StoryEnumOption;
                if (option != null && option.Value == value)
                {
                    combo.SelectedItem = option;
                    return;
                }
            }
            throw new InvalidDataException("剧情物品下拉缺少取值 " + value);
        }

        private static object[] SnapshotCombatRow(DataGridView grid, int rowIndex)
        {
            object[] values = new object[12];
            for (int column = 1; column <= 12; column++)
                values[column - 1] = grid.Rows[rowIndex].Cells[column].Value;
            return values;
        }

        private static bool CombatRowMatches(DataGridView grid, int rowIndex, object[] values)
        {
            if (grid.Rows.Count <= rowIndex || values == null || values.Length != 12)
                return false;
            for (int column = 1; column <= 12; column++)
            {
                if (!Object.Equals(
                    grid.Rows[rowIndex].Cells[column].Value,
                    values[column - 1]))
                    return false;
            }
            return true;
        }

        private static void RestoreCombatRow(DataGridView grid, int rowIndex, object[] values)
        {
            for (int column = 1; column <= 12; column++)
                grid.Rows[rowIndex].Cells[column].Value = values[column - 1];
        }

        private static object[][] SnapshotCombatRows(DataGridView grid)
        {
            object[][] rows = new object[grid.Rows.Count][];
            for (int index = 0; index < grid.Rows.Count; index++)
                rows[index] = SnapshotCombatRow(grid, index);
            return rows;
        }

        private static bool CombatRowsMatch(DataGridView grid, object[][] rows)
        {
            if (rows == null || rows.Length != grid.Rows.Count)
                return false;
            for (int index = 0; index < rows.Length; index++)
            {
                if (!CombatRowMatches(grid, index, rows[index]))
                    return false;
            }
            return true;
        }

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
                StartupOptions options = StartupOptionsParser.Parse(new[] { "R2Trainer.exe", "--tab=story", "--game", "GameDir" });
                if (options.TabIndex != 3 || options.GameDirectory != "GameDir")
                    throw new InvalidDataException("命令行参数解析没有保留先出现的标签页。");
                StartupOptions reversed = StartupOptionsParser.Parse(new[] { "R2Trainer.exe", "--game", "GameDir", "--tab=checkup" });
                if (reversed.TabIndex != 4 || reversed.GameDirectory != "GameDir")
                    throw new InvalidDataException("命令行参数解析没有保留后出现的标签页。");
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
                    if (tabs == null || tabs.TabPages.Count != 7 ||
                        tabs.TabPages[2].Text != "装备与属性" || tabs.TabPages[3].Text != "剧情物品" ||
                        tabs.TabPages[4].Text != "体检与进度" || tabs.TabPages[5].Text != "高级变量" ||
                        tabs.TabPages[6].Text != "备份与恢复")
                        throw new InvalidDataException("标签页没有按预期创建。");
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

                    ComboBox equipChar = (ComboBox)typeof(MainForm).GetField("cmbEquipChar", privateInstance).GetValue(form);
                    ComboBox weaponCombo = (ComboBox)typeof(MainForm).GetField("cmbWeapon", privateInstance).GetValue(form);
                    ComboBox armorCombo = (ComboBox)typeof(MainForm).GetField("cmbArmor", privateInstance).GetValue(form);
                    ComboBox itemCombo = (ComboBox)typeof(MainForm).GetField("cmbItem", privateInstance).GetValue(form);
                    if (equipChar == null || weaponCombo == null || armorCombo == null || itemCombo == null)
                        throw new InvalidDataException("装备下拉控件缺失。");
                    equipChar.SelectedIndex = 0;

                    SelectEquipmentChoice(weaponCombo, 5);
                    if (Convert.ToInt32(grid.Rows[0].Cells[7].Value) != 5 ||
                        Convert.ToInt32(grid.Rows[0].Cells[8].Value) != 42 ||
                        Convert.ToInt32(grid.Rows[0].Cells[9].Value) != 5)
                        throw new InvalidDataException("武器选择没有同步联动数值。");
                    SelectEquipmentChoice(armorCombo, 4);
                    if (Convert.ToInt32(grid.Rows[0].Cells[10].Value) != 4 ||
                        Convert.ToInt32(grid.Rows[0].Cells[11].Value) != 30)
                        throw new InvalidDataException("防具选择没有同步联动数值。");
                    SelectEquipmentChoice(itemCombo, 3);
                    if (Convert.ToInt32(grid.Rows[0].Cells[12].Value) != 3 ||
                        Convert.ToInt32(grid.Rows[0].Cells[3].Value) != 17)
                        throw new InvalidDataException("饰品选择没有按原版规则调整六维。");

                    NumericUpDown returnWood = (NumericUpDown)typeof(MainForm).GetField("numReturnWood", privateInstance).GetValue(form);
                    ComboBox[] storyCombos = (ComboBox[])typeof(MainForm).GetField("storyCombos", privateInstance).GetValue(form);
                    Label progressLabel = (Label)typeof(MainForm).GetField("lblProgress", privateInstance).GetValue(form);
                    Label storyStage = (Label)typeof(MainForm).GetField("lblStoryStage", privateInstance).GetValue(form);
                    if (returnWood == null || storyCombos == null || progressLabel == null || storyStage == null || String.IsNullOrEmpty(storyStage.Text))
                        throw new InvalidDataException("剧情物品或进度控件缺失。");
                    if (returnWood.Maximum != 65535 || returnWood.Value != 150 || !progressLabel.Text.Contains("帰り木 150"))
                        throw new InvalidDataException("帰り木数量在载入时没有保留 16 位原值。");
                    if (typeof(MainForm).GetField("storyToolTip", privateInstance).GetValue(form) == null)
                        throw new InvalidDataException("剧情物品说明的 ToolTip 没有被窗体持有。");
                    returnWood.Value = 5;
                    int mimicIndex = StoryItemCatalog.IndexOfVar(GameVars.Mimic);
                    ComboBox mimicCombo = storyCombos[mimicIndex];
                    if (mimicCombo == null)
                        throw new InvalidDataException("ミミック枚举下拉缺失。");
                    SelectStoryChoice(mimicCombo, 2);
                    if (!progressLabel.Text.Contains("已完成母事件") || !progressLabel.Text.Contains("帰り木 5"))
                        throw new InvalidDataException("剧情物品修改未即时反映到进度概览。");

                    first.Level.Value = 20;
                    MethodInfo fixAll = typeof(MainForm).GetMethod("FixAll_Click", privateInstance);
                    if (fixAll == null)
                        throw new MissingMethodException("体检处理方法缺失。");
                    tabs.SelectedIndex = 4;
                    ListView issues = (ListView)typeof(MainForm).GetField("lvIssues", privateInstance).GetValue(form);
                    Label checkSummary = (Label)typeof(MainForm).GetField("lblCheckSummary", privateInstance).GetValue(form);
                    if (issues == null || issues.Items.Count == 0 || checkSummary == null || !checkSummary.Text.Contains("项问题"))
                        throw new InvalidDataException("体检没有识别出等级与成长不一致。");
                    fixAll.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (first.HpMax.Value != 78 || first.SpMax.Value != 150 ||
                        Convert.ToInt32(grid.Rows[0].Cells[1].Value) != 22 ||
                        Convert.ToInt32(grid.Rows[0].Cells[3].Value) != 24 ||
                        Convert.ToInt32(grid.Rows[0].Cells[6].Value) != 20)
                        throw new InvalidDataException("一键修复没有按原版成长/饰品规则补齐数值。");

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

                    object[] shielBeforeOverflow = SnapshotCombatRow(grid, 1);
                    grid.Rows[1].Cells[3].Value = 65534;
                    grid.Rows[1].Cells[6].Value = 65535;
                    grid.Rows[1].Cells[12].Value = 4;
                    MethodInfo applyBest = typeof(MainForm).GetMethod("ApplyBestLoadoutCore", privateInstance);
                    if (applyBest == null)
                        throw new MissingMethodException("MainForm", "ApplyBestLoadoutCore");
                    bool overflowRejected = false;
                    try
                    {
                        applyBest.Invoke(form, new object[] { 1 });
                    }
                    catch (TargetInvocationException ex)
                    {
                        overflowRejected = ex.InnerException is InvalidOperationException;
                    }
                    if (!overflowRejected ||
                        Convert.ToInt32(grid.Rows[1].Cells[3].Value) != 65534 ||
                        Convert.ToInt32(grid.Rows[1].Cells[6].Value) != 65535 ||
                        Convert.ToInt32(grid.Rows[1].Cells[12].Value) != 4)
                        throw new InvalidDataException("配装溢出失败时不应留下部分界面修改。");
                    RestoreCombatRow(grid, 1, shielBeforeOverflow);

                    grid.Rows[3].Cells[12].Value = 9;
                    object[] unknownItemRow = SnapshotCombatRow(grid, 3);
                    MethodInfo applyItem = typeof(MainForm).GetMethod(
                        "ApplyItemChangeCore",
                        privateInstance);
                    if (applyItem == null)
                        throw new MissingMethodException("MainForm", "ApplyItemChangeCore");
                    bool itemChangeRejected = false;
                    try
                    {
                        applyItem.Invoke(form, new object[] { 3, 3 });
                    }
                    catch (TargetInvocationException ex)
                    {
                        itemChangeRejected =
                            ex.InnerException is InvalidOperationException &&
                            ex.InnerException.Message.Contains("9") &&
                            ex.InnerException.Message.Contains("手动");
                    }
                    if (!itemChangeRejected ||
                        !CombatRowMatches(grid, 3, unknownItemRow))
                        throw new InvalidDataException("未知旧饰品的手动切换仍被自动处理或留下了部分修改。");

                    bool bestUnknownRejected = false;
                    try
                    {
                        applyBest.Invoke(form, new object[] { 3 });
                    }
                    catch (TargetInvocationException ex)
                    {
                        bestUnknownRejected =
                            ex.InnerException is InvalidOperationException &&
                            ex.InnerException.Message.Contains("9") &&
                            ex.InnerException.Message.Contains("手动");
                    }
                    if (!bestUnknownRejected ||
                        !CombatRowMatches(grid, 3, unknownItemRow))
                        throw new InvalidDataException("未知旧饰品的单角色配装仍被自动处理或留下了部分修改。");

                    object[][] allRowsBefore = SnapshotCombatRows(grid);
                    MethodInfo prepareAll = typeof(MainForm).GetMethod(
                        "PrepareBestLoadouts",
                        privateInstance);
                    if (prepareAll == null)
                        throw new MissingMethodException("MainForm", "PrepareBestLoadouts");
                    bool batchRejected = false;
                    string batchError = "没有抛出异常";
                    try
                    {
                        prepareAll.Invoke(form, null);
                    }
                    catch (TargetInvocationException ex)
                    {
                        batchError = ex.InnerException == null
                            ? "缺少内部异常"
                            : ex.InnerException.GetType().Name + "：" + ex.InnerException.Message;
                        batchRejected =
                            ex.InnerException is InvalidOperationException &&
                            ex.InnerException.Message.Contains("9");
                    }
                    if (!batchRejected || !CombatRowsMatch(grid, allRowsBefore))
                        throw new InvalidDataException(
                            "全员配装遇到未知旧饰品时仍写入了部分角色。rejected=" +
                            batchRejected + "，rowsMatch=" +
                            CombatRowsMatch(grid, allRowsBefore) + "，" + batchError);
                }

                string secondSlotPath = Path.Combine(args[0], "bsleep.asd");
                File.Copy(expectedSave, secondSlotPath, true);
                using (MainForm form = new MainForm())
                {
                    form.ConfigureStartup(args[0], 0);
                    MethodInfo load = typeof(MainForm).GetMethod(
                        "MainForm_Load",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    load.Invoke(form, new object[] { EventArgs.Empty, EventArgs.Empty });

                    BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                    CheckBox autoBattle = (CheckBox)typeof(MainForm)
                        .GetField("chkAutoBattle", privateInstance)
                        .GetValue(form);
                    DataGridView dirtyGrid = (DataGridView)typeof(MainForm)
                        .GetField("gridCombat", privateInstance)
                        .GetValue(form);
                    ComboBox saveSlots = (ComboBox)typeof(MainForm)
                        .GetField("cmbSave", privateInstance)
                        .GetValue(form);
                    MethodInfo reload = typeof(MainForm).GetMethod(
                        "Reload_Click",
                        privateInstance);
                    if (autoBattle == null || dirtyGrid == null ||
                        saveSlots == null || saveSlots.Items.Count != 2 ||
                        reload == null)
                        throw new MissingMemberException("MainForm", "未保存改动测试控件");

                    if (form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("刚加载存档时不应有未保存改动。");
                    autoBattle.Checked = true;
                    if (!form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("修改控件后没有识别出未保存改动。");
                    autoBattle.Checked = false;
                    if (form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("恢复原值后仍错误保留未保存状态。");
                    object originalCell = dirtyGrid.Rows[0].Cells[1].Value;
                    dirtyGrid.Rows[0].Cells[1].Value = "invalid";
                    if (!form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("非法输入没有按未保存草稿处理。");
                    dirtyGrid.Rows[0].Cells[1].Value = originalCell;
                    if (form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("恢复非法输入后仍保留未保存状态。");

                    autoBattle.Checked = true;
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Cancel);
                    saveSlots.SelectedIndex = 1;
                    if (saveSlots.SelectedIndex != 0 ||
                        !form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("取消槽位切换后没有恢复旧槽位和草稿。");

                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Discard);
                    saveSlots.SelectedIndex = 1;
                    if (saveSlots.SelectedIndex != 1 ||
                        form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("放弃改动后没有完成槽位切换。");
                    saveSlots.SelectedIndex = 0;

                    autoBattle.Checked = true;
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Cancel);
                    reload.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (!autoBattle.Checked || !form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("取消转换没有保留未保存草稿。");

                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Discard);
                    reload.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (autoBattle.Checked || form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("放弃改动后没有重新加载基线。");

                    autoBattle.Checked = true;
                    bool saveCalled = false;
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Save);
                    form.SetSaveForUnsavedPromptForTest(delegate
                    {
                        saveCalled = true;
                        return false;
                    });
                    reload.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (!saveCalled || !autoBattle.Checked || !form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("保存失败后仍继续执行了转换。");

                    saveCalled = false;
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Save);
                    form.SetSaveForUnsavedPromptForTest(delegate
                    {
                        saveCalled = true;
                        return true;
                    });
                    reload.Invoke(form, new object[] { null, EventArgs.Empty });
                    if (!saveCalled || autoBattle.Checked || form.HasUnsavedChangesForTest())
                        throw new InvalidDataException("保存成功后没有继续执行转换。");

                    autoBattle.Checked = true;
                    MethodInfo closing = typeof(MainForm).GetMethod(
                        "MainForm_FormClosing",
                        privateInstance);
                    if (closing == null)
                        throw new MissingMethodException("MainForm", "MainForm_FormClosing");
                    FormClosingEventArgs cancelArgs = new FormClosingEventArgs(
                        CloseReason.UserClosing,
                        false);
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Cancel);
                    closing.Invoke(form, new object[] { form, cancelArgs });
                    if (!cancelArgs.Cancel)
                        throw new InvalidDataException("取消关闭时窗体没有被保留。");

                    FormClosingEventArgs discardArgs = new FormClosingEventArgs(
                        CloseReason.UserClosing,
                        false);
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Discard);
                    closing.Invoke(form, new object[] { form, discardArgs });
                    if (discardArgs.Cancel)
                        throw new InvalidDataException("放弃改动后关闭仍被错误阻止。");
                }
                File.Delete(secondSlotPath);

                string corruptGameDir = Path.Combine(args[0], "ui-corrupt-snapshots");
                string corruptSave = Path.Combine(corruptGameDir, "asleep.asd");
                string corruptBackupDir = BackupHistory.GetBackupDirectory(corruptSave);
                string corruptSnapshot = Path.Combine(
                    corruptBackupDir,
                    "original-20200101-000000-000.asd");
                Directory.CreateDirectory(corruptBackupDir);
                File.Copy(expectedSave, corruptSave, true);
                File.WriteAllBytes(corruptSnapshot, new byte[64]);
                try
                {
                    using (MainForm form = new MainForm())
                    {
                        form.ConfigureStartup(corruptGameDir, 0);
                        MethodInfo load = typeof(MainForm).GetMethod(
                            "MainForm_Load",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        load.Invoke(form, new object[] { EventArgs.Empty, EventArgs.Empty });

                        BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                        ListView backups = (ListView)typeof(MainForm)
                            .GetField("lvBackups", privateInstance)
                            .GetValue(form);
                        TextBox note = (TextBox)typeof(MainForm)
                            .GetField("txtBackupNote", privateInstance)
                            .GetValue(form);
                        Button saveNote = (Button)typeof(MainForm)
                            .GetField("btnSaveNote", privateInstance)
                            .GetValue(form);
                        Button restore = (Button)typeof(MainForm)
                            .GetField("btnRestoreSnapshot", privateInstance)
                            .GetValue(form);
                        if (backups == null || note == null ||
                            saveNote == null || restore == null ||
                            backups.Items.Count != 1)
                            throw new InvalidDataException("损坏快照界面夹具没有正确加载。");

                        ListViewItem item = backups.Items[0];
                        if (item.SubItems[1].Text != "损坏" ||
                            !item.SubItems[3].Text.StartsWith("无法读取：", StringComparison.Ordinal))
                            throw new InvalidDataException("损坏快照没有在列表中显示为不可用并附带原因。");
                        item.Selected = true;
                        MethodInfo updateButtons = typeof(MainForm).GetMethod(
                            "UpdateHistoryButtons",
                            privateInstance);
                        updateButtons.Invoke(form, null);
                        if (note.Enabled || saveNote.Enabled || restore.Enabled)
                            throw new InvalidDataException("损坏快照仍允许编辑备注或恢复。");
                    }
                }
                finally
                {
                    if (Directory.Exists(corruptGameDir))
                        Directory.Delete(corruptGameDir, true);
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
