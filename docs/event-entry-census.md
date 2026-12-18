# Recensement des entrées d’événement sur l’export local

Mesure T2.2.13 du 17 décembre 2026, avec
[`AlundraEventTranslator --census`](formats/event-translation.md#recenser-les-entrées-avant-de-choisir-un-lot)
à la base `34eef632`. Seuls l’index des mondes, les `.tileMap` et les
compagnons `.events.json` de l’export autorisé ont été lus. Aucun rapport
brut n’a été conservé, aucun fichier de l’export n’a été modifié.

## Contrôle de référence : carte 389

Les **44 tuples** `(carte, calque, record, slot, octet)` concordent avec
la [matrice versionnée](ship-intro-389.md#couverture-du-dispatch-connu-de-la-carte-389) :
18 A, 7 B, 12 C et 7 F, tous locaux, sans ajout ni omission. Le partage
de A:133 entre six records ramène ces 44 références à **39 entrées
distinctes de table**. Les 39 offsets et la taille du blob (1 708 octets)
concordent avec le [désassemblage versionné](intro-programs-389.txt).
C’est un contrôle de structure, pas une identification de version de
l’export entier ni une nouvelle preuve de dispatch ou de gameplay.

Sur cette carte, les 44 références pointent dans le blob. Sur les 19
références C/F évaluées, une seule est candidate T2.1 (`Entities/12/F:140`,
déjà portée) et 18 sont refusées. Le parcours signale six sites de
naissance, pour cinq records distincts (7, 8, 9, 10, 18), sans réaffectation
ni diagnostic de décodage. Le parcours statique ne prouve pas les naissances ;
la [recette de la carte](ship-intro-389.md#recette-locale-par-scénario)
reste indépendante de cette mesure.

## Mesure du corpus

**483 cartes indexées, 483 lisibles par la CLI**, aucune absente ou rejetée,
483 compagnons lus, et 15 cartes sans référence non nulle recensée. Une
carte lisible signifie que ses données satisfont le contrat du recensement,
pas que son monde se charge ou que tous ses corps se résolvent.

Chaque référence ci-dessous est une propriété non nulle d’un record et
d’un slot. `128` est conservé dans les comptes mais son index masqué est
zéro, donc ce n’est pas un script. Les six références globales n’utilisent
pas le repli de l’interpréteur vers la table locale.

| Slot | Références | Locales | Globales | Index zéro | Offset dans le blob | Index hors table | Offset hors blob |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 1 510 | 1 510 | 0 | 1 | 1 494 | 15 | 0 |
| B | 1 714 | 1 714 | 0 | 0 | 1 714 | 0 | 0 |
| C | 4 119 | 4 113 | 6 | 24 | 4 079 | 10 | 0 |
| D | 616 | 616 | 0 | 4 | 608 | 4 | 0 |
| E | 43 | 43 | 0 | 0 | 42 | 1 | 0 |
| F | 1 032 | 1 032 | 0 | 0 | 1 031 | 0 | 1 |
| **Total** | **9 034** | **9 028** | **6** | **29** | **8 968** | **30** | **1** |

Les 9 034 références se répartissent en 1 714 `MapEvents` et 7 320
`Entities` (5 012 avec bit de chargement, 2 308 sans ce bit ; ce sont des
références, pas des effectifs de records ni des naissances observées).
Sur les **8 999 références locales ayant un index non nul**, 8 968
pointent dans le blob, dont cinq à l’offset zéro (un D, quatre F).
Une adresse dans le blob ne garantit ni une frontière valide ni le corps
attendu ; les quatre F à zéro sont refusés par T2.1.

Les **37 références de script non résolues** se situent sur six cartes.
Hors table : carte 40 (4), 43 (12), 48 (1), 229 (1), 368 (12). Sur la
carte 43, `Entities/1/F:130` pointe à 15 155 pour un blob de 12 octets.
Sur la carte 60, les six C globaux concernent les records 0, 1, 2, 3, 4
et 9. Ces limites sont localisées : elles n’empêchent ni le recensement
ni le choix d’un autre lot. Ne pas reconstruire ces corps ou corriger
l’export dans ce chantier sans décision séparée.

### Candidats T2.1

| Slot | Références candidates | Refusées | Non évaluées | Entrées candidates distinctes `(carte, slot, octet)` |
| --- | ---: | ---: | ---: | ---: |
| C | 93 | 3 986 | 40 | 26 |
| F | 650 | 381 | 1 | 538 |
| **Total** | **743** | **4 367** | **41** | **564** |

Le dénominateur est **5 110 références C/F évaluées** ou **4 004
entrées C/F distinctes évaluées** (564 candidates, 3 440 refusées),
sur 5 151 références C/F déclarées. Les 3 883 références A/B/D/E ne
sont pas évaluées par T2.1. Les 743 références candidates sont réparties
sur 207 cartes ; elles incluent des ports déjà réalisés, comme F:140.
Un candidat a passé le validateur de corps, pas la validation du
comportement, de son propriétaire ou de ses dépendances.

### Sites statiques non prouvés

La CLI remonte **3 255 occurrences `(carte, slot source, octet
source, PC)`** sur 266 cartes. En dédoublonnant par `(carte, PC)`,
il reste **3 217 sites** :

| Type | Occurrences par entrée source | Sites distincts par carte et PC |
| --- | ---: | ---: |
| Naissances (`0x2D` : 1 804 ; `0x8A` : 692 ; `0x8B` : 333) | 2 829 | 2 791 |
| Réaffectations `0x40` | 426 | 426 |

Aucun des records ciblés par les sites de naissance recensés ne manque
au calque `Entities` ; cela ne valide ni leur activation ni la
faisabilité des chemins. Les 426 réaffectations observées écrivent
l’octet zéro (389 en C, 16 en D, 20 en E, 1 en F) : elles désactivent
la référence de bytecode, ne désignent pas de corps global, et leur
entité logique reste non résolue. La CLI ne remonte aucun `ScanIssues`
sur les corps parcourus. Cela n’étend pas le parcours aux dépendances
globales, à l’IA de sprite ou à des chemins non décodés depuis une
entrée connue. Aucun de ces nombres n’est un taux de couverture gameplay.

## Carte 168 : fermeture du dispatch connu

Le calque `Entities` déclare seulement deux références sur cette carte,
toutes deux sur le record 2 : C:131 à l’offset 64 et F:131 à l’offset
92. Les deux entrées pointent dans le blob, le bit de chargement du
record est posé, et aucun site de réaffectation ou de naissance ni
diagnostic de décodage n’est remonté sur cette carte. La garde native
vérifie la carte, le record, le slot et l’octet local complet (`131`, pas
l’octet global `3`).

| Référence connue | Dispatch | Exercé sur fixture synthétique |
| --- | --- | --- |
| `Entities/2/F:131` | Natif depuis T2.2.14. Corps entier accepté par T2.1 : pose le flag temporaire d’index 2 et termine dans le même appel. | Une prise par signal, refus si l’acteur est bloqué, forces horizontales du héros effacées, autres flags et reprise de C préservés. |
| `Entities/2/C:131` | Natif depuis T2.2.15. Port manuel : T2.1 refuse la sélection d’animation du héros. | Attente et reprise au tick, animation, orientation, ouverture différée et ordre des effets, nouvelle interaction et revisite. |

C attend **le flag posé par F**. Au premier tick qui le voit, C verrouille
le contrôle du script, sélectionne l’animation de repos du héros et oriente
l’acteur logique vers lui, avant de tenter le dialogue local, en mode boîte
de message. Si la boîte est occupée, le prochain tick C reprend seulement
à l’ouverture (offset 72), y compris la préparation du locuteur. Ni le
verrou ni le flag ne sont libérés pendant cette attente ; une nouvelle
prise de F ne redémarre pas C. Une fois l’ouverture acceptée, C efface
le flag, libère le verrou du script et revient à l’attente dans le même
tick. Il n’attend pas la fermeture : la boîte conserve son propre bit
de contrôle.

La [fixture](../Alundra.Tests/Arcs/Map168InteractionTests.cs) compare les
deux slots natifs aux deux slots legacy à chaque tick, avec un présentateur
simulé et un nœud Yarn synthétique. Elle contrôle le repli des autres
cartes, records, slots et octets. **Deux références sur deux** de l’export
recensé sélectionnent le natif ; ce n’est pas une preuve de couverture
gameplay. Le compagnon `.events.json` reste requis au chargement et pour
les dispatchs legacy ; aucune des six cartes aux références non résolues
n’est modifiée.

**Recette en jeu non exécutée (🧪).** Sur une entrée autorisée dans la
carte 168, confirmer le spawn du record 2 et l’absence de dialogue sans
interaction. Interagir au contact : vérifier l’animation et l’orientation,
l’affichage Yarn, puis le retour du contrôle à la fermeture. Si un
scénario autorisé permet de présenter une boîte déjà occupée, confirmer
une seule ouverture après libération, sans rejouer animation ni orientation.
Répéter après fermeture, puis après sortie et retour : aucune demande
antérieure ne doit déclencher le dialogue. Le bit de chargement ne suffit
pas à prouver le spawn ou l’éligibilité en jeu.

### Regrouper les prochains lots par famille

Partir des propriétaires recensés dont tous les corps et dépendances sont
résolus. Regrouper les paires C/F si une comparaison des effets et du
graphe d’exécution confirme les mêmes cibles, points d’attente/reprise et
ordre d’animation, dialogue, flags et contrôle. Ne paramétrer que les
différences d’opérandes vérifiées (par exemple le flag ou le nœud local) ;
garder une garde exacte par tuple et une comparaison par variante. Un
même numéro de programme, le statut « candidat T2.1 » de F ou une même
suite d’opérations sans les pauses ne suffisent pas à former une famille.
Laisser à part les références globales, réaffectées ou dynamiques non
résolues, et toute différence de contrôle ou de reprise non expliquée.

## T2.2.16 : dialogues verrouillés jusqu’à la fermeture

Parmi les 748 propriétaires avec un corps local en C et en F, le
graphe déterministe de la 168 n’a donné qu’une correspondance certaine :
la 168 elle-même. La comparaison suit les sauts signés vers leurs cibles
et distingue les instructions de suspension des simples sauts et no-ops.
Le lot de repli ci-dessous appartient à une autre famille : F verrouille
le contrôle **avant** de poser le flag ; C attend puis efface ce flag
**avant** de s’orienter et de tenter l’ouverture. Sur boîte occupée, C
reprend uniquement l’ouverture. Après ouverture, il attend la fermeture,
libère le verrou du script puis reboucle sur le flag dans le même tick.
Une demande déjà posée peut donc être consommée dans ce tick.

| Carte / calque / record | Octets locaux C / F | Offsets d’entrée C / F | Flag temporaire / nœud local | Références sélectionnant le natif dans ce lot |
| --- | --- | --- | --- | --- |
| 252 / `Entities` / 1 | 130 / 130 | 564 / 652 | 1 / 1 | 2 sur 18 recensées |
| 254 / `Entities` / 0 | 129 / 129 | 28 / 92 | 0 / 0 | 2 sur 8 recensées |
| 257 / `Entities` / 0 | 129 / 129 | 16 / 32 | 0 / 2 | 2 sur 2 recensées |

La forme stricte de cette famille fournit 20 propriétaires admissibles
dans l’export. En T2.2.16, seuls les trois ci-dessus ont été retenus : ils exercent
un changement de flag et un changement de nœud indépendant du flag.
Le recensement ne remonte pour ces cartes ni corps manquant ou global,
ni site de réaffectation ou de naissance non prouvé, ni erreur de
lecture du corps ; chaque paire a un seul propriétaire déclaré. Les
sauts rebouclent dans leur propre C et les trois accès au flag (pose,
attente, effacement) visent le même bit temporaire dans chaque paire.
Les cibles sont des nœuds locaux du catalogue existant, vérifiés dans
les sources Yarn converties ; ces nœuds n’ajoutent ni commande, ni
marqueur de flag, ni choix. Aucun contenu de dialogue n’est reproduit ici.

Les [différentiels synthétiques](../Alundra.Tests/Arcs/CloseGatedDialogueTests.cs)
exercent chaque paire : refus si l’acteur est bloqué, consommation
précoce du flag, nouvelle tentative sans rejouer l’orientation, attente
sur une boîte ouverte, libération et relecture d’une demande en file
dans le même tick, revisite et repli des tuples voisins. La seconde
demande est injectée au niveau du scheduler ; ce n’est pas la preuve
qu’un joueur peut interagir pendant le verrou.

**Recette en jeu non exécutée (🧪).** Sur chaque carte, confirmer le
spawn, l’absence d’effet sans interaction, le bon dialogue à l’interaction
et le retour du contrôle seulement après fermeture. Vérifier si possible
une boîte déjà occupée, puis répéter après revisite. Ce premier lot
n’a fermé que le dispatch connu de la 257, sans valider le gameplay
ni retirer le compagnon `.events.json`.

## T2.2.17 : extension bornée et reste de la famille

Sur les **748 propriétaires ayant un corps local en C et en F**, **30**
correspondent au même graphe et au même contrat d’opérandes. Le contrôle
suit les cibles des sauts signés dans les bornes des entrées, vérifie
la boucle vers l’attente du flag, la reprise au dialogue puis la reprise
à l’attente de fermeture, et la terminaison de F sans suspension. Les
trois accès au flag doivent désigner le même bit temporaire dans une
paire et le dialogue doit viser un nœud local en mode boîte de message.

Pour **20 propriétaires**, le chargement est déclaré, les deux corps ont
un propriétaire non ambigu, les cartes n’ont ni entrée non résolue ni
site dynamique recensé, et les nœuds locaux du catalogue ont été vérifiés
dans l’export converti, sans commande, marqueur de flag ni choix dans le
nœud. Le lot ajoute **12 propriétaires / 24 références** au dispatch
natif, soit **15 propriétaires / 30 références** au total pour cette
famille. Le comportement C# n’a pas changé : seules les gardes exactes
et leurs opérandes vérifiés ont été ajoutés.

Chaque paire ci-dessous concerne le calque `Entities` ; `record:octet`
indique l’octet local complet, identique dans les deux slots C et F.

| Carte | Natif avant | Nouveau en T2.2.17 | Reste en legacy dans la famille | Références natives de la famille / toutes références sur la carte |
| --- | --- | --- | --- | --- |
| 252 | `1:130` | `2:131`, `3:132`, `4:133`, `5:134` | — | 10 / 18 |
| 253 | — | — | `1:130` (naissance non résolue sur la carte) | 0 / 8 |
| 254 | `0:129` | `1:130`, `2:131`, `3:132` | — | 8 / 8 |
| 255 | — | `0:129`, `1:130` | — | 4 / 6 |
| 256 | — | `3:132` | — | 2 / 9 |
| 257 | `0:129` | — | — | 2 / 2 |
| 259 | — | — | `0:129`, `1:130`, `4:133` (naissance non résolue sur la carte) | 0 / 23 |
| 260 | — | — | `1:130` (naissance non résolue sur la carte) | 0 / 19 |
| 295 | — | — | `13:142`, `14:143`, `15:144`, `16:145`, `17:146` (naissance non résolue sur la carte) | 0 / 34 |
| 297 | — | `0:129`, `1:130` | — | 4 / 14 |
| 299 | — | — | `0:129`, `1:130`, `2:131`, `4:133`, `6:135` (admissibles, hors lot) | 0 / 14 |

La fixture paramétrée rejoue refus, reprise et revisite pour chacun
des nouveaux propriétaires. Les tests de repli couvrent les voisins,
un tuple admissible hors lot et un tuple sur une carte à naissance
non résolue. À la fin de T2.2.17, il restait **5 admissibles et 10 exclus**
dans cette famille.
La famille 168 et les ports 389 sont inchangés. Les décomptes sont
statiques, pas des taux de couverture gameplay. La recette en jeu reste
à faire pour chaque nouveau propriétaire et le compagnon reste requis.

## T2.2.18 : bilan de la famille

Sur la carte 299, les cinq paires ont été relues dans l’export autorisé :
mêmes cibles de boucle et points de reprise, même flag temporaire dans
F et dans les deux accès de C, boîte de message locale. Le catalogue
pointe vers les nœuds Yarn attendus, sans commande, marqueur de flag ni
choix dans ces nœuds. Seules les cinq gardes du calque `Entities` sont
ajoutées ; le comportement C# partagé reste identique.

| Record | Octets locaux C / F | Offsets d’entrée C / F | Flag temporaire / nœud local |
| --- | --- | --- | --- |
| 0 | 129 / 129 | 40 / 152 | 0 / 0 |
| 1 | 130 / 130 | 56 / 160 | 1 / 1 |
| 2 | 131 / 131 | 72 / 168 | 2 / 2 |
| 4 | 133 / 133 | 104 / 184 | 4 / 4 |
| 6 | 135 / 135 | 136 / 200 | 6 / 6 |

**Delta : +5 propriétaires / +10 références natives.** Le bilan de la
famille est de **20 propriétaires natifs sur 20 admissibles**
(40 références C/F), sur 30 correspondances de graphe recensées. Les dix
autres (20 références) restent en legacy sur les cartes 253, 259, 260
et 295 : leurs corps correspondent, mais des sites de naissance sur
ces cartes ne sont pas résolus. Leur traitement demanderait une preuve
des cibles et de l’éligibilité réelle au chargement et à la naissance,
pas une garde élargie. Les tests exercent les deux slots de chacun de
ces dix propriétaires, les mauvais records et octets, ainsi que le
différentiel des deux slots de chaque nouvelle paire. À la fin de ce lot,
la carte 299 comptait **10 références natives sur 14 recensées**, pas
une fermeture complète ni une preuve de couverture gameplay.

**Recette en jeu non exécutée (🧪).** Pour chacun des cinq records,
vérifier le spawn et l’absence de dialogue sans interaction. Interagir :
l’acteur s’oriente et seul son dialogue s’ouvre ; le héros ne retrouve
le contrôle qu’à la fermeture. Si une boîte est déjà occupée, vérifier
la nouvelle tentative après sa libération, sans rejouer l’orientation.
Répéter après fermeture, puis après sortie et retour sur la carte :
aucune demande antérieure ne doit déclencher le dialogue.

## T2.2.19 : fermeture du dispatch connu de la carte 299

Le même relevé dans les 748 paires locales trouve deux correspondances au
graphe avec **pause d’un tick à la place de l’orientation** : carte 299,
`Entities/3/C:132` et `F:132`, puis `Entities/5/C:134` et `F:134`. Leurs
corps, flags temporaires distincts (3 et 5) et nœuds locaux ont été relus
en lecture seule, sans site dynamique ni diagnostic de décodage recensé.

| Record / octet C et F | Entrées C / F | Pause C | Reprise à l’ouverture | Attente de fermeture |
| --- | --- | --- | --- | --- |
| `3:132` | 88 / 176 | 94 | 95 | 98 |
| `5:134` | 120 / 192 | 126 | 127 | 130 |

La garde des deux tuples sélectionne explicitement cette variante. F verrouille
puis pose le flag ; C le consomme et rend la main **avant** la première
tentative d’ouverture, sans changer la direction. Au prochain tick C
éligible, il reprend directement à l’ouverture, sans retester le flag
ni rejouer le verrou. Si la boîte est occupée, il reprend au même site ;
une fois ouverte, seule la fermeture est attendue. Après fermeture,
il libère le verrou et revient au test du flag dans le même tick. Une
demande en file peut être consommée alors, mais la pause s’applique de
nouveau avant l’ouverture. Les 20 propriétaires avec orientation
conservent leur configuration et leur parcours.

Les [différentiels](../Alundra.Tests/Arcs/CloseGatedDialogueTests.cs)
exercent les deux slots de chaque variante, l’absence d’ouverture au
tick de pause, les reprises, le refus sur acteur bloqué, les mauvais
octets/records et les exclusions précédentes. La comparaison à
`--census` donne **14 références sur 14** en dispatch natif : records
0, 1, 2, 4 et 6 avec orientation ; 3 et 5 avec pause. Cela ne prouve pas
le gameplay réel et ne permet pas de retirer le compagnon `.events.json`,
toujours requis au chargement et pour le legacy ailleurs.

**Recette en jeu non exécutée (🧪).** Pour les records 3 et 5, vérifier
l’absence de dialogue sans interaction, le maintien de la direction et
du verrou pendant la pause, puis le dialogue attendu et la restitution
du contrôle après fermeture. Vérifier si possible une boîte déjà
occupée, puis répéter après fermeture et après revisite.

## T2.2.20 : signaux temporaires F validés par T2.1

Le recensement compte **650 références F candidates T2.1**, dont **378**
corps complets qui posent un bit temporaire puis terminent. Sur ces 378,
2 étaient déjà natifs (168 et 389), 266 sont sur des cartes écartées
par le filtre de résolution statique, 2 n’ont pas de consommateur C
local sur un propriétaire chargé et 69 ne passent pas la vérification
du graphe consommateur. Les **39** autres correspondent aux formes de
consommateur C recherchées ; **30** partagent le graphe C du lot
ci-dessous et seuls les 12 sélectionnés sont confirmés pour ce port.
Ces nombres comptent des
références de record, pas des exécutions en jeu.

Le lot porte **12 slots F**, et aucun C. Ces trois cartes permettent de
vérifier l’intégralité des références recensées : seuls C et F sont
présents, un propriétaire déclaré par entrée et aucun site de naissance
ou de réaffectation non résolu. Sur une même carte, les bits temporaires
des couples sont distincts. Chacun n’est lu et effacé que par son C
dans les corps recensés. Les nœuds locaux du catalogue ont été vérifiés :
pas de commande, marqueur de flag ni choix dans ces nœuds.

| Carte / calque | Records (ordre des colonnes) | Octets locaux C et F | Bits temporaires | Nœuds locaux dans C | Delta natif / références recensées |
| --- | --- | --- | --- | --- | --- |
| 373 / `Entities` | 0, 1, 2 | 129, 130, 131 | 0, 1, 2 | 0, 1, 2 | 3 / 6 |
| 374 / `Entities` | 0, 1, 2, 3, 4 | 129, 130, 131, 132, 133 | 0, 1, 2, 3, 4 | 0, 1, 3, 4, 2 | 5 / 10 |
| 376 / `Entities` | 0, 1, 2, 3 | 129, 130, 131, 132 | 0, 1, 2, 3 | 0, 1, 2, 3 | 4 / 8 |

La CLI T2.1 a généré les 12 brouillons hors de l’export. Chacun a été
relu : une écriture du bit attendu et un retour synchrone, sans verrou
ni attente. Les brouillons ont été supprimés et ne font pas partie du
runtime. Le port emploie la même action nommée que F:131 en 168, après
le préambule F commun (prise du signal et forces horizontales du héros).

Dans ce lot, C reste interprété. Il attend le bit, cède un tick **avant** de
l’effacer, puis verrouille, oriente l’acteur, sélectionne l’animation
du héros et ouvre le dialogue local. Il reprend à l’ouverture si la
boîte est occupée, puis à l’attente de fermeture, libère le verrou et
reboucle. Les [différentiels](../Alundra.Tests/Arcs/TemporaryInteractionSignalTests.cs)
vérifient le bit et les autres flags, le refus sur acteur bloqué, la
seconde prise F pendant la pause sans déplacement du curseur C,
l’ordre des reprises et les mauvais tuples. Le delta est de 12
références F natives ; les 12 C et le compagnon restent requis.
Dans la forme F recensée, 14 des 378 références sont désormais natives
et 364 restent legacy, dont 18 autres correspondances à ce graphe C
hors lot et non confirmées pour un port.

**Recette en jeu non exécutée (🧪).** Pour chaque record retenu,
confirmer le spawn et qu’en l’absence d’interaction C attend. Interagir :
vérifier la pause avant les effets de C (par pas logique si nécessaire),
le dialogue local attendu et le retour du contrôle après fermeture.
Si possible, répéter avec une boîte occupée, puis après revisite.
Le recensement et la fixture ne prouvent pas le rendu ni l’éligibilité en jeu.

## T2.2.21 : fermeture du dispatch connu sur 373, 374 et 376

Les douze C du tableau T2.2.20 ont été relus avec leur F dans l’export
autorisé, y compris le retour à l’attente du bit, le sens du saut et
les opérandes du catalogue Yarn. Le graphe est identique sur les trois
cartes. Seuls le bit et le nœud local varient ; en 374, les records
2, 3 et 4 ouvrent respectivement les nœuds d’index 3, 4 et 2.

| Point de reprise de C | Effets avant la reprise suivante |
| --- | --- |
| Attente du bit (`+0`) | Bit absent : aucun effet ; bit présent : pause d’un tick sans effacement ni verrou. |
| Après la pause (`+4`) | Effacer le bit, verrouiller, orienter l’acteur, mettre le héros au repos, puis tenter d’ouvrir le dialogue. |
| Ouverture (`+12`) | Si la boîte est occupée, ne retenter que l’ouverture ; ne pas rejouer les effets précédents. |
| Attente de fermeture (`+15`) | Tant que la boîte est ouverte, garder le verrou. À sa fermeture, libérer le contrôle puis revenir à l’attente du bit. |

Les reprises sont désormais des états C# par acteur : aucun brouillon
ni opcode n’est exécuté pour ces paires. F garde son contrat synchrone
(signal sans verrou). Contrairement à 168, le bit est effacé avant
l’ouverture et le contrôle n’est pas libéré à l’ouverture ; contrairement
à la variante à pause de 299, la pause est **avant** l’effacement et
l’orientation et l’animation de repos restent présentes.

Le delta est de **+12 slots C**. Le recensement ne relève, sur ces trois
cartes, ni référence manquante ou globale, ni autre slot, ni site de
naissance ou de réaffectation non résolu. Les sélecteurs couvrent donc
**6/6 références en 373, 10/10 en 374 et 8/8 en 376**. C’est une
preuve de dispatch des références connues, pas une recette en jeu ni
une preuve que le compagnon, toujours requis au bootstrap, est dispensable.

Les 12 différentiels comparent les paires complètes avant, pendant et
après le dialogue : acteur bloqué, signal répété pendant la pause,
reprises sur boîte occupée, reprise après fermeture et retour du
contrôle sans altérer les autres bits. La revisite synthétique recrée
l’acteur et le runner avec la même session après `InstallForMapEntry` :
le bit temporaire en attente disparaît, le bit persistant est conservé
et une nouvelle interaction fonctionne. Les 24 cas de garde vérifient
notamment les mauvais records, octets locaux/globaux, slots et cartes.

**Prochain lot candidat, non activé :** 377 (`Entities/0/C:129 F:129`,
`Entities/1/C:131 F:131`, `Entities/2/C:130 F:130`). Les six références
de la carte sont locales et résolues sans diagnostic ni site dynamique ;
les trois paires ont le graphe ci-dessus, avec bits et nœuds `0,2,1`
dans l’ordre des records. Les trois F ont été confirmés aussi par le
traducteur T2.1. Ce sont trois des 18 correspondances restées hors
T2.2.20 : les 15 autres ne sont pas confirmées pour un port. Les paires
de 377 restent entièrement interprétées dans ce lot.

**Recette en jeu non exécutée (🧪).** Suivre la recette T2.2.20 sur
chaque propriétaire. Confirmer en particulier que F ne verrouille pas,
que la pause précède les effets de C (par pas logique si nécessaire)
et que seul le dialogue fermé rend le contrôle. Si une autre boîte est
déjà ouverte, vérifier que le nœud attendu ne s’ouvre qu’après sa fermeture.
Après revisite, vérifier l’absence d’ouverture automatique et refaire
l’interaction. la fixture ne reproduit ni le rendu ni le chargement complet.

## T2.2.22 : audit des dix-huit paires restantes

Le rapprochement du recensement et des graphes complets retrouve **66**
correspondances C/F, dont **36** sur des cartes écartées par le filtre
de résolution statique (8, 10, 135, 162, 176, 331 et 372).
Elles restent legacy : le graphe seul ne résout pas les naissances et
réaffectations. Sur les **30** correspondances restantes, 12 étaient
déjà natives, 17 passent dans ce lot et une reste exclue.

Les 18 couples relus ont un propriétaire déclaré chargé, des C/F
locaux et un graphe identique à T2.2.21. La vérification a suivi toutes
les entrées de record des cartes candidates : pas d’autre entrée dans
les corps retenus, ni d’autre lecture ou écriture du bit par ces
scripts ou les dialogues recensés. Les deux affectations de programme
sprite en 169 concernent les seuls records 11 et 12, sans changement
de contexte, et leur slot sprite C:101 n’a pas de handler enregistré ;
elles ne réaffectent pas les C/F de l’acteur retenu. Le traducteur T2.1
a généré les 18 F : chacun écrit exactement le bit prévu puis
retourne, sans attente ni verrou. Les brouillons n’ont pas été conservés.

| Carte / calque `Entities` | Record : C/F → bit / nœud local (indices) | Références couvertes / recensées |
| --- | --- | --- |
| 169 | `0:131/129 → 0/4` | 2 / 10 |
| 170 | `3:131/132 → 0/0` | 2 / 3 |
| 175 | `1:131/130 → 1/2` | 2 / 3 |
| 183 | `3:135/132 → 8/0`, `13:136/136 → 13/7` | 4 / 31 |
| 194 | `0:129/129 → 0/0`, `2:131/131 → 2/1` | 4 / 7 |
| 195 | `0:129/129 → 0/0`, `1:130/130 → 1/1`, `2:131/131 → 2/2` | 6 / 8 |
| 364 | `0:129/130 → 0/0` | 2 / 23 |
| 375 | `0:129/129 → 0/0`, `2:131/131 → 2/2`, `3:132/132 → 3/3` | 6 / 10 |
| 377 | `0:129/129 → 0/0`, `1:131/131 → 2/2`, `2:130/130 → 1/1` | **6 / 6** |

**Exclusion :** `194/Entities/1/C:130 F:130` possède le graphe et le
bit 1 attendus, mais le nœud `M194_S002` manque dans la source Yarn
et l’asset compilé. Les deux slots restent interprétés ; aucun nœud
de remplacement n’est choisi. Les autres références hors tableau
restent inchangées, notamment les voisins 195/3, 375/1 et 375/4,
qui ne suivent pas ce graphe C/F complet.

Le delta est de **+34 références natives** (17 C et 17 F) ; 377 est
la seule carte supplémentaire à atteindre le dispatch natif de toutes
ses références recensées. Les 17 nouveaux différentiels C/F utilisent
les mêmes reprises, refus, boîte occupée, verrou et revisite que
T2.2.21. Les gardes exercent les octets C/F échangés, le record exclu,
les voisins, les octets globaux et les autres slots. Aucun des deux
comportements natifs ni le moteur n’a changé.

**Recette en jeu non exécutée (🧪).** Appliquer la recette T2.2.21
aux 17 propriétaires avec les nœuds du tableau ; distinguer en
particulier les records 1 et 2 de 377. Ne pas assimiler le recensement
à une preuve de comportement en jeu, ni au retrait du compagnon.

## T2.2.23 : qualification des naissances de la famille

Le rapprochement de `--census` avec les corps locaux retrouve les
**36** couples écartés en T2.2.22. Le tableau compte les PC distincts
des sites de naissance par carte. Aucun `0x40` de réaffectation de
programme de record n’est remonté dans ces parcours ; cela ne
prouve ni l’unicité de l’instance, ni l’absence d’effet indirect.

| Carte | Couples | Naissances `0x2D` / `0x8A` / `0x8B` | Records candidats visés directement | Qualification |
| --- | ---: | ---: | --- | --- |
| 8 | 1 | 1 / 1 / 1 | 9 | Naissance et réarmement ; bloqué. |
| 10 | 10 | 60 / 44 / 1 | 24–31, 111, 113 | Inventaire seul ; une naissance directe par candidat, effets et coexistence non qualifiés. |
| 135 | 7 | 32 / 2 / 1 | 1, 3–6, 28 ; pas de site direct pour 2 | Inventaire seul ; origine non établie pour 2 et `Entities/7/C:128` non résolu. |
| 162 | 5 | 3 / 0 / 0 | 0, 1, 2 ; pas de site direct pour 4 et 13 | Deux couples qualifiés statiquement, trois bloqués. |
| 176 | 1 | 4 / 0 / 0 | 13 | Inventaire seul ; naissance directe, effets non qualifiés. |
| 331 | 10 | 60 / 44 / 1 | 24–31, 111, 113 | Inventaire seul ; même distribution qu’en 10, pas de preuve de séparation par analogie. |
| 372 | 2 | 4 / 0 / 0 | Aucun | Deux nœuds Yarn absents ; bloqué malgré la disjonction des cibles directes. |
| **Total** | **36** | **164 / 91 / 4** | **31 couples visés** | **2 qualifiés, 6 bloqués après examen, 28 inventoriés seulement.** |

**Lecture du runtime.** Les trois opcodes transmettent un numéro de
record à [`SpawnEntityByRecordId`](../Alundra/Maps/WorldProxy.cs).
Ils ignorent le bit de présence
initiale et la zone de naissance, pas `IsEnabled` ni la capacité de la
table. Ils instancient un nouvel acteur sans dédupliquer par numéro de
record ; le mappeur reprend `EntityRefId` et les octets C/F du record.
La naissance en B entre dans le tick en cours, celle créée pendant le
programme d’un acteur dans le suivant. `0x8A` place le nouveau venu
en absolu ; `0x8B` prend le premier résultat de sa recherche comme
référence de position, sans modifier le record de cette référence.
`0x43` change le contexte logique de l’appelant, pas son `EntityRefId`
ni le dispatch C/F de la cible. Un `0x40` qui suit pourrait en
revanche modifier les octets de la cible et réinitialiser son état.

**Carte 8 — naissance directe, multiplicité non levée.**
`8/Entities/9/C:130 F:131` consomme le bit temporaire 0 et utilise
`M8_S001`, présent dans la source et l’asset compilé. Le record est
activé mais n’a pas le bit de naissance initiale. `MapEvents/9/B:138`
appelle `0x2D` sur 9 si le flag persistant 202 est posé ; si le flag
est absent, il termine. Aucun saut ne reboucle après la naissance
dans cet appel. En revanche, `RunMapEventsPass` réarme B hors zone :
un retour en zone avec le flag toujours posé peut donner une
seconde instance si la première existe et qu’un slot est libre.
Les instances auraient alors le même tuple et le même bit, avec
deux états C. Ce risque suffit à maintenir le blocage ; ni le
second spawn en jeu ni son ordre n’ont été observés.

`MapEvents/3/B:132` crée 19 par `0x8A` ; son C ouvre un autre
dialogue et agit sur le contrôle du héros. `Entities/23/C:151`
crée 24 par `0x8B` relativement à son propre contexte ; ses
écritures d’animation et de force ciblent ses enfants, et ses
écritures de flags d’entité ciblent son propre contexte. Le record
9 a le héros pour parent via B:138, pas 23. Aucun accès distinct
au bit temporaire 0, ni alias de corps C/F, ne ressort des graphes
locaux inspectés ; cela n’exclut pas une boîte occupée ou un effet
de collision dû aux autres acteurs.

**Carte 162 — séparer les tuples, pas tout le déroulement.**
`MapEvents/1/B:130` crée 0, 1 et 2, tous activés et éligibles aussi
au chargement (sous réserve de leur zone). Le chemin dynamique
n’est donc pas une simple preuve de séparation ; les couples
`0/C:132 F:131`, `1/C:133 F:132` et `2/C:134 F:133` restent
legacy tant que la coexistence n’est pas qualifiée. Le même B
déplace le héros et ouvre une boîte. `MapEvents/6/B:135` peut
chercher le record 2 pour contexte, sans modifier ses C/F ni
ceux de 4 ou de 13. Les écritures du slot C **sprite** par les A
de 14 et 15 concernent ces deux seuls acteurs ; C:101 n’a pas de
handler enregistré et n’est pas un octet C de record.

Les 23 références sont locales et lisibles. Les deux tuples
suivants ont un propriétaire déclaré chargé, aucun site de
naissance directe et aucun alias d’entrée ni accès au bit par un
autre script ou un nœud recensé. Les nœuds sont présents dans la
source et l’asset compilé, sans commande, flag ni choix. Le
traducteur T2.1 confirme pour chaque F l’écriture unique du bit
avant retour ; C correspond au graphe et aux reprises T2.2.21.

| Tuple admissible pour un prochain lot, non activé | Bit temporaire | Nœud |
| --- | ---: | --- |
| `162/Entities/4/C:131 F:130` | 3 | `M162_S002` |
| `162/Entities/13/C:135 F:134` | 13 | `M162_S007` |

Les naissances voisines peuvent encore influencer le contexte du
monde, le contrôle ou la disponibilité de la boîte. La future
fixture différentielle devra vérifier les reprises avec une boîte
occupée et la non-capture de 0, 1 et 2 ; la qualification ne
promet pas un ordre de sélection ou de collisions en jeu.

**Carte 372 — disjonction des records, pas des dépendances.**
`MapEvents/0/B:129` crée 3, 4 et 6 ; `Entities/0/C:129` crée 5.
Les destructions recensées ciblent ces mêmes voisins, pas les
records 1 ou 2. Le B possède son propre dialogue, choix et effets
sur le contrôle ; l’absence de naissance directe ne prouve pas
que le C candidat ne rencontrera pas une boîte occupée. Les
graphes recensés ne montrent ni alias des corps ni accès par un
autre script aux bits 4 ou 5. En revanche les nœuds `M372_S003`
pour `1/C:130 F:129` et `M372_S004` pour `2/C:131 F:130` sont
absents à la fois de la source et de l’asset compilé. Les deux
couples restent bloqués, sans substituer un nœud ni dégrader cette
absence en autorisation de port.

**Validation.** 172 cas synthétiques existants vérifient les portes
de naissance, le parent et la position, la naissance répétée,
le réarmement B, les recherches, la réaffectation et les paires
C/F déjà portées. Les 17 cas d’intégration de naissance/réarmement
qui exigent un export à un emplacement fixe au-dessus des binaires
ne sont pas une preuve de ce lot ; aucun export n’a été copié ou
relié. Le relevé n’est pas une recette en jeu. Aucun port, garde
ou format ne change et le compagnon reste requis.

Pour reproduire, passer successivement les sept cartes à `--census`
en gardant le JSON en mémoire ; dédupliquer les sites par `Pc` sur
chaque carte et croiser leur `Record` avec les couples dont les
corps C et F correspondent au graphe. Pour 8, 162 et 372, suivre
aussi les branches des sources et des entrées des nouveaux acteurs,
puis résoudre les nœuds dans le catalogue, la source et l’asset.

## T2.2.24 : deux paires natives sur la carte 162

Seuls `162/Entities/4/C:131 F:130` (bit temporaire 3, `M162_S002`)
et `162/Entities/13/C:135 F:134` (bit 13, `M162_S007`) passent en
C#. Les 23 entrées locales ont été relues : aucun autre chemin
ne rejoint les corps retenus ni n’accède à leurs bits dans les
scripts ou dialogues recensés. Les naissances de B:130 visent
0, 1 et 2, et le changement de contexte de B:135 vise 2 ; ni les
slots de 4 et 13 ni leurs nœuds ne sont réaffectés. Les deux nœuds
sont présents dans la source et l’asset Yarn compilé. La CLI T2.1
a bien généré deux F à écriture unique suivie d’un retour ; les
brouillons ont été supprimés et les comportements C/F n’ont pas
été modifiés.

Le différentiel passe par le vrai `RunMapEventsPass` sur un B
synthétique : trois appels de naissance créent les records 0, 1
et 2 dans le faux monde, avec leur marqueur de tick de naissance,
puis B ouvre une autre boîte. Les deux paires C/F sont comparées
avec le legacy : le signal reste présent pendant la pause, C
efface et verrouille avant la tentative, retente l’ouverture
seule pendant la contention, puis attend sa propre fermeture
avant de rendre le contrôle. Les gardes laissent les six couples
bloqués en legacy, y compris ceux des voisins créés en 162, et
refusent les octets C/F échangés. La fixture injecte les
naissances et l’occupation de la boîte ; elle ne rejoue pas les
préconditions ni l’ordre complet du B réel.

Le delta est de **+4 références natives sur 23** en 162 ;
19 restent interprétées. Sur les 36 couples du relevé dynamique,
seuls les deux qualifiés sont portés. Les six blocages et les
28 couples seulement inventoriés restent inchangés, tout comme
le compagnon et l’exclusion distincte de 194/1.

**Recette en jeu non exécutée (🧪).** En 162, confirmer le
chargement et le nœud attendu des records 4 et 13. Avec et sans
la séquence voisine, valider la pause avant effacement, la
reprise à l’ouverture dès que la boîte est libre et la
restitution du contrôle après fermeture ; refaire après
revisite. Observer les naissances 0, 1 et 2 sans supposer
qu’elles ont lieu à chaque passage ni qu’elles sont portées.

## T2.2.25 : qualification des cartes 135 et 176

Relevé ciblé de l’export autorisé, sans modification : `--census` donne
47 références et 35 sites de naissance en 135 (32 `0x2D`, deux `0x8A`,
un `0x8B`) et 21 références et quatre `0x2D` en 176. Les huit
couples sont `PossibleDynamicRecord` : le record est activé et son
préfab est résolu, mais le bit de création initiale est absent. Les
46 corps locaux résolus de 135 et les 21 de 176 ont été parcourus
depuis leurs entrées, avec les deux issues des branches et les reprises
après suspension. `135/Entities/7/C:128` est la seule référence non
résolue de ce périmètre.

### Producteurs, réarmement et cycle A/C/F

- **135, `MapEvents/0/B:129` (@136).** C’est le seul producteur
  recensé pour 1, 3–6, 7 et 28. Les tests de G201 à G208 sont
  successifs, pas exclusifs : chaque branche de naissance fait une
  pause puis passe au test suivant. G203 crée 0 (`0x2D @157`) puis
  28 (`0x8A @159`), sans pause entre les deux ; l’écriture de position
  de `0x8A` vise le nouvel acteur 28. Le corps finit à @212.
- **176, `MapEvents/8/B:137` (@668).** Si G1660 est posé, il tente
  `0x2D @673` pour 13, puis termine à @675 ; sinon, il termine sans
  naissance. Les trois autres sites visent 4 et 5 depuis B, puis 6
  depuis le C de 5. Aucun de ces trois sites ne crée 13.
- **Unicité bornée à une présence sur la carte.** Chaque producteur a
  un seul record B et une seule occurrence par cible, sans boucle de
  création, test « déjà vivant » ni drapeau posé à la naissance. Les
  corps locaux ne modifient pas leurs drapeaux de sélection. Après `0xFF`,
  l’interpréteur reste sur la fin du programme ; modifier le drapeau
  après coup ne relance pas B. Les deux zones couvrent la grille entière
  (`x=0..51`, `y=0..59`), bornes incluses, et le mouvement normal du héros
  est borné à la carte par `ScriptedMotion.ClampStepToMapEdge`. Les
  placements directs du héros dans les graphes relus ne le placent pas
  hors de ces zones. D’où **au plus une tentative par cible sans sortie
  de grille**, non une garantie de naissance (capacité des slots, etc.).
  Si `WorldProxy.RunMapEventsPass` observe le héros hors zone et que le
  B peut tourner à son retour, il repart du début. `SpawnEntityByRecordId`
  ne déduplique pas : dans ce cas, un acteur encore vivant n’interdit
  pas une seconde naissance. Une nouvelle visite reconstruit les
  records B ; ce n’est pas une garantie d’unicité sur toute la sauvegarde.
- **Cycle des huit déclarations.** Un acteur né d’un B rejoint le tick
  de naissance. À `Loaded → Normal`, `PickEventTrigger` choisit A ;
  l’index A du record et le code A du sprite sont nuls, donc A ne
  joue pas de script ni de handler d’initialisation pour ces types.
  Ensuite, F pose le bit indiqué ; le C du même propriétaire attend ce
  bit temporaire partagé sur la carte, cède un tick, l’efface, verrouille
  le contrôle, se tourne vers le héros et place le héros en animation d’attente.
  Il retente l’ouverture locale en mode 1 tant que la boîte est occupée,
  attend la fermeture, rend le contrôle et boucle. Les cinq titres
  distincts de 135 et celui de 176 ont été trouvés dans la source et
  dans les nœuds de l’asset Yarn compilé. Aucun de ces nœuds n’a de
  choix ou d’écriture de flag.

| Tuple | Naissance et sélection | Signal / nœud | Qualification |
| --- | --- | --- | --- |
| `135/Entities/1/C:130 F:129` | B:129 `0x2D @149`, G202 | T1 / `M135_S004` | Non : signal partagé, pas d’exclusivité démontrée avec les autres consommateurs. |
| `135/Entities/2/C:131 F:129` | Ni chargement initial ni producteur recensé | T1 / `M135_S005` | Non : naissance non prouvée, en plus du partage de T1. |
| `135/Entities/3/C:132 F:129` | B:129 `0x2D @173`, G204 | T1 / `M135_S006` | Non : peut cohabiter avec 5 si G204 et G206 sont déjà posés ; même corps ne signifie pas même propriétaire. |
| `135/Entities/4/C:133 F:129` | B:129 `0x2D @181`, G205 | T1 / `M135_S007` | Non : peut cohabiter avec 6 si G205 et G207 sont déjà posés. |
| `135/Entities/5/C:132 F:129` | B:129 `0x2D @189`, G206 | T1 / `M135_S006` | Non : même concurrence possible avec 3, dans l’ordre réel des ticks. |
| `135/Entities/6/C:133 F:129` | B:129 `0x2D @197`, G207 | T1 / `M135_S007` | Non : même concurrence possible avec 4. |
| `135/Entities/28/C:139 F:135` | B:129 `0x8A @159`, G203 ; naissance attestée par A17 | T3 / `M135_S127` | Admissible statiquement : tentative unique dans la zone, aucun autre accès à T3 ni alias du graphe C/F dans les entrées et nœuds relus. |
| `176/Entities/13/C:131 F:133` | B:137 `0x2D @673`, G1660 ; naissance déduite du graphe | T13 / `M176_S010` | Admissible statiquement : tentative unique dans la zone, aucun autre accès à T13 ni alias du graphe C/F dans les entrées et nœuds relus. |

**Incidence de 135/7 et de la scène voisine.** Le record 7 peut
naître via G208 (`B:129 @205`). Son `C:128` n’a pas de corps et
`128 & 0x7f == 0` : `RunPickedEvent` utilise le C du sprite (code 0,
sans handler pour ce type), et non le bytecode du compagnon. Ce
n’est pas un acteur sans effet : son F:129 écrit T1. Le même F
est utilisé par 0, 1–6, 11 et 14 ; outre les C du tableau, les C
de 0, 11 et 14 lisent puis effacent T1. `MapEvents/13/B:142` le
pose aussi à @945 sous G1654 et non-G1655. A17 atteste cette
injection de T1 et la boîte à choix de 0 (`M135_S001`, qui pose T0),
pas celle de 28 ; ses assertions couvrent la naissance de 28,
pas son interaction. Les combinaisons de drapeaux du tableau
sont acceptées par B, pas observées dans cet arc. On ne transforme
donc ni le partage de T1 en signal individuel ni l’absence de
corps C de 7 en preuve d’inertie. Aucun accès à T3 par 7 n’est
identifié dans le runtime courant.

**Contexte ne veut pas dire modification.** En 135, le B:141
vise 27, puis revient au héros ; les C qui changent de contexte
visent 13, 16 ou le héros. Le `0x8B` crée 26 et n’écrit que sur
l’acteur créé ; les destructions relevées visent 8–10, 17, 24
ou 27. En 176, le B:134 passe par 4 puis revient au héros, et
les `0x41` des A de 15/16 modifient leurs propres codes sprite,
pas les octets C/F de 13. Aucun `0x40` ne réaffecte un programme
dans les deux graphes de carte. Les voisins peuvent déplacer
le héros, retarder l’interaction ou occuper la boîte ; aucun
de ces sites ne réécrit le record, les slots ou le nœud de 28
ou de 13. En 176, [A13/A15](../Alundra.Tests/Arcs/Day3SceneArcTests.cs)
initialisent G1660 mais suivent les séquences de 4 ou de 5/6
(T0 à T3 dans A15), sans assertion sur @673, T13 ou le nœud de 13.
La preuve de séparation n’est pas une recette en jeu.

**Suite bornée :** seuls `135/Entities/28/C:139 F:135` et
`176/Entities/13/C:131 F:133` sont proposés pour un prochain lot
de portage. Comparer les deux slots au legacy sur des fixtures
avec le vrai dispatch B : drapeau absent/présent, passages répétés
dans la zone, nouvelle visite et sortie/rentrée artificielle
avec acteur encore vivant. Vérifier aussi la contention due à
une boîte voisine (dont la scène de 0), le signal intact jusqu’à
la reprise C, les nœuds attendus et le refus des autres tuples.
Les six couples à T1 restent hors de ce lot proposé ; il faut
établir l’origine de 2 et les ordres de consommation de T1
en présence d’autres propriétaires avant de les requalifier.
Bilan des 36 couples dynamiques : deux portés en 162, deux
nouvellement admissibles, douze écartés avec motif et vingt
encore au seul stade de l’inventaire. **Aucun dispatch n’a
changé** ; ni les deux cartes ni le compagnon ne sont déclarés
clos.

Validation : `--census` filtré sur 135 et 176, comparaison des
graphes et des nœuds de l’export contre `EventProgramWalk`, le
cycle des acteurs, le dispatch B et les liaisons Yarn ; 171
tests synthétiques ciblés réussis (recensement, passage B et
réarmement, naissances et contextes, indices et signal C/F).
Les arcs à données réelles sont des preuves versionnées relues,
pas des tests rejoués pour ce lot.

## T2.2.26 : deux paires natives sur les cartes 135 et 176

Le sélecteur réutilise le comportement C/F existant, uniquement pour
`135/Entities/28/C:139 F:135` (T3, `M135_S127`) et
`176/Entities/13/C:131 F:133` (T13, `M176_S010`). Le recensement et
les corps de l’export autorisé en lecture seule reconfirment les octets
exacts, les branches G203/G1660 et les deux producteurs. La CLI T2.1
a traduit les deux F : une écriture temporaire suivie d’un retour
dans chaque cas. Les brouillons ont été supprimés sans publication.

Le [différentiel](../Alundra.Tests/Arcs/TemporaryInteractionSignalTests.cs)
exécute un B synthétique par `RunMapEventsPass`, avec les mêmes
drapeaux et les bornes de la grille. Sans drapeau il n’y a pas de
naissance, et le poser après la fin de B ne relance pas B en zone.
Les passages suivants en zone ne recréent pas l’acteur ; une sortie
artificielle puis un retour peuvent le recréer alors que le premier
existe encore. Le montage 135 couvre la naissance voisine de 0 et
le placement `0x8A` de 28 ; le 176 couvre la naissance `0x2D` de 13.
Une nouvelle carte de test conserve le drapeau persistant, efface
la demande temporaire et rejoue A sur un nouvel acteur. Le faux
monde ne rejoue ni tous les scripts des cartes ni leur physique.

Après F, C garde la demande pendant le tick de pause, l’efface
avant de verrouiller et d’essayer l’ouverture, puis ne retente
que l’ouverture en cas de refus. Il rend le contrôle après la
fermeture. La boîte concurrente en 135 vient du record 0 dans une
scène synthétique qui pose aussi T1 ; ce bit n’est pas consommé
par 28. En 176, le harnais injecte une boîte déjà ouverte.
Les gardes excluent les six couples 135 à T1 ainsi que les octets
échangés et les alias essayés. `135/7/C:128` reste au dispatch
sprite et son F:129 interprété pose T1, pas T3.

Le lot ajoute **2 références natives sur 47 en 135** et **2 sur 21
en 176**. Quatre des 36 couples dynamiques recensés sont désormais
portés (deux en 162, deux ici) ; douze restent écartés avec motif et
vingt restent inventoriés. Ni les cartes ni le compagnon ne sont
clos. Build solution réussi ; 755 tests ciblés passent sans export
adjacent aux binaires.

**Recette en jeu non exécutée (🧪).** En 135, sous G203, observer
28 lors de la naissance avec 0, puis vérifier `M135_S127` après
la scène voisine ; ne pas confondre son signal avec T1. En 176,
sous G1660, confirmer la naissance de 13 et `M176_S010` après
les séquences voisines. Pour les deux, vérifier la restitution
du contrôle et refaire après une vraie revisite.

## T2.2.27 : qualification des cartes 10 et 331

**Aucun des vingt couples n’est admissible isolément.** Deux
recensements et deux parcours indépendants donnent chacun
200 références locales résolues et 105 sites de naissance
(60 `0x2D`, 44 `0x8A` et un `0x8B`), sans `0x40` ni problème de
décodage. Chaque couple du tableau a une cible directe unique.
La concordance des résultats ne transfère aucune preuve de jeu
d’une carte à l’autre.

### Producteur, cycle et interférences

- Sur **chaque** carte, `MapEvents/1/B:130` part à @468. Il dessert
  la grille entière (`0..51`, `0..59`, bornes incluses) et teste
  chaque G indépendamment. Après une naissance, la pause reprend
  au test suivant ; il n’y a ni branche exclusive pour le groupe,
  ni boucle de naissance, ni test d’acteur déjà vivant. Aucun
  corps local parcouru n’écrit les dix G du tableau. À `0xFF @646`,
  B s’arrête sans s’effacer : un changement de G en zone ne le
  relance pas. Une sortie de zone observée par `RunMapEventsPass`
  le réarme sans détruire les acteurs : un retour peut en créer un
  second tant que le premier existe et qu’un slot est libre. La
  marche normale du héros est bornée à la grille ; la revisite
  reconstruit B et les acteurs. Cette borne n’est pas une preuve
  d’unicité sur toute une partie.
- Les vingt records sont activés, avec préfab résolu et bit de
  création initiale absent. `SpawnEntityByRecordId` crée une
  instance du record (`EntityRefId`, octets C/F). Elle rejoint le tick
  de naissance de B, passe de `Loaded` à `Normal` par A sans
  script A, puis participe à la sélection normale de C/F. Les
  codes de sprite A/C/F sont nuls pour ces records. Le F:129
  pose le même **T0 de carte** ; C l’attend, cède un tick, l’efface
  sans le relire, verrouille, oriente l’acteur, sélectionne le repos
  du héros et ouvre le nœud local en mode 1. Après un refus, C
  retente l’ouverture seule ; après fermeture il rend le contrôle
  et boucle. Les dix nœuds propres à chaque carte sont présents
  dans sa source et son asset compilé, sans choix ni écriture.
- En plus des dix cibles, les records **7, 9–13, 16, 84, 108, 112,
  114 et 115** référencent F:129 et un C qui lit et efface T0,
  sur chacune des cartes. B:130 peut également créer 7, 9–13,
  16 (G216 et non-G482), 112 (G218), 114 (G220) et 115 (G221).
  B:149 peut créer 108 ; aucun site recensé ne crée 84, qui
  n’a pas de bit de chargement. Aucun autre émetteur de T0 n’a
  été trouvé dans les corps résolus ni dans les nœuds locaux et
  partagés inspectés. Les deux tests G208 et G209 peuvent passer
  dans **une même exécution**, si ces deux flags sont déjà posés :
  24 et 25 peuvent alors voir le même F. Deux C peuvent même
  dépasser leur attente avant le premier effacement et tenter
  chacun une ouverture. Ce scénario illustre pourquoi le signal
  ne désigne pas le propriétaire ; la combinaison de G n’est
  pas présumée atteignable sur le parcours normal.
- Aucun changement de contexte `0x43` ne sélectionne une cible du
  tableau : par exemple les deux sélections de B:149 visent 107
  et 108. `0x42` revient au héros. Le contexte ne change pas le
  propriétaire du programme ; on ne trouve ni réaffectation C/F
  par `0x40` ni remplacement sprite par `0x41`. En revanche
  **28 peut être détruit** par `MapEvents/7/B:136 @1062`, sur la
  branche G215 et G712, sans G714, qui passe par T300 (posé par le
  C:146 de 34 à @3210). C’est une écriture de cycle de vie,
  pas un simple contexte voisin. D’autres programmes peuvent
  occuper la boîte sans toucher les cibles (par exemple B:131
  ouvre `S008` dans le catalogue local de chaque carte). Suivre
  le premier C qui passe l’attente, la pause éventuelle des
  acteurs et l’ordre des ouvertures exige une trace.

### Verdict par tuple

Dans la dernière colonne, **T0** signifie que ni la cohabitation
ni l’ordre avec les autres consommateurs ne sont écartés. Pour
chaque ligne, le site est celui de B:130 sur les deux exports.

| Carte 10 — tuple / nœud | Carte 331 — tuple / nœud | Naissance (`0x2D`) | Obstacle vérifié sur chaque carte |
| --- | --- | --- | --- |
| `10/Entities/24/C:137 F:129` / `M10_S009` | `331/Entities/24/C:137 F:129` / `M331_S009` | @522, G208 | T0, cohabitation possible avec 25. |
| `10/Entities/25/C:138 F:129` / `M10_S010` | `331/Entities/25/C:138 F:129` / `M331_S010` | @530, G209 | T0, cohabitation possible avec 24. |
| `10/Entities/26/C:139 F:129` / `M10_S011` | `331/Entities/26/C:139 F:129` / `M331_S011` | @538, G210 | T0, G210 ne désarme pas les autres naissances. |
| `10/Entities/27/C:140 F:129` / `M10_S012` | `331/Entities/27/C:140 F:129` / `M331_S012` | @546, G211 | T0, G211 ne désarme pas les autres naissances. |
| `10/Entities/28/C:141 F:129` / `M10_S013` | `331/Entities/28/C:141 F:129` / `M331_S013` | @554, G212 | T0 et destruction ciblée par B:136. |
| `10/Entities/29/C:142 F:129` / `M10_S014` | `331/Entities/29/C:142 F:129` / `M331_S014` | @562, G213 | T0, G213 ne désarme pas les autres naissances. |
| `10/Entities/30/C:143 F:129` / `M10_S015` | `331/Entities/30/C:143 F:129` / `M331_S015` | @570, G214 | T0, G214 ne désarme pas les autres naissances. |
| `10/Entities/31/C:144 F:129` / `M10_S016` | `331/Entities/31/C:144 F:129` / `M331_S016` | @578, G215 | T0, G215 autorise aussi une branche de B:136 impliquant d’autres acteurs. |
| `10/Entities/111/C:205 F:129` / `M10_S074` | `331/Entities/111/C:205 F:129` / `M331_S074` | @611, G217 | T0 ; les acteurs déjà nés restent présents, et B peut poursuivre sur 112 sous G218. |
| `10/Entities/113/C:207 F:129` / `M10_S038` | `331/Entities/113/C:207 F:129` / `M331_S038` | @627, G219 | T0 ; B peut poursuivre sur 114/115 sous G220/G221. |

**Limite des traces.** En 10, les arcs versionnés [A10J](../Alundra.Tests/Arcs/HeroJumpArcTests.cs)
(G203), [T-B9 et T-A10v](../Alundra.Tests/Arcs/EntityContactArcTests.cs)
(G216 et G218) épinglent l’ordre et le contrôle des scènes voisines,
pas les C/F du tableau. Le [relevé G215/G712, §4.4](plan-e20-annexe/e20-h3e/critic/check.md)
identifie 31 et l’environnement concurrent, pas une interaction
F:129 suivie de son nœud. Aucune trace relue n’épingle ces C/F en
331. Pour requalifier, tracer séparément les deux cartes : état des
G à l’entrée et après revisite, identité et ordre des acteurs actifs,
contact/F, C qui voient ou effacent T0, boîte refusée/reprise et
fermeture ; inclure l’ordre de destruction de 28 dans la scène
G215/G712. Ni l’équité de la boîte ni l’exclusivité des G ne se
déduisent du graphe statique.

### Prochain lot proposé : dialogue à scrutation temporisée

Quatre paires locales à chargement statique sont directement
exploitables, sans toucher aux cartes dynamiques :

| Tuple | Signal / nœud |
| --- | --- |
| `187/Entities/0/C:129 F:129` | T0 / `M187_S000` |
| `188/Entities/1/C:130 F:130` | T1 / `M188_S003` |
| `188/Entities/2/C:132 F:131` | T3 / `M188_S005` |
| `188/Entities/3/C:131 F:132` | T2 / `M188_S007` |

Le recensement donne 5 et 8 références, sans naissance ni
réaffectation. Pour ces quatre records, le bit de chargement
est posé, le record est activé sur toute la grille, A est vide,
chaque bit est isolé dans les corps et les nœuds sont présents
en source et compilés. Le traducteur donne une écriture et
un retour pour chaque F. Les quatre graphes C partagent
`Wait(1)` puis le test du flag : si absent, retour au délai ;
si présent, effacement puis verrou, orientation, repos du héros
et boîte locale (mode 1) jusqu’à fermeture. Ne pas appliquer
la pause **après** observation de T2.2.21 : comparer au legacy
le tick de scrutation et sa reprise après refus. Conserver
`187/1` en legacy (nœud `M187_S002` non résolu), le F direct
de `187/3` (boîte concurrente possible) et `188/0` (branche
G241, pose G242 après la fermeture). Aucun lot de port commencé.

Validation : vingt tuples rapprochés des deux recensements,
des graphes et des nœuds compilés ; 188 tests synthétiques
ciblés passent (recensement, dispatcher, naissance, réarmement,
contexte et signal). Les **36 couples dynamiques** ont désormais
un verdict : **quatre portés, 32 restent en legacy avec motif**.
Ni l’export, ni le runtime, ni le dispatch n’ont changé.

## T2.2.28 : quatre paires à scrutation temporisée sur 187 et 188

Le port sélectionne uniquement les [quatre tuples de T2.2.27](#prochain-lot-proposé--dialogue-à-scrutation-temporisée) :
**2 références natives sur 5** en 187 et **6 sur 8** en 188. Dans l’export
autorisé, les records sont activés au chargement, sans A local ni
réaffectation, et les quatre nœuds sont présents en Yarn source et compilé.
La CLI a traduit chaque F : une pose du bit temporaire correspondant,
puis retour. Les brouillons ont été supprimés sans publication.

C reproduit `Wait(1)` : le premier appel C arme le délai, le deuxième
suspend au compteur zéro, le troisième lit le signal. Une lecture à vide
ou la fermeture de la boîte réarme le délai dans le même appel C ; la
lecture suivante intervient deux appels C plus tard. Quand le bit est
posé, C l’efface, verrouille, oriente le PNJ, met le héros au repos et
tente l’ouverture locale en mode 1 **dans le même appel**. Si la boîte
est occupée, C reprend à l’ouverture seule au prochain appel C, sans
effacer une nouvelle demande ni rejouer les effets. Le contrôle est
rendu à la fermeture.

Le [différentiel synthétique](../Alundra.Tests/Arcs/TemporaryInteractionSignalTests.cs)
couvre les deux slots de chaque tuple : demande avant le premier C et
après une lecture à vide, appels F intercalés, refus répété, fermeture
avec demande en attente, puis revisite avec un nouvel acteur. Il vérifie
le signal, les forces, le contrôle, l’orientation et l’animation aux
tentatives d’ouverture. `187/1` (nœud `M187_S002` absent), `187/3`
(F direct) et `188/0` (branche G241 et pose G242) restent interprétés,
de même que les octets C/F échangés et les 32 couples dynamiques déjà
écartés. Moteur legacy, sauvegarde, compagnon et export inchangés.

Build solution réussi et 532 tests ciblés passent. La sélection plus
large compte 1 071 réussites et 150 échecs de tests d’intégration qui
cherchent un export adjacent aux binaires ; l’export autorisé n’a été
lu que par les contrôles de recensement, de graphe et de traduction.

**Recette en jeu non exécutée (🧪).** En 187, interagir avec le record 0
(`M187_S000`) ; en 188, avec 1, 2 et 3 (`M188_S003`, `M188_S005`,
`M188_S007`). Pour chacun, vérifier le bon locuteur, l’ouverture unique,
le repos du héros et le retour du contrôle à la fermeture. Sortir de
la carte puis revenir : aucune boîte ne doit s’ouvrir sans nouvelle
interaction. Si une boîte concurrente peut être provoquée (notamment
`187/3`), relever les ticks C éligibles et vérifier que la tentative
reprend après sa fermeture sans rejouer le verrou ni l’orientation.
La contention forcée du harnais ne prouve pas que cette séquence est
atteignable en jeu pour les quatre records.

## T2.2.29 : validation ciblée sur export

Le lot de validation ne change aucun port. La CLI `--census` acceptait
déjà une racine explicite ; les tests de dialogue ci-dessous n’en avaient
pas. Ils partagent maintenant `ALUNDRA_DIALOGUE_TEST_EXPORT`, limité à
leur harnais : une valeur explicite doit être une racine absolue avec
`Maps/world-index.json`, sinon le test affiche le chemin refusé sans
repli. Sans variable, la recherche historique de `alundra-project/Maps`
au-dessus des binaires reste en place.

| Périmètre | Preuve et résultat |
| --- | --- |
| Ports existants, sans export | **422 tests** : `ShipIntroTests`, `Sailor12PilotTests` et `ShipSailorInteractionTests` pour 389, `Map168InteractionTests`, `CloseGatedDialogueTests`, `TemporaryInteractionSignalTests` (dont 187/188), et tests synthétiques du dialogue, du recensement et du traducteur. |
| Parcours legacy de 389 sur export | **4 tests** `DialogueOpcodesProductionTests` : choix du marin 12 quand la garde d’intro est satisfaite, absence d’ouverture sinon, puis ouverture, fermeture et absence de réouverture du dialogue du marin 13. Le harnais et ses chargeurs lisent le compagnon, le `.tileMap`, le catalogue, les dialogues et les avances de police ; les cellules, flags et sons simulés restent en mémoire. Le harnais ne charge pas de monde du jeu, n’attache pas de service de sauvegarde et ne progresse pas dans une transition. Ces cas ne remplacent pas les différentiels natifs. |
| Choix sur export | **2 tests** `DialogueOpcodeDispatchTests.Choice_0x44_First…` : lisent `Dialogues/Etc.dialogue` et jouent OUI et NON avec un runner et un état mémoire. |
| Contrôles statiques sur export | `--census` confirme **44, 2, 5 et 8 références** pour 389, 168, 187 et 188 respectivement, sans diagnostic de scan. Ce n’est pas un replay. |

Build solution réussi ; aucune régression observée dans ce lot.
Les six cas sur export faisaient partie des 150 échecs de recherche
d’export de T2.2.28. Les **144 autres** n’ont pas été relancés :
les trois cas réels `0x3B`/`0x53` concernent la trappe et la transition,
les audits Yarn/locuteurs et les oracles de boîte couvrent le corpus
ou le rendu, et les suites de physique, d’armes, de sons et d’objets
ne sont pas nécessaires pour valider ces ports. Aucune extension de
la résolution de chemin pour ces suites ; leurs accès transversaux
(dont les fixtures de sauvegarde) n’ont pas été audités ici.

Depuis le dépôt, après le build, ne transmettre l’export qu’à ces six tests :

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$checks = 'FullyQualifiedName~DialogueOpcodesProductionTests|FullyQualifiedName~DialogueOpcodeDispatchTests.Choice_0x44_First'
dotnet test .\Alundra.Tests --no-build --filter $checks -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export"
```

La [recette visuelle](#t2228--quatre-paires-à-scrutation-temporisée-sur-187-et-188)
et les recettes des ports précédents restent non exécutées (🧪).
Aucun jeu ni éditeur lancé, aucun export copié, lié ou modifié, aucune
image disque lue.

## T2.2.30 : différentiels natif et legacy sur export

Trois cas réutilisent les fixtures d’acteurs et de flags en mémoire,
mais chargent le vrai compagnon et le dialogue compilé avec
`ALUNDRA_DIALOGUE_TEST_EXPORT`. Chaque exécution recrée le document,
les acteurs et l’état ; le directeur de dialogue utilisé pour la 389
est réinitialisé entre les exécutions. Seule la garde du port change.

| Chemin | Comparaison |
| --- | --- |
| `389/Entities/12/C:140 F:140` | La question `M389_S001` déroule son marqueur temporaire 999 et ouvre les vrais choix ETC. OUI et NON sélectionnent respectivement `M389_S002` et `M389_S003`. Une nouvelle interaction pendant le choix ne relance pas la question. Les observations concordent à chaque étape ; 863 n’est posé qu’après fermeture de la réponse, avec effacement des demandes temporaires et restitution du contrôle. |
| `168/Entities/2/C:131 F:131` | F pose T2 ; une boîte occupée bloque C à l’ouverture. La reprise n’exécute ni l’animation ni l’orientation une deuxième fois. Le nœud compilé `M168_S002` est présenté au faux directeur en mode 1 avant l’effacement de T2 ; le verrou du script est libéré alors que la boîte reste ouverte. Une deuxième interaction fonctionne après fermeture. |

Les traces legacy atteignent et reprennent les corps ciblés ; les
exécutions natives ne tracent aucun opcode et n’installent pas de
bytecode dans l’état C. Le test de 168 vérifie la résolution du nœud
et l’interface d’ouverture, pas le déroulé Yarn de ses pages. Aucun
chargement du jeu, écriture de sauvegarde ou recette visuelle dans
ces différentiels ; la marche du marin reste couverte séparément
par le synthétique.

Build solution réussi : **422 tests sans export, 9 tests sur export**
(les six de T2.2.29 et les trois différentiels), aucune divergence.
Pour reproduire, reprendre la commande de T2.2.29 en ajoutant
`|FullyQualifiedName~DialogueExportDifferentialTests` à `$checks`.
La recette visuelle des ports reste en attente (🧪).

**Prochain lot proposé : 13 interactions F sur 198 et 205.** Le
recensement et les corps des deux cartes confirment un seul graphe
pour ce groupe : orienter vers le héros → ouvrir le nœud local en
mode 1 → retour, sans écriture de flag ni attente de fermeture.
Les 13 propriétaires sont activés au chargement sur toute la grille,
n’ont que F au niveau du record, et leurs programmes sprite sont à
zéro. Les nœuds existent en Yarn source et compilé ; les deux cartes
n’ont ni site dynamique recensé ni diagnostic de scan.

| Carte | Groupe proposé | Nœuds, dans l’ordre des records | Autres références inchangées |
| --- | --- | --- | --- |
| 198 | `Entities/0–5/F:129–134` (6 sur 15) | `M198_S000` à `M198_S005` | 7 B, 2 A |
| 205 | `Entities/0–6/F:129–135` (7 sur 14) | `M205_S005`, `M205_S000` à `M205_S004`, `M205_S006` | 5 B, 2 A |

Ce groupe n’est pas encore porté. Avant un port groupé, comparer
notamment le comportement d’un F sans état persistant lorsque la
boîte refuse l’ouverture : une nouvelle prise F doit recommencer
l’orientation, sans transformer le refus en reprise de C. Les
autres programmes de ces cartes et la recette manuelle restent
distincts.

## T2.2.31 : treize ouvertures locales immédiates sur 198 et 205

Seuls les [treize tuples F de T2.2.30](#t2230--différentiels-natif-et-legacy-sur-export)
sont portés : **6 références natives sur 15 en 198**, **7 sur 14 en 205**.
Le recensement en lecture seule reconfirme les propriétaires, les
octets et l’absence de sites dynamiques ; le graphe `0x27 → 0x0D → 0xFF`
et chaque nœud local ont été vérifiés en Yarn source et compilé.
Les 16 références A/B restent interprétées et le compagnon reste requis.

F oriente le locuteur, puis tente l’ouverture en mode 1 dans le même
appel. En cas de refus, l’orientation a déjà eu lieu mais aucune reprise
n’est planifiée : il faut une nouvelle prise F. Quand la boîte s’ouvre,
seul son propre bit de contrôle est posé ; F ne pose aucun flag,
ne verrouille pas le script et n’attend pas la fermeture. Sans
présentateur, le chemin commun exécute le nœud sans ouvrir de boîte ;
les 13 nœuds de l’export ne portent ni marqueur de flag ni commande.

Le [différentiel](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs)
compare chaque tuple au legacy sur une fixture puis avec le compagnon
et le dialogue exportés via `ALUNDRA_DIALOGUE_TEST_EXPORT`. Il observe
l’orientation avant le locuteur et l’ouverture, le refus, la nouvelle
prise, la préservation du contexte C et l’exécution sans présentateur.
Un marqueur Yarn synthétique distingue cette dernière d’un simple saut
de l’ouverture. Aucun opcode F cible n’est tracé en natif ; autres
cartes, records, octets locaux/globaux et slots restent exclus. Build
réussi : **448 tests sans export et 22 sur export**. Aucun fichier
d’export n’a été modifié. Pour rejouer les 13 cas sur export, reprendre
la commande de T2.2.29 avec le filtre
`FullyQualifiedName~ImmediateLocalDialogueTests.ExportedEntry`.

**Recette en jeu non exécutée (🧪).** Pour chacun des locuteurs de 198
et 205, confirmer l’orientation, le bon dialogue et la fermeture par
le joueur. Si une boîte concurrente peut être provoquée, vérifier
qu’aucun dialogue ne se déclenche après sa fermeture sans une nouvelle
interaction, puis réinteragir pour confirmer l’ouverture. La fixture
force la contention ; elle n’en prouve pas l’accessibilité en jeu.

## T2.2.32 : trente ouvertures locales immédiates sur douze cartes

Sur **483 cartes**, le recensement des références directes `Entities/F`
trouve **104 correspondances sur 46 cartes**. Filtre : octet F local
résolu par sa table, puis corps exact `0x27 → 0x0D (nœud local, mode 1) → 0xFF`.
Ce décompte porte sur les tuples propriétaires, pas sur les offsets
distincts ni les entrées F sans propriétaire connu.

| Classe | Tuples |
| --- | ---: |
| Déjà natifs en 198/205 | 13 |
| Nouveaux admissibles | 64 |
| Parmi les admissibles : portés dans ce lot | 30 |
| Parmi les admissibles : laissés en legacy par la limite du lot | 34 |
| Exclus par les critères de qualification | 27 |

La qualification croise les records de la couche `Entities` (chargement
sur toute la grille, F seul), le lien du préfab dans `AssetInfos.json`,
son proxy et ses programmes sprite, et le nœud dans le Yarn source et
compilé (première page résolue, sans commande, choix ni marqueur de flag
dans la source). Le parcours statique des entrées connues vérifie les
références, les diagnostics et les sites `0x2D`, `0x8A`, `0x8B`, `0x40`
ainsi que `0x41`, cette dernière écriture n'étant pas dans le rapport
`--census`. Aucun site de ces types n'est atteint sur les cartes retenues.
Les C23/E2 voisins de types enregistrés relèvent de `LiftableAi`, pas
de la table de bytecode ; leur relâchement et leur casse ne réassignent
pas F et ne font pas naître d'acteur par record. Les naissances sans
record ne portent pas un identifiant sélectionné par la garde.

Les **27 exclusions** peuvent cumuler les motifs : 21 sur des cartes avec
des sites dynamiques (dont `0x41` de A vers C en 230 et 241), 11 avec des
programmes d'autres sprites non qualifiés, cinq avec un nœud ou une
première page non résolus, trois avec un autre slot du record, un avec
une référence non résolue et un avec le chargement non prouvé. Le F du
record 1 de 249 correspond bien au graphe, mais ce record dépend d'une
naissance dynamique. Hors de ce lot, 219 conserve ses quatre F admissibles
et 273 son F admissible. Aucun `0x40` recensé ne désigne un autre F local
de ce graphe ; le résultat n'est pas une preuve de couverture en jeu.

La [liste des 30 tuples](../ai-agent/tasks/yarn-csharp-gameplay-tasks.md#-t2232--grouper-les-ouvertures-locales-immédiates-f-du-corpus)
ferme toutes les **références de bytecode de carte recensées** sur
203, 204, 208, 209, 216, 218, 222, 223, 244, 250, 264 et 268.
Cette couverture ne porte pas sur les programmes sprite. Seule la
liste de sélection exacte change en production ; les voisins, les
variantes de graphe et le compagnon restent inchangés.

Le build solution réussit : **489 tests sans export** et **52 tests
sur export autorisé en lecture seule**, dont les 43 différentiels F
(30 nouveaux). Le harnais charge les deux exécutions indépendamment
et vérifie aussi le corps exact de chaque F exporté. Il compare
l'orientation avant l'ouverture, le refus sur boîte occupée, l'absence
de reprise spontanée, la nouvelle interaction et l'absence de trace
bytecode native. Les fixtures exercent la préservation de C, les alias
non autorisés et le parcours sans présentateur. Pour rejouer les 43 F,
reprendre le filtre export de T2.2.31 ; pour la sélection synthétique, ajouter
`|FullyQualifiedName~ImmediateLocalDialogueTests` au groupe du filtre
ci-dessous et `&FullyQualifiedName!~ImmediateLocalDialogueTests.ExportedEntry`
aux exclusions.

**Recette en jeu non exécutée (🧪).** Pour les douze cartes, vérifier
en jeu l'accessibilité des locuteurs, leur orientation, le bon dialogue
et sa fermeture. La contention forcée en fixture ne prouve pas qu'on
peut la provoquer en jeu. Aucun fichier de l'export n'a été écrit.

## T2.2.33 : fin des ouvertures locales immédiates F admissibles

Sur les **104 correspondances graphiques**, les **77 admissibles sont
maintenant natives** : 13 en T2.2.31, 30 en T2.2.32 et 34 dans ce lot.
Il ne reste aucun admissible différé et les **27 exclus** restent en
legacy. Les 34 [tuples inscrits au plan](../ai-agent/tasks/yarn-csharp-gameplay-tasks.md#-t2233--fermer-les-ouvertures-locales-immédiates-f-admissibles)
couvrent 18 cartes supplémentaires. Sur ces nouvelles cartes, seule
273 atteint le dispatch natif de toutes ses références de bytecode de
carte recensées (1/1). Cela ne couvre ni les autres familles ni les
programmes sprite.

La requalification sur export a retrouvé pour chaque tuple un record
activé sur toute la grille, F seul, un préfab résolu avec le proxy attendu
et sans programme sprite porté par le locuteur, le corps F exact et la
première page du nœud local dans le Yarn source et compilé. Aucun site
de naissance par record ni de réaffectation `0x40`/`0x41` n'est
accessible depuis les entrées recensées des cartes retenues ; les
programmes sprite voisins qualifiés de T2.2.32 n'ajoutent pas de racine
de bytecode de carte. Il n'y a pas de référence non résolue ni
de diagnostic de scan sur ces cartes.

Build réussi : **523 tests sans export et 116 sur export en lecture
seule**. Le [harnais existant](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs)
compare les 77 tuples portés au legacy sur le corps exact, l'orientation,
le nœud, le refus sur boîte occupée, la nouvelle interaction et l'absence
de trace bytecode native. Les fixtures vérifient aussi la préservation
de C puis l'exécution sans présentateur. Sur export, les 27 cas exclus
et trois variantes voisines (mode 0 en 173, ouverture sans orientation
en 225/262) tracent toujours le F interprété. Le filtre export de
T2.2.31 sélectionne aussi ces contrôles via `ImmediateLocalDialogueTests.ExportedEntry`.
Le moteur, l'export, le format et le compagnon ne changent pas.

**Recette en jeu non exécutée (🧪).** Reprendre la recette de T2.2.32
sur les 18 cartes du lot, notamment l'accès aux locuteurs, le dialogue
et sa fermeture. La contention forcée en fixture ne prouve pas sa
reproduction en jeu.

**Prochain lot proposé, non activé : orientation puis ouverture locale
immédiate en mode 0.** Le recensement trouve 25 correspondances
`0x27 → 0x0D (local, mode 0) → 0xFF`, dont **10 propriétaires
qualifiés sur 7 cartes** en appliquant les mêmes contrôles de record,
préfab, dialogue et sites dynamiques. Le groupe de départ de 171/173
regroupe cinq entrées sans site dynamique ni référence non résolue.
Le mode 0 pose le bit menu plutôt que le bit boîte de message : il
faut le comparer séparément, sans assimiler sa fermeture ou sa
restitution du contrôle au mode 1 ni aux dialogues conditionnels
du navire.

| Carte | Triplets F qualifiés `(record, octet, suffixe du nœud)` | Références de carte recensées |
| --- | --- | ---: |
| 171 | `(0,129,1)`, `(1,130,2)` | 5 |
| 173 | `(0,129,1)`, `(1,130,2)`, `(2,131,3)` | 7 |
| 174 | `(0,129,1)` | 8 |
| 175 | `(0,129,1)` | 3 |
| 228 | `(1,130,2)` | 4 |
| 239 | `(0,129,0)` | 1 |
| 243 | `(2,131,2)` | 6 |

## T2.2.34 : dix ouvertures immédiates F en mode 0

Sur **25 correspondances graphiques**, les **10 admissibles** de
[T2.2.33](#t2233--fin-des-ouvertures-locales-immédiates-f-admissibles)
sont portées telles quelles sur 171, 173, 174, 175, 228, 239 et 243.
Le contrôle en lecture seule reconfirme le record F seul, activé sur
toute la grille, le préfab et son proxy sans programme sprite actif,
le corps exact et la première page du nœud local en Yarn source et
compilé. Les racines de carte recensées sont résolues, sans site de
naissance par record ni réaffectation `0x40`/`0x41` accessibles. Sur 239,
la seule référence de bytecode de carte recensée est désormais native.

F oriente le locuteur puis tente l'ouverture via la même action que
pour les 77 dialogues en mode 1. Le directeur pose **MenuOpen** pour
le mode 0 et **MessageBox** pour le mode 1, seulement à l'ouverture.
Si la boîte est déjà occupée, le locuteur est déjà orienté mais
l'ouverture et le contrôle de la boîte existante restent inchangés.
F n'ajoute pas de continuation : après la fermeture, une nouvelle
interaction est nécessaire. Le scheduler existant suspend les mises
à jour de la carte tant que le menu est ouvert ; le directeur restitue
les bits à la fermeture.

Les **15 non qualifiés** ne sont pas capturés par la nouvelle sélection.
Les motifs ci-dessous peuvent se cumuler. `389/15/F:143` garde
notamment son dispatch préexistant de marin, distinct de ce groupe.

| Motif non levé | Carte et records concernés |
| --- | --- |
| Programmes sprite voisins non qualifiés (11) | 169/1–2, 176/2–3, 177/0, 184/0, 199/1, 213/1, 227/1, 238/0–1 |
| Naissance ou réaffectation non qualifiée sur la carte (8) | 169/1–2, 176/2–3, 178/3, 181/0–1, 389/15 |
| Nœud ou première page non résolus (4) | 181/1, 213/1, 227/1, 238/0 |
| Autre slot du record (1) | 389/15 |

Build réussi : **537 tests sans export et 140 sur export en lecture
seule**. Le [harnais](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs)
rejoue les 87 tuples portés avec le directeur réel pour le cycle de
contrôle et un observateur de l'orientation et de la tentative. Il
compare l'ouverture, le refus sur une boîte de l'autre mode, la
fermeture sans relance, une nouvelle prise F, l'absence de trace
native et la préservation des flags hors dialogue. Les fixtures
exercent la reprise du C indépendant, le parcours sans présentateur
et les alias refusés. Les 15 exclusions de mode 0 tracent leur
bytecode quand seule cette famille est activée. Reprendre le filtre
`FullyQualifiedName~ImmediateLocalDialogueTests.ExportedEntry` pour
les différentiels et les exclusions sur export.

**Recette en jeu non exécutée (🧪).** Vérifier l'accès aux sept cartes,
la bonne orientation, la pause du monde pendant la boîte en mode 0 et
sa reprise à la fermeture. Aucun moteur, format, compagnon, export
ou sauvegarde n'a changé.

**Prochain groupe proposé, non activé : ouverture locale immédiate
en mode 1, sans orientation.** Sur 12 correspondances `0x0D (local,
mode 1) → 0xFF`, trois passent les mêmes contrôles de propriétaire,
préfab, dialogue et sites : `202/Entities/4/F:131 → M202_S004`,
`225/Entities/1/F:130 → M225_S001` et `262/Entities/2/F:131 → M262_S002`.
Ce groupe fermerait les deux références de carte connues de 225.
Le différentiel devra notamment vérifier que la direction est
préservée même en cas de boîte occupée, sans réutiliser l'orientation
des ports de ce lot.

## T2.2.35 : trois ouvertures locales immédiates F sans orientation

Sur **12 correspondances graphiques**, les **3 admissibles** de
[T2.2.34](#t2234--dix-ouvertures-immédiates-f-en-mode-0) sont portées :
`202/Entities/4/F:131 → M202_S004`, `225/Entities/1/F:130 → M225_S001`
et `262/Entities/2/F:131 → M262_S002`. Le contrôle en lecture seule
reconfirme le record F seul, activé sur toute la grille, le préfab
et son proxy sans programme sprite actif, le corps strict
`0x0D (local, mode 1) → 0xFF` et la première page en Yarn source et
compilé. Les racines de carte recensées sont résolues, sans site de
naissance par record ni réaffectation `0x40`/`0x41` accessible.

La direction ne change pas, y compris au moment de préparer le
locuteur. Le directeur ne pose **MessageBox** qu'à l'ouverture
acceptée. Un refus à la première instruction conserve le marqueur
d'attente partagé, contrairement au F orienté qui le consomme déjà
en avançant après l'orientation. Une ouverture acceptée, y compris
le parcours sans présentateur, consomme ce marqueur sans poser de
continuation : il faut une nouvelle prise F après un refus.

**225 est à 2/2** des références de bytecode de carte recensées :
le record 0 (`F:129`) reste orienté et le record 1 (`F:130`) ne l'est
pas. Le compagnon reste nécessaire au bootstrap. Les **neuf exclusions**
restent interprétées : `202/2`, `210/1`, `224/1`, `235/1` et `246/1`
ont un autre slot de record ; `84/47`, `411/47`, `422/1` et `423/27`
n'ont pas de naissance au chargement prouvée et leurs cartes ont des
sites dynamiques et des programmes sprite voisins non qualifiés.
En particulier, `202/2` partage `F:131` avec le record 4 porté : le
numéro d'entrée seul ne suffit pas à sélectionner le natif.

Build réussi : **543 tests sans export et 150 sur export en lecture
seule**. Le [harnais](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs)
rejoue chaque tuple en natif et legacy avec le directeur réel :
direction préservée avec le héros des deux côtés, `MessageBox` seul,
refus sans ouverture ni nouvelle trace native, puis nouvelle prise
et ouverture. Les fixtures vérifient le marqueur avant et après
l'instruction, les flags inchangés hors dialogue et les alias ; sur
export, les neuf exclus exécutent leur bytecode. Les différentiels
de modes 0 et 1 orientés restent dans la même sélection.

**Recette en jeu non exécutée (🧪).** Vérifier l'accès aux trois
locuteurs et la fermeture du dialogue par le joueur, notamment les
deux comportements distincts sur 225. Aucun moteur, format,
compagnon, export ou sauvegarde n'a changé.

**Prochain groupe proposé, non activé : ouverture partagée immédiate
en mode 0 sans orientation.** Le graphe `0x0D (partagé, mode 0) → 0xFF`
compte 56 références F locales directes. Neuf propriétaires sur neuf
cartes passent les contrôles de chargement, de préfab, de corps, de
sites dynamiques et de nœud partagé `Shared_S009` dans `Shared.yarn`
et `Shared.dialogue`. Les autres programmes sprite rencontrés sur
ces cartes appartiennent au livre de sauvegarde (type 237), dont
le dispatch C/F n'installe pas de programme de carte et ne fait pas
naître de record ; son dialogue ETC et son contrôle restent distincts.
Les 47 autres correspondances ne sont pas proposées. Le différentiel
futur devra observer la résolution de l'asset partagé, la direction
inchangée et le bit menu, sans déclencher le parcours de sauvegarde.

| Carte | Record / F | Références de bytecode de carte recensées |
| --- | --- | ---: |
| 170 | `0/F:133` | 3 |
| 177 | `2/F:130` | 2 |
| 184 | `2/F:130` | 2 |
| 187 | `3/F:131` | 5 |
| 194 | `4/F:132` | 7 |
| 206 | `3/F:131` | 4 |
| 213 | `3/F:131` | 5 |
| 227 | `3/F:131` | 6 |
| 238 | `3/F:131` | 3 |

## T2.2.36 : neuf ouvertures F immédiates vers le nœud partagé

Sur **56 correspondances graphiques**, les **9 admissibles du tableau
précédent sont natives** ; les **47 autres restent interprétées**. Le
recensement en lecture seule croise les F locaux de `Entities` avec leur
corps exact `0x0D (partagé, mode 0) → 0xFF`, puis vérifie, pour le lot, les
records F seuls, activés au chargement sur toute la grille, le préfab
`EntityScriptProxy` sans programme sprite actif et la première page de
`Shared_S009` dans `Shared.yarn` et `Shared.dialogue`. Toutes les racines
recensées des neuf cartes sont résolues ; le parcours des instructions
depuis ces racines ne trouve aucun `0x40`, `0x41`, `0x2D`, `0x8A` ni `0x8B`.
Les dépendances sprite restent les objets portables déjà qualifiés et le
livre de sauvegarde (type 237). Ses entrées sprite C/F et le dialogue ETC
ne passent pas par ce sélecteur. Sur 194, les slots C:130 et F:130 du
record 1 restent legacy ; `M194_S002` est toujours absent du Yarn source
et compilé. Ce record ne fait pas partie des 56 correspondances.

Le bit local du **programme F** ne détermine pas l'asset Yarn : c'est
le bit de **l'opérande de dialogue**, ici partagé, qui est transmis à
la résolution existante. Pas de rotation ; le directeur pose `MenuOpen`
et non `MessageBox`. Si une boîte est déjà ouverte, la tentative ne change
ni son contrôle ni le marqueur d'attente et n'installe aucune continuation.
Il faut une nouvelle prise F après fermeture. Une ouverture acceptée ou
l'exécution sans présentateur consomme le marqueur, sans poser de bit de
boîte dans ce dernier cas.

Parmi les 47 exclus, 41 ont au moins un site dynamique signalé par le
recensement, 30 une dépendance sprite voisine non qualifiée et 8 un autre
slot de record ; ces catégories se recoupent. Le
[harnais](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs) compare
les neuf entrées en natif et legacy sur fixture et export et vérifie que
les 47 exclus commencent encore par leur instruction F interprétée.
Il contrôle l'identité de l'asset partagé, la direction, les bits réels
du directeur, le refus, la nouvelle interaction et l'exécution sans
présentateur. Build réussi, **572 tests sans export** (dont le dispatch du
livre) et **206 tests sur export en lecture seule**.

**Recette en jeu non exécutée (🧪).** Sur les neuf cartes, vérifier le
locuteur et la fenêtre de `Shared_S009`, sa fermeture et la reprise du
contrôle, puis une nouvelle interaction, y compris à côté du livre.
Vérifier que le livre ouvre toujours son propre dialogue ETC, sans
effectuer de sauvegarde. Moteur, sauvegarde, formats, compagnon et export
inchangés.

**Prochain groupe mesuré, non activé : quatre F immédiats avec
initialisation A.** Parmi les huit exclusions à slots multiples, quatre
ont un A local qui fixe l'animation 2 puis termine, et un F vers
`Shared_S002` en mode 0 sans orientation : `267/Entities/2`
(`A:129`, `F:130`), `276/Entities/3` (`A:129`, `F:131`),
`283/Entities/2` (`A:129`, `F:130`) et `294/Entities/1` (`A:130`,
`F:130`). Leurs racines sont résolues et le parcours ne trouve aucun des
cinq opcodes dynamiques ci-dessus. Rendement proposé : **quatre F sur
quatre cartes**, en laissant les quatre A interprétés. Comparer
l'initialisation au chargement puis F et une revisite avant de valider
ce lot. Aucun de ces tuples n'est activé ici.

## T2.2.37 : quatre F partagés avec initialisation A interprétée

Le relevé des `Entities` reconfirme **56 F locaux** dont le corps ouvre
immédiatement un nœud partagé en mode 0 sans orientation. Le lot fait passer
la couverture de **9 à 13 natifs sur 56** ; les **43 autres restent legacy**.
Le sélecteur n'ajoute que les quatre F du tableau ; chaque A reste
interprété et fixe l'animation 2 au chargement.

| Carte | Record `Entities` | A (legacy) | F (natif) |
| --- | ---: | --- | --- |
| 267 | 2 | `A:129` | `F:130` |
| 276 | 3 | `A:129` | `F:131` |
| 283 | 2 | `A:129` | `F:130` |
| 294 | 1 | `A:130` | `F:130` |

Sur l'export en lecture seule, les quatre propriétaires sont activés au
chargement sur toute la grille, portent exactement A et F, et leur
préfab `EntityScriptProxy` n'a pas de programme sprite actif. Leurs
voisins avec programmes sprite sont les objets portables et le livre
déjà qualifiés. Les A ont le corps `SetAnim(2) → fin` et les F
`Dialog(Shared_S002, mode 0) → fin`. La première page de `Shared_S002`
est présente en Yarn source et compilé. Toutes les racines recensées
des quatre cartes sont résolues et le parcours ne trouve aucun site
accessible `0x40`, `0x41`, `0x2D`, `0x8A` ni `0x8B`.

Le [différentiel](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs)
fait passer chaque acteur de `Loaded` à `Normal` par le vrai slot A :
trace de deux instructions, animation 2, aucune ouverture. Il compare
ensuite le refus sans continuation, la nouvelle prise F, l'asset partagé,
la direction et l'animation inchangées, et `MenuOpen` distinct de
`MessageBox`. Il recrée l'acteur et le runner en gardant l'état de jeu
du harnais, avec le premier menu encore ouvert : l'installation de la
carte le ferme, puis A et F sont rejoués. En 294, A et F partagent le
même octet brut : seule la trace de F disparaît en natif. Les neuf
entrées précédentes sont toujours comparées au legacy ; les tests
vérifient la non-capture des 43 exclus et des voisins.

Build réussi, **610 tests sans export** et **206 sur export en lecture
seule**. Le filtre synthétique écarte le cas 445 hors lot, qui exige
un export adjacent et n'utilise pas le résolveur configuré.

**Recette en jeu non exécutée (🧪).** Sur les quatre cartes, vérifier
l'animation au chargement puis à la revisite, le locuteur sans rotation,
l'ouverture/fermeture de `Shared_S002` et la reprise du contrôle.
Le moteur, l'export, le compagnon et la sauvegarde restent inchangés.

**Prochain groupe mesuré, non activé : quatre F locaux en mode 1
avec initialisation A.** Parmi les neuf exclus de T2.2.35, les records
`210/Entities/1`, `224/Entities/1`, `235/Entities/1` et `246/Entities/1`
partagent `A:130` (animation 13, puis fin) et `F:130` (ouverture locale
de `M{carte}_S004` en mode 1, sans orientation, puis fin). Les
propriétaires au chargement, les préfab sans programme sprite actif,
la première page source/compilée et l'absence de sites dynamiques
accessibles sont confirmés. Rendement proposé : **quatre F sur quatre
cartes**, avec A conservé en legacy. Ne pas inclure `202/Entities/2`,
dont le A a un autre graphe.

## T2.2.38 : quatre F locaux avec initialisation A interprétée

Le relevé des `Entities` reconfirme **12 F locaux** qui ouvrent
immédiatement un nœud de carte en mode 1 sans orientation. Le lot fait
passer la couverture de **3 à 7 natifs sur 12**. Les nouveaux tuples
sont `210/Entities/1/F:130`, `224/Entities/1/F:130`,
`235/Entities/1/F:130` et `246/Entities/1/F:130`. Chacun ouvre
`M{carte}_S004` ; l'autre slot, `A:130`, fixe l'animation 13 puis
termine toujours en legacy malgré le même octet brut.

Sur l'export en lecture seule, les quatre propriétaires sont activés au
chargement sur toute la grille, portent exactement A et F, et leur
préfab `EntityScriptProxy` n'a pas de programme sprite actif. Les
programmes sprite voisins sont ceux des objets portables déjà qualifiés.
Les corps de A et F et la première page de chaque nœud source et compilé
concordent. Les racines recensées sont résolues ; aucune ne mène à
`0x40`, `0x41`, `0x2D`, `0x8A` ni `0x8B`.

Les **cinq exclus restent legacy** : `202/Entities/2/F:131` partage
son entrée F avec le record 4 déjà natif, mais son A a un autre graphe ;
`84/47`, `411/47`, `422/1` et `423/27` gardent les exclusions de
T2.2.35 (naissance non prouvée et dépendances dynamiques et sprite).
Le [harnais](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs)
rejoue A puis F dans les deux modes de dispatch et recrée l'acteur et le
runner avec le même état de jeu pour la revisite, alors qu'une boîte
est encore ouverte. Il vérifie la trace A, l'animation 13, la direction
inchangée, `MessageBox` distinct de `MenuOpen`, le refus sans
continuation et l'ouverture après une nouvelle prise. Les cinq exclus
et les voisins restent couverts. Build réussi, **614 tests sans
export** et **206 tests sur export en lecture seule**.

**Recette en jeu non exécutée (🧪).** Vérifier l'animation 13 au
chargement et à la revisite des quatre cartes, la fenêtre du bon
locuteur sans rotation, sa fermeture et la reprise du contrôle.
Le moteur, l'export, le compagnon et la sauvegarde restent inchangés.

**Prochain lot mesuré, non activé : un F sur une carte.**
`202/Entities/2/F:131` est le seul des cinq exclus dont le propriétaire
au chargement, le préfab, le nœud `M202_S004` et les racines sans site
dynamique ont été reconfirmés. Son `A:129` relève sa propre position
de quatre unités, fixe l'animation 13 et désactive la gravité avant de
terminer. Le lot suivant doit garder ce A interprété et comparer ces
trois effets au chargement et à la revisite avant F, avec les records
2 et 4 côte à côte pour vérifier la résolution du locuteur, sans
confondre l'identité du record et l'entrée F partagée.

Dans la famille partagée, les deux candidats `199/4/F:131` et
`231/4/F:132` restent non qualifiés. Le recensement ne trouve pas de
site de naissance ou de réaffectation dynamique sur ces cartes, mais
les records voisins `199/2` et `231/3` ont des A/C/F de carte qui
priment sur les handlers des pickups. Avant un port, il faut rejouer
ces slots legacy et prouver le cycle de vie du voisin et la remise
du contrôle au joueur : leurs F posent un flag, verrouillent le héros,
changent son animation et détruisent le voisin lui-même.

## T2.2.39 : F du record 2 de la carte 202

Seul `202/Entities/2/F:131` est ajouté au sélecteur. Le relevé
reconfirme **12 F locaux** qui ouvrent immédiatement une boîte en
mode 1 sans orientation : **8 sont natifs contre 7 auparavant**.
`84/Entities/47/F:175`, `411/Entities/47/F:175`,
`422/Entities/1/F:129` et `423/Entities/27/F:155` restent legacy
faute de preuve de naissance et de maîtrise des dépendances sur
leurs cartes.

Sur l'export en lecture seule, les records 2 et 4 sont activés au
chargement sur toute la grille, sans programme sprite actif dans
leur préfab. Les deux `F:131` pointent sur le même corps :
`Dialog(M202_S004, mode 1) → fin`. Le nœud et sa première page
concordent en Yarn source et compilé. Les onze racines de la carte
sont résolues ; aucune ne mène à `0x40`, `0x41`, `0x2D`, `0x8A`
ni `0x8B`. Le `A:129` propre au record 2 reste interprété : le
sélecteur de position cible le locuteur lui-même, l'élève de quatre
unités, fixe l'animation 13, désactive la gravité puis termine.

Le [différentiel](../Alundra.Tests/Arcs/ImmediateLocalDialogueTests.cs)
instancie côte à côte les deux records du tilemap dans le harnais.
Il vérifie l'état après chaque instruction de A au chargement et à
la revisite, sans effet sur le record 4. Chaque record est choisi à
son tour ; le harnais exige l'identité exacte du locuteur lors de
la préparation de la boîte, même quand les deux F partagent leur
octet, leur offset et leur nœud. Le refus conserve le marqueur
d'attente et n'installe aucune continuation ; une nouvelle prise ouvre
avec `MessageBox`, pas `MenuOpen`, sans rotation. Les deux parcours ont
été éprouvés avant l'activation, puis après : F devient natif sur le
record 2, reste natif sur le 4. Build réussi, **615 tests sans export**
et **207 sur export en lecture seule**.

**Recette en jeu non exécutée (🧪).** Vérifier au chargement et à la
revisite la hauteur et l'animation du record 2 sur la carte 202.
Interagir avec chacun des deux locuteurs et vérifier l'ancrage de
la boîte, la direction et la reprise du contrôle après fermeture.
Le moteur, l'export, le compagnon et la sauvegarde restent inchangés.

**Suite proposée : qualification seule, sans activation.** Aucun
autre lot n'est directement qualifié parmi les exclusions revues.
Mesurer les deux voisins `199/Entities/2` (A/C/F:230) et
`231/Entities/3` (A/C/F:131) avant d'envisager les deux F partagés
`199/Entities/4/F:131` et `231/Entities/4/F:132`. Les six entrées
de carte priment sur les handlers des pickups et leurs graphes
ne sont pas interchangeables. Le différentiel à construire doit :

- rejouer A puis les cycles C avant interaction, avec les branches
  de flags, la naissance ou la destruction du voisin, ses
  déplacements, ses attentes et le contrôle de l'absence de capture
  des deux locuteurs F voisins ;
- suivre chaque signal de F jusqu'au B qui l'attend
  (`199/MapEvents/2/B:131` et `231/MapEvents/3/B:132`) : flag
  temporaire, verrou et animation du héros, destruction du seul
  voisin, reprise du B et déverrouillage ; vérifier les cibles et
  l'ordre, y compris au retour sur la carte ;
- tester les futurs locuteurs F voisins avec et sans cette séquence
  et mesurer l'ouverture/refus, le contrôle et l'absence de reprise
  parasite. Aucune entrée ne doit être activée dans ce bilan.

## T2.2.40 : qualification des voisins et relais de 199 et 231

**Aucun port.** Les deux menus partagés restent **non qualifiés pour
activation**. L'export autorisé, lu sans modification, reconfirme les
propriétaires au chargement, les préfab, les corps A/C/F et B et la
première page du nœud partagé `Shared_S009`. Les 12 références de
199 et les 13 de 231 sont résolues ; le parcours depuis ces racines ne
trouve aucun des sites de naissance ou de réaffectation `0x2D`,
`0x40`, `0x41`, `0x8A` ou `0x8B`. Cette absence ne prouve pas l'ordre
des producteurs de flags ni la possibilité d'atteindre les acteurs.

| Carte | Voisin interprété | Relais interprété | Locuteur exclu |
| --- | --- | --- | --- |
| 199 | `Entities/2/A,C,F:230` | `MapEvents/2/B:131` | `Entities/4/F:131` |
| 231 | `Entities/3/A,C,F:131` | `MapEvents/3/B:132` | `Entities/4/F:132` |

Le [harnais](../Alundra.Tests/Arcs/SharedMenuNeighborQualificationTests.cs)
instancie les records depuis le tilemap, utilise le vrai interpréteur,
le directeur Yarn, les tables d'objets de l'export et
`WorldProxy.RunMapEventsPass`. Il cadence boîte → B → retrait du
voisin marqué → A/C/F, sans charger la scène complète.

- **A/C.** Les huit combinaisons de flag de chargement et de possession
  distinguent le placement de la destruction. En 199, A teste le flag
  avant la possession de l'objet 9 ; en 231, la possession de l'objet 5
  suffit à détruire le voisin, avec un yield plutôt qu'une fin immédiate.
  Les C attendent réellement leurs flags et repartent sur les cycles
  alimentés par le harnais : aller/maintien/retour en 231, retour en
  199. Les déplacements prennent le record 0 comme référence ; ils
  ne déplacent ni ce record ni le locuteur 4.
- **F/B.** Le relais attend encore au début du tick de F. F pose
  uniquement le signal temporaire, verrouille le héros, fixe son
  animation à 0 et marque seulement le voisin pour destruction.
  B ouvre sa boîte en mode 1 32 ticks après F en 199 (attente
  incluse), au tick suivant en 231. Le directeur traite la fermeture
  scriptée, l'interpréteur accorde une fois l'objet puis libère le
  contrôle, sans réouverture. À la revisite, le signal temporaire et
  l'état B sont réinitialisés, l'objet est conservé et A élimine le
  voisin déjà acquis dans l'état exercé.
- **Candidat.** L'ouverture, la direction et le seul bit `MenuOpen`
  concordent avant et après le relais et à la revisite. Pendant la
  boîte réelle de B, une prise F injectée au niveau du harnais est
  refusée sans continuation ; l'interaction suivante doit être une
  nouvelle prise. Les traces restent legacy, sans capture ni ouverture
  parasite.

Build réussi, **615 tests sans export** et **217 tests sur export en
lecture seule**, dont les dix nouveaux essais. **Jeu réel non
exécuté (🧪)** : ni collisions, ni sélection du héros dans le monde
complet, ni audio, ni les autres producteurs de flags ne sont validés
par ces essais. Le relais suit la branche actuelle `0xBA` (CD non
occupé) et le harnais ne mesure pas la durée de rendu de la boîte.
En particulier, l'entrée F refusée est injectée après
la sélection d'interaction ; ce n'est pas une preuve qu'elle soit
proposable lorsque le héros est verrouillé.

**Suite : qualification intégrée seulement.** Rejouer les producteurs
de `0x83E9`/`0x83EA`/`0x83EB` en cadence complète avec le record 0
et leurs B de carte : `199/MapEvents/1/B` et `199/Entities/0/C`,
`231/MapEvents/2/B` et `231/Entities/0/C`. Prouver l'ordre réel des
écritures/effacements et des passes C, la position accessible des deux
locuteurs et la sélection du candidat avant et après le relais, puis
à la revisite. Tant que les flags sont pilotés et la prise injectée
dans le harnais, ne proposer aucun des deux ports.

## T2.2.41 : producteurs et sélection du héros en 199 et 231

**Qualification seulement, aucun port.** Les mêmes 12 racines en 199
et 13 en 231 sont résolues dans l'export lu sans modification. Le
parcours ne trouve pas de site de naissance ou de réaffectation
`0x2D`, `0x40`, `0x41`, `0x8A` ou `0x8B`. Les records 0, voisin et 4
ont leurs préfab et en-têtes exportés. Les deux F vers `Shared_S009`
restent interprétés ; le bilan des ouvertures partagées est inchangé.

| Carte | Producteurs et consommateurs rejoués dans la cadence du monde |
|---|---|
| 199 | `MapEvents/1/B:130` pose `0x83EA`. `Entities/0/C:129` pose puis efface `0x83EB`, efface `0x83EA` et pose `0x0021`. Le voisin `Entities/2/C:230` consomme `0x83EB` dans le même tick que sa pose, se déplace relativement au record 0 et termine son retour. B ne rend le contrôle qu'après l'effacement de `0x83EA`. |
| 231 | `MapEvents/2/B:131` pose successivement `0x83E8`, `0x83E9`, `0x83EA`, `0x83EB`. `Entities/0/C:129` efface `0x83E8` et `0x83EA` ; le voisin `Entities/3/C:131` efface `0x83E9` et `0x83EB` après les mouvements correspondants. Le premier placement du voisin suit la pose de `0x83E9` dans le même tick. B pose `0x0102` avant la restitution du contrôle. |

Les [deux replays intégrés](../Alundra.Tests/Arcs/SharedMenuNeighborQualificationTests.cs)
utilisent `ArcRun` avec la vraie scène de carte, les préfab exportés,
le contrôleur physique, le pad du harnais, Yarn et `WorldProxy.Update`.
Les arrivées passent le filtre de naissance en zone. Le harnais place
le héros dans les zones successives que les B testent, puis laisse
la physique et les animations faire avancer les scripts ; il ne
pose ni n'efface les flags de mouvement. Les traces vérifient les
écritures, leur effet immédiat, B avant C, les attentes avant le
mouvement et les changements de position du record 0 et du voisin,
sans déplacement du locuteur 4.

Le héros marche depuis le sud jusqu'à un blocage réellement attribué
au record 4 ; Carré passe par le sélecteur et exécute son F legacy,
en mode `MenuOpen` sans rotation, avant le scénario puis après le
relais. La même chaîne prend le voisin ; son F le marque seul pour
destruction et B ouvre la boîte `MessageBox` à F+32 en 199 et F+1
en 231. Sous le verrou puis pendant la boîte, les tentatives de
marche et d'interaction vers le locuteur ne prennent pas de F ;
après fermeture, attribution de l'objet et déverrouillage, il faut
un nouveau contact et une nouvelle pression. Aucune prise F n'est
injectée dans ces replays. Le refus par le directeur sur un F déjà
pris reste la preuve distincte du harnais isolé de T2.2.40.

À la revisite, `ArcRun` reconstruit la carte en reportant le flag
persistant, l'objet et le signal temporaire obtenus au premier
passage, sans sauvegarde. L'entrée réelle efface le signal ; les
B/C producteurs restent sur les branches post-scénario et ne
réécrivent pas les portes. A élimine le voisin acquis et le contact
depuis le sud retrouve le même menu du record 4.

Build solution réussi, **623 tests ciblés sans export** et **219 sur
export autorisé en lecture seule** (dont les deux replays). Ajouter
`FullyQualifiedName~SharedMenuNeighborQualificationTests` au filtre
sur export avec `ALUNDRA_DIALOGUE_TEST_EXPORT`. **Recette en jeu non
exécutée (🧪)** : le chemin continu depuis une arrivée de joueur, les
autres approches, la cadence visuelle du dialogue et l'audio ne
sont pas démontrés ; le harnais place le héros aux étapes de la
route avant de mesurer les déplacements et contacts.

**Suite proposée, sans activation :** limiter l'éventuel
différentiel natif/legacy à `199/Entities/4/F:131` et
`231/Entities/4/F:132` avec ce scénario intact. Comparer les contacts
et prises avant/après relais et à la revisite, le verrou sans prise,
le refus isolé de T2.2.40 et la nouvelle interaction. Laisser
les A/C, voisins et B interprétés ; la recette en jeu reste à faire.

## T2.2.42 : différentiel natif/legacy des deux `Shared_S009`

**Différentiel concluant ; aucun port livré.** L'export autorisé
reconfirme `199/Entities/4/F:131` et `231/Entities/4/F:132` :
`0x0D` vers `Shared_S009`, mode 0, puis fin sans rotation. Le
seul écart attendu des traces est la disparition des instructions du
F cible lors de sa prise native. A/C, les B producteurs, le F du
voisin et le B du relais restent interprétés.

- **Monde complet en harnais :** le contact physique et Carré prennent
  le record 4 avant et après le relais et à la revisite, sans
  redirection de l'entité logique. Chaque prise ouvre la même
  première page, sans changer l'orientation, pose `MenuOpen` plutôt
  que `MessageBox` et rend le contrôle à la fermeture du présentateur.
  Pendant le verrou de ramassage puis la boîte du relais, aucun F
  n'est pris : la vérification porte aussi sur le slot exécuté par
  l'acteur, car un appel natif refusé ne laisserait pas de trace.
- **Refus isolé :** le harnais injecte une prise F dans une boîte
  occupée. L'essai entre dans le bon F, préserve le marqueur d'attente
  et ne change ni l'ouverture, ni le contrôle, ni la direction.
  Après fermeture, il n'y a pas de reprise spontanée ; une nouvelle
  interaction ouvre le menu. Cette injection vérifie le refus du
  directeur, pas une prise possible sous verrou.
- **Comparaison :** les 12 cas ciblés passent dans chaque build. Les
  quatre empreintes des visites (199/231, premier passage/revisite)
  sont identiques. Chacune couvre toute la trace ordonnée avec les
  numéros de ticks, sauf les instructions F des prises cibles déjà
  vérifiées séparément, ainsi que les ticks des prises, le nombre
  d'appels de scripts et la première page. Cela ne compare pas
  chaque champ interne du scratch.

Cet essai de qualification utilisait un build témoin et un build avec
les deux tuples insérés temporairement. Les tuples ont été retirés
avant le commit. Sans eux, les attentes natives échouaient sur les deux
cartes, comme prévu. Le build après retrait, **623 tests sans export**
et **219 sur export** sont passés. La procédure à deux builds est
remplacée par le test apparié ci-dessous à partir de T2.2.43.

## T2.2.43 : deux F natifs pour les locuteurs de 199 et 231

Seuls `199/Entities/4/F:131` et `231/Entities/4/F:132` rejoignent le
sélecteur de `Shared_S009` en mode 0 sans rotation. Le relevé du corpus,
en lecture seule, confirme **15 natifs sur 56** et **41 exclus**. Les
41 tuples exclus correspondent exactement aux régressions sur export :
chacun commence toujours son F par l'ouverture interprétée. Les
A/C/F des voisins, les B producteurs et les B de relais de 199/231
gardent leurs traces legacy. Aucun autre slot n'est porté.

Le [différentiel permanent](../Alundra.Tests/Arcs/SharedMenuNeighborQualificationTests.cs)
crée deux mondes par scénario : le premier conserve le vrai dispatch
par défaut, le second désactive la seule famille des dialogues immédiats
via la propriété interne existante (`ImmediateLocalDialoguesEnabled`).
Le test règle cette propriété init-only par réflexion uniquement sur
le runner legacy, avant son premier tick. Le harnais isolé la règle à
la construction. Aucun crochet de production, variable d'attente,
patch du sélecteur ou second build n'est nécessaire.

Les deux parcours vérifient le contact réel et la sélection du record 4
avant/après relais et à la revisite, la non-prise sous verrou, la première
page, la direction inchangée et la restitution du contrôle. Le refus
isolé conserve le marqueur sans reprise ; il faut une nouvelle
interaction. `MenuOpen` reste distinct du `MessageBox` du relais.
Le test compare directement les traces ordonnées, les ticks, la page
et le nombre d'appels de scripts. Seules les instructions des F cibles
disparaissent dans le dispatch natif ; les absences de trace sont
contrôlées avant la comparaison.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~SharedMenuNeighborQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests.ExportedEntry|FullyQualifiedName~DialogueExportDifferentialTests|FullyQualifiedName~DialogueOpcodesProductionTests|FullyQualifiedName~DialogueOpcodeDispatchTests.Choice_0x44_First'
```

Build réussi, **623 tests ciblés sans export** et **217 sur export en
lecture seule**. **Recette en jeu non exécutée (🧪)** : le harnais
repositionne le héros entre les étapes ; le trajet continu, le rendu et
l'audio restent hors preuve. Moteur, compagnon, sauvegarde et export
inchangés.

**Suite mesurée : qualification des naissances en 220 et 242, sans
port.** Les 41 exclus ont tous au moins un site dynamique accessible
depuis les racines du recensement. Deux candidats F seuls de
`Shared_S009` ont exactement un tel site chacun et aucune racine non
résolue :

| F à qualifier | Racines | Site `0x2D` et record engendré |
|---|---:|---|
| `220/Entities/5/F:133` | 9 | `MapEvents/1/B:130` à `+4`, record 3 (`F:132`) |
| `242/Entities/4/F:131` | 5 | `MapEvents/0/B:129` à `+38`, record 2 (aucun script de carte recensé) |

Le record engendré n'est pas le locuteur dans les deux cas, mais cette
séparation statique ne prouve ni son cycle de vie, ni ses effets sur le
contact. Rejouer le B et la naissance avec le vrai moteur, qualifier
les dépendances sprite du nouveau venu, puis vérifier par contact le
bon propriétaire avant/après la naissance et à la revisite. Les deux
F restent legacy tant que cette preuve manque.

## T2.2.44 : naissances voisines en 220 et 242, sans activation

Sur l'export autorisé en lecture seule, toutes les racines ci-dessous sont
résolues, sans erreur de parcours. `:n` désigne l'octet du record, pas le
PC dans `Codes`. Chaque carte n'a qu'un site dynamique accessible depuis
ces racines.

| Carte | Racines vérifiées | Unique site dynamique |
|---|---|---|
| 220 | `MapEvents/0..2/B:129..131`, `Entities/0/C:129`, `Entities/0..3/F:129..132`, `Entities/5/F:133` (9) | `MapEvents/1/B:130` à `+4` (PC 76), `0x2D` crée le record 3 |
| 242 | `MapEvents/0..1/B:129..130`, `Entities/0..1/F:129..130`, `Entities/4/F:131` (5) | `MapEvents/0/B:129` à `+38` (PC 62), `0x2D` crée le record 2 |

Les deux locuteurs sont du type sprite 227. Leurs F sont toujours
interprétés : ouverture de `Shared_S009` en mode 0, fin, sans rotation.
Le [harnais](../Alundra.Tests/Arcs/SharedMenuSpawnQualificationTests.cs)
charge les scènes, prefabs, cellules et tilesets exportés. Il repositionne
le héros au départ de chaque segment, puis laisse la vraie physique et
le pad produire le contact et le sélecteur choisir le locuteur. À chaque
naissance, le `0x2D` réel inscrit un seul nouveau proxy dans le tick de B ;
les tests vérifient son origine, ses slots et sa présence dans les
collidables. La fermeture par notification du présentateur ne teste pas
le rendu.

**220 — le contact automatique et son relais sont rejoués.** Dans le
rectangle B (X 24–43, Y 7–30 en tuiles), `B:130` attend le persistant
`0x0037` à `+1`. Sans ce flag, le héros traverse l'emplacement vide du
record 3 sans son F. Le seul écrivain `0x05` retrouvé depuis les racines
du corpus est `221/Entities/2/C:129 +264` ; le harnais reçoit `0x0037` en
entrée du scénario positif et ne rejoue pas le producteur de 221.

- Le record 3 n'est pas chargé à l'entrée. Son prefab (type 25, bloc
  transparent, boîte 24 × 16 × 32) apparaît à `(960,152,32)` pixels
  logiques. Il est collidable, sans bouton requis ni programme sprite ;
  son seul slot de carte est `F:132`. Avant et après cette apparition,
  le contact sud suivi de Carré sélectionne bien le **record 5** :
  même page, `MenuOpen` plutôt que `MessageBox`, direction inchangée,
  contrôle restitué à la fermeture.
- Une approche ouest du **record 3**, sans Carré, produit la collision
  puis son propre F au tick suivant. B attend encore `0x8003` à `+6`
  avant ce F. Le `0x64` déplace le **bloc**, pas le héros, vers
  `(960,192,32)` ; le F verrouille le contrôle et pose `0x8003` sans
  ouvrir de dialogue. B reprend, pose `0x0039/0x003A/0x003B` et demande
  le départ vers 358 à `+33`. Le test s'arrête à l'arrivée en attente ;
  il ne charge pas 358.
- Une autre installation de 220 reprend les seuls persistants pertinents
  observés. `0x8003` n'est pas recopié : le nouveau bloc naît de nouveau,
  le locuteur répond avant/après, puis le bloc redéclenche son F par
  contact. C'est une revisite reconstruite, pas un aller-retour continu.

**242 — naissance et dialogue sous verrou rejoués, sortie non qualifiée.**
Dans le même rectangle, `B:129` attend que `0x0120` soit clair. Le B
remappe 162 vers 241 en mémoire, verrouille, place le héros à
`(912,152,32)` et pose `0x83E8` avant la naissance. Le B global
`MapEvents/1/B:130` surveille ce signal pour animer le héros, sans
engendrer d'entité. Le record 2 (sprite de carte `0x10C`, index 12,
Septimus, boîte 20 × 12 × 32) naît à `(864,392,32)`. Il est collidable
et porte le bit d'interaction par bouton, mais n'a **ni slot sprite ni
slot de carte**, donc aucun F propre. Le menu avant naissance est pris
par le **record 4** avec le vrai sélecteur.

- Après la naissance, l'essai direction + Carré pendant le verrou
  n'approche pas Septimus, n'entraîne pas de nouvelle sélection ni de
  F. B le déplace, efface `0x83E8` à `+62`, puis ouvre son propre
  `M242_S001` à `+74` (`ControlLocked | MessageBox`, pas `MenuOpen`).
  Après fermeture, B atteint la marche de sortie à `+86` (PC 110).
- Un essai diagnostique de 500 frames après fermeture, avec la grille
  exportée, restait sur ce `0x0B` (déplacement requis de 48 pixels).
  Septimus était à `(898,260,32)`, le héros à `(912,152,32)` ;
  `ForceAdjusted=1`, aucune entité identifiée comme obstacle, tentative
  de détour déclenchée et aucun opcode inconnu ou garde de boucle.
  Ce constat est celui du harnais, pas un diagnostic du jeu. Sans
  déplacer le héros ou Septimus sous verrou, on n'a ni contact libre
  avec Septimus ni prise du locuteur après la séquence. La réattribution
  au héros (`+96`), la destruction (`+97`), les écritures
  `0x0120/0x0121` (`+99/+102`) et le déverrouillage (`+105`) restent
  établis par lecture, pas par exécution. Le test permanent ne fige
  pas l'échec de cette marche.
- Une revisite reconstruite avec l'état réellement inachevé reprend
  naissance et message sous verrou ; elle ne prétend pas faire sortir
  le héros de la scène. Un témoin **distinct**, initialisé avec
  `0x0120` déjà posé, confirme que le B ne remappe pas la carte et
  n'engendre rien, tandis que le record 4 répond. Ce témoin ne prouve
  ni l'écriture du flag, ni une revisite après une fin réelle.

Reproduction : appliquer la commande de build de T2.2.43 et ajouter
`FullyQualifiedName~SharedMenuSpawnQualificationTests` au filtre
export. Les deux relevés de racines se reproduisent séparément avec
`--census $export 220` et `--census $export 242` ; ne pas publier les
rapports bruts. Aucun flag temporaire, F, naissance ou fin de scène
n'est injecté dans les parcours rejoués. Build solution réussi et
**221 tests ciblés sur export en lecture seule**, dont les quatre
scénarios de naissance.

**Recette en jeu en attente (🧪).** Pour 220, partir de la progression
qui pose `0x0037` sur 221, parler au record 5 avant/après naissance,
puis vérifier le déclenchement sans bouton du bloc, le départ vers
358 et un vrai retour. Pour 242, entrer avec `0x0120` clair, parler
au record 4 avant d'entrer dans le rectangle, tenter l'interaction
pendant la séquence, puis observer en particulier la marche de sortie,
la disparition de Septimus, le retour du contrôle et l'absence de
nouvelle naissance à la revisite ; reparler au record 4. Le trajet
continu, le rendu et l'audio ne sont pas prouvés.

**Suite mesurée :** le parcours 220 justifie un différentiel natif/legacy
isolé du seul `220/Entities/5/F:133`, sans activation livrée, en conservant
le bloc, son F et le vrai relais. Pour 242, établir d'abord les
préconditions de la sortie réelle et obtenir le contact post-séquence ;
pas de différentiel présenté comme complet ni de port proposé. Le
sélecteur de production reste inchangé.

## T2.2.45 : différentiel natif/legacy du menu de 220

Seul `220/Entities/5/F:133` est essayé en natif : `Shared_S009`, mode 0
sans rotation. Le [test de scène](../Alundra.Tests/Arcs/SharedMenuSpawnQualificationTests.cs)
rejoue deux visites à partir de l'export en lecture seule. Avant et après
la naissance, le contact physique et Carré prennent le record 5, sans
redirection. Les deux ouvertures par visite présentent la même première
page, posent uniquement `MenuOpen` (pas `MessageBox`), ne tournent pas le
locuteur et rendent le contrôle à la fermeture du présentateur. Le héros
approche du sud avec un décalage : faire face au héros changerait
effectivement la direction du locuteur.

Le bloc engendré conserve son `F:132` automatique, pris séparément
sans Carré. B attend encore dans le tick du contact ; le F place le bloc
à `(960,192,32)` sans déplacer le héros, verrouille, et pose `0x8003`
sans ouvrir de dialogue. B reprend au tick suivant, pose les persistants
`0x0039/0x003A/0x003B`, puis demande le départ vers 358. La revisite
reçoit les persistants observés, mais pas `0x8003`, et rejoue jusqu'à
une seconde demande de départ. `0x0037` est fourni à la première
installation ; son producteur sur 221 n'est pas rejoué. Ni le chargement
de 358, ni le vrai retour sur 220, le rendu ou l'audio ne sont testés.
La qualification de 242 reste celle de T2.2.44.

**Résultat de l'essai temporaire :** les quatre tests ciblés passent
dans les deux builds.
Le témoin sans tuple échoue bien si l'on demande l'attente native :
les opcodes `0x0D` et `0xFF` sont encore présents aux PC 268 et 271.
Après activation temporaire, les deux empreintes concordent avec celles
du build legacy. Elles portaient sur la trace ordonnée hors du seul F
cible, ainsi que sur les prises, le nombre d'appels, les persistants et
la demande de départ :

```text
map220-first=50517EBE315A80DCA26107EE6B12108AC3D20AC4EE7291EB9668D82BCA49F033
map220-revisit=8BA80D775536C9DAB74AC311E1ECB0A7247F91F2F5A16314884D664DF63D2A51
```

Après retrait du tuple : sélecteur inchangé, build solution réussi et
**221 tests ciblés sur export en lecture seule** (T2.2.43 avec le
harnais de T2.2.44).

Le différentiel justifie de **proposer séparément le port du seul
`220/Entities/5/F:133`** avec le sélecteur existant et de pérenniser la
comparaison. La proposition est bornée à la progression fournie et à
la demande de départ observée ; elle ne concerne ni le bloc, ni son F,
ni les B, ni 242. Rien n'est activé dans ce lot. **Recette en jeu en
attente (🧪)** selon T2.2.44. La procédure à deux builds est remplacée
par le test ci-dessous.

## T2.2.46 : seul le F du record 5 de 220 devient natif

Seul `220/Entities/5/F:133` rejoint le sélecteur en mode 0 sans rotation
vers `Shared_S009`. Les B/C, le F automatique `220/Entities/3/F:132` et
les autres F voisins restent interprétés. 242 reste inchangée.

Sur l'export en lecture seule, le recensement des racines `Entities/F`
au corps immédiat `0x0D, opérande partagé, 0x00, 0xFF`, joint aux
tuples du sélecteur, confirme **16 natifs sur 56**. Les **40 exclus**
correspondent exactement aux tuples et opérandes de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` ; leurs tests
observent encore l'ouverture interprétée. Le tuple 220 rejoint les
cas synthétiques et exportés de `Shared_S009`.

Le [différentiel permanent](../Alundra.Tests/Arcs/SharedMenuSpawnQualificationTests.cs)
crée un monde par visite et par mode dans le **même build**. Il garde le
vrai dispatch par défaut du côté natif. Côté legacy, `ArcRun` désactive
la famille des dialogues immédiats avant le premier tick avec la même
propriété interne de runner qu'en T2.2.43. Aucun crochet de production,
aucune variable d'attente et aucun patch temporaire ne sont nécessaires.

Chaque mode rejoue les quatre prises physiques du record 5 (avant et
après naissance, dès l'entrée et à la revisite reconstruite). Le test
vérifie la même première page, `MenuOpen` plutôt que `MessageBox`, la
direction inchangée et le retour du contrôle. Il exige séparément le
`0x0D` suivi de `0xFF` par prise legacy, et l'absence de trace de ce F
en natif. Il compare ensuite directement les traces ordonnées en retirant
seulement ce F aux ticks des prises vérifiées. La naissance, le F du bloc,
le signal `0x8003`, la reprise du B et les deux demandes vers 358 restent
dans la comparaison, avec les prises, les ticks, le nombre d'appels, les
persistants et les coordonnées d'arrivée demandées.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~SharedMenuSpawnQualificationTests|FullyQualifiedName~SharedMenuNeighborQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests.ExportedEntry|FullyQualifiedName~ImmediateLocalDialogueTests.SyntheticSharedMenuEntryMatchesLegacy|FullyQualifiedName~DialogueExportDifferentialTests|FullyQualifiedName~DialogueOpcodesProductionTests|FullyQualifiedName~DialogueOpcodeDispatchTests.Choice_0x44_First'
```

Build solution réussi, **231 tests ciblés** (221 sur export et 10
scénarios synthétiques).

**Recette en jeu en attente (🧪)** : `0x0037` est fourni sans rejouer son
producteur sur 221. Les demandes de départ sont observées, mais 358 n'est
pas chargée. La revisite est reconstruite, pas un vrai aller-retour ;
le trajet continu, le rendu et l'audio restent hors preuve.

**Suite mesurée, sans port :** qualifier le seul `163/Entities/9/F:135`
(`Shared_S009`). Ses 18 racines sont résolues et le seul site dynamique
est `MapEvents/0/B:129 +7` (PC 67), qui engendre Jess (record 0),
pas le coffre (record 9). Le [harnais A8](../Alundra.Tests/Arcs/InoaAwakeningArcTests.cs)
a été rejoué sans lancer le jeu, avec le chemin d'export autorisé fourni
temporairement au test puis retiré : il couvre la séquence réelle avec
`G0` initialement clair, le départ de Jess, la pose de `G0` et la
restitution du contrôle. Il ne couvre pas la prise du coffre. Le lot
suivant peut vérifier la non-prise sous verrou, puis le contact et la
prise du record 9 après la séquence et à la revisite avec `G0` observé.
Ne pas injecter une prise avant naissance si le verrou l'empêche. Pour
242, le prérequis reste de reproduire la fin réelle de la marche à `+86`
et la restitution du contrôle.

## T2.2.47 : coffre du record 9 de 163, sans activation

Sur l'export autorisé en lecture seule, les **18 racines** sont toutes
résolues, sans erreur de parcours : 4 B de carte, 5 A, 6 C et 3 F
d'entités. Le seul site de naissance accessible est
`MapEvents/0/B:129 +7` (PC 67), `0x2D` vers Jess (record 0, sprite de
carte `0x104`) ; ce n'est pas le coffre. Le record 9 est chargé à
l'entrée, sprite 227. Son lien `PrefabAssetId`
`4b0a376b-d8d0-5916-8c3e-779e91d4da05` se résout en `Coffre d’Anzes`
dans `AssetInfos.json` ; le proxy instancié a sa projection du prefab,
la collision et le bit d'interaction par bouton. `F:135` pointe au
PC 776, corps `0x0D, 9, 0, 0xFF` : `Shared_S009` en mode 0, sans
rotation. Le nœud et sa première ligne sont présents dans `Shared.dialogue`.

Le [replay A8 étendu](../Alundra.Tests/Arcs/InoaAwakeningArcTests.cs)
garde les repères et le contrôle de l'absence de contact de l'arc
d'origine jusqu'à la fin du réveil.

- **Réveil réel, `G0` initialement clair.** Jess est absente à l'entrée
  puis naît dans le tick du B. Sous le verrou de `0x10` au PC 72, Carré
  est pressé depuis la position de la séquence : aucune nouvelle prise,
  aucun F ni dialogue de coffre. Ce test n'établit pas un contact possible
  avec le coffre sous verrou ; le héros n'y est ni déplacé ni substitué.
  Les cinq dialogues du réveil, les déplacements de Jess et sa destruction
  au PC 185 restent rejoués. Le B pose réellement `G0` sous verrou au
  PC 198 avant de restituer le contrôle au PC 201 (frame 2446).
- **Prise après le réveil.** Le harnais place le héros au départ d'une
  approche depuis le sud, décalée pour qu'une rotation soit mesurable.
  Le pad et la physique produisent le contact avec le record 9 ; une
  nouvelle pression sur Carré prend ce coffre sans rediriger le
  propriétaire. Seul son F interprété trace l'ouverture puis la fin,
  avec `MenuOpen` plutôt que `MessageBox` et direction inchangée. Le
  menu se ferme au pad et rend le contrôle, sans réouverture.
- **Revisite reconstruite.** Une nouvelle installation de 163 reprend
  les persistants observés (`G0`, `G201`, `G1662`). B saute de son test
  `G0` au PC 212, sans créer ni détruire Jess, qui reste absente
  pendant tout le replay. La prise et la fermeture du coffre sont
  rejouées par le même contact, avec la même première page. Aucun F
  n'est injecté dans l'un ou l'autre parcours.

Reproduction : reprendre le build et `$export` de T2.2.46, et ajouter
`FullyQualifiedName~InoaAwakeningArcTests` au filtre. Le relevé
`--census $export 163` confirme les racines et la naissance sans
publier le rapport brut. Build solution réussi et **232 tests ciblés**
réussis (222 sur export en lecture seule et 10 synthétiques).

**Recette en jeu en attente (🧪).** Partir avec `G0` clair, observer
le réveil et le départ de Jess, atteindre le coffre sans repositionner
le héros, ouvrir puis fermer le menu, quitter et revenir sur 163 :
Jess ne doit pas revenir et le coffre doit répondre. Le trajet continu,
le vrai aller-retour, le rendu et l'audio ne sont pas prouvés.

**Suite mesurée :** le contact et la revisite rejoués justifient un
différentiel natif/legacy isolé du seul `163/Entities/9/F:135`, sans
activation livrée. B, Jess et les autres slots doivent rester
inchangés ; aucune prise n'est à simuler avant le déverrouillage.
La qualification de 242 reste en attente après la marche à `+86`.

## T2.2.48 : différentiel natif/legacy du coffre de 163

Seul `163/Entities/9/F:135` est essayé en natif, vers `Shared_S009`
en mode 0 sans rotation. Le [replay A8](../Alundra.Tests/Arcs/InoaAwakeningArcTests.cs)
repart avec `G0` clair : naissance et déplacements de Jess, cinq
dialogues du réveil, destruction de Jess, pose de `G0` et restitution du
contrôle. Carré est essayé depuis la position de la scène sous verrou :
ni nouvelle prise ni trace F, sans prétendre avoir atteint le coffre.
À la revisite reconstruite, le B saute directement la séquence avec
`G0` observé et Jess reste absente.

Dans les deux visites, seul un vrai contact suivi de Carré sélectionne
le coffre du record 9. L'ouverture pose `MenuOpen` plutôt que
`MessageBox`, garde la direction et affiche la même première page. La
fermeture passe par le pad et le contrôle revient sans réouverture au
tick suivant. À chacune des deux prises, le test exige `0x0D, 0xFF`
en legacy et aucune trace du F en natif. Il refuse toute trace du
programme cible hors du tick de prise. Les empreintes couvrent ensuite
la trace ordonnée complète hors ce seul F, les observations A8 (dont
les positions de Jess, les ouvertures du réveil et l'essai sous verrou),
les ticks, le nombre d'appels de scripts, les persistants et les données
des prises physiques. Rien n'est exclu des B ni des autres slots.

La comparaison historique utilisait deux builds, avec puis sans le tuple
temporaire. Pour la reproduire sur la branche actuelle, utiliser le
[différentiel permanent de T2.2.49](#t2249--seul-le-f-du-coffre-de-163-devient-natif)
sans éditer le sélecteur ni fixer de variable d'attente.

**Résultat :** A8 passe dans les deux builds. Sur le binaire legacy,
demander l'attente native seule échoue sur `0x0D` et `0xFF` aux
PC 776 et 779. Avec le vrai tuple temporairement activé, les deux
prises ont le même résultat et les empreintes concordent hors du F
cible :

```text
map163-awakening=F073120144092DF4D5B459D00BB210C6BFC74A373BEC20781653B5849A833A07
map163-revisit=53A77DE52BA9F0C86ACF914B06F8C87ADDCBDFA773B6895496C9E7C64E080B5C
```

Après retrait du tuple : sélecteur inchangé, build solution réussi et
**232 tests ciblés** (222 sur export en lecture seule et 10 synthétiques).

Le différentiel justifie de proposer séparément le port du seul
`163/Entities/9/F:135` avec le sélecteur existant, et de rendre le
différentiel permanent. Cette proposition ne concerne ni Jess, ni B,
ni les autres slots. Aucune activation n'est livrée ici.

**Recette en jeu en attente (🧪)** : le harnais repositionne le héros
après le réveil et la revisite est reconstruite. Il ne valide ni le
trajet continu, ni un contact sous verrou, ni le vrai aller-retour,
le rendu ou l'audio. 242 reste inchangée.

## T2.2.49 : seul le F du coffre de 163 devient natif

Seul `163/Entities/9/F:135` rejoint l'autorisation `Shared_S009` en
mode 0 sans rotation. Aucun B/C, F voisin ou programme de Jess n'est
porté. `242/Entities/4/F:131` reste interprété. Le rapprochement de
`--census` sur l'export complet avec les racines `Entities/F` résolues
de corps `0x0D, opérande partagé, 0x00, 0xFF` et le sélecteur confirme
**17 natifs sur 56** et **39 exclus**, couverts par les cas exportés
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` (mêmes tuples et
opérandes). Le test unitaire du corps local couvre également le nouveau
tuple en synthétique et sur export.

### Rejouer le différentiel de 163 dans un seul build

Reprendre `$export` de T2.2.46, sans modifier l'export :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~InoaAwakeningArcTests.A8_NativeChestMatchesLegacyAfterAwakeningAndOnRevisit'
```

Le test fait les deux visites avec la famille désactivée avant le
premier tick par `ArcRun.ConfigureImmediateDialogueDispatch`, puis
avec le dispatch de production par défaut. Il exige les deux
instructions legacy et leur absence native aux deux prises physiques.
Il compare directement la trace ordonnée hors du seul F cible, les
observations du réveil (Jess, cinq dialogues, pose de `G0` sous verrou
et non-prise à la position de scène), les flags reportés, les ticks
et les prises (contact du record 9, page, `MenuOpen` plutôt que
`MessageBox`, direction, fermeture au pad et retour au contrôle sans
réouverture). La revisite relit `G0` et vérifie que Jess ne renaît pas.
Le build solution et **233 tests ciblés** passent.

**Recette en jeu en attente (🧪)** : après le réveil, le harnais
repositionne le héros, puis l'amène au contact avec le pad. Il ne prouve
ni un contact sous verrou, ni le trajet continu, ni un véritable
aller-retour, ni le rendu ou l'audio. En jeu, vérifier le trajet jusqu'au
coffre après le réveil, ouvrir et refermer le menu, quitter puis revenir
et vérifier le saut du réveil et la nouvelle ouverture.

**Aucun lot suivant proposé.** Il reste sept `Shared_S009` exclus.
242 est le seul à n'avoir qu'un site dynamique ; les six autres en ont
deux à cinq. Le harnais n'a pas franchi la marche de Septimus à `B +86`
sur 242 : il faut une preuve de fin de marche, de destruction, de
pose des flags et de reprise du contrôle avant de qualifier le contact
puis la prise du record 4. Le census seul ne démontre aucun de ces
parcours. Pour les autres opérandes, y compris le `F:132` du record 3 de
290 à un seul site, il manque un replay du producteur puis de la
sélection physique.

## T2.2.50 : qualification du coffre de 290 sans activation

Sur l'export autorisé, `--census $export 290` trouve quatre racines
résolues sans diagnostic : `MapEvents/0/B:129` (PC 36),
`Entities/0/C:129` (PC 144), `Entities/3/A:132` (PC 32) et
`Entities/3/F:132` (PC 236). Le coffre d'Anzes du record 3 (sprite 227,
prefab `4b0a376b-d8d0-5916-8c3e-779e91d4da05`) est présent dès le
chargement ; il est solide et attend le bouton. Son F est
`0x0D, 2, 0x00, 0xFF` : `Shared_S002` (titre dans `Shared.yarn`, nœud
et première page dans `Shared.dialogue`), mode 0 sans rotation. Son A
est distinct et reste inchangé.

L'unique site dynamique est `MapEvents/0/B:129 +72` (PC 108,
`0x2D 00`). Il fait naître Meia, record 0 (index sprite 46 sur la page
locale, type runtime `0x12E`, prefab
`84266cc1-7c5f-5aa9-b7e6-84f91fb0eef5`), pas le coffre. Le B
repositionne et verrouille le héros, demande des effets de scène
(fondu, son/musique, restauration PV/PM), puis donne le signal local
`0x800A` (PC 112). Meia le consomme dans `C:129` (PC 147) ;
son C la fait marcher et joue un dialogue à choix. Pour la première
réponse, C passe par PC 199, poursuit les dialogues et la marche,
puis donne `0x800B` (PC 231). Après ce signal, B reprend sa marche,
exécute les recherches de destruction des records 0 et 1 (PC 133/135),
pose `G115` (`0x0073`, PC 137) et rend la main (PC 140). Meia disparaît ;
le record 1 n'était pas présent, donc sa destruction effective n'est
pas démontrée. `G115` permet au B de sauter de PC 36 à PC 141.

Le [test](../Alundra.Tests/Arcs/InoaNightChestQualificationTests.cs)
rejoue ce B/C à partir de `G115` clair, sans fournir les signaux locaux.
Avant et après la scène, le pad établit la collision avec le coffre
puis Carré sélectionne exactement le record 3, sans injection de F.
Le F interprète `0x0D` puis `0xFF`, ouvre `MenuOpen` plutôt que
`MessageBox`, garde la direction et se referme au pad sans réouverture.
Sous verrou, avant et après la naissance de Meia, Carré n'entraîne
ni nouvelle prise ni F depuis la position de scène, où le coffre
n'est pas au contact. La première réponse est fournie via le plan
de pressions du pad du harnais. Sur la revisite reconstruite, seul
`G115`, observé lors de la première visite, est reporté : B saute la
scène, Meia ne renaît pas et le même coffre ouvre la même page.

```powershell
$census = dotnet run --no-build --project .\tools\AlundraEventTranslator -- --census $export 290
if ($LASTEXITCODE) { throw 'Census de 290 échoué' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~InoaNightChestQualificationTests'
```

Le build solution et **241 tests ciblés** passent.

Le harnais fournit l'arrivée sur 290 et place le héros près du coffre
ou dans la zone B (tuile 35,9) ; seuls les derniers pas de prise
sont faits au pad. **Recette en jeu en attente (🧪)** : vérifier la vraie
arrivée, les trajets continus jusqu'au coffre, le premier choix et la
reprise de contrôle, le retour sur la carte, le rendu et l'audio. La
réponse alternative n'avait pas été rejouée à ce stade ; voir T2.2.51.
Le replay qualifie un
**différentiel séparé** borné à `290/Entities/3/F:132` sur les trois
prises physiques, avec conservation du B/C, des signaux, de la
destruction et du saut à la revisite ; il ne justifie pas encore un
port. Le sélecteur reste inchangé : 17 natifs sur 56 et 39 exclusions,
dont 290 et 242. Pour 242, la fin de la marche à `B +86` reste à prouver.

## T2.2.51 : différentiel natif/legacy du coffre de 290

Seul `290/Entities/3/F:132` a été activé temporairement vers
`Shared_S002`, mode 0 sans rotation. Dans chaque build, le
[test sur export](../Alundra.Tests/Arcs/InoaNightChestQualificationTests.cs)
rejoue deux parcours : accepter dès le premier choix (Croix), ou
refuser (Droite, Croix), puis accepter lorsque le choix revient.
Le refus exécute `C:129` au PC 191 puis reboucle au PC 173 ; après
acceptation le C passe par le PC 199 et termine la scène. Les touches
passent par le pad du héros ; le test attend la sélection et la
confirmation de la boîte réelle, sans écrire son résultat.

Pour chaque parcours, les trois prises (avant la scène, après la
reprise de contrôle, à la revisite reconstruite) partent d'une
collision réelle et d'un front de Carré. Le test exige `0x0D` et
`0xFF` aux PC 236 et 239 en legacy et **aucune trace F** à ces
ticks en natif. Toute trace du F cible hors de ces ticks échoue aussi.
`A:132` partage l'octet 132 mais demeure interprété : `0x1A` au
PC 32 et `0xFF` au PC 34 au chargement de chacune des visites.
Les empreintes couvrent la trace ordonnée hors du seul F cible,
donc aussi A et tous les B/C, les ticks, la naissance et la destruction
de Meia, les signaux et `G115`, les dialogues de scène, les deux
non-prises sous verrou et les observations de prise. À chaque prise
le test vérifie la même page, le record 3, `MenuOpen` plutôt que
`MessageBox`, la direction conservée et la fermeture par le pad
avec restitution du contrôle et sans réouverture.

La comparaison historique utilisait deux builds, avec puis sans un
tuple temporaire. Sur la branche actuelle, utiliser le
[différentiel permanent de T2.2.52](#t2252--seul-le-f-du-coffre-de-290-devient-natif)
sans éditer le sélecteur ni fixer de variable d'attente.

**Résultat :** les quatre empreintes concordent. Sur le binaire
legacy, l'attente native seule échoue sur les instructions aux
PC 236 et 239. Après retrait du tuple, le build solution et **242 tests
ciblés** passent. Les empreintes communes sont :

```text
map290-accept-first=0C142D77E3D96E9F46718690B3EE23C3DF33B55811EB9D9DDBA55C94E11CA77F
map290-accept-revisit=C615E5E4BDC05F6F6FF0200AF523E7FE47CE9E5C36FEBF9F85BA8A5E3FC7810F
map290-decline-then-accept-first=360D34DC3554FFA20A31858E0EBDDA962989F5D4FB2C815918E43984B0055CC8
map290-decline-then-accept-revisit=C615E5E4BDC05F6F6FF0200AF523E7FE47CE9E5C36FEBF9F85BA8A5E3FC7810F
```

Le différentiel justifie de proposer séparément le port du **seul**
`290/Entities/3/F:132` et un test permanent dans un build. Aucun port
n'est livré ici ; 242 et les 39 exclusions restent inchangées.
**Recette en jeu en attente (🧪)** : arrivée et revisite fournies par
le harnais, héros repositionné entre les zones, aucun contact du
coffre établi sous verrou, trajet continu, véritable aller-retour,
rendu et audio non vérifiés. Un refus suivi d'une acceptation est
exercé, pas des refus répétés ni un abandon sur la boîte de choix.

## T2.2.52 : seul le F du coffre de 290 devient natif

Seul `290/Entities/3/F:132` rejoint l'autorisation `Shared_S002`,
mode 0 sans rotation. Aucun B/C, `A:132` ni autre F n'est porté ;
`242/Entities/4/F:131` reste interprété. Le rapprochement de
`--census` sur l'export complet avec les racines `Entities/F` résolues
de corps `0x0D, opérande partagé, 0x00, 0xFF` et le sélecteur confirme
**18 natifs sur 56** et **38 exclusions exactes** (mêmes tuples et
opérandes que les cas `ExportedEntryOutsideSharedMenuPortStaysInterpreted`).

### Rejouer le différentiel de 290 dans un seul build

Reprendre `$export` de T2.2.46, sans modifier l'export :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~InoaNightChestQualificationTests.Map290NativeChestMatchesLegacyAroundMeiasBirthAndOnRevisit'
```

Le test relance chaque parcours (acceptation directe ou refus puis
acceptation par Droite et Croix) avec le dispatch de production par
défaut et avec la famille désactivée avant le premier tick via
`ArcRun.ConfigureImmediateDialogueDispatch`. Il exige les instructions
legacy et leur absence native aux trois prises physiques. Les traces
ordonnées sont comparées directement, hors du seul F cible aux
ticks de prise. `A:132` doit toujours exécuter `0x1A` et `0xFF` aux
deux chargements dans chaque dispatch. Le test compare aussi les
prises (contact et record 3, page, `MenuOpen`, direction, fermeture au pad), les
observations de scène et sous verrou, la naissance et la destruction
de Meia, les choix et les signaux, `G115` sous verrou et le contrôle
rendu. La revisite est reconstruite avec le `G115` observé et
Meia ne renaît pas.

Le build solution et **242 tests ciblés** passent, dont les deux
parcours et le test exporté de `F:132` après `A:132`.

**Recette en jeu en attente (🧪)** : le harnais fournit l'arrivée et
repositionne le héros entre les zones ; il ne valide ni le trajet
continu, ni un contact du coffre sous verrou, ni le vrai aller-retour,
ni le rendu ou l'audio. En jeu, vérifier les prises avant et après
la scène, le refus suivi d'une acceptation, puis quitter et revenir
pour constater le saut de la scène et la réouverture du coffre.

**Aucun lot suivant proposé.** Dix exclusions ont un seul site
dynamique, sur 4, 9, 20, 242 et 407. Sur 242, il manque toujours la
preuve que Septimus termine la marche à `B +86` et que le héros
reprend la main avant de pouvoir sélectionner le record 4. Sur les
quatre autres cartes, un `0x95` conditionne le `0x8B` : le census ne
prouve ni le déclenchement ni son effet sur la sélection. Par
exemple, sur 4, `Entities/17/C:145` attend une explosion dans le
volume d'origine `(720, 368, 80)` et de dimensions `(72, 48, 72)`
avant le `0x8B` (PC 1253 vers le record 18), distinct du panneau
`4/Entities/19/F:129` (`Shared_S071`). Il faut d'abord rejouer le
vrai lancer au pad dans ce volume et vérifier la naissance puis le
contact avec le panneau. Le banc de bombe de la carte 10 et le
chargement au repos de la carte 4 ne reconnaissent pas le résolveur
explicite de l'export de ce worktree ; l'essai complémentaire
s'arrête à la recherche de l'export et ne qualifie pas ce parcours.

## T2.2.53 : export explicite pour les bancs de bombe et de repos

Depuis le worktree Orca, les deux bancs échouaient avant le premier
tick dans `SaveGameDirectorTestSupport.FindProjectRoot` : aucun dossier
parent ne contient `alundra-project` avec `Maps/world-index.json` et
`Data/items-properties.json`. Le chemin pourtant fourni par
`ALUNDRA_DIALOGUE_TEST_EXPORT` n'arrivait pas à `ArcRun`.

- [`BombRockMap10ArcTests`](../Alundra.Tests/Arcs/BombRockMap10ArcTests.cs)
  transmet l'override au banc de la carte 10. Les 18 cas existants
  passent, dont les lancers qui ouvrent le rocher via `0x95` et la
  naissance `0x8B`, les témoins négatifs et le rechargement.
- [`P3_TheTypesAtRestOfARealMap_NeverCallE2_In100Ticks_WhileAThrownObjectCallsItInTheSameCounter`](../Alundra.Tests/Ai/Objects/LiftableBreakProductionTests.cs)
  transmet le même chemin à la visite et à son témoin positif
  `BreakRun`. Les huit cas passent, dont la carte 4 (type 234 au
  repos sans appel à E2 pendant les 100 ticks, puis trois appels
  pour la caisse lancée dans le témoin sur 67).

L'override réutilise la validation de `DialogueTestAssets`. Sans
override, les deux bancs conservent leur ancienne recherche par
ancêtre ; dans ce worktree, son diagnostic d'absence reste inchangé.
Un chemin relatif ou un chemin absolu sans `Maps/world-index.json`
échoue avec le diagnostic explicite existant, sans retomber sur la
recherche par ancêtre. Aucun autre appelant de `ArcRun` ou `BreakRun`
n'adopte automatiquement cet override.

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
$benches = 'FullyQualifiedName~BombRockMap10ArcTests|FullyQualifiedName~LiftableBreakProductionTests.P3_TheTypesAtRestOfARealMap'
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" --filter $benches
```

Le build solution, les **26 cas** des deux bancs et **42 régressions
ciblées** (dialogues sur export, scènes 220/242 et 290, prédicats
d'attaque) passent. Aucun écart fonctionnel observé ni assertion modifiée.
L'export n'a été ni copié ni modifié.

**Étape mesurable, non exercée :** combiner le chargement de la carte 4
avec le lancer au pad du banc de la carte 10, en plaçant l'explosion
dans le volume de `Entities/17/C:145` mesuré en T2.2.52. Observer
`0x95` puis `0x8B` et le record 18 réellement engendré avant de
chercher le contact et la prise du panneau record 19. Le succès
des deux bancs ne prouve pas ce parcours : aucun relais ni F de la
carte 4 n'a été qualifié, et les 18 natifs et 38 exclusions (dont 242)
restent inchangés.

## T2.2.54 : relais de bombe et sélection du panneau de la carte 4

Sur l'export autorisé, le census de `Overworld 0,3-4` résout dix
racines, sans erreur de compagnon ni de balayage :

| Propriétaire | Entrée | PC |
|---|---|---|
| `MapEvents/0..7` | `B:129..136` | 64, 204, 324, 704, 828, 952, 956, 1140 |
| `Entities/17`, bloc transparent (type 25) | `C:145` | 1232 |
| `Entities/19`, panneau (type 254) | `F:129` | 1284 |

`Entities/18`, les 10 Gildas (type 101), n'est ni chargé au départ
ni propriétaire d'une racine. Le seul site dynamique signalé par le
census est `C:145 @1253` (`0x8B`, record 18) : son exécution est
prouvée dans ce scénario, pas par le census statique. Le panneau
a le corps `0D 47 00 FF` : `Shared_S071`, mode 0 sans rotation.
Le titre du Yarn source, le nœud compilé et sa page `p0` ont été
vérifiés, y compris le texte et les glyphes après conversion Font3.

[`Overworld4SignQualificationTests`](../Alundra.Tests/Arcs/Overworld4SignQualificationTests.cs)
charge la vraie scène dans `ArcRun` avec contrôleur, préfabriqués
et terrain de l'export. Le banc fournit une arrivée `(204,104,0)`,
aucun flag et, pour le lancer, l'objet virtuel `0x23` équipé. Il
repositionne le héros côté sud du panneau pour chaque approche, et
à `(660,376,80)` pour le lancer. Entre ces points, il ne prétend
pas avoir parcouru la carte. Depuis la pose du lancer, en revanche,
la direction droite, Cercle, Carré avec la droite maintenue puis
60 ticks de retraite à gauche sont de vraies entrées pad sans
autre repositionnement jusqu'à la fin du relais.

- La bombe quitte les mains à `(667,376,116)` et explose d'elle-même
  à `(701,376,80)`. À la frame 352, sa boîte d'attaque commence à
  `(678,362,80)` et **recouvre** le volume de `0x95 @1234`
  (origine `(720,368,80)`, dimensions `(72,48,72)`, masque
  `0x0808`, type 3). Le contrôle sur cette seule bombe et le
  résultat `1` du vrai `C:145` concordent ; le centre de la bombe
  n'a pas besoin d'être dans le volume.
- Le bloc du record 17 lance puis arrête la secousse `0x8E/0x8F`.
  Le seul `0x8B` fait naître le record 18 à la frame 377,
  `(756,392,144)`, avec le bloc pour parent et la projection
  chargée. `0x5B/0x5E` donnent l'animation et l'impulsion ;
  `0x8D @1272` réussit à la frame 405 à `(675,392,80)`, puis
  `0x59/0xFF` remettent l'animation au repos et terminent le C.
  Le héros a reculé jusqu'à `(567,376,80)` et n'a rien ramassé.
  Aucun signal, record, F ni résultat de prédicat n'a été injecté.
- Le panneau au point `(924,600,80)` est pris après collision
  avec le **record 19** et un nouvel appui sur Carré, avant
  (frame 10), après la fin du C (416), puis au rechargement
  reconstruit (10). Chaque fois, seul `F @1284/1287` est
  interprété ; le latch, la page, `MenuOpen`, la direction
  inchangée et la fermeture au pad avec retour du contrôle sont
  vérifiés. Aucun F ne part pendant le lancer/relais. Au
  rechargement, sans bombe et près du volume pendant 400 ticks,
  `0x95` reste faux, sans `0x8B` ni record 18.

Le parcours exploratoire sans retraite a bien créé le record 18,
mais celui-ci a été détruit avant que `0x8D` ne donne `1` ; le C
restait à `0x00 @1271` à la limite du banc (1800 frames). Ce n'est
pas le parcours qualifié. Aucun opcode ignoré ni budget dépassé
n'a été observé sur le parcours retenu.

```powershell
# $export désigne la racine absolue autorisée, en lecture seule.
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
$raw = dotnet run --no-build --project .\tools\AlundraEventTranslator -- --census $export 4
if ($LASTEXITCODE) { throw 'Recensement échoué' }
$map = ($raw | Out-String | ConvertFrom-Json).Maps[0]
$map.References | ForEach-Object { '{0}/{1}/{2}:{3} @{4}' -f $_.Layer, $_.Record, $_.Entry.Slot, $_.Entry.Byte, $_.Entry.Offset }
$map.UnprovenSites | Select-Object SourceSlot, SourceByte, Pc, Opcode, Record
$filter = 'FullyQualifiedName~Overworld4SignQualificationTests|FullyQualifiedName~BombRockMap10ArcTests|FullyQualifiedName~LiftableBreakProductionTests.P3_TheTypesAtRestOfARealMap|FullyQualifiedName~HitOpcodesTests|FullyQualifiedName~ImmediateLocalDialogueTests|FullyQualifiedName~SharedMenuSpawnQualificationTests|FullyQualifiedName~InoaNightChestQualificationTests'
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" --filter $filter --logger 'console;verbosity=detailed'
```

Le build solution et les **400 tests ciblés** passent, dont ce
parcours et l'exclusion conservée du panneau.

**Recette en jeu en attente.** Rejoindre à pied le panneau depuis
une entrée réelle, le lire et le fermer, puis atteindre le côté
ouest du rocher, lancer la bombe et s'écarter assez pour ne pas
ramasser les Gildas avant leur retombée. Vérifier la secousse,
la retombée, la relecture du même panneau, puis quitter/revenir
par une vraie transition. Le banc ne valide ni ce trajet complet,
ni la collecte, la persistance ou le rendu en jeu.

**Suite mesurable, non exécutée :** comparer le dispatch réel
interprété et natif de ce seul `4/Entities/19/F:129`, par activation
temporaire retirée ensuite, sur les mêmes prises et le témoin.
Exiger l'absence du seul F cible côté natif et la conservation du
relais, du cycle et des autres traces. Aucun port ici : les 18
natifs sur 56 et les 38 exclusions, dont 242 et ce panneau,
restent inchangés.

## T2.2.55 : différentiel natif/legacy du panneau de la carte 4

Deux builds du dispatch réel ont rejoué le même
[test sur export](../Alundra.Tests/Arcs/Overworld4SignQualificationTests.cs).
Dans le second build, seul `4/Entities/19/F:129` était autorisé,
vers `Shared_S071` (opérande partagé `0x47`, mode 0 sans rotation).
Le test ne bascule pas le dispatch : la variable d'attente ne
pilote que les assertions. L'autorisation a été retirée avant
le build et le commit finaux.

- Les trois collisions et prises au pad ont les mêmes ticks
  (10 avant le relais, 416 après, 10 à la revisite). Chaque prise
  sélectionne le record 19, ouvre la même page, conserve la
  direction, prend exactement `MenuOpen` plutôt que `MessageBox`,
  puis ferme au pad et rend le contrôle sans réouverture.
  Le legacy exécute `0x0D @1284` et `0xFF @1287` à chaque prise ;
  le natif n'émet aucune trace F à ces ticks. Toute trace du F
  cible hors des trois prises échoue également.
- `MapEvents/0/B:129` partage l'octet de racine `0x81` avec
  `F:129` (à distinguer de l'opérande `0x47`). Il reste interprété
  à partir du PC 64 aux deux chargements dans les deux builds.
  Les empreintes conservent **toutes** les instructions, dans
  leur ordre et avec leurs ticks, sauf le seul F cible aux
  prises, déjà vérifié séparément.
- Le vrai lancer, la retraite au pad, les états de la bombe et
  du héros, la détection `0x95` à 352, la naissance `0x8B` du
  record 18 à 377, sa retombée à 405 puis la fin de `C:145`
  concordent. Les relevés incluent la boîte d'attaque, les
  positions et états, les animations, la secousse, l'argent
  et le contrôle frame par frame. À la revisite reconstruite,
  le témoin sans bombe maintient `0x95` faux, sans naissance.

La comparaison historique utilisait deux builds et une variable
d'attente pour les assertions. Sur la branche actuelle, rejouer
le [différentiel permanent de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
sans éditer le sélecteur ni fixer de variable d'attente.

Empreintes identiques observées dans les deux builds historiques :

```text
map4-first=F697EBF976655A73032E5B302A57B2C69660652DAF72D4450F2F165CC75D331E
map4-revisit=7B8B9E6BD1C7EFBD19DCCF044934440DFD45B5DF7A263A5876A2CF8B7EF76140
```

Après retrait, le build solution et les **400 tests ciblés**
passent. Sur ce binaire legacy, forcer l'attente native échoue
sur les instructions `0x0D @1284` et `0xFF @1287`.

**Limites.** Arrivée, repositionnements et revisite sont
reconstruits ; le trajet continu, la collecte et la persistance
ne sont pas prouvés. La branche exploratoire sans retraite
de T2.2.54 n'est pas qualifiée. La recette en jeu reste à faire.
Le résultat justifie de proposer séparément le port du **seul**
`4/Entities/19/F:129`, avec un différentiel permanent. Aucun port
ici : 18 natifs sur 56 et 38 exclusions, dont 242 et ce panneau.

## T2.2.56 : seul le F du panneau de la carte 4 devient natif

Seul `4/Entities/19/F:129` rejoint le sélecteur : `Shared_S071`,
opérande partagé `0x47`, mode 0 sans rotation. Aucun B/C ni autre
F n'est porté. Sur l'export complet (483 cartes), le rapprochement
des racines `Entities/F` résolues de corps `0x0D, opérande partagé,
0x00, 0xFF` avec le sélecteur donne **19 natifs sur 56**. Les **37
exclusions** sont exactement celles de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted`, tuples et
opérandes compris ; `242/Entities/4/F:131` reste interprété.

### Rejouer le différentiel de la carte 4 dans un seul build

Reprendre `$export` de T2.2.54, en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld4SignQualificationTests.Map4NativeSignMatchesLegacyAroundTheBombRelayAndOnRevisit'
```

Le test utilise le vrai dispatch par défaut et la famille
désactivée avant le premier tick via `ArcRun.ConfigureImmediateDialogueDispatch`.
Il exige les deux instructions legacy et leur absence native
aux trois prises, puis compare directement les traces ordonnées
avec leurs ticks, hors du **seul F cible** à ces prises. `B:129`,
qui partage l'octet `0x81`, exécute toujours sa racine au PC 64
et reste dans la comparaison. Les prises comparent page, direction,
`MenuOpen` plutôt que `MessageBox`, fermeture au pad et contrôle
rendu. Le lancer et la retraite au pad, la détection `0x95` à
352, la naissance `0x8B` du record 18 à 377, sa retombée à 405
et la fin de `C:145` concordent. La revisite est reconstruite ;
son témoin ne détecte aucune bombe et ne fait rien naître.

Le build solution et les **399 tests ciblés** du filtre T2.2.54
passent. Pour recompter, exécuter `dotnet run --no-build --project
.\tools\AlundraEventTranslator -- --census $export` sans filtre
de carte. Lire les quatre octets à l'offset de chaque racine
`Entities/F` `EntryInBlob` dans le `.events.json` de sa carte.
Retenir les corps `0x0D, opérande < 0x80, 0x00, 0xFF` et
comparer leurs tuples `(carte, record, octet d'entrée)` et
opérandes au sélecteur et aux cas d'exclusion.

**Recette en jeu en attente (🧪).** Rejouer le trajet continu depuis
une vraie entrée et la revisite après une vraie transition.
Vérifier la lecture et la fermeture du panneau avant et après le
lancer, la collecte des 10 Gildas et l'état après retour et
rechargement. Comparer avec un parcours sans retraite : le banc
ne qualifie ni ce parcours, ni la collecte, ni la persistance.

**Aucun lot suivant proposé.** Les sites dynamiques des cartes 9
(`C:150 @121`, record 23), 20 (`C:129 @633`, record 2) et 407
(`C:136 @181`, record 9) restent des constats statiques. Il manque
une séquence rejouée au pad qui démontre le déclenchement, le cycle
de l'entité puis les prises physiques avant/après et à la revisite.
Sur 242, la fin de la marche sous verrou à `B +86` et la reprise
du contrôle restent à prouver.

## T2.2.57 : comparaison des prérequis et relais du panneau ouest de 407

Relevé en lecture seule : les trois cartes ont chacune un seul
site `0x8B`, sans erreur de compagnon ni de balayage. Les candidats
ci-dessous sont des racines `Entities/F` résolues, de corps
`0x0D, opérande partagé, 0x00, 0xFF` ; les positions sont celles
des records dans le repère logique, pas des preuves d'accès au pad.

| Carte | Racines du panneau (entrée, PC, nœud) | Producteur et prérequis mesurés statiquement |
|---|---|---|
| 9 — `Overworld 2,0-9` | `4/F:129 @152 → Shared_S029`, `5/F:130 @156 → Shared_S028`, `6/F:131 @160 → Shared_S030` | Bloc 22 à `(852,600,160)`, `C:150 @96`, attaque à `@102`, `0x8B @121` vers le cœur record 23. Volume d'origine `(816,576,48)`, dimensions `(72,48,72)` ; paliers à Z=48 et 64 et bord à Z=112 au sud du volume. Autre racine : `MapEvents/0/B:129 @64` (5 racines au total). |
| 20 — `Overworld 4,3-20` | `5/F:129 @664 → Shared_S045`, `6/F:130 @668 → Shared_S046`, `7/F:131 @672 → Shared_S047` | Bloc 1 à `(1140,696,160)`, `C:129 @608`, attaque à `@614`, `0x8B @633` vers l'herbe record 2. Volume d'origine `(1104,672,208)`, dimensions `(72,48,72)` ; ruptures de hauteur et cellules bloquantes autour du volume. Autres racines : `MapEvents/0..3/B:129..132 @28/168/548/576` (8 racines au total). |
| 407 — `Coast-407` | Ouest : `0/F:129 @212 → Shared_S034` à `(180,344,96)` ; est : `1/F:130 @216 → Shared_S019` à `(924,552,96)` | Bloc 8 à `(420,504,160)`, `C:136 @160`, attaque à `@162`, `0x8B @181` vers les 5 Gildas record 9. Volume d'origine `(432,512,96)`, dimensions `(120,48,120)` ; bande à Z=96 pour lancer et reculer par l'ouest, et approche à Z=96 au sud du panneau ouest. Autre racine : `MapEvents/0/B:129 @36` (4 racines au total). |

Les trois prédicats attendent le type d'attaque 3 (bombe, masque
`0x0808`) ; 9 et 20 ont en plus un `0x62` avant cette attente.
**Périmètre retenu avant essai :** seulement 407, panneau ouest
record 0. Le terrain à même hauteur pour le lancer et la retraite,
le record 9 distinct et de même famille que les Gildas de la carte
4, et l'approche sud du panneau permettent de reprendre le banc
sans contourner la physique. Les cartes 9 et 20 et le panneau est de
407 n'ont pas été rejoués.

[`CoastSignQualificationTests`](../Alundra.Tests/Arcs/CoastSignQualificationTests.cs)
charge la vraie scène dans `ArcRun` avec contrôleur, préfabriqués
et terrain de l'export. Le banc fournit une arrivée `(156,380,96)`,
aucun flag et l'objet virtuel `0x23` équipé pour le lancer. Il
repositionne le héros au sud du panneau pour chaque approche, puis
à `(390,520,96)` pour le lancer. Le trajet entre ces poses n'est
pas exercé. Depuis la pose du lancer, la direction droite,
Cercle, Carré avec la droite maintenue puis 60 ticks à gauche
passent par le vrai pad comme dans le banc de la carte 4 ; aucun
repositionnement n'intervient jusqu'à la fin du relais.

- La bombe quitte les mains à `(397,520,132)` et explose d'elle-même
  à `(431,520,96)`. À la frame 338, sa boîte à `(423,516,96)`
  recouvre le volume : `0x95 @162` donne `1`. Le test vérifie
  l'éligibilité de cette seule bombe et la secousse `0x8E/0x8F`
  dans la trace.
- Le bloc engendre le record 9 (`0x8B @181`, frame 363) à
  `(420,504,160)`, avec le bloc pour parent et la projection
  chargée. `0x5B/0x5E` donnent l'animation et l'impulsion ;
  `0x8D @200` réussit à la frame 391 à `(340,514,96)`, puis
  `0x59/0xFF` remettent le record 9 au repos et terminent le C.
  Le héros a reculé jusqu'à `(297,520,96)` et ne l'a pas collecté.
- Le panneau ouest est sélectionné après collision avec le record
  0 et un nouvel appui sur Carré avant le relais (frame 10), après
  sa fin (402) et au rechargement reconstruit (10). Chaque prise
  exécute `F @212/215`, ouvre la page compilée de `Shared_S034`
  en `MenuOpen` sans rotation, puis ferme au pad et rend le contrôle
  sans réouverture. Aucun F ne part pendant le lancer/relais.
  Au rechargement, sans bombe près du volume, les **403** appels
  observés de `0x95` restent faux, sans création du record 9.

Aucun déclenchement, résultat, record ou F n'a été injecté. Le
test ne valide ni le trajet continu, ni un véritable aller-retour,
ni la collecte, la persistance ou le rendu en jeu.

```powershell
# $export désigne la racine absolue autorisée, en lecture seule.
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
foreach ($id in 9, 20, 407) {
    $raw = dotnet run --no-build --project .\tools\AlundraEventTranslator -- --census $export $id
    if ($LASTEXITCODE) { throw "Recensement échoué : $id" }
    $map = ($raw | Out-String | ConvertFrom-Json).Maps[0]
    $map.References | ForEach-Object { '{0}/{1}/{2}:{3} @{4}' -f $_.Layer, $_.Record, $_.Entry.Slot, $_.Entry.Byte, $_.Entry.Offset }
    $map.UnprovenSites | Select-Object SourceSlot, SourceByte, Pc, Opcode, Record
}
$filter = 'FullyQualifiedName~CoastSignQualificationTests|FullyQualifiedName~Overworld4SignQualificationTests|FullyQualifiedName~BombRockMap10ArcTests|FullyQualifiedName~LiftableBreakProductionTests.P3_TheTypesAtRestOfARealMap|FullyQualifiedName~HitOpcodesTests|FullyQualifiedName~ImmediateLocalDialogueTests|FullyQualifiedName~SharedMenuSpawnQualificationTests|FullyQualifiedName~InoaNightChestQualificationTests'
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" --filter $filter --logger 'console;verbosity=detailed'
```

Le build solution et les **400 tests ciblés** passent, dont le
nouveau parcours et le différentiel de la carte 4 avec le même
banc de lancer.

**Recette en jeu en attente (🧪).** Rejoindre à pied le panneau
ouest, le lire et le fermer, puis rejoindre la bande au sud du
bloc. Lancer vers l'est et reculer ; relever déclenchement,
retombée, collecte éventuelle, nouvelle lecture et état après
avoir quitté puis rejoint la carte par une vraie transition.
Aucun port : 19 natifs sur 56 et 37 exclusions inchangés, dont
242 et les deux panneaux de 407.

## T2.2.58 : différentiel natif/legacy du panneau ouest de 407

Deux builds du dispatch réel ont rejoué le
[test sur export](../Alundra.Tests/Arcs/CoastSignQualificationTests.cs).
Seul `407/Entities/0/F:129 → Shared_S034` (opérande partagé
`0x22`, mode 0 sans rotation) a été activé temporairement dans le
second build. La variable d'attente ne change que les assertions
du test ; aucun crochet ni changement du dispatch livré.

- Les trois collisions au pad sélectionnent le panneau ouest
  record 0 aux frames 10, 402 et 10 (revisite reconstruite).
  La même page s'ouvre en `MenuOpen` plutôt qu'en `MessageBox`,
  sans changement de direction, se ferme au pad et rend le
  contrôle sans réouverture. Le legacy exécute `0x0D @212`
  et `0xFF @215` à chacune de ces prises ; le natif n'émet
  aucune trace F à ces ticks. Toute trace du F cible hors
  des prises échoue.
- `MapEvents/0/B:129` partage l'octet de racine `0x81` avec
  `F:129`, pas son opérande de dialogue `0x22`. Il reste
  interprété dans les deux builds, avec `0x37 @36` vérifié
  aux deux chargements. Les empreintes conservent toutes les
  instructions, leur ordre et leurs ticks, hors du seul F
  ouest aux trois prises déjà vérifiées.
- Le lancer réel, la retraite au pad, les poses, la boîte
  d'attaque, les états, animations et secousses du relais
  concordent : `C:136` détecte l'explosion par `0x95` à 338,
  crée le record 9 par `0x8B` à 363, puis termine après la
  retombée à 391. Le témoin sans bombe conserve ses 403
  résultats faux et aucune naissance. Le contrôle et
  l'ouverture du dialogue sont comparés frame par frame.

La comparaison historique utilisait deux builds et une variable
d'attente pour les assertions. Sur la branche actuelle, rejouer
le [différentiel permanent de T2.2.59](#t2259--seul-le-f-du-panneau-ouest-de-407-devient-natif)
sans éditer le sélecteur ni fixer de variable d'attente.

Empreintes identiques observées dans les deux builds historiques :

```text
map407-first=014DA713673FEDFFD73C3E8904128091B65AD806FBE88CB5F5E6AFCF0B8CDEA5
map407-revisit=4D8D3D4A1E7CDAC8E57E6028CAF814E7080A79BEA0C8FB89BD0A70D80FCAFFE8
```

Après retrait, le build et les **400 tests ciblés** passent.
Forcer l'attente native sur ce binaire échoue sur `0x0D @212`
et `0xFF @215`, comme prévu.

**Limites et suite.** Arrivée, repositionnements et revisite sont
reconstruits. Trajet continu, collecte, persistance, rendu et audio
restent à vérifier en jeu (🧪). Le résultat justifie de proposer
séparément le port du **seul** `407/Entities/0/F:129`, avec un
différentiel permanent. Le panneau est, 9, 20 et 242 sont inchangés :
19 natifs sur 56, 37 exclusions.

## T2.2.59 : seul le F du panneau ouest de 407 devient natif

Seul `407/Entities/0/F:129 → Shared_S034` rejoint le sélecteur :
opérande partagé `0x22`, mode 0 sans rotation. Aucun B/C ni autre
F n'est porté. Sur l'export complet (483 cartes), le recomptage
des racines partagées décrit en T2.2.56 donne **20 natifs sur 56**
et **36 exclusions exactes**, tuples et opérandes compris.
`407/Entities/1/F:130` (panneau est), les six racines candidates
des cartes 9 et 20 et `242/Entities/4/F:131` restent interprétés.

### Rejouer le différentiel de 407 dans un seul build

Reprendre `$export` de T2.2.57, en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~CoastSignQualificationTests.Map407NativeWestSignMatchesLegacyAroundTheBombRelayAndOnRevisit'
```

Le test relance le même scénario avec le vrai dispatch par
défaut et avec la famille désactivée avant le premier tick via
`ArcRun.ConfigureImmediateDialogueDispatch`. Il exige `0x0D @212`
et `0xFF @215` aux trois prises legacy, et aucune trace F aux
trois prises natives. Seul ce F cible à ces ticks est exclu de la
comparaison directe des traces ordonnées. `B:129`, qui partage
l'octet `0x81`, demeure interprété avec `0x37 @36` aux deux
chargements et reste dans la comparaison.

Les trois prises physiques conservent le record 0, la page,
`MenuOpen` plutôt que `MessageBox`, la direction et la fermeture
au pad avec restitution du contrôle. Le lancer et la retraite,
`C:136` et la détection `0x95` à 338, la naissance du record 9
par `0x8B` à 363 et sa retombée à 391 concordent. Les 403
prédicats du témoin au rechargement reconstruit restent faux,
sans naissance. Le build et les **399 tests ciblés** du filtre
T2.2.57 passent.

**Recette en jeu en attente (🧪).** Rejouer le trajet continu
depuis une entrée réelle, lire et fermer le panneau ouest avant
et après le lancer et la retraite, vérifier la collecte puis
quitter et revenir par une vraie transition. Relever l'état au
retour et après rechargement ; le harnais ne prouve ni le trajet
complet, ni la persistance, ni la collecte ou le rendu en jeu.

**Panneau est : lot de qualification distinct possible sans
lancer le jeu, pas encore qualifié.** `407/Entities/1/F:130`
est un panneau générique de type 254 à `(924,552,96)`, avec le
corps `0D 13 00 FF` au PC 216, le nœud source `Shared_S019` et
la clé `line:Shared_S019_p0` dans l'asset compilé. Les cellules
38–39 / 34–35 sont à Z=96, sans bits de blocage ni propriété
de sol particulière. Une pose fournie au sud, par exemple
`(928,570,96)`, permet de tenter une approche nord au pad avec
le contrôleur existant. Vérifier en premier la collision puis
le latch du **record 1** avec Carré, et `F @216/219` interprété ;
seulement ensuite rejouer ces prises avant/après le relais
et à la revisite, avec le même témoin sans naissance. La marche
entre les deux zones et le contact à cette pose ne sont pas
démontrés par les cellules exportées. Aucun test de parcours
ni activation du panneau est dans ce lot.

## T2.2.60 : qualification au pad du panneau est de 407

Sur l'export autorisé, le record 1 est un panneau de type 254 à
`(924,552,96)`. Sa racine `F:130` mène au PC 216 et au corps
`0D 13 00 FF` (opérande partagé `0x13`, mode 0 sans rotation).
Le test vérifie `Shared_S019` dans la source et le programme Yarn
compilé, et tire la page attendue de `line:Shared_S019_p0`.
Le dispatch du monde est celui par défaut : le panneau ouest
reste natif et le panneau est reste interprété.

Depuis la pose **fournie** `(928,570,96)`, le pad Haut déplace le
héros jusqu'à `(928,567,96)` en trois ticks. Le compteur de blocage
augmente et l'entité de collision est le **record 1**. Le front de
Carré verrouille ce même record, sans redirection vers une autre
entité logique, et déclenche précisément `0x0D @216` puis
`0xFF @219` au slot F. Les trois prises donnent la même page et
exactement `MenuOpen` (pas `MessageBox`), sans changement de
direction du panneau (0). Le pad ferme le dialogue ; le tick
suivant confirme le contrôle à zéro sans réouverture.

| Prise au panneau est | Tick de Carré et de F | Dialogue fermé | Contrôle libre vérifié |
|---|---:|---:|---:|
| Avant le lancer | 3 | 122 | 123 |
| Après la fin de `C:136` | 442 | 561 | 562 |
| Revisite reconstruite, sans lancer | 3 | 122 | 123 |

Entre les deux premières prises, le harnais place le héros à
`(390,520,96)` et fournit la bombe virtuelle `0x23`. Le pad
effectue la prise, le lancer à l'est et la retraite vers
`(297,520,96)`. La bombe est relâchée à `(397,520,132)` et
explose à `(431,520,96)`. Le `C:136` du record 8 détecte
l'explosion avec `0x95 @162` au tick 385. Il crée le record 9
avec `0x8B @181` au tick 410 à `(420,504,160)`. Après l'impulsion
`0x5E @195`, `0x8D @200` valide la retombée au tick 438 à
`(340,514,96)` et le script se termine au PC 208. Le même record est
toujours présent après la deuxième lecture, sans hausse de la
bourse au cours du relais. Aucune collision, instruction F ou
naissance n'est injectée. Sur la revisite, le héros est aussi
positionné au point de lancer, mais sans bombe : 403 évaluations
fausses du prédicat, aucune naissance. `B:129` reste tracé et le
différentiel permanent du panneau ouest reste couvert.

Reprendre `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~CoastSignQualificationTests' --logger 'console;verbosity=detailed'
```

Le build et les **400 tests ciblés** du filtre T2.2.57 passent.
Les 20 natifs sur 56 et les 36 exclusions de T2.2.59 ne
changent pas ; aucun port et aucun changement sur 9, 20 ou 242.
Le replay permet de proposer un **différentiel séparé**, avec
activation temporaire du seul `407/Entities/1/F:130` puis retrait.

**Recette en jeu en attente (🧪).** Les déplacements au pad sont
mesurés localement, pas le trajet continu depuis l'entrée, entre
le panneau et le relais, ni à travers une transition. La revisite
recrée la scène sans sauvegarde. En jeu, relever le chemin depuis
l'entrée, la lecture et la fermeture du panneau est avant et
après le lancer, puis la collecte et l'état après une vraie
sortie et un retour. Le harnais ne prouve ni la collecte, ni
la persistance, ni le rendu. Aucun jeu ou éditeur n'a été lancé.

## T2.2.61 : différentiel natif/legacy du panneau est de 407

Deux builds du dispatch réel rejouent le scénario de T2.2.60
sur le même export en lecture seule. La famille est activée par
défaut dans les deux builds : seul `407/Entities/1/F:130 →
Shared_S019` (`0x13`, mode 0 sans rotation) change de dispatch.
Le panneau ouest reste natif et son différentiel permanent passe
dans les deux builds.

Les trois approches depuis `(928,570,96)` atteignent le record 1
en trois ticks de Haut. Carré sélectionne ce record aux ticks
3, 442 et 3 (revisite). La page est identique, la direction
reste à 0, `MenuOpen` est distinct de `MessageBox` et le pad
ferme le dialogue aux ticks 122, 561 et 122, avec le contrôle
libre vérifié au tick suivant. L'interpréteur trace `0x0D @216`
et `0xFF @219` à chacune de ces prises. Le natif ne trace aucun
F à ces ticks. Le test refuse aussi toute trace du F cible
hors des prises.

Les empreintes SHA-256 couvrent les traces ordonnées avec leurs
ticks, les prises (poses, record, durée d'approche, page,
direction et fermeture), le contrôle et l'ouverture du dialogue
à chaque tick, ainsi que les observations du relais et le témoin.
Seul le slot F du PC de départ 216, aux trois ticks de prise
vérifiés, est retiré de ces empreintes pour le panneau est.
`B:129` (`0x37 @36`), `C:136` et les autres instructions
restent dans la comparaison. Le vrai lancer au pad et la
retraite concordent ; `0x95 @162` détecte l'explosion au
tick 385, `0x8B @181` crée le record 9 au tick 410 et
`0x8D @200` valide sa retombée au tick 438. Sans lancer,
les 403 prédicats du témoin restent faux, sans naissance.

### Rejouer les deux builds historiques en isolant le seul tuple est

Cette procédure s'applique au commit `0443fbfc`, où le tuple est
absent ; sur la branche actuelle, utiliser le différentiel
permanent de [T2.2.62](#t2262--seul-le-f-du-panneau-est-de-407-devient-natif).
Reprendre `$export` de T2.2.57. Le paramètre d'attente 0 ou 1 ne
change que les assertions du test, pas le dispatch du monde.
Mesurer d'abord le legacy :

```powershell
function Measure-EastCoastVisit([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP407_EAST_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~CoastSignQualificationTests' --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay Coast échoué' }
    $run | ForEach-Object {
        if ($_ -match '^\s*(map407-east-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-EastCoastVisit 0)
```

Ajouter temporairement cette ligne au sélecteur partagé de
`Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs`,
après le tuple ouest, sans autre modification :

```csharp
(407, 1, 130) => (0x13, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-EastCoastVisit 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes Coast est différentes ou manquantes'
}
```

Les deux builds ont produit les mêmes empreintes :

```text
map407-east-first=1B8487DB92FA2EA324F3D79B0A0ADAA2B543A7FBBAF4E6ED2334A8F1CA77399F
map407-east-revisit=A138E1978EFA763D44F2CFFB3AF461C6C0DFCCB1B867FCE9C59C9DB8EA86A145
```

Retirer la ligne même si la comparaison échoue, puis reconstruire
et relancer le filtre de régression de T2.2.57, sans variable
d'attente. Après retrait, demander le natif sur le test est seul
échoue sur `0x0D @216` et `0xFF @219`, ce qui confirme le retour
au legacy. Le build et les **400 tests ciblés** passent.
Les 20 natifs sur 56 et les 36 exclusions restent inchangés,
comme 9, 20 et 242. Aucun crochet de production n'est ajouté.

**Limites et suite.** Les positions de départ et de lancer sont
fournies ; le contact, le lancer et la retraite sont exercés au
pad. La revisite est une scène reconstruite, pas une transition
ni un rechargement de sauvegarde. Le trajet continu, la collecte,
la persistance et le rendu restent à vérifier en jeu (🧪).
Le résultat justifie de proposer séparément le port du seul
`407/Entities/1/F:130` avec un différentiel permanent.

## T2.2.62 : seul le F du panneau est de 407 devient natif

Seul `407/Entities/1/F:130 → Shared_S019` rejoint le sélecteur
(opérande partagé `0x13`, mode 0 sans rotation).
Sur les 483 cartes de l'export, le rapprochement décrit en
T2.2.56 confirme **21 natifs sur 56 et 35 exclusions exactes**,
tuples et opérandes compris. Aucun B/C ni autre F n'est porté ;
les cartes 9, 20 et 242 restent interprétées pour les entrées
recensées dans ce lot.

### Rejouer les deux différentiels de 407 dans un seul build

Reprendre `$export` de T2.2.57, en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~CoastSignQualificationTests' --logger 'console;verbosity=detailed'
```

Le banc utilise le vrai dispatch par défaut puis désactive
**toute la famille d'ouvertures immédiates** via
`ArcRun.ConfigureImmediateDialogueDispatch`, avant le premier
tick du cas legacy. Il n'y a plus de variable d'attente ni de
montage à deux builds. Les visites est ne sollicitent pas
l'ouest : la trace brute est vérifiée sans `F @212` avant
filtrage, y compris côté legacy. Le panneau ouest reste natif
par défaut et son différentiel dédié passe.

La comparaison directe conserve l'ordre et les ticks des traces,
hors du seul `F:130 @216` aux prises est (ticks 3, 442 et 3) :
`0x0D @216` et `0xFF @219` en legacy, aucune trace F en natif.
`B:129 @36` et le `C:136` du record 8 restent comparés. Les
prises au pad sélectionnent le record 1 après trois ticks de
Haut, affichent la même page en `MenuOpen` plutôt qu'en
`MessageBox`, conservent la direction et rendent le contrôle
aux ticks 123, 562 et 123 après fermeture au pad. Le lancer et
la retraite concordent, comme la détection au tick 385, la
naissance du record 9 au tick 410 et sa retombée au tick 438.
Le témoin sans lancer conserve 403 prédicats faux, sans naissance.
Le build et les **399 tests ciblés** du filtre T2.2.57 passent.

**Recette en jeu en attente (🧪).** Le harnais fournit les
poses de départ et de lancer et reconstruit la revisite.
Vérifier en jeu le trajet continu depuis une vraie entrée, les
trois lectures et fermetures, la collecte après le relais,
l'état après transition puis rechargement, et le rendu. Le
harnais ne valide pas ces trajets, la collecte, la persistance
ni le rendu. Aucun jeu ou éditeur n'a été lancé.

### Suite possible sur 9 ou 20, d'après T2.2.57

**9 est le meilleur candidat à une qualification bornée au pad,
pas un parcours déjà qualifié.** Les paliers Z=48 et 64 offrent
des hauteurs compatibles avec le volume d'attaque de
`Entities/22/C:150` (Z=48 à 120). Premier obstacle : trouver une
pose accessible puis un lancer et une retraite au pad qui
évitent le bord sud à Z=112 tout en amenant la boîte d'explosion
dans le volume. Mesurer d'abord le passage de `0x62` et le
prédicat à `@102`, avant de suivre le cœur du record 23
(`0x8B @121`) et d'essayer un seul des trois panneaux.

**20 reste moins étayée.** Son volume démarre à Z=208 et des
ruptures de hauteur et cellules bloquantes l'entourent. Le
premier obstacle est d'établir une pose de lancer accessible et
une trajectoire dont l'explosion atteint ce volume, avant de
chercher le prédicat à `@614` et la naissance du record 2.
Aucune approche au pad ni activation de 9 ou 20 dans ce lot.

## T2.2.63 : relais du cœur et prise du panneau 4 de la carte 9

**Choix avant essai.** Seul `9/Entities/4/F:129 @152 → Shared_S029`
est retenu : c'est le panneau le plus proche du relais et ses
cellules d'approche sud sont à Z=48, sans blocage ni propriété
de sol particulière. Le centre logique du record 4 est
`(732,472,48)` ; le test vérifie le corps `0D 1D 00 FF` (mode 0
sans rotation), le nœud Yarn source et compilé et sa première
page. Les panneaux 5 et 6 ne sont pas essayés.

Sur l'export autorisé en lecture seule, `ArcRun` charge la vraie
scène, le terrain, les préfabriqués et le contrôleur. Le banc
fournit les poses `(724,490,48)` pour les prises et `(794,584,48)`
pour le lancer, sans flag fourni ni trajet d'arrivée exercé. Depuis
cette seconde pose (rangée 36), le banc équipe la bombe virtuelle
`0x23`, puis utilise Droite, Cercle et Carré pour la prise et le
lancer du jeu, au nord du bord Z=112. Le héros recule de
`(800,584,48)` à `(778,584,48)` en 60 ticks à gauche, puis
avance de 28 ticks au nord jusqu'à `(778,539,48)`, sur le même
palier. Aucun repositionnement entre le lancer et la fin du C.

| Événement du relais | Mesure |
|---|---|
| `0x62 @98`, puis premier `0x95 @102` de `Entities/22/C:150` | Tick 2 ; le test vérifie aussi cet ordre au tick de détection. |
| Relâchement et expiration de la bombe | Relâchée à `(801,584,84)` ; mèche expirée à `(835,584,48)` au tick 321. |
| Prédicat d'attaque vrai | Tick 338 ; boîte `(827,580,48)` dans le volume `(816,576,48)` de dimensions `(72,48,72)`, masque `0x0808`, type 3. |
| `0x8B @121`, puis impulsion `0x5E @135` | Record 23 (cœur moyen, type 115) né au tick 363 à `(852,600,112)`, parenté au bloc ; animation de vol et force verticale positive. |
| `0x8D @140`, `0x59 @145`, puis `0xFF @148` | Retombée à `(777,579,48)` et fin de C au tick 391 ; le cœur reste présent au repos, non collecté. La santé du héros passe de 10 à 9 : cette retraite n'est pas indemne. |

**Premier écart observé :** avec seulement la retraite ouest,
la naissance et l'impulsion se produisent mais le cœur se
stabilise à `(780,600,70)` au-dessus du terrain Z=48, près du
héros `(778,606,48)`. Il est toujours normal et sélectionné par
`0x89`, mais `0x8D` reste faux : la boucle revient à `0x00 @139`
jusqu'à la borne de 1 800 ticks. Le même lancer suivi du pas
latéral au nord, sans téléportation ni injection, laisse le
cœur retomber. En jeu, relever les poses du héros et du cœur,
la hauteur du terrain et le résultat de `0x8D` si la retraite
ouest seule ne termine pas le relais.

Avant le lancer, après la fin de C et à la revisite reconstruite,
trois ticks de Haut produisent le contact avec le record 4 à
`(724,487,48)`. Carré sélectionne ce record aux ticks 3, 395 et
3, avec `0x0D @152` puis `0xFF @155`. Les trois prises affichent
la même page `Shared_S029` en `MenuOpen` plutôt qu'en `MessageBox`,
sans changer la direction (0). Le pad ferme le dialogue aux
ticks 75, 467 et 75 ; le contrôle est libre au tick suivant.
`B:129 @64` reste tracé et aucun autre F n'est sollicité.
À la revisite, le banc reprend la pose de lancer sans bombe :
403 évaluations fausses de `0x95`, aucune naissance.

Reprendre `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
```

Le build et les **400 tests ciblés** passent (filtre T2.2.57
complété par ce banc). Le replay justifie un **différentiel distinct** du seul
`9/Entities/4/F:129` par activation temporaire. Aucun port ici :
les trois F de 9 et les références de 20, 242 et 407 restent
inchangés.

**Recette en jeu en attente (🧪).** Rejouer le chemin continu
depuis une entrée réelle, les prises avant et après le lancer,
la collecte du cœur puis une vraie sortie et un retour. La
revisite du harnais ne prouve ni transition, ni persistance, ni
rendu. Aucun déclenchement, cœur ou F injecté ; aucun jeu ni
éditeur lancé.

## T2.2.64 : différentiel natif/legacy du panneau 4 de la carte 9

Deux builds du vrai dispatch rejouent T2.2.63 sur le même export
en lecture seule. La famille est activée par défaut des deux
côtés. Seul `9/Entities/4/F:129 → Shared_S029` (opérande partagé
`0x1D`, mode 0 sans rotation) est activé dans le second build,
puis retiré. Les autres panneaux de 9, les cartes 20, 242 et 407
et leurs sélections ne changent pas.

Les trois prises du record 4 concordent : trois ticks de Haut
pour le contact à `(724,487,48)`, Carré aux ticks 3, 395 et 3,
même page `Shared_S029`, `MenuOpen` plutôt que `MessageBox` et
direction inchangée (0). Le pad ferme le dialogue aux ticks
75, 467 et 75 ; le contrôle est libre au tick suivant. Le test
exige exactement `0x0D @152` et `0xFF @155` aux prises legacy,
aucune trace F aux prises natives et aucun F en dehors des
prises. Il ne retire de la comparaison que le slot F de racine
152 à ces ticks. `MapEvents/0/B:129`, qui partage l'octet `0x81`
mais pas le slot, garde `0x55 @64` dans les deux visites et dans
les deux builds.

Avec la même retraite de 60 ticks à l'ouest puis 28 ticks au
nord, les poses, `0x62 @98`, puis `0x95 @102` vrai au tick
338, la naissance du record 23 au tick 363 et sa retombée et
la fin de `C:150` au tick 391 concordent. Les deux builds
perdent exactement un PV (10 → 9) dans le relais. Les empreintes
comparent les traces ordonnées avec leurs ticks, les prises et
poses, les états du relais, le contrôle, l'ouverture du dialogue
et les PV à chaque tick, ainsi que les 403 évaluations fausses
du témoin sans naissance.

### Rejouer les deux builds historiques sans livrer le tuple

Cette procédure s'applique au commit `7aa4f5f4`, où le tuple
est absent. Sur la branche actuelle, utiliser le différentiel
permanent de [T2.2.65](#t2265--seul-le-f-du-panneau-4-de-la-carte-9-devient-natif).
Reprendre `$export` de T2.2.57. La variable d'attente 0 ou 1 ne
change que les assertions du test. Mesurer d'abord le legacy :

```powershell
function Measure-Map9SignVisit([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP9_SIGN_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay de la carte 9 échoué' }
    $run | ForEach-Object {
        if ($_ -match '^\s*(map9-sign-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-Map9SignVisit 0)
```

Ajouter temporairement cette ligne au sélecteur partagé de
`Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs`,
après le tuple de la carte 4 :

```csharp
(9, 4, 129) => (0x1d, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map9SignVisit 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du panneau de la carte 9 différentes ou manquantes'
}
```

Empreintes identiques mesurées dans les deux builds :

```text
map9-sign-first=5A5D86B7F95E40B0109891928B705E5F0E433231D59662CD871C99D8AA44A705
map9-sign-revisit=129C5A43923FA6B6BE68F33C527E20FFF44B4764B85787F8DC03BF760DF7724D
```

Retirer la ligne même si la comparaison échoue, puis reconstruire
et relancer le filtre de T2.2.57 complété par
`Overworld9SignQualificationTests`, sans variable d'attente.
Après retrait, demander le natif sur le test de la carte 9
échoue bien sur `0x0D @152` et `0xFF @155`. Le build et les
**400 tests ciblés** passent ; aucun crochet de production
n'est ajouté. Le port du seul F du panneau 4 est proposé
séparément avec un différentiel permanent.

**Recette en jeu en attente (🧪).** Les poses sont fournies, la
revisite est reconstruite et le trajet continu, les transitions,
la collecte, la persistance et le rendu restent à vérifier.
La retraite ouest seule n'est pas qualifiée et son blocage en
harnais n'est pas un bug confirmé en jeu. Si le cœur reste
suspendu, capturer dès la naissance les entrées de retraite et
les positions du héros et du cœur, la hauteur du terrain et
du sol de collision, l'état et la vitesse verticale du cœur
et, si disponible, le résultat de `0x8D @140` et le retour à
`0x00 @139`. Comparer au parcours avec retraite nord, sans
déplacer artificiellement le héros ni le cœur.

## T2.2.65 : seul le F du panneau 4 de la carte 9 devient natif

Seul `9/Entities/4/F:129 → Shared_S029` rejoint le sélecteur
(opérande partagé `0x1D`, mode 0 sans rotation).
Sur les 483 cartes de l'export, le rapprochement décrit en
T2.2.56 confirme **22 natifs sur 56 et 34 exclusions exactes**,
tuples et opérandes compris. Aucun B/C ni autre F n'est porté ;
les panneaux 5 et 6 de la carte 9 et les références des cartes
20, 242 et 407 sont inchangés.

### Rejouer le différentiel permanent dans un seul build

Reprendre `$export` de T2.2.57, en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld9SignQualificationTests.Map9NativeSignMatchesLegacyAroundTheHeartRelayAndOnRevisit' `
    --logger 'console;verbosity=detailed'
```

Le banc utilise le vrai dispatch par défaut et, pour le cas
legacy, désactive la famille via
`ArcRun.ConfigureImmediateDialogueDispatch` avant le premier
tick. Aucun autre F n'est sollicité. Pas de variable d'attente
ni de nouveau crochet de production. La comparaison directe ne
retire que le F de racine 152 aux ticks 3, 395 et 3 : `0x0D @152`
et `0xFF @155` sont exigés en legacy et toute trace F est
interdite en natif. `B:129 @64` reste tracé et comparé, même
s'il partage l'octet `0x81`.

Les trois prises du record 4 conservent la page, `MenuOpen`
plutôt que `MessageBox`, la direction et la fermeture au pad,
avec contrôle libre aux ticks 76, 468 et 76. Les traces
ordonnées et leurs ticks, le lancer, les 60 ticks de retraite à
l'ouest puis 28 au nord, `0x62 @98`, la détection au tick 338, la
naissance du cœur au tick 363 et sa retombée et la fin de
`C:150` au tick 391 concordent. Les PV passent de 10 à 9 dans
les deux modes ; à la revisite, le témoin garde 403 évaluations
fausses sans naissance. Le build et les **399 tests ciblés**
du filtre T2.2.57 complété par le banc de la carte 9 passent.

**Recette en jeu en attente (🧪).** Les poses sont fournies et
la revisite reconstruite ; la marche continue, les transitions,
la collecte, la persistance et le rendu restent à contrôler.
La retraite ouest seule n'est pas qualifiée et son écart en
harnais n'est pas un bug confirmé en jeu. Si le cœur reste
suspendu, reprendre la capture de T2.2.64 : entrées de retraite,
poses du héros et du cœur, terrain et sol de collision, état et
vitesse verticale du cœur et, si disponibles, résultat de
`0x8D @140` et retour à `0x00 @139`.

**Un seul candidat statique pour un prochain lot :** le panneau
`9/Entities/5/F:130 @156 → Shared_S028` a son centre logique
à `(300,760,48)` et le corps `0D 1C 00 FF`. Une pose fournie
à `(304,778,48)` permet de tenter Haut dans la colonne 12, des
rangées 48 à 47 : les deux cellules sont à Z=48, sans blocage
ni propriété de sol. La cellule voisine en colonne 11, rangée
47, est bloquante à Z=112 ; l'approche proposée reste à l'est.
Le contact, le latch du record 5 et la trace `F @156/159`
restent à mesurer avant tout replay du relais avec ce panneau.
Ni le record 5 ni le record 6 n'a été exercé ou activé.

## T2.2.66 : qualification au pad du panneau 5 de la carte 9

Sur l'export autorisé, le panneau de type 254 est au centre
logique `(300,760,48)`. Sa racine `9/Entities/5/F:130 @156`
a le corps `0D 1C 00 FF` (opérande partagé `0x1C`, mode 0 sans
rotation). Le test vérifie `Shared_S028` dans la source et le
programme Yarn compilé, puis lit `line:Shared_S028_p0` pour
comparer la page affichée. Dans le monde par défaut, le panneau 4
reste natif et le panneau 5 reste interprété.

Le premier essai, isolé du relais, part de la pose **fournie**
`(304,778,48)`. Trois ticks de Haut au vrai pad atteignent
`(304,775,48)` : le compteur de blocage augmente et la
collision est attribuée au record 5. Le front de Carré verrouille
le même record sans redirection logique ; le slot F exécute
`0x0D @156` puis `0xFF @159`, sans injection. Les prises du replay
répètent cette approche, affichent la même page en `MenuOpen`
plutôt qu'en `MessageBox`, conservent la direction (0), et
rendent le contrôle sans réouverture au tick suivant la fermeture.

| Prise du panneau 5 | Tick de Carré et de F | Dialogue fermé | Contrôle libre vérifié |
|---|---:|---:|---:|
| Avant le lancer | 3 | 78 | 79 |
| Après la fin de `C:150` | 398 | 473 | 474 |
| Revisite reconstruite, sans lancer | 3 | 78 | 79 |

Le replay réutilise la pose de lancer `(794,584,48)`, la bombe
virtuelle `0x23`, le vrai lancer et les 60 ticks de retraite à
l'ouest. Après la prise du panneau 5, il faut distinguer les
deux montages : avec les 28 ticks au nord du panneau 4, le
héros est encore à 10 PV à l'expiration de la mèche au tick 324,
et le cœur passe à `FlagToDestroy` à la fin de `C:150`, au
tick 870 près du héros. Ce parcours ne sert pas de preuve du
cycle du cœur conservé. La variante retenue garde les mêmes
poses et le même lancer mais utilise **30 ticks au nord**,
jusqu'à `(778,536,48)`, sans repositionnement pendant le relais.
Le panneau 4 garde ses 28 ticks et son différentiel permanent.

La bombe est relâchée à `(801,584,84)` et sa mèche expire au
tick 324 à `(835,584,48)`. `C:150` passe `0x62 @98` avant
`0x95 @102`, y compris au tick 341 où la boîte `(827,580,48)`
touche le volume. Le cœur record 23 naît par `0x8B @121` au
tick 366 à `(852,600,112)`. L'impulsion précède la retombée à
`(794,561,48)` et la fin de C au tick 394. Le cœur reste au
repos et présent après la seconde lecture ; le héros perd un
PV (10 → 9). `B:129 @64` reste tracé et aucun autre F n'est
sollicité. À la revisite, la pose de lancer est reprise mais
sans bombe : 403 évaluations fausses de `0x95` et aucune naissance.

Reprendre `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
```

Le build et les **400 tests ciblés** du filtre T2.2.57 complété
par le banc de la carte 9 passent. Un **différentiel distinct**
du seul F du panneau 5 est justifié avec la retraite de 30 ticks.
Aucun port ici ; panneau 6 et cartes 20, 242 et 407 inchangés.

**Recette en jeu en attente (🧪).** Les déplacements au pad sont
mesurés localement, pas le trajet continu entre l'entrée, le
panneau et le relais. La revisite est une scène reconstruite :
transition, collecte, persistance et rendu restent à vérifier.
La retraite ouest seule reste non qualifiée ; si le cœur reste
suspendu, reprendre la capture de T2.2.64. Aucun jeu ou
éditeur n'a été lancé.

## T2.2.67 : différentiel natif/legacy du panneau 5 de la carte 9

Sur le même export en lecture seule, deux builds du vrai dispatch rejouent
T2.2.66 avec la famille de dialogues immédiats activée par défaut. Seul
`9/Entities/5/F:130 → Shared_S028` (`0x1C`, mode 0 sans rotation)
est activé dans le second build, puis retiré. Le panneau 4 reste natif et
sa régression distincte à 28 ticks au nord passe dans les deux builds.
Le panneau 6 et les cartes 20, 242 et 407 restent inchangés.

Les trois prises du record 5 concordent : trois ticks de Haut depuis
`(304,778,48)` jusqu'au contact à `(304,775,48)`, latch et sélection avec
Carré aux ticks 3, 398 et 3, même page `Shared_S028`, `MenuOpen` plutôt
que `MessageBox`, direction 0 inchangée. Fermeture au pad aux ticks
78, 473 et 78 ; contrôle libre au tick suivant. Chaque prise exige
`0x0D @156` et `0xFF @159` en legacy et aucune trace F en natif.
Après ces assertions, seules ces traces du F cible aux trois prises
sont retirées de la comparaison. `MapEvents/0/B:129` (`0x55 @64`)
reste tracé dans chaque visite.

Avec 60 ticks à l'ouest puis **30 au nord** pour ce panneau, le relais
`C:150` garde ses ticks : `0x62 @98`, détection par `0x95 @102` au
tick 341, naissance du cœur record 23 au tick 366, retombée à
`(794,561,48)` et fin de C au tick 394. Le cœur est encore présent et
normal après la deuxième lecture ; le héros perd un PV (10 → 9).
À la revisite reconstruite, le témoin sans bombe compte 403 prédicats
faux et aucune naissance. Les empreintes couvrent les traces ordonnées
avec leurs ticks, les prises et poses, les états du relais, le contrôle,
l'ouverture du dialogue et les PV à chaque tick, et le témoin.

### Rejouer les deux builds sans livrer le tuple

Cette procédure historique s'applique à `dbc1c94a`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.68](#t2268--seul-le-f-du-panneau-5-de-la-carte-9-devient-natif).
Reprendre `$export` de T2.2.57. La variable d'attente ne change que les
assertions de test. Mesurer d'abord le legacy :

```powershell
function Measure-Map9Panel5([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP9_PANEL5_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay de la carte 9 échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map9-panel5-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-Map9Panel5 0)
```

Ajouter temporairement cette ligne juste après le tuple du panneau 4
dans `Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(9, 5, 130) => (0x1c, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map9Panel5 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du panneau 5 différentes ou manquantes'
}
```

Empreintes identiques mesurées dans les deux builds :

```text
map9-panel5-first=AD4B54583E2686BE591EE74826C45042A9D14C8B6CBE5F5F72E3DCD2DC2C38FA
map9-panel5-revisit=AE7494A98B7EE978F41CDFA2EFB1F1EF3D2AA7E5AFA2447150094F5F14DC375D
```

Retirer le tuple même en cas d'échec, reconstruire et relancer le filtre
T2.2.57 complété par `Overworld9SignQualificationTests`, sans variable
d'attente. Après retrait, demander le natif échoue bien sur les deux
instructions legacy aux PC 156/159. Le build et les **400 tests ciblés**
passent sans la variable. Aucun crochet de production n'est ajouté ;
le port du seul F du panneau 5 est proposé séparément.

**Recette en jeu en attente (🧪).** Les déplacements au pad partent de
poses fournies ; ni le trajet continu, ni la transition réelle, la collecte,
la persistance ou le rendu ne sont qualifiés. La retraite ouest seule
reste non qualifiée, sans bug confirmé en jeu. Si le cœur reste suspendu,
reprendre la [capture de T2.2.64](#t2264--différentiel-natiflegacy-du-panneau-4-de-la-carte-9)
et comparer à la retraite nord de **30 ticks** du panneau 5 sans
repositionnement pendant le relais. Aucun jeu ni éditeur lancé.

## T2.2.68 : seul le F du panneau 5 de la carte 9 devient natif

Seul `9/Entities/5/F:130 → Shared_S028` rejoint le sélecteur
(opérande `0x1C`, mode 0 sans rotation). Le rapprochement de
T2.2.56 sur les 483 cartes confirme **23 natifs sur 56 et 33
exclusions exactes**, tuples et opérandes compris. Aucun B/C ni
autre F n'est porté. Le panneau 6 et les cartes 20, 242 et 407
gardent leur dispatch.

### Rejouer les différentiels permanents dans un seul build

Reprendre `$export` de T2.2.57, en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
```

Le test utilise le vrai dispatch par défaut et désactive la famille
avant le premier tick des seules visites legacy, via
`ArcRun.ConfigureImmediateDialogueDispatch`. Il n'ajoute ni crochet
de production, ni variable d'attente. Il exige `0x0D @156` et
`0xFF @159` aux trois prises legacy, et l'absence de toute trace F
en natif. La comparaison directe ne retire que le F de racine 156
aux prises ; `B:129 @64` reste tracé et comparé. À chaque tick
du parcours du panneau 5, le test exclut tout contact et tout latch
du panneau 4. Le différentiel du panneau 4 reste distinct, avec
ses 28 ticks au nord.

Les prises du panneau 5 concordent aux ticks 3, 398 et 3 : même page,
`MenuOpen` plutôt que `MessageBox`, direction inchangée, fermeture au
pad aux ticks 78, 473 et 78 et contrôle libre au tick suivant. Après
60 ticks à l'ouest puis **30 au nord**, `C:150` détecte au tick 341 ;
le cœur naît au tick 366, retombe au tick 394 et reste normal après
la seconde lecture. C se termine au tick 394, le héros perd un seul
PV (10 → 9) et le témoin conserve ses 403 prédicats faux sans
naissance. Le build et les **399 tests ciblés** du filtre T2.2.57
complété par le banc de la carte 9 passent.

**Recette en jeu en attente (🧪).** Rejoindre à pied le panneau 5
depuis l'entrée de la carte, le lire et le fermer au pad. Rejoindre
le relais, lancer vers l'est, reculer à l'ouest puis au nord et vérifier
la retombée du cœur et la perte d'un PV. Relire le panneau avant de
collecter le cœur, puis vérifier le panneau et le témoin sans bombe à
la revisite après une vraie transition. Le banc fournit des poses et
reconstruit la revisite : trajet continu, transition, collecte,
persistance et rendu restent à vérifier. La retraite ouest seule reste
non qualifiée et l'écart du harnais n'est pas un bug confirmé en jeu.
Si le cœur reste suspendu, relever les entrées, les poses, la hauteur
du terrain et du sol de collision, l'état et la vitesse verticale du
cœur et, si disponibles, `0x8D @140` et le retour à `0x00 @139` ;
comparer à la retraite nord de 30 ticks sans repositionnement pendant
le relais.

**Panneau 6 : candidat statique, non exercé.** Le corps de
`9/Entities/6/F:131 @160` est `0D 1E 00 FF` (`Shared_S030`) ;
le centre déduit du record est `(924,232,48)`. Depuis une pose fournie
à `(924,250,48)`, Haut traverserait les rangées 15 et 14 de la colonne
38. Dans `AlundraCells`, les deux cellules sont à Z=48, sans blocage
ni propriété de sol ; le bord à l'est est à Z=64 et la rangée 13 au
nord atteint Z=80. Le contact, le latch et la prise restent à mesurer
au pad. Aucun jeu ni éditeur n'a été lancé.

## T2.2.69 : qualification au pad du panneau 6 de la carte 9

Sur l'export en lecture seule, `9/Entities/6/F:131 @160`
contient `0D 1E 00 FF` (mode 0 sans rotation). Le test vérifie
`Shared_S030` dans la source et le programme Yarn compilé, puis
compare la page affichée à `line:Shared_S030_p0`.

Le premier essai, sans relais, confirme l'approche sud : depuis
`(924,250,48)`, trois ticks de Haut donnent le contact à
`(924,247,48)`. Carré sélectionne et verrouille le record 6 sans
injection ; le vrai dispatch par défaut trace `0x0D @160` et
`0xFF @163`. Le panneau reste interprété. Le replay complet retrouve
ces deux instructions aux trois prises, aux ticks 3, 375 et 3
(avant/après `C:150`, puis à la revisite reconstruite), et aucun
autre F. Même page, direction 0 inchangée, `MenuOpen` plutôt que
`MessageBox`, fermeture au pad aux ticks 55, 427 et 55, contrôle
libre au tick suivant. `B:129 @64` reste tracé.

Après la première lecture, le banc fournit la pose `(794,584,48)`.
Le lancer au pad libère la bombe à `(801,584,84)` ; 60 ticks à
l'ouest puis 30 au nord amènent le héros à `(778,536,48)` avant
l'explosion. Sans repositionnement pendant le relais, la mèche expire
au tick 301 à `(835,584,48)`. `C:150` exécute `0x62 @98`, puis
`0x95 @102` détecte au tick 318. Le cœur record 23 naît au tick 343
à `(852,600,112)`. Après l'impulsion, il retombe à `(794,561,48)` ;
le test du sol et la fin de C ont lieu au tick 371. Le héros finit à
`(771,536,48)` et ses PV passent de 10 à 9. Le cœur reste présent
et normal après la seconde lecture. Mesurés pour le panneau 6, ces
ticks ne sont pas ceux des panneaux 4 et 5. À la revisite sans bombe,
403 prédicats restent faux et aucun cœur ne naît.

Reprendre `$export` de T2.2.57 :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
```

Le build et les **400 tests ciblés** du filtre T2.2.57 complété
par le banc de la carte 9 passent. Le panneau 4 reste natif avec
son différentiel à 28 ticks au nord,
et le panneau 5 avec le sien à 30 ticks. Aucun port ici ; les
cartes 20, 242 et 407 sont inchangées. Ce replay justifie un
**différentiel distinct** du seul F du panneau 6 avant tout port.

**Recette en jeu en attente (🧪).** Les déplacements au pad sont
locaux, depuis des poses fournies pour lire le panneau et lancer la
bombe. La revisite est reconstruite : trajet continu, transition,
collecte, persistance et rendu restent à vérifier. La retraite ouest
seule reste non qualifiée ; si le cœur reste suspendu, reprendre la
[capture de T2.2.64](#t2264--différentiel-natiflegacy-du-panneau-4-de-la-carte-9)
et la comparer à la retraite nord mesurée ici sans déplacer le héros
ni le cœur pendant le relais. Aucun jeu ni éditeur lancé.

## T2.2.70 : différentiel natif/legacy du panneau 6 de la carte 9

Deux builds du vrai dispatch rejouent T2.2.69 sur le même export
en lecture seule, avec la famille de dialogues immédiats activée
par défaut. Seul `9/Entities/6/F:131 → Shared_S030` (`0x1E`,
mode 0 sans rotation) est activé dans le second build, puis retiré.
Les panneaux 4 et 5 restent natifs ; leurs différentiels distincts
à 28 et 30 ticks au nord passent dans les deux builds. Les cartes
20, 242 et 407 restent inchangées.

Les trois prises concordent : contact à `(924,247,48)` après trois
ticks de Haut, latch du record 6 et Carré aux ticks 3, 375 et 3.
Même page `Shared_S030`, `MenuOpen` plutôt que `MessageBox`,
direction inchangée (0), fermeture au pad aux ticks 55, 427 et 55,
contrôle libre au tick suivant. Chaque prise exige `0x0D @160`
et `0xFF @163` en legacy, aucune trace F en natif et aucun F hors
des prises. La comparaison retire seulement le F de racine 160 à
ces ticks ; `MapEvents/0/B:129` (`0x55 @64`) reste dans les traces
des deux visites et des deux builds.

Avec 60 ticks à l'ouest puis **30 au nord**, `C:150` garde
`0x62 @98`, puis `0x95 @102` vrai au tick 318. Le cœur record 23
naît au tick 343, retombe à `(794,561,48)` et C se termine au
tick 371. Le cœur reste normal après la seconde lecture et le
héros perd un PV (10 → 9). Le témoin à la revisite reconstruite
garde 403 évaluations fausses sans naissance. Les empreintes couvrent
les traces ordonnées avec leurs ticks, les prises et poses, les états
du relais, le contrôle, l'ouverture du dialogue et les PV à chaque
tick, et le témoin.

### Rejouer les deux builds sans livrer le tuple

Cette procédure historique s'applique à `7a775ffc`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.71](#t2271--seul-le-f-du-panneau-6-de-la-carte-9-devient-natif).
Reprendre `$export` de T2.2.57. La variable d'attente ne change
que les assertions du test. Mesurer d'abord le legacy :

```powershell
function Measure-Map9Panel6([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP9_PANEL6_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay de la carte 9 échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map9-panel6-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-Map9Panel6 0)
```

Ajouter temporairement cette ligne juste après le tuple du panneau 5
dans `Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(9, 6, 131) => (0x1e, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map9Panel6 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du panneau 6 différentes ou manquantes'
}
```

Empreintes identiques mesurées dans les deux builds :

```text
map9-panel6-first=D0F08762CFA554BC76CD2F172364CFB149117780ECC75CD7E57D173552F23CBC
map9-panel6-revisit=7B7754CE39435560236CBC1571D1D6547A99FDBBD589A77EC1A9EC308ACB05C6
```

Retirer le tuple même en cas d'échec, reconstruire et relancer le
filtre de T2.2.57 complété par `Overworld9SignQualificationTests`,
sans variable d'attente. Après retrait, demander le natif échoue
bien sur les instructions legacy aux PC 160/163 ; le build et les
**400 tests ciblés** passent sans la variable. Aucun crochet de
production n'est ajouté ; le port du seul F du panneau 6 est proposé
séparément.

**Recette en jeu en attente (🧪).** Les déplacements au pad partent
de poses fournies et la scène de revisite est reconstruite. Trajet
continu, transition réelle, collecte, persistance et rendu restent à
vérifier. La retraite ouest seule reste non qualifiée, sans bug confirmé
en jeu. Si le cœur reste suspendu, reprendre la
[capture de T2.2.64](#t2264--différentiel-natiflegacy-du-panneau-4-de-la-carte-9)
et comparer à la retraite nord de 30 ticks sans repositionnement
pendant le relais. Aucun jeu ni éditeur lancé.

## T2.2.71 : seul le F du panneau 6 de la carte 9 devient natif

Seul `9/Entities/6/F:131 → Shared_S030` rejoint le sélecteur
(opérande `0x1E`, mode 0 sans rotation). Le rapprochement de
T2.2.56 sur les 483 cartes confirme **24 natifs sur 56 et 32
exclusions exactes**, tuples et opérandes compris. Aucun B/C ni
autre F n'est porté. Les cartes 20, 242 et 407 gardent leur dispatch.

### Rejouer les trois différentiels permanents dans un seul build

Reprendre `$export` de T2.2.57, en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld9SignQualificationTests' --logger 'console;verbosity=detailed'
```

Le test utilise le vrai dispatch par défaut et désactive la famille
avant le premier tick des seules visites legacy via
`ArcRun.ConfigureImmediateDialogueDispatch`, sans crochet de production
ni variable d'attente. Il exige `0x0D @160` et `0xFF @163` aux prises
legacy, et aucune trace F en natif. La comparaison retire seulement le
F de racine 160 aux trois prises ; `B:129 @64` reste tracé et comparé.
À chaque tick du parcours du panneau 6, le test exclut tout contact et
tout latch des panneaux 4 et 5. Leurs différentiels restent distincts,
avec 28 et 30 ticks au nord respectivement.

Les prises du panneau 6 concordent aux ticks 3, 375 et 3 : même page,
`MenuOpen` plutôt que `MessageBox`, direction 0 inchangée, fermeture au
pad aux ticks 55, 427 et 55 et contrôle libre au tick suivant. Après
60 ticks à l'ouest puis **30 au nord**, `C:150` détecte au tick 318,
le cœur naît au tick 343, retombe au tick 371 et reste normal après la
seconde lecture. C se termine au tick 371, le héros perd un seul PV
(10 → 9) et le témoin conserve ses 403 prédicats faux sans naissance.
Le build et les **399 tests ciblés** du filtre T2.2.57 complété par
le banc de la carte 9 passent.

**Recette en jeu en attente (🧪).** Rejoindre à pied le panneau 6,
le lire et le fermer au pad. Rejoindre le relais, lancer vers l'est,
reculer à l'ouest puis au nord et vérifier le cœur et les PV. Relire le
panneau avant de collecter le cœur, puis vérifier le panneau et le témoin
sans bombe à la revisite après une vraie transition. Le banc fournit des
poses et reconstruit la revisite : trajet continu, transition, collecte,
persistance et rendu restent à vérifier. La retraite ouest seule reste
non qualifiée et l'écart du harnais n'est pas un bug confirmé en jeu.
Si le cœur reste suspendu, relever les entrées, les poses, la hauteur du
terrain et du sol de collision, l'état et la vitesse verticale du cœur
et, si disponibles, `0x8D @140` et le retour à `0x00 @139` ; comparer
avec 30 ticks au nord sans repositionnement pendant le relais.

**Carte 20 : pose de lancer candidate, essai non effectué.** Dans
`AlundraCells`, les colonnes 44 à 47 de la rangée 42 ont un sol plat à
Z=256, sans blocage ni propriété de sol. Une pose fournie à
`(1080,680,256)` a ainsi une bande vers l'est à la hauteur du volume
de `C:129` (X=1104–1176, Y=672–720, Z=208–280). La rangée 43 est
bloquante sous cette bande et la colonne 48 descend à Z=208 ; l'accès
depuis une entrée et la trajectoire de la bombe ne sont pas prouvés.
Prochain essai borné : vérifier au vrai pad la tenue de la pose,
puis tenter un seul lancer est, sans repositionnement, pendant au plus
400 ticks depuis la pose. Relever le premier blocage, ou les positions
de libération, d'explosion naturelle et de sa boîte, puis le résultat
de `0x95 @614` après `0x62 @610`. Ne pas déduire une naissance ni
reprendre la retraite de la carte 9 par hypothèse. La carte 20 n'a été
ni exercée ni activée ; aucun jeu ni éditeur lancé.

## T2.2.72 : un seul lancer au pad sur la carte 20

Sur l'export autorisé en lecture seule, `ArcRun` fournit l'arrivée
`(1080,680,256)` dans `Overworld 4,3-20`. La pose reste fixe et au sol
à Z=256 pendant trois ticks neutres. Après trois ticks de Droite, le
héros est à `(1086,09375 ; 680 ; 256)`, orienté à l'est et libre de
bouger. Le banc fournit l'objet virtuel `0x23`, puis utilise Cercle
et Carré au vrai pad. Il ne repositionne aucun acteur et ne fait
qu'un lancer, observé jusqu'au tick 291 sur une borne de 400 ticks.

- **Libération, tick 44 du banc :** `(1087,59375 ; 680 ; 292)`.
- **Mèche expirée naturellement, tick 248 du banc :**
  `(1121,34375 ; 680 ; 256)`. La bombe est désactivée, sans boîte
  d'attaque à ce tick.
- **Détection, tick 265 de la trace :** la bombe est à la même pose
  et sa boîte active commence à `(1113,34375 ; 676 ; 256)`, de
  dimensions proches de `(16 ; 8 ; 11)` pixels, à un quantum
  fixe `1/65536` près sur chaque axe. Le type 3 et le masque
  `0x0808` satisfont le vrai `0x95 @614`. La trace de `C:129` exécute
  `0x62 @610` avant son premier `0x95 @614` au tick 2. Sur 264
  évaluations, seul le tick 265 donne `1` ; les 263 autres donnent `0`.
- **Naissance, tick 290 de la trace :** `0x8B @633` engendre le
  record 2, sprite 66, à `(1140,696,272)`, parenté au bloc record 1.
  Le statut est `Loaded` au moment de la naissance. Le banc s'arrête
  à la fin de ce tick, sans qualifier la retombée, la collecte ni la fin
  de C.

Aucun signal ni record n'est injecté et aucun F n'est sollicité.
L'accès depuis une entrée réelle, le trajet continu et la recette
en jeu ne sont pas établis. Aucun jeu ni éditeur lancé, aucun
changement de production ; les cartes 9, 242 et 407 sont inchangées.
La mesure justifie uniquement de prolonger, dans un autre lot, le
suivi du record 2 jusqu'à sa retombée ou au premier écart de `C:129`,
sans changer la pose ni essayer un panneau.

Reprendre `$export` de T2.2.57 :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld20BombProbeTests' --logger 'console;verbosity=detailed'
```

Le build et les **400 tests ciblés** du filtre T2.2.57 complété
par les bancs des cartes 9 et 20 passent.

## T2.2.73 : le record 2 est ramassé avant de toucher le sol

Sur le même export en lecture seule, `Overworld20BombProbeTests` rejoue
la pose fournie et les mêmes entrées au vrai pad. Les preuves de
T2.2.72 sont conservées : libération et expiration aux ticks 44 et
248 du banc, `0x62 @610` avant `0x95 @614`, seul résultat vrai au
tick 265 (1 sur 264), même boîte active et record 2 engendré au
tick 290. Ensuite, le banc ne fournit plus aucune entrée : ni
repositionnement, ni autre bombe, ni injection. Les ticks de la
trace identifient l'instruction ; le numéro de l'échantillon du
banc est celui **après** la mise à jour (tick de trace + 1).

| Repère | Observation |
|---|---|
| Trace 291 ; échantillon 299 | `0x5B @643` et `0x5E @647` sont exécutés. Le record 2, enfant du bloc record 1, culmine à `(1117,8125 ; 689,875 ; 290)`. Son terrain et son sol de collision sont à Z=272 ; sa boîte a une hauteur de `15 − 1/65536` pixels. |
| Échantillon 303 | Record `Normal`, toujours enfant du bloc, à `(1106,71875 ; 686,8125 ; 287)`, vitesse finale `(-2,7734375 ; -0,765625 ; -1,5)`. Les volumes de ramassage se chevauchent, sans collision d'entité, latch ni portage relevés. |
| Échantillon 304 | Premier écart par rapport à une retombée sans collecte : l'herbe `0x24` entre dans l'inventaire (0 → 1) et le message s'ouvre. Le record est encore `Normal` à `(1103,9453125 ; 686,046875 ; 285)`, en descente à `-2`, au-dessus du terrain et du sol de collision. Les PV restent à 10 tout au long du suivi. |
| Trace 292 à 753 ; arrêt à l'échantillon 754 | Les 14 contrôles `0x8D @652` renvoient `0` et `0x04 @654` reboucle sur `0x00 @651`. Au dernier contrôle, aucun enfant ne correspond à `0x89`. Le message est fermé et le record a été détruit et retiré de la scène, encore à Z=285 (dernière vitesse verticale `-2,5`). Le proxy conserve son lien de parent, mais ne fait plus partie des résultats. Le dernier `Result` de C vaut `0` ; ni `0x59 @657` ni la fin `0xFF @660` ne sont exécutés. |

**Cause établie dans le banc :** `PickupAi.Pickup` ramasse sur
chevauchement des trois axes sans attendre `IsOnGround`. Après
le message, l'entité est détruite. De son côté, `0x8D` ne peut
réussir que si un enfant éligible et encore présent, trouvé par
`0x89`, a `PosZ <= TerrainHeight + 1` (un quantum fixe). Le
record est ramassé en vol puis retiré sans avoir satisfait ce test.
Le banc s'arrête à cette disparition, avant la borne de 1800 ticks ;
il ne prouve ni retombée, ni fin de C, ni boucle indéfinie.

**Limite et capture utile en jeu :** l'accès à la pose depuis
l'entrée n'est pas établi, et la reproduction de la collecte
anticipée en jeu reste une hypothèse. Si une capture est faite
ultérieurement, relever le trajet depuis l'entrée, la pose, le pad
et la trajectoire du record 2 (statut, parent, Z, vitesse verticale,
terrain et sol de collision), le chevauchement de ramassage, le
gain d'herbe, l'ouverture/fermeture du message et le retrait du
record. Si la trace est disponible, garder les résultats de `0x8D`,
la branche suivante et l'éventuel `0xFF`. Le cycle n'étant pas
confirmé, aucun essai de panneau n'est proposé, exercé ou activé.
Aucun jeu ni éditeur lancé ; production et cartes 9, 242 et 407
inchangées.

Pour reproduire, utiliser la commande `Overworld20BombProbeTests`
de [T2.2.72](#t2272--un-seul-lancer-au-pad-sur-la-carte-20) avec
le logger détaillé. Build et **400 tests ciblés** réussis avec
le filtre T2.2.57 complété par `Overworld9SignQualificationTests`
et `Overworld20BombProbeTests`.

## T2.2.74 : une retraite nord laisse le record 2 retomber

Un seul témoin est ajouté à `Overworld20BombProbeTests`, sans
modifier les entrées du parcours passif de T2.2.73. La pose fournie
`(1080,680,256)` et les entrées sont identiques jusqu'à la libération
au tick 44. En lecture seule, `AlundraCells` donne pour les colonnes
44 et 45 des rangées 41 et 42 un sol plat à Z=256, sans blocage ni
propriété de sol. Après la libération, le banc maintient Haut au vrai
pad pendant **30 ticks**, puis relâche sans autre entrée. Le héros
reste au sol : `(1086,09375 ; 662,9375 ; 256)` au tick 74, dans la
cellule `(45,41)`, puis se stabilise à Y=662,125. Aucune autre
trajectoire de retraite n'est essayée.

| Mesure | Parcours passif | Témoin nord |
|---|---|---|
| Bombe et naissance | Une seule bombe : libération à 44, mèche expirée à 248, boîte active et seul `0x95 @614` vrai à 265 sur 264 contrôles. | Mêmes mesures et même boîte ; `0x62 @610` précède le premier `0x95 @614` et `0x8B @633` engendre à 290 le record 2 `Loaded`, sprite 66, parent bloc record 1, à `(1140,696,272)`. |
| Ramassage | Chevauchement à l'échantillon 303, inventaire 0 → 1 et message à 304 ; retrait à 754. | Volumes séparés sur Y de la naissance à l'arrêt, écart minimal `1,125 + 1/65536` pixel. Pas de contact, portage, collecte ni message ; record présent, toujours enfant du bloc. PV à 10 dans les deux parcours. |
| Retombée et C:129 | Pas de retombée observée ; 14 résultats `0` à `0x8D @652`, sans fin de C. | À l'échantillon 308, record `Normal`, au sol à `(1100,0625 ; 678,25 ; 272)` ; terrain et sol de collision à 272, vitesse verticale nulle. Au tick de trace 307, `0x8D @652` trouve un enfant et renvoie `1` après 15 résultats faux. `0x04 @654` laisse passer `0x59 @657`, puis `0xFF @660` termine C avec `Result=1`. Arrêt à 308, avant la borne de 1800. |

Ce témoin prouve la retombée et la fin de C dans le banc, pas un
bug en jeu. La retraite change aussi la trajectoire de l'herbe :
`0x5B @643` avec direction `0x60` vise le héros au moment où le
script prépare le saut. Ce n'est donc pas une comparaison à
trajectoire identique qui isolerait le seul volume de ramassage.
L'accès depuis une entrée réelle et le résultat en jeu restent
non confirmés. Pour une capture ultérieure, reprendre les mesures
de T2.2.73 et comparer les entrées après la libération, la direction
à `0x5B`, les poses des deux acteurs, le plus petit écart des volumes,
la retombée ou la collecte et les résultats de `0x8D` jusqu'à la fin
de C ou au premier écart.

**Suite distincte proposée, non exercée :** tenter de qualifier
au pad seulement `20/Entities/5/F:129`, repéré par `--census` à
l'offset 664 (`0x0D`, opérande `0x2D`, mode 0). Dans un autre lot,
mesurer d'abord une approche valide du record ; puis vérifier
l'ouverture et la fermeture du message et le retour du contrôle,
en gardant le relais nord comme référence. Arrêter au premier
obstacle ou à 1800 ticks, sans extrapoler aux autres panneaux ni
activer un port. Ici, aucun F n'est exécuté, aucun panneau exercé
ou activé, aucun jeu ni éditeur lancé et aucune production modifiée.

Reprendre la commande `Overworld20BombProbeTests` de
[T2.2.72](#t2272--un-seul-lancer-au-pad-sur-la-carte-20) en mode
détaillé : elle rejoue le passif et le témoin. Build et **401 tests
ciblés** réussis avec le même filtre que T2.2.73.

## T2.2.75 : qualification au pad du record 5 de la carte 20

Sur l'export autorisé en lecture seule, `20/Entities/5/F:129`
pointe à 664 sur `0D 2D 00 FF`. L'opérande `0x2D` ouvre
`Shared_S045` en mode 0 sans rotation. Le nœud est présent dans
`Shared.yarn` et dans le programme compilé de `Shared.dialogue` ;
la page observée correspond à `line:Shared_S045_p0` convertie en
font 3. Le panneau (sprite 254) est à `(636,856,32)`. Les cellules
de l'approche sud sont à Z=32. Depuis la pose fournie
`(636,878,32)`, cinq ticks Haut au vrai pad donnent un contact
avec le record 5 à `(636,871,32)`. Carré renseigne le latch sur ce
record et exécute `0x0D @664`, puis `0xFF @667` au même tick,
sans forcer le contact, le latch, la sélection ou le dialogue.

| Prise | Sélection et trace F | Fermeture au pad | Contrôle libre vérifié |
|---|---:|---:|---:|
| Avant le lancer | 5 | 112 | 113 |
| Après la retombée et la fin de `C:129` | 426 | 533 | 534 |
| Revisite reconstruite sans bombe | 5 | 112 | 113 |

Les trois prises donnent la même page, le même contact et la même
direction 0 du panneau. À l'ouverture le contrôle vaut
`MenuOpen=0x08`, distinct de `MessageBox=0x10`, absent ici. Après
fermeture, les bits reviennent à 0, sans réouverture ni rotation.
Seuls les deux PC du record 5 apparaissent en F, aux trois prises.

**Relais du parcours avec panneau.** Après la première fermeture,
le banc fournit la pose `(1080,680,256)` de T2.2.74. Il garde trois
ticks neutres et trois ticks Droite, lance une seule bombe à l'est
au vrai pad, puis maintient Haut 30 ticks après la libération. Il
ne repositionne plus aucun acteur jusqu'à la fin de C. La
libération est mesurée à 157, la retraite se termine à 187 et la
mèche expire à 361 (échantillons du banc). La boîte d'attaque et
les positions sont inchangées. `0x62 @610` précède le premier
prédicat au tick de trace 2 ; dans la fenêtre du relais après la
prise, `0x95 @614` est évalué 266 fois et ne réussit qu'à 378.
`0x8B @633` engendre le même record 2 à 403. Les volumes restent
séparés sur Y d'au moins `1,125 + 1/65536` pixel : pas de collecte
ni de perte de PV. Après 15 faux, `0x8D @652` renvoie `1` à 420 ;
`0x59 @657` puis `0xFF @660` s'exécutent au même tick. Le record
est au sol à `(1100,0625 ; 678,25 ; 272)` à l'échantillon 421 et
reste présent après la seconde lecture, prise depuis la pose sud
fournie. La revisite est une nouvelle instance `ArcRun` : 406
prédicats faux jusqu'à 513 (400 ticks neutres après la prise et la
reprise du contrôle), sans bombe, naissance, fin de C ni héritage
de la première visite.

**Limites.** La lecture du panneau et le relais sont démontrés depuis
des poses fournies, pas sur un trajet continu depuis l'entrée,
entre le panneau et la bande de lancer, ou après une vraie
transition. Les deux régressions autonomes restent distinctes :
collecte anticipée en vol sans retraite, retombée sans collecte
avec retraite nord. Aucune anomalie en jeu n'est confirmée.
Pour une recette ultérieure, relever les poses et entrées d'un
trajet continu, les prises et le contrôle, la retraite, le
chevauchement ou non des volumes, la collecte/retombée, puis la
revisite réelle ; conserver la capture détaillée de T2.2.73–74.
Aucun autre panneau exercé, aucun jeu ni éditeur lancé.

Reprendre la commande `Overworld20BombProbeTests` de
[T2.2.72](#t2272--un-seul-lancer-au-pad-sur-la-carte-20) en mode
détaillé ; les trois tests de la carte 20 s'exécutent ensemble.
Build et **402 tests ciblés** réussis avec le même filtre que
T2.2.74. Ce replay justifie seulement un **différentiel distinct**
du vrai dispatch legacy/natif du seul `20/Entities/5/F:129`, avec
comparaison des prises et du relais. Aucun port dans ce lot.

## T2.2.76 : différentiel natif/legacy du record 5 de la carte 20

Deux builds du vrai dispatch sur export autorisé en lecture seule :
sans tuple (legacy), puis avec le seul tuple temporaire
`20/Entities/5/F:129 → Shared_S045` (`0x2D`, mode 0 sans rotation).
Le sélecteur de production reste actif dans les deux builds. La
variable d'attente ne fait que choisir les assertions du test ; elle
ne change pas le dispatch.

Aux trois prises après contact et latch au vrai pad, le legacy trace
`0x0D @664` et `0xFF @667` aux ticks 5, 426 et 5 ; le natif n'émet
aucune instruction F. Aucun autre panneau n'est contacté ou
sélectionné. Les poses, la page `Shared_S045_p0`, la direction 0,
`MenuOpen` distinct de `MessageBox`, les fermetures à 112/533/112
et le contrôle vérifié à 113/534/113 sont identiques. Les autres
slots qui partagent l'octet 129 restent interprétés et tracés
dans les deux builds : `MapEvents/0/B:129 @28` et
`Entities/1/C:129 @608`.

Le même lancer et la retraite de 30 ticks nord gardent les
échantillons de libération, fin de retraite et explosion à
157/187/361. `0x95 @614` réussit à 378, le record 2 naît à 403,
`0x8D @652` réussit et `0xFF @660` termine C à 420. À l'échantillon
421 l'herbe est au sol, reste présente après la lecture et n'est
pas collectée ; les PV restent à 10. Les 406 prédicats faux à la
revisite sans bombe ne produisent aucune naissance. La procédure
compare, pour chaque visite, une empreinte des traces ordonnées avec leurs
ticks (hors les deux seules instructions F cibles aux prises),
des prises et des états par tick : poses, contact/latch,
dialogue/contrôle, PV, bombe et boîte d'attaque, herbe et résultat
de C. Les deux empreintes concordent.

### Rejouer les deux builds sans livrer le tuple

Cette procédure historique de la carte 20 s'applique à `bbcd7fdb`.
Sur la branche actuelle, utiliser le
[différentiel permanent de T2.2.77](#t2277--seul-le-f-du-record-5-de-la-carte-20-devient-natif).
Reprendre `$export` de T2.2.57. Mesurer d'abord le legacy :

```powershell
function Measure-Map20Panel5([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP20_PANEL5_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Overworld20BombProbeTests' --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay de la carte 20 échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map20-panel5-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-Map20Panel5 0)
```

Ajouter temporairement cette ligne juste après le tuple du panneau 6
de la carte 9 dans `Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(20, 5, 129) => (0x2d, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map20Panel5 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du record 5 différentes ou manquantes'
}
```

Empreintes identiques mesurées :

```text
map20-panel5-first=7AAEC9AD64F79AAB46B6C7EF0D1FF9A4D8ECF2D07372FCF370D5765C99413EA8
map20-panel5-revisit=8556462E12285962EB33B6E326004549FD7ED305DB553A8366FA2F8AD0DC2691
```

Retirer le tuple même en cas d'échec et reconstruire. Après retrait,
demander le natif échoue sur les instructions legacy aux PC 664/667 ;
le build et les **402 tests ciblés** du filtre T2.2.75 passent sans
variable d'attente. Les deux régressions autonomes passent
séparément : le passif collecte l'herbe en vol et n'atteint pas
la fin de C ; le témoin nord la laisse retomber sans la collecter.
Aucun crochet ni changement de production livré. Seul un port
distinct du F de ce record est proposé.

**Recette en jeu en attente (🧪).** Les prises partent de poses
fournies ; le trajet continu, la vraie transition de revisite
et le rendu ne sont pas établis. La collecte anticipée du
passif n'est pas un bug confirmé en jeu. Conserver les captures
de T2.2.73–75 : entrées et poses, séparation des volumes,
collecte ou retombée, état du record et trace de C. Aucun jeu
ni éditeur lancé.

## T2.2.77 : seul le F du record 5 de la carte 20 devient natif

Seul `20/Entities/5/F:129 → Shared_S045` rejoint le sélecteur
(`0x2D`, mode 0 sans rotation). Le rapprochement de
[T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
sur les 483 cartes confirme **25 natifs sur 56 et 31 exclusions
exactes**, tuples et opérandes compris. Seule l'exclusion du
record 5 est retirée ; les records 6 et 7, les autres cartes et
les autres slots conservent leur dispatch.

### Rejouer le différentiel permanent dans un seul build

Avec `$export` de T2.2.57, en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld20BombProbeTests' --logger 'console;verbosity=detailed'
```

Le test part du vrai dispatch par défaut et désactive la famille
avant le premier tick des seules visites legacy via
`ArcRun.ConfigureImmediateDialogueDispatch`, sans nouveau crochet
ni variable d'attente. Il exige `0x0D @664` et `0xFF @667` aux
trois prises legacy et aucune trace F aux prises natives. La
comparaison directe des traces et de leurs ticks retire seulement
ces deux instructions aux prises ; `B:129 @28` et `C:129 @608`
restent tracés et comparés. Les prises à 5/426/5 conservent la
page, le contact et le latch, la direction 0, `MenuOpen` distinct
de `MessageBox`, les fermetures à 112/533/112 et le contrôle libre
au tick suivant. Ni contact ni latch des records 6 et 7.

Après libération à 157 et 30 ticks nord, la détection, la
naissance et la fin de C restent à 378/403/420 ; l'herbe est au
sol à l'échantillon 421 et encore présente après la lecture.
Dans les deux modes, aucun PV perdu ni herbe collectée ; 406
prédicats faux à la revisite sans bombe. Le build et les **401
tests ciblés** du même filtre que T2.2.76 passent. Les deux
régressions autonomes restent distinctes : le passif collecte
en vol et n'atteint pas la fin de C, tandis que le témoin nord
retombe sans collecte. Le constat passif ne prouve pas un bug en
jeu.

**Recette en jeu en attente (🧪).** Rejoindre à pied le record 5
depuis une vraie entrée, lire puis fermer le panneau au pad.
Rejoindre la bande de lancer, lancer vers l'est et reculer au
nord ; relever le contact ou la séparation des volumes, l'état
de l'herbe, les PV et la trace de C si disponible. Relire le
panneau puis revenir après une vraie transition sans autre
bombe. Le banc fournit les poses et reconstruit la revisite :
trajet continu, transition, collecte et rendu restent à
vérifier. Conserver la capture de T2.2.73–75 en cas d'écart.

**Approche candidate non exercée :** le record 6
(`20/Entities/6/F:130 @668`, `0D 2E 00 FF`) est exporté à
`(1068,792,32)`. Les rangées 49 et 50 de la colonne 44
d'`AlundraCells` ont un sol plat à Z=32, sans blocage ni
propriété de sol. La pose `(1068,814,32)` offre donc une approche
sud mesurable vers le panneau. Le contact, le latch et l'accès
depuis une vraie entrée ne sont pas prouvés. Aucun panneau
supplémentaire exercé ou activé, aucun jeu ni éditeur lancé.

## T2.2.78 : qualification au pad du record 6 de la carte 20

Sur l'export autorisé en lecture seule, `20/Entities/6/F:130`
pointe à 668 sur `0D 2E 00 FF`. L'opérande `0x2E` ouvre
`Shared_S046` en mode 0 sans rotation. Le nœud est présent dans
`Shared.yarn` et dans le programme compilé de `Shared.dialogue` ;
la page capturée correspond à `line:Shared_S046_p0` convertie en
font 3. Depuis la pose sud fournie `(1068,814,32)`, cinq ticks
Haut au vrai pad donnent un contact à `(1068,807,32)` avec le
record 6, à `(1068,792,32)`. Carré renseigne le latch sur ce
record et le dispatch par défaut trace `0x0D @668` et `0xFF @671`
au tick de prise. Aucun contact, latch ou F des records 5 ou 7
dans ce parcours, et aucune injection.

| Prise | Sélection et trace F | Fermeture au pad | Contrôle libre vérifié |
|---|---:|---:|---:|
| Avant le lancer | 5 | 136 | 137 |
| Après la retombée et la fin de `C:129` | 450 | 581 | 582 |
| Revisite reconstruite sans bombe | 5 | 136 | 137 |

Page, contact et direction 0 sont identiques aux trois prises.
L'ouverture donne `MenuOpen=0x08`, distinct de `MessageBox=0x10`
qui reste absent ; le contrôle revient à 0 après la fermeture,
sans réouverture ni rotation.

**Relais mesuré.** Après la première lecture, le banc fournit
la pose de lancer `(1080,680,256)` de T2.2.74. Il relâche la
seule bombe au tick 181, termine les 30 ticks nord à 211 et
observe la fin de mèche à 385, avec les mêmes poses et boîte
d'attaque que le témoin nord. Aucun repositionnement pendant
ce relais. `0x62 @610` précède le premier `0x95 @614` au tick de
trace 2 ; dans la fenêtre du relais après la prise, le prédicat
ne réussit qu'à 402 sur 266 contrôles. `0x8B @633` engendre à
427 le record 2 `Loaded`, sprite 66, enfant du bloc record 1.
À 444, après 15 faux, `0x8D @652` renvoie `1`, puis `0x59 @657`
et `0xFF @660` s'exécutent. À l'échantillon 445, l'herbe est
`Normal` et au sol à `(1100,0625 ; 678,25 ; 272)` ; elle reste
présente après la seconde lecture. Les volumes restent séparés
sur Y d'au moins `1,125 + 1/65536` pixel pendant le relais ; les
PV restent à 10 et l'inventaire d'herbe à 0. La revisite est
une nouvelle instance `ArcRun` : après la prise et 400 ticks
neutres suivant la reprise du contrôle, le témoin compte 406
contrôles faux jusqu'au tick 537, sans bombe, naissance ni fin
de C.

Reprendre la commande `Overworld20BombProbeTests` de
[T2.2.77](#t2277--seul-le-f-du-record-5-de-la-carte-20-devient-natif)
avec le logger détaillé. Build et **402 tests ciblés** réussis avec le
même filtre que T2.2.77. Le différentiel permanent du record 5
et les deux régressions autonomes passent séparément : collecte
anticipée dans le passif sans retraite et retombée sans collecte
avec retraite nord. Le replay justifie un **différentiel
distinct** du vrai dispatch legacy/natif du seul F du record 6 ;
aucun port ni changement de production dans ce lot.

**Recette en jeu en attente (🧪).** Les poses d'approche et de
lancer sont fournies ; ni le trajet continu depuis une vraie
entrée entre ces poses ni la transition réelle de revisite
n'ont été rejoués. La collecte anticipée du passif n'est pas
un bug confirmé en jeu. Si une capture est faite plus tard,
garder les entrées, les poses, la page et la reprise du
contrôle, les volumes, la collecte ou la retombée, les PV et
la trace de `C:129` si disponible. Aucun jeu ni éditeur lancé.

## T2.2.79 : différentiel natif/legacy du record 6 de la carte 20

Deux builds du vrai dispatch sur export autorisé en lecture seule :
sans tuple pour le record 6 (legacy), puis avec le seul ajout
temporaire `20/Entities/6/F:130 → Shared_S046` (`0x2E`, mode 0
sans rotation). La famille de dialogues immédiats reste active
dans les deux builds pour ce parcours ; la variable d'attente
ne change que les assertions. Le record 5 demeure natif dans
le sélecteur et garde son propre différentiel permanent.

Le contact et le latch au vrai pad donnent les mêmes prises
aux ticks 5/450/5, avec la page `Shared_S046_p0`, la direction
0, `MenuOpen` distinct de `MessageBox`, les fermetures à
136/581/136 et le contrôle vérifié à 137/582/137. Aux prises,
le legacy trace `0x0D @668` et `0xFF @671` ; le natif ne trace
aucune instruction F. Aucun contact ni latch des records 5
et 7 dans le parcours du record 6. Les deux visites tracent
toujours `B:129 @28`, `B:130 @168`, `B:131 @548`, `B:132 @576`
et `C:129 @608`. `B:130` partage l'octet du F cible et reste
dans la comparaison.

Le lancer est libéré à 181 ; les 30 ticks nord se terminent à
211 et la mèche expire à 385. `0x95 @614` réussit à 402 et le
record 2 naît à 427. `0x8D @652` réussit et `0xFF @660` termine
C à 444. À l'échantillon 445, l'herbe est au sol et reste
présente après lecture, sans collecte ni perte de PV. Les 406
prédicats faux à la revisite sans bombe ne produisent aucune
naissance. Les empreintes des visites couvrent les prises, les
états par tick du héros, du contrôle, du dialogue, de la bombe
et de l'herbe, ainsi que les traces ordonnées avec leurs ticks
hors des seules instructions F cibles aux prises.

### Rejouer les deux builds sans livrer le tuple du record 6

Cette procédure historique s'applique à `7d6e3069`. Sur la branche
actuelle, utiliser le
[différentiel permanent de T2.2.80](#t2280--seul-le-f-du-record-6-de-la-carte-20-devient-natif).
Reprendre `$export` de T2.2.57. Mesurer d'abord le legacy :

```powershell
function Measure-Map20Panel6([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP20_PANEL6_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Overworld20BombProbeTests' --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay de la carte 20 échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map20-panel6-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-Map20Panel6 0)
```

Ajouter temporairement cette ligne juste après le tuple du record 5
de la carte 20 dans `Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(20, 6, 130) => (0x2e, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map20Panel6 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du record 6 différentes ou manquantes'
}
```

Empreintes identiques mesurées :

```text
map20-panel6-first=509D6712B6B583028F7F4DE05154B74302A878D352683456FF2D9D05055E2265
map20-panel6-revisit=7BA09C144744577F4BD00DA2F9CFD937B139FC579FC8508D6D01437872A79125
```

Retirer le tuple même en cas d'échec et reconstruire. Après retrait,
demander le natif échoue sur les instructions legacy aux PC 668/671 ;
le build et les **402 tests ciblés** du filtre T2.2.78 passent sans
variable d'attente. Le différentiel du record 5 et les deux
régressions autonomes passent séparément. Aucun crochet ou changement
de production livré. Seul un port distinct du F du record 6 est
proposé.

**Recette en jeu en attente (🧪).** Les prises partent de poses
fournies, la revisite est reconstruite et le trajet continu depuis
l'entrée n'est pas établi. La collecte anticipée du passif sans
retraite n'est pas un bug confirmé en jeu. Garder la capture de
T2.2.73–78 : trajets et entrées, volume et état de l'herbe,
collecte ou retombée, contrôle et trace de C. Aucun jeu ni éditeur
lancé.

## T2.2.80 : seul le F du record 6 de la carte 20 devient natif

Seul `20/Entities/6/F:130 → Shared_S046` rejoint le sélecteur
(`0x2E`, mode 0 sans rotation). Le rapprochement de
[T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
sur les 483 cartes confirme **26 natifs sur 56 et 30 exclusions
exactes**, tuples et opérandes compris. Seule l'exclusion du
record 6 est retirée. Le record 5 demeure natif et son
différentiel reste distinct ; le record 7 et les autres cartes
gardent leur dispatch.

### Rejouer le différentiel permanent dans un seul build

Avec `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld20BombProbeTests' --logger 'console;verbosity=detailed'
```

Le natif utilise le vrai dispatch par défaut ; le banc désactive
la famille avant le premier tick des seules visites legacy avec
`ArcRun.ConfigureImmediateDialogueDispatch`, sans nouveau
crochet ni variable d'attente. Il exige `0x0D @668` et
`0xFF @671` aux trois prises legacy, et aucune trace F aux prises
natives. La comparaison directe des traces et de leurs ticks
retire seulement ces deux instructions aux prises.
`B:129 @28`, `B:130 @168`, `B:131 @548`, `B:132 @576`
et `C:129 @608` restent tracés et comparés. Aucun contact ni
latch des records 5 et 7 dans le parcours du record 6.

Les prises à 5/450/5 conservent le contact et le latch, la
page, la direction 0, `MenuOpen` plutôt que `MessageBox`,
les fermetures à 136/581/136 et le contrôle libre au tick
suivant. Après libération à 181 puis 30 ticks nord, la détection,
la naissance et la fin de C restent à 402/427/444 ; l'herbe
est au sol à l'échantillon 445 et reste présente après la
lecture. Ni collecte ni perte de PV dans les deux modes ;
406 prédicats faux à la revisite sans bombe. Le build et
les **401 tests ciblés** du même filtre que T2.2.79 passent.
Les régressions autonomes restent distinctes : collecte en
vol et C non terminé dans le passif sans retraite, retombée
sans collecte avec la retraite nord.

**Recette en jeu en attente (🧪).** Rejoindre à pied le record 6
depuis une vraie entrée, le lire et le fermer au pad. Rejoindre
la bande du relais, lancer vers l'est et reculer au nord ;
relever la séparation des volumes, la retombée ou la collecte,
les PV et la trace de C si disponible. Relire le record 6 puis
revenir après une vraie transition sans autre bombe. Le banc
fournit les poses et reconstruit la revisite : trajet continu,
transition, collecte et rendu restent à vérifier. La collecte
anticipée dans le passif n'est pas un bug confirmé en jeu ;
conserver la capture de T2.2.73–78 en cas d'écart.

**Approche candidate non exercée :** le record 7
(`20/Entities/7/F:131 @672`, `0D 2F 00 FF`) est exporté à
`(564,552,400)`. Les cellules `(23,34)` et `(24,34)`
d'`AlundraCells` ont un sol plat à Z=400, sans blocage ni
propriété de sol. La pose fournie candidate `(588,552,400)`
permet de mesurer, dans un autre lot, une approche depuis l'est
vers l'ouest. L'accès depuis l'entrée, le contact et le latch
restent à prouver. Aucun essai ou activation du record 7,
aucun jeu ni éditeur lancé.

## T2.2.81 : qualification au pad du record 7 de la carte 20

Sur l'export autorisé en lecture seule, `20/Entities/7/F:131`
pointe à 672 sur `0D 2F 00 FF`. L'opérande `0x2F` ouvre
`Shared_S047` en mode 0 sans rotation. Le nœud est présent
dans `Shared.yarn` et dans le programme compilé de
`Shared.dialogue` ; la page affichée correspond à
`line:Shared_S047_p0` convertie en font 3.

Depuis la pose est fournie `(588,552,400)`, trois ticks Gauche
au vrai pad donnent un contact à `(584,552,400)` avec le
record 7, situé à `(564,552,400)`. Le héros fait face à
l'ouest (direction 8) et compte un tick de blocage. Carré
arme le latch sur ce seul record ; le dispatch par défaut,
sans injection, trace `0x0D @672` et `0xFF @675` au tick de
chacune des trois prises. Aucun contact, latch ou F des
records 5 ou 6 dans ce parcours.

| Prise | Sélection et trace F | Fermeture au pad | Contrôle libre vérifié |
|---|---:|---:|---:|
| Avant le lancer | 3 | 72 | 73 |
| Après la retombée et la fin de `C:129` | 384 | 453 | 454 |
| Revisite reconstruite sans bombe | 3 | 72 | 73 |

Page, contact et direction 0 du panneau sont identiques aux
trois prises. Le contrôle passe à `MenuOpen=0x08`, sans
`MessageBox=0x10`, puis revient à 0 après la fermeture,
sans réouverture ni rotation.

**Relais mesuré.** Après la première lecture, le banc fournit
la pose de lancer `(1080,680,256)` de T2.2.74 et une bombe
dans l'inventaire. Le pad relâche la bombe à 117 et termine
les 30 ticks nord à 147 ; la mèche expire à 321, sans
repositionnement pendant le relais.
`0x62 @610` précède le premier `0x95 @614` au
tick de trace 2 ; sur 266 contrôles après la prise, à partir
de 73, seul celui de 338 réussit. `0x8B @633` engendre à
363 le record 2 `Loaded`, sprite 66, enfant du bloc record 1.
Après 15 faux, `0x8D @652` renvoie `1` à 380, puis
`0x59 @657` et `0xFF @660` s'exécutent. À l'échantillon
381, l'herbe est `Normal` et au sol à
`(1100,0625 ; 678,25 ; 272)` ; elle reste présente après la seconde lecture.
L'écart minimal sur Y pendant le relais est de
`1,125 + 1/65536` pixel : aucun chevauchement ni collecte,
inventaire d'herbe à 0 et PV à 10 tout au long du parcours.
La revisite utilise une nouvelle instance `ArcRun`. Après
la prise et 400 ticks neutres suivant la reprise du
contrôle, le banc relève **404 prédicats faux** jusqu'à
l'échantillon 473, sans bombe, naissance ni fin de C.

Reprendre la [commande `Overworld20BombProbeTests` de
T2.2.80](#t2280--seul-le-f-du-record-6-de-la-carte-20-devient-natif)
avec le logger détaillé. Build et **402 tests ciblés** réussis
avec le même filtre que T2.2.80. Les différentiels des
panneaux 5 et 6 et les deux régressions autonomes passent
séparément : collecte en vol et `C:129` non terminé sans
retraite, retombée et fin de `C:129` avec retraite nord.
Le replay justifie un **différentiel distinct** entre les
vrais dispatchs legacy et natif pour le seul F du record 7.
Le record 7 reste interprété ; le recensement et les autres
cartes sont inchangés.

**Recette en jeu en attente (🧪).** Les poses d'approche et
de lancer sont fournies ; ni le trajet à pied depuis une
vraie entrée entre ces poses ni la transition réelle de
revisite ne sont établis. La collecte anticipée sans
retraite est un résultat du banc, pas un bug confirmé en
jeu. Relever les entrées, les poses, la page et le retour
du contrôle, les volumes, la collecte ou la retombée, les
PV et la trace de `C:129` si disponible lors de la recette.
Aucun jeu ni éditeur lancé.

## T2.2.82 : différentiel natif/legacy du record 7 de la carte 20

Deux builds du vrai dispatch par défaut comparent le seul
`20/Entities/7/F:131 → Shared_S047` (`0x2F`, mode 0 sans
rotation). Le tuple est absent du build legacy et ajouté
seul dans le build natif. La variable d'attente ne change
que les assertions du test ; le runner du record 7 n'est
pas reconfiguré.

Les trois prises depuis l'est conservent les observations de
[T2.2.81](#t2281--qualification-au-pad-du-record-7-de-la-carte-20) :
contact et latch du seul record 7, page, direction 0,
`MenuOpen` sans `MessageBox`, fermeture au pad et contrôle
rendu. La trace contient `0x0D @672` et `0xFF @675` aux
ticks 3/384/3 en legacy, et aucun F en natif. Seuls ces PC
du F cible aux trois prises sont retirés de la comparaison.
Les empreintes couvrent le reste de la trace dans l'ordre avec
ses ticks, les échantillons par tick, les prises et le compte
des prédicats faux à la revisite. Les racines `B:129 @28`,
`B:130 @168`, `B:131 @548`, `B:132 @576` et `C:129 @608`
restent tracées dans les deux visites des deux builds.

Le lancer est relâché à 117 et les 30 ticks nord se
terminent à 147. Le seul prédicat vrai à 338 engendre le
record 2 à 363 ; `0x8D @652` et `0xFF @660` terminent
`C:129` à 380. L'herbe est au sol à l'échantillon 381 et
encore présente après la seconde lecture, sans collecte ni
perte de PV. Les **404 prédicats de la revisite** sans
bombe restent faux jusqu'à l'échantillon 473.

### Rejouer les deux builds puis retirer le tuple du record 7

Cette procédure historique s'applique à `ccf0774e`. Sur la
branche actuelle, utiliser le
[différentiel permanent de T2.2.83](#t2283--seul-le-f-du-record-7-de-la-carte-20-devient-natif).
Sur le commit de T2.2.82, reprendre `$export` de T2.2.57 en
lecture seule. Mesurer d'abord le legacy :

```powershell
function Measure-Map20Panel7([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP20_PANEL7_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map20Record7MatchesExpectedDispatchAroundTheNorthRetreatRelayAndOnRevisit' `
        --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay du record 7 échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map20-panel7-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-Map20Panel7 0)
```

Ajouter temporairement cette ligne juste après le tuple du record 6
de la carte 20 dans `Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(20, 7, 131) => (0x2f, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map20Panel7 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du record 7 différentes ou manquantes'
}
```

Empreintes identiques mesurées :

```text
map20-panel7-first=EFF22238D77F68E9C474451458F401F66BA98AE8A03B6FB8B002ECE1D28FA811
map20-panel7-revisit=8108245CC3872A7F7025945B69F6FF9EEA7F901D40D70FBF892948DC5A743FD9
```

Retirer le tuple même en cas d'échec et reconstruire. Après
retrait, `Measure-Map20Panel7 1` échoue sur les instructions
legacy aux PC 672/675. Sans la variable d'attente, le build et
les **402 tests ciblés** du même filtre que T2.2.81 passent,
dont les deux différentiels permanents des records 5 et 6 et
les deux régressions autonomes. Aucun changement de production
livré ; le recensement de T2.2.80 reste inchangé. Le résultat
justifie un **port distinct du seul F du record 7**, non livré ici.

**Recette en jeu en attente (🧪).** Les poses d'approche et
de lancer sont fournies, la revisite est reconstruite et le
trajet continu depuis l'entrée n'est pas établi. Le témoin
autonome sans retraite reproduit la collecte en vol et un C
non terminé ; celui avec retraite montre la retombée sans
collecte. La collecte anticipée du premier témoin n'est pas
un bug confirmé en jeu. Garder la capture de T2.2.81 pour la
recette. Aucun jeu ni éditeur lancé.

## T2.2.83 : seul le F du record 7 de la carte 20 devient natif

Seul `20/Entities/7/F:131 → Shared_S047` rejoint le sélecteur
(`0x2F`, mode 0 sans rotation). Le rapprochement de
[T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
sur les 483 cartes confirme **27 natifs sur 56 et 29
exclusions exactes**, tuples et opérandes compris. Seule
l'exclusion du record 7 est retirée. Les records 5 et 6
demeurent natifs, avec leurs différentiels distincts ; les
autres cartes gardent leur dispatch.

### Rejouer le différentiel permanent dans un seul build

Avec `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld20BombProbeTests' --logger 'console;verbosity=detailed'
```

Le natif utilise le vrai dispatch par défaut ; le banc
désactive la famille avant le premier tick des seules
visites legacy avec `ArcRun.ConfigureImmediateDialogueDispatch`,
sans nouveau crochet ni variable d'attente. La trace exige
`0x0D @672` et `0xFF @675` aux trois prises legacy, et aucun
F aux prises natives. La comparaison directe des traces et
de leurs ticks retire uniquement ces deux instructions aux
prises. `B:129 @28`, `B:130 @168`, `B:131 @548`,
`B:132 @576` et `C:129 @608` restent tracés et comparés.
Le parcours du record 7 ne provoque aucun contact, latch
ni F des records 5 et 6.

Les trois prises depuis l'est à 3/384/3 conservent le contact,
le latch, la page, la direction 0, `MenuOpen` plutôt que
`MessageBox`, les fermetures à 72/453/72 et le contrôle
libre au tick suivant. Après libération à 117 puis 30 ticks
nord, la détection, la naissance et la fin de C restent à
338/363/380. L'herbe est au sol à l'échantillon 381 et reste
présente après la seconde lecture, sans collecte ni perte de
PV dans les deux modes. Les 404 prédicats sont faux à la
revisite sans bombe. Le build et les **401 tests ciblés**
du même filtre que T2.2.82 passent. Les deux régressions
autonomes restent distinctes : collecte en vol et C non
terminé sans retraite, retombée sans collecte et fin de C
avec la retraite nord.

**Recette en jeu en attente (🧪).** Rejoindre à pied le record
7 depuis une vraie entrée, le lire et le fermer au pad.
Rejoindre la bande du relais, lancer vers l'est et reculer
au nord ; relever la séparation des volumes, la retombée ou
la collecte, les PV et la trace de C si disponible. Relire le
record 7 puis revenir après une vraie transition sans autre
bombe. Le banc fournit les poses et reconstruit la revisite :
trajet continu, transition et rendu restent à vérifier.
La collecte anticipée sans retraite n'est pas un bug confirmé
en jeu. Aucun jeu ni éditeur lancé.

**Qualification candidate, non exercée :** la carte 13
(`Overworld 3,0`) ne recense qu'un seul F :
`13/Entities/21/F:129 @720`, corps `0D 24 00 FF` vers
`Shared_S036` (titre présent dans `Shared.yarn`). Ce record
de type 254 est à `(852,808,32)` et n'a pas d'entrée A à E.
Les cellules `(34,50)` et `(35,50)` ont un sol plat à Z=32,
sans blocage ni propriété de sol. Une pose candidate à
`(828,808,32)` permet de borner un premier essai au vrai pad
depuis l'ouest : mesurer le contact, le latch, la trace et
la fermeture du seul F, sans modifier les deux A, deux B et
six C recensés ailleurs sur la carte. Ni ce trajet, ni ses
dépendances dynamiques, ni l'accès depuis une vraie entrée
ne sont établis. La carte et l'exclusion restent inchangées.

## T2.2.84 : première prise au pad du record 21 de la carte 13

Sur l'export autorisé en lecture seule, `13/Entities/21/F:129`
pointe à 720 sur `0D 24 00 FF` : `Shared_S036`, mode 0 sans
rotation. Le nœud figure dans `Shared.yarn` et dans le
programme compilé de `Shared.dialogue` ; la page attendue
provient de `line:Shared_S036_p0`, convertie en font 3.

### Racines et branches de cette visite

Le census relève 11 références (10 racines distinctes), deux
sites dynamiques accessibles depuis ces racines et aucun
diagnostic de compagnon ou de balayage. « Accessible » ne
signifie pas que la condition du site est satisfaite.

| Propriétaire exporté | Racine(s) | Ce que rejoue la visite |
|---|---|---|
| `MapEvents/0` | `B:129 @80` | Le contrôle de zone `0x3B @82`, puis `0x05 @92`, pose `T0` au tick 2. Il reste posé à la fin ; la sortie de zone et `0x06 @107` ne sont pas exercés. |
| `MapEvents/1` | `B:130 @124` | `G1714` est faux à l'arrivée, donc `0x2D @129` crée le record 27 au tick 0. Le record de type 238 est absent à l'arrivée, puis `Normal` à `(192,720,32)` au contact et après fermeture. `0x87 @132` cherche une attaque de type 6 sur le record 27 : quatre contrôles et aucune prise de la branche `0x05 @138` qui poserait `G1714`. |
| `Entities/5`, `Entities/13` | `A:134 @68` | Les deux chargements exécutent `0x65` et `0xFF` au tick 0 ; ils ne sont pas neutralisés. |
| `Entities/6`, `8`, `22`, `23`, `24` | `C:129 @144`, `C:131 @352`, `C:130 @252`, `C:132 @452`, `C:133 @552`, respectivement | Ces racines démarrent et prennent leur branche de fin ; leurs autres branches liées aux drapeaux et zones ne sont pas exercées. |
| `Entities/19` | `C:147 @664` | Le bloc reste `Normal` à `(132,600,160)` après le chargement. `0x95 @670` teste une attaque de type bombe dans le volume d'origine `(96,576,96)` et de dimensions `(72,48,72)` : trois résultats faux, du tick 2 au tick 117. Le second site, `0x8B @689` vers le record 20, n'est pas atteint ; le record reste absent. |
| `Entities/21` | `F:129 @720` | Seul F tracé pendant la visite ; aucune entrée A à E locale au panneau. |

### Prise depuis l'ouest

Le banc fournit la pose `(828,808,32)` à l'arrivée puis
ne repositionne pas le héros. Deux ticks Droite au vrai
contrôleur donnent le contact à `(831,808,32)`, avec un tick
de blocage et le héros orienté à l'est (24). Carré au tick 2
arme le latch sur le seul record 21 ; le dispatch legacy
normal trace `0x0D @720` et `0xFF @723`, sans injection.
La page correspond à `Shared_S036_p0`, le panneau reste en
direction 0 et le contrôle vaut `MenuOpen=0x08`, distinct de
`MessageBox=0x10`, absent. La fermeture au pad intervient à
l'échantillon 117 ; le contrôle est à 0 à 118, sans
réouverture. Les PV en fin de visite sont à 10.

Avec `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
$census13 = dotnet run --no-build --project .\tools\AlundraEventTranslator -- --census $export 13
if ($LASTEXITCODE) { throw 'Recensement échoué' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld13SignQualificationTests' --logger 'console;verbosity=detailed'
```

Le build et **409 tests ciblés** passent (filtre de T2.2.83
plus la nouvelle prise et `EventEntryCensusTests`). Aucun
autre slot n'est modifié ; le record 21 reste interprété
et le recensement de la famille reste inchangé.

**Suite de qualification bornée, non exercée :** partir du
record 27 créé normalement et vérifier au pad le contact
d'attaque requis par `B:130`, la mise éventuelle de `G1714` et
son effet sur une nouvelle prise du même panneau. Ne pas
confondre cette branche avec la naissance conditionnelle du
record 20, qui reste non qualifiée. Une seule première prise
ne justifie pas un port.

**Recette en jeu en attente (🧪).** Aucun jeu ni éditeur
lancé. Le trajet depuis une vraie entrée, la sortie de zone,
la revisite et les autres branches ne sont pas rejoués.

## T2.2.85 : attaque du record 27 sous B:130 de la carte 13

Sur l'export autorisé en lecture seule, `13/MapEvents/1/B:130`
entre à 124. Le programme teste `G1714` (`0x30 @124`),
active le record 27 (`0x2D @129`) s'il est clair, puis boucle
sur `0x87 @132` jusqu'au contact d'attaque de type 6 sur ce
record. La branche positive pose `G1714` (`0x05 @138`)
et termine à 141. Type 6 demande ici le nibble d'attaque 6,
que fournit la boule de feu normale de la baguette, item 16.

### Un seul tir au pad

L'instance `ArcRun` entre avec `G1714` clair, sans record 27
avant le premier tick. `0x2D @129` crée la ronce de type 238
au tick 0 à `(192,720,32)`. Le banc fournit seulement la
pose sud `(192,768,32)` et la baguette mise dans l'inventaire
et équipée au slot 5. Après trois ticks Haut, un seul appui
Carré au tick 4 tire depuis `(192 ; 763,9375 ; 32)`,
direction 16. La boule de type 11, enfant
du héros, est observée à l'échantillon 16. Le banc ne fournit
ni l'attaque, ni son contact ni son résultat.

Au tick 21, les 17 premiers contrôles faux laissent place
au seul `0x87 @132` vrai : `TouchingEntity` de la ronce
désigne cette boule avec sa boîte d'attaque et son nibble 6.
`0x05 @138` est tracé au même tick et `G1714` est lu posé
après la mise à jour, à l'échantillon 22. Aucun F ne part
pendant le tir. La ronce reste à `(192,720,32)` en animation
1 (observée à 23). Le projectile a disparu et le héros est
revenu au repos à 65 ; la même ronce est encore `Normal`.

### Prises physiques et revisite reconstruite

À 65, le banc fournit de nouveau la pose ouest du panneau
`(828,808,32)` ; deux ticks Droite retrouvent le contact à
`(831,808,32)`. Carré sélectionne seulement le record 21 et
trace `0x0D @720` et `0xFF @723` au tick 67. Page
`Shared_S036_p0`, direction 0, `MenuOpen` distinct de
`MessageBox`, fermeture au pad à 182 et contrôle rendu à
183. La ronce, présente au contact, passe `FlagToDestroy`
à l'échantillon 68 et n'est plus dans le monde à 182
(`Destroyed`). `G1714` reste posé.

La revisite est une **nouvelle instance** initialisée avec
le seul `G1714` observé à la fin de la première visite, sans
baguette ni tir. `B:130` trace `0x30 @124` puis directement
`0xFF @141` au tick 0, sans `0x2D`, `0x87` ni `0x05` ;
le record 27 ne renaît pas. La prise du même panneau depuis
l'ouest trace 720/723 au tick 2, ferme à 117 et rend le
contrôle à 118. Ce montage ne prouve ni le trajet à pied
entre les poses, ni une transition réelle, ni la persistance
par sauvegarde.

Reprendre le build et la commande `Overworld13SignQualificationTests`
de [T2.2.84](#t2284--première-prise-au-pad-du-record-21-de-la-carte-13)
avec le logger détaillé. Le build et **410 tests ciblés**
passent avec le périmètre de régression de T2.2.84, y
compris la première prise avec `G1714` clair. L'essai
complémentaire des anciens bancs
`BallProductionTests` et `FireSwitchRegressionTests` échoue
sur 17 cas avant le jeu : leur résolveur exige un export
`alundra-project` dans un ancêtre du dossier des binaires et
ne prend pas l'export explicite de ce worktree.

**Suite bornée, non exercée :** chercher séparément un vrai
lancer de bombe dans le volume de `C:147 @670` et vérifier
si `0x8B @689` crée le record 20 puis si ce nouvel état
affecte la prise du panneau ([T2.2.86](#t2286--naissance-et-retombée-du-record-20-sous-c147-de-la-carte-13)).
Le parcours de feu ci-dessus
ne déclenche pas ce site et ne le qualifie pas. Aucun port
proposé sur la seule branche de `B:130`, aucun changement
de production, aucun jeu ni éditeur lancé. **Recette en jeu
en attente (🧪).**

## T2.2.86 : naissance et retombée du record 20 sous C:147 de la carte 13

Sur l'export en lecture seule, `13/Entities/19/C:147 @664`
contient `95 04 24 06 03 03 02 08 08 03` à 670. Le volume
part de `(96,576,96)` et mesure `(72,48,72)` ; le masque
`0x808` et le type 3 sélectionnent l'attaque de bombe
(nibble 4). Lues dans `AlundraCells`, les cellules `(3,36)`,
`(4,36)` et `(5,36)` ont hauteur 6 (Z=96) et `walkability=0`
sur la ligne de lancer. Le bloc est plus haut, à
`(132,600,160)`. En retrait, les cellules `(3,35)` et `(3,34)`
restent praticables à Z=96. Le banc vérifie ces cellules
dans le champ de collision chargé et tient la pose
`(84,584,96)` pendant trois ticks neutres avant le lancer.

### Lancer et cycle au vrai pad

Le banc fournit la pose et l'objet bombe `0x23`, puis le
sélectionne. Trois ticks Droite, Rond au tick 6 et
Carré+Droite au tick 43 suffisent ; la bombe est libérée à
l'échantillon 44 à `(91,59375 ; 584 ; 132)`. Après 48 ticks
Haut puis 55 Droite, le héros s'arrête au nord-est du jet.
Il se décale à gauche à partir du tick 292, après que le
script a orienté le cœur vers lui. Aucun résultat, contact,
spawn, drapeau ni F n'est injecté. Attente du cycle bornée
à l'échantillon 380.

| Tick ou échantillon | Observation |
|---|---|
| 248 (échantillon) | La mèche passe à -1 ; la bombe se désactive à `(125,34375 ; 584 ; 96)`. |
| 265 | Seul résultat vrai sur 264 contrôles `0x95 @670`. La boîte stockée de cette bombe part de `(117,34375 ; 580 ; 96)` et répond au volume. |
| 290 | `0x8B @689` crée le record 20, cœur de type 115, `Loaded` à `(132,600,160)`, parenté au bloc. |
| 291–318 | `0x5B @699` et `0x5E @703` lancent le vol à 291 ; sommet Z=178 à l'échantillon 299, premier sol Z=96 à 318. Sur les 27 lectures de `0x8D @708`, seule celle du tick 318 est vraie, puis `0x59 @713` et `0xFF @716` terminent le relais au même tick. |

Sans le décalage après l'impulsion, l'essai avec le même
lancer et le même retrait s'arrête à `0x00 @707` au tick
314, après un contrôle de sol faux à Z=125,5. À la borne 380,
le cœur est en l'air à Z=118, avec `MenuOpen` actif et sans
trace des PC 713/716. Avec le décalage, le cœur reste
non collecté à `(163,550,96)` et le héros a 9 PV (10 au
départ), sans menu de collecte.

### Panneau après la retombée

`B:130 @129` crée normalement la ronce (record 27) au tick
0. Elle reste présente et `G1714` reste clair (aucun
`0x05 @138`). `B:129` pose `T0` par `0x05 @92` au tick 2.
Le banc attend que le héros soit à l'arrêt, puis fournit
la pose ouest `(828,808,32)` à l'échantillon 321 : pas de
trajet continu entre le bloc et le panneau. Deux ticks
Droite puis Carré sélectionnent seulement le record 21.
La page `Shared_S036_p0` ouvre `MenuOpen` sans `MessageBox`,
avec direction 0 et traces legacy 720/723 au tick 323 ;
fermeture au pad à 438 et contrôle libre à 439. Le cœur
est encore au sol et la ronce reste présente.

Ce parcours ne pose pas `G1714` : pas de revisite
reconstruite supplémentaire avec ce drapeau clair, la
première prise couvrant déjà cet état initial. La revisite
avec `G1714` de T2.2.85 reste une régression distincte.
Les deux branches positives ne sont pas combinées dans ce banc.

Reprendre le build et la commande `Overworld13SignQualificationTests`
de [T2.2.84](#t2284--première-prise-au-pad-du-record-21-de-la-carte-13)
avec le logger détaillé. **Build et 411 tests ciblés
réussis**, dont les deux régressions précédentes. Les 17 essais complémentaires
`BallProductionTests` et `FireSwitchRegressionTests` ne
sont pas relancés ; leur ancien résolveur n'accepte pas
l'export explicite, comme constaté en T2.2.85.

**Suite traitée dans [T2.2.87](#t2287--parcours-combiné-feu-puis-bombe-de-la-carte-13) :**
rejouer les deux producteurs au pad sur une même instance.
Aucun port, aucun changement de production, aucune autre
carte modifiée. **Recette en jeu en attente (🧪).**

## T2.2.87 : parcours combiné feu puis bombe de la carte 13

Une seule instance `ArcRun` sur export autorisé en lecture
seule, avec `G1714` et `T0` clairs au départ. Le seul ordre
rejoué est **feu, bombe, panneau**. Le banc fournit la pose
sud `(192,768,32)` et la baguette item 16 (slot 5), puis
la pose de lancer `(84,584,96)` et la bombe item `0x23`,
et enfin la pose ouest `(828,808,32)`. Les déplacements
entre ces trois poses sont fournis, pas parcourus à pied.
Aucun contact d'attaque, résultat, drapeau, naissance ni F
n'est injecté dans cette visite.

| Étape | Mesure sur la visite combinée |
|---|---|
| Ronce | `B:130` crée le record 27 à 0. Trois ticks Haut puis Carré à 4 ; boule de feu observée à l'échantillon 16. `0x87 @132` passe au tick 21 et `0x05 @138` pose `G1714` au même tick. `B:129` pose séparément `T0` à 2 (`0x05 @92`), sans effacement observé dans la visite. |
| Passage à la bombe | À l'échantillon 65, héros au repos, boule disparue, ronce encore `Normal` en animation 1, record 20 absent. À la nouvelle pose, la ronce passe `FlagToDestroy` à 68 puis disparaît à 69. Dans le banc isolé, le panneau est déjà ouvert à 67 et la disparition est observée à 182 ; les calendriers ne sont donc pas interchangeables. |
| Lancer | Trois ticks neutres et trois Droite, Rond à 71, Carré+Droite à 108, libération à l'échantillon 109. Retrait Haut (48 ticks) puis Droite (55 ticks), comme dans le banc isolé. Explosion à 313 à `(125,34375 ; 584 ; 96)`. `C:147` voit cette bombe par `0x95 @670` à 330 : un vrai sur 266 contrôles observés à partir de la pose bombe (264 contrôles dans le banc isolé). |
| Cœur | `0x8B @689` crée le record 20 à 355. Impulsion à 356, puis Gauche au tick suivant pour éviter l'interception. Sommet Z=178 à l'échantillon 364. À 383, contact au sol (Z=96), seul `0x8D @708` vrai sur 27, suivi de `0x59 @713` et `0xFF @716`. Le cœur reste à `(163,550,96)` sans collecte ; le héros a 9 PV. `G1714` et `T0` restent posés. |
| Panneau | Pose ouest fournie à l'échantillon 386 après retour au repos. Deux Droite puis Carré sélectionnent seulement le record 21, au contact `(831,808,32)`. `0x0D @720` et `0xFF @723` au tick 388 ; page `Shared_S036_p0`, direction 0, `MenuOpen` distinct de `MessageBox`. Fermeture au pad à 503, contrôle libre à 504. La ronce reste absente et le cœur reste au sol. |

### Revisite reconstruite

Seul `G1714`, lu à la fin de la visite, est repris dans
une nouvelle instance à la pose ouest. `T0` n'est pas
repris : `B:129 @92` le pose de nouveau à 2. Ni inventaire,
ni PV, ni entité de la première visite ne sont recopiés.
À 0, `B:130` va de `0x30 @124` à `0xFF @141` sans recréer
la ronce. Les trois contrôles `0x95 @670` sont faux et le
cœur ne renaît pas. Même page, même panneau et mêmes
traces legacy à 2 ; fermeture à 117 et contrôle à 118.
Le banc ne rejoue ni transition réelle ni sauvegarde.

Reprendre le build et la commande `Overworld13SignQualificationTests`
de [T2.2.84](#t2284--première-prise-au-pad-du-record-21-de-la-carte-13)
avec le logger détaillé. **Build et 412 tests ciblés réussis**.
La première prise, le feu isolé et la bombe isolée gardent
leurs propres assertions. Les 17
cas `BallProductionTests` et `FireSwitchRegressionTests`
restent hors lot : leur ancien résolveur n'accepte pas
l'export explicite, comme constaté en T2.2.85.

**Suite traitée dans [T2.2.88](#t2288--différentiel-natiflegacy-du-panneau-21-de-la-carte-13) :**
comparer le vrai dispatch legacy au natif temporaire pour
le seul `13/Entities/21/F:129 → Shared_S036`, mode 0 sans
rotation. Aucun port livré.

**Recette en jeu séparée (🧪) :** depuis une vraie entrée
avec `G1714` clair et les objets obtenus en jeu, relier
les poses à pied, vérifier le feu puis la bombe, le panneau
et la vraie sortie/rentrée. L'ordre inverse, le trajet
continu et la recette manuelle ne sont pas couverts ici.

## T2.2.88 : différentiel natif/legacy du panneau 21 de la carte 13

Deux builds du vrai dispatch par défaut comparent le seul
`13/Entities/21/F:129 → Shared_S036` (`0x24`, mode 0 sans
rotation). Le tuple est absent du build legacy et ajouté
seul dans le build natif. La variable d'attente ne change
que l'assertion de trace F, pas le runner.

| Mesure | Résultat dans les deux builds |
|---|---|
| Prise et revisite | Contact avec le seul record 21 à `(831,808,32)`, puis latch du même record au pad. Page `Shared_S036_p0`, direction 0, `MenuOpen` distinct de `MessageBox`. Ouverture, fermeture au pad et contrôle rendu à 388/503/504 puis 2/117/118. |
| Ronce et drapeaux | `B:130` crée le record 27 à 0, `0x87 @132` est vrai sur le tir réel à 21 et `0x05 @138` pose `G1714` au même tick. La ronce disparaît à l'échantillon 69. `B:129 @80` partage l'octet `0x81` avec le F mais reste tracé et pose `T0` à 2 par `0x05 @92` dans chaque visite. |
| Cœur et PV | Bombe libérée à 109, explosion à 313, `0x95 @670` vrai à 330. `0x8B @689` crée le record 20 à 355, retombée et fin de `C:147` à 383. Le cœur reste au sol jusqu'après fermeture sans collecte ; le héros passe de 10 à 9 PV. |
| Revisite reconstruite | Seul `G1714` observé est repris ; `B:129` recrée `T0`. Les records 27 et 20 restent absents, les trois prédicats de `C:147` sont faux. |

Le legacy trace **`0x0D @720` et `0xFF @723` aux ticks
388 et 2** ; le natif ne trace aucun F. Le banc retire
seulement ces deux instructions du F cible à chaque prise
et compare des empreintes couvrant toutes les instructions
restantes dans l'ordre avec leurs ticks, les échantillons
par tick, les prises et les résultats de `C:147` à la
revisite. Les racines B à 80 et 124 et C à 144, 352, 664,
252, 452 et 552 restent tracées.

### Rejouer les deux builds et retirer le tuple

Cette procédure historique s'applique à `e5752be4`. Sur la
branche actuelle, utiliser le [différentiel permanent de
T2.2.89](#t2289--seul-le-f-du-panneau-21-de-la-carte-13-devient-natif).
Depuis le commit de T2.2.88, utiliser `$export` de T2.2.57
en lecture seule. Mesurer d'abord le legacy :

```powershell
function Measure-Map13Panel21([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP13_PANEL21_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map13FireThenBombOnOneVisitPreservesThePanelAndItsRevisit' `
        --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    $run | Out-Host
    if ($code) { throw 'Replay du record 21 échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map13-panel21-(?:first|revisit)=[0-9A-F]{64})\s*$') { $Matches[1] }
    }
}
$legacy = @(Measure-Map13Panel21 0)
```

Ajouter temporairement cette ligne juste après le tuple
`(9, 6, 131)` dans `Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(13, 21, 129) => (0x24, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map13Panel21 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du record 21 différentes ou manquantes'
}
```

Empreintes identiques mesurées :

```text
map13-panel21-first=BE8025CDB9717D9E1F261B0275ECA90A745D29952070B82DE7217269A565BFF6
map13-panel21-revisit=7CBB767DAA3C41E0F3C4E7910BAA18C90D1645A611371792EBB7B5A7CDF8F4C8
```

Retirer cette ligne même en cas d'échec et reconstruire.
Après retrait, `Measure-Map13Panel21 1` échoue bien sur
les PC 720/723 revenus à la prise de 388. Le build et les
**412 tests ciblés** du filtre de T2.2.87 passent, dont
la première prise et les branches feu et bombe isolées.
Les 17 anciens bancs à résolveur
incompatible restent hors lot. Aucun changement de
production livré, aucune autre carte modifiée.

**Suite livrée dans T2.2.89 :** port séparé de ce seul F,
après le différentiel concluant sur le parcours rejoué.
**Recette en jeu en attente (🧪)**, séparée comme en
T2.2.87 : les trois poses et les objets sont fournis, et
ni l'ordre inverse, ni le trajet à pied entre les poses,
ni une vraie transition ou une sauvegarde ne sont rejoués.

## T2.2.89 : seul le F du panneau 21 de la carte 13 devient natif

Seul `13/Entities/21/F:129 @720 → Shared_S036` entre dans
le sélecteur (`0x24`, mode 0 sans rotation). Le census de
[T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
sur les 483 cartes confirme **28 natifs sur 56 et 28
exclusions exactes**, tuples et opérandes compris. Seule
l'exclusion du panneau 21 est retirée. Le test exporté
de ce panneau couvre maintenant aussi l'ouverture et le
refus quand un autre dialogue est déjà ouvert. Les autres cartes
gardent leur dispatch.

### Rejouer le différentiel permanent dans un seul build

Avec `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Overworld13SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests.ExportedEntryMap13SharedMenuMatchesLegacy' `
    --logger 'console;verbosity=detailed'
```

Le natif utilise le dispatch par défaut. Seuls les témoins
legacy désactivent la famille avant le premier tick avec
`ArcRun.ConfigureImmediateDialogueDispatch`, sans crochet
de production ni variable d'attente. La comparaison directe
porte sur les prises, les états échantillonnés et la trace
ordonnée avec ses ticks. Elle retire uniquement `0x0D @720`
et `0xFF @723` au tick 388 puis au tick 2, dont la présence
legacy et l'absence native sont vérifiées. `B:129`, qui
partage `0x81`, reste tracé et pose `T0` à 2 dans les deux
visites.

Même contact et latch du seul panneau 21, page
`Shared_S036_p0`, direction 0, `MenuOpen` distinct de
`MessageBox`, fermeture à 503/117 et contrôle à 504/118.
Le tir réel produit `G1714` à 21 ; le record 27 disparaît
à 69. Le lancer déclenche le prédicat de `C:147` à 330,
le record 20 naît à 355 et se pose à 383 ; le cœur reste
présent sans collecte, avec 9 PV contre 10 au départ.
À la revisite, seul `G1714` est repris et `T0` est recalculé ;
tous les contrôles de bombe (trois) sont faux, sans
renaissance de la ronce ni du cœur.

Le build et les **412 tests ciblés** du périmètre de
T2.2.88 passent. La première prise, le feu isolé et la
bombe isolée utilisent désormais le dispatch natif sans
assouplir les autres assertions. Les 17 essais
`BallProductionTests` et `FireSwitchRegressionTests` restent
hors lot : leur ancien résolveur exige un export dans
un ancêtre des binaires et n'accepte pas l'export explicite.

**Recette en jeu en attente (🧪).** Reprendre la recette
séparée de T2.2.87. Les poses et les objets sont fournis ;
l'ordre inverse, le trajet continu, la vraie transition
et la sauvegarde ne sont pas rejoués. Aucun jeu ni éditeur
lancé.

**Qualification candidate, non exercée :** le census de
la carte 272 (`Inoa (inner)-272`) ne recense qu'un seul F,
`272/Entities/11/F:129 @224`, corps `0D 09 00 FF` vers
`Shared_S009`. Les cellules `(7,8)` et `(7,7)` ont un sol
plat à Z=16 et `walkability=0` ; elles bornent un premier
essai depuis le sud, du centre `(180,136,16)` vers le
coffre, jusqu'au premier contact ou obstacle, avec un
maximum de 12 ticks Haut avant toute prise. Ne pas
neutraliser `A:129 @24` du coffre ni présumer innocents
les deux sites de `B:129 @28` (`0x2D @71` et `@83`, records
0 et 1, avec leurs C à 136 et 188). Mesurer ces traces
et l'accès au coffre avant de proposer un différentiel.
Ni la pose, ni le contact, ni les branches n'ont été
rejoués dans ce lot ; le record reste interprété. Voir
[T2.2.90](#t2290--premier-contact-au-pad-avec-le-coffre-11-de-la-carte-272)
pour l'essai de cette pose.

## T2.2.90 : premier contact au pad avec le coffre 11 de la carte 272

Sur `Inoa (inner)-272`, le banc charge l'export autorisé en lecture
seule dans `ArcRun` avec le vrai contrôleur. La pose sud
`(180,136,16)` est fournie à l'arrivée, face au coffre dont la
position **runtime** est `(180,120,16)`. Aucun déplacement n'est
injecté après l'arrivée ; aucun flag, producteur ni latch n'est forcé.
Les numéros d'échantillon sont lus après la mise à jour ; les
instructions sont comptées au tick pendant la mise à jour.

| Échantillon | Observation |
|---|---|
| 0 | Coffre 11 chargé ; aucun contact ni latch, contrôle libre. |
| 1 | Haut : `(180,135.1875,16)`, sol et terrain à 16, pas de contact ni de déplacement raccourci. |
| 2 | Haut : `(180,135,16)`, premier et seul contact avec le coffre 11, confirmé par le contrôleur. Le pas nord est raccourci de `-1.625` à `-0.1875` par le coffre, pas par le terrain ; latch encore vide et contrôle libre. Haut est relâché (2 ticks sur 12 permis). |
| 3 | Carré seul : latch sur le coffre, ouverture de la page `Shared_S009_p0` (texte comparé à la page compilée rendue en police 3). La trace legacy exécute `0x0D @224` puis `0xFF @227` au tick 2. `MenuOpen` est actif et `MessageBox` est absent. |
| 150–152 | Fermeture à 150 avec Carré, contrôle libre à 151, un tick Bas fait reculer le héros à 152 sans rouvrir le dialogue. |

Le coffre reste en direction 0 pendant la prise et après la
fermeture ; le héros est en direction 16 au contact. Le corps
`0D 09 00 FF` indique le mode 0 sans rotation. Depuis cet axe
sud, le coffre est déjà tourné vers le héros : l'orientation
mesurée ne distingue pas, à elle seule, une rotation vers lui.

| Entrée et dépendance | Exécution observée |
|---|---|
| `Entities/11/A:129 @24` | `0x1A @24` demande l'animation 2, suivi de `0xFF @26` au tick 0. Le coffre passe de `Loaded` à `Normal` et reste prenable. |
| `MapEvents/0/B:129 @28` | Non exécuté. La pose et le trajet restent à l'ouest du déclencheur (tuiles X 25–42, Y 7–30). La lecture de `G75` à 28 et les créations `0x2D @71` (record 0, puis pose de `T0` à 74) et `0x2D @83` (record 1, puis pose de `T2` à 86) sont confirmées dans l'export, pas dans la trace de cette visite. |
| `Entities/0/C:129 @136` et `Entities/1/C:130 @188` | Les attentes de `T0` et `T2` sont confirmées dans l'export. Ni C ne s'exécute ; les records 0 et 1 restent absents et `G75`, `T0`, `T2` restent clairs à tous les échantillons. |
| `Entities/11/F:129 @224` | Première prise par le vrai pad, seul F exécuté. Le dispatch reste interprété ; ni activation temporaire ni différentiel natif. |

### Rejouer le banc

Avec `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~InoaChestApproachTests' --logger 'console;verbosity=detailed'
```

Le build et les **413 tests ciblés** passent, en ajoutant
ce banc à la sélection de T2.2.89. Les 17 essais `BallProductionTests` et
`FireSwitchRegressionTests` restent hors lot : leur ancien
résolveur n'accepte pas l'export explicite et en exige un
dans un ancêtre des binaires.

**Recette en jeu en attente (🧪).** Partir d'une première visite
où le déclencheur du B n'a pas été franchi, rejoindre le coffre
par le sud sans passer par sa zone à l'est, puis vérifier le
contact, la première prise avec Carré, la page, l'orientation,
la fermeture avec Carré et la possibilité de reculer. Le banc
ne rejoue ni le trajet depuis l'entrée naturelle, ni l'approche
hors axe, ni une prise avec les producteurs actifs, ni la
transition ou la sauvegarde. Aucun jeu ni éditeur lancé.

## T2.2.91 : visite legacy du producteur B de la carte 272

Visite indépendante de [T2.2.90](#t2290--premier-contact-au-pad-avec-le-coffre-11-de-la-carte-272),
sur le même export autorisé en lecture seule. La pose fournie
`(588,248,96)` est hors de la zone `MapEvents/0` (tuiles X 25–42,
Y 7–30), sur la paire de cellules plates `(24,15)/(25,15)` à
Z=96. Droite au vrai pad, au plus 12 ticks : l'échantillon 6
atteint `(601.40625,248,96)` dans la zone, sans collision.
`B:129 @28` s'exécute au tick 6. C'est l'opcode réel `0x64 @33`
qui déplace le héros à `(960,152,32)` et `0x10 @41` qui
verrouille le contrôle (échantillon 7). Aucun flag, spawn, latch
ni déplacement n'est injecté après l'arrivée ; Carré ne sert
ensuite qu'à avancer les dialogues déjà ouverts.

### Branche exercée : G75 clair

`0x30 @28` teste le persistant `G75`. Dans l'export, le saut
`+104` va directement à `0xFF @132` si le flag est déjà posé ;
cette branche n'est pas rejouée. Avec `G75` clair, le vrai B
produit `T0` à 74 et `T2` à 86 **après** les naissances
correspondantes. Les C attendent ces bits avec `0x36 @136/@188`.
Les instructions suivantes sont au tick du script ; les
absences sont lues après mise à jour.

| Record / entrée | Naissance, relais et fin observés |
|---|---|
| 0, Kisha, type 275, `C:129 @136` | `0x2D @71` au tick 430, `Loaded` en `(900,296,32)`. `T0` et premier C au tick 431. Dialogue local `M272_S000` par `0x0D @163` à 586, puis `T1` posé par C `@168` à 934. B franchit l'attente `@77` au tick suivant. Après `T4`, C repart, pose `T5 @181` et marque la destruction `@184` à 2009, puis suspend à 186 sans exécuter `FF @187`. Absent à l'échantillon 2011. |
| 1, Septimus, type 268, `C:130 @188` | `0x2D @83` au tick 1057, `Loaded` en `(924,296,32)`. `T2` et premier C à 1058. C pose `T3 @195` à 1140 et ouvre `M272_S001` par `0x0D @202` à 1142. Après `T4`, C repart, pose `T6 @215` et marque la destruction `@218` à 2001, puis atteint `FF @220` au même tick. Absent à l'échantillon 2003. |

Après la naissance du record 1, le déplacement **scripté** du
héros est arrêté par le record 0 (`ForceAdjusted`, reprise de
B à `@94` au tick 1075), pas par le coffre. B attend `T3` à
96 et la fin du dialogue avant de poser `T4 @105` à 1917 ;
les deux C attendaient `T4`. Les deux ouvertures de la scène
ont `MessageBox` et `ControlLocked`, pas `MenuOpen`. B attend
`T5/T6` à 109/112, puis son vrai `0x05 @123` pose `G75` au
tick 2285, suivi de `0x11 @131` et `FF @132`. Contrôle libre
à l'échantillon 2286, à `(922.4375,152,32)`, deux records
absents et `T0..T6` posés.

### Trajet borné vers le coffre : départ de l'escalier seulement

Depuis la fin de la scène, le banc tient Bas vers Y=280
(maximum 90 ticks), Gauche vers X=875 (24), Bas vers Y=360
(55), puis Droite vers l'escalier 3 (38). Les trois premiers
segments s'arrêtent aux échantillons 2366, 2386 et 2435.
Le premier obstacle est le terrain à 2467 : le pas vers l'est est raccourci
à `(949,361.625,0)`, sans collision d'entité, sur la tuile
`(39,22)`. Le masque sol `0x8004` est désormais présent :
un tick Droite de plus déclenche réellement le portail. À
2468, le `WarpDirector` a résolu le monde 272 et armé une
arrivée vers l'aile ouest en `(276,344,0)` (tuile `(11,21)`).
Le chemin est remis au gestionnaire après le fondu, mais
l'arrivée reste en attente à 2500 : `ArcRun` fait avancer le
monde et son proxy, pas la boucle de chargement du
`GameManager`. Aucune arrivée n'est reconstruite ou forcée.

`A @24/26` du coffre s'exécute au tick 0 ; le coffre reste en
place, animation 2, direction 0, F encore interprété. Ni
contact, ni latch, ni trace `F @224/227` sur cette visite :
la prise et l'orientation hors axe après cette scène ne sont
pas démontrées. Le banc sud autonome reste la preuve de la
prise avec B non déclenché.

### Rejouer le banc et recette en jeu

Sur `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa272MapEventQualificationTests|FullyQualifiedName~InoaChestApproachTests' `
    --logger 'console;verbosity=detailed'
```

Le parcours B attend la fin de la scène au plus 2 400 ticks
après l'entrée et observe le départ pendant 32 ticks sans
entrée. Le build et les **414 tests ciblés** passent, avec ce
banc ajouté à la sélection de T2.2.90. Les 17 essais à ancien
résolveur restent hors lot pour la même raison.

**Recette en jeu en attente (🧪).** Lors d'une première visite
avec `G75` clair, entrer au pad dans la zone B, avancer les
deux dialogues de la scène, attendre la sortie des deux
personnages et le retour du contrôle. Reprendre le trajet
vers l'escalier 3. Avant de poursuivre vers le coffre, vérifier
que le chargement réel consomme l'arrivée du côté ouest.
Ensuite, tenter une seule approche au pad décalée de l'axe du
coffre, au plus 12 ticks Haut depuis le voisinage sud du banc
T2.2.90, sans forcer le contact. Si le contact est exclusif,
comparer la direction avant/après Carré et vérifier `MenuOpen`
sans `MessageBox`, la fermeture et le recul. Sinon, relever le
premier obstacle. Aucun jeu ni éditeur lancé dans ce lot.

## T2.2.92 : trajet depuis l'arrivée reconstruite du portail 3

Le banc rejoue d'abord la [visite legacy de T2.2.91](#t2291--visite-legacy-du-producteur-b-de-la-carte-272),
avec ses assertions intactes. Il relève `G75` après son écriture
par `B @123` et l'arrivée réellement demandée par le portail 3 :
carte 272, `(276,344,0)`, animation `0x36`, direction `0x18`.
Un second `ArcRun` reprend ces valeurs, et **seul `G75`** parmi
les drapeaux de la visite précédente. L'adoption place le héros
sur la tuile `(11,21)` et relève Z à 47 sur la rampe. Il n'y a
aucun repositionnement après cette arrivée.

### Trajet et premier obstacle

Sur l'export, `(11,21)` et `(12,21)` sont des pentes 6 sans
bit de blocage. Elles descendent vers la colonne 13 à Z=16,
ouverte de la rangée 21 à la rangée 10. Les centres des
cellules de la rangée 10 vers le coffre sont à Z=16, sans bit
de blocage ; cela ne garantit pas le passage de l'empreinte
du héros. Les plafonds des trois segments tiennent compte de
leur longueur et des vitesses déjà mesurées (environ
2,44 px/tick horizontalement et 1,63 verticalement), avec
une marge pour le départ et les changements de direction.

| Pad, borne | Résultat dans le second banc |
|---|---|
| Droite vers X=324, 32 ticks | Rampe franchie, `(325.96875,344,16)` à l'échantillon 21. |
| Haut vers Y=168, 140 ticks | Colonne 13 franchie, `(327.1875,167.6875,16)` à l'échantillon 130. |
| Gauche vers X=171, 80 ticks | Premier obstacle à l'échantillon 173 : `(226,166.875,16)`, tuile `(9,10)`. Le pas ouest demandé de `-2.4375` est réduit à `-0.03125`, sans obstacle d'entité sur H1 : le champ de collision du terrain raccourcit le déplacement. |

La cellule adjacente `(8,9)` est à Z=32 alors que `(8,10)`
est à Z=16 ; le rapport de contact ne désigne pas le coin
ni la cellule qui a refusé le pas. On s'arrête sur le premier
obstacle, sans nouvelle pose ni tentative depuis un autre axe.
`G75` reste posé, `T0..T6` restent clairs et les records 0 et 1
restent absents à tous les échantillons. Aucun B ni C n'est
tracé : ce trajet ne traverse pas la zone B et ne démontre
pas son saut sur `G75`.

Le coffre reste en place et `A @24/26` demande bien l'animation
2 au tick 0. Le banc n'atteint pas le coffre : pas de contact,
de latch, de trace `F @224/227` ni de dialogue. La prise, la
rotation hors axe, la page, `MenuOpen` distinct de `MessageBox`
et la fermeture au pad ne sont donc pas caractérisées sur
cette reconstruction. Le banc sud de T2.2.90 reste séparé.

### Rejouer le banc et recette en jeu

Sur `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa272MapEventQualificationTests|FullyQualifiedName~InoaChestApproachTests' `
    --logger 'console;verbosity=detailed'
```

**Recette en jeu en attente (🧪).** Refaire la visite B, puis
passer réellement l'escalier 3 et contrôler l'arrivée ouest.
Reproduire d'abord l'obstacle de la rangée 10. Pour un essai
distinct, repartir du portail sans repositionnement, garder
la colonne 13 et viser la rangée 11 (Y≈184) avant de tourner
à gauche : les rangées 10 à 12 y forment un sol à Z=16 vers
X≈171. Cette variante est [testée en T2.2.93](#t2293--prise-legacy-du-coffre-de-la-carte-272-par-la-rangée-11).
Borner la remontée finale à 48 ticks Haut, arrêter au premier
obstacle ou au contact exclusif et vérifier la prise hors axe
selon la recette de T2.2.91. La reconstruction ne valide ni le chargement
effectif du `GameManager`, ni la sauvegarde. Aucun jeu ni
éditeur lancé.

Build et **415 tests ciblés** réussis en ajoutant ce parcours
à la sélection de T2.2.91 ; les 17 bancs à ancien résolveur
restent hors lot.

## T2.2.93 : prise legacy du coffre de la carte 272 par la rangée 11

Seule la variante bornée de T2.2.92 est ajoutée. Le banc sud,
la visite B et l'arrêt terrain de la rangée 10 restent trois
preuves séparées. La même visite B fournit le `G75` observé et
l'arrivée du portail 3 `(276,344,0)`. Un nouvel `ArcRun` les
reprend comme en T2.2.92 : adoption sur la rampe à
`(276,344,47)`, sans repositionnement ensuite ni reprise des
temporaires.

Sur l'export, la rangée 11 et les rangées adjacentes 10 et 12
sont plates à Z=16 entre les colonnes 7 et 13. En tournant
plus au sud, le trajet s'écarte de la bordure haute de la
rangée 9 et évite l'arrêt mesuré par le banc de la rangée 10. Les trois
premiers plafonds restent ceux de T2.2.92 : environ 48 px de
rampe, 160 px de montée en colonne 13 et 156 px de traversée,
aux vitesses observées de 2,44 px/tick horizontalement et
1,63 verticalement, avec marge pour les changements d'axe.
Le dernier Haut est borné à 48 ticks et s'arrête au premier
contact ou obstacle.

| Pad, borne | Résultat dans le nouvel `ArcRun` |
|---|---|
| Droite vers X=324, 32 ticks | Rampe franchie, `(325.96875,344,16)` à l'échantillon 21. |
| Haut vers Y=184, 140 ticks | Rangée 11 atteinte par la colonne 13, `(327.1875,183.9375,16)` à 120. |
| Gauche vers X=171, 80 ticks | Colonne 7 atteinte sur la rangée 11, `(169.96875,183.125,16)` à 185. |
| Haut, 48 ticks | En 31 ticks, premier contact, exclusif au coffre 11, à `(168.75,135,16)` à 216. Le contrôleur désigne le coffre sur l'axe nord ; latch vide et contrôle libre avant Carré. |

`A @24/26` s'exécute au tick 0 et le coffre, en
`(180,120,16)`, a l'animation 2. À cette position de contact
hors axe, `GetDirectionToTarget` donnerait **3** vers le héros ;
le coffre est en direction **0** avant Carré et y reste à
l'ouverture et après fermeture. Contrairement au banc sud
aligné, cette pose distingue une rotation vers le héros.

Carré pose le latch sur le seul coffre et exécute le F legacy
`0x0D @224` puis `0xFF @227` au tick 216. La page rendue correspond
à `Shared_S009_p0` ; `MenuOpen` est actif et `MessageBox` absent.
Carré ferme le menu à l'échantillon 364, le contrôle est libre
à 365 et Bas fait reculer le héros à 366, sans réouverture.
`G75` reste posé, `T0..T6` restent clairs et les deux enfants
absents à chaque échantillon. Le trajet reste hors de la zone
B : aucune trace B/C, donc aucune preuve du saut sur `G75`.

### Rejouer le banc et recette en jeu

Sur `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa272MapEventQualificationTests|FullyQualifiedName~InoaChestApproachTests' `
    --logger 'console;verbosity=detailed'
```

Le build et les **416 tests ciblés** passent, avec la
variante ajoutée à la sélection de T2.2.92. Les 17 bancs à
ancien résolveur restent hors lot.

**Recette en jeu en attente (🧪).** Refaire la scène B, prendre
le portail 3 et vérifier que le chargement effectif mène à
l'aile ouest. Suivre la rampe et la rangée 11, puis vérifier le
contact hors axe, le menu et l'orientation inchangée, fermer
avec Carré et reculer. La reconstruction ne valide ni le
chargement du `GameManager`, ni la sauvegarde. Aucun jeu
ni éditeur lancé.

## T2.2.94 : différentiel natif/legacy du coffre 11 de la carte 272

Deux builds du vrai sélecteur sur l'export autorisé : sans,
puis avec le seul tuple `272/Entities/11/F:129 @224 → Shared_S009`
(`0x09`, mode 0 sans rotation). La variable du banc choisit
uniquement l'attente de trace, jamais le dispatch. Les quatre
bancs de la carte passent dans les deux builds : sud, rangée 11,
visite B autonome et arrêt terrain de la rangée 10.

| Prise au pad | Contact et direction inchangés | Prise, fermeture, contrôle libre, recul |
|---|---|---|
| Sud, `G75` clair | Coffre 11 à lui seul, héros `(180,135,16)`. Direction du coffre 0, déjà face au héros sur cet axe. | Tick 2 ; échantillons 150, 151 et 152. |
| Rangée 11 après B, seul `G75` repris à l'arrivée reconstruite | Coffre 11 à lui seul, héros `(168.75,135,16)`. Direction 0 avant et après Carré, alors que se tourner vers le héros donnerait 3. | Tick 216 ; échantillons 364, 365 et 366. |

Dans les deux cas, même latch, même page `Shared_S009_p0`,
`MenuOpen` actif sans `MessageBox`, `A:129` et ses PC `24/26`
intacts, animation 2. Avant le portail de la rangée 11, la
trace complète de B et C est conservée : mêmes naissances
aux ticks 430/1057, mêmes destructions à 2009/2001 et même
écriture de `G75` à 2285. Dans le banc sud et après
reconstruction, `T0..T6` restent clairs et les deux enfants
absents.

Les empreintes comparent la trace ordonnée avec ses ticks et
les échantillons avant le premier tick puis après chaque
mise à jour : poses, statuts, animations et directions du
héros, du coffre et des deux enfants, PV, sol, contact, latch,
bits de contrôle, dialogue et page, `G75`, temporaires et
arrivée en attente. Seuls `F 0x0D @224` et `F 0xFF @227` sont
retirés de la trace, au tick de la prise concernée (2 ou
216), après preuve de leur présence en legacy et de leur
absence en natif. Aucune instruction n'est retirée de la
visite B précédant le portail.

### Rejouer les deux builds

Procédure historique à partir de `a8f0c900`, avec `$export` de
T2.2.57 en lecture seule et sans le tuple temporaire dans
l'arbre :

```powershell
function Measure-Map272Chest([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP272_CHEST_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Inoa272MapEventQualificationTests|FullyQualifiedName~InoaChestApproachTests' `
        --logger 'console;verbosity=detailed'
    $code = $LASTEXITCODE
    if ($code) { $run | Out-Host; throw 'Replay du coffre échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map272-chest-(?:b|row11|south)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map272Chest 0)
```

Ajouter temporairement la ligne suivante après `(13, 21, 129)`
dans `Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(272, 11, 129) => (0x09, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map272Chest 1)
if ($legacy.Count -ne 3 -or $native.Count -ne 3 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du coffre différentes ou manquantes'
}
```

Empreintes identiques mesurées :

```text
map272-chest-b=89D9250B5A6C5AAE9F2C55502A7EE78DD6A595C84DB185322F7C520FD062CA5F
map272-chest-row11=426D3A80131B8805B249F4B28AED3403064BEBE9D940F2930BF7A6EFE1E6B1E3
map272-chest-south=020BEACC893C9C4D7C437B49C0B97221550BEBB36E8D45EF592484DE4009F6C5
```

Retirer cette ligne même en cas d'échec, reconstruire et
vérifier le retour du legacy en exigeant encore le natif :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée après retrait' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    -e 'ALUNDRA_MAP272_CHEST_EXPECT_NATIVE=1' `
    --filter 'FullyQualifiedName~Map272ChestFirstApproachUsesOnlyTheSouthPadRoute|FullyQualifiedName~Map272ReconstructedPortalArrivalTakesTheLegacyChestViaRow11' `
    --logger 'console;verbosity=detailed'
```

Les deux attentes natives échouent sur les PC `224/227` revenus
aux ticks 2 et 216. Le build et les **416 tests ciblés** de
T2.2.93 passent après retrait, avec l'attente legacy par
défaut. Le tuple n'est pas livré ; un port éventuel de ce seul
F relève d'un lot distinct. Les 17 anciens bancs à résolveur
incompatible restent hors lot.

**Recette en jeu en attente (🧪).** Reprendre séparément la
prise sud de T2.2.90 et le parcours B, portail puis rangée 11
de T2.2.93, et comparer notamment le contact hors axe et la
fermeture avec retour du contrôle. Le chargement effectif du
`GameManager`, la sauvegarde et le saut B sur `G75` ne sont pas
démontrés ; aucun jeu ni éditeur lancé.

## T2.2.95 : seul le F du coffre 11 de la carte 272 devient natif

Seul `272/Entities/11/F:129 @224 → Shared_S009` entre dans
le sélecteur (`0x09`, mode 0 sans rotation). Le test exporté
vérifie aussi `A:129`, l'ouverture et le refus lorsque la
fenêtre est occupée. Aucun autre slot ni tuple n'est porté.
Le rapprochement de [T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles sur 483, 29 natifs sur 56 et
27 exclusions exactes**, tuples et opérandes compris. Seule
l'exclusion `272/11` est retirée.

### Rejouer le différentiel permanent dans un seul build

Avec `$export` de T2.2.57 en lecture seule :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~InoaChestApproachTests|FullyQualifiedName~Inoa272MapEventQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests.ExportedEntryMap272ChestSharedMenuMatchesLegacy'
```

Le natif utilise le dispatch par défaut ; le contretémoin le
désactive avant le premier tick avec
`ArcRun.ConfigureImmediateDialogueDispatch`, sans variable
d'attente ni crochet de production. Les bancs comparent
directement chaque échantillon et la trace ordonnée. Seuls
`F 0x0D @224` et `F 0xFF @227` sont masqués aux ticks 2 (sud)
et 216 (rangée 11), après preuve de leur présence en legacy et
de leur absence en natif. `A @24/26` et l'animation 2 restent
vérifiés, ainsi que l'intégralité des traces et échantillons de
la visite avant le portail (naissances B, cycles C et `G75`).
Le banc B autonome et l'arrêt terrain de la rangée 10 restent
des tests distincts.

Même contact exclusif, latch et page `Shared_S009_p0` avec
`MenuOpen` sans `MessageBox`. Direction du coffre inchangée à
0, alors que se tourner vers le héros hors axe donnerait 3 sur
la rangée 11. Fermeture, contrôle libéré et recul à 150/151/152
au sud, à 364/365/366 sur la rangée 11. `G75` demeure clair au
sud et seul présent après reconstruction ; `T0..T6` restent
clairs et aucun des deux enfants ne renaît.

Le build solution et les **416 tests ciblés** du périmètre de
T2.2.94 passent. Les 17 anciens bancs à résolveur incompatible
restent hors lot.

**Recette en jeu en attente (🧪).** Reprendre les deux approches
de T2.2.94 ; la seconde arrivée est reconstruite par le banc.
Le chargement effectif du `GameManager`, la sauvegarde et le
saut B sur `G75` ne sont pas démontrés.

**Première qualification candidate, non exercée :** sur la
carte 365, le coffre 6 a pour seule racine `F:130 @460`
(`0D 09 00 FF`), au rectangle exporté `(168,96,24,16)`.
Depuis le centre `(180,136,16)` de la cellule `(7,8)`, borner
une approche Haut à 18 ticks ou au premier contact, verrou ou
obstacle. Les cellules `(7,8)` et `(7,7)` ont hauteur 16 et
`walkability=0` ; `(7,6)`, cellule du coffre, a hauteur 80 et
`walkability=65`, donc le contact ne peut pas être déduit de
la pose. `MapEvents/0/B:129 @68` couvre toute la carte et teste
`G240` ; observer le verrou et les sites `0x2D` à `B @135` et
à `Entities/0/C:129 @294/@323` sans forcer le flag ni supprimer
les A/C. Le voisin `Entities/2/F:129 @456` reste distinct.
Ni contact, ni prise, ni activation ne sont exercés pour 365.
Voir [T2.2.96](#t2296--première-prise-legacy-du-coffre-6-de-la-carte-365)
pour l'essai de cette pose.

## T2.2.96 : première prise legacy du coffre 6 de la carte 365

Sur l'export en lecture seule, `ArcRun` fournit l'arrivée sud
`(180,136,16)` puis n'utilise que le vrai pad. Pas de flag
`G240`, de contact, de latch ni de position forcés après
l'arrivée. La limite était de 18 ticks Haut ; le test relâche
Haut au premier arrêt, après deux ticks.

| Échantillon | Observation |
|---|---|
| 0–1 | Coffre 6 de type 227 à la pose **runtime** `(180,120,16)`, distinct du rectangle exporté. Au premier tick Haut, le héros atteint `(180,135.1875,16)` sans contact. |
| 2 | À `(180,135,16)`, seul le coffre 6 raccourcit le pas nord de `-1.625` à `-0.1875` : son entité est l'obstacle du contrôleur, pas le terrain. Le latch est vide et le contrôle libre. |
| 3 | Carré seul : latch sur 6, `F:130` legacy exécute `0x0D @460` puis `0xFF @463` au tick 2. Page `Shared_S009_p0`, `MenuOpen` sans `MessageBox`. Direction du coffre 0 avant et après ; vers le héros sur cet axe, ce serait aussi 0, donc ce contact ne départage pas une éventuelle rotation. |
| 150–152 | Fermeture à 150, contrôle libre à 151, un tick Bas à 152 recule à `(180,135.8125,16)` sans rouvrir le dialogue. |

**Le B global tourne sans prendre le contrôle.** `B:129 @68`
teste `G240` au tick 0. Le chemin avec flag clair arrive à
l'attente `@73`. Aux ticks 2 et 150, `0x3B @75` et `0x04 @82`
ramènent à cette attente : les opérandes bornent le test du
runner à la cellule `(5,18,1)`, pas à toute la zone couverte par
le record B. `0x10 @87` est le site statique du verrou ;
il ne s'exécute pas et `ControlLocked` n'est jamais actif.
`G240` reste clair : ni son écriture `@169` ni la libération
du contrôle de la scène `@172` ne sont tracées. Le contrôle
à 151 vient de la fermeture du menu, pas de ce B.

Les A des records 0 et 2 s'exécutent au tick 0 (`@60` et `@28`) ;
leurs C `@176` et `@372` s'exécutent à partir du tick 1. Le
record 0 reste présent, type 260, animation 11 ; le record 2
reste présent, type 65, animation 0. Son F `@456` ne s'exécute
pas. Les `0x2D` statiques `B @135` et `C @294/@323` ne sont pas
atteints ; leurs records 1/3/4 restent absents. L'opcode
sonore `C @178` est tracé en mode dégradé dans le banc, pas
qualifié à l'écoute. Aucun différentiel ni port sur 365.

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa365ChestApproachTests|FullyQualifiedName~InoaChestApproachTests|FullyQualifiedName~Inoa272MapEventQualificationTests' `
    --logger 'console;verbosity=detailed'
```

Le build solution et les **417 tests ciblés** passent (périmètre
de T2.2.95 plus la prise 365). Les tests 272 sont inchangés et les
17 anciens bancs à résolveur incompatible restent hors lot.

**Recette en jeu en attente (🧪).** Vérifier qu'une arrivée
réelle permet cette approche sud et que le coffre est
sélectionnable avant le verrou. La pose fournie ne constitue
ni un trajet depuis une entrée réelle ni une qualification de
la branche B qui verrouille la scène.

## T2.2.97 : branche B verrouillée de la carte 365 au pad

Banc séparé de la prise sud. La pose d'arrivée `(132,280,16)`
est au centre de `(5,17)`, au nord de la cellule testée. Les
deux cellules `(5,17)` et `(5,18)` ont hauteur 16 et
`walkability=0` dans l'export ; leur frontière est à Y=288.
Douze ticks Bas bornent les 8 pixels à parcourir et laissent
le temps au test de zone de repasser. Le pad atteint
`(132,288.9375,16)` à l'échantillon 6, sans contact ni pas
raccourci. `0x3B @75` passe au tick 6 avec `G240` clair,
après les deux passages hors zone aux ticks 2 et 4. Le vrai
`0x10 @87` pose `ControlLocked` au tick 7, à
`(132,290.5625,16)` ; Bas est relâché après l'échantillon 8.
Aucun déplacement ni état n'est injecté après l'arrivée.

Après le verrou, seules les pressions requises par le système
de dialogue sont jouées (Carré quand le dialogue est ouvert,
aucune direction). Le budget de 3 000 mises à jour à 20 ms
borne les 16 pages exportées des cinq nœuds et les déplacements
et relais de la scène, avec 279 mises à jour de marge sur les
2 721 observées après l'échantillon 8.

| Dialogue de `C:129 @176` | Instruction → échantillon d'ouverture | Bits avec `ControlLocked` |
|---|---|---|
| `M365_S000` | `@230` tick 173 → 174 | `MessageBox` |
| `M365_S001` | `@242` tick 512 → 513 | `MessageBox` |
| `M365_S002` | `@255` tick 1220 → 1221 | `MessageBox` |
| `M365_S003` | `@312` tick 1795 → 1796 | `MenuOpen`, sans `MessageBox` |
| `M365_S004` | `@347` tick 2338 → 2339 | `MessageBox` |

Les premières pages correspondent aux lignes `_p0` de l'asset
compilé. B pose `T0/T1/T2` à `@114/@121/@128`, puis le C du
record 0 les efface après les trois premières fermetures à
`@234/@248/@259`. B pose `T3` à `@155` ; le record 0 pose `T4`
à `@288` et le `C:130 @372` du record 2 l'efface à `@412`
après son déplacement. Le record 0 efface `T3` à `@316` ;
B pose `T5` à `@162`, et le record 0 l'efface à `@363`.
Les temporaires `T0..T5` reviennent à zéro. Les `A @60/@28`
sont tracés séparément ; le `F @456` du record 2 n'est pas
joué, son relais `0x8064` reste clair et son C n'ouvre pas le
nœud `M365_S005`.

| Record (type 25) | Naissance `Loaded` au tick : site et pose | Échantillon `Normal` | Destruction au tick → échantillon absent |
|---|---|---|---|
| 1 | 1586, `B @135`, `(228,168,32)` | 1587 | `B @152` à 1625 → 1626 |
| 3 | 1714, `C @294`, `(228,144,32)` | 1716 | `C @309` à 1794 → 1796 |
| 4 | 2204, `C @323`, `(108,232,16)` | 2206 | `C @361` à 2725 → 2727 |

Les mêmes instances sont observées jusqu'à `FlagToDestroy`.
L'arrêt forcé du héros à `B @105` n'a pas d'entité en contact
X ; celui à `@146` a le record 1. Les records 2 et 0 touchent
le record 3 après leurs attentes `0x24` (`C @403` et `@301`),
puis le record 0 touche le record 4 à `@356`. Ces arrêts font
avancer la scène, sans blocage restant au budget. Le record 0
se désactive à `C @366` et disparaît ; le record 2 reste à
`(204,152,32)`. Les sons `0xBD` sont dégradés dans le harnais.

Au tick 2727, `B @169` pose `G240` sous verrou, puis `@172`
libère le contrôle. `@175` termine au tick 2728. Le banc
s'arrête à l'échantillon 2729 à `(205,167.238037109375,16)`,
sans F ni latch et sans approche du coffre. Un premier
tronçon ouest reste seulement borné pour une suite : les
cellules `(8,10)` et `(7,10)` sont à Z=16 et `walkability=0` ;
depuis l'arrêt mesuré, essayer au plus 24 ticks Gauche vers
X=180 ou jusqu'au premier obstacle. Cela ne démontre ni ce
trajet, ni le contact, ni une prise après la scène.

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa365MapEventQualificationTests|FullyQualifiedName~Inoa365ChestApproachTests' `
    --logger 'console;verbosity=detailed'
```

Le build solution et les **418 tests ciblés** passent (périmètre
de T2.2.96 plus ce banc B). Le banc sud est inchangé ; les
17 anciens bancs à résolveur incompatible restent hors lot.

**Recette en jeu en attente (🧪).** Rejouer depuis une arrivée
réelle à `G240` clair, vérifier le verrou, les dialogues et le
retour du contrôle. Ni transition réelle, ni sauvegarde, ni
saut B sur `G240` déjà posé, ni accès au coffre après la scène
ne sont qualifiés dans ce lot.

## T2.2.98 : prise legacy hors axe du coffre 6 de la carte 365 après B

Le banc rejoue la scène de T2.2.97 et poursuit dans le **même
`ArcRun`**, à `(205,167.238037109375,16)`, après l'écriture
`G240 @169` et la libération `@172` au tick 2727. Aucun flag
ni repositionnement ne sont injectés. Le banc B autonome
s'arrête encore à l'échantillon 2729 ; le banc sud ne change pas.

| Pad | Budget et arrêt | Observation du contrôleur |
|---|---|---|
| Gauche | Au plus 24 ticks pour franchir les 25 pixels vers X=180 ; 11 utilisés, à `(179.40625,167.238037109375,16)` (échantillon 2740). | Aucun contact, aucune réduction de pas ; cellules `(8,10)` et `(7,10)` libres à Z=16. |
| Haut + Gauche | Au plus 5 ticks jusqu'à X≤175 ; 3 utilisés, à `(173.8790283203125,164.36572265625,16)` (2743). | Aucun contact, aucune réduction. À l'ouest de l'axe du coffre, les colonnes 6 et 7 ont le même sol libre à Z=16 sur les rangées 8 à 10. |
| Haut | Au plus 28 ticks pour couvrir les ~36 pixels jusqu'au bord nord de la rangée 8, à une cadence mesurée de 1.625 pixel par tick avec marge. Premier contact à 19 ticks, à `(173.017333984375,135,16)` (2762). | Seul le coffre 6 raccourcit le pas de `-1.625` à `-0.35375977` ; pas d'obstacle latéral ni de verrou. |

La remontée directe depuis la fin du tronçon ouest touchait
aussi le coffre, mais donnait une direction vers le héros
de 0. Le court déplacement diagonal reste sur le terrain
mesuré et rend la mesure discriminante : au contact final,
se tourner vers le héros donnerait **2**, alors que le coffre
reste à **0**, avant et après Carré.

Au tick 2762, le latch prend le coffre et le seul F tracé de
la visite est `0x0D @460`, puis `0xFF @463` en legacy. La page
est `Shared_S009_p0` avec `MenuOpen` sans `MessageBox`.
Fermeture à 2910, contrôle libre à 2911 et recul Bas à 2912,
à Y=135.8125, sans réouverture. Le F voisin `@456` ne
s'exécute pas. `G240` reste posé, toute la banque temporaire
reste vide et aucun record 0/1/3/4 ne renaît. Après la scène,
B répète seulement son PC terminal `@175` : pas de nouvelle
évaluation `@68` ni de saut sur `G240` démontré.

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa365MapEventQualificationTests|FullyQualifiedName~Inoa365ChestApproachTests' `
    --logger 'console;verbosity=detailed'
```

Le build solution et les **419 tests ciblés** passent (périmètre
de T2.2.97 plus la prise après B). Le filtre par classes exclut
les anciens résolveurs, dont
`AnimationSoundTests` (cas `Animation5To365`), qui ne trouve
pas d'export dans un ancêtre de ce worktree.

**Recette en jeu en attente (🧪).** Rejouer le trajet continu
après le vrai déclenchement de B, puis le contact hors axe et
la prise. Le banc ne qualifie ni l'arrivée réelle, ni une
revisite avec `G240` déjà posé, ni la sauvegarde. Aucun port.

## T2.2.99 : différentiel natif/legacy du coffre 6 de la carte 365

Deux builds du vrai sélecteur sur le même export, sans puis
avec le seul tuple `365/Entities/6/F:130 @460 → Shared_S009`
(`0x09`, mode 0 sans rotation). Les trois bancs passent dans
les deux builds : sud, scène B autonome, et prise hors axe
après cette même scène B, sans changer d'`ArcRun`.

| Prise au pad | Contact et direction dans les deux builds | Prise, fermeture, contrôle libre, recul |
|---|---|---|
| Sud, `G240` clair | Coffre 6 seul, héros `(180,135,16)` ; direction 0, déjà face au héros. | Tick 2 ; échantillons 150, 151 et 152. |
| Après B, `G240` réellement écrit | Coffre 6 seul, héros `(173.017333984375,135,16)` ; direction 0 avant et après Carré, alors que se tourner vers le héros donnerait 2. | Tick 2762 ; échantillons 2910, 2911 et 2912. |

Les deux prises gardent le latch du coffre, la page
`Shared_S009_p0` et `MenuOpen` sans `MessageBox`. Le parcours
continu conserve les traces A/B/C et les cinq dialogues de B :
quatre avec `ControlLocked|MessageBox`, le quatrième avec
`ControlLocked|MenuOpen`. Les naissances des records 1/3/4
restent aux ticks 1586/1714/2204, leurs disparitions aux
échantillons 1626/1796/2727, et `G240 @169` et la libération
`@172` au tick 2727. Ensuite, aucun temporaire ni renaissance ;
B ne fait que répéter `@175`. Au sud, B reste en attente.
Le F voisin `@456` ne s'exécute sur aucun des deux trajets.

Les empreintes SHA-256 couvrent les instructions dans leur
ordre d'exécution et les états avant le premier tick puis
après chaque frame, y compris durant B : poses et déplacement,
contacts, PV et sol, état/animation/direction des acteurs,
latch, bits de contrôle, dialogue et page, `G240` et banque
temporaire. Le banc exige le seul F `0x0D @460`, puis
`0xFF @463` en legacy, et aucune trace F en natif. Seuls
ces deux événements exacts sont masqués dans l'empreinte,
au tick de la prise concernée (2 ou 2762).

### Rejouer les deux builds

Sur l'arbre historique `e061fd9a`, sans le tuple temporaire, avec `$export`
en lecture seule :

```powershell
function Invoke-Map365Chest([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP365_CHEST_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Inoa365MapEventQualificationTests|FullyQualifiedName~Inoa365ChestApproachTests' `
        --logger 'console;verbosity=detailed'
}
function Measure-Map365Chest([int]$expectNative) {
    $run = Invoke-Map365Chest $expectNative
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Replay du coffre échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map365-chest-(?:after-b|south)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map365Chest 0)
```

Ajouter temporairement cette ligne après `(272, 11, 129)` dans
`Alundra\Events\EventProgramRunner.ImmediateLocalDialogues.cs` :

```csharp
(365, 6, 130) => (0x09, ImmediateMenuMode, FaceHero: false),
```

```powershell
$native = @(Measure-Map365Chest 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes du coffre différentes ou manquantes'
}
```

La variable ne change que l'attente de trace, pas le dispatch.
Empreintes identiques mesurées :

```text
map365-chest-after-b=3413171135D9C1B215811920338F339A160D563B605C12D860129A762A271694
map365-chest-south=D2AE15EA2A1FA349E892F21A683F2952F22922CC7871CDA7FD779CFA990405F9
```

Après retrait du tuple, `Invoke-Map365Chest 1` reconstruit et
doit donner deux échecs sur `Assert.Empty` : F `@460/463`
réapparaît aux ticks 2 et 2762, tandis que le banc B autonome
reste vert. Ce contrôle négatif est vérifié. Le build sans
tuple et les **419 tests ciblés** passent avec l'attente
legacy (par défaut), anciens résolveurs hors périmètre.

**Recette en jeu en attente (🧪).** L'accord des deux builds
permet de proposer ce seul tuple dans un lot distinct ;
aucun port n'est livré ici. Ni l'arrivée réelle, ni le saut
de B lors d'une revisite avec `G240`, ni la sauvegarde et le
rechargement ne sont démontrés.

## T2.2.100 : seul le F du coffre 6 de la carte 365 devient natif

Seul `365/Entities/6/F:130 @460 → Shared_S009` entre dans le
sélecteur (`0x09`, mode 0 sans rotation). Le recensement de
[T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles sur 483, 30 natifs sur 56 et
26 exclusions exactes**, tuples et opérandes compris. Seule
l'exclusion `365/6` est retirée. Le test ciblé sur l'entrée
exportée vérifie aussi le refus lorsque la fenêtre est occupée.

Dans un seul build, les bancs sud et après B rejouent les deux
prises au pad : natif par défaut et contretémoin désactivé
avant le premier tick via `ArcRun.ConfigureImmediateDialogueDispatch`.
Chaque état échantillonné et chaque instruction ordonnée sont
comparés directement, sans variable d'attente ni empreinte.
Seuls `F 0x0D @460` et `F 0xFF @463` sont masqués aux ticks
2 et 2762, après preuve de leur présence exacte en legacy et
de leur absence en natif. Le F voisin `@456` ne part jamais.

Contact exclusif, latch et page `Shared_S009_p0` concordent,
avec `MenuOpen` sans `MessageBox`. Le coffre reste à 0, même
hors axe quand se tourner vers le héros donnerait 2. La
fermeture, le retour du contrôle et le recul restent à 150/151/152 au
sud et à 2910/2911/2912 après B. Le banc sud garde `G240` clair.
Dans l'autre parcours, la scène et la prise partagent le même
`ArcRun` : traces A/B/C, cycles des records 1/3/4, cinq
dialogues et bits de contrôle, et véritable écriture de `G240`
suivie de la libération concordent. Après B, pas de temporaire
ni de renaissance ; seul `B @175` se répète. Le banc B
autonome reste distinct et ne prend pas le coffre.

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa365MapEventQualificationTests|FullyQualifiedName~Inoa365ChestApproachTests|FullyQualifiedName~ImmediateLocalDialogueTests.ExportedEntryMap365ChestSharedMenuMatchesLegacy'
```

Le build solution et les **419 tests ciblés** passent, avec
le même périmètre que T2.2.99 et sans les anciens résolveurs.

**Recette en jeu en attente (🧪).** Rejouer les deux prises,
dont le trajet hors axe après le déclenchement réel de B.
L'arrivée réelle, le saut B lors d'une revisite avec `G240`
et la sauvegarde/rechargement ne sont pas démontrés.

**Prochaine qualification bornée par l'export, non exercée :**
`358/Entities/12/F:131 @440 → Shared_S009` (`0D 09 00 FF`)
reste exclu. Le rectangle du coffre est `(168,96,24,16)` ;
les cellules `(7,8)` et `(7,7)` ont hauteur 16 et
`walkability=0`, contre 80 et 65 à `(7,6)`. Depuis la pose
locale candidate `(180,136,16)`, essayer au plus 18 ticks
Haut, jusqu'au premier contact, verrou ou obstacle, sans
imposer l'issue. Distinguer le B local `@52` (rectangle de
cellules `(24,7)` à `(43,21)`) du B global `@168` et leurs
sites de naissance `@69/117` et `@220/268` vers les records
1/2 ; ne les attribuer à des acteurs que s'ils s'exécutent.
Les F voisins `@424/432` restent distincts. La demande
d'arrivée depuis 220 est observée en T2.2.45, pas son
chargement ; la pose candidate n'est pas cette arrivée.

## T2.2.101 : première prise legacy du coffre 12 de la carte 358

[`Inoa358ChestApproachTests`](../Alundra.Tests/Arcs/Inoa358ChestApproachTests.cs)
fournit seulement la pose locale `(180,136,16)` à `ArcRun`,
sur l'export en lecture seule. Aucun flag, acteur, contact,
latch ni déplacement n'est injecté après l'arrivée. Haut seul,
budgété à 18 ticks, est relâché après deux ticks :

| Échantillon | Observation au pad |
|---|---|
| 1 | Héros à `(180,135.1875,16)` ; le premier pas Haut passe sans contact ni réduction. |
| 2 | Héros à `(180,135,16)`, cellule `(7,8,1)`. Seul le coffre 12 en `(180,120,16)` réduit le pas de `-1.625` à `-0.1875`, sans obstacle latéral, latch ni verrou. |

| Entrée et sites du recensement | Ce que le banc observe |
|---|---|
| `MapEvents/0/B:129 @52`, zone `(24,7)` à `(43,21)` ; `0x2D @69/117` vers 1/2 | B local et sites non exécutés. |
| `MapEvents/1/B:130 @168`, sur toute la carte ; `0x2D @220/268` vers 1/2 | Au tick 0, `0x3B @168` teste les colonnes 39–40, lignes 8–10 et niveaux 0–3. Hors zone, `0x04 @175` rejoint `0xFF @306`, seul PC ensuite répété. Aucun site de naissance atteint. |
| Record 0 : `A:130 @36`, `F:130 @432` | Record 0 chargé, puis normal ; A suit `@36/43/48` au tick 0, son F ne part pas. |
| Record 1 : `A:129 @32`, `C:129 @308` ; record 2 : `C:130 @360`, `F:129 @424` | Records 1/2 absents aux échantillons ; aucun de ces A/C/F ni naissance dans la trace. Les sites statiques ne prouvent aucun cycle d'acteur. |

Carré au tick 2 fixe le latch sur le seul coffre 12 et
exécute `F 0x0D @440`, puis `0xFF @443` en legacy. La page
`Shared_S009_p0` s'ouvre en `MenuOpen` sans `MessageBox`.
Le coffre reste en direction 0, déjà face au héros sur cet
axe : ce banc ne distingue pas une prise sans rotation d'une
orientation vers le héros. Fermeture au pad à l'échantillon
150, contrôle libre à 151, recul Bas à 152 (Y=135.8125),
sans réouverture.

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Inoa358ChestApproachTests|FullyQualifiedName~Inoa365ChestApproachTests|FullyQualifiedName~Inoa365MapEventQualificationTests' `
    --logger 'console;verbosity=detailed'
```

Le build solution et les **420 tests ciblés** passent
(périmètre de T2.2.100 plus le banc 358, sans les anciens
résolveurs).

**Recette en jeu en attente (🧪).** Vérifier l'accès au sud,
la prise et la reprise du contrôle. La demande d'arrivée
sur 358 depuis 220 est observée en T2.2.45, mais ce banc
ne charge pas cette arrivée. Il ne qualifie ni les scènes B
ni un retour en jeu ou une sauvegarde. Aucun port ; 358/12
reste exclu.

## T2.2.102 : arrivée reconstruite de 220 vers 358, scène non déclenchée

Le banc sud de T2.2.101 reste distinct. Le nouveau banc rejoue
la visite legacy de T2.2.45 : `B 0x53 @105` demande la carte
358 au tick 105 (échantillon 106), à `(900,168,32)`, avec
animation `0x00`, direction 0 et effet 0. `G0x0037` est
fourni au départ sur 220, tandis que `G0x0039/003A/003B`
sont écrits par B `@96/99/102`. Ce sont les seuls persistants
observés à la demande ; `G0x0038` n'en fait pas partie.
Le relais temporaire `0x8003` est observé sur 220 mais
n'est pas repris.

Un second `ArcRun` reprend ces persistants et la demande sans
changer la pose, l'animation ni la direction. Le harnais
vérifie l'animation demandée et ne saute que la chaîne de
reset `0x36 → Idle`, comme pour les bancs existants ; ici,
le héros est déjà en Idle. Le héros adopté est à
`(900,168,32)`, cellule `(37,10,2)`. Aucun chargement par
`GameManager`, flag injecté en cours de visite, contact forcé
ou prise du coffre sur 358.

| Point d'entrée | Trace observée jusqu'à l'arrêt |
|---|---|
| B local `@52` | `0x11 @52` au tick 0, sans verrou préalable ; puis onze attentes `0x36 @53` sur `G0x0038` clair (ticks 0 à 10). Les naissances `@69/117` ne sont pas atteintes. |
| B global `@168` | Test de zone `@168` et saut `@175` au tick 0, hors colonnes 39–40. Seul `0xFF @306` se répète ensuite. Ni verrou ni sites `@220/268`. |
| A/C et F | A du record 0 : `@36/43/48` au tick 0. Aucun C, aucune naissance des records 1/2, aucun F (`@424/432/440` inclus). Pas de dialogue ni de cycle de verrouillage/libération. |

Haut seul est borné à 14 ticks : 16 pixels vers le centre
de la rangée 9 à environ 1.625 pixel par tick, avec marge.
Le banc s'arrête au premier pas réduit, à l'échantillon
11 : `(900,151,32)` dans `(37,9,2)`, `-1.625` demandé,
`-1.5625` réalisé, sans contact d'entité. La cellule nord
`(37,8)` passe de hauteur 2 à 3 et de `walkability=0`
à 1 par rapport à la rangée 9. Aucun détour n'est rejoué.
Le premier prérequis logique de B local reste un producteur
légitime de `G0x0038` à établir ; le B global a déjà terminé
dans cette visite, sans preuve d'une évaluation dans sa zone.

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~SharedMenuSpawnQualificationTests|FullyQualifiedName~Inoa358ChestApproachTests' `
    --logger 'console;verbosity=detailed'
```

Le build et les **421 tests ciblés** passent (périmètre de
T2.2.101 plus ce banc, sans anciens résolveurs). Les deux
classes ci-dessus passent de nouveau après ajout de la
vérification explicite des écritures de flags sur 220.

**Recette en jeu en attente (🧪).** Vérifier l'arrivée via
la vraie transition, puis la condition du premier B et l'accès
à sa scène sans imposer de flag ou de pose. Les suites des
deux B, les cycles des records 1/2, les F voisins et la
sauvegarde ne sont pas qualifiés. Aucun port.

## T2.2.103 : producteurs et consommateurs de G0x0038

L'inventaire hors ligne trouve **quatre mises à 1 de `G0x0038`** :
trois sur 357 et une sur 359, toutes reliées à une entrée du
census. 220 ne touche pas ce bit ; sur 358, seul
`MapEvents/0/B:129 @52` le lit (`0x36 @53`, attente du bit
posé). Le B couvrant toute la carte 358, `B:130 @168`, ne
l'utilise pas : son embranchement est le test de zone.

| Écriture persistante | Préconditions et suite décodées |
|---|---|
| `359/MapEvents/0/B:129 @16`, `0x05 @67` | Zone de cellules `(35,15)` à `(47,26)`. Attend la fin du dialogue à `@17`, puis `G0x0037 @18`. Crée le record 0 à `@21`, verrouille à `@24`, marche avec collision et attend la libération des relais `T0x83E8/T0x83E9`. Le `C:129 @84` du record 0 efface ces relais à `@118/144`, après le dialogue et les déplacements associés. Après la dernière marche, B efface `G0x0022` et `G0x0037` à `@61/64`, pose `G0x0038`, puis demande **357 `(2,23,13)`** à `@72` (`0x53`). |
| `357/Entities/2/C:130 @1008`, `0x05 @1098` | Record 2 créé par `MapEvents/2/B:131 @228`, site `@254`, dans la cellule `(5,33)`. B attend `G0x0039` clair et `T0x80C7` posé. Le producteur du relais teste `(5,33,10)`. |
| `357/Entities/4/C:132 @1180`, `0x05 @1264` | Record 4 créé par `MapEvents/3/B:132 @264`, site `@290`, dans `(23,41)`. B attend `G0x003A` clair et `T0x812B` posé. Le producteur du relais teste `(23,41,3)`. |
| `357/Entities/6/C:134 @1344`, `0x05 @1428` | Record 6 créé par `MapEvents/4/B:133 @300`, site `@326`, dans `(26,54)`. B attend `G0x003B` clair et `T0x818F` posé. Le producteur du relais teste `(26,54,1)`. |

Sur 357, `MapEvents/7/B:136 @344` produit ces trois relais aux
sites `@501/513/525` après les tests de cellules et des
persistants associés. Les trois C suivent la même logique :
si `G0x0044` et `G0x0045` sont tous deux clairs, le C pose
`G0x0044` ; s'ils diffèrent, il pose `G0x0045`. Ces deux cas
sautent l'écriture de `G0x0038`. Les branches
où les deux sont posés (`0x33 @1036/1202/1366`) passent par
des dialogues, des déplacements et des attentes avant
l'écriture. Chacune demande ensuite **227 `(39,8,3)`**,
respectivement à `@1135/1301/1465`, pas 358.

Le même record 0 de 357 peut consommer le flag : si
`G0x0022` est clair, `A:129 @56` teste `G0x0038 @61` et
peut emprunter la branche de verrou ; `C:129 @920` l'attend
à `@925`, verrouille à `@928` et l'efface par `0x06 @935`
après l'attente de déplacement `@931`, avant de rendre le
contrôle `@943`. `G0x0022` posé envoie ce C ailleurs
(`@949`). Le départ de 359 efface précisément `G0x0022`
avant de poser `G0x0038` : la conservation du bit sur 357
jusqu'à un autre portail ne peut donc pas être supposée.

**Trajet amont candidat, non exercé.** Le portail 1 de 357,
à `(2,22)`, désigne 359 `(38,25,0)` dans l'export ; la
cellule de destination a hauteur 1 et `walkability=0` et
est déjà dans la zone B de 359. Le premier banc à borner
suivrait la prise effective de ce portail avec `G0x0037`
légitimement obtenu (`221/Entities/2/C:129 @324`, non
rejoué dans ce lot ; voir [T2.2.104](#t22104--écriture-de-g0x0037-sur-la-carte-221)).
Le départ vers 357 dans ce même C (`@307`,
après `G0x0022 @304`) relève d'une autre branche, pas
d'une preuve de transport de `G0x0037`. Sur 359, observer le
verrou puis suivre les relais sans les forcer jusqu'au
premier blocage ou à `@67/72`. Si ces PC sont atteints,
mesurer le départ puis la consommation éventuelle
à `357/C @935` avant toute demande vers 358. Le portail 0
de 357 désigne 358 `(5,18,0)`, hors zone du B local à
l'arrivée : ni l'accès à ce portail ni la conservation de
`G0x0038` jusque dans la zone ne sont établis.

Les demandes directes restent distinctes : `220/B:130
@105` vers 358 `(37,10,2)`, observée sans `G0x0038` en
T2.2.102, et `217/B:129 @150` vers 358 `(39,8,3)`,
statique et dans la zone du B global (attente de `T0x8064`
à `@48` sur 217, puis relais de scène). Ce dernier chemin
n'établit pas le prérequis `G0x0038` du B local.

### Périmètre et reproduction hors ligne

Sur **483 cartes indexées**, tous les compagnons sont lisibles
et le census ne signale aucun problème de décodage sur ses
racines. Le seul homonyme temporaire est
`93/Entities/4/C:133 @400`, lecture `0x30 @483` et écriture
`0x05 @548` de **`T0x8038`**, sans effet sur `G0x0038`.
Aucun résultat supplémentaire ne vient des entrées locales
de table sans lien résolu. Les six références de programme
**à banque globale** (`C:1/4/10` des records 0/1/2/3/4/9
sur 60) restent non résolues, sans utiliser le repli local.
La banque du programme et celle du flag sont indépendantes.

Utiliser le census et le décodeur du même build, d'abord
sur 217/220/221/357/358/359, puis sur l'index complet.
Le décodeur suit les sauts et considère les deux issues
conditionnelles, sans prouver qu'elles surviennent en jeu.
Le relevé compare les opérandes little-endian aux PC
décodés et contrôle la taille et l'absence de chevauchement
des instructions retenues. Il ne couvre ni les octets hors
des chemins décodés, ni les appels ou affectations
dynamiques non résolus, ni les écritures indirectes par
dialogues/Yarn, données de sauvegarde ou code natif.
Il n'établit donc pas une absence globale de producteur.

Dans PowerShell, après compilation du traducteur, avec
`$export` en lecture seule :

```powershell
$bin = (Resolve-Path .\tools\AlundraEventTranslator\bin\Debug\net9.0-windows).Path
$lib = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'Alundra.dll'))
$translator = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'AlundraEventTranslator.dll'))
$binding = [Reflection.BindingFlags]'Static,NonPublic'
$read = $translator.GetType('AlundraEventTranslator.EventEntryCensus').GetMethod('Read', $binding)
$walk = $translator.GetType('AlundraEventTranslator.EventProgramWalk').GetMethod('Walk', $binding)
$docType = $lib.GetType('Alundra.Events.EventProgramDocument')
$sizes = [Alundra.Events.EventOpcodeSizeTable]::Entries
$maps = $read.Invoke($null, @($export, $null)).Maps
$index = Get-Content (Join-Path $export 'Maps\world-index.json') -Raw | ConvertFrom-Json

function Measure-Flag0038($selected) {
    foreach ($map in $selected) {
        if ($map.CompanionDiagnostic -or $map.ScanIssues.Count) { throw "Census incomplet : $($map.Map)" }
        $linked = @($map.References.Entry) + @($map.UnprovenSites.Target) |
            Where-Object Body -eq 'EntryInBlob' | ForEach-Object { "$($_.Slot):$($_.Byte)" }
        $world = Join-Path $export $index.([string]$map.Map)
        $stem = [IO.Path]::GetFileNameWithoutExtension($world)
        $json = Get-Content (Join-Path (Split-Path $world) "events\$stem.events.json") -Raw | ConvertFrom-Json
        $doc = [Activator]::CreateInstance($docType)
        $doc.Codes = [int[]]$json.Codes
        $c = $doc.Codes
        foreach ($slot in 'A','B','C','D','E','F') {
            $table = $json."EventCodes${slot}Table"
            for ($i = 1; $i -lt [Math]::Min(128, $table.Count); $i++) {
                $start = $table[$i]
                if ($start -lt 0 -or $start -ge $c.Length) { continue }
                $root = "${slot}:$(128+$i)"
                $decoded = $walk.Invoke($null, @($doc, [int]$start, $null))
                $end = -1
                foreach ($pc in ($decoded.Keys | Sort-Object)) {
                    $op = [byte]$decoded[$pc]
                    if (!$sizes.ContainsKey($op)) { continue }
                    $size = $sizes[$op].Size
                    if ($size -le 0 -or $pc + $size -gt $c.Length) { continue }
                    $overlap = $pc -lt $end
                    $end = [Math]::Max($end, $pc + $size)
                    $at = if ($op -in 0x33,0x34) { 1,3,5,7 } elseif (
                        $op -in 5,6,0x30,0x31,0x32,0x35,0x36,0x7B,0x7C,0x80,0x81) { 1 }
                    foreach ($offset in $at) {
                        $value = $c[$pc+$offset] -bor ($c[$pc+$offset+1] -shl 8)
                        if ($value -notin 0x0038,0x8038) { continue }
                        if ($overlap -or ($decoded.Keys | Where-Object { $_ -gt $pc -and $_ -lt $pc + $size })) {
                            throw "Frontière ambiguë : $($map.Map)/$root @$pc"
                        }
                        '{0}/{1} @{2} -> @{3} {4:X2} {5:X4} linked={6}' -f $map.Map,$root,$start,$pc,$op,$value,($root -in $linked)
                    }
                }
            }
        }
    }
}
$near = @(Measure-Flag0038 ($maps | Where-Object Map -in 217,220,221,357,358,359))
$all = @(Measure-Flag0038 $maps)
if ($maps.Count -ne 483 -or $near.Count -ne 8 -or $all.Count -ne 10) { throw 'Relevé inattendu' }
$all
```

Le même parcours des PC décodés donne les transitions
`0x53` (carte en opérande 1/2, cellule en 3/4/5) et les
conditions des producteurs ci-dessus ; les portails sont
relevés séparément dans la couche `Portals` des `.tileMap`.
La procédure reproduit exactement les dix sites retenus :
huit pour le bit persistant autour de 220/358, deux de plus
pour son homonyme temporaire dans le corpus. Aucun rapport
brut n'est publié.

**Recette en jeu en attente (🧪).** Aucun producteur ni
chargement supplémentaire n'a été joué, et aucune
continuation avec `G0x0038` déjà posé sur 358 n'est démontrée.
Aucun test de gameplay ou changement de production.

## T2.2.104 : écriture de G0x0037 sur la carte 221

**Entrées et conditions décodées.** Le census de 221, sans anomalie
de parcours, relie le record `Entities/2` (Septimus, chargé par
`IsEnabled=1`) à `A:129 @28`, `C:129 @60` et `F:130 @348`.
`A @28` rend le contrôle au chargement ; sans interaction, `C @81/82`
attend `T0x8002`. Le F de ce record pose ce temporaire à `@348` et
verrouille à `@351` ; C l'efface à `@87`. Si `G0x0037` est déjà posé,
`C @90` prend la réponse locale `@100/101`, rend le contrôle et
redémarre. Le repositionnement `@70` est également réservé au bit
déjà posé avec `T0x83E8` clair. Aucun de ces deux chemins ne produit
le bit persistant.

| Accès avec `G0x0037` clair | Condition et relais |
|---|---|
| `C @109–127` | Pose `T0x83E8`, garde le verrou et ouvre `M221_S002` (`@114`). Le marqueur de page d'identifiant 999 pose le temporaire `T0x83E7` (`999 \| 0x8000`) via `YarnBindings.SetTextFlag`. `@119/122` l'attend puis l'efface. `0x44 @125` lit le premier choix et `0x51 @126` demande la fermeture ; ce résultat ne branche pas la suite. |
| `C @136–199`, `MapEvents/1/B:130 @48` | La caméra suit le propriétaire et `@138` sélectionne sa marche selon sa direction. Avec `M221_S003`, `C @193` pose `T0x83E9` et `@196` attend qu'il soit effacé. Dans la zone `(32,5)..(50,27)`, B attend ce bit, tourne le héros à `@51`, l'efface à `@53` et redémarre. `MapEvents/0/B:129 @32` attend un autre temporaire, `T0x8065`, et n'intervient pas dans la prise. |
| `C @204–221` | `M221_S004` porte le second marqueur 999, sur sa deuxième page ; `@209/212` attend puis efface `T0x83E7`. `0x44 @215` donne 1 pour la première option (Oui), 0 pour la seconde (Non) ; `@216` demande la fermeture sans changer le résultat. Après fermeture, `0x03 @218` saute à `@234` pour Oui ; Non passe par `@221` vers `@320`. |
| `C @320–335` | Non ouvre `M221_S007` et attend sa fermeture à `@323`, puis `0x05 @324` pose `G0x0037` (`+264` depuis `@60`). `@327` rend la caméra au héros, `@334` le contrôle, et `@335` redémarre C. |

La branche Oui mène aux activations des records 4/5/6 (`@254/256/258`)
et au départ `0x53 @307` vers 357, cellule `(2,23,13)`, après
`G0x0022 @304` ; ce n'est pas le site d'écriture de `G0x0037`.
Cette branche n'a pas été jouée.

**Banc legacy distinct.** Le portail 8 de 219 occupe une seule
cellule `(2,22)` ; l'export désigne 221, tuile `(38,25)`, Z 0.
La règle de `WarpDirector.BeginDeparture` donne le centre
`(924,408,0)`, animation `0x36`, direction `0x10` (index 1 des
flags `0x5001`). Le banc utilise la table de remappage identité
et reconstruit cet enregistrement dans `ArcRun` : l'adoption
relève le héros au sol à `(924,408,16)` ; le harnais passe ensuite
l'animation de chargement à Idle. Le portail lui-même, le trajet
dans 219 et le chargement via `GameManager` ne sont pas exercés.
L'autre arrivée de 219 (portail 7) n'est pas substituée à celle-ci.

- Sans état injecté, Haut jusqu'à l'allée, Droite puis Haut
  donnent le contact avec le seul record 2 à l'échantillon 156,
  pose `(1116.75,293,16)`, sans verrou ni latch avant Carré.
  Le trajet produit trois seconds pas le long d'un mur.
- Carré prend le F legacy `@348/351/352` au tick 156 ; C
  consomme le relais au tick 157. Droite/Croix (et Carré pour
  avancer le texte) passent par la vraie manette : Oui au premier
  choix et Non au second. Les attentes du marqueur se lèvent aux
  ticks 192 et 773 ; `C @193` et `B @53` posent puis effacent
  `T0x83E9` aux ticks 417/418. L'autre B reste à `@32`.
- Le refus bifurque au tick 832. Le bit, clair au départ et
  jusqu'à l'écriture, est posé à `@324` au tick 913, constaté à
  l'échantillon 914 encore verrouillé. La caméra suit de nouveau
  le héros ; le contrôle est rendu au tick 914 (échantillon 915).
  À l'échantillon 916, Bas déplace le héros à `(1116.75,293.8125,16)`
  sans latch, le bit restant posé. Aucune demande de warp.

Build de la solution et 7 tests réussis, sélectionnés par classes
`Inoa221GateQualificationTests`, `SharedMenuSpawnQualificationTests`
et `Inoa358ChestApproachTests`. Les deux bancs 358 et le banc 220
ne sont pas modifiés ; ce dernier reçoit toujours `G0x0037` en
précondition. **Recette en jeu en attente (🧪)** : ce lot ne démontre
ni transport du bit vers 220/357/359, ni sauvegarde, ni parcours de
`G0x0038`.

## T2.2.105 : sortie de 221 après le refus

**Sortie retenue : `221/Portals/1`.** Les portails 0/1/2 de 221
désignent 219 ; les portails 3/4 restent sur 221. Sur les huit racines
liées de 221 (census sans anomalie, parcours aux frontières décodées),
le seul `0x52/53` est `C:129 @307`, précédé de `G0x0022 @304` sur
la branche Oui. Aucun `0x38`, `0x9B` ni `0x9C` lié ne remappe la
destination ou ne change la disponibilité du warp sur 221 dans ce
périmètre. Non revient au héros à `@327/334` après l'écriture à
`@324` sans demander de départ.

Le portail 1 occupe `(38,25)` et désigne `219`, tuile `(2,22)`, Z 0,
flags `0x0001`. C'est la sortie inverse de l'entrée est reconstruite
en T2.2.104. La cellule porte le bit sol de portail, pas le bit trou.
Il faut le warp autorisé, le contrôle libre, le héros sur cette
cellule face au sud (direction d'animation 0) et Bas maintenu.
Le milieu de la tuile de destination donne `(60,360,0)`, animation
`0x36`, direction et effet 0. Le banc observe 219 comme index
effectivement demandé, sans supposer un remappage du portail vers 357.

**Mesure dans le même `ArcRun`.** Le banc producteur reste autonome ;
un second test rejoue sa scène jusqu'à l'échantillon 915 et poursuit
depuis la pose `(1116.75,293,16)`, sans repositionnement, flag ni contact
imposés. Les budgets des trois segments sont de 30, 90 et 55 ticks.
Bas rejoint l'allée à 938, Gauche atteint `(925.40625,330.375,16)` à
1017, puis Bas dans l'axe du passage d'une tuile. Un premier essai
tournant un tick plus tard a buté sur le terrain à `(921.75,376,16)` ;
le banc retenu tourne avant le centre pour tenir compte de l'élan,
sans contourner l'obstacle par un changement de pose. Il s'arrête au
premier contact/obstacle ou à la première demande. La demande
survient à l'échantillon **1066** (151 ticks après le retour du
contrôle) depuis `(924.1875,408,16)` ; `G0x0037` est encore posé.
L'enregistrement de `WarpDirector` correspond aux paramètres
ci-dessus ; aucun `0x52/53` exécuté ni tick supplémentaire pour
charger 219.

**Suite possible, non qualifiée.** Depuis cette demande vers 219,
l'export donne `219/Portals/0` à `(30,26)` vers `220 (5,18,0)`.
T2.2.45/T2.2.102 ont mesuré séparément la demande de `220/B:130
@105` vers 358 avec `G0x0037` fourni en précondition, et non le
trajet depuis 219. Sur 358, `Portals/0` à `(5,18)` désigne
`357 (30,26,0)`, puis `357/Portals/1` désigne 359 ; l'arrivée
demandée par 220 est sur la tuile `(37,10)` de 358, pas sur son
portail 0. Le prochain prérequis est de qualifier depuis l'arrivée
demandée en 219 l'accès au portail 0 et la demande vers 220 avec
le bit posé. Ce graphe ne prouve ni accès continu à 357/359, ni
chargement `GameManager`, ni transport effectif du flag, ni parcours
de `G0x0038`.

Build de la solution et 8 tests ciblés réussis (`Inoa221GateQualificationTests`,
`SharedMenuSpawnQualificationTests`, `Inoa358ChestApproachTests`).
**Recette en jeu en attente (🧪).**

## T2.2.106 : premier obstacle sur 219 après le retour de 221

**Reconstruction.** Le départ de T2.2.105 est rejoué jusqu'à la
demande effective de `221/Portals/1` ; la banque persistante
contient alors exactement `G0x0037`. Un `ArcRun` distinct reprend
l'enregistrement vers 219 `(60,360,0)`, animation `0x36`, direction
et effet 0, et ce seul persistant en précondition. Le temporaire
`T0x83E8` de la scène de refus n'est pas repris. L'adoption place
le héros au sol `(60,360,208)`, tuile `(2,22)` ; le harnais passe
ensuite l'animation de chargement à Idle. Aucun chargement par
`GameManager` ni transport réel du flag n'est testé.

**Borne vers `219/Portals/0`.** Le portail cible occupe `(30,26)`
et désigne 220, tuile `(5,18)`, Z 0. Ses flags `0x5001` requièrent
un warp autorisé, le contrôle libre, Haut et la direction
d'animation 1. La destination théorique est `(132,296,0)`,
animation `0x36`, direction `0x10`, effet 0 ; aucune demande ne
l'a confirmée dans ce banc. Depuis l'arrivée, la première branche
du trajet suit la rangée 22 vers l'est : les cellules 11 à 14 ont
`walkability=0` mais passent d'une hauteur 13 (plateau) à 11
(pentes en 12 et 13, puis plat en 14). Le banc maintient Droite
avec un budget de 140 ticks et s'arrête au premier contact,
pas écourté ou départ. À l'échantillon **110**, pose
`(325,360,175)`, tuile `(13,22)`, le contrôleur écourte le pas
horizontal de `2.296875` à `1.8671875` pixels. Aucun contact
d'entité, latch, verrou, boîte ni désactivation du warp ; aucun
enregistrement d'arrivée en attente. `G0x0037` est toujours le
seul persistant.

**Relais réellement observés sur 219.** `MapEvents/0/B:129 @28`
et `1/B:130 @128` jouent et modulent les sons `0xC8/0xCB` selon
la position ; `2/B:131 @240` atteint la mise à volume nul
`@318`, puis attend dans sa boucle de zone. `3/B:132 @340`
crée ses effets d'ambiance (`0xA2 @340..436`) et atteint `@444`.
Aucun remappage `0x38`, départ scripté `0x52/53` ou changement
de permission `0x9B/9C` exécuté.

**Seule suite bornée, non exercée :** depuis l'arrêt mesuré,
essayer Bas au pad pendant au plus 14 ticks, jusqu'au centre de
la rangée 23 (`y=376`) ou au premier contact, verrou ou pas
écourté. La cellule voisine `(13,23)` est à hauteur 10, pente
plate et `walkability=0` ; cela justifie de sonder cette descente,
pas de présumer qu'elle est franchissable. Pas de demande ni de
chargement de 220, ni de recette de sauvegarde, de `G0x0038` ou
de passage vers 357/359.

Build de la solution et 9 tests ciblés réussis (`Inoa221GateQualificationTests`,
`SharedMenuSpawnQualificationTests`, `Inoa358ChestApproachTests`).
**Recette en jeu en attente (🧪).**

## T2.2.107 : détour sud et second obstacle sur 219

Le banc autonome de T2.2.106 s'arrête toujours à l'échantillon
110. Le nouveau banc rejoue la demande de `221/Portals/1`,
reconstruit l'arrivée en 219 avec le seul persistant mesuré
`G0x0037`, puis reprend exactement le trajet jusqu'au pas
écourté à `(325,360,175)`. Aucun état ni pose n'est imposé
après l'arrivée sur 219.

| Segment au pad, sur le même `ArcRun` | Mesure |
|---|---|
| Bas, 14 ticks au plus, centre de la rangée 23 à `y=376` | Seuil franchi en 11 ticks (échantillon 121), pose `(326.1484375,377.015625,175.5)`, tuile `(13,23)`. Aucun contact, verrou ou pas écourté. |
| Droite le long de la rangée 23, 170 ticks au plus | Premier pas écourté après 139 ticks (échantillon 260), pose `(661,377.8046875,160)`, tuile `(27,23)`. Pas horizontal `2.4375 → 0.6796875` pixels, aucune entité touchée. |

La rangée 23 est plate, de hauteur 10 et `walkability=0`
jusqu'à la colonne 28 ; `(29,23)` monte à 15. La borne est
le bord `x=696` de cette cellule, à environ 370 pixels du
départ : 170 ticks couvrent la distance au pas horizontal
de `2.4375` pixels avec marge pour la mise en mouvement.
L'arrêt survient plus tôt, au bord dont la cellule voisine
au sud-est `(28,24)` est déjà à hauteur 14 : l'empreinte
déborde sur la rangée 24 même si le centre reste en 23.
Le banc n'essaie pas une autre trajectoire.

`G0x0037` reste posé et seul persistant aux deux arrêts. Le
contrôle et le warp restent libres, sans latch ni dialogue.
Les B d'ambiance continuent, notamment les modulations
`B:129 @68/@49` et le volume nul puis l'attente de zone
`B:130 @215/@223`. Aucun `0x38`, `0x52/53` ou `0x9B/9C`
exécuté, aucune demande de portail. Le portail 0 vers 220
reste hors d'atteinte de ce trajet.

Build de la solution et 10 tests ciblés réussis
(`Inoa221GateQualificationTests`, `SharedMenuSpawnQualificationTests`,
`Inoa358ChestApproachTests`). **Recette en jeu en attente (🧪)** :
aucun chargement réel, sauvegarde, `G0x0038` ni passage vers 357/359.

## T2.2.108 : demande de 220 par le portail 0 de 219

**Itinéraire retenu avant toute nouvelle entrée pad.** Le prérelevé
relit le `.tileMap` de 219 et échantillonne `CellsCollisionField.TrySampleGround`
au pied `160 + 3` (marches de 3 px) avec le masque du héros
`0x10041`. L'empreinte horizontale du prefab mesure 21 × 15 px
et est décalée de `(0.5,0.5)` ; les coins logiques du portail
sont distincts du seul centre de tuile. Les enveloppes ci-dessous
incluent le débordement de l'empreinte et la marge aux virages.
Chacun des 5 602 échantillons, recouvrements compris, est
marchable à hauteur 160, sur des cellules plates (pente `4`).
Le test relit les mêmes bandes.

| Segment retenu | Enveloppe au sol, pixels inclus | Budget pad |
|---|---|---|
| Gauche pour dégager l'angle `(28,24)`, hauteur 14 | `x=640..671`, `y=370..385` | 12 ticks, jusqu'à `x≤655` |
| Bas à l'ouest du relief | `x=640..666`, `y=370..449` | 48 ticks, jusqu'à `y≥439` |
| Droite au sud du relief, passé le front montant | `x=640..743`, `y=430..449` | 48 ticks, jusqu'à `x≥729` |
| Haut dans l'axe du portail, sans mordre la cellule `(31,26)` de hauteur 11 | `x=719..743`, `y=416..449` | 20 ticks jusqu'à `y≤425`, puis un tick neutre et Haut |

Sur `(30,26)`, le sol du portail (`0x80` en propriété de
terrain) occupe `x=720..743, y=416..431`. La fenêtre en Y où
les quatre coins logiques sont tous sur ce sol est d'environ
un pixel autour de `y=423..424`, d'où le freinage avant le
dernier appui. La montée au nord et l'épaule est ne sont pas
présumées franchissables.

**Demande observée.** Le test distinct rejoue la demande de 221
et le détour de T2.2.107 jusqu'au second arrêt de 219 (échantillon
260). Sans repositionnement ni injection, Gauche, Bas puis Droite
atteignent leurs bornes aux échantillons 264, 303 et 335. Haut
arrive devant le seuil à 346, `(730.46875,424.1171875,160)`.
Un tick neutre amène à `y=423.3046875` sans déclencher le
portail. L'appui Haut suivant donne à l'échantillon **348**
la demande vers **220 `(132,296,0)`, animation `0x36`,
direction `0x10`, effet 0**. À cet instant, le héros est sur
`(30,26)` en `(730.46875,423,160)`, face au nord (animation
directionnelle 1), les quatre coins portent le bit de sol
`0x8000` et `G0x0037` est le seul persistant, encore posé.
Le pas nord est écourté de `-1.21875` à `-0.3046875` au même
échantillon que la demande, sans contact d'entité ni verrou
préalable. Seuls les B d'ambiance déjà recensés s'exécutent ;
aucun remappage, départ scripté ni changement de permission
de warp n'est tracé.

Le banc s'arrête sur la demande : aucun tick de chargement
de 220, transport réel, sauvegarde, `G0x0038` ou passage vers
357/359 n'est démontré. Le coffre 358/12 reste exclu du port.
Build de la solution et 11 tests ciblés réussis
(`Inoa221GateQualificationTests`, `SharedMenuSpawnQualificationTests`,
`Inoa358ChestApproachTests`). **Recette en jeu en attente (🧪).**

## T2.2.109 : premier blocage sur 220 depuis le portail de 219

**Arrivée reconstruite, sans pose de substitution.** Le banc
rejoue la production de `G0x0037` sur 221 et la demande effective
de `219/Portals/0` à l'échantillon 348. Il reprend dans un
`ArcRun` distinct l'arrivée 220 `(132,296,0)`, animation `0x36`,
direction `0x10`, effet 0, et seulement `G0x0037` mesuré au
départ. L'adoption place le héros au sol à `(132,296,16)`,
tuile `(5,18)` ; le harnais passe ensuite l'animation de
chargement à Idle. Le banc T2.2.45/102 à `(180,150,16)` est
conservé et ne fournit pas la pose de ce scénario.

**Trajet et verrou observés.** Haut puis Droite parcourent
le sol de hauteur 1, `walkability=0`, jusqu'à l'allée de la
salle ouest. Les budgets au pad sont de 30, 95 et 40 ticks
pour Haut, Droite puis Bas. À l'échantillon 110, Bas rejoint
`(327,274.875,16)` dans le rectangle interne de
`MapEvents/0/B:129` (`x=11..16`, `y=17..19`, Z 1).
Le B avait trouvé `G0x0036` clair à `@32` ; `@36` teste la
zone, `@45` verrouille, `@53` déplace le héros vers le nord
et `@58` pose `T0x8000`. Le record 0 répond à ce temporaire
par `Entities/0/C:129 @153`, marche à `@166` jusqu'au test
de distance `@168`, puis vers le sud sous `0x0B @177`
(distance demandée 48).

**Premier obstacle, échantillon 289.** Le héros verrouillé
est à `(327,194.03125,16)` ; le record 0, à
`(326.25,180.03125,16)`, touche le héros. Le contrôleur
écourte son pas sud de `1` à `0.53125` pixel. C attend
encore à `@177` et B à `@64`. Aucun dialogue n'est ouvert,
`T0x8000` est posé, le warp n'est pas désactivé et aucune
arrivée n'est en attente. `G0x0037` est toujours le seul
persistant : `G0x0036`, `G0x0038` et
`G0x0039/003A/003B` sont clairs. Le prochain prérequis est de
faire franchir au record 0 son attente de distance, depuis
la même arrivée, puis de mesurer son dialogue `@185`,
l'écriture `G0x0036 @213` et le retour du contrôle `B @67`,
sans déplacer le héros sous verrou ni injecter le relais.

**Branche est non atteinte.** Le B de T2.2.45/102 est
`MapEvents/1/B:130 @72`, zone `(24,7)..(43,30)`. Aucun de
ses PC n'est exécuté dans ce banc : ni contrôle de `G0x0037`
`@73`, ni naissance 3 `@76`, ni attente `T0x8003 @78`.
Le F automatique du record 3 (`@252/260/261`) n'est pas
pris, et les écritures `@96/99/102` ainsi que la demande
358 `@105` `(900,168,32)`, animation/direction/effet 0,
restent établies seulement par les bancs antérieurs. Aucun
autre portail, coffre ou chargement de 358 n'est exercé.

Build de la solution et 12 tests ciblés réussis
(`Inoa221GateQualificationTests`, `SharedMenuSpawnQualificationTests`,
`Inoa358ChestApproachTests`). **Recette en jeu en attente (🧪)** :
aucun chargement via `GameManager`, sauvegarde, trajet 357/359 ni
port du coffre 358/12 démontré.

## T2.2.110 : reprise du relais ouest sur 220 par la colonne 14

**Pourquoi décaler avant le verrou.** `B @53` (`0x1F`, distance
80) marche vers le nord en mémorisant sa propre pose de départ. Le
seuil est testé sur chaque axe et le script peut aussi terminer sur
`ForceAdjusted` (pas demandé sans progrès), sans détour. En
revanche, `C @177` (`0x0B`, distance 48) relance l'animation de
marche et n'avance qu'après 48 pixels depuis son propre repère sur
l'un des axes. Ce PC n'a ni minuterie ni sortie sur contact ;
le détour du runtime est réservé au terrain et ne s'engage pas
quand `XCollisionEntity` désigne le héros. Le pas réduit de T2.2.109
conservait `0.53125` pixel de progrès : cet échantillon ne mesure
pas à lui seul un arrêt durable. Comme le héros a fini sa marche
avant ce contact et reste verrouillé dans l'axe de l'acteur,
le nouveau banc évite cet alignement **avant** le verrou au lieu
d'attendre ou de déplacer le héros sous contrôle du script.

**Un seul trajet.** Le banc T2.2.109 reste autonome. Le nouveau
banc refait la demande de `219/Portals/0` après la vraie écriture
de `G0x0037` sur 221, puis ouvre un `ArcRun` distinct sur 220 à
partir de `(132,296,0)`, animation `0x36`, direction `0x10`, effet 0,
avec `G0x0037` seul. Le champ de collision confirme le sol de
hauteur 16 dans les enveloppes du trajet Haut/Droite/Bas et de la
marche scriptée au nord. Le seuil au pad passe de X324 à X352
dans l'allée, pour une entrée en colonne 14, toujours dans la zone
de `B @36`. Le héros se verrouille à l'échantillon 121 en
`(353.8125,274.875,16)`, 26.8125 pixels à l'est de la première
entrée. Face à l'axe X326.25 du record 0, l'écart de 27.5625
pixels dépasse les demi-largeurs cumulées des boîtes (10.5 + 10
pixels, décalage local X du héros de +0.5). Aucune entrée
directionnelle ne suit le verrou.

| Tick de trace | Observation |
|---|---|
| 121 → 171 | `B @53` parcourt 80.03125 pixels vers le nord sans `ForceAdjusted`. Après l'arrêt de la marche, le héros se stabilise à `(353.8125,194.03125,16)`. `B @58` pose `T0x8000` et `@64` attend. |
| 254 → 304 | Le record 0 part de `(326.25,136,16)` à `C @177`. Il atteint `@181` après 48.5 pixels vers le sud, sans contact avec le héros. |
| 305 → 669 | `C @185` ouvre `M220_S000` (texte local `0x80`) ; le pad ne sert qu'à avancer la boîte. `C @189` reprend après fermeture. |
| 804 → 805 | `C @210` a effacé `T0x8000` ; `C @213` pose réellement `G0x0036` sous verrou, puis `B @67` restitue le contrôle. |

Arrêt dès la restitution, sans nouvelle direction au pad. Seuls
`G0x0036` et `G0x0037` persistent ; `G0x0038/0039/003A/003B`
restent clairs. Aucun warp n'est demandé, le warp n'est pas
désactivé pendant la reprise, et ni B est, ni naissance 3,
ni `T0x8003`, ni coffre ne sont exercés. Build et 13 tests ciblés
réussis (`Inoa221GateQualificationTests`,
`SharedMenuSpawnQualificationTests`, `Inoa358ChestApproachTests`).
**Recette en jeu en attente (🧪)** : reproduire le même décalage
après l'arrivée via `GameManager` et vérifier la scène jusqu'au
retour du contrôle. Le banc ne valide ni ce chargement, ni la
sauvegarde, ni un trajet 357/359, ni la demande de 358 ou son
coffre 358/12.

## T2.2.111 : demande du portail interne de 220

**Même arrivée et même scène ouest.** Un banc distinct rejoue la
vraie demande de `219/Portals/0` avec `G0x0037` obtenu sur 221,
reconstruit l'arrivée `(132,296,0)` sur 220 et reprend le décalage
de T2.2.110. À l'échantillon 806 (tick de trace 805), `B @67` a
rendu le contrôle avec `G0x0036` réellement écrit par `C @213`.
Le héros est à `(353.8125,194.03125,16)` ; le même `ArcRun` continue,
sans pose empruntée aux anciens bancs ni injection.

**Accès borné.** La colonne 17 coupe la traversée directe de
l'étage sur les rangées 6–29 : le champ de collision la refuse
avec le masque du héros. L'export donne `220/Portals/2` au pied
du trajet ouest, sur `(10,21)..(10,22)`, cible 220
`(36,22,0)`, drapeaux `0xA007`. Les enveloppes d'alignement
et de descente sont marchables à Z16. Entre les rangées 21 et
22, les deux pentes des colonnes 12 et 11 élèvent le sol
de 16 à 48, sans hausse supérieure à 1 pixel par pixel
vers l'ouest (pas franchissable du contrôleur : 3 pixels).

| Pad | Budget | Échantillon et pose mesurés |
|---|---:|---|
| Gauche | 20 | 815, `(333.09375,194.03125,16)` |
| Bas | 106 | 913, `(331.875,352.46875,16)` |
| Gauche | 52 | 947, `(250.21875,353.28125,48)`, tuile `(10,22)` |

**Premier obstacle à la continuité : une transition de monde.**
Le dernier pas ouest de `−2.4375` pixels est accepté en entier, avec
`CombinedVramFlagsAND=0x8004` (le bit trou est testé avant le sol
de portail). Le verrou est à 0, aucune désactivation du warp
ni contact d'entité. La demande effective en attente est
**220 `(876,376,0)`**, animation `0x36`, direction `0x08`, effet 0.
La rangée d'arrivée est 23 plutôt que 22 : le calcul conserve
le décalage d'une rangée entre le point touché et le début du
portail. La demande arme le gel, même quand la carte cible a le
même identifiant ; le banc s'arrête sans la consommer. Le prochain
prérequis est de qualifier cette arrivée interne exacte et l'accès
qu'elle donne à la zone du B est, sans importer une pose antérieure.

Seuls `G0x0036` et `G0x0037` persistent à la demande. Le B est
`@72`, la naissance `@76`, le F automatique du record 3, `T0x8003`,
les écritures `G0x0039/003A/003B` et `@105` vers 358 restent non
observés dans ce trajet ; `G0x0038` est clair. Aucun coffre ni
chargement de 358. Build et 14 tests ciblés réussis
(`Inoa221GateQualificationTests`, `SharedMenuSpawnQualificationTests`,
`Inoa358ChestApproachTests`). **Recette en jeu en attente (🧪)** :
vérifier le transport interne et sa pose d'arrivée via `GameManager`.
Ni ce chargement, ni la sauvegarde, ni un trajet 357/359 ni le
port de 358/12 ne sont démontrés.

## T2.2.112 : demande de 358 depuis le portail interne de 220

**Point de départ mesuré.** Le banc rejoue la demande réelle de
`220/Portals/2` au terme du relais ouest, puis la reconstruit dans
un `ArcRun` distinct : `(876,376,0)`, animation `0x36`, direction
`0x08`, effet 0. Seuls `G0x0036` et `G0x0037` sont repris ;
ni pose des bancs T2.2.45/102 ni temporaire importé. Le sol place
le héros à `(876,376,32)`, tuile `(36,23)`, dans la zone B est.
Avant le premier tick, record 3 et `T0x8003` sont absents.
Le tick neutre 0, sans déplacement du héros, exécute
`MapEvents/1/B:130 @72` (contrôle), `@73` (test de `G0x0037`),
`@76` (naissance à `(960,152,32)`, avec F `132` automatique),
puis `@78` (attente de `T0x8003`).

**Prise au pad.** Le champ de collision confirme le sol marchable
à Z32 sous les quatre enveloppes. Le trajet remonte par la colonne
36, traverse l'allée, remonte par la colonne 38 pour éviter les
cellules hautes ou bloquées, puis tourne à droite dans la rangée 9.

| Pad | Budget | Échantillon et pose mesurés |
|---|---:|---|
| Haut | 68 | 61, `(876,279.3125,32)` |
| Droite | 26 | 80, `(921.09375,278.5,32)` |
| Haut | 85 | 158, `(922.3125,152.5625,32)` |
| Droite | 18 | 165, `(937,151.75,32)` : pas écourté sur le record 3 |

Après relâchement du pad, au tick de trace 165, B attend encore
à `@78` quand `Entities/3/F:132 @252` déplace **le record 3**
à `(960,192,32)` sans déplacer le héros. Le F verrouille à
`@260` et pose `T0x8003 @261`, sans Carré, latch ni dialogue.
B reprend à `@81` au tick suivant, fait marcher le héros à
`(956.5,151.75,32)`, puis attend sous verrou. Au tick 236,
`@96`, `@99`, `@102` posent successivement `G0x0039`,
`G0x003A`, `G0x003B`, et `0x53 @105` demande effectivement
**358 `(900,168,32)`**, animation 0, direction 0, effet 0.
À l'arrêt, échantillon 237, les seuls persistants sont
`G0x0036/0037/0039/003A/003B` ; `G0x0038` est resté clair.

Build et 15 tests ciblés réussis (`Inoa221GateQualificationTests`,
`SharedMenuSpawnQualificationTests`, `Inoa358ChestApproachTests`).
**Recette en jeu en attente (🧪)** : reproduire le transport interne
et vérifier le relais est jusqu'à la demande. Le banc n'exerce ni
chargement via `GameManager`, ni chargement de 358, coffre,
sauvegarde ou trajet 357/359. Le port de 358/12 reste exclu.

## T2.2.113 : premier contact sur le trajet sud de 358

**Provenance.** Le banc rejoue la demande `220/B @105` issue de
la progression 221 → 219 → 220 (T2.2.112), et la reconstruit dans
un `ArcRun` distinct sur 358. Le héros adopté est exactement à
`(900,168,32)`, tuile `(37,10,2)`, animation et direction 0, effet 0.
Seuls `G0x0036/0037/0039/003A/003B` sont repris et restent inchangés.
Ni `G0x0038` ni temporaire `T0x8003` ne sont importés ; les bancs
T2.2.101 et T2.2.102 restent autonomes.

**B observés.** Au tick neutre 0, le B local exécute `0x11 @52`
sans verrou préalable, puis attend à `0x36 @53` sur `G0x0038`
clair jusqu'au contact. Le B global teste `(39..40,8..10,0..3)`
à `@168`, saute à `@175` hors zone puis termine à `@306` ;
seul ce dernier PC se répète. Aucun C, F ou spawn des records
1/2 n'est observé, ni dialogue ou verrou.

**Une seule approche, pas de prise nord.** `358/Portals/0`
est en `(5,18)` et vise 357 `(30,26,0)`, dans l'autre salle.
Le trajet pédestre envisagé vers cette salle passe par
`358/Portals/2`, de `(39,22)..(39,23)` vers 358 `(11,21,0)`
(drapeaux `0xF007`). Avant tout pad sur 358, le champ de collision
confirme un sol à Z32 sous l'empreinte dans l'allée sud de la
colonne 38, puis à travers la rangée 18 jusqu'à la colonne 36.
La descente de cette colonne est plate ; au raccord des rangées
22 et 23, les pentes 37/38 descendent de Z32 à Z0 sans saut de
plus d'un pixel par pixel vers le trou. Ce contrôle qualifie
le terrain de l'itinéraire, pas le passage entre les entités.

| Pad | Budget | Échantillon et pose mesurés |
|---|---:|---|
| Droite | 18 | 11, `(923.15625,168,32)`, aucun contact |
| Bas | 86 | 22, `(924.375,185,32)`, tuile `(38,11,2)`, contact avec le record 0 à `(912,200,32)` |

**Premier obstacle.** Le pas sud demandé de `1.625` pixels est
réduit à `1.5625` par le corps du record 0. Arrêt sans autre
entrée au pad : pas de latch, dialogue, désactivation du warp
ni demande quelconque. Les segments vers la colonne 36 et la
rampe ne sont pas exercés. Le prérequis de recette est de vérifier
au pad un dégagement latéral autour du record 0 dans les rangées
10–11, sans interaction ni substitution de la pose, avant de
revendiquer l'accès au portail interne. Ce contact ne démontre
pas une inaccessibilité générale.

Build et 16 tests ciblés réussis (`Inoa221GateQualificationTests`,
`SharedMenuSpawnQualificationTests`, `Inoa358ChestApproachTests`).
**Recette en jeu en attente (🧪).** Aucun coffre, chargement
de 357, trajet vers 359, sauvegarde, écriture de `G0x0038`,
chargement via `GameManager` ou port du coffre 358/12.

## T2.2.114 : de Jess au bord du portail interne de 358

**Une seule variante, en amont du contact.** Le banc T2.2.113
reste autonome. Le nouveau rejoue la même demande `220/B @105`
et reconstruit 358 à `(900,168,32)`, animation/direction/effet 0,
avec `G0x0036/0037/0039/003A/003B` seuls. Avant le pad, le banc
mesure les volumes réels : la boîte du héros fait `21×15×32`
avec un décalage local `(0.5,0.5,16)` ; celle de Jess fait
`20×14×32`, décalage `(0,0,16)`, en `(912,200,32)`.
À Y183.4375, le bord nord du héros est déjà dans la rangée 11.
En tournant à droite, la dérive au sud porte son bord à Y192.25,
à 0.75 pixel de Jess. Une fois X938 atteint, le bord ouest du
héros est au moins à X928, à 6 pixels du bord est de Jess.
Ces marges dépassent celle du contrôleur ; le champ de collision
confirme le sol à Z32 sous les enveloppes. Le retour par la rangée
18 rejoint la colonne 36 et la rampe déjà bornée.

| Pad | Budget | Échantillon et pose mesurés |
|---|---:|---|
| Droite | 18 | 11, `(923.15625,168,32)` |
| Bas | 14 | 21, `(924.375,183.4375,32)`, avant contact |
| Droite | 12 | 28, `(940.21875,184.25,32)` |
| Bas | 76 | 95, `(941.4375,292.3125,32)`, Jess dégagé |
| Gauche | 34 | 122, `(876.84375,293.125,32)` |
| Bas | 54 | 168, `(875.625,367.0625,32)` |
| Droite | 43 | 199, `(949,367.875,0)`, tuile `(39,22,0)` |

**Premier obstacle et limite.** Le dernier pas est réduit de
`2.4375` à `1.46875` pixels sans contact d'entité, au bord
de la colonne 40 (hauteur 6 et masque bloquant sur les rangées
22–23). À l'échantillon 199, les attributs du héros valent
`0x8004` sur la tuile de `358/Portals/2` ; le bit trou était
clair à l'échantillon précédent. Le détecteur lit les attributs
avant le déplacement du tick, et les sondes du sol les mettent
à jour ensuite. **Aucune demande n'est en attente à l'arrêt** ;
aucun tick supplémentaire n'est joué. La recette manuelle doit
vérifier le tick suivant depuis cette pose, sans imposer de
déplacement. La continuité de la route reste non qualifiée,
sans preuve que le portail soit inaccessible.

`B @53` attend `G0x0038` jusqu'au tick 158 puis sort de sa zone ;
le B global réitère sa fin. Aucun C, F, latch, contact de Jess,
spawn ni verrou ; le warp n'est pas désactivé et les cinq
persistants restent inchangés. Build et 17 tests ciblés réussis
(`Inoa221GateQualificationTests`, `SharedMenuSpawnQualificationTests`,
`Inoa358ChestApproachTests`). **Recette en jeu en attente (🧪)** :
aucun transport interne, chargement `GameManager`, trajet
357/359, sauvegarde ni coffre 358/12 qualifié.

## T2.2.115 : demande interne et portail ouest de 358

**Demande interne mesurée.** Le banc T2.2.114 reste autonome
et s'arrête à l'échantillon 199. Un banc distinct rejoue la même
progression depuis 221 jusqu'au bord, puis avance exactement un
tick avec Droite toujours maintenue. Le détecteur lit le bit trou
`0x4` déjà présent sur `(39,22)` avant le déplacement. À
l'échantillon 200 (tick 199), le héros reste en `(949,367.875,0)`
et `358/Portals/2` arme la demande vers 358 `(276,344,0)`,
animation `0x36`, direction `0x18`, effet 0. La demande reste
en attente ; le banc ne consomme pas la transition.

**Arrivée reconstruite, preuve distincte.** Un autre `ArcRun`
reprend cette demande mesurée, avec seulement les cinq persistants
`G0x0036/0037/0039/003A/003B` présents au départ. L'adoption
relève normalement le héros à `(276,344,47)` sur la pente ; le Z
de la demande reste 0. Avant le pad, le champ de collision confirme
la descente de toute l'empreinte vers Z16, puis le sol plat sous
le couloir de la colonne 13, la traversée ouest et la bouche du
portail. La boîte du héros (`21×15×32`, décalage `(0.5,0.5,16)`)
et la dérive au changement de direction laissent passer la
colonne 5 sans imposer de pose ni de mouvement.

| Pad | Échantillon et pose mesurés |
|---|---|
| Droite | 25, `(333.28125,344,16)`, pied de la rampe |
| Haut | 75, `(334.5,263.5625,16)`, rangée 16 |
| Gauche | 158, `(133.40625,262.75,16)`, axe de la colonne 5 |
| Bas | 178, `(132.1875,294.4375,16)`, bit portail encore clair |
| Neutre, un tick | 179, `(132.1875,295.25,16)`, tuile `(5,18,1)`, bit sol `0x8000` et orientation Bas |
| Bas, un tick | 180, `(132.1875,296,16)`, première demande |

Au tick 179, le détecteur arme `358/Portals/0` avant la
résolution du déplacement : le même tick réduit le pas H2
de `1.21875` à `0.75` pixel sur le terrain, sans contact
d'entité. La demande vise 357 `(732,424,0)`, animation `0x36`,
direction 0, effet 0. Le B local ne s'exécute pas à l'ouest ;
le B global prend `@168 → @175 → @306` puis réitère sa fin.
Ni verrou préalable, C/F, dialogue, latch, naissance, ni
temporaire `T0x8003` ; le même ensemble de cinq persistants
reste inchangé sur les deux bancs, sans `G0x0038`.

Build et 19 tests ciblés réussis (`Inoa221GateQualificationTests`,
`SharedMenuSpawnQualificationTests`, `Inoa358ChestApproachTests`).
**Recette en jeu en attente (🧪)** : rejouer les deux franchissements
sans la couture de reconstruction. Aucun transport `GameManager`,
chargement de 357, passage vers 359, coffre ou sauvegarde n'est
qualifié ici.

## T2.2.116 : premier verrou sur 357 depuis le portail ouest de 358

**Deux preuves distinctes.** Le banc T2.2.115 reste autonome.
Le nouveau rejoue la demande réelle de `358/Portals/0` à
l'échantillon 180 : 357 `(732,424,0)`, animation `0x36`,
direction et effet 0. Un autre `ArcRun` reconstruit ce record
avec `G0x0036/0037/0039/003A/003B` seuls, sans temporaire.
L'adoption relève le héros à `(732,424,160)`, tuile `(30,26,10)`,
sans changer le Z0 demandé. Le contrôle est initialement libre
et le warp autorisé.

**Une route bornée avant le pad.** Le portail 1 occupe `(2,22)`
et vise 359 `(38,25,0)` ; ses drapeaux `0x5001` demandent
Haut, une direction d'arrivée d'indice 1 et l'effet 0.
Le champ de collision confirme une sortie par l'ouest du
portail d'arrivée, puis par le sud du record 11, sans longer
le relief au nord des colonnes 29–30. L'enveloppe du héros
(`21×15×32`, décalage `(0.5,0.5,16)`) passe par le plateau Z160
jusqu'à la rangée 23, remonte l'escalier de la colonne 13
vers Z208, puis rejoint la terrasse ouest par la colonne 10.
Les volumes des deux Septimus sont pris en compte : le
record 11 en `(684,432,160)` est contourné à l'est puis au sud,
et le record 0 en `(60,392,208)` reste au sud de l'approche
de la tuile `(2,22)`. Les quatre sondes doivent encore tenir
sur cette tuile pour lire le bit sol ; seule la géométrie est
vérifiée au-delà des premiers pas.

**Premier obstacle, échantillon 2 (tick 1).** Gauche déplace
d'abord le héros à `(730.78125,424,160)`, sans verrou. Sur le
tick suivant, Gauche reste maintenue sans nouvel appui, mais
`357/Entities/11/C:136` teste `G0x05FC` clair à `@1508`,
verrouille le contrôle (`0x04`) à `@1513`, oriente le héros
vers le bas avec l'animation cible 1 à `@1514`, puis attend
à `@1518`. Arrêt en `(730.171875,424.8125,160)`, sans pas
écourté ni contact. Le warp n'est pas désactivé globalement,
mais le contrôle n'est plus libre ; aucune demande n'est
armée. Aucun tick de plus n'est joué.

Le **record 0** suit `A:129 @56 → @61 → @66 → @67 → @111` :
`G0x0022` et `G0x0038` clairs le laissent se désactiver à `@66`.
Son `C:129 @920` ne s'exécute pas ; le test de `G0x0022` et
l'attente de `G0x0038 @925` de ce C sont des conditions lues
dans l'export, non exercées. Les B observés démarrent en
`@112/192/336/344/540/640/752/852` : `@112` attend `T0x8064`
sur les deux ticks et `@344` revient à son attente après le test
du pad à `@345` sous Gauche. Les cinq persistants restent
inchangés ; pas de `G0x0022`, `G0x0038`, `G0x05FC`,
`T0x8003` ou `T0x8064`, ni latch, F ou naissance.

**Recette en jeu en attente (🧪).** Reprendre d'abord le relais
du record 11 jusqu'à la restitution naturelle du contrôle
(`C @1682` pose `G0x05FC`, `@1685` libère le contrôle selon
l'export, non exercés), puis vérifier le trajet et le portail
1. Le verrou mesuré ne démontre pas l'inaccessibilité du
portail après le relais. Build et 20 tests ciblés réussis
(`Inoa221GateQualificationTests`, `SharedMenuSpawnQualificationTests`,
`Inoa358ChestApproachTests`). Aucun chargement de 359,
preuve `GameManager`, coffre ou sauvegarde.

## T2.2.117 : restitution du contrôle par le record 11 sur 357

Le banc du premier verrou reste autonome. Le nouveau rejoue la
demande réelle de `358/Portals/0`, reconstruit 357 à partir du
record `(732,424,0)`, animation `0x36`, direction/effet 0, et
retrouve `C:136 @1513` au tick 1. Après le verrou, le pad ne
donne aucune direction : seulement Carré lorsque le dialogue
est ouvert, avec relâchement pour les appuis attendus. Ni choix
ni temporaires importés. Budget de 2 752 ticks : les deux ticks
d'approche, 450 pour les 18 temporisations (`0x37`, entrées
comprises), 1 900 pour les quatre boîtes et sept pages sous
Carré, 400 pour les distances scriptées (328 px demandés) et
l'attente d'animation.

| PC du C du record 11 | Comportement et preuve |
|---|---|
| `1518 → 1524` | Après l'attente de 4, animation de marche du record 11 (`0x0B`, rayon de 24 px), sans entrée de déplacement. De `(684,432,160)` à `(659.25,432,160)`. |
| `1533 / 1539 / 1575` | Ouvertures locales `M357_S101`, `M357_S102`, `M357_S104` aux ticks 24, 304, 652 ; `0x39` attend chaque fermeture. Les attentes et rotations intercalées commandent le record 11 (`0x80`) et le héros (`0x81`). |
| `1642 / 1656` | Attente d'un cycle du record 11 (`0x1C`) pendant les animations du héros ; `M357_S105` s'ouvre au tick 1068 et se ferme aussi par Carré. |
| `1665 / 1671 / 1678` | Marche avec collision (`0x1F`, 200 px demandés) écourtée par le terrain à `(586,432,160)` : c'est une sortie prévue de l'opcode, pas un blocage du relais. Les rayons suivants (32 px au sud, 72 à l'ouest) sont atteints sans contact d'entité. |
| `1682 / 1685` | Au tick 1427, seul `G0x05FC` est ajouté, pendant que le contrôle est encore verrouillé ; `0x11` rend ensuite la main dans le même tick. Le banc s'arrête avant la destruction du record 11 par `@1687`. |

À l'échantillon **1428**, héros en `(730.171875,432.125,160)`,
tuile `(30,27,10)`, animation cible 0, direction `0x08`, contrôle
libre et warp non désactivé. Le record 11 est en
`(511.75,465.4375,160)`. Les persistants exacts sont
`G0x0036/0037/0039/003A/003B/05FC`. Le record 0, désactivé par A
avec `G0x0022` et `G0x0038` clairs, est détruit par son E natif à
l'échantillon 3 ; son C ne tourne pas. B `@112` attend toujours
`T0x8064` ; aucune écriture temporaire, naissance, interaction F,
ni demande armée.

**Reprise bornée, non jouée.** Depuis cette pose, le champ de
collision accepte l'empreinte `21×15×32` vers l'ouest du point
d'arrivée, puis au sud par la rangée 28 : passer à l'est du
record 11 par la colonne 29 avant de rejoindre le couloir des
colonnes 24–25.
Le retour au nord par la rangée 23 rejoint l'escalier de la
colonne 13, puis la terrasse Z208 par la colonne 10. À l'approche
de `357/Portals/1`, les quatre coins doivent tenir dans `(2,22)`
(centre `58 ≤ X < 61`, `359 ≤ Y < 360`), orienté Haut et Haut
maintenu. **Le sol du portail n'est toutefois pas armé** :
`B @909` efface au tick 2 le bit de sol (`GroundProperty`
`0x80 → 0`) après les tests des trois persistants de relais
`G0x0039/003A/003B`. Il reste clair à la restitution du contrôle.
`C @938` du record 0 peut le rétablir d'après l'export, mais son
chemin exige le relais `G0x0038` non exercé ici. La géométrie
ne prouve donc ni accès fonctionnel au portail ni demande de 359.

Build et 21 tests ciblés réussis (`Inoa221GateQualificationTests`,
`SharedMenuSpawnQualificationTests`, `Inoa358ChestApproachTests`).
**Recette en jeu en attente (🧪)** : rejouer le relais puis
vérifier une activation légitime du portail 1 avant de chercher
une demande. Aucun chargement de 359, `GameManager`, coffre ou
sauvegarde.

## T2.2.118 : conditions du portail 357/1 et entrée directe depuis 217

Lot documentaire : frontières décodées par `EventProgramWalk` et
`EventOpcodeSizeTable`, propriétaires recoupés avec les couches de
l'export et les mesures de [T2.2.117](#t22117--restitution-du-contrôle-par-le-record-11-sur-357).
Aucun parcours rejoué.

### 357 : le désarmement a été mesuré, pas le réarmement

`MapEvents/11 B:140 @852` couvre toute la carte. Les tests de bit
posé `@869` (`G0x0039`), `@882` (`G0x003A`) et `@895` (`G0x003B`)
sautent chacun un `0xA2` si le bit est posé ; sinon ils exécutent
cet effet et rejoignent la même instruction suivante. Les deux
branches du dernier test rejoignent `@908` (pause), puis
`0x55 @909` efface `GroundProperty & 0x80` en `(2,22)`. Les trois
persistants étaient posés dans le banc, mais ne sont pas un
prérequis du désarmement.

Le rétablissement `0x54 @938` appartient à
`Entities/0 C:129 @920`. Si `G0x0022` est posé, le saut de `@920`
va directement à `@949`, après le rétablissement. Sinon `@925`
attend `G0x0038` posé ; après le verrou `@928` et l'attente de
déplacement `@931`, `@935` efface `G0x0038`, `@938` repose `0x80`
et `@943` rend le contrôle avant la désactivation `@944`.
Au chargement mesuré, **les deux bits étaient clairs** : A passait
par `@66` (désactivation), puis `@67 → @111`, et le E natif
détruisait le record avant tout C. Avec l'un des bits posé,
les branches A `@71` et `@92` effacent elles aussi le bit de sol
et `G0x0039/003A/003B` ; elles ne réarment pas le portail.

Sur cette reprise, la géométrie seule ne suffit donc pas :
le réarmement décodé exige un record 0 encore actif, `G0x0022`
clair et `G0x0038` obtenu légitimement. Le record
`357/Portals/1` mène à 359 `(38,25,0)` ; le `B:129 @67` de 359
est un **producteur candidat** de `G0x0038`, pas une source
accessible par le trajet mesuré. Cette dépendance concerne ce
trajet et ce réarmement ; elle ne prouve pas un blocage de tous
les trajets du jeu.

### 217 : parler à Meia avant la demande de changement de carte

`MapEvents/0 B:129 @48` s'exécute sur le héros dans la zone XY
inclusive `(30,7)..(50,27)`, où `0x36` attend `T0x8064`.
Le `B:130` de `MapEvents/1` (carte entière) saute de `@164` à
la fin `@284` : il ne lance pas cette scène.
Le producteur dans les entrées locales reliées est **Meia,
`Entities/1 C:130 @321`**, et non un portail ni le B :

| Frontière | Condition ou relais décodé |
|---|---|
| `Entities/1 F:130 @608` | Meia remplit les conditions de naissance au chargement (`IsEnabled=1`, `SpriteDirection=0xC3`, zone carte entière, pas de A de record). Le bit `0x8000` des flags du sprite exige un contact réel et un nouvel appui sur Carré. F pose `T0x8001` avant tout test d'aire. `@611` teste ensuite le héros en `X=37..39, Y=9, Z=2` (indices de tuile) ; si vrai, `@621` pose aussi `T0x80C8`. Cette seconde condition n'est pas nécessaire à `T0x8064`. |
| `Entities/1 C:130 @308–321` | Tant que `T0x8001` est clair, `@308` saute à la pause `@325`. S'il est posé, Meia se tourne vers le héros, ouvre `M217_S006 @315`, efface `T0x8001 @318`, puis pose `T0x8064 @321`. |
| `MapEvents/0 B:129 @48–88` | Sort de l'attente, verrouille `@52`, attend le dialogue `@56`, active Septimus (record 5) et le bloc invisible (record 6) à `@59/@61`. `@66` efface `T0x8064` ; `@70` ne passe par le déplacement scripté de 24 px du héros (`@75–81`) que si `T0x80C8` est posé. Septimus a son C `@520` et efface aussi `T0x8064 @555` après `M217_S008`. |
| `MapEvents/0 B:129 @85–132` | Les demandes `T0x8065/8066/8067/8068/8069/806A` attendent chacune leur effacement : Beaumont (`C @498`, puis `@511`), Septimus (`@573`, puis `@584`), et Meia (`@368`, puis `@413`). Pour le dernier relais Septimus attend également `T0x806A @588` ; Meia l'efface. |
| `MapEvents/0 B:129 @136–150` | Après la fin des relais, musique, fondu et délai, `@147` pose `G0x0578`. `0x53 @150` désigne l'index 358, tuile `(39,8,3)`, soit `(948,136,48)` avant adoption, effet et son encodés 0. La demande exige que le warp ne soit pas désactivé ; animation et direction sont copiées du héros, non mesurées ici. Aucun `G0x0038` n'est écrit sur cette branche. |

**Première approche locale, bornée sur l'export et non jouée.**
`217/Portals/1` départ `(13,6)..(13,7)` vise bien 217
`(42,8,0)`, centre `(1020,136)` ; le sol y est plat à Z32.
Ce n'est pas une arrivée observée. Si ce portail est pris
légitimement et que l'adoption donne cette pose libre, suivre
Bas dans la colonne 42 jusqu'au centre de la rangée 15 (`Y=248`),
Gauche sur cette rangée jusqu'à `X=924` (colonne 38), puis Haut
vers Meia au centre exporté `(924,136,32)`. Les 19 cellules
recouvertes par l'empreinte `21×15×32` sur ces trois axes
sont plates à Z32, `walkability=0`, sans bit de portail.
Le mur de la colonne 41 des rangées 8 à 14 exclut un
passage direct vers l'ouest. Les
autres acteurs placés n'empiètent pas sur ces axes ; notamment
le bloc du record 6 en `(924,216)` n'est pas né au chargement
normal (`SpriteDirection & 0x40` clair) et B ne le fait naître
qu'après le signal. S'arrêter au premier contact réel avec Meia
et appuyer sur Carré ; relever la tuile du héros, car elle
détermine la branche `T0x80C8`. L'entrée extérieure encodée par
`212/Portals/7` arrive à l'ouest en `(5,23,0)` : ni le trajet
depuis cette entrée ni une prise réelle de `217/Portals/1` ne
sont établis par cette borne locale.

### 358 : B global, distinct de l'attente locale

`MapEvents/1 B:130 @168` couvre la carte ; son `0x3B` teste
`X=39..40, Y=8..10, Z=0..3`, bornes inclusives. Hors de
cette boîte, `@175` saute à la fin `@306` ; le point encodé
par 217 est dedans. Dans la boîte, `@178` verrouille,
`@179` place le héros en `(960,152,32)` par script, puis
`@200` ouvre `M358_S006`.
Le A de Kline (`Entities/1 A:129 @36`) a la même boîte : son
test vrai passe par `@43` sans sauter et détruit Kline par
`0x2E 80 @46` ; hors boîte, `@43` saute à la fin `@48`.
Cela qualifie des prédicats d'entrée, pas une pose
effectivement adoptée ni une présence mesurée.

Après le dialogue et les attentes, le B global active Kline
(`@220`, record 1), attend la cellule du héros `(38,9,2)`
à `@237`, puis attend les acquittements `T0x80C7` et
`T0x818F` par le C de Kline (`@319/@353`) et `T0x812B` et
`T0x81F3` par le C de Jess (`@375/@402`, record 2 activé à
`@268`). Sur le dernier relais, la première page de
`M358_S004 @392` contient le marqueur 999 qui produit
`T0x83E7`, attendu à `@395` avant l'acquittement. Le B
global rend le contrôle à `@293` et termine en effaçant
`G0x00D3`, puis en posant `G0x00D4` et `G0x06AD`.

Le **B local** `MapEvents/0 B:129 @52`, zone XY
`(24,7)..(43,21)`, couvre aussi le point d'arrivée, mais
`@53` attend toujours `G0x0038`. Rien dans la branche directe
ne satisfait cette attente ; `T0x8064` est consommé sur 217
et la banque temporaire est de toute façon vidée au changement
de carte. La scène globale n'est pas une preuve d'accès à
`358/Entities/12`, qui reste exclu, ni une base pour un port.

**Recette en jeu en attente (🧪).** Relever une prise légitime
de `217/Portals/1`, sa pose adoptée et le premier contact avec
Meia, puis observer `F @608`, `C @321` et les acquittements
jusqu'au premier obstacle ou à une demande réelle `B @150`.
Une demande mesurée resterait à distinguer du démarrage
effectif du B global sur 358. Sur 357, une reprise n'a de sens
qu'après un réarmement légitime mesuré ; pas de nouvelle sonde
sur le portail désarmé. Aucun flag ou état injecté.

## T2.2.119 : première lecture legacy du panneau 4 de la carte 16

**Choix et budget avant essai.** Parmi les 26 tuples de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted`, le
`16/Entities/4/F:131 @576` est un panneau chargé normalement
(`IsEnabled=1`, bit `SpriteDirection & 0x40` posé, zone carte
entière, aucun A/C de record ou de sprite). Il offre une
approche ouest hors de l'axe de sa direction initiale. Son
voisin `16/Entities/3/F:130 @572`, également chargé, a une
bande sud plate, mais pas de bande ouest équivalente. Le
coffre `253/Entities/7/F:131 @320` est également chargé,
mais son approche sud est dans le B `@28`, qui verrouille
`@33` puis demande quatre naissances si `G0x0047` est clair.
Le panneau 4 ne demande ni naissance ni transition pour
la première lecture. Aucune autre exclusion n'est jouée.

Le panneau en `(276,824,16)` a une boîte `20×14×28`, dont
le bord ouest est à `X=266`. Depuis la pose locale fournie
`(246,824,16)`, les six cellules balayées par l'empreinte
`21×15×32` sur la bande des colonnes 9 à 11 et des rangées
51–52 sont plates à Z16, `walkability=0`, sans bit de
portail ni autre volume sur cet axe. Budget fixé à 18 ticks
à Droite (environ 10 px jusqu'au contact, même à moins
d'1 px/tick), un appui sur Carré puis 600 ticks au plus
pour révéler et fermer la page unique sous Carré. Un tick
neutre et un tick Gauche vérifient ensuite la reprise.

[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
adopte cette pose une seule fois dans `ArcRun`. Sans
repositionnement, flag ni contact forcé :

| Échantillon | Observation |
|---|---|
| 1–4 | Pas libres vers l'est, jusqu'à `(254.53125,824,16)`. Aucun contact, menu ou verrou. |
| 5 | Le seul panneau 4 écourte le pas H1 de `2.4375` à `0.46875` px ; pas d'obstacle H2. Héros `(255,824,16)`, tuile `(10,51,1)`. Le panneau est passé de `Loaded` à `Normal` ; ni latch ni F avant Carré. |
| 6 | Carré sélectionne le panneau 4 et fixe le latch. Seules instructions F au tick 5 : `0x0D @576` (`0D 29 00`) puis `0xFF @579`. La page compilée `line:Shared_S041_p0` s'ouvre en `MenuOpen`, sans `MessageBox`. Le panneau garde sa direction 0, alors que se tourner vers le héros à l'ouest donnerait `0x08`. Les F `@572/@580` ne partent pas. |
| 101–103 | Fermeture au pad à 101, bits de contrôle déjà à 0. Le tick neutre ne déplace pas le héros. Gauche recule à `(253.78125,824,16)`, latch effacé et pas de réouverture. |

**Dépendances observées, distinctes du F.** Au tick 0 le A de
l'interrupteur à ballon (record 2) exécute `0x05 @74` et pose
`T0x80B5`, seul changement de banque ; aucun persistant ne
change. `B:132 @320` efface à distance le bit de sol en
`(45,11)` (`0x90 → 0x10`), puis saute à `@348` avec
`G0x0590` clair. Les deux tests de `G0x01C5` clair font
aboutir `B:129` à la série de pauses `@207…` et `B:131` à
`@315/316`. `B:130` reste à la temporisation `@220` pendant
ce parcours. Les branches de verrou et la naissance du chien
(record 0, site `@201`) restent des constats statiques :
pas de naissance ni de demande de carte dans la trace.

Build solution et **27 tests ciblés** : ce trajet et les
26 cas d'exclusion exacte. Aucun tuple ajouté au sélecteur.
**Recette en jeu en attente (🧪)** : rejoindre la bande ouest
depuis une véritable entrée, lire le panneau, fermer et
reculer. La pose fournie ne prouve ni l'entrée, ni une
revisite, ni la persistance. Aucun essai sur 217 ou 357 ;
358/12 reste exclu, sa recette ouverte : le trajet mesuré via
357 ne fournit pas `G0x0038`, et la demande statique de 217
vise le B global de 358, pas l'attente de son B local.

## T2.2.120 : différentiel natif/legacy du panneau 4 de la carte 16

Deux vrais builds sur le même export en lecture seule :
sélecteur inchangé, puis seul
`16/Entities/4/F:131 @576 → Shared_S041` ajouté (`0x29`,
mode 0 sans rotation). Le même banc reprend la pose fournie
`(246,824,16)` et la prise ouest de
[T2.2.119](#t22119--première-lecture-legacy-du-panneau-4-de-la-carte-16).
Il exige exactement `F 0x0D @576` et `F 0xFF @579` au tick 5
en legacy, et **aucun F** en natif, avant de masquer seulement
ces deux événements exacts dans la trace ordonnée. Les F
voisins `@572/@580` ne partent dans aucun build.

Les **104 états** capturés (échantillons 0 à 103) concordent :
poses, animations et directions des acteurs, contact H1
exclusif avec le panneau 4 à 5 (`2.4375 → 0.46875` px),
latch, page `Shared_S041_p0`, `MenuOpen` sans `MessageBox`,
et direction 0 alors qu'une rotation vers le héros donnerait
`0x08`. La page ferme avec le contrôle libre à 101 ; le recul
à 103 atteint `(253.78125,824,16)`. Les traces A/B/C et les
effets observés concordent également : `A:130 @74` du
record 2 pose `T0x80B5`, seul changement de banque, et
`B:132 @320` fait passer le sol distant `(45,11)` de `0x90`
à `0x10`, sans naissance ni transition.

### Frontières non couvertes

- `B:130` reste sur `37 14 @220` : **neuf exécutions**,
  aux ticks 0–5 puis 100–102 (`MenuOpen` suspend B). Le
  compteur du `0x37` s'initialise au premier passage, puis
  teste l'ancienne valeur contre 20 ; il manquerait donc
  **13 passages B** pour atteindre la pause `@222`, si le
  programme continue sans réinitialisation. Après `@223`,
  `@225` exige le chien (record 0) en `X=0..12, Y=9..21,
  Z=0..59` et `@236` le héros en `X=0..5, Y=15..21,
  Z=0..10`. Un échec dans l'une des deux boîtes efface
  `G0x01C6 @252`, le succès des deux le pose `@246`. Ni
  sortie du délai ni écriture de ce relais n'a été exercée.
- Les B `@128/@260` bifurquent au repos avec `G0x01C5`
  clair. Leurs chemins actifs demandent ce bit posé,
  `G0x01C3` clair, et leurs boîtes respectives
  `(16..17,7,4)` et `(0..1,15..59,0..10)`. La naissance
  du chien `@201` exige en plus `G0x01C6` posé à `@148`.
  Le B `@320` termine à `@348` avec `G0x0590` clair ;
  l'autre branche attend le héros en `(45,11,4..59)` avant
  l'écriture `G0x0595 @344` et l'appel du portail `@347`.

Le différentiel couvre la première lecture **avant ces
relais**, pas un parcours dans ces scènes. Une qualification
plus large devrait observer séparément la sortie du délai,
puis les branches actives avec leurs prérequis gagnés en jeu ;
aucun délai prolongé, flag ou condition de zone n'est forcé
dans ce lot.

### Rejouer le différentiel

Procédure historique sur `4490b0cd`, sans le tuple. `$export`
désigne l'export local en lecture seule. La variable de test
change l'attente de trace, jamais le sélecteur ; elle est
retirée dans le différentiel permanent de T2.2.121.

```powershell
function Measure-Map16Sign([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP16_SIGN_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map16SignQualificationTests' --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu du panneau échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map16-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map16Sign 0)
# Ajouter (16, 4, 131) => (0x29, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map16Sign 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
```

```text
map16-frames=70D0C21870A48A6C8FE00C3A02EDE37F77B23EFC56D0D91D059468894DA2A53C
map16-trace=6892417017A994E78FC7A2E1F20B91EB528BCCEE93AF3519E1728987C8863483
```

Après retrait du tuple et reconstruction, `Measure-Map16Sign 1`
échoue bien sur `Assert.Empty` : les deux F du tick 5
réapparaissent. Le build final sans tuple et les **27 tests
ciblés** passent avec l'attente legacy, dont les 26 cas
exacts de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Les 26 exclusions, dont 358/12, restent inchangées.

**Recette en jeu en attente (🧪).** Rejoindre le panneau depuis
une vraie entrée, le lire, puis vérifier la revisite, la
sauvegarde et le rechargement. Ce lot ne livre aucun port.

## T2.2.121 : seul le F du panneau 4 de la carte 16 devient natif

Seul `16/Entities/4/F:131 @576 → Shared_S041` rejoint le
sélecteur (`0x29`, mode 0 sans rotation). Le recensement de
[T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans anomalie de décodage,
**31 natifs sur 56 et 25 exclusions exactes** (tuples et
opérandes). Seule l'exclusion 16/4 est retirée ; 358/12 reste
exclu et sa recette reste ouverte.

Dans un seul build,
[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
rejoue la prise ouest en natif par défaut et avec
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Les traces ordonnées et les **120
états** (échantillons 0 à 119) sont comparés directement,
sans variable ni empreinte. Seules les instructions `F
0x0D @576` et `F 0xFF @579` du tick 5 sont masquées, après
preuve de leur présence exacte en legacy et de leur absence
en natif. Aucun F voisin (`@572/@580`) ne s'exécute.
Contact exclusif à 5 et latch sous Carré, `Shared_S041_p0`
en `MenuOpen` sans `MessageBox`, direction 0 au lieu d'une
rotation vers `0x08`, fermeture et contrôle libre à 101,
recul à 103 : tous concordent. Les A/B/C restent dans la
comparaison, dont `T0x80B5` posé par A au tick 0 (record 2)
et le sol distant `(45,11)` effacé de `0x90` à `0x10`
par `B @320`.

**Sortie de l'attente B observée.** Après le recul
`(253.78125,824,16)` à 103, un seul segment de 16 ticks
neutres, sans repositionnement, laisse le héros s'arrêter
en `(253.171875,824,16)`. Les deux modes passent de `@220`
à `@222` au tick 115. Au tick 118, `@225` ne trouve pas
le chien (record 0 absent), `@233` saute donc directement
au `0x06 @252`. `G0x01C6` était déjà clair et le reste :
l'effacement est tracé, sans changement de la banque
persistante. `@255` reboucle à `@223` dans le même tick ;
le banc s'arrête à l'échantillon 119, sans atteindre le
test du héros `@236` ni l'écriture positive `@246`. Pas de
nouveau dialogue, naissance, transition ou autre
temporaire ; les branches actives de T2.2.120 restent hors
du différentiel.

Build solution et **329 tests ciblés** (`Map16SignQualificationTests`
et `ImmediateLocalDialogueTests`). **Recette en jeu en
attente (🧪)** : rejoindre le panneau depuis une vraie
entrée, contrôler la revisite, la sauvegarde et le
rechargement ; vérifier à part les branches actives
seulement avec leurs prérequis gagnés en jeu.

**Prochaine qualification bornée, non exercée :**
`16/Entities/3/F:130 @572 → Shared_S040` est chargé
normalement en `(276,264,64)`, sans A/C de record.
Depuis la pose locale candidate `(276,287,64)`, l'empreinte
sur la colonne 11 et les rangées 16–18 reste sur un sol
plat à Z64, `walkability=0`, sans bit de portail ni
autre volume sur l'axe. Un futur essai legacy peut tenir
Haut au plus 18 ticks et s'arrêter au premier contact,
verrou ou obstacle, sans postuler une arrivée légitime.
Cette bande est hors des boîtes du héros des branches
actives ; elle ne qualifie ni ces branches ni le F voisin.

## T2.2.122 : première lecture legacy du panneau 3 de la carte 16

[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
adopte une seule fois la pose sud candidate `(276,287,64)`,
bornée en [T2.2.121](#t22121--seul-le-f-du-panneau-4-de-la-carte-16).
Le panneau chargé est `16/Entities/3/F:130 @572`, en
`(276,264,64)`. Haut est tenu au plus 18 ticks, jusqu'au
premier contact, obstacle ou verrou. Aucun état, mouvement,
contact ou latch n'est injecté après l'arrivée.

| Échantillon | Observation |
|---|---|
| 1–5 | Pas Haut sans obstacle, jusqu'à `(276,279.6875,64)`. Aucun menu ni verrou. |
| 6 | Seul le panneau 3 écourte le pas H2 de `-1.625` à `-0.6875` px, sans obstacle H1. Héros `(276,279,64)`, tuile `(11,17,4)`. Le panneau est `Normal` ; pas de F ni de latch avant Carré. |
| 7 | Carré sélectionne le panneau 3 et fixe le latch. Seules instructions F au tick 6 : `0x0D @572` (`0D 28 00`) puis `0xFF @575`. La page compilée `line:Shared_S040_p0` s'ouvre en `MenuOpen` seul, sans `MessageBox`. Direction initiale et actuelle 0 ; se tourner vers le héros aligné donnerait aussi 0. Cette pose ne discrimine donc pas une rotation. |
| 95–97 | Carré ferme la page à 95, contrôle déjà libre. Un tick neutre ne change pas la pose. Bas recule à `(276,279.8125,64)` à 97, latch effacé et sans réouverture. |

Au tick 0, `A:130 @74` de l'interrupteur à ballon (record
2) pose `T0x80B5`, seul changement de banque. En B, la
trace passe par `@128 → @207`, `@220`, `@260 → @315` et
`@320 → @325 → @348` ; `@320` efface à distance le bit de
sol en `(45,11)` (`0x90 → 0x10`). `B:130` reste sur la
temporisation `@220` aux ticks 0–6 et 94–96 : pas d'attente
neutre prolongée dans ce banc, ni sortie du délai, ni
écriture de `G0x01C6`. Pas de naissance du chien, de demande
de carte ni de persistant modifié. Les autres branches
décodées en T2.2.120 restent statiques et les F voisins
`@576/@580` ne partent pas.

**Une seule approche hors axe bornée, non exercée :**
`(282,287,64)`, puis Haut sur `X=282` jusqu'au premier
contact, obstacle ou verrou (au plus 18 ticks). L'empreinte
`21×15×32`, vérifiée jusqu'à `Y=278`, recouvre six cellules
plates de Z64 (`X=11..12`, `Y=16..18`), `walkability=0`
et sans bit de portail. Seul le volume du panneau 3
intersecte cette enveloppe. Si le contact se produit à
`Y=279`, le vecteur vers le héros `(6,15)` donne `0x1E`
au calcul de direction, distinct de 0. C'est une borne
géométrique, pas une mesure de prise.

Build solution et **27 tests ciblés** : ce banc, le
différentiel permanent du panneau 4 et les 25 exclusions
exactes, dont 358/12. **Recette en jeu en attente (🧪)** :
rejoindre le panneau 3 depuis une véritable entrée, lire
et fermer sa page ; seul un futur essai hors axe peut
vérifier le comportement de la direction. Aucun port,
chargement de destination, revisite ou sauvegarde exercé.

## T2.2.123 : lecture legacy hors axe du panneau 3 de la carte 16

[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
adopte la seule pose hors axe bornée en
[T2.2.122](#t22122--première-lecture-legacy-du-panneau-3-de-la-carte-16),
`(282,287,64)`. Aucun état ni mouvement n'est imposé après
l'arrivée. Haut seul : les cinq premiers pas sont libres ;
au sixième, seul le panneau 3 écourte le pas H2 de `-1.625`
à `-0.6875` px, sans obstacle H1 ni verrou. Le héros est
en `(282,279,64)`, tuile `(11,17,4)`.

Avant Carré, la direction actuelle et cible du panneau est
`0`, mais la direction calculée vers le héros donne `0x1E`
avec le vecteur `(6,15)`. Carré fixe le latch sur le seul
panneau 3 ; au tick 6, `F 0x0D @572` et `F 0xFF @575`
ouvrent `Shared_S040_p0` en `MenuOpen` sans `MessageBox`.
Le panneau garde la direction `0` : contrairement à la
prise alignée, celle-ci vérifie l'absence de rotation.
Fermeture au pad à 95, contrôle libre au même échantillon,
immobilité à 96, puis recul Bas à 97 jusqu'à
`(282,279.8125,64)`, latch effacé et sans réouverture.
Aucun des F voisins `@576/@580` ne part, même après le recul.

Les A/B d'entrée concordent avec la prise alignée :
`A:130 @74` du record 2 pose `T0x80B5`, seul changement de
banque ; `B @320` efface à distance le bit de sol `(45,11)`
(`0x90 → 0x10`). `B:130` reste à `@220` pendant les dix
passages des ticks 0–6 et 94–96. Après le recul, **une
seule attente neutre de 15 ticks** couvre les 12 passages
manquants jusqu'à la pause `@222` (tick 108), puis les trois
passages jusqu'au test du chien `@225` (tick 111). Chien
absent : `@233` saute à l'effacement `@252` de `G0x01C6`,
déjà clair, sans atteindre le test du héros `@236` ni
l'écriture positive `@246`. Après le retour à `@223` dans
le même tick, le banc s'arrête à 112 en
`(282,280.21875,64)`. Aucun persistant changé, aucune
naissance, demande de carte ou branche active exercée.

Build solution et **28 tests ciblés** : prise hors axe,
banc autonome aligné, différentiel permanent du panneau 4
et 25 exclusions exactes, dont 358/12.
**Recette en jeu en attente (🧪)** : rejoindre la pose
hors axe depuis une vraie entrée, vérifier lecture,
fermeture et reprise ; les branches actives, la revisite
et la sauvegarde restent non exercées. Aucun port livré.

## T2.2.124 : différentiel natif/legacy du panneau 3 de la carte 16

Deux builds à partir de `b506cffd` rejouent les prises sud alignée
`(276,287,64)` et hors axe `(282,287,64)` au vrai pad. Le second
ajoute uniquement `16/Entities/3/F:130 @572 → Shared_S040` au
sélecteur (`0x28`, mode 0 sans rotation). Les deux tests exigent
en legacy exactement `F 0x0D @572` et `F 0xFF @575` au tick 6,
et en natif **aucune** instruction F. Après ces preuves, seuls
ces deux événements exacts sont masqués dans la comparaison ;
les F voisins `@576/@580` restent absents.

| Prise sud | États identiques | Fin du rejeu |
|---|---:|---|
| Alignée | 98 (0–97) | Recul à `(276,279.8125,64)` ; `B @220` attend toujours. |
| Hors axe | 113 (0–112) | Après recul, `B @220` atteint la pause `@222` au tick 108. Au tick 111, chien absent : `@233` saute à l'effacement `@252` de `G0x01C6` déjà clair, sans atteindre `@236/@246`. |

Dans les deux prises, contact H2 exclusif à 6, latch sous Carré,
`Shared_S040_p0` en `MenuOpen` sans `MessageBox`, fermeture à 95
avec contrôle libre et recul au pad à 97. La direction reste
à `0` dans les deux builds : elle est déjà alignée dans la
première prise et diffère de `0x1E` vers le héros dans la
seconde. Les traces ordonnées restantes concordent, dont
`A:130 @74` du record 2 qui pose uniquement `T0x80B5` et
`B @320` qui modifie le sol distant `(45,11)` de `0x90` à
`0x10`. Aucun autre changement de banque, aucune naissance
ni transition.

### Rejouer le différentiel

Cette procédure est historique (`5e441559`). Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.125](#t22125--seul-le-f-du-panneau-3-de-la-carte-16-devient-natif).

`$export` désigne l'export local en lecture seule. La variable
de test ne règle que l'attente de trace des deux prises sud ;
le différentiel permanent de 16/4 reste indépendant et passe
dans les deux builds.

```powershell
function Measure-Map16Sign3([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP16_SIGN3_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map16SignQualificationTests' --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu des panneaux échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map16-sign3-(?:276|282)-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map16Sign3 0)
# Ajouter (16, 3, 130) => (0x28, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map16Sign3 1)
if ($legacy.Count -ne 4 -or $native.Count -ne 4 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
# Retirer le tuple et relancer Measure-Map16Sign3 1 (échec attendu).
```

```text
map16-sign3-276-frames=555F47537A502F141D6E0095334D047CC66B7B6D55A6669A50D6382F878BD0FC
map16-sign3-276-trace=AD1D1392B56A931EDACA5B0A391D39BC703ADB718D9078BE79E5D2B9862AC01E
map16-sign3-282-frames=856D123B95622601894E24AD922AE71A34D5E29E764A64B5F6852235AE86DB7B
map16-sign3-282-trace=9C523AFABE379026B81AEEE5540A4C5695D2EFC12BAC02FDFEFC24FDA4324EEB
```

Après retrait et reconstruction, les deux attentes natives
échouent sur `Assert.Empty` avec exactement les deux F du tick 6 ;
le banc ouest réussit encore. Sans le tuple, les **28 tests
ciblés** passent avec l'attente legacy, dont les 25 cas
`ExportedEntryOutsideSharedMenuPortStaysInterpreted`. Le census
de T2.2.121 ne change pas : 31/56 natifs, 25 exclusions dont
16/3 et 358/12.

**Recette en jeu en attente (🧪)** : rejoindre le panneau depuis
une vraie entrée, vérifier les branches actives avec leurs
prérequis gagnés en jeu, puis la revisite, la sauvegarde et le
rechargement. Le différentiel ne couvre que les deux prises
mesurées ; aucun port livré.

## T2.2.125 : seul le F du panneau 3 de la carte 16 devient natif

Seul `16/Entities/3/F:130 @572 → Shared_S040` rejoint le
sélecteur (`0x28`, mode 0 sans rotation).
Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon
ni de décodage, et **32 natifs sur 56**. Les **24 exclusions**
correspondent exactement aux tuples et opérandes du test
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` : seul 16/3
en sort, 16/5 et 358/12 y restent.

[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
rejoue chacune des deux prises sud dans le même build : natif
par défaut, contretémoin interprété via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Les traces ordonnées et les états sont
comparés directement, sans variable ni empreinte : **98 états**
pour la prise alignée et **113** hors axe. Seuls `F 0x0D @572`
et `F 0xFF @575` au tick 6 sont masqués, après preuve de leur
présence exacte en legacy et de leur absence en natif. Aucun F
voisin `@576/@580` ne s'exécute dans les prises sud ; le
différentiel ouest du panneau 4 reste inchangé.

Dans les deux modes : contact H2 exclusif à 6, latch sous Carré,
`Shared_S040_p0` en `MenuOpen` sans `MessageBox`, direction 0
conservée malgré `0x1E` vers le héros hors axe, fermeture et
contrôle libre à 95, recul à 97. Les traces conservent le A du
record 2 qui pose `T0x80B5` et le B `@320` qui modifie le sol
distant `(45,11)` de `0x90` à `0x10`. Dans la prise alignée,
`B @220` reste dans l'attente ; hors axe, il atteint `@222` au
tick 108 puis efface `G0x01C6` déjà clair au tick 111, sans
atteindre `@236/@246`. Aucun autre changement de banque,
aucune naissance ni transition.

Build solution et **330 tests ciblés** :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : rejoindre le panneau depuis
une vraie entrée ; vérifier les branches actives avec leurs
prérequis gagnés en jeu, puis la revisite, la sauvegarde et le
rechargement. Le banc ne qualifie pas ces parcours.

**Prochaine qualification bornée, non exercée :**
`16/Entities/5/F:132 @580 → Shared_S042` a le corps `0D 2A 00 FF`.
Le record est activé dans l'export en `(684,360,32)`, n'a
pas d'autre racine et n'est pas la cible d'un site dynamique
recensé. Une seule pose sud candidate, `(690,383,32)`, permet
de borner Haut sans injection après l'arrivée : jusqu'à
`Y=374`, l'empreinte `21×15×32` couvre les colonnes 28–29 et
les rangées 22–24, six cellules plates à Z32 (`slope & 3 = 0`,
`walkability=0`, `ground_property=0`). Arrêter au premier
contact, obstacle ou verrou, à la limite du corridor ou après
18 ticks au plus. Si le contact est exclusif, vérifier d'abord
la lecture legacy, la direction mesurée puis la fermeture et
le recul. Rien ne prouve encore l'accès depuis une vraie
entrée ni la prise au pad ; aucune activation de 16/5 ici.

## T2.2.126 : lecture legacy hors axe du panneau 5 de la carte 16

[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
adopte la seule pose bornée en
[T2.2.125](#t22125--seul-le-f-du-panneau-3-de-la-carte-16-devient-natif),
`(690,383,32)`. Aucun état ni mouvement n'est imposé après
l'arrivée. Le banc tient Haut au plus 18 ticks, sans engager
un pas entier au-delà de `Y=374`. Les cinq premiers pas
sont libres ; à 6, seul le panneau 5 écourte le pas H2 de
`-1.625` à `-0.6875` px, sans obstacle H1 ni verrou. Le
héros est en `(690,375,32)`, tuile `(28,23,2)`.

Avant Carré, la direction actuelle et cible du panneau est `0`,
contre `0x1E` vers le héros pour le vecteur `(6,15)` : cette
pose discrimine bien une rotation. Carré pose le latch sur le
panneau 5 ; seuls `F 0x0D @580` et `F 0xFF @583` au tick 6
ouvrent `Shared_S042_p0` en `MenuOpen` sans `MessageBox`.
Le panneau conserve la direction `0`. Fermeture et contrôle
libre à 65, un tick neutre immobile, puis recul Bas à 67
jusqu'à `(690,375.8125,32)`, latch effacé et sans réouverture.
Les F voisins `@572/@575` et `@576/@579` restent absents.

Au tick 0, `A:130 @74` du record 2 pose `T0x80B5`, seul
changement de banque, et `B @320` efface à distance le bit de
sol `(45,11)` (`0x90 → 0x10`). `B:130` reste à `@220` pendant
les dix passages des ticks 0–6 et 64–66. Après le recul, une
seule attente neutre de 15 ticks atteint la pause `@222` au
tick 78 puis le test du chien `@225` au tick 81. Chien absent :
`@233` saute à l'effacement `@252` de `G0x01C6` déjà clair,
sans atteindre `@236/@246`. Le B revient à `@223` dans le
même tick et le banc s'arrête à 82, en `(690,376.21875,32)`.
Aucune naissance ni transition, aucune banque persistante
modifiée ; les branches actives ne sont pas exercées.

Build solution et **28 tests ciblés** : ce banc, les trois
différentiels permanents des panneaux 3 et 4 et les 24
exclusions exactes, dont 16/5 et 358/12.
**Recette en jeu en attente (🧪)** : rejoindre la pose depuis
une vraie entrée, vérifier lecture, fermeture et reprise.
Branches actives, revisite et sauvegarde restent non exercées.
Aucun port livré.

## T2.2.127 : différentiel natif/legacy du panneau 5 de la carte 16

Deux vrais builds à partir de `525fbe59` rejouent la prise sud
hors axe `(690,383,32)` au vrai pad. Le second ajoute
uniquement `16/Entities/5/F:132 @580 → Shared_S042`
au sélecteur (`0x2A`, mode 0 sans rotation).
[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
exige exactement `F 0x0D @580` et `F 0xFF @583` au tick 6 en
legacy et **aucune** instruction F en natif. Après ces preuves,
seules ces deux instructions exactes sont masquées ; les F
voisins `@572/@575` et `@576/@579` restent absents.

Les traces ordonnées restantes et les **83 états** (0–82)
concordent. Contact H2 exclusif à 6, latch sous Carré,
`Shared_S042_p0` en `MenuOpen` sans `MessageBox`, direction 0
malgré `0x1E` vers le héros, fermeture avec contrôle libre à 65,
recul à 67 : mêmes résultats dans les deux builds. Le record 2
pose toujours `T0x80B5` via A `@74` et B modifie le sol distant
`(45,11)` de `0x90` à `0x10` via `@320`. Après le recul,
`B @220` atteint `@222` au tick 78, puis efface `G0x01C6` déjà
clair au tick 81 sans atteindre `@236/@246`. Aucun autre
changement de banque, aucune naissance ni transition.

### Rejouer le différentiel

Cette procédure est historique (`3715d5ee`). Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.128](#t22128--seul-le-f-du-panneau-5-de-la-carte-16-devient-natif).

`$export` désigne l'export local en lecture seule. La variable
de test ne règle que l'attente de trace de 16/5, jamais le
sélecteur. Les trois différentiels permanents des panneaux 3 et 4
passent indépendamment de cette variable dans les deux builds.

```powershell
function Measure-Map16Sign5([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP16_SIGN5_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map16SignQualificationTests' --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu des panneaux échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map16-sign5-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map16Sign5 0)
# Ajouter (16, 5, 132) => (0x2a, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map16Sign5 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
# Retirer le tuple et relancer Measure-Map16Sign5 1 (échec attendu).
```

```text
map16-sign5-frames=0783BED30BD73DA66B8E8E5A3C0A1CF541916DF8F3D0F65134FE2F938BCA9378
map16-sign5-trace=10D269F2DEB3FFAE51A3AEABEAADEA2CCBC2CBC6CF0DB48D31948597ACE0856F
```

Après retrait et reconstruction, seule l'attente native du
panneau 5 échoue sur `Assert.Empty`, avec exactement les deux F
du tick 6. Les **28 tests ciblés** passent ensuite avec
l'attente legacy, dont les 24 cas
`ExportedEntryOutsideSharedMenuPortStaysInterpreted`. Le census
de T2.2.125 reste à 32/56 natifs et 24 exclusions, dont 16/5 et
358/12.

**Recette en jeu en attente (🧪)** : rejoindre le panneau depuis
une vraie entrée ; vérifier les branches actives avec leurs
prérequis gagnés en jeu, puis la revisite, la sauvegarde et le
rechargement. Le différentiel est limité à la prise mesurée ;
aucun port livré.

## T2.2.128 : seul le F du panneau 5 de la carte 16 devient natif

Seul `16/Entities/5/F:132 @580 → Shared_S042` rejoint le
sélecteur (`0x2A`, mode 0 sans rotation).
Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon
ni de décodage, et **33 natifs sur 56**. Les **23 exclusions**
correspondent exactement aux tuples et opérandes du test
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` : seul 16/5
en sort et 358/12 reste exclu.

[`Map16SignQualificationTests`](../Alundra.Tests/Arcs/Map16SignQualificationTests.cs)
rejoue la prise sud hors axe dans un seul build : natif par
défaut et contretémoin interprété via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Les traces ordonnées et les **83 états**
(0–82) sont comparés directement, sans variable ni empreinte.
Seuls `F 0x0D @580` et `F 0xFF @583` au tick 6 sont masqués
après preuve de leur présence exacte en legacy et de leur
absence en natif. Aucun F voisin ne s'exécute ; les trois
différentiels permanents des panneaux 3 et 4 sont inchangés.

Dans les deux modes : contact H2 exclusif à 6, latch sous Carré,
`Shared_S042_p0` en `MenuOpen` sans `MessageBox`, direction 0
conservée malgré `0x1E` vers le héros, fermeture avec contrôle
libre à 65 et recul à 67. Au tick 0, A `@74` du record 2 pose
`T0x80B5` et B `@320` modifie le sol distant `(45,11)` de
`0x90` à `0x10`. Après le recul, `B @220` atteint `@222` au
tick 78 puis efface `G0x01C6` déjà clair au tick 81 sans
atteindre `@236/@246`. Aucun autre changement de banque,
aucune naissance ni transition.

Build solution et **330 tests ciblés** :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : rejoindre le panneau depuis
une vraie entrée ; vérifier les branches actives avec leurs
prérequis gagnés en jeu, puis la revisite, la sauvegarde et le
rechargement. Le banc ne qualifie pas ces parcours.

**Prochaine qualification bornée, non exercée :**
`12/Entities/1/F:129 @832 → Shared_S034` a le corps `0D 22 00 FF`.
Le panneau est activé dans l'export en `(180,344,96)` et n'a
pas d'autre racine ; les seuls sites dynamiques recensés ciblent
les records 0 et 19, pas ce panneau. Depuis la seule pose sud
candidate `(186,367,96)`, tenir Haut au vrai pad sans injection
après l'arrivée. Jusqu'à `Y=358`, l'empreinte `21×15×32` couvre
les colonnes 7–8 et rangées 21–23, six cellules plates à Z96
avec `walkability=0` et `ground_property=0`. Arrêter au premier
contact, obstacle ou verrou, à la limite du corridor ou après
18 ticks au plus. Si le contact est exclusif, vérifier la
lecture legacy, la direction mesurée puis la fermeture et le
recul, sans forcer les sept programmes B de la carte ni les
naissances. La prise au pad et l'accès depuis une vraie entrée
ne sont pas prouvés ; aucune activation de 12/1 ici.

## T2.2.129 : lecture legacy hors axe du panneau 1 de la carte 12

[`Map12SignQualificationTests`](../Alundra.Tests/Arcs/Map12SignQualificationTests.cs)
adopte la seule pose bornée en
[T2.2.128](#t22128--seul-le-f-du-panneau-5-de-la-carte-16-devient-natif),
`(186,367,96)`. Aucun état ni mouvement n'est imposé après
l'arrivée. Haut seul, au plus 18 ticks et sans engager un
pas entier au-delà de `Y=358`. Les cinq premiers pas sont
libres ; au sixième, seul le panneau 1 écourte le pas H2
de `-1.625` à `-0.6875` px, sans obstacle H1 ni verrou.
Le héros est en `(186,359,96)`, tuile `(7,22,6)`.

Avant Carré, la direction actuelle et cible du panneau est `0`
contre `0x1E` vers le héros pour le vecteur `(6,15)`. Carré
pose le latch sur le panneau 1 ; seuls `F 0x0D @832` et
`F 0xFF @835` au tick 6 ouvrent `Shared_S034_p0` en `MenuOpen`
sans `MessageBox`. Le panneau conserve la direction `0`. Le
contrôle revient à la fermeture à 71 ; le tick neutre suivant
ne déplace pas le héros. Bas à 73 le fait reculer jusqu'à
`(186,359.8125,96)`, latch effacé et sans réouverture. Le F
voisin `@836/@839` n'est pas exécuté.

Il n'y a **aucune trace A**. Les sept racines B sont bien
visitées ; une racine visitée ne prouve pas sa branche active.

| Racine | Chemin et effet observés jusqu'au recul |
|---|---|
| `B:129 @68` | Après la temporisation, les tests `@70/@105/@132` écartent les trois bandes sud ; `@154` sélectionne la bande `Y=20..29` au tick 2. Son `BD/BF @164/@167` demande le son `0x009A` ; pause `@172`, attente `@173` non terminée. |
| `B:130 @192` | `G0x01C5` clair fait sauter au `FF @269` ; `0x2D @265` (record 0) n'est pas atteint. |
| `B:131 @272` | `G0x01C5` clair fait sauter au `FF @327`, sans parcourir le relais. |
| `B:132 @328` | Dix passages sur `0x37`, sans sortie du délai `0x14` ni effet de la suite. |
| `B:133 @368` | Test de la cellule `(36,33,6)` à `@370`, faux ; `@377` ramène à l'attente, sans atteindre le test suivant. |
| `B:134 @404` | Les mêmes tests choisissent la bande `Y=20..29` à `@490` au tick 2. `BD/BF @500/@503` demande le son `0x009B` ; pause `@508`, attente `@509` non terminée. |
| `B:135 @528` | `BD/BF @528/@531` demande le son `0x00A2` au tick 0. `0x06 @536` efface `G0x0585` déjà clair. Après `@539`, les prédicats `@540/@555/@567/@579` n'ouvrent pas la branche active, et `@591` reboucle à `@539` avec `G0x0585` clair. |

Les six instructions audio `BD/BF` sont **dégradées faute de
système son dans le banc** : leurs demandes sont tracées, pas
leur rendu. Aucun changement de banque, aucune écriture de
cellule ni variation des flags de portail. L'autre site
dynamique est `C:146 @801` (`0x8B`, record 19), sur le
record 18 : le C commence à `@780`, passe par `0x2B @781`,
ne détecte pas d'attaque correspondante à `0x95 @782` et
redémarre via `0x4B @792`. Les records 0 et 19 restent
absents, sans naissance ni transition. Aucun délai prolongé
ni prérequis forcé ; les autres chemins demeurent statiques.

Build solution et **28 tests ciblés** : ce banc, les quatre
différentiels permanents des trois panneaux de la carte 16 et
les 23 exclusions exactes, dont 12/1 et 358/12.
**Recette en jeu en attente (🧪)** : rejoindre la pose depuis
une vraie entrée ; vérifier lecture, fermeture, recul et
rendu sonore. Les branches actives avec leurs prérequis,
la revisite et la sauvegarde restent non exercées. Aucun port livré.

## T2.2.130 : différentiel natif/legacy du panneau 1 de la carte 12

Deux vrais builds à partir de `89d365ca` rejouent la prise sud
hors axe `(186,367,96)` au vrai pad. Le second ajoute uniquement
`12/Entities/1/F:129 @832 → Shared_S034` au sélecteur (`0x22`,
mode 0 sans rotation).
[`Map12SignQualificationTests`](../Alundra.Tests/Arcs/Map12SignQualificationTests.cs)
exige exactement `F 0x0D @832` et `F 0xFF @835` au tick 6 en
legacy et **aucune** instruction F en natif. Après ces preuves,
seules ces deux instructions exactes sont masquées ; le F
voisin `@836/@839` reste absent.

Les traces ordonnées restantes et les **86 états** (0–85)
concordent. Contact H2 exclusif à 6, latch sous Carré,
`Shared_S034_p0` en `MenuOpen` sans `MessageBox`, direction 0
malgré `0x1E` vers le héros, fermeture avec contrôle libre à 71
et recul à 73 : mêmes résultats dans les deux builds. Les sept
B et `C @780` gardent les chemins observés en T2.2.129, sauf
la sortie du délai détaillée ci-dessous. Aucune trace A.
`B @536` efface `G0x0585` déjà clair, sans changement de
banque. Les six instructions audio `BD/BF` restent dégradées
dans le banc : seule leur trace est comparée, pas le rendu.
Aucune cellule ni flag de portail modifié, aucune naissance
des records 0/19, et aucune transition.

**Sortie de `B @328` observée.** Dix passages du `37 14` ont
lieu jusqu'au recul. Une seule attente neutre de 12 ticks
couvre les passages manquants jusqu'à la pause `0x00 @330`
au tick 84. Les deux rejeux s'arrêtent à l'échantillon 85,
en `(186,360.21875,96)`, sans atteindre la nouvelle
temporisation `@331` ni le prédicat `@333`. Leur chemin reste
non exercé, comme les sites de naissance `@265/@801`.

### Rejouer le différentiel

Cette procédure est historique (`733c62fa`). Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.131](#t22131--seul-le-f-du-panneau-1-de-la-carte-12-devient-natif).

`$export` désigne l'export local en lecture seule. La variable
de test ne règle que l'attente de trace de 12/1, jamais le
sélecteur. Les différentiels des trois panneaux de la carte 16
restent indépendants.

```powershell
function Measure-Map12Sign1([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP12_SIGN1_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests' `
        --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu des panneaux échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map12-sign1-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map12Sign1 0)
# Ajouter (12, 1, 129) => (0x22, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map12Sign1 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
# Retirer le tuple et relancer Measure-Map12Sign1 1 (échec attendu).
```

```text
map12-sign1-frames=F6ED8B7D66BDDECDE09690E555FFB69660E2EDBFEB77D803711BF2390A70BAA9
map12-sign1-trace=1EB8084A71944F4B16E051275BFDF63E50DB378272DC8205A31AA2C7A3713EAB
```

Après retrait et reconstruction, seule l'attente native de
12/1 échoue sur `Assert.Empty`, avec exactement les deux F du
tick 6. Les **28 tests ciblés** passent ensuite avec l'attente
legacy, dont les 23 cas
`ExportedEntryOutsideSharedMenuPortStaysInterpreted`. Le census
de T2.2.128 reste à 33/56 natifs et 23 exclusions, dont 12/1
et 358/12.

**Recette en jeu en attente (🧪)** : rejoindre le panneau depuis
une vraie entrée ; vérifier le rendu audio, les branches actives
avec leurs prérequis, puis la revisite, la sauvegarde et le
rechargement. Le différentiel est limité au trajet mesuré ;
aucun port livré.

## T2.2.131 : seul le F du panneau 1 de la carte 12 devient natif

Seul `12/Entities/1/F:129 @832 → Shared_S034` rejoint le
sélecteur (`0x22`, mode 0 sans rotation).
Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon
ni de décodage, et **34 natifs sur 56**. Les **22 exclusions**
correspondent exactement aux tuples et opérandes du test
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` : seul 12/1
en sort ; 12/2 et 358/12 restent exclus.

[`Map12SignQualificationTests`](../Alundra.Tests/Arcs/Map12SignQualificationTests.cs)
rejoue la prise sud hors axe dans un seul build : natif par
défaut et contretémoin interprété via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Les traces ordonnées et les **86 états**
(0–85) sont comparés directement, sans variable ni empreinte.
Seuls `F 0x0D @832` et `F 0xFF @835` au tick 6 sont masqués
après preuve de leur présence exacte en legacy et de leur
absence en natif. Le F voisin `@836/@839` reste absent et les
différentiels des trois panneaux de la carte 16 sont inchangés.

Dans les deux modes : contact H2 exclusif à 6, latch sous Carré,
`Shared_S034_p0` en `MenuOpen` sans `MessageBox`, direction 0
conservée malgré `0x1E` vers le héros, fermeture avec contrôle
libre à 71 et recul à 73. Sept B et le C `@780` sont tracés,
sans A ; `B @536` efface `G0x0585` déjà clair. La seule
attente neutre de 12 ticks fait passer de `@328` à la pause
`@330` au tick 84, sans poursuivre `@331/@333`. Les six
instructions audio restent dégradées dans le banc : seul leur
passage est vérifié. Aucun changement de banque, aucune
écriture de cellule, naissance ni transition.

Build solution et **330 tests ciblés** :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : rejoindre le panneau depuis
une vraie entrée ; vérifier le rendu audio, les branches actives
avec leurs prérequis, puis la revisite, la sauvegarde et le
rechargement. Le banc ne qualifie pas ces parcours.

**Prochaine qualification bornée, non exercée :**
`12/Entities/2/F:130 @836 → Shared_S035` a le corps `0D 23 00 FF`.
Le panneau est activé dans l'export en `(924,552,96)`, sans
autre racine ni site dynamique recensé qui le cible. Une seule
pose candidate à l'est, `(955,558,96)`, permet de borner Gauche
au vrai pad sans injection après l'arrivée : jusqu'à `X=944`,
l'empreinte `21×15×32` couvre les colonnes 38–40 et les rangées
34–35, plates à Z96, `walkability=0` et sans bit de portail.
Arrêter au premier contact, obstacle ou verrou, à la limite du
corridor ou après 18 ticks au plus. Si le contact est exclusif,
mesurer la direction et la prise legacy. La pose est dans la
bande `Y=30..39` des tests B `@132/@468`, pas celle de 12/1 ;
leurs effets ne sont pas extrapolés. Aucun essai ni activation de
12/2 ici.

## T2.2.132 : l'approche est du panneau 2 de la carte 12 atteint sa limite sans contact

[`Map12SignQualificationTests`](../Alundra.Tests/Arcs/Map12SignQualificationTests.cs)
adopte la seule pose candidate `(955,558,96)`, bornée en
[T2.2.131](#t22131--seul-le-f-du-panneau-1-de-la-carte-12-devient-natif).
Gauche au vrai pad, sans injection après l'arrivée : le
premier pas vaut `-1.21875` px, les quatre suivants `-2.4375`
px chacun. Aucun pas n'est écourté en H1 ou H2 ; aucun
obstacle ni verrou. À l'échantillon 5, le héros est en
`(944.03125,558,96)`, tuile `(39,34,6)`. Un pas entier de
plus l'amènerait à `X=941.59375`, au-delà de la limite
`X=944` : Gauche est relâché sans avancer d'un tick de plus.
Le corridor, et non le budget de 18 ticks, arrête l'essai.

Il n'y a **pas de contact exclusif observé**, ni latch, F,
menu ou transition. Le corps `0D 23 00 FF` à `@836` désigne
bien `Shared_S035`, mais aucune prise n'a été tentée : rotation,
page, fermeture, recul et attente après recul ne sont pas
mesurés. Pas d'autre pose ni de dépassement du corridor.

Les sept B sont visités, sans trace A. À la différence de la
prise 12/1, le héros est dans la bande `Y=30..39` : au tick 2,
les tests `@132/@468` passent et mènent aux demandes `BD/BF
@142/@145` (son `0x009A`) et `@478/@481` (son `0x009B`), puis
aux sauts `@150/@486` directement vers les attentes `@173/@509`.
Les demandes `@164/@167` et `@500/@503` de 12/1 ne partent pas.
`B @528` demande toujours `0x00A2` à `@528/@531` au tick 0 et
efface `G0x0585` déjà clair à `@536` ; les six instructions
audio sont dégradées dans le banc, sans preuve de rendu.
`B @192/@272` termine à `@269/@327`, `@368` reboucle après le
test de `@370` et `@328` ne sort pas de son attente pendant
les cinq ticks. Aucun changement de banque, aucune écriture de
cellule ni variation des flags de portail.

Le C `@780` atteint le prédicat d'attaque `@782` puis le
redémarrage `@792` ; le site `0x8B @801` (record 19) n'est
pas atteint. Le `0x2D @265` (record 0) ne part pas non plus.
Les records 0 et 19 restent absents ; aucune naissance n'est
observée. Aucune branche active n'a été forcée.

Build solution et **28 tests ciblés** : cet arrêt à la limite,
les différentiels permanents de 12/1 et de la carte 16 et les
22 exclusions exactes, dont 12/2 et 358/12.
**Recette en jeu en attente (🧪)** : établir l'accès et le
contact depuis une vraie entrée avant de vérifier lecture,
fermeture et recul ; vérifier aussi le rendu audio, les branches
actives, la revisite et la sauvegarde. Aucun port livré.

## T2.2.133 : un pas borné atteint le panneau 2 de la carte 12

Le [banc de la borne `X=944`](#t22132--lapproche-est-du-panneau-2-de-la-carte-12-atteint-sa-limite-sans-contact)
est inchangé. Le [nouveau rejeu](../Alundra.Tests/Arcs/Map12SignQualificationTests.cs)
mesure la géométrie à l'arrivée, puis la revérifie à l'échantillon 5, avant
toute tentative de pas supplémentaire. Le panneau 2 figure dans la liste
de collision runtime : à `(924,552,96)`, son décalage `(-10,-6,0)` et
ses dimensions `20×14×28` donnent la boîte semi-ouverte
`[914,934) × [546,560) × [96,124)`. Le héros a le décalage
`(-10,-7,0)` et les dimensions `21×15×32`. À `(944.03125,558,96)`,
Y et Z se recouvrent ; il reste **0.03125 px** entre les deux faces en X.
La sonde runtime est libre au ras de la face (`X=944`) et désigne
uniquement le panneau 2 au premier flottant inférieur et à l'extrémité
du pas entier (`X=941.59375`). Aucun autre volume de la liste de collision
ne croise le balayage.

La boîte du contrôleur (`21×15×32`, centre relatif `(0.5,0.5,16)`)
couvre, même si ce pas n'est pas écourté, `X=931.59375..955.03125`
et `Y=551..566` (colonnes 38–39, lignes 34–35). Chaque position entière
échantillonnée sous cette empreinte donne un sol praticable à `Z=96`
avec le masque runtime du contrôleur : walkability brut `0`, propriété
`0x00` ou `0x10`, ni trou ni portail. Cela autorise **un seul** pas Gauche
de plus après les cinq pas libres rejoués depuis `(955,558,96)`.
À l'échantillon 6, H1 demande `-2.4375` px et n'en applique que
`-0.03125` : le héros s'arrête à `(944,558,96)` au contact exclusif du
panneau 2, sans obstacle H2 ni verrou. Aucun déplacement, contact, latch
ou état n'est imposé après l'arrivée.

Avant Carré, aucun F ni latch. Carré pose le latch du panneau 2 et
exécute seulement le F legacy `0x0D @836` puis `0xFF @839` (tick 6,
échantillon 7) ; le F voisin `@832/@835` est absent. La page est
`Shared_S035_p0` : `MenuOpen` est actif, `MessageBox` ne l'est pas.
Directions actuelle et cible restent à `0`, alors que la direction vers
le héros au contact vaut `0x19`. Le pad ferme le menu à l'échantillon 86
et rend le contrôle ; le latch est encore présent à la fermeture. Après
un tick neutre sans déplacement, Droite recule de `1.21875` px jusqu'à
`(945.21875,558,96)` à l'échantillon 88, sans contact, latch ni réouverture.

La prise conserve les sept B et l'absence de A. Les bandes `@132/@468`
exécutent toujours `BD/BF @142/@145` (`0x009A`) et `@478/@481`
(`0x009B`) au tick 2, et non les demandes de la bande de 12/1. Avec
`@528/@531` (`0x00A2`, tick 0), cela fait six demandes audio dégradées,
pas six sons entendus. `@536` efface `G0x0585` déjà clair, sans mutation
des banques, des cellules ni des flags de portail. Les seuls passages de
`B @328` sont le délai `0x37` aux ticks `0–6, 85–87` ; pas de sortie à
`@330` ni de prolongement après le recul. Le C `@780` atteint le test
d'attaque `@782` puis redémarre à `@792` ; ni le site `@265` (record 0)
ni le site `@801` (record 19) n'est atteint. Aucune naissance ni transition.

Build solution et **29 tests ciblés** : les deux bancs de 12/2, les
différentiels natifs de 12/1 et 16, les 22 exclusions dont 12/2 et 358/12.
**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
prise et reprise au pad, rendu audio, branches actives, revisite et
sauvegarde. Aucun port ni essai depuis une autre pose.

## T2.2.134 : différentiel natif/legacy du panneau 2 de la carte 12

Deux vrais builds à partir de `f78bfdb8` rejouent la même prise est
hors axe `(955,558,96)` au vrai pad. Le second ajoute uniquement
`12/Entities/2/F:130 @836 → Shared_S035` (`0x23`, mode 0 sans
rotation). [`Map12SignQualificationTests`](../Alundra.Tests/Arcs/Map12SignQualificationTests.cs)
exige exactement `F 0x0D @836` puis `F 0xFF @839` au tick 6 en
legacy et **aucune** instruction F en natif. Seules ces deux
instructions exactes sont ensuite masquées ; le F voisin `@832/@835`
reste absent.

Les traces ordonnées restantes et les **89 états** (0–88) concordent.
À l'échantillon 6, le seul pas supplémentaire autorisé produit le
contact H1 exclusif à `X=944`. Sous Carré, même latch et même page
`Shared_S035_p0` en `MenuOpen` sans `MessageBox`. La direction du
panneau reste à `0` malgré `0x19` vers le héros. Même fermeture avec
contrôle libre à 86, puis recul à `(945.21875,558,96)` à 88. Pas
d'attente ajoutée après le recul ; la sortie du délai `B @328`
(`@330`) n'est pas exercée.

Sept B et `C @780`, sans trace A. Les bandes `@132/@468` passent
par `@142/@145` et `@478/@481`, distinctes de celles de 12/1.
Avec `@528/@531`, les six demandes `BD/BF` restent dégradées ;
le rendu audio n'est pas mesuré. `@536` efface `G0x0585` déjà
clair, sans changement de banque, de cellule ou de flag de portail.
Les sites `@265` et `@801` ne sont pas atteints ; aucune naissance
des records 0/19 ni transition.

### Rejouer le différentiel

Cette procédure est historique (`d4ab9422`). Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.135](#t22135--seul-le-f-du-panneau-2-de-la-carte-12-devient-natif).

`$export` désigne l'export local en lecture seule. La variable ne règle
que l'attente de trace de 12/2 ; elle n'a aucun effet sur le dispatch.
Le banc de la borne `X=944` et les différentiels de 12/1 et 16 n'en
dépendent pas. Les exclusions se testent sans le tuple temporaire.

```powershell
function Measure-Map12Sign2([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP12_SIGN2_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests' `
        --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu des panneaux échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map12-sign2-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map12Sign2 0)
# Ajouter (12, 2, 130) => (0x23, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map12Sign2 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
# Retirer le tuple et relancer Measure-Map12Sign2 1 (échec attendu).
```

```text
map12-sign2-frames=8B1086E50B973BD6F21FD0321F38AEF053F431FB40A9D7D0EFA27838C0461940
map12-sign2-trace=BFB647F54A9C8E14DB4F50E7A04BA645AC0F293E7957B94AC751859CAFA68857
```

Après retrait et reconstruction, seule l'attente native de 12/2
échoue (`Assert.Empty`), avec exactement les deux F du tick 6.
Les **29 tests ciblés** passent avec l'attente legacy, dont les
22 cas `ExportedEntryOutsideSharedMenuPortStaysInterpreted` ;
12/2 et 358/12 restent exclus.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement. Aucun port livré.

## T2.2.135 : seul le F du panneau 2 de la carte 12 devient natif

Seul `12/Entities/2/F:130 @836 → Shared_S035` rejoint le sélecteur
(`0x23`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ni
de décodage, et **35 natifs sur 56**. Les **21 exclusions**
correspondent exactement aux tuples et opérandes de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` : seul 12/2
en sort ; 358/12 reste interprété.

[`Map12SignQualificationTests`](../Alundra.Tests/Arcs/Map12SignQualificationTests.cs)
rejoue la prise est hors axe dans un seul build : natif par défaut
et contretémoin interprété via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Les traces ordonnées et les **89 états**
(0–88) sont comparés directement, sans variable ni empreinte.
Seuls `F 0x0D @836` et `F 0xFF @839` au tick 6 sont masqués après
preuve de leur présence exacte en legacy et de leur absence en
natif. Le F voisin `@832/@835` reste absent. Le banc de la borne
`X=944` et les différentiels de 12/1 et 16 sont préservés.

Les deux modes conservent le contact H1 exclusif à `X=944` à
l'échantillon 6, le latch sous Carré, `Shared_S035_p0` en `MenuOpen`
sans `MessageBox`, la direction 0 malgré `0x19` vers le héros, la
fermeture avec contrôle libre à 86 et le recul à 88. Sept B, dont
les bandes `@132/@468`, et le C `@780` sont tracés, sans A ;
`B @536` efface `G0x0585` déjà clair. Six demandes audio dégradées
sont comparées, sans mesure du rendu. Aucune mutation des banques,
des cellules ou des flags de portail, aucune naissance des records
0/19 ni transition. La sortie du délai `B @328` reste non exercée.

Build solution et **331 tests ciblés** :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement.

**Prochaine qualification bornée, non exercée :**
`15/Entities/3/F:132 @1056 → Shared_S038` (`0D 26 00 FF`).
Le panneau générique est activé dans l'export à `(840,360,112)`,
avec F pour seule racine et sans site de naissance le ciblant.
Pour une seule prise sud légèrement hors axe, depuis `(834,384,112)`,
tenir Haut au vrai pad, sans injection après l'arrivée ; arrêter
au premier contact, obstacle ou verrou, à la limite `Y=373` ou
après sept ticks au plus. Ne pas engager un pas entier qui franchirait
la limite. Le balayage de l'empreinte `21×15×32` dans cette bande
couvre les colonnes 34–35 et les rangées 22–24, plates à Z112,
`walkability=0` et `ground_property=0`. Mesurer les volumes runtime
et le pas maximal avant de prolonger l'approche : le terrain seul
ne prouve pas le contact.

La trajectoire garde le héros en colonne 34, hors de la zone
`X=26..27` du test B `@78` qui garde les sites `@93/@95/@97/@99`.
Les autres dépendances restent à observer, notamment la naissance
conditionnelle du record 8 (`B @129`) et celle du record 10
(`C @921`). Ne forcer aucune branche ni déduire leur absence du
corridor. Aucun rejeu ni activation de 15/3.

## T2.2.136 : la prise sud du panneau 3 de la carte 15 atteint le contact

[`Map15SignQualificationTests`](../Alundra.Tests/Arcs/Map15SignQualificationTests.cs)
adopte la seule pose `(834,384,112)`. Avant tout pad, le panneau
à `(840,360,112)` est bien présent dans la liste de collision :
décalage `(-10,-6,0)`, dimensions `20×14×28`, boîte semi-ouverte
`[830,850) × [354,368) × [112,140)`. La boîte du héros a le
décalage `(-10,-7,0)` et les dimensions `21×15×32`. X et Z
se recouvrent, avec **9 px** à parcourir jusqu'à l'affleurement
`Y=375`. La sonde runtime est libre au ras de la face et désigne
le panneau 3 au premier flottant inférieur ; aucun autre volume
chargé ne croise le balayage.

Le maximum de marche vers le nord, calculé sur l'animation de
marche chargée et sa composante directionnelle, vaut `1.625 px`
par tick, sans poussée ni plateforme. Sept pas entiers donnent
une borne conservative **`Y=372.625`**, sous la limite statique
`Y=373`. Avant de l'autoriser, le banc vérifie toute l'empreinte
du contrôleur jusqu'à cette borne : `X=824..845`, `Y=365.625..392`,
colonnes 34–35 et rangées 22–24. Sous le masque chargé, tous
les échantillons donnent un sol plat à Z112, walkability et
propriété de sol nuls, sans trou ni portail. La sonde donne
encore le seul panneau à `Y=372.625`.

Haut avance de `0.8125` px puis cinq fois de `1.625` px sans
contact ni verrou, jusqu'à `Y=375.0625`. Le pas entier suivant
pourrait atteindre `Y=373.4375`, dans le balayage vérifié.
Le septième pas est écourté de `-1.625` demandé à `-0.0625`
appliqué : contact H2 exclusif avec le panneau à `(834,375,112)`,
sans obstacle H1 ni verrou. Pas d'autre pose ni état imposé.

Au chargement, la direction courante du panneau est la sentinelle
`0xFFFFFFFF` et la cible vaut `0`. Au contact puis pendant la
lecture, les deux valent `0`, contre `0x02` vers le héros. Avant Carré, aucun F ni
latch. Carré pose le latch du panneau et ouvre `Shared_S038_p0`
avec `F 0x0D @1056` puis `0xFF @1059` au tick 7 (échantillon 8) :
`MenuOpen`, sans `MessageBox`. Le pad ferme le menu à l'échantillon
90 et rend le contrôle ; le latch est encore présent à la fermeture.
Un tick neutre ne déplace pas le héros. Bas le recule jusqu'à
`(834,375.8125,112)` à 92, sans contact, latch ni réouverture.

Les cinq racines B sont `@72/@124/@136/@156/@248`.
`B @78` teste la zone et `@85` reboucle ; les sites
`@93/@95/@97/@99` ne sont pas exécutés et les records 0/1/2/24
restent absents. En revanche `B @129` fait réellement naître
le record 8 à l'échantillon 1 ; son `A @56 → @60 → @63` est
tracé. `B @131` lance l'effet de carte du record 1 (effet 0
observé dans le réservoir au même échantillon, sans preuve de
rendu). Le seul C observé suit `@896 → @897 → @898 → @902 → @912` ;
il n'atteint pas `@921` et le record 10 reste absent.

`B @156` exécute ses écritures sur `G0x0582–0x0584` ;
le seul changement net de banque à 92 est `G0x0583`, passé
de clair à posé. Pas de changement net des temporaires ou
des flags de portail, aucune écriture de cellule ni transition.
Les six demandes pour `0x00E9` sont dégradées, pas entendues :
`BD/BF @156/@159` au tick 0, `BF @250/@270` au tick 2,
`BF @277` au tick 5 et `BF @284` au tick 89. Aucun parcours
ni branche supplémentaire n'est forcé après le recul.

Build solution et **332 tests ciblés** : qualification de 15/3,
bancs 12 et 16, et suite `ImmediateLocalDialogueTests` dont les
21 exclusions exactes (15/3 et 358/12 inclus). **Recette en jeu en
attente (🧪)** : accès depuis une vraie entrée, lecture et recul,
rendu audio et visuel, branches actives, revisite et sauvegarde.
Aucun port livré.

## T2.2.137 : différentiel natif/legacy du panneau 3 de la carte 15

Deux vrais builds à partir de `c6bfbfe7` rejouent la même prise sud
hors axe `(834,384,112)`. Le second ajoute uniquement
`15/Entities/3/F:132 @1056 → Shared_S038` (`0x26`, mode 0 sans
rotation). [`Map15SignQualificationTests`](../Alundra.Tests/Arcs/Map15SignQualificationTests.cs)
exige exactement `F 0x0D @1056` puis `F 0xFF @1059` au tick 7 en
legacy et **aucune** instruction F en natif. Seules ces deux
instructions exactes sont ensuite masquées.

Les traces ordonnées restantes et les **93 états** (0–92)
concordent. Même contact H2 exclusif à `Y=375` à l'échantillon 7,
même latch sous Carré et même page `Shared_S038_p0` en `MenuOpen`
sans `MessageBox`. Direction courante initiale `0xFFFFFFFF`, cible
`0` ; à la prise, direction `0` contre `0x02` vers le héros.
Fermeture et contrôle libre à 90, recul et latch libéré à 92.

Les cinq racines B sont inchangées. `B @129` fait naître le
record 8 à l'échantillon 1, avec son A `@56 → @60 → @63`.
L'effet de carte demandé par `B @131` (record 1, effet 0)
est observé à 1 ; l'état des slots est comparé, pas leur rendu.
`G0x0583` passe réellement de clair à posé, seul changement net
des banques. Les six demandes `0x00E9` restent dégradées, sans
mesure du rendu audio. `B @78` et son retour `@85` passent,
sans atteindre `@93/@95/@97/@99` ; `C @896` ne va pas jusqu'à
`@921`. Ni naissance des records 0/1/2/24 et 10 ni transition,
sans écriture de cellule ou changement net de flags de portail.

### Rejouer le différentiel

Cette procédure est historique (`a3fd344a`). Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.138](#t22138--seul-le-f-du-panneau-3-de-la-carte-15-devient-natif).

`$export` désigne l'export local en lecture seule. La variable ne règle
que l'attente de trace de 15/3 ; elle n'a aucun effet sur le dispatch.
Les bancs de 12 et 16 n'en dépendent pas. Les exclusions se testent
sans le tuple temporaire.

```powershell
function Measure-Map15Sign3([int]$expectNative) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP15_SIGN3_EXPECT_NATIVE=$expectNative" `
        --filter 'FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests' `
        --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu des panneaux échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map15-sign3-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map15Sign3 0)
# Ajouter (15, 3, 132) => (0x26, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map15Sign3 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
# Retirer le tuple et relancer Measure-Map15Sign3 1 (échec attendu).
```

```text
map15-sign3-frames=5750B1035A0E3B3C16577044ABE334360E7CFF06A82BBDDF3E45DA668D4F55F5
map15-sign3-trace=1B4A206E5F2ADDCBE5DC1DB6DC4894120D203821E030D74CC51BC9B1A2E606A8
```

Après retrait et reconstruction, seule l'attente native de 15/3
échoue (`Assert.Empty`), avec exactement les deux F du tick 7.
Les **332 tests ciblés** passent ensuite avec l'attente legacy, dont
les 21 cas `ExportedEntryOutsideSharedMenuPortStaysInterpreted` ;
15/3 et 358/12 restent exclus.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio et visuel, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement. Aucun port livré.

## T2.2.138 : seul le F du panneau 3 de la carte 15 devient natif

Seul `15/Entities/3/F:132 @1056 → Shared_S038` rejoint le sélecteur
(`0x26`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ni
de décodage, et **36 natifs sur 56**. Les **20 exclusions**
correspondent exactement aux tuples et opérandes de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` : seul 15/3
en sort ; 358/12 reste interprété.

[`Map15SignQualificationTests`](../Alundra.Tests/Arcs/Map15SignQualificationTests.cs)
rejoue la prise sud hors axe dans un seul build : natif par défaut
et contretémoin interprété via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Les traces ordonnées et les **93 états**
(0–92) sont comparés directement, sans variable ni empreinte.
Seuls `F 0x0D @1056` et `F 0xFF @1059` au tick 7 sont masqués
après preuve de leur présence exacte en legacy et de leur absence
en natif. Les bancs natifs de 12 et 16 sont inchangés.

Dans les deux modes : contact H2 exclusif à `Y=375` à l'échantillon 7,
latch sous Carré et `Shared_S038_p0` en `MenuOpen` sans `MessageBox`.
Direction courante initiale `0xFFFFFFFF`, cible `0`, puis direction
`0` à la prise malgré `0x02` vers le héros. Même fermeture avec
contrôle libre à 90 et recul à 92 sans latch ni réouverture.

Les cinq racines B sont préservées, la naissance du record 8 à
`B @129` avec son A et l'état de l'effet de carte à `B @131`
concordent. `G0x0583` est réellement posé et les six demandes
`0x00E9` restent dégradées : ni le rendu visuel ni le rendu audio
ne sont mesurés. `B @78/@85` ne poursuit pas vers
`@93/@95/@97/@99`, et le C n'atteint pas `@921`. Aucune naissance
associée, écriture de cellule ou transition ; pas de changement
net des flags de portail.

Build solution et **331 tests ciblés** :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio et visuel, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement.

**Prochaine qualification bornée, non exercée :**
`8/Entities/20/F:129 @1428 → Shared_S026` (`0D 1A 00 FF`).
Le panneau générique est activé dans l'export à `(876,424,96)`,
avec F pour seule racine. Aucun des trois sites dynamiques
recensés ne le cible (`B @665` vise 19, `B @1285` vise 9,
`C @1397` vise 24). Ces branches et les autres racines du monde
restent à mesurer, pas à forcer.

Pour une seule prise sud hors axe, depuis `(870,448,96)`, mesurer
à froid les volumes et le pas maximal. Avec le pas de marche de
`1.625 px` à confirmer, sept pas entiers couvrent `Y≥436.625` ;
l'empreinte `21×15×32` balaie `X=860..881`, `Y=429.625..456`
(colonnes 35–36, rangées 26–28), plates à Z96, sans walkability
ni propriété de sol. Au vrai pad Haut, arrêter au premier contact,
obstacle ou verrou, à la borne vérifiée ou à sept ticks ; ne pas
engager de pas entier hors du balayage. Le terrain ne prouve
pas l'accès ou le contact runtime. Aucun rejeu ni activation de 8/20.

## T2.2.139 : la prise sud du panneau 20 de la carte 8 atteint le contact

[`Map8SignQualificationTests`](../Alundra.Tests/Arcs/Map8SignQualificationTests.cs)
adopte la seule pose `(870,448,96)`. Avant le pad, le panneau en
`(876,424,96)` figure dans la liste de collision : décalage
`(-10,-6,0)`, dimensions `20×14×28`, boîte semi-ouverte
`[866,886) × [418,432) × [96,124)`. Le héros a le décalage
`(-10,-7,0)` et les dimensions `21×15×32`. X et Z se recouvrent ;
9 px séparent le héros de l'affleurement `Y=439`. La sonde
runtime est libre à `439` et ne donne que le panneau au
premier flottant inférieur ; aucun autre volume chargé ne
croise le balayage.

Le maximum de marche vers le nord, calculé sur l'animation
chargée et le vecteur Haut, vaut `1.625 px` par tick, sans
poussée ni plateforme. Sept pas entiers donnent la borne
conservatrice `Y=436.625`. Le banc vérifie avant le pad toute
l'empreinte du contrôleur jusque-là : `X=860..881`,
`Y=429.625..456`, colonnes 35–36 et rangées 26–28. Le sol
est plat à Z96, praticable sous le masque runtime, avec
walkability et propriété de sol nuls. La sonde donne également
le seul panneau à `Y=436.625`.

Haut avance de `0.8125` px puis cinq fois de `1.625` px sans
contact ni verrou, jusqu'à `Y=439.0625`. Le septième pas entier
pourrait atteindre `Y=437.4375`, dans le balayage validé ; le
solveur n'applique que `-0.0625` px sur `-1.625` demandés.
Contact exclusif H2 avec le panneau à `(870,439,96)`,
sans obstacle H1 ni verrou. Aucune autre pose, injection ni
mouvement imposé après l'arrivée.

Au chargement, la direction courante est la sentinelle `0xFFFFFFFF`,
la cible est `0`. Au contact puis pendant la lecture, les deux
valent `0`, contre `0x02` vers le héros. Avant Carré, aucun F ni
latch. Carré pose le latch du panneau et ouvre `Shared_S026_p0`
avec `F 0x0D @1428` puis `0xFF @1431` au tick 7 (échantillon 8) :
`MenuOpen`, sans `MessageBox`. Le F voisin `@1432/@1435` reste
absent. Le menu ferme à 89 avec contrôle rendu et latch encore
présent. Un tick neutre ne déplace pas le héros. Bas le recule à
`(870,439.8125,96)` à 91, sans contact, latch ni réouverture.

Les dix racines B sont `@84/@88/@228/@608/@700/@756/@880/@1004/@1096/@1280`,
sans trace A. Le B `@608` saute à `@698` et n'atteint pas le site
de naissance `@665` (record 19). Le B `@1280` saute à `@1287`
sans atteindre `@1285` (record 9). Le seul C suit
`@1372 → @1373 → @1374 → @1378 → @1388` sans atteindre `@1397`
(record 24). Ces sites sont recensés statiquement mais ne sont pas
exécutés dans la prise : les trois records restent absents et
aucune naissance d'entité n'est observée.

Le B `@710` crée réellement l'effet de carte du record 0 (effet 0
observé dans le réservoir dès l'échantillon 1, sans preuve de
rendu). Les deux changements nets de banque à 91 sont
`G0x02BC` et `G0x0582`, passés de clair à posé, avec les écritures
tracées à `@96/@192` et `@1012/@1064`. Pas de changement net
des temporaires ou des flags de portail, aucune écriture de
cellule ni transition.

Les **18 demandes audio** sont dégradées, pas entendues :
`BD/BF @88/@91` (`0x00D8`) et `@1004/@1007` (`0x00E9`) au
tick 0, `BD/BF @852/@855` (`0x009A`) et `@976/@979` (`0x009B`)
au tick 2, puis les demandes `BF @230/@1098` (`0x00D8/0x00E9`)
aux ticks 2, 4, 6, 88 et 90. Aucun prolongement après le recul ;
aucune branche active forcée.

Build solution et **332 tests ciblés** : qualification de 8/20,
bancs 12, 15 et 16, et suite `ImmediateLocalDialogueTests` dont
les 20 exclusions exactes (8/20 et 358/12 inclus). **Recette
en jeu en attente (🧪)** : accès depuis une vraie entrée,
lecture et recul, rendus audio et visuel, branches actives,
revisite et sauvegarde. Aucun port livré.

## T2.2.140 : différentiel natif/legacy du panneau 20 de la carte 8

Deux vrais builds reprennent le [même trajet au pad](#t22139--la-prise-sud-du-panneau-20-de-la-carte-8-atteint-le-contact)
depuis `(870,448,96)`. Le second ajoute uniquement
`8/Entities/20/F:129 @1428 → Shared_S026` (`0x1A`, mode 0 sans
rotation). Le banc exige exactement `F 0x0D @1428` puis `F 0xFF @1431`
au tick 7 en legacy et **aucune** instruction F en natif. Seules ces
deux instructions exactes sont ensuite masquées ; le F voisin
`@1432/@1435` reste absent dans les deux builds.

Les **92 états** (0–91) et les **296 instructions ordonnées** restantes
concordent. Même direction initiale `0xFFFFFFFF` (cible `0`), contact
exclusif H2 à `Y=439` au septième pas, direction `0` contre `0x02`
vers le héros, latch sous Carré et page `Shared_S026_p0` en `MenuOpen`
sans `MessageBox`. Le contrôle revient à la fermeture (89), puis Bas
recule le héros à `Y=439.8125` (91) et libère le latch sans réouverture.

Les dix racines B et le seul C suivent les mêmes chemins, sans A,
sans passage par `B @665`, `B @1285` ni `C @1397`, sans naissance
des records 19, 9 ou 24 ni autre naissance d'entité. `B @710` crée
l'effet de carte du record 0 à l'échantillon 1 ; c'est l'état du
réservoir qui est comparé, pas le rendu. `G0x02BC` et `G0x0582`
passent réellement de clair à posé, sans autre changement net de
banque, sans écriture de cellule ni transition. Les 18 demandes
audio dégradées concordent, sans preuve de restitution audio.

### Rejouer le différentiel

Cette procédure historique s'applique à `31c34f1f`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.141](#t22141--seul-le-f-du-panneau-20-de-la-carte-8-devient-natif).

`$export` désigne l'export local en lecture seule. La variable ne règle
que l'attente de trace de 8/20, sans effet sur le dispatch ni sur les
bancs 12, 15 et 16. Les exclusions se testent sans le tuple temporaire.

```powershell
$benches = 'FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests'
function Measure-Map8Sign20([int]$expectNative, [string]$filter = $benches) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP8_SIGN20_EXPECT_NATIVE=$expectNative" --filter $filter `
        --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu des panneaux échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map8-sign20-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map8Sign20 0)
# Ajouter (8, 20, 129) => (0x1a, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map8Sign20 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
# Retirer le tuple. Measure-Map8Sign20 1 (échec attendu), puis :
Measure-Map8Sign20 0 "$benches|FullyQualifiedName~ImmediateLocalDialogueTests"
```

```text
map8-sign20-frames=2E2BEBCA277250E42F670184C81055BB2D18ADEF6C70C532A3A5F8835F24EA39
map8-sign20-trace=2172306B3F02B05ECB32D8B5807AFBF73303C98D7907955677E07A02BBD27016
```

Après retrait et reconstruction, seule l'attente native de 8/20
échoue (`Assert.Empty`) sur les deux F du tick 7 : 331 réussites sur
332. Avec l'attente legacy, les **332 tests ciblés** passent, dont
les bancs 12, 15 et 16 et les 20 exclusions exactes, 8/20 et 358/12
inclus. Aucun port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio et visuel, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement.

## T2.2.141 : seul le F du panneau 20 de la carte 8 devient natif

Seul `8/Entities/20/F:129 @1428 → Shared_S026` rejoint le sélecteur
(`0x1A`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ni de
décodage, et **37 natifs sur 56**. Les **19 exclusions** correspondent
exactement aux tuples et opérandes de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` : seul 8/20 en
sort ; 8/21 et 358/12 restent interprétés.

[`Map8SignQualificationTests`](../Alundra.Tests/Arcs/Map8SignQualificationTests.cs)
rejoue la prise sud hors axe depuis `(870,448,96)` dans un seul build,
natif par défaut et contretémoin interprété via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)` avant
le premier tick. Les traces ordonnées et les **92 états** (0–91)
sont comparés directement, sans variable ni empreinte. Seuls
`F 0x0D @1428` et `F 0xFF @1431` au tick 7 sont masqués après
preuve de leur présence exacte en legacy et de leur absence en
natif. Le F voisin `@1432/@1435` reste absent.

Dans les deux modes : contact H2 exclusif à `Y=439` au septième pas,
latch sous Carré et page `Shared_S026_p0` en `MenuOpen` sans
`MessageBox`. Direction courante initiale `0xFFFFFFFF`, cible `0`,
puis `0` à la prise malgré `0x02` vers le héros. Même fermeture
avec contrôle libre à 89, puis recul à 91 sans latch ni réouverture.

Les dix racines B et le seul C concordent, sans A. `B @710` crée
l'effet de carte du record 0, dont l'état est comparé dès
l'échantillon 1, pas le rendu. `G0x02BC` et `G0x0582` passent de
clair à posé. Les 18 demandes audio dégradées concordent sans preuve
de rendu. Ni passage aux sites `B @665`, `B @1285`, `C @1397`, ni
naissance, écriture de cellule ou transition ; pas de changement
net des flags temporaires ou de portail.

Build solution et **331 tests ciblés**, dont les bancs natifs 12,
15 et 16 inchangés et les 19 exclusions :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio et visuel, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement.

**Prochaine qualification bornée, non exercée :**
`8/Entities/21/F:130 @1432 → Shared_S027` (`0D 1B 00 FF`).
Le record générique est activé à l'arrivée dans l'export, avec F pour
seule racine. Sa position brute selon `EntityRecordMapper` est
`(1020,680,16)` ; aucun des trois sites dynamiques de la carte ne
le cible. Les branches du monde restent à observer sans les forcer.

Proposition : une seule prise sud hors axe depuis `(1014,704,16)`.
Si les volumes de 8/20 et le maximum de `1.625 px` par tick sont
confirmés à froid, sept pas entiers couvrent `Y≥692.625`, au-delà
de l'affleurement estimé `Y=695`. L'empreinte `X=1004..1025`,
`Y=685.625..712` couvre les colonnes 41–42 et rangées 42–44
d'`AlundraCells` : hauteur 1 (Z16), pente brute `0x04` (plate
pour le champ), walkability `0x18`, propriété `0x06` (sable).
La surface diffère de 8/20 : vérifier le masque live, le sol et
les volumes sur tout le balayage, y compris le dernier pas entier,
avant d'appuyer sur Haut. Arrêter au premier contact, obstacle,
verrou ou à la borne vérifiée, au plus tard au septième tick.
Aucun déplacement ni activation de 8/21 n'a été testé.

## T2.2.142 : la prise sud du panneau 21 de la carte 8 s'arrête avant le contact

[`Map8SignQualificationTests`](../Alundra.Tests/Arcs/Map8SignQualificationTests.cs)
adopte la seule pose `(1014,704,16)`. Avant le pad, le panneau en
`(1020,680,16)` est chargé et collidable : décalage `(-10,-6,0)`,
dimensions `20×14×28`, boîte semi-ouverte
`[1010,1030) × [674,688) × [16,44)`. Le héros a le décalage
`(-10,-7,0)` et les dimensions `21×15×32`. L'affleurement est à
`Y=695`, à 9 px de l'arrivée. La sonde est libre à `695` et ne
donne que le panneau au premier flottant inférieur ; ce n'est pas
un contact au pad.

Le balayage entier, dernier pas inclus, est vérifié sous le masque
live `0x10041` : `X=1004..1025`, `Y=691.3125..712` (colonnes
41–42, rangées 43–44). Le sol est plat à Z16 et praticable, avec
walkability `0x18` et propriété `0x06` (sable). Le héros démarre
sans poussée, plateforme ni bottes. L'animation de marche donne
`1.625 px` par tick sur sec mais l'accélération limite le premier
pas à `0.8125`. Ensuite le bit `0x08` de `0x18`, présent dans
les attributs live après le premier pas, divise par deux la
vitesse cible sans bottes. Le maximum dans cette prise est donc
`0.8125 px` par tick, et sept pas entiers couvrent `Y≥698.3125`.
Aucun volume collidable ne croise ce balayage.

Haut avance effectivement de `0.8125 px` à chaque tick, jusqu'à
`(1014,698.3125,16)` à l'échantillon 7. Le septième pas entier,
de `699.125` à `698.3125`, est appliqué sans obstacle ni verrou.
Il manque **3.3125 px** avant l'affleurement. Le banc s'arrête
à la borne, sans autre pose, sans Carré ni mouvement ultérieur.
Direction courante du panneau initialement `0xFFFFFFFF`, cible `0`,
puis `0/0` à 7 contre `0x02` vers le héros : cela ne qualifie pas
la rotation à l'interaction. Aucun latch, F ou menu n'est observé.
`F @1432/@1435 → Shared_S027` est vérifié dans le compagnon,
pas exécuté : page, `MenuOpen` distinct de `MessageBox`, fermeture,
retour du contrôle et recul restent non exercés.

Sur ces sept ticks, dix racines B sont observées
(`@84/@88/@228/@608/@700/@756/@880/@1004/@1096/@1280`), sans A.
`B @608 → @698` ne passe pas par `@665` (record 19),
`B @1280 → @1287` n'atteint pas `@1285` (record 9) et le seul C,
`@1372 → @1373 → @1374 → @1378 → @1388`, n'atteint pas `@1397`
(record 24). Les trois records restent absents et aucune naissance
d'entité n'est observée. `B @710` (tick 0) crée l'effet de carte
du record 0 (effet 0 dans le réservoir à l'échantillon 1) ;
son rendu n'est pas vérifié. `G0x02BC` et `G0x0582` passent de
clair à posé. Pas de changement net des temporaires ou des flags
de portail, ni écriture de cellule ou transition.

Les **14 demandes audio** dégradées ne prouvent aucun rendu :
`BD/BF @88/@91` (`0x00D8`) et `@1004/@1007` (`0x00E9`) au tick 0 ;
au tick 2, `B @756` passe par `BD @803` puis `BF @784` (`0x009A`)
et `B @880` par `BD @927` puis `BF @935` (`0x009B`), des chemins
distincts de 8/20. Les paires `BF @230/@1098` (`0x00D8/0x00E9`)
sont tracées aux ticks 2, 4 et 6. Aucune conclusion au-delà de
la borne.

Build solution et **332 tests ciblés** : même sélection que
T2.2.141, avec le différentiel 8/20, les bancs natifs 12, 15 et
16 et les 19 exclusions dont 8/21 et 358/12.
**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
prise et fermeture du menu, recul, rendus audio et visuel, branches
actives, revisite et sauvegarde. Aucun port livré.

## T2.2.143 : cinq pas de plus atteignent le panneau 21 de la carte 8

Le [banc de sept pas](#t22142--la-prise-sud-du-panneau-21-de-la-carte-8-sarrête-avant-le-contact)
est conservé. La nouvelle prise part du même `(1014,704,16)`, sans
bottes, poussée ou plateforme. Avant Haut, le banc vérifie les
mêmes volumes et tout le balayage jusqu'au **pas entier à
`Y=694.25`** : `X=1004..1025`, `Y=687.25..712` (colonnes 41–42,
rangées 42–44). Sous le masque live `0x10041`, le sol reste
praticable, plat à Z16, walkability `0x18`, propriété `0x06`.
La sonde est libre à `Y=695` et ne donne que le panneau au
premier flottant inférieur et à `Y=694.25` ; aucun autre
volume collidable n'entre dans le balayage. Après les sept mêmes
pas jusqu'à `Y=698.3125`, le terrain et les obstacles sont de
nouveau sondés sur le balayage restant, sans relâcher Haut.

Quatre pas entiers de `0.8125` mènent à `Y=695.0625`. Seul le
cinquième pas supplémentaire peut atteindre la face : le
contrôleur applique `-0.0625` des `-0.8125` demandés. Premier
contact exclusif H2 avec 8/21 à `(1014,695,16)`, échantillon 12,
sans obstacle H1 ni verrou. Aucun autre pas Haut n'est engagé.

Direction initiale `0xFFFFFFFF` (cible `0`), puis `0/0` au
contact contre `0x02` vers le héros. Avant Carré, aucun F ni
latch. Carré pose le latch de 8/21 et exécute exactement
`F 0x0D @1432` puis `0xFF @1435` au tick 12 (échantillon 13).
La page `Shared_S027_p0` s'ouvre en `MenuOpen` sans `MessageBox`
ni rotation. Fermeture à 112, contrôle libre et latch encore
présent. Après un tick neutre, Bas recule le héros à
`(1014,695.8125,16)` à 114, sans contact, latch ni réouverture.
Aucun déplacement n'est imposé après l'arrivée.

Sur la prise prolongée, les dix racines B
`@84/@88/@228/@608/@700/@756/@880/@1004/@1096/@1280` et le seul C
`@1372 → @1373 → @1374 → @1378 → @1388` sont observés, sans A.
`B @608 → @698` et `B @1280 → @1287` laissent `@665` et `@1285`
non atteints, comme le C laisse `@1397` non atteint. Aucune
naissance, notamment des records 19, 9 et 24. `B @710` (tick 0)
crée l'effet du record 0 dans le réservoir dès l'échantillon 1 ;
seul cet état est observé, pas son rendu. `G0x02BC` et `G0x0582`
passent de clair à posé, sans changement net des temporaires
ou des flags de portail, ni écriture de cellule ou transition.

Les **22 demandes audio** dégradées comprennent les 14 du
préfixe, dont `BD/BF @803/@784` et `@927/@935` au tick 2.
En plus, `BF @230/@1098` (`0x00D8/0x00E9`) apparaît aux
ticks 8, 10, 12 et 112. Rien n'est déduit sur le rendu audio.

Build solution et **333 tests ciblés** : même sélection que
T2.2.141, avec les deux bancs de 8/21, le différentiel 8/20, les
bancs 12, 15 et 16 et les 19 exclusions dont 358/12.
**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
lecture et recul, rendus audio et visuel, branches actives,
revisite et sauvegarde. Aucun port livré.

## T2.2.144 : différentiel natif/legacy du panneau 21 de la carte 8

Deux vrais builds reprennent la [même prise sur sable sans bottes](#t22143--cinq-pas-de-plus-atteignent-le-panneau-21-de-la-carte-8)
depuis `(1014,704,16)`. Le second ajoute uniquement
`8/Entities/21/F:130 @1432 → Shared_S027` (`0x1B`, mode 0 sans
rotation). [`Map8SignQualificationTests`](../Alundra.Tests/Arcs/Map8SignQualificationTests.cs)
exige exactement `F 0x0D @1432` puis `F 0xFF @1435` au tick 12
en legacy et **aucune** instruction F en natif avant de masquer
ces deux seules instructions. Chaque échantillon vérifie aussi
que seul 8/21 peut être contact, latch ou cible d'interaction,
qu'aucun autre acteur n'a F pour dernier programme et qu'il n'y
a qu'une ouverture. Le F voisin `@1428/@1431`, désormais natif,
ne participe pas à cette prise.

Les **115 états** (0–114) et les **401 instructions ordonnées**
restantes concordent. Même contact H2 exclusif au douzième pas à
`Y=695`, direction `0` contre `0x02` vers le héros et latch
sous Carré. Même page `Shared_S027_p0`, en `MenuOpen` sans
`MessageBox`, même fermeture avec contrôle libre à 112 et même
recul à `Y=695.8125` avec latch libéré à 114.

Les dix racines B, le seul C et l'absence de A concordent.
`B @710` crée l'effet du record 0 dans le réservoir dès
l'échantillon 1 ; c'est l'état de l'effet qui est mesuré, pas
son rendu. `G0x02BC` et `G0x0582` passent de clair à posé et
les 22 demandes audio restent dégradées, sans mesure du rendu.
Ni `B @665`, ni `B @1285`, ni `C @1397` ne sont atteints ; aucune
naissance, écriture de cellule ou transition. Pas de changement
net des flags temporaires ou de portail.

### Rejouer le différentiel

Cette procédure historique s'applique à `318df12f`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.145](#t22145--seul-le-f-du-panneau-21-de-la-carte-8-devient-natif).

`$export` désigne l'export local en lecture seule. La variable ne
règle que l'attente de trace de la prise prolongée de 8/21 ; le
témoin à sept pas et les bancs natifs 8/20, 12, 15 et 16 n'en
dépendent pas. Les exclusions se testent sans le tuple temporaire.

```powershell
$benches = 'FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests'
function Measure-Map8Sign21([int]$expectNative, [string]$filter = $benches) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly | Out-Host
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $run = dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP8_SIGN21_EXPECT_NATIVE=$expectNative" --filter $filter `
        --logger 'console;verbosity=detailed'
    if ($LASTEXITCODE) { $run | Out-Host; throw 'Rejeu des panneaux échoué' }
    $run | ForEach-Object {
        if ($_ -cmatch '^\s*(map8-sign21-(?:trace|frames)=[0-9A-F]{64})\s*$') { $Matches[1] }
    } | Sort-Object
}
$legacy = @(Measure-Map8Sign21 0)
# Ajouter (8, 21, 130) => (0x1b, ImmediateMenuMode, FaceHero: false)
# au sélecteur d'EventProgramRunner.ImmediateLocalDialogues.cs.
$native = @(Measure-Map8Sign21 1)
if ($legacy.Count -ne 2 -or $native.Count -ne 2 -or ($legacy -join "`n") -cne ($native -join "`n")) {
    throw 'Empreintes différentes ou manquantes'
}
# Retirer le tuple. Measure-Map8Sign21 1 "$benches|FullyQualifiedName~ImmediateLocalDialogueTests"
# doit échouer sur la seule garde native. Puis :
Measure-Map8Sign21 0 "$benches|FullyQualifiedName~ImmediateLocalDialogueTests"
```

```text
map8-sign21-frames=45233441AF87F4CBCADAF6AC98F61FA4F60E6C11BACD3FDE318FC83C47484242
map8-sign21-trace=6B2279E548A6091959CE104449CCBC4859DE52529F118A2FFDDE7DCCE71376E6
```

Après retrait et reconstruction, seule l'attente native de 8/21
échoue (`Assert.Empty`) sur les deux F du tick 12 : 332 réussites
sur 333. Avec l'attente legacy, les **333 tests ciblés** passent,
dont le témoin à sept pas, les bancs natifs et les 19 exclusions
exactes, 8/21 et 358/12 inclus. Aucun port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio et visuel, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement.

## T2.2.145 : seul le F du panneau 21 de la carte 8 devient natif

Seul `8/Entities/21/F:130 @1432 → Shared_S027` rejoint le sélecteur
(`0x1B`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ni
de décodage, et **38 natifs sur 56**. Les **18 exclusions**
correspondent exactement aux tuples et opérandes de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` : seul 8/21
en sort ; 358/12 reste interprété.

[`Map8SignQualificationTests`](../Alundra.Tests/Arcs/Map8SignQualificationTests.cs)
rejoue la prise prolongée sur sable depuis `(1014,704,16)` sans
bottes, dans le même build : natif par défaut et contretémoin
interprété via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Les traces ordonnées et les **115 états**
(0–114) sont comparés directement, sans variable ni empreinte.
Seuls `F 0x0D @1432` et `F 0xFF @1435` au tick 12 sont masqués
après preuve de leur présence exacte en legacy et de leur absence
en natif. Aucun autre F ne participe à la prise. Le témoin à sept
pas et le différentiel 8/20 restent indépendants.

Dans les deux modes : même contact exclusif H2 au douzième pas à
`Y=695`, direction `0` contre `0x02` vers le héros et latch sous
Carré. `Shared_S027_p0` s'ouvre en `MenuOpen` sans `MessageBox`.
Le contrôle revient à 112 et le recul à `Y=695.8125` libère le
latch à 114, sans réouverture.

Les dix racines B et le seul C concordent, sans A. `B @710` crée
l'effet du record 0 dans le réservoir dès l'échantillon 1 ; son
état est comparé, pas son rendu. `G0x02BC` et `G0x0582` passent
de clair à posé et les 22 demandes audio restent dégradées.
Ni `B @665`, ni `B @1285`, ni `C @1397` ne sont atteints ;
aucune naissance, écriture de cellule ou transition. Pas de
changement net des flags temporaires ou de portail.

Build solution et **332 tests ciblés** :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendu audio et visuel, branches actives avec leurs prérequis, revisite,
sauvegarde et rechargement.

**Prochaine qualification bornée, non exercée :**
`7/Entities/7/F:132 @1796 → Shared_S023` (`0D 17 00 FF`).
Le panneau générique en `(132,120,48)` est marqué actif au
chargement et n'a que F pour racine. Les sites `B @1411/@1483`
visent le record 31 et `C @1753` vise le record 26, pas le
panneau. Le record 25 en `(108,152,48)` est marqué actif au
chargement, sans racine déclarée ; son volume runtime reste à contrôler
avec ceux des autres acteurs.

Pour une seule prise sud hors axe depuis `(138,144,48)`, confirmer
les volumes et la vitesse à froid. Si `1.625 px` par tick et les
volumes du banc 8 sont confirmés, sept pas entiers couvrent
`Y≥132.625`, au-delà de l'affleurement estimé `Y=135`. L'empreinte
`X=128..149`, `Y=125.625..152` couvre les colonnes 5–6 et rangées
7–9 d'`AlundraCells` : hauteur 3 (Z48), pente brute `0x04`
(plate pour le champ), walkability et propriété de sol nulles.
Vérifier le champ live et tout le dernier pas avant le pad ;
arrêter au premier contact, obstacle, verrou ou à la borne,
au plus tard au septième pas. Ce relevé ne prouve ni l'accès
runtime ni l'absence de branches actives. Aucun rejeu ni port
de 7/7.

## T2.2.146 : la prise sud du panneau 7 de la carte 7 atteint le contact

[`Map7SignQualificationTests`](../Alundra.Tests/Arcs/Map7SignQualificationTests.cs)
adopte la seule pose `(138,144,48)`. Avant le pad, le panneau en
`(132,120,48)` est chargé et collidable : décalage `(-10,-6,0)`,
dimensions `20×14×28`, boîte semi-ouverte
`[122,142) × [114,128) × [48,76)`. Le héros a le décalage
`(-10,-7,0)` et les dimensions `21×15×32` ; sa fixture a le
centre décalé de `(0.5,0.5,16)`. L'affleurement est à `Y=135`,
à 9 px de l'arrivée. La sonde est libre à `135` et ne donne que
le panneau au premier flottant inférieur ainsi qu'à `Y=132.625`.
Le record 25 est chargé en `(108,152,48)` mais ne figure pas
parmi les collidables ; aucun autre volume ne croise le balayage.

La vitesse maximale calculée sur l'animation et le vecteur Haut
est `1.625 px` par tick, sans plateforme ni poussée. Sept pas
entiers donnent la borne conservatrice `Y=132.625`. Avant le
premier appui, le banc vérifie toute l'empreinte
`X=128..149`, `Y=125.625..152` (colonnes 5–6, rangées 7–9).
Le sol est plat à Z48 et praticable sous le masque live
`0x10041` (hauteur de pas 3), avec walkability et propriété
de sol nulles.

Le premier pas avance de `0.8125 px`, puis cinq pas de
`1.625 px` mènent à `Y=135.0625`. Le septième pas entier
pourrait mener à `Y=133.4375`, dans le balayage validé ; le
contrôleur n'applique que `-0.0625` des `-1.625` demandés.
Premier contact exclusif H2 à `(138,135,48)`, sans obstacle
H1 ni verrou. Aucune autre pose ni injection après l'arrivée.

Au chargement, la direction courante du panneau est la sentinelle
`0xFFFFFFFF`, la cible est `0`. Au contact puis pendant la lecture,
les deux valent `0`, contre `0x1E` vers le héros. Avant Carré,
aucun F ni latch. Carré pose le latch de 7/7 et ouvre
`Shared_S023_p0` avec `F 0x0D @1796` puis `0xFF @1799` au
tick 7 (échantillon 8) : `MenuOpen` sans `MessageBox`. Le F
voisin `@1800/@1803` reste absent. Le menu ferme à 89 avec
contrôle rendu et latch encore présent. Après un tick neutre,
Bas recule le héros à `(138,135.8125,48)` à 91 et libère le
latch sans réouverture.

Le banc observe le A du record 11 (`@92 → @97 → @102`), dix
racines B (`@112/@300/@340/@604/@636/@820/@912/@1016/@1228/@1268`)
et les C des records 6 (`@1712 → @1719`) et 15
(`@1728/@1729/@1730/@1734/@1744`). Les sites `B @1411/@1483`
vers le record 31 et `C @1753` vers le record 26 ne sont pas
atteints. Ces records restent absents et aucune naissance
d'entité n'est observée.

Quatre effets de carte sont observés dans le réservoir dès
l'échantillon 1 : records 0, 1, 2 et 6, effets 0, 0, 1 et 3.
Ce sont des records de zone au chargement ; aucune instruction
de création d'effet n'est tracée et leur rendu n'est pas mesuré.
Les `0x55` de `B @604` et `A @97` au tick 0 modifient hors
du balayage les cellules `(6,47)` et `(35,45)` : les couples
walkability/propriété passent respectivement de `(0x04,0x80)`
et `(0,0x80)` à `(0,0)`. Les seuls changements nets de banques
sont `G0x0583` et `T0x85E7`, passés de clair à posé, avec des
écritures tracées à `B @871` et `B @973`. Pas de changement
net des flags de portail ni de transition.

Les **13 demandes audio** dégradées ne prouvent aucun rendu :
`BD/BF @820/@823` (`0x00E9`) et `@912/@915` (`0x0093`) au
tick 0, puis `BF @638/@1018/@1038` au tick 2, `@638/@658`
au tick 4, `@1045` au tick 5, `@665` au tick 7, `@1052`
au tick 88 et `@672` au tick 90. Aucune branche active forcée.

Build solution et **333 tests ciblés** : ajouter
`FullyQualifiedName~Map7SignQualificationTests` à la sélection
de T2.2.145. Les bancs natifs 8/20, 8/21 et 12, 15, 16, et les
18 exclusions, dont 7/7 et 358/12, restent inchangés.
**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
lecture et recul, rendus audio et visuel, branches actives,
revisite et sauvegarde. Aucun port livré.

## T2.2.147 : différentiel natif/legacy du panneau 7 de la carte 7

Deux builds de la même prise sud de T2.2.146 depuis `(138,144,48)` :
sélecteur de `2015fa9d` intact, puis ajout temporaire du seul
`7/Entities/7/F:132 @1796 → Shared_S023` (`0x17`, mode 0, sans rotation).
La variable d'attente du test ne change pas le dispatch. Le build legacy
trace exactement `F 0x0D @1796` (`Implemented`) et `F 0xFF @1799`
(`End`) au tick 7, tous deux de racine `1796`. Le build natif ne trace
aucun F. Avant le masque, le banc vérifie l'intégralité des F :
le voisin `@1800/@1803` est absent. À chaque tick, contact, cible de
latch et collision active ne peuvent concerner que 7/7 ; aucun autre
acteur n'est en F et le compteur d'ouvertures ne bouge qu'au Carré sur
7/7. Aucun autre F natif ne participe.

Après retrait de cette seule paire, les **568 instructions ordonnées**
et les **92 états** (échantillons 0 à 91) donnent les mêmes empreintes
SHA-256 dans les deux builds. Les états incluent les acteurs et le
mouvement, le latch, la page et les verrous, les banques de flags, les
portails, les mutations et valeurs des deux cellules, les naissances,
le réservoir d'effets et l'état de transition.

| Éléments comparés | SHA-256 |
|---|---|
| 92 états | `5C1C54705C43C7C1FEA5E098D004418770823D32429ACD36E7164FBFBA08DA31` |
| 568 instructions après le seul masque F | `317E3788A1C0D865172E181BF31B358FF17484030C231275DA19FC142B2541B7` |

Dans les deux builds : sept pas jusqu'au contact exclusif `Y=135`,
latch puis `Shared_S023_p0` avec `MenuOpen` sans `MessageBox`, direction
du panneau `0` contre `0x1E` vers le héros, fermeture à 89 et recul à 91
avec latch libéré. Un A, dix B, deux C, quatre effets de chargement, deux
cellules modifiées, `G0x0583/T0x85E7` et 13 demandes audio dégradées
concordent. Pas de naissance, de transition ni de nouveau F.

### Rejouer le différentiel

Cette procédure historique s'applique à `056fa7fe`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.148](#t22148--seul-le-f-du-panneau-7-de-la-carte-7-devient-natif).

Sur `056fa7fe`, avec l'export autorisé en lecture seule, lancer d'abord
`Replay-Map7 0 $arcs`. Ajouter uniquement
`(7, 7, 132) => (0x17, ImmediateMenuMode, FaceHero: false),`
au sélecteur partagé de `EventProgramRunner.ImmediateLocalDialogues.cs`,
puis lancer `Replay-Map7 1 $arcs` et comparer les deux empreintes.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$arcs = 'FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests'
$full = "$arcs|FullyQualifiedName~ImmediateLocalDialogueTests"
function Replay-Map7($expected, $filter) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --filter $filter `
        -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP7_SIGN7_EXPECT_NATIVE=$expected" `
        --logger 'console;verbosity=detailed'
}
```

Retirer cette seule ligne et vérifier `git diff --exit-code 2015fa9d --
Alundra`. `Replay-Map7 1 $full` reconstruit alors le build restauré :
**332 réussites et un seul échec**, la garde `Assert.Empty` native de
7/7, sur la paire exacte du tick 7. `Replay-Map7 0 $full` repasse les
**333 tests ciblés**, dont les bancs natifs 8/20, 8/21, 12, 15 et 16 et
les 18 exclusions exactes, 7/7 et 358/12 inclus. Aucun changement de
production, crochet de dispatch ou port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.148 : seul le F du panneau 7 de la carte 7 devient natif

Seul `7/Entities/7/F:132 @1796 → Shared_S023` rejoint le sélecteur
(`0x17`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **39 natifs sur 56**. Les **17 exclusions** correspondent
exactement aux tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 7/7 en sort ; 7/8 et 358/12 restent interprétés.

[`Map7SignQualificationTests`](../Alundra.Tests/Arcs/Map7SignQualificationTests.cs)
rejoue la même prise sud depuis `(138,144,48)` dans un seul build :
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le banc compare directement les **92 états**
(0–91) et les **568 instructions ordonnées**, sans variable ni empreinte.
Il vérifie d'abord que le seul F du legacy est `0x0D @1796` et
`0xFF @1799` au tick 7 et que la trace native ne contient aucun F.
Seule cette paire legacy est masquée ; les gardes de collision, latch,
acteur actif et ouverture excluent toute autre interaction F.

Dans les deux modes : sept pas jusqu'au contact exclusif à `Y=135`,
latch puis `Shared_S023_p0` avec `MenuOpen` sans `MessageBox`, direction
`0` contre `0x1E` vers le héros, contrôle rendu à 89 et recul à 91
avec latch libéré. Un A, dix B, deux C, quatre effets au chargement,
deux cellules modifiées, `G0x0583/T0x85E7` et 13 demandes audio
dégradées concordent, sans naissance ni transition.

Build solution et **332 tests ciblés**, dont les bancs 8/20 et 8/21,
le témoin sable à sept pas et les bancs 12, 15 et 16 :

```powershell
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q --no-restore -clp:ErrorsOnly
if ($LASTEXITCODE) { throw 'Compilation échouée' }
dotnet test .\Alundra.Tests --no-build -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
    --filter 'FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
```

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite, sauvegarde et
rechargement.

**Seul candidat suivant, borné statiquement et non rejoué :**
`7/Entities/8/F:133 @1800 → Shared_S024` (`0D 18 00 FF`).
Le record est activé au chargement, de même préfabriqué que 7/7, avec
F pour seule racine. Ses coordonnées issues du record sont
`(660,312,80)` avant ajustement runtime. Aucun des trois sites de
naissance recensés sur la carte ne cible le record 8.

Depuis `(666,327.5,80)`, les volumes de 7/7 reportés à cette pose
donnent un affleurement à `Y=327`. Avec une vitesse max de `1.625 px`
par tick, deux pas entiers couvriraient jusqu'à `Y=324.25`. L'empreinte
`X=656..677`, `Y=317.25..335.5` reste dans les colonnes 27–28, rangées
19–20 : hauteur 5 (Z80), pente brute `0x04`, walkability nulle,
propriété de sol `0x10`. La rangée 21 descend à Z48 sous cette empreinte.
Confirmer à froid les volumes, le champ et le masque live, la vitesse
et l'absence de verrou ; arrêter au premier contact, obstacle, verrou
ou après deux ticks Haut. Aucun accès, contact ni branche n'est
établi par ce relevé ; ni rejeu ni port de 7/8.

## T2.2.149 : la prise sud du panneau 8 de la carte 7 atteint le contact

[`Map7SignQualificationTests`](../Alundra.Tests/Arcs/Map7SignQualificationTests.cs)
rejoue uniquement `(666,327.5,80)` dans la borne de deux ticks Haut.
Avant le pad, le panneau est chargé et collidable en `(660,312,80)` :
sa boîte semi-ouverte est `[650,670) × [306,320) × [80,108)`.
Le héros a le décalage `(-10,-7,0)`, les dimensions `21×15×32` et
une fixture centrée avec décalage `(0.5,0.5,16)`. L'affleurement
théorique est à `Y=327`, soit 0.5 px à parcourir. La sonde est libre
au départ et à `Y=327` ; juste en dessous et à `Y=324.25`, elle ne
donne que 7/8. Aucun autre collidable n'intersecte le balayage.

La limite calculée avant le premier appui est `1.625 px` par tick,
sans poussée ni plateforme. Deux pas entiers couvriraient jusqu'à
`Y=324.25` ; toute l'empreinte `X=656..677`, `Y=317.25..335.5`
(colonnes 27–28, rangées 19–20) est praticable sous le masque live
`0x10041`, avec hauteur de pas 3, terrain plat à Z80, walkability
nulle et propriété `0x10`. Elle ne touche pas la rangée 21.

**Premier arrêt : contact exclusif H2 dès l'échantillon 1 à
`(666,327,80)`**, sans obstacle H1 ni verrou. Le rapport H2
indique `-0.8125` dans `RequestedH2Amount` et `0` dans `ActualH2Amount` ; les positions du héros
mesurent séparément un déplacement net de `-0.5 px` jusqu'au
contact. Le second tick Haut n'est pas joué. Aucun repositionnement
ni injection après l'arrivée.

Le panneau passe de la sentinelle `0xFFFFFFFF` à `0` au contact ;
la cible est `0`, alors que la direction vers le héros serait `0x1E`.
Carré pose le latch 7/8 et ouvre `Shared_S024_p0` (`MenuOpen`,
sans `MessageBox`) par la seule paire F legacy `0x0D @1800`,
`0xFF @1803` au tick 1 (échantillon 2), sans rotation ni autre F.
Fermeture et contrôle rendu à 166, latch encore présent. Après
un tick neutre, Bas recule le héros à `(666,327.8125,80)` à 168
et libère le latch sans réouverture.

Le A du record 11 (`@92 → @97 → @102`), les dix racines B
(`@112/@300/@340/@604/@636/@820/@912/@1016/@1228/@1268`) et les
deux C (`@1712` du record 6 et `@1728` du record 15) sont observés.
`B @912` passe par `@980` puis `@983`, pas par `@973` ;
`B @1016` prend `@1028/@1033/@1035`, pas `@1038` ; `B @636`
n'atteint pas `@665`. Les sites `B @1411/@1483` et `C @1753`
ne sont pas exercés ; les records 31 et 26 restent absents.
Ni naissance ni transition.

Au chargement, les effets `(record, effet)` `(0,0)`, `(1,0)`,
`(2,1)`, `(6,3)` entrent dans le réservoir à l'échantillon 1,
sans opcode de création d'effet tracé. Au tick 0, `0x55` de
`B @604` et `A @97` met à zéro les couples walkability/propriété
des cellules `(6,47)` et `(35,45)`, initialement `(0x04,0x80)`
et `(0,0x80)`. Seuls `G0x0583` et `T0x85E6` passent de clair
à posé (`B @871` et `B @983`) ; aucun changement net de portail.

Les **neuf demandes audio dégradées** sont `BD/BF @820/@823`
(`0x00E9`) et `@912/@915` (`0x0093`) au tick 0, puis
`BF @638/@1018` au tick 165 et `@638/@658/@1018` au tick 167.
Ni sortie audio ni rendu d'effet n'est vérifié. Aucun prérequis
de branche active n'a été forcé.

Build solution et **333 tests ciblés** avec la sélection de
T2.2.148, dont le différentiel permanent 7/7, les bancs 8/12/15/16
et les 17 exclusions exactes, 7/8 et 358/12 inclus. Aucun port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.150 : différentiel natif/legacy du panneau 8 de la carte 7

Deux builds de la même prise sud de T2.2.149 depuis `(666,327.5,80)` :
sélecteur de `28530109` intact, puis ajout temporaire du seul
`7/Entities/8/F:133 @1800 → Shared_S024` (`0x18`, mode 0 sans rotation).
La variable d'attente ne change pas le dispatch. Le build legacy
trace exactement `F 0x0D @1800` (`Implemented`) et `F 0xFF @1803`
(`End`) au tick 1, tous deux de racine `1800`. Le build natif ne trace
aucun F. Avant le masque, le banc vérifie l'intégralité des F.
À chaque échantillon de tick, contact, latch et collision active ne
peuvent concerner que 7/8, aucun autre acteur n'est en F et le compteur
d'ouvertures ne bouge qu'au Carré sur 7/8. Aucun autre F natif ne participe.

Après retrait de cette seule paire, les **213 instructions ordonnées**
et les **169 états** (échantillons 0 à 168) donnent les mêmes
empreintes SHA-256. Les états incluent les acteurs et le mouvement,
le latch, la page et les verrous, les banques de flags, les portails,
les mutations et valeurs des deux cellules, les naissances, le
réservoir d'effets et l'état de transition.

| Éléments comparés | SHA-256 |
|---|---|
| 169 états | `DB64D532E159FA788C9D8F05491C42BED118101D7F71D8EB4E4C22D89EF3FE85` |
| 213 instructions après le seul masque F | `444E50B72E5FE09C3DF5086275512110908D423D41B4A4EAE98AA802AE0A1497` |

Dans les deux builds : un seul tick Haut jusqu'au contact exclusif
à `Y=327`, latch puis `Shared_S024_p0` avec `MenuOpen` sans
`MessageBox`, direction `0` contre `0x1E` vers le héros, fermeture à
166 et recul à 168 avec latch libéré. Un A, dix B, deux C, quatre
effets de chargement, deux cellules modifiées, `G0x0583/T0x85E6`
et neuf demandes audio dégradées concordent. Pas de naissance, de
transition ni d'autre F.

### Rejouer le différentiel de 7/8

Cette procédure historique s'applique à `c656a07f`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.151](#t22151--seul-le-f-du-panneau-8-de-la-carte-7-devient-natif).

Sur `c656a07f`, avec l'export autorisé en lecture seule, lancer d'abord
`Replay-Map7Sign8 0 $arcs`. Ajouter uniquement
`(7, 8, 133) => (0x18, ImmediateMenuMode, FaceHero: false),`
au sélecteur partagé de `EventProgramRunner.ImmediateLocalDialogues.cs`,
puis lancer `Replay-Map7Sign8 1 $arcs` et comparer les deux empreintes.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$arcs = 'FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests'
$full = "$arcs|FullyQualifiedName~ImmediateLocalDialogueTests"
function Replay-Map7Sign8($expected, $filter) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --filter $filter `
        -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP7_SIGN8_EXPECT_NATIVE=$expected" `
        --logger 'console;verbosity=detailed'
}
```

Retirer cette seule ligne et vérifier `git diff --exit-code 28530109 -- Alundra`.
`Replay-Map7Sign8 1 $full` reconstruit alors le build restauré :
**332 réussites et un seul échec**, la garde `Assert.Empty` native
de 7/8, sur la paire exacte du tick 1. `Replay-Map7Sign8 0 $full`
repasse les **333 tests ciblés**, dont le différentiel permanent 7/7,
les bancs 8/12/15/16 et les 17 exclusions exactes, 7/8 et 358/12 inclus.
Aucun changement de production, crochet de dispatch ou port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.151 : seul le F du panneau 8 de la carte 7 devient natif

Seul `7/Entities/8/F:133 @1800 → Shared_S024` rejoint le sélecteur
(`0x18`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **40 natifs sur 56**. Les **16 exclusions** correspondent
exactement aux tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 7/8 en sort ; 358/12 reste interprété.

[`Map7SignQualificationTests`](../Alundra.Tests/Arcs/Map7SignQualificationTests.cs)
rejoue la même prise sud depuis `(666,327.5,80)` dans un seul build :
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le banc compare directement les **169 états**
(0–168) et les **213 instructions ordonnées**, sans variable ni empreinte.
Il vérifie d'abord que le seul F du legacy est `0x0D @1800` et
`0xFF @1803` au tick 1, et que la trace native ne contient aucun F.
Seule cette paire legacy est masquée ; les gardes de collision, latch,
acteur actif et ouverture excluent toute autre interaction F.

Dans les deux modes : un seul tick Haut jusqu'au contact exclusif
à `Y=327`, latch puis `Shared_S024_p0` avec `MenuOpen` sans
`MessageBox`, direction `0` contre `0x1E` vers le héros, contrôle rendu
à 166 et recul à 168 avec latch libéré. Un A, dix B, deux C, quatre
effets de chargement, deux cellules modifiées, `G0x0583/T0x85E6`
et neuf demandes audio dégradées concordent, sans naissance ni transition.

Build solution et **332 tests ciblés** avec la sélection de T2.2.148,
dont le différentiel permanent 7/7, les bancs 8/12/15/16 et les 16
exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite, sauvegarde et
rechargement.

**Seul candidat suivant, borné statiquement et non rejoué :**
`6/Entities/34/F:133 @2424 → Shared_S021` (`0D 15 00 FF`).
Le record est activé au chargement, de même préfabriqué que 7/8,
avec F pour seule racine. Ses coordonnées issues du record sont
`(156,824,32)` avant ajustement runtime. Aucun des 30 sites de
naissance recensés sur la carte ne cible le record 34 ; cela
n'exclut ni les autres naissances ni un verrou au chargement.

Depuis `(150,848,32)`, les volumes de 7/8 reportés à cette pose
donnent un affleurement à `Y=839`. Si la vitesse max de `1.625 px`
par tick se confirme, sept pas entiers couvriraient jusqu'à
`Y=836.625`. L'empreinte `X=140..161`, `Y=829.625..856` reste
dans les colonnes 5–6, rangées 51–53 : hauteur 2 (Z32), pente
brute `0x04`, walkability et propriété de sol nulles. Avant le
pad, vérifier les volumes à froid, le champ et le masque live,
la vitesse et tout le dernier pas. Arrêter au premier contact,
obstacle, verrou ou après sept ticks Haut. Aucun accès, contact
ni branche n'est établi par ce relevé ; ni rejeu ni port de 6/34.

## T2.2.152 : la prise sud du panneau 34 de la carte 6 atteint le contact

[`Map6SignQualificationTests`](../Alundra.Tests/Arcs/Map6SignQualificationTests.cs)
rejoue uniquement `(150,848,32)` dans la borne de sept ticks Haut.
Avant le pad, le panneau est chargé et collidable en `(156,824,32)` :
boîte semi-ouverte `[146,166) × [818,832) × [32,60)`. Le héros a
le décalage `(-10,-7,0)`, les dimensions `21×15×32` et la fixture
centrée avec décalage `(0.5,0.5,16)`. L'affleurement est à `Y=839`,
9 px au nord. La sonde est libre au départ et à `Y=839` ;
juste en dessous et à `Y=836.625`, elle ne donne que 6/34.

La limite calculée avant le premier appui est `1.625 px` par tick,
sans poussée ni plateforme. Sept pas entiers couvriraient jusqu'à
`Y=836.625`. L'empreinte complète `X=140..161`, `Y=829.625..856`
(colonnes 5–6, rangées 51–53) est praticable sous le masque live
`0x10041`, avec hauteur de pas 3, terrain plat à Z32, walkability
et propriété de sol nulles. Aucun autre collidable n'intersecte
le balayage. Le champ et les volumes du balayage restant sont
revérifiés avant chaque pas suivant.

Au chargement, avant le pad, le héros et quinze records sont présents,
sans latch, menu ni verrou. Au tick 0, `0x2D` de `B:146 @1497`
active le record 31, absent initialement et observé dès
l'échantillon 1 à `(840,376,272)`, loin du balayage. Aucun verrou
ne s'installe au premier tick et aucune autre naissance n'est
observée. Les 29 autres sites de naissance recensés ne sont pas
atteints, dont `C @2349` vers le record 36, qui reste absent.

Le premier pas avance de `0.8125 px`, puis cinq pas de `1.625 px`
mènent à `Y=839.0625`. Au septième, H2 demande `-1.625` et applique
`-0.0625` : **premier contact exclusif à `(150,839,32)`**, sans
obstacle H1 ni verrou. Aucun repositionnement ni injection après
l'arrivée. La direction du panneau passe de `0xFFFFFFFF` à `0`,
avec cible `0`, contre `0x02` vers le héros.

Carré pose le latch 6/34 et ouvre `Shared_S021_p0` (`MenuOpen`
sans `MessageBox`) par la seule paire F legacy `0x0D @2424`,
`0xFF @2427` au tick 7 (échantillon 8), sans rotation. À 79 le
menu ferme et rend le contrôle avec le latch encore présent.
Après un tick neutre, Bas recule le héros à `(150,839.8125,32)`
à 81 et libère le latch sans réouverture.

Aucun A n'est tracé. Dix-huit racines B sont exécutées
(`@168/@172/@252/@280/@320/@360/@420/@436/@440/@532/@624/@688/@828/@832/@1212/@1216/@1308/@1492`).
Trois racines C sont observées : `@2092 → @2096` (racine
partagée par les records 19 et 20), `@2324/@2325/@2326/@2330/@2340`
(record 33, sans la branche `@2349`), et `@2300 → @2308`
(record 31 né au tick 0). Le réservoir d'effets reste vide ; aucune
mutation de cellule ni transition n'est observée.

Les seuls changements nets sont `G0x0128`, `G0x02BE` et `G0x0583`,
passés de clair à posé, avec des écritures à `B @436`, `@764`
et `@1267`. Aucun changement net des flags temporaires ou de
portail. Les **treize demandes audio dégradées** sont `BD/BF`
`@688/@691` (`0x00D8`) et `@1216/@1219` (`0x00E9`) au tick 0,
puis `BF @834/@890/@953/@1310/@1330` au tick 2, `@1337` au tick 5,
`@960` au tick 6, `@1344` au tick 78 et `@967` au tick 80.
Ni sortie audio ni rendu visuel n'est vérifié ; aucun prérequis
de branche active n'a été forcé.

Build solution et **333 tests ciblés** : ajouter
`FullyQualifiedName~Map6SignQualificationTests` à la sélection
de T2.2.148. Les différentiels 7/7 et 7/8, les bancs 8/12/15/16
et les 16 exclusions exactes, 6/34 et 358/12 inclus, restent inchangés.
Aucun port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.153 : différentiel natif/legacy du panneau 34 de la carte 6

Deux builds de la même prise sud de T2.2.152 depuis `(150,848,32)` :
sélecteur de `380a95c1` intact, puis ajout temporaire du seul
`6/Entities/34/F:133 @2424 → Shared_S021` (`0x15`, mode 0 sans rotation).
La variable d'attente ne change pas le dispatch. Le build legacy
trace exactement `F 0x0D @2424` (`Implemented`) et `F 0xFF @2427`
(`End`) au tick 7, tous deux de racine `2424`. Le build natif ne trace
aucun F. Avant le masque, le banc vérifie l'intégralité des F.
À chaque échantillon de tick, contact, latch et collision active ne
peuvent concerner que 6/34, aucun autre acteur n'est en F et le compteur
d'ouvertures ne bouge qu'au Carré sur 6/34. Aucun autre F natif ne participe.

Après retrait de cette seule paire, les **477 instructions ordonnées**
et les **82 états** (échantillons 0 à 81) donnent les mêmes
empreintes SHA-256. Les états incluent les acteurs et le mouvement,
le latch, la page et les verrous, les banques de flags, les portails,
les mutations de cellule, le réservoir d'effets, les naissances avec
leurs positions et l'état de transition.

| Éléments comparés | SHA-256 |
|---|---|
| 82 états | `9DB10B48ECF96A9759730C9533F350B3505AF877541FAA32D6E1E2EC77065B5C` |
| 477 instructions après le seul masque F | `A959EACF8F5060DDA2497122141DA1D5BF180E7490DE4C293C38B1F6E4D067DE` |

Dans les deux builds : le record 31 naît à l'échantillon 1 en
`(840,376,272)` après `B @1497` au tick 0, sans verrou. Sept pas
mènent au contact exclusif à `Y=839`, puis Carré pose le latch
et ouvre `Shared_S021_p0` avec `MenuOpen` sans `MessageBox`.
La direction reste `0` contre `0x02` vers le héros ; le menu
ferme à 79 et le recul libère le latch à 81. Aucun A, dix-huit B,
trois C, `G0x0128/G0x02BE/G0x0583` et treize demandes audio
dégradées concordent, sans autre naissance, effet, écriture de
cellule ni transition.

### Rejouer le différentiel de 6/34

Cette procédure historique s'applique à `e99ebe61`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.154](#t22154--seul-le-f-du-panneau-34-de-la-carte-6-devient-natif).

Sur `e99ebe61`, avec l'export autorisé en lecture seule, lancer d'abord
`Replay-Map6Sign34 0 $arcs`. Ajouter uniquement
`(6, 34, 133) => (0x15, ImmediateMenuMode, FaceHero: false),`
au sélecteur partagé de `EventProgramRunner.ImmediateLocalDialogues.cs`,
puis lancer `Replay-Map6Sign34 1 $arcs` et comparer les deux empreintes.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$arcs = 'FullyQualifiedName~Map6SignQualificationTests|FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests'
$full = "$arcs|FullyQualifiedName~ImmediateLocalDialogueTests"
function Replay-Map6Sign34($expected, $filter) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --filter $filter `
        -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP6_SIGN34_EXPECT_NATIVE=$expected" `
        --logger 'console;verbosity=detailed'
}
```

Retirer cette seule ligne et vérifier `git diff --exit-code 380a95c1 -- Alundra`.
`Replay-Map6Sign34 1 $full` reconstruit alors le build restauré :
**332 réussites et un seul échec**, la garde `Assert.Empty` native
de 6/34, sur la paire exacte du tick 7. `Replay-Map6Sign34 0 $full`
repasse les **333 tests ciblés**, dont les différentiels 7/7 et 7/8,
les bancs 8/12/15/16 et les 16 exclusions exactes, 6/34 et 358/12 inclus.
Aucun changement de production, crochet de dispatch ou port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.154 : seul le F du panneau 34 de la carte 6 devient natif

Seul `6/Entities/34/F:133 @2424 → Shared_S021` rejoint le sélecteur
(`0x15`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **41 natifs sur 56**. Les **15 exclusions** correspondent
exactement aux tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 6/34 en sort ; 6/35 et 358/12 restent interprétés.

[`Map6SignQualificationTests`](../Alundra.Tests/Arcs/Map6SignQualificationTests.cs)
rejoue la même prise sud depuis `(150,848,32)` dans un seul build :
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le banc compare directement les **82 états**
(0–81) et les **477 instructions ordonnées**, sans variable ni empreinte.
Il vérifie d'abord que le seul F du legacy est `0x0D @2424` et
`0xFF @2427` au tick 7 et que la trace native ne contient aucun F.
Seule cette paire legacy est masquée ; les gardes de collision, latch,
acteur actif et ouverture excluent toute autre interaction F.

Dans les deux modes, le record 31 naît à l'échantillon 1 en
`(840,376,272)` après `B @1497` au tick 0, sans verrou. Sept pas
mènent au contact exclusif à `Y=839`, puis Carré pose le latch
et ouvre `Shared_S021_p0` avec `MenuOpen` sans `MessageBox`.
Direction `0` contre `0x02` vers le héros, contrôle rendu à 79
et recul à 81 avec latch libéré. Aucun A, dix-huit B, trois C,
`G0x0128/G0x02BE/G0x0583` et treize demandes audio dégradées
concordent, sans autre naissance, effet, écriture de cellule ni
transition.

Build solution et **332 tests ciblés** avec la sélection de T2.2.152,
dont les différentiels permanents 7/7 et 7/8, les bancs 8/12/15/16
et les 15 exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite, sauvegarde et
rechargement.

**Seul candidat suivant, borné statiquement et non rejoué :**
`6/Entities/35/F:134 @2428 → Shared_S020` (`0D 14 00 FF`).
Le record est activé au chargement, de même préfabriqué que 6/34,
avec F pour seule racine. Ses coordonnées issues du record sont
`(972,584,176)` avant ajustement runtime. Aucun des 30 sites de
naissance recensés sur la carte ne cible le record 35 ; les
naissances et verrous de cette prise restent à observer.

Depuis `(978,608,176)`, les volumes de 6/34 reportés à cette pose
donnent un affleurement à `Y=599`. Si la vitesse max de `1.625 px`
par tick se confirme, sept pas entiers couvriraient jusqu'à
`Y=596.625`. L'empreinte `X=968..989`, `Y=589.625..616` reste
dans les colonnes 40–41, rangées 36–38 : hauteur 11 (Z176), pente
brute `0x04`, walkability et propriété de sol nulles. Avant le
pad, vérifier ces volumes à froid, le champ et le masque live,
la vitesse et tout le dernier pas. Arrêter au premier contact,
obstacle, verrou ou après sept ticks Haut. Aucun accès, contact
ni branche n'est établi par ce relevé statique. Le rejeu est traité
séparément en [T2.2.155](#t22155--la-prise-sud-du-panneau-35-de-la-carte-6-atteint-le-contact).

## T2.2.155 : la prise sud du panneau 35 de la carte 6 atteint le contact

[`Map6SignQualificationTests`](../Alundra.Tests/Arcs/Map6SignQualificationTests.cs)
rejoue uniquement l'arrivée `(978,608,176)`, au plus sept ticks Haut.
Avant le pad, le panneau est chargé et collidable en `(972,584,176)` :
boîte `[962,982) × [578,592) × [176,204)`. La boîte du héros
mesure `21×15×32`, avec décalage `(-10,-7,0)` et fixture centrée en
`(0.5,0.5,16)` relativement au héros. Le contact théorique est
à `Y=599`, 9 px au nord : la sonde est libre au départ et à
l'affleurement et ne donne que le panneau juste au-delà et à
`Y=596.625`.

Le plafond est de `1.625 px/tick` ; avec un premier pas à demi-vitesse,
sept ticks sont nécessaires. Pour sept pas entiers, le balayage
`X=968..989`, `Y=589.625..616`, `Z=176..208` couvre les colonnes 40–41
et rangées 36–38. Sous le masque live `0x10041` et avec un pas
vertical max de 3, tout ce terrain est praticable, plat à Z176
(hauteur brute 11 ; walkability et propriété de sol nulles).
Aucun autre volume collidable ne coupe le balayage ; le terrain
et le volume restants sont revérifiés avant chaque pas suivant.

Le chargement laisse le contrôle libre. `B:146 @1497` (`0x2D`)
active le record 31 au tick 0, observé à l'échantillon 1 en
`(840,376,272)`, loin du balayage et sans verrou. Aucune autre
naissance n'est observée jusqu'au recul. Le premier pas avance
de `0.8125 px`, les cinq suivants de `1.625 px` chacun ; le septième
pas demande `-1.625` sur H2 et applique `-0.0625`. Premier arrêt :
**contact exclusif avec 6/35 en `(978,599,176)`**, sans obstacle H1
ni verrou. Aucune autre pose ni injection.

`6/Entities/35/F:134 @2428` ouvre `Shared_S020_p0` (`0D 14 00 FF`).
Carré pose le latch et ouvre le menu (`MenuOpen`, sans `MessageBox`)
par la seule paire F legacy `0x0D @2428`, `0xFF @2431` au tick 7
(échantillon 8). La direction courante, initialement `0xFFFFFFFF`,
passe à `0` et la cible reste `0`, contre `0x1E` vers le héros ;
pas de rotation à l'ouverture. À 95 le menu ferme et rend le
contrôle, latch encore présent. Après un tick neutre, Bas recule
à `(978,599.8125,176)` à 97, sans contact, latch ni réouverture.

Aucun A, dix-huit racines B
(`@168/@172/@252/@280/@320/@360/@420/@436/@440/@532/@624/@688/@828/@832/@1212/@1216/@1308/@1492`),
et trois chemins C : `@2092 → @2096`, `@2324/@2325/@2326/@2330/@2340`
et `@2300 → @2308` (record 31 né au tick 0). Le réservoir d'effets
reste vide ; aucune mutation de cellule ni transition n'est observée.
`C @2349` vers le record 36 n'est pas atteint ; des 30 sites de
naissance recensés, seul `B @1497` s'exécute.

Les changements nets sont `G0x0128`, `G0x02BC` et `G0x0582`,
de clair à posé, sans changement net des flags temporaires ou
de portail. Les écritures B observées sont `@436/@696/@1224`
au tick 0 et `@792/@1276` au tick 2. Les branches vers `B @764/@1267`
observées sur 6/34 ne sont pas exercées ici. Les **quatorze demandes
audio dégradées** sont `BD/BF @688/@691` (`0x00D8`) et
`@1216/@1219` (`0x00E9`) au tick 0, puis `BF @834/@1310`
(mêmes identifiants) aux ticks 2, 4, 6, 94 et 96. Ce sont des
demandes, pas un rendu audio vérifié.

Build solution et **333 tests ciblés** sur la sélection de T2.2.154.
Le différentiel natif 6/34, les bancs 7/8/12/15/16 et les
15 exclusions exactes dont 6/35 et 358/12 sont préservés.
Aucun port ni changement de production.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.156 : différentiel natif/legacy du panneau 35 de la carte 6

Deux builds de la prise de T2.2.155, depuis `(978,608,176)` : le
sélecteur de production inchangé, puis le même sélecteur avec le seul
tuple `6/Entities/35/F:134 @2428 → Shared_S020` (`0x14`, mode 0 sans
rotation). Le banc n'exécute aucune autre interaction F, n'injecte
ni état ni opcode et ne change ni pose ni cadence.

Avant le masque, le banc exige les deux seules instructions F en
legacy, `0x0D Implemented @2428` et `0xFF End @2431`, au tick 7,
et une trace F vide en natif. Seules ces deux instructions du legacy
sont retirées, donnant **417 instructions ordonnées**, contre 419
avant masque. Les captures sérialisées de la trace et des **98 états**
(échantillons 0–97) produisent les mêmes SHA-256 dans les deux builds :

| Capture | SHA-256 |
|---|---|
| États | `BF1F1151E76E960FDFDF6310E0B70CE93D9B01AA9B268B6065362A9D3F738E92` |
| Instructions après masque | `6CE177814EE4032C534E78D49B63F7F073E5186180BF4006BAECCDBD787D7CC6` |

Concordent notamment le premier contact exclusif à `Y=599`, le latch
de 6/35, `Shared_S020_p0` sous `MenuOpen` sans `MessageBox`, la
direction `0` (contre `0x1E` vers le héros), la fermeture à 95,
le tick neutre et la reprise suivie du recul à 97. Le record 31
naît à distance dès l'échantillon 1 sans verrou. Aucun A, dix-huit
B, trois C, changements nets `G0x0128/G0x02BC/G0x0582` et quatorze
demandes audio dégradées, sans autre naissance, effet, cellule
modifiée ni transition.

### Rejouer le différentiel de 6/35

Cette procédure historique s'applique à `6ec96db7`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.157](#t22157--seul-le-f-du-panneau-35-de-la-carte-6-devient-natif).

Sur `6ec96db7`, avec l'export autorisé en lecture seule, lancer `Replay-Map6Sign35 0 $sign`.
Ajouter la seule ligne `(6, 35, 134) => (0x14, ImmediateMenuMode, FaceHero: false),`
dans `EventProgramRunner.ImmediateLocalDialogues.cs`, lancer
`Replay-Map6Sign35 1 $sign` et comparer les deux empreintes imprimées.
La variable ne règle que l'assertion du test, pas le dispatch.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$sign = 'FullyQualifiedName~Map6Sign35BoundedSouthApproach'
$full = 'FullyQualifiedName~Map6SignQualificationTests|FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
function Replay-Map6Sign35($expected, $filter) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --filter $filter `
        -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP6_SIGN35_EXPECT_NATIVE=$expected" `
        --logger 'console;verbosity=detailed'
}
```

Retirer cette seule ligne et vérifier `git diff --exit-code 74ca9779 -- Alundra`.
`Replay-Map6Sign35 1 $full` reconstruit alors le build restauré :
**332 réussites et un seul échec**, la garde `Assert.Empty` native
de 6/35, sur les deux F du tick 7. `Replay-Map6Sign35 0 $full`
repasse les **333 tests**, dont le différentiel permanent 6/34,
les bancs 7/8/12/15/16 et les 15 exclusions exactes, 6/35 et 358/12
compris. Aucun changement de production, crochet de dispatch ou port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.157 : seul le F du panneau 35 de la carte 6 devient natif

Seul `6/Entities/35/F:134 @2428 → Shared_S020` rejoint le sélecteur
(`0x14`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
donne **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **42 natifs sur 56**. Les **14 exclusions** correspondent
exactement aux tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 6/35 en sort ; 358/12 reste interprété.

[`Map6SignQualificationTests`](../Alundra.Tests/Arcs/Map6SignQualificationTests.cs)
rejoue la même prise sud depuis `(978,608,176)` dans un seul build :
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le banc compare directement les **98 états**
(échantillons 0–97) et les **417 instructions ordonnées**, sans variable
ni empreinte. Il exige d'abord la paire legacy `0x0D @2428`,
`0xFF @2431` au tick 7 et une trace F vide en natif. Seule cette
paire est masquée ; les gardes d'acteur, de collision, de latch et
d'ouverture excluent une autre interaction F.

Dans les deux modes, le record 31 naît à l'échantillon 1 en
`(840,376,272)` après `B @1497` au tick 0, sans verrou. Sept pas
mènent au contact exclusif à `Y=599`, puis Carré pose le latch
et ouvre `Shared_S020_p0` (`MenuOpen`, sans `MessageBox`). Le panneau
garde sa direction `0`, contre `0x1E` vers le héros. Le contrôle
revient à 95 ; le recul à 97 libère le latch. Aucun A, dix-huit B,
trois C, `G0x0128/G0x02BC/G0x0582` et quatorze demandes audio
dégradées concordent, sans autre naissance, effet, écriture de cellule
ni transition.

Build solution et **332 tests ciblés** sur la sélection de T2.2.156,
dont le différentiel permanent 6/34, les bancs 7/8/12/15/16 et les
14 exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

**Seul candidat suivant, borné statiquement et non rejoué :**
`2/Entities/29/F:130 @1388 → Shared_S022` (`0D 16 00 FF`).
Le record est activé au chargement, de même préfabriqué que 6/35,
avec F pour seule racine. Ses coordonnées issues du record sont
`(1212,824,32)` avant ajustement runtime. Aucun des onze sites de
naissance recensés sur la carte ne cible le record 29. Les rochers
18, 19 et 20 ont tous `X=1152` dans les données brutes ; 18 et 20
ont un A, et 20 également un C et un F. Leurs volumes, déplacements
et éventuels verrous restent à vérifier.

Depuis `(1210,848,32)`, les volumes reportés de 6/35 donnent un
affleurement théorique à `Y=839` (9 px). Avec un plafond de
`1.625 px/tick`, sept pas entiers couvriraient jusqu'à `Y=836.625`.
L'empreinte `X=1200..1221`, `Y=829.625..856` tient dans la colonne 50,
rangées 51–53 : hauteur 2 (Z32), pente brute `0x04`, walkability
nulle, propriété de sol `0/0/0x10`, sans bit bloquant sous le
masque supposé `0x10041`. Avant le pad, vérifier le champ, le masque
live, la vitesse, le balayage complet et les volumes au chargement
puis après toute naissance. Arrêter au premier obstacle, verrou,
contact exclusif ou à sept ticks Haut. Aucun accès ni contact en
jeu n'est établi par ce relevé statique. Le rejeu est traité
séparément en [T2.2.158](#t22158--la-prise-sud-du-panneau-29-de-la-carte-2-atteint-le-contact).

## T2.2.158 : la prise sud du panneau 29 de la carte 2 atteint le contact

[`Map2SignQualificationTests`](../Alundra.Tests/Arcs/Map2SignQualificationTests.cs)
rejoue uniquement l'arrivée `(1210,848,32)`, au plus sept ticks Haut.
Avant le pad, 2/29 est chargé et collidable en `(1212,824,32)` :
boîte `[1202,1222) × [818,832) × [32,60)`. La boîte du héros
mesure `21×15×32`, avec décalage `(-10,-7,0)` et fixture centrée en
`(0.5,0.5,16)` relativement au héros. Le contact théorique est
à `Y=839`, à 9 px. La sonde est libre au départ et à l'affleurement ;
elle ne donne que le panneau juste au-delà et à `Y=836.625`.

Le plafond est de `1.625 px/tick` ; un premier pas à demi-vitesse
donne un budget de sept ticks. Pour sept pas entiers, le balayage
`X=1200..1221`, `Y=829.625..856`, `Z=32..64` couvre la colonne 50,
rangées 51–53. Sous le masque live `0x10041`, avec hauteur de pas
3, le terrain est praticable et plat à Z32 (hauteur brute 2,
walkability nulle, propriété de sol `0/0/0x10`). Hors panneau,
aucun volume collidable ne coupe le balayage ; le terrain et
les volumes restants sont revérifiés avant chaque pas suivant.

Les rochers 18, 19 et 20 sont déjà chargés et collidables en
`(1152,840,32)`, `(1152,872,32)` et `(1152,800,80)`, respectivement.
Leurs boîtes `48×32×32` ont le décalage `(-24,-16,0)` ; leur bord
est s'arrête à `X=1176`, en dehors du balayage. Ils passent de
`Loaded` à `Normal` à l'échantillon 1, sans déplacement jusqu'au
recul. Aucun verrou ni nouvelle entité n'est observé au chargement
ou pendant l'approche.

Le premier pas avance de `0.8125 px`, puis cinq pas de `1.625 px`
mènent à `Y=839.0625`. Au septième, H2 demande `-1.625` et applique
`-0.0625` : **premier contact exclusif en `(1210,839,32)`**,
sans obstacle H1 ni verrou. Aucun repositionnement ni injection.

`2/Entities/29/F:130 @1388` ouvre `Shared_S022_p0` (`0D 16 00 FF`).
Carré pose le latch et ouvre le menu (`MenuOpen`, sans `MessageBox`)
par la seule paire F legacy `0x0D @1388`, `0xFF @1391` au tick 7
(échantillon 8). La direction courante passe de `0xFFFFFFFF` à `0`,
la cible reste à `0`, contre `0x01` vers le héros ; pas de rotation
à l'ouverture. À 98 le menu ferme et rend le contrôle avec le
latch encore présent. Après un tick neutre, Bas recule le héros
à `(1210,839.8125,32)` à 100 et libère le latch sans réouverture.

La trace compte 199 instructions, dont quatre racines A
(`@208/@224/@240/@276`), cinq B (`@284/@304/@396/@468/@508`) et
cinq C (`@780/@812/@1244/@1296/@1328`). Au tick 0, `B @468`
(`0x55`) efface les bits `0x04/0x80` de walkability/propriété de
sol en `(20,28)`. `A:149 @240`, partagé par les rochers 18 et 20,
pose deux fois le bit de sol `0x10` dans les cinq cellules de
la colonne 47, rangées 51–55 (`0x54 @240/@245/@250/@255/@260`).
Onze écritures touchent donc six cellules hors du balayage ;
trois changent effectivement de valeur.

L'effet de carte du record 2 (effet 0, animation 0) est observé
en `(1080,888,32)` à l'échantillon 1, sans opcode de création
d'effet, et sans autre génération observée. Aucun changement
net des flags persistants, temporaires ou de portail, aucune
demande audio scriptée ni transition. Le réservoir d'effets ne
prouve pas le rendu. `B @508` et les quatre premières racines
C restent sur leur attente de flag ; la branche suivant `C @1330`
qui créerait le record 34 à `@1349`, ainsi que les dix autres
sites de naissance recensés, ne sont pas exercés.

Build solution et **333 tests ciblés** : ajouter
`FullyQualifiedName~Map2SignQualificationTests` à la sélection
de T2.2.157. Les différentiels 6/34 et 6/35, les bancs 7/8/12/15/16
et les 14 exclusions exactes dont 2/29 et 358/12 restent inchangés.
Aucun port ni changement de production.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.159 : différentiel natif/legacy du panneau 29 de la carte 2

Deux builds de la prise de T2.2.158, depuis `(1210,848,32)` : le
sélecteur de production inchangé, puis le même sélecteur avec le seul
tuple `2/Entities/29/F:130 @1388 → Shared_S022` (`0x16`, mode 0 sans
rotation). Le banc n'exécute aucune autre interaction F, n'injecte
ni état ni opcode et ne change ni pose ni cadence.

Avant le masque, le banc exige les deux seules instructions F en
legacy, `0x0D Implemented @1388` et `0xFF End @1391`, au tick 7,
et une trace F vide en natif. Seules ces deux instructions du legacy
sont retirées, donnant **197 instructions ordonnées**, contre 199
avant masque. Les captures sérialisées de la trace et des **101 états**
(échantillons 0–100) produisent les mêmes SHA-256 dans les deux builds :

| Capture | SHA-256 |
|---|---|
| États | `7910532CC5E98B9303C235A7583B5ABBAFC6AACD32988A8F054E45E1DF1BF9B9` |
| Instructions après masque | `BC9569976042BB01384674B46D7C09F39466D95FC822E882173DD8AAE6F87E75` |

Concordent le premier contact exclusif à `Y=839`, le latch de 2/29,
`Shared_S022_p0` sous `MenuOpen` sans `MessageBox`, la direction `0`
(contre `0x01` vers le héros), la fermeture à 98 et le recul à 100.
Les rochers 18/19/20 restent immobiles et collidables. Quatre
racines A, cinq B et cinq C concordent, ainsi que l'effet de
chargement du record 2 et les onze écritures ordonnées sur six
cellules hors du trajet. Les états incluent les octets de ces
cellules et les slots actifs du réservoir à chaque échantillon.
Aucun changement net de flags, opcode audio, nouvelle entité ou
transition dans les deux prises.

### Rejouer le différentiel de 2/29

Cette procédure historique s'applique à `6a3fd54f`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.160](#t22160--seul-le-f-du-panneau-29-de-la-carte-2-devient-natif).

Sur `6a3fd54f`, avec l'export autorisé en lecture seule, lancer `Replay-Map2Sign29 0 $sign`.
Ajouter la seule ligne `(2, 29, 130) => (0x16, ImmediateMenuMode, FaceHero: false),`
dans `EventProgramRunner.ImmediateLocalDialogues.cs`, lancer
`Replay-Map2Sign29 1 $sign` et comparer les deux empreintes imprimées.
La variable ne règle que l'assertion du test, pas le dispatch.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$sign = 'FullyQualifiedName~Map2Sign29BoundedSouthApproach'
$full = 'FullyQualifiedName~Map2SignQualificationTests|FullyQualifiedName~Map6SignQualificationTests|FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
function Replay-Map2Sign29($expected, $filter) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --filter $filter `
        -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP2_SIGN29_EXPECT_NATIVE=$expected" `
        --logger 'console;verbosity=detailed'
}
```

Retirer cette seule ligne et vérifier `git diff --exit-code 1d1c8930 -- Alundra`.
`Replay-Map2Sign29 1 $full` reconstruit alors le build restauré :
**332 réussites et un seul échec**, la garde `Assert.Empty` native
de 2/29, sur les deux F du tick 7. `Replay-Map2Sign29 0 $full`
repasse les **333 tests**, dont les différentiels permanents 6/34
et 6/35, les bancs 7/8/12/15/16 et les 14 exclusions exactes,
2/29 et 358/12 compris. Aucun changement de production, crochet
de dispatch ou port livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.160 : seul le F du panneau 29 de la carte 2 devient natif

Seul `2/Entities/29/F:130 @1388 → Shared_S022` rejoint le sélecteur
(`0x16`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
donne **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **43 natifs sur 56**. Les **13 exclusions** correspondent
exactement aux tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 2/29 en sort ; 358/12 reste interprété.

[`Map2SignQualificationTests`](../Alundra.Tests/Arcs/Map2SignQualificationTests.cs)
rejoue la même prise sud depuis `(1210,848,32)` dans un seul build :
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le banc compare directement les **101 états**
(échantillons 0–100) et les **197 instructions ordonnées**, sans
variable ni empreinte. Il exige d'abord la paire legacy
`0x0D @1388`, `0xFF @1391` au tick 7 et une trace F vide en natif.
Seule cette paire est masquée ; les gardes de collision, d'acteur,
de latch et d'ouverture excluent une autre interaction F.

Les deux modes atteignent le contact exclusif à `Y=839` au bout de
sept pas. Carré pose le latch et ouvre `Shared_S022_p0` sous
`MenuOpen`, sans `MessageBox`. Le panneau garde sa direction `0`,
contre `0x01` vers le héros. Le contrôle revient à 98 et le recul
à 100 libère le latch. Les rochers 18/19/20 restent immobiles et
collidables. Quatre racines A, cinq B et cinq C concordent, ainsi
que l'effet de chargement du record 2 et les onze écritures sur six
cellules hors du trajet. Aucun changement net de flags, opcode
audio, nouvelle entité ou transition.

Build solution et **332 tests ciblés** sur la sélection de T2.2.159,
dont les bancs 6/7/8/12/15/16 et les 13 exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

**Seul candidat suivant, borné statiquement et non rejoué :**
`10/Entities/99/F:141 @6780 → Shared_S031` (`0D 1F 00 FF`).
Le record est activé au chargement, de même préfabriqué que 2/29,
avec F pour seule racine. Ses coordonnées issues du record sont
`(396,792,0)` avant ajustement runtime. Des 105 sites de naissance
recensés sur la carte, aucun ne cible le record 99. Aucun autre
record n'est placé dans son voisinage brut de ±6 unités en X et Y ;
l'état des volumes et les naissances effectives restent à vérifier.

Depuis `(394,816,0)`, les volumes reportés de 2/29 donnent un
affleurement théorique à `Y=807` (9 px). Avec un plafond de
`1.625 px/tick`, sept pas entiers couvriraient jusqu'à `Y=804.625`.
L'empreinte `X=384..405`, `Y=797.625..824` reste dans la colonne 16,
rangées 49–51 : hauteur 0, pente brute `0x04`, walkability et
propriété de sol nulles. Avant le pad, vérifier le masque live,
le terrain, les volumes, la vitesse et tout le dernier pas ;
revérifier les naissances et verrous avant de poursuivre. Arrêter
au premier obstacle, verrou, contact exclusif ou à sept ticks
Haut. Aucun accès ni contact en jeu n'est établi par ce relevé
statique. Le rejeu est traité séparément en
[T2.2.161](#t22161--la-prise-sud-du-panneau-99-de-la-carte-10-atteint-le-contact).

## T2.2.161 : la prise sud du panneau 99 de la carte 10 atteint le contact

[`Map10SignQualificationTests`](../Alundra.Tests/Arcs/Map10SignQualificationTests.cs)
rejoue uniquement l'arrivée `(394,816,0)`, au plus sept ticks Haut.
Avant le pad, 10/99 est chargé et collidable en `(396,792,0)` :
boîte `[386,406) × [786,800) × [0,28)`. La boîte du héros
mesure `21×15×32`, avec décalage `(-10,-7,0)` et fixture centrée en
`(0.5,0.5,16)` relativement au héros. Le contact théorique est
à `Y=807`, à 9 px. La sonde est libre au départ et à l'affleurement ;
elle ne donne que le panneau juste au-delà et à `Y=804.625`.

Le plafond est de `1.625 px/tick` ; un premier pas à demi-vitesse
donne un budget de sept ticks. Pour sept pas entiers, le balayage
`X=384..405`, `Y=797.625..824`, `Z=0..32` couvre la colonne 16,
rangées 49–51. Sous le masque live `0x10041` et avec hauteur de
pas 3, chaque point est praticable à Z0 (hauteur brute 0,
walkability et propriété de sol nulles). La pente brute `0x04`
donne un sol effectivement plat (hauteur constante, normale
verticale) ; `Slope_18c` reste nul. Aucun autre volume collidable
ne coupe le balayage, revérifié avant chaque pas suivant.

Au tick 0, on observe cinq naissances `0x2D`, toutes visibles
à l'échantillon 1, hors du balayage et sans verrou :

| Racine et instruction | Record | Position |
|---|---:|---|
| `B:133 @889` | 8 | `(1044,248,48)` |
| `B:133 @891` | 23 | `(1068,248,48)` |
| `B:134 @956` | 32 | `(732,504,16)` |
| `B:138 @1304` | 106 | `(1068,480,64)` |
| `B:138 @1341` | 35 | `(852,504,16)` |

Le premier pas avance de `0.8125 px`, puis cinq pas de `1.625 px`
mènent à `Y=807.0625`. Au septième, H2 demande `-1.625` et applique
`-0.0625` : **premier contact exclusif en `(394,807,0)`**, sans
obstacle H1 ni verrou. Aucun repositionnement ni injection.

`10/Entities/99/F:141 @6780` ouvre `Shared_S031_p0` (`0D 1F 00 FF`).
Carré pose le latch et ouvre le menu (`MenuOpen`, sans `MessageBox`)
par la seule paire F legacy `0x0D @6780`, `0xFF @6783` au tick 7
(échantillon 8). La direction courante passe de `0xFFFFFFFF` à `0`,
la cible reste à `0`, contre `0x01` vers le héros ; pas de rotation
à l'ouverture. À 94 le menu ferme et rend le contrôle avec le
latch encore présent. Après un tick neutre, Bas recule le héros
à `(394,807.8125,0)` à 96 et libère le latch sans réouverture.

La trace compte 503 instructions, avec deux racines A
(`@296/@372`), vingt-deux B (`MapEvents/0..21`, `B:129..150`) et
trois C (`@6376/@6412/@2828`). Au tick 0, `B @421` (`0x55`) laisse
la walkability à 0 et fait passer la propriété de sol de `0x90`
à `0x10` en `(30,48)`, hors du balayage. C'est l'unique mutation
de cellule.

Trois effets de carte sont observés : au chargement, le record 4
en `(1116,744,16)` apparaît à l'échantillon 1, ainsi que le
record 5 en `(108,360,112)` demandé par `B @2689` au tick 0.
À l'échantillon 2, le record 0 en `(1056,232,48)` vient de
`C:135 @2828` au tick 1 (entité 8). Les seules créations
scriptées d'effet sont ces deux `0x90`. Aucun changement net
des flags persistants, temporaires ou de portail, aucune demande
audio scriptée, autre naissance ou transition. `C @2830` reste
en attente de `T0x8064`, sans atteindre le verrou suivant. Après
le test d'attaque `C @6418`, la trace reboucle par `@6428` sans
atteindre la branche de succès. Les cent autres sites de naissance
recensés ne sont pas atteints ; aucun propriétaire dynamique
n'est modifié et le rendu audio/visuel n'est pas vérifié.

Build solution et **333 tests ciblés** : ajouter
`FullyQualifiedName~Map10SignQualificationTests` à la sélection
de T2.2.160. Le différentiel 2/29, les bancs 6/7/8/12/15/16 et
les 13 exclusions exactes dont 10/99 et 358/12 restent inchangés.
Aucun port ni changement de production.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.162 : différentiel natif/legacy du panneau 99 de la carte 10

Deux builds de la même prise sud depuis `(394,816,0)`, limitée à
sept ticks Haut avant Carré : d'abord le sélecteur d'origine, puis
avec pour seul ajout `10/Entities/99/F:141 @6780 → Shared_S031`
(`0x1F`, mode 0 sans rotation). Aucune autre interaction F,
aucune injection et aucune modification des propriétaires
dynamiques de la carte 10.

Avant le masque, le test exige la paire legacy exacte au tick 7,
`0x0D Implemented @6780` puis `0xFF End @6783`, et une trace F
vide en natif. Seules ces deux instructions du legacy sont
retirées. Les **97 états** (échantillons 0–96) et les **501
instructions ordonnées** restantes (503 avant masque en legacy)
ont les mêmes SHA-256 dans les deux builds :

| Capture | SHA-256 |
|---|---|
| États | `14CFEEBD2AC625B8AFA951895BDC76E23603A33CFB611680AAC501662CA35D2B` |
| Instructions après masque | `F23A991C4A880F056763E7F89DF2A9A2500D90BE35B11A91D02D951ED77F592C` |

Concordent le contact exclusif à `Y=807`, le latch de 10/99,
`Shared_S031_p0` sous `MenuOpen` sans `MessageBox`, les directions
courante et cible `0` (contre `0x01` vers le héros), la fermeture
à 94 et le recul avec libération du latch à 96. La trace conserve
deux racines A, vingt-deux B et trois C. Les états suivent les
cinq naissances distantes (records 8, 23, 32, 106, 35) sans
verrou, les trois effets et les slots actifs du réservoir,
ainsi que l'unique écriture hors trajet en `(30,48)`. Aucun
changement net de flags, opcode audio ni transition.

### Rejouer le différentiel de 10/99

Cette procédure historique s'applique à `27c85dc6`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.163](#t22163--seul-le-f-du-panneau-99-de-la-carte-10-devient-natif).

Pour reproduire la comparaison sur `27c85dc6`, utiliser l'export
autorisé en lecture seule. Exécuter `Replay-Map10Sign99 0 $sign`,
ajouter la seule ligne
`(10, 99, 141) => (0x1f, ImmediateMenuMode, FaceHero: false),`
dans `Alundra/Events/EventProgramRunner.ImmediateLocalDialogues.cs`,
exécuter `Replay-Map10Sign99 1 $sign` puis comparer les deux
empreintes imprimées. La variable ne règle que l'assertion du
test ; le dispatch est celui du build de production.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$sign = 'FullyQualifiedName~Map10SignQualificationTests'
$full = $sign + '|FullyQualifiedName~Map2SignQualificationTests|FullyQualifiedName~Map6SignQualificationTests|FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
function Replay-Map10Sign99($expected, $filter) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --filter $filter `
        -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP10_SIGN99_EXPECT_NATIVE=$expected" `
        --logger 'console;verbosity=detailed'
}
```

Retirer cette seule ligne et vérifier `git diff --exit-code b67c9267 -- Alundra`.
`Replay-Map10Sign99 1 $full` reconstruit alors le build restauré :
**332 réussites et un seul échec**, la garde `Assert.Empty` native
de 10/99 sur la paire F du tick 7. `Replay-Map10Sign99 0 $full`
repasse les **333 tests**, dont les différentiels 2/6/7/8/12/15/16
et les 13 exclusions exactes, 10/99 et 358/12 compris. Aucun
port, changement de production ni crochet de dispatch livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.163 : seul le F du panneau 99 de la carte 10 devient natif

Seul `10/Entities/99/F:141 @6780 → Shared_S031` rejoint le
sélecteur (`0x1F`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
donne **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **44 natifs sur 56**. Les **12 exclusions** correspondent
exactement aux tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 10/99 en sort ; 10/116, 331/99 et 358/12 restent interprétés.
Aucun propriétaire dynamique de la carte 10 n'est modifié.

[`Map10SignQualificationTests`](../Alundra.Tests/Arcs/Map10SignQualificationTests.cs)
rejoue la même prise sud depuis `(394,816,0)` dans un seul build :
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le test exige la paire legacy
`0x0D @6780`, `0xFF @6783` au tick 7 et une trace F vide en natif.
Après retrait de cette seule paire, il compare directement les
**97 états** (échantillons 0–96) et les **501 instructions
ordonnées**, sans variable, empreinte ni nouveau crochet.

Les deux modes atteignent le contact exclusif à `Y=807` au septième
pas. Carré pose le latch et ouvre `Shared_S031_p0` sous `MenuOpen`,
sans `MessageBox`. Le panneau conserve ses directions courante et
cible à `0`, contre `0x01` vers le héros. Le contrôle revient à 94
et le recul à 96 libère le latch. Les cinq naissances distantes
sans verrou, deux racines A, vingt-deux B, trois C, trois effets et
l'unique écriture hors trajet en `(30,48)` concordent. Aucun
changement net de flags, opcode audio, autre F ni transition.

Build solution et **332 tests ciblés** sur la sélection de T2.2.162,
dont les bancs 2/6/7/8/12/15/16 et les 12 exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

**Seul candidat suivant, borné statiquement et non rejoué :**
`331/Entities/99/F:141 @6780 → Shared_S031` (`0D 1F 00 FF`).
Record activé, même préfabriqué et mêmes coordonnées brutes que
10/99 (`XPos=32`, `YPos=98`, `Height=0`), F pour seule racine.
Aucun des 105 sites de naissance recensés ne cible le record 99
et aucun autre record n'est placé dans son voisinage brut de
±6 unités en X et Y. Cela ne borne pas les volumes runtime ni
les naissances effectives.

Une seule prise possible à vérifier : `(394,816,0)`, au plus sept
ticks Haut. En reportant uniquement la géométrie mesurée en 10/99,
l'affleurement est à `Y=807` (9 px) pour un plafond de `1.625 px/tick`.
Le balayage conservateur `X=384..405`, `Y=797.625..824` couvre la
colonne 16, rangées 49–51. Les trois cellules de 331 sont à hauteur
brute 0, pente `0x04`, propriété de sol 0. La walkability est
`0/0x02/0`, contre `0/0/0` en 10/99 : `0x02` n'intersecte pas le
masque `0x10041` mesuré en 10/99, sans prouver le masque live de 331.
Avant le pad, vérifier le masque, le sol, l'empreinte complète,
les volumes, la vitesse, les naissances et les verrous ; arrêter
au premier obstacle, verrou, contact exclusif ou à la borne.
Aucun accès, contact ou port n'est établi par ce relevé statique.
Le rejeu est traité séparément en
[T2.2.164](#t22164--la-prise-sud-du-panneau-99-de-la-carte-331-atteint-le-contact).

## T2.2.164 : la prise sud du panneau 99 de la carte 331 atteint le contact

[`Map331SignQualificationTests`](../Alundra.Tests/Arcs/Map331SignQualificationTests.cs)
rejoue uniquement l'arrivée `(394,816,0)` avec au plus sept ticks
Haut. Avant le pad, le contrôleur de 331 utilise le masque live
`0x10041` et une hauteur de pas de 3. La boîte du héros mesure
`21×15×32`, décalage `(-10,-7,0)` et fixture centrée en
`(0.5,0.5,16)` relativement au héros. Le panneau chargé et
collidable est à `(396,792,0)`, boîte
`[386,406) × [786,800) × [0,28)`. La vitesse plafond mesurée
est `1.625 px/tick` ; avec le premier pas à demi-vitesse, il
faut sept ticks pour l'affleurement à `Y=807`, à 9 px.

Aux sept pas entiers, le balayage conservateur couvre `X=384..405`,
`Y=797.625..824`, `Z=0..32`, colonne 16 et rangées 49–51. Les
échantillons runtime donnent une hauteur Z0, une normale verticale,
une propriété de sol nulle et une walkability brute `0/0x02/0`.
La cellule `(16,50)` à `0x02`, distincte du relevé de 10/99, est
praticable sous le masque mesuré ; `Slope_18c` reste nul. La
sonde est libre au départ et à l'affleurement ; elle ne rencontre
que le panneau juste au-delà et à la borne géométrique `Y=804.625`.
Aucun autre volume collidable ne coupe l'empreinte, revérifiée
avant chaque pas suivant.

Au tick 0, cinq `0x2D` font apparaître les records suivants.
Ils sont visibles à l'échantillon 1, hors du balayage et sans verrou :

| Racine et instruction | Record | Position |
|---|---:|---|
| `B:133 @889` | 8 | `(1044,248,48)` |
| `B:133 @891` | 23 | `(1068,248,48)` |
| `B:134 @956` | 32 | `(732,504,16)` |
| `B:138 @1304` | 106 | `(1068,480,64)` |
| `B:138 @1341` | 35 | `(852,504,16)` |

Après un pas de `0.8125 px` puis cinq de `1.625 px`, le héros est
à `Y=807.0625`. Au septième, H2 demande `-1.625` et applique
`-0.0625` : **premier contact exclusif en `(394,807,0)`**, sans
obstacle H1 ni verrou. Aucun repositionnement ni injection.

Carré pose le latch de 331/99 et ouvre `Shared_S031_p0` sous
`MenuOpen`, sans `MessageBox`, par la seule paire F legacy
`0x0D @6780`, `0xFF @6783` au tick 7 (échantillon 8).
La direction courante passe de `0xFFFFFFFF` au chargement à `0`
au contact, la cible reste à `0`, contre `0x01` vers le héros ;
pas de rotation à l'ouverture. À 94, le menu ferme et rend le
contrôle avec le latch encore présent. Après un tick neutre, Bas
recule le héros à `(394,807.8125,0)` à 96 et libère le latch
sans réouverture.

La trace compte 503 instructions : deux racines A (`@296/@372`),
vingt-deux B (`MapEvents/0..21`, `B:129..150`) et trois C
(`@6376/@6412/@2828`), en plus de F. L'unique écriture, `B @421`
(`0x55`, tick 0), laisse la walkability à 0 et change la
propriété de sol de `0x90` à `0x10` en `(30,48)`, hors du trajet ;
elle ne touche pas `(16,50)`.

Trois effets de carte sont observés : le record 4 de chargement
en `(1116,744,16)` et le record 5 en `(108,360,112)` demandé par
`B @2689` apparaissent à l'échantillon 1. Le record 0 en
`(1056,232,48)` vient de `C:135 @2828` du record 8 au tick 1
(échantillon 2). Seules ces deux demandes `0x90` sont
scriptées. Aucun changement net de flags persistants, temporaires
ou de portail, aucune demande audio scriptée, autre naissance ou
transition. `C @2830` reste en attente de `T0x8064` sans atteindre
le verrou suivant ; `C @6418` teste l'attaque et reboucle par
`@6428` sans atteindre la branche de succès. Les cent autres sites
de naissance recensés pour 331 ne sont pas atteints. Ce relevé
ne transfère pas de preuve aux autres branches ou aux propriétaires
dynamiques de 10/331.

Build solution et **333 tests ciblés** : ajouter
`FullyQualifiedName~Map331SignQualificationTests` à la sélection
de T2.2.163. Les différentiels natifs, dont 10/99, et les 12
exclusions exactes dont 331/99 et 358/12 restent inchangés. Aucun
port ni changement de production.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.165 : différentiel natif/legacy du panneau 99 de la carte 331

Deux builds de la prise sud de T2.2.164 depuis `(394,816,0)`,
limitée à sept ticks Haut avant Carré : d'abord le sélecteur
d'origine, puis le même sélecteur avec le seul ajout
`331/Entities/99/F:141 @6780 → Shared_S031` (`0x1F`, mode 0 sans
rotation). Aucun autre F, aucune injection ni modification des
propriétaires dynamiques de 10/331.

Avant le masque, le test exige la paire legacy exacte au tick 7,
`0x0D Implemented @6780` puis `0xFF End @6783`, et une trace F
vide en natif. Seules ces deux instructions du legacy sont
retirées. Les **97 états** (échantillons 0–96) et les **501
instructions ordonnées** restantes (503 avant masque en legacy)
ont les mêmes SHA-256 dans les deux builds :

| Capture | SHA-256 |
|---|---|
| États | `E640DCEE6125343148A784F670538358354C1C22CDDF86787D31236FA15AACB9` |
| Instructions après masque | `F23A991C4A880F056763E7F89DF2A9A2500D90BE35B11A91D02D951ED77F592C` |

Concordent l'état de la cellule `(16,50)` (`0x02`, praticable sous
le masque live `0x10041`, sol plat à Z0), le contact exclusif à
`Y=807`, le latch de 331/99 et `Shared_S031_p0` sous `MenuOpen`
sans `MessageBox`. Le panneau conserve ses directions courante et
cible à `0`, contre `0x01` vers le héros. Le contrôle revient à
94 et le recul libère le latch à 96. Les deux modes conservent
cinq naissances distantes sans verrou, deux racines A, vingt-deux
B et trois C, trois effets et une écriture hors trajet en
`(30,48)`. Aucun changement net de flags, opcode audio ni transition.

### Rejouer le différentiel de 331/99

Cette procédure historique s'applique à `089f1eb2`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.166](#t22166--seul-le-f-du-panneau-99-de-la-carte-331-devient-natif).

Sur `089f1eb2`, utiliser l'export autorisé en lecture seule. Exécuter
`Replay-Map331Sign99 0 $sign`, ajouter la seule ligne
`(331, 99, 141) => (0x1f, ImmediateMenuMode, FaceHero: false),`
dans `Alundra/Events/EventProgramRunner.ImmediateLocalDialogues.cs`,
exécuter `Replay-Map331Sign99 1 $sign` puis comparer les deux
empreintes imprimées. La variable ne règle que l'assertion du
test ; le dispatch est celui du build de production.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$sign = 'FullyQualifiedName~Map331SignQualificationTests'
$full = $sign + '|FullyQualifiedName~Map10SignQualificationTests|FullyQualifiedName~Map2SignQualificationTests|FullyQualifiedName~Map6SignQualificationTests|FullyQualifiedName~Map7SignQualificationTests|FullyQualifiedName~Map8SignQualificationTests|FullyQualifiedName~Map12SignQualificationTests|FullyQualifiedName~Map15SignQualificationTests|FullyQualifiedName~Map16SignQualificationTests|FullyQualifiedName~ImmediateLocalDialogueTests'
function Replay-Map331Sign99($expected, $filter) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --filter $filter `
        -e "ALUNDRA_DIALOGUE_TEST_EXPORT=$export" `
        -e "ALUNDRA_MAP331_SIGN99_EXPECT_NATIVE=$expected" `
        --logger 'console;verbosity=detailed'
}
```

Retirer cette seule ligne et vérifier `git diff --exit-code e5f93911 -- Alundra`.
`Replay-Map331Sign99 1 $full` reconstruit alors le build restauré :
**332 réussites et un seul échec**, la garde `Assert.Empty` native
de 331/99 sur la paire F du tick 7. `Replay-Map331Sign99 0 $full`
repasse les **333 tests**, dont le différentiel permanent 10/99
et les 12 exclusions exactes, 331/99 et 358/12 compris. Aucun
port, changement de production ni crochet de dispatch livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.166 : seul le F du panneau 99 de la carte 331 devient natif

Seul `331/Entities/99/F:141 @6780 → Shared_S031` rejoint le
sélecteur (`0x1F`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
donne **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **45 natifs sur 56**. Les **11 exclusions** sont
exactement les tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 331/99 en sort ; 10/116, 331/116 et 358/12 restent interprétés.
Aucun propriétaire dynamique de 10/331 n'est modifié.

[`Map331SignQualificationTests`](../Alundra.Tests/Arcs/Map331SignQualificationTests.cs)
rejoue la même prise sud depuis `(394,816,0)` dans un seul build :
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le test exige la paire legacy
`0x0D @6780`, `0xFF @6783` au tick 7 et une trace F vide en natif.
Après retrait de cette seule paire, il compare directement les
**97 états** (échantillons 0–96) et les **501 instructions
ordonnées**, sans variable, empreinte ni nouveau crochet.

Les deux modes conservent la cellule `(16,50)` (`0x02`, praticable
sous le masque live `0x10041`, sol plat à Z0) et atteignent le
contact exclusif à `Y=807` au septième pas. Carré pose le latch
et ouvre `Shared_S031_p0` sous `MenuOpen`, sans `MessageBox`.
Les directions courante et cible restent à `0`, contre `0x01`
vers le héros. Le contrôle revient à 94 et le recul libère le
latch à 96. Les cinq naissances distantes sans verrou, deux
racines A, vingt-deux B, trois C, trois effets et l'unique
écriture hors trajet en `(30,48)` concordent. Aucun changement
net de flags, opcode audio, autre F ni transition.

Build solution et **332 tests ciblés** sur la sélection de T2.2.165,
dont le permanent 10/99 et les 11 exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

**Seul candidat suivant, borné statiquement et non rejoué :**
`19/Entities/19/F:129 @1308 → Shared_S043` (`0D 2B 00 FF`).
Le record est activé, F est sa seule racine et son préfabriqué est
celui de 331/99. Ses coordonnées brutes `XPos=5`, `YPos=36`,
`Height=8` donnent `(72,296,64)` avant ajustement runtime. Aucun
des trois sites de naissance recensés pour 19 ne le cible. Le seul
autre record dans le voisinage brut de ±6 unités en X et Y est le
bloc transparent 21 à `(108,280,80)` avant ajustement ; son volume
runtime n'est pas vérifié.

Une seule prise à vérifier : `(70,320,64)`, au plus sept ticks Haut.
En reportant uniquement la géométrie et la vitesse mesurées en
331/99, l'affleurement est à `Y=311` (9 px) avec un plafond supposé
de `1.625 px/tick`. Le balayage conservateur `X=60..81`,
`Y=301.625..328`, `Z=64..96` couvre les colonnes 2–3, rangées
18–20. Hauteur brute 4 (Z64) et pente brute `0x04` sur les six
cellules ; `(2,18)` donne `(walkability, propriété) = (0,0)`,
les cinq autres `(0x18,0x06)`. Ces bits n'intersectent pas le
masque `0x10041` de 331/99, mais ni le masque de 19 ni l'effet
de ce sol sur le mouvement n'ont été mesurés. Vérifier masque,
sol, empreinte, volumes, vitesse, naissances et verrous avant de
poursuivre ; arrêter au premier obstacle, verrou, contact exclusif
ou à la borne. Aucun accès, contact ou port n'est établi par ce
relevé statique. Le rejeu est traité séparément en
[T2.2.167](#t22167--la-prise-sud-de-1919-sarrête-à-la-borne-sans-contact).

## T2.2.167 : la prise sud de 19/19 s'arrête à la borne sans contact

[`Map19SignQualificationTests`](../Alundra.Tests/Arcs/Map19SignQualificationTests.cs)
rejoue uniquement `(70,320,64)`, sans bottes, avec au plus sept
ticks Haut. Avant le pad, le masque live est `0x10041` et la hauteur
de pas est 3. La boîte du héros mesure `21×15×32`, décalage
`(-10,-7,0)` et fixture centrée en `(0.5,0.5,16)` relativement au
héros. Le panneau chargé et collidable est en `(72,296,64)`, boîte
`[62,82) × [290,304) × [64,92)`. Le bloc transparent 21 est
collidable et immobile en `(108,280,80)`, boîte
`[96,120) × [272,288) × [80,96)`, hors empreinte.

L'affleurement théorique est à `Y=311`, à 9 px. Les quatre coins
au repos et tout le corridor jusqu'à cet affleurement sont à
Z64, normale verticale, walkability `0x18` et propriété `0x06`
(praticables sous le masque mesuré). Les sondes aux coins donnent
la pente logique 3 (sable) et les bits `0x0618` ; le héros les
porte dès le premier tick. La marche nominale donne
`1.625 px/tick`, le premier incrément vaut `0.8125` et le bit
`0x08` divise la force cible par deux sans bottes. Ensuite,
`0.8125 px/tick` est aussi le plafond et la vitesse mesurée.
Il faudrait théoriquement douze ticks pour l'affleurement ; seuls
les sept autorisés sont joués.

L'empreinte complète des sept pas couvre `X=[60,81)`,
`Y=[307.3125,328)`, `Z=[64,96)`, colonnes 2–3 et rangées
19–20. La cellule sèche `(2,18)` du balayage statique sans
ralentissement n'est pas atteinte. Aucune autre boîte ne coupe
le corridor vérifié et la sonde est libre au départ, à la borne
et à l'affleurement ; juste après, elle ne détecte que le panneau.

**Premier arrêt : borne atteinte, sans obstacle, verrou ni contact.**
H2 demande et applique `-0.8125 px` à chacun des sept ticks.
Le héros s'arrête à `(70,314.3125,64)`, soit **3.3125 px** avant
l'affleurement. Aucun Carré, aucun F `@1308/@1311`, aucune
ouverture ni latch ; direction d'interaction, menu, fermeture,
reprise et recul ne sont donc pas qualifiés. Aucun tick de plus,
repositionnement, équipement ou injection.

Les sept ticks donnent 236 instructions : aucune racine A,
quatorze B et trois C (`@1188/@1220/@1252`). Aucun effet de
réservoir, écriture de cellule, naissance ou transition. `B @476`
pose le flag persistant `G0x02BC` au tick 0 ; `B @591` l'efface
et `B @572` le repose au tick 2. C'est l'unique changement net ;
flags temporaires et de portail inchangés. Le tick 0 demande
`0xBD` pour `0x39` à `@252` puis pour `0xD8` à `@468`, et le
mix `0xBF` de `0xD8` à `@471` (gauche/droite `0/0`). Le mix
se répète à `@610` aux ticks 2, 4 et 6. Ces six instructions
sont dégradées dans le banc sans système audio : ce sont des
demandes scriptées, pas du son rendu. Les trois sites de
naissance statiques et les branches au-delà de cette borne ne
sont pas exercés.

Build solution et **333 tests ciblés** : ajouter
`FullyQualifiedName~Map19SignQualificationTests` à la sélection de
T2.2.166. Les différentiels natifs dont 10/99 et 331/99 ainsi que
les 11 exclusions exactes dont 19/19 et 358/12 restent inchangés.
Aucun port ni changement de production.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
prise du panneau, rendus audio et visuel, branches actives,
revisite et sauvegarde.

## T2.2.168 : la prise sud de 19/19 atteint le contact au douzième pas

Le [banc autonome de sept pas](#t22167--la-prise-sud-de-1919-sarrête-à-la-borne-sans-contact)
reste inchangé. Un second test de
[`Map19SignQualificationTests`](../Alundra.Tests/Arcs/Map19SignQualificationTests.cs)
repart de la même pose `(70,320,64)` sans bottes et ajoute au
plus cinq ticks Haut, sans autre pose, repositionnement ni injection.

Avant le pad, l'empreinte du douzième pas entier, qui amènerait le
centre à `Y=310.25`, est `X=[60,81) × Y=[303.25,328) × Z=[64,96)`.
Tout le sol est praticable sous le masque live `0x10041`, à Z64
(hauteur brute 4, normale verticale, hauteur de pas 3). La bande
de rangée 18 inclut `(2,18)` à `0x00/0x00` (walkability/propriété)
et `(3,18)` à `0x18/0x06`, comme les quatre cellules des rangées
19–20. Le bloc 21 garde sa boîte `[96,120) × [272,288) × [80,96)`,
hors du corridor comme les autres volumes ; au-delà de
l'affleurement, la sonde ne trouve que le panneau. Le balayage
restant est revérifié au septième pas, avec 3.3125 px à parcourir.

**Premier arrêt : contact exclusif au douzième pas, à `(70,311,64)`.**
Sans verrou ni naissance, les échantillons 8 à 11 donnent
`Y=313.5, 312.6875, 311.875, 311.0625`. H2 demande
`-0.8125 px/tick` (pente logique 3 et bits `0x0618`) ;
seul le dernier pas est tronqué, à `-0.0625 px`. La boîte du
héros affleure `Y=304` et ne pénètre donc pas la rangée 18
du balayage théorique.

Carré exécute la seule paire F au tick 12 : `0x0D @1308` puis
`0xFF @1311` (`F:129`, `Shared_S043_p0`, mode 0 sans rotation).
Le latch désigne 19 et la page s'ouvre à l'échantillon 13 sous
`MenuOpen`, sans `MessageBox`. Les directions courante et cible
restent `0/0`, contre `0x01` vers le héros. La fermeture rend le
contrôle à 111 ; le neutre de 112 conserve la pose et le latch.
Bas à 113 recule jusqu'à `Y=311.8125`, libère contact et latch,
et ne rouvre pas le menu.

Sur cette prise prolongée, **525 instructions** : aucune racine A,
14 B, trois C (`@1188/@1220/@1252`) et la seule paire F ci-dessus.
Ni naissance, effet de réservoir, écriture de cellule ou transition.
Le seul changement net est `G0x02BC` : posé à `B @476` au tick 0,
effacé à `B @591` puis reposé à `B @572` au tick 2. Les effacements
de `G0x02BD` à `G0x02C0` aux ticks 0 et 2 ne changent pas le bilan ;
flags temporaires et de portail inchangés. **Dix demandes audio** :
au tick 0, `0xBD @252` pour `0x39`, `0xBD @468` pour `0xD8`, puis
`0xBF @471` pour `0xD8` (mix `0/0`). Le mix `0xBF @610` se répète
aux ticks 2, 4, 6, 8, 10, 12 et 111. Toutes sont dégradées sans
système audio ; aucun son rendu n'est établi. Les trois sites de
naissance statiques et les autres branches ne sont pas exercés.

Build solution et **334 tests ciblés** sur la sélection de T2.2.167,
dont les deux bancs de 19/19, les différentiels permanents 10/99
et 331/99 et les **11 exclusions exactes** dont 19/19 et 358/12.
Aucun port ni changement de production.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.169 : différentiel natif/legacy du panneau 19 de la carte 19

Deux builds de production rejouent la même prise de T2.2.168,
depuis `(70,320,64)` sur sable sans bottes. Leur seul écart est
le tuple temporaire `19/Entities/19/F:129 @1308 → Shared_S043`
(`0x2B`, mode 0 sans rotation). Avant tout masque, le build legacy
doit exécuter au tick 12 exactement `0x0D Implemented @1308` puis
`0xFF End @1311` ; le build natif ne doit exécuter aucun opcode F.
Le test exclut tout autre acteur en F et vérifie une seule ouverture
de dialogue. Seule la paire prouvée côté legacy est retirée.

Les captures UTF-8 sont **identiques intégralement** : **114 états**
(échantillons 0–113) et **523 instructions ordonnées** (525 avant
masque en legacy). SHA-256 commun :
`71647FC725B146AFE56ECF262BAA384796CE38F4EBE2B808FE00BCBF4AB0DAE7`.
La capture inclut acteurs et collidables, contacts et mouvement,
sol des six cellules balayées sous le masque live `0x10041`, latch,
menu, contrôle, flags, écritures de cellules et état de transition.
Le bloc 21 reste hors trajectoire ; le contact exclusif reste à
`Y=311`. Le latch du panneau et `Shared_S043_p0` sous `MenuOpen`
apparaissent à 13, sans `MessageBox`. Directions courante et cible
`0/0`, contre `0x01` vers le héros ; fermeture à 111, neutre à 112,
recul et libération du latch à 113.

Dans les deux modes : aucune racine A, quatorze B, trois C, seul
`G0x02BC` change au bilan, et dix demandes audio scriptées sont
dégradées faute de système audio. Aucune naissance, aucun effet de
réservoir, aucune écriture de cellule ou transition. Les branches
non prises ne sont pas couvertes par la comparaison.

### Rejouer le différentiel de 19/19

Cette procédure historique s'applique à `fa3df861`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.170](#t22170--seul-le-f-du-panneau-19-de-la-carte-19-devient-natif).

Sur `fa3df861`, utiliser l'export autorisé en lecture seule. Les
variables ci-dessous n'agissent que sur l'attente et la capture du
test, jamais sur le dispatch de production.

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$sign = 'FullyQualifiedName~Map19Sign19BoundedTwelveStepApproach'
$classes = 'Map19SignQualificationTests', 'Map331SignQualificationTests',
    'Map10SignQualificationTests', 'Map2SignQualificationTests', 'Map6SignQualificationTests',
    'Map7SignQualificationTests', 'Map8SignQualificationTests', 'Map12SignQualificationTests',
    'Map15SignQualificationTests', 'Map16SignQualificationTests', 'ImmediateLocalDialogueTests'
$full = ($classes | ForEach-Object { "FullyQualifiedName~$_" }) -join '|'
$legacy = [IO.Path]::GetTempFileName()
$native = [IO.Path]::GetTempFileName()
function Replay-Map19Sign19($expected, $filter, $capture) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $argsTest = @('-e', "ALUNDRA_DIALOGUE_TEST_EXPORT=$export", '-e', "ALUNDRA_MAP19_SIGN19_EXPECT_NATIVE=$expected")
    if ($capture) { $argsTest += @('-e', "ALUNDRA_MAP19_SIGN19_CAPTURE=$capture") }
    dotnet test .\Alundra.Tests --no-build --filter $filter @argsTest --logger 'console;verbosity=detailed'
}
```

Exécuter `Replay-Map19Sign19 0 $sign $legacy`, puis ajouter la
seule ligne `(19, 19, 129) => (0x2b, ImmediateMenuMode, FaceHero: false),`
dans `Alundra/Events/EventProgramRunner.ImmediateLocalDialogues.cs`
et exécuter `Replay-Map19Sign19 1 $sign $native`. Vérifier que les
deux tests réussissent avant de comparer et supprimer les captures
locales sans les publier :

```powershell
if (!(Get-Item -LiteralPath $legacy).Length -or !(Get-Item -LiteralPath $native).Length) { throw 'Capture manquante' }
if (![string]::Equals([IO.File]::ReadAllText($legacy), [IO.File]::ReadAllText($native), [StringComparison]::Ordinal)) {
    throw 'Captures différentes'
}
Get-FileHash -LiteralPath $legacy, $native
Remove-Item -LiteralPath $legacy, $native
```

Retirer cette seule ligne et vérifier `git diff --exit-code 06c3f587 -- Alundra`.
`Replay-Map19Sign19 1 $full` reconstruit alors le build restauré :
**333 réussites et un seul échec**, la garde `Assert.Empty` native
de 19/19 sur la paire F du tick 12. `Replay-Map19Sign19 0 $full`
repasse les **334 tests**, dont le banc autonome des sept pas, les
différentiels permanents 10/99 et 331/99 et les **11 exclusions**
exactes dont 19/19 et 358/12. Aucun port, changement de production
ou nouveau crochet de dispatch livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.170 : seul le F du panneau 19 de la carte 19 devient natif

Seul `19/Entities/19/F:129 @1308 → Shared_S043` rejoint le
sélecteur (`0x2B`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
donne **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **46 natifs sur 56**. Les **dix exclusions** sont
exactement les tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 19/19 en sort ; 19/20, 10/116, 331/116 et 358/12 restent
interprétés.

[`Map19SignQualificationTests`](../Alundra.Tests/Arcs/Map19SignQualificationTests.cs)
conserve le banc autonome des sept pas. Le second banc rejoue dans
le même build la prise sud depuis `(70,320,64)` sans bottes, d'abord
natif par défaut, puis legacy via `ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Le test exige la paire legacy
`0x0D @1308`, `0xFF @1311` au tick 12 et l'absence de tout F en
natif. Après retrait de cette seule paire, il compare directement
les **114 états** (échantillons 0–113) et les **523 instructions
ordonnées**, sans variable de comparaison, fichier ni nouveau crochet.

Les deux modes conservent le contact exclusif sur sable à `Y=311`
sous le masque live `0x10041`, avec le bloc 21 hors trajectoire.
Carré pose le latch et ouvre `Shared_S043_p0` à 13 sous `MenuOpen`,
sans `MessageBox`. Les directions courante et cible restent à `0`,
contre `0x01` vers le héros. La fermeture rend le contrôle à 111 ;
le recul à 113 libère le contact et le latch. Aucun A, quatorze B,
trois C, seul `G0x02BC` change au bilan, dix demandes audio
dégradées ; ni autre F, naissance, effet de réservoir, écriture de
cellule ou transition.

Build solution et **333 tests ciblés** sur la sélection de T2.2.169,
dont les deux bancs de 19/19, les permanents 10/99 et 331/99 et
les dix exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

**Seul candidat suivant, borné statiquement et non rejoué :**
`19/Entities/20/F:130 @1312 → Shared_S044` (`0D 2C 00 FF`).
Le record est activé, F est sa seule racine et son préfabriqué est
celui de 19/19. Ses coordonnées brutes `XPos=14`, `YPos=90`,
`Height=4` donnent `(180,728,32)` avant ajustement runtime. Aucun
des trois sites de naissance de la carte ne le cible. À l'est,
le bloc transparent 26 est à `(228,760,160)` avant ajustement :
son `C:154 @1252` porte le `0x8B @1277` qui cible le cœur 27,
à `(228,744,96)` dans le record brut. Leurs volumes et verrous
runtime ne sont pas établis.

Une seule prise proposée : `(178,752,32)` sans bottes, au plus
douze ticks Haut, arrêt au premier obstacle, verrou ou contact
exclusif. Si les volumes se reportent depuis 19/19, affleurement à
`Y=743` (9 px). En prenant `1.625 px/tick` comme borne **à vérifier**
et non comme vitesse acquise, le balayage entier couvre
`X=[168,189) × Y=[725.5,760) × Z=[32,64)`, colonne 7,
rangées 45–47. Hauteur brute 2 et walkability `0x00` sur les
trois cellules ; pente/propriété brutes `0x0C/0x10`, `0x04/0x10`
et `0x04/0x00` du nord au sud. Vérifier avant le pad le sol
effectif, le masque, la vitesse, le balayage et les volumes,
dont le bloc 26 et toute naissance 27. Ne pas extrapoler le
ralentissement de 19/19 ; aucune pose ni prise n'a été rejouée.

## T2.2.171 : la prise sud de 19/20 atteint le contact

[`Map19SignQualificationTests`](../Alundra.Tests/Arcs/Map19SignQualificationTests.cs)
rejoue uniquement `(178,752,32)` sans bottes, avec au plus douze
ticks Haut, sans repositionnement, équipement ni injection.

Avant le pad, masque live `0x10041`, hauteur de pas 3. Le balayage
conservateur de douze pas entiers au plafond de `1.625 px/tick`
couvre `X=[168,189) × Y=[725.5,760) × Z=[32,64)`. Sur toute
cette empreinte, le sol effectif est plat à Z32 (hauteur brute 2,
normale verticale), praticable et de walkability `0x00`. La
propriété vaut `0x10` aux rangées 45–46 et `0x00` à la rangée 47.
Les sondes aux coins donnent la pente logique 0 et les bits
`0x1000`, repris par le héros dès le premier tick. Pas de bit
`0x08` : la force cible n'est pas réduite comme pour 19/19.
Le premier incrément vaut `0.8125 px`, puis la marche demande
`1.625 px/tick`.

Le panneau chargé est à `(180,728,32)` avec la boîte
`[170,190) × [722,736) × [32,60)`. La boîte du bloc 26,
collidable comme le panneau, garde `X=[216,240)` et `Y=[752,768)`.
Elle descend de `Z=[160,192)` au départ à `[152.5,184.5)` au
contact, puis `[141,173)` au recul, sans jamais entrer dans
l'empreinte. Aucun cœur 27 n'est présent au départ ni ne naît
durant la prise. La sonde est libre au départ et à l'affleurement ;
juste au-delà, elle ne trouve que le panneau.

**Premier arrêt : contact exclusif sans verrou au septième pas,
à `(178,743,32)`.** Les positions Y sont `751.1875`, `749.5625`,
`747.9375`, `746.3125`, `744.6875`, `743.0625`, puis `743`. Le
dernier mouvement transversal H2 applique `-0.0625 px` au lieu
des `-1.625 px` demandés. Aucun tick Haut de plus.

Carré exécute la seule paire F au tick 7, `0x0D @1312` puis
`0xFF @1315` (`F:130`, `Shared_S044_p0`, mode 0 sans rotation).
Le latch désigne 20 et le menu s'ouvre à l'échantillon 8 sous
`MenuOpen`, sans `MessageBox`. Directions courante et cible `0/0`,
contre `0x01` vers le héros. La fermeture rend le contrôle à 124 ;
le neutre à 125 conserve pose et latch. Bas à 126 recule jusqu'à
`Y=743.8125` et libère contact et latch sans rouvrir le menu.

**415 instructions** : aucune racine A, quatorze B, trois C
(`@1188/@1220/@1252`) et la seule paire F ci-dessus. Ni naissance,
effet de réservoir, écriture de cellule ou transition. Le bloc 26
passe par le test d'attaque `C @1258` mais pas par
`0x8B @1277` vers le cœur 27 ; les deux sites de naissance B ne
sont pas exercés non plus. `B @476` pose `G0x02BC` au tick 0, puis
`B @591` l'efface aux ticks 2, 4, 6, 123 et 125. Aux mêmes cinq
ticks `B @594` efface `G0x02BD` avant que `B @563` le pose :
**seul `G0x02BD` change au bilan**. Les flags temporaires et de
portail restent inchangés.

**Sept demandes audio dégradées** : au tick 0, `0xBD @252` pour
`0x39`, `0xBD @468` pour `0xD8`, puis `0xBF @471` pour `0xD8`
(mix `0/0`). Pour `0xD8`, le tick 2 demande `@610` (`0/0`)
puis `@630` (`2/2`), le tick 5 `@637` (`4/4`) et le tick 123
`@644` (`6/6`). Ce sont des demandes scriptées, pas du son rendu.
Les autres branches, dont le chemin de `B @572` mesuré pour
19/19, ne sont pas exercées par cette prise.

Build solution et **334 tests ciblés** sur la sélection de T2.2.170,
dont le banc autonome de sept pas, le différentiel 19/19, les
permanents 10/99 et 331/99 et les **dix exclusions** dont 19/20 et
358/12. Aucun port ni changement de production.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.172 : différentiel natif/legacy du panneau 20 de la carte 19

Deux vrais builds rejouent la prise de T2.2.171 depuis `(178,752,32)`
sans bottes. Leur seul écart de production est le tuple temporaire
`19/Entities/20/F:130 @1312 → Shared_S044` (`0x2C`, mode 0 sans
rotation). Avant tout masque, le test exige exactement
`0x0D Implemented @1312` puis `0xFF End @1315` au tick 7 en
legacy, et aucun opcode F en natif. Aucun autre acteur ne passe
en F et une seule ouverture de dialogue est observée. Seule la
paire prouvée côté legacy est retirée.

Les captures UTF-8 sont **identiques octet pour octet** :
**127 états** (échantillons 0–126) et **413 instructions ordonnées**
(415 avant masque en legacy). SHA-256 commun :
`4DC710D6657D7E230475ED8C816C271E0DDFEBAAD7A2EBC3C6CCF9923B88A339`.
La capture couvre notamment le sol des trois cellules balayées sous
`0x10041`, les acteurs et leurs volumes, le mouvement, les contacts,
le latch, le menu, les flags, les écritures et les transitions.

Concordent le contact exclusif à `Y=743`, le bloc 26 en descente
hors trajet et l'absence de naissance du cœur 27. Carré pose le
latch de 20 et ouvre `Shared_S044_p0` à 8 sous `MenuOpen` sans
`MessageBox` ; directions courante et cible `0/0`, contre `0x01`
vers le héros. La fermeture rend le contrôle à 124 et le recul
à 126 libère contact et latch. Aucun A, quatorze B, trois C, seul
`G0x02BD` change au bilan, sept demandes audio sont dégradées.
Ni autre F, naissance, effet de réservoir, écriture de cellule ou
transition. Les branches non prises ne sont pas couvertes.

### Rejouer le différentiel de 19/20

Cette procédure historique s'applique à `3466797b`. Sur la branche
actuelle, utiliser le [différentiel permanent de T2.2.173](#t22173--seul-le-f-du-panneau-20-de-la-carte-19-devient-natif).

Sur `3466797b`, reprendre `$export` et `$full` de la
[sélection de T2.2.169](#rejouer-le-différentiel-de-1919). Les
variables ne règlent que les assertions et captures du test,
pas le dispatch du build.

```powershell
$sign = 'FullyQualifiedName~Map19Sign20BoundedSouthApproach'
$legacy = [IO.Path]::GetTempFileName()
$native = [IO.Path]::GetTempFileName()
function Replay-Map19Sign20($expected, $filter, $capture) {
    dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    $argsTest = @('-e', "ALUNDRA_DIALOGUE_TEST_EXPORT=$export", '-e', "ALUNDRA_MAP19_SIGN20_EXPECT_NATIVE=$expected")
    if ($capture) { $argsTest += @('-e', "ALUNDRA_MAP19_SIGN20_CAPTURE=$capture") }
    dotnet test .\Alundra.Tests --no-build --filter $filter @argsTest --logger 'console;verbosity=detailed'
}
```

Exécuter `Replay-Map19Sign20 0 $sign $legacy`, ajouter la seule
ligne `(19, 20, 130) => (0x2c, ImmediateMenuMode, FaceHero: false),`
dans `Alundra/Events/EventProgramRunner.ImmediateLocalDialogues.cs`,
puis exécuter `Replay-Map19Sign20 1 $sign $native`. Vérifier que
les deux tests réussissent avant de comparer et supprimer les
captures locales sans les publier :

```powershell
if (!(Get-Item -LiteralPath $legacy).Length -or !(Get-Item -LiteralPath $native).Length) { throw 'Capture manquante' }
if (![System.Linq.Enumerable]::SequenceEqual[byte]([IO.File]::ReadAllBytes($legacy), [IO.File]::ReadAllBytes($native))) {
    throw 'Captures différentes'
}
Get-FileHash -LiteralPath $legacy, $native
Remove-Item -LiteralPath $legacy, $native
```

Retirer cette seule ligne et vérifier `git diff --exit-code 0e8cdf03 -- Alundra`.
`Replay-Map19Sign20 1 $full` reconstruit alors le build restauré :
**333 réussites et un seul échec**, la garde `Assert.Empty` native
de 19/20 sur la paire F du tick 7. `Replay-Map19Sign20 0 $full`
repasse les **334 tests**, dont le banc autonome de sept pas, les
permanents 19/19, 10/99 et 331/99 et les **dix exclusions** dont
19/20 et 358/12. Aucun port, changement de production ou nouveau
crochet de dispatch livré.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.173 : seul le F du panneau 20 de la carte 19 devient natif

Seul `19/Entities/20/F:130 @1312 → Shared_S044` rejoint le
sélecteur (`0x2C`, mode 0 sans rotation). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
donne **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **47 natifs sur 56**. Les **neuf exclusions** sont
exactement les tuples et opérandes de `ExportedEntryOutsideSharedMenuPortStaysInterpreted`.
Seul 19/20 en sort ; 358/12 et 372/8 restent interprétés.

[`Map19SignQualificationTests`](../Alundra.Tests/Arcs/Map19SignQualificationTests.cs)
conserve le banc autonome de sept pas et le différentiel 19/19.
Le banc 19/20 rejoue dans le même build la prise sud depuis
`(178,752,32)`, natif par défaut puis legacy via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)` avant
le premier tick. Le test exige `0x0D @1312` puis `0xFF @1315` au
tick 7 en legacy et l'absence de tout F en natif. Après retrait
de cette seule paire, il compare directement les **127 états**
(échantillons 0–126) et les **413 instructions ordonnées**, sans
variable de comparaison, fichier ni nouveau crochet.

Dans les deux modes, contact exclusif à `Y=743` au septième pas ;
le bloc 26 descend sans couper le trajet et le cœur 27 ne naît pas.
Carré pose le latch de 20 et ouvre `Shared_S044_p0` à 8 sous
`MenuOpen`, sans `MessageBox`. Directions courante et cible `0/0`,
contre `0x01` vers le héros. La fermeture rend le contrôle à 124
et le recul à 126 libère contact et latch. Aucun A, quatorze B,
trois C, seul `G0x02BD` change au bilan, sept demandes audio
dégradées ; ni autre F, naissance, effet de réservoir, écriture de
cellule ou transition.

Build solution et **333 tests ciblés** sur la sélection de T2.2.172,
dont les trois bancs de la carte 19, les permanents 10/99 et 331/99
et les neuf exclusions exactes.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

**Seul candidat suivant, borné statiquement et non rejoué :**
`372/Entities/8/F:133 @348 → Shared_S009` (`0D 09 00 FF`).
Le Coffre d’Anzes est un record activé et marqué pour le chargement,
sans autre racine que F. `XPos=14`, `YPos=14`, `Height=2` donnent
`(180,120,16)` avant ajustement runtime. La boîte exportée de
`23×15×15` centrée localement en `(-0.5,0.5,7.5)` donne une
empreinte théorique `[168,191) × [113,128) × [16,31)`.

Une seule prise proposée : `(178,144,16)` sans bottes, au plus
douze ticks Haut, arrêt au premier obstacle, verrou ou contact
exclusif. Avec le volume du héros des bancs précédents,
l'affleurement théorique est à `Y=135`. Pour un plafond de
`1.625 px/tick` à vérifier, l'empreinte conservatrice est
`X=[168,189) × Y=[117.5,152) × Z=[16,48)`, colonne 7, rangées
7–9. Hauteur brute 1, pente brute `0x04`, walkability et propriété
nulles sur ces trois cellules. Avant le pad, vérifier le masque,
le sol effectif, la vitesse, les volumes et les verrous, dont ceux
des voisins Jess (0), du bouquet (6) et des blocs (4 et 5).
Les sites `B:129 @46/@67/@69` et `C:129 @212` visent
respectivement 6/3/4 et 5, pas le coffre ; leurs branches et
leurs effets runtime ne sont pas établis. Aucun rejeu ni autre
port.

## T2.2.174 : la prise sud de 372/8 s'arrête au verrou de chargement

`Inoa372ChestQualificationTests.Map372Chest8BoundedSouthApproachStopsAtTheLoadingLock`
charge cette carte avec les prefabs et le vrai contrôleur, sans bottes,
depuis la seule pose `(178,144,16)`. Douze ticks Haut au plus, arrêt
au premier obstacle, verrou ou contact exclusif.

Avant le pad, masque live `0x10041`, hauteur de marche 3. Le sol
échantillonné sur tout le balayage est praticable et plat à Z16
(normale `UnitZ`, hauteur brute 1, walkability/propriété `0/0`) ;
la pente logique et les flags VRAM combinés aux coins sont nuls.
La demande initiale calculée est de `0.8125 px`, pour une vitesse
cible de `1.625 px/tick` non atteinte dans la prise. Le balayage
conservateur pour douze pas à la vitesse cible vaut
`X=[168,189) × Y=[117.5,152) × Z=[16,48)`, colonne 7, rangées 7–9.

| Volume live | X × Y × Z | Constat |
|---|---|---|
| Héros à la pose | `[168,189) × [137,152) × [16,48)` | Libre au départ. |
| Coffre 8 | `[168,191) × [113,128) × [16,31)` | Collidable ; son seul volume bloque la sonde juste au-delà de l'affleurement théorique à `Y=135`. |
| Jess 0 | `[194,214) × [129,143) × [16,48)` | Collidable, hors balayage avant et après le tick. |
| Bouquet 6 | `[192,216) × [144,160) × [32,48)` | Absent au départ ; seule naissance au tick 0, collidable et hors balayage. |
| Blocs 4 et 5 | Aucun | Absents aux deux relevés. |

Au premier pas (tick de trace 0, relevé 1), le déplacement H2
demandé de `-0.8125 px` s'applique en entier : le héros atteint
`(178,143.1875,16)`, à `8.1875 px` de l'affleurement. Aucun axe
n'est écourté et il n'y a pas de collision. Le script pose
`ControlLocked=0x04` pendant ce tick : c'est le premier arrêt.
Ni deuxième tick, ni Carré, ni autre pose, équipement ou injection.

La trace ordonnée se limite à six instructions du tick 0 :
`B:129 @40` (`0x30`, test de `G0x00E9` absent), `@45` (`0x10`,
verrouillage), `@46` (`0x2D`, naissance du bouquet 6), `@48` (`0x09`,
consigne de direction), `@50` (`0x0B`, attente de sortie du rayon),
puis `A:129 @36` (`0x00`, arrêt du programme du bouquet).
Les naissances de `B @67` (3), `B @69` (4) et `C @212` (5) ne
sont pas exercées. La trace ne contient aucun C, F ni demande audio
scriptée ; aucun effet actif, écriture de cellule, écart de flags
persistants, temporaires ou de portail, ni transition observés.

`F:133 @348/@351 → Shared_S009_p0` reste une cible statique :
pas de contact, de latch ni d'ouverture de menu dans ce banc. Les
directions du coffre à l'interaction (courante et vers le héros),
la fermeture, la reprise et le recul ne sont pas qualifiés.

Build solution et **334 tests ciblés** : ajouter
`FullyQualifiedName~Inoa372ChestQualificationTests` à la sélection
[de T2.2.169](#rejouer-le-différentiel-de-1919), puis lancer
`dotnet test .\Alundra.Tests --no-build --filter $full` avec
`ALUNDRA_DIALOGUE_TEST_EXPORT` sur l'export autorisé. Le banc
autonome de sept pas de 19/19, les permanents de 19/19 et 19/20
et les neuf exclusions exactes, dont 372/8 et 358/12, restent
inchangés. Aucun port.

**Recette en jeu en attente (🧪)** : accès depuis une vraie entrée,
rendus audio et visuel, branches actives, revisite et sauvegarde.

## T2.2.175 : continuation neutre de la carte 372

### Décodage avant rejeu

Le seul record `MapEvents` de l'export 372 couvre les cellules
`X=0..51`, `Y=0..59` et sélectionne `B:129 @40`. `RunMapEventsPass`
prend le héros comme acteur logique initial ; `B @46` crée le
bouquet sans changer cet acteur. `B @48` (`09 10`) oriente le héros
au nord. À `@50`, `0B 01 20 00` fixe l'animation cible à 1 à chaque
appel. `WalkUntilBeyondRadius` mémorise le X/Y de l'acteur au premier
appel et suspend. Ensuite, il avance si l'écart absolu tronqué sur
**l'un** des deux axes atteint 32 px : ni distance euclidienne, ni
chronomètre, ni attente d'une entrée au pad. Le verrou `0x04`
coupe la commande du joueur, pas `TickPlayer` : l'animation et la
direction scriptées continuent à produire du mouvement. Un contact
d'entité ne fait ni sortir de `@50` ni engager le détour de cellules.

Si le seuil était atteint, `B @54` mettrait l'animation à 0,
`@56` céderait un tick, puis `@57` poserait le temporaire `0x8000`.
La prochaine attente de `B` serait `@60` (`35 00 80`), qui ne
reprend que si ce flag est effacé. Jess prendrait alors la branche
`C @146 → @242`, avec quatre marches à seuil (`@244/@250/@256/@262`),
puis dialogue et attente de fermeture `@269/@272` avant d'effacer
le flag à `@273`.

Le déverrouillage final de `B` n'est pas la sortie de `@50`.
Après `@60`, la suite passe par `0x8001` (`B @64`, naissances
3/4 `@67/@69`, mouvement et attentes de `ForceAdjusted @75/@82`,
attente du flag clair `@88` ; branche de Jess `@151 → @212` avec
naissance 5 et effacement `@235`). Elle attend ensuite `0x8002`
clair à `B @95` (posé à `@92`, effacé par Jess `C @205` après
dialogue). Le propre dialogue de `B` et son attente de fermeture
`@101/@114` précèdent la pose de `G0x00E9 @124` et le
déverrouillage `0x11 @127`. Aucune de ces branches n'a été jouée.
Si `G0x00E9` est déjà posé à l'entrée, `B @40` va directement à
`@140`, sans prendre le verrou ; ce cas n'a pas été joué non plus.

### Borne observée

Le banc `Map372NeutralContinuationStallsAtTheSameRadiusWait` conserve
la pose `(178,144,16)` sans bottes, fait un seul tick Haut et poursuit
au pad neutre à 50 Hz. La vitesse cible de `1.625 px/tick` et le
seuil de 32 px permettent une borne d'observation de 24 ticks
en marche libre, pas une prédiction de durée sous collision.
Le banc du premier pas de T2.2.174 reste indépendant et inchangé.

| Échantillon | Y du héros | Mesure |
|---|---:|---|
| 1 | `143.1875` | `B @50` a mémorisé `(178,144)` **avant** le déplacement du tick 0. |
| 2–6 | `141.5625 → 135.0625` | Marche autonome au nord (`0x10`, animation 1), `1.625 px` par tick neutre. |
| 7 | `135` | Premier contact physique : le coffre 8 écourte H2 de `-1.625` à `-0.0625 px`. |
| 8 | `135` | Premier pas sans progrès : H2 demande `-1.625 px`, obtient `0`, même obstacle, `ForceAdjusted=1`, aucun détour. |

Arrêt à l'échantillon 8, sans autre tick : `B @50` rend encore
`0` sous verrou `0x04`. Le héros, toujours à X178 et Z16, a
parcouru 9 px depuis le centre mémorisé ; il manque donc 23 px
au seuil. Aucun latch, F ni menu : c'est un contact dû au script,
pas une interaction ou une reprise vers le coffre.

**59 instructions ordonnées** : 12 B (`@40/@45/@46/@48` puis
`@50` à chaque tick), un A (`@36`, arrêt du programme du bouquet)
et 46 C. Jess 0 reste à `(204,136,16)` : `C:129 @144` scrute
ses temporaires encore clairs (`@146/@151/@156/@161` puis retour
`@166` aux ticks 3, 5 et 7). Les records 1 et 2 attendent
respectivement `0x8004` à `C @280` et `0x8005` à `C @304`.
Le bouquet 6 est la seule naissance, au tick 0 ; immobile, il
exécute `C @328` au tick 1 puis reste sur la fin `@329`. Ni bloc
3/4/5 ni autre naissance. Aucun changement de flags persistants,
temporaires ou de portail, aucune écriture de cellule, aucun effet
actif ni transition. La trace ne contient aucune demande audio
scriptée ; sans lecteurs audio dans ce montage, les sons d'animation
et leur rendu ne sont pas qualifiés.

Build solution et **335 tests ciblés** sur la sélection de T2.2.174,
dont les deux bancs de la 372, les bancs 19/19 et 19/20 et les
neuf exclusions exactes dont 372/8 et 358/12. Aucun port.
**Recette en jeu en attente (🧪)** : aucune vraie entrée, dialogue,
suite active, restitution audio/visuelle, revisite ou sauvegarde
validés par cette prise.

## T2.2.176 : arrivées exportées de la carte 372

`Maps/world-index.json` et `AssetInfos.json` désignent le même
monde, `Maps\Inoa\Inoa (inner)-372\Inoa (inner)-372.world` ;
son `.tileMap` porte `MapId=MapIndex=372`. `AlundraGame.json`
démarre en 389 : le `PlayerStart` d'édition de 372 à
`(624,480,0)` n'est pas une provenance d'arrivée en jeu.

### Accès résolus et limites du relevé

Lecture des **483 `.tileMap` indexés**, **3 316 records** dans leurs
couches `Portals` (bornes `X1/Y1/X2/Y2`, pas les rectangles de
rendu). Parcours hors ligne des tables A–F sur les mêmes cartes
avec `EventEntryCensus.Read` et `EventProgramWalk.Walk`, comme
[pour G0x0038](#t22103--producteurs-et-consommateurs-de-g0x0038) :
17 577 parcours de racine, sans diagnostic de compagnon ou de
balayage. Parmi 331 sites `0x53` distincts par carte/PC, un seul
vise 372. Les deux provenances extérieures sont :

| Source | Destination demandée | Conditions établies statiquement |
|---|---|---|
| `371/Portals/9` | Cellule `(5,18,0)`, soit `(132,296,0)` avant ajustement au sol. | Rectangle d'une cellule `(30,26)`, sol brut à Z160 avec `walkability=0`, propriété `0x80` (sol de portail). `Flags=0x5001` : Haut tenu et orientation Haut, arrivée Haut (`0x10`, animation de chargement `0x36`). La prise au pad requiert les coins qualifiés sur le sol de portail, les commandes libres, les warps autorisés et un `DestMapId=372` résolu vers l'index 372. |
| `186/MapEvents/0/B:129 @68 → @113` | `53 74 01 05 12 01 00 00` : index 372, cellule `(5,18,1)`, soit `(132,296,16)`, effet et SFX 0. | Le B global attend `G0x00F7 @68`. Il efface les bits de sol `0x04/0x80` de `(30,26)` à `@72`, puis scrute la cellule `(30,26,10)` (`@80`), un déplacement ajusté (`@90`) et Haut tenu (`@94`). Sur cette branche, `@102` remappe l'ID 162 vers l'index 371, `@107` efface `G0x00CE` et `@110` pose `G0x00CF` avant la demande. Le warp doit être autorisé ; le `0x53` utilise l'index littéral et transporte l'animation et la direction courantes. `192/Entities/0/C:130 @52 → @188` pose `G0x00F7` après l'attente de fermeture `@184` sur sa branche ; le trajet de ce producteur jusqu'à la demande de 186 n'est pas établi. |

Quatre records nomment également 372, mais **partent déjà de 372** :

| Portail | Rectangle source | Cellules d'arrivée possibles avec table identité |
|---|---|---|
| 2 (`0xA007`) | `(37,50)..(37,51)` | `(13,50..51,0)` |
| 3 (`0xF007`) | `(14,50)..(14,51)` | `(40,50..51,0)` |
| 4 (`0xA007`) | `(10,21)..(10,22)` | `(36,22..23,0)` |
| 5 (`0xF007`) | `(39,22)..(39,23)` | `(11,21..22,0)` |

Ces cellules source ont le bit de trou `0x04` dans la walkability
exportée. Si les coins valident le trou à la hauteur live,
`PortalTrigger` n'exige ni touche ni orientation pour cette branche ;
les warps doivent rester autorisés. L'arrivée reprend le décalage
de rangée à l'intérieur du rectangle, avec direction Gauche pour
`0xA007`, Droite pour `0xF007`. Les sorties `372/Portals/0` et `1`
vers 371 ne sont pas des entrées supplémentaires : seul le retour à
`371 (30,26)` correspond à `371/Portals/9` ; à `(31,34)`,
`371/Portals/14` vise 258.

La table des ID est initialement identité ; aucun des 82 sites
décodés `0x38` ne nomme 372 comme ID à remapper ou comme index
cible. `0x52` dépend du portail sous le héros ; aucun de ses
38 sites décodés n'est en 371 ou 372. Les cibles dépendant d'un
état de session ou de sauvegarde (dont une reprise de sauvegarde),
les chemins hors frontières décodées, et les effets indirects non
résolus par le parcours ne sont pas établis. Le relevé n'est pas
une preuve d'absence de toute autre voie d'accès.

**`G0x00E9` à l'arrivée : inconnu pour les deux voies extérieures.**
Le relevé des opérandes de flag littéraux ne trouve ni test ni
écriture de ce bit sur leur prise. Il trouve les tests en 10 et 331
(`B:131 @653`) et, en 372, `B @40` (saut à `@140` si posé)
et `B @124` (pose du bit après la scène). Un accès géométrique
ne prouve donc ni le déclenchement de `@50`, ni une revisite.

### Une seule borne géométrique : arrivée scriptée depuis 186

Si `B @50` mémorise l'arrivée demandée `(132,296,16)`, son axe
nord atteint le seuil à `Y=264`. En reprenant la boîte du héros
déjà mesurée, le balayage de 32 px vaut
`X=[122,143) × Y=[257,304) × Z=[16,48)` : colonne 5, rangées
16–18. `AlundraCells` donne hauteur 1 (Z16), pente brute `0x04`
(type 0, plat), walkability `0` et aucune pile de mur
(`wall_tiles_offset=-1`) sur les trois cellules. Seule la rangée
18 a la propriété de portail `0x80`, à l'arrivée, face à la
sortie `372/Portals/0` qui exige Bas sur sol de portail.

Les boîtes X/Y calculées par `EntityRecordMapper` et les offsets et
tailles de `Data/sprite-records.json` n'intersectent le balayage
pour aucun des 17 records. Le bloc 3 partage la bande Y, mais à
`X=[216,240)` ; le record 2 partage la bande X, mais à
`Y=[641,655)`. Jess 0, le bouquet 6 et le coffre 8 restent hors
des deux bandes (`X≥168`, `Y<160`), y compris la naissance du
bouquet à sa pose exportée. Il n'y a pas d'obstacle statique
identifié sur ces 32 px, sans extrapoler aux volumes live.

Restent inconnus le chargement effectif, le masque et les contacts
live, le centre réellement mémorisé par `@50`, l'état des
scripts et du bit persistant, les mouvements, naissances ou
mutations ultérieurs et la levée du verrou. Rien n'a été rejoué.
Le blocage au coffre à `Y=135` ne concerne que la pose mesurée
`(178,144,16)` ; il ne démontre pas un blocage de l'entrée réelle.
Les deux bancs sont inchangés, comme les neuf exclusions, dont
372/8 et 358/12. **Recette en jeu en attente (🧪)** ; aucun port.

## T2.2.177 : destination de 186 jusqu'à la première attente B @60

`Map372DocumentedDestinationReachesFirstTemporaryFlagWait` reprend
uniquement `(132,296,16)`, la destination documentée de `186/B @113`,
dans un `ArcRun` neuf sans seed de flags. L'animation de reset
`0x36` et la direction 0 sont celles du montage, pas des valeurs
mesurées à la sortie de 186. **`G0x00E9` est clair ici ; son état
à l'arrivée réelle reste inconnu.** Ni le trajet depuis 186, ni la
demande consommée par `GameManager` ne sont exercés.

Avant le premier tick, masque live `0x10041`, hauteur de marche 3,
pas de bottes. Le balayage des 32 px est
`X=[122,143) × Y=[257,304) × Z=[16,48)` ; le contrôle de sol et de
volumes descend même jusqu'à `Y=252.125` pour couvrir le dépassement
du seuil et les deux ticks qui suivent. Dans toute cette bande, sol
marchable et plat à Z16 (`UnitZ`), hauteur brute 1, walkability 0 ;
la propriété `0x80` ne concerne que la rangée 18. Aucun volume
collidable ne recoupe la bande. Jess 0
(`[194,214) × [129,143) × [16,48)`) et le coffre 8
(`[168,191) × [113,128) × [16,31)`) sont hors trajet. Le bouquet
6 est absent au départ ; sa naissance donne un volume collidable
`[192,216) × [144,160) × [32,48)`, également hors trajet.

Le banc utilise exclusivement des ticks neutres à 50 Hz. Le jeu
d'animation de marche donne `0.8125 px` au premier pas puis
`1.625 px/tick`, valeurs vérifiées sur H2. Le budget de **23 ticks**
couvre le premier pas, vingt pas à la vitesse cible pour franchir
32 px, puis deux ticks pour sortir de `@50` et atteindre `@60`.
`B @50` suit le héros et mémorise `(132,296)` avant le premier
déplacement ; `B @48` l'oriente au nord (`0x10`) et `@50` lui
donne l'animation 1.

| Échantillon | Y du héros | B et mouvement |
|---|---:|---|
| 1 | `295.1875` | Verrou `0x04` et premier pas de `0.8125 px`. |
| 20 | `264.3125` | Seuil de 32 px encore à `0.3125 px`. |
| 21 | `262.6875` | Seuil dépassé (`33.3125 px` parcourus). |
| 22 | `261.875` | Tick 21 : `@50` rend 4, `@54` met l'animation à 0, `@56` cède le tick ; freinage de `0.8125 px`. |
| 23 | `261.875` | Tick 22 : `@57` pose `T0x8000`, puis `@60` rend 0 au premier appel. Aucun déplacement, verrou `0x04` maintenu ; arrêt du banc. |

La trace ordonnée compte **179 instructions : 30 B, un A et 148 C**.
Le bouquet 6 est la seule naissance (`B @46`, `A @36`, puis
`C @328/@329`). Jess 0 reste à `(204,136,16)` sur son cycle
de `C @144` : le dernier appel reste suspendu sur le délai, sans
atteindre le test de `T0x8000 @146` à cet échantillon. Les C
`@280/@304` restent en attente. Aucun bloc ne naît et aucun F
n'est exécuté. Seul `T0x8000` change ; aucune collision,
déviation, écriture de cellule, modification persistante ou de
portail, effet actif, demande audio scriptée ni transition.
Aucun latch ni dialogue. Le rendu audio et visuel, le réveil
de Jess, les relais suivants et le déverrouillage ne sont pas
qualifiés ; aucun tick au-delà de cette première suspension.

Build solution et **336 tests ciblés** sur la sélection de T2.2.174,
dont les deux bancs inchangés de `(178,144,16)` et les neuf
exclusions exactes, 372/8 et 358/12 inclus. **Recette en jeu en
attente (🧪)** ; aucun port.

## T2.2.178 : première marche de Jess après B @60

`Map372DocumentedDestinationBoundsJessFirstWestWalk` reprend les
23 ticks neutres de T2.2.177 sur la seule pose reconstruite
`(132,296,16)`, dans un `ArcRun` neuf sans seed. `G0x00E9` est clair
dans ce banc, pas nécessairement à la vraie arrivée. Le trajet depuis
186, l'animation et la direction d'arrivée réelles et la consommation
du warp par `GameManager` ne sont pas exercés.

Le C legacy de Jess (record 0, `C:129`, racine 144) commence par
`37 01` : première suspension, puis le compteur est comparé à 1
avant incrément. Tant que les bits temporaires `T0x8000` à `T0x8003`
sont clairs (`@146/@151/@156/@161`), `@166` ramène au délai.
Au tick 22, `B @57` pose `T0x8000`, mais `C @144` suspend encore.
Au tick 23, le délai rend 2 et `C @146` prend la branche de `0x60`
vers `@242`. `09 08` oriente Jess à l'ouest ; `0B 01 24 00`
à `@244` applique l'animation 1 et mémorise `(204,136)` au
premier appel. La marche rend 4 dès que l'écart absolu tronqué
sur X ou Y atteint au moins `0x24` (36 px) : ni délai fixe ni
entrée du pad.

Avant de dépasser l'échantillon 23, le contrôleur live de Jess
donne le masque `0x40` et une hauteur de marche de 3. La boîte
`[194,214) × [129,143) × [16,48)` balaie
`[156.5,214) × [129,143) × [16,48)` en incluant 1,5 px de
marge au-delà du seuil. Dans ce couloir, rangée 8, colonnes 5–8,
le sol est marchable, plat à Z16 (`UnitZ`), hauteur brute 1,
walkability et propriété 0. Aucun volume collidable ne le coupe :
le coffre 8 (`[168,191) × [113,128) × [16,31)`) et le bouquet 6
(`[192,216) × [144,160) × [32,48)`) laissent chacun 1 px en Y ;
le héros est à `(132,261.875,16)`.

L'animation 1 (vitesse 128, accélération 1, multiplicateur X
`-768`, Y nul) donne un premier pas de `0.75 px`, puis
`1.5 px/tick`. Le budget est de **27 ticks neutres à 50 Hz après
B @60** : un pour publier l'animation, 25 de mouvement
(`0.75 + 24 × 1.5 = 36.75 px`), un pour constater le seuil
avant la physique. Les numéros de tick de la trace partent de 0.

| Échantillon | Position de Jess | Trace et mouvement |
|---|---|---|
| 23 | `(204,136,16)` | `C @144` suspend encore ; première suspension de `B @60`. |
| 24 | `(204,136,16)` | Tick 23 : `C @146 → @242 → @244`, centre mémorisé ; aucun pas. |
| 25 | `(203.25,136,16)` | Premier pas de `0.75 px`, puis `1.5 px` par tick, sans obstacle ni déviation. |
| 48 | `(168.75,136,16)` | `35.25 px` parcourus, sous le seuil. |
| 49 | `(167.25,136,16)` | `36.75 px` parcourus ; le test n'a pas encore relu la position. |
| 50 | `(166.5,136.5,16)` | Au début du tick 49, `C @244` rend 4 à `(167.25,136,16)`. Dans le même appel, `@248` oriente au sud et `@250` mémorise ce nouveau centre et rend 0. La physique de ce tick ajoute `(-0.75,+0.5,0)` ; aucun tick suivant ni couloir sud qualifié. |

La trace complète compte **319 instructions : 57 B, un A et
261 C**, aucun F. `B @60` attend toujours l'effacement de
`T0x8000` ; `C @280/@304` attendent respectivement `T0x8004`
et `T0x8005`, et le bouquet reste sur `C @329`. Le héros reste
immobile, orienté au nord (`0x10`, animation 0) et sous verrou
`0x04`. Le bouquet 6 demeure la seule naissance. Seul `T0x8000`
change sur l'ensemble du banc ; aucun autre flag, portail, cellule
ou effet actif ne change. Aucun latch, dialogue, opcode audio ni
demande d'arrivée ou transition observée. Le tick de sortie ne
qualifie pas la marche suivante, le dialogue, les relais ou le
déverrouillage.

Build solution et **337 tests ciblés réussis**, dont les trois
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf
exclusions exactes (372/8 et 358/12 inclus). Aucun port ni
changement de production ; **recette en jeu en attente (🧪)**.

## T2.2.179 : première ouverture de Jess après les trois marches

`Map372DocumentedDestinationBoundsJessFirstDialogue` rejoue exactement
les 50 premiers échantillons de la seule reconstruction `(132,296,16)`
dans un `ArcRun` neuf sans seed. Le héros arrive sous le verrou `0x04`
à `(132,261.875,16)` ; Jess atteint `(166.5,136.5,16)` après le virage
de `C @248/@250`. `G0x00E9` est clair ici ; son état, l'animation et la
direction d'arrivée restent inconnus à la vraie entrée depuis 186.
Aucun trajet depuis 186 ni consommation d'un warp par `GameManager`.

Les trois `0B` gardent l'animation 1 et testent le même écart absolu
tronqué et inclusif sur X ou Y que `@244`. Le `09` précédent
fixe la direction. Le centre est mémorisé **avant** la physique du
premier appel. L'animation 1 (vitesse 128, accélération 1) donne
`+1 px/tick` en Y au sud (`0x00`, multiplicateur Y 512) et
`-1.5 px/tick` en X à l'ouest (`0x08`, multiplicateur X -768).
Chaque virage part de la force précédente : le premier tick du
nouveau segment applique `(-0.75,+0.5)` et le suivant atteint la
vitesse nominale sur le nouvel axe.

| C | Centre mémorisé | Direction / seuil | Budget après sa première suspension | Écart avant le prochain test et transition |
|---|---|---|---|---|
| `@250` | `(167.25,136)` | Sud, `0x50` = 80 px | `ceil((80-0.5)/1) + 1 = 81` ticks | Échantillon 130 : `(166.5,216.5,16)` ; au tick 130, `@250` rend 4, `@254/@256` tournent à l'ouest et suspendent. Échantillon 131 : `(165.75,217,16)`. |
| `@256` | `(166.5,216.5)` | Ouest, `0x24` = 36 px | `ceil((36-0.75)/1.5) + 1 = 25` ticks | Échantillon 155 : `(129.75,217,16)` ; au tick 155, `@256` rend 4, `@260/@262` tournent au sud et suspendent. Échantillon 156 : `(129,217.5,16)`. |
| `@262` | `(129.75,217)` | Sud, `0x10` = 16 px | `ceil((16-0.5)/1) + 1 = 17` ticks | Échantillon 172 : `(129,233.5,16)` ; au tick 172, `@262` rend 4, `1A 00 @266` demande l'arrêt et `00 @268` cède le tick. L'animation de marche encore validée ajoute 1 px à Y ; à l'échantillon 173 Jess est à `(129,234.5,16)`, animation 0. |

Avant chaque segment, le contrôleur live est vérifié (masque
`0x40`, hauteur de marche 3). Les enveloppes suivantes incluent
l'empreinte complète et le déplacement du tick de sortie, à
`Z=[16,48)` :

| Échantillon de départ | Enveloppe XY |
|---|---|
| 50 | `[155.75,176.5) × [129.5,224)` |
| 131 | `[119,175.75) × [210,224.5)` |
| 156 | `[119,139) × [210.5,241.5)` |

Dans chaque enveloppe, aucun volume collidable ni placement de mur
exporté. Le sol live est plat et marchable à Z16 (`UnitZ`), hauteur
brute 1, walkability et propriété 0. Tous les ticks mesurés ont
accompli leur déplacement demandé sans obstacle ni déviation. Le
budget total est **124 ticks neutres à 50 Hz après l'échantillon
50** (81 + 25 + 17 + 1 pour l'ouverture).

Au tick 173, `0D 80 01 @269` ouvre la boîte locale 0 (`M372_S000`,
première page vérifiée) en mode message pour Jess. Le compteur
d'ouverture augmente de 1 et `39 @272` suspend dans le même appel,
avant le relais `@273`. La boîte reste ouverte à l'échantillon
**174**, Jess au sud, immobile à `(129,234.5,16)`, et le héros
immobile au nord à `(132,261.875,16)`. Le contrôle passe de `0x04`
à `0x14` (`MessageBox` ajouté). Aucun tick suivant, fermeture,
autre page ou relais. Le son associé à l'ouverture n'a pas été
écouté ni mesuré.

La trace complète compte **946 instructions : 181 B, un A et
764 C**, aucun F. `B @60` attend toujours l'effacement de `T0x8000` ;
`C @280/@304` suspendent toujours et le bouquet 6 (seule naissance)
reste sur `C @329`. Seul `T0x8000` change ; aucune collision,
écriture de cellule, modification persistante ou de portail,
effet visuel actif, latch, demande d'arrivée ni transition.

Build solution et **338 tests ciblés réussis**, dont les quatre
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf exclusions
exactes (372/8 et 358/12 inclus). Aucun port ni changement de
production ; **recette en jeu en attente (🧪)**.

## T2.2.180 : fermeture du premier message de Jess et première attente B @75

`Map372DocumentedDestinationClosesJessMessageAndBoundsFirstRelay`
utilise le même rejeu et les mêmes assertions que le banc de
T2.2.179 jusqu'à l'échantillon 174 inclus. Seule la destination
`(132,296,16)` est reconstruite, dans un `ArcRun` neuf sans
seed ; le trajet depuis 186, son animation, sa direction et l'état
réel de `G0x00E9` restent non vérifiés.

Le nœud local `M372_S000` a deux pages (`p0/p1`), 217 jetons
dont quatre retours à la ligne, et aucun jeton de flag. Le
mode de fermeture 3 accepte le front de Carré ou le timer
de 360 passes une fois la frappe terminée. Le banc tient
Carré pendant la frappe et relâche puis réappuie aux attentes
de bouton via le pad réel, sans modifier la vitesse des ticks.
Il relâche pendant le glissement de sortie et revient au neutre.
La borne de 351 ticks après 174 compte une passe par jeton,
jusqu'à 18 par retour à la ligne ou changement de page, deux
glissements de 18 et huit passes pour les fronts et la fin de frappe.
Le directeur consomme le pad du tick précédent ; les deux
transitions suivantes sont attribuées à des fronts vérifiés, pas
au timer.

| Échantillon | Dialogue, slots et flags |
|---|---|
| 312 | Le front de Carré échantillonné à 311 livre la deuxième page, vérifiée dans l'asset local. `B @60` et `C @272` suspendent toujours. |
| 458 | Le front échantillonné à 457 déclenche la fermeture après la frappe ; la boîte glisse encore, donc `C @272` attend toujours. |
| 476 | La boîte est libérée et enlève `MessageBox` (`0x14 → 0x04`). B passe avant C et suspend encore à `@60` avec `T0x8000` posé. Puis `C @272` rend 1, `06 00 80 @273` efface `T0x8000` et `@276` ramène à `@144`, qui initialise son délai et suspend. |
| 477 | Au neutre, `35 00 80 @60` rend 3 car `T0x8000` est clair ; `00 @63` cède le tick. `C @144` suspend encore. |
| 478 | Au neutre, `05 01 80 @64` pose `T0x8001`, `2D 03 @67` et `2D 04 @69` font naître les blocs, `09 18 @71` oriente le héros à l'est et `1A 01 @73` demande la marche. `24 @75` suspend : il ne teste que `ForceAdjusted`, à 0, sans timeout ni test de distance. |

Au dernier tick, B exécute `@75` **avant** que Jess ne lise
`T0x8001` : `C @144/@146/@151 → @212` active le bloc 5, puis
`@214/@216` oriente Jess à l'est et mémorise le centre de la
marche suivante d'un seuil de 24 px. `@216` suspend au premier
appel. C'est l'effet du même tick, sans reprise de `@216`
ni pas de cette marche : l'animation de marche n'est que
publiée en fin de tick. Jess reste à `(129,234.5,16)`.

Le héros reste immobile à `(132,261.875,16)` jusqu'à
l'échantillon 477. Pour le seul tick restant, le masque live
`0x10041` et la hauteur de marche 3 donnent un sol plat à Z16
sur `[122,144.21875) × [254.875,269.875)`, sans volume
collidable avant ou après les naissances. Le premier pas
à l'est de `1.21875 px` est exécuté intégralement, sans
obstacle ni déviation. Arrêt à `(133.21875,261.875,16)`,
animation 1 et verrou résiduel `0x04`. Les trois nouveaux
blocs observés sont 3 `Normal` à `(228,264,16)`, 4 `Normal`
à `(204,168,16)` et 5 `Loaded` à `(180,88,16)` ; le
bouquet 6 demeure. Aucun tick de reprise de `B @75` ni suite
des relais.

La trace complète compte **2 480 instructions : 491 B,
un A et 1 988 C**, aucun F. `C @280/@304/@329` restent
sur leurs bornes. Aucun autre flag temporaire ou persistant,
portail ou cellule ne change ; aucun effet visuel actif,
latch, demande d'arrivée ou transition observée.

Build solution et **339 tests ciblés réussis**, dont les cinq
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf
exclusions exactes (372/8 et 358/12 inclus). Aucun port ni
changement de production ; **recette en jeu en attente (🧪)**.

## T2.2.181 : deux contacts du héros jusqu'à la première attente B @88

`Map372DocumentedDestinationBoundsFirstTwoHeroContacts` réutilise
les 478 échantillons et les assertions de T2.2.180, puis garde le
pad neutre à 50 Hz. Seule la destination `(132,296,16)` est
reconstruite, dans un `ArcRun` neuf sans seed ; cette mesure ne
rejoue ni le trajet depuis 186 ni l'arrivée consommée par
`GameManager`. `G0x00E9` est clair dans le banc, pas
nécessairement à la vraie entrée.

`24 @75` et `24 @82` lisent `ForceAdjusted` avant la physique :
un axe demandé mais sans aucun progrès fait rendre 1 au contrôle
suivant ; un pas raccourci mais non nul ne suffit pas. `@76`
oriente au nord (animation 1 conservée), `37 05 @78` suspend
d'abord puis compare le compteur précédent à 5. `@80` retire
le bloc 3 ; au retour de `@82`, `@83` demande l'animation 0,
`@85` retire le bloc 4 et `@87` cède le tick. `35 01 80 @88`
attend l'effacement de `T0x8001`.

Le masque live du héros est `0x10041`, celui de Jess `0x40` ;
hauteur de marche 3 pour les deux. Le sol live est plat et
marchable à Z16 sur les bandes précontrôlées, sans volume
collidable inattendu :

| Acteur / segment | Balayage XY avant la marche (Z `[16,48)`) | Vitesse et borne |
|---|---|---|
| Héros, est | `[123.21875,218.4375) × [254.875,269.875)` ; le bloc 3 commence à X216 et arrête l'ancre à X205. | `2.4375 px/tick` après le demi-pas du tick précédent ; 30 pas au plus pour parvenir au contact, puis un pas annulé. |
| Héros, virage puis nord | Résidu H1 : `[195,217.21875) × [254.875,269.875)`, encore face au bloc 3. H2 : `[195,216) × [174.375,269.875)`, jusqu'au bloc 4 qui finit à Y176, en incluant la marge pour le freinage après son retrait. | H1 demandé `+1.21875`, annulé ; H2 `-0.8125` puis `-1.625 px/tick`. Après le demi-pas, au plus 49 pas pour toucher à Y183, un pas annulé, puis deux ticks jusqu'à `@88`. |
| Jess, est | `[119,163.75) × [227.5,241.5)` ; `C @216` suit le centre `(129,234.5)` et teste un seuil inclusif de 24 px. | `+0.75 px`, puis `+1.5 px/tick` ; un demi-pas, 16 pas et un tick de lecture du seuil. |
| Jess, virage puis nord | H1 `[143.75,164.5) × [227.5,241.5)` ; H2 `[144.5,164.5) × [161,241.5)` après déplacement de H1. La cellule surélevée à l'ouest de X144 n'est pas balayée au nord. | À la sortie de `@216`, H1 fait `+0.75`, H2 `-0.5` ; ensuite `-1 px/tick` jusqu'à la borne de B seulement. `@220` oriente au nord et `@222` attend `ForceAdjusted`. |

| Échantillon | Observation |
|---|---|
| 496 | `C @216` rend 4 après `24.75 px` vers l'est ; `@222` suspend. Après le virage du même tick, Jess est à `(154.5,234,16)`. |
| 508–509 | H1 demande `+2.4375 px` ; le bloc 3 réduit le premier pas à `+1.09375 px` puis annule le suivant. `ForceAdjusted` passe de 0 à 1 à X205. |
| 510 | `B @75` rend 1. Le bloc 3 annule encore le résidu est de `+1.21875 px`, mais le premier demi-pas nord de `-0.8125 px` s'effectue à X205. `@78` suspend. |
| 516 | `B @78` rend 2, `@80` retire le bloc 3, `@82` suspend. La marche nord continue. |
| 559–560 | H2 demande `-1.625 px` ; le bloc 4 réduit le premier pas à `-0.0625 px` puis annule le suivant. `ForceAdjusted` passe de 0 à 1 à Y183. |
| 561 | `B @82` rend 1, `@83` demande l'arrêt et `@85` retire le bloc 4. Le freinage de `-0.8125 px` est libre ; `@87` cède le tick. |
| 562 | Première suspension de `B @88`, sans reprise. Héros à `(205,182.1875,16)`, nord, animation 0, immobile sous `0x04`. Jess à `(154.5,168,16)`, nord, animation 1, `C @222` toujours suspendu sans ajustement ; aucune suite de sa marche ou des relais n'est qualifiée. |

Le budget de **84 ticks neutres** depuis l'échantillon 478
couvre ces deux contacts, le virage et le freinage. Chaque
contact est confirmé par le propriétaire du rapport H1/H2
et par `XCollisionEntity`. Les blocs 3 et 4 sont retirés,
le bloc 5 et le bouquet 6 restent `Normal` ; aucune naissance.
La trace complète compte **2 909 instructions : 582 B,
un A et 2 326 C**, aucun F. B précède C, et
`C @280/@304/@329` restent à leurs bornes. Aucun flag ne
change dans cette extension (`T0x8001` reste posé), ni
portail ou cellule ; aucun effet visuel actif, latch, dialogue,
demande d'arrivée ou transition observés.

Build solution et **340 tests ciblés réussis**, dont les six
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf
exclusions exactes (372/8 et 358/12 inclus). Aucun port ni
changement de production ; **recette en jeu en attente (🧪)**.

## T2.2.182 : contact de Jess et première attente B @95

`Map372DocumentedDestinationBoundsJessSecondFlagRelay` rejoue
les 562 échantillons et les assertions de T2.2.181 avant de
continuer au neutre à 50 Hz. Le banc reconstruit uniquement
`(132,296,16)` dans un `ArcRun` neuf sans seed ; ni le trajet
depuis 186, ni la consommation de cette arrivée par
`GameManager`, ni les flags à la vraie entrée ne sont validés.

`24 @222` lit `ForceAdjusted` avant la physique. `09 18 @223`
oriente Jess à l'est ; `0B 01 30 00 @225` mémorise le centre
`(154.5,135)`, demande l'animation 1 et attend un déplacement
absolu tronqué d'au moins 48 px sur un axe. À la sortie,
`@229` demande l'arrêt, `@231` oriente au sud, `@233` marque
le bloc 5 pour destruction, `@235` efface `T0x8001` et `@238`
revient de 94 octets vers l'attente `@144`. Côté carte,
`35 01 80 @88` attend l'effacement ; `@91` cède le tick,
`05 02 80 @92` pose `T0x8002` et `35 02 80 @95` attend son
effacement. Dans le même tick, C atteint `0D 81 01 @201`
(message local `M372_S001`, mode 1), puis suspend à `39 @204`.

Le balayage nord de Jess couvre `X [144.5,164.5)`, `Y [127,175)`
et `Z [16,48)`. Avec le masque `0x40` et une hauteur de marche
de 3, le sol à Z16 est praticable ; au nord de Y128, la marche
à Z32 (hauteur brute 2, marchabilité brute 1) reste autorisée
par le masque mais trop haute de 16 px. Le bloc 5 est hors
du balayage ; aucun volume d'acteur ne le recoupe. À `-1 px/tick`,
le budget nord est de 33 pas jusqu'à Y135, un pas annulé et
un tick de lecture de la garde. Le test vérifie les volumes
et le sol live avant chaque déplacement, H1 puis H2.

Le demi-pas du virage vaut `+0.75 px` sur X ; le cap est donne
`1.5 px/tick` en X. Le résidu nord annulé sur le virage entraîne
la navigation automatique de `@225` au tick suivant, sans
injection : la grille live donne les centres `(156,136)`,
`(180,136)`, `(204,136)`, `(228,136)`. Le banc contrôle les
caps `0x17–0x19`, avec une vitesse cible est d'au moins
`1.470703125 px/tick` et une composante Y d'au plus
`0.1953125 px/tick` en valeur absolue. La borne est de 34 pas
après le demi-pas (accélération par demi-écart comprise),
puis lecture du seuil et jusqu'à deux ticks de relais.

| Échantillon | Observation |
|---|---|
| 595–596 | La boîte atteint le bord Y128 à l'ancre Y135 ; H2 demande ensuite `-1 px` et avance de 0. Le rapport H2 est écourté sans propriétaire d'entité et `XCollisionEntity` reste nul : le ressaut est la cause de `ForceAdjusted = 1`. |
| 597 | B attend encore. `C @222` rend 1, `@223` tourne à l'est et `@225` suspend. H1 fait `+0.75 px` ; sur le même ressaut, H2 demande `-0.5 px` et avance de 0, maintenant `ForceAdjusted = 1`. |
| 598 | `@225` reste suspendu et engage son chemin de grille live ; aucun nouvel ajustement physique. |
| 630 | B voit toujours `T0x8001`. C franchit le seuil est, rend 4 à `@225`, marque le bloc 5 `FlagToDestroy` et efface `T0x8001`. `@144` suspend ; le pas résiduel du virage vers le sud est libre. |
| 631 | `B @88` rend 3 puis `@91` cède. Le bloc 5 est recyclé avant C, qui reste suspendu à `@144`. |
| 632 | B pose `T0x8002` puis suspend pour la première fois à `@95`. Après B, `C @144` rend 2, `@146/@151` avancent et `@156` saute à `@201`. La première page `line:M372_S001_p0` est ouverte, `@204` suspend. Aucun tick de reprise ou de fermeture ; les trois autres pages ne sont pas jouées. |

Après ces **70 ticks neutres**, le héros reste immobile au nord
à `(205,182.1875,16)` et Jess est à
`(203.97802734375,135.646484375,16)`, immobile au sud.
Verrou final `0x14` (contrôle `0x04`, message `0x10`).
Le bouquet 6 reste présent ; pas d'autre naissance ou retrait.
`C @280/@304/@329` restent suspendus. La trace complète contient
**3 274 instructions : un A, 654 B et 2 619 C**, aucun F.
Aucune mutation de flag persistant, de portail ou de cellule,
aucun effet visuel actif, latch, départ ou arrivée en attente
observés.

Build solution et **341 tests ciblés réussis**, dont les sept
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf
exclusions exactes (372/8 et 358/12 inclus). Aucun port ni
changement de production ; **recette en jeu en attente (🧪)**.

## T2.2.183 : quatre pages de Jess et première attente B @114

`Map372DocumentedDestinationClosesJessFourPagesAndBoundsMapDialogue`
rejoue les 632 échantillons de T2.2.182 dans le même ordre.
Le banc reconstruit uniquement `(132,296,16)` dans un `ArcRun`
neuf sans seed ; il ne valide ni le trajet depuis 186, ni la
consommation de l'arrivée par `GameManager`, ni les flags à cette
vraie entrée.

Les quatre pages `line:M372_S001_p0` à `p3` sont comparées à
l'asset local et leurs glyphes comptés pendant la frappe. Le
pad tient Carré pendant la frappe et le relâche avant de
produire un nouveau front à chaque attente ; la boîte lit le
front du tick précédent. La cadence reste d'un tick réel
de `0.02 s` par échantillon, au plus un glyphe par tick.
Le budget par page provient du nombre de jetons, avec une
marge de 18 ticks par saut de ligne et un défilement d'entrée,
18 ticks de glissement à l'ouverture et quatre ticks de marge
pour terminer la frappe et accepter le front. Aucun jeton de
flag ni aucune attente interne de curseur n'est présent dans
ces lignes ; les trois attentes intermédiaires sont les
curseurs ajoutés par la boîte entre les pages.

| Page | Glyphes | Premier glyphe | Prête (curseur ou frappe terminée) | Front Carré | Front consommé |
|---|---:|---:|---:|---:|---:|
| `p0` | 66 | 651 | 719 | 721 | 722 |
| `p1` | 73 | 731 | 840 | 842 | 843 |
| `p2` | 76 | 852 | 964 | 966 | 967 |
| `p3` | 52 | 976 | 1064 | 1066 | 1067 |

| Échantillon | Observation |
|---|---|
| 1067–1084 | Le front de 1066 lance le glissement de fermeture, puis le pad reste neutre. Pendant le glissement, `B @95` attend `T0x8002` et `C @204` attend la boîte ; verrou `0x14` maintenu. |
| 1085 | Après les 18 ticks de glissement, la boîte libère le bit message. B s'exécute avant C et suspend encore à `@95`. `C @204` rend 1 ; `06 02 80 @205` efface `T0x8002`, puis `@208` revient à `@144`. Verrou résiduel `0x04`. |
| 1086 | Au neutre, `B @95` rend 3, puis `@98` cède le tick. C reste en `@144`, sans réouverture. |
| 1087 | `A6 00 @99` demande l'arrêt BGM (pas de voix active après l'opcode, flag de réinitialisation clair). `0D 85 01 @101` ouvre `M372_S005` en mode 1, première page `line:M372_S005_p0` sur deux. `50 04 @104` réserve la fermeture au script ; `B9 0B @106` demande la piste XA 11 mais est tracé `UnknownSkipped` : aucun démarrage XA qualifié. `@108` cède le tick ; chez Jess, les quatre tests de flags échouent et `@166` reboucle sur `@144`. |
| 1088 | `BA @109` rend un résultat de 0 (pas de chargement CD dans cette implémentation) : `03 FE FF @110` ne reprend pas la boucle. `51 @113` arme la fermeture scriptée, puis `39 @114` suspend pour la première fois. C reste en `@144`. `M372_S005` est encore en glissement d'ouverture sous `0x14` ; aucun tick suivant, aucune frappe ou fermeture de ce message. |

Sur l'extension de **456 ticks**, aucun opcode ne demande de
marche et les deux contrôleurs ne demandent aucun pas H1/H2 :
le héros reste au nord à `(205,182.1875,16)` et Jess au sud à
`(203.97802734375,135.646484375,16)`, tous deux en animation 0.
Aucun balayage de déplacement supplémentaire n'est requis.
Les blocs 3/4/5 restent absents, le bouquet 6 et les autres
entités sont inchangés. Aucun effet visuel actif, changement
de flag persistant, de portail ou de cellule, latch
d'interaction ou transition observés. La trace complète compte
**5 571 instructions : un A, 1 118 B, 4 452 C**, aucun F ;
`C @280/@304/@329` restent suspendus.

Build solution et **342 tests ciblés réussis**, dont les huit
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf
exclusions exactes (372/8 et 358/12 inclus). Aucun port ni
changement de production ; **recette en jeu en attente (🧪)**.

## T2.2.184 : fermeture scriptée et retour du contrôle en 372

`Map372DocumentedDestinationBoundsScriptCloseAndControlReturn`
rejoue les 1088 échantillons de T2.2.183 avant d'avancer
au-delà de `B @114`. Il reconstruit uniquement `(132,296,16)`
dans un `ArcRun` neuf sans seed : ni le trajet depuis 186,
ni la consommation de cette arrivée par `GameManager`, ni
l'état des flags à la vraie entrée ne sont testés.

`50 04 @104` n'autorise ni le timer ni le bouton à fermer la
boîte. `51 @113` arme la demande scriptée ; la boîte ne la
consomme qu'après la frappe de la dernière page. Le curseur
ajouté entre les pages reste indépendant de ce masque :
son front de Carré appelle la page suivante, pas la fermeture.
`39 @114` suspend tant que la boîte est active, y compris
pendant son glissement de sortie.

Le banc compare les deux pages `line:M372_S005_p0` et `p1`
à l'asset local. À 50 Hz au neutre, deux glyphes sont espacés
d'au moins quatre ticks. Le budget par page compte quatre
ticks par jeton temporisé ou curseur/fin, huit pour un jeton
lent, jusqu'à 18 par saut de ligne ou défilement d'entrée,
et les marges du glissement et du front. Aucun jeton de flag
ni attente interne de curseur n'est présent dans ces lignes.
Sur les **199 ticks** de l'extension, un seul n'est pas neutre :
le front Carré à 1163, après avoir constaté le curseur de la
première page et compté ses 14 glyphes. Aucun appui pour
accélérer la frappe, le défilement ou la fermeture.

| Échantillon | Observation |
|---|---|
| 1106–1164 | Premier glyphe de `p0` à 1106 ; curseur à 1162 après 14 glyphes. Carré à 1163, consommé à 1164 pour ouvrir `p1`. Le dialogue reste ouvert sous `0x14`. |
| 1168–1265 | Premier glyphe de `p1` à 1168 ; frappe terminée à 1264 après 24 glyphes. À 1265, au neutre, la boîte consomme la demande de `@113` et lance le glissement de sortie. |
| 1283 | Après 18 ticks de glissement, le dialogue libère son bit avant B. `B @114` rend 1 sous le verrou résiduel `0x04`, puis `A5 @115` s'exécute. `2E 06 @116` marque le bouquet 6 et rend un résultat de 1 ; `82 4A @118` donne l'objet `0x4A` (bouquet, compteur 0 → 1) et rend un résultat de 1. `@120` cède ; le bouquet est recyclé avant C et `C @329` ne tourne plus. |
| 1284–1286 | `@121/@122/@123` cèdent chacun un tick. `G0x00E9` reste clair et le verrou `0x04` reste posé. |
| 1287 | `05 E9 00 @124` pose `G0x00E9` alors que le contrôle est encore verrouillé. `11 @127` libère le contrôle (`0x00`) et `@128` cède. C tourne ensuite dans le même tick. Arrêt sans échantillon ni mouvement suivant. |

`A5` est bien exécuté avec un index BGM de 0 ; aucune voix
BGM active, aucun reset en attente ni fondu armé avant ou
après. C'est l'état du banc, pas une écoute en jeu : la demande
XA 11 à `B9 @106` reste `UnknownSkipped` dans le rejeu.
Le héros reste au nord à `(205,182.1875,16)` et Jess au sud
à `(203.97802734375,135.646484375,16)`, immobiles en animation 0 ;
aucun pas H1/H2 n'est demandé. Les blocs 3/4/5 restent absents ;
aucune autre naissance ou disparition. Aucun flag temporaire,
portail ou cellule ne change ; aucun effet visuel actif,
latch d'interaction ou transition observés. B précède C et
`C @280/@304` restent suspendus. La trace complète compte
**7 167 instructions : un A, 1 323 B et 5 843 C**, aucun F.
Le coffre 372/8 et tout trajet après le retour du contrôle
restent hors borne.

Build solution et **343 tests ciblés réussis**, dont les neuf
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf
exclusions exactes (372/8 et 358/12 inclus). Aucun port ni
changement de production ; **recette en jeu en attente (🧪)**.

## T2.2.185 : premier contact sud avec le coffre 8 après déverrouillage

`Map372DocumentedDestinationBoundsSouthChestContactAfterControlReturn`
rejoue les 1287 échantillons de T2.2.184 : `G0x00E9` est posé et
le contrôle rendu. Il conserve le même monde et le héros à
`(205,182.1875,16)` sans repositionnement. Seule l'arrivée
`(132,296,16)` est reconstruite sans seed ; ni le trajet depuis
186, ni la consommation de cette arrivée par `GameManager`,
ni les flags à la vraie entrée ne sont testés.

Un seul itinéraire est précontrôlé avant le pad : **Gauche,
puis Haut**. Le masque live est `0x10041` sans bottes, hauteur
de marche 3. Sur chaque balayage complet, le sol est praticable
et plat à Z16, normale `UnitZ`, hauteur brute 1, marchabilité
et propriété brutes `0/0`. Aucun portail dans les cellules
traversées par l'ancre (colonnes 7–8, rangées 8–11). Les
balayages sont revérifiés avant chaque appel au pad, H1 puis H2.

| Segment | Balayage XY (Z `[16,48)`) | Justification et budget |
|---|---|---|
| Ouest, cap `0x08` | `[169.40625,216) × [175.1875,190.1875)` | Aller d'abord à X≤180 en restant au sud de Jess et du coffre. Un demi-pas de `-1.21875 px` puis dix pas de `-2.4375 px` : X=179.40625. |
| Virage vers le nord, cap `0x10` | H1 `[168.1875,190.40625) × [175.1875,190.1875)` | Le résidu ouest de `-1.21875 px` place le héros à X=178.1875, avec toute sa largeur sous le coffre et à l'ouest de Jess. H2 commence au même tick par `-0.8125 px`. |
| Nord jusqu'au coffre | `[168.1875,189.1875) × [128,190.1875)` jusqu'à affleurement ; dernière requête jusqu'à Y=127.25 pour le bord de la boîte | Au plus 30 ticks nord, virage compris : un demi-pas, 28 pas libres de `-1.625 px` et une requête qui chevauche exclusivement le coffre. |

Jess reste à `(203.97802734375,135.646484375,16)`, orienté au
sud, avec une boîte `[193.97802734375,213.97802734375) ×
[128.646484375,142.646484375) × [16,48)`. Sa boîte reste à
**4.79052734375 px** à l'est du bord droit du héros sur
le segment nord. Le coffre 8 reste à `[168,191) × [113,128)
× [16,31)` et exige le bouton pour son F. À l'affleurement
`Y=135` la sonde de mouvement ne rencontre rien ; à la
destination demandée `Y=134.25`, elle ne trouve que le
coffre 8. Aucun autre volume ne recoupe les balayages.

| Échantillon | Observation |
|---|---|
| 1288 | Premier pas Gauche entier, héros à `(203.78125,182.1875,16)`. Aucun contact ni verrou. |
| 1298–1299 | Héros à X=179.40625 après les onze ticks Gauche ; au premier tick Haut, virage et résidu donnent `(178.1875,181.375,16)`. |
| 1327 | Dernier pas entier : `(178.1875,135.875,16)`. |
| 1328 | **Premier contact exclusif avec 8** : H2 demande `-1.625 px` et applique `-0.875 px` jusqu'à `(178.1875,135,16)`. H1 ne demande rien ; le propriétaire H2 et `XCollisionEntity` désignent le coffre. Le pas est partiel, donc `ForceAdjusted` reste 0. Arrêt sans autre tick, Carré, latch ou F. |

Sur ces **41 ticks à 50 Hz**, B précède C : `@129–@139`
cèdent successivement un tick, puis `FF @140` termine la
passe sans autre effet. Jess reste dans sa boucle d'attente
`C @144` et les voisins en `C @280/@304`. La trace complète
compte **7 451 instructions : un A, 1 364 B et 6 086 C**,
aucun F. Le contrôle reste à `0x00`, le dialogue est fermé,
les flags persistants/temporaires, l'inventaire, les entités,
les portails et les cellules sont stables. Aucun effet
visuel actif ni transition ; BGM et fondu inactifs, et la
marche sur pente 0 n'a pas d'identifiant de bruit de pas.
Aucun nouveau saut d'opcode (le XA du rejeu reste sauté).
`F:133 @348/@351 → Shared_S009_p0` reste une cible statique :
ni interaction ni suite du contact n'est testée.

Build solution et **344 tests ciblés réussis**, dont les dix
bancs 372 précédents, les bancs 19/19 et 19/20 et les neuf
exclusions exactes (372/8 et 358/12 inclus). Aucun port ni
changement de production ; **recette en jeu en attente (🧪)**.

## T2.2.186 : menu du coffre 8 et libération du latch

`Map372DocumentedDestinationBoundsChestMenuAndLatchRelease`
rejoue à l'identique les 1328 échantillons de T2.2.185, sans seed de
flags, depuis la seule reconstruction `(132,296,16)`. Même visite,
même monde, aucun repositionnement. Le héros fait face au nord
(`0x10`) à `(178.1875,135,16)`, contrôle `0x00` et contact H2
exclusif avec 8. Le coffre exige le bouton ; le seul front de Carré
hors menu est donc justifié. Le coffre est à `(180,120,16)` :
directions actuelle, cible et calculée vers le héros égales à `0x00`.
La pose ne permet pas de distinguer visuellement une rotation ;
le F ne contient pas d'opcode de rotation.

| Échantillon | Observation à 50 Hz |
|---|---|
| 1329 | Carré : `B FF @140`, puis C (`@144` prend la passe longue, voisins `@280/@304`), puis `F:133 @348` (`0D 09 00`) et fin `FF @351`. L'activation est consommée une fois. Le latch conserve l'identité du coffre, les deux positions et la direction `0x10` du héros, même après disparition du contact. Le menu (`0x08`, pas la `MessageBox` `0x10`) ouvre `Shared_S009_p0`, une page sans choix, masque de fermeture 3. |
| 1330–1455 | Aucun A/B/C/F. Carré est tenu pour la frappe : premier glyphe à 1348, frappe complète à 1455. Aucun front de changement de page. |
| 1456–1458 | Relâchement à 1456, nouveau front à 1457, consommé par la boîte à 1458 : début de fermeture avant la minuterie de 360 ticks. Aucun nouveau F. |
| 1459–1476 | Pad neutre pendant les 18 ticks de sortie. Au dernier, le contrôle repasse à `0x00` ; `B @140`, puis C (`@144` court, `@280/@304`) reprennent. Héros immobile face au nord, plus de contact, latch toujours présent. |
| 1477 | Un seul pas Bas, direction `0x00` : H1 nul, H2 demande et applique `+0.8125 px` sans obstacle. Héros à `(178.1875,135.8125,16)` ; latch nul. `B @140`, puis C (passe longue et voisins), pas de F. **Arrêt au premier échantillon de libération.** |

La borne de frappe et de demande de fermeture est de 184 ticks
après ouverture : 18 de glissement, 108 jetons (105 glyphes, deux
sauts de ligne, un marqueur voix `-1`), jusqu'à trois défilements de
`10+8` ticks et quatre ticks de marge pour le front et sa lecture.
La fermeture débute à +129, sans accélérer le temps. Avant Bas, tout
le balayage du recul est vérifié : sol plat à Z=16, masque `0x10041`,
marche 3, aucun volume recoupé. Le bord sud du coffre touche seulement
le bord nord du héros avant le recul. Jess reste à
`(203.97802734375,135.646484375,16)`.

Trace complète : un A, 1 367 B, 6 107 C et deux instructions F
(un seul appel). Les flags persistants et temporaires ne changent
pas (`G0x00E9` posé, `T0x8000`–`T0x8003` éteints), le bouquet
`0x4A` reste à un exemplaire ; aucune écriture de cellule, modification
de l'inventaire ou des entités, effet visuel actif, ni transition.
BGM `(0, false, false, false)` inchangé (index, voix, reset, fondu).
Le code de la boîte prévoit les SFX 6 et 7 à l'ouverture et à la
fermeture ; le banc n'a pas de lecteur SFX et ne vérifie pas leur
rendu. Pas de nouvel opcode sauté : `B9 @106` du rejeu reste sauté,
donc pas de lecture XA qualifiée.

Build solution et **345 tests ciblés réussis**, dont les onze bancs
372 précédents, les bancs 19/19 et 19/20 et les neuf exclusions
exactes, dont 372/8 et 358/12. Aucun port ni changement de production.
Ni revisite, ni vraie entrée depuis 186 (trajet, consommation par
`GameManager`, flags d'entrée) ne sont exercées ;
**recette en jeu en attente (🧪)**.

## T2.2.187 : différentiel natif/legacy du coffre 8 de la carte 372

Deux vrais builds rejouent les 1477 échantillons de la même visite
reconstruite depuis `(132,296,16)`, sans seed ni repositionnement.
Le seul écart de production entre builds est le tuple temporaire
`372/Entities/8/F:133 @348 → Shared_S009` (`0x09`, mode 0,
`FaceHero: false`). Le banc utilise le dispatch normal dans les
deux builds ; `ALUNDRA_MAP372_CHEST8_EXPECT_NATIVE` change la garde,
pas le dispatch.

Avant le masque, le legacy doit exécuter exactement
`0x0D Implemented @348` et `0xFF End @351` (tailles 3 et 0) au
tick de trace **1328**, échantillon **1329**. Le natif ne doit
émettre aucune instruction F. Aucun autre acteur ne passe en F
et il n'y a qu'une ouverture du menu du coffre. Après retrait
de la seule paire prouvée côté legacy, les captures sont
**identiques octet pour octet** : **1 478 états** (échantillons
0–1477) et **7 475 instructions ordonnées** (7 477 avant masque en
legacy, dont 1 A, 1 367 B, 6 107 C et 2 F). SHA-256 commun :
`C747DD0255A2BFF6D7E4D5B5474F8E67AF79CAB8DF15E0C61F4BB2D309E0D01C`.

La comparaison couvre les états relevés tout au long de la scène,
dont les acteurs et leurs programmes, les relais `T0x8001` et
`T0x8002`, les dialogues et leurs phases, les contacts, le pad et
les verrous, les flags, l'inventaire, les écritures de cellules,
les portails, les effets et l'état BGM. Concordent `G0x00E9` et le
bouquet `0x4A` à un exemplaire, le retour du contrôle à 1287, les
onze ticks Gauche puis trente Haut, le contact exclusif à 1328,
le latch et le menu `0x08` sans `MessageBox` à 1329, la
fermeture à 1476 et le recul à 1477 à `(178.1875,135.8125,16)`.
Les directions du coffre et vers le héros valent toutes deux
0 : ce trajet ne prouve rien hors axe. La vérification statique
du F (`0D 09 00 FF`) ne montre aucun opcode de rotation.

### Rejouer le différentiel de 372/8

Cette procédure est historique et s'applique à `04426723`. Sur la
branche actuelle, utiliser le [différentiel permanent de T2.2.188](#t22188--seul-le-f-du-coffre-8-de-la-carte-372-devient-natif).

Pointer `ALUNDRA_DIALOGUE_TEST_EXPORT` sur l'export autorisé, en
lecture seule. Sans tuple, exécuter le bloc avec `0` et un chemin
temporaire `$legacy`. Ajouter uniquement
`(372, 8, 133) => (0x09, ImmediateMenuMode, FaceHero: false),`
dans `EventProgramRunner.ImmediateLocalDialogues.cs`, puis
réexécuter le bloc avec `1` et un second chemin `$native`.

```powershell
function Capture-Map372Chest8($expected, $path) {
    $env:ALUNDRA_MAP372_CHEST8_EXPECT_NATIVE = $expected
    $env:ALUNDRA_MAP372_CHEST8_CAPTURE = $path
    dotnet build .\alundra-casaengine-project-converter.slnx --no-restore --nologo -v:q
    if ($LASTEXITCODE) { throw 'Compilation échouée' }
    dotnet test .\Alundra.Tests --no-build --no-restore `
        --filter 'FullyQualifiedName~Map372DocumentedDestinationChest8DispatchCapture'
    if ($LASTEXITCODE) { throw 'Garde de dispatch échouée' }
}
# Après les deux captures, comparer les fichiers sans les afficher :
[System.Linq.Enumerable]::SequenceEqual[byte](
    [IO.File]::ReadAllBytes($legacy), [IO.File]::ReadAllBytes($native))
```

Retirer le tuple et reconstruire. Dans la sélection ciblée,
forcer la garde à `1` sans chemin de capture : seule la garde
372/8 doit échouer sur la paire legacy. Remettre ensuite la garde
à `0` (ou retirer la variable) et relancer.

Après retrait du tuple, le build réussit et la sélection forcée
donne **un seul échec** : la garde native 372/8 retrouve bien
`@348/@351` au tick 1328. Avec l'attente legacy, **346 tests
ciblés réussissent**, dont les douze bancs 372 précédents, les
permanents 19/19 et 19/20 et les neuf exclusions exactes.
Aucun tuple ni crochet de production ne reste ; 372/8 et 358/12
restent exclus. La vraie entrée depuis 186, le rendu XA (`B9 @106`
reste sauté) et la **recette en jeu (🧪)** restent hors preuve.

## T2.2.188 : seul le F du coffre 8 de la carte 372 devient natif

Seul `372/Entities/8/F:133 @348 → Shared_S009` rejoint le sélecteur
(`0x09`, mode 0, `FaceHero: false`). Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
donne **483 cartes lisibles**, sans diagnostic de compagnon ou de
balayage, et **48 natifs sur 56**. Seul 372/8 quitte les huit
exclusions exactes : leurs tuples et opérandes concordent avec
`ExportedEntryOutsideSharedMenuPortStaysInterpreted`, dont 358/12.
La garde positive `ExportedEntryMap372ChestSharedMenuMatchesLegacy`
couvre le coffre désormais natif.

`Map372DocumentedDestinationChest8NativeMatchesLegacyThroughTheRetreat`
rejoue deux fois la visite reconstruite `(132,296,16)` sans seed
dans un seul build : natif par défaut et legacy via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)` avant
le premier tick. Sans variable de comparaison, fichier ni nouveau
crochet, le test prouve exactement `0x0D @348` et `0xFF @351`
au tick 1328 (échantillon 1329) en legacy et l'absence de F en
natif. Il compare ensuite les **1 478 états** octet pour octet
et les **7 475 instructions ordonnées**, tailles comprises, après
retrait de cette seule paire. Le compteur d'ouvertures est mesuré
depuis l'arrivée de chaque visite ; la géométrie des rangées est
comparée quand la boîte les dessine, pas sur les valeurs résiduelles
d'une visite précédente.

Concordent la scène et ses relais, `G0x00E9`, le bouquet `0x4A`
à un exemplaire et le retour du contrôle à 1287. Le trajet
Gauche puis Haut reproduit le contact exclusif à 1328, puis
Carré met le latch et ouvre le menu `0x08`, pas la `MessageBox`.
Le menu se ferme à 1476 ; un seul pas Bas libère le latch à
1477, à `(178.1875,135.8125,16)`. Direction du coffre et direction
vers le héros toutes deux à 0 : l'absence de rotation est établie
statiquement (`0D 09 00 FF`), pas par une prise hors axe.

Build solution et **346 tests ciblés réussis**, dont les douze
bancs 372 antérieurs, les permanents 19/19 et 19/20 et les huit
exclusions. **Recette en jeu en attente (🧪)** : vraie arrivée
depuis 186, audio et XA (`B9 @106` sauté), rendu visuel, autres
branches, revisite et sauvegarde/rechargement.

**Seul candidat suivant, borné statiquement :** `358/Entities/12/F:131
@440 → Shared_S009` (`0D 09 00 FF`), toujours exclu. Pour une
éventuelle comparaison limitée à la prise sud locale, partir de
`(180,136,16)` : le rectangle exporté `(168,96,24,16)` borde les
cellules `(7,8)` et `(7,7)` à Z=16 et `walkability=0` ; `(7,6)`
est à Z=80 avec `walkability=65`. Garder la borne de T2.2.100 de
18 ticks Haut au plus, arrêt au premier contact exclusif, obstacle
ou verrou. Distinguer les B `@52/@168` et les F voisins `@424/@432` ;
ne pas étendre cette pose locale à la scène derrière `G0x0038` ni
à l'arrivée depuis 220. Aucun rejeu ni activation de ce candidat
dans ce lot.

## T2.2.189 : différentiel local natif/legacy du coffre 12 de la carte 358

`Map358SouthChest12DispatchCapture` reprend la seule prise sud de
[T2.2.101](#t22101--première-prise-legacy-du-coffre-12-de-la-carte-358)
bornée en T2.2.100, depuis `(180,136,16)`. Pas de seed de `G0x0038`,
de deuxième pose ni de passage par 357/1. Les deux vrais builds
diffèrent uniquement par l'ajout temporaire de
`358/Entities/12/F:131 @440 → Shared_S009` (`0x09`, mode 0,
`FaceHero: false`).

Avant le pad, le banc vérifie le balayage complet des deux
pas demandés (borne inférieure Y=126.5625 de la boîte balayée,
X dans `[170,191)`), sol plat Z=16, masque `0x10041`, marche 3.
Le volume live de 12 (`[168,191) × [113,128) × [16,31)`) est
seul dans le balayage, qui est libre jusqu'à l'affleurement
`Y=135`. Le dernier pas entier demandé irait à `Y=133.5625`,
où la sonde ne trouve que 12. La borne géométrique est donc
de deux ticks sur les 18 autorisés ; aucun mouvement au-delà
de cette borne n'est tenté. Le recul est aussi précontrôlé.

| Échantillon | Observation commune |
|---|---|
| 1 | Haut : `(180,135.1875,16)`, sans contact. |
| 2 | Haut : H2 applique `-0.1875 px` sur `-1.625 px` jusqu'à `(180,135,16)`, contact exclusif avec 12, aucun latch ni verrou. |
| 3 | Un seul Carré hors menu. Le latch mémorise le coffre, les positions et la direction nord du héros. `Shared_S009_p0` ouvre un menu `0x08`, distinct de `MessageBox`, une page sans choix. |
| 150–151 | Fermeture à 150, puis un échantillon neutre : contrôle libre, latch encore présent. |
| 152 | Un pas Bas applique `+0.8125 px` sans obstacle et libère le latch à `(180,135.8125,16)`. Arrêt. |

Avant tout masque, le legacy doit exécuter exactement
`0x0D Implemented @440` et `0xFF End @443` (tailles 3 et 0,
tick de trace **2**, échantillon **3**) et le natif ne doit
émettre aucune instruction F. Aucun autre acteur ne passe en F
et il n'y a qu'une ouverture. Directions actuelle, cible et
vers le héros égales à 0 à la prise : `0D 09 00 FF` établit
statiquement l'absence de rotation, pas une preuve hors axe.

Après retrait de cette seule paire legacy, **153 états**
(échantillons 0–152) et **11 instructions ordonnées** (13
avant masque en legacy) sont identiques octet pour octet.
SHA-256 commun :
`533FEDF48353A35726D7CC192CE39787E757A0B54C63AE55E5716EF0D805B964`.
Le B global part de `@168`, saute de `@175` à `@306` hors
zone, puis ne fait que terminer ; `@306` est mesuré aux ticks
0, 1, 2, 149, 150 et 151. Le B local `@52`, les F voisins
`@424/@432` et les C ne partent pas. `A @36/@43/@48` est
inchangé et les records 1/2 restent absents. Aucune variation
de flags ou d'inventaire, écriture de cellule, transition
ni effet actif ; BGM et fondu inactifs, sans lecteur SFX dans
le banc.

Pour reproduire, poser `ALUNDRA_DIALOGUE_TEST_EXPORT` sur
l'export en lecture seule et cibler uniquement
`FullyQualifiedName~Map358SouthChest12DispatchCapture`.
Construire la solution sans le tuple puis lancer le test avec
`ALUNDRA_MAP358_CHEST12_EXPECT_NATIVE=0` et un chemin temporaire
`ALUNDRA_MAP358_CHEST12_CAPTURE`. Ajouter uniquement
`(358, 12, 131) => (0x09, ImmediateMenuMode, FaceHero: false),`
dans `EventProgramRunner.ImmediateLocalDialogues.cs`, reconstruire
et capturer avec `ALUNDRA_MAP358_CHEST12_EXPECT_NATIVE=1` dans
un second fichier. Comparer leurs octets sans afficher les
captures. Les variables ne pilotent que la garde et la capture,
pas le dispatch. Retirer le tuple, reconstruire et supprimer la
variable de capture avant de lancer les régressions avec la garde
forcée à `1`, puis avec l'attente legacy (`0`).

Après retrait du tuple, la garde native forcée 358/12 échoue
seule sur la paire legacy `@440/@443` du tick 2 (367 autres tests
réussis). Avec l'attente legacy, build et **368 tests ciblés**
réussissent, dont les bancs de route 358, le permanent 372/8 et
les huit exclusions. Le sélecteur conserve 48 natifs sur 56.

Cette parité locale ne justifie pas une activation : 358/12
reste exclu. La vraie entrée depuis 220, la scène liée à
`G0x0038`, le portail 357/1, la revisite, la sauvegarde et le
rendu audio/visuel restent hors de ce différentiel (**🧪**).

## T2.2.190 : quatre coffres exclus comparés sur export

Relevé sans exécution des cartes : census du traducteur, racines et branches
des `.events.json`, `Portals` et zones de chargement des `.tmj`,
`AlundraCells` des `.tileMap`, prefab et métadonnées Yarn. Les **483 cartes**
sont lisibles, sans diagnostic de compagnon ou de balayage. Le
[rapprochement des corps F et du sélecteur](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **48/56 natifs**, avec les huit exclusions de
`ExportedEntryOutsideSharedMenuPortStaysInterpreted` inchangées. Cette
garde vérifie le dispatch et les octets, pas l'arrivée ni les collisions.

| Record | Racine F locale et corps exact | Autre racine du coffre |
|---|---|---|
| `249/Entities/6` | `F:131 @480`, `0D 09 00 FF` → `Shared_S009` | Aucune |
| `253/Entities/7` | `F:131 @320`, `0D 09 00 FF` → `Shared_S009` | Aucune |
| `298/Entities/9` | `F:136 @1652`, `0D 02 00 FF` → `Shared_S002` | `A:133 @108`, `1A 02 FF` |
| `302/Entities/9` | `F:136 @688`, `0D 02 00 FF` → `Shared_S002` | `A:133 @116`, `1A 02 FF` |

`Shared.yarn` et `Shared.dialogue` ont une page pour chacun des deux nœuds,
sans commande ni choix Yarn. Chaque F est en mode 0, sans opcode de
rotation, écriture de flag ni attribution d'objet. Sur 298/302, A fixe
l'animation cible à 2, pas l'orientation. Les quatre records de sprite 227
(`Coffre d’Anzes`, prefab `4b0a376b-d8d0-5916-8c3e-779e91d4da05`) ont
`IsEnabled=1`, `SpriteDirection=0x40`, une zone de chargement couvrant
`(0,0)..(51,59)` et `Contents=0`. Aucun site de naissance ou de
réaffectation A–F recensé ne vise le coffre lui-même. Les données de
record `(14,14,2)` donnent l'ancre brute `(180,120,16)` par
`EntityRecordMapper`, pas le rectangle d'édition `(168,96,24,16)`.
La boîte du prefab `23×15×15`, centrée en `(-0.5,0.5,7.5)`, donne
`[168,191) × [113,128) × [16,31)` avant ajustement au sol. Ni cette boîte
ni `Contents=0` ne prouvent les états live du contrôleur ou de l'inventaire.

### Dépendances et preuves antérieures

- **249/6 — scène sur le corridor.** `MapEvents/1 B:130 @140` couvre
  `(0,6)..(19,29)`, donc l'arrivée nord et le coffre. Selon `G0x01E5`,
  `G0x01E0`, `G0x01E1`, il peut terminer, déplacer Jess (0) et activer
  puis déplacer le voisin 1, ou activer 5 (`@177`), poser `G0x01E0` et
  verrouiller le héros (`@198/@201`). La scène active 3 (`@286`) et crée
  2 par `0x8B @277`; 5 porte `A:129 @32` et `C:129 @452` (positionnement
  relatif). Elle enchaîne les dialogues locaux `0x180..0x185` selon les
  branches, puis pose `G0x01E0/G0x01E1` et rend le contrôle
  (`@371/@374/@378`). Les F voisins 0/1 portent `0x183/0x186`,
  distincts de `0x09`. `B:131 @380` et `B:132 @388` dépendent aussi de
  `G0x01E0`; `B:129 @40`, à l'est, couvre l'arrivée scriptée, verrouille
  à `@50`, ouvre `0x0E4` et remappe `0x00A2` vers 248 à `@128`.
  T2.2.32 constate la naissance du **record 1**, pas du coffre 6.
  Le modèle des `0x24` signale l'attente `@296` du bloc 2 sans position
  déductible. Rien ne qualifie un trajet qui traverse cette scène.
- **253/7 — verrou de chargement déjà identifié.** `MapEvents/0 B:129 @28`
  couvre le même rectangle nord-ouest. Si `G0x0047` est clair, `@33`
  verrouille, `@34/36/38/40` activent 2/3/4/5 et `@57/59/61`
  détruisent 3/4/5. Le local `0x8000` lance `Entities/2 C:131 @264`
  (dialogues `0x180/0x181`), qui relaie via `0x8001` à
  `Entities/0 C:129 @172`; ses deux signaux `0x8003/0x8002` libèrent
  les attentes B avant l'écriture `G0x0047 @81` et le retour du
  contrôle `@84`. Les F voisins 0/1 déclenchent `0x800A/0x800B`;
  leurs C ouvrent `0x183/0x184`. À l'est, `MapEvents/1 B:130 @88`
  est un autre verrou sous `G0x06AA`, avec `0x084` et restitution du
  contrôle à `@169`. T2.2.119 avait déjà écarté l'approche sud pour
  ce verrou; les `0x24 @51/@56` en B et `@213/@229` en C sont des
  résultats du modèle, pas une scène rejouée. Le `0x53` entrant
  arrive à l'est et ne justifie pas un départ au sud du coffre.
  Depuis, [T2.2.205](#t22205--premier-retour-du-contrôle-sur-253-et-approche-statique-du-coffre)
  mesure la libération de B sur l'arrivée reconstruite, pas sur
  un vrai chargement, et ne joue aucun trajet jusqu'au coffre.
- **298/9 — boutique avec B globaux.** Les records 3/4/5 sont
  chargeables sans naissance; 6/8 ont le bit `0x40` clair.
  `MapEvents/1..4 B:130..133 @196/320/448/576` surveillent des zones
  et un état de sol d'entité, puis peuvent verrouiller, relayer
  `0x81F4/0x8064`, ouvrir des dialogues de choix et recréer 3/4/5/6
  (`@247/371/499/627`). Ces acteurs et 8 partagent `A:131 @88`
  (`0x41`, slot sprite A) et `C:132 @1540`, qui réassigne le C sprite
  (`@1556`) puis efface le C local (`@1559`). `B:134 @724` peut
  modifier la propriété de `(5,46)` (`@1157`), choisir une sortie via
  `G0x00C9..G0x00E0` et `G0x0586`, ou ouvrir `0x191/0x182` avant
  destruction de 8 et pose de `G0x0587`; `B:136 @1256` agit aussi
  sur `(5,46)`. `B:135 @1248` et `B:137 @1300` remettent 8 ou 6
  en jeu si `G0x0587` ou `G0x02C4` est clair. Les F de 0/1/2
  écrivent `0x8000/0x8001`; les C de 1/2 peuvent verrouiller et
  ouvrir `0x181/0x180`. Le B local `@112` est à l'est
  (`G0x06A5`, dialogue `0x083`); celui du sud-ouest `@1308` copie
  des cellules vers `(8,30)`. Le
  [recensement boutique](plan-e20-annexe/e20-g2c1-disc/shop/report-main.md)
  traite les articles, pas un trajet vers le coffre qui observe ces
  B concurrents et leurs effets.
- **302/9 — cadeaux au sud, pas de verrou nord identifié.** Les B
  `@120/128/136/156/196` activent respectivement 3/4/5/8/6 si
  `G0x06F6/G0x06F7/G0x06F8/G0x0587/G0x02C4` sont clairs. Ces
  records ont `0x40` clair, `A:131 @96` (décalage X de −2) et des
  couples C/F propres, sauf F de 8 partagé avec 0. Leurs F relaient
  `0x8007/0x8004/0x800A/0x8002/0x800B`; leurs C attendent ces
  flags avant dialogues et remises, puis écrivent le G correspondant
  et détruisent leur acteur en cas de succès. 8/6 peuvent verrouiller
  et ouvrir `0x183/0x184` avec choix et XA; 3/4/5 ont les dialogues
  `0x080/0x081/0x082`. `B:136 @164` ne sort vers 301 (`@186`)
  que depuis la zone sud `(5,46,1)` avec Bas et le prédicat de
  collision. `B:138 @204` copie vers `(8,30)` depuis la zone
  sud-ouest `(0,37)..(18,59)`, hors du trajet nord. Le
  [relevé de `0x82`](plan-e19-g3d-annexe/discovery/verify/verify.md)
  couvre le don de 6, pas le coffre. Le modèle
  [`0x24`](census-0x24-waits.md) classe `298 @1356` et `302 @252`
  dormants dans ses racines; ce n'est pas une mesure de la visite.

### Arrivées vérifiables statiquement

Les portails entrants non internes `248/0 → 249`, `252/0 → 253`,
`297/0 → 298`, `301/0 → 302` partent de `(30,26)` vers `(5,18,0)`.
`297/1 → 298` et `301/1 → 302` partent de `(31,34)` vers `(5,46,0)`.
Les cases source ont la propriété `0x80`; les portails monocellules
ont `Flags=0x5001` (Haut à la prise et orientation d'arrivée d'indice 1).
`WarpDirector` centre les destinations à `(132,296,0)` et `(132,744,0)`
si la table d'ID résout la carte attendue. Ces coordonnées sont celles
de la demande de warp, pas le Z stabilisé du héros. Les portails
internes ne prouvent pas une première entrée.

Sur les racines locales exportées suivies, les `0x53` entrants sont
`138/Entities/2 C:130 @1093` et `198/MapEvents/1 B:130 @332` vers
249 à `(39,8,3)` → `(948,136,48)`, `248/MapEvents/6 B:135 @478`
vers 253 à `(38,9,2)` → `(924,152,32)`, et
`361/MapEvents/0 B:129 @457` vers 302 à `(38,10,2)` → `(924,168,32)`.
Aucun vers 298 dans ce relevé. Ces destinations sont des **indices**
internes, indépendants du remappage des portails. Le relais de 248
attend `0x8065`, verrouille et remappe `0x00A2 → 252`; celui de 361
pose notamment `G0x00E0` et remappe `0x00A2 → 301`. Un site de bytecode
ne prouve ni son déclenchement dans une partie ni son état d'arrivée.

### Seul candidat de qualification future : 302/9 par l'entrée nord

L'export permet de proposer un départ **sur la carte source** : ancre
du portail `301/0`, centre de `(30,26)` à `(732,424,160)` d'après
la hauteur brute 10, pente `0x04`, walkability `0`, propriété `0x80`,
sans pile de mur. Cela ne prétend pas reconstituer la progression
jusqu'à 301. Dans un futur banc headless legacy, charger 301 avec les
prefabs et le contrôleur réels, sans bottes, seed de flag ni remappage
forcé. Avant le pad, vérifier le sol et les volumes au centre,
`IsWarpDisabled=false`, contrôle libre, bit de portail combiné
`0x8000` et table lue telle quelle (`302 → 302`). Laisser les B de
301 vivre, dont les effets de `B:132`
près de l'entrée; `B:133` a ses sondes en `(20,18)` et `(5,45)`, pas
sur `301/0`. Utiliser Haut au plus huit ticks, arrêter dès la prise
ou à la sortie de la case sans warp. Laisser au plus 300 ticks
neutres pour la transition et la stabilisation : exiger le vrai
passage `301/0 → 302`, la pose demandée `(132,296,0)` et mesurer la
pose stabilisée, attendue à Z16 d'après la hauteur brute 1. Pas de
chargement direct de secours. Le portail retour `302/0` demande Bas
sur cette case, non Haut.

Après l'arrivée, vérifier le contrôle, la fin de transition, le
masque de marche, les appuis et les volumes live; relever sans les
modifier les flags, les naissances de chargement et `A @116`.
Seul corridor, au plus **240 ticks de déplacement** : Haut dans la
colonne 5, de Y296 vers Y `[201,206]`, Droite jusqu'à X `[178,181)`,
puis Haut dans la colonne 7 jusqu'au contact sud. Les cellules balayées
avec l'empreinte du héros des bancs précédents (`[X−10,X+11)`,
`[Y−7,Y+8)`, hauteur 32, à confirmer live) restent dans la colonne 5
rangées 12–18, les colonnes 5–7 rangées 12–13, puis la colonne 7
rangées 7–13. L'export donne hauteur brute 1, pente `0x04`, walkability
`0`, sans pile de mur; seule la case d'arrivée a la propriété
`0x80`. À Z16, le balayage doit couvrir Z `[16,48)` et l'affleurement
théorique avec le coffre est vers Y135. Les ancres des acteurs
conditionnels 3/4/5/6/8 (`Y632..696`, même après leur A) et du
voisin 0 (`Y680`) sont loin de ce corridor; cela ne remplace ni
l'inventaire des volumes actifs ni leur balayage pendant la visite.

Arrêt au premier écart de pose ou de sol, sortie du corridor, volume
non résolu, obstacle, verrou, autre transition ou prise concurrente,
ou à Y130 sans contact exclusif. Si le contact et le latch désignent
uniquement 9, observer sur Carré `F @688/@691` en legacy et
`Shared_S002`, fermer au pad (au plus 600 ticks), puis vérifier en
reculant au plus huit ticks que le latch se libère sans réouverture.
Ce parcours relierait le portail nord, le A du coffre et la prise F
dans la même visite, en laissant les B de naissance agir selon leur
état réel.
Il n'établirait ni l'entrée scénarisée depuis 361, ni les autres
branches, revisite, sauvegarde ou rendu. Aucun rejeu, port ou autre
candidat proposé dans ce lot.

## T2.2.191 : le portail nord de 301 demande 302

**Limite du harnais.** `ArcRun.OneFrame` appelle le vrai `World.Update`
puis `WorldProxy.Update` : le contrôleur et `WarpDirector` tournent, mais
pas `GameManager.UpdateWorld`. `SaveScreenTestWorlds.WorldWithUIView`
installe un `GameManager` non initialisé pour porter la vue; `ArcRun`
monte les couches de la carte source et sert les prefabs sans textures
GPU. Les [tests de départ](../Alundra.Tests/Transitions/WarpDepartureTests.cs)
peuvent atteindre `SetWorldToLoad` et lire le nom en attente; les
[tests d'arrivée](../Alundra.Tests/Transitions/WarpArrivalTests.cs)
consomment un record via `InitializeWithWorld` sur une destination montée
séparément. Aucun de ces montages ne relie ces deux étapes au chargement
de l'export par `GameManager.UpdateWorld`. Ce dernier charge une copie
du `.world` depuis le catalogue puis appelle `World.LoadContent` :
contexte physique, références, contrôleurs et chargement des textures du
tileset sont requis. Une initialisation manuelle de 302 ne testerait
pas ce chemin; elle n'a pas été utilisée.

Le [banc source](../Alundra.Tests/Arcs/Inoa301PortalQualificationTests.cs)
charge seulement 301, avec ses prefabs et le vrai contrôleur. La seule
pose est le centre exporté de `301/0`, `(732,424,160)`, sans record
d'arrivée injecté, bottes, flag ni remappage. Au tick neutre initial
(échantillon 1), la pose ne bouge pas. Le héros est appuyé; son volume
logique est `[722,743) × [417,432) × [160,192)` et la sonde ne trouve
pas de volume bloquant. Sous toute l'empreinte avant le pad : plan à
Z160, normale `UnitZ`, hauteur brute 10, walkability 0, propriété
`0x80`, masque `0x10041`, marche 3. OR et AND valent `0x8000`,
sans bit de trou. Contrôle et warp libres, aucun latch ni acteur autre
que le héros; le portail `0x5001` requiert Haut et la table résout
`302 → 302`.

Les racines B observées sont `@24/28/32/36/56`. `A2 @36/@44` crée au
tick de trace 0 deux effets du record 0, à `(732,424,160 + 1/65536)`
et `(756,552,128 + 1/65536)`. L'effet à l'ancre n'est pas un volume
bloquant. `B @56` boucle sur ses sondes, sans atteindre le dialogue
`@97`. Aucun verrou, autre warp scripté, naissance d'acteur ni
changement des flags globaux/locaux ou de la table d'ID.

| Échantillon | Pad | Héros et demande |
|---|---|---|
| 2 | Haut 1 | `(732,423.1875,160)`, orientation d'indice 1, AND `0x8000`; pas de demande ni de mouvement tronqué. |
| 3 | Haut 2 | `(732,423,160)`, AND `0x8000`; le bord nord tronque H2 de `−1.625` à `−0.1875`, sans objet heurté. Au même tick, le journal confirme le départ par `301/0` vers 302 et `WarpDirector` arme la demande. Arrêt immédiat, sans troisième tick Haut. |

Le record **en attente dans `WarpDirector`** est
`(302,132,296,0,animation 0x36,direction 0x10,effet 0)`; le chemin
`Maps\Inoa\Inoa (inner, destroyed)-302\Inoa (inner, destroyed)-302.world`
est résolu et le fondu n'est pas stabilisé; le banc s'arrête avant
`GameManager.SetWorldToLoad`. Pas de fenêtre de 300 ticks après la prise : ni
consommation par le moteur, ni Z, direction, animation, flags ou
naissances **observés sur 302**. La pose d'arrivée, le trajet vers le
coffre et la recette en jeu restent hors preuve (**🧪**).

Build solution réussi et **386 tests ciblés** en succès : le nouveau
banc, `PortalDetectionTests`, `WarpDepartureTests`, `WarpArrivalTests`,
`ImmediateLocalDialogueTests` (dont les huit exclusions), les routes
`Inoa221GateQualificationTests` et les bancs 358/372. Le premier passage
avait 19 échecs de résolution d'export des tests départ/arrivée qui
ignorent `ALUNDRA_DIALOGUE_TEST_EXPORT`. Le même filtre est passé avec une
jonction temporaire `alundra-project` dans le dossier du binaire,
supprimée ensuite; l'export n'a pas été modifié.

## T2.2.192 : premier segment nord de 302 sur arrivée reconstruite

Le [banc 301/0](../Alundra.Tests/Arcs/Inoa301PortalQualificationTests.cs)
reste intact. Le [banc de 302](../Alundra.Tests/Arcs/Inoa302NorthArrivalQualificationTests.cs)
est un `ArcRun` distinct : il dépose uniquement le record documenté
`(132,296,0,0x36,0x10)` avant l'adoption du pion. Aucun pad partagé avec
301, aucune consommation par `GameManager`, aucun état de flags
hérité d'une partie, aucun objet ni remappage injecté. Le harnais
initialise ses singletons et son RNG, saute l'inventaire de nouvelle
partie via le record d'arrivée, puis vérifie la cible `0x36` et la
remplace par `Idle` (`0`) avant son premier tick. La direction
`0x10` vient du record; l'animation Idle observée ne prouve pas la
chaîne réelle de `0x36`.

**Adoption et bornes avant le pad.** `AdoptPlayerPawn` monte Z de 0
à 16; la case `(5,18)` est déjà celle lue par le chargement. Les deux
ticks neutres gardent `(132,296,16)`, direction cible et courante
`0x10` (indice 1), animation cible et courante `0`, contrôle libre,
masque `0x10041` et marche 3. Appui sur terrain plat à Z16, normale
`UnitZ`, sans support d'acteur. OR et AND valent `0x8000`; le portail
retour `302/0 → 301` demande Bas. Les flags globaux et locaux
démarrent à zéro et, comme la table d'ID et l'inventaire, restent
inchangés.

Les records **0, 1, 2, 7, 9** existent dès l'adoption. Au premier
tick neutre (trace 0), les B `@125/133/141/161/201` activent
respectivement **3, 4, 5, 8, 6**, chacun selon son flag clair. Le
coffre 9 exécute `A:133 @116` une fois à ce même tick et atteint
l'animation 2; les A voisins `@96/@108` et les attentes C évoluent
sans prise F. Dès le deuxième neutre, les dix records 0–9 sont
normaux et collisionnables. Les volumes actifs ne coupent pas la
bande nord : le coffre occupe `[168,191) × [113,128) × [16,31)`,
les deux volumes 1/2 commencent à Y385, et les acteurs nés par B
commencent à Y625 ou plus. `B:136 @164` n'entre pas dans la
branche de sortie sud, et `B:138 @204` ne copie aucune cellule;
aucun effet actif ni écriture de cellule n'est observé.

**Haut uniquement.** Le volume du héros au départ est
`[122,143) × [289,304) × [16,48)`. Le balayage conservateur jusqu'à
Y201 couvre `[122,143) × [194,304) × [16,48)`, uniquement colonne
5, rangées 12–18. Le champ live est praticable à Z16 sur toute
l'empreinte, hauteur brute 1, walkability 0, sans propriété sauf
`0x80` sur la case de départ. Le contrôleur demande `0.8125` px au
premier tick puis `1.625` px par tick, sans réduction. Plafond de
60 ticks et arrêt avant tout pas qui sortirait de la borne basse.
AND perd `0x8000` au deuxième tick Haut, OR au onzième; aucun
nouveau warp n'est demandé. Le héros reste à X132 et Z16, direction
`0x10`, animation de marche 1, sans contact ni changement des
volumes. Les 896 instructions du trajet se limitent aux 11
instructions B et aux cinq attentes C prévues par tick, sans F,
verrou, apparition, mutation de cellule ou ouverture de dialogue.

Arrêt au **56e tick Haut** (échantillon 58), au premier point dans
la bande `[201,206]`, **`(132,205.8125,16)`**. Aucun virage ni
avancée vers le coffre après cette borne. Le build et **335 tests
ciblés** passent (`Inoa301PortalQualificationTests`,
`Inoa302NorthArrivalQualificationTests`, `PortalDetectionTests`,
`ImmediateLocalDialogueTests`, dont les huit exclusions). Le
sélecteur reste à 48/56. La vraie consommation du warp, la
progression jusqu'à 301 ou l'entrée depuis 361, le reste du
trajet et la prise du coffre restent hors preuve (**🧪**).

## T2.2.193 : premier contact exclusif avec 302/9

Le [banc de 302](../Alundra.Tests/Arcs/Inoa302NorthArrivalQualificationTests.cs)
conserve le test qui s'arrête à la bande de virage. Un second test
utilise les mêmes assertions pour l'adoption du record
`(132,296,0,0x36,0x10)`, les deux neutres et les 56 ticks Haut. À
l'échantillon 58, il reprend **dans le même ArcRun**, à
`(132,205.8125,16)`, sans repositionnement, injection de flag ni
tick neutre entre les directions. Le banc source 301/0 reste intact.

Avant chaque segment, contrôle libre, masque `0x10041`, marche 3,
terrain à Z16 sans support d'acteur, hauteur brute 1, walkability 0
et propriété 0 sur l'empreinte balayée. Les dix volumes live 0–9
sont normaux et collisionnables, comme après `A:133 @116` et les
cinq naissances de chargement B. Aucun volume ne coupe les trajectoires
avant l'affleurement de 9. Les bornes sont calculées avant le pad avec
l'animation 1, l'accélération 1 et les vitesses de la table :

| Segment | Balayage à Z `[16,48)` | Résultat |
|---|---|---|
| Droite | `[122,190.53125) × [198,213.8125)` | Premier pas `(+1.21875,−0.8125)`, puis `(+2.4375,0)` : **20 ticks** jusqu'à `(179.53125,205,16)`, dans X `[178,181)`. |
| Haut | Virage X : `[169.53125,191.75) × [198,213)` ; jusqu'à l'affleurement : `[170.75,191.75) × [128,213)` ; dernier pas demandé : `[170.75,191.75) × [127.3125,128)` | Premier pas `(+1.21875,−0.8125)`, puis `(0,−1.625)` : premier contact au **44e tick Haut** de ce segment. X se stabilise à `180.75`, colonne 7. |

Au dernier tick, la demande Y `134.3125` n'atteint que `135` :
le contrôleur réduit H2 de `−1.625` à `−0.9375` et désigne
uniquement 9, également porté par `XCollisionEntity`. Le balayage
et la sonde du contrôleur ne trouvent rien à la pose affleurante
et seulement 9 dans la demande qui la dépasse. Arrêt à **`(180.75,135,16)`**,
échantillon **122**, soit 120 ticks de déplacement sur 240 autorisés
et avant la limite Y130. Le latch et `ActiveCollisionEntity`
restent nuls à cet échantillon; le pad est relâché sans autre tick.

Sur les deux segments, aucune réexécution de A : les **1 024
instructions** sont les mêmes 11 B et cinq attentes C par tick que
sur le segment nord initial. Pas de F, d'autre naissance ou
déplacement d'acteur, de mutation des flags, de cellule, d'inventaire
ou de table de cartes, d'effet actif, de verrou, de dialogue ni de
transition. AND/OR restent nuls après le virage; les flags de
portail restent inchangés.

Build réussi et **336 tests ciblés** passent
(`Inoa301PortalQualificationTests`, `Inoa302NorthArrivalQualificationTests`,
`PortalDetectionTests`, `ImmediateLocalDialogueTests`, dont les
huit exclusions). Le sélecteur reste à 48/56 et 302/9 reste exclu.
Le contact seul n'établit ni Carré, ni ouverture, ni prise du coffre,
ni consommation réelle du warp, ni progression jusqu'à 301 ou
depuis 361 (**🧪**).

## T2.2.194 : une prise legacy de 302/9 sur le trajet reconstruit

Le [nouveau test de 302](../Alundra.Tests/Arcs/Inoa302NorthArrivalQualificationTests.cs)
rejoue avec les mêmes assertions les 122 échantillons de
T2.2.193, jusqu'à `(180.75,135,16)`. Les bancs 301/0 et 302
conservent leurs arrêts précédents. Dans cette seule visite, le
contact de l'axe Y désigne uniquement 9, sans latch avant Carré.
Le héros est tourné au nord (`0x10`); le coffre à `(180,120,16)`
est dirigé au sud (cible et courant `0x00`), qui est aussi sa
direction calculée vers le héros. Ces directions sont vérifiées
avant la prise; le coffre ne tourne ni pendant le menu ni au recul.

| Échantillon | Observation |
|---|---|
| 123 | Un front Carré, sans nouveau mouvement. Au tick de trace 122, 11 B, puis **F:136 `@688` (`0D 02 00`), `@691` (`FF`)**, puis cinq C. Le latch désigne 9 et enregistre la pose et le cap du héros. |
| 142 → 290 | Premier glyphe, puis fin de la seule page `Shared_S002` (38 jetons, 37 glyphes, sans retour à la ligne ni choix). La frappe neutre est bornée à 192 ticks d'après la glissade, la cadence et la marge de défilement; aucune autre entrée. `MenuOpen` est seul posé, jamais `MessageBox`. |
| 291 → 310 | Un second front Carré, dédié à la fermeture de la page (masque 3), est consommé au tick suivant. Après 18 ticks de glissade de sortie, le menu est fermé et B/C reprennent. Le héros est immobile, Idle, et le latch est encore posé. |
| 311 | Un tick Bas après vérification du volume de recul : déplacement entier de `0.8125` à `(180.75,135.8125,16)`, sans collision. Latch libéré, pas de réouverture; aucun tick supplémentaire. |

Une seule ouverture est comptée. Le coffre garde l'animation 2
issue de `A @116`. Trace de la visite : **14 A, 1 383 B, 625 C,
2 F**. Aucune instruction pendant le menu bloquant; seules les
passes ordinaires de 11 B et cinq attentes C reviennent à la
fermeture et au recul. Après les cinq naissances de chargement
déjà mesurées, les dix acteurs restent inchangés, comme les flags
locaux, globaux et de portail, l'inventaire et la table des cartes.
Pas d'effet actif, de copie de cellule, ni de transition ou fondu
au menu et au recul. Dans ce harnais, `SoundPlayer` est absent;
l'index musical reste à 0, sans voix vivante, demande de reset ni
fondu BGM armé. Cela ne valide pas la restitution du son en jeu.

Build réussi et **337 tests ciblés** passent, dont les bancs
301/302, `PortalDetectionTests` et `ImmediateLocalDialogueTests`
avec les huit exclusions. **48/56** restent natifs : aucun
changement du sélecteur. Ce rejeu legacy borne le menu et son
recul, pas une attribution d'objet, une revisite, une sauvegarde,
le chargement réel par `GameManager`, ni la progression jusqu'à
301 ou depuis 361 (**🧪**).

## T2.2.195 : différentiel natif/legacy du coffre 9 de la carte 302

Deux builds rejouent exactement l'arrivée reconstruite et le pad
de T2.2.194, de l'adoption au recul de l'échantillon 311. La seule
variation du build natif est
`302/Entities/9/F:136 @688 → Shared_S002` (`0x02`, mode 0,
`FaceHero: false`). Les bancs 301 et 302 sont conservés.

Avant le masque, le legacy exécute exactement `0D 02 00 @688`
(`Implemented`, taille 3) et `FF @691` (`End`, taille 0) au
**tick de trace 122**, échantillon **123**. Le natif n'émet aucune
instruction F. Dans les deux builds, seul le coffre 9 passe en F
lors de cette prise et une seule ouverture est comptée. La
direction courante du coffre et celle vers le héros valent toutes
les deux `0` : le corps exporté `0D 02 00 FF` sans opcode de
rotation et `FaceHero: false` établissent le cas statique, pas
la parité dynamique hors axe.

Une fois la seule paire legacy retirée, **312 états** (0–311)
et **2 022 instructions ordonnées** (14 A, 1 383 B, 625 C,
tailles et opérandes compris) sont identiques octet pour octet.
SHA-256 commun :
`A636BF6DB650DDD76116F47E2BE3847223D6994106B9AEDFC29A9227785B6FA5`.
La capture inclut les cinq naissances de chargement, `A @116`
et l'animation 2, le parcours et le contact `(180.75,135,16)`,
le menu et le latch, la reprise à 310 et le recul à 311 vers
`(180.75,135.8125,16)`. Les autres scripts, les acteurs, les flags
et l'inventaire ne divergent pas. Aucun nouvel effet ni warp;
les indicateurs audio restent identiques et `SoundPlayer` absent.

**Reproduction historique (commit `6a80891a`).** Sur l'export en lecture seule
(`ALUNDRA_DIALOGUE_TEST_EXPORT`), construire la solution sans le
tuple et lancer `FullyQualifiedName~Map302NorthChest9DispatchCapture`
avec `ALUNDRA_MAP302_CHEST9_EXPECT_NATIVE=0` et
`ALUNDRA_MAP302_CHEST9_CAPTURE` pointant sur un fichier temporaire.
Ajouter uniquement
`(302, 9, 136) => (0x02, ImmediateMenuMode, FaceHero: false),`
dans `EventProgramRunner.ImmediateLocalDialogues.cs`, reconstruire et
répéter avec l'attente `1` et un autre fichier. Comparer les
octets sans afficher les captures. Les variables pilotent seulement
les assertions et la capture, jamais le dispatch.

La DLL testée change bien de SHA-256 (`62722C7A…` legacy,
`E5592AF5…` natif), puis retrouve le SHA-256 legacy après retrait
du tuple et reconstruction. Sans capture, seule la garde native
forcée 302/9 échoue sur `@688/@691` au tick 122 (**352 réussites**).
Avec l'attente legacy, les **353 tests ciblés** passent : bancs
301/302, 358/372, `PortalDetectionTests` et
`ImmediateLocalDialogueTests`, dont les huit exclusions et 358/12.
Le sélecteur conserve **48/56** références natives; 302/9 reste
exclu. La consommation réelle du warp, la progression jusqu'à
301 ou depuis 361, l'audio et la recette en jeu restent hors
preuve (**🧪**).

## T2.2.196 : seul le F du coffre 9 de la carte 302 devient natif

Seul `302/Entities/9/F:136 @688 → Shared_S002` est activé
(`0x02`, mode 0, `FaceHero: false`). La garde
`ExportedEntryMap302ChestSharedMenuMatchesLegacy` vérifie le
nouveau tuple; seule son ancienne exclusion est retirée.
Le [recensement de T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes lisibles**, sans diagnostic de compagnon ou
de balayage, et **49/56 références natives**. Les sept exclusions
concordent avec `ExportedEntryOutsideSharedMenuPortStaysInterpreted` :
`10/116/F:150`, `242/4/F:131`, `249/6/F:131`, `253/7/F:131`,
`298/9/F:136`, `331/116/F:150` et `358/12/F:131`.

`Map302NorthChest9NativeMatchesLegacyThroughTheRetreat` remplace
la capture historique par un différentiel permanent dans un seul
build. Il rejoue la même arrivée et le même pad en natif par
défaut, puis en legacy via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)` avant
le premier tick, sans variable de comparaison, fichier ni nouveau
crochet. Les bancs 301/0, bande nord et contact de 302, ainsi que
la prise legacy autonome, restent en place.

Le différentiel prouve d'abord les seules instructions legacy
`0D 02 00 @688` et `FF @691` au tick **122** (échantillon **123**)
et l'absence de F interprété en natif. Après retrait de cette
seule paire, les **312 états** et **2 022 instructions** concordent,
tailles et opérandes compris. Sont conservés les cinq naissances de
chargement, `A @116` et l'animation 2, le corridor jusqu'au contact
exclusif à `(180.75,135,16)`, le latch et `MenuOpen` distinct de
`MessageBox`, la fermeture à **310** et la libération du latch par
un tick Bas à **311**, à `(180.75,135.8125,16)`. Aucun autre
script, acteur, flag ou inventaire ne diverge. Le coffre et la
direction vers le héros valent tous deux `0`; le corps
`0D 02 00 FF` et la sélection `FaceHero: false` établissent
l'absence de rotation statiquement, pas une preuve dynamique hors axe.

Build solution et **353 tests ciblés réussis**, dont les bancs
301/302 et 358/372, `PortalDetectionTests` et
`ImmediateLocalDialogueTests` avec les sept exclusions.
**Recette en jeu en attente (🧪)** : vrai chargement par
`GameManager`, progression jusqu'à 301 ou depuis 361, audio,
visuel, autres branches, revisite et sauvegarde/rechargement.
**Aucun nouveau candidat borné.** La ressemblance statique de
298/9 ne suffit pas : le [relevé de T2.2.190](#t22190--quatre-coffres-exclus-comparés-sur-export)
ne qualifie pas les B concurrents et leurs conditions à l'arrivée.
Aucun autre rejeu ni activation.

## T2.2.197 : le portail nord de 252 demande 253

**Provenance.** Le test `Map252NorthPortalStopsAtTheFirstWarpOrObstacleFromTheExportedCenter`
reprend l'entrée nord identifiée en [T2.2.190](#t22190--quatre-coffres-exclus-comparés-sur-export).
Dans l'export, `Maps\world-index.json` résout 252 vers `Inoa-252.world`
et 253 vers `Inoa (inner)-253.world`. Le portail 0 du `.tileMap` de 252
occupe la seule case `(30,26)`, avec destination `(253,5,18,0)` et
`Flags=0x5001` : Haut à la prise et direction d'arrivée d'indice 1 (`0x10`).
La case source a une hauteur brute de 10, une pente `0x04`, une
walkability de 0, la propriété `0x80` et aucune pile de mur. Le centre
logique est `(732,424,160)`, indépendamment du rectangle d'édition.
La case nord `(30,25)`, malgré une walkability brute de 0, a une
hauteur brute de 16, une pente `0x07`, la propriété `0x10` et une
pile de mur. Ces données et les mesures suivantes proviennent de 252,
pas du banc 301.

**Avant le pad.** Seul l'ArcRun source adopte ce centre avec le
contrôleur et les prefabs réels, sans bottes, seed, remappage ni autre
pose. La table résout `253 → 253`; contrôle libre, warp autorisé,
pas de dialogue ni latch. Après un tick neutre, le héros reste au
centre avec direction et animation courantes/cibles à 0. Le masque
`0x10041` et la hauteur de marche 3 permettent de balayer
`[722,743) × [416,432) × [160,192)` jusqu'au rebord, sur le sol Z160
de normale `+Z`, avec `AND/OR=0x8000/0x8000`. Les corps des six acteurs
collidables 0 à 5 n'intersectent pas ce volume. Juste au nord (`Y415`),
le sol échantillonné monte à Z242–256, hors hauteur de marche.

Les racines B observées pendant le tick neutre sont
`@48`, `@108`, `@208`, `@320`, `@420` et `@504`. Les sites audio
`BD @108/@208` et `BF @111/@211` sont dégradés dans ce harnais,
sans preuve de lecture audible. Les sites `0x37` attendent; seuls
les dix `A2 @420,@428,…,@492` créent des effets par script.
Le réservoir, vide à l'adoption, contient alors cinq effets de
chargement (enregistrements 0 à 4) et dix instances de
l'enregistrement 5 issues de B, génération 1 à 15, animation 0.
L'une des dix est au centre du portail, à Z160 plus une unité de
16.16. Positions, animations et générations restent identiques aux
deux ticks Haut. La seule racine C observée est `@532`
(`1A @532`, `36 @534`); ni F ni instruction sautée ou hors budget.

| Échantillon | Pad | Position du héros | Déplacement Y demandé / réel | Résultat |
|---|---|---|---|---|
| 1 | Neutre | `(732,424,160)` | `0 / 0` | Aucun départ |
| 2 | Haut, tick 1 | `(732,423.1875,160)` | `−0.8125 / −0.8125` | Aucun obstacle ni départ |
| 3 | Haut, tick 2 | `(732,423,160)` | `−1.625 / −0.1875` | Premier écrêtage par le rebord et unique demande `252/0 → 253` |

Aux deux ticks Haut, direction courante/cible `0x10`, indice de
direction d'animation 1 et animation courante/cible 1; le héros reste
posé sur `(30,26)` et aucun acteur ne le touche. Flags globaux et
temporaires, inventaire, table de cartes et flags de portails sont
inchangés; aucune écriture de cellule. Le dernier tick ouvre une
transition non stabilisée et laisse la demande
`(253,132,296,0, animation 0x36, direction 0x10, effet 0)` pour
`Maps\Inoa\Inoa (inner)-253\Inoa (inner)-253.world`. Arrêt sur ce
tick, sans attendre la transition ni essayer de franchir le rebord.

Build solution et **354 tests ciblés réussis**, dont les bancs
301/302 et 358/372, `PortalDetectionTests` et
`ImmediateLocalDialogueTests`. Aucun changement de production ni
d'activation : **49/56** références natives, dont 302/9 et 372/8;
les sept exclusions restent `10/116`, `242/4`, `249/6`, `253/7`,
`298/9`, `331/116` et `358/12`.

**🧪 Hors preuve :** l'ArcRun exerce `WarpDirector`, pas
`GameManager.UpdateWorld`. Ni la consommation du warp ni le chargement
de 253, l'arrivée stabilisée, les B de destination et la gate
`G0x0047`, le trajet jusqu'à 253/7, la progression jusqu'à 252 ou la
recette audio/visuelle en jeu ne sont exercés. Aucun contournement de
la gate ni chargement de secours.

## T2.2.198 : l'arrivée nord reconstruite sur 253 se verrouille

**Montage distinct.** `Map253ReconstructedNorthArrivalStopsAtTheFirstLoadScriptLock`
reprend uniquement la [demande de T2.2.197](#t22197--le-portail-nord-de-252-demande-253)
`(253,132,296,0, animation 0x36, direction 0x10, effet 0)` via
`ArcRun.Arrival`. L'ArcRun ouvre directement l'export 253 et fournit
la demande à l'adoption du pion; il ne joue ni le départ de 252 ni
la consommation par `GameManager`. Pas de bottes, seed de flags,
remappage ni autre pose. `G0x0047` est naturellement clair dans
cet état de départ; aucune conclusion sur sa valeur en partie.

**Branche testée et borne.** Dans l'export, `MapEvents/0` couvre
`(0,6)..(19,29)` et `B:129` résout `@28`. `30 47 00 39 00 @28`
saute de `0x39` si `G0x0047` est posé; clair, il tombe sur `10 @33`
qui verrouille. `0x39` est ici un opérande, pas une attente de
dialogue. L'autre zone (`B:130 @88`, `(23,6)..(44,31)`) est hors
de l'ancre `(5,18)`. Le verrou est donc attendu au premier tick;
la borne est **un seul tick neutre**, sans attente supplémentaire.
Le retour `253/0 → 252` présent sous le héros demande Bas, jamais
pressé dans ce banc.

À l'adoption, le Z demandé 0 est relevé à **Z16**, sur la case
`(5,18)` de hauteur brute 1, pente `0x04`, walkability 0, propriété
`0x80`, sans pile de mur. Le masque `0x10041` et la hauteur de
marche 3 donnent un appui plat à Z16, normale `+Z`, sur toute
l'empreinte `[122,143) × [289,304) × [16,48)`. Le contrôleur ne
publie son appui qu'au tick neutre : alors `FloorHeight=16`,
`AND/OR=0x8000/0x8000`, sans plateforme ni contact. La pose ne
bouge pas. À l'adoption, direction courante/cible `0xFFFFFFEF/0x10`,
animation courante/cible `0xFFFFFFC9/0` : le harnais remplace la
cible d'animation de reset `0x36` par Idle. Après B `09 18 @42`
et `1A 00 @44`, direction courante/cible `0x18/0x18`, indice
d'animation directionnelle 3 et animation `0/0`. L'animation
de warp n'est donc pas jouée dans ce banc.

Six acteurs sont `Loaded` à l'adoption. Au verrou `@33`, ils sont
encore seuls. Les `2D @34/@36/@38/@40` chargent ensuite 2/3/4/5
dans la même invocation B. Tous sont encore `Loaded` au
`Break 00 @46`; dans le passage d'entités du même tick, ils
passent à `Normal` par le slot A. Aucun A local n'est défini; le
banc compte dix appels sprite, dont aucun au handler du SaveBook
(son A sprite vaut 254). Aucun C interprété ou F n'est exécuté
dans ce tick. Les C locaux de 0 (`C:129 @172`), 1 (`C:130 @248`)
et 2 (`C:131 @264`) restent non exercés. Le compteur B reste à
`@47`, avant `1A 01 @47`, l'attente `37 0A @49` et la suite
des signaux : ne pas confondre le `Break` avec une attente stable.

| Acteur | Naissance | Volume collidable à l'arrêt, min inclus / max exclu `(X,Y,Z)` |
|---|---|---|
| 0 | Chargement | `(194,129,16)..(214,143,48)` |
| 1 | Chargement | `(122,641,16)..(142,655,48)` |
| 6 | Chargement | `(864,128,48)..(888,144,64)` |
| 7 | Chargement | `(168,113,16)..(191,128,31)` |
| 8 | Chargement | `(242,385,16)..(263,400,32)` |
| 9 | Chargement | `(266,385,16)..(287,400,32)` |
| 2 | `B @34` | `(194,161,16)..(214,175,48)` |
| 3 | `B @36` | `(336,352,16)..(360,368,48)` |
| 4 | `B @38` | `(312,176,16)..(336,192,48)` |
| 5 | `B @40` | `(336,336,16)..(360,352,48)` |

Aucun de ces volumes n'intersecte le héros. Le seul bit de
contrôle posé est `0x04`; aucun dialogue, latch, départ ou
nouveau warp, fondu d'entrée encore non stabilisé. Aucun effet
actif ou opcode audio, pas de lecteur sonore attaché ni changement
d'état BGM. Flags globaux et locaux, inventaire, table de cartes et
flags de portails inchangés; aucune écriture de cellule. Le banc
s'arrête au premier tick verrouillé, sans avancer le script
d'un tick de plus, se diriger vers le coffre ou presser Carré.

Build solution et **355 tests ciblés réussis**, dont le banc source
252, les bancs 301/302 et 358/372, `PortalDetectionTests` et
`ImmediateLocalDialogueTests` avec les sept exclusions. Les
**49/56** références natives, dont 302/9 et 372/8, restent inchangées.
**🧪 Hors preuve :** consommation réelle et entrée par `GameManager`,
progression jusqu'à 252, suite ou franchissement de la gate
`G0x0047`, accès à 253/7 et recette en jeu (audio/visuel compris).

## T2.2.199 : premier message de l'arrivée nord reconstruite sur 253

Le banc `Map253ReconstructedNorthArrivalStopsAtTheFirstScriptedMessage`
reprend exactement l'adoption et le premier tick neutre de
[T2.2.198](#t22198--larrivée-nord-reconstruite-sur-253-se-verrouille),
avec la seule demande `(132,296,0, animation 0x36, direction 0x10)`
de 252/0. Même état sans bottes, seed, remappage ni autre pose, même
clamp à Z16 et cible Idle du harnais. Les deux bancs précédents
gardent leurs arrêts. Le premier tick de l'extension garde le verrou
`0x04`, les six acteurs de chargement et les quatre naissances B,
passés par A sans A local exécuté; aucun nouveau chargement par
`GameManager` n'est exercé.

**Décodage des attentes.** B reprend à `1A 01 @47`, attend dix
ticks par `37 0A @49`, puis `24 @51` lit `ForceAdjusted` avant la
physique. `09 10 @52` tourne au nord, `37 0A @54` attend dix ticks
et `24 @56` sonde le même flag. Le C de 0 (`C:129 @172`) branche
sur `@194` quand `G0x0047` est clair et attend `T0x8001`; le C de 1
(`C:130 @248`) attend `T0x800B`; le C de 2 (`C:131 @264`) attend
`T0x8000`. Ces C démarrent après B au deuxième tick et leurs
acteurs ne marchent pas sur ce préfixe. Les marches ultérieures
de C0/C2 ne sont pas atteintes.

**Balayages avant mouvement, au seul pad neutre.** Masque
`0x10041`, hauteur de marche 3, appui plat à Z16 de normale `+Z`,
sans support d'acteur. Vitesse de l'animation 1 par les coefficients
de direction live : Est `0x18`, X `+2.4375` pixels/tick et Y nul;
Nord `0x10`, Y `−1.625` et X nul hors inertie du virage. Le décalage
d'accélération 1 donne le premier pas à demi-vitesse. Les volumes
de [T2.2.198](#t22198--larrivée-nord-reconstruite-sur-253-se-verrouille)
n'intersectent aucun des balayages ci-dessous, tous à Z `[16,48)`.

| Segment | Balayage vérifié et borne fixée avant d'avancer |
|---|---|
| Est | `[122,144) × [289,304)` jusqu'au bord X144, bloqué par `walkability=0x41` sur `(6,18)`. Distance 1 pixel jusqu'au contact; au plus 12 ticks, attente `@49` et lecture `@51` comprises. |
| Nord | Depuis le contact est, `[123,144) × [192,304)` jusqu'au bord Y192, avec `(5,11)` de hauteur brute 2 et walkability `0x01`. Borne de 63 ticks depuis le virage : `ceil(97/1.625)+3` pour couvrir accélération, blocage et lecture de `@56`. |
| Attente au nord | Empreinte `[123,144) × [192,207)` sur le même sol, à Idle. Au plus 61 ticks supplémentaires pour `37 3C @67`, puis un seul tick si C2 a reçu son signal et suspendu à `@267`. |

| Échantillon (trace = échantillon − 1) | Résultat observé |
|---|---|
| 2 → 3 | Contact est à `(133,296,16)`. X demandé/réel `+1.21875/+1`, `ForceAdjusted=0` tant que le pas avance; puis `+2.4375/0`, `ForceAdjusted=1`. Aucun acteur ne bloque. |
| 13 | `@51` lit 1, tourne au nord et entre à `@54`; X résiduel `+1.21875/0`, Y `−0.8125/−0.8125`. Dès 14, X nul et Y demandé/réel `−1.625/−1.625`. |
| 24 → 74 | `@56` attend. Premier écrêtage nord à 73 : Y `−1.625/−0.3125` jusqu'à `(133,199,16)`, flag encore nul. À 74, Y `−1.625/0` pose `ForceAdjusted=1`. |
| 75 | `@56` lit 1; `2E @57/@59/@61` retirent uniquement 3/4/5. B fixe la direction `0x08` et Idle, puis attend à `@67`. Le dernier Y résiduel `−0.8125/0` ne change pas la pose. |
| 136 | B pose seulement `T0x8000` par `05 @69`, puis attend `T0x8003` à `@72`. C0 et C1 attendent encore; C2 lit le signal puis rend la main sur `00 @267`. La scène n'est pas en attente stable puisque C2 peut reprendre. |
| 137 | Après B et les attentes C0/C1, C2 se tourne à l'est et `0D 80 01 @270` ouvre le message local `0x180`; `39 @273` attend sa fermeture. État `0x14` (`ControlLocked + MessageBox`), pas `MenuOpen`. Arrêt immédiat, héros à `(133,199,16)`. |

Les autres acteurs conservent leurs volumes. Pas de prise F ni
latch, pas de nouveau warp, pas d'effet actif ni de changement
d'état BGM dans le harnais sans lecteur sonore. Le fondu d'entrée
se stabilise à 16, sans nouvelle transition. `G0x0047` et les
autres flags globaux restent clairs; aucun autre temporaire,
inventaire, table de cartes, flags de portails ou cellule ne change.
Ni fermeture, ni Carré, ni marche vers le coffre.

Build solution et **356 tests ciblés réussis**, dont 252/0, le
premier verrou 253, 301/302, 358/372, `PortalDetectionTests` et
`ImmediateLocalDialogueTests` avec les sept exclusions. Les
**49/56** références natives, dont 302/9 et 372/8, restent inchangées.
**🧪 Hors preuve :** consommation et arrivée réelles par
`GameManager`, fermeture du message et suite de la gate,
progression vers 253/7 et recette en jeu (audio/visuel compris).

## T2.2.200 : fermeture du premier message et arrêt au second sur 253

`Map253ReconstructedNorthArrivalClosesTheFirstMessageAndStopsAtTheSecond`
réutilise le même montage et le même rejeu des **137 échantillons**
de [T2.2.199](#t22199--premier-message-de-larrivée-nord-reconstruite-sur-253)
avant tout Carré. Une seule arrivée reconstruite via `ArcArrival`
`(132,296,0, animation 0x36, direction 0x10)`, sans seed, remappage,
bottes ni autre pose. Les trois bancs précédents gardent leurs arrêts.

**Page et entrée.** `C2 @270` (`0D 80 01`) sélectionne le message
local `0x180`, nœud `M253_S000`, mode `MessageBox`. L'export fournit
une seule page (`p0`), 17 glyphes et un marqueur voix 0, sans saut
de ligne, curseur de page ni marqueur de flag. Le moteur présente
le texte correspondant à la page d'index 0, sans choix. À
`TextFlags=3`, le pad maintenu pourrait accélérer la frappe; le
banc laisse le pad neutre, avec au plus **94 ticks** : 18 de
glissement et 4 par jeton ou fin de texte. `CloseMode=3` autorise
un front Carré après la frappe ou le minuteur de 360 passes; seul
le front est exercé. Chaque appel à `ArcRun.OneFrame` ou
`ArcRun.Press` vaut 20 ms et une passe réelle de la boîte, sans
mutation ni accélération. Le front est consommé à la passe du
tick suivant, bornée à un tick puis 18 ticks de glissement.

**Suite décodée avant la reprise.** `39 @273` attend la fermeture;
`37 1E @274` temporise, puis `09 10 @276` tourne l'acteur 2
vers le nord, `0D 81 01 @278` ouvre `0x181` (`M253_S001`) et
`39 @281` attend. B `@72`, C0 `@194` et C1 `@248` continuent
d'attendre respectivement `T0x8003`, `T0x8001`, `T0x800B`, dans
cet ordre avant C2. Le segment après fermeture est borné à
**31 ticks neutres** pour l'unique attente `@274`. Aucun opcode
de marche sur ce préfixe : contrôle du sol sous l'empreinte
`[123,144) × [192,207) × [16,48)`, mais pas de nouveau balayage
de déplacement.

| Échantillon (trace = échantillon − 1) | Résultat observé |
|---|---|
| 137 | Premier `MessageBox`, verrou `0x14` (`ControlLocked + MessageBox`), C2 sur `@273`. |
| 156 → 224 | Premier glyphe à 156 puis un toutes les quatre passes; 17 glyphes et page prête à 224. |
| 225 → 226 | Unique front Carré à 225, boîte encore prête; relâchement à 226 et début du glissement de fermeture, C2 toujours sur `@273`. |
| 244 | Boîte fermée, seul le bit `0x10` disparaît (`0x04` reste). C2 reprend `@273` et entre dans `@274` au même tick, après B/C0/C1. |
| 275 | `@274` se termine, C2 se tourne (`0x10`, animation 0) et ouvre `M253_S001` par `@278`. `@281` attend; contrôle `0x14`. Arrêt au glissement d'ouverture, sans glyphe du second message ni autre front. |

Le héros reste à `(133,199,16)`, direction `0x08`, Idle, forces
XY nulles, masque `0x10041`, appui plat à Z16, sans contact ni
plateforme. Les sept acteurs actifs gardent leurs volumes; aucune
nouvelle naissance ou destruction. Seul `T0x8000`, acquis avant
la boîte, reste posé; `G0x0047`, les autres flags, l'inventaire,
les portails et la table de cartes ne changent pas. Aucun latch,
effet actif, changement d'état BGM, nouveau warp, fondu ou
écriture de cellule observés. Le marqueur voix n'établit pas une
lecture audible dans le harnais sans lecteur sonore.

Build solution et **357 tests ciblés réussis**, dont les trois
bancs 252/253 précédents, 301/302, 358/372, `PortalDetectionTests`
et `ImmediateLocalDialogueTests` avec les sept exclusions. Les
**49/56** références natives, dont 302/9 et 372/8, restent inchangées.
**🧪 Hors preuve :** consommation par `GameManager`, fermeture du
second message, relais et suite de la gate `G0x0047`, trajet
vers 253/7 et recette en jeu. Aucun franchissement du verrou.

## T2.2.201 : fermeture du deuxième message et relais de C2 à C0 sur 253

`Map253ReconstructedNorthArrivalClosesTheSecondMessageAndStopsAtC0Wait`
rejoue à l'identique les **275 échantillons** de
[T2.2.200](#t22200--fermeture-du-premier-message-et-arrêt-au-second-sur-253).
Les quatre bancs 252/253 conservent leurs arrêts. Le montage reprend
uniquement l'arrivée demandée par 252/0, via `ArcArrival`
`(132,296,0, animation 0x36, direction 0x10)`, sans seed, bottes,
remappage ni autre pose. Il ne fait pas consommer le warp par `GameManager`.

**Message `0x181`.** `C2 @278` (`0D 81 01`) a ouvert `M253_S001`
en mode `MessageBox`. Une seule page `p0` d'index 0, sans choix :
53 glyphes, un saut de ligne et un marqueur voix 0, qui ne coûte
pas de pas de frappe. Le saut de ligne coûte un pas et fait
passer à la deuxième ligne de la même page. À `TextFlags=3`,
aucun bouton n'est maintenu pendant la frappe. Borne de **242 ticks**
(18 de glissement, puis 4 pour chacun des 55 jetons et la fin);
le test vérifie la cadence de chaque glyphe. Avec `CloseMode=3`,
un seul nouveau front Carré après la frappe, suivi du relâchement,
précède les 18 ticks de glissement de sortie. Chaque échantillon
vaut 20 ms et une passe de boîte; ni accélération ni fermeture
par le minuteur de 360 passes ne sont exercées.

**Suite décodée et bornée avant exécution.** `39 @281` attend la
fermeture; `37 1E @282` attend au plus 31 ticks supplémentaires.
`09 00 @284` et `1A 01 @286` orientent C2 au sud et activent
l'animation de marche. `1E 40 00 @288` attend un déplacement
d'au moins 64 pixels, puis `09 08 @291` tourne à l'ouest et
`1E 48 00 @293` attend 72 pixels. `05 01 80 @296` pose
`T0x8001`, `2E 02 @299` marque C2 pour retrait et `00 @301`
cède le tick. C0 attendait ce bit sur `36 @194`; il cède d'abord
sur `00 @197`, puis se suspend sur `37 1E @198`. Cette suspension
est un délai, pas une attente indéfinie. La marche de C0
(`@200`, `@202`, `@204`) et son relais `T0x8003` (`@208`) sont
décodés mais non exécutés.

Avant chaque départ, le banc balaie l'empreinte de C2 projetée
à Z16 contre le terrain et les volumes des autres acteurs,
héros inclus. Contrôleur de C2 : masque `0x40`, seuil de marche de 3 px,
sol plat Z16 et normale `+Z`; l'état d'appui, Z, les forces et
les contacts sur les deux axes sont contrôlés pendant la marche.
L'animation 1 fournit 1 px/tick au sud et 1,5 px/tick à l'ouest,
avec une rampe de deux ticks. La borne par marche est la
distance divisée par la vitesse, arrondie au-dessus, plus la
rampe et deux ticks de marge : **68 sud**, **52 ouest**.
Le balayage sud couvre `[194,214) × [161,240) × [16,48)`.
Celui de l'ouest repart du seuil réellement mesuré :
`[120,5; 214) × [225,5; 241,5) × [16,48)`, avec un pas
de dépassement sur X et jusqu'à 2 px de résidu sur Y. Aucune
intersection, perte d'appui, correction ou tentative de détour.
La borne totale est **690 échantillons**, relais de deux ticks compris.

| Échantillon (trace = échantillon − 1) | Résultat observé |
|---|---|
| 275 → 510 | Second message ouvert à 275, premier glyphe à 294, page prête à 510. Héros à `(133,199,16)`; C2 à `(204,168,16)`. |
| 511 → 530 | Front Carré à 511; relâchement et glissement à 512. À 530, fermeture de `0x181`, contrôle `0x14 → 0x04`, C2 reprend `@281` puis attend `@282`. |
| 561 → 626 | C2 entre dans `@288` à 561, direction `0x00`, animation 1, forces XY initialement nulles. Il atteint `(204; 232,5; 16)` à 626 avec `(0; +1)` px/tick. |
| 627 → 675 | À 627, `@288` rend la main et `@293` débute : direction `0x08`, animation 1, forces XY `(−0,75,+0,5)`. À 675, `(131,25;233;16)` et `(−1,5,0)` px/tick. |
| 676 | B `@72`, C0 `@194` et C1 `@248` passent avant C2; C2 termine `@293`, pose `T0x8001` (`1 → 3` dans le mot temporaire), est marqué pour retrait à `@299` et cède à `@301`. Son volume disparaît des collidables dès ce tick. |
| 677 → 678 | C2 ne figure plus dans les acteurs à 677. Après B `@72`, C0 lit le relais et cède à `@197`, avant C1 `@248`. À 678, même ordre, C0 se suspend à `@198` : arrêt au premier délai, sans marche de C0 ni nouvelle boîte. |

A ne repasse pas sur ce segment. Le héros reste à `(133,199,16)`,
direction `0x08`, Idle, masque `0x10041`, appui plat à Z16,
sans force XY, contact, plateforme ou latch. Aucune naissance
ni autre retrait; les autres volumes restent fixes. `G0x0047`
reste naturellement clair dans le montage; aucun changement des
autres flags, de l'inventaire, des portails ou de la table des
cartes. Aucun effet actif, changement d'état BGM, nouveau warp,
fondu ou écriture de cellule. Le marqueur voix ne prouve pas une
lecture audible dans le harnais sans lecteur sonore.

Build solution et **358 tests ciblés réussis**, dont les quatre
bancs 252/253 précédents, 301/302, 358/372, `PortalDetectionTests`
et `ImmediateLocalDialogueTests` avec les sept exclusions. Les
**49/56** références natives, dont 302/9 et 372/8, restent inchangées.
**🧪 Hors preuve :** consommation réelle de la demande par
`GameManager`, suite de C0 et de la gate `G0x0047`, trajet vers
253/7, recette visuelle ou sonore en jeu. Aucun franchissement
du verrou ni troisième dialogue.

## T2.2.202 : marche de C0 et attente de B sur T8002 à 253

`Map253ReconstructedNorthArrivalReleasesBAtT8003AndStopsAtT8002`
rejoue les **678 échantillons** de
[T2.2.201](#t22201--fermeture-du-deuxième-message-et-relais-de-c2-à-c0-sur-253).
Les cinq bancs 252/253 précédents conservent leurs arrêts.
Il s'agit toujours de la seule arrivée reconstruite via
`ArcArrival` `(132,296,0, animation 0x36, direction 0x10)`,
sans seed, bottes, remappage ni autre pose. Après 678, le pad
est exclusivement neutre à 50 Hz, sans nouveau front Carré.

**Reprise décodée avant le rejeu.** `37 1E @198` a commencé à
678 et cède encore pendant 30 ticks. `09 18 @200` oriente C0
à l'est et `1A 01 @202` demande la marche. `1F 78 00 @204`
se termine après un déplacement d'au moins 120 px sur un axe,
ou au premier `ForceAdjusted` remonté du pas précédent, sans
détour. `00 @207` cède un tick sans couper la marche. Au tick
suivant, `05 03 80 @208` pose `T0x8003`, puis `09 00 @211`
tourne C0 au sud et `24 @213` attend un contact. C'est une
attente en mouvement : la portion jusqu'au nouvel arrêt de B
ne comprend que les trois premiers pas vers le sud. C0 n'atteint
pas `@214` ni l'ouverture du dialogue `0x182` à `@218`.

`36 03 80 @72` de B ne peut voir `T0x8003` qu'au tick suivant
l'écriture de C0 : B passe d'abord. Il cède à `00 @75`, puis
`09 10 @76` oriente le héros au nord, sans lancer de marche, et
`36 02 80 @78` attend `T0x8002`. C'est la première nouvelle
attente stable de B : les instructions suivantes, `05 47 00 @81`
(poser `G0x0047`) et `11 @84` (rendre le contrôle), ne sont pas
atteintes. C1 reste à `@248`, en attente de `T0x800B`.

**Volumes et bornes avant mouvement.** C0 part de `(204,136,16)`,
volume `[194,214) × [129,143) × [16,48)`, masque `0x40` et
seuil de marche de 3 px. Les deux balayages vérifient le sol
marchable à Z16, normale `+Z`, et l'absence de recoupement
avec les volumes des autres acteurs, héros inclus. À l'est,
`[194,337) × [129,143) × [16,48)` couvre 120 px plus un
pas de dépassement et le pas supplémentaire à `@207`. La borne
est de **84 ticks** pour `@204` (120 / 1,5, deux ticks de
rampe, deux de marge) et un tick séparé pour `@207`. Avant
`@208`, le second balayage part du volume réellement mesuré :
`[316,25;339,25) × [129,146) × [16,48)`. Il réserve jusqu'à
3 px de résidu sur X et jusqu'à 3 px sur Y pour les **trois
ticks** jusqu'à la reprise bornée de B. Borne totale : **796
échantillons**. Les déplacements et forces sont mesurés sur
chaque axe; aucun pas écourté, collision, perte d'appui, changement
de Z ni détour observés.

| Échantillon (trace = échantillon − 1) | Résultat observé |
|---|---|
| 678 → 708 | C0 reste immobile sur le délai `@198`; B `@72`, C0 `@198`, puis C1 `@248`. |
| 709 → 790 | C0 lance `@204` à 709, direction `0x18`, animation 1, forces XY nulles au départ puis `(+0,75; 0)` et `(+1,5; 0)` px/tick. À 790, seuil franchi en `(324,75; 136; 16)`, sans `ForceAdjusted`. |
| 791 | C0 termine `@204` et cède sur `@207`; le pas est conserve `(+1,5; 0)` jusqu'à `(326,25; 136; 16)`. |
| 792 | B attend encore à `@72`. C0 pose `T0x8003` (`3 → 11` dans le mot temporaire), tourne au sud et suspend sur `@213`. Axes `(+0,75; +0,5)`, position `(327; 136,5; 16)`; C1 passe ensuite. |
| 793 | B lit `T0x8003` et cède sur `@75`, puis C0 `@213` et C1 `@248`. C0 avance avec `(0; +1)` px/tick. |
| 794 | B tourne le héros (`0x10`, Idle) et suspend à `@78` sur `T0x8002` toujours clair; C0 `@213`, puis C1 `@248`. C0 est à `(327; 138,5; 16)`, axes `(0; +1)`. Arrêt sur ce tick, sans retester l'attente de B. |

A ne repasse pas. Le héros reste à `(133,199,16)`, masque
`0x10041`, appui plat à Z16, sans force XY, collision,
plateforme ni latch. Le contrôle reste verrouillé (`0x04`)
pendant tout le segment. Hors `T0x8003`, aucun changement des
flags (`G0x0047` reste naturellement clair), de l'inventaire,
des portails et de la table des cartes; aucune naissance,
destruction ou modification des autres volumes. Aucun message,
effet actif, changement d'état BGM, nouveau warp, fondu ou
écriture de cellule observés.

Build solution et **359 tests ciblés réussis**, dont les cinq bancs
252/253 précédents, 301/302, 358/372, `PortalDetectionTests` et
`ImmediateLocalDialogueTests` avec les sept exclusions.
Les **49/56** références natives, dont 302/9 et 372/8, restent
inchangées. **🧪 Hors preuve :** contact attendu plus tard par
C0, `T0x8002`, retour du contrôle et suite de la gate, trajet
vers 253/7, vrai chargement par `GameManager` et recette en jeu.

## T2.2.203 : contact sud de C0 et troisième message sur 253

`Map253ReconstructedNorthArrivalReleasesC0OnTerrainAndStopsAtTheThirdMessage`
rejoue les **794 échantillons** de
[T2.2.202](#t22202--marche-de-c0-et-attente-de-b-sur-t8002-à-253).
Les six bancs 252/253 précédents conservent leurs arrêts.
Il s'agit toujours de la seule arrivée reconstruite via
`ArcArrival` `(132,296,0, animation 0x36, direction 0x10)`,
sans seed, bottes, remappage ni autre pose. Après 794, tous
les ticks sont neutres à 50 Hz, sans nouveau front Carré.

**Garde et suite décodées.** `24 @213` lit `ForceAdjusted`
du dernier pas achevé de C0. Zéro laisse le PC sur `@213`;
un retour de taille 1 permet `1A 00 @214` (Idle) puis
`37 1E @216` (délai, 31 ticks supplémentaires au plus).
`0D 82 01 @218` ouvre le message local `0x182`, nœud
`M253_S002`, en mode `MessageBox`; `39 @221` attend sa
fermeture. Le banc observe directement le retour de `@213`
dans la trace, sans écrire dans l'état du programme.

**Balayage avant reprise.** C0 part de `(327; 138,5; 16)`,
volume `[317,337) × [131,5;145,5) × [16,48)`, direction
`0x00`, animation 1, axes `(0; +1)` px/tick. Son masque
`0x40` et son seuil de marche de 3 px s'appliquent au
balayage `[317,337) × [131,5;433) × [16,48)`. Terrain
plat à Z16, normale `+Z`, marchable jusqu'à `Y=432`
exclu. À `Y=432` (cellules `(13,27)` et `(14,27)`),
le sol est toujours à Z16 mais la valeur brute `0x41`
rencontre le masque `0x40` : l'obstacle attendu est le
terrain, pas un dénivelé. Aucun volume d'acteur ne
recoupe ce balayage. La distance du front à la bordure
est de 286,5 px : **289 ticks** au plus pour l'atteindre
à 1 px/tick, marge de deux ticks pour l'écrêtage partiel
et l'arrêt complet; puis un tick pour lire la garde et
31 pour le délai. Borne totale : **1115 échantillons**.

| Échantillon (trace = échantillon − 1) | Résultat observé |
|---|---|
| 794 → 1080 | C0 poursuit au sud à 1 px/tick, X et Z constants; aucun écrêtage. B `@78` attend `T0x8002`, puis C0 `@213` rend 0, puis C1 `@248` attend `T0x800B`. |
| 1081 | Premier contact terrain sur H2 : demande `+1`, delta `+0,5` jusqu'à `(327; 425; 16)`; aucune entité propriétaire ni contact H1. `ForceAdjusted=0` malgré l'écrêtage partiel. |
| 1082 | Même demande H2, delta nul, propriétaire toujours absent. Le pas achevé pose `ForceAdjusted=1`; `@213` a encore rendu 0 lors de la passe script qui précède ce pas. |
| 1083 | B passe avant C0; `@213` rend 1, C0 demande Idle à `@214` et entre dans `@216`, puis C1 passe. C0 reste à `(327; 425; 16)` avec appui à Z16. |
| 1114 | C0 sort du délai, ouvre `0x182` à `@218` et suspend à `@221`, entre B `@78` et C1 `@248`. Contrôle `0x04 → 0x14`. Arrêt sur le glissement d'ouverture de la première page (index 0, trois pages), sans frappe, choix ni fermeture. |

A ne repasse pas. Le héros reste à `(133,199,16)`, direction
`0x10`, Idle, appui à Z16, sans force XY, collision,
plateforme ni latch. Aucun changement de flags : `T0x8000`,
`T0x8001` et `T0x8003` restent posés, `T0x8002` et
`G0x0047` restent clairs. Aucun changement des autres
volumes, de l'inventaire, des portails ou de la table des
cartes; aucune naissance, destruction, écriture de cellule,
activité d'effet, variation BGM, nouveau warp ni fondu.

Build solution et **360 tests ciblés réussis**, dont les six
bancs 252/253 précédents, 301/302, 358/372, `PortalDetectionTests`
et `ImmediateLocalDialogueTests` avec les sept exclusions.
Les **49/56** références natives, dont 302/9 et 372/8,
restent inchangées. **🧪 Hors preuve :** fermeture de
`0x182`, nouveau relais, suite de la gate et retour du
contrôle, trajet vers 253/7, vrai chargement par `GameManager`
et recette en jeu.

## T2.2.204 : fermeture de la troisième boîte et relais T8002 sur 253

`Map253ReconstructedNorthArrivalClosesTheThirdMessageAndStopsAtC0SecondRelay`
rejoue les **1114 échantillons** de
[T2.2.203](#t22203--contact-sud-de-c0-et-troisième-message-sur-253).
Les sept bancs 252/253 précédents conservent leurs arrêts.
Il s'agit toujours de la seule arrivée reconstruite via
`ArcArrival` `(132,296,0, animation 0x36, direction 0x10)`,
sans seed, bottes, remappage ni autre pose.

**Trois pages de `0x182`.** Le banc compare les pages
`M253_S002_p0` à `p2` à l'export, dans l'ordre et sans choix.
Les 210 glyphes sont émis au rythme neutre; le marqueur voix 0
de `p0` ne coûte pas de pas, et le glyphe marqué de `p2` est
compté. La borne alloue 4 passes par jeton et au curseur ou à
la fin, 18 pour le premier glissement, puis jusqu'à 8 pour
la transition de page et 10 + 8 par saut de ligne pouvant
défiler sur les deux dernières pages. À 50 Hz, le banc
attend chaque curseur ou fin de frappe, donne un seul front
Carré puis relâche au tick suivant, où la boîte consomme le
front. Aucun maintien pendant la frappe et pas de fermeture
par le minuteur de `CloseMode=3`.

| Page | Glyphes / sauts de ligne | Borne de frappe | Premier glyphe → prête | Front → relâchement |
|---|---:|---:|---|---|
| 0 | 59 / 1 | 266 ticks | 1133 → 1373 | 1374 → 1375 : page 1. |
| 1 | 69 / 2 | 332 ticks | 1379 → 1697 | 1698 → 1699 : page 2, défilement. |
| 2 | 82 / 2 | 384 ticks | 1711 → 2081 | 2082 → 2083 : glissement de sortie. |

**Reprise décodée et bornée.** À 2101, après 18 ticks de
glissement, la boîte ferme, le contrôle passe de `0x14` à
`0x04`, C0 quitte `39 @221` et entre dans `37 1E @222`.
`00 @224` cède à la fin du délai; au tick suivant,
`09 10 @225` et `1A 01 @227` demandent la marche nord,
`24 @229` attend `ForceAdjusted`. `09 08 @230` tourne à
l'ouest; `1E 78 00 @232` attend au moins 120 px. Au seuil,
`09 00 @235` et `1A 00 @237` demandent le sud et Idle;
`00 @239` cède, puis `05 02 80 @240` pose `T0x8002`.
`02 BE FF @243` saute de −66 à `36 0A 80 @177`, qui
attend `T0x800A` : c'est la première nouvelle attente
stable. B, qui s'exécute avant C0, est encore sur `@78` au
tick du signal. La suite de B est décodée (`@78` libéré
par `T0x8002`, `@81` pose `G0x0047`, `@84` lève le verrou,
`@85` termine) mais **aucun tick supplémentaire n'est joué**.

Avant le nord, le volume de C0 balayé est
`[317,337) × [127,432) × [16,48)`, masque `0x40`, seuil
de marche 3 px. Terrain plat Z16 jusqu'au rebord `Y=128`;
au-delà au nord, sol à Z32. Aucun autre volume dans le
couloir. Borne de **295 ticks** pour 290 px à 1 px/tick,
deux ticks de rampe et trois de marge pour le départ et le
blocage. Avant l'ouest, le test balaie le résidu nord du
virage sur `[315,5;337) × [127,142) × [16,48)`, puis
le couloir ouest `[192,5;337) × [128,144) × [16,48)`.
Celui-ci reste plat à Z16, sans autre volume, et inclut le
dépassement du seuil et l'inertie au passage à Idle. Le
contact résiduel au virage amorce un seul calcul de chemin
par `@232`; ses points restent sur la ligne 8, dans l'ordre
ouest. Les directions `0x07` à `0x09` ont une vitesse ouest
de `1,470703125` à `1,5` px/tick : **86 ticks** couvrent
120 px à la plus faible de ces vitesses, la rampe et la
marge, sans suivre le chemin au-delà du seuil de l'opcode.
Borne globale : **2540 échantillons**.

| Échantillon (trace = échantillon − 1) | Résultat observé |
|---|---|
| 2133 | C0 démarre vers le nord depuis `(327;425;16)`, animation 1. |
| 2424 → 2425 | Terrain seul : H2 `−1 → −0,5` jusqu'à `(327;135;16)`, puis `−1 → 0` et `ForceAdjusted=1`. |
| 2426 → 2438 | `@229` libère C0 à 2426. Au virage, X avance de `−0,75` et le résidu H2 `−0,5` est bloqué par le même terrain. `@232` engage le chemin à 2427; à 2438, première correction sur Y (`+0,09765625`) sans quitter le couloir ni autre contact. |
| 2506 → 2507 | Seuil ouest à `(206,27197265625;135,146484375;16)`, axes `(−1,5;0)`. Au passage à Idle, dernier pas `(−0,75;+0,5)`. |
| 2508 | B `@78` passe avant C0; C0 pose `T0x8002` (`11 → 15` dans le mot temporaire) et suspend à `@177`, puis C1 `@248`. Arrêt sur cette attente, C0 immobile et contrôle `0x04`. |

A ne repasse pas et C1 reste à `@248`. Le héros ne quitte
pas `(133,199,16)` ni Idle. Aucun changement de `G0x0047`
ni des autres flags, des volumes des autres acteurs, de
l'inventaire, des portails ou de la table des cartes.
Aucune naissance, destruction, écriture de cellule ou
activité d'effet; pas de changement BGM, nouveau warp ni
fondu. Le marqueur voix et la fermeture n'établissent pas
de lecture audible en harnais.

Build solution et **361 tests ciblés réussis**, dont les sept
bancs 252/253 précédents, 301/302, 358/372, `PortalDetectionTests`
et `ImmediateLocalDialogueTests` avec les sept exclusions.
Les **49/56** références natives, dont 302/9 et 372/8,
restent inchangées. **🧪 Hors preuve :** reprise effective de
B, retour du contrôle et suite de la gate, trajet vers 253/7,
vrai chargement par `GameManager` et recette en jeu.

## T2.2.205 : premier retour du contrôle sur 253 et approche statique du coffre

`Map253ReconstructedNorthArrivalReturnsControlOnTheFirstTickAfterT8002`
rejoue les **2508 échantillons** de
[T2.2.204](#t22204--fermeture-de-la-troisième-boîte-et-relais-t8002-sur-253).
Les huit bancs 252/253 précédents conservent leurs arrêts.
Il s'agit de la seule arrivée reconstruite via `ArcArrival`
`(132,296,0, animation 0x36, direction 0x10)`, sans seed,
bottes, remappage ni autre pose. Après 2508, le budget est
**un seul tick neutre** à 50 Hz : le décodage ne contient
aucune autre suspension entre la lecture de `T0x8002` et
la fin de B lorsque ce bit est posé.

| Échantillon (trace = échantillon − 1) | Résultat observé |
|---|---|
| 2508 | B est encore sur `@78`, verrou `0x04`, `G0x0047` clair. C0 a posé `T0x8002` et suspend à `@177`. |
| 2509 | B `36 02 80 @78` lit le mot temporaire `0x0F` et rend 3, contrôle toujours `0x04`; `05 47 00 @81` pose `G0x0047` (mot global `0x00 → 0x80`) sans toucher au verrou; `11 @84` rend le contrôle (`0x04 → 0x00`) et B termine à `FF @85`. C0 `@177` et C1 `@248` passent ensuite, sans reprise. Arrêt sur ce premier échantillon libre. |

Le héros reste immobile à `(133,199,16)`, direction `0x10`,
Idle, axes nuls, masque `0x10041`, appui plat à Z16, sans
contact, plateforme ni latch. C0 reste à
`(205,52197265625;135,646484375;16)` et C1 à `(132,648,16)`.
Les six records `0,1,6,7,8,9` gardent leurs volumes; A ne
repasse pas. Seul `G0x0047` change : aucune naissance,
destruction, boîte, activité d'effet, variation BGM, écriture
de cellule, modification d'inventaire, de portail ou de table
des cartes. Pas de warp ni de nouveau fondu. Le bit est
observé dans la banque persistante en mémoire, sans vérifier
son écriture sur disque ni son rechargement.

**Une seule approche candidate, non jouée.** Dans les données
de 253, le coffre 7 est ancré à `(180,120,16)`; son volume
mesuré à l'arrêt est `[168,191) × [113,128) × [16,31)`.
Sa racine reste `F:131 @320`, `0D 09 00 FF` (`Shared_S009`),
non appelée. Depuis `[123,144) × [192,207) × [16,48)`, partir
plein nord n'est pas admissible : le sol à `(133,191)` monte
à Z32 pour un seuil de marche de 3 px. Les deux enveloppes
ci-dessous sont à Z16, normales `+Z`, valeurs brutes de
marche et propriété de sol nulles avec masque `0x10041`.
La première n'intersecte aucun autre acteur; la seconde
n'intersecte que le coffre à l'extrémité sud de son volume.
Elles restent dans `MapEvents/0 B:129` (cellules `0..19,
6..29`), hors `MapEvents/1` et de tous les portails. Si B
était réévalué avec le bit global conservé, `30 47 00 39 00
@28` branche vers `@85`; ce nouveau passage n'a pas été joué.

| Segment envisagé | Volume balayé en lecture seule et borne | Point d'arrêt à vérifier avant de poursuivre |
|---|---|---|
| Droite, depuis `(133,199,16)` | `[123,192) × [192,207) × [16,48)`. Animation marche : vitesse est 2,4375 px/tick, rampe de deux ticks. **Au plus 19 ticks**; estimation d'un premier demi-pas puis 18 pleins : `X=178,09375`. | Relâcher à la première entrée dans `X=178..181` ou au budget; arrêter avant tout pas qui sortirait de l'enveloppe, au premier obstacle, ou si Y/Z changent. |
| Neutre, puis virage | Idle vitesse 0, rampe de deux ticks : **au plus deux ticks** pour annuler la force est; résidu estimé de 1,21875 px, soit `X=179,3125`. | Pas de diagonale. N'engager Haut que si la force est nulle et que `X=178..181`, `Y=199`, `Z=16` et la nouvelle empreinte ont été confirmés. Sinon arrêter sans corriger par un autre itinéraire. |
| Haut, vers la face sud du coffre | `[168,192) × [126,375;207) × [16,48)`, un pas de marge à travers le plan `Y=128`. Vitesse nord 1,625 px/tick, rampe de deux ticks; **au plus 42 ticks** pour 64 px de racine vers `Y=135`, marge comprise. | Arrêter à la première approche `Y=135..136,625`, au premier contact (seul le coffre 7 sur H2 correspond au contact prévu), à toute perte d'appui, déviation ou fin de borne. Aucun Carré. |

La marge latérale est étroite : vers l'ouest `(167,127)`
est à Z32; vers l'est `(192,152)` est à Z32. Le modèle
de pas est déduit des animations et du sol de ce montage;
l'adoption du pad, le freinage, le volume live au moment
du virage, un éventuel déplacement des acteurs après
2509 et le contact ou le latch du coffre restent
à vérifier. Aucun de ces segments (budget cumulé maximal
de **63 ticks**) n'a été exécuté, ni déduit de 302.

Build solution et **362 tests ciblés réussis**, dont les huit
bancs 252/253 précédents, 301/302, 358/372, `PortalDetectionTests`
et `ImmediateLocalDialogueTests` avec les sept exclusions.
Les **49/56** références natives, dont 302/9 et 372/8,
restent inchangées. **🧪 Hors preuve :** vrai chargement par
`GameManager`, rechargement du flag, trajet et interaction
avec 253/7, recette en jeu.

## T2.2.206 : première approche du coffre 253/7 sans interaction

`Map253ReconstructedNorthArrivalStopsAtTheChest7ApproachWithoutInteracting`
rejoue les **2509 échantillons** de
[T2.2.205](#t22205--premier-retour-du-contrôle-sur-253-et-approche-statique-du-coffre).
Les neuf bancs 252/253 précédents conservent leurs arrêts.
Il s'agit toujours de la seule arrivée reconstruite via
`ArcArrival` `(132,296,0, animation 0x36, direction 0x10)`,
sans seed, bottes, remappage ni autre pose. Après `G0x0047`
et le retour du contrôle à 2509, le héros part de
`(133,199,16)` dans **la même visite**, sans repositionnement.
Une seule suite de directions réelles à 50 Hz : Droite,
neutre, Haut. Aucun Carré après 2509.

**Contrôles avant chaque segment.** L'empreinte du héros
s'étend de −10 à +11 sur X, de −7 à +8 sur Y et de Z16
à Z48; masque `0x10041`, seuil de marche 3 px. Les trois
enveloppes ci-dessous sont échantillonnées sur le terrain
live : Z16, normale `+Z`, marche et propriété de sol brutes
nulles. Aucun autre volume dans les balayages est et neutre.
Dans l'enveloppe nord prolongée à titre de marge, seul le
coffre 7 empiète, à sa face sud (`Y=128`). Une fois à l'arrêt,
le volume réel tient dans la colonne `[168,192)` avec
**1,3125 px à gauche**, **1,6875 px à droite** et
**5,20947265625 px vers le volume de C0** sur X. Le test
vérifie sa force nulle et la bande de racine `X=178..181`
avant de tourner au nord. Le rebord en `Y=192` interdit
toujours un départ directement au nord depuis `X=133`;
aucun détour ni seconde approche.

| Segment et enveloppe live | Mesure |
|---|---|
| Droite, `[123,192) × [192,207) × [16,48)`, **19 ticks max.** | 2510–2528, direction `0x18`, animation 1. H1 `+1,21875` puis `+2,4375` px/tick, demandés et réalisés; H2 nul. Première entrée dans la bande à 2528 : `(178,09375;199;16)`. |
| Neutre, `[168,09375;190,3125) × [192,207) × [16,48)`, **2 ticks max.** | À 2529, relâchement de Droite, Idle, direction `0x18`; résidu H1 `+1,21875` jusqu'à `(179,3125;199;16)`. À 2530, même position et forces courantes et cibles XY nulles. |
| Haut, `[169,3125;190,3125) × [126,375;207) × [16,48)`, **42 ticks max.** | 2531–2569, direction `0x10`, animation 1, X stable. H2 `−0,8125` puis `−1,625` px/tick, demandés et réalisés; H1 nul. À 2568, `Y=138,0625` est encore hors de la bande d'approche `135..136,625`. À 2569, premier échantillon dans la bande : `(179,3125;136,4375;16)`, bord nord de l'empreinte à `Y=129,4375`, à **1,4375 px** de la face du coffre. |

Le banc s'arrête après **60 des 63 ticks autorisés**, au
premier seuil d'approche, sans contact, latch ou tentative F.
Le dernier tick mesuré porte encore la force nord `−1,625`;
aucun tick de freinage, de contact ou d'interaction n'est
exécuté après l'arrêt. Le coffre garde son volume
`[168,191) × [113,128) × [16,31)` et sa racine exclue
`F:131 @320` (`Shared_S009`), jamais appelée.

À chaque tick du trajet : B `@85` termine, puis C0 `@177`
et C1 `@248` attendent; ni A ni F ne passent. Le contrôle
reste `0x00`, `G0x0047` posé et le mot temporaire `0x0F`
inchangé. Aucun écrêtage, blocage d'entité, changement
d'appui ou de Z; les autres acteurs gardent leurs volumes.
Aucune naissance, destruction, boîte, activité d'effet,
variation d'état BGM, écriture de cellule ou modification
d'inventaire, de portail ou de table de cartes. Aucun
nouveau warp ou fondu.

Build solution et **363 tests ciblés réussis**, dont les neuf
bancs 252/253 précédents, 301/302, 358/372, `PortalDetectionTests`
et `ImmediateLocalDialogueTests` avec les sept exclusions.
Les **49/56** références natives, dont 302/9 et 372/8,
restent inchangées. **🧪 Hors preuve :** contact et interaction
avec 253/7, vrai chargement depuis 252 par `GameManager`,
persistance sur disque et recette en jeu.

## T2.2.207 : une prise au pad et libération du latch de 253/7

`Map253ReconstructedNorthArrivalTakesChest7OnceAndStopsAtLatchRelease`
rejoue à l'identique les **2569 échantillons** de
[T2.2.206](#t22206--première-approche-du-coffre-2537-sans-interaction),
sans seed ni repositionnement. Les dix bancs 252/253 précédents
gardent leurs arrêts. Le nouveau segment reste dans la même visite
reconstruite, au vrai pad à 50 Hz.

**Un seul Haut.** À `(179,3125;136,4375;16)`, la force nord
`−1,625` demande `Y=134,8125`. Le balayage entier du héros
`[169,3125;190,3125) × [127,8125;144,4375) × [16,48)`
repose sur un sol plat Z16 (`+Z`, marche et propriété brutes
nulles, masque `0x10041`, seuil 3 px). Seul le coffre 7 empiète
sur ce balayage; la sonde live trouve la pose affleurante
`Y=135` libre et désigne le coffre seul à la pose demandée.
À **2570**, H1 reste nul et libre; H2 passe de `−1,625`
demandé à `−1,4375` réalisé, tronqué uniquement par le coffre.
`XCollisionEntity` désigne 7, `ForceAdjusted=0`; le héros est
à `(179,3125;135;16)`, encore au nord (`0x10`), sans latch ni F.

**Une seule prise.** Carré à **2571**, après relâchement de
Haut. Le latch capture le coffre `(180;120;16)`, orientation
`Index2=0`, ainsi que la pose du héros et sa direction `0x10`.
Ordre observé : B `@85`, C0 `@177`, C1 `@248`, puis
`F:131 @320` (`0D 09 00` : `Shared_S009`, mode 0) et
`FF @323`. Le menu porte `MenuOpen=0x08`, pas
`MessageBox=0x10`. Le coffre reste à la direction courante et
cible `0x00` et à l'animation 0; la direction calculée vers
le héros est déjà `0x00`, donc cette approche ne distingue
pas une rotation automatique d'une absence de rotation.
Une seule page (`Shared_S009_p0`), sans choix, masque de
fermeture 3 : 108 jetons dont 105 glyphes, deux sauts de
ligne, aucun défilement observé. Le plafond de frappe
est de **490 ticks** : 18 d'entrée, au plus `4 × (108+1)`
pour les jetons et la fin, plus `2 × 18` par précaution
pour les sauts de ligne. L'extension entière est bornée à 3082.

| Échantillon | Observation |
|---|---|
| 2590 | Premier glyphe; frappe naturelle, pad neutre. |
| 3018 | Page complète, en attente de fermeture, après 447 ticks neutres. |
| 3019–3020 | Un front Carré à 3019; consommé par le dialogue à 3020, au relâchement. |
| 3038 | Fermeture après 18 ticks de glissement. Contrôle `0x00`, forces XY nulles, latch encore présent. Les scripts, gelés durant le menu, reprennent avec B `@85`, C0 `@177`, C1 `@248`. |
| 3039 | Un seul Bas après contrôle du balayage `[169,3125;190,3125) × [128;143,8125) × [16,48)` sans obstacle. H2 `+0,8125` demandé et réalisé, H1 nul. Héros à `(179,3125;135,8125;16)`, direction `0x00`, animation 1. Arrêt au premier échantillon sans latch. |

Sur l'extension : A absent, B quatre passages, C huit,
F deux instructions au seul tick de prise. Aucun autre
contact, mouvement du coffre, changement d'appui, naissance
ou retrait d'acteur. `G0x0047` reste posé (`0x80`), mot
temporaire `0x0F`; inventaire, autres flags, portails et
table de cartes inchangés. Pas d'effet actif, écriture de
cellule, warp ni fondu. État BGM stable (index 0, aucune
voix active, reset ou fondu BGM); le banc sans lecteur audio
ne prouve pas l'absence de son audible dans le jeu.

Build solution et **364 tests ciblés réussis**, dont les dix
bancs 252/253 précédents et les sept exclusions. Le coffre
253/7 reste exclu, sur le programme historique; les **49/56**
références natives restent inchangées. **🧪 Hors preuve :**
vrai chargement depuis 252 par `GameManager`, revisite,
persistance sur disque et recette en jeu. Aucun succès de
chargement ou gain d'inventaire n'est déduit de cette prise.

## T2.2.208 : différentiel natif/legacy du coffre 253/7

Deux builds de la même solution, à partir de `f36fff39`,
rejouent la scène complète et le même corridor sans seed
ni repositionnement, de l'adoption à l'échantillon **3039**.
Le build expérimental ne diffère que par le tuple
`253/Entities/7/F:131 @320 → Shared_S009` (`0x09`, mode 0,
`FaceHero: false`). Les attentes du banc ne modifient pas
le dispatch.

Au **tick de trace 2570** (échantillon **2571**), le legacy
exécute `0D 09 00 @320` (`Implemented`, taille 3) puis
`FF @323` (`End`, taille 0). Le build natif n'émet aucune
instruction F : seul le coffre 7 passe en F, sur l'unique
prise au pad, dans les deux builds. Le corps exporté
`0D 09 00 FF` ne contient pas d'opcode de rotation, et le
tuple ne demande pas de tourner. La direction courante et
cible du coffre comme la direction calculée vers le héros
valent `0` : ce cas aligné ne prouve aucune parité
dynamique hors axe.

Après vérification puis retrait de cette seule paire legacy,
**3 040 états** (0–3039) et **8 457 instructions ordonnées**
(2 599 B, 5 858 C, aucun A ni F après masque) concordent
octet pour octet. La capture compare aussi tailles,
opérandes et états d'interprétation observés, sans
publier le texte des dialogues. SHA-256 commun :
`C86C503B2DEFB41278581A501DF0CE7F7D47B0064337482BA6BF06C9879F472E`.

Les deux captures concordent sur la naissance des acteurs,
le verrou initial et les trois messages de la scène, les
relais temporaires, puis `G0x0047` posé et le contrôle rendu
à **2509**. Même pad, même appui et mêmes forces jusqu'au
contact exclusif à **2570** en `(179,3125;135;16)`. Même latch
et même `MenuOpen` à **2571**, sans `MessageBox`; même
fermeture à **3038**, même recul jusqu'à libération du latch
à **3039** en `(179,3125;135,8125;16)`. Acteurs, inventaire,
autres flags, cellules, effets, indicateurs BGM et transitions
ne divergent pas.

**Reproduction historique (`34d8915a`).** Sur l'export autorisé en lecture seule
(`ALUNDRA_DIALOGUE_TEST_EXPORT`), construire sans le tuple
et exécuter `FullyQualifiedName~Map253NorthChest7DispatchCapture`
avec `ALUNDRA_MAP253_CHEST7_EXPECT_NATIVE=0` et
`ALUNDRA_MAP253_CHEST7_CAPTURE` pointant sur un fichier
temporaire. Ajouter uniquement
`(253, 7, 131) => (0x09, ImmediateMenuMode, FaceHero: false),`
dans `Alundra/Events/EventProgramRunner.ImmediateLocalDialogues.cs`,
reconstruire et répéter avec l'attente `1` et un autre
fichier. Comparer les octets sans afficher les captures.
Les préfixes SHA-256 de la DLL chargée sont `4ABA505D`
en legacy et `8876011A` en natif; la DLL reconstruite
après retrait du tuple retrouve exactement son SHA-256
legacy.

Sans capture et avec l'attente native forcée, seule
`Map253NorthChest7DispatchCapture` échoue sur `@320/@323`
au tick 2570 (**364 réussites, 1 échec attendu**). Avec
l'attente legacy, les **365 tests ciblés** passent, dont
les onze bancs 252/253 précédents, 301/302, 358/372,
`PortalDetectionTests` et `ImmediateLocalDialogueTests`,
avec les sept exclusions dont 253/7 et 358/12.
Le sélecteur conserve **49/56** références natives.
Aucun tuple ni crochet de production ne reste. **🧪 Hors
preuve :** vrai chargement depuis 252, revisite,
sauvegarde, audio audible et recette en jeu.

## T2.2.209 : seul le F du coffre 253/7 devient natif

Seul `253/Entities/7/F:131 @320 → Shared_S009` est activé
(`0x09`, mode 0, `FaceHero: false`).
`ExportedEntryMap253ChestSharedMenuMatchesLegacy` garde le tuple
et seule l'exclusion correspondante est retirée. Le recensement
de [T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes indexées et lisibles**, sans diagnostic
de compagnon ni de balayage, et **50/56 références natives**.
Les six exclusions concordent avec les gardes exactes :
`10/116/F:150`, `242/4/F:131`, `249/6/F:131`, `298/9/F:136`,
`331/116/F:150` et `358/12/F:131`.

`Map253NorthChest7NativeMatchesLegacyThroughTheRetreat` remplace
la capture historique par un différentiel permanent dans le même
build. Il rejoue la même arrivée et le même pad en natif par
défaut, puis en legacy via
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)` avant
le premier tick, sans variable de comparaison, fichier ni nouveau
crochet. Les onze bancs 252/253 précédents, dont la prise legacy
autonome, sont conservés.

Le banc exige d'abord les seules instructions legacy
`0D 09 00 @320` (`Implemented`, taille 3) et `FF @323`
(`End`, taille 0) au **tick 2570**, échantillon **2571**, et
l'absence de F interprété en natif. Après retrait de cette seule
paire, les **3 040 états** (0–3039) et **8 457 instructions**
(2 599 B, 5 858 C) concordent en mémoire octet pour octet,
tailles, opérandes et états d'interprétation observés compris.
Même naissance des acteurs, verrou initial, messages et relais
de la scène; `G0x0047` est posé et le contrôle revient à **2509**.
Même corridor jusqu'au contact exclusif à **2570**, même latch
et `MenuOpen` distinct de `MessageBox` à **2571**, même fermeture
à **3038**, puis libération du latch au premier Bas à **3039**
en `(179,3125;135,8125;16)`. Aucun autre acteur, flag, inventaire,
effet ou indicateur de transition ne diverge.

Le coffre et la direction vers le héros valent tous deux `0`.
Le corps `0D 09 00 FF` sans opcode de rotation et
`FaceHero: false` établissent l'absence de rotation
statiquement, pas une preuve dynamique hors axe.

Build solution et **365 tests ciblés réussis**, dont les onze
bancs 252/253 précédents, le différentiel permanent, 301/302,
358/372, `PortalDetectionTests` et `ImmediateLocalDialogueTests`
avec les six exclusions. **Recette en jeu en attente (🧪)** :
vrai chargement depuis 252 par `GameManager`, audio, visuel,
autres branches, revisite et sauvegarde/rechargement.
**Aucun nouveau candidat borné** : le
[relevé de T2.2.190](#t22190--quatre-coffres-exclus-comparés-sur-export)
ne qualifie pas les B concurrents et leurs conditions à l'arrivée
sur 298/9. Aucun autre rejeu ni activation.

## T2.2.210 : le portail nord 248/0 demande 249

`Map248NorthPortalStopsAtTheFirstWarpOrObstacleFromTheExportedCenter`
qualifie uniquement la source de l'entrée vers 249/6 identifiée
en [T2.2.190](#t22190--quatre-coffres-exclus-comparés-sur-export).
`world-index.json` résout 248 en `Inoa-248.world` et 249 en
`Inoa (inner)-249.world`; seul 248 est monté dans `ArcRun`,
avec contrôleur réel, préfabriqués et scripts de la source.
Pas de bottes, seed, remappage ni autre pose. Les coordonnées
et mesures sont celles de 248, pas une reprise des mesures de
252.

**Avant le pad.** Dans l'export `map_248.json` / `Inoa-248.tileMap`,
`Portals/0` est le seul portail à `(30,26)`, monocellule :
`Flags=0x5001`, destination logique 249, cellule `(5,18,0)`,
Haut (`0x1000`, index 1), arrivée d'indice 1 (`0x10`).
La table d'ID résout encore `248 → 248` et `249 → 249` après
le neutre d'ancrage et avant chaque entrée Haut. Le centre
source `(732,424,160)` vient de `Height=10` en unités de
16 px, pente brute 4 (bas deux bits nuls), marche brute 0,
propriété de sol `0x80`. L'empreinte
`[722,743) × [417,432) × [160,192)` repose à Z160, normale
`+Z`, masque `0x10041`, seuil de marche 3 px. Le sol de
portail est confirmé sur toute la bande utile jusqu'à
`Y=416`. Au nord, la cellule `(30,25)` a `Height=16`,
pente brute 7; la première rangée au-delà du bord mesure
Z242..256 sous la largeur du héros. Le seul autre volume
collidable est celui du record 0,
`[626,646) × [865,879) × [16,48)`, hors des balayages;
la sonde live reste libre jusqu'à la pose affleurante
`Y=423`. Après le neutre : contrôle `0x00`, pas de latch,
boîte ou demande; bits de terrain AND/OR `0x8000`. Le
fondu logique d'entrée de 248 n'est pas encore terminé
mais ne verrouille pas le pad.

**Scripts et effets à l'ancre.** Au neutre, les onze racines
B `@52/@176/@304/@336/@372/@396/@428/@488/@588/@700/@800`
passent. Le relais `B:135 @428` attend `T0x8065` (clair) :
seul `0x36 @428` est tracé, sur les trois ticks, sans
remappage ni `0x53`. `B @488/@588` trace `BD/BF` dégradés
à `488/491/588/591`, puis attend; aucun opcode inconnu
ni garde de boucle. Les quinze acteurs présents passent
de `Loaded` à `Normal`; `A @48/@51` passe pour les deux
records à programme A. Six effets de chargement (records
0–4 et 6) et quatre `A2 @800/@808/@816/@824` du record 5
donnent **dix effets actifs**, tous animation 0. Les quatre
`A2` placent leurs effets à `(732;424;160)`,
`(1116;344;160)`, `(300;536;160)` et `(636;872;16)`, chacun
avec `+1` en Z fixe 16.16. Ensemble inchangé jusqu'à l'arrêt.
`B @52` refait ses tests de zone aux ticks Haut; C `@860`
reprend à `@861` sur le deuxième. Aucun F ni warp scripté.

| Échantillon, à 50 Hz | Pad et arrêt |
|---|---|
| 1 | Neutre, héros immobile à `(732;424;160)`, direction `0x00`, Idle. |
| 2 | Premier Haut, direction `0x10` (index 1), animation 1. H2 `−0,8125` demandé et réalisé, jusqu'à `(732;423,1875;160)`. Aucun contact ni demande. |
| 3 | Deuxième Haut tenu : H2 `−1,625` demandé, `−0,1875` réalisé, tronqué uniquement par le rebord du terrain. H1 nul, aucun obstacle d'entité. À `(732;423;160)`, même direction et animation, le portail 0 arme la **première demande vers 249** et le fondu de départ. Arrêt immédiat, 2 Haut sur 8 au plus. |

La demande en attente résout
`Maps\Inoa\Inoa (inner)-249\Inoa (inner)-249.world` et
transporte `(132,296,0, animation 0x36, direction 0x10)`,
effet de transition 0. Au départ, le héros reste sur 248,
avec `0x8000` en AND/OR et contrôle `0x00`. Aucun changement
d'inventaire, de flag global/temporaire, de cellule, d'acteur
ou de portail; état BGM inchangé, sans lecteur de son.

Build solution et **366 tests ciblés réussis**, dont les
permanents 253/7, 302/9 et 372/8 et les six exclusions,
dont 249/6 et 358/12 (**50/56** références natives inchangées).
**🧪 Hors preuve :** consommation de la demande par
`GameManager`, chargement de 249, hauteur stabilisée,
scène et interaction de 249/6, audio et recette en jeu.

## T2.2.211 : premier neutre de l'arrivée reconstruite sur 249

`Inoa249NorthArrivalQualificationTests` rejoue le banc 248/0
jusqu'à sa première demande, ferme cet `ArcRun`, puis ouvre un
`ArcRun` distinct avec l'arrivée mesurée. La table de résolution
est identique dans les deux bancs. La demande vise `map_249.json`
(carte et index 249, `Maps\Inoa\Inoa (inner)-249`) à
`(132;296;0)`, animation `0x36`, direction `0x10`, effet 0.
Le portail réciproque 249/0 à la cellule `(5;18)` pointe vers
248 `(30;26;0)`; aucun retour n'a été demandé.

Les mots persistants des deux bancs sont identiques; `G0x01E0`,
`G0x01E1` et `G0x01E5` sont tous à 0 sans seed ni modification.
L'inventaire n'est **pas** hérité : le banc source sans arrivée
initialise les slots 3, 35 et 51, tandis que le banc destination
avec `ArcArrival` ne fait pas cette initialisation et reste vide.
Aucun objet n'est injecté; les instructions prises sur cet unique
tick ne consultent pas l'inventaire.

L'adoption relève le héros de Z demandé 0 à **Z16**. La cellule
`(5;18)` a une hauteur brute 1, pente brute 4 (bits de pente 0),
marchabilité 0 et sol `0x80`. Le volume vivant du héros
`[122,143) × [289,304) × [16,48)` échantillonne un appui plat à
Z16, normale `+Z`, masque `0x10041`, seuil de marche 3 px.
Aucun volume collidable ne le coupe. À l'adoption, les valeurs
courantes d'animation et de direction sont `~0x36` et `~0x10`;
la cible est déjà Idle 0 au nord. Au premier neutre (échantillon
1, trace tick 0), le héros reste à `(132;296;16)`, ancré sans
plateforme, direction `0x10` (index 1), Idle 0 courant et cible,
bits de portail `0x8000` en AND/OR. Ce reset du harnais ne
montre pas une animation de chargement en jeu.

| Racine | Conditions et exécution au tick 0 |
|---|---|
| `MapEvents/0 B:129 @40` | Rectangle `(24;7)..(43;30)`, hors ancre; aucune instruction. |
| `MapEvents/1 B:130 @140` | Rectangle `(0;6)..(19;29)`. `G0x01E5` clair fait tomber `@140` à `@145`; `G0x01E0` clair branche sur `@177`. `@177` active le record 5, `@179` déplace le record 0; premier arrêt `00 @187`, PC suivant `188`, contrôle `0x00`. |
| `MapEvents/2 B:131 @380` | Pleine carte. `G0x01E0` clair fait tomber à `A6 00 @385` (arrêt BGM), puis `FF @387`. Déjà silencieux; indicateurs BGM inchangés, pas de lecteur de son. |
| `MapEvents/3 B:132 @388` | Rectangle `(0;6)..(43;30)`. `00 @388` seulement; le test de zone, la boucle et la lecture de `G0x01E0 @397` ne sont pas atteints. |
| `MapEvents/4 B:133 @428` | Pleine carte. `02 @428` saute directement à `FF @451`. |
| `Entities/5 A:129 @32` | `63 @32` efface des bits bas de l'acteur, puis `FF @36`. Pas de reprise de `C:129 @452` sur ce tick. |

Le décodage de `B @140` donne aussi deux chemins **non exercés** :
`G0x01E5` posé saute à `FF @379`; `G0x01E0` posé passe par la
pose du record 0 à `@150` puis le test `G0x01E1 @158` (clair
vers `@379`, posé vers l'activation et le déplacement du record 1).
`G0x01E1` est mesuré, mais n'est donc pas lu dynamiquement.
Dans la branche prise, le prédicat `@188`, sa boucle `@195`,
la pose de `G0x01E0 @198` et le verrou `@201` restent au-delà
de l'arrêt.

Trace complète : **11 B puis 2 A**, aucun C/F. Les records
`0,4,6,7,8` passent de `Loaded` à `Normal`; seul le record 5
naît, à `(108;152;32)`, volume
`[96,120) × [144,160) × [32,48)`, flags `0x230080` après A.
Le record 0 passe de `(204;136;16)` à `(108;136;16)`; les autres
gardent leur volume et leurs flags. Pas de naissance des records
1, 2 ou 3, ni de dialogue, latch, verrou, demande de warp,
effet actif, écriture de cellule ou mutation des flags, de
l'inventaire local ou des portails.

Build solution et **367 tests ciblés réussis**, incluant 248/249,
les précédents, les permanents 253/7, 302/9 et 372/8 et les
six exclusions (50/56 références natives inchangées). **🧪 Hors
preuve :** consommation par `GameManager`, véritable chargement,
continuité de l'inventaire, suite de la scène, autres branches,
trajet et interaction du coffre 249/6 (toujours exclu), audio,
visuel, revisite et sauvegarde. Aucun tick supplémentaire.

## T2.2.212 : deuxième neutre de l'arrivée reconstruite sur 249

Le banc d'un neutre de T2.2.211 reste autonome. Le nouveau banc
rejoue la même demande 248/0, la même adoption et les mêmes
13 instructions du premier neutre, puis ne donne qu'un neutre
supplémentaire. Aucun inventaire n'est copié. Les scripts
exécutés sur ce tick lisent la position du héros, `Result`,
`G0x01E0`, les états de script et la position d'un acteur, pas
l'inventaire. La locomotion consulte les bottes : les slots
`0x1A..0x1C` ne sont possédés dans aucun des deux bancs. Le pad
ne sollicite ni arme ni objet. La différence d'inventaire ne
bloque donc pas cette mesure, sans établir sa continuité.

**Seuil B.** `3B @188` teste le héros, pas Jess ni le record 5.
Le prédicat écrit `Result=1` si ses trois coordonnées de case
sont dans la boîte inclusive `X=10..13, Y=21..22, Z=1..3`
(pixels `X∈[240,336)`, `Y∈[336,368)`, `Z∈[16,64)`).
À `(132;296;16)`, case `(5;18;1)`, `Result=0`. `04 @195`
prend le saut signé `−8` en cas de faux, donc `@187`, dont le
`00` laisse de nouveau le PC à `188`. Le chemin vrai continuerait
à `@198` pour poser `G0x01E0`, puis au verrou `@201`; ni l'un ni
l'autre n'est atteint.

| Ordre au tick 1 (échantillon 2) | Reprise observée |
|---|---|
| `B @140` | `3B @188 → 04 @195 → 00 @187`, premier arrêt, contrôle libre. |
| `B @380` | Encore sur `FF @387`, sans relire le flag ni arrêter de nouveau le BGM. |
| `B @388` | `3B @389` teste `(39..40;8..10;2..3)` : faux, donc `4A @396` ne redémarre pas. `30 @397` lit `G0x01E0` clair, puis `BD @402` et `BF @405` demandent le son `0x1E` et son mix `0x3C/0x3C`. Sans lecteur, ces deux instructions sont dégradées; `37 @410` initialise l'attente `0x4B`, compteur 0, PC 410. |
| `B @428` | Encore sur `FF @451`. `B @40` reste hors zone. |
| `C @452` du record 5 | Premier passage : `89 @452` prend le record 0 comme référence et place le record 5 à son décalage `(0;16;20)`. `00 @461` s'arrête avec PC 462; aucun redémarrage `49 @462` exercé. |

**11 B, puis 2 C**, aucun A ni F. Le seul changement de volume
est celui du record 5, de Z `[32,48)` à `[36,52)`, aux mêmes
`X [96,120)` et `Y [144,160)`. Il reste `Normal`, flags
`0x230080`. Les autres acteurs restent `Normal` et conservent
leurs volumes et flags; aucune naissance.
Le héros reste au nord, Idle, posé sur Z16, contrôle `0x00`.
Pas de dialogue, latch, écriture de cellule ou mutation des
flags, de l'inventaire local, de la table de cartes ou des
portails. Pas de warp ni d'effet actif; indicateurs BGM stables.

**Un seul corridor statique**, sondé sans pad ni déplacement :
`(132;296;16) → (132;264;16) → (324;264;16) → (324;336;16)`.
Depuis 249/0, il remonte en colonne 5, traverse la ligne 16
vers la colonne 13 et descend jusqu'à la première ligne du seuil
(case `(13;21;1)`). Le volume du héros translaté le long de ce
tracé échantillonne un sol walkable plat à Z16, normale `+Z`,
masque `0x10041`; la sonde ne trouve aucun obstacle d'acteur
et l'ancre ne traverse aucun autre portail. Le seuil n'a pas été franchi en jeu;
ce relevé ne prouve ni le trajet au pad ni la branche vraie.

Build et **368 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** vrai chargement par `GameManager`, continuité
de l'inventaire, troisième tick, branche vraie, verrou et suite
de scène, contact avec le coffre 249/6 (toujours exclu), audio,
visuel, revisite et sauvegarde. Aucun changement de production.

## T2.2.213 : premier tronçon nord en 249

Les deux bancs neutres restent autonomes. Le troisième reconstruit
la même arrivée de 248/0, vérifie les **26 instructions** des deux
neutres, puis ne donne que Haut. Ni inventaire, ni pose, ni flag
ne sont injectés. Le mouvement n'utilise pas d'action d'objet et
les deux bancs n'ont pas de bottes. Les branches B/C atteignables
sur ce tronçon ne consultent pas l'inventaire.

Avant le pad, l'enveloppe du volume balayé, y compris le débord
possible d'un pas sous Y264, couvre `X [122,143)`, `Y [255,304)`,
`Z [16,48)`. Les sondes retrouvent le sol plat walkable Z16
(`+Z`, masque `0x10041`) en colonne 5, lignes 15 à 18, sans
obstacle ni intersection avec les acteurs mesurés. Jess (0) et
le record 5 déjà relevé sont hors du volume, à `(108;136;16)`
et `(108;152;36)`; C replace 5 à partir de 0 sans modifier la
pose déjà observée. Le portail 249/0 occupe seulement `(5;18)`;
ses flags `1` exigent Bas et la direction sud (index 0).
Il n'y a pas d'autre portail sous l'ancre sur le tronçon.
La colonne 5 ne peut pas satisfaire `B @188` (colonnes 10–13
et lignes 21–22), ni le prédicat concurrent de `B @389`;
l'attente de ce dernier est encore à `@410` (75 ticks).

| Haut tenu | Y du héros à X132, Z16 | Bits de portail AND / OR |
|---|---:|---|
| 1 (échantillon 3) | 295,1875 | `0x8000 / 0x8000` |
| 2 | 293,5625 | `0 / 0x8000` |
| 6 | 287,0625 (case `(5;17)`) | `0 / 0x8000` |
| 11 | 278,9375 | `0 / 0` |
| 20 (échantillon 22) | 264,3125 | `0 / 0` |
| **21 (échantillon 23, trace 22)** | **262,6875, premier échantillon Y≤264** | `0 / 0` |

H2 demandé et réalisé : `−0,8125` au premier Haut, puis
`−1,625 px/tick`; H1 nul. Le héros reste au nord `0x10`, animation
de marche 1, posé sans plateforme. Pas de contact, perte d'appui,
warp, dialogue ni verrou avant l'arrêt (21 Haut sur 26).
À l'arrêt, `ForceY` et `FinalForceY` valent encore `−106496`
en 16.16 (`−1,625 px/tick`) malgré `Velocity=(0;0;0)` côté
contrôleur. Aucun tick de relâchement, de freinage ou de pivot
n'est joué, et la pose n'est pas ramenée à Y264.

Chaque Haut répète **6 B puis 3 C** (189 instructions au total) :
`B @188` renvoie faux, `04 @195` saute de `−8` à `00 @187`
et laisse le PC à 188; `FF @387`, `37 @410` (compteur 1→21,
toujours suspendu), puis `FF @451`. C redémarre de `49 @462`
sur `89 @452`, réaffecte la même pose au record 5 puis s'arrête
à `00 @461` (suite `@462`). Aucun A/F, nouvel acteur, changement
de volume d'acteur, de cellule, d'inventaire local, de flag
global/local ou de portail; `G0x01E0` reste clair. Aucun effet
actif ou changement d'indicateur BGM.

Build et **369 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** freinage, pivot ou axe est/sud, seuil sud et
verrou, suite de scène, coffre 249/6 (toujours exclu), vrai
chargement, continuité de l'inventaire, audio, visuel, revisite
et sauvegarde. Aucun changement de production.

## T2.2.214 : freinage et début du tronçon est en 249

Les trois bancs précédents restent autonomes. Le nouveau banc
rejoue deux neutres puis 21 Haut, jusqu'à `(132;262,6875;16)`,
avec `ForceY=FinalForceY=−106496` en 16.16 (`−1,625 px/tick`).
Il ne remet ni pose, ni flags, ni inventaire à zéro.

Le balayage préalable couvre le freinage nord possible sur huit
ticks, jusqu'à Y249 par prudence. Après le freinage mesuré, le
volume est sondé sur la vraie ligne **Y261,875** jusqu'à X327
(X324 plus le débord arrondi d'un pas). L'enveloppe sur l'axe est
est `X [122;338) × Y [254,875;269,875) × Z [16;48)`.
Appui plat walkable Z16 (`+Z`, masque `0x10041`), pas de sol de
portail ou de volume d'acteur dans ces bandes. Le portail
réciproque `(5;18)` est derrière cette empreinte; le héros ne
croise aucun autre portail. Le record 0 et le record 5 déjà
placé par C restent à `(108;136;16)` et `(108;152;36)`.

Avant le pad, `B @410` est suspendu au compteur **21**.
`37 4B @410` incrémente le compteur et avance de 2 seulement si
sa valeur **avant** incrément vaut au moins 75. Sa suite immédiate
demande le son `0x1E` (`BD @412`), puis son mix `0x3C/0x3C`
(`BF @415`), et initialise une autre attente `37 B4 @420`
(180 ticks, pas de sortie exercée). Aucun de ces chemins ni
la reprise positionnelle de C ne lit l'inventaire; le héros
reste sans bottes et aucune action d'objet n'est demandée.
`B @188` reste faux : la ligne 16 ne satisfait pas les lignes
21–22, même quand les colonnes du prédicat sont atteintes.

| Échantillon (trace) | Pad et position à Z16 | Déplacement et attente |
|---|---|---|
| 24 (23) | Neutre, `(132;261,875)` | Nord `−0,8125 px`, animation Idle; compteur 22. |
| 25 (24) | Neutre, `(132;261,875)` | Plus de force ni de déplacement nord; compteur 23. Pas de neutre de plus. |
| 26 (25) | Premier Droite, `(133,21875;261,875)` | Est `+1,21875 px`, direction `0x18`, marche 1; compteur 24. |
| 77 (76) | 52e Droite, `(257,53125;261,875)` | Est `+2,4375 px/tick`, H2 nul; `@410` reste suspendu quand le compteur devient 75. |
| **78 (77)** | **53e Droite, `(259,96875;261,875)`** | `@410` avance (75→76); premier arrêt du banc, avant X324. Force X et force finale X encore `159744` en 16.16 (`+2,4375 px/tick`), forces Y nulles. `Velocity` du contrôleur reste nulle. |

Les 54 premiers ticks ajoutés répètent **6 B puis 3 C** :
`@188 → @195 → @187`, `FF @387`, attente `@410`, `FF @451`,
puis `C @462 → @452 → @461` sans changement de pose. Au dernier
tick, les trois instructions `BD @412`, `BF @415` et `37 @420`
s'insèrent après la reprise de `@410`; les deux appels son sont
dégradés sans lecteur, et `@420` s'arrête avec compteur 0 et
PC 420. Les autres reprises finissent ce même tick, sans A/F.
Total : **498 instructions** ajoutées. Aucun contact, perte
d'appui, warp, dialogue ou verrou, aucune naissance, pas de
mutation des flags, cellules, volumes d'acteurs, inventaire,
portails ou indicateurs BGM. Aucun tick supplémentaire.

Build et **370 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** suite de l'attente `@420`, reste de l'axe
est, axe sud, branche vraie de `B @188`, coffre 249/6 (toujours
exclu), vrai chargement, continuité de l'inventaire, audio,
visuel, revisite et sauvegarde. Aucun changement de production.

## T2.2.215 : première prise du seuil sud en 249

Les quatre bancs restent autonomes. Le cinquième rejoue leur
préfixe jusqu'à l'échantillon 78, `(259,96875;261,875;16)`,
force est `+2,4375 px/tick`, attente `B @420` au compteur 0.
Avant le pad, il sonde la bande est jusqu'au freinage prévu,
la bande sud depuis X327 et le débord terminal d'un pas vers
l'est autorisé par le script. Terrain plat walkable Z16
(`+Z`, masque `0x10041`), sans sol de portail, obstacle ni
intersection avec les acteurs mesurés. L'empreinte sud en
colonne 13 touche aussi la colonne 14, sans y déplacer l'ancre.

La branche vraie de `3B @188` laisse `04 @195` avancer à `@198`
plutôt que sauter à `@187`. `05 @198` pose `G0x01E0`,
`10 @201` pose le verrou `0x04`, puis `5B 81 01 43 @202`
cherche le héros (`0x81`) et lui demande la marche 1 vers l'est
(`0x43`, cardinal index 3). `00 @206` suspend avec PC **207**.
Le prédicat suivant `@207` n'est pas exécuté. Ces instructions
et l'attente `@420` ne lisent pas l'inventaire; le pad ne demande
aucune action d'objet et les bottes restent absentes dans les
deux bancs. Aucun état n'est injecté.

| Échantillon (trace) | Pad et position à Z16 | Observation |
|---|---|---|
| 104 (103) | 26e Droite supplémentaire, `(323,34375;261,875)` | Dernière pose avant X324. |
| 105 (104) | 27e Droite, `(325,78125;261,875)` | Première pose à X≥324, force est encore `+2,4375 px/tick`. |
| 106–107 | Deux neutres, `(327;261,875)` | `+1,21875 px` puis 0 : forces est annulées, toujours colonne 13. |
| 153 (152) | 46e Bas, `(327;335,8125)` | Encore ligne 20. |
| 154 (153) | 47e Bas, `(327;337,4375)` | Premier Y≥336; B a lu Y335,8125, ligne 20, et renvoyé 0 **avant** le mouvement. |
| **155 (154)** | **48e Bas, `(328,21875;338,25)`** | **Premier B vrai** : lecture de `(13;21;1)` à Y337,4375, puis flag, verrou, ordre est et arrêt à PC 207. |

Au tick terminal, Bas est encore tenu, mais le verrou empêche
son traitement normal. La marche scriptée à l'est et le reste
de la force sud donnent un déplacement demandé et réalisé de
`(+1,21875;+0,8125)`; `ForceX/ForceY` et les forces finales
valent `79872/53248` en 16.16. Direction courante/cible `0x18`,
animation courante/cible 1, Z16 et normale `+Z` sans plateforme.
Ancre encore en colonne 13, volume
`X [318,21875;339,21875) × Y [331,25;346,25) × Z [16;48)`.

Les 76 ticks précédents répètent **6 B puis 3 C**. Au dernier,
**9 B puis 3 C** : B `@188/@195/@198/@201/@202/@206`, puis
`FF @387`, `37 @420` (compteur 77, toujours suspendu), `FF @451`;
C `@462/@452/@461` remet le record 5 à sa même pose et laisse
PC 462. **696 instructions** ajoutées, aucun A/F, nouvelle
naissance, mouvement ou mutation de volume d'acteur. Seuls
`G0x01E0` et le verrou changent parmi les flags scénario et
contrôle; pas de changement des autres mots, de l'inventaire,
des cellules, de la table des cartes ou des portails. Aucun
contact, perte d'appui, warp, dialogue, latch, effet actif ou
changement BGM.

Build et **371 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** tick suivant, prédicat `@207`, suite de
scène et retour du contrôle, coffre 249/6 (toujours exclu),
vrai chargement, continuité de l'inventaire, audio, visuel,
revisite et sauvegarde. Aucun changement de production.

## T2.2.216 : première marche forcée en 249

Les cinq bancs précédents restent autonomes. Le sixième rejoue
leur préfixe jusqu'à l'échantillon 155 : héros à
`(328,21875;338,25;16)`, verrou `0x04`, `G0x01E0` posé, PC
207 et forces finales `79872/53248` en 16.16. Puis le pad reste
neutre, sans injection ni correction.

**Décodage avant le pad.** `3B @207` teste la boîte inclusive
du héros `X=14, Y=20..26, Z=1` en cases. Si le résultat est 0,
`04 @214` saute de `−8` à `00 @206`, qui laisse le PC à 207.
Si le résultat est 1, le saut n'est pas pris : `5B 81 01 41 @217`
ordonne au héros la marche 1 au nord (cardinal index 1),
puis `00 @221` suspend à **PC 222**. `3B @222` testerait ensuite
`X=4..15, Y=13, Z=1`, avec un retour faux à `@221`, mais n'est
pas exécuté ici. L'attente concurrente `37 B4 @420` commence
ce lot au compteur 77; ses 180 ticks couvrent la borne de
64 neutres sans atteindre le retour `02 @422 → @397`.
Ces instructions et la reprise de C ne consultent pas
l'inventaire; l'absence de bottes reste vérifiée.

**Bande sondée.** L'enveloppe prudente inclut un pas de débord
est, le demi-pas du virage nord et la force sud résiduelle
`+0,8125 px/tick` à l'entrée : ancrages sondés
`X [328;340] × Y [336;340]`, empreinte totale
`X [318;351) × Y [329;348) × Z [16;48)`. Sol walkable plat Z16,
normale `+Z`, masque `0x10041`, aucun portail ni volume
d'acteur dans la bande. Les records 0 et 5 restent hors du
balayage et C replace 5 à sa même pose.

| Échantillon (trace) | Test B avant physique | H1 demandé/réalisé ; H2 demandé/réalisé | Pose après physique (Z16) |
|---|---|---|---|
| 156 (155), premier neutre | Case `(13;21;1)`, faux | `+2,4375/+2,4375 ; 0/0` | `(330,65625;338,25)` |
| 158 (157) | Colonne 13, faux | `+2,4375/+2,4375 ; 0/0` | `(335,53125;338,25)` |
| 159 (158) | Colonne 13, faux | `+2,4375/+2,4375 ; 0/0` | `(337,96875;338,25)`, première entrée physique en colonne 14 |
| **160 (159), cinquième neutre** | **Case `(14;21;1)`, vrai** | `+1,21875/+1,21875 ; −0,8125/−0,8125` | **`(339,1875;337,4375)`**, après le virage |

La force sud tombe à zéro dès le premier neutre. À l'arrêt,
les forces courantes et finales valent `79872/−53248` en 16.16;
direction courante/cible `0x10`, marche 1. Le héros reste posé,
sans plateforme, enveloppe finale
`X [329,1875;350,1875) × Y [330,4375;345,4375) × Z [16;48)`.
Aucun écrêtage ou blocage, indépendamment de `ForceAdjusted`
(resté nul). Le franchissement géométrique précède la lecture
vraie de B d'un tick.

Quatre ticks répètent **6 B puis 3 C**. Au dernier, **7 B puis
3 C** : B `@207/@214/@217/@221`, `FF @387`, `37 @420` (compteur
82, PC 420), puis `FF @451`; C `@462/@452/@461` laisse PC
462 et la pose du record 5 inchangée. **46 instructions**
ajoutées. Le premier arrêt est la sortie du test `@207` et le
nouvel ordre nord du même tick, pas un contact. Verrou `0x04`
et `G0x01E0` stables, pas d'autre mutation de flags, cellule,
inventaire, table de cartes, portail ou acteur; aucun A/F,
dialogue, naissance, effet actif, changement BGM ou warp.

Build et **372 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** prochain tick, prédicat `@222`, suite du
trajet et retour du contrôle, coffre 249/6 (toujours exclu),
vrai chargement, continuité de l'inventaire, audio, visuel,
revisite et sauvegarde. Aucun changement de production.

## T2.2.217 : marche nord verrouillée en 249

Les six bancs précédents restent autonomes. Le septième rejoue
leur préfixe jusqu'à l'échantillon 160 : héros à
`(339,1875;337,4375;16)`, ordre nord, verrou `0x04`, `G0x01E0`
posé, PC 222, forces finales `79872/−53248` en 16.16 et
attente `@420` au compteur 82. Le pad reste ensuite neutre.

**Décodage avant le pad.** `3B @222` teste le héros dans la
boîte inclusive de cases `X=4..15, Y=13, Z=1`.
`04 @229` saute de `−8` à `00 @221` si faux; ce dernier
laisse le PC à 222. Si vrai, `1A 00 @232` demande Idle puis
`00 @234` suspend à **PC 235**. La suite immédiate non
exécutée sélectionne Jess (`43 00 @235`), l'oriente à l'est
(`09 18 @237`) et lancerait `0B 09 E4 00 @239`, attente de
déplacement de 228 px avec animation 9. Ni la branche mesurée
ni l'attente `37 B4 @420` (180 ticks) ne lisent l'inventaire;
le héros reste sans bottes, aucun état n'est injecté.

**Balayage sondé.** La bande tient compte du reliquat est et
de deux pas nord conservatoires au-delà de Y224 (entrée puis
lecture de B). Ancrages `X [339;341] × Y [220;338]`, volume
total sondé `X [329;352) × Y [213;346) × Z [16;48)`.
Sol walkable à Z16, normale `+Z`, masque `0x10041`, sans
intersection avec les acteurs mesurés ni sol de portail.
Les records 0 et 5 restent hors de la bande.

| Échantillon (trace) | Lecture de B avant physique | H1 demandé/réalisé ; H2 demandé/réalisé | Pose après physique (X339,1875, Z16) |
|---|---|---|---|
| 161 (160), premier neutre | Case `(14;21;1)`, faux | `0/0 ; −1,625/−1,625` | Y335,8125, force est déjà nulle |
| 229 (228) | Ligne 14, faux | `0/0 ; −1,625/−1,625` | Y225,3125 |
| 230 (229) | Y225,3125, ligne 14, faux | `0/0 ; −1,625/−1,625` | Y223,6875, première entrée physique en ligne 13 |
| **231 (230), 71e neutre** | **Y223,6875, case `(14;13;1)`, vrai** | `0/0 ; −0,8125/−0,8125` | **Y222,875**, Idle, arrêt du banc |

Au premier ordre Idle, la force cible nord tombe à 0, mais
`ForceY/FinalForceY` valent encore `−53248` en 16.16. Le héros
reste orienté nord `0x10`, ancré sans plateforme; volume final
`X [329,1875;350,1875) × Y [215,875;230,875) × Z [16;48)`.
Aucun écrêtage ou blocage; `ForceAdjusted` reste nul avant
et après la physique. Un tick sépare l'entrée géométrique de
la lecture vraie. Aucun tick de freinage supplémentaire.

Les 70 premiers neutres répètent **6 B puis 3 C**. Au dernier,
**7 B puis 3 C** : B `@222/@229/@232/@234`, `FF @387`,
`37 @420` suspendu au compteur 153, puis `FF @451`.
C `@462/@452/@461` laisse PC 462 et la pose du record 5 stable.
**640 instructions** ajoutées, aucun A/F, naissance, dialogue,
warp ni changement de contrôle, de flags, d'inventaire, de
cellules, de portails, de volume d'acteur ou d'indicateurs BGM.

Build et **373 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** `@235` et la marche de Jess, freinage
complet, suite de scène et retour du contrôle, coffre 249/6
(toujours exclu), vrai chargement, continuité de l'inventaire,
audio, visuel, revisite et sauvegarde. Aucun changement de
production.

## T2.2.218 : première marche de Jess en 249

Les sept bancs précédents restent autonomes. Le huitième rejoue
leur préfixe jusqu'à l'échantillon 231, sans reprendre un état
injecté : héros Idle à `(339,1875;222,875;16)`, force nord
résiduelle `−53248` en 16.16, verrou `0x04`, `G0x01E0` posé,
PC 235 et attente concurrente `@420` au compteur 153.

**Décodage avant le pad.** `43 00 @235` sélectionne Jess
(record 0) comme entité logique de B; `09 18 @237` lui donne
l'est. `0B 09 E4 00 @239` demande l'animation 9, mémorise le
PC et la pose de départ `(108;136)` en 16.16, puis suspend.
À chaque reprise, l'attente mesure l'écart absolu en X ou Y
avant physique, tronqué en pixels, et avance de 4 si l'un des
deux atteint 228 px. Elle ne compte pas les ticks. En sortie,
`09 00 @243` demanderait le sud, puis `0B 09 20 00 @245`
attendrait 32 px; ni ces ordres ni le dialogue suivant ne sont
joués par ce banc. `37 B4 @420` incrémente son compteur et
avance de 2 si sa valeur **avant** incrément vaut au moins
180. `02 E7 FF @422` saute de −25 à `30 E0 01 1E 00 @397`;
le flag déjà posé provoque le saut de +30 à `FF @427`, fin
du programme B de racine 388. Aucun de ces chemins ni C
`@462/@452/@461` ne lit l'inventaire. Les objets des slots
3, 35 et 51 observés en 248 ne sont pas hérités par ce
chargement séparé; les quantités de 249 restent à zéro.

**Bandes sondées avant avance.** Le pas est maximal de Jess
vaut 159744 en 16.16, soit `2,4375 px/tick`. Pour 28 neutres,
les ancrages jusqu'à X177 couvrent ses cases `X=4..8, Y=8`
et celles du record 5 `X=4..8, Y=9`. Volumes balayés
`X [98;187) × Y [129;143) × Z [16;48)` pour Jess et
`X [96;189) × Y [144;160) × Z [36;52)` pour 5. Aucun
acteur ni portail ne coupe ces bandes; leurs volumes sont
séparés de 1 px en Y. Normale `+Z`, propriété de sol 0.
Jess reste appuyée sur le sol walkable Z16, sans plateforme.
Le record 5 reste à Z36, sans gravité ni appui logique :
sondes à Z16 et Z32 sous son volume, hauteur de sol mesurée
32 au départ et 16 à l'arrêt. Le contrôleur le signale
ancré au départ, pas à l'arrêt; son Z logique ne change pas.
La bande du reliquat nord du héros est également libre.

| Échantillon (trace) | B avant physique | Jess après physique | Record 5 après physique |
|---|---|---|---|
| 232 (231), premier neutre | `@235/@237/@239`, origine `(108;136)`, `@420` 153→154 | `(108;136;16)`, H1/H2 `0/0`, aucun déplacement | `(108;152;36)` |
| 233 (232), premier pas | `@239` lit encore X108 | `(110,4375;136;16)`, H1 demandé/réalisé `+2,4375/+2,4375`, H2 `0/0` | `(108;152;36)` |
| 258 (257) | `@239` attend; `@420` 179→180 reste suspendu | `(171,375;136;16)` | `(168;152;36)` |
| **259 (258), 28e neutre** | `@239` lit **63 px** (X171,375), attend; **`@420` 180→181 sort** | **`(173,8125;136;16)`**, 65 px entiers depuis l'origine; même H1/H2, est et animation 9 | **`(171;152;36)`** |

Le héros annule sa force nord dès 232, sans autre déplacement :
H1/H2 demandés et réalisés nuls, Idle et orienté nord. Pour 5,
C `89 @452` écrit la pose préphysique de Jess + `(0;16;20)`;
au dernier tick, X171,375 est visible dans C puis la
resynchronisation du contrôleur restitue X171. H1/H2 et forces
de 5 restent nuls : ce n'est pas une marche indépendante.
Aucun des trois acteurs ne subit d'écrêtage, blocage ou
`ForceAdjusted`; pas de changement de support anormal.

Le premier neutre donne **6 B puis 3 C**, les 26 suivants
**4 B puis 3 C**. Au dernier, **7 B puis 3 C** :
`@239`, `FF @387`, `@420/@422/@397/FF @427`, `FF @451`,
puis `C @462/@452/@461` (PC 462). B de racine 140
reste à **PC 239**; la racine 388 rend la main sur `FF @427`
(pas d'incrément à 428). **201 instructions** ajoutées,
aucun A/F, naissance, dialogue, warp, changement de verrou,
écriture de flags, d'inventaire, de cellules ou de portails,
effet ou changement d'indicateurs BGM. Aucun tick suivant.

Build et **374 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** fin de `@239`, retour de la racine 388
au tick suivant, suite de scène et déverrouillage, coffre
249/6 (toujours exclu), vrai chargement, inventaire hérité,
audio, visuel, revisite et sauvegarde. Aucun changement de
production.

## T2.2.219 : premier virage de Jess en 249

Le neuvième banc conserve les huit précédents et rejoue leur
préfixe jusqu'à 259 : Jess à `(173,8125;136;16)`, record 5 à
`(171;152;36)`, héros Idle et verrouillé à
`(339,1875;222,875;16)`, `G0x01E0` posé. B racine 140 attend
à `@239` depuis `(108;136)`; B racine 388 vient de terminer
sur `FF @427`.

**Avant le pad.** `0B 09 E4 00 @239` avance de 4 dès qu'un
écart absolu, tronqué en pixels, atteint 228. `09 00 @243`
donne le sud à Jess; `0B 09 20 00 @245` réinitialise une
attente de 32 px avec le PC et la pose lus avant physique.
`1A 00 @249` et le dialogue suivant restent au-delà de
l'arrêt. La racine 388 est toujours sur `FF @427` dans cette
fenêtre. Aucun de ces chemins ni C `@462/@452/@461` ne lit
l'inventaire; le banc de destination ne reçoit aucun objet
de 248 et n'en injecte pas.

Les contrôleurs de Jess et de 5 ont chacun le masque `0x40`.
Les ancrages sondés jusqu'à X338 couvrent
`X [163;348) × Y [129;143) × Z [16;48)` pour Jess et
`X [159;350) × Y [144;160) × Z [36;52)` pour 5. Au virage,
la loi de force annule le reliquat est et demande `+1,625`
en Y; la bande conservatoire de Jess inclut
`X [327;348) × Y [129;145) × Z [16;48)`. Sol plat walkable
à Z16 pour Jess; terrain sous 5 à Z16 ou Z32, toujours sous
son volume, sans gravité ni appui logique pour ce record.
Pas de portail, de propriété de sol particulière ni de tiers
dans les bandes. Sur l'est, les volumes sont séparés de 1 px
en Y. Le pas sud entier ferait chevaucher les deux volumes
de 0,625 px en Y lorsque C les place au même X; la sonde au
tick du virage identifie le record 5 comme obstacle.

| Échantillon (trace) | B avant physique | Jess après physique |
|---|---|---|
| 326 (325), 67e neutre | X334,6875, écart entier 226 : suspendu à `@239` | `(337,125;136;16)`, premier franchissement physique de X336; H1 `+2,4375/+2,4375`, H2 `0/0` |
| **327 (326), 68e neutre** | X337,125, écart entier **229** : `@239` avance; `@243` ordonne le sud; `@245` suspend à l'origine `(337,125;136)` | **`(337,125;137;16)`**, H1 **`0/0`**, H2 **`+1,625/+1`**, écrêté par **le record 5** |

Au tick terminal, `ForceX/FinalForceX` valent 0 et
`ForceY/FinalForceY` gardent `106496` en 16.16 malgré
l'écrêtage; `ForceAdjusted` reste nul. Le rapport H2 et
`XCollisionEntity` désignent tous deux le record 5. Jess
reste appuyée à Z16 et les volumes finissent jointifs à
Y144, sans chevauchement. C applique avant physique
`(0;16;20)` à la pose de Jess : `(337,125;152;36)` pour 5,
puis son contrôleur restitue `(337;152;36)`, H1/H2 et
forces nuls. Le héros reste immobile et sous verrou `0x04`.

Les 67 premiers ticks exécutent **4 B puis 3 C**. Au dernier,
**6 B puis 3 C** : B `@239/@243/@245`, `FF @387`,
`FF @427`, `FF @451`, puis C `@462/@452/@461` (PC 462).
**478 instructions** ajoutées. Aucun A/F, naissance,
dialogue, warp, changement de verrou, écriture de flag,
d'inventaire, de cellule ou de portail, effet ou changement
d'indicateurs BGM. Le banc s'arrête sur le premier retour
de `@239` et le premier contact, qui coïncident; il ne
rejoue aucun tick de l'attente `@245`.

Build et **375 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** reprise et issue de `@245`, suite de
scène et déverrouillage, coffre 249/6 (toujours exclu), vrai
chargement, inventaire hérité, audio, visuel, revisite et
sauvegarde. Aucun changement de production.

## T2.2.220 : reprise sud de Jess et première boîte en 249

Le dixième banc conserve les neuf précédents et rejoue leur
préfixe jusqu'à 327. Jess se trouve à `(337,125;137;16)`,
orientée sud; `@245` attend 32 px depuis `(337,125;136)`.
Le record 5 est à `(337;152;36)`, responsable du premier
écrêtage H2 `+1,625/+1`, sans `ForceAdjusted`. Le héros est
immobile à `(339,1875;222,875;16)`, verrou `0x04`, `G0x01E0`
posé; la racine 388 est toujours sur `FF @427`.

**Avant le pad.** `0B 09 20 00 @245` demande l'animation 9
et avance de 4 si l'écart absolu entier en X ou Y atteint
32. `1A 00 @249` demande Idle; `0D 80 01 @251` ouvre
`M249_S000` en mode MessageBox avec Jess comme entité
logique. `39 @254` attend la fermeture. Le banc précharge
la première page depuis l'export, sans modifier l'asset;
le nœud contient deux pages et ne demande pas l'inventaire.
Ni les instructions atteintes ni le suivi C ne lisent les
objets des slots 3, 35 et 51 observés en 248 et absents de
ce chargement séparé. La marche suivante à `@255` reste
non exécutée.

**Balayage sondé.** Avec les masques `0x40` et une marge
d'un pas demandé au-delà de Y168, la bande de Jess couvre
`X [327;348) × Y [130;177) × Z [16;48)`; celle de 5,
`X [325;350) × Y [144;194) × Z [36;52)`. Sol walkable et
plat à Z16, normale `+Z`, propriété de sol 0, sans portail
ni tiers. Jess garde son appui à Z16; 5 reste sans gravité
ni appui logique à Z36. C réaffecte 5 avant chaque pas à la
pose de Jess + `(0;16;20)`, ce qui recrée 1 px de jeu en Y.
Le pas complet recouvrirait ce volume de 0,625 px; le
contrôleur accepte le premier pixel et refuse le reste.

| Échantillon (trace) | Lecture de B avant physique | Jess après physique | Record 5 : pose dans C → pose resynchronisée |
|---|---|---|---|
| 328 (327), première reprise | Y137, écart 1; `@245` suspend | Y138 | `(337,125;153;36)` → `(337;153;36)` |
| 358 (357) | Y167, écart 31; `@245` suspend | Y168, seuil géométrique atteint | `(337,125;183;36)` → `(337;183;36)` |
| **359 (358), 32e neutre** | **Y168, écart 32**; `@245` avance, Idle, boîte, **PC 254** | **Y169**, même dernier pas écrêté | `(337,125;184;36)` → `(337;184;36)` |

Sur les 32 ticks, Jess conserve X337,125 et Z16, H1 demandé
et réalisé nuls, H2 `+1,625/+1`. Le propriétaire H2 et
`XCollisionEntity` désignent toujours 5; `ForceAdjusted`
reste nul avant et après le pas, et les forces finales X/Y
restent `0/106496` en 16.16. Au tick terminal, l'animation
courante et cible sont Idle (`0/0`), mais la physique réalise
ce dernier pas. 5 ne marche pas :
forces et H1/H2 nuls, X entier après resynchronisation.
Les volumes finissent jointifs à Y176, sans chevauchement.

Les 31 premiers neutres exécutent **4 B puis 3 C**. Au
dernier, **7 B puis 3 C** : B `@245/@249/@251/@254`,
`FF @387`, `FF @427`, `FF @451`, puis C `@462/@452/@461`
(PC 462). **227 instructions** ajoutées. Une seule ouverture,
première page locale affichée et laissée ouverte, contrôle
`0x04 → 0x14` (`MessageBox` ajouté au verrou). Aucun A/F,
naissance, warp, effet, changement de flag, d'inventaire,
de cellule, de portail ou d'indicateur BGM. Aucun tick suivant.

Build et **376 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** deuxième page, fermeture, reprise de
`@254` et suite de scène, coffre 249/6 (toujours exclu),
vrai chargement, inventaire hérité, audio, visuel, revisite
et sauvegarde. Aucun changement de production.

## T2.2.221 : première fermeture et reprise de Jess en 249

Le onzième banc conserve les dix précédents et rejoue jusqu'à
359 : première page de `M249_S000` en ouverture, B racine 140
à `@254`, contrôle `0x14`, Jess à `(337,125;169;16)` et record
5 à `(337;184;36)`. Le héros est immobile à
`(339,1875;222,875;16)`, `G0x01E0` posé.

**Avant le pad.** `39 @254` suspend tant que la boîte est
ouverte, puis avance de 1. `0B 01 10 00 @255` demande
l'animation 1 et suspend à son premier appel en mémorisant
l'origine d'une marche de 16 px. Il ne réécrit pas la
direction : Jess reste orientée sud. `1A @259` et la rupture
`@261` sont au-delà de l'arrêt. Ni les deux pages (aucun
marqueur de flag ni commande d'inventaire), ni ce chemin B
ni le suivi C ne requièrent un objet hérité de 248. Le pas
sud nominal de l'animation 1 est de 1 px à 50 Hz; les bandes
de sécurité de Jess et de 5, avec le reliquat de 359, restent
sur sol plat Z16, sans portail ni tiers.

**Borne fixée avant le premier neutre : 765 ticks à 50 Hz.**
Le mode de texte, de scroll et de fermeture vaut `3` :
pas de texte cadencé toutes les 4 passes en neutre, scroll
par bouton ou délai, fermeture par Carré ou délai de
360 passes après la dernière page. La borne additionne
18 passes par coulisse, quatre passes pour les deux fronts
et leurs relâchements, une marge d'une passe pour la reprise
et, par page, `4 × (glyphes + retours + 1)` plus
`(10 + 8) × (retours + 1)` pour le scroll. Cela donne
398 et 326 passes hors coulisse et pad. Le marqueur vocal
de la page 0 ne coûte pas de pas de texte; le glyphe marqué
de la page 1 est compté comme un glyphe. Aucun texte reproduit.

| Page | Glyphes / retours | Premier / dernier glyphe | Attente de scroll / scroll | Prête / Carré / front consommé |
|---|---:|---|---|---|
| 0 | 83 / 2 | 378 / 714 | 0 / 0 | 718 / 719 / 720 |
| 1 | 65 / 2 | 732 / 1009 | 18 / 24 | 1034 / 1035 / 1036 |

La coulisse d'ouverture prend 18 passes, puis le premier
glyphe paraît à 378. Seuls deux fronts Carré sont envoyés,
chacun sur une page prête et relâché au tick suivant. Le
premier passe à la page 1 sur le neutre de 720. La page 1
compte trois scrolls de 8 passes, le premier démarrant à la
suite du changement de page, les deux autres précédés de
9 passes sans déplacement. Le second front déclenche la
coulisse de fermeture à 1036, bien avant l'échéance du
minuteur. La fenêtre est **effectivement fermée à 1054**.

La fermeture effective retire `MessageBox` (`0x14 → 0x04`)
avant B. Sur **ce même tick 1054** (trace 1053), `@254`
rend 1 et `@255` rend 0 au **PC 255**, ancré à
`(337,125;169)`. Jess a l'animation 1, cible et courante, mais
H1/H2 demandés et réalisés et les forces restent nuls; la
pose ne bouge pas. Dès 360, le reliquat de 359 est annulé
sans déplacement : le contact H2 avec 5 et `XCollisionEntity`
disparaissent et `ForceAdjusted` reste nul. C place 5 à
`(337,125;185;36)` avant physique, restitué à
`(337;185;36)` dès 360 et jusqu'à l'arrêt.

**695 ticks, 4 866 instructions.** Les 694 premiers ticks
font **4 B puis 3 C**. Le dernier fait **5 B puis 3 C** :
`@254/@255`, `FF @387`, `FF @427`, `FF @451`, puis
`C @462/@452/@461` (PC 462). Aucun nouveau dialogue, A/F,
choix, warp, naissance, écriture de flag, d'inventaire, de
cellule ou de portail, effet ou changement d'indicateur BGM.
Le héros reste immobile et sous verrou `0x04` à l'arrêt.

Build et **377 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** premier pas effectif après `@255`, suite
de scène et déverrouillage, coffre 249/6 (toujours exclu),
vrai chargement, inventaire hérité, audio, visuel, revisite
et sauvegarde. Aucun changement de production.

## T2.2.222 : fin de la marche sud de Jess en 249

Le douzième banc conserve les onze précédents et rejoue
jusqu'à 1054. `M249_S000` est fermée, le héros reste
immobile à `(339,1875;222,875;16)` sous `0x04`, `G0x01E0`
posé. Jess, au sud et en animation 1, est à
`(337,125;169;16)` sans force. Le record 5 est lié à
`(337;185;36)`.

**Avant le pad.** `0B 01 10 00 @255` attend un écart entier
d'au moins 16 px sur l'un des axes depuis `(337,125;169)`.
Si l'attente avance, `1A 00 @259` demande Idle puis
`00 @261` suspend à **PC 262**. `2E 05 @262` est hors
jalon et n'est pas joué. Aucun des chemins exécutés ni le
suivi C ne lit l'inventaire; les objets de 248 ne sont pas
hérités par ce banc de destination.

**Balayage sondé.** Les deux masques sont `0x40`. La bande
de Jess couvre `X [327;348) × Y [162;194) × Z [16;48)`,
celle de 5 `X [325;350) × Y [177;211) × Z [36;52)`. La
marge couvre le dépassement du seuil par un pas de 1 px et
le pas du tick où B lit le seuil. Sol à Z16, normale `+Z`,
terrain walkable pour Jess, propriété de sol 0, ni portail
ni tiers. Jess garde l'appui à Z16; 5 reste à Z36 sans
gravité ni appui logique.

| Échantillon (trace) | B avant physique | Jess après physique | H1 demandé/réalisé ; H2 demandé/réalisé |
|---|---|---|---|
| 1055 (1054), première physique utile | Y169, écart 0 | Y169,5 | `0/0 ; +0,5/+0,5` |
| 1056 (1055) | Y169,5, écart entier 0 | Y170,5 | `0/0 ; +1/+1` |
| 1071 (1070), seuil géométrique | Y184,5, écart entier 15 | Y185,5 | `0/0 ; +1/+1` |
| **1072 (1071), 18e neutre** | **Y185,5, écart entier 16** : retour, Idle, **PC 262** | **Y186,5** | **`0/0 ; +1/+1`** |

`ForceY/FinalForceY` passent à `32768` en 16.16 au premier
tick, puis à `65536`; elles gardent cette valeur au tick
terminal malgré Idle courant et cible (`0/0`). Force X
et `ForceAdjusted` avant/après restent nuls. Aucun écrêtage
ou obstacle H2 ni `XCollisionEntity`. C garde le décalage
`(0;16;20)` par rapport à la pose préphysique de Jess. Dès
1056, `(337,125;185,5;36)` est écrit dans C puis restitué
`(337;185;36)`; au dernier tick, `(337,125;201,5;36)` est
restitué `(337;201;36)`. Les volumes resynchronisés ont
une intersection de 0,5 px en Y au dernier échantillon,
sans contact signalé par le contrôleur. H1/H2 et forces
de 5 restent nuls.

Les 17 premiers neutres exécutent **4 B puis 3 C**. Le
dernier fait **6 B puis 3 C** : B `@255/@259/@261`,
`FF @387`, `FF @427`, `FF @451`, puis C `@462/@452/@461`
(PC 462). **128 instructions** ajoutées, aucun A/F, dialogue,
naissance, warp, effet ni mutation de contrôle, de flag,
d'inventaire, de cellule, de portail ou d'indicateur BGM.
Le héros reste immobile et verrouillé; aucun tick après
le `Break`.

Build et **378 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** `@262` et la suite de scène, arrêt
physique après Idle, déverrouillage, coffre 249/6 (toujours
exclu), vrai chargement, inventaire hérité, audio, visuel,
revisite et sauvegarde. Aucun changement de production.

## T2.2.223 : retrait du record 5 et première attente en 249

Le treizième banc conserve les douze précédents et rejoue
jusqu'à 1072. B racine 140 est prête à reprendre à `@262`.
Jess est Idle au sud à `(337,125;186,5;16)`, force sud
`65536` en 16.16. Le record 5 est à `(337;201;36)`, état
`Normal`, C à PC 462. Le héros reste immobile à
`(339,1875;222,875;16)` sous `0x04`, `G0x01E0` posé.

**Provenance et bandes.** Le record 5 est le gant visible
né à `@177` dans le préfixe, et non un objet d'inventaire
injecté. Son export indique `Contents=0`, A/C 129 et E 0.
Les sondes couvrent la force résiduelle possible de Jess
(`X [327;348) × Y [179;195) × Z [16;48)`) et le placement
encore possible de 5 (`X [325;350) × Y [193;211) × Z [36;52)`).
Sol à Z16, normale `+Z`, terrain walkable pour Jess,
propriété de sol 0, sans tiers ni portail. 5 reste sans
appui logique à Z36 jusqu'au retrait.

| PC B | Instruction | Observation au neutre unique (trace 1072) |
|---|---|---|
| 262 | `2E 05` | Recherche du record 5, état `FlagToDestroy`, `Result=1`; aucun butin ni effet de casse dans cette voie de destruction. |
| 264 | `78 A8 00` | Mémorise le retour 267 et saute de +168 à 432. |
| 432 | `B9 0B` | Demande de piste XA 11, opcode non porté : `UnknownSkipped`, avance de 2 sans audio ni changement de `Result`. |
| **434** | `37 1E` | Initialise l'attente de 30, marqueur 434, compteur 0; rend 0 et suspend à **PC 434**. |

Le saut ne passe pas par `82 3B @267`, qui tenterait
l'attribution de l'objet 59 après le retour de la sous-routine.
Le `7D @449` est ce retour, mais jamais atteint par ce banc.
Ni lecture ni attribution d'inventaire, aucun dialogue ni
changement de verrou ou de flag sur le tick mesuré. La
lacune XA ne bloque pas cette attente; aucune piste n'est
injectée. Le dialogue de `@436` reste non exécuté.

**Échantillon 1073.** Le record 5 passe de `FlagToDestroy`
(encore présent pendant B) à `Destroyed`, identifiant et
slot `−1`. Il quitte la liste des acteurs et des collidables
avant tout C; sa dernière pose et son ancien PC 462 restent
inchangés sur le proxy. Dans la liste brute de CasaEngine,
l'entité est encore présente, désactivée et marquée
`ToBeRemoved`; l'évacuation de cette liste n'est pas exercée.
Jess annule son reliquat sud (`65536 → 0`) sans bouger;
H1/H2 demandés et réalisés à zéro, `ForceAdjusted` reste
à zéro, appui à Z16 maintenu, aucun propriétaire H2 ni
`XCollisionEntity`.

**7 B, aucun C** : B `@262/@264/@432/@434`, puis
`FF @387`, `FF @427`, `FF @451`. Aucun A/E/F, naissance,
dialogue, warp, effet ni mutation d'inventaire, de contrôle,
de flag, de cellule, de portail ou d'indicateur BGM. Aucun
tick de reprise de `@434`.

Build et **379 tests ciblés réussis**, incluant 248/249, les
précédents, les permanents 253/7, 302/9 et 372/8 et les six
exclusions (50/56 références natives inchangées).
**🧪 Hors preuve :** piste XA réelle, suite de l'attente,
dialogue et attribution de l'objet, déverrouillage, coffre
249/6 (toujours exclu), vrai chargement, inventaire hérité,
visuel, revisite et sauvegarde. Aucun changement de production.

## T2.2.224 : sortie de l'attente `@434` en 249

Le quatorzième banc préserve les treize précédents et rejoue
jusqu'à 1073 : record 5 retiré des acteurs et des collidables,
encore marqué `ToBeRemoved` dans la liste brute de CasaEngine;
B racine 140 à `@434`, compteur 0, retour `_34=267`, `Result=1`.
La demande XA 11 est déjà ignorée, pas jouée.

**Métadonnées vérifiées avant le pad.** `5C 81 87 01 @436`
cherche le héros (`0x81`) pour le nom/portrait; le texte local
`0x87` résout `M249_S007`. Son unique page `p0` porte un marqueur
`voice`; le nœud compilé ne contient qu'un envoi de ligne sans
substitution suivi d'un retour Yarn. Ni commande, ni lecture de
variable, ni table d'objets ou possession du gant ne conditionnent
cette ouverture. Le gant (objet 59) est toujours absent.

| Échantillon | B racine 140 | Observation |
|---|---|---|
| 1074 | `37 1E @434` | Premier neutre : lit 0, écrit 1, reste à 434. Le record 5 a aussi disparu de `world.Entities`. |
| 1103 | `37 1E @434` | Lit 29, écrit **30**, reste à 434; boîte fermée et contrôle `0x04`. |
| **1104** | `37 1E @434` | Lit 30, écrit **31**, rend 2. Le marqueur d'attente est effacé avant `@436`. |
| 1104 | `5C 81 87 01 @436` | Ouvre `M249_S007` en mode 1, page 0, phase `slide-in`, sans choix; contrôle `0x14` (`0x04` conservé, `MessageBox` ajouté). |
| 1104 | `50 04 @440`, `00 @442` | Fermeture sur ordre de script seulement (masque 4). `00` suspend à **PC 443**, sans demander de fermeture; `_34=267`, `Result=1`. |

**Cadence et état.** 31 neutres à 50 Hz (620 ms), aucun
bouton. 127 instructions : 30 ticks à quatre B (`@434`,
`FF @387/@427/@451`), puis sept B au tick terminal avec
`@436/@440/@442` avant les trois fins. Une passe de boîte par
tick, aucun A/C/E/F. La trace utilise `échantillon − 1`.
Le proxy détruit de 5 ne bouge pas de `(337;201;36)` et ne
redémarre pas C. Jess reste à `(337,125;186,5;16)`, le héros à
`(339,1875;222,875;16)`, appuis conservés, sans forces ni
contacts. Aucun changement de flags (dont `G0x01E0`), d'inventaire,
de cellule, de portail, d'effet ou d'état BGM observé.

**Arrêt et limites.** La boîte est laissée ouverte à 1104.
La boucle `BA / 03 FE FF` à `@443/@444` (test de chargement
CD dont le port retourne faux), la fermeture scriptée `@447`,
le sondage `@448`, le retour `@449` et l'attribution `@267`
restent non exécutés. Aucun audio réel, coffre 249/6, vrai
chargement, activation, inventaire hérité, visuel ou sauvegarde
n'est qualifié. Aucun changement de production.

Build et **380 tests ciblés réussis**, incluant 248/249, les
permanents 253/7, 302/9 et 372/8 et les six exclusions
(50/56 références natives inchangées). Statut **🧪**.

## T2.2.225 : fermeture scriptée et attribution du gant en 249

Le quinzième banc préserve les quatorze précédents et rejoue
jusqu'à 1104 : `M249_S007` ouverte sous `0x14`, masque 4,
B racine 140 à PC 443, retour mémorisé `_34=267`, record 5
déjà absent des acteurs, collidables et entités moteur.

**Provenance.** Le banc source 248 initialise l'inventaire
New Game via l'adoption du héros : seuls les compteurs 3, 35
et 51 sont non nuls. Pour l'objet 59, le `Field3` lu par cette
initialisation vaut 0 (`Data/item-drop-properties.json`, ligne 59,
colonne 2), donc le bit de dotation `0x80` est clair. Le banc 249,
recréé avec la demande mesurée, ne transporte pas ces compteurs
et n'exécute pas cette initialisation. Avant l'attribution, les
cases 118/119 sont à zéro et le plafond **1** est vérifié dans
les deux bancs contre `Data/items-properties.json`, ligne 59,
colonne 3 (indices à partir de zéro). `82 3B` lit le compteur 119 et le plafond :
si différents, il incrémente ce compteur et renvoie le succès.
Il n'y a pas de test de drapeau d'appropriation, de stock de
coffre ou de slot d'équipement pour cette attribution. Le bit
local `T0x8065`, lu sans avancer par `@428` du banc 248,
est clair dans les deux bancs et n'est pas relu sur ce
segment 249; `G0x01E0` a été posé par le préfixe 249, sans
mutation supplémentaire. Le `Result` de `@444` vient seulement
du stub CD `@443`, pas d'une piste XA ou d'un flag injecté.

**Borne avant pad.** Métadonnées de `M249_S007` : une page,
18 glyphes, zéro saut de ligne, un marqueur `voice`, sans
substitution ni commande Yarn. Avec le texte et le scroll en
mode 3, la borne à 50 Hz est `2 × 18 + (18 + 1) × 4 +
(10 + 8) + 1 = 131` neutres (2,62 s), incluant une marge
de scroll. Aucun scroll requis par cette page, aucun bouton.

| Échantillon | Observation |
|---|---|
| 1105 | `BA @443` répond faux (le port ne charge pas depuis un CD). `03 FE FF @444` ne prend pas le retour à 443. `51 @447` demande la fermeture via le masque 4. `39 @448` suspend sur la boîte encore ouverte. |
| 1195 | Frappe terminée (`IsTypingDone`), boîte encore ouverte. |
| 1196 | La demande est consommée : début de la coulisse de fermeture, toujours sous `0x14`. |
| **1214** | Après 18 passes, fermeture effective avant B; contrôle **`0x04`**. `39 @448` avance, `7D @449` saute de −182 à `_34=267`, sans effacer ce retour. `82 3B @267` porte le compteur 119 de 0 à 1 et `Result` à 1; `37 50 @269` suspend à **PC 269**, marqueur 269, compteur 0 (délai de 80 non rejoué). |

**Cadence et état.** 110 neutres (2,20 s), 446 instructions B,
aucun A/C/E/F. Trois `FF @387/@427/@451` suivent B racine 140
à chaque tick; entre demande et retour, cette racine n'exécute
que `@448`. Jess reste à `(337,125;186,5;16)`, le héros à
`(339,1875;222,875;16)`, appuis conservés, sans forces ni
contacts. Aucun mouvement ou recyclage supplémentaire de 5.
Le compteur 119 est **la seule mutation d'inventaire**; flags,
cellules, portails, effets et état BGM inchangés. Aucun
dialogue supplémentaire, poursuite de l'attente `@269`,
coffre 249/6, vrai chargement, activation, audio réel,
inventaire hérité, visuel ou sauvegarde n'est qualifié.

Build et **381 tests ciblés réussis**, incluant 248/249, les
permanents 253/7, 302/9 et 372/8 et les six exclusions
(50/56 références natives inchangées). Statut **🧪**.

## T2.2.226 : sortie du délai `@269` en 249

Le seizième banc préserve les quinze précédents et rejoue
jusqu'à 1214 : `M249_S007` fermée, contrôle `0x04`, record 5
absent, gant 59 acquis par `82 3B @267` (compteur 119 à 1
sur plafond 1). B racine 140 attend à `@269` : marqueur 269,
compteur 0, `Result=1`, retour mémorisé `_34=267`.

**Chemin borné.** `37 50 @269` incrémente le compteur puis
rend 2 si sa valeur **avant** incrément vaut au moins 80.
Sur cette avance, le marqueur est effacé; `00 @271` le
laisse à zéro, avance le PC à 272 et suspend B. Le `0D 81 01 @272` qui pourrait
ouvrir `M249_S001` est l'instruction suivante, pas un effet
du tick terminal. La seule dépendance active de ce bout de
B est l'état du délai initialisé à 1214. Aucun flag ou article
n'est relu par ces opcodes; le gant est conservé depuis son
attribution observée, sans héritage ni nouvelle écriture.
Aucun ordre de marche ne peut prendre effet sur ce chemin,
donc pas de nouvelle bande de déplacement à sonder.

| Échantillon | Observation |
|---|---|
| 1215 | Premier neutre : lit 0, écrit 1, reste à `@269`. |
| 1294 | Lit 79, écrit **80**, reste à `@269`, boîte fermée. |
| **1295** | Lit 80, écrit **81**, rend 2. `00 @271` suspend à **PC 272**, marqueur 0; `Result=1` et `_34=267` inchangés. |

**Cadence et état.** 81 neutres (1,62 s à 50 Hz); 325
instructions, toutes B. À chaque tick, les trois fins de B
`FF @387/@427/@451` suivent la racine 140. Le dernier tick
ajoute seulement le break `@271` à cette cadence, et aucun
C ne reprend sur 5. Ni nouvel acteur, ni boîte, ni warp,
ni changement de contrôle, d'inventaire, de flags (dont
`G0x01E0`), de cellules, de portails, d'effets ou d'état BGM.
Jess reste à `(337,125;186,5;16)` et le héros à
`(339,1875;222,875;16)`, appuis conservés, sans forces ni
contacts. Aucun tick supplémentaire : `@272`, la suite de
la scène, le coffre 249/6, le vrai chargement, l'activation,
l'audio, le visuel et la sauvegarde restent hors preuve.

Build et **382 tests ciblés réussis**, incluant 248/249, les
permanents 253/7, 302/9 et 372/8 et les six exclusions
(50/56 références natives inchangées). Statut **🧪**.

## T2.2.227 : ouverture et reprise de `M249_S001` en 249

Le dix-septième banc préserve les seize précédents et rejoue
jusqu'à 1295 : B racine 140 à PC 272, contrôle `0x04`, gant
59 acquis, `G0x01E0` posé, poses fixes, record 5 déjà retiré.
`0D 81 01 @272` résout le nœud local `M249_S001`, avec la
logique de B sur Jess (record 0, retargeté par `43 00 @235`)
comme interlocuteur, pas une recherche de 5. Au premier
neutre (1296), il rend 3, ouvre la boîte en mode 1
(`0x14`), puis `39 @275` rend 0 tant qu'elle est ouverte.
La nouvelle boîte réinitialise texte, scroll et fermeture
à 3; le masque script seul de `M249_S007` n'est pas conservé.
Le masque 3 permet Carré et le minuteur de fin, pas une
fermeture sur commande script.

**Métadonnées, sans texte.** Les deux pages compilées sont
des lignes sans substitution, suivies du retour Yarn,
sans commande, variable ou marqueur de flag. Le présentateur
et l'asset local sont présents; l'ouverture ne relit pas
l'inventaire. La borne à 50 Hz est `1 + 2 × 18 + 312 + 310 +
4 = 663` ticks (13,26 s) : neutre d'ouverture, deux coulisses,
délai maximal de quatre ticks par pas de texte, marge de scroll
(10 d'attente et 8 de mouvement par ligne concernée) et deux
fronts suivis chacun d'un neutre.

| Page | Glyphes (marqués) | Sauts / marqueurs voix | Premier / dernier glyphe | Passes scroll attente / mouvement | Prête / Carré / pris en compte |
|---|---:|---|---|---|---|
| 0 | 67 (1) | 1 / 1 | 1315 / 1583 | 0 / 0 | 1587 / 1588 / 1589 |
| 1 | 61 (1) | 2 / 0 | 1593 / 1854 | 18 / 16 | 1879 / 1880 / 1881 |

**Fermeture et reprise.** La boîte consomme chaque front
isolé au neutre suivant. Le premier tourne la page, le
second lance la coulisse de sortie à 1881. À **1899**,
fermeture effective et retour au verrou `0x04` avant B :
`39 @275` rend 1, puis `00 @276` suspend à **PC 277**.
`Result=1`, compteur résiduel 81, marqueur 0 et retour
`_34=267` restent inchangés. `8B @277` (naissance) n'est
pas exécuté; aucun tick après le break.

**Cadence et état.** 604 ticks (12,08 s), dont deux fronts
Carré, 2 418 instructions B : la racine 140 précède les fins
`FF @387/@427/@451`; aucun A/C/E/F. Jess reste à
`(337,125;186,5;16)`, le héros à `(339,1875;222,875;16)`,
appuis conservés, sans forces ni contacts. Aucun nouvel
acteur, ordre de marche, changement d'inventaire, de flags,
de cellule, de portail, d'effet ou d'état BGM observé.
Le coffre 249/6, le vrai chargement, l'activation, l'audio,
le visuel et la sauvegarde restent hors preuve.

Build et **383 tests ciblés réussis**, incluant 248/249, les
permanents 253/7, 302/9 et 372/8 et les six exclusions
(50/56 références natives inchangées). Statut **🧪**.

## T2.2.228 : naissances de `@277` en 249

Le dix-huitième banc préserve les dix-sept précédents et
rejoue jusqu'à 1899 : `M249_S001` fermée, B racine 140 à
PC 277, héros et Jess fixes, gant 59 acquis, `G0x01E0`
posé et contrôle `0x04`.

**Provenance et bandes.** Les records 2 et 3 sont deux blocs
transparents distincts du même prefab global `alundra_25`,
résolu par les liens de la carte et le catalogue d'en-têtes.
`IsEnabled=1`, `SpriteDirection=0` : ils sont absents au
chargement, mais les deux opcodes de création ignorent la
porte de zone. Leurs sélecteurs A/C sont zéro dans le record
et l'en-tête (aucune racine A/C), `Contents=0` des deux côtés.
Le volume est de `24 × 16 × 32`, décalage `(-12;-8;0)`.
Les poses d'origine tirées des records sont `(348;264;48)`
et `(108;256;32)`. Le balayage de 2 couvre sa pose relative,
la troncature de la racine et un pas ouest de 2,4375 px
(`X [324,5625;351,1875) × Y [246;262,875) × Z [48;80)`).
Le volume fixe de 3 couvre
`X [96;120) × Y [248;264) × Z [32;64)`. Terrain Z16,
normale `+Z`, aucun acteur tiers ni portail dans les bandes.
Aucune dépendance à un inventaire hérité : recherche d'acteur,
records, animation et `ForceAdjusted`, sans test du gant.

| PC B | Instruction | Observation au seul neutre (échantillon 1900) |
|---|---|---|
| 277 | `8B 81 02 00 00 20 00 20 00` | Crée le record **2**, slot **6**, à la position du héros (`0x81`) plus `(0;32;32)` : `(339,1875;254,875;48)`. Jess est le parent logique, distinct de la référence de pose. |
| 286 | `2D 03` | Active naturellement le record **3**, slot **7**, parent Jess, pose `(108;256;32)`. |
| 288 / 290 | `67 02` / `43 02` | Change la cible de suivi caméra du héros vers 2, puis choisit 2 comme entité logique de B à la place de Jess. |
| 292 / 294 | `09 08` / `1A 03` | Oriente 2 vers l'ouest (`0x08`) et lui demande l'animation 3. |
| **296** | `24` | Lit `ForceAdjusted=0` avant la physique, rend 0 et suspend à **PC 296**, marqueur 0, `Result=1`, retour `_34=267`. Pas de temporisation : le compteur hérité reste à 81. |

**Physique et cadence.** Après B, les deux instances sont
`Normal` (`Flags=0x6080`), présentes dans les collidables
mais encore en attente d'intégration dans la liste moteur.
2 prend la vitesse de l'animation demandée sans que son ID
courant soit encore validé : `ForceX=FinalForceX=−159744`
en 16.16. Sa racine est ramenée à `(339;254;48)` avant le
pas de 2,4375 px et termine à `(336,5625;254;48)`, volume
`(324,5625;246;48)–(348,5625;262;80)`. 3
reste à `(108;256;32)`, force nulle. H1/H2 du contrôleur
non intégré à zéro, aucun écrêtage signalé, pas de
`XCollisionEntity` ni d'appui des blocs; `FloorHeight=16`.
Ces zéros ne qualifient pas les collisions après intégration.
Jess `(337,125;186,5;16)` et le héros `(339,1875;222,875;16)`
ne bougent pas et restent en appui. Dix
instructions B : les sept ci-dessus puis `FF @387/@427/@451`,
sans A/C ni autre programme. Aucun dialogue, aucune autre
naissance, aucun changement de contrôle, flag, inventaire,
cellule, effet ou état BGM.

**Arrêt et limites.** Pas de tick suivant, d'intégration
moteur des blocs ni de reprise de `@296`. L'arrêt
d'animation à `@297`, la demande SFX 61 à `@299` et
l'attente à `@302` ne sont pas atteints. Aucun coffre 249/6,
vrai chargement, activation du port, audio réel, visuel ou
sauvegarde qualifié.

Build et **384 tests ciblés réussis**, incluant 248/249, les
permanents 253/7, 302/9 et 372/8 et les six exclusions
(50/56 références natives inchangées). Statut **🧪**.

## T2.2.229 : bande ouest et attente `@296` en 249

Le dix-neuvième banc rejoue les dix-huit jalons jusqu'à 1900.
Le bloc 2 est à `(336,5625;254;48)`, animation ouest 3,
cible logique de B et cible caméra; le bloc 3 est à
`(108;256;32)`. Les deux wrappers sont encore en file
d'intégration, et B (racine 140) attend à `@296`.

| PC B | Instruction | Dépendance et reprise décodée |
|---|---|---|
| 296 | `24` | Lit `ForceAdjusted` de l'entité logique 2, pas le rapport H1/H2 ni un inventaire. Rend 0 si le flag vaut 0, sinon avance d'un octet; aucun compteur propre. |
| 297 | `1A 00` | Demande l'animation 0 du bloc (vitesse 0 dans son en-tête, contre 208 pour l'animation 3). La demande n'est pas une preuve d'arrêt physique au même tick. |
| 299 | `BD 3D 00` | Demande SFX 61. Le harnais n'a pas de `SoundPlayer` : ce chemin avancerait en mode dégradé, sans lecture audio. |
| 302 | `37 14` | Première suspension de la branche : encode 20 ticks; à la première visite, marqueur 302 et compteur 0. Ni lecture de flag ni condition d'inventaire sur ces trois instructions. |

**Sondage avant pad.** Le pas intégral est `−2,4375 px`,
soit `−159744` en 16.16. La borne de 64 neutres à 50 Hz
(1,28 s) donne `X=180,5625` au plus loin. La boîte `24×16×32`
est centrée à `+16` en Z, pied à 48, marche 3. Bande
`X [168,5625;348,5625) × Y [246;262) × Z [48;80)`.
Les échantillons de cellules donnent tous Z16, normale `+Z`,
praticables avec le masque du bloc `0x40` au seuil Z51,
sans portail. Le test d'acteurs et le balayage du contrôleur
avec son masque de canaux `0xFFFFFFFF`, avant puis après
intégration, ne trouvent pas d'obstacle dans cette bande.
Les zones 1–4 couvrent la bande comme la tuile du héros;
la zone 0 est hors bande et B reste sélectionné par le héros
immobile, pas par la cible logique ni la caméra.

**Premiers candidats hors borne, sans mouvement.** Le
bloc 3 occupe `X [96;120) × Y [248;264) × Z [32;64)`.
Le probe est libre jusqu'à une racine X132 incluse et trouve
3 une unité 16.16 plus à l'ouest. À pas inchangé, le
recouvrement commencerait au 84e neutre. Plus loin, le
premier échantillon de terrain bloquant est X71 (colonne 2,
près du bord X72), Y246 : Z80, praticabilité brute `0x41`,
propriété `0x10`. Le pied ouest entrerait dans cette
colonne si la racine passait sous X84. Ces projections
statiques ne valent pas observation d'un contact ni preuve
que ces conditions restent constantes après la borne.

**64 neutres et arrêt à 1964.** Les deux wrappers sont
intégrés dès le B de l'échantillon 1901 (trace 1900).
2 va à `(334,125;254;48)` puis recule de 2,4375 px à
chaque échantillon jusqu'à `(180,5625;254;48)`; 3 ne
bouge pas. `ForceX=FinalForceX=−159744`, forces Y/Z nulles,
plancher Z16 sans appui (ni sol moteur, ni entité porteuse).
Les rapports H1/H2 de fin de tick sont `(0;0;0;0)` :
`EvaluateEntitySupport` appelle `Move(0)` en Z après XY
et réinitialise ce rapport. Ce n'est pas un pas nul :
`LastTickDeltaX=−159744`, sans propriétaire X ni flag
`ForceAdjusted`. En général une réduction qui avance
encore ne suffit pas à lever ce flag; le chemin ouest
avec `NoObstacleSlide` le pose si la demande n'obtient
pas de progrès au seuil de 0,01 px. B l'aurait lu au tick
suivant, avant la remise à zéro de la physique. Ici ni
écrêtage, ni pas nul, ni lecture vraie ne sont observés.

Chaque tick donne B `24 @296` (retour de taille 0,
`Result=1`, `_34=267`, marqueur 0 et compteur résiduel 81),
puis `FF @387/@427/@451`; ni A, ni C. Caméra toujours
sur 2, héros et Jess fixes, gant 59 acquis, `G0x01E0`
inchangé, contrôle `0x04`, aucun dialogue, naissance,
warp, changement de cellule ou effet observé. Arrêt
sur borne : aucun tick suivant, `@297/@299/@302` non
exécutés, aucun coffre, chargement réel, activation du
port, audio, visuel ni sauvegarde qualifiés.

Build sans erreur et **385 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Statut **🧪**.

## T2.2.230 : contact des blocs et reprise de `@296` en 249

Le vingtième banc préserve les dix-neuf précédents et rejoue
jusqu'à 1964 : 2 à `(180,5625;254;48)`, force ouest
`−159744` en 16.16, cible caméra et logique de B; 3 à
`(108;256;32)`. Les deux blocs sont intégrés, `ForceAdjusted=0`,
et B attend à `@296`.

**Sonde sur les blocs intégrés.** Les deux boîtes mesurent
`24×16×32`, centrées à `+16` en Z, masque de cellules
`0x40` et canaux de balayage `0xFFFFFFFF`. Les 24 pas
autorisés donneraient X122,0625 sans obstacle. La bande
du bloc 2 est `X [110,0625;192,5625) × Y [246;262) × Z [48;80)`.
À Z51 (pied 48 + marche 3), terrain praticable Z16,
normale `+Z`, sans portail ni tiers dans le volume. Elle
reste dans les zones B 1–4, sélectionnées par la tuile
inchangée du héros. Le balayage moteur est libre jusqu'à
la racine X132 incluse. Le probe d'acteurs reste libre à
X132 et désigne le record 3 dès `X=132−1/65536` : la face
ouest de 2 entre dans l'empreinte de 3
`[96;120) × [248;264) × [32;64)`.

| Échantillon (trace) | B avant physique | Mesure physique du bloc 2 |
|---|---|---|
| 1965–1983 | `24 @296` lit 0, reste à 296 | 19 pas complets de `−2,4375 px`, de X180,5625 à X134,25; pas de propriétaire de contact. |
| **1984 (1983)** | Lit 0, reste à 296 | Premier écrêtage : X134,25 → X132, `ΔX=−2,25 px` (`−147456` en 16.16). `XCollisionEntity=3`, `ForceAdjusted=0` car le pas avance. |
| **1985 (1984)** | Lit encore 0, reste à 296 | Premier pas nul à X132, propriétaire 3. La physique pose pour la première fois `ForceAdjusted=1`. |
| **1986 (1985)** | Lit 1 et avance à 297 | X132 inchangé, propriétaire 3 et `ForceAdjusted=1` en fin de tick; `ForceX=FinalForceX=−159744` malgré la nouvelle cible d'animation. |

Au contact, la boîte de 2 est
`[120;144) × [246;262) × [48;80)`. Le bloc 3 reste fixe;
Y254 et Z48 de 2 ne changent pas, forces Y/Z nulles,
plancher Z16 et aucun appui. L'appel `Move(0)` de la
passe de support écrase H1/H2 en fin de tick, y compris
au contact. Le delta réel, les empreintes, le propriétaire
X (record 3) et le compteur de contacts incrémenté une fois
par tick bloqué distinguent l'écrêtage et le pas nul.

**Reprise et arrêt.** À 1986, les sept instructions B
sont `24 @296` (taille retournée 1), `1A 00 @297`
(demande d'animation 0), `BD 3D 00 @299` (demande de
SFX 61, trace dégradée sans `SoundPlayer`), `37 14 @302`
(suspension, marqueur 302, compteur 0), puis `FF @387/@427/@451`.
Sur les ticks précédents, seuls `@296` et ces trois
terminateurs tournent. Ni A, ni C. `_34=267`, `Result=1`;
animation 0 validée en fin de tick, après la physique qui
utilise encore l'animation 3. Suivi caméra et logique
sur 2, héros et Jess fixes, gant 59 acquis, `G0x01E0`
inchangé, contrôle `0x04`, aucun dialogue, naissance, warp,
effet ou changement de cellule.

Arrêt après 22 neutres sur la suspension à `@302`, sans
tick suivant. Pas de sortie de l'attente de 20 ticks,
de coffre, de chargement réel, d'activation du port, de
lecture audio, de visuel ni de sauvegarde qualifiés.

Build sans erreur et **386 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Statut **🧪**.

## T2.2.231 : sortie de l'attente `@302` en 249

Le vingt-et-unième banc préserve les vingt précédents et
rejoue jusqu'à 1986. Le bloc 2 est à `(132;254;48)` contre
le bloc 3 à `(108;256;32)`, toujours cible de B et de la
caméra. Animation 0 validée après physique, force résiduelle
`−159744` en 16.16, `XCollisionEntity=3`, `ForceAdjusted=1`.
B attend à `@302`, compteur 0, avec le héros sous `0x04`
et le gant 59 acquis.

**Chemin borné et provenance.** `37 14 @302` lit le
marqueur et le compteur de sa propre attente. Il compare
l'ancienne valeur à 20, puis incrémente; il ne lit ni le
contact, ni `ForceAdjusted`, ni le gant. Après l'avance
de deux octets, `00 @304` efface le marqueur et cède à
PC 305. `2D 01 @305` est hors borne, sans activation du
record 1. Les zones B restent celles du héros, immobile
en tuile `(14;13)` : racine 140 et terminaisons des
racines 380, 388 et 428. Les blocs n'ont pas de racine
A/C. Aucun ordre de marche au tick de sortie, donc pas
de nouvelle bande à qualifier : les volumes de 2 et 3
restent contigus, sans recouvrement, à la face X120.

L'animation 0 de l'en-tête `alundra_25` a vitesse 0,
accélération logique 0 et aucune impulsion Z. Au
premier neutre, B voit encore l'état avant physique,
puis la physique annule la force et sa cible. Une
demande de déplacement nulle remet à zéro le propriétaire
X sans éloigner les blocs; `ForceAdjusted` retombe à 0.
Le compteur de contacts reste à 3, plancher Z16 sans
appui pour 2, rapports H1/H2 finaux nuls et aucun delta
réel. La caméra suit toujours 2.

| Échantillon (trace) | B racine 140 | État après le tick |
|---|---|---|
| 1987 (1986) | `37 @302`, compteur 1, reste à 302 | Force et flag nuls, plus de propriétaire X. |
| 2006 (2005) | Compteur **20**, taille retournée 0 | Toujours à 302, sans reprise. |
| **2007 (2006)** | Compteur **21**, taille 2; `00 @304` | Suspension à PC **305**, marqueur 0, `_34=267`, `Result=1`. |

Chaque tick donne ensuite `FF @387/@427/@451`; ni A,
ni C. Héros, Jess et blocs immobiles, gant 59 et
`G0x01E0` conservés, contrôle `0x04`. Aucun dialogue,
nouvelle temporisation, naissance, effet, demande de
son, mutation de cellule ou warp au tick terminal.
Arrêt après 21 neutres; aucun tick après 2007, coffre,
chargement réel, activation du port ou audio qualifié.

Build sans erreur et **387 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Statut **🧪**.

## T2.2.232 : naissance de Septimus et marche nord en 249

Le vingt-deuxième banc préserve les vingt-et-un précédents et rejoue
jusqu'à 2007 : B à PC 305, bloc 2 à `(132;254;48)` comme cible de
B et de la caméra, bloc 3 à `(108;256;32)`. Le héros est sous `0x04`,
le gant 59 acquis et `G0x01E0` posé.

**Activation et provenance.** `2D 01 @305` crée Septimus (record 1)
avec le bloc 2 pour parent. Le record est activé, `SpriteDirection=0x83`,
index 12 de la page carte; le spawn ordinaire est écarté par la condition
de zone/direction (`0x40` absent). Le spawn scripté contourne cette
condition, pas `IsEnabled`; la fenêtre exportée est `(0;0)–(51;59)`.
`XPos=10, YPos=36, Height=2` donnent `(132;296;16)` : le Z est
`Height × 8`, pas ×16. Le prefab et l'en-tête 12 sont résolus dans
l'export; drapeaux `0x83A180`, volume relatif `(-10;-6;0)` de
`20×12×32`, aucun contenu. Racines carte A–E et racines sprite nulles;
F carte `0x82` pointe sur `@472`, non sollicité au neutre.

Au tick de naissance, `43 01 @307` trouve le record nouvellement
inscrit et cible B sur lui (`Result=1`), sans changer la cible caméra.
`09 10 @309` l'oriente nord; `0B 09 50 00 @311` fixe l'animation 9
et mémorise `(132;296)`. Cette attente sort si l'écart entier absolu
sur X **ou** Y atteint 80 px. Le détour reste inactif en l'absence
d'écrêtage. Les autres B terminent ensuite à `FF @387/@427/@451`;
aucun A/C du nouveau record ni des blocs.

**Borne avant la poursuite.** L'animation 9 de Septimus (vitesse 208,
accélération logique et impulsion Z nulles) donne `−1,625` px par
pas nord et `+2,4375` px à l'est. Le rectangle balayé garde Z16
plat et praticable sous le masque `0x40`; gravité logique 128,
viscosité Z 4096, glisse 0. Le sommet du volume coïncide avec le
dessous de 2 à Z48 et son flanc ouest X122 reste à l'est du bord
X120 de 3. Aucun tiers dans la bande nord ni dans le pas est du
tick terminal; le balayage moteur avec le volume et le filtre du
contrôleur de Septimus est libre après le premier neutre, avant
de poursuivre. Zones 1–4, comme pour le héros immobile en `(14;13)`.
Le port réciproque est sous le point de naissance `(5;18)` mais
seul le héros peut le déclencher; il est hors de sa tuile.
Après 49 pas l'écart vaut 79,625 px, après 50 il vaut 81,25 px;
B lit ce dernier écart au **51e** neutre.

| Échantillon (trace) | B racine 140 et observations après physique |
|---|---|
| **2008 (2007)** | Naissance slot 8 : parent 2, pas nord à `(132;294,375;16)`, force Y `−106496` en 16.16, appui logique Z16. Entité en file d'intégration moteur : animation 9 ciblée mais non publiée, contrôleur pas encore à l'appui. B suspend à `@311`. |
| **2009 (2008)** | Septimus intégré, animation 9 publiée et appui moteur confirmé, pas nord inchangé. |
| **2057 (2056)** | B lit encore 79,625 px et suspend à `@311`; la physique amène Septimus à `(132;214,75;16)` sans contact ni `ForceAdjusted`. |
| **2058 (2057)** | B lit 81 px tronqués; `5A 82 08 @315` oriente les acteurs admissibles, héros compris, à l'ouest. `09 18 @318` remet Septimus à l'est; `5B 02 03 18 @320` ordonne au bloc 2 l'animation 3 vers l'est. `0B 09 90 00 @324` mémorise `(132;214,75)` pour 144 px et suspend (`_34=267`, `Result=1`). Septimus prend le pas est du même tick, force X `159744`, arrive à `(134,4375;214,75;16)`. Les blocs n'ont pas bougé. |

B reste sur Septimus, la caméra sur 2. Au premier tick en file,
H1/H2 est nul malgré le déplacement logique. Après intégration,
H2 demandé/réalisé vaut `−1,625` vers le nord; au tick terminal
H1 demandé/réalisé vaut `+2,4375` vers l'est. Le bloc 2 applique encore
l'animation 0 pendant cette physique; l'animation 3 devient courante
en fin de tick, sans force ni delta est mesurés. Contrôle `0x04`,
drapeaux, gant, cellules et port inchangés; aucun dialogue, effet ni
opcode de son. Arrêt à la première suspension `@324`, sans tick suivant,
coffre, activation du port, chargement réel ou audio qualifié.

Build sans erreur et **388 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.233 : marches est et sortie de `@324` en 249

Le vingt-troisième banc préserve les vingt-deux précédents et rejoue
jusqu'à **2058**. Septimus (record 1) est en `(134,4375;214,75;16)`,
animation 9 est, appui moteur et logique. Le bloc 2 a publié l'animation
3 vers l'est sans encore bouger de `(132;254;48)`; il reste la cible
caméra. Le bloc 3 est fixe en `(108;256;32)`.

**Provenance et première suspension.** La zone B de racine 140
conserve sa propre cible et son état entre ticks : ce n'est pas le
`LogicEntity` résiduel du héros après les autres zones B. À 2058 cette
zone reprend à `0B 09 90 00 @324`, marqueur 324, origine
`(132;214,75)`, `_34=267`, `Result=1`. L'attente lit l'écart entier
absolu sur X ou Y avant physique, sans attendre une fin d'animation.
La sortie `1A 00 @328` cible l'animation 0 sur Septimus;
`43 02 @330` part de Septimus, trouve le bloc 2 chargé et recible
cette zone B (`Result=1`) sans reciblage caméra. `0B 03 30 00 @332`
réitère l'animation 3 de 2 et mémorise son origine pour une attente
de 48 px. `1A 00 @336` n'est pas exécuté.

**Balayage avant le pad.** Les animations courantes 9 et 3
(vitesse 208, accélération logique et impulsion Z nulles) donnent
chacune `+2,4375` px par tick, soit `159744` en 16.16. Aucun
des deux acteurs n'a le marqueur de Z logique; l'animation d'arrêt
de Septimus ne remplace donc pas la marche dans la physique du
tick terminal. La sonde moteur, au masque `0xFFFFFFFF` avec la
marge (`SkinWidth`) des contrôleurs, ne trouve pas d'obstacle sur les
deux bandes, pas terminal inclus :

| Acteur | Intervalle X balayé | Empreinte Y | Volume Z et appui |
|---|---|---|---|
| Septimus | `[124,4375;290,6875)` | `[208,75;220,75)` | `[16;48)`, appui terrain Z16 |
| Bloc 2 | `[120;290,25)` | `[246;262)` | `[48;80)`, plancher Z16 sans appui |

Terrain plat et franchissable au masque `0x40`, sans glisse ni
portail sur ces bandes. Le bloc 3 est à fleur du bord ouest de 2
au départ, sans pénétration et en séparation dès le premier pas;
les bandes des marcheurs sont disjointes en Y et sans tiers.
Zones 1–4 et héros immobile en tuile `(14;13)` hors portail. Le
premier pas de Septimus est déjà acquis à 2058; le 60e pas depuis
l'origine franchit 144 px et B le lit au **60e neutre** de ce banc,
dans la borne de 64.

| Échantillon (trace) | Écart lu par B avant physique | X Septimus / bloc 2 après physique |
|---|---|---|
| 2059 (2058) | `2` px tronqués, toujours `@324` | `136,875 / 134,4375` |
| 2117 (2116) | `143` px tronqués, toujours `@324` | `278,25 / 275,8125` |
| **2118 (2117)** | `146` px tronqués; `@328`, `@330`, puis `@332` suspend avec origine `(275,8125;254)` | `280,6875 / 278,25` |

Un passage physique par acteur et par neutre. Pour Septimus,
H1 demandé/réalisé `+2,4375`, H2 nul, puis animation 0 publiée
à 2118 après le pas résiduel. Pour 2, `Move(0)` d'appui peut
écraser le rapport H1/H2 de fin de tick : le delta X logique et
la pose mesurée établissent le pas entier à chaque tick. Aucun
propriétaire X, écrêtage ni `ForceAdjusted`. La caméra reste sur
2, qui conserve l'animation 3 et prend aussi la cible de B au
dernier tick. Les autres B terminent à `FF @387/@427/@451`; ni A
ni C. Contrôle `0x04`, gant 59, `G0x01E0`, autres flags, cellules
et port inchangés. Aucun dialogue, naissance, effet ou opcode de
son. Aucun tick après la suspension `@332`, coffre, activation
du port, chargement réel ou audio qualifié.

Build sans erreur et **389 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.234 : sortie de `@332`, retrait des blocs et message de Septimus en 249

Le vingt-quatrième banc préserve les vingt-trois précédents et rejoue
jusqu'à **2118**. B (racine 140) conserve `@332`, marqueur 332,
origine `(275,8125;254)`, `_34=267`, `Result=1`. Le bloc 2 est
à `(278,25;254;48)`, animation 3 est et cible de B et de la
caméra. Septimus est en `(280,6875;214,75;16)`, animation 0
désormais courante mais force X résiduelle `159744`. Le bloc 3
reste en `(108;256;32)`.

**Bande et borne avant le pad.** Le bloc 2 parcourt `2,4375` px
par tick, de X278,25 à X324,5625 en 19 pas. Balayage moteur du
volume `24×16×32` sur la bande `[266,25;336,5625)×[246;262)×[48;80)`,
masques terrain `0x40` et moteur `0xFFFFFFFF`, sans tiers ni
portail; terrain praticable et plat à Z16, mais toujours sans
appui pour le bloc. L'enveloppe de Septimus (volume `20×12×32`,
Y `[208,75;220,75)`, Z `[16;48)`) est libre même en sondant un
pas est de marge. Son animation 0 courante ne porte ni mouvement
ni impulsion : au premier neutre la force résiduelle disparaît
sans delta; l'appui Z16 reste intact. Le héros demeure hors
portail en tuile `(14;13)` dans les zones B 1–4. Le 20e pas
depuis l'origine de `@332` porte l'écart de 46,3125 à 48,75 px.
B le lit au **20e neutre** de ce banc, dans la borne de 24.

| Échantillon (trace) | Écart entier lu avant physique | Bloc 2 après le tick |
|---|---|---|
| 2119 (2118) | 2, reste à `@332` | X280,6875, delta `+2,4375` |
| 2137 (2136) | 46, reste à `@332` | X324,5625, delta `+2,4375` |
| **2138 (2137)** | **48**, `@332` avance | X324,5625, aucun nouveau pas |

**Chemin terminal et ordonnancement.** `1A 00 @336` cible
l'animation 0 du bloc 2; `67 81 @338` rend le suivi au héros
sans encore changer B. `43 01 @340` trouve Septimus à partir de
2 et lui passe B. `2E 02 @342` puis `2E 03 @344`, depuis
Septimus, marquent les deux blocs (`Result=1` à chaque appel).
Cette destruction simple ne produit ni butin ni effet de
casse. Les blocs sont recyclés avant physique/C : leurs slots
6 et 7 sont libérés et leurs volumes sortent des collidables.
CasaEngine les conserve encore dans sa liste brute, marqués
`ToBeRemoved`. Le compteur de mouvement ne progresse plus
pour eux; `ForceX`, `FinalForceX` et `LastTickDeltaX` de 2
restent à `159744` sur l'objet retiré, valeurs du pas précédent
et non preuve d'un déplacement au tick de retrait.

`0D 84 01 @346` résout le nœud local `M249_S004` (une page,
aucune commande Yarn avant celle-ci), avec Septimus pour
locuteur : nom `0x10C`, portrait accepté. La boîte mode 1
s'ouvre en `slide-in`, masque par défaut 3, contrôle héros
`0x04 → 0x14`, sans choix. `39 @349` suspend avec
`_34=267`, `Result=1`; les autres B terminent ensuite à
`FF @387/@427/@451`, sans A/C, nouvelle racine ni naissance.
Le chemin d'ouverture appelle le son 6 si un lecteur est
attaché; il n'y en a pas dans ce banc, et aucun audio n'est
qualifié. Gant 59, `G0x01E0`, autres flags, cellules et port
inchangés; aucun warp, coffre ou chargement réel. La boîte
reste ouverte; aucun tick après 2138.

Build sans erreur et **390 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.235 : fermeture de `M249_S004` et reprise de `@349` en 249

Le vingt-cinquième banc préserve les vingt-quatre précédents et
rejoue jusqu'à **2138**. `M249_S004` est ouvert sur Septimus
en mode 1, masque 3, contrôle `0x14`. La zone B (racine 140)
conserve Septimus, PC 349, marqueur 0, `_34=267`, `Result=1`;
la caméra suit le héros. Les blocs 2/3 ont déjà quitté les
collidables et attendent leur éviction de la liste de CasaEngine.

**Borne à 50 Hz, sans texte.** L'unique page compilée
`line:M249_S004_p0` contient 76 glyphes dont 4 marqués,
2 sauts de ligne et 1 marqueur de voix consommé sans délai.
Les deux sauts tiennent sur trois rangées, donc aucun
défilement. Les octets de B ne changent ni la cadence du texte
ni le masque de fermeture. Les 18 passes d'entrée, puis le
premier pas de l'interpréteur suivi de 78 intervalles de
4 passes (fin de texte comprise), la passe du front et sa
lecture décalée, puis les 18 passes de sortie donnent
**`18 + (1 + 78 × 4) + 2 + 18 = 351` ticks** (7,02 s
logiques). Le masque 3 autorise un front sur page entièrement
affichée; le temporisateur autonome n'est pas exercé.

**Provenance de la reprise.** `39 @349` ne lit que l'ouverture
de la boîte. À sa fermeture, il avance d'un octet; `00 @350`
efface le marqueur et cède à **PC 351**. `43 00 @351` n'est
pas exécuté : aucun ordre physique à sonder au tick terminal.
Le héros reste hors portail; aucun nouvel acteur ou
déplacement n'est nécessaire au chemin de reprise.

| Échantillon | Observation |
|---|---|
| 2139 | Les blocs sont évincés de la liste moteur avant B; `@349` attend toujours. |
| 2157 / 2465 | Premier / dernier glyphe, aucun défilement. |
| 2469 | Page prête, phase `typed`. |
| 2470 / 2471 | Un seul front Carré, puis neutre : la passe suivante lit le front, commence la fermeture et le retour du nom/portrait. B attend toujours. |
| **2489 (trace 2488)** | La boîte est libérée avant B; le nom est fermé et le portrait au repos. B avance de `@349` à `00 @350`, puis suspend à **351**. Contrôle `0x14 → 0x04`. |

Une passe dialogue par tick et **1 405 instructions B** sur la
borne, sans A/C : la racine 140 précède toujours les `FF`
`@387/@427/@451`. La caméra reste sur le héros; héros, Jess
et Septimus restent à l'appui, forces et deltas nuls. Aucun
effet de jeu, nouvelle boîte, naissance, mutation de cellule
ou warp; gant 59 et `G0x01E0` conservés. Le chemin de fermeture
appelle le son 7 si un lecteur est attaché; aucun audio n'est
qualifié. Aucun tick après 2489, coffre, activation du port
ou chargement réel.

Build sans erreur et **391 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.236 : reprise de PC 351 et message de Jess en 249

Le vingt-sixième banc préserve les vingt-cinq précédents et
rejoue jusqu'à **2489**. `M249_S004` est fermé, nom et portrait
au repos, blocs 2/3 absents du moteur. La zone B (racine 140)
conserve Septimus, PC 351, marqueur 0, `_34=267`, `Result=1`.
La caméra est sur le héros, sous contrôle `0x04`.

**Dépendances avant le pad.** `43 00 @351` consulte les
records à partir de Septimus, dont le statut permet la
recherche. L'unique record 0 chargé est Jess, en
`(337,125;186,5;16)`; le héros a l'ID `−1`. L'asset Yarn
de la carte résout `M249_S002` indépendamment de la boîte
précédente : une page, aucune commande Yarn, trois marqueurs
de ralentissement qui ne sont pas interprétés à l'ouverture.
Jess porte ses propres données de portrait et de nom (`0x104`).
Les zones 1–4 du héros restent actives, sa tuile est hors
portail. Aucun ordre de marche, d'animation ou de direction
sur ce chemin; pas de bande nouvelle à balayer.

**Un neutre, échantillon 2490 (trace 2489).** `43 00 @351`
recible B sur Jess et pose `Result=1`. `0D 82 01 @353` ouvre
la boîte locale de Jess, mode 1, masque 3, phase `slide-in`,
sans choix ni glyphe interprété. Son nom et son portrait sont
acceptés; le contrôle passe de `0x04` à `0x14`. `39 @356`
suspend avec `_34=267`, `Result=1`; la caméra reste sur le
héros. Les autres B terminent ensuite à `FF @387/@427/@451` :
six instructions B en tout, un passage dialogue, ni A ni C.

Jess et Septimus reçoivent chacun un tick physique. Eux et
le héros restent à leur pose et à l'appui, forces et deltas
nuls. Gant 59, `G0x01E0`, autres flags,
cellules et port inchangés; aucun effet de jeu, naissance
ou warp. Le son d'ouverture est conditionné par un lecteur,
absent dans le banc. Arrêt à la boîte ouverte, sans
`@357`, tick suivant, coffre, activation du port,
chargement réel ou audio qualifié.

Build sans erreur et **392 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.237 : fermeture de `M249_S002` et ouverture de `M249_S005` en 249

Le vingt-septième banc préserve les vingt-six précédents et
rejoue jusqu'à **2490**. `M249_S002` est ouvert sur Jess,
mode 1, masque 3, contrôle `0x14`. La zone B (racine 140)
conserve Jess, PC 356, marqueur 0, `_34=267`, `Result=1`;
la caméra suit le héros.

**Borne à 50 Hz, sans texte.** L'unique page de `M249_S002`
compte 27 glyphes (25 ordinaires, 2 marqués), 1 marqueur
de voix gratuit et 3 ralentissements. Aucun saut de ligne,
donc pas de défilement. Les ralentissements prennent chacun
un pas d'interprétation puis portent le délai du pas suivant
de 4 à 8 passes. Le premier pas prend une passe; la fin
du texte demande son propre pas. En comptant 18 passes
par glissement de boîte et deux passes pour le front et sa
lecture décalée, la borne est
**`18 + [1 + (27 + 3 + 3) × 4] + 2 + 18 = 171` ticks**
(3,42 s logiques). Les 27 instants d'apparition correspondent
au calendrier dérivé des jetons. Aucun appui avant que la
page soit prête; le temporisateur autonome n'est pas exercé.

**Dépendances et chemin terminal.** `39 @356` ne lit que
l'ouverture de la boîte. À sa fermeture, `43 01 @357`
part de Jess et sélectionne l'unique record 1 chargé,
Septimus. `0D 85 01 @359` résout `M249_S005` dans l'asset
local (une page, aucune commande Yarn), puis `39 @362`
suspend; le locuteur, le nom `0x10C` et le portrait sont
ceux de Septimus. Le héros reste hors portail. Aucun
ordre physique dans ce chemin, donc aucun nouveau
balayage; il n'y a pas de rupture à franchir.

| Échantillon | Observation |
|---|---|
| 2509 / 2637 | Premier / dernier glyphe de `M249_S002`, sans défilement. |
| 2641 | Page prête, phase `typed`. |
| 2642 / 2643 | Un seul front Carré, puis neutre : la passe suivante commence la fermeture. B attend encore à `@356`. |
| **2661 (trace 2660)** | `M249_S002` est fermé avant B (`0x04` lu à `@356` et `@357`). B ouvre `M249_S005` en mode 1, masque 3, `slide-in` (`0x14` de nouveau), puis suspend à **`@362`**. `_34=267`, `Result=1`, marqueur 0. |

Une passe dialogue par tick et **687 instructions B**,
dont les fins des autres zones `FF @387/@427/@451`; ni A
ni C. B cible désormais Septimus, la caméra reste sur le
héros. Héros, Jess et Septimus immobiles et à l'appui,
forces et deltas nuls. Gant 59, `G0x01E0`, autres flags,
cellules et port inchangés; aucun effet de jeu, naissance
ou warp. Les sons d'ouverture et de fermeture sont
conditionnés par un lecteur absent du banc. `M249_S005`
reste ouvert, sans tick suivant, coffre, activation du port,
chargement réel ou audio qualifié.

Build sans erreur et **393 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.238 : fermeture de `M249_S005` et attente `@363` en 249

Le vingt-huitième banc préserve les vingt-sept précédents et rejoue
jusqu'à **2661** : `M249_S005` est ouvert sur Septimus (record 1,
mode 1, masque 3, série 6), B est à `@362`, contrôle `0x14` et
caméra sur le héros. Le nœud local est celui vérifié au banc
précédent (une page, sans substitution ni commande Yarn).

**Budget à 50 Hz, sans texte.** La page compte 92 glyphes
(91 ordinaires, 1 marqué), un marqueur de voix gratuit et
deux sauts de ligne. Ils tiennent dans les trois lignes du
tampon : ni défilement, ni ralentissement, ni attente de curseur.
Chaque saut coûte un pas comme un glyphe. Le premier pas prend
une passe, les suivants et la fin de texte quatre chacun.
Avec les deux glissements et le front lu à la passe suivante :
**`18 + [1 + (92 + 2) × 4] + 2 + 18 = 415` ticks** (8,30 s
logiques). Le calendrier des 92 glyphes est vérifié sans
publier le texte.

**Chemin terminal et provenance.** `39 @362` ne lit que l'état
de la boîte. Une fois la boîte fermée, il avance d'un octet
et `37 01 @363` ouvre une attente temporisée : le marqueur
hérité vaut 0 et ne correspond pas au PC, donc le compteur
hérité de `@332` (X `275,8125` en 16.16, soit `18075648`) n'est
pas lu comme durée. L'attente pose marqueur 363 et compteur 0
et suspend sans avancer. `Result=1` et `_34=267` restent
inchangés. Le tick n'ordonne aucun effet ni mouvement : la
sonde aux volumes en place ne trouve pas d'obstacle, le héros
est hors portail et aucun nouveau balayage n'est requis.

| Échantillon | Observation |
|---|---|
| 2680 / 3052 | Premier / dernier glyphe, aucun défilement. |
| 3056 | Page prête (`typed`). |
| 3057 / 3058 | Seul front Carré, puis neutre : la passe suivante entame la fermeture. B attend encore à `@362`. |
| **3076 (trace 3075)** | La boîte et le nom se ferment. `39 @362` lit la boîte fermée et le contrôle est `0x04`; `37 01 @363` suspend au même tick. Aucune nouvelle boîte. |

Une passe dialogue par tick et **1661 instructions B** (quatre
par tick ordinaire, cinq au terminal, dont `FF @387/@427/@451`);
ni A ni C. B garde Septimus et la caméra reste sur le héros.
Héros, Jess et Septimus gardent leurs poses et volumes, l'appui
à Z16 et des forces et deltas nuls. Les blocs restent évincés.
Gant 59, `G0x01E0`, autres flags, cellules et port inchangés.
Le contrôle reste verrouillé (`0x04`). Aucun tick suivant :
l'attente n'est pas consommée et le test de son `A8 @365` n'est
pas exécuté. Ni temporisateur autonome de boîte, coffre,
chargement réel, activation du port ni audio qualifié.

Build sans erreur et **394 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.239 : sortie de `@363` et retour du contrôle en 249

Le vingt-neuvième banc préserve les vingt-huit précédents et rejoue
jusqu'à **3076** : `M249_S005` est fermé (série 6), la racine B 140
cible Septimus à `@363`, marqueur 363, compteur 0, `Result=1`,
`_34=267`. La caméra suit le héros, encore verrouillé (`0x04`).
`G0x01E0` est posé, `G0x01E1/G0x01E5` sont clairs, le gant 59 est
acquis et le héros est hors portail, dans les zones 1 à 4.

**Budget décodé : trois neutres à 50 Hz.** Pour `37 01 @363`,
le compteur déjà initialisé est comparé à 1 avant incrément :
deux appels jusqu'à l'avance, puis un neutre pour franchir la
rupture `00 @370`. `A8 @365` écrit explicitement 0 dans `Result`,
même si le test précédent valait 1. `03 FD FF @366` ne prend donc
pas son retour de −3 à `@363`; la branche vraie n'est pas exercée.
`A5 @369` atteint le directeur BGM : l'indice initial est 0, le
fondu est désarmé et le banc n'a ni service audio ni lecteur SFX
ou musique. Le chemin de restauration du volume et de `PlaySequence`
n'a pas de sortie audio dans ces conditions; aucun changement d'état
BGM mesuré. Ce n'est pas une preuve de lecture, ni de fin de
chargement audio réel.

| Échantillon (trace) | Observation |
|---|---|
| 3077 (3076) | `37 @363` suspend, compteur 1. |
| 3078 (3077) | `37` avance, compteur 2 puis marqueur remis à 0; `A8 @365` donne 0, `03 @366` tombe à `A5 @369`, puis `00 @370` suspend à PC 371. Septimus reste cible B et le contrôle vaut `0x04`. |
| **3079 (3078)** | `05 @371` confirme `G0x01E0`, `05 @374` pose `G0x01E1`, `42 @377` recible B sur le héros, `11 @378` rend le contrôle (`0x00`), `FF @379` termine l'appel. Arrêt sans rejouer la racine. |

Une passe dialogue par tick et **20 instructions B** (4, 8 et 8,
dont `FF @387/@427/@451` à chaque tick); ni A, C ni F. Aucune
nouvelle boîte, naissance, destruction ou demande de warp. Héros,
Jess et Septimus gardent leurs poses, volumes et appuis à Z16,
forces et deltas nuls. La caméra ne change pas de cible, les blocs
restent évincés, l'inventaire, les autres flags, les cellules et les
portails ne changent pas.

**Approche du coffre, statique seulement.** Au retour du contrôle,
une seule polyligne est sondée à Z16, depuis la pose live du héros :
`(339,1875;222,875) → (339,1875;240) → (180;240) → (180;144)`,
longueur **272,3125 px**. Les bandes des trois segments respectent
le masque `0x10041`, l'appui est plan et franchissable; aucune
intersection avec un volume d'acteur ou un portail, aucun obstacle
au balayage (`0xFFFFFFFF`). Le record 6 est
à `(180;120;16)`, volume `[168,191) × [113,128) × [16,31)` et F
legacy `@480`. La pose d'arrêt proposée laisse **9 px** entre
volumes : aucun déplacement joué, aucun contact, latch ou F.
Pas de tick après 3079, de vrai chargement, d'activation du port
ni de recette en jeu.

Build sans erreur et **395 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.240 : approche au pad sans contact du coffre 249/6

Le trentième banc préserve les vingt-neuf précédents et rejoue
jusqu'à **3079** : héros à `(339,1875;222,875;16)`, forces nulles,
contrôle `0x00`, caméra sur le héros; B retient `FF @379`.
`G0x01E0/G0x01E1` sont posés, `G0x01E5` est clair et le gant 59
est acquis. Aucun équipement de bottes (niveau 0), aucun objet en
cours d'utilisation; le gant ne modifie ni le pas ni le masque
dans ce trajet sans Carré. Le masque marche `0x10041` et le seuil
de 3 px restent constants.

**Budget.** En marche, les pas pleins NS/EO valent
`1,625/2,4375` px à 50 Hz. Avec le décalage d'accélération 1,
le premier pas est un demi-pas, puis le premier neutre d'Idle
rend le demi-pas résiduel; le second annule les forces. Un
segment freiné parcourt donc exactement le nombre de maintiens
fois le pas plein. Il faut 11 Bas pour atteindre Y240 au
freinage et 66 Gauche pour placer toute l'empreinte X dans
`[168,191)` (le centre doit être dans `[178,180]`). Depuis ce
second pivot, il faut 61 Haut pour atteindre Y144 ou moins, sans
frein final : `11+2+66+2+61 = 142` ticks, sous le plafond de 180.

Avant chaque segment, la pose réelle et l'annulation des deux
axes fixent le départ de la sonde. Les bandes englobant
l'empreinte, les pivots et le frein résiduel sont libres
(balayage `0xFFFFFFFF`, aucun acteur ni portail); appui Z16
plan et propre, marche brute et propriété de sol à 0, zones B
1 à 4 stables sur chaque bande. Le segment Haut est sondé
jusqu'au premier pas admissible, pas jusqu'au coffre.

| Échantillon | Entrée et pose `(X;Y;Z)` | Force finale X/Y (16.16) |
|---|---|---|
| 3090 | Dernier Bas : `(339,1875;239,9375;16)` | `0 / 106496` |
| 3091 → **3092** | Deux neutres : `(339,1875;240,75;16)` dès le premier; pivot après annulation. | `0 / 53248` → `0 / 0` |
| 3158 | Dernier Gauche : `(179,53125;240,75;16)` | `-159744 / 0` |
| 3159 → **3160** | Deux neutres : `(178,3125;240,75;16)` dès le premier; pivot après annulation. | `-79872 / 0` → `0 / 0` |
| **3221 (trace 3220)** | 61e Haut : `(178,3125;142,4375;16)`, premier arrêt admissible. | `0 / -106496` |

L'empreinte finale `[168,3125;189,3125) × [135,4375;150,4375) ×
[16;48)` s'aligne entièrement en X avec le coffre. La séparation
passe de **9,0625 à 7,4375 px** au dernier pas, sans écrêtage,
contact ni latch. Aucun neutre de suite : la force nord reste
non nulle. Chaque tick trace seulement les fins B `@379/@387/@427/@451`
(**568** instructions), ni A, C ni F, avec une passe dialogue
sans boîte. Jess, Septimus et les autres acteurs gardent leurs poses;
caméra, contrôle, flags, gant, cellules et portails sont inchangés.
Aucun Carré, contact avec 249/6, vrai chargement, activation de
portail ou audio qualifié.

Build sans erreur et **396 tests ciblés réussis** : 248/249,
permanents 253/7, 302/9 et 372/8 et six exclusions (50/56
références natives inchangées). Recette en jeu non exercée : **🧪**.

## T2.2.241 : coffre legacy 249/6 et libération du latch

Le trente-et-unième banc préserve les trente précédents et rejoue
jusqu'à **3221** : héros à `(178,3125;142,4375;16)`, force nord
`−1,625`, séparation de `7,4375` px, contrôle `0x00`, gant 59 et
`G0x01E0/G0x01E1` posés. Le coffre 6 (`SpriteTableIndex=227`,
`Contents=0`) est à `(180;120;16)`, avec le bit d'interaction par
bouton; les entrées A/C/D sont nulles. Le seul saut d'opcode non
porté hérité est la demande XA `B9 @432` à la trace 1072,
déjà recensée et sans audio qualifié.

**Derniers Haut.** Le pas plein borne le premier contact à cinq
ticks. La bande sondée est `[168,3125;189,3125) ×
[127,3125;150,4375) × [16;48)`, appui plat à Z16, masque
`0x10041`, marche et propriété de sol brutes nulles, sans
portail. La boîte du coffre est le seul recouvrement de proxy.
Le balayage réduit des fixtures ne donne pas de hit dans cette
bande; la sonde de mouvement trouve `Y=135` libre et désigne
le coffre seul à la pose demandée `Y=134,3125`. Au cinquième
Haut, à **3226**, H1 est nul; H2 demande `−1,625` et réalise
`−0,9375` jusqu'à `(178,3125;135;16)`. Contact exclusif avec 6,
compteur de blocage incrémenté une fois, `ForceAdjusted=0`,
aucun latch ni F à ce tick. Haut s'arrête sur ce contact.

**Un seul F legacy.** Au front Carré de **3227**, quatre fins
B (`@379/@387/@427/@451`) précèdent `F:131 @480`
(`0D 09 00` : opérande partagé `0x09`, mode 0) et `FF @483`,
sans C. `Shared_S009_p0` ouvre `MenuOpen=0x08`, distinct de
`MessageBox=0x10`, sans choix, masque 3. Le latch mémorise le
coffre, sa pose et `Index2=0`, la pose affleurante du héros et son
nord `0x10`; le contact disparaît et les forces du héros sont
annulées. La racine ne contient aucun ordre de rotation.
Le `SpriteDirection` exporté `0x40` donne une cible `0x00` à
l'adoption, puis `5A 82 08 @315` inclut 6 dans la rotation de
groupe à **2058** (trace 2057). À la prise, direction courante et
cible restent `0x08`, alors que la direction calculée vers le
héros est `0x00` : cette pose distingue une rotation du coffre
vers le héros de l'absence de rotation observée.

**Budget de fermeture.** Le nœud compilé ne contient qu'un
`RunLine` sans substitution puis `Return`. Les 108 jetons
comptent 105 glyphes, deux sauts occupant des pas, et un
marqueur de voix gratuit. Trois lignes tiennent sans scroll,
sans ralentissement ni attente intermédiaire. Borne depuis
l'ouverture : **`18 + [1 + (105 + 2) × 4] + 2 + 18 = 467` ticks**
à 50 Hz (9,34 s logiques), sans texte publié.

| Échantillon | Observation |
|---|---|
| 3246 / 3670 / 3674 | Premier / dernier glyphe / page prête; pad neutre, aucun défilement. |
| 3675 / 3676 | Front Carré à page prête, puis relâchement et début du glissement de fermeture. Aucune réouverture. |
| **3694** | Boîte fermée, contrôle `0x00`, forces XY nulles, latch encore présent. Les quatre fins B reprennent au même tick. |
| **3695** | Premier Bas après sonde libre sur `[168,3125;189,3125) × [128;143,8125) × [16;48)` ; H2 `+0,8125` demandé et réalisé, H1 nul. Héros à `(178,3125;135,8125;16)`, orientation sud `0x00`, animation 1, latch libéré. Arrêt sans autre tick. |

Extension de **474 ticks** (`5 + 1 + 467 + 1`). Une passe
dialogue par tick; 32 instructions B sur huit ticks
hors gel et deux instructions F au seul tick de prise. Ni A/C
ni autre F. Le coffre et les autres acteurs gardent leurs poses,
appuis, animation et direction; la caméra suit toujours le
héros. Inventaire, flags, état BGM, effets, cellules et portails
inchangés. Aucun vrai chargement, activation de port, audio
qualifié, revisite ou comparaison native temporaire.

Build sans erreur et **397 tests ciblés réussis** : 248/249,
gardes permanentes 253/7, 302/9 et 372/8 et six exclusions
10/116, 242/4, 249/6, 298/9, 331/116 et 358/12.
**50/56 références natives inchangées**; recette manuelle en
jeu non effectuée (🧪).

## T2.2.242 : différentiel natif/legacy du coffre 249/6

Deux builds à partir de `67e651b8` rejouent la même arrivée
reconstruite de l'adoption (**0**) au premier recul (**3695**).
Le second ajoute seulement `249/Entities/6/F:131 @480`
au sélecteur F existant : opérande partagé `0x09`, mode 0,
`FaceHero: false`, nœud `Shared_S009`. Les attentes du banc
n'activent rien dans le dispatch.

Au **tick de trace 3226** (échantillon **3227**), quatre fins B
`@379/@387/@427/@451` précèdent la paire legacy
`0D 09 00 @480` (`Implemented`, taille 3) et `FF @483`
(`End`, taille 0). Ce sont les **deux seules instructions F**
de la capture legacy, contiguës, et le build natif n'en émet
aucune. Dans les deux builds, seul 249/6 entre en mode F sur
le front Carré. Le coffre garde `0x08` en direction courante
et cible, distinct du `0x00` calculé vers le héros : la parité
dynamique ne dépend pas d'un alignement préalable.

Après vérification et retrait de **cette seule paire** côté
legacy, les **3 696 états** et **16 680 instructions ordonnées**
(2 A, 13 466 B et 3 212 C) concordent octet pour octet :
**65 387 757 octets**, SHA-256
`9836C9D7B00D66E13BCC64410C38931E0D396733825085C6CAF1B0A29CD18A5B`.
Les tailles, opérandes et états d'interprétation sont conservés,
dont `B9 0B @432` (`UnknownSkipped`, trace **1072**, racine B
`@140`). Aucune transition du scénario n'est retirée :
`G0x01E0` à 155, gant 59 à 1214 (compteur d'inventaire 119)
et `G0x01E1` à 3079. Les acteurs, poses, suivi caméra,
verrous, appuis, forces, cellules, effets et indicateurs BGM
concordent.
Les textes et lignes rendues ne sont capturés que par leur
empreinte.

| Échantillon | États communs |
|---|---|
| 3079 | Contrôle `0x00` rendu, G01E0/G01E1 et gant acquis. Caméra sur le héros. |
| 3226 | Contact exclusif avec 249/6 en `(178,3125;135;16)`, sans latch. |
| 3227 | `MenuOpen=0x08`, pas de `MessageBox`, latch sur 249/6, forces nulles. |
| 3694 | Boîte fermée après 467 ticks à 50 Hz, contrôle `0x00`, latch conservé. |
| 3695 | Premier Bas en `(178,3125;135,8125;16)`, latch libéré. Aucun tick suivant. |

**Reproduction historique (`fc25c84f`).** Sur l'export autorisé en lecture seule
(`ALUNDRA_DIALOGUE_TEST_EXPORT`), construire puis exécuter
`FullyQualifiedName~Map249NorthChest6DispatchCapture` avec
`ALUNDRA_MAP249_CHEST6_EXPECT_NATIVE=0` et
`ALUNDRA_MAP249_CHEST6_CAPTURE` pointant sur un fichier
temporaire. Refaire le build avec la seule ligne
`(249, 6, 131) => (0x09, ImmediateMenuMode, FaceHero: false),`
dans `Alundra/Events/EventProgramRunner.ImmediateLocalDialogues.cs`,
relancer avec l'attente `1` et un autre fichier, comparer
les octets sans afficher les captures, puis enlever la ligne
et effacer les deux fichiers. Les préfixes SHA-256 de la DLL
chargée sont `961BE9E5` en legacy et `92AAF693` en natif.
Après retrait, le build retrouve exactement le SHA-256
complet de la DLL legacy. Seule la preuve de test reste,
sans capture brute, commutateur de dispatch ni tuple activé.

Sur cette DLL restaurée et sans capture, l'attente native
forcée donne **397 réussites et un seul échec attendu** :
`Map249NorthChest6DispatchCapture` retrouve `@480/@483` au
tick 3226. Avec l'attente legacy, build sans erreur et
**398 tests ciblés réussis**, dont les 31 bancs préexistants,
248/249, les gardes permanentes 253/7, 302/9 et 372/8 et les
six exclusions 10/116, 242/4, 249/6, 298/9, 331/116, 358/12.
Le sélecteur conserve **50/56 références natives**.

**🧪 Hors preuve :** vrai chargement depuis 248, revisite,
sauvegarde, audio audible et recette en jeu. Une activation
permanente de 249/6 relève d'un lot distinct.

## T2.2.243 : seul le F du coffre 249/6 devient natif

Seul `249/Entities/6/F:131 @480 → Shared_S009` rejoint le
sélecteur F (`0x09`, mode 0, `FaceHero: false`).
`ExportedEntryMap249ChestSharedMenuMatchesLegacy` garde le tuple
exact ; aucune autre racine n'est portée. Le recensement
de [T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes indexées et lisibles**, sans diagnostic
de compagnon ni de balayage, et **51/56 références natives**.
Les cinq exclusions concordent avec les gardes exactes :
`10/116/F:150`, `242/4/F:131`, `298/9/F:136`, `331/116/F:150`
et `358/12/F:131`.

`Map249NorthChest6NativeMatchesLegacyThroughTheRetreat` remplace
la capture de T2.2.242 par un différentiel permanent en mémoire
dans un seul build. Il rejoue la même arrivée reconstruite
et le même pad avec le dispatch par défaut, puis avec
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)` avant
le premier tick. Aucun nouveau crochet, variable de comparaison
ni fichier de capture. Les 31 bancs précédents sont conservés,
dont la prise legacy autonome.

Le banc exige exactement `0D 09 00 @480` (`Implemented`,
taille 3) et `FF @483` (`End`, taille 0) au **tick 3226** côté
legacy, et aucun F interprété côté natif. Après retrait de cette
seule paire, les **3 696 états** (0–3695) et **16 680 instructions
ordonnées** (2 A, 13 466 B et 3 212 C) sont identiques octet pour
octet, sans retirer le XA dégradé `B9 0B @432` de la trace 1072
ni les transitions de scène. `G0x01E0` à 155, gant 59 à 1214
et `G0x01E1` à 3079 concordent.

Contact exclusif à **3226** en `(178,3125;135;16)`. À **3227**
le latch vise 249/6 et `MenuOpen=0x08`, distinct de `MessageBox`.
Le coffre reste à `0x08` en direction courante et cible, alors
que la direction calculée vers le héros est `0x00` : aucune
rotation dans les deux dispatchs, même hors axe. La boîte se
ferme à **3694** ; le premier Bas libère le latch à **3695**,
en `(178,3125;135,8125;16)`. Aucun pas suivant ni autre route.

Build sans erreur et **398 tests ciblés réussis** : 248/249,
gardes permanentes dont 253/7, 302/9 et 372/8 et les cinq
exclusions.

**Recette en jeu en attente (🧪)** : vrai chargement depuis 248,
audio audible, rendu visuel, autres branches, revisite,
sauvegarde et rechargement. Aucun autre port n'est activé.

## T2.2.244 : le portail nord 297/0 demande 298

[T2.2.190](#t22190--quatre-coffres-exclus-comparés-sur-export)
identifie la source ; le banc
`Map297NorthPortalStopsAtTheFirstWarpOrObstacleFromTheExportedCenter`
monte uniquement `Inoa (destroyed)-297` avec les préfabriqués
et le contrôleur réels, sans bottes, seed de progression,
remappage ni déplacement de l'ancre. Les données et la trace
ci-dessous sont celles de 297, pas celles de 248/252/301.

**Avant le pad.** `world-index.json` résout 297 et 298 vers
deux fichiers distincts. Dans `map_297.json`, `Portals/0`
couvre uniquement `(30,26)` (`Flags=0x5001`) et vise
`298/(5,18,0)`. Haut vaut `0x1000`, avec un indice de prise
et d'arrivée de 1 et une direction `0x10`. La table
de résolution reste à `297 → 297`, `298 → 298`. L'ancre
`(732;424;160)` provient de la hauteur brute 10, pente
`0x04`, marche 0, propriété `0x80`, sans pile de mur
au centre. L'empreinte `[722;743) × [417;432) × [160;192)`
est à Z160, normale `+Z`, masque `0x10041`, marche de 3 px.
Le sol de portail reste plat sur la bande utile jusqu'à
`Y=416`. Au nord, `(30,25)` a hauteur brute 16, pente
`0x67`, propriété `0x10` et pile à l'offset 1200. En
`Y=415`, la sonde mesure Z242..256 sous l'empreinte, au-delà
de la marche possible. Les volumes des records 0, 1, 2 et
13 ne recouvrent pas la bande ; la sonde d'entités reste
libre jusqu'à la pose affleurante calculée à `Y=423`.

**Scripts et effets à l'ancre.** Au neutre, les cinq zones
globales B passent dans l'ordre `@84/@88/@92/@96/@132`.
Les trois premières suspendent sur `00`. `B @96` exécute
quatre `A2 @96/@104/@112/@120`, puis finit `@128`.
Les quatre effets du record 0 (animation 0) sont à
`(492;296;160)`, `(732;424;160)`, `(756;552;128)` et
`(132;728;48)`, chacun avec `+1` en Z fixe 16.16. `B @132`
saute à `FF @252` et `A @80` exécute `41`, puis `FF @83`.
Aux deux Haut, les cinq B ne tracent plus que leurs fins
`@85/@89/@93/@128/@252`. `C @288` attend toujours
`T0x8002` (clair) ; `C @304` suspend au premier Haut puis
appelle `@194` au deuxième. Le test de volume `AD` ne
prend pas le retour conditionnel `@203`, la routine passe
par `58 @204`, `5A @218` et `7D @221`. `31 @308` relance
`@304` sur `T0x808C` clair. Aucun F, warp scripté, verrou,
écriture de cellule, ni opcode inconnu ou dégradé.

| Échantillon, à 50 Hz | Pad et arrêt |
|---|---|
| 1 | Neutre, centre inchangé, direction `0x00`, animation 0. Contrôle `0x00`, sol AND/OR `0x8000`, aucun latch, menu ni warp. |
| 2 | Premier Haut : H2 `−0,8125` demandé et réalisé, position `(732;423,1875;160)`, direction `0x10`, animation 1. Pas de demande. |
| 3 | Deuxième Haut tenu : H2 `−1,625` demandé, `−0,1875` réalisé, tronqué uniquement par le rebord. H1 nul, aucun obstacle d'entité. À `(732;423;160)`, même direction et animation, le portail 0 arme la première demande. Arrêt, **2 Haut sur 8**. |

La demande en attente vise
`Maps\Inoa\Inoa (inner, destroyed)-298\Inoa (inner, destroyed)-298.world` :
`(132;296;0)`, animation `0x36`, direction `0x10`, effet de
transition 0. Fondu non stabilisé, aucun chargement demandé
au `GameManager`. Le héros reste sur le sol de 297 avec
contrôle `0x00`. Inventaire initial inchangé (compteurs
3, 35 et 51 à 1), flags globaux et temporaires nuls, mêmes
acteurs, volumes, portails et effets. L'état BGM est inchangé
et il n'y a pas de lecteur de son.

Le recensement de 297 donne **14 références** (1 A, 5 B, 4 C
et 4 F), sans diagnostic de compagnon ni de balayage.
Build et **399 tests ciblés réussis**, dont les permanents
249/6, 253/7, 302/9 et 372/8 et les cinq exclusions.
Le sélecteur reste inchangé à **51/56 références natives**.

**🧪 Hors preuve :** consommation de la demande, chargement
de 298, état et hauteur d'arrivée, boutique et coffre 298/9,
audio et recette en jeu. Aucun contournement ni activation.

## T2.2.245 : un seul neutre à l'arrivée nord reconstruite sur 298

`Map298ReconstructedNorthArrivalStopsAfterOneNeutralTick` rejoue
[le banc source 297/0](#t22244--le-portail-nord-2970-demande-298)
jusqu'à sa première demande, puis ouvre un **autre** `ArcRun` avec
ses seules coordonnées, animation et direction d'arrivée. Aucun
flag, objet, effet ni remappage n'est transféré ; le banc source
reste exécutable seul. La demande `(132;296;0)`, animation `0x36`,
direction `0x10`, n'est pas consommée par le `GameManager`.

**Avant le pad.** `map_298.json` place l'arrivée sur `(5,18)` :
hauteur brute 1, pente `0x04`, marche 0, propriété `0x80`, sans
pile de mur. Le portail retour `298/0`, flags `1`, vise
`297/(30,26,0)`. L'adoption relève Z à 16. L'empreinte
`[122;143) × [289;304) × [16;48)` ne touche aucun autre volume ;
toute sa surface porte à Z16, normale `+Z`, masque `0x10041`,
marche de 3 px, sans bottes. L'animation de la demande (`0x36`)
reste distincte de la cible Idle (`0`) dès l'adoption : le courant
est encore `~0x36`, la direction `~0x10` vers `0x10`. Le neutre
publie Idle et `0x10`, sans déplacer le héros ; il confirme
l'appui et les bits de sol AND/OR `0x8000`.

**Préconditions de la boutique.** Les B locaux est
`MapEvents/0 B:129 @112` et sud-ouest `/9 B:138 @1308`
sont hors zone. Les huit autres couvrent l'ancre :

| Racine | Dépendance bornée et limite |
|---|---|
| `/1..4 B:130..133 @196/320/448/576` | `37 01` suspend avant les `07` sur les records 3/4/5/6 dans `X=3..7, Y=41..43, Z=2`, puis `8D` compare leur Z à leur hauteur de terrain + 1 unité fixe. Les relais `T81F4/T8064`, verrous et choix de T2.2.190 sont donc hors tick. |
| `/5 B:134 @724` | Même attente avant `B2`, le test de l'article porté par identité d'entité, pas un compteur d'inventaire. La suite lit la zone et l'état du sol au sud, `T8190/T81F4`, `ForceAdjusted`, le Bas et les flags de progression `G00C9..G00E0` et `G0586/G0587`. Aucune de ces branches n'est jouée. |
| `/6 B:135 @1248`, `/8 B:137 @1300` | Les seuls flags lus au premier tick sont `G0587` et `G02C4`, tous deux clairs dans la source et à l'adoption : `30`, puis naissance de 8 ou 6 par `2D`, puis `FF`. |
| `/7 B:136 @1256` | `55` efface les bits de marche `0x04` et de propriété `0x80` de `(5,46)`, puis `00 @1261` suspend avant les tests du sud. Une notification cellule (`index 2397`) ; marche et propriété étaient déjà à zéro et y restent. Pas de mutation de portail. |

`A:132 @100` du record 0 pose son bit `0x8000`.
`A:131 @88` remet le slot sprite A à 0 (`41`), puis décale
de deux pixels vers l'ouest (`65`) les articles 3/4/5/8/6.
`A:133 @108` fixe l'animation 2 du coffre 9, sans prise F ni
rotation (direction sud `0x00`). Ces acteurs sont `Loaded`
au choix d'événement ; ils exécutent A et passent `Normal`
sans cocher C ce tick. `C:132 @1540` des articles teste
l'appui propre de l'acteur (`70`), avec une branche son et
rupture ou un relais vers C sprite 4 et effacement du C local.
`C:133/134 @1564/1588` des records 1/2 commencent par `00`,
avant leurs lectures `T8000/T8001` qui peuvent mener aux
dialogues et verrous. Aucun de ces C n'est exécuté.

Les compteurs 3, 35 et 51 valent chacun 1 dans la source, mais
**tous** les compteurs restent nuls dans l'arrivée distincte ;
l'initialisation Nouvelle partie n'y tourne pas. Masque sans
bottes, absence d'objet porté et flags zéro suffisent ici :
ni les B atteints ni les A locaux ne lisent ces trois
compteurs ; aucun A de repli ne résout un handler natif
(cinq appels sans handler). Rien n'est extrapolé à l'achat.

**Chronologie constatée : 32 instructions locales au tick 0.**
B, dans l'ordre : `37 @196/320/448/576/724` (avance 0) ;
`30/2D/FF @1248/1253/1255` (8) ;
`55/00 @1256/1261` ; `30/2D/FF @1300/1305/1307` (6).
A suit : `62/FF @100/104` (0) ; `41/65/FF @88/91/99`
(3, 4, 5 dans cet ordre) ; `1A/FF @108/110` (9) ;
`41/65/FF @88/91/99` (8 puis 6). Pas de C, F ou opcode
sauté. Les dix volumes initiaux (`0/1/2/3/4/5/7/9/10/11`)
restent actifs, avec le seul décalage X des articles indiqué.
Les volumes des deux naissances, après A, sont
`[192;213) × [625;640) × [32;48)` (8) et
`[336;357) × [689;704) × [32;48)` (6). Celui du coffre
reste `[168;191) × [113;128) × [16;31)`, loin de l'ancre.
Contrôle `0x00`, caméra sur le héros, aucun latch, menu,
dialogue ou warp ; flags de jeu, table, compteurs, portails
et BGM inchangés, aucun effet actif ni lecteur de son.

Build et **400 tests ciblés réussis**, dont les deux bancs
297/298, les permanents 249/6, 253/7, 302/9 et 372/8 et les
cinq exclusions. Le census 298 donne **28 références**
(7 A, 10 B, 7 C, 4 F), sans diagnostic de compagnon ni de
balayage ; les sept sites non prouvés du relevé statique
ne sont pas validés par ce tick. Aucune activation.

**🧪 Hors preuve :** consommation réelle de la transition,
deuxième tick et branches de boutique, approche et interaction
avec 298/9, audio audible, rendu, revisite et sauvegarde.

## T2.2.246 : première reprise des attentes sur 298

Le banc `Map298ReconstructedNorthArrivalStopsAtTheFirstWaitResumption`
réutilise le même rejeu que T2.2.245. Les deux bancs autonomes restent
à leur borne : première demande sur 297 et premier neutre sur 298.
Le nouveau banc exige les 32 premières instructions B/A, les
naissances 8 puis 6 et la seule notification cellule, sans changement
de bits, avant d'autoriser un neutre supplémentaire.

**Lectures avant la reprise.** Les cinq `37 01` mémorisent le
PC et le compteur 0 au neutre 1 (tick 0). Le neutre 2 monte
le compteur à 1 sans avancer ; le neutre 3 rend une avance
de 2. Les recherches `07` visent les records 3/4/5/6, aux
tuiles `(10,39,2)/(12,39,2)/(14,41,2)/(14,43,2)` :
aucun dans la boîte inclusive `X=3..7, Y=41..43, Z=2`.
Ils sont à Z32 sur un terrain Z32, mais les `8D @209/333/461/589`
et le verrou suivant ne sont jamais atteints. L'article 8
est à `(8,39,2)`, avec le même appui. Les lectures `70` des
cinq articles donnent 1. Aucun n'est sur une autre entité.

`B2` compare le record ciblé au groupe `0x8B` des entités hors
joueur avec un support d'entité. Ce groupe est **vide**, le héros
ne porte rien, et le `Result` de `B @724` est déjà nul pendant
l'attente. La DLL **saute** `B2` sans écrire `Result` : le zéro
mesuré correspond ici au résultat du test d'identité sur
groupe vide, mais ne valide ni le portage de `B2` ni le cas où
un article est porté. `T8000/T8001`, `T8190/T81F4` et les
autres flags restent clairs, et `(5,18,1)` est hors de la
porte sud `(5,46,1)`. Aucune de ces lectures n'utilise les
compteurs 3, 35 et 51 non hérités.

| Échantillon | Ordre et effets naturels |
|---|---|
| Neutre 2, **43 instructions locales** | B : cinq `37` immobiles, puis `FF @1255`, `30/3B/04/00 @1262/1267/1274/1261` (flag et zone sud faux), `FF @1307`. C : `00 @1564` (1) puis `00 @1588` (2). Pour 3, 4, 5, 8 puis 6, `62/70/03/41/40/FF @1540/1544/1545/1556/1559/1562` : pose des bits d'acteur `0x0380`, branche au sol, pose de C sprite 4 et effacement du C local. Ni la voie sonore `@1548/@1553` ni l'attente de contact `@1552` ne sont prises. |
| Neutre 3, **42 instructions locales**, arrêt | Pour chacun de `p=196/320/448/576`, `37 @p`, `07 @p+2` (faux), `04 @p+10`, retour et suspension `37 @p`. `B @724` reprend : cinq `B2` **sautés** à `@726/732/738/744/750`, chacun suivi d'un `03` non pris (le record 5 est testé deux fois). `06 @756` efface `T8190` déjà clair ; `3B @759` est faux, `03 @766` ne saute pas et `02 @769` réarme `37 @724`. Les fins et la boucle sud repassent comme au neutre 2. `31 @1565/@1589` lit les relais `T8000/T8001` clairs et revient aux `00 @1564/@1588` ; aucun dialogue ni choix. |

Pas de nouvel A ou F. À chacun des deux neutres, les records
10/11 exécutent C23 sans effet (pas de support d'entité) et le
livre 7 exécute C72 à l'état 0 (repos). Au neutre 3, les cinq
articles invoquent chacun C4 natif après leur relais, sans
effet : animation cible 0, aucun support d'entité. Les douze
acteurs, volumes et poses restent stables. Aucun changement de
cellule après la notification initiale, de flag de jeu,
d'inventaire, de portail, d'effet ou d'état BGM. Le héros reste
à `(132;296;16)`, Idle nord, contrôle `0x00`, caméra sur le héros,
sans latch, boîte ni demande de transition.

**Une route sondée, pas jouée.** Aux volumes du neutre 3, les
sondes balayent `(132;296) → (132;216) → (180;216) → (180;140)`
à Z16. Les 13 cellules sous l'empreinte sont `(5,14..18)`,
`(5..7,13)` et `(7,8..12)` : marche 0, pente `0x04`, normale
`+Z`, aucune pile de mur, masque `0x10041`, marche de 3 px.
Seul `(5,18)` porte le bit de portail et le retour 298/0, qui
exige Bas et l'orientation sud ; les cinq autres portails
sont hors empreinte. Seuls les huit B globaux couvrent les
centres sondés. Aucun volume n'intersecte l'empreinte, la
sonde d'obstacle reste libre et la dernière empreinte est à
5 px du coffre 9. C'est une borne spatiale à cet instant,
pas une preuve que les B/acteurs restent dans cet état sur un
trajet joué. Aucun pad directionnel ni contact n'est émis.

Build et **401 tests ciblés réussis**, incluant 297/298,
249/6, 253/7, 302/9, 372/8 et les cinq exclusions. Census :
14 références sur 297 et 28 sur 298, sans diagnostic de
compagnon ni de balayage. Sept sites de 298 restent non
prouvés au relevé statique. Aucune activation.

**🧪 Hors preuve :** vraie transition, trajet au pad, contact
et F du coffre, reprise ultérieure, autres branches de
boutique, `B2` non vide, rendu, audio et sauvegarde.

## T2.2.247 : trajet au pad jusqu'avant le coffre 298/9

`Map298ReconstructedNorthArrivalStopsShortOfTheChestOnTheProbedRoute`
préserve les trois bancs autonomes et exige leur préfixe jusqu'au
troisième neutre. Il joue seulement Haut, Droite, Haut sur la
polyligne de T2.2.246. Aucun objet, compteur ou flag n'est injecté.
Les positions ci-dessous sont celles du contrôleur réel, sans
recentrage. L'image compte les échantillons ; le tick de trace
vaut l'image moins un.

| Segment | Profil mesuré et arrêt |
|---|---|
| Haut, colonne 5 vers Y216 | Rampe `0,8125`, vitesse `1,625` px/tick. **49 Haut + 2 neutres** : le premier neutre parcourt encore `0,8125` px, le second immobilise. Pivot image **54**, `(132;216,375;16)`, forces brutes, cibles, ajustées et finales nulles. |
| Droite vers X180 | Rampe `1,21875`, vitesse `2,4375` px/tick. **20 Droite + 2 neutres** : d'abord `1,21875` px de dérive, puis arrêt. Pivot image **76**, `(180,75;216,375;16)`, forces nulles sur les deux axes. |
| Haut vers Y140 | Même profil nord. **48 Haut** pour atteindre la première pose alignée à moins de 5 px : image **124**, `(180,75;139,1875;16)`. La pose précédente laissait `5,8125` px ; la dernière laisse **`4,1875` px** : l'empreinte commence à `Y132,1875` face au bord sud du coffre à `Y128`. Direction `0x10`, animation de marche 1, force Y brute, cible et finale `−106496` en 16.16 (`−1,625` px/tick). Aucun neutre ni pas suivant. |

Les rampes et vitesses obtenues recalculent les bornes :
pour chaque pivot, 2 neutres bornent la dérive (un demi-pas
puis zéro) ; le nombre de pas tenus est l'arrondi du trajet
visé divisé par la vitesse. Au dernier segment, le nombre
est `1 + plafond((distance jusqu'à Y140 − rampe) / vitesse)`.
Soit **121 ticks de corridor, 124 images avec l'ancre**,
sous le plafond dur de 130.

**Bande réelle et portails.** Avant chaque segment, les
sondes balayent l'empreinte continue avec les pivots
fractionnaires effectivement obtenus. Le premier segment
couvre `(5,13..18)` ; à `Y216,375` le bord sud de l'empreinte
atteint `224,375`, d'où les rangées **13 et 14** sur les
colonnes 5 à 7 à l'est, au lieu de la seule rangée 13 du
relevé entier. Le dernier Haut couvre `(7,8..14)`.
Sol Z16, normale `+Z`, pente `0x04`, marche 0, aucune pile
de mur, masque `0x10041`, marche de 3 px. Les douze volumes
restent stables et hors bande, y compris le coffre ; aucun
écrêtage ni contact. Le seul portail couvert est 298/0, qui
exige Bas au sud. AND/OR passent de `0x8000/0x8000` à
`0/0x8000` à l'image 5 (`Y293,5625`), puis à `0/0`
à l'image 14 (`Y278,9375`) sans perte d'appui ni warp.

**Boucles et état.** Les huit B globaux couvrent tous les
centres sondés, jamais les B locaux est et sud-ouest.
Premier changement de phase au tick de trace 3 : cinq `37`
immobiles, puis `FF @1255`, la boucle sud
`30/3B/04/00 @1262/1267/1274/1261`, `FF @1307` et les C
`31/00 @1565/1564` puis `@1589/1588`. Le tick 4 reprend
dans l'ordre `@196/320/448/576/724` puis réarme les attentes
comme au troisième neutre. Les deux phases alternent sans
nouveau PC ni changement de branche jusqu'à l'arrêt :
**61 × 15 + 60 × 42 = 3 435 instructions locales** après
l'ancre. Les `07` restent faux, les `8D` ne sont pas atteints.
Les **300 `B2` sautés** restent dans la trace avec
`Result=0` et groupe porté vide ; aucune conclusion n'est
tirée pour un groupe non vide. Les articles restent en
C4, 10/11 en C23 au repos, le livre en C72 état 0 ; pas
de nouveau A ni F. `T8000/T8001` restent clairs. Acteurs,
contrôle `0x00`, caméra, inventaire nul, flags de jeu,
portails et BGM sont stables ; aucun dialogue, latch, effet,
ni nouvelle notification cellule après celle de `(5,46)`.

Build et **402 tests ciblés réussis**, incluant 297/298,
249/6, 253/7, 302/9, 372/8 et les cinq exclusions. Census
297/298 : 14/28 références sans diagnostic de compagnon ou
de balayage ; les sept sites statiques non prouvés de 298
restent distincts. Aucune activation.

**🧪 Hors preuve :** chargement réel, approche jusqu'au contact et
interaction avec 298/9, autres routes, achat, rendu, audio,
revisite et sauvegarde.

## T2.2.248 : contact et recul du coffre legacy 298/9

Cinquième banc autonome :
`Inoa298NorthArrivalQualificationTests.Map298ReconstructedNorthArrivalClosesTheLegacyChestMenuAndStopsAtFirstLatchRelease`.
Les quatre bornes précédentes restent indépendantes. L'arrivée
reste reconstruite dans un autre `ArcRun` à partir de la demande
mesurée de 297/0 ; ni transfert ni compensation des compteurs
3, 35, 51. Le trajet rejoue la pose de l'image 124 à l'identique.

**Derniers Haut.** À `X180,75`, la bande du mouvement demandé
couvre `(7,7..9)` : appui Z16, masque `0x10041`, AND/OR à `0/0`,
aucun portail et seul le volume de 298/9 sur le balayage. Après
deux pas de `−1,625` px, les images 125 et 126 sont à
`Y137,5625` et `Y135,9375`. Le troisième pas est écrêté à
`−0,9375` : contact exclusif à l'image 127, pose
`(180,75;135;16)`, faces jointives à Y128, une collision et
aucune pénétration. La force Y reste `−106496` en 16.16 ;
contrôle `0x00`, aucun F ni latch à cette image. Haut est relâché.

**Un seul front Carré.** Tick de trace 127, image 128 :
les B suspendent les cinq `37 01`, puis suivent les B sud
et les deux C `31/00`, puis seulement le F. Entité 9,
sprite 227, `Contents=0`, octet F `0x88` (case 8) :
`0D 02 00 @1652` ouvre `Shared_S002` en mode menu (`0x00`),
`FF @1655` termine. Aucun autre F. Le signal de contact est
consommé, le latch porte le coffre, son numéro de série, les
deux poses et la direction nord du héros. Le coffre reste au
sud `0x00`, animation 2 ; le programme F ne contient aucune
rotation, et `A @108` ne fait que sélectionner l'animation 2.
Le décalage X mesuré est de `0,75` px, mais la direction
quantifiée vers le héros reste `0x00` : cette observation ne
distingue pas à elle seule une rotation.

**Fermeture bornée à 50 Hz.** Une seule page, sans choix,
38 jetons, 37 glyphes, aucun saut de ligne. Budget par
métadonnées : `18 + (38+1)×4 + (0+1)×18 = 192` ticks de
glissement entrant, frappe et marge de défilement, puis
ouverture, deux ticks de front/relâchement et 18 de glissement
sortant, soit au plus 213 ticks. Premier glyphe image 147,
page prête 295, front Carré 296, glissement sortant 297,
fermée 315. La scène reste à la pose de contact sans force
à la fermeture. Le contrôle menu est `0x08` et le masque de
fermeture vaut 3 ; aucun tick B/C pendant l'ouverture du menu
après sa prise, reprise B puis C au tick de trace 314 sur
l'image de fermeture. Le latch est encore présent à l'image 315.

**Premier Bas uniquement.** Depuis les forces nulles, la rampe
mesurée et la bande libre `(7,8)` bornent le recul à un tick :
image 316, `(180,75;135,8125;16)`, face sud, séparation
`0,8125` px, forces Y brute/cible/finale `53248/106496/53248`
en 16.16. Appui conservé, collision et latch absents, contrôle
`0x00`. La phase B suspendue avec ses C se poursuit ; pas de
nouveau F ni de tick suivant.

Le parcours complet sur 298 trace 3 725 instructions locales
dont 320 `B2` sautés avec `Result=0` et groupe `0x8B` vide.
Les `07` restent faux, `8D` non exécuté ; les prédicats sud et
`T8000/T8001` ne changent pas. Les douze volumes, les relais C4,
C23 et C72 au repos et l'unique notification cellule `(5,46)`
sans changement de bits restent vérifiés. Inventaire, flags
permanents et temporaires, table des cartes, flags de portails,
caméra suivie, slots d'effets et état BGM restent stables.
Aucune demande de transition ni de chargement en destination.

Build et **403 tests ciblés réussis**, incluant 297/298,
les permanents 249/6, 253/7, 302/9, 372/8 et les exclusions
10/116, 242/4, 298/9, 331/116, 358/12. Census 297/298 :
14/28 références sans diagnostic, 0/7 sites statiques non
prouvés. Le coffre 298/9 reste exclu du port natif.

**🧪 Hors preuve :** recette en jeu, chargement réel, rendu,
audio, activation/différentiel natif, autre route, achat,
nouvelle ouverture, revisite et sauvegarde.

## T2.2.249 : différentiel natif/legacy du coffre 298/9

Deux builds à partir de `df837498` rejouent la même arrivée
reconstruite, de l'ancrage **0** au premier recul **316**.
Le second ajoute seulement `(298, 9, 136) => (0x02,
ImmediateMenuMode, FaceHero: false)` au sélecteur F existant :
carte 298, `Entities/9`, octet F `0x88`, racine `@1652`,
opérande partagé `0x02`, mode 0, `Shared_S002`. Le banc ne
pilote pas le dispatch ; l'attente native ne fait que changer
la garde de trace.

Au **tick de trace 127** (image **128**), les onze B et
quatre C précèdent `0D 02 00 @1652` (`Implemented`, taille 3)
puis `FF @1655` (`End`, taille 0). Le build legacy n'émet
que ces deux F, contigus aux indices **3666–3667** (base zéro) ;
le natif n'en émet aucun. Les deux builds prennent le même
latch sur 298/9, ouvrent une seule fois `Shared_S002`, ferment
à l'image 315 et libèrent le latch au premier Bas à 316.
La direction courante et cible du coffre restent `0x00`.
La preuve de non-rotation repose sur les opcodes legacy et
`FaceHero: false` : le décalage de `0,75` px quantifie encore
la direction vers le héros à `0x00`, donc ne fournit pas
de preuve dynamique hors axe.

La paire est vérifiée des deux côtés avant de retirer ces
deux seuls enregistrements legacy. Les **317 états** et
**3 723 instructions ordonnées** (19 A, 3 160 B, 544 C)
concordent ensuite **octet pour octet** : **9 164 264 octets**,
SHA-256
`1E706FA0B8ED1C51A93D01D5A2C6ED458808EAC72A2005E615C1741C47F15F37`.
La comparaison garde les tailles, opérandes et états
d'interprétation, dont les **320 `B2` `UnknownSkipped`** des
PC `@726/@732/@738/@744/@750` avec `Result=0` et groupe
`0x8B` vide, et les relais C4/C23/C72. Elle garde la
notification unique `(5,46)` sans changement de bits, les
acteurs et volumes, forces et appuis, suivi caméra, verrous,
latch, flags, inventaire, portails, effets et état BGM.
Les textes et lignes rendues ne sont capturés que par leur
empreinte.

**Reproduction historique (`cc6e0c6a`).** Sur l'export autorisé, exécuter
`FullyQualifiedName~Map298NorthChest9DispatchCapture` après
chaque build, en donnant à `ALUNDRA_MAP298_CHEST9_CAPTURE`
un fichier temporaire neuf et à
`ALUNDRA_MAP298_CHEST9_EXPECT_NATIVE` la valeur `0` puis `1`.
Les captures UTF-8 ont les 317 états en tête, puis la trace
brute, un enregistrement par ligne. Vérifier la paire et son
absence, comparer les captures sans afficher leur contenu,
puis retirer le tuple, effacer les deux fichiers et
reconstruire. Les préfixes des SHA-256 des DLL chargées
sont `1BB43501` en legacy et `C15EA0EE` en natif ; la DLL
restaurée retrouve le SHA-256 complet du premier build.

Sans capture sur la DLL restaurée, l'attente native
forcée donne **403 réussites et un seul échec attendu** :
le banc de capture retrouve `@1652/@1655` au tick 127.
Sans forçage, build réussi et **404 tests ciblés réussis**,
dont les cinq bancs préexistants, les permanents 249/6,
253/7, 302/9, 372/8 et les exclusions 10/116, 242/4, 298/9,
331/116, 358/12. Census 297/298 : 14/28 références, 0/7
sites statiques non prouvés et aucun diagnostic.

**🧪 Hors preuve :** vrai chargement, audio, rendu, recette
en jeu et revisite. Pas de capture conservée, de commutateur
de dispatch ni d'activation permanente : 298/9 reste legacy.

## T2.2.250 : seul le F du coffre 298/9 devient natif

Seul `298/Entities/9/F:136 @1652 → Shared_S002` rejoint le
sélecteur F (`0x02`, mode 0, `FaceHero: false`).
`ExportedEntryMap298ChestSharedMenuMatchesLegacy` garde le
tuple exact. Le [recensement agrégé T2.2.56](#t2256--seul-le-f-du-panneau-de-la-carte-4-devient-natif)
confirme **483 cartes indexées et lisibles**, sans diagnostic
de compagnon ni de balayage, et **52/56 références natives**.
Les quatre exclusions exactes restent `10/116/F:150`,
`242/4/F:131`, `331/116/F:150` et `358/12/F:131`.
Sur 297/298 : 14/28 références et 0/7 sites statiques non prouvés.

`Map298NorthChest9NativeMatchesLegacyThroughTheRetreat` remplace
la capture temporaire et ses variables par un différentiel en
mémoire dans un seul build. Il rejoue l'arrivée reconstruite
et le même pad avec le dispatch par défaut, puis avec
`ArcRun.ConfigureImmediateDialogueDispatch(native: false)`
avant le premier tick. Aucun nouveau crochet ni fichier de
capture. Les cinq bancs autonomes restent, dont la prise legacy.

Au **tick de trace 127**, seuls `0D 02 00 @1652` (taille 3)
et `FF @1655` (taille 0) sont propres au legacy, dans cet
ordre et contigus après les B et C. Le natif n'émet aucune
instruction F. Après retrait de cette seule paire, les
**317 états** (0–316) et **3 723 instructions ordonnées**
concordent octet pour octet. La comparaison conserve les
**320 `B2` sautés** (`Result=0`, groupe porté vide), les
relais C4/C23/C72 et la seule notification cellule `(5,46)`
sans changement des bits.

Les deux dispatchs concordent au contact exclusif (image 127),
au Carré et à la prise du latch (image 128, `MenuOpen=0x08`),
à la fermeture (315) et au premier Bas qui libère le latch
(316, séparation `0,8125` px). Aucune rotation n'est demandée
par les opcodes legacy ni par le tuple natif. Le décalage
de `0,75` px quantifie toujours la direction vers le héros à
`0x00`, égale à celle du coffre : aucune preuve dynamique de
non-rotation hors axe. Aucun tick suivant ni autre trajet.

Build réussi et **404 tests ciblés réussis**, incluant 297/298,
les permanents 249/6, 253/7, 302/9, 372/8 et les quatre exclusions.

**🧪 Hors preuve :** vrai chargement, recette en jeu, audio,
visuel, achats, groupe porté non vide, autres branches,
revisite et sauvegarde.

## T2.2.251 : provenances d'arrivée sur 242

L'index de mondes et le compagnon désignent `Inoa (inner)-242`,
`MapId=MapIndex=242`. Le premier monde d'`AlundraGame.json`
est la carte 389 : charger 242 dans `ArcRun` n'établit pas
une provenance. Relevé en lecture seule : **483 cartes**,
**3 316 records de portail**, **8 968 parcours de racines
locales déclarées** d'après `--census` et `EventProgramWalk`
(66 références omises : 30 entrées absentes, 29 sans
bytecode, 6 globales non résolues et 1 hors blob).
Le contrôle supplémentaire des
**7 464 entrées non nulles des tables locales A–F** retrouve
331 sites `0x53` par carte/PC (329 via les racines déclarées),
dont les deux mêmes vers 242. Ce parcours statique suit les
deux issues des branches, pas les états ni les owners dynamiques.

### Entrées extérieures résolues

Les portails résolvent `DestMapId` dans la table ID → index,
initialement identité et conservée avec la partie. Les `0x53`
consomment au contraire un **index littéral**. Aucun des 66
sites `0x38` distincts décodés ne nomme 242 comme ID ou comme
index cible. `0x00A2 → 241` remappe **162 vers 241**, ni
la cible du portail 241/0 ni celle des `0x53`. Aucun des 38
sites `0x52` relevés (portail sous le héros) n'est en 241
ou 242. Une table issue d'une sauvegarde ou une branche non
résolue n'est pas couverte.

| Source | Demande brute et accès à B:129 sur 242 | État établi par lecture, pas par exécution |
|---|---|---|
| `241/Portals/0` | `(5,18,0)` → `(132,296,0)`, **hors B**. La cellule d'arrivée a un sol brut Z16, `walkability=0`, propriété `0x80`. | Portail monocellule `(30,26)`, sol brut Z160, pente `0x04`, `walkability=0`, propriété `0x80`, aucune pile de mur ; `(30,27)` est au même niveau et `(30,25)` remonte à Z256 avec mur. `Flags=0x5001` : Haut tenu et direction d'animation Haut, contrôle nul, coins qualifiés et warp autorisé. Demande direction `0x10`, animation `0x36`, effet 0 si l'ID 242 résout l'index 242. Pas d'écriture de `G0x0120/0121` par la prise. |
| `95/MapEvents/1/B:130 @120 → @302` | `53 F2 00 27 09 02 00 00` → `(39,9,2)`, `(948,152,32)`, **dans B**. Sol brut Z32, pente `0x04`, `walkability=0`, propriété `0x70`, pile de mur présente. | Zone sud `(0,42)..(30,59)`, `G0x0372` doit être clair à `@128` (sinon branche `@316` sans ce warp). La branche pose `G0x0371 @217`, attend le prédicat de coffre `9F 03 @255`, reverrouille `@260` et attend la fermeture `@271`. Elle pose `G0x0372 @275`, efface `G0x00D6 @278`, pose `G0x00D7 @281` et remappe `162 → 241 @284`. Le nom exporté « Unused Nightmare » ne suffit pas à exclure 95 : deux `0x53` de 94 (`@215/@225`) la nomment, sans preuve de leur déclenchement. |
| `198/MapEvents/1/B:130 @80 → @304` | `53 F2 00 27 08 03 00 00` → `(39,8,3)`, `(948,136,48)`, **dans B**. Sol brut Z48, pente `0x04`, `walkability=0x01`, propriété `0x10`, sans pile de mur. | Source `(22,26)`, séquence d'appui `0x70`, puis choix en chaîne. Au nœud `M198_S115 @286`, le marqueur 999 pose le temporaire attendu `T0x83E7` (`@291/@294`). `0x44 @297` donne le résultat du choix ; `0x51 @298` demande la fermeture, `0x39 @299` l'attend, `@300` rend le contrôle. Le saut `@301` contourne le warp si le résultat est vrai. Cette branche ne remappe pas 162 et ne pose pas les persistants de 95. |

Les deux `0x53` encodent effet et SFX 0, reprennent l'animation
et la direction du héros et exigent que le warp soit autorisé.
Ni le Z brut, ni les flags source, ni la présence géométrique
dans la zone ne prouvent une position stabilisée ou un premier
tick B ; le passage B exige aussi l'absence de blocage global.
Les persistants et remappages sont conservés à l'entrée d'une
carte, mais les temporaires sont vidés : `T0x83E7` n'est pas
une provenance de `T0x83E8`.

Quatre autres records nomment l'ID 242 **depuis 242**. Ce sont
des trous (`walkability & 0x04`), sans touche requise si les
coins et le portail sont reconnus et le warp autorisé. L'arrivée
conserve le décalage de rangée du rectangle, avec Z brut 0.

| Portail interne | Rectangle source | Destination avec table identité | B:129 |
|---|---|---|---|
| 2 (`0xA007`, Gauche à l'arrivée) | `(10,21)..(10,22)` | `(36,22..23,0)` → `(876,360..376,0)` | dedans |
| 3 (`0xF007`, Droite) | `(39,22)..(39,23)` | `(11,21..22,0)` → `(276,344..360,0)` | dehors |
| 4 (`0xF007`, Droite) | `(14,50)..(14,51)` | `(40,50..51,0)` → `(972,808..824,0)` | dehors |
| 5 (`0xA007`, Gauche) | `(37,50)..(37,51)` | `(13,50..51,0)` → `(324,808..824,0)` | dehors |

Ils supposent déjà une visite de 242, dont les flags ne sont
pas caractérisés. Les sorties 242/0 et 242/1 visent 241 ;
sur 241, le portail en `(31,34)` vise **258**, pas 242.

### Producteur, coffre et limite de décision

`B:129 @24` couvre `(24,7)..(43,30)` et attend
`G0x0120` **clair**, indépendamment de `G0x00D6/00D7`.
`@27/@32/@35` applique le remappage 162 et l'état
`G0x00D6` clair / `G0x00D7` posé, puis `@38/@39` verrouille
et impose `(912,152,32)`. `@54` produit `T0x83E8` pour le
relais global B:130 `@132`; `@62` crée Septimus (record 2)
à `(864,392,32)`. `@86` efface le signal ; `@98/@101`
ouvrent puis attendent le message local. Les marches
`@104/@110/@116` précèdent la destruction `@121`,
les écritures `G0x0120 @123` / `G0x0121 @126` et la
restitution `@129`. Ces deux écrivains G sont les seuls
retrouvés dans les racines locales parcourues, pas une
preuve que ces flags sont clairs dans une partie donnée.

Le coffre 4 est chargeable sur toute la carte, à
`(180,120,16)` (cellule `(7,7)`, hors B), sans naissance
ni A/C local : `F:131 @172 = 0D 09 00 FF` ouvre
`Shared_S009` en mode 0 sans lire ces flags ni tourner.
L'entrée ouest ne déclenche pas la scène par sa seule pose,
mais n'établit pas un trajet jusqu'au coffre : par exemple
`(5,11)` en ligne droite au nord est plus haut, bloquant et
avec pile de mur ; les cellules `(6..8,18)` sont bloquantes
à l'est de la case d'arrivée. Depuis l'est, même un B
passant sur un premier tick avec `G0x0120` clair place le héros sous verrou,
pas en accès libre à 4. Aucune collision, transition
d'appui ou branche de terrain n'a été jouée.

Le [banc autonome T2.2.44](#t2244--naissances-voisines-en-220-et-242-sans-activation)
reste inchangé : l'arrivée de fixture est `(180,150,16)` ;
le test replace le héros au sud du coffre pour contact et
Carré, puis à `(864,192,32)` pour enclencher B. Il appelle
`NotifyPresenterClosed` pour le coffre et le message sous
verrou. La trace atteint `B+86 = @110`, pas la fin de la
marche ni la libération. La revisite est reconstruite et le
témoin `G0x0120` posé est injecté : ni l'un ni l'autre
n'établit la provenance de ce flag ou la fermeture au pad.

**Aucun jalon retenu.** L'accès 241/0 a une géométrie
identifiée mais pas d'ancrage naturel attesté sur 241 avec
contrôle, appuis et état de partie vérifiés. Les sources 95
et 198 exigent des séquences et fermetures non rejouées ;
aucune pose source ne justifie encore un budget de pad
sans repositionnement ni injection. Aucun essai au pad,
port, suivi d'owner dynamique ou nouveau rejeu, notamment
sur 358. Vrai chargement, fermeture au pad, sortie sous
verrou, contact depuis une arrivée, autres branches,
revisite et sauvegarde restent **🧪**.

Le census 242 confirme cinq racines, le site statique déjà
recensé `@62`, et zéro diagnostic de compagnon ou de
balayage. Sélecteur et gardes inchangés : **52/56 natifs**,
permanents conservés, exclusions `10/116`, `242/4`,
`331/116` et `358/12`.

## Reproduire sans publier le rapport brut

Dans PowerShell, depuis le dépôt, désigner l’export autorisé. Les
rapports JSON sont affectés à des variables, pas affichés ni écrits
dans l’export. Lancer le contrôle 389 avant le relevé complet :

```powershell
$export = 'D:\development\repo\alundra-casaengine-project-converter\alundra-project'
$tool = '.\tools\AlundraEventTranslator'
dotnet build .\alundra-casaengine-project-converter.slnx --nologo -v:q
if ($LASTEXITCODE) { throw 'Compilation du recensement échouée' }

$raw = dotnet run --no-build --project $tool -- --census $export 389
if ($LASTEXITCODE) { throw 'Recensement 389 échoué' }
$intro = ($raw | Out-String | ConvertFrom-Json).Maps[0]
$matrix = foreach ($line in Get-Content .\docs\ship-intro-389.md -Encoding UTF8) {
    if ($line -match '^\| (MapEvents|Entities) \| (\d+) \|') {
        $cols = $line.Split('|').Trim()
        foreach ($i in 3..6) {
            if ($cols[$i] -match '^\d+$') {
                "$($cols[1])/$($cols[2])/$(@('A','B','C','F')[$i - 3])/$($cols[$i])"
            }
        }
    }
}
$observed = $intro.References | ForEach-Object {
    "$($_.Layer)/$($_.Record)/$($_.Entry.Slot)/$($_.Entry.Byte)"
}
$delta = @(Compare-Object ($matrix | Sort-Object) ($observed | Sort-Object))
if ($delta.Count -or $observed.Count -ne 44) { throw 'Écart dans la matrice 389' }

$raw = dotnet run --no-build --project $tool -- --census $export
if ($LASTEXITCODE) { throw 'Recensement du corpus échoué' }
$maps = ($raw | Out-String | ConvertFrom-Json).Maps
$index = Get-Content (Join-Path $export 'Maps\world-index.json') -Raw | ConvertFrom-Json
$indexed = @($index.PSObject.Properties | ForEach-Object { $_.Name })
$references = @($maps | ForEach-Object { $_.References })
$sites = @($maps | ForEach-Object { $_.UnprovenSites })
[pscustomobject]@{
    Indexed = $indexed.Count
    Readable = $maps.Count
    MissingOrRejected = $indexed.Count - $maps.Count
    Companions = @($maps | Where-Object { !$_.CompanionDiagnostic }).Count
    NoReferences = @($maps | Where-Object { $_.References.Count -eq 0 }).Count
    References = $references.Count
    Sites = $sites.Count
}
$references | Group-Object { $_.Entry.Slot }, { $_.Entry.Table }, { $_.Entry.Body } |
    Select-Object Name, Count
$references | Group-Object { $_.Entry.Slot }, { $_.Entry.Translation } | Select-Object Name, Count
$maps | ForEach-Object { $_.References.Entry | Group-Object Slot, Byte | ForEach-Object { $_.Group[0] } } |
    Group-Object Slot, Translation | Select-Object Name, Count
$sites | Group-Object Kind, Opcode | Select-Object Name, Count
$maps | ForEach-Object { $_.UnprovenSites | Group-Object Pc | ForEach-Object { $_.Group[0] } } |
    Group-Object Kind | Select-Object Name, Count

$raw = dotnet run --no-build --project $tool -- --census $export 168
if ($LASTEXITCODE) { throw 'Recensement 168 échoué' }
($raw | Out-String | ConvertFrom-Json).Maps[0].References |
    Select-Object Layer, Record, @{n='Slot';e={$_.Entry.Slot}}, @{n='Byte';e={$_.Entry.Byte}},
        @{n='Offset';e={$_.Entry.Offset}}, @{n='Translation';e={$_.Entry.Translation}}
```

Pour retrouver le décompte des correspondances graphiques de T2.2.32,
réutiliser `$maps` et `$index` du recensement complet :

```powershell
$matches = foreach ($map in $maps) {
    $entries = $map.References | Where-Object {
        $_.Layer -eq 'Entities' -and $_.Entry.Slot -eq 'F' -and
        $_.Entry.Table -eq 'Local' -and $null -ne $_.Entry.Offset
    }
    if (!$entries) { continue }
    $world = Join-Path $export $index.([string]$map.Map)
    $stem = [IO.Path]::GetFileNameWithoutExtension($world)
    $doc = Get-Content -LiteralPath (Join-Path (Split-Path $world) "events\$stem.events.json") -Raw |
        ConvertFrom-Json
    foreach ($ref in $entries) {
        $pc = $ref.Entry.Offset
        if ($pc + 4 -lt $doc.Codes.Count -and $doc.Codes[$pc] -eq 0x27 -and
            $doc.Codes[$pc + 1] -eq 0x0D -and $doc.Codes[$pc + 2] -ge 0x80 -and
            $doc.Codes[$pc + 3] -eq 1 -and $doc.Codes[$pc + 4] -eq 0xFF) {
            $map.Map
        }
    }
}
[pscustomobject]@{
    Tuples = $matches.Count
    Maps = ($matches | Sort-Object -Unique).Count
}
```

Pour confirmer le refus T2.1 de C à l’animation et la génération du corps
F entier, utiliser un brouillon hors de l’export, à relire localement puis
à effacer sans le publier :

```powershell
$index = Get-Content (Join-Path $export 'Maps\world-index.json') -Raw | ConvertFrom-Json
$world = Join-Path $export $index.'168'
$stem = [IO.Path]::GetFileNameWithoutExtension($world)
$companion = Join-Path (Split-Path $world) "events\$stem.events.json"
$draft = Join-Path ([IO.Path]::GetTempPath()) "$([guid]::NewGuid()).cs"
try {
    $refusal = dotnet run --no-build --project $tool -- $companion C 131 $draft 2>&1
    if ($LASTEXITCODE -ne 1 -or (Test-Path -LiteralPath $draft) -or ($refusal | Out-String) -notmatch '(?i)0x59') {
        throw "Refus attendu de C:131 à la sélection d’animation"
    }
    dotnet run --no-build --project $tool -- $companion F 131 $draft
    if ($LASTEXITCODE) { throw 'Traduction F:131 échouée' }
    # Relire le brouillon local avant sa suppression.
} finally {
    if (Test-Path -LiteralPath $draft) { Remove-Item -LiteralPath $draft }
}
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --no-build --filter '(FullyQualifiedName~TemporaryInteractionSignalTests|FullyQualifiedName~CloseGatedDialogueTests|FullyQualifiedName~Map168InteractionTests|FullyQualifiedName~ShipIntroTests|FullyQualifiedName~ShipSailorInteractionTests|FullyQualifiedName~Sailor12PilotTests|FullyQualifiedName~EventTranslatorTests|FullyQualifiedName~DialogueOpcodeDispatchTests|FullyQualifiedName~DialogueSpeakerOpcodeTests)&FullyQualifiedName!~Corpus_The31Sites&FullyQualifiedName!~Choice_0x44_First'
```

Pour inclure la suite du runner utilisée en T2.2.21, ajouter
`|FullyQualifiedName~EventProgramRunnerTests` dans le groupe de suites,
puis `&FullyQualifiedName!~RealHatchDoorProgram&FullyQualifiedName!~ChangeMap_0x53_DecodesMapIdTileEffectAndSfx_ExactValues`
au filtre. Ces trois cas supplémentaires exigent eux aussi un export
sous `alundra-project\Maps` au-dessus des binaires de test.

Pour T2.2.20, appliquer la même commande de traduction F aux douze
entrées du tableau, en résolvant le compagnon de chaque carte dans
`Maps\world-index.json` et avec un fichier temporaire neuf par entrée.
Relire l’unique écriture du bit et le retour, sans afficher le brouillon,
puis supprimer le fichier temporaire.

Pour contrôler les propriétaires T2.2.16–T2.2.19, relancer `--census` avec
les ID du tableau comme avec `168` ci-dessus. Comparer les références C/F
puis suivre séparément chaque corps avec les tailles d’instructions du
dépôt, jusqu’à la fin de F et au saut arrière de C. Vérifier les deux
points de reprise, le flag et le nœud à partir du catalogue et de la
source Yarn, sans afficher les données source.

Pour T2.2.25, relancer `--census` avec `135`, puis avec `176` ; comparer
ces références aux producteurs et aux bornes des records B dans la
`.tileMap`, puis aux entrées du compagnon et aux nœuds source et compilés.
Pour T2.2.27, répéter indépendamment avec `10` et `331`. Vérifier ensuite
les quatre tuples temporisés avec `187` et `188` et la traduction F
dans un brouillon éphémère comme ci-dessus.

Les trois cas exclus des suites dialogue requièrent un export réel à un
emplacement recherché par le harnais ; ils n’ont pas été exécutés avec
cette précondition.

La CLI échoue sans rapport partiel si une carte est rejetée. Pour un
autre export, en cas d’échec global, relancer par ID indexé et compter
séparément les fichiers absents et les autres rejets d’après leurs
diagnostics. Ne pas convertir cet échec global en « zéro carte lisible ».
