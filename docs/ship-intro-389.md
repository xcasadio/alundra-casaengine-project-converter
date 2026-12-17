# Carte 389 — orchestration de l'intro (B:129)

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
| 370 | Créer le bloc caméra `10` à `(0,+64,+48)` pixels du premier record `6` trouvé ; trois `Wait(60)` et un `Break`. C:138 peut prendre la caméra dès la naissance du bloc et le port ne le reprend pas avant le prochain ordre de B. |
| 554 | Poser le flag temporaire `0x83E8`, puis suivre le record `11` ; `Break`. |
| 555, 678, 801 | Activer `7`, `8`, puis `9`. Après chaque naissance : deux `Wait(60)` ; un `Break` entre les activations, trois avant la garde finale. |
| 926 au plus tôt | Si `860` est absent, rester en attente. Dès qu'il est visible dans la passe B, rendre le contrôle en préservant les autres bits, puis rester inerte. |

Un `Wait(60)` se termine 61 passages éligibles après son armement ; le
suivant s'arme dans ce même passage. Le verrou de contrôle n'arrête pas B.
Un blocage de la passe (p. ex. menu) ne fait ni avancer ni réarmer
le record. Une sortie de zone pendant une passe éligible réarme le record
sans annuler ses effets ; au retour, la garde initiale relit `860`.
L'état C# est attaché au record chargé, pas à la sauvegarde JSON v1.

## Passage de relais et arrivée C:146

C:139 (record `11`) voit `0x83E8` dans la passe des entités de la même
frame. Il pose ensuite `0x83EA` pour C:143 (record `15` : écoutille, son et
destruction), puis `0x83E9` pour la marche C:140 (record `12`, déjà en C#).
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
changement aux scripts voisins, à la physique, au moteur ou à la sauvegarde.

## Preuves hors jeu et recette restante

```powershell
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --filter FullyQualifiedName~ShipIntroTests
```

Les cas utilisent des fixtures synthétiques et le vrai dispatch B pour
comparer les deux exécutions, passage par passage : positions et remaps, caméra,
naissances, ordre des flags, contrôle, blocage et réarmement. La fixture de
relais exécute C:138/139/143 et la branche de marche de C:140 ; elle compare
aussi C:146 natif et legacy. Elle fournit les déplacements et arrivées en
zone, puis le contact au sol à `1703` ou, dans le cas retardé, à `1749`.
La fixture C isolée vérifie le cycle A/C, le seuil au sous-pixel près, le
`Break` malgré un contact lu au lancement, l'attente malgré un contact
avec une autre entité, l'ordre flag/caméra/destruction et la non-répétition.
La fixture intégrée confirme le son demandé et les mutations de tuiles
via `CellStore`, pas le rendu, le son audible, la trajectoire, la collision
ou la durée réelle de la chute.
Les variantes de sélection prouvent l'absence de double exécution et
la préservation des autres records, cartes, octets et slots ; les cas
JSON v1 rechargent une séquence terminée et une interrompue sans conserver
l'avancement B ni le flag temporaire. Aucun export du jeu n'a été lu.

Sur un projet local autorisé, lancer une nouvelle partie : vérifier les
plans caméra et le placement du héros, la naissance des trois mouettes,
le trajet réel des marins et l'écoutille (rendu, collision, son), puis le
retour de la caméra sur le héros et du contrôle après l'arrivée du bloc
au sol. Mettre en pause pendant l'intro et reprendre sans saut de séquence.
Après la séquence, sauvegarder et recharger ou revenir sur la carte :
le héros doit rester jouable, sans nouveau travelling, placement ou envol.
