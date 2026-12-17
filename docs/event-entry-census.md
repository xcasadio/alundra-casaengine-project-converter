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

## Lot T2.2.14 : carte 168, record 2, F:131 seul

Le calque `Entities` déclare seulement deux références sur cette carte,
toutes deux sur le record 2 : C:131 à l’offset 64 et F:131 à l’offset
92. Les deux entrées pointent dans le blob, le bit de chargement du
record est posé, et aucun site de réaffectation ou de naissance ni
diagnostic de décodage n’est remonté sur cette carte.

T2.1 a généré le corps F:131 entier : il pose le flag temporaire d’index 2
et termine dans le même appel, sans attente ni écriture du contrôle joueur.
Le port relu emploie l’aide commune des flags, après le préambule F qui remet
à zéro les forces horizontales du héros et préserve les cibles d’animation
et de direction de C. La garde vérifie la carte, le record, le slot et
l’octet local complet (`131`, pas l’octet global `3`).

C:131 reste interprété : T2.1 le refuse dès la sélection d’animation. Il
attend le **même flag**, puis poursuit ses effets de direction, de dialogue
et de contrôle. L’effacement du flag suit l’instruction de dialogue : si
la boîte est déjà occupée, C reprend sur cette instruction sans revenir
à l’attente du flag. C reboucle ensuite à son entrée. Le compagnon
`.events.json` reste requis au chargement et pour C ; aucune des six
cartes aux références non résolues n’est modifiée.

La [fixture synthétique](../Alundra.Tests/Arcs/Map168InteractionTests.cs)
compare natif et legacy sur la sélection F (une fois par signal), le refus
sur un acteur bloqué, le maintien de la continuation C pendant F et une
seconde interaction pendant le dialogue occupé. Elle vérifie la reprise,
le réarmement de l’attente, la préservation des flags voisins et persistants,
la remise à zéro des temporaires à la revisite, et le repli des autres
cartes, records, slots et octets. Le dialogue est simulé : cela ne prouve pas
le spawn réel, l’affichage Yarn ni la restitution effective du contrôle.

**Recette en jeu non exécutée (🧪).** Sur une entrée autorisée dans la
carte 168, confirmer le spawn du record 2, l’absence de dialogue sans
interaction, puis le déclenchement au contact et le retour du contrôle.
Recommencer après fermeture, puis après sortie et retour sur la carte :
aucune demande antérieure ne doit déclencher le dialogue. Le bit de
chargement recensé ne suffit pas à prouver les préconditions de cette recette.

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

Pour confirmer que T2.1 produit le corps F entier, utiliser un brouillon
hors de l’export, à relire localement puis à effacer sans le publier :

```powershell
$index = Get-Content (Join-Path $export 'Maps\world-index.json') -Raw | ConvertFrom-Json
$world = Join-Path $export $index.'168'
$stem = [IO.Path]::GetFileNameWithoutExtension($world)
$companion = Join-Path (Split-Path $world) "events\$stem.events.json"
$draft = Join-Path ([IO.Path]::GetTempPath()) "$([guid]::NewGuid()).cs"
try {
    dotnet run --no-build --project $tool -- $companion F 131 $draft
    if ($LASTEXITCODE) { throw 'Traduction F:131 échouée' }
    # Relire le brouillon local avant sa suppression.
} finally {
    if (Test-Path -LiteralPath $draft) { Remove-Item -LiteralPath $draft }
}
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --no-build --filter 'FullyQualifiedName~Map168InteractionTests|FullyQualifiedName~ShipIntroTests|FullyQualifiedName~ShipSailorInteractionTests|FullyQualifiedName~Sailor12PilotTests|FullyQualifiedName~EventTranslatorTests'
```

La CLI échoue sans rapport partiel si une carte est rejetée. Pour un
autre export, en cas d’échec global, relancer par ID indexé et compter
séparément les fichiers absents et les autres rejets d’après leurs
diagnostics. Ne pas convertir cet échec global en « zéro carte lisible ».
