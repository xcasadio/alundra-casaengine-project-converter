# Rapport E20.h4e2 : le vent 2 (objet 0x32), lecture seule

**Base.**
- Dépôt `D:/development/repo/alundra-casaengine-project-converter`, branche `chantier/theme2-attaques-objets`, HEAD `ab73d797`.
- Code de la DLL lu uniquement par `git show` et `git grep` sur HEAD. Rien n'a été écrit dans le dépôt, aucun build, aucun test.
- Binaire `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`, recontrôlé.
- Dossier de travail : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/`, appelé `H/` ci-dessous. Python lancé avec `-B` depuis `H/`. `-I` ne trouve pas `capstone`, installé dans le site utilisateur.

**Ce que j'ai copié, et pourquoi.**
- `e20-h4d2/disc/h4o/` : le harnais le plus récent. Il porte l'oracle d'e20-h4, la correction d'index de case (R-EL-1) de la critique d'h4d1 et le banc `fire1_lib`.
- `e20-h4d2/disc/tools/` et `vech/` : la machine MIPS et `vtrace` d'h4b, `mydis.py`, `f1model.py`, `vec_fire1.py`, `vec_selftest.py`. Je les ai pris comme gabarits.
- `e20-h4e1/disc/wind1_*.py` : gabarits des observateurs de requête et des variantes `_dec_`/`_fix_`.
- `e20-h4b/bin/vec/vec_push_800366FC.json` : seulement pour contrôler mon propre modèle de la poussée.
- Fidélité de la copie : mon banc a régénéré les **30 clés fire-1 d'h4d2**, manifeste MD5 identique à `e20-h4d2/disc/keys/manifest.txt` (`H/replay_fire1/`).

---

## 1. Faits

### 1.1 Le pilote `0x80036218`
Appelé par le wrapper `0x80036464` (entrée 19 de la table `0x800235F4`, `a0 = [0x80127164]`). Listing : `H/lst/driver_80036218.txt`.

- **F1 [FAIT]** Les états sont `[0x80127160]` pour la phase, `[0x80127130]` pour le pointeur de la tornade et `[0x80127134]` pour son identité. Le fire-1 utilise `0x8012711C` et `0x80127120`.
- **F2 [FAIT]** Phase 0 :
  - la garde `0x800351B8` d'abord (pente 4 ou animation hors `0x32`/`0x33` : annulation générale, rend 1) ;
  - animation ≠ `0x33` : rend 0 ;
  - sinon `SpawnWarpEntity(héros, page globale, 24, X, Y, Z, 0)` (`0x800362A0`) ;
  - le pointeur est rangé **avant** le test de nullité (`0x800362B0`, test en `0x800362B4`). Nul : rend 1, rien d'autre ;
  - l'identité `[ptr+4]` est rangée en `[0x80127134]`, la phase passe à 1, rend 0.
- **F3 [FAIT, MESURÉ]** « Pas de passage dans la phase 1 dans le même tick » est exact, mais **inobservable** : 2000 vecteurs ne distinguent pas le mutant « enchaîner ». Voir §2.4.
- **F4 [FAIT]** Phase 1 : la garde ; non nulle, rend 1 sans restauration. Sinon, `[ptr+4] != [0x80127134]` (case recyclée) pose l'animation `0x34` (`0x80127DB8`), phase 2, rend 0. Le test ne regarde ni le statut ni le Z.
- **F5 [FAIT]** Phase 2 sans garde : rend 0 tant que l'animation vaut `0x34`, 1 sinon. Toute autre phase, négative comprise, rend 0.
- **F6 [FAIT]** Le compteur n'est pas lu : la tornade n'a ni cadence ni tirage.
- **F7 [MESURÉ]** L'identité `+0x04` est un **compteur de naissance global** : 2, 3, 4… dans l'ordre des naissances. La tornade d'un tome seul a l'identité 2, celle derrière huit blocs 10. Cela confirme l'inférence de D-H4D2-4 (référence plus statut).
- **F8 [FAIT]** La décompilation (`ProcessWindMagicLevel2Sequence`, `PlayerManager.cs:2417`) concorde pour le pilote, à ses noms près.

### 1.2 La tornade (sprite 24, page globale)
Dump : `H/lst/sprites_24_154_22_25.txt`.

- **F9 [FAIT]** Programmes A=254 (fonction vide), C=65, D=0, E=1. E1 est en ligne dans `Alundra/Events/EventProgramRunner.cs:283-292` : `DestroyEntity(self, -1)`, `BreakEffect` 0, `Contents` 0.
- **F10 [FAIT]** `MoreFlags` 0x44 et `CanPickup` 0x61 donnent les drapeaux `0x6144` :
  - `HitsClassA` ;
  - `DeactivateOnAnimationEnd` ;
  - `Gravity` ;
  - `NoObstacleSlide` ;
  - `NoRiders`.

  Pas de `Collidable`, pas de `DestroyOnSlidingSlope`. Corps 21 × 15 × 16 (décalage −10, −7, 0). Vitesse 0, accélération 80.
- **F11 [FAIT]** Fiche d'équilibrage 24 : type 11, attribut 11, puissance 128. Réponses 128 (immune, donc jamais candidate). `MaxHp` 0.
- **F12 [FAIT]** Une animation de 180 ticks, 76 images :
  - 71 images de 2 ticks portent la boîte de coup 60 × 40 × 254 (décalage −30, −20, 0) ;
  - puis une boîte 23 × 23 × 15 pendant 2 ticks ;
  - puis plus de boîte ;
  - le dernier enregistrement a un délai 0.
- **F13 [MESURÉ]** Elle ne bouge pas : aucune force, elle reste au point de naissance (X, Y, Z du héros).
- **F14 [MESURÉ]** Aucun son. Les seuls événements de journal sont les étincelles de la passe de coups (effet 9, trois par touche, neuf tirages), l'effet 18 de l'annulation, et le `snd(23)` du poke de blessure.

### 1.3 Le gestionnaire C65 `0x8007AF20`
Listing : `H/lst/c65_8007AF20.txt`.

- **F15 [FAIT]** Requête `TargetQuery`-équivalente `(self, masque 1 = ClassA, type = octet[[self+0x1C8]] & 0xF)` (`0x8007AF5C`).
- **F16 [FAIT]** Pour chaque résultat dans l'ordre trié, `dx` et `dy` sont les différences **brutes 16.16 sur 32 bits** (cible − tornade) :
  - `slt 0x1400000, |dx|` écarte le candidat (`continue`) ;
  - `slt 0xF00000, |dy|` de même ;
  - le test est **strict** : 320 px et 240 px pile passent, +1 unité brute non. La valeur absolue est un `negu` : `|0x80000000|` reste négatif et passe les deux tests.
- **F17 [FAIT]** Pas de D8 comme au vent 1 : un candidat hors fenêtre n'arrête pas la recherche, on passe au suivant.
- **F18 [FAIT]** Sur le **premier** candidat dans la fenêtre :
  - `d = GetDirectionToTarget(dx, dy)` ;
  - `idx = (d + 0x14) & 31` ;
  - **sur la cible** (pas sur la tornade), `+0xCC = (cos256[8·idx] · 3) << 8` et `+0xD0 = sin256[8·idx] << 9`. Ce sont des **affectations**, jamais un cumul ;
  - puis le gestionnaire sort : **une seule cible par tick**.
- **F19 [FAIT]** Le gestionnaire est sans état. Il lit et écrit seulement `+0xCC/+0xD0` de la cible, plus les tableaux de la requête. Il ne tire pas, n'écrit pas de force propre, n'a aucun accès 32 bits sur `+0x274..+0x290`.
- **F20 [MESURÉ]** La première exécution est au tick **S+1** (S = tick de naissance). Le tick de naissance n'exécute pas C65.
  - [INFÉRENCE] La cause serait que le nouveau-né passe par son programme de chargement A (vide) dans son tick de naissance et par C au suivant. C'est cohérent avec `EntityStatus.Loaded`.
- **F21 [FAIT]** `D13` du critique confirmé : la décompilation lit des tables de 512 entrées d'amplitude 512, le binaire des tables de 256 d'amplitude 256 à `8·idx` (octet `16·idx`). Elle n'est pas corrigée, c'est un guide de noms.

### 1.4 Les tables
`H/lst/tables_checked.txt`.

- **F22 [MESURÉ]** Les deux tables font 256 `s16`, `sin256[i] = trunc(256·sin(2πi/256))` pour les 256 entrées, `cos256[i] = sin256[(i+64)&255]`. Le tronquage est vers zéro.
- **F23 [FAIT]** Seules **32 entrées** sont lues par C65 (multiples de 8). Elles sont pour `idx` = 0 à 31 :
  - `cos` : 256, 251, 236, 212, 181, 142, 97, 49, 0, −49, −97, −142, −181, −212, −236, −251, −256, −251, −236, −212, −181, −142, −97, −49, 0, 49, 97, 142, 181, 212, 236, 251 ;
  - `sin` : 0, 49, 97, 142, 181, 212, 236, 251, 256, 251, 236, 212, 181, 142, 97, 49, 0, −49, −97, −142, −181, −212, −236, −251, −256, −251, −236, −212, −181, −142, −97, −49.

  Poussée X = `cos·3·256` (±196 608 au plus, soit 3 px/tick). Poussée Y = `sin·512` (±131 072 au plus, soit 2 px/tick).
- **F24 [MESURÉ]** La fonction de direction `0x8002E814` (tables `0x80022488` et `0x80022688`, 29 mots de seuils jusqu'à `0xFFFFFFFF`) : mon portage Python égale la vraie sur **71 686 entrées** (grille ±300 px, petites différences brutes, aléatoire jusqu'à 2²⁸), 0 écart. Convention : 0 = sud, 8 = ouest, 16 = nord, 24 = est (sens horaire à l'écran).
- **F25 [MESURÉ]** Effet visible :
  - la cible à l'est (d = 24, idx = 12) reçoit (−139 008, +92 672) ;
  - celle au sud (d = 0, idx = 20) reçoit (−139 008, −92 672) ;
  - à l'ouest (idx = 28) : (+139 008, −92 672) ; au nord (idx = 4) : (+139 008, +92 672).

  C'est une attraction vers la tornade **en spirale horaire à l'écran**. Elle est inward sur un axe et tourne sur l'autre, avec un rapport 3:2 entre X et Y.

### 1.5 L'annulation `0x80034EC4`
Atteinte par le seul répartiteur `0x800350C0` (entrée `0x32` de `0x800233EC`). Listing : `H/lst/cancel_80034EC4.txt` et `_tail`.

- **F26 [FAIT]** Pour les cases 1 à `[0x80134360]` **incluses** (le compte est relu à chaque tour), toute entité de **type 0x18 au statut 2** reçoit :
  - statut 3 ;
  - `+0x20 = 0` ;
  - puis **16 fois** :
    - deux pas du générateur, `r1 = hi(a0·0x20)` (0..31) puis `r2 = hi(a1·0x600001)` (0..96 px) ;
    - `CreateEffectEntity(0, 0x12, 0, X, Y, Z + r2)` (effet 18, variante 0, à la position brute de la tornade) ;
    - **si l'effet est créé seulement** : un troisième pas, `r3 = hi(a2·0x10001)`. Puis `+0x54 = TABX[r1] << 9`, `+0x58 = TABY[r1] << 9`, `+0x5C = r3 − 0x8000`.
- **F27 [FAIT]** `TABX` et `TABY` sont `0x80023654` et `0x80023694`, les tables de 32 directions que la DLL a déjà (`AnimationTables.OffsetXList` et `OffsetYList`, `Alundra/Entities/AnimationTables.cs:71`, `:82`, et `NativeEffects.BurstTableX/Y`).
- **F28 [MESURÉ]** Total : 48 tirages avec un réservoir non plein, 32 s'il est plein (l'effet nul saute le 3ᵉ tirage).
- **F29 [MESURÉ]** La tornade passe au statut 3 dans la passe du héros (case 0), avant sa propre case. Son E1 la détruit **dans le même tick** (statut 4). L'effet 18 : une animation de 5 images de 2 ticks, fin `Destroy` (`alundra-project/Data/effects/effects-global.json`).
- **F30 [FAIT]** Aucun refus : l'annulation ne touche ni le héros ni les PV. La décompilation (`FUN_80034ec4`, `PlayerManager.cs:4021`) concorde, tirages conditionnels compris.

### 1.6 La poussée et le déplacement de l'ennemi tiré
Le seul consommateur de `+0xCC/+0xD0` est `0x800366FC`, appelé d'un seul site `0x80036B9C` de la passe de forces `0x80036828`. Listings : `H/lst/push_800366FC.txt`, `forces_80036828_tail.txt`.

- **F31 [FAIT]** Ordre du tick `0x8003B388` : emplacements, **événements (donc C65)**, compteurs, listes, horloge d'animation, **physique (passe de forces puis déplacement)**, effets, coups. La poussée écrite au tick N est donc consommée **dans la passe de forces du même tick N**.
- **F32 [FAIT]** La passe de forces parcourt la liste physique (statuts 2 et 3, `+0x20 == 0`). Pour un non-héros non porté (`+0x28 == 0`) :
  - gravité en Z ;
  - `0x80036614` ;
  - `IncrementForce` de `+0xC4/+0xC8` vers la cible ;
  - `0x800366FC` : `adj = ((F + tab[+0x188 & 0xF]) >> (octet signé de carte & 31)) + poussée`. La poussée **n'est pas décalée** ;
  - la poussée est remise à zéro après lecture ;
  - serrage strict à la boîte fixe 52 × 60 cases (`+0x13C = 1`) ;
  - sorties `+0xDC/+0xE0`, recopiées en `+0xE4/+0xE8/+0xEC`, puis déplacement avec collision.
- **F33 [FAIT]** Un porté (`+0x28 != 0`) a ses forces à 0 et sa poussée n'est **ni consommée ni remise à zéro**. Elle reste en place tant que l'entité n'est pas dans la liste.
- **F34 [MESURÉ]** Mon propre modèle de `0x800366FC` égale les **200 vecteurs du vrai code** d'h4b (`H/push_check/`) ; il lit la borne maximale seulement quand le minimum n'a pas borné, et additionne sur 32 bits.
- **F35 [MESURÉ]** La poussée **s'ajoute** à la marche propre de l'ennemi : `IncrementForce` agit sur `+0xC4/+0xC8`, jamais sur elle. Elle dure un seul tick et C65 la réécrit chaque tick pour la cible choisie. Pour un bloc immobile : `adj = poussée`.
  - Cible à (160, 100) : tick 35 → (157,8789, 101,4141), tick 36 → (155,7578, 102,8281), exactes en 16.16.
- **F36 [MESURÉ]** Un mur : le bloc (`NoObstacleSlide`) s'arrête à X = 156,000 et Y = 102,667 (arrivée au tick 36), `+0x13C = 1` dès le tick 37, et reste collé. La poussée continue d'être écrite sans effet. L'« enemy-like » (gravité posée, glissement permis) donne le **même** résultat, `TargetDirection` étant cardinale.
  - Une marche de 16 px bloque de même. L'eau profonde sous la cible est sans effet.
- **F37 [MESURÉ]** La gravité n'intervient pas : la poussée est en XY, le Z suit sa propre voie. Aux bords, le serrage de la boîte fixe agit :
  - ouest : X = 12,000 ;
  - est : X = 1236,000, avec `ForceAdjusted` ;
  - sud : Y = 952,000.

  Au tick 45 de la clé ouest la poussée −74 496 devient −72 960 (arrivée sur la borne), puis 0 au suivant.

### 1.7 Ce que la tornade touche
- **F38 [MESURÉ]** Elle blesse par la vraie passe de coups : type 11, puissance 128. Contre une réponse 16 : `max(1, (128·16)>>4) = 128`. Une cible dans la boîte (60 × 40 + demi-corps) est touchée dès le tick S (34), puis tous les 25 ticks (`+0x1D0 = 25`) : 34, 59, 84, 109, 134, 159, soit 6 touches = 768 PV.
- **F39 [MESURÉ]** Un bloc dans la boîte n'est **jamais tiré** tant qu'il y reste : la période de touche (25) égale le compteur de la requête, qui n'arrive jamais à 0 au passage de C65. Il est tiré après la dernière touche (185 pour `in_box`). La boîte large dure jusqu'au passe-coups du tick 174, la petite aux ticks 175 et 176, aucune ensuite.
- **F40 [MESURÉ]** Le héros n'est ni candidat (case 0 jamais balayée) ni blessé : PV constants à 10 dans les 69 clés.
- **F41 [MESURÉ]** Un bloc non ClassA n'est ni tiré ni touché (`not_class_a`).
- **F42 [MESURÉ, corpus de 483 cartes]** 2 360 placements de sprites ClassA, 74 types :
  - 1 610 placements (47 types) sont des ennemis non immunisés au vent ;
  - **45 placements** (sprite 131 ×29 sur 1 carte, sprite 81 ×16 sur 3 cartes, `MaxHp` 1) sont des objets non immunisés. Ils sont tirés et tués d'une touche ;
  - 705 placements ont la réponse `0x80` : exclus de la requête, ni tirés ni blessés ;
  - 0 est soulevable ; 1 930 ont la gravité ; 905 ont `NoObstacleSlide`.

  Les 74 types sont ceux des enregistrements de cartes (`Sector5Id` = `SpriteTableIndex`).

### 1.8 Le sprite 154
- **F43 [FAIT]**
  - Page globale (`map_alundra.json` enreg. 154) : `MoreFlags` 0x44, `CanPickup` 0x20, ombre 3, drapeaux `0x32044` (`HitsClassA`, `DeactivateOnAnimationEnd`, `NoObstacleSlide`, sans gravité). Programmes A=0, C=65, D=0, E=1.
  - Corps de taille nulle. Animation de 62 ticks (31 images), boîte 23 × 23 × 15.
  - Fiche : `RecordSize` 15, `MaxHp` 0, réponses 128, `AttackCount` 0.
- **F44 [MESURÉ]** Né par la machine, il se comporte comme une tornade **qui n'attire que** : la cible reçoit exactement la même poussée (−2,12 / +1,41 px/tick sur le banc).
  - `+0x1C8` est nul, donc l'octet de type est lu à l'**adresse 0** (lecture non initialisée, notée par la machine, valeur 0). Sa vraie valeur sur console est **INCONNUE** : même cas que « boule sans `CurrentAttack` » (D-H4D2-10).
- **F45 [MESURÉ] Dormant, établi ainsi :**
  - 0 des 483 cartes n'a d'enregistrement avec `ProgramTick` 65. Les 9 cartes qui placent l'indice 154 (18, 19, 26, 27, 28, 32, 33, 51, 450 ; 3 à 21 placements) utilisent **leur propre** enregistrement de page de carte, qui est un autre sprite ;
  - parmi les 102 sites de `SpawnWarpEntity`, aucun site à type constant ne vise 154 (le seul à page 0 et type 24 est le pilote) ;
  - les sites dynamiques sont `Contents + 0x1E` (`0x80032BEC`, `0x80032CD8`, `0x8007FD30`, donc ≤ 127 : le plus grand `Contents` du corpus est 97, aucun ne vaut 124) et le sort attaché à une animation du héros (`0x8002F818`) ;
  - dans la DLL, les seuls appelants de `SpawnEntityBySpriteIndex` sont la bombe, les tomes, le coffre et le butin (`+ 0x1E`), la torche (12) et les tirs d'arme (`PlayerManager.cs:1675`). Aucun n'atteint 154 ;
  - les scripts de la VM n'apparaissent pas : ils font naître par enregistrement de carte, pas par indice global.

  Reste **INCONNU** : si l'opcode attaché à une animation du héros ou la VM peut nommer 154.

### 1.9 La requête et ses réglages
- **F46 [FAIT]** `TargetQuery.Find(context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities), tornade, EntityFlags.ClassA, type, inclusiveBound, sortThreshold)` avec `type = (tornade.CurrentAttack?.Attribute ?? 0) & 0xF` = 11. Valeurs de production : `InclusiveBound` vrai, `SortThreshold` 2. Le mode vecteur est `(false, 3)`.
- **F47 [MESURÉ]** L'appelant (la tornade) naît après toute cible posée : il tient la case la plus haute. La borne n'agit donc que si un ennemi naît **après** elle dans une case plus haute :
  - `topslot_bin` : la cible (case 12, compte 12) n'est **jamais** tirée, la tornade étant en case 1 ;
  - `topslot_fix` égale `topslot_qfix` (les trois instructions patchées) : tirée dès le tick 35.
- **F48 [MESURÉ]** Le seuil de tri n'agit qu'à exactement 2 résultats : `two_wrong_order`, `tie2`, `skip_then_pick*` et `three` quand les compteurs de touche réduisent à 2. Sinon `_dec_` égale `_fix_` ligne à ligne : `H/dec_vs_fix_summary.txt`. Avec `[(260,100) lointain, (180,100) proche]`, `dec` tire le lointain d'abord et `fix` le proche.

### 1.10 Le calendrier de la clé `wind2_cast_pf` (graine A, R-EL-1, Rond au tick 1)

| Tick | Événement |
|---|---|
| 1 | départ, PM 4 → 3, animation `0x32` |
| 33 | animation `0x33` en fin de tick |
| **34 (S)** | la tornade naît : case 1, identité 2, statut 2 en fin de tick, Z binaire 1, (100, 100) px. Phase 1. Première touche possible |
| 35 | première exécution de C65 |
| 174 | dernière boîte large ; 175 et 176, petite boîte |
| 213 | fin d'animation (`+0xAC` = 1) |
| 214 | E1 en ligne : statut 4 |
| 215 | case recyclée (compte 0), identité changée, le pilote pose `0x34`, phase 2 |
| 241 | animation 0 (`0x34` dure 26 ticks) |
| **242** | objet libéré |

PM 3. Zéro tirage, aucun son, aucun effet. Le héros est figé des ticks 1 à 240 (états `0x32` à `0x34`, sans lecture du pad), libre à partir de 241 (≈ 4,8 s). Ce n'est pas le « héros libre » de l'eau.

Mesuré : direction est/sud et graine B ne changent rien (lignes identiques hors générateur).

**Interruptions R-EL-6** (poke de l'animation `0x31` avant le tick T ; `H/interrupts_summary.txt`) :
- T ≤ 34 : l'objet est libéré à T, aucune tornade, aucun effet. À T = 34 le poke précède la naissance : pas de tornade.
- 35 ≤ T ≤ 214 : l'annulation à T fait 16 effets 18 et **48 tirages** (T = 100 : premier effet `z = 3 805 617`, forces [363 520, 100 352, −16 226]). La tornade est détruite au tick T. L'objet est libéré à T.
- T ≥ 215 : aucun effet. En phase 1 le pilote libère à T. En phase 2 (T ≥ 216), sans garde, il libère aussi à T.
- Colonnes du héros : animation `0x31` à T et T+1, `0x1C` dès T+4 (T = 100 : tick 104).

---

## 2. Oracle produit

### 2.1 Les 69 clés (`H/keys/`, manifeste `H/keys_manifest.txt`)
- **Deux exécutions indépendantes** : manifestes MD5 identiques (69 lignes, `diff` vide). MD5 du manifeste : `258482b1205c78d254035a127dd29d9e`. Zéro lecture non initialisée.
- **Banc R-EL-4** : champ plat 52 × 60, héros (100, 100) tourné à l'est, graine `0x12345678` posée avant le tick 1, Rond au tick 1, une image par tick. **R-EL-1** : index de case écrit, `+0x48 = −1`. **R-EL-2** : pas du générateur par image (`_pf`).
- **Colonnes par tick** :
  - héros : animation cible et courante, X, Y, Z, PV ;
  - objet : en cours, phase, compteur, PM ;
  - case du pointeur, identité, compte ;
  - générateur `rng0`, `rng1`, `rng2`, tirages ;
  - par entité : statut, identité, type, drapeaux, X, Y, Z, forces, `+0xDC/+0xE0`, `+0xE4/+0xE8/+0xEC`, `ForceAdjusted`, sol, `+0x1CC`, `+0x1D0`, PV, boîtes de coup ;
  - touches, résolutions, journal des effets ;
  - **ce qui est nouveau** : les poussées écrites par C65 au tick (lues après la passe d'événements, car la physique les consomme), les candidats triés avec leurs clés, les directions, les trois forces de chaque effet 18.
- **Réglages de `TargetQuery`** (même convention qu'h4e1) :

| Clés | Réglage DLL | Production ? |
|---|---|---|
| `_pf` sans `_dec_`/`_fix_` (vie, interruptions, table, hors ClassA) | indifférent | oui |
| `*_dec_pf` | borne inclusive (sans effet ici, F47), `SortThreshold` 3 | non |
| `*_fix_pf` | borne inclusive, `SortThreshold` 2 | **oui** |
| `topslot_bin_pf` | borne exclusive : non comparable sans h4b1b | non |
| `topslot_fix_pf`, `topslot_qfix_pf` | production | oui |

- **Liste (69)** :
  - vie : `cast_pf`, `_seedB`, `_south` (3) ;
  - interruptions : `hurt{10, 33, 34, 35, 36, 100, 190, 212, 213, 214, 215, 216, 230}_pf` (13) ;
  - table : `full_table_pf` (aucune naissance, objet libéré au tick 34, tirages 0), `one_free_slot_pf` (tornade en case 63, compte 63) ;
  - ClassA : `not_class_a_pf`, `not_class_a_plus_class_a_pf` ;
  - borne : `topslot_{bin,fix,qfix}_pf` ;
  - 23 familles × `dec`/`fix` (46) : `in_box`, `one_far`, `one_far_south`, `three`, `ring8`, `ring8_ties`, `two_wrong_order`, `tie2`, `dx320`, `dx321`, `dy240`, `dy241`, `skip_then_pick`, `skip_then_pick_rev`, `vanish60`, `wall_col5_block`, `wall_col5_enemylike`, `edge_west`, `edge_north`, `edge_east`, `edge_south`, `step_col5`, `water_cols6_8`.
- **Variantes étiquetées** (jamais pour les clés fidèles) : `query='fix'` lève le compte de 1 pendant l'appel et patche `0x8003B0B4` ; `qfix` patche trois instructions comme h4d2. `wall_col5_enemylike` pose la gravité et retire `NoObstacleSlide` (drapeaux d'un ennemi courant, F42).
- **Pas de clé à 2 ou 3 ticks par image** : aucun oracle du binaire (même règle qu'ADR-0066).

### 2.2 Les vecteurs (vrai code MIPS, `H/vec_final1/`)
Rejouables depuis une **mémoire vide** (format d'`e20-h4b/bin/vec/README.txt`). Deux exécutions avec la même graine 20261029 donnent les MD5 identiques ci-dessous.

| Fichier | Vecteurs | Couverture | MD5 |
|---|---|---|---|
| `vec_wind2_driver_80036218.json` | 2 000 | pilote 77/77, garde 19/19, annulation 127/127 | `8e86282aef8953355fe411dc79215b6c` |
| `vec_cancel_wind2_80034EC4.json` | 500 | 127/127 | `5e4c2e061fb3b861a6ca35edf56209c1` |
| `vec_c65_8007AF20.json` | 3 440 | C65 75/75, requête 94/94, tri 91/91, direction 59/63 | `99d403852c67c809d9d8c208f1931c71` |

- Le pilote prend la grille des décisions (phases, animations, pentes, objets, naissance nulle ou non, identité) et 1 500 mondes aléatoires. 180 d'entre eux exécutent l'annulation.
- Le fichier du gestionnaire contient :
  - 324 vecteurs « fenêtre » (bords de |dx| et |dy|, dont `0x80000000`) ;
  - 520 « tiny » (différences brutes inférieures à un pixel) ;
  - 96 « direction » (une par direction) ;
  - 2 392 aléatoires et 108 « sans attaque » (`+0x1C8` nul : octet de l'adresse 0, sans oracle, marqués `noattack`).

  1 787 écrivent une poussée.
- Les piles sont exclues (`0x801FF000-0x801FFF00`). Les retours des stubs `SpawnWarpEntity` et `CreateEffectEntity` sont portés par `stub_spawn_ret` et `stub_effect_ret`, avec leur journal. L'effet nul est couvert (annulations, 32 tirages).
- **Aucun vecteur `binary_only`** : ni le pilote ni l'annulation n'appellent `DestroyEntityNoFx`.

### 2.3 Mon modèle (`H/tools/w2model.py`)
Écrit depuis mes listings (la requête et le tri recopiés d'`f1model`, la fonction de direction **portée** sans appel à la machine). **0 écart** sur les 5 940 vecteurs ; mode « binaire » avec la règle de zéro pour les octets absents : 3 440/3 440.

### 2.4 Mutants (`H/vec_selftest_w2.txt`)
77 mutants du modèle (pilote 26, annulation 20, C65 31), **75 tués, 2 équivalents déclarés** : 100 % des non-équivalents.
- Tués, parmi d'autres :
  - fenêtre ±1, X/Y échangés, arrêt au premier hors fenêtre, tous les résultats poussés ;
  - décalage d'index +0x10/+0x13, tables cos/sin échangées, facteur 3, décalages 8/9 ;
  - masque ClassA 5/8, type & 7, direction inversée, positions en pixels entiers ;
  - 16 effets → 15, effet 19, variante 2, tirage conditionnel rendu inconditionnel, bornes de tirage ;
  - garde de `0x34`, de la pente 4, identité ignorée ou inversée, phase 2 gardée.
- Équivalents :
  1. « enchaîner la phase 1 dans le même appel » (F3) : l'identité vient d'être rangée, aucun effet observable ;
  2. `dy ≤ 0` remplacé par `dy < 0` dans la fonction de direction : la ligne 0 de la table vaut 0, donc même résultat.
- Le mode corrigé (borne inclusive plus tri dès 2) diffère du binaire sur **117 des 3 440** vecteurs de C65, tous aléatoires.

---

## 3. Table de correspondance (mot du binaire → membre de la DLL)

| Mot | Membre DLL (HEAD) |
|---|---|
| `[0x80127164]`, `[0x80127160]`, `[0x8012715C]` | `ItemInUse`, `ItemUsePhase`, `ItemUseCounter` (`EntityScriptProxy.cs:442-448`) |
| `[0x80127130]` pointeur | `ItemSpawnedEntity` (`:451`) |
| `[0x80127134]` identité | **aucun membre** : la référence plus « statut ≠ Destroyed et `Slot` ≥ 0 », comme `ColumnChanged` de `FireTome1Ai` et `FireTome2Ai` (F7) |
| héros `+0x88`, `+0x18C`, `+0x114/118/11C` | `TargetAnimationId`, `Slope_18c`, `PosX/PosY/PosZ` (Z binaire = `PosZ + 1`, ADR-0026) |
| `0x800351B8`, `0x800350C0` | `PlayerManager.TomeSlopeGuard`, `CancelItemMode` |
| `+0x10`, `+0x20`, `+0x68`, `+0x6C`, `+0xB4` | `Status`, `BlockedByEntity` (`:99`), `SpriteType`, `Flags`, `HitAnimByte` (`HitPass.cs:30`) |
| `+0x1C4`, `+0x1C8` | `BalanceRecord`, `CurrentAttack.Attribute` |
| `+0x1CC`, `+0x1D0` | `DamagedTickCounter`, `FrameCollisionTickCounter` |
| **`+0xCC/+0xD0`** | `PreviousAdjustedForceX/Y` (`:346-347`), sans consommateur avant i2b |
| `+0xDC/+0xE0`, `+0xE4/+0xE8/+0xEC`, `+0x13C` | `AdjustedForceX/Y`, `FinalForceX/Y/Z`, `ForceAdjusted` |
| compte `[0x80134360]` | `TargetQuery.StoredCount` |
| `0x8003AF70` | `TargetQuery.Find` |
| `0x80039F58(héros, 0, 24, X, Y, Z, 0)` | `IEntityWorldContext.SpawnEntityBySpriteIndex(hero, false, 24, …)` |
| `0x8003BDD8(0, 0x12, 0, X, Y, Z+r2)` | `EffectStage.CreateNow(false, 18, 0, …)` (`EffectStage.cs:199`) ou `EffectReservoir.Create` (`:101`) |
| effet `+0x54/+0x58/+0x5C` | `EffectSlot.ForceX/ForceY/ForceZ` (`EffectSlot.cs:44-48`) |
| tables `0x80023654/94` | `AnimationTables.OffsetXList/YList` |
| `0x8002E814` | `ScriptHelper.GetDirectionToTarget` (`:77`) |
| E1 en ligne, A254 | `EventProgramRunner.cs:283-292` ; rien à inscrire |
| **tables 256 `0x800204F0/0x800206F0`** | **aucun membre : à nommer** |
| aléa `[0x80098708]` | `GameRandom`, `EnemyHelpers.Below` |

**Mots sans membre : deux.** L'identité (résolue par la référence) et les tables sin/cos de 256 entrées. Aucun octet lu par un vecteur n'est sans membre hors de ces deux.

---

## 4. Sondes de la DLL à faire en T0 (prédiction avant exécution)

| # | Sonde | Prédiction |
|---|---|---|
| P1 | `SpriteRecordCatalog.TryGetPrefab(false, 24)` et `(false, 154)` | les deux réussissent ; en-tête 24 : drapeaux `0x6144`, A=254, C=65, D=0, E=1, décalage (−10, −7, 0), taille 21 × 15 × 16 ; 154 : `0x32044`, C=65, E=1 |
| P2 | naissance par l'interface au tick 34 | case 1, statut Normal en fin de tick, `PosZ` DLL 0 (binaire 1), `CurrentAttack.Attribute` 11 et puissance 128 |
| P3 | premier C65 | tick 35, pas au 34 ; la cible à (160, 100) reçoit (−139 008, +92 672) |
| P4 | ordre des passes | programmes de tous, puis physique de tous : la poussée d'une cible de case plus basse que la tornade est consommée au même tick |
| P5 | positions de la cible (après i2b) | tick 35 (157,8789 ; 101,4141), tick 36 (155,7578 ; 102,8281), exactes ; `PreviousAdjustedForce` = 0 en fin de tick |
| P6 | fenêtre | 320 px et 240 px tirés, 321 et 241 non ; `skip_then_pick` tire B |
| P7 | boîte et touches | `in_box` : touches aux ticks 34, 59, 84, 109, 134, 159, tirée seulement dès 185 ; boîte large jusqu'au 174, petite aux 175 et 176 |
| P8 | mort | `+0xAC` au tick 213, statut 4 au 214, case recyclée au 215 : `Status == Destroyed` ou `Slot < 0` |
| P9 | `hurt100` | 16 effets 18 à (100 px, 100 px, Z+1+r2), 48 tirages, forces égales à la clé, tornade détruite au tick 100 |
| P10 | réservoir plein | 2 tirages par effet nul (pas de 3ᵉ), 32 en tout |
| P11 | tirages à la bonne place | via `CreateNow`, les 48 tirages sont consécutifs au tick de l'annulation ; via `Emit`, ils seraient déplacés (R2) |
| P12 | tables sin/cos | les 32 valeurs de F23 ; la table de 256 égale `trunc(256·sin)` |
| P13 | `GetDirectionToTarget` | égale mon portage sur les 71 686 entrées, `0x80000000` compris |
| P14 | valeur absolue | `unchecked(-dx)` ; **`Math.Abs(int.MinValue)` lève** |
| P15 | héros | PV 10 constants ; jamais dans `Find` (emplacement 0) |
| P16 | un ennemi à IA native (Beannoïde, Muruta) | il avance de la poussée en plus de ses pas, au même tick |
| P17 | un ennemi posé par la carte (non marqué) au bord | **non serré** par la DLL, contrairement au binaire (R3) |
| P18 | mur | `wall_col5_*` : arrêt à (156,000 ; 102,667) au tick 36, `ForceAdjusted` dès 37 ; tolérance R-EL-5 « arrivée + 1 » |

Toute sonde contredite est un arrêt.

---

## 5. Ce que doit faire la tranche (h4e2)

**Prérequis.** h0a, h4a, h4b1 et **E20.i2b** (D-E20-61, pas encore exécutée) ; E20.c2b ; ni f4, f5, f6a, h4c1, h4c2, E14.b0 (le sprite 24 n'a ni vitesse ni `DestroyOnSlidingSlope`, E1 est en ligne). Après h4e1 (en cours), qui touche les mêmes lignes de `PlayerManager`.

**Ce que fournira i2b (§1.14.3, révision 4.1) :**
- une **fonction pure** neuve d'`Alundra/Physics/` : `adj = ((F + tab[idx]) >> (sh & 31)) + poussée`, qui rend aussi la poussée consommée (D-I2B-1), sans serrage ;
- `RunOneKinematicTick` l'appelle avant l'ajout du porteur et écrit `AdjustedForceX/Y` ; la poussée `PreviousAdjustedForceX/Y` est lue, appliquée **une fois** et remise à zéro pour toute entité qui y passe (le héros, les non portées). `FollowCarrier` la laisse intacte (D-I2B-3, F33) ;
- `PeekAdjustedForce` applique la même fonction sans rien écrire (D-I2B-4) ;
- `SlideEffectId` de la carte rangé par entité aux deux sites des mots de carte (D-I2B-5) ; l'indice de table vient de `TileAttributes & 0xF`, inerte jusqu'à i2c (D-I2B-6) ; le préréglage `glissement-m159`.

**Ce que h4e2 branche, et rien d'autre :** C65 écrit `cible.PreviousAdjustedForceX = unchecked((cos·3) << 8)` et `PreviousAdjustedForceY = sin << 9` dans la passe d'événements. Aucune fonction, aucun membre neuf. Ce que i2b ne donne pas : le serrage de la boîte de la carte pour les entités non marquées `HasLogicalZ` (i2d, Q-I2-5) et la parité des murs avec le déplaceur du moteur.

**Fichiers neufs :**
- `Alundra/Ai/Items/WindTome2Ai.cs` : `SpriteTypes = {24}`, `Keys = {(ProgramCTick, 65)}`, `Drive(héros)`, `Cancel(héros)`, `TornadoTick(entité, contexte)` et une surcharge `TornadoTick(entité, entités, compte, inclusiveBound, sortThreshold)` pour les vecteurs (comme `BallTick`), `Register(registre)`.
- `Alundra/Ai/Items/SpellSineTable.cs` : nom à faire contrôler par `check_names.py`, partagé avec h4f1. 256 `short` et deux accesseurs ; seules 32 entrées servent à C65.
- `NativeEffects.CreateTornadoDebris(...)` : méthode ajoutée au fichier existant, 16 effets 18 et leurs forces.
- Tests : `Alundra.Tests/Ai/Items/WindTome2AiTests.cs`, `WindTome2DriverTests.cs`, `WindTome2Run.cs`, `WindTome2ProductionTests.cs` ; annexe `docs/plan-e20-annexe/e20-h4e2/`.

**Clé de registre :** `(ProgramCTick, 65)` pour le type 24 (+1 aux cinq sommes). Pas de (A, 254), pas d'E. Le type 154 : voir Q-H4E2-1.

**Entrées de `PlayerManager`** (trois branches) :
- `WindTome2Item = 0x32` ;
- `StartItem` ajoute `item == WindTome2Item` au cas `TomeStart` ;
- le pilote ajoute `item == WindTome2Item ? WindTome2Ai.Drive(player)` ;
- `CancelItemMode` ajoute `else if (item == WindTome2Item) WindTome2Ai.Cancel(player);`.

**Pilote :** comme `FireTome2Ai.Driver`, sans le bloc de tremblement ; la phase 0 rend 0 sans enchaîner (F3).

**Annulation :** balayer `SpawnedEntities`, les types 24 au statut Normal ; statut Deactivated et `BlockedByEntity = null` ; 16 effets par `EffectStage.CreateNow`, dans la même boucle que les tirages. Tableaux X/Y : `AnimationTables.OffsetXList/YList << 9`.

**Phases :** A1 (table, `CreateTornadoDebris`, `Cancel`, `TornadoTick`, `Register`, vecteurs de C65 et de l'annulation ; inerte) ; A2 (`Drive`, tests de monde, **après i2b**) ; B (trois entrées plus `Register` dans `CreateForProduction`). Réglages posés dans chaque test et restaurés en `try/finally`, passés en paramètres de `Find`.

**Preuve de retrait attendue** (à dériver au plan) :
- `Register` retiré : rouges les clés où une cible est tirée, la production et les cinq sommes ;
- entrées remises au bouchon : rouges la production ;
- `Cancel` neutralisé : rouges les 3 jeux de vecteurs d'annulation et les `hurt` de 35 à 214 ;
- `Drive` neutralisé : tous les tests de monde ;
- `TornadoTick` neutralisé : les 3 440 vecteurs et les clés avec cible.

**Arrêts :** une sonde contredite ; un vecteur qui diffère ; i2b non faite ; un test hors liste qui bouge ; un nom refusé par `check_names.py` ; un besoin de toucher au moteur.

**Recette de l'auteur (non bloquante) :** préréglage `arsenal-b-m14` (`TestSaves.cs:138`, qui porte les livres 44, 46, 48, 50, le kit les parchemins 43, 45, 47, 49), le tome 50 en objet du Rond. Alundra figée ≈ 4,8 s ; une tornade à ses pieds de 0,68 s à 4,28 s qui tire les Beannoïdes en spirale horaire vers elle (≤ 3 px/tick en X, ≤ 2 en Y) et les touche à 128 ; objet libéré à 4,84 s ; 1 PM de moins.

---

## 6. Tests existants qui bougeraient (liste prédite)

Les **cinq sommes** (une clé de plus, `(C, 65)`) :
1. `Alundra.Tests/Ai/NativeSpriteRegistryTests.cs:60` : ajouter `WindTome2Ai.Keys.Count` à la somme.
2. `Alundra.Tests/Ai/Objects/LiftableAiRegistrationTests.cs:89` (R1) et le monteur de somme `:83-86` : ajouter `WindTome2Ai.Register(sum)`.
3. `Alundra.Tests/Ai/Projectiles/ChargedArrowAiTests.cs:251` (C2) et `:243-246` : idem.
4. `Alundra.Tests/Ai/Projectiles/BallFlamesTests.cs:250` (M3) et `:234-237` : idem.
5. `Alundra.Tests/Ai/Projectiles/WaveSwordLifeTests.cs:187` (V3) : la somme seulement.

Les neutres : `HeroItemUseTests.A3_` (couture), `FireTome1AiTests.cs:313` (registre propre), les tests qui font naître des types sans les faire tourner.
- Les préréglages de `TestSaves` ne bougent que si la recette en ajoute un.
- À recompter au HEAD de départ.
- La preuve (p4) d'`UnhandledWeaponSpriteCodes({24})` est neuve.

---

## 7. Risques

- **R1** i2b non exécutée : sans elle la poussée est écrite mais ne déplace rien. Les vecteurs de C65 passent, les clés de monde non.
- **R2** Les tirages de l'annulation : `EffectStage.Emit` applique les opérations plus tard (ADR-0048). Les tirages se décaleraient par rapport aux autres tirages du tick. Utiliser `CreateNow` et faire toute la boucle dans l'appel.
- **R3** Un ennemi posé par la carte, non marqué `HasLogicalZ`, n'est pas serré à la boîte fixe 52 × 60 : tiré au bord, il sortira. Le binaire le serre. À rattacher à i2d.
- **R4** Murs : le déplaceur du moteur peut arrêter un tick plus tôt ou plus tard (R-EL-5, D-E20-38). Les attendus se dérivent « arrivée + 1 ».
- **R5** `Math.Abs(int.MinValue)` lève ; le binaire laisse l'entier négatif. Valeur inatteignable en jeu, mais piège de portage.
- **R6** `CurrentAttack` doit être non nul au premier C65 (P2) ; sinon le type vaut 0 et la requête change.
- **R7** `PlayerManager` : h4e1 et h4e2 modifient les mêmes lignes. Ordre h4e1 puis h4e2.
- **R8** Inconnus : les sons des programmes d'effet 9 et 18 (non décodés), la piste XA 5 (Q-H4-1), la valeur de l'adresse 0 sur console (sprite 154), la fréquence d'une cible dans la boîte en jeu.

---

## 8. Défauts de l'original

- **D1** (déjà décidé, corrigé) Borne exclusive : un ennemi né après la tornade, dans une case plus haute, n'est jamais tiré (`topslot_bin`). Corrigé par la production.
- **D2** (déjà décidé, corrigé) Tri dès 3 : avec exactement deux ennemis, le plus lointain peut être tiré d'abord (`two_wrong_order`). Corrigé.
- **D3** (nouveau, inatteignable) `negu` de `0x80000000` : la fenêtre laisse passer cette différence. Aucune carte n'en produit.
- **D4** (nouveau, dormant) Le sprite 154 lit un octet à l'adresse 0. Il n'est jamais créé.
- **D5** (fait, pas un défaut) Une cible dans la boîte n'est jamais tirée (F39).
- **D13** (confirmé, déjà noté) La décompilation de C65 lit des tables de 512. Non corrigée.

---

## 9. Questions à l'auteur (en termes de jeu)

- **Q-H4E2-1 : la seconde tornade (n° 154).** Les données contiennent une tornade qui attire les ennemis comme celle du tome, sans les blesser. Aucune carte ne la place, aucun coffre ni tome ne la fait naître : on ne la verra jamais en jeu.
  - **A (défaut)** : ne rien faire, elle reste inerte.
  - **B** : lui donner l'attraction, une ligne de plus dans la même clé de registre. Invisible en jeu aujourd'hui.
- **Q-H4E2-2 : plusieurs ennemis.** L'original ne tire à chaque instant qu'**un** ennemi, le plus proche dont la touche remonte à plus de 25 ticks ; les autres restent sur place. Un ennemi dans la tornade n'est plus tiré tant qu'il y reste (il est touché toutes les 0,5 s).
  - **A (défaut)** : comme l'original.
  - **B** : tirer tous les ennemis de la fenêtre. C'est un changement de jeu : la tornade devient nettement plus forte, et les clés du binaire ne servent plus que de point de départ.

---

## 10. Chemins

- Dossier : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/` (`H/`), `README.txt` et `SHA1SUMS.txt` à sa racine.
- Banc et clés : `H/h4o/wind2_lib.py`, `H/h4o/wind2_make_keys.py` ; `H/keys/`, `H/keys_run2/`, `H/keys_manifest.txt`.
- Modèle, vecteurs, mutants : `H/tools/w2model.py`, `H/tools/vec_wind2.py`, `H/tools/vec_selftest_w2.py`, `H/vec_final1/`, `H/vec_final2/`, `H/vec_final1.md5`, `H/vec_selftest_w2.txt`.
- Contrôles : `H/tools/push_model_check.py` et `H/push_check/`, `H/tools/tables_check.py`, `H/replay_fire1/`.
- Corpus et listings : `H/tools/scan_maps_154.py`, `H/maps_scan.json`, `H/tools/scan_contents.py`, `H/tools/scan_spawn_a2.py`, `H/lst/`.
- Vues et résumés : `H/tools/kview.py`, `kpush.py`, `kinterrupts.py`, `kdecfix.py`, `H/interrupts_summary.txt`, `H/dec_vs_fix_summary.txt`.
