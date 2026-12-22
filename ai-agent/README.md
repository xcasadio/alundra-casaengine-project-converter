# Plans des agents IA

Plans d'exécution des chantiers menés par les agents IA, selon le modèle [plan-template.md](plan-template.md).
Les plans plus anciens de ce dépôt sont dans `docs/plan-*.md` et y restent.

| Fichier | Sujet | Reste à faire |
|---|---|---|
| [../docs/plans/assets-pilot-249.md](../docs/plans/assets-pilot-249.md) | Pilote assets Inoa intérieur, carte 249 | Réimport et édition d'instance bloqués : données terrain et liens prefab perdus, coordonnées à arbitrer ; recettes visuelles différées |
| [../docs/plans/tiled-authoring-249.md](../docs/plans/tiled-authoring-249.md) | Édition et réimport Tiled de la carte 249 | Terrain, navigation et instances prefab livrés et vérifiés sur copie ; recette visuelle, caméra et audio différée |
| [../docs/plans/tiled-decor-and-generator.md](../docs/plans/tiled-decor-and-generator.md) | Décor Tiled et intégration au générateur | Plan approuvé : décor 249, deuxième carte, option du générateur direct |
| [../docs/plans/tiled-authoring-expansion.md](../docs/plans/tiled-authoring-expansion.md) | Premier lot d'extension Tiled | Démarrage et vérificateur stabilisés ; 324, 112 et 479 qualifiées ; lots suivants non activés |
| [../docs/plans/tiled-qualification-automation.md](../docs/plans/tiled-qualification-automation.md) | Qualification automatisée des cartes Tiled | Plan approuvé : banc, premier lot automatisé et carte 11 |
| [../docs/plans/tiled-catalog-qualification.md](../docs/plans/tiled-catalog-qualification.md) | Qualification Tiled du catalogue | Qualification terminée : 383 cartes actives sur 483 après rejeu officiel |
| [tasks/psx-disc-image-tasks.md](tasks/psx-disc-image-tasks.md) | Lecteur d'image disque PS1 `PsxDiscImage` (étape 1 du générateur de projet) | Clos le 2026-11-07 (vérification CONFIRMED ; O3 corrigé, O4 fermé) ; reste le build complet du `.slnx` au checkout principal (P8) |
| [tasks/project-generator-tasks.md](tasks/project-generator-tasks.md) | Générateur `alundra-project-generator` (étape 2) : lecture directe de l'image disque, sans données intermédiaires | Clos le 2026-11-07 (vérification finale CONFIRMED : le générateur produit A hors `report.json`, l'ancienne chaîne aussi, tests 364 + 812 + 127 verts) ; O1 corrigé dans les deux chaînes ; fusionné dans `main` le 2026-11-07 à la demande de l'auteur (analyseur `master` `59ed1ac`, moteur `main` `7484d431`), rien poussé ; restent pour l'auteur : O2, O3, les amendements (b) et (c) de T8.1 et la règle de l'ADR-0141 à relire |
