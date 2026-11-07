# Plans des agents IA

Plans d'exécution des chantiers menés par les agents IA, selon le modèle [plan-template.md](plan-template.md).
Les plans plus anciens de ce dépôt sont dans `docs/plan-*.md` et y restent.

| Fichier | Sujet | Reste à faire |
|---|---|---|
| [tasks/psx-disc-image-tasks.md](tasks/psx-disc-image-tasks.md) | Lecteur d'image disque PS1 `PsxDiscImage` (étape 1 du générateur de projet) | Clos le 2026-11-07 (vérification CONFIRMED ; O3 corrigé, O4 fermé) ; reste le build complet du `.slnx` au checkout principal (P8) |
| [tasks/project-generator-tasks.md](tasks/project-generator-tasks.md) | Générateur `alundra-project-generator` (étape 2) : lecture directe de l'image disque, sans données intermédiaires | Clos le 2026-11-07 (vérification finale CONFIRMED : le générateur produit A hors `report.json`, l'ancienne chaîne aussi, tests 364 + 812 + 127 verts) ; rien poussé ni fusionné ; restent pour l'auteur : rapatrier les branches `chantier/project-generator` des sous-modules (P11), O1 à O3, les amendements (b) et (c) de T8.1 et la règle de l'ADR-0141 à relire |
