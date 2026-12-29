using System.Text.Json;

namespace Felt;

internal static class Replay
{
    // 乱数やエンジンを再起動せず、保存された出目と着手だけで終局を検証する。
    public static void Verify(string file)
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes(file));
        var root = json.RootElement;
        if (root.GetProperty("game").GetString() != "Backgammon" ||
            root.GetProperty("rules").GetString() != "single-v1" ||
            root.GetProperty("schemaVersion").GetInt32() != 1)
            throw new FormatException("Unsupported record");
        var history = root.GetProperty("moves").Deserialize<Move[]>(JsonSerializerOptions.Web);
        if (history == null || history.Length == 0 || history[0].Die1 == history[0].Die2)
            throw new FormatException("Invalid opening");
        var game = new Game(history[0].Die1 > history[0].Die2);
        foreach (var move in history)
        {
            if (move.Side != game.Side) throw new FormatException("Wrong side");
            game.Play(new Roll(move.Die1, move.Die2), move.Play);
        }
        if (game.Result == null || root.GetProperty("result").GetString() != game.Result ||
            root.GetProperty("reason").GetString() != game.Reason)
            throw new FormatException("Inconsistent result");
        Console.WriteLine($"Replay OK: {game.History.Count} turns, {game.Result}");
    }
}
