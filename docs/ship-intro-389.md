# Carte 389 — introduction, ambiance et couverture des événements

Le port C# remplace uniquement le slot B du record `MapEvents` **0** de la
carte **389**, si son octet d'origine et son octet actif valent tous deux
`129`. Les sept records et leur rectangle inclusif `(0,0)–(51,59)` sont
recensés dans l'[inventaire](intro-roadmap.md#c-entités-et-map-events-de-la-map-389).
Le [désassemblage 300–398](intro-programs-389.txt) et la [trace versionnée](intro-trace-389.txt)
servent de référence. Le port manuel réutilise les opérations de l'interpréteur ;
le traducteur hors ligne ne couvre pas le slot B.

| Passage éligible | Action de B:129 |
| ---: | --- |
| 1 | Si `860` est déjà posé, finir sans effet, même si le contrôle est verrouillé. Sinon écrire `17 → 439`, puis `55 → 443` dans la table de sauvegarde ; suivre le record `6` à la caméra, verrouiller le contrôle, placer l'entité logique à `(804,872,0)` ; `Break`. |
| 2 | Placer l'entité logique à `(444,920,80)` ; six `Wait(60)` et deux `Break` avant l'action suivante. |
| 370 | Créer le bloc caméra `10` à `(0,+64,+48)` pixels du premier record `6` trouvé ; trois `Wait(60)` et un `Break`. Le bloc exécute A:138 avant de prendre la caméra dans sa première passe C. |
| 554 | Poser le flag temporaire `0x83E8`, puis suivre le record `11` ; `Break`. |
| 555, 678, 801 | Activer `7`, `8`, puis `9`. Après chaque naissance : deux `Wait(60)` ; un `Break` entre les activations, trois avant la garde finale. |
| 926 au plus tôt | Si `860` est absent, rester en attente. Dès qu'il est visible dans la passe B, rendre le contrôle en préservant les autres bits, puis rester inerte. |

Un `Wait(60)` se termine 61 passages éligibles après son armement ; le
suivant s'arme dans ce même passage. Le verrou de contrôle n'arrête pas B.
Un blocage de la passe (p. ex. menu) ne fait ni avancer ni réarmer
le record. Une sortie de zone pendant une passe éligible réarme le record
sans annuler ses effets ; au retour, la garde initiale relit `860`.
L'état C# est attaché au record chargé, pas à la sauvegarde JSON v1.

## Travelling du bloc caméra : C:138

T2.2.7 porte uniquement le **slot C local `138` du record dynamique `10`**
sur la carte `389`. Le bloc naît dans B:129 (`@349`) en état `Loaded` ;
son A:138 (`228–229`, porté dans T2.2.8) retire la gravité. Le runtime
admet une naissance de B dans la passe des entités du même tick : A est
éligible à la naissance, C au tick suivant. La trace versionnée, elle,
enregistre la naissance à **370**, A à **371** et la première passe C à
**372** ; ces deux derniers numéros ne sont pas des invariants du runtime.

| Passe C:138 (`1124–1164`) | Action |
| --- | --- |
| Première passe | Suivre le bloc à la caméra, puis demander l'animation `1` vers l'ouest ; `Break @1130`. |
| À partir de la passe suivante | Attendre dans la boîte inclusive `X=18, Y=0..59, Z=20..60`. À l'arrivée, demander l'animation `0` puis céder la passe (`Break @1144`). |
| Passe suivante | Fixer `ForceZ` à `−0,75 px/tick` (`−49152` en 16.16), puis céder la passe (`Break @1148`). |
| À partir de la passe suivante | Attendre dans la boîte inclusive `X=15..21, Y=32..41, Z=11`. À l'arrivée, annuler `ForceZ`, marquer le bloc `Deactivated` et finir. |

La désactivation n'écrit aucun flag, ne détruit pas le bloc et ne change
pas la cible caméra ; le passage au slot E reste celui du runtime. B:129
reprend la caméra à son passage **554** sans attendre le bloc. Dans la
trace, la première boîte est acceptée à **553**, B reprend la caméra avant
la mise en descente à **554**, et le bloc est désactivé à **1023**.

## Initialisation et zone des blocs : A:133, A:138 et C:133

T2.2.8 porte uniquement les **slots A locaux `133` des records `0–5`
et `138` du record `10`**, ainsi que le **slot C local `133` du record
`5`**, sur la carte `389`. A retire le bit de gravité et resynchronise le
contrôleur existant, puis termine sans lancer C. La trace versionnée
montre cette initialisation à la première passe des blocs `0–5` et à la
première passe du bloc caméra après sa naissance.

Le tick du bloc `5` commence par un `Break @772`. À partir de la passe
suivante, il teste les coordonnées du **héros** dans la boîte inclusive
`X=15..21, Y=32..40, Z=25..30`. Le flag temporaire `0x8005` représente
le dernier état fini ; le programme ne touche aux cellules que si cet
état diffère du résultat du test.

| Bascule | Première passe, avant `Break` | Passe suivante, sans relire la zone |
| --- | --- | --- |
| Entrée | Retirer le bit de franchissabilité `1` à `(17,37)` et `(18,37)` ; `Break @803`. | Poser le bit `1` à `(17,38)`, `(18,38)`, `(19,38)`, puis poser `0x8005`. |
| Sortie | Poser le bit `1` à `(17,37)` et `(18,37)` ; `Break @841`. | Retirer le bit `1` à `(17,38)`, `(18,38)`, `(19,38)`, puis effacer `0x8005`. |

La seconde passe finit sur le `Break @772` via `Restart` ; le test
suivant a lieu une passe plus tard. Les autres bits et propriétés des
cellules, B:133 et C:138 ne changent pas. Le flag et la bascule en cours
ne sont pas sauvegardés : une nouvelle entrée de carte utilise les
cellules de la carte chargée et un bloc neuf.

## Passage de relais et arrivée C:146

C:139 (record `11`) voit `0x83E8` dans la passe des entités de la même
frame. Il pose ensuite `0x83EA` pour C:143 (record `15` : écoutille, son et
destruction), puis `0x83E9` pour la marche C:140 (record `12`, déjà en C#).
Le [lot des deux relais](#marin-et-écoutille-c139-et-c143) détaille ces
deux chemins.
C:140 suit le marin à la caméra et active le bloc `18` (`@1498`). La trace
enregistre la naissance à **1524** et la première passe C à **1526**.
Entre les deux, le runtime fait passer le bloc de `Loaded` à `Normal`
via le slot A (sans bytecode) : la liste des entités de la passe est
prise avant C:140, et le premier passage du nouveau bloc sélectionne A.

Le lot T2.2.5 porte uniquement **C:146, record dynamique `18`, carte `389`**.
Il suit le bloc à la caméra, désactive son bit de gravité, demande l'animation
`1` face au sud, puis attend `48` pixels entiers sur X ou Y avec la marche
existante (détour permis). Au seuil, il demande l'animation `0`, fixe la
vitesse verticale à `−1 px/tick` et cède la passe (`Break @1623`).
À partir de la passe C suivante, seul `IsOnGround != 0` termine la chute.
Le script pose alors le flag persistant `860`, rend la caméra au héros,
marque le bloc pour destruction et termine. La trace enregistre ces effets à
**1703**, et B rend le contrôle à **1704**, car sa passe précède celle des
entités. La destruction et le recyclage restent ceux du runtime. Aucun
changement à la physique, au moteur ou à la sauvegarde.

## Marin et écoutille : C:139 et C:143

T2.2.6 sélectionne uniquement les couples **record `11` / C local `139`**
et **record `15` / C local `143`** sur la carte `389`. Les autres slots des
mêmes records gardent leurs propres chemins.

- **C:139 (`1168–1353`)** : si `860` est déjà posé à l'entrée, partir en
  patrouille sans signaler ni animer la scène. Sinon, attendre `0x83E8`,
  regarder dans les quatre directions (quatre `Wait(15)`), marcher et
  descendre aux cellules `(18,36,12)` puis `(19,38,9)`. Une mauvaise
  cellule maintient l'attente ; chaque arrivée remet la gravité et arme
  `Wait(8)`. Les `Break` et les pauses restent sur leurs passages d'origine.
  Les marches de l'intro s'arrêtent aussi sur `ForceAdjusted`, même au
  passage d'armement ; la patrouille finale attend `256` pixels, permet
  le détour et inverse la direction entre les marches. Le marin oriente
  le record `15` avant d'émettre `0x83EA`, puis tourne le record `12`
  avant d'émettre `0x83E9`. La trace place ces écritures à **1033** puis
  **1201** ; les deux flags sont temporaires.
- **C:143 (`1520–1605`)** : attendre `0x83EA`, même si `860` est déjà posé.
  Après les marches avec collision (`16`, `48`, `16` pixels), demander le
  son `61` avant la première copie. À partir de cette copie (`t`), copier
  les motifs de deux cellules des lignes `23`, `26`, `26`, `23`, `20` de
  la colonne `0` aux passages `t`, `t+9`, `t+26`, `t+31`, `t+36`, vers
  `(18,37)`. Le repositionnement à `(12,312,0)` intervient à `t+25` ;
  la destruction suit la dernière copie dans la même passe. La trace
  place le son à **1086** et la destruction à **1122**. Aucune nouvelle
  écriture de flag n'est ajoutée par C:143.

## Initialisations et patrouilles des marins

T2.2.9 porte les **A locaux `139–145` des records `11–17`** et les
**C locaux `141–142` des records `13–14`** de la carte `389`. Le passage
`Loaded` sélectionne A seul ; le prochain passage d'un marin encore actif
sélectionne son C, s'il en a un.

| A / record | Nouvelle partie (`860` absent) | Revisite (`860` posé) |
| --- | --- | --- |
| A:139 / `11` | Animation `0`. | Animation `0`, déplacement à `(564,376,160)` pixels, puis animation `1`. |
| A:140 / `12` | Animation `0`. | Animation `0`, déplacement à `(468,832,128)` pixels, puis orientation sud (`0`). |
| A:141–142 / `13–14` | Animation `1`. | Identique. |
| A:143 / `15` | Animation `5`. | Animation `5`, puis destruction ; son C ne s'exécute pas. |
| A:144–145 / `16–17` | Animation `9`. | Identique. |

C:141 et C:142 débutent par un `Break`. La passe suivante mémorise la
position du marin. Dès qu'un déplacement absolu sur **X ou Y** atteint
respectivement `180` ou `192` pixels entiers, le marin fait demi-tour.
Le `Restart` consomme le `Break` d'ouverture dans cette même passe ;
le prochain passage arme une nouvelle marche. La marche autorise le
détour existant et ne finit pas au seul signal de collision. F conserve
son propre dispatch ; au retour vers C, le marin reprend sa marche et
retrouve l'animation et l'orientation d'avant F. La phase de marche
n'est pas sauvegardée.

## Chargements et vols des mouettes

T2.2.10 porte les **A et C locaux `134–137` des records `6–9`**
sur la carte `389`. A met à zéro la taille d'ombre avec l'opération
existante ; le rendu n'est pas modifié. A:134 demande ensuite le son
`302`. En nouvelle partie, A:134 pose `200` et les quatre mouettes
demandent l'animation `10`. À la revisite, A:134 place le record `6` à
`(591,584,502)` et A:135 place le `7` à `(344,584,358)` ; chacun empêche
les passagers, retire la gravité et demande l'animation `12`. Le `6`
active ensuite le `7`, dont le chargement reste distinct. Les suites
après le premier `Break` d'A:134/A:135 ne sont pas reprises par le
runtime : le `6` ne pose donc pas `200`, et les deux gardent `12`.
A:136–137 sont inchangés entre nouvelle partie et revisite.

| C / record | Cap | Tuile Z de montée → descente | Si `860` est posé | Son à l'arrivée |
| --- | --- | --- | --- | --- |
| C:134 / `6` | Ouest (`8`) | `32 → 30` | Pas de vol | `301` |
| C:135 / `7` | Est (`24`) | `23 → 21` | Pas de vol | `301` |
| C:136 / `8` | Ouest (`8`) | `64 → 62` | Vol inchangé | Aucun |
| C:137 / `9` | Est (`24`) | `64 → 62` | Vol inchangé | Aucun |

La première passe de vol fixe le cap, demande le son `301` et cède la
passe. Chaque essai de montée réapplique `+3,5 px/tick` avant de tester
la tuile dans la boîte inclusive `X=0..51, Y=0..59`, à la hauteur
indiquée. Au passage suivant l'acceptation, la mouette passe à
l'animation `11`, retire la gravité, empêche les passagers et annule la
force verticale. **64 passes C** après cet arrêt (armement, `Wait(60)`,
puis les `Break`), la descente commence : chaque essai réapplique
`−129/256 px/tick` et teste la deuxième hauteur dans la même boîte.
Au passage suivant l'acceptation, le script annule la force, demande le
son éventuel, puis garde l'animation `12` sans répéter les effets.

## Ambiance du bateau : B:135

T2.2.11 porte le seul record `6` du calque `MapEvents`, avec octets B
d'origine et actif `135` sur la carte `389`. Le bytecode (offsets
`724–771` du [désassemblage](intro-programs-389.txt)) demande sept fois
le son brut `300` via `PlaySound2`, sans condition sur `860`. Chaque
demande arme une attente (`120, 10, 240, 120, 120, 50, 120`), puis un
`Break` sépare la fin de l'attente de la prochaine demande. Le `Restart`
à `766` demande le premier son de la boucle suivante dans la même passe ;
les octets `767–771` ne sont pas atteints dans cette boucle.

La [trace versionnée](intro-trace-389.txt) et la comparaison
synthétique concordent : demandes aux passes `1, 123, 135, 377, 499,
621, 673`, puis `795` ; période de **794 passes B éligibles**. Le
compteur est propre au record et n'avance pas pendant un blocage de
gameplay, même si le héros est alors hors zone. Le verrou de contrôle
seul ne gèle pas B. La zone est inclusive (`0..51`, `0..59`) : une
sortie éligible réarme le record, et une revisite ou un rechargement
repart de la première demande. L'ordre de la liste B est inchangé :
le son voit une écriture de `870` faite par le record `5` dans la
même passe. La fixture observe les demandes, pas leur lecture audible.

## Preuves complémentaires hors jeu

Les cas utilisent des fixtures synthétiques et le vrai dispatch B pour
comparer les deux exécutions, passage par passage : positions et remaps, caméra,
naissances, ordre des flags, contrôle, blocage et réarmement. La fixture
intégrée relie B:129, C:138, C:139, C:143, la marche C:140 et C:146 jusqu'au
contrôle rendu, sans bytecode pour ces relais du côté natif. Elle compare
aussi les initialisations A:133/A:138 et A:139–145 ainsi que les patrouilles
C:141–142 à l'interpréteur, et observe la prise de caméra du bloc au tick
`371`. Son héros reste hors du volume C:133.
Les arrivées du travelling sont injectées aux ticks `390/450`
ou `553/1023` : B reprend la caméra à `554` dans les deux cas, avant ou
après la désactivation. Les deux chemins reçoivent aussi les mêmes
déplacements et cases d'arrivée des marins, un scénario avec
`ForceAdjusted` injecté et le contact au sol à `1703` ou `1749`. La
revisite de C:139 et la reprise du compteur de C après un passage par F
sont exercées séparément.
La fixture C:138 isolée vérifie les bornes des deux boîtes, les refus sur
chaque axe, l'ordre caméra/animation, les pauses avant les deux tests et
avant la descente, puis la désactivation sans effet sur la caméra.
La fixture C:146 isolée vérifie le cycle A/C, le seuil au sous-pixel près, le
`Break` malgré un contact lu au lancement, l'attente malgré un contact
avec une autre entité, l'ordre flag/caméra/destruction et la non-répétition.
La fixture intégrée confirme le son demandé et les mutations de tuiles
via `CellStore`, pas le rendu, le son audible, la trajectoire, la collision
ou la durée réelle de la chute.
Les variantes de sélection prouvent l'absence de double exécution et
la préservation des autres records, cartes, octets et slots ; les cas
JSON v1 rechargent une séquence terminée et une interrompue sans conserver
l'avancement B ni le flag temporaire. Aucun export du jeu n'a été lu.

La trace versionnée de l'intro passe par la branche C:133 hors zone
avec le flag éteint ; elle ne montre aucune mutation de ces cellules par
C:133. La fixture dédiée compare donc les deux bascules au désassemblage
exécuté avec les mêmes coordonnées injectées : bornes, refus, inversion
pendant l'attente, ordre des écritures et du flag, reprise après un autre
slot et rechargement JSON v1 pendant une bascule.

Les fixtures des marins comparent les sept initialisations avec ou sans
`860`, les seuils de patrouille à une unité brute près, le détour sur une
grille synthétique et le retour de F:141/F:142. Un rechargement JSON v1
choisit la branche de revisite mais repart d'un A et d'une patrouille
neufs. La trace de nouvelle partie montre les premières inversions des
records `13` et `14` aux ticks `99` et `157` ; ces durées dépendent du
déplacement réel et ne sont pas des minuteries du script.

Les fixtures des mouettes comparent les quatre vols passage par passage
avec positions injectées ainsi que l'ordre des sons, du chargement et
de la naissance du `7` à la revisite. Elles vérifient les deux
branches et l'exclusivité entre les slots. Sans l'option native
d'ambiance, B:135 exécute toujours sa boucle legacy.
La trace de nouvelle partie confirme les quatre départs ; elle ne
constitue pas une recette de revisite ou du rendu des ombres.

## Couverture du dispatch connu de la carte 389

Périmètre : références des records de l'[inventaire de la carte](intro-roadmap.md#c-entités-et-map-events-de-la-map-389)
et du [désassemblage](intro-programs-389.txt), pas l'ensemble du corpus.

**44 références non nulles, 44 sélections natives vérifiées** : A `18`,
B `7`, C `12`, F `7`. Chaque cellule renseignée est l'octet local d'un
slot et identifie une référence distincte avec son calque et son record.
`—` désigne l'absence d'une référence recensée, pas l'absence d'un
comportement moteur (p. ex. E après la désactivation du bloc caméra).

| Calque | Record | A | B | C | F | Dispatch natif et comportement exercé hors jeu |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| MapEvents | 0 | — | 129 | — | — | Intro : délais, caméra, naissances, relais, contrôle, revisite/rechargement. |
| MapEvents | 1 | — | 130 | — | — | Écoutille `(18,38,8)` : refus, montée, copies, son et restitution du contrôle. |
| MapEvents | 2 | — | 131 | — | — | Écoutille `(15,28,7)` : mêmes phases et effets avec son propre gabarit. |
| MapEvents | 3 | — | 132 | — | — | Écoutille `(21,28,7)` : mêmes phases et effets avec son propre gabarit. |
| MapEvents | 4 | — | 133 | — | — | Écoutille `(16,42,5)` : mêmes phases et effets, distincte du bloc C:133. |
| MapEvents | 5 | — | 134 | — | — | Progression : chaque flag manquant, ordre, `870`, réarmement/sauvegarde. |
| MapEvents | 6 | — | 135 | — | — | Ambiance : trois boucles, blocage/sortie/reprise, ordre, revisite et rechargement. |
| Entities | 0 | 133 | — | — | — | Initialisation du bloc : gravité seule. |
| Entities | 1 | 133 | — | — | — | Initialisation du bloc : gravité seule. |
| Entities | 2 | 133 | — | — | — | Initialisation du bloc : gravité seule. |
| Entities | 3 | 133 | — | — | — | Initialisation du bloc : gravité seule. |
| Entities | 4 | 133 | — | — | — | Initialisation du bloc : gravité seule. |
| Entities | 5 | 133 | — | 133 | — | Initialisation ; zone, flag `0x8005`, deux rangées et reprises. |
| Entities | 6 | 134 | — | 134 | — | Initialisation et vol ouest ; sons, revisite et activation du `7`. |
| Entities | 7 | 135 | — | 135 | — | Initialisation et vol est ; sons, revisite sans redécollage. |
| Entities | 8 | 136 | — | 136 | — | Initialisation et vol ouest au seuil de montée `64`, sans son de vol. |
| Entities | 9 | 137 | — | 137 | — | Initialisation et vol est au seuil de montée `64`, sans son de vol. |
| Entities | 10 | 138 | — | 138 | — | Initialisation ; travelling, deux boîtes, pause et désactivation. |
| Entities | 11 | 139 | — | 139 | 139 | Initialisation/revisite ; signal du relais ou patrouille ; dialogue et `861`. |
| Entities | 12 | 140 | — | 140 | 140 | Initialisation/revisite ; marche, capture du choix, deux réponses, `863` et sauvegarde. |
| Entities | 13 | 141 | — | 141 | 141 | Initialisation ; patrouille sur 180 px, détour et reprise ; dialogue et `862`. |
| Entities | 14 | 142 | — | 142 | 142 | Initialisation ; patrouille sur 192 px et reprise ; dialogue et `864`. |
| Entities | 15 | 143 | — | 143 | 143 | Destruction en revisite ; relais d'écoutille et cellules ; dialogue sans écriture de flag. |
| Entities | 16 | 144 | — | — | 144 | Initialisation ; dialogue et `867`. |
| Entities | 17 | 145 | — | — | 145 | Initialisation ; dialogue selon `870` et écriture conditionnelle de `868`. |
| Entities | 18 | — | — | 146 | — | Relais de cabine : naissance, marche, contact injecté, `860` puis caméra et destruction. |

La [fixture de fermeture](../Alundra.Tests/Arcs/ShipIntroTests.Coverage.cs)
exerce séparément chaque référence : B via `RunMapEventsPass`, A/C/F
via `RunScript`. Le document synthétique place un `Break` sentinelle à
chaque entrée. Les options natives désactivées doivent le tracer ; avec
les mêmes options que `WorldProxy.InitializeWithWorld`, une seule
exécution est comptée et aucun opcode n'est tracé. Cette preuve porte
sur le choix du chemin pour les références connues ; les tests
différentiels associés portent sur les branches et effets, et n'ont
pas tous lieu dans la même simulation.

**Le compagnon `.events.json` reste requis au bootstrap.**
`MapEventProgramLoader.Load` fournit notamment `MapIndex` au runner
pour les gardes natives. Un document absent n'est pas l'équivalent d'une
carte native, et les cartes/entrées non portées ont encore besoin des
tables et du bytecode. Aucun fichier, format ni interpréteur n'est retiré.

## Recette locale par scénario

Depuis la racine, sans image du jeu ni asset original :

```powershell
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --filter 'FullyQualifiedName~ShipIntroTests|FullyQualifiedName~ShipDoorTests|FullyQualifiedName~ShipProgressionTests|FullyQualifiedName~ShipSailorInteractionTests|FullyQualifiedName~Sailor12PilotTests'
```

Pour isoler un scénario, remplacer le filtre par le ou les sélecteurs
`FullyQualifiedName~…` indiqués ci-dessous. La colonne manuelle est
**en attente** et s'applique séparément à un projet local autorisé.

| Scénario | Sélecteur et vérification synthétique | Vérification manuelle restante |
| --- | --- | --- |
| Nouvelle partie et pause | `NewIntroMatchesLegacy`, `IntroRelaysMatchLegacy`, `BlockedPassPausesWait` : ordre B/C, pauses, caméra et contrôle restitués après `860`. | Observer le placement, le trajet du bloc caméra et des marins, l'écoutille, la chute et le retour du contrôle ; reprendre d'une pause sans saut. |
| Revisite et rechargement | `ReloadedV1Save`, `ReloadedIntroFlag`, `GullLoadMatchesOnNewGameAndRevisit` : garder `860`, ne pas relancer l'intro, retrouver les positions et animations prévues. | Sauvegarder/recharger puis revenir sur la carte : jouer immédiatement, vérifier les placements, l'absence du `15` et la reprise des patrouilles `13–14`. |
| Bloc de zone et écoutilles | `BlockZone`, `ShipDoorTests` : franchir les limites injectées, vérifier les deux rangées, les refus, les gabarits et le flag temporaire. Voir [les quatre écoutilles](ship-doors-389.md). | Entrer, sortir puis rentrer dans le volume du bloc `5` ; confirmer collision/géométrie et franchissabilité sans fuite au rechargement. Ouvrir les quatre écoutilles et vérifier rendu, son et contrôle. |
| Interactions et quête | `Sailor12PilotTests`, `ShipSailorInteractionTests`, `ShipProgressionTests` : deux choix, reprise de C après F, flags individuels et pose de `870` seulement après le dernier requis. Les producteurs de `865`, `866` et `869` ne sont pas établis par les dialogues portés. Voir [pilote](sailor-12-pilot.md), [interactions](ship-sailor-interactions-389.md) et [progression](ship-progression-389.md). | Déclencher les dialogues avec le héros, essayer chaque choix sur des sauvegardes distinctes, confirmer les lignes, le contrôle, la progression et la persistance de `863`. |
| Mouettes et ambiance | `GullFlightMatches`, `Ambient` : caps, seuils, paliers, sons demandés, cadence B, blocage et redémarrage. | Observer vols, animations et ombres ; écouter plusieurs boucles et la reprise après une boîte ou le menu, puis vérifier la revisite. |
| Propriétaires connus | `KnownMap389ReferenceDispatches`, `AmbientDispatchDoesNotCapture` : 44 sélections sans opcode interprété sur le chemin natif ; le chemin legacy reste observable chez les voisins. | Les tests de sélection ne valident ni les assets, ni les collisions ni les parcours réels ; conserver la recette par scénario ci-dessus. |

**Prérequis pour le corpus :** établir l'inventaire par carte, calque,
record, slot et octet local/global, y compris les naissances et la
réaffectation d'entrées à l'exécution. Le [recensement hors jeu](formats/event-translation.md#recenser-les-entrées-avant-de-choisir-un-lot)
fournit ce relevé déclaratif et signale les sites statiques à vérifier.
Confirmer les corps et les
dépendances (flags, dialogues, cellules, audio, physique, ordre de
passe et sauvegarde) par désassemblage, traces de référence et recettes
autorisées. Construire des fixtures différentielles sans assets par
famille avant d'activer chaque lot ; garder l'interpréteur pour les
entrées non prouvées. Démontrer séparément l'indépendance du bootstrap
avant d'envisager de retirer un compagnon d'événements. T2.2 reste
ouvert pour le corpus ; T2.3 n'est pas commencé par ce lot.
