namespace PKHeX.Core;

/// <summary>
/// Common trainer names used in the program.
/// </summary>
public static class TrainerName
{
    public const string GameFreakJPN = "ゲーフリ";
    public const string GameFreakINT = "GF";

    public const string ProgramJPN = "ＰＫＨｅＸ";
#if FMOD
    public const string ProgramINT = "Fusion";
#else
    public const string ProgramINT = "PKHeX";
#endif
}
