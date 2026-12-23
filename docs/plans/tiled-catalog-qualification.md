# Plan agent IA — Qualification du catalogue Tiled

Suite de la [qualification automatisée](tiled-qualification-automation.md). Plan approuvé par l'auteur le 20/12/2026.

## Objectif

Traiter les 450 cartes encore inactives par lots, promouvoir uniquement celles qui ont une preuve de réimport et de rendu, et laisser un diagnostic reproductible pour les autres.

## État vérifié du dépôt (20/12/2026)

- `git log -1` : `c719070a` sur `xcasadio/assets-pilot-249`. Les deux anciennes notes de recette et leurs lignes d'index sont modifiées localement ; ne pas les inclure.
- Le `classement-lot2.csv` local contient 33 cartes actives, 366 candidates au remplacement, 83 au remplissage et 1 bloquée (41), soit 483 IDs.
- `tools/tiled-qualification/README.md` documente un manifeste par lot et les modes candidat/officiel. La carte 41 ne montre aucun changement visible après deux essais ; le second avait sa cible dans le cadre.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Continuer en autonomie jusqu'au traitement des 450 IDs, par lots reprenables, sans validation intermédiaire. |
| D2 | Aucun assouplissement des contrôles sol/mur, du diff visuel ou de la comparaison des données. Un ID en échec reste désactivé ; aucun échec individuel n'arrête le lot. |
| D3 | Utiliser les exports locaux en lecture seule et des copies dédiées. Aucune reconversion ni lecture du disque PS1. |
| D4 | Audio, moteur, pins et copie de recette utilisateur hors périmètre. Pas de push ni fusion. |

## Règles d'exécution pour l'agent

- Branche pilote, une tâche à la fois, statut 🚧 puis ✅, 🧪 ou ⚠️, rapport et un commit atomique par tâche avec trailer Copilot.
- Ne pas indexer les anciennes notes ni leurs lignes ; inclure uniquement la nouvelle ligne de ce plan.
- Garder les preuves hors dépôt : pas de captures, exports, médias ni données du jeu versionnés.
- Borner les exécutions et les copies concurrentes ; écrire des points de reprise. Ne jamais nettoyer en dehors des répertoires temporaires dédiés. Pas d'activation massive avant le passage par la CLI officielle.

## Légende des statuts

⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked

## Validation globale

- Couvrir les IDs 0–482 sans doublon, avec un résultat explicite pour chacun ; distinguer les 33 validations initiales, les réussites, les blocages et tout ID restant à traiter.
- Conserver le seuil existant : no-op à l'octet près, retouche unique, protection sol/mur, prefabs intacts, diff visible confiné à la tuile avec pose/cadre concordants.
- Builds Release et tests ciblés sans disque ; les 33 cartes initiales continuent de passer.

## Phase 1 — Préparer une exécution reprenable

### ✅ T1.1 — Automatiser la sélection et la reprise

- Objectif : produire des scénarios reproductibles par ID et maintenir un état durable de lot, sans toucher à la liste de production.
- Sources : `tools/tiled-qualification`, classement du lot 2 et preuves des lots précédents.
- Étapes : choisir des cibles à partir des données vérifiées, enregistrer les scénarios et causes d'échec, appliquer une politique bornée de variantes par carte, et réutiliser les contrôles du banc. Mesurer globalement temps, espace et reprise sur un petit lot mixte.
- Validation : sélection déterministe, aucun résultat sauté ni promu implicitement, reprise après interruption et preuve réelle de bout en bout sur échantillon.
- Résultat : échantillon réel en deux lots (2 et 41, puis 79, 406, 424 et 470). L'audit du premier point de reprise a vérifié 2 et 41 ; la seconde commande n'a traité que les quatre autres. Cinq réussites et un échec visuel (406, cible hors cadre et diff hors tuile) sans arrêter le lot. Un premier essai distinct sur 406 avait réussi après changement de case : cette divergence ne vaut pas validation. La carte 41 réussit avec `Render_2 (3,42)`, GID `0 → 88` et 3 456 pixels modifiés, dans la tuile.
- Mesures : 162 s pour six IDs, 1,33 Mo de preuves et une seule copie indépendante à la fois (environ 2 Go). À cette cadence, compter environ 3 h 20 pour les 450 essais candidats, hors rejeu officiel et variations de durée. Tests : six cas Python et 200 tests ciblés du générateur sans accès au disque PS1.
- Commit : `test(assets): make Tiled catalog qualification resumable`

## Phase 2 — Parcourir le catalogue

### ✅ T2.1 — Exécuter tous les lots candidats

- Objectif : traiter les 450 IDs restants, carte 41 incluse, sans ouvrir globalement l'édition.
- Sources : classement du lot 2 et outil T1.1.
- Étapes : lancer les lots avec points de reprise, poursuivre après chaque échec, puis réessayer 41 avec une cible ou un plan de rendu différent si les données le justifient. Ne pas changer la scène de production pour faire passer un test.
- Validation : état complet par ID et artefacts corrélés ; couvrir et expliquer les échecs, sans les assimiler à une impossibilité générale.
- Résultat : 450/450 points de reprise vérifiés, 355 réussites candidates et 95 échecs ; 407 scénarios exécutés, 10554 s cumulées par carte et 63.62 Mo de preuves. Carte 41 : réussite candidate. Les 33 validations initiales restent seules actives.
- Classement de passage : 483 IDs uniques dans `classement-483-candidats.csv` (SHA-256 `c522719289570fbb2b07524abfb805f4621d21750cb687b87afb6ae5618b12cc`).
- Commit : `test(assets): record the Tiled catalog candidate qualification`

## Phase 3 — Promotion

### ✅ T3.1 — Rejouer via la CLI et activer les réussites

- Objectif : ouvrir l'édition uniquement aux cartes qui passent le banc candidat et la CLI finale.
- Sources : rapports et manifestes produits en T2.1.
- Étapes : vérifier les résultats, rejouer les cartes promues avec la CLI officielle en sortie isolée, exclure tout résultat divergent et établir le classement final.
- Validation : cohérence exacte entre activations, preuves officielles, refus des cartes non qualifiées et 483 entrées du classement ; builds et suites ciblées.
- Point de reprise du 20/12/2026 : 125 rejeux sur 355, dont 122 concordants et 3 exclus, sans nouvelle activation. Rejeu repris le 22/12/2026 avec l'accord du propriétaire, à partir de ces preuves et du même binaire. Commandes et artefacts : `recette-tiled-catalogue/REPRISE.md` dans le dossier local de session.
- Résultat : 350 nouvelles activations, 5 exclusions au rejeu officiel et 95 échecs candidats. Les 33 activations initiales sont préservées, soit 383 actives sur 483 et aucune en attente. Le classement et le binaire Release correspondent exactement au dernier rejeu concordant (`officiel-03`, SHA-256 `35ea2336c021690799f3cc81dbc30f2756eb11958d759d85894828b7e10058aa`).
- Validation : build Release du générateur et des tests, suites ciblées sans disque PS1, refus par les deux commandes Tiled de chaque ID inactif. La preuve porte sur la retouche, le réimport et le backbuffer, pas sur les parcours complets ni l'audio.
- Commit : `feat(assets): activate verified Tiled catalog maps`

## Phase 4 — Consolider les deux lots de modernisation

### ✅ T4.1 — N'activer que les scénarios reproduits par le binaire final

- Base `5c4de809` : les 383 activations historiques sont conservées. Sur 70 cartes examinées, 49 disposaient de preuves sources candidat/officiel concordantes ; les 21 autres restent inactives.
- Le rejeu par la CLI Release sous mutex GPU a écarté 23 propositions divergentes. Aucune n'a été retentée pour la promotion. Le binaire réduit a reproduit les preuves des **26 survivantes** : no-op, prefabs, refus des placements protégés, confinement de la retouche, égalité des PNG du backbuffer et des traces.
- Résultat : **409 cartes actives sur 483**, dont 26 nouvelles (1 du lot A et 25 du lot B). Les 44 autres cartes des deux lots restent inactives. Les preuves et le détail des exclusions restent dans le rapport local `modernisation-tiled-consolidation-resultat.md`.

### ✅ T4.2 — Rejouer les 23 exclusions après correction de la cadence

- À partir de `f6a48346`, 21 des 23 scénarios ont reproduit les preuves historiques à l'octet près en candidat et en CLI Release. Les cartes 248 et 252 restent inactives à cause de divergences de trace. La carte 293 a été rejouée à part ; ses nouvelles traces concordent, sans effacer le résultat divergent de la consolidation.
- La CLI MSBuild Release finale a reproduit les 21 preuves et les deux témoins actifs, dont le trajet de 1 305 ticks de la carte 11. Les **409 cartes déjà actives sont conservées**, soit **430 cartes actives sur 483**. Les deux commandes Tiled refusent toujours 248 et 252 sans écrire dans le projet.
- Preuves, empreintes et commandes : rapport local `modernisation-tiled-stabilite-reprise-resultat.md`.

### ✅ T4.3 — Consolider les scénarios hors cadrage

- Sur 23 paires candidates et officielles précédemment concordantes, le rejeu de la carte 149 présente un diff hors de la tuile. Elle reste inactive, comme les sept scénarios déjà refusés : 22, 56, 64, 71, 290, 416 et 444.
- Après exclusion de 149, une nouvelle CLI MSBuild Release a reproduit les **22 survivantes** avec les gardes inchangées. Les 430 cartes actives sont conservées, soit **452 cartes actives sur 483** ; les deux commandes Tiled refusent chacun des 31 IDs inactifs sans écriture.
- Preuves, empreintes et limites : rapport local `modernisation-tiled-hors-cadrage-commun-resultat.md`.

### ✅ T4.4 — Requalifier les refus de rendu après correction de cadence

- Depuis `b7a0fa06`, les cartes **186, 212** ont été rejouées en candidat et CLI privée, puis par la CLI MSBuild Release finale, sans assouplissement des gardes. Les 452 cartes actives sont conservées, soit **454 cartes actives sur 483**.
- Les traces et PNG des nouvelles paires concordent ; les anciennes divergences sont conservées séparément et ne sont pas assimilées à une preuve d'impossibilité. Les preuves locales, refus des IDs inactifs et résultats des tests sont dans le rapport `rejeu-186-212-resultat.md`.

### ✅ T4.5 — Rejouer les scénarios secondaires ciblés

- Depuis `96ff3356`, les cartes **6, 334, 335** ont été rejouées en candidat et CLI privée, puis par la CLI MSBuild Release finale, sans assouplissement des gardes. Les 454 cartes actives sont conservées, soit **457 cartes actives sur 483**.
- Les traces et PNG des nouvelles paires concordent ; les refus des autres scénarios et les anciennes divergences restent distincts. Les preuves locales, refus des IDs inactifs hors 43 et résultats des tests figurent dans `rejeu-6-334-335-resultat.md` ; 43 n'a pas été essayée.

### T4.6 — Rejouer la carte 22 avec un départ alternatif

- Depuis `bef36e37`, la carte **22** a été rejouée en candidat et CLI privée, puis par la CLI MSBuild Release finale, sans assouplissement des gardes. Les 457 cartes actives sont conservées, soit **458 cartes actives sur 483**.
- La retouche historique utilise un départ praticable hors de la case de trou et 120 ticks sans commande ; les traces et captures concordent. Les preuves et les limites sont dans `rejeu-22-alternatif-resultat.md` ; la carte 43 n'a pas été essayée.

### T4.7 — Rejouer quatre scénarios hors cadrage

- Depuis `45af18bc`, les cartes **64, 71, 149 et 444** ont réussi en candidat et avec la même CLI MSBuild Release finale, sans assouplissement des gardes. Les 458 cartes actives sont conservées, soit **462 cartes actives sur 483**.
- Les départs alternatifs ne concernent que les copies de recette ; traces et captures des paires concordent. La carte 43 n'a pas été rendue, mais ses deux commandes de refus CLI ont été exécutées par erreur, hors du périmètre demandé.
- Preuves, exclusions et limites : rapport local `rejeu-149-64-71-444-45af-resultat.md`.

### T4.8 — Rejouer 252 et 248 avec isolation des manettes

- Depuis `6119a3dd`, le banc isole les manettes sans modifier le moteur épinglé. Le témoin historique 22 concorde à l'octet pour les traces et les PNG, avec 3 420 pixels dans la tuile ; cela ne démontre pas la cause des anciennes divergences.
- Les scénarios historiques de **252 puis 248** passent en candidat et avec la même CLI MSBuild Release finale. Pour chaque paire, les traces et PNG concordent avec les preuves historiques et entre voies ; le diff de **2 412 pixels** reste dans la tuile. Les gardes restent inchangées.
- Les **462 IDs** précédents sont conservés : **464 cartes actives sur 483**. Les 18 IDs inactifs hors 43 sont refusés par les deux commandes sans écriture ; la carte 43 n'a pas été essayée. Preuves et limites : rapport local `rejeu-252-248-isole-resultat.md`.

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Carte 41 : rejeu officiel concordant, activée. | T3.1 |
| O2 | Cadence et espace mesurés en T1.1 et consolidés en T2.1. | T2.1 |

## Hors périmètre

- Déverrouiller les placements sol/mur, corriger le moteur ou le gameplay, qualifier l'audio, les parcours complets ou les transitions.
