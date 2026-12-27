// Run the wiki's startup code with an isolated, in-memory store.
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { runInNewContext } from "node:vm";

const reader = readFileSync(new URL("./reader.js", import.meta.url), "utf8");
const init = reader.slice(reader.indexOf("const saved ="), reader.indexOf("function escapeText"));
const old = "arena.archives.signets.v1";
const key = "arena.wiki.signets.v1";
const slug = "sorts/etau";

function start(store) {
	const localStorage = {
		getItem: k => store.get(k) ?? null,
		setItem: (k, value) => store.set(k, value)
	};
	const result = runInNewContext(init + "\n({ saved, persistent, storage })", {
		localStorage, items: new Set([slug])
	});
	assert.equal(result.storage, key);
	return { saved: Array.from(result.saved), persistent: result.persistent };
}

test("migrate valid entries on the same origin and respect a later empty list", () => {
	const source = JSON.stringify([slug, "unknown", slug]);
	const store = new Map([[old, source]]);
	assert.deepEqual(start(store).saved, [slug]);
	assert.equal(store.get(key), JSON.stringify([slug]));
	assert.equal(store.get(old), source);
	store.set(key, "[]");
	assert.deepEqual(start(store).saved, []);
});

test("do not manufacture bookmarks on a new origin", () => {
	const store = new Map();
	assert.deepEqual(start(store), { saved: [], persistent: true });
	assert.equal(store.size, 0);
});

test("retain the in-memory list if saving is blocked", () => {
	const store = new Map([[old, JSON.stringify([slug])]]);
	store.set = () => { throw new Error("storage unavailable"); };
	assert.deepEqual(start(store), { saved: [slug], persistent: false });
});

// Exercise the reader without a browser or a filesystem-backed bookmark store.
function preview(rows) {
	const plate = {innerHTML: ""};
	const mode = {value: "draft"};
	const document = {querySelector: s => s.endsWith(".plate") ? plate : s === "#mode" ? mode : {}};
	const trials = {draft: "Partie libre", last: "La dernière place"};
	const library = {trials, rows, links: [], sizes: {sheet: [100, 100]}};
	for (const row of rows) Object.assign(row, {
		name: row.slug, group: row.slug.split("/")[0], modes: Object.keys(trials),
		art: ["sheet", 5, 5, 10, 10], keywords: [], zones: []
	});
	const filters = readFileSync(new URL("./filters.js", import.meta.url), "utf8");
	const code = filters + "\n" + reader.slice(0, reader.indexOf('$("#search").onclick'));
	const ui = runInNewContext(code + "\n({ bookmark, card, itemBody, matches })", {
		library, document, images: {sheet: "art/sheet.png"}, location: {hash: "#codex"},
		experiments: [], journal: [], context: {}
	});
	return {plate, mode, ...ui};
}

test("toggling a bookmark on a card preserves its nested illustration", () => {
	const spell = {slug, cost: 2, rarity: "common"};
	const {plate, bookmark, card} = preview([spell]);
	const button = {dataset: {bookmark: slug}, setAttribute() {}};
	const before = card(spell).split('class="plate">')[1].split("</div>")[0];
	assert.match(before, /<image /);
	plate.innerHTML = before;
	bookmark(button);
	assert.ok(plate.innerHTML.includes(before));
	assert.equal(plate.innerHTML.match(/href="#save"/g).length, 1);
	bookmark(button);
	assert.equal(plate.innerHTML, before);
});

test("hero and spell links follow the selected start in both directions", () => {
	const hero = {slug: "heros/rodeur", spells: {draft: [], last: [slug]}};
	const spell = {slug};
	const {mode, itemBody} = preview([hero, spell]);
	for (const [from, to] of [[hero, spell], [spell, hero]]) {
		const link = `data-item="${to.slug}"`;
		mode.value = "draft";
		assert.ok(!itemBody(from).includes(link));
		mode.value = "last";
		assert.ok(itemBody(from).includes(link));
		mode.value = "";
		assert.ok(itemBody(from).includes(link));
		assert.match(itemBody(from), /La dernière place/);
	}
});

test("bosses can also be found by their attack", () => {
	const enemy = {slug: "bestiaire/fourgon", boss: true, attack: "charge"};
	const {matches} = preview([enemy]);
	for (const type of ["Boss", "Charge", "Contact"]) {
		assert.equal(matches(enemy, "draft", new URLSearchParams({type})), type !== "Contact");
	}
});
