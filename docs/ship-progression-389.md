# Carte 389 — Évaluation de progression des marins

Le lot T2.2.1 porte uniquement le **record de carte 5, slot B, octet local
134 (`0x86`)**. Le [désassemblage, offsets 688–722](intro-programs-389.txt)
confirme un programme sans déplacement, dialogue, appel à une autre entrée ni
changement de carte. Le traducteur T2.1 ne couvre ni le slot B, ni `0x33` et
`0x4B` ; ce port est manuel.

| Phase | Contrat |
| --- | --- |
| Premier passage éligible | `Break` à 688 : ne teste et n'écrit aucun flag. |
| Progression incomplète | Les groupes `861–864`, `865–868`, puis `869` (testé quatre fois à 709) sont contrôlés dans cet ordre. Un manque laisse `Result = 0`, ramène à l'attente et reporte le prochain contrôle au passage éligible suivant. |
| Progression complète | Pose le flag persistant `870` et laisse `Result = 1`. Les passages suivants dans la zone ne réévaluent pas et ne réécrivent pas `870`. |
| Sortie et retour | La sortie de la zone réarme le record comme avant (`Result = 0`) sans effacer `870`. Le retour recommence par l'attente initiale. Le blocage de la logique de jeu suspend les passages. |

L'ordonnancement reste dans `WorldProxy.RunMapEventsPass`, à la position du record
dans la liste, avec le même test de zone et de blocage. Le runner n'accepte
le chemin natif que sur la carte 389 et lorsque l'octet d'origine **et**
l'octet courant du record 5 valent `134`. Le même octet sur une autre carte,
un autre record ou un slot d'entité reste interprété, tout comme un
appel B sans contexte de record ou l'index global `6`. Un passage sélectionne
une seule implémentation. La phase native est attachée au record chargé, pas
à la sauvegarde.

Le marin 12 écrit `863` via [son propre parcours](sailor-12-pilot.md) ; ce
seul flag ne suffit pas à franchir le seuil. Les sources ci-dessus ne
prouvent pas tous les producteurs de `861–869`, notamment celui de `869`.
`F:139 @1637` et `F:145 @1692` lisent `870` pour choisir une branche de
conversation ; ces consommateurs sont comparés à l'interpréteur dans le
[lot des interactions F](ship-sailor-interactions-389.md), pas dans cette fixture.

## Preuves et recette restante

```powershell
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --filter FullyQualifiedName~ShipProgressionTests
```

La fixture injecte chaque flag manquant à tour de rôle et compare le
résultat, les banques de flags, l'éligibilité et le résultat du réarmement
entre interpréteur et C#. Deux programmes voisins synthétiques vérifient que
le record lit une écriture antérieure et que la suite de la passe voit `870`
dès le même tick. Aucun opcode de `B:134` n'est exécuté côté natif. Des
sauvegardes JSON v1 synthétiques, capturées par le parcours legacy avant
et après réussite, sont rechargées par les deux chemins sans nouvelle
donnée de sauvegarde.

La trace d'intro vérifie des passes incomplètes mais ne montre pas la
réussite à 719. Sur un projet local autorisé, il reste à atteindre la
progression par le jeu, vérifier que `870` reste absent tant qu'un
prérequis manque, puis observer la pose de `870`, les dialogues qui le
lisent et sa persistance après sauvegarde/rechargement. La fixture
n'exerce ni ce parcours réel ni le changement de carte dans le moteur.
