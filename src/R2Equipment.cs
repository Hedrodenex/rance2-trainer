using System;
using System.Collections.Generic;

namespace R2Trainer
{
    internal sealed class WeaponDef
    {
        public readonly int Id;
        public readonly string Name;
        public readonly int Damage;
        public readonly int Stamina;
        public readonly int[] AltStamina;

        public WeaponDef(int id, string name, int damage, int stamina, params int[] altStamina)
        {
            Id = id;
            Name = name;
            Damage = damage;
            Stamina = stamina;
            AltStamina = altStamina ?? new int[0];
        }

        public bool MatchesStamina(int stamina)
        {
            if (stamina == Stamina)
                return true;
            for (int i = 0; i < AltStamina.Length; i++)
            {
                if (AltStamina[i] == stamina)
                    return true;
            }
            return false;
        }
    }

    internal sealed class ArmorDef
    {
        public readonly int Id;
        public readonly string Name;
        public readonly int Defense;
        public readonly int[] AltDefense;

        public ArmorDef(int id, string name, int defense, params int[] altDefense)
        {
            Id = id;
            Name = name;
            Defense = defense;
            AltDefense = altDefense ?? new int[0];
        }

        public bool MatchesDefense(int defense)
        {
            if (defense == Defense)
                return true;
            for (int i = 0; i < AltDefense.Length; i++)
            {
                if (AltDefense[i] == defense)
                    return true;
            }
            return false;
        }
    }

    internal sealed class ItemDef
    {
        public readonly int Id;
        public readonly string Name;
        public readonly int BonusStatIndex;
        public readonly int BonusAmount;

        public ItemDef(int id, string name, int bonusStatIndex, int bonusAmount)
        {
            Id = id;
            Name = name;
            BonusStatIndex = bonusStatIndex;
            BonusAmount = bonusAmount;
        }
    }

    internal sealed class EquipmentChoice
    {
        public readonly int Id;
        public readonly string Text;

        public EquipmentChoice(int id, string text)
        {
            Id = id;
            Text = text;
        }

        public override string ToString()
        {
            return Text;
        }
    }

    internal sealed class CharacterBase
    {
        public readonly string Name;
        public readonly int BaseLevel;
        public readonly bool HpMaxFixed;
        public readonly int BaseHpMax;
        public readonly int BaseSpMax;
        public readonly int[] BaseStats;
        public readonly WeaponDef[] Weapons;
        public readonly ArmorDef[] Armors;

        public CharacterBase(string name, int baseLevel, bool hpMaxFixed, int baseHpMax, int baseSpMax,
            int[] baseStats, WeaponDef[] weapons, ArmorDef[] armors)
        {
            Name = name;
            BaseLevel = baseLevel;
            HpMaxFixed = hpMaxFixed;
            BaseHpMax = baseHpMax;
            BaseSpMax = baseSpMax;
            BaseStats = baseStats;
            Weapons = weapons;
            Armors = armors;
        }
    }

    internal sealed class BestLoadout
    {
        public int WeaponId;
        public int WeaponDamage;
        public int Stamina;
        public int ArmorId;
        public int Defense;
        public int ItemId;
    }

    internal sealed class CharacterFullState
    {
        public int Hp;
        public int HpMax;
        public int Sp;
        public int SpMax;
        public int Level;
        public int Exp;
        public int Attack;
        public int Evade;
        public int Damage;
        public int Endurance;
        public int Knowledge;
        public int Luck;
        public int Weapon;
        public int WeaponDamage;
        public int Stamina;
        public int Armor;
        public int Defense;
        public int Item;

        public CharacterFullState Clone()
        {
            return (CharacterFullState)MemberwiseClone();
        }

        public int[] GetStats()
        {
            return new[] { Attack, Evade, Damage, Endurance, Knowledge, Luck };
        }

        public void SetStats(int[] stats)
        {
            Attack = stats[0];
            Evade = stats[1];
            Damage = stats[2];
            Endurance = stats[3];
            Knowledge = stats[4];
            Luck = stats[5];
        }
    }

    internal static class EquipmentCatalog
    {
        public const int StatCount = 6;
        public static readonly string[] StatNames = { "命中", "回避", "破坏", "耐久", "知识", "好运" };

        public static readonly ItemDef[] Items =
        {
            new ItemDef(0, "無し", -1, 0),
            new ItemDef(1, "力のDISK", 0, 2),
            new ItemDef(2, "回避の饅頭", 1, 2),
            new ItemDef(3, "破壊のマウス", 2, 2),
            new ItemDef(4, "幸運の赤い糸", 5, 2)
        };

        public static readonly CharacterBase[] Characters =
        {
            new CharacterBase("ランス", 10, true, 28, 100, new[] { 12, 12, 12, 10, 10, 10 },
                new[]
                {
                    new WeaponDef(0, "ロングソード", 5, 3),
                    new WeaponDef(1, "イナズマの剣", 8, 4),
                    new WeaponDef(2, "村正", 12, 6),
                    new WeaponDef(3, "ドラゴン・スレイヤー", 20, 6),
                    new WeaponDef(4, "バスターソード", 32, 4),
                    new WeaponDef(5, "聖剣", 42, 5)
                },
                new[]
                {
                    new ArmorDef(0, "プレイトメイル", 8),
                    new ArmorDef(1, "真紅の鎧", 10),
                    new ArmorDef(2, "破壊の鎧", 15),
                    new ArmorDef(3, "界陣の鎧", 22),
                    new ArmorDef(4, "聖鎧", 30)
                }),
            new CharacterBase("シィル", 10, true, 15, 80, new[] { 7, 10, 5, 5, 18, 10 },
                new[]
                {
                    new WeaponDef(0, "小さな短剣", 2, 1)
                },
                new[]
                {
                    new ArmorDef(0, "シィルの服", 5),
                    new ArmorDef(1, "防御のローブ", 9, 10),
                    new ArmorDef(2, "シィルの鎧", 32)
                }),
            new CharacterBase("マリア", 13, true, 40, 90, new[] { 7, 10, 12, 8, 25, 10 },
                new[]
                {
                    new WeaponDef(0, "素手", 2, 1),
                    new WeaponDef(1, "チューリップ１", 40, 1)
                },
                new[]
                {
                    new ArmorDef(0, "マリアの服", 5),
                    new ArmorDef(1, "女の子の鎧", 14)
                }),
            new CharacterBase("ミリ", 15, true, 45, 130, new[] { 20, 18, 15, 15, 10, 10 },
                new[]
                {
                    new WeaponDef(0, "ロングソード＋２", 12, 5),
                    new WeaponDef(1, "幻獣の剣", 20, 15),
                    new WeaponDef(5, "ロングソード＋２（旧编号）", 12, 5)
                },
                new[]
                {
                    new ArmorDef(0, "プレイトメイル", 8),
                    new ArmorDef(1, "女の子の鎧", 14)
                }),
            new CharacterBase("バード", 15, false, 0, 130, new[] { 20, 20, 20, 20, 18, 10 },
                new[]
                {
                    new WeaponDef(0, "ドラゴン・スレイヤー", 20, 0, 6)
                },
                new[]
                {
                    new ArmorDef(0, "界陣の鎧", 22)
                })
        };

        public static WeaponDef FindWeapon(int characterIndex, int id)
        {
            CharacterBase character = Characters[characterIndex];
            for (int i = 0; i < character.Weapons.Length; i++)
            {
                if (character.Weapons[i].Id == id)
                    return character.Weapons[i];
            }
            return null;
        }

        public static ArmorDef FindArmor(int characterIndex, int id)
        {
            CharacterBase character = Characters[characterIndex];
            for (int i = 0; i < character.Armors.Length; i++)
            {
                if (character.Armors[i].Id == id)
                    return character.Armors[i];
            }
            return null;
        }

        public static ItemDef FindItem(int id)
        {
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].Id == id)
                    return Items[i];
            }
            return null;
        }

        public static EquipmentChoice[] GetWeaponChoices(int characterIndex)
        {
            WeaponDef[] weapons = Characters[characterIndex].Weapons;
            EquipmentChoice[] choices = new EquipmentChoice[weapons.Length];
            for (int i = 0; i < weapons.Length; i++)
            {
                WeaponDef weapon = weapons[i];
                string text = weapon.Id + " " + weapon.Name + "（破坏 " + weapon.Damage + " / SP " + weapon.Stamina;
                for (int j = 0; j < weapon.AltStamina.Length; j++)
                    text += " 或 " + weapon.AltStamina[j];
                choices[i] = new EquipmentChoice(weapon.Id, text + "）");
            }
            return choices;
        }

        public static EquipmentChoice[] GetArmorChoices(int characterIndex)
        {
            ArmorDef[] armors = Characters[characterIndex].Armors;
            EquipmentChoice[] choices = new EquipmentChoice[armors.Length];
            for (int i = 0; i < armors.Length; i++)
            {
                ArmorDef armor = armors[i];
                string text = armor.Id + " " + armor.Name + "（防御 " + armor.Defense;
                for (int j = 0; j < armor.AltDefense.Length; j++)
                    text += " 或 " + armor.AltDefense[j];
                choices[i] = new EquipmentChoice(armor.Id, text + "）");
            }
            return choices;
        }

        public static EquipmentChoice[] GetItemChoices()
        {
            EquipmentChoice[] choices = new EquipmentChoice[Items.Length];
            for (int i = 0; i < Items.Length; i++)
            {
                ItemDef item = Items[i];
                string text = item.Id + " " + item.Name;
                if (item.BonusStatIndex >= 0)
                    text += "（" + StatNames[item.BonusStatIndex] + " +" + item.BonusAmount + "）";
                choices[i] = new EquipmentChoice(item.Id, text);
            }
            return choices;
        }

        public static BestLoadout GetBestLoadout(int characterIndex)
        {
            CharacterBase character = Characters[characterIndex];
            WeaponDef bestWeapon = character.Weapons[0];
            for (int i = 1; i < character.Weapons.Length; i++)
            {
                if (character.Weapons[i].Damage > bestWeapon.Damage)
                    bestWeapon = character.Weapons[i];
            }
            ArmorDef bestArmor = character.Armors[0];
            for (int i = 1; i < character.Armors.Length; i++)
            {
                if (character.Armors[i].Defense > bestArmor.Defense)
                    bestArmor = character.Armors[i];
            }
            return new BestLoadout
            {
                WeaponId = bestWeapon.Id,
                WeaponDamage = bestWeapon.Damage,
                Stamina = bestWeapon.Stamina,
                ArmorId = bestArmor.Id,
                Defense = bestArmor.Defense,
                ItemId = 3
            };
        }

        public static bool TryApplyItemChange(
            int oldItemId,
            int newItemId,
            long[] stats,
            out string error)
        {
            if (stats == null)
                throw new ArgumentNullException("stats");
            if (stats.Length != StatCount)
                throw new ArgumentException("六维数组长度不正确。", "stats");

            ItemDef oldItem = FindItem(oldItemId);
            if (oldItem == null)
            {
                error = "当前饰品编号 " + oldItemId +
                    " 不在已确认目录中，无法判断原六维加成；请手动核对并填写六维。";
                return false;
            }
            ItemDef newItem = FindItem(newItemId);
            if (newItem == null)
            {
                error = "目标饰品编号 " + newItemId +
                    " 不在已确认目录中，不能自动调整六维。";
                return false;
            }

            if (oldItem.BonusStatIndex >= 0)
                stats[oldItem.BonusStatIndex] -= oldItem.BonusAmount;
            if (newItem.BonusStatIndex >= 0)
                stats[newItem.BonusStatIndex] += newItem.BonusAmount;
            error = String.Empty;
            return true;
        }
    }
}
