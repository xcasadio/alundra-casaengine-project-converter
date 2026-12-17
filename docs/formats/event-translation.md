# Traduire un programme d'événement en C#

`AlundraEventTranslator` est un outil de migration hors jeu. Il lit un fichier
[`*.events.json`](events.md) déjà exporté et produit un brouillon C# pour un
seul programme. Il ne lance ni le jeu ni l'extraction et ne prend pas de
disque en entrée.

```powershell
dotnet run --project .\tools\AlundraEventTranslator -- .\map.events.json F 140 .\Map389_F140.cs
```

Le troisième argument est **l'octet complet en décimal** : `140` (`0x8C`)
sélectionne l'index local `12` de la table F, et non le programme global `12`.
Le dossier de sortie doit exister et le fichier `.cs` doit être nouveau. Pour
recomparer une traduction, choisir un autre fichier : même identique, une
sortie existante n'est jamais remplacée. Le succès renvoie `0`, un refus
document/programme/écriture renvoie `1`, et une invocation invalide renvoie `2`.
Le fichier de destination n'est publié qu'après la validation de tout le
programme ; le contenu est déterministe, sans date ni chemin absolu.

## Sous-ensemble prouvé

| Octets | C# émis | Slots |
| --- | --- | --- |
| `00` | Rend la main jusqu'au prochain tick, puis reprend après ce point | C |
| `02` | Saut vers une phase locale (déplacement signé depuis l'instruction) | C, F |
| `05`, `06` | Pose/efface le bit via `GameState`, dans la banque indiquée par le flag | C, F |
| `10`, `11` | Pose/efface le seul bit `ControlLocked` | C, F |
| `30`, `31` | Branche si le flag est posé/effacé | C, F |
| `35`, `36` | Attend que le flag soit effacé/posé (avance dans le même tick si c'est déjà vrai) | C |
| `FF` | Termine le corps du programme | C, F |

La sortie exploite `if`, `while`, des labels aux cibles des branches, et
`yield` pour suspendre un slot C. Elle ne contient ni tableau de commandes ni
interpréteur. `Run(GameState)` pour C renvoie une coroutine : lors d'une
intégration relue, conserver une instance par exécution et ne faire qu'un
`MoveNext()` par tick C éligible. `false` termine cette instance ; si le
scheduler remet l'état à zéro, repartir d'une nouvelle instance. `Run` pour
F est `void` et s'exécute d'un seul appel. L'outil ne génère que le corps :
le choix du slot, la remise à zéro des forces du héros à l'entrée F,
l'interruption de C et les autres règles du scheduler ne font pas partie de
la sortie. La carte, le slot, le numéro et les offsets source figurent en
commentaires pour la revue. Rien n'est ajouté au dispatch de production.

Ce sous-ensemble reprend des opérations du [pilote du marin 12](../sailor-12-pilot.md),
dont le corps complet de F:140 et les tests/attentes/effets sur les flags de
C:140. Il ne suffit pas à traduire ce dernier en entier : déplacement,
animation, activation d'entité et dialogue ne sont pas émis. Le C:140 porté
à la main n'est pas remplacé.

## Refus

- Seuls les programmes locaux non nuls `129–255` des slots C et F sont
  acceptés. Aucun repli vers la table locale pour un ID global.
- Le premier `FF` doit précéder la prochaine entrée distincte d'une des six
  tables ou la fin du blob. Le traducteur lit toutes les instructions jusqu'à
  ce `FF`, même si une branche les saute. Une cible doit être dans cette
  plage et au début d'une instruction ; pas de saut après le premier `FF`,
  vers un autre programme, ni vers un opérande.
- Opcode inconnu, tronqué ou non pris en charge, opérande hors plage, entrée
  manquante ou dépendance non résolue : pas de C# partiel. La ligne d'erreur
  indique le fichier, le programme et, si connu, l'offset concerné.
- Une boucle doit passer par un `00` à chaque tour possible : une attente de
  flag peut être satisfaite d'emblée, elle ne prouve pas une suspension. Si le
  graphe accessible dépasse en outre les 1 024 instructions du budget legacy,
  le programme est refusé par prudence, même si certains chemins sont plus
  courts.

Les [tests synthétiques](../../Alundra.Tests/Events/EventTranslatorTests.cs)
compilent la sortie C et F en mémoire, comparent les deux banques de flags et
le contrôle du joueur à chaque tick, et vérifient les refus et le
non-écrasement. Ils ne valident pas la recette réelle de la carte 389.
