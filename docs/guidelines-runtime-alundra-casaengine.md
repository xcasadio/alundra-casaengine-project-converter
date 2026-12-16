# Guidelines runtime — Alundra → CasaEngine

Date : 2026-08-08
Référence stable pour tout code de gameplay ou de conversion qui manipule des positions, des
timings ou des assets. À lire avant d'écrire du code dans la DLL gameplay ou dans un `Writer` du
convertisseur.

Documents liés : [demarrage-nouvelle-partie.md](demarrage-nouvelle-partie.md) ·
[plan-conversion-agent-ia.md](plan-conversion-agent-ia.md)

---

## 1. Constantes du jeu source

| Constante | Valeur | Source |
|---|---|---|
| Largeur d'écran | 320 | `ALUN_CD.EXE` (`SetDefDispEnv`, `0x800424AC`), `StaticVariables.ScreenWidth` |
| Hauteur d'écran | **240** | `ALUN_CD.EXE` (`SetDefDispEnv`, `0x800424AC`) ; la décompilation dit 236 (`StaticVariables.ScreenHeight`), c'est une erreur |
| Largeur de tuile | **24 px** | `StaticVariables.MapTileWidth` |
| Hauteur de tuile | **16 px** | `StaticVariables.MapTileHeight` |
| Taille de map | **52 × 60 tuiles** = 1248 × 960 px | uniforme sur les 483 maps |
| Fréquence | **PAL 50 Hz** | version France |
| Gravité par défaut | 128 | `Info.Gravity` |

---

## 2. Repères et unités — la table de conversion

C'est la source d'erreur n° 1. Trois systèmes d'unités coexistent dans les données sources.

### 2.0 Résolution et cadrage — deux valeurs, un seul réglage

**Écran natif d'Alundra : 320 × 240.** Le binaire (`ALUN_CD.EXE`, France) règle les environnements de dessin et
d'affichage en `0x140 × 0xF0` (`SetDefDrawEnv` / `SetDefDispEnv`, `0x800424AC`) et dimensionne les deux `TILE` plein
écran de même (`0x800429C8`-`0x800429EC`). La décompilation dit 236 (`StaticVariables.ScreenHeight`, avec un `//224`
en commentaire) et écrit 236 là où le binaire écrit `0xF0` : **le binaire l'emporte** (E19.s, D-E19-47). Ce 236 était
entré dans le convertisseur par `5c7fdad`.

Côté CasaEngine, la surface de monde visible vaut **taille de la fenêtre ÷ `Zoom`**
(`Camera2dComponent.ComputeProjectionMatrix` :
`Matrix.CreateOrthographic(viewport.Width / Zoom, viewport.Height / Zoom, …)`). Le `viewport`
sérialisé dans l'asset caméra **ne compte pas** : `CameraComponent.InitializeWithWorld` l'écrase par
`Game.ScreenSizeWidth/Height`, donc c'est la fenêtre réelle qui décide, et `OnScreenResized` la suit.

Le cadrage dépend donc de **deux valeurs écrites dans deux fichiers différents** :

| Valeur | Fichier | Phase |
|---|---|---|
| Taille de fenêtre (`DebugWidth`/`DebugHeight`) | `AlundraGame.json` | 0 |
| `Zoom` de la caméra | `Entities/AlundraCamera.entity` | 6 |

**Règle : `fenêtre = N × (320 × 240)` et `Zoom = N`**, avec N entier. On retrouve alors exactement le
cadrage d'origine, et un texel de tileset couvre N × N pixels écran, ce qu'exige la checklist
pixel-perfect du moteur. Valeur d'ouverture : **N = 4**, soit une fenêtre 1280 × 960 — une tuile de
24 × 16 occupe 96 × 64 pixels écran, et on voit 13,3 × 15 tuiles sur les 52 × 60 d'une map.

**Le moteur ajuste l'image à la fenêtre** (ADR-0048 du moteur, E19.s) : le convertisseur déclare dans
`AlundraGame.json` la résolution virtuelle `{ "Width": 320, "Height": 240, "Mode": "IntegerFit" }` ; à l'exécution,
le moteur prend le plus grand facteur entier `k` qui tient dans la fenêtre, centre l'image 320k × 240k, cadre la
caméra (`Zoom = k`), efface le reste en noir et suit la fenêtre quand l'utilisateur la redimensionne (par exemple
1920 × 1080 → ×4, bandes de 320 px à gauche et à droite et de 60 px en haut et en bas). Le `Zoom` écrit dans l'asset
caméra n'est plus qu'une valeur de départ, et la DLL ne pose plus le zoom.

> **Piège vécu.** Ces deux valeurs sont un seul réglage ; les laisser diverger produit un projet
> parfaitement valide mais mal cadré. La fenêtre était restée au défaut du moteur (1024 × 768) et le
> `Zoom` à 1 : le jeu affichait 1024 × 768 pixels de monde au lieu de 320 × 240, soit **10 fois trop
> de map à l'écran** — d'où l'impression de caméra « trop loin ». Un `Zoom` entier était nécessaire,
> pas suffisant. D'où `AlundraDisplay` côté convertisseur : une seule constante `PixelScale` alimente
> les deux fichiers, et un test relit les deux pour vérifier que `fenêtre / Zoom == 320 × 240`.
>
> Les pixels sont carrés et 320 × 240 est exactement du 4:3 : l'ancienne note sur un écart d'aspect de 1,7 % (liée au
> 236) n'a plus lieu d'être.

### 2.1 Positions d'entité dans `SpriteInfo.Entities` (`XPos`, `YPos`, `Height`)

Elles sont en **demi-tuiles**. L'extracteur Tiled applique déjà la division :

```
tileX      = XPos   / 2
tileY      = YPos   / 2
tileZ      = Height / 2        // élévation, en hauteurs de tuile
pixelX     = tileX * 24                    // = DisplayPixelX
pixelYEcran = (tileY - tileZ) * 16         // = DisplayPixelY  ← le Z est SOUSTRAIT du Y écran
```

Les propriétés `DisplayX`, `DisplayY`, `DisplayHeight`, `DisplayPixelX`, `DisplayPixelY` des objets
`Entity` du `.tileMap` contiennent déjà ces valeurs : **les utiliser plutôt que recalculer**.

### 2.2 Positions runtime d'entité (`Entity.PosX/PosY/PosZ`, `g_cameraTarget*`)

Ce sont des **pixels en virgule fixe 16.16** :

```
pixelX = PosX >> 16
```

Conversion depuis une coordonnée de tuile (celle du save, ex. spawn New Game) :

```
PosX = (tileX * 24 + 12) * 0x10000      // centre horizontal de la tuile
PosY = (tileY * 16 + 8)  * 0x10000      // centre vertical de la tuile
PosZ =  tileZ << 20                     // = (tileZ * 16) << 16 → 1 unité Z = 16 px
```

Exemple, spawn de la nouvelle partie (tuile 33 / 59 / 0) → pixels **(804, 952, 0)**.

### 2.3 Repère CasaEngine

Le rendu de tilemap place la tuile `(x, y)` à :

```
worldX = position.X + x * tileWidth
worldY = position.Y - y * tileHeight     // ← Y VERS LE HAUT
```

(`TileMapComponent.Draw` / `AddStaticTileQuad` : `top = -tileY * tileHeight`.)

**Règle : `worldY = -pixelY_Alundra`.** Le repère Alundra a Y vers le bas, CasaEngine Y vers le
haut. Cette négation est déjà appliquée par le convertisseur pour les positions de parts
d'animation (commit `ee27ed8`) ; elle doit l'être partout ailleurs.

Table de conversion complète pour une entité :

| Alundra | CasaEngine (world, tilemap à l'origine) |
|---|---|
| `pixelX` | `X = pixelX` |
| `pixelY` | `Y = -pixelY` |
| `tileZ` (élévation) | rendu : `Y += tileZ * 16` (le Z remonte à l'écran) ; tri : `Z` / `DepthSortable2DComponent` |

> Le Z d'Alundra n'est pas une profondeur de caméra : c'est une **élévation** qui décale le sprite
> vers le haut de l'écran et intervient dans le tri. Ne pas le mapper naïvement sur le Z de
> CasaEngine, qui sert l'ordre de rendu des couches (`zOffset` 0 / 0,1 / 0,2 / 0,3 ici).

**Depuis E3.a (docs/plan-e3-collisions.md, décision E3-1) : cette table décrit toujours la
conversion pixel → écran, mais elle n'est plus appliquée directement par la DLL.** La racine d'une
entité (un `TransformComponent` inerte pour les prefabs convertis, ou le `PlayerStart` d'un world)
porte désormais la **pose logique** `(X, Y profondeur non inversé, Z élévation)`, en pixels
Alundra bruts, écrite par `EntitySpawnFactory.ResolveLogicalPosition` (les trois sites qui posaient
autrefois `RootComponent.LocalTransform.Position` en pose de rendu). C'est un
`RenderProjectionComponent` enfant, porté par le sprite, qui applique cette table à chaque frame
via `SimulationSpacePolicy.DeriveRenderPosition` sous la politique `TopDownElevation` du world
(`render = (X, -(Y - Z), 0)`, `SimulationSpacePolicy.cs:159-162`) - c'est-à-dire exactement
`worldY = -pixelY` avec l'élévation déjà repliée dedans. La règle « `worldY = -pixelY_Alundra` »
ci-dessus reste donc vraie, mais c'est désormais le travail de la politique de simulation, pas
celui du code qui écrit la racine. Toute mutation de la pose logique (une entité, un
`PlayerStart`) doit rester dans ce repère non inversé ; ne jamais y ré-appliquer la négation à la
main.

---

## 3. Timings

- Toutes les durées sources (`Delay` de frame, `FrameDuration` de tile) sont en **frames PAL 50 Hz**.
- Conversion : `secondes = frames / 50f`. Le convertisseur utilise déjà
  `PsxFrameSeconds = 1f / 50f` (`SpriteWriter`).
- Ne jamais réintroduire un compteur de frames dans le code de gameplay : CasaEngine passe un
  `FrameTime` / `elapsedTime` en secondes.

---

## 4. Conventions de nommage des assets générés

**Toutes les données d'une map vivent dans un seul dossier**, `Maps/<Zone>/<Nom>-<MapId>/` (revu le
2026-08-09 ; il n'y a plus d'arbres `Worlds/` ni `Events/` de premier niveau) :

| Asset | Convention | Exemple |
|---|---|---|
| TileMap / TileSet / texture | `Maps/<Zone>/<Nom>-<MapId>/tilemap/<Nom>-<MapId>.{tileMap,tileset,tmj}` + `map_<MapId>_tileset.{png,texture}` | `Maps/The Klark/Ship Klark (beginning)-389/tilemap/Ship Klark (beginning)-389.tileMap` |
| World | `Maps/<Zone>/<Nom>-<MapId>/<Nom>-<MapId>.world` | `Maps/The Klark/Ship Klark (beginning)-389/Ship Klark (beginning)-389.world` |
| Texte de la map (Yarn) | `Maps/<Zone>/<Nom>-<MapId>/dialogues/<Nom>-<MapId>.{yarn,dialogue}` | catalogué `dialogue_<MapId>` |
| Bytecode d'évènements de la map | `Maps/<Zone>/<Nom>-<MapId>/events/<Nom>-<MapId>.events.json` | — |
| Index des worlds | `Maps/world-index.json` | `MapId` → chemin du `.world` |
| Caméra (partagée par les 483 worlds) | `Entities/AlundraCamera.entity` | `Camera2dComponent`, position optique `(624, -480, 500)` pour viser `(624, -480, 0)`, zoom entier et `PixelSnap` |
| Banque de sprites | `Entities/<NomEntité>/` d'après `EntityNames.csv` ; repli `Entities/bank_<Clé>/` | `Entities/Alundra/`, `Entities/bank_hero_5/` |
| Animation 2D | `bank<Key>_anim<AnimSetIndex>_<down\|up\|left\|right>.anim2d` | `bankhero_0_anim54_down.anim2d` |
| Texte partagé et table ETC (Yarn) | `Dialogues/{Shared,Etc}.{yarn,dialogue}` | catalogués `dialogue_shared`, `dialogue_etc` |

`<Zone>` vient de `alundra-casaengine-project-converter/maps.json` (embarqué avec le convertisseur,
pas avec `data-extracted`) ; les maps absentes de ce fichier tombent dans `Uncategorized`.

La pose optique de la caméra figure aussi dans chaque référence de monde, qui remplace la pose de
l'asset au chargement. Voir [la migration des projets existants](migrating-existing-camera.md).

Cette disposition est définie **une seule fois**, par `MapLocation`
(`alundra-casaengine-project-converter/Readers/MapCatalogReader.cs`) : aucun writer ne compose de
chemin de map lui-même. La changer se fait là.

**Ordre des directions** : `down, up, left, right` — c'est l'ordre des offsets `Down/Up/Left/Right`
des `AnimSets` d'Alundra, et `g_resetDirectionId = 0` signifie donc **down**.

---

## 5. Contrats du moteur à respecter

### 5.1 Résolution des classes par nom complet

Le moteur crée un objet script (proxy d'entité ou de monde, contrôleur de joueur, mode de jeu, view model
d'écran) d'après le **nom complet** de sa classe, namespace compris, casse exacte, et **seulement dans
l'assembly de gameplay enregistrée** (ADR-0075 du moteur). Un nom vide, introuvable, ambigu ou qui désigne
un type du mauvais genre lève `ScriptTypeResolutionException` à la création ; son message donne la clé, la
valeur, le fichier, les assemblies cherchées et un indice. Dans l'aperçu de l'éditeur, l'entité ou le monde
reste sans script et l'inspecteur affiche un avertissement sur sa ligne « Script ». Les composants (le
`"type"` des JSON) restent résolus par nom simple, insensible à la casse (`ElementFactory.Create<T>`).

→ Les clés `script_class_name`, `player_controller_class` (vide = le `PlayerController` du moteur),
`mode_class_name` et `view_model_type` portent le nom complet (`Alundra.Maps.WorldProxy`,
`Alundra.Entities.EntityScriptProxy`, `Alundra.Hero.HeroController`, `Alundra.UI.Hud.HudViewModel`). Dans
la DLL, un dossier = un namespace `Alundra.<Domaine>`, sans préfixe `Alundra` sur les types, un nom unique
parmi la DLL, le moteur, MGUI, MonoGame, les paquets et la BCL (contrôlé par
`python -B tools/dll-structure/check_names.py --rules`, ADR-0081 du parent), aucun type nommé comme un segment de namespace (ADR-0075 du parent).

### 5.2 Chargement de la DLL gameplay

`AssemblyManager.Load(fileName)` fait `Assembly.LoadFile(Path.Combine(EngineEnvironment.ProjectPath, fileName))`
puis instancie **l'unique type implémentant `IPlugin`** et appelle `Initialize()`.

→ La DLL doit être copiée **à la racine du projet** (`alundra-project/`), pas dans un sous-dossier,
et contenir exactement une implémentation d'`IPlugin`.

### 5.3 Cycle de vie d'un `GameplayProxy`

```
Initialize(owner) → InitializeWithWorld(world) → [BeginPlay] OnBeginPlay(world)
  → Update(elapsedTime) … → OnEndPlay(world)
```

`Clone()` est abstrait et obligatoire. `OnBeginPlay` est le bon endroit pour lire les données de
map (`TileMapData.CustomProperties`, `ObjectLayers`) : à ce moment le world et les entités existent.

### 5.3 bis Répartition world / entités (décision du 2026-08-23)

FAIT (`CasaEngineMonogame/CasaEngine/Framework/Scene/World/World.cs:552-621`) : le moteur met à jour
les entités d'abord (`Entity.Update` → composants, enfants, `GameplayProxy.Update`), puis le
`GameplayProxy` du world. Conséquence pour Alundra ([plan-conversion-totale.md](plan-conversion-totale.md)
§3) : chaque `EntityScriptProxy.Update` joue son propre programme (A–F) ; `WorldProxy.Update`
ne joue que les MapEvents (programmes B sur l'entité joueur), la boucle de rattrapage des entités
déclenchées dans la frame, et les services partagés. Ne pas remettre de machine d'états d'entités
dans le world.

### 5.4 Écriture d'assets

Toujours via `CasaEngine.EditorServices` :
`EditorAssetWriterService.SaveAsset(fileName, asset)` + `EditorAssetCatalogService.Add(...)` /
`.Save()`. Ne jamais écrire le JSON d'un asset à la main : le schéma appartient au moteur.

### 5.5 Performance

Le moteur interdit les allocations dans `Update` / `Draw` (voir
`CasaEngineMonogame/.github/copilot-instructions.md`). Concrètement pour Alundra :
parser `AlundraCells` (3 120 cellules) **une fois** dans `InitializeWithWorld` / `OnBeginPlay`,
jamais par frame ; pas de LINQ ni d'interpolation de chaînes dans les boucles de gameplay.

---

## 6. Règles de portage depuis la décompilation

Héritées des instructions du repo `alundra-datas-analyser` et du repo moteur. **Depuis le 2026-08-23**
([plan-conversion-totale.md](plan-conversion-totale.md) §5), elles s'appliquent à ce qui reste porté
(interpréteur, état de jeu, gates, ordre des passes) ; dès qu'un système du moteur remplace un système
original (physique, navigation, dialogue, UI, caméra, rendu), la règle devient la **fidélité du
comportement observable**, chaque écart étant documenté (fait / hypothèse / écart) dans le code et
dans l'étape du plan.


- **Préserver la logique et l'ordre d'exécution** d'origine ; ne pas « améliorer » spontanément.
- **Conserver les commentaires d'adresse** (`// 80031700`) sur les fonctions portées.
- **Ne pas renommer les champs de sémantique incertaine.** Si un nom de la décompilation est
  trompeur (cas de `g_cameraTargetX`, qui est en fait la position de spawn du héros), documenter
  le fait dans un commentaire plutôt que renommer silencieusement.
- **Séparer les faits des hypothèses** dans les commentaires.
- **Ne jamais jeter une donnée non comprise** : la recopier telle quelle dans les
  `CustomProperties` ou un JSON compagnon, et logger un warning dans le rapport de conversion.
- Attention aux **tailles et signes entiers** (`ushort`, `0xFFFFFFFF` pour `LastMapId`) et à la
  virgule fixe.

---

## 7. Déterminisme du convertisseur

- Trier explicitement toute collection avant écriture ; aucune dépendance à l'ordre de
  `Directory.GetFiles`.
- Pas de `DateTime.Now`, pas de `Guid.NewGuid()` dans un chemin de sortie.
- **Limite connue** : les ids d'assets ne sont **pas** déterministes aujourd'hui
  (`ObjectBase.Id` a un setter privé, `EditorAssetWriterService` sérialise l'id porté par l'objet).
  Conséquence : tout asset qui référence un autre asset par GUID doit être régénéré **dans le même
  run** que sa dépendance. À corriger si des golden files de `.world` sont committés.

---

## 8. Pièges rencontrés (à ne pas refaire)

| Piège | Détail |
|---|---|
| `g_cameraTarget*` vs `g_cameraLookAt*` | Le premier est le spawn du héros, le second la caméra (écrasée chaque frame par `UpdateEntities`). |
| Entités en demi-tuiles | `XPos`/`YPos`/`Height` sont des demi-tuiles, contrairement aux coordonnées de save qui sont en tuiles pleines. |
| Z soustrait du Y écran | `DisplayPixelY = (YPos/2 − Height/2) * 16`. |
| Y inversé | Alundra Y vers le bas, CasaEngine Y vers le haut. |
| Ordre de dessin des parts | Alundra dessine les images d'une frame **de l'arrière vers l'avant en ordre inversé** (commit `2929043`). |
| Palettes | Un PNG par combinaison spritesheet × palette réellement utilisée ; pas de palette swap dans le moteur. |
| `.texture` incomplet | Un wrapper `.texture` mal formé fait échouer le chargement dans l'éditeur (commit `8da356f`). |
