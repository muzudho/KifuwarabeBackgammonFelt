using System.Text;
using System.Text.Json;
using Felt;

Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false);
if (args is ["--self-test"])
{
    Checks.Run();
    return;
}

if (args is ["--verify-record", var path])
{
    Replay.Verify(path);
    return;
}

string[] commands = ["name", "version", "protocol_version", "known_command", "list_commands",
    "get_options", "setoption", "clear_board", "play", "genmove", "legal_moves", "showboard", "quit"];
var options = JsonSerializer.Serialize(new { schemaVersion = 1, id = "felt-options", fields = new object[]
{
    new { id = "RandomOnly", label = "ランダム着手", type = "boolean", defaultValue = "false" },
    new { id = "Seed", label = "乱数種", type = "integer", minimum = -1, maximum = int.MaxValue, defaultValue = "-1" }
}});
Game game = new();
bool randomOnly = false;
Random random = new();
while (Console.ReadLine() is { } line)
{
    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length == 0) continue;
    try
    {
        string reply = parts switch
        {
            ["name"] => "KifuwarabeBackgammonFelt",
            ["version"] => "0.1.0",
            ["protocol_version"] => "backgammon-gtp-v1",
            ["known_command", var key] => (key == "backgammon-gtp-v1" || commands.Contains(key)) ? "true" : "false",
            ["list_commands"] => string.Join('\n', commands),
            ["get_options"] => options,
            ["setoption", "RandomOnly", var flag] when bool.TryParse(flag, out bool on) => SetRandom(on),
            ["setoption", "Seed", var s] when int.TryParse(s, out int seed) && seed >= -1 => SetSeed(seed),
            ["clear_board"] => Reset(true),
            ["clear_board", "second"] => Reset(false),
            ["play", var color, var dice, var move] when color == game.Side => Play(Parse(dice), move),
            ["genmove", var color, var dice] when color == game.Side => Generate(Parse(dice)),
            ["legal_moves", var dice] when game.Result == null => string.Join(" ", game.Current.Turns(Parse(dice))),
            ["showboard"] => $"{game.Side} {game.Current.BlueBar}/{game.Current.AmberBar} " +
                string.Join(",", Enumerable.Range(1, 24).Select(i => game.Current[i])),
            ["quit"] => "",
            _ => throw new ArgumentException("Invalid command, option or turn")
        };
        Console.WriteLine($"= {reply}\n");
        if (parts is ["quit"]) break;
    }
    catch (Exception error) when (error is ArgumentException or InvalidOperationException)
    {
        Console.WriteLine($"? {error.Message}\n");
    }
}

Roll Parse(string dice)
{
    if (dice is not [>= '1' and <= '6', >= '1' and <= '6']) throw new ArgumentException("Invalid dice");
    return new(dice[0] - '0', dice[1] - '0');
}

string SetRandom(bool value) { randomOnly = value; return ""; }
string SetSeed(int seed) { random = seed == -1 ? new() : new(seed); return ""; }
string Reset(bool first) { game = new Game(first); return ""; }
string Play(Roll dice, string move) { game.Play(dice, move); return move; }

string Generate(Roll dice)
{
    if (game.Result != null) throw new InvalidOperationException("Game over");
    var moves = game.Current.Turns(dice);
    var chosen = randomOnly ? moves[random.Next(moves.Count)] : Strategy.Choose(moves, random);
    return Play(dice, chosen.ToString());
}
