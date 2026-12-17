using System;

namespace R2Trainer
{
    internal sealed class StoryEnumOption
    {
        public readonly int Value;
        public readonly string Text;

        public StoryEnumOption(int value, string text)
        {
            Value = value;
            Text = text;
        }

        public override string ToString()
        {
            return Value + " " + Text;
        }
    }

    internal sealed class StoryFieldDef
    {
        public readonly int VarIndex;
        public readonly string Title;
        public readonly string ScopeDetail;
        public readonly string Explanation;
        public readonly bool IsNumeric;
        public readonly int NumericMax;
        public readonly bool IsRisky;
        public readonly StoryEnumOption[] Options;

        private StoryFieldDef(int varIndex, string title, string scopeDetail, string explanation,
            bool isNumeric, int numericMax, bool isRisky, StoryEnumOption[] options)
        {
            VarIndex = varIndex;
            Title = title;
            ScopeDetail = scopeDetail;
            Explanation = explanation;
            IsNumeric = isNumeric;
            NumericMax = numericMax;
            IsRisky = isRisky;
            Options = options;
        }

        public static StoryFieldDef Numeric(int varIndex, string title, string scopeDetail, string explanation, int max, bool risky)
        {
            return new StoryFieldDef(varIndex, title, scopeDetail, explanation, true, max, risky, null);
        }

        public static StoryFieldDef Enum(int varIndex, string title, string scopeDetail, string explanation, bool risky, params StoryEnumOption[] options)
        {
            return new StoryFieldDef(varIndex, title, scopeDetail, explanation, false, 0, risky, options);
        }
    }

    internal static class StoryItemCatalog
    {
        public static readonly StoryFieldDef[] Fields =
        {
            StoryFieldDef.Numeric(GameVars.ReturnWood, "帰り木（数量）", "A/R 章通用道具，全局数量",
                "在营地或部分剧情中使用可返回城镇，每次消耗 1 个；建议数量 0–99，槽位按 16 位原样保留。", 65535, false),
            StoryFieldDef.Enum(GameVars.Light, "ライト（R 章）", "仅 R 章脚本使用（Stage 2/4）",
                "R 章商店 50G 购买，用于进入部分暗处区域。", false,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已持有")),
            StoryFieldDef.Enum(GameVars.SacredRing, "少魔指輪（全局）", "全局（Shiel 剧情道具）",
                "DM02 事件获得后持续有效；Shiel 状态栏会显示。", false,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已持有")),
            StoryFieldDef.Enum(GameVars.Mimic, "ミミック（R 章）", "R 章（Stage 2/4）；其他章节中该槽位可能另有含义",
                "C 迷宫宝箱获得ミミック；在 R 章道具屋交还母ミミック后完成。", true,
                new StoryEnumOption(0, "未发现"), new StoryEnumOption(1, "已获得ミミック"), new StoryEnumOption(2, "已完成母事件")),
            StoryFieldDef.Enum(GameVars.MimicQuest, "ミミック母事件（R 章）", "R 章（Stage 2/4）剧情标志",
                "0 未受理 → 1 在道具屋接受寻母委托 → 2 在 C 迷宫调查石像 → 3 石像事件结束。", true,
                new StoryEnumOption(0, "未受理"), new StoryEnumOption(1, "已接受委托"), new StoryEnumOption(2, "调查石像中"), new StoryEnumOption(3, "事件结束")),
            StoryFieldDef.Enum(GameVars.Ruby, "ルビー（R 章）", "R 章（Stage 2/4）；B/Y 章该变量被复用于其他事件",
                "C 迷宫获得的红宝石，用于开启深处的房间。", true,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已持有")),
            StoryFieldDef.Enum(GameVars.Photos, "写真（R 章）", "R 章（Stage 2/4）写真事件进度",
                "0 未开始；1–4 逐步推进；5 找到摄影师ぺぺ并完成写真事件。", true,
                new StoryEnumOption(0, "未开始"), new StoryEnumOption(1, "进度 1"), new StoryEnumOption(2, "进度 2"),
                new StoryEnumOption(3, "进度 3"), new StoryEnumOption(4, "进度 4"), new StoryEnumOption(5, "写真事件完成")),
            StoryFieldDef.Enum(GameVars.Tablet, "石盤（多章复用）", "B/C/D/Y 等章节的迷宫都会写入此槽位（不限于 R 章）",
                "石盤在多个章节的迷宫中都会出现；取 1 表示持有该章的石盤。", true,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已持有")),
            StoryFieldDef.Enum(GameVars.Talisman, "御札（R 章）", "R/C 章（Stage 2/4）剧情道具",
                "CM04 获得御札；在 C 章恶魔事件中使用后变为 2。", true,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已获得御札"), new StoryEnumOption(2, "已使用（恶魔事件）")),
            StoryFieldDef.Enum(GameVars.IronPlate, "鉄の板（R 章）", "R/C 章（Stage 2/4）剧情道具",
                "C 迷宫镜之间获得的铁板。", true,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已持有")),
            StoryFieldDef.Enum(GameVars.Peach, "桃りんご（R 章）", "R/C 章（Stage 2/4）交换道具",
                "C 迷宫恶魔处获得的桃りんご，可在 R 章酒馆交换。", true,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已持有")),
            StoryFieldDef.Enum(GameVars.Uhaan, "うはあん（R 章）", "R/C 章（Stage 2/4）交换道具",
                "用桃りんご在 R 章酒馆换得，之后可在 C 章交给ミイラ。", true,
                new StoryEnumOption(0, "未持有"), new StoryEnumOption(1, "已持有")),
            StoryFieldDef.Enum(GameVars.TienRepair, "チューリップ修复（R章）", "R/C 章（Stage 2/4）；Stage 1 中该槽位另有用途",
                "Maria 装备チューリップ１时需为 1 才能在战斗中攻击。", true,
                new StoryEnumOption(0, "未修复"), new StoryEnumOption(1, "已修复（可攻击）"))
        };

        public static int IndexOfVar(int varIndex)
        {
            for (int i = 0; i < Fields.Length; i++)
            {
                if (Fields[i].VarIndex == varIndex)
                    return i;
            }
            return -1;
        }

        public static bool IsRiskyVar(int varIndex)
        {
            int index = IndexOfVar(varIndex);
            return index >= 0 && Fields[index].IsRisky;
        }
    }
}
