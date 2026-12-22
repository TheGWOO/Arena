// A fixed Javelot and its ricochet. Research only. The optional row order changes local Mult alone.
"use strict";
const $ = id => document.getElementById(id);
const pieces = {
    piste: ["Piste", "+3 Mult"],
    tableau_de_chasse: ["Tableau de chasse", "+1 par proie tuée"],
    fauve: ["Fauve", "Double le Mult"],
    meute: ["Meute", "Transmet la marque"],
    trophee: ["Trophée", "+2 PA"]
};
const names = Object.keys(pieces);
for (const id of names) $("mute").add(new Option(pieces[id][0], id));
let rack = [...names], steps = [], frame = 0, selected = "", timer = null, audio;
function score() {
    const active = id => $("mute").value !== id;
    const order = $("rule").value === "order" ? rack : names;
    const states = [];
    let target = "bird", ap = 5, stacks = 0, prey = "bird", shot = 0, bounce = 0;
    function add(title, eq, why, source = "") {
        states.push({title, eq, why, source, target, ap, stacks, prey, shot, bounce});
    }
    function strike(base) {
        let mult = 1;
        if (prey === target) {
            for (const id of order.filter(active)) {
                const before = mult;
                if (id === "piste") mult += 3;
                if (id === "tableau_de_chasse") mult += stacks;
                if (id === "fauve") mult *= 2;
                if (before === mult) continue;
                const change = id === "fauve" ? " × 2" : " + " + (mult - before);
                add(pieces[id][0], "Mult   " + before + change + " = " + mult,
                    id === "piste" ? "La cible porte la marque de proie." :
                    id === "fauve" ? "Fauve double le Mult déjà accumulé pour cet impact." :
                    "La charge gagnée sur le Corbeau profite déjà au rebond.", id);
            }
            mult++;
            add("Marque de proie", "Mult   " + (mult-1) + " + 1 = " + mult,
                "La marque elle-même ajoute un dernier point après les reliques.");
        }
        return {damage:base * mult, equation:base + " × " + mult + " = " + base * mult};
    }
    add("Javelot prêt", "Base 12   ·   Mult 1", "La proie est en C3. Le Scarabée voisin peut recevoir le ricochet de Silence.");
    ap -= 3;
    add("Javelot", "5 − 3 = 2 PA", "Le tir vise le Corbeau. Tableau de chasse commence à zéro charge.");
    const first = strike(12);
    shot = first.damage;
    prey = "";
    add("Corbeau éliminé", first.equation, "Le Corbeau avait 32 PV. L’excédent du tir ne passe pas au boss.");
    target = "boss";
    if (active("meute")) {
        prey = target;
        add("Meute", "Proie   C3 → D3", "La marque passe au Scarabée avant que le ricochet le touche.", "meute");
    }
    if (active("tableau_de_chasse")) {
        stacks++;
        add("Tableau de chasse", "0 → 1 charge", "La proie tuée renforce les prochaines frappes sur une proie.", "tableau_de_chasse");
    }
    if (active("trophee")) {
        ap += 2;
        add("Trophée", "2 + 2 = 4 PA", "Avec 4 PA, Silence peut déjà lancer un deuxième Javelot ce tour.", "trophee");
    }
    add("Ricochet de Silence", "C3 → D3", (prey ? "Le rebond vise la nouvelle proie." : "Sans Meute, le rebond atteint une cible sans marque.") +
        " Le Mult de cet impact repart à 1.");
    const second = strike(6);
    bounce = second.damage;
    add("Carapace", second.equation, "La carapace fermée réduit la Base de 12 à 6. " +
        (ap >= 3 ? "Il reste assez de PA pour tirer à nouveau." : "Sans Trophée, un second Javelot est hors budget."));
    return states;
}
function draw() {
    const s = steps[frame];
    $("scrub").max = steps.length - 1;
    $("scrub").value = frame;
    $("prev").disabled = frame === 0;
    $("next").disabled = frame === steps.length - 1;
    $("step").textContent = (frame+1) + " / " + steps.length + "   ·   " + s.ap + " PA   ·   " + (s.target === "bird" ? "Tir" : "Rebond");
    $("title").textContent = s.title;
    $("eq").textContent = s.eq;
    $("why").textContent = s.why;
    $("birdHp").textContent = s.shot ? "0 PV" : "32 PV";
    $("bossHp").textContent = (352 - s.bounce) + " PV";
    $("birdTag").textContent = s.shot ? "Coup de " + s.shot : "Proie";
    $("bossTag").textContent = s.prey === "boss" ? "Proie · Carapace" : "Carapace";
    $("bird").classList.toggle("out", !!s.shot);
    for (const target of ["bird","boss"]) $(target).classList.toggle("turn", target === s.target);
    for (const b of $("rack").children) {
        const id = b.dataset.id;
        b.classList.toggle("on", id === s.source);
        b.classList.toggle("off", id === $("mute").value);
        b.setAttribute("aria-pressed", id === selected);
        b.querySelector("span").textContent = id === $("mute").value ? "Retirée" :
            id === "tableau_de_chasse" ? s.stacks + " charge" : pieces[id][1];
    }
    $("play").textContent = timer !== null ? "Pause" : !frame ? "Voir le tir" : frame === steps.length-1 ? "Rejouer" : "Continuer";
}
function stop() {
    clearInterval(timer);
    timer = null;
}
function seek(to) {
    stop();
    frame = Math.min(steps.length - 1, Math.max(0, to));
    draw();
}
function resetTrace() {
    selected = "";
    steps = score();
    const final = steps[steps.length - 1];
    $("comparison").textContent = ($("rule").value === "order" ? "Ordre libre" : "Calcul du jeu") +
        " · Tir " + final.shot + " · Rebond " + final.bounce + " · " + final.ap + " PA restants. " +
        ($("rule").value === "order" ? "Essaie de placer Fauve avant Piste, puis après." :
        "Les bonus +Mult des reliques précèdent leurs ×Mult, quelle que soit leur place.");
    $("hint").textContent = "Sélectionne deux reliques pour échanger leurs places. Essaie aussi de retirer Meute.";
    $("rack").replaceChildren(...rack.map(id => {
        const b = document.createElement("button");
        b.className = "piece";
        b.dataset.id = id;
        b.innerHTML = '<img alt="" src="../../game/art/emblems/relics/' + id + '.png"><b>' + pieces[id][0] + '</b><span></span>';
        b.onclick = () => {
            stop();
            if (selected && selected !== id) {
                const a = rack.indexOf(selected), z = rack.indexOf(id);
                [rack[a], rack[z]] = [rack[z], rack[a]];
                resetTrace();
                $("rack").children[z].focus({preventScroll:true});
            } else {
                selected = selected ? "" : id;
                $("hint").textContent = selected ? pieces[id][0] + " sélectionnée. Choisis l’autre place." :
                    "Sélectionne deux reliques pour échanger leurs places.";
                draw();
            }
        };
        return b;
    }));
    seek(0);
}
function cue() {
    if (!audio || !$("audio").checked) return;
    const t = audio.currentTime, tone = audio.createOscillator(), gain = audio.createGain();
    tone.frequency.value = 196 * 2 ** (frame / 12);
    gain.gain.setValueAtTime(0,t);
    gain.gain.linearRampToValueAtTime(0.055,t+0.009);
    gain.gain.exponentialRampToValueAtTime(0.0001,t+0.19);
    tone.connect(gain).connect(audio.destination);
    tone.start(t);
    tone.stop(t+0.2);
}
$("audio").onchange = () => {
    if ($("audio").checked && window.AudioContext) {
        audio ??= new AudioContext();
        audio.resume();
    }
};
function play() {
    if (frame === steps.length-1) frame = 0;
    timer = setInterval(() => {
        frame++;
        if (frame === steps.length-1) stop();
        cue();
        draw();
    }, Number($("speed").value));
    draw();
}
$("play").onclick = () => timer === null ? play() : seek(frame);
$("prev").onclick = () => seek(frame-1);
$("next").onclick = () => { seek(frame+1); cue(); };
$("scrub").oninput = () => seek(Number($("scrub").value));
$("speed").onchange = () => { if (timer !== null) { stop(); play(); } };
$("rule").onchange = $("mute").onchange = resetTrace;
$("reset").onclick = () => {
    rack = [...names];
    $("mute").value = "";
    $("rule").value = "normal";
    resetTrace();
};
resetTrace();
