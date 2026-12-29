namespace Felt;

internal static class Checks
{
    public static void Run()
    {
        void Check(bool condition, string test)
        {
            if (!condition) throw new Exception(test);
        }

        var start = new Position();
        Check(start.Pips(true) == 167 && start.Pips(false) == 167, "initial pips");
        Check(start.Turns(new(3, 1)).Any(t => t.ToString() == "8/5,6/5"), "opening 31");
        Check(start.Turns(new(6, 6)).All(t => t.Steps.Length == 4), "double");
        var closed = Position.Example(true, 1, 0, (24, -2), (23, -2), (4, 1));
        Check(closed.Turns(new(1, 2)).Single().ToString() == "pass", "bar pass");
        var hit = Position.Example(true, 1, 0, (24, -1), (23, -2), (4, 1));
        var entered = hit.Turns(new(1, 2));
        Check(entered.All(t => t.Steps[0].From == 25 && t.After.AmberBar == 1 && t.After.BlueBar == 0), "entry and hit");
        Check(entered.Any(t => t.ToString() == "25/24,24/22"), "continue after entry");
        var amber = Position.Example(false, 0, 1, (1, 1), (2, 2));
        Check(amber.Turns(new(1, 2)).Single().ToString() == "25/1,1/3", "amber entry");
        var one = Position.Example(true, 0, 0, (5, 1), (2, -2));
        Check(one.Turns(new(1, 2)).Single().ToString() == "5/3", "larger die");
        var order = Position.Example(true, 0, 0, (7, 1), (1, -2));
        Check(order.Turns(new(6, 1)).Single().ToString() == "7/6,6/0", "must play both");
        var last = Position.Example(false, 0, 0, (22, -1), (1, 1));
        Check(last.Turns(new(6, 6)).Single().ToString() == "22/0", "final double");
        var home = Position.Example(true, 0, 0, (5, 1), (2, 1), (24, -1));
        Check(home.Turns(new(6, 6)).Single().ToString() == "5/0,2/0", "oversize");
        Check(home.Turns(new(2, 2)).Any(t => t.Steps[0].From == 2), "exact");
        var outside = Position.Example(true, 0, 0, (7, 1), (1, 1), (24, -1));
        Check(outside.Turns(new(1, 3)).All(t => t.Steps[0].From == 7), "outside home");
        var partial = Position.Example(true, 2, 0, (19, -2), (24, -2));
        Check(partial.Turns(new(2, 2)).All(t => t.Steps.Length == 4 && t.Steps[1].From == 25), "two entries");
        var game = new Game();
        try { game.Play(new(1, 3), "8/5"); throw new Exception("accepted incomplete play"); }
        catch (ArgumentException) { Check(game.History.Count == 0 && game.Current.First, "illegal mutation"); }

        for (int seed = 0; seed < 16; seed++)
        {
            var rng = new Random(seed);
            var dice = Roll.Throw(rng, true);
            var replay = new Game(dice.A > dice.B);
            while (replay.Result == null)
            {
                var moves = replay.Current.Turns(dice);
                if (moves.Count == 0) throw new Exception($"seed {seed} ply {replay.History.Count} {dice} {replay.Side} off {replay.Current.Off(true)} {replay.Current.Off(false)}");
                var choice = seed % 2 == 0 ? Strategy.Choose(moves, rng) : moves[rng.Next(moves.Count)];
                replay.Play(dice, choice.ToString());
                var p = replay.Current;
                Check(p.Off(true) >= 0 && p.Off(false) >= 0, "stone count");
                dice = Roll.Throw(rng, false);
            }
            Check(replay.Result == (replay.Current.Off(true) == 15 ? "first-win" : "second-win"), "winner");
        }
        Console.WriteLine("Felt OK: rules and 16 games");
    }
}
