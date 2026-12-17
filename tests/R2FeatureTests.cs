using System;
using System.Collections.Generic;
using System.IO;

namespace R2Trainer.Tests
{
    internal static class FeatureTests
    {
        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception("ASSERT FAILED: " + message);
        }

        private static int Main(string[] args)
        {
            if (args.Length != 2)
            {
                Console.Error.WriteLine("Usage: R2FeatureTests <gameDir> <syntheticSave>");
                return 2;
            }

            string tempRoot = Path.Combine(Path.GetTempPath(), "r2-trainer-feature-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempRoot);
                TestGrowthRules();
                Console.WriteLine("growth.rules=OK");
                TestSaveDiff(args[1]);
                Console.WriteLine("save.diff=OK");
                TestBackupHistory(tempRoot, args[1]);
                Console.WriteLine("backup.history=OK");
                Console.WriteLine("features=OK");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAILED: " + ex.Message);
                return 1;
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempRoot))
                        Directory.Delete(tempRoot, true);
                }
                catch
                {
                }
            }
        }

        private static void TestGrowthRules()
        {
            GrowthState state = new GrowthState
            {
                Level = 10,
                Exp = 300,
                HpMax = 28,
                SpMax = 100,
                Attack = 12,
                Evade = 12,
                Damage = 12,
                Endurance = 10,
                Knowledge = 10,
                Luck = 10
            };

            Assert(GrowthRules.LevelUpCost(10) == 100, "level 10 cost");
            Assert(GrowthRules.LevelUpCost(15) == 600, "level 15 cost");
            Assert(GrowthRules.AvailableLevelUps(state) == 2, "300 exp should allow 2 level-ups");

            GrowthState one = GrowthRules.NaturalLevelUp(state);
            Assert(one.Level == 11 && one.Exp == 200, "natural level-up level/exp");
            Assert(one.HpMax == 33 && one.SpMax == 105, "natural level-up hp/sp max");
            Assert(one.Attack == 13 && one.Evade == 13 && one.Damage == 13 &&
                one.Endurance == 11 && one.Knowledge == 11 && one.Luck == 11, "natural level-up stats");
            Assert(state.Level == 10 && state.Exp == 300 && state.HpMax == 28, "input state must not be mutated");

            GrowthState jump = GrowthRules.JumpToLevel(state, 13);
            Assert(jump.Level == 13 && jump.Exp == 0, "jump level/exp");
            Assert(jump.HpMax == 43 && jump.SpMax == 115, "jump hp/sp max");
            Assert(jump.Attack == 15 && jump.Evade == 15 && jump.Damage == 15 &&
                jump.Endurance == 13 && jump.Knowledge == 13 && jump.Luck == 13, "jump stats");

            bool threw = false;
            try
            {
                GrowthRules.JumpToLevel(state, 10);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }
            Assert(threw, "jump to same level must fail");

            GrowthState poor = state.Clone();
            poor.Exp = 30;
            GrowthState filled = GrowthRules.FillExpForNext(poor);
            Assert(filled.Exp == 100 && filled.Level == 10, "fill exp for next level");

            GrowthState alreadyEnough = GrowthRules.FillExpForNext(state);
            Assert(alreadyEnough.Exp == 300, "fill exp should not lower existing exp");

            GrowthState nearCap = state.Clone();
            nearCap.HpMax = 65530;
            Assert(GrowthRules.MaxTargetLevel(nearCap) == 11, "max target should respect hp cap");
            threw = false;
            try
            {
                GrowthRules.JumpToLevel(nearCap, 12);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }
            Assert(threw, "jump beyond 16-bit cap must fail");

            GrowthState high = state.Clone();
            high.Level = 700;
            high.Exp = 65535;
            Assert(GrowthRules.AvailableLevelUps(high) == 0, "cost above 65535 cannot be paid with 16-bit exp");
        }

        private static FieldChange FindChange(List<FieldChange> changes, int index)
        {
            for (int i = 0; i < changes.Count; i++)
            {
                if (changes[i].Index == index)
                    return changes[i];
            }
            return null;
        }

        private static void TestSaveDiff(string savePath)
        {
            SaveFile original = SaveFile.Load(savePath);
            SaveFile next = original.Clone();
            next.Set(GameVars.Money, 60000);
            next.Set(GameVars.AutoBattle, 1);
            next.Set(GameVars.Characters[0].Attack, original.Get(GameVars.Characters[0].Attack) + 1);
            next.Set(5000, 123);

            List<FieldChange> changes = SaveDiff.Compute(original, next, GameVars.GetFieldLabels());
            Assert(changes.Count == 4, "expected 4 diff entries, got " + changes.Count);
            FieldChange money = FindChange(changes, GameVars.Money);
            Assert(money != null && money.Name.Contains("钱包 A") && money.NewValue == 60000, "money diff");
            FieldChange auto = FindChange(changes, GameVars.AutoBattle);
            Assert(auto != null && auto.Name == "省时：自动战斗", "auto battle diff");
            FieldChange attack = FindChange(changes, GameVars.Characters[0].Attack);
            Assert(attack != null && attack.Name.Contains("命中"), "character stat diff");
            FieldChange unknown = FindChange(changes, 5000);
            Assert(unknown != null && unknown.Name == "VAR5000", "unknown var diff");
            Assert(original.Get(GameVars.Money) == 240, "clone must not mutate original");
            Assert(SaveDiff.Compute(original, original.Clone(), GameVars.GetFieldLabels()).Count == 0, "no change should yield empty diff");
        }

        private static BackupEntry FindEntry(List<BackupEntry> entries, string path)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (String.Equals(entries[i].FilePath, path, StringComparison.OrdinalIgnoreCase))
                    return entries[i];
            }
            return null;
        }

        private static void TestBackupHistory(string tempRoot, string savePath)
        {
            string gameDir = Path.Combine(tempRoot, "game");
            Directory.CreateDirectory(gameDir);
            string save = Path.Combine(gameDir, "asleep.asd");
            File.Copy(savePath, save, true);

            BackupEntry original = BackupHistory.CreateSnapshot(save, SnapshotKind.Auto, String.Empty);
            Assert(original.Kind == SnapshotKind.Original, "first snapshot should be original");
            Assert(SaveFile.Load(original.FilePath).Get(GameVars.Money) == 240, "original snapshot content");
            Assert(BackupHistory.GetBackupDirectory(save) == Path.Combine(Path.Combine(gameDir, "backups"), "asleep"), "backup directory layout");

            SaveFile firstState = SaveFile.Load(save);
            firstState.Set(GameVars.Money, 111);
            SaveWriter.Write(firstState, save);

            BackupEntry manual = BackupHistory.CreateSnapshot(save, SnapshotKind.Manual, "Boss 前");
            Assert(manual.Kind == SnapshotKind.Manual && manual.Note == "Boss 前", "manual snapshot with note");
            Assert(SaveFile.Load(manual.FilePath).Get(GameVars.Money) == 111, "manual snapshot content");

            SaveFile secondState = SaveFile.Load(save);
            secondState.Set(GameVars.Money, 222);
            SaveWriter.Write(secondState, save);
            BackupEntry auto = BackupHistory.CreateSnapshot(save, SnapshotKind.Auto, "第二次改动前");
            Assert(auto.Kind == SnapshotKind.Auto && auto.Note == "第二次改动前", "auto snapshot with note");

            List<BackupEntry> entries = BackupHistory.List(save);
            Assert(entries.Count == 3, "expected 3 snapshots, got " + entries.Count);
            Assert(entries[0].FilePath == auto.FilePath, "newest snapshot should sort first");
            Assert(entries[entries.Count - 1].Kind == SnapshotKind.Original, "original should be retained");

            BackupHistory.SaveNote(manual.FilePath, "Boss 战前");
            entries = BackupHistory.List(save);
            BackupEntry updated = FindEntry(entries, manual.FilePath);
            Assert(updated != null && updated.Note == "Boss 战前", "note persistence");

            for (int i = 0; i < 24; i++)
                BackupHistory.CreateSnapshot(save, SnapshotKind.Auto, "批量 " + i);

            entries = BackupHistory.List(save);
            int autoCount = 0;
            int manualCount = 0;
            int originalCount = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Kind == SnapshotKind.Auto)
                    autoCount++;
                else if (entries[i].Kind == SnapshotKind.Manual)
                    manualCount++;
                else
                    originalCount++;
            }
            Assert(autoCount == BackupHistory.MaxAutoSnapshots, "auto snapshots should be pruned to limit, got " + autoCount);
            Assert(manualCount == 1 && originalCount == 1, "manual and original snapshots must be kept");
            Assert(FindEntry(entries, original.FilePath) != null, "original snapshot file must remain");
            Assert(FindEntry(entries, manual.FilePath) != null, "manual snapshot file must remain");
        }
    }
}
