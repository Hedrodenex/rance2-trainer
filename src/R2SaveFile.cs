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
        public const int StackInfoOffset = 0x860;
        public const int StringVarsOffset = 0x864;
        public const int VarSysOffset = 0x870;
        public const int VarSysCount = 256;
        public const int MaxVariables = 65536;
        public const int MinValueCount = 254;
        private const int RegionHeaderSize = 16;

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
            if (bytes.Length < HeaderSize + RegionHeaderSize)
                throw new InvalidDataException("存档文件太小，不是 System3.5 存档。");

            string signature = Encoding.ASCII.GetString(bytes, 0, 32).TrimEnd('\0');
            if (signature != "System3.5 SavaData(c)ALICE-SOFT")
                throw new InvalidDataException("存档签名不匹配。");

            int version = ReadInt32(bytes, 0x20);
            if (version != 0x350200)
                throw new InvalidDataException("存档版本不是 0x350200。");

            List<DataRegion> regions = new List<DataRegion>();
            ParseStack(bytes, regions);
            ParseStringVars(bytes, regions);

            int pageOffset = -1;
            int pageSize = 0;
            for (int pageNumber = 0; pageNumber < VarSysCount; pageNumber++)
            {
                int offset = ReadInt32(bytes, VarSysOffset + pageNumber * 4);
                if (offset == 0)
                {
                    if (pageNumber == 0)
                        throw new InvalidDataException("存档的第 0 页变量不存在。");
                    continue;
                }

                EnsureRegionHeader(bytes, offset, "变量页 " + pageNumber);
                int size = ReadInt32(bytes, offset);
                int storedPageNumber = ReadInt32(bytes, offset + 4);
                if (storedPageNumber != pageNumber)
                    throw new InvalidDataException(
                        "变量页 " + pageNumber + " 的页号字段为 " + storedPageNumber + "。");
                if (size <= 0 || (size & 1) != 0 || size > MaxVariables * 2)
                    throw new InvalidDataException("变量页 " + pageNumber + " 的大小无效。");
                EnsureRange(
                    bytes,
                    offset,
                    RegionHeaderSize + (long)size,
                    "变量页 " + pageNumber);
                if (pageNumber == 0)
                {
                    if (size / 2 < MinValueCount)
                        throw new InvalidDataException("第 0 页变量数量不足以包含已确认字段。");
                    pageOffset = offset;
                    pageSize = size;
                }
                regions.Add(new DataRegion(
                    offset,
                    offset + RegionHeaderSize + size,
                    "变量页 " + pageNumber));
            }
            if (pageOffset < 0)
                throw new InvalidDataException("存档的第 0 页变量不存在。");
            ValidateRegions(regions);

            SaveFile result = new SaveFile();
            result.FilePath = Path.GetFullPath(path);
            result.data = bytes;
            result.PageOffset = pageOffset;
            result.ValueOffset = pageOffset + RegionHeaderSize;
            result.ValueCount = pageSize / 2;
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
            Load(path);
        }

        private static void ParseStack(byte[] bytes, IList<DataRegion> regions)
        {
            int offset = ReadInt32(bytes, StackInfoOffset);
            if (offset == 0)
                throw new InvalidDataException("存档缺少调用栈区。");
            EnsureRegionHeader(bytes, offset, "调用栈");
            int size = ReadInt32(bytes, offset);
            if (size < 0)
                throw new InvalidDataException("调用栈长度无效。");
            EnsureRange(bytes, offset, RegionHeaderSize + (long)size, "调用栈");
            regions.Add(new DataRegion(
                offset,
                offset + RegionHeaderSize + size,
                "调用栈"));
        }

        private static void ParseStringVars(byte[] bytes, IList<DataRegion> regions)
        {
            int offset = ReadInt32(bytes, StringVarsOffset);
            if (offset == 0)
                throw new InvalidDataException("存档缺少字符串变量区。");
            EnsureRegionHeader(bytes, offset, "字符串变量");
            int byteSize = ReadInt32(bytes, offset);
            int count = ReadInt32(bytes, offset + 4);
            int maxLength = ReadInt32(bytes, offset + 8);
            if (byteSize < 0 || count < 0 || maxLength < 0)
                throw new InvalidDataException("字符串变量区头部无效。");
            EnsureRange(
                bytes,
                offset,
                RegionHeaderSize + (long)byteSize,
                "字符串变量");

            int cursor = offset + RegionHeaderSize;
            int end = cursor + byteSize;
            for (int index = 0; index < count; index++)
            {
                int zero = FindZero(bytes, cursor, end);
                if (zero < 0)
                    throw new InvalidDataException("字符串变量区中的字符串数量或长度不匹配。");
                cursor = zero + 1;
            }
            if (cursor != end)
                throw new InvalidDataException("字符串变量区存在未声明的额外字节。");
            regions.Add(new DataRegion(offset, end, "字符串变量"));
        }

        private static void EnsureRegionHeader(
            byte[] bytes,
            int offset,
            string name)
        {
            EnsureRange(bytes, offset, RegionHeaderSize, name + " 头部");
        }

        private static void EnsureRange(
            byte[] bytes,
            int offset,
            long length,
            string name)
        {
            if (offset < HeaderSize ||
                length < 0 ||
                (long)offset + length > bytes.Length)
            {
                throw new InvalidDataException(name + " 的偏移或长度越界。");
            }
        }

        private static void ValidateRegions(IList<DataRegion> regions)
        {
            List<DataRegion> sorted = new List<DataRegion>(regions);
            sorted.Sort(delegate(DataRegion left, DataRegion right)
            {
                int compared = left.Start.CompareTo(right.Start);
                if (compared != 0)
                    return compared;
                return left.End.CompareTo(right.End);
            });
            for (int index = 1; index < sorted.Count; index++)
            {
                if (sorted[index].Start < sorted[index - 1].End)
                {
                    throw new InvalidDataException(
                        sorted[index - 1].Name + " 与 " +
                        sorted[index].Name + " 的存储区域重叠。");
                }
            }
        }

        private static int FindZero(byte[] bytes, int start, int end)
        {
            for (int offset = start; offset < end; offset++)
            {
                if (bytes[offset] == 0)
                    return offset;
            }
            return -1;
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

        private sealed class DataRegion
        {
            public readonly int Start;
            public readonly int End;
            public readonly string Name;

            public DataRegion(int start, int end, string name)
            {
                Start = start;
                End = end;
                Name = name;
            }
        }
    }
}
