# Édition de terrain dans Tiled — qualification headless

Commit d'implémentation : `8fda3926579e361cec348cf0f4db54e4eb5cc660`.

Quatre palettes nommées remplacent le nuancier brut : hauteur, profil, type
et restrictions. Le TMJ conserve les bits opaques PSX sans dupliquer les
champs éditables. Le réimport compile via `SurfaceCell` et publie
`AlundraCells` et la grille `0x40` dans le même remplacement du `.tileMap`,
après validation. Les 464 cartes autorisées, les pins, CasaEngine, les
writers de prefabs et la collision runtime sont inchangés.

| Vérification Release | Résultat |
|---|---|
| Générateur, filtres `TiledAuthoring249Tests`, `TiledFamilyTests`, `SurfaceCellTests` | 78 tests réussis : génération, conservation des bits, refus des valeurs hors contrat et protection des exports préparés. |
| Alundra, filtres `Category=Pilot249`, `Category=TiledAuthoringReal`, `Category=TerrainTrace` | 4 tests réussis sur les copies privées des cartes 5 et 249. |

Les deux `.tileMap` sont identiques à l'octet sans édition. Pour chaque carte,
les quatre champs ont été édités séparément : le diff se limite aux bits
visés de la cellule et, pour les restrictions, à la seule case Navigation
concernée. Le profil invalide est refusé avec un diagnostic sans qu'aucun
fichier soit modifié. Les placements, prefabs, IDs et autres cellules sont
conservés.

Sur la carte 5, la hauteur à `(36,7)` passe de 2 à 3 après publication par la
CLI : première divergence de mouvement au tick 1 (mouvement bloqué).
Sans édition, les traces reproduisent exactement les sept oracles existants.
La [documentation du format](../formats/terrain-surface.md) explique la
reproduction. Le premier build manquait de sous-modules moteur imbriqués ;
restaurés aux pins existants, les deux suites finales passent.

Pas de recette visuelle, de GPU, d'audio ni de lancement de Tiled ; carte 43
non utilisée, aucun push ni changement sur `main` ou dans le dépôt de
référence. Le CLI Orca a retourné le code 1 sans diagnostic lors de l'envoi
de `worker_done` ; ce fichier sert de rapport de repli.
