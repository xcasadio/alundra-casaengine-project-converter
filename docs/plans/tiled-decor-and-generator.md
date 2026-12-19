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
- Commit : `2acf8025baea51bfea3d232683b5087f7835df68` (`feat(assets): reimport tiled decor cells`).
- Livré : peinture, remplissage et effacement des cases des calques graphiques existants. L'importeur résout chaque GID dans le tileset graphique d'origine ; le GID `0` devient `-1` côté runtime. Les transformations (miroirs et rotations), GID invalides ou issus de la palette, et changements de composition des calques sont refusés avant écriture. Les images et tilesets ne sont pas éditables par ce flux.
- Preuve 249 : le test réel `Category=Pilot249` utilise les trois variables et la reproduction du [pilote](tiled-authoring-249.md#phase-3--preuve-sur-249) (`ALUNDRA_PILOT249_REFERENCE` = dossier `alundra-project` local ; `ALUNDRA_PILOT249_TILED_CANDIDATE` = `data-extracted\data\tiled`). Il compare les SHA-256 du TMJ et du PNG au lot candidat, puis utilise son TSJ compatible, sans en déduire sa provenance historique. Avec `--prepare-tiled-249` puis `--reimport-tiled-249`, le `.tileMap` complet est identique sans édition. La seule différence après peinture est `Render_0` `(0,0)` : GID `14 → 1`, tuile runtime `13 → 0` ; rétablir le GID rétablit le JSON complet. Les 3 120 cellules, 964 placements mur, 1 291 placements sol, zones, navigation et 15 liens prefab restent intacts ; le chargement runtime et la qualification pente/cruche existante passent.
- Validation : builds Release des deux projets de tests ; 134 tests générateur (`Category!=RealDisc&Category!=Generator`) et 53 tests Alundra (`Category=Pilot249|FullyQualifiedName~CellsCollisionFieldTests|FullyQualifiedName~EntityRecordMapperTests|FullyQualifiedName~WorldProxySpawnInitializationTests`). Recette visuelle en jeu non exécutée.

## Phase 2 — Deuxième carte

### ✅ T2.1 — Qualifier un flux commun sur une deuxième carte

- Objectif : sortir des hypothèses propres à 249 sans généraliser à l'ensemble du jeu.
- Sources : exports locaux vérifiés et commandes du pilote.
- Étapes :
  1. Choisir une carte réelle présentant un relief plus varié et des prefabs différents ; documenter les mesures qui la distinguent et vérifier son bundle Tiled.
  2. Introduire une sélection explicite de carte au lieu d'un chemin codé en dur, conserver les commandes 249 déjà documentées, et exercer le même parcours sur les deux cartes.
- Validation : identité sans édition ; retouches contrôlées du décor, du relief et d'une instance, indépendantes les unes des autres. Les références invalides et cartes hors périmètre sont diagnostiquées.
- Commit : `a22366fc28e4aef7426b3921cd1c9ac560afc4d2` (`feat(assets): qualify a second tiled authoring map`).
- Carte retenue : `5`, Overworld 1,0 (52 × 60, cinq calques graphiques contre quatre pour 249). Elle a 14 valeurs distinctes de pente contre 3, 11 hauteurs distinctes (1–15) contre 8 (0–7), 1 730 placements mur contre 964 et 2 662 sol contre 1 291. Ses 17 liens pointent vers 13 prefabs distincts (12 absents de 249), contre 15 liens vers 8 prefabs pour 249. Le TMJ et le PNG de référence concordent par SHA-256 avec `map_5.tmj` et `map_5_tileset.png` du lot candidat. Le TSJ candidat absent de l'export est accepté sans avertissement, avec 473 tuiles 24 × 16, 16 colonnes et une image 384 × 480 ; le flux ne prouve pas sa provenance historique.
- Flux commun : `--prepare-tiled <mapId> <copiedProjectDir>` et `--reimport-tiled <mapId> <copiedProjectDir>`, choix limité à `5` et `249` via le catalogue `maps.json`, anciens alias 249 inchangés. La carte 389 est refusée ; les références invalides et GID hors périmètre laissent le `.tileMap` intact.
- Preuve 5 (finale, après durcissement en T3.1) : aller-retour sans édition identique jusque dans les octets, comme 249. Chaque édition est isolée et son annulation restaure le JSON complet : `Render_1` `(0,0)` GID `0 → 1` (tuile `-1 → 0`) ; pente `(36,7)` `68 → 70`, hauteur échantillonnée gauche/droite `(32,32) → (32,17)` px, navigation inchangée (`223` cases bloquées en base, `931` ClassB) ; objet 20 `(900,424) → (912,432)`, `Height=12` conservé. Empreintes des sources et des prefabs copiés inchangées. Sur 249, la pente et le déplacement sont également vérifiés séparément par diff complet.
- Validation : builds Release des deux projets de tests ; 134 tests générateur sans disque, 54 tests Alundra avec le filtre T1.1 augmenté de `|Category=TiledAuthoringReal` et les mêmes variables de reproduction. Les deux tests réels ont été exécutés, sans interface ni disque PS1.

## Phase 3 — Générateur direct

### ✅ T3.1 — Intégrer la publication éditable au générateur

- Objectif : rendre le flux accessible à partir de la génération directe, sur demande explicite pour les cartes qualifiées, sans changer une génération ordinaire.
- Sources : `alundra-project-generator/Program.cs`, `TileMapWriter`, la chaîne de publication du générateur et ses fixtures.
- Étapes :
  1. Appeler la préparation à l'étape où les assets dont elle dépend ont été publiés ; réutiliser la méthode commune et documenter l'opt-in.
  2. Prouver sur fixture la publication suivie d'un réimport et l'invariance hors opt-in ; vérifier qu'une nouvelle génération ne remplace pas silencieusement une carte éditée.
- Validation : builds et tests ciblés, cas opt-in et non opt-in, résultat réel sans prétendre avoir généré depuis un disque.
- Commit : `feat(assets): integrate opt-in tiled authoring into generator` (SHA du commit courant : `git log -1 --format=%H --fixed-strings --grep="feat(assets): integrate opt-in tiled authoring into generator"`).
- Livré : `--tiled-authoring <mapId>` (`5` ou `249`) publie une seule carte après `Phase3.PrefabLinks`, à partir de la méthode de préparation commune. La phase doit être au moins 3, et le filtre `--maps`, s'il existe, doit inclure la carte. Sans opt-in il n'y a ni phase, ni compteur de publication. Un projet éditable est protégé avant toute écriture, même en génération ordinaire qui exclut la carte : la phase 0 réinitialiserait tout de même le catalogue.
- Conservation : le moteur ne soumet un placement au tri sol/mur que si la tuile chargée correspond à son GID d'origine (`WallPlacementOverlay.Apply` / `ApplyFloor`). La qualification a donc été affinée : `Render_0` `(0,0)` de la carte 5 (GID `170`) est un placement sol et son édition est refusée sans écriture ; la case libre `Render_1` `(0,0)` ci-dessus est utilisée pour la preuve positive. La retouche 249 est hors placement et reste valide.
- Preuve permanente : `Generator_authoring_publication_is_opt_in_round_trips_and_protects_edited_output` exécute les writers carte, métadonnées, navigation et liens prefab avec des modèles synthétiques. Entre générations ordinaire et opt-in, seule la `.tmj` sélectionnée diffère et les deux fichiers de palette sont ajoutés ; l'autre carte, les assets runtime et le catalogue sont identiques octet pour octet. Réimport sans édition identique puis édition d'une seule case du `.tileMap`. La CLI de génération, avec une image volontairement inexistante, protège l'arbre complet avant même de chercher l'image ; elle le protège encore sans les deux fichiers de palette et avec un filtre qui exclut la carte éditée.
- Validation finale : 145 tests générateur sans disque et 54 tests Alundra, dont les deux preuves sur copies réelles. Aucune génération depuis un disque ni recette visuelle n'a été exécutée.

```powershell
dotnet build alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release
dotnet test alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release --no-build --filter 'Category!=RealDisc&Category!=Generator'
dotnet build Alundra.Tests\Alundra.Tests.csproj -c Release
# Variables ALUNDRA_PILOT249_* : voir T1.1 et la reproduction du pilote.
dotnet test Alundra.Tests\Alundra.Tests.csproj -c Release --no-build --filter 'Category=Pilot249|Category=TiledAuthoringReal|FullyQualifiedName~CellsCollisionFieldTests|FullyQualifiedName~EntityRecordMapperTests|FullyQualifiedName~WorldProxySpawnInitializationTests'
```

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O2 | Recette visuelle du décor retouché sur les cartes qualifiées. | T1.1, T2.1 |

## Hors périmètre

- Déploiement global, audio, modification des autres chantiers, réécriture moteur, publication de données extraites.
