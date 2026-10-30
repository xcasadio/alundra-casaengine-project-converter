# Rapport de lecture seule : E20.e2, les pas et la poussière du héros

Étiquettes : [FAIT] lu au binaire ou dans le code, [MESURÉ] rejoué dans l'émulateur du dépôt, [INFÉRENCE] déduit. Rien n'est décidé. Le dépôt et le sous-module n'ont pas été touchés ; aucune construction ni aucun test dotnet n'a été lancé.

## 0. En bref

- **Cause du retour de l'auteur.** [FAIT] Les trois morceaux de `CreatePlayerAnimationEffects` qui font les pas, la poussière de course et l'atterrissage sont des bouchons vides dans la DLL : `PlayerAnimationEffects.cs:208-215`.
- **La fonction du binaire.** Elle émet sons et effets dans 6 sites de création (`0x8002FC4C`, `0x8002FF30`, `0x8003001C`, `0x800300C8`, `0x800302A4`, `0x80030308`).
- **Constat sur la carte.** [MESURÉ] L'octet de carte `[[0x800E4334]+0xA]` vaut 7 sur les 483 cartes. C'est la propriété déjà exportée `C`, et la DLL ne la lit pas.
- **Ce qui est déjà en place.** [FAIT] Le squelette (3 aiguillages, verrou d'atterrissage, fin du fléau, alarme, coupe de l'herbe), le réservoir d'effets, la scène `EffectStage` et le dessin existent.
- **Preuve indépendante.** [FAIT] `ArrowLifeTests.cs:510` note déjà « 6 tirages au tick 22 qui sont ceux du héros (son saut) ». Cela correspond à l'atterrissage à 3 nuages × 2 tirages.
- **Hors périmètre.** La passe `0x80038E84` (ombres, anneaux d'eau, éclaboussure d'entrée en eau profonde, petite poussière de marche sur la pente 3) est un autre bloc et relève du thème 3 (§3, fait 11).

## 1. Faits numérotés

### 1.1 La fonction entière

**F1 [FAIT]** `CreatePlayerAnimationEffects(mode)` va de `0x8002FB14` à `0x80030678`. L'état lu est `+0x88` (`0x80127DB8`).

- Appelée en mode 1 en `0x80031BDC` (branche verrouillée) et en mode 0 en `0x80031C3C`.
- Côté DLL : `PlayerManager.cs:350` (mode 1) et `:377` (mode 0).
- Le mode ne joue que deux fois : le verrou d'atterrissage en `0x8003020C` et la sortie en `0x800303D8` (alarme et fléau, mode 0 seul).
- Pas, poussière et atterrissage tournent donc dans les deux modes, y compris dans les scènes verrouillées.

**F2 [FAIT]** Les trois aiguillages de la DLL (`IsGrassCutState`, `IsWalkStepState`, `IsLandingState`) sont identiques aux tables `0x800228AC`, `0x800229CC` et `0x80022A74`, relues par `tables.py`. La DLL est donc fidèle sur qui appelle quoi.

**F3 [FAIT]** Les 6 sites de création, avec tout ce qu'ils lisent et écrivent. Légende des champs du héros : `FC` = `+0x1C`, `b0` = `+0xB0`, `d` = facing `+0x98` (0 bas, 1 haut, 2 gauche, 3 droite), `pente` = `+0x18C`, `FX`/`FY` = `+0xC4`/`+0xC8`. L'effet est créé par `CreateEffect(0, id, 0, X=+0x114, Y=+0x118, Z=+0x134)`, soit le sol sous les pieds avec le `+1` de l'ADR-0026. Tous les effets sont dans la table globale (`a0 = 0`).

| État `+0x88` | Garde | Son (si id > 0) | Effet et cadence | Forces | Tirages |
|---|---|---|---|---|---|
| `0x01`, `0x07` (marche, marche chargée) | `FX` ou `FY` ≠ 0, `FC & 0xF == 0` | `T_marche[pente]` = [0,20,18,16,0,0,0,0] (`0x800227F4`) | aucun | | 0 |
| `0x29` (préparation) | aucune force requise ; son si `FC & 7 == 0` quel que soit `b0` | `T_course[pente]` = [12,21,19,16,21,0,12,0] (`0x80022814`) | `n = min(b0−1, 3)`, rien si `b0−1 < 0`. Effet créé si `masque[n] & FC == 0` : land [7,7,3,3] (8, 8, 4, 4 images), eau [15,15,7,7] | voir ci-dessous | 3 si créé |
| `0x03` (course) | `FX` ou `FY` ≠ 0, son si `FC & 7 == 0` | `T_course[pente]` | `FC & 3 == 0` au sol, `FC & 7 == 0` en pente 1, 2 et 4 | `FX·m >> 8`, `FY·m >> 8`, `FZ = t[30] + hi(r·(t[29]+1))` ; m = −128 sol, −64 eau | 1 si créé |
| `0x04` (charge), `0x2A` (glissade) | idem | aucun | idem | m = +32 sol, 0 eau ; `FZ` comme la course | 1 si créé |
| `0x28` (plongeon nagé) | `FC & 7 == 0` | aucun | effet 6 | `FX = (−FX)/4` tronqué vers 0, `FY` idem, `FZ` = 0 | 0 |
| `0x23` (sable), `0x24` (sable rapide) | `FC & 7` (`0x23`) ou `FC & 3` (`0x24`) | aucun | effet = octet de carte, sans test de zéro | `FZ += 0x10000 + hi(r3·0x10001)` ; `X += −0xC0000 + hi(r1·0x180001)` ; `Y += −0x80000 + hi(r2·0x100001)` | 3 |
| 20 états d'atterrissage | garde ci-dessous | `T_atterrissage[pente]` = [11,21,19,17,21,0,11,0] (`0x80022804`) | voir plus bas | | |

Détails de la préparation `0x29`, effet = 6 pour les pentes 1, 2 et 4, sinon l'octet de carte (jamais créé si l'octet est 0) :

- Forces avec `t2[n]` = tbl[4+n] et `d` ∈ 0..3 :
  - `FX = base_x[d]·t2 + hi(r1·(range_x[d]·t2 + 1))`
  - `FY = base_y[d]·t2 + hi(r2·(range_y[d]·t2 + 1))`
  - `FZ = tbl[25]·t2 + hi(r3·(tbl[24]·t2 + 1))`
- Les paires (range, base) sont aux indices `tbl[8+2d]/[9+2d]` pour X et `tbl[18+2d]/[19+2d]` pour Y.
- Les paires Y (d = 3) et Z se recouvrent aux indices 24-25 : donnée du binaire.

Détails de l'atterrissage :

- Garde : `mode == 0` ou verrou `0x80098F30` à 0 ; `+0x144 ≠ 0` (au sol) ; `+0xB8 ≤ 0` (ne monte pas).
- Pentes 1, 2 et 4 : un seul effet 6, sans force et sans tirage.
- Autres pentes : 3 fois (effet de carte si ≠ 0, et seulement si créé : `FX = hi(r1·0x30001) − 0x18000`, `FY = hi(r2·0x20001) − 0x10000`), soit 6 tirages au plus.
- Verrou à 1 à la fin ; mis à 0 par tout état hors table.

**F4 [FAIT]** Les tables de paramètres (`tables.out`) :

| Table | Adresse | Contenu (demi-mots, indices 0 à 31) |
|---|---|---|
| Sol | `0x80022824` | `[7,7,3,3, 256,384,512,640, 384,−192,384,−192,384,−96,384,−288, 256,−192, 256,−64,256,−128,256,−128, 32,32, 3,−128,32,32767,16384,0]` |
| Eau (pentes 1, 2, 4) | `0x80022864` | `[15,15,7,7, 256,320,384,448, 192,−96,192,−96,192,0,192,−192, 128,−128, 128,0,128,−64,128,−64, 0,0, 7,−64,0,0,0,0]` |

- Indices 26 à 30 : masque de la course (3 sol, 7 eau), m course (−128, −64), m glissade (32, 0), plage de FZ (32767, 0), base de FZ (16384, 0).
- Générateur : `r1 = S·0x7D2B89DD + 0xE06A02E7`, `r2` et `r3` suivent, `S ← dernier` (mot `0x80098708`).

**F5 [FAIT]** `CreateEffect` est `0x8003BDD8` : `GetFreeEffect`, puis `InitEffect(mode 0)` ; elle renvoie 0 si le réservoir est plein et ne tire rien. Le réservoir a 128 slots.

**F6 [FAIT]** L'octet est le champ `C` de `GameMapInfo` (décalage `0xA`).

- Les sites `0x8002FBE4`, `0x8002FEF0`, `0x800300B4` et `0x800302E0` lisent `+0xA`.
- La décompilation nomme `_10` le champ lu dans la branche sable. Elle se trompe de champ ; le binaire tranche (`_10` est au décalage `0xE`).
- `TiledMapExporter.cs:276-281` exporte déjà `C`, `D`, `E`, `F`, `_10`, `_11`. Le `.tileMap` de la 14 porte `C = '7'`.
- [MESURÉ] `C = 7` sur les 483 cartes (`census_c.out`). La DLL n'a aucun lecteur pour `C`.

**F7 [FAIT]** `PlaySound` (`0x800490FC`) ne fait rien pour un id ≤ 0 (`blez`). La DLL a `SoundPlayer.PlaySfx(int)` (`Audio/SoundPlayer.cs:119`) sans garde sur l'id 0 : l'id 0 s'inscrit dans la table « une fois par image » (`:415`) avant d'échouer à la résolution.

**F8 [MESURÉ]** Les sons 11, 12, 16 à 21 existent dans `sfx-manifest.json`. Les effets globaux 6 (7 images, 28 ticks) et 7 (9 images, 27 ticks) existent dans `effects-global.json`, tous deux terminés par `Destroy`.

**F9 [MESURÉ]** Recensement des pentes du héros `(GroundProperty >> 1) & 7` sur 483 cartes (`census_gp.out`) :

| Pente | Cases | Cartes |
|---|---|---|
| 0 | 1 475 495 | 483 |
| 1 | 8 146 | 53 |
| 2 | 2 195 | 12 |
| 3 | 10 331 | 30 |
| 4 (eau profonde) | 10 644 | 54 |
| 6 (échelle) | 149 | 46 |

Les pentes 5 et 7 n'existent pas.

### 1.2 Mesures de l'émulateur

Sonde `dust_probe.py` sur une copie du harnais E20.d : le stub d'effet est remplacé par un pool de slots distincts pour lire les forces écrites après la création. Deux passes donnent des sorties identiques (`out_probe_all.txt`, 22 scénarios). Chaque ligne cite le tick de l'appel.

**F10 [MESURÉ]**

- **Course sur sol (pente 0).**
  - Premier effet 7 au tick 29, puis tous les 4 ticks, en `(X de début de tick, Y, 1)`.
  - `FX = −½ × la force du héros` : −129 024 pour 258 048 ; −96 768 pour 193 536 au premier.
  - `FZ` entre 16 384 et 49 151.
  - Un tirage par nuage ; son 12 aux ticks 9, 17, 25, 33, 41…
  - Le son 13 du tick 26 vient du changement d'animation, pas de la fonction.
- **Glissade `0x2A` et charge `0x04`.** Nuage tous les 4 ticks, `FX = +⅛ × la force` (28 224 pour 225 792), sans son, 1 tirage. Ligne `P-stop`/`P-tackle`.
- **Course en pentes 1 et 2.** Effet 6 tous les 8 ticks, `FX = −¼ × la force` (−64 512), `FZ` = 0, **un tirage quand même**. Son 21 (pente 1) ou 19 (pente 2) tous les 8 ticks. En glissade : effet 6 à forces nulles.
- **Marche.** Sur sol ordinaire, aucun son ni effet : le seul `snd0` vient de l'animation, et `PlaySound(0)` ne fait rien. Pentes 1, 2 et 3 : sons 20, 18 et 16 aux ticks 17, 33…
- **Atterrissage au sol.**
  - Son 11, trois effets 7 aux mêmes `(X, Y, 1)`, **6 tirages**.
  - Forces dans [−98 304, +98 304[ pour X et [−65 536, +65 536[ pour Y, `FZ` = 0.
  - Valeurs relevées : (43 029, −46 683), (−26 619, 24 445)…
  - Pente 1 : son 21 et un effet 6 sans force ni tirage. Pente 3 : son 17 et 3 nuages.
- **Chute en corniche de 32 px.** Le nuage de course est à `Z = 0x200001`, c'est-à-dire sol + 1 et non la hauteur du héros ; aucun nuage pendant les 3 ticks en l'air ; atterrissage en bas à `Z = 1`.
- **Plongeon nagé `0x28`.** Effet 6 aux ticks 25, 33, 41…, `FX = −33 792` pour 135 168, aucun tirage.
- **Préparation `0x29` tenue en diagonale** (boucle infinie). Son 12 tous les 8 ticks. Nuage à partir de `b0 ≥ 1`, avec 3 tirages (`FX` −3 061, `FY` 9 370, `FZ` 11 179 pour facing 3, `b0 = 1`).
- **Sable.** État 0x23 ou 0x24 forcé : au tick 1, 3 tirages, `X` et `Y` décalés, `FZ = 89 431`. Voir `out_sand.txt`.

**F11 [FAIT]** La passe d'entités `0x80038E84` boucle sur toutes les entités à partir du héros (`s4 = 0x80127D30`, pas `0x294`). Elle ne fait pas partie de la fonction étudiée, mais elle crée aussi :
- l'effet 6, quand la pente passe à 4 ou quitte 4 ;
- l'effet 0x15, tous les 8 ticks avec une force non nulle, en pente 4 ;
- l'effet de carte (`+0xA`), tous les 8 ticks avec une force non nulle, en pente 3 ;
- l'ombre.

L'oracle E20.d la neutralise (`pass_38E84_effects_stub`). Tous les `fx6` et `fx7` de ses traces viennent donc de la fonction. C'est le thème 3 (ombres et eau, D-E20-85/86).

**F12 [FAIT]** `Alundra.Tests/Ai/Projectiles/ArrowLifeTests.cs:497-511` (E7 : saut au tick 1, tir au tick 8) ne compare pas le générateur car la clé contient « 6 tirages au tick 22 qui sont ceux du héros ». La DLL fait un seul pas à ce tick. C'est une confirmation indépendante de l'atterrissage.

## 2. Ce que fait l'original

| Situation | Ce que le joueur voit et entend |
|---|---|
| Marche sur sol ordinaire | Rien : pas de poussière ni de bruit de pas |
| Marche sur les pentes 1, 2 et 3 | Un bruit tous les 16 ticks (ids 20, 18 et 16) |
| Préparation de course (Triangle, 25 ticks) | Son 12 tous les 8 ticks, même immobile ; poussière seulement à la 2e boucle ou plus |
| Course (Triangle plus direction) | Son 12 tous les 8 ticks ; nuage derrière Alundra tous les 4 ticks (tous les 8 en pentes 1 et 2), à moitié de sa vitesse (¼ en pentes 1 et 2), montant de 0,25 à 0,75 px par tick |
| Glissade de fin et charge | Nuage tous les 4 ticks, poussé vers l'avant au huitième de la vitesse (immobile en pentes 1 et 2), sans son |
| Plongeon nagé | Éclaboussure tous les 8 ticks, repoussée au quart de la vitesse |
| Atterrissage | Son 11, 21, 19 ou 17 selon la pente, plus 3 nuages ; une seule éclaboussure en pentes 1, 2 et 4 |
| Sable | Nuages décalés au hasard, uniquement dans les états de sable (cape) |

Le seul dessin d'effet vient du pool commun : le nuage 7 dure 27 ticks et l'éclaboussure 6 dure 28 ticks, sans gravité ni frottement (les effets avancent à `X += FX`).

## 3. Ce que fait le portage au HEAD

**DLL.**
- `Alundra/Hero/PlayerAnimationEffects.cs` : `Create(player, mode)` aiguille et appelle trois bouchons (`PlayerRunStepEffects` :209, `PlayerWalkStepEffects` :212, `PlayerLandingEffects` :215) qui ne font qu'enregistrer leur appel dans `StubCallsForTests`.
- La coupe de l'herbe (E20.e), l'alarme des PV bas et le fléau sont réels.
- Pourquoi : E20.f2 n'a porté que le fléau. E20.e a été réduit à la coupe et la suite est renvoyée à E20.e2 (révision 3, 2026-10-22).
- Les sons de changement d'animation (10, 13, 14, 83…) sont déjà joués par l'horloge d'animation (E19), d'où le son 13 au départ de la course mais aucun son 12.

**DLL, outils disponibles.**
- `EffectStage.Emit(op)` : file appliquée au tick, tirages au moment de l'application (ADR-0046/0077).
- `CreateNow` : exception du héros qui lit le slot (aura, E20.f1b).
- `NativeEffects` : schéma des créateurs (`CreateSprintBounce` :239, `CreateBallPuff` :354), avec la même loi que l'atterrissage `0x30001/0x20001`.
- `NativeEffects.CreatedForTests` : couture pour lire id, position et forces.
- `TileEffect.ResolveCutEffectIndex` plus `IScriptHost.TileCutEffectIndex` : modèle d'un octet de carte lu une fois.

**Moteur.** Aucun changement logique identifié. `EffectQuadService` n'a pas de plafond. Le dessin des effets passe par `EffectQuadBuilder` : passe `YSortedWorld`, coordonnée `100·ay`, comme les entités.

## 4. Ce qui manque

**Côté DLL.**
- Les trois corps de bouchons.
- Les créateurs : course/glissade/charge, préparation, plongeon, sable, atterrissage (3 nuages ou éclaboussure).
- Les tables de sons et de poussière (constantes plus tests mot à mot contre l'exécutable, comme `HeroRunTablesTests`).
- Un lecteur de la propriété `C` (défaut 7) exposé par l'hôte.
- La garde `id > 0` avant `PlaySfx`.
- Le facing de début de tick `PlayerManager.TickFacing(player)` : `AnimationDirection` n'est écrit qu'en fin d'image (`PlayerManager.cs:204-212`).
- La mise à jour des commentaires (`PlayerManager.cs:343` et `:374`, en-tête de classe `:22-24`).

**Côté moteur.** Rien, sous réserve de la recette visuelle (tri nuage/héros).

## 5. Découpage proposé

Une tranche E20.e2, deux phases communes (T0 oracle, T1 tests d'abord) et trois commits de code.

- **T0 (docs, `docs/plan-e20-annexe/e20-e2/`).** Verser `dust_probe.py`, `sand_probe.py` et la copie du harnais. Rejouer les groupes G1 à G10 et W1 à W10 avec le pool de slots. Journal par tick : sons, créations (id, X, Y, Z, forces, slot), mot du générateur avant/après. Deux exécutions identiques (manifeste). Les scénarios de `out_probe_all.txt` s'ajoutent : marche et course sur pentes 0 à 3, atterrissage pentes 0 à 3, corniche, préparation en diagonale, plongeon, sable à état forcé.
- **T1 (tests rouges).** Tables contre l'exécutable ; créateurs purs sur réservoir nu (style `NativeEffectTests`) avec graines fixées ; test d'oracle sur `RunMontage` ; le lecteur de `C` ; les gardes (id 0, hôte sans scène ni son, pas de tirage si le slot manque).
- **T2a — la course** (la plainte de l'auteur).
  - Fichiers : `PlayerAnimationEffects.cs`, `NativeEffects.cs`, `HeroStepTables.cs` (ou `AnimationTables.cs`), `IScriptHost.cs`, `WorldProxy.cs`, `TileEffect.cs` ou un lecteur voisin.
  - Contenu : états `0x29`, `0x03`, `0x04`, `0x2A`, plus les sons de marche `0x01`/`0x07`.
- **T2b — l'atterrissage** (le plus large en tests).
  - Fichiers : mêmes que T2a.
  - Contenu : `PlayerLandingEffects`, sons 11/21/19/17.
- **T2c — plongeon nagé et sable.**
  - Fichiers : mêmes.
  - Contenu : états `0x28`, `0x23`, `0x24` ; sable testé par état forcé.
- **T3.** Arcs et recette : course, saut, plongeon, marche en eau peu profonde.
- **Fin.** `plan-verifier` avant approbation, `verifier` frais après.

**Dépendances.**
- Aucun prérequis ouvert : E20.e, E20.f2, E20.d1 et E20.i sont faits.
- À coordonner : la correction de l'ordre de dessin de la bombe portée (D-E20-88 (1)) peut changer la règle de tri héros/effets, donc la recette visuelle vient après.
- À coordonner : E20.h2 (cape de sable) pour voir le sable en jeu.
- À coordonner : le thème 3 pour la poussière de marche en pente 3 et les anneaux d'eau.

**ADR et numéros.** Un ADR neuf (prochain numéro libre, 0107 au HEAD, risque de collision avec une autre branche) : « les pas et la poussière du héros suivent la file de scène, les tirages à l'application, l'octet de carte `C` lu une fois ».

## 6. Oracles et clés possibles

- **Existant.**
  - Les traces E20.d : `out/g1..g10` et `out-swim/w1..w10`, soit 26 + 63 + 2 + 52 + 48 + 13 + 7 + 13 + 5 + 9 traces de course plus 20 + 6 + 14 + 35 + 10 + 8 + 6 + 16 + 240 + 27 de nage.
  - Elles contiennent les positions et ticks des `fx7` et `fx6` et les sons 11, 12, 21, mais **pas** les forces ni le générateur.
  - Les sondes `F-iron-air` et `F-steel-air` (atterrissage au tick 22) et `F-sound-callers.txt`.
  - La clé des flèches `arrow3_air_east`, `arrow4_air_east`.
- **À créer (T0).** Les mêmes traces avec créations complètes (id, position, forces, slot) et le mot du générateur par tick ; clés : (tick, id, X, Y, Z, FX, FY, FZ, mot après).
- **Dérivés, jamais collés.** Les attendus à tirages dérivent de l'oracle (D-E0B-8).

## 7. Tests et traces qui bougeraient

**Certains (réécriture ou exclusion levée).**
1. `Support/RunMontage.cs:166-167,235-249` : `IsStubbedSound` (11, 12) et comparaison limitée à l'effet 9. Touche les consommateurs `CompareRows` : `HeroRunTests` (44 tests), `HeroRunArenaTests` (3), `HeroSwimTests` (43 ; `StubbedSounds` 21/6), `HeroDeepWaterWallTests` (9), `StickProbeTests` (14), `TomeOracleTests` (2).
2. `Hero/FlailBounceTests.cs` vers `:620-700` : exclusion du son 11 aux ticks d'atterrissage, `HasLandingEffect`, `AssertStubsAtTheTicksOfTheOracle`. Les tests de dispatch (`Names(Call(...))`) restent valides si les corps réels gardent l'enregistrement `Record(...)` (comme `PlayerGrassCut`).
3. `Hero/HeroAttackTests.cs:40,159-161` : filtre `LandingSound`.
4. `Hero/HeroChargeTests.cs:654-685` : branche verrouillée observée par le bouchon d'atterrissage à `0x2D`.
5. `Hero/HeroJumpTests.cs:262-312` (UJSND) : `Requests == [10]` sur un saut qui atterrit en mode verrouillé ; le son 11 s'ajoute.
6. `Ai/Projectiles/ArrowLifeTests.cs:497-511` : la comparaison du générateur peut être rétablie (gain).

**Probables, à recenser.** Tests où le héros atterrit ou court avec une scène et où le générateur est lu :
- `LegendarySwordArenaTests` (saut tick 1, Carré tick 17, 40 ticks) ;
- `HeroChargeTests` (charge en l'air, `AirStillAnimation` `:554`) ;
- `BombHandsRun`, les autres cas d'`ArrowLifeTests`, `BeannoideLootArcTests`, `OlenBombLidArcTests`, les arcs à `LeverStampedSounds` ;
- les clés pasteurées `0xAFBE9EAC`, `0x24D2C78A` (`HeroChargeTests`) et `0xC81B4C37` (`TurnOrderTests`), qui ne bougent que si leur scénario atterrit ou court.

**Méthode de recensement [INFÉRENCE].** Un compteur de tirages du héros derrière une couture de test, puis une passe complète de la suite avant et après T2b.

**Sûrs.**
- `Intro_RealSoundPlayer_Requests23Sounds…` : la simulation sans tick du héros (`HeadlessIntroSimulation.cs:621`).
- Les traces `docs/hero-trace-389-*` (colonnes de position et d'animation, pas de générateur) et `docs/intro-*` : inchangées [INFÉRENCE].

## 8. Risques

1. **Le générateur bouge** dans tout banc où le héros atterrit ou court avec une scène : 6 tirages à l'atterrissage, 1 par nuage de course, 3 en préparation ou sable. Seule la création réussie tire.
2. **Ordre des tirages.** En file (ADR-0077/0083), le héros tire à l'application, pas avant les autres entités du même tick. Alternative : `CreateNow` (modèle S) pour l'ordre exact. Recommandation [INFÉRENCE] : la file, sauf si le recensement l'exige.
3. **Décalage d'un tick au sol perdu** (UH7/AT8, O-E20-12) : `HeroAttackTests` ignore déjà `on_ground` dans une fenêtre ; le son 11 s'y décalerait aussi.
4. **Tri nuage/héros.** Même coordonnée `100·ay` : l'ordre de dessin dépend de l'égalité ; à valider en jeu, en lien avec D-E20-88 (1).
5. **Garde `id > 0`** obligatoire avant `PlaySfx`, sinon l'id 0 consomme la table anti-doublon et fausse les listes de sons des tests.
6. **Regard.** Utiliser `TickFacing(player)`, pas `AnimationDirection` (écrit en fin d'image).
7. **Z du nuage** : `FloorHeight + 1`. Sur un support d'entité, la convention ±1 est à épingler (invisible).
8. **Trames de 2 ticks** : approximations de position et de regard déjà documentées (D-E20-28).
9. **Sable inaccessible** avant la cape (E20.h2) : preuve par état forcé seulement.
10. **Le thème 3** ajoute en pente 3 un second nuage tous les 8 ticks ; tant qu'il manque, ce sol aura moitié moins de poussière que l'original.

## 9. Questions à l'auteur (défaut : comme l'original)

1. **Silence des pas.** Sur sol ordinaire, Alundra ne fait aucun bruit de pas dans l'original ; seules trois sortes de cases (8 146, 2 195 et 10 331 cases, 53, 12 et 30 cartes ; je n'ai pas leurs noms) donnent un bruit toutes les 16 ticks, et la course un bruit toutes les 8. Garder ce silence ? Défaut : oui.
2. **Poussière de course** : un nuage toutes les 4 ticks derrière Alundra, plus faible dans l'eau et la boue (toutes les 8). Défaut : oui.
3. **Atterrissage** : un bruit plus 3 nuages (une éclaboussure sur les pentes 1, 2 et 4). Défaut : oui.
4. **Ordre de livraison** : la course d'abord, puis l'atterrissage, puis la nage et le sable. Défaut : oui.
5. **Sable** : porter la poussière maintenant (invisible jusqu'à la cape) ou avec la cape ? Défaut : maintenant, testée par état forcé.

Décisions d'ingénierie pour le plan (pas pour l'auteur) : modèle de création (file ou `CreateNow`), lieu des tables, nom de la propriété (`C`, sans renommage), regard de début de tick.

## 10. Chemins

Dossier : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/e2-dust/`

- `bx.py` : aide de désassemblage copiée.
- `tables.py` et `tables.out` : tables de saut et de paramètres.
- `dis_full.txt` : fonction entière `0x8002FB14-0x8003067C`.
- `dis_createeffect.txt`, `dis_playsound.txt`, `dis_shadowpass.txt`.
- `scan_mapbyte.py` et `scan_mapbyte.out` : lecteurs de `+0xA` et appelants de `0x8003BDD8`.
- `census_c.py` et `.out` : octet `C` sur les 483 cartes.
- `census_gp.py` et `.out` : pentes.
- `dust_probe.py` : sonde du pool de slots (22 scénarios).
- `out_probe_all.txt` : sortie de ces 22 scénarios.
- `out_probe_rerun.txt` : deuxième passe de contrôle.
- `out_slopes.txt` et `out_deep.txt` : sorties partielles des pentes et de la nage.
- `sand_probe.py` et `out_sand.txt` : sable.
- `run_all.log` : journal du lancement.
- `oracle/base/` : copie du harnais E20.d.

Les fichiers de la DLL cités sont lus au HEAD (`git show HEAD:...`).