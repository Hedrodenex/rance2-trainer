using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace R2Trainer
{
    internal sealed class CharacterDef
    {
        public readonly string Name;
        public readonly int Level;
        public readonly int Hp;
        public readonly int HpMax;
        public readonly int Sp;
        public readonly int SpMax;
        public readonly int Exp;
        public readonly int Attack;
        public readonly int Evade;
        public readonly int Damage;
        public readonly int Endurance;
        public readonly int Knowledge;
        public readonly int Luck;
        public readonly int Weapon;
        public readonly int WeaponDamage;
        public readonly int Stamina;
        public readonly int Armor;
        public readonly int Defense;
        public readonly int Item;

        public CharacterDef(string name, int level, int hp, int hpMax, int sp, int spMax, int exp,
            int attack, int evade, int damage, int endurance, int knowledge, int luck,
            int weapon, int weaponDamage, int stamina, int armor, int defense, int item)
        {
            Name = name;
            Level = level;
            Hp = hp;
            HpMax = hpMax;
            Sp = sp;
            SpMax = spMax;
            Exp = exp;
            Attack = attack;
            Evade = evade;
            Damage = damage;
            Endurance = endurance;
            Knowledge = knowledge;
            Luck = luck;
            Weapon = weapon;
            WeaponDamage = weaponDamage;
            Stamina = stamina;
            Armor = armor;
            Defense = defense;
            Item = item;
        }
    }

    internal static class GameVars
    {
        public const int Money = 94;
        public const int Money2 = 198;
        public const int Item1 = 95;
        public const int Item2 = 241;
        public const int Item3 = 243;
        public const int DebugMenu = 187;
        public const int AutoBattle = 195;
        public const int SkipEncounters = 196;
        public const int ReturnWood = 96;
        public const int Light = 244;
        public const int SacredRing = 202;
        public const int Mimic = 68;
        public const int MimicQuest = 63;
        public const int Ruby = 51;
        public const int Photos = 69;
        public const int Tablet = 44;
        public const int Talisman = 236;
        public const int IronPlate = 237;
        public const int Peach = 239;
        public const int Uhaan = 238;
        public const int TienRepair = 48;

        public static readonly CharacterDef[] Characters =
        {
            new CharacterDef("ランス", 108, 97, 98, 99, 100, 107,
                101, 102, 103, 104, 105, 106, 109, 110, 111, 112, 113, 114),
            new CharacterDef("シィル", 126, 115, 116, 117, 118, 125,
                119, 120, 121, 122, 123, 124, 127, 128, 129, 130, 131, 132),
            new CharacterDef("マリア", 144, 133, 134, 135, 136, 143,
                137, 138, 139, 140, 141, 142, 145, 146, 147, 148, 149, 150),
            new CharacterDef("ミリ", 162, 151, 152, 153, 154, 161,
                155, 156, 157, 158, 159, 160, 163, 164, 165, 166, 167, 168),
            new CharacterDef("バード", 180, 169, 170, 171, 172, 179,
                173, 174, 175, 176, 177, 178, 181, 182, 183, 184, 185, 186)
        };

        public static List<KeyValuePair<int, string>> GetFieldLabels()
        {
            List<KeyValuePair<int, string>> labels = new List<KeyValuePair<int, string>>();
            labels.Add(new KeyValuePair<int, string>(Money, "钱包 A（VAR94）"));
            labels.Add(new KeyValuePair<int, string>(Money2, "钱包 B（VAR198）"));
            labels.Add(new KeyValuePair<int, string>(Item1, "世色癌（VAR95，+10HP）"));
            labels.Add(new KeyValuePair<int, string>(Item2, "おかし（VAR241，回满HP）"));
            labels.Add(new KeyValuePair<int, string>(Item3, "元気の薬（VAR243，回满HP）"));
            labels.Add(new KeyValuePair<int, string>(DebugMenu, "省时：调试菜单"));
            labels.Add(new KeyValuePair<int, string>(AutoBattle, "省时：自动战斗"));
            labels.Add(new KeyValuePair<int, string>(SkipEncounters, "省时：关闭随机杂兵战"));
            labels.Add(new KeyValuePair<int, string>(ReturnWood, "帰り木数量（VAR96）"));
            labels.Add(new KeyValuePair<int, string>(Light, "ライト（VAR244，R 章）"));
            labels.Add(new KeyValuePair<int, string>(SacredRing, "少魔指輪（VAR202，全局）"));
            labels.Add(new KeyValuePair<int, string>(Mimic, "ミミック状态（VAR68，R 章）"));
            labels.Add(new KeyValuePair<int, string>(MimicQuest, "ミミック母事件（VAR63，R 章）"));
            labels.Add(new KeyValuePair<int, string>(Ruby, "ルビー（VAR51，R 章）"));
            labels.Add(new KeyValuePair<int, string>(Photos, "写真进度（VAR69，R 章）"));
            labels.Add(new KeyValuePair<int, string>(Tablet, "石盤（VAR44，多章复用）"));
            labels.Add(new KeyValuePair<int, string>(Talisman, "御札（VAR236，R 章）"));
            labels.Add(new KeyValuePair<int, string>(IronPlate, "鉄の板（VAR237，R 章）"));
            labels.Add(new KeyValuePair<int, string>(Peach, "桃りんご（VAR239，R 章）"));
            labels.Add(new KeyValuePair<int, string>(Uhaan, "うはあん（VAR238，R 章）"));
            labels.Add(new KeyValuePair<int, string>(TienRepair, "チューリップ修复（VAR48，R 章）"));
            for (int i = 0; i < Characters.Length; i++)
            {
                CharacterDef c = Characters[i];
                AddLabel(labels, c.Name, "等级", c.Level);
                AddLabel(labels, c.Name, "当前HP", c.Hp);
                AddLabel(labels, c.Name, "HP上限", c.HpMax);
                AddLabel(labels, c.Name, "当前SP", c.Sp);
                AddLabel(labels, c.Name, "SP上限", c.SpMax);
                AddLabel(labels, c.Name, "经验值", c.Exp);
                AddLabel(labels, c.Name, "命中", c.Attack);
                AddLabel(labels, c.Name, "回避", c.Evade);
                AddLabel(labels, c.Name, "破坏", c.Damage);
                AddLabel(labels, c.Name, "耐久", c.Endurance);
                AddLabel(labels, c.Name, "知识", c.Knowledge);
                AddLabel(labels, c.Name, "好运", c.Luck);
                AddLabel(labels, c.Name, "武器编号", c.Weapon);
                AddLabel(labels, c.Name, "武器破坏", c.WeaponDamage);
                AddLabel(labels, c.Name, "武器SP", c.Stamina);
                AddLabel(labels, c.Name, "防具编号", c.Armor);
                AddLabel(labels, c.Name, "防御", c.Defense);
                AddLabel(labels, c.Name, "道具编号", c.Item);
            }
            return labels;
        }

        private static void AddLabel(List<KeyValuePair<int, string>> labels, string character, string field, int index)
        {
            labels.Add(new KeyValuePair<int, string>(index, character + " · " + field));
        }
    }

    internal sealed class SaveFile
    {
        public const int HeaderSize = 0x1000;
        public const int VarSysOffset = 0x870;
        public const int MaxVariables = 65536;

        private byte[] data;

        public string FilePath { get; private set; }
        public int PageOffset { get; private set; }
        public int ValueOffset { get; private set; }
        public int ValueCount { get; private set; }

        private SaveFile()
        {
        }

        public static SaveFile Load(string path)
        {
            if (String.IsNullOrEmpty(path))
                throw new InvalidDataException("没有指定存档文件。");
            if (!File.Exists(path))
                throw new FileNotFoundException("找不到存档文件。", path);

            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < HeaderSize + 16)
                throw new InvalidDataException("存档文件太小，不是 System3.5 存档。");

            string signature = Encoding.ASCII.GetString(bytes, 0, 32).TrimEnd('\0');
            if (signature != "System3.5 SavaData(c)ALICE-SOFT")
                throw new InvalidDataException("存档签名不匹配。");

            int version = ReadInt32(bytes, 0x20);
            if (version != 0x350200)
                throw new InvalidDataException("存档版本不是 0x350200。");

            int pageOffset = ReadInt32(bytes, VarSysOffset);
            if (pageOffset < HeaderSize || (long)pageOffset + 16L > bytes.Length)
                throw new InvalidDataException("变量页偏移无效。");

            int size = ReadInt32(bytes, pageOffset);
            int pageNo = ReadInt32(bytes, pageOffset + 4);
            if (pageNo != 0)
                throw new InvalidDataException("存档的第 0 页变量不存在。");
            if (size <= 0 || (size & 1) != 0 || size > MaxVariables * 2 ||
                (long)pageOffset + 16L + size > bytes.Length)
                throw new InvalidDataException("变量页大小无效。");

            SaveFile result = new SaveFile();
            result.FilePath = Path.GetFullPath(path);
            result.data = bytes;
            result.PageOffset = pageOffset;
            result.ValueOffset = pageOffset + 16;
            result.ValueCount = size / 2;
            return result;
        }

        public int GetInt(int index)
        {
            return Get(index);
        }

        public ushort Get(int index)
        {
            if (index < 0 || index >= ValueCount)
                throw new ArgumentOutOfRangeException("index");
            return ReadUInt16(data, ValueOffset + index * 2);
        }

        public void Set(int index, int value)
        {
            if (index < 0 || index >= ValueCount)
                throw new ArgumentOutOfRangeException("index");
            if (value < 0 || value > 0xffff)
                throw new ArgumentOutOfRangeException("value");
            WriteUInt16(data, ValueOffset + index * 2, value);
        }

        public List<KeyValuePair<int, ushort>> GetNonZeroValues()
        {
            List<KeyValuePair<int, ushort>> values = new List<KeyValuePair<int, ushort>>();
            for (int i = 0; i < ValueCount; i++)
            {
                ushort value = Get(i);
                if (value != 0)
                    values.Add(new KeyValuePair<int, ushort>(i, value));
            }
            return values;
        }

        public byte[] ToArray()
        {
            return (byte[])data.Clone();
        }

        public SaveFile Clone()
        {
            SaveFile copy = new SaveFile();
            copy.FilePath = FilePath;
            copy.data = (byte[])data.Clone();
            copy.PageOffset = PageOffset;
            copy.ValueOffset = ValueOffset;
            copy.ValueCount = ValueCount;
            return copy;
        }

        public void WriteTo(string path)
        {
            File.WriteAllBytes(path, data);
        }

        public static void ValidateFile(string path)
        {
            SaveFile loaded = Load(path);
            if (loaded.ValueCount <= 0)
                throw new InvalidDataException("自检失败：没有变量页。");
        }

        private static int ReadInt32(byte[] buffer, int offset)
        {
            return buffer[offset]
                | (buffer[offset + 1] << 8)
                | (buffer[offset + 2] << 16)
                | (buffer[offset + 3] << 24);
        }

        private static ushort ReadUInt16(byte[] buffer, int offset)
        {
            return (ushort)(buffer[offset] | (buffer[offset + 1] << 8));
        }

        private static void WriteUInt16(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)(value & 0xff);
            buffer[offset + 1] = (byte)((value >> 8) & 0xff);
        }
    }
}
