using System.Text.Json;
using Arena.Core.Content;
using Arena.Game.Lab;

namespace Arena.Simulation;

static class Situations
{
	public static int Execute(string[] args)
	{
		var source = DirectorySource.FindRepositoryContent();
		try
		{
			if (args is ["pin", var journal, var position, var target] && int.TryParse(position, out var step) && step >= 0)
			{
				Situation.Pin(source, RunTape.Read(journal), step).Save(target);
				return 0;
			}
			if (args is not ["situations", ..])
				throw new ArgumentException("Expected pin RUN.jsonl STEP NEW.json or situations [FILE.json ...].");
			var paths = args.Length > 1 ? args[1..] : Directory.GetFiles("tools/situations", "*.json").Order(StringComparer.Ordinal).ToArray();
			if (paths.Length == 0)
				throw new InvalidDataException("Empty situation library.");

			var failed = false;
			foreach (var path in paths)
			{
				var name = Path.GetFileNameWithoutExtension(path);
				try
				{
					var item = Situation.Read(path);
					var point = item.Replay(source, name);
					var run = point.Run;
					Console.WriteLine(JsonSerializer.Serialize(new
					{
						name, ok = true, steps = item.Trail.Moves.Length, check = item.Landing, board = run.Fight.Tableau.Id,
						phase = run.Status.ToString(), turn = run.Fight.Turn, gold = run.Gold, damage = run.Fight.TurnTotal
					}));
				}
				catch (Exception ex) when (IsInputError(ex))
				{
					failed = true;
					Console.WriteLine(JsonSerializer.Serialize(new { name, ok = false, error = ex.Message }));
				}
			}
			return failed ? 1 : 0;
		}
		catch (Exception ex) when (IsInputError(ex))
		{
			Console.Error.WriteLine(ex.Message);
			return 2;
		}
	}

	static bool IsInputError(Exception ex) => ex is IOException or UnauthorizedAccessException or JsonException
		or InvalidDataException or ArgumentException or InvalidOperationException or IndexOutOfRangeException
		or KeyNotFoundException or OverflowException;
}
