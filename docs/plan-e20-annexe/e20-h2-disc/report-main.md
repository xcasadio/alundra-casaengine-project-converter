# Rapport T2 : la cape de sable (#32, O-H-1) et la cape aquatique (#40)

Lecture seule. HEAD du dépôt : `86d421b5`. Seuls des tests et `TestSaves.cs` sont modifiés dans l'arbre (g1b) ; `PlayerManager.cs` ne l'est pas. Binaire : `ALUN_CD.EXE` (France), adresses PSX. Je n'ai lancé ni build ni test ; je n'ai écrit que dans le scratchpad.

Étiquettes : **[F]** fait lu (plan, code, texte exporté), **[M]** mesuré (binaire, export, oracle rejoué), **[I]** inférence.

Dans le texte, `S` désigne `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape`. Les chemins complets sont au §10.

## 0. Synthèse

1. **Une correction à l'énoncé.** `0x80035260` est le **pilote**. La **sortie** (état 0x22, au sol, `+0xE4` et `+0xE8` à 0, aucune entité dans la boîte → état 0x21, sinon son 3) est la **seconde moitié de `0x80034320`** (`0x8003436C`-`0x80034520`). Le même départ sert au plongeon et à la sortie. Le répartiteur `0x8003499C` laisse repasser l'objet courant s'il est déjà en cours. [M]
2. **Les cinq états** s'appuient sur trois gestionnaires de `MovePlayer` et sur les données d'animation exportées. [M]
   - `0x20` EnterSand : 72 ticks, puis chaîne vers 0x22.
   - `0x21` ExitSand : 72 ticks, puis Idle.
   - `0x22` : repos, boucle.
   - `0x23` : marche, 32 ticks par cycle.
   - `0x24` : ruée de 16 ticks, puis 0x22.
   - Les cinq portent l'octet d'animation `0xD0` (ou `0xD4`, `0xD1`) : invulnérable (`0x40`), hors collisions d'entités (`0x80`), sans ombre (`0x10`).
3. **Trouvaille absente de l'inventaire : le confinement au sable.**
   - Le test de murs du héros `0x80037488` lit `[0x80127164] == 0x20`. Sous le sable, chaque coin de la boîte doit être sur une case de sable (`gp & 0xE00 == 0x600`) exactement au niveau du héros. Une case non sable, une marche montante ou une marche descendante est un mur.
   - Rejoué sur 4 terrains synthétiques (§2.7). Ce comportement n'est dans aucun rapport ni dans le plan.
4. **La liste des lecteurs de `[0x80127164]` est complète** (§2.8). Le comportement entier de la cape est donc : le départ, le pilote, les 3 gestionnaires d'état, les données d'animation, ce test de murs, et le refus du menu Start.
5. **Aucun script ne lit ni n'écrit les animations 0x20 à 0x24.** 0 site sur 131 272 instructions décodées, pour n'importe quelle entité (§3.3). La cape ne sert que par le terrain.
   - 30 cartes ont de la pente 3, soit 10 331 cases.
   - La seule source normale de l'objet est **un coffre de la carte 402** (F255, sans tranche).
   - Les 5 sites `0x82 [32]` sont des chargements d'équipement de test [I].
6. **Cape aquatique #40.**
   - Refus au Rond rejoué.
   - Aucun lecteur dans le binaire.
   - **Un seul consommateur** : le script de la carte 7, `B[3]` en 444, `0x83 [40,1]`, qui mène à la carte 158.
   - Elle est donnée par une scène des cartes 17 et 439, et par le coffre de la carte de test 0.
   - Description exportée : « Pour se déplacer ds tourbillons. »
7. **DLL : rien n'est porté** pour la cape. Il faut d'abord h0a (READY, non fait). Je propose une tranche **E20.h2** (§6). Aucun manque moteur n'est établi ; la règle de terrain passe a priori par le masque opaque du champ, à sonder en T0.
8. **Un test existant bougera** : `Alundra.Tests/Hero/PlayerManagerTests.cs:111-113` prend 0x20 pour « état non porté ».

## 1. Méthode et limites

- **Oracle.**
  - J'ai copié la machine MIPS de `docs/plan-e14-annexe/e14a/oracle-a1/tools/` dans `S/oracle/` (jamais en place).
  - Elle exécute le vrai code : passes de tick `0x8003B388`, `MovePlayer`, répartiteur, départ, pilote, animation sur la vraie banque du héros, physique, vraie routine de pad.
  - Stubs journalisés : son, effets, apparition, passe d'effets `0x80038E84`, **passe de coups `0x80039300`**. Les dégâts ne sont donc pas rejoués.
  - Monde : le champ plat synthétique de D1. Cases de sable : walkabilité `0x18`, propriété de sol 6. Les terrains F1 à F4 sont décrits au §2.7.
- **Inventaire neuf.** Le kit de nouvelle partie est construit par le vrai code. Le Rond reçoit l'objet par `AddItem(0x20)` puis `SetCurrentItemId(0x20)`.
- **Données.** 483 cartes brutes de `data-extracted/data/map_N.json`, décodées avec la table de tailles d'opcodes de la DLL (`Alundra/Events/EventOpcodeSizeTable.cs`). Les cartes aux doublons visibles ont des programmes identiques.
- **Limites.**
  - Les balayages de programmes sont linéaires, comme ceux des rapports précédents.
  - La décompilation n'a pas fait foi. Elle diffère du binaire sur deux points (§9).

## 2. Binaire

### 2.1 Chaîne d'appel (rappel, vérifié par rejeu)

`TryUseItem 0x8002ED64` appelle le répartiteur `0x8003499C`.

| Table | Entrée de l'objet 0x20 |
|---|---|
| Départ `0x8002339C` | `0x80034A0C`, qui appelle `0x80034320` |
| Pilote `0x800235F4` | `0x800363A4`, qui appelle `0x80035260` |
| Annulation `0x800233EC` | `0x800351A0` (défaut : met `[0x80127164]` à 0, rien d'autre) |

- Le répartiteur refuse (son 3, rend 1) si l'objet en cours est non nul et différent de 0x20.
- Quand le départ rend 0, il pose `[0x80127164] = 0x20` et remet le compteur et la phase à 0. **Cela vaut aussi pour la sortie** : le compteur repart de 0.
- Rejeu : objet du Rond 0x28 ou 0x21 → son 3, rend 1, rien en cours. Objet en cours 0x1F ou 0x23 → son 3.
- Les sites d'appel d'`TryUseItem` des états sable sont `0x800324C0` (0x22 et 0x23), `0x8003251C` (0x20 et 0x24) et `0x80032680` (0x21, partagé avec 0x31 et 0x34 ; c'est le même gestionnaire « ItemOnly » que la nage 0x28 et 0x3A).

### 2.2 Le départ `0x80034320` [M, rejoué]

**Branche 1** (`[0x80127164] == 0`), `0x80034334`-`0x80034364` :
- `+0x18C == 3` obligatoire, sinon `PlaySfx(3)` en `0x80034520` et rend 1.
- `+0x88 < 2` obligatoire (Idle 0 ou Moving 1), sinon même échec.
- Succès : `+0x88 := 0x20`, rend 0.
- Rejeu sur la grille pente 0 à 7 × état {0, 1, 2, 0x2B} : seuls (3, 0) et (3, 1) réussissent. Les 30 autres cas donnent son 3, rend 1, état inchangé.
- Aucun test sur la direction, les PM, ce qui est porté (`+0x2C`) ou la blessure.

**Branche 2** (objet déjà en cours = la cape), `0x8003436C`-`0x80034520`. Conditions dans l'ordre :

| Ordre | Adresses | Condition |
|---|---|---|
| 1 | `0x80034374` | `+0x88 == 0x22` |
| 2 | `0x80034384` | `+0xE4 == 0` |
| 3 | `0x80034394` | `+0xE8 == 0` |
| 4 | `0x800343A4` | `+0x144 != 0` (au sol) |
| 5 | boucle `0x800343B0`-`0x80034504` | aucune entité ne recouvre la boîte (voir ci-dessous) |

- Succès en `0x8003450C` : `+0x88 := 0x21`, rend 0. Tout échec joue le son 3 et rend 1.
- **La pente n'est pas testée en sortie.** Rejeu : `+0x18C` à 0 ou à 4, la sortie réussit quand même.
- Rejeu : état 0x23, 0x20, 0x21, 0x24 ou 0 → son 3. `FinalX` ou `FinalY` valant ±1 → son 3. Pas au sol → son 3.
- **Boucle d'entités.** Emplacements 1 à `[0x80134360]` inclus ; le héros (emplacement 0) n'est pas testé. Une entité compte seulement si toutes ces conditions sont réunies :
  - statut ∈ {2, 3} (0, 1, 4 et 5 ignorés) ;
  - `+0x20` nul ;
  - `Flags & 0x80` (le bit `0x100` seul ne suffit pas) ;
  - `AnimFlags & 0x80` nul (0x40 et 0x10 n'exemptent pas) ;
  - `+0x28` nul.
- **Recouvrement.**
  - Il utilise `ModdedPos` (`+0x1D8`, `+0x1DC`, `+0x1E0`) **pour les deux côtés** et les boîtes `+0x1F0`, `+0x1F4`, `+0x1F8` ; les valeurs sont celles du fil `ModdedPos`, en 16.16.
  - Par axe, avec `d = pos_héros − pos_entité` : si `d ≥ 0`, recouvrement ssi `d < Went + 1` ; sinon, ssi `−d < Whéros + 1`.
  - Les trois axes doivent recouvrir pour bloquer.
- Bornes rejouées (boîte du héros 1376255 × 983039 × 2097151 en 16.16, boîte de l'entité 100). Libre à −101, bloqué de −100 jusqu'à +hw (1376255) ; libre à +hw+1. Idem sur Y (983039 bloqué, 983040 libre) et sur Z (2097151 bloqué, 2097152 libre).
- **Piège pour la DLL.** `EntityCollision.FindEntityCollisionCandidate` (`Alundra/Physics/EntityCollision.cs:37` et `:101`) applique `EntitySupport.IsEligibleSubject` au **sujet**. Le héros sous le sable a `AnimFlags & 0x80`, donc cette fonction rend toujours null pour lui. La sortie exige une boucle dédiée, avec le même recouvrement asymétrique mais sans cette porte.

### 2.3 Le pilote `0x80035260`, l'enveloppe, l'annulation [M, rejoué]

- **Enveloppe `0x8003634C`.**
  - Appelée en `0x80031CC4` à chaque tick libre et en `0x80031C6C` sur le chemin de blessure.
  - Elle incrémente le compteur, saturé à `0x7FFFFFFF`, **après** l'appel du pilote.
  - Elle met l'objet à 0 quand le pilote rend non nul.
- **Pilote** : `0x80035260`-`0x800352BC`.
  - `+0x88 − 0x20 ≥ 5` non signé → rend 1 sans annuler ; l'enveloppe libère l'objet.
  - `+0x144 == 0` → annulation `0x800350C0`, rend 1.
  - `+0x18C == 4` → annulation, rend 1.
  - Sinon rend 0 (l'objet reste en cours).
  - Rejeu : états 0x20 à 0x24 rendent 0 au sol hors eau profonde ; 0x1F et 0x25 rendent 1 ; pente 0 rend 0 (**le pilote ne teste pas la pente 3**).
- **Annulation par défaut `0x800351A0`** : l'objet passe à 0. L'état (`+0x88`), les forces et le porté ne changent pas. Rejeu : état 0x22 conservé après l'annulation.
- **Sites d'appel de l'annulation concernant la cape.**
  - Branche verrouillée `0x80031BFC` (`[0x800DC4B8] & 0x34`) : rejoué.
    - Un verrou à 100 libère l'objet au tick 100 ; l'état reste 0x22 pendant le verrou (ticks 100 à 105).
    - Au premier tick libre (106), le héros devient Idle, **sans animation de sortie**.
  - `0x80032770` : case `+0x188 & 0x80` (O-H-2). Aucune case de sable n'a le bit `0x80` de l'octet 2.
  - Mort `0x800327B4`.
  - Le défaut `0x80032758` ne concerne pas les états sable.
- **Perte du sol** : `+0x144` forcé à 0 au tick 100. Le pilote annule, l'état devient 0x2D (air) puis 0.

### 2.4 Les états dans `MovePlayer` [M]

Table `0x80022D3C` : 0x20 et 0x24 → `0x8003251C` ; 0x21 → `0x80032680` ; 0x22 et 0x23 → `0x800324B8`.

- **0x22 et 0x23** (`0x800324B8`) :
  1. Écrit la direction (`+0x8C = s1`).
  2. Appelle `TryUseItem`.
  3. Rend 0 → fin de tick.
  4. Si l'objet en cours n'est plus 0x20, aller à `0x8003253C`.
  5. Sinon : front de **Triangle, Croix ou Carré** (`0x80126F2A & 0xD0`) → `+0x88 := 0x24` ; sinon une direction tenue → 0x23 ; sinon 0x22.
- **0x20 et 0x24** (`0x8003251C`) :
  1. Appelle `TryUseItem`.
  2. Rend 0 → fin de tick.
  3. Objet en cours = 0x20 → fin de tick, sans écrire. L'état change par la chaîne d'animation.
  4. Sinon `0x8003253C`.
- **0x21** (`0x80032680`) : `TryUseItem` seul, puis fin de tick.
- **`0x8003253C`** : si `+0x144 != 0`, aller à `0x800325E0` (`+0x88 := 0`, Idle) ; sinon `+0x88 := 0x2D`.
- **En eau profonde** (pente 4), la table de nage envoie 0x20 à 0x24 à `0x80032674`, qui met 0x1D puis appelle `TryUseItem`. Ces états ne sont pas dans les 15 états `Skip`.
- **Ce que le binaire ne fait pas** dans ces états :
  - pas d'attaque (aucune ligne d'attaque du héros pour 0x20 à 0x24) ;
  - ni `PlayerTryAction` ni `CheckEntityInteraction` ;
  - la table de mort (`0x80022FBC`) envoie 0x20 à 0x24 au défaut `0x800328F8`.

### 2.5 Données d'animation et chronologie rejouée [M]

Fiche du héros dans `alundra-project/Data/sprite-records.json` (clé `192c2eeb-bdda-5bb4-92d6-39a4ae298307`) et `.anim2d`. Tick = 20 ms, 50 Hz.

| État | Vitesse | Octet B4 (acc = 4 bits bas) | Son | Fin | Durée |
|---|---|---|---|---|---|
| 0x20 | 0 | 0xD0 (acc 0) | 15 | → 0x22 | 18 images × 4 = 72 ticks |
| 0x21 | 0 | 0xD0 | 15 | → 0 | 72 ticks |
| 0x22 | 0 | 0xD4 (acc 4) | 0 | boucle | 4 images × 8 |
| 0x23 | 128 | 0xD1 (acc 1) | 11 | → 0x23 | 32 ticks par cycle |
| 0x24 | 288 | 0xD0 | 17 | → 0x22 | 16 ticks |

Chronologie rejouée (hors bottes de sable) :
- **Plongeon.**
  - Front du Rond au tick 1 : état 0x20 de 1 à 72, son 15, objet 0x20, compteur 0 à 71.
  - 0x22 à partir de 73. L'appel de son avec l'id 0 est l'appel générique de changement d'animation ; `AnimationSoundOf` ne demande rien pour un id non positif.
- **Marche.**
  - Direction tenue au tick 74 : état 0x23 aussitôt, son 11 aux ticks 74 et 106.
  - Force 49152 par tick (0,75 px) sans bottes, 98304 avec bottes.
- **Arrêt.**
  - Relâchement : retour à 0x22, décroissance de 3072 par tick (force >> 4), zéro en 16 ticks.
  - Front du Rond à force 0 : 0x21, son 15, 72 ticks, puis Idle au tick 210.
  - L'objet est libéré au tick suivant (211).
- **Ruée.**
  - Front de Croix : 0x24 de 74 à 89, son 17, force 110592 sans bottes (221184 avec).
  - Retour à 0x22 au tick 90 avec décroissance de force/16 par tick (6912), 16 ticks.
  - Front du Rond pendant la ruée : son 3 (tick 75). Fronts aux ticks 92 à 104 : son 3. Sortie acceptée au tick 106, force nulle.
- **Départ depuis Moving.** Front du Rond en Moving (tick 14) : 0x20 aussitôt ; la force tombe à 0.
- **Autres refus.**
  - Front du Rond pendant 0x20 (ticks 20 et 30) : son 3, rien d'autre.
  - Sur l'herbe : son 3 au tick 1.

### 2.6 L'octet `0xD0` : consommateurs binaire [M]

- **`0x40` (victime ignorée)** : `0x8003943C`, passe de coups. Autres lecteurs du bit : `0x8006267C`, `0x800703EC`, `0x80077898` (gestionnaires de sprites).
- **`0x80` (hors collisions d'entités)** : `0x80036C4C`, `0x80036DF4`, `0x80036F80`, `0x80037F40`, `0x80039808`.
- **`0x10` (pas d'ombre)** : `0x80038F7C`, passe d'ombre `0x80038E84` : l'effet d'ombre est parqué.
- `0x8003AF70` (recherche de voisins) ignore toute entité dont l'octet est non nul.

### 2.7 Confinement au sable : `0x80037488` [M, rejoué]

`0x80037764` choisit `0x80037488` pour le héros (`0x80127D30`) et `0x800373E4` pour les autres. Par coin *i* (cellule `+0x148 + 4i`, hauteur `+0x158 + 4i`, `Z = +0x1E0`) :
- Raccourci : si `[0x800DC058]` et `[0x800DC05C]` ont le bit de poids fort (transition d'écran), rend 0 (aucun mur).
- Masque `t1 = 0x40`, plus `0x01` si `Flags & 8`, plus `0x1000` si `Flags & 1`.
- Bloqué si `cellule & t1 != 0`, ou si `hauteur ≥ Z`.
- Bloqué si les bottes valent moins de 2 et que `(cellule & 0xE00) == 0x800` (eau profonde).
- **Si `[0x80127164] == 0x20`** : bloqué si `Z != hauteur + 1` (case plus haute ou plus basse) ou si `(cellule & 0xE00) != 0x600` (pas du sable).
- Le résultat est le OU des quatre coins.

Rejeu, tick de plongeon puis `Droite` tenue. Départ à (100, 100) px ; le coin droit de la boîte est à x + 11.

| Terrain | Avec cape | Sans cape |
|---|---|---|
| F1 : zone de sable cols 2 à 9, rangs 3 à 10, sol plat autour (même hauteur, hors sable) | s'arrête à x = 229,00 (coin droit à 240, bord du sable), tick 245 | 582,62 après 260 ticks |
| F2 : sable partout, marche **descendante** de 16 px à l'est | s'arrête à 157,00 (tick 149), Z reste 16 px | quitte la corniche (état 0x2C), x = 432,7 |
| F3 : marche **montante** de 16 px | 157,00 (tick 149) | 157,00 aussi (tick 47) : 16 px est trop haut |
| F4 : sable jusqu'à la colonne 6, puis sol plat | 157,00 | 655,75 |

La carte `Slope_18c == 3` exige déjà les 4 coins sur du sable à la hauteur exacte. Une fois sous le sable, **le héros ne peut plus en sortir à pied**. Il sort seulement au Rond.

### 2.8 Lecteurs de `[0x80127164]` (liste exhaustive) [M]

- Menu Start refusé : `0x8002BC90` ; geste Start+Select : `0x8002BB94`. Tant que la cape est en cours, le menu Start est **refusé**.
- `MovePlayer` : `0x800324D0`, `0x8003252C`, `0x800325B4` (état de sort), écriture d'initialisation du héros `0x80032964`.
- Départs : haricots `0x80034258`, cape `0x80034324`, bombe `0x80034570`, tomes `0x80034914`.
- Répartiteur `0x800349BC` (lecture) et `0x80034A90` (écriture), annulation `0x800350C4` et suivants, enveloppe `0x80036390` et suivants, écriture `0x800364A8`.
- **Test de murs `0x80037500`.**

### 2.9 Autres effets de la cape [M]

- **Pas de sable.** `CreatePlayerAnimationEffects` a deux entrées propres : 0x23 (`0x80030074`, si `+0x1C & 7 == 0`, donc toutes les 8 images) et 0x24 (`0x80030084`, toutes les 4). Elles font naître un effet global par `0x8003BDD8`, avec comme identifiant l'octet `+0xA` de l'en-tête de carte. Cet octet vaut 7 dans les 483 cartes. Trois tirages aléatoires jitterent la position.
  - La DLL range déjà ces deux états dans `IsWalkStepState` (`Alundra/Hero/PlayerAnimationEffects.cs:198`), vers le bouchon nommé E20.e2.
- **Ralentissement du sable sans bottes.**
  - La case de sable a la walkabilité `0x18`. Le bit `0x08` divise la cible de force par deux si les bottes valent 0 (`0x800369D4`-`0x800369E0`). Le bit `0x10` seul ne change pas la vitesse.
  - Rejeu : marche 79872 contre 159744 sur l'herbe ; 0x23 49152 contre 98304 ; ruée 110592 contre 221184. Les bottes #26, #27 et #28 rendent la vitesse pleine.
  - Texte exporté du jeu : « Pour marcher dans le sable. » (Etc_0666, `alundra-project/Dialogues/Etc.yarn:1288`).
- **Sur un sol qui tombe.** L'état persiste sur du non-sable seulement si `Slope_18c` n'est pas 4 et que le sol existe ; mais le test de murs interdit d'y entrer.

### 2.10 Écarts de la décompilation (ne pas copier) [M]

- Le côté entité de `TryUseSandCape` (`PlayerManager.cs:2051`) lit `entity.PosX`, `PosY`, `PosZ` ; le binaire lit `+0x1D8` à `+0x1E0` (`ModdedPos`) pour les deux côtés.
- `ProcessSandCapeUseSequence` appelle l'annulation sur la branche « état hors plage » ; le binaire non. L'effet net est le même, l'enveloppe libérant l'objet.

## 3. Données

### 3.1 La pente 3 : 30 cartes, 10 331 cases [M]

`Slope_18c = ((gp << 8) & 0xE00) >> 9` (`Alundra/Physics/TerrainProbe.cs:44-65`). La pente 3 correspond à `gp ∈ {6, 7}` ; toutes ces cases ont la walkabilité `0x18`. 7 743 cases hors doublons, carte de test 0 et îles 314/315.

| Carte | Nom | Cases | Notes |
|---|---|---|---|
| 0 | Test Map | 75 | coffre cape 32 et coffre cape 40 |
| 4, 8, 12 | Overworld 0,3 / 1,3 / 2,3 | 40 / 175 / 103 | |
| 17 | Overworld 4,0 | 30 | quasi-doublon de 439 |
| 18 | Overworld 4,1 | 1 377 | quasi-doublon de 450 |
| 19 | Overworld 4,2 | 1 753 | région de 1 081 cases à hauteur 2 ; 140 cases à courant |
| 26 à 34 | Ancient Shrine | 886, 323, 102, 83, 214, 20, 324, 30, 470 | |
| 51, 437 | Elenes / Elane Nightmare | 428 | doublons |
| 314, 315 | îles inutilisées | 271, 225 | inaccessibles depuis 389 |
| 400 | Desert / Ancient Shrine | 283 | |
| 402 | **Desert Cave (sand Cape)** | 161 | **coffre de la cape** |
| 403 à 406 | Desert Mini Puzzle | 179, 202, 149, 134 | |
| 407, 416 | Coast | 277, 175 | 416 : doublon de 8, atteint à la distance 5 de 389 |
| 439 | Nirude (outer, Event, water cape) | 30 | |
| 450 | Desert | 1 384 | |

La plus grande région de sable continue à hauteur fixe est de 1 081 cases (carte 19, hauteur 2). L'accessibilité par portails et opcode `0x53` depuis 389 est une surestimation (426 cartes sur 483, sans tenir compte des drapeaux) ; 402 est à la distance 11, par 19.

### 3.2 Où l'objet est donné [M]

- **Coffre, carte 402** : entité 0, cellule (9, 28), `Contents = 32`. C'est la seule source normale. Le coffre F255 n'a aucune tranche.
- **Carte 0** : coffres de test (32 et 40). **Carte 11** (Debug zone) : ramassage posé du sprite 62 (cape de sable).
- **Cinq sites `0x82 [32]`**, qui donnent chacun une trentaine d'objets sans lien (herbes ×5, tomes, flèches, clés ×4…) [I : chargements de test] :
  - cartes 17 et 439, `B[1]` en 375 (après un `Wait until flag on [197,4]`) ;
  - carte 31, `B[4]` en 200 (tuile unique [25, 51]) ;
  - carte 80, `B[1]` en 626 ;
  - carte 158, `C[1]` en 591 (après un `Wait until flag on [162,3]`).

### 3.3 Sites qui testent ou posent l'état du héros : zéro [M]

Opcodes balayés : `0x1A`, `0x59`, `0x5B`, `0xB7` et `0xB8`, pour **n'importe quelle** entité, animations 32 à 36 : 0 clé. Aucun opcode d'objet autre que `0x82`, `0x83` et `0x84` n'existe (`0xC0` et `0xC1` pour l'arme).

### 3.4 Courants, coffres, objets, textes

- **Courants sur le sable** (octet 2 avec bits `0xC0`) : cartes 403 (179 cases, octet `0x48`), 404 (202, `0x68`), 405 (149, `0x58`), 19 (140, `0x54`).
  - Le courant n'est pas porté (E20.i2).
  - Les octets `0x48`, `0x68` et `0x58` portent le bit `0x80000` : par la lecture de `0x80038224`, le courant n'agit sur le héros que s'il n'est pas au niveau du sable, donc pas pour un héros marchant dessus [I].
  - La carte 19 (`0x54`) porte le bit `0x40000` : courant actif au niveau du sable.
- **Coffres posés sur du sable** (six cartes, contenus bec en or, 30 Gildas, herbes, Breuvage) : 8, 18, 19, 26, 32, 404 et 450. Je n'ai pas établi s'ils sont atteignables sans la cape.
- **Textes exportés.**
  - Nom : « Cape de sable » (`alundra-project/Dialogues/Etc.yarn:928`).
  - Description : « Pour plonger sous le sable. » (`Etc.yarn:1308`).
  - Bottes #26 : « Pour marcher dans le sable. »

## 4. La cape aquatique #40

- **Refus au Rond** : table de départ `0x8002339C` entrée `0x28` → `0x80034AAC`, son 3, rend 1. [M, rejoué]
- **Aucun lecteur binaire.**
  - Appels de `GetNumberOfItem` avec constante : 0x27, 0x3B, 0x3D, 0x1C, 0x1B, 0x1A. Aucun avec 0x28.
  - Les autres sites sont génériques (interface et boucles). Aucun accès direct par décalage `4·40+2` (un seul ailleurs, un écrit sans rapport en `0x8004F844`).
  - Catégorie 0, emplacement 27, maximum 1 (`0x800C5F7C` et `0x800B9FE8`).
- **Un seul consommateur script.** Carte 7, `B[3]`, pc 444 : `0x83 [40, 1]`.
  - Cape possédée : `Change map` vers la carte 158 (Fairy cave), case (5, 55).
  - Sinon : une séquence de repoussement.
  - Zone testée : cellules (28 à 30, 1 à 3) de la carte 7.
- **Source : une scène des cartes 17 et 439.**
  - `B[20]` détruit l'entité 39, le ramassage posé du sprite 70 (pc 2276).
  - Il saute vers `B[22]` en 2433 (`0x78 [155, 0]`).
  - `B[22]` affiche la chaîne locale 36 « Cape d'eau reçue. » (`0x5C [129, 164, 1]`, pc 2437), puis `0x82 [40]` (pc 2449).
  - `B[20]` a donné juste avant, par `B[22]` en 2408, `0x82 [64]` (« Armoirie Topaze reçue. », chaîne 34).
  - La chaîne « Cape d'eau reçue. » existe aussi dans les cartes 324, 388, 421 à 426 et 451, mais aucune dialogue décodé ne l'y affiche.
- **Texte du jeu** : « Pour se déplacer ds tourbillons. » (`Etc.yarn:1343`).
  - Les cases de courant sur eau profonde (« tourbillons ») sont dans 16 cartes : 3, 4, 5, 6, 8, 15, 19, 20, 49, 77, 78, 79, 335, 416, 435, 479.
  - Aucune ne teste l'objet. [I] : l'effet est réalisé par ce seul script.
- **DLL** : `0x82` et `0x83` sont déjà portés (`Alundra/Events/EventProgramRunner.cs:1522-1532`). Seul le refus au Rond manque ; c'est h0a (D-H-3). Rien d'autre à porter pour #40.

## 5. L'état de la DLL au HEAD `86d421b5`

| Élément | Fichier:ligne | État |
|---|---|---|
| `TryUseItem` | `Alundra/Hero/PlayerManager.cs:947` | bouchon (rend 1 sans son), couture `TryUseItemResultForTests` :952 |
| Pilote | `PlayerManager.cs:1677` (appelé :358) | vide |
| Annulation | `PlayerManager.cs:755` | vide |
| Table de nage | `PlayerManager.cs:176` | 0x20 à 0x24 = Float par défaut |
| Idle/Moving | `PlayerManager.cs:431` | appelle le bouchon |
| Branche verrouillée | `PlayerManager.cs` ~:340 | n'appelle pas l'annulation |
| Cases 0x20 à 0x24 | aucune | un état non porté garde sa valeur |
| `ItemInUse`, compteur, phase | absents (h0a, D-H-1) | |
| `Slope_18c` du héros | `EntityScriptProxy.cs:2201` ; `TerrainProbe.cs:44` | porté |
| `AnimFlags`, `HitAnimByte` | `EntityScriptProxy.cs:342` ; `EntityScriptProxy.HitPass.cs:30` | portés |
| Invulnérabilité `0x40` | `Combat/HitPass.cs:128` ; `Ai/Projectiles/ArrowAi.cs:100` | portée |
| Hors collisions `0x80` | `Physics/EntitySupport.cs:73` et `:45` ; `Physics/EntityCollision.cs:37` et `:101` | portée |
| Vitesse, accélération, son d'animation | `Physics/ScriptedMotion.cs:720` ; `EntityScriptProxy.cs:338` | génériques, portés |
| Ralentissement du drapeau `0x08`, bottes | `ScriptedMotion.cs:765` ; `BootsLevel` :1002 | porté |
| Murs de coin | `ScriptedMotion.cs:972` (`BlockedCorners`) | miroir du moteur, sans règle de cape |
| Masque de marche | `CellsCollisionField.cs:147` et `:167` ; `EntityScriptProxy.cs:683` ; `WorldProxy.cs:2271` ; `EntitySpawnFactory.cs:713` | `0x40`, `0x01`, `0x1000` |
| Pas de sable | `PlayerAnimationEffects.cs:198` et `:212` | bouchon nommé E20.e2 |
| Ombre | aucun rendu (`EventProgramRunner.cs:2635-2640`) | absent |
| Garde du menu Start | `UI/Inventory/InventoryDirector.cs:419-422` | absente (h0a, a8) |
| Coffre F255 | `Ai/Objects/PickupAi.cs:16-21` | absent |
| Choix de l'objet du Rond | `InventoryDirector.cs:988` | porté |
| Préréglages de test | `Alundra/SaveGames/TestSaves.cs:45` (`Preset` accepte `Item` et `ItemCounts`) | aucune cape |

Aucun fichier de la DLL ni aucun test ne contient la cape (recherche `sand`, `cape`, `0x80034320`, `0x80035260`).

**h0a** (`docs/plan-e20-heros.md`, §1.30.1, READY, non faite) fournit le cadre. La cape en reprend les trois entrées de table, que D-H-3 laisse en bouchons : départ, pilote, annulation (défaut). Elle en dépend.

## 6. Ce qu'il faut ajouter : tranche E20.h2 (nom libre ; l'annexe de 2026-10 l'appelait h2)

**Prérequis.** h0a (cadre, champs, annulation, garde du menu, branche verrouillée). Aucune dépendance sur g1a/g1b : la cape ne porte rien.

**Périmètre.**
1. Fonction pure du départ à deux branches et boucle d'entités dédiée (sans porte de sujet), dans `Alundra/Hero/`.
2. Entrées de table de h0a pour 0x20 : départ, pilote, annulation par défaut.
3. Cinq états dans `MovePlayer` : 0x20 et 0x24, 0x22 et 0x23, 0x21. Le cas 0x21 (« ItemOnly ») sert aussi 0x31 et 0x34, que d'autres tranches reprendront.
4. Règle de terrain du héros en cape : « sable seulement, à son niveau ».
5. Préréglages de test et recette.

**Hors périmètre.**
- Poussière du pas (E20.e2) et ombre (aucun rendu).
- Courants (E20.i2).
- Coffre F255.
- Blessure du héros (E20.c2b) : l'invulnérabilité se teste au niveau de la passe de coups.

**Le terrain, côté moteur.**
- `CharacterControllerComponent.IsHorizontalMoveBlocked` (`CasaEngineMonogame/CasaEngine/Framework/Scene/Entities/Components/CharacterControllerComponent.cs:1330-1362`) échantillonne chaque coin avec `TrySampleGround(position, MaxValue, Settings.WalkabilityMask, …)`. La position passée a pour Z `pied + StepHeight`. Le coin est bloqué si le sol n'est pas `IsWalkable` ou est plus haut que `pied + StepHeight`.
- La sonde du sol d'appui (`:1584`) ignore `IsWalkable`.
- Le masque est opaque ; la DLL le réécrit à l'exécution (`EntityScriptProxy.cs:683`).
- **Voie sans moteur** : un bit de masque « cape » que le champ de la DLL lit (propriété de sol sable, Z ≈ pied), posé à la mise en route de la cape et retiré à son annulation.
- Il manque encore la partie « plus bas = mur », car le moteur laisse descendre ; il faut vérifier que la règle du champ la couvre (Z exact avec tolérance flottante).
- **T0 doit sonder cela** sur les terrains F1 à F4. Si la voie échoue, c'est un **manque moteur à consigner**, pas à contourner.

**Tâches.**
- **T0** (annexe, sans code) :
  - ranger mes scripts dans `docs/plan-e20-annexe/e20-h2/` ;
  - clés d'oracle (tables des §2.2 à 2.7) ;
  - sonde du masque ;
  - mesure de l'horloge d'animation (72, 72, 16, 32) ;
  - mesure de l'écart O-G3-2 au premier tick (l'octet d'animation lu une image plus tard dans la DLL).
- **T1 phase A** : fonctions pures et tests rouges puis verts, aucun changement de production.
- **T2 phase B** : câblage (entrées, cinq états, masque, règle de terrain).
- **T3** : préréglage, arcs, plan-verifier avant, un verifier frais après.

**Budget.** Un `executor`, deux tentatives ; `plan-verifier` avant ; un verifier frais après.

**Arrêts.** Besoin de toucher au moteur ; un scénario de l'oracle qui diverge au-delà d'une épingle de tick ; la règle de terrain non exprimable par le masque.

**Tests existants qui bougent.** `Alundra.Tests/Hero/PlayerManagerTests.cs:111-113` (0x20 comme état non porté). À remplacer par un autre état non porté ; liste à recompter au HEAD de départ.

## 7. Tests et recettes

**Clés rejouées (à reprendre en tests).**
- Départ, branche 1 : la grille pente 0 à 7 × {0, 1, 2, 0x2B} (32 lignes).
- Départ, branche 2 : les 12 lignes d'état et de force du §2.2, plus la pente non testée.
- Recouvrement : bornes de X, Y et Z (§2.2) ; filtres (statut 2, 3 ; `+0x20` ; `+0x28` ; `Flags` ; `AnimFlags`) ; bornes de boucle (emplacement 1 avec compte 1, emplacement 2 avec compte 1, etc.).
- Pilote : lignes du §2.3.
- Chronologies C1 à C5 (§2.5), annulation par verrou, par perte du sol.
- Vitesses : marche et ruée, avec et sans bottes.
- Terrain : F1 à F4.
- Invulnérabilité et hors-collision : tests de la passe de coups et de la sonde d'obstacles avec le héros à l'état 0x22.

**Préréglages à ajouter** (`Preset` avec `Item = 0x20` et `ItemCounts = [(2·0x20+1, 1)]`). Une case dont les quatre coins du héros sont du sable plat :

| Carte | Case (col, rang, hauteur) | Région |
|---|---|---|
| 402 | (9, 16, 1) | rectangle sable 9×4, cols 5 à 13, rangs 15 à 18 ; région de 153 cases |
| 450 | (20, 46, 2) | 20×3, cols 11 à 30, rangs 45 à 47 |
| 19 | (46, 30, 2) | région de 1 081 cases |
| 26 | (7, 34, 1) | 9×6 |
| 406 | (12, 10, 1) | 8×6, sans courant |

**Sauvegardes de l'auteur** (noms seulement) : `tools/Saves/cape-de-sable.sav`, `81-avant-desert.sav`, `82-avant-desert.sav`, `83-before-ancien-sanctuaire.sav`, `90-ancien-sanctuaire.sav`, `96-ancien-sanctuaire.sav`, `100-after-ancien-sanctuaire.sav`, `101-ancien-sanctuaire.sav`.

**Recette.**
1. Rond sur le sable : plonger (72 ticks).
2. Marcher, puis ruer.
3. Viser le bord du sable : l'arrêt.
4. Rond immobile : sortir.
5. Rond sur l'herbe : son 3.
6. Start refusé sous le sable.
7. Dialogue ou scène : le héros remonte aussitôt.
8. Bottes #26 : vitesse pleine.
9. Traverser un PNJ ou une caisse.
10. Pas d'invulnérabilité visible avant E20.c2b.

## 8. Questions pour l'auteur (défaut = comme l'original)

1. **Q-H2-1.** Sous le sable, Alundra ne peut avancer que sur du sable, à son niveau ; le bord, une marche (haut ou bas) ou une case non sable l'arrête. Elle ne sort qu'au Rond. Défaut A : comme l'original. B : la laisser sortir du sable en marchant.
2. **Q-H2-2.** Menu Start refusé tout le temps passé sous le sable. Défaut A : comme l'original (même logique que Q-H4-4). B : autoriser le menu.
3. **Q-H2-3.** Obtention. Le coffre de la 402 est la seule source normale et F255 n'a pas de tranche. Défaut A : cape testée par préréglages et sauvegardes, le coffre vient avec sa tranche. B : placer d'abord la tranche coffre (400 coffres sur 158 cartes ; elle libérerait aussi la Graine magique, le Bracelet d'argent et les tomes par les PM).
4. **Q-H2-4.** Le sable à courant (403 à 405, 19) ne dérive pas encore (E20.i2). Défaut A : hors tranche. B : faire E20.i2 d'abord.
5. **Q-H2-5.** Un dialogue ou une scène remonte le héros d'un coup, sans l'animation de sortie (0x21). Défaut A : comme l'original.
6. **Q-H2-6.** Placement : E20.h2 juste après h0a, au rang de h1. Défaut A.
7. **Aucun défaut avéré de l'original** trouvé sur la cape (le refus de sortie pendant les 16 ticks qui suivent une ruée est voulu).

## 9. Écarts avec les rapports et le plan ; non établi

- **Rapport principal.** « Cape de sable : tout absent » est exact. La remarque « #32 donnée sur les cartes 17, 31, 80, 158, 439 » ne dit pas que ce sont des chargements de test, ni que la vraie source est le coffre de la 402. « #40 : carte 7, test `0x83` » est exact, mais la source de #40 (scène des cartes 17 et 439) est nouvelle.
- **Plan.** O-H-1 (« deux sites `jal`  ») est correct : deux sites propres (`0x800324C0`, `0x8003251C`) plus le site partagé de 0x21. Le plan ignorait le confinement au sable. Le texte de l'annexe `h-g-deps.md` (« conditions de pente 3 sans physique ») est confirmé, le test de murs en est le complément.
- **Non établi.**
  - Où l'histoire exige la cape : aucun script ; le terrain suggère les poches et corridors de sable, mais je ne l'ai pas prouvé.
  - La passe de coups (invulnérabilité) et la poussière n'ont pas été rejouées (stubs). Les cinq lecteurs de `0x80` n'ont été que lus.
  - L'effet sur les IA ennemies qui visent le héros : non lu.
  - La sémantique des bits `0x40000` et `0x80000` des cases à courant du sable.
  - Que le coffre 402 est atteignable depuis la carte 19 : je n'ai que le portail.
  - Les valeurs d'horloge d'animation dans la DLL : à mesurer en T0.

## 10. Fichiers produits (chemins complets)

Dossier : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape/`

**Lecteur et désassembleur**
- `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape/bx.py`
- `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape/scan.py`

**Oracle (copie, exécutée avec `python -I runw.py <script>`)**
- `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape/oracle/runw.py`
- `.../t2-cape/oracle/cape_oracle.py`, `cape_units.py`, `cape_speed.py`, `cape_speed2.py`, `cape_extra.py`, `cape_terrain.py` (même dossier `oracle`)
- Sorties : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape/oracle/out_cape/` (traces `C1` à `C8` et `T_F1` à `T_F4`, `cape_units.stdout.txt`, `cape_terrain.stdout.txt`, `cape_speed.stdout.txt`, `cape_speed2.stdout.txt`, `cape_extra.stdout.txt`, `cape_oracle.stdout.txt`)

**Listings du binaire**
- `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-cape/listings/` : `start_80034320.txt`, `driver_80035260.txt`, `cancel_800350c0_and_helper_800351b8.txt`, `states_0x20_0x24_0x22_0x23_800324b8.txt`, `state_0x21_80032680.txt`, `hero_wall_test_80037488.txt`, `start_menu_guard_8002bb94_8002bc90.txt`, `walkstep_sand_effects_80030074.txt`, `dispatcher_8003499c.txt`, `tryuseitem_8002ed64.txt`, `give_item_handler_80034108.txt`, `moveplayer_head_80031b50.txt`, `hero_damage_entry_80031a68.txt`, `force_80036614_and_drift_800366fc.txt`, `gravity_and_water_slowdown_80036860.txt`, `tables.txt`.

**Données et recensements** (scripts `t_*.py` à la racine du dossier, sorties dans `.../t2-cape/out/`)
- Recensement des cases : `.../t2-cape/gp_census.py` (sorties `gp_census.out`, `gp_census.json`).
- Pentes, rectangles, composantes : `t_cells.py`, `t_rects.py`, `t_components.py`, `t_belts.py`, `t_walk.py`.
- Cartes et sources : `t_graph.py`, `t_pickups.py`, `t_entities_cape.py`, `t_chests_sand.py`, `t_ents_on_sand.py`, `t_corpus_cape.py`, `t_anim_any.py`, `t_callers.py`, `t_str36.py`.
- Binaire : `t_itemuse_readers.py`, `t_animflags.py`, `t_anim_readers.py`, `t_cur_anim.py`, `t_getnum.py`, `t_inv_direct.py`.
- Affichage de programmes : `prog.py` ; sorties `out/prog_439_B20.out`, `out/prog_439_B22.out`, `out/prog_007_B3.out`, `out/prog_017_B1.out`, `out/prog_031_B4.out`, `out/prog_080_B1.out`, `out/prog_158_C1.out`.
- Vue de carte : `t_ascii.py` ; sorties `out/t_ascii_402.out`, `out/t_ascii_403.out`.