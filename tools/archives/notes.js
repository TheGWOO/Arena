// Editorial selection. Dates and play reports refer to the version actually played.
// docs/vision.md, docs/history.md, docs/roadmap.md and docs/playtests/2026-12-2{1,2,3}.md
const journal = [
	{
		id: "v6", day: "26", title: "Trois départs, deux héros", tag: "Exploration v6",
		lead: "La version de test est prête. La suite attend ton retour.",
		body: "Tu peux suivre le tirage en partie libre ou retrouver deux situations fixes. Pendant ta partie, F8 marque un instant et F9 permet de noter une impression.",
		links: ["heros/bretteur", "heros/rodeur"], next: "laboratoire"
	},
	{
		id: "places", day: "23", title: "Quand tout va bien ensemble", tag: "Exploration", feedback: true,
		lead: "Tu avais envie de prendre une nouvelle pièce, mais aussi de garder toutes les autres.",
		body: "Les explosions t’ont particulièrement plu. Avec cinq emplacements de reliques, que faudrait-il pour te faire lâcher une pièce qui fonctionne déjà ? La dernière place remet ce choix entre tes mains.",
		links: ["reliques/fauve-draft", "reliques/trophee"], next: "laboratoire"
	},
	{
		id: "ricochet", day: "23", title: "Un ricochet dès le départ", tag: "Exploration", feedback: true,
		lead: "Avec Silence, tu as aimé faire rebondir ton tir sans devoir marquer une cible.",
		body: "La première description insistait sur l’attraction. Ton repère, c’était la marque. La fiche de Silence explique maintenant ce que le tir fait tout seul et ce que la Proie lui apporte.",
		links: ["heros/rodeur", "sorts/harpon", "sorts/flair"]
	},
	{
		id: "silence", day: "22", title: "Silence prend ses distances", tag: "Reliefs", feedback: true,
		lead: "Tu as gagné aux explosifs. Le tir signature de Silence restait difficile à placer.",
		body: "Au départ, pour faire rebondir un tir, il fallait marquer sa cible. Or le seul sort disponible pour la marquer la rapprochait aussi. Après ta partie, l’équipe a ajouté un rebond à longue distance.",
		links: ["heros/rodeur", "sorts/harpon", "sorts/javelot"]
	},
	{
		id: "javelot", day: "22", title: "Encore ce javelot", tag: "Angles", feedback: true,
		lead: "Avec Le Masque, les dégâts grimpaient. Ton enchaînement, lui, restait le même.",
		body: "Marquer, tourner, lancer. Le premier gros coup faisait plaisir, puis les ennemis te laissaient le répéter. Dans Reliefs, l’équipe a essayé des défis facultatifs pour donner une raison de changer de geste.",
		links: ["heros/bretteur", "sorts/feinte", "sorts/javelot"]
	},
	{
		id: "rythme", day: "21", title: "Un coup d’avance", tag: "Prototype", feedback: true,
		lead: "Tu devais attendre la fin d’une animation pour lancer le sort suivant.",
		body: "Le 21, le jeu a commencé à retenir ton prochain geste pendant l’animation. Le lendemain, sur Angles, tu tenais à garder cette vitesse d’enchaînement.",
		links: ["sorts/entaille"]
	},
	{
		id: "score", day: "20", title: "Le dernier ennemi tombe", tag: "Premier prototype",
		lead: "Le combat se termine quand la salle est vide. La limite de trois tours disparaît.",
		body: "Le premier essai demandait d’atteindre un score. Après cette partie, la victoire a pris une forme plus concrète. Vaincre les ennemis libère le passage vers la salle suivante.",
		links: ["bestiaire/brute"], next: "vision"
	}
];

// One observation per start, drawn from docs/research/v6-interactions.md.
// These are witnessed paths, not balance verdicts or the owner's play reports.
const experiments = [
	{
		id: "draft", title: "Partie libre", tag: "Tirage libre", art: "sorts/etau",
		lead: "Une trouvaille peut-elle changer ta façon de finir un tour ?",
		body: "Avec Étau et Runes, Le Masque peut gagner en faisant un dernier pas. La Lanceuse perd sa ligne de tir, avance sur une rune et tombe. En restant sur place, il encaisse son tir.",
		pin: "Un pas avant la fin", links: ["sorts/etau", "reliques/runes", "bestiaire/lanceur"]
	},
	{
		id: "last", title: "La dernière place", tag: "Départ fixe", art: "reliques/fauve-draft",
		lead: "Quelle relique garder quand il ne reste qu’une place ?",
		body: "Avec Silence, une victoire en un tour a été trouvée grâce à Trophée. Derrière l’autre porte, c’est Fauve ardent qui a permis ce coup d’éclat.",
		pin: "Cinquième relique", links: ["heros/rodeur", "reliques/trophee", "reliques/fauve-draft"]
	},
	{
		id: "convoy", title: "Le convoi", tag: "Départ fixe", art: "bestiaire/fourgon",
		lead: "Et si l’ennemi le plus dangereux ouvrait le chemin ?",
		body: "Sur Filet, l’explosion du Poudrier peut tuer le Meneur et briser la caisse en C3. Casse une caisse en C3 à chacun des deux étages et gagne les deux combats pour ouvrir le Dépôt.",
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
