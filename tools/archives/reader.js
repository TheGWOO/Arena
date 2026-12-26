const $ = selector => document.querySelector(selector);
const main = $("#main");
const detail = $("#detail");
const lookup = $("#lookup");
const items = new Map(library.rows.map(row => [row.slug, row]));
const sections = {heros: "Héros", sorts: "Sorts", reliques: "Reliques", bestiaire: "Bestiaire"};
const chapter = {vision: "Vision", chronique: "Chronique", laboratoire: "Laboratoire"};
const names = {heros: "Héros", sorts: "Sort", reliques: "Relique", bestiaire: "Ennemi"};
const rarity = {common: "Commun", uncommon: "Peu commun", rare: "Rare", legendary: "Légendaire"};
const notes = [...experiments, ...journal];
const plates = new Map();
const saved = new Set();
const storage = "arena.archives.signets.v1";
let persistent = true;
try {
	for (const slug of JSON.parse(localStorage.getItem(storage) || "[]")) {
		if (items.has(slug)) saved.add(slug);
	}
} catch { persistent = false; }

function escapeText(value) {
	return String(value).replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll('"', "&quot;");
}
const icon = name => `<svg aria-hidden="true"><use href="#${name}"/></svg>`;
const eye = word => `<span class="eyebrow">${word}</span>`;
const next = (href, title) => `<a class="link" href="#${href}">${title} ${icon("arrow")}</a>`;
const heading = (title, right = "") => `<div class="section"><h2>${title}</h2><i></i>${right}</div>`;
const category = row => row.boss ? "Boss" : names[row.group];
const byName = (a, b) => a.name.localeCompare(b.name, "fr");
const family = key => library.rows.filter(r => r.group === key);
const noteArt = n => n.art || n.links[0];

// Keep one URL per full atlas. SVG viewports display the original game crops at any scale.
function png(key) {
	if (!plates.has(key)) {
		const raw = atob(images[key]);
		const bytes = new Uint8Array(raw.length);
		for (let i = 0; i < raw.length; i++) bytes[i] = raw.charCodeAt(i);
		plates.set(key, URL.createObjectURL(new Blob([bytes], {type: "image/png"})));
		delete images[key];
	}
	return plates.get(key);
}
function art(slug) {
	const [sheet, x, y, w, h] = items.get(slug).art;
	const [width, height] = library.sizes[sheet];
	return `<svg aria-hidden="true" class="cut" viewBox="${x} ${y} ${w} ${h}" style="aspect-ratio:${w}/${h}">
		<svg x="${x}" y="${y}" width="${w}" height="${h}" overflow="hidden">
			<image href="${png(sheet)}" x="-${x}" y="-${y}" width="${width}" height="${height}"/>
		</svg></svg>`;
}
function picture(slug) {
	const row = items.get(slug);
	return `<span class="thumb ${row.group}">${art(slug)}</span>`;
}
function displayName(row) {
	return escapeText(row.name.replaceAll("'", "’"));
}
function strip(slug) {
	const row = items.get(slug);
	return `<button class="strip" data-item="${slug}">${picture(slug)}<span>${displayName(row)}</span>${icon("arrow")}</button>`;
}
function block(key, cover) {
	return `<a href="#codex/${key}" class="volume ${key}">
		<div class="plate"><div class="halo"></div>${cover}</div>
		<div class="caption"><h3>${sections[key]}</h3><span>${family(key).length}</span>${icon("arrow")}</div>
	</a>`;
}
function home() {
	return `<section class="cover">
		<div class="cover-art" style="background-image:url(${png("cover")})"></div>
		<div class="cover-text">
			<div class="eyebrow">${icon("star")} Phase I &nbsp;·&nbsp; Exploration</div>
			<h1>Les Archives<br><em>d’Arena</em></h1>
			<p>La v6 est prête pour ton prochain essai.</p>
			<a href="#laboratoire" class="cta">Voir les trois départs ${icon("arrow")}</a>
		</div>
	</section>
	${heading("Le codex", next("codex", "Tout parcourir"))}
	<div class="volumes">
		${block("heros", art("heros/rodeur") + art("heros/bretteur"))}
		${block("sorts", art("sorts/javelot"))}
		${block("reliques", art("reliques/couronne"))}
		${block("bestiaire", art("bestiaire/behemoth"))}
	</div>
	${heading("Au fil du projet")}
	<div class="stories">
		${storyLink("vision", "Tes intentions", "Le placement fait la différence", "sorts/feinte")}
		${storyLink("laboratoire/convoy", "Au laboratoire", "Le secret du Dépôt", "bestiaire/poudrier")}
		${storyLink("chronique/places", "Ton retour", "Quand tout va bien ensemble", "reliques/fauve-draft")}
	</div>`;
}
function storyLink(href, label, title, slug) {
	return `<a class="story" href="#${href}">${picture(slug)}<div>${eye(label)}<h3>${title}</h3></div>${icon("arrow")}</a>`;
}
function pageTitle(label, title, extra = "") {
	return `<div class="page-title"><div>${eye(label)}<h1>${title}</h1></div>${extra}</div>`;
}

function tier(row) {
	if (row.group === "reliques") {
		if (row.rarity === "uncommon") return "Peu commune";
		if (row.rarity === "common") return "Commune";
	}
	return rarity[row.rarity];
}
function card(row) {
	const meta = row.trait || (row.group === "sorts" ? row.cost + " PA" :
		row.rarity ? tier(row) :
		row.boss ? "Boss" : {melee: "Contact", ranged: "Distance", charge: "Charge"}[row.attack]);
	return `<button class="card ${row.group}" data-item="${row.slug}">
		<div class="plate">${art(row.slug)}${saved.has(row.slug) ? icon("save") : ""}</div>
		<div class="card-text"><strong>${displayName(row)}</strong><small>${escapeText(meta)}</small></div>
	</button>`;
}
function showCodex(group, bookmarks, start) {
	const current = Object.hasOwn(library.trials, start) ? start : "";
	const address = (key, mode) => mode ? "#codex/" + (key || "tous") + "/" + mode : "#codex" + (key ? "/" + key : "");
	const tab = (key, title) => `<a data-group="${key}" href="${address(key, current)}" ${key === group ? 'aria-current="page"' : ""}>${title}</a>`;
	const select = Object.entries(library.trials).map(([v, n]) => `<option value="${v}">${escapeText(n)}</option>`).join("");
	main.innerHTML = pageTitle(bookmarks ? "Exploration v6" : "Exploration v6 · Variantes incluses", bookmarks ? "Mes signets" : "Le codex",
		bookmarks ? next("codex", "Voir le codex") :
		`<button class="text-btn" id="random">${icon("shuffle")} Une fiche au hasard</button>`) +
		(bookmarks ? "" : `<div class="filters"><div class="tabs">${tab("", "Tout")}${Object.entries(sections).map(([k, v]) => tab(k, v)).join("")}</div>
		<label class="select"><select aria-label="Catalogue du départ" id="mode"><option value="">Tous les départs</option>${select}</select></label></div>`) +
		`<div id="grid"></div>`;
	function refresh() {
		const mode = $("#mode")?.value;
		const groups = group ? [group] : Object.keys(sections);
		const selection = groups.map(k => family(k).filter(r => (!bookmarks || saved.has(r.slug)) &&
			(!mode || r.modes.includes(mode))).sort(byName));
		$("#grid").innerHTML = selection.map((rows, index) => !rows.length ? "" :
			heading(sections[groups[index]], `<small>${rows.length} fiche${rows.length > 1 ? "s" : ""}</small>`) +
			`<div class="cards ${groups[index] === "heros" ? "duo" : ""}">${rows.map(card).join("")}</div>`
		).join("") || `<div class="empty">${icon("save")}<h2>Un coin pour tes trouvailles</h2>
			<p>Sur une fiche, touche le signet pour la garder ici.</p>${next("codex", "Ouvrir le codex")}</div>`;
		if (bookmarks && saved.size) $("#grid").insertAdjacentHTML("beforeend",
			`<p class="hint">${persistent ? "Signets conservés dans ce navigateur." : "Les signets restent disponibles dans cet onglet."}</p>`);
		if (!bookmarks) {
			const choices = selection.flat();
			$("#random").onclick = () => openItem(choices[Math.floor(Math.random() * choices.length)].slug);
		}
	}
	if (!bookmarks) {
		$("#mode").value = current;
		$("#mode").onchange = () => {
			const mode = $("#mode").value;
			history.replaceState(null, "", address(group, mode));
			document.querySelectorAll("[data-group]").forEach(a => a.hash = address(a.dataset.group, mode));
			refresh();
		};
	}
	refresh();
}

function stats(row) {
	const facts = [];
	if (row.trait) facts.push([row.hp, "Vie"], [row.ap, "Action"], [row.mp, "Mouvement"]);
	if (row.reach) {
		const [lo, hi] = row.reach;
		facts.push([row.cost + " PA", "Coût"], [hi ? lo === hi ? lo : lo + "–" + hi : "Soi", "Portée"]);
		if (row.base) facts.push([row.base, "Base"]);
		facts.push([row.uses || "∞", "Par tour"]);
	}
	if (!facts.length) return "";
	return `<dl>${facts.map(([v, k]) => `<div><dt>${k}</dt><dd>${v}</dd></div>`).join("")}</dl>`;
}
function itemBody(row) {
	const on = saved.has(row.slug);
	const modes = row.modes.map(m => escapeText(library.trials[m])).join(" · ");
	const tags = [category(row)];
	if (row.rarity) tags.push(tier(row));
	const glossary = context[row.slug] || (row.quirks?.includes("heavy") ? "Un trou l’arrête comme un mur." : "");
	const reading = [...journal, ...experiments].filter(n => n.id !== "v6" && n.links.includes(row.slug)).slice(0, 2);
	const variant = library.rows.find(r => r.slug !== row.slug && r.slug.split("-")[0] === row.slug.split("-")[0]);
	const related = row.spells || library.rows.filter(r => r.spells?.includes(row.slug)).map(r => r.slug);
	const aim = {line: "En ligne droite", diagonal: "En diagonale"}[row.pattern];
	const detailText = row.slug === "bestiaire/colosse" || row.slug === "bestiaire/scarabee" ?
		glossary : row.text;
	return `<div class="corners" data-title="${displayName(row)}">
		<button class="round" data-bookmark="${row.slug}" aria-pressed="${on}" aria-label="${on ? "Retirer des signets" : "Ajouter aux signets"}" title="${on ? "Retirer des signets" : "Ajouter aux signets"}">${icon("save")}</button>
		<button class="round" data-close aria-label="Fermer">${icon("cross")}</button>
	</div>
	<div class="plate ${row.group}${row.slug === "heros/rodeur" ? " portrait-silence" : ""}">
		${art(row.slug)}
	</div>
	<div class="entry">
		${eye(tags.join(" · "))}<h2 id="entry-title">${displayName(row)}</h2>
		${stats(row)}
		${row.trait ? `<h3>${escapeText(row.trait)}</h3>` : ""}
		<p>${escapeText(detailText)}</p>
		${glossary && glossary !== detailText ? `<p class="hint">${glossary}</p>` : ""}
		${aim || row.zones.length ? `<p class="hint">${[aim, ...row.zones].filter(Boolean).map(escapeText).join(" · ")}</p>` : ""}
		${row.modes.length < 3 ? `<p class="availability">${icon("book")} Catalogue &nbsp;·&nbsp; ${modes}</p>` : ""}
		${related.length ? `<div class="related">${eye(row.trait ? "Sorts de départ" : "Sort de départ de")}${related.map(strip).join("")}</div>` : ""}
		${variant ? `<div class="related">${eye("Autre version")}${strip(variant.slug)}</div>` : ""}
		${reading.map(n => `<a class="aside" href="#${n.pin ? "laboratoire" : "chronique"}/${n.id}">${eye(n.pin ? "Au laboratoire" : "Dans la chronique")}<span>${n.title} ${icon("arrow")}</span></a>`).join("")}
	</div>`;
}

let trail = [];
function openItem(slug) {
	if (lookup.open) lookup.close();
	if (!detail.open) trail = [];
	trail.push(slug);
	detail.innerHTML = itemBody(items.get(slug));
	if (trail.length > 1) $(".corners").insertAdjacentHTML("afterbegin",
		`<button class="round back" data-prev aria-label="Fiche précédente">${icon("arrow")}</button>`);
	if (!detail.open) detail.showModal();
	detail.querySelector("[data-close]").focus({preventScroll: true});
	detail.scrollTop = 0;
}
detail.onscroll = () => {
	const controls = detail.querySelector(".corners");
	controls.classList.toggle("pinned", detail.scrollTop + controls.offsetHeight > detail.querySelector(".plate").offsetHeight);
};
function bookmark(button) {
	const slug = button.dataset.bookmark;
	if (saved.has(slug)) saved.delete(slug);
	else saved.add(slug);
	try { localStorage.setItem(storage, JSON.stringify([...saved])); }
	catch { persistent = false; }
	const label = saved.has(slug) ? "Retirer des signets" : "Ajouter aux signets";
	button.setAttribute("aria-pressed", saved.has(slug));
	button.setAttribute("aria-label", label);
	button.title = label;
	if (location.hash === "#signets") showCodex("", true);
	else if ($("#mode")) {
		const plate = document.querySelector(`[data-item="${slug}"].card .plate`);
		plate?.querySelector("svg:not(.cut)")?.remove();
		if (saved.has(slug)) plate?.insertAdjacentHTML("beforeend", icon("save"));
	}
}

function vision() {
	const tile = (key, title, lead) => `<div class="principle">${picture(key)}<h3>${title}</h3><p>${lead}</p></div>`;
	return `${pageTitle("Tes intentions", "La vision")}
		<p class="intro">Un petit plateau, des combats courts et cette envie de relancer une partie pour essayer une autre idée.</p>
		<div class="principles">
			${tile("sorts/retour", "Garder le rythme", "Un combat, une récompense, une décision. Puis le prochain tableau.")}
			${tile("sorts/entaille", "Sentir la puissance", "Le bon angle fait exploser les dégâts. Un ennemi autrefois intouchable finit par tomber en un coup.")}
			${tile("reliques/hydre", "Se laisser surprendre", "Une trouvaille peut donner une autre vie à un sort que tu pensais connaître.")}
		</div>
		${heading("Un tour en trois coups")}
		<div class="example">
			<div class="board"><div id="fight"></div><div class="choices" aria-label="Choisir le coup">
				${[1, 2, 3].map(n => `<button data-turn="${n}">Coup ${n}</button>`).join("")}
			</div></div>
			<div class="explain">${eye("Mécanique · Le dos")}<h3>Trois Entailles, 48 dégâts</h3>
				<p id="turn" aria-live="polite"></p>
				${strip("heros/bretteur")}
			</div>
		</div>
		${heading("Les règles en bref")}
		<div class="rules">
			<details id="points"><summary>PA, PM, PV… à quoi servent-ils ?</summary><p>Les points d’action paient les sorts. Les points de mouvement permettent de marcher. Ces deux réserves reviennent au début du tour. À zéro point de vie, la partie s’arrête.</p></details>
			<details id="mult"><summary>Comment lire « Base × Mult » ?</summary><p>La Base donne la force du coup. Le Mult la multiplie. Frapper de dos augmente le Mult dès ce coup et pour la suite du tour. Le bonus de la Proie s’applique seulement aux coups de sort sur la cible marquée.</p></details>
			<details><summary>Que peut-on emporter ?</summary><p>Jusqu’à six sorts et cinq reliques. Les sorts dépensent tes points d’action ou ta vie. Les reliques changent les effets de tes gestes.</p></details>
			<details><summary>Comment se déroule une partie ?</summary><p>En partie libre, trois combats par étage, dont un boss. Bats celui du troisième étage pour gagner. Tu peux ensuite poursuivre l’ascension. Le convoi a son propre parcours de deux étages.</p></details>
			<details><summary>Qu’est-ce qui reste à décider ?</summary><p>Les règles et les chiffres restent à l’essai. La phase d’exploration cherche ce qui donnerait encore plus envie de lancer la dixième partie que la première.</p>${next("laboratoire", "Voir les essais")}</details>
		</div>`;
}

// Replayed opening in docs/design/signature-plays.md, "Ways to open".
function turn(n) {
	const captions = [
		"Vise la case libre derrière la Brute. Le Masque frappe de face et passe dans son dos. Il reste 4 PA.",
		"Le Masque frappe de dos. Le multiplicateur du tour monte à ×2 dès ce coup. Il reste 2 PA.",
		"Un nouveau coup de dos fait monter le multiplicateur à ×3. Les 6 PA du tour ont suffi pour abattre la Brute."
	];
	document.querySelectorAll("[data-turn]").forEach(b => b.setAttribute("aria-pressed", +b.dataset.turn === n));
	$("#fight").innerHTML = `<div class="damage">8 × ${n} <span>${8 * n} dégâts</span></div>
		<div class="squares">
			<div>${n > 1 ? `<img src="${png("sprites/hero")}" alt="Le Masque dans le dos">` : ""}</div>
			<div><img src="${png("sprites/brute")}" alt="Brute tournée à droite"></div>
			<div>${n === 1 ? `<img class="reverse" src="${png("sprites/hero")}" alt="Le Masque de face">` : ""}</div>
		</div>`;
	$("#turn").textContent = captions[n - 1];
}

function lab(selected) {
	return `${pageTitle("Exploration v6 · Prête à jouer", "Le laboratoire")}
	<p class="intro">Trois départs pour découvrir ce qui donne envie de rejouer. Chaque exemple vient d’une partie reproduite par l’équipe.</p>
	<div class="tests">
		${experiments.map((n, i) => `<details id="${n.id}" ${selected === n.id ? "open" : ""}>
			<summary>${picture(n.art)}<div>${eye("0" + (i + 1) + " · " + n.tag)}<h2>${n.title}</h2><p>${n.lead}</p></div></summary>
			<div class="observation">${eye("Exemple rejoué")}<p>${n.body}</p>
				<p class="hint">F4 &nbsp;›&nbsp; Situations &nbsp;›&nbsp; V6 - ${n.pin}</p>
				<div class="crosslinks">${n.links.map(strip).join("")}</div>
				${next("codex/tous/" + n.id, "Parcourir ce catalogue")}
			</div></details>`).join("")}
	</div>
	<div class="footnote">${icon("book")}<p><b>Pendant le test</b> &nbsp; F8 marque un instant. F9 ajoute une note. Les situations rejouées sont signalées comme assistées.</p></div>`;
}
function log(selected) {
	const feedback = selected === "retours";
	return `${pageTitle("Décembre 2026", "La chronique")}
		<div class="tabs"><a href="#chronique" ${!feedback ? 'aria-current="page"' : ""}>Tout</a>
		<a href="#chronique/retours" ${feedback ? 'aria-current="page"' : ""}>Tes retours</a></div>
		<div class="timeline">
		${journal.filter(n => !feedback || n.feedback).map(n => `<article>
			<time datetime="2026-12-${n.day}">${n.day} déc.</time>
			<details id="${n.id}" ${selected === n.id ? "open" : ""}>
			<summary><div>${eye(n.tag + (n.feedback ? " · Ton retour" : ""))}<h2>${n.title}</h2><p>${n.lead}</p></div></summary>
			<p>${n.body}</p><div class="crosslinks">${n.links.map(strip).join("")}</div>
			${n.next ? next(n.next, "Voir " + (n.next === "vision" ? "la vision" : "le laboratoire")) : ""}
			</details></article>`).join("")}
		</div>`;
}

const normalize = value => value.toLocaleLowerCase("fr").normalize("NFD").replace(/\p{M}/gu, "")
	.replaceAll("œ", "oe").replace(/[^a-z0-9]+/g, " ").trim();
const index = [
	...library.rows.map(r => ({slug: r.slug, title: r.name, type: category(r),
		body: [r.text, r.trait, context[r.slug], rarity[r.rarity], ...r.zones].join(" ")})),
	...notes.map(n => ({href: (n.pin ? "laboratoire/" : "chronique/") + n.id, slug: noteArt(n),
		title: n.title, type: n.pin ? "Laboratoire" : "Chronique", body: [n.lead, n.body, n.tag, n.pin].join(" ")})),
	{title: "La vision", type: "Intentions", href: "vision", slug: "sorts/retour", body: "combats courts puissance rythme découverte placement"},
	{title: "PA, PM, PV", type: "Mécanique", href: "vision/points", slug: "reliques/pas_leger", body: "points de vie action mouvement"},
	{title: "Base × Mult", type: "Mécanique", href: "vision/mult", slug: "sorts/entaille", body: "proie dégâts multiplicateur dos"},
	{title: "Un tour en trois coups", type: "Mécanique", href: "vision/dos", slug: "sorts/entaille", body: "dos dégâts multiplicateur Entaille PA Le Masque"}
];
function results() {
	const term = normalize($("#query").value);
	const words = term.split(" ");
	const matches = term ? index.filter(r => {
		const text = normalize([r.type, r.title, r.body].join(" "));
		return words.every(w => text.includes(w));
	}).sort((a, b) => score(b) - score(a)) :
		["Silence", "Étau", "Le convoi", "Encore ce javelot"].map(title => index.find(r => r.title === title));
	function score(r) {
		const title = normalize(r.title);
		return title === term ? 4 : title.startsWith(term) ? 3 : title.includes(term) ? 2 : 1;
	}
	$("#results").innerHTML = eye(term ? matches.length + " résultat" + (matches.length > 1 ? "s" : "") : "À découvrir") +
		(matches.length ? matches.map(r => {
			const content = picture(r.slug) + `<span>${escapeText(r.title)}</span><small>${r.type}</small>${icon("arrow")}`;
			return r.href ? `<a class="strip" href="#${r.href}">${content}</a>` :
				`<button class="strip" data-item="${r.slug}">${content}</button>`;
		}).join("") : `<p>Essaie un autre mot, comme « tir » ou « collision ».</p>`);
	$("#results").scrollTop = 0;
}
function search() {
	if (detail.open) detail.close();
	$("#query").value = "";
	results();
	lookup.showModal();
	$("#query").focus();
}
function menu(on) {
	$("#toggle").setAttribute("aria-expanded", on);
	$("#navigation").classList.toggle("open", on);
}
function route() {
	menu(false);
	detail.close();
	lookup.close();
	const [key, sub, mode] = location.hash.slice(1).split("/");
	const page = ["codex", "signets", ...Object.keys(chapter)].includes(key) ? key : "accueil";
	document.querySelectorAll("header a:not(.brand)").forEach(a => {
		if (a.hash === "#" + page) a.setAttribute("aria-current", "page");
		else a.removeAttribute("aria-current");
	});
	const title = chapter[page] || ({codex: "Codex", signets: "Mes signets"})[page];
	document.title = (title ? title + " · " : "") + "Les Archives d’Arena";
	if (page === "codex" || page === "signets") {
		showCodex(Object.hasOwn(sections, sub) ? sub : "", page === "signets", mode);
	} else if (page === "laboratoire") main.innerHTML = lab(sub);
	else if (page === "chronique") main.innerHTML = log(sub);
	else if (page === "vision") {
		main.innerHTML = vision();
		turn(1);
		if (sub === "mult" || sub === "points") document.getElementById(sub).open = true;
	} else main.innerHTML = home();
	main.focus({preventScroll: true});
	const destination = page === "vision" && sub === "dos" ? $(".example") : $("main details[open]");
	if (destination) destination.scrollIntoView({block: "center"});
	else window.scrollTo(0, 0);
}

$("#search").onclick = search;
$("#toggle").onclick = () => menu(!$("#navigation").classList.contains("open"));
$("#query").oninput = results;
document.addEventListener("keydown", e => {
	if (e.key === "Escape") menu(false);
	if (e.target === $("#query")) {
		if (e.key === "Enter") $("#results .strip")?.click();
		if (e.key === "ArrowDown") { e.preventDefault(); $("#results .strip")?.focus(); }
	} else if (lookup.open && ["ArrowUp", "ArrowDown"].includes(e.key)) {
		e.preventDefault();
		const prev = e.key === "ArrowUp";
		const other = prev ? e.target.previousElementSibling : e.target.nextElementSibling;
		if (other?.classList.contains("strip")) other.focus();
		else if (prev) $("#query").focus();
	} else if (e.key === "/" && !e.ctrlKey && !e.altKey && !e.metaKey) {
		e.preventDefault();
		search();
	}
});
document.addEventListener("click", e => {
	if (!e.target.closest("#toggle")) menu(false);
	const button = e.target.closest("button, a");
	if (!button) return;
	if (button.matches(".skip")) {
		e.preventDefault();
		main.focus();
		return;
	}
	if (button.matches("[data-close]")) button.closest("dialog").close();
	if (button.matches("[data-item]")) openItem(button.dataset.item);
	if (button.matches("[data-prev]")) {
		trail.pop();
		openItem(trail.pop());
	}
	if (button.matches("[data-bookmark]")) bookmark(button);
	if (button.matches("[data-turn]")) turn(+button.dataset.turn);
	if (button.hash && button.hash === location.hash) {
		e.preventDefault();
		route();
	}
});
for (const modal of [detail, lookup]) {
	modal.addEventListener("click", e => {
		if (e.target !== modal) return;
		const box = modal.getBoundingClientRect();
		if (e.clientX < box.left || e.clientX > box.right || e.clientY < box.top || e.clientY > box.bottom) modal.close();
	});
}
window.addEventListener("hashchange", route);
route();
