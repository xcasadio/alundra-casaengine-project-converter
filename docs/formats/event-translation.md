# Traduire un programme d'événement en C#

`AlundraEventTranslator` est un outil de migration hors jeu. Il lit un fichier
[`*.events.json`](events.md) déjà exporté et produit un brouillon C# pour un
seul programme. Il ne lance ni le jeu ni l'extraction et ne prend pas de
disque en entrée.

```powershell
dotnet run --project .\tools\AlundraEventTranslator -- .\map.events.json F 140 .\Map389_F140.cs
```

Le troisième argument est **l'octet complet en décimal** : `140` (`0x8C`)
sélectionne l'index local `12` de la table F, et non le programme global `12`.
Le dossier de sortie doit exister et le fichier `.cs` doit être nouveau. Pour
recomparer une traduction, choisir un autre fichier : même identique, une
sortie existante n'est jamais remplacée. Le succès renvoie `0`, un refus
document/programme/écriture renvoie `1`, et une invocation invalide renvoie `2`.
Le fichier de destination n'est publié qu'après la validation de tout le
programme ; le contenu est déterministe, sans date ni chemin absolu.

## Sous-ensemble prouvé

| Octets | C# émis | Slots |
| --- | --- | --- |
| `00` | Rend la main jusqu'au prochain tick, puis reprend après ce point | C |
| `02` | Saut vers une phase locale (déplacement signé depuis l'instruction) | C, F |
| `05`, `06` | Pose/efface le bit via `GameState`, dans la banque indiquée par le flag | C, F |
| `10`, `11` | Pose/efface le seul bit `ControlLocked` | C, F |
| `30`, `31` | Branche si le flag est posé/effacé | C, F |
| `35`, `36` | Attend que le flag soit effacé/posé (avance dans le même tick si c'est déjà vrai) | C |
| `FF` | Termine le corps du programme | C, F |

La sortie exploite `if`, `while`, des labels aux cibles des branches, et
`yield` pour suspendre un slot C. Elle ne contient ni tableau de commandes ni
interpréteur. `Run(GameState)` pour C renvoie une coroutine : lors d'une
intégration relue, conserver une instance par exécution et ne faire qu'un
`MoveNext()` par tick C éligible. `false` termine cette instance ; si le
scheduler remet l'état à zéro, repartir d'une nouvelle instance. `Run` pour
F est `void` et s'exécute d'un seul appel. L'outil ne génère que le corps :
le choix du slot, la remise à zéro des forces du héros à l'entrée F,
l'interruption de C et les autres règles du scheduler ne font pas partie de
la sortie. La carte, le slot, le numéro et les offsets source figurent en
commentaires pour la revue. Rien n'est ajouté au dispatch de production.

Ce sous-ensemble reprend des opérations du [pilote du marin 12](../sailor-12-pilot.md),
dont le corps complet de F:140 et les tests/attentes/effets sur les flags de
C:140. Il ne suffit pas à traduire ce dernier en entier : déplacement,
animation, activation d'entité et dialogue ne sont pas émis. Le C:140 porté
à la main n'est pas remplacé.

## Refus

- Seuls les programmes locaux non nuls `129–255` des slots C et F sont
  acceptés. Aucun repli vers la table locale pour un ID global.
- Le premier `FF` doit précéder la prochaine entrée distincte d'une des six
  tables ou la fin du blob. Le traducteur lit toutes les instructions jusqu'à
  ce `FF`, même si une branche les saute. Une cible doit être dans cette
  plage et au début d'une instruction ; pas de saut après le premier `FF`,
  vers un autre programme, ni vers un opérande.
- Opcode inconnu, tronqué ou non pris en charge, opérande hors plage, entrée
  manquante ou dépendance non résolue : pas de C# partiel. La ligne d'erreur
  indique le fichier, le programme et, si connu, l'offset concerné.
- Une boucle doit passer par un `00` à chaque tour possible : une attente de
  flag peut être satisfaite d'emblée, elle ne prouve pas une suspension. Si le
  graphe accessible dépasse en outre les 1 024 instructions du budget legacy,
  le programme est refusé par prudence, même si certains chemins sont plus
  courts.

Les [tests synthétiques](../../Alundra.Tests/Events/EventTranslatorTests.cs)
compilent la sortie C et F en mémoire, comparent les deux banques de flags et
le contrôle du joueur à chaque tick, et vérifient les refus et le
non-écrasement. Ils ne valident pas la recette réelle de la carte 389.

## Recenser les entrées avant de choisir un lot

Le mode `--census` complète les anciens audits : le [désassemblage de
l'intro](../intro-programs-389.txt) est propre à la carte 389, et le
[recensement historique d'opcodes](../plan-e19-sm-annexe/census.py)
regroupe par slot et index masqué, sans préserver chaque propriétaire
ni résoudre la différence local/global. La CLI réemploie le parcours
de flot de `StoryChainOpcodeAudit` et le validateur T2.1, sans émettre
de C# ni démarrer le moteur.

Depuis la racine du dépôt, fournir explicitement un export local
autorisé, pas un fichier de jeu ni un répertoire d'extraction brute :

```powershell
$export = 'C:\chemin\vers\projet-exporte'
dotnet run --project .\tools\AlundraEventTranslator -- --census $export 389
dotnet run --project .\tools\AlundraEventTranslator -- --census $export
```

Sans ID, la commande lit toutes les cartes de `Maps\world-index.json`
par ID croissant ; avec un ID, seule cette carte est ouverte. Chaque
carte requiert son `.tileMap` exporté et utilise le `.events.json` du
même nom s'il existe. L'index fournit les chemins relatifs ; le
fichier `.world` lui-même, les sprites, l'audio, l'image du disque et
les exécutables du jeu ne sont pas lus. Les entrées sont ouvertes en
lecture seule et le rapport JSON est écrit sur stdout. Une invocation
invalide renvoie `2`. Un export illisible ou structurellement invalide
(octet mal formé, ID incohérent, etc.) renvoie `1` avec un diagnostic
sur stderr et sans rapport partiel. La présence d'un rapport (`0`)
n'indique pas que tous les corps sont résolus.

- `References` conserve le calque, l'`Index` réel du record, le slot,
  l'octet complet et l'index masqué. Un même octet sur deux records ou
  slots n'est pas dédoublonné. Les propriétés absentes ou à zéro ne
  déclarent pas d'entrée ; `128` reste visible comme `NoBytecode`, et
  les octets globaux sont `GlobalNotResolved` même si la table locale a
  une entrée au même index. Le fallback local du runtime n'est pas un
  oracle de comportement global.
- `Body` distingue le compagnon absent, l'entrée hors table, l'offset
  hors blob et une entrée qui pointe dans le blob. Un offset `0`
  valide comme adresse n'est pas la preuve qu'il désigne le bon
  programme. `Translation: Candidate` signifie que le corps C/F local
  passe la validation T2.1 ; `Rejected` donne le motif. Ni ce test ni
  `EntryInBlob` ne valident l'intégration ou ne disent si le corps est
  déjà porté.
- `Origin` signale les records désactivés, le bit `0x40` absent
  (`PossibleDynamicRecord`) ou présent (`LoadFlagSet`) et les cas sans
  renseignement. Ni `IsEnabled` ni ce bit ne prouvent une naissance,
  notamment parce que la zone de chargement et l'acteur ne sont pas
  simulés.
- `UnprovenSites` relève les réaffectations de bytecode `0x40` et les
  naissances `0x2D`, `0x8A` et `0x8B` depuis les corps locaux
  adressables. Les nouvelles cibles locales lisibles de `0x40` sont
  parcourues à leur tour, sans les compter comme des références
  déclarées. Le rapport conserve le slot et l'octet source, le PC et
  la cible encodée, sans attribuer une réaffectation à un record : la
  cible réelle est l'entité logique courante. `ScanIssues` signale les
  instructions inconnues ou tronquées rencontrées. Le parcours est
  une approximation statique (dont les deux branches conditionnelles)
  et ne résout ni le dispatch natif de sprite (`0x41`), ni les
  dépendances globales, ni la faisabilité d'un chemin.

Pour vérifier la méthode **sans aucun export réel** :

```powershell
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --filter 'FullyQualifiedName~EventEntryCensusTests|FullyQualifiedName~EventTranslatorTests|FullyQualifiedName~KnownMap389ReferenceDispatches'
```

La fixture 389 reprend les propriétaires de la
[matrice de référence](../ship-intro-389.md#couverture-du-dispatch-connu-de-la-carte-389)
avec des corps sentinelles. Elle compare les 44 tuples (18 A, 7 B,
12 C, 7 F), indépendamment de l'ordre des objets dans l'export. Une
seconde fixture distingue les corps absents et illisibles, les
octets globaux, les sites dynamiques et les refus réels de T2.1. Les
[mesures sur l'export autorisé](../event-entry-census.md) sont distinctes
de ces résultats synthétiques.

Pour choisir le prochain lot, examiner d'abord les références et
sites d'une carte de l'export autorisé, recouper avec le désassemblage
et les traces versionnées, puis séparer les entrées déjà portées,
les candidats T2.1 et les corps à porter à la main. Identifier les
acteurs et les dépendances (slots, réaffectations, naissances, flags,
dialogues, cellules et ordre des passes) ; lever les corps et chemins
non résolus avant de retenir un scénario. Exiger une fixture
différentielle sans assets et une recette en jeu séparée. Un compte
de références ou de candidats ne mesure pas la couverture gameplay
et ne justifie ni le retrait de `.events.json` ni la clôture de T2.2.
