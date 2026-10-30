# Rapport de lecture h3e : les arcs de la bombe (E20.h3e)

Lecture seule, HEAD de départ `1d3b049f` (le code de la DLL et des tests ne se lit que par `git show` et `git grep` sur ce commit). Binaire `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58` vérifié. Rien n'a été écrit dans le dépôt, aucune construction ni aucun test lancé. Seuls mes propres processus Python ont été arrêtés : la suite de l'exécutant (`e20-h1/t1/suite/part.sh`) tournait pendant mes mesures et n'a pas été touchée.

Étiquettes : [FAIT] vu dans le binaire, les données ou le code, avec la source ; [MESURÉ] sorti de l'oracle (le vrai code MIPS du binaire rejoué) ; [INFÉRENCE] déduit.

**Bancs copiés.** J'ai copié `e20-h3/bin/run` (qui contient `h3_game`, `sc_*`) et lui ai ajouté `scen_lib`, `scen_zone` et `my_maps` de `e20-h3/critic/run`, les `k_*.py` de `e20-a362-disc/critic/src`, ainsi que `scen_zone335.py` et `sc_grass_placed_pf.py` de `e20-h3a`. Les fichiers communs aux deux bancs sont identiques (`cmp`). Je n'ai pas pris le banc de `e20-h4f1` ou `e20-h4e2` : il ajoute des bibliothèques de tomes dont la bombe ne se sert pas.

## 0. Réponse courte et découpage proposé

1. **Les arcs 3 (herbe) et 4 (blessure par sa propre bombe) sont déjà épinglés** par `BombWorldTests` (`W4_*`, `W6_*`) et `BombHandsWorldTests` (`W1`, `W8`, `W10`, `W11`), avec des clés du binaire. Ce qui manque est mince : le butin des cases coupées sur des cases réelles, et un témoin sur carte réelle.
2. **L'arc 2 (Beannoïde, un coup) est à moitié épinglé.** `W2_*` fixe le premier contact, la vie 9→0 et un seul changement de vie. La mort entière après le coup de bombe n'est pas assertée : sons 65, 64 et 84, effet 8, butin. L'IA du Beannoïde est portée (E14.a1b : A1, C1, D1 enregistrés, E1 = `DestroyEntity(e, -1)`), donc cet arc **ne relève pas du thème 4**.
3. **L'arc 1 (carte 10) est entièrement neuf.** Aucun test ne charge le programme B[8], le don, ni la roche `0x95`. Trois découvertes changent la forme de la tranche :
   - La carte 14 (arène des Beannoïdes) porte **sa propre roche `0x95`** (enregistrement 14, rectangle (8, 24, 5)) et **son propre couvercle 243** (enregistrement 24, drapeau 1786).
   - Le don de la carte 10 exige G215 et G712 levés. Aucune carte de la chaîne ne les lève : elles sont posées par les cartes 95, 242 et 246.
   - La roche est un mur de classe B (cases mot `0x1001`). Une bombe jetée dessus ne l'ouvre que depuis une zone étroite (voir K3).
4. **Découpage proposé : deux tranches, aucun code de production attendu.** Elles sont écrites dans le style d'A362, c'est-à-dire un arc de test seul, avec les mêmes arrêts.
   - **h3e1 — la carte 10** (« Overworld 2,1-10 ») : le don, la roche, l'enfant de la roche (un butin de 5 pièces), plus un témoin de blessure. Elle ajoute éventuellement un préréglage `roche-m10`.
   - **h3e2 — la carte 14** (« Overworld 3,1-14 ») : le Beannoïde en un coup, le couvercle 243, la roche de la 14, l'herbe réelle avec butin. Le préréglage `bombe-m14` existe déjà.
   - Prérequis : aucun qui ne soit déjà livré (h3a, h3b, E20.e0c, E20.c1b, E19). Dépendances de théme 4 : aucune pour ces arcs. En revanche les types 392 (×2) et 455 (×3) de la carte 14 meurent d'un coup de bombe mais n'ont pas d'IA native portée : un arc qui s'appuierait sur eux relèverait d'E14.
5. **Pas de test rouge avant** : tous les gestionnaires existent. Comme A362, l'ordre garde « la table des ticks écrite d'avance avant la première exécution ». Le rouge vient de la preuve de retrait (mutants, §8).

## 1. Faits numérotés

### Cadre et couverture existante

- **F1** [FAIT] h3a (ADR-0100) et h3b (ADR-0103) sont faites. `NativeSpriteRegistry.CreateForProduction` appelle `BombAi.Register` (C62, D30, E12) et `BombLidAi.Register` (E19 pour les types 241 à 243). Source : `Alundra/Ai/NativeSpriteRegistry.cs`.
- **F2** [FAIT] Couverture par arc, tests au `1d3b049f` :

| Arc | Déjà couvert | Manque |
|---|---|---|
| Herbe | `BombWorldTests.W4_*` : 5 cases à K+18 et K+21, effets 2, sons 31, tirages du générateur, banc synthétique (colonnes 8-12, lignes 10-14) | Le son 84 et les objets lâchés sont **exclus de la clé** (le banc de l'oracle n'avait pas les enregistrements de butin). Pas de carte réelle. |
| Blessure | `BombWorldTests.W6_*`, `BombHandsWorldTests.W1, W8, W10, W11`, `HeroHurtCarryTests.B3`, `HeroInjuryTests` | Rien de neuf, sauf un témoin sur carte réelle. |
| Beannoïde | `W2_*` (grille et balayages de `zone_335.txt`, 2 et 3 ticks par image), `BeannoideGrateArcTests.G116` (épée, carte 116 : D1 à H+1, statut 4 à H+23, recyclé à H+24), `BeannoideLootArcTests` (épée, carte 14 : butin de type « lâché », son 84, argent +10) | La mort après un coup de bombe : sons, effet 8, butin. |
| Carte 10 | Aucun | Tout. `HeroJumpArcTests.A10J`, `EntityContactArcTests.TA10v` et `TB9` chargent déjà la carte 10 avec `ArcRun` (zone « Overworld », monde « Overworld 2,1-10 »). |

- **F3** [FAIT] La carte 10 n'a aucun placement de fiche à mort immédiate (types 25, 100, 104, 247, 254, 256 à 302 : villageois et décor). La carte 14 en a trois : 335 (×7, porté), 392 (×2) et 455 (×3) (non portés). Sources : `out/scan_type335.txt` et le recensement fait pour ce rapport. Les 18 cartes à Beannoïdes sont toutes hors de la chaîne de 30 cartes.

### Arc 1a : le don de la bombe (carte 10, B[8])

- **F4** [FAIT] La carte 10 « Overworld 2,1-10 » a 22 événements de carte (`SpriteInfo/MapEvents`) qui couvrent tous la carte entière (0,0)-(51,59). B[8] est donc un automate qui tourne à chaque tick libre. Source : `out/map10_dump.txt`, et `WorldProxy.RunMapEventsPass` (`WorldProxy.cs`, `RunMapEventsPass` / `BuildMapEvents`).
- **F5** [FAIT] Décodage de B[8], octets 980 à 1131. Les sauts sont relatifs sur 16 bits signés (`EventProgramRunner.FlagBranch`).

```
980  si G714 levé -> 1096 (autre mode, change de carte vers 137)
985  si G215 baissé -> 1129 (fin)
990  si G712 baissé -> 1129 (fin)
995  0x82 [35]  donner l'objet 0x23 (la bombe)
997  activer l'enregistrement 34
999  si G713 baissé -> 1013 ; sinon déplacer l'enregistrement 34
1013 la boucle d'attente (drapeaux locaux 44 et 46, zone (27,27)-(40,40))
```

  Le don a donc lieu quand **G215 est levé, G712 levé et G714 baissé**. Il est répété à chaque chargement de la carte tant que ces drapeaux tiennent : le résultat du `0x82` n'est pas testé, et c'est inoffensif puisque le maximum est 1.
- **F6** [FAIT] Qui lève ces drapeaux. Balayage des 483 cartes, `out/scan_flag_operands_any_opcode.txt` :
  - **G215** : `Flag on` carte 95 B[2] pc 281 et carte 242 B[1] pc 35 ; `Flag off` carte 249 B[1] pc 133.
  - **G712** : carte 246 C[4] pc 213.
  - **G714** : carte 135 C[6] pc 1343.
  - **G713** : fin du dialogue C[18] de l'enregistrement 34 (cartes 10 et 331).

  Aucune de ces cartes sauf la 135 n'est dans la chaîne, et la 135 vient **après** la 10 dans l'ordre de la chaîne. Le don est donc **inatteignable dans la chaîne portée** : l'arc doit lever G215 et G712 lui-même, comme A362 lève G248. La carte 331 recopie B[8] et la roche.
- **F7** [FAIT] Le don est **silencieux**. B[8] n'a ni dialogue ni son. Le binaire `0x80034108` (`HandleMapTriggerCommand`) n'appelle que des fonctions de monnaie, d'objet, de vie et de magie (`0x8004DFD8`, `0x8004E6EC`, `0x800333AC`, `0x80032F84` et autres) : aucune fonction d'affichage. La DLL (`EventProgramRunner.HandleMapTriggerCommand`) ajoute l'objet par `AddOneItemIfUnlocked` sans message. [INFÉRENCE] pour la branche par défaut, lue comme « ajouter à l'inventaire ». Le don **ne l'équipe pas** sur le Rond (voir P1).
- **F8** [FAIT] L'enregistrement 34 est un PNJ (page de carte 12, (60, 96)). Son C[18], les dialogues 146 à 151, est une scène à part, hors du don.

### Arc 1b : la roche secrète `0x95` (cartes 10 et 14)

- **F9** [FAIT] La roche de la carte 10 : enregistrement 104 (bloc invisible, sprite global 25, (252, 440), Height 20 donc z de naissance 160 px) et son programme C[75] (octets 6412 à 6467). Même programme sur la carte 14 : enregistrement 14, C[14] (octets 488 à 543).

```
6413 0x2B   Clear ClassA
6414 0x62   [98,128,0,1]  flags |= 0x100 = Gravity  (le bloc retombe et se pose sur la roche)
6418 0x95   [149, 9,26,0, 3,3,2, 8,8, 3]   (carte 14 : [8,24,5, 3,3,2, 8,8, 3])
6428 0x4B   si faux, redémarrer
6429 0x8E   [12,12,6,2]  secousse de caméra
6434 0x37   Wait 24     (25 ticks)
6436 0x8F   fin de la secousse
6437 0x8B   [128, 105]  naissance de l'enregistrement 105 à la position du bloc (carte 14 : 23)
6446 Break
6447 0x5B   [137,1,96]  l'enfant : animation 1, direction vers le héros
6451 0x5E   [137,0,32]  ForceZ = 0x200000
6455 Break
6456 0x8D   [137] ; 0x04 -3   boucle tant que PosZ > terrain + 1
6461 0x59   [137,0]  animation 0 ; 6464 fin
```

  - Le code de recherche 137 = `0x89` = fonction 9 de `EntitySearchService` : les entités dont `ParentEntity` est l'entité de référence. C'est l'enfant né par `0x8B`.
  - Le masque `0x0808` = ClassB (`0x08`) ou ClassC (`0x800`).
  - L'enfant est le sprite global 100 (carte 10) ou 115 (carte 14), un objet ramassable posé : `type − 0x1E` donne les objets `0x46` (5 pièces) et `0x55`. `PickupAi` couvre ces deux types (31 à 118 sauf 72).
- **F10** [FAIT] Sémantique binaire de `0x800407C0`, relue au désassemblage et comparée à `HitOpcodes.cs` :
  - Origine x = `v1`×24, y = `v2`×16, z = `v3`×16 px ; tailles x = `v4`×24, y = `v5`×16, **z = la taille en x**. Carte 10 : origine (216, 416, 0), 72×48 px. Carte 14 : (192, 384, 80), mêmes tailles.
  - Filtres : statut ∈ {2, 3}, `+0x20 == 0`, `+0x6C & masque ≠ 0`, boîte de coup `+0x1D4 ≠ 0`, attaque `+0x1C8 ≠ 0` et octet ≠ 0, `(octet & 0xF)` égal à l'octet entier `0x80098FA4[idx]`.
  - Recouvrement : si d ≥ 0 alors d < taille, sinon (−d) < taille de l'attaquant + 1.
  - La boîte lue est la boîte **mémorisée** (`+0x1FC` à `+0x21C`). Ses tailles sont **moins un** en brut et sa hauteur au repos vaut +1 brut : mesuré dans `k_rock95` (largeur 1835007 = 28<<16 − 1, z brut = 1). Mon premier modèle l'ignorait et divergeait aux bords négatifs : le modèle corrigé a 0 écart.
- **F11** [FAIT] Les cases de la roche sont `Walkability 1` et `GroundProperty 16`, soit le mot `0x1001` : un mur « de classe B ».
  - Carte 10 : cases (9..11, 27) et (9..11, 23), hauteur 4 (64 px).
  - Carte 14 : cases (8..10, 25), hauteur 9 (144 px), sur un plateau de hauteur 5 (80 px).
  - Source : `out/map10_dump.txt`, `out/map14_dump.txt`, et l'inspection des cases.
- **F12** [FAIT] Le programme de la roche **ne pose aucun drapeau** et la bombe ne modifie aucune case. L'enfant naît à chaque ouverture et rien ne retient que la roche a été ouverte (voir D1).
- **F13** [FAIT] Les cartes ne contiennent aucune autre roche à portée de la chaîne : la carte 10 est la seule de la chaîne qui porte `0x95` et `0x82 0x23`.

### Arc 2 : le Beannoïde (carte 14) et le couvercle

- **F14** [FAIT] Carte 14 : 7 Beannoïdes (enregistrements 0 à 6, page 79), le couvercle 243 (enregistrement 24, absent au chargement), la roche (enregistrements 14 et 23), une cuvette de pot magique (type 409, enregistrement 18) et 3 cases d'herbe en grappe.
  - **Le couvercle** : B[6] l'active tant que le drapeau 1786 est baissé. Son C[2] le décale de (−4, −4). Son D[1] teste `0x87 [128,3]`, lève 1786 et pose le statut 3 par `0x5D` (pas `0x19`). E19 (h3a) le détruit alors, avec le son `0xE6` et l'effet 11.
  - Le drapeau 1786 n'est lu que par B[6] : un couvercle détruit ne revient pas.
- **F15** [FAIT] Les ordres pour les dégâts de la bombe sur la fiche 335 : réponse `0x40` donc PV 0 (`Damage.ComputeNewHp`, `kind == 0x40`). L'entrée D1 est `EnemyHelpers.HitReaction(entity, 5, context)` : animation 5 et direction **opposée au héros**, pas à la bombe (`self − hero`). Le recul mesuré va donc vers le « loin du héros », même si la bombe est de l'autre côté.

### Arc 3 : l'herbe

- **F16** [FAIT] `BombAi.CheckAndTriggerTileEffect` appelle `Alundra.Cells.TileEffect.Trigger` (E20.e). Pour chaque case coupée dans l'ordre : l'effet global (octet 9 de l'en-tête = 2), le butin `LootDrop.SpawnRandomLoot(code 0xFF)` (1 ou 2 mots du générateur, son 84 si un objet naît), le son 31.
- **F17** [FAIT] La carte 14 a 179 cases coupables, dont **27 en grappe** autour du centre (28, 43), à trois colonnes du préréglage `bombe-m14` (31, 43, 1) ; la carte 10 en a 133. Sur la chaîne de 30 cartes, 10 est la seule qui ait des buissons et un don de bombe.

### Arc 4 : la blessure par sa propre bombe

- **F18** [MESURÉ] Les clés de h3b rejouent **à l'octet** depuis ma copie : `k_throw_explode` (le lancer vers le bas blesse Alundra à K+31, PV 10→5, état `0x31`, le sud est touché à 23,5 px ou moins), `explode_in_hands`, `sc_hurt 222`, `bomb_chain`, `bomb_grass`. Aucun besoin de nouvelle clé. Comparées avec `cmp` aux fichiers de l'annexe.

## 2. Clés de l'oracle produites

Tout se lance depuis `bench/` (`python -B`). Deux exécutions complètes donnent le **même manifeste** : `keys/runA` et `keys/runB` (45 fichiers, `MANIFEST.md5` identique), `keys/extraA` et `keys/extraB` (15 fichiers, identiques). Dans les tables, K désigne le tick du statut 3 de la bombe. La convention de lecture est celle de la roche : le résultat lu après le tick t est ce que voit le programme du tick t + 1.

### K1 — la bombe contre la roche, zone d'ouverture (`k_rock95.py`)

Le vrai `0x800407C0` est appelé après chaque tick sur les opérandes de la carte, pour une bombe née posée en statut 3.

| Centre de la bombe | Premier résultat 1 (K+) | Nombre de ticks à 1 | Vu par le programme à |
|---|---|---|---|
| au centre du rectangle (252, 440) | 17 | 15 (K+17 à K+31) | K+18 |
| noyau \|dx\| ≤ 32 et \|dy\| ≤ 16 (grille de pas 16) | 17 | 15 | K+18 |
| bande intermédiaire | 20 | 12 | K+21 |
| bord (dx de 55 à 58, dy de 35 à 37) | 24 | 8 | K+25 |
| bord extrême (dx ±59, dy ±38 et ±39) | 26 | 6 | K+27 |
| dehors (\|dx\| ≥ 60, \|dy\| ≥ 40) | jamais | 0 | — |

Les cartes 10 et 14 donnent exactement les mêmes écarts : la hauteur 80 de la 14 est correctement traitée. Les 351 points (grille de 117, balayages en axe de 102, balayage au pixel autour des quatre bords de 32) par carte sont reproduits par mon modèle sans écart (`model_rock.py`). Le résultat reste à 1 pendant les 15 ticks de boîte et retombe à K+32 : la boîte mémorisée reste en place, mais `+0x1D4` s'éteint.

### K2 — l'enfant de la roche (`k_hop.py`, `k_child.py`)

Cases réelles de la carte, nouvelle position du bloc posé sur la roche, résolveur réel `0x8003CFC8` mode 3, `ForceZ 0x200000`, test de `0x8D` à chaque tick.

| Fait | Valeur |
|---|---|
| Saut isolé (sprite 100 ou 115) | sommet 18 px, 17 ticks en l'air, posé au tick 17 |
| `0x8D` passe | 28 ticks après le `0x5E` pour les cas est et ouest (27 à 29 pour les autres) |
| Atterrissage | à environ 81 px du centre de la roche, vers le héros : x = 171 pour un héros en 200, x = 333 pour un héros en 300 (carte 10) ; x = 147 et 309 (carte 14, sol à 80) |
| Héros juste au sud (252, 500) ou à 228, 470 (carte 14) | l'objet atterrit sur lui et est ramassé : statut 0 |

La direction `96` de `0x5B` vaut « vers le héros » (mode 3 du résolveur, `0x8003D034`) : l'enfant saute **vers le joueur**.

### K3 — la bombe jetée contre la roche de la 10 (`k_rock_throw.py`)

Vrai MovePlayer, vrai C62, cases réelles, héros face à l'est (puis au nord), Rond au tick 4, Carré au tick 50. K = tick 246.

| Héros (carte 10, y = 440, vers l'est) | Bombe au repos | 0x95 vu par le programme |
|---|---|---|
| x = 150 | 191,34 (3 px trop court) | jamais |
| x = 154 à 158 | 195,34 à 199,34 | K+25 |
| x = 162 | 203,34 | K+21 |
| x = 166 à 186 | **205,00** : contre la face ouest de la roche | K+21 |
| x = 190 à 206 | **rebondit en arrière** (166,75 à 158,75) | jamais |

Au nord, depuis (252, y) : hero y = 468 à 492 donne une bombe au pied sud de la roche (455 à 464,44), vue à K+18 ; y = 462 rebondit, y = 498 vue à K+21. Dans tous les cas la bombe **ne explose pas au contact** : les coins restent à 215,5 px, hors de la case. Elle attend la fusée entière (K = tick 246) puis explose. La règle C62 « explosion sur place au pied d'un mur de classe B » demande un coin dans la case et ne s'applique donc pas à la roche approchée de face.

### K4 — le Beannoïde sous la bombe, mort entière (`k_bean_bomb.py`)

Beannoïde (page 79 de la carte 14) posé à (300 + dx, 300 + dy), bombe posée en (300, 300), vie 9, statut 3 de la bombe au tick 4. Les butins sont installés (sprites 99 à 102, 111, 114 à 116).

| Événement | Tick de l'oracle | Relatif à K |
|---|---|---|
| Statut 3 de la bombe, animation 1 et son 46 | 4 ; 5 | K ; K+1 |
| Premier contact (`+0x224`), 3 étincelles (effet 9), 9 tirages (24D2C78A → 5AAD3C51) | 21 | K+17 |
| D1 : vie 9→0, animation 5, octet mourant `+0x277` = 1, **son 65**, recul de (+2,12 ; +1,41) par tick | 22 | K+18 |
| Animation 7 | 26 | K+22 |
| Animation 6, drapeau `0x40`, **son 64** | 35 | K+31 |
| Statut 4 : **son 84**, **effet 8** attaché, **un objet né** (type 99 = pièce de 1, genre « lâché », à la position du Beannoïde) | 44 | K+40 |
| Case libre | 45 | K+41 |

Variantes : bords de la zone \|dx\| = 33 touché, 34 indemne ; \|dy\| = 22 touché, 23 indemne ; aux bords le contact vient à K+26 et le statut 4 à contact + 23, recyclé à contact + 24 (invariants). Mort aussi en un coup quelle que soit l'animation du Beannoïde au moment de l'explosion (0 repos, 1 marche, 3 coup de tête, 4 réveil, 7 blessé), contact de K+17 ou K+20. **Même chronologie que l'épée** (D1 à H+1, statut 4 à H+23, recyclé à H+24 avec H = contact), mais en un seul coup au lieu de cinq de 2.

### K5 — l'herbe avec butin (`k_grass_loot.py`, `k_grass_real.py`)

| Clé | Résultat |
|---|---|
| Banc synthétique 5×5 (comme `W4`), butin installé | Mêmes coupes que h3a : 1 case à K+18 (1 tirage), 4 cases à K+21 (5 tirages). **Nouveau** : à K+21 le butin de la 4ᵉ case fait naître un objet de type 100 (pièce de 5), son 84 avant son 31, position (276, 216). Son statut « lâché » = 1. |
| Table pleine (63 blocs ajoutés) | Mêmes coupes et mêmes tirages, **aucun objet né**, sons 31 seuls : la naissance échoue sans conséquence |
| Cases réelles de la carte 14, grappe 27 cases, bombe en (684, 696) | 4 cases coupées : (28,43) à K+18, puis (27,42), (27,44), (29,42) à K+21 ; effets 2 à z = 16 ; tirages 1 et 3 ; pas d'objet pour ce germe |

### K6 — rejeux (`keys/replay`, `keys/runA/replay_*`)

`k_throw_explode`, `k_w8`, `sc_hurt 222`, `bomb_chain`, `bomb_grass` : **identiques à l'octet** aux fichiers de `e20-h3b/` et `e20-h3/bin/results/scenarios/`.

### Interruptions, bords, table pleine

- **Interruptions** : la bombe est gelée avec le menu (garde `& 0x48`, h3 critique A1) et le programme de la roche aussi (le compteur de 25 ticks s'arrête avec le monde). Un changement de carte efface tout : la roche repart de zéro, sans drapeau. Un verrou de contrôle annule la bombe portée (h3b W5).
- **Bords** : zone de la roche (K1), zone de coup du Beannoïde (K4), la bombe qui rebondit (K3).
- **Table pleine** : K5 pour le butin. Pour l'enfant de la roche, une table pleine fait échouer `0x8B` : le binaire plante au point d'arrêt, la DLL teste le nul (documenté dans `SpawnEntityNextToEntity`). Alors `0x8D` répond 0 (aucune entité trouvée) et le programme boucle sans fin, sans effet visible.

## 3. Vecteurs sur le vrai code et modèle à zéro écart (`vec95.py`)

La tranche n'a pas de gestionnaire neuf. Le « gestionnaire » de l'arc est le vrai `0x800407C0` (déjà porté par E20.c1b K4, dont les vecteurs ne couvraient que la boîte du héros). Mon modèle est écrit **à partir du désassemblage**, pas de la DLL.

- **20 000 vecteurs, graine 95 et graine 96 : 0 écart** entre le vrai code et le modèle. 8 457 et 8 378 résultats à 1. Aucune écriture hors du résultat, et 122/122 instructions couvertes de `0x800407C0` à `0x800409A4`. Les mondes sont aléatoires : 1 à 7 entités, statuts 0 à 5 et −1, bloquée ou non, masques variés, boîtes près des bords entiers ou en brut (frontière de taille −2 à +1), octets d'attribut variés.
- **Mutants du modèle : 19 tués sur 22.** Les trois survivants sont équivalents :
  - le raccourci « masque zéro » (tout masque nul répond 0 de toute façon) ;
  - le test du pointeur d'attaque nul (la valeur 0 de l'octet l'exclut déjà) ;
  - le test « attribut zéro » (aucun index n'a un quartet bas à 0).

  Les 19 tués comprennent le mur de classe (unité 24→16), le statut {1,2}, le quartet complet, l'élargissement de +1 sur les côtés négatifs de x, y et z, la taille en z prise sur y, le z ignoré, la taille y moins 1 (tué par les 87 vecteurs aux frontières brutes que j'ai ajoutés). Sortie : `keys/runA/vec95_mutants_s95.txt`.

## 4. Table de correspondance : mots du binaire vers membres de la DLL

| Mot du binaire | Membre de la DLL | Remarque |
|---|---|---|
| `0x800407C0` opérandes, `0x80098FA4[idx]` | `HitOpcodes.AnyAttackerInRectangle`, `HitOpcodes.TypeNibbles` | index 8, 9, 11 ne correspondent jamais |
| entité `+0x10`, `+0x20`, `+0x6C` | `Status.IsActive()`, `BlockedByEntity`, `Flags` | |
| `+0x1D4`, `+0x1C8` (octet au pointeur) | `HasFrameBox`, `CurrentAttack.Attribute` | |
| `+0x1FC/200/204`, `+0x214/218/21C` | `HitBoxX/Y/Z`, `CollisionWidth/Depth/Height` | Z DLL = binaire − 1 (ADR-0026) ; tailles = taille − 1 brut |
| état `+0x2C` (Result) | `EventProgramState.Result` | |
| `0x4B [75]` redémarrage | `state.Parameters[0] − state.CodeIndex` | |
| `0x8B`, `ParentEntity` (code de recherche 137 = fonction 9) | `SpawnEntityNextToEntity`, `EntitySearchService` cas 9 | à vérifier par P6 |
| `0x5B` + `0x8003CFC8` mode 3 | `TurnMatchingEntities`, `ResolveDirectionFromParam` | direction vers le héros |
| `0x5E` : `+0xB8` = (v2 \| v3<<8)<<8 | écriture de `ForceZ` | le premier tick lit 262144 (le moteur divise) : à vérifier en DLL par P7 |
| `0x8D` : `PosZ ≤ terrain + 1` brut | `PosZ <= TerrainHeight + 1` | identique (`case 0x8D`) |
| `0x8E`, `0x8F` | `CameraSway` (ou saut par la taille s'il n'est pas branché) | à vérifier par P5 |
| `0x82 [35]`, `0x80034108` | `HandleMapTriggerCommand`, `AddOneItemIfUnlocked` | aucun message |
| pickup posé : `+0x274 == 0` | `PickupAi.KindPlaced` | enfant 100 et 115 : types 31 à 118 hors 72 |
| `+0x274` de la bombe (fusée), `+0x277` du Beannoïde | `BombAi.Fuse` (octets 0 à 3), `Bytes[3]` | |
| cases `(gp<<8 \| wk) & 0x1001 == 0x1001` | mots des coins dans `BombAi.Tick` (`readCorners`) | le mur de classe B |
| drapeaux G215, G712, G714 | `GameState` : `ArcSpec.Flags` (les entiers 215, 712, 714) | |

**Aucun mot sans membre trouvé.** Les points à confirmer sont ceux marqués « à vérifier » : ce ne sont pas des manques de nom, mais des lectures dont la DLL doit prouver l'égalité.

## 5. Sondes de la DLL à faire en T0, avec leur prédiction

| # | Sonde | Prédiction |
|---|---|---|
| P1 | `ArcRun` carte 10 avec `Flags` = {215, 712} : à quel tick tourne `0x82 [35]` de B[8] ? | au premier tick libre (≤ 3 après l'arrivée), Result 1, un seul exemplaire de l'objet 35, pas de son, pas de dialogue, **pas équipé** au Rond ; rechargé : Result 0 |
| P2 | trois arcs négatifs : G714 levé, G215 baissé, G712 baissé | pc 995 jamais atteint |
| P3 | `HitOpcodes.AnyAttackerInRectangle` contre les 351 points de K1 par carte, bombe née par l'interface | 0 écart ; le seul risque est la convention Z+1 (ADR-0026) sur le plateau de la 14 |
| P4 | le bloc 104 (et 14) après chargement : `Gravity` posé, se pose sur la roche | z = 64 px (carte 10), 144 px (carte 14) en quelques ticks, sans traverser la roche |
| P5 | `CameraSway` branché dans `ArcRun` ? | s'il l'est : démarré au tick P, arrêté à P+25 ; sinon saut par la taille, sans effet sur les ticks |
| P6 | l'enfant : `SpawnEntityByRecordId(…, 105)` pose `ParentEntity` = le bloc | le code 137 doit trouver l'enfant ; sinon `0x5B`, `0x5E` et `0x8D` n'ont aucune cible |
| P7 | saut de l'enfant : `0x5E` à P+26, `0x8D` vrai à P+26+28 environ | 17 ticks en l'air, sommet 18 px, atterrissage à environ 33 px du bloc (vers le héros) ; marge ± 1 tick |
| P8 | cases de la roche dans le magasin de cases de la DLL | mot `0x1001` pour (9..11, 27) de la 10 et (8..10, 25) de la 14 |
| P9 | bombe jetée contre la roche (K3, par la vraie manette) | mêmes repos et mêmes ticks que la clé, rebond au-delà de x = 190 |
| P10 | carte 14 : le couvercle apparaît à B[6], toucher par la bombe = A362 (D[1], 1786, statut 3, puis E19) | détruit un tick après le statut 3, son `0xE6`, effet 11 ; rechargé : pas de couvercle |
| P11 | Beannoïde sous la bombe : `HitReaction`/`ComputeNewHp` puis `DestroyEntity(e,-1)` | K4 tel quel ; l'objet « lâché » naît à K+40 |
| P12 | herbe réelle de la 14 : `TileEffect.Trigger` + `LootDrop` sur les cases réelles | 4 cases, mêmes tirages que K5 (1 puis 3) |

## 6. Ce que doivent faire les tranches

**Périmètre commun** : aucun code de production attendu (comme A362 : arcs de test seul), pas d'ADR sauf si une sonde révèle un manque.

- **Clés de registre** : aucune. Les cinq sommes (`NativeSpriteRegistryTests`, `LiftableAiRegistrationTests.R1`, `ChargedArrowAiTests.C2`, `WaveSwordLifeTests.V3`, `BallFlamesTests.M3`) **ne bougent pas**.
- **Entrées de `PlayerManager`** : aucune ; la `0x23` est déjà en place (h3b).
- **Fichiers neufs proposés** (noms à contrôler par `check_names.py --rules`) :
  - `Alundra.Tests/Arcs/BombGiftAndRockMap10ArcTests.cs` pour h3e1 ;
  - `Alundra.Tests/Arcs/BombArenaMap14ArcTests.cs` pour h3e2 ;
  - un fichier d'aides commun `Alundra.Tests/Arcs/BombRockKeys.cs`, au besoin ;
  - l'annexe `docs/plan-e20-annexe/e20-h3e/` ; une section **§1.30.4c** du plan.
- **Préréglage** : h3e1 peut ajouter `roche-m10` dans `Alundra/SaveGames/TestSaves.cs` et `docs/test-saves.md`. Case proposée : la carte 10, tuile (7, 27, 0). Elle est au sud-ouest de la roche à x = 168..191, y = 432..447 : d'où le lancer vers l'est depuis x ∈ [152, 188] ouvre la roche. G215 et G712 levés. La carte 14 a déjà `bombe-m14`.

### h3e1 — tests (carte 10)

- **G1** le don (P1), **G2** à **G4** les trois négatifs (P2), **G5** le rechargement.
- **R1** le bloc se pose sur la roche (P4).
- **R2** la table des ticks de l'ouverture, écrite d'avance : P = K+18 (au pied nord, y = 468 à 492), K+21 (au pied ouest, x = 166 à 186) ou K+25 (x = 154 à 158) ; sway à P ; naissance de l'enfant à P+25 ; `0x5B` et `0x5E` à P+26 ; `0x8D` à P+54 environ.
- **R3** le héros prend l'enfant : l'argent +5, message « gagné ».
- **R4** négatifs : un coup d'épée sur la roche ne l'ouvre pas ; une bombe à 60 px ne l'ouvre pas ; un lancer depuis x ≥ 190 rebondit et n'ouvre rien.
- **R5** la roche se rouvre à chaque chargement : [INFÉRENCE], à prouver.

### h3e2 — tests (carte 14)

- **B1** le Beannoïde (enregistrement 1) placé par le banc à l'endroit d'atterrissage : K4 entier (ticks relatifs à K ; sons 65, 64, 84 ; effet 8 ; objet « lâché » à la position de mort) ; **B2** les bords de zone sur la carte réelle ; **B3** les six autres Beannoïdes non touchés à plus de 34 px.
- **L1** le couvercle (P10) ; **S1** la roche de la 14, même table avec z = 80 et l'enfant 115 ; **G1** l'herbe (P12, avec la clé de K5 comme second témoin) ; **H1** un témoin de blessure (optionnel).

## 7. Tests existants qui bougeraient (liste prédite)

- **Sans préréglage** : aucun test existant ne bouge.
- **Avec `roche-m10`** : `TestSavesTests.TheThirtyFivePresets_AreListed_InTheOrderOfTheTable` (renommé, 36 ; ou 37 si h1 ajoute `heal-m14` avant) et les lignes de données de ses théories, comme pour `olen-m362`. Sa dépendance à l'ordre d'exécution avec h1 est à coordonner.
- **Les cinq sommes du registre** : inchangées (aucune clé ajoutée).
- **`AlundraLogicalZWorldTests` Z4 et Z7** : inchangés (h3b les a déjà adaptés).

## 8. Preuve de retrait et mutants proposés

Sur le fichier d'arcs et ses témoins seulement :

| Mutation du HEAD | Rouges prédits |
|---|---|
| `HitOpcodes.TypeNibbles[3]` 4→5 | les arcs de la roche (R2, R3, S1), le couvercle de la 14 (`0x87`, 3) ; verts : K4, K5, P1, P2 |
| masque de `AnyAttackerInRectangle` ignoré | R4 (l'épée ouvrirait) |
| pas de recouvrement négatif +1 | les points de bord de R2 |
| `BombAi.Register` retiré | tout ce qui touche la bombe (déjà couvert par h3a/h3b) |
| E19 retiré (`BombLidAi.Register`) | L1 seulement |
| dégâts `0x40`→`0x80` dans `Damage.ComputeNewHp` | B1 et B2 |
| enregistrement du butin (`LootDrop`) | G1 de la carte 14 (cas avec objet) |
| la direction de recul vers la bombe | B1 (position pendant l'animation 5) |

## 9. Risques

- **R-1** La mort du héros (E18) : deux bombes sur lui font 10→5→0 PV. Les arcs doivent rester à un seul coup reçu.
- **R-2** L'enfant de la roche dépend de la position du héros (direction, atterrissage, ramassage immédiat s'il est dessous) : asserter en relatif, jamais en absolu.
- **R-3** Les types 392 et 455 de la carte 14 sont touchés par la bombe mais n'ont pas d'IA : sans effet visible, mais un arc qui les compterait relèverait d'E14.
- **R-4** `TestSaves.cs` est partagé avec h1 (Q-H1-1, `heal-m14`) : le nom du test de liste change deux fois.
- **R-5** G215 et G712 sont posés par des cartes hors chaîne : si la chaîne s'étend, le moment du don bouge.
- **R-6** Le recul du Beannoïde est « loin du héros », pas « loin de la bombe » : le test doit poser le héros du bon côté.
- **R-7** Les clés dépendent de la convention de hauteur de la DLL (Z−1, tailles −1) : P3 est la sonde d'alerte.

## 10. Défauts de l'original trouvés

- **D1** [INFÉRENCE] La roche secrète (cartes 10, 14 et 26 autres) ne pose aucun drapeau et la bombe est infinie : on peut gagner 5 pièces en quittant et revenant sur la carte. Pas un bug avéré (conception probable) : comme l'original par défaut.
- **D2** [FAIT] Le don de B[8] est répété à chaque chargement et son résultat est ignoré. Inoffensif (maximum 1).
- **D3** [FAIT] `0x8B` ne teste pas l'échec de naissance dans le binaire (point d'arrêt) ; la DLL le teste déjà.
- **D4** [FAIT] D1 du Beannoïde le repousse loin du **héros**, pas de la source du coup. Observé dans le binaire, gardé tel quel.

Aucun défaut avéré nécessitant une correction n'a été trouvé.

## 11. Questions à l'auteur (en termes de jeu, avec défaut)

Les défauts sont pris par la règle de l'auteur (D-E20-83). Je les pose quand même.

- **Q-H3E-1 — La roche rapporte à chaque visite.** Dans l'original, la roche de la carte 10 donne 5 pièces chaque fois qu'on la fait sauter, et on peut recommencer en quittant la carte et en y revenant, bombe infinie. (A, défaut) comme l'original ; (B) poser un drapeau : une seule fois par partie. Coût de B : un écart sans preuve de défaut.
- **Q-H3E-2 — Le don est silencieux.** Sur la carte 10 la bombe arrive dans le sac sans message ni son, et il faut l'équiper au menu. (A, défaut) comme l'original ; (B) ajouter un message « Bombe obtenue » (écart visible).
- **Q-H3E-3 — Un préréglage pour essayer la roche.** (A, défaut) `roche-m10` : carte 10, tuile (7, 27, 0), G215 et G712 levés, bombe déjà au Rond (comme `bombe-m14`) ; (B) sans la bombe, pour voir le don puis l'équiper ; (C) aucun préréglage. Coût de A et B : un test de liste de plus déplacé.
- **Q-H3E-4 — Jeter la bombe depuis trop près.** Depuis x ≥ 190 devant la roche, la bombe rebondit en arrière et n'ouvre rien ; elle l'ouvre depuis 152 à 188 (à l'est) ou depuis le pied sud. (A, défaut) comme l'original ; il n'y a rien à corriger, seulement à savoir pour la recette.
- **Q-H3E-5 — Découpage.** (A, défaut) deux tranches (h3e1 carte 10, h3e2 carte 14) ; (B) une seule ; (C) n'écrire que la carte 10 maintenant et laisser la 14 à l'arrivée des ennemis. Le défaut A garde les tranches courtes.

## 12. Chemins

Dossier de travail : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e/` (noté `H3E/`).

- `H3E/FILES.txt` (index), `H3E/SHA1SUMS_scripts.txt`, `H3E/run_all.sh`, `H3E/run_extra.sh`.
- Scripts neufs : `H3E/bench/k_rock95.py`, `vec95.py`, `model_rock.py`, `k_bean_bomb.py`, `k_grass_loot.py`, `k_grass_real.py`, `k_hop.py`, `k_child.py`, `k_rock_throw.py` ; décodeurs `H3E/mapdump.py`, `scan_flags.py`, `scan_sprite.py`, `scan_bushes.py`.
- Sorties : `H3E/keys/runA`, `H3E/keys/runB` (45 fichiers, manifestes identiques), `H3E/keys/extraA`, `H3E/keys/extraB` (15 fichiers, identiques), `H3E/keys/replay`, `H3E/out/` (`map10_dump.txt`, `map14_dump.txt`, `scan_flag_operands_any_opcode.txt`, `scan_type335.txt`, `scan_bushes.txt`, `scan_lids_root_bombs.txt`).
- Sources du binaire lues : `0x800407C0` (0x95), `0x8003F1A0` (0x5E), `0x800404A8` (0x8D), `0x8003EF80` (0x5B), `0x8003CFC8` (résolveur), `0x80034108` (don).
- Sources DLL au commit `1d3b049f` : `Alundra/Combat/HitOpcodes.cs`, `Alundra/Events/EventProgramRunner.cs`, `Alundra/Ai/Items/BombAi.cs`, `Alundra/Ai/Enemies/BeannoideAi.cs`, `Alundra/Cells/TileEffect.cs`, `Alundra/Ai/NativeSpriteRegistry.cs` ; tests `Alundra.Tests/Ai/Items/BombWorldTests.cs`, `BombHandsWorldTests.cs`, `Alundra.Tests/Arcs/OlenBombLidArcTests.cs`, `BeannoideGrateArcTests.cs`, `BeannoideLootArcTests.cs`, `HeroJumpArcTests.cs`.
- Annexes lues : `docs/plan-e20-annexe/e20-h3/`, `e20-h3a/`, `e20-h3b/`, `e20-a362-disc/`, `e20-a362/`, `e20-c1b/` (le K3 de `0x95`).