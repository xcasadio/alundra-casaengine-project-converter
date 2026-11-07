# Oracle des images réelles (T5.1) — exécution

Script : `ai-agent/tasks/psx-disc-image/oracle_real_discs.py` (Python 3.14.2, bibliothèque standard seulement, `python -I`).
Indépendant du code C# : écrit d'après les formats et le code de référence MIT d'iec-60908b (`edcecc.c`, `tables.c`) ;
l'EDC vient de `edc_count.py` (importé).

## Commandes

Depuis la racine du worktree (`D:/development/repo/alundra-casaengine-project-converter/.claude/worktrees/psx-disc-image`) :

```text
# auto-contrôle de l'ECC vectorisé (tables comparées à tables.c, 300 secteurs aléatoires, 400 secteurs réels de la France)
python -I ai-agent/tasks/psx-disc-image/oracle_real_discs.py --selftest --paths PsxDiscImage.Tests/TestData/real-disc-paths.example.json --only alundra-fr

# validation sur l'image France seule (sortie hors dépôt)
python -I ai-agent/tasks/psx-disc-image/oracle_real_discs.py --paths PsxDiscImage.Tests/TestData/real-disc-paths.example.json --only alundra-fr --out <fichier temporaire>

# exécution complète des 10 images + le dossier extrait
python -I ai-agent/tasks/psx-disc-image/oracle_real_discs.py --paths PsxDiscImage.Tests/TestData/real-disc-paths.example.json --out PsxDiscImage.Tests/TestData/real-discs.json
```

Code de sortie : 0 ; 2 si l'arbre ISO 9660 d'une image fait lever la bibliothèque (la raison est dans le JSON, clé
`iso9660.error`, et un `WARNING` part sur stderr) ; échec franc (exception) si la piste 1 n'est pas `MODE2/2352` à
`INDEX 01 00:00:00` du premier `FILE`, si un `FILE` n'est pas `BINARY` ou n'est pas un multiple de 2352 octets.

## Forme du JSON

`images.<id>` : `cue`, `image_files[]` (nom, octets, secteurs), `file_sectors` (somme des fichiers / 2352),
`layout_total_sectors` (règles de cueparser, prégaps non stockés compris), `tracks[]` (numéro, mode, fichier, taille
stockée, `index0`, `index1`, `length`, `pregap_stored`), `data_track` (`sectors`, `classification` : `no_sync`, `mode1`,
`mode2_form1`, `mode2_form2`, `mode2_undetermined`, `unknown_mode`, `header_msf_mismatch` ; `check` : EDC bon/faux/absent
et ECC bon/faux par forme, `not_checked`, totaux au sens de la bibliothèque, 50 premiers LBA fautifs), `iso9660`
(`error`, `volume`, `directories[]`, `files[]` : chemin, nom, version, LBA, taille, secteurs, `xa` {attributs, numéro de
fichier, groupe, utilisateur} ou null, les mêmes comptes de classement, `user_sha1`/`raw_sha1` et leur `*_error`), et
`extracted_comparison` si `<id>-extracted` figure dans le fichier de chemins. `folders.<id>` : `files[]` (chemin relatif,
octets, SHA-1). Clés triées, listes triées, aucune durée dans le JSON : deux exécutions donnent le même fichier
(vérifié sur la France : SHA-1 identiques). Aucun contenu du disque (P10).

Règles reprises de la bibliothèque (lues dans le C#, réécrites ici) : classement sans synchro / mode 1 / mode 2 (copies
du sous-en-tête octets 16-19 et 20-23 comparées en entier ; différentes = indéterminé ; sinon bit 0x20 de l'octet 18) /
mode inconnu ; MSF d'en-tête comparé au BCD de LBA + 150 pour tout secteur avec synchro (hors 00:00:00..99:59:74 =
différent) ; fenêtre des données utilisateur 24..2071 pour tout mode 2, 16..2063 pour le mode 1, sinon la bibliothèque
lève (SHA-1 nul avec la raison) ; flux brut = ⌈taille/2048⌉ × 2352 octets tels que stockés ; EDC Form 1 sur les octets
16..2071, Form 2 sur 16..2347 (EDC nul en Form 2 = absent) ; ECC Form 1 avec les 4 octets d'en-tête à zéro, Q calculé
sur le P recalculé.

## Validation sur l'image France (alundra-fr)

Auto-contrôle (`--selftest`) : tables GF `mul2`/`div3` égales à celles de `tables.c` ; 300 secteurs aléatoires : parité
vectorisée = port octet par octet de `edcecc.c` ; 400 secteurs Form 1 réels (et leur copie corrompue) : vectorisée =
référence 800/800, parité stockée retrouvée 400/400, corruption détectée 400/400 ; résultat `OK`.

Exécution (24 cœurs, 5,2 s au total, deux fois, sortie identique octet pour octet) :

| Fait | Mesuré |
|---|---|
| secteurs de l'image | 257 741 (fichier / 2352 = disposition cue) |
| fichiers ISO / dossiers | 20 / 4 (dossiers : `DATA`, `MOVIE`, `TAKI`, `TAKI/SCREEN`) |
| classement | 233 910 Form 1, 23 831 Form 2, 0 sans synchro, 0 mode 1, 0 indéterminé, 0 mode inconnu |
| MSF d'en-tête faux | 0 |
| EDC | 233 910 Form 1 bons + 23 831 Form 2 bons, 0 faux, 0 absent |
| ECC | 233 910 Form 1 bons, 0 faux, 23 831 sans objet (Form 2), 0 non contrôlé |
| fichiers à secteurs Form 2 (F1 / F2) | `ARAN_XA.XA` 4932 / 2204 (0x1555), `ENDING.XA` 33 283 / 4669 (0x1555), `MOVIE/ARAN_END.MOV` 57 939 / 8276 (0x3d55), `MOVIE/ARAN_OP.MOV` 33 250 / 4749, `MOVIE/EURO_OP.MOV` 24 675 / 3525, `MOVIE/MATRIX.MOV` 1785 / 254 : égaux aux mesures du plan |
| SHA-1 des 20 fichiers (flux de données utilisateur) | tous égaux aux fichiers de `Alundra (France)_extracted` (`extracted_comparison.all_equal` = true, 0 manquant) |

Les comptes EDC égalent ceux d'`edc_count.py` ; l'ECC est bon sur tous les secteurs Form 1 de la France (critère de T5.1
satisfait pour cette image). L'image `alundra-fr-patch` est introuvable à son chemin, voir « Points ouverts » du compte
rendu de l'agent.

## Tables de pistes attendues, calculées à la main

Règles de cueparser telles que portées dans `PsxDiscImage/Cue/DiscLayout.cs` : les numéros de secteur partent du début
du premier `FILE` ; les valeurs d'`INDEX` sont relatives à leur `FILE` ; un `FILE` suivant démarre à (secteurs déjà
comptés + taille restante du `FILE` précédent arrondie au secteur) ; un `PREGAP` n'est stocké dans aucun fichier : il
avance seulement le compteur de secteurs, juste après l'`INDEX 01` de sa piste (index 0 = index 1 − prégap) ; un
`INDEX 00` explicite est dans le fichier (prégap stocké) ; longueur d'une piste = index 0 de la suivante − index 0 de la
piste (la dernière : fin du disque − son index 0). Un timecode `mm:ss:ff` vaut (60·mm + ss)·75 + ff secteurs. Taille
stockée : 2352 octets pour toutes les pistes (MODE2/2352 et AUDIO).

### psx-tools-35 : `Image.cue`, un seul `Image.bin`

Taille de `Image.bin` (`ls -l`) : 639 351 216 octets = 271 833 secteurs (271 833 × 2352 = 639 351 216, reste 0).

Timecodes : 34:33:45 = (34·60+33)·75+45 = 155 520 ; 39:08:25 = 176 125 ; 39:10:25 = 176 275 ; 42:02:63 = 189 213 ;
42:04:63 = 189 363 ; 44:52:38 = 201 938 ; 44:54:38 = 202 088 ; 47:50:45 = 215 295 ; 47:52:45 = 215 445 ;
53:28:53 = 240 653 ; 53:30:53 = 240 803 ; 57:35:10 = 259 135 ; 57:37:10 = 259 285.

Compteur de secteurs `c` (le seul `PREGAP` est celui de la piste 2 : 00:02:00 = 150 secteurs, donc `c` = 0 pour les pistes 1
et 2, puis 150 à partir de la piste 3) ; piste 1 : `INDEX 01` 00:00:00, le `FILE` n'est pas coupé ; piste 2 : index 0 =
c + 155 520 = 155 520, index 1 = 155 520 + 150 = 155 670, puis `c` passe à 150 ; pistes 3 à 8 : position = 150 + timecode.

| Piste | Mode | INDEX 00 | INDEX 01 (début) | Longueur (index 0 suivant − index 0) | Taille stockée |
|---|---|---|---|---|---|
| 1 | MODE2/2352 | 0 (= index 1, pas d'`INDEX 00`) | 0 | 155 520 − 0 = **155 520** | 2352 |
| 2 | AUDIO | 155 520 (prégap de 150 non stocké) | 155 670 | 176 275 − 155 520 = **20 755** | 2352 |
| 3 | AUDIO | 150 + 176 125 = 176 275 | 150 + 176 275 = 176 425 | 189 363 − 176 275 = **13 088** | 2352 |
| 4 | AUDIO | 150 + 189 213 = 189 363 | 150 + 189 363 = 189 513 | 202 088 − 189 363 = **12 725** | 2352 |
| 5 | AUDIO | 150 + 201 938 = 202 088 | 150 + 202 088 = 202 238 | 215 445 − 202 088 = **13 357** | 2352 |
| 6 | AUDIO | 150 + 215 295 = 215 445 | 150 + 215 445 = 215 595 | 240 803 − 215 445 = **25 358** | 2352 |
| 7 | AUDIO | 150 + 240 653 = 240 803 | 150 + 240 803 = 240 953 | 259 285 − 240 803 = **18 482** | 2352 |
| 8 | AUDIO | 150 + 259 135 = 259 285 | 150 + 259 285 = 259 435 | 271 983 − 259 285 = **12 698** | 2352 |

Fin du disque : `c` = 150 après la piste 2, plus les 271 833 secteurs du `FILE` = **271 983** secteurs (total de la
disposition, prégap non stocké compris ; 271 833 secteurs réellement stockés). Piste de données (piste 1) : LBA 0 à
155 519, tous dans `Image.bin` à l'octet LBA × 2352. Les index à ±150 près de la piste 2 : l'octet du début stocké de la
piste 2 est 155 520 × 2352 (son `INDEX 01` dans le fichier), et non 155 670 × 2352 ; décalage de `FileOffset` = 150.

### psx-runtime-44 : un `FILE` par piste

Tailles (`ls -l`) et secteurs (÷ 2352) : piste 1 317 037 840 = 134 795 ; piste 2 48 815 760 = 20 755 ; piste 3
30 782 976 = 13 088 ; piste 4 29 929 200 = 12 725 ; piste 5 31 415 664 = 13 357 ; piste 6 59 642 016 = 25 358 ;
piste 7 43 469 664 = 18 482 ; piste 8 29 865 696 = 12 698. Chaque `INDEX 00 00:00:00` fait démarrer l'index 0 de la piste au
début de son `FILE`, `INDEX 01 00:02:00` = 150 secteurs plus loin (prégap stocké, pas de `PREGAP`) ; aucun `FILE` n'est
coupé. Début du `FILE` n = somme des secteurs des `FILE` précédents :

| Piste | Mode | INDEX 00 (= début du FILE) | INDEX 01 (début) | Longueur | Taille stockée |
|---|---|---|---|---|---|
| 1 | MODE2/2352 | 0 (`INDEX 01` seul, 00:00:00) | 0 | 134 795 (début du FILE 2 − 0) | 2352 |
| 2 | AUDIO | 134 795 | 134 795 + 150 = 134 945 | 155 550 − 134 795 = **20 755** | 2352 |
| 3 | AUDIO | 134 795 + 20 755 = 155 550 | 155 700 | 168 638 − 155 550 = **13 088** | 2352 |
| 4 | AUDIO | 155 550 + 13 088 = 168 638 | 168 788 | 181 363 − 168 638 = **12 725** | 2352 |
| 5 | AUDIO | 168 638 + 12 725 = 181 363 | 181 513 | 194 720 − 181 363 = **13 357** | 2352 |
| 6 | AUDIO | 181 363 + 13 357 = 194 720 | 194 870 | 220 078 − 194 720 = **25 358** | 2352 |
| 7 | AUDIO | 194 720 + 25 358 = 220 078 | 220 228 | 238 560 − 220 078 = **18 482** | 2352 |
| 8 | AUDIO | 220 078 + 18 482 = 238 560 | 238 710 | 251 258 − 238 560 = **12 698** | 2352 |

Fin du disque : 238 560 + 12 698 = **251 258** secteurs (somme des tailles ÷ 2352 : 134 795 + 20 755 + 13 088 + 12 725 +
13 357 + 25 358 + 18 482 + 12 698 = 251 258). Piste de données : LBA 0 à 134 794 (la longueur de la piste 1 est la taille de
son `FILE`).

Contrôle croisé : ces deux tables sont égales aux champs `tracks[]` / `layout_total_sectors` que le script écrit dans le
JSON (son propre calcul de disposition en Python, obtenu avant d'écrire ce tableau : mêmes nombres).

## Exécution complète

Lancé par la session principale le 2026-11-07, depuis la racine du worktree, en arrière-plan :

```
python -I ai-agent/tasks/psx-disc-image/oracle_real_discs.py --paths PsxDiscImage.Tests/TestData/real-disc-paths.example.json --out PsxDiscImage.Tests/TestData/real-discs.json
```

L'identifiant `alundra-fr-patch` a d'abord été retiré du fichier de chemins : l'image n'existe plus sur le disque (point O4 du plan).
Durée 36,3 s, code de sortie 0, aucun avertissement. `real-discs.json` tel qu'écrit par le script : 4 962 675 octets,
SHA-1 `a7a24822a76a13ba57027deb8d97480ef9a29fe4`.

| Image | Secteurs piste de données | Fichiers | Form 1 | Form 2 | EDC bons | EDC absents | EDC/ECC faux | ECC bons |
|---|---|---|---|---|---|---|---|---|
| alundra-es | 257 704 | 20 | 233 873 | 23 831 | 257 704 | 0 | 0 | 233 873 |
| alundra-fr | 257 741 | 20 | 233 910 | 23 831 | 257 741 | 0 | 0 | 233 910 |
| alundra-jp | 209 630 | 32 | 189 524 | 20 106 | 189 524 | 20 106 | 0 | 189 524 |
| alundra-us-v11 | 255 255 | 19 | 231 799 | 23 456 | 231 799 | 23 456 | 0 | 231 799 |
| alundra-v11 | 255 255 | 19 | 231 799 | 23 456 | 231 799 | 23 456 | 0 | 231 799 |
| ff7-us-d1 | 317 787 | 3 377 | 300 064 | 17 723 | 317 787 | 0 | 0 | 300 064 |
| pe-us-d1 | 210 685 | 25 | 197 229 | 13 456 | 210 685 | 0 | 0 | 197 229 |
| psx-runtime-44 | 134 795 | 2 095 | 107 482 | 27 313 | 134 795 | 0 | 0 | 107 482 |
| psx-tools-35 | 155 520 | 1 893 | 128 206 | 27 314 | 155 520 | 0 | 0 | 128 206 |

Aucun secteur sans synchro, de mode inconnu, de forme non déterminée ni à MSF d'en-tête faux dans les pistes de données.
France : les 20 SHA-1 du flux de données égalent les fichiers de `alundra-fr-extracted` (`extracted_comparison.all_equal`).
Sept fichiers `.DA` par disque Programmer Tools (attributs `0x4555`, bit CDDA) ont leur étendue dans les pistes audio :
`user_sha1` et `raw_sha1` valent null, avec la raison (« outside data track 1 »).
