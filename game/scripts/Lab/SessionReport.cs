using System.Net;
using System.Text;

namespace Arena.Game.Lab;

/// <summary>One self-contained, script-free local page. Only marker images link out to adjacent files.</summary>
internal static class SessionReport
{
	internal static string Render(IReadOnlyList<Observation> rows)
	{
		var runs = rows.GroupBy(r => r.RunId).Select(g => g.ToArray()).ToArray();
		var html = new StringBuilder(Header);
		html.Append("<header><strong>ARENA</strong> · LABO</header><h1>Journal de session</h1>");
		html.Append($"<p>Parties · {runs.Length} &emsp; Temps actif · {Time(runs.Sum(r => r[^1].Ms))} &emsp; Repères · {rows.Count(r => r.Action == "mark")}</p>");
		html.Append("<nav>");
		for (var i = 0; i < runs.Length; i++)
			html.Append($"<a href='#p{i}'>{i + 1:00} · {Text(runs[i][0].Hero)} · {Result(runs[i])}</a>");
		html.Append("</nav>");
		for (var i = 0; i < runs.Length; i++)
			WriteRun(html, runs[i], i);
		return html.Append("</main></body></html>").ToString();
	}

	static void WriteRun(StringBuilder html, Observation[] rows, int index)
	{
		var first = rows[0];
		var last = rows[^1];
		html.Append($"<article id='p{index}'><header>Partie {index + 1:00} · {Result(rows)} · {Time(last.Ms)}</header>");
		html.Append($"<h2>{Text(first.Hero)} <small>{Text(first.Detail)}</small></h2>");
		html.Append($"<p>Graine <code>{Text(first.Seed)}</code> · Version {Text(first.Version)} · {Text(first.RunId)}</p>");
		foreach (var mark in rows.Where(row => row.Action == "mark"))
		{
			html.Append($"<aside><strong>{Time(mark.Ms)} · Salle {mark.Room} · Tour {mark.Turn}</strong> {Text(mark.Detail)} ");
			if (mark.Shot.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && LocalName(mark.Shot))
				html.Append($"<a href='./{mark.Shot}'>Voir la capture ↗</a>");
			html.Append($"<div><code>--resume {Text(mark.RunId)}.jsonl --step {mark.Step}</code></div></aside>");
		}
		html.Append("<div class='pair'><section><h3>Rythme par salle</h3>");
		WritePace(html, rows);
		html.Append("</section><section><h3>Sorts lancés</h3>");
		WriteSpells(html, rows);
		html.Append("</section></div>");
		html.Append($"<h3>Dernier équipement</h3><p>{Kit(last)}</p>");
		html.Append($"<details><summary>Chronologie · {last.Step} actions</summary>");
		html.Append($"<p>Depuis le dossier du rapport, reprendre à l’action N avec <code>--resume {Text(first.RunId)}.jsonl --step N</code>.</p>");
		WriteTimeline(html, rows);
		html.Append("</details></article>");
	}

	// Attribute an interval to the state the player was looking at, including time across a marker.
	static void WritePace(StringBuilder html, Observation[] rows)
	{
		var rooms = rows.Select((r, i) => (Row: r, Duration: i + 1 < rows.Length ? rows[i + 1].Ms - r.Ms : 0))
			.GroupBy(e => e.Row.Room)
			.Select(g => new
			{
				Number = g.Key,
				Board = g.FirstOrDefault(e => e.Row.Phase == "Fighting").Row?.Board ?? "Portes",
				Fight = g.Where(e => e.Row.Phase == "Fighting").Sum(e => e.Duration),
				Reward = g.Where(e => e.Row.Phase == "Reward").Sum(e => e.Duration),
				Shop = g.Where(e => e.Row.Phase is "Shop" or "Pack").Sum(e => e.Duration),
			}).ToArray();
		var max = rooms.Max(r => Math.Max(r.Fight, Math.Max(r.Reward, r.Shop)));
		html.Append("<table><tr><th>Salle</th><th>Combat</th><th>Butin</th><th>Boutique</th></tr>");
		foreach (var room in rooms)
		{
			html.Append($"<tr><td>{room.Number} · {Text(room.Board)}</td>");
			foreach (var ms in new[] { room.Fight, room.Reward, room.Shop })
				html.Append($"<td>{Time(ms)}{Bar(ms, max)}</td>");
			html.Append("</tr>");
		}
		html.Append("</table><p>Durées actives en min et s, essais cumulés. La boutique inclut les packs. Les portes et la fin sont hors graphique.</p>");
	}

	static void WriteSpells(StringBuilder html, Observation[] rows)
	{
		html.Append($"<p>Dégâts sur les ennemis au lancer, excédent compris. Entre les tours · {rows.Where(r => r.Action == "endTurn").Sum(r => r.Damage)} dégâts.</p>");
		var casts = rows.Where(r => r.Action == "cast").ToArray();
		var unused = rows.SelectMany(r => r.Spells).Except(casts.Select(c => c.Detail)).ToArray();
		if (unused.Length != 0)
			html.Append($"<p>Équipés sans être lancés · {List(unused)}</p>");
		if (casts.Length == 0)
		{
			html.Append("<p>Aucun sort lancé.</p>");
			return;
		}
		var groups = casts.GroupBy(r => r.Detail).OrderByDescending(g => g.Count()).ToArray();
		html.Append("<table><tr><th>Sort</th><th>Lancers</th><th>Dégâts</th><th>Pic</th></tr>");
		foreach (var group in groups)
			html.Append($"<tr><td>{Text(group.Key)}</td><td>{group.Count()}{Bar(group.Count(), groups[0].Count())}</td><td>{group.Sum(r => r.Damage)}</td><td>{group.Max(r => r.Damage)}</td></tr>");
		html.Append("</table>");
		var pairs = new Dictionary<(string, string), int>();
		Observation? previous = null;
		foreach (var row in rows)
		{
			if (row.Action == "cast")
			{
				if (previous is not null && previous.Room == row.Room && previous.Turn == row.Turn)
				{
					var key = (previous.Detail, row.Detail);
					pairs[key] = pairs.GetValueOrDefault(key) + 1;
				}
				previous = row;
			}
			else if (row.Action is not ("move" or "mark" or "undo"))
				previous = null;
		}
		if (pairs.Count > 0)
		{
			html.Append("<h3>Enchaînements du même tour</h3>");
			foreach (var ((a, b), count) in pairs.OrderByDescending(p => p.Value).Take(3))
				html.Append($"<div>{Text(a)} → {Text(b)} <strong>×{count}</strong></div>");
		}
	}

	static void WriteTimeline(StringBuilder html, Observation[] rows)
	{
		html.Append("<div class='scroll'><table><tr><th>N</th><th>Temps</th><th>Salle · Tour</th><th>Action et offres disponibles ensuite</th><th>PV</th><th>PA</th><th>PM</th><th>Or</th></tr>");
		Observation? before = null;
		foreach (var r in rows)
		{
			html.Append($"<tr><td>{r.Step}</td><td>{Time(r.Ms)}</td><td>{r.Room} · {r.Turn}</td><td><b>{Text(Label(r.Action))}</b> {Text(r.Detail)}");
			if (r.Target.Length > 0)
				html.Append($" → {Text(r.Target)}");
			if (r.Damage != 0)
				html.Append($" · <strong>{r.Damage} dégâts</strong>");
			if (r.Offers.Length > 0 && (before is null || before.Phase != r.Phase || !before.Offers.SequenceEqual(r.Offers)))
				html.Append($"<div>Offres · {List(r.Offers)}</div>");
			if (before is null || !before.Spells.SequenceEqual(r.Spells) || !before.Relics.SequenceEqual(r.Relics))
				html.Append($"<div>{Kit(r)}</div>");
			html.Append($"</td><td>{r.Hp}</td><td>{r.Ap}</td><td>{r.Mp}</td><td>{r.Gold}</td></tr>");
			before = r;
		}
		html.Append("</table></div>");
	}

	static string Result(Observation[] rows)
	{
		var outcome = rows.LastOrDefault(r => r.Action is "won" or "lost");
		var exit = rows.LastOrDefault(r => r.Action is "abandon" or "quit" or "replay" or "fork");
		var result = string.Join(" · ", new[] { outcome, exit }.OfType<Observation>().Select(r => Label(r.Action)));
		if (result.Length == 0)
			result = "En cours";
		return rows.Any(r => r.Assisted) ? $"{result} · assistée" : result;
	}

	internal static string Label(string action) => action switch
	{
		"start" => "Départ", "cast" => "Sort", "move" => "Déplacement", "undo" => "Annulation", "endTurn" => "Fin du tour",
		"finish" => "Fin du combat", "retry" => "Nouvel essai", "choose" => "Choix", "skip" => "Passer", "buy" => "Achat",
		"reroll" => "Renouvellement", "reserve" => "Réservation", "depot" => "Destination", "openPack" => "Ouverture",
		"engrave" => "Gravure", "pact" => "Pacte", "rest" => "Repos", "leave" => "Sortie", "door" => "Porte",
		"continue" => "Poursuite", "edit" => "Modification", "mark" => "Repère", "won" => "Victoire", "lost" => "Défaite",
		"abandon" => "Abandon", "replay" => "Relance", "quit" => "Sortie du jeu", "win" => "Victoire forcée",
		"auto" => "Script", "fork" => "Nouvel essai", _ => action,
	};

	static string Kit(Observation row) => $"Sorts · {List(row.Spells)}<br>Reliques · {List(row.Relics)}";
	static string List(string[] values) => values.Length == 0 ? "—" : Text(string.Join(" / ", values));
	static string Text(string value) => WebUtility.HtmlEncode(value);
	static bool LocalName(string name) => name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
	static string Time(long ms) => $"{ms / 60000}:{ms / 1000 % 60:00},{ms / 100 % 10}";
	static string Bar(long value, long max) => $"<progress aria-hidden='true' value='{value}' max='{Math.Max(1, max)}'></progress>";

	const string Header = """
		<!doctype html><html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
		<title>Arena · Journal de session</title>
		<style>
		:root{color-scheme:dark;--edge:#59404d;--amber:#ffbd52;--jade:#6fe4b5;--mute:#d4b8aa}
		*{box-sizing:border-box}
		body{margin:0;background:#160f1d;color:#ffe8c8;font:15px/1.5 system-ui,sans-serif;font-variant-numeric:tabular-nums}
		main{max-width:1120px;padding:4vw 3vw;margin:auto;overflow-wrap:anywhere}
		header,h3{font-size:13px;font-weight:700;letter-spacing:1.5px;text-transform:uppercase;color:var(--amber)}
		h1,h2,h3,p{margin:6px 0 12px}h1{font-size:clamp(28px,5vw,48px);line-height:1.1}h2{font-size:28px}
		small,p,td div,th{font-size:14px;color:var(--mute);font-weight:400}strong,a,summary{color:var(--jade)}
		code{color:#fff3dc}a,summary{cursor:pointer;text-underline-offset:3px}a:hover,summary:hover{color:white}
		nav{display:flex;flex-wrap:wrap;gap:6px}nav a{padding:5px 12px;border:1px solid var(--edge);border-radius:16px;text-decoration:none}
		article{background:#241624;border:1px solid var(--edge);border-radius:12px;padding:clamp(14px,3vw,32px);margin-top:24px}
		article:target{border-color:var(--amber)}aside{border-left:3px solid var(--jade);padding:8px 14px;background:#1a2228;margin:8px 0}
		.pair{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,395px),1fr));gap:26px;margin:22px 0}
		table{width:100%;border-collapse:collapse;text-align:left}td,th{padding:6px 8px;border-bottom:1px solid var(--edge)}
		td:not(:first-child),th{white-space:nowrap}progress{width:100%;min-width:40px;height:7px;display:block;accent-color:var(--amber)}
		section+section progress{accent-color:var(--jade)}section,.scroll{overflow:auto}
		summary{padding:12px 0;font-weight:600}.scroll td:nth-child(4){white-space:normal;min-width:240px}.scroll tr:hover{background:#3d2535}
		</style></head><body><main>
		""";
}
