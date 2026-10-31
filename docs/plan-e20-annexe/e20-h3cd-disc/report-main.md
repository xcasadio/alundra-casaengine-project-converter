# Rapport de préparation : E20.h3c (les haricots) et E20.h3d (le pot magique)

Lecture seule. Je n'ai rien écrit dans le dépôt ni dans le sous-module, rien commité, et je n'ai lancé ni build ni test dotnet. Le DLL et le moteur ont été lus par `git show HEAD:` (HEAD `539d4cf4`). Le binaire est `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`, vérifié.

Étiquettes : [FAIT] vu au binaire, aux données ou au code. [MESURÉ] mesuré dans l'oracle (interpréteur MIPS sur le vrai code, que j'ai rejoué depuis des copies). [INFÉRENCE] déduit ; je dis sur quoi. [INCONNU] non établi.

## 0. Synthèse

1. **L'objet `0x1F` est le jumeau de la bombe**, en plus simple.
   - Le départ fait 63 instructions (bombe : 81) et ne plafonne pas le nombre d'haricots. Le pilote fait 23, l'annulation 34.
   - L'objet est plus simple que la bombe : pas de fusée, pas d'étincelles, pas d'explosion, pas de chaîne, pas de coupe d'herbe.
   - C73 (le tick) fait 27 instructions, E21 (la désactivation) 43. Le haricot n'est pas une attaque. Son seul effet utile : E21 réveille un pot magique posé sous lui.
2. **Le pot est un tremplin.** A20 fait 3 instructions, C74 en fait 124. Mesure neuve : un héros qui attend 28 ticks sur un pot réveillé monte à 99 px d'apex, contre 27,5 px pour un saut normal.
3. **Au HEAD**, Rond avec les haricots ne fait rien et ne joue aucun son (bouchon nommé). Un pot est un bloc solide inerte de 16 px.
4. **La carte 144 est le tutoriel d'origine.**
   - Nava y donne les haricots, le pot est à 2 cases de l'arrivée, et un coffre se trouve sur une corniche à +48 px juste au nord du pot.
   - Un saut normal depuis le pot dormant monte à 43,5 px : il manque 4,5 px pour la corniche. Le pot réveillé monte à 99 px.
   - [INFÉRENCE] Le décor est dessiné pour ça. Ce sont des chiffres mesurés, mais l'intention de conception est une déduction.
5. **Correction à la lecture de h3** : les 39 pots se répartissent en 33 pots natifs sur 15 cartes et 6 pots de la carte 60 pilotés par des programmes de carte (§2.5).
6. **Rien n'indique de travail moteur** : le DLL porte déjà l'ordre des passes du binaire, l'appui `+0x12C` et les porteurs mobiles (ascenseur). Les risques sont des écarts d'un tick, à trancher en T0 avec des clés sans tolérance (§8).
7. Les keys et vecteurs du pot (le prérequis « vecteurs C74 à écrire » de h3) sont prêts : `goldens_pot.json` et trois clés de grand saut (§6).

## 1. Méthode

- Relu au désassemblage : départ, pilote, annulation, C73, E21, A20, C74, la table de sauts de C74.
- Scan de l'image entière pour la constante `0x199` et pour les appelants des sept fonctions.
- Rejoué depuis des copies : les 6 scénarios de haricots du lecteur (tous **identiques** à leurs jumeaux stockés) et le scénario du vrai pot du critique (identique).
- Rejoué sur vecteurs aléatoires contre les modèles du critique : `start_beans`, `drv_beans`, `cancel_beans`, C73, E21 (3000 vecteurs chacun) et A20, C74 (4000 chacun). Résultat : 0 écart, couverture 63/63, 23/23, 34/34, 27/27, 43/43, 3/3, 124/124.
- Scénarios neufs : le héros sur un vrai pot (§2.3).
- Recensement des 483 cartes exportées et des 122 sauvegardes `tools/Saves/`.

## 2. Faits

### 2.1 L'objet `0x1F` : départ, pilote, annulation

- **F1** [FAIT]
  - `UseItem` `0x8003499C` aiguille `0x1F` par la table `0x8002339C` vers `0x800349FC`, qui fait `jal 0x80034224`.
  - Retour 0 : `[0x80127164] = objet`, `[0x8012715C] = 0`, `[0x80127160] = 0` (`0x80034A88`).
  - Les seuls appelants directs trouvés par le scan de l'image : `0x800349FC` (départ), `0x80035108` (annulation, par l'aiguillage `0x800350C0`) et `0x80036394` (pilote).
- **F2** [FAIT, relu et rejoué] Départ `0x80034224` :
  - Il refuse avec le son 3 et retourne 1 si `H+0x2C != 0`, ou `H+0x18C == 4` (eau profonde), ou `[0x80127164] != 0`.
  - Il appelle `SpawnWarpEntity(H, page globale, index 1, position du héros)`. Si le résultat est nul, il retourne 1 sans son.
  - Sinon : `H+0x2C = objet`, `objet+0x28 = H`, `H+0x88 = 5` (`0x0B` si `H+0x144 != 0`, c'est-à-dire en l'air), décalage `+0x30/34/38`, retour 0.
  - Rien ne teste les PM ni l'inventaire.
- **F3** [FAIT] Pilote `0x80035204` :
  - Retourne 1 si le lien est nul ou si `type != 1`.
  - Retourne 0 si la pente n'est pas 4.
  - Sur pente 4, appelle l'aiguillage d'annulation puis retourne 1.
- **F4** [FAIT]
  - Annulation `0x80034ACC` : elle sort si le lien est nul, si `type != 1` ou si `C+0x24 != 0`. Sinon : `H+0x2C = 0`, effet global 8 à la position de l'objet, puis `DestroyEntity` à un argument (`0x8003A774`). Pas de butin, pas d'effet attaché, `C+0x28` n'est pas effacé.
  - Elle est appelée par le contrôle verrouillé (`0x80031BFC`), les états sans gestionnaire (`0x80032758`), la case de sortie (`0x80032770`), la mort (`0x800327B4`) et la pente 4 du pilote.
  - Écart avec la décompilation (D1) : le binaire teste `+0x24`, la décompilation `+0x20`. Le binaire gagne.

| | Bombe `0x23` | Haricots `0x1F` |
|---|---|---|
| Départ | `0x8003453C`, 81 instr. | `0x80034224`, 63 instr. |
| Refus | porte, pente 4, objet en cours, ≥ 3 entités de type 2 | porte, pente 4, objet en cours (pas de plafond) |
| Naissance | page globale, index 2 | page globale, index 1 |
| Après la naissance | `+0x274 = 0xF0`, lien | lien seul |
| Pilote / annulation | `0x800352C4` / `0x80034B54`, fumée = effet 12 | `0x80035204` / `0x80034ACC`, fumée = effet 8 |
| C | C62, 186 instr. | C73, 27 instr. |
| D / E | D30 / E12 | aucun D / E21 |
| Attaque | oui (attribut 4, puissance 5) | non (`AttackCount` 0) |

- **F5** [FAIT, critique de h3 R1] Rond démarre l'objet depuis 63 états sur 80 : il interrompt un coup d'épée, et il peut démarrer en l'air (animation `0x0B`).
- **F6** [FAIT] Le menu Start est refusé tant que `[0x80127164] != 0` (garde `0x8002BC90`).
  - La bombe se libère d'elle-même en 243 ticks au plus. Les haricots n'ont aucun minuteur : on peut les tenir indéfiniment.
  - Le DLL porte déjà cette garde, générique sur `ItemInUse` (`InventoryDirector.cs:419-421`).

### 2.2 Le haricot : C73 et E21

- **F7** [FAIT, rejoué 3000 vecteurs, 27/27] C73 `0x8007BB30` :
  - Porté (`E+0x28 != 0`) avec `E+0x24 == 0` : `E+0x88 = 0`.
  - Porté avec un code de lancer : `E+0x88 = 2` (vol), `E+0x24 = 0`, `H+0x2C = 0`, `E+0x6C |= 0x10` (DeactivateOnImpact), `E+0x28 = 0`.
  - Libre : si `IsOnGround` (`+0x144`), `E+0x10 = 3`.
  - Pas de rebond, pas d'étincelles, pas de tirage du générateur.
- **F8** [FAIT, 43/43] E21 `0x8007F7CC` :
  - Soit `S = E+0x12C` (l'appui). Si `S != 0`, `S.+0x68 == 0x199` et `S.+0x88 == 0` : `S.+0x88 = 1` (le pot se réveille) et `DestroyEntity(E)` à un argument. La graine disparaît sans effet attaché.
  - La fonction continue ensuite sur le même chemin que E12 :
    - si `E+0x88 == 1` et `E+0xAC == 1`, alors `DestroyEntity(E, -1)` (effet de bris 8 de l'en-tête de la fiche) ;
    - sinon `E+0x88 = 1` et `E+0x6C = (E+0x6C | 0x40) & ~0x30`.
- **F9** [FAIT] La constante `0x199` n'apparaît qu'une fois dans toute l'image, en `0x8007F7E8` (E21). Le pot n'est reconnu par aucun autre code.
- **F10** [FAIT, données et rapport de h3]
  - Indicateurs du haricot : `0x332380` (Collidable, Gravity, genre 1, NoObstacleSlide, ombre 3, DestroyOnSlidingSlope, DestroyOnVramFlags).
  - Boîte 21×15×16, décalage (-10,-7,0), effet de bris 8, `AttackCount` 0.
  - C73 n'efface **pas** `Collidable` au lancer (contrairement à C23). Le haricot lancé reste donc un obstacle et entre dans la liste des collidables.
- **F11** [MESURÉ, `bin/results/scenarios/beans_basic.txt` rejoué identique] Chronologie, Rond au tick 4 (T) et Carré au tick 50 (Ts) :
  - T : statut 1, son 44. T+1 : statut 2.
  - Levée de 36 ticks, puis portage.
  - Ts : lâché (animation 2, son 26). Atterrissage à Ts+22, statut 3 à Ts+23, fin d'animation à Ts+24.
  - Ts+25 : statut 4 et effet 8. Ts+26 : case libre.
  - Éclatement 3 ticks après l'atterrissage. Portée : 34,5 px à l'est et à l'ouest, 23 px au nord et au sud.
  - Eau profonde : détruit au tick d'atterrissage, effet 6 (`beans_water.txt`).
  - Blessé en portant : lâché au tick de la blessure (`beans_hurt.txt`).

### 2.3 Le pot : A20, C74, géométrie, animations, mesures

- **F12** [FAIT, `data-extracted/data/map_12.json` `SpriteRecords[153].Header`]
  - `MoreFlags` 128, `CanPickup` 96, soit les indicateurs `0x6080` (Collidable, NoObstacleSlide, NoRiders). Pas de Gravity.
  - `ProgramLoad` 20 et `ProgramTick` 74, aucun autre code.
  - Décalage (-12,-8,+12), taille 24×16×4 : le haut de la boîte est à 16 px au-dessus de l'origine du pot.
  - Type d'entité : `0x100 + 153 = 409 = 0x199`.
  - Mots de table : A20 `0x800C4B84`, C73 `0x800C5058`, C74 `0x800C505C`, E21 `0x800C5788`.
- **F13** [FAIT, relu et rejoué 4000 vecteurs, 3/3 et 124/124]
  - A20 `0x800619DC` : `+0x274 = PosZ` (le Z de repos).
  - C74 `0x8007BB9C` agit selon `TargetAnimationId`. Table de sauts `0x8002821C` : 1 → `0x8007BBDC`, 2 → `0x8007BCC4`, 3 → `0x8007BD00`, 4 → `0x8007BD1C`, 5 → `0x8007BD64`. Hors de 1 à 5, il ne fait rien (le pot dormant est en animation 0).

| Animation | Ce que fait C74 |
|---|---|
| 1 (réveil) | si `(+0x1C & 3) == 0` : effet 14 à (x, y, z) du pot ; si l'effet est obtenu, deux pas du générateur et écriture de `+0x54`, `+0x58` et `+0x5C = 0x20000` |
| 2 (repos) | `ForceZ = (repos - Z) >> 1` (soustraction sur 32 bits puis décalage signé). Si `H+0x12C == pot` : `ForceZ = -0x8000` et animation 3 |
| 3 | si le héros n'est plus sur le pot : animation 2 |
| 4 (maintien) | si le héros n'est plus sur le pot : si `H.ForceZ > 0`, alors `H.ForceZ = 0x98000` et animation 5 ; sinon animation 2 |
| 5 | `ForceZ = (repos - Z) >> 1` |

- **F14** [FAIT] L'effet du pot écrit trois champs (`+0x54`, `+0x58`, `+0x5C = 0x20000`), là où l'étincelle de C62 n'en écrit que deux (`+0x54`, `+0x58`).
- **F15** [FAIT, critique A5] Les deux tirages du générateur n'ont lieu que si l'effet est obtenu.
- **F16** [FAIT, `map_12.json`] Sons des animations du pot : 31 (animations 1 et 3), 86 (animation 5). Les fichiers `sfx_0031.wav` et `sfx_0086.wav` existent dans `alundra-project/Sounds/`. L'effet global 14 existe (29 effets exportés).
- **F17** [MESURÉ] Scénario « vrai pot de la carte 12 » du critique, rejoué identique : atterrissage du haricot sur le pot, puis
  - animation 1 de t64 à t86 (22 ticks, son 31) ;
  - effet 14 aux ticks 65, 69, 73, 77, 81 et 85 ;
  - animation 2 à t86 ;
  - le haricot est détruit sans effet 8.
- **F18** [MESURÉ, neuf, `out/potjump_wake.txt`] Un héros posé sur un pot réveillé. Les ticks sont ceux du scénario, le héros est posé au tick 90.

| Tick | Événement |
|---|---|
| 91 | pot en animation 3 (son 31), `ForceZ = -0,5 px/tick` ; le héros descend avec lui (appui = pot) |
| 91 à 114 | enfoncement jusqu'à Z = -12,0 (le bas de la boîte touche le sol, 12 px de décalage) ; héros à 4,0 |
| 119 | animation 4 (maintien) : le pot reste enfoncé, héros immobile à 4,0 |
| 140 | Cross : décollage (z 9,0, `ForceZ` 5,0 px, son 10) |
| 141 | appui à 0, rien |
| 142 | `H.ForceZ` posé à `0x98000` puis -`0x8000` par la physique, donc 9,0 px au premier pas ; pot en animation 5 (son 86) |
| 159-160 | apex à z = 99,0 (le sol du banc est à 0 ; le haut du pot au repos est à 16) |
| 178 | atterrissage sur le pot à z = 16,0 (38 ticks de vol, contre 21 pour un saut normal) |
| 179-180 | appui reposé, le cycle recommence (animation 3 au tick 180) |

  Le pot reprend sa position par moitiés successives : -12, -6, -3... jusqu'au repos à t160 (animation 5, 18 ticks), puis animation 2.
- **F19** [MESURÉ, `out/potjump_early100.txt` et `potjump_early117.txt`] Sauter pendant l'animation 3 (avant les 28 ticks d'enfoncement) donne un **saut normal**. Seule l'animation 4 déclenche le grand saut.
- **F20** [MESURÉ, `out/potjump_nowake.txt` et `potjump_control.txt`]
  - Le pot dormant est un bloc solide de 16 px : le héros s'y tient à z = 16, un saut depuis le bloc culmine à 43,5 (16 + 27,5).
  - Le saut normal au sol culmine à 27,5, après 21 ticks.

### 2.4 Interaction haricot / pot

- **F21** [MESURÉ, critique + replay] E21 lit `S = +0x12C` de la graine au tick qui suit celui du statut 3. L'appui de la graine est recalculé à la passe des listes (`0x800384F4`, CheckRidingEntities), donc visible au tick suivant.
- **F22** Les deux conditions du réveil sont `S.+0x88 == 0` (pot dormant) et `S.+0x68 == 0x199`. Un second haricot sur un pot déjà réveillé éclate normalement.
- **F23** [FAIT, entité recréée au chargement] Un pot se rendort à chaque entrée dans la carte : rien ne survit à un chargement.

### 2.5 Cartes, pots, sauvegardes

- **F24** [FAIT, recensement des 483 cartes, `census/pots1.txt`] 39 enregistrements « Pot magique » sur 16 cartes. **33 sont natifs** (programme C nul, donc C74) sur 15 cartes : 12, 14, 15, 17, 77, 139, 144, 145, 342, 356, 380, 407, 431, 439, 447. **6 sont de la carte 60** (« Torla Buggy », ancienne version de Torla) et portent des programmes de carte (C[1], C[4] ×4, C[10]) qui emploient des opcodes non portés (`0x6A` à `0x6C`) : hors tranche. Ils exécutent quand même A20 si l'index A de l'enregistrement est nul.
- **F25** [FAIT] Aucune carte de la chaîne des 30 cartes n'a de pot, et aucune ne donne les haricots. Donneurs : la carte 144 (Nava, C[14], `0x82 [31]`) ; les cartes 17 et 439 (B[1], un trousseau de débogage complet après le drapeau G1221) ; un objet posé sur la carte 11 (zone de débogage, `I31_Haricots de Jack`).
- **F26** [FAIT + MESURÉ] **Carte 144**, enregistrement 42 : pot en tuile (11,15), niveau 1 (hauteur de cellule 1 = 16 px).
  - Corniche : cellules (10..13, 14) à la hauteur 4, soit +48 px, juste au nord du pot. Le coffre « Coffre au trésor » (enregistrement 43, Contents 79 = `I79_Bec en or`) est en (10,14).
  - Colonne 14 à la hauteur 5 (mur est).
  - Distance : saut normal 27,5 px < 48 ; pot dormant + saut normal 43,5 px < 48 ; pot réveillé 99 px > 48.
- **F27** [FAIT, `tools/Saves/`] Sur 122 sauvegardes réelles, 66 contiennent les haricots. Six sont sur une carte à pot :
  - `191-nava` (carte 144, arrivée en tuile (10,18) niveau 1, haricots possédés, Rond = bombe),
  - `200-canal-souterrain` (carte 77),
  - `201-after-canal-souterrain` (carte 17),
  - `240-after-nirude` (carte 17),
  - `341-nava` (carte 431),
  - `earth-magic-lv2-bug` (carte 17).
- **F28** [FAIT] Les préréglages actuels de `Alundra/SaveGames/TestSaves.cs` : aucun ne contient les haricots. Le modèle est `bombe-m14` (ligne 240, `Item: 35`). La documentation est `docs/test-saves.md:261`.
- **F29** [FAIT, `census/pots3.py`] Presque tous les pots ont, à distance 1 ou 2, des cellules de 3 à 6 unités de hauteur de plus (48 à 96 px).
  - Exemples : carte 12 et sa copie 407 : +5 (80 px) ; carte 77 pot (12,42) : +6 (96 px) ; carte 380 : huit pots sur des hauteurs 2, 5, 11, 14, 20, 23, 29, 29.
  - Le grand saut monte à environ 83 px au-dessus du haut du pot, 99 px au-dessus du sol.
  - [INFÉRENCE] Les pots sont placés pour franchir ces murs.

## 3. Ce que fait le portage au HEAD

Toutes ces lectures sont des lectures de code, non exécutées.

- **F30** `PlayerManager.StartItem` (`Alundra/Hero/PlayerManager.cs:1103-1126`) aiguille `0x23` vers `BombAi.Start`, le reste vers `ItemStartStub` (`:1133`), qui répond 1 sans son. Le pilote (`UpdateItemUseDriver`, `:2016-2037`) et l'annulation (`CancelItemMode`, `:847-870`) font de même. Résultat : Rond avec les haricots ne fait rien.
- **F31** Le registre (`Alundra/Ai/NativeSpriteRegistry.cs:38-57`) ne contient aucune des clés (C,73), (E,21), (A,20), (C,74). Aucune mention de `409` ni de `0x199` dans `Alundra/` ni dans `Alundra.Tests/`. Les clés non enregistrées sont des no-ops comptés.
- **F32** Modèle direct : `Alundra/Ai/Items/BombAi.cs`
  - `Start` (`:169`), `Drive` (`:217`), `Cancel` (`:237`), `Tick` (`:262`), `Register` (`:47`).
  - La naissance se fait par `SpawnEntityBySpriteIndex`, suivie de `JoinsBirthTick = false`, `PutInHands`, `PushLogicalPositionToRoot(keepSubPixel: true)`.
  - L'oracle donne la même naissance pour le haricot (statut 1 puis 2). Les tests de h3b ont tous été écrits sur ce modèle.
- **F33** Modèle pour le pot : `Alundra/Ai/Objects/WaterDropAi.cs`.
  - C'est le seul couple A+C déjà porté (A19, C71). Il lit `RidingEntity` et pose `Bytes[]`.
  - `BallAi` et `ChargedArrowAi` utilisent `FrameCounter & 3` pour un effet périodique, exactement le cas du pot (`+0x1C`).
  - L'API d'effets : `EffectStage.CreateNow` (`EffectStage.cs:199`) et `EffectSlot.ForceX/Y/Z` (`EffectSlot.cs:44-48`).
- **F34** L'ordre des passes d'un tick (`WorldProxy.RunEntityBlock`, `Alundra/Maps/WorldProxy.cs:2915-3040`) est celui du binaire : MovePlayer, programmes des entités, relance des déclencheurs, compteurs, listes (`RefreshUpdateProxiesAndCollidables`, `:3817`), horloge d'animation, physique, passe de fin. L'écriture de `H.ForceZ` par le pot (passe des programmes) précède la physique du héros, comme dans le binaire.
- **F35** L'appui existe déjà.
  - `EntitySupport.UpdateRidingEntities` (`Alundra/Physics/EntitySupport.cs:288`) boucle sur **tous** les collidables ayant Gravity et pas NoRiders. Le haricot (Collidable + Gravity, `PlatformEntity` nul après le lancer) y est, donc `RidingEntity` est calculé pour lui.
  - L'entité née par l'interface entre dans `_spawnedEntities`, donc dans les collidables au tick suivant (`SpawnEntityBySpriteIndex`, `WorldProxy.cs:3554`).
  - Pour le héros, `UpdateRidingEntityOfHero` (`EntitySupport.cs:308`) recalcule l'appui à chaque tick (`ScriptedMotion.cs:204`).
  - [INFÉRENCE] La réserve de la critique A7 est donc très probablement levée par construction. T0 doit la confirmer par un test.
- **F36** Un porteur mobile sans gravité est déjà porté : `PeekTickForceZ` (`EntityScriptProxy.cs:1098`) laisse `ForceZ` inchangé sans gravité, `CarrierTickForceZ` (`:1121`) le passe au passager, et `RunHeroVerticalTick` (`ScriptedMotion.cs:260`) copie la force du porteur au héros (cas de l'ascenseur de la carte 22, D5b).
- **F37** Le prefab « Pot magique (boïng) » (animations 0 à 5 en quatre directions, contrôleur en mode script) et le prefab « Haricots de Jack » existent dans `alundra-project/Entities/`. Le pot est donc aujourd'hui un bloc solide inerte (animation 0).
- **F38** `Bytes[0..3]` est déjà utilisé comme mot `+0x274` (`BombAi.Fuse`).
- **F39** `PickEventTrigger` (`EntityScriptProxy.cs:1931`) sait lancer E sur `DeactivateOnImpact` (bit `0x10`, que C73 pose au lancer), sur un trou (`DestroyOnVramFlags`) et sur la pente 4 (`DestroyOnSlidingSlope`).
- **F40** [INFÉRENCE] Aucun fichier de `CasaEngineMonogame/` n'est cité par ces fonctionnalités. Je ne vois aucun manque moteur connu.

## 4. Ce qui manque

**DLL**
- Un `BeansAi.cs` : départ, pilote, annulation, C73, E21 avec le test du pot, `Keys`, `Register`.
- Un `MagicPotAi.cs` (de préférence `Alundra/Ai/Props/`) : A20, C74, `Keys`, `Register`.
- Trois branches `0x1F` dans `PlayerManager` (aux endroits de F30).
- Deux lignes dans `CreateForProduction`, et les épingles du registre.
- Un préréglage de recette (§5).

**Moteur** : rien de connu. Si T0 montre que le pot ne s'arrête pas au sol, ou que l'écriture de `H.ForceZ` est ignorée, ce serait un défaut du moteur ou de la physique du héros, à corriger là (règle de l'auteur), sans contournement dans le convertisseur.

## 5. Découpage proposé

Deux tranches dans une même enveloppe, h3c puis h3d, comme h3a et h3b. L'enveloppe et la première tranche exécutable passent par une relecture fraîche de leur plan (D-E20-88).

### E20.h3c : les haricots dans les mains

- **T0** : annexe, rejeu des clés (§6), vecteurs `goldens_critic.json` (déjà versés), sonde A7, table des champs, liste prédite des tests qui bougent.
- **Phase A** (inerte, tests d'abord) :
  - Neuf : `Alundra/Ai/Items/BeansAi.cs`. Il contient la constante du type du pot, `PotSpriteType = 409`, pour E21.
  - Neuf : `Alundra.Tests/Ai/Items/BeansTests.cs` (vecteurs, tick, départ/pilote/annulation) et `BeansWorldTests.cs`. Le banc `BombHandsBench`/`BombHandsRun`/`BombVector` se réutilise : il est nommé « bomb » mais générique.
- **Phase B** (changement visible) :
  - `PlayerManager` : trois branches `0x1F`, par exemple une constante `SeedItem = 0x1F` à côté de `BombItem` (`:1096`), puis `:859`, `:1115`, `:2026`.
  - `NativeSpriteRegistry.cs` : `BeansAi.Register(registry)`.
  - Épingles du registre : les quatre tests qui additionnent les `Keys.Count` gagnent 2.
  - `TestSaves.cs`, `docs/test-saves.md`, `Alundra.Tests/SaveGames/TestSavesTests.cs:122,140` (liste des noms de préréglages).
- **T4** : ADR (le suivant disponible, après 0106), plan, deux verifiers frais.
- **Dépend de** : h3b (faite), g1a/g2a (faites). Ne dépend ni de g1b, ni de g2b, ni de g3.
- **Visible sans h3d** : Rond, levée, marche et saut avec le haricot, lancer, éclatement 3 ticks après l'atterrissage. Sur un pot, l'animation 1 et son 31 se jouent, mais sans effet 14 ni enfoncement tant que C74 manque.

### E20.h3d : le pot magique

- **T0** : `goldens_pot.json` (déjà généré, §6), clés de grand saut (§6), sonde de comparaison tick par tick du DLL avec ces clés, mesure de l'arrêt du pot à -12.
- **Phase A** : `Alundra/Ai/Props/MagicPotAi.cs` (A20, C74, `SpriteType = 409`, `Keys`, `Register`) ; tests purs sur les vecteurs, tests de monde sur les clés.
- **Phase B** : `BeansAi.PotSpriteType` pointe vers `MagicPotAi` ; inscription dans `CreateForProduction` (pins +2) ; arc d'acceptation de la carte 144 (coffre sur la corniche).
- **Dépend de** : h3c (E21). Indépendante de h3c pour le code de C74. Les keys de monde incluent des poussières d'atterrissage du héros (effet 7 ×3, son 11) : E20.e2 les portera, donc les tests comparent les sons et effets « du code seul », comme h3b.

### Ordre

h3c phase A → h3c phase B → h3d phase A → h3d phase B. Les deux phases B touchent des fichiers partagés avec les autres tranches reprises (h1, h2, h4*) : `PlayerManager` aux trois sites de F30, `CreateForProduction`, les épingles, `TestSaves`. Les conflits sont triviaux mais certains : l'ordre des fusions les règle.

### Recette de l'auteur

Un préréglage `haricots-m144` : carte 144, arrivée en tuile (11,16) ou (11,17) niveau 1 (case libre à vérifier par l'auteur : la case (11,17) a la hauteur 1 et aucune obstruction relevée), haricots dans l'inventaire (compteur de l'objet 31) et sur Rond (`Item: 31`).
1. Marcher vers le nord jusqu'au pot (un sauvegarde ne porte pas la direction).
2. Constater que ni le saut au sol ni le saut depuis le pot dormant n'atteignent la corniche.
3. Lancer un haricot sur le pot, attendre le réveil.
4. Monter sur le pot, attendre qu'il soit complètement enfoncé (28 ticks), sauter, atterrir sur la corniche, ouvrir le coffre.

Alternative sans nouveau préréglage : la sauvegarde réelle `tools/Saves/191-nava.sav` (haricots possédés, Rond = bombe : sélectionner les haricots dans l'inventaire).

## 6. Oracles et clés

**Déjà versés et rejoués identiques** (copies dans mon dossier) :

| Clé | Source |
|---|---|
| `beans_basic`, `beans_hurt`, `beans_water`, `beans_carry_long`, `beans_throw_4dirs` | `docs/plan-e20-annexe/e20-h3/bin/results/scenarios/`, scripts `bin/run/sc_beans.py`, `sc_throw.py 0x1F` |
| `beans_pot` du critique (vrai enregistrement de la carte 12, haut du pot à 16 px) | `docs/plan-e20-annexe/e20-h3/critic/results/beans_pot.txt` |
| `goldens_critic.json` (25 vecteurs chacun pour `start_beans`, `drv_beans`, `cancel_beans`, C73, E21) | `docs/plan-e20-annexe/e20-h3/critic/results/` |

À préférer au `beans_pot.txt` du lecteur : celui-là emploie un bloc retypé `0x199` à 32 px avec Gravity (indicateurs `0x6180`), qui n'est pas le vrai pot (`0x6080`, 16 px).

**Neufs** (dans mon dossier) :
- `out/goldens_pot.json` : 25 vecteurs pour A20 et 25 pour C74, au format du critique (tous les mots lus, les mots écrits, le journal). Rejoué depuis une mémoire vide par un modèle de C74 : 0 écart, 0 lecture hors liste.
- `out/potjump_wake.txt` : clé du grand saut (§2.3, F18). Ticks relatifs au tick de pose du héros (t90).
- `out/potjump_early100.txt` et `potjump_early117.txt` : clé du saut trop tôt (saut normal).
- `out/potjump_nowake.txt` et `potjump_control.txt` : pot dormant et saut de contrôle.
- Les rejeux : `out/replay_beans_*.txt`, `out/beans_pot_replay.txt`, `out/diff_beans_3000.txt`, `out/diff_pot_4000.txt`.

Réserve : [INCONNU] la clé mesure le héros posé sur le pot par un `poke` entre deux ticks, pas arrivé en marchant. Pour les tests du DLL, la clé exacte dépend du tick auquel le héros se pose : T0 la refait avec le banc du DLL.

## 7. Tests existants qui bougeraient

- **h3c phase B** :
  - Les quatre tests d'épingle du registre qui additionnent les `Keys.Count` : `NativeSpriteRegistryTests.cs:60`, `LiftableAiRegistrationTests.cs:85`, et les deux de `ChargedArrowAiTests` (C2) et `WaveSwordLifeTests` (V3) nommés par h3a. Chacun gagne `+ BeansAi.Keys.Count` (2).
  - `TestSavesTests.cs:122,140` si un préréglage est ajouté.
- **Ne bougent pas** : `HeroItemUseTests` (le test « tout objet atteint son départ » passe par les sutures `ItemStartForTests`), `BombHandsWorldTests`, `SaveBookDispatchTests` (la clé (C,73) y est testée avec un autre type d'entité).
- **h3d phase B** : les mêmes pins gagnent `+ MagicPotAi.Keys.Count` (2). Les arcs des cartes 14 et 15 (arène des Beannoïdes) contiennent un pot ; A20 écrit un mot sans conséquence et C74 est inerte en animation 0. [INFÉRENCE] aucun autre mouvement ; à recompter au HEAD de départ, comme h3a et h3b.
- Une collision à surveiller dans les tests : la clé (E,20) est la torche, la clé (A,20) est le pot. Elles ne se heurtent pas (emplacements différents).

## 8. Risques

1. **Écart d'un tick sur C74 / E21.** Le DLL a le même ordre des passes que le binaire (F34), mais la clé du grand saut montre un lancement deux ticks après le décollage, qui dépend de l'instant exact où `H.12C` est effacé et de `H.ForceZ` vu par le pot. T0 doit tester avec zéro tolérance. Une correction éventuelle touche l'ordre des passes, partagé avec l'ascenseur (D5b) : prudence.
2. **L'écriture de `hero.ForceZ` hors de l'état du héros.** `RunHeroVerticalTick` a une logique propre (entrée par impulsion, `HeroAirborne`, `SnapHeroAtApex`). Il faut vérifier que `0x98000` est bien repris au tick suivant, et que le saut à 99 px n'est pas coupé par un plafond ou un clamp (le clamp terminal est `ZViscosity << 8`, 16 px/tick sur le banc).
3. **L'arrêt du pot à -12.** Le pot, sans gravité, descend de 0,5 px/tick jusqu'à ce que le bas de sa boîte touche le sol. Si le DLL ne s'arrête pas à `terrain - ModZ`, il passe sous le sol.
4. **Comparaison de l'appui** : `hero.RidingEntity` est l'entité logique du pot (`ReferenceEquals(..., pot.LogicContextEntity)`), pas le proxy ; E21 et C74 doivent comparer de la même façon.
5. **Menu bloqué** avec les haricots en main, sans limite de temps. Déjà tranché « fidèle » (Q-H3-4), mais l'effet est plus visible qu'avec la bombe (243 ticks).
6. **Dessin de l'objet porté** (D-E20-88, point 1) : le haricot sera porté comme la bombe, donc sa correction (dessiné devant Alundra) est la même. h3c n'ajoute aucun code de dessin ; son acceptation visuelle dépend de ce correctif, qui n'est pas dans ces tranches.
7. **Concurrence** : `PlayerManager` (trois sites), le registre, les pins, `TestSaves.cs` et `docs/test-saves.md` seront aussi touchés par h1, h2, h4*. Le dépôt contient déjà des modifications non commitées de `EarthTome1Ai` (h4c1) ; je n'y ai pas touché.
8. **Sons des effets 8 et 14** [INCONNU] (Q-H3-8) : seuls les sons appelés par le code et ceux des animations (31, 86) sont connus.
9. **Cadence en secondes** [INFÉRENCE] : si 50 ticks/s, l'enfoncement du pot dure 0,56 s et le vol 0,76 s.
10. **Autres consommateurs possibles des haricots** [INCONNU] : je n'ai pas scanné les programmes de carte pour une recherche d'entité de type 1. Le scan des codes natifs (C,73) et (E,21) ne trouve que le sprite global 1, et la constante `0x199` n'est testée qu'une fois.
11. **Hauteur de l'apex dans la caméra** [INCONNU] : à 99 px, le héros monte nettement plus haut qu'à l'ordinaire.

## 9. Corrections aux lectures antérieures

- « 39 pots sur 16 cartes, aucun programme de carte » : 33 pots natifs sur 15 cartes, et 6 pots de la carte 60 pilotés par des programmes de carte (F24).
- « Aucune carte à pot atteignable » : plusieurs sauvegardes réelles de `tools/Saves/` sont sur des cartes à pot, et la carte 144 donne les haricots (F25 à F27).
- Q-H3-3 (réponse C : reporter) est révisée par D-E20-88 : h3c avec h3d, donc l'option B.
- « Vecteurs C74 à écrire » (rapport de h3, §11) : faits (F13, §6).

## 10. Questions à l'auteur (en termes de jeu, avec un défaut « comme l'original »)

1. **L'ordre.** Les haricots d'abord (on les porte, on les lance, ils éclatent, et ils réveillent le pot s'il est sous eux), puis le pot (il s'enfonce, il renvoie en l'air) dans la tranche suivante, avec une seule recette à la fin ? Défaut : oui.
2. **Où essayer.** Sur la carte 144, celle où le jeu original donne les haricots, avec un préréglage qui t'amène à deux cases au sud du pot, les haricots dans le sac et sur Rond. Le coffre sur la corniche (+48 px) sert de preuve de réussite. Défaut : oui. Sinon, ta sauvegarde `191-nava` convient (il faut y choisir les haricots sur Rond).
3. **Le grand saut.** Il faut rester immobile sur le pot environ 28 ticks, le temps qu'il soit complètement enfoncé, avant d'appuyer sur Croix. Sauter plus tôt donne un saut normal. Défaut : comme l'original (on ne raccourcit rien).
4. **Haricots en main.** Tant que tu tiens les haricots, le menu Start reste fermé et il n'y a pas de minuteur : tu les lances (Carré) pour retrouver le menu. Déjà tranché « fidèle » (Q-H3-4) ; je le rappelle parce que c'est plus visible qu'avec la bombe. Défaut : fidèle.
5. **Un pot se rendort** chaque fois que tu quittes la carte et que tu y reviens. Défaut : comme l'original.
6. **Les six pots de la carte 60** (« Torla Buggy », version préliminaire de Torla) ne sont pas des trampolines mais des plateformes pilotées par des scripts non portés : les laisser comme ils sont, hors tranche ? Défaut : oui.
7. **Les sons et effets** de l'éclatement du haricot (effet 8) et des étincelles du pot (effet 14) : seuls les sons des animations (31 et 86) sont portés, les sons des effets restent inconnus (Q-H3-8). Défaut : les laisser tels quels.

## 11. Chemins de mes scripts et sorties

Dossier de travail : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/`

- `L.py` : lanceur (`python -I L.py <dossier> <script> [args]`) ; `bx.py` : aide de désassemblage (copie de `docs/plan-e20-annexe/e20-theme2/bx.py`).
- `run/`, `tools/` : copies de `docs/plan-e20-annexe/e20-h3/bin/run` et `bin/tools`. `critic_run/` : copie de `critic/run`.
- Mes scripts : `critic_run/scen_potjump.py` (modes `wake`, `control`, `nowake`, `early<N>`), `critic_run/my_goldens_pot.py`, `critic_run/my_goldcheck_pot.py`, `critic_run/my_beans_pot_replay.py`, `census/pots1.py`, `pots2.py`, `pots3.py`, `grid.py`, `rec144.py`, `map60.py`, `scan199.py`.
- Sorties : `out/potjump_*.txt`, `out/goldens_pot.json`, `out/replay_beans_*.txt`, `out/beans_pot_replay.txt`, `out/diff_beans_3000.txt`, `out/diff_pot_4000.txt`, `census/pots1.txt`, `census/map144_dump.txt`, `census/map17_dump.txt`, `census/map60_dump.txt`.

Rien n'a été écrit dans `D:/development/repo/alundra-casaengine-project-converter`. L'état de l'arbre (`EarthTome1Ai`, traces de héros, scripts non suivis) est celui du début de session.