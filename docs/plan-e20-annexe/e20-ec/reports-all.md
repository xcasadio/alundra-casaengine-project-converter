===== review:g1d-r1
READY

===== dryrun:dustid
Je n'ai pas pu écrire `report.md`. Le harnais a refusé l'écriture, car un sous-agent doit rendre ses résultats en texte, et je n'ai pas contourné ce refus. Le rapport est donc ci-dessous. Les scripts, listes et sorties sont sous `S/`, le dossier de travail : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/eC-dry/`.

# E20.eC : préparation en lecture seule et répétition à blanc du renommage de l'octet 0xA de l'en-tête de carte (`C` -> `DustEffectId`)

Date : 2026-10-27. Décisions de l'auteur appliquées : D-E20-89 (4) et D-E20-90 (1), `docs/plan-e20-heros.md` §0.1, lignes 363-380. Précédent suivi : E20.eR (§1.27a, ADR-0079, annexe `docs/plan-e20-annexe/e20-er/`).

Étiquettes : **[FAIT]** lu dans le code, un document ou un fichier ; **[MESURÉ]** produit par une commande de cette session ; **[INFÉRENCE]** déduit, à confirmer.

## Conclusion

1. La répétition à blanc réussit comme celle d'E20.eR. L'extraction complète du HEAD de l'analyseur avec le renommage, comparée à `data-extracted/`, donne **483 écarts, tous `data/tiled/map_N.tmj` (N = 0..482, une fois chacun)**.
   - Chaque nouveau fichier redevient octet pour octet l'ancien quand `"name": "DustEffectId"` est remis en `"name": "C"` (483 sur 483).
   - La valeur est **7 sur les 483 cartes**, avant et après.
   - Le delta est de +11 octets par fichier, +5 313 au total.
   - Il n'y a aucun « Only in ». Aucun des 4 053 autres fichiers de l'arbre (4 536 au total) ne change.
2. L'export prédit : **966 fichiers** changent dans `alundra-project/` (483 `.tmj` et 483 `.tileMap`), +11 octets chacun, +10 626 au total, plus `report.json`. Rien n'est ajouté ni retiré. Les 966 fichiers actuels sont identiques (taille et SHA-1) à l'état « après » prédit puis vérifié d'E20.eR. Le projet n'a pas dérivé.
3. **Aucun lecteur** de la propriété `C` ni de l'octet 0xA n'existe dans la DLL, ses tests, le convertisseur ni le moteur. Seuls des commentaires et docs sont à suivre. Aucun test existant ne pose ni ne lit la propriété `C` de carte : le renommage ne casse aucun test existant.
4. Rien n'a été écrit dans le dépôt, le sous-module, le remaster ni `data-extracted/`. Je n'ai lancé aucun export ni aucune suite de tests. Tout est sous `S/`, dont `extract-new/` (4,0 Go, 4 536 fichiers), laissé en place pour un rejeu.
5. Particularité par rapport à E20.eR : l'analyseur est **déjà à `d687972`** (le commit d'E20.eR), en avance d'un commit sur `origin/master` (non poussé). Le sous-module est sur `chantier/e20er-tilecuteffectid`. La tranche devra créer sa propre branche depuis `master` (= `d687972`).

---

## 1. Analyseur : état, site exact, doc

- [MESURÉ] Parent : branche `chantier/theme2-attaques-objets`, HEAD `6db0e7101e7c3f6f23d22008e5ee33c76f569e70`. `git ls-tree HEAD` : `alundra-datas-analyser` -> `d6879724ea9f178addd2c1b2c1543e0fbed0c34a`, `CasaEngineMonogame` -> `92d8e847f2e0abd7a7fe0b077eb7d554beef2b51`.
- [MESURÉ] Sous-module `alundra-datas-analyser` :
  - HEAD = `d6879724ea9f178addd2c1b2c1543e0fbed0c34a` (= pointeur du parent), branche courante `chantier/e20er-tilecuteffectid`.
  - `master` = `d687972` (`[origin/master: ahead 1]`). `origin/master` = `fc1687295c199d9a5b99db5f201b6e571390a644` (`fc16872`, 2026-10-08).
  - `git merge-base --is-ancestor d687972 master` : oui (avance rapide, `master` est `d687972`). Pour `origin/master` : **non**. `git branch --contains d687972` : `chantier/e20er-tilecuteffectid` et `master`. E20.eR est donc **fusionné dans le `master` local, pas poussé**.
  - `git log origin/master..master` : seulement `d687972`. `git log master..origin/master` : vide.
  - `git show --stat d687972` : 2 fichiers, 1 ligne chacun, `AlundraTools/AlundraDataExtractor/TiledMapExporter.cs` et `AlundraTools/docs/datas-bin-structure.md`.
  - Dans le parent, le dernier commit qui bouge le pointeur est `4adf9393` (2026-10-22, « chore(analyser): export the map header byte 9 as TileCutEffectId (E20.eR) »).
- [MESURÉ] Copie de travail de l'analyseur (non touchée) : ` M MGUI` (enregistré `d3e0cd12...`, copie de travail `3db3c769f5f6be3e6a746291a41245a996c13506`) et `?? AlundraTools/log.txt`. `git diff --stat` sur les deux fichiers de la tranche est vide (aucune modification locale). `core.autocrlf=true` (gitconfig système) : index en LF, copie de travail en CRLF.
- [MESURÉ] **Site exact de l'exporteur** (`git show HEAD:AlundraTools/AlundraDataExtractor/TiledMapExporter.cs`, lignes 274-281) :
  ```
  274  TiledProperty.Int("SlideEffectId", gameMap.Info.SlideEffectId),
  275  TiledProperty.Int("TileCutEffectId", gameMap.Info.BalanceLevel),     <- E20.eR
  276  TiledProperty.Int("C", gameMap.Info.C),                              <- LA LIGNE À CHANGER
  277  TiledProperty.Int("D", gameMap.Info.D),
  278  TiledProperty.Int("E", gameMap.Info.E),
  279  TiledProperty.Int("F", gameMap.Info.F),
  280  TiledProperty.Int("_10", gameMap.Info._10),
  281  TiledProperty.Int("_11", gameMap.Info._11)
  ```
  - Un seul endroit écrit la propriété `C`.
  - Blob `e4cfa8f805ca119959c1dc8f8bf438a44d207bd8` : 38 909 octets, LF, sans BOM, 1 occurrence de `TiledProperty.Int("C", gameMap.Info.C)`.
  - Copie de travail : 39 981 octets, CRLF (1 072 lignes), 1 occurrence.
- [FAIT] Le champ de la décompilation, à ne pas toucher : `AlundraTools/AlundraEngine/DatasBin/GameMapInfo.cs:15` `public readonly byte C; //a`, lu à `:42` `C = br.ReadByte();//c`.
  - Position : 4 (MapId) + 2 + 2 + 1 + 1 = octet 10 = 0xA.
  - Le JSON natif `data/map_N.json` porte `"C": 7` (`Info.C`, ex. `data-extracted/data/map_0.json:27`) et **ne change pas**.
- [FAIT] La décompilation lit `Info.C` à cinq endroits, toujours comme identifiant d'effet passé à `CreateEffectEntity` :
  - `PlayerManager.cs:3588` et `:3680` (`effectId = Info.C`) ;
  - `PlayerManager.cs:3823-3829` (atterrissage : `if (Info.C != 0)`, 3 effets) ;
  - `EntityManager.cs:747` ;
  - `Scripts/FunctionTypeC.cs:818`.
  - Cela appuie le nom `DustEffectId`. Le plan (§1.27c, ligne 11205) précise que le binaire a cinq autres lecteurs : la passe `0x80038E84` et quatre gestionnaires natifs.
- [MESURÉ] **Doc de format** `AlundraTools/docs/datas-bin-structure.md` : blob `42ba23e3b0866ac902c15680caec7542bb622d1a`, 9 109 octets, LF, **ISO-8859-1**, 6 octets `0xD7` sur 5 lignes (57, 85, 87, 95, 120). La copie de travail fait 9 273 octets, CRLF, 164 lignes.
  - Ligne 78 : ``| 9 | `byte` | `BalanceLevel` | Balance/anim deletion parameter (exported as the Tiled map property `TileCutEffectId`) |`` (E20.eR).
  - **Ligne 79** : ``| 10 | `byte` | `C` | Unknown / reserved |``. C'est la ligne à compléter.
  - Je l'ai éditée dans la répétition à blanc par remplacement d'octets (Python binaire, `S/edit_doc.py`, sortie `S/doc_blob_edit_output.txt`). Seule la ligne 79 change et les 6 octets `0xD7` sont préservés.
  - Variante `replace` (+48 octets) : ``Dust effect id (exported as the Tiled map property `DustEffectId`)``. Blob prédit `5582795382c3860bd7e1532ae3ef33ac65714eda`, copie de travail 9 321 octets.
  - Variante `append` (+52 octets) : ``Unknown / reserved (exported as the Tiled map property `DustEffectId`)``. Blob prédit `0c01341bc67a8d6df552f4111ef4247543963da2`, copie de travail 9 325 octets.
- [MESURÉ] Blob prédit de l'exporteur après la tranche : `a64c9ac1d1db37992b30cd39521909b0b6c7c112` (38 920 octets en LF, +11). La copie du scratchpad après `sed -i` a exactement ce blob (`git hash-object`).
- [FAIT] Autres mentions du nom `C` côté analyseur, à ne pas modifier :
  - `docs/alundra-tiled-map-exporter-agent-plan.md:11, 49, 227` (plan d'agent historique, E20.eR ne les a pas touchées) ;
  - `AlundraGameRuntimeMcpServer/RuntimeInspectionTools.cs:14` (chemin de réflexion `Info._11`, noms de champs).
  - `scripts/validate-tiled-export.ps1:100` n'exige pas la propriété.

## 2. Lecteurs de la propriété « C » et de l'octet 0xA

Motif exact (octets mesurés) :
- `.tmj`, CRLF : `      "name": "C",\r\n      "type": "int",\r\n      "value": 7\r\n    },`
- `.tileMap`, CRLF : `    "TileCutEffectId": "2",\r\n    "C": "7",\r\n    "D": "0",`
- L'ordre d'insertion est conservé, comme pour `TileCutEffectId`.

**Données** (`rg --no-ignore`, car `alundra-project/` est ignoré par git) :
- [MESURÉ] `data-extracted/` : `rg -c -F '"name": "C"' -g '*.tmj'` donne 483 fichiers à 1 occurrence chacun, aucun autre type de fichier. Les lignes `"C":` (clé) sont dans 483 fichiers, tous `data/map_N.json` (`Info.C`, inchangés).
- [MESURÉ] `alundra-project/` : 483 `.tmj` (`"name": "C"`) et 483 `.tileMap` (ligne `"C": "n"`), **aucun autre fichier**. La forme échappée `\"C\"` n'apparaît dans aucun fichier.
- [MESURÉ] `DustEffectId` : 0 occurrence dans `alundra-project/`, `data-extracted/` et `Alundra Remake/remaster-data-extracted`.
- [MESURÉ] Valeur de `C` : **7 sur les 483 cartes** (`S/verify_output.txt`).

**DLL** (`D:/.../Alundra/`) :
- [MESURÉ] `rg '"C"'` donne 0 résultat, et aucune constante d'une autre forme ne désigne la propriété.
- Les lecteurs de propriétés de carte existants sont `Gravity` et `ZViscosity` (`Entities/Spawning/EntitySpawnFactory.cs:890-892`), `D` (`Combat/BalanceTables.cs:27`, `:178`), `TileCutEffectId` (`Cells/TileEffect.cs:36`, `:52`), `AlundraCells` et les superpositions (`Physics/CellsCollisionField.cs:125`, `Maps/WorldProxy.cs:1250`, `:1263`).
- **Aucun lecteur de `C`.**

**Moteur** (`CasaEngineMonogame`, hors tests) :
- [MESURÉ] `TiledMapImporter.CopyCustomProperties` (`CasaEngine.EditorServices/Tiled/TiledMapImporter.cs:640-646`) recopie toutes les propriétés de carte par leur clé. Aucune propriété de carte n'est nommée dans l'importeur.
- Les autres `"C"` du moteur sont des tests d'interface sans rapport.

**Convertisseur** (`alundra-casaengine-project-converter/`) :
- [MESURÉ] Aucun code ne nomme la propriété.
- Seuls `Writers/PlayerSetupWriter.cs:139` (`BuildDigitalBinding("UseItem", "C", "B")`, une touche de manette) et `Text/YarnTextEmitter.cs:275` (`case 'C'`) contiennent « C », sans rapport.
- `Writers/CellMetadataWriter.cs:11-14` est un commentaire : « Map-level fields (Gravity, ZViscosity, SlideEffectId, TileCutEffectId) are already carried over... ». C n'y figure pas.

**Tests** :
- [MESURÉ] Aucun test ne pose ni ne lit la propriété `C` de carte (`rg` sur `Alundra.Tests/` et `alundra-casaengine-project-converter.Tests/`).
- Les `"C"` trouvés sont sans rapport : `EffectWriterTests.cs:243` (tableau d'image d'effet), `NativeEffectTests.cs` (modes), `OracleHost.cs:19`, `YarnTextEmitterTests`, `ReferenceTextDecoder*`, `StoryChain*`.
- Aucun test ne fait de liste exhaustive des propriétés de carte.

**Docs vivantes** [FAIT] :
- `docs/formats/cells-companion.md:73-74` : « Les champs de niveau map (`Gravity`, `ZViscosity`, `SlideEffectId`, `TileCutEffectId`) sont déjà portés... ». `DustEffectId` pourrait y être ajouté, comme E20.eR l'a fait pour `TileCutEffectId` (voir Q3).
- `docs/plan-e20-heros.md` : §0.1 D-E20-89/90, ligne 746 (enveloppe E20.e2 « après E20.eC »), §1.27c lignes 11167, 11205, 11262-11266. « E20.eC faite » est un prérequis d'E20.e2, dont la T0 exige `DustEffectId` dans les `.tileMap` exportés.
- Docs historiques, à ne pas modifier (D-R-6) : `docs/demarrage-nouvelle-partie.md:67`, `docs/plan-conversion-agent-ia.md:194`, `docs/rapport-analyse-conversion-alundra-casaengine.md:50`. Elles listent encore `BalanceLevel`, pas `C`.
- [MESURÉ] Annexes d'oracles figées : 78 fichiers de `docs/` contiennent `MAPHDR + 0xA` ou `inf['C']`.
- [INFÉRENCE] Ils lisent tous le JSON natif `Info` (non renommé). Je l'ai vérifié sur `plan-e20-annexe/e20-c1/oracle/tools/c1world.py:58` (`self.info = d['Info']`) et `plan-e14-annexe/e14a/oracle/tools/h2.py:79` (`inf = d['Info']`). Je n'ai pas ouvert les 76 autres.

## 3. `data-extracted/` égal au remaster

- [MESURÉ] `diff -rq "D:/development/repo/Alundra Remake/remaster-data-extracted" data-extracted` : **sortie vide, code 0**, 7 s (`S/diff-remaster-vs-dataextracted.txt`, 0 octet).
  - 4 536 fichiers de chaque côté.
  - Les deux dossiers datent de 2026-10-22 20:55:17 (miroir E20.eR).
  - `data-extracted` est une vraie copie : inodes différents, pas de jonction.
- [FAIT] Piège du 2026-09-19 (mémoire « Toujours relancer l'export complet ») : le remaster ré-extrait ce jour-là avait le **texte non décodé**, et la copie `data-extracted/` était la bonne. Un miroir dans le mauvais sens aurait détruit les textes.
  - Ici l'égalité des deux arbres est mesurée, donc le sens ne fait pas question.
  - La preuve de la tranche porte sur la **nouvelle** extraction contre `data-extracted/` : exactement les 483 `.tmj` attendus, chacun égal à l'ancien une fois le nom remis.
  - À refaire en T0 de la vraie tranche : vérifier le sens avant tout miroir.
- [FAIT] Dix sauvegardes d'extractions précédentes existent dans `Alundra Remake/` : `data-extracted.bak-{e19g0, e19g0b, er, lb, x2}` et `remaster-data-extracted.bak-{2026-10-03, e19g0b, er, lb, x2}`. Seul `remaster-data-extracted` a été mesuré (4,0 Go).

## 4. Répétition à blanc (commande et sorties)

Commande : `bash S/dry_run.sh`. Le script est copié et adapté de `docs/plan-e20-annexe/e20-er/dry_run.sh`, avec `S` absolu en barres obliques. Journal : `S/dry-run.log`. Console de l'extracteur : `S/extract-stdout.log`.

```
[11:32:03] step 1: git archive HEAD (d687972)
[11:32:04] archived: AlundraTools / Directory.Build.props
[11:32:04] step 2: rename in the scratch copy
276: TiledProperty.Int("C", gameMap.Info.C),
276: TiledProperty.Int("DustEffectId", gameMap.Info.C),
  diff vs HEAD blob (fins de ligne normalisées) : 1 ligne (276c276)
  doc : bytes 9273 -> 9321 (+48), 0xD7 : 6 -> 6, lignes 164 -> 164, lignes changées : [79]
[11:32:05] step 3: build Release (in the copy)
[11:32:07] build exit: 0     (2 s ; 1 220 lignes "warning" = 610 avertissements affichés deux fois, 0 erreur)
[11:32:08] step 4: extract (cwd = S/run avec EntityNames.csv copié du HEAD)
[11:33:32] extract exit: 0 after 84 s
[11:33:32] files: 4536
[11:33:32] step 5: diff -rq against data-extracted
[11:33:53] diff lines: 483
```

Écarts avec le script d'E20.eR :
- (a) La règle `sed` vise `TiledProperty.Int("C", gameMap.Info.C)`.
- (b) Le dossier courant est `S/run/`, avec `EntityNames.csv` copié (comme la vraie T3 d'E20.eR), et non le dossier de la copie. `log.txt` s'écrit donc dans `S/run/`.
- (c) L'édition de la doc se fait octet par octet avec `edit_doc.py` (E20.eR ne la répétait pas).
- (d) `dotnet --version` = `10.0.402`, cible `net9.0-windows`, construit sans erreur.

Sorties de `python -I verify_extraction_diff.py diff-new-vs-dataextracted.txt S/extract-new D:/.../data-extracted` (`S/verify_output.txt`) :
```
diff lines: 483
tmj lines: 483 distinct: 483 min/max: 0 482
missing from 0..482: []
other lines: 0
maps whose only difference is the renamed property: 483 of 483
total size delta bytes: 5313 per-file deltas: {11: 483}
values of DustEffectId over 483 maps (new): {b'7': 483}
values of C over 483 maps (old): {b'7': 483}
```

- [MESURÉ] Il y a 0 ligne « Only in » et 0 ligne qui ne soit pas `Files ...map_N.tmj and ... differ`.
- [MESURÉ] La console de l'extraction est identique à `docs/plan-e20-annexe/e20-er/extract_stdout_dry_run.log` (CR retirés), sauf la ligne 2 (chemin de sortie). On y lit `Extracted BGM: rendered=45 silent=1 failed=0 (of 46)`, `pitch guard hits: sequencer=18 sfx=0 exporter=0` et `BGM 44: rendered SILENT (123 frames, peak 0/0) - not exported`.
- [MESURÉ] `expected_extract_changes.txt` (483 lignes `M data/tiled/map_N.tmj`, triées, LF) a pour SHA-1 `1ae6a9cba062e96effaa535379276ba305c03aa6`, **identique** à celui d'E20.eR (même ensemble de chemins).
- [INFÉRENCE] L'extracteur est déterministe : les 4 053 autres fichiers, audio rendu compris, sont identiques octet pour octet à ceux extraits par E20.eR. Je n'ai pas fait de seconde extraction.
- [MESURÉ] `sed -i` a converti en LF la copie CRLF de l'exporteur (0 CRLF, 38 920 octets). Cela confirme la mémoire « `sed -i` convertit un fichier CRLF en LF ». C'est sans conséquence pour la copie jetable. **Pour la vraie édition de la copie de travail, il faut remplacer les octets (Python binaire)** comme E20.eR : exporteur 39 981 -> 39 992 octets en CRLF.

## 5. Prédiction de l'export (sans l'exécuter)

Commandes :
- `python -I predict_export.py D:/.../alundra-project D:/.../data-extracted S/extract-new S/predicted_export_changes.tsv`. C'est le script d'E20.eR adapté : la clé du `.tileMap` est prédite par la ligne unique `    "C": "n",`, valeur conservée.
- `python -I make_lists.py S`.

Sorties (`S/predict_output.txt`, `S/make_lists_output.txt`) :
```
tmj: 483 tileMap: 483 rows: 966
project .tmj not a byte copy of the old source: 0 []
tileMap without exactly one line '    "C": "n",': 0 []
files already carrying DustEffectId: 0
other files under Maps/ (untouched): 4533
size delta total (bytes): 10626
distinct per-file size deltas: [11]
```

- [MESURÉ] Les 483 `.tmj` du projet sont des copies octet pour octet de `data-extracted/data/tiled/map_N.tmj` (0 écart). Chaque `.tileMap` porte une seule ligne `"C": "n"`.
- [MESURÉ] Recoupement avec E20.eR (`S/crosscheck_eR_vs_eC.txt`) :
  - même ensemble de 966 chemins ;
  - **0 fichier** dont la taille et le SHA-1 actuels diffèrent de l'état « après » prédit par E20.eR (vérifié par son export réel) ;
  - somme des tailles avant 322 228 117 octets, après 322 238 743 (+10 626).
- [MESURÉ] Manifeste actuel du projet (`manifest.py` d'E20.eR inchangé, `S/m_T0_baseline.txt`) : **24 104 fichiers, SHA-1 `d1a66b34ffc5e910bb2bf6bb8bec34ff43f8d8cb`**.
  - Comparé par `diff_manifests.py` aux manifestes `m3` et `m2` de la session E20.eR (`../eR-run/`), seul `report.json` diffère (ADDED 0, REMOVED 0, CHANGED 1).
  - Le projet est donc bit-identique, hors `report.json`, `Alundra.dll`, `Alundra.pdb` et `.casaeditor/`, à l'état final d'E20.eR.
  - `find alundra-project -type f` donne 24 107 fichiers, comme E20.eR.
  - `report.json` date du 2026-10-22 21:38:17 (`OutputFileCount` 24 107, `OutputSizeBytes` 1 955 375 083).
  - `alundra-project/Alundra.dll` (SHA-1 `ab4778183b620852c0e7a4a14f83c81b1d8c4d3f`) a été redéposée par une construction Debug du 2026-10-27 10:17. Elle est hors manifeste.
- [INFÉRENCE] Empreintes à attendre après l'export réel :
  - Le manifeste sans la ligne `report.json` doit valoir `5d3dc03a1fb90a6968e5e0b8d8b7200bf86b0594` (24 103 lignes). Avant, il valait `3d878b74419a3f28179575557ca403ed404a8d1d`.
  - Je l'ai calculé en remplaçant dans `m_T0_baseline.txt` les 966 SHA-1 par les SHA-1 prédits (0 désaccord sur les anciens SHA-1).
  - `diff_manifests.py` doit montrer CHANGED = 966 chemins + `report.json`.
  - `AssetInfos.json` ne porte que `id`, `name`, `file_name`, `asset_type` : il ne change pas (E20.eR l'a mesuré).

SHA-1 des listes prédites (`S/SHA1SUMS.txt`) :

| Fichier | Contenu | SHA-1 |
|---|---|---|
| `expected_extract_changes.txt` | 483 lignes `M data/tiled/map_N.tmj` | `1ae6a9cba062e96effaa535379276ba305c03aa6` (= E20.eR) |
| `predicted_export_paths.txt` | 966 lignes `M <chemin>` (483 `.tmj`, 483 `.tileMap`) | `a0fa9280e71d9defc455ef868a921727d4293e99` (= E20.eR) |
| `predicted_export_changes.tsv` | en-tête + 966 lignes (chemin, tailles, SHA-1 avant et après), 163 103 octets | `98132aebf6fa75936d2c1d24610bb48d88ebd8e4` (E20.eR : `bc3730b8...`, les SHA-1 des fichiers diffèrent) |
| `m_T0_baseline.txt` | manifeste actuel du projet, 24 104 lignes | `d1a66b34ffc5e910bb2bf6bb8bec34ff43f8d8cb` |
| `predicted_manifest_without_report.txt` | manifeste prédit sans `report.json`, 24 103 lignes | `5d3dc03a1fb90a6968e5e0b8d8b7200bf86b0594` |
| `baseline_manifest_without_report.txt` | manifeste actuel sans `report.json` | `3d878b74419a3f28179575557ca403ed404a8d1d` |

Exemples de lignes de `predicted_export_changes.tsv` (taille avant, après, SHA-1 avant, après) :
- `Maps/Overworld/Overworld 3,1-14/tilemap/Overworld 3,1-14.tileMap` : 509065, 509076, `98bdb53e...`, `51fc1f5e...`
- `Maps/Overworld/Overworld 3,1-14/tilemap/Overworld 3,1-14.tmj` : 277166, 277177, `9ceb09a7...`, `d8ed3052...`
- `Maps/The Klark/Ship Klark (beginning)-389/tilemap/Ship Klark (beginning)-389.tileMap` : 413314, 413325, `19e3ee23...`, `55ec7eb5...`
- `Maps/The Klark/Ship Klark (inner)-390/tilemap/Ship Klark (inner)-390.tileMap` : 357837, 357848, `c33fa416...`, `ef416c2d...`
- Le plus petit fichier est `Maps/Fairy cave/Fairy cave_ (bugged _ unused_)-156/tilemap/...-156.tmj` (56 954 octets). Le plus grand est `Maps/Murgg Caves/Murgg Caves-383/tilemap/Murgg Caves-383.tileMap` (643 751 octets).

## 6. Espace libre

- [MESURÉ] `df -h /d` : D: 954 Go, 882 Go utilisés, **72 Go libres** (93 %). À la T0 d'E20.eR, le 2026-10-22, il y en avait 80. Les 8 Go de moins correspondent aux deux dossiers de 4 Go créés par E20.eR.
- [MESURÉ] `df -h /c` : C: 453 Go libres. Le scratchpad est sur C: et la répétition y a écrit 4,0 Go.
- [INFÉRENCE] La vraie tranche écrit sur D: une extraction neuve (environ 4,0 Go, `Alundra Remake/remaster-data-extracted-ec`) et une sauvegarde de `data-extracted/` (environ 4 Go, `data-extracted.bak-ec`). Les autres écritures sont en place (+5 313 octets de cartes, +10 626 octets de projet). Cela fait environ 8 Go. E20.eR exigeait 20 Go libres au minimum, donc 72 Go suffisent.

## 7. Tests

- [MESURÉ] **Aucun test existant ne pose ni ne lit « C »** comme propriété de carte (§2). Aucun ne devrait changer de verdict.
- [FAIT] Tests voisins du précédent :
  - `Alundra.Tests/Combat/BalanceTablesTests.cs:155` pose `TileCutEffectId`. `:162` est `TheMapHeaderByte9_IsExportedAsTileCutEffectId_AndTheOldNameIsGone_OnTheRealMaps14_389_And_390` (test d'E20.eR sur les cartes réelles).
  - Autour du lecteur `TileEffect.CutEffectPropertyName` : `Alundra.Tests/Cells/TileEffectTests.cs:458-481`, `TileEffectWorldTests.cs:116-128`, `TileEffectCutWorldTests.cs:507-508`.
- [MESURÉ] **`TileCutEffectIdExportGuardTests` existe** : `Alundra.Tests/ExportGuards/TileCutEffectIdExportGuardTests.cs` (E20.e T2, commit `881bf7c5`).
  - C'est une `[Theory]` sur les cartes 10, 14 et 16 (`Overworld 2,1-10`, `Overworld 3,1-14`, `Overworld 3,3-16`).
  - Elle passe par `SaveGameDirectorTestSupport.FindProjectRoot()` et `TileMapData.Load(JObject.Parse(...))`.
  - Elle vérifie que la clé `TileEffect.CutEffectPropertyName` vaut `"2"` et que `BalanceLevel` est absente. Un fichier manquant fait ÉCHOUER le test.
  - Les dossiers `ExportGuards`, `Arcs` et `Support` sont exemptés du miroir de la DLL (`tools/dll-structure/rules.py:32`, ADR-0080).
- [INFÉRENCE] **Test à écrire** : `Alundra.Tests/ExportGuards/DustEffectIdExportGuardTests.cs`, namespace `Alundra.Tests.ExportGuards`, classe du même nom. C'est conforme à ADR-0080/0081 (à contrôler par `python -B tools/dll-structure/check_names.py --rules`).
  - Même forme que le précédent : `[Theory]` sur les cartes 10, 14 et 16, avec au choix les cartes 389 et 390 d'E20.eR.
  - Elle commence par `Assert.True(File.Exists(path), ...)`, puis vérifie que `TryGetValue("DustEffectId")` donne `"7"` et que `ContainsKey("C")` est faux.
  - La DLL n'a pas de constante pour cet octet avant E20.e2. Le test porte donc le littéral (`private const string DustEffectIdPropertyName = "DustEffectId"`), qu'E20.e2 pourra remplacer par la constante de la DLL.
  - Il est rouge avant l'export (propriété absente des `.tileMap`) et vert après, comme la T6 d'E20.eR.
  - Charger les 483 cartes serait lourd (322 Mo pour les 966 fichiers). Trois ou cinq cartes suffisent, l'exhaustivité étant prouvée par le manifeste.
  - Je garderais un fichier à part plutôt que d'étendre `BalanceTablesTests`, sans rapport avec cet octet.

## 8. Esquisse de la tranche (modelée sur E20.eR, rien d'exécuté)

Parent : branche `chantier/theme2-attaques-objets`, ordre de D-E20-89 (après `E20.i2b`, avant `E20.e2`). Analyseur : nouvelle branche depuis `master` (`d687972`), par exemple `chantier/e20ec-dusteffectid`. La branche courante `chantier/e20er-tilecuteffectid` est déjà fusionnée.

- **T0** : état de départ.
  - HEADs, `git status`, `diff -rq` remaster/`data-extracted` vide, D: libre, manifeste `m0`, suites à zéro échec.
  - Rejouer `S/dry_run.sh` et `predict_export.py` : les chiffres ci-dessus doivent se retrouver.
- **T1** : export de référence avant tout changement (`dotnet run --project alundra-casaengine-project-converter -c Release -- data-extracted alundra-project`). `m1` vs `m0` doit montrer seulement `report.json` (reproductibilité, comme E20.eR).
- **T2** : analyseur, deux fichiers par remplacement d'octets.
  - `TiledMapExporter.cs:276` (`"C"` -> `"DustEffectId"`) et `datas-bin-structure.md:79`.
  - Construction Release, commit sur la branche dédiée, pointeur du parent.
- **T3** : extraction complète dans un dossier neuf de `Alundra Remake/`.
  - Chemin du jeu en barres obliques, `EntityNames.csv` dans le dossier courant.
  - `diff -rq` contre `data-extracted/` doit donner les 483 lignes, puis `verify_extraction_diff.py` (il retire déjà les guillemets `'` que `diff` met autour des chemins avec espace).
- **T4** : sauvegardes, renommage, `robocopy /MIR` depuis PowerShell, `diff -rq` final vide.
- **T5** : test rouge `DustEffectIdExportGuardTests` avant l'export, commentaire `CellMetadataWriter.cs:13` et `cells-companion.md:73` (Q3), ADR (Q1).
- **T6** : export complet en fenêtre calme, deux fois (idempotence). `diff_manifests.py` doit donner CHANGED = 966 chemins prédits + `report.json`, SHA-1 conformes à `predicted_export_changes.tsv`, et l'empreinte `5d3dc03a...` sans `report.json`.
- **T7** : suites (convertisseur, `Alundra.Tests` Release avec copie neutralisée, puis Debug en dernier), `check_names.py --rules`, restauration des fins de ligne des traces de héros si elles bougent.

## 9. Risques

1. **Arbre partagé en mouvement.**
   - À la fin de mes lectures, `git status` du parent montre ` M Alundra/Ai/Items/EarthTome1Ai.cs`, ` m CasaEngineMonogame` et ` m alundra-datas-analyser`. Ce n'est pas de ma main : je n'ai écrit que sous `S/`.
   - `alundra-project/Alundra.dll` a été redéposée le 2026-10-27 10:17 par une construction Debug.
   - L'export et le miroir exigent une fenêtre sans jeu, sans éditeur et sans suite de tests sur `alundra-project/`.
2. **La prédiction se périme** si un export, ou un changement du convertisseur ou du moteur touchant les cartes, arrive avant la tranche (E20.eC vient après h4c1, g1d, h4c2, h4d1, h4d2, h4e1, h1, h2, i2b). En T0, contrôler que le manifeste vaut `d1a66b34...`, ou refaire `predict_export.py` et `diff_manifests.py`.
3. **Fins de ligne et encodage.** Pas de `sed -i` sur la copie de travail (CRLF -> LF, mesuré). La doc est en ISO-8859-1 (6 octets `0xD7`) : édition binaire seulement.
4. **Chemins.**
   - `python` ne comprend pas `/d/...` dans le code (seuls les arguments sont convertis par MSYS) ; utiliser `D:/...`.
   - Le dossier de sortie réel (`Alundra Remake/...`) contient une espace, et `diff` met alors les chemins entre `'`.
   - `make_lists.py` cherche `/extract-new/` : à adapter au nom du dossier réel.
5. **Sous-module non poussé.** Le pointeur du parent désigne déjà `d687972`, absent d'`origin/master`, et la tranche en ajoute un deuxième. L'auteur pousse et fetch lui-même (hook anti-push).
6. **Construction Release** de `Alundra.Tests` sans copie neutralisée : elle écrase la DLL du jeu (mémoire « Build Release : la DLL Debug écrasée »). Release avec `skipcopy`, Debug en dernier.
7. **Piège du texte non décodé (2026-09-19)** : vérifier le sens de tout écart avant le miroir. Ici c'est mesuré : 483 `.tmj`, rien d'autre.
8. **Suppression.** Les dix sauvegardes de 4 Go environ occupent probablement 40 Go de D: (non mesuré). Rien ne se supprime sans accord, un dossier à la fois (mémoire « Corbeille : suppression silencieuse »).
9. **Le nom `DustEffectId` est tenu pour acquis** (D-E20-90 (1)). La décompilation passe `Info.C` à `CreateEffectEntity`, mais le plan (§1.27c) rappelle qu'elle nomme `_10`, et non `C`, le champ lu au sable. Le binaire tranche.

## 10. Questions

- **Q1 (ADR)** : faut-il un ADR neuf ou un complément à l'ADR-0079 ?
  - Le dernier fichier de `docs/decisions/` est `0106-...`. Le numéro est à revérifier à l'exécution, car des collisions de numéro ont déjà eu lieu.
  - Je propose un ADR court et neuf (la décision de format est D-E20-90 (1)), l'ADR-0079 restant tel quel.
- **Q2 (description de la ligne 79 de la doc)** : garder « Unknown / reserved » en y ajoutant la note du nom exporté, ou la remplacer ?
  - Variante `append` : fidèle à la règle R5 d'E20.eR, mais contradictoire avec le nom `DustEffectId`.
  - Variante `replace` par « Dust effect id (exported as ...) » : je la recommande, appuyée par les cinq lectures de la décompilation.
  - Les blobs prédits des deux cas sont au §1.
- **Q3 (listes vivantes)** : ajouter `DustEffectId` aux deux listes de champs de carte (`docs/formats/cells-companion.md:73` et le commentaire `CellMetadataWriter.cs:13`), comme E20.eR l'a fait pour `TileCutEffectId` ? Je recommande oui (deux lignes de doc et de commentaire).
- **Q4 (garde)** : les trois cartes 10, 14 et 16 du précédent suffisent-elles, ou faut-il ajouter les cartes 389 et 390 ?
- **Q5 (branche)** : quel nom pour la branche d'analyseur ? Je pars de `master` (`d687972`), et non d'`origin/master` (`fc16872`, sans E20.eR) : à confirmer.

## 11. Fichiers de `S/`

- Scripts : `dry_run.sh`, `edit_doc.py`, `verify_extraction_diff.py`, `predict_export.py`, `make_lists.py`, `manifest.py` et `diff_manifests.py` (ces deux derniers copiés d'E20.eR, inchangés).
- Résultats :
  - `dry-run.log`, `extract-stdout.log` ;
  - `diff-new-vs-dataextracted.txt` (SHA-1 `58f2c20276e6ac5cbefe90919283c9d49684007f`, contient des chemins absolus du scratchpad) ;
  - `diff-remaster-vs-dataextracted.txt` (vide) ;
  - `verify_output.txt`, `predict_output.txt`, `make_lists_output.txt`, `crosscheck_eR_vs_eC.txt`, `manifest_now_output.txt`, `predicted_manifest_output.txt`, `doc_blob_edit_output.txt`.
- Listes : `expected_extract_changes.txt`, `predicted_export_paths.txt`, `predicted_export_changes.tsv`, `m_T0_baseline.txt`, `predicted_manifest_without_report.txt`, `baseline_manifest_without_report.txt`.
- Blobs : `doc_head_blob.md`, `doc_blob_edited_replace.md`, `doc_blob_edited_append.md`, `TiledMapExporter.head.cs`, `TiledMapExporter.blob_edited.cs`.
- Empreintes : `SHA1SUMS.txt`.
- Dossiers : `dry/` (HEAD archivé, modifié, construit), `run/` (dossier courant de l'extraction), `extract-new/` (extraction, 4,0 Go).
- `report.md` n'a pas été écrit (voir l'ouverture).

Vérification de non-écriture :
- [MESURÉ] `git status --short` du sous-module : ` M MGUI` et `?? AlundraTools/log.txt`, comme avant.
- [MESURÉ] Les dates de `data-extracted/` et de `remaster-data-extracted` sont inchangées (2026-10-22 20:55:17), de même que `alundra-project/report.json` (2026-10-22 21:38:17).

===== critic:dustid
# Critique fraîche du rapport de répétition à blanc E20.eC (`C` vers `DustEffectId`)

**Verdict global : le rapport est fiable.** Tous les faits porteurs de décision sont confirmés, et le déterminisme, que le rapport n'avait fait qu'inférer, est maintenant prouvé. Je relève quelques corrections de détail, un manque de fond (E20.eC n'existe pas dans le plan) et un risque d'arbre mouvant.

Je n'ai pas écrit `critic.md`. Une règle du harnais interdit d'écrire des rapports `.md`, donc ce texte est la livraison. Rien n'a été écrit dans le dépôt, le sous-module, le remaster ni `data-extracted/`, et je n'ai lancé ni export ni suite de tests. Mes fichiers sont sous `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/eC-dry-critic/` (dossier noté `CRIT/` ci-dessous). `git status` du parent et du sous-module est identique avant et après mes lectures.

## 1. Verdict par fait

| Fait | Verdict | Preuve |
|---|---|---|
| Site de l'exporteur au HEAD du sous-module | CONFIRMÉ | `TiledMapExporter.cs:276` `TiledProperty.Int("C", gameMap.Info.C)`, une seule occurrence. Blob `e4cfa8f8…`, 38 909 o, LF. |
| Copie de travail de l'exporteur | CONFIRMÉ | 39 981 o avec 1 072 CRLF, comptés en octets. |
| Blob exporteur prédit | CONFIRMÉ | `a64c9ac1…` recalculé par remplacement d'octets sur `git show HEAD:`, +11 o, identique au fichier du rapport (`cmp`). |
| Doc `datas-bin-structure.md` | CONFIRMÉ | Blob `42ba23e3…`, 9 109 o, 164 lignes. Non UTF-8, avec 6 octets `0xD7` sur les lignes 57, 85, 87, 95 et 120. La ligne 79 est `\| 10 \| byte \| C \| Unknown / reserved \|`. |
| Blobs prédits de la doc | CONFIRMÉ | `5582795…` (replace) et `0c01341…` (append) recalculés par `git hash-object`. Seule la ligne 79 diffère. |
| État git de l'analyseur | CONFIRMÉ | HEAD et `master` valent `d687972`, `origin/master` vaut `fc16872`. `d687972` n'est pas dans `origin/master`, `master` est « ahead 1 », la branche courante est `chantier/e20er-tilecuteffectid`. |
| Pointeur du parent | CONFIRMÉ | Il désigne `d687972`. Le sous-module `MGUI` est enregistré à `d3e0cd12` et se trouve à `3db3c769` en copie de travail. |
| Commit E20.eR de l'analyseur | CONFIRMÉ | `d687972` touche 2 fichiers, 1 ligne chacun. |
| `data-extracted/` égal au remaster | CONFIRMÉ | `diff -rq` vide (3 s), 4 536 fichiers de chaque côté, mtime identiques (2026-10-22 20:55:17.209831), pas de jonction. Les deux arbres sont égaux, donc le piège du sens (texte non décodé du 09-19) ne se pose pas ici. |
| Écarts de la répétition à blanc | CONFIRMÉ | 483 lignes, toutes `data/tiled/map_N.tmj`, N de 0 à 482 une fois chacun, aucun « Only in », aucune autre ligne. Rejoué depuis les sorties existantes, puis refait par mon extraction neuve (483 lignes, toutes `.tmj`). |
| Valeur de la propriété | CONFIRMÉ | 7 sur les 483 cartes. Le JSON natif `Info.C` vaut aussi 7 sur 483. Seuls les 483 `data/map_N.json` portent une clé `"C":`. |
| Absence de lecteurs de `C` | CONFIRMÉ | Voir §3. |
| Prédiction de l'export | CONFIRMÉ | Voir §2. |
| Encodage de la doc | CONFIRMÉ | Voir la ligne « Doc » ci-dessus. Il faut une édition octet par octet. |
| Dernier ADR | CONFIRMÉ | `0106`. Les ADR 0080 et 0081 existent. |
| Test de garde existant | CONFIRMÉ | `TileCutEffectIdExportGuardTests` (commit `881bf7c5`) porte sur les cartes 10, 14 et 16. Un fichier manquant fait échouer le test. `ExportGuards` est exempt du miroir (`rules.py:32`). `check_names.py` existe. |
| Aucun test ne pose ni ne lit `C` | CONFIRMÉ | Aucun fixture `.json`, `.tileMap` ou `.tmj` ne contient `"name": "C"` ni `"C": "n"`. |
| Espace libre sur D: | CONFIRMÉ | 72 Go. Le T0 d'E20.eR notait 80 Go. |
| Cinq autres lecteurs de l'octet au binaire | NON VÉRIFIABLE | Repris du plan, je n'ai pas désassemblé `ALUN_CD.EXE`. |
| « 8 Go de moins correspondent aux deux dossiers d'E20.eR » | NON VÉRIFIABLE | C'est une inférence plausible. |
| Dix sauvegardes de « 40 Go environ » | CORRIGÉ | Mesuré : 35,2 Go (8 dossiers de 3,4 Go et 2 de 4,0 Go). |
| Cinq lectures de `Info.C` dans la décompilation | CORRIGÉ | Il y en a six. Voir ci-dessous. |
| Lignes du plan (11167, 11205, 11262-11266, 746) | CORRIGÉ | Elles valent pour la révision `debebaaf`. Voir ci-dessous. |
| HEAD du parent `6db0e71` | CORRIGÉ | Le HEAD courant est `d374d0d2`. Voir ci-dessous. |

### Détail des corrections

- **Décompilation.** Le rapport en cite cinq : `PlayerManager.cs:3588`, `:3680`, `:3823-3829`, `EntityManager.cs:747`, `FunctionTypeC.cs:818`. Il en manque une : `FunctionTypeC.cs:11346` (`CreateEffectEntity(0, Info.C, 0, …)`).
- **Indices contraires non cités.**
  - `PlayerManager.cs:3588` porte le commentaire de l'auteur de la décompilation `//slideEffectId ?`.
  - `:3724` lit `Info._10` pour le sable, ce qui est le « mauvais champ » du plan.
  - `GameMapInfo.cs:42` annonce `//c` alors que la déclaration `:15` annonce `//a`.
  - L'octet 0xA reste établi par l'arithmétique (4+2+2+1+1) et par `D //b` (`lbu 0xB @8002c39c`), donc la position est sûre.
- **Plan.**
  - Le plan a été édité trois fois pendant la répétition. Aux lignes courantes, l'octet de carte est à `docs/plan-e20-heros.md:11224`, la ligne de la tranche E20.e2 est à 749, et la mention `WorldProxy` est à 11264-11265.
  - D-E20-89 et D-E20-90 (lignes 373-380) n'ont pas bougé.
  - Il vaut mieux ancrer par identifiant de décision ou de section que par numéro de ligne.
- **HEAD du parent.**
  - Il a avancé de 7 commits en une vingtaine de minutes, dont du code `Alundra/` (`PlayerManager.cs`, `NativeSpriteRegistry.cs`, `EarthTome1Ai.cs`) et le plan.
  - J'ai refait la recherche de lecteurs sur l'arbre courant : la conclusion « aucun lecteur » tient.

## 2. Déterminisme et prédiction de l'export

**Déterminisme : passe de INFÉRENCE à CONFIRMÉ.**
- J'ai refait l'extraction de la copie dans un dossier neuf, `CRIT/extract-new2/` (script `CRIT/critic_run.sh`) :
  - `git archive HEAD`, remplacement d'octets par `CRIT/rename_exporter.py` sur la copie CRLF (39 981 vers 39 992 o), build Release (0 erreur, 610 avertissements), `EntityNames.csv` identique en SHA-1 à celui d'E20.eR (`f906b36c…`), 109 s, 4 536 fichiers.
- `diff -rq extract-new2 eC-dry/extract-new` est **vide** (tous les fichiers sont identiques, audio rendu compris).
- Contre `data-extracted/`, `diff -rq` donne 483 lignes, toutes `.tmj`.
- La console de l'extracteur est identique à celle du rapport et à celle d'E20.eR, hors la ligne du chemin de sortie.
- Le dossier du jeu est inchangé : son fichier le plus récent est le même avant et après.
- La DLL construite contient exactement 1 occurrence UTF-16 de `DustEffectId`.

**Prédiction de l'export : recalcul indépendant** (`CRIT/critic_predict.py`, sans réutiliser les scripts du rapport).
- 483 `.tmj` et 483 `.tileMap` du projet, un par carte, avec 0 anomalie.
- Les `.tmj` du projet sont des copies octet pour octet des sources.
- Chaque `.tileMap` a exactement une ligne `    "C": "n",`.
- Mes 966 lignes (taille et SHA-1, avant et après) sont **identiques** à `predicted_export_changes.tsv` (0 écart). Le delta est de +11 o par fichier, +10 626 au total.
- Les `.tmj` prédits sont identiques à ceux de mon extraction neuve.
- J'ai recalculé le manifeste courant du projet : 24 104 fichiers, SHA-1 `d1a66b34…`, identique à `m_T0_baseline`.
- Sans `report.json`, le manifeste actuel vaut `3d878b74…` et le manifeste prédit vaut `5d3dc03a…`, tous deux retrouvés.
- Contre les manifestes `m2` et `m3` de la session E20.eR (`scratchpad/eR-run/`), seul `report.json` diffère.
- Les 966 fichiers courants sont égaux à l'état « après » prédit par E20.eR (0 écart sur 966).
- **Limite.** Le rapport étiquette ces listes `[MESURÉ]`. C'est un calcul, appuyé sur le mécanisme de recopie prouvé par E20.eR. Aucun rejeu du convertisseur n'a eu lieu, ce qui est conforme à la consigne « aucun export ».

## 3. Lecteurs de `C`

Aucun lecteur n'existe dans la DLL, les tests, le convertisseur, le moteur, les fixtures, `tools/` et `research/`.

- **DLL.** Tous les accès sont par clé nommée :
  - `Gravity` et `ZViscosity` (`EntitySpawnFactory.cs:890-892`) ;
  - `D` (`BalanceTables.cs:27`, `:178`) ;
  - `TileCutEffectId` (`TileEffect.cs:36`, `:52`) ;
  - `AlundraCells` (`CellsRecords.cs`, `WallPlacementOverlay.cs`).
- **Moteur.** `TiledMapImporter.CopyCustomProperties` (`:640-646`) copie toutes les clés sans les nommer.
- **Convertisseur.** Il n'a aucun traitement par nom de propriété.
- **Scripts.**
  - Les lectures `inf['C']` des annexes d'oracle (78 fichiers de `docs/` citent `MAPHDR + 0xA` ou `inf['C']`) portent sur le JSON natif `Info` (`c1world.py:58`), qui ne change pas.
  - Je n'ai ouvert que quelques-uns de ces 78 fichiers et j'ai balayé les autres par motifs (`['C']`, `.get('C')`, `== 'C'`).
  - Aucun script de `docs/`, `research/` ou `tools/` ne lit une propriété `C` de `.tmj` ou `.tileMap`.
- **Piège d'outil.** Le `grep` de Git Bash masque les CR : `grep -c $'\r'` a renvoyé 0 sur un fichier CRLF. Les `.tmj` et `.tileMap` sont bien en CRLF, comme le dit le rapport. Les scripts du T0 doivent utiliser Python ou `rg`.

## 4. Manques

1. **E20.eC n'existe pas dans le plan.** `docs/plan-e20-heros.md` ne la cite qu'en prérequis d'E20.e2, aux §0.1 (D-E20-89 et D-E20-90) et §1.27c. Il n'y a ni ligne dans le tableau d'enveloppe ni section. Le rapport en esquisse une (§8) mais ne dit pas qu'elle reste à écrire, ni qu'un changement de format d'export déclenche une relecture fraîche du plan avant approbation, puis un vérificateur après.
2. **Une règle de l'analyseur n'est pas citée.**
   - `alundra-datas-analyser/docs/alundra-tiled-map-exporter-agent-plan.md:64` dit « Ne pas inventer de noms sémantiques pour les champs bruts ou inconnus. Préserver les noms tels que `C`, `D`… sauf si un fichier source prouve déjà un meilleur nom ».
   - Le rapport cite les lignes 11, 49 et 227 de ce plan, mais pas la 64, qui est la règle de nommage.
   - L'ADR devra s'appuyer sur la décision de l'auteur (D-E20-90) et sur la lecture du binaire comme « fichier source ». Il devra aussi reconnaître que la décompilation hésite (`//slideEffectId ?`).
3. **Pas de rejeu du convertisseur.** Un export dans un dossier de scratch neuf prouverait les 966 fichiers avant la tranche réelle. Il était interdit ici ; à envisager en T0.
4. **Sauvegardes.** Leur taille réelle (35 Go) n'était pas mesurée.

## 5. Contradictions

- « 5 lectures » dans la décompilation, contre 6 constatées.
- Lignes du plan et HEAD du parent périmés (voir §1).
- Aucune autre contradiction interne dans le rapport. Les chiffres du résumé, des §4 et §5 et des fichiers de sortie concordent.

## 6. Risques

1. **Arbre partagé en mouvement.**
   - Le parent a avancé de 7 commits pendant la répétition. Le moteur a un `Program.cs` modifié (` M CasaEngine.Launcher/Program.cs`).
   - La prédiction se périme si un export ou un changement du convertisseur ou du moteur touche les cartes.
   - Le T0 doit recontrôler que le manifeste vaut `d1a66b34…`.
   - L'export et le miroir exigent une fenêtre calme.
2. **Fins de ligne et encodage.**
   - `git archive` rend du CRLF ici (39 981 o). `sed -i` convertit en LF.
   - Pour la vraie édition de la copie de travail, il faut remplacer les octets par un script (exporteur 39 981 vers 39 992 o ; doc en ISO-8859-1 avec `0xD7`).
   - Le blob committé reste LF grâce à `autocrlf`.
3. **Sous-module non poussé.**
   - `d687972` est absent d'`origin/master`. La branche de la tranche part du `master` local.
   - L'auteur lance lui-même les fetch et les push.
   - Il ne faut pas indexer `MGUI` ni `log.txt`.
4. **Nom `DustEffectId`.** Il est décidé par l'auteur (D-E20-90 (1)). Si le binaire le contredisait plus tard, il faudrait un nouveau cycle (analyseur, extraction, miroir, export). La relecture d'E20.e2 est le point de contrôle naturel.
5. **Espace disque.** La vraie tranche écrit environ 8 Go sur D: (72 Go libres). Mon extraction (4,0 Go) s'ajoute aux 4,0 Go du rapport dans le scratchpad sur C: (444 Go libres). Les deux sont supprimables.
6. **Piège du sens du miroir (2026-09-19).** À revérifier en T0 : ici l'égalité est mesurée, donc le sens est sûr.
7. **Release de `Alundra.Tests` sans copie neutralisée.** Elle écrase la DLL du jeu. Release avec `skipcopy`, Debug en dernier.

## Fichiers de la critique (`CRIT/`)

`critic_run.sh`, `rename_exporter.py`, `critic_predict.py`, `critic_predict_output.txt`, `critic_predict_output2.txt`, `critic-run.log`, `extract-stdout2.log`, `diff-fresh-vs-dryrun.txt` (vide), `diff-fresh-vs-dataextracted.txt` (483 lignes), `diff-remaster-vs-dataextracted.txt` (vide), `m_critic_now.txt`, `doc_head.md`, `exp_head.cs`, `exp_new.cs`, `extract-new2/`.

Hors de `CRIT/`, j'ai aussi laissé `scratchpad/plan-6db0e71.md`, la copie du plan au HEAD du rapport.
