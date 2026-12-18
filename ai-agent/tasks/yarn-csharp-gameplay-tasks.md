# Plan agent IA — Dialogues Yarn et gameplay C#

Plan d'exécution du chantier décrit dans l'[audit des contrats de formats](../../docs/audit-contrats-formats.md).
Les décisions D1 → D5 ont été arbitrées avec l'auteur le 2026-12-17 : **ce plan les applique, il ne les rediscute pas**.
Les propositions P1 → P3 sont soumises à approbation avec le plan.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

> **Quand écrire un plan** : dès que le travail demande plus d'un commit.
> **Avant d'écrire le plan** : poser toutes les questions en une seule fois ; ne rien inventer, ne rien supposer.
> **Après approbation** : exécution autonome, tâche par tâche ; arrêt sur ⚠️ Blocked.

## Objectif

Faire du `.yarn` la seule source d'auteur des dialogues et remplacer les événements, la progression des quêtes et les comportements IA issus des programmes PSX par du C# lisible. Le jeu livré n'aura plus besoin de `.events.json` ni d'un interpréteur PSX. Pendant la migration, garder le comportement existant pour les scènes non portées et utiliser l'interpréteur comme oracle de comparaison, pas comme architecture finale.

## État vérifié du dépôt (2026-12-17)

- `git log -1 --oneline` : base `b7c4f7cb` ; `git submodule status` : CasaEngine épinglé à `99903019`, sous-modules non initialisés dans le worktree coordinateur.
- `git show -s main` après intégration locale : `main` est sur `b7c4f7cb`. Rien n'a été poussé.
- `git status --short --branch` : `README.md` modifié, `docs/audit-modernisation-assets.md` et `docs/audit-contrats-formats.md` non indexés. Ne pas les intégrer au chantier par inadvertance.
- `alundra-project-generator/Writers/YarnDialogueWriter.cs:38,376` utilise déjà `YarnDialogueCompiler` ; le convertisseur historique a son propre writer homonyme. `alundra-casaengine-project-converter.Tests/Text/YarnTextEmitterTests.cs:25-52` compile déjà des sources synthétiques.
- `Alundra/Maps/WorldProxy.cs:945-949` charge le programme d'événements par monde via `MapEventProgramLoader`. `Alundra/Events/IEventProgramRunner.cs:14` existe ; `Alundra/Ai/NativeSpriteRegistry.cs:33` enregistre des comportements natifs.
- `Alundra/Session/GameState.cs:215-216,336` distingue flags persistants et temporaires ; `Alundra/SaveGames/SaveGame.cs:197-217,471-483` capture et restaure les mots persistants.
- `docs/intro-programs-389.txt` : à l'offset 1356, le Tick 140 du marin 12 contient les marches `1442–1491`, le dialogue à choix `1390–1417` et l'écriture du flag `863` à `1424`. `docs/intro-roadmap.md:365-366,445-451` distingue la marche d'intro et l'interaction après reprise du contrôle. Ces preuves sont statiques ; elles ne constituent pas une trace complète du pilote.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Limiter le chantier aux dialogues Yarn et aux événements, quêtes et IA en C#. |
| D2 | Maintenir et versionner le `.yarn` comme seule source des dialogues. Le `.dialogue` n'est qu'un artefact de publication si le runtime en a besoin. |
| D3 | Repérer et soumettre un pilote court couvrant déplacement, dialogue et état persistant. |
| D4 | Garder temporairement l'interpréteur pour les scènes non portées et la comparaison, puis retirer le format PSX du jeu livré. |
| D5 | Inclure le traducteur automatique, confirmé par l'auteur après clarification : c'est un outil de migration hors jeu, qui produit du C# relisible pour les programmes dont les opcodes et le flux sont compris. |
| D6 | Plan approuvé le 2026-12-17. Attendre que la migration CasaEngine soit intégrée dans `main` avant de créer la branche du chantier. |

| Réf | Proposition à approuver |
|---|---|
| P1 | **Pilote : marin 12, carte 389.** Ne pas porter toute l'intro. Exercer deux parcours courts du même comportement : la marche scriptée depuis son déblocage, puis l'interaction après l'intro qui ouvre le choix et pose le flag persistant `863`. Vérifier les deux réponses et la persistance après chargement d'une sauvegarde. Caractériser d'abord les préconditions et les appels inter-programmes ; si ce pilote ne peut pas être reproduit, s'arrêter plutôt que lui substituer une scène non validée. |
| P2 | Compiler le Yarn à la publication depuis l'arbre d'auteur ; l'extraction initialise cet arbre séparément et n'écrase jamais un fichier retouché. Garder les IDs et les signatures utilisés par le jeu. |
| P3 | Le traducteur d'outillage émet du C# compilable à partir d'un sous-ensemble prouvé. Il refuse un programme entier dès qu'une instruction, une cible ou une dépendance n'est pas résolue. La sortie relue peut devenir une source versionnée : pas de génération au démarrage ni de réécriture automatique des scripts maintenus à la main. |

## Règles d'exécution pour l'agent

- **Branche dédiée du worktree Orca `yarn-csharp-gameplay`**, créée depuis `main`, après approbation. Vérifier que la base inclut `b7c4f7cb` ; sinon, arrêter pour arbitrer la base. Ne jamais committer sur `main`.
- **Une seule tâche à la fois.** Passer de `⏳` à `🚧` avant de commencer. À la fin, valider, passer en `✅`, `🧪` ou `⚠️`, ajouter une note de validation, puis créer le commit dédié incluant le statut. Ne jamais laisser de tâche `🚧` en fin de session.
- **Un commit par tâche**, atomique et compilable, message anglais `type(area): summary`. Ne jamais pousser. Indexer uniquement les fichiers du chantier, un à un.
- **Orca natif** pour déléguer l'exécution aux workers `--agent copilot` dans un worktree de chantier. Le coordinateur relit les résultats et les preuves avant chaque validation ; ne pas substituer Claude silencieusement.
- **Ne rien inventer.** Si une API, une règle métier ou une dépendance manque, noter le blocage dans « Points ouverts » et s'arrêter. Une recette manuelle indisponible laisse la tâche en `🧪`.
- Build obligatoire dès que le code change : utiliser la solution Alundra et les projets ciblés ci-dessous. Si CasaEngine doit être modifié, utiliser aussi le build et les tests moteur applicables après approbation de cette extension.
- Langue : plan en français ; code, messages de commit et nouvelles docs techniques en anglais. Ne pas ajouter d'allocations évitables aux chemins chauds ni de dépendance à l'éditeur dans le runtime.

## Légende des statuts

- ⏳ Todo : pas encore commencé.
- 🚧 In progress : en cours de modification locale.
- 🧪 Needs testing : code écrit, validation incomplète ou en attente.
- ✅ Done : code validé, build/tests OK, commit effectué.
- ⚠️ Blocked : bloqué par une erreur non résolue ou une décision manquante.

## Validation globale

- `dotnet build .\alundra-casaengine-project-converter.slnx` avec les sous-modules épinglés et initialisés.
- Suites ciblées de `Alundra.Tests` et `alundra-casaengine-project-converter.Tests` ; suite sans disque de `alundra-project-generator.Tests` avec le filtre documenté `Category!=RealDisc&Category!=Generator`.
- Comparer les traces sur les mêmes états initiaux et entrées : ordre des actions et des ticks, mouvement et collision, choix du dialogue, restitution du contrôle, flags persistants et temporaires, puis sauvegarde/rechargement.
- Recette sur un projet local autorisé : lancer le pilote et une scène convertie de chaque famille, vérifier les transitions et la progression. Pour la livraison finale, vérifier le démarrage et le chargement de toutes les cartes sans dépendance au bytecode PSX. Ne pas distribuer les assets originaux.

---

## Phase 0 — Référence vérifiable

### 🧪 T0.1 — Caractériser le pilote et recenser les points d'entrée

- Objectif : fixer le périmètre du marin 12 et la mesure de couverture nécessaire à la bascule finale.
- Sources : `docs/intro-programs-389.txt`, `docs/intro-roadmap.md`, `Alundra/Events`, `Alundra/Ai`, `Alundra.Tests`.
- Étapes : recenser les déclencheurs par carte, slot et type de comportement ; relever les dépendances du pilote ; capturer une trace de référence ou produire une fixture synthétique correspondant aux préconditions établies ; séparer les résultats confirmés des cas à vérifier sur projet réel.
- Validation : référence reproductible pour marche, dialogue, flag `863` et sauvegarde ; couverture initiale distinguant programmes référencés, compris et exercés. Un flag de test ne remplace pas le flag du scénario.
- Commit : `test(gameplay): characterize the first migration scenario`
- Note de validation (2026-12-17) : [recensement et preuve](../../docs/sailor-12-pilot.md), 39 programmes référencés sur la 389, 32 dispatchés dans la trace d'intro, aucun F. La solution compile et les 35 tests ciblés sans assets originaux passent, dont la fixture du pilote : huit seuils de marche, activation du bloc 18, deux réponses via F puis C, écriture de `863` (distinct de la garde `871`), retour du contrôle et aller-retour d'une sauvegarde JSON. La recette manuelle reste à faire (pas d'export local `alundra-project/Maps`) : collisions/navigation, déclenchement par le héros et chargement en jeu non exercés.

## Phase 1 — Yarn et pilote natif

### ✅ T1.1 — Faire du Yarn la source de publication

- Objectif : modifier un `.yarn`, republier et obtenir le nouveau dialogue sans réextraire le jeu.
- Fichiers : les deux `Writers/YarnDialogueWriter.cs`, leurs tests et la documentation de publication.
- Étapes : séparer initialisation et compilation ; faire compiler les deux chaînes depuis la source d'auteur avec le compilateur existant ; préserver les clés de nœuds, IDs catalogués et contrats de marqueurs ; rendre explicites les échecs de compilation.
- Validation : une retouche survit à la régénération et est visible dans le `.dialogue` régénéré ; les deux chaînes préservent les mêmes références ; une erreur Yarn empêche une publication trompeuse.
- Commit : `feat(dialogue): publish compiled dialogues from Yarn sources`
- Note de validation (2026-12-17) : [commandes et contrat](../../docs/formats/dialogues-yarn.md#initialiser-éditer-et-republier). Les fixtures des deux chaînes vérifient la retouche après régénération, les IDs du catalogue et les clés de nœuds/pages. Les deux exécutables republient sans disque ni extraction, renvoient `1` sur un Yarn invalide et laissent le dernier artefact valide inchangé. Solution compilée ; 131 tests ciblés du convertisseur, 114 tests du générateur sans disque et 38 tests runtime ciblés passent. Aucun asset original utilisé.

### 🧪 T1.2 — Porter le pilote en C# avec des actions partagées

- Objectif : jouer les deux parcours du pilote avec le chemin natif et conserver les scènes legacy intactes.
- Fichiers : `Alundra/Events`, `Alundra/Maps/WorldProxy.cs`, `Alundra.Tests`.
- Étapes : identifier le point de dispatch et les services existants ; extraire uniquement les actions utiles (mouvement, attente, dialogue, progression) ; porter le pilote en C# avec états et conditions nommés ; garantir un seul propriétaire par point d'entrée pendant la coexistence.
- Validation : traces équivalentes selon T0.1, y compris les deux choix, sauvegarde/rechargement et non-exécution du chemin legacy pour le pilote. Une scène non portée continue de fonctionner comme avant.
- Commit : `feat(gameplay): port the first scenario to native C#`
- Note de validation (2026-12-17) : [périmètre et comparaison](../../docs/sailor-12-pilot.md#native-ownership-and-differential-evidence). La solution compile ; 172 tests runtime ciblés (dont 21 cas du pilote), 17 tests ciblés du convertisseur et 114 tests du générateur sans disque passent. À stimuli identiques, les traces concordent tick par tick (marche, collision/détour, deux choix, garde 871, contrôle, temporaires, sauvegarde de 863). C:140 et F:140 pour la seule entité 12 de la carte 389 ne lancent aucun opcode legacy ; les autres entrées testées restent interprétées. Aucun asset original utilisé ; la recette manuelle de la carte 389 reste à faire sur un projet local autorisé.

## Phase 2 — Accélérer et étendre la couverture

### ✅ T2.1 — Construire le traducteur automatique hors runtime

- Objectif : émettre du C# maintenable pour un premier sous-ensemble prouvé, sans produire de traduction partielle silencieuse.
- Sources : `Alundra/Events/EventProgramRunner.cs`, `docs/formats/events.md`, `docs/intro-programs-389.txt` et traces T0.1.
- Étapes : décoder les instructions et le graphe de contrôle du sous-ensemble ; mapper aux actions partagées ; générer de manière déterministe et conserver la provenance hors runtime ; produire les diagnostics de refus par programme et site.
- Validation : compiler la sortie ; comparer ses traces à l'oracle sur branches, boucles et attentes prises en charge ; rejeter une cible invalide, une instruction tronquée ou inconnue, et un appel non résolu ; ne jamais écraser une source maintenue.
- Commit : `feat(tooling): translate verified event programs to C#`
- Note de validation (2026-12-17) : [commande, sous-ensemble C/F et refus](../../docs/formats/event-translation.md). La sortie compilée reproduit le corps synthétique de F:140 et les traces par tick de la fixture C pour les branches, la boucle, les attentes et les effets sur les flags et le contrôle. C:140 complet n'est pas traduisible par ce sous-ensemble. Les refus n'écrivent aucun brouillon ; l'invocation CLI préserve une sortie existante. Solution compilée ; 191 tests runtime ciblés (dont 19 du traducteur), 17 tests du convertisseur et 114 tests du générateur sans disque passent. Aucun changement du runtime ni asset original utilisé ; la recette manuelle du pilote reste en attente.

### ⏳ T2.2 — Porter les événements et la progression des quêtes par lots

- Objectif : couvrir les points d'entrée de scénario avec du C# natif et préserver la compatibilité des sauvegardes.
- Fichiers : `Alundra/Events`, `Alundra/Session`, `Alundra/SaveGames`, `Alundra.Tests`.
- Étapes : découper le recensement en lots de cartes et de dépendances ; utiliser la traduction relue quand elle est prouvée, porter manuellement le reste ; nommer conditions, étapes et effets de quête ; réutiliser l'état existant plutôt que dupliquer les flags.
- Validation : aucun double déclenchement ; transitions, retours de carte et restaurations d'une sauvegarde historique concordent sur chaque lot. Avant l'exécution, inscrire un identifiant et un commit dédiés par lot confirmé dans le recensement.
- Commit : `feat(gameplay): migrate a verified event and quest batch`

#### 🧪 T2.2.1 — Évaluer la progression des marins sur la carte 389

- Entrée : événement de carte record `5`, slot `B`, octet local `134` (`0x86`), et aucun autre propriétaire. Sources : [désassemblage, offsets 688–722](../../docs/intro-programs-389.txt), [recensement du pilote](../../docs/sailor-12-pilot.md), `WorldProxy.RunMapEventsPass`.
- Dépendances : flags persistants `861–869`, dont `863` écrit par le marin 12. L'entrée ne produit que `870` ; elle garde l'attente initiale, contrôle à chaque passage éligible jusqu'à réussite, puis reste terminée tant que le record n'est pas réarmé. Réutiliser le scheduler et la sauvegarde actuels. Port manuel : le traducteur ne couvre ni B, ni `0x33`/`0x4B`.
- Validation : comparer au legacy sur fixtures sans assets, chaque flag manquant, ordre, réarmement, rechargement de sauvegarde et exactitude du dispatch. La recette réelle et les autres lots demeurent hors de cette preuve.
- Commit : `feat(gameplay): migrate a verified event and quest batch`
- Note de validation (2026-12-17) : [contrat et recette](../../docs/ship-progression-389.md). La comparaison synthétique confirme chaque flag manquant, la pose unique de `870` par visite, l'ordre de la passe, le retour en zone et le rechargement JSON v1 avant/après réussite. Seul le record 5 de la carte 389 portant `B:134` quitte l'interpréteur. Solution compilée ; 209 tests runtime ciblés (dont 18 du lot), 17 du convertisseur et 114 du générateur sans disque passent. Aucun asset original utilisé ; recette manuelle et reste du corpus non validés.

#### 🧪 T2.2.2 — Porter les autres interactions des marins de la carte 389

- Entrées : slot `F` uniquement, records `11`, `13–17`, octets locaux `139`, `141–145` respectivement. `F:140` reste au pilote, les slots A/C et les autres propriétaires restent hors lot. Sources : [désassemblage, offsets 1636–1707](../../docs/intro-programs-389.txt) et [records de la carte](../../docs/intro-roadmap.md#c-entités-et-map-events-de-la-map-389).
- Dépendances : `F:139` et `F:145` lisent le flag `870` du lot T2.2.1 pour choisir la variante locale. Les six interactions ouvrent des nœuds Yarn en mode `0` sans opcode de choix ; préserver l'orientation, la présentation du locuteur, le refus sur boîte occupée, les actions après ouverture et la reprise de C. Écritures prouvées : `861`, `862`, `864`, `867`, `868` uniquement ; pas de producteur supposé pour `869`. Port manuel : le traducteur ne couvre ni `0x0D`/`0x27`, ni les `Break` de F.
- Validation : comparer les six entrées au legacy, dont `870` off/on, boîte occupée, dégradé et retours C ; distinguer les mêmes octets d'autres records/cartes/slots et vérifier `F:140`/`B:134`. Recette réelle hors fixture.
- Commit : `feat(gameplay): port the ship sailors' interactions`
- Note de validation (2026-12-17) : [contrat et recette](../../docs/ship-sailor-interactions-389.md). Les 21 cas du lot confirment les nœuds, l'ordre des écritures, les variantes `870`, la boîte occupée, la reprise C et l'exclusivité. Le pilote et B:134 restent couverts par leurs suites. Solution compilée ; 187 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent. Les sélections runtime élargies requièrent des exports réels absents et ne sont pas couvertes. Aucun asset original utilisé ; recette en jeu et reste du corpus non validés.

#### 🧪 T2.2.3 — Porter les quatre écoutilles de la carte 389

- Entrées : records MapEvents `1–4` et octets locaux B `130–133` respectivement, sur la seule carte `389`. Sources : [recensement des MapEvents et trace](../../docs/intro-roadmap.md#11-qui-pilote-la-cinématique--les-map-events-slot-b-sur-lentité-joueur), [désassemblage, offsets 400–686](../../docs/intro-programs-389.txt), `WorldProxy.BuildMapEvents`. B:129, B:134 et C:133 sont hors lot.
- Dépendances : volume du joueur, sol de l'entité logique, Haut maintenu sur le pad du tick, contrôle, audio et mutations de cellules. Port manuel paramétré (le traducteur n'accepte pas B) : conserver les deux `Break`, les attentes `8` et `15`, les copies et masques dans l'ordre, le blocage de la passe et le réarmement existants. Aucun état de sauvegarde.
- Validation : comparer les quatre configurations à l'interpréteur sur fixtures, dont chaque refus, le blocage, les retours de zone et les propriétaires voisins. La recette réelle reste hors fixture.
- Commit : `feat(gameplay): port the four ship hatches`
- Note de validation (2026-12-17) : [contrat et recette](../../docs/ship-doors-389.md). Les 14 cas du lot confirment les quatre configurations, les refus, les deux `Break`, les effets aux passages `t+1`, `t+10` et `t+26`, les réarmements, le rechargement JSON v1 et l'exclusivité avec B:134 et C:133. Solution compilée ; 225 tests runtime ciblés, 18 du convertisseur et 114 du générateur passent sans asset original. Recette manuelle et reste du corpus non validés.

#### 🧪 T2.2.4 — Porter l'orchestration de l'intro B:129

- Entrée : carte `389`, seul record MapEvents `0`, octet local B `129` à l'origine et en cours. Sources : [désassemblage, offsets 300–398](../../docs/intro-programs-389.txt), [trace](../../docs/intro-trace-389.txt) et `IntroTraceHarnessTests`. Port manuel ; le traducteur ne couvre pas B.
- Dépendances : table des identifiants de sauvegarde, caméra, positions et activations existantes. Préserver la branche `860` déjà posé, les attentes et `Break`, la naissance des records `10`, `7–9`, le signal `0x83E8` pour C:139 et le retour du contrôle sur `860` depuis C:146, via les parcours C:139/C:140/C:143. Ces scripts et leurs mouvements restent hors portage.
- Validation : comparer les parcours neuf et retour à l'interpréteur sur fixtures, dont les jalons et le blocage/réarmement, les échanges de flags dans l'ordre B puis C et le rechargement JSON v1 ; vérifier l'exclusivité du record. Recette réelle hors fixture.
- Commit : `feat(gameplay): port the ship intro sequence`
- Note de validation : [preuves et recette](../../docs/ship-intro-389.md). Les 12 cas du lot confirment les actions aux passages `1`, `2`, `370`, `554`, `555`, `678`, `801`, la garde finale à partir de `926`, le relais C et la restitution au passage suivant, la revisite, le blocage/réarmement, le rechargement JSON v1 et l'exclusivité. Solution compilée ; 95 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. La recette en jeu et le reste du corpus ne sont pas validés.

#### 🧪 T2.2.5 — Porter le relais de fin d'introduction C:146

- Entrée : carte `389`, record dynamique `18`, seul slot C local `146`. Sources : [désassemblage, offsets 1498 et 1608–1635](../../docs/intro-programs-389.txt), [trace](../../docs/intro-trace-389.txt), [contrat de B:129](../../docs/ship-intro-389.md) et `WorldProxy.RunEntityBlock`.
- Dépendances : C:140 active le bloc, le chemin de naissance et la sélection des slots restent inchangés. Réutiliser caméra, gravité, orientation/animation, marche `48` avec détour permis, force verticale et destruction ; respecter le `Break` avant le premier test de sol et l'ordre `860`, caméra héros, destruction. B:129 rend le contrôle à sa passe suivante. Aucun changement de physique ou de sauvegarde ; port manuel (le cocktail mouvement, chute et destruction n'est pas pris en charge par le traducteur).
- Validation : comparer les deux chemins sous les mêmes stimuli sans disque, incluant naissance, attente retardée, unicité des effets, autres propriétaires et ordre de passe. La collision réelle, les visuels et la recette en jeu restent hors fixture.
- Commit : `feat(gameplay): port the ship intro landing handoff`
- Note de validation : [preuves et recette](../../docs/ship-intro-389.md#passage-de-relais-et-arrivée-c146). Huit cas couvrent ce lot (19 pour l'intro) : naissance depuis C:140, sélection A puis C, marche et chute au seuil exact, attente jusqu'au contact injecté à `1703` ou `1749`, pose de `860` puis caméra et destruction sans répétition, restitution à la passe B suivante et exclusivité C:146. Solution compilée ; 112 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. La collision réelle et la recette en jeu restent à valider ; le reste du corpus n'est pas couvert.

#### 🧪 T2.2.6 — Porter les relais C:139 et C:143

- Entrées : carte `389`, seul slot C local `139` du record `11` et seul slot C local `143` du record `15`. Sources : [désassemblage, offsets 1168–1353 et 1520–1605](../../docs/intro-programs-389.txt), [inventaire de la carte](../../docs/intro-roadmap.md#c-entités-et-map-events-de-la-map-389), [contrat de l'intro](../../docs/ship-intro-389.md) et runtime.
- Dépendances : `0x83E8` de B:129 autorise la poursuite de C:139, qui publie `0x83EA` pour la trappe C:143 puis `0x83E9` pour la marche C:140. Conserver la branche `860` déjà posé, les deux zones d'arrivée, les marches avec collision et la patrouille avec détour, les attentes et les pauses. La trappe conserve le son `61`, les copies de cellules dans l'ordre, le déplacement hors champ et la destruction. Port manuel ; le traducteur ne couvre pas les opérations de mouvement et de cellule. A/F, C:140/C:146, physique et sauvegarde hors lot.
- Validation : comparer les parcours complets et les refus/reprises sur fixtures sans disque, incluant visite après `860`, collisions injectées, interruption de slot et exclusivité. Recette réelle hors fixture.
- Commit : `feat(gameplay): port the ship crew handoffs`
- Note de validation : [preuves et recette](../../docs/ship-intro-389.md#marin-et-écoutille-c139-et-c143). Seize cas couvrent ce lot (33 pour l'intro) : refus et reprise aux deux zones, collision injectée à l'armement, patrouille de revisite, reprise après F, ordre `0x83E8 → 0x83EA → 0x83E9`, son, copies et destruction de la trappe, et propriétaires exacts. Solution compilée ; 139 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. Collision, rendu, son audible et recette réelle restent à vérifier.

#### 🧪 T2.2.7 — Porter le travelling C:138 du bloc caméra

- Entrée : carte `389`, seul record dynamique `10`, slot C local `138`. Sources : [désassemblage, offsets 228–229, 349 et 1124–1164](../../docs/intro-programs-389.txt), [trace](../../docs/intro-trace-389.txt), [contrat de l'intro](../../docs/ship-intro-389.md) et runtime. B:129 le crée près du record `6` ; son propre A:138 reste interprété.
- Dépendances : caméra, orientation/animation et déplacement existants. Conserver les deux boîtes inclusives, l'arrêt d'animation, les `Break`, la vitesse verticale `−0,75 px/tick` et la désactivation. B:129 reprend la caméra selon sa propre séquence, sans attendre la fin de C:138. Port manuel ; le traducteur ne couvre pas les opérations de caméra et de déplacement.
- Validation : comparer C natif et legacy sans disque, incluant les refus, les limites de zone, la naissance et la reprise caméra. Exercer la chaîne des relais déjà portés jusqu'au contrôle rendu en injectant le mouvement, puis documenter les limites et les familles encore interprétées sur la carte. Aucune modification de moteur, de physique, de saut ou d'ombre.
- Commit : `feat(gameplay): port the ship intro camera travel`
- Note de validation : [contrat, preuves et recette](../../docs/ship-intro-389.md#travelling-du-bloc-caméra--c138) et [inventaire restant](../../docs/ship-intro-389.md#programmes-encore-interprétés-sur-la-carte-389). Huit nouveaux cas portent l'intro à 41 ; les deux scénarios intégrés comparent la chaîne des relais natifs à la chaîne interprétée jusqu'au retour du contrôle, avec désactivation avant ou après la reprise caméra de B. Solution compilée ; 131 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. Le trajet réel du bloc caméra, la collision, le rendu et la recette en jeu restent à valider.

#### 🧪 T2.2.8 — Porter la famille des blocs de la carte 389

- Entrées : A:133 des records `0–5`, A:138 du record dynamique `10` et C:133 du seul record `5`, octets locaux sur la carte `389`. Sources : [désassemblage, offsets 132–133, 228–229 et 772–865](../../docs/intro-programs-389.txt), [trace](../../docs/intro-trace-389.txt), [inventaire de la carte](../../docs/intro-roadmap.md#c-entités-et-map-events-de-la-map-389) et runtime.
- Dépendances : garder l'initialisation A séparée de C ; C lit le héros dans la boîte inclusive `(15..21,32..40,25..30)`, bascule les deux rangées sur deux passes et utilise le flag temporaire `0x8005`. Conserver l'ordre, les `Break` et la fin d'une bascule même si le héros change de zone. B:133, C:138, physique, formats et autres familles inchangés.
- Validation : comparer les entrées et sorties de zone, les reprises et le rechargement dans des fixtures natives/legacy ; vérifier les propriétaires et raccorder les initialisations à la fixture d'introduction sans modifier l'oracle legacy.
- Commit : `feat(gameplay): port the ship block programs`
- Note de validation : [contrat et recette](../../docs/ship-intro-389.md#initialisation-et-zone-des-blocs--a133-a138-et-c133). 23 nouveaux cas couvrent la gravité des sept propriétaires, les deux bornes et les six refus, les deux bascules même après inversion de présence, la reprise après F, le rechargement et l'exclusivité. Les initialisations sont comparées à l'interpréteur dans la fixture d'intro jusqu'au retour du contrôle ; B:133 et C:138 gardent leurs chemins. Solution compilée ; 161 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. La franchissabilité réelle et la recette en jeu restent à valider.

#### 🧪 T2.2.9 — Porter les initialisations et les patrouilles des marins

- Entrées : A locaux `139–145` des records `11–17`, C locaux `141–142` des records `13–14`, sur la carte `389`. Sources : [désassemblage, offsets 232–298 et 1504–1518](../../docs/intro-programs-389.txt), [trace](../../docs/intro-trace-389.txt), [inventaire de la carte](../../docs/intro-roadmap.md#c-entités-et-map-events-de-la-map-389) et runtime.
- Dépendances : garder l'ordre A puis C, l'animation initiale, les deux repositionnements et la destruction conditionnés par `860`. Les deux patrouilles partagent la marche avec détour du runtime, avec des seuils distincts (`180` et `192` pixels), inversion et `Break`. Préserver la reprise de C après F et les propriétaires voisins ; pas de modification de physique ou de sauvegarde.
- Validation : comparer la nouvelle partie, la revisite, les seuils, les reprises et le rechargement à l'interpréteur sans assets ; raccorder le lot à la fixture d'intro si possible.
- Commit : `feat(gameplay): port ship sailor loads and patrols`
- Note de validation : [contrat et recette](../../docs/ship-intro-389.md#initialisations-et-patrouilles-des-marins). 21 nouveaux cas (85 pour `ShipIntroTests`) comparent les sept chargements avec et sans `860`, les deux seuils et la reprise après F, le détour sur grille synthétique, le rechargement et les sélections. Les deux scénarios d'intro conservent l'oracle legacy jusqu'au retour du contrôle. Solution compilée ; 183 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. Le rendu des animations, les positions de revisite et les trajectoires réelles restent à vérifier.

#### 🧪 T2.2.10 — Porter les chargements et les vols des mouettes

- Entrées : A et C locaux `134–137` des records `6–9`, exclusivement sur la carte `389`. Sources : [désassemblage, offsets 136–226 et 868–1123](../../docs/intro-programs-389.txt), [trace](../../docs/intro-trace-389.txt), [inventaire de la carte](../../docs/intro-roadmap.md#c-entités-et-map-events-de-la-map-389) et runtime.
- Dépendances : garder les effets A jusqu'au premier `Break` ou `End`, dont ombre, son, `200`, placement et naissance de revisite ; garder en C la garde `860` des deux premières mouettes, les quatre paires de hauteurs, impulsions réappliquées, ordres des animations et sons, `Wait(60)` et `Break`. Ne modifier ni la physique ni le rendu ni B:135.
- Validation : comparer ordonnanceur, deux branches et tous les seuils/ticks avec positions et effets injectés ; vérifier l'exclusivité avec les autres cartes, records et slots, et séparer la recette en jeu.
- Commit : `feat(gameplay): port ship gull loads and flights`
- Note de validation : [contrat et recette](../../docs/ship-intro-389.md#chargements-et-vols-des-mouettes). 18 nouveaux cas (103 pour `ShipIntroTests`) comparent les deux branches des quatre propriétaires, l'ordre des sons, la naissance de revisite, les seuils et les 64 passes entre l'arrêt de montée et la reprise de descente. B:135 reste interprété, y compris sa première attente. Solution compilée ; 201 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. Vols, placement en revisite, son audible et rendu restent à vérifier en jeu.

#### 🧪 T2.2.11 — Porter B:135 et vérifier la couverture de la carte 389

- Entrée : seul `MapEvents` record `6` sur la carte `389`, octets B d'origine et actif `135`. Sources : [désassemblage, offsets 724–771](../../docs/intro-programs-389.txt), [trace](../../docs/intro-trace-389.txt), [inventaire de la carte](../../docs/intro-roadmap.md#c-entités-et-map-events-de-la-map-389) et `WorldProxy.RunMapEventsPass`.
- Dépendances : réutiliser le son brut `300` et l'ordonnanceur B. Préserver les sept attentes, les `Break`, la période de `794` passes éligibles, le gel et le réarmement ; pas de garde de revisite ni de changement audio, moteur ou formats.
- Validation : comparer plusieurs boucles et reprises à l'interpréteur ; vérifier chaque référence connue par propriétaire et slot, distinguer dispatch, comportement synthétique et recette manuelle, et documenter le bootstrap et le prérequis corpus. Ne pas clôturer T2.2 global ni commencer T2.3.
- Commit : `feat(gameplay): port ship ambience and verify map dispatch`
- Note de validation : [contrat, couverture par record et recette locale](../../docs/ship-intro-389.md#ambiance-du-bateau--b135). Trois boucles à `794` passes éligibles, sortie gelée puis réarmement, ordre B:134 → B:135 et rechargement de `860` concordent avec le legacy ; les 44 références inventoriées sélectionnent le natif sans opcode interprété. Solution compilée ; 287 tests runtime ciblés, 20 du convertisseur et 114 du générateur passent sans asset original. Les sept tests d'intégration audio de la sélection élargie requièrent les exports `Maps`/`Sounds` absents ; son audible et recette en jeu restent à vérifier. Le bootstrap `.events.json` et le reste du corpus ne sont pas validés par cette fermeture.

#### ✅ T2.2.12 — Rendre reproductible le recensement des entrées du corpus

- Sources : index des mondes, calques `Entities`/`MapEvents`, compagnons d'événements ; réutiliser l'audit statique et le validateur T2.1.
- Validation : comparer les propriétaires et octets d'une fixture 389 à la matrice versionnée ; exercer les références globales, corps manquants, sites dynamiques et réaffectations non prouvés, refus T2.1 et diagnostics d'entrée. Lecture seule, sans disque ni changement runtime. Documenter les prérequis pour choisir un autre lot, sans porter une nouvelle carte.
- Commit : `feat(tools): reproduce the event entry census offline`
- Note de validation : [commande, limites et prérequis](../../docs/formats/event-translation.md#recenser-les-entrées-avant-de-choisir-un-lot). La CLI retrouve exactement les 44 tuples de la matrice 389 sur une fixture synthétique et distingue corps absents, local/global, indices invalides, candidats T2.1 et sites statiques non prouvés. Solution compilée ; 269 tests ciblés d'Alundra et 20 du convertisseur passent. Aucun export réel ni asset original lu ; le relevé du corpus sur un export autorisé reste à faire avant de choisir le lot suivant. Aucun port/runtime ni retrait du compagnon ; T2.2 reste ouvert et T2.3 n'est pas commencé.
- Relevé sur l'export autorisé effectué en T2.2.13.

#### ✅ T2.2.13 — Mesurer les entrées sur l'export local autorisé

- Comparer les propriétaires et octets de la carte 389 aux 44 tuples de référence ; délimiter les écarts et mesurer les cartes lisibles, les références, les corps, les candidats T2.1 et les sites non résolus.
- Publier seulement les mesures agrégées, diagnostics et références utiles ; proposer un petit lot sans le porter. Lecture seule, sans régénération ni recette graphique ; pas de changement runtime ou de format.
- Commit : `docs(gameplay): measure the event entry census on the local export`
- Note de validation : [mesures, diagnostics et commandes](../../docs/event-entry-census.md). La carte 389 concorde sur les 44 tuples et 39 offsets ; les 483 cartes indexées sont lisibles. Sur 9 034 références de record, 8 968 pointent dans le blob, 37 références de script restent non résolues et 743 références C/F (564 entrées distinctes) sont candidates T2.1. Solution compilée et 70 tests ciblés réussis. Prochain lot proposé, non commencé : carte 168, record 2, F:131 seul, en préservant l'attente de C:131. Aucun changement dans l'export et aucune recette en jeu ; T2.2 reste ouvert, T2.3 non commencé.

#### 🧪 T2.2.14 — Porter l'interaction F:131 de la carte 168

- Entrée : seul `Entities/2/F:131` sur la carte `168` ; confirmer corps, proposition T2.1 et dépendance de C:131 à partir de l'export autorisé en lecture seule.
- Validation : comparer la prise d'interaction, l'écriture temporaire et la reprise de C:131 (resté legacy), ainsi que les replis hors du propriétaire exact, sur fixtures synthétiques. Garder le compagnon, ne toucher ni aux six cartes non résolues ni à T2.3.
- Commit : `feat(gameplay): port map 168 interaction trigger`
- Note de validation : [contrat relu, fixture et recette restante](../../docs/event-entry-census.md#carte-168--fermeture-du-dispatch-connu). T2.1 produit tout F:131 ; à l'issue de ce lot, seul F était natif, avant le port de C en T2.2.15. Solution compilée et 234 tests ciblés réussis, dont les régressions de la carte 389. Reste la recette en jeu (spawn, interaction, dialogue Yarn, contrôle et revisite). Aucun changement dans l'export ni sur les six cartes non résolues ; T2.2 reste ouvert, T2.3 non commencé.

#### 🧪 T2.2.15 — Porter le tick C:131 de la carte 168

- Entrée : seul `Entities/2/C:131` sur la carte `168` ; revalider le corps et sa dépendance à F:131 sur l'export autorisé en lecture seule. Porter à la main, sans étendre T2.1.
- Validation : comparer C/F natifs aux deux slots legacy, y compris attente, reprise sur dialogue occupé, ordre des effets, revisite et garde exacte. Documenter la fermeture du dispatch connu et un critère de regroupement par famille ; conserver le compagnon.
- Commit : `feat(gameplay): port map 168 interaction tick`
- Note de validation : [contrat, couverture et recette](../../docs/event-entry-census.md#carte-168--fermeture-du-dispatch-connu). Build réussi ; 262 tests synthétiques ciblés réussis, dont les régressions de la 389. Trois cas hors lot des suites dialogue demandent un export à un emplacement absent du harnais. Les deux seules références recensées de la 168 sélectionnent le natif ; la recette en jeu reste à faire, le compagnon est conservé. Aucun changement dans l'export, T2.2 reste ouvert et T2.3 non commencé.

#### 🧪 T2.2.16 — Porter la famille de dialogues avec verrou jusqu'à fermeture

- Aucun autre propriétaire certain de la famille 168. Lot de repli prouvé : `252/Entities/1/C:130` et `F:130`, `254/Entities/0/C:129` et `F:129`, `257/Entities/0/C:129` et `F:129` (octets locaux complets).
- F verrouille puis pose le flag temporaire ; C consomme le flag, oriente l'acteur, retente l'ouverture si occupée, attend la fermeture et libère le verrou avant de boucler. Seuls les flags et les nœuds locaux vérifiés sont paramétrés.
- Validation : comparer C/F natifs et legacy sur chaque variante, y compris refus, reprises distinctes et sélection exclusive. Aucun autre tuple porté ; garder le compagnon et ne pas commencer T2.3.
- Commit : `feat(gameplay): port close-gated dialogue family`
- Note de validation : [preuves, variantes et recette](../../docs/event-entry-census.md#t2216--dialogues-verrouillés-jusquà-la-fermeture). Build réussi ; 279 tests synthétiques ciblés réussis, dont les trois différentiels et les régressions 168/389. Six tuples seulement portés ; restent la recette en jeu et l'examen des autres candidats. Export et compagnon conservés, T2.2 ouvert et T2.3 non commencé.

#### 🧪 T2.2.17 — Étendre le dispatch de la famille à verrou jusqu'à fermeture

- Tuples exacts (calque `Entities`, octets locaux complets, C et F pour chaque record) : `252/2 C:131 F:131`, `252/3 C:132 F:132`, `252/4 C:133 F:133`, `252/5 C:134 F:134` ; `254/1 C:130 F:130`, `254/2 C:131 F:131`, `254/3 C:132 F:132` ; `255/0 C:129 F:129`, `255/1 C:130 F:130` ; `256/3 C:132 F:132` ; `297/0 C:129 F:129`, `297/1 C:130 F:130`.
- Réutiliser le script T2.2.16 sans élargir la garde ; comparer chaque nouveau propriétaire aux slots legacy avec la fixture paramétrée. Documenter le recensement de la famille et les exclusions : cinq candidats validés en 299 restent hors lot, dix propriétaires sur des cartes à naissances non résolues restent en legacy.
- Commit : `feat(gameplay): extend close-gated dialogue coverage`
- Note de validation : [recensement complet, delta et exclusions](../../docs/event-entry-census.md#t2217--extension-bornée-et-reste-de-la-famille). Build réussi ; 293 tests synthétiques ciblés réussis, dont un différentiel par propriétaire. 15 des 20 propriétaires admissibles sont natifs ; restent cinq admissibles hors lot et dix correspondances exclues par le critère dynamique. Recette en jeu en attente ; compagnon conservé, T2.2 ouvert et T2.3 non commencé.

#### 🧪 T2.2.18 — Porter les cinq paires admissibles restantes de la famille

- Tuples exacts, carte `299`, calque `Entities` : `0/C:129 F:129`, `1/C:130 F:130`, `2/C:131 F:131`, `4/C:133 F:133`, `6/C:135 F:135`. Corps, flag et dialogue local reconfirmés dans l'export autorisé en lecture seule.
- Réutiliser le comportement et la fixture T2.2.16. Vérifier les deux slots par propriétaire, les mauvais records/octets et les dix correspondances exclues. Ne porter ni les records 3 et 5 ni aucune autre famille ; garder le compagnon.
- Commit : `feat(gameplay): complete eligible close-gated dialogue coverage`
- Note de validation : [bilan, recette et lot distinct proposé](../../docs/event-entry-census.md#t2218--bilan-de-la-famille). Build réussi ; 324 tests synthétiques ciblés réussis, dont les deux slots des dix propriétaires exclus. 20 propriétaires admissibles natifs, dix exclus toujours legacy ; 10 références sur 14 natives en 299. Recette en jeu en attente ; compagnon conservé, T2.2 ouvert et T2.3 non commencé.

#### 🧪 T2.2.19 — Porter les dialogues à pause d'un tick de la carte 299

- Tuples exacts : `299/Entities/3/C:132` et `F:132`, `299/Entities/5/C:134` et `F:134`. Contrat relu dans l'export autorisé en lecture seule : C cède un tick après avoir consommé le flag, sans changer la direction, puis reprend à l'ouverture.
- Validation : comparer C/F aux slots legacy à chaque reprise, y compris boîte occupée, fermeture, refus et voisins. Prouver les 14 références du dispatch connu sans retirer le compagnon ni modifier les 20 propriétaires de la variante avec orientation.
- Commit : `feat(gameplay): port deferred dialogue on map 299`
- Note de validation : [contrat relu, dispatch et recette](../../docs/event-entry-census.md#t2219--fermeture-du-dispatch-connu-de-la-carte-299). Build réussi ; 326 tests synthétiques ciblés réussis. Les 14 références recensées de la carte 299 correspondent aux gardes natives ; ni la recette en jeu ni l'indépendance du compagnon ne sont acquises. Export inchangé, T2.2 ouvert et T2.3 non commencé.

#### 🧪 T2.2.20 — Porter douze signaux temporaires F validés par T2.1

- Tuples exacts du calque `Entities` : `373/0/F:129`, `373/1/F:130`, `373/2/F:131` ; `374/0/F:129`, `374/1/F:130`, `374/2/F:131`, `374/3/F:132`, `374/4/F:133` ; `376/0/F:129`, `376/1/F:130`, `376/2/F:131`, `376/3/F:132`.
- Chaque F pose le bit temporaire d'index égal au record et termine. Son seul consommateur recensé est C du même propriétaire et du même octet local : attente du bit, pause d'un tick, effacement, verrou, orientation, animation du héros, dialogue local, attente de fermeture, libération, boucle. Ces C restent legacy ; les nœuds locaux du catalogue et l'absence de sites dynamiques non résolus sont vérifiés.
- Validation : générer et relire les douze corps via T2.1, puis comparer natif/legacy par tuple, dont refus, bit exact et reprises C. Garder les gardes précises, le compagnon et les ports précédents.
- Commit : `feat(gameplay): port verified temporary interaction signals`
- Note de validation : [mesure, preuve T2.1, différentiels et recette](../../docs/event-entry-census.md#t2220--signaux-temporaires-f-validés-par-t21). Les 12 corps ont été générés et relus ; 12 références F natives, 12 C legacy. Build réussi ; 350 tests ciblés passent avec les régressions 168, 299 et 389. Recette en jeu restante, export inchangé, compagnon conservé, T2.2 ouvert et T2.3 non commencé.

#### 🧪 T2.2.21 — Porter les douze consommateurs C des signaux F temporaires

- Tuples exacts du calque `Entities` : `373/0/C:129`, `373/1/C:130`, `373/2/C:131` ; `374/0/C:129`, `374/1/C:130`, `374/2/C:131`, `374/3/C:132`, `374/4/C:133` ; `376/0/C:129`, `376/1/C:130`, `376/2/C:131`, `376/3/C:132`. Les F de mêmes octets sont déjà natifs et restent inchangés.
- Graphe relu dans l'export autorisé en lecture seule pour chaque couple : attendre le bit temporaire du record, céder un tick, effacer le bit, verrouiller, orienter l'acteur, jouer l'animation de repos du héros, ouvrir le nœud local en mode 1, attendre la fermeture, libérer et revenir à l'attente. La reprise après la pause commence à l'effacement ; une boîte occupée bloque à l'ouverture et seule la fermeture autorise la libération. Nœuds, dans l'ordre des records : `0,1,2` en 373 ; `0,1,3,4,2` en 374 ; `0,1,2,3` en 376.
- Validation : comparer les paires C/F au legacy à chaque reprise, y compris refus, boîte occupée, verrou et revisite ; vérifier les gardes et compter les références couvertes. Garder le compagnon, les autres familles et l'export intacts.
- Commit : `feat(gameplay): port deferred temporary signal consumers`
- Note de validation : [reprises, dispatch, candidat 377 et recette](../../docs/event-entry-census.md#t2221--fermeture-du-dispatch-connu-sur-373-374-et-376). Build réussi ; 612 tests ciblés passent. Toutes les références recensées de 373 (6), 374 (10) et 376 (8) sélectionnent le natif. Recette en jeu en attente, export inchangé et compagnon conservé ; 377 non activée et T2.3 non commencé.

#### 🧪 T2.2.22 — Porter les paires restantes confirmées du dialogue à signal temporaire

- Tuples exacts du calque `Entities` :

  | Carte | Record / octets locaux C et F |
  | --- | --- |
  | 169 | `0/C:131 F:129` |
  | 170 | `3/C:131 F:132` |
  | 175 | `1/C:131 F:130` |
  | 183 | `3/C:135 F:132`, `13/C:136 F:136` |
  | 194 | `0/C:129 F:129`, `2/C:131 F:131` |
  | 195 | `0/C:129 F:129`, `1/C:130 F:130`, `2/C:131 F:131` |
  | 364 | `0/C:129 F:130` |
  | 375 | `0/C:129 F:129`, `2/C:131 F:131`, `3/C:132 F:132` |
  | 377 | `0/C:129 F:129`, `1/C:131 F:131`, `2/C:130 F:130` |

- Les 18 correspondances restantes ont été relues : graphe C de T2.2.21 et traduction F à écriture unique. Sur les 17 couples retenus, propriétaires chargés, nœuds locaux du catalogue et absence d’autre accès recensé au même bit ou de site dynamique non résolu sont confirmés. Exclure `194/Entities/1/C:130 F:130` : nœud local `M194_S002` absent des deux artefacts Yarn.
- Validation : réutiliser l’action F, l’automate C et les différentiels des deux lots précédents ; distinguer les octets C/F différents, les mauvais slots et les voisins restés legacy. Décompter le dispatch sans changer l’export, les formats, le moteur ou le compagnon.
- Commit : `feat(gameplay): port remaining verified temporary dialogue pairs`
- Note de validation : [preuves, exclusions, décompte et recette](../../docs/event-entry-census.md#t2222--audit-des-dix-huit-paires-restantes). Les 18 F ont été traduits et relus ; 17 paires sont activées, 194/1 reste legacy et 377 atteint 6/6 références natives. Build réussi ; 637 tests ciblés passent. Recette en jeu restante, export inchangé et compagnon conservé ; T2.3 non commencé.

#### ✅ T2.2.23 — Qualifier les sites dynamiques du dialogue à signal temporaire

- Recenser les 36 correspondances écartées en T2.2.22 par carte et type de site. Séparer les cibles directes des effets indirects ; ne pas déduire une indépendance d’un silence du recensement.
- Approfondir au plus trois cartes : 8 (naissance directe et placement relatif d’un voisin), 162 (naissances directes et propriétaires chargés voisins) et 372 (naissances sans cible directe parmi les deux candidats). Croiser les graphes des corps, les métadonnées de record et les effets du runtime, y compris le premier tick et la résolution des dialogues.
- Validation : lister les tuples qualifiés pour un futur lot et les blocages prouvés ou non levés ; utiliser les fixtures synthétiques de naissance et d’événements si nécessaire. Ne modifier ni dispatch ni export ; ne pas résoudre les références manquantes ou le nœud 194/1 dans ce lot.
- Commit : `docs(gameplay): qualify dynamic sites for temporary dialogue migration`
- Note de validation : [inventaire, trois cas et limites](../../docs/event-entry-census.md#t2223--qualification-des-naissances-de-la-famille). 36 couples, 259 sites et 31 cibles directes reconfirmés ; 162/4 et 162/13 sont admissibles statiquement pour un prochain lot, six autres couples examinés restent bloqués et 28 sont inventoriés sans qualification. Les deux F admissibles passent le traducteur et 172 tests synthétiques passent. Aucun port, changement de l’export ou recette en jeu ; 194/1 et les références non résolues restent inchangés, T2.3 non commencé.

#### 🧪 T2.2.24 — Porter les deux paires qualifiées de la carte 162

- Seuls tuples du calque `Entities` : `162/4/C:131 F:130` (bit temporaire 3, `M162_S002`) et `162/13/C:135 F:134` (bit temporaire 13, `M162_S007`).
- Relecture des 23 entrées : `MapEvents/1/B:130` ne crée que 0, 1 et 2 ; aucun autre chemin dans les corps retenus, accès recensé à leurs bits ou réaffectation de leurs slots. Nœuds Yarn et graphe T2.2.21 reconfirmés ; les deux F ont été traduits et relus.
- Validation : garder l’action F, l’automate C et les gardes exactes ; exercer naissance des voisins par B, boîte occupée, reprise locale et non-capture en différentiel. Les autres cas bloqués ou non qualifiés restent legacy.
- Commit : `feat(gameplay): port two qualified map 162 dialogue pairs`
- Note de validation : [preuves, différentiel avec naissances et recette](../../docs/event-entry-census.md#t2224--deux-paires-natives-sur-la-carte-162). Les deux F ont passé le vrai traducteur ; build réussi et 647 tests ciblés passent. 4 références sur 23 passent au natif ; les six cas bloqués et les 28 non qualifiés restent legacy. Recette en jeu restante, export inchangé, compagnon conservé et T2.3 non commencé.

#### ✅ T2.2.25 — Qualifier les huit couples des cartes 135 et 176

- Périmètre : `135/Entities/1/C:130 F:129`, `2/C:131 F:129`, `3/C:132 F:129`, `4/C:133 F:129`, `5/C:132 F:129`, `6/C:133 F:129`, `28/C:139 F:135` ; `176/Entities/13/C:131 F:133`.
- Croiser le recensement, les graphes locaux, les nœuds et les traces versionnées. Suivre les producteurs de naissances, réarmements, contextes, effets sur les acteurs et sur les flags ; expliciter l’incidence possible de `135/Entities/7/C:128` sans la corriger.
- Validation : documenter chaque tuple et le prochain lot justifié avec preuves ou obstacles, sans activer de port ni toucher à 10, 331, au runtime ou à l’export.
- Commit : `docs(gameplay): qualify map 135 and 176 dialogue owners`
- Résultat : [rapport de qualification](../../docs/event-entry-census.md#t2225--qualification-des-cartes-135-et-176) validé avec le recensement ciblé, les graphes de l’export, les sources du runtime, les nœuds Yarn, les preuves versionnées A13/A15/A17 et 171 tests synthétiques. Seuls 135/28 et 176/13 sont admissibles au prochain lot ; les six couples à T1 restent en legacy, dont 135/2 sans naissance établie. Aucun port et aucune recette en jeu revendiquée.

#### 🧪 T2.2.26 — Porter les deux couples qualifiés des cartes 135 et 176

- Périmètre : `135/Entities/28/C:139 F:135` (T3, `M135_S127`) et `176/Entities/13/C:131 F:133` (T13, `M176_S010`), exclusivement.
- Validation : reconfirmer les tuples dans l’export autorisé en lecture seule et traduire les deux F avec la CLI. Comparer naissance, réarmement borné, contention et reprise au legacy ; prouver les refus, dont les six couples à T1 et le F de 135/7.
- Ne pas modifier les producteurs B, `135/7/C:128`, le moteur, la sauvegarde, l’export ou le compagnon. Ne pas entamer 10, 331 ou T2.3.
- Commit : `feat(gameplay): port two qualified map 135 and 176 dialogue pairs`
- Résultat : deux F traduits par la CLI et deux paires natives, sans autre port. Build solution et 755 tests ciblés réussis ; [différentiels et recette manuelle restante](../../docs/event-entry-census.md#t2226--deux-paires-natives-sur-les-cartes-135-et-176).

#### ✅ T2.2.27 — Qualifier les vingt couples dynamiques des cartes 10 et 331

- Périmètre : les records 24–31, 111 et 113 de chaque carte, recensés en T2.2.23. Vérifier les deux cartes séparément, en lecture seule.
- Validation : rapprocher les comptes du recensement ; documenter par tuple les producteurs, le cycle et les contextes, le signal partagé, le nœud, la contention et les limites des traces. Proposer une autre famille de port bornée si la séparation reste non prouvée.
- Aucun port, correction de référence, changement du runtime, du compagnon ou de l’export ; aucun début de T2.3.
- Commit : `docs(gameplay): qualify dynamic dialogue pairs on maps 10 and 331`
- Résultat : [rapport vérifié](../../docs/event-entry-census.md#t2227--qualification-des-cartes-10-et-331), 200 références locales et 105 sites de naissance par carte. Les vingt couples restent en legacy (T0 partagé et, pour 28, destruction conditionnelle). Quatre paires statiques de 187/188 ouvrent un nouveau lot à scrutation temporisée ; les quatre F passent la CLI. 188 tests synthétiques réussis ; aucune recette en jeu ni port.

#### 🧪 T2.2.28 — Porter quatre paires à scrutation temporisée sur 187 et 188

- Périmètre : `187/Entities/0/C:129 F:129` (T0, `M187_S000`), `188/Entities/1/C:130 F:130` (T1, `M188_S003`), `188/Entities/2/C:132 F:131` (T3, `M188_S005`) et `188/Entities/3/C:131 F:132` (T2, `M188_S007`).
- Validation : reconfirmer graphes et nœuds sur l’export autorisé en lecture seule ; traduire les quatre F avec la CLI. Comparer les deux slots au legacy aux bornes du délai, avec boîte occupée, à la reprise et lors d’une revisite ; vérifier que 187/1, 187/3 et 188/0 restent interprétés.
- Ne pas modifier les 32 couples dynamiques, le moteur legacy, la sauvegarde, le compagnon ou l’export ; aucun début de T2.3.
- Commit : `feat(gameplay): port four timed polling dialogue pairs`
- Résultat : quatre F confirmés par la CLI, build solution et 532 tests ciblés réussis ; [port, limites du test élargi et recette en jeu restante](../../docs/event-entry-census.md#t2228--quatre-paires-à-scrutation-temporisée-sur-187-et-188).

#### ✅ T2.2.29 — Valider les ports avec des contrôles ciblés sur export

- Préconditions : base `e4dec744` ; export autorisé `D:\development\repo\alundra-casaengine-project-converter\alundra-project` en lecture seule. Aucun lien, copie, lancement du jeu ou de l’éditeur, ni accès à une image disque.
- Vérifier d’abord les réglages existants ; sélectionner uniquement des tests pertinents dont les appels ne peuvent pas écrire dans l’export. Si nécessaire, ajouter un chemin explicite au seul harnais concerné en conservant le repli historique.
- Distinguer contrôles sur export, synthétique, échecs et recette visuelle ; documenter les suites non exercées. Aucun port, changement runtime ou début de T2.3.
- Résultat : build, 422 tests sans export, six cas de dialogue sur export et quatre recensements réussis ; [option, limites et reproduction](../../docs/event-entry-census.md#t2229--validation-ciblée-sur-export). Les recettes en jeu restent 🧪.
- Commit : `test(gameplay): validate dialogue ports against a configured export`

#### ✅ T2.2.30 — Comparer le legacy et le natif avec les dialogues exportés

- Préconditions : base `24fde583` ; `ALUNDRA_DIALOGUE_TEST_EXPORT` désigne le projet déjà autorisé en lecture seule. Aucun asset copié, jeu ou éditeur lancé.
- Comparer les deux choix du marin 12 et, si la fixture existante le permet, un dialogue court de 168 ou 299. Jouer les mêmes stimuli en mémoire et vérifier les nœuds, les effets, la reprise et l’absence de trace bytecode native.
- Recenser un prochain lot groupé sans le porter. Aucun changement du runtime, du moteur ou de l’export ; aucun début de T2.3.
- Résultat : build, 422 tests sans export et neuf cas en lecture seule réussis, dont OUI/NON pour 389 et le dialogue court de 168 en natif et legacy. [Preuves, recette visuelle restante et lot groupé 198/205](../../docs/event-entry-census.md#t2230--différentiels-natif-et-legacy-sur-export).
- Commit : `test(gameplay): compare native and legacy dialogues on export`

#### 🧪 T2.2.31 — Porter les treize ouvertures locales immédiates de 198 et 205

- Périmètre exact : `198/Entities/0–5/F:129–134` et `205/Entities/0–6/F:129–135`, dans l’ordre des records ; aucun autre slot. Reconfirmer le graphe, les propriétaires et les nœuds de T2.2.30 sur l’export autorisé en lecture seule.
- Comparer chaque tuple au legacy : orientation avant ouverture, mode 1, refus sans reprise de C, nouvelle prise F, absence de présentateur et refus des alias. Exercer l’export via le harnais de dialogue si possible.
- Aucun changement moteur, sauvegarde, compagnon, export ni début de T2.3.
- Commit : `feat(gameplay): port thirteen immediate local dialogues`
- Résultat : build, 448 tests sans export et 22 sur export réussis ; [preuves des 13 ports et recette en jeu restante](../../docs/event-entry-census.md#t2231--treize-ouvertures-locales-immédiates-sur-198-et-205).

#### 🧪 T2.2.32 — Grouper les ouvertures locales immédiates F du corpus

- Préconditions : base `5c45943e` ; export déjà autorisé en lecture seule et harnais de T2.2.31. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Périmètre exact inscrit avant activation : couche `Entities`, slot F uniquement. Chaque triplet est `(record, octet F, suffixe du nœud local)`.

| Carte | Triplets retenus |
| --- | --- |
| 203 | `(0,129,2)` |
| 204 | `(0,129,0)`, `(1,130,1)` |
| 208 | `(0,129,0)`, `(1,130,1)`, `(2,131,2)` |
| 209 | `(0,129,0)`, `(1,130,2)`, `(2,131,1)` |
| 216 | `(0,129,0)`, `(1,130,2)`, `(2,131,3)` |
| 218 | `(0,129,0)`, `(1,130,1)` |
| 222 | `(0,129,0)`, `(1,130,1)`, `(2,131,2)`, `(3,132,3)` |
| 223 | `(0,129,0)`, `(1,130,1)`, `(2,131,3)`, `(3,132,2)` |
| 244 | `(0,129,0)`, `(1,130,1)`, `(2,131,2)` |
| 250 | `(0,129,0)` |
| 264 | `(0,129,2)`, `(1,130,4)`, `(2,131,3)` |
| 268 | `(0,129,0)` |

- Comparer chaque nouveau tuple au legacy sur export et sur fixture pour le refus et la nouvelle interaction. Aucun changement moteur, compagnon, export ni début de T2.3.
- Résultat : 104 correspondances (dont 13 déjà portées), 64 nouvelles admissibles, 30 portées et 27 exclues. Build réussi, 489 tests sans export et 52 sur export. [Qualification, résultats et recette en jeu restante](../../docs/event-entry-census.md#t2232--trente-ouvertures-locales-immédiates-sur-douze-cartes).
- Commit : `feat(gameplay): port thirty immediate local dialogues`

#### 🧪 T2.2.33 — Fermer les ouvertures locales immédiates F admissibles

- Préconditions : base `da5e2935` ; export déjà autorisé en lecture seule et harnais de T2.2.32. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Périmètre reconfirmé avant activation : couche `Entities`, slot F uniquement. Chaque triplet donne `(record, octet F, suffixe du nœud local)`. Maintenir les 27 exclusions et les variantes voisines.

| Carte | Triplets retenus |
| --- | --- |
| 200 | `(3,132,4)`, `(4,133,5)` |
| 201 | `(0,129,0)`, `(1,130,1)` |
| 207 | `(2,131,2)`, `(3,132,3)` |
| 210 | `(0,129,2)`, `(2,131,3)` |
| 211 | `(2,131,2)` |
| 215 | `(4,133,4)` |
| 219 | `(0,129,0)`, `(1,130,1)`, `(2,131,2)`, `(3,132,3)` |
| 224 | `(0,129,2)`, `(2,131,3)`, `(3,132,5)` |
| 225 | `(0,129,0)` |
| 232 | `(2,131,2)`, `(3,132,3)` |
| 233 | `(0,129,0)`, `(1,130,1)` |
| 235 | `(0,129,2)`, `(2,131,3)`, `(3,132,5)` |
| 236 | `(0,129,0)` |
| 245 | `(2,131,2)`, `(3,132,3)` |
| 246 | `(2,131,3)` |
| 262 | `(0,129,0)`, `(1,130,1)` |
| 263 | `(2,131,5)`, `(3,132,4)` |
| 273 | `(0,129,0)` |

- Comparer chaque nouveau tuple au legacy sur fixture et sur export. Proposer un prochain groupe prouvé sans l’activer. Aucun changement moteur, format, compagnon, export ni début de T2.3.
- Résultat : 77/77 admissibles natifs et 27 exclusions conservées ; build réussi, 523 tests sans export et 116 sur export. [Bilan, recette restante et proposition mode 0](../../docs/event-entry-census.md#t2233--fin-des-ouvertures-locales-immédiates-f-admissibles).
- Commit : `feat(gameplay): finish the qualified immediate local dialogues`

#### 🧪 T2.2.34 — Porter les dix ouvertures immédiates F en mode 0

- Préconditions : base `2e5edc3e`, export déjà autorisé en lecture seule et groupe proposé en T2.2.33. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Périmètre reconfirmé avant activation : couche `Entities`, slot F uniquement. Chaque triplet donne `(record, octet F, suffixe du nœud local)`. Maintenir les 15 exclusions et les autres familles.

| Carte | Triplets retenus |
| --- | --- |
| 171 | `(0,129,1)`, `(1,130,2)` |
| 173 | `(0,129,1)`, `(1,130,2)`, `(2,131,3)` |
| 174 | `(0,129,1)` |
| 175 | `(0,129,1)` |
| 228 | `(1,130,2)` |
| 239 | `(0,129,0)` |
| 243 | `(2,131,2)` |

- Comparer les bits de contrôle, le refus et la nouvelle interaction au legacy sur fixture et sur export.
- Aucun changement moteur, sauvegarde, format, compagnon ou export ni début de T2.3. Proposer le prochain groupe sans l’activer.
- Résultat : 10/10 admissibles natifs, 15 non qualifiés non capturés ; build réussi, 537 tests sans export et 140 sur export. [Preuves, recette et proposition sans orientation](../../docs/event-entry-census.md#t2234--dix-ouvertures-immédiates-f-en-mode-0).
- Commit : `feat(gameplay): port ten immediate menu dialogues`

#### 🧪 T2.2.35 — Porter les trois ouvertures F immédiates sans orientation

- Préconditions : base `067cdf57`, export déjà autorisé en lecture seule et groupe proposé en T2.2.34. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Périmètre reconfirmé avant activation : `202/Entities/4/F:131 → M202_S004`, `225/Entities/1/F:130 → M225_S001`, `262/Entities/2/F:131 → M262_S002`. Le record 2 de 202 partage F:131 mais possède un autre slot : il reste exclu.
- Vérifier la direction inchangée, `MessageBox`, le refus sans continuation et la couverture de 225, sans retrait du compagnon. Le refus à la première instruction conserve le marqueur d'attente partagé ; une ouverture acceptée le consomme.
- Conserver les neuf exclusions et les variantes voisines. Comparer les chemins natif et legacy sur fixture et export. Proposer un prochain groupe avec rendement mesuré sans l’activer.
- Aucun changement moteur, sauvegarde, format, compagnon ou export ni début de T2.3.
- Résultat : trois admissibles portés et neuf exclus interprétés, 225 à 2/2 ; build réussi, 543 tests sans export et 150 sur export. [Preuves, recette et proposition partagée mode 0](../../docs/event-entry-census.md#t2235--trois-ouvertures-locales-immédiates-f-sans-orientation).
- Commit : `feat(gameplay): port three immediate dialogues without facing`

#### 🧪 T2.2.36 — Porter neuf ouvertures F immédiates vers le nœud partagé

- Préconditions : base `b7a28b92`, worktree `yarn-csharp-gameplay`, export déjà autorisé en lecture seule et groupe proposé en T2.2.35. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Périmètre reconfirmé (`carte/Entities/record/F:octet`) : `170/Entities/0/F:133`, `177/Entities/2/F:130`, `184/Entities/2/F:130`, `187/Entities/3/F:131`, `194/Entities/4/F:132`, `206/Entities/3/F:131`, `213/Entities/3/F:131`, `227/Entities/3/F:131`, `238/Entities/3/F:131`. Tous ouvrent `Shared_S009` en mode 0 sans orientation ; 47 autres références graphiques restent exclues.
- Reconfirmer et inscrire les tuples avant activation. Vérifier la résolution de l’asset partagé, le mode 0 sans orientation, la préservation du marqueur au refus et l’exécution sans présentateur.
- Comparer les neuf tuples au legacy sur export en lecture seule. Garder les 47 autres références hors sélection et préserver le livre de sauvegarde et l’exclusion de 194/1. Aucun changement moteur, sauvegarde, compagnon, export ni début de T2.3.
- Proposer un prochain groupe mesuré sans l’activer.
- Résultat : neuf admissibles portés, 47 exclus toujours interprétés ; livre de sauvegarde et `194/1` inchangés. Build réussi, 572 tests sans export et 206 sur export. [Preuves, recette manuelle restante et quatre F avec initialisation A proposés](../../docs/event-entry-census.md#t2236--neuf-ouvertures-f-immédiates-vers-le-nœud-partagé).
- Commit : `feat(gameplay): port nine shared immediate menu dialogues`

#### 🧪 T2.2.37 — Porter quatre F partagés avec initialisation A interprétée

- Préconditions : base `3f525a8a`, worktree `yarn-csharp-gameplay` et export autorisé en lecture seule. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Reconfirmer le corps, le propriétaire, le nœud `Shared_S002` et l’absence de sites dynamiques ; inscrire les tuples avant activation.
- Périmètre reconfirmé : `267/Entities/2` (`A:129`, `F:130`), `276/Entities/3` (`A:129`, `F:131`), `283/Entities/2` (`A:129`, `F:130`) et `294/Entities/1` (`A:130`, `F:130`). Seuls ces quatre F sont activés ; les A fixent toujours l’animation 2 en legacy.
- Laisser A et son animation 2 au legacy ; comparer le chargement, l’interaction, la fermeture, le refus et la revisite au legacy. Ne porter que les F prouvés.
- Recompter la famille, conserver les exclusions et proposer le prochain groupe sans l’activer. Aucun changement moteur, sauvegarde, compagnon ou export ni début de T2.3.
- Résultat : 13 natifs sur 56 (contre neuf), 43 exclus interprétés. Build réussi, 610 tests sans export et 206 sur export. [Preuves, recette manuelle et prochain groupe local mode 1](../../docs/event-entry-census.md#t2237--quatre-f-partagés-avec-initialisation-a-interprétée).
- Commit : `feat(gameplay): port four shared menus after legacy load`

#### 🧪 T2.2.38 — Porter quatre F locaux avec initialisation A interprétée

- Préconditions : base `48dc5377`, worktree `yarn-csharp-gameplay` et export autorisé en lecture seule. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Reconfirmer et inscrire les tuples avant activation. Vérifier séparément le corps, le propriétaire et les nœuds locaux, ainsi que l’absence de sites dynamiques accessibles.
- Périmètre reconfirmé : `210/Entities/1/F:130`, `224/Entities/1/F:130`, `235/Entities/1/F:130` et `246/Entities/1/F:130`, chacun vers `M{carte}_S004` en mode 1 sans orientation. Les quatre `A:130` restent interprétés ; `202/Entities/2/F:131` et les quatre autres exclus restent legacy.
- Laisser A et son animation 13 au legacy, même lorsque son octet est identique à F. Comparer les quatre F au legacy après chargement et revisite ; conserver les exclusions.
- Recompter la famille et qualifier la suite sans activation. Aucun changement moteur, sauvegarde, compagnon ou export ni début de T2.3.
- Résultat : sept natifs sur douze (contre trois), cinq exclus interprétés. Build réussi, 614 tests sans export et 206 sur export. [Preuves, recette manuelle et lot 202 distinct proposé](../../docs/event-entry-census.md#t2238--quatre-f-locaux-avec-initialisation-a-interprétée).
- Commit : `feat(gameplay): port four local messages after legacy load`

#### 🧪 T2.2.39 — Porter le F du record 2 de la carte 202

- Préconditions : base `f2938229`, worktree `yarn-csharp-gameplay` et export autorisé en lecture seule. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Reconfirmer le propriétaire, le corps et le nœud, puis inscrire le tuple. Ne porter F qu'après un différentiel avec les records 2 et 4 présents ensemble au chargement et à la revisite.
- Périmètre reconfirmé : `202/Entities/2/F:131 → M202_S004`, mode 1 immédiat sans orientation. `A:129` reste legacy ; `202/Entities/4/F:131` partage le même corps et reste natif sans changement.
- Laisser A:129 au legacy : décalage vertical, animation 13, désactivation de la gravité puis fin, dans cet ordre. Préserver le F du record 4 déjà natif et les quatre exclusions.
- Recompter la famille et qualifier la suite sans activation. Aucun changement moteur, sauvegarde, compagnon ou export ni début de T2.3.
- Résultat : huit natifs sur douze, quatre exclus interprétés. Différentiel à deux locuteurs réussi avant et après activation ; build réussi, 615 tests sans export et 207 sur export. [Preuves, recette manuelle et périmètre de qualification 199/231](../../docs/event-entry-census.md#t2239--f-du-record-2-de-la-carte-202).
- Commit : `feat(gameplay): port the second map 202 dialogue owner`

#### 🧪 T2.2.40 — Qualifier les voisins des deux menus partagés de 199 et 231

- Préconditions : base `21008014`, worktree `yarn-csharp-gameplay` et export autorisé en lecture seule. Aucun lancement du jeu ou de l’éditeur, aucune copie d’asset ni publication de rapport brut.
- Périmètre : `199/Entities/2/A,C,F:230`, relais `199/MapEvents/2/B:131` et candidat `199/Entities/4/F:131` ; `231/Entities/3/A,C,F:131`, relais `231/MapEvents/3/B:132` et candidat `231/Entities/4/F:132`.
- Rejouer avec l’interpréteur les branches de chargement, l’attente C, la prise F et le relais B dans l’ordre des passes, puis vérifier les candidats avec et sans cette séquence, et à la revisite. Distinguer preuve de harnais, limites et recette en jeu.
- Tests et documents seulement ; aucune activation ni modification moteur, sauvegarde, compagnon ou export. Aucun début de T2.3.
- Résultat : build réussi, 615 tests sans export et 217 sur export. A/C/F et B prouvés dans le harnais avec portes C et prise pilotées ; les deux candidats restent non qualifiés. [Limites et prérequis de qualification intégrée](../../docs/event-entry-census.md#t2240--qualification-des-voisins-et-relais-de-199-et-231).
- Commit : `test(gameplay): qualify legacy pickup relays beside shared menus`

#### 🧪 T2.2.41 — Rejouer les producteurs réels des portes de mouvement de 199 et 231

- Préconditions : base `22df85c7`, worktree `yarn-csharp-gameplay` et export autorisé en lecture seule. Pas de lancement du jeu ou de l’éditeur, de copie d’asset ni de publication de rapport brut.
- Périmètre : `199/MapEvents/1/B` et `199/Entities/0/C`, `231/MapEvents/2/B` et `231/Entities/0/C`, avec leurs voisins, locuteurs et relais de T2.2.40.
- Rejouer la vraie cadence B puis C avant et après le relais et à la revisite, sans écrire les portes à la place du bytecode. Vérifier la contribution du vrai sélecteur du héros si le harnais peut l’exercer sans modification de production ; distinguer contact injecté et accessibilité.
- Tests et documents seulement ; aucun port ni changement moteur, compagnon, sauvegarde ou export. Aucun début de T2.3.
- Validation : build solution, 623 tests sans export et 219 sur export autorisé. Les deux replays confirment les écritures et effacements B/C, le placement, le vrai contact et la sélection du locuteur 4 avant/après relais et à la revisite, sans prise sous verrou. Le héros est placé entre les étapes ; la route continue et la recette en jeu restent à vérifier.
- [Bilan et prochaine qualification bornée](../../docs/event-entry-census.md#t2241--producteurs-et-sélection-du-héros-en-199-et-231) : différentiel des seuls F des locuteurs 4, non démarré.

#### 🧪 T2.2.42 — Comparer les deux F de `Shared_S009` en 199 et 231 sans les activer

- Périmètre : `199/Entities/4/F:131` et `231/Entities/4/F:132` uniquement, nœud partagé `Shared_S009`, mode 0 sans rotation ; départ `b2e961b2`, export autorisé en lecture seule.
- Comparer les chemins natif et legacy réels avec la sélection du héros et les producteurs, voisins et relais inchangés. Distinguer refus isolé de l'ouverture et absence de prise sous verrou ; comparer aussi l'ouverture, la fermeture et la revisite.
- Aucun changement de sélection livré ni nouveau crochet de production ; distinguer la preuve persistante du montage temporaire, s'il est nécessaire. Aucun changement export, moteur, compagnon ou sauvegarde ; aucun début de T2.3.
- Validation : 12 cas legacy et 12 cas natifs avec sélection temporaire ; les quatre empreintes normalisées concordent. Sélecteur rétabli, build solution réussi, 623 tests sans export et 219 sur export en lecture seule. [Procédure et limites](../../docs/event-entry-census.md#t2242--différentiel-natiflegacy-des-deux-shared_s009) : le port des seuls F est proposé séparément, la recette en jeu reste à faire.

#### 🧪 T2.2.43 — Porter les deux menus `Shared_S009` des records 4

- Activer uniquement `199/Entities/4/F:131` et `231/Entities/4/F:132` avec le sélecteur existant, mode 0 sans rotation ; départ `b3d83a50`.
- Comparer durablement le dispatch par défaut au runner avec la famille désactivée. Conserver les preuves du bon contact, de la non-prise sous verrou, du refus isolé et de la nouvelle prise, du relais et de la revisite.
- Recompter les 56 entrées de la famille et vérifier les exclusions sur export en lecture seule. Pas de nouveau crochet de production, de changement moteur, sauvegarde, compagnon ou export, ni de début de T2.3.
- Validation : 15 natifs sur 56, 41 exclus vérifiés ; build, 623 tests sans export et 217 sur export réussis. [Différentiel permanent et prochaine qualification](../../docs/event-entry-census.md#t2243--deux-f-natifs-pour-les-locuteurs-de-199-et-231) : naissances en 220 et 242 à qualifier, sans activation ; recette en jeu en attente.

#### 🧪 T2.2.44 — Qualifier les naissances voisines des menus de 220 et 242

- Tests et documents seulement, départ `5f4a52db`. Reconfirmer sur export en lecture seule les racines, les vrais producteurs B et les records engendrés à côté des locuteurs `220/Entities/5/F:133` et `242/Entities/4/F:131`.
- Rejouer les préconditions B, la naissance et la revisite avec vraie scène, physique et sélecteur. Distinguer les prises du locuteur et du nouveau venu, les états injectés et les états inaccessibles.
- Aucun port ni changement production, moteur, compagnon, sauvegarde ou export. Aucun début de T2.3.
- Validation : build solution et 221 tests sur export en lecture seule. [Preuves et limites](../../docs/event-entry-census.md#t2244--naissances-voisines-en-220-et-242-sans-activation) : 220 rejoué jusqu'à la demande de départ et au contact sur revisite reconstruite (précondition de 221 fournie) ; 242 rejoué jusqu'à la marche de sortie sous verrou, sans preuve de la fin de séquence ni de la prise suivante. Recette en jeu en attente ; seul 220 justifie un différentiel isolé, sans activation.

#### 🧪 T2.2.45 — Comparer les dispatchs du menu du record 5 de 220

- Départ `439e7ac9`. Rejouer le même parcours avec le vrai dispatch legacy puis le vrai dispatch natif de `220/Entities/5/F:133` (activation temporaire, `Shared_S009` mode 0 sans rotation).
- Vérifier la disparition du seul F cible ; comparer les traces restantes et les observations de contact, dialogue, naissance, relais et revisite reconstruite. Distinguer le flag d'entrée fourni et la demande de départ de la progression continue.
- Retirer l'activation avant le commit tests/docs. Aucun changement de production, moteur, compagnon, sauvegarde ou export ; 242 inchangée, pas de T2.3.
- Validation : quatre cas réussis dans chaque build, deux empreintes concordantes hors `F:133`, témoin natif négatif sans activation. Après retrait : build solution et 221 tests ciblés réussis. [Procédure et limites](../../docs/event-entry-census.md#t2245--différentiel-natiflegacy-du-menu-de-220) : seul le port de `220/Entities/5/F:133` est proposé séparément ; recette en jeu en attente.

#### 🧪 T2.2.46 — Porter le menu du record 5 de 220

- Départ `149651bf`. Activer seulement `220/Entities/5/F:133` pour `Shared_S009` en mode 0 sans rotation ; garder 242, les B/C et les F voisins interprétés.
- Comparer les deux visites dans le même build, dispatch par défaut contre famille désactivée par le mécanisme de test existant. Vérifier les quatre prises, la naissance, le F automatique, le relais et les demandes de départ. Recompter la famille sur export en lecture seule.
- Aucun changement moteur, compagnon, sauvegarde ou export ; pas de T2.3 ni de push. Recette en jeu en attente.
- Validation : 16 natifs sur 56, 40 exclusions exactes ; build et 231 tests ciblés réussis. [Différentiel permanent et limites](../../docs/event-entry-census.md#t2246--seul-le-f-du-record-5-de-220-devient-natif). Seule la qualification de `163/Entities/9/F:135` est proposée, sans port, en s'appuyant sur le producteur rejoué par A8 ; 242 reste en attente de preuve après la marche sous verrou.

#### 🧪 T2.2.47 — Qualifier le coffre du record 9 de 163

- Départ `8c71b35f`. Tests et documents seulement : vérifier `Shared_S009`, le prefab du coffre, les 18 racines et la naissance unique de Jess par `MapEvents/0/B:129 +7`.
- Étendre A8 avec une tentative sous verrou, la prise physique du coffre après la pose réelle de `G0`, et une revisite reconstruite avec ce flag observé. Distinguer les repositionnements du trajet continu et du jeu.
- Aucun port ni changement de production, moteur, compagnon, sauvegarde ou export. 242 reste en attente ; pas de T2.3 ni de push.
- Validation : 18 racines résolues, naissance unique de Jess et cycle du coffre vérifiés par A8 avant/après la pose de `G0` et à la revisite reconstruite (prise seulement après déverrouillage). Build et 232 tests ciblés réussis. [Preuves et limites](../../docs/event-entry-census.md#t2247--coffre-du-record-9-de-163-sans-activation) : seul un différentiel isolé du `F:135` est proposé ; recette en jeu en attente.

#### 🧪 T2.2.48 — Comparer les dispatchs du coffre de 163

- Départ `460682b3`. Rejouer A8 sur export en lecture seule avec le vrai dispatch legacy puis le vrai dispatch natif de `163/Entities/9/F:135`, activé temporairement (`Shared_S009`, mode 0 sans rotation).
- Vérifier la disparition du seul F cible lors des deux prises physiques et comparer toutes les autres traces ainsi que les observations du réveil et de la revisite reconstruite. Ne pas injecter de contact sous verrou.
- Retirer l'activation avant le commit tests/docs. Aucun changement de production, moteur, compagnon, sauvegarde ou export ; 242 inchangée, pas de T2.3.
- Validation : A8 réussi dans les deux builds, empreintes égales hors `F:135`, témoin natif négatif sans activation. Après retrait : build solution et 232 tests ciblés réussis. [Procédure et limites](../../docs/event-entry-census.md#t2248--différentiel-natiflegacy-du-coffre-de-163) : seul le port de `163/Entities/9/F:135` est proposé séparément ; recette en jeu en attente.

#### 🧪 T2.2.49 — Porter le menu du coffre du record 9 de 163

- Départ `f0f52164`. Activer seulement `163/Entities/9/F:135` pour `Shared_S009` en mode 0 sans rotation ; garder Jess, les autres slots et 242 inchangés.
- Rejouer A8 et la revisite reconstruite dans le même build, dispatch par défaut contre famille désactivée par le harnais existant. Comparer les observations et les traces hors du seul F cible ; recompter la famille sur export en lecture seule.
- Aucun changement moteur, compagnon, sauvegarde ou export ; pas de T2.3 ni de push. Recette en jeu en attente.
- Validation : build solution et 233 tests ciblés réussis ; 17 natifs sur 56 et 39 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2249--seul-le-f-du-coffre-de-163-devient-natif). Aucun port suivant proposé : sur 242, il manque notamment la fin de la marche sous verrou à `B +86`, la reprise du contrôle et la prise physique du record 4.

#### 🧪 T2.2.50 — Qualifier le menu partagé du record 3 de 290

- Départ `97ea6fc1`. Relever les racines, le seul site de naissance et le propriétaire de `290/Entities/3/F:132` sur export autorisé en lecture seule.
- Rejouer le producteur et la sélection physique si le harnais le permet ; distinguer les préconditions fournies, la revisite et la recette en jeu. Aucun port ; 242 reste en attente.
- Validation : build solution et 241 tests ciblés réussis. [Preuves et limites](../../docs/event-entry-census.md#t2250--qualification-du-coffre-de-290-sans-activation) : quatre racines résolues, naissance unique de Meia, séquence jusqu'à `G115` et reprise de contrôle, trois prises du même coffre. Seul un différentiel de ce F est proposé ; recette en jeu en attente.

#### 🧪 T2.2.51 — Comparer les dispatchs du coffre de 290 sans activation livrée

- Départ `395787a8`. Comparer les trois prises réelles avec puis sans activation temporaire du seul `290/Entities/3/F:132` (`Shared_S002`, mode 0 sans rotation).
- Vérifier la trace restante, dont `A:132`, et les observations de la scène, de la prise sous verrou et de la revisite ; essayer la réponse alternative au pad sans changer le scénario exporté.
- Retirer l'activation avant le commit. Aucun port ni changement de 242 ; recette en jeu en attente.
- Validation : build solution et 242 tests ciblés réussis après retrait. [Résultat et procédure](../../docs/event-entry-census.md#t2251--différentiel-natiflegacy-du-coffre-de-290) : quatre empreintes égales hors du seul F, acceptation directe et refus puis acceptation au pad ; `A:132` interprété dans les deux builds. Seul le port de ce F est proposé séparément.

#### 🧪 T2.2.52 — Porter le menu du coffre du record 3 de 290

- Départ `1d93cd96`. Activer seulement `290/Entities/3/F:132` pour `Shared_S002` en mode 0 sans rotation ; garder `A:132`, les autres emplacements et 242 inchangés.
- Rejouer les deux parcours avec le vrai dispatch par défaut et la famille désactivée par le harnais dans le même build. Comparer les visites hors du seul F cible ; recompter la famille sur export en lecture seule.
- Aucun changement moteur, compagnon, sauvegarde ou export ; pas de T2.3 ni de push. Recette en jeu en attente.
- Validation : build solution et 242 tests ciblés réussis ; 18 natifs sur 56 et 38 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2252--seul-le-f-du-coffre-de-290-devient-natif). Aucun port suivant proposé : le relais par explosion et les prises physiques restent à prouver sur les autres cartes à naissance unique, et 242 reste en attente après la marche sous verrou.

#### ✅ T2.2.53 — Raccorder les bancs de bombe et de repos à l'export explicite

- Départ `fa60942d`. Reproduire le défaut de résolution du worktree, puis réutiliser l'override des tests de dialogue uniquement dans le banc de la carte 10 et le scénario de repos incluant la carte 4 et son témoin positif.
- Conserver la recherche par défaut et le diagnostic d'un override invalide ; relancer les bancs et documenter la première divergence éventuelle sans modifier leurs assertions.
- Aucun port ni qualification de la carte 4 ; 242 reste inchangée.
- Validation : build solution, 26 cas des bancs et 42 régressions réussis ; diagnostic historique confirmé sans override et refus explicite des chemins invalides. [Procédure et étape mesurable](../../docs/event-entry-census.md#t2253--export-explicite-pour-les-bancs-de-bombe-et-de-repos).

#### 🧪 T2.2.54 — Qualifier le relais et le panneau de la carte 4

- Départ `1ef887b2`. Vérifier le census, les propriétaires et le nœud `Shared_S071` de `4/Entities/19/F:129` sur export autorisé en lecture seule.
- Rejouer au pad le lancer du jeu pour mesurer le relais `C:145` et le cycle du record 18, puis la prise physique du panneau avant, après et à la revisite, avec témoin sans déclenchement si le harnais le permet.
- Documenter les états fournis et les limites sans modifier les assertions d'autres bancs ni la production. Aucun port ; 242 reste inchangée.
- Validation : build solution et 400 tests ciblés réussis. Dix racines et un site dynamique ; lancer, détection, naissance et retombée du record 18 confirmés au pad, trois prises du panneau record 19 et témoin sans naissance. [Procédure et limites](../../docs/event-entry-census.md#t2254--relais-de-bombe-et-sélection-du-panneau-de-la-carte-4). Recette en jeu en attente. Seul un différentiel temporaire du F:129 est proposé.

#### 🧪 T2.2.55 — Comparer les dispatchs du panneau de la carte 4 sans activation livrée

- Départ `df61527d`. Comparer les deux builds du vrai dispatch pour `4/Entities/19/F:129`, opérande partagé `0x47`, mode 0 sans rotation ; retirer le tuple d'essai.
- Rejouer les trois prises, le lancer et le cycle du record 18, puis le témoin sans naissance. Ne retirer de la comparaison que le F cible aux prises ; distinguer la racine `B:129`.
- Build et régressions ciblées après retrait ; recette en jeu en attente. Aucun port, aucun changement de production livré et 242 inchangée.
- Validation : deux empreintes concordantes, seule la trace des trois prises du F cible diffère ; `B:129`, le relais et le témoin sont inchangés. Build et 400 tests ciblés réussis après retrait ; l'attente native y échoue sur les deux instructions legacy attendues. [Procédure et limites](../../docs/event-entry-census.md#t2255--différentiel-natiflegacy-du-panneau-de-la-carte-4). Le port du seul F reste un lot séparé.

#### 🧪 T2.2.56 — Porter uniquement le F du panneau de la carte 4

- Départ `2cbeb362`. Activer `4/Entities/19/F:129` vers `Shared_S071` (`0x47`, mode 0 sans rotation).
- Comparer les visites dans un seul build : vrai dispatch par défaut contre famille désactivée par `ArcRun`. Conserver les trois prises, le lancer, les observations du relais, `B:129` et le témoin ; exclure seulement le F cible aux prises.
- Recompter la famille sur export en lecture seule. Build et régressions ciblées ; recette en jeu en attente. Aucun changement de moteur, d'export, de compagnon ni de sauvegarde ; 242 reste inchangée.
- Validation : build et 399 tests ciblés réussis, dont le différentiel permanent. Le census confirme 19 natifs sur 56 et 37 exclusions exactes ; 242 reste interprétée. [Procédure et limites](../../docs/event-entry-census.md#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif). Aucun lot suivant proposé sans preuve au pad.

#### 🧪 T2.2.57 — Mesurer un seul relais parmi 9, 20 et 407

- Départ `45173888`. Relever les racines, candidats F, volumes et poses sur les trois exports ; ne rejouer que `407`, panneau ouest `Entities/0/F:129 → Shared_S034`, et le producteur `Entities/8/C:136 → record 9`. Le terrain à Z=96 offre une approche côté ouest du volume et par le sud du panneau. 9 et 20 restent au relevé statique ; le panneau est de 407 n'est pas exercé.
- Reprendre le pad du banc 4 : arrivée et poses fournies, lancer vers l'est puis retraite vers l'ouest. Vérifier naissance et retombée, sélection avant/après et au rechargement reconstruit, témoin sans bombe. S'arrêter au premier écart de ce montage sans changer de carte.
- Tests/docs seulement ; aucun port, 242 reste inchangée. Build et régressions ciblées, puis consigner la recette en jeu et les limites.
- Validation : build et 400 tests ciblés réussis. Sur 407 uniquement, lancer, détection, naissance et retombée du record 9, trois prises du panneau ouest et témoin sans naissance. [Relevé des trois cartes, procédure et limites](../../docs/event-entry-census.md#t2257--comparaison-des-prérequis-et-relais-du-panneau-ouest-de-407). Recette en jeu en attente.

#### 🧪 T2.2.58 — Comparer les dispatchs du panneau ouest de 407 sans activation livrée

- Départ `f700e407`. Comparer les deux builds du vrai dispatch pour `407/Entities/0/F:129`, `Shared_S034` (opérande `0x22`, mode 0 sans rotation). Retirer le seul tuple temporaire avant commit.
- Rejouer les trois prises, le lancer, le cycle du record 9 et le témoin. Conserver `B:129` dans les traces ; n'en retirer que le F cible aux trois prises, après vérification de sa présence legacy et de son absence native.
- Build et régressions ciblées après retrait ; recette en jeu en attente. Aucun port ni changement du panneau est, des cartes 9, 20 ou 242.
- Validation : deux empreintes concordantes hors du seul F ouest aux trois prises. `B:129`, le relais et le témoin restent identiques. Build et 400 tests ciblés réussis après retrait ; l'attente native échoue sur les deux instructions legacy. [Procédure et limites](../../docs/event-entry-census.md#t2258--différentiel-natiflegacy-du-panneau-ouest-de-407). Le port du seul F ouest reste un lot séparé.

#### 🧪 T2.2.59 — Porter uniquement le F du panneau ouest de 407

- Départ `6179aa89`. Activer `407/Entities/0/F:129 → Shared_S034` (`0x22`, mode 0 sans rotation).
- Comparer les visites dans un seul build : vrai dispatch par défaut contre famille désactivée par `ArcRun`. Préserver les trois prises, le lancer, les observations du relais, `B:129` et le témoin ; exclure seulement le F ouest aux prises.
- Recompter la famille sur export en lecture seule. Build et régressions ciblées ; recette en jeu en attente. Évaluer statiquement un lot distinct pour le panneau est sans l'activer ni élargir le test ; 9, 20 et 242 restent inchangées.
- Validation : build et 399 tests ciblés réussis, différentiel permanent et 20 natifs sur 56 avec 36 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2259--seul-le-f-du-panneau-ouest-de-407-devient-natif). Le panneau est a une approche sud mesurée sur export ; sa qualification au pad reste un lot distinct sans port.

#### 🧪 T2.2.60 — Qualifier le panneau est de 407 sans activation

- Départ `0edd4ab9`. Reconfirmer `407/Entities/1/F:130 → Shared_S019` et éprouver d'abord l'approche sud depuis `(928,570,96)`, le contact avec le record 1 et `F @216/219` après Carré.
- Si cette prise fonctionne, réutiliser le replay de Coast pour les prises avant/après `C:136` et à la revisite, et pour le témoin sans naissance. Conserver le différentiel permanent du panneau ouest ; n'activer aucun tuple.
- Build et régressions ciblées. Distinguer déplacements fournis, chemin réellement parcouru et recette en jeu. 9, 20 et 242 restent inchangées.
- Validation : build et 400 tests ciblés réussis. L'approche sud au pad atteint le record 1 en trois ticks ; les trois prises interprétées conservent la page, `MenuOpen`, la direction et la restitution du contrôle. Le record 9 naît et retombe ; le témoin ne le crée pas. [Mesures, procédure et limites](../../docs/event-entry-census.md#t2260--qualification-au-pad-du-panneau-est-de-407). Différentiel temporaire proposé dans un lot distinct ; recette en jeu en attente.

#### 🧪 T2.2.61 — Comparer les dispatchs du panneau est de 407 sans activation livrée

- Départ `55924fe5`. Comparer les deux builds du vrai dispatch pour le seul `407/Entities/1/F:130`, `Shared_S019` (`0x13`, mode 0 sans rotation). Retirer le tuple temporaire avant commit.
- Rejouer les trois approches et lectures, le lancer, le cycle du record 9 et le témoin. Exclure seulement le F est aux prises, après vérification de sa présence legacy et de son absence native. Le différentiel permanent ouest et les slots B/C restent couverts.
- Build et régressions ciblées après retrait ; recette en jeu en attente. Aucun port livré, aucun changement sur 9, 20 ou 242.
- Validation : deux empreintes concordantes hors du seul F est aux trois prises. Panneau ouest, B/C, cycle du record 9 et témoin inchangés. Build et 400 tests ciblés réussis après retrait ; l'attente native échoue sur les deux instructions legacy. [Procédure et limites](../../docs/event-entry-census.md#t2261--différentiel-natiflegacy-du-panneau-est-de-407). Port du seul F est proposé séparément.

#### 🧪 T2.2.62 — Porter uniquement le F du panneau est de 407

- Départ `0443fbfc`. Activer `407/Entities/1/F:130 → Shared_S019` (`0x13`, mode 0 sans rotation).
- Comparer les visites dans un seul build : vrai dispatch par défaut contre famille désactivée par `ArcRun`. Exclure seulement le F est aux prises ; prouver que le F ouest n'est pas sollicité dans ces visites et conserver son différentiel propre.
- Build, régressions ciblées et recomptage des exclusions ; recette en jeu en attente. Évaluer les prérequis statiques de 9 et 20 sans les rejouer ni les activer ; 242 reste inchangée.
- Validation : build et 399 tests ciblés réussis, deux différentiels permanents et 21 natifs sur 56 avec 35 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2262--seul-le-f-du-panneau-est-de-407-devient-natif). La carte 9 offre les paliers les plus favorables ; la pose de lancer et la retraite restent à prouver face au bord sud, sans parcours commencé.

#### 🧪 T2.2.63 — Qualifier le relais et un seul panneau de la carte 9

- Départ `7491c8af`. Borne : carte 9 seulement ; relever la pose de lancer, la retraite et un seul panneau avant d'écrire le replay.
- Choix avant implémentation : `9/Entities/4/F:129 @152 → Shared_S029`, le plus proche du relais. Pose sud `(724,490,48)` : cellules d'approche à Z=48, sans blocage ni propriété de sol. Les records 5 et 6 ne seront pas essayés.
- Premier montage borné : pose de lancer `(794,584,48)` sur la rangée 36, à l'ouest du volume ; lancer à l'est sur le palier Z=48, retraite à l'ouest vers la limite Z=64, sans viser la rangée 37 au bord sud Z=112.
- Mesurer d'abord le vrai lancer, `0x62`, la détection `C:150 @102` et la naissance du record 23 au PC 121 ; ensuite seulement son cycle, les prises au pad et le témoin sans naissance.
- Sans port ni injection. Documenter le premier écart s'il bloque ; build et tests ciblés, recette en jeu distincte.
- Validation : build et 400 tests ciblés réussis. Retraite ouest seule bloquée au prédicat de sol ; le prolongement au nord au pad permet la retombée et la fin de `C:150`. Trois prises interprétées du panneau 4 et témoin à 403 prédicats faux. [Mesures, capture utile et procédure](../../docs/event-entry-census.md#t2263--relais-du-cœur-et-prise-du-panneau-4-de-la-carte-9). Différentiel du seul F proposé séparément, recette en jeu en attente.

#### 🧪 T2.2.64 — Comparer les dispatchs du panneau 4 de la carte 9 sans activation livrée

- Départ `52b8c010`. Comparer les deux builds du vrai dispatch pour le seul `9/Entities/4/F:129 → Shared_S029` (`0x1D`, mode 0 sans rotation). Retirer le tuple temporaire avant commit.
- Rejouer les trois prises, `C:150`, la retraite nord et la perte d'un PV, le cycle du cœur et le témoin. Exclure seulement le F cible aux prises après vérification de sa présence legacy et de son absence native. Conserver `B:129`.
- Build et régressions ciblées après retrait ; recette en jeu en attente. La retraite ouest seule n'est pas qualifiée. Aucun autre panneau ni carte n'est modifié.
- Validation : deux empreintes concordantes hors du seul F aux trois prises. `B:129`, `C:150`, les 403 prédicats faux du témoin et la perte d'un PV sont identiques. Build et 400 tests ciblés après retrait ; l'attente native échoue sur les deux instructions legacy. [Procédure et capture utile](../../docs/event-entry-census.md#t2264--différentiel-natiflegacy-du-panneau-4-de-la-carte-9). Port du seul F proposé séparément.

#### 🧪 T2.2.65 — Porter uniquement le F du panneau 4 de la carte 9

- Départ `7aa4f5f4`. Activer `9/Entities/4/F:129 → Shared_S029` (`0x1D`, mode 0 sans rotation).
- Comparer les visites dans un seul build : vrai dispatch par défaut contre famille désactivée par `ArcRun`. Préserver le C, la retraite nord, la perte d'un PV, le cœur et le témoin ; laisser `B:129` dans les traces et exclure seulement le F cible aux prises.
- Build, régressions ciblées et recomptage des exclusions. Recette en jeu en attente ; conserver la limite de la retraite ouest seule. Identifier au plus un autre panneau de 9 pour une qualification future, sans l'exercer ni l'activer.
- Validation : build et 399 tests ciblés réussis, différentiel permanent et 22 natifs sur 56 avec 34 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2265--seul-le-f-du-panneau-4-de-la-carte-9-devient-natif). Le panneau 5 offre une approche sud mesurable sur export ; ni 5 ni 6 n'ont été exercés.

#### 🧪 T2.2.66 — Qualifier le panneau 5 de la carte 9 sans activation

- Départ `59084e90`. Vérifier `9/Entities/5/F:130 @156 → Shared_S028` puis essayer au pad le contact depuis `(304,778,48)` et la prise du record 5.
- Si le contact fonctionne, rejouer les prises avant et après `C:150` et à la revisite, avec la retraite nord, le cycle du cœur, la perte d'un PV et le témoin sans naissance.
- Aucun port ; le panneau 4 reste natif avec son différentiel. Build et régressions ciblées, recette en jeu distincte.
- Validation : build et 400 tests ciblés réussis. Trois prises de `F:130` après contact au pad, dont après la retombée et la fin de C au tick 394 avec 30 ticks au nord, un PV perdu et un témoin à 403 prédicats faux. [Mesures, écart à 28 ticks et procédure](../../docs/event-entry-census.md#t2266--qualification-au-pad-du-panneau-5-de-la-carte-9). Différentiel temporaire distinct proposé, recette en jeu en attente.

#### 🧪 T2.2.67 — Comparer les dispatchs du panneau 5 de la carte 9 sans activation livrée

- Départ `7c919357`. Comparer les deux builds du vrai dispatch pour le seul `9/Entities/5/F:130 → Shared_S028` (`0x1C`, mode 0 sans rotation). Retirer le tuple temporaire avant commit.
- Rejouer les trois prises et le relais `C:150` avec 30 ticks au nord, la perte d'un PV, le cœur encore présent après lecture et le témoin sans naissance. Vérifier la présence legacy aux PC 156/159 et l'absence native avant d'exclure ce seul F aux prises ; garder `B:129`.
- Conserver la régression distincte du panneau 4 natif à 28 ticks. Build et régressions ciblées après retrait ; recette en jeu en attente. Aucun autre panneau ni carte n'est modifié et la retraite ouest seule reste non qualifiée.
- Validation : les deux visites ont les mêmes empreintes hors du seul F aux trois prises. `B:129`, `C:150`, le cœur après lecture, la perte d'un PV et les 403 prédicats faux du témoin concordent. Build et 400 tests ciblés après retrait ; l'attente native échoue sur les instructions legacy aux PC 156/159. [Procédure et limites](../../docs/event-entry-census.md#t2267--différentiel-natiflegacy-du-panneau-5-de-la-carte-9). Port du seul F proposé séparément.

#### 🧪 T2.2.68 — Porter uniquement le F du panneau 5 de la carte 9

- Départ `dbc1c94a`. Activer seulement `9/Entities/5/F:130 → Shared_S028` (`0x1C`, mode 0 sans rotation).
- Comparer les visites dans un build avec `ArcRun`, sans variable d'attente ni nouveau crochet. Garder `B:129`, exclure seulement le F cible aux prises et préserver le relais à 30 ticks au nord, le cœur après lecture, la perte d'un PV et le témoin. Le parcours du panneau 5 ne sollicite pas le panneau 4, dont la régression reste distincte à 28 ticks.
- Build et régressions ciblées, recomptage des exclusions. Recette en jeu en attente ; conserver les limites et la capture de la retraite ouest seule. Vérifier statiquement si le panneau 6 offre une approche mesurable, sans l'exercer ni l'activer.
- Validation : build et 399 tests ciblés réussis. Les deux modes concordent hors du seul F aux trois prises, avec `B:129`, `C:150`, le cœur après lecture, un PV perdu et 403 prédicats faux. Aucun contact ni latch du panneau 4 pendant ce parcours ; sa régression à 28 ticks passe séparément. 23 natifs sur 56, 33 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2268--seul-le-f-du-panneau-5-de-la-carte-9-devient-natif). Le panneau 6 offre une approche sud statique depuis `(924,250,48)`, non exercée.

#### 🧪 T2.2.69 — Qualifier le panneau 6 de la carte 9 sans activation

- Départ `04f9718c`. Vérifier `9/Entities/6/F:131 @160 → Shared_S030` (`0x1E`, mode 0 sans rotation), puis le contact et le latch au pad depuis `(924,250,48)` sans injection.
- Si la prise fonctionne, rejouer les prises avant et après `C:150` et à la revisite, mesurer le cycle du cœur et les PV et conserver le témoin sans naissance. En cas de blocage, relever le premier écart sans forcer la sélection.
- Aucun port ; les panneaux 4 et 5 conservent leurs différentiels distincts. Build et régressions ciblées, recette en jeu en attente ; la retraite ouest seule reste non qualifiée.
- Validation : build et 400 tests ciblés réussis. Contact et latch au pad dès le troisième tick, `F @160/163` aux trois prises. Avec 30 ticks au nord, le cœur naît au tick 343, retombe au tick 371 et reste après lecture ; le héros perd un PV et le témoin garde 403 prédicats faux. [Mesures, procédure et limites](../../docs/event-entry-census.md#t2269--qualification-au-pad-du-panneau-6-de-la-carte-9). Différentiel temporaire distinct proposé, recette en jeu en attente.

#### 🧪 T2.2.70 — Comparer les dispatchs du panneau 6 de la carte 9 sans activation livrée

- Départ `8e53951d`. Comparer les deux builds du vrai dispatch pour le seul `9/Entities/6/F:131 → Shared_S030` (`0x1E`, mode 0 sans rotation). Retirer le tuple temporaire avant commit.
- Rejouer les trois prises et le relais `C:150` avec 30 ticks au nord, la perte d'un PV, le cœur normal après lecture et le témoin. Vérifier la présence legacy aux PC 160/163 et l'absence native avant d'exclure ce seul F aux prises ; conserver `B:129`.
- Conserver les différentiels distincts des panneaux 4 et 5 natifs. Build et régressions ciblées après retrait ; recette en jeu en attente. Aucun autre panneau ni carte n'est modifié et la retraite ouest seule reste non qualifiée.
- Validation : les deux visites ont les mêmes empreintes hors du seul F aux trois prises. `B:129`, les ticks 318/343/371 de `C:150`, le cœur normal après lecture, un PV perdu et les 403 prédicats faux du témoin concordent. Build et 400 tests ciblés après retrait ; l'attente native échoue sur les instructions legacy aux PC 160/163. [Procédure et limites](../../docs/event-entry-census.md#t2270--différentiel-natiflegacy-du-panneau-6-de-la-carte-9). Port du seul F proposé séparément.

#### 🧪 T2.2.71 — Porter uniquement le F du panneau 6 de la carte 9

- Départ `7a775ffc`. Activer seulement `9/Entities/6/F:131 → Shared_S030` (`0x1E`, mode 0 sans rotation).
- Comparer les visites dans un build avec `ArcRun`, sans variable d'attente ni nouveau crochet. Garder `B:129`, exclure seulement le F cible aux prises et préserver le relais à 30 ticks au nord, le cœur après lecture, la perte d'un PV et le témoin. Vérifier que le parcours du panneau 6 ne sollicite ni le panneau 4 ni le panneau 5, dont les régressions restent distinctes.
- Build et régressions ciblées, recomptage des exclusions. Recette en jeu en attente ; conserver les limites et la capture de la retraite ouest seule. Identifier sur l'export une pose et un essai au pad borné pour la carte 20, sans l'exercer ni l'activer.
- Validation : build et 399 tests ciblés réussis. Les deux modes concordent hors du seul F aux trois prises ; `B:129`, les ticks 318/343/371 de `C:150`, le cœur après lecture, le PV perdu et les 403 prédicats faux sont préservés. Aucun contact ni latch des panneaux 4 et 5 dans ce parcours ; leurs différentiels passent séparément. 24 natifs sur 56, 32 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2271--seul-le-f-du-panneau-6-de-la-carte-9-devient-natif). Pose candidate `(1080,680,256)` pour un lancer est borné sur 20, non exercée.

#### 🧪 T2.2.72 — Mesurer un seul lancer au pad sur la carte 20

- Départ `acb23ffd`. Sur export en lecture seule, vérifier la tenue de la pose fournie `(1080,680,256)` dans `ArcRun`, puis tenter un seul lancer est au vrai pad, sans repositionnement, dans une borne de 400 ticks.
- Relever le premier écart ou les poses de libération, d'explosion et sa boîte, `0x62 @610` puis le vrai résultat de `0x95 @614`. Si `0x8B @633` et le record 2 sont vus, arrêter la caractérisation à ce qui est observé.
- Aucun panneau exercé, aucun signal ou record injecté, aucun port. Build et régressions ciblées ; distinguer la pose fournie de l'accès depuis une vraie entrée.
- Validation : build et 400 tests ciblés réussis. Pose tenue, libération au tick 44, mèche expirée au tick 248 ; `0x62 @610` avant le premier prédicat et seul `0x95 @614` vrai au tick 265. `0x8B @633` engendre le record 2 au tick 290, puis arrêt à 291. [Mesures, procédure et limites](../../docs/event-entry-census.md#t2272--un-seul-lancer-au-pad-sur-la-carte-20). Seul le suivi du record 2 après naissance est proposé ; accès depuis l'entrée et recette en jeu non exercés.

#### 🧪 T2.2.73 — Suivre le record 2 après sa naissance sur la carte 20

- Départ `b46f323b`. Conserver la pose et les entrées de T2.2.72 jusqu'à la naissance du record 2 au tick 290, et vérifier de nouveau les mesures du lancer.
- Prolonger l'observation sans repositionnement, nouvelle bombe ni injection : statut, parent, position, vitesse, terrain et sol de collision, contact, collecte, PV et trace de `C:129`. Arrêter à la retombée et à la fin de C, au premier écart ou au plus tard au tick 1800.
- Aucun panneau exercé, changement de production ou lancement de jeu. Build et régressions ciblées ; proposer seulement la suite que le résultat permet.
- Validation : build et 400 tests ciblés réussis, mesures de T2.2.72 préservées. Collecte en vol à l'échantillon 304, PV inchangés ; record retiré à 754. Les 14 contrôles `0x8D @652` restent faux, le dernier sans enfant correspondant, et la fin de `C:129` n'est pas atteinte. [Mesures, cause dans le banc et capture utile](../../docs/event-entry-census.md#t2273--le-record-2-est-ramassé-avant-de-toucher-le-sol). Accès depuis l'entrée et comportement en jeu non confirmés ; pas de qualification de panneau proposée.

#### 🧪 T2.2.74 — Comparer une seule retraite après le lancer sur la carte 20

- Départ `f88c11a2`. Conserver le parcours passif de T2.2.73. Rejouer le même lancer jusqu'à sa libération, puis suivre une seule retraite au vrai pad vers une cellule mesurée à l'ouest ou au nord.
- Vérifier la mèche, le vrai `C:129` et la naissance du même record. Mesurer la séparation des volumes, la retombée, `0x8D` et la fin de C, ou arrêter au premier obstacle, au plus tard au tick 1800.
- Export en lecture seule, sans repositionnement, nouvelle bombe, injection, panneau ni lancement de jeu ou d'éditeur. Build et régressions ciblées. Distinguer les résultats du banc de la recette en jeu et préserver la capture utile.
- Validation : build et 401 tests ciblés réussis ; le passif reste inchangé. Après 30 ticks nord, mêmes explosion, prédicat et naissance, sans chevauchement ni collecte. Le témoin atteint `0x8D=1` et `0xFF` au tick de trace 307 et retombe à l'échantillon 308 ; les PV restent à 10. [Mesures, capture et proposition bornée distincte](../../docs/event-entry-census.md#t2274--une-retraite-nord-laisse-le-record-2-retomber). Accès depuis l'entrée et comportement en jeu non confirmés ; aucun panneau exercé ou activé.

#### 🧪 T2.2.75 — Qualifier au pad le record 5 de la carte 20

- Départ `02cc9198`. Sur export autorisé en lecture seule, reconfirmer `20/Entities/5/F:129 @664`, opérande `0x2D`, mode 0 sans rotation, et le nœud `Shared_S045`.
- Mesurer une approche depuis une pose fournie et vérifier d'abord contact, latch et trace aux PC 664/667 au vrai pad. Si la prise fonctionne, comparer avant/après le lancer avec la retraite nord de T2.2.74, puis à la revisite reconstruite sans bombe. Relever les ticks, la page, la direction, `MenuOpen` distinct de `MessageBox`, la fermeture et la reprise du contrôle.
- Conserver les deux régressions du relais. Aucun autre panneau exercé, aucun port, changement de production ou lancement de jeu ou d'éditeur. En cas d'écart, documenter son premier signe et la capture utile ; ne proposer un différentiel distinct que si le replay le justifie.
- Validation : build et 402 tests ciblés réussis. Contact et latch du seul record 5, PC 664/667 aux ticks 5/426/5, page identique, `MenuOpen` sans `MessageBox`, fermeture au pad et contrôle rendu. Avec 30 ticks nord, naissance à 403, `0x8D=1` et fin de C à 420, retombée à l'échantillon 421 sans collecte ; revisite avec 406 prédicats faux. [Mesures, limites et capture](../../docs/event-entry-census.md#t2275--qualification-au-pad-du-record-5-de-la-carte-20). Différentiel distinct proposé, aucun port ; trajet continu et recette en jeu non confirmés.

#### 🧪 T2.2.76 — Comparer les dispatchs du record 5 de la carte 20

- Départ `181f4d1b`. Comparer les deux builds du vrai dispatch pour le seul `20/Entities/5/F:129 → Shared_S045` (`0x2D`, mode 0 sans rotation). Retirer le tuple temporaire avant commit.
- Rejouer les trois prises au pad, le lancer et la retraite nord, la naissance et la retombée sans collecte ni perte de PV, et les 406 prédicats faux à la revisite sans bombe. Exclure seulement le F cible de la comparaison des traces ; exiger sa présence en legacy et son absence en natif.
- Garder les deux régressions autonomes et leurs limites. Build et régressions ciblées après retrait ; procédure reproductible, recette en jeu en attente. Proposer le port seul uniquement si le différentiel est concluant.
- Validation : les deux empreintes concordent hors du seul F aux trois prises, avec `B:129` et `C:129` tracés. Naissance à 403, fin de C à 420, herbe retombée et non collectée, puis 406 prédicats faux à la revisite sans bombe. Après retrait, l'attente native échoue sur 664/667 ; build et 402 tests ciblés réussis sans elle. [Procédure et limites](../../docs/event-entry-census.md#t2276--différentiel-natiflegacy-du-record-5-de-la-carte-20). Port du seul F proposé séparément ; recette en jeu en attente.

#### 🧪 T2.2.77 — Porter uniquement le F du record 5 de la carte 20

- Départ `bbcd7fdb`. Activer seulement `20/Entities/5/F:129 → Shared_S045` (`0x2D`, mode 0 sans rotation).
- Comparer les visites dans un build avec `ArcRun`, sans variable d'attente ni nouveau crochet. Exclure seulement le F cible aux trois prises, garder les traces B/C, le relais nord et la revisite sans bombe. Conserver les deux régressions autonomes et leurs limites.
- Build et régressions ciblées, recomptage des exclusions, procédure et recette en jeu en attente. Rechercher une approche mesurable pour un panneau 6 ou 7, sans l'exercer ni l'activer.
- Validation : build et 401 tests ciblés réussis. Comparaison directe des visites concordante hors du seul F aux trois prises, avec `B:129` et `C:129` tracés. Retombée sans collecte ni perte de PV ; 406 prédicats faux à la revisite. 25 natifs sur 56, 31 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2277--seul-le-f-du-record-5-de-la-carte-20-devient-natif). Pose sud candidate `(1068,814,32)` pour le record 6, non exercée ; recette en jeu en attente.

#### 🧪 T2.2.78 — Qualifier au pad le record 6 de la carte 20

- Départ `6dadce81`. Confirmer `20/Entities/6/F:130 @668`, opérande `0x2E`, mode 0 sans rotation, et le nœud `Shared_S046` sur export autorisé en lecture seule.
- Depuis la pose sud fournie `(1068,814,32)`, vérifier contact, latch et trace aux PC 668/671. Si la prise fonctionne, mesurer avant/après le lancer et la retraite nord de T2.2.74, puis à la revisite sans bombe. Relever les ticks, page, contrôle, direction, fermeture, retombée, état de l'herbe et PV.
- Garder le différentiel natif du record 5 et les deux régressions autonomes. Aucun port, changement de production ou autre panneau exercé en plus du record 6. Documenter le premier écart s'il survient et ne proposer un différentiel distinct que si le replay le justifie.
- Validation : build et 402 tests ciblés réussis ; contact et latch du seul record 6, PC 668/671 aux ticks 5/450/5, page identique et contrôle rendu. Après 30 ticks nord, naissance à 427, `0x8D=1` et fin de C à 444, retombée à l'échantillon 445 sans collecte ni perte de PV ; 406 prédicats faux à la revisite sans bombe. [Mesures, limites et capture](../../docs/event-entry-census.md#t2278--qualification-au-pad-du-record-6-de-la-carte-20). Différentiel distinct proposé, aucun port ; trajet continu et recette en jeu non confirmés.

#### 🧪 T2.2.79 — Comparer les dispatchs du record 6 de la carte 20

- Départ `330dff90`. Comparer les deux builds du vrai dispatch pour le seul `20/Entities/6/F:130 → Shared_S046` (`0x2E`, mode 0 sans rotation). Retirer le tuple temporaire avant commit.
- Rejouer les trois prises au pad et le relais nord aux ticks mesurés pour le record 6. Comparer les prises, la retombée sans collecte ni perte de PV et les 406 prédicats faux à la revisite ; retirer seulement les PC 668/671 du F cible aux prises dans la comparaison des traces.
- Garder le différentiel permanent du record 5 et les deux régressions autonomes. Build et régressions ciblées après retrait ; procédure reproductible, recette en jeu en attente. Proposer le port seul uniquement si le différentiel est concluant.
- Validation : les empreintes des deux visites concordent hors du seul F aux trois prises ; les quatre racines B, dont `B:130 @168`, et `C:129` restent tracées. Naissance à 427, fin de C à 444, herbe retombée sans collecte ni perte de PV, 406 prédicats faux à la revisite. Après retrait, l'attente native échoue sur 668/671 ; build et 402 tests ciblés réussis sans elle. [Procédure et limites](../../docs/event-entry-census.md#t2279--différentiel-natiflegacy-du-record-6-de-la-carte-20). Port du seul F proposé séparément ; recette en jeu en attente.

#### 🧪 T2.2.80 — Porter uniquement le F du record 6 de la carte 20

- Départ `7d6e3069`. Activer seulement `20/Entities/6/F:130 → Shared_S046` (`0x2E`, mode 0 sans rotation).
- Comparer les visites dans un build avec `ArcRun`, sans variable d'attente ni nouveau crochet. Exclure seulement le F cible aux trois prises, garder les quatre B et `C:129`, le relais nord et la revisite sans bombe. Vérifier l'absence de contact/latch des records 5 et 7 dans ce parcours et conserver les autres régressions.
- Build et régressions ciblées, recomptage des exclusions, procédure et recette en jeu en attente. Identifier seulement une approche candidate du record 7, sans l'exercer ni l'activer.
- Validation : build et 401 tests ciblés réussis. Comparaison directe concordante hors du seul F aux trois prises, avec les quatre B et `C:129` tracés, retombée sans collecte ni perte de PV et 406 prédicats faux à la revisite. Aucun contact/latch des records 5 et 7 dans le parcours du 6. 26 natifs sur 56, 30 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2280--seul-le-f-du-record-6-de-la-carte-20-devient-natif). Pose candidate `(588,552,400)` à l'est du record 7, non exercée ; recette en jeu en attente.

#### 🧪 T2.2.81 — Qualifier au pad le record 7 de la carte 20

- Départ `9c70d1bf`. Reconfirmer `20/Entities/7/F:131 @672`, opérande `0x2F`, mode 0 sans rotation, et le nœud `Shared_S047` sur export autorisé en lecture seule.
- Depuis la pose est fournie `(588,552,400)`, vérifier contact, latch et trace aux PC 672/675 sans injection. Si la prise fonctionne, mesurer avant/après le lancer et la retraite nord de T2.2.74, puis à la revisite sans bombe. Relever les ticks, page, contrôle, direction, fermeture, retombée, état de l'herbe et PV.
- Garder les différentiels des records 5 et 6 et les deux régressions autonomes. Si la prise échoue, documenter le premier écart sans changer de panneau. Aucun port, changement de production ni lancement du jeu ou de l'éditeur ; différentiel distinct à proposer seulement si le replay le justifie.
- Validation : build et 402 tests ciblés réussis. Contact et latch du seul record 7 ; PC 672/675 aux ticks 3/384/3, même page et contrôle rendu. Après 30 ticks nord, naissance à 363, `0x8D=1` et fin de C à 380, retombée à l'échantillon 381 sans collecte ni perte de PV ; 404 prédicats faux à la revisite sans bombe. [Mesures, procédure et limites](../../docs/event-entry-census.md#t2281--qualification-au-pad-du-record-7-de-la-carte-20). Différentiel distinct proposé, aucun port ; trajet continu et recette en jeu non confirmés.

#### 🧪 T2.2.82 — Comparer les dispatchs du record 7 de la carte 20

- Départ `e67cfbcb`. Comparer les deux builds du vrai dispatch pour le seul `20/Entities/7/F:131 → Shared_S047` (`0x2F`, mode 0 sans rotation). Retirer le tuple temporaire avant commit.
- Rejouer les trois prises depuis l'est, le lancer et la retraite nord aux ticks mesurés. Comparer les traces et les ticks hors du seul F aux prises, conserver les quatre B et `C:129`, la retombée sans collecte ni perte de PV et les 404 prédicats faux à la revisite sans bombe.
- Garder les différentiels permanents des records 5 et 6 et les deux régressions autonomes. Build et régressions ciblées après retrait ; procédure reproductible, recette en jeu en attente. Proposer le port seul uniquement si le différentiel est concluant.
- Validation : empreintes concordantes hors du seul F aux trois prises, avec les quatre B (`B:131 @548` compris) et `C:129` toujours tracés ; naissance à 363, fin de C à 380, retombée à 381 sans collecte ni perte de PV, 404 prédicats faux à la revisite. L'attente native échoue sur 672/675 après retrait ; build et 402 tests ciblés réussis sans elle. [Procédure et limites](../../docs/event-entry-census.md#t2282--différentiel-natiflegacy-du-record-7-de-la-carte-20). Port du seul F proposé séparément ; recette en jeu en attente.

#### 🧪 T2.2.83 — Porter uniquement le F du record 7 de la carte 20

- Départ `ccf0774e`. Activer seulement `20/Entities/7/F:131 → Shared_S047` (`0x2F`, mode 0 sans rotation).
- Comparer les visites dans un build avec `ArcRun`, sans variable d'attente ni nouveau crochet. Exclure seulement le F cible aux trois prises, garder les quatre B et `C:129`, le relais nord et la revisite sans bombe. Vérifier l'absence de contact/latch des records 5 et 6 dans ce parcours et conserver les autres régressions.
- Build et régressions ciblées, recomptage des exclusions, procédure et recette en jeu en attente. Identifier seulement une qualification candidate parmi les exclusions, sans l'exercer ni l'activer.
- Validation : build et 401 tests ciblés réussis. Comparaison concordante hors du seul F aux trois prises ; quatre B et `C:129` tracés, retombée à 381 sans collecte ni perte de PV, 404 prédicats faux à la revisite. Aucun contact/latch des records 5 et 6 dans le parcours du 7. 27 natifs sur 56, 29 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2283--seul-le-f-du-record-7-de-la-carte-20-devient-natif). Une approche du record 21 de la carte 13 depuis l'ouest est bornée statiquement, sans essai ni activation ; recette en jeu en attente.

#### 🧪 T2.2.84 — Qualifier une première prise au pad du record 21 de la carte 13

- Départ `0aff5e3d`. Reconfirmer `13/Entities/21/F:129 @720`, opérande `0x24`, mode 0 sans rotation, le nœud source et compilé `Shared_S036`, ainsi que les racines et sites dynamiques pertinents sur export autorisé en lecture seule.
- Depuis la pose ouest fournie `(828,808,32)`, vérifier au vrai pad le contact et le latch du seul record 21, les PC 720/723, la page, `MenuOpen` distinct de `MessageBox`, la direction, la fermeture et la reprise du contrôle. Relever les dépendances effectivement vues, sans injection ni revendication sur les branches non rejouées.
- Build et régressions ciblées. Aucun port, aucun changement de production ni lancement du jeu ou de l'éditeur. En cas d'écart, documenter sa première occurrence sans changer de carte. Ne proposer qu'une qualification bornée des dépendances si nécessaire.
- Validation : build et 409 tests ciblés réussis. Contact et latch du seul record 21 depuis l'ouest, PC 720/723 au tick 2, fermeture à 117 et contrôle rendu à 118. `B:130` crée le record 27 ; `B:129` pose `T0`. Les contrôles de `C:147` restent faux, sans naissance du record 20. [Racines, sites et capture](../../docs/event-entry-census.md#t2284--première-prise-au-pad-du-record-21-de-la-carte-13). Suite bornée à la dépendance de `B:130` au record 27 ; aucun port proposé, recette en jeu en attente.

#### 🧪 T2.2.85 — Qualifier la dépendance de B:130 au record 27 de la carte 13

- Départ `877d2b6d`. Rejouer la création normale du record 27 par `B:130` avec `G1714` clair, puis tenter un seul parcours borné au vrai pad pour satisfaire `0x87 @132`. Distinguer pose et inventaire fournis, et ne pas injecter de contact d'attaque, de résultat, de drapeau ou de F.
- En cas de succès, relever `0x05 @138`, `G1714` et l'état du record 27, puis vérifier une prise physique du seul panneau 21 et une revisite reconstruite avec le drapeau observé si le banc le permet. Sinon, documenter le premier écart sans essayer d'autre branche.
- Garder la première prise et les régressions ciblées. Ne pas qualifier `C:147` ni porter le F sur ce seul résultat. Aucun changement de production ni lancement du jeu ou de l'éditeur.
- Validation : build et 410 tests ciblés réussis. Naissance du record 27 à 0, tir au pad à 4, `0x87=1` et mise de `G1714` à 21. Prise du panneau à 67 puis disparition de la ronce à 182 ; à la revisite reconstruite avec le drapeau observé, pas de naissance et prise à 2. [Mesures, limites et reproduction](../../docs/event-entry-census.md#t2285--attaque-du-record-27-sous-b130-de-la-carte-13). Seule la dépendance de `C:147` au record 20 reste proposée pour une qualification distincte, sans port ; recette en jeu en attente.

#### 🧪 T2.2.86 — Qualifier la dépendance de C:147 au record 20 de la carte 13

- Départ `aa793ce7`. Choisir une pose de lancer bornée à partir des cellules de l'export en lecture seule. Au vrai pad, vérifier le prédicat `0x95 @670` puis la naissance `0x8B @689` et le cycle du record 20, ou noter le premier écart dans la borne.
- Si le cycle est rejoué, reprendre physiquement le seul panneau 21 et reconstruire une revisite seulement si les observations le justifient. Relever `T0` et `G1714` sans remplacer leurs producteurs ; ne pas assimiler les branches isolées à un parcours combiné.
- Garder les deux régressions précédentes et la limite du résolveur des anciens bancs. Build et tests ciblés ; aucun port, changement de production ni lancement de jeu ou d'éditeur.
- Validation : build et 411 tests ciblés réussis. Depuis `(84,584,96)`, le lancer au pad satisfait `0x95 @670` à 265, crée le record 20 à 290 et termine `C:147` après retombée à 318. Prise legacy 720/723 à 323 avec le cœur au sol, `T0` posé par `B:129`, ronce présente et `G1714` clair. [Trajet, mesures et limites](../../docs/event-entry-census.md#t2286--naissance-et-retombée-du-record-20-sous-c147-de-la-carte-13). Branches isolées ; seule leur combinaison au pad est proposée comme suite, sans port. Recette en jeu en attente.

#### 🧪 T2.2.87 — Rejouer les branches feu puis bombe et le panneau 21 sur une même visite

- Départ `b3d38840`. Sur l'export autorisé en lecture seule, prendre l'ordre feu puis bombe dans une seule instance `ArcRun`. Observer les deux cycles, `T0` et `G1714` écrits par leurs vrais producteurs, sans injecter de résultat ni de naissance ; distinguer les poses et objets fournis du trajet au pad.
- Vérifier ensuite le seul panneau 21 et reconstruire une revisite à partir du drapeau persistant observé si possible. Mesurer les ticks de cette visite, sans transposer les résultats des branches isolées.
- Conserver les régressions isolées et la limite des 17 bancs à ancien résolveur. Build et tests ciblés, aucun port, changement de production ni lancement de jeu ou d'éditeur.
- Validation : build et 412 tests ciblés réussis. `B:130` pose `G1714` à 21, la ronce disparaît à 69 ; `C:147` crée le cœur à 355 et se termine après la retombée à 383. `B:129` pose `T0` à 2. Panneau legacy 720/723 à 388 puis à 2 sur revisite reconstruite avec seul `G1714` repris, sans renaissances. [Mesures, limites et recette séparée](../../docs/event-entry-census.md#t2287--parcours-combiné-feu-puis-bombe-de-la-carte-13). Différentiel temporaire distinct proposé, aucun port ; recette en jeu en attente.

#### 🧪 T2.2.88 — Comparer le dispatch legacy et natif du panneau 21 de la carte 13

- Départ `53e70402`. Comparer deux builds du vrai dispatch par défaut, avec et sans le seul tuple `13/Entities/21/F:129 → Shared_S036` (`0x24`, mode 0 sans rotation). Retirer le tuple avant le commit, sans nouveau crochet.
- Rejouer feu puis bombe et la revisite reconstruite, vérifier la prise legacy 720/723 et son absence native. Comparer les ticks, états et traces hors de ces seules instructions ; garder notamment `B:129`, les deux cycles, les drapeaux et les régressions isolées.
- Build et régressions ciblées après retrait ; procédure reproductible et recette en jeu séparée. Aucun port livré, aucun autre changement de production ni lancement de jeu ou d'éditeur.
- Validation : empreintes legacy/natif identiques hors des seuls PC F 720/723 aux ticks 388 et 2 ; `B:129`, les cycles 27/20, les drapeaux et la revisite concordent. Tuple retiré, retour des deux PC vérifié par l'échec attendu si le banc exige le natif. Build et 412 tests ciblés réussis après retrait. [Procédure et limites](../../docs/event-entry-census.md#t2288--différentiel-natiflegacy-du-panneau-21-de-la-carte-13). Port distinct proposé, aucun port livré ; recette en jeu en attente.

#### 🧪 T2.2.89 — Porter uniquement le F du panneau 21 de la carte 13

- Départ `e5752be4`. Activer seulement `13/Entities/21/F:129 → Shared_S036` (`0x24`, mode 0 sans rotation).
- Comparer les visites legacy et natives dans un seul build avec `ArcRun`, sans variable d'attente ni nouveau crochet. Garder les prises, traces et ticks hors du seul F cible, `B:129`, les cycles 27/20, les drapeaux et la revisite ; conserver les régressions isolées.
- Build et régressions ciblées, recomptage des exclusions, procédure et recette en jeu en attente. Identifier seulement une qualification candidate si le census le permet, sans l'exercer ni l'activer ; aucun changement des autres cartes.
- Validation : build et 412 tests ciblés réussis. Comparaison directe concordante hors du seul F aux ticks 388 et 2, avec `B:129`, les cycles 27/20, les drapeaux et la revisite préservés. 28 natifs sur 56, 28 exclusions exactes. [Procédure et limites](../../docs/event-entry-census.md#t2289--seul-le-f-du-panneau-21-de-la-carte-13-devient-natif). Une première approche du coffre 11 de la carte 272 est bornée statiquement, sans essai ni activation ; recette en jeu en attente.

#### 🧪 T2.2.90 — Qualifier la première approche du coffre 11 de la carte 272

- Départ `69e411c4`. Sur l'export autorisé en lecture seule, prendre la pose sud `(180,136,16)` et tenir Haut au vrai pad jusqu'au premier contact ou obstacle, avec un maximum de 12 ticks. Ne pas replacer le héros, ni injecter le latch ou les producteurs.
- Si le coffre est accessible, mesurer la première prise legacy `224/227`, la page, les bits de contrôle, la direction et la fermeture au pad. Sinon, conserver la capture et borner le prérequis sans forcer la prise. Distinguer les traces de `A:129`, `B:129`, des sites `@71/@83` et des C des records 0 et 1 de ce qui reste non exercé.
- Build et régressions ciblées, tests et documentation seulement. Aucun port, aucun tuple temporaire, aucun jeu ni éditeur lancé.
- Validation : contact exclusif en 2 ticks Haut, `F` legacy `224/227` au tick 2, page `Shared_S009_p0` avec `MenuOpen` sans `MessageBox`. Direction du coffre inchangée, fermeture à l'échantillon 150, contrôle libre à 151 et recul au pad à 152. `A @24/26` exécuté au tick 0 ; `B @28`, naissances `@71/@83` et `C @136/@188` non exécutés. Build et 413 tests ciblés réussis, dont les régressions précédentes, sans les 17 bancs à ancien résolveur. [Procédure et limites](../../docs/event-entry-census.md#t2290--premier-contact-au-pad-avec-le-coffre-11-de-la-carte-272) ; recette en jeu en attente.

#### 🧪 T2.2.91 — Exercer le producteur B de la carte 272 au pad

- Départ `c4b22cd2`. Identifier les prédicats et producteurs de `G75/T0/T2` dans l'export autorisé, puis borner une pose et un trajet au pad qui entrent naturellement dans la zone de `B:129 @28`.
- Observer seulement la branche accessible : sites `@71/@83`, cycle et traces C des records 0 et 1, lien éventuel avec le coffre. Consigner le premier obstacle plutôt que forcer une naissance ou une prise. Préserver le banc sud autonome.
- Build et régressions ciblées, tests et documentation seulement, recette en jeu séparée. Aucun port ni changement de production.
- Validation : entrée au pad, B au tick 6, naissances aux ticks 430/1057, deux cycles C achevés ; `T0/T2` produits par B et `G75` posé au tick 2285, contrôle rendu. L'escalier 3 arme le départ à l'échantillon 2468, mais la boucle de chargement du monde n'est pas exercée par `ArcRun` : ni prise ni orientation hors axe démontrées après B. Build et 414 tests ciblés réussis, dont le banc sud intact ; 17 anciens bancs hors lot. [Procédure et recette en jeu en attente](../../docs/event-entry-census.md#t2291--visite-legacy-du-producteur-b-de-la-carte-272).

#### 🧪 T2.2.92 — Approcher le coffre de la carte 272 depuis l'arrivée reconstruite

- Départ `5481029e`. Rejouer T2.2.91 pour obtenir le vrai `G75` et l'arrivée du portail 3, puis les reprendre dans un second `ArcRun`, sans les temporaires.
- Borner un trajet au pad à partir de cette seule arrivée, sans replacer le héros. Vérifier la première prise legacy hors axe si accessible ; sinon fixer la première obstruction et les prérequis. Préserver les preuves autonomes de la visite B et de l'approche sud.
- Build et régressions ciblées, tests et documentation seulement. Distinguer la reconstruction du chargement réel et de la sauvegarde ; recette en jeu séparée.
- Validation : arrivée réelle relevée, puis reconstruite avec le seul `G75` ; rampe et colonne 13 franchies, premier arrêt terrain à l'échantillon 173 en `(226,166.875,16)`. `A @24/26` et animation 2 confirmés ; ni renaissance, ni B/C/F tracés, ni prise ou orientation hors axe démontrées. Build et 415 tests ciblés réussis, avec les bancs B et sud. [Procédure et limites](../../docs/event-entry-census.md#t2292--trajet-depuis-larrivée-reconstruite-du-portail-3) ; variante par la rangée 11 et recette en jeu non exercées.

#### 🧪 T2.2.93 — Essayer la variante par la rangée 11 vers le coffre de la carte 272

- Départ `ddfc94a6`. Reprendre le vrai `G75` et l'arrivée du portail 3 dans un nouvel `ArcRun`, sans repositionnement, via la variante bornée de T2.2.92.
- Traverser la rampe et la colonne 13 jusqu'à Y≈184, viser X≈171 et borner le dernier Haut à 48 ticks. Arrêter au premier obstacle ou au contact exclusif. Si accessible, vérifier la direction et la prise legacy au pad ; sinon relever le premier obstacle sans autre trajet.
- Préserver les trois preuves existantes. Build et sélection ciblée, recette en jeu séparée ; aucun changement de production.
- Validation : rangée 11 franchie, contact exclusif après 31 ticks Haut à l'échantillon 216. Direction du coffre inchangée à 0 (3 vers le héros), animation 2, `F` legacy `224/227`, `Shared_S009_p0` avec `MenuOpen` sans `MessageBox`, fermeture à 364 et recul à 366. `G75` seul, ni renaissance ni trace B/C. Build et 416 tests ciblés réussis, avec les trois bancs existants. [Procédure et limites](../../docs/event-entry-census.md#t2293--prise-legacy-du-coffre-de-la-carte-272-par-la-rangée-11) ; recette en jeu en attente.

#### 🧪 T2.2.94 — Comparer les deux dispatchs du coffre 11 de la carte 272

- Départ `a2e8b667`. Comparer le banc sud et la rangée 11 dans deux builds du vrai dispatch par défaut, avec et sans le seul tuple `272/Entities/11/F:129 → Shared_S009` (`0x09`, mode 0 sans rotation).
- Comparer les états et les traces, en retirant seulement les PC F `224/227` aux prises prouvées. Préserver les preuves autonomes de la visite B et de l'obstacle de la rangée 10.
- Retirer le tuple, reconstruire et vérifier l'échec attendu si le banc exige le natif. Aucun changement de production livré ; recette en jeu séparée.
- Validation : trois empreintes identiques (sud, B, rangée 11) hors des PC `224/227` aux deux prises, aux ticks 2 et 216. Orientation hors axe, cycles B/C, flags et absences préservés. Tuple retiré, build repris et échec natif vérifié sur les deux prises ; 416 tests ciblés réussis en legacy, B et obstacle autonomes préservés. [Procédure et limites](../../docs/event-entry-census.md#t2294--différentiel-natiflegacy-du-coffre-11-de-la-carte-272) ; recette en jeu en attente.

#### 🧪 T2.2.95 — Porter le seul F du coffre 11 de la carte 272

- Départ `a8f0c900`. Activer seulement `272/Entities/11/F:129 → Shared_S009` (`0x09`, mode 0 sans rotation).
- Comparer les bancs sud et rangée 11 dans un build via `ArcRun.ConfigureImmediateDialogueDispatch` ; exclure seulement les deux instructions F de chaque prise après preuve de leur présence en legacy et de leur absence en natif.
- Garder B et l'obstacle de rangée 10 autonomes ; valider le census et retirer la seule exclusion `272/11`. Build et tests ciblés, recette en jeu séparée ; commit sans push.
- Validation : build et 416 tests ciblés réussis. Traces ordonnées et échantillons concordants, hors `F @224/227` aux ticks 2 et 216 ; toute la visite avant portail concorde. Sur 483 cartes, 29 natifs sur 56 et 27 exclusions exactes. Seule la première approche de la carte 365 est bornée statiquement, sans essai ni activation. [Procédure et limites](../../docs/event-entry-census.md#t2295--seul-le-f-du-coffre-11-de-la-carte-272-devient-natif) ; recette en jeu en attente.

#### 🧪 T2.2.96 — Qualifier la première approche legacy du coffre 6 de la carte 365

- Départ `2c09a126`. Depuis `(180,136,16)`, jouer au plus 18 ticks Haut, jusqu'au premier contact exclusif, verrou ou obstacle. Aucun état forcé après arrivée.
- Observer `B @68`, les A/C et, uniquement s'ils s'exécutent, les sites `0x2D @135/@294/@323`. Ne prendre le coffre qu'en cas de contact exclusif et libre ; ne pas poursuivre la scène si elle bloque.
- Tests et documents seulement, conserver les bancs de la carte 272. Build et tests ciblés, recette en jeu séparée ; commit sans push.
- Validation : contact exclusif au deuxième tick Haut, prise `F @460/463` au tick 2, `Shared_S009_p0` avec `MenuOpen` sans `MessageBox`. Direction 0 sur l'axe ; fermeture, contrôle libre et recul aux échantillons 150/151/152. B reste en attente sans verrou, `G240` clair, A/C observés sans naissance et F voisin non exécuté. Build et 417 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t2296--première-prise-legacy-du-coffre-6-de-la-carte-365).

#### 🧪 T2.2.97 — Qualifier séparément la branche B verrouillée de la carte 365

- Départ `7eea168b`. Borner une approche au pad de la cellule `(5,18,1)` depuis une arrivée voisine justifiée par l'export, `G240` clair et sans injection après arrivée.
- Si `B @87` verrouille, suivre la scène avec les seules entrées nécessaires et un budget borné : sites `@135/@294/@323` effectivement exécutés, acteurs, dialogues, relais, `G240 @169` et contrôle `@172`.
- Garder le banc sud distinct ; pas de prise du coffre dans ce banc. Tests et documents seulement, build et tests ciblés, recette en jeu séparée ; commit sans push.
- Validation : Bas depuis `(132,280,16)` atteint la cellule à l'échantillon 6 et verrouille au tick 7. Cinq dialogues, relais observés et naissances des records 1/3/4 aux ticks 1586/1714/2204, puis disparitions. `G240` et contrôle à 2727, fin à l'échantillon 2729 ; aucun F ni latch. Build et 418 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t2297--branche-b-verrouillée-de-la-carte-365-au-pad).

#### 🧪 T2.2.98 — Qualifier l'approche du coffre 6 de la carte 365 après B

- Départ `5ae96f08`. Rejouer B et poursuivre au vrai pad dans le même `ArcRun` après le retour du contrôle et l'écriture réelle de `G240`. Conserver les bancs autonomes B et sud.
- Borner le tronçon ouest à 24 ticks Gauche vers X=180, puis, s'il passe, la remontée selon le terrain et le contrôleur. S'arrêter au premier obstacle ou au contact exclusif sans repositionnement.
- Si prise possible, vérifier le seul F du coffre, l'orientation mesurée et le retour du contrôle. Tests et documents seulement, build et tests ciblés, recette en jeu séparée ; commit sans push.
- Validation : 11 ticks Gauche, 3 Haut+Gauche puis 19 Haut atteignent le seul coffre au tick 2762. Direction 0 contre 2 vers le héros, F legacy `@460/463`, fermeture/contrôle/recul à 2910/2911/2912. `G240` reste posé, aucun temporaire ni renaissance, B reste à `@175` et le F voisin est absent. Build et 419 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t2298--prise-legacy-hors-axe-du-coffre-6-de-la-carte-365-après-b).

#### 🧪 T2.2.99 — Comparer les deux dispatchs du coffre 6 de la carte 365

- Départ `ae320e92`. Comparer les deux prises au vrai pad dans deux builds, avec et sans le seul tuple `365/Entities/6/F:130 → Shared_S009` (`0x09`, mode 0 sans rotation).
- Comparer les traces ordonnées et les états, en masquant le seul F aux ticks 2 et 2762 après preuve de présence legacy et d'absence native. Garder la scène B et le banc autonome intacts.
- Retirer le tuple, reconstruire et vérifier les deux échecs attendus avec l'attente native. Aucun changement de production livré ; recette en jeu séparée et commit sans push.
- Validation : deux empreintes concordantes après vérification du seul F legacy `@460/463` aux ticks 2 et 2762, absent en natif. Après retrait et reconstruction, les deux attentes natives échouent sur ces mêmes instructions ; le banc B autonome reste vert. Build et 419 tests ciblés réussis sans tuple. [Recette en jeu en attente](../../docs/event-entry-census.md#t2299--différentiel-natiflegacy-du-coffre-6-de-la-carte-365).

#### 🧪 T2.2.100 — Porter le seul F du coffre 6 de la carte 365

- Départ `e061fd9a`. Activer seulement `365/Entities/6/F:130 @460 → Shared_S009` (`0x09`, mode 0 sans rotation).
- Comparer les bancs sud et après B dans un seul build (natif par défaut, contretémoin legacy via `ArcRun.ConfigureImmediateDialogueDispatch`) ; exclure seulement le F exact aux ticks 2 et 2762. Garder le banc B autonome.
- Vérifier le retrait de la seule exclusion `365/6` sur l'export, le build et les classes ciblées. Recette en jeu séparée ; commit sans push.
- Validation : build et 419 tests ciblés réussis. Les deux comparaisons permanentes concordent hors du seul F aux ticks 2 et 2762 ; la scène B autonome est préservée. Sur 483 cartes, 30 natifs sur 56 et 26 exclusions exactes. Seule l'approche initiale du coffre 12 de la carte 358 est bornée statiquement, sans essai ni activation. [Procédure et recette en jeu en attente](../../docs/event-entry-census.md#t22100--seul-le-f-du-coffre-6-de-la-carte-365-devient-natif).

#### 🧪 T2.2.101 — Qualifier la première approche legacy du coffre 12 de la carte 358

- Départ `d564655e`. Depuis la pose locale `(180,136,16)`, tenir Haut au plus 18 ticks et s'arrêter au premier contact exclusif, verrou ou obstacle.
- Distinguer les deux B, leurs sites de naissance statiques et les acteurs réellement observés. Vérifier la prise legacy seule si le contact le permet ; sinon borner le premier blocage, sans poursuivre les scènes.
- Garder la demande d'arrivée depuis 220 distincte de la pose du banc et du chargement réel. Tests et documents seulement, build et sélection ciblée, recette en jeu séparée ; commit sans push.
- Validation : deux ticks Haut donnent le contact exclusif sans verrou, puis F legacy `@440/443` au tick 2. `MenuOpen` sans `MessageBox`, direction 0 déjà alignée, fermeture/contrôle/recul à 150/151/152. B global termine à `@306` hors de sa zone ; B local, naissances et F voisins restent non exécutés. Build et 420 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22101--première-prise-legacy-du-coffre-12-de-la-carte-358).

#### 🧪 T2.2.102 — Qualifier la première branche B après l'arrivée demandée vers 358

- Départ `cff8db10`. Garder le banc sud et réutiliser la demande legacy depuis 220 : pose, animation, direction et provenance des flags.
- Reconstruire l'arrivée dans un `ArcRun` distinct si les données suffisent. Au pad seulement, borner la première branche B atteignable et sa scène jusqu'au retour du contrôle ou au premier blocage, sans substitution de pose ni prise du coffre.
- Distinguer traces, acteurs et sites statiques ; ni chargement réel revendiqué, ni autre branche, port ou sauvegarde. Tests et documents seulement, build et sélection ciblée, recette en jeu séparée ; commit sans push.
- Validation : 220 demande `(900,168,32)`, animation/direction 0 ; seuls `G0x0037/0039/003A/003B` sont repris. En 358, B local attend `G0x0038` à `@53`, B global termine à `@306` hors zone et Haut rencontre le terrain à `(900,151,32)` à l'échantillon 11 sans naissance ni verrou. Build et 421 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22102--arrivée-reconstruite-de-220-vers-358-scène-non-déclenchée).

#### 🧪 T2.2.103 — Recenser les producteurs du flag G0x0038 requis sur 358

- Départ `78d0f2e6`. Décoder hors ligne les frontières d'instructions depuis les entrées et dépendances recensées, d'abord autour de 220/358, puis dans le corpus indexé si nécessaire.
- Distinguer producteurs, lectures, temporaires, code non relié et effets non couverts. Borner un trajet amont seulement si les préconditions sont établies.
- Reproduire le relevé sans publier l'export ni le rapport brut. Documents seulement, un commit sans push ; recette en jeu séparée.
- Validation : quatre mises à 1 reliées sur 357/359, aucune sur 220/358 dans les chemins décodés. Les dix sites, dont deux pour `T0x8038` sur 93, sont reproduits sur 483 cartes. Le retour 359→357 peut consommer `G0x0038` ; son arrivée posé sur 358 n'est pas prouvée. [Relevé et recette en jeu en attente](../../docs/event-entry-census.md#t22103--producteurs-et-consommateurs-de-g0x0038).

#### 🧪 T2.2.104 — Qualifier le producteur de G0x0037 sur la carte 221

- Départ `56677482`. Décoder `221/Entities/2/C:129 @324`, son accès, le propriétaire et les relais, en distinguant le départ `@307`.
- Rejouer au pad depuis une arrivée justifiée seulement si les préconditions suffisent. Mesurer l'écriture et la sortie, ou documenter le premier prérequis manquant, sans substitution ni autre scène.
- Préserver les bancs 220/358, sans départ vers 357/359 ni essai de G0x0038. Tests et documents si le parcours est exerçable, sinon documents seuls ; recette en jeu séparée et commit sans push.
- Validation : arrivée est reconstruite d'après `219/Portals/8`, sans déclencher le portail. Contact 2 au pad, Carré, puis Oui/Non aux deux choix ; `C @324` écrit le bit jusque-là clair au tick 913, `@334` rend le contrôle au tick 914 et Bas déplace le héros. Ni départ `@307` ni transfert éprouvé. Build et 7 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22104--écriture-de-g0x0037-sur-la-carte-221).

#### 🧪 T2.2.105 — Qualifier une sortie de 221 après le refus

- Départ `4bf34ab5`. Distinguer les sorties de l'export du départ `C @307` réservé à Oui ; retenir au plus une sortie justifiée par sa destination et ses conditions.
- Rejouer le producteur et poursuivre dans le même `ArcRun` au pad si une sortie est établie, sans charger une autre carte. Mesurer le flag à la demande ou borner le premier obstacle.
- Garder le banc producteur autonome. Tests et documents si le parcours est exerçable, sinon documents seuls ; recette en jeu séparée et commit sans push.
- Validation : sans réinitialiser le banc après `C @324`, Bas/Gauche/Bas atteint `221/Portals/1` ; demande vers 219 `(60,360,0)`, animation `0x36`, direction/effet 0 à l'échantillon 1066, `G0x0037` encore posé. Aucun chargement, ni départ `@307`, ni trajet vers 357/359 exercé. Build et 8 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22105--sortie-de-221-après-le-refus).

#### 🧪 T2.2.106 — Borner le retour par 219 vers le portail de 220

- Départ `fb27b29a`. Reprendre la demande effective du portail 1 de 221 et seulement ses persistants mesurés dans un `ArcRun` distinct sur 219.
- Borner au pad le trajet vers le portail 0 et observer les relais, restrictions, premier obstacle ou demande vers 220, sans charger 220.
- Garder les bancs autonomes. Tests et documents si le parcours est exerçable, sinon documents seuls ; recette en jeu séparée et commit sans push.
- Validation : seul `G0x0037` est repris de la demande réelle depuis 221. Sur 219, Droite rencontre son premier obstacle à l'échantillon 110, `(325,360,175)`, sans verrou, contact d'entité ni demande vers 220. Les quatre B observés gèrent l'ambiance et ne bloquent pas le warp. Build et 9 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22106--premier-obstacle-sur-219-après-le-retour-de-221).

#### 🧪 T2.2.107 — Mesurer le détour sud sur 219

- Départ `536e723e`. Garder le banc du premier obstacle autonome et reproduire son état dans le banc de continuation, sans changer l'arrivée ni les entrées.
- Au même `ArcRun`, tenir Bas au plus 14 ticks, jusqu'au centre de la rangée 23 ou au premier obstacle, verrou ou contact. Si le détour passe, borner une seule continuation est par le terrain ; sinon s'arrêter.
- Mesurer les permissions, les relais et `G0x0037`, sans autre carte. Tests par classes et documents seulement ; recette en jeu séparée et commit sans push.
- Validation : Bas atteint la rangée 23 en 11 ticks, sans obstacle ; Droite rencontre son premier pas écourté 139 ticks plus tard à `(661,377.8046875,160)`. `G0x0037` reste seul posé, sans verrou ni demande de portail. Build et 10 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22107--détour-sud-et-second-obstacle-sur-219).

#### 🧪 T2.2.108 — Qualifier la demande du portail de 219 après le second obstacle

- Départ `66342a3f`. Vérifier d'abord l'empreinte, les hauteurs et les pentes au moyen du champ de collision et de l'export.
- Si un trajet local complet est justifié, tenter une seule continuation au pad dans le même `ArcRun` et mesurer le premier arrêt. Sinon, documenter le prérequis manuel et garder 358/12 exclu.
- Aucun chargement de 220, port ou changement de production. Tests ciblés si le trajet est exercé ; un commit sans push.
- Validation : les quatre enveloppes sont plates et marchables selon le champ de collision. Gauche/Bas/Droite/Haut et un tick neutre donnent la demande réelle vers 220 à l'échantillon 348, `G0x0037` encore posé, sans chargement. Build et 11 tests ciblés réussis ; 358/12 reste exclu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22108--demande-de-220-par-le-portail-0-de-219).

#### 🧪 T2.2.109 — Borner le relais de 220 après la demande de 219

- Départ `53af2c50`. Rejouer le producteur de 221 et la demande de `219/Portals/0`, puis reconstruire l'arrivée en 220 avec ses seuls persistants observés.
- Si le terrain le permet, atteindre au pad le B de 220 et suivre ses relais jusqu'à la demande vers 358 ou au premier obstacle, sans substitution ni autre prise.
- Garder les bancs autonomes. Tests ciblés et documents si le trajet est exercé, sinon documents seuls ; recette en jeu séparée et commit sans push.
- Validation : arrivée réelle demandée puis reconstruite dans la salle ouest. B local verrouille et pose `T0x8000` ; à l'échantillon 289, le record 0 bute sur le héros dans `C @177` et B attend encore `G0x0036 @64`. `G0x0037` seul persiste ; ni naissance `@76`, ni relais `T0x8003`, ni demande `@105`. Build et 12 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22109--premier-blocage-sur-220-depuis-le-portail-de-219).

#### 🧪 T2.2.110 — Qualifier la reprise du relais ouest sur 220

- Départ `e7c2769e`. Garder le banc du premier contact autonome ; vérifier la sémantique du déplacement `B @53` et de l'attente `C @177` avant de borner une seule reprise depuis la même arrivée reconstruite.
- Rejouer le producteur de 221 et la demande de `219/Portals/0`. Observer la reprise ou son premier obstacle sans injection ni déplacement imposé sous verrou ; ne pas exercer le relais est, le coffre ou la demande vers 358.
- Tests ciblés si le trajet est exercé ; recette en jeu séparée et un commit sans push ni changement de production.
- Validation : une seule entrée décalée de 26.8125 px avant le verrou. `C @177` atteint sa distance, ouvre `M220_S000 @185` et pose `G0x0036 @213` ; `B @67` rend le contrôle avec `G0x0037` conservé. Arrêt sans relais est, coffre ni demande de 358. Build et 13 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22110--reprise-du-relais-ouest-sur-220-par-la-colonne-14).

#### 🧪 T2.2.111 — Borner le passage vers la salle est de 220 après la scène ouest

- Départ `8a954a8e`. Conserver les bancs autonomes et poursuivre le même `ArcRun` après l'arrivée reconstruite de 219 et la restitution `B @67`, avec `G0x0036` réellement écrit.
- Borner au pad le trajet jusqu'au relais du record 3. Observer la naissance, le contact automatique, les écritures et la demande de 358, ou le premier obstacle, sans injection, chargement de 358 ni prise de coffre.
- Tests ciblés si le trajet est exercé ; recette en jeu séparée et un commit sans push ni changement de production.
- Validation : dans le même `ArcRun`, Gauche/Bas/Gauche mène à `220/Portals/2`, qui demande de recharger 220 à `(876,376,0)` avec `G0x0036` et `G0x0037`. Arrêt sur la demande au premier changement de monde requis, sans la consommer. B est, record 3 et départ vers 358 non atteints. Build et 14 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22111--demande-du-portail-interne-de-220).

#### 🧪 T2.2.112 — Qualifier le relais est depuis l'arrivée interne de 220

- Départ `0bc4269a`. Rejouer la demande de `220/Portals/2`, puis reconstruire son arrivée exacte dans un `ArcRun` distinct avec les seuls persistants observés.
- Mesurer ce que déclenche l'arrivée puis suivre au pad le record 3 jusqu'à la demande de 358 ou au premier obstacle, sans injection, chargement de 358 ni prise de coffre.
- Conserver les bancs autonomes. Tests ciblés si le trajet est exercé ; recette en jeu séparée et un commit sans push ni changement de production.
- Validation : l'arrivée reconstruite déclenche `B @72/73/76/78` au premier tick. Le pad rejoint le record 3, dont le F automatique pose `T0x8003`. `B @96/99/102` écrit `G0x0039/003A/003B`, puis `@105` demande 358 `(900,168,32)`, animation/direction/effet 0, avec `G0x0036/0037` conservés et `G0x0038` clair. Arrêt sans charger 358. Build et 15 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22112--demande-de-358-depuis-le-portail-interne-de-220).

#### 🧪 T2.2.113 — Borner l'accès au portail de 358 depuis l'arrivée de 220

- Départ `f1c6bf62`. Rejouer la demande `220/B @105` issue de la progression 221/219/220, puis reprendre l'arrivée exacte sur 358 dans un banc distinct avec ses seuls persistants mesurés.
- Vérifier les B observables et borner au plus une route au portail 0 par le relief et l'empreinte du héros, sans répéter la prise nord de T2.2.102. Si aucune route continue ne se justifie, consigner le prérequis manuel.
- Aucun coffre, chargement de 357, injection ou changement de production. Tests ciblés si le trajet est exercé ; recette en jeu séparée et un commit sans push.
- Validation : arrivée reconstruite avec `G0x0036/0037/0039/003A/003B` seuls. La route sud bornée par le terrain s'arrête au contact du record 0 à l'échantillon 22, sans demande de portail. B local attend toujours `G0x0038`, B global a terminé hors zone. Build et 16 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22113--premier-contact-sur-le-trajet-sud-de-358).

#### 🧪 T2.2.114 — Borner le dégagement de Jess sur 358

- Départ `4d2b6b7c`. Garder le banc du premier contact et borner une seule variante avant le pad avec les deux volumes et le champ de collision.
- Rejouer la vraie demande de 220 et l'arrivée exacte sur 358. Si la variante est justifiée, l'exercer sans injection ni interaction jusqu'au premier obstacle ou à la demande du portail interne, sans charger l'arrivée.
- Tests ciblés si le trajet est exercé ; recette en jeu séparée et un commit sans push ni changement de production. Le coffre 358/12 reste exclu.
- Validation : le décalage en rangée 11 contourne le record 0 sans contact. Arrêt au premier pas écourté sur le bord du portail 2 à l'échantillon 199, `(949,367.875,0)` ; le bit trou apparaît à cet arrêt, sans demande ni changement de persistants. Accès par cette route non qualifié au-delà de cet échantillon. Build et 17 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22114--de-jess-au-bord-du-portail-interne-de-358).

#### 🧪 T2.2.115 — Vérifier la demande interne puis le portail ouest de 358

- Départ `ab7266c2`. Garder le banc du bord autonome. Rejouer le contournement jusqu'à l'échantillon 199, puis observer exactement un tick de plus avec Droite maintenue.
- Si le portail 2 arme une demande, mesurer tous ses paramètres et reprendre uniquement cette arrivée et ses persistants dans un `ArcRun` distinct si une seule route bornée vers le portail 0 est justifiée. Arrêter à la première demande ou au premier obstacle.
- Aucun coffre, ni chargement de 357, injection, port ou changement de production. Tests ciblés, recette en jeu séparée et un commit sans push.
- Validation : Droite maintenue arme le portail 2 à l'échantillon 200 vers 358 `(276,344,0)`. Dans l'`ArcRun` distinct, l'adoption relève Z à 47 et le pad atteint le portail 0 à l'échantillon 180 : première demande vers 357 `(732,424,0)` avant l'écourtement du pas du même tick. Les cinq persistants mesurés restent inchangés, sans `G0x0038`. Build et 19 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22115--demande-interne-et-portail-ouest-de-358).

#### 🧪 T2.2.116 — Borner le portail de 357 vers 359

- Départ `573177dc`. Garder les bancs autonomes, rejouer la demande de `358/Portals/0` et reconstruire seulement son arrivée mesurée sur 357 et ses cinq persistants.
- Observer A/B/C et les conditions du record 0 sans injection. Borner une seule route par la géométrie et l'empreinte vers `357/Portals/1` ; au pad, arrêter à la première demande ou au premier obstacle, sans charger 359.
- Tests ciblés si le trajet est exercé ; recette en jeu séparée et un commit sans push ni changement de production.
- Validation : l'arrivée reconstruite de 358 est adoptée à Z160. Au deuxième échantillon sous Gauche, `357/Entities/11/C @1513` verrouille le contrôle ; c'est le premier obstacle, sans collision ni demande. Le record 0 s'est désactivé au tick précédent (`G0x0022/0038` clairs), et les cinq persistants sont préservés. Build et 20 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22116--premier-verrou-sur-357-depuis-le-portail-ouest-de-358).

#### 🧪 T2.2.117 — Qualifier le relais du record 11 sur 357

- Départ `bb369d95`. Garder le banc du premier verrou et rejouer la demande de `358/Portals/0`, l'arrivée reconstruite sur 357 et le verrou de `357/Entities/11/C @1513`.
- Décoder les attentes, dialogues et relais du C. Exercer seulement leurs entrées légitimes avec des budgets bornés, jusqu'au premier prérequis bloquant ou jusqu'à l'écriture `G0x05FC @1682` et la restitution du contrôle `@1685`.
- Si le contrôle revient, mesurer la pose et les persistants et borner géométriquement la reprise vers `357/Portals/1`, sans jouer ce trajet. Tests ciblés, recette en jeu séparée et un commit sans push ni changement de production.
- Validation : quatre dialogues fermés au pad, `G0x05FC @1682` puis contrôle rendu `@1685` au tick 1427, héros en `(730.171875,432.125,160)` et six persistants exacts. La reprise géométrique est bornée, mais `B @909` a effacé le bit sol du portail 1 : aucune prise de portail exercée. Build et 21 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22117--restitution-du-contrôle-par-le-record-11-sur-357).

#### 🧪 T2.2.118 — Délimiter les prérequis du portail 357/1 et de la branche directe 217

- Départ `66876932`. Confirmer le désarmement `357/B @909` et le réarmement `357/C @938` aux frontières décodées, sans rejouer le trajet.
- Examiner seulement l'entrée `217/B:129 @150` vers le B global de 358 : propriétaire, producteur de `T0x8064`, relais et géométrie d'une première approche au pad si justifiable. Distinguer du B local de 358 et du coffre exclu.
- Documentation seule, recette en jeu en attente et un commit sans push. Ne livrer ni parcours, ni port, ni outil, ni export.
- Validation : les branches des trois tests de B convergent sur `@909` ; `C @938` dépend du record 0 actif, de `G0x0022` clair et de `G0x0038`. Sur 217, le F de Meia déclenche son C, qui pose `T0x8064`. Approche locale bornée conditionnellement à une arrivée réelle du portail interne ; demande `@150` et entrée dans le B global de 358 statiques, distinctes de l'attente du B local. [Recette en jeu en attente](../../docs/event-entry-census.md#t22118--conditions-du-portail-3571-et-entrée-directe-depuis-217).

#### 🧪 T2.2.119 — Qualifier une première prise legacy hors de la chaîne de 358

- Départ `8f2ff008`. Garder 358/12 exclu et sa recette ouverte : 357 ne fournit pas `G0x0038` et 217 vise le B global de 358. Ne rejouer ni 217 ni 357.
- Comparer les exclusions exactes et retenir un propriétaire chargé dont l'approche peut être bornée sur l'export, sans dépendance de naissance ou transition non prouvée si possible. Fixer la pose candidate et le budget avant essai.
- Avant essai : retenir `16/Entities/4/F:131 @576`, hors chaîne et sans A/C de record. Depuis `(246,824,16)`, Droite traverse six cellules plates de l'empreinte vers le flanc ouest ; le panneau 3 n'offre pas cette approche ouest, et `253/7` est dans une zone B qui verrouille et fait naître des acteurs sur un état vierge. Arrêter Droite au premier contact ou obstacle, au plus 18 ticks ; 600 ticks au plus pour la page unique sous Carré, puis un tick neutre et un de recul.
- Exercer uniquement la première prise au pad sans injection après l'arrivée ; distinguer contact, F, dialogue et retour du contrôle des dépendances seulement statiques. Tests ciblés et build si le parcours est exercé ; recette en jeu séparée et un commit sans port, changement de production ni push.
- Validation : contact exclusif sur 16/4 à l'échantillon 5, F `@576/@579`, `Shared_S041_p0` en `MenuOpen` seul, direction 0 inchangée et contrôle libre à la fermeture (101). `T0x80B5` vient du A de l'interrupteur, pas du panneau. Build et 27 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22119--première-lecture-legacy-du-panneau-4-de-la-carte-16).

#### 🧪 T2.2.120 — Comparer les deux dispatchs du panneau 4 de la carte 16

- Départ `8b6fe933`. Rejouer la même prise ouest et comparer les traces ordonnées et les états à chaque échantillon dans deux vrais builds. N'essayer que le tuple `16/Entities/4/F:131 → Shared_S041` (`0x29`, mode 0 sans rotation).
- Prouver la présence legacy et l'absence native des deux seuls événements masqués au tick 5 ; conserver en comparaison les A/B/C et les effets mesurés. Examiner le reste des branches sur les frontières décodées, sans les forcer ni étendre le parcours.
- Retirer le tuple avant commit, reconstruire et faire échouer explicitement l'attente native. Garder les 26 exclusions et 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : les deux empreintes concordent (trace ordonnée et 104 états), seuls les deux F du tick 5 sont masqués. B `@220` reste dans l'attente : sa sortie et les branches actives ne sont pas couvertes. Après retrait, l'attente native échoue sur les F `@576/@579`, puis build et 27 tests ciblés réussissent en legacy. [Recette en jeu en attente](../../docs/event-entry-census.md#t22120--différentiel-natiflegacy-du-panneau-4-de-la-carte-16).

#### 🧪 T2.2.121 — Activer seulement le panneau 4 de la carte 16

- Départ `4490b0cd`. Activer uniquement `16/Entities/4/F:131 → Shared_S041` et supprimer sa seule exclusion. Recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les visites ouest dans un seul build : natif par défaut et contretémoin legacy via le réglage de test existant, sans variable. Masquer seulement les deux événements F du tick 5 après preuve de leur présence et de leur absence.
- Après le recul, attendre sans entrée au plus 16 ticks (13 passages estimés avant `@222`, puis trois avant le premier test de zone) ; s'arrêter au premier résultat sur `G0x01C6` sans chercher les branches actives. Build et tests ciblés, recette en jeu séparée et un commit sans push.
- Validation : 120 états et traces concordent hors des deux F au tick 5. B passe à `@222` au tick 115 puis efface `G0x01C6` déjà clair au tick 118 ; arrêt à 119. Build et 329 tests ciblés réussis. Sur 483 cartes, 31 natifs sur 56 et 25 exclusions exactes ; 358/12 reste exclu. Seule l'approche sud de 16/3 est bornée, non exercée. [Recette en jeu en attente](../../docs/event-entry-census.md#t22121--seul-le-f-du-panneau-4-de-la-carte-16-devient-natif).

#### 🧪 T2.2.122 — Qualifier la première lecture legacy du panneau 3 de la carte 16

- Départ `c00178d5`. Depuis `(276,287,64)`, tenir Haut au plus 18 ticks jusqu'au premier contact, verrou ou obstacle, sans injection après l'arrivée.
- Si prise possible, observer uniquement `16/Entities/3/F:130 @572`, son dialogue et la reprise au pad. Distinguer les A/B exécutés des branches statiques et préserver le différentiel du panneau 4. Si le contact est aligné, borner au plus une approche hors axe sans la jouer.
- Tests/docs uniquement. Garder les 25 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : contact H2 exclusif à 6, F `@572/@575`, `Shared_S040_p0` avec `MenuOpen` seul, contrôle libre à la fermeture 95. Direction 0 déjà alignée ; une pose décalée de 6 px vers l'est est bornée, non jouée. `T0x80B5` est posé par A et `B @220` reste dans l'attente. Build et 27 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22122--première-lecture-legacy-du-panneau-3-de-la-carte-16).

#### 🧪 T2.2.123 — Qualifier la lecture hors axe du panneau 3 de la carte 16

- Départ `4c28d8cf`. Garder les bancs autonomes de 16/4 et de 16/3 aligné. Exercer seulement la pose hors axe `(282,287,64)`, Haut au plus 18 ticks, sans injection après l'arrivée.
- Mesurer le premier contact ou obstacle, puis, si possible, la direction avant Carré, le F legacy, la page, les bits de contrôle et le recul. Prolonger ce seul banc par une attente neutre, bornée par les passages déjà observés de `B @220`, jusqu'au premier effet de son relais sans chercher les branches actives.
- Tests/docs uniquement ; garder les 25 exclusions dont 358/12. Recette en jeu séparée et un commit sans port ni push.
- Validation : contact exclusif à 6, direction 0 face à une direction calculée `0x1E`, F `@572/@575` et `Shared_S040_p0` en `MenuOpen` seul ; contrôle libre à la fermeture 95. L'attente neutre atteint `@222` au tick 108 et l'effacement de `G0x01C6` déjà clair au tick 111. Build et 28 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22123--lecture-legacy-hors-axe-du-panneau-3-de-la-carte-16).

#### 🧪 T2.2.124 — Comparer les deux dispatchs du panneau 3 de la carte 16

- Départ `b506cffd`. Comparer les prises sud alignée et hors axe dans deux vrais builds ; n'ajouter que temporairement `16/Entities/3/F:130 → Shared_S040` (`0x28`, mode 0 sans rotation).
- Comparer les états à chaque échantillon et les traces ordonnées ; ne masquer que F `@572/@575` au tick 6 après preuve de leur présence exacte en legacy et de leur absence en natif. Garder le différentiel permanent du panneau 4 indépendant de l'attente de test.
- Retirer le tuple, reconstruire et vérifier les deux échecs de l'attente native puis la sélection ciblée avec les 25 exclusions dont 358/12. Recette en jeu séparée ; un commit tests/docs sans port ni push.
- Validation : traces ordonnées et 98 états alignés / 113 hors axe concordent après le seul masque F du tick 6 ; `B @222` puis l'effacement idempotent de `G0x01C6` concordent hors axe. Les deux attentes natives échouent comme prévu après retrait et le banc ouest passe toujours. Build final et 28 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22124--différentiel-natiflegacy-du-panneau-3-de-la-carte-16).

#### 🧪 T2.2.125 — Activer seulement le panneau 3 de la carte 16

- Départ `5e441559`. Activer uniquement `16/Entities/3/F:130 → Shared_S040` et retirer sa seule exclusion. Recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les deux prises sud dans le même build, natif par défaut et contretémoin legacy via le réglage de test existant. Ne masquer que les deux F du tick 6 après preuve de leur présence exacte en legacy et de leur absence en natif ; garder le banc du panneau 4 et l'exclusion 358/12.
- Build et tests ciblés, recette en jeu séparée et un commit sans push. Borner une prochaine qualification à faible dépendance seulement si le relevé le justifie, sans l'exercer.
- Validation : 98 états alignés et 113 hors axe concordent dans le même build, ainsi que les traces hors du seul F cible. Le B hors axe efface `G0x01C6` déjà clair au tick 111. Build et 330 tests ciblés réussis ; 483 cartes, 32/56 natifs et 24 exclusions exactes dont 358/12. Seule une approche vers 16/5 est bornée, non exercée. [Recette en jeu en attente](../../docs/event-entry-census.md#t22125--seul-le-f-du-panneau-3-de-la-carte-16-devient-natif).

#### 🧪 T2.2.126 — Qualifier la lecture legacy du panneau 5 de la carte 16

- Départ `1d03e345`. Depuis la seule pose candidate `(690,383,32)`, tenir Haut au vrai pad jusqu'au premier contact, obstacle ou verrou, sans dépasser `Y=374` ou 18 ticks.
- Si prise possible, mesurer la direction, le F legacy, la page, les bits de contrôle et le recul. Distinguer A/B, naissances, transitions et F voisins ; une seule attente neutre bornée si utile, sans forcer une branche.
- Tests/docs uniquement. Conserver les différentiels de 16/3 et 16/4 et les 24 exclusions, dont 358/12. Recette en jeu séparée et un commit sans port ni push.
- Validation : contact exclusif à 6, direction 0 conservée malgré `0x1E` vers le héros, F `@580/@583` et `Shared_S042_p0` en `MenuOpen` seul. Contrôle libre à 65, recul à 67 ; une attente neutre atteint `@222` au tick 78, puis l'effacement de `G0x01C6` déjà clair au tick 81. Build et 28 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22126--lecture-legacy-hors-axe-du-panneau-5-de-la-carte-16).

#### 🧪 T2.2.127 — Comparer les deux dispatchs du panneau 5 de la carte 16

- Départ `525fbe59`. Comparer la prise sud hors axe dans deux vrais builds ; n'ajouter que temporairement `16/Entities/5/F:132 → Shared_S042` (`0x2A`, mode 0 sans rotation).
- Comparer les états à chaque échantillon et les traces ordonnées ; ne masquer que F `@580/@583` au tick 6 après preuve de leur présence exacte en legacy et de leur absence en natif. Garder les différentiels permanents des panneaux 3 et 4 indépendants de l'attente de test.
- Retirer le tuple, reconstruire et vérifier l'échec de l'attente native puis la sélection ciblée avec les 24 exclusions, dont 358/12. Recette en jeu séparée ; un commit tests/docs sans port ni push.
- Validation : 83 états et traces ordonnées concordent après le seul masque F du tick 6 ; sortie de B à `@222` au tick 78, puis effacement idempotent de `G0x01C6` au tick 81. Seule l'attente native de 16/5 échoue après retrait. Build final et 28 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22127--différentiel-natiflegacy-du-panneau-5-de-la-carte-16).

#### 🧪 T2.2.128 — Activer seulement le panneau 5 de la carte 16

- Départ `3715d5ee`. Activer uniquement `16/Entities/5/F:132 → Shared_S042` et retirer sa seule exclusion. Recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les états et les traces du rejeu sud hors axe dans un seul build : natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 6 après preuve de leur présence exacte en legacy et de leur absence en natif. Préserver les différentiels de 16/3 et 16/4.
- Build et tests ciblés, recette en jeu séparée et un commit sans push. Borner une prochaine qualification à faible dépendance si le relevé le justifie, sans l'exercer.
- Validation : 83 états et traces ordonnées concordent dans le même build hors du seul F cible. Le B atteint `@222` au tick 78, puis efface `G0x01C6` déjà clair au tick 81. Build et 330 tests ciblés réussis ; 483 cartes, 33/56 natifs et 23 exclusions exactes dont 358/12. Seule une pose vers 12/1 est bornée, non exercée. [Recette en jeu en attente](../../docs/event-entry-census.md#t22128--seul-le-f-du-panneau-5-de-la-carte-16-devient-natif).

#### 🧪 T2.2.129 — Qualifier la lecture legacy du panneau 1 de la carte 12

- Départ `f2015fb3`. Depuis la seule pose candidate `(186,367,96)`, tenir Haut au vrai pad jusqu'au premier contact, obstacle ou verrou, sans dépasser `Y=358` ou 18 ticks.
- Si prise possible, mesurer la direction, le F legacy, la page, les bits de contrôle et le recul. Distinguer les sept B et leurs effets mesurés, les autres traces et les naissances visant les records 0 et 19, sans forcer une branche.
- Tests/docs uniquement. Préserver les différentiels de la carte 16 et les 23 exclusions, dont 358/12. Recette en jeu séparée et un commit sans port ni push.
- Validation : contact exclusif à 6, direction 0 conservée malgré `0x1E`, F `@832/@835` avec `Shared_S034_p0` en `MenuOpen` seul, contrôle libre à 71 et recul à 73. Sept B visités sans trace A ; `G0x0585` effacé alors que déjà clair, six demandes audio dégradées, ni naissance ni transition. Build et 28 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22129--lecture-legacy-hors-axe-du-panneau-1-de-la-carte-12).

#### 🧪 T2.2.130 — Comparer les deux dispatchs du panneau 1 de la carte 12

- Départ `89d365ca`. Comparer la prise sud hors axe dans deux vrais builds ; n'ajouter que temporairement `12/Entities/1/F:129 → Shared_S034` (`0x22`, mode 0 sans rotation).
- Comparer les états et les traces ordonnées en ne masquant que le F `@832/@835` au tick 6 après preuve de sa présence exacte en legacy et de son absence en natif. Attendre une seule fois après le recul jusqu'à la pause suivant `B @328`, dans la limite des passages manquants.
- Retirer le tuple, reconstruire et vérifier l'échec de l'attente native puis la sélection ciblée, dont les différentiels de la carte 16 et les 23 exclusions. Recette en jeu séparée ; un commit tests/docs sans port ni push.
- Validation : 86 états et traces ordonnées concordent après le seul masque F du tick 6. Une attente neutre de 12 ticks atteint la pause `@330` au tick 84 sans poursuivre la branche. Seule l'attente native de 12/1 échoue après retrait. Build final et 28 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22130--différentiel-natiflegacy-du-panneau-1-de-la-carte-12).

#### 🧪 T2.2.131 — Activer seulement le panneau 1 de la carte 12

- Départ `733c62fa`. Activer uniquement `12/Entities/1/F:129 → Shared_S034` et retirer sa seule exclusion. Recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les états et les traces du rejeu sud hors axe dans un seul build : natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 6 après preuve de leur présence exacte en legacy et de leur absence en natif. Préserver les différentiels de la carte 16.
- Build et tests ciblés, recette en jeu séparée et un commit sans push. Borner une prochaine qualification à faible dépendance si le relevé le justifie, sans l'exercer.
- Validation : 86 états et traces ordonnées concordent dans le même build après le seul masque F du tick 6 ; la pause B `@330` est atteinte au tick 84. Build et 330 tests ciblés réussis ; 483 cartes, 34/56 natifs et 22 exclusions exactes dont 358/12. Seule une pose vers 12/2 est bornée, non exercée. [Recette en jeu en attente](../../docs/event-entry-census.md#t22131--seul-le-f-du-panneau-1-de-la-carte-12-devient-natif).

#### 🧪 T2.2.132 — Qualifier la lecture legacy du panneau 2 de la carte 12

- Départ `bed2612e`. Depuis la seule pose candidate `(955,558,96)`, tenir Gauche au vrai pad jusqu'au premier contact, obstacle ou verrou, sans dépasser `X=944` ou 18 ticks.
- Si prise possible, mesurer la direction, le F legacy, la page, les bits de contrôle et le recul. Distinguer les traces A/B/C et notamment les bandes de `@132/@468`, les demandes audio et les sites dynamiques. Une seule attente neutre bornée si utile, sans forcer une branche.
- Tests/docs uniquement. Préserver les différentiels de 12/1 et de la carte 16, les 22 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : cinq pas libres jusqu'à `X=944.03125`, sans contact ni verrou ; un pas de plus sortirait du corridor. Pas de prise, recul ou attente supplémentaires. Les bandes B `@132/@468` déclenchent les demandes dégradées `@142/@145` et `@478/@481`, sans naissance ni transition. Build et 28 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22132--lapproche-est-du-panneau-2-de-la-carte-12-atteint-sa-limite-sans-contact).

#### 🧪 T2.2.133 — Mesurer la portée de collision du panneau 2 de la carte 12

- Départ `0c5faa24`. Garder le banc de la borne `X=944`. Mesurer les volumes runtime et le champ après les cinq pas libres, sans nouvelle entrée pad.
- Prolonger la même prise seulement si la sonde et l'empreinte justifient une borne. S'arrêter au premier contact exclusif, obstacle ou verrou ; si contact, mesurer la lecture legacy et la reprise.
- Préserver les bancs natifs de 12/1 et 16 et les 22 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : volumes runtime et empreinte complète vérifiés ; le sixième pas s'arrête au contact exclusif à `X=944`, à 0.03125 px de la borne précédente. F legacy `@836/@839`, page `Shared_S035_p0`, direction 0 contre `0x19`, fermeture à 86 et recul à 88. Sept B, C `@780`, six demandes audio dégradées et aucune naissance ni transition. Build et 29 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22133--un-pas-borné-atteint-le-panneau-2-de-la-carte-12).

#### 🧪 T2.2.134 — Comparer les deux dispatchs du panneau 2 de la carte 12

- Départ `f78bfdb8`. Rejouer la prise est hors axe dans deux vrais builds ; ajouter temporairement le seul tuple `12/Entities/2/F:130 → Shared_S035` (`0x23`, mode 0 sans rotation).
- Comparer les états et les traces ordonnées en ne masquant que `F @836/@839` au tick 6, après constat de la paire exacte en legacy et de son absence en natif. Garder la prise bornée et les mêmes chemins A/B/C, effets et limites.
- Retirer le tuple, reconstruire et vérifier l'échec de l'attente native puis la sélection ciblée, dont le banc `X=944`, les différentiels de 12/1 et 16 et les 22 exclusions. Recette en jeu séparée ; un commit tests/docs sans port ni push.
- Validation : 89 états et traces ordonnées concordent après le seul masque `F @836/@839` au tick 6. Après retrait, seul le garde natif de 12/2 échoue sur cette paire ; build final et 29 tests ciblés réussis en legacy, dont les 22 exclusions. [Recette en jeu en attente](../../docs/event-entry-census.md#t22134--différentiel-natiflegacy-du-panneau-2-de-la-carte-12).

#### 🧪 T2.2.135 — Activer seulement le panneau 2 de la carte 12

- Départ `d4ab9422`. Activer uniquement `12/Entities/2/F:130 → Shared_S035` (`0x23`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les traces ordonnées et tous les états de la prise est hors axe dans un seul build : natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 6 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver le banc `X=944` et les différentiels de 12/1 et 16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; borner une prochaine qualification à faible dépendance si justifié, sans l'exercer.
- Validation : 89 états et traces ordonnées concordent dans le même build après le seul masque `F @836/@839` au tick 6. Build et 331 tests ciblés réussis ; 483 cartes, 35/56 natifs et 21 exclusions exactes dont 358/12. Seule une prise sud de 15/3 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22135--seul-le-f-du-panneau-2-de-la-carte-12-devient-natif).

#### 🧪 T2.2.136 — Qualifier la prise sud du panneau 3 de la carte 15

- Départ `28cc286c`. Depuis `(834,384,112)`, mesurer les volumes runtime et le pas maximal avant le pad. Vérifier tout le balayage avant de valider la borne du pas entier, y compris s'il dépasse `Y=373`.
- Au vrai pad Haut, sept ticks au plus jusqu'au premier contact exclusif, obstacle ou verrou. Si contact, mesurer directions, F legacy, latch, menu, fermeture et recul ; relever les chemins A/B/C et les naissances réellement observées, sans les forcer.
- Tests/docs uniquement. Préserver les bancs natifs 12 et 16 et les 21 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : balayage entier vérifié jusqu'à `Y=372.625`, contact exclusif au septième pas à `Y=375`, F legacy `@1056/@1059`, direction 0 contre `0x02`, fermeture à 90 et recul à 92. Naissance du record 8 et effet de carte observés ; aucun des sites `@93/@95/@97/@99/@921` n'est atteint. Build et 332 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22136--la-prise-sud-du-panneau-3-de-la-carte-15-atteint-le-contact).

#### 🧪 T2.2.137 — Comparer les deux dispatchs du panneau 3 de la carte 15

- Départ `c6bfbfe7`. Rejouer la prise sud dans deux vrais builds ; ajouter temporairement le seul tuple `15/Entities/3/F:132 → Shared_S038` (`0x26`, mode 0 sans rotation).
- Comparer les états, dont le réservoir d'effets, et les traces ordonnées en ne masquant que `F @1056/@1059` au tick 7, après preuve de leur présence exacte en legacy et de leur absence en natif.
- Retirer le tuple, reconstruire et vérifier l'échec de l'attente native puis la sélection ciblée, dont les bancs natifs 12 et 16 et les 21 exclusions dont 358/12. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : 93 états et traces ordonnées concordent après le seul masque `F @1056/@1059` au tick 7, y compris la naissance du record 8, l'état de l'effet de carte et `G0x0583`. Après retrait, seul le garde natif de 15/3 échoue sur la paire ; build final et 332 tests ciblés réussis, dont les 21 exclusions. [Recette en jeu en attente](../../docs/event-entry-census.md#t22137--différentiel-natiflegacy-du-panneau-3-de-la-carte-15).

#### 🧪 T2.2.138 — Activer seulement le panneau 3 de la carte 15

- Départ `a3fd344a`. Activer uniquement `15/Entities/3/F:132 → Shared_S038` (`0x26`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les traces ordonnées et tous les états de la prise sud dans un seul build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver les bancs natifs 12 et 16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; borner une prochaine qualification à faible dépendance si justifié, sans l'exercer.
- Validation : 93 états et traces ordonnées concordent dans le même build après le seul masque `F @1056/@1059` au tick 7, y compris naissance 8, effet de carte et `G0x0583`. Build et 331 tests ciblés réussis ; 483 cartes, 36/56 natifs et 20 exclusions exactes dont 358/12. Seule une prise sud de 8/20 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22138--seul-le-f-du-panneau-3-de-la-carte-15-devient-natif).

#### 🧪 T2.2.139 — Qualifier la prise sud du panneau 20 de la carte 8

- Départ `3405979e`. Depuis `(870,448,96)`, mesurer les volumes runtime et le pas maximal avant le pad, puis valider le balayage complet. Au vrai pad Haut, sept ticks au plus jusqu'au premier contact, obstacle ou verrou sans sortir de la borne.
- Si contact, mesurer directions, F legacy, latch, menu, fermeture et recul. Relever A/B/C et les effets réels, dont le passage ou non des sites `B @665`, `B @1285` et `C @1397`, sans forcer une branche.
- Tests/docs uniquement. Préserver les bancs natifs 12, 15 et 16 et les 20 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : balayage entier vérifié jusqu'à `Y=436.625`, contact exclusif au septième pas à `Y=439`, F legacy `@1428/@1431`, direction 0 contre `0x02`, fermeture à 89 et recul à 91. Effet de carte et changements `G0x02BC/G0x0582` observés, mais aucune naissance ni transition. Build et 332 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22139--la-prise-sud-du-panneau-20-de-la-carte-8-atteint-le-contact).

#### 🧪 T2.2.140 — Comparer les deux dispatchs du panneau 20 de la carte 8

- Départ `b736ffd9`. Rejouer la prise sud dans deux vrais builds ; ajouter temporairement le seul tuple `8/Entities/20/F:129 → Shared_S026` (`0x1A`, mode 0 sans rotation).
- Comparer les états et les traces ordonnées en ne masquant que `F @1428/@1431` au tick 7, après preuve de leur présence exacte en legacy et de leur absence en natif.
- Retirer le tuple, reconstruire et vérifier l'échec de l'attente native puis la sélection ciblée, dont les bancs natifs 12, 15 et 16 et les 20 exclusions dont 358/12. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : 92 états et 296 instructions ordonnées concordent après le seul masque `F @1428/@1431` au tick 7. Effet de carte, deux flags persistants et 18 demandes audio dégradées concordent, sans naissance ni transition. Après retrait, seul le garde natif de 8/20 échoue sur la paire ; build final et 332 tests ciblés réussis, dont les 20 exclusions. [Recette en jeu en attente](../../docs/event-entry-census.md#t22140--différentiel-natiflegacy-du-panneau-20-de-la-carte-8).

#### 🧪 T2.2.141 — Activer seulement le panneau 20 de la carte 8

- Départ `31c34f1f`. Activer uniquement `8/Entities/20/F:129 → Shared_S026` (`0x1A`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les traces ordonnées et tous les états de la prise sud dans un seul build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver les bancs natifs 12, 15 et 16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; borner une prochaine qualification à faible dépendance si justifié, sans l'exercer.
- Validation : 92 états et traces ordonnées concordent dans le même build après le seul masque `F @1428/@1431` au tick 7, y compris l'effet de carte, les deux flags et les 18 demandes audio dégradées, sans naissance ni transition. Build et 331 tests ciblés réussis ; 483 cartes, 37/56 natifs et 19 exclusions exactes dont 8/21 et 358/12. Seule une prise sud de 8/21 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22141--seul-le-f-du-panneau-20-de-la-carte-8-devient-natif).

#### 🧪 T2.2.142 — Qualifier la prise sud du panneau 21 de la carte 8

- Départ `e313056e`. Depuis `(1014,704,16)`, mesurer les volumes runtime, le pas maximal sur sable et le champ sous le masque live pour tout le balayage avant le pad. Limiter Haut au premier contact exclusif, obstacle, verrou, à la borne vérifiée ou à sept ticks.
- Sans pose alternative ni injection. Si contact, relever directions, F legacy, latch, menu, fermeture et recul. Tracer A/B/C et les effets réels sans extrapoler depuis 8/20, dont les sites `@665/@1285/@1397`, les naissances et les demandes audio.
- Tests/docs uniquement. Préserver le différentiel 8/20, les bancs natifs 12, 15 et 16 et les 19 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : champ live vérifié sur le balayage entier, pas de `0.8125 px` sans bottes. Arrêt au septième pas à `Y=698.3125`, à `3.3125 px` du contact, sans latch ni F. Effet de carte, deux flags et 14 demandes dégradées observés, sans naissance ni transition. Build et 332 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22142--la-prise-sud-du-panneau-21-de-la-carte-8-sarrête-avant-le-contact).

#### 🧪 T2.2.143 — Prolonger la prise sud du panneau 21 jusqu'au premier contact

- Départ `cab166d0`. Conserver le témoin à sept pas. Rejouer `(1014,704,16)` et prolonger Haut d'au plus cinq ticks. Vérifier avant le pad le balayage sous masque live jusqu'au pas entier à `Y=694.25` et les volumes, puis revérifier avant de prolonger.
- Sans autre pose ni équipement, s'arrêter au premier contact exclusif, obstacle ou verrou. Si contact, relever F legacy, direction, latch, menu, fermeture et recul, puis les traces A/B/C et les effets observés.
- Tests/docs uniquement. Préserver le différentiel 8/20, les bancs natifs 12, 15 et 16 et les 19 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : balayage entier vérifié jusqu'à `Y=694.25`, contact exclusif au douzième pas à `Y=695`. F legacy `@1432/@1435`, `Shared_S027_p0` sans rotation, fermeture à 112 et recul à 114. Effet de carte, deux flags et 22 demandes dégradées observés, sans naissance ni transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22143--cinq-pas-de-plus-atteignent-le-panneau-21-de-la-carte-8).

#### 🧪 T2.2.144 — Comparer les deux dispatchs du panneau 21 de la carte 8

- Départ `974550f2`. Rejouer la prise sud sur sable dans deux vrais builds ; ajouter temporairement le seul tuple `8/Entities/21/F:130 → Shared_S027` (`0x1B`, mode 0 sans rotation).
- Comparer les états et les traces ordonnées en ne masquant que `F @1432/@1435` au tick 12, après preuve de leur présence exacte en legacy et de leur absence en natif. Aucun autre F natif dans la prise.
- Retirer le tuple, reconstruire et vérifier l'échec de la seule attente native puis la sélection ciblée, dont le témoin à sept pas, le différentiel 8/20, les bancs natifs 12, 15 et 16 et les 19 exclusions dont 358/12. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : 115 états et 401 instructions ordonnées concordent après le seul masque `F @1432/@1435` au tick 12, sans autre F. Après retrait, seul le garde natif de 8/21 échoue sur cette paire ; build final et 333 tests ciblés réussis, dont les 19 exclusions. [Recette en jeu en attente](../../docs/event-entry-census.md#t22144--différentiel-natiflegacy-du-panneau-21-de-la-carte-8).

#### 🧪 T2.2.145 — Activer seulement le panneau 21 de la carte 8

- Départ `318df12f`. Activer uniquement `8/Entities/21/F:130 → Shared_S027` (`0x1B`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les états et les traces ordonnées de la prise prolongée dans un seul build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 12 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver le témoin à sept pas, le différentiel 8/20 et les bancs natifs 12, 15 et 16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; une seule prochaine prise statique si justifiée, sans la rejouer.
- Validation : 115 états et traces ordonnées concordent dans le même build après le seul masque `F @1432/@1435` au tick 12, avec effet de carte, deux flags et 22 demandes audio dégradées. Build et 332 tests ciblés réussis ; 483 cartes, 38/56 natifs et 18 exclusions exactes dont 358/12. Seule une prise sud de 7/7 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22145--seul-le-f-du-panneau-21-de-la-carte-8-devient-natif).

#### 🧪 T2.2.146 — Qualifier la prise sud du panneau 7 de la carte 7

- Départ `11d5feb3`. Rejouer uniquement `(138,144,48)`. Avant le pad, mesurer les volumes, le masque live, le terrain, la vitesse et l'empreinte complète jusque dans le dernier pas entier. Arrêter Haut au premier contact exclusif, obstacle, verrou ou à la borne, sans modifier la pose.
- Si contact, relever F legacy, direction, latch, menu, fermeture et recul. Distinguer les traces A/B/C et les effets observés des branches non exercées, sans injection.
- Tests/docs uniquement. Préserver les bancs natifs 8/20, 8/21 et 12, 15, 16, ainsi que les 18 exclusions dont 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : balayage entier vérifié jusqu'à `Y=132.625`, contact exclusif au septième pas à `Y=135`. F legacy `@1796/@1799`, direction `0` contre `0x1E`, fermeture à 89 et recul à 91. Un A, dix B, deux C, quatre effets au chargement, deux écritures de cellule, `G0x0583/T0x85E7` et 13 demandes dégradées observés, sans naissance ni transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22146--la-prise-sud-du-panneau-7-de-la-carte-7-atteint-le-contact).

#### 🧪 T2.2.147 — Comparer les deux dispatchs du panneau 7 de la carte 7

- Départ `2015fa9d`. Rejouer la prise sud dans deux vrais builds ; ajouter temporairement le seul tuple `7/Entities/7/F:132 → Shared_S023` (`0x17`, mode 0 sans rotation).
- Comparer les états et les traces ordonnées en ne masquant que `F @1796/@1799` au tick 7, après preuve de leur présence exacte en legacy et de leur absence en natif. Aucun autre F natif dans la prise.
- Retirer le tuple, reconstruire et vérifier l'échec de la seule attente native puis la sélection ciblée, dont les bancs natifs 8/20, 8/21 et 12, 15, 16, et les 18 exclusions dont 358/12. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : les deux builds concordent sur 92 états et 568 instructions ordonnées après retrait de la seule paire F au tick 7. Après restauration, seule la garde native 7/7 échoue sur cette paire ; avec l'attente legacy, 333 tests ciblés passent, dont les 18 exclusions exactes. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22147--différentiel-natiflegacy-du-panneau-7-de-la-carte-7).

#### 🧪 T2.2.148 — Activer seulement le panneau 7 de la carte 7

- Départ `056fa7fe`. Activer uniquement `7/Entities/7/F:132 @1796 → Shared_S023` (`0x17`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 92 états et les 568 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver les bancs 8, 12, 15 et 16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 92 états et 568 instructions ordonnées concordent après le seul masque `F @1796/@1799` au tick 7. Build et 332 tests ciblés réussis ; 483 cartes, 39/56 natifs et 17 exclusions exactes dont 7/8 et 358/12. Seule une prise sud de 7/8 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22148--seul-le-f-du-panneau-7-de-la-carte-7-devient-natif).

#### 🧪 T2.2.149 — Qualifier la prise sud du panneau 8 de la carte 7

- Départ `f65d6e51`. Rejouer uniquement `(666,327.5,80)` dans la borne de deux ticks Haut. Avant le pad, vérifier le masque live, le terrain, les volumes, la vitesse et l'empreinte complète jusque dans le dernier pas entier. Arrêter au premier contact exclusif, obstacle, verrou ou à la borne, sans autre pose ni injection.
- Si contact, relever le F legacy `@1800/@1803`, la direction, le latch, le menu, la fermeture, la reprise et le recul. Distinguer traces A/B/C, effets, cellules, flags, demandes audio, naissances et transitions observés des branches non exercées.
- Tests/docs uniquement. Préserver le différentiel 7/7, les bancs 8, 12, 15 et 16 et les 17 exclusions dont 7/8 et 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : empreinte complète vérifiée jusqu'à `Y=324.25`, contact exclusif au premier pas à `Y=327`, F legacy `@1800/@1803` au tick 1, fermeture à 166 et recul à 168. Un A, dix B, deux C, quatre effets au chargement, deux cellules, `G0x0583/T0x85E6` et neuf demandes audio dégradées, sans naissance ni transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22149--la-prise-sud-du-panneau-8-de-la-carte-7-atteint-le-contact).

#### 🧪 T2.2.150 — Comparer les deux dispatchs du panneau 8 de la carte 7

- Départ `28530109`. Rejouer la même prise sud dans deux vrais builds ; ajouter temporairement le seul tuple `7/Entities/8/F:133 @1800 → Shared_S024` (`0x18`, mode 0 sans rotation).
- Comparer chaque état et chaque instruction ordonnée. Vérifier la paire exacte `F @1800/@1803` au tick 1 en legacy et l'absence de tout F en natif avant de masquer seulement cette paire. Aucune autre interaction F native.
- Retirer le tuple et reconstruire ; vérifier l'échec de la seule garde native 7/8, puis la sélection ciblée, dont le différentiel permanent 7/7, les bancs 8/12/15/16 et les 17 exclusions dont 358/12. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : les deux builds concordent sur 169 états et 213 instructions ordonnées après retrait de la seule paire F au tick 1. Après restauration, seule la garde native 7/8 échoue sur cette paire ; avec l'attente legacy, 333 tests ciblés passent, dont les 17 exclusions exactes. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22150--différentiel-natiflegacy-du-panneau-8-de-la-carte-7).

#### 🧪 T2.2.151 — Activer seulement le panneau 8 de la carte 7

- Départ `c656a07f`. Activer uniquement `7/Entities/8/F:133 @1800 → Shared_S024` (`0x18`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 169 états et 213 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 1 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver le différentiel 7/7 et les bancs 8/12/15/16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 169 états et 213 instructions ordonnées concordent après le seul masque `F @1800/@1803` au tick 1. Build et 332 tests ciblés réussis ; 483 cartes, 40/56 natifs et 16 exclusions exactes dont 358/12. Seule une prise sud de 6/34 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22151--seul-le-f-du-panneau-8-de-la-carte-7-devient-natif).

#### 🧪 T2.2.152 — Qualifier la prise sud du panneau 34 de la carte 6

- Départ `ba9a8dc6`. Rejouer uniquement `(150,848,32)` dans la borne de sept ticks Haut. Vérifier avant le pad les volumes, le masque live, le terrain, la vitesse, le balayage complet et l'état du chargement. Arrêter au premier contact exclusif, obstacle, verrou ou à la borne, sans autre pose ni injection.
- Si contact, relever le F legacy `@2424/@2427`, la direction, le latch, le menu, la fermeture, la reprise et le recul. Distinguer traces A/B/C, effets, cellules, flags, demandes audio, naissances et transitions observés des branches non exercées.
- Tests/docs uniquement. Préserver les différentiels 7/7 et 7/8, les bancs 8/12/15/16 et les 16 exclusions dont 6/34 et 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : balayage complet vérifié jusqu'à `Y=836.625`, une naissance distante au chargement sans verrou, contact exclusif au septième pas à `Y=839`. F legacy `@2424/@2427` au tick 7, fermeture à 79 et recul à 81. Pas de A, dix-huit B, trois C, `G0x0128/G0x02BE/G0x0583` et treize demandes dégradées, sans effet, mutation de cellule ou transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22152--la-prise-sud-du-panneau-34-de-la-carte-6-atteint-le-contact).

#### 🧪 T2.2.153 — Comparer les deux dispatchs du panneau 34 de la carte 6

- Départ `380a95c1`. Rejouer la même prise sud depuis `(150,848,32)` dans deux vrais builds ; ajouter temporairement le seul tuple `6/Entities/34/F:133 @2424 → Shared_S021` (`0x15`, mode 0 sans rotation).
- Comparer chaque état et chaque instruction ordonnée, y compris la naissance du record 31. Prouver la paire exacte `F @2424/@2427` au tick 7 en legacy et l'absence de tout F en natif avant de masquer seulement cette paire. Aucune autre interaction F native.
- Retirer le tuple et reconstruire ; vérifier l'échec de la seule garde native 6/34, puis la sélection ciblée, dont les bancs 7/8/12/15/16 et les 16 exclusions dont 358/12. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : les deux builds concordent sur 82 états et 477 instructions ordonnées après retrait de la seule paire F au tick 7, y compris la naissance du record 31. Après restauration, seule la garde native 6/34 échoue sur cette paire ; avec l'attente legacy, 333 tests ciblés passent, dont les 16 exclusions exactes. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22153--différentiel-natiflegacy-du-panneau-34-de-la-carte-6).

#### 🧪 T2.2.154 — Activer seulement le panneau 34 de la carte 6

- Départ `e99ebe61`. Activer uniquement `6/Entities/34/F:133 @2424 → Shared_S021` (`0x15`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 82 états et 477 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver les différentiels 7/7 et 7/8 et les bancs 8/12/15/16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 82 états et 477 instructions ordonnées concordent après le seul masque `F @2424/@2427` au tick 7, naissance distante du record 31 comprise. Build et 332 tests ciblés réussis ; 483 cartes, 41/56 natifs et 15 exclusions exactes dont 358/12. Seule une prise sud de 6/35 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22154--seul-le-f-du-panneau-34-de-la-carte-6-devient-natif).

#### 🧪 T2.2.155 — Qualifier la prise sud du panneau 35 de la carte 6

- Départ `9fbdf975`. Rejouer uniquement `(978,608,176)`, au plus sept ticks Haut. Avant le pad, vérifier le masque live, le terrain, l'empreinte complète, les volumes, la vitesse et la distance au contact. Surveiller les naissances et verrous ; arrêter au premier obstacle, verrou, contact exclusif ou à la borne, sans autre pose ni injection.
- Si contact, relever `F @2428/@2431`, le menu, les directions, le latch, la fermeture, la reprise et le recul. Distinguer les traces, effets, cellules, flags, demandes audio, naissances et transitions observés des branches non exercées.
- Tests/docs uniquement. Préserver le différentiel 6/34, les bancs 7/8/12/15/16 et les 15 exclusions dont 6/35 et 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : balayage complet jusqu'à `Y=596.625`, une naissance distante sans verrou, contact exclusif à `Y=599` au septième pas. F legacy `@2428/@2431` au tick 7, fermeture à 95 et recul à 97. Aucun A, dix-huit B, trois C, `G0x0128/G0x02BC/G0x0582` et quatorze demandes audio dégradées, sans effet, mutation de cellule ou transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22155--la-prise-sud-du-panneau-35-de-la-carte-6-atteint-le-contact).

#### 🧪 T2.2.156 — Comparer les deux dispatchs du panneau 35 de la carte 6

- Départ `74ca9779`. Comparer deux vrais builds de la même prise sud depuis `(978,608,176)` ; ajouter temporairement le seul tuple `6/Entities/35/F:134 @2428 → Shared_S020` (`0x14`, mode 0 sans rotation).
- Comparer les états complets et les instructions ordonnées de la prise, jusqu'au recul. Prouver d'abord la paire `F @2428/@2431` au tick 7 en legacy et l'absence de tout F en natif ; masquer seulement cette paire. Aucune autre interaction F native.
- Retirer le tuple et reconstruire ; vérifier l'échec de la seule garde native 6/35, puis repasser le différentiel 6/34, les bancs 7/8/12/15/16 et les 15 exclusions dont 6/35 et 358/12. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : les deux builds concordent sur 98 états et 417 instructions ordonnées après retrait de la seule paire F au tick 7, naissance distante du record 31 comprise. Après retrait du tuple, la garde native forcée 6/35 échoue seule sur cette paire ; avec l'attente legacy, 333 tests passent dont les 15 exclusions exactes. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22156--différentiel-natiflegacy-du-panneau-35-de-la-carte-6).

#### 🧪 T2.2.157 — Activer seulement le panneau 35 de la carte 6

- Départ `6ec96db7`. Activer uniquement `6/Entities/35/F:134 @2428 → Shared_S020` (`0x14`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 98 états et 417 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver le différentiel 6/34 et les bancs 7/8/12/15/16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 98 états et 417 instructions ordonnées concordent après le seul masque `F @2428/@2431` au tick 7, naissance distante du record 31 comprise. Build et 332 tests ciblés réussis ; 483 cartes, 42/56 natifs et 14 exclusions exactes dont 358/12. Seule une prise sud de 2/29 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22157--seul-le-f-du-panneau-35-de-la-carte-6-devient-natif).

#### 🧪 T2.2.158 — Qualifier la prise sud du panneau 29 de la carte 2

- Départ `05c5d1a4`. Rejouer uniquement `(1210,848,32)`, au plus sept ticks Haut. Vérifier avant le pad le masque live, le terrain, l'empreinte complète, les volumes, la vitesse et la distance au contact. Observer les rochers 18/19/20, leurs mouvements, les naissances et les verrous ; arrêter au premier obstacle, verrou, contact exclusif ou à la borne, sans autre pose ni injection.
- Si contact, relever `F @1388/@1391`, les directions, le latch, le menu, la fermeture, la reprise et le recul. Distinguer traces, effets, cellules, flags, demandes audio, naissances et transitions observés des branches non exercées.
- Tests/docs uniquement. Préserver les différentiels 6/34 et 6/35, les bancs 7/8/12/15/16 et les 14 exclusions dont 2/29 et 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : balayage complet jusqu'à `Y=836.625`, rochers 18/19/20 immobiles, contact exclusif à `Y=839` au septième pas sans verrou. F legacy `@1388/@1391` au tick 7, fermeture à 98 et recul à 100. Quatre A, cinq B et cinq C, un effet de chargement et onze écritures sur six cellules hors du trajet ; aucun changement net de flag, opcode audio, nouvelle entité ou transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22158--la-prise-sud-du-panneau-29-de-la-carte-2-atteint-le-contact).

#### 🧪 T2.2.159 — Comparer les deux dispatchs du panneau 29 de la carte 2

- Départ `1d1c8930`. Comparer deux vrais builds de la même prise sud depuis `(1210,848,32)` ; ajouter temporairement le seul tuple `2/Entities/29/F:130 @1388 → Shared_S022` (`0x16`, mode 0 sans rotation).
- Comparer les états complets et les instructions ordonnées jusqu'au recul. Prouver d'abord la paire `F @1388/@1391` au tick 7 en legacy et l'absence de tout F en natif ; masquer seulement cette paire. Aucune autre interaction F native.
- Retirer le tuple et reconstruire ; vérifier l'échec de la seule garde native 2/29, puis repasser les différentiels 6/34 et 6/35, les bancs 7/8/12/15/16 et les 14 exclusions. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : les deux builds concordent sur 101 états et 197 instructions ordonnées après retrait de la seule paire F au tick 7, effet de chargement et onze écritures de cellules compris. Après retrait du tuple, la garde native forcée 2/29 échoue seule sur cette paire ; avec l'attente legacy, 333 tests passent dont les 14 exclusions exactes. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22159--différentiel-natiflegacy-du-panneau-29-de-la-carte-2).

#### 🧪 T2.2.160 — Activer seulement le panneau 29 de la carte 2

- Départ `6a3fd54f`. Activer uniquement `2/Entities/29/F:130 @1388 → Shared_S022` (`0x16`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 101 états et 197 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve de leur présence exacte en legacy et de leur absence en natif.
- Préserver les bancs 6/7/8/12/15/16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 101 états et 197 instructions ordonnées concordent après le seul masque `F @1388/@1391` au tick 7, effet de chargement et onze écritures de cellules compris. Build et 332 tests ciblés réussis ; 483 cartes, 43/56 natifs et 13 exclusions exactes dont 358/12. Seule une prise sud de 10/99 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22160--seul-le-f-du-panneau-29-de-la-carte-2-devient-natif).

#### 🧪 T2.2.161 — Qualifier la prise sud du panneau 99 de la carte 10

- Départ `265778d8`. Rejouer uniquement `(394,816,0)`, au plus sept ticks Haut. Vérifier avant le pad le masque live, la pente effective, le sol, l'empreinte complète, les volumes, la vitesse et la distance au contact. Observer les naissances et verrous de chargement ; arrêter au premier obstacle, verrou, contact exclusif ou à la borne, sans autre pose ni injection.
- Si contact, relever `F @6780/@6783`, les directions, le latch, le menu, la fermeture, la reprise et le recul. Distinguer traces, effets, cellules, flags, demandes audio, naissances et transitions observés des branches non exercées.
- Tests/docs uniquement, sans toucher aux propriétaires dynamiques de la carte 10. Préserver les différentiels 2/29 et 6/7/8/12/15/16 et les 13 exclusions dont 10/99 et 358/12 ; recette en jeu séparée et un commit sans port ni push.
- Validation : pente effective nulle sur le balayage complet, cinq naissances distantes sans verrou, contact exclusif à `Y=807` au septième pas. F legacy `@6780/@6783` au tick 7, fermeture à 94 et recul à 96. Deux A, vingt-deux B, trois C, trois effets et une écriture hors du trajet, sans changement net de flags, opcode audio ni transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22161--la-prise-sud-du-panneau-99-de-la-carte-10-atteint-le-contact).

#### 🧪 T2.2.162 — Comparer les deux dispatchs du panneau 99 de la carte 10

- Départ `b67c9267`. Comparer deux vrais builds de la prise sud depuis `(394,816,0)` avec, pour seul écart de production temporaire, `10/Entities/99/F:141 @6780 → Shared_S031` (`0x1F`, mode 0 sans rotation).
- Comparer les états complets et les instructions ordonnées jusqu'au recul. Prouver d'abord la paire `F @6780/@6783` au tick 7 en legacy et l'absence de tout F en natif ; masquer seulement cette paire, sans autre F ni modification des propriétaires dynamiques.
- Retirer le tuple et reconstruire ; vérifier l'échec de la seule garde native 10/99, puis repasser les différentiels 2/6/7/8/12/15/16 et les 13 exclusions. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : 97 états et 501 instructions ordonnées concordent après retrait de la seule paire F au tick 7. Après retrait du tuple, la garde native forcée 10/99 échoue seule sur cette paire ; avec l'attente legacy, 333 tests passent dont les 13 exclusions exactes. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22162--différentiel-natiflegacy-du-panneau-99-de-la-carte-10).

#### 🧪 T2.2.163 — Activer seulement le panneau 99 de la carte 10

- Départ `27c85dc6`. Activer uniquement `10/Entities/99/F:141 @6780 → Shared_S031` (`0x1F`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 97 états et 501 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve de leur présence exacte en legacy et de leur absence en natif. Aucun changement des propriétaires dynamiques.
- Préserver les bancs 2/6/7/8/12/15/16. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 97 états et 501 instructions ordonnées concordent après le seul masque `F @6780/@6783` au tick 7, cinq naissances distantes, trois effets et une écriture hors trajet compris. Build et 332 tests ciblés réussis ; 483 cartes, 44/56 natifs et 12 exclusions exactes dont 358/12. Seule une prise sud de 331/99 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22163--seul-le-f-du-panneau-99-de-la-carte-10-devient-natif).

#### 🧪 T2.2.164 — Qualifier la prise sud du panneau 99 de la carte 331

- Départ `c2941fdf`. Rejouer uniquement `(394,816,0)`, au plus sept ticks Haut. Vérifier masque live, pente effective, sol, cellule `0x02`, empreinte balayée, volumes, vitesse, budget, naissances et verrous sans supposer la parité avec 10/99.
- Arrêter au premier obstacle, verrou, contact exclusif ou à la borne. Si contact, relever `F @6780/@6783`, directions, latch, menu, fermeture, reprise et recul ; distinguer la trace observée des branches non exercées. Aucune autre pose ni injection.
- Tests/docs uniquement ; préserver le dispatch natif de 10/99, les autres bancs et les 12 exclusions dont 331/99 et 358/12. Recette en jeu séparée et un commit sans port ni push.
- Validation : la cellule `(16,50)` à `0x02` reste praticable sous le masque live `0x10041`. Cinq naissances distantes sans verrou, contact exclusif à `Y=807` au septième pas, paire F legacy `@6780/@6783` au tick 7, fermeture à 94 et recul à 96. Deux A, vingt-deux B, trois C, trois effets et une écriture hors trajet, sans changement net de flags, opcode audio ni transition. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22164--la-prise-sud-du-panneau-99-de-la-carte-331-atteint-le-contact).

#### 🧪 T2.2.165 — Comparer les deux dispatchs du panneau 99 de la carte 331

- Départ `e5f93911`. Comparer deux vrais builds de la prise sud depuis `(394,816,0)` avec, pour seul écart de production temporaire, `331/Entities/99/F:141 @6780 → Shared_S031` (`0x1F`, mode 0 sans rotation).
- Comparer les états complets et les instructions ordonnées jusqu'au recul, dont `(16,50)` à `0x02` sous `0x10041`. Prouver d'abord la paire `F @6780/@6783` au tick 7 en legacy et l'absence de tout F en natif ; masquer seulement cette paire, sans autre F ni modification des propriétaires dynamiques.
- Retirer le tuple et reconstruire ; vérifier l'échec de la seule garde native 331/99, puis repasser les différentiels 2/6/7/8/10/12/15/16 et les 12 exclusions. Recette en jeu séparée et un commit tests/docs sans port ni push.
- Validation : 97 états et 501 instructions ordonnées concordent après retrait de la seule paire F au tick 7, cellule `0x02`, naissances, effets et écriture hors trajet compris. Après retrait du tuple, la garde native forcée 331/99 échoue seule sur cette paire ; avec l'attente legacy, 333 tests passent dont 10/99 natif et les 12 exclusions. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22165--différentiel-natiflegacy-du-panneau-99-de-la-carte-331).

#### 🧪 T2.2.166 — Activer seulement le panneau 99 de la carte 331

- Départ `089f1eb2`. Activer uniquement `331/Entities/99/F:141 @6780 → Shared_S031` (`0x1F`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 97 états et 501 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve exacte en legacy et de leur absence en natif ; préserver la cellule `0x02` et les propriétaires dynamiques.
- Préserver le différentiel 10/99 et les autres bancs. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 97 états et 501 instructions ordonnées concordent après le seul masque `F @6780/@6783` au tick 7, cellule `0x02`, cinq naissances, trois effets et une écriture compris. Build et 332 tests ciblés réussis ; 483 cartes, 45/56 natifs et 11 exclusions exactes dont 358/12. Seule une prise sud de 19/19 est bornée statiquement, sans rejeu. [Recette en jeu en attente](../../docs/event-entry-census.md#t22166--seul-le-f-du-panneau-99-de-la-carte-331-devient-natif).

#### 🧪 T2.2.167 — Vérifier la prise sud du panneau 19 de la carte 19

- Départ `9879a31a`. Rejouer uniquement `(70,320,64)`, au plus sept ticks Haut. Vérifier masque live, pente effective, sol, empreinte balayée, volumes dont celui du bloc 21, walkability `0x18`, propriété `0x06`, vitesse sans bottes, budget, naissances et verrous.
- Arrêter au premier obstacle, verrou, contact exclusif ou à la borne. Si contact, relever `F @1308/@1311`, directions, latch, menu, fermeture, reprise, recul et effets de la trace ; sinon consigner le premier arrêt ou la distance restante. Aucune autre pose, aucun équipement ni injection.
- Tests/docs uniquement ; préserver les différentiels 10/99 et 331/99 et les 11 exclusions dont 19/19 et 358/12. Recette en jeu séparée et un commit sans port ni push.
- Validation : sol plat à Z64, `0x18/0x06` praticable sous `0x10041`, pente logique 3 et marche ralentie à `0.8125 px/tick` sans bottes. Arrêt à la borne, à `Y=314.3125`, encore à 3.3125 px du contact, sans obstacle ni verrou. Aucun F, aucune naissance, six demandes audio scriptées non rendues et seul `G0x02BC` modifié au bilan. Build et 333 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22167--la-prise-sud-de-1919-sarrête-à-la-borne-sans-contact).

#### 🧪 T2.2.168 — Prolonger la prise sud du panneau 19 de la carte 19

- Départ `d2731b1a`. Préserver le banc autonome de sept pas. Rejouer uniquement `(70,320,64)` sans bottes, puis autoriser au plus cinq ticks Haut supplémentaires sans repositionnement ni injection.
- Valider avant le pad le balayage jusqu'au pas entier à `Y=310.25` sous le masque live, le sol et les volumes dont le bloc 21 ; revérifier avant la prolongation. Arrêter au premier obstacle, verrou, contact exclusif ou fin de borne.
- Si contact, relever `F @1308/@1311`, directions, latch, menu, fermeture, reprise, recul et les effets observés sur la prise prolongée. Sinon consigner le premier arrêt. Tests/docs uniquement ; préserver les différentiels existants et les 11 exclusions, recette en jeu séparée et un commit sans port ni push.
- Validation : balayage entier praticable sous `0x10041`, bloc 21 hors corridor ; contact exclusif à `Y=311` au douzième pas. `F @1308/@1311` au tick 12, menu à l'échantillon 13, fermeture à 111 et latch libéré au recul à 113. Sur 525 instructions : dix demandes audio non rendues et seul `G0x02BC` modifié au bilan ; ni naissance, effet de réservoir, écriture de cellule ou transition. Build et 334 tests ciblés réussis, banc de sept pas inchangé. [Recette en jeu en attente](../../docs/event-entry-census.md#t22168--la-prise-sud-de-1919-atteint-le-contact-au-douzième-pas).

#### 🧪 T2.2.169 — Comparer les deux dispatchs du panneau 19 de la carte 19

- Départ `06c3f587`. Comparer deux vrais builds de la même prise sur sable sans bottes depuis `(70,320,64)` ; seul écart temporaire : `19/Entities/19/F:129 @1308 → Shared_S043` (`0x2B`, mode 0 sans rotation).
- Vérifier la paire `F @1308/@1311` au tick 12 en legacy et l'absence de tout F en natif avant de masquer seulement cette paire. Comparer les états complets et les instructions ordonnées jusqu'au recul.
- Retirer le tuple et reconstruire ; vérifier que seule la garde native forcée 19/19 échoue, puis repasser le banc autonome de sept pas, les différentiels existants et les 11 exclusions. Recette en jeu séparée ; un commit tests/docs sans production, crochet, port ni push.
- Validation : les captures des deux builds concordent exactement sur 114 états et 523 instructions ordonnées après retrait de la seule paire F legacy au tick 12. Après retrait du tuple, la garde native forcée 19/19 échoue seule sur cette paire (333 réussites) ; les 334 tests passent avec l'attente legacy, dont le banc de sept pas, les permanents 10/99 et 331/99 et les 11 exclusions. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22169--différentiel-natiflegacy-du-panneau-19-de-la-carte-19).

#### 🧪 T2.2.170 — Activer seulement le panneau 19 de la carte 19

- Départ `fa3df861`. Activer uniquement `19/Entities/19/F:129 @1308 → Shared_S043` (`0x2B`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 114 états et 523 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 12 après preuve exacte en legacy et de leur absence en natif.
- Préserver le banc de sept pas, les différentiels existants et les dix autres exclusions. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 114 états et 523 instructions ordonnées concordent après le seul masque `F @1308/@1311` au tick 12. Build et 333 tests ciblés réussis ; 483 cartes, 46/56 natifs et dix exclusions exactes dont 358/12. Seule une prise sud de 19/20 est bornée statiquement, sans rejeu ni port. [Recette en jeu en attente](../../docs/event-entry-census.md#t22170--seul-le-f-du-panneau-19-de-la-carte-19-devient-natif).

#### 🧪 T2.2.171 — Vérifier la prise sud du panneau 20 de la carte 19

- Départ `ec863d54`. Rejouer uniquement `(178,752,32)` sans bottes, au plus douze ticks Haut. Mesurer avant le pad le masque live, le sol, la pente, la vitesse, le balayage et les volumes dont le bloc 26 et toute naissance 27.
- Arrêter au premier obstacle, verrou, contact exclusif ou fin de borne. Si contact, relever `F @1312/@1315`, directions, latch, menu, fermeture, reprise, recul et effets de la trace ; sinon consigner le premier arrêt. Aucune autre pose, aucun équipement ni injection.
- Tests/docs uniquement ; préserver le banc de sept pas, le différentiel 19/19 et les dix exclusions dont 19/20 et 358/12. Recette en jeu séparée et un commit sans port ni push.
- Validation : sol plat à Z32 sous `0x10041`, premier pas à `0.8125 px`, puis demande de `1.625 px/tick` sans ralentissement de sable. Contact exclusif à `Y=743` au septième pas, bloc 26 en descente mais hors trajet et aucune naissance 27. `F @1312/@1315` au tick 7, menu à 8, fermeture à 124 et recul à 126. Sur 415 instructions, sept demandes audio non rendues et seul `G0x02BD` change au bilan. Build et 334 tests ciblés réussis. [Recette en jeu en attente](../../docs/event-entry-census.md#t22171--la-prise-sud-de-1920-atteint-le-contact).

#### 🧪 T2.2.172 — Comparer les deux dispatchs du panneau 20 de la carte 19

- Départ `0e8cdf03`. Comparer deux vrais builds de la même prise depuis `(178,752,32)` ; seul écart temporaire : `19/Entities/20/F:130 @1312 → Shared_S044` (`0x2C`, mode 0 sans rotation).
- Vérifier la paire `F @1312/@1315` au tick 7 en legacy et l'absence de tout F en natif avant de masquer seulement cette paire. Comparer les états complets et les instructions ordonnées jusqu'au recul.
- Retirer le tuple et reconstruire ; vérifier que seule la garde native forcée 19/20 échoue, puis repasser le banc autonome de sept pas, les différentiels existants et les dix exclusions. Recette en jeu séparée ; un commit tests/docs sans production, crochet, port ni push.
- Validation : les captures des deux builds concordent octet pour octet sur 127 états et 413 instructions ordonnées après retrait de la seule paire F legacy au tick 7. Après retrait du tuple, la garde native forcée 19/20 échoue seule sur cette paire (333 réussites) ; les 334 tests passent avec l'attente legacy, dont le banc de sept pas, le permanent 19/19 et les dix exclusions. [Différentiel et recette en jeu en attente](../../docs/event-entry-census.md#t22172--différentiel-natiflegacy-du-panneau-20-de-la-carte-19).

#### 🧪 T2.2.173 — Activer seulement le panneau 20 de la carte 19

- Départ `3466797b`. Activer uniquement `19/Entities/20/F:130 @1312 → Shared_S044` (`0x2C`, mode 0 sans rotation), supprimer sa seule exclusion et recompter les 56 entrées résolues sur l'export en lecture seule.
- Comparer les 127 états et 413 instructions ordonnées dans le même build, natif par défaut et contretémoin interprété. Masquer seulement les deux F du tick 7 après preuve exacte en legacy et de leur absence en natif.
- Préserver le banc de sept pas, le différentiel 19/19, les autres différentiels et les neuf autres exclusions. Build et tests ciblés, recette en jeu séparée et un commit sans push ; au plus une prochaine prise statique, sans rejeu ni autre port.
- Validation : 127 états et 413 instructions ordonnées concordent après le seul masque `F @1312/@1315` au tick 7. Build et 333 tests ciblés réussis ; 483 cartes, 47/56 natifs et neuf exclusions exactes dont 358/12. Seule une prise sud de 372/8 est bornée statiquement, sans rejeu ni port. [Recette en jeu en attente](../../docs/event-entry-census.md#t22173--seul-le-f-du-panneau-20-de-la-carte-19-devient-natif).

#### 🧪 T2.2.174 — Vérifier la prise sud du coffre 8 de la carte 372

- Départ `676a07e0`. Rejouer uniquement `(178,144,16)` sans bottes, au plus douze ticks Haut. Avant le pad, mesurer masque live, sol, vitesse, balayage et volumes dont Jess 0, le bouquet 6 et les blocs 4/5 ; observer les naissances et verrous de chargement.
- Arrêter au premier obstacle, verrou, contact exclusif ou fin de borne. Si contact, relever `F @348/@351`, directions, latch, menu, fermeture, reprise, recul et effets de la trace ; sinon consigner le premier arrêt. Distinguer les branches exercées et non exercées aux sites `B @46/@67/@69` et `C @212`.
- Tests/docs uniquement ; préserver les bancs de 19/19 et 19/20 et les neuf exclusions dont 372/8 et 358/12. Recette en jeu séparée et un commit sans port ni push.
- Validation : sol plat à Z16 sous `0x10041`. Le premier pas de `0.8125 px` atteint `Y=143.1875`, à `8.1875 px` du contact théorique, avant arrêt sur le verrou `0x04`. Seul le bouquet 6 naît (`B @46` puis `A @36`), hors balayage ; Jess est hors trajet, les blocs 4/5 restent absents. Ni collision, ni C/F, ni interaction exercée. Build et 334 tests ciblés réussis. [Mesures et recette en jeu en attente](../../docs/event-entry-census.md#t22174--la-prise-sud-de-3728-sarrête-au-verrou-de-chargement).

#### 🧪 T2.2.175 — Borner la continuation neutre du verrou de la carte 372

- Départ `c370431f`. Décoder `B:129 @50`, son acteur et son centre de suivi, puis les conditions de la prochaine attente ou du déverrouillage.
- Conserver le banc du premier pas. Sur la même pose, un seul tick Haut suivi de ticks neutres au rythme normal si le décodage permet une borne ; arrêter au premier nouveau point d'attente stable ou au retour naturel du contrôle. Ne forcer aucune condition ni poursuivre vers le coffre.
- Relever acteurs, naissances, A/B/C/F, flags, effets, verrous, audio et transitions ; préserver les bancs 19/19 et 19/20 et les neuf exclusions. Build et tests ciblés, un commit tests/docs sans port ni push ; recette en jeu séparée.
- Validation : `B @50` suit le héros depuis `(178,144)` et impose la marche nord au pad neutre. Contact physique avec le coffre à l'échantillon 7, arrêt au premier pas nul à 8 (`Y=135`, décalage 9 sur les 32 px requis). `B @50` reste suspendu sous `0x04`, sans détour, F ni dialogue. Seul le bouquet naît ; 59 instructions ordonnées, aucun flag de scénario modifié. Build et 335 tests ciblés réussis. [Décodage, mesures et limites](../../docs/event-entry-census.md#t22175--continuation-neutre-de-la-carte-372).

#### 🧪 T2.2.176 — Recenser les arrivées exportées de la carte 372

- Départ `08718b7c`. Vérifier les index, les portails entrants et les transitions résolues ; relever provenance, coordonnées, conditions et état démontré ou inconnu de `G0x00E9`.
- Borner statiquement le corridor nord de `B @50` pour au plus une arrivée pertinente, sans rejeu et sans pose ou flag imposés. Si aucune suite n'est justifiée, conserver la borne de la pose mesurée et ne borner qu'un autre candidat au plus.
- Documentation uniquement ; les deux bancs de la 372 et les neuf exclusions restent inchangés. Un commit plan/index/census sans lancement du jeu, port ni push.
- Validation statique : sur 483 cartes, `371/Portals/9` et `186/MapEvents/0/B:129 @113` sont les deux accès extérieurs résolus ; quatre portails restent internes à 372. `G0x00E9` n'est pas établi à l'arrivée. Seule l'arrivée scriptée `(132,296,16)` est bornée : 32 px au nord sur sol brut plat, sans intersection des volumes exportés. Rien n'est rejoué ; le blocage mesuré à `Y=135` ne vaut que pour la pose précédente. [Provenance, conditions et limites](../../docs/event-entry-census.md#t22176--arrivées-exportées-de-la-carte-372).

#### 🧪 T2.2.177 — Vérifier le corridor neutre de la destination documentée de 186

- Départ `6632b8c5`. Reconstituer uniquement `(132,296,16)` dans un `ArcRun` neuf sans seed de flags ; distinguer la pose, l'animation et la direction du montage de la vraie arrivée.
- Vérifier avant le premier tick le masque live, le sol et les volumes du balayage de 32 px. Si libre, vérifier le centre et la marche, puis n'avancer qu'au pad neutre jusqu'au premier obstacle, écart ou à `B @60` suspendu après pose de `0x8000`, dans un budget dérivé de la vitesse.
- Ne pas exercer la suite des relais ni un dialogue. Préserver les deux bancs de la pose bloquée et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census, sans port ni push ; recette en jeu séparée.
- Validation : masque `0x10041`, corridor plat et volumes hors trajet depuis `(132,296,16)`. `B @50` mémorise `(132,296)` ; au pad neutre, 21 ticks de marche, un freinage et arrêt à la première suspension `B @60`, échantillon 23 à `Y=261.875`, sous verrou `0x04`. Seul le bouquet naît et `T0x8000` change ; aucune collision, transition ni interaction. Build et 336 tests ciblés réussis ; [limites et recette en jeu en attente](../../docs/event-entry-census.md#t22177--destination-de-186-jusquà-la-première-attente-b-60).

#### 🧪 T2.2.178 — Borner la première marche de Jess après B @60

- Départ `3123072d`. Décoder `C @144/@146 → @242/@244` et vérifier la cadence, le seuil, le sol et les volumes de la marche ouest.
- Reproduire les 23 ticks neutres de la seule reconstruction `(132,296,16)` sans seed, puis s'arrêter au premier obstacle, écart, nouvelle attente non qualifiée ou à la sortie naturelle de `C @244`. N'avancer ni sur la marche suivante, ni sur un autre relais ou dialogue.
- Préserver les trois bancs existants et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : masque live `0x40`, couloir ouest libre à Z16. Après les 23 premiers ticks neutres, Jess parcourt `36.75 px` et `C @244` rend 4 au tick 49 ; l'appel suspend déjà `@250` dans ce même tick, sans tick suivant. `B @60`, le verrou `0x04` et `T0x8000` restent en place. Build et 337 tests ciblés réussis ; [bornes et recette en jeu en attente](../../docs/event-entry-census.md#t22178--première-marche-de-jess-après-b-60).

#### 🧪 T2.2.179 — Borner les marches restantes de Jess avant la première ouverture

- Départ `4980b50c`. Décoder `C @250/@256/@262` et l'ouverture `@269`. Rejouer les 50 premiers échantillons neutres de la seule reconstruction `(132,296,16)` sans seed.
- Avant chaque marche, vérifier centre, direction, seuil, cadence, transition physique et balayage live ; stopper à la première borne non qualifiée ou à la première ouverture, sans fermeture ni relais.
- Conserver les quatre bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : les trois couloirs live sont libres ; arrêts de marche aux ticks 130, 155 et 172. `C @269` ouvre le message local à l'échantillon 174 et `@272` suspend, sans fermeture ni relais. Le héros reste immobile sous `0x14` et `B @60` attend. Build et 338 tests ciblés réussis ; [bornes et recette en jeu en attente](../../docs/event-entry-census.md#t22179--première-ouverture-de-jess-après-les-trois-marches).

#### 🧪 T2.2.180 — Fermer le premier message de Jess et borner le relais B @75

- Départ `5d213b49`. Rejouer les 174 échantillons de la seule reconstruction `(132,296,16)` sans seed. Qualifier les deux pages puis la fermeture au pad réel.
- Décoder `C @272/@273` et `B @60 → @75` avant de poursuivre ; observer l'ordre des slots, les flags, les naissances, les positions et le verrou jusqu'à la première suspension, sans tick suivant.
- Conserver les cinq bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : deuxième page à 312, fermeture au pad à 476, `C @273` efface `T0x8000` après B. `B @75` suspend à l'échantillon 478 après la pose de `T0x8001` et les naissances 3/4 ; le même tick de C fait naître 5 et suspend à `@216`, sans tick suivant. Le héros reste sous `0x04`. Build et 339 tests ciblés réussis ; [bornes et recette en jeu en attente](../../docs/event-entry-census.md#t22180--fermeture-du-premier-message-de-jess-et-première-attente-b-75).

#### 🧪 T2.2.181 — Borner les deux contacts du héros et la première attente B @88

- Départ `68e6d9e3`. Rejouer les 478 échantillons de la seule reconstruction `(132,296,16)` sans seed, puis exclusivement au neutre.
- Décoder `B @75–@88` et les instructions de Jess atteintes dans cette borne. Vérifier les balayages live, distinguer contact partiel et ForceAdjusted, et stopper à la première suspension de `B @88` ou à la première borne non qualifiée.
- Conserver les six bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : les blocs 3 et 4 annulent respectivement le pas est à 509 et le pas nord à 560 ; `@75/@82` rendent 1 aux ticks suivants. Arrêt à 562 sur la première suspension `B @88`, `T0x8001` et verrou `0x04` maintenus ; Jess reste dans `C @222`. Build et 340 tests ciblés réussis ; [bornes et recette en jeu en attente](../../docs/event-entry-census.md#t22181--deux-contacts-du-héros-jusquà-la-première-attente-b-88).

#### 🧪 T2.2.182 — Borner la sortie de C @222 et la première attente B @95

- Départ `7a0ab9d9`. Rejouer les 562 échantillons de la seule reconstruction `(132,296,16)` sans seed, puis exclusivement au neutre.
- Décoder `C @222` jusqu'à l'effacement de `T0x8001` et `B @88` jusqu'à `@95`. Mesurer les balayages live, le contact, les gardes et l'ordre des effets ; arrêter à la première borne non qualifiée ou à la première suspension de `@95`, sans reprise ni fermeture de dialogue.
- Préserver les sept bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : le ressaut annule H2 à 596, puis `C @222` rend 1 à 597. La marche est avec navigation live atteint le seuil à 630 ; C marque le bloc 5 et efface `T0x8001`, avant le recyclage à 631. Arrêt à 632 : `B @95` suspend sur `T0x8002`, puis `C @201` ouvre `M372_S001` et `@204` suspend sous `0x14`, sans reprise ni fermeture. Build et 341 tests ciblés réussis ; [bornes et vraie arrivée depuis 186 non exercée](../../docs/event-entry-census.md#t22182--contact-de-jess-et-première-attente-b-95).

#### 🧪 T2.2.183 — Fermer les quatre pages de Jess et borner la première attente B @114

- Départ `f74ac4ec`. Rejouer les 632 échantillons de la seule reconstruction `(132,296,16)` sans seed, puis qualifier la frappe et les fronts du pad des quatre pages de `M372_S001`.
- Décoder `C @204/@205`, puis la reprise de `B @95` jusqu'à la première suspension `@114`. Documenter l'ordre, les positions, le verrou et les effets live ; ne pas fermer le dialogue de B ni franchir une borne non qualifiée.
- Préserver les huit bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : quatre pages frappées et fronts Carré consommés à 722, 843, 967 et 1067. À 1085, `C @204/@205` efface `T0x8002` après B sous le verrou résiduel `0x04`. B reprend à 1086, ouvre `M372_S005` à 1087 et suspend à `@114` à 1088 sous `0x14`, sans fermeture ; `B9` reste sauté. Build et 342 tests ciblés réussis ; [bornes et vraie arrivée depuis 186 non exercée](../../docs/event-entry-census.md#t22183--quatre-pages-de-jess-et-première-attente-b-114).

#### 🧪 T2.2.184 — Borner la fermeture scriptée et le retour du contrôle en 372

- Départ `ae842a81`. Rejouer les 1088 échantillons de la seule reconstruction `(132,296,16)` sans seed, puis qualifier les deux pages de `M372_S005`, au neutre sauf le front requis par une attente de page démontrée.
- Décoder `B @114` jusqu'au premier retour du contrôle, ou arrêter à la première attente non qualifiée ou fin de budget. Mesurer flags, positions, entités, verrous, audio et effets sans forcer la fermeture ni se diriger vers le coffre.
- Préserver les neuf bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : un seul front Carré à 1163 passe à la deuxième page. La demande scriptée déclenche le glissement à 1265, sans appui. À 1283 `B @114` reprend, `@116` retire le bouquet et `@118` l'ajoute à l'inventaire ; arrêt à 1287, lorsque `@124` pose `G0x00E9` puis `@127` rend le contrôle. Pas d'écoute XA qualifiée ni de trajet au coffre. Build et 343 tests ciblés réussis ; [bornes et vraie arrivée depuis 186 non exercée](../../docs/event-entry-census.md#t22184--fermeture-scriptée-et-retour-du-contrôle-en-372).

#### 🧪 T2.2.185 — Borner une approche au pad du coffre 8 après le retour du contrôle

- Départ `05b39d48`. Rejouer les 1287 échantillons de la seule reconstruction `(132,296,16)` sans seed, jusqu'à `G0x00E9` et au retour du contrôle.
- Qualifier un seul itinéraire vers le sud du coffre : sol, masque, volumes live dont Jess, balayages complets, virages et budgets. Ne partir que si la borne est justifiée et arrêter au premier obstacle, attente, verrou, contact exclusif avec 8 ou fin de budget ; aucun Carré ni F.
- Préserver les dix bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : balayages live libres hors coffre, avec Jess à au moins `4.79052734375 px` à l'est de la marche nord. Onze ticks Gauche puis trente Haut ; arrêt au premier contact exclusif à 1328, quand H2 applique `-0.875 px` sur `-1.625 px` demandés. Contrôle `0x00`, aucun Carré ni F. Build et 344 tests ciblés réussis ; [bornes et vraie arrivée depuis 186 non exercée](../../docs/event-entry-census.md#t22185--premier-contact-sud-avec-le-coffre-8-après-déverrouillage).

#### 🧪 T2.2.186 — Borner l'interaction au coffre 8 et la libération du latch

- Départ `cfea6f68`. Rejouer les 1328 échantillons de la seule reconstruction `(132,296,16)` sans seed, jusqu'au contact exclusif avec 8 dans la même visite.
- Une seule interaction justifiée au pad : observer `F:133 @348/@351`, la page partagée, les directions et le latch. Borner la fermeture par le pad et le recul au premier échantillon de libération du latch, ou arrêter au premier écart non qualifié.
- Préserver les onze bancs et les neuf exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans port ni push ; recette en jeu séparée.
- Validation : Carré à 1329 ouvre le menu `0x08` (pas une `MessageBox`) et le seul appel F. `Shared_S009_p0` est entièrement frappée à 1455, front de fermeture à 1457, contrôle rendu à 1476. Arrêt à 1477 : le seul pas Bas précontrôlé déplace le héros de `+0.8125 px` et libère le latch. `G0x00E9` et le bouquet sont conservés. Build et 345 tests ciblés réussis ; [vraie entrée depuis 186, XA et recette en jeu non exercés](../../docs/event-entry-census.md#t22186--menu-du-coffre-8-et-libération-du-latch).

#### 🧪 T2.2.187 — Comparer les deux dispatchs du coffre 8 de la carte 372

- Départ `06000150`. Rejouer la même visite reconstruite `(132,296,16)` sans seed jusqu'au recul à 1477, dans deux builds dont le seul écart de production temporaire est `372/Entities/8/F:133 @348 → Shared_S009` (`0x09`, mode 0 sans rotation).
- Prouver la paire legacy `@348/@351` au tick 1328 et son absence native avant de comparer toutes les traces et tous les échantillons, en dehors de cette seule paire. Vérifier statiquement l'absence de rotation : les deux directions valent 0, donc pas de preuve dynamique hors axe.
- Retirer le tuple, reconstruire et vérifier l'échec de la seule garde native forcée 372/8, puis repasser les douze bancs 372, les permanents 19 et les neuf exclusions. Un commit tests/plan/index/census sans activation ni push ; vraie entrée depuis 186, rendu XA et recette en jeu hors preuve.
- Validation : 1 478 états et 7 475 instructions ordonnées concordent après retrait de la seule paire F legacy. Après retrait du tuple et rebuild, la garde native forcée échoue seule sur cette paire ; avec l'attente legacy, les 346 tests ciblés réussissent. [Comparaison et limites](../../docs/event-entry-census.md#t22187--différentiel-natiflegacy-du-coffre-8-de-la-carte-372).

#### 🧪 T2.2.188 — Activer seulement le coffre 8 de la carte 372

- Départ `04426723`. Activer seulement `372/Entities/8/F:133 @348 → Shared_S009` (`0x09`, mode 0 sans rotation).
- Pérenniser le différentiel dans un build : natif par défaut et legacy avant le premier tick via `ConfigureImmediateDialogueDispatch(native: false)`, sans variable ni nouveau crochet. Conserver les douze bancs 372 ; vérifier la paire legacy au tick 1328 et son absence native avant toute comparaison des 1 478 états et 7 475 instructions jusqu'au recul à 1477.
- Mettre à jour les gardes exactes, vérifier le census sur 483 cartes (48/56 natifs, huit exclusions dont 358/12), puis build et tests ciblés. Borner au plus un autre candidat statiquement, sans rejeu ni port. Un commit sans push ; vraie entrée, audio/XA, visuel, autres branches, revisite et sauvegarde hors preuve.
- Validation : différentiel permanent identique hors de la paire F legacy `@348/@351` au tick 1328 ; menu fermé à 1476 et latch libéré au recul à 1477. Build et 346 tests ciblés réussis ; 483 cartes, 48/56 natifs et huit exclusions exactes. Seule l'approche sud de 358/12 est bornée statiquement, sans rejeu ni port. [Census et recette en jeu en attente](../../docs/event-entry-census.md#t22188--seul-le-f-du-coffre-8-de-la-carte-372-devient-natif).

#### 🧪 T2.2.189 — Comparer les deux dispatchs du coffre 12 de la carte 358, hors scène

- Départ `c27fcea4`. Même prise sud locale `(180,136,16)` qu'en T2.2.101, borne statique de T2.2.100 : 18 ticks Haut au plus, sans seed de `G0x0038` ni passage par 357/1. Vérifier sol, balayage et volumes live avant la prise ; aucun autre trajet en cas d'écart.
- Deux vrais builds, seul écart temporaire `358/Entities/12/F:131 @440 → Shared_S009` (`0x09`, mode 0 sans rotation). Prouver la paire legacy et son absence native avant toute comparaison des états et traces jusqu'au recul, B local/global et F voisins compris.
- Retirer le tuple et reconstruire ; si le différentiel a été atteint, vérifier que seule la garde native forcée échoue. Repasser la route 358, le permanent 372 et les huit exclusions. Un commit tests/plan/index/census sans activation ni push ; vraie entrée depuis 220, scène `G0x0038`, revisite, sauvegarde et rendu hors preuve.
- Validation : deux ticks Haut précontrôlés, fermeture à 150 et recul à 152. Les deux builds concordent sur 153 états et 11 instructions après retrait de la seule paire F legacy `@440/@443` du tick 2. Après retrait du tuple, la garde native forcée échoue seule ; rebuild et 368 tests ciblés réussis avec l'attente legacy. [Comparaison et limites](../../docs/event-entry-census.md#t22189--différentiel-local-natiflegacy-du-coffre-12-de-la-carte-358).

#### ✅ T2.2.190 — Comparer quatre exclusions sur le seul export statique

- Départ `94464c1f`. Comparer seulement 249/6, 253/7, 298/9 et 302/9 : corps F exact, racines et chargement, propriétaires et sites dynamiques, flags, dialogues, arrivées exportées et preuves déjà présentes.
- Retenir au plus un candidat pour une future qualification headless : pose justifiée, corridor et volumes, préconditions et arrêts bornés ; distinguer les données statiques des inconnues runtime. Aucun rejeu dans ce lot.
- Ne pas rouvrir 242/4, 10/116, 331/116 ni 358/12 ; 48/56 et huit exclusions inchangés. Un commit plan/index/census sans port, changement de production ni push.
- Validation : 483 cartes lisibles sans diagnostic de compagnon ou de balayage. Les quatre F, leurs propriétaires et les arrivées sont recensés. Seul 302/9 offre un banc proposé depuis le vrai portail nord 301/0, avec pose dérivée de l'export, corridor et arrêts bornés sans injection ; la charge, les volumes live et le trajet restent à mesurer. [Comparaison et limites](../../docs/event-entry-census.md#t22190--quatre-coffres-exclus-comparés-sur-export).

#### 🧪 T2.2.191 — Mesurer la prise du portail nord de 301 vers 302

- Départ `a6165a9c`. Identifier d'abord si un harnais headless existant exerce la consommation réelle par `GameManager` et `WarpDirector`, sans raccourci de transition.
- Depuis la seule pose exportée `(732,424,160)`, sans bottes, flag ni remappage forcé, vérifier le sol, les volumes, le contrôle, les bits de portail, la table et les effets B. Au plus huit ticks Haut pour observer la demande `(132,296,0)`.
- Si le chargement réel est disponible, au plus 300 ticks neutres jusqu'à la pose stabilisée de 302 ; sinon distinguer la demande observée de sa consommation non testée. Arrêt au premier obstacle, verrou ou écart ; ni seconde pose ni approche du coffre.
- Build et sélection ciblée incluant les huit exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 386 tests ciblés, huit exclusions incluses. Le deuxième tick Haut arme la demande `(132,296,0)` vers 302 au premier mouvement tronqué, sans autre tick. `ArcRun` ne fait pas tourner `GameManager.UpdateWorld` : pas de preuve de consommation ni d'état sur 302. [Mesures et limite du montage](../../docs/event-entry-census.md#t22191--le-portail-nord-de-301-demande-302).

#### 🧪 T2.2.192 — Borne nord depuis l'arrivée reconstruite de 302

- Départ `6436b547`, banc 301/0 conservé. Dans un ArcRun distinct, reconstituer uniquement `(132,296,0,0x36,0x10)` sans bottes, flag ni remappage forcé. Distinguer le record d'arrivée, l'adoption du pion et les defaults du harnais.
- Avant tout pad, mesurer la pose stabilisée, les appuis, le contrôle, le masque, les volumes, les naissances de chargement, `A @116` et les effets B. Si ces préconditions tiennent, vérifier le balayage, la vitesse et la borne de ticks du seul segment Haut en colonne 5 vers Y `[201,206]`.
- Arrêt à la borne ou au premier écart, sans virage, autre pose, mutation imposée ni interaction avec le coffre. Ni véritable chargement par `GameManager`, ni progression jusqu'à 301 ou depuis 361.
- Build et sélection ciblée incluant le banc 301 et les huit exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 335 tests ciblés. Z16 et cap `0x10` à l'arrivée reconstruite, naissances B et `A @116` mesurés; 56 ticks Haut jusqu'à `(132,205.8125,16)` sans obstacle ni nouvelle transition. [Pose, balayage et limites](../../docs/event-entry-census.md#t22192--premier-segment-nord-de-302-sur-arrivée-reconstruite).

#### 🧪 T2.2.193 — Borner le virage et le contact avec 302/9

- Départ `da15f111`. Conserver les bancs 301 et 302 et rejouer les 58 échantillons de l'arrivée reconstruite jusqu'à `(132,205.8125,16)`.
- Vérifier les appuis, le masque, les volumes, le balayage, l'inertie et les budgets avant Droite vers X `[178,181)`, puis Haut jusqu'au premier contact exclusif avec 9. Arrêter au premier écart, verrou, attente non qualifiée, transition ou contact.
- Relever positions, contact, acteurs, flags, A/B/C et effets sans autre pose, Carré, mutation imposée ni ouverture. Ne pas assimiler l'arrivée reconstruite à un chargement réel ou à la progression jusqu'à 301 ou depuis 361.
- Build et sélection ciblée incluant les deux bancs et les huit exclusions. Un commit tests/plan/index/census sans activation, changement de production, lancement du jeu ni push.
- Validation : build et 336 tests ciblés réussis. Après les 58 échantillons, 20 ticks Droite jusqu'à `(179.53125,205,16)` puis 44 Haut jusqu'au premier contact exclusif avec 9 à `(180.75,135,16)`. Aucun latch, F, dialogue ou warp; 302/9 reste exclu. [Balayages, inertie et limites](../../docs/event-entry-census.md#t22193--premier-contact-exclusif-avec-3029).

#### 🧪 T2.2.194 — Qualifier une prise du coffre 302/9 sur le trajet reconstruit

- Départ `0ddb1862`. Conserver les bancs 301 et 302 et rejouer les 122 échantillons de la seule arrivée reconstruite, jusqu'au contact exclusif avec 9 dans la même visite.
- Une seule prise Carré au pad, sans repositionnement : vérifier le cap et la direction vers le héros, le latch, F `@688/@691` vers `Shared_S002` et le menu distinct de `MessageBox`.
- Borner les pages, la fermeture au pad et le recul après reprise jusqu'à libération du latch. Mesurer ticks, états, A/B/C/F, flags et inventaire, naissances, audio, effets et transitions; arrêter au premier écart non qualifié.
- Build et sélection ciblée incluant les huit exclusions. Un commit tests/plan/index/census sans activation, changement de production, injection, revisite, lancement du jeu ni push. Le rejeu ne prouve ni la consommation du warp ni la progression jusqu'à 301 ou depuis 361.
- Validation : build et 337 tests ciblés réussis. Une seule ouverture par F `@688/@691` à l'échantillon 123; la page est tapée à 290, fermée au pad à 310 et le latch se libère au premier tick Bas (311). Aucun effet de progression, pas de recette en jeu. [Trace et bornes](../../docs/event-entry-census.md#t22194--une-prise-legacy-de-3029-sur-le-trajet-reconstruit).

#### 🧪 T2.2.195 — Comparer deux builds pour le coffre 302/9

- Départ `6c70953e`. Rejouer l'arrivée reconstruite et le corridor de T2.2.194 jusqu'au recul à 311 dans deux builds, avec pour seule variation temporaire `302/Entities/9/F:136 @688 → Shared_S002`, mode 0 sans rotation.
- Vérifier les seules instructions F legacy `@688/@691` au tick de trace 122 et leur absence native avant toute normalisation. Comparer tous les états et traces restants, y compris naissances, A, B, C, menu, latch et recul. Noter que le test est dans l'axe du coffre; l'absence de rotation hors axe n'est vérifiée que statiquement.
- Retirer le seul tuple, reconstruire et vérifier que seule la garde native forcée 302/9 échoue. Repasser les bancs 301/302 et les huit exclusions, dont 358/12.
- Un commit tests/plan/index/census sans activation, modification ou crochet de production ni push. Chargement effectif, progression jusqu'à 301 ou depuis 361, audio et recette en jeu restent hors preuve.
- Validation : 312 états et 2 022 instructions concordent octet pour octet après retrait de la seule paire F legacy au tick 122. Après retrait du tuple, la garde native forcée échoue seule sur cette paire; avec l'attente legacy, les 353 tests ciblés passent. [Détails et limites](../../docs/event-entry-census.md#t22195--différentiel-natiflegacy-du-coffre-9-de-la-carte-302).

#### 🧪 T2.2.196 — Activer seulement le coffre 9 de la carte 302

- Départ `6a80891a`. Activer uniquement `302/Entities/9/F:136 @688 → Shared_S002`, mode 0 sans rotation. Mettre à jour les gardes exactes.
- Garder les bancs 301/302 et pérenniser le différentiel dans un build, natif par défaut et legacy avant le premier tick via `ConfigureImmediateDialogueDispatch(native: false)`, sans variable, fichier ni nouveau crochet. Vérifier la seule paire F legacy au tick 122 et son absence native, puis comparer 312 états et 2 022 instructions jusqu'au recul à 311.
- Recompter les 483 cartes et vérifier 49/56 natifs et les sept exclusions dont 358/12. Build et sélection ciblée, un commit sans push. Au plus un autre candidat borné statiquement, sans rejeu ni activation.
- Chargement effectif, progression jusqu'à 301 ou depuis 361, audio, visuel, autres branches, revisite et sauvegarde restent à tester. Pas de preuve dynamique hors axe.
- Validation : différentiel permanent identique sur 312 états et 2 022 instructions hors de la paire F legacy au tick 122. Build et 353 tests ciblés réussis; census de 483 cartes, 49/56 natifs et sept exclusions exactes dont 358/12. Aucun autre candidat borné. [Census et limites](../../docs/event-entry-census.md#t22196--seul-le-f-du-coffre-9-de-la-carte-302-devient-natif).

#### 🧪 T2.2.197 — Borner la demande du portail nord 252/0

- Départ `ac54829e`. Vérifier dans l'export la provenance, la hauteur du centre, le sol et le corridor du portail nord 252/0 identifié en T2.2.190.
- Dans le seul ArcRun source, sans bottes, seed, remappage ni autre pose, vérifier le masque, les volumes, les bits de portail, Haut et la résolution de 253. Mesurer les B et effets avant le pad.
- Si le contrôle est libre et le corridor praticable, au plus huit ticks Haut; arrêt à la première demande, au premier obstacle, verrou, sortie sans prise ou à la borne. Relever position, direction, animation, flags et effets, sans charger 253 ni contourner `G0x0047`.
- Conserver 302/9, 372/8 et les sept exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 354 tests ciblés réussis. Au deuxième tick Haut, le héros atteint le rebord à `(732,423,160)` et `WarpDirector` demande 253 à `(132,296,0)`. Les six racines B et quinze effets sont relevés sans prise F ni changement de flags. Consommation, arrivée réelle et gate `G0x0047` restent à tester. [Mesures et limites](../../docs/event-entry-census.md#t22197--le-portail-nord-de-252-demande-253).

#### 🧪 T2.2.198 — Borner l'arrivée nord reconstruite sur 253

- Départ `ea50b467`. Conserver le banc source 252/0 et reconstruire sa seule demande dans un ArcRun distinct, sans consommation par `GameManager`, bottes, seed, remappage ni autre pose.
- Décoder `B:129 @28` et les acteurs chargés jusqu'au premier verrou ou point d'attente avec `G0x0047` naturellement clair. Relever chronologie A/B/C, naissances, flags, effets, audio et transitions, ainsi que masque, appuis, volumes, pose et animation effective.
- N'avancer qu'au neutre avec une borne justifiée. Arrêter au premier verrou, dialogue, point d'attente stable, obstacle ou fin de borne, sans départ vers le coffre ni franchissement de la gate.
- Build et sélection ciblée, dont le banc 252 et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 355 tests ciblés réussis. Au seul tick neutre, `B @33` verrouille puis charge 2/3/4/5 avant le `Break @46`; la reprise `@47`, les C et la suite de la gate ne sont pas exercés. Le héros reste à `(132,296,16)`. Consommation par `GameManager` et arrivée réelle restent à tester. [Mesures et limites](../../docs/event-entry-census.md#t22198--larrivée-nord-reconstruite-sur-253-se-verrouille).

#### 🧪 T2.2.199 — Mesurer la suite neutre du verrou nord sur 253

- Départ `3dc3ab46`. Conserver les bancs 252/0 et premier verrou 253. Rejouer le même premier neutre à l'arrivée reconstruite, sans seed.
- Décoder les premières marches et attentes B/C. Mesurer masques, appuis, volumes, axes et vitesses; borner chaque segment avant le tick et observer les collisions attendues par `ForceAdjusted`.
- Prolonger seulement au neutre jusqu'au premier dialogue, attente stable, obstacle imprévu ou fin de borne. Relever A/B/C, naissances/retraits, flags, verrous, effets et transitions sans refermer ni franchir la scène.
- Build et sélection ciblée, dont les deux bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 356 tests ciblés réussis. Les deux appuis sur le rebord rendent `ForceAdjusted=1`, lu par `B @51` à l'échantillon 13 et `B @56` à 75. `T0x8000` s'allume à 136; arrêt à 137 sur le premier `MessageBox` de 2, héros à `(133,199,16)`. Consommation, fermeture et suite de la gate restent à tester. [Mesures et limites](../../docs/event-entry-census.md#t22199--premier-message-de-larrivée-nord-reconstruite-sur-253).

#### 🧪 T2.2.200 — Fermer seulement le premier message de l'arrivée nord sur 253

- Départ `1902669e`. Conserver les trois bancs 252/253 et rejouer les 137 échantillons de la seule arrivée reconstruite, sans seed.
- Décoder `0x180` de C2, ses pages et la fermeture. Borner la frappe et les fronts du vrai pad à 50 Hz, sans accélération ni mutation directe.
- Vérifier la fermeture et la reprise de C2 `@273`; décoder et borner la suite au neutre jusqu'au premier dialogue, relais, attente stable ou écart non qualifié. Aucun deuxième dialogue fermé ni nouveau relais repris. Vérifier appuis et balayage si une marche est demandée.
- Build et sélection ciblée, dont les trois bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 357 tests ciblés réussis. Une page de 17 glyphes se termine à l'échantillon 224, Carré à 225 ferme la boîte à 244 et libère C2 `@273`. Après 31 ticks neutres, arrêt à 275 sur l'ouverture de `0x181`, héros immobile à `(133,199,16)`. Suite du verrou et vrai chargement non exercés. [Mesures et limites](../../docs/event-entry-census.md#t22200--fermeture-du-premier-message-et-arrêt-au-second-sur-253).

#### 🧪 T2.2.201 — Fermer le deuxième message de 253 et borner le relais à C0

- Départ `695336a2`. Conserver les quatre bancs 252/253 et rejouer les 275 échantillons de la seule arrivée reconstruite, sans seed.
- Vérifier les pages et la fermeture de `0x181` via le vrai pad à 50 Hz, frappe naturelle et budget justifié.
- Décoder C2 `@281` et le relais `T0x8001` vers C0. Avant chaque marche, vérifier appuis, volumes et borne; prolonger au neutre jusqu'à la première nouvelle suspension significative de C0 ou un arrêt plus tôt, sans fermer de troisième dialogue ni reprendre un nouveau relais.
- Build et sélection ciblée, dont les quatre bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 358 tests ciblés réussis. Une page de 53 glyphes finit à 510, Carré à 511 ferme `0x181` à 530. Les deux marches de C2 gardent l'appui à Z16 et ne rencontrent aucun obstacle; `T0x8001` et le retrait de C2 sont observés à 676. Arrêt à 678 sur le premier délai de C0 `@198`, héros immobile et verrou `0x04` maintenu. Vrai chargement, suite de la gate et recette en jeu non exercés. [Mesures et limites](../../docs/event-entry-census.md#t22201--fermeture-du-deuxième-message-et-relais-de-c2-à-c0-sur-253).

#### 🧪 T2.2.202 — Suivre la marche de C0 et la reprise de B sur 253

- Départ `3aedd6a6`. Conserver les cinq bancs 252/253 et rejouer les 678 échantillons de la seule arrivée reconstruite, sans seed.
- Décoder C0 `@200/@202/@204`, `T0x8003 @208` et la reprise de B `@72`. Vérifier sol, volumes et borne avant toute marche au neutre; arrêter à la première nouvelle suspension significative, au premier écart non qualifié ou au premier retour de contrôle sans autre attente.
- Build et sélection ciblée, dont les cinq bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 359 tests ciblés réussis. C0 atteint le seuil est à 790 sans contact, puis pose `T0x8003` à 792. B cède à `@75` à 793 et attend `T0x8002` à `@78` à 794, premier arrêt stable, contrôle toujours `0x04`. Le contact attendu par C0, `G0x0047`, le retour de contrôle et le vrai chargement restent non exercés. [Mesures et limites](../../docs/event-entry-census.md#t22202--marche-de-c0-et-attente-de-b-sur-t8002-à-253).

#### 🧪 T2.2.203 — Mesurer le contact sud de C0 et l'ouverture de `0x182` sur 253

- Départ `8ca86cee`. Conserver les six bancs 252/253 et rejouer les 794 échantillons de la seule arrivée reconstruite, sans seed.
- Décoder C0 `@213` jusqu'à `0x182 @218`. Borner le balayage sud depuis la pose live; mesurer le contact, son propriétaire et la reprise de la garde au tick suivant, puis l'ordre B/C, les verrous, flags et effets.
- Avancer uniquement au neutre; arrêter au premier message, à une attente stable, au premier obstacle imprévu ou en fin de borne, sans fermer la boîte ni reprendre un relais.
- Build et sélection ciblée, dont les six bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 360 tests ciblés réussis. À 1081, contact terrain seul à `Y=432` : H2 `+1 → +0,5`, sans `ForceAdjusted`. À 1082, pas nul et `ForceAdjusted=1`; `C0 @213` rend 1 à 1083. Arrêt à 1114 à l'ouverture de `0x182` (`0x14`), sans frappe, fermeture ni nouveau relais. Vrai chargement et recette en jeu non exercés. [Mesures et limites](../../docs/event-entry-census.md#t22203--contact-sud-de-c0-et-troisième-message-sur-253).

#### 🧪 T2.2.204 — Fermer les trois pages de `0x182` et suivre C0 au neutre sur 253

- Départ `2d740f33`. Conserver les sept bancs 252/253 et rejouer les 1114 échantillons de la seule arrivée reconstruite, sans seed.
- Vérifier les trois pages et la fermeture par les fronts du vrai pad à 50 Hz, frappe naturelle et glissement bornés; décoder C0 `@221` jusqu'à `T0x8002` et la reprise de B `@78`.
- Avant chaque marche, vérifier sol, volumes et borne; mesurer ordre B/C, verrous, flags et effets. Arrêter au premier nouveau dialogue, à la première attente stable, au premier obstacle imprévu ou en fin de borne, ou au premier échantillon de retour du contrôle.
- Build et sélection ciblée, dont les sept bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 361 tests ciblés réussis. Les trois pages se ferment à 2101 après trois fronts réels. C0 vérifie son contact nord, puis atteint le seuil ouest dans la ligne balayée. `T0x8002` est posé à 2508 et C0 suspend sur `@177`; arrêt avant que B reteste `@78`, verrou `0x04` maintenu. Retour du contrôle, vrai chargement et recette en jeu non exercés. [Mesures et limites](../../docs/event-entry-census.md#t22204--fermeture-de-la-troisième-boîte-et-relais-t8002-sur-253).

#### 🧪 T2.2.205 — Vérifier le retour du contrôle et borner une approche statique de 253/7

- Départ `ab7db7f0`. Conserver les huit bancs 252/253 et rejouer les 2508 échantillons de la seule arrivée reconstruite, sans seed.
- Au neutre, vérifier B `@78/@81/@84` et arrêter au premier retour de contrôle ou écart non qualifié. Mesurer positions, ordre B/C, verrous, flags, acteurs et effets sans faire marcher le héros.
- Si le retour est observé, borner dans les seules données de 253 au plus une approche pad vers le coffre 7, sans la jouer; distinguer sol, volumes, virages, budgets, arrêts et incertitudes.
- Build et sélection ciblée, dont les huit bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 362 tests ciblés réussis. À 2509, seul tick neutre après le relais, B lit `T0x8002`, pose `G0x0047` et rend le contrôle (`0x04 → 0x00`) sans mouvement du héros. Une approche est/neutre/nord vers 253/7 est bornée à 63 ticks dans les données, sans la jouer. Aucun vrai chargement, trajet ni interaction. [Mesures et limites](../../docs/event-entry-census.md#t22205--premier-retour-du-contrôle-sur-253-et-approche-statique-du-coffre).

#### 🧪 T2.2.206 — Suivre le seul corridor borné vers le coffre 253/7

- Départ `edc0ff70`. Conserver les neuf bancs 252/253 et rejouer les 2509 échantillons de la seule arrivée reconstruite, sans seed.
- Depuis `(133,199,16)` dans la même visite, suivre uniquement l'approche auditée : Droite au plus 19 ticks, neutre au plus 2, Haut au plus 42. Avant chaque segment, vérifier masque, empreinte, sol, volumes et marge; ne tourner que dans la bande, à force nulle.
- Arrêter à la première approche bornée, au premier contact exclusif avec 7, ou à tout obstacle, écart, verrou, attente non qualifiée ou fin de budget; ni autre itinéraire ni Carré. Mesurer positions, contacts, directions, scripts, flags, effets, audio et transitions.
- Build et sélection ciblée, dont les neuf bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 363 tests ciblés réussis. Droite 19, neutre 2 jusqu'aux forces nulles, Haut 39; arrêt à 2569 à `(179,3125;136,4375;16)`, 1,4375 px avant la face du coffre, sans contact ni Carré. Contrôle et flags inchangés. Interaction, vrai chargement et recette en jeu non exercés. [Mesures et limites](../../docs/event-entry-census.md#t22206--première-approche-du-coffre-2537-sans-interaction).

#### 🧪 T2.2.207 — Qualifier un contact, une prise et un retrait au coffre 253/7

- Départ `121cc0e9`. Conserver les dix bancs 252/253 et rejouer les 2569 échantillons de la seule arrivée reconstruite, sans seed.
- Revalider le balayage complet du seul prochain Haut; ne le jouer que si seul le coffre 7 peut tronquer H2. Arrêter si le contact n'est pas exclusif.
- Avec ce seul contact, mesurer une prise au pad (`F:131 @320/@323`, page `Shared_S009`, direction, latch et `MenuOpen` distinct de `MessageBox`), puis borner fermeture et recul jusqu'à libération du latch ou premier écart. Ni repositionnement, autre trajet, revisite, mutation ou injection.
- Build et sélection ciblée, dont les dix bancs et les sept exclusions. Un commit tests/plan/index/census sans modification de production, activation, lancement du jeu ni push.
- Validation : build et 364 tests ciblés réussis. H2 tronqué uniquement par 7 à 2570 (`−1,4375` sur `−1,625` px); un seul Carré à 2571, F après B/C, `Shared_S009` fermée à 3038, latch libéré au premier Bas à 3039, à `(179,3125;135,8125;16)`. Aucun gain d'inventaire; vrai chargement, revisite et recette en jeu non exercés. [Mesures et limites](../../docs/event-entry-census.md#t22207--une-prise-au-pad-et-libération-du-latch-de-2537).

#### 🧪 T2.2.208 — Comparer deux builds pour le coffre 253/7

- Départ `f36fff39`. Rejouer la même scène sans seed jusqu'au recul à 3039. Construire une version legacy et une version avec le seul tuple `253/Entities/7/F:131 @320`, `Shared_S009`, mode 0 sans rotation.
- Vérifier la paire F au tick 2570 avant de ne masquer que cette paire; comparer tous les états observés et toutes les autres instructions. La direction alignée ne démontre pas la parité hors axe.
- Retirer le tuple, reconstruire et vérifier que seule la garde native forcée 253/7 échoue. Repasser les onze bancs 252/253 et les sept exclusions. Un commit tests/plan/index/census sans activation ni changement de production.
- Validation : deux DLL distinctes, 3 040 états et 8 457 instructions identiques après retrait de la seule paire F legacy `@320/@323` (tick 2570). DLL legacy restaurée; seule la garde native forcée échoue, puis 365 tests ciblés réussissent. Vrai chargement, revisite, sauvegarde, audio et recette en jeu hors preuve. [Comparaison et reproduction](../../docs/event-entry-census.md#t22208--différentiel-natiflegacy-du-coffre-2537).

#### 🧪 T2.2.209 — Activer seulement le coffre 253/7

- Départ `34d8915a`. Activer exclusivement `253/Entities/7/F:131 @320`, `Shared_S009` (`0x09`, mode 0, sans rotation).
- Conserver les onze bancs 252/253. Remplacer la capture de deux builds par un différentiel en mémoire dans le même build, natif par défaut et legacy avant le premier tick via `ConfigureImmediateDialogueDispatch(native: false)`. Prouver la paire F legacy et son absence native avant toute comparaison.
- Mettre à jour les gardes exactes et vérifier le census des 483 cartes, 50/56 natifs et six exclusions. Un commit avec build et sélection ciblée, sans push.
- Validation : 3 040 états et 8 457 instructions identiques hors de la seule paire F legacy au tick 2570. Build et 365 tests ciblés réussis; census de 483 cartes sans diagnostic, 50/56 natifs et six exclusions exactes dont 358/12. Aucun autre candidat borné. Vrai chargement, audio, visuel, autres branches, revisite et sauvegarde restent à tester. [Census et limites](../../docs/event-entry-census.md#t22209--seul-le-f-du-coffre-2537-devient-natif).

#### 🧪 T2.2.210 — Borner la demande du portail nord 248/0

- Départ `5fd8d7fc`. Vérifier dans l'export la provenance, la hauteur, le sol, le masque, les volumes, Haut et la résolution de 248/0 vers 249, indépendamment de 252.
- Banc `ArcRun` sur 248 uniquement : mesurer B et les effets à l'ancre, au plus huit Haut si le corridor et le contrôle le permettent; arrêt au premier warp, obstacle, verrou, sortie sans prise ou fin de borne.
- Conserver les permanents 253/7, 302/9 et 372/8 et les six exclusions. Build et sélection ciblée, un commit tests/plan/index/census sans chargement de 249, changement de production ni push.
- Validation : build et 366 tests ciblés réussis. Après le neutre à `(732;424;160)`, le deuxième Haut atteint `(732;423;160)` et arme la demande vers 249 au premier contact de terrain. Le relais `B @428` reste en attente et les dix effets restent stables. Aucun chargement de 249 ni interaction avec 249/6. [Mesures et limites](../../docs/event-entry-census.md#t22210--le-portail-nord-2480-demande-249).

#### 🧪 T2.2.211 — Qualifier le premier neutre de l'arrivée reconstruite sur 249

- Départ `2623104b`. Reprendre uniquement la demande observée de 248/0 dans un `ArcRun` distinct, sans seed ni modification de flags. Vérifier la provenance, l'appui et l'animation d'adoption indépendamment de 253.
- Décoder les conditions de `MapEvents/1 B:130 @140` et des racines concurrentes. Mesurer un seul neutre, l'ordre B/C, le premier arrêt, les flags, acteurs et effets. Ne pas chercher le coffre ni essayer une autre branche.
- Conserver les gardes permanentes et les six exclusions. Un commit tests/plan/index/census, build et sélection ciblée sans changement de production ni push.
- Validation : build et 367 tests ciblés réussis. L'arrivée issue de 248/0 adopte Z16, puis un seul neutre confirme `B @140/@145 → @177/@179 → @187`, naissance du record 5, déplacement du record 0 et contrôle libre. Trace 11 B puis 2 A, aucun C/F ni mutation de flags. Pas de seed ni reprise de l'inventaire source; vrai chargement, suite de la scène et recette en jeu hors preuve. [Mesures et limites](../../docs/event-entry-census.md#t22211--premier-neutre-de-larrivée-reconstruite-sur-249).

#### 🧪 T2.2.212 — Borner le deuxième neutre de l'arrivée reconstruite sur 249

- Départ `a2b02b11`. Préserver le banc d'un neutre, décoder `B @188/@195` et les reprises concurrentes avant d'avancer; ne pas injecter l'inventaire.
- Jouer au plus un neutre supplémentaire. Mesurer la branche, la cadence et l'état; si un déplacement est requis, relever un seul corridor statique sans le parcourir. Ni contact avec 249/6, ni transition réelle.
- Conserver les permanents et les six exclusions. Un commit tests/plan/index/census, build et sélection ciblée sans changement de production ni push.
- Validation : build et 368 tests ciblés réussis. Au deuxième neutre, `B @188` est faux et `@195` revient à `@187`; 11 B puis 2 C, seul le record 5 passe de Z32 à Z36. Aucun verrou ni mutation de flags. Corridor statique jusqu'à la case `(13;21;1)` vérifié sans le parcourir; aucune suite de scène ni transition réelle. [Mesures et limites](../../docs/event-entry-census.md#t22212--deuxième-neutre-de-larrivée-reconstruite-sur-249).

#### 🧪 T2.2.213 — Mesurer le premier tronçon nord en 249

- Départ `212390a8`. Rejouer le préfixe exact des deux neutres et vérifier le volume, le portail réciproque, les acteurs et les reprises B/C avant Haut.
- Tenir Haut pendant au plus 26 ticks, sans corriger la pose. Arrêter au premier échantillon `Y<=264` ou dès un contact, une perte d'appui, un warp, un dialogue, un verrou ou la borne.
- Conserver permanents et exclusions, sans pivot, coffre, vrai chargement, activation, modification de production ou push. Un commit tests/plan/index/census, build et sélection ciblée.
- Validation : build et 369 tests ciblés réussis. Haut seul : Y264,3125 au 20e tick puis Y262,6875 au 21e, premier `Y<=264`, avec `−1,625 px/tick` en Y, sans contact ni warp. B reboucle et C repose le record 5 sans déplacer son volume; aucun flag posé. Pivot, seuil sud et suite de scène non joués. [Mesures et limites](../../docs/event-entry-census.md#t22213--premier-tronçon-nord-en-249).

#### 🧪 T2.2.214 — Borner le freinage et le début du tronçon est en 249

- Départ `5baedeaf`. Préserver les trois bancs et rejouer les deux neutres puis 21 Haut, sans correction de pose.
- Sonder le freinage et la ligne est réellement atteinte. Au plus huit neutres jusqu'à annulation des forces nord, puis Droite seule sur au plus 126 ticks. Arrêter au premier `X>=324`, à la sortie de l'attente `B @410` ou à la première interruption.
- Mesurer trajectoire, forces, cadence B/C et mutations, sans axe sud, coffre, vrai chargement, activation, modification de production ou push. Un commit tests/plan/index/census, build et sélection ciblée.
- Validation : build et 370 tests ciblés réussis. Deux neutres annulent la force nord à Y261,875. Le 53e Droite s'arrête à X259,96875 (échantillon 78), quand `B @410` sort et suspend à `@420`, avant X324. Aucun contact, warp, dialogue, verrou ni mutation de flags. Reste de l'axe est, seuil sud et suite de scène non joués. [Mesures et limites](../../docs/event-entry-census.md#t22214--freinage-et-début-du-tronçon-est-en-249).

#### 🧪 T2.2.215 — Borner la première prise du seuil sud en 249

- Départ `b633ac03`. Préserver les quatre bancs et rejouer le préfixe jusqu'à l'échantillon 78. Vérifier les bandes balayées et la première branche vraie, sans injection.
- Au plus 28 Droite vers X324, huit neutres en colonne 13 pour freiner, puis 52 Bas vers Y336. Arrêter au premier `B @188` vrai ou à la première interruption; mesurer tous les effets du tick entier.
- Préserver permanents et exclusions, sans suite de scène, coffre, vrai chargement, changement de production ou push. Un commit tests/plan/index/census, build et sélection ciblée.
- Validation : build et 371 tests ciblés réussis. 27 Droite, deux neutres jusqu'à X327, puis 48 Bas : Y336 est franchi à l'échantillon 154, `B @188` lit vrai au 155 et pose `G0x01E0`, verrou `0x04`, PC 207. Le héros finit à `(328,21875;338,25;16)` sous l'effet de la marche scriptée et de la force sud résiduelle. Aucun tick suivant ni coffre. [Mesures et limites](../../docs/event-entry-census.md#t22215--première-prise-du-seuil-sud-en-249).

#### 🧪 T2.2.216 — Borner la première marche forcée en 249

- Départ `ae0b42c6`. Préserver les cinq bancs et rejouer le premier verrou à l'échantillon 155. Décoder `B @207/@214`, sa suite et l'attente `@420`; sonder le balayage sous forces résiduelles.
- Au plus 64 neutres. Arrêter au premier changement de branche ou ordre, écrêtage, blocage ou autre interruption. Mesurer le test avant physique, H1/H2, forces, appui, B/C et PC du premier arrêt.
- Préserver permanents et exclusions, sans suite de scène, coffre, vrai chargement, changement de production ou push. Un commit tests/plan/index/census, build et sélection ciblée.
- Validation : build et 372 tests ciblés réussis. Cinq neutres : première entrée physique en colonne 14 à 159, lecture vraie de `B @207` à 160, ordre nord à `@217` puis suspension à PC 222. Déplacement terminal `(+1,21875;−0,8125)` jusqu'à `(339,1875;337,4375;16)`, sans écrêtage, blocage ni mutation de contrôle. Aucun tick suivant. [Mesures et limites](../../docs/event-entry-census.md#t22216--première-marche-forcée-en-249).

#### 🧪 T2.2.217 — Borner la marche nord verrouillée en 249

- Départ `0d972104`. Préserver les six bancs et rejouer le préfixe jusqu'à 160. Décoder `B @222` et sa suite immédiate; sonder le balayage avec reliquat est et vérifier les dépendances.
- Au plus 80 neutres jusqu'au premier vrai `@222` ou à la première interruption. Distinguer franchissement en ligne 13 et lecture B; relever l'ordre, les PC, H1/H2, l'appui et les mutations du tick terminal.
- Préserver permanents et exclusions, sans suite de scène, coffre, vrai chargement, changement de production ou push. Un commit tests/plan/index/census, build et sélection ciblée.
- Validation : build et 373 tests ciblés réussis. En 71 neutres, ligne 13 atteinte à 230, `B @222` vrai à 231 et ordre Idle; reste `−0,8125 px/tick` en Y à `(339,1875;222,875;16)`, sans écrêtage. PC 235, verrou `0x04`, `G0x01E0` stable, attente concurrente `@420` au compteur 153. Aucun tick suivant ni marche de Jess. [Mesures et limites](../../docs/event-entry-census.md#t22217--marche-nord-verrouillée-en-249).

#### 🧪 T2.2.218 — Borner la première marche de Jess en 249

- Départ `4ab301f0`. Préserver les sept bancs et rejouer le préfixe jusqu'à 231. Vérifier la provenance, les attentes `@239/@420`, les bandes, supports et volumes de Jess et du record 5.
- Au plus 28 neutres jusqu'au premier jalon ou à la première interruption. Mesurer B/C, départ et forces de Jess, pose relative du record 5, freinage du héros et tick terminal.
- Préserver permanents et exclusions, sans suite de scène, coffre, vrai chargement, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 374 tests ciblés réussis. En 28 neutres, arrêt à 259 sur `@420` (180→181, retour `@422/@397/FF @427`); Jess avance jusqu'à `(173,8125;136;16)`, `@239` lit 63 px sur 228 et reste suspendu. Le héros s'arrête dès 232; le record 5 suit la pose préphysique de Jess, X ramené au pixel entier. Aucun tick suivant. [Mesures et limites](../../docs/event-entry-census.md#t22218--première-marche-de-jess-en-249).

#### 🧪 T2.2.219 — Borner le premier virage de Jess en 249

- Départ `03684e2e`. Préserver les huit bancs, rejouer jusqu'à 259 et vérifier le balayage restant de Jess et du record 5 jusqu'au seuil de `@239`, pas résiduel au virage compris.
- Au plus 72 neutres. Arrêter au premier retour de `@239` ou à la première interruption. Mesurer la pose lue, la continuation B, les appuis, forces, déplacements et la relation C de 5.
- Préserver permanents et exclusions, sans poursuivre le nouveau jalon, coffre, vrai chargement, activation, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 375 tests ciblés réussis. En 68 neutres, arrêt à 327 : `@239` lit 229 px à X337,125 après le franchissement de X336 à 326, ordonne le sud et suspend à `@245`. H2 `+1,625/+1` est écrêté par le record 5 malgré `ForceAdjusted=0`; aucun tick de la suite. [Mesures et limites](../../docs/event-entry-census.md#t22219--premier-virage-de-jess-en-249).

#### 🧪 T2.2.220 — Borner la reprise sud de Jess et son premier arrêt en 249

- Départ `99d5ced0`. Préserver les neuf bancs et rejouer jusqu'à 327. Vérifier les bandes balayées, le placement de 5 par C, le seuil de `@245` et les dépendances avant le prochain arrêt.
- Au plus 40 neutres. Ne continuer qu'avec progression et appui, le seul écrêtage autorisé venant de 5. Arrêter au premier retour de `@245` ou à la première interruption, sans fermer une éventuelle boîte.
- Préserver permanents et exclusions, sans suite de scène, coffre, vrai chargement, activation, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 376 tests ciblés réussis. Chaque neutre fait avancer Jess de 1 px malgré l'écrêtage H2 par 5, sans `ForceAdjusted`. Seuil physique à 358, lecture vraie de `@245` à 359; la première page locale s'ouvre en mode `0x14` et B reste à `@254`, sans fermer la boîte ni avancer d'un tick. [Mesures et limites](../../docs/event-entry-census.md#t22220--reprise-sud-de-jess-et-première-boîte-en-249).

#### 🧪 T2.2.221 — Borner la première fermeture et la reprise de Jess en 249

- Départ `41be516b`. Préserver les dix bancs, rejouer jusqu'à 359 et relever les deux pages de `M249_S000` sans publier leur texte. Décoder `@254` et le premier arrêt de sa suite.
- Calculer une borne à 50 Hz avant le pad. Utiliser uniquement des fronts isolés Carré sur pages prêtes et des neutres; arrêter au premier retour de `@254` après fermeture ou à la première interruption inattendue.
- Préserver permanents et exclusions, sans poursuivre la nouvelle marche, coffre, vrai chargement, activation, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 377 tests ciblés réussis. Borne de 765 ticks à 50 Hz, 695 joués et deux fronts Carré isolés. Fermeture déclenchée à 1036, effective à 1054; `@254` reprend sur ce même tick, `@255` suspend avec animation 1 vers le sud, forces et déplacement nuls. Aucun tick suivant. [Mesures et limites](../../docs/event-entry-census.md#t22221--première-fermeture-et-reprise-de-jess-en-249).

#### 🧪 T2.2.222 — Borner les 16 derniers pixels sud de Jess en 249

- Départ `bcb8a4c3`. Préserver les onze bancs, rejouer jusqu'à 1054 et vérifier `@255/@259/@261`, le balayage des deux volumes et les dépendances.
- Au plus 22 neutres. Arrêter au premier retour de `@255` ou à la première interruption; l'écrêtage par 5 ne permet de continuer qu'avec progression et appui. Mesurer la première physique, le seuil, les forces et les effets du tick terminal.
- Préserver permanents et exclusions, sans poursuivre le nouveau jalon, coffre, vrai chargement, activation, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 378 tests ciblés réussis. En 18 neutres, premier demi-pas à 1055, seuil physique à 1071, retour de `@255` à 1072. `@259` donne Idle, `@261` suspend à PC 262; Jess termine à Y186,5 après un pas de 1 px sans écrêtage, même sous Idle. Aucun tick suivant. [Mesures et limites](../../docs/event-entry-census.md#t22222--fin-de-la-marche-sud-de-jess-en-249).

#### 🧪 T2.2.223 — Borner le retrait du record 5 et la reprise de B en 249

- Départ `a5f12443`. Préserver les douze bancs et rejouer jusqu'à 1072. Décoder `@262` et sa continuation jusqu'au prochain point de suspension; vérifier la provenance et les volumes.
- Jouer un neutre au plus. Observer retrait, forces et appuis, traitement de C et effets naturels jusqu'au premier arrêt du tick. Ne pas injecter de dépendance ni poursuivre le jalon.
- Préserver permanents et exclusions, sans suite de scène, coffre, vrai chargement, activation, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 379 tests ciblés réussis. À 1073, `@262` marque le record 5, recyclé sans C; l'attribution d'objet attend le retour du sous-programme et la demande XA `@432` est ignorée. Arrêt à `@434`, attente initialisée au compteur 0; force de Jess annulée sans déplacement. [Mesures et limites](../../docs/event-entry-census.md#t22223--retrait-du-record-5-et-première-attente-en-249).

#### 🧪 T2.2.224 — Borner la sortie de l'attente `@434` en 249

- Départ `53a1c5e8`. Préserver les treize bancs autonomes et rejouer jusqu'à 1073. Décoder `@434`, `@436` et la première suspension suivante; vérifier les dépendances et uniquement les métadonnées utiles du dialogue.
- Au plus 31 neutres, aucun bouton. Distinguer compteur 30 et sortie; arrêter sur la première avance de `@434` ou avant en cas d'événement inattendu ou de dépendance manquante. Observer retour de sous-routine, cadence B/C, retrait des listes, poses, contrôle, inventaire et flags; laisser toute boîte ouverte.
- Préserver permanents et exclusions, sans attribution forcée, coffre, vrai chargement, activation, audio supposé, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 380 tests ciblés réussis. Éviction de 5 de la liste moteur à 1074; compteur 30 encore bloqué à 1103. Au 31e neutre (1104), B ouvre `M249_S007` sous `0x14`, masque 4, puis suspend à PC 443, retour 267. Boîte laissée ouverte sans attribution ni tick suivant. [Mesures et limites](../../docs/event-entry-census.md#t22224--sortie-de-lattente-434-en-249).

#### 🧪 T2.2.225 — Borner la fermeture scriptée et le retour de B en 249

- Départ `ef2370bb`. Préserver les quatorze bancs et rejouer jusqu'à 1104. Décoder `@443/@444/@447/@448/@449`, puis le chemin immédiat depuis `@267`; vérifier la provenance des entrées utiles, y compris les conditions et le plafond du gant si lus.
- Mesurer les métadonnées de page, déduire une borne à 50 Hz et jouer uniquement des neutres. Distinguer demande, coulisse, fermeture effective et retour. Arrêter à la première suspension du tick de retour, ou avant si une dépendance manque ou si survient un événement inattendu.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation, audio supposé, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 381 tests ciblés réussis. Demande à 1105, coulisse à 1196, fermeture et retour à 1214 (110 neutres sur 131). `@267` accorde naturellement le gant (0 → 1, plafond 1), puis B suspend à `@269`, compteur 0, contrôle `0x04`, sans autre mutation d'inventaire ni flag. [Mesures et limites](../../docs/event-entry-census.md#t22225--fermeture-scriptée-et-attribution-du-gant-en-249).

#### 🧪 T2.2.226 — Borner la sortie du délai `@269` en 249

- Départ `5288bdac`. Préserver les quinze bancs et rejouer jusqu'à 1214. Décoder `@269` et la première suspension qui suit; vérifier la provenance des entrées utiles et sonder un trajet seulement si un ordre de marche peut prendre effet.
- Au plus 81 neutres, aucun bouton. Distinguer compteur 80 et sortie, mesurer les effets naturels du tick terminal, puis arrêter sans franchir le jalon ni fermer une éventuelle nouvelle boîte. Arrêt anticipé sur événement inattendu ou dépendance non reconstruite.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation, audio supposé, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 382 tests ciblés réussis. Compteur 80 encore bloqué à 1294; au 81e neutre (1295), `@269` avance et `00 @271` suspend à PC 272. `@272` non exécuté, aucun dialogue ni mouvement, contrôle `0x04` et gant acquis inchangés. [Mesures et limites](../../docs/event-entry-census.md#t22226--sortie-du-délai-269-en-249).

#### 🧪 T2.2.227 — Borner l'ouverture et la reprise de `M249_S001`

- Départ `f3784f7f`. Préserver les seize bancs, rejouer jusqu'à 1295 et décoder `@272`, l'attente de boîte et la reprise. Vérifier mode, provenance et métadonnées des pages sans publier de texte.
- Qualifier l'ouverture au premier neutre, puis utiliser une borne calculée à 50 Hz et le vrai pad adapté au masque observé. Arrêter à la reprise et à sa première suspension, ou avant sur une branche non bornée, un événement inattendu ou une dépendance manquante.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation, audio supposé, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 383 tests ciblés réussis. Ouverture à 1296 (mode 1, masque 3), deux fronts Carré isolés, reprise à 1899 en 604 ticks sur 663. `00 @276` suspend à PC 277 sous `0x04`, sans naissance ni mutation de stock ou de flags. [Mesures et limites](../../docs/event-entry-census.md#t22227--ouverture-et-reprise-de-m249_s001-en-249).

#### 🧪 T2.2.228 — Borner les naissances de `@277` en 249

- Départ `988b4d8e`. Préserver les dix-sept bancs et rejouer jusqu'à 1899. Décoder `@277` et la suite jusqu'à la première suspension; vérifier la provenance des records, racines A/C, volumes et dépendances.
- Si la provenance suffit, jouer un seul neutre. Relever naissances, activations naturelles, poses et contacts, cadence des programmes et premier PC suspendu sans poursuivre. Sinon borner le manque sans injection.
- Préserver permanents et exclusions, sans coffre, vrai chargement, activation du port, audio supposé, changement de production ou push. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 384 tests ciblés réussis. À 1900, records 2/3 aux slots 6/7, sans A/C. Le record 2 devient la cible caméra et logique, prend son premier pas ouest; B reste à `@296` (`ForceAdjusted=0`). Aucun autre tick, dialogue ni changement de contrôle, de flags ou d'inventaire. [Mesures et limites](../../docs/event-entry-census.md#t22228--naissances-de-277-en-249).

#### 🧪 T2.2.229 — Borner le premier écrêtage ouest du bloc 2 en 249

- Départ `cf0599ff`. Préserver les dix-huit bancs et rejouer jusqu'à 1900. Décoder `@296` et sa reprise jusqu'à la première suspension; sonder la bande ouest avec les appuis et le masque réels.
- Si la provenance suffit, au plus 64 neutres. Distinguer intégration, écrêtage, pas nul, `ForceAdjusted` physique et lecture B; arrêter à la première suspension de la reprise, ou plus tôt sur événement inattendu, dépendance non reconstruite ou fin de borne.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 385 tests ciblés réussis. À 1964, après 64 neutres, les blocs 2/3 sont intégrés, 2 est à `(180,5625;254;48)` et B reste à `@296`. Aucun écrêtage ni pas nul mesuré. Le bloc 3 est un obstacle plausible au-delà de la borne, sans contact ni reprise observés. [Mesures et limites](../../docs/event-entry-census.md#t22229--bande-ouest-et-attente-296-en-249).

#### 🧪 T2.2.230 — Mesurer le contact des blocs et la reprise de `@296` en 249

- Départ `d2eaf7f4`. Préserver les dix-neuf bancs et rejouer jusqu'à 1964. Confirmer le premier obstacle attendu, les empreintes, les masques et les appuis des blocs intégrés.
- Au plus 24 neutres. Distinguer pas écrêté, pas nul, flag physique et lecture B; arrêter à la première suspension de la reprise ou plus tôt sur événement inattendu, dépendance non reconstruite ou fin de borne.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 386 tests ciblés réussis. À 1984, le bloc 3 écrête le pas de 2 à X132; à 1985, pas nul et `ForceAdjusted=1` en physique; à 1986, B lit le flag, demande SFX 61 sans lecteur et suspend à `@302`. Arrêt après 22 neutres, aucun tick suivant. [Mesures et limites](../../docs/event-entry-census.md#t22230--contact-des-blocs-et-reprise-de-296-en-249).

#### 🧪 T2.2.231 — Borner l'attente `@302` après le contact des blocs en 249

- Départ `f7999f66`. Préserver les vingt bancs et rejouer jusqu'à 1986. Décoder `@302` jusqu'à la prochaine suspension, confirmer les racines actives et les dépendances du mouvement résiduel.
- Au plus 21 neutres; mesurer le contact, `ForceAdjusted`, le suivi caméra, le compteur à 20, puis la première suspension de la sortie. Arrêt plus tôt sur événement inattendu ou dépendance non reconstruite.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 387 tests ciblés réussis. À 1987, force, propriétaire X et `ForceAdjusted` disparaissent sans mouvement. Compteur 20 encore suspendu à 2006; à 2007, `00 @304` cède à PC 305 et aucun record ne naît. Arrêt après 21 neutres. [Mesures et limites](../../docs/event-entry-census.md#t22231--sortie-de-lattente-302-en-249).

#### 🧪 T2.2.232 — Qualifier l'activation du record 1 et borner le premier mouvement en 249

- Départ `356a6805`. Préserver les vingt-et-un bancs et rejouer jusqu'à 2007. Décoder `2D 01 @305`, la première suspension, les racines et les dépendances du record 1.
- Jouer un neutre et mesurer la naissance et les traitements du tick. Ne poursuivre jusqu'au premier seuil et à sa suspension que si le mouvement, les dépendances, le balayage et la borne de 64 neutres sont reconstruits avant le pad; arrêter plus tôt sur événement inattendu.
- Préserver permanents et exclusions, sans fermer de nouvelle boîte, injecter d'état, ouvrir de coffre, effectuer de vrai chargement, activer le port, supposer l'audio ou modifier la production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 388 tests ciblés réussis. Septimus naît à 2008 (slot 8, parent 2), prend B sans déplacer la cible caméra, puis parcourt la bande nord sans contact. Le 51e neutre (2058) lit le seuil et suspend à `@324` après un pas est de Septimus, sans déplacement des blocs. Recette en jeu non exercée. [Mesures et limites](../../docs/event-entry-census.md#t22232--naissance-de-septimus-et-marche-nord-en-249).

#### 🧪 T2.2.233 — Qualifier les deux marches est jusqu'à la sortie de `@324` en 249

- Départ `cf85643c`. Préserver les vingt-deux bancs, rejouer jusqu'à 2058 et décoder la sortie de `@324` jusqu'à sa première suspension. Vérifier la provenance des états lus et les bandes synchrones de Septimus et du bloc 2, y compris les ordres du tick terminal.
- Au plus 64 neutres. Mesurer appuis, forces, deltas, seuil lu avant physique, poses, cibles, cadence, contrôle, gant, drapeaux et effets. Arrêter au premier tick de reprise ou plus tôt sur événement inattendu ou dépendance non reconstruite. Ne fermer aucune nouvelle boîte.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 389 tests ciblés réussis. Au 60e neutre (2118), B lit 146 px avant physique, demande l'arrêt de Septimus et suspend sur 2 à `@332`. Pas est résiduel de Septimus et pas entier de 2, suivi caméra inchangé, aucun contact ni tick de suite. Recette en jeu non exercée. [Mesures et limites](../../docs/event-entry-census.md#t22233--marches-est-et-sortie-de-324-en-249).

#### 🧪 T2.2.234 — Qualifier la sortie de `@332` et sa première suspension en 249

- Départ `ceb547bc`. Préserver les vingt-trois bancs et rejouer jusqu'à 2118. Décoder la sortie de `@332`, vérifier ses dépendances et borner la bande du bloc 2, le reliquat de Septimus et les ordres du tick terminal.
- Au plus 24 neutres, arrêt au premier tick de reprise ou sur anomalie. Mesurer seuil avant physique, poses, forces, appuis, deltas, cibles et ordre d'exécution; laisser ouverte toute boîte du tick terminal.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 390 tests ciblés réussis. Au 20e neutre (2138), B lit 48 px, rend la caméra au héros, recycle les blocs 2/3 avant leur physique et suspend à `@349` avec `M249_S004` ouvert sur Septimus. Aucun tick de suite. Recette en jeu non exercée. [Mesures et limites](../../docs/event-entry-census.md#t22234--sortie-de-332-retrait-des-blocs-et-message-de-septimus-en-249).

#### 🧪 T2.2.235 — Qualifier la fermeture de `M249_S004` et la reprise de `@349` en 249

- Départ `e9c3d813`. Préserver les vingt-quatre bancs et rejouer jusqu'à 2138. Borner la page à 50 Hz par ses métadonnées et décoder la reprise jusqu'à la première suspension; vérifier les dépendances avant le pad.
- Jouer des neutres et un front Carré isolé seulement sur une page prête. Mesurer fermeture, éviction moteur des blocs, acteurs, forces, cadence, cibles, effets et contrôle; s'arrêter à la première reprise de B, ou plus tôt sur anomalie ou fin de borne.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 391 tests ciblés réussis. Éviction moteur des blocs à 2139; page prête à 2469, front Carré à 2470 et fermeture à 2489 (351 ticks). B suspend à PC 351 au tick de fermeture, caméra sur le héros et contrôle revenu à `0x04`, sans autre boîte ni tick de suite. Recette en jeu non exercée. [Mesures et limites](../../docs/event-entry-census.md#t22235--fermeture-de-m249_s004-et-reprise-de-349-en-249).

#### 🧪 T2.2.236 — Qualifier la reprise de PC 351 et le prochain événement en 249

- Départ `4accdc7a`. Préserver les vingt-cinq bancs et rejouer jusqu'à 2489. Identifier la cible réelle de `43 00 @351`, les dépendances du chemin et le premier événement significatif.
- Au plus 64 neutres, uniquement à travers les ruptures et attentes bornées avant le pad. Arrêter au premier nouveau dialogue, retour de contrôle ou seuil de mouvement et son arrêt, ou plus tôt sur anomalie; laisser ouverte toute nouvelle boîte.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 392 tests ciblés réussis. À 2490, `43 00` recible B sur Jess (record 0), puis `M249_S002` s'ouvre et suspend B à `@356`. La caméra reste sur le héros; aucun mouvement ni tick suivant. Recette en jeu non exercée. [Mesures et limites](../../docs/event-entry-census.md#t22236--reprise-de-pc-351-et-message-de-jess-en-249).

#### 🧪 T2.2.237 — Qualifier la fermeture de `M249_S002` et la reprise de `@356` en 249

- Départ `2f1488eb`. Préserver les vingt-six bancs et rejouer jusqu'à 2490. Borner la page à 50 Hz par ses jetons, ralentissements et défilement; décoder et vérifier le chemin terminal avant le pad.
- Jouer des neutres et un front Carré isolé sur page prête. Arrêter à la première reprise de B, sauf simple rupture documentée autorisant un seul neutre supplémentaire. Mesurer fermeture, cibles, forces, cadence, inventaire, drapeaux et contrôle; laisser ouverte toute nouvelle boîte.
- Préserver permanents et exclusions, sans injection, coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 393 tests ciblés réussis. À 2661, dans la borne de 171 ticks, la fermeture reprend B à `@356` et ouvre `M249_S005` sur Septimus avant suspension à `@362`. Aucun neutre supplémentaire ni recette en jeu. [Mesures et limites](../../docs/event-entry-census.md#t22237--fermeture-de-m249_s002-et-ouverture-de-m249_s005-en-249).

#### 🧪 T2.2.238 — Qualifier la fermeture de `M249_S005` et la reprise de `@362` en 249

- Départ `2024098b`. Préserver les vingt-sept bancs et rejouer jusqu'à 2661. Borner la page à 50 Hz par ses métadonnées et décoder le chemin terminal avant le pad.
- Jouer des neutres et des fronts Carré isolés sur page prête. Arrêter à la première suspension naturelle après fermeture, sauf simple rupture documentée autorisant un seul neutre supplémentaire. Mesurer boîte, contrôle, cible B, caméra, forces, cadence, inventaire et drapeaux; laisser ouverte toute nouvelle boîte.
- Préserver permanents et exclusions, sans coffre, vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 394 tests ciblés réussis. À 3076, dans la borne de 415 ticks avec un seul front Carré, `M249_S005` se ferme et B suspend à `37 01 @363` avec marqueur 363, compteur 0 et contrôle `0x04`. Aucun tick suivant ni recette en jeu. [Mesures et limites](../../docs/event-entry-census.md#t22238--fermeture-de-m249_s005-et-attente-363-en-249).

#### 🧪 T2.2.239 — Qualifier la sortie de l'attente `@363` et la fin de B en 249

- Départ `1c4de08d`. Préserver les vingt-huit bancs et rejouer jusqu'à 3076. Décoder l'attente, le test audio et les branches; vérifier les dépendances avant le pad.
- Jouer uniquement des neutres dans la borne décodée (au plus 64 ticks). Arrêter au premier nouveau jalon et à sa suspension du même tick, ou plus tôt sur anomalie. Si le contrôle revient, borner une seule approche statique du coffre, sans la jouer ni toucher 249/6.
- Préserver permanents et exclusions, sans vrai chargement, activation du port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 395 tests ciblés réussis. À 3079, après trois neutres, B a lu `A8=0` sans lecteur, pose `G0x01E1`, recible le héros, rend le contrôle et termine à `@379`. Approche statique de 272,3125 px, arrêt proposé à 9 px du coffre; aucun tick après 3079 ni recette en jeu. [Mesures et limites](../../docs/event-entry-census.md#t22239--sortie-de-363-et-retour-du-contrôle-en-249).

#### 🧪 T2.2.240 — Qualifier l'approche au pad du coffre 249/6 sans contact

- Départ `2d582d50`. Préserver les vingt-neuf bancs et rejouer jusqu'à 3079. Vérifier les racines qui reprennent, le contrôle, les flags, le gant et les dépendances de déplacement.
- Rejouer uniquement les trois segments vers Y240, X180 et Y144, avec un budget dérivé des vitesses et du freinage (180 ticks au plus). Sonder chaque bande réelle avant de jouer, mesurer l'annulation des forces aux pivots et arrêter au premier échantillon aligné et séparé du coffre de 9 px au plus, ou plus tôt sur anomalie.
- Aucun pas suivant, contact, Carré/F, autre route, vrai chargement, activation de port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 396 tests ciblés réussis. En 142 ticks, deux pivots à forces nulles puis arrêt à 3221, empreinte X entièrement alignée et marge de 7,4375 px. Aucun contact, tick suivant ni recette en jeu. [Mesures et limites](../../docs/event-entry-census.md#t22240--approche-au-pad-sans-contact-du-coffre-2496).

#### 🧪 T2.2.241 — Qualifier le coffre legacy 249/6 jusqu'à la libération du latch

- Départ `f3463c8f`. Préserver les trente bancs et rejouer jusqu'à 3221. Sonder le dernier balayage et jouer au plus cinq Haut, jusqu'au premier contact exclusif avec 249/6.
- Depuis ce contact, jouer un seul front Carré, vérifier le F legacy, le menu, la rotation et le latch. Borner la page à 50 Hz par ses métadonnées, fermer sur page prête et arrêter au premier recul Bas qui libère le latch, ou plus tôt sur anomalie.
- Aucun pas suivant, réouverture, revisite, comparaison temporaire, vrai chargement, activation de port, audio supposé ou changement de production. Un commit tests/census/plan/index, build et sélection ciblée.
- Validation : build et 397 tests ciblés réussis, avec 248/249, les gardes permanentes et les six exclusions. Contact à 3226, unique F legacy à 3227, fermeture après 467 ticks et libération du latch au premier Bas à 3695. Aucun tick suivant ni recette en jeu. [Mesures et limites](../../docs/event-entry-census.md#t22241--coffre-legacy-2496-et-libération-du-latch).

#### 🧪 T2.2.242 — Comparer deux builds pour le coffre 249/6

- Départ `67e651b8`. Préserver les 31 bancs et rejouer la même arrivée reconstruite jusqu'au recul 3695, d'abord en legacy puis avec le seul tuple temporaire, selon le protocole de T2.2.208.
- Capturer les états ordonnés et toute la trace depuis l'adoption. Vérifier la paire F legacy au tick 3226, son absence en natif et la direction hors axe du coffre. Après retrait de cette seule paire, comparer les captures octet pour octet, sans masquer le XA dégradé ni les transitions du scénario.
- Retirer le tuple et les captures, reconstruire et vérifier que seule l'attente native forcée échoue. Build et sélection 248/249, gardes permanentes et six exclusions ; aucun changement de production, vrai chargement, lancement du jeu ni push.
- Validation : 3 696 états et 16 680 instructions identiques octet pour octet après retrait des deux F au tick 3226. Parité hors axe (`0x08` contre `0x00` vers le héros). DLL legacy restaurée à l'identique, seul échec forcé sur la paire F, puis 398 tests ciblés réussis. Aucune recette en jeu. [Mesures et limites](../../docs/event-entry-census.md#t22242--différentiel-natiflegacy-du-coffre-2496).

#### 🧪 T2.2.243 — Activer seulement le coffre 249/6

- Départ `fc25c84f`. Activer uniquement `249/Entities/6/F:131 @480 → Shared_S009` (`0x09`, mode 0, `FaceHero: false`) via le sélecteur existant.
- Remplacer la capture de T2.2.242 par un différentiel permanent en mémoire dans le même build, du même ancrage jusqu'au recul 3695. Vérifier la seule paire F legacy, son absence en natif, les états et instructions ordonnés et la non-rotation hors axe.
- Conserver les 31 bancs et gardes permanentes, vérifier les cinq exclusions exactes et le census attendu des 483 cartes, 51/56 natifs. Build et sélection ciblée, un commit sans lancement du jeu ni push.
- Validation : 3 696 états et 16 680 instructions identiques hors de la seule paire F legacy au tick 3226 ; non-rotation hors axe et latch libéré au premier Bas à 3695. Build et 398 tests ciblés réussis ; 483 cartes sans diagnostic, 51/56 natifs et cinq exclusions. Vrai chargement, audio, visuel, autres branches, revisite et sauvegarde restent à tester. [Census et limites](../../docs/event-entry-census.md#t22243--seul-le-f-du-coffre-2496-devient-natif).

#### 🧪 T2.2.244 — Borner la demande du portail nord 297/0 vers 298

- Départ `750576a2`. Vérifier sur l'export 297 la provenance de T2.2.190, la résolution de 298, l'ancre, le masque, le sol et le corridor du portail nord, sans transposer les mesures des autres cartes.
- Monter uniquement 297 dans `ArcRun`, sans bottes, seed, remappage ni autre pose. Mesurer B et les effets au neutre, puis au plus huit Haut si le corridor et le contrôle le permettent. Arrêter au premier warp, obstacle, verrou, sortie sans prise ou fin de borne.
- Build et sélection ciblée avec les permanents 249/6, 253/7, 302/9, 372/8 et les cinq exclusions. Aucun chargement de 298, contournement de la boutique, changement de production, lancement du jeu ni push.
- Validation : cinq racines B et quatre effets à l'ancre ; premier warp au deuxième Haut à `(732;423;160)`, requête 298 en attente sans passage au `GameManager`. Build et 399 tests ciblés réussis ; 14 références sur 297 sans diagnostic. Chargement, boutique et recette en jeu hors preuve. [Mesures et limites](../../docs/event-entry-census.md#t22244--le-portail-nord-2970-demande-298).

#### 🧪 T2.2.245 — Borner le premier neutre à l'arrivée reconstruite sur 298

- Départ `264cb4b8`. Préserver le banc autonome 297/0 et réutiliser sa demande mesurée dans un `ArcRun` distinct pour 298, sans seed ni injection de flags ou d'objets.
- Vérifier l'appui, le masque, l'orientation et l'Idle d'adoption. Décoder les racines B/A/C atteignables et comparer leurs lectures à la provenance : ne pas jouer si un chemin exige des compteurs non hérités.
- Au plus un neutre, jusqu'aux suspensions naturelles du tick ; relever l'ordre, les acteurs, les volumes, le contrôle, les dialogues et les mutations. Aucun pas vers le coffre, autre branche ou chargement réel. Build, sélection ciblée et un commit sans changement de production ni push.
- Validation : un neutre à `(132;296;16)`, Idle au nord ; 32 instructions B/A sans lecture des trois compteurs non hérités, naissances 8 puis 6 et une notification de cellule sans changement de bits. Build et 400 tests ciblés réussis ; 28 références sur 298 sans diagnostic. Vrai chargement, suite de la boutique et recette en jeu hors preuve. [Mesures et limites](../../docs/event-entry-census.md#t22245--un-seul-neutre-à-larrivée-nord-reconstruite-sur-298).

#### 🧪 T2.2.246 — Borner la reprise des attentes à l'ancre nord de 298

- Départ `a3376136`. Préserver les deux bancs autonomes et rejouer le premier neutre à l'identique. Décoder les sorties des cinq `37 01`, les tests d'acteurs et d'appui, `B2` et les relais C locaux/sprite avant tout tick supplémentaire.
- Au plus deux neutres sans déplacement jusqu'à la première reprise prouvée, ou arrêt plus tôt sur dépendance non reconstruite ou événement inattendu. Relever trace, acteurs, volumes, contrôle, dialogues et mutations. Si le contrôle est libre, borner une seule route nord sur sondes, sans pad directionnel ni contact.
- Build et sélection ciblée, census et un commit ; pas d'activation, de changement de production, de chargement réel, de lancement du jeu ni de push.
- Validation : deux neutres supplémentaires, premier relais C local vers C4 puis reprise des cinq attentes au neutre 3. Cinq `B2` sautés avec `Result=0` et groupe porté vide ; aucune nouvelle branche de dialogue. Une route sondée sur 13 cellules jusqu'à 5 px du coffre, sans déplacement ni contact. Build et 401 tests ciblés réussis ; 14/28 références sur 297/298 sans diagnostic. Trajet en jeu et branches ultérieures hors preuve. [Mesures et limites](../../docs/event-entry-census.md#t22246--première-reprise-des-attentes-sur-298).

#### 🧪 T2.2.247 — Borner au pad la route nord de 298 avant le coffre

- Départ `d1f1df5b`. Préserver les trois bancs autonomes et rejouer les trois neutres à l'identique. Vérifier la bande obtenue, ses appuis, volumes, portails et lectures B/C avant chaque segment de la seule polyligne sondée, sans modifier l'état de boutique.
- Haut vers Y216 en colonne 5, Droite vers X180, Haut vers Y140 ; freiner jusqu'aux forces nulles avant chaque pivot, sans correction de pose. Déduire les bornes des vitesses mesurées (130 ticks au plus). Arrêter à la première pose alignée à plus de 0 et au plus 5 px du coffre, ou au premier écart de sécurité.
- Relever pivots, forces, séparation, ordre et premier écart des boucles, acteurs, sol et mutations. Aucun pas de plus, contact, Carré/F, autre route, changement de production, activation, vrai chargement, lancement du jeu ni push.
- Validation : pivots naturels à `(132;216,375;16)` et `(180,75;216,375;16)`, rangée 14 vérifiée avant Droite ; arrêt image 124 à `4,1875` px du coffre, sans contact. Les boucles alternent sans nouvel embranchement, 300 `B2` sautés à zéro restent visibles. Build et 402 tests ciblés réussis ; 14/28 références 297/298 sans diagnostic. Chargement réel, coffre et recette en jeu hors preuve. [Mesures et limites](../../docs/event-entry-census.md#t22247--trajet-au-pad-jusquavant-le-coffre-2989).

#### 🧪 T2.2.248 — Qualifier le coffre 298/9 en legacy jusqu'au recul

- Départ `44031c57`. Préserver les quatre bancs autonomes et rejouer jusqu'à l'image 124. Sonder la dernière bande puis au plus trois Haut, jusqu'au premier contact exclusif ou à la première divergence.
- Depuis ce seul contact, mesurer un front Carré, la prise F legacy, son identité, mode et rotation, la fermeture sur pages prêtes et le premier recul qui libère le latch. Borner le dialogue par ses métadonnées et le recul avant le pad.
- Relever l'ordre B/C/F et les états de boutique, héros, coffre et scène. Aucun port, capture temporaire, autre trajet, vrai chargement, audio supposé, changement de production, lancement du jeu ni push.
- Validation : contact exclusif image 127, Carré image 128 avec B → C → F `@1652/@1655` et menu `Shared_S002`, fermeture image 315, premier Bas et libération du latch image 316 à `0,8125` px. Build et 403 tests ciblés réussis ; 14/28 références 297/298 sans diagnostic. Recette en jeu hors preuve. [Mesures et limites](../../docs/event-entry-census.md#t22248--contact-et-recul-du-coffre-legacy-2989).

#### 🧪 T2.2.249 — Comparer deux builds pour le coffre 298/9

- Départ `df837498`. Conserver les cinq bancs et rejouer le seul parcours autorisé jusqu'à l'image 316 dans deux builds réels, legacy puis avec le seul tuple temporaire `298/Entities/9/F:136 @1652`, `Shared_S002`, mode 0, sans rotation.
- Comparer les états depuis l'ancrage et la trace ordonnée, octet pour octet après vérification et retrait de la seule paire F legacy au tick 127. Ne masquer aucun autre événement ou état.
- Retirer le tuple et les captures, reconstruire la DLL legacy, vérifier l'échec de la seule garde native forcée puis la sélection ciblée sans forçage. Aucun port permanent, changement de production livré, lancement du jeu ni push.
- Validation : 317 états et 3 723 instructions identiques octet pour octet après retrait des deux F au tick 127, dont 320 `B2` sautés conservés. DLL legacy restaurée à l'identique, seul échec forcé sur la paire F, puis 404 tests ciblés réussis. Aucune recette en jeu. [Mesures et limites](../../docs/event-entry-census.md#t22249--différentiel-natiflegacy-du-coffre-2989).

#### 🧪 T2.2.250 — Activer seulement le coffre 298/9

- Départ `cc6e0c6a`. Ajouter uniquement le tuple `298/Entities/9/F:136 @1652` pour `Shared_S002`, mode 0, sans rotation.
- Remplacer la capture de T2.2.249 par un différentiel permanent en mémoire dans le même build. Vérifier la seule paire F legacy et son absence native avant toute comparaison, jusqu'au premier Bas à l'image 316.
- Conserver les cinq bancs et les permanents précédents ; vérifier les quatre exclusions, le build, la sélection ciblée et le census agrégé. Un commit sans lancement du jeu ni push.
- Validation : 317 états et 3 723 instructions identiques hors de la seule paire F legacy au tick 127 ; 320 `B2` sautés conservés, latch libéré au premier Bas à 316. Build et 404 tests ciblés réussis ; 483 cartes sans diagnostic, 52/56 natifs et quatre exclusions. Vrai chargement, audio, visuel, achats, groupe porté non vide, autres branches, revisite et sauvegarde restent à tester. [Census et limites](../../docs/event-entry-census.md#t22250--seul-le-f-du-coffre-2989-devient-natif).

#### 🧪 T2.2.251 — Recenser les provenances d'arrivée sur 242

- Départ `0ee3461b`. Conserver le banc autonome de T2.2.44, sans assimiler son repositionnement ni `NotifyPresenterClosed` à une arrivée ou à une fermeture au pad.
- Relever sur l'export en lecture seule les portails et transitions scriptées résolus vers 242. Séparer ID et index puis comparer les poses et états de provenance à `B:129` et au record 4.
- Proposer au plus un prochain jalon sans injection, borné et justifié. Si la provenance manque, noter le manque et s'arrêter. Aucun nouveau rejeu, port, suivi d'owner dynamique, lancement du jeu ni push.
- Validation statique : 241/0 arrive hors B ; les deux `0x53` de 95 et 198 arrivent dans B avec des conditions distinctes. Quatre portails sont internes. Aucun ancrage source naturel attesté ne justifie un prochain essai au pad. Census 242 : cinq racines sans diagnostic, 52/56 natifs et quatre exclusions inchangés. [Relevé et limites](../../docs/event-entry-census.md#t22251--provenances-darrivée-sur-242).

### ⏳ T2.3 — Porter les comportements IA restants par famille

- Objectif : remplacer la part d'IA qui dépend encore des programmes PSX, sans réécrire les handlers natifs qui conviennent.
- Fichiers : `Alundra/Ai`, `Alundra/Events`, `Alundra.Tests`.
- Étapes : inventorier les handlers natifs et les slots à porter ; traduire ou écrire des comportements nommés qui partagent mouvement, perception et actions lorsqu'ils ont la même sémantique ; valider famille par famille.
- Validation : comparer spawn, transitions d'état, collisions, animations et arrêt sur destruction/changement de carte ; recenser explicitement tout comportement non exercé. Inscrire un identifiant et un commit par lot confirmé avant de l'exécuter.
- Commit : `feat(ai): migrate a verified behavior family to C#`

## Phase 3 — Retirer la dépendance au format PSX

### ⏳ T3.1 — Publier sans bytecode d'événements

- Objectif : retirer l'interpréteur et `.events.json` du jeu livré après couverture et validation des lots.
- Fichiers : producteurs d'événements des deux chaînes, chargement de monde, projet gameplay et tests de publication.
- Étapes : vérifier que les points d'entrée référencés ont tous un remplacement validé ou une exclusion approuvée ; couper l'export et la lecture runtime ; garder la référence legacy uniquement en outillage si elle est encore utile.
- Validation : examiner le manifeste de publication : aucun `.events.json` ; charger et jouer avec les fichiers legacy absents ; prouver que le build du runtime ne dépend plus de l'interpréteur. Les scripts C# et le Yarn restent les sources à maintenir.
- Commit : `build(gameplay): ship native scripts without legacy event data`

---

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Préconditions et frontières documentées pour les deux parcours du marin 12. La recette complète reste à jouer sur un projet local autorisé ; ne pas déduire la branche de revisite de la seule sauvegarde de `863`, car elle lit `871`. | T0.1, T1.2 |
| O2 | [Mesure et prochain lot proposé](../../docs/event-entry-census.md). Valider le périmètre de la carte 168 avant tout port. Le traitement des références non résolues des six autres cartes doit-il faire l'objet d'un lot séparé ? Il n'est pas nécessaire pour le lot 168. | T2.2 |
| O3 | Résolu le 2026-12-17 : intégration locale de `b7c4f7cb` dans `main`, sans push. | Avant T0.1 |

## Hors périmètre

- Réforme des cartes, surfaces, modèles de rendu, animations, UI et formats audio.
- Nouveau format d'auteur pour dialogues, quêtes ou IA ; VM PSX déguisée en C#.
- Refonte des sauvegardes, ajout de locales ou modification du moteur non nécessaire au chantier.
