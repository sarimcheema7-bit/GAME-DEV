// Story point system (unit-tested): what each action is worth and the
// chapter rank from the chapter's score against its par
public static class ScoreRules
{
    public const int Kill = 100;
    public const int ComboStep = 10;       // × combo position (1, 2, 3)
    public const int PerfectDodge = 250;
    public const int WeakHit = 50;
    public const int LoreLog = 500;

    public static int ComboHit(int comboIndex) => ComboStep * (comboIndex + 1);

    // S at par or better, then A ≥ 75%, B ≥ 50%, C below
    public static string Rank(int score, int par)
    {
        if (par <= 0) return "S";
        float k = score / (float)par;
        return k >= 1f ? "S" : k >= 0.75f ? "A" : k >= 0.5f ? "B" : "C";
    }
}
