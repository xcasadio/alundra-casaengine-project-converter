Critique de la lecture « cape de sable #32 / cape aquatique #40 » : je n'ai lancé ni build ni test, et je n'ai écrit que sous `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape/critic/`. Le HEAD est `42cd834a`, avec `PlayerManager.cs` et `LiftPureTests.cs` modifiés par g1b en cours.
Méthode : j'ai désassemblé moi-même avec capstone (`d*.py`) et rejoué sur la machine MIPS copiée (`oracle/my_units.py`, `my_overlap.py`, `my_wall.py`, `my_pilot.py`). Les données sont recomptées dans `c*.py`.

**A. CONFIRMÉ (re-dérivé)**
1. `0x80035260` est le pilote. La sortie est la seconde moitié de `0x80034320`. Les tables (`0x8002339C`, `0x800233EC`, `0x800235F4`) et le répartiteur `0x8003499C` laissent repasser l'objet courant. [rejoué]
2. Départ branche 1 : sur 32 combinaisons pente × état, seuls (3,0) et (3,1) réussissent. Branche 2 : état exactement 0x22, `+0xE4` et `+0xE8` nuls, au sol, pente non testée. Le départ lit « objet ≠ 0 », pas l'identifiant 0x20.
3. Boucle d'entités rejouée à l'identique du rapport :
   - Bornes X : libre à −101, bloqué de −100 à 1376255, libre à 1376256. Y et Z : mêmes bornes.
   - Filtres : statut 2 ou 3, `+0x20` nul, `Flags & 0x80`, `AnimFlags & 0x80` nul, `+0x28` nul.
   - Bornes de boucle : de 1 à `[0x80134360]` inclus.
4. Pilote : états 0x20 à 0x24 rendent 0 au sol hors pente 4. L'enveloppe `0x8003634C` incrémente après le pilote, sature, et est appelée en `0x80031CC4` et `0x80031C6C`.
5. États :
   - Table `0x80022D3C` : 0x20 et 0x24 vont à `0x8003251C`, 0x22 et 0x23 à `0x800324B8`, 0x21 avec 0x31 et 0x34 à `0x80032680`.
   - Eau profonde : 0x20 à 0x24 vont à `0x80032674` (Float). `HeroSwimTablesTests` T1a l'impose déjà, donc la table de nage ne change pas.
   - Passage à 0x24 : front de `0x6F2A & 0xD0`.
6. Test de murs `0x80037488` rejoué sur 14 cas.
   - Avec `[0x80127164]==0x20`, un coin est bloqué si `Z != hauteur+1` ou si la case n'est pas sable.
   - Le raccourci de transition d'écran est confirmé. La règle suit l'objet en cours, pas l'état du héros.
7. Les accès à `[0x80127164]` sont les mêmes que dans le rapport : 34 accès, par propagation de constantes.
   - Les écritures sont `0x80032964` (fonction `0x80031974`, rechargement de carte), `0x80034A90`, `0x800351A4`, `0x800364A8`.
   - Le héros reconstruit perd donc l'objet en cours.
8. Données d'animation :
   - Durées (anim2d, pas de 20 ms) : 72, 72, boucle de 32, 32 par cycle, 16.
   - Octets 0xD0, 0xD0, 0xD4, 0xD1, 0xD0 (`AnimSets.Acceleration`).
   - Vitesses 128 et 288 × 768 = 98304 et 221184, divisées par deux sans bottes (bit 0x08 de `+0x180`, `0x800369D4`).
   - Décroissance : pas = |diff| >> quartet (`0x80036614`), soit 16 ticks.
9. Invulnérabilité `0x40` : lue en `0x8003943C`. Bit `0x80` : cinq lecteurs, dont `0x80036C4C` et `0x80039808`. La DLL lit `HitAnimByte` (`HitPass.cs:128`, `ArrowAi.cs:100`).
10. Sable : 30 cartes, 10 331 cases, walkabilité 0x18 partout, 4 cases en pente (carte 32 : 2, carte 402 : 2).
    - Courants : cartes 403, 404, 405 (octets 0x48, 0x68, 0x58) et 19 (0x54).
    - J'ai lu la sémantique au binaire (`0x80038248-0x80038258`) : 0x40000 s'applique au niveau de la case, 0x80000 hors niveau. Seule la 19 fait donc dériver un héros au niveau.
11. Sources par script :
    - Site `0x82 [32]` ×5 : cartes 158 (C[1] pc 591), 17 et 439 (B[1] pc 375), 31 (B[4] pc 200), 80 (B[1] pc 626).
    - Site `0x82 [40]` : cartes 17 et 439 (B[22] pc 2449).
    - Site `0x83 [40,1]` : carte 7 uniquement (B[3] pc 444), suivi de `0x53` vers 158.
    - Coffres : Contents 32 et 40 en carte 0, Contents 32 en carte 402.
    - 0 site des opcodes `0x1A`, `0x59`, `0x5B`, `0xB8` sur les animations 32 à 36 (131 261 instructions décodées). `0xB7` et `0x5F` : 0 site au total.
12. #40 n'a aucun lecteur dans les 18 appels de `GetNumberOfItem` (constantes 0x27, 0x3B, 0x3D, 0x1B, 0x1A). Refus au Rond confirmé (entrée 0x28 vers `0x80034aac`). Les deux écarts de décompilation du §2.10 sont exacts.
13. DLL : aucune cape ni test de cape. `TryUseItem` est un bouchon, `CancelItemMode` est vide, et `PlayerManagerTests.cs:111-113` prend 0x20 comme état non porté.

**B. RÉFUTÉ ou ÉCART**
1. « `Slope_18c == 3` exige les 4 coins sur du sable » est faux. C'est le minimum des quatre propriétés (`0x80038064-0x80038348`, déjà porté par `ProbeSlopeCorner`).
   - Un coin sable suffit si les autres ont une propriété ≥ 3 à la même hauteur.
   - Cas réel : sable contre eau profonde (propriété 4) à même hauteur, cartes 4, 8, 18, 314, 416. Le départ passe avec un coin que le test de murs bloque déjà.
   - Le rapport ne rejoue que les terrains F1 à F4, sans ce cas.
2. « pente 3 = gp ∈ {6,7} » est faux à la lettre : les GroundProperty des cases sable sont 6 (9001), 22 (1185), 134 (77), 150 (66), 70 (2). Les totaux (10 331 cases) restent bons.
3. Le préréglage carte 19 (46,30,2) est sur une case à courant 0x54, avec 6 cases à courant dans le 3×3 : le héros dériverait.
   - Un bloc 9×9 sans courant est centré en (44,40,2).
   - Les préréglages 402 (9,16,1), 450 (20,46,2), 26 (7,34,1) et 406 (12,10,1) sont du sable plat sans courant.
4. Q-H2-2 (menu Start) est déjà tranchée : Q-H3-4, réponse de l'auteur le 2026-10-22, « fidèle » pour tout objet en cours.
5. Numéros de ligne décalés : `TryUseItem` est en `:950` (rapport `:947`), `CancelItemMode` en `:758` (`:755`), `UpdateItemUseDriver` en `:1686` (`:1677`). g1b T3 les déplacera encore.
6. « Seule source normale = coffre 402 » n'est pas établi.
   - Deux sites `0x8A` du rapport sont absents : type 62 (objet 32) aux cartes 10 et 331, B[13] pc 1597 ; type 70 (objet 40), B[14] pc 1862.
   - La chaîne B[12]→B[14] est gardée par le drapeau [218,0], que pose la scène de la cape d'eau (carte 17, B[20], pc 2355).
   - Types 31 à 118 = ramassages, objet = type − 30 (`PickupAi.cs`). Histoire ou test : NON ÉTABLI.

**C. MANQUES pour la tranche**
1. h0a (a6) cite 0x20 comme exemple d'état non porté non-Skip (plan l.9671 ; voir aussi l.9555, 9606, 9892, 11191). La cape doit changer cet exemple, en plus de `PlayerManagerTests.cs:111-113`.
2. Boucle de sortie :
   - Lire `HitAnimByte` (`+0xB4` du binaire), pas `AnimFlags`, qui a une image de retard. `IsEligibleSubject` utilise `AnimFlags` (O-G3-2).
   - La liste Collidables de la DLL n'a ni le filtre statut 2 ou 3 (`Deactivated` compte) ni le filtre `BlockedByEntity`.
3. Règle de terrain :
   - L'attacher à `ItemInUse == 0x20`, pas à l'état : l'objet est libéré par trois chemins (enveloppe, verrou, Skip) alors que l'état reste 0x22 un tick.
   - Le masque passe tel quel au champ (`TrySampleGround(…, mask)`), mais un masque ET ne peut pas dire « bloqué si pas sable » ni « plus bas = mur ». Le champ doit interpréter un bit de cape et connaître le pied, alors que le moteur ne donne que pied + `StepHeight`. C'est la sonde T0 déjà prévue, à étendre à B1.
4. À ajouter au T0 :
   - Le coin mixte (B1).
   - Le son 11 de chaque cycle d'auto-chaîne de 0x23.
   - La traversée d'entités, par le sweep du contrôleur et non seulement la sonde ADR-0047 (la recette 9 devrait être un test).
   - Les 2 escaliers de la carte 402, que la cape ne franchit pas.

**D. NON ÉTABLI ou non re-dérivé**
- Mouvement et arrêts F1 à F4 : je n'ai rejoué que `0x80037488`, pas le mover entier.
- Chronologies C1 à C8 : `MovePlayer` entier non rejoué.
- Passe de coups : stub dans l'oracle, non rejouée.
- Le héros est-il ClassA ? (les cases gp 22 et 150, à bit `0x1000`, bloqueraient alors le héros hors cape).
- Où l'histoire exige la cape : aucun script ne le dit.

**Verdict.** Le binaire est exact sur tout ce que j'ai rejoué (départ, sortie, pilote, enveloppe, murs, états, durées, vitesses). Avant de passer la tranche à READY, il faut :
- corriger le préréglage de la carte 19 ;
- retirer Q-H2-2 ;
- ajouter les sites des cartes 10 et 331 à Q-H2-3 ;
- corriger la phrase sur `Slope_18c` et ajouter le cas coin mixte au T0 ;
- reprendre les points C1 à C3.