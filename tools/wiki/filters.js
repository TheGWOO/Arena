// A direct link is a hypothesis, with a direction and a set of valid starts.
const graph = new Map(library.rows.map(r => [r.slug, []]));
for (const [from, to, tag, sign, modes] of library.links) {
	graph.get(from).push({other: to, tag, sign, modes, source: true});
	graph.get(to).push({other: from, tag, sign, modes, source: false});
}
const unique = list => [...new Set(list)].sort((a, b) => a.localeCompare(b, "fr", {numeric: true}));
const relatedLinks = (row, mode) => graph.get(row.slug).filter(l => !mode || l.modes.includes(mode));
const combos = (row, mode) => unique(relatedLinks(row, mode).filter(l => l.sign > 0).map(l => l.tag));
const capital = word => word[0].toLocaleUpperCase("fr") + word.slice(1);
const price = row => row.cost != null ? row.cost + " PA" :
	row.gold != null ? row.gold + " or" : row.rarity === "legendary" ? "Butin de boss" : "";
const attack = row => ({melee: "Contact", ranged: "Distance", charge: "Charge"})[row.attack];
const rank = row => row.boss ? "Boss" : attack(row);
const facets = {
	mot: {label: "Mot-clé", values: r => r.keywords},
	synergie: {label: "Synergie", values: combos},
	famille: {label: "Archétype", values: r => r.zones},
	cout: {label: "Coût", values: r => [price(r)]},
	rarete: {label: "Rareté", values: r => [rarity[r.rarity]]},
	type: {label: "Adversaire", values: r => r.boss ? ["Boss", attack(r)] : [attack(r)]}
};
const searchable = r => [r.name, r.text, r.trait, context[r.slug], tier(r), rank(r), price(r),
	...r.keywords, ...r.zones].filter(Boolean).join(" ");
function matches(row, mode, params) {
	if (mode && !row.modes.includes(mode)) return false;
	for (const [name, facet] of Object.entries(facets)) {
		const value = params.get(name);
		if (value && !facet.values(row, mode).includes(value)) return false;
	}
	if (!params.get("q")) return true;
	const text = normalize(searchable(row) + " " + combos(row, mode).join(" "));
	return normalize(params.get("q")).split(" ").every(word => text.includes(word));
}

function entryTags(row) {
	const tag = (name, value) => {
		const mode = $("#mode")?.value;
		const path = mode && row.modes.includes(mode) ? "/" + mode : "";
		const params = new URLSearchParams({[name]: value});
		return `<a class="tag ${name}" href="#codex/tous${path}?${params}" title="${facets[name].label}">${escapeText(value)}</a>`;
	};
	const list = [...row.keywords.map(word => tag("mot", word)), ...row.zones.map(zone => tag("famille", zone))];
	return list.length ? `<div class="tags">${list.join("")}</div>` : "";
}

function pairings(row) {
	const mode = $("#mode")?.value;
	const links = relatedLinks(row, row.modes.includes(mode) ? mode : "");
	if (!links.length) return;
	const options = unique(links.map(l => l.tag));
	const current = $("#synergie")?.value;
	const picks = options.map(tag => `<option ${tag === current ? "selected" : ""} value="${escapeText(tag)}">${escapeText(capital(tag))}</option>`);
	$("#interactions").innerHTML = `<details class="pairs" ${options.includes(current) ? "open" : ""}>
		<summary>Pistes de synergie</summary>
		<label class="select"><select id="pair" aria-label="Interaction">${picks.join("")}</select></label>
		<div id="partners"></div></details>`;
	const select = $("#pair");
	select.onchange = () => {
		const result = links.filter(l => l.tag === select.value);
		const headings = [row.name + " peut aider", "Peut aider " + row.name, row.name + " peut gêner", "Peut gêner " + row.name];
		$("#partners").innerHTML = headings.map((label, i) => {
			const slugs = unique(result.filter(l => (l.source ? 0 : 1) + (l.sign < 0 ? 2 : 0) === i).map(l => l.other));
			const targets = slugs.map(slug => items.get(slug)).sort(byName);
			return targets.length ? eye(escapeText(label)) + targets.map(t => strip(t.slug)).join("") : "";
		}).join("");
	};
	select.onchange();
}

function showCodex(group, bookmarks, start, query) {
	const mode = Object.hasOwn(library.trials, start) ? start : "";
	const params = new URLSearchParams(bookmarks ? "" : query);
	const groups = group ? [group] : Object.keys(sections);
	const pool = groups.flatMap(family);
	const available = (rows, key) => unique(rows.flatMap(r => facets[key].values(r, "")).filter(Boolean));
	const choices = Object.fromEntries(Object.keys(facets).map(k => [k, available(pool, k)]));
	for (const [k, v] of [...params]) {
		if (k !== "q" && (!Object.hasOwn(choices, k) || !choices[k].includes(v))) params.delete(k);
	}
	const address = (key, trial) => {
		const path = trial ? "/" + (key || "tous") + "/" + trial : key ? "/" + key : "";
		const filtered = new URLSearchParams(params);
		for (const [k, v] of params) {
			if (key && k !== "q" && !available(family(key), k).includes(v)) filtered.delete(k);
		}
		return "#codex" + path + (filtered.size ? "?" + filtered : "");
	};
	const tab = (key, title) => `<a data-group="${key}" href="${escapeText(address(key, mode))}" ${key === group ? 'aria-current="page"' : ""}>${title}</a>`;
	const select = (id, label, options) => `<label class="select"><select id="${id}" aria-label="${label}">
		<option value="">${label}</option>${Object.entries(options).map(([v, n]) => `<option value="${escapeText(v)}">${escapeText(n)}</option>`).join("")}</select></label>`;
	const controls = Object.entries(choices).filter(([, values]) => values.length).map(([k, values]) =>
		select(k, facets[k].label, Object.fromEntries(values.map(v => [v, capital(v)])))).join("");
	main.innerHTML = pageTitle(edition, bookmarks ? "Mes signets" : "Codex",
		bookmarks ? next("codex", "Voir le codex") :
		`<button class="text-btn" id="random">${icon("shuffle")} Une fiche au hasard</button>`) +
		(bookmarks ? "" : `<div class="filters"><div class="tabs">${tab("", "Tout")}${Object.entries(sections).map(([k, v]) => tab(k, v)).join("")}</div>
			${select("mode", "Tous les départs", library.trials)}</div>
			<div class="tools">
				<label class="narrow">${icon("find")}<input type="search" id="q" placeholder="Nom ou effet…" aria-label="Nom ou effet" autocomplete="off"></label>
				<button id="toggleFilters" aria-expanded="false" aria-controls="facets">${icon("sliders")} Filtres</button>
				<div id="facets">${controls}</div>
			</div>
			<div id="selection" aria-live="polite"></div>`) + `<div id="grid"></div>`;

	function refresh() {
		const trial = $("#mode")?.value;
		const selected = pool.filter(r => (!bookmarks || saved.has(r.slug)) && matches(r, trial, params)).sort(byName);
		$("#grid").innerHTML = groups.map(k => {
			const rows = selected.filter(r => r.group === k);
			return rows.length ? heading(sections[k], `<small>${rows.length} fiche${rows.length > 1 ? "s" : ""}</small>`) +
				`<div class="cards ${k === "heros" ? "duo" : ""}">${rows.map(card).join("")}</div>` : "";
		}).join("");
		if (bookmarks) {
			$("#grid").insertAdjacentHTML("beforeend", saved.size ?
				`<p class="hint">${persistent ? "Signets conservés dans ce navigateur." : "Les signets restent disponibles dans cet onglet."}</p>` :
				`<div class="empty">${icon("save")}<h2>Aucun signet</h2>
				<p>Pour retrouver une fiche ici, sélectionne le signet en haut de la fiche.</p>${next("codex", "Ouvrir le codex")}</div>`);
			return;
		}
		$("#random").disabled = !selected.length;
		$("#random").onclick = () => openItem(selected[Math.floor(Math.random() * selected.length)].slug);
		if (!selected.length) $("#grid").innerHTML = `<div class="empty">${icon("find")}<h2>Aucune fiche</h2>
			<p>Retire un filtre ou change de départ.</p></div>`;
		// Keep selected values removable even when another start makes the combination empty.
		for (const select of document.querySelectorAll("#facets select")) {
			const others = new URLSearchParams(params);
			others.delete(select.id);
			const possible = new Set(pool.filter(r => matches(r, trial, others))
				.flatMap(r => facets[select.id].values(r, trial)));
			for (const option of select.options) {
				option.disabled = Boolean(option.value && !option.selected && !possible.has(option.value));
			}
		}
		const pills = [...params].filter(([k]) => k !== "q").map(([k, v]) =>
			`<button class="tag" data-drop="${k}">${facets[k].label} · ${escapeText(capital(v))} ${icon("cross")}</button>`);
		$("#selection").innerHTML = trial || params.size ?
			`<b>${selected.length} sur ${pool.length}</b> ${pills.join("")}<button id="reset">Tout effacer</button>` : "";
		document.querySelectorAll("[data-group]").forEach(a => a.hash = address(a.dataset.group, trial));
	}
	if (!bookmarks) {
		const toggle = $("#toggleFilters");
		toggle.onclick = () => toggle.setAttribute("aria-expanded", toggle.getAttribute("aria-expanded") !== "true");
		const update = () => {
			history.replaceState(null, "", address(group, $("#mode").value));
			refresh();
		};
		$("#mode").value = mode;
		$("#mode").onchange = update;
		for (const field of document.querySelectorAll("#facets select, #q")) {
			field.value = params.get(field.id) || "";
			const change = () => {
				if (field.value) params.set(field.id, field.value);
				else params.delete(field.id);
				update();
			};
			if (field.id === "q") field.oninput = change;
			else field.onchange = change;
		}
		$("#selection").onclick = e => {
			const drop = e.target.closest("[data-drop]")?.dataset.drop;
			if (drop) {
				params.delete(drop);
				document.getElementById(drop).value = "";
			} else if (e.target.closest("#reset")) {
				for (const key of [...params.keys()]) params.delete(key);
				for (const field of document.querySelectorAll("#facets select, #q, #mode")) field.value = "";
			} else return;
			update();
		};
	}
	refresh();
}
