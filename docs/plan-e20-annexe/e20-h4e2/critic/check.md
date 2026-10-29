# Critique fraîche de la découverte E20.h4e2 (vent 2, objet 0x32), lecture seule

## 0. Synthèse

**Verdict.** Les faits de comportement du binaire sont tous CONFIRMÉS. Les 69 clés, les 3 fichiers de vecteurs et le self-test de mutants se rejouent à l'identique, et mes propres désassemblages et modèles retrouvent les mêmes résultats.

J'ai relevé 7 corrections et manques qui changent le plan de tranche (§4). Les trois plus lourds :
- **C1.** Le port DLL de `GetDirectionToTarget` n'est pas bit-à-bit pour une différence égale à `int.MinValue`. Il lève une exception, alors que 44 vecteurs de C65 poussent avec une telle valeur. La sonde P13 de la découverte est probablement contredite.
- **C4.** Le précédent O-H4D2-1 (la boule de feu glisse le long d'un mur, l'original la fige) n'est pas traité. La sonde P18 (arrêt exact contre un mur) sera très probablement contredite.
- **C6.** Le test `WindTome1AiTests.E1…` épingle le compte du registre à la valeur littérale `31`. Il bougera en plus des cinq sommes.

Le rapport transmis est tronqué après « Fichiers neufs : … `TornadoTick(entité, contexte)` et une surcharge `T` ». Tout ce qui suit est NON VÉRIFIABLE : suite du périmètre, tests déplacés, risques, défauts, questions, chemins. Mes ajouts du §5 couvrent ces rubriques.

Je n'ai lancé ni build ni test dotnet, et rien n'est écrit dans le dépôt. Tout ce qui touche la DLL est lu par `git show` ou `git grep`. Au moment de la critique le HEAD est **`028e697a`** et non `ab73d797` : h4e1 a commité sa phase A (voir C6).

## 1. Méthode

- **Binaire.** SHA-1 `a705f8da…` recontrôlé. Désassemblage capstone refait par mes soins (`mine/mdis.py`).
- **Copies.** J'ai copié le harnais h4d2 (`h4o`, `tools`, `vech`) dans `base/` et vérifié que le sien n'en diffère que par des ajouts. J'ai copié aussi ses scripts wind2 dans `his/` pour le rejeu à l'identique.
- **Mes modèles.** Écrits depuis mes listings sans lire `w2model.py`. J'ai fait tourner le vrai code MIPS (machine h4b de `vech/`) sur des états tirés par moi.
- **Données.** Relecture du corpus avec mon propre scan.

## 2. Rejeux

| Objet | Résultat |
|---|---|
| 69 clés, 2 exécutions de mon côté (16 processus par scénario) | Les 69 MD5 par fichier sont identiques aux siens, dans les deux exécutions. Lecture non initialisée : 0 au total. |
| MD5 du manifeste | Mon manifeste au format texte Windows (CRLF) donne `258482b1205c78d254035a127dd29d9e`, comme le sien. Au format LF le MD5 vaut `b4aa74b3…`. Pour la tranche, il vaut mieux comparer les 69 MD5 par fichier. |
| Vecteurs (`vec_wind2.py … 20261029`) | Trois MD5 identiques aux siens : `8e86282a…` (pilote), `5e4c2e06…` (annulation), `99d40385…` (C65). Rejeu depuis mémoire vide : 2000/2000, 500/500, 3440/3440. Couverture reproduite : pilote 77/77, garde 19/19, annulation 127/127, C65 75/75, requête 94/94, tri 91/91, direction 59/63. |
| Son self-test de mutants | 77 mutants, 75 tués. Les deux survivants sont bien équivalents : la phase 0 qui enchaîne la phase 1 (la naissance ne change ni animation ni pente) et `dy ≤ 0` → `dy < 0` (la ligne `a1 = 0` de la table de direction vaut 0 pour ses 16 entrées, je l'ai lue). |
| Mes modèles contre ses 3 fichiers | Annulation 500/500, C65 3440/3440, pilote 989/989 comparés, 0 écart. Les 1011 autres vecteurs du pilote ont un autre objet en cours : leur garde appelle l'annulation d'un autre tome, jamais atteinte en jeu. Le chiffre « 2 000 vecteurs du pilote » est donc surévalué (989 effectifs). |
| Mes modèles contre le vrai code, mes états | Première série : 4000 pilotes (dont 504 avec annulation) et 6000 C65 (1267 poussent), 0 écart. Deuxième série : 300 pilotes et 5000 C65 avec poussées nulles remplacées par des valeurs non nulles, 0 écart. Lecture non initialisée : 0. |
| Mes mutants | 65 mutants (33 pilote et annulation, 32 C65) : 64 tués. Le 65e (`C12`, compte inclusif de l'annulation) est une mutation nulle par construction chez moi, donc non compté. 64 mutants valides sur 64 tués. |
| Port direction `0x8002E814` | Mon port contre le vrai code : 27 406 cas dont `0x80000000`, 0 écart. |
| Poussée `0x800366FC` | Mon modèle contre les 200 vecteurs de h4b : 0 écart. |
| Annulation | Mon modèle contre la clé `hurt100` : 16 effets, 48 tirages, forces égales (premier effet z = 3 805 617, forces [363 520, 100 352, −16 226]). |

## 3. Verdict par fait porteur

| Faits | Verdict | Preuve |
|---|---|---|
| F1 à F6 (pilote) | CONFIRMÉ | Mon listing `0x80036218` : phases, gardes, pointeur rangé avant le test de nullité (`0x800362B0`/`B4`), identité, phase 2 sans garde. |
| F3 (enchaînement inobservable) | CONFIRMÉ | Équivalence de mutant démontrée (§2). |
| F7 (identité = compteur de naissance global) | CONFIRMÉ | `0x80039D8C`–`0x80039DA0` : `[0x80134600]` + 1 rangé en `+4`. |
| F8 (décompilation concorde) | CONFIRMÉ | `PlayerManager.cs:2417`. |
| F9 (programmes A=254, C=65, D=0, E=1) | CONFIRMÉ | Tables natives : A/254 → `0x80061BCC` (`jr ra`), C/65 → `0x8007AF20`, E/1 → `0x8007ED10`, D vide. |
| F10 à F12 (sprite 24) | CONFIRMÉ | Drapeaux `0x6144` relus ; fiche 24 relue (type 11, puissance 128, réponses 128, `MaxHp` 0). Animation de 76 images : 71 images de 2 ticks avec la boîte 60×40×254, une image de 2 ticks avec la boîte 23×23×15, deux images de 2 ticks sans boîte, une image de 32 ticks, un enregistrement terminal à délai 0, soit 180 ticks. La boîte large court jusqu'au 174 et la petite aux 175–176. |
| F13 à F14 (immobile, silencieuse) | CONFIRMÉ | Clés répliquées (aucun son, aucune force). |
| F15 à F19 (C65) | CONFIRMÉ | Mon listing et mes 10 000 vecteurs sur le vrai code. Fenêtre stricte (`slt` signé) ; `negu` de `0x80000000` reste négatif et passe ; pas de D8 ; premier candidat seul ; `+0xCC/+0xD0` écrits sur la cible, jamais sur la tornade. |
| F18, point « affectation jamais cumul » | CONFIRMÉ, mais le mutant `+=` n'est tué par aucun de ses vecteurs | Voir C5. Je l'ai tué avec des poussées pré-remplies (611 vecteurs sur 5000). |
| F20 (première exécution à S+1) | Fait CONFIRMÉ (clé : naissance au tick 34, première poussée au 35). La cause reste une INFÉRENCE. | Reste à tester par la sonde P3. |
| F21 à F23 (tables 256) | CONFIRMÉ | `trunc(256·sin)` pour les 256 entrées, `cos[i] = sin[(i+64)&255]`, 32 valeurs lues. |
| F24 (direction) | CONFIRMÉ | Voir §2. |
| F25 (effet visible) | CONFIRMÉ | Est (−139 008, +92 672), sud (−139 008, −92 672), ouest (+139 008, −92 672), nord (+139 008, +92 672). |
| F26 à F30 (annulation) | CONFIRMÉ | Voir §2 ; `0x80035190` → `jal 0x80034EC4` → item remis à 0, seul site d'appel ; E1 en ligne `EventProgramRunner.cs:283-292` ; effet 18 : 1 animation de 5 images de 2 ticks, fin `Destroy`, sans programme. |
| F27 (tables 32 directions) | CONFIRMÉ | Valeurs de `AnimationTables.OffsetXList/YList` égales aux tables `0x80023654`/`0x80023694`. |
| F31 (ordre du tick) | CONFIRMÉ | `0x8003B388` : `80038634`, `800386D0`, `80038998`, `800384F4`, `80038E18`, `80038364`, `80038E84`, `80039300`. `WorldProxy.RunEntityBlock` reproduit le même ordre. |
| F32, F33, F34 (poussée) | CONFIRMÉ | Mon modèle de `0x800366FC` ; porté `+0x28 ≠ 0` : forces à 0, poussée intacte (`0x80036A84`). |
| F35 à F39 | CONFIRMÉ | Clés répliquées. Je relis en plus : tick 35 → (157,8789 ; 101,4141), tick 36 → (155,7578 ; 102,8281) ; touches 34, 59, …, 159 ; première poussée de `in_box` au tick 185. |
| F40 (héros intouché) | CONFIRMÉ | PV minimum de toutes les clés : 10 ; le héros n'est jamais balayé. |
| F41 | CONFIRMÉ | Clé `not_class_a` répliquée. |
| F42 (corpus) | **CORRIGÉ (mineur)** | Voir C2. |
| F43 (sprite 154) | CONFIRMÉ | Drapeaux `0x2044`, C=65, E=1, animation de 62 ticks et 31 images, fiche sans attaque. |
| F44 (154 attire seul, type lu à l'adresse 0) | NON VÉRIFIÉ | Hors des 69 clés ; rien à ajouter. |
| F45 (154 dormant) | CONFIRMÉ, et renforcé | Aucune carte n'a d'enregistrement `ProgramTick` 65. Les 9 cartes qui placent l'indice 154 le font avec le bit de page de carte (0x80) ; zéro placement de page globale en 24 ou 154. Ma passe sur les 102 sites de `SpawnWarpEntity` : seul le pilote vise 24 en constante, et aucun ne vise 154. Le site `0x8002F818` (sort attaché au héros) lit un octet d'une table de l'exécutable : ses indices valent {11, 14, 3, 4}. `Contents + 0x1E` : `Contents` maximum des placements = 97, jamais 124. Appelants DLL de `SpawnEntityBySpriteIndex` : bombe, tomes, coffre, butin, torche, tirs. Il ne reste d'inconnu que la VM, sans appelant. |
| F46 à F48 | CONFIRMÉ en lecture | Mutants H24 (borne inclusive : tué par 294 de mes vecteurs) et H25 (tri dès 2 : tué par 66). La borne exclusive n'agit que si un ennemi tient une case plus haute que la tornade. Le tri dès 2 ne diffère du tri dès 3 qu'à exactement 2 résultats. |
| §3 table de correspondance | CONFIRMÉ | Membres relus au HEAD : `ItemInUse` `:442`, `ItemUseCounter` `:445`, `ItemUsePhase` `:448`, `ItemSpawnedEntity` `:451`, `BlockedByEntity` `:99`, `PreviousAdjustedForceX/Y` `:346-347`, `HitAnimByte` (`HitPass.cs:30`), `EffectStage.CreateNow` `:199`, `EffectReservoir.Create` `:101`, `GetDirectionToTarget` `:77`. Aucune table 256 dans la DLL ; aucun nom `Tornado`/`WindTome2` existant. |
| Dépendance à i2b | CONFIRMÉ, mais incomplet | Ce que fournira i2b est conforme à §1.14.3 (D-I2B-1 à 7). Voir C7. |
| Sondes P4 (ordre des passes), P8, P9 | CONFIRMÉ en lecture | Mon modèle d'annulation égale la clé `hurt100`. |
| Sondes P13, P14, P18 | **CORRIGÉ** | Voir C1 et C4. |

## 4. Contradictions, manques, corrections

**C1. Port DLL de `GetDirectionToTarget` : P13 probablement contredite [INFÉRENCE lue, à trancher par la sonde].**
- Le port (`ScriptHelper.cs:77`) compare `x < y` en signé après `x = -x`, puis fait `x >>= div` en décalage arithmétique. Le binaire compare en non signé (`sltu`) et décale en logique.
- Pour une composante égale à `int.MinValue` (différence brute de 32 768 px), le port DLL lève `IndexOutOfRangeException` : l'indice `y*16 + x` devient négatif. Le binaire rend 16.
- Ma simulation de la sémantique C# donne 52 écarts sur ma grille de 196 couples. 44 des 3440 vecteurs de C65 de la découverte (`kind=window`, `dy = 0x80000000`) poussent avec une telle valeur. La découverte les compte dans « 0x80000000 compris ».
- Ces cas sont inatteignables en jeu (cartes de 1 248 px maximum). Il faut les marquer `binary_only` dans la tranche, ou corriger le port hors tranche, car il a d'autres appelants.
- Conséquence : le mutant « abs sans retournement de `0x80000000` » ne peut pas être tué de bout en bout dans la DLL tant que ce port lève.

**C2. F42 : le comptage ignore le bit de page de carte (`SpriteDirection & 0x80`).**
- J'ai reproduit exactement ses 2360 placements et 74 types en lisant tous les placements dans la page de carte. Or 1 697 des 9 741 placements visent la page globale.
- Valeurs corrigées : classe A sur page de carte 2 355 (73 types), gravité 1 925, `NoObstacleSlide` 905 (déjà exact). Plus 212 placements classe A de page globale, tous immunisés (réponse 0x80), donc sans effet sur la poussée.
- Non immunisés en page de carte : 1 650 (48 types). Les 45 objets (sprite 131 ×29, sprite 81 ×16) sont confirmés.

**C3. 1011 des 2 000 vecteurs du pilote ne concernent pas l'objet 0x32.** Voir §2 ; seuls 989 comptent.

**C4. Murs : P18 contredite avec une forte probabilité.**
- L'original fige la cible sur les deux axes au contact : arrêt à (156,000 ; 102,667) au tick 36, `ForceAdjusted` dès 37. Le déplaceur du moteur fait glisser l'entité le long du mur, sauf drapeau `NoObstacleSlide` : `SlideAlongWall` (`ScriptedMotion.cs:864`) exempte ce cas, mais seulement si la force de l'entité « s'accorde » avec `TargetDirection`.
- h4d2 a déjà un point ouvert identique : **O-H4D2-1**, la boule glisse jusqu'à 9 px là où le binaire la fige.
- La règle R-EL-5 « arrivée + 1 » ne couvre que le décalage d'un tick du drapeau, pas ce glissement. Le plan doit prévoir une comparaison bornée comme le (w4) de h4d2, pas « arrêt exact ».
- Les clés `wall_col5_*` restent des oracles valides du binaire.

**C5. Mutants non tuables par le test qui les nommerait.**
- `PreviousAdjustedForceX = ancien + nouveau` au lieu de `=` : aucun de ses vecteurs ne le tue (le vrai code n'écrit jamais la valeur sans la lire : ces écritures ne figurent pas dans `reads`). Aucune clé non plus, la poussée étant consommée à chaque tick.
- Le seul tueur est un test à la main qui pose un marqueur non nul (type `0x5A5A5A5A` des oracles de Beannoïde et de Muruta) sur la cible choisie et sur les autres candidats.
- Même cause pour le mutant « remet à zéro les poussées des autres candidats ».
- Le mutant « troisième tirage inconditionnel » n'est tué que par les 500 vecteurs d'annulation (effets nuls). Une clé de monde n'y suffit pas, car aucune ne remplit le réservoir. Il faut une surcharge qui injecte le créateur d'effet, ou un test qui remplit le réservoir.

**C6. HEAD qui a bougé.** `028e697a` contient `WindTome1Ai.cs`, `TargetQuery.DistanceKey` et le champ `ItemLastTargetSlot`. `WindTome1AiTests.E1_NoKeyIsAddedToTheRegistryOfProduction…` épingle `Assert.Equal(31, CreateForProduction().Count)` (`WindTome1AiTests.cs:60`). L'ajout de la clé (C, 65) fait passer le compte à 32 : c'est un sixième épinglage, en plus des cinq sommes (§5).

**C7. Dépendance à i2b incomplète.** Le rapport ne dit pas que :
- i2b ne commence qu'après h4c1 et les tranches de D-E20-88 (au 2026-10-27 : h4c2, h4d1, h4d2, h4e1, h1, h2, plus le correctif de l'ordre de dessin de l'objet porté), une tranche à la fois dans l'arbre partagé, avec un HEAD de départ vérifié à zéro échec. h4e2 passe donc après tout cela.
- Le câblage de production (phase B) de h4e2 ne doit pas précéder i2b. Sans i2b la tornade blesserait mais n'attirerait personne : les poussées s'accumuleraient sans consommateur.
- Les tests de i2b couvrent le héros et le passager d'un porteur, pas un ennemi à IA native. Les cas du pull (P16) appartiennent à h4e2.

**Remarques mineures.**
- Le rapport écrit « boîte fixe 52 × 60 cases » : ce sont les bornes du champ synthétique du banc. Dans le binaire elles viennent des mots d'entité `+0xFC/+0x100/+0x108/+0x10C`.
- Le serrage de bord n'est pas fourni par i2b pour les entités posées par la carte (i2d, Q-I2-5). La sonde P17 est plausible.
- §3 déclare deux mots sans membre (identité, tables 256) alors que §5 dit « aucun membre neuf ». Les tables 256 sont à nommer (voir §5).
- F47 : le cas de la borne exclusive n'est pas rare en jeu. La tornade prend la plus basse case libre et un ennemi peut tenir une case plus haute. Le correctif (borne inclusive) est de production depuis Q-H4B-2.

## 5. Mes ajouts

**Tests existants qui bougeraient (prédiction).**
- Cinq sommes, chacune à compléter par `+ WindTome2Ai.Keys.Count` et `WindTome2Ai.Register(sum)` : `NativeSpriteRegistryTests.cs:60`, `LiftableAiRegistrationTests.cs:86/89` (R1), `ChargedArrowAiTests.cs:246/251` (C2), `WaveSwordLifeTests.cs:187` (V3), `BallFlamesTests.cs:237/250` (M3).
- Sixième : `WindTome1AiTests.E1…` (31 → 32).
- À confirmer par un câblage temporaire en T0 (e) : tests qui mettent l'objet 0x32 en cours avec le pilote bouchon (`HeroItemUseTests.cs:241` et `:493`). `TomeStatesTests` et `TomeOracleTests` utilisent 0x32 comme animation, pas comme objet.

**Fichiers neufs et clés.**
- `Alundra/Ai/Items/WindTome2Ai.cs` : `SpriteTypes = {24}`, `Keys = {(ProgramCTick, 65)}`, `Drive`, `Cancel`, `TornadoTick` avec une surcharge à compte donné, sur le modèle de `FireTome1Ai.BallTick`.
- Inscrire seulement le 24. Le 154 est inatteignable en jeu (F45), donc ne pas l'inscrire.
- Tables sin/cos de 256 entrées : à poser dans un fichier partagé avec h4f1, qui doit les réutiliser selon le plan. Les 32 valeurs lues en littéraux, pas de `Math.Sin` (risque de plate-forme).
- Annulation : `EffectStage.CreateNow` (qui existe déjà et rend `null` si le réservoir est plein), jamais `Emit`. `Emit` (ligne 175) met l'opération en file et la fait tourner plus tard dans `RunFrame`, ce qui déplacerait les 48 tirages. Z = `PosZ + 1` plus `r2`.

**Sondes de T0 supplémentaires (prédiction écrite avant).**
- **P19.** `GetDirectionToTarget(int.MinValue, y)` lève (contredit P13).
- **P20.** `CurrentAttack` est non nul à S+1 avec `Attribute` 11. Sinon la requête partirait en type 0, qui lit `MaxHp`, silencieusement.
- **P21.** Le code A=254 est un no-op compté ; aucun programme scripté n'est pris.
- **P22.** C65 écrase une poussée non nulle posée au préalable.
- **P23.** Zéro tirage à la naissance de la tornade (la clé donne 0).
- **P24.** Les poussées sur une cible portée ou bloquée ne sont pas consommées.

**Risques.**
- Glissement le long des murs (C4).
- Cibles non marquées sans serrage de bord (i2d).
- Direction à `int.MinValue` (C1).
- Ordre d'exécution d'h4e1 → h1 → h2 → i2b → h4e2 dans l'arbre partagé.
- Mutants non tuables (C5).
- MD5 du manifeste dépendant de la fin de ligne.

**Défauts de l'original.** Aucun nouveau défaut avéré. La borne exclusive (Q-H4B-2) et le tri dès 3 (Q-H4B-3) sont déjà corrigés par la règle de l'auteur. Le comportement « une seule cible par tick » n'est pas prouvé défectueux : je garde l'original par défaut.

**Questions à l'auteur, en termes de jeu.**
1. Plusieurs ennemis près de la tornade : l'original n'attire qu'un seul ennemi à la fois, le plus proche, dans une fenêtre de 320 px à l'est et à l'ouest et de 240 px au nord et au sud. Les autres restent immobiles tant que celui-ci est attirable. **Défaut : comme l'original.** Option B : attirer tous ceux de la fenêtre (la tornade devient bien plus forte, et les clés fidèles ne valent plus).
2. Un ennemi attiré contre un mur : l'original le fige sur place. Le moteur le laisserait glisser le long du mur, avec un écart de quelques pixels, comme pour la boule de feu (O-H4D2-1). **Défaut : accepter l'écart borné et le documenter.** Option B : corriger le déplaceur du moteur, chantier à part.
3. Le héros reste immobile environ 4,8 s (ticks 1 à 240) alors que la tornade ne vit que 3,6 s environ. **Défaut : comme l'original.**

## 6. Chemins

Tous sous `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2-critic/`.

- **Mes scripts** (`mine/`) :
  - `mdis.py` (désassembleur propre), `xrefs.py`, `tabs.py`, `dirtest.py` (port de la direction), `cancelmodel.py`.
  - `kv.py`, `kcheck1.py`, `kcheck2.py` (lecture des clés).
  - `myvec.py` (mes modèles et vecteurs), `mymut.py` (mes mutants), `replay_his.py` (mes modèles contre ses vecteurs).
  - `scan_own.py`, `scan_pages.py`, `f42.py` (corpus), `spawnsites.py` (sites de naissance).
- **Sorties** :
  - Mutants : `mymut_out.txt`, `mymut_out2.txt`.
  - Rejeux : `keys_r1/`, `keys_r2/`, `vec_r1/`.
  - Manifestes : `manifest_r1.txt`, `mfiles1.txt`, `mfiles2.txt`.
  - Journaux : `logs/` (dont `selftest_w2.log`).
- **Copies de travail** : `base/` (h4d2) et `his/` (ses scripts wind2).
