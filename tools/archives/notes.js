// Editorial selection. Dates and play reports refer to the version actually played.
// docs/vision.md, docs/history.md, docs/roadmap.md and docs/playtests/2026-12-2{1,2,3}.md
const journal = [
	{
		id: "v6", day: "26", title: "Les départs de la v6", tag: "Exploration v6",
		lead: "Le Masque et Silence ont accès à la partie libre et à deux départs fixes.",
		body: "Les deux départs fixes sont « La dernière place » et « Le convoi ». Pendant un essai, F8 marque un moment de la partie et F9 ajoute une note.",
		links: ["heros/bretteur", "heros/rodeur"], next: "laboratoire"
	},
	{
		id: "places", day: "23", title: "Le choix des reliques", tag: "Exploration", feedback: true,
		lead: "Tu hésitais à remplacer une relique quand toutes se combinaient bien.",
		body: "Tu as particulièrement aimé les explosions. Dans la v6, « La dernière place » permet de comparer les effets d’une cinquième relique.",
		links: ["reliques/fauve-draft", "reliques/trophee"], next: "laboratoire"
	},
	{
		id: "ricochet", day: "23", title: "Le rôle de la marque", tag: "Exploration", feedback: true,
		lead: "Avec Silence, tu as apprécié de pouvoir faire rebondir un tir sans marquer la cible.",
		body: "La description de Ricochet insistait sur l’attraction. Elle précise désormais que le rebond conserve toute sa Base si le tir initial touche une Proie. La limite reste d’un ricochet par tour.",
		links: ["heros/rodeur", "sorts/harpon", "sorts/flair"]
	},
	{
		id: "silence", day: "22", title: "Le ricochet à distance", tag: "Reliefs", feedback: true,
		lead: "Tu as gagné avec les explosifs, mais tu as eu du mal à déclencher le ricochet de Silence.",
		body: "Dans Reliefs, le ricochet exigeait une marque. Harpon, le seul sort de départ qui marquait la cible, la rapprochait aussi. Depuis cet essai, un tir à quatre cases ou plus peut rebondir sans marque.",
		links: ["heros/rodeur", "sorts/harpon", "sorts/javelot"]
	},
	{
		id: "javelot", day: "22", title: "L’enchaînement au javelot", tag: "Angles", feedback: true,
		lead: "Avec Le Masque, tu répétais le même enchaînement à mesure que les dégâts augmentaient.",
		body: "Tu marquais la cible, tu la retournais avec Feinte puis tu lançais Javelot. Dans Reliefs, l’équipe a testé des défis facultatifs pour inciter à varier les attaques.",
		links: ["heros/bretteur", "sorts/feinte", "sorts/javelot"]
	},
	{
		id: "rythme", day: "21", title: "L’enchaînement des actions", tag: "Prototype", feedback: true,
		lead: "Tu devais attendre la fin d’une animation pour lancer le sort suivant.",
		body: "Le jeu enregistre désormais la prochaine action pendant l’animation. Le lendemain, sur Angles, tu as demandé à conserver ce rythme.",
		links: ["sorts/entaille"]
	},
	{
		id: "score", day: "20", title: "La condition de victoire", tag: "Premier prototype",
		lead: "Le premier prototype demandait d’atteindre un score en trois tours.",
		body: "Après le premier essai, l’équipe a retiré la limite de tours. Il faut désormais vaincre tous les ennemis pour passer à la salle suivante.",
		links: ["bestiaire/brute"], next: "vision"
	}
];

// One observation per start, drawn from docs/research/v6-interactions.md.
// These are witnessed paths, not balance verdicts or the owner's play reports.
const experiments = [
	{
		id: "draft", title: "Partie libre", tag: "Tirage libre", art: "sorts/etau",
		lead: "Avec Étau et Runes, le dernier déplacement du Masque détermine si la Lanceuse peut tirer.",
		body: "Si Le Masque reste en C5, la Lanceuse lui inflige 8 dégâts. S’il passe en D5, elle perd sa ligne de tir, avance sur une rune et meurt.",
		pin: "Un pas avant la fin", links: ["sorts/etau", "reliques/runes", "bestiaire/lanceur"]
	},
	{
		id: "last", title: "La dernière place", tag: "Départ fixe", art: "reliques/fauve-draft",
		lead: "Le héros commence avec quatre reliques. Il peut en choisir une cinquième ou laisser la place libre.",
		body: "Silence a gagné en un tour avec Trophée à la première porte et avec Fauve ardent à la seconde. La situation ci-dessous reprend le second cas.",
		pin: "Cinquième relique", links: ["heros/rodeur", "reliques/trophee", "reliques/fauve-draft"]
	},
	{
		id: "convoy", title: "Le convoi", tag: "Départ fixe", art: "bestiaire/fourgon",
		lead: "Le Dépôt est accessible si on gagne les combats 2 et 5 de la même partie en brisant la caisse en C3 à chaque fois.",
		body: "Sur Filet, l’explosion du Poudrier a tué le Meneur et brisé la seconde caisse. Le Dépôt est alors apparu parmi les destinations de la forge.",
		pin: "Filet", links: ["bestiaire/poudrier", "bestiaire/garde-draft", "bestiaire/fourgon"]
	}
];

// Short reading aids for terse game text. See game/scripts/View/Keywords.cs.
const context = {
	"bestiaire/colosse": "Sa garde réduit de moitié la Base du premier coup reçu dans la ligne bleue à chaque tour. Il ne tombe pas dans les trous.",
	"bestiaire/scarabee": "Sa carapace divise la Base par deux. Une collision, une explosion ou un coup de dos l’ouvre pour le tour.",
	"bestiaire/fourgon": "Une charge s’arrête au contact. Un trou l’arrête comme un mur.",
	"sorts/appat": "Une seule Proie à la fois. Chaque coup de sort sur elle gagne +1 Mult.",
	"sorts/flair": "Chaque coup de sort sur la cible marquée gagne +1 Mult.",
	"sorts/entaille": "Sans autre bonus, une première Entaille de face inflige 8 dégâts. De dos, elle en inflige 16.",
	"reliques/runes": "La rune frappe le premier ennemi qui entre sur sa case.",
	"reliques/elan": "Une case de plus peut provoquer un choc ou faire manquer la collision attendue."
};
