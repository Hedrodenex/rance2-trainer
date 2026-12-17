using System;
using System.Collections.Generic;

namespace R2Trainer
{
    internal sealed class CheckIssue
    {
        public int CharacterIndex;
        public string CharacterName;
        public string Field;
        public string Current;
        public string Expected;
        public bool AutoFixable;

        public string DisplayField
        {
            get { return CharacterName + " · " + Field; }
        }
    }

    internal static class CharacterDiagnostics
    {
        public static List<CheckIssue> Evaluate(int characterIndex, CharacterFullState state, bool robotRepaired)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            CharacterBase character = EquipmentCatalog.Characters[characterIndex];
            List<CheckIssue> issues = new List<CheckIssue>();

            if (state.Hp > state.HpMax)
                AddIssue(issues, characterIndex, "当前HP超过上限", state.Hp, state.HpMax, true);
            if (state.Sp > state.SpMax)
                AddIssue(issues, characterIndex, "当前SP超过上限", state.Sp, state.SpMax, true);

            WeaponDef weapon = EquipmentCatalog.FindWeapon(characterIndex, state.Weapon);
            if (weapon == null)
            {
                AddIssue(issues, characterIndex, "武器编号超出已知范围", state.Weapon, "请手动确认", false);
            }
            else
            {
                if (state.WeaponDamage != weapon.Damage)
                    AddIssue(issues, characterIndex, "武器破坏值不符", state.WeaponDamage, weapon.Damage, true);
                if (!weapon.MatchesStamina(state.Stamina))
                    AddIssue(issues, characterIndex, "武器SP不符", state.Stamina, weapon.Stamina, true);
            }

            ArmorDef armor = EquipmentCatalog.FindArmor(characterIndex, state.Armor);
            if (armor == null)
                AddIssue(issues, characterIndex, "防具编号超出已知范围", state.Armor, "请手动确认", false);
            else if (!armor.MatchesDefense(state.Defense))
                AddIssue(issues, characterIndex, "防具防御力不符", state.Defense, armor.Defense, true);

            ItemDef item = EquipmentCatalog.FindItem(state.Item);
            if (item == null)
                AddIssue(issues, characterIndex, "饰品编号超出已知范围", state.Item, "请手动确认", false);

            bool levelAtLeastBase = state.Level >= character.BaseLevel;
            if (!levelAtLeastBase)
                AddIssue(issues, characterIndex, "等级低于初始等级", state.Level, character.BaseLevel, false);

            if (levelAtLeastBase)
            {
                long delta = (long)state.Level - character.BaseLevel;
                bool growthOk = true;
                long expectedHpMax = character.HpMaxFixed ? (long)character.BaseHpMax + delta * GrowthRules.HpPerLevel : -1;
                long expectedSpMax = (long)character.BaseSpMax + delta * GrowthRules.SpPerLevel;
                if (expectedSpMax < 0 || expectedSpMax > GrowthRules.MaxStat)
                    growthOk = false;
                if (expectedHpMax >= 0 && (expectedHpMax < 0 || expectedHpMax > GrowthRules.MaxStat))
                    growthOk = false;

                long[] expectedStats = new long[EquipmentCatalog.StatCount];
                bool statsOk = item != null;
                for (int s = 0; s < EquipmentCatalog.StatCount; s++)
                {
                    expectedStats[s] = (long)character.BaseStats[s] + delta;
                    if (item != null && item.BonusStatIndex == s)
                        expectedStats[s] += item.BonusAmount;
                    if (expectedStats[s] < 0 || expectedStats[s] > GrowthRules.MaxStat)
                    {
                        growthOk = false;
                        statsOk = false;
                    }
                }

                if (!growthOk)
                {
                    AddIssue(issues, characterIndex, "等级对应成长超出 0–65535 范围", state.Level, "需手动确认", false);
                }
                else
                {
                    if (character.HpMaxFixed && state.HpMax != expectedHpMax)
                        AddIssue(issues, characterIndex, "HP上限与等级成长不符", state.HpMax, expectedHpMax, true);
                    if (state.SpMax != expectedSpMax)
                        AddIssue(issues, characterIndex, "SP上限与等级成长不符", state.SpMax, expectedSpMax, true);
                    if (statsOk)
                    {
                        int[] stats = state.GetStats();
                        for (int s = 0; s < EquipmentCatalog.StatCount; s++)
                        {
                            if (stats[s] != expectedStats[s])
                                AddIssue(issues, characterIndex, EquipmentCatalog.StatNames[s] + "与成长/饰品不符", stats[s], expectedStats[s], true);
                        }
                    }
                }
            }

            if (characterIndex == 2 && state.Weapon == 1 && !robotRepaired)
            {
                AddIssue(issues, characterIndex, "チューリップ１未修复（VAR48=0），战斗无法攻击", "VAR48=0",
                    "在“剧情物品”设为已修复（1）", false);
            }

            return issues;
        }

        public static void Repair(int characterIndex, CharacterFullState state)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            CharacterBase character = EquipmentCatalog.Characters[characterIndex];

            WeaponDef weapon = EquipmentCatalog.FindWeapon(characterIndex, state.Weapon);
            if (weapon != null)
            {
                if (state.WeaponDamage != weapon.Damage)
                    state.WeaponDamage = weapon.Damage;
                if (!weapon.MatchesStamina(state.Stamina))
                    state.Stamina = weapon.Stamina;
            }

            ArmorDef armor = EquipmentCatalog.FindArmor(characterIndex, state.Armor);
            if (armor != null && !armor.MatchesDefense(state.Defense))
                state.Defense = armor.Defense;

            ItemDef item = EquipmentCatalog.FindItem(state.Item);
            long delta = (long)state.Level - character.BaseLevel;
            bool growthOk = state.Level >= character.BaseLevel;
            long expectedHpMax = character.HpMaxFixed ? (long)character.BaseHpMax + delta * GrowthRules.HpPerLevel : -1;
            long expectedSpMax = (long)character.BaseSpMax + delta * GrowthRules.SpPerLevel;
            if (!growthOk || expectedSpMax < 0 || expectedSpMax > GrowthRules.MaxStat)
                growthOk = false;
            if (expectedHpMax >= 0 && expectedHpMax > GrowthRules.MaxStat)
                growthOk = false;

            long[] expectedStats = new long[EquipmentCatalog.StatCount];
            for (int s = 0; s < EquipmentCatalog.StatCount; s++)
            {
                expectedStats[s] = (long)character.BaseStats[s] + delta;
                if (item != null && item.BonusStatIndex == s)
                    expectedStats[s] += item.BonusAmount;
                if (expectedStats[s] < 0 || expectedStats[s] > GrowthRules.MaxStat)
                    growthOk = false;
            }

            if (growthOk)
            {
                if (expectedHpMax >= 0)
                    state.HpMax = (int)expectedHpMax;
                state.SpMax = (int)expectedSpMax;
                if (item != null)
                {
                    int[] stats = new int[EquipmentCatalog.StatCount];
                    for (int s = 0; s < EquipmentCatalog.StatCount; s++)
                        stats[s] = (int)expectedStats[s];
                    state.SetStats(stats);
                }
            }

            if (state.Hp > state.HpMax)
                state.Hp = state.HpMax;
            if (state.Sp > state.SpMax)
                state.Sp = state.SpMax;
            if (state.Hp < 0)
                state.Hp = 0;
            if (state.Sp < 0)
                state.Sp = 0;
        }

        public static int CountDifferences(CharacterFullState left, CharacterFullState right)
        {
            int count = 0;
            if (left.Hp != right.Hp) count++;
            if (left.HpMax != right.HpMax) count++;
            if (left.Sp != right.Sp) count++;
            if (left.SpMax != right.SpMax) count++;
            if (left.Attack != right.Attack) count++;
            if (left.Evade != right.Evade) count++;
            if (left.Damage != right.Damage) count++;
            if (left.Endurance != right.Endurance) count++;
            if (left.Knowledge != right.Knowledge) count++;
            if (left.Luck != right.Luck) count++;
            if (left.WeaponDamage != right.WeaponDamage) count++;
            if (left.Stamina != right.Stamina) count++;
            if (left.Defense != right.Defense) count++;
            return count;
        }

        private static void AddIssue(List<CheckIssue> issues, int characterIndex, string field, object current, object expected, bool autoFixable)
        {
            issues.Add(new CheckIssue
            {
                CharacterIndex = characterIndex,
                CharacterName = EquipmentCatalog.Characters[characterIndex].Name,
                Field = field,
                Current = current == null ? String.Empty : current.ToString(),
                Expected = expected == null ? String.Empty : expected.ToString(),
                AutoFixable = autoFixable
            });
        }
    }
}
