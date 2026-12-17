# Plans des agents IA

Plans d'exécution des chantiers menés par les agents IA, selon le modèle [plan-template.md](plan-template.md).
Les plans plus anciens de ce dépôt sont dans `docs/plan-*.md` et y restent.

| Fichier | Sujet | Reste à faire |
|---|---|---|
| [tasks/yarn-csharp-gameplay-tasks.md](tasks/yarn-csharp-gameplay-tasks.md) | Yarn comme source des dialogues ; événements, quêtes et IA en C# | T0.1 et T1.2 : recette manuelle de la carte 389 en attente (🧪). T1.1 et T2.1 validées (✅). T2.2.1 (B:134), T2.2.2 (F:139, F:141–145), T2.2.3 (B:130–133), T2.2.4 (B:129), T2.2.5 (C:146), T2.2.6 (C:139/C:143), T2.2.7 (C:138), T2.2.8 (A:133/A:138/C:133), T2.2.9 (A:139–145/C:141–142) et T2.2.10 (A/C:134–137) : portés, recette manuelle en attente (🧪). [B:135 reste interprété sur 389](../docs/ship-intro-389.md#programmes-encore-interprétés-sur-la-carte-389). Reste de T2.2 et T2.3 non démarrés. |
| [tasks/psx-disc-image-tasks.md](tasks/psx-disc-image-tasks.md) | Lecteur d'image disque PS1 `PsxDiscImage` (étape 1 du générateur de projet) | Clos le 2026-11-07 (vérification CONFIRMED ; O3 corrigé, O4 fermé) ; reste le build complet du `.slnx` au checkout principal (P8) |
| [tasks/project-generator-tasks.md](tasks/project-generator-tasks.md) | Générateur `alundra-project-generator` (étape 2) : lecture directe de l'image disque, sans données intermédiaires | Clos le 2026-11-07 (vérification finale CONFIRMED : le générateur produit A hors `report.json`, l'ancienne chaîne aussi, tests 364 + 812 + 127 verts) ; O1 corrigé dans les deux chaînes ; fusionné dans `main` le 2026-11-07 à la demande de l'auteur (analyseur `master` `59ed1ac`, moteur `main` `7484d431`), rien poussé ; restent pour l'auteur : O2, O3, les amendements (b) et (c) de T8.1 et la règle de l'ADR-0141 à relire |
