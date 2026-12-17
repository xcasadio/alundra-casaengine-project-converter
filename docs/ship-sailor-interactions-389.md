# Interactions des marins de la carte 389

Le lot T2.2.2 porte les six interactions ci-dessous en C# uniquement pour
le triplet **carte 389, record d'entité exact, slot F avec son octet local**.
Le [recensement des records](intro-roadmap.md#c-entités-et-map-events-de-la-map-389)
établit leurs propriétaires et le [désassemblage, offsets 1636–1707](intro-programs-389.txt)
établit les effets. Un même octet sur une autre carte, un autre record ou
un autre slot reste interprété. [F:140 et C:140](sailor-12-pilot.md) restent
au pilote ; [B:134](ship-progression-389.md) reste au record de carte 5.

| Record | Entrée | Face au héros | Nœud local Yarn | Écriture persistante après ouverture |
| --- | --- | --- | --- | --- |
| 11 | F:139 | Oui | `M389_S004` si `870` absent, `M389_S010` sinon | `861` seulement si `870` est absent |
| 13 | F:141 | Oui | `M389_S005` | `862` |
| 14 | F:142 | Oui | `M389_S027` | `864` |
| 15 | F:143 | Oui | `M389_S000` | Aucune |
| 16 | F:144 | Non | `M389_S006` | `867` |
| 17 | F:145 | Non | `M389_S007` si `870` absent, `M389_S011` sinon | `868` seulement si `870` est absent |

La sélection de la variante lit le flag persistant `870`, produit par
B:134 ; ce n'est pas un choix utilisateur. Ces six corps n'établissent
aucun producteur pour `865`, `866` ou `869`. Le format Yarn publié, les
banques de flags et le format de sauvegarde sont inchangés.

Le port est manuel : le [traducteur](formats/event-translation.md) ne
couvre pas les dialogues, l'orientation ni les `Break` de F. Le pick
consomme l'interaction une seule fois et le runner conserve la remise à
zéro des forces du héros ainsi que la sauvegarde/restauration des cibles
du slot C. Le dialogue commun présente le locuteur et ouvre la boîte en
mode `0` (`MenuOpen`). Si la boîte est déjà ouverte, l'essai s'arrête sans
écrire le flag : il faut une nouvelle interaction. Si elle s'ouvre, le
flag est posé dans le même appel, sans attendre sa fermeture. Sans
présentateur, les marqueurs Yarn sont joués en mode dégradé. Le `Break`
des variantes où `870` est absent termine l'appel F ; il ne reprend jamais
dans la variante suivante.

## Comparaison et recette restante

```powershell
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --filter "FullyQualifiedName~ShipSailorInteractionTests|FullyQualifiedName~Sailor12PilotTests|FullyQualifiedName~ShipProgressionTests"
```

Les fixtures combinent les corps F documentés avec des nœuds et un
locuteur entièrement synthétiques. Elles comparent les observations du
runtime natif et de l'interpréteur sous les mêmes stimuli : boîte occupée
puis nouveau pick, orientation, ouverture du bon nœud et ordre de
l'écriture, progression off/on, reprise C, et marqueurs du mode dégradé.
La trace d'opcodes distingue le chemin natif exclusif du repli legacy ;
les tests du pilote et de B:134 couvrent toujours le choix de C:140 et
la passe des événements de carte.

Sur un projet local autorisé, il reste à parler aux six marins avant et
après la progression de B:134. Vérifier les variantes de F:139/F:145, la
fermeture effective des boîtes et la reprise du jeu, puis vérifier un
rechargement avant/après la pose de `870`. La fixture ne valide ni le
contenu des dialogues du jeu, ni la recette visuelle, ni l'obtention
réelle des prérequis.
