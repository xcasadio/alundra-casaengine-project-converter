# Plan agent IA — Lecteur d'image disque PS1 `PsxDiscImage` (étape 1 du générateur)

Plan d'exécution de l'étape 1 du programme « générateur de projet Alundra » (section Programme ci-dessous).
Les décisions D1 → D7 ci-dessous ont été arbitrées avec l'auteur le 2026-11-07 : **ce plan les applique, il ne les rediscute pas**.
Les points P1 → P10 sont des arbitrages proposés par l'agent : ils deviennent des décisions à l'approbation du plan.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

> **Quand écrire un plan** : dès que le travail demande plus d'un commit. En dessous, exécution directe avec le rapport de fin de tâche.
> **Avant d'écrire le plan** : poser toutes les questions en une seule fois ; ne rien inventer, ne rien supposer.
> **Après approbation** : exécution autonome, tâche par tâche ; arrêt uniquement sur ⚠️ Blocked.

Décisions : voir ADR-0136 (lecteur d'image disque) et ADR-0137 (générateur de projet).

## Objectif

Livrer une bibliothèque C# autonome, `PsxDiscImage`, qui lit directement une image de disque PlayStation 1
(`.cue` + `.bin`, `.bin` seul, `.iso`) : feuille cue, pistes et index, secteurs bruts ou cuits, Form 1 et Form 2,
système de fichiers ISO 9660 avec ses attributs CD-ROM XA, et lecture des fichiers soit en données utilisateur
(2048 octets par secteur), soit en secteurs bruts (2352 octets, sous-en-tête et charge Form 2 de 2324 octets compris).
Elle ne dépend que de la bibliothèque standard .NET et d'aucun code Alundra.

Critère d'acceptation : sur l'image France, les 20 fichiers lus par la bibliothèque sont identiques octet pour octet
au dossier `Alundra (France)_extracted`, et les 6 fichiers qui contiennent des secteurs Form 2 se lisent en entier ;
les 10 images locales listées en T5.1 s'ouvrent et donnent les faits mesurés par l'oracle Python, comptes de secteurs
bons, faux et absents au contrôle EDC/ECC compris, et l'image France n'a aucun secteur Form 1 en échec ; les 55 feuilles du corpus de `cueparser` donnent le résultat de leur
`.gold`, à l'écart documenté de P3 près.

Ce que l'étape 1 ne livre pas est dans « Hors périmètre » ; le générateur (étape 2) aura son propre plan.

## Programme (enveloppe)

| Étape | Contenu | Plan |
|---|---|---|
| 1 | Bibliothèque `PsxDiscImage` (ce plan) | ce fichier |
| 2 | Nouveau projet `alundra-project-generator` : fusion de l'extraction (`AlundraDataExtractor`) et de la conversion, lecture directe de l'image disque, sans fichiers intermédiaires ; l'ancien convertisseur reste pour comparer les sorties des deux chaînes | à écrire après la clôture de l'étape 1 |

Faits déjà relevés pour l'étape 2 par les agents de découverte du 2026-11-07, **non revérifiés** (à revérifier dans son plan) :
le contrat entre extracteur et convertisseur passe par des noms de fichiers (`data/map_{id}.json`, `tiled/map_{id}.tmj`,
`sound/bgm.json`, …) ; une quinzaine de tests du convertisseur cherchent `data-extracted/` en remontant les dossiers et
passent sans rien vérifier s'il manque (par exemple `alundra-casaengine-project-converter.Tests/BgmLoopAtMarkerTests.cs:219`) ;
chaque exécutable a son point d'entrée (`Main` dans `AlundraDataExtractor/Program.cs:77`, instructions de haut niveau
dans le convertisseur) ; les identifiants d'assets du convertisseur sont déterministes (`Ids.cs:7`, vérifié), ce qui
permet de comparer deux exports fichier par fichier ; le code de l'analyseur ouvre ses fichiers par chemin (`DatasBin.cs:15-18`, `SoundBin.cs:45-51`,
`BalanceBin.cs:14-17`, `Font3.cs:118-143`), il faudra des constructeurs sur flux (D7).

## État vérifié du dépôt (2026-11-07)

- Branche `chantier/psx-disc-image` créée depuis `main` (`3733362e`) dans le worktree `.claude/worktrees/psx-disc-image`
  (`git worktree list`). Les sous-modules n'y sont pas initialisés (`git submodule status` : préfixe `-` pour
  `CasaEngineMonogame` et `alundra-datas-analyser`).
- Le dépôt n'a pas d'`AGENTS.md` racine ni de dossier `ai-agent/` ; les plans précédents sont dans `docs/plan-*.md`.
  Ce plan est le premier sous `ai-agent/`, selon le skill `plan` de l'auteur (P7).
- `alundra-casaengine-project-converter.slnx` déclare 13 projets, dont 5 dans le dossier de solution `/MGUI/` (lecture du fichier).
  Le projet de tests du convertisseur utilise xunit 2.9.3, Microsoft.NET.Test.Sdk 17.12.0, xunit.runner.visualstudio 3.1.1
  (`alundra-casaengine-project-converter.Tests/alundra-casaengine-project-converter.Tests.csproj:12-14`). SDK installé : 10.0.403
  (`dotnet --version`).
- Lecteur existant de l'analyseur, `alundra-datas-analyser/AlundraTools/PsxSdk/Cd/CdImageReader.cs` (225 lignes, MIT) :
  choisit 2352 ou 2048 par le modulo de la taille, en testant 2352 d'abord (lignes 40-54), donc une `.iso` dont la taille
  est un multiple de 301 056 octets serait lue comme brute ; décalage des données figé à 24 (ligne 43), faux pour une
  image MODE1 brute ; aucun `.cue`, aucun sous-en-tête, aucun attribut XA, pas d'EDC ; profondeur de dossier limitée à 8
  sans erreur (lignes 150-153). Seul `--extract-movies` l'utilise : `rg CdImageReader` sur tout l'analyseur ne trouve
  que `AlundraDataExtractor/Program.cs:42` hors du fichier lui-même. Il n'est pas modifié par ce chantier (P6).
- Comportement de référence quand les deux copies du sous-en-tête diffèrent : pcsx-redux ne classe le secteur ni
  Form 1 ni Form 2 et le laisse en mode brut (`pcsx-redux/src/cdrom/file.cc:55-58`, GPL, lu seulement) ; il vérifie
  aussi que le MSF BCD de l'en-tête vaut LBA + 150 (`file.cc:45-48`).
- Image France `D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France).cue` : un seul `FILE` BINARY,
  `TRACK 01 MODE2/2352`, `INDEX 01 00:00:00`. Mesures de `ai-agent/tasks/psx-disc-image/probe_disc.py` :
  606 206 832 octets, 257 741 secteurs, PVD « PLAYSTATION », marqueur `CD-XA001` à l'octet 1024 du PVD,
  20 fichiers et 3 sous-dossiers (`DATA`, `MOVIE`, `TAKI/SCREEN`), 150 secteurs de fin hors fichiers (257 591-257 740).
  Fichiers avec secteurs Form 2 (bit 0x20 du sous-mode) : `ARAN_XA.XA` (attributs XA `0x1555`, 2204 F2 / 4932 F1),
  `ENDING.XA` (`0x1555`, 4669 / 33 283), `MOVIE/ARAN_END.MOV` (`0x3d55`, 8276 / 57 939), `MOVIE/ARAN_OP.MOV`
  (4749 / 33 250), `MOVIE/EURO_OP.MOV` (3525 / 24 675), `MOVIE/MATRIX.MOV` (254 / 1785). La taille ISO de ces
  fichiers vaut nombre de secteurs × 2048.
- `ai-agent/tasks/psx-disc-image/compare_extracted.py` : les 20 fichiers lus en 2048 octets par secteur depuis l'image
  sont identiques (SHA-1) à ceux de `Alundra (France)_extracted`. Le dossier extrait perd donc 276 octets par secteur
  Form 2, ce que constate déjà `docs/decisions/0076-the-xa-tracks-are-converted-to-wav-by-the-converter-and-played-by-the-dll.md:11`.
- EDC de l'image France (`ai-agent/tasks/psx-disc-image/edc_count.py`, calcul d'iec-60908b `edcecc.c:31-70` :
  polynôme `0x8001801b` réfléchi, initial 0, sur le sous-en-tête et les données, 2056 octets en Form 1, 2332 en Form 2) :
  les 257 741 secteurs sont en mode 2 avec synchro ; aucun n'a deux copies de sous-en-tête différentes (octets 16-19
  contre 20-23) ; aucun n'a un MSF d'en-tête différent de LBA + 150 ; 233 910 Form 1 et 23 831 Form 2, tous à EDC bon,
  aucun EDC Form 2 nul. L'ECC n'est pas encore mesuré (T5.1).
- Autres images locales, toutes en un seul `FILE`, `TRACK 01 MODE2/2352`, `INDEX 01 00:00:00` (lecture des `.cue`) :
  `Alundra Remake/Alundra (France)/patch/Alundra (France).cue`, `Alundra Remake/Alundra (J) [SCPS-10035]/Alundra (Japan).cue`,
  `Alundra Remake/Alundra (v1.1)/Alundra (v1.1).cue`, `Alundra Remake/Alundra (USA) 1.1 extracted/Alundra (USA) (v1.1).cue`,
  `C:/Users/casad/Downloads/Alundra (Spain)/Alundra (Spain).cue`,
  `D:/development/repo/decomp/ff7-analyzer/data/Final Fantasy VII (USA) (Disc 1).cue`,
  `D:/development/repo/decomp/parasite-eve-1/iso/disk-1/Parasite Eve (USA) (Disc 1).cue`.
- Images multipistes réelles : `Alundra Remake/Programmer Tools CD [Library 3.5]/Image.cue` (un seul `Image.bin`,
  piste 1 MODE2/2352, pistes 2 à 8 AUDIO, `PREGAP 00:02:00` sur la piste 2, `INDEX 00`/`INDEX 01` sur les pistes 3 à 8,
  `REM LEAD-OUT 60:26:33`) et
  `Alundra Remake/Programmer Tool - Runtime Library Version 4.4 (Japan)_DTL-S2350_redump/…(Japan).cue`
  (un `FILE` par piste, piste 1 MODE2/2352, pistes 2 à 8 AUDIO avec `INDEX 00 00:00:00` puis `INDEX 01 00:02:00`).
- Aucune des 10 images locales n'a de piste de données MODE1 : la piste 1 de chacune est `MODE2/2352` (lecture des 10 `.cue`).
- Tous les fichiers que référencent ces 10 `.cue` existent, avec une taille multiple de 2352
  (`ai-agent/tasks/psx-disc-image/check_cue_files.py`). Le `.cue` de
  `C:/Users/casad/Downloads/Alundra-Definitive-v4-FRA-60Hz/` référence un `.bin` absent (le dossier ne contient qu'un
  correctif `.xdelta`) : cette image est écartée.
- Provenance des images non vérifiée (aucune comparaison avec une base de vidages) : l'image `Alundra (France)/patch`
  est modifiée (`probe_disc.py` sur son `.bin` : 240 520 secteurs, et dans son arbre ISO `EASY_CD.EXE`, `HARD_CD.EXE`,
  `DEBUG.EXE`, `EPIX.EXE`, `SUNNIX.EXE`, `INTRO.EXE`, `PROGRAMS.TXT`, `DATA/EASIEST.BIN`, `DATA/HARDEST.BIN`, absents
  de l'image France) ; `Alundra (v1.1).bin` et
  `Alundra (USA) (v1.1).bin` ont la même taille (600 359 760 octets), leur identité n'est pas vérifiée. Leur EDC/ECC
  peut donc être faux sans que la bibliothèque le soit : les tests comparent aux comptes de l'oracle, pas à zéro (T5.2).
- Références locales (licences relues dans les fichiers) : `D:/development/repo/pcsx-redux` (`f5aac1bd`, 2026-11-05) ;
  `third_party/cueparser/LICENSE:1` « MIT License » avec `tests/corpus/` : 55 `.cue`, 55 `.gold`, 45 `.sizes` ; les 38
  `bad-*` ont un `.gold` qui commence par `error`, les 17 autres une table de pistes ; les 55 finissent par `exit 0` ;
  10 feuilles n'ont pas de `.sizes` (`bad-after-quotes`, `bad-argument-too-long`, `bad-catalog-length`, `bad-cdrdao-toc`,
  `bad-empty`, `bad-missing-file`, `bad-no-track`, `bad-quote-in-argument`, `bad-track-without-file`, `bad-two-catalogs`) ;
  mots-clés et types de `FILE` reconnus : `cueparser.c:44-75` ; `third_party/iec-60908b/LICENSE:1` « MIT License » (EDC/ECC) ; `src/supportpsx/README.md:9` MIT
  (`iso9660-lowlevel.h:59-101` : `DirEntry`, `DirEntry_XA`, PVD) ; `src/cdrom/` GPL-2.0-or-later
  (`cdriso-cue.cc:5-6`) ; `decomp/ff8-decomp/tools/mkpsxiso/LICENSE.md:1-2` GPL v2 ;
  `D:/development/repo/SabreTools.Serialization` (`9e39a0cf`, cloné le 2026-11-07, `LICENSE` MIT, Matt Nadareski) :
  `SabreTools.Serialization.Readers/CueSheet.cs` (641 lignes), `SabreTools.Serialization.Readers/CDROM.cs` (135),
  `SabreTools.Data.Extensions/CDROMExtensions.cs` (313, test du bit `0x20` du sous-mode ligne 33).
- Arbre de travail du checkout principal (branche `chantier/theme3-moteur-script`) : modifications de l'auteur non
  committées (`docs/hero-trace-389-*.txt`, pointeur `alundra-datas-analyser`, fichiers non suivis). Le worktree ne les
  contient pas ; ne jamais les indexer.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Tout ce qui sert à extraire et convertir les données d'Alundra sera fusionné dans un seul outil, qui lit directement un `.iso` ou un `.bin`/`.cue`, sans fichiers intermédiaires (auteur, 2026-11-07). |
| D2 | Étape 1 : un projet indépendant qui lit les fichiers d'une image `.iso` ou `.bin`/`.cue`. On ne réanalyse pas seul : on s'inspire des logiciels existants (auteur). |
| D3 | Seul le dépôt de référence `SabreTools.Serialization` est cloné, dans `D:/development/repo/` (recommandation « SabreTools seul » acceptée par l'auteur : « fais le » ; fait le 2026-11-07, `9e39a0cf`). MAME et DiscUtils, proposés en option, ne sont pas clonés. |
| D4 | Le lecteur est un nouveau projet `PsxDiscImage`, avec `PsxDiscImage.Tests`, dans ce dépôt, ajouté au `.slnx` ; il ne dépend que de la BCL (auteur). |
| D5 | Périmètre des formats (auteur : « OK ») : `.cue`/`.bin` avec un ou plusieurs `FILE` et `TRACK`, modes MODE2/2352, MODE1/2352, MODE1/2048, pistes AUDIO listées mais non décodées, PREGAP, INDEX 00, POSTGAP ; `.iso` en secteurs de 2048 ; ISO 9660 avec attributs XA ; lecture d'un fichier en flux Form 1 (2048 octets par secteur) ou en secteurs bruts (sous-en-tête + 2324 octets en Form 2) ; contrôle EDC/ECC en option. Hors périmètre : CHD, ECM, PBP, CCD/MDS, Joliet, écriture d'image. |
| D6 | Étape 2 : un nouveau projet `alundra-project-generator` est la cible ; l'ancien convertisseur est conservé pour comparer les sorties des deux chaînes et valider le nouveau (auteur). |
| D7 | Étape 2 : le générateur référence le code de l'analyseur (référence de projet), il ne le recopie pas (auteur : « reference »). |

## Points à valider (proposés par l'agent)

| Réf | Proposition |
|---|---|
| P1 | Licences : le dépôt est MIT. Le code sous GPL, LGPL, MPL, CC BY-NC-ND ou licence non commerciale (pcsx-redux `src/cdrom`, mkpsxiso, libcdio, Aaru, DuckStation, jPSXdec, …) se lit pour comprendre un comportement, il ne se recopie jamais. Le code MIT ou BSD (cueparser, iec-60908b, supportpsx, SabreTools) peut être adapté en gardant sa notice dans `PsxDiscImage/THIRD-PARTY-NOTICES.md`. Le corpus de cueparser est copié dans les tests avec sa licence MIT. |
| P2 | Les deux projets ciblent `net9.0` (pas `-windows` : la BCL suffit), `Nullable` et `ImplicitUsings` activés, comme le convertisseur et ses tests ; mêmes versions de paquets de test que le projet de tests du convertisseur. Dossier de solution `/PsxDiscImage/` dans le `.slnx`. |
| P3 | Grammaire cue : on suit cueparser (mots-clés insensibles à la casse, guillemets, erreurs sur feuille malformée, modes hors D5 refusés : MODE2/2336, CDI, CDG) avec un seul écart voulu, documenté dans le test du corpus : MODE1/2048 est accepté (D5 ; cueparser le rejette, `cueparser.c:675-707`). Les types de `FILE` autres que BINARY s'analysent et se disposent comme dans cueparser, mais l'ouverture d'une image qui en contient échoue avec un message clair (audio non décodé, D5). Tout autre écart trouvé en T2.1/T2.2 passe la tâche en ⚠️ avec la question. |
| P4 | Détection du format par le contenu, pas par la taille : motif de synchronisation (`00 FF×10 00`) et octet de mode des secteurs 0 et 16 pour une image brute, signature `CD001` à 16 × 2048 pour une image cuite. Un `.bin` sans `.cue` donne une piste unique de mode lu dans l'en-tête. Corrige l'ambiguïté de `CdImageReader`. |
| P5 | Les tests sur images réelles portent le trait `Category=RealDisc` ; les commandes de validation les séparent par `--filter`. Chaque image a un identifiant stable (`alundra-fr`, `alundra-fr-patch`, `alundra-jp`, `alundra-v11`, `alundra-us-v11`, `alundra-es`, `ff7-us-d1`, `pe-us-d1`, `psx-tools-35`, `psx-runtime-44`) et le dossier extrait de la France le sien (`alundra-fr-extracted`). Les chemins viennent d'un fichier JSON identifiant → chemin absolu, désigné par la variable d'environnement `PSXDISCIMAGE_REALDISC_PATHS` ; le dépôt contient `PsxDiscImage.Tests/TestData/real-disc-paths.example.json` avec les chemins de cette machine. Les tests **échouent** (jamais de saut silencieux) en nommant la variable, l'identifiant ou le chemin manquant. Les faits attendus viennent d'un oracle indépendant (scripts Python de l'annexe), committés dans `PsxDiscImage.Tests/TestData/real-discs.json`, rangés par identifiant. |
| P6 | L'analyseur n'est pas modifié dans l'étape 1 : `CdImageReader`, `StrSectorReader` et le reste de `PsxSdk` restent tels quels ; leur remplacement éventuel se décide dans le plan de l'étape 2. |
| P7 | Ce plan et les suivants vivent sous `ai-agent/` (modèle `ai-agent/plan-template.md`, index `ai-agent/README.md`), selon le skill `plan` ; les plans existants de `docs/` ne bougent pas. |
| P8 | Le build complet du `.slnx` n'est pas possible dans ce worktree (sous-modules non initialisés) : chaque tâche valide les deux projets et `dotnet sln … list` (qui lit bien le `.slnx` : vérifié, 13 projets listés) ; le build complet du `.slnx` se fait dans le checkout principal lors de l'intégration, qui reste une décision de l'auteur. |
| P9 | Contrôle EDC/ECC limité au mode 2 dans ce chantier : EDC et ECC P/Q des secteurs Form 1, EDC des secteurs Form 2 (EDC nul = « absent »). Un secteur MODE1 est rendu « non contrôlé » : aucune image locale n'a de piste MODE1, donc aucune preuve extérieure du calcul MODE1 (plage de l'EDC et en-tête dans l'ECC différents du mode 2) n'est possible, et aucun vecteur n'est inventé. Le contrôle MODE1 s'ajoutera quand une image MODE1 sera fournie. La lecture des pistes MODE1 (D5) n'est pas touchée. |
| P10 | Aucun contenu du disque dans le dépôt (ni secteur, ni fichier, ni extrait) : seulement des faits mesurés (tailles, LBA, attributs, comptes, empreintes SHA-1). |

## Forme visée de l'API (indicative)

Les noms exacts se fixent dans les tâches ; la répartition en espaces de noms est la cible.

- `PsxDiscImage.Sectors` : constantes de taille (2352, 2048, 2324, 2336), conversion MSF ↔ LBA (75 secteurs par seconde,
  MSF absolu = LBA + 150, comme `file.cc:45-48`), lecture de l'en-tête (MSF BCD, mode) et du sous-en-tête XA (numéro de fichier,
  canal, sous-mode : EOR, vidéo, audio, données, déclencheur, Form 2, temps réel, EOF ; codage), détection du type de
  secteur, calcul et contrôle de l'EDC et de l'ECC P/Q.
- `PsxDiscImage.Cue` : modèle (`CueSheet`, fichiers, pistes, index, PREGAP, POSTGAP, FLAGS, ISRC, CATALOG, REM ignorés),
  analyse avec numéro de ligne dans les erreurs, puis disposition du disque : LBA absolus des index, décalage dans le
  fichier, taille de secteur stockée par mode, prégap non stocké.
- `PsxDiscImage.Images` : `DiscImage.Open(path)` pour `.cue`, `.bin`/`.img`, `.iso` ; liste des pistes ;
  lecture d'un secteur brut (images brutes seulement) et des données utilisateur de n'importe quel secteur de données.
- `PsxDiscImage.Iso9660` : descripteurs de volume, PVD, arbre des dossiers, entrées (chemin, nom sans `;1`, version,
  LBA, taille, dossier, attributs XA, numéro de fichier XA), recherche par chemin insensible à la casse, flux de données
  utilisateur (taille exacte du fichier) et flux de secteurs bruts (nombre de secteurs = ⌈taille / 2048⌉).

## Règles d'exécution pour l'agent

- **Branche dédiée `chantier/psx-disc-image`**, créée depuis `main`, dans le worktree `.claude/worktrees/psx-disc-image`. Ne jamais committer sur `main`.
- **Une seule tâche à la fois.** Avant de commencer une tâche, remplacer son icône `⏳` par `🚧`. À la fin, lancer la validation indiquée, remplacer l'icône par `✅`, `🧪` ou `⚠️`, ajouter une courte note de validation sous la tâche, puis **créer un commit dédié** qui inclut la mise à jour de ce fichier.
- **Un commit par tâche**, atomique et compilable, message en anglais au format `type(area): summary`. Le message suggéré est donné dans chaque tâche.
- **Commandes git** : une commande git par appel Bash, en `git -C "D:/development/repo/alundra-casaengine-project-converter/.claude/worktrees/psx-disc-image" …` (le hook anti-`main` refuse les commandes composées).
- **Ne jamais pousser.** Le merge sur `main` reste une décision humaine.
- **Ne rien inventer** : toute API, tout fichier, toute règle utilisée existe dans le dépôt, vient d'une réponse de l'auteur, ou d'une doc officielle citée (URL). Sinon : passer la tâche en ⚠️ Blocked, écrire la question dans « Points ouverts », et **s'arrêter**. Un fait chiffré écrit dans ce plan ou dans un test est mesuré, avec la commande ou le script qui le produit.
- **Budget** : section « Budget et retour arrière » ; tout passage en ⚠️ d'une tâche s'y réfère.
- **Licences** : P1. Toute adaptation de code MIT/BSD ajoute sa notice à `PsxDiscImage/THIRD-PARTY-NOTICES.md` dans le même commit.
- **Build obligatoire** avant de passer une tâche en ✅ dès que du code est touché : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` (construit aussi `PsxDiscImage`) ; **tests** `dotnet test PsxDiscImage.Tests/PsxDiscImage.Tests.csproj --filter "Category!=RealDisc" --blame-hang-timeout 5m`, au premier plan. Si le build est impossible, la tâche reste 🧪 avec la raison écrite.
- Les tests d'une tâche sont écrits avant ou avec son code, et chaque tâche ajoute au moins un test qui échoue sans elle.
- Si le code est écrit mais qu'une vérification manque, utiliser `🧪 Needs testing` et noter précisément ce qui manque.
- **Ne jamais laisser une tâche en 🚧** à la fin d'une session.
- **Ne jamais indexer** les modifications préexistantes de l'auteur : `git add` fichier par fichier, jamais `git add -A` ni `git add .`.
- **Langue** : ce plan en français ; code, commentaires, messages de commit, `README.md` du projet et ADR en anglais.
- **Images du jeu** : P10.

## Budget et retour arrière

Proposition de l'agent, validée avec le plan.

- **Essais par tâche** : au plus deux passes complètes « corriger puis relancer la validation » après le premier
  échec d'une validation ; au troisième échec, la tâche passe en ⚠️ avec la cause dans « Points ouverts », et l'exécution
  s'arrête.
- **Durées** : un lancement des tests unitaires ne dépasse pas 5 minutes (`--blame-hang-timeout 5m`) ; un lancement
  des tests `RealDisc` ne dépasse pas 10 minutes (`--blame-hang-timeout 10m`) ; l'oracle Python de T5.1 tourne au plus
  60 minutes pour les 10 images. Un dépassement est un échec de la tâche, traité comme ci-dessus.
- **Retour arrière** : tout le chantier vit sur la branche `chantier/psx-disc-image` et dans son worktree ; rien n'est
  modifié hors du worktree (ni l'analyseur, ni les images, ni `D:/development/repo/SabreTools.Serialization`, en
  lecture seule). Abandonner le chantier = ne pas fusionner la branche et la supprimer avec son worktree ; les entrées du
  `.slnx`, les projets, les ADR et le plan disparaissent avec elle. Annuler une seule tâche = `git revert` de son commit.

## Légende des statuts

- ⏳ Todo : pas encore commencé.
- 🚧 In progress : en cours de modification locale.
- 🧪 Needs testing : code écrit, validation incomplète ou en attente.
- ✅ Done : code validé, build/tests OK, commit effectué.
- ⚠️ Blocked : bloqué par une erreur non résolue ou une décision manquante.

## Validation globale

- `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 erreur.
- `dotnet test PsxDiscImage.Tests/PsxDiscImage.Tests.csproj --filter "Category!=RealDisc" --blame-hang-timeout 5m` : tout vert.
- `PSXDISCIMAGE_REALDISC_PATHS` renseignée (P5), puis
  `dotnet test PsxDiscImage.Tests/PsxDiscImage.Tests.csproj --filter "Category=RealDisc" --blame-hang-timeout 10m` : tout vert.
- `dotnet sln alundra-casaengine-project-converter.slnx list` : les deux nouveaux projets y figurent.
- Relecture finale par un `verifier` frais (T6.2) : verdict CONFIRMED sur le critère d'acceptation.

---

## Phase 1 — Projets et couche secteur

### ✅ T1.1 — Projets, solution et modèle de secteur

- Objectif : créer `PsxDiscImage` et `PsxDiscImage.Tests`, les ajouter au `.slnx`, et livrer la couche secteur sans EDC :
  constantes, MSF ↔ LBA, en-tête, sous-en-tête XA, détection du type d'un secteur brut : pas de synchro (audio ou
  inconnu), MODE1, MODE2 Form 1, MODE2 Form 2, et MODE2 dont les deux copies du sous-en-tête diffèrent, rendu comme tel
  (forme non déterminée, jamais classé Form 1 ou Form 2 par défaut : même choix que `file.cc:55-58`) ; un MSF d'en-tête
  différent de LBA + 150 est signalé.
- Fichiers : `PsxDiscImage/PsxDiscImage.csproj`, `PsxDiscImage/Sectors/*.cs`, `PsxDiscImage.Tests/PsxDiscImage.Tests.csproj`,
  `PsxDiscImage.Tests/Sectors/*Tests.cs`, `alundra-casaengine-project-converter.slnx`.
- Sources : psx-spx, sections du lecteur CD-ROM sur l'encodage des secteurs et le sous-en-tête XA
  (https://problemkaputt.de/psx-spx.htm) ; ECMA-130 2e édition (https://ecma-international.org/wp-content/uploads/ECMA-130_2nd_edition_june_1996.pdf) ;
  `SabreTools.Data.Extensions/CDROMExtensions.cs` (MIT) ; `pcsx-redux/src/supportpsx/iec-60908b.h:42-53` (MIT).
- Étapes :
  1. Écrire les tests : conversions MSF (00:02:00 ↔ 150, 74:59:74), en-tête BCD, sous-en-tête et chaque bit du sous-mode,
     détection sur des secteurs construits à la main (synchro absente, mode 1, mode 2 Form 1, Form 2, copies divergentes).
  2. Écrire le code, sans allocation par secteur (`Span<byte>`).
  3. Ajouter les deux projets au `.slnx` dans un dossier `/PsxDiscImage/` (P2).
- Validation : build et tests de la règle d'exécution ; `dotnet sln alundra-casaengine-project-converter.slnx list` montre les deux projets.
- Commit : `feat(psx-disc-image): projects, solution entries and the sector model`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 42 réussis, 0 échec ;
  `dotnet sln alundra-casaengine-project-converter.slnx list` : `PsxDiscImage` et `PsxDiscImage.Tests` listés (15 projets).
  Preuve « échoue sans le code » : comparaison des deux copies du sous-en-tête remplacée par `false` dans `RawSector.Classify`
  → 4 tests rouges (les 4 cas de `Differing_Subheader_Copies_Are_Undetermined_Never_Defaulted`), restauré → 42 verts.
  Un premier lancement a montré une erreur de ma valeur attendue dans `MsfTests` (74:59:74 = 337 499 images, pas 334 949), corrigée.
  Écart au plan : un type `UnknownMode` s'ajoute aux types de secteur (synchro présente, octet de mode ni 1 ni 2), requis par le
  classement de T5.1 (« mode autre que 2 ») ; accepté à la relecture de la session principale.

### ✅ T1.2 — EDC et ECC

- Objectif (P9) : calculer et contrôler l'EDC des secteurs MODE2 Form 1 et Form 2 et l'ECC P/Q des secteurs MODE2 Form 1 ;
  un secteur MODE1, et un secteur MODE2 de forme non déterminée (T1.1), sont rendus « non contrôlé » ; pas de correction. Un EDC nul sur un secteur Form 2 est signalé comme
  « absent », pas comme faux (`decomp/ff8-decomp/tools/mkpsxiso/src/dumpsxiso/main.cpp:143-158` le décrit pour les vieux
  outils de pressage Sony ; lu, pas copié).
- Fichiers : `PsxDiscImage/Sectors/Edc*.cs`, `PsxDiscImage/Sectors/Ecc*.cs`, `PsxDiscImage.Tests/Sectors/EdcEccTests.cs`,
  `PsxDiscImage/THIRD-PARTY-NOTICES.md` si du code d'iec-60908b est adapté.
- Sources : ECMA-130 (définitions de l'EDC et de l'ECC) ; `pcsx-redux/third_party/iec-60908b/edcecc.c` (MIT).
- Étapes :
  1. Tests : un secteur construit puis complété par le calcul se contrôle ; toute inversion d'un bit des données, de
     l'EDC ou de la parité est détectée ; un Form 2 à EDC nul est « absent » ; un secteur MODE1 est « non contrôlé ».
     Ces tests ne prouvent que la cohérence interne : aucun vecteur extérieur n'existe dans les sources locales et
     aucun n'est inventé. La preuve extérieure est en T5.2 : sur les 10 images réelles, les comptes bons/faux/absents
     de la bibliothèque doivent égaler ceux de l'oracle Python, et l'image France ne doit avoir aucun secteur Form 1 en
     échec (son EDC est déjà mesuré bon sur ses 233 910 secteurs Form 1, voir « État vérifié » ; un calcul faux les
     ferait presque tous échouer).
  2. Code, tables calculées une fois.
- Validation : build et tests.
- Commit : `feat(psx-disc-image): EDC and ECC computation and checks`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 93 réussis (42 de T1.1 + 51 nouveaux), 0 échec.
  Code : `PsxDiscImage/Sectors/EdcEcc.cs` (`EdcEcc.Check`, `EdcEcc.Compute`, `EdcResult`, `EccResult`, `SectorCheck`), adapté d'iec-60908b
  `edcecc.c` (MIT) : notice dans `PsxDiscImage/THIRD-PARTY-NOTICES.md`. Les tables sont générées au démarrage (CRC `0x8001801b`
  réfléchi ; GF(2^8) polynôme `0x11d` pour ×2 et ÷3, ÷3 = inverse de x ↦ 3x), non copiées. Vérifié dans `edcecc.c:77-84` : l'ECC
  Form 1 met à zéro les 4 octets d'en-tête (MSF et mode), puis les restaure. Pas d'allocation sur le tas (`stackalloc` seulement).
  Vecteurs EDC indépendants (Python 3.14, `python -I`, `edc(data)` de `edc_count.py` chargé par `importlib.util.spec_from_file_location`,
  contenu : octet utilisateur i = (i*7+3)&0xFF, sous-en-tête répété deux fois) : Form 1 (`01 02 08 00`) = `0x6bffa8c9`, Form 2
  (`01 03 64 01`) = `0x0a27919a`, codés en dur dans deux tests. Aucun vecteur extérieur pour l'ECC (la preuve extérieure reste T5.2).
  Contrôle informel hors dépôt (test temporaire supprimé, rien committé) : sur les 20 000 premiers secteurs de l'image France,
  20 000 « EDC bon et ECC bon ou non applicable », 0 faux, 0 non contrôlé : première indication que le port de l'ECC est juste.
  Preuve « échoue sans le code » : mise à zéro de l'en-tête retirée de `ComputeParity` → `Ecc_Ignores_The_Header_Address_But_Edc_Covers_The_Subheader`
  rouge (1 échec sur 93), restauré → 93 verts. Écart : `Check` classe via `RawSector.Classify(sector, 0)` (le LBA n'influe pas sur le
  type) ; `Compute` lève `ArgumentException` hors Form 1/Form 2 à copies de sous-en-tête égales.

---

## Phase 2 — Feuilles cue

### ✅ T2.1 — Analyse d'une feuille cue

- Objectif : transformer le texte d'un `.cue` en modèle, avec les mots-clés et les types de `FILE` de cueparser
  (`cueparser.c:44-75` : `FILE` et ses types, `TRACK` et son mode, `INDEX`, `PREGAP`, `POSTGAP`, `FLAGS`, `ISRC`,
  `CATALOG`, `CDTEXTFILE`, `TITLE`, `PERFORMER`, `SONGWRITER`, `REM` ignoré) ; P3 pour les modes ; erreurs avec numéro
  de ligne.
- Fichiers : `PsxDiscImage/Cue/*.cs`, `PsxDiscImage.Tests/Cue/CueSheetParserTests.cs`, `PsxDiscImage/THIRD-PARTY-NOTICES.md`
  si du code MIT est adapté.
- Sources : `pcsx-redux/third_party/cueparser/cueparser.c` et `tests/` (MIT) ; `SabreTools.Serialization.Readers/CueSheet.cs` (MIT) ;
  description du format : https://www.gnu.org/s/ccd2cue/manual/html_node/CUE-sheet-format.html.
- Étapes :
  1. Tests unitaires par mot-clé, guillemets, casse, fins de ligne CRLF et tabulations, et sur les erreurs de texte
     (guillemets déséquilibrés, mot-clé inconnu, argument manquant). Le corpus complet est testé en T2.2, quand
     analyse et disposition existent toutes deux.
  2. Code.
- Validation : build et tests.
- Commit : `feat(psx-disc-image): cue sheet parser`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 210 réussis (93 existants + 117 nouveaux), 0 échec.
  Code : `PsxDiscImage/Cue/` (`CueSheetParser.Parse(string)`, modèle `CueSheet`/`CueFile`/`CueTrack`/`CueIndex`, `CueParseException.Line`,
  `StrToLong` pour le `strtol` de cueparser), port caractère par caractère de la machine à états de `cueparser.c` (hachage de mot-clé
  remplacé par une comparaison de chaînes en majuscules ASCII) ; notice MIT ajoutée à `THIRD-PARTY-NOTICES.md`. SabreTools non adapté.
  Erreurs reprises : mots-clés inconnus, guillemets (après guillemet, au milieu d'un argument, argument de plus de 255 octets),
  arguments manquants (y compris en fin de texte), FILE sans TRACK / FILE consécutifs, TRACK sans FILE, numéros de TRACK/INDEX invalides
  ou non consécutifs, modes MODE2/2336, CDI/2336, CDI/2352, CDG et inconnus, types de FILE MOTOROLA, AIFF et inconnus, FLAGS avant TRACK ou
  inconnu, INDEX avant TRACK / après POSTGAP / timecode invalide, PREGAP avant TRACK / après INDEX / invalide, POSTGAP avant TRACK / avant
  INDEX / en double / invalide, CATALOG hors 13 octets ou en double, ISRC hors 12 octets ou en double, piste sans INDEX 01, feuille sans piste.
  Laissées à T2.2 (besoin des tailles) : fichier introuvable, INDEX au-delà de la fin du FILE, disque trop grand.
  Preuve « échoue sans le code » : le contrôle de consécutivité des INDEX désactivé (`if (false && …)`) → 6 échecs
  (`Indices_Must_Be_Consecutive`), restauré → 210 verts.
  Écart voulu : MODE1/2048 accepté (P3). Particularités reprises de cueparser, à connaître : un `REM` seul sur sa ligne terminée par un LF
  seul avale aussi la ligne suivante (test dédié) ; `strtol` accepte espaces de tête, signe, et un champ vide (`INDEX "" …` = INDEX 0,
  `00:01:` = 1 s). Différences non comportementales : guillemet non fermé en fin de texte → erreur « unterminated » à la ligne d'ouverture
  (cueparser finit par « argument too long ») ; les débordements de `strtol` sont plafonnés (cueparser tronque en `int`, selon la plateforme) ;
  la longueur d'un argument se compte en octets UTF-8 du texte reçu ; erreurs de fin de texte : dernière ligne. Pas de BOM retiré (le lecteur de fichier s'en charge en T3.1).

### ✅ T2.2 — Disposition du disque à partir de la feuille

- Objectif : à partir du modèle et de la taille de chaque fichier, calculer pour chaque piste son fichier, son décalage
  en octets, sa taille de secteur stockée (2352 ou 2048), ses index en LBA absolu, sa longueur, son prégap
  (stocké ou non) et son postgap ; un fichier absent est une erreur à cette étape, comme dans cueparser.
- Fichiers : `PsxDiscImage/Cue/*Layout*.cs`, `PsxDiscImage.Tests/Cue/DiscLayoutTests.cs`,
  `PsxDiscImage.Tests/Cue/CueparserCorpusTests.cs`, `PsxDiscImage.Tests/TestData/cueparser-corpus/` (copie des 55 `.cue`,
  55 `.gold` et 45 `.sizes`, du `LICENSE` MIT et d'un `README.md` qui cite `pcsx-redux` `f5aac1bd` et `tests/README.md`),
  `PsxDiscImage/THIRD-PARTY-NOTICES.md`.
- Sources : `pcsx-redux/third_party/cueparser/cueparser.c:492-599`, `disc.h:47-58` et `tests/README.md` (MIT, format des
  `.gold` et des `.sizes`).
- Étapes :
  1. Test du corpus, de bout en bout (analyse puis disposition, l'étape où l'erreur survient n'est pas imposée) :
     - il vérifie d'abord qu'il trouve exactement 55 `.cue`, chacun avec son `.gold`, dont 38 `bad-*` ;
     - le résultat attendu de chaque feuille vient de son `.gold` : une première ligne `error …` attend un échec ; sinon le
       test retrouve, à partir des tailles du `.sizes` (fichier absent = fichier inexistant), le nombre de pistes et, par
       piste, le numéro, le type DATA/AUDIO, le fichier, `fileOffset`, `size`, `postgap`, les index en secteurs, et les
       `pregap`, `byteOffset` et `length` de la ligne `redux` ; `refs` est ignoré ;
     - une table d'écarts, dans le test, liste les seules exceptions de P3 avec leur raison (`bad-mode1-2048` réussit,
       sa table attendue étant écrite à la main et justifiée) ; une entrée qui ne correspond à aucune feuille fait échouer
       le test.
  2. Tests à la main : une piste MODE1/2048 (P3), un `.bin` unique à trois pistes, un multi-`FILE` à la Redump.
  3. Code.
- Validation : build et tests ; retirer une feuille du corpus copié ou inverser une ligne de la table d'écarts fait
  échouer le test du corpus.
- Commit : `feat(psx-disc-image): disc layout from a cue sheet, checked against the cueparser corpus`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 223 réussis (210 existants + 3 du corpus + 10 de disposition), 0 échec.
  Code : `PsxDiscImage/Cue/DiscLayout.cs` (`DiscLayout.Compute(CueSheet, Func<string, long?>)`, `TrackLayout`, `DiscLayoutException`),
  port de `cueparser.c:492-599` et de la fin d'analyse (`parse_eof`, `advance_sectors`) ; notice MIT mise à jour.
  Erreurs dépendantes des tailles reprises : fichier introuvable, INDEX (le premier de son FILE) au-delà de la fin du FILE,
  disque de 0x40000000 secteurs ou plus. Seules vérifications de ce genre dans cueparser (relues). Ajout propre à P3 : un FILE qui
  mêle des pistes de tailles de secteur stockées différentes (MODE1/2048 avec 2352) est refusé (cueparser n'a qu'une taille).
  Accepté par la session principale : cueparser refuse aussi ces feuilles (il rejette tout MODE1/2048), le résultat est le même.
  Corpus : copié depuis les blobs git de cueparser (`git cat-file blob`, pas la copie de travail CRLF ; `git archive` convertit
  aussi en CRLF, écarté) : 156 fichiers (55 `.cue`, 55 `.gold`, 45 `.sizes`, `LICENSE`), SHA-1 de chacun égal à celui du blob
  (156 contrôlés, 0 écart) ; `.gitattributes` `* -text` (`git check-attr` : `text: unset`) ; seul `rem-crlf-tabs-no-newline.cue` contient des CR.
  Copié dans le dossier de sortie par le projet de tests.
  Preuve « échoue sans » : `index00-cut.cue` retiré du corpus copié → `Corpus_Has_55_Sheets…` rouge (54 au lieu de 55), restauré (SHA-1 revérifié) ;
  entrée d'écart `bad-mode1-2048` avec 871 au lieu de 1000 secteurs → rouge (`size 1000, expected 871`) ; entrée renommée `bad-mode1-2049` →
  deux rouges (« names no sheet » et « expected error … but the sheet was accepted »). Tout restauré → 223 verts.
  Écart P3 unique : `bad-mode1-2048` (table à la main : a.iso 2 048 000 octets = 1000 secteurs de 2048, contre 871 en 2352). Aucun autre écart au corpus (O1 vide).
  Champs `.gold` ignorés : `refs`, `compressed`, `catalog`, `isrc`, `flags`, `redux start` (dérivé de l'index 1).

---

## Phase 3 — Ouverture d'une image

### ✅ T3.1 — `DiscImage` : `.cue`, `.bin` seul, `.iso`

- Objectif : ouvrir une image, exposer ses pistes, lire un secteur brut (pistes stockées en 2352) et les données
  utilisateur d'un secteur de données quelle que soit la piste ou le fichier ; détection par le contenu (P4) ;
  fichiers d'un `.cue` résolus relativement au dossier du `.cue` ; erreur claire si un fichier manque ou si un LBA
  sort du disque.
- Fichiers : `PsxDiscImage/Images/*.cs`, `PsxDiscImage.Tests/Images/DiscImageTests.cs`, petits générateurs de secteurs
  dans `PsxDiscImage.Tests/Fixtures/`.
- Étapes :
  1. Tests sur des images synthétiques écrites dans un dossier temporaire : `.bin` seul MODE2/2352, `.iso` 2048,
     `.cue` multi-`FILE` multipiste avec piste audio, image cuite de 301 056 × k octets (cas ambigu de `CdImageReader`),
     fichier manquant, LBA hors disque ; et, aucune image locale n'ayant de piste MODE1, trois tests MODE1 (D5) :
     données utilisateur d'une piste MODE1/2352 lues à l'octet 16, piste MODE1/2048 déclarée dans un `.cue` (secteurs
     stockés de 2048 octets), `.bin` MODE1/2352 seul reconnu par l'octet de mode de son en-tête (P4).
  2. Code.
- Validation : build et tests ; chacun des trois tests MODE1 échoue si le décalage des données est forcé à 24 ou si la
  taille stockée d'une piste MODE1/2048 est forcée à 2352.
- Commit : `feat(psx-disc-image): open cue, bin and iso images`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 250 réussis (223 existants + 27 nouveaux), 0 échec.
  Code : `PsxDiscImage/Images/DiscImage.cs` (`DiscImage.Open`, `Format`, `Tracks`, `TotalSectors`, `TrackAt`, `IsStored`,
  `ReadRawSector`, `ReadUserData`), `DiscImageTypes.cs` (`DiscTrack`, `UserDataRead`, `DataSectorStatus`, `DiscImageFormat`,
  `DiscImageFormatException`). Tests : `PsxDiscImage.Tests/Images/DiscImageTests.cs`, générateurs `Fixtures/SectorBuilder.cs` et `Fixtures/TempFolder.cs`.
  Choix : `.cue` reconnu par l'extension, tout autre fichier par le contenu (P4) ; secteurs 0 et 16 bruts avec synchro et même octet de mode 1 ou 2,
  sinon `CD001` à 16 × 2048 + 1 ; un brut qui n'est pas un multiple de 2352 (ou un cuit de 2048) échoue. Secteur stocké nulle part (prégap d'une
  commande PREGAP) : `IsStored` faux, `ReadRawSector` rend faux, `ReadUserData` rend `NotStored`, rien n'est copié (le modèle de cueparser n'ajoute
  au prégap que des numéros de secteur, `cueparser.c:492-599` ; le postgap n'a pas de numéro, donc pas de LBA). Secteur de piste de données sans synchro,
  de forme non déterminée ou de mode inconnu : statut dédié, rien n'est copié ni deviné.
  Preuves « échoue sans » : (1) décalage des données Mode 1 forcé à 24 → 2 rouges (`Lone_Mode1_Raw_Bin_Is_Recognised_By_The_Header_Mode_Byte`,
  `Mode1_2352_Track_In_A_Cue_Has_Its_User_Data_At_Offset_16`), restauré → 250 verts ; (2) `DiscLayout.StoredSectorSize` forcé à 2352 → 5 rouges dont
  `Mode1_2048_Track_In_A_Cue_Is_Stored_In_2048_Byte_Sectors` (+ 3 tests de disposition et le corpus), restauré → 250 verts. Chaque test MODE1 est donc cassé
  par la mutation qui le concerne (le test MODE1/2048 ne dépend pas du décalage, les deux tests bruts ne dépendent pas de la taille stockée).
  Limite documentée : le `.cue` est lu par `File.ReadAllText` (BOM honoré ; sans BOM, UTF-8), un nom de fichier dans une autre page de code peut ne pas correspondre.

---

## Phase 4 — ISO 9660 et attributs XA

### ✅ T4.1 — Générateur de disques de test, contre-vérifié

- Objectif : un générateur (projet de tests seulement) qui écrit un petit disque PS1 : descripteurs de volume, PVD avec
  `CD-XA001`, racine et sous-dossiers (dont un dossier sur plusieurs secteurs), enregistrements XA, un fichier Form 1,
  un fichier entrelacé avec secteurs Form 2 et sous-en-têtes, EDC/ECC de T1.2 ; en brut 2352 et en cuit 2048.
- Fichiers : `PsxDiscImage.Tests/Fixtures/SyntheticDiscBuilder.cs`, `PsxDiscImage.Tests/Fixtures/SyntheticDiscBuilderTests.cs`,
  `ai-agent/tasks/psx-disc-image/crosscheck_cooked.py`, `ai-agent/tasks/psx-disc-image/builder-crosscheck.md`.
- Sources : ECMA-119 (https://ecma-international.org/wp-content/uploads/ECMA-119_6th_edition_december_2025.pdf) ;
  `pcsx-redux/src/supportpsx/iso9660-lowlevel.h:59-101` (MIT).
- Étapes :
  1. Écrire le générateur et ses tests de forme.
  2. Contre-vérification indépendante, consignée dans `builder-crosscheck.md` :
     - image brute : la lire avec `ai-agent/tasks/psx-disc-image/probe_disc.py` (`python -I`), qui ne lit que le brut 2352 ;
     - image cuite : un petit script Python de l'annexe (`crosscheck_cooked.py`) vérifie que ses octets sont, secteur par
       secteur, les octets 24 à 2071 du secteur brut correspondant ; avec la contre-vérification de l'image brute, cela
       prouve l'image cuite sans lire son système de fichiers une seconde fois.
     Le lecteur C# n'existe pas encore : le générateur et le lecteur ne se valident pas l'un l'autre.
- Validation : build et tests ; la sortie de `probe_disc.py` liste les fichiers, attributs et comptes Form 1/Form 2
  attendus ; `crosscheck_cooked.py` conclut à l'égalité.
- Commit : `test(psx-disc-image): synthetic PS1 disc builder, cross-checked by the Python probe`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 264 réussis (250 existants + 14 nouveaux), 0 échec.
  Code : `PsxDiscImage.Tests/Fixtures/SyntheticDiscBuilder.cs` (`SyntheticDiscBuilder.Build()` → `SyntheticDisc` avec `RawImage()`,
  `CookedImage()`, `Entries`, `Sectors` ; modèle commun, sans aucun code de lecteur), tests dans `SyntheticDiscBuilderTests.cs`, qui écrivent
  à chaque exécution `<bin>/synthetic/synthetic-raw.bin` et `synthetic-cooked.iso` (147 secteurs, 345 744 et 301 056 octets).
  Contenu : système 0-15, PVD 16, terminateur 17, tables de chemin L 18 / M 19, racine 20, `/DATA` 21-23 (3 secteurs, 80 fichiers `N000..N079.DAT;1`
  et un sous-dossier `SUB`), `/MOVIE`, `ODD.BIN` (5000 octets), `SOUND.XA` (16 secteurs : 4 F1 / 12 F2, attributs 0x1555), `MOVIE/MOVIE.MOV`
  (20 secteurs : 4 F1 / 16 F2, 0x3D55), fichiers F1 0x0D55, dossiers 0x8D55, tailles ISO des fichiers entrelacés = secteurs × 2048.
  Contre-vérification (`builder-crosscheck.md`) : `python -I probe_disc.py` sur l'image brute liste exactement les fichiers, LBA, tailles, attributs XA,
  numéros de fichier et comptes F1/F2 prévus (126 secteurs couverts, 0 non couvert, `extra_su` vide = 14 octets XA) ; `python -I crosscheck_cooked.py`
  (nouveau) : « OK: all 147 cooked sectors equal bytes 24..2071 ». Aucun `__pycache__` créé (`-I`, vérifié par `find`).
  Preuve « échoue sans » : MSF d'en-tête décalé (`Msf.FromLba(lba + 1)`) → `Every_Raw_Sector_Is_Mode2_With_Sync_Msf_Equal_Subheaders_And_Valid_Edc_Ecc` rouge
  (1 échec sur 264) ; coupure de page des dossiers désactivée → 14 rouges (le générateur lève, aucun test ne survit) ; restauré → 264 verts.
  Écarts / choix : champs d'après ECMA-119 et l'ordre de `iso9660-lowlevel.h`, sans code adapté (donc pas de nouvelle notice) ; le numéro de fichier XA
  d'un fichier entrelacé est posé égal au numéro de fichier de ses sous-en-têtes (1 et 2), 0 pour les autres : choix du générateur, non mesuré sur le disque
  France (le probe ne contrôle que sa présence) ; zone système 0-15 en Form 1 vide. Le disque cuit fait 301 056 octets = 128 × 2352 (taille ambiguë du cas `CdImageReader`).

### ✅ T4.2 — Lecture du système de fichiers

- Objectif : descripteurs de volume de LBA 16 jusqu'au terminateur, PVD (taille du volume, taille de bloc, racine,
  marqueur `CD-XA001`), arbre complet sans limite de profondeur arbitraire (garde contre les boucles), noms sans `;n`
  avec la version gardée à part, dossiers sur plusieurs secteurs, enregistrements XA (attributs, numéro de fichier),
  recherche par chemin (`/` ou `\`, insensible à la casse) ; une entrée multi-extent (drapeau `0x80`) lève une erreur
  explicite, jamais un résultat silencieux.
- Fichiers : `PsxDiscImage/Iso9660/*.cs`, `PsxDiscImage.Tests/Iso9660/*Tests.cs`.
- Sources : ECMA-119 ; `iso9660-lowlevel.h` (MIT) ; libcdio `lib/iso9660/xa.c` (GPL, lu seulement, pour le sens des bits XA).
- Étapes : tests sur les disques du générateur (brut et cuit), puis code.
- Validation : build et tests.
- Commit : `feat(psx-disc-image): ISO 9660 directory tree with XA attributes`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 303 réussis (264 existants + 39 nouveaux), 0 échec.
  Code : `PsxDiscImage/Iso9660/Iso9660FileSystem.cs` (`Iso9660FileSystem.Read(DiscImage)`, `Volume`, `Root`, `Entries`, `Files`, `Find(path)`,
  `ImageLba`, `TrackStartLba`), `Iso9660Types.cs` (`IsoEntry`, `XaRecord` + aides de bits, `PrimaryVolumeDescriptor`, `Iso9660Exception`).
  Champs d'après ECMA-119 et l'ordre de `iso9660-lowlevel.h` ; aucun code adapté, donc pas de notice ; libcdio non consulté (les bits XA viennent du plan).
  Choix : le système de fichiers se lit sur la première piste de données ; les LBA ISO sont relatifs à `StartLba` de cette piste (0 sur tout disque local connu) ;
  parcours en largeur sans pile récursive (pas de limite de profondeur) ; garde de boucle = ensemble des extents de dossiers vus (racine comprise), un second passage
  sur le même extent (boucle ou extent partagé) est une erreur. Erreurs explicites (`Iso9660Exception`) : pas de piste de données, pas de CD001, terminateur absent
  (y compris jusqu'à la fin du disque), pas de PVD, taille de bloc ≠ 2048, enregistrement < 33 octets ou qui déborde du secteur, identifiant qui déborde,
  drapeau multi-extent 0x80, longueur d'attribut étendu ≠ 0 (non pris en charge, rien n'est deviné), taille de dossier 0, secteur illisible ou hors de la piste.
  Enregistrement XA : lu à 33 + longueur d'identifiant + 1 octet de remplissage si la longueur est paire ; absent (`Xa` = null) si l'enregistrement est trop court ou
  si « XA » manque aux octets 6-7. Champs LE seuls lus (les copies BE ne sont pas comparées) ; version « ;n » analysée seulement pour les fichiers ;
  un même chemin en plusieurs versions est listé plusieurs fois, `Find` rend la première.
  Preuves « échoue sans » : test multi-extent désactivé (`false &&`) → 2 rouges (`A_Multi_Extent_Entry_Is_An_Explicit_Error`, brut et cuit) ; octet de remplissage XA
  supprimé → 7 rouges ; restaurés → 303 verts. Le garde de boucle n'a pas été muté : sans lui le parcours ne se termine pas (boucle infinie), donc pas de preuve par mutation.
  Les corruptions se font en modifiant les octets du modèle du générateur dans les tests (aucun changement du générateur, ni de son contrôle Python). Limite de test :
  le PVD à `CD001` faux n'est testé qu'en brut (`DiscImage.Open` refuse déjà une image cuite sans `CD001`).
  Relecture de la session principale : les LBA relatifs à `StartLba` étaient un choix non établi pour une piste de données qui ne
  commence pas au LBA 0 ; ce cas lève désormais une `Iso9660Exception` explicite (« not supported »), toutes les images locales
  ayant leur piste de données au LBA 0. Test `A_Data_Track_That_Does_Not_Start_At_Lba_0_Is_Refused_Not_Guessed` ; 304 verts.

### ✅ T4.3 — Lecture des fichiers

- Objectif : flux de données utilisateur d'un fichier (2048 octets par secteur, coupé à la taille, positionnable) et flux
  de secteurs bruts (2352 octets par secteur, ⌈taille / 2048⌉ secteurs ; non disponible sur une image cuite, erreur
  explicite) ; énumération par secteur de la forme et du sous-en-tête pour les consommateurs Form 2.
- Fichiers : `PsxDiscImage/Iso9660/*Stream*.cs`, `PsxDiscImage.Tests/Iso9660/FileStreamTests.cs`.
- Étapes : tests (contenu exact, lecture partielle, `Seek`, fichier de taille non multiple de 2048, fichier Form 2), puis code.
- Validation : build et tests.
- Commit : `feat(psx-disc-image): user-data and raw-sector file streams`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 322 réussis (304 existants + 18 nouveaux), 0 échec.
  Code : `PsxDiscImage/Iso9660/IsoFileStreams.cs` ; `Iso9660FileSystem` devient `partial` (seul changement du fichier existant) et gagne
  `OpenUserData(IsoEntry)`, `OpenRawSectors(IsoEntry)` (NotSupportedException sur image cuite) et `EnumerateSectors(IsoEntry)` (`IsoFileSector(Index, ImageLba, Info)`,
  un seul tampon de 2352 octets, NotSupportedException sur image cuite). Aucun changement de `DiscImage`.
  Règle par secteur du flux de données (2048 octets, coupé à `Size`) : piste cuite -> secteur stocké entier (via `ReadUserData`) ; piste brute -> `ReadRawSector` puis `RawSector.Classify` :
  Mode 1 -> octets 16..2063 ; Mode 2 Form 1, Form 2 ou forme indéterminée -> octets 24..2071 ; sans synchro, mode inconnu, piste audio, secteur non stocké, LBA hors disque
  ou fichier tronqué -> `IOException` nommant le LBA (jamais de zéros). Flux brut : octets stockés non interprétés (un secteur sans synchro est rendu tel quel), non stocké -> IOException.
  Flux : lecture seule, `Seek` Begin/Current/End (position négative -> IOException), lecture au-delà de la fin -> 0, un secteur en cache ; ils ne possèdent pas le `DiscImage`
  (l'image doit leur survivre), non thread-safe (documenté).
  Tests (`PsxDiscImage.Tests/Iso9660/FileStreamTests.cs`) : contenu exact des 85 fichiers du disque synthétique (brut et cuit) contre le modèle, ODD.BIN 5000 octets, fichiers entrelacés
  identiques brut/cuit, lectures partielles aux frontières, Seek, fin de fichier, erreurs (sans synchro, mode inconnu, hors disque), forme indéterminée, Mode 1, flux brut = octets de l'image
  avec charge utile Form 2 de 2324 octets, flux brut refusé sur image cuite, énumération.
  Preuve « échoue sans » : décalage Mode 2 des données remplacé par 16 (au lieu de 24) -> 5 rouges sur 322 ; restauré -> 322 verts.
  Écarts : aucun. Choix : un répertoire est refusé (ArgumentException) ; l'extent d'un fichier n'est vérifié qu'à la lecture, pas à l'ouverture.

---

## Phase 5 — Acceptation sur les images réelles

### ✅ T5.1 — Oracles des images réelles

- Objectif : produire avec les scripts Python de l'annexe, indépendants du code C#, les faits attendus de chaque image
  locale, et les committer dans `PsxDiscImage.Tests/TestData/real-discs.json`.
- Fichiers : `ai-agent/tasks/psx-disc-image/oracle_real_discs.py`, `PsxDiscImage.Tests/TestData/real-discs.json`,
  `PsxDiscImage.Tests/TestData/real-disc-paths.example.json` (P5), `ai-agent/tasks/psx-disc-image/oracle-run.md`
  (commande, date, sortie résumée).
- Images : les 10 identifiants de P5, plus le dossier `alundra-fr-extracted` ; correspondance (racine `R` =
  `D:/development/repo/Alundra Remake`, `DL` = `C:/Users/casad/Downloads`) :
  `alundra-fr` → `R/Alundra (France)/Alundra (France).cue` ; `alundra-fr-patch` → `R/Alundra (France)/patch/Alundra (France).cue` ;
  `alundra-fr-extracted` → `R/Alundra (France)/Alundra (France)_extracted` ; `alundra-jp` → `R/Alundra (J) [SCPS-10035]/Alundra (Japan).cue` ;
  `alundra-v11` → `R/Alundra (v1.1)/Alundra (v1.1).cue` ; `alundra-us-v11` → `R/Alundra (USA) 1.1 extracted/Alundra (USA) (v1.1).cue` ;
  `alundra-es` → `DL/Alundra (Spain)/Alundra (Spain).cue` ;
  `ff7-us-d1` → `D:/development/repo/decomp/ff7-analyzer/data/Final Fantasy VII (USA) (Disc 1).cue` ;
  `pe-us-d1` → `D:/development/repo/decomp/parasite-eve-1/iso/disk-1/Parasite Eve (USA) (Disc 1).cue` ;
  `psx-tools-35` → `R/Programmer Tools CD [Library 3.5]/Image.cue` ;
  `psx-runtime-44` → `R/Programmer Tool - Runtime Library Version 4.4 (Japan)_DTL-S2350_redump/PlayStation Programmer Tool - Runtime Library Version 4.4 (Japan).cue`.
- Étapes :
  1. Étendre `probe_disc.py` en `oracle_real_discs.py` : par image, nombre de secteurs, pour la piste de données la
     table des fichiers (chemin, LBA, taille, attributs XA, numéro de fichier, comptes Form 1/Form 2, SHA-1 du flux de
     données utilisateur, SHA-1 du flux de secteurs bruts) ; et, pour chaque image, par forme (Form 1, Form 2), le
     nombre de secteurs de la piste de données dont l'EDC est bon, faux ou absent et, pour les Form 1, dont l'ECC P/Q
     est bon ou faux. L'EDC reprend `edc_count.py` ; l'ECC s'écrit d'après iec-60908b `edcecc.c` (MIT) ;
     `multiprocessing` de la bibliothèque standard, pas de paquet à installer.
     Le classement des secteurs est celui de T1.1, par image et par fichier : sans synchro, mode autre que 2, MODE2 dont
     les deux copies du sous-en-tête diffèrent (« non déterminé », non contrôlé), Form 1, Form 2 ; les secteurs dont le
     MSF d'en-tête diffère de LBA + 150 sont comptés à part, sans être reclassés (comme `edc_count.py` le fait déjà).
     `probe_disc.py`, qui tire la forme de la première copie seulement, est adapté à ce classement.
  2. Pour les deux disques multipistes, la table des pistes attendue se calcule à la main depuis le `.cue` et les tailles
     des fichiers ; le calcul est écrit dans `oracle-run.md`.
- Validation : le script tourne sur les 10 images en moins de 60 minutes ; pour la France, les 20 SHA-1 du flux de
  données égalent ceux de `Alundra (France)_extracted` (même vérification que `compare_extracted.py`) et les comptes
  EDC égalent ceux d'`edc_count.py` (233 910 Form 1 et 23 831 Form 2 bons). Si l'ECC de la France n'est pas bon sur
  tous ses secteurs Form 1, la tâche passe en ⚠️ avec la liste des LBA (le critère d'acceptation en dépend).
- Commit : `test(psx-disc-image): real disc oracles from the independent Python probe`
- Avancement (2026-11-07, agent d'écriture des scripts ; la tâche reste 🚧 : l'exécution complète est faite par la session principale) :
  `ai-agent/tasks/psx-disc-image/oracle_real_discs.py` (indépendant du C#, ECC vectorisé vérifié par `--selftest` contre un port octet par octet d'`edcecc.c`
  et contre `tables.c`), `PsxDiscImage.Tests/TestData/real-disc-paths.example.json` (11 identifiants), `ai-agent/tasks/psx-disc-image/oracle-run.md` (commandes,
  validation France, tables de pistes des deux disques multipistes calculées à la main). Validation France seule : 257 741 secteurs, 20 fichiers, 233 910 Form 1 et
  23 831 Form 2 tous à EDC bon, ECC bon sur les 233 910 Form 1, 0 indéterminé, 0 MSF faux, 20 SHA-1 égaux à `Alundra (France)_extracted`, 5,2 s. Reste : lancement
  complet des 10 images, `real-discs.json`, section « Exécution complète » d'`oracle-run.md`. Problème constaté : voir O4.
- Validation faite (2026-11-07, session principale) : image `alundra-fr-patch` absente du disque, retirée du fichier de chemins (O4,
  9 images). Lancement complet en 36,3 s, code de sortie 0, aucune erreur ISO ; `real-discs.json` 4 962 675 octets, SHA-1
  `a7a24822a76a13ba57027deb8d97480ef9a29fe4`, seulement des noms, des nombres et des empreintes (vérifié : chaînes hors SHA-1 = noms
  de fichiers et d'images). Sur les 9 images, aucun EDC ni ECC faux ; EDC Form 2 nul (« absent ») sur toute l'image japonaise
  (20 106) et les deux v1.1 (23 456 chacune) ; France : comptes identiques à `edc_count.py`, ECC bon sur les 233 910 Form 1,
  20 SHA-1 égaux au dossier extrait. Sept fichiers `.DA` des deux disques Programmer Tools ont leur étendue dans les pistes audio
  (attributs `0x4555`, bit CDDA) : pas d'empreinte, raison notée dans le JSON.

### ✅ T5.2 — Tests d'acceptation `RealDisc`

- Objectif : les tests `Category=RealDisc` (P5) comparent la bibliothèque à `real-discs.json` pour les 10 images,
  tous les comptes du classement de T5.1 compris (sans synchro, autre mode, non déterminé, Form 1, Form 2, MSF
  d'en-tête faux, et EDC/ECC bon/faux/absent/non contrôlé par forme ; égalité avec l'oracle, pas zéro : la provenance
  des images n'est pas vérifiée) ; pour la France, ils comparent octet par octet les 20 fichiers au dossier `alundra-fr-extracted`,
  lisent les 6 fichiers à secteurs Form 2 (`ARAN_XA.XA`, `ENDING.XA`, `MOVIE/ARAN_END.MOV`, `MOVIE/ARAN_OP.MOV`,
  `MOVIE/EURO_OP.MOV`, `MOVIE/MATRIX.MOV`) en secteurs bruts complets avec les comptes Form 1/Form 2 de l'oracle, et
  affirment en plus qu'**aucun** de ses secteurs Form 1 n'échoue au contrôle EDC/ECC (P9).
- Fichiers : `PsxDiscImage.Tests/RealDisc/*Tests.cs`.
- Étapes : écrire les tests, les lancer, corriger la bibliothèque si un écart apparaît (avec un test synthétique qui le
  reproduit). Un secteur réellement abîmé sur une image n'est jamais ajouté en exception sans accord : la tâche passe en
  ⚠️ avec la liste des LBA dans « Points ouverts » (O2).
- Validation : `--filter "Category=RealDisc"` vert avec `PSXDISCIMAGE_REALDISC_PATHS` renseignée ; sans la variable, ou
  avec un identifiant absent du fichier de chemins, ces tests échouent avec un message qui nomme ce qui manque.
- Commit : `test(psx-disc-image): acceptance on the local disc images`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 322 réussis, 0 échec (aucun test RealDisc dans ce lancement) ;
  avec `PSXDISCIMAGE_REALDISC_PATHS` = chemin absolu de `real-disc-paths.example.json`, `--filter "Category=RealDisc" --blame-hang-timeout 10m` :
  39 réussis, 0 échec, 1 min 5 s (9 images, O4). Aucun écart bibliothèque/oracle : aucune correction de la bibliothèque, O2 reste vide.
  Tests : `PsxDiscImage.Tests/RealDisc/` (`RealDiscSupport.cs` : oracle, résolution des chemins, accumulateur d'écarts, scan de la piste de données
  partagé ; `RealDiscImageTests.cs` : `RealDiscLayoutTests` (nombre total de secteurs, table des pistes : numéro, mode, index 00/01, longueur, taille stockée,
  prégap stocké, nom du fichier), `RealDiscSectorCountTests` (classement, MSF faux, EDC/ECC par forme et totaux, égalité avec l'oracle),
  `RealDiscFileSystemTests` (volume, dossiers, fichiers : chemin, version, LBA, taille, attributs XA, numéro de fichier) ; `RealDiscFileTests.cs` :
  `RealDiscFileTests` (par fichier : comptes via `EnumerateSectors`, SHA-1 du flux de données et du flux brut), `RealDiscFranceTests` (les 20 fichiers
  contre `alundra-fr-extracted` par SHA-1 et longueur, les 6 fichiers Form 2 lus en secteurs bruts complets avec les comptes de l'oracle, aucun Form 1
  en échec EDC/ECC)). Théories par identifiant lu dans `real-discs.json` (copié dans la sortie par le `.csproj`), trait `Category=RealDisc` sur chaque classe ;
  chaque écart est écrit `image: champ : oracle X, bibliothèque Y` (fichier nommé pour les fichiers).
  Pour les sept fichiers `.DA` (étendue dans les pistes audio, oracle sans empreinte) : le flux de données doit lever `IOException` (vérifié) ; ni comptes ni flux brut
  comparés, l'oracle ne classe ni ne hache rien hors de la piste de données. Le dossier extrait de la France contient 74 fichiers (sous-produits : PNG, JSON, `.idx`,
  `.STR`) : seuls les 20 fichiers de l'image sont comparés, tous présents.
  Preuves : (1) sans la variable, les 39 tests échouent avec « The environment variable PSXDISCIMAGE_REALDISC_PATHS is not set (needed for image "…") » ;
  avec un fichier de chemins sans plusieurs identifiants et avec un chemin inexistant : « The id "…" is missing from the paths file » / « The path of "alundra-jp" … does not exist »
  (7 + 1 échecs sur 9 pour la classe de disposition, l'image France passe) ; (2) attendu de l'oracle `form2.edc.absent` augmenté de 1 en mémoire (modification
  temporaire retirée) : échec par image, ex. « alundra-jp: data_track.check.form2.edc.absent: oracle 20107, library 20106 » ; restauré, 39 verts (second lancement complet : 1 min 5 s).

---

## Phase 6 — Documentation et clôture

### ✅ T6.1 — Documentation

- Objectif : `PsxDiscImage/README.md` (usage, API, formats couverts, limites, lancement des tests `RealDisc`),
  `PsxDiscImage/THIRD-PARTY-NOTICES.md` complet, ligne d'index dans `ai-agent/README.md` à jour.
- Validation : relecture ; chaque exemple de code du README compile (copié dans un test).
- Commit : `docs(psx-disc-image): README, third-party notices`
- Validation faite (2026-11-07) : `dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj` : 0 avertissement, 0 erreur ;
  `dotnet test … --filter "Category!=RealDisc" --blame-hang-timeout 5m` : 323 réussis (322 existants + 1 nouveau), 0 échec.
  `PsxDiscImage/README.md` (anglais) : formats lus, API par espace de noms, usage, règles par secteur, limites et refus, tests unitaires et `RealDisc`
  (`PSXDISCIMAGE_REALDISC_PATHS`, relance de l'oracle), licences. Chaque nom d'API cité a été relu dans le code. Les cinq extraits de code sont copiés tels quels dans
  `PsxDiscImage.Tests/ReadmeExamplesTests.cs`, qui les exécute sur le disque synthétique brut (`SyntheticDiscBuilder`) et vérifie leurs résultats contre le modèle
  du générateur (taille du fichier, nombre et octets de charge Form 2, données utilisateur du premier secteur, EDC/ECC). Un premier lancement a échoué sur une
  hypothèse fausse de mon test (le premier secteur de `SOUND.XA` est Form 2, donc 2324 octets et non 2048), corrigée dans le test seul.
  `THIRD-PARTY-NOTICES.md` : relecture du code (recherche de « adapted », « port », « copied », de noms de dépôts) : seuls iec-60908b (`EdcEcc.cs`) et cueparser
  (`CueSheetParser.cs`, `StrToLong.cs`, `DiscLayout.cs`, corpus de test) sont adaptés, tous deux déjà listés avec la notice MIT complète ; ajout d'une phrase qui dit que rien d'autre
  n'est adapté et que le code GPL n'a été que lu. `ai-agent/README.md` : colonne « Reste à faire » mise à jour (T6.2, O3, O4).
  Fait à connaître : `Msf.cs`, `RawSector.cs`, `SectorSizes.cs`, `XaSubHeader.cs` citent `iec-60908b.h` de pcsx-redux (MIT) comme source des constantes, sans code recopié : pas de notice ajoutée.

### ✅ T6.2 — Vérification indépendante et rapport

- Objectif : un `verifier` frais reçoit le critère d'acceptation et le diff du chantier, relance build, tests unitaires
  et tests `RealDisc`, et rend CONFIRMED, REFUTED ou INCONCLUSIVE ; chaque constat est classé (corrigé, différé avec
  raison, rejeté avec preuve) ; rapport de fin ; le plan passe dans `ai-agent/tasks/archive/` et l'index est mis à jour.
- Validation : verdict CONFIRMED.
- Commit : `docs(plan): psx-disc-image closed`
- Validation faite (2026-11-07, session principale) : trois `verifier` frais en parallèle sur `3733362e..7ab84b21`, chacun
  sous un angle (reproduction de l'acceptation, recherche adverse de défauts, conformité au plan) : **CONFIRMED** trois fois.
  Chacun a relancé build (0 avertissement, 0 erreur), tests unitaires (323 verts) et tests `RealDisc` (39 verts, 48 s à 1 min 7 s).
  Recalculs hors du C# : SHA-1 de `/DATA/SOUND.BIN` et d'`ENDING.XA` égaux au dossier extrait et à l'oracle, comptes Form 1/Form 2
  et SHA-1 brut des six fichiers Form 2 égaux à l'oracle ; 52 sondes adverses sur images synthétiques (cue multi-FILE avec
  PREGAP et INDEX 00, coupe de début de FILE, MODE1/2048, image cuite de 128 × 2352 octets, dernier secteur partiel, `Seek`,
  enregistrement de dossier finissant à l'octet 2048, EDC/ECC Form 1 et Form 2) sans défaut ; corpus et licences conformes,
  aucun contenu du disque dans le dépôt, rien hors périmètre.
  Constats classés (aucun ne réfute) :
  - P3, différé : le texte écrit avant O4 parle encore de « 10 images » (critère d'acceptation, P5, T5.1, T5.2,
    `oracle-run.md`) ; l'acceptation a porté sur **9 images** (O4). Non réécrit après le verdict pour ne pas changer le
    candidat vérifié.
  - P4, différé : un nom ISO à extension vide garde son point (`README.;1` → `README.`), donc `Find("README")` rend null ;
    aucun disque du jeu d'essai n'est touché (`Iso9660FileSystem.cs:284-296`).
  - P4, différé : un EDC Form 2 stocké à 0 est « absent » même si le calcul valait 0 (probabilité 2^-32 par secteur), même
    convention que l'oracle (`EdcEcc.cs:79-81`).
  - P4, différé : dans le test, les comptes ECC bon/faux de `TrackScan` portent sur tous les secteurs, pas seulement les Form 1 ;
    sans effet tant qu'aucun disque n'a de secteur Mode 1 (`RealDiscSupport.cs:207-213`).
  - P4, rejeté : échecs de `--no-build` et de verrou de `bin/` vus par deux vérificateurs, dus à l'ordre de leurs commandes et à
    un autre processus dotnet ; les commandes du plan passent.
  Écart à l'objectif : le plan reste dans `ai-agent/tasks/` au lieu d'`archive/`, car O3 et O4 attendent la réponse de
  l'auteur et les ADR-0136/0137 citent ce chemin ; l'archivage se fera après leurs réponses.
  Mise à jour du 2026-11-07, après les réponses de l'auteur (O3 corrigé, O4 fermé) : le plan reste à sa place, marqué clos
  dans l'index, car 28 références (code, tests, README, ADR-0136/0137) citent `ai-agent/tasks/psx-disc-image*` et le
  déplacer les casserait.

---

## Points ouverts

À trancher pendant l'exécution, ou à remonter en ⚠️ Blocked si la réponse manque.

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | Les écarts entre notre disposition et un `.gold` du corpus autres que ceux de P3 | T2.1, T2.2 |
| O2 | Une image locale qui ne suit pas l'oracle pour une raison extérieure à la bibliothèque (image abîmée, format inattendu) | T5.2 |
| O3 | Défaut de cueparser reproduit selon P3 (non bloquant, à trancher par l'auteur) : un `REM` seul sur sa ligne, terminé par un LF sans CR, avale la ligne suivante, car `inRem` est posé après la fin de ligne déjà consommée (`cueparser.c:248-253` et `:292-293`, vérifié par la session principale). Avec CRLF, rien n'est avalé. Le corriger serait un second écart à cueparser : il faut l'accord de l'auteur (P3). **Fermé le 2026-11-07 : l'auteur a choisi de corriger le défaut** (second écart voulu à cueparser, en plus de MODE1/2048) ; un `REM` terminé par sa fin de ligne n'avale plus rien (`CueSheetParser.cs`, après la boucle de répartition), trois tests (LF, ligne suivante analysée, CRLF et CR seul) échouent sans la correction ; aucune feuille du corpus n'a de `REM` seul, aucun résultat du corpus ne change ; 325 tests unitaires et 39 `RealDisc` verts. | T2.1 |
| O4 | `D:/development/repo/Alundra Remake/Alundra (France)/patch/Alundra (France).cue` (id `alundra-fr-patch`) n'existe plus à la date du 2026-11-07 (le dossier `Alundra (France)` ne contient que `Alundra (France).bin/.cue` et `_extracted`, modifié le 2026-11-07 08:05). Le script échouera sur cet identifiant. Déplacé ? supprimé ? Nouveau chemin, ou écarter l'image (9 images, P5 et T5.2 à ajuster) ? **Arbitrage provisoire de la session principale (mode AUTO, 2026-11-07)** : vérifié (`ls`, `fd` sous `Alundra Remake` : ni le dossier `patch`, ni `Alundra (France) patch.bin`, présents le matin, n'existent plus) ; l'image est retirée de `real-disc-paths.example.json` et l'acceptation porte sur **9 images** ; aucune autre image ne remplace celle-ci. Pour la réintégrer : ajouter son identifiant et son chemin au fichier de chemins, relancer l'oracle et les tests `RealDisc`. Question laissée à l'auteur. **Fermé le 2026-11-07 : réponse de l'auteur, « c'était un test et non le jeu original » ; l'image est oubliée, l'acceptation sur 9 images est définitive.** | T5.1, T5.2 |

## Hors périmètre

- L'étape 2 (`alundra-project-generator`) : son propre plan, après la clôture de celle-ci.
- CHD, ECM, PBP, CCD/IMG/SUB, MDS/MDF, TOC cdrdao ; Joliet, Rock Ridge, UDF ; multisession.
- Écriture ou modification d'image, correction ECC.
- Décodage des pistes audio, de l'ADPCM XA et des films STR (déjà dans `alundra-datas-analyser/AlundraTools/PsxSdk`).
- Toute modification de l'analyseur ou du convertisseur actuel (P6).
- Paquet NuGet, publication du projet ailleurs que dans ce dépôt.
