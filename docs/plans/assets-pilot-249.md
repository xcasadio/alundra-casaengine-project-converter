# Plan agent IA — Pilote assets 249

Les décisions ci-dessous ont été approuvées par le propriétaire le 19/12/2026.

## Objectif

Évaluer sur Inoa intérieur, carte 249, l'aller-retour Tiled, puis les contrats de terrain et de prefab, sans extrapoler une fixture synthétique à la carte réelle.

## État vérifié du dépôt (19/12/2026)

- `git rev-parse HEAD`, `git rev-parse main` et `git merge-base HEAD main` : `b7c4f7cbf6577ce3f323bc769b5ab2b38b34a51b` ; branche dédiée `xcasadio/assets-pilot-249`, arbre initial propre (`git status --porcelain=v1`).
- `alundra-project-generator/Writers/TileMapWriter.cs` écrit le `.tmj` puis appelle `EditorAssetImportService.ImportTiledMapContent` avec un tileset construit en mémoire et les octets PNG ; il ne sérialise pas de `.tsj`.
- L'export local de référence contient sous `Maps/Inoa/Inoa (inner)-249/tilemap` un `.tmj`, un `.tileMap`, un `.tileset`, une `.texture` et un PNG, mais aucun `.tsj`. Sa provenance n'est pas établie.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Carte pilote 249, Inoa intérieur ; générateur direct seulement, sans exécuter le convertisseur historique. |
| D2 | Aucun lancement de Tiled, CasaEngine, éditeur ou jeu ; documenter la recette visuelle à réaliser ultérieurement. |
| D3 | Export local de référence en lecture seule ; ne copier que le nécessaire dans un temporaire isolé et ne publier ni asset ni texte brut. Ne pas lire d'image disque. |
| D4 | Ce plan est exceptionnellement placé dans `docs/plans` et indexé dans `ai-agent/README.md`. |
| D5 | Terrain et prefab : tout nouveau contrat ou changement moteur exige d'abord la preuve du manque et la validation du choix ; T1.1 et T2.1 ne sont pas exécutées dans ce lot. |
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
- Aucun aller-retour ni modification de calque ou de marqueur n'a été exécuté : il manque le `.tsj` de 249, et les sous-modules `CasaEngineMonogame` et `alundra-datas-analyser` sont non initialisés (`git submodule status`), sans produit de build local du générateur. L'importeur réel n'a donc pas été exercé ; la conservation des tuiles, objets, propriétés et de la pose caméra après import reste inconnue. Aucune fixture synthétique n'a été exécutée.
- Aucune correction ni copie de la référence. Recette visuelle non lancée, conformément à D2. Pour reprendre : disposer du `.tsj` exact correspondant au `.tmj` et au PNG de cet export, ainsi que des sources ou binaires nécessaires au véritable importeur ; ensuite effectuer la modification et l'import dans une copie isolée. Ne pas déduire ce fichier du `.tileset` ni d'une fixture.

---

## Phase 1 — Terrain

### ⏳ T1.1 — Valider terrain et usages

- Objectif : valider hauteurs, pentes, types de sol et usages collision/navigation.
- Sources : formats et consommateurs existants, à identifier avant toute décision.
- Étapes : mesurer les données ; démontrer les manques ; soumettre tout nouveau contrat ou changement moteur à validation.
- Validation : preuves par champ et consommateur, puis recette manuelle approuvée.
- Commit : `docs(assets): validate terrain contracts`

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
| O1 | Fournir `map_249_tileset.tsj` correspondant à l'export local de 249 et les sources ou binaires de l'importeur réel ; vérifier ensuite sa référence PNG et la conservation des modifications en copie isolée. | T0.1 |
| O2 | Recette visuelle et pose caméra effective à vérifier ultérieurement avec autorisation de lancer les applications ; la pose sérialisée ne démontre pas le cadrage runtime. | T0.1 |

## Hors périmètre

- Exécution de T1.1 et T2.1 dans ce lot, nouveau contrat ou modification moteur sans preuve et validation.
- Lancement d'interface ou de jeu, lecture d'image disque, modification de la référence et publication de ses données.
