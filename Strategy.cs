namespace Felt;

internal static class Strategy
{
    // １ターン分の全手順を比較する。盤上で同じ形に戻る別手順は同点。
    internal static Turn Choose(List<Turn> turns, Random random)
    {
        int best = int.MinValue;
        int ties = 0;
        var chosen = turns[0];
        foreach (var turn in turns)
        {
            int score = Evaluate(turn.After);
            if (score < best) continue;
            if (score > best) { best = score; ties = 0; }
            if (random.Next(++ties) == 0) chosen = turn;
        }
        return chosen;
    }

    private static int Evaluate(Position p)
    {
        if (p.Off(p.First) == 15) return 100000;
        int score = 3 * (p.Pips(!p.First) - p.Pips(p.First)) + 10 * p.Off(p.First);
        int wall = 0;
        for (int d = 1; d <= 24; d++)
        {
            int count = p.Own(p.Distance(d));
            if (count >= 2)
            {
                // 自陣の封鎖と連続した壁を評価。過度な積み重ねは避ける。
                score += (d <= 6 ? 13 : 6) + 5 * Math.Min(wall++, 5) - 2 * Math.Max(0, count - 4);
                continue;
            }
            wall = 0;
            if (count != 1) continue;
            // 相手の進む方向から一振りの片方だけで当たる目を数える。
            int shots = 0;
            for (int i = Math.Max(1, d - 6); i < d; i++)
                if (p.Own(p.Distance(i)) < 0) shots++;
            if (d <= 6 && (p.First ? p.AmberBar : p.BlueBar) > 0) shots++;
            score -= 2 + Math.Min(4, shots) * (5 + (25 - d) / 3);
        }
        return score;
    }
}
