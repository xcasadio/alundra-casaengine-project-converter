# Plan agent IA — Premier lot d'extension Tiled

Suite de la [recette du décor sur 249 et 5](tiled-decor-and-generator.md), sur la branche pilote. Plan approuvé par l'auteur le 19/12/2026.

## Objectif

Stabiliser le démarrage de recette et la vérification des palettes, étendre l'édition aux cartes qualifiées du premier lot, puis établir une règle reproductible pour les lots suivants.

## État vérifié du dépôt (19/12/2026)

- `git log -1` : `946ad533` sur `xcasadio/assets-pilot-249`. `Writers/TiledAuthoring.cs:16` limite les commandes à 5 et 249.
- Le correctif de `PlayerStart` et son test existent dans les modifications locales de `Alundra/Maps/WorldProxy.cs` et `Alundra.Tests/Transitions/WarpArrivalTests.cs`. Les notes de recette dans `docs/plans/tiled-authoring-249.md` et `docs/plans/tiled-decor-and-generator.md`, et leurs lignes d'index, sont également modifiées localement.
- `alundra-project-generator/AssetVerifier.cs` renseigne `Verify.TilemapPngsMissingWrapper`. Le rapport de recette de la génération réelle de 249 attribue une occurrence au PNG de palette technique.
- L'inventaire local `recette-decor-5-249/inventaire-cartes.csv` couvre 483 cartes. Les lignes 324, 112 et 479 donnent respectivement zéro placement protégé ; 2 508 cases occupées éditables ; 4 398 cases protégées et zéro case occupée éditable.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Stabiliser d'abord, vérifier le lot de trois cartes ensuite, puis documenter et préparer l'extension par lots à partir de l'inventaire. Ne pas activer les 483 cartes en masse. |
| D2 | Les placements sol/mur restent protégés. La palette Tiled est un asset d'édition, pas une texture runtime à cataloguer. |
| D3 | Les recettes sont faites dans des copies isolées avec captures ciblées locales ; ni l'export de référence ni la copie de recette utilisateur ne sont modifiés. |
| D4 | Audio, convertisseur historique, moteur et pins hors périmètre. Pas de push ni fusion. |

## Règles d'exécution pour l'agent

- Un statut 🚧, un build et une validation ciblée par tâche ; un commit atomique `type(area): summary` avec trailer Copilot et mise à jour du plan.
- Intégrer uniquement le correctif de départ local et son test en T1.1. Ne pas indexer les notes de recette existantes ni leurs modifications d'index ; indexer uniquement la nouvelle ligne de ce plan.
- Ne garder dans la liste CLI que les cartes effectivement qualifiées ; bloquer avec preuve lorsqu'un prérequis réel manque.

## Légende des statuts

⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked

## Validation globale

- Builds Release d'Alundra et du générateur ; suites générateur sans disque, régressions de départ et qualifications des cartes.
- Sans édition : `.tileMap` identique. Avec édition : seule la cellule visée change. Une retouche protégée échoue et laisse le fichier original intact.
- Captures avant/après au même cadrage pour chaque nouvelle carte ; aucune diffusion d'assets ou de captures hors de la machine.

## Phase 1 — Stabilisation

### ✅ T1.1 — Intégrer le démarrage direct

- Objectif : utiliser le `PlayerStart` de la carte si aucun portail ou chargement ne fournit une arrivée.
- Sources : correctif local de `WorldProxy` et `WarpArrivalTests`, utilisé pour les recettes.
- Étapes : vérifier et intégrer ce correctif ; consolider les cas de départ normal, de repli et de priorité à l'arrivée.
- Validation : départ dans une carte non initiale, nouvelle partie et arrivée explicite sans régression.
- Commit : `fix(gameplay): respect the authored player start`
- SHA : `2d929536`.
- Résultat : `dotnet build Alundra.Tests/Alundra.Tests.csproj -c Release --no-restore` réussi (62 avertissements, zéro erreur). `dotnet vstest tests/Alundra.Tests.dll --TestCaseFilter:"FullyQualifiedName~WarpArrivalTests|FullyQualifiedName~WorldProxyGlobalFreezeTests"` sur copie de l'export : 11/11. Le départ réel de 389 reste `(804,952,0)`, le départ de 390 suit le `PlayerStart` fractionnaire ou les constantes en son absence, et le portail 389 → 390 prend le dessus sur un `PlayerStart` divergent.

### ✅ T1.2 — Distinguer la palette d'édition des textures runtime

- Objectif : ne plus signaler l'absence de wrapper pour le vrai PNG de palette, sans masquer les PNG runtime orphelins.
- Sources : `AssetVerifier.cs`, `Writers/TiledAuthoring.Generation.cs`, export phase 3 de 249.
- Étapes : vérifier la référence TMJ/TSJ et le rôle de la palette avant l'exemption ; tester le cas légitime et les PNG runtime ou ressemblants non exemptés.
- Validation : compteur palette corrigé, autres diagnostics préservés ; vérifier le chemin réel du vérificateur sur une recette disponible ou indiquer précisément la limite de preuve.
- Commit : `fix(assets): exclude verified Tiled palettes from runtime wrapper checks`
- SHA : `295174d2`.
- Résultat : build et 151 tests générateur sans disque en Release (`dotnet test ... -c Release --no-restore --filter "FullyQualifiedName!~RealDisc&FullyQualifiedName!~GeneratorEndToEndTests"`). Export neuf avec le CUE France documenté : `dotnet $gen $cue $sortie --phase 3 --maps 249 --tiled-authoring 249` ; `Verify` PASSED, 17 057 chargés, 107 présences contrôlées et zéro erreur. Six avertissements inchangés ; seule l'alerte palette disparaît (`Verify.TilemapPngsMissingWrapper` absent). Une seule `.tileMap` publiée ; `--reimport-tiled 249` sans édition conserve le SHA-256 `f2d5336b4ccbf583d80c257ed84f55c184f7ba7c6e9d692bd39abd46cf18f019`. L'extracteur existant charge toutefois les données communes du disque et des cartes en mémoire avant le filtre de publication.

## Phase 2 — Premier lot

### ✅ T2.1 — Qualifier 324, 112 et 479

- Objectif : couvrir une carte sans placements, un remplacement de tuile occupée, et une carte dense où seules les cases libres sont éditables.
- Sources : exports locaux et inventaire précédent ; recette et preuves pour 249 et 5 comme référence.
- Étapes :
  1. Vérifier les bundles ; comparer un réimport sans édition et une retouche en jeu sur chaque copie.
  2. Pour les cartes avec placements, tenter une retouche protégée et vérifier l'absence d'écriture.
  3. Ajouter au flux opt-in uniquement les cartes dont les contrôles passent. Préserver les commandes et comportements des deux cartes précédentes.
- Validation : preuves headless permanentes, captures avant/après et périmètre des contrôles explicite.
- Commit : `feat(assets): qualify the first Tiled map expansion batch`
- SHA : `d75aa15b`.
- Résultat : `--prepare-tiled` puis `--reimport-tiled` communs sur les trois copies (TMJ/PNG concordants avec le lot candidat, TSJ compatible ajouté). Chaque no-op conserve tous les octets ; le JSON après édition diffère sur une seule case graphique, les prefabs liés sont inchangés. Refus sans écriture pour un placement mur et un sol sur 112 et 479 ; les deux listes de 324 sont vides.
- Captures du backbuffer à 960 × 720, update 120, même cadrage ; deux exécutions donnent les mêmes SHA-256 PNG. `324-jeu-{avant,apres}.png` : `Render_0 (41,30)`, GID `31 → 32`, 2 151 pixels ; `112-jeu-{avant,apres}.png` : `Render_0 (26,30)`, `33 → 34`, 2 529 pixels ; `479-jeu-{avant,apres}.png` : `Render_1 (26,10)`, `0 → 291`, 3 384 pixels. Toutes les différences restent dans la tuile projetée. Captures, recettes, hashes et limites dans `recette-extension-tiled/rapport.md` (dossier de session local, non versionné). Aucun parcours exhaustif ni recertification audio.
- Release : 157 tests générateur sans disque ; 313 tests Alundra sur copie de l'export et les annexes de test (`dotnet vstest tests/Alundra.Tests.dll --TestCaseFilter:"FullyQualifiedName~Alundra.Tests.Maps|FullyQualifiedName~WarpArrivalTests|FullyQualifiedName~TileMapDepth"`), dont les qualifications réelles 249 et 5. Les seules cartes CLI sont 5, 112, 249, 324 et 479 ; les alias 249 restent utilisables.

## Phase 3 — Extension par lots

### ✅ T3.1 — Classer les cartes restantes et définir le seuil de promotion

- Objectif : transformer l'inventaire en lots ordonnés et rendre la promotion d'une carte vérifiable.
- Sources : inventaire local et résultats du premier lot.
- Étapes : distinguer les cartes qualifiées, les cartes à remplacement possible et les cartes limitées aux cases vides non protégées ; préparer des lots représentatifs avec contrôle minimum et critère d'arrêt.
- Validation : 483 IDs uniques et couverture sans double comptage ; distinguer inventaire statique, qualification et activation CLI. Aucun lot non qualifié ne devient éditable.
- Commit : `docs(assets): define staged Tiled map qualification`
- Résultat : builds Release finaux réussis. `python classer.py $inventaire $sourceAllowlist $preuves` produit 483 IDs uniques et des classes disjointes. Un contrôle indépendant du CSV et `--prepare-tiled` sur chacun des neuf IDs proposés confirment les neuf refus et l'absence d'activation. Aucun changement de l'allowlist dans cette tâche.

#### Classement et ordre des prochaines recettes

Le classement reprend l'inventaire SHA-256 `b4e55e39c9a98d91c649f192b96fda01aac95c7bae6479f36b0c4cacc6d2afa5`, sans relancer la génération. Une ligne par ID `0–482` ; versions après chaque lot dans `recette-tiled-l3-l4/classement-l3.csv` et `classement-l4.csv` (locaux, non versionnés). La classe **qualifiée** prend le pas sur les classes statiques ; un contrôle statique ou une recette en échec peut bloquer une carte malgré des fichiers présents.

| Classe exclusive | Nombre | Interprétation |
|---|---:|---|
| Qualifiée et activée | 13 | 1, 5, 42, 112, 142, 211, 249, 321, 324, 401, 404, 477, 479 ; preuve de réimport et en jeu. 324 est la seule sans placements mur/sol. |
| Remplacement possible sur inventaire | 376 | Au moins une tuile occupée hors placements ; carte non activée. |
| Remplissage seul sur inventaire | 93 | Seulement des cases vides non protégées ; carte non activée. |
| Bloquée | 1 | 11 : preuve visuelle absente au cadrage natif ; aucune exception statique relevée. |

| Lot | Cartes dans l'ordre | Échantillonnage |
|---|---|---|
| L2 (activé) | 477, 211, 1 | Remplacements : 72, 2 435, 5 037 cellules protégées. |
| L3 (activé) | 401, 142, 42 | Remplissages : 491, 3 192, 4 055 cellules protégées. |
| L4 (partiel) | 404 et 321 activées ; 11 bloquée | Plus petit atlas restant (32 entrées), plus grand (852), puis plus de prefabs liés (38). |

L2 et L3 prennent le minimum, la médiane haute et le maximum par tri `(cellules protégées, ID)`. L4 exclut les cartes déjà retenues ; en cas d'égalité, l'ID inférieur passe en premier. Une carte telle que 11 (zone de debug) reste un cas limite, sans garantie de lancement direct.

**Seuil de promotion, par carte :** sur copie isolée, prouver la correspondance TMJ/PNG et la résolution du TSJ, puis le no-op octet pour octet ; effectuer une retouche non protégée adaptée à sa classe et vérifier le diff JSON complet et les hashes des prefabs. Vérifier le refus sans écriture pour chaque famille de placements présente. Au même cadrage en jeu, obtenir deux PNG lisibles qui ne diffèrent que sur la tuile visée, avec pose joueur/caméra identique. Exécuter les tests Release du générateur et les régressions 249/5 ; mettre à jour la liste CLI uniquement pour les cartes qui passent. En cas d'obstacle (pas de scène jouable, tileset absent, diff hors tuile ou placement altéré), consigner le diagnostic et arrêter la qualification de cette carte ; ne pas contourner le contrôle ni promouvoir le lot en bloc.

### ✅ L2 — Qualifier 477, 211 et 1

Une copie isolée par carte : TMJ et PNG concordants avec le lot candidat, TSJ compatible, `--prepare-tiled` puis `--reimport-tiled` sans édition identique à l'octet près. Après remplacement, le JSON entier correspond à l'original avec une seule valeur graphique changée ; les prefabs liés sont inchangés (0, 5 et 6). Les essais sur un placement mur et un placement sol par carte sont refusés sans écriture.

| Carte | Retouche sur `Render_0` | Pixels modifiés dans la tuile, backbuffer 960 × 720 |
|---|---|---:|
| 477 — Continue Screen | `(9,8)`, GID `46 → 44` | 3 141 |
| 211 — Inoa (inner) | `(35,31)`, GID `12 → 73` | 1 701 |
| 1 — Overworld 0,0 | `(26,51)`, GID `608 → 620` | 3 456 |

La scène exportée de 477 se lance avec le runtime existant en ajustant la configuration du projet et le `PlayerStart` de sa copie. Le premier essai, `(14,15)`, ne donnait aucun diff visible ; `(9,8)` est dans le cadre mesuré. La preuve porte sur son décor, pas sur le parcours Continue ni sur la navigation. Les captures, commandes, hashes et limites sont dans `recette-tiled-l2/rapport.md` (local, non versionné).

Validation Release : 163 tests générateur sans disque, dont les cas L2 d'opt-in, de no-op, de remplacement et de protection ; 313 tests Alundra ciblés sur copie, dont les réimports 249/5. Les six captures reproduites via la CLI finale ont les mêmes SHA-256. Aucun ID L2 non qualifié ; les six IDs de L3/L4 restent refusés. Aucun disque lu ni projet régénéré.

### ✅ L3 — Qualifier les remplissages de 401, 142 et 42

Copies isolées : TMJ/PNG concordants par SHA-256 avec les candidats, TSJ compatible. `--prepare-tiled` puis `--reimport-tiled` laissent le `.tileMap` identique sans édition. Pour les trois remplissages, le diff intégral ne touche qu'une valeur graphique de `Render_1` ; les empreintes des prefabs (0, 8, 9) sont conservées, et les deux essais protégés (mur et sol) sont rejetés sans écriture pour chaque carte.

| Carte | Case et GID | Pixels RVB modifiés dans la tuile, backbuffer 960 × 720 |
|---|---|---:|
| 401 | `(25,23)`, `0 → 156` | 3 375 |
| 142 | `(26,30)`, `0 → 188` | 1 728 |
| 42 | `(27,30)`, `0 → 151` | 3 132 |

PNG au même cadrage et à la même pose, empreintes identiques lors de la répétition avec la CLI Release. Les onze IDs passent l'opt-in ; L4 reste refusé à ce stade. Release : 170 tests générateur sans disque, 313 tests Alundra ciblés sur copie dont 5/249. Preuves et commandes locales dans `recette-tiled-l3-l4`.

### ✅ L4 — Activer les extrêmes d'atlas ; laisser 11 bloquée

Avec le même protocole, les trois bundles sont compatibles ; aucun octet changé au no-op, diff JSON intégral limité à une case et empreintes prefab conservées. Un essai par famille de placements (mur/sol) est refusé sans écriture sur chaque carte.

| Carte | Atlas ; prefabs | Retouche | Preuve visuelle |
|---|---|---|---|
| 404 | 384 × 32, 32 tuiles ; 2 | `Render_1 (15,16)`, GID `0 → 8` | 2 880 pixels dans la tuile ; activée. |
| 321 | 384 × 864, 852 tuiles ; 3 | `Render_0 (23,24)`, GID `620 → 839` | 3 456 pixels dans la tuile ; activée. |
| 11 | 384 × 640, 636 tuiles ; 38 | `Render_0 (7,59)`, GID `282 → 284` | 0 pixel ; bloquée, sans substitution. |

La scène de 11 charge avec son `PlayerStart` et sa caméra d'origine. Ses deux seules cases occupées hors placements, `(7,59)` et `(8,59)`, se projettent hors du backbuffer 960 × 720 au cadrage natif mesuré. Aucun déplacement forcé, modification de scène ni recadrage artificiel. Les deux captures identiques sont un constat négatif, pas une qualification.

Les captures de 404 et 321 ont les mêmes empreintes à la répétition avec la CLI Release. Les 13 IDs actifs passent l'opt-in, y compris les huit de la base ; 11 est refusée par `--prepare-tiled`, `--reimport-tiled` et `--tiled-authoring`. Release : 175 tests générateur sans disque, 313 tests Alundra ciblés sur copie dont 5/249. Preuves et limites dans `recette-tiled-l3-l4/rapport.md`.

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 (clos) | 324, 112 et 479 vérifiées au réimport et en jeu, puis activées. | T2.1 |
| O2 (bloqué) | 11 : aucune des deux cibles de remplacement n'est dans le cadre natif mesuré ; preuve visuelle requise avant toute activation. | L4 |

## Hors périmètre

- Modification des placements protégés, de l'audio ou du moteur ; reconversion ou activation globale.
