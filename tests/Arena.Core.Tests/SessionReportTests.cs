using System.Net;
using Arena.Game.Lab;

namespace Arena.Core.Tests;

public class SessionReportTests
{
	static Observation Start(string id = "partie") =>
		new(id, 0, 0, "start", 1, "Place", 1, "Fighting", 30, 5, 0, ["Flair", "Javelot"], [], [], Hero: "Silence");

	[Fact]
	public void The_next_decision_does_not_hide_the_outcome()
	{
		var r = Start();
		var html = SessionReport.Render([r, r with { Action = "won" }, r with { Action = "replay" }]);
		Assert.Contains("Victoire · Relance", html);
	}

	[Fact]
	public void Time_belongs_to_the_previous_phase_even_across_a_marker_and_a_pack()
	{
		var r = Start();
		var html = SessionReport.Render([
			r,
			r with { Action = "mark", Ms = 2000 },
			r with { Action = "finish", Ms = 5100, Phase = "Reward", Offers = ["A", "B"] },
			r with { Action = "choose", Ms = 6300, Phase = "Shop", Offers = ["C"] },
			r with { Action = "openPack", Ms = 8000, Phase = "Pack" },
			r with { Action = "skip", Ms = 8600, Phase = "Shop" },
			r with { Action = "leave", Ms = 9800, Phase = "Doors", Room = 2 },
			r with { Action = "quit", Ms = 14000, Phase = "Doors", Room = 2 },
		]);
		Assert.Contains("value='5100' max='5100'", html);
		Assert.Contains("value='1200' max='5100'", html);
		Assert.Contains("value='3500' max='5100'", html);
		Assert.Contains("A / B", html);
		Assert.Contains("0:14,0", html);
	}

	[Fact]
	public void Count_casts_but_never_join_a_pair_across_a_retry_or_a_fork()
	{
		var start = Start();
		var a = start with { Action = "cast", Detail = "Flair" };
		var b = start with { Action = "cast", Detail = "Javelot", Damage = 36 };
		var branch = Start("fork") with { Assisted = true };
		var html = WebUtility.HtmlDecode(SessionReport.Render([
			start, a, start with { Action = "move" }, b, start with { Action = "retry" }, a, b with { Damage = 51 },
			branch, a with { RunId = branch.RunId }, branch with { Action = "abandon" },
		]));
		Assert.Contains("Flair → Javelot <strong>×2", html);
		Assert.DoesNotContain("Javelot → Flair", html);
		Assert.Contains("<td>87</td><td>51</td>", html);
		Assert.Contains("Abandon · assistée", html);
	}

	[Fact]
	public void The_bookmark_points_to_its_step_and_only_links_to_local_capture_names()
	{
		var r = Start();
		var mark = r with { Action = "mark", Step = 12, Shot = "capture-1.png", Detail = "<b>À revoir</b>" };
		var html = SessionReport.Render([
			r, mark, mark with { Shot = "../escape.png" }, mark with { Shot = "https://example.org/a.png" },
			mark with { Shot = "x' onclick='attack.png" }, mark with { Shot = "", Offers = ["<script>"] },
		]);
		Assert.Contains("--resume partie.jsonl --step 12", html);
		Assert.Contains("href='./capture-1.png'", html);
		Assert.Contains("&lt;b&gt;", html);
		Assert.DoesNotContain("<script>", html);
		Assert.DoesNotContain("escape.png", html);
		Assert.DoesNotContain("onclick", html);
		Assert.DoesNotContain("example.org", html);
	}
}
