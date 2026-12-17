using System;
using System.Text;

namespace R2Trainer
{
    internal sealed class ProgressInfo
    {
        public int StageNumber;
        public string StageText;
        public string MapText;
        public int MapId;
        public bool MiriJoined;
        public bool HasSacredRing;
        public int MimicState;
        public int MimicQuest;
        public int Photos;
        public int ReturnWood;
        public int Light;
        public int Ruby;
        public int Talisman;
        public int IronPlate;
        public int Peach;
        public int Uhaan;
        public int Tablet;
        public int TienRepair;
        public int Conscience;

        public string ToDisplayText()
        {
            string mimic = MimicState == 0 ? "未发现"
                : MimicState == 1 ? "已获得ミミック"
                : MimicState == 2 ? "已完成母事件"
                : "未识别(" + MimicState + ")";
            StringBuilder text = new StringBuilder();
            text.Append("推断章节：").Append(StageText).Append("（基于地图与进度变量推断）\r\n");
            text.Append("当前/最近地图：").Append(MapText).Append("\r\n");
            text.Append("关键状态：米莉").Append(MiriJoined ? "已入队" : "未入队")
                .Append(" ｜ 少魔指輪：").Append(HasSacredRing ? "已持有" : "未持有")
                .Append(" ｜ ミミック：").Append(mimic)
                .Append(" ｜ 写真：").Append(Photos).Append("/5\r\n");
            text.Append("其它：帰り木 ").Append(ReturnWood)
                .Append(" ｜ ライト ").Append(Light != 0 ? "已持有" : "未持有")
                .Append(" ｜ ルビー ").Append(Ruby != 0 ? "已持有" : "未持有")
                .Append(" ｜ 良心：").Append(Conscience).Append(" / 20");
            return text.ToString();
        }

        public string ToStageHint()
        {
            if (StageNumber == 2 || StageNumber == 4)
                return "当前推断：" + StageText + "。带“R 章”标注的剧情物品在本章有效；其他章节中同名变量含义不同。";
            if (StageNumber == 0)
                return "无法可靠判断当前章节；标记为“R 章”的剧情物品在其他阶段可能代表别的事件，请格外谨慎。";
            return "当前推断：" + StageText + "。带“R 章”标注的剧情物品通常不适用于本章（变量分章节复用），请勿随意修改。";
        }
    }

    internal static class SaveProgress
    {
        public static ProgressInfo Describe(SaveFile save)
        {
            if (save == null)
                throw new ArgumentNullException("save");
            ProgressInfo info = new ProgressInfo();
            info.MapId = save.Get(208);
            info.MiriJoined = save.Get(206) != 0;
            info.HasSacredRing = save.Get(GameVars.SacredRing) != 0;
            info.MimicState = save.Get(GameVars.Mimic);
            info.MimicQuest = save.Get(GameVars.MimicQuest);
            info.Photos = save.Get(GameVars.Photos);
            info.ReturnWood = save.Get(GameVars.ReturnWood);
            info.Light = save.Get(GameVars.Light);
            info.Ruby = save.Get(GameVars.Ruby);
            info.Talisman = save.Get(GameVars.Talisman);
            info.IronPlate = save.Get(GameVars.IronPlate);
            info.Peach = save.Get(GameVars.Peach);
            info.Uhaan = save.Get(GameVars.Uhaan);
            info.Tablet = save.Get(GameVars.Tablet);
            info.TienRepair = save.Get(GameVars.TienRepair);
            info.Conscience = save.Get(93);

            bool stage6Flag = save.Get(249) != 0 || save.Get(250) != 0 || save.Get(251) != 0 || save.Get(252) != 0 || save.Get(253) != 0;
            int mapId = info.MapId;
            if (mapId == 22 || (mapId >= 32 && mapId <= 36))
                info.StageNumber = 1;
            else if ((mapId >= 42 && mapId <= 46) || mapId == 53 || mapId == 76)
                info.StageNumber = info.MiriJoined ? 4 : 2;
            else if ((mapId >= 58 && mapId <= 61) || mapId == 64)
                info.StageNumber = info.MiriJoined ? 5 : 3;
            else if ((mapId >= 86 && mapId <= 91) || mapId == 97 || stage6Flag)
                info.StageNumber = 6;
            else
                info.StageNumber = 0;

            if (info.StageNumber == 1)
                info.StageText = "Stage 1 · A 镇 / B 迷宫";
            else if (info.StageNumber == 2)
                info.StageText = "Stage 2 · R 镇 / C 迷宫";
            else if (info.StageNumber == 3)
                info.StageText = "Stage 3 · D 迷宫";
            else if (info.StageNumber == 4)
                info.StageText = "Stage 4 · R 镇 / C 迷宫";
            else if (info.StageNumber == 5)
                info.StageText = "Stage 5 · D 迷宫";
            else if (info.StageNumber == 6)
                info.StageText = "Stage 6 · Z 镇 / Y 迷宫 / 最终区域";
            else
                info.StageText = "无法可靠判断（非地图场景或进度特殊）";

            info.MapText = DescribeMap(mapId);
            return info;
        }

        public static string DescribeMap(int mapId)
        {
            if (mapId == 22)
                return "A 镇 · 广场（Stage 1）";
            if (mapId >= 32 && mapId <= 36)
                return "B 迷宫 第 " + (mapId - 31) + " 区（Stage 1）";
            if (mapId >= 42 && mapId <= 46)
                return "C 迷宫 第 " + (mapId - 41) + " 区（Stage 2/4）";
            if (mapId == 53)
                return "C 迷宫 · ミル2 区域（Stage 2/4）";
            if (mapId >= 58 && mapId <= 61)
                return "D 迷宫 第 " + (mapId - 57) + " 区（Stage 3/5）";
            if (mapId == 64)
                return "D 迷宫 · 拷问区域（Stage 3/5）";
            if (mapId == 76)
                return "R 镇 · 广场（Stage 2/4）";
            if (mapId >= 86 && mapId <= 91)
                return "Y 迷宫 第 " + (mapId - 85) + " 区（Stage 6）";
            if (mapId == 97)
                return "Z 镇 · 广场（Stage 6）";
            return "非地图场景 / 未知（VAR208=" + mapId + "）";
        }
    }
}
