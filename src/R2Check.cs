using System;
using System.IO;

namespace R2Trainer
{
    internal static class CheckProgram
    {
        private static int Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.Error.WriteLine("Usage: R2Check <save.asd> [--selftest]");
                return 2;
            }

            try
            {
                SaveFile save = SaveFile.Load(args[0]);
                Console.WriteLine("signature=OK");
                Console.WriteLine("pageOffset=0x{0:X}", save.PageOffset);
                Console.WriteLine("valueCount={0}", save.ValueCount);
                Console.WriteLine("money={0}", save.Get(GameVars.Money));
                Console.WriteLine("money2={0}", save.Get(GameVars.Money2));
                for (int i = 0; i < GameVars.Characters.Length; i++)
                {
                    CharacterDef c = GameVars.Characters[i];
                    Console.WriteLine("{0}: level={1} hp={2}/{3} sp={4}/{5} exp={6}",
                        c.Name,
                        save.Get(c.Level),
                        save.Get(c.Hp),
                        save.Get(c.HpMax),
                        save.Get(c.Sp),
                        save.Get(c.SpMax),
                        save.Get(c.Exp));
                }

                if (args.Length > 1 && args[1] == "--selftest")
                {
                    string temp = Path.Combine(Path.GetTempPath(), "r2trainer_" + Guid.NewGuid().ToString("N") + ".asd");
                    try
                    {
                        File.Copy(args[0], temp, true);
                        SaveFile working = SaveFile.Load(temp);
                        int originalMoney = working.Get(GameVars.Money);
                        byte[] originalBytes = working.ToArray();
                        working.Set(GameVars.Money, 60000);
                        working.Set(GameVars.Characters[0].Hp, 28);
                        string backup = SaveWriter.Write(working, temp, originalBytes);
                        SaveFile reloaded = SaveFile.Load(temp);
                        if (reloaded.Get(GameVars.Money) != 60000)
                            throw new InvalidDataException("写回后金钱校验失败。");
                        if (reloaded.Get(GameVars.Characters[0].Hp) != 28)
                            throw new InvalidDataException("写回后 HP 校验失败。");
                        if (!File.Exists(backup))
                            throw new InvalidDataException("备份文件没有生成。");
                        SaveFile old = SaveFile.Load(backup);
                        if (old.Get(GameVars.Money) != originalMoney)
                            throw new InvalidDataException("备份内容校验失败。");
                        Console.WriteLine("selftest=OK");
                    }
                    finally
                    {
                        if (File.Exists(temp))
                            File.Delete(temp);
                        if (File.Exists(temp + ".bak"))
                            File.Delete(temp + ".bak");
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAILED: " + ex.Message);
                return 1;
            }
        }
    }
}
