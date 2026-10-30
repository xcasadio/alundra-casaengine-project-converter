# Critique fraîche de la découverte E20.h4f2 (tome d'eau 2, objet `0x2E`)

Lecture seule. Je n'ai rien écrit dans le dépôt, rien commité, et lancé ni construction ni test dotnet. Le code de la DLL est lu par `git show` et `git grep` à `1d3b049f`. Les docs sont lues directement, y compris l'annexe commitée d'h1. Je n'ai pas lu le code de h1 en cours dans l'arbre.

## 0. Verdict d'ensemble

- **Tous les faits porteurs vérifiables tiennent**, au binaire (mon désassembleur) et par mes propres modèles.
- **Quatre corrections et un complément**, détaillés au §3 :
  - le total de vecteurs est 11 088, pas 12 088 ;
  - l'affirmation « aucun test ne prend `0x2E` pour un bouchon » cessera d'être vraie quand h1 phase B sera commitée ;
  - la liste des libérations « bords : 229 » est imprécise ;
  - la phrase « 36 + 2 mots » de P15 ne s'additionne pas ;
  - la dépendance à h1 est un ordre d'exécution du plan, pas du code.
- **Un cas oublié**, mesuré par une clé neuve : l'interruption d'un deuxième lancer détruit les billes encore en vol du premier (§4.1).
- Le rapport reçu s'arrête à « **Phases : A (inerte en production : ta** ». Les phases, les tests existants avec les cinq sommes, les risques, les défauts de l'original, les questions et les chemins sont **NON VÉRIFIABLES**. Je fournis mes propres listes au §6.
- **Limite d'indépendance.** La machine MIPS qui produit les clés et les vecteurs est celle du découvreur (confirmée par les critiques d'h4d2 et d'h4e1). Mon indépendance porte sur :
  - mon propre désassembleur `cx.py`, avec lecture à la main des listings ;
  - trois modèles écrits de zéro (pilote, annulation, soin) ;
  - un contrôle de la récurrence d'orbite sur les 85 clés ;
  - des scénarios neufs.

## 1. Ce que j'ai copié, rejoué, écrit

**Copié.** Le dossier de travail du découvreur, `t2-next/h4f2/w` (bancs `h4o`, `tools`, `vech`, `lst0`), dans `H/w`, où `H` désigne mon dossier `t2-next/h4f2-critic/`. J'ai pris celui-ci parce qu'il contient les scripts `water2_*` à rejouer.

- Sa base est **byte-identique** à l'annexe commitée `docs/plan-e20-annexe/e20-h4f1/disc/w`. `diff -rq` ne signale que les fichiers ajoutés par h4f2.
- Binaire : SHA-1 `a705f8da…` vérifié.

**Rejeu depuis ma copie, `python -B`.**

| Objet | Résultat |
|---|---|
| 85 clés, exécution A (6 processus) et B (4 processus) | Les deux manifestes sont identiques et égaux à celui du découvreur (SHA-1 `e18e076a…`, MD5 `e1a6c087…`). Les 85 JSON sont `cmp`-identiques. 85 clés sans lecture non initialisée. |
| 3 fichiers de vecteurs, régénérés | MD5 identiques : `72c4e554…` (pilote), `fcb9f893…` (annulation), `265dee04…` (soin). Rejeu depuis mémoire vide : 8 603, 700 et 1 785 sur autant. |
| `c75_tuples.py` | Sortie identique : 1 686 appels du vrai C75, 0 écart. |
| `vec_selftest_w2.py` | 80 mutants tués sur 80 non équivalents, 4 équivalents déclarés. Seules les 3 lignes h4f1 manquent, car je n'ai pas passé le second argument. |

**Écrit par moi.** Les fichiers sont dans `H/scripts/`, sauf `crit_scen.py` qui est dans `H/w/h4o/`.

- `cx.py` : lecteur de l'EXE et désassembleur R3000.
- `facts1.py` : tables.
- `m2_driver.py` : modèle du pilote `0x80035790`, de la garde, de l'annulation générale `0x800350C0`, de `0x80034C54`, de `DestroyNoFx` et du soin, avec 25 mutants.
- `m2_cancel_heal.py` : modèle direct de l'annulation et du soin plein.
- `orbit2.py` : récurrence de l'orbite, mots de naissance et position, sur les 85 clés.
- `timeline.py`, `freed.py` : extraction des événements par clé.
- `crit_scen.py` : 12 clés neuves.

## 2. Verdict par fait porteur

La numérotation est celle du rapport.

| Fait | Verdict | Base |
|---|---|---|
| 1 (wrapper : indices 14 et 15 → `0x80036404` → `0x80035790`, `a0 = [0x80127164]`) | CONFIRMÉ | Table `0x800235F4` lue, désassemblage. L'épilogue incrémente le compteur puis libère l'objet si la valeur rendue est non nulle. |
| 2 (deux comparaisons de `s0` avec `0x2D`) | CONFIRMÉ | Listing : seuls `0x800357F8` et `0x80035984` lisent l'objet. Le second argument des deux soins n'est pas lu. Les 8 mots jamais exécutés (181/189) sont exactement `0x80035804-0x8003580C` (3) et `0x80035990-0x800359A0` (5), les branches `0x2D`. |
| 3 (table `0x8002357C`, 6 enregistrements, sentinelle `0x800235D0`) | CONFIRMÉ | Mon lecteur : valeurs identiques ligne à ligne. |
| 4 (mots de naissance, angles −216, −251, −30, durées) | CONFIRMÉ | Calcul à la main du reste à la C. 424 naissances des 85 clés : tous les mots conformes. |
| 5 (annulation : indices 14 et 15 → `0x80035148` → `jal 0x80034C54`) | CONFIRMÉ | Table `0x800233EC`. `0x2B` va à `0x800351A0`, « neutre » mais il remet quand même le mot d'objet à 0. |
| 6 (piste XA 6) | CONFIRMÉ | Octet `0x80023365+0x2E` = 6. `TomeTracks` = `{0,1,6,6,2,3,4,5}`. `TomeStartTests` épingle `(0x2E, 6)`. |
| 7 (calendrier de `cast_pf`) | CONFIRMÉ | Mon extracteur indépendant : 42, 62, 82, 102, 122, 142 ; phase 1 à 142 ; soin et son 48 à 172 ; `0x34` à 202 ; héros libre à 228 ; lâchers à 352 et 392 ; atterrissages à 392 et 432 ; objet libéré à 393 ; dernière bille partie à 433 ; 3 pas de générateur à 352 et à 392. |
| 8 (orbite) | CONFIRMÉ | Ma récurrence, écrite d'après le listing de C75 : **84 375 ticks, 0 écart** sur rayon, angle, durée et mode. Positions exactes sur 84 225 ticks. Les 150 écarts de position sont tous sur 11 clés de mur ou de bord (serrage). Animation 0 → 1 à S+24 et boîte 20×14 → 24×16 vérifiées sur les 6 billes. |
| 9 (billes jamais candidates) | CONFIRMÉ | 3 pas de générateur « sans cible » à 352 alors que les 3 petites billes orbitent à moins de 36 px. |
| 10 (Rond tenu : chiffres) | CONFIRMÉ | Voir la précision au §3 (C4). |
| 11 (interruptions) | CONFIRMÉ | Mon extraction des 24 clés `hurt` : frontière T ≤ 202. Z 524290 pour une bille née au tick même (`hurt43`, troisième effet de `hurt83`, sixième de `hurt143`). `lock360` : trois effets à Z 4 587 521. |
| 12 (table de cases) | CONFIRMÉ | Libérations 229, 353 (1 à 3 cases libres) et 393 (4 à 6). |
| 13 (bords, relief) | CONFIRMÉ | Morts à x = 9, y = 6, x = 1238, y = 953, X = 110 ; ticks 58, 79, 100, 116, 134, 184 pour `edge_west_x20`. `walk_west_to_edge` : dernière mort à 266, objet libéré à 267. |
| 14 (cibles) | CONFIRMÉ | 54 pas de générateur = 6 touches × 9. |
| 15 (soin) | CONFIRMÉ | Alarme son 400 à 1, 47, 93, 139 pour `cast_hpbig`. `LowHpAlarmCounter` existe à `1d3b049f`. |
| 16 (`tgt_drop_near_hp50` inutile) | CONFIRMÉ | La cible tombe à 0 PV à 389, le statut reste 2. |
| 17 (rien ne s'appelle `WaterTome`) | CONFIRMÉ | `git ls-tree` : 7 fichiers dans `Alundra/Ai/Items/`. |
| 18 (`HeroHeals.LargePotion` équivalent à `0x80033274`) | CONFIRMÉ, renforcé | Mon désassemblage : `PV = PV max` sur `a0`, 8 appels `0x8003BDD8(0, 14, 0, …)`, décalage `<<11` sur la case `4i`, forces `×448` sur `(8+4i)&31`, `ForceZ 0x30000`, ni son ni tirage. Le C# lu coïncide. Les deux tables 32 valeurs de `NativeEffects` sont égales à `0x80023654` et `0x80023694`. |
| 19 (zéro écart du soin) | CONFIRMÉ | Mon modèle de `0x80033274`, écrit indépendamment : **1 785 vecteurs sur 1 785**, dont 595 avec `a0` autre que le héros. L'annexe h1 §6 a rejoué le vrai C# de `LargePotion` sur 138 vecteurs. |
| 20 (`Emit` : ordre inobservable) | NON VÉRIFIABLE | Exige d'exécuter le C#. Cohérent avec le P2 d'h1. |
| 21 (pas de constante pour `0x30`) | CONFIRMÉ | `NativeEffects.cs:15-18` : `LifeVesselSfx = 0x31` et `MagicSeedSfx = 0x36`. Le P5 d'h1 résout 3, 48, 49, 50 et 400. |
| 22 (entrées de `PlayerManager`) | CONFIRMÉ | `CancelItemMode` :847-885, constantes :1119-1131, `StartItem` :1150, `UpdateItemUseDriver` :2061, `TomeStart` :1214. |
| 23 (une seconde inscription lève) | CONFIRMÉ | `NativeSpriteRegistry.cs:82`. |
| 24 (précédent de partage) | CONFIRMÉ | `EarthTome1Ai.SpriteTypes = {16, 23}`. `FireTome1Ai.Keys = {C63}`. |
| 25 (aucun test ne prend `0x2E` pour un bouchon) | CORRIGÉ | Voir C2. |

Autres éléments du §4 du rapport :

- **Vecteurs.** Le tableau est exact : 8 603, 700 et 1 785 vecteurs ; 486, 183 et 595 `binary_only`.
- **Classes.** Mes recomptes retrouvent les classes à compter :
  - 114 non-préfixes dans le pilote : 112 au tick du soin et 2 dans l'annulation ;
  - 123 phases 2 dont le premier orbe a le statut 0 ou 4 ;
  - 2 213 gardes échouées avec l'objet `0x2B` ou 0.
- **Tables sin/cos.** Utilisées telles que lues à `0x800204F0` et `0x800206F0`.
- **Appelants dans le binaire.** Le pilote n'a qu'un appelant (`0x8003640C`) et `0x80034C54` aussi (`0x80035150`). Le soin `0x80033274` en a trois :
  - `0x80033F80`, le ramassage ;
  - `0x80034720`, la grande potion, qui soigne seulement si PV < PV max puis joue le son `0x32` ;
  - `0x800359A8`, le tome d'eau 2.
  
  Le tome d'eau 2 soigne donc sans garde, et c'est bien une différence avec la potion.
- **Mot de compteur de soin.** Le mot `0x80127118` n'est touché par aucune autre fonction : balayage de tout le binaire, 4 accès, tous dans ce pilote.
- **Registre.** Aucune clé de registre n'est ajoutée : l'orbe de l'eau 2 est le sprite 19 du pilote partagé.

## 3. Corrections

- **C1. Total de vecteurs.** Le rapport écrit « 12 088 vecteurs » (§0 et §4). Le journal du découvreur dit 8 603 + 700 + 1 785 = **11 088**. Les comparables font 8 117 + 517 + 1 190 = 9 824.
- **C2. Tests existants qui bougeraient.**
  - À `1d3b049f`, aucun test ne prend `0x2E` pour un bouchon par la voie de production : `HeroItemUseTests.A3` passe par les coutures et `A4` prend la cape.
  - L'annexe d'h1, `t0/census.md`, annonce « **Silent stubs that stay (p7): 5, `0x1F`, `0x20`, `0x2D`, `0x2E`, `0x32`** ». Le plan d'h1 (§1.30.5 T2 (p7)) prévoit un test de la table qui les épingle.
  - Comme h1 passe avant h4f2 (D-E20-89), ce test de h1 sortira `0x2E` de la liste des bouchons quand h4f2 câblera l'objet. Il faut le nommer dans la liste des tests qui bougent, pour `0x2D` (h4f1) comme pour `0x2E` (h4f2).
  - [INFÉRENCE : je lis le plan et le census, pas le test commité.]
  - Par ailleurs, les cinq sommes du registre ne bougent pas à h4f2 : elles bougent à h4f1, qui inscrit `(C, 75)`. Je n'ai pas pu localiser les « deux épingles littérales 31 » : NON VÉRIFIÉ.
- **C3. « Bords : 229 ».** Seules les quatre clés où les six billes meurent libèrent à 229 : `edge_west_x20`, `edge_north_y10`, `edge_east_x1235` et `edge_south_y950`. `edge_west_x50`, `edge_west_x60` et `edge_north_y40` libèrent à 393.
- **C4. Rond tenu : la fenêtre de relance.** La relance n'a lieu que si le Rond est tenu au tick qui suit un lâcher, quand la durée vaut encore exactement 0.
  - D'où les deux fenêtres 353 et 393.
  - Un appui qui commence plus tard est inoffensif. Ma clé `hold_375_400` le montre : le groupe 1 atterrit à 392 comme sans appui, le groupe 2 est seulement retardé à 418, l'objet est libéré à 419, et le résultat est identique en binaire et en `_circfix`.
- **C5. P15.** « 36 + 2 mots » ne s'additionne pas. La table fait 6 ticks + 36 valeurs + la sentinelle, soit 43 demi-mots.
- **C6. Dépendance à h1.** CONFIRMÉ pour le code : `HeroHeals.LargePotion` existe depuis e0c. Mais la table du plan (§1.31, ligne h4f2) liste h1 comme prérequis, et D-E20-84 dit « h4f2 après h1 ». C'est un ordre d'exécution, qui sert aussi à ne pas créer deux constantes pour le son `0x30`. À écrire ainsi.
- **C7. Dépendance à h4f1.**
  - h4f1 est en pause de relecture (Q-H4F1-R, révision 3 non relue).
  - Sa décision D-H4F1-1 donne `Drive(héros)` et D-H4F1-11 `Drive(héros, entités, compte)`, sans paramètre d'objet.
  - L'argument d'objet que h4f2 réclame n'y figure pas. Les vecteurs d'h4f1 se classent déjà par l'argument du pilote : il lui en faut un aussi.
  - Il faut l'ajouter dans h4f1 avant qu'il soit commité, sinon h4f2 change une signature.

## 4. Manques

1. **Annulation d'un deuxième lancer qui détruit les billes du premier.** C'est le cas oublié principal.
   - L'objet est libéré à 393 alors que les trois petites billes volent jusqu'à 432 : un nouveau Rond lance un nouveau tome (PM 3 → 2).
   - Une interruption de ce nouveau tome appelle `0x80034C54`, qui balaie **toutes** les entités de type 19 au statut Normal, sans distinguer le lancer d'origine.
   - Clé `recast394_hurt400` : trois effets 26 à Z 4 587 521, les trois billes en vol détruites, le nouveau tome annulé, son 23 du héros, animation `0x31` puis `0x1C` à 404, libre à 415. `recast394_lock400` donne les mêmes trois effets.
   - Ce cas n'existe pas dans les 85 clés (`circle_hold_393_400` lance un nouveau tome sans l'interrompre).
   - Même mécanisme qu'en eau 1, mais la fenêtre est plus longue ici (39 ticks).
2. **Billes à l'atterrissage.** `lock392` (annulation en tête du tick 392) : six effets 26, les trois du groupe 1 à Z 1 (pas d'effet de bris 8) et les trois autres à 524 289. `lock380` : trois effets à Z 5 570 561.
3. **Compteur de soin.** À un nouveau lancer, il garde 60 (périmé) jusqu'à la sentinelle du compteur 140. C'est cohérent avec D-H4F1-3 (pas de remise à zéro au départ), mais un test qui compare la colonne `heal` doit prédire 60.
4. **Appelant non listé de l'annulation générale.** `0x800327B4` est la branche de mort (`PV == 0`, `0x800327A4`). Le commentaire de `CancelItemMode` ne la cite pas, mais D-E20-5 la renvoie à E18. À noter pour E18 : `CancelItemMode` doit rester l'entrée unique.
5. **Mutants du C# qu'aucun test ne peut tuer ou qui demandent une assertion précise.**
   - Équivalents : `base ± 256` dans la table (reste à la C) ; `p0 ↔ p1` sur les lignes 1 à 3 (3584 des deux côtés) ; la bascule de mode retirée tue seulement par les petites billes ; `item != 0x2E` à la place de `item == 0x2D`, car les vecteurs n'emploient que ces deux objets.
   - Le reste à la C contre `& 255` pour l'angle de naissance : les positions ne le voient pas, car le premier C75 normalise par `& 255` (34, 255, 220). Seuls les mots du tick S le tuent.
   - `PV = max(PV, PV max)` contre `PV = PV max` : seule `cast_hpover` (13/12) le tue, et c'est une clé « inatteignable en jeu ». Il faut la garder.
   - L'ordre soin puis son : invisible sans un faux `ISoundPlayer` qui lit les PV à l'appel (patron `r-ordre` d'h1).
6. **Nom de classe.** Mettre la table et le pilote de l'eau 2 dans `WaterTome1Ai` est cohérent avec D-H4F1-1 (« h4f2 y ajoute la table »), mais la classe `…1…` héberge alors les deux tomes. Défaut : garder ce nom.

## 5. Mes clés supplémentaires

12 clés neuves, deux exécutions de manifeste identique (MD5 `26fce0d9c631abd3404e46519df2a60f`), 0 lecture non initialisée. Elles sont dans `H/xA/` et `H/xB/` ; le générateur est `H/w/h4o/crit_scen.py`, repère binaire (DLL = Z − 1).

| Clé | MD5 | Ce qu'elle mesure |
|---|---|---|
| `recast394` | `40d489d4…` | Un nouveau tome à 394 (PM 3 → 2). |
| `recast394_hurt400` | `a82561c8…` | Voir §4.1. |
| `recast394_lock400` | `d85f70aa…` | Voir §4.1. |
| `lock392` | `1cab9b35…` | Voir §4.2. |
| `lock380` | `feaa4426…` | Voir §4.2. |
| `hold_375_400` | `ee5c5a4d…` | Voir C4. |
| `hold_375_400_circfix` | `6d2a6bf2…` | Voir C4. |
| `hold_1_300` | `30414d8b…` | Rond tenu depuis le lancer : aucun lâcher avant le tick 520. |
| `hold_1_300_circfix` | `85248224…` | Idem, avec la correction. |
| `recast_late` | `778baeaa…` | Un nouveau tome à 440, calendrier intact. |
| `cast_hp1of1` | `97715bee…` | Soin et son 48 à pleine vie. |
| `cast_hp0of12` | `2c4d92ff…` | Héros mort au tick 1 : aucun intérêt, ne pas porter. |

## 6. Mes listes pour les sections absentes du rapport

**Sondes de la DLL à ajouter en T0** (valeurs à écrire avant, une sonde contredite est un arrêt) :

- **P16.** Après un nouveau lancer à 394 et une interruption à 400 : trois effets 26 à Z 4 587 520 (repère DLL), les trois billes du premier lancer détruites, l'objet libéré à 400, le compteur de soin toujours à 60.
- **P17.** `lock392` : six effets, trois à Z 0 et trois à 524 288.
- **P18.** `hold_375_400` : atterrissage du groupe 1 à 392, lâcher du groupe 2 à 418, objet libéré à 419.

**Tests existants qui bougeraient (prédit).**

- Le test de table (p7) d'h1.
- Les cinq sommes ne bougent pas à h4f2.
- Inchangés : `HeroItemUseTests.A3` et `A4`, `TomeStartTests.T1(0x2E, 6)`, `ItemEffectsTests`, `HeroHealsTests` et la liste des préréglages.

**Risques.**

- h4f1 non relu, sa signature `Drive` sans objet (C7).
- L'arbre partagé avec h1 : les trois lignes de `PlayerManager` en conflit, exécution sérielle.
- La collision du nom de la constante du son `0x30` avec h1.
- E18 : la mort n'appelle pas encore l'annulation.

**Défauts de l'original trouvés.**

- La relance du lâcher à chaque tick de Rond tenu, deux fenêtres (déjà corrigée par Q-H4F1-1).
- Le couplage entre lancers (§4.1).
- Le soin joué à pleine vie.

**Questions à l'auteur**, en termes de jeu, avec le défaut proposé (D-E20-83) :

1. Si Alundra est touché pendant la pose d'un deuxième lancer d'eau 2 pendant que les trois dernières billes du premier volent encore, ces billes éclatent d'un coup. Garder ou corriger ? Défaut : garder, comme l'original (rare, et sans coût visible).
2. Le tome d'eau 2 soigne et sonne même à pleine vie, ce que la grande potion refuse. Défaut : garder.
3. Tenir Rond gèle toujours la descente des billes ; seule la relance est corrigée. Défaut : comme h4f1.

## 7. Chemins

- Dossier : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4f2-critic/`
- Scripts : `scripts/cx.py`, `facts1.py`, `m2_driver.py`, `m2_cancel_heal.py`, `orbit2.py`, `timeline.py`, `freed.py` ; `w/h4o/crit_scen.py` et la copie du banc dans `w/`.
- Sorties : `out/m2_driver_all.log`, `out/orbit2.log`, `out/c75_tuples_mine.txt`, `out/selftest_w2_mine.log`, `out/vecA.log`, `out/freed_mine.txt`, `facts1.out`.
- Clés rejouées : `keysA/`, `keysB/` ; clés neuves : `xA/`, `xB/` ; vecteurs régénérés : `vecA/`.
- Fichiers du dépôt lus à `1d3b049f` : `dll1d3b/PlayerManager.cs`, `dll1d3b/HeroItemUseTests.cs`.