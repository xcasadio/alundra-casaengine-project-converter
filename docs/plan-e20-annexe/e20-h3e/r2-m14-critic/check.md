# Critique frais du rapport h3e-r2-m14 : mesures de l'oracle sur la carte 14

Aucun fichier n'a été écrit dans le dépôt. Python tourne en `-B`. La DLL n'a été lue qu'en `git show 1d3b049f:…` ou dans `head/`. Aucun `dotnet` n'a été lancé. Le SHA-1 de `ALUN_CD.EXE` et le MD5 de `map_14.json` (`16c37fba…`) sont revérifiés.

Notations : [FAIT] = lu dans le binaire, la carte ou le code ; [MESURÉ] = sortie de l'oracle ; [INFÉRENCE] = déduit.

Préfixe de chemin : `C` = `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m14-critic`.
- `R` = le dossier du rapport (`…/t2-next/h3e-r2-m14`).
- `C/out/` = mes sorties.
- `C/mine/` = mes scripts ; leurs SHA-1 sont dans `C/SHA1SUMS_mine.txt`.
- `C/out/MANIFEST.md5` = le manifeste de mes sorties.
- Mon désassembleur et mon chercheur d'appelants sont `C/mine/cdis.py` et `C/mine/callers.py`, écrits sans reprendre le banc du rapport.

## 0. Verdict global

- **Toutes les valeurs du rapport se rejouent à l'octet.** Les citations d'`out` sont exactes, sauf quatre numéros de ligne (§4).
- **Trois valeurs ou recommandations sont fausses ou trop optimistes**, et le plan les recopierait :
  - le « +2 PV » du cœur moyen ;
  - le choix des départs 304 et 312, trop près d'un bord de palier ou sans marge de marche ;
  - la conclusion « sans marche, pas de ramassage », qui repose sur une hauteur de naissance de l'enfant jamais mesurée dans le rapport.
- **Cinq trous**, dont un important : la hauteur du bloc au tick 0x8B. Je l'ai mesurée (§5).
- J'ajoute des mesures sur la marge des départs, l'enveloppe de ramassage, la marche, le soin selon PV max, les bords fractionnaires et le bloc (§6).

## 1. Rejeu

**Méthode.** Mes scripts `C/run_critic.sh` et `C/run_loot.sh` rejouent tout à partir de `C/bench/`, copie du banc, deux fois (A, B), avec les mêmes noms que `R/out/`.

**Résultat.**
- A est identique à B pour tous les relevés (`diff -rq` ou `cmp`) :
  - `bean`, `grass`, `rock`, `bean_alt` ;
  - `bean_tiers`, `lid_arcs`, `lid_zone` ;
  - `loot_create`, `loot_death`, `loot_indep`, `loot_sequence`, `loot_table_model` ;
  - `bean_main_dllcontent`, `rock_births_and_cuts`, `rock_child_path_per_tick` ;
  - `others_dormancy_by_hero`, `others_draws_all_placements`, `others_draws_by_type`, `uninit_reads_check`.
- A est aussi identique aux sorties du rapport : `R/out/bean_A`, `grass_A`, `rock_A`, `bean_alt_A`, `loot_*_A`, `uninit_final_A`, etc.
- Rejoués avec le même résultat : K4 (`C/out/k4_replay_A.txt`), `c_k3_hero` à 300 et 324, les deux témoins `bean_bomb_west20` et `bean_bomb_south16`.
- `md5sum -c R/out/MANIFEST.md5` : 372 sur 372 OK.
- `sha1sum -c R/SHA1SUMS_my_scripts.txt`, lancé depuis `bench/` : tout OK.

**Défauts de livraison** (aucun ne change un chiffre) :
- `R/run_all.sh` ne produit pas la disposition de `R/out/` : il écrit `$OUT/grass`, alors que `out/` contient `grass_A`. `drive_final_uninit.py` lit pourtant `../out/grass_A` et `../out/rock_A`.
- Avec un `OUT` relatif, les redirections après `cd bench` échouent.
- `lootmodel.py` importe `../h3critic/run/exelib.py`. Si on ne copie que `bench/`, c'est un `ModuleNotFoundError`.
- Une dizaine de sorties n'ont aucune commande dans `run_all.sh` :
  - `bean_bomb_west20` et `bean_bomb_south16`, qui se refont par `r2_bean.py … --quiet` ;
  - `loot_dll_stream_prediction`, `map14_*`, `binary_callers_loot`, `dis_*` ;
  - `uninit_reads_per_site` et `uninit_reads_perturbation`.
- `cells_around_record1_and_lid.txt` n'est pas dans `MANIFEST.md5` : 373 fichiers pour 372 lignes. Je l'ai regénéré depuis `map_14.json` (`C/out/c_cells_regen.txt`) : mêmes lignes de données, seul l'en-tête diffère.

## 2. Vérifications indépendantes

**Rectangle de `0x95`.** [FAIT] J'ai relu `0x800407C0..0x800409A4` (`C/mine/cdis.py`). Origine = (op1·24, op2·16, op3·16) px ; tailles X et Y = (op4·24, op5·16), la taille Z étant celle de X ; masque = op7 | op8<<8 ; nibble de type = `table[op9]` ; op6 est inutilisé.
- Pour `[8, 24, 5, 3, 3, 2, 8, 8, 3]` : origine (192, 384, 80), taille 72 × 48, masque 0x0808.
- Repos de la bombe : 274,0 et 274,66 (dx = 46 et 46,66, zone K+20) donnent P = K+21. 282,66 (dx = 54,66, zone K+24) donne P = K+25. Cela recoupe les rectangles imbriqués de `ret-h3e-critic.md §3.2`.
- [MESURÉ] Borne haute : à partir du départ 330, `0x95` ne passe jamais à 1 (bombe à 288,66, dx = 60,66 ≥ 60). Voir `C/out/c_rock_scan_324_333.txt:7-10`.

**Rayon de réveil.** [FAIT] Le binaire est le handler dormant `0x80066154`, atteint par la table `0x80027014[2]`. Il fait `rel0 < 4 && rel1 < 4` → animation 4, avec `rel = |Δ(+0x120, +0x124)|` via `0x8007FE20`. La DLL (`BeannoideAi.cs:73`) fait la même chose. Les relevés réveillent à 3 tuiles et laissent dormir à 4 (`B/SUMMARY.txt:47-52`).
- La marge est de 1 tuile sur les côtés N, S, E et O (|d| = 5).
- Le côté NO est exactement à la limite : le Beannoïde 6, en tuile (13, 30), est à |dx| = 4 de (420, 472). Il reste dormant, mais sans aucune marge.

**Point de décision du butin.** [FAIT]
- `0x80032A40` n'a qu'un appelant, `0x80039F38`.
- La mort passe par `0x8003A59C`, qui appelle `0x80032B90` : celle-ci ne lit que +0x3C.
- Le veto `0x80032A00` ne vise que les objets 0x26, 0x51 et 0x52.
- Le tirage de la herbe coupée est `0x80032C7C`, appelée par `0x8003A988` seule, avec a0 = 0xFF, puis le son 0x1F (31).
- Les objets ont une vie de 600 ticks (table `0x800C5F7C + 8·item + 4`).
- Avec ma propre implémentation du modèle, écrite depuis les octets du binaire (rangée 0xFC : `00×11 F6 F6 FD FE FE`), la suite des enregistrements 0 à 6 depuis `0xB017C93D` donne : aucun, 0x47 (2 tirages), aucun ×4, 0x47. Cela égale `R/out/loot_sequence_A.txt` et le test existant de la DLL (`BeannoideLootArcTests.cs`, `Item = 0x47`).

**Ordre de chargement.** [FAIT] La boucle `0x8003B2F0..0x8003B354` appelle `0x8003A1B8(0, s0, 0)` pour les enregistrements 0, 1, 2, …, avec un pas de 0x14 octets, et s'arrête au premier mot nul.
- `SpawnEntity` saute l'enregistrement si `(SpriteDirection & 0x40) == 0` et que `notCheckSpawnZone == 0` (`0x8003A260..0x8003A274`). Les enregistrements créés au chargement sont donc {0-9, 11-14, 16-20}.
- [MESURÉ] Recensement des tirages à la création (`C/out/c_create_census_A.txt`) : seuls les Beannoïdes 0 à 6, le bloc 14 et l'enregistrement 17 tirent. Seul l'enregistrement 0 précède donc l'enregistrement 1.

**Pas par image.** [FAIT] `0x8002BD0C` fait `s ← s·0x7D2B89DD + 0xE06A02E7` une fois. La DLL a `GameRandom.AdvanceFrame` (`WorldProxy.cs:3104`).

**Verrou de ramassage.** [FAIT] `0x80045004` vaut `(mot@0x80152F08 & 4) != 0`, et `0x8004501C` y range 0. La valeur « jeu ordinaire » est donc 0. Le « bit 2 » du §0 du rapport est la valeur de masque 4 du §1 : il manque une seule formulation.

**Cartes.** Mes tables regénérées confirment :
- les cases (22, 32) et (23, 32) de hauteur 4 ;
- les 179 cases d'herbe ;
- les cases d'herbe (13..15, 25) sous Alundra dans l'approche de la roche. Elles ne sont pas coupées.

## 3. Verdict par tableau

| Tableau | Verdict |
|---|---|
| T1.1 chronologie K+n | CONFIRMÉ |
| T1.2 recul par tick | CONFIRMÉ |
| T1.3 cinq côtés (positions du butin comprises) | CONFIRMÉ |
| T1.4 bords de zone | CONFIRMÉ (+ bords fractionnaires, §6) |
| T1.5 anneaux | CONFIRMÉ |
| T1.6 variantes | CONFIRMÉ |
| Réveil et autres Beannoïdes | CONFIRMÉ (NO sans marge) |
| Arc 2, décision du butin et enregistrement 1 = 0x47 / type 101 | CONFIRMÉ |
| T3.1 herbe, graines et chronologie | CONFIRMÉ |
| Herbe sans pas par image (100 et 115) | CONFIRMÉ |
| Herbe, marge de blessure | CONFIRMÉ |
| Herbe, autres entités | CONFIRMÉ, mais la liste d'exclusion oublie l'enregistrement 15 |
| T4.1 départs de blessure | valeurs CONFIRMÉES, recommandation CORRIGÉE (§4.3) |
| T4.2 départs 316 et 324 | CONFIRMÉ (marge faible à 316, §4.3) |
| T4.3 enfant | valeurs CONFIRMÉES, 2 citations CORRIGÉES, hauteur de naissance non mesurée → mesurée en §5 |
| T4.4 marche | valeurs CONFIRMÉES, « +2 PV » CORRIGÉ, marge CORRIGÉE |
| Buisson (12, 24) | CONFIRMÉ |
| Couvercle | CONFIRMÉ |
| Lectures non initialisées et initialisation « jeu ordinaire » | CONFIRMÉ |
| Écarts « Conséquences pour le brouillon » §7 | voir §4 |
| Lancer, interpréteur d'événements, chargeur de carte, `ParentEntity`, identifiants d'effet | NON VÉRIFIABLE sur l'oracle (déjà dit par le rapport) |

## 4. Corrections

**4.1 « Le cœur moyen rend +2 PV » (T4.4, §0.4, §7).** Le gain vaut `max(1, PVmax/4)`, et le monde de l'oracle a PVmax = 10.
- [MESURÉ] PV max 4 → +1 ; 8 à 11 → +2 ; 12 → +3 ; 16 → +4 ; 20 → +5 ; 24 → +6 ; 40 → +10 (`C/out/c_heal_hpmax_A.txt:1-9`).
- [FAIT] La DLL a la même formule (`HeroHeals.cs`, `MediumHeart`).
- Le plan doit écrire le gain comme `max(1, PVmax/4)`, ou fixer PVmax du préréglage.

**4.2 Citations d'`out`.**
- T4.3 « Sommet K+54 et K+55 » : c'est `rock_child_path_per_tick.txt:10,11`, et non `:9,10`.
- T4.3 « Au sol K+73 » : c'est `:29`, et non `:28`.
- La ligne imprimée « Beannoid position at the status 4 = recoil end (…552…) » de `loot_death_A.txt` est la position de départ. L'objet, lui, naît bien en (540, 569).

**4.3 Départs de (h1) et (s1).** Les paliers sont les suivants.

| Départ | Blessure | Source |
|---|---|---|
| ≤ 298 | K+18 | `c_rock_scan_296_299.txt:1-3` |
| 299 à 304 | K+21 | `c_rock_scan_296_299.txt:4`, `c_rock_scan_301_303.txt`, `RK/SUMMARY.txt:2` |
| 305 à 311 | K+25 | `c_rock_scan_305_307.txt`, `c_rock_scan_309_311.txt`, `RK/SUMMARY.txt:3` |
| 312 à 314 | K+27 | `RK/SUMMARY.txt:4`, `c_rock_scan_313_315.txt:1-2` |
| ≥ 315 | aucune | `c_rock_scan_313_315.txt:3`, `RK/SUMMARY.txt:5` |

- Pour (h1), 304 est le dernier pixel de son palier (305 change le tick) et 312 le premier du suivant.
- Le soin demande une marche minimale : 2 ticks pour 300, 3 pour 304, 5 pour 308 et 6 pour 312. Avec les 7 ticks écrits, les ticks de marge sont 5, 4, 2 et 1 (`C/out/c_walkmargin_300.txt`, `_304`, `_308`, `_312`).
- **Recommandation** : 301 ou 302 (milieu du palier K+21, 5 ticks de marge), ou marcher jusqu'au ramassage.
- Pour (s1) :
  - 316 est à 1 px de 315 (non blessé) et à 2 px de 314 (blessé).
  - Le P = K+21 couvre 315 à 319, d'où 317 ou 318 au milieu.
  - Le palier P = K+25 couvre 320 à 328 : 320-322 ramassés en vol à K+76, 323-325 à K+77 (324 est donc au milieu d'un palier, bonne marge), 326-328 au sol à K+78.
  - 329 donne P = K+27, ramassé à K+81.
  - Voir `C/out/c_rock_scan_317_319.txt`, `c_rock_scan_320_323.txt`, `c_rock_scan_324_333.txt:1-6`.
- La marche écrite en ticks absolus (320 à 326) ne vaut que si le moment d'arrivée de l'enfant ne bouge pas. La vitesse de marche de l'oracle est de 1,83, 3,05, puis environ 2,44 px par tick (`c_walkmargin_312.txt`).

**4.4 « Sans marche, aucun ramassage pour 300 à 312 » (T4.4).** Cette phrase suppose deux choses.
- La boîte de ramassage est |dx| ≤ 15 (voir §6) : 18 px de distance donne donc 3 px de marge seulement.
- L'enfant naît à z = 144. La hauteur de naissance a été écrite par le harnais (`BLOCK = 9<<20`). Je la mesure en §5.
- Avec une naissance à 152 ou 160, le départ 300 ramasse sans marcher (`C/out/c_blockz_A.txt:3-4`).
- Les départs 296 et 297 ramassent déjà sans marcher (`c_rock_scan_296_299.txt:1-2`).

**4.5 Liste d'exclusion de `--others`.** [FAIT] L'enregistrement 15 (SpriteDirection 129, bit 0x40 absent) n'est pas créé au chargement. Le rapport l'inclut, au contraire des enregistrements 10, 21, 22, 23 et 24. Sans effet mesuré : type 144, à (948, 840), sans tirage.

**4.6 Formulation de la mutation « direction vers la bombe ».** La formule mutée est `soi − bombe`. C'est une direction à l'opposé de la bombe, soit +x quand la bombe est à l'ouest (`bean_bomb_west20_heroN.txt`). Ce n'est pas « vers la bombe ». Le plan doit l'écrire en formule.

## 5. Trous

**5.1 Hauteur de naissance de l'enfant (important).**
- [FAIT] `0x8004033C` copie le `+0x11C` courant de l'entité trouvée, plus les décalages (`0x800403F4..0x80040414`).
- Le harnais écrit 144 px (`BLOCK = 9<<20`), sans l'avoir mesuré.
- [MESURÉ] Le bloc de l'enregistrement 14 (sprite 25, z d'enregistrement 160) reste à 160 sans drapeau de gravité (`C/out/c_block_settle_A.txt:2-3`).
- [FAIT] `C[14]` pose le drapeau 0x0100 à chaque tick (`0x62 [128, 0, 1]`). C'est le drapeau Gravity de la DLL (`EntityFlags.cs`).
- [MESURÉ] Avec ce drapeau, le bloc descend de 160 à 144,0 en 8 ticks (`C/out/c_block_settle_grav_A.txt:9`, `:10`). La valeur 144 du rapport est donc bonne.
- La sensibilité est forte :

| z de naissance | Atterrissage (départ 300) | Ramassage (départ 300, sans marche) |
|---|---|---|
| 144 ou 145 | K+73, x = 309 | aucun |
| 152 | K+74, x = 312 | à K+76 |
| 160 | K+75, x = 315 | à K+76 |

  Source : `c_blockz_A.txt:1-4`. Pour 316 le ramassage en vol passe de K+71 à K+73 ; pour 324 il reste K+77 (`:5-12`).
- Le plan doit sonder en DLL le `PosZ` du bloc au moment de `0x8B` (attendu 144,0, tolérance < 8 px).

**5.2 Le bloc réagit-il à la bombe ?** [MESURÉ] Non : statut 2, PV 1, pointeur de contact 0, aucun tirage (`C/out/c_block_blast_A.txt:3` et `:9`).

**5.3 Le buisson (12, 24) sans graine posée.**
- [MESURÉ] Avec le générateur du monde, une bombe à 274,66 (K+21) tire 2 fois et joue le son 84, donc un objet naît (`c_block_blast_A.txt:9`). Avec 274,0 (K+25), un seul tirage et pas d'objet (`:4`).
- Cela confirme l'avertissement du rapport : poser la graine à K.
- [INFÉRENCE] L'objet apparaîtrait au centre de la case (300, 392), soit dy = −16 par rapport à Alundra. C'est hors de la boîte de ramassage (§6).

**5.4 Autres entités en herbe.** [MESURÉ] Observateur de toutes les entités, placements réels créés, Alundra en 780 ou en 756 : seuls la bombe et l'objet changent de K à K+45 (`C/out/c_grass_watch_A.txt`). Le Beannoïde 3 réveillé reste en animation 4 pendant toute la fenêtre.

**5.5 Couverture du recensement.** Les créations au chargement (enregistrements 10, 15, 21 à 24 exclus) ne sont pas simulées par l'oracle comme un chargement, et l'ordre de chargement n'est que lu (§2).

## 6. Mesures ajoutées

| Quoi | Résultat | Fichier |
|---|---|---|
| Enveloppe de ramassage du cœur moyen, terrain plat, Alundra immobile | dx de −15 à +16, dy de −10 à +11, dz indifférent de −32 à +48 | `C/out/c_pickup_flat_A.txt:10` (dx −15), `:41` (dx +16), `:42` (dx +17 non), `:64` (dy −10), `:85` (dy +11), `:86` (dy +12 non) |
| Même mesure sur le replat de la roche (z = 80) | dx −15 ramassé, dx −16 non | `C/out/c_pickup_A.txt:16-17` |
| Bords du Beannoïde à positions fractionnaires | touché ssi \|dx\| < 34 et \|dy\| < 23 sur la différence réelle (33,9375 touché, 34,0 non) | `C/out/c_bean_frac_A.txt:1-16` |
| Départs 296 à 333 | tableau §4.3 | `C/out/c_rock_scan_*.txt` |
| Marche minimale par départ | 2, 3, 5 et 6 ticks | `C/out/c_walkmargin_*.txt` |
| Soin selon PV max | `max(1, PVmax/4)` | `C/out/c_heal_hpmax_A.txt` |
| Sensibilité à la hauteur de naissance de l'enfant | §5.1 | `C/out/c_blockz_A.txt`, `c_block_settle*.txt` |

Chaque mesure ajoutée a été produite deux fois (A et B) et comparée octet pour octet : identique. Les mesures de roche ont été revérifiées avec l'initialisation « jeu ordinaire » : 0 site non initialisé (`mine/c_uninit_check.py`).

## 7. Non vérifiable

- Tout ce qui est « égalité DLL » : aucune DLL n'a été exécutée.
- Le comportement du chargeur de carte réel, l'interpréteur d'événements, la chaîne `ParentEntity` et l'identifiant d'effet de la coupe.
- La position exacte de l'objet issu du buisson (12, 24), seulement inférée.

## 8. Chemins

- Dossier critique : `C`.
- Mes scripts : `C/mine/`, `C/run_critic.sh`, `C/run_loot.sh`.
- Mes manifestes : `C/SHA1SUMS_mine.txt`, `C/out/MANIFEST.md5`.
- Mes sorties : `C/out/`.
- Rejeu : `bash C/run_critic.sh A`.