// Offline comparison of four fixed traces. No save data, game engine or network access.
"use strict";
const $ = id => document.getElementById(id);
function toggle(selector, key, value) {
    document.querySelectorAll(selector).forEach(b => b.setAttribute("aria-pressed", b.dataset[key] === value));
}
function show(view) {
    for (const section of document.querySelectorAll("main > section")) section.hidden = section.id !== view;
    toggle("[data-view]", "view", view);
}
document.querySelectorAll("[data-view]").forEach(b => b.onclick = () => show(b.dataset.view));
function budget() {
    const gold = Number($("purse").value);
    $("keep").textContent = gold + " or en poche";
    $("pay").disabled = gold < 10;
    $("cost").textContent = (gold < 10 ? "Il manque " + (10 - gold) + " or pour garder la relique." :
        "Payer l’artificière laisse " + (gold - 10) + " or et tes deux reliques.") +
        " Fondre Affûtage coûte le bonus de Base au corps à corps pour le reste de la run.";
}
budget();

// Each state shows the board after one beat. The first is paused so the buffer can be inspected.
const mark = ["Flair", "Proie en C3", "C3", 5, 352, 32, 1];
const traces = {
    control: [mark, ["Javelot", "Corbeau −36", "C3", 2, 352, 0, 1]],
    walk: [
        ["Déplacement", "D7 → E5", "E5", 6, 352, 32, 1],
        ["Bourrade", "Tonneau vers E3", "E3", 5, 352, 32, 1],
        ["Explosion", "Scarabée −40", "E3", 5, 312, 32, 2],
        ["Tonneau", "Scarabée −60", "E2", 5, 252, 32, 3],
        ["Javelot", "Corbeau −54", "C3", 2, 252, 0, 3]
    ],
    forge: [
        ["Bourrade", "Tonneau D6 → D5", "D5", 5, 352, 32, 1],
        ["Explosion", "Scarabée −40", "E4", 5, 312, 32, 2],
        ["Javelot", "Scarabée −54", "D3", 2, 258, 32, 2]
    ],
    blast: [mark, ["Javelot", "Corbeau −36", "C3", 2, 352, 0, 1],
        ["Proie explosive", "Scarabée −40", "C3", 2, 312, 0, 2],
        ["Tonneau", "Scarabée −60", "C2", 2, 252, 0, 3]]
};
const labels = {forge:"Javelot · Base 27", control:"Javelot · Base 18", blast:"Flair explosif", walk:"Javelot · Base 18"};
const finish = {
    walk:"100 dégâts au Scarabée et l’escorte éliminée sans amélioration. Tu as dépensé tes 3 PM et les tonneaux de droite.",
    control:"L’escorte tombe. Le Scarabée garde sa carapace. Essaie le même tir avec Flair explosif.",
    forge:"94 dégâts au Scarabée. Son escorte est encore là. La forge profite à tous tes prochains tirs.",
    blast:"100 dégâts au Scarabée et l’escorte éliminée. Il te reste 2 PA pour exploiter l’ouverture."
};
let variant = "blast", frame = 0, paid = false;
function choose(choice) {
    paid = choice === "pay";
    setTrace(choice === "forge" ? "forge" : "blast");
    show("combat");
}
function setTrace(name) {
    variant = name;
    frame = 0;
    draw();
}
document.querySelectorAll("[data-case]").forEach(b => b.onclick = () => {
    if (b.dataset.case === "blast" && $("pay").disabled) paid = false;
    setTrace(b.dataset.case);
});
function draw() {
    const steps = traces[variant], forge = variant === "forge", blast = variant === "blast";
    const [, , active, ap, hp, bird, mult] = frame ? steps[frame-1] : ["","","",6,352,32,1];
    const end = frame === steps.length;
    const walk = variant === "walk", moved = walk && frame > 0;
    const pending = ap === 5;
    const next = forge ? "D3" : "C3";
    const cells = {B3:"rock", F2:"rock", D3:"scarabee"};
    cells[moved ? "E5" : "D7"] = "hero";
    if (bird) cells.C3 = "corbeau";
    if (!blast || frame < 4) cells.C2 = "tonneau";
    if (!forge || frame === 0) cells.D6 = "tonneau";
    if (!walk || frame < 4) cells.E2 = "tonneau";
    if (!(forge || walk) || frame < 2) cells.E4 = "tonneau";
    const grid = [];
    for (let y=1; y<=7; y++) for (const x of "ABCDEFG") {
        const c = x + y, name = cells[c], enemy = name === "scarabee" || name === "corbeau";
        const target = c === active, queued = pending && c === next;
        const cls = ["tile", enemy && "unit", (c === "A5" || c === "G5") && "void",
            queued && "aim", target && "focus", target && !name && "burst"].filter(Boolean).join(" ");
        const sprite = enemy ? '<div class="token ' + name + '"></div>' :
            name ? '<img alt="" src="../../game/art/sprites/' + name + '.png">' : "";
        let tag = enemy ? "<b>" + (c === "D3" ? hp : bird) + "</b>" : "";
        if (queued || target || name && name !== "rock") tag += "<i>" + c + "</i>";
        grid.push('<div class="' + cls + '" title="' + c + '">' + sprite + tag + '</div>');
    }
    $("floor").innerHTML = grid.join("");
    $("floor").setAttribute("aria-label", "Scarabée en D3, " + hp + " PV. " +
        (bird ? "Corbeau en C3, 32 PV." : "Corbeau éliminé.") + " Le Masque en " + (moved ? "E5." : "D7."));
    toggle("[data-case]", "case", variant);
    $("hp").textContent = hp + " / 352 PV";
    $("bar").style.width = hp / 352 * 100 + "%";
    $("loadout").textContent = labels[variant];
    $("ap").textContent = ap + " PA · " + (moved ? 0 : 3) + " PM · ×" + mult;
    $("log").innerHTML = steps.map(([name, result],i) =>
        '<div class="step ' + (i === frame-1 ? "now" : i < frame ? "done" : "") + '"><i>0' +
        (i+1) + '</i><span>' + name + '</span><b>' + (i < frame ? result : "·") + '</b></div>').join("");
    $("prompt").textContent = end ? finish[variant] : pending ?
        "Ensuite · Javelot sur " + next + " · 2 PA restants après le tir. " +
        (forge ? "L’explosion ouvre la carapace avant le tir à 54." : walk ? "Les deux explosions portent le tir à 54." : "La marque porte le tir à 36.") :
        walk ? (moved ? "Depuis E5, pousse le tonneau vers E3. Celui d’E2 explosera à son tour." :
            "Essaie de reproduire la chaîne sans Flair explosif. Rejoins E5 avec tes 3 PM.") :
        frame ? "La chaîne continue sans coût en PA. Observe le changement de cible." :
        forge ? "Pousse le tonneau de D6 à D5. Il fera sauter celui d’E4 et ouvrira la carapace." :
        "Marque le Corbeau en C3. Le Masque peut l’atteindre depuis D7.";
    $("advance").textContent = end ? "Comparer l’autre voie" : walk && !frame ? "Marcher · 3 PM" :
        steps[frame][0] === "Bourrade" ? "Pousser · 1 PA" : frame === 0 ? "Marquer · 1 PA" :
        steps[frame][0] === "Javelot" ? "Lancer · 3 PA" : "Impact suivant";
    $("restart").disabled = frame === 0;
    const gold = Number($("purse").value);
    $("trade").textContent = (blast ? paid ? "Paiement · " + (gold-10) + " or en poche" : "Affûtage fondu · " + gold + " or en poche" :
        forge ? "Forge · amélioration gratuite" : walk ? "Détour · sans transformation" : "Témoin · sans transformation") +
        " · Déroulé au ralenti. En jeu, les impacts s’enchaîneraient automatiquement.";
}
$("purse").onchange = () => { budget(); paid = false; draw(); };
$("advance").onclick = () => {
    if (frame === traces[variant].length) setTrace(variant === "blast" ? "forge" : "blast");
    else { frame++; draw(); }
};
$("restart").onclick = () => setTrace(variant);
draw();

// Cumulative clears from DifficultySim on Angles. One row per policy, one column per fight.
const data = {
    mask: [[144,144,144,144,125,119,111,68,35],[144,144,144,144,94,88,64,40,30],[144,144,144,144,144,144,144,135,134]],
    silence: [[144,144,142,142,118,114,104,68,36],[144,144,144,144,116,113,74,53,41],[144,144,144,144,142,142,142,134,129]]
};
data.all = data.mask.map((values,p) => values.map((n,i) => n + data.silence[p][i]));
// Hit and Setup on clones of Plan's arrivals. A win here only describes this fight.
const copies = {
    mask: [[144,144,144,144,128,144,134,106,76],[144,144,144,144,130,144,138,115,95]],
    silence: [[144,144,144,144,120,141,126,105,86],[144,142,144,144,131,141,134,117,101]]
};
copies.all = copies.mask.map((values,p) => values.map((n,i) => n + copies.silence[p][i]));
const strategies = ["Dégâts immédiats", "Danger pris en compte", "Tour planifié"];
const colors = ["#b84b44","#976322","#237f6b"];
let selected = "all";
document.querySelector(".legend").innerHTML = strategies.map((s,i) =>
    '<span style="--accent:' + colors[i] + '">' + s + '</span>').join("");
const names = ["Ouverture", "Première porte", "Colosse", "Étage II", "Deuxième porte", "Scarabée", "Étage III", "Dernière porte", "Béhémoth"];
names.forEach((s,i) => $("fight").add(new Option((i+1) + " · " + s,i)));
$("fight").value = "7";
function report() {
    toggle("[data-hero]", "hero", selected);
    const values = data[selected], total = selected === "all" ? 288 : 144;
    $("milestones").innerHTML = [2,5,8].map(i => '<div class="panel"><h2>' + names[i] + '</h2>' +
        values.map((v,p) => '<div class="meter" style="--accent:' + colors[p] + '" title="' + strategies[p] +
        '"><div style="width:' + v[i]/total*100 + '%"></div><span>' + v[i] + ' / ' + total + '</span></div>').join("") + '</div>').join("");
    $("diff").textContent = "Au bout des neuf combats, " + values[2][8] + " victoires en planifiant le tour";
    $("reading").textContent = "La stratégie immédiate en obtient " + values[0][8] +
        ". Toutes deux cherchent une case sûre à la fin du tour. Ces simulations ne mesurent ni le plaisir ni la chance ressentie.";
    const i = Number($("fight").value);
    const [hit, setup] = copies[selected];
    $("same").textContent = "Sur les " + (i ? values[2][i-1] : total) + " situations atteintes par le planificateur, " +
        "les dégâts immédiats suffisent " + hit[i] + " fois. En testant aussi Flair ou Feinte avant un coup, " +
        "cette stratégie gagne " + setup[i] + " fois. Le planificateur en gagne " + values[2][i] + ".";
    $("local").innerHTML = values.map((v,p) => {
        const entered = i ? v[i-1] : total, cleared = v[i];
        const stalled = (selected !== "silence" && p===1 && i===4) || (selected !== "mask" && p===2 && i===8) ? 1 : 0;
        const lost = entered - cleared - stalled;
        return '<p class="step"><span>' + strategies[p] + '</span>' + cleared + ' / ' + entered + ' réussis · ' +
            lost + (lost > 1 ? ' défaites' : ' défaite') + (stalled ? ' · 1 limite de simulation' : '') + '</p>';
    }).join("");
}
document.querySelectorAll("[data-hero]").forEach(b => b.onclick = () => { selected = b.dataset.hero; report(); });
$("fight").onchange = report;
report();
show(["route","combat","data"].includes(location.hash.slice(1)) ? location.hash.slice(1) : "route");
