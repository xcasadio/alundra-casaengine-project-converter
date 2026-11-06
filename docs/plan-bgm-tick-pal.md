# Plan — Musiques : rendre les BGM au tic PAL du binaire (transcription corrigée)

**État** : **exécuté le 2026-11-06 en mode AUTO** (approuvé par l'auteur le même jour, « Oui, en AUTO ») ; toutes les tâches ✅, dont T3.3 (écoute validée par l'auteur le même jour) ; verifier frais : CONFIRMED. Rien n'est poussé ni fusionné. Proposé le même jour. Une première relecture fraîche a rendu REVISE avec quatre blocages : tests sur données réelles sans sort, test D4 de la DLL, inertie de `bgm.json`, base de T1.1. Tous sont corrigés. La relecture de clôture les a confirmés et a relevé un blocage d'unité sur la première note (tics contre échantillons, règle de `FirstAudibleFrame`) ; il est corrigé (T1.2 étape 4, deux lignes séparées en T2.2). La relecture finale rend **READY**.
**Naissance** : l'analyse de deux portages tiers d'Alundra (2026-11-06). La recomp `alundra-recomp-main` n'extrait rien. En revanche, ses captures d'exécution et le binaire France tranchent le point resté ouvert dans `docs/plan-e19-loop-annexe/disc/notes.md` §1.4 et §7 : le séquenceur PAL tourne à 50, pas à 60. L'extracteur tiers « Alundra PC », basé sur le disque US, rend la musique avec le vrai code du jeu ; il sert ici de témoin.
**Demande de l'auteur** : « Oui, écrire le plan » (rendre les musiques comme le binaire PAL), puis « fait Corriger la transcription » (2026-11-06) : on corrige la transcription C# de l'analyseur, on ne rend pas par le code machine du jeu.
**Modèle** : sections du modèle du skill `plan`. Le dépôt parent n'a ni `AGENTS.md` ni `ai-agent/` ; ses plans vivent dans `docs/plan-*.md`, celui-ci aussi.
**Annexe** : `docs/plan-bgm-tick-pal-annexe/` (modèle indépendant du séquenceur, notes et preuves des tâches).
**Mode d'exécution** : AUTO (auteur, 2026-11-06) : ni push ni fusion, arrêt sur toute décision qui revient à l'auteur.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

## Objectif

Les WAV de musique exportés suivent la cadence du séquenceur du binaire PAL français : taux 50 dans le calcul du tempo, un tic par VBlank PAL, et le nombre réel d'échantillons de sortie par tic. Les points de boucle (`LoopStartSample`), les longueurs de fichier et le manifeste en découlent. Le jeu de l'analyseur (AlundraGame) garde sa cadence de 60 Hz. Le code de la DLL ne change pas : elle ne lit que `loop_start_sample`. Seul un test de la DLL sur l'export réel (D4) change de valeur attendue.

Ce que le chantier ne livre pas est dans « Hors périmètre ».

## État vérifié du dépôt (2026-11-06)

Base : `main` `86326f55` (moteur `92d8e847`, analyseur `ec80ab1`, `git ls-tree main`). Branche `chantier/bgm-tick-pal` créée depuis `main`, dans le worktree `.claude/worktrees/bgm-tick-pal`. Le checkout principal est sur `chantier/theme3-moteur-script`, où une autre session committe (`6a1e9e55`, arrivé pendant cette rédaction) : ce chantier n'y touche pas.

**Binaire France** (`ALUN_CD.EXE`, texte en `0x80020000`, décalage de fichier `0x800`), mots relus en session principale :
- `0x8004859C` `0C023B23` `jal 0x8008EC8C`, délai `0x800485A0` `24040004` (`a0 = 4`) : `SsSetTickMode(4)`, seul appel.
- Table de saut `0x8002AAC0` = `0x8008ED1C` (cas 4) ; `0x8008ED1C` `34030032` puis `0x8008ED24` `AC236CE0` : le taux `0x801F6CE0` reçoit 50.
- `0x8008ED2C` `1082000B` (mode vidéo PAL) puis `0x8008ED30` `34020005` et `0x8008ED60` `AC229774` : le mode de tic `0x800C9774` reçoit 5 (tic sur la VBlank).
- `0x8008E008` `3402003C` et `0x8008E010` `AC226CE0` : la valeur par défaut 60, écrite par `SsInit` avant.
- Contre-vérifiés par deux relecteurs indépendants : `SetVideoMode(1)` en `0x80081694` avant le main du jeu ; `SsInit` (`0x8002C02C`) avant la mise en route du son (`0x8002C240`) ; aucun autre écrivain du taux ; le second `SsStart` (`0x800486DC`) installe le rappel VBlank `0x8008E084` qui appelle le tic `0x8008E3D8`. La libsnd de psyz (`D:/development/repo/psyz/decomp/src/libsnd/sstick.c`) fait de même : cas 4, `VBLANK_MINUS = 50`, puis `SS_TICKVSYNC` en PAL.
- Exécution réelle : les captures de la recomp (`alundra-recomp-main/bin/.../overlay_captures.json.d/07681F50E45EDA4A.json`, partie PAL sur le disque espagnol) montrent `0x8008ED1C`-`0x8008ED30` et `0x8008ED5C`-`0x8008ED68` exécutés, mais pas `0x8008ED34`-`0x8008ED58`. Le `ALUN_CD.EXE` espagnol est identique octet pour octet au français.

**Analyseur** (`alundra-datas-analyser/AlundraTools`) :
- `AlundraEngine/Sound/SoundManager.cs:782-800` : `FUN_8008ec8c` force `0x3C` pour le mode 4 (commentaire `PARTIAL`, « The desktop runtime currently ticks at 60Hz »).
- `SoundManager.cs:365-366` : `InitializeSoundSystem` appelle `FUN_8008ec8c(4)` puis `FUN_8008df4c()`. Ce second appel réécrit `0x3C` (`:809`), alors que le binaire fait l'inverse. Corriger `FUN_8008ec8c` seul ne suffit donc pas.
- Le taux entre dans le tempo : `SoundManager.cs:1597`, `:2825`, `:3429`. `AdvanceSoundFrame` (`:2953`) appelle `FUN_8008a718`, puis le tic `FUN_8008e3d8`.
- `AlundraDataExtractor/Program.cs` : la cadence est en dur à 60. `:188-189` (`maxSeconds` 480, `× 60`), `:246-247` (`Frames / 60.0`, `LoopStartFrame × 44100 / 60`), `:287-292` (`samplesPerFrame = 44100 / 60`, grâce `5 × 60`, traîne `60`), `:391` et `:420-436` (fondu d'un tic). Les sous-commandes `--trace-bgm` (`:680`), `--verify-bgm` (`:726-742`) et `--render-bgm` (`:806-834`) font de même. `:145` connaît déjà l'image par seconde PAL/US pour les cartes (`psxFramesPerSecond`).
- `AlundraEngine/Sound/SoundBin.cs` : enveloppe approchée calée sur 60 (`:1448`, `:1626`, `:1666`, `:1732`, `:1912`).
- `AlundraEngine/Sound/SpuMixerSoundPlaybackBackend.cs:209-260` : `RenderSamples(buffer, n)` accepte un nombre d'échantillons quelconque. La phase de la réverbération (`_reverbTickToggle`) est un champ conservé d'un appel à l'autre, donc un tic de longueur impaire ne la casse pas.
- Jeu de l'analyseur : `AlundraGame/MonoGameSoundPlaybackBackend.cs:20` (`BufferFrames = 735`), `AlundraGame.cs:155-157`, `AlundraEngine/GameEngine.cs:156-162` : le tic à 60 Hz est fourni par le thread audio.
- Aucun projet de test pour l'extracteur (seulement `MGUI.Tests`).

**Convertisseur et DLL** :
- Tests du convertisseur sur données réelles. Ils lisent `data-extracted/` et les annexes, sortent tôt s'il en manque une, et écrivent « executed » pour chaque cas exécuté.
  - `BgmLoopAtMarkerTests.cs` (`735` en `:21`) :
    - `LoopingTrack_RecordsItsLoopStartAndEndsAtTheSecondJump` : table J1/J2 `:34-47`, `LoopStartSample = J1 × 735` en `:100`.
    - `OneShotTrack_HasNoLoopStartAndKeepsItsReleaseTail` : `Frames` des 7 pistes jouées une fois, `:51`.
    - `WavLength_IsTheHeaderPlusFramesTimesTheFrameSize` : `44 + Frames × 2940`.
    - `LoopingTrack_LastFrameEqualsTheFrameBeforeTheLoopStart` : `LoopStartSample` lu dans `docs/plan-e19-loop-annexe/data/oracle_sha256.tsv`, `:148-162`.
    - `Track_StartsWithTheX2RenderByteForByte` : préfixe X2, `TodayFrames`/`TodayDataSHA256` du même fichier, `:164-180`.
    - `BgmJson_IsTheOracleByteForByte` : SHA-256 de `bgm.json` en dur, `:182-195`.
  - `BgmFreshSoundSystemTests.cs` (`735` en `:29`) :
    - table `DriverFirstNoteFrames` en tics à 60 (`:34-41`), utilisée par `FirstAudibleFrame_IsNotBeforeTheDriversFirstNote` et `Samples_BeforeTheDriversFirstNote_AreAllZero` ;
    - `Track25_IsSilentBeforeItsFirstNote` : `36 × 735` échantillons, `:60-73` ;
    - `SilentTrack44_IsNeitherWrittenNorListed` ;
    - `Frames_PerTrack_MatchTheAnnex` : colonne `Frames` d'`oracle_sha256.tsv`, `:123-139` ;
    - `Track1_StartsWithTheX2RenderByteForByte` : `:141-155` ;
    - `Track_IsByteIdenticalToTheFreshSoundSystemRender` : SHA de chaque WAV, `:157-172`.
- `AudioWriterTests.cs:228-271` et `SoundManifestReaderTests.cs:87-165` : leurs valeurs `7272` et `5344920` sont des fixtures synthétiques, sans lien avec les données réelles ; elles restent. `Readers/SoundManifestReader.cs`, `Writers/AudioWriter.cs`.
- `Alundra/Audio/BgmPlayer.cs:420-421` et `:454` : la DLL ne lit que `loop_start_sample`.
- Tests de la DLL sur l'export réel :
  - `Alundra.Tests/Audio/MusicPlayerTests.cs:620-649` (`D4_TheRealExport_GivesTrack25ItsLoopPoint`) lit `<alundra-project>/Musics/bgm-manifest.json`, en remontant depuis le dossier des binaires, donc dans la copie du worktree. Il vérifie deux fois `5344920` (`7272 × 735`).
  - `Alundra.Tests/Transitions/WarpDepartureTests.cs:900-904` ne lit que l'`asset_id` de la piste 25, tiré du nom de fichier ; il est inchangé.
- `docs/formats/audio-manifests.md` : `loop_start_sample` = `loop_start_frame` × 735. ADR-0051 : flux avec point de boucle.
- `data-extracted/` (4,0 Go, dont `sound/bgm` 1,3 Go) et `alundra-project/` (1,9 Go) sont ignorés par git. Disque D : 48 Go libres.

**Oracles disponibles** :
- `docs/plan-bgm-tick-pal-annexe/model/seqmodel.py` reproduit `docs/plan-e19-loop-annexe/disc/loops.tsv` à R = 60 sur les 46 pistes. Rejoué en session principale : sortie identique à `model60.jsonl`.
- `docs/plan-e19-loop-annexe/disc/loopmodel.py` ne tourne plus : il importe `recipe-1005/ding-verify/v_seq.py`, absent du dépôt.
- Alundra PC (`C:/Users/casad/Downloads/Alundra.PC/Alundra PC/assets/audio/music_game/index.json`, vrai code US, R = 60) : les tics J1/J2 ou de fin égalent `loops.tsv` sur 45 pistes sur 46. La piste 14 donne 14551/27202 contre 14552/27204 dans l'analyseur ; la valeur 14551/27202 est celle que le binaire donnait déjà (`docs/plan-e19-loop-annexe/data/notes.md` §6).
- Le `SOUND.BIN` US a l'empreinte SHA-256 `dad81faa…`, la même que le français.

**Fichiers préexistants non suivis du checkout principal**, à ne jamais indexer : `alundra-recomp-main/`, `docs/plan-e19-sm-annexe/sm4b/t3/`, `tools/Convert-All-AlundraSaves.ps1`, `tools/Convert-AlundraSave.ps1`, `tools/Saves/renommages-2026-10-22.tsv`, `tools/dll-structure/__pycache__/`.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Les BGM exportées suivent la cadence du séquenceur du binaire PAL : taux 50 (`SsSetTickMode(4)`), un tic par VBlank PAL. On corrige la transcription C# de l'analyseur, sans rendu par le code machine (auteur, 2026-11-06). |
| D2 | La fréquence du tic est la fréquence PAL réelle, mesurée, et non 50 Hz pile. L'auteur peut confirmer la mesure dans PCSX-Redux ou Ghidra (2026-11-06). |
| D3 | Périmètre : l'extracteur seul. Le jeu de l'analyseur garde son tic à 60 Hz et sa musique actuelle (2026-11-06). |
| D4 | Les constantes d'enveloppe de l'extracteur suivent la fréquence du tic ; les durées d'enveloppe en secondes restent celles d'aujourd'hui (2026-11-06). |
| D5 | Champ additif : `TickRate` (Hz) dans `bgm.json`, `tick_rate` dans `Musics/bgm-manifest.json`. `LoopStartFrame` et `Frames` comptent des tics de cette fréquence (2026-11-06). |
| D6 | f = **49,761 Hz** (49761/1000), valeur psx-spx du PAL non entrelacé sur console PAL, recoupée par la note de nocash. Pas de mesure PCSX-Redux : il cadence le PAL à 50 Hz pile par construction (auteur, 2026-11-06, question de T0.1). |

Decisions: see ADR-0133.

## Points à valider (propositions de l'agent)

| Réf | Proposition |
|---|---|
| P1 | Grille d'échantillons : le tic n commence à `start(n) = floor(n × 44100 / f)`, et chaque tic rend `start(n+1) − start(n)` échantillons. On a alors `LoopStartSample = start(J1)`, un fichier `[0, start(J2))` et `DurationSeconds = start(J2) / 44100` (pour une piste jouée une fois : `start` de la fin de traîne). C'est la méthode d'Alundra PC (accumulateur, partie entière), qui reste comparable. |
| P2 | Deux profils de cadence fournis par l'hôte du moteur son. **Bureau 60** (défaut, jeu de l'analyseur) : `FUN_8008ec8c` garde le 60 forcé, comme adaptation documentée. **PAL binaire** (extracteur) : `FUN_8008ec8c` suit le binaire (taux `0x32`, mode 5) et l'hôte tique à f. Les noms se choisissent à l'exécution. |
| P3 | L'ordre d'initialisation suit le binaire dans les deux profils (`FUN_8008df4c` avant `FUN_8008ec8c`), à condition que le rendu au profil Bureau 60 reste identique au bit près. Sinon, ⚠️ et question à l'auteur. |
| P4 | Une option `--tick pal\|desktop60` pour l'export, `--extract-bgm` et les sous-commandes BGM, avec PAL par défaut à partir de T1.2. Le profil 60 reste disponible pour prouver que le changement est inerte. Au profil Bureau 60, `TickRate` n'est **pas écrit** : `bgm.json` y reste identique au bit près à l'état de départ, et l'absence du champ garde son sens actuel (tic à 60, 735 échantillons). |
| P5 | Nouvelle sous-commande `--extract-bgm <gamePath> <extractionPath>` (comme `--extract-sfx`), ajoutée dès T1.1. Elle ne rend que `sound/bgm/` et `sound/bgm.json`, par la même fonction que l'export complet. On évite ainsi une réextraction de 4 Go et on ne touche à rien d'autre. |
| P9 | Une seule capture faite après les données : en T3.1, après deux rendus identiques, les empreintes (SHA-256 des 45 WAV et de `bgm.json`) et les `Frames` des pistes jouées une fois, que rien ne permet de prédire, vont dans `docs/plan-bgm-tick-pal-annexe/oracle_sha256_pal.tsv`. Tout le reste des valeurs attendues est prédit en T0.2, avant la réextraction. Les gardes de préfixe X2 sont retirées avec leur raison : le rendu X2 est un rendu à 60 Hz, il n'a pas d'équivalent PAL, et les octets de chaque piste restent gardés par la nouvelle table d'empreintes. |
| P6 | Exécution dans le worktree, avec des copies locales de `data-extracted/` et d'`alundra-project/`. Le checkout principal n'est pas touché ; le rafraîchir après fusion reste la décision de l'auteur. |
| P7 | Oracle écrit avant la réextraction : J1, J2, fin et première note en tics à R = 50 (modèle de l'annexe), plus les échantillons par P1 avec f de T0.1. Ce qu'on ne peut pas prédire suit P9. |
| P8 | Recette à l'oreille : pistes 25 (carte 389), 16 (137 cartes), 35 (plus grand décalage d'après le modèle) et 42 (jouée une fois). |

## Règles d'exécution pour l'agent

- **Branche dédiée `chantier/bgm-tick-pal`**, dans le parent (worktree `.claude/worktrees/bgm-tick-pal`) et dans l'analyseur (depuis son `master` `ec80ab1`). Ne jamais committer sur `main`.
- **Une seule tâche à la fois.** Avant de commencer une tâche, remplacer son icône `⏳` par `🚧`. À la fin, lancer la validation indiquée, remplacer l'icône par `✅`, `🧪` ou `⚠️`, ajouter une courte note de validation sous la tâche, puis **créer un commit dédié** qui inclut la mise à jour de ce fichier.
- **Un commit par tâche**, atomique et compilable, message en anglais au format `type(area): summary`, avec un chemin Windows pour `git -C`, jamais `cd /d/...`. Les commits de l'analyseur se font dans son dépôt ; le pointeur du sous-module avance dans le parent en T3.4.
- **Ne jamais pousser** ni fusionner : c'est la décision de l'auteur.
- **Ne rien inventer** : toute API, tout fichier, toute règle utilisée existe dans le dépôt, vient d'une réponse de l'auteur ou d'une doc officielle citée (URL). Sinon, passer la tâche en ⚠️ Blocked, écrire la question dans « Points ouverts », et **s'arrêter**.
- **Le binaire France tranche** sur la décompilation ; tout fait d'Alundra PC est US et ne sert que de témoin. Ne copier aucun code d'Alundra PC ni de PSXRecomp (licence inconnue pour l'un, PolyForm Noncommercial pour l'autre) et n'exécuter aucun de leurs binaires.
- **Build obligatoire** avant ✅ dès que du code est touché. **Tests** avec `--blame-hang-timeout 60s`. Ne jamais lancer un export pendant qu'une suite de tests tourne.
- **Ne jamais indexer** les fichiers préexistants listés plus haut : `git add` fichier par fichier, jamais `git add -A` ni `git add .`.
- `robocopy` se lance depuis PowerShell (Git Bash casse les chemins avec espaces), en `/E`, jamais `/MIR`.
- **Langue** : ce plan en français ; code, messages de commit, docs de `docs/` et ADR en anglais.

## Légende des statuts

- ⏳ Todo : pas encore commencé.
- 🚧 In progress : en cours de modification locale.
- 🧪 Needs testing : code écrit, validation incomplète ou en attente.
- ✅ Done : code validé, build/tests OK, commit effectué.
- ⚠️ Blocked : bloqué par une erreur non résolue ou une décision manquante.

## Validation globale

- Builds : `dotnet build alundra-datas-analyser/AlundraTools/AlundraEngine/AlundraEngine.csproj` et `dotnet build alundra-datas-analyser/AlundraTools/AlundraDataExtractor/AlundraDataExtractor.csproj` (Debug et Release) ; `Alundra.sln` doit garder les mêmes erreurs préexistantes que celles relevées en T0.3. Côté parent : `dotnet build alundra-casaengine-project-converter.slnx`, 0 erreur.
- Tests : `dotnet test alundra-casaengine-project-converter.Tests/alundra-casaengine-project-converter.Tests.csproj --blame-hang-timeout 60s` et `dotnet test Alundra.Tests/Alundra.Tests.csproj --blame-hang-timeout 60s`, tous verts, D4 compris. Les nombres de cas « executed » des tests BGM sur données réelles sont relevés : aucun ne sort tôt.
- Inertie (une seule comparaison, la même en T1.1, en T1.2 et ici) : `AlundraDataExtractor --extract-bgm <gamePath> <dossier>`, au profil Bureau 60 (par défaut en T1.1, `--tick desktop60` à partir de T1.2), donne des `sound/bgm/*.wav` et un `sound/bgm.json` identiques au bit près à la base B0 relevée en T0.3. `TickRate` n'est pas écrit à ce profil (P4).
- Oracle : au profil PAL, J1/J2 et `LoopStartSample = start(J1)` sur 38 pistes, et le tic de fin des 7 pistes jouées une fois, égalent `oracle-pal.tsv` (T0.2) ; deux rendus identiques.
- Export : `report.json` à 0 erreur ; le diff du manifeste se limite à `Musics/*.wav`, `Musics/bgm-manifest.json` et `report.json` ; un double export est inclus dans `{report.json}`.
- Recette : l'oreille de l'auteur (P8).
- Revue : un `verifier` frais avant la clôture (changement de données exportées).

---

## Phase 0 — Mesures, oracle et état de départ (sans code de production)

### ✅ T0.1 — Mesurer la fréquence réelle du tic PAL

- Objectif : f, la fréquence de la VBlank PAL dans le mode d'affichage d'Alundra, avec deux sources concordantes (D2).
- Sources : `ALUN_CD.EXE` France ; la documentation psx-spx (https://psx-spx.consoledev.net/, section des temps du GPU, citée avec l'URL exacte de la section) ; PCSX-Redux lancé par l'auteur.
- Étapes :
  1. Lire dans le binaire le mode d'affichage qu'Alundra envoie au GPU (commande GP1(08h), ou l'appel libgpu qui la construit) : PAL, entrelacé ou non, nombre de lignes. Relever adresses et mots.
  2. Calculer f à partir de la doc pour ce mode : horloge vidéo / (cycles par ligne × lignes par image), la même formule qu'Alundra PC utilise en NTSC (`sndvm.c`). Écrire la valeur exacte (fraction) et sa décimale.
  3. Demander à l'auteur une mesure dans PCSX-Redux, par exemple un point d'arrêt d'exécution sur le tic `0x8008E3D8` sur une carte, avec le compteur de cycles CPU relevé sur au moins 100 passages ; alors f = horloge CPU / cycles moyens par tic, l'horloge CPU étant citée depuis psx-spx.
  4. Écrire `docs/plan-bgm-tick-pal-annexe/t0.1-pal-rate.md` : les trois relevés, la valeur retenue et l'écart.
- Validation : la doc (étape 2) et la mesure (étape 3) concordent à 0,05 % près, et le mode lu à l'étape 1 est celui utilisé à l'étape 2. Sinon, ⚠️ Blocked avec la question « quelle valeur retenir » (O1).
- Commit : `docs(plan): BGM PAL tick T0.1, the measured PAL VBlank rate of the music sequencer`
- **Note de validation (2026-11-06)** : étape 1, `PutDispEnv` est en `0x80085518` ; la capture PAL de la recomp exécute le bit PAL (`0x800858C4`) mais jamais l'entrelacement (`0x800858EC`) ni les 480 lignes (`0x80085970`) : PAL non entrelacé, 314 lignes. Étape 2, psx-spx donne 49,761 Hz ; nocash donne environ 49,76 Hz (49,7646) ; écart 0,0072 %. Étape 3 remplacée : PCSX-Redux fixe la VBlank PAL à 50 Hz (`FrameRate[] = {60, 50}`), soit environ 50,006 Hz, hors tolérance par construction. L'auteur a retenu 49,761 Hz (D6). Détail et scripts : `docs/plan-bgm-tick-pal-annexe/t0.1-pal-rate.md` et `t0.1/`.

### ✅ T0.2 — Oracle prédictif à R = 50

- Objectif : les valeurs attendues de `bgm.json`, écrites avant toute réextraction (P7).
- Sources : `docs/plan-bgm-tick-pal-annexe/model/seqmodel.py`, `docs/plan-e19-loop-annexe/disc/loops.tsv`, f de T0.1.
- Étapes :
  1. Rejouer `python -I seqmodel.py 60` : 46 pistes identiques à `loops.tsv` (38 boucles sur LS, J1 et J2 ; 8 pistes jouées une fois sur la fin).
  2. Ajouter au modèle le tic de la première note. À R = 60, il doit égaler la table `DriverFirstNoteFrames` de `BgmFreshSoundSystemTests.cs:34-41` (43 pistes) ; sinon, ⚠️ (la valeur PAL de ces tests n'aurait plus de source prédite).
  3. Lancer le modèle à R = 50 : LS, J1, J2, fin et première note, en tics, pour les 46 pistes.
  4. Avec P1 et f, calculer `LoopStartFrame`, `LoopStartSample = start(J1)`, `Frames = J2`, `TickRate`, la taille WAV attendue (`44 + 4 × start(J2)`) et la longueur du dernier tic (`start(J2) − start(J2 − 1)`) des 38 pistes qui bouclent. Calculer aussi `start(première note)` des 43 pistes et la valeur attendue du test D4 de la DLL (`start(J1)` de la piste 25). Pour les 7 pistes jouées une fois, seul le tic de fin est prédit ; leur `Frames` dépend de la traîne rendue (P9).
  5. Écrire `docs/plan-bgm-tick-pal-annexe/oracle-pal.tsv` et le script qui le produit.
- Validation : étapes 1 et 2 à 46/46 et 43/43 ; table complète ; script relancé deux fois avec une sortie identique.
- Commit : `docs(plan): BGM PAL tick T0.2, the predicted loop ticks and samples at rate 50`
- **Note de validation (2026-11-06)** : `python -I oracle_pal.py` (annexe). À R = 60 : 38 boucles et 8 pistes jouées une fois égales à `loops.tsv` (46/46) ; première note égale à `DriverFirstNoteFrames` (43/43) et à la colonne `first_note_frame` de `loops.tsv` (46/46). À R = 50 : `oracle-pal.tsv` (38 boucles, 8 pistes jouées une fois dont la 44 muette), grille `start(n) = floor(n × 44100000 / 49761)`. Deux exécutions, sortie identique. Valeur D4 prédite : `start(J1)` de la piste 25 = `start(6055)` = 5 366 160. Le modèle garde sa sortie à l'octet près (`model60.jsonl` inchangé) ; la première note n'est qu'un attribut ajouté.

### ✅ T0.3 — Préparer le worktree et l'état de départ

- Objectif : un worktree complet et les preuves avant modification.
- Fichiers : `docs/plan-bgm-tick-pal-annexe/t0.3-baseline.md`, plus un script de manifeste SHA-1 dans l'annexe.
- Étapes :
  1. Sous-modules du worktree : clones locaux (méthode de la mémoire « worktree du sous-module moteur ») aux commits enregistrés sur `main` (analyseur `ec80ab1`, moteur `92d8e847`, MGUI tel qu'enregistré). Vérifier `git -C <clone> rev-parse --show-toplevel`. Créer `chantier/bgm-tick-pal` dans le clone de l'analyseur.
  2. Copier `data-extracted/` du checkout principal dans le worktree (`robocopy /E` depuis PowerShell), puis `diff -rq` à 0 différence.
  3. Copier `alundra-project/` du checkout principal dans le worktree (`robocopy /E`, sans `Alundra.dll`, `.pdb` ni `UI\Screens`). Lancer un export en place depuis la copie de `data-extracted/` avec le convertisseur de `main`, puis relever le manifeste de départ.
  4. **Base B0** : build Release de l'extracteur non modifié (`ec80ab1`), puis export complet `AlundraDataExtractor "<Alundra (France)_extracted>" <scratchpad>/B0` avec `--no-build`. Relever le SHA-256 de `B0/sound/bgm/*.wav` et `B0/sound/bgm.json`, et les comparer à la copie de `data-extracted/` (égalité attendue ; tout écart est noté). B0 est la base de toutes les comparaisons d'inertie.
  5. Builds de départ (analyseur, `Alundra.sln` et ses erreurs préexistantes, `slnx`) et suites de tests, avec leurs nombres de cas, dont les cas « executed » des tests BGM et le test D4 de la DLL.
- Validation : espace disque suffisant (au moins 15 Go libres après les copies et B0), copies identiques, B0 relevé, suites vertes ou échecs préexistants relevés à l'identique.
- Commit : `docs(plan): BGM PAL tick T0.3, the worktree baseline (data copies, manifest, suites)`
- **Note de validation (2026-11-06)** : détail dans `docs/plan-bgm-tick-pal-annexe/t0.3-baseline.md`. Sous-modules clonés aux commits enregistrés, branche `chantier/bgm-tick-pal` dans l'analyseur. Copies : `data-extracted/` identique (4536 fichiers, `diff -rq` 0) ; export en place 0 erreur ; manifeste M0 24104 fichiers (`t0.3/M0-manifest.txt`), seul `report.json` change contre la copie. **B0** (extracteur `ec80ab1`, extraction complète) est identique à la copie de `data-extracted/` sur tout l'arbre ; empreintes musique dans `t0.3/B0-bgm.sha256`. Deux pièges de l'hôte : `EntityNames.csv` (suivi dans `AlundraTools/AlundraTools/`) doit être déposé à côté de l'exe Release, et les profils de lancement de l'extracteur et du convertisseur visent le remaster et le checkout principal : toujours `--no-launch-profile`. Builds : `slnx` 0 erreur ; extracteur et moteur Debug et Release 0 erreur ; `Alundra.sln` 4 erreurs NU1605 préexistantes (MonoGame 3.8.5.1 contre 3.8.4.1). Suites : convertisseur 854/854, DLL 9801/9801 (D4 compris). Quatre tests BGM n'écrivent pas « executed » ; T2.2 leur ajoute la trace. Disque : D 47 Go, C 249 Go libres.

## Phase 1 — Analyseur (sous-module, branche `chantier/bgm-tick-pal`)

### ✅ T1.1 — `--extract-bgm`, profils de cadence, ordre d'initialisation et enveloppes (inerte au profil 60)

- Objectif : `--extract-bgm` existe (P5). Le moteur son reçoit de son hôte un profil de cadence (P2). L'ordre d'initialisation suit le binaire (P3). Les constantes d'enveloppe dérivent de f (D4). Dans cette tâche, l'extracteur reste au profil Bureau 60, et sa sortie reste au bit près celle de B0.
- Fichiers : `AlundraDataExtractor/Program.cs` (aiguillage des sous-commandes `:81-115`, `ExtractDataFromBgm`), `AlundraEngine/Sound/SoundManager.cs` (`InitializeSoundSystem` `:312-`, `FUN_8008ec8c` `:782-800`, `FUN_8008df4c` `:805-`), `AlundraEngine/Sound/SoundBin.cs` (`:1448`, `:1626`, `:1666`, `:1732`, `:1912`), et l'endroit où l'hôte choisit le profil (à déterminer à la lecture du code).
- Étapes :
  1. Ajouter `--extract-bgm <gamePath> <extractionPath>` : le moteur est créé comme pour l'export complet, puis seul `ExtractDataFromBgm` est appelé.
  2. Introduire le profil (fréquence de tic f et mode du taux) avec Bureau 60 par défaut.
  3. Au profil PAL binaire, `FUN_8008ec8c(4)` écrit `0x32` dans le taux et 5 dans le mode, comme le binaire (`0x8008ED1C`-`0x8008ED60`). Le commentaire `PARTIAL` est réécrit pour dire où et pourquoi le profil Bureau 60 s'écarte du binaire.
  4. Déplacer `FUN_8008df4c()` avant `FUN_8008ec8c(4)` (ordre du binaire : `SsInit` en `0x8002C02C`, mise en route du son en `0x8002C240`).
  5. Remplacer les `60` et `44100 / 60` de l'enveloppe par des valeurs tirées de f.
- Validation : builds Debug et Release. La comparaison d'inertie de la validation globale (`--extract-bgm` vers `<scratchpad>/B1`, contre B0, WAV et `bgm.json` au bit près) passe. Sinon, ⚠️ (P3).
- Commit : `feat(sound): --extract-bgm and a host-provided sequencer tick profile; the PAL profile follows SsSetTickMode(4) of the binary`
- **Note de validation (2026-11-06)** : analyseur `7f58c3e` sur `chantier/bgm-tick-pal`. Nouveau `AlundraEngine/Sound/SequencerTickProfile.cs` (Desktop60 : taux `0x3C`, mode 4, 60/1 ; PalBinary : taux `0x32`, mode 5, 49761/1000 ; `StartSample`, `SamplesInTick`, `TickOfSample`, `TicksForSeconds`). Le profil est porté par `SoundBin.TickProfile`, Desktop60 par défaut. `FUN_8008ec8c(4)` écrit le taux et le mode du profil ; `FUN_8008df4c` passe avant `FUN_8008eeac` et `FUN_8008ec8c` (ordre du binaire : SsInit `0x8008E034` appelé en `0x8002C02C`, qui appelle `0x8008DF4C`). Enveloppes : la longueur réelle du tic pour le sustain, la fréquence du tic pour attaque, decay, release et durée de vie d'un tone, plafond de 10 s (600 tics à 60 Hz). Builds Debug et Release de l'extracteur : 0 erreur ; `Alundra.sln` : mêmes 4 erreurs NU1605. `AlundraGame`, compilé à part sans NU1605, n'a que 2 erreurs préexistantes, hors du son (`FrmGameDebugPanelController.cs`, API des brosses MGUI). **Inertie** : `--extract-bgm` au profil par défaut (B1) donne les 45 WAV et `bgm.json` identiques au bit près à B0. **Relecture adversariale** (workflow, 4 angles : binaire, identité à 60, calculs PAL, intégration) : 0 constat ; `TickOfSample` vérifié sur 3 millions d'échantillons aux deux profils.

### ✅ T1.2 — Grille PAL de l'extracteur, `TickRate` et `--tick`

- Objectif : l'extracteur rend au profil PAL avec la grille de P1, écrit `TickRate` à ce profil seulement, et offre `--tick pal|desktop60` (P4), PAL par défaut.
- Fichiers : `AlundraDataExtractor/Program.cs` (`:145-153`, `:165-167`, `:188-189`, `:246-247`, `:287-436`, `:680-875`), la doc de l'analyseur `alundra-datas-analyser/docs/alundra-audio-music-sfx-analysis.md` (note sur le tic).
- Étapes :
  1. Une seule grille partagée par l'export, `--extract-bgm` et les trois sous-commandes : `start(n)`, et des constantes en secondes (480 s maximum, 5 s de grâce, 1 s de traîne silencieuse) converties en tics.
  2. Fondu de fin : la longueur du dernier tic, contre les mêmes nombres d'échantillons avant `start(J1)`.
  3. `BgmExportRecord` gagne `TickRate` (double), écrit en dernier au profil PAL et pas écrit du tout au profil Bureau 60.
  4. `FirstAudibleFrame` reste un numéro de tic : c'est le tic n tel que `start(n) ≤ i < start(n + 1)`, où i est le premier échantillon audible. Au profil Bureau 60, cela redonne `i / 735` (`Program.cs:407`), donc l'inertie contre B0 tient.
- Validation : build Release.
  - Inertie de la validation globale avec `--tick desktop60` (vers `<scratchpad>/B2`, contre B0, au bit près).
  - `--extract-bgm --tick pal` deux fois, vers `<scratchpad>/P1` et `<scratchpad>/P2` : sorties identiques. J1/J2, `LoopStartSample` et taille WAV égaux à `oracle-pal.tsv` pour les 38 pistes qui bouclent, tic de fin égal pour les 7 pistes jouées une fois.
  - `--trace-bgm`, `--render-bgm` et `--verify-bgm` tournent aux deux profils sans erreur (code de sortie 0).
- Commit : `feat(extractor): music rendered on the PAL tick grid of the binary, with its TickRate`
- **Note de validation (2026-11-06)** : analyseur `be518f7`. Grille partagée par l'export, `--extract-bgm` et les trois sous-commandes ; plafond 480 s, grâce 5 s et traîne 1 s converties en tics (28800, 300 et 60 à 60 Hz ; 23886, 249 et 50 en PAL) ; fondu de fin sur la longueur du dernier tic (886 ou 887 en PAL, égalité arrondie loin de zéro) ; `TickRate` écrit en dernier au seul profil PAL ; `FirstAudibleFrame = TickOfSample(i)`. `--tick` est lu avant toute étape d'extraction. Doc de l'analyseur : note « Cadence du sequenceur » dans `docs/alundra-audio-music-sfx-analysis.md`. Builds Release et Debug : 0 erreur. **Inertie** : `--extract-bgm --tick desktop60` (B2, puis B3 après le dernier changement) identique au bit près à B0. **PAL** : P1 (`--tick pal`) = P2 (sans option, donc PAL par défaut) = P3 ; `check_pal_render.py` (annexe, nouveau) : 38 boucles et 7 pistes jouées une fois conformes à `oracle-pal.tsv` (J1, J2, `LoopStartSample`, taille WAV, dernier échantillon = échantillon avant `start(J1)`, silence avant la première note) ; la 44 reste muette (103 tics, tic de fin prédit 102). D4 prédit tenu : piste 25 `LoopStartSample` 5366160. **Sous-commandes** : `--trace-bgm`, `--render-bgm` (600 tics : 2127008 octets en PAL, la taille prédite) et `--verify-bgm` rendent le code 0 aux deux profils ; `--verify-bgm` à sa durée par défaut donne 45 pistes audibles et la 44 muette aux deux profils. Avec `--frames 300` en PAL, il signale la 44 en échec (`IndexOutOfRangeException`, `SoundManager.FUN_8009410c`, voix restée de la piste précédente sur le moteur partagé) : **défaut préexistant**, reproduit à l'identique par l'extracteur d'origine `ec80ab1` avec `--frames 360` (même durée d'environ 6 s), sans lien avec ce chantier ; l'export n'est pas touché (moteur neuf par piste). Consigné en O6. Une valeur `--tick` inconnue s'arrête avant toute écriture. **Relecture adversariale** (workflow, 4 angles) : un constat, confirmé et classé P4 (valeur `--tick` erronée rejetée trop tard), corrigé ; acceptation rejouée ensuite (B3 = B0, P3 = P1).

## Phase 2 — Convertisseur, tests et doc (parent)

### ✅ T2.1 — `tick_rate` dans le manifeste (tests d'abord)

- Objectif : le convertisseur lit `TickRate` et l'écrit en `tick_rate` (D5). Le champ est nul quand il est absent (extraction ancienne), comme ADR-0003 et ADR-0051 le font déjà.
- Fichiers : `Readers/SoundManifestReader.cs`, `Writers/AudioWriter.cs`, `alundra-casaengine-project-converter.Tests/SoundManifestReaderTests.cs`, `AudioWriterTests.cs`.
- Étapes : 1. tests rouges (présent, absent, valeur décimale) ; 2. code ; 3. tests verts.
- Validation : suite du convertisseur verte, nouveaux cas comptés.
- Commit : `feat(audio): carry the music TickRate into bgm-manifest.json as tick_rate`
- **Note de validation (2026-11-06)** : tests d'abord. Rouge à la compilation (`BgmEntry.TickRate` absent), puis rouge à l'exécution avec la propriété non lue (3 cas en échec : valeur PAL, valeur entière, manifeste). `BgmEntry.TickRate` (`double?`, dernier champ, donc `tick_rate` en dernier dans `bgm-manifest.json`) lu par `GetNullableDouble` ; absent → `null`. Nouveaux cas : `ReadBgm_ReadsTheTickRateOfAPalExtraction`, `ReadBgm_KeepsTheTickRateNullWhenTheKeyIsAbsent`, `ReadBgm_ReadsAnIntegerTickRateAsADouble`, `ConvertAudio_CarriesTheTickRateLastAndKeepsItNullWhenAbsent` ; le test d'ordre des champs de boucle inclut maintenant `tick_rate`. Suite du convertisseur : 858/858 (854 + 4). La DLL lit le manifeste avec les options par défaut de `System.Text.Json` (`BgmPlayer.cs:423`) : la clé inconnue `tick_rate` y est ignorée.

### ✅ T2.2 — Valeurs attendues des tests sur données réelles

- Objectif : chaque test sur données réelles qui dépend de la cadence ou d'une empreinte a une source de valeur attendue et un moment d'écriture, avant (T0.2) ou après (T3.1, P9) la réextraction.
- Fichiers : `alundra-casaengine-project-converter.Tests/BgmLoopAtMarkerTests.cs`, `BgmFreshSoundSystemTests.cs`, `Alundra.Tests/Audio/MusicPlayerTests.cs`. La grille `start(n)` se calcule depuis le `TickRate` de `bgm.json`, et un `bgm.json` sans ce champ garde 735.
- Sort de chaque test :

  | Test | Valeur attendue | Source | Écrite |
  |---|---|---|---|
  | `LoopingTrack_RecordsItsLoopStartAndEndsAtTheSecondJump` | J1, J2, `LoopStartSample = start(J1)` | `oracle-pal.tsv` | avant |
  | `OneShotTrack_HasNoLoopStartAndKeepsItsReleaseTail` | `Frames` des 7 pistes jouées une fois, au moins le tic de fin + 1 | `oracle_sha256_pal.tsv` (borne : `oracle-pal.tsv`) | après |
  | `WavLength_IsTheHeaderPlusFramesTimesTheFrameSize` | `44 + 4 × start(Frames)` | formule et `TickRate` | avant |
  | `LoopingTrack_LastFrameEqualsTheFrameBeforeTheLoopStart` | `LoopStartSample`, longueur du dernier tic | `oracle-pal.tsv` | avant |
  | `Track_StartsWithTheX2RenderByteForByte`, `Track1_StartsWithTheX2RenderByteForByte` | retirés, avec leur raison en commentaire et dans l'ADR (P9) | — | — |
  | `BgmJson_IsTheOracleByteForByte` | SHA-256 de `bgm.json` | `oracle_sha256_pal.tsv` | après |
  | `FirstAudibleFrame_IsNotBeforeTheDriversFirstNote` | tic de la première note à R = 50, **en tics** (`FirstAudibleFrame` compte des tics) | `oracle-pal.tsv` | avant |
  | `Samples_BeforeTheDriversFirstNote_AreAllZero` | `start(tic de la première note)`, **en échantillons** | `oracle-pal.tsv` | avant |
  | `Track25_IsSilentBeforeItsFirstNote` | `start(première note de la 25)` à R = 50 | `oracle-pal.tsv` | avant |
  | `SilentTrack44_IsNeitherWrittenNorListed` | inchangé | — | — |
  | `Frames_PerTrack_MatchTheAnnex` | J2 pour les boucles ; `Frames` capturé pour les pistes jouées une fois | `oracle-pal.tsv` ; `oracle_sha256_pal.tsv` | avant ; après |
  | `Track_IsByteIdenticalToTheFreshSoundSystemRender` | SHA-256 de chaque WAV | `oracle_sha256_pal.tsv` | après |
  | DLL `D4_TheRealExport_GivesTrack25ItsLoopPoint` | `start(J1)` de la piste 25 (deux assertions) | `oracle-pal.tsv` | avant |

- Étapes :
  1. Écrire les attentes « avant » depuis `oracle-pal.tsv`.
  2. Faire lire aux tests « après » la table `oracle_sha256_pal.tsv`. Elle n'existe pas avant T3.1, donc ces cas sortent tôt d'ici là : c'est noté sous la tâche, et T3.1 exige leur exécution.
  3. Retirer les deux gardes X2.
  4. Laisser l'ancienne annexe `docs/plan-e19-loop-annexe/data/` intacte (historique).
- Validation : build vert. Contre la copie de départ (60 Hz), relever la liste exacte des cas rouges : tous les cas « avant » qui dépendent de la cadence, plus D4. Une recherche de `735`, `7272` et `5344920` dans les deux projets de tests ne trouve plus aucune valeur sur données réelles en dehors de ce tableau ; les fixtures synthétiques citées dans « État vérifié » restent.
- Commit : `test(audio): the real-data music tests expect the PAL tick oracle`
- **Note de validation (2026-11-06)** : nouvelle classe `alundra-casaengine-project-converter.Tests/BgmPalOracle.cs`. Elle porte les tables prédites (38 boucles, 7 bornes de pistes jouées une fois, 43 premières notes), générées depuis `oracle-pal.tsv` par `docs/plan-bgm-tick-pal-annexe/t2.2/gen_test_tables.py`. Elle porte aussi la grille `start(n)` tirée du `TickRate` de l'entrée (calcul en `decimal`, 735 n sans la clé) et la lecture de la capture `oracle_sha256_pal.tsv` : une ligne par WAV plus une ligne `File = bgm.json`. Les deux gardes X2 sont retirées (46 cas), avec leur raison dans le commentaire de classe. Les quatre tests sans trace écrivent maintenant « executed ». D4 de la DLL attend 5366160 (deux assertions). Build des deux projets de tests : 0 erreur. **Contre la copie de départ (60 Hz)** : 157 cas rouges, exactement les cas « avant » qui dépendent de la cadence : `LoopingTrack_RecordsItsLoopStartAndEndsAtTheSecondJump` 38/38, `LoopingTrack_LastFrameEqualsTheFrameBeforeTheLoopStart` 38/38, `Samples_BeforeTheDriversFirstNote_AreAllZero` 43/43 et `Frames_PerTrack_MatchTheAnnex` sur les 38 boucles. Plus D4 rouge (attendu 5366160, lu 5344920). Restent verts : `WavLength` 45 (la formule suit la grille de l'entrée), `FirstAudibleFrame` 43 (60 Hz plus tardif que le tic PAL), `Track25` et `SilentTrack44`. **Sortent tôt jusqu'à T3.1** (capture absente, sans « executed ») : `OneShotTrack` 7, `BgmJson` 1, `Track_IsByteIdentical` 45, `Frames_PerTrack` sur les 7 pistes jouées une fois ; T3.1 exige leur exécution. Recherche de `735`, `7272` et `5344920` dans les deux projets de tests : il ne reste que les fixtures synthétiques (`AudioWriterTests`, `SoundManifestReaderTests`, `MusicPlayerTests.cs:554`, `:577`, `:659`), des commentaires, la grille de repli de `BgmPalOracle` et des `735` sans rapport (adresses de script, ligne de décompilation).

### ✅ T2.3 — ADR et doc des formats

- Objectif : la décision et le format documentés.
- Fichiers : un nouvel ADR dans `docs/decisions/`, au numéro libre vérifié sur `main` et sur les branches actives au moment de la tâche (la branche du thème 3 a déjà ADR-0131) ; `docs/formats/audio-manifests.md`.
- Étapes : 1. ADR « The music is rendered on the PAL VBlank tick of the binary » (skill `adr`), qui cite ce plan et `docs/plan-e19-loop-annexe/disc/notes.md` §1.4 et §7 ; 2. formule et champ `tick_rate` dans `audio-manifests.md`.
- Validation : liens valides, index des ADR à jour.
- Commit : `docs(adr): ADR-NNNN, the music is rendered on the PAL VBlank tick of the binary`
- **Note de validation (2026-11-06)** : `docs/decisions/0133-the-music-is-rendered-on-the-pal-vblank-tick-of-the-binary.md` (skill `adr`, Accepted), ligne d'index ajoutée. Numéro : `main` et le thème 2 s'arrêtent à 0124 ; le thème 3 (`chantier/theme3-moteur-script`) a 0131 et réserve 0132 pour G0c (`docs/plan-e19-opcodes.md`, D-G0C-7) ; 0133 est donc libre aujourd'hui, à revérifier à la fusion (O3). La ligne d'état d'ADR-0051 dit que la grille de `loop_start_sample` est amendée par ADR-0133 (précédent : ADR-0030, ADR-0053, ADR-0054) ; sa décision ne change pas. `docs/formats/audio-manifests.md` (en français comme le reste du document) : `frames`, `first_audible_frame` et `loop_start_frame` en tics, `loop_start_sample = start(loop_start_frame)`, nouveau champ `tick_rate`, grille `start(n)` et exemple de la piste 1 au tic PAL (valeurs du rendu P1). Ligne « Decisions: see ADR-0133 » ajoutée au plan. Chemins cités vérifiés.

## Phase 3 — Extraction, export et preuves (worktree)

### ✅ T3.1 — Réextraction des musiques

- Étapes :
  1. Build Release de l'extracteur au dernier commit de l'analyseur, puis lancement avec `--no-build`.
  2. `--extract-bgm --tick pal` deux fois, dans deux dossiers du scratchpad : empreintes identiques.
  3. Comparer à `oracle-pal.tsv`.
  4. **Seule capture après les données (P9)** : écrire `docs/plan-bgm-tick-pal-annexe/oracle_sha256_pal.tsv` (SoundIndex, File, Frames, SHA256 des 45 WAV, plus le SHA-256 de `bgm.json`) depuis ce rendu.
  5. Remplacer dans la copie `data-extracted/` du worktree les seuls `sound/bgm/*.wav` et `sound/bgm.json` ; `diff -rq` contre le `data-extracted/` principal ne montre que ces fichiers.
- Validation : 38/38 boucles et 7/7 fins égales à l'oracle ; tous les tests de T2.2 côté convertisseur au vert, et le nombre de cas « executed » égal au nombre de cas de chaque théorie, de sorte qu'aucun ne sort tôt.
- Commit : `docs(plan): BGM PAL tick T3.1, the music re-extracted on the PAL tick, oracle met`
- **Note de validation (2026-11-06)** : build Release de l'extracteur à `be518f7` (0 erreur), puis `--no-build --no-launch-profile --extract-bgm --tick pal` deux fois (R1, R2). R1 = R2 (45 WAV et `bgm.json`), et R1 = P3, le rendu de T1.2 après correction. `check_pal_render.py` : 38 boucles et 7 pistes jouées une fois conformes à `oracle-pal.tsv`. **Capture P9** : `docs/plan-bgm-tick-pal-annexe/oracle_sha256_pal.tsv`, écrite par `capture_sha256.py` depuis R1 (45 lignes SoundIndex, File, Frames, SHA256, puis une ligne `bgm.json`, SHA-256 `a1b7d515…`). Copie `data-extracted/` du worktree : seuls `sound/bgm/*.wav` et `sound/bgm.json` remplacés (identiques à R1) ; `diff -rq` contre le `data-extracted/` principal : exactement 46 fichiers (45 WAV et `bgm.json`), rien d'autre, 4536 fichiers. Tests BGM du convertisseur : 307/307 verts, et pour chaque théorie le nombre de cas « executed » égale le nombre de cas : aucun ne sort tôt.

### ✅ T3.2 — Export en place et suites

- Étapes : 1. export en place dans `alundra-project/` du worktree depuis sa copie de `data-extracted/` ; 2. diff du manifeste contre T0.3 ; 3. double export ; 4. suites complètes du convertisseur et de la DLL.
- Validation : `report.json` à 0 erreur ; diff limité à `Musics/*.wav`, `Musics/bgm-manifest.json` et `report.json` ; double export ⊆ `{report.json}` ; suites vertes, nombres comparés à T0.3. Le test D4 de la DLL passe contre l'export PAL du worktree, et `WarpDepartureTests` (asset id de la piste 25) reste vert.
- Commit : `docs(plan): BGM PAL tick T3.2, the in-place export and the suites`
- **Note de validation (2026-11-06)** : build `slnx` 0 erreur ; export en place depuis la copie `data-extracted/` du worktree (`--no-launch-profile`) : `report.json` 0 erreur, vérification PASSED (20139 chargés, 2477 vérifiés). **Manifeste contre M0** (`tools/diff_manifests.py`, motifs `Musics/*.wav`, `Musics/bgm-manifest.json`, `report.json`) : 0 ajout, 0 retrait, 47 changements, tous dans l'ensemble permis (45 WAV, `bgm-manifest.json`, `report.json`) ; manifeste après export 24104 fichiers, SHA-1 `d1dcf0ba…`. `bgm-manifest.json` : `tick_rate` 49.761 en dernier sur les 45 pistes, piste 25 `loop_start_sample` 5366160 ; les WAV sont copiés à l'identique. **Double export** : seul `report.json` change. **Suites** : convertisseur 812/812 (858 de T2.1 moins les 46 cas X2 retirés), DLL 9801/9801 en 32 min 36 s, dont `D4_TheRealExport_GivesTrack25ItsLoopPoint` contre l'export PAL du worktree et les 15 cas de `WarpDepartureTests`. Les traces de héros réécrites par la suite DLL (fins de ligne seulement) sont restaurées.

### ✅ T3.3 — Recette à l'oreille (auteur)

- Étapes : préparer le projet exporté du worktree pour le lanceur, en vérifiant le SHA-1 de `alundra-project/Alundra.dll` contre le build du worktree. L'auteur écoute en jeu les pistes de P8 (jointure de boucle sans coupure, tempo, fin de la 42) et peut comparer à PCSX-Redux.
- Validation : accord de l'auteur ; la tâche reste en 🧪 tant qu'il manque.
- Commit : `docs(plan): BGM PAL tick T3.3, the author's listening recipe`
- **Préparé (2026-11-06), en attente de l'auteur** : `alundra-project/Alundra.dll` du worktree a le SHA-1 `c4dd13e8…`, le même que `Alundra/bin/Debug/net9.0-windows/Alundra.dll` du worktree. Lanceur : `CasaEngineMonogame/CasaEngine.Launcher/bin/Debug/net9.0-windows/CasaEngine.Launcher.exe`, avec en argument `alundra-project/AlundraGame.json` du worktree. Pistes à écouter (cartes tirées de `loops.tsv`) : **25** sur les cartes 389 et 390 (début du jeu) ; **16** sur les cartes 134 à 213 ; **35** sur les cartes 158, 161, 440, 441, 442 et 468 ; **42**, jouée une fois par l'opcode `0xA7` (cartes 25, 30, 34, 109, …). À écouter : la jointure de boucle sans coupure, le tempo (environ 0,48 % plus lent qu'au rendu à 60 Hz, comme la console PAL) et la fin de la 42. Comparaison hors jeu possible : `data-extracted/sound/bgm/bgm_NNN.wav` du worktree (PAL) contre celui du checkout principal (60 Hz). La tâche reste 🧪 jusqu'à l'accord de l'auteur.
- **Note de validation (2026-11-06)** : **écoute validée par l'auteur** (« Écoute validée »). Deux parties ont été lancées sur le lanceur du worktree avec la DLL `c4dd13e8…`, et leur journal ne contient ni erreur ni avertissement :
  - **Première partie** : environ deux minutes sur la carte 389 (piste 25), puis F9 vers la carte 331.
  - **Seconde partie** : F9 sur `slot2` (carte 170, piste 16 ; seul `touch` sur le fichier, contenu inchangé), environ 33 s.
  - **Ce que l'écoute a couvert** : le tempo et le début des pistes 25 et 16.
  - **Ce qu'elle n'a pas couvert** : la jointure de boucle, qui arrive plus tard (vers 3 min 40 s pour la 25 et 4 min 25 s pour la 16 au rendu à 60 Hz, un peu plus en PAL), et les pistes 35 et 42, qui n'ont pas été écoutées. L'auteur a validé en connaissance de cause. La jointure reste couverte par le test L-D (dernier échantillon égal à celui qui précède `loop_start_sample`, 38 pistes) et par l'empreinte de chaque fichier (T3.1).

### ✅ T3.4 — Vérification indépendante et clôture

- Étapes : 1. un `verifier` frais sur l'affirmation exacte (cadence PAL du binaire, oracle, inertie au profil 60, diff limité de l'export) ; 2. avancer le pointeur de l'analyseur dans le parent ; 3. statut du plan et rapport de fin.
- Validation : verdict CONFIRMED, ou corrections faites puis une seule relecture finale.
- Commit : `chore(submodule): analyser pointer on the PAL music tick`
- **Note de validation (2026-11-06)** : un `verifier` frais, sur l'affirmation exacte en quatre points, rend **CONFIRMED**. Toutes ses preuves sont reproduites dans le scratchpad, sans écriture dans le worktree ni dans le checkout principal :
  - **C1** : désassemblage de `SsSetTickMode` cas 4 (`0x32` dans `0x801F6CE0`, 5 dans `0x800C9774` sur console PAL) et de `SsInit`, qui appelle `0x8008DF4C`, contre `PalBinary` et l'ordre d'initialisation de `be518f7`.
  - **C2** : un rendu `--tick desktop60` a ses 46 empreintes égales à B0.
  - **C3** : deux rendus PAL identiques et conformes à l'oracle, empreintes et `Frames` égales à la capture.
  - **C4** : `tick_rate` en dernier dans le manifeste exporté ; 320 tests ciblés du convertisseur verts, tous « executed » ; D4 vert ; manifeste contre M0 dans l'ensemble permis.

  Avis non bloquant (P4, préexistant) : `alundra-project/Musics/bgm_044.wav` subsiste (3 octobre, présent dans M0 et dans le checkout principal), hors du manifeste ; consigné en O7. Pointeur de l'analyseur avancé à `be518f7` dans ce commit.

---

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | ~~La valeur de f~~ : **résolu** le 2026-11-06, 49,761 Hz (D6), PAL non entrelacé. | T0.1 |
| O2 | Pistes 1 et 41 (titre et sélection) : le loader (`LOADER.EXE`) a sa propre copie du pilote ; son mode de tic n'est pas lu. Ces pistes sont rendues avec le modèle d'`ALUN_CD.EXE` et aucune carte ne les joue. | hors plan |
| O3 | Numéro de l'ADR : 0133 pris en T2.3 (le thème 3 a 0131 et réserve 0132). À revérifier à la fusion, car le thème 3 recompte ses numéros juste avant d'écrire. | fusion |
| O4 | Piste 14 : la transcription s'écarte d'un ou deux tics du vrai code (Alundra PC) et du binaire. C'est un défaut probable du calcul du tempo, laissé à une suite dédiée. | hors plan |
| O6 | `--verify-bgm` (un seul moteur pour toutes les pistes) lève une `IndexOutOfRangeException` dans `SoundManager.FUN_8009410c` (`SoundManager.cs:2380`, `VagAttributes[programNumber][voiceSlot.ToneIndex]`) quand la piste 44 démarre environ 6 s après la 43 : une voix de la piste précédente garde un `ToneIndex` d'une autre VAB. Préexistant (extracteur `ec80ab1`, `--frames 360`) ; hors plan. Le jeu de l'analyseur, qui change de séquence sur le même moteur, pourrait y être exposé : à traiter dans une suite dédiée. **Résolu le 2026-11-06** par une session dédiée : analyseur `3db7022` (branche `chantier/bgm-verify-voice-tone`, sur `be518f7`, vérificateur frais CONFIRMED), fusionné à la demande de l'auteur. Cause lue au binaire : une voix coupée garde sa clé, son programme et son VAB (la coupure `0x80091134` n'efface que trois champs, la remise à zéro `0x800954DC` n'a aucun appelant). `FUN_8009410C` la retrouve et lit son tone dans une table à plat sans borne ; sur la piste 44, c'est le **programme** (9, pour un VAB de 6) qui déborde, pas le tone. Correctif : lecture à plat comme le binaire (identique à l'ancienne dans la table) et, hors de la table, voix laissée telle quelle (écart documenté, mémoire non modélisée). Rejoué en session principale : `--verify-bgm --tick pal --frames 300` passe (46 audibles, 0 échec, au lieu de l'exception), et un rendu `--extract-bgm --tick pal` est identique à la capture `oracle_sha256_pal.tsv` (45 WAV et `bgm.json`). Deux écarts vus en passant, non corrigés : `SelectLoadedVabProgram` borne le programme par `Ps` au lieu de `0x801F7660`, et `FUN_80091204` indexe les tones par `0x801F769E` au lieu de `0x801F769F`. | hors plan |
| O7 | `alundra-project/Musics/bgm_044.wav` (3 octobre) reste dans les projets exportés, alors que la piste 44 muette n'est plus écrite ni listée depuis X2 : l'export en place ne retire pas un WAV orphelin. Préexistant (présent dans M0 et dans le checkout principal), sans effet sur le jeu (hors du manifeste). Signalé par le verifier de T3.4. | hors plan |
| O8 | Les deux écarts vus par O6, vérifiés le 2026-11-06 par une session dédiée : analyseur `3cde0f8` (branche `chantier/bgm-vab-program-bounds`, sur `3db7022`). Faits [binaire] : l'ouverture d'un VAB écrit en `0x801F7660` la taille de la table des programmes, 0x80 pour un en-tête `VABp` de version 5 ou plus, 0x40 sinon (`0x8008FC70-0x8008FC9C`), puis donne à chaque programme, en `+0x08`, son **emplacement** : le nombre de programmes non vides qui le précèdent (`0x8008FCE4-0x8008FD0C`) ; la table des tones a ps blocs de 16 (`0x8008FD38`). `SelectLoadedVabProgram` borne le programme par `0x801F7660`, en signé (`0x800902E0-0x800902FC`), et copie l'emplacement en `0x801F769F` ; `FUN_80091204` lit les tones par cet emplacement (`0x80091220-0x80091244`) ; le note-on s'arrête quand l'emplacement n'est pas sous ps, l'octet `+0x12` de l'en-tête (`0x80093650-0x80093660`). Mesure : les 124 VAB de `SOUND.BIN` sont en version 7 (borne 0x80) et leurs programmes sont contigus depuis 0, donc emplacement = programme pour tout programme sous ps. **Écart 2 (`0x801F769E` au lieu de `0x801F769F`) : corrigé**, emplacement calculé comme le binaire et lecture par l'emplacement, identique par construction. **Écart 1 (borne `Ps` au lieu de `0x801F7660`) : réel, gardé et documenté dans le code.** Une sonde temporaire sur l'export, aux deux cadences, ne trouve que la piste 44 (programmes 7, 8 et 9 sur un VAB de ps 6), par le note-on et le rafraîchissement des voix des CC 7/10/11 : le note-on du binaire s'arrête alors sur le test d'emplacement et ne joue rien, comme le portage, et `FUN_8009410C` ignore le résultat dans les deux. Au-delà de ps, les appelants du binaire qui touchent aux tones lisent ou écrivent hors de la table (mémoire non modélisée, que le portage refuse déjà). Élargir la borne ne changerait que des chemins que le rendu BGM n'atteint pas (effets sonores du jeu, NRPN, pitch bend), et demanderait aussi le test d'emplacement du note-on sur ps au lieu de ts : troisième écart, inerte tant que la borne reste ps, documenté dans le code. Preuves : `--extract-bgm --tick pal` = `oracle_sha256_pal.tsv` et `--tick desktop60` = `B0-bgm.sha256` (45 WAV et `bgm.json` chacun) ; `--verify-bgm` à 300 et 3600 images, aux deux cadences : sortie identique à `3db7022`, crêtes comprises. Vérificateur frais : CONFIRMED (faits binaires, mesure, rendus refaits). Reporté (P3, commentaire seul) : le commentaire de `SelectLoadedVabProgram` donne des listes d'appelants incomplètes (le binaire en a 14 ; `0x80093FFC` reste aussi dans la table des programmes, `0x80094660`, `0x80094B4C` et `0x80094F94` touchent aussi aux tones). | hors plan |
| O5 | Après fusion par l'auteur : le `data-extracted/` et l'`alundra-project/` du checkout principal sont à rafraîchir. Les tests BGM des autres branches (ancien oracle à 735) passeront au rouge tant qu'elles ne seront pas rebasées. | après fusion |

## Hors périmètre

- Le jeu de l'analyseur (AlundraGame) reste à 60 Hz (D3).
- Le rendu par le code machine du jeu (méthode d'Alundra PC), l'enveloppe matérielle par échantillon, l'interpolation gaussienne, la réverbération comparée à un enregistrement, la couche sautée de la piste 19 et le fondu de jointure de boucle restent tels quels.
- Les effets sonores, y compris les 9 déclenchés par une séquence, et les pistes XA.
- Le rafraîchissement du checkout principal (O5) et toute fusion ou tout push.
- Aucun fichier d'Alundra PC ni de la recomp n'entre dans le dépôt ; seuls des faits mesurés, avec leur source, sont cités.
