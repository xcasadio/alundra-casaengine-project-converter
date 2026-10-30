# Rapport h3e-r2-m10 : carte 10, une clé intégrée par départ

Étiquettes : [FAIT] lu dans le binaire, [MESURÉ] sorti de l'oracle, [INFÉRENCE] déduit. Je n'ai rien écrit dans le dépôt, rien construit, aucun `dotnet`.

Les chemins relatifs partent de la racine `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10/` (notée `R/`).

**Conventions de lecture**
- Un tick t est une trame du binaire : t = 1 est la première trame après la pose d'Alundra. Chaque trame passe d'abord les événements de carte, puis les 8 passes du tick. [FAIT] `0x8002E100 jal 0x8003C67C`, puis `0x8002E108 jal 0x8003B388`.
- K est le tick où la bombe passe au statut 3. Il vaut 246 dans toutes les clés.
- « vu » est le tick où l'instruction `0x95` du programme de la roche renvoie 1. Elle est exécutée dans le programme lui-même (tableau 1).
- Le départ (x, y) est la position debout au tick 0. L'appui de 3 ticks déplace Alundra de +6,09375 px vers l'est, ou de −4,06 px vers le nord. Les trois positions successives sont 157,22 / 159,66 / 162,09 pour le départ 156 (`keys/A/dep_east_156.tsv:3-5`). Pour le départ nord 492 : y = 491,19 / 489,56 / 487,94 (`dep_north_492.tsv:3-5`).
- Alundra reste à z = 0,00 dans toutes les clés. Animations vues : 1 marche, 5 bombe en main, 9 lancer, 16 épée, 49 puis 28 blessure, 0 repos.

## 0. Réponses courtes

1. **Les clés sont intégrées** : un exécutable de rejeu par départ. La roche est une vraie entité, créée par le vrai `0x8003A1B8`. Son programme C[75] est lu par le vrai exécuteur `0x8004205C`. L'enfant naît par le vrai `0x8B`. `0x5B`, `0x5E`, `0x8D` et `0x59` sont les vrais gestionnaires. Le ramassage est réel et l'argent est lu dans les stats. Les 22 programmes d'événements de la carte tournent aussi (§1).
2. **Toute ouverture sans blessure et sans marche est ramassée en vol** : départs 156, 161, 163, nord 492 et 498. Pour 153, l'enfant est ramassé au tick où il touche le sol. Une ouverture avec blessure laisse l'enfant au sol, non ramassé.
3. Pour « ouverture indemne, enfant non ramassé » (r2), il faut une marche d'éloignement écrite. Je l'ai mesurée : voir §5.
4. **Le départ 156 immobile (sans l'appui) n'ouvre rien** : la bombe tombe en 191,25 (§4).
5. Les classes de blessure et d'ouverture sont toutes mesurées (§4). Les rebonds commencent à 189 et non 190.
6. (a) épée, (b) rechargement, (c) don : §6.
7. Déterminisme et lectures non initialisées : §1.

## 1. Le banc et ses règles de composition

**Réel**
- **Dispatch** : MovePlayer, la bombe C62, les 8 passes d'entités.
- **Roche** : l'exécuteur `0x8004205C` avec son démarrage `0x80041EE4`. Les opcodes réels sont `0x2B`, `0x62`, `0x95`, `0x4B`, `0x8E`, `0x37`, `0x8F`, `0x8B`, Break, `0x5B`, `0x5E`, `0x8D`, `0x59`.
- **Enfant et ramassage** : `0x8003A1B8` (naissance de l'enfant par `0x8B`, le parent est `self`, champ `+0x0C`), le ramassage natif du sprite 100 et l'ajout d'argent `0x8004DFD8`.
- **Événements de carte** : l'initialisation `0x8003C510`, la passe `0x8003C67C`, les tests de drapeaux `0x8003DDDC` et `0x8003DE6C`, et le `0x82` (`0x8003FE7C`, `0x80034108`, `0x80033EC8`).

**Écrit par le harnais** (`bench/m10lib.py`, documenté dans le fichier)
- **Cases** : le champ de cases de la carte, comme `k_rock_throw.py`.
- **Page de carte `0x80126E70`** : la table des 128 enregistrements (20 octets chacun), les octets de code, les tables A à F et les 64 événements. Tout est copié du JSON de la carte, octet pour octet.
- **Sprites** : les enregistrements de sprites globaux 1, 2, 25, 100 et 247 (`bank.install`) et ceux de la carte (22 sprites, dans les trous libres de la RAM de l'oracle).
- **Drapeaux** : les mots de drapeaux à zéro, sauf G215 et G712 levés (configuration d'arc de D-H3E-3).
- **Pad** : la position d'Alundra et le pad.

Mapping des données du binaire :
- Octets d'un enregistrement : `+4` actif, `+5` direction/drapeaux, `+6` sprite, `+7/+8/+9` XPos/YPos/Height, `+0xA..+0xF` index A..F. [FAIT] `0x8004201C` copie `+0xA..+0xF` dans `+0x4C` de l'entité, en octets signés.
- Banque de la page : un octet d'index avec le bit `0x80` pris dans la page de carte `0x80126E70` (sinon la page globale `0x80126EC0`). Avec la valeur 203 = 128+75, la roche lit donc C[75]. [FAIT] `0x80041EE4`.
- Drapeaux : un id f de 16 bits avec le bit 15 à 0 est dans la banque `0x801EB344`, mot (f>>5), bit f&31. [FAIT] `0x8003DDDC`.

**Trois mots de BSS** lus avant toute écriture, que j'ai mis à zéro (`m10lib.BSS_ZERO_M10`) :
- `0x80152F08` : état du menu. Le pickup `0x8007C174` appelle `0x80045004`, qui teste le bit 2. `0x8004502C` écrit 0 à la fermeture. 0 veut dire « pas de menu ».
- `0x801EBB40` : 0x100 octets, tampon de formatage du message de gain. Son contenu ne change aucun tick.
- `0x801ECA3C` : mot de la banque 1, atteint par `SetFlag` avec l'id −1. Le pickup écrit −1 dans `+0x280` pour un enregistrement sans drapeau.

Avec ces trois mots, **toutes les clés donnent « uninitialised reads: 0 »** (`grep` sur `keys/*/*.txt`). Une première version de mon banc zéroait par erreur la table d'équilibrage (`0x80143DF8`). Je l'ai vu parce que la bombe perdait son attaque, et corrigé.

**Déterminisme**
- `run_all.sh` exécuté deux fois : `keys/A` et `keys/B`, 82 fichiers, `MANIFEST.md5` identique, `cmp` identique fichier par fichier.
- `run_scan.sh` deux fois : `keys/scanA` et `keys/scanB`, 89 fichiers, identiques.
- `run_nopress.sh` deux fois : `keys/nopressA` et `keys/nopressB`, 22 fichiers, identiques. `m10_block.py` deux fois : `keys/extraA` et `keys/extraB`, `cmp` identique.
- Les clés ne dépendent pas de la présence des 22 événements : les tables par tick de `dep_off_east_156`, `off_east_164`, `off_north_468`, `off_north_492` et `off_reb_198` sont identiques à celles avec événements et drapeaux (`tail -n +2` puis `cmp`).
- **Accord avec les clés séparées de la critique** (`h3e-critic/out/c_k3_hero_scan.txt` et `c_k3_north_scan.txt`) : 20 départs communs, 0 écart sur le repos de la bombe, le tick « vu » et le tick de blessure (`keys/compare_critic_scan.txt`).

## 2. Faits lus dans le binaire pendant le travail [FAIT]

- **Ordre de la trame** : événements de carte, puis tick (`0x8002E100`, `0x8002E108`). Le 0x82 du don a donc lieu à la trame 1, avant les passes du tick 1.
- **Programme de la roche, comportement mesuré**
  - La roche naît en statut 1 à la trame 1.
  - Le Break initial est consommé à la trame 2.
  - À la trame 3, `0x2B`, `0x62` (pose `Gravity`, drapeaux `0x6080` puis `0x6180`), `0x95` puis `0x4B` s'exécutent. Ces quatre opcodes se répètent à chaque tick jusqu'à l'ouverture.
  - Le bloc tombe de z = 160 à z = 64,00 et se pose à la trame 22 (`keys/extraA/block_first_ticks.txt:3-24`).
  - Le programme **vérifie donc à chaque tick** à partir de la trame 3 : un « vu » est le tick qui suit la boîte mémorisée.
- **Fin du programme** : après `0x59`, le programme reste sur `0xFF` (pc 6464) et ne redémarre pas sans rechargement (`reload_noreload.txt`). Si l'enfant disparaît avant que `0x8D` passe, la recherche 137 ne trouve plus personne : `0x8D` boucle indéfiniment (pc 6456) et la roche ne se rouvre pas non plus.
- **Balancement caméra** : `0x8E` écrit 1 dans `0x800E4338`, avec les paramètres 12, 12, 6, 2. `0x8F` écrit 0. Dans toutes les ouvertures, le mot est à 1 du tick vu au tick `0x8F` moins 1 (25 ticks), puis remis à 0 au tick de `0x8F`. Exemple : `dep_east_156.txt:7`.
- **Don** : `0x82` appelle `0x80034108`. Pour l'objet `0x23` il prend la branche par défaut `0x80033EC8`, qui renvoie 1 si le compte a augmenté, 0 sinon. Le gestionnaire écrit ce Result dans l'état du programme. Il n'y a ni son, ni message, ni équipement.

## 3. Table maîtresse : un départ par ligne

Ce sont les départs naturels (appui de 3 ticks, Circle au tick 4, Square au tick 50, pas de marche). Colonne « argent » : ticks K+ et position de l'enfant au tick du gain. Source : `R/tables/master.txt`, fabriquée depuis `keys/A/dep_<nom>.txt` (mise en page fixe : ligne 3 appui, 4 bombe, 5 vu / `0x8F` / `0x8B`, 6 `0x5B` / `0x8D`, 7 balancement, 8 état au `0x5B`, 9 sol, 10 argent, 11 PV).

| départ | Alundra à K → fin | repos bombe | vu = 0x8E | blessure (PV 10→5, anim) | 0x8F = 0x8B | 0x5B = 0x5E | enfant au sol | 0x8D passe | argent |
|---|---|---|---|---|---|---|---|---|---|
| E 150 | 156,09 → 156,09 | 191,34 | jamais | non | – | – | – | – | – |
| E 153 | 159,09 | 194,34 | K+27 | non | K+52 | K+53 | K+79 (171,440) | K+80 | +5 à K+79, enfant (171,440,z0), ramassé à l'atterrissage |
| E 156 | 162,09 | 197,34 | K+25 | non | K+50 | K+51 | non | jamais | +5 à K+76, enfant (174,440,z5,5) en vol |
| E 161 | 167,09 | 202,34 | K+21 | non | K+46 | K+47 | non | jamais | +5 à K+70, enfant (180,440,z22) en vol |
| E 163 | 169,09 | 204,34 | K+21 | non | K+46 | K+47 | non | jamais | +5 à K+70, enfant (180,440,z22) en vol |
| E 164 | 170,09 → 137,00 | 205,00 | K+21 | K+27, anim 49 | K+46 | K+47 | K+73 (171,440) | K+74 | non |
| E 165 | 171,09 → 138,00 | 205,00 | K+21 | K+25 | K+46 | K+47 | K+73 | K+74 | non |
| E 168 | 174,09 → 141,00 | 205,00 | K+21 | K+25 | K+46 | K+47 | K+73 | K+74 | non |
| E 176 | 182,09 → 149,00 | 205,00 | K+21 | K+21 | K+46 | K+47 | K+73 | K+74 | non |
| E 180 | 186,09 → 153,00 | 205,00 | K+21 | **K+18** | K+46 | K+47 | K+73 | K+74 | non |
| rebond 190 | 196,09 → 205,00 | 166,75 | jamais | K+25 | – | – | – | – | – |
| rebond 194 | 200,09 → 205,00 | 166,75 | jamais | K+27 | – | – | – | – | – |
| rebond 198 | 204,09 | 168,25 | jamais | non | – | – | – | – | – |
| rebond 202 | 205,00 | 168,25 | jamais | non | – | – | – | – | – |
| N 468 | (252; 463,94 → 486,00) | (252; 455,00) | K+18 | K+18 | K+43 | K+44 | non | jamais | +5 à K+67, enfant (252,488,z22) |
| N 492 | (252; 487,94) | (252; 464,44) | K+18 | non | K+43 | K+44 | non | jamais | +5 à K+67, enfant (252,488,z22) |
| N 498 | (252; 493,94) | (252; 470,44) | K+21 | non | K+46 | K+47 | non | jamais | +5 à K+70, enfant (252,488,z22) |

Pour les départs blessés, le repos du héros est son immobilisation finale après le recul, de 33,09 px (170,09 → 137,00).

**Distance de ramassage** (positions lues dans les `.tsv` au tick du gain) :
- Ramassé quand l'écart en x vaut 10,91 à 12,91 px (E 163 : `dep_east_163.tsv:318` ; E 161 : `:318`). Par contre le nord 498 : écart y 5,94 (`dep_north_498.tsv:318`).
- Non ramassé à 18,00 px (E 180 : Alundra en 153,00, l'enfant en 171,00, argent 0 jusqu'au tick 396, `dep_east_180.tsv:321` et `:398`) et à 34,00 (E 164).
- La portée est donc encadrée entre 12,91 et 18,00 sur l'axe de la poussée. [INFÉRENCE] Je ne l'ai pas isolée plus finement.

## 4. Classes d'ouverture et de blessure en fonction du départ

Source : `R/tables/scan_digest.txt`, depuis `keys/scanA/scan_east_X.txt` et `scan_north_Y.txt` (queue de 30 ticks après K).

**Est (y = 440), avec l'appui de 3 ticks**

| départ | repos bombe | vu | blessure |
|---|---|---|---|
| 150 | 191,34 | jamais | non |
| 151 à 153 | 192,34 à 194,34 | K+27 | non |
| 154 à 160 | 195,34 à 201,34 | K+25 | non |
| 161 à 163 | 202,34 à 204,34 | K+21 | non |
| 164 | 205,00 | K+21 | K+27 |
| 165 à 173 | 205,00 | K+21 | K+25 |
| 174 à 179 | 205,00 | K+21 | K+21 |
| 180 à 188 | 205,00 | K+21 | K+18 |
| 189 à 191 | **166,75 (rebond)** | jamais | K+25 |
| 192 à 194 | 166,75 | jamais | K+27 |
| 195 à 206 | 166,75 / 168,25 / 158,75 | jamais | non |

Le rebond commence à 189. Le repos 166,75 vaut aussi pour 195-197 ; 198 donne 168,25, 199 donne 166,75, 200-205 donnent 168,25, et 206 donne 158,75.

**Sans l'appui** (Alundra regarde l'est et ne bouge pas, `keys/nopressA`) :
- Le repos est x + 35,25 (et reste à 205,00 au-delà).
- 150 à 156 : repos 185,25 à 191,25, jamais ouvert. **Le départ 156 immobile n'ouvre donc rien**, car la bombe tombe 1 px trop court. Le préréglage `roche-m10` (156) n'ouvre qu'avec la marche de 6,09 px.
- 157 à 159 : K+27. 160 à 166 : K+25. 167 à 169 : K+21. 170 : K+21 avec blessure à K+27.

**Nord (x = 252, regard vers le haut)**

| départ y | repos bombe | vu | blessure |
|---|---|---|---|
| 460 | 479,50 | K+27 | K+27 |
| 462 | 480,50 | jamais | K+27 |
| 464-466 | 480,50 | jamais | K+25 |
| 468-470 | 455,00 | K+18 | K+18 |
| 472-476 | 455,00 | K+18 | K+21 |
| 478-480 | 455,00 | K+18 | K+25 |
| 482 | 455,00 | K+18 | K+27 |
| 484-494 | 456,44 à 466,44 | K+18 | non |
| 496-500 | 468,44 à 472,44 | K+21 | non |
| 502-504 | 474,44 à 476,44 | K+25 | non |
| 506 | 478,44 | K+27 | non |
| 508-512 | ≥ 480,44 | jamais | non |

## 5. Choix des départs et tables par départ

Chaque ligne cite `keys/A/dep_<nom>.tsv:<ligne>` (la ligne vaut t + 2). Les colonnes sont celles du fichier : `t K hx hy hz hp hanim htarg money bst bx by bz res bpc ops cst cx cy cz cgr cdir sway`. Les tables complètes par départ, pour tous les départs, sont dans `R/tables/cards_east.txt`, `cards_reb.txt`, `cards_north.txt` et `cards_walk_and_probes.txt`.

### (r2) Trois ouvertures indemnes, enfant non ramassé : marche d'éloignement écrite

Script du pad pour les trois : appui de 3 ticks, Circle au tick 4, Square au tick 50, puis **Gauche tenu aux ticks 60 à 99 (est) ou Bas tenu aux ticks 60 à 99 (nord)**. Le choix couvre les trois classes de « vu » : K+25, K+21, K+18. 163 est le dernier départ indemne avant 164 (blessure à K+27).

**r2a, est (156, 440)** : `dep_wa_east_156.tsv`

| événement | t (K+) | Alundra | bombe | Result | enfant | ligne |
|---|---|---|---|---|---|---|
| tick 4 | 4 (K−242) | 162,09 ; 440 ; PV10 ; anim5 | 162,09 ; 440 ; st1 | 0 | – | :6 |
| bombe au repos | 73 (K−173) | 153,56 ; 440 ; 10 ; anim1 | 197,34 ; 440 ; st2 | 0 | – | :75 |
| K | 246 | 88,97 ; 440 ; 10 ; 0 | 197,34 ; 440 ; st3 | 0 | – | :248 |
| vu, 0x8E | 271 (K+25) | idem | st3 | 1 | – | :273 |
| 0x8F, 0x8B | 296 (K+50) | idem | st3 | 1 | 252 ; 440 ; z64 ; st1 | :298 |
| 0x5B, 0x5E | 297 (K+51) | idem | st3 | 1 | 249 ; 440 ; z68 ; st2 | :299 |
| enfant au sol | 323 (K+77) | idem | libre | 0 | 171 ; 440 ; z0 ; st2 | :325 |
| 0x8D, 0x59 | 324 (K+78) | idem | libre | 1 | 171 ; 440 ; z0 | :326 |

Argent 0 jusqu'à la fin du relevé (tick 396). Le programme finit sur pc 6464.

**r2b, est (163, 440)** : `dep_wa_east_163.tsv`

| événement | t (K+) | Alundra | bombe | Result | enfant | ligne |
|---|---|---|---|---|---|---|
| tick 4 | 4 (K−242) | 169,09 ; 440 ; 10 ; 5 | 169,09 ; 440 ; st1 | 0 | – | :6 |
| bombe au repos | 73 (K−173) | 160,56 ; 440 ; 10 ; 1 | 204,34 ; 440 ; st2 | 0 | – | :75 |
| K | 246 | 95,97 ; 440 ; 10 ; 0 | 204,34 ; 440 ; st3 | 0 | – | :248 |
| vu, 0x8E | 267 (K+21) | idem | st3 | 1 | – | :269 |
| 0x8F, 0x8B | 292 (K+46) | idem | st3 | 1 | 252 ; 440 ; z64 ; st1 | :294 |
| 0x5B, 0x5E | 293 (K+47) | idem | st3 | 1 | 249 ; 440 ; z68 ; st2 | :295 |
| enfant au sol | 319 (K+73) | idem | libre | 0 | 171 ; 440 ; z0 | :321 |
| 0x8D, 0x59 | 320 (K+74) | idem | libre | 1 | 171 ; 440 ; z0 | :322 |

**r2c, nord (252, 492)** : `dep_wa_north_492.tsv`

| événement | t (K+) | Alundra | bombe | Result | enfant | ligne |
|---|---|---|---|---|---|---|
| tick 4 | 4 (K−242) | 252 ; 487,94 ; 10 ; 5 | 252 ; 487,94 ; st1 | 0 | – | :6 |
| bombe au repos | 73 (K−173) | 252 ; 493,62 ; 10 ; 1 | 252 ; 464,44 ; st2 | 0 | – | :75 |
| K | 246 | 252 ; 536,69 ; 10 ; 0 | 252 ; 464,44 ; st3 | 0 | – | :248 |
| vu, 0x8E | 264 (K+18) | idem | st3 | 1 | – | :266 |
| 0x8F, 0x8B | 289 (K+43) | idem | st3 | 1 | 252 ; 440 ; z64 ; st1 | :291 |
| 0x5B, 0x5E | 290 (K+44) | idem | st3 | 1 | 252 ; 442 ; z68 ; st2 | :292 |
| enfant au sol | 316 (K+70) | idem | libre | 0 | 252 ; 494 ; z0 | :318 |
| 0x8D, 0x59 | 317 (K+71) | idem | libre | 1 | 252 ; 494 ; z0 | :319 |

- Les variantes `wa_east_161`, `wa_east_176`, `wa_east_180` et `wa_north_498` sont dans `R/tables/cards_walk_and_probes.txt`. Avec la marche, même les départs 176 et 180, qui sont blessés sans marche, deviennent indemnes. Leurs tableaux identiques à r2b au signe près (K+21, sol K+73, 0x8D K+74).
- L'atterrissage est (171, 440, z0) pour l'est et (252, 494, z0) pour le nord. Le sol est touché 26 ticks après le tick de `0x5E`, et `0x8D` passe le tick suivant (27 après `0x5E`).
- La marche déplace Alundra jusqu'à (88,97 ; 440) pour 156, (95,97 ; 440) pour 163 et (252 ; 536,69) pour le nord 492. Elle est donc à 82 px (est) et 43 px (nord) du point d'atterrissage.

### (r3) Alundra ramasse l'enfant

**r3a, la plus simple : est (156, 440) sans marche** : `dep_east_156.tsv`

| événement | t (K+) | Alundra | bombe | Result | enfant | argent | ligne |
|---|---|---|---|---|---|---|---|
| vu, 0x8E | 271 (K+25) | 162,09 ; 440 ; 10 ; 0 | 197,34 ; st3 | 1 | – | 0 | :273 |
| 0x8F, 0x8B | 296 (K+50) | idem | st3 | 1 | 252 ; 440 ; z64 ; st1 | 0 | :298 |
| 0x5B, 0x5E | 297 (K+51) | idem | st3 | 1 | 249 ; 440 ; z68 ; st2 | 0 | :299 |
| **ramassage (argent +5)** | 322 (K+76) | idem | libre | 0 | 174 ; 440 ; z5,5 ; st2 | **5** | :324 |
| statut 4 de l'enfant | 323 (K+77) | idem | libre | 0 | 174 ; 440 ; z5,5 ; st4 | 5 | :325 |
| emplacement libre | 324 (K+78) | idem | libre | 0 | – | 5 | :326 |

L'enfant est ramassé en vol, avant d'avoir touché le sol. `0x8D` ne passe jamais (§2).

**r3b, variante ramassage au sol** : `dep_wb_east_156.tsv`
- Pad : comme r2a (Gauche aux ticks 60 à 99), puis **Droite tenu aux ticks 326 à 370** (K+80 à K+124).
- Les lignes jusqu'à K+78 sont identiques à r2a (`:6 … :326`).
- Ramassage (argent 5) : t = 354 (K+108), Alundra en 158,44 ; 440 ; anim 1, enfant en 171 ; 440 ; z0 ; st2 (`:356`). Emplacement libre : t = 356 (K+110), Alundra en 163,31 (`:358`).
- Le nord a une variante équivalente : `dep_wb_north_492.tsv`, Haut tenu aux ticks 326 à 370, argent +5 à K+101 avec l'enfant en (252, 494, z0). Pour l'est 163 : `dep_wb_east_163.tsv`, Droite aux ticks 322 à 366, argent +5 à K+101.

### (h1) Alundra blessée : est (180, 440) = la tuile (7,27)

`dep_east_180.tsv`

| événement | t (K+) | Alundra | bombe | Result | enfant | ligne |
|---|---|---|---|---|---|---|
| tick 4 | 4 (K−242) | 186,09 ; 440 ; 10 ; 5 | 186,09 ; st1 | 0 | – | :6 |
| bombe au repos | 72 (K−174) | 186,09 ; 440 ; 10 ; 0 | 205,00 ; 440 ; st2 | 0 | – | :74 |
| K | 246 | idem | 205,00 ; st3 | 0 | – | :248 |
| **blessure** | 264 (K+18) | 183,09 ; 440 ; **PV5** ; anim49 | st3 | 0 | – | :266 |
| vu, 0x8E | 267 (K+21) | 174,09 ; 440 ; 5 ; 49 | st3 | 1 | – | :269 |
| 0x8F, 0x8B | 292 (K+46) | 153,00 ; 440 ; 5 ; 0 | st3 | 1 | 252 ; 440 ; z64 ; st1 | :294 |
| 0x5B, 0x5E | 293 (K+47) | idem | st3 | 1 | 249 ; 440 ; z68 ; st2 | :295 |
| enfant au sol | 319 (K+73) | idem | libre | 0 | 171 ; 440 ; z0 ; st2 | :321 |
| 0x8D, 0x59 | 320 (K+74) | idem | libre | 1 | idem | :322 |

- Trajectoire de recul : K+18 183,09 anim 49 (`:266`), K+19 180,09 (`:267`), K+22 171,28 anim 28 (`:270`), K+42 153,00 anim 0 (`:290`).
- Alundra n'est blessée qu'une fois (PV 5 jusqu'au tick 396) et l'enfant n'est jamais ramassé (argent 0, `:398`).
- Le départ 164 (limite, K+27) a les mêmes jalons (`dep_east_164.tsv:275`, `:294`, `:295`, `:321`, `:322`). Le vu précède la blessure de 6 ticks pour 164, et la blessure précède le vu pour 180-188. Pour 174-179 ils tombent au même tick (K+21).

### Négatifs (r4)

- **r4b, est (150, 440)** (`dep_east_150.tsv`) : la bombe se repose en (191,34 ; 440) à t = 73 (`:75`), K à `:248`. Result reste 0, aucune ouverture, Alundra indemne. La bombe explose quand même : statut 4 à K+53 et emplacement libre à K+54 (`:301`, `:302`).
- **r4c, rebond** (`dep_reb_198.tsv`) : repos en (168,25 ; 440) à t = 76 (`:78`), Result toujours 0, Alundra indemne. Départ 196 : repos en 166,75 et PV inchangés (`keys/scanA/scan_east_196.txt:4-10`). Rebond blessant : 190 (K+25, `dep_reb_190.tsv:273`, PV 5, anim 49, Alundra en 199,09) et 194 (K+27).
- **r4a, épée** : voir §6 (a).

## 6. Demandes (a), (b), (c)

### (a) Coup d'épée dont la boîte mémorisée recouvre le rectangle 0x95 : résultat jamais 1 (nibble)

Rectangle : x 216..288, y 416..464, z 0..72 px. Alundra immobile, Square au tick 4, la roche réelle tourne. L'épée a l'octet d'attribut 129 (`0x81`, quartet 1) alors que le quartet exigé par `0x95` est 4 (octet `0x80098FA7`).

**Départ recommandé : (252, 480), regard au nord.** Fichier `keys/A/sword_north_252_480.txt` :

| ticks | boîte mémorisée (x ; y ; z) + tailles (−1 en brut) | ligne |
|---|---|---|
| 4 à 7 | (228,00 ; 455,00 ; 0,00) + (23 ; 19 ; 15) | 6 à 9 |
| 8 … | (240,00 ; 444,00 ; 0,00) + (23 ; 19 ; 15) | 10 … |
| 22 à 24 | (258,00 ; 461,00 ; 0,00) + (23 ; 15 ; 15) | 24 à 26 |

- Résultat réel de `0x800407C0` sur le même état, tel quel : 0 à chacun des 21 ticks avec boîte (ticks 4 à 24). Le Result du programme de la roche reste aussi à 0. Le programme reste sur son pc 6413 (`:29`).
- Contrefactuel : j'appelle le vrai `0x800407C0` sur le même état après avoir mis l'octet `0x80098FA7` de 4 à 1 (nibble de l'épée), puis je le remets. Il renvoie 1 aux 21 ticks. **L'épée passe donc tous les filtres et le recouvrement, sauf le quartet.** Résumé en `:27-29`.

**Variante est (195, 440), regard à l'est** : `keys/A/sword_east_195_440.txt`
- Boîte (195,00 ; 440,00 ; 0,00) + (29 ; 15 ; 15) aux ticks 4 à 7 (`:6` à `:9`), puis (216 ; 432) aux ticks 8-9, puis (217 ; 424) + (23 ; 15 ; 15) aux ticks 10 à 14.
- Le contrefactuel vaut 1 aux ticks 4 à 14 (11 ticks) et 0 aux ticks 15 à 24, où la boîte est en (190 ; 422).

### (b) Carte rechargée après une ouverture : le programme repart du début et rouvre

[INFÉRENCE de modélisation] Le vrai chargeur de carte n'est pas exécuté. **Règle de composition**, écrite dans `m10_reload.py` :
1. Le harnais écrase 0x294 octets de zéro dans chaque emplacement d'entité sauf celui d'Alundra (le gabarit d'entité vide du binaire est du BSS à zéro).
2. L'enregistrement 104 est recréé par le vrai `0x8003A1B8`.
3. Les emplacements d'événements sont réinitialisés par le vrai `0x8003C510`.
4. Alundra est remise sur son pixel de départ (écriture de x, y, des champs de case et des forces).
5. Les drapeaux sont gardés, puisque le programme n'en pose aucun.

Résultats (`keys/A/reload_reload.txt`) :
- Phase 1, avec marche d'éloignement puis retour comme r3b : K = 246, vu K+25, `0x8F` K+50, `0x5B` K+51, `0x8D` K+78, enfant au sol (171, 440), argent 0→5 à K+108, pc final 6464 (ligne 1).
- Rechargement : bloc recréé dans l'emplacement 1, octet de programme −53 (203), pc 0 (ligne 2).
- **Phase 2 : tous les ticks identiques à la phase 1** (K = 246, vu K+25 …, argent 5→10 à K+108, ligne 3). Un second enfant naît et est ramassé.
- Sans rechargement (`reload_noreload.txt:2-3`) : un second lancer ne relance jamais `0x95`, le pc reste 6464, l'argent reste 5. Le K de la phase 2 y vaut 245 parce qu'Alundra n'est pas remise à son départ.

### (c) Le don B[8]

Dans les mesures de cette section (G215 et G712 levés, G714 baissé), le 0x82 [35] tourne à la **trame 1**, avant les passes du tick 1. Résultat 1 et compte 0→1 quand le sac est vide ; Result 0 et compte 1→1 quand la bombe est déjà dans le sac.

| cas | fichier | lecture |
|---|---|---|
| sac vide, G215 + G712 levés | `gift_bag0_G215_G712.txt` | l.1 compte avant 0, objet équipé 0 ; l.3 trame 1 : `0x82` (propriétaire Alundra), Result=1, compte 1, équipé 0 ; l.4-6 aucun `0x82` jusqu'à la trame 6 |
| bombe déjà au sac | `gift_bag1_G215_G712.txt` | l.1 compte 1, équipé 35 ; l.3 trame 1 : `0x82`, **Result=0**, compte 1, équipé 35 |
| G215 seul, G712 seul, G215 + G712 + G714, aucun drapeau | `gift_bag0_G215_only.txt`, `gift_bag0_G712_only.txt`, `gift_bag0_G215_G712_G714.txt`, `gift_bag0_noflag.txt` | aucun `0x82` aux trames 1 à 6 (12 pour « aucun »), compte 0 |

## 7. Sondes de mutation (pour les rouges de T2)

Ce sont des pokes du harnais sur l'oracle, pour savoir quelles assertions un défaut ferait tomber. Fichiers `keys/A/dep_mutP_*.txt` et `dep_mutN_*.txt`.

- **`ParentEntity` non posé** (le harnais met `+0x0C` à 0 juste après la naissance de l'enfant). Pour 156 : vu K+25, `0x8E` K+25, `0x8F` et `0x8B` K+50 inchangés. `0x5B` et `0x5E` s'exécutent à K+51 sans cible. L'enfant reste à (252, 440, z64) sans sauter, sans atterrir, sans `0x8D`, argent 0, programme bloqué au pc 6456 (`dep_mutP_east_156.txt:5-10`). Pour 164 : blessure K+27 inchangée (`dep_mutP_east_164.txt`). Vert : le tick vu, `0x8E`, la naissance, la blessure. Rouge : le saut, le sol, `0x8D`, le ramassage.
- **Octet du nibble de la bombe à 5** (poke de `0x80098FA7`) : plus aucun `0x95` vrai, donc ni `0x8E`, ni `0x8F`, ni `0x8B`, ni `0x5B`, ni `0x5E`, ni enfant (`dep_mutN_east_156.txt:5-9`). La blessure reste à K+27 pour 164 (`dep_mutN_east_164.txt`). Rouge : tout ce qui touche l'ouverture et l'enfant, y compris le « vu » de h1. Vert : la blessure de h1 et les négatifs r4b/r4c.

## 8. Écarts avec les lectures précédentes

- **Les plages de blessure** du tableau de la critique (« 174-178 → K+21, 182-186 → K+18 ») sont confirmées aux points échantillonnés et affinées : 174-179 → K+21, 180-188 → K+18.
- **Le rebond** commence à 189 et non 190.
- **Le saut de l'enfant** : K2 écrivait « 28 ticks ». Dans la clé intégrée, 0x8D passe 27 ticks après le tick de `0x5E`. C'est la même mesure : K2 comptait k = 1 au tick de `0x5E`, et son « k+28 » est donc le tick de `0x5E` plus 27. Le sol est touché à plus 26. Les positions par tick sont identiques (249 / 68 puis 246 / 71,5 puis 243 / 74,5 …, `dep_east_164.tsv:295-297`).
- **Départs de (r2)** du brouillon : 156, 162 (nous prenons 163, mesuré) et nord 492 sont tous ramassés en vol sans marche.
- **« Le don au premier tick libre, trois au plus »** : mesuré à la trame 1.
- **Le préréglage `roche-m10` en (156, 440)** n'ouvre qu'avec l'appui de 3 ticks.
- **La roche ne se rouvre pas** sans rechargement, même avec une seconde bombe. Si l'enfant disparaît avant que `0x8D` passe, le programme boucle pour toujours.

## 9. Non mesuré, et pourquoi

- Le vrai chargeur de carte : le rechargement est une composition (règle ci-dessus).
- Les sons et les effets : ils sont journalisés par des bouchons, je n'ai pas relevé leurs identifiants.
- Le tremblement visible de la caméra : seul le mot d'état `0x800E4338` est lu.
- Le message de gain du ramassage et le verrouillage éventuel d'Alundra après le ramassage.
- Le rayon exact de ramassage : seulement l'encadrement 12,91 à 18,00 px (§3).
- L'ordre des passes de la DLL : les ticks de ce rapport sont ceux de l'oracle. Les sondes de la DLL doivent confirmer que « vu » est bien le tick qui suit la boîte mémorisée de la bombe.
- Les effets des entités des enregistrements 31 et 35, qui apparaissent quand G215 et G712 sont levés : elles existent dans l'oracle (leurs sprites sont installés) mais ne changent aucun chiffre ci-dessus (0 écart avec et sans).

## 10. Chemins

- Dossier de travail : `R/`.
- `bench/` : mes scripts `m10lib.py` (monde intégré), `m10run.py` (exécuteur par tick), `m10_dep.py` (un départ), `m10_gift.py`, `m10_sword.py`, `m10_reload.py`, `m10_block.py`, `card.py`, `master.py`, `digest.py`, `scan_digest.py`, `compare_critic.py`, `scan_addrs.py`, `scan_addr2.py`. Le reste est la copie du banc de h3e.
- Lanceurs : `run_all.sh OUTDIR [N]`, `run_scan.sh`, `run_nopress.sh` (tous en `python -B`, depuis `bench/`).
- Sorties : `keys/A` et `keys/B` (82 fichiers, `dep_*.txt` et `dep_*.tsv`, `gift_*.txt`, `sword_*.txt`, `reload_*.txt`), `keys/scanA` et `keys/scanB`, `keys/nopressA` et `keys/nopressB`, `keys/extraA` et `keys/extraB`, `keys/compare_critic_scan.txt`.
- Tables dérivées : `tables/master.txt`, `tables/cards_east.txt`, `cards_reb.txt`, `cards_north.txt`, `cards_walk_and_probes.txt`, `scan_digest.txt`.
- `SHA1SUMS_scripts.txt`, `FILES.txt`.