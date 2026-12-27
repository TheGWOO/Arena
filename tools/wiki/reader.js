const $ = selector => document.querySelector(selector);
const main = $("#main");
const detail = $("#detail");
const lookup = $("#lookup");
const edition = "Exploration v6-Test";
const items = new Map(library.rows.map(row => [row.slug, row]));
const sections = {heros: "Héros", sorts: "Sorts", reliques: "Reliques", bestiaire: "Bestiaire"};
const chapter = {vision: "Vision", chronique: "Chronique", laboratoire: "Laboratoire"};
const names = {heros: "Héros", sorts: "Sort", reliques: "Relique", bestiaire: "Ennemi"};
const rarity = {common: "Commun", uncommon: "Peu commun", rare: "Rare", legendary: "Légendaire"};
const notes = [...experiments, ...journal];
const plates = new Map();
const saved = new Set();
const storage = "arena.wiki.signets.v1";
let persistent = true;
try {
	// Migrate on the same origin only. An empty wiki list is an intentional choice.
	const current = localStorage.getItem(storage);
	const source = current ?? localStorage.getItem("arena.archives.signets.v1");
	for (const slug of JSON.parse(source ?? "[]")) {
		if (items.has(slug)) saved.add(slug);
	}
	if (current === null && source !== null) localStorage.setItem(storage, JSON.stringify([...saved]));
} catch { persistent = false; }

function escapeText(value) {
	return String(value).replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll('"', "&quot;");
}
const icon = name => `<svg aria-hidden="true"><use href="#${name}"/></svg>`;
const eye = word => `<span class="eyebrow">${word}</span>`;
const next = (href, title) => `<a class="link" href="#${href}">${title}</a>`;
const heading = (title, right = "") => `<div class="section"><h2>${title}</h2>${right}</div>`;
const category = row => row.boss ? "Boss" : names[row.group];
const byName = (a, b) => a.name.localeCompare(b.name, "fr");
const family = key => library.rows.filter(r => r.group === key);
const noteArt = n => n.art || n.links[0];

// Keep one URL per full atlas. SVG viewports display the original game crops at any scale.
function png(key) {
	if (images[key]?.startsWith("art/")) return images[key];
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
	return `<button class="strip" data-item="${slug}">${picture(slug)}<span>${displayName(row)}</span></button>`;
}
function block(key, cover) {
	return `<a href="#codex/${key}" class="volume ${key}">
		<div class="plate">${cover}</div>
		<div class="caption"><h3>${sections[key]}</h3><span>${family(key).length}</span></div>
	</a>`;
}
function home() {
	const symbols = {draft: "shuffle", last: "gem", convoy: "wagon"};
	return `<section class="cover">
		<div class="cover-art" style="background-image:url(${png("cover")})"></div>
		<div class="cover-text">
			<h1>${edition}</h1>
			<p>Trois départs avec Le Masque ou Silence.</p>
			<div class="starts">${experiments.map(n =>
				`<a href="#laboratoire/${n.id}">${icon(symbols[n.id] || "book")}${n.title}</a>`).join("")}</div>
		</div>
	</section>
	${heading("Codex", next("codex", "Voir les " + items.size + " fiches"))}
	<div class="volumes">
		${block("heros", art("heros/rodeur") + art("heros/bretteur"))}
		${block("sorts", art("sorts/javelot"))}
		${block("reliques", art("reliques/couronne"))}
		${block("bestiaire", art("bestiaire/behemoth"))}
	</div>
	${heading("Repères")}
	<div class="stories">
		${storyLink("vision/dos", "Vision", "Les attaques de dos", "sorts/feinte")}
		${storyLink("laboratoire/convoy", "Laboratoire", "L’accès au Dépôt", "bestiaire/poudrier")}
		${storyLink("chronique/places", "Chronique", "Le choix des reliques", "reliques/fauve-draft")}
	</div>`;
}
function storyLink(href, label, title, slug) {
	return `<a class="story" href="#${href}">${picture(slug)}<div>${eye(label)}<h3>${title}</h3></div></a>`;
}
function pageTitle(label, title, extra = "") {
	return `<div class="page-title"><div><h1>${title}</h1>${label ? eye(label) : ""}</div>${extra}</div>`;
}

function tier(row) {
	if (row.group === "reliques") {
		if (row.rarity === "uncommon") return "Peu commune";
		if (row.rarity === "common") return "Commune";
	}
	return rarity[row.rarity];
}
function cardArt(slug) {
	return art(slug) + (saved.has(slug) ? icon("save") : "");
}
function card(row) {
	const meta = row.trait || (row.rarity ? price(row) + " · " + tier(row) : rank(row));
	return `<button class="card ${row.group}" data-item="${row.slug}">
		<div class="plate">${cardArt(row.slug)}</div>
		<div class="card-text"><strong>${displayName(row)}</strong><small>${escapeText(meta)}</small></div>
	</button>`;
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
function startingLinks(row, selected) {
	if (!row.spells && row.group !== "sorts") return "";
	const modes = row.modes.includes(selected) ? [selected] : row.modes;
	const links = new Map();
	for (const mode of modes) {
		const slugs = row.spells?.[mode] || family("heros")
			.filter(hero => hero.spells[mode]?.includes(row.slug)).map(hero => hero.slug);
		for (const slug of slugs) {
			if (!links.has(slug)) links.set(slug, []);
			links.get(slug).push(mode);
		}
	}
	// With no filter, distinguish the shared bar from additions specific to a start.
	const groups = new Map();
	for (const [slug, starts] of links) {
		const label = starts.length === Object.keys(library.trials).length ? "" :
			" · " + starts.map(m => escapeText(library.trials[m])).join(" · ");
		if (!groups.has(label)) groups.set(label, []);
		groups.get(label).push(slug);
	}
	const title = row.spells ? "Sorts de départ" : "Héros équipés au départ";
	return [...groups].map(([label, slugs]) =>
		`<div class="related">${eye(title + label)}${slugs.map(strip).join("")}</div>`).join("");
}
function itemBody(row) {
	const on = saved.has(row.slug);
	const modes = row.modes.map(m => escapeText(library.trials[m])).join(" · ");
	const tags = [category(row)];
	if (row.rarity) tags.push(tier(row));
	const glossary = context[row.slug] || (row.quirks?.includes("heavy") ? "Un trou l’arrête comme un mur." : "");
	const reading = [...journal, ...experiments].filter(n => n.id !== "v6" && n.links.includes(row.slug)).slice(0, 2);
	const variant = library.rows.find(r => r.slug !== row.slug && r.slug.split("-")[0] === row.slug.split("-")[0]);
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
		${aim ? `<p class="hint">${aim}</p>` : ""}
		${entryTags(row)}
		${row.gold != null ? `<p class="hint">Boutique · ${price(row)}</p>` : row.rarity === "legendary" ? `<p class="hint">Butin de boss</p>` : ""}
		<div id="interactions"></div>
		${row.modes.length < Object.keys(library.trials).length ? `<p class="availability">${icon("book")} Catalogue &nbsp;·&nbsp; ${modes}</p>` : ""}
		${startingLinks(row, $("#mode")?.value)}
		${variant ? `<div class="related">${eye("Autre version")}${strip(variant.slug)}</div>` : ""}
		${reading.map(n => `<a class="aside" href="#${n.pin ? "laboratoire" : "chronique"}/${n.id}">${eye(n.pin ? "Au laboratoire" : "Dans la chronique")}<span>${n.title}</span></a>`).join("")}
	</div>`;
}

let trail = [];
function openItem(slug) {
	if (lookup.open) lookup.close();
	if (!detail.open) trail = [];
	trail.push(slug);
	detail.innerHTML = itemBody(items.get(slug));
	pairings(items.get(slug));
	if (trail.length > 1) $(".corners").insertAdjacentHTML("afterbegin",
		`<button class="round back" data-prev aria-label="Fiche précédente">${icon("back")}</button>`);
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
		if (plate) plate.innerHTML = cardArt(slug);
	}
}

function vision() {
	const tile = (key, title, lead) => `<div class="principle">${picture(key)}<h3>${title}</h3><p>${lead}</p></div>`;
	return `${pageTitle("", "Vision")}
		<p class="intro">Arena est un roguelike tactique au tour par tour. Les combats se jouent sur une petite grille.</p>
		<div class="principles">
			${tile("sorts/retour", "Rythme", "Les combats sont courts. Entre deux salles, le joueur choisit une récompense ou passe à la suite.")}
			${tile("sorts/entaille", "Placement", "Les dégâts dépendent de la position du héros par rapport à sa cible.")}
			${tile("reliques/hydre", "Progression", "Les reliques modifient les sorts et les façons de les combiner au fil de la partie.")}
		</div>
		${heading("Les attaques de dos")}
		<div class="example">
			<div class="board"><div id="fight"></div><div class="choices" aria-label="Choisir le coup">
				${[1, 2, 3].map(n => `<button data-turn="${n}">Coup ${n}</button>`).join("")}
			</div></div>
			<div class="explain">${eye("Exemple avec Le Masque")}<h3>Entaille sur la Brute</h3>
				<p id="turn" aria-live="polite"></p>
				${strip("heros/bretteur")}
			</div>
		</div>
		${heading("Règles actuelles")}
		<div class="rules">
			<details id="points"><summary>PA, PM et PV</summary><p>Les points d’action (PA) servent à lancer des sorts et les points de mouvement (PM) à se déplacer. Ils se renouvellent au début du tour. À zéro point de vie (PV), la partie se termine.</p></details>
			<details id="mult"><summary>Dégâts = Base × Mult</summary><p>La Base est la puissance du coup et le Mult son multiplicateur. Frapper de dos augmente le Mult dès ce coup et jusqu’à la fin du tour. Le bonus de Proie s’applique uniquement aux coups de sort sur la cible marquée.</p></details>
			<details><summary>Sorts et reliques</summary><p>Le héros peut avoir jusqu’à six sorts et cinq reliques. Certains sorts coûtent des PV. Les reliques modifient les effets des actions.</p></details>
			<details><summary>Déroulement d’une partie</summary><p>En partie libre, chaque étage compte trois combats, dont un boss. La victoire contre le boss du troisième étage permet de terminer la partie ou de continuer. Le convoi se joue sur deux étages.</p></details>
			<details><summary>Éléments encore à l’essai</summary><p>Les règles et les valeurs peuvent encore changer. Les essais portent sur la variété des parties et l’intérêt des choix au fil des combats.</p>${next("laboratoire", "Voir les essais")}</details>
		</div>`;
}

// Replayed opening in docs/design/signature-plays.md, "Ways to open".
function turn(n) {
	const captions = [
		"Le Masque vise la case libre derrière la Brute. Il frappe de face et passe dans son dos. Il reste 4 PA.",
		"Le Masque frappe de dos. Le multiplicateur du tour monte à ×2 dès ce coup. Il reste 2 PA.",
		"Le deuxième coup de dos porte le multiplicateur à ×3. Le Masque a dépensé 6 PA pour infliger 48 dégâts et vaincre la Brute."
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
	return `${pageTitle(edition, "Laboratoire")}
	<p class="intro">Pour rejouer ces situations, lance <b>Arena.exe</b> dans <b>Arena-Exploration-v6-Test</b>, puis appuie sur F4.
	La v6 d’origine et le mode Observation ne donnent pas accès à ce menu.</p>
	<div class="tests">
		${experiments.map(n => `<details id="${n.id}" ${selected === n.id ? "open" : ""}>
			<summary>${picture(n.art)}<div>${eye(n.tag)}<h2>${n.title}</h2><p>${n.lead}</p></div></summary>
			<div class="observation">${eye("Exemple rejoué")}<p>${n.body}</p>
				<p class="hint">F4 &nbsp;›&nbsp; Situations &nbsp;›&nbsp; V6 - ${n.pin}</p>
				<div class="crosslinks">${n.links.map(strip).join("")}</div>
				${next("codex/tous/" + n.id, "Voir les fiches de ce départ")}
			</div></details>`).join("")}
	</div>
	<div class="footnote">${icon("book")}<p><b>Pendant le test</b> &nbsp; F8 marque un instant. F9 ajoute une note. Les situations rejouées sont signalées comme assistées.</p></div>`;
}
function log(selected) {
	const feedback = selected === "retours";
	return `${pageTitle("Décembre 2026", "Chronique")}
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
		body: [searchable(r), ...combos(r)].join(" ")})),
	...notes.map(n => ({href: (n.pin ? "laboratoire/" : "chronique/") + n.id, slug: noteArt(n),
		title: n.title, type: n.pin ? "Laboratoire" : "Chronique", body: [n.lead, n.body, n.tag, n.pin].join(" ")})),
	{title: "La vision", type: "Intentions", href: "vision", slug: "sorts/retour", body: "combats courts puissance rythme découverte placement"},
	{title: "PA, PM et PV", type: "Mécanique", href: "vision/points", slug: "reliques/pas_leger", body: "points de vie action mouvement"},
	{title: "Base × Mult", type: "Mécanique", href: "vision/mult", slug: "sorts/entaille", body: "proie dégâts multiplicateur dos"},
	{title: "Les attaques de dos", type: "Mécanique", href: "vision/dos", slug: "sorts/entaille", body: "dos dégâts multiplicateur Entaille PA Le Masque"}
];
function results() {
	const term = normalize($("#query").value);
	const words = term.split(" ");
	const matches = term ? index.filter(r => {
		const text = normalize([r.type, r.title, r.body].join(" "));
		return words.every(w => text.includes(w));
	}).sort((a, b) => score(b) - score(a)) :
		["heros/rodeur", "sorts/etau", "laboratoire/convoy", "chronique/javelot"].map(key => index.find(r => (r.href || r.slug) === key)).filter(Boolean);
	function score(r) {
		const title = normalize(r.title);
		return title === term ? 4 : title.startsWith(term) ? 3 : title.includes(term) ? 2 : 1;
	}
	$("#results").innerHTML = eye(term ? matches.length + " résultat" + (matches.length > 1 ? "s" : "") : "Suggestions") +
		(matches.length ? matches.map(r => {
			const content = picture(r.slug) + `<span>${escapeText(r.title)}</span><small>${r.type}</small>`;
			return r.href ? `<a class="strip" href="#${r.href}">${content}</a>` :
				`<button class="strip" data-item="${r.slug}">${content}</button>`;
		}).join("") : `<p>Essaie un autre terme, par exemple « collision ».</p>`);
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
	const [path, query] = location.hash.slice(1).split("?");
	const [key, sub, mode] = path.split("/");
	const page = ["codex", "signets", ...Object.keys(chapter)].includes(key) ? key : "accueil";
	document.querySelectorAll("header a:not(.brand)").forEach(a => {
		if (a.hash === "#" + page) a.setAttribute("aria-current", "page");
		else a.removeAttribute("aria-current");
	});
	const title = chapter[page] || ({codex: "Codex", signets: "Mes signets"})[page];
	document.title = (title ? title + " · " : "") + "Arena Wiki";
	if (page === "codex" || page === "signets") {
		showCodex(Object.hasOwn(sections, sub) ? sub : "", page === "signets", mode, query);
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
	if (e.target === $("#q")) return;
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
