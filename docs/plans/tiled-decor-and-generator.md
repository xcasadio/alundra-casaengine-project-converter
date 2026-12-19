# Plan agent IA — Décor Tiled et intégration au générateur

Suite du [pilote 249](tiled-authoring-249.md), sur la même branche dédiée. Plan approuvé par l'auteur le 19/12/2026.

## Objectif

Pouvoir repeindre le décor dans Tiled sans perdre le terrain, la navigation ou les instances ; qualifier le même flux sur une deuxième carte avant de l'intégrer au générateur direct en mode opt-in.

## État vérifié du dépôt (19/12/2026)

- `git log -1` : `7eedf65c` sur `xcasadio/assets-pilot-249`.
- `alundra-project-generator/Program.cs:9` expose les deux commandes spécifiques à 249 ; `Writers/TiledAuthoring249.cs:136` vérifie le décor mais ne réimporte pas ses modifications.
- La [recette du pilote](tiled-authoring-249.md) a validé le terrain et les placements d'instances ; une retouche de décor n'en faisait pas partie.
- Changements préexistants : `Alundra/Maps/WorldProxy.cs`, `Alundra.Tests/Transitions/WarpArrivalTests.cs`, `docs/plans/tiled-authoring-249.md` et la ligne de ce pilote dans `ai-agent/README.md`. Ne pas les indexer ni les modifier.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Ordre demandé : décor de 249, deuxième carte plus exigeante, intégration au générateur direct. Pas de déploiement sur 483 cartes. |
| D2 | Investigation audio suspendue. Pas de changement moteur, de pin ni du convertisseur historique. |
| D3 | Exécution autonome après approbation, sur copies isolées et fixtures ; pas de modification de la référence ou de la copie de recette existante. |
| D4 | Qualifier sans interface ; la recette du nouveau décor en jeu reste distincte. Ne pas lire d'image disque pour ce chantier. |

## Règles d'exécution pour l'agent

- Branche `xcasadio/assets-pilot-249`, jamais `main`. Une tâche à la fois, statut 🚧 avant travail puis ✅, 🧪 ou ⚠️ et note de validation ; ne pas laisser 🚧.
- Un commit atomique par tâche avec plan et tests, message anglais `type(area): summary` et trailer Copilot. Indexer seulement les fichiers ou hunks de la tâche. Aucun push ni merge.
- Build Release pour toute modification de code. Si le comportement n'est pas prouvé sur le périmètre annoncé, le signaler et bloquer la tâche dépendante ; ne pas remplacer une preuve réelle par une fixture.

## Légende des statuts

⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked

## Validation globale

- `dotnet test alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release --filter "Category!=RealDisc&Category!=Generator"` et qualifications Alundra ciblées adaptées aux deux cartes.
- Sans édition : égalité du `.tileMap` complet. Avec édition : vérifier la cellule visée et l'absence de pertes collatérales, notamment terrain, navigation, placements sol/mur et liens prefab. Faire échouer les modifications non prises en charge de façon explicite.

## Phase 1 — Décor

### ✅ T1.1 — Réimporter les cases de décor de 249

- Objectif : appliquer une retouche de tuile dans un calque graphique existant.
- Sources : `Writers/TiledAuthoring249.cs`, l'importeur Tiled existant et la qualification `TiledAuthoring249QualificationTests`.
- Étapes :
  1. Conserver la correspondance entre GID, tileset et tuile runtime ; préciser les cases vides, orientations et cas non pris en charge, sans changer la composition des calques.
  2. Qualifier le réimport sans édition puis avec une retouche ciblée sur la copie réelle de 249 ; compléter par des tests permanents sans données extraites.
- Validation : seule la case graphique voulue change ; zéro dérive sur le terrain, la navigation, les zones, les placements et les instances. La visibilité en jeu requiert la recette dédiée.
- Commit : `feat(assets): reimport tiled decor cells` (SHA : `git log -1 --format=%H --fixed-strings --grep="feat(assets): reimport tiled decor cells"`).
- Livré : peinture, remplissage et effacement des cases des calques graphiques existants. L'importeur résout chaque GID dans le tileset graphique d'origine ; le GID `0` devient `-1` côté runtime. Les transformations (miroirs et rotations), GID invalides ou issus de la palette, et changements de composition des calques sont refusés avant écriture. Les images et tilesets ne sont pas éditables par ce flux.
- Preuve 249 : le test réel `Category=Pilot249` utilise les trois variables et la reproduction du [pilote](tiled-authoring-249.md#phase-3--preuve-sur-249) (`ALUNDRA_PILOT249_REFERENCE` = dossier `alundra-project` local ; `ALUNDRA_PILOT249_TILED_CANDIDATE` = `data-extracted\data\tiled`). Il compare les SHA-256 du TMJ et du PNG au lot candidat, puis utilise son TSJ compatible, sans en déduire sa provenance historique. Avec `--prepare-tiled-249` puis `--reimport-tiled-249`, le `.tileMap` complet est identique sans édition. La seule différence après peinture est `Render_0` `(0,0)` : GID `14 → 1`, tuile runtime `13 → 0` ; rétablir le GID rétablit le JSON complet. Les 3 120 cellules, 964 placements mur, 1 291 placements sol, zones, navigation et 15 liens prefab restent intacts ; le chargement runtime et la qualification pente/cruche existante passent.
- Validation : builds Release des deux projets de tests ; 134 tests générateur (`Category!=RealDisc&Category!=Generator`) et 53 tests Alundra (`Category=Pilot249|FullyQualifiedName~CellsCollisionFieldTests|FullyQualifiedName~EntityRecordMapperTests|FullyQualifiedName~WorldProxySpawnInitializationTests`). Recette visuelle en jeu non exécutée.

## Phase 2 — Deuxième carte

### ⏳ T2.1 — Qualifier un flux commun sur une deuxième carte

- Objectif : sortir des hypothèses propres à 249 sans généraliser à l'ensemble du jeu.
- Sources : exports locaux vérifiés et commandes du pilote.
- Étapes :
  1. Choisir une carte réelle présentant un relief plus varié et des prefabs différents ; documenter les mesures qui la distinguent et vérifier son bundle Tiled.
  2. Introduire une sélection explicite de carte au lieu d'un chemin codé en dur, conserver les commandes 249 déjà documentées, et exercer le même parcours sur les deux cartes.
- Validation : identité sans édition ; retouches contrôlées du décor, du relief et d'une instance, indépendantes les unes des autres. Les références invalides et cartes hors périmètre sont diagnostiquées.
- Commit : `feat(assets): qualify a second tiled authoring map`

## Phase 3 — Générateur direct

### ⏳ T3.1 — Intégrer la publication éditable au générateur

- Objectif : rendre le flux accessible à partir de la génération directe, sur demande explicite pour les cartes qualifiées, sans changer une génération ordinaire.
- Sources : `alundra-project-generator/Program.cs`, `TileMapWriter`, la chaîne de publication du générateur et ses fixtures.
- Étapes :
  1. Appeler la préparation à l'étape où les assets dont elle dépend ont été publiés ; réutiliser la méthode commune et documenter l'opt-in.
  2. Prouver sur fixture la publication suivie d'un réimport et l'invariance hors opt-in ; vérifier qu'une nouvelle génération ne remplace pas silencieusement une carte éditée.
- Validation : builds et tests ciblés, cas opt-in et non opt-in, résultat réel sans prétendre avoir généré depuis un disque.
- Commit : `feat(assets): integrate opt-in tiled authoring into generator`

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Deuxième carte à sélectionner à partir des bundles locaux mesurés. | T2.1 |
| O2 | Recette visuelle du décor retouché sur les cartes qualifiées. | T1.1, T2.1 |

## Hors périmètre

- Déploiement global, audio, modification des autres chantiers, réécriture moteur, publication de données extraites.
