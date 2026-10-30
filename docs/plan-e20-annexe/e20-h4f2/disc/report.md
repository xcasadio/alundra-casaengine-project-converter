# Rapport de découverte E20.h4f2 : le tome d'eau 2 (objet `0x2E`), en lecture seule

Dépôt lu au commit de départ `1d3b049f` par `git show` et `git grep` seulement. Je n'ai rien écrit dans le dépôt, rien commité, et lancé ni construction ni test dotnet. Binaire : `ALUN_CD.EXE` (France), SHA-1 `a705f8da…` vérifié. Marques : [FAIT] lu au binaire ou dans le code, [MESURÉ] sorties de la machine MIPS ou de mes scripts, [INFÉRENCE]. Rien n'est décidé.

`H` désigne mon dossier : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4f2/`.

## 0. Résumé

- **h4f2 est une petite tranche de code et une grosse tranche de tests.** Le code se réduit à une table de six enregistrements, une branche du pilote partagé (soin plein et son `0x30`) et trois entrées de `PlayerManager`.
- **Aucune clé de registre n'est ajoutée.** `(C, 75)` pour le type 19 est inscrit par h4f1, et une seconde inscription lève. Les cinq sommes du registre et les deux épingles littérales (`31`) ne bougent donc pas.
- **Le soin `0x80033274` est exactement `HeroHeals.LargePotion`** (PV au maximum, huit anneaux, aucun tirage), **sans son.** Le son `0x30` appartient au pilote. Au HEAD de départ la DLL n'en a pas de constante : c'est un manque à nommer.
- **Dans le pilote, deux comparaisons seulement dépendent de l'objet** : le choix de la table et le couple (soin, son).
- **Le défaut corrigé par Q-H4F1-1 vaut pour l'eau 2, avec deux fenêtres** (ticks 353 et 393).
- **Nouveau par rapport à l'eau 1** : un verrou ou un état sans gestionnaire entre les ticks 352 et 392 détruit aussi les orbes en vol. En eau 1 l'objet est déjà libéré à ce moment-là.
- **Produits** : 85 clés, manifeste identique sur deux exécutions ; 12 088 vecteurs sur le vrai code ; mon modèle à zéro écart ; 80 mutants non équivalents tous tués, 4 équivalents déclarés.
- **h1 n'est pas un prérequis technique de h4f2** (§8).

## 1. Copies et méthode

- **Copié** : `docs/plan-e20-annexe/e20-h4f1/disc/w/` (banc `h4o` corrigé R-EL-1, `tools/`, machine `vech/`, `lst0/`), `disc/scripts/` et `critic/`.
- **Pourquoi h4f1** : c'est la seule annexe qui porte déjà la machine du pilote `0x80035790`, des soins, de l'annulation `0x80034C54` et de C75, avec son banc et ses outils de vecteurs. Son banc est celui d'h4d2.
- **Intégrité de la copie** : quatre clés d'h4f1 rejouées (`cast_pf`, `hurt62`, `table_full`, `circle_hold_343_350_circfix`) donnent les MD5 de son manifeste.
- **Non copiés** : h4d2, h4e1 et h4e2, dont je n'ai lu que les plans et les annexes.
- **Écrits par moi** (tous sous `H/`) :
  - `w/h4o/water2_make_keys.py` (clés, item `0x2E`) ;
  - `w/tools/w2model.py` (mon modèle, écrit d'après les listings, sans importer `w1model` ni `f1model`) ;
  - `w/tools/vec_water2.py` (vecteurs) ;
  - `w/tools/vec_selftest_w2.py` (modèle et mutants) ;
  - `w/tools/c75_tuples.py` (C75 réel sur les six lignes de la table) ;
  - `scripts/binfacts2.py`, `keysum2.py`, `hurtsum2.py`, `facts_cast.py`, `orbit_check.py`, `classes2.py`, `freed2.py`, `mapping_scan2.py`, `dll_largepotion_check.py`.

## 2. Faits

### Binaire, le pilote partagé

1. [FAIT] Les objets `0x2D` et `0x2E` ont la même entrée du wrapper `0x8003634C` (table `0x800235F4`, indices 14 et 15 → `0x80036404`) et appellent `0x80035790` avec `a0 = [0x80127164]`. Source : `docs/plan-e20-annexe/e20-h4/work/lst/driver_8003634C.txt`, `H/out/binfacts2.txt`.
2. [FAIT] **Ce qui dépend de l'objet est exactement deux comparaisons de `s0 = a0` avec `0x2D`** (`drv_80035790.txt`) :
   - `0x800357F8-0x80035810` : la table. `0x80023544` si `0x2D`, sinon `0x8002357C`.
   - `0x80035984-0x800359B4` : à `[0x80127118] == 30`, `0x2D` appelle `0x80032F84(héros, 0x29)` puis `PlaySoundEffect(0x31)` ; l'autre objet appelle `0x80033274(héros, 0x25)` puis `PlaySoundEffect(0x30)`.
   - Le second argument des deux soins n'est pas lu. Tout le reste (garde, naissance, phases, balayage de la phase 2, fin de phase) est indépendant de l'objet.
3. [FAIT] La table `0x8002357C` a six enregistrements de 14 octets (`u16` tick, `s16` p0, p1, p2, p3, base, durée) et la sentinelle `0xFFFF` à `0x800235D0`. La table suivante, `0x800235E0`, est celle du vent 1. Valeurs lues par `H/scripts/binfacts2.py` :

   | tick | p0 | p1 | p2 | p3 | base | durée |
   |---|---|---|---|---|---|---|
   | 40 | 3584 | 3584 | 0 | 8 | 0 | 350 |
   | 60 | 3584 | 3584 | 0 | 8 | 85 | 350 |
   | 80 | 3584 | 3584 | 0 | 8 | 170 | 350 |
   | 100 | 2048 | 3072 | 32 | −6 | 128 | 390 |
   | 120 | 2048 | 3072 | 32 | −6 | 213 | 390 |
   | 140 | 2048 | 3072 | 32 | −6 | 42 | 390 |

4. [MESURÉ] Mots écrits à la naissance (`+0x280` p3, `+0x284` 1, `+0x288` 0, `+0x28C` reste à la C, `+0x290` durée − compteur) :
   - Trois grands orbes : angle 64, 53, 42 ; durée 310, 290, 270.
   - Trois petits : angle **−216, −251, −30** (négatifs) ; durée 290, 270, 250 ; `+0x280 = −6`.
   - Le premier C75 normalise l'angle par `& 255` (34, 255, 220).
5. [FAIT] L'annulation est atteinte par `0x800350C0`, table `0x800233EC` : seuls les indices 14 et 15 (`0x2D`, `0x2E`) vont à `0x80035148` → `jal 0x80034C54`. L'argument n'est pas lu. `0x2B` est neutre (`0x800351A0`).
6. [FAIT] La piste XA est l'octet `0x80023365 + 0x2E` = 6, comme `0x2D` (`TomeTracks[3]`, `PlayerManager.cs:1202` ; `TomeStartTests.cs:56-57`).
7. [MESURÉ] Calendrier de `water2_cast_pf` (460 ticks, 50 Hz) :

   | Événement | Tick | Seconde |
   |---|---|---|
   | départ (PM 4 → 3), anim `0x32` | 1 | |
   | anim `0x33` | 33 | |
   | naissances des orbes 1 à 6 | 42, 62, 82, 102, 122, 142 | 0,84 ; 1,24 ; 1,64 ; 2,04 ; 2,44 ; 2,84 |
   | phase 1 (fin de la phase 0 sur la sentinelle) | 142 | |
   | soin plein et son 48 (`0x30`) | 172 | 3,44 |
   | anim `0x34` | 202 | |
   | héros libre | 228 | 4,56 |
   | lâcher des trois premiers | 352 | 7,04 |
   | lâcher des trois derniers | 392 | 7,84 |
   | objet libéré | 393 | 7,86 |
   | atterrissages | 392 et 432 | 7,84 et 8,64 |

   - La naissance des orbes 1 à 6 prend les cases 1 à 6 sur une table vide, à (100, 100) px, statut 2. Les mots de l'orbe 1 sont (8, 1, 0, 64, 310), ceux de l'orbe 4 sont (−6, 1, 0, −216, 290).
   - Le soin met PV 4 → 12, avec huit `fx(id=14, a2=0, x, y, z=524289)` et `snd(48)`.
   - Le générateur n'est tiré qu'aux lâchers : 3 pas à 352 et 3 à 392. La naissance, l'orbite et le soin ne tirent rien.
8. [MESURÉ] Orbite (forme close `w2model.orbit_series`, vérifiée contre 10 clés) :
   - Grands orbes : r = 64 par tick jusqu'à 3584 à S+56 (ticks 98, 118, 138), puis r fixe (p0 = p1 et p2 = 0 : le mode bascule à chaque tick sans effet). Ellipse de 42 × 28 px, dont les extrêmes mesurés sont ±42,00 / ±41,84 en X.
   - Petits orbes : r = 96 par tick jusqu'à 2112 (S+22), puis 32 par tick jusqu'à 3072 à S+52 (ticks 154, 174, 194), retour à 2048 à S+84 (186, 206, 226). Période 64 ticks, ellipse qui respire entre 24 × 16 et 36 × 24 px.
   - Animation 0 → 1 à S+24 (ticks 66, 86, 106, 126, 146, 166). Boîte 20 × 14 × 23 puis 24 × 16 × 23.
   - Les petits orbes tournent à l'envers (p3 = −6).
9. [MESURÉ] **Deux lâchers espacés de 40 ticks.** Le vol dure 40 ticks. Les trois premiers atterrissent au tick 392, qui est aussi le tick du lâcher des trois derniers. La clé donne 3 pas à 392. Les orbes ne sont pas de classe A et ne sont jamais candidats de la requête.
10. [MESURÉ] **Rond tenu.** Mêmes fenêtres que l'eau 1, mais deux :
    - `circle_tap_200` : lâchers à 357 et 397, objet libéré à 398, son 3 à 200.
    - `circle_hold_330_360` : lâchers à 383 et 423, libéré à 424.
    - `circle_hold_353_360` (binaire) : relance à chaque tick tenu (3 pas aux ticks 352 à 360), atterrissage des premiers à 407 au lieu de 392. Le gel retarde aussi le second lâcher à 400, libéré à 401. Son 3 à 353.
    - `circle_hold_353_360_circfix` : un seul lâcher à 352, atterrissage à 392 ; le second lâcher reste à 400.
    - `circle_hold_393_400` (binaire) : le même appui lance un nouveau tome (PM 3 → 2, anim `0x32`, compteur 0) pendant que les petits orbes sont relancés à chaque tick tenu. La variante `_circfix` lance le nouveau tome et un seul lâcher.
11. [MESURÉ] **Interruptions.** 24 clés `hurtT`, plus 5 clés de verrou :
    - `T ≤ 202` : annulation au tick T, objet libéré à T, un effet 26 par orbe existant à T (Z du binaire 524289, ou 524290 pour un orbe né au tick même). Aucune naissance au tick T.
      - `T=142` donne 5 orbes (le sixième naît à 142 et la garde passe avant).
      - `T=172` : ni soin ni son 48.
      - `T=173` : le soin a eu lieu à 172.
      - `T=202` : heal=59, pas de `0x34`.
    - `T ≥ 203` : aucune annulation, orbes continuent, son 23 et recul du héros.
    - Verrou : cause non émulée, [INFÉRENCE] sur le site (code d'annulation réel). `lock200`, `lock250` et `lock352` donnent six effets 26 dans l'ordre des cases et libèrent l'objet à T. `lock100_one_free` (62 leurres) détruit l'orbe de la case 63, compte 63 → 62.
    - **`lock360` : six effets 26, dont les trois premiers en vol (Z du binaire 4 587 521).** Les orbes en vol sont donc détruits, ce qui est impossible en eau 1 (objet déjà libéré).
12. [MESURÉ] **Table de cases.**
    - `table_full` (63 leurres) : aucune naissance, soin à 172, libéré à 229.
    - `table_1/2/3_free` : libéré à 353 (seul le premier groupe naît).
    - `table_4/5/6_free` : libéré à 393.
    - Les orbes prennent les cases 63−k+1 à 63.
13. [MESURÉ] **Bords et relief.**
    - Mort contre le bord à x = 9 (`edge_west_x20` : 58, 79, 100, 116, 134, 184), y = 6, x = 1238, y = 953. Mêmes cotes qu'en eau 1.
    - `edge_west_x50` : les grands orbes meurent à 122, 144, 165. `edge_west_x60` : un petit orbe en vol meurt au bord à 414.
    - `walk_west_to_edge` : six morts de 240 à 266, objet libéré à 267. L'objet n'est libéré qu'un tick après la mort du dernier orbe, comme `crit_edge_west_x40` d'h4f1.
    - `wall_col5` et `step_hb1_col5_9` : orbes morts à X = 110, aux mêmes ticks (72 à 164).
    - `wall_col3` : les six orbes meurent à S+2 sur place. La boîte de naissance touche déjà la colonne 3 : cas né dans un mur.
    - `water_cols5_12` : égale à `cast_pf` sauf la pente 4 des orbes qui se posent dans l'eau (critique C2 d'h4f1).
    - `hero_in_water_cols3_5` : objet libéré au tick 2, anim `0x1D`, PM dépensé.
14. [MESURÉ] **Cibles.**
    - `tgt_orbit_touch` : un orbe tué par touche tous les 25 ticks (`+0x1D0 = 25`), à 69, 94, 119, 144, 169 et 194. 9 pas de générateur par touche, 64 dégâts chacun, objet libéré à 229.
    - `tgt_drop_near` : touches à 389 et 429. `_qfix` et binaire identiques ; `two_wrong_order` et `topslot` diffèrent de leurs `_qfix` dès 388.
    - `vanish_before_release1` égale `drop_far` ; `vanish_before_release2` : le premier groupe touche, le second tire au hasard.
15. [MESURÉ] **Soin.**
    - Pleine vie (12/12) : le soin et le son 48 ont lieu quand même.
    - PV > max (13/12) → 12 (inatteignable en jeu).
    - PM 1 → 0 : le soin a lieu.
    - `cast_hpbig` (1/40) : le son 400 de l'alarme retentit aux ticks 1, 47, 93 et 139, puis plus rien après le soin à 172. C'est l'alarme de h1, un global de session (`LowHpAlarmCounter`).
16. [MESURÉ, limite du banc] **`tgt_drop_near_hp50` n'apporte rien** : le bloc de la cible ne meurt pas à 0 PV dans le banc (PV bloqués à 0, statut 2). Ne pas la porter.

### DLL au `1d3b049f`

17. [FAIT] Rien ne s'appelle `WaterTome` ni `WindTome2` ; i2b n'est pas faite (`PreviousAdjustedForceX/Y` sans consommateur). Dans `Alundra/Ai/Items/` il y a `BombAi`, `EarthTome1Ai`, `EarthTome2Ai`, `FireTome1Ai`, `FireTome2Ai`, `TomeWords` et `WindTome1Ai`. `git log` montre que h1 avance (commit `996c52fc`, non lu).
18. [FAIT] **`HeroHeals.LargePotion`** (`Alundra/Hero/HeroHeals.cs:57`) vaut `hero.Hp = hero.HpMax` puis `Emit` de huit `Rings`. Aucun son, aucun tirage, aucun test de refus. `Rings` boucle 8 fois ; `CreateHealRing` (`NativeEffects.cs:110`) crée l'effet 14, animation 0, à Z+`0x80000`, ajoute `BurstTableX[4i] << 11` et `BurstTableY[4i] << 11`, fixe `ForceZ = 0x30000` et `ForceX/Y = tab[(8+4i)&31] × 448`. Les deux tables sont égales à `0x80023654` et `0x80023694`. Il ne passe pas par `CreatedForTests`.
19. [MESURÉ] **Équivalence du corps.** Mon port Python de ce C# (relu, jamais exécuté ; chaque ligne source est assertée) rejoue 1 078 vecteurs de `0x80033274` : 910 de mon fichier et 168 de celui d'h4f1. Ce sont les vecteurs de héros à réserve en préfixe. Résultat : **0 écart** sur les PV écrits, le journal des créations et le contenu final de l'objet effet. De plus, l'annexe d'h1 (`e20-h1/t0/results.md` §6, commitée) a rejoué le vrai C# sur 138 vecteurs de `LargePotion` avec 0 échec.
20. [FAIT] Écarts restants, tous hors comparaison :
    - L'appel passe par `Emit` : les effets sont créés quand `EffectStage` joue sa file, position et Z capturés à l'appel. Sans tirage, l'ordre est inobservable.
    - La DLL ne lit les anneaux qu'après `RunFrame` (h1 P2 : une mise à jour du réservoir déjà appliquée).
    - Les pools « une création acceptée après un refus » ne sont pas reproductibles par un vrai réservoir : classe `binary_only`.
21. [FAIT] Le son : `NativeEffects.LifeVesselSfx = 0x31` (`NativeEffects.cs:15`) et `MagicSeedSfx = 0x36`. **Aucune constante pour `0x30`.** Le banque de sons résout 48, 49 et 50 (h1 P5, commitée).
22. [FAIT] `PlayerManager.cs` au `1d3b049f` :
    - `CancelItemMode` : `:847-885`.
    - Constantes d'objet : `:1119-1131`.
    - `StartItem` : `:1138-1150`. La liste des tomes qui vont à `TomeStart`.
    - `UpdateItemUseDriver` : `:2051-2061`.
    - `TomeStart` : `:1214`.
    - Aucune entrée `0x2E` : stub (le recensement d'h1 en compte cinq : `0x1F`, `0x20`, `0x2D`, `0x2E`, `0x32`).
23. [FAIT] Une seconde inscription de la même clé lève (`NativeSpriteRegistry.cs`, `Register`).
24. [FAIT] Précédent de partage : en binaire, les tomes ont chacun leur pilote, sauf l'eau (`0x80035790` pour les deux). Les classes séparées (`EarthTome1Ai`/`2`, `FireTome1Ai`/`2`) répondent à des pilotes distincts. Là où une routine est partagée (E3, types 16 et 23), elle reste dans la classe du premier tome : `EarthTome1Ai.SpriteTypes = { 16, 23 }`, `FireTome1Ai` n'inscrit que C63 (`FireTome1Ai.cs:15`, ADR-0111).
25. [FAIT] Tests : `HeroItemUseTests.A3_…` couvre `0x2E` par les coutures. `TomeStartTests.cs:56-57` pin la piste 6. Aucun test ne prend `0x2E` pour un bouchon par la voie de production.

## 3. Clés de l'oracle (85, `H/keys_run1/`, `H/keys_run2/`)

- **Produites** par `H/w/h4o/water2_make_keys.py` (banc R-EL-4 : champ plat, héros en (100, 100) tourné à l'est, graine `0x12345678`, index de case écrits, pas du générateur `_pf`).
- **Manifeste** : `H/keys_run1/manifest.txt` = `H/keys_run2/manifest.txt` (85 lignes). Les fichiers sont `cmp`-identiques. MD5 du fichier manifeste : `e1a6c087c7105efd252417d90f39d7ae` (il dépend de la fin de ligne).
- **0 lecture non initialisée** sur les 85. Trois clés rejouées en séquentiel (au lieu de 11 processus) : MD5 identiques.
- **Colonnes** : héros (animation, X, Y, Z, ForceX/Y, PV), objet (en cours, phase, compteur, compteur de soin, PM), compte, `rng0/1/2` et pas, par orbe (statut, identité, drapeaux, position, forces, animations, mots `+0x274..+0x290`, `+0xCC/D0/DC/E0`, touche, pente, sol, boîtes, attaque), cibles, touches, événements.

| Famille | Clés | Ce qu'elles mesurent |
|---|---|---|
| Base (7) | `cast`, `cast_seedB`, `cast_hpfull` (12/12), `cast_hpover` (13/12), `cast_hpcap` (11/12), `cast_hpbig` (1/40), `cast_pm1` | calendrier du §2.7 ; le soin plein toujours joué |
| Cibles (17) | `tgt_orbit_touch` (+`_south`, `_far`), `tgt_drop_near`/`far`/`edge119`/`edge121`, `tgt_three`, `tgt_two_wrong_order` (+`_qfix`), `tgt_topslot` (+`_qfix`), `tgt_vanish_before_release1/2`, `tgt_drop_near_qfix`, `tgt_three_qfix`, `tgt_drop_near_hp50` | touches, visées, deux lâchers ; **production = `_qfix`** pour `two_wrong_order` et `topslot`, `drop_near` et `three` valent `_pf` et `_qfix` |
| Marche, saut (5) | `walk_east`, `walk_south_west`, `walk_north_into_wall`, `walk_west_to_edge`, `jump240` | relation de poussée ; mort en phase 2 ; Z de l'orbe = Z du héros du tick d'avant + `0x80000` |
| Rond (8) | `circle_tap_200`, `circle_hold_330_360`, `circle_hold_352_356`, `circle_hold_353_360` (+`_circfix`), `circle_hold_392_396`, `circle_hold_393_400` (+`_circfix`) | §2.10 ; **production = `_circfix`** |
| Interruptions (24) | `hurt` à T = 10, 33, 34, 41, 42, 43, 62, 82, 83, 101, 102, 103, 122, 142, 143, 172, 173, 202, 203, 300, 352, 353, 392, 393 | R-EL-6 : la frontière est T ≤ 202 |
| Verrou (5) | `lock200`, `lock250`, `lock352`, `lock360`, `lock100_one_free` | §2.11 |
| Bords (7) | `edge_west_x20`/`x50`/`x60`, `edge_north_y10`/`y40`, `edge_east_x1235`, `edge_south_y950` | §2.13 |
| Table (7) | `table_full`, `table_1_free` à `table_6_free` | §2.12 |
| Relief (5) | `wall_col5`, `wall_col3`, `step_hb1_col5_9`, `water_cols5_12`, `hero_in_water_cols3_5` | §2.13 |

Sorties lisibles : `H/out/keysum2_all.txt` (1 764 lignes), `H/out/hurtsum2_all.txt`, `H/out/freed2.txt` (par clé : libération, naissances, morts, pas du générateur, sons), `H/out/facts_cast.txt`.

**Libération de l'objet** (tick) : base 393 ; `table_full`, bords, murs, touches rapprochées 229 ; `walk_south_west` 300 ; `walk_north_into_wall` 259 ; `walk_west_to_edge` 267 ; `circle_tap_200` et `hold_352_356` 398 ; `hold_330_360` 424 ; `hold_353_360` 401 ; `hero_in_water` 2.

## 4. Vecteurs, modèle, mutants

- **Fichiers** (`H/vec_run1/` et `H/vec_run2/`, `cmp`-identiques, seed 20261030, rejoués depuis une mémoire vide à 100 %) :

  | Fichier | Vecteurs | binary_only | Comparables | MD5 |
  |---|---|---|---|---|
  | `vec_water2_driver_80035790.json` (objet `0x2E`) | 8 603 | 486 | 8 117 | `72c4e554ef359d90df716cb62de41291` |
  | `vec_water2_cancel_80034C54.json` | 700 | 183 | 517 | `fcb9f8939116753d116e5911596de4f0` |
  | `vec_water2_heal_full_80033274.json` | 1 785 | 595 (a0 ≠ héros) | 1 190 | `265dee04e3af47bc40e9c5c94ccec4bd` |

  - Les stubs (naissance, création d'effet avec masque, son) sont seuls remplacés. La garde, l'annulation générale, `DestroyEntityNoFx` et le soin plein sont le vrai code.
  - Couverture : pilote 181/189 (les 8 mots restants sont les branches `0x2D` seules : `0x80035804-0x8003580C`, `0x80035990-0x800359A0`), garde 19/19, annulation 54/54, `DestroyEntityNoFx` 15/15, soin plein 78/78.
- **Vecteurs d'h4f1 pour `0x2E`** (déjà versés) : pilote 1 668 (95 binary_only ; comparables : 1 438 sans création, 74 toutes créées, 24 en préfixe, 37 « autre ») ; annulation 500 ; soin 504. Au total, h4f1 joue 2 452 vecteurs de `0x2D` et laisse 1 668 à h4f2.
- **Mon modèle `w2model.py` : zéro écart** sur les 12 088 vecteurs de mes trois fichiers plus les 1 668 + 500 + 504 d'h4f1. Il ne lit que des octets listés (`Unlisted` fatal).
- **Mutants du modèle** (`vec_selftest_w2.py`, `H/out/selftest_w2.log`) : 80 non équivalents tués sur 80 (sur les vecteurs comparables), 4 équivalents déclarés. Plus petits nombres de tueurs : fin de phase 1 à 61 (20), à 59 (25), deux comparaisons non signées (31), boucle d'annulation exclusive (33), boucle de la phase 2 exclusive (41).
  - Équivalents : le test d'entrée de la boucle de table non signé (la boucle répète le test signé et aucun enregistrement n'égale un compteur négatif) ; `p0` lu sur 16 bits non signés (tous les `p0` du binaire sont positifs) ; le compte de l'annulation lu une fois ; les anneaux faits à l'entité soignée (domaine comparable : le héros).
- **Classes à compter par T0 (a)**, sur mes fichiers (`H/out/classes2.txt`) :
  - Pilote, comparables par phase : 2 934 (phase 0), 3 255 (phase 1), 1 291 (phase 2), 637 (autres).
  - Pilote, masque « une création acceptée après un refus » : 114 comparables à marquer `binary_only` (dont 112 au tick du soin). Ceux que l'adaptateur joue : 8 117 − 114 = 8 003.
  - Annulation : 1 de cette classe, 516 jouables.
  - Soin : 280 de cette classe, **910 jouables** (350 « toutes créées » et 560 « k créées puis refusées », `0` compris).
  - Garde échouée avec objet en cours `0x2B` ou 0 : 1 088 + 1 125 = 2 213 comparables.
  - Phase 2 dont le premier orbe trouvé a le statut 0 ou 4 : 53 + 70 = 123 sur 1 291. Cela exige la surcharge à compte d'h4f1 : j'ai ajouté `slot_status` aux vecteurs pour pouvoir compter.
- **C75 réel sur les six lignes de la table** (`c75_tuples.py`, `H/out/c75_tuples.txt`) : 1 686 appels (1 674 d'orbite, 6 lâchers, 6 vols), **0 écart** avec la forme close et la relation de poussée. Il couvre p2 = 0 avec p0 = p1, et p3 = −6 avec angle de naissance négatif, que les 4 050 vecteurs aléatoires d'h4f1 ne touchent que par hasard. Le défaut D-W1 est reproduit sur le vrai C75.
- **Forme close contre clés** (`orbit_check.py`) : sur 16 203 ticks d'orbite de 10 clés, rayon et angle 0 écart, Y et Z 0 écart. X : 6 écarts, tous au tick qui précède une mort au bord de la carte (serrage `ClampStepToMapEdge`).

## 5. Table de correspondance des mots du binaire vers la DLL

Source : `H/out/mapping_scan2.txt`. Z du binaire = Z de la DLL + 1 (ADR-0026).

| Mot binaire | Rôle | Membre ou règle de la DLL | État |
|---|---|---|---|
| `[0x80127164]`, `[0x80127160]`, `[0x8012715C]` | objet, phase, compteur | `ItemInUse`, `ItemUsePhase`, `ItemUseCounter` (`EntityScriptProxy.cs:442-448`) | existe |
| `[0x80127118]` | compteur de soin | `ItemHealCounter` (D-H4F1-3) | **manque au HEAD, h4f1 le pose** |
| `[0x80134360]` | compte | `TargetQuery.StoredCount` ; surcharge à compte | existe |
| `[0x80126F28]` demi-mot | Rond tenu | `TickPad.ButtonsHold & PadState.Circle` | existe |
| héros `+0x14` / `+0x18` | PV, PV max | `Hp` / `HpMax` | existe |
| héros `+0x88`, `+0x18C` | animation, pente | `TargetAnimationId`, `Slope_18c` | existe |
| héros `+0x114/118/11C`, `+0xC4/C8` | position, forces | `PosX/Y/Z`, `ForceX/Y` | existe |
| entité `+0x10`, `+0x68`, `+0x6C`, `+0x70` | statut, type, drapeaux, code A | `Status`, `SpriteType`, `Flags` (+ `ResyncControllerFromFlags`), `SpriteProgramIndexes[0]` | existe |
| `+0xCC/+0xD0` | poussée | `PreviousAdjustedForceX/Y` | membres, consommateur = i2b |
| `+0x274` | p0 | `TomeWords.Read274/Write274` | existe |
| `+0x278`, `+0x27C` | p1, p2 | `DelayOrAngleOrEntityId`, `ItemState` | existe |
| `+0x280..+0x290` | p3, mode, rayon, angle, durée | `AIValues` (paires de `short`) : accesseurs 32 bits **signés** | **manque au HEAD, h4f1 les pose** |
| `+0x1B8`, `+0x28` | effet attaché, porteur | pas de membre | vecteurs `binary_only` |
| `0x8002357C` (6 enr. + sentinelle) | table de l'eau 2 | à écrire | **manque propre à h4f2** |
| `0x800233EC` indices 14, 15 | aiguillage d'annulation | `CancelItemMode` (h0a) | existe |
| `0x80033274` | soin plein | `HeroHeals.LargePotion` | existe (e0c) |
| `PlaySoundEffect(0x30)` | son du soin | aucune constante | **manque à nommer** |
| `0x80023654/94` | tables 32 directions | `BurstTableX/Y` (privées), `AnimationTables.OffsetXList/YList` | existent |
| `0x800204F0/6F0` | sin/cos 256 | classe des tables d'h4e2 | h4e2 |
| `0x8003BDD8(0,26,…)` | effet d'annulation | `EffectStage.CreateNow` (h4f1) | h4f1 |
| `0x80039F58`, `0x8003A774` | naissance, destruction | `SpawnEntityBySpriteIndex`, `DestroyEntity(e)` | existent |

Pour h4f2, les manques propres sont **la table de six enregistrements**, **la constante du son `0x30`** et **l'argument d'objet du pilote** (le binaire lit `a0`, et les vecteurs passent un argument différent de `ItemInUse`).

## 6. Sondes de la DLL à faire en T0 (prédiction écrite avant ; une sonde contredite est un arrêt)

Valeurs en repère de la DLL (Z du binaire − 1 pour les entités) sauf mention. À refaire au HEAD de départ de h4f2, qui aura changé.

- **P1, naissances.** Aux ticks 42, 62, 82, 102, 122, 142, dans les six plus basses cases libres (1 à 6 sur table vide), statut Normal à la fin du tick, (6 553 600, 6 553 600) bruts, `PosZ` 524 289, `Flags 0x32034`, A 254, C 75, `BreakEffect` 8. Mots (p3, mode, r, angle, durée) : (8, 1, 0, 64, 310), (8, 1, 0, 53, 290), (8, 1, 0, 42, 270), (−6, 1, 0, −216, 290), (−6, 1, 0, −251, 270), (−6, 1, 0, −30, 250). `+0x274` = 3584, 3584, 3584, 2048, 2048, 2048 ; `+0x278` = 3584 ×3, 3072 ×3 ; `+0x27C` = 0 ×3, 32 ×3. Aucune action de C75 au tick S ; aucun tirage ; la phase vaut 1 à la fin du tick 142.
- **P2, premier tick d'orbite** (suppose i2b). Orbe 1 à 43 : r 64, angle 72, durée 309, (6 601 792, 6 547 328), `PosZ` 524 288, `AdjustedForce` (48 192, −6 272), poussée remise à 0. Orbe 4 à 103 : r 96, angle 34, durée 289, (6 608 032, 6 586 432), `AdjustedForce` (54 432, 32 832).
- **P3, forme close.** Rayon et angle égaux à `orbit_series` à chaque tick d'orbite des six orbes (1 674 ticks sur `cast_pf`). La poussée suit la relation du fait 12 d'h4f1 sur `walk_east`.
- **P4, soin à 172.** PV 4 → 12 ; huit créations de l'effet 14 (animation 0) à (6 553 600, 6 553 600), Z 524 289 repère du binaire ; **un seul son, 48 (`0x30`)**, jamais 49 ; **zéro tirage** (l'état du générateur après l'image égale `rng0(t+1)` de la clé). Pleine vie : mêmes huit créations et même son. 13/12 → 12. `LargePotion` ne joue aucun son (h1 P24).
- **P5, fin de phase.** Anim `0x34` à 202, animation 0 à 228, objet libéré à 393 ; 229 sans orbe ; 353 pour les tables à 1, 2 ou 3 cases libres ; 393 pour 4, 5, 6.
- **P6, deux lâchers.** À 352 et 392 : `Flags 0x32134`, `ForceZ` 622 592 en fin de tick, 3 pas sans cible. Atterrissages à 392 et 432 par l'E1 en ligne avec l'effet de bris 8. `StoredCount` égale le compte de la clé aux deux lâchers (6).
- **P7, interruptions.** `T=142` donne 5 effets 26 et pas de sixième naissance ; `T=143` en donne 6 ; `T=172` ni soin ni son 48 ; `T=173` soin puis annulation ; `T=202` annulation (heal=59, pas de `0x34`) ; `T=203, 300, 352, 353, 392, 393` rien d'annulé. Hero : colonnes après T comparées au banc au poke (animation, X, Y, Z, son 23).
- **P8, verrous.** `lock200/250/352` : six effets 26 et objet libéré à T. **`lock360` : six effets 26 dont les trois premiers en vol** (Z du binaire 4 587 521) ; sinon l'orbe en vol n'est pas au statut Normal dans la DLL. `lock100_one_free` : l'orbe de la case 63 est détruit.
- **P9, Rond.** §2.10. En production les clés `_circfix` seules ; D-H4F1-9 vaut par orbe à partir de son propre lâcher.
- **P10, cibles.** `tgt_orbit_touch` : touches à 68/69, 93/94, 118/119, 143/144, 168/169, 193/194, 9 pas chacune ; 64 dégâts.
- **P11, bords et relief.** §2.13.
- **P12, angle négatif.** Au premier C75 des petits orbes, l'angle vaut 34, 255 et 220.
- **P13, port du C#.** `LargePotion` rejoue les 910 vecteurs de `0x80033274` aux masques jouables sans écart (déjà mesuré en Python ; à refaire sur le vrai C#).
- **P14, alarme.** `LowHpAlarmCounter = 0` posé au début de chaque test de monde (h1) ; `cast_hpbig` : son 400 à 1, 47, 93, 139 puis aucun.
- **P15, table 2.** La table `0x8002357C` de la DLL égale l'exécutable mot à mot (36 + 2 mots) et le test de la sentinelle.

## 7. Ce que la tranche doit faire

- **Prérequis** : h4f1 faite (`WaterTome1Ai`, `OrbTick`, `Cancel`, accesseurs 32 bits, `ItemHealCounter`, `(C, 75)`, surcharges internes), donc aussi h4e2 et i2b par h4f1 ; arbre partagé et ordre sériel ; T0 refait au HEAD de départ.
- **Périmètre** :
  - La table `Table2` (six enregistrements) et la branche du pilote : appel `HeroHeals.LargePotion(monde, état, héros)`, puis le son `0x30` une fois.
  - La constante du son, nom à contrôler par `check_names.py`. Coordonner avec h1, qui emploie aussi `0x30` (Extrait, Breuvage) : relire h1 au HEAD de départ pour ne pas créer deux constantes.
  - Les trois entrées de `PlayerManager` et une constante `WaterTome2Item = 0x2E`.
  - Les tests, l'annexe `e20-h4f2/`, un ADR, l'index.
- **Hors périmètre** : C75, l'annulation, les accesseurs, `ItemHealCounter`, le registre, le sprite 19, les tables 256, i2b, `HeroHeals`, la piste XA, `TestSaves`. Le préréglage `arsenal-b-m14` porte déjà le livre 46.
- **Ce que h4f2 réutilise tel quel de h4f1** : `OrbTick` et sa surcharge `(entités, compte, inclusiveBound, sortThreshold, tenue, releaseOnce)`, `Cancel` et sa surcharge à compte, `Register`/`Keys`/`SpriteTypes` (non rappelés), `ReleaseOnce` (D-H4F1-9), les accesseurs signés de `TomeWords`, `ItemHealCounter`, `TargetQuery.StoredCount/Find/DistanceKey`, `EffectStage.CreateNow`, le banc d'h4f1 (registre vide du runner et gestionnaire de test aux réglages de la ligne), à rendre générique sur l'objet.
- **Fichier : une table de plus dans la classe de h4f1, ou un fichier neuf ?**
  - *Défaut proposé* : une table de plus dans `WaterTome1Ai.cs`. Le binaire n'a qu'une fonction pour les deux objets (deux comparaisons de `a0`). Les pilotes séparés d'h4c1/h4c2 et d'h4d1/h4d2 correspondent à des fonctions distinctes ; à l'inverse, E3, partagé par deux tomes, est resté dans une seule classe (ADR-0111). D-H4F1-1 prévoit déjà « h4f2 y ajoute la table de l'eau 2 et le soin plein ».
  - *Alternative* : un `WaterTome2Ai.cs` mince (Drive et Cancel qui délèguent à un `Run` interne). Les entrées de `PlayerManager` y seraient plus uniformes, au prix d'un fichier de plus et d'un `Run` à exposer. Le garde de noms (`rules.py`, règle 3 : un type principal par fichier) accepte les deux.
  - *Condition pour l'un comme l'autre* : l'**entrée interne du pilote prend l'objet en argument** (`Drive(héros, objet, entités, compte)`), parce que les vecteurs passent un argument différent de `ItemInUse`. h4f1 peut l'écrire ainsi dès maintenant : sinon h4f2 devra changer une signature que les tests d'h4f1 utilisent. `Drive(héros)` resterait l'entrée de l'eau 1.
- **Clés de registre** : aucune. Registre inchangé.
- **Entrées de `PlayerManager`** (les trois mêmes lignes qu'h4f1, **exécution sérielle**) :
  - `StartItem` (`:1150`) : ajouter `|| item == WaterTome2Item` à la liste qui va à `TomeStart`.
  - `UpdateItemUseDriver` (`:2061`) : `item == WaterTome2Item ? WaterTome1Ai.Drive(player, item)`.
  - `CancelItemMode` (`:879`) : `else if (item == WaterTome2Item) WaterTome1Ai.Cancel(player)`.
- **Phases** : A (inerte en production : table, branche du pilote, tests par les trois coutures de h0a) puis B (les trois entrées, tests de production).
  - **T1** : (t1) table contre l'exécutable ; (d1) pilote contre `vec_water2_driver` ; (h1) `LargePotion` contre les 910 vecteurs jouables ; (c1) annulation contre les 516 ; (k) C75 tick par tick sur les six lignes ; les tests de monde par famille de clés.
  - **T2** : (p1) Rond avec le seul tome 46 : `cast_pf` ; (p2) `tgt_drop_near_qfix` ; (p3) `hurt143` (six orbes) ; (p4) `circle_hold_353_360_circfix` ; (p5) `circle_hold_393_400_circfix` ; (p6) `cast_hpfull`. Les épingles du registre sont inchangées.
  - **T3** : mutants, au moins 40, portés depuis les 80 du modèle (table échangée, six enregistrements perdus, `+0x28C` à reste positif, p3 sur 16 bits, `LargePotion` remplacée par `LargeHeart`, soin à 29 ou ≥ 30, son `0x31`/absent/double, `Hp` partiel, 7 ou 9 anneaux, indices d'anneaux, animation 2, fin de phase à 59/61, `0x2E` non routé vers `Cancel`, entrées retirées).
- **Preuve de retrait** (à déduire des définitions, donc à écrire au T0) :
  - Remettre les trois entrées `0x2E` au bouchon : rouges exactement les tests de production ; les tests de monde par couture restent verts.
  - Neutraliser la branche `0x2E` du pilote : rouges (d1), tous les tests de monde sauf `hero_in_water`, et les tests de production.
  - Retirer le soin ou le son : rouges (d1), les clés de monde qui atteignent 172, et (p1).
- **Recette de l'auteur** (non bloquante) : `arsenal-b-m14`, tome 46 en objet du Rond. 0,64 s de pose ; orbes à 0,84, 1,24, 1,64 s (grands, horaire), puis 2,04, 2,44, 2,84 s (petits, anti-horaire, qui respirent entre 24 et 36 px) ; soin complet, huit anneaux et un son à 3,44 s ; Alundra libre à 4,56 s ; trois orbes lâchés à 7,04 s, trois autres à 7,84 s ; objet libéré à 7,86 s (menu Start refusé jusque-là).

## 8. Tests existants qui bougeraient (liste prédite, à recompter en T0 (d) par exécution)

- **Les cinq sommes ne bougent pas** : `NativeSpriteRegistryTests.ProductionRunner_RegistryHoldsTheHandlers…` (`:60`), `LiftableAiRegistrationTests.R1` (`:84-89`), `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3` (`:187`), `BallFlamesTests.M3`. Elles recevront déjà `+ WaterTome1Ai.Keys.Count` de la part de h4f1, h4f2 n'ajoutant aucune clé.
- **Les deux épingles littérales ne bougent pas** : `WindTome1AiTests.cs:60` et `WindTome1ProductionTests.cs:120`.
- `WindTome1ProductionTests.cs:121` pin `ProductionWiredWeaponTypes` : inchangé, les tomes ne sont pas des tirs d'arme.
- `HeroItemUseTests.A3_…` (`:224-241`, `0x2E`) passe par les coutures et `TomeStartTests` appelle `TomeStart` directement : inchangés.
- Aucun test n'épingle `0x2E` comme bouchon. Seul `HeroItemUseTests.cs:321` prend `0x20` en exemple.
- **Liste prédite : vide** parmi les tests existants. Les tests d'h4f1 restent inchangés si la surcharge interne d'objet est écrite par h4f1.
- **h1 n'est pas un prérequis technique de h4f2** [INFÉRENCE sur la lecture, soutenue par l'annexe d'h1] : `HeroHeals.LargePotion` existe depuis e0c et h1 T0 n'y change rien (« no body is missing ») ; la banque de sons résout 48. L'ordre d'h1 avant h4f2 est celui de D-E20-88, pas une dépendance de code. La constante du son `0x30` est le seul point de contact possible : à relire au HEAD de départ.

## 9. Risques

- **R1.** i2b non faite : sans elle les orbes ne bougent pas (via h4f1). A2 et B en dépendent.
- **R2.** Les trois lignes de `PlayerManager` sont modifiées par h4f1 puis h4f2 : sérialiser, et ne pas toucher les entrées d'h1.
- **R3.** Signature du pilote d'h4f1 sans l'objet : h4f2 devrait la changer.
- **R4.** Ownership de la constante du son `0x30` avec h1.
- **R5.** Le contact avec le décor est un écart connu de ±1 tick (R-EL-5, D-E20-38). Les clés de mur, de marche et de bord sont concernées ; les orbes du premier groupe, plus larges, y sont plus exposés.
- **R6.** `LowHpAlarmCounter` est un global de session : les clés `hpbig` et `hpcap` exigent un compteur à 0 en tête de chaque test.
- **R7.** Le premier groupe atterrit au tick même du second lâcher (392) : l'ordre des passes par case croissante et `RecycleDestroyedEntities` en tête de tick doivent donner les 3 pas à 392.
- **R8.** L'orbe en vol doit rester au statut Normal dans la DLL pour que l'annulation le détruise (`lock360`).
- **R9.** Banc : `tgt_drop_near_hp50` n'apporte rien et les cibles du banc ne meurent pas à 0 PV. Une cible « tuée entre les deux lâchers » n'est donc couverte que par `vanish_before_release*`.
- **R10.** Les clés à 57–62 leurres (`table_k_free`) sont lentes : 3 à 4 minutes chacune dans l'oracle.
- **R11.** Le Rond tenu gèle sans borne les six orbes (R7 d'h4f1, comme l'original).

## 10. Défauts de l'original trouvés

- **D-W1 (hérité, deux fenêtres).** Le lâcher laisse la durée à 0 ; un Rond tenu à l'image qui suit **l'un des deux lâchers** le relance à chaque tick tenu. Binaire : `circle_hold_353_360` relance les trois premiers orbes à chaque tick de 352 à 360 (atterrissage à 407 au lieu de 392) ; `circle_hold_393_400` fait de même pour les trois derniers et lance en plus un nouveau tome (PM −1). La correction (`ReleaseOnce`, D-H4F1-9) vaut sans changement de code pour les deux fenêtres.
- **Non-défauts constatés (« comme l'original »)** :
  - Le soin se joue à pleine vie, avec ses anneaux et son son.
  - Le verrou détruit aussi les orbes en vol (§2.11).
  - Le Rond tenu gèle le second groupe pendant le maintien.
  - Les grands orbes ne « respirent » pas (p0 = p1, p2 = 0) : données du binaire.
- **Hérité de h4a** : un tome lancé dans l'eau profonde dépense 1 PM avant d'être annulé au tick 2.

## 11. Questions à l'auteur (choix par défaut pris, D-E20-83)

- **Q-H4F2-1 : tenir Rond juste après un des deux départs d'orbes.** L'eau 2 lâche trois orbes à 7,04 s puis trois autres à 7,84 s. Ce qui se voit dans l'original : si on tient Rond à partir de l'image qui suit un départ, ces orbes sont relancés à chaque image dans une direction tirée au hasard, montent tout droit et retombent bien plus tard (en tenant 0,16 s depuis 7,06 s, les trois premiers retombent à 8,14 s au lieu de 7,84 s). À 7,86 s, l'appui lance en plus un nouveau tome (1 PM de moins).
  - Option A, corriger : les orbes ne partent qu'une fois. Coût : une valeur écrite en plus au départ, rien d'autre de visible. Le gel du compte à rebours par Rond tenu reste comme l'original (Q-H4F1-3).
  - Option B, reproduire : zéro écart avec l'original.
  - **Défaut : A** (même réponse que Q-H4F1-1).
- **Q-H4F2-2 : une scène qui verrouille Alundra pendant la vie des orbes.** Entre 2,84 s et 7,84 s environ, si un dialogue ou une scène verrouille Alundra, tous les orbes, y compris ceux en plein vol (entre 7,04 s et 7,84 s), disparaissent dans un petit éclat. En eau 1 ce cas n'existe pas, l'objet étant déjà libéré quand les orbes volent.
  - Option A : comme l'original.
  - Option B : épargner les orbes en vol (un test de statut en plus, écart sans preuve de défaut).
  - **Défaut : A.**

## 12. Limites, et ce que je n'ai pas fait

- Je n'ai exécuté aucun C# : l'équivalence de `LargePotion` repose sur la lecture du source, mon port Python et le rejeu d'h1 (138 vecteurs, commité). Les sondes du §6 sont des prédictions.
- Les clés de verrou sont des [INFÉRENCE] sur le site d'appel (le code d'annulation est réel).
- Les clés `_qfix` et `_circfix` sont des variantes de la machine par patch (trois instructions de la requête ; un crochet avant l'écriture finale du lâcher).
- La structure de fichier (une classe ou deux) est une proposition sans effet visible en jeu.
- L'arbre contenait des modifications d'h1 (executor en cours) ; je n'y ai pas touché ni lu au-delà de `1d3b049f`.

## 13. Chemins (tous sous `H`)

- **Rejeu** :
  - `w/h4o/water2_make_keys.py OUT --jobs N`, deux fois (85 MD5 = `keys_run1/manifest.txt`).
  - `w/tools/vec_water2.py OUT 20261030`, deux fois (trois MD5 du §4).
  - `w/tools/vec_selftest_w2.py H/vec_run1 D:/…/e20-h4f1/disc/vec` (modèle et mutants, plus les vecteurs d'h4f1 pour `0x2E`).
  - `w/tools/c75_tuples.py` ; `scripts/orbit_check.py keys_run1 …` ; `scripts/dll_largepotion_check.py vec_run1 D:/…/e20-h4f1/disc/vec` ; `scripts/binfacts2.py`.
  - Les scripts lisent le binaire et `data-extracted/data/map_alundra.json` par chemin absolu hors scratchpad.
- **Clés** : `keys_run1/`, `keys_run2/` (85 fichiers chacun et `manifest.txt`). Rejeu séquentiel de trois clés dans `keys_seq/`.
- **Vecteurs** : `vec_run1/`, `vec_run2/` (trois fichiers).
- **Sorties** (`out/`) : `keys_manifest.txt`, `keysum2_all.txt`, `hurtsum2_all.txt`, `freed2.txt`, `facts_cast.txt`, `binfacts2.txt`, `orbit_check.txt`, `c75_tuples.txt`, `selftest_w2.log`, `classes2.txt`, `mapping_scan2.txt`, `dll_largepotion_check.txt`, `vec_manifest_run1.txt`, `vec_manifest_run2.txt`, `keys_run1.log`, `keys_run2.log`, `vec_run1.log`, `vec_run2.log`, `SHA1SUMS_h4f2.txt`.
- **Copies d'oracle** : `w/h4o`, `w/tools`, `w/vech`, `w/lst0`, `scripts/` (copiés d'`e20-h4f1/disc/`), `critic-copy/` (copie de `e20-h4f1/critic/`).
- **Listings du binaire** : `D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/e20-h4/work/lst/` (`drv_80035790.txt`, `heal_full_80033274.txt`, `cancel_80034C54.txt`, `cancel_800350C0.txt`, `driver_8003634C.txt`, `C75_8007bd8c.txt`, `f_8003A774_DestroyNoFx.txt`).
- **Binaire** : `D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted/ALUN_CD.EXE`.