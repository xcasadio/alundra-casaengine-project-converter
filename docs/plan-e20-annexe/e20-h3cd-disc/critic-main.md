# Critique frais de la découverte « h3c-beans » (E20.h3c haricots, E20.h3d pot magique)

Lecture seule. Je n'ai rien écrit dans le dépôt ni dans le sous-module, rien commité, et je n'ai lancé ni build ni test dotnet. Le DLL et le moteur ont été lus par `git show HEAD:` (HEAD `4f7d7a42`, l'arbre sale de l'executor n'a pas été touché). Le binaire est `ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`, vérifié.

## 0. Verdict global

Le rapport tient. Tous les faits du binaire qui portent une décision sont CONFIRMÉS : relus au désassemblage, rejoués dans l'oracle, et le grand saut du pot refait par un scénario neuf (§4). Je corrige trois points de détail. Je relève sept manques, dont un test supplémentaire à écrire : la cinquième épingle du registre, qui manque. L'affirmation « rien côté moteur » reste NON VÉRIFIABLE sans exécution, mais tout ce que j'ai lu la soutient.

## 1. Ce que j'ai refait

| Vérification | Résultat |
|---|---|
| Désassemblage (capstone) de `0x80034224`, `0x80035204`, `0x80034ACC`, `0x800350C0`, `0x8003499C`, `0x8007BB30`, `0x8007F7CC`, `0x800619DC`, `0x8007BB9C`, `0x8003A774`, tables `0x8002339C`, `0x800233EC`, `0x8002821C` | conforme au rapport |
| Balayage de l'image : appelants (`jal`, `j`, mots de table) et immédiats `0x199`/`0x19A` | voir F1 et F9 |
| Vecteurs aléatoires contre le vrai code, graine neuve : départ, pilote, annulation, C73, E21, aiguillage | 6000 vecteurs, 0 écart, couverture 63/63, 23/23, 34/34, 27/27, 43/43 |
| Idem pour A20 et C74 | 8000 vecteurs, 0 écart, couverture 3/3 et 124/124 |
| Scénarios stockés `beans_basic`, `hurt`, `water`, `carry_long` rejoués depuis une copie | identiques octet pour octet |
| `goldens_pot.json` rejoué depuis une mémoire vide, lectures non listées interdites | 50 vecteurs, 0 différence, 0 lecture hors liste |
| Scénario neuf (voir §4) : le héros marche, saute sur un pot réveillé, attend, saute | confirme F18, F19, F20 |
| Recensements indépendants : pots, sauvegardes, codes natifs, scripts de carte, pente, gravité | confirment F24 à F27 |
| Lecture du HEAD de la DLL et du moteur pour chaque citation de fichier:ligne | exacte, sauf les corrections de §3 |

## 2. Verdicts sur les faits porteurs

**Binaire (départ, pilote, annulation)**

| Fait | Verdict | Preuve ou nuance |
|---|---|---|
| F1 : `UseItem` aiguille `0x1F` vers `0x80034224` ; seuls appelants directs `0x800349FC`, `0x80035108`, `0x80036394` ; sorties `[0x80127164]=objet`, `[0x8012715C]=0`, `[0x80127160]=0` | CONFIRMÉ | Balayage de l'image : aucun autre `jal` ni `j`. L'aiguillage `0x800350C0` est appelé depuis 8 sites, pas 5 (voir §3, point 4). |
| F2 : refus avec le son 3 (porteur, `+0x18C==4`, objet en cours) ; `SpawnWarpEntity(H, 0, 1, x, y, z, 0)` ; liens ; décalages | CONFIRMÉ | Une coquille de prose est à corriger (§3, point 1). |
| F3 : pilote | CONFIRMÉ | Lien nul ou `type!=1` rend 1 ; pente `!=4` rend 0 ; pente 4 annule puis rend 1. |
| F4 : annulation | CONFIRMÉ | Test de `+0x24`, effet global 8 à la position sans décalage de Z, `DestroyEntity` à un argument. `0x8003A774` pose aussi `E+0x10=4` et efface `[E+0x28]+0x2C`. |

**Binaire (C73 et E21)**

| Fait | Verdict | Preuve ou nuance |
|---|---|---|
| F7 : C73 | CONFIRMÉ | Lu et rejoué (27/27). |
| F8 : E21 | CONFIRMÉ | Lu et rejoué (43/43). La suite continue sur le chemin d'E12 sans le test du trou ni la coupe d'herbe. |
| F9 : `0x199` n'apparaît qu'en `0x8007F7E8` | CONFIRMÉ | Balayage des immédiats `0x199` et `0x19A`. Seul E21 les contient. |
| F10 : drapeaux `0x332380`, boîte 21×15×16, décalage (-10,-7,0), effet de bris 8, pas d'attaque | CONFIRMÉ | En-tête lu dans `map_alundra.json`. Aucune des 24 images du haricot n'a de données de collision, contre 28 sur 108 pour la bombe. |
| F11 : chronologie, portées | CONFIRMÉ | Rejeu identique ; drapeaux `0x332390` après le lancer, `0x3323C0` après l'atterrissage. |

**Binaire (pot, A20 et C74)**

| Fait | Verdict | Preuve ou nuance |
|---|---|---|
| F12 : en-tête du pot (`MoreFlags 128`, `CanPickup 96`, programmes 20 et 74, boîte, type `0x199`) | CONFIRMÉ | Drapeaux `0x6080` : Collidable, NoObstacleSlide, NoRiders, pas de Gravity. |
| F13 : A20, table de sauts, C74 | CONFIRMÉ | Lu et rejoué (3/3 et 124/124). |
| F14 et F15 : trois champs d'effet, deux tirages seulement si l'effet est obtenu | CONFIRMÉ | Les lois sont celles de l'étincelle de `BombAi.MakeSpark`, plus `ForceZ=0x20000`. |
| F16 : sons 31, 86 et effet global 14 | CONFIRMÉ | `sfx_0031.wav` et `sfx_0086.wav` existent ; 29 effets exportés. |

**Mesures de l'oracle sur le pot**

| Fait | Verdict | Preuve ou nuance |
|---|---|---|
| F17 : réveil par le haricot (anim 1, effet 14 aux ticks 65, 69, ... 85) | CONFIRMÉ | Rejeu identique. Au tick d'atterrissage L+1 E21 voit un appui nul ; il réveille le pot à L+2, car l'appui du haricot se recalcule à la passe des listes. |
| F18 : grand saut | CONFIRMÉ | Voir §4, mon scénario retrouve les mêmes valeurs. |
| F19 : saut pendant l'anim 3 donne un saut normal | CONFIRMÉ | Voir §4. |
| F20 : pot dormant, saut normal de 27,5 px | CONFIRMÉ | Voir §4. |
| F21 et F22 : lecture de l'appui à L+2, conditions du réveil | CONFIRMÉ | Cohérent avec F17. |
| F23 : le pot se rendort à chaque entrée dans la carte | CONFIRMÉ (par construction) | L'entité est recréée au chargement. |

**Données (cartes, pots, sauvegardes)**

| Fait | Verdict | Preuve ou nuance |
|---|---|---|
| F24 : 39 pots sur 16 cartes ; 33 natifs sur 15 cartes ; 6 pilotés par des scripts de la carte 60 | CONFIRMÉ | Recensement indépendant par identifiant de sprite 153. Le sprite 153 est le seul à porter A20 ou C74 ; C73 et E21 sont sur le sprite global 1 seul. |
| F25 : aucune des 30 cartes de la chaîne n'a de pot ; donneurs : carte 144 (Nava), cartes 17 et 439, objet posé sur la carte 11 | CONFIRMÉ | Liste lue dans `StopSoundSitesTests.ChainMaps`. Nava donne l'objet 31 par `0x82 [31]`, une seule fois (drapeau G901). |
| F26 : géométrie de la carte 144 | CONFIRMÉ | Pot en (11,15) ; corniche (10..13,14) à la hauteur 4 ; coffre en (10,14) ; colonne 14 à 5 ; (11,16) et (11,17) à 1, sans obstruction. |
| F27 : 122 sauvegardes, 66 avec les haricots, six sur une carte à pot | CONFIRMÉ | Même liste. Aucune n'a les haricots sur Rond. |
| F28 : aucun préréglage actuel ne contient les haricots | CONFIRMÉ | `bombe-m14` est à la ligne 240. Le helper `Loadout(params int[] extraItems)` accepte `31` directement. |

**Portage au HEAD**

| Fait | Verdict | Preuve ou nuance |
|---|---|---|
| F30 : trois sites de `PlayerManager` (859, 1115, 2026) et les bouchons | CONFIRMÉ | Plus aucun autre site ne teste `BombItem`. |
| F31 : le registre ne contient aucune des quatre clés | CONFIRMÉ | `0x199` n'apparaît nulle part dans `Alundra/` ni `Alundra.Tests/`. |
| F33 à F39 : ordre des passes, appui, porteur mobile sans gravité, prefabs | CONFIRMÉ | Citations exactes. |

**Ce que je ne peux pas confirmer**

| Fait | Verdict | Raison |
|---|---|---|
| F5 : Rond démarre l'objet depuis 63 états sur 80 | NON VÉRIFIABLE | Repris de la critique précédente, hors du périmètre h3c (c'est le cadre h0). |
| F40 : aucun travail moteur | NON VÉRIFIABLE | Aucun fichier du moteur n'est en cause à la lecture ; seul un test de monde au T0 le tranche (§4, points 7 et 8). |
| Risques 8 et 11 (sons des effets 8 et 14, hauteur de l'apex dans la caméra) | NON VÉRIFIABLE | Restent inconnus, comme le rapport le dit. |

## 3. Contradictions et corrections

1. **F2, coquille de prose.** Le rapport écrit « `H+0x88 = 5` (`0x0B` si `H+0x144 != 0`, c'est-à-dire en l'air) ». C'est inversé. Au binaire, `0x144 != 0` (au sol) donne 5, et `0x144 == 0` (en l'air) donne `0x0B`. Un départ au saut le confirme : animation 11 avec `gnd 0` (`out/airstart.txt`). Les modèles du critique précédent et `PutInHands` sont justes ; seule la phrase est fausse.
2. **Épingles du registre : cinq tests, pas quatre.** Le rapport en nomme quatre. Il manque `Alundra.Tests/Ai/Projectiles/BallFlamesTests.cs:246`, qui additionne les `Keys.Count` et compare à `production.Count`. Les cinq sont `NativeSpriteRegistryTests.cs:60`, `LiftableAiRegistrationTests.cs:85`, `BallFlamesTests.cs:246`, `ChargedArrowAiTests.cs:247` et `WaveSwordLifeTests.cs:187`. Chacun gagne `+ BeansAi.Keys.Count` en phase B de h3c, puis `+ MagicPotAi.Keys.Count` en phase B de h3d. `EarthTome1Ai.Keys.Count` (h4c1, non enregistré au HEAD) s'ajoutera aux mêmes sommes ; l'ordre des fusions règle le conflit.
3. **« Il faut rester immobile sur le pot environ 28 ticks » (question Q3) est inexact.**
   - Il faut rester sur le pot, pas immobile : marcher dessus est permis tant qu'on n'en descend pas.
   - Les 28 ticks se comptent depuis le début de l'animation 3, qui commence 2 ticks après l'atterrissage (appui lu à la tête du tick suivant). Soit 30 ticks, 0,6 s, entre l'atterrissage et l'animation de maintien.
   - Mon scénario : atterrissage t117, appui t118, anim 3 à t119, anim 4 à t147.
4. **Annulation, liste des sites.** Le rapport en cite 5 ; l'aiguillage `0x800350C0` en a 8 : `0x80031BFC`, `0x80032758`, `0x80032770`, `0x800327B4`, plus les pilotes de trois objets (`0x800351E8`, `0x80035244` pour les haricots, `0x800352A8` pour la bombe, `0x80035304`). Seuls les quatre sites communs et le pilote des haricots peuvent atteindre l'annulation des haricots. Aucune incidence.
5. **Mélange d'unités dans la synthèse.** « 99 px d'apex contre 27,5 px » compare une hauteur absolue à une hauteur relative. Le §2.5 donne la bonne lecture : le saut normal depuis le pot dormant culmine à 43,5 px, le grand saut à 99 px, soit environ 83 px au-dessus du haut du pot.
6. **Risques 2 et 3 : réduits.**
   - Les 16 cartes à pot ont toutes `Gravity 128` et `ZViscosity 4096`. La limite de chute est de 16 px/tick et le grand saut démarre à 9,5 : jamais écrêté, sur toutes les cartes à pot.
   - Un pot sans gravité qui descend sur le terrain est le cas exact que `EntityScriptProxy.EvaluateEntitySupport` documente (E19.d D2, le bloc de caméra de la carte 391).
   - Il reste une différence d'un tick : la DLL atterrit à l'égalité (`<=`), le binaire de façon stricte (`<`). Aucune lecture de C74 n'en dépend.
7. **Risque 10, borné pour les pots.** Aucun script de carte n'adresse un pot par son identifiant en dehors de la carte 60. Les haricots ne sont jamais cherchés par type, car la recherche des scripts se fait par identifiant d'enregistrement.

## 4. Mes mesures neuves, dans l'oracle (le héros marche, saute sur le pot, attend, saute)

Cadre : la graine `out/walk_a.txt`, avec Rond au tick 1 et Carré au tick 42 comme le scénario du lecteur. Je marche ensuite, je saute avec la direction tenue sur un pot déjà réveillé, je relâche la direction, puis j'attends et je saute depuis le pot, sans aucun `poke` de la position du héros.

- Le héros atterrit sur le pot à z=16,0 (t117). L'appui est le pot à t118. Animation 3 à t119 (son 31). Le pot est à -12,0 à t142.
- Animation 4 à t147 : 28 ticks exactement depuis le début de l'anim 3.
- Saut à t175 : décollage à 9,0 puis 13,5. Au tick 177 (décollage + 2) le pot passe à l'anim 5 (son 86) et le héros monte de 9,0 px. Apex à 99,0 (t194, t195). Atterrissage t213 : 38 ticks de vol.
- Chaîne d'animations : 22, 28 et 18 ticks. Le nombre de ticks par image est l'octet de délai moins le bit 7 (130 donne 2 ticks, 132 donne 4). Le prefab a 0,08 s par image pour l'anim 3, soit 28 ticks à 50 Hz (`LogicTicksPerSecond = 50`, fixé dans `EntitySpawnFactory`). Les chaînes 1 vers 2, 3 vers 4 et 5 vers 2, ainsi que le Hold de l'anim 1 des haricots, sont dans `Data/sprite-records.json`.
- Saut au tick 135 (pendant l'anim 3) : saut normal (apex 35,5 = 8,0 + 27,5), le pot repart en anim 2 et remonte. F19 est confirmé sans `poke`.
- Premier essai avec la direction tenue trop longtemps : le héros traverse le pot et glisse sur son bord est. Le comportement est normal, mais la recette doit prévenir qu'il faut lâcher la direction.

## 5. Manques du rapport (mes ajouts)

Chaque ligne est marquée selon la convention demandée.

1. **Convention de Z (ADR-0026).** [FAIT] La DLL a `PosZ` égal au Z du binaire moins une unité brute. Les effets prennent `PosZ + 1`, comme `BombAi.Cancel` ligne 250, `BallAi.cs:73` et `ChargedArrowAi.cs:69`. Le rapport ne le dit pas pour l'effet 8 de l'annulation ni pour l'effet 14 du pot, ni pour la clé « sans tolérance ». Toutes les valeurs de Z de l'oracle sont dans le cadre du binaire et sont décalées d'une unité brute (1/65536 px) de celles de la DLL.
2. **Écriture des drapeaux.** [FAIT] C73 pose `|= DeactivateOnImpact` et E21 écrit les drapeaux ; le port doit rappeler `ResyncControllerFromFlags()` comme `BombAi.Deactivate`. L'étincelle de la bombe, elle, ne touche pas aux drapeaux ; ne pas copier `Tick` de la bombe à l'aveugle.
3. **Durées des chaînes du pot (22, 28, 18 ticks).** [FAIT] Elles viennent de la prefab via l'horloge logique de la DLL (`FrameSyncPasses.StepAnimationClock`). Le risque 1 du rapport ne couvre que l'ordre des passes ; il faut ajouter un test de durée au T0, car une erreur d'un tick sur les 28 décale toute la clé.
4. **Recette de la carte 144.** [INFÉRENCE] Le lancer vers le nord porte à 23 px. Depuis (11,17), le pot est à 32 px et le haricot atterrit à 9 px au sud de son centre : marginal. Depuis (11,16), il atterrit sur le pot sans ambiguïté. L'arrivée de la sauvegarde 191 est en (10,18), à 3 cases du pot : il faudra marcher vers le nord. À mesurer à l'oracle au T0 avec les vraies tailles de boîte. Je ne l'ai pas rejoué.
5. **Un pot sur 33 a son origine sous la cellule.** [FAIT] Carte 356, enregistrement 3 : hauteur d'enregistrement 22 contre 12 pour la cellule. Les 32 autres pots natifs ont l'origine exactement au terrain. Pour ce pot, la boîte est enfoncée de 4 px dans le terrain. Les deux (binaire et DLL) le ramèneraient au terrain au premier tick. Il ne descendra jamais, mais le saut fonctionnera. Aucune incidence sur la tranche ; à noter pour l'arc, si un jour on joue cette carte.
6. **Dessin du haricot porté.** [INFÉRENCE] Un résumé du scratchpad de la découverte sœur (`carried-draw/out_order_summary.txt`) donne pour `alundra_1` (les haricots) : binaire devant le héros dans 100 % des états, DLL dans 3,7 % (moyenne). Cela soutient le risque 6 du rapport : l'acceptation visuelle de h3c dépend de la correction D-E20-88 point 1. Je ne l'ai pas revérifié.
7. **Capacités moteur confirmées par le code.** [FAIT] Le pot suit le chemin du contrôleur non marqué (`HasLogicalZ` est faux pour les entités de carte), qui est celui de l'ascenseur de la carte 22. Le haricot suit le chemin marqué (`HasLogicalZ`), comme la bombe. Les deux prefabs ont un `CharacterControllerComponent` en mode script ; les `Acceleration` des animations du haricot valent 64, jamais `0x80`, donc il reste collidable. `EffectSlot.ForceX/Y/Z` existent. La comparaison de l'appui se fait par `ReferenceEquals(hero.RidingEntity, pot.LogicContextEntity)`, patron déjà utilisé par `WaterDropAi.TargetOf`.
8. **Autres tests.** [FAIT] Aucun test existant n'asserte le dictionnaire entier `NativeHandlerRunCounts` ; ils lisent des clés précises. Le pot de la carte 14 (`BeannoideLootArcTests`) ne change donc rien à ces arcs. `HeroItemUseTests.A3` passe par les sutures ; aucun test n'utilise le journal de bouchon pour `0x1F`. `SaveBookDispatchTests:155` teste (C,73) sur le type 237 : inchangé, le registre est filtré par type.

## 6. Découpage et risques : ajustements

- **T0 de h3c** : ajouter (a) un test de durée des chaînes (22, 28, 18), (b) l'appui du haricot sur le pot par un test de monde, (c) la position d'atterrissage du lancer vers le nord depuis (11,16) et (11,17).
- **Phase B de h3c** : cinq épingles, plus `TestSavesTests` (liste `AllPresetNames` ligne 122, test de l'ordre ligne 138, dont le nom dit « ThirtyFive »). Préréglage possible : `Loadout(31)` avec `Item: 31`, en (11,16,1) ou (11,17,1) sur la carte 144, sans drapeau.
- **ADR** : le prochain numéro libre est `0107`, mais h1, h2, i2b et h4c1 y prétendent aussi ; le numéro définitif dépend de l'ordre des fusions.
- **Risques conservés** : 1 (ordre des passes ; l'ordre de `RunEntityBlock` est identique à celui du binaire, ce qui l'atténue), 4, 5, 6, 7, 9. **Risques supprimés** : 2 (écrêtage), 3 (arrêt du pot, couvert par le patron de l'ascenseur et de la caméra 391). **Risque 10** réduit aux pots.

## 7. Fichiers

Dossier de travail : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans-critic/`

- Lanceur `L.py`, aide `bx.py`, copie du harnais `run/`, copie de l'annexe `annex_run/`, listings `lst/`.
- Mes scripts : `run/my_potwalk.py` (marche, saut sur le pot, attente, saut), `run/my_jalscan.py` (appelants), `run/my_scan199.py` (immédiat `0x199`), `census/c1_pots.py`, `c2_saves.py`, `c3_codes.py`, `c4_gravity.py`, `c5_potz.py`, `c6_scripts409.py`, `c7_scriptrefs.py`.
- Sorties : `out/walk_a.txt` (grand saut), `out/walk_early135.txt` (saut précoce), `out/airstart.txt`, `out/annex_beans_*.txt`, `out/diff_beans_critic_6000.txt`, `census/c1_pots.txt` à `c7_scriptrefs.txt`.
- Les vecteurs du lecteur ont été recopiés dans `out/reader_goldens_pot.json` et `out/goldens_pot.json` pour le rejeu ; ce sont ses fichiers, non les miens.

Rien n'a été écrit dans `D:/development/repo/alundra-casaengine-project-converter`.