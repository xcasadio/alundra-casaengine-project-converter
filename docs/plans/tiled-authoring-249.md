# Plan agent IA — Carte 249 éditable dans Tiled

Suite du [pilote assets 249](assets-pilot-249.md), sur la même branche dédiée. Plan approuvé par l'auteur le 19/12/2026.

## Objectif

Sur Inoa intérieur, faire du document Tiled la source d'édition du terrain et des instances. Réimporter sans perdre de données, sans modifier le prefab partagé et sans demander de maintenir le `.tileMap` à la main.

## État vérifié du dépôt (19/12/2026)

- `git status --short --branch` : `xcasadio/assets-pilot-249`, arbre initial propre. Le commit `6ddc3eef` a ajouté le `.tsj` à la sortie du générateur direct.
- Le [pilote](assets-pilot-249.md#phase-0--aller-retour) documente un import disque réel d'une copie de 249 avec un TSJ candidat ; son TMJ et son PNG associés correspondent à l'export par SHA-256. Il documente aussi la perte des cellules, des placements sol/mur, de la navigation et des 15 liens prefab.
- `Alundra/Entities/Spawning/EntityRecordMapper.cs` et la phase prefab du pilote établissent que le spawn lit actuellement `XPos`/`YPos`, pas la position du marqueur. Les quatre cruches de 249 utilisent le même prefab.
- Tiled prend en charge les [propriétés de tuiles et d'objets](https://doc.mapeditor.org/en/stable/manual/custom-properties/) et les [calques de tuiles dans le format JSON](https://doc.mapeditor.org/en/stable/reference/json-map-format/).

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Pilote 249 et générateur direct uniquement ; pas de modification de l'export de référence ni de lecture du disque PS1. |
| D2 | Le marqueur Tiled pilote X/Y des entités ; `Height` reste explicite. Le prefab contient les assets partagés, pas le placement de l'instance. |
| D3 | Aucun lancement de Tiled, CasaEngine, éditeur ou jeu ; préparer la recette manuelle séparément. |
| D4 | Autonomie dans le périmètre approuvé ; travail dans `xcasadio/assets-pilot-249`, sans push ni merge. |
| D5 | Calques de terrain éditables dans Tiled, navigation dérivée et placements sol/mur conservés au réimport sans édition ni recalcul. |

## Règles d'exécution pour l'agent

- Un statut 🚧, un build et une validation ciblée par tâche ; un commit dédié et atomique au format `type(area): summary`, avec mise à jour de ce plan et de l'index si son état change. Jamais de tâche laissée 🚧.
- Ne pas indexer de modifications préexistantes. Vérifier les consommateurs avant de fixer les conversions ; ne pas arrondir silencieusement une position impossible à représenter ou ignorer une donnée manquante.
- Conserver le comportement de la chaîne historique et du pipeline ordinaire. N'effectuer aucun changement du moteur ou de ses pins dans ce plan : préférer un réimport dans le convertisseur s'appuyant sur l'importeur existant ; si cela s'avère insuffisant, documenter et bloquer le changement concerné.

## Légende des statuts

⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked

## Validation globale

- Compiler les projets de test du générateur et d'Alundra en Release si leurs chemins sont touchés. Exécuter `dotnet test alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release --filter "Category!=RealDisc&Category!=Generator"` et les tests ciblés de terrain/spawn dans `Alundra.Tests`.
- Vérifier une copie isolée de 249 et des fixtures synthétiques permanentes sans assets extraits. Distinguer la compatibilité du TSJ candidat de sa provenance historique non établie.
- Préparer une recette manuelle pour l'ouverture, l'édition et le réimport de la carte, puis le placement, le terrain, la caméra et l'audio en jeu ; ne pas l'exécuter.

---

## Phase 1 — Terrain

### ✅ T1.1 — Publier et réimporter le terrain éditable

- Objectif : rendre éditables par case hauteur, pente, surface et restrictions de passage, indépendamment du décor.
- Sources : `alundra-project-generator/Writers/TileMapWriter.cs`, `NavigationWriter`, `Alundra/Cells`, mesures T1.1 du pilote.
- Étapes :
  1. Démontrer en fixture des calques techniques masquables, avec palettes de valeurs et références Tiled valides. Réutiliser les valeurs existantes sans réinterpréter leurs bits.
  2. Réimporter ces calques via le convertisseur : reconstruire les cellules pour le champ de collision et dériver la navigation de base, sans assimiler celle-ci aux masques par entité.
  3. Conserver séparément les placements existants sol/mur par le moyen minimal vérifié, sans les rendre éditables ni les recalculer. Signaler toute donnée de conservation manquante ; ne pas exiger une édition manuelle du `.tileMap` généré.
- Validation : terrain identique sans édition, absence de calques techniques dans le rendu, pente modifiée prise en compte par le consommateur, navigation cohérente pour chaque masque vérifié, placements inchangés.
- Commit : `4da62892a541e597d8938d7d62c47b68664ee071` (`feat(assets): round trip tiled terrain`)
- Livré : deux commandes opt-in sur une copie d'un projet déjà exporté. Le lecteur Tiled du moteur résout la palette et les quatre calques masqués. Le réimport met à jour les quatre colonnes et la navigation `0x40` dans le `.tileMap` existant, sans ajouter de couche au rendu ni recalculer les placements sol/mur.
- Validation : build Release du générateur (deux avertissements préexistants), 119 tests générateur sans disque, dont cinq cas de terrain/navigation/conservation ; 19 tests `CellsCollisionFieldTests`. Le `.tileMap` de la copie de 249 comparé en JSON est identique sans édition. Le filtre Alundra plus large incluait un test non ciblé nécessitant l'export 389, absent de ce worktree ; il échoue explicitement sur cette entrée manquante. La mesure de pente réelle après réimport est en T3.1.

---

## Phase 2 — Instances

### ✅ T2.1 — Réimporter les placements et les liens prefab

- Objectif : faire du marqueur la seule source d'édition X/Y sans perdre la référence prefab, la hauteur, l'identité et les autres propriétés de l'instance.
- Sources : `EntityPrefabLinkWriter`, `Alundra/Entities/Spawning/EntityRecordMapper.cs`, `EntitySpawnFactory`, mesures T2.1 du pilote.
- Étapes :
  1. Publier une référence stable résolue au réimport, sans dupliquer les composants ou média du prefab dans Tiled.
  2. Déduire la position logique du marqueur en vérifiant la conversion existante, le point d'ancrage et les positions représentables ; préserver la hauteur explicite. Refuser avec diagnostic une position ou une référence invalide.
- Validation : deux instances restent indépendantes ; en déplacer une ne modifie ni l'autre ni le prefab ; le terrain et les placements restent intacts.
- Commit : `b38e96ec15f3136a057907481e7550b557b58ac1` (`feat(assets): round trip tiled prefab instances`)
- Livré : chaque marqueur est un point en coordonnées logiques `((XPos+1)*12, (YPos+1)*8)` ; le rectangle d'aperçu historique n'est pas une ancre réversible. `Height` demeure un octet explicite et indépendant. Le GUID est publié sur l'objet Tiled, résolu par catalogue et vérifié contre l'asset `.entity` et le lien d'origine ; l'ID et `Index` identifient l'instance. Seuls `XPos`, `YPos` et `Height` du record existant sont éditables au réimport.
- Validation : build Release du générateur (deux avertissements préexistants), 128 tests générateur sans disque et 33 tests `EntityRecordMapperTests|WorldProxySpawnInitializationTests`. La fixture à deux instances préserve l'autre record et les octets du prefab ; positions hors grille, référence manquante ou non résolue, hauteur manquante et identité altérée bloquent l'écriture.

---

## Phase 3 — Preuve sur 249

### ✅ T3.1 — Valider la réimportation de la carte réelle

- Objectif : prouver la chaîne intégrée sur une copie locale isolée, via le même chemin que les tests permanents.
- Sources : bundle 249 de référence et TSJ candidat documenté dans le pilote.
- Étapes :
  1. Réimporter sans édition : comparer les 3 120 cellules, les placements sol/mur, la navigation et les 15 liens prefab.
  2. Modifier une pente et déplacer une cruche à une position représentable. Vérifier le changement de collision à la cellule visée et le déplacement logique de la seule cruche modifiée, sans perte sur les autres données.
  3. Documenter la commande reproductible, les résultats et la recette manuelle différée. Ne pas publier les assets sources.
- Validation : identité sans édition, changements attendus et eux seuls pour l'édition contrôlée ; aucun lancement d'interface.
- Commit : `test(assets): qualify map 249 authoring round trip` ; SHA résolu depuis le dépôt par `git log -1 --format=%H --fixed-strings --grep="test(assets): qualify map 249 authoring round trip"` (un commit ne peut pas contenir son propre SHA).
- Résultats : sans édition, égalité JSON du `.tileMap` complet, dont 3 120 cellules, 964 placements mur, 1 291 placements sol, cinq calques runtime et 15 liens prefab (huit assets). La grille et le champ de collision concordent aux 3 120 cases au masque de base (`530` bloquées), distinct du masque ClassB (`585`). Après édition, le seul changement terrain est la pente `(11,21)` de `6` à `7` : collision de gauche à droite `(48,33)` → `(33,48)` px. Le spawn depuis le prefab partagé passe de `(252,392)` à `(264,400)` pour la seule cruche 19, `Height=2` conservé ; la cruche 20 reste à `(276,392)`. Le JSON complet ne diffère que de la valeur de pente et de `XPos`/`YPos` de la cruche 19. Les empreintes des prefabs et des entrées copiées de la référence restent identiques.
- Validation : builds Release des deux projets de tests ; 128 tests générateur sans disque, 53 tests Alundra (preuve réelle et filtres `CellsCollisionFieldTests|EntityRecordMapperTests|WorldProxySpawnInitializationTests`). Les cas 389 auto-ignorés ne sont pas utilisés comme preuve réelle. Aucun disque PS1 lu ni interface lancée. La compatibilité constatée du TSJ ne prouve pas sa provenance historique.

Reproduction headless (PowerShell, depuis la racine du dépôt ; deux chemins locaux à renseigner) :

```powershell
dotnet build alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release
$env:ALUNDRA_PILOT249_REFERENCE = '<racine locale du projet CasaEngine de référence>'
$env:ALUNDRA_PILOT249_TILED_CANDIDATE = '<dossier local data-extracted\data\tiled>'
$env:ALUNDRA_PILOT249_GENERATOR_DLL = (Resolve-Path 'alundra-project-generator\bin\Release\net9.0-windows\alundra-project-generator.dll').Path
dotnet test Alundra.Tests\Alundra.Tests.csproj -c Release --filter 'Category=Pilot249' --logger 'console;verbosity=normal'
```

`TiledAuthoring249QualificationTests` copie uniquement les fichiers nécessaires dans un temporaire qu'il supprime.
Il vérifie les SHA-256 du `.tmj` et du PNG associés au TSJ candidat face à la référence, puis invoque les mêmes
commandes `--prepare-tiled-249` et `--reimport-tiled-249` que la procédure utilisateur. L'absence des trois variables
signale un test ignoré ; une configuration partielle est une erreur.

Recette manuelle différée, après autorisation d'ouvrir les applications, sur une **nouvelle copie complète** :

1. Vérifier que le TSJ graphique et le PNG sont présents ; lancer `--prepare-tiled-249`, ouvrir `Inoa (inner)-249.tmj` dans Tiled, puis contrôler le décor, les quatre calques masqués et leurs [palettes typées](../formats/terrain-surface.md).
2. Afficher `Terrain Slope`, passer la case `(11,21)` du profil `X-` au profil `X+` et déplacer le point de la cruche 19 de `(252,392)` à `(264,400)` sans changer `Height=2`, `Index` ni `PrefabAssetId`. Sauvegarder en JSON avec tableaux de GID, puis lancer `--reimport-tiled-249` sur la copie.
3. Dans l'éditeur et en jeu, vérifier que seuls la pente et ce placement changent : parcourir la pente dans les deux sens, contrôler les obstacles et le tri du sol/mur, retrouver les trois autres cruches inchangées, vérifier le cadrage et le suivi caméra ainsi que l'effet 27 de l'animation 2. Ne tirer de conclusion sur le rendu et l'audio qu'après cette recette.

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O2 | Compatibilité et provenance du TSJ candidat distinctes ; la production directe depuis le disque est hors périmètre. | T3.1 |
| O3 | Recette visuelle, caméra et audio différée. | T3.1 |

## Hors périmètre

- Déploiement sur les autres cartes, changement du moteur, du convertisseur historique ou du chantier Yarn.
- Modification de l'export de référence, lecture du disque PS1, publication d'assets extraits ou lancement d'interface.
