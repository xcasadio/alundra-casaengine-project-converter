# Critique de la découverte E20.h4f1 (tome d'eau 1, objet 0x2D)

Lecture seule. Je n'ai rien écrit dans le dépôt, rien commité, et lancé ni construction ni test dotnet. Le code de la DLL est lu par `git show HEAD:` et `git grep HEAD`. Les docs sont lues directement. Le HEAD a avancé de `ab73d797` à `c153d50b` pendant mon travail (annexe T0 d'h4e1). Les fichiers DLL que j'ai lus n'ont pas changé. L'arbre contient du code non commité d'h4e1 (`WindTome1Ai.cs`, `DistanceKey` en squelette), auquel je n'ai pas touché.

## 0. Verdict d'ensemble

- Le rapport reçu s'arrête au milieu de §6, à « Phases : A1 … A2 … **B** : les trois ». Les sections annoncées par la tâche ne sont pas dans le texte reçu : tests existants avec les cinq sommes, risques, défauts de l'original, questions à l'auteur, chemins. Je les marque NON VÉRIFIABLES et je fournis mes propres listes aux §8 à §10.
- Tous les faits porteurs de décision que j'ai pu vérifier tiennent. Cinq sont à corriger ou à compléter (§3).
- Je trouve cinq manques (§4). Les trois premiers sont chiffrés par des clés neuves (§5), le quatrième par une lecture de la DLL et le cinquième par un balayage des données.
  1. Une annulation par verrou ou état sans gestionnaire atteint la phase 2.
  2. Aucune clé ne couvre un orbe tué en phase 2.
  3. Aucune clé ne couvre un héros qui saute.
  4. Le source du « Rond tenu » dans le monde piloté n'est pas vérifié.
  5. Le sprite 19 n'a aucun placement statique.
- Les 50 clés, les 5 fichiers de vecteurs et les mutants se rejouent à l'identique depuis une copie.

## 1. Ce que j'ai copié, rejoué, écrit

**Copié.** J'ai copié le répertoire de travail du découvreur, `t2-next/h4f1/w` (banc `h4o` d'h4d2, machine `vech` d'h4b, `tools`), dans `h4f1-critic/w`. Ses scripts `water1_*` sont les objets à rejouer. Je n'ai copié ni h4e1 ni h4b séparément. Le banc h4d2 (R-EL-1 corrigé, pas du générateur `_pf`) est celui qu'il a lui-même copié.

**Limite d'indépendance.** Le banc partage la machine MIPS du découvreur. Je n'ai pas écrit d'interpréteur MIPS. L'indépendance repose sur ma lecture à la main des quatre listings et sur mes modèles Python, qui ne partagent aucun code de modélisation avec les siens. Les critiques d'h4d2 et d'h4e1 ont déjà confirmé cette machine avec leur propre interpréteur.

**Rejeu depuis la copie, `python -B`.**
- **Clés.** 50 sur 50 MD5 identiques à son manifeste.
  - Le contenu de mon `manifest.txt` est égal au sien (50 entrées).
  - Le SHA-1 `51426d20…` du fichier `keys_manifest.txt` du découvreur est confirmé. Le mien diffère (`1fb3a4ac…`) par la seule mise en forme du fichier.
  - Zéro lecture non initialisée.
  - C'est une troisième exécution identique.
- **Vecteurs.** Les 5 fichiers sont MD5 identiques.
  - Rejeu depuis une mémoire vide : 4120, 500, 504, 504 et 4050 vecteurs sur 4120, 500, 504, 504 et 4050.
  - Couverture : pilote 189/189, garde 19/19, annulation 54/54, `0x80032F84` 94/94, `0x80033274` 78/78, C75 166/166, requête 94/94, tri 91/91, direction 35/35.
- **Mutants du modèle.** 84 tués sur 86 (`vec_selftest_w1.py`).
  - Les 86 lignes « killed by » sont identiques à `out/selftest.log` du découvreur.
  - Les deux survivants sont les deux équivalents déclarés : seuil `0x383F`, et étincelles à l'entité soignée.

**Écrit par moi** (tous sous `…/scratchpad/t2-next/h4f1-critic/`) :
- `myexe.py` : lecteur de l'exécutable.
- `chk_tables.py` : tables sin/cos et de directions.
- `mymodel_orbit.py` : récurrence de l'orbite et relation de la poussée, sur les clés.
- `mymodel_c75.py` : modèle de C75 (orbite et vol), rejoué sur les vecteurs.
- `mymodel_driver.py` : modèle du pilote, rejoué sur les vecteurs.
- `scan_c75.py` et `scan_place19.py`.
- `critic_keys.py`, `critic_lock.py`, `critic_lock_full.py`, `critic_jump.py` : scénarios neufs sur la copie du banc.

## 2. Verdict par fait porteur

| Fait du rapport | Verdict | Base |
|---|---|---|
| 1–2 : pilote, phase 0 (garde, table `0x80023544` pour `0x2D`, enregistrements de 14 octets, boucle signée, sentinelle, phase +1 sans enchaînement, aucun test d'animation `0x33`) | CONFIRMÉ | Listing lu à la main, plus mon modèle : 2214 vecteurs comparables, 0 écart. |
| 3 : valeurs des tables (eau 1 : 40/60/80, 1024, 3072, 16, 7, base 0/85/170, durée 340 ; eau 2 aussi) | CONFIRMÉ | Lues avec `myexe.py`. |
| 4 : naissance (arguments, `+0x70 = 0xFE`, `+0x280 = p3` seul, `+0x28C` en reste à la C, `+0x290 = durée − compteur`) | CONFIRMÉ | Listing, plus les clés : angles 24/249/218, durées 300/280/260. |
| 5 : phase 1 (compteur de soin, soin à 30 avec son `0x31`, `0x34` à ≥ 60) | CONFIRMÉ | Listing, plus la clé : soin au tick 112, `0x34` au 142. |
| 6 : phase 2 (balayage 1..compte inclus, type `0x13`, `+0x290 > 0` signé, statut non testé) | CONFIRMÉ | Mon modèle le reproduit sans test de statut. |
| 7 : soin | CONFIRMÉ | 8 pas de générateur vérifiés (`rng0` → `rng1` au tick 112). PV 4→10, 11→12, 1→21 sur les clés. Le 2ᵉ argument `0x29` n'est pas lu. |
| 8 : `HeroHeals.LargeHeart` existe et est équivalent | CONFIRMÉ | Source lue : `AddLife(max(5, HpMax/2))`, quatre étincelles, Z + `0x100000`, `ForceZ 0x20000`, deux tirages seulement si l'effet est créé. `LifeVesselSfx = 0x31`. |
| 9 : C75 (décrément sauf Rond, rayon, angle, ellipse 3:2, `ForceZ`, lâcher, vol) | CONFIRMÉ | Voir §1. |
| 10 : tables sin/cos = `trunc(256·sin)`, `cos[k] = sin[k+64]`, `round` : 120 écarts | CONFIRMÉ | `chk_tables.py`. |
| 11 : `OffsetXList` et `OffsetYList` égales à `0x80023654` et `0x80023694` | CONFIRMÉ | Valeurs lues au source DLL : 0, −150, −294…, 512, 502…. |
| 12 : poussée = héros(fin t−1) + 3·sin·r + ForceX héros(fin t−1) − X orbe(fin t−1) | CONFIRMÉ | Voir le détail ci-dessous. |
| 13 : cycle de vie (rayon 80 puis 16 par tick, lâcher au 342, vol, atterrissages 381/382, objet libéré au 343) | CONFIRMÉ | Lignes des clés. |
| 14 : données du sprite 19 | CONFIRMÉ sauf la boîte | `map_alundra.json` : `MoreFlags 0x34`, `CanPickup 0x20`, ombre 3, load 254, tick 75, touch 0, deactivate 0, `BreakEffect 8`, `Flags 0x32034`. Boîte : voir C3. |
| 15 : le lâcher n'ajoute que Gravity, donc `ResyncControllerFromFlags` | CONFIRMÉ | `0x32134 − 0x32034 = 0x100`. Précédents : `EarthTome1Ai.cs:179`, `EarthTome2Ai.cs:202`, `BallAi.cs:104`. |
| 16 : `+0x70 = 0xFE` sans effet | CONFIRMÉ et renforcé | Le gestionnaire (A, 254) est `0x80061BCC`, dont le premier mot est `jr $ra` : une fonction vide. |
| 17–19 : effets au monde (touche d'ennemi, décor, héros) | CONFIRMÉ | `tgt_orbit_touch` : 9 tirages au 49, `+0x1D0 = 25`, 5000→4936 au 50. Morts aux bords : 64/9 px, 53/6 px, 47/1238 px, 69/953 px. |
| 20 : interruptions | CONFIRMÉ pour `hurt`, incomplet : voir C4 | Les 14 clés `hurt` : libéré à T pour T ≤ 142. T = 112 : pas de soin. T = 143, 200 : orbes vivants. T = 300 : libéré au 343. |
| 21 : annulation commune à `0x2D` et `0x2E` | CONFIRMÉ | Table `0x800233EC` lue : indices 14 et 15 → `0x80035148` → `jal 0x80034C54`. Les entrées `0x2B` et `0x31` sont neutres. |
| 22 : Rond tenu | CONFIRMÉ pour les chiffres, mais C5 | `circle_tap_200` : libéré au 348, son 3 au 200. `circle_hold_330_360` : 374. `circle_hold_343_350` : `ForceZ` 622592 de 342 à 350, 3 tirages par tick, atterrissage au 397. |
| 23 : requête, modes binaire et corrigé | CONFIRMÉ | `drop_near` et `three` : 0 ligne différente. `two_wrong_order` et `topslot` : 79 lignes, dès le tick 342. |
| 24 : `PreviousAdjustedForceX/Y` sans consommateur ; i2b non faite | CONFIRMÉ | `git grep` : seulement `EntityScriptProxy.cs:346-347`, la copie de `Clone` et le commentaire `ScriptedMotion.cs:630`. Les deux tests d'oracle y posent un marqueur. i2b READY (§1.14.3) correspond à la description. |
| §2–§3 : clés, vecteurs, mutants | CONFIRMÉ | Voir §1. |
| §4 : `[0x80127118]` sans membre | CONFIRMÉ | `git grep` vide dans `Alundra/`, `Alundra.Tests/` et le plan. Seul ce pilote lit ce mot. |
| §4 : `+0x280..+0x290` = `AIValues[0..9]`, sans accesseur 32 bits | CONFIRMÉ | `short[10]` à `//280` ; `TomeWords` ne couvre que `+0x274`. |
| §6 : prérequis et ordre | CONFIRMÉ avec précision | Voir C6. |
| Sections après §6 du rapport reçu | NON VÉRIFIABLE | Texte absent. |

**Détail du fait 12, que j'ai durci.** Sur `walk_east`, `walk_south_west` et `walk_north_into_wall`, l'hypothèse « héros de fin t−1, force comprise » donne 0, 3 (bord ouest) et 0 écart. L'hypothèse « force de fin t » donne 12, 13 et 6 écarts, tous aux ticks où la marche démarre (175–176 : ForceX 0 → 79 872 → 159 744). La poussée se lit donc bien avant la marche du tick. Côté DLL, c'est cohérent :
- `RunOneKinematicTick` écrit `entity.ForceX = plannedX` dans la moitié physique (`ScriptedMotion.cs:638`).
- L'orbe, en moitié événements, lit la valeur du tick précédent.
- `RunEntityBlock` fait passer `MovePlayer` en premier, donc le pilote précède les orbes. C'est la raison pour laquelle l'objet est libéré au 343 et non au 342.
- `RecycleDestroyedEntities` tourne avant le bloc.

## 3. Corrections

- **C1 : P8, Z de l'effet 26.** Pour `hurt62`, le rapport écrit `(5984464, 6115104, 524290)`. La clé donne `z = 524289` (repère binaire, donc 524288 en repère DLL). Le 524290 n'existe que pour un orbe au tick même de sa naissance : `hurt43`, et le troisième effet de `hurt83`.
- **C2 : « `water_cols5_12` égale à `cast_pf` ».** Deux lignes diffèrent, aux ticks 381 et 382. Seule la colonne pente (`+0x18C`) change : 4 au lieu de 0 pour les deux orbes qui se posent dans l'eau profonde. Le comportement est identique. Un test DLL qui compare la pente doit la prédire à 4 (`UpdateGroundSlope`).
- **C3 : « boîte 20×14×23 ».** Vrai pour l'animation 0 seulement, de S à S+23. L'animation passe à 1 à S+24 (ticks 66, 86, 106). La boîte devient 24×16×23 (valeurs `1572863`, `1048575` dans les clés). P15 couvre l'animation 1 au tick 342 mais pas ce basculement. Je propose une sonde P23 (§6).
- **C4 : « T ≥ 143 : aucune garde, les orbes continuent ».** Vrai pour une interruption qui change seulement l'animation du héros (état `0x31`).
  - Les sites de `CancelItemMode` couvrent d'autres cas : la branche verrouillée (`PlayerManager.cs:361`), les états sans gestionnaire (`:691`) et la nage, groupe Skip (`:768`).
  - Ils appellent le dispatcher, donc `0x80034C54`, à n'importe quelle phase.
  - Mes clés `crit_lock200` et `crit_lock342` (§5) le montrent : les trois orbes sont détruits avec un effet 26 chacun, et l'objet est libéré au tick même.
- **C5 : `circle_hold_343_350`.** La clé ne mesure pas qu'un relâchement répété. Le Rond appuyé au 343 arrive après que le pilote a libéré l'objet, dans le même tick. Le `TryUseItem` du tick voit le front et relance un lancer complet : `inuse` reste 45, compteur 0, phase 0, PM 3→2, animation `0x32`, et l'objet n'est jamais libéré dans la fenêtre de la clé. Les colonnes objet, PM et animation du héros divergent donc à partir du 343, pour la clé binaire comme pour `…_circfix` (même nouveau lancer). Le test DLL doit les prédire.
- **C6 : dépendance à i2b.** Elle est dure, mais seulement pour les phases qui exécutent la poussée.
  - A1 (accesseurs, tables, `OrbTick` hors monde, `Cancel`) peut précéder i2b.
  - A2 (tests de monde) et B ne le peuvent pas : P2, P3, P5, P11 et P21 supposent la poussée consommée.
  - D-E20-88 ordonne h1, h2, i2b, h4e2 puis h4f1, avec une relecture fraîche de plan par tranche. Le HEAD de départ de h4f1 aura changé : T0 doit être refait à ce HEAD, pas recopié.

## 4. Manques

1. **Aucun orbe n'est tué en phase 2 dans les 50 clés.** Les morts des clés relief et bord ont toutes lieu avant 143. Le cas a un orbe mort avec `+0x290 > 0`, statut 4, qui reste un tick dans la table.
   - La clé `crit_edge_west_x40` le mesure : morts aux ticks 175, 199 et 223, objet libéré au 224 (donc au tick qui suit la mort du dernier orbe).
   - En DLL, le balayage de phase 2 doit être aveugle au statut. Il voit l'orbe mort jusqu'au recyclage et ne le voit plus ensuite. Un balayage sur `SpawnedEntities`, qui retire l'orbe au recyclage de tête de tick, donne 224.
2. **Aucune clé n'a le héros en l'air.** `ForceZ = hZ − Z + 0x80000` (listing `0x8007BED8-0x8007BEF4`) est lu, pas mesuré. Ma clé `crit_jump200` donne : orbe Z(t) = Z héros(t−1) + `0x80000` sur 654 des 657 ticks d'orbite. Les 3 exceptions sont les ticks de naissance.
3. **Annulation avec l'orbe dans le dernier emplacement.** Aucune clé ne le fait. `crit_lock100_one_free` le fait : 62 leurres, l'orbe en emplacement 63 est détruit avec un effet 26, le compte passe de 63 à 62. Ceci couvre la borne inclusive de `0x80034C54`.
4. **Source du Rond tenu en production.** Le rapport propose `state.TickPad.ButtonsHold & PadState.Circle`.
   - C'est correct en production : le monde pilote les ticks (`DrivesEntityTicks` = `_world?.Game != null`) et `GameState.TickPad` est avancé en tête de tick.
   - Dans un banc de test à hôte factice, l'entité ne tourne pas du tout. Le test doit appeler `TickPad.Update(hold)` lui-même, car `SelfDrivenTickPad` est celui du héros seul.
5. **Placements statiques du sprite 19.** J'ai balayé les 483 cartes de `SpriteInfo.Entities` : aucun placement (page globale, indice 19). J'ai aussi balayé les 484 fichiers `map_*.json` : seul `map_alundra.json` porte un enregistrement avec `ProgramTick = 75`, c'est le sprite 19. `SpriteTypes = {19}` est donc exhaustif et C75 n'est atteignable que par le tome.

## 5. Mes clés supplémentaires

Même banc (copie), repère binaire (DLL = Z − 1), une exécution reproduite deux fois. Les clés verrou appellent le dispatcher `0x800350C0` en tête du tick T. La cause du verrou n'est pas émulée : c'est une INFÉRENCE sur le site d'appel, mais le code d'annulation est le vrai. Fichiers sous `…/h4f1-critic/` :

| Clé | Fichier | MD5 (2 exécutions) | Prédiction |
|---|---|---|---|
| `crit_edge_west_x40` (héros en (40, 100)) | `ckeys/edge_w40.json` | `bd708f50fa805b597d0fd448f502e3a1` | Morts au bord ouest aux ticks 175 (emplacement 1, durée 168), 199 (2, 144), 223 (3, 120), toutes à x = 9,0 px. Objet libéré au 224. Aucun lâcher, aucun tirage après le 112. |
| `crit_lock200` | `clock/lock200.json` | `5259976b701153d2e5720d0f81fcd762` | Trois effets `(0, 26, 0, x, y, z)` dans l'ordre des emplacements : (7956400, 5472800, 524289), (4276528, 6257248, 524289), (7202560, 7867744, 524289). Orbes détruits, objet libéré au 200, 0 tirage. |
| `crit_lock342` | `clock/lock342.json` | `3e84f51face46f479e55e5df10a8df4a` | Effets en (7711840, 6459360), (6006400, 6061600), (6192688, 7100224), tous à z = 524289. Aucun lâcher ni tirage. Objet libéré au 342. |
| `crit_lock100_one_free` (62 leurres) | `clock/lockfull100.json` | `6c75c4e6fd2a4d0181118ad76b1bc7b7` | Orbe en emplacement 63. Un effet en (5460112, 6040864, 524289). Orbe détruit, compte 63 → 62, objet libéré au 100. |
| `crit_jump200` (Croix aux ticks 200 à 202) | `cjump/jump200.json` | `3bebc3130783a03d39dce66b054f152c` | Héros à z = 327 681 au 200, 1 802 241 au 210, retour à z = 1 au 222. Orbe Z(t) = Z héros(t−1) + `0x80000`, sur 654 des 657 ticks d'orbite. |

## 6. Sondes T0 : corrections et ajouts

- **P8** : Z de l'effet 26 pour `hurt62` = 524289 (C1).
- **P12/P13** : ajouter au test de `circle_hold_343_350` le nouveau lancer au 343 (PM 2, phase 0, animation `0x32`).
- **P15** : ajouter la sonde du basculement d'animation. **P23** : l'animation passe de 0 à 1 aux ticks 66, 86 et 106, avec la boîte 24×16×23 ensuite.
- **P24 (neuve)** : `crit_edge_west_x40`. Objet libéré à 224, pas 223 ni 225. Le balayage ne compte pas l'orbe mort après recyclage.
- **P25 (neuve)** : `crit_lock200`, `crit_lock342` et `crit_lock100_one_free` passent par le site « branche verrouillée » de `CancelItemMode`. Le test de monde doit viser ce site, pas seulement `ItemCancelForTests`.
- **P26 (neuve)** : `crit_jump200`. `ForceZ` suit le Z du héros du tick précédent.
- **P3** : la valeur à lire est `hero.ForceX/Y` telle que l'orbe la lit en moitié événements. J'ai vérifié par le source qu'elle est écrite en moitié physique ; la prédiction du rapport tient.
- **Fusion avec h4e1** : `DistanceKey(caller, entity)` rend un `int` signé. La signature dans l'arbre d'h4e1 est `DistanceKey(EntityScriptProxy caller, EntityScriptProxy entity)`. L'appel `DistanceKey(orbe, premier)` du rapport est cohérent. Le corps est encore un squelette qui rend `0x6401`.

## 7. Mots du binaire : compléments à la table de correspondance

Le rapport couvre tous les mots utiles sauf deux écritures de `DestroyEntityNoFx` (`0x8003A774`) que le balayage des vecteurs montre (`mapping_scan.txt`) :
- **`+0x228` ← −1** : écrit dans 375 vecteurs du pilote et 235 de l'annulation. La DLL le porte par `EventTrigger` (`ScriptHelper.ProgramUnknown`), via `DestroyEntity(entity)` à un argument. L'adaptateur doit le comparer ou le déclarer porté.
- **`+0x2C` du porteur ← 0** : même appel, vecteurs `binary_only` (175 et 111).

`[0x80127118]` reste le seul mot lu par le pilote sans membre. Les accesseurs 32 bits des cinq mots et les tables de 256 entrées restent à poser, comme le dit le rapport.

## 8. Tests existants qui bougeraient (liste prédite)

Ajout de la clé `(C, 75)` en `CreateForProduction`. Au HEAD, cinq tests épinglent la somme des clés. Huit modifications :

- `NativeSpriteRegistryTests.cs:60` : `+ WaterTome1Ai.Keys.Count` dans l'expression.
- `LiftableAiRegistrationTests.cs` : `WaterTome1Ai.Register(sum)` après `:86`, et `+ WaterTome1Ai.Keys.Count` à `:89`.
- `BallFlamesTests.cs` : `WaterTome1Ai.Register(sum)` après `:237` (méthode `Sum()`), et le compte à `:250`.
- `ChargedArrowAiTests.cs` : `WaterTome1Ai.Register(sum)` après `:246`, et le compte à `:251`.
- `WaveSwordLifeTests.cs:187` : `+ WaterTome1Ai.Keys.Count`.

Ne bougent pas :
- `HeroItemUseTests.A3_EveryItemOfTheTableThatIsNotAHole…` passe par les coutures de test (`Seams(rig)`). Il couvre déjà `0x2D`.
- `TomeStartTests` appelle `TomeStart` directement.
- `PillarAiRegistrationTests.cs:55` (`TryGet(C, 75, 430)` faux) reste vrai, le type 430 n'étant pas 19. À garder comme témoin.
- Les deux tests par réflexion sur les champs de `EntityScriptProxy` lisent tous les champs primitifs. Un champ « Hero only » de plus s'y ajoute des deux côtés sans changer le résultat.
- Les préréglages de `TestSaves` ne bougent que si la recette en ajoute un.

## 9. Risques, mutants

- **Ordre d'exécution** : h1, h2, i2b, h4e2 puis h4f1 (D-E20-88). Chaque tranche repasse par une relecture fraîche. T0 de h4f1 se refait au HEAD de départ. `PlayerManager.cs` (les trois branches), `EntityScriptProxy.cs` et `TomeWords.cs` sont touchés aussi par h4e1 : exécution sérielle.
- **Tirages de l'effet de soin** : ils se font à l'application de la file de `EffectStage` (ADR-0077). À vérifier : après la trame, l'état du générateur égale `rng2` de la clé (P4).
- **Atterrissage et mort de l'orbe** : repose sur `DeactivateOnImpact` avec `IsOnGround != 0` (`EntityScriptProxy.cs:1993`). Ses écrivains sont les pas verticaux du tick. C'est le cas à couvrir par P6.
- **Mutants que leur test nommé ne peut pas tuer**
  - Borne de l'annulation (exclusive) : aucune clé du découvreur ne met un orbe dans le dernier emplacement ; seuls les vecteurs d'annulation la tuent. `crit_lock100_one_free` ferme le trou au niveau du monde.
  - Balayage de phase 2 « statut 2 exigé » : aucune clé n'a d'orbe de statut ≠ 2 avec durée positive au moment du balayage. Seuls les vecteurs le tuent. `crit_edge_west_x40` montre que le cas réel passe par le recyclage, pas par le statut.
  - Z du héros en l'air : aucune clé du découvreur ne tue un mutant « Z fixe » ; `crit_jump200` le tue.
- **Équivalents confirmés** : le seuil `0x383F`, et les étincelles à l'entité soignée (domaine comparable = le héros).

## 10. Défauts de l'original, questions à l'auteur

**Défaut candidat (déjà dans le rapport)** : le lâcher laisse la durée à 0. Un Rond tenu au tick qui suit le départ relance donc le lâcher à chaque tick tenu (nouvelle direction tirée, `ForceZ` remis, atterrissage tardif). Je précise l'atteignabilité. Le Rond doit être maintenu à partir du tick 343 exactement, après la sortie des orbes. Une prise plus tôt gèle le décompte et retarde le départ, ce qui est un autre comportement (`circle_hold_330_360`, `circle_tap_200`). La fenêtre est donc d'une image à 50 Hz, et l'appui lance en plus un nouveau sort (C5). L'impact en jeu est faible.

**Question à l'auteur.** Si le joueur appuie sur Rond à l'image exacte qui suit le départ des orbes et reste appuyé, l'original relance les orbes à chaque image dans une direction au hasard tant que le bouton est enfoncé, et lance en même temps un nouveau tome (un PM de moins). Corriger (les orbes partent une seule fois) ou garder le comportement de l'original ?
- **Défaut proposé : corriger**, selon la règle de l'auteur sur les défauts avérés. Coût : une écriture de plus que le binaire dans le lâcher, pour une chose qui ne se voit presque jamais. La clé de comparaison est alors `circle_hold_343_350_circfix`.

**À signaler sans question** : une séquence qui verrouille le héros pendant l'orbite fait disparaître les trois orbes dans un petit éclat (effet 26). C'est le comportement de l'original (C4). Défaut : comme l'original.

## 11. Chemins

Dossier de la critique : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4f1-critic/`

- Rejeu : `keysA/` (50 clés + `manifest.txt`), `keysA.log`, `vecA/` (5 fichiers de vecteurs), `vecA.log`, `selftestA.log`.
- Copie du banc du découvreur : `w/` (`h4o`, `vech`, `tools`).
- Modèles et lecteurs : `myexe.py`, `chk_tables.py`, `mymodel_orbit.py`, `mymodel_c75.py`, `mymodel_driver.py`, `scan_c75.py`, `scan_place19.py`.
- Scénarios neufs : `critic_keys.py`, `critic_lock.py`, `critic_lock_full.py`, `critic_jump.py`.
- Clés neuves : `ckeys/edge_w40.json`, `clock/lock200.json`, `clock/lock342.json`, `clock/lockfull100.json`, `cjump/jump200.json`.
- Doubles exécutions : `ckeys2/`, `clock2/`, `cjump2/`.
- Copie de lecture de `PlayerManager.cs` au HEAD : `PlayerManager.head.cs`.

Exécutable lu : `D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted/ALUN_CD.EXE` (SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`, vérifié).
