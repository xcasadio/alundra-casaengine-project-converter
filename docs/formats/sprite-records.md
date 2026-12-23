# Fiches de sprite (`Data/sprite-records.json`)

Code : [`Writers/SpriteWriter.cs`](../../alundra-casaengine-project-converter/Writers/SpriteWriter.cs)
(`WriteSpriteRecords`, Phase 3), lu par la DLL dans
[`SpriteRecordCatalog.cs`](../../Alundra/Entities/SpriteRecordCatalog.cs). Décisions :
[ADR-0005](../decisions/0005-inventory-portrait-data-path.md)
(portrait de l'inventaire) et [ADR-0039](../decisions/0039-the-dialogue-portraits-are-exported-and-linked-from-sprite-records.md)
(portraits de dialogue), plan [E19.f4a](../plan-e19-opcodes.md) ; [ADR-0061](../decisions/0061-the-break-effect-byte-is-exported-in-every-sprite-record.md)
(octet de l'effet de bris), plan [E14.a1a](../plan-e14-ia-native.md) ; [ADR-0062](../decisions/0062-the-sprite-table-key-of-each-prefab-and-the-valid-indices-of-each-map-are-exported.md)
(clé de table `BankKey` et indices valides par carte), plan [E20.e0x](../plan-e20-heros.md), D-E20-33.

**Ce que c'est** : une fiche par préfab d'entité (395), qui garde les champs de l'en-tête d'un enregistrement de sprite
(`SpriteRecord.Header`) que le convertisseur n'interprète pas, pour que la DLL termine l'apparition d'une entité comme le fait
`EntityManager.InitializeEntity` : composer les drapeaux de l'entité, résoudre les emplacements de programme, dimensionner le volume
de corps.

**Les indices valides de chaque carte** sont dans un second fichier, [`map-sprite-indices.md`](map-sprite-indices.md).

**Où c'est écrit** : `Data/sprite-records.json`, un objet dont les clés sont les identifiants de préfab (ceux que portent les
enregistrements `PrefabAssetId` des cartes).

**Pourquoi ici et pas comme asset CasaEngine** : aucun type du moteur ne sait charger ces champs ; le fichier n'est pas catalogué.

## Schéma d'une fiche

| Champ | Type | Signification |
|---|---|---|
| `BankKey` | string | **Premier membre de chaque fiche, toujours écrit.** La table de sprites d'où vient le préfab : `"alundra_N"` pour la table globale (151 fiches), `"N"` pour celle d'une carte (244 fiches), sans zéros, `N` valant `Header.Sector5Id`. C'est exactement la clé dont le préfab est dérivé (`entity:{BankKey}/{dossier}`) ; les 395 clés sont distinctes. Page globale et page des cartes sont deux espaces : 146 nombres existent sur les deux. Ajouté par E20.e0x ([ADR-0062](../decisions/0062-the-sprite-table-key-of-each-prefab-and-the-valid-indices-of-each-map-are-exported.md)) ; la DLL l'ignore jusqu'à E20.e0a. Une fiche sans clé est une erreur du rapport |
| `MoreFlags`, `CanPickup`, `FlagsPortraitShadowType` | int | Les trois octets d'en-tête que le jeu empaquette dans les drapeaux de l'entité (bits 0-7, 8-15, 16-23). Le bit `0x80` de `FlagsPortraitShadowType` (bit `0x800000` des drapeaux) dit que l'entité a un portrait de dialogue |
| `ProgramLoad`, `ProgramTick`, `ProgramTouch`, `ProgramDeactivate`, `ProgramInteract` | int | Indices d'emplacements de script |
| `OffsetX`, `OffsetY`, `OffsetZ`, `SizeX`, `SizeY`, `SizeZ` | int | Volume de corps : coin minimal relatif aux pieds, puis étendues en X, Y, Z |
| `BreakEffect` | int | Octet d'en-tête `+0x1E` : l'identifiant de l'effet que `DestroyEntity` (`0x8003A59C`) crée quand son appelant passe `fx == -1` (0 = aucun effet). **Toujours écrit**, 0 compris (395 fiches ; 111 non nulles). Entre `SizeZ` et `Contents`. Ajouté par E14.a1a ([ADR-0061](../decisions/0061-the-break-effect-byte-is-exported-in-every-sprite-record.md)) ; la DLL l'ignore jusqu'à E14.a1b |
| `Contents` | int | Lu par `GameEngine.InitializeContents` |
| `IdsvAnimDirs[]` | tableau | Une entrée par (animation, direction) convertie : `Anim`, `Direction`, `Frames[]` (valeur de tri en profondeur de chaque image affichée), `End` (`Loop`, `Hold` ou `Chain`), et `ChainTo` seulement quand `End` vaut `Chain` |
| `AnimSets[]` | tableau | Un en-tête par jeu d'animations : `Anim`, `Speed`, `Acceleration`, `IsZForceApplied`, `Sfx`, `Flags`, `Unknown` |
| `DialoguePortrait` | objet, facultatif | `{ SpriteAssetId, Width, Height }` : le `.sprite` du portrait de dialogue du locuteur et sa taille vraie en pixels (48 × 56, ou 48 × 72 pour les banques 122 et 162). **Omis** quand le bit `0x80` est éteint (370 fiches sur 395) ; présent exactement sur les 25 autres. Dernier champ de la fiche |

## `DialoguePortrait`

Le portrait vient du champ `DialoguePortrait` de l'enregistrement canonique de la banque (la première carte qui la porte), un quad de
la feuille de cette carte. Le convertisseur en fait un `.sprite` sous `UI/Portraits/sprite_<signature>.sprite` (même dossier, même
nom et même identifiant déterministe que le portrait de l'inventaire : `SpriteAssetId(feuille, signature)`), catalogué, et enregistre
son identifiant et sa taille ici. La banque 15 (Bonaire) a son portrait déjà exporté comme sprite d'animation : sa fiche pointe vers
cet identifiant et aucun second fichier n'est écrit. Les 25 identifiants sont ceux de
[`portraits_table.tsv`](../plan-e19-f4-annexe/portraits_table.tsv). Compteur du rapport : `Sprites.DialoguePortrait` (25). Un bit
`0x80` posé sans champ est un avertissement du convertisseur (aucun sur l'extraction actuelle), pas une erreur. La DLL lit le champ en
tolérant son absence (`SpriteRecordHeader.DialoguePortrait`, `DialoguePortraitRef`).

**Extrait réel** (banque 3, Yustel ; les tableaux `IdsvAnimDirs` et `AnimSets` sont abrégés) :

```json
{
  "24147828-80a5-59d9-b3b1-af4dfe9c3361": {
    "BankKey": "3",
    "MoreFlags": 128,
    "CanPickup": 161,
    "FlagsPortraitShadowType": 131,
    "ProgramLoad": 0,
    "ProgramTick": 0,
    "ProgramTouch": 0,
    "ProgramDeactivate": 0,
    "ProgramInteract": 0,
    "OffsetX": -10,
    "OffsetY": -7,
    "OffsetZ": 0,
    "SizeX": 20,
    "SizeY": 14,
    "SizeZ": 32,
    "BreakEffect": 0,
    "Contents": 0,
    "IdsvAnimDirs": [ { "Anim": 0, "Direction": 0, "Frames": [3, 3, 3, 3], "End": "Loop" } ],
    "AnimSets": [ { "Anim": 0, "Speed": 0, "Acceleration": 0, "IsZForceApplied": 0, "Sfx": 0, "Flags": 0, "Unknown": 0 } ],
    "DialoguePortrait": {
      "SpriteAssetId": "d2849bcc-5849-5e9b-b501-ace16721ed6a",
      "Width": 48,
      "Height": 56
    }
  }
}
```

## Inspecteur CLI autonome

L'outil .NET 9 ne charge ni CasaEngine ni la DLL du jeu. Utiliser de préférence
une **copie privée** de l'export, puis sélectionner un préfab par `BankKey` ou GUID.
Les commandes `list` et `inspect` n'écrivent rien.

```powershell
$export = 'D:\chemin\vers\copie-alundra-project'
$outil = '.\tools\AlundraPrefabInspector'
dotnet run --project $outil -- list $export
dotnet run --project $outil -- inspect $export alundra_30 2 18,19
# Reprendre les deux valeurs affichées par inspect :
$sha = '<Companion SHA256>'
$authorSha = 'missing' # ou le SHA256 affiché pour Overrides
dotnet run --project $outil -- edit $export alundra_30 2 18,19 --expect $sha --expect-overrides $authorSha --box '-13,-8,0,25,16,16' --sfx 52 --save
dotnet run --project $outil -- inspect $export alundra_30 2 18,19
```

Le résultat affiche la boîte logique, la fixture/capsule natives en lecture seule,
les clips directionnels et leurs fins logiques, et les tonalités résolues
pour les groupes des cartes fournies. `edit` exige `--save`, les deux empreintes et
au moins un réglage (`--box` ou `--sfx`). Il sauvegarde la
[source d'auteur](prefab-overrides.md) ; `inspect` affiche ses valeurs même si le compagnon
n'a pas encore été régénéré. Ajouter `--apply-companion` pour matérialiser aussi la source dans
`Data/sprite-records.json` sans reformater les données. Un no-op n'écrit rien.
Le bit d'extension de `Acceleration` est conservé.

Pour retoucher la boîte, ses dimensions doivent être positives et représentables en 16.16.
L'animation doit avoir des liens directionnels non ambigus. Chaque carte
fournie doit avoir un groupe référencé par le manifeste et le cue proposé doit s'y résoudre
(ou valoir zéro après application du bit d'extension). Ces cartes ne sont que
des **contextes de validation** : la modification reste commune à tous les
placements du préfab. L'outil ne recherche pas les autres cartes concernées,
ne lit pas les WAV et ne prévisualise ni image ni son. Les empreintes protègent
contre les copies déjà périmées, sans verrou multi-processus. Les deux chaînes
réappliquent les retouches au réexport ou refusent le compagnon en cas de conflit.

## Preuve locale d'édition et de relecture

Avec les sous-modules aux pins du dépôt, pointer `ALUNDRA_PREFAB_REFERENCE` vers
un export existant contenant le coffre et l'orc des cartes 18 et 19, puis lancer :

```powershell
$env:ALUNDRA_PREFAB_REFERENCE = 'D:\chemin\vers\alundra-project'
dotnet test .\Alundra.Tests\Alundra.Tests.csproj -c Release --filter 'FullyQualifiedName~SpriteRecordRoundtripTests'
```

Compiler dans un checkout distinct si son dossier `alundra-project` contient
l'export de référence : le build d'Alundra y déploie sa DLL, contrairement au CLI.
Le cas réel utilise les commandes du CLI sur une copie privée. Il vérifie
que seul le fichier d'auteur change par défaut, puis matérialise les retouches et
compare cette sortie à une republication depuis le compagnon de référence.
Il relit les fiches et recrée les quatre instances à partir des mêmes cartes.
Il vérifie les GUID, la fixture, la capsule et la résolution des tonalités
sans lancer ni rendu ni audio. Les cas synthétiques couvrent le no-op
octet pour octet, les champs intacts (dont le bit d'extension de `Acceleration`),
les données invalides ou ambiguës et le refus d'écraser un fichier modifié
depuis son ouverture. Sans la variable, seul le cas sur export est ignoré.
