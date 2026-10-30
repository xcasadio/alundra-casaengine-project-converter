# Rapport h3e-r2-m14 : mesures de l'oracle sur les cellules réelles de la carte 14

Aucun fichier n'a été écrit dans le dépôt. Les scripts n'ont tourné que depuis ma copie de banc, avec `python -B`. La DLL n'est lue que par `git show 1d3b049f:<chemin>` ou par `R/head/`. Aucun `dotnet` n'a été lancé.

**Préfixe de chemin.** `R` désigne `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m14`.

Les citations ont la forme `R/out/<fichier>:<ligne>`. Je note `B/` pour `R/out/bean_A/`, `G/` pour `R/out/grass_A/` et `RK/` pour `R/out/rock_A/`.

**Étiquettes.** [FAIT] = lu dans le binaire, la carte ou le code. [MESURÉ] = sorti de l'oracle. [INFÉRENCE] = déduit.

## 0. Ce qu'il faut retenir (écarts avec le brouillon)

1. **Beannoïde (arc 1).** La bombe est posée par l'interface, la mèche réduite à 2, et Alundra reste à 5 cases. Sur les cellules réelles, au pixel de l'enregistrement 1, la chronologie de K4 est reproduite tick pour tick. Les nouveautés sont le recul, qui dépend du côté d'Alundra, et un défaut de géométrie. Au pixel (540, 552), le bord NORD de la zone est tronqué à 17/18 au lieu de 22/23. Une marche de terrain soulève la bombe de 48 à 64 px. Les bords est, ouest et sud valent 33/34 et 22/23.
2. **Contenu du butin (arc 2).** Il est décidé à la création, jamais à la mort. L'enregistrement 1 vaut 0x47 (sprite 101) dans ArcRun, et la DLL l'épingle déjà. Le type 99 de K4 est un artefact de la graine du banc.
3. **Herbe (arc 3).** Le préréglage (756, 696) réveille le Beannoïde 3 (enregistrement 3). La case (780, 696) laisse les sept Beannoïdes dormants. Sans le pas par image du générateur, le butin change : deux objets au lieu d'un.
4. **Roche (arc 4).** Les départs 300, 304, 308, 312, 316 et 324 sont mesurés de bout en bout, cœur compris. Le cœur moyen rend +2 PV. Le même coup de bombe coupe le buisson (12, 24), ce que le brouillon ne dit pas.
5. **Couvercle (arc 5).** Il est présent dans toutes les géométries mais n'est jamais touché. Les bombes sont à 193 px ou plus de lui.
6. **Lecture non initialisée.** Une lecture non initialisée (0x80152F08, bit 2) conditionne le ramassage dans l'oracle. Avec une initialisation « jeu ordinaire » écrite par le harnais, tous les relevés ont 0 lecture non initialisée et sont identiques à la base (§1).

## 1. Banc, entrées, déterminisme

- **Binaire.** `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`, vérifié à nouveau.
- **Carte.** `map_14.json` a pour MD5 `16c37fba7f71cdb275635710a46d2231`.
  - Cité à : `R/out/INPUTS.md5:1`.
- **Cellules.** Le champ de cellules réel de la carte 14 est écrit dans la table de l'oracle par `G.make(cells=...)`.
- **Banc.** C'est une copie du banc `h3e/bench`. Mes scripts sont `r2lib.py`, `r2_bean.py`, `r2_grass.py`, `r2_rock.py`, `r2_lid*.py`, `r2_others.py`, `lootmodel.py`, `lootcheck.py`, `loot_sequence.py` et les `drive_*.py`.
  - Checksums : `R/SHA1SUMS_my_scripts.txt`.
- **Écritures du harnais, toutes listées dans les scripts :**
  - pixels des entités, z = octet de hauteur de la cellule × 16 px ;
  - mèche de la bombe réduite à 2 pour le Beannoïde ;
  - statut 3 forcé et générateur posé à la graine à la fin du tick K = 5 pour l'herbe ;
  - pas par image du générateur après chaque tick ;
  - PV initiaux d'Alundra (`G.make` ignore son argument `hp`) ;
  - initialisation « jeu ordinaire » des 11 octets du dernier point.
- **Pas par image.** [FAIT] Le binaire fait `s ← s·0x7D2B89DD + 0xE06A02E7` une fois par appel de la fonction de frame.
  - Cité à : `R/out/dis_8002BD0C_frame_rng_step.txt:8-17`.
  - Les relevés Beannoïde et herbe l'appliquent. K4 ne l'avait pas, et le Beannoïde n'en dépend pas (`B/SUMMARY.txt:45` identique à `:1`).
- **Convention de tick.** K est le tick où la bombe est vue en statut 3. Il vaut t4 pour le Beannoïde (mèche 2), t246 pour la roche (mèche entière) et t5 pour l'herbe (statut forcé). Le résultat de `0x95` lu après le tick t est vu par le programme au tick t+1.
- **Rejeu des anciennes clés.**
  - K4 sur banc plat est identique octet pour octet à la lecture : `R/out/replay/cmp_k4.txt:1`.
  - Le `c_k3_hero.py` de la critique rejoué à 300 et 324 donne les mêmes résultats : `R/out/replay/c_k3_hero_14_300.txt:1-2` et `R/out/replay/c_k3_hero_14_324.txt:1-2`.
- **Déterminisme.** Chaque relevé a été produit au moins deux fois avec une sortie identique (`diff -rq` ou `cmp`).

  | Relevé | Comparaison | Résultat |
  |---|---|---|
  | `bean_A`, `bean_B`, `bean_C` | `diff -rq` | identiques (C refait après l'ajout des crochets) |
  | `grass_A`, `grass_B`, `grass_C`, `grass_D` | `diff -rq` | identiques |
  | `rock_A`, `rock_B`, `rock_C` | `diff -rq` | identiques |
  | `bean_alt_*`, `lid_arcs_*`, `lid_zone_*`, `bean_tiers_*` | `cmp` | identiques |
  | `loot_*`, `others_*`, naissances, trajectoire de l'enfant, relevé des lectures | `cmp` | identiques |

  - Manifeste de 372 fichiers : `R/out/MANIFEST.md5`.
- **Lectures non initialisées.**
  - Relevés Beannoïde : 0 (`R/out/uninit_reads_check.txt:1-4`).
  - Herbe avec objet : 1 site, `0x80152F08` lu en `0x80045008`, 15 fois (`R/out/uninit_reads_check.txt:5`).
  - Roche : 5 sites. Les quatre autres sont `0x801ECA3C` (mot de drapeaux lu avant le OR), `0x801EBBCA` (2 octets) et `0x801EBB40` (1 octet, lu comme tampon de texte et indice) (`R/out/uninit_reads_check.txt:7-9`).
  - Le mot `0x80152F08` conditionne le ramassage : [MESURÉ] avec le bit de masque 4 posé (remplissage 0xFF ou 0x04), le ramassage n'a plus lieu (`R/out/uninit_reads_per_site.txt:3-4`).
  - Les remplissages 0x00 et 0x5A sont identiques à la base. `0x801ECA3C` et `0x801EBBCA` sont indifférents.
  - `0x801EBB40` plante le code émulé pour toute valeur non nulle (`:15-17`), donc 0 y est la bonne valeur.
  - **Initialisation « jeu ordinaire »** : les 11 octets à 0. Elle donne 0 site non initialisé et des rapports identiques à la base, pour les 11 relevés d'herbe et les 12 de roche (`R/out/uninit_final_A.txt:1-23`).
  - Les chiffres de ce rapport sont donc valides à zéro lecture non initialisée.
  - [INFÉRENCE] Dans le jeu ordinaire le bit de masque 4 est à 0, sinon aucun objet ne se ramasserait.

## 2. Arc (1) : le Beannoïde tué d'un coup de bombe

### Géométrie écrite

| Élément | Valeur | Source |
|---|---|---|
| Beannoïde | enregistrement 1, page 79, pixel (540, 552), z 48 px, cellule (22, 34), hauteur 3 | `R/out/map14_entities.txt:3` ; `B/b1_main_heroN.txt:1` |
| Bombe | `SpawnWarpEntity` (page 0, sprite global 2) au pixel (540, 552), z 48, mèche 2, statut 3 à t4 = K | `B/b1_main_heroN.txt:1,4` |
| Alundra (côté nord, recommandé) | pixel (540, 472), z 96, cellule (22, 29), \|dy tuile\| = 5, 80 px de la bombe, PV 10 inchangés | `B/b1_main_heroN.txt:1,63` |
| Bombe posée à z = 0 | résultat identique | `B/SUMMARY.txt:46` |

**Réveil.** [FAIT] `BeannoideAi.cs:73` donne `near4 = rel[0] < 4 && rel[1] < 4`, avec `rel` = différence de tuiles. Le Beannoïde dort tant qu'Alundra est à 4 tuiles ou plus sur un axe.

- [MESURÉ] À \|dy tuile\| = 3 ou \|dx tuile\| = 3, il se réveille (animation 4, son 211 au tick 2).
  - Cité à : `B/SUMMARY.txt:47,49,51`.
- [MESURÉ] À 4, il reste dormant : `B/SUMMARY.txt:48,50,52`.
- [MESURÉ] La mort en un coup n'en dépend pas : contact K+17 dans les deux cas.

**Autres Beannoïdes.** Avec les sept Beannoïdes aux pixels réels, tous restent dormants pour Alundra au nord, au sud, à l'est, à l'ouest et au nord-ouest : `R/out/others_dormancy_by_hero.txt:1-5`.

- Le côté nord-est (660, 472) réveille l'enregistrement 2 : `:6`. Il est donc à écarter.

### Table T1.1 : chronologie, relative à K = t4

| Événement | Tick | Source |
|---|---|---|
| Statut 3 de la bombe | K | `B/b1_main_heroN.txt:4,33` |
| Animation 1 de la bombe, son 46 | K+1 | `:5,37` |
| Premier contact (`+0x224` non nul, protection 25), trois étincelles effet 9 à (540, 552, 52), 9 tirages | K+17 (t21) | `:6,34,41` |
| D1 : vie 9→0, animation 5, octet mourant 1, **son 65**, le recul commence | K+18 (t22) | `:7,35,39` |
| Animation 7 | K+22 | `:11,36` |
| Animation 6, drapeaux 0x103→0x143, **son 64** | K+31 (t35) | `:20,38` |
| Statut 4 : **son 84**, **effet 8** (appel `0x8003BE74`), objet né (kind +0x274 = 1, statut 1) à (540, 569, 48) | K+40 (t44) | `:29,40,42,46` |
| Case libre (statut 0, animation 0) | K+41 | `:30,43` |
| Bombe en statut 4 puis libérée | K+53, K+54 | `:31-32,43` |

La chronologie est celle de K4 à l'identique : `R/out/replay/bean_bomb_centre.txt:5,6,28,29`.

### Table T1.2 : recul par tick (Alundra nord)

Le recul va « loin d'Alundra ». C'est `self − hero` dans la DLL : `EnemyHelpers.cs:240`.

| Ticks | Delta par tick | Source |
|---|---|---|
| K+18 à K+21 (animation 5) | (0, +2,000000) | `B/b1_main_heroN.txt:48-51` |
| K+22 à K+28 (animation 7) | (0, +1,250000) | `:52-58` |
| K+29 | (0, +0,249985) | `:59` |
| K+30 | (0, +0,000015) | `:60` |

Total +17,0 px, jusqu'en (540, 569) : `:61`.

### Table T1.3 : autres côtés (bombe sur le Beannoïde, tout le reste identique)

| Côté d'Alundra | Pixel, z | Recul en anim 5 (×4), anim 7 | Total | Objet lâché à | Source |
|---|---|---|---|---|---|
| Nord | (540, 472), 96 | (0, +2,0), (0, +1,25) | (0, +17,0) | (540, 569, 48) | `B/b1_side_N.txt` |
| Sud | (540, 632), 80 | (0, −2,0), (0, −1,25) | (0, −17,0) | (540, 535, 48) | `b1_side_S.txt:16,18,22,30` |
| Est | (660, 552), 80 | (−3,0, 0), (−1,875, 0) ×9 | (−28,875, 0) | (511,12, 552, 48) | `b1_side_E.txt:16,18,22,31` |
| Ouest | (420, 552), 48 | (+3,0, 0), (+1,875, 0) ×9 | (+28,875, 0) | (568,88, 552, 48) | `b1_side_W.txt:16,18,22,31` |
| Nord-ouest | (420, 472), 80 | (+2,496094, +1,109375), (+1,560059, +0,693359) | (+24,0249, +10,6777) | (564,02, 562,68, 48) | `b1_side_NW.txt:16,18,22,31` |

Le côté nord-est est écarté (§ ci-dessus).

- **Recul indépendant de la bombe.** [MESURÉ] Avec la bombe 20 px à l'ouest du Beannoïde (520, 552) et Alundra au nord, le recul reste vers le sud, pas vers l'est : `R/out/bean_bomb_west20_heroN.txt:4,18,31`.
  - Contact à K+20, comme pour un point de l'anneau intermédiaire.
  - Une mutation « direction vers la bombe » donnerait +x, donc distincte (la bombe au pixel du Beannoïde donnerait le vecteur nul).

### Table T1.4 : bords de zone (Alundra nord ; bombe = Beannoïde + (dx, dy))

| Bombe | Contact | Source |
|---|---|---|
| dx +33 / +34 | K+26 / aucun | `B/SUMMARY.txt:9,10` |
| dx −33 / −34 | K+26 / aucun | `:11,12` |
| dy +22 / +23 (bombe au sud) | K+26 / aucun | `:13,14` |
| (+33, +22) | K+26 | `:17` |
| (+34, +22), (+33, +23) | aucun | `:18,19` |
| (−33, +22) | K+26 | `:20` |
| (−34, +22), (−33, +23) | aucun | `:21,22` |
| (20, 10) | K+20 | `:29` |
| dy −22 / −23 (bombe au nord) | aucun / aucun (**tronqué**) | `:15,16` |

- Tous les relevés de la table gardent Alundra à 10 PV.
- **Cause du troncage nord.** Un balayage nord donne un contact à n = 15, 16 (K+20) et 17 (K+24), puis plus rien pour n ≥ 18 : `B/SUMMARY.txt:30-39`.
  - Pour n ≥ 18 la bombe est à z = 64 au lieu de 48 (colonne `bombz`).
  - La cellule (22, 32) a pour hauteur 4, donc 64 px (`R/out/cells_around_record1_and_lid.txt`, ligne de la rangée 32, colonne 22). L'empreinte de la bombe touche cette rangée dès y ≤ 534 et la soulève.
- **Témoin sans marche de terrain.** [MESURÉ] Sur un pixel dont la fenêtre est plate, (276, 536), les quatre côtés sont symétriques : ±33/34 et ±22/23, y compris nord (`R/out/bean_alt_A/SUMMARY.txt:2-9`).
  - Ce pixel ne sert pas d'arc : Alundra au sud y tombe dans un mur (cellule (11, 38), hauteur 9, mur), et les Beannoïdes 4 et 6 sont proches de tous les autres côtés.
- **Conséquence pour le plan.** Au pixel (540, 552), ne pas écrire de bord nord à 22/23. Écrire les bords est, ouest et sud, ou le nord à 17/18 en le disant dû à la marche.

### Table T1.5 : anneaux de contact (bombe sur un axe)

| Axe | K+17 | K+20 | K+24 | K+26 | Aucun | Source |
|---|---|---|---|---|---|---|
| Est | 0 à 17 | 18 à 23 | 24 à 32 | 33 | ≥ 34 | `R/out/bean_tiers_A.txt:1` |
| Ouest | 1 à 17 | 18 à 23 | 24 à 30 | 31 à 33 | ≥ 34 | `:2` |
| Sud | 0 à 10 | 11 à 16 | 17 à 20 | 21 à 22 | ≥ 23 | `:3` |

### Table T1.6 : variantes

| Variante | Résultat | Source |
|---|---|---|
| Animation du Beannoïde au moment de l'explosion : 0, 1, 3, 4 | contact K+17, mort identique | `B/SUMMARY.txt:40-43` |
| Animation 7 | contact K+20, statut 4 à K+43, libre à K+44 | `:44` |
| Sans pas par image | identique à la base | `:45` |

## 3. Arc (2) : le butin du Beannoïde

### Où le contenu est décidé [FAIT, binaire]

- **Création.** `0x80032A40` est appelée uniquement depuis `0x80039F38`, la fin de `InitializeEntity`.
  - Cité à : `R/out/binary_callers_loot.txt:1`.
  - Elle lit l'octet +0x12 de l'enregistrement de carte s'il existe et est non nul. Sinon elle lit l'octet +0x1F de l'en-tête de sprite : pour le Beannoïde, 252 = 0xFC (`R/out/dis_80032A40_creation_roll.txt:41,50`).
  - Elle appelle `0x80032968` puis range le résultat en +0x3C de l'entité (`:51,53`).
  - `0x80032968` tire dans le générateur tant que le code est ≥ 0x80 : `s·0x7D2B89DD + 0xE06A02E7`, indice = `s >> 28`, table à `0x80028E0C + (code & 0x7F)·16 + indice`. Il rend le code s'il est < 0x62, sinon 0 (`R/out/dis_80032968_roll_function.txt:7,12,19,30,33`).
- **Mort.** `DestroyEntity` (`0x8003A59C`) appelle d'abord `0x80032B90` (`R/out/dis_8003A59C_destroy_entity.txt:6`).
  - `0x80032B90` lit seulement +0x3C (`R/out/dis_80032B90_spawn_contents.txt:6`).
  - Elle ne tire rien. Elle crée le sprite (+0x1E) en `0x80039F58` (`:24`) et joue le son 0x54 = 84 (`:51`).
  - Ses appelants sont `0x8003A5B0`, `0x8003A6D0` et `0x800670F8` (`binary_callers_loot.txt:3`).
- **Herbe.** Le tirage de la herbe coupée est un autre chemin : `0x80032C7C` (SpawnRandomLoot), appelé seulement depuis `0x8003A988` (`binary_callers_loot.txt:4`). Elle appelle `0x80032968` (callers de `0x80032968` : `0x80032B08` et `0x80032C9C`, `:2`).
- **Table du Beannoïde (code 0xFC).** Ligne `0x800295CC` : 11 indices donnent 0 (aucun objet), indices 11 et 12 donnent 0xF6, 13 donne 0xFD, 14 et 15 donnent 0xFE.
  - Cité à : `R/out/loot_table_model.txt:1,13-17`.
  - Sur 256 couples de tirages : aucun 176/256 ; item 0x45 (sprite 99) 19 ; 0x46 (100) 19 ; 0x47 (101) 10 ; 0x54 (114) 24 ; 0x55 (115) 8 (`:19-24`).

### Mesures

- **Création.** 125 mots du générateur réglés juste avant la création, couvrant les 16 indices du premier niveau. Contenu et nombre de tirages de l'oracle égaux au modèle lu dans le binaire, 0 différence : `R/out/loot_create_A.txt:126`.
- **Mort.** Pour les six issues possibles (aucun, 0x45, 0x46, 0x47, 0x54, 0x55), l'objet né est de type item + 0x1E, à la position du Beannoïde au statut 4, avec le son 84 à K+40 : `R/out/loot_death_A.txt:1,3,5,7,9,11`.
  - Quand le contenu est 0, il n'y a ni objet ni son 84 : `:1`.
- **Indépendance.** Le générateur remplacé à K+30 par six valeurs ne change ni l'objet ni le son : `R/out/loot_indep_A.txt:1-6`.
- **Enregistrement 1 dans ArcRun.**
  - [FAIT] `GameRandom.InitialSeed = 0xB017C93D` (`GameRandom.cs:26` à 1d3b049f). ArcRun refait `Reset` avant et après le chargement (`ArcRun.cs:231,365`).
  - [MESURÉ] Les sept Beannoïdes créés dans l'ordre des enregistrements par le vrai `SpawnWarpEntity` depuis ce mot donnent : enregistrement 0 → aucun, enregistrement 1 → 0x47 (2 tirages), enregistrements 2 à 5 → aucun, enregistrement 6 → 0x47. `R/out/loot_sequence_A.txt:1-7` ; prédiction du modèle égale : `R/out/loot_dll_stream_prediction.txt:3-9`.
  - [FAIT, DLL] Le test existant `BeannoideLootArcTests.cs:28` épingle déjà `Item = 0x47` pour l'enregistrement 1 de la carte 14. Il concorde avec l'ordre ci-dessus ([INFÉRENCE] pour l'ordre de chargement dans le binaire, confirmée côté DLL par ce test).
  - [MESURÉ] La chronologie complète de (b1) avec le mot 0x35E36190 réglé avant la création (l'état de l'enregistrement 1) donne la pièce de type **101** à (540, 569, 48) au statut 4 : `R/out/bean_main_dllcontent_A.txt:2,29,46`.

### Ce que l'arc peut affirmer sans condition

- Type de l'objet = contenu de la création + 0x1E, statut 1, kind +0x274 = 1.
- Il naît au statut 4 (K+40), à la position du Beannoïde à ce tick (fin du recul).
- Le son 84 est joué ce tick-là (effet 8 en plus).
- **Pour l'enregistrement 1 de ArcRun : type 101** (0x47). Le type 99 de K4 vient de la graine du banc, pas à asserter.
- La veto magique (items 0x26, 0x51, 0x52 sous condition) ne concerne pas ce Beannoïde, dont la table ne contient pas ces items.

## 4. Arc (3) : l'herbe de la carte 14

### Géométrie écrite

| Élément | Valeur | Source |
|---|---|---|
| Bombe | posée à (684, 696), z 16, cellule (28, 43), statut 3 forcé à la fin du tick K = 5, générateur posé à la graine à ce moment | `G/g_hero780_seed12345679.txt:1` |
| Alundra recommandée | (780, 696), z 16, cellule (32, 43) : tous les Beannoïdes dormants, jamais touchée | `:1,12` ; `R/out/others_dormancy_by_hero.txt:8` |
| Alundra du préréglage | (756, 696) : le Beannoïde 3 (684, 744) se réveille (animation 4 au tick 2) | `R/out/others_dormancy_by_hero.txt:7` |

**Marge de blessure.** Alundra sur la même ligne, à l'est de la bombe, est touchée à K+25 pour dx = 24 et 30 (`G/SUMMARY.txt:13,14`). Elle est indemne de dx = 36 à 72 (`:15-22`).

### Table T3.1 : chronologie (relative à K), pour chaque graine

| Graine posée à K | K+18 | K+21 | Sons à K+21, dans l'ordre | Objet |
|---|---|---|---|---|
| 0x12345679 | cellule (28, 43), 1 tirage, effet à (684, 696, 16), son 31 | cellules (27, 42), (27, 44), (29, 42), 4 tirages | 84, 31, 31, 31 | type 101 à (660, 680, 16) à K+21 |
| 0x12345678 | idem, 1 tirage | mêmes cellules, 3 tirages | 31, 31, 31 | aucun |
| 0xDEADBEEF | idem | 4 tirages | 84, 31, 31, 31 | type 114 à (660, 680, 16) |
| 0x0BADF00D | idem | 4 tirages | 31, 31, 84, 31 | type 99 à (660, 712, 16) |
| 0x27182818 | idem | 4 tirages | 84, 31, 31, 31 | type 99 à (660, 680, 16) |

- Sources : `G/g_hero780_seed12345679.txt:4,5,11`, `g_hero780_seed12345678.txt:4,5,11`, `g_hero780_seedDEADBEEF.txt:4,5`, `g_hero780_seed0BADF00D.txt:4,5`, `g_hero780_seed27182818.txt:4,5` ; synthèse `G/SUMMARY.txt:1-5`.
- Le contact de la boîte d'explosion commence à K+17 (`G/g_hero780_seed12345679.txt:3`). La bombe est libre à K+54 (`:8`).
- Quatre cellules sont coupées : (28, 43), (27, 42), (27, 44), (29, 42) (`:10`). Les 179 cellules d'herbe de la carte sont surveillées.
- Le préréglage (756, 696) donne exactement les mêmes coupes, tirages et objets : `G/SUMMARY.txt:6,7`.
- **Le pas par image compte.** Sans lui, avec la graine 0x12345679, le butin devient deux objets : type 100 à (708, 680, 16) et type 115 à (660, 712, 16), avec 5 tirages à K+21 : `G/g_hero780_nopf_seed12345679.txt:5,11` ; `G/SUMMARY.txt:12`. La DLL doit faire le même pas par image.
- **Autres entités de la carte 14.** Les placements réels de la carte, créés avant la bombe (hors 10, 21, 22, 23, 24 que des programmes de carte activent plus tard) : mêmes coupes, mêmes tirages, même objet. `G/SUMMARY.txt:8-11` égal à `:1,2,6,7`.
  - [MESURÉ] Entre K et K+21 aucune autre entité ne tire.
  - Les tirages isolés par type sont : type d'index 199 (455 dans la DLL, 3 placements) avec 9 tirages au tick 2, puis aux ticks 108, 114, 194 (plus 120, 197, 207, 217 seuls). Les types 79 (dormants), 136, 144, 153, 30, 25, 254, 238, 252 ne tirent rien en 300 ticks : `R/out/others_draws_by_type.txt:1-20`.
  - Avec tous les placements, Alundra en (756, 696) : tirages aux ticks 2 (9), 108, 114, 128 (le Beannoïde 3 réveillé), 194 : `R/out/others_draws_all_placements.txt:2`. En (780, 696) : sans le tick 128 : `:4`.
  - Le Beannoïde 3 réveillé tire à 128, 238 et 266 : `R/out/others_draws_beannoid_awake_and_455.txt:2`. Endormi, il ne tire rien : `:4`.
  - Les 9 tirages du tick 2 précèdent K = 5. Un arc dont K+21 dépasse le tick ~100 d'après le chargement subirait, dans l'original, les tirages des types 455 ; la DLL n'y a pas d'IA native pour eux.
  - [FAIT] Les programmes de carte de la carte 14 (580 octets, 186 opcodes) ne contiennent aucun opcode qui tire (0x0C, 0x8C, direction de mode 4 ou 5) : `R/out/map14_random_opcode_scan.txt:3`.
- **Artefact du banc : l'identifiant d'effet.** L'effet des cases coupées vaut 2 avec le banc de K5 (`G/g_hero780_seed12345679.txt:4`), 5 quand le banc installe les cinq enregistrements de page (`G/g_hero780_others_seed12345679.txt:5`). Position, tick et nombre sont inchangés. Ne pas asserter l'identifiant, asserter les ticks, les positions et le compte.

## 5. Arc (4) : la roche de la carte 14, approche est (y = 408, regard à l'ouest)

### Ce que joue le harnais

- Le pad est celui de `c_k3_hero.py` : gauche tenu aux ticks 1 à 3, Rond au tick 4, Carré au tick 50.
- Le programme de la roche (C[14]) est joué par le harnais d'après le bytecode : `R/../h3e/out/map14_dump.txt:188-208`.
  - `0x8E` au tick P (début de secousse). Naissance de l'enfant à P+25. `0x5B` et `0x5E` à P+26. Un sondage `0x8D` par tick à partir de P+27.
  - Le moteur ne tourne pas l'interpréteur d'événements : `0x8E` n'a aucun effet sur les ticks.
- Sous ce programme, la physique (saut, atterrissage), la blessure, le recul, le ramassage et le soin sont ceux du binaire émulé. La DLL n'est pas exécutée.
- Le pas par image n'y change rien : `RK/SUMMARY.txt:13,14` égal à `:1,5`.

### Table T4.1 : départs de blessure (bombe au repos à (274, 408, 80) à K)

Position après l'appui de 3 ticks : départ − 6,09 px.

| Départ | Après l'appui | P (vu) | Blessure | Alundra libre (animation 0) | Source |
|---|---|---|---|---|---|
| 300 | 293,91 | K+21 | K+21, PV 10→5 | K+36 à x = 327,0 | `RK/SUMMARY.txt:1` ; `RK/rock_x300_nowalk.txt:2-4,10,26` |
| 304 | 297,91 | K+21 | K+21, PV 10→5 | K+36 à x = 331,0 | `RK/SUMMARY.txt:2` ; `rock_x304_nowalk.txt:2-4,10` |
| 308 | 301,91 | K+21 | K+25, PV 10→5 | K+40 à x = 335,0 | `RK/SUMMARY.txt:3` |
| 312 | 305,91 | K+21 | K+27, PV 10→5 | K+42 à x = 339,0 | `RK/SUMMARY.txt:4` |

- Les blessures à 300, 308 et 312 sont conformes à la critique (`R/../h3e-critic/out/c_k3_m14_west_facing_scan.txt:1,3,5`). 304 est mesuré pour la première fois.
- Alundra termine à départ + 27 px à l'est.
- **Recul d'Alundra, départ 300.** +3,00 px par tick aux ticks de blessure à K+24 (animation 49), puis 2,81, 2,62, 2,44, 2,25, 2,06, 1,88, 1,69, 1,50, 1,31, 1,12, 0,94, 0,47 (animation 28). Total +33,09 px (`RK/rock_x300_nowalk.txt:10-26`).

### Table T4.2 : départs sans blessure

| Départ | Après l'appui | Bombe à K | P (vu) | Ramassage en vol |
|---|---|---|---|---|
| 316 | 309,91 | (274,6562, 408, 80) | K+21 | son 52 à K+70, enfant en statut 4 à K+71, enfant à (300, 408, 102) |
| 324 | 317,91 | (282,6562, 408, 80) | K+25 | son 52 à K+76, enfant en statut 4 à K+77, enfant à (306, 408, 85,5) |

- Sources : `RK/SUMMARY.txt:5,6` ; `RK/rock_x316_nowalk.txt:4,8,25` ; `RK/rock_x324_nowalk.txt:4,8,25`.
- Alundra reste à 10 PV (rien à soigner). Avec 5 PV au départ le soin est visible : 5→7 à K+70 (départ 316) et K+76 (départ 324). `RK/rock_x316_hp5_nowalk.txt:4,8` ; `RK/rock_x324_hp5_nowalk.txt:4,8`.

### Table T4.3 : l'enfant (sprite 115, cœur moyen, objet 0x55)

Identique pour tous les départs de blessure. P = K+21 donne :

| Étape | Tick | Position (x, y, z px) | Source |
|---|---|---|---|
| Naissance (`0x8B`) | K+46 (P+25) | (228, 408, 144), statut 1, kind 0 | `RK/rock_x300_nowalk.txt:5` ; `R/out/rock_child_path_per_tick.txt:2` |
| `0x5B`, `0x5E` ; direction vers Alundra | K+47 (P+26), direction 24 (est) | (231, 408, 148) | `:6` ; `:3` |
| Sommet | K+54 et K+55 | (252 et 255, 408, 162) | `R/out/rock_child_path_per_tick.txt:9,10` |
| Au sol | K+73 (P+52) | **(309, 408, 80)** | `:28` ; `RK/rock_x300_nowalk.txt:7` |
| `0x8D` vrai | K+74 (P+53) | (309, 408, 80) | `RK/rock_x300_nowalk.txt:6` |

- La trajectoire gagne 3 px de x par tick, tout du long. Le saut dure 27 ticks en l'air car le sol est à 80 px, sous le bloc.
- Pour le départ 324 (P = K+25), les ticks se décalent de 4 : naissance K+50, `0x5B`/`0x5E` K+51 (`RK/rock_x324_nowalk.txt:5,6`).

### Table T4.4 : marche écrite pour ramasser le cœur (départs blessés)

Marche : gauche tenu aux ticks 320 à 326, soit K+74 à K+80, c'est-à-dire sept ticks à partir du premier tick où `0x8D` est vrai.

| Départ | Soin 5→7 | Enfant statut 4 | Source |
|---|---|---|---|
| 300 | K+76 | K+77 | `RK/SUMMARY.txt:7` ; `rock_x300_walk_K74_K80.txt:4,7,8` |
| 304 | K+77 | K+78 | `RK/SUMMARY.txt:8` ; `rock_x304_walk_K74_K80.txt:4,8` |
| 308 | K+79 | K+80 | `RK/SUMMARY.txt:9` ; `rock_x308_walk_K74_K80.txt:4,8` |
| 312 | K+81 | K+82 | `RK/SUMMARY.txt:10` ; `rock_x312_walk_K74_K80.txt:4,8` |

- Gain : **+2 PV** (5→7). Le sondage `0x8D` n'aboutit pas pour 316 et 324, car l'enfant est ramassé avant.
- Sans marche, aucun ramassage pour 300 à 312 (Alundra est à 18 à 30 px de l'enfant au sol) : `RK/SUMMARY.txt:1-4`.
- `HeroHeals.MediumHeart` est en cours de modification par E20.h1 (`git status` : `M Alundra/Hero/HeroHeals.cs`). Relire la valeur au HEAD de départ.

### Découverte : le buisson (12, 24) est coupé par la même bombe

- La bombe coupe la cellule (12, 24) à K+21 pour 316 et 324, à K+25 pour 300 à 312. C'est le son 31 de ces ticks. `R/out/rock_births_and_cuts.txt:1-6`.
- Avec les graines 0x12345678, 0x12345679 et 0xDEADBEEF, posées à K avec le pas par image, aucun objet ne naît de cette coupe. Les ramassages restent aux mêmes ticks. `R/out/rock_births_and_cuts.txt:7-21`.
- [FAIT] Le tirage de la coupe suit le code 0xFF : 87,5 % rien, 12,5 % un objet, dont 1,6 % un cœur moyen (0x55).
  - Calculé par `lootmodel.py` depuis la table du binaire.
  - Un état du générateur différent dans l'arc de la DLL peut donc faire naître un objet près d'Alundra.
  - Il faut poser la graine à K (comme l'herbe) pour que l'arc soit déterministe.

## 6. Arc (5) : le couvercle 243

- **Programmes.** [FAIT] B[6] à l'octet 428 lit le drapeau 1786 (250 + 6·256). S'il est levé, il saute ; sinon il active l'entité 24. `R/../h3e/out/map14_dump.txt:157-160`.
  - C[2] décale l'entité de (−4, −4) : `:175-176`.
  - D[1] est `0x87 [135, 128, 3]`, puis lève 1786 et pose le statut 3 : `:209-214`.
  - Aucun arc ne lève 1786, donc le couvercle est actif dans tous.
- **Position.** (476, 180), z 80 après C[2].
- **Terrain.** Il est adossé à un mur : la rangée 10 a pour hauteur 18, soit 288 px (`R/out/cells_around_record1_and_lid.txt`, dernière section). Une bombe posée sur sa rangée est soulevée sur ce mur.
- **Mesure en arcs.** Le couvercle (statut 2) est présent dans les arcs Beannoïde (nord et ouest), herbe (deux cas) et roche (300, 308, 312, 316, 324). Son pointeur de contact n'est jamais non nul : `R/out/lid_arcs_A.txt:1-9`.
  - Témoin : une bombe 10 px au sud du couvercle le touche au tick 21, donc K+17 : `:10`.
- **Zone du couvercle.** Bombe sur la rangée y = 190 : touché pour dx de −34 à +41. Bombe à dx = 0 : touché pour dy de +3 à +23 (au sud). `R/out/lid_zone_A.txt:1,3`.
- **Distances.** Bombe du Beannoïde : (+64, +372) ; herbe : (+208, +516) ; roche : (−202, +228) et (−193,34, +228) : `R/out/lid_arcs_A.txt:11-14`. Toutes hors zone.
- **Conséquence.** Avec `BombLidAi.Register` retiré, les arcs (1), (3), (4) restent verts. Le couvercle est vivant mais jamais touché.

## 7. Conséquences pour le brouillon (ce que les mesures imposent)

1. **(b1), (b2), (g1), (g2).** Naissance de la bombe : posée par l'interface au pixel, mèche 2 (Beannoïde) ou statut forcé à K = 5 (herbe).
   - Écrire la position exacte d'Alundra : (540, 472) ou un autre côté de T1.3 ; (780, 696) pour l'herbe.
   - L'exception à D-H3E-5 est qu'aucune manette n'intervient.
2. **Type du butin de (b1).** Le conditionner au contenu de la création : type 101 pour l'enregistrement 1 dans ArcRun, avec le son 84. Une sonde peut lire `ContentsItemId` de l'enregistrement 1 avant l'explosion.
3. **Départs de (h1) et (s1).** Prendre 300, 304, 308 ou 312 pour (h1) ; 316 ou 324 pour (s1). Écrire la marche de T4.4 pour (h1).
4. **Mutations (bloquant 4).**
   - Direction de `HitReaction` : mutée vers la bombe, le recul passe de +y à +x dans la géométrie « bombe à 20 px à l'ouest » (§ 2).
   - Réponse 0x40 lue 0x80 : [FAIT, DLL] `Damage.cs` laisse la vie inchangée pour les types 0x80 et 0xC0. Le Beannoïde survivrait, donc (b1) rougit.
   - `LootDrop.SpawnRandomLoot` neutralisé : [FAIT, binaire] il n'a qu'un appelant, la coupe de case (`binary_callers_loot.txt:4`). Le butin de (b1) passe par `SpawnContents` et reste vert. (g1) et (g2) rougissent par leurs tirages et la coupe de (h1) et (s1) aussi.
5. **Bord nord à ne pas écrire** au pixel (540, 552) (marche de terrain).
6. **Pas par image obligatoire** pour l'herbe (sinon deux objets au lieu d'un).

## 8. Ce qui n'a pas pu être mesuré

- **Chargeur de carte.** L'oracle ne le fait pas tourner. Le contenu de l'enregistrement 1 est rejoué par la suite des sept créations, et la DLL le confirme par son test.
- **Interpréteur d'événements.** Absent du banc. B[6], C[2] et C[14] sont joués à la main d'après le bytecode.
- **Chaîne `ParentEntity`.** Le code de recherche 137 n'existe pas dans l'oracle. Il revient aux sondes de la DLL.
- **Lancer de la bombe** pour les arcs (1) et (3). Non mesuré : tous les relevés utilisent une bombe posée.
- **Identifiant d'effet** de la coupe : dépend du banc, non assertable.
- **Sens des identifiants de sons.** Seuls 65, 64 et 84 sont nommés par le brouillon ; les autres sont rapportés bruts (23, 31, 46, 52, 211).
- **Version DLL.** Rien n'a été lancé côté DLL. Les « égalités DLL » sont à prouver par les sondes de T0.

## 9. Chemins

- Dossier de travail : `R` (préfixe en tête de rapport).
- Sorties : `R/out/`, avec les manifestes `R/out/MANIFEST.md5` et `R/SHA1SUMS_my_scripts.txt`.
- Rejeu : `R/run_all.sh`.
- Scripts : `R/bench/` (`r2lib.py`, `r2_bean.py`, `r2_grass.py`, `r2_rock.py`, `r2_lid.py`, `r2_lid_zone.py`, `r2_lid_arcs.py`, `r2_others.py`, `lootmodel.py`, `lootcheck.py`, `loot_sequence.py`, `drive_bean.py`, `drive_bean_alt.py`, `drive_grass.py`, `drive_rock.py`, `scan_bean_tiers.py`, `r2_rock_births.py`, `rock_child_path.py`, `check_uninit*.py`, `drive_final_uninit.py`).
- Lectures DLL à 1d3b049f : `R/head/` (`BeannoideAi.cs:73,133`, `EnemyHelpers.cs:240`, `Damage.cs`, `EventProgramRunner.cs`), et par `git show` : `Alundra/Maps/WorldProxy.cs:3381,3562-3571`, `Alundra/Rng/GameRandom.cs:26`, `Alundra.Tests/Support/ArcRun.cs:231,365`, `Alundra.Tests/Arcs/BeannoideLootArcTests.cs:28`.