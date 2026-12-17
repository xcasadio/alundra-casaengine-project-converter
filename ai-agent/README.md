# Plans des agents IA

Plans d'exécution des chantiers menés par les agents IA, selon le modèle [plan-template.md](plan-template.md).
Les plans plus anciens de ce dépôt sont dans `docs/plan-*.md` et y restent.

| Fichier | Sujet | Reste à faire |
|---|---|---|
| [tasks/yarn-csharp-gameplay-tasks.md](tasks/yarn-csharp-gameplay-tasks.md) | Yarn comme source des dialogues ; événements, quêtes et IA en C# | T1.1 et T2.1 validées (✅). T0.1, T1.2 et T2.2.1–T2.2.11 : recette manuelle de la carte 389 en attente (🧪). [Les 44 références connues de la 389 sélectionnent le natif](../docs/ship-intro-389.md#couverture-du-dispatch-connu-de-la-carte-389) ; `.events.json` reste requis au bootstrap. T2.2.12–T2.2.13 : [recensement et mesure sur l’export autorisé](../docs/event-entry-census.md) validés (✅). T2.2.14–T2.2.15 : [les deux références connues de la 168 sélectionnent le natif](../docs/event-entry-census.md#carte-168--fermeture-du-dispatch-connu), recette en jeu en attente (🧪). T2.2 reste ouvert pour le corpus ; T2.3 non démarré. |
| [tasks/psx-disc-image-tasks.md](tasks/psx-disc-image-tasks.md) | Lecteur d'image disque PS1 `PsxDiscImage` (étape 1 du générateur de projet) | Clos le 2026-11-07 (vérification CONFIRMED ; O3 corrigé, O4 fermé) ; reste le build complet du `.slnx` au checkout principal (P8) |
| [tasks/project-generator-tasks.md](tasks/project-generator-tasks.md) | Générateur `alundra-project-generator` (étape 2) : lecture directe de l'image disque, sans données intermédiaires | Clos le 2026-11-07 (vérification finale CONFIRMED : le générateur produit A hors `report.json`, l'ancienne chaîne aussi, tests 364 + 812 + 127 verts) ; O1 corrigé dans les deux chaînes ; fusionné dans `main` le 2026-11-07 à la demande de l'auteur (analyseur `master` `59ed1ac`, moteur `main` `7484d431`), rien poussé ; restent pour l'auteur : O2, O3, les amendements (b) et (c) de T8.1 et la règle de l'ADR-0141 à relire |
