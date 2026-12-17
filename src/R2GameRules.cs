using System;
using System.Collections.Generic;

namespace R2Trainer
{
    internal sealed class GrowthState
    {
        public int Level;
        public int Exp;
        public int HpMax;
        public int SpMax;
        public int Attack;
        public int Evade;
        public int Damage;
        public int Endurance;
        public int Knowledge;
        public int Luck;

        public GrowthState Clone()
        {
            return (GrowthState)MemberwiseClone();
        }
    }

    internal static class GrowthRules
    {
        public const int MaxStat = 65535;
        public const int HpPerLevel = 5;
        public const int SpPerLevel = 5;
        public const int StatPerLevel = 1;

        public static long LevelUpCost(int level)
        {
            long cost = ((long)level - 9L) * 100L;
            return cost < 0 ? 0 : cost;
        }

        public static GrowthState NaturalLevelUp(GrowthState state)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            long cost = LevelUpCost(state.Level);
            if (cost > MaxStat)
                throw new InvalidOperationException("下一级所需经验超过 16 位上限 65535，无法按经验升级。");
            if (state.Exp < cost)
                throw new InvalidOperationException("经验不足：还差 " + (cost - state.Exp) + " 点。");
            GrowthState next = state.Clone();
            next.Exp -= (int)cost;
            ApplyGain(next, 1);
            return next;
        }

        public static GrowthState JumpToLevel(GrowthState state, int targetLevel)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            if (targetLevel <= state.Level)
                throw new InvalidOperationException("目标等级必须高于当前等级。");
            GrowthState next = state.Clone();
            ApplyGain(next, targetLevel - state.Level);
            next.Exp = 0;
            return next;
        }

        public static GrowthState FillExpForNext(GrowthState state)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            long cost = LevelUpCost(state.Level);
            if (cost > MaxStat)
                throw new InvalidOperationException("下一级所需经验超过 16 位上限 65535，无法补足。");
            GrowthState next = state.Clone();
            if (next.Exp < cost)
                next.Exp = (int)cost;
            return next;
        }

        public static int AvailableLevelUps(GrowthState state)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            GrowthState simulated = state.Clone();
            int count = 0;
            while (count < 1000)
            {
                long cost = LevelUpCost(simulated.Level);
                if (cost > MaxStat || simulated.Exp < cost)
                    break;
                if (MaxTargetLevel(simulated) <= simulated.Level)
                    break;
                simulated = NaturalLevelUp(simulated);
                count++;
            }
            return count;
        }

        public static int MaxTargetLevel(GrowthState state)
        {
            if (state == null)
                throw new ArgumentNullException("state");
            long delta = MaxStat - state.Level;
            delta = Math.Min(delta, (MaxStat - state.HpMax) / HpPerLevel);
            delta = Math.Min(delta, (MaxStat - state.SpMax) / SpPerLevel);
            delta = Math.Min(delta, (MaxStat - state.Attack) / StatPerLevel);
            delta = Math.Min(delta, (MaxStat - state.Evade) / StatPerLevel);
            delta = Math.Min(delta, (MaxStat - state.Damage) / StatPerLevel);
            delta = Math.Min(delta, (MaxStat - state.Endurance) / StatPerLevel);
            delta = Math.Min(delta, (MaxStat - state.Knowledge) / StatPerLevel);
            delta = Math.Min(delta, (MaxStat - state.Luck) / StatPerLevel);
            if (delta < 0)
                delta = 0;
            return state.Level + (int)delta;
        }

        private static void ApplyGain(GrowthState next, int delta)
        {
            if (delta <= 0)
                throw new InvalidOperationException("升级次数必须大于 0。");
            long level = (long)next.Level + delta;
            long hpMax = (long)next.HpMax + (long)delta * HpPerLevel;
            long spMax = (long)next.SpMax + (long)delta * SpPerLevel;
            long attack = (long)next.Attack + (long)delta * StatPerLevel;
            long evade = (long)next.Evade + (long)delta * StatPerLevel;
            long damage = (long)next.Damage + (long)delta * StatPerLevel;
            long endurance = (long)next.Endurance + (long)delta * StatPerLevel;
            long knowledge = (long)next.Knowledge + (long)delta * StatPerLevel;
            long luck = (long)next.Luck + (long)delta * StatPerLevel;
            if (level > MaxStat || hpMax > MaxStat || spMax > MaxStat ||
                attack > MaxStat || evade > MaxStat || damage > MaxStat ||
                endurance > MaxStat || knowledge > MaxStat || luck > MaxStat)
                throw new InvalidOperationException("升级后的数值将超过 16 位上限 65535。");
            next.Level = (int)level;
            next.HpMax = (int)hpMax;
            next.SpMax = (int)spMax;
            next.Attack = (int)attack;
            next.Evade = (int)evade;
            next.Damage = (int)damage;
            next.Endurance = (int)endurance;
            next.Knowledge = (int)knowledge;
            next.Luck = (int)luck;
        }
    }

    internal sealed class FieldChange
    {
        public int Index;
        public string Name;
        public int OldValue;
        public int NewValue;
    }

    internal static class SaveDiff
    {
        public static List<FieldChange> Compute(SaveFile oldSave, SaveFile newSave, IList<KeyValuePair<int, string>> labels)
        {
            if (oldSave == null)
                throw new ArgumentNullException("oldSave");
            if (newSave == null)
                throw new ArgumentNullException("newSave");
            if (labels == null)
                throw new ArgumentNullException("labels");

            List<FieldChange> changes = new List<FieldChange>();
            int count = Math.Min(oldSave.ValueCount, newSave.ValueCount);
            HashSet<int> mapped = new HashSet<int>();
            for (int i = 0; i < labels.Count; i++)
            {
                int index = labels[i].Key;
                mapped.Add(index);
                if (index >= 0 && index < count)
                {
                    int oldValue = oldSave.Get(index);
                    int newValue = newSave.Get(index);
                    if (oldValue != newValue)
                    {
                        changes.Add(new FieldChange
                        {
                            Index = index,
                            Name = labels[i].Value,
                            OldValue = oldValue,
                            NewValue = newValue
                        });
                    }
                }
            }
            for (int index = 0; index < count; index++)
            {
                if (mapped.Contains(index))
                    continue;
                int oldValue = oldSave.Get(index);
                int newValue = newSave.Get(index);
                if (oldValue != newValue)
                {
                    changes.Add(new FieldChange
                    {
                        Index = index,
                        Name = "VAR" + index,
                        OldValue = oldValue,
                        NewValue = newValue
                    });
                }
            }
            return changes;
        }
    }
}
