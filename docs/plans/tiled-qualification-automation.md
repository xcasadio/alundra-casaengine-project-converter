# Plan agent IA — Qualification automatisée des cartes Tiled

Suite du [premier lot d'extension](tiled-authoring-expansion.md), sur la branche pilote. Plan approuvé par l'auteur le 19/12/2026.

## Objectif

Rendre la recette reproductible depuis le dépôt, qualifier un premier lot automatisé et déterminer séparément si la zone de debug 11 peut obtenir sa preuve visuelle depuis son départ natif.

## État vérifié du dépôt (19/12/2026)

- `git log -1` : `98a9f085` sur `xcasadio/assets-pilot-249`. `git status --short` : modifications préexistantes de `ai-agent/README.md`, `docs/plans/tiled-authoring-249.md` et `docs/plans/tiled-decor-and-generator.md`, à préserver.
- `docs/plans/tiled-authoring-expansion.md` fixe le seuil de promotion par carte et documente 13 cartes actives. Le classement local `recette-tiled-l3-l4/classement-l4.csv` couvre 483 IDs.
- Les outils locaux `recette-tiled-l3-l4/recette.py` et `Capture.cs` ont servi aux preuves L3/L4. Ils ne font pas partie du dépôt. Les deux seules cibles occupées admissibles de la carte 11 sont hors du cadre natif mesuré.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Banc versionné puis lot automatisé limité à huit cartes nouvelles, jusqu'à quatre par classe (remplacement et remplissage). 11 est traitée séparément. |
| D2 | Aucun assouplissement du seuil de promotion ni des gardes sol/mur. Les cartes qui échouent restent inactives ; le lot continue. |
| D3 | Assets existants en lecture seule ; copies isolées et captures du seul jeu, dans les artefacts locaux. Ni lecture de disque PS1 ni reconversion. |
| D4 | Audio, moteur, pins et copie de recette utilisateur hors périmètre. Pas de push ni fusion. |

## Règles d'exécution pour l'agent

- Une tâche à la fois, statut 🚧 avant travail puis ✅, 🧪 ou ⚠️ avec résultat. Un commit atomique par tâche, message `type(area): summary` et trailer Copilot.
- Ne pas indexer les notes préexistantes ni leurs modifications d'index ; n'indexer que la ligne du présent plan.
- Garder dans le dépôt l'outil, ses tests et ses instructions, pas les assets, jeux de données extraits ni captures.

## Légende des statuts

⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked

## Validation globale

- Build Release et suites ciblées du générateur et d'Alundra ; vérifier que les 13 cartes déjà actives restent disponibles.
- Chaque preuve couvre les entrées et prefabs, le no-op à l'octet près, la modification d'une seule case, les refus sans écriture, et deux captures au même cadrage dont le diff est confiné à la tuile.
- Aucune activation sans preuve positive. Un échec laisse un diagnostic distinct dans la synthèse, sans empêcher la qualification des autres cartes.

## Phase 1 — Banc versionné

### ✅ T1.1 — Rendre la recette reproductible

- Objectif : exécuter les contrôles par ID et en lot avec des entrées explicites, depuis le dépôt.
- Sources : outils locaux L3/L4 et seuil dans `docs/plans/tiled-authoring-expansion.md`.
- Étapes : adapter le lanceur et la recette pour des copies dédiées et un rapport par carte ; séparer essais de qualification et promotion, sans modifier automatiquement la liste de production. Tester le cas réussi, le cas refusé, le diff hors tuile et la poursuite après échec.
- Validation : reproduire sur une carte déjà active et vérifier que la procédure est documentée et ne dépend pas d'un chemin utilisateur codé en dur.
- Commit : `test(assets): add a reproducible Tiled qualification harness`

[Banc et procédure](../../tools/tiled-qualification/README.md). La carte 404 reproduit ses 2 880 pixels avec les mêmes empreintes PNG par l'exécutable d'essai et par la CLI officielle. Le lot négatif refuse d'abord la case protégée `(2,31)` de 321, puis termine 404. Quatre tests Python, build Release, 175 tests générateur sans disque et 307 tests Alundra ciblés hors audio réussis. Aucune nouvelle carte activée.

## Phase 2 — Lot automatisé

### ✅ T2.1 — Qualifier un premier lot varié

- Objectif : mesurer le banc sur des candidats aux profils différents, sans lancer les 483 cartes.
- Sources : classement L4, banc T1.1, exports locaux.
- Étapes : sélectionner et consigner des candidats représentatifs par classe et densité de placements ; exécuter tout le lot, conserver les preuves locales, promouvoir uniquement les réussites et les vérifier avec la CLI finale.
- Validation : synthèse succès/échec et classement cohérent avec la liste des cartes activées ; régression des pilotes existants.
- Commit : `feat(assets): promote the first automated Tiled qualification batch`

Sélection avant lancement d'après le classement L4 (aucune substitution) : remplacements **326, 85, 74, 10** (arène, repaire, grotte et extérieur ; de 46 à 1 884 placements mur) et remplissages **405, 432, 54, 422** (mini-puzzle, maison, cauchemar et intérieur dense ; de 0 à 16 prefabs et de 2 à 5 plans). Les retouches visent une case non protégée, avec deux GID distincts non animés ou un remplissage au-dessus d'un plan graphique.

Les huit cartes sont promues après répétition à l'identique via la CLI officielle : même no-op, diff JSON intégral d'une seule case, mêmes empreintes de prefabs et de PNG, et deux refus protégés sans écriture par carte. Les premières cibles de 326, 405 et 422 étaient hors du cadre mesuré ; chacune a réussi sur une autre case admissible avec le même départ, en copie neuve. Les autres cartes ont continué sans attendre ces reprises.

Pixels modifiés par ID : 326 = 3 267, 85 = 999, 74 = 3 456, 10 = 3 456, 405 = 3 456, 432 = 3 456, 54 = 3 285, 422 = 3 447. Classement : **21 actives, 372 candidates au remplacement, 89 au remplissage seul, 1 bloquée (11)**, soit 483 IDs uniques et les 13 actives antérieures conservées. Validation Release : 185 tests générateur sans disque, dont les 21 opt-ins, et 307 tests Alundra ciblés hors audio.

## Phase 3 — Carte 11

### ✅ T3.1 — Chercher une preuve visuelle depuis le départ natif

- Objectif : observer une cible admissible via les commandes normales du joueur, sans modifier le départ, la scène ni la caméra de production.
- Sources : preuves L4 de la carte 11, banc de capture et données de la copie locale.
- Étapes : chercher un parcours vérifiable ; rejouer la même séquence avant et après une retouche en conservant les mêmes poses et le même cadre. Si aucune arrivée à portée n'est démontrée, laisser 11 inactive et documenter ce qui a été essayé, sans conclure à son inaccessibilité générale.
- Validation : preuve visuelle conforme au seuil, ou diagnostic et non-activation confirmée.
- Commit : `test(assets): qualify the native route to map 11 decor`

La carte **11 est promue pour le décor**. Trajet natif à 60 Hz : 640 ticks de repos, 480 avec `Bas+Gauche`, 75 avec `Bas`, puis 110 de repos. Le joueur passe de `(624,480,160)` à `(51,533 ; 920 ; 16)` sans changer de scène ; la caméra native atteint `(160,-839,500)`. Au tick 1 305, `Render_0 (7,59)` (`282 → 284`) change **2 412 pixels**, boîte `(504,675,576,720)`, dans la tuile projetée `(504,675,576,723)`. Le bord inférieur est rogné par le backbuffer, pas par le banc.

Les 1 305 poses et caméras coïncident entre avant/après et entre l'essai et la CLI officielle ; les deux PNG et les 38 prefabs liés ont les mêmes empreintes entre voies. Le no-op reste identique à l'octet près et les refus mur/sol sont sans écriture. Les trajets infructueux sont conservés : mouvements cardinaux trop courts ou bloqués, et une diagonale arrêtée avant que la cible soit en cadre dont le diff hors tuile a été rejeté. Ni scène, ni départ, ni caméra, ni moteur ne sont modifiés.

Classement final : **22 actives sur 483**, 372 candidates au remplacement, 89 au remplissage seul ; aucune entrée bloquée dans ce classement. Builds Release du générateur et d'Alundra, 186 tests générateur sans disque, 307 tests Alundra ciblés hors audio et 4 tests du banc réussis. Les captures et traces de 11 sont reproduites après reconstruction Release d'Alundra.

## Phase 4 — Deuxième lot automatisé

### ✅ T4.1 — Qualifier douze cartes au plus

Sélection consignée avant exécution, d'après `classement-final.csv` à `6562d16e` : **453, 475, 329, 196, 383 et 434** en remplacement ; **402, 395, 41, 394, 159 et 17** en remplissage. Chaque carte était inactive, avec TMJ et PNG concordants, sans exception répertoriée et avec une case admissible pour sa classe. Les profils vont d'une petite salle de sauvegarde au jardin et à l'extérieur, en passant par les intérieurs, la mine et des grottes ; 2 à 6 plans, atlas de 384×80 à 384×608, 210 à 3 724 placements mur/sol et 1 à 13 prefabs liés.

**Onze cartes promues** : les six remplacements et les remplissages 402, 395, 394, 159 et 17. Les deux captures et traces de chaque carte sont identiques entre l'essai et la CLI officielle ; les deltas avant/après vont de 1 287 à 3 456 pixels, tous dans la tuile retouchée. Les empreintes du bundle et des prefabs concordent, les no-ops restent identiques à l'octet près et les 22 retouches protégées (mur + sol par carte promue) sont refusées sans écriture.

**41 reste inactive** : la première cible était hors cadre. La seule reprise, `Render_1 (6,48)` (`0 → 249`), conserve le départ et la caméra ; le `.tileMap` ne change que sur la case voulue, mais aucun pixel ne diffère dans le backbuffer malgré la projection dans le cadre. Les deux commandes et l'opt-in refusent encore cet ID. Ce constat ne vaut que pour les scénarios essayés.

Classement de 483 IDs : **33 actives** (les 22 antérieures conservées), 366 candidates au remplacement, 83 au remplissage seul, une bloquée pour ce lot (41). Build du générateur Release, 200 tests générateur sans disque, 307 tests Alundra ciblés hors audio et 4 tests du banc réussis.

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Clos : 326, 85, 74, 10, 405, 432, 54 et 422 qualifiées. | T2.1 |
| O2 | Clos : `(7,59)` cadrée et retouche reproduite via la CLI officielle après un trajet natif. | T3.1 |

## Hors périmètre

- Réécriture des placements protégés, de la scène de production ou du moteur ; bascule globale du catalogue.
