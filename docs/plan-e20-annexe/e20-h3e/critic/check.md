# Critique frais de la découverte h3e (arcs de la bombe)

Le rapport reçu s'arrête à « ## 1 », après la section 10. Les sections « questions à l'auteur » et « chemins » manquent donc. Je les rétablis aux sections 8 et 9.

Je n'ai rien écrit dans le dépôt, commité ni construit. Je n'ai lancé aucun `dotnet`. La DLL se lit uniquement par `git show` ou `git grep` sur `1d3b049f`. Le binaire est `ALUN_CD.EXE` (France), SHA-1 `a705f8da…` revérifié. Les scripts qui importent capstone tournent en `python -B`, car `-I` masque le site utilisateur. Marquage : [FAIT], [MESURÉ], [INFÉRENCE].

## 0. Verdict global

Les faits porteurs du rapport tiennent, sauf quatre erreurs et trois manques de conception. Les quatre corrections sont aux sections 3.1 à 3.4. Les trois manques sont aux sections 4.1 à 4.3. Les deux premiers changent le choix du préréglage et de l'approche des arcs. Le troisième change les mutants proposés.

## 1. Bancs copiés, rejeu, modèles

**Bancs copiés.** Je les ai assemblés depuis l'annexe, pas depuis le dossier de la découverte :
- `e20-h3/bin/run` : machine, `emu.py`, `mips.py`, `interp2.py`, `world.py`, `h3_game.py`.
- `e20-h3/critic/run` : `scen_lib`, `scen_zone`, `my_maps`, `scen_grass`, `scen_herohit`, `scen_hurt_circle`.
- `e20-a362-disc/critic/src` : `k_throw_explode`, `k_w8`, `k_w5_lid`.
- `e20-a362-disc/critic/run/runpy.py` et `e20-h3a/{scen_zone335, sc_grass_placed_pf}`.

J'ai pris ces dossiers parce que ce sont les bancs de la bombe. Je n'ai pas pris ceux de `h4e2` et `h4f1`, qui ajoutent des bibliothèques de tomes inutiles ici. Les fichiers communs avec le banc de la découverte sont identiques (`cmp`). Seul `my_maps.py` diffère : fins de ligne, et lecture de la table des tailles d'opcodes dans une copie extraite de `1d3b049f`. Cette table n'a pas bougé depuis (`git diff --stat` vide).

**Rejeu des clés.** J'ai copié les 9 scripts propres de la découverte (SHA-1 vérifiés contre sa liste) dans un banc à moi. Puis j'ai rejoué ses deux runners deux fois (A et B) :

| Jeu de clés | Fichiers | Résultat |
|---|---|---|
| `run_all` A et B | 45 | identiques entre eux et au manifeste de la découverte |
| `run_extra` A et B | 14 | identiques entre eux et au manifeste de la découverte |
| Rejeux d'annexe | `k_throw_explode`, `k_w8`, `bomb_chain`, `bomb_grass`, `sc_hurt 222` | identiques à l'octet aux fichiers de `e20-h3/` et `e20-h3b/` |

Un défaut de livraison : son `run_extra.sh` ne produit pas `grass_real_m14_free/full.txt`, alors que son manifeste les liste. Il les a lancés à part. Je les ai relancés aussi, identiques.

**Mon désassemblage et mon modèle.** J'ai relu moi-même `0x800407C0..0x800409A4` (capstone) et écrit mon modèle sans reprendre le sien (`c_vec95.py`) :
- Générateur à moi : trois familles de valeurs, indices de type 0 à 15, mot du dernier slot tiré indépendamment, états 0x80000002 et assimilés.
- Résultat sur 2 × 20 000 vecteurs (graines 7 et 8) : 0 écart. Le résultat est à 1 dans 3 436 et 3 245 cas. Couverture 122/122 mots. Aucune écriture hors `Result`.
- Second interpréteur (`mips.Cpu` via `interp2`, écrit séparément de `emu.py`) : 600 vecteurs rejoués par graine, 0 écart.
- Mon premier modèle divergeait sur 20 vecteurs. C'est un défaut de mon modèle, pas du binaire : `size + 1` doit s'enrouler sur 32 bits (`addiu` ne piège pas). Corrigé.
- Mutants de mon modèle : 25 tués sur 29. Les 4 survivants sont équivalents :
  - `status_2_3_signed` : `st ∈ {2,3}` est équivalent à `(st−2) <u 2`.
  - `atkptr_ignored` et `zero_attr_ok` : aucun indice n'a un quartet à 0.
  - `z_unsigned_compare` : `d ≥ 0` dans cette branche, donc même résultat.

## 2. Verdicts sur les faits porteurs

| Fait | Verdict | Preuve |
|---|---|---|
| F1 registre (BombAi, BombLidAi 241-243, E19) | CONFIRMÉ | `NativeSpriteRegistry.CreateForProduction` ; `BombLidAi.cs:SpriteTypes` |
| F2 couverture existante | CONFIRMÉ | `BombWorldTests` : W2 (arène synthétique `BombRun` avec cibles), W4 (`Where(x => x.Sfx != 84)`), W6. `BombHandsWorldTests` W1/W8/W10/W11, `BeannoideGrateArcTests.G116`, `BeannoideLootArcTests`. De plus `HitOpcodesTests.Op95_TheBoundariesOfEachAxis_AreTheOraclesToTheRawUnit` existe et épingle déjà le raw. Les classes n'ont plus le préfixe `Alundra` (R5). |
| F3 aucun mort immédiat sur la 10, 18 cartes à 335 hors chaîne | CONFIRMÉ | Les 45 fiches de réponse 0x40 (`bomb_damage_by_sheet.json`) : aucun placement sur la 10. Carte 14 : 335×7, 392×2, 455×3. Ces trois types répondent 0x40. Seul le Muruta (347) est enregistré, à part le 335. |
| F4 22 événements couvrant la carte, B[8] est le 9e | CONFIRMÉ | Indices 129 à 150, rectangle (0,0)-(51,59). `RunMapEventsPass` ne filtre que par rectangle et `GameplayBlockedMask`. |
| F5 décodage de B[8] | CONFIRMÉ | Mon décodage de 980 à 1129, sauts relatifs recalculés |
| F6 qui lève G215, G712, G714, G713 | CONFIRMÉ | Mon balayage des 483 cartes, tous opcodes, mêmes sites. G215 par 95 B[2]@281 et 242 B[1]@35, baissé par 249. G712 par 246 C[4]@213. G714 par 135 C[6]@1343. Les autres hits sont des coordonnées. Aucune de ces cartes n'est dans la chaîne avant la 10 (la 135 est après). |
| F7 don silencieux, non équipé | CONFIRMÉ (binaire) | `0x80034108` : la table `0x80023234[0x23]` vaut `0x8003420C`, le défaut. Il appelle `0x80033EC8`, soit `0x8004E428` puis `0x8004E530` (compteur +1 si inférieur à la colonne 3, qui vaut 1 pour 0x23). Ni son, ni message, ni équipement. |
| F8 PNJ 34 | CONFIRMÉ | Enregistrement 34 : page de carte 12, C=146, soit C[18] |
| F9 programme de la roche (10 et 14) | CONFIRMÉ | Mon décodage de 6412-6467 et 488-543. `0x4B` redémarre au début du programme. `Wait 24` rend la main au 25e appel, donc la naissance est à P+25 et 0x5B/0x5E à P+26. |
| F10 sémantique de `0x95` | CONFIRMÉ | Origine 24/16/16, tailles 24/16, taille Z = taille X, octet 6 inutilisé. Filtres et recouvrement identiques à mon désassemblage. La DLL (`HitOpcodes.cs` plus `HitPass.AxisOverlaps`) a la même formule. |
| F11 cases de la roche | CORRIGÉ | Voir 3.1 |
| F12 aucun drapeau, aucune case modifiée | CONFIRMÉ | Programmes décodés |
| F13 seule la 10 porte `0x95` et `0x82 0x23` dans la chaîne | CONFIRMÉ | Mon balayage `c_scan95` : un seul site de don dans la chaîne, `(10,B,8,995)` |
| F14 carte 14 | CONFIRMÉ | B[6] (drapeau 1786 = 250 + 6·256), C[2] (−4,−4), D[1] (`0x87 [128,3]`, drapeau, `0x5D`). 1786 n'est lu et écrit que là. |
| F15 réaction du Beannoïde | CONFIRMÉ | Réponse 0x40 donne PV 0 (`Damage.cs:33`). D1 = `HitReaction(5)`, direction `self − hero`. E1 hors registre. |
| F16 herbe | CONFIRMÉ | `BombAi.CheckAndTriggerTileEffect` appelle `TileEffect.Trigger` puis `SpawnRandomLoot(0xFF)` |
| F17 133 / 179 / 27 cases coupables | CONFIRMÉ | Mon comptage, bit 1 de la walkabilité |
| F18, K6 rejeux | CONFIRMÉ | `cmp` |
| K1 zone de la roche | CONFIRMÉ et PRÉCISÉ | Voir 3.2 |
| K2 enfant | CONFIRMÉ | Sommet 18 px, 17 ticks en l'air, passage de `0x8D` 27 à 29 ticks après `0x5E`. Précision en 3.5. |
| K3 lancer contre la roche de la 10 | CONFIRMÉ mais incomplet | Voir 4.1 |
| K4 Beannoïde | CONFIRMÉ | Sorties relues : 65 à K+18, 64 à K+31, 84 et effet 8 et objet type 99 à K+40, libre à K+41. Bords 33/34 et 22/23. Anim 7 : contact à K+20. |
| K5 herbe | CONFIRMÉ (62 blocs, pas 63) | « 62 blocks added, 63 slots in use » |
| Décalage « vu par le programme à K+18 » | CONFIRMÉ | `WorldProxy` fait trois passes globales : 2978 programmes, 3013 horloge, 3037 physique. La boîte est stockée en fin de physique (`TickPhysics`, 1791). L'ordre des slots ne change donc pas le décalage. |
| §3 vecteurs et mutants | CONFIRMÉ | Voir section 1 |
| §4 table de correspondance | CONFIRMÉ, 2 compléments | Voir 4.8 |
| §5 sondes P1-P12 | NON VÉRIFIABLE | La DLL n'est pas exécutée. Je les juge plausibles par lecture, voir 4.9. |
| §7 tests qui bougent | CONFIRMÉ | Voir 5 |
| §8 mutants | CORRIGÉ | Voir 4.3 |
| D1 (« 26 autres cartes ») | CORRIGÉ | 19 cartes autres avec le motif exact 3,3,2,8,8,3, soit 21 avec la 10 et la 14. Deux cartes (12 et 407) ont la variante 5×3. |
| D2, D4 | CONFIRMÉ | |
| D3 (« point d'arrêt ») | NON VÉRIFIABLE | Sur échec, le binaire appelle `0x8003C840` (routine d'impression), puis écrit par un pointeur nul en +0x114/+0x118/+0x11C. Rien ne prouve un arrêt. Sans effet sur le plan, puisque la DLL teste le nul. |

## 3. Corrections

**3.1 Cases de la roche (F11).** Les cases de la roche de la 10 sont (9..11, 27), hauteur 4, mot `0x1001`. Le second jeu est (8..10, 23), pas (9..11, 23), et ce n'est pas la roche. Le rectangle `0x95` couvre les rangées 26 à 28, et le mur occupe la rangée du milieu. Carte 14 : (8..10, 25), hauteur 9 sur un plateau de hauteur 5 (80 px). Cela confirme `0x1001`.

**3.2 Zone exacte de la roche (K1).** Le rapport donne « noyau |dx| ≤ 32 et |dy| ≤ 16 (grille de pas 16) ». C'est un sous-ensemble prudent, pas une erreur. J'ai calculé la grille entière complète à partir des boîtes relatives mesurées sur l'oracle. Je l'ai recoupée avec le vrai handler sur 150 positions aléatoires par carte : 0 écart, boîtes relatives identiques par translation. Les cartes 10 et 14 sont identiques. Rectangles imbriqués, bombe posée au niveau du rectangle, position relative au centre :

| Premier résultat à 1 | Vu par le programme | Nombre de ticks | Zone |
|---|---|---|---|
| K+17 | K+18 | 15 | \|dx\| ≤ 43 et \|dy\| ≤ 27 |
| K+20 | K+21 | 12 | \|dx\| ≤ 49 et \|dy\| ≤ 33 |
| K+24 | K+25 | 8 | dx de −56 à +58 et \|dy\| ≤ 37 |
| K+26 | K+27 | 6 | \|dx\| ≤ 59 et \|dy\| ≤ 39 |
| jamais | — | 0 | \|dx\| ≥ 60 ou \|dy\| ≥ 40 |

**3.3 Préréglage `roche-m10` en tuile (7,27) (§6).** Le héros est blessé par sa propre bombe depuis cette tuile. Voir 4.1.

**3.4 Le rapport suppose partout que le héros reste intact.** C'est faux dès x ≥ 164 sur la carte 10 (voir 4.1).

**3.5 Atterrissage de l'enfant (K2).** « Environ 81 px vers le héros » vaut pour l'est et l'ouest (28 ticks à 3 px). Pour le nord et le sud, l'enfant atterrit à 54 px (héros en (252,456), atterrissage (252,494)). Il est ramassé en vol si le héros est sous sa trajectoire : (252,400), (252,500) et (228,470) sur la 14.

## 4. Manques, contradictions, ajouts

**4.1 Blessure du lanceur, absente des clés K3 (MESURÉ).** J'ai rejoué le K3 de la découverte (même harnais : vrai `MovePlayer`, vraie C62, vraies cases ; héros immobile face à l'est ou au nord, appui de 3 ticks, Rond au tick 4, Carré au tick 50) en ajoutant les PV du héros. Les x et y sont ceux de départ ; le héros avance d'environ 6 px pendant l'appui.

| Approche | Départ du héros | Bombe au repos | Ouverture (vue par le programme) | Héros |
|---|---|---|---|---|
| Carte 10, est, y=440 | ≤ 150 | ≤ 191,34 | jamais | indemne |
| | 151-153 | 192,34 à 194,34 | K+26 (vue K+27) | indemne |
| | 154-160 | 195,34 à 201,34 | K+24 (vue K+25) | indemne |
| | 161-163 | 202,34 à 204,34 | K+20 (vue K+21) | indemne |
| | 164 | 205,00 (contre le mur) | K+20 (vue K+21) | 10→5 à K+27 |
| | 165-170 | 205,00 | idem | 10→5 à K+25 |
| | 174-178 | 205,00 | idem | 10→5 à K+21 |
| | 182-186 | 205,00 | idem | 10→5 à K+18 |
| | ≥ 190 | rebond en arrière | jamais | — |
| Carte 10, nord (x=252, vers le haut) | 468 et 480 | 455,00 | K+17 (vue K+18) | 10→5 |
| | 492 | 464,44 | K+17 | indemne |
| | 498 | 470,44 | K+20 (vue K+21) | indemne |
| | 504 | 476,44 | K+24 (vue K+25) | indemne |
| | ≥ 510 | trop court | jamais | indemne |
| Carte 14, est (y=408, vers l'ouest) | 316 | 274,66 | K+20 (vue K+21) | indemne |
| | 320-328 | 278,66 à 286,66 | K+24 (vue K+25) | indemne |
| | 332 et plus | trop long | jamais | indemne |
| | 300-312 | 274,00 | K+20 (vue K+21) | 10→5 |
| Carte 14, ouest (y=408, vers l'est) | 130-134 | 171,34 à 175,34 | K+24 (vue K+25) | indemne |
| | 138 | 179,34 | K+20 (vue K+21) | indemne |
| | ≥ 140 | 181,00 | K+20 (vue K+21) | 10→5 |
| | ≤ 126 | 167,34 | jamais | indemne |

Les tuiles par défaut produisent donc ceci :
- La tuile (7,27) place le héros en x=180 : il est blessé. Sans la marche de 6 px, la tuile (6,27) (x=156) lance 1 px trop court pour ouvrir. Il faut donc imposer la position au pixel, ou une marche explicite.
- La clé K3 de la carte 14 manquait (le plan S1 la disait « même table avec z = 80 »). Je la fournis ci-dessus.
- Dès que le héros est à moins de 36-41 px de l'explosion, il est blessé. C'est le seuil du rapport lui-même (h3b W6, touché à 17 px) ; il n'est pas propre à la roche.

**4.2 Beannoïdes vivants autour de la roche de la 14 (MESURÉ/FAIT).** Le Beannoïde 0 est en (132,424), à 16 px d'une case de lancer ouest (130,408). Il se réveille et peut mordre le héros (rayon de réveil 4 cases, `BeannoideAi.Tick`). Le 6 en (324,488) est à 5 tuiles de l'approche est : il reste dormant. Les approches est (316-328) sont donc propres ; l'ouest ne l'est pas.

**4.3 Table des mutants (§8) : deux lignes irréalisables (MESURÉ).**
- « Pas de recouvrement négatif +1 (les points de bord de R2) » : aucun arc ne peut le tuer. Sur 11,5 millions de positions de bombe à 1/32 px, le résultat est identique avec ou sans le +1. Seuls les vecteurs au raw le tuent, et ils existent déjà : `HitOpcodesTests.Op95_TheBoundariesOfEachAxis_AreTheOraclesToTheRawUnit`.
- « Masque ignoré (R4 : l'épée ouvrirait) » : l'épée est refusée par le quartet 1 ≠ 4, pas par le masque. Le héros passe le masque 0x808 (indice des flags 0x13234E). La mutation survit tant qu'aucun attaquant à quartet 4 sans bit 0x808 n'est présent. `Op95_TheRectangleAroundTheArmedBeannoid_MaskAndTypeSelectWhoCounts` est le bon tueur.
- « Enregistrement du butin retiré (G1 de la 14, cas avec objet) » : le second témoin K5 n'a pas d'objet pour la graine 0x12345678. J'ai cherché des graines qui en donnent sur la grappe réelle de la 14 (graine posée au tick du statut 3) : 0x12345679 donne le type 101, 0xDEADBEEF le 114, 0x0BADF00D le 99, 0x27182818 le 99. Tous naissent au tick K+21 sur la grappe de 27 cases, aux positions des cases coupées (par exemple (660,680,16)).
- Les autres lignes tiennent : `TypeNibbles[3]` 4→5 rend rouges les arcs de la roche et du couvercle, pas K4/K5/P1/P2 ; dégâts 0x40→0x80 rend rouges B1/B2 ; retrait de E19 rend rouge L1.

**4.4 Effets de bord des drapeaux G215/G712 sur la carte 10 (FAIT).** Pour obtenir le don, l'arc lève G215 et G712. Cela déclenche d'autres programmes de la carte :
- B[2]@573 active l'enregistrement 31.
- B[10]@1336 active l'enregistrement 35.
- B[1]@405 prend la branche 421.
- B[19]@2356 lance la scène du tutoriel : un test d'entité enfant du joueur (la bombe portée ou lancée) dans la zone de cases (26..42, 28..44). Cette zone est à l'est (x ≥ 624 px), loin de la roche (x ≈ 252). Si l'arc déborde, `Player lose control` s'enclenche.

Le rapport n'en parle pas. Aucun effet sur les clés de la roche, mais les arcs doivent rester à l'ouest de la colonne 26 une fois le don fait.

**4.5 L'enfant de la 14 est un cœur moyen (FAIT).** Le sprite 115 donne l'objet 0x55, soit `HeroHeals.MediumHeart` (`ItemEffects.ApplyItem`). R3 (« l'argent +5, message gagné ») ne vaut que pour la 10 (sprite 100, objet 0x46). Pour la 14, l'assertion doit viser les PV. Elle se rapproche du travail de h1 (`HeroHeals` partagé).

**4.6 `ItemTables` requis pour le don (FAIT).** `HandleMapTriggerCommand` renvoie 0 et n'ajoute rien si `_worldContext.ItemTables` est nul (« degraded »). `ArcRun.InventoryTables` lit `((IScriptHost)Proxy).ItemTables`, donc la sonde P1 devrait passer. À afficher en tête de P1.

**4.7 `CameraSway.Instance` est un singleton statique (FAIT).** `WorldProxy.cs:706` renvoie `CameraSway.Instance`. L'hypothèse « sway non branché, saut par la taille » de P5 est donc exclue en production. Mais le sway démarré à P (flag à 1) doit être remis à zéro entre tests (xUnit parallèle). Le précédent A362 (A10) l'utilise déjà.

**4.8 Table de correspondance : deux compléments.**
- L'indice de type 14 vaut 0x03 dans le binaire (comme 10), alors que `HitOpcodes.TypeNibble` renvoie −1 au-delà de 11. Aucun site du corpus ne l'utilise (indices 0 à 11 seulement).
- Le défaut de `0x82` vers `0x80033EC8` est `GetNumberOfItem` puis `AddOneItemIfUnlocked` (colonne 3 de la table des objets). Aucun mot sans membre trouvé.

**4.9 Sondes de la DLL en T0 à ajouter, avec prédiction :**

| # | Sonde | Prédiction |
|---|---|---|
| P13 | PV du héros après le lancer contre la roche de la 10 | Tableau 4.1 : indemne jusqu'à 163, 10→5 dès 164 |
| P14 | Lancer contre la roche de la 14, approches est et ouest | Tableau 4.1 |
| P15 | `ItemTables` non nul dans `ArcRun` | Oui, don = 1 |
| P16 | `CameraSway.Instance` remis à zéro entre tests | À vérifier en isolation |
| P17 | Beannoïde 0 réveillé à l'approche ouest de la 14 | Oui, dormant à l'est |

## 5. Tests existants qui bougeraient

- Les cinq sommes du registre ne bougent pas : aucune clé de registre n'est ajoutée.
- Sans préréglage, rien d'autre ne bouge.
- Avec `roche-m10` : `AllPresetNames`, `TheThirtyFivePresets_AreListed_InTheOrderOfTheTable` (renommé 36, ou 37 si h1 ajoute `heal-m14` avant) et `docs/test-saves.md`. Précédent `olen-m362` : `TestSaves.cs` +5, `TestSavesTests.cs` +32, `docs/test-saves.md` +10, et `ArcRun.cs` +6. Il faut donc prévoir une retouche possible de `ArcRun`, ce qui nuance « aucun code attendu ». Le « aucun code de production » reste [INFÉRENCE] jusqu'aux sondes P1 à P7.
- Les noms de fichiers proposés évitent le préfixe `Alundra` (règle ADR-0075/0080). `check_names.py --rules` n'a pas été lancé : NON VÉRIFIABLE, il lit l'arbre vivant.
- Le rapport cite `AlundraLogicalZWorldTests` ; le fichier s'appelle `LogicalZWorldTests`.

## 6. Risques additionnels

- R-8 Blessure du lanceur (4.1) : l'arc roche couple l'arc 1 et l'arc 4.
- R-9 Beannoïde 0 près de la roche de la 14 (4.2).
- R-10 Effets de bord des drapeaux (4.4).
- R-11 Le butin des herbes dépend de la graine : fixer la graine au tick du statut 3.
- R-12 L'asymétrie 81/54 px de l'atterrissage de l'enfant : asserter en relatif.
- R-13 Le singleton `CameraSway` (4.7).
- R-14 `HeroHeals.MediumHeart`, partagé avec h1 (4.5).

## 7. Défauts de l'original

Aucun défaut avéré nouveau. La bombe blesse son lanceur par conception. La roche rouvrable à l'infini (D1) est probablement une conception : à garder comme l'original. L'échec de `0x8B` non testé est déjà corrigé dans la DLL (test du nul).

## 8. Questions à l'auteur (en termes de jeu, avec défaut)

1. **Depuis où le joueur lance-t-il la bombe contre la roche de la 10 dans le préréglage ?**
   - (a) Tuile (6,27) plus quelques pas à droite : le héros reste à 10 PV, la roche s'ouvre environ 21 à 25 ticks après le début de l'explosion.
   - (b) Tuile (7,27) : le héros est blessé par sa propre bombe (10→5 PV, reculé d'environ 33 px) et la roche s'ouvre quand même.
   - **Défaut : (a).** Un arc de blessure séparé depuis (7,27) couvre (b).
2. **Découpage en une ou deux tranches (carte 10, carte 14) ?** Défaut : deux, comme proposé.
3. **Lever G215 et G712 dans l'arc pour le don ?** Le jeu les lève dans d'autres cartes. Conséquence visible : deux entités de plus apparaissent sur la carte 10 (enregistrements 31 et 35). Défaut : oui.
4. **Roche de la 14 : approche est ou ouest ?** À l'ouest, le Beannoïde 0 se réveille tout de suite et attaque. À l'est, il reste dormant. Défaut : est (316-328, 408).
5. **Enfant de la 14 : vérifier le soin ?** Le cœur moyen soigne au lieu de donner des pièces. Défaut : arc unique « blessure par sa propre bombe, puis cœur moyen », avec une assertion sur les PV (dépendance à `HeroHeals`, voir 4.5).

## 9. Chemins

Tout est sous `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-critic/` :

- `bench/` : mes scripts `c_k1.py`, `c_vec95.py`, `c_k3_hero.py`, `c_scan95.py`, `c_flags.py`, `c_map.py`, `c_dump.py`, `c_grass_seed.py`, et le banc assemblé depuis l'annexe.
- `out/` : sorties de mes scripts (`c_k1_m10.txt`, `c_k1_m14.txt`, `c_vec95_s7.txt`, `c_vec95_s8.txt`, `c_vec95_mut_s7.txt`, `c_k3_hero_scan.txt`, `c_k3_north_scan.txt`, `c_k3_m14_scan.txt`, `c_k3_m14_west_facing_scan.txt`, `c_flags_215_712_713_714.txt`).
- `replay/` : banc de rejeu des scripts de la découverte et leurs deux runners.
- `keys/runA`, `keys/runB`, `keys/extraA`, `keys/extraB` : sorties du rejeu. Manifestes dans `keys/mine_*_manifest.txt` et `keys/disc_*_manifest.txt`.
- `keys/grass_seeds/` : témoins de butin sur la grappe réelle de la 14.
- `head/EventOpcodeSizeTable.cs` : la table des tailles extraite de `1d3b049f`.
- `disc_scripts/` : copies SHA-1 vérifiées des scripts de la découverte.