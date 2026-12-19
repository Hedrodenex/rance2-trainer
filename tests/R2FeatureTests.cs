using System;
using System.Collections.Generic;
using System.Diagnostics;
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
                TestMalformedSave(tempRoot, args[1]);
                Console.WriteLine("save.validation=OK");
                TestProcessGuard();
                Console.WriteLine("process.guard=OK");
                TestWriterAndRestore(tempRoot, args[1]);
                Console.WriteLine("writer.restore=OK");
                TestBackupHistory(tempRoot, args[1]);
                Console.WriteLine("backup.history=OK");
                TestCorruptSnapshotHandling(tempRoot, args[1]);
                Console.WriteLine("backup.validation=OK");
                TestEquipmentCatalog();
                Console.WriteLine("equipment.catalog=OK");
                TestItemChangeRules();
                Console.WriteLine("equipment.itemChange=OK");
                TestDiagnostics();
                Console.WriteLine("diagnostics=OK");
                TestProgress(args[1]);
                Console.WriteLine("progress.rules=OK");
                TestStoryCatalog();
                Console.WriteLine("story.catalog=OK");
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

        private static void AssertInvalidData(Action action, string message)
        {
            bool threw = false;
            try
            {
                action();
            }
            catch (InvalidDataException)
            {
                threw = true;
            }
            Assert(threw, message);
        }

        private static void WriteInt32(byte[] buffer, int offset, int value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            Array.Copy(bytes, 0, buffer, offset, bytes.Length);
        }

        private static void AssertInvalidMutation(
            string tempRoot,
            string name,
            byte[] valid,
            Action<byte[]> mutate,
            string message)
        {
            byte[] bytes = (byte[])valid.Clone();
            mutate(bytes);
            string path = Path.Combine(tempRoot, name);
            File.WriteAllBytes(path, bytes);
            AssertInvalidData(delegate { SaveFile.Load(path); }, message);
        }

        private static void TestMalformedSave(string tempRoot, string savePath)
        {
            byte[] valid = File.ReadAllBytes(savePath);
            int stackOffset = BitConverter.ToInt32(valid, SaveFile.StackInfoOffset);
            int stringOffset = BitConverter.ToInt32(valid, SaveFile.StringVarsOffset);
            int pageOffset = BitConverter.ToInt32(valid, SaveFile.VarSysOffset);

            AssertInvalidMutation(
                tempRoot,
                "missing-stack.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, SaveFile.StackInfoOffset, 0);
                },
                "missing call stack region must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "bad-stack-offset.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, SaveFile.StackInfoOffset, 0x7FFFFFF0);
                },
                "oversized call stack offset must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "bad-stack-size.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, stackOffset, valid.Length);
                },
                "oversized call stack length must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "missing-strings.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, SaveFile.StringVarsOffset, 0);
                },
                "missing string variable region must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "string-count-mismatch.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, stringOffset + 4, 1);
                },
                "string count larger than stored NUL-terminated values must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "string-extra-bytes.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, stringOffset, 1);
                },
                "undeclared trailing bytes in string variable region must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "string-missing-nul.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, stringOffset, 3);
                    WriteInt32(bytes, stringOffset + 4, 1);
                    bytes[stringOffset + 16] = (byte)'a';
                    bytes[stringOffset + 17] = (byte)'b';
                    bytes[stringOffset + 18] = (byte)'c';
                },
                "string value without a terminating NUL must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "overlapping-regions.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, SaveFile.StringVarsOffset, stackOffset);
                },
                "overlapping stored regions must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "bad-page-offset.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, SaveFile.VarSysOffset, 0x7FFFFFF0);
                },
                "oversized page offset must fail with InvalidDataException");
            AssertInvalidMutation(
                tempRoot,
                "bad-page-number.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, pageOffset + 4, 1);
                },
                "page number mismatch must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "odd-size.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, pageOffset, 3);
                },
                "odd variable page size must be rejected");
            AssertInvalidMutation(
                tempRoot,
                "short-page.asd",
                valid,
                delegate(byte[] bytes)
                {
                    WriteInt32(bytes, pageOffset, 253 * 2);
                },
                "page zero with fewer than 254 values must be rejected");

            SaveFile normal = SaveFile.Load(savePath);
            Assert(normal.ValueCount == 65536 && normal.Get(GameVars.Money) == 240,
                "valid fixture must continue to parse");

            byte[] oddPage = new byte[valid.Length + 1];
            Array.Copy(valid, oddPage, valid.Length);
            int pageLength = 16 + BitConverter.ToInt32(valid, pageOffset);
            Buffer.BlockCopy(valid, pageOffset, oddPage, pageOffset + 1, pageLength);
            WriteInt32(oddPage, SaveFile.VarSysOffset, pageOffset + 1);
            string oddPagePath = Path.Combine(tempRoot, "odd-page-offset.asd");
            File.WriteAllBytes(oddPagePath, oddPage);
            SaveFile odd = SaveFile.Load(oddPagePath);
            Assert(odd.PageOffset == pageOffset + 1 && (odd.PageOffset & 1) == 1 &&
                odd.Get(GameVars.Money) == 240,
                "odd page offset used by real saves must remain valid");

            int extraPageOffset = valid.Length;
            byte[] withExtraPage = new byte[valid.Length + 16 + 4 + 7];
            Array.Copy(valid, withExtraPage, valid.Length);
            WriteInt32(withExtraPage, SaveFile.VarSysOffset + 4, extraPageOffset);
            WriteInt32(withExtraPage, extraPageOffset, 4);
            WriteInt32(withExtraPage, extraPageOffset + 4, 1);
            string extraPagePath = Path.Combine(tempRoot, "extra-page.asd");
            File.WriteAllBytes(extraPagePath, withExtraPage);
            SaveFile extra = SaveFile.Load(extraPagePath);
            Assert(extra.Get(GameVars.Money) == 240,
                "valid unknown extra pages and trailing bytes must be accepted");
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
            Assert(original.IsValid && String.IsNullOrEmpty(original.ValidationError),
                "new original snapshot should validate");
            Assert(SaveFile.Load(original.FilePath).Get(GameVars.Money) == 240, "original snapshot content");
            Assert(BackupHistory.GetBackupDirectory(save) == Path.Combine(Path.Combine(gameDir, "backups"), "asleep"), "backup directory layout");

            SaveFile firstState = SaveFile.Load(save);
            byte[] firstOriginalBytes = firstState.ToArray();
            firstState.Set(GameVars.Money, 111);
            SaveWriter.Write(firstState, save, firstOriginalBytes);

            BackupEntry manual = BackupHistory.CreateSnapshot(save, SnapshotKind.Manual, "Boss 前");
            Assert(manual.Kind == SnapshotKind.Manual && manual.Note == "Boss 前", "manual snapshot with note");
            Assert(SaveFile.Load(manual.FilePath).Get(GameVars.Money) == 111, "manual snapshot content");

            SaveFile secondState = SaveFile.Load(save);
            byte[] secondOriginalBytes = secondState.ToArray();
            secondState.Set(GameVars.Money, 222);
            SaveWriter.Write(secondState, save, secondOriginalBytes);
            BackupEntry auto = BackupHistory.CreateSnapshot(save, SnapshotKind.Auto, "第二次改动前");
            Assert(auto.Kind == SnapshotKind.Auto && auto.Note == "第二次改动前", "auto snapshot with note");

            List<BackupEntry> entries = BackupHistory.List(save);
            Assert(entries.Count == 3, "expected 3 snapshots, got " + entries.Count);
            Assert(entries[0].FilePath == auto.FilePath, "newest snapshot should sort first");
            Assert(entries[entries.Count - 1].Kind == SnapshotKind.Original, "original should be retained");

            BackupHistory.SaveNote(manual.FilePath, "Boss 战前");
            entries = BackupHistory.List(save);
            BackupEntry updated = FindEntry(entries, manual.FilePath);
            Assert(updated != null && updated.Note == "Boss 战前" && updated.IsValid,
                "note persistence");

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

        private static void TestCorruptSnapshotHandling(string tempRoot, string savePath)
        {
            string gameDir = Path.Combine(tempRoot, "corrupt-snapshots");
            Directory.CreateDirectory(gameDir);
            string save = Path.Combine(gameDir, "asleep.asd");
            File.Copy(savePath, save, true);

            string backupDir = BackupHistory.GetBackupDirectory(save);
            Directory.CreateDirectory(backupDir);
            string corruptOriginal = Path.Combine(
                backupDir,
                "original-20200101-000000-000.asd");
            File.WriteAllBytes(corruptOriginal, new byte[64]);
            File.WriteAllText(corruptOriginal + ".note.txt", "损坏项备注");

            List<BackupEntry> entries = BackupHistory.List(save);
            BackupEntry corrupt = FindEntry(entries, corruptOriginal);
            Assert(corrupt != null && !corrupt.IsValid &&
                !String.IsNullOrEmpty(corrupt.ValidationError),
                "corrupt snapshot should be listed with a validation error");

            BackupEntry created = BackupHistory.CreateSnapshot(
                save,
                SnapshotKind.Manual,
                "新的有效快照");
            Assert(created.Kind == SnapshotKind.Original && created.IsValid,
                "corrupt original must not prevent creating a valid original snapshot");
            Assert(!String.Equals(
                created.FilePath,
                corruptOriginal,
                StringComparison.OrdinalIgnoreCase),
                "valid original snapshot must use a new path");

            BackupHistory.SaveNote(created.FilePath, "有效备注");
            entries = BackupHistory.List(save);
            BackupEntry reloaded = FindEntry(entries, created.FilePath);
            corrupt = FindEntry(entries, corruptOriginal);
            Assert(reloaded != null && reloaded.IsValid && reloaded.Note == "有效备注",
                "valid snapshot and note should reload cleanly");
            Assert(corrupt != null && !corrupt.IsValid,
                "corrupt snapshot should remain marked invalid");

            string[] files = Directory.GetFiles(backupDir);
            for (int index = 0; index < files.Length; index++)
            {
                Assert(!files[index].EndsWith(".tmp", StringComparison.OrdinalIgnoreCase),
                    "snapshot operations must not leave temporary files");
            }
        }

        private static void TestProcessGuard()
        {
            Assert(!ProcessGuard.IsProcessRunning("rance2_trainer_no_such_process"),
                "missing process should not be reported as running");
            Assert(!ProcessGuard.IsGameRunning(delegate { return new Process[0]; }),
                "empty process list should not be reported as running");
            Assert(ProcessGuard.IsGameRunning(delegate { throw new InvalidOperationException("simulated"); }),
                "process lookup failure must fail closed");

            Process current = Process.GetCurrentProcess();
            Assert(ProcessGuard.IsGameRunning(delegate { return new[] { current }; }),
                "non-empty process list must be reported as running");

            bool blocked = false;
            try
            {
                ProcessGuard.ThrowIfGameRunning(delegate { return true; });
            }
            catch (IOException)
            {
                blocked = true;
            }
            Assert(blocked, "running-game guard did not block");

            bool allowed = false;
            try
            {
                ProcessGuard.ThrowIfGameRunning(delegate { return false; });
                allowed = true;
            }
            catch
            {
            }
            Assert(allowed, "stopped-game guard blocked unexpectedly");
        }

        private static void TestWriterAndRestore(string tempRoot, string sourceSavePath)
        {
            string writerDir = Path.Combine(tempRoot, "writer");
            Directory.CreateDirectory(writerDir);
            string savePath = Path.Combine(writerDir, "asleep.asd");
            File.Copy(sourceSavePath, savePath, true);

            SaveFile original = SaveFile.Load(savePath);
            byte[] originalBytes = original.ToArray();
            SaveFile proposed = original.Clone();
            proposed.Set(GameVars.Money, 4321);
            SaveWriter.Write(proposed, savePath, originalBytes);

            Assert(BytesEqual(File.ReadAllBytes(savePath), proposed.ToArray()),
                "atomic write did not persist candidate bytes");
            Assert(BytesEqual(File.ReadAllBytes(savePath + ".bak"), originalBytes),
                "automatic backup did not preserve original bytes");
            Assert(!File.Exists(savePath + ".tmp") && !File.Exists(savePath + ".bak.tmp"),
                "normal write left temporary files");

            byte[] staleExpected = File.ReadAllBytes(savePath);
            SaveFile staleProposed = SaveFile.Load(savePath);
            staleProposed.Set(GameVars.Money, 777);
            SaveFile externalSave = SaveFile.Load(savePath);
            externalSave.Set(GameVars.Money2, 999);
            byte[] externalBytes = externalSave.ToArray();
            File.WriteAllBytes(savePath, externalBytes);

            ExpectIOException(delegate
            {
                SaveWriter.Write(staleProposed, savePath, staleExpected);
            }, "external modification must block write");
            Assert(BytesEqual(File.ReadAllBytes(savePath), externalBytes),
                "rejected write modified the current save");

            ExpectIOException(delegate
            {
                SaveWriter.RestoreBackup(savePath, staleExpected);
            }, "stale restore baseline must be rejected");
            Assert(BytesEqual(File.ReadAllBytes(savePath), externalBytes),
                "rejected restore modified the current save");

            SaveWriter.RestoreBackup(savePath, externalBytes);
            Assert(BytesEqual(File.ReadAllBytes(savePath), originalBytes),
                "restore did not write the .bak bytes");
            Assert(BytesEqual(File.ReadAllBytes(savePath + ".bak"), originalBytes),
                "restore changed the .bak file");
            Assert(!File.Exists(savePath + ".restore.tmp") &&
                !File.Exists(savePath + ".rollback.tmp"),
                "restore left temporary files");
        }

        private static void ExpectIOException(Action action, string message)
        {
            bool threw = false;
            try
            {
                action();
            }
            catch (IOException)
            {
                threw = true;
            }
            Assert(threw, message);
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

        private static void TestEquipmentCatalog()
        {
            Assert(EquipmentCatalog.Characters.Length == 5, "five character catalogs expected");
            BestLoadout rance = EquipmentCatalog.GetBestLoadout(0);
            Assert(rance.WeaponId == 5 && rance.WeaponDamage == 42 && rance.Stamina == 5, "Rance best weapon");
            Assert(rance.ArmorId == 4 && rance.Defense == 30 && rance.ItemId == 3, "Rance best armor/item");
            BestLoadout shiel = EquipmentCatalog.GetBestLoadout(1);
            Assert(shiel.WeaponId == 0 && shiel.ArmorId == 2 && shiel.Defense == 32, "Shiel best loadout");
            BestLoadout maria = EquipmentCatalog.GetBestLoadout(2);
            Assert(maria.WeaponId == 1 && maria.WeaponDamage == 40 && maria.ArmorId == 1 && maria.Defense == 14, "Maria best loadout");
            BestLoadout miri = EquipmentCatalog.GetBestLoadout(3);
            Assert(miri.WeaponId == 1 && miri.WeaponDamage == 20 && miri.Stamina == 15 && miri.ArmorId == 1, "Miri best loadout");
            BestLoadout bird = EquipmentCatalog.GetBestLoadout(4);
            Assert(bird.WeaponId == 0 && bird.WeaponDamage == 20 && bird.Stamina == 0 && bird.ArmorId == 0 && bird.Defense == 22, "Bird best loadout");

            ArmorDef robe = EquipmentCatalog.FindArmor(1, 1);
            Assert(robe != null && robe.MatchesDefense(9) && robe.MatchesDefense(10) && !robe.MatchesDefense(8), "Shiel robe defense variants");
            WeaponDef birdWeapon = EquipmentCatalog.FindWeapon(4, 0);
            Assert(birdWeapon != null && birdWeapon.MatchesStamina(0) && birdWeapon.MatchesStamina(6) && !birdWeapon.MatchesStamina(3), "Bird weapon stamina variants");
            WeaponDef legacyMiri = EquipmentCatalog.FindWeapon(3, 5);
            Assert(legacyMiri != null && legacyMiri.Damage == 12 && legacyMiri.Stamina == 5, "Miri legacy weapon id 5");
            Assert(EquipmentCatalog.FindItem(1).BonusStatIndex == 0 && EquipmentCatalog.FindItem(3).BonusStatIndex == 2 &&
                EquipmentCatalog.FindItem(4).BonusStatIndex == 5, "accessory bonus mapping");
        }

        private static void TestItemChangeRules()
        {
            long[] stats = { 12, 12, 12, 10, 10, 10 };
            string error = "unchanged";

            Assert(
                EquipmentCatalog.TryApplyItemChange(0, 3, stats, out error),
                "no item to destruction mouse should be accepted");
            Assert(error.Length == 0 && stats[2] == 14 &&
                stats[0] == 12 && stats[1] == 12 &&
                stats[3] == 10 && stats[4] == 10 && stats[5] == 10,
                "no item to destruction mouse should add +2 damage only");

            Assert(
                EquipmentCatalog.TryApplyItemChange(3, 1, stats, out error),
                "known item replacement should be accepted");
            Assert(stats[0] == 14 && stats[2] == 12 &&
                stats[1] == 12 && stats[3] == 10 &&
                stats[4] == 10 && stats[5] == 10,
                "known item replacement should remove the old bonus and add the new one");

            Assert(
                EquipmentCatalog.TryApplyItemChange(1, 0, stats, out error),
                "known item to no item should be accepted");
            Assert(error.Length == 0 && stats[0] == 12 &&
                stats[1] == 12 && stats[2] == 12 &&
                stats[3] == 10 && stats[4] == 10 && stats[5] == 10,
                "known item to no item should remove only its bonus");

            long[] unknown = { 15, 12, 12, 10, 10, 10 };
            long[] before = (long[])unknown.Clone();
            error = String.Empty;
            Assert(
                !EquipmentCatalog.TryApplyItemChange(9, 3, unknown, out error),
                "unknown old item must be rejected");
            Assert(error.Contains("9") && error.Contains("手动") &&
                SameLongs(unknown, before),
                "unknown old item rejection should explain manual verification and not mutate stats");

            error = String.Empty;
            Assert(
                !EquipmentCatalog.TryApplyItemChange(0, 9, unknown, out error),
                "unknown target item must be rejected");
            Assert(error.Contains("9") && SameLongs(unknown, before),
                "unknown target item rejection must not mutate stats");
        }

        private static bool SameLongs(long[] left, long[] right)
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

        private static CharacterFullState CreateBaselineState(int characterIndex)
        {
            CharacterBase character = EquipmentCatalog.Characters[characterIndex];
            CharacterFullState state = new CharacterFullState();
            int hpMax = character.HpMaxFixed ? character.BaseHpMax : 50;
            state.Hp = hpMax;
            state.HpMax = hpMax;
            state.Sp = character.BaseSpMax;
            state.SpMax = character.BaseSpMax;
            state.Level = character.BaseLevel;
            state.Exp = 0;
            state.Attack = character.BaseStats[0];
            state.Evade = character.BaseStats[1];
            state.Damage = character.BaseStats[2];
            state.Endurance = character.BaseStats[3];
            state.Knowledge = character.BaseStats[4];
            state.Luck = character.BaseStats[5];
            WeaponDef weapon = character.Weapons[0];
            state.Weapon = weapon.Id;
            state.WeaponDamage = weapon.Damage;
            state.Stamina = weapon.Stamina;
            ArmorDef armor = character.Armors[0];
            state.Armor = armor.Id;
            state.Defense = armor.Defense;
            state.Item = 0;
            return state;
        }

        private static bool HasIssue(List<CheckIssue> issues, int charIndex, string fieldFragment)
        {
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].CharacterIndex == charIndex && issues[i].Field.Contains(fieldFragment))
                    return true;
            }
            return false;
        }

        private static void TestDiagnostics()
        {
            for (int i = 0; i < EquipmentCatalog.Characters.Length; i++)
            {
                CharacterFullState baseline = CreateBaselineState(i);
                List<CheckIssue> issues = CharacterDiagnostics.Evaluate(i, baseline, true);
                Assert(issues.Count == 0, "baseline state should be clean for character " + i + ", got " + issues.Count);
            }

            CharacterFullState rance = CreateBaselineState(0);
            rance.Level = 15;
            List<CheckIssue> growthIssues = CharacterDiagnostics.Evaluate(0, rance, true);
            Assert(growthIssues.Count > 0 && HasIssue(growthIssues, 0, "HP上限与等级成长不符") &&
                HasIssue(growthIssues, 0, "命中与成长/饰品不符"), "level 15 with base stats should be flagged");
            CharacterDiagnostics.Repair(0, rance);
            Assert(rance.HpMax == 53 && rance.SpMax == 125, "growth repair hp/sp max");
            Assert(rance.Attack == 17 && rance.Evade == 17 && rance.Damage == 17 &&
                rance.Endurance == 15 && rance.Knowledge == 15 && rance.Luck == 15, "growth repair stats");
            Assert(CharacterDiagnostics.Evaluate(0, rance, true).Count == 0, "repaired Rance should be clean");

            CharacterFullState withDisk = CreateBaselineState(0);
            withDisk.Item = 1;
            List<CheckIssue> diskIssues = CharacterDiagnostics.Evaluate(0, withDisk, true);
            Assert(HasIssue(diskIssues, 0, "命中与成长/饰品不符"), "accessory bonus should be expected in stats");
            CharacterDiagnostics.Repair(0, withDisk);
            Assert(withDisk.Attack == 14 && withDisk.Evade == 12 && withDisk.Luck == 10, "accessory repair adds +2 to hit only");
            Assert(CharacterDiagnostics.Evaluate(0, withDisk, true).Count == 0, "accessory-repaired state should be clean");

            CharacterFullState equipment = CreateBaselineState(0);
            equipment.Weapon = 5;
            equipment.WeaponDamage = 20;
            equipment.Stamina = 6;
            equipment.Armor = 4;
            equipment.Defense = 15;
            List<CheckIssue> eqIssues = CharacterDiagnostics.Evaluate(0, equipment, true);
            Assert(HasIssue(eqIssues, 0, "武器破坏值不符") && HasIssue(eqIssues, 0, "武器SP不符") && HasIssue(eqIssues, 0, "防具防御力不符"), "equipment link mismatches should be flagged");
            CharacterDiagnostics.Repair(0, equipment);
            Assert(equipment.WeaponDamage == 42 && equipment.Stamina == 5 && equipment.Defense == 30, "equipment link repair");

            CharacterFullState robe = CreateBaselineState(1);
            robe.Armor = 1;
            robe.Defense = 10;
            Assert(CharacterDiagnostics.Evaluate(1, robe, true).Count == 0, "upgraded Shiel robe defense 10 is legal");
            CharacterDiagnostics.Repair(1, robe);
            Assert(robe.Defense == 10, "repair must keep legal alternate defense 10");
            robe.Defense = 7;
            Assert(HasIssue(CharacterDiagnostics.Evaluate(1, robe, true), 1, "防具防御力不符"), "invalid robe defense flagged");
            CharacterDiagnostics.Repair(1, robe);
            Assert(robe.Defense == 9, "repair sets canonical robe defense 9");

            CharacterFullState bird = CreateBaselineState(4);
            bird.Stamina = 6;
            Assert(CharacterDiagnostics.Evaluate(4, bird, true).Count == 0, "Bird stamina 6 is legal");
            bird.Stamina = 3;
            Assert(HasIssue(CharacterDiagnostics.Evaluate(4, bird, true), 4, "武器SP不符"), "Bird stamina 3 flagged");
            CharacterDiagnostics.Repair(4, bird);
            Assert(bird.Stamina == 0, "Bird weapon repair uses canonical stamina 0");

            CharacterFullState miri = CreateBaselineState(3);
            miri.Weapon = 5;
            Assert(CharacterDiagnostics.Evaluate(3, miri, true).Count == 0, "Miri legacy weapon id 5 with 12/5 is clean");
            miri.Weapon = 1;
            Assert(HasIssue(CharacterDiagnostics.Evaluate(3, miri, true), 3, "武器破坏值不符"), "Miri weapon 1 with old values flagged");
            CharacterDiagnostics.Repair(3, miri);
            Assert(miri.WeaponDamage == 20 && miri.Stamina == 15, "Miri weapon 1 repair");

            CharacterFullState robot = CreateBaselineState(2);
            robot.Weapon = 1;
            robot.WeaponDamage = 40;
            robot.Stamina = 1;
            List<CheckIssue> robotIssues = CharacterDiagnostics.Evaluate(2, robot, false);
            Assert(HasIssue(robotIssues, 2, "チューリップ１未修复"), "unrepaired robot should be flagged as manual issue");
            Assert(CharacterDiagnostics.Evaluate(2, robot, true).Count == 0, "repaired robot should be clean");

            CharacterFullState unknown = CreateBaselineState(0);
            unknown.Item = 9;
            List<CheckIssue> unknownIssues = CharacterDiagnostics.Evaluate(0, unknown, true);
            Assert(HasIssue(unknownIssues, 0, "饰品编号超出已知范围"), "unknown accessory id flagged");
            CharacterDiagnostics.Repair(0, unknown);
            Assert(unknown.Item == 9, "repair must not overwrite unknown accessory id");
            Assert(HasIssue(CharacterDiagnostics.Evaluate(0, unknown, true), 0, "饰品编号超出已知范围"), "manual issue remains after repair");

            CharacterFullState overHp = CreateBaselineState(0);
            overHp.Level = 15;
            overHp.Hp = 60;
            CharacterDiagnostics.Repair(0, overHp);
            Assert(overHp.HpMax == 53 && overHp.Hp == 53, "HP clamped to repaired max");
            Assert(CharacterDiagnostics.Evaluate(0, overHp, true).Count == 0, "over-HP state clean after repair");

            CharacterFullState birdBelowBase = CreateBaselineState(4);
            birdBelowBase.Level = 5;
            List<CheckIssue> belowIssues = CharacterDiagnostics.Evaluate(4, birdBelowBase, true);
            Assert(belowIssues.Count == 1 && !belowIssues[0].AutoFixable &&
                belowIssues[0].Field == "等级低于初始等级", "Bird below starting level should be a manual issue");
            CharacterDiagnostics.Repair(4, birdBelowBase);
            Assert(birdBelowBase.SpMax == 130 && birdBelowBase.Attack == 20 && birdBelowBase.Luck == 10,
                "repair must not rewrite growth for a below-base level");
        }

        private static void TestProgress(string savePath)
        {
            SaveFile baseSave = SaveFile.Load(savePath);
            SaveFile save = baseSave.Clone();
            save.Set(208, 76);
            save.Set(206, 0);
            ProgressInfo p = SaveProgress.Describe(save);
            Assert(p.StageNumber == 2 && p.StageText.Contains("Stage 2") && p.MapText.Contains("R 镇"), "R town without Miri = Stage 2");

            save.Set(206, 1);
            p = SaveProgress.Describe(save);
            Assert(p.StageNumber == 4, "R town with Miri = Stage 4");

            save = baseSave.Clone();
            save.Set(208, 22);
            Assert(SaveProgress.Describe(save).StageNumber == 1, "A plaza = Stage 1");
            save.Set(208, 32);
            p = SaveProgress.Describe(save);
            Assert(p.StageNumber == 1 && p.MapText.Contains("B 迷宫 第 1 区"), "B map 1 = Stage 1");

            save.Set(208, 58);
            save.Set(206, 0);
            Assert(SaveProgress.Describe(save).StageNumber == 3, "D maps without Miri = Stage 3");
            save.Set(206, 1);
            Assert(SaveProgress.Describe(save).StageNumber == 5, "D maps with Miri = Stage 5");

            save.Set(208, 88);
            Assert(SaveProgress.Describe(save).StageNumber == 6, "Y map = Stage 6");
            save.Set(208, 97);
            Assert(SaveProgress.Describe(save).StageNumber == 6, "Z town = Stage 6");
            save.Set(208, 0);
            save.Set(249, 1);
            Assert(SaveProgress.Describe(save).StageNumber == 6, "Y-stage flag = Stage 6");
            save.Set(249, 0);
            Assert(SaveProgress.Describe(save).StageNumber == 0, "unknown scene should yield stage 0");

            save.Set(208, 76);
            save.Set(206, 1);
            save.Set(68, 2);
            save.Set(244, 1);
            save.Set(96, 7);
            save.Set(93, 16);
            p = SaveProgress.Describe(save);
            string display = p.ToDisplayText();
            Assert(p.MimicState == 2 && p.Light == 1 && p.ReturnWood == 7 && p.Conscience == 16, "progress values");
            Assert(display.Contains("已完成母事件") && display.Contains("良心：16 / 20") && display.Contains("帰り木 7"), "progress display text");
            Assert(p.ToStageHint().Contains("Stage 4"), "story hint should include inferred stage");
        }

        private static void TestStoryCatalog()
        {
            Assert(StoryItemCatalog.Fields.Length == 13, "expected 13 story fields");
            List<KeyValuePair<int, string>> labels = GameVars.GetFieldLabels();
            HashSet<int> labelIndexes = new HashSet<int>();
            for (int i = 0; i < labels.Count; i++)
                Assert(labelIndexes.Add(labels[i].Key), "duplicate field label index " + labels[i].Key);
            HashSet<int> seenVars = new HashSet<int>();
            for (int i = 0; i < StoryItemCatalog.Fields.Length; i++)
            {
                StoryFieldDef field = StoryItemCatalog.Fields[i];
                Assert(seenVars.Add(field.VarIndex), "duplicate story var " + field.VarIndex);
                Assert(labelIndexes.Contains(field.VarIndex), "story var must have a diff label: " + field.VarIndex);
                if (field.IsNumeric)
                {
                    Assert(field.NumericMax > 0 && field.Options == null, "numeric field sanity");
                }
                else
                {
                    Assert(field.Options != null && field.Options.Length >= 2, "enum field needs options");
                    for (int j = 0; j < field.Options.Length; j++)
                        Assert(field.Options[j].Value == j, "enum options must be contiguous from 0");
                }
            }
            Assert(StoryItemCatalog.IsRiskyVar(GameVars.Mimic) && StoryItemCatalog.IsRiskyVar(GameVars.Ruby) &&
                StoryItemCatalog.IsRiskyVar(GameVars.TienRepair) && StoryItemCatalog.IsRiskyVar(GameVars.Tablet), "stage-local vars flagged risky");
            Assert(!StoryItemCatalog.IsRiskyVar(GameVars.Light) && !StoryItemCatalog.IsRiskyVar(GameVars.ReturnWood) &&
                !StoryItemCatalog.IsRiskyVar(GameVars.SacredRing), "global or R-only var should not be flagged risky");
            int returnWoodIndex = StoryItemCatalog.IndexOfVar(GameVars.ReturnWood);
            Assert(returnWoodIndex >= 0 && StoryItemCatalog.Fields[returnWoodIndex].NumericMax == 65535,
                "return wood must preserve the full 16-bit range");
        }
    }
}
