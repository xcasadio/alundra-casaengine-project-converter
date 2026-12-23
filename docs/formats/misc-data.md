# Données diverses (`balance.json`, `wind-sprites.json`, `hero_effects.json`)

Trois petits formats compagnons qui ne justifiaient pas chacun leur propre page.

## `Data/balance.json`

Code : [`Writers/UiWriter.cs`](../../alundra-casaengine-project-converter/Writers/UiWriter.cs)
(`ConvertBalance`) et lecteur [`BalanceTables.cs`](../../Alundra/Combat/BalanceTables.cs).

**Ce que c'est** : la table d'équilibrage du jeu, avec 512 entrées indexées par sprite.
Une entrée peut être nulle ou pointer vers une chaîne de niveaux partagée avec d'autres entrées.

**Où c'est écrit** : `Data/balance.json`.

**Pourquoi ici et pas comme asset CasaEngine** : le runtime Alundra lit ce compagnon, qui reprend
la structure de `BALANCE.BIN.json` sans le chemin absolu `FileName` de l'extracteur.

**Schéma** :

| Champ | Type | Signification |
|---|---|---|
| `EntriesBySpriteIndex` | tableau | 512 entrées, chacune un enregistrement ou `null` |
| `BalanceLevel`, `MaxHp` | int | Niveau d'équilibrage et points de vie |
| `DamageResponses` | int[11] | Réponses aux attributs d'attaque |
| `AttackCount`, `Attacks` | int, tableau | Nombre d'attaques et leurs attributs et puissances |
| `FileOffset`, `RecordSize` | int | Position et taille dans le `.BIN`, utilisées pour identifier l'enregistrement physiquement suivant |
| `NextLevel` | objet ou `null` | Enregistrement suivant dans la chaîne de niveaux, distinct du lien physique |

**Extrait réel**, entrée `338 = 0x100 + 82` pour l'orc de la page carte (pas l'entrée globale `82`) :

```json
{
  "BalanceLevel": 255,
  "RecordSize": 17,
  "MaxHp": 9,
  "DamageResponses": [16, 16, 16, 64, 16, 16, 16, 16, 16, 16, 16],
  "AttackCount": 1,
  "Attacks": [{ "AttackType": 1, "UsesEquipmentPower": false, "AttackAttribute": 1, "Power": 3 }],
  "FileOffset": 7614,
  "NextLevel": null
}
```

Le seuil `D` est `0` sur les cartes 18 et 19 de l'export de référence. Pour rejouer l'oracle orc/herbes,
renseigner `ALUNDRA_TYPED_DATA_REFERENCE` avec la racine d'un export puis lancer
`dotnet test Alundra.Tests --filter FullyQualifiedName~TypedDataOracleTests -p:EnableMGCBItems=false -p:AutoRestoreMGCBTool=false`.
L'oracle lit ses fichiers depuis une copie temporaire privée, sans fenêtre ni lecture audio. Sans cette
variable, seul le cas synthétique est exécuté.

---

## `UI/wind-sprites.json`

Code : [`Writers/UiWriter.cs`](../../alundra-casaengine-project-converter/Writers/UiWriter.cs)
(`ConvertWindSprites`, Phase 7).

**Ce que c'est** : la table source des 277 découpes de `ui/wind.json` (cadres de fenêtre, pièces de
HUD, icônes) enrichie de l'asset id du `.sprite` que chaque découpe a produit.

**Où c'est écrit** : `UI/wind-sprites.json`.

**Pourquoi ici et pas seulement dans les `.sprite`** : `SpriteData` n'a pas d'emplacement pour
`PaletteIndex` (pas de sac de propriétés personnalisées, et le PNG extrait est déjà résolu en RGBA),
donc la table source complète est préservée à côté des sprites, indexée par le même index que le
jeu utilise pour adresser une découpe d'UI.

**Schéma** :

| Champ | Type | Signification | Champ source |
|---|---|---|---|
| `index` | int | Position dans `ui/wind.json` (l'identité que le jeu utilise) | position dans le tableau |
| `name` | string | Nom du `.sprite` produit (`wind_NNN`) | dérivé de `index` |
| `asset_id` | guid | Id catalogue du `.sprite` | dérivé |
| `u0`, `v0` | int | Coordonnées de la page de texture PSX du coin haut-gauche de la découpe | `U0`, `V0` |
| `width`, `height` | int | Dimensions de la découpe | `Width`, `Height` |
| `palette_index` | int | CLUT utilisée par le jeu pour dessiner cette découpe | `PaletteIndex` |

**Extrait réel** :

```json
{
  "index": 0,
  "name": "wind_000",
  "asset_id": "459cbd12-3411-4cdf-be4b-d82f65afaf3f",
  "u0": 0,
  "v0": 40,
  "width": 8,
  "height": 16,
  "palette_index": 5
}
```

---

## `Sprites/hero/hero_effects.json`

Code : [`Writers/SpriteWriter.cs`](../../alundra-casaengine-project-converter/Writers/SpriteWriter.cs)
(`PreserveHeroEffects`, Phase 3).

**Ce que c'est** : les `SpriteEffectRecords` du héros (`data/map_alundra.json`,
`SpriteInfo.SpriteEffectRecords`) — les 29 tables d'effets partagées par toutes les cartes. Le champ `Spritesheet` d'une image se décode ainsi : page de texture bits 0 à 2
(0 à 6), semi-transparence bit 3, mode de mélange PS1 (ABR) bits 4 et 5 ; il ne sort donc pas de la plage 0–7 pour la page. Ces tables sont
désormais exportées en clair et en entier par E19.g G1 (voir [`effects.md`](effects.md), `Data/effects/effects-global.json`).

**Où c'est écrit** : `Sprites/hero/hero_effects.json`, recopie brute de la valeur JSON source
(`effectsElement.GetRawText()` — aucun renommage, aucune restructuration).

**Pourquoi ici et pas converti en sprites/animations** : en V1 ces enregistrements ne sont pas
convertis en `.sprite`/`.anim2d` comme le reste des banques (voir le "known gap" correspondant dans
le [`README.md`](../../README.md) racine) ; ils sont préservés bruts pour qu'une passe future puisse
les traiter une fois leur source graphique comprise.

**Schéma** : identique à la structure source `SpriteEffectRecords`, non retraitée — se référer au
JSON de `data/map_alundra.json` pour le détail des champs (`BinOffset`, `SpriteInfoMemoryAddress`,
`AnimationOffsets[]`, …).

**Extrait réel** :

```json
{
  "BinOffset": 4508,
  "SpriteInfoMemoryAddress": 1394172,
  "AnimationOffsets": [12, 16, 20, 24, 28, 32, 0, 0, 0, 0]
}
```
