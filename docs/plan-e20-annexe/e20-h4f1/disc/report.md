# Rapport de découverte E20.h4f1 : le tome d'eau 1 (objet 0x2D)

Lecture seule faite le 2026-10-29. Dépôt au HEAD `ab73d797`, `ALUN_CD.EXE` (France) SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58` (vérifié).

Je n'ai rien écrit dans le dépôt, rien commité, aucune construction ni aucun test dotnet. Le code de la DLL se lit par `git show HEAD:` et `git grep HEAD`. L'arbre contient deux éléments qui ne sont pas à moi (`Alundra.Tests/Probes/H4e1T0ProbeTests.cs`, `docs/plan-e20-annexe/e20-h4e1/t0/`) : ce sont ceux de l'exécuteur h4e1, je n'y ai pas touché.

Les marques sont [FAIT] (lu au binaire ou dans le code), [MESURÉ] (sorties de ma machine MIPS ou de mes scripts) et [INFÉRENCE]. Rien n'est décidé.

## 0. Méthode et ce que j'ai copié

- **Copié depuis h4d2** : `docs/plan-e20-annexe/e20-h4d2/disc/h4o/` (le banc h4 corrigé : index de case écrits, pas du générateur `_pf`, `fire1_lib.py`, `qfix_make_keys.py`), `disc/vech/` (la machine à vecteurs de h4b) et `disc/tools/` (`f1model.py`, `vec_fire1.py`, `vec_selftest.py`).
- **Pourquoi h4d2** : c'est la plus récente ; son banc porte la correction R-EL-1 et son outillage de vecteurs et de mutants est le plus complet. Elle porte aussi mon modèle de la requête `0x8003AF70` et de son tri, que j'ai réutilisé tel quel (`f1model.query`, `hoare`).
- **h4e1 : pas copié** (son banc est le même ; je n'ai lu que son README, ses sections du plan et son modèle de clés). **h4b : pas copié** (son format de vecteurs est celui de la machine `vech`).
- **Jamais copiés ni utilisés** : `trace_summaries.txt` et `targets_inv*.txt` (clés fausses d'un tick, R-EL-1).
- **Écrit par moi, nouveau** : `water1_lib.py` et `water1_make_keys.py` (clés), `w1model.py` (mon modèle, écrit d'après mes listings capstone `drv_80035790`, `C75_8007bd8c`, `heal_water_80032F84`, `cancel_80034C54`), `vec_water1.py` et `vec_selftest_w1.py` (vecteurs et mutants).

## 1. Faits

**Le pilote `0x80035790`** (listing `docs/plan-e20-annexe/e20-h4/work/lst/drv_80035790.txt`)

1. [FAIT] Le pilote reçoit `a0 = [0x80127164]` (l'objet) et lit trois mots : la phase `[0x80127160]`, le compteur `[0x8012715C]` (valeur d'avant l'incrément) et le compteur de soin `[0x80127118]`.
2. [FAIT] Phase 0 :
   - Garde `0x800351B8` : si elle est non nulle, le pilote rend 1.
   - Table : `0x80023544` pour `0x2D`, `0x8002357C` sinon.
   - Enregistrements de 14 octets : `u16` tick puis `s16` p0, p1, p2, p3, base, durée. Sentinelle `0xFFFF`.
   - Boucle : tant que `compteur >= tick` (comparaison signée), elle crée l'orbe si `tick == compteur`.
   - À la sentinelle : `[0x80127118] = 0`, phase + 1, rend 0. La phase 1 commence donc au tick suivant, sans enchaînement (différent de h4d2).
   - Aucune condition sur l'animation `0x33`.
3. [MESURÉ, lu à l'exécutable] Table d'eau 1 :

   | tick | p0 | p1 | p2 | p3 | base | durée |
   |---|---|---|---|---|---|---|
   | 40 | 1024 | 3072 | 16 | 7 | 0 | 340 |
   | 60 | 1024 | 3072 | 16 | 7 | 85 | 340 |
   | 80 | 1024 | 3072 | 16 | 7 | 170 | 340 |

   Les ticks de monde sont 42, 62 et 82 (tick = compteur + 2). La table d'eau 2 (six orbes, h4f2) est aussi lue (annexe `scripts/tables.py`).
4. [FAIT] La naissance : `SpawnWarpEntity(héros, page globale 0, 0x13, X, Y, Z + 0x80000, direction 0)`. Sur un résultat non nul, le pilote écrit :
   - `+0x70 = 0xFE`, `+0x274 = p0`, `+0x278 = p1`, `+0x27C = p2`.
   - `+0x280 = p3` seul (la décompilation range `p3 × compteur`, c'est D5).
   - `+0x284 = 1`, `+0x288 = 0`.
   - `+0x28C = (base + p3 × compteur)` en reste à la C, signé.
   - `+0x290 = durée − compteur`.

   Pas de tirage, pas de son. [MESURÉ] Les orbes valent (angle, durée) = (24, 300), (249, 280), (218, 260). Les trois partent donc au même tick 342, car compteur + durée = 340.
5. [FAIT] Phase 1 :
   - Garde, puis `[0x80127118]++`.
   - À 30 : l'eau 1 appelle `0x80032F84(héros, 0x29)` puis `PlaySoundEffect(0x31)` (l'eau 2 appelle `0x80033274` et le son `0x30`).
   - À `>= 60` : animation du héros `0x34`, phase + 1, rend 0.
   - [MESURÉ] Soin au tick 112, animation `0x34` au tick 142.
6. [FAIT] Phase 2, sans garde :
   - Animation du héros `0x34` : le pilote rend 0.
   - Sinon : si `[0x80134360] <= 0`, il rend 1.
   - Sinon il balaie les emplacements 1 à `compte` inclus : une entité de type `0x13` avec `+0x290 > 0` (signé, statut non testé) fait rendre 0.
   - Sinon il rend 1.
   - [MESURÉ] Objet libéré au tick 343. Sans aucun orbe (table pleine), au tick 169 (= 142 + 27).

**Le soin `0x80032F84`**

7. [FAIT] Le soin :
   - Sur l'entité `a0`, `Hp = min(HpMax, Hp + max(5, HpMax/2))` (division vers zéro).
   - Quatre créations de l'effet 14 (animation 0) à la position du héros (même si `a0` est une autre entité), Z + `0x100000`.
   - Pour chaque effet créé, deux pas de générateur donnent `+0x54 = hi(r1×0x20001) − 0x10000`, `+0x58 = hi(r2×0x30001) − 0x18000` et `+0x5C = 0x20000`.
   - [MESURÉ] Au tick 112, 8 pas de générateur.
8. [FAIT] Ce corps existe déjà dans la DLL : `HeroHeals.LargeHeart(world, state, hero)` (`Alundra/Hero/HeroHeals.cs`, E20.e0c), avec `AddLife` borné par `HpMax`, `CreateHealSpark` (deux `GameRandom.Next` par étincelle, créée seulement si elle l'est), et des effets mis en file sur `EffectStage`. h4f1 n'écrit donc que l'appel et le son 0x31. Constante voisine : `NativeEffects.LifeVesselSfx = 0x31`, au nom de la fiole.

**L'orbe C75 `0x8007BD8C`**

9. [FAIT] Chaque tick :
   - Si `([0x80126F28] & 0x20) == 0` (Rond non tenu, mot de 16 bits), `+0x290--`. Rond tenu : le compteur de vie est gelé.
   - `+0x290 > 0` : orbite. Le rayon `r` (`+0x288`) tend vers la cible `[+0x274 + 4·mode]` (`mode = +0x284`, 0 pour p0, 1 pour p1).
     - En approche, `r += p2 + (r < p0 ? 64 : 0)`. En retour, `r −= p2`.
     - À l'arrivée, `r` est calé et le mode s'inverse.
     - L'angle `a = (a + p3) & 255`.
     - Poussée : `+0xCC = hX + 3·sin[a]·r + hForceX − X` et `+0xD0 = hY + 2·cos[a]·r + hForceY − Y`. C'est une ellipse 3:2 ; la décompilation met 3 sur les deux axes (D6).
     - `ForceZ = hZ − Z + 0x80000`.
   - `+0x290 == 0` : lâcher, avec la requête `(orbe, masque 1, [+0x1C8]&0xF)`.
     - Premier résultat avec clé `(int) < 0x3840` (comparaison signée) : direction `GetDirectionToTarget` sur les différences brutes.
     - Sinon : `hi(s×32)`, un tirage.
     - Puis `+0x274 = TAB_X[d]<<8`, `+0x278 = TAB_Y[d]<<8`, `Flags |= 0x2130`, `ForceZ = 0xA0000`.
   - `+0x290 < 0` : vol. `+0xCC = +0x274`, `+0xD0 = +0x278`, chaque tick, y compris le tick du lâcher.
10. [MESURÉ] Les tables sin/cos (`0x800204F0`, `0x800206F0`) valent `trunc(256·sin(2πk/256))`, égales aux 256 entrées. `cos[k] = sin[k+64]`. Le `round()` ne les égale pas (120 écarts). La DLL n'a aucune de ces tables (`git grep` vide).
11. [MESURÉ] `AnimationTables.OffsetXList` et `OffsetYList` de la DLL sont égales mot à mot à `0x80023654` et `0x80023694` (`scripts/check_dir_tables.py`).
12. [MESURÉ] Relation de la poussée sur les 74 ticks de marche de la clé `walk_east` : `push(t) = X_héros(fin t−1) + 3·sin·r + ForceX_héros(fin t−1) − X_orbe(fin t−1)`. Zéro écart. La force propre de l'orbe reste 0 (`fx = fy = 0`) : tout son mouvement est la poussée.

**Cycle de vie de l'orbe**

13. [MESURÉ] Cycle de vie, clé `cast_pf` (50 ticks par seconde) :
    - Naissance S aux ticks 42, 62 et 82 (0,84 s, 1,24 s, 1,64 s). Statut 2 à la fin de S.
    - Première action de C75 à S+1 : `r = 80`, angle 31, durée 299, poussée `(42240, 29600)` consommée le même tick.
    - Rayon : 80 par tick jusqu'à 1040 (S+13), puis 16 par tick jusqu'à 3072 (tick 182 = S+140, mode inversé), retour à 1024 au tick 310. Demi-axes de 12×8 px (r = 1024) à 36×24 px (r = 3072). Période 256 ticks.
    - Lâcher aux ticks 342 : 3 tirages (direction aléatoire), `Flags 0x32134`, `ForceZ` après tick 622592 (= `0xA0000` − gravité `0x8000`).
    - Vol de 39 à 40 ticks, atterrissage aux ticks 381 et 382 (à 9 px du bord ouest pour l'un), mort par l'E1 en ligne avec l'effet d'éclat 8.
    - Item libéré au tick 343 : les orbes survivent à l'objet.
14. [FAIT] Le sprite 19 (`map_alundra.json`) : `MoreFlags 0x34`, `CanPickup 0x20`, `FlagsPortraitShadowType 3` donnent `Flags = 0x32034` (HitsClassA, DeactivateOnImpact, DeactivateOnHit, NoObstacleSlide, ombre 3). `ProgramLoad` = 254, `ProgramTick` = 75, `Touch` = 0, `Deactivate` = 0, `BreakEffect` = 8. Boîte 20×14×23. [MESURÉ] Attaque type 9, puissance 64.
15. [FAIT] Le lâcher fait `|= 0x2130` : seul Gravity (0x100) est nouveau. Il faut donc `ResyncControllerFromFlags()` ; précédent : `EarthTome1Ai`, ligne `entity.Flags = (entity.Flags | 0x40u) & ~0x30u; entity.ResyncControllerFromFlags();`.
16. [FAIT] `+0x70` est `SpriteProgramIndexes[0]` (le code A). Le pilote y réécrit 254, que l'en-tête donne déjà. L'écriture est sans effet et ne demande aucun membre.

**Ce que l'orbe fait au monde**

17. [MESURÉ] Aux ennemis. Pendant l'orbite, l'orbe touche tout ClassA doté d'une fiche (monstres, caisses, obstacles) et meurt à la première touche (DeactivateOnHit puis E1). Dégâts = `max(1, (64 × réponse)>>4)`. Clé `tgt_orbit_touch` : touche au tick 49 (S+7), 9 tirages d'étincelles, `+0x1D0 = 25`, dégâts 64 résolus au tick 50 (5000 → 4936), orbe mort au tick 50.
18. [MESURÉ] Au décor. Contre un mur, une marche de 16 px ou le bord de la carte, l'orbe meurt par DeactivateOnImpact avec `ForceAdjusted = 1`.

    | Clé | Premier orbe mort |
    |---|---|
    | `wall_col5` | tick 81 en (110, 108) |
    | `edge_west_x20` | tick 64 à x = 9 |
    | `edge_north_y10` | tick 53 à y = 6 |
    | `edge_east_x1235` | tick 47 à x = 1238 |
    | `edge_south_y950` | tick 69 à y = 953 |

    Une eau profonde sous l'orbite ne change rien (clé `water_cols5_12` égale à `cast_pf`).
19. [FAIT] Au héros, rien : l'orbe a HitsClassA seul et le héros est ClassB.

**Interruptions** (R-EL-6, `TargetAnimationId = 0x31` posé avant le tick T)

20. [MESURÉ] Interruptions :
    - T ≤ 142 (phases 0 et 1) : la garde annule au tick T. Pour chaque orbe de statut 2, l'effet 26 est créé à sa position brute puis l'orbe est détruit sans effet. L'objet est libéré, aucune naissance ne suit au tick T, et le soin n'a pas lieu si T ≤ 112.
    - T ≥ 143 (phase 2) : aucune garde, les orbes continuent (clés `hurt143`, `hurt200`, `hurt300`, trois orbes vivants jusqu'à la fin).
    - Cloche : `hero_in_water_cols3_5` libère l'objet au tick 2 (animation `0x1D`), PM déjà dépensé.
21. [FAIT] L'annulation `0x80034C54` (même fonction pour `0x2D` et `0x2E`, atteinte par la garde) :
    - Boucle des emplacements 1 à `compte` inclus ; condition type == `0x13` puis statut == 2.
    - `CreateEffectEntity(0, 0x1A, 0, X, Y, Z)` puis `DestroyEntityNoFx`.
    - Les orbes de statut 3 ne sont pas touchés.

**Rond tenu**

22. [MESURÉ] Rond tenu :
    - `circle_tap_200` (tenu 200 à 204) retarde le lâcher de 5 ticks (objet libéré au tick 348) et joue le son 3 (refus du départ).
    - `circle_hold_330_360` : libéré au tick 374.
    - Un Rond tenu à partir du tick 343 (le lendemain du lâcher, durée restée à 0) relance le lâcher à chaque tick tenu. Clé `circle_hold_343_350` : `ForceZ` constant à 622592 de 342 à 350, 3 tirages par tick, atterrissage au tick 397 au lieu de 381 à 382 (§9).

**Requête**

23. [MESURÉ] Requête : en mode binaire et en mode corrigé (borne inclusive, tri dès 2), les clés `drop_near` et `three` sont identiques (0 ligne différente). Les clés `two_wrong_order` (2 touches au lieu de 1) et `topslot` diffèrent à partir du tick 342. Cela fixe, comme D-H4D2-7, quelles clés de production se comparent à `_qfix` ou `_pf` (§2).

**Dépendances**

24. [FAIT] Au HEAD, `PreviousAdjustedForceX/Y` (`EntityScriptProxy.cs:346-347`) n'a que sa copie dans `Clone` et un commentaire dans `ScriptedMotion.cs` (« stay 0 »). **Aucun consommateur : E20.i2b n'est pas faite.** C'est un prérequis dur de h4f1. L'ordre des passes de la DLL (événements puis animation puis physique, `WorldProxy.RunEntityBlock`) est celui du binaire, ce qui est nécessaire à la consommation de la poussée dans le même tick.

## 2. Clés de l'oracle

Ce sont 50 clés produites par le banc R-EL-4 : champ plat de 52×60 cases, héros en (100, 100) tourné à l'est, graine `0x12345678`, Rond au tick 1, un tick par image. Elles sont fidèles à R-EL-1 (index de case écrits, `+0x48 = −1`) et au pas de générateur par image (`_pf`). PV du héros posés à (4, 12), sauf mention. Chaque ligne de clé porte les colonnes suivantes :

- Héros : animation, X, Y, Z, ForceX, ForceY, PV.
- Objet : en cours, phase, compteur, compteur de soin, PM.
- Entités :
  - Orbes : statut, identité, type, drapeaux, position, forces, animations, direction, rangée, les mots `+0x274` à `+0x290`, `+0xCC/+0xD0/+0xDC/+0xE0`, bloqueur, `+0x1CC/+0x1D0`, touche, pente, sol, boîtes, attaque.
  - Cibles (blocs de classe A) : statut, identité, type, position, PV, `+0x1CC/+0x1D0`, touche.
- Compte `[0x80134360]`, états du générateur `rng0/rng1/rng2`, nombre de pas (`draws`), touches, dégâts résolus, événements (effets, sons).

Les durées et ticks sont ceux du §1. Chaque clé nomme sa plage de rejeu.

| Groupe | Clés |
|---|---|
| Base (4) | `cast_pf`, `cast_pf_seedB`, `cast_hpcap_pf` (PV 11/12), `cast_hpbig_pf` (PV 1/40) |
| Cibles (13) | `tgt_orbit_touch`, `tgt_drop_near`, `tgt_drop_far`, `tgt_drop_edge119`, `tgt_drop_edge121`, `tgt_three`, `tgt_two_wrong_order` (+`_qfix`), `tgt_topslot` (+`_qfix`), `tgt_vanish_before_release`, `tgt_drop_near_qfix`, `tgt_three_qfix` |
| Marche du héros (3) | `walk_east`, `walk_south_west`, `walk_north_into_wall` |
| Rond (5) | `circle_tap_200`, `circle_hold_330_360`, `circle_hold_343_350` (le défaut), `circle_hold_342_346`, `circle_hold_343_350_circfix` (variante corrigée, INFÉRENCE, hook avant l'écriture finale du lâcher) |
| Interruptions (14) | `hurt{10, 33, 34, 41, 42, 43, 62, 82, 83, 112, 142, 143, 200, 300}` |
| Bords (4) | `edge_west_x20`, `edge_north_y10`, `edge_east_x1235`, `edge_south_y950` |
| Table des cases (3) | `table_full` (63 leurres), `table_one_free`, `table_two_free` |
| Relief (4) | `wall_col5`, `step_hb1_col5_9`, `water_cols5_12`, `hero_in_water_cols3_5` |

- **Production à comparer** : `tgt_two_wrong_order` et `tgt_topslot` à leur variante `_qfix`. `drop_near` et `tgt_three` valent `_pf` et `_qfix` identiquement. Les autres clés sont indifférentes au réglage. La clé du Rond est `circfix` si la réponse à Q-H4F1-1 est « corriger », `circle_hold_343_350` sinon.
- **Deux exécutions** : manifestes identiques (`out/keys_manifest.txt`, 50 lignes, SHA-1 `51426d20c4e33d6b3b667eeebf1b04fee1482e30`), fichiers `cmp`-identiques. Zéro lecture non initialisée sur les 50.
- **Temps** : environ 6 à 8 s par clé de 420 ticks, jusqu'à 170 s avec 61 leurres.

## 3. Vecteurs, modèle, mutants

- **Fichiers** (`vec_run1/`, format de `e20-h4b/bin/vec/README.txt`, rejoués depuis une mémoire vide) :
  - `vec_water1_driver_80035790.json` : 4120 vecteurs, items `0x2D` et `0x2E`.
  - `vec_cancel_water_80034C54.json` : 500.
  - `vec_heal_water_80032F84.json` : 504.
  - `vec_heal_full_80033274.json` : 504 (soin de l'eau 2, h4f2 ; il a fallu l'écrire pour couvrir le pilote partagé).
  - `vec_c75_8007BD8C.json` : 4050 (dont 50 vecteurs de lâcher « à portée » sur les bornes de la clé 0x3840 : 120 px, coin −32768 px, etc.).
- **Stubs** : seuls les stubs journalisés (naissance, création d'effet avec masque de retour, son) sont remplacés. La requête, le tri, la garde, l'annulation générale, `DestroyEntityNoFx`, les deux soins et `GetDirectionToTarget` sont le vrai code.
- **Rejeu** : 100 % des vecteurs reproduisent écritures et retour.
- **Couverture des instructions** : pilote 189/189, garde 19/19, annulation 54/54, `DestroyEntityNoFx` 15/15, `0x80032F84` 94/94, `0x80033274` 78/78, C75 166/166, requête 94/94, tri 91/91, `GetDirectionToTarget` 35/35.
- **Mon modèle (`w1model.py`)** : zéro écart sur les 9678 vecteurs, et il ne lit que des octets listés par le vecteur (`vec_selftest_w1.py`, accès `Unlisted` fatal).
- **Deux exécutions** : cinq fichiers `cmp`-identiques (`out/vec_manifest.txt`, SHA-1 `84f5865aff432d9baf2c47758b8bc4e4d0399532`).
- **Marqués `binary_only`** (un adaptateur C# ne les rejoue pas) :
  - Le pilote : 235 (un `+0x1B8` ou un `+0x28` non nul que `DestroyEntity(e)` ne porte pas).
  - L'annulation : 162.
  - Chaque soin : 168 (soin sur une entité qui n'est pas le héros).
  - C75 : 1727 (mot de mode hors 0 et 1, qui lit un autre mot).

  Comparables : 3885, 338, 336, 336 et 2323.
- **Mutants** : 86 réels du modèle, 84 tués sur les vecteurs comparables (97,7 %), 2 équivalents déclarés.
  - Pilote, 33 : table échangée, garde absente en phase 0 ou 1, orbe à Z + 128 px, `+0x280 = p3×compteur`, reste modulo flottant, durée sans compteur, soin à 29 ou ≥ 30, son 0x30, fin de phase à 59 ou 61, phase 2 à `0x33`, boucle de la phase 2 sans le dernier emplacement, statut 2 exigé, etc.
  - Annulation, 7. Soin, 13. Soin plein, 4.
  - C75, 29 : croissance 64 → 32, ellipse en cercle ou facteur X à 2, sin et cos permutés, poussée sans force du héros, Rond 0x20 → 0x10, durée décrémentée Rond tenu, release en vol, masque 5, type & 7, seuil 0x3841, comparaison non signée (tuée par 2 vecteurs du coin), dernier résultat, tirage 32 → 16, Gravity absente, `ForceZ 0x80000`, vitesse `<<7`, tables permutées, vol sans copie vers la poussée, lâcher sans poussée au même tick.
  - Certains mutants ne sont tués que par 2 à 9 vecteurs (reste signé : 9 ; seuil 0x3841 : 8).
- **Équivalents déclarés** :
  1. Seuil 0x383F au lieu de 0x3840 : 14399 ≡ 3 (mod 4) n'est somme de deux carrés dans aucun couple, la clé 14399 n'existe pas.
  2. « Étincelles à la position de `a0` et non du héros » : équivalent sur le domaine comparable (`a0` = héros).
- **Mode corrigé de la requête** (borne inclusive, tri dès 2) : diffère du binaire sur 472 des 2323 vecteurs comparables de C75, dont 409 des 885 vecteurs de lâcher.
- **Rejeu** (depuis une copie, python -B) :
  - Clés : `python -B water1_make_keys.py OUTDIR [--only NOM…]`.
  - Vecteurs : `python -B vec_water1.py OUTDIR 20261029`, puis `python -B vec_selftest_w1.py VECDIR`.

## 4. Table de correspondance des mots du binaire vers la DLL (T0 (b), règle de D-H4B1-3)

Tous les mots lus ou écrits par les vecteurs (`out/mapping_scan.txt`) ont un membre ou sont portés par une règle d'adaptateur. Le Z du binaire est celui de la DLL + 1 (ADR-0026).

| Mot binaire | Rôle | Membre ou règle de la DLL |
|---|---|---|
| `[0x80127164]`, `[0x80127160]`, `[0x8012715C]` | objet, phase, compteur | `ItemInUse`, `ItemUsePhase`, `ItemUseCounter` |
| **`[0x80127118]`** | compteur de soin de la phase 1 | **aucun membre : un manque à nommer** (proposé `ItemHealCounter`, champ « Hero only »), 0 à la fin de la phase 0 |
| `[0x80098708]` | générateur | `GameRandom` ; `hi(s×32)` = `EnemyHelpers.Below(32)` |
| `[0x80134360]` | compte des emplacements | pas de membre ; `TargetQuery.StoredCount` (D-H4D2-5) |
| `[0x80126F28]` (halfword) | tenue des boutons | `GameState.TickPad.ButtonsHold & PadState.Circle` ; **le modèle doit lire un demi-mot** (mon premier jet lisait 32 bits et a été rejeté par `Unlisted`) |
| héros `+0x14`, `+0x18` | PV et PV max | `Hp`, `HpMax` (`HeroHeals.AddLife`) |
| héros `+0x88`, `+0x18C` | animation, pente | `TargetAnimationId`, `Slope_18c` (`TomeSlopeGuard`) |
| héros `+0x114/118/11C`, `+0xC4/+0xC8` | position, forces | `PosX/Y/Z`, `ForceX/Y` |
| entité `+0x10`, `+0x68`, `+0x6C` | statut, type, drapeaux | `Status`, `SpriteType`, `Flags` (avec `ResyncControllerFromFlags`) |
| entité `+0x70` | code A | `SpriteProgramIndexes[0]` (déjà 254 ; écriture sans effet, sonde P17) |
| entité `+0xB8` | force Z | `ForceZ` |
| entité `+0xCC/+0xD0` | poussée | `PreviousAdjustedForceX/Y` (membres, consommateur = i2b) ; `+0xDC/+0xE0` = `AdjustedForceX/Y` |
| entité `+0x1C8` | fiche d'attaque (octet 0 & 0xF) | `CurrentAttack.Attribute` (sonde P15) |
| **`+0x274`** | p0 / vitesse X en vol | `Bytes[0..3]` par `TomeWords.Read274/Write274` (existent) |
| `+0x278` | p1 / vitesse Y en vol | `DelayOrAngleOrEntityId` (int 32 bits, direct) |
| `+0x27C` | p2 | `ItemState` (int 32 bits, direct) |
| **`+0x280`, `+0x284`, `+0x288`, `+0x28C`, `+0x290`** | p3, mode, rayon, angle, durée | `AIValues[0..9]` (cinq paires de `short`, bas puis haut). **Aucun accesseur 32 bits** : `TomeWords` n'a que `+0x274` ; `PickupAi.ReadWord…` est un précédent privé. Les mots sont **signés** (`+0x28C` négatif possible à la naissance de l'eau 2, `+0x290` négatif en vol) |
| `+0x1B8`, `+0x28` | effet attaché, porteur | `+0x1B8` sans membre (nommé stub) : vecteurs `binary_only` |
| `+0x1CC`, `+0x1D0`, `+0xB4`, `+0x20`, `+0x1C4` | filtres de la requête | `DamagedTickCounter`, `FrameCollisionTickCounter`, `HitAnimByte`, `BlockedByEntity`, `BalanceRecord` |
| `0x80023654/0x80023694` | `TAB_X/TAB_Y` de 32 entrées | `AnimationTables.OffsetXList/OffsetYList` (égales, §1 fait 11) |
| **`0x800204F0/0x800206F0`** | sin/cos de 256 entrées | **aucun** : à poser |
| `0x80023544`, `0x8002357C` | tables de naissance (14 octets) | à écrire (eau 1 ; eau 2 pour h4f2) |
| `0x8003BDD8(0, 26, 0, X, Y, Z)` | effet de l'annulation | `NativeEffects.CreateTileCutEffect(reservoir, 26, x, y, z)` : appel identique, nom trompeur. Un wrapper nommé est possible. |
| `0x8003BDD8(0, 14, 0, X, Y, Z+0x100000)` + 2 tirages | étincelles du soin | `HeroHeals.LargeHeart` → `CreateHealSpark` |
| `0x80039F58` | naissance | `IEntityWorldContext.SpawnEntityBySpriteIndex(héros, false, 19, X, Y, Z + 0x80000, 0)` |
| `0x8003A774` | destruction silencieuse | `IEntityWorldContext.DestroyEntity(entité)` (une seule signature) |
| E0 (`0x8007ED10`) | mort de l'orbe | E1 en ligne (`DestroyEntity(entity, −1)` avec `BreakEffect` 8) |

Aucun mot de la DLL ne manque sauf `[0x80127118]`. Ce qui manque en plus : les accesseurs 32 bits des cinq mots et les tables de 256 entrées.

## 5. Sondes de la DLL à faire en T0 (prédictions écrites avant)

Les valeurs ci-dessous sont en repère DLL (Z − 1), sauf mention. Une sonde contredite est un arrêt.

- **P1, naissance.** L'orbe naît au tick 42 (S) dans le plus bas emplacement libre. Statut 2 à la fin de S, `PosZ = 524289`, `Flags = 0x32034`. `SpriteProgramIndexes[0] = 254`, `[2] = 75`, `BreakEffect = 8`. Mots = (1024, 3072, 16, 7, 1, 0, 24, 300). Aucune action de C75 à S.
- **P2, premier tick d'orbite (S+1).** `r = 80`, angle 31, durée 299, `PosX/Y = (6595840, 6583200)` bruts, `PosZ = 524288`, `AdjustedForceX/Y = (42240, 29600)`, poussée remise à 0, `ForceX/Y = 0`. Nécessite i2b.
- **P3, relation de la poussée en marche.** Pour `walk_east`, la poussée à chaque tick égale `X_héros(fin t−1) + 3·sin·r + ForceX_héros(fin t−1) − X_orbe(fin t−1)` (les valeurs lues dans le tick, juste avant la physique). Prédiction : égale, par l'ordre événements puis physique de `WorldProxy`.
- **P4, soin du tick 112.** `Hp` 4 → 10 (`HpMax` 12), quatre effets 14 aux coordonnées du héros, `PosZ + 1 + 0x100000`, son 49 (`0x31`), 8 pas de générateur. Risque : les tirages sont faits quand `EffectStage` applique sa file (ADR-0077), donc l'état du générateur après la trame doit égaler `rng2` ; l'ordre relatif à d'autres tirages du même tick n'est pas observable ici.
- **P5, lâcher (tick 342).** Flags `0x32134`, `ForceZ` fin de tick 622592, poussée `(181760, 50176)` pour l'orbe 1, 3 pas de générateur (clé sans cible) ou 0 pas (clé `drop_near`). La gravité de la contrainte est celle de la carte.
- **P6, vol.** Atterrissages aux ticks 381 et 382, un à 9 px du bord ouest avec `ForceAdjusted = 1`. Mort en E1 en ligne avec l'effet d'éclat 8 rattaché. Case recyclée ensuite.
- **P7, fin de l'objet.** Animation `0x34` au tick 142, objet libéré au tick 343 (169 sans orbe).
- **P8, annulation.** `hurt62` : effet 26 en `(5984464, 6115104, 524290)` brut (binaire), orbe détruit en silence, objet libéré, aucune naissance au tick 62. `hurt112` : pas de soin, pas de son 49. `hurt143`, `hurt300` : rien d'annulé.
- **P9, touche d'ennemi.** Touche au tick 49, `+0x1D0 = 25`, 9 pas, dégâts 64 résolus au tick 50 (5000 → 4936), orbe au statut 4 au tick 50.
- **P10, relief.** `wall_col5` et `step_hb1` : première mort au tick 81 en (110, 108). Tolérance à mesurer sur le modèle de D-H4D2-4/O-H4D2-1 (±1 tick, ≤ 9 px, R-EL-5).
- **P11, bords.** `edge_west_x20` : mort au tick 64 à x = 9. `edge_north_y10` : tick 53, y = 6. `edge_east_x1235` : tick 47, x = 1238. `edge_south_y950` : tick 69, y = 953. Le serrage `ClampStepToMapEdge` doit s'appliquer (orbe né par l'interface, `HasLogicalZ`).
- **P12, Rond.** `circle_tap_200` : objet libéré au tick 348 et son 3 au tick 200. `circle_hold_330_360` : libéré au tick 374.
- **P13, le défaut.** `circle_hold_343_350` : `ForceZ` constant 622592 et 3 tirages à chaque tick de 342 à 350, orbes au sol au tick 397. La variante corrigée `_circfix` : 381 et 382.
- **P14, table.** `table_full` : aucune entité ni exception, objet libéré au tick 169. `table_one_free` : un seul orbe (emplacement 63). `table_two_free` : deux (63 et 62).
- **P15, fiche.** `CurrentAttack.Attribute & 0xF == 9` et puissance 64, en animation 0 (S+1) et en animation 1 (tick 342) ; boîte 20×14×23.
- **P16, compte.** `TargetQuery.StoredCount` égale `count` de la clé aux ticks de lâcher (3 appels du même tick).
- **P17, code A.** L'orbe porte déjà 254 en `SpriteProgramIndexes[0]` ; aucune écriture n'est nécessaire.
- **P18, clé de distance.** `DistanceKey(orbe, premier résultat)` égale le tableau de clés `[0x800CC158]` du binaire aux ticks de lâcher, comparaison signée `< 0x3840`. Dépend de `TargetQuery.DistanceKey` (D-H4E1-3, h4e1).
- **P19, tables.** sin/cos de 256 entrées égales mot à mot à l'exécutable ; `trunc(256·sin)`.
- **P20, modes de la requête.** En production (inclusive, tri dès 2), `two_wrong_order` et `topslot` égalent leurs clés `_qfix` (2 touches) ; `drop_near` et `tgt_three` égalent `_pf`.
- **P21, force propre.** `ForceX/ForceY = 0` et `AdjustedForceX/Y = poussée` pendant toute la vie (`PlanForce` du sprite 19 donne 0 : vitesse 0, accélération 64).
- **P22, `ResyncControllerFromFlags`.** Après le lâcher, la gravité du contrôleur de l'orbe est celle de la carte ; avant, 0.

## 6. Ce que la tranche doit faire (proposition)

- **Prérequis** :
  - h0a, h4a, h4b1 ; h4d2 pour `StoredCount` (fait).
  - **E20.i2b** (la poussée) : dur.
  - **`TargetQuery.DistanceKey`** de h4e1 (additive, sans toucher `Find`). Si h4e1 ne l'a pas posée, h4f1 la pose au même contrat.
  - Les défauts retenus de Q-H4B-2 et Q-H4B-3 (corriger).
  - f4, f5, f6a, h4c1 ne sont pas nécessaires : les drapeaux du sprite 19 ne portent ni Gravity ni DestroyOnSlidingSlope à la naissance, et l'orbe n'utilise pas E3.
- **i2b fournira** (§1.14.3, `READY` et pas encore exécutée) :
  - Une fonction pure neuve d'`Alundra/Physics/`, nom contrôlé par `check_names.py` : `adj = ((F + tab[idx]) >> (sh & 31)) + poussée`, avec les tables X `0x80028B94` et Y `0x80028BD4`, 16 mots chacune, vérifiées mot à mot.
  - `RunOneKinematicTick` l'appelle avant l'ajout du porteur, écrit `AdjustedForceX/Y`, consomme `PreviousAdjustedForceX/Y` et le remet à zéro. `PeekAdjustedForce` applique la même fonction sans rien écrire.
  - `SlideEffectId` rangé par entité (adoption et naissance), l'indice `TileAttributes & 0xF` restant 0.
  - La poussée n'est pas décalée par `SlideEffectId` (fait établi par la lecture) : les orbes ne ralentissent pas sur les cartes 159 et 160 par ce chemin, seule leur force propre le ferait (nulle).
  - Une entité portée (`FollowCarrier`) ne consomme pas sa poussée.

  **Ce que h4f1 doit y brancher** : écrire `PreviousAdjustedForceX/Y` dans C75 avant la physique du même tick, et ne rien ajouter d'autre à la physique.
- **Fichiers neufs** (noms libres au HEAD par `git grep`, à confirmer par `check_names.py` en T0 (e)) :
  - `Alundra/Ai/Items/WaterTome1Ai.cs`. Classe `WaterTome1Ai` : `Drive(héros)`, `Cancel(héros)`, `OrbTick(orbe, contexte, état)` (C75), `Table` (enregistrements `u16/s16`, six champs plus la sentinelle), `SpriteTypes = {19}`, `Keys = {(ProgramCTick, 75)}`, `Register(registre)`. La table de l'eau 2 et le soin plein seront ajoutés par h4f2.
  - Tables sin/cos de 256 entrées. L'ordre de D-E20-88 donne h4e2 avant h4f1 : h4e2 les pose en premier (proposition `Alundra/Ai/Items/TomeTrig256.cs`) et h4f1 les consomme ; sinon h4f1 les pose et h4e2 les reprend.
- **Fichiers modifiés** :
  - `TomeWords.cs` : accesseurs signés de 32 bits des cinq mots `+0x280` à `+0x290` (paires de `short`). `+0x278` et `+0x27C` se lisent directement par leurs membres `int`.
  - `EntityScriptProxy.cs` : un champ « Hero only » pour `[0x80127118]`.
  - `PlayerManager.cs` : constante `WaterTome1Item = 0x2D` et les trois branches de `StartItem` (`TomeStart`), `UpdateItemUseDriver` et `CancelItemMode`. h4e1 touche les mêmes trois lignes : sérialiser.
  - `NativeSpriteRegistry.cs` : un `WaterTome1Ai.Register(registry)` dans `CreateForProduction`, plus le résumé de documentation.
- **Clé de registre** : une seule, `(C, 75)` pour le type 19. L'eau 2 la réutilise (un doublon lève). E0 est en ligne.
- **Décisions proposées**, dans l'esprit de h4d2/h4e1, à numéroter D-H4F1-n :
  1. La requête de lâcher : `TargetQuery.Find(entités, StoredCount, orbe, ClassA, type, InclusiveBound, SortThreshold)` ; la direction par `GetDirectionToTarget` sur les différences brutes ; sinon `Below(32)`.
  2. Le Rond par `state.TickPad.ButtonsHold & PadState.Circle`.
  3. Le soin par `HeroHeals.LargeHeart(world, state, hero)` puis `PlaySfx(0x31)`.
  4. L'annulation : pour chaque entité de `SpawnedEntities` de `SpriteType` 19 et de statut Normal, l'effet 26 en repère du binaire par `EffectStage.Emit` puis `DestroyEntity(entité)`.
  5. Le lâcher : `Flags |= 0x2130` puis `ResyncControllerFromFlags()`.
  6. La vitesse de vol par `AnimationTables.OffsetXList[d] << 8` et `OffsetYList[d] << 8`.
- **Phases** :
  - **A1** (inerte en production) : accesseurs, tables, `OrbTick`, `Cancel`, le soin appelé, tests unitaires sur les vecteurs.
  - **A2** (inerte) : `Drive` et les tests de monde (les trois coutures de h0a).
  - **B** : les trois entrées `0x2D` et le `Register`.
- **Tâches** :
  - **T0**, sans code : rejouer les deux scripts (§3) et les 50 clés ; les mots de l'annexe ; sondes P1 à P22 ; liste prédite recomptée ; `check_names.py`.
  - **T1** (A1 et A2) : tests d'abord, avec :
    - la table contre l'exécutable (mot à mot) ;
    - les vecteurs du pilote, de l'annulation, du soin et de C75 chacun en un seul test, rejoués en mode binaire (`InclusiveBound` faux, `SortThreshold` 3) ;
    - la garde ;
    - une clé de monde par groupe du §2 (cadence de 2 puis 3 ticks par image sur `cast_pf` : seulement les naissances, la fin et le nombre de tirages, jamais les positions).
  - **T2** (B) : tests de production, rouges avant : le Rond avec le seul tome 45, PM 4/4, PV 4/10.
  - **T3** : ADR ; au moins 40 mutants (les 86 du modèle portés, plus ceux du DLL : drapeaux, `Resync`, enregistrement, masque, `StoredCount` en mode binaire) ; deux verifiers frais.
- **Preuve de retrait** (déduite des définitions) :
  - Retirer `Register` rend rouges les tests de production, de monde par le chemin de production, `UnhandledWeaponSpriteCodes({19})` et les cinq sommes.
  - Remettre les trois entrées au bouchon rend rouges exactement les tests de production.
  - Neutraliser `Drive` rend rouges (d), (w) et (p). Neutraliser `OrbTick` rend rouges (k), (w) et la production. Neutraliser `Cancel` rend rouges les interruptions T ≤ 142.
- **Recette de l'auteur** : `arsenal-a-m14` (le kit porte le parchemin 45 ; PM 4/4, PV 4/10 ; `Alundra/SaveGames/TestSaves.cs`). Le tome 45 est mis en objet du Rond. Attendu :
  - Pose de 0,64 s ; premier orbe à 0,84 s, deuxième à 1,24 s, troisième à 1,64 s.
  - Soin au tick 112 (2,24 s) : 4 PV + 5 = 9 PV, avec 4 étincelles et un son.
  - Les orbes s'écartent de 12×8 px à 36×24 px puis reviennent (période de 5,1 s).
  - Orbes lâchés à 6,84 s ; objet libéré à 6,86 s ; le menu Start est refusé jusque-là.
  - Un ennemi touché perd 64 PV et l'orbe disparaît.

## 7. Tests existants qui bougeraient (liste prédite, à recompter en T0 (d) par exécution)

- **Les cinq sommes** (chaque somme gagne `+ WaterTome1Ai.Keys.Count`, soit +1 ; les trois qui construisent un `sum` reçoivent `WaterTome1Ai.Register(sum)`) :
  1. `NativeSpriteRegistryTests.ProductionRunner_RegistryHoldsTheHandlers…` (`Alundra.Tests/Ai/NativeSpriteRegistryTests.cs:60`).
  2. `LiftableAiRegistrationTests.R1_…` (`Alundra.Tests/Ai/Objects/`, vers `:84-89`).
  3. `ChargedArrowAiTests.C2_…` (`Alundra.Tests/Ai/Projectiles/`, vers `:244-251`).
  4. `WaveSwordLifeTests.V3_…` (`:187`).
  5. `BallFlamesTests.M3_…` (`:235-250`).
- Tests neufs qui ne comptent pas comme mouvement : le `(p4)` de style h4d2 (`UnhandledWeaponSpriteCodes({19}, catalogue, registre)` vide après B, `[(C, 75)]` avant).
- Aucun autre test ne fait naître le type 19 (`git grep` vide). `HeroItemUseTests.A3` (le 0x2D) passe par les coutures et ne bouge pas. Aucun préréglage à ajouter : le kit de `arsenal-a-m14` porte déjà le parchemin 45.

## 8. Risques

- **R1.** i2b non faite : sans elle, l'orbe ne bouge pas (aucune consommation de la poussée).
- **R2.** Ordre des deux slices h4e1 et h4f1 sur les mêmes trois lignes de `PlayerManager` : à sérialiser.
- **R3.** Le contact avec le décor repose sur `ForceAdjusted`. La DLL le calcule autrement que le binaire (recherche par moitiés) : écart de ±1 tick et glissement possible, déjà connu (O-H4D2-1, D-E20-38). Les clés `wall`, `step`, `edge` et `walk_north_into_wall` sont dans ce cas.
- **R4.** Tirages des étincelles du soin faits à l'application de la file de `EffectStage` : l'état du générateur après la trame doit égaler la clé (P4). Aucun autre tirage n'est dans le même tick dans mes clés, donc l'ordre n'est pas observable ici.
- **R5.** `Drive` avec un compteur ≥ 0xFFFF en phase 0 balaierait la mémoire au-delà de la table dans le binaire. Jamais atteint en jeu (phase 0 finie au tick 82) ; hors vecteurs.
- **R6.** Mots signés de 32 bits sur des paires de `short` : une lecture non signée ou un `&` oublié donne un rayon ou une durée faux (mutants correspondants tués).
- **R7.** Le Rond tenu gèle les orbes sans borne, et prolonge donc l'objet et le refus du menu (constat du binaire, pas un défaut établi).
- **R8.** La mort de l'orbe passe par E1 en ligne : si `IsInlineDeactivateCode` ne couvre pas le code 0, l'orbe ne mourrait pas à sa touche. À prouver par la sonde P6.
- **R9.** La taille du banc : 61 leurres rendent la clé `table_two_free` lente (3 min).

## 9. Défauts trouvés dans l'original

- **D-W1, lâcher répété (MESURÉ).** Quand le Rond est tenu à partir du tick qui suit le lâcher, la durée reste à 0 et le lâcher recommence à chaque tick tenu : nouveau tirage ou nouvelle visée, `ForceZ` remis à `0xA0000`. Clé `circle_hold_343_350` : les orbes montent à vitesse constante (9,5 px par tick) pendant tout le maintien et atterrissent au tick 397 au lieu de 381 à 382. Une variante qui écrit −1 dans la durée au lâcher (`_circfix`) donne 381 et 382, identique à la clé de base. Question Q-H4F1-1.
- **D-W2, pas un défaut établi.** Les orbes éclatent au premier contact avec un mur, une marche de 16 px, le bord de la carte ou un ennemi pendant l'orbite (drapeaux du sprite). Constat, défaut « comme l'original ». Question Q-H4F1-2.
- **D-W3, connu et porté ailleurs.** D4 (8 px et non 128 px), D5 (`+0x280 = p3`), D6 (ellipse). La requête a la borne exclusive et le tri dès 3 (Q-H4B-2/3, corrigés en production) ; la phase 2 du pilote inclut le dernier emplacement alors que la requête l'exclut.
- Le test de la phase 2 ne regarde pas le statut : une entité de type 19 morte non recyclée avec `+0x290 > 0` garderait l'objet. Pas atteint : le pilote passe avant l'événement de l'orbe, et la passe des emplacements recycle avant.

## 10. Questions à l'auteur, en termes de jeu

- **Q-H4F1-1 : le Rond tenu juste après le départ des orbes.**
  - Ce qui se voit : si on tient Rond exactement à partir du tick qui suit le départ des orbes (environ 6,9 s après le lancer), l'original relance les orbes à chaque instant tant que Rond reste tenu. Elles montent tout droit (9,5 px par tick) et changent de cap à chaque tick, au lieu de partir une fois et de retomber.
  - Option A, corriger : les orbes partent une seule fois. Coût : une valeur écrite en plus au départ, aucun effet visible hors de ce cas.
  - Option B, reproduire : zéro écart avec l'original.
  - **Défaut proposé : A** (règle de l'auteur sur les défauts avérés).
- **Q-H4F1-2 : les orbes éclatent contre les murs et le bord de la carte.**
  - Ce qui se voit : au bord de la carte, les trois orbes sont perdues entre 22 et 46 ticks après leur naissance ; contre un mur ou une marche de 16 px, elles éclatent à la première frôlée avec leur effet d'éclat.
  - Option A : comme l'original.
  - Option B : les orbes ne meurent pas au décor (changement des drapeaux du sprite, écart sans preuve de défaut).
  - **Défaut proposé : A.**
- **Q-H4F1-3 : le Rond tenu gèle le compte à rebours des orbes.**
  - Ce qui se voit : maintenir Rond pendant l'orbite prolonge sans limite la vie des orbes, donc l'objet en cours et le refus du menu Start.
  - Option A : comme l'original.
  - Option B : plafonner la prolongation (écart sans preuve de défaut).
  - **Défaut proposé : A.**

## 11. Chemins (tous sous `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4f1/`, noté `H/`)

- **Scripts du banc** : `H/w/h4o/water1_lib.py`, `H/w/h4o/water1_make_keys.py`.
- **Scripts des vecteurs et du modèle** : `H/w/tools/w1model.py`, `H/w/tools/vec_water1.py`, `H/w/tools/vec_selftest_w1.py`.
- **Autres scripts** : `H/scripts/tables.py`, `H/scripts/sprite19.py`, `H/scripts/keysum.py`, `H/scripts/mapping_scan.py`, `H/scripts/check_dir_tables.py`.
- **Copies d'oracle (de h4d2)** : `H/w/h4o/`, `H/w/vech/`, `H/w/tools/`.
- **Clés** : `H/keys_run1/` et `H/keys_run2/` (50 fichiers chacun + `manifest.txt`).
- **Manifestes** : `H/out/keys_manifest.txt` et `H/out/vec_manifest.txt`.
- **Vecteurs** : `H/vec_run1/` (cinq fichiers), `H/vec_run2/` (les mêmes, `cmp`-identiques).
- **Sorties** : `H/out/selftest.log` (mutants), `H/out/mapping_scan.txt`, `H/out/keysum_all.txt` (chronologies résumées des 50 clés), `H/out/SHA1SUMS_scripts.txt`.
- **Copies du HEAD lues** (pas des fichiers du dépôt) : `H/head/`.
- **Binaire et listings utilisés** : `D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/e20-h4/work/lst/` (`drv_80035790.txt`, `C75_8007bd8c.txt`, `heal_water_80032F84.txt`, `heal_full_80033274.txt`, `cancel_80034C54.txt`, `cancel_800350C0.txt`, `driver_8003634C.txt`).
