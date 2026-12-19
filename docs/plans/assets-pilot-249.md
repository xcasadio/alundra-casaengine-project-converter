# Plan agent IA — Pilote assets 249

Les décisions ci-dessous ont été approuvées par le propriétaire le 19/12/2026.

## Objectif

Évaluer sur Inoa intérieur, carte 249, l'aller-retour Tiled, puis les contrats de terrain et de prefab, sans extrapoler une fixture synthétique à la carte réelle.

## État vérifié du dépôt (19/12/2026)

- `git rev-parse HEAD`, `git rev-parse main` et `git merge-base HEAD main` : `b7c4f7cbf6577ce3f323bc769b5ab2b38b34a51b` ; branche dédiée `xcasadio/assets-pilot-249`, arbre initial propre (`git status --porcelain=v1`).
- À la base `b7c4f7cb`, `alundra-project-generator/Writers/TileMapWriter.cs` écrit le `.tmj` puis appelle `EditorAssetImportService.ImportTiledMapContent` avec un tileset construit en mémoire et les octets PNG, sans sérialiser le `.tsj`.
- L'export local de référence contient sous `Maps/Inoa/Inoa (inner)-249/tilemap` un `.tmj`, un `.tileMap`, un `.tileset`, une `.texture` et un PNG, mais aucun `.tsj`. Sa provenance n'est pas établie.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Carte pilote 249, Inoa intérieur ; générateur direct seulement, sans exécuter le convertisseur historique. |
| D2 | Aucun lancement de Tiled, CasaEngine, éditeur ou jeu ; documenter la recette visuelle à réaliser ultérieurement. |
| D3 | Export local de référence en lecture seule ; ne copier que le nécessaire dans un temporaire isolé et ne publier ni asset ni texte brut. Ne pas lire d'image disque. |
| D4 | Ce plan est exceptionnellement placé dans `docs/plans` et indexé dans `ai-agent/README.md`. |
| D5 | Terrain et prefab : tout nouveau contrat ou changement moteur exige d'abord la preuve du manque et la validation du choix. Le propriétaire demande le 19/12/2026 de poursuivre les mesures indépendantes de T1.1 et T2.1 même si T0.1 reste bloquée. |
| D6 | Une correction minimale du round-trip du générateur direct est permise si les formats existants suffisent ; pas de modification des dépendances, du moteur, de Yarn/C# ni du convertisseur historique. |

## Règles d'exécution pour l'agent

- Branche dédiée `xcasadio/assets-pilot-249` issue de `main` ; ne pas modifier `main` ni un autre worktree.
- Une tâche à la fois : passer en 🚧 avant exécution puis en ✅, 🧪 ou ⚠️ avec validation ; ne jamais laisser 🚧 en fin de session.
- Un commit atomique par tâche, avec son plan, en anglais `type(area): summary` ; aucun push ni merge.
- Ne rien inventer : si une entrée manque ou un choix de contrat est nécessaire, identifier le manque dans les points ouverts et s'arrêter.
- Si du code est modifié, exécuter les tests ciblés et le build adaptés au générateur ; si une validation manuelle manque, conserver 🧪.
- Ne pas indexer de modifications préexistantes ; `git add` fichier par fichier.

## Légende des statuts

⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked.

## Validation globale

- Vérifier la résolution des références de 249 et les effets d'une réimportation dans une copie isolée, sans toucher à la référence.
- Si code modifié : `dotnet test alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release --filter "Category!=RealDisc&Category!=Generator"` et build ciblé.
- Recette visuelle différée : ouvrir une copie de la carte dans Tiled, vérifier l'image et les calques, modifier une tuile et un marqueur, réimporter puis contrôler leur placement et la caméra dans l'éditeur et le jeu ; aucune de ces applications n'est lancée ici.

---

## Phase 0 — Aller-retour

### ⚠️ T0.1 — Mesurer l'aller-retour Tiled

- Objectif : mesurer la résolution `.tmj` → `.tsj` → PNG de 249, les données conservées après modification d'un calque et d'un marqueur et, si possible sans interface, la pose caméra.
- Sources : export local de 249 en lecture seule ; `alundra-project-generator/Writers/TileMapWriter.cs` ; importeur Tiled du moteur ; tests existants.
- Étapes :
  1. Relever les chemins et les entrées présentes ou manquantes, sans supposer la provenance de l'export.
  2. Dans une copie isolée, modifier un calque et un marqueur et appeler le véritable importeur ; distinguer les constats de 249 des fixtures synthétiques.
  3. Documenter les résultats, limites et recette visuelle ; ne corriger le générateur direct que si les formats existants suffisent.
- Validation : mesures reproductibles et import headless, ou description précise des entrées ou capacités manquantes.
- Commit : `docs(assets): document map 249 tiled round trip`

**Constats du 19/12/2026, export local de référence, provenance non établie :**

- Le `.tmj` de 249 décrit une carte orthogonale de 52 × 60 cases de 24 × 16 pixels ; il contient quatre calques de tuiles `Render_0` à `Render_3`, chacun de 3 120 cases, et trois groupes d'objets : `Portals` (6), `MapEvents` (5), `Entities` (15). Mesure : analyse JSON du fichier local.
- L'unique référence de tileset est `map_249_tileset.tsj`, `firstgid=1`, relative au dossier du `.tmj`. Ce fichier exact est absent de ce dossier. Le PNG `map_249_tileset.png` est présent dans ce même dossier (54 659 octets), mais le lien `.tsj` → PNG ne peut pas être vérifié sans le `.tsj`. La présence du `.tileset` CasaEngine ne prouve pas qu'il permette de reconstruire le `.tsj` sans perte.
- Dans le générateur direct, `TileMapWriter.ConvertMap` écrit le `.tmj` et transmet à l'importeur le modèle de tileset en mémoire et les octets PNG ; il n'écrit pas le `.tsj` référencé. Ce constat de code ne prouve pas l'origine de l'export local.
- La référence `camera` du `.world` local sérialise une position `(0, 0, 0)`, une rotation `(0, 0, 0, 1)` et une échelle `(1, 1, 1)` ; ce n'est pas une mesure de pose effective au runtime. À titre distinct, `WorldWriter.BuildSharedCameraReference` sérialise le centre calculé de la carte, avec `Camera2dComponent.DefaultDistance` en Z : aucune équivalence avec l'export local n'est supposée.
- Un candidat existe dans `D:\development\repo\alundra-casaengine-project-converter\data-extracted\data\tiled` : le `.tmj` et le PNG associés sont identiques par SHA-256 à ceux de l'export ; le TSJ candidat nomme ce PNG, avec image 384 × 400, tuiles 24 × 16, 16 colonnes et 385 tuiles. Cela étaye sa compatibilité sans prouver son identité historique ni l'origine de l'export.
- Les gitlinks `CasaEngineMonogame` `99903019` et `alundra-datas-analyser` `59ed1ace` et les sous-modules nécessaires ont été préparés dans ce worktree, sans changer les pins ni la configuration partagée.
- **249 réel, copie isolée** : l'importeur sur fichiers `EditorAssetImportService.ImportTiledMap` a accepté deux fois le TMJ et le PNG de l'export avec le TSJ candidat, sans avertissement. En passant la première case de `Render_0` du GID 14 à 1 et `Entities` objet 12 de X 192 à 199, les deux `.tileMap` importés ne diffèrent que d'une case et de cette coordonnée X parmi les quatre couches et 26 objets. Pour les objets, ID, nom, type, Y, largeur, hauteur et propriétés sont égaux entre les deux imports ; l'objet modifié conserve ses 25 propriétés. Ce test ne compare pas tous les champs Tiled possibles, ni ne prouve le comportement du jeu.
- **Fixture synthétique** : le générateur écrit désormais à côté du `.tmj` le `.tsj` sérialisé par `TiledMapExporter.Serialize` à partir du modèle existant ; le test `TiledFamilyTests.Generated_tiled_files_can_be_edited_and_imported_from_disk` vérifie les octets du TSJ et réimporte une tuile et un marqueur modifiés via l'importeur disque. `TiledMapImporter.ReadObjectLayerJson` ne lit pas notamment `point` ou `rotation` : leur conservation dans `.tileMap` n'est pas garantie. La génération complète de 249 n'a pas été exécutée, car elle nécessiterait l'image disque interdite.
- Le test headless `WorldWriterTests.ConvertWorlds_LoadsTheSharedCameraAtTheMapCentreFromTheFirstWorld` utilise une carte synthétique 389 de même taille ; il contrôle la matrice de vue à `(624, -480, 500)` et une projection. Il ne valide ni la pose effective de l'export 249 ni l'effet d'un réimport sur son monde.
- Complément T1.1 : l'import disque seul de la copie 249 produit quatre couches et ne restitue ni `Navigation`, ni `AlundraCells`, ni `AlundraWallPlacements`, ni `AlundraFloorPlacements`. Ces données sont présentes dans le `.tileMap` de référence mais absentes du `.tmj` ; le réimport ne constitue donc pas un aller-retour complet. Préserver ou reconstruire ces données après édition exige d'abord un choix validé, sans supposer qu'un nouveau contrat est nécessaire.
- Recette visuelle non lancée conformément à D2 : vérifier sur une copie l'ouverture des trois fichiers dans Tiled, changer la case et le marqueur, réimporter puis contrôler la position, les propriétés et le cadrage dans l'éditeur et le jeu, après autorisation. La référence n'a pas été modifiée.
- Validation : `dotnet build alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release --no-restore` réussi (2 avertissements, aucune erreur) ; `dotnet test ... -c Release --no-build --no-restore --filter "Category!=RealDisc&Category!=Generator"` : 114 réussis, dont la fixture et le test caméra synthétique. Le test d'import 249 isolé a réussi ; les tests exigeant l'image disque ne sont pas exécutés.

---

## Phase 1 — Terrain

### 🧪 T1.1 — Valider terrain et usages

- Objectif : valider hauteurs, pentes, types de sol et usages collision/navigation.
- Sources : formats et consommateurs existants, à identifier avant toute décision.
- Étapes : mesurer les données ; démontrer les manques ; soumettre tout nouveau contrat ou changement moteur à validation.
- Validation : preuves par champ et consommateur, puis recette manuelle approuvée.
- Commit : `docs(assets): validate terrain contracts`

**Mesures et traçage, 19/12/2026 :**

- `AlundraCells` dans le `.tileMap` de référence contient 3 120 cellules ; ses quatre colonnes `walkability`, `ground_property`, `slope`, `height` sont chacune identiques case par case au compagnon candidat `data-extracted/data/tiled/map_249.alundra.json`. La provenance de ce compagnon n'est pas prouvée.
- Hauteurs brutes : `0:1620, 1:339, 2:367, 3:52, 4:13, 5:370, 6:351, 7:8` ; `CellsCollisionField` les interprète en unités de 16 pixels avant interpolation. Pentes brutes : `4:3104, 6:8, 7:8` ; ce consommateur utilise `slope & 3`, donc 4 est plat, 6 et 7 utilisent les deux sens de la table en X.
- Types de sol, valeurs brutes `ground_property` : `0:2405, 16:697, 32:1, 112:8, 128:5, 144:4` ; aucune étiquette descriptive n'est déduite de ces nombres. `CellsCollisionField` renvoie ce champ comme `SurfaceTag` numérique et l'emploie dans les masques ; `EntityScriptProxy.UpdateGroundSlope` l'échantillonne aussi pour les règles d'attributs du sol.
- `walkability` : `0:2527, 1:55, 4:8, 65:530`. `NavigationWriter` utilise le masque de base `0x40` : le calque `Navigation` a 2 590 cases de tuile 0 praticable et 530 de tuile 1 bloquée, sans désaccord avec les 3 120 cellules ; `Data/Navigation.tileset` les marque respectivement `navigation.walkable=true/false`. Les 385 tuiles du tileset graphique ont `collision_type=None` : la collision de ces données passe par le champ de cellules, pas par ces formes de tuiles.
- `WorldProxy.InstallCellAndOverlaySystems` construit `CellsCollisionField` et la grille `NavigationGrid2D` depuis `TileMapData`; la grille est une proposition au masque de base, alors que le masque ClassB `0x41` bloque 585 cases sur 249. Elle ne modélise donc pas à elle seule toutes les restrictions d'entité. `AlundraWallPlacements` compte 964 placements et `AlundraFloorPlacements` 1 291.
- Test headless temporaire sur les données 249 : `CellsCollisionField.TryCreate` et `NavigationGrid2D.TryCreateFromTileMap` réussissent et concordent pour les 3 120 cases au masque de base ; pente 6 en `(11,21)` : 48 → 33 pixels de gauche à droite ; pente 7 en `(12,50)` : 17 → 32. La méthode documente une différence par rapport à l'accumulation multi-coins d'origine ; ce test ne valide ni une trajectoire complète ni le rendu.
- Validation : `dotnet test Alundra.Tests\Alundra.Tests.csproj -c Release --filter "FullyQualifiedName~Pilot249TemporaryTests|FullyQualifiedName~CellsCollisionFieldTests"` : 20 réussis, dont le test réel temporaire 249 ; les cas 389 existants peuvent retourner sans assertion si leur projet est absent. Un second test temporaire de l'importeur sur copie 249 confirme la perte indiquée en T0.1. Les deux tests temporaires et les copies ont été supprimés ; recette terrain visuelle et gameplay non lancée.
- Recette différée, après autorisation : dans une copie, repérer les deux cases de pente ci-dessus, parcourir leurs deux sens, confronter hauteurs et obstacles aux données, puis contrôler une case ClassB et le calque navigation avant et après réimport.

---

## Phase 2 — Prefab

### ⏳ T2.1 — Valider prefab et instances

- Objectif : valider sprite, clips directionnels, volumes, sons et surcharge par instance.
- Sources : formats et consommateurs existants, à identifier avant toute décision.
- Étapes : mesurer les données ; démontrer les manques ; soumettre tout nouveau contrat ou changement moteur à validation.
- Validation : preuves par champ et consommateur, puis recette manuelle approuvée.
- Commit : `docs(assets): validate prefab contracts`

---

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Provenance exacte du TSJ candidat et de l'export non établie ; génération directe réelle de 249 non mesurée sans image disque. | T0.1 |
| O2 | Recette visuelle et pose caméra effective à vérifier ultérieurement avec autorisation de lancer les applications ; la pose sérialisée ne démontre pas le cadrage runtime. | T0.1 |
| O3 | Choisir et valider comment conserver ou reconstruire les cellules, placements et navigation lors d'un réimport Tiled ; un import seul les perd. | T0.1, T1.1 |

## Hors périmètre

- Nouveau contrat ou modification moteur sans preuve et validation.
- Lancement d'interface ou de jeu, lecture d'image disque, modification de la référence et publication de ses données.
