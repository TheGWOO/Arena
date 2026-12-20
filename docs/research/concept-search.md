# Roguelike « à la Balatro » : choix du jeu de base

Notes de brainstorming (non suivies par git). Rien ici n'est décidé tant que le propriétaire ne l'a pas validé.
Dernière mise à jour : 2026-12-20.

## Critères (les mots du propriétaire, résumés)

- Garder la force de Balatro : règles simples et connues, progression tableau par tableau (blinds/antes),
  modificateurs entre deux tableaux (jokers, boutique) qui cassent les règles.
- Un jeu de base qui lui parle ET pas encore exploité.
- Modeste, adapté à une production par IA : peu de personnages, visuel limité.

## Ce qui existe déjà (vérifié le 2026-12-20)

| Jeu de base | Balatro-like existant | Statut |
|---|---|---|
| Poker | Balatro | sorti |
| Blackjack | Dungeons & Degenerate Gamblers | sorti |
| Échecs | Tabulo, Gambonanza | — |
| Dés | Dice A Million (et beaucoup d'autres) | — |
| Scrabble | Beyond Words (2026) et d'autres | sorti |
| Mahjong | Aotenjo: Infinite Hands, Feng Shui: Meowjong | sorti |
| Memory | Replicat | — |
| Machine à sous / roulette | CloverPit, Bingle Bingle | sorti |
| **Bridge (plis + contrats)** | **Overtrick** (celloloops) : deckbuilder de plis, on annonce un contrat, bonus par pli en plus | sorti le 24/08/2026, 97 % positif (42 avis) |
| **Plis, 9 jeux dont la belote** | **Trick-Taking Rogue** (Game Tsukuru Kun) : Whist, Sueca, Briscola, Oh Hell, Schnapsen, Spades, Belote… compétences + boutique, pas de deckbuilding | annoncé pour 2027 |
| **Rôles cachés, déduction logique** | **Demon Bluff** (UmiArt, édité par Offbrand Games, Northernlion/Ludwig impliqués) : inspiré de Blood on the Clocktower, chaque villageois est une carte qui donne un indice, des démons mentent ; villages de plus en plus durs, 100+ cartes, reliques, ascensions | démo très appréciée (Next Fest 2026), sortie « bientôt » |
| **Rôles cachés, débat** | **Gnosia** (2022) : loup-garou solo, RPG en boucle temporelle | sorti |
| **Rôles cachés, débat** | **Card Werewolf: Buzzrow Academy** (GIGABIT GAME LAB) : réunions de 15 élèves, on joue des cartes de parole (Doute, Défendre, D'accord), boucle temporelle, roguelite, style visual novel | sortie le 21/12/2026 |
| Loup-garou contre des LLM | AI Werewolf (itch), Wolfcha, Sillyconville… | prototypes, pas de structure roguelike |

Sources : pages Steam d'Overtrick, Trick-Taking Rogue, Demon Bluff, Card Werewolf: Buzzrow Academy ;
listes Balatro-likes (GameSpot, No Small Games) ; recherches web du 2026-12-20.

## Piste 1 (réserve) : belote / coinche

**Ce qui change après la recherche :** le créneau « jeu de plis + contrat + deckbuilder » est pris par Overtrick
(bridge), sorti et bien reçu. La belote existe déjà comme un mode parmi neuf dans Trick-Taking Rogue (2027),
sans deckbuilding. Ce qui reste libre : un jeu **entièrement** construit sur la belote/coinche, avec son identité
(valet et neuf d'atout, belote-rebelote, 32 cartes, jeu en équipe).

Ce qui la distinguerait encore :
- **Le partenaire** (à vérifier chez Overtrick, la page ne le dit pas) : un vrai personnage qu'on améliore,
  un joker vivant.
- Les **règles sacrées** de la belote tordues par les jokers (neuf qui bat le valet, belote à chaque pli).
- La culture : la belote est très française, peu connue ailleurs ; c'est un atout (personne ne l'a fait) et une
  limite (il faut l'apprendre aux joueurs étrangers).

Besoins visuels : un jeu de 32 cartes, quelques adversaires (portraits), le partenaire, des icônes de jokers.
Très léger.

## Piste 2 : rôles cachés (loup-garou)

### Le problème de fond

En solo, il n'y a personne à bluffer pour de vrai. Les jeux existants contournent ça de deux façons, et les deux
sont occupées :

1. **L'énigme logique** (Demon Bluff) : chaque personnage donne un indice selon des règles, les méchants mentent
   selon des règles ; on déduit. C'est un casse-tête, très bien fait, et Demon Bluff arrive avec un gros éditeur.
2. **Le débat simulé** (Gnosia, Buzzrow Academy) : des personnages avec des traits, on joue des répliques, la
   confiance monte ou descend. Plutôt narratif, beaucoup de personnages et de texte.

Une troisième voie, apparemment libre : **jouer le loup**. On ne cherche pas les méchants, on est le méchant.

### Trois concepts

**A. « Le Loup » (jouer le menteur)** — recommandé si on part sur les rôles cachés.
- Une phrase : tu es le loup-garou caché dans un village ; chaque nuit tu dévores, chaque jour tu dois détourner
  les soupçons, et le village devient de plus en plus malin.
- Pourquoi c'est distinct : Demon Bluff et Gnosia te font enquêter ; ici tu fabriques le mensonge.
  Les règles du loup-garou sont connues de tous (nuit, jour, vote, voyante, sorcière, chasseur).
- La « main » : des cartes de parole et d'action tirées chaque jour (Accuser, Se porter garant, Revendiquer un
  rôle, Alibi, Semer le doute). Le score : le **soupçon**, un nombre visible par villageois et sur toi.
- Un tableau = un village. Objectif : que les loups égalent les villageois avant que ton soupçon atteigne le seuil
  du vote. Ante = des villages plus grands, plus de rôles spéciaux.
- Comment on simule les autres : un modèle **déterministe et lisible** (pas d'IA générative en jeu). Chaque
  villageois a un rôle caché et une ou deux règles simples (« la voyante sonde quelqu'un chaque nuit »,
  « le paranoïaque vote toujours contre celui qui parle le plus »). Le joueur apprend ces règles comme on apprend
  les blinds de Balatro.
- Jokers / modificateurs (exemples) :
  - *Sang-froid* : la première accusation de la journée contre toi ne compte pas.
  - *Meute* : un second loup, joué par l'IA, qui peut se sacrifier pour toi.
  - *Faux prophète* : revendiquer la voyante est crédible tant que la vraie n'a pas parlé.
  - *Pleine lune* : tu dévores deux fois cette nuit, mais tout le monde te soupçonne un peu.
  - Boss : *Le Chasseur* (s'il meurt, il emporte quelqu'un), *L'Inquisiteur* (le vote se fait à bulletin
    public, chacun justifie), *La Petite Fille* (elle a vu ta silhouette : un indice vrai sur toi chaque nuit).
- Risque : si les règles des villageois sont transparentes, le jeu devient un casse-tête de manipulation plutôt
  qu'un vrai bluff. Ça peut être une force (c'est le sel de Balatro : un système qu'on maîtrise), mais il faudra
  le prototyper tôt pour vérifier que c'est amusant.

**B. « La Voyante » (enquêter)** — à éviter : c'est exactement Demon Bluff, qui sort avec un gros éditeur.

**C. « Le Meneur »** — le joueur est le maître du jeu qui distribue les rôles et oriente la partie pour qu'un
camp gagne avec un certain score. Original, mais on s'éloigne de « règles simples et connues ».

### Besoins visuels (piste 2)

Plus lourds que la belote : un village = 8 à 15 personnages à distinguer. Parades : des villageois en cartes avec
un petit portrait générique et une couleur, des masques plutôt que des visages, un jeu de 20 à 30 portraits
réutilisés avec des variations. Les rôles et les jokers deviennent des icônes. Reste faisable, mais plus que la
belote.

## Comparaison rapide

| | Belote / coinche | Loup-garou : « Le Loup » |
|---|---|---|
| Règles connues | oui en France, peu à l'étranger | oui, partout |
| Créneau libre | partiellement (Overtrick, Trick-Taking Rogue) | oui pour « jouer le loup », non pour enquêter |
| Proximité avec Balatro | forte (cartes, combinaisons, score) | faible (information et soupçon) |
| Risque de design | faible : les plis fonctionnent déjà | élevé : simuler le bluff sans humains |
| Visuel | très léger | moyen (beaucoup de personnages) |

## Retour du propriétaire (2026-12-20)

- Les rôles cachés en solo le convainquent moyennement : ces jeux ne valent vraiment qu'en multijoueur, sinon
  « c'est un peu bizarre ». La piste loup-garou passe au second plan, sans être écartée.
- Il a commencé Blue Prince et ne l'aime pas : rythme lent, longue introduction, exposition des mécaniques.
  **Leçon :** le jeu de base doit être très connu et se jouer tout de suite, sans tutoriel, comme le poker
  pour Balatro.
- Il demande d'élargir la recherche à d'autres jeux de base.

## Recherche élargie (2026-12-20)

### Constat

Le créneau est **saturé** : depuis Balatro, presque chaque jeu classique a déjà son roguelike, sorti ou
annoncé. Le critère « jamais fait » ne laisse presque rien de très connu. Il vaut mieux viser
« pas encore bien fait, ou pas sous cet angle ».

### Déjà pris (au moins un Balatro-like sorti ou annoncé)

| Jeu | Exemples |
|---|---|
| Solitaire (Klondike, tri-peaks) | Scoreitaire, Cascadral (140+ jokers), Klondike's Hike, Solitaire Battle |
| Yams / Yahtzee, Farkle | Pip My Dice, Dice Ledger, Dicey Bizniz, Loaded Dice, Dice Tavern (Farkle) |
| Rami / Rummikub | Funny Rummy, Rummy Odyssey |
| 8 américain (Uno) | Wild Crazy 8s, Eightfold (2027) |
| Dominos | Dominocalypse, Dominoir, Diceminoes |
| Backgammon | Grand Gammon, Deckgammon |
| Dames | Checkate |
| Morpion | Tic Tactic, Tic Tac Rogue |
| Puissance 4 | Quattro Synchro |
| Bataille navale | HOLOFLEET |
| Bingo / loto | Bingo Betty, Bango Bingo, Barus |
| Fléchettes | Greedy Darts, DORTS |
| Bowling | Bowlatro, The Final Lane (2027) |
| Billard | Rack and Slay, Carnaval Marbles |
| Cribbage | Cribbish, Cull the Crib |
| Dame de pique (Hearts) | Court of Hearts, Heartsdrunk |
| Scopa / Briscola | Scopa Sweep, SCOP, Briscolum |
| Go | Jamo Baduk, Dungeon Weiqi |
| Sudoku | Sodoku, Run of the Nine… |
| Mancala | Mancalero |
| Petits chevaux (Ludo) | Ludaro |
| Pierre-feuille-ciseaux | Rock, Paper, Scissors, SHOOT! et une dizaine d'autres |
| Tickets à gratter | Scratch Off |
| Othello | Almost Reversi (deckbuilding, pas roguelike) |
| Dés menteurs (Perudo) | Liar's Dice (Micester, 2024), roguelike de bluff |
| Président (famille Daifugō) | RogueCards (Japon, « bientôt »), DAIFUGO IBUN (démo navigateur gratuite, on empile des règles locales) |

### Encore libres (aucun Balatro-like trouvé)

Mastermind, Mille Bornes, pétanque, tarot français, 421 / Zanzibar, jeu de l'oie, gomoku. Et la belote
en jeu entier (elle n'existe que comme mode de Trick-Taking Rogue).

### Classement selon les critères (très connu, immédiat, sans tutoriel, visuel léger, peu exploité)

**1. Président (trou du cul)** — recommandé.
- Principe : le jeu de cartes de soirée où l'on se débarrasse de sa main en posant plus fort que le précédent ;
  la run est une ascension de « trou du cul » à « président ».
- Connu partout : Président en France, Scum/Asshole aux États-Unis, Big Two/Tiến Lên en Asie, Daifugō au
  Japon. Une main suffit pour comprendre.
- Distinct de Balatro : c'est une **course contre des adversaires** (premier à vider sa main), pas un score
  contre un seuil ; la **hiérarchie sociale** est une progression toute faite (le président reçoit les
  meilleures cartes du trou du cul) ; la « révolution » (un carré inverse l'ordre) existe déjà comme règle
  maison, c'est-à-dire un joker natif.
- Un tableau = une table de 3 adversaires ; il faut finir au moins Vice-Président pour monter d'étage.
  Antes = tables plus relevées ; boss = un adversaire avec une règle maison (« les 2 ne sont plus maîtres »,
  « il voit ta main »).
- Jokers (exemples) : *Révolution permanente* (l'ordre est inversé tant que tu es dernier) ; *Le Pigeon*
  (le président doit te donner une carte de son choix en plus) ; *Suite courte* (les suites de 2 cartes
  comptent) ; *Coupe-file* (un 8 ferme le pli, comme la règle maison) ; *Sans rancune* (tu gardes tes
  meilleures cartes après un échange).
- Visuel : un jeu de 52 cartes, 3 adversaires par table (des portraits réutilisables), des icônes. Très léger.
- Existant : deux projets japonais sur le Daifugō (RogueCards, pas sorti ; DAIFUGO IBUN, démo navigateur).
  Aucun en Occident. À surveiller : DAIFUGO IBUN, où l'on empile des règles locales, est l'idée la plus proche.
- Risque : les combinaisons (paires, brelans, suites) rappellent le poker de Balatro. La course contre des
  adversaires et l'échange de cartes doivent porter la différence.

**2. Mastermind**
- Principe : casser un code de couleurs en un nombre d'essais limité, avec des jokers qui tordent les
  indices.
- Connu de tous, se joue seul par nature (pas de problème de bluff contre l'IA), visuel minimal (des pions).
- Idée de boucle : tes pions sont un sac qu'on tire au hasard (la « main ») ; chaque tableau est un code ;
  le score vient des essais économisés et des combinaisons trouvées. Jokers : *Pion blanc vaut noir*,
  *Coup d'œil* (révèle une position), *Couleur fantôme*, boss qui ment une fois sur ses indices.
- Libre. Risque : la déduction pure peut devenir répétitive ; il faut inventer le moteur de score, que le
  jeu de base ne fournit pas.

**3. Mille Bornes**
- Principe : une course de 1 000 km où l'on pose des distances et sabote les autres (feu rouge, crevaison).
- Connu en France, moins ailleurs ; le nom est une marque (la mécanique, elle, est libre).
- Les attaques et les parades donnent naturellement des boss et des jokers. Visuel : des cartes-panneaux.
- Libre.

**4. Belote / coinche** (réserve). Partiellement prise (Overtrick, Trick-Taking Rogue). Point faible face à
la leçon de Blue Prince : les règles (valeurs d'atout, annonces) demandent un tutoriel à qui ne joue pas.

**5. Dés menteurs (Perudo)**. Le bluff y est surtout une affaire de probabilités, donc il marche contre une
IA, mais Liar's Dice (2024) occupe déjà le créneau et le propriétaire doute du bluff en solo.

**Outsider : pétanque.** Libre, très française, visuel très léger (un terrain, des boules, un cochonnet).
Mais c'est un jeu d'adresse et de physique : plus de travail sur la sensation de jeu, et moins de
combinatoire pour les jokers.

Écartés : tarot (règles plus lourdes, 78 cartes), 421 (les dés sont saturés), jeu de l'oie (pur hasard),
gomoku (peu connu en France).

## Goûts du propriétaire (2026-12-20, transmis par la session principale)

- **Faeria** : « presque du génie ». Le jeu mêle cartes et plateau et rend les mécaniques de Magic jouables sur
  un vrai plateau. Le plafond de compétence monte beaucoup sans que le jeu devienne plus complexe ; le
  plateau lisse l'aléatoire et remet de la compétence.
- **Dofus** : il aime incarner des classes, chacune avec son identité de jeu.
- Roguelikes favoris : **The Binding of Isaac** et **Balatro**.
- Lecture à confirmer avec lui : des systèmes simples à fort plafond de compétence, où le placement et la
  décision comptent plus que le hasard.

## Jeux de plateau et de grille (vérifiés le 2026-12-20)

| Jeu | Existant | Bilan |
|---|---|---|
| Échecs | Tabulo, Passant, Gambonanza, ChessDeck, Top Check, Pawnbarian, Shotgun King, Xiangqi Traveler… | saturé |
| Dames | Checkate, Combo Critters: Battle Checkers | pris |
| Go | Jamo Baduk (accès anticipé), Dungeon Weiqi, Stones of Power (pierres sur une grille) | pris |
| Blokus / polyominos | Polydrop, Yomino, Poker Block (2027), Ominoes (itch) | pris |
| Puissance 4 | Quattro Synchro (accès anticipé, contenu généré par IA déclaré), Connect4-Alatro et d'autres prototypes itch | partiellement pris |
| **Othello (Reversi)** | Almost Reversi (deckbuilding, 12 adversaires en 12 minutes, pas un roguelike ; détails non confirmés), Othellomancer (prototype itch.io), FickleStones (variante, pas un roguelike) | **quasi libre** |
| Stratego | rien | libre, mais moins connu et à information cachée |
| Dames chinoises | rien | libre, mais peu de profondeur à deux |

## Classement révisé (avec Faeria, Dofus, Isaac)

**1. Othello (Reversi)** — nouvelle recommandation.
- Principe : l'Othello classique, mais tu tires tes pions d'un sac comme des cartes, et chaque pion spécial
  tord la règle du retournement.
- Pourquoi ça colle à ses goûts :
  - *Faeria* : cartes et plateau mêlés. Le tirage apporte de l'aléatoire, le plateau déterministe le lisse ;
    la décision et le placement (coins, bords, mobilité) restent le cœur du jeu.
  - *Simple à fort plafond* : la règle tient en une phrase (« encadre pour retourner »), et l'Othello est
    réputé pour sa profondeur (« une minute pour apprendre, une vie pour maîtriser »).
  - *Dofus / Isaac* : une **classe** par run, chacune avec son jeu de départ et un passif. Exemples :
    le *Bâtisseur* (pions ancrés, impossibles à retourner), le *Saboteur* (pions qui retournent en ligne
    brisée), le *Marchand* (plus d'or, moins de pions), le *Spectre* (pions qui traversent un pion adverse).
- Connu de tous, sans tutoriel. Aucun Balatro-like notable : seulement de petits projets.
- Un tableau = une partie contre un adversaire IA. Objectif : finir avec au moins N pions (ou N points :
  pions × multiplicateurs). Antes = seuil plus haut et IA plus forte. Boss = un plateau modifié : trous dans
  la grille, coins interdits, adversaire qui joue deux fois, pions qui se retournent seuls à chaque tour.
- Boutique entre deux parties : des pions spéciaux pour le sac (le deck), des jokers qui changent les règles
  (*Les coins comptent triple*, *Les bords ne se retournent plus*, *Un retournement en chaîne déclenche le
  suivant*), des améliorations du plateau.
- Distinct de Balatro : un adversaire, un plateau, du positionnel ; le score vient d'un rapport de force,
  pas d'une combinaison posée seule.
- Visuel : un plateau, des pions (une icône par pion spécial), quelques adversaires. Le plus léger de la liste.
- Technique : une IA d'Othello correcte est un classique (minimax), testable sans fenêtre. La difficulté est
  de la rendre amusante à battre plutôt qu'écrasante.
- Risque : l'Othello est peu spectaculaire tel quel ; tout le plaisir « Balatro » viendra des pions spéciaux
  et des réactions en chaîne. À prototyper tôt.

**2. Président.** Toujours fort (connu partout, cartes, hiérarchie comme progression), mais la donne pèse
lourd : moins aligné avec « le placement compte plus que le hasard ».

**3. Puissance 4.** Connu, grille, compétence. Mais Quattro Synchro et des prototypes occupent déjà la place, et
les parties sont courtes et peu profondes.

**4. Mastermind.** Compétence pure et libre, mais sans plateau ni adversaire : moins proche de Faeria.

**5. Belote / coinche** (réserve). Fort plafond de compétence (compter les cartes), mais un tutoriel est
nécessaire.

**Principe transversal (à valider) : des classes à la Dofus.** Quel que soit le jeu de base, chaque run
commence par une classe qui change la façon de jouer, comme les personnages d'Isaac ou les jeux de départ
de Balatro.

## Retour sur le classement (2026-12-20)

- **Président :** le propriétaire ne connaît pas ce jeu. Il échoue donc au critère « connu, sans tutoriel ».
- **Othello :** il croit y avoir joué enfant, mais n'est « pas transcendé ». Ce n'est pas un refus.
- **Leçon :** le jeu de base doit l'enthousiasmer, pas seulement remplir les critères. Jusqu'ici, seule la
  belote a vraiment suscité son enthousiasme.

## Pistes plus marquantes, à lui soumettre

- **Revenir à la belote.** C'est la seule piste qui l'a emballé. Le défaut « tutoriel » vaut pour les
  joueurs qui ne la connaissent pas, pas pour lui. Overtrick prend les contrats ; le partenaire vivant,
  l'équipe adverse et les règles sacrées restent à prendre.
- **La pétanque (en triplette).** Libre, très française, visuel minimal. Elle a déjà des **rôles** :
  pointeur, milieu, tireur. Ce seraient des classes toutes trouvées, à la Dofus. Le placement y est
  littéralement tout. En revanche, c'est un jeu d'adresse : il faut soigner la physique et la sensation.

## Recadrage (2026-12-20)

Le propriétaire ne veut pas forcément transformer un jeu de société connu en roguelike. Il veut reprendre
intelligemment les piliers de Balatro, de façon plus abstraite :

- des règles et des piliers très simples ;
- un enchaînement court de tableaux ;
- des phases claires : on joue, on obtient un score, on achète ou on modifie ;
- des boss possibles et un système facile à étendre ;
- un socle suffisant très vite, avec très vite des leviers pour les modificateurs.

S'inspirer de jeux existants reste permis, sans les traduire. Le critère « connu de tous » devient
**« règles simples et lisibles immédiatement »**. Goûts toujours valables : Faeria, Dofus, Isaac, Balatro.
À éviter : la déduction en solo, le rythme lent à la Blue Prince.

La belote, l'Othello et la pétanque deviennent des sources d'inspiration, pas des cadres imposés.

## Concepts originaux

### 1. « Arène » : Dofus × Balatro — recommandé

- **Cœur :** ton héros a 6 PA par tour ; chaque sort de ta main coûte des PA, et l'endroit d'où tu
  frappes multiplie les dégâts.
- **Score :** les dégâts, affichés à la Balatro : base du sort × multiplicateur de placement (frapper de
  dos, aligner deux cibles, pousser contre un mur, enchaîner deux sorts dans le même tour).
- **Un tableau :** une petite arène 7×7 avec quelques cibles (mannequins, monstres simples qui bougent ou
  frappent un peu). Trois tours pour atteindre le seuil de dégâts. Les PV du héros sont ta marge d'erreur,
  comme dans Isaac. Ensuite, la boutique : sorts, reliques, glyphes.
- **Modificateurs (reliques) :** *Mur porteur* (une poussée contre un mur compte ×3) ; *Élan* (le premier
  sort du tour est gratuit) ; *Ricochet* (les cibles alignées partagent les dégâts) ; *Pas de l'ombre*
  (tu te téléportes sur la case de la dernière cible abattue) ; *Curée* (+1 PA par cible abattue).
- **Boss :** l'arène rétrécit à chaque tour ; la cible se téléporte quand on la frappe ; le boss vole un
  sort de ta main par tour ; seuls les coups de dos comptent.
- **Classes (noms provisoires et originaux) :** le *Bretteur* (mêlée, poussées), l'*Archer* (lignes,
  dégâts croissants avec la distance), le *Géomancien* (pose des glyphes qui se déclenchent),
  l'*Invocateur* (des pions alliés frappent avec toi), l'*Horloger* (rejoue ou retarde des sorts).
- **Ses goûts :** Faeria (le hasard du tirage est compensé par le placement), Dofus (les classes et les
  PA), Isaac (des reliques qui cassent les règles, des PV), Balatro (le seuil de score et la boutique).
- **Visuel :** une vue de dessus simple, une figurine par classe (5), une dizaine de types de cibles, des
  icônes de sorts et des effets. C'est le plus lourd des trois, mais il s'agit de pions et de figurines,
  pas de créatures animées en trois stades.
- **Existant :** les tactiques sur grille avec cartes sont nombreuses (Fights in Tight Spaces, Shogun
  Showdown, Into the Breach), mais je n'en ai trouvé aucune qui ait un seuil de score à la Balatro et des
  classes. Dungrid: Tactics (itch.io) a une formule de dégâts avec bonus de classe et de colonne, sans
  structure roguelike.
- **Risque :** glisser vers un RPG tactique complet (IA ennemie, survie, tours longs). Garde-fou : un
  tableau reste une **attaque de score** courte, pas un combat de survie ; les cibles restent simples.

### 2. « Territoire » : Faeria × Othello

- **Cœur :** toi et le rival posez chacun votre tour une tuile sur une grille 5×5 ; une tuile encadrée
  par deux tuiles adverses change de camp.
- **Score :** en fin de manche, chaque ligne et chaque colonne que tu domines se déclenche : somme des
  valeurs de tes tuiles × multiplicateurs (tuiles voisines de même famille, coins, chaînes de captures).
- **Un tableau :** une manche contre un rival IA, avec un seuil de score à atteindre. Ensuite, la
  boutique : tuiles pour le sac, jokers, améliorations de la grille.
- **Modificateurs :** tuiles *Pierre* (ne change jamais de camp), *Flamme* (capture aussi en diagonale),
  *Graine* (gagne +1 par tour) ; jokers *Les coins comptent double*, *Une capture en déclenche une autre*.
- **Boss :** grille trouée ; rival qui pose deux tuiles ; tuiles qui pourrissent et perdent de la valeur.
- **Classes :** des familles de tuiles (Pierre, Flamme, Racine, Marée), chacune avec son sac de départ et
  un passif.
- **Visuel :** le plus léger : une grille, des tuiles et des icônes.
- **Existant :** les grilles à score abondent (Pokermancer, Moonsigil Atlas, Grid Game), mais je n'en ai
  trouvé aucune avec un rival qui pose et capture.
- **Risque :** c'est l'ADN de l'Othello, qui ne l'a pas transcendé ; le concept est abstrait et peut
  manquer d'âme.

### 3. « Le Pli » : la belote épurée

- **Cœur :** toi et le rival posez une carte chacun ; la plus forte de la couleur jouée prend le pli, et
  l'atout bat tout.
- **Score :** les points des cartes du pli × multiplicateurs (pli pris à l'atout, série de plis, dernier
  pli). Option : annoncer un contrat avant la donne pour multiplier le gain.
- **Un tableau :** une donne de 8 plis contre une équipe ; ton partenaire est un joker vivant.
- **Modificateurs :** *Le neuf bat le valet* ; *Belote à chaque pli* ; *Les cœurs sont toujours atout*.
- **Boss :** il change l'atout en cours de donne ; il voit ta main ; il joue deux cartes par pli.
- **Classes :** des partenaires avec une identité (le Prudent, le Flambeur, le Tricheur).
- **Visuel :** 32 cartes et quelques portraits.
- **Existant :** Overtrick, Trick-Taking Rogue, Court of Hearts, Heartsdrunk. Le créneau des plis est pris ;
  le partenaire vivant ne l'est pas.
- **Atout :** c'est la seule piste qui l'a emballé jusqu'ici.

### Outsider : « Carreau » (pétanque, adresse)

Lancer des palets vers un but ; le plus proche marque, et chaque palet spécial modifie les chocs. Rôles de
pointeur, milieu et tireur comme classes. Mais **Curling** (roguelike de deckbuilding avec des pierres
spéciales, 2026) occupe déjà l'idée, et le jeu d'adresse demande un gros travail sur la physique.

## Recommandation

**« Arène »** : c'est le seul concept qui touche les quatre goûts à la fois (Faeria, Dofus, Isaac, Balatro),
et la combinaison semble libre. Si le visuel ou l'ampleur fait peur, **« Le Pli »** est le repli le plus
sûr et celui qui l'a déjà enthousiasmé.

## Questions ouvertes au propriétaire

- Lequel des trois concepts te donne envie ?
- Pour « Arène » : une attaque de score courte te suffit-elle, ou veux-tu de vrais combats avec des ennemis
  dangereux ?
