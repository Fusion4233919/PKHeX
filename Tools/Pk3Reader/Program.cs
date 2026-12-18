using System;
using System.IO;
using PKHeX.Core;

namespace PKHeX.Tools.Pk3Reader;

/// <summary>
/// Small console utility that reads Gen3 PKM files (*.pk3 / *.ek3, 80 or 100 bytes)
/// by delegating all parsing/decryption to <see cref="PK3"/> in PKHeX.Core.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("用法: Pk3Reader <文件.pk3> [更多文件...]");
            Console.WriteLine("  - 支持 100 字节 party 格式和 80 字节 stored 格式");
            Console.WriteLine("  - 加密数据(.ek3)会先解密再显示");
            Console.WriteLine("  - 可以把文件直接拖到 Pk3Reader.exe 上");
            Console.Write("PK3 path (回车退出): ");
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
                return 1;
            args = [input.Trim().Trim('"')];
        }

        var strings = GameInfo.GetStrings("en"); // 名称固定用英文，避免依赖当前 UI 语言
        var failed = 0;
        foreach (var path in args)
        {
            try
            {
                if (TryReadFile(path, strings, out var error))
                    continue;
                Console.Error.WriteLine(error);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[错误] 解析失败: {path}: {ex.Message}");
            }
            failed++;
        }
        return failed == 0 ? 0 : 1;
    }

    private static bool TryReadFile(string path, GameStrings s, out string error)
    {
        error = string.Empty;
        if (!File.Exists(path))
        {
            error = $"[错误] 文件不存在: {path}";
            return false;
        }

        byte[] raw;
        try
        {
            raw = File.ReadAllBytes(path);
        }
        catch (Exception ex)
        {
            error = $"[错误] 读取失败: {path}: {ex.Message}";
            return false;
        }

        var format = EntityFormat.GetFormat(raw);
        if (format != EntityFormatDetected.FormatPK3)
        {
            error = $"[错误] {path}: 不是 PK3 文件 (大小={raw.Length}, 检测结果={format})";
            return false;
        }

        bool hasPartyData = raw.Length >= 100;
        bool encrypted = PokeCrypto.IsEncrypted3(raw);
        // PK3 构造函数会自动处理：checksum 不匹配时先解密，80 字节时补零到 100 字节。
        var pk = new PK3(raw.AsMemory());

        Print(path, raw.Length, hasPartyData, encrypted, pk, s);
        return true;
    }

    private static void Print(string path, int fileSize, bool hasPartyData, bool encrypted, PK3 pk, GameStrings s)
    {
        Console.WriteLine(new string('=', 64));
        Console.WriteLine($"File        : {path}");
        Console.WriteLine($"Size        : {fileSize} bytes ({(hasPartyData ? "100 = party 格式" : "80 = stored 格式")})");
        Console.WriteLine($"Input       : {(encrypted ? "encrypted (已解密)" : "decrypted")}");
        Console.WriteLine($"Checksum    : 0x{pk.Checksum:X4}, valid={pk.ChecksumValid}, sanity=0x{pk.Sanity:X4}");
        Console.WriteLine($"ShuffleIdx  : {pk.PID % 24} (加密写回时选取的子块排列; 解密后的 .pk3 已是标准顺序)");
        if (!pk.ChecksumValid)
            Console.WriteLine("[警告] checksum 不匹配，数据可能损坏或不是有效 PK3。");
        if (pk.Species == 0)
            Console.WriteLine("[警告] Species = 0，这可能是一个空槽位。");
        Console.WriteLine();

        Console.WriteLine("=== 基本信息 ===");
        Console.WriteLine($"Species      : {pk.Species} {Name(s.specieslist, pk.Species)} (internal={pk.SpeciesInternal}, hasSpeciesFlag={pk.FlagHasSpecies})");
        Console.WriteLine($"Form         : {pk.Form} (Gen3 仅 Unown 有形态, 由 PID 决定)");
        Console.WriteLine($"PID          : 0x{pk.PID:X8}");
        Console.WriteLine($"TID16/SID16  : {pk.TID16} / {pk.SID16} (ID32=0x{pk.ID32:X8})");
        Console.WriteLine($"Shiny        : {pk.IsShiny} (TSV={pk.TSV}, PSV={pk.PSV})");
        Console.WriteLine($"Nature       : {pk.Nature} ({Name(s.natures, (int)pk.Nature)})");
        Console.WriteLine($"Gender       : {pk.Gender} ({GenderSymbol(pk.Gender)})");
        Console.WriteLine($"Ability      : {pk.Ability} {Name(s.abilitylist, pk.Ability)} (abilityBit={pk.AbilityBit}, AbilityNumber={pk.AbilityNumber})");
        Console.WriteLine($"Nickname     : \"{pk.Nickname}\" (IsNicknamed={pk.IsNicknamed})");
        Console.WriteLine($"OT           : \"{pk.OriginalTrainerName}\" (OTGender={pk.OriginalTrainerGender}, Friendship={pk.OriginalTrainerFriendship})");
        Console.WriteLine($"Language     : {pk.Language} {Name(s.languageNames, pk.Language)}");
        Console.WriteLine($"Version      : {pk.Version} ({GameInfo.GetVersionName(pk.Version)})");
        Console.WriteLine($"HeldItem     : {pk.HeldItem} {Name(s.GetItemStrings(pk.Context, pk.Version), pk.HeldItem)}");
        Console.WriteLine($"EXP / Level  : {pk.EXP} / {pk.CurrentLevel}");
        Console.WriteLine($"Egg          : IsEgg={pk.IsEgg} (IV32 bit30), FlagIsEgg={pk.FlagIsEgg} (0x13 bit2), BadEgg={pk.FlagIsBadEgg}");
        Console.WriteLine($"Fateful      : {pk.FatefulEncounter}");
        Console.WriteLine($"Pokerus      : strain={pk.PokerusStrain}, days={pk.PokerusDays}, raw=0x{pk.PokerusState:X2}");
        Console.WriteLine($"MetLocation  : {pk.MetLocation} ({GameInfo.GetLocationName(false, pk.MetLocation, pk.Format, pk.Generation, pk.Version)})");
        Console.WriteLine($"MetLevel     : {pk.MetLevel}");
        Console.WriteLine($"Ball         : {pk.Ball} ({Name(s.balllist, pk.Ball)})");
        Console.WriteLine($"Markings     : raw=0x{pk.MarkingValue:X1} (circle={pk.MarkingCircle}, triangle={pk.MarkingTriangle}, square={pk.MarkingSquare}, heart={pk.MarkingHeart})");
        Console.WriteLine();

        Console.WriteLine("=== 个体值 / 努力值 ===");
        Console.WriteLine($"IV           : HP={pk.IV_HP} ATK={pk.IV_ATK} DEF={pk.IV_DEF} SPE={pk.IV_SPE} SPA={pk.IV_SPA} SPD={pk.IV_SPD} (IV32=0x{pk.IV32:X8})");
        Console.WriteLine($"EV           : HP={pk.EV_HP} ATK={pk.EV_ATK} DEF={pk.EV_DEF} SPE={pk.EV_SPE} SPA={pk.EV_SPA} SPD={pk.EV_SPD}");
        Console.WriteLine($"HiddenPower  : type={NameSpan(s.HiddenPowerTypes, pk.HPType)}, power={pk.HPPower}");
        Console.WriteLine();

        Console.WriteLine("=== 招式 ===");
        PrintMove(s, 1, pk.Move1, pk.Move1_PP, pk.Move1_PPUps);
        PrintMove(s, 2, pk.Move2, pk.Move2_PP, pk.Move2_PPUps);
        PrintMove(s, 3, pk.Move3, pk.Move3_PP, pk.Move3_PPUps);
        PrintMove(s, 4, pk.Move4, pk.Move4_PP, pk.Move4_PPUps);
        Console.WriteLine();

        Console.WriteLine("=== 华丽大赛 / 缎带 ===");
        Console.WriteLine($"Contest      : Cool={pk.ContestCool} Beauty={pk.ContestBeauty} Cute={pk.ContestCute} Smart={pk.ContestSmart} Tough={pk.ContestTough} Sheen={pk.ContestSheen}");
        Console.WriteLine($"RibbonCount  : {pk.RibbonCount}");
        Console.WriteLine($"RibbonG3     : Cool={pk.RibbonCountG3Cool} Beauty={pk.RibbonCountG3Beauty} Cute={pk.RibbonCountG3Cute} Smart={pk.RibbonCountG3Smart} Tough={pk.RibbonCountG3Tough}");
        Console.WriteLine($"Ribbons      : ChampionG3={pk.RibbonChampionG3} Winning={pk.RibbonWinning} Victory={pk.RibbonVictory} Artist={pk.RibbonArtist} Effort={pk.RibbonEffort}");
        Console.WriteLine($"               ChampionBattle={pk.RibbonChampionBattle} ChampionRegional={pk.RibbonChampionRegional} ChampionNational={pk.RibbonChampionNational}");
        Console.WriteLine($"               Country={pk.RibbonCountry} National={pk.RibbonNational} Earth={pk.RibbonEarth} World={pk.RibbonWorld}");
        Console.WriteLine();

        Console.WriteLine("=== 队伍附加数据 (0x50..0x63) ===");
        if (!hasPartyData)
            Console.WriteLine("(输入为 80 字节 stored 格式，不含队伍数据，以下均为补零)");
        Console.WriteLine($"Status       : 0x{pk.Status_Condition:X8}");
        Console.WriteLine($"PartyLevel   : {pk.Stat_Level} (MailID={pk.HeldMailID})");
        Console.WriteLine($"PartyStats   : HP={pk.Stat_HPCurrent}/{pk.Stat_HPMax} ATK={pk.Stat_ATK} DEF={pk.Stat_DEF} SPE={pk.Stat_SPE} SPA={pk.Stat_SPA} SPD={pk.Stat_SPD}");
        var stats = pk.GetStats(pk.PersonalInfo);
        Console.WriteLine($"CalcStats    : H={stats[0]} A={stats[1]} B={stats[2]} S={stats[3]} C={stats[4]} D={stats[5]} (按当前 IV/EV/等级计算)");
        Console.WriteLine();

        Console.WriteLine("=== 解密后的数据 (0x00..0x4F, 共 80 字节) ===");
        DumpHex(pk.Data[..pk.SIZE_STORED]);
        if (hasPartyData)
        {
            Console.WriteLine("=== 队伍区 (0x50..0x63, 共 20 字节) ===");
            DumpHex(pk.Data[pk.SIZE_STORED..pk.SIZE_PARTY]);
        }
        Console.WriteLine();
    }

    private static void PrintMove(GameStrings s, int slot, int move, int pp, int ppups)
        => Console.WriteLine($"Move{slot}        : {move} {Name(s.movelist, move)} (PP={pp}, PPUps={ppups})");

    private static string Name(string[] list, int index)
        => (uint)index < (uint)list.Length ? list[index] : $"#{index}";

    private static string NameSpan(ReadOnlySpan<string> list, int index)
        => (uint)index < (uint)list.Length ? list[index] : $"#{index}";

    private static string GenderSymbol(int gender)
        => (uint)gender < (uint)GameInfo.GenderSymbolASCII.Count ? GameInfo.GenderSymbolASCII[gender] : "?";

    private static void DumpHex(ReadOnlySpan<byte> data)
    {
        for (int i = 0; i < data.Length; i += 16)
        {
            var chunk = data.Slice(i, Math.Min(16, data.Length - i));
            Console.Write($"{i:X4}: ");
            foreach (var b in chunk)
                Console.Write($"{b:X2} ");
            Console.WriteLine();
        }
    }
}
