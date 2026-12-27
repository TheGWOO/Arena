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
