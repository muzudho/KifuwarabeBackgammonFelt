namespace Felt;

// 盤上は青の視点で1～24。青は減少、琥珀は増加。盤外は手番側から見た25と0。
public readonly record struct Step(int From, int To, int Die)
{
    public override string ToString() => $"{From}/{To}";
}

public readonly record struct Roll(int A, int B)
{
    public static Roll Throw(Random rng, bool opening)
    {
        Roll roll;
        do roll = new(rng.Next(1, 7), rng.Next(1, 7));
        while (opening && roll.A == roll.B);
        return roll;
    }

    public override string ToString() => $"{A}{B}";
}

public sealed record Turn(Step[] Steps, Position After)
{
    public override string ToString() => Steps.Length == 0 ? "pass" : string.Join(",", Steps.Select(s => s.ToString()));
}

public sealed class Position
{
    private readonly int[] points = new int[25];
    public bool First { get; }
    public int BlueBar { get; private set; }
    public int AmberBar { get; private set; }
    public int Bar => First ? BlueBar : AmberBar;
    public int this[int point] => points[point];
    public int Own(int point) => First ? points[point] : -points[point];
    public int Distance(int point) => First ? point : 25 - point;

    public Position(bool first = true)
    {
        First = first;
        foreach (var (point, count) in new[] { (24, 2), (13, 5), (8, 3), (6, 5) })
        {
            points[point] = count;
            points[25 - point] = -count;
        }
    }

    private Position(Position source, bool first)
    {
        First = first;
        points = (int[])source.points.Clone();
        BlueBar = source.BlueBar;
        AmberBar = source.AmberBar;
    }

    public Position OtherSide() => new(this, !First);

    public int Off(bool blue)
    {
        int off = 15 - (blue ? BlueBar : AmberBar);
        for (int i = 1; i <= 24; i++) off -= Math.Max(0, blue ? points[i] : -points[i]);
        return off;
    }

    public int Pips(bool blue)
    {
        int total = 25 * (blue ? BlueBar : AmberBar);
        for (int i = 1; i <= 24; i++)
            total += blue ? Math.Max(0, points[i]) * i : Math.Max(0, -points[i]) * (25 - i);
        return total;
    }

    private IEnumerable<Step> Steps(int die)
    {
        if (Bar > 0)
        {
            int entry = Distance(25 - die);
            if (Own(entry) > -2) yield return new(25, entry, die);
            yield break;
        }

        int farthest = 24;
        while (farthest > 0 && Own(Distance(farthest)) <= 0) farthest--;
        for (int distance = farthest; distance > 0; distance--)
        {
            int from = Distance(distance);
            if (Own(from) <= 0) continue;
            if (distance > die)
            {
                int to = Distance(distance - die);
                if (Own(to) > -2) yield return new(from, to, die);
            }
            else if (farthest <= 6 && (distance == die || distance == farthest))
                yield return new(from, 0, die);
        }
    }

    // 合法手の列挙中と対局室での部分手順のプレビューにだけ使う。
    public Position ApplyStep(Step step)
    {
        var next = new Position(this, First);
        int sign = First ? 1 : -1;
        if (step.From != 25) next.points[step.From] -= sign;
        else if (First) next.BlueBar--;
        else next.AmberBar--;
        if (step.To != 0)
        {
            if (Own(step.To) == -1)
            {
                next.points[step.To] = 0;
                if (First) next.AmberBar++;
                else next.BlueBar++;
            }
            next.points[step.To] += sign;
        }
        return next;
    }

    // 両順を最後まで展開してから、出目の使用義務で絞る。途中で手詰まりになった枝も比較する。
    public List<Turn> Turns(Roll roll)
    {
        if (roll.A is < 1 or > 6 || roll.B is < 1 or > 6) throw new ArgumentOutOfRangeException(nameof(roll));
        var turns = new List<Turn>();
        if (Off(true) == 15 || Off(false) == 15) return turns;
        int length = roll.A == roll.B ? 4 : 2;
        var path = new Step[length];
        int best = 0;
        void Visit(Position pos, int depth, int firstDie, int secondDie)
        {
            bool moved = false;
            if (depth < length)
            {
                foreach (var step in pos.Steps(depth == 0 ? firstDie : secondDie))
                {
                    moved = true;
                    path[depth] = step;
                    Visit(pos.ApplyStep(step), depth + 1, firstDie, secondDie);
                }
            }
            if (moved || depth < best) return;
            if (depth > best)
            {
                best = depth;
                turns.Clear();
            }
            turns.Add(new(path[..depth], pos));
        }

        Visit(this, 0, roll.A, roll.B);
        if (roll.A != roll.B) Visit(this, 0, roll.B, roll.A);
        if (roll.A != roll.B && best == 1 && turns.Any(t => t.Steps[0].Die == Math.Max(roll.A, roll.B)))
            turns.RemoveAll(t => t.Steps[0].Die == Math.Min(roll.A, roll.B));
        return turns.DistinctBy(t => t.ToString()).ToList();
    }

    internal static Position Example(bool first, int blueBar, int amberBar, params (int Point, int Stones)[] setup)
    {
        var p = new Position(first) { BlueBar = blueBar, AmberBar = amberBar };
        Array.Clear(p.points);
        foreach (var (point, stones) in setup) p.points[point] = stones;
        return p;
    }
}

public sealed record Move(string Side, int Die1, int Die2, string Play);

public sealed class Game(bool blueStarts = true)
{
    public Position Current { get; private set; } = new(blueStarts);
    public List<Move> History { get; } = [];
    public string? Result { get; private set; }
    public string? Reason { get; private set; }
    public string Side => Current.First ? "first" : "second";

    public void Play(Roll roll, string play)
    {
        if (Result != null) throw new InvalidOperationException("Game over");
        var turn = Current.Turns(roll).FirstOrDefault(t => t.ToString() == play)
            ?? throw new ArgumentException("Illegal play");
        History.Add(new(Side, roll.A, roll.B, play));
        if (turn.After.Off(Current.First) == 15)
        {
            Result = Side + "-win";
            Reason = "bear-off";
        }
        else if (History.Count >= 1000)
        {
            Result = "draw";
            Reason = "turn-limit";
        }
        Current = turn.After.OtherSide();
    }
}
