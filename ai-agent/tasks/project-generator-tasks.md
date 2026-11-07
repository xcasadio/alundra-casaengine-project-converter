# Plan agent IA — Générateur de projet `alundra-project-generator` (étape 2)

Plan d'exécution de l'étape 2 du programme « générateur de projet Alundra » (étape 1 : `ai-agent/tasks/psx-disc-image-tasks.md`, close).
Les décisions D1 → D11 ont été arbitrées avec l'auteur le 2026-11-07 : **ce plan les applique, il ne les rediscute pas**.
Les points P1 → P12 sont des arbitrages proposés par l'agent : ils deviennent des décisions à l'approbation du plan.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

> **Quand écrire un plan** : dès que le travail demande plus d'un commit.
> **Avant d'écrire le plan** : poser toutes les questions en une seule fois ; ne rien inventer, ne rien supposer.
> **Après approbation** : exécution autonome, tâche par tâche ; arrêt uniquement sur ⚠️ Blocked.

Décisions : ADR-0136, ADR-0137 et ADR-0139.

## Objectif

Livrer un nouveau projet `alundra-project-generator` qui lit l'image disque française d'Alundra (`.cue`/`.bin`, par
`PsxDiscImage`) et écrit le projet CasaEngine **sans aucune donnée intermédiaire** : les calculs d'extraction de
l'analyseur sont appelés en mémoire et le code du convertisseur, copié dans le nouveau projet, consomme directement les
objets de l'analyseur.

Critère d'acceptation : sur l'image France, le projet écrit par le générateur est identique, fichier par fichier et
octet par octet, au projet écrit par l'ancienne chaîne (extracteur puis convertisseur) relancée depuis le même commit de
l'analyseur, chaque projet écrit dans un dossier neuf et vide, à l'ensemble d'exclusion E près (ce qui diffère déjà
entre deux lancements complets de l'ancienne chaîne, mesuré en T0.2) ; `report.json` n'est pas exclu en entier : il est
comparé après la normalisation de P2 (racines de chemin remplacées par des jetons, puis masquage des seuls éléments JSON
mesurés non déterministes, jamais d'une liste entière), compteurs, erreurs, avertissements et messages compris ; aucune sérialisation intermédiaire ne reste dans le générateur (recherches définies en T8.1) ; l'ancien
extracteur et l'ancien convertisseur produisent toujours la même sortie qu'avant le chantier, à E près ; les durées des
deux chaînes sont mesurées et rapportées, sans seuil (D11).

## Programme (enveloppe)

| Étape | Contenu | Plan |
|---|---|---|
| 1 | Bibliothèque `PsxDiscImage` | `ai-agent/tasks/psx-disc-image-tasks.md` (close, fusionnée dans `main` `45665e60`) |
| 2 | Générateur `alundra-project-generator` | ce fichier |

Relectures avant approbation (2026-11-07) : trois tours de `plan-verifier` frais, tous REVISE (deux angles au premier
et au second tour, une relecture de clôture) ; chaque constat a été corrigé ; les trois derniers (recherches 2 et 3 de
T8.1, inventaire des chemins de `report.json`) l'ont été après la relecture de clôture et n'ont pas été relus, le
plafond de tours étant atteint : le plan n'a pas de verdict READY.

Tranches de l'étape 2, chacune approuvable seule et validée par l'égalité de sortie :
G0 fondations et référence · G1 bibliothèque d'extraction de l'analyseur · G2 import Tiled du moteur par contenu ·
G3 générateur avec échafaudage · G4 à G7 lecture directe par famille · G8 retrait de l'échafaudage et clôture.

## État vérifié du dépôt (2026-11-07)

- `main` = `45665e60` (étape 1 fusionnée en avance rapide). Branche `chantier/project-generator` créée depuis `main`
  dans le worktree `.claude/worktrees/project-generator` (`git worktree list`) ; sous-modules non initialisés.
- Pointeurs de `main` : analyseur `3cde0f8`, moteur `92d8e847` (`git ls-tree main`). La copie de l'analyseur du
  checkout principal est à `ec80ab1`, quatre commits derrière `3cde0f8`, sans divergence
  (`git merge-base --is-ancestor ec80ab1 3cde0f8`, `git log ec80ab1..3cde0f8`). Les cartographies de découverte ont lu
  cette copie : leurs numéros de ligne côté analyseur sont à revérifier à `3cde0f8` (T0.3) ; exemple vérifié :
  `BgmExportRecord` a un champ `TickRate` à `3cde0f8` (`AlundraDataExtractor/Program.cs:166-167`) et pas à `ec80ab1`.
- `chantier/theme3-moteur-script` ne diffère de `main` que dans `Alundra/`, `Alundra.Tests/` et `docs/`
  (`git diff --name-only main chantier/theme3-moteur-script`) : le convertisseur est le même.
- Extracteur (à `3cde0f8`) : tout le code d'extraction est dans `AlundraTools/AlundraDataExtractor/Program.cs`
  (1 753 lignes), `internal class Program` (ligne 16), en fonctions `private static` qui calculent puis écrivent leurs
  fichiers, par exemple `ExtractDataFromBgm` (211), `RenderBgmTrackUntilLoop` (321), `ExtractDataFromSoundBin` (534),
  `CreateGameEngine` (726), `WriteStereoWav` (948), `ExtractDataFromScreenFolder` (1338), `ExtractDataFromDatasBin`
  (1572). `GameMapHelper` et `TiledMapExporter` sont des `public static class` du même exécutable ; `FontCharTile` et
  `GameMapTilesheetLayout` sont `internal`, `SpriteSheetTile` est un `record` sans modificateur.
- Le mode par défaut de l'extracteur lit 9 fichiers du disque : `DATA/DATAS.BIN`, `DATA/BALANCE.BIN`,
  `DATA/SOUND.BIN`, `DATA/ETC_RES.R`, `ALUN_CD.EXE`, `CLOSING.EXE`, `TAKI/SCREEN/FONT3.TIM`, `TAKI/SCREEN/WIND.CL`,
  `TAKI/SCREEN/WIND.TX` (découverte, `Program.cs` et lecteurs de l'analyseur ; à revérifier à `3cde0f8`, T0.3).
  Huit lecteurs de l'analyseur ouvrent ces fichiers par chemin : `DatasBin`, `SoundBin`, `AlunCdExe`,
  `ClosingExeInspector`, `BalanceBin`, `EtcResR`, `EtcResUsa`, `Font3` ; `DatasBin` et `SoundBin` rouvrent leur fichier
  plus tard (découverte, vérifié par le relecteur critique : `DatasBin.cs:57`, `SoundBin.cs:51`, `:83`, `:183`, `:212`).
- L'analyseur n'a aucun projet de tests à `3cde0f8` (`git ls-tree -r --name-only 3cde0f8 | grep -i tests.csproj` :
  rien) ; solution `AlundraTools/Alundra.sln`, versions centralisées dans `Directory.Build.props`.
- Convertisseur : environ 70 lectures de `data-extracted/` (estimation par recherche textuelle) ; il recopie tels quels
  les WAV (`Writers/AudioWriter.cs:169`), les `.tmj` (`Writers/TileMapWriter.cs:61`, vu) et les PNG
  (`Writers/TextureAssetWriter.cs:49`) ; il écrit `Sprites/hero/hero_effects.json` avec le texte brut d'un sous-arbre
  du JSON de carte (`Writers/SpriteWriter.cs:1140`, vu) ; `Writers/UiWriter.cs:286` cherche `BalanceRecords` (vu) alors
  que le champ de l'analyseur est `EntriesBySpriteIndex` (relecteur critique), ce compteur du rapport vaut donc 0.
  Il lit aussi, hors `data-extracted/`, 11 CSV liés depuis `alundra-datas-analyser/AlundraTools/AlundraTools/` et
  `maps.json` (`alundra-casaengine-project-converter.csproj:20-88`, `Program.cs:26`).
- Moteur : `EditorAssetImportService.ImportTiledMap(string sourceFilePath, string destinationFilePath)`
  (`CasaEngineMonogame/CasaEngine.EditorServices/EditorAssetImportService.cs:76`) ; le `.tmj` est lu par
  `File.ReadAllText` (`Tiled/TiledMapImporter.cs:117`, vu) et l'image du jeu de tuiles est recopiée par `File.Copy`
  (`EditorAssetImportService.cs:703`, vu). ADR du moteur : dernière `0077` (`git ls-tree … docs/decisions`).
- Déterminisme de l'ancienne chaîne : identifiants d'assets déterministes (`Ids.cs:7`) ; `report.json` contient des
  durées ; le chantier E9.d a mesuré un second export dont la différence était contenue dans `{report.json}`
  (`docs/plan-e9d-mode-cellulaire.md:285` et `:318-324`). Outils de manifeste : `docs/plan-bgm-tick-pal-annexe/tools/`
  (`manifest.py`, `diff_manifests.py`). Dernier rapport réel du checkout principal (`alundra-project/report.json`,
  export du 2026-11-07 04:44, lu par un script) : 22 chaînes, 0 erreur, 6 avertissements, 7 messages ; une seule chaîne
  contient la racine du dossier de sortie, `Messages[0]` (« Created project file … in 'alundra-project' », écrit par
  `Writers/ProjectWriter.cs:93`) ; `Messages[4]` contient un chemin relatif du projet (« FirstWorldLoaded set to
  'Maps\The Klark\…\Ship Klark (beginning)-389.world' ») et `Messages[6]` cite le fichier intermédiaire
  `BALANCE.BIN.json` (texte écrit par `Writers/UiWriter.cs:292-293`) ; deux avertissements citent `maps.json` ; les durées sont `Metrics.TotalDurationSeconds` et `Metrics.PhaseDurationsSeconds`
  (`ConversionReport.cs:23-25`, `:134-136`). La solution de l'analyseur avait, à la base du chantier BGM, 4 erreurs NU1605
  à la restauration sur `AlundraGame.csproj` et `AlundraTools.csproj`, sans rapport avec l'extracteur
  (`docs/plan-bgm-tick-pal-annexe/t0.3-baseline.md:51-53`). Durées d'export complet relevées : 38 s (`docs/plan-conversion-agent-ia.md:489`),
  57 s et 62 s (`docs/plan-e9-backdrops-residus.md:496`) ; aucune durée d'extraction relevée. L'extracteur lit
  `EntityNames.csv` dans son dossier de sortie et s'arrête sans lui ; son profil de lancement pointe vers
  `remaster-data-extracted`, d'où `--no-launch-profile` (`docs/plan-bgm-tick-pal-annexe/t0.3-baseline.md:36-41`).
  `Directory.Build.props:14` de l'analyseur fixe `EPPlusVersion` à `8.0.6`.
- Procédure de worktree avec sous-modules : `docs/plan-audio-mix-exact-muet.md:191-197` (`git clone --no-checkout`
  depuis le checkout local, `checkout` du commit enregistré, sous-modules imbriqués, contrôle `rev-parse
  --show-toplevel`) ; rapatriement des branches de sous-modules par l'auteur (`:943-951`).
- ADR du dépôt : la plus haute est `0138` (sur `chantier/theme3-moteur-script`) ; ce plan prend `0139`.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Fusion profonde : le générateur consomme directement les objets de l'analyseur, sans JSON ni PNG intermédiaires, même en mémoire (auteur, 1B). |
| D2 | Le code du convertisseur est copié dans le nouveau projet ; l'ancien convertisseur reste en l'état et sert à comparer (auteur, 2C ; ADR-0137). |
| D3 | France seulement : les autres versions sont refusées avec un message clair (auteur, 3). |
| D4 | L'étape 1 est fusionnée dans `main` (fait, `45665e60`) ; l'étape 2 part de `main` (auteur, 4). |
| D5 | L'import Tiled du moteur reçoit une entrée par contenu, par des commits dans `CasaEngineMonogame` (auteur, 5). |
| D6 | Le générateur référence le code de l'analyseur, il ne le copie pas (ADR-0137). |
| D7 | L'ancienne chaîne est conservée pour comparer les sorties (ADR-0137). |
| D8 | Une nouvelle bibliothèque de l'analyseur reçoit les calculs d'extraction, séparés de l'écriture des fichiers ; l'ancien extracteur et le générateur la référencent (auteur, 1A). |
| D9 | Progression par échafaudage provisoire : sortie complète comparable dès G3, une famille convertie par tranche, échafaudage retiré à la fin (auteur, 2A). |
| D10 | Les tests du convertisseur ne sont pas copiés ; garantie par l'égalité de bout en bout et des tests ciblés par famille (auteur, 3A). |
| D11 | Les durées des deux chaînes sont mesurées et rapportées, sans seuil d'acceptation (auteur, 4A). |

## Points à valider (proposés par l'agent)

| Réf | Proposition |
|---|---|
| P1 | Dossier de travail hors dépôt pour les gros fichiers : `D:/development/repo/alundra-generator-work/` (extraction fraîche, projets A, A′ et B, manifestes ; plusieurs Go). Il n'est jamais indexé ; sa suppression en fin de chantier se fait seulement sur l'accord de l'auteur. |
| P2 | Référence : l'ancienne chaîne relancée depuis l'analyseur `3cde0f8` sur `D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted`, jamais la copie `data-extracted/` du dépôt. Chaque lancement (extraction, conversion, génération) écrit dans un dossier neuf et vide du dossier de travail, avec des chemins absolus et `--no-launch-profile` pour chaque exécutable (les profils de lancement de l'extracteur et du convertisseur pointent ailleurs). Comparaison par manifeste SHA-1 de tout le projet (outils copiés de `docs/plan-bgm-tick-pal-annexe/tools/` dans l'annexe) ; E = ce qui diffère entre deux lancements complets de l'ancienne chaîne (T0.2). `report.json` est comparé après une normalisation en deux temps : (1) dans chaque chaîne de `Messages`, `Warnings`, `WarningsByCategory` et `Errors`, la racine absolue de sortie du lancement est remplacée par `<OUT>` et sa racine d'entrée par `<IN>` (dossier `data-extracted-N` pour l'ancienne chaîne, chemin de l'image pour le générateur) ; (2) seuls les éléments JSON nommés un par un et mesurés non déterministes sont masqués (attendus : `Metrics.TotalDurationSeconds` et chaque valeur de `Metrics.PhaseDurationsSeconds`, `ConversionReport.cs:23-25`, `:134-136`) ; masquer une liste ou un objet entier est interdit. Toute autre différence fait échouer la tâche. Les chaînes tournent dans des processus séparés (état global : `EngineEnvironment.ProjectPath`, catalogue d'assets, options JSON statiques de l'extracteur). |
| P3 | La bibliothèque s'appelle `AlundraExtraction` (`alundra-datas-analyser/AlundraTools/AlundraExtraction/`, `net9.0-windows`, référence `AlundraEngine`), ajoutée à `Alundra.sln`. Elle reçoit les classes d'aide de l'extracteur, la partie calcul de chaque fonction d'extraction, **et tous les sérialiseurs et encodeurs du mode par défaut** (options JSON avec `ByteArrayAsNumbersConverter`, enregistrement PNG, écriture des WAV, export Tiled), en API publique ; l'extracteur ne garde que l'appel à cette API et l'écriture sur disque. Le générateur ne référence aucun projet exécutable de l'analyseur. Chaque déplacement est prouvé sans effet : extraction fraîche identique à celle de T0.2 (`diff -rq` vide, l'extraction étant mesurée répétable en T0.2). |
| P4 | Les lecteurs de l'analyseur reçoivent des entrées par octets **en plus** de leurs entrées par chemin, qui restent ; rien ne change pour le jeu (`AlundraGame`). |
| P5 | L'entrée par contenu du moteur s'ajoute à l'entrée par chemin, qui reste ; ADR du moteur au numéro libre au moment de la tâche ; tests dans `CasaEngine.Tests` (construit explicitement, il n'est pas dans la solution du moteur). |
| P6 | Ligne de commande du générateur : `alundra-project-generator <image .cue/.bin/.iso> <dossier de sortie> [--phase N] [--maps …] [--no-verify]`, mêmes phases et même `report.json` que le convertisseur ; la règle d'identification de la version France est mesurée sur les 9 images locales de l'étape 1 en T3.2, jamais supposée. |
| P7 | Échafaudage (D9) : un magasin en mémoire indexé par les mêmes chemins relatifs que `data-extracted/`, rempli avec les sérialiseurs et encodeurs d'`AlundraExtraction` (les mêmes que ceux de l'extracteur) ; dans la copie du convertisseur seulement, **tout** accès au dossier d'entrée passe par une interface sur ce magasin (`File.Exists`, `Directory.Exists`, `Directory.EnumerateFiles`, lectures, copies verbatim vers la sortie, décodage `new Bitmap(path)`). L'import Tiled du moteur passe par l'entrée par contenu de T2.1 : texte du `.tmj` et octets de l'image depuis le magasin, objet jeu de tuiles du moteur construit (pendant l'échafaudage) à partir du `.tsj` du magasin, puis (T7.1) directement depuis le modèle de jeu de tuiles d'`AlundraExtraction` ; aucun fichier intermédiaire n'est écrit sur disque, même temporaire. Chaque tranche G4-G7 retire sa famille du magasin ; T8.1 retire le magasin et l'interface. |
| P8 | Nouveau projet de tests `alundra-project-generator.Tests` : tests ciblés par famille et un test d'égalité de bout en bout opt-in (trait `Category=Generator`, variables d'environnement pour l'image et le manifeste de référence, échec explicite si elles manquent, jamais de saut silencieux). |
| P9 | Les défauts existants du convertisseur trouvés en route (par exemple `UiWriter.cs:286`) sont recopiés tels quels, pour garder l'égalité, et listés pour l'auteur dans « Points ouverts » ; ils ne sont pas corrigés dans ce chantier. |
| P10 | Périmètre : seul le mode par défaut de l'extracteur passe dans le générateur ; les modes d'analyse (`--trace-bgm`, `--render-bgm`, `--verify-bgm`, `--probe-portraits`, `--extract-movies`, etc.) restent dans l'ancien extracteur ; pistes XA et films non ajoutés (ADR-0076 reste un chantier à part). |
| P11 | Branches : `chantier/project-generator` dans le dépôt et dans les clones des sous-modules du worktree (analyseur depuis `3cde0f8`, moteur depuis `92d8e847`) ; chaque tâche committe dans le ou les dépôts qu'elle touche, puis met à jour le pointeur du parent ; jamais de push ; le rapatriement des branches de sous-modules et la fusion restent à l'auteur. |
| P12 | Licence : `AlundraEngine` dépend d'EPPlus (`Directory.Build.props:14`, `8.0.6`) ; sa licence n'est écrite nulle part dans le dépôt lu. Le générateur l'hérite par référence ; T0.1 relève la licence déclarée par le paquet et la signale à l'auteur, sans rien décider. |

## Règles d'exécution pour l'agent

- **Branches** : P11. Ne jamais committer sur `main` ni sur `master` d'un sous-module.
- **Une seule tâche à la fois**, icône `⏳` → `🚧` au début, `✅`, `🧪` ou `⚠️` à la fin avec une note de validation ;
  **un commit par tâche et par dépôt touché**, qui inclut la mise à jour de ce fichier ; message en anglais
  `type(area): summary`.
- **Commandes git** : une commande git par appel Bash, en `git -C "<chemin absolu Windows avec />"` (hook anti-`main`).
- **Ne jamais pousser** ; la fusion reste une décision de l'auteur.
- **Ne rien inventer** : toute API, tout fichier, toute règle vient du dépôt, d'une réponse de l'auteur ou d'une
  documentation citée ; tout chiffre est mesuré avec sa commande ou son script. Sinon ⚠️, question dans « Points
  ouverts », arrêt.
- **Build et tests** : chaque tâche construit ce qu'elle touche et lance les tests concernés au premier plan avec
  `--blame-hang-timeout`. 0 erreur sur les projets touchés (`AlundraEngine`, `AlundraExtraction`, `AlundraDataExtractor`,
  le générateur et ses tests, les projets du moteur touchés, `CasaEngine.Tests`) ; pour la solution de l'analyseur
  `Alundra.sln`, aucune erreur nouvelle par rapport à la base relevée en T0.1.
- **Preuve d'égalité** (état initial et commandes de T0.2, dossiers neufs et vides) : toute tâche qui touche l'analyseur
  prouve que l'extraction fraîche n'a pas bougé (`diff -rq` avec celle de T0.2, hors l'ensemble de différences
  d'extraction mesuré en T0.2, attendu vide) ; toute tâche qui touche le générateur à partir de G3 prouve que son projet
  égale le projet A hors E, `report.json` normalisé compris ; toute tâche qui touche le moteur prouve que l'ancien
  convertisseur produit encore le projet A hors E.
- **Ne jamais indexer** les modifications préexistantes de l'auteur ; `git add` fichier par fichier.
- **Langue** : plan en français ; code, commentaires, commits, README et ADR en anglais.
- **Disque** : aucune donnée du jeu dans les dépôts ; seulement des faits mesurés et des empreintes.

## Budget et retour arrière

Proposition de l'agent, validée avec le plan.

- **Essais par tâche** : au plus deux passes « corriger puis relancer la validation » après le premier échec ; ensuite
  ⚠️ et arrêt.
- **Durées** : jamais un critère d'acceptation (D11) ; elles sont seulement mesurées et rapportées. Garde contre les
  blocages : tests sous `--blame-hang-timeout` ; un lancement complet (extraction, conversion ou génération) qui ne se
  termine pas dans trois fois la durée mesurée en T0.2 pour l'étape équivalente est arrêté et la tâche passe en ⚠️ avec la
  question à l'auteur, sans jugement sur la sortie.
- **Retour arrière** : le travail vit sur les branches `chantier/project-generator` (parent et clones des sous-modules
  du worktree) et dans le dossier de travail P1 ; abandonner = ne pas fusionner, supprimer les branches et le worktree ;
  annuler une tâche = `git revert` de son ou ses commits. `main`, le checkout principal et ses sous-modules ne sont
  jamais touchés.

## Légende des statuts

- ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked.

## Validation globale

- Projets construits : projets touchés à 0 erreur (`AlundraEngine`, `AlundraExtraction`, `AlundraDataExtractor`,
  `CasaEngine.Tests`, `alundra-project-generator` et ses tests) ; `Alundra.sln` sans erreur nouvelle par rapport à T0.1.
- Tests : `CasaEngine.Tests` (filtre de la tâche moteur), `alundra-project-generator.Tests` (unitaires), puis le test
  `Category=Generator` avec l'image France et le manifeste de référence : vert.
- Ancien extracteur : extraction fraîche identique à celle de T0.2. Ancien convertisseur : projet identique au projet A.
- Générateur : projet égal au projet A hors E, `report.json` normalisé compris ; recherches de T8.1 conformes.
- Durées des deux chaînes rapportées (D11).
- `verifier` frais à la clôture (T8.2) : CONFIRMED.

---

## Phase 0 — Fondations et référence (G0)

### ✅ T0.1 — Worktree complet et branches

- Objectif : initialiser dans le worktree les sous-modules au commit enregistré (analyseur `3cde0f8`, moteur
  `92d8e847`, sous-modules imbriqués compris) selon `docs/plan-audio-mix-exact-muet.md:191-197`, créer
  `chantier/project-generator` dans chaque clone, construire l'ancienne chaîne (extracteur, convertisseur) et relever
  la licence déclarée du paquet EPPlus (P12).
- Validation : `git -C <sous-module> rev-parse --show-toplevel` pointe dans le worktree ; commits attendus ; extracteur
  et convertisseur construits à 0 erreur ; `Alundra.sln` construite à `3cde0f8` et sa liste d'erreurs relevée comme base
  (attendu : les 4 NU1605 de `t0.3-baseline.md:51-53`, à confirmer) ; licence EPPlus citée avec sa source.
- Commit : `chore(generator): worktree submodules, branches and old-chain build` (plan seul).
- Validation faite (2026-11-07) : cinq clones `--no-checkout` depuis le checkout principal puis `checkout --detach` du
  commit enregistré — analyseur `3cde0f8`, `alundra-datas-analyser/MGUI` `d3e0cd12`, moteur `92d8e847`,
  `CasaEngineMonogame/MGUI` `3db3c769`, `CasaEngineMonogame/NvgSharp` `9c0da031` ; `rev-parse --show-toplevel` de chacun
  dans le worktree ; branche `chantier/project-generator` créée dans les clones de l'analyseur et du moteur (MGUI et
  NvgSharp détachés, non touchés). Builds : `AlundraDataExtractor` Release 0 erreur ; convertisseur Debug 0 erreur ;
  `Alundra.sln` (Debug) **base : 4 erreurs, 0 avertissement**, toutes NU1605 à la restauration (MonoGame
  `Content.Builder.Task` et `Framework.DesktopGL` 3.8.5.1 → 3.8.4.1, exigés par MGUI) sur `AlundraGame` et
  `AlundraTools`, comme `t0.3-baseline.md:51-53`. Licence d'EPPlus 8.0.6 : le paquet déclare
  `<license type="file">license.md</license>` (`epplus.nuspec:7`) et `license.md` commence par « Polyform Noncommercial
  License 1.0.0 » (cache NuGet `~/.nuget/packages/epplus/8.0.6/`) ; signalé à l'auteur (O2), rien décidé.
  Espace disque au départ : 39 Go libres sur `D:` (96 % utilisés) ; en dessous de 10 Go libres, la tâche en cours passe
  en ⚠️ avec la question à l'auteur.

### ✅ T0.2 — Référence de l'ancienne chaîne et ensemble E

- Objectif : dans le dossier de travail (P1), deux lancements complets et indépendants de l'ancienne chaîne, chacun dans
  des dossiers neufs et vides : extraction de `Alundra (France)_extracted` par l'extracteur de `3cde0f8` vers
  `data-extracted-1` puis `data-extracted-2` (`--no-launch-profile`, chemins absolus, et `EntityNames.csv` suivi par
  l'analyseur déposé là où l'extracteur le cherche, `docs/plan-bgm-tick-pal-annexe/t0.3-baseline.md:36-41`) ; conversion
  de chacun vers les projets A (depuis `data-extracted-1`) et A′ (depuis `data-extracted-2`), aussi avec
  `--no-launch-profile` et des chemins absolus. Puis : ensemble de différences d'extraction = `diff -rq` des deux
  extractions (attendu vide) ; manifestes de A et A′ (outils copiés dans `ai-agent/tasks/project-generator/tools/`) ;
  E = ce qui diffère entre A et A′ ; pour `report.json` : l'inventaire de toutes ses chaînes qui contiennent un chemin
  absolu (racines), un chemin relatif ou un nom de fichier intermédiaire (au minimum `Messages[0]`, `[4]` et `[6]`),
  puis le script de comparaison normalisée de P2 (jetons `<OUT>`/`<IN>`, puis masque élément par élément) dans l'annexe,
  avec la liste exacte des éléments JSON masqués ; durées de chaque extraction et conversion ; comparaison informative
  de `data-extracted-1` avec la copie du dépôt.
- Validation : `ai-agent/tasks/project-generator/reference.md` donne l'état initial (dossiers vides), les commandes
  exactes, les durées, les empreintes des manifestes, l'ensemble de différences d'extraction, E, l'inventaire des
  chaînes à chemin et le masque élément par élément de `report.json` (aucune liste ni objet entier) ; les rapports
  normalisés de A et A′ sont égaux ; tout élément de E autre que les durées masquées est expliqué, sinon ⚠️ ; une chaîne
  qui cite un fichier intermédiaire au-delà de la racine (par exemple `<IN>/data/...`) reçoit une règle écrite dans
  `mapping.md` (T0.3) ou passe en ⚠️ ; le script échoue sur deux modifications faites à la main, testées séparément : un
  compteur changé, et un message ou avertissement changé ou supprimé (preuves notées).
- Commit : `test(generator): old-chain reference project and its exclusion set`
- Validation faite (2026-11-07) : détail dans `ai-agent/tasks/project-generator/reference.md`. Deux lancements complets
  (`run_old_chain.sh`, dossiers neufs, exécutables lancés directement, chemins absolus) : extraction 72,3 s et 85,4 s,
  conversion 65,9 s et 82,2 s ; extractions identiques (`diff -rq` : 0) ; projets de 24 083 fichiers au manifeste,
  **E = { `report.json` }** ; rapports égaux après normalisation (`compare_reports.py`), qui échoue sur un compteur, un
  avertissement et un message modifiés à la main ; inventaire : 16 chaînes à chemin ou nom de fichier sur 21, une seule
  racine absolue (`Messages[0]`), aucune chaîne sous la racine d'entrée. Informatif : l'extraction fraîche égale la copie
  `data-extracted/` du dépôt (0 différence). Écart à P1, consigné : le second lancement (`data-extracted-2`,
  `project-2`) est supprimé après la consignation de ses comparaisons, son manifeste gardé, et les sorties de
  vérification des tâches suivantes le seront de même, pour garder plus de 10 Go libres (27 Go après les deux
  lancements, 33 Go après suppression).

### ✅ T0.3 — Contrat de correspondance à `3cde0f8`

- Objectif : écrire `ai-agent/tasks/project-generator/mapping.md`, en trois sections :
  1. **Entrées** : tout ce que lit le mode par défaut de l'extracteur à `3cde0f8` — fichiers du disque (la liste des 9
     de « État vérifié » confirmée ou corrigée), CSV et tout autre fichier (dont `EntityNames.csv`) — avec fichier:ligne,
     et pour chacune la façon dont elle parviendra au générateur (octets lus par `PsxDiscImage`, ou fichier lié comme
     dans le convertisseur) ;
  2. **Correspondance** : pour chaque lecteur et rédacteur du convertisseur, les fichiers intermédiaires lus, les champs
     utilisés et leur source dans l'analyseur à `3cde0f8` (type et membre, ou fonction, fichier:ligne), et les valeurs
     calculées seulement à l'écriture (atlas, numérotation des tuiles Tiled, dédoublonnage des tuiles de fenêtre, rendu
     BGM, drapeaux de cellule…) ;
  3. **Octets de sortie** : pour chaque fichier intermédiaire qui finit tel quel ou en partie dans le projet (PNG, WAV,
     `.tmj`, et `Sprites/hero/hero_effects.json`, texte brut d'un sous-arbre imbriqué du JSON de carte écrit par
     `GetRawText`, `SpriteWriter.cs:1140`), le sérialiseur ou l'encodeur qui le produit et la méthode qui en reproduira
     les octets exacts — pour `hero_effects.json` : sa profondeur d'imbrication et ses options à `3cde0f8`, et la méthode
     retenue (par exemple sérialiser les enregistrements avec les options de l'extracteur puis préfixer chaque ligne
     intérieure de l'indentation de cette profondeur), à valider par le test ciblé de T6.1.
  Point de départ : les quatre cartographies de découverte (lues à `ec80ab1`), revérifiées ligne à ligne.
- Validation : chaque ligne porte une référence vérifiée à `3cde0f8` ; les contradictions de la découverte (sens de
  `MapMusicIndex`/`MapSoundGroupIndex`, `Frames` au-delà de `NumberOfFrames`, `Height ≥ 128` dans les drapeaux) sont
  tranchées par lecture ou mesure, ou deviennent des points ouverts.
- Commit : `docs(generator): field-level mapping from the converter inputs to the analyser objects`
- Validation faite (2026-11-07) : `ai-agent/tasks/project-generator/mapping.md`, assemblé par la session principale à
  partir de cinq éclaireurs en lecture seule à `3cde0f8` et d'un relecteur critique (25 lignes vérifiées, 24 vraies, une
  citation corrigée), puis vérifié par recherche. La correspondance champ par champ repose sur une règle vérifiée (les
  JSON intermédiaires sont la sérialisation `System.Text.Json` des objets de l'analyseur, options citées) et sur une table
  générée par `tools/converter_reads.py` (propriétés lues et noms de `data-extracted/` par fichier du convertisseur),
  plutôt que sur une ligne par champ. Entrées : 9 fichiers du disque confirmés, dont `DATA/ETC_RES.R` choisi par
  `PathHelper` (un seul `*.R` sur le disque France), plus `EntityNames.csv` côté extracteur et 12 fichiers du dépôt côté
  convertisseur ; `MapMusicIndex.csv` et `MapSoundGroupIndex.csv` sont des entrées. Mesures (`tools/measure_reference.py`) :
  483 cartes contiguës ; `Height` max 60, `Flags` max 1 006 899 265 (< `int.MaxValue`) ; aucun `Frames` plus long que
  `NumberOfFrames` ; 483 jeux de tuiles en 16 colonnes ; 45 musiques à `TickRate` 49,761 ; 961 effets dont 91 sautés ;
  277 tuiles de fenêtre aux (U0, V0) tous distincts ; 916 clés ETC en ordre numérique ; méthode de `hero_effects.json`
  vérifiée octet pour octet par substitut Python. Seul `Program.cs` a changé entre `ec80ab1` et `3cde0f8`. Ajout : un
  `.gitattributes` de l'annexe garde les scripts `.sh` en LF (Git Bash).

## Phase 1 — Bibliothèque d'extraction de l'analyseur (G1, D8)

### ✅ T1.1 — `AlundraExtraction` et classes d'aide

- Objectif : créer le projet (P3), y déplacer sans changement de comportement les classes d'aide de l'extracteur
  (`GameMapHelper`, `TiledMapExporter`, `FontCharTile`, `SpriteSheetTile`, `GameMapTilesheetLayout`,
  `ByteArrayAsNumbersConverter` et ce dont elles dépendent), l'extracteur la référençant.
- Validation : `AlundraExtraction` et `AlundraDataExtractor` à 0 erreur, `Alundra.sln` sans erreur nouvelle par rapport à
  la base T0.1 ; extraction fraîche identique à T0.2 (`diff -rq` vide).
- Commits : analyseur `refactor(extraction): AlundraExtraction library with the extractor helpers` ; parent : pointeur.
- Validation faite (2026-11-07) : projet `AlundraExtraction` (net9.0-windows, bibliothèque, référence `AlundraEngine`) ajouté
  à `Alundra.sln` (`dotnet sln add`) ; six fichiers déplacés par `git mv` (`GameMapHelper`, `TiledMapExporter`, `FontCharTile`,
  `SpriteSheetTile`, `GameMapTilesheetLayout`, `ByteArrayAsNumbersConverter`), espaces de noms inchangés ; rien d'autre
  à déplacer (aucune dépendance vers `Program` ni `Properties`). Visibilité : `FontCharTile` et `GameMapTilesheetLayout`
  `internal` -> `public`, `SpriteSheetTile` (sans modificateur) -> `public`. `AlundraDataExtractor` référence
  `AlundraExtraction`. Builds Release : `AlundraExtraction` 0 erreur, 2 avertissements (CS8625, CS8603 dans
  `GameMapHelper`) ; `AlundraDataExtractor` 0 erreur, 7 avertissements ; `Alundra.sln` : 4 erreurs, toutes NU1605
  (`AlundraGame`, `AlundraTools`), comme la base de T0.1. Extraction fraîche (`t1.1/data-extracted`) : 67 s, code 0,
  `diff -rq` avec `t0.2/data-extracted-1` vide.

### ✅ T1.2 — Séparer calcul et écriture

- Objectif : pour chaque fonction d'extraction du mode par défaut, mettre dans `AlundraExtraction` la partie calcul
  **et** le sérialiseur ou l'encodeur de chaque fichier produit (options JSON, PNG, WAV, Tiled), en API publique qui rend
  des objets, des images en mémoire, des échantillons ou des octets déjà encodés ; l'extracteur ne garde que l'appel à
  cette API et l'écriture sur disque ; ordre : texte et UI, audio, sprites et effets, cartes et Tiled. Une sous-tâche et
  un commit par famille.
- Validation : à chaque commit, extraction fraîche identique à T0.2.
- Commits : analyseur `refactor(extraction): <family> computation separated from file writing` ; parent : pointeurs.
- Famille 1/4 (texte et interface), faite le 2026-11-07, non commitée : infrastructure dans `AlundraExtraction`
  (espace de noms `AlundraExtraction`, `ExtractionInfrastructure.cs`) : `IExtractionSink.WriteBytes(relativePath, bytes)`
  (chemins en `/`, relatifs à la racine), `DirectorySink(root)`, `ExtractionJson.Options` (options de l'extracteur
  construites une fois : indenté, champs, `ByteArrayAsNumbersConverter`) et `ExtractionJson.Serialize<T>` (UTF-8 sans BOM),
  `ExtractionImages.EncodePng(Image)`. `TextAndUiExtraction.cs` : calculs `ComputeMemoryCardFrames`, `ComputeClosingImages`
  (nouvelle `ClosingExeInspector.EnumerateImages()`, additive, mêmes noms que `SaveAllImages`), `DecodeFont3WithWindClut`,
  `ComputeFont3Records`, `ComputeWind` (image et tuiles triées), `ComputeSortedEtcStrings`, `ComputeLoadingScreen` ; écritures
  `WriteMemoryCardFrames`, `WriteClosingImages`, `WriteBalance`, `WriteFont3AndWind`, `WriteEtcStrings`, `WriteLoadingScreen`.
  `Program.cs` : fonctions et tables de tuiles déplacées, options JSON via `ExtractionJson.Options` pour toutes les familles.
  Builds Release : `AlundraExtraction` 0 erreur, 2 avertissements propres ; `AlundraDataExtractor` 0 erreur, 7 ;
  `Alundra.sln` : seules erreurs NU1605 (`AlundraGame`, `AlundraTools`), comme la base. Extraction fraîche
  (`t1.2-f1/data-extracted`) : 69 s, code 0, `diff -rq` avec `t0.2/data-extracted-1` vide (PNG par flux mémoire identiques).
- Famille 2/4 (audio), faite le 2026-11-07, non commitée : `AlundraExtraction/AudioExtraction.cs` (espace de noms
  `AlundraExtraction`). Calculs : `AudioExtraction.ComputeMaxSoundIndex(soundBinPath)`, `ComputeBgmTrack(soundBinPath,
  soundIndex, tickProfile)` -> `BgmTrackResult` (Status Rendered/NoSequence/Failed/Silent, Message, Samples, Record
  `BgmExportRecord` ; moteur, mixeur et banque neufs par piste comme avant ; rendu, fondu de boucle et statistiques
  déplacés tels quels), `ComputeSfx(SoundBin)` -> `SfxExtraction` (Records, PCM des tons `SfxTonePcm`, compteurs).
  Encodeurs : `ExtractionAudio.EncodeStereoWav(short[], rate)`, `EncodeMonoWav(byte[] pcm, rate)`. Écritures :
  `WriteBgmTrack`, `WriteBgmManifest`, `ExtractBgm(soundBinPath, tickProfile, sink, log, notWritten)` -> `BgmSummary`
  (piste par piste ; `notWritten` reçoit le chemin des pistes muettes ou en échec : l'extracteur y supprime le fichier
  périmé, la bibliothèque ne supprime jamais), `WriteSfx`. `Program.cs` garde les enveloppes `ExtractDataFromBgm` /
  `ExtractDataFromSoundBin` (lignes de console, création des dossiers, `DeleteStaleBgm`) ; `--render-bgm` utilise
  `EncodeStereoWav`. Builds Release : `AlundraExtraction` 0 erreur, 3 avertissements propres (CS8625 de `new GameEngine(null!…)`
  déplacé, + les 2 de la famille 1) ; `AlundraDataExtractor` 0 erreur, 6 (un déplacé) ; `Alundra.sln` : seules erreurs NU1605
  (`AlundraGame`, `AlundraTools`). Extraction fraîche (`t1.2-f2/data-extracted`, `extract.log`) : 67 s, code 0,
  `diff -rq` avec `t0.2/data-extracted-1` vide ; journal identique à `t0.2/extract-1.log` hors chemin
  (« rendered=45 silent=1 failed=0 (of 46) », « sequencer=18 sfx=0 exporter=0 »).
- Famille 3/4 (sprites et effets), faite le 2026-11-07 (analyseur `3ce5e62`) : `GameMapHelper.SaveSpriteSheet`/`SaveEffectSheet`/
  `SaveWordCanvas` remplacées par `ComputeSpriteSheet(gameMap, mode)` -> `Bitmap` et `ComputeEffectSheet(gameMap)` -> `Bitmap?`
  (null sans quad d'effet), qui rangent et posent AtlasX/AtlasY comme avant sans rien écrire. `AlundraExtraction/SpriteExtraction.cs` :
  `ComputeSpriteSheetPng`, `ComputeEffectSheetPng` (octets PNG via `ExtractionImages.EncodePng`), `WriteAlundraMap(gameMap, mode,
  sink)` (`data/map_alundra_spritesheet.png`, `..._effectsheet.png`, `data/map_alundra.json`, dans cet ordre) et
  `WriteMapSheets(gameMap, id, mode, sink)` (`data/map_{id}_spritesheet.png`, `..._effectsheet.png`). Les portraits
  (`LoadDialoguePortraits`, `InventoryPortrait`) restent inchangés dans `Program.cs`/`GameMapHelper`. `Program.cs` : un
  `DirectorySink(extractionPath)` passé à `SaveAlundraMap` et `SaveMap` (le reste de `SaveMap` et la boucle des 483 cartes
  sont laissés à la famille 4). Builds Release : `AlundraExtraction` 0 erreur, 3 avertissements propres ; `AlundraDataExtractor`
  0 erreur, 6 ; `Alundra.sln` : seules les erreurs NU1605 (`AlundraGame`, `AlundraTools`). Extraction fraîche
  (`t1.2-f3/data-extracted`, `extract.log`) : 67 s, code 0, `diff -rq` avec `t0.2/data-extracted-1` vide, journal identique
  hors ligne « To ».
- Famille 4/4 (cartes et Tiled), faite le 2026-11-07 (analyseur `0733dac`) : `GameMapHelper.SaveTileSheet` devient
  `ComputeTileSheet(gameMap, tileAnimDescriptors)` -> `Bitmap` (rien d'autre ne l'appelait, pas de enveloppe).
  `TiledMapExporter.ExportMap` est scindée : `ComputeTiledMap(gameMap, mapId, tileAnimDescriptors, psxFramesPerSecond, mode)` ->
  `TiledMapResult` (`IDisposable`, détient l'image : `TilesetImageFileName`, `TilesetFileName`, `CompanionFileName`,
  `MapFileName`, `TilesetImage` (`Bitmap`), `Tileset` (`TiledTilesetJson`), `Companion` (`AlundraTiledCompanionJson`), `Map`
  (`TiledMapJson`) ; modèles publics, forme inchangée) et `TiledMapExporter.Serialize<T>(model)` (options `TiledJsonOptions`, UTF-8
  sans BOM). `AlundraExtraction/MapExtraction.cs` : `ComputeTileSheetPng`, `WriteTiledMap(gameMap, id, descriptors, fps, mode,
  sink)` (`data/tiled/map_{id}_tileset.png`, `.tsj`, `.alundra.json`, `.tmj`), `WriteMap(...)` (`data/map_{id}_tilesheet.png`,
  feuilles de sprites, `data/map_{id}.json`, puis Tiled) et `WriteAllMaps(datasBin, descriptors, fps, tiledMode, spriteMode, sink,
  log)` (map_alundra, portraits, boucle des 483 cartes, lignes « Extract map ... » via `log`). `Program.cs` garde
  `WriteLoadingScreen`, `EntityNames.Load`, `CreateTileAnimDescriptors` et la boucle finale `entitySpriteSheetIds` ; `SaveAlundraMap`
  et `SaveMap` supprimées. Builds Release : `AlundraExtraction` 0 erreur, 3 avertissements propres ; `AlundraDataExtractor` 0 erreur,
  6 ; `Alundra.sln` : seules les erreurs NU1605 (`AlundraGame`, `AlundraTools`). Extraction fraîche (`t1.2-f4/data-extracted`,
  `extract.log`) : 67 s, code 0, `diff -rq` avec `t0.2/data-extracted-1` vide ; journal identique hors ligne « To ». Aucun
  `log.txt` parasite dans le dossier source. `Alundra.sln` recompté par la session principale : « 4 Erreur(s) », toutes NU1605.
- Vérification de T1.2 entière (2026-11-07, au-delà de la validation demandée, qui ne couvre que le mode par défaut) :
  l'extracteur de référence (analyseur `3cde0f8`, clone neuf construit en Release) et le nouveau (arbre de la famille 4) ont
  tourné chacun dans un dossier neuf. Résultats identiques (sorties `diff -rq` ou `cmp`, journaux hors chemins) pour : extraction
  complète avec `--tiled-tileset-layout original --spritesheet-layout original --tick desktop60` (4 536 fichiers ; 74 s
  contre 99 s, durées relevées sans seuil) ; `--extract-sfx` (997 fichiers) ; `--extract-bgm` (46) ; `--probe-portraits` ;
  `--render-bgm`, `--trace-bgm`, `--verify-bgm` (`--bgm-index 1 --frames 600`) ; sans argument ; options invalides (même
  exception, même code 127, mêmes sorties partielles ; seules les lignes de pile diffèrent). Non lancé : `--extract-movies`
  (code non touché par le diff). Relecture adverse du diff `3cde0f8..` : aucun constat haut ou moyen ; trois constats bas,
  tous sur des exécutions qui échouent déjà (l'exception et le code de sortie restent les mêmes) : F1, l'export Tiled d'une
  carte calcule ses quatre sorties avant d'en écrire une ; F2, les WAV d'effets sonores sont écrits après le décodage de tous ;
  F3, les dossiers `ui/`, `closing/` et `memorycard/` naissent à la première écriture. Disposition : DEFER (P3, aucune
  différence sur une exécution qui réussit ; le calcul séparé de l'écriture est l'objet même de T1.2). Journaux et diff gardés
  dans le dossier temporaire de la session (`scratchpad/t1.2-verify/logs`), sorties supprimées.

### ✅ T1.3 — Entrées par octets des lecteurs

- Objectif : `DatasBin`, `SoundBin` (sans réouverture du fichier), `AlunCdExe`, `ClosingExeInspector`, `BalanceBin`,
  `EtcResR`, `EtcResUsa`, `Font3` et la lecture de `FONT3.TIM` reçoivent une entrée par octets en plus de leur entrée par
  chemin (P4) ; le nom logique d'un fichier, quand il sert à nommer une sortie, est passé explicitement.
- Validation : extraction fraîche identique à T0.2 en passant par les nouvelles entrées (lecture des fichiers du disque
  listés en section « Entrées » de `mapping.md`, en octets) ; solution de l'analyseur construite.
- Commits : analyseur `feat(engine): byte-array entry points for the disc file readers` ; parent : pointeur.
- Validation faite (2026-11-07, analyseur `c634d76`) : entrées par octets ajoutées à côté des entrées par chemin, qui gardent leur
  comportement (mêmes ouvertures de fichier ; le corps d'analyse est partagé par une méthode privée). `AlundraEngine` :
  `DatasBin(byte[] datasBin)` (`Binfile` devient `string?`, null par cette entrée ; `OpenBin()` rend un lecteur sur un
  `MemoryStream` en lecture seule du même tableau, sans copie), `SoundBin(byte[] soundBin)` (plus aucune réouverture :
  `ScanSoundBinSections`, les lectures du constructeur, `ReadRange`, `OpenMapVab` passent par `OpenSoundBin()`),
  `BalanceBin(byte[] balanceBin, string fileName)`, `EtcResR(byte[] etcRes, string fileName)`, `EtcResUsa(byte[] etcRes,
  string fileName)`, `AlunCdExe(byte[] alunCdExe)` (mêmes offsets, même `catch` global ; les quatre champs perdent `readonly`
  pour garder l'affectation champ par champ), `ClosingExeInspector(byte[] closingExe)`, `Font3(byte[] font3Tim, byte[]
  windCl, byte[] windTx)`. `ClosingEngine.cs:167` et les autres appelants restent sur les entrées par chemin.
  `AlundraExtraction` : `AudioExtraction.ComputeMaxSoundIndex(byte[])`, `ComputeBgmTrack(byte[], int, SequencerTickProfile)`
  (un `SoundBin` neuf par piste, du même tableau), `ExtractBgm(byte[], SequencerTickProfile, IExtractionSink, Action<string>,
  Action<string>)` ; `TextAndUiExtraction.DecodeFont3WithWindClut(byte[] font3Tim, byte[] windCl, int)` et
  `WriteFont3AndWind(Font3, StaticVariables, byte[] font3Tim, byte[] windCl, IExtractionSink)` (les surcharges par dossier
  délèguent aux octets : mêmes octets lus). `AlundraDataExtractor`, mode par défaut seulement : `ReadDiscFiles` lit les neuf
  fichiers une fois (`File.ReadAllBytes`), puis lecteurs et extractions sont construits depuis les octets ; les sous-commandes
  restent sur les chemins. Point mesuré : `data/BALANCE.BIN.json` sérialise `BalanceBin.FileName` ; passer le nom court
  `BALANCE.BIN` change ce fichier (premier essai : `diff -rq` non vide, ce seul fichier), donc le chemin complet tel que
  l'entrée par chemin le construit est passé en nom logique (les noms de sortie viennent de `Path.GetFileName`). Pas de projet
  de test dans l'analyseur : aucun test unitaire ajouté. Builds Release (`--no-incremental`) : `AlundraEngine` 0 erreur, 609
  avertissements (base 601 ; +8 CS8618 des nouveaux constructeurs : `AlunCdExe` 4, `Font3` 3, `SoundBin` 1) ;
  `AlundraExtraction` 0 erreur, 3 propres ; `AlundraDataExtractor` 0 erreur, 7 propres (base 6 ; +1 CS8625, `null` du
  `GameEngine` dans le nouveau `CreateGameEngine`) ; `Alundra.sln` : « 4 Erreur(s) », toutes NU1605 (`AlundraGame`,
  `AlundraTools`), comme la base. Extraction fraîche (`t1.3/data-extracted-2`, `extract-2.log`) : 81 s, code 0, `diff -rq` avec
  `t0.2/data-extracted-1` vide, journal identique hors ligne « To ». Le premier essai (`t1.3/data-extracted`, 82 s) est resté
  sur disque, non supprimé. `log.txt` de 0 octet dans le dossier de l'extracteur (`bin/Release/net9.0-windows`), aucun dans
  le dossier source.
- Vérification (2026-11-07, session principale et vérificateurs) :
  - Essai sur un dossier qui ne contient **que** les neuf fichiers du disque (copies vérifiées par `cmp` ; DATAS.BIN
    109 103 104 octets, SOUND.BIN 12 185 600, CLOSING.EXE 1 669 120, ALUN_CD.EXE 700 416, FONT3.TIM 32 832, WIND.TX 32 768,
    BALANCE.BIN 11 169, ETC_RES.R 10 757, WIND.CL 512) : code 0, 110 s ; 4 536 fichiers, un seul diffère de
    `t0.2/data-extracted-1` : `data/BALANCE.BIN.json`, par sa seule propriété `FileName`, qui contient le chemin absolu du
    dossier d'entrée (déjà vrai avant le chantier) ; identique octet pour octet après substitution de ce chemin ; journal
    identique hors lignes 1-2 (chemins). Deux exécutions sur ces neuf fichiers : sorties identiques entre elles. Le mode par
    défaut ne lit donc aucun autre fichier du disque.
  - Ce champ ne gêne pas le générateur : le convertisseur le retire explicitement (`UiWriter.cs:275`, « an absolute path from
    the extractor's machine ») et `rg` ne trouve aucune occurrence du dossier d'entrée dans le projet A. Le générateur pourra
    passer à `BalanceBin` le nom logique `BALANCE.BIN`.
  - Relecture adverse : CONFIRMED (entrées par chemin inchangées pour tous les appelants ; entrées par octets au même état ;
    aucun état partagé mutable ; noms de sortie inchangés). Trois constats bas, disposition DEFER (P4, aucune différence de
    sortie) : F1, la formule « ne lit plus rien par chemin » est trop large, `EntityNames.csv` (fichier du dépôt, pas du
    disque) reste lu par `GameEngine.InitializeEngine` comme avant ; F2, un `ALUN_CD.EXE` absent échoue désormais dès
    `ReadDiscFiles` (`FileNotFoundException`) au lieu d'une `NullReferenceException` plus loin, sans sortie dans les deux cas ;
    F3, les quatre champs image d'`AlunCdExe` ne sont plus `readonly` (aucun appelant n'y écrit).
  - `Alundra.sln` échoue à la restauration (NU1605, base), donc `AlundraGame` et `AlundraTools` n'y sont pas compilés. Essai
    complémentaire `dotnet build AlundraTools/AlundraTools.csproj -c Release -p:NoWarn=NU1605` : `AlundraGame` s'arrête sur
    deux erreurs étrangères à T1.3 (`FrmGameDebugPanelController.cs:6` et `:463`, types MGUI `Fill_Brushes`/`IFillBrush`
    absents du paquet MGUI résolu ; le sous-module MGUI de l'analyseur n'est pas initialisé dans ce clone) ; aucune erreur
    dans les fichiers touchés par T1.3, et `AlundraTools`, qui dépend d'`AlundraGame`, n'est pas compilé. Le jeu reste sur les
    entrées par chemin (P4).

## Phase 2 — Import Tiled du moteur par contenu (G2, D5)

### ✅ T2.1 — Entrée par contenu

- Objectif : une surcharge d'import qui reçoit le texte du `.tmj` (un fichier du projet : le convertisseur le recopie
  tel quel, `TileMapWriter.cs:61`), un résolveur des jeux de tuiles externes qui rend **un objet jeu de tuiles du modèle
  d'import du moteur, jamais du texte** (le `.tsj` n'est pas un fichier du projet : en faire du texte en mémoire serait
  une donnée intermédiaire, D1), et les octets de l'image ; elle produit les mêmes `.tileset`, `.tileMap` et `.texture`
  que l'entrée par chemin (P5) ; ADR du moteur.
- Validation : tests `CasaEngine.Tests` : pour plusieurs cartes synthétiques, l'import par contenu et l'import par
  chemin écrivent des fichiers identiques ; l'ancien convertisseur, inchangé, produit encore le projet A hors E.
- Commits : moteur `feat(editor-services): Tiled map import from content` + ADR ; parent : pointeur.
- Validation faite (2026-11-07) : API `TiledMapImporter.ImportJson(mapJsonText, mapFilePath, resolveExternalTileset)`,
  `TiledMapImporter.ReadTilesetJson(tilesetJsonText, tilesetFilePath, firstGid, mapTileWidth, mapTileHeight)`,
  `TiledExternalTilesetRequest` (`Source`, `FilePath`, `FirstGid`, `MapTileWidth`, `MapTileHeight`) et
  `EditorAssetImportService.ImportTiledMapContent(mapJsonText, mapFilePath, resolveExternalTileset, readImage, destinationFilePath)` ;
  un seul chemin : l'entrée par chemin d'un `.tmj` passe par `ImportJson` avec un résolveur qui lit le `.tsj`. ADR du moteur
  `docs/decisions/0078-the-tiled-json-map-import-has-a-content-entry.md` (+ index). Tests
  `CasaEngine.Tests/EditorServices/TiledMapContentImportTests.cs` : 12 tests (6 cartes en équivalence octet à octet chemin contre
  contenu, 2 avec sources dans le projet, résolveur construit à la main, taille de tuile fausse, `readImage` nul, `.tsj` absent).
  Suite complète : 4380 réussis, 0 échec, 0 ignoré. Mutations réelles, toutes détectées puis source restaurée (empreintes
  identiques) : octets d'image altérés (9 échecs), `firstGid` forcé à 0 (10 échecs), contrôle de taille après résolveur supprimé
  (1 échec), `readImage` nul traité comme vide (1 échec). Builds : deux solutions du moteur, tests et convertisseur à 0 erreur.
- Correctifs de relecture (F1, F2, F3, F5), 2026-11-07 :
  - F1 : en mode contenu, `ImportTexture` écrit toujours les octets rendus (`File.WriteAllBytes`, écrase) même quand le chemin
    logique de l'image est le chemin de destination ; le mode chemin est inchangé. Doc XML et ADR-0078 précisées.
  - F2 : les tests d'équivalence font tourner le côté contenu (projet B) sans aucun fichier source : dossier source jamais écrit
    (vérifié avant et après), `.tsj` servi par un dictionnaire mémoire puis `ReadTilesetJson`, images servies par un dictionnaire
    mémoire clé par chemin logique ; le projet A (import par chemin) lit des sources écrites sur disque. Variantes « sources dans
    le projet » adaptées : les fichiers sources de A sont exclus de la comparaison (ce ne sont pas des sorties).
  - F3 : contrat du résolveur documenté (doc XML de `ImportJson` et `ImportTiledMapContent`, ADR) ; tests : résolveur nul ->
    `InvalidOperationException` « The resolver returned no tileset for 'sets/ground.tsj'. » ; `FileNotFoundException` du résolveur
    propagée telle quelle (même instance).
  - F5 : après le résolveur, `FirstGid` différent de la demande -> `InvalidOperationException` nommant la source et les deux valeurs
    (commentaire : jamais déclenchée par l'entrée par chemin) ; test avec une référence construite à la main de `FirstGid` 7.
  - Nouveaux tests (5) : `ContentImport_WhenTheLogicalImagePathIsTheDestinationTexture_WritesTheReturnedBytesWithNoFileThere`,
    `..._OverwritesAStaleFile`, `ContentImport_ThrowsInvalidOperationWhenTheResolverReturnsNull`,
    `ContentImport_LetsAnExceptionOfTheResolverReachTheCaller`, `ContentImport_ThrowsInvalidOperationWhenTheResolvedTilesetHasAWrongFirstGid`.
  - Mutations réelles (source restaurée, md5 identiques) : m1 (copie `File.Copy` depuis `sourceTexturePath` en mode contenu) : 11
    échecs (les 6 + 2 + 1 d'équivalence et les 2 tests F1) ; m2 (`.tsj` relu depuis `request.FilePath` sur disque) : 12 échecs
    (équivalences dont `external`, `animations`, `flips`, `collisionsAndProperties`, `mixed`, résolveur à la main, sources dans le projet,
    plus FirstGid, F1 et `readImage` nul, tous par fichier absent).
  - Tests : ciblés 24/24 ; suite complète 4385 réussis, 0 échec, 0 ignoré. Builds : solution éditeur, tests, convertisseur à 0 erreur.
- Vérification et clôture (2026-11-07, moteur `84f9a2cc`) :
  - Ancien convertisseur, inchangé, reconstruit sur le moteur modifié (DLL plus récentes que les sources, `cmp` égal à la DLL du
    moteur), lancé sur `t0.2/data-extracted-1` dans un dossier neuf : avant correctifs (`t2.1/project`) code 0, 73,6 s, 24 083
    fichiers, manifeste `714de8d2…` ; après correctifs (`t2.1-fix/project`) code 0, 72,9 s, 24 083 fichiers, manifeste
    `7097a93c…`. Les deux fois : `diff_manifests.py` contre `manifest-1.sha1` : seul `report.json` change (code 0) ;
    `compare_reports.py` : « equal after normalization » (code 0) ; aucune « Tiled import failed » ; lignes « Output: 24082
    files, 1868,96 MB » et « Verification: PASSED (20132 loaded, 2477 existence-checked) » identiques à A. Projets supprimés
    après consignation, manifestes et journaux gardés.
  - Relecture adverse avant correctifs : CONFIRMED pour l'entrée par chemin ; F1 (P2, introduit : image non écrite quand son
    chemin logique est la destination) et F2 (P2 : tests d'équivalence avec sources sur disque) confirmés par contre-vérification
    puis corrigés ; F3 (contrat du résolveur, regradé P3) et F5 (P3, `FirstGid` non contrôlé) corrigés dans la même passe, l'API
    étant nouvelle ; F4 (P3 : le catalogue de B est pré-amorcé avec les entrées de A, ce qui masque les noms d'assets calculés par
    l'entrée par contenu) : DEFER, le cœur qui nomme est partagé par les deux entrées et l'usage réel (convertisseur, générateur)
    pré-amorce aussi le catalogue.
  - Vérificateur neuf après correctifs : CONFIRMED (F1, F2, F3, F5 corrigés ; entrée par chemin conforme à `HEAD` ; ADR et doc XML
    conformes ; tests ciblés 24/24 relancés par lui).


### ✅ T3.1 — Projet copié

- Objectif : `alundra-project-generator/` = copie des sources du convertisseur de `main` (`45665e60`), de `maps.json` et
  des liens vers les 11 CSV ; nouveaux `Program` et options (P6) ; références `PsxDiscImage`, `AlundraExtraction`,
  moteur ; projet de tests `alundra-project-generator.Tests` (P8) ; les deux ajoutés au `.slnx`.
- Validation : build ; `dotnet sln … list`.
- Commit : `feat(generator): project copied from the converter, new command line`
- Validation faite (2026-11-07) :
  - Fichiers : `alundra-project-generator/` = 53 `.cs` aux mêmes chemins relatifs + `maps.json`, copiés par `cp` (`cmp` identique
    à la source ; `git diff 45665e60 -- alundra-casaengine-project-converter` vide avant la copie). Pas de `bin/`, `obj/`, csproj
    du convertisseur ni `Properties/launchSettings.json` (ses profils visent les dossiers du convertisseur : le générateur n'en a
    pas). Nouveaux : `alundra-project-generator.csproj` (même forme que le convertisseur, mêmes 11 liens CSV et mêmes références
    moteur/MGUI, plus `PsxDiscImage` et `AlundraExtraction`, `RootNamespace` `alundra_project_generator`).
  - Décision de la session principale : les fichiers copiés gardent leurs espaces de noms (`AlundraCasaEngineProjectConverter...`)
    et leur contenu, pour qu'un correctif du convertisseur se porte par `diff` (conséquence de l'ADR-0139) ; seuls `Program.cs`
    et `CliOptions.cs` diffèrent de la copie.
  - Ligne de commande (P6) : `alundra-project-generator <image .cue/.bin/.iso> <outputDir> [--phase N] [--maps 0,4,10] [--no-verify]` ;
    `CliOptions.ImagePath` remplace `InputDirectory`, extension refusée si ni `.cue`, `.bin`, `.iso` (insensible à la casse).
    `Program.cs` : analyse, refuse une image absente (code 1), affiche une ligne « pas encore câblée (T3.3) » et rend 2 ; il
    n'appelle pas encore le code de phases des rédacteurs copiés (laissé intact).
  - Tests : `alundra-project-generator.Tests` (xunit, mêmes versions), `CliOptionsTests` écrits pour le générateur : 22/22 verts
    (`dotnet test --no-build --blame-hang-timeout 5m`). Pas de test de bout en bout (T3.3).
  - Exe (dossier de sortie comme répertoire courant) : sans argument → usage, code 1 ; image absente → code 1 ; mauvaise
    extension → code 1 ; image France existante → ligne « pas câblée », code 2, dossier de sortie non créé. Les 11 CSV et
    `maps.json` sont dans `bin/` et identiques (`cmp`) à leurs sources.
  - Builds : le `.slnx` complet, 0 erreur, avant et après (références de base : 262 avertissements au départ ; le build final
    était incrémental, donc sans avertissements réaffichés) ; `dotnet sln list` montre les deux nouveaux projets
    (`dotnet sln add --include-references false`, pour ne pas ajouter les projets référencés au `.slnx`).
  - Vérificateur neuf : CONFIRMED (`diff -rq` hors `bin`, `obj`, `Properties` et csproj : seuls `CliOptions.cs` et `Program.cs`
    diffèrent, 53 `.cs` de chaque côté ; csproj comparés élément par élément ; ancien convertisseur et ses tests inchangés ; 22/22
    relancés ; CSV et `maps.json` identiques). Deux remarques P4, DEFER : un troisième argument positionnel est ignoré sans message,
    comme dans le convertisseur ; les codes de sortie de `Program.cs` ne sont vérifiés qu'à la main (les tests de T3.2 et T3.3 les
    couvriront).

### ✅ T3.2 — Identification de la version France

- Objectif : mesurer sur les 9 images locales, par `PsxDiscImage`, ce qui distingue la version France (par exemple la
  ligne `BOOT` de `SYSTEM.CNF`) ; règle choisie sur la mesure ; refus explicite des autres images.
- Validation : tests sur les 9 images (opt-in) : France acceptée, les 8 autres refusées avec le message attendu.
- Commit : `feat(generator): accept the French disc only`
- Validation faite (2026-11-07) :
  - Mesure (annexe `t3.2-measure/`, `measure.txt`, `PsxDiscImage`, SHA-1 des données utilisateur ; recoupée par `sha1sum` du
    dossier extrait France) :

    | Image | BOOT trouvé | Décision |
    |---|---|---|
    | alundra-fr | `cdrom:\SLES_011.98;1` | acceptée |
    | alundra-es | `cdrom:\SLES_012.58;1` | refusée (mêmes exécutables que la France, `DATAS.BIN` et `ETC_RES.R` diffèrent) |
    | alundra-us-v11, alundra-v11 | `cdrom:\SLUS_005.53;1` | refusées (fichiers mesurés identiques entre les deux) |
    | alundra-jp | `cdrom:\SCPS_100.35;1` | refusée |
    | ff7-us-d1 | `cdrom:\SCUS_941.63;1` | refusée |
    | pe-us-d1 | `cdrom:\SLUS_006.62;1` (`BOOT=` sans espaces) | refusée |
    | psx-runtime-44, psx-tools-35 | pas de `SYSTEM.CNF` | refusées |

  - Règle : image acceptée seulement si (1) `SYSTEM.CNF` existe et sa valeur `BOOT` est exactement `cdrom:\SLES_011.98;1`, et
    (2) les neuf fichiers d'entrée existent avec exactement les SHA-1 de la France. Raison : la ligne `BOOT` sépare les neuf
    images (une règle sur l'exécutable seul accepterait l'Espagne, qui a les mêmes exécutables) ; les SHA-1 garantissent que les
    données sont le dump France d'origine sur lequel les constantes de l'analyseur et le projet A ont été validés (une image
    France modifiée serait sinon acceptée).
  - API (`alundra-project-generator/FrenchDisc.cs`, espace de noms `AlundraProjectGenerator`) : `DiscFileRole`,
    `DiscFileReference(Role, Path, Sha1)`, `DiscReference(boot, files)` (`DiscReference.French` par défaut, injectable),
    `FrenchDiscFiles` (`Boot`, `DatasBin`, `BalanceBin`, `SoundBin`, `EtcResR`, `AlunCdExe`, `ClosingExe`, `Font3Tim`, `WindCl`,
    `WindTx` : les octets, pour T3.3), `DiscIdentification` (`IsAccepted`, `Files`, `Message`),
    `FrenchDisc.Identify(Func<string, byte[]?> readFile, DiscReference)`, `FrenchDisc.Read(imagePath[, reference])` (exceptions
    `DiscImageFormatException`, `Iso9660Exception`, `CueParseException`, `DiscLayoutException`, `IOException` -> refus
    « Cannot read the disc image: … »), `FrenchDisc.ParseBoot(byte[])`. `Program.cs` : refus sur stderr, code 1 ; acceptée ->
    ligne « pas câblée (T3.3) », code 2.
  - Tests : unitaires (`FrenchDiscTests`) et disque réel (`FrenchDiscRealDiscTests`, trait `Category=RealDisc`,
    `PSXDISCIMAGE_REALDISC_PATHS`, échec explicite si variable, fichier, id ou chemin manquent). Sans `RealDisc` : 60/60
    (94 ms). `RealDisc` avec le fichier d'exemple : 9/9 (363 ms) ; sans la variable : échecs nommant la variable. Suite
    entière : 69/69. Le `.csproj` de l'annexe avait un commentaire XML invalide (`--`), corrigé ; il se construit (0 erreur).
  - Exe (dossier de l'exe comme répertoire courant) : France -> « pas câblée », code 2 ; Espagne -> `Unsupported disc: BOOT is
    'cdrom:\SLES_012.58;1' but 'cdrom:\SLES_011.98;1' is expected; only the French Alundra disc is supported.`, code 1 ; FF7 ->
    même message avec `SCUS_941.63`, code 1 ; dossier de sortie non créé.
  - Mutation : un SHA-1 de `ALUN_CD.EXE` modifié d'un chiffre -> le test France échoue (8/9 verts, les autres sont refusés
    avant le calcul des empreintes) ; source restaurée (md5 identique), 69/69 de nouveau.
  - Vérificateur neuf : CONFIRMED. Les neuf couples (chemin, SHA-1) du code sont comparés mécaniquement à `measure.txt` :
    identiques. 9/9 et 60/60 relancés par lui. Aucun contournement trouvé : empreinte sur exactement `Size` octets, ceux qui sont
    rendus ; recherche de chemin insensible à la casse et au `;1`, mais toujours suivie de l'empreinte ; valeur `BOOT` comparée
    exactement ; les neuf fichiers toujours vérifiés. Fichiers non-image et `.cue` cassés -> refus « Cannot read the disc image »,
    code 1. Trois images fabriquées à la main font encore échouer le programme par une exception non gérée : O3, P3, DEFER.
    Remarque P4 : la boucle d'empreintes du test France ne prouve les constantes qu'avec la comparaison à `measure.txt` et
    l'acceptation ; c'est le cas.

### ✅ T3.3 — Chaîne complète par échafaudage

- Dépend de T1.2, T1.3 (API d'`AlundraExtraction`, entrées par octets) et de T2.1 (import Tiled par contenu, P7).
- Objectif : image → octets des fichiers du disque de la section « Entrées » de `mapping.md` → objets de l'analyseur →
  calculs et encodeurs d'`AlundraExtraction` → magasin en mémoire (P7) → code copié qui lit le magasin par l'interface,
  import Tiled par contenu → projet B, dans un dossier neuf et vide ; les entrées hors disque (CSV, `maps.json`)
  arrivent comme dans le convertisseur, selon la même section.
- Validation : manifeste de B égal à celui de A hors E ; `report.json` normalisé égal (script de T0.2), dont aucune
  erreur « Tiled import failed » ; les `.tileMap`, `.tileset`, `.texture` et PNG de jeux de tuiles de toutes les cartes
  présents et égaux à ceux de A ; durée de la génération relevée.
- Commit : `feat(generator): end-to-end generation through the transitional in-memory store`
- T3.3a, orchestration de l'extraction par défaut dans AlundraExtraction (2026-11-07) :
  - API (`AlundraExtraction/DefaultExtraction.cs`, namespace `AlundraExtraction`) : `public sealed record
    DefaultExtractionInputs(byte[] DatasBin, byte[] BalanceBin, string BalanceBinName, byte[] SoundBin, byte[] EtcRes, string
    EtcResName, byte[] AlunCdExe, byte[] ClosingExe, byte[] Font3Tim, byte[] WindCl, byte[] WindTx)` (même sens que l'ancien
    `DiscFiles`) et `public static void DefaultExtraction.Write(DefaultExtractionInputs inputs, TiledTilesetLayoutMode
    tiledTilesetLayoutMode, SpriteSheetLayoutMode spriteSheetLayoutMode, SequencerTickProfile tickProfile, IExtractionSink
    sink, Action<string> log, Action<string> notWritten)`. Elle construit les lecteurs depuis les octets, appelle
    `InitializeEngine`, puis écrit dans l'ordre du mode par défaut : cartes mémoire, images de fermeture, balance, font3 et
    wind, chaînes ETC, écran de chargement, `EntityNames.Load(French)`, `WriteAllMaps`, effets sonores (`ComputeSfx`,
    `WriteSfx`, deux lignes), musiques (ligne « Extract BGM », `ExtractBgm`, ligne de résumé, `VoicePitchGuard.FormatReport()`).
    Chaque ligne de console passe par `log`, mêmes textes, même ordre.
  - Extracteur : `ReadDiscFiles` inchangé dans sa lecture, il rend maintenant `DefaultExtractionInputs` (le record privé
    `DiscFiles` est supprimé) ; le mode par défaut lit les options, crée `sound/sfx` et `sound/bgm`, puis appelle
    `DefaultExtraction.Write` avec un `DirectorySink`, `Console.WriteLine` et `DeleteStaleBgm`. Code mort retiré :
    `CreateGameEngine(DiscFiles, ...)`, `ExtractDataFromDatasBin`, la surcharge `ExtractDataFromBgm(byte[], ...)`. Sous-commandes
    inchangées.
  - La boucle d'affichage `entitySpriteSheetIds` de l'ancien `ExtractDataFromDatasBin` n'affichait rien : le dictionnaire n'est
    jamais rempli (le code qui le remplissait est en commentaire dans `GetEntitySpriteSheets`, qui n'est appelée par personne
    dans le mode par défaut) ; elle n'est donc pas reprise.
  - Résultats : `AlundraExtraction` Release 0 erreur, 4 avertissements (base 3 : +1 CS8625, le `null` du `GameEngine` y est
    passé) ; `AlundraDataExtractor` Release 0 erreur, 6 avertissements (base 7 : -1 pour la même raison) ; `Alundra.sln` :
    « 4 Erreur(s) », toutes NU1605. Extraction fraîche (`t3.3a/data-extracted`, `extract.log`), exe Release lancé depuis son
    dossier : code 0, 110 s, 4 536 fichiers, `diff -rq` avec `t0.2/data-extracted-1` vide, journal identique à `extract-1.log`
    hors ligne « To ». Rien supprimé.
- T3.3b, générateur de bout en bout par le magasin en mémoire (2026-11-07) :
  - Conception (décidée par la session principale) : `Scaffold/MemorySink.cs` (`IExtractionSink`, octets par chemin relatif en `/`,
    insensible à la casse, aucun fichier sur disque), `Scaffold/IInputStore.cs` + `MemoryInputStore.cs` (interface d'entrée sur le
    magasin), `Scaffold/InputFiles.cs` (porteur statique ambiant, posé par `Program`), `Scaffold/GlobalUsings.cs` (un `global using`
    pour ne pas toucher les `using` des fichiers copiés). Tout est transitoire (P7), retiré par T8.1. La racine d'entrée passée aux
    rédacteurs est la RACINE VIRTUELLE = chemin de l'image (jeton `<IN>` du rapport = chemin de l'image) ; `MemoryInputStore` fait
    `Path.GetFullPath`, relatif à la racine, séparateurs `/` ; un chemin hors racine lève `InvalidOperationException`
    (`IsUnderRoot` seul le teste). Octets de sortie des copies = octets du magasin (`File.WriteAllBytes`). `OpenBitmap` =
    `new Bitmap(MemoryStream)` ; le flux est lié à la vie du `Bitmap` par un `ConditionalWeakTable`. `ReadAllText` = `StreamReader`
    UTF-8 avec détection de BOM, comme `File.ReadAllText`.
  - `Program.cs` : analyse, image existante, `FrenchDisc.Read` (refus : stderr, code 1), `DefaultExtraction.Write` (entrées de
    `FrenchDiscFiles`, noms `BALANCE.BIN` et `ETC_RES.R`, `Compact`, `Compact`, `SequencerTickProfile.PalBinary`, `notWritten`
    vide) vers un `MemorySink`, durée affichée sur la console seulement (aucune phase ni champ ajouté à `report.json`), puis le
    flux du convertisseur à l'identique (`maps.json`, phases 0 à 9, vérification, rapport, résumé, code de sortie). Lignes de
    console « Image » au lieu de « Input ».
  - Sites d'entrée recâblés vers `InputFiles` (appels, `grep -c "InputFiles\."` par fichier) : Readers : `BackdropReader` 1,
    `CellMetadataReader` 3, `EffectBankReader` 1, `EventCodeReader` 1, `SoundManifestReader` 2, `SpriteBankReader` 7,
    `StringTableReader` 2, `TileSetGidMapReader` 2, `UiSpriteReader` 1 ; Writers : `AudioWriter` 7, `BackdropWriter` 1,
    `CellMetadataWriter` 3, `EffectWriter` 4, `EventCodeWriter` 1, `FontWriter` 2, `MapDiscovery` 2, `NavigationWriter` 1 (deux
    existences dans une ligne), `SpriteWriter` 2, `TextureAssetWriter` 3, `TileMapWriter` 8, `UiBoxWriter` 2, `UiWriter` 6,
    `WorldWriter` 2, `YarnDialogueWriter` 3. Total 70 appels (31 `Exists`, 19 `OpenRead`, 5 `DirectoryExists`, 4 `EnumerateFiles`,
    4 `ReadAllText`, 3 `CopyToFile`, 2 `IsUnderRoot`, 1 `OpenBitmap`, 1 `TryReadAllBytes`). Restent en `System.IO` : tout ce qui
    touche la sortie (projet, catalogue, `.tileMap` relus, `report.json`, `AssetVerifier`), les 11 CSV et `maps.json` (lus
    depuis `AppContext.BaseDirectory`, entrées hors disque), et les PNG cuits par `BackdropWriter`, `NavigationWriter` et
    `UiBoxWriter` dans un dossier temporaire (pas des fichiers du magasin ; comportement du convertisseur inchangé).
  - Deux endroits à double voie : `TextureAssetWriter.EnsureTexture` reçoit soit un PNG du magasin soit un PNG cuit en dossier
    temporaire, il choisit par `IsUnderRoot` ; `UiBoxWriter` vérifie ses quatre chemins (deux CSV du dossier de l'exécutable,
    deux fichiers `wind`) de la même façon.
  - Tiled : `TileMapWriter` existence du `.tmj`, copie verbatim du `.tmj` dans le projet et `PreSeedAssetCatalog` passent par
    l'interface ; `ImportTiledMap(chemin)` devient `ImportTiledMapContent(texte du .tmj, chemin virtuel du .tmj, résolveur
    (texte du .tsj du magasin puis `TiledMapImporter.ReadTilesetJson(texte, request.FilePath, FirstGid, MapTileWidth,
    MapTileHeight)`), lecture d'image du magasin (nul si absente), destination)`. Aucun fichier du magasin n'est écrit hors du
    projet, même temporaire.
  - Ordre des énumérations : `InputFiles.EnumerateFiles` rend l'ordre de noms insensible à la casse (ordinal), celui que NTFS
    donne. `MapDiscovery` (`map_*.tmj`) ne trie pas : l'ordre NTFS est reproduit ; ses appelants triment (`TileMapWriter`
    `OrderBy`) ou non, sans effet mesuré sur la sortie. `SpriteBankReader.DiscoverNativeMapIndices` (`map_*.json`) trie
    (`indices.Sort()`). `AudioWriter` (`*.wav`) et `UiWriter.EnumeratePngs` (`*.png`) trient déjà (`OrderBy(Ordinal)`).
  - Résultats (Debug, exe lancé depuis son dossier `bin/Debug/net9.0-windows`, image France `.cue`, sortie `t3.3/project`,
    journal `t3.3/generate.log`) : code 0 ; extraction 335,3 s (4 536 fichiers, 4 056,73 Mo en mémoire), total 427,6 s (le
    convertisseur seul : 65,9 s en A). Manifeste (`manifest.py`) : 24 083 fichiers, `7aa8e41b…` ; `diff_manifests.py` contre
    `t0.2/manifest-1.sha1` : AJOUTÉS 0, RETIRÉS 0, CHANGÉS 1 (`report.json`), code 0, donc tous les `.tileMap`, `.tileset`,
    `.texture` et PNG de jeux de tuiles de A sont présents et égaux. `compare_reports.py` : « equal after normalization », code
    0. « Tiled import failed » : 0. Lignes « Output: 24082 files, 1868,96 MB » et « Verification: PASSED (20132 loaded, 2477
    existence-checked) » identiques à A. Aucun dossier `data-extracted` ni fichier du magasin créé (dossier de l'image, dossier
    de l'exe : seul `log.txt` vide du moteur ; dossiers temporaires de cuisson vides) ; l'ancien convertisseur est inchangé
    (`git diff --stat -- alundra-casaengine-project-converter` vide).
  - Test de bout en bout opt-in (`alundra-project-generator.Tests/GeneratorEndToEndTests.cs`, trait `Category=Generator`,
    variables `ALUNDRA_GENERATOR_IMAGE` et `ALUNDRA_GENERATOR_REFERENCE_MANIFEST`) : lance l'exe copié dans le dossier de sortie
    des tests en processus enfant dans un dossier temporaire neuf, construit le manifeste avec les règles de `manifest.py`,
    compare à la référence hors `report.json` en listant chaque chemin différent, supprime le dossier. Avec les variables
    (Release) : 1/1, 3 min 41 s. Sans elles : échec nommant `ALUNDRA_GENERATOR_IMAGE`. Hors `RealDisc` et `Generator` : 60/60.
    Le test ne compare pas `report.json` (le script `compare_reports.py` le fait, étape manuelle ci-dessus).
- Vérification et clôture (2026-11-07, analyseur `1757902`) :
  - Écart au plan, consigné : T3.3 a deux commits au lieu d'un, l'orchestration du mode par défaut passant dans
    `AlundraExtraction` (`DefaultExtraction.Write`) pour que le générateur la référence au lieu de la copier (D6).
  - Reproduction neuve par un vérificateur : deux générations (Debug, `t3.3-verify/run1` et `run2`) : code 0, 412 s et 355 s
    (extraction 317 s et 264 s ; la seconde partageait le disque avec un calcul de manifeste) ; run1 contre A : seul `report.json`
    change, rapports égaux après normalisation ; run1 contre run2 : seul `report.json` change, rapports égaux après
    normalisation (déterministe). Test opt-in `Category=Generator` relancé par lui : 1/1 (7 min 29 s en Debug). Le relecteur a
    lancé une quatrième génération (Release) : code 0, 201 s dont extraction 109 s, même résultat contre A.
  - Durées (D11, sans seuil) : ancienne chaîne en A, extraction 72,3 s + conversion 65,9 s ; générateur Release 201 s et 221 s,
    Debug 355 à 428 s.
  - Relecture adverse : CONFIRMED (tous les accès d'entrée du code copié passent par `InputFiles` ; aucun fichier du magasin sur
    disque ; ordre des énumérations reproduit ; flux des images liés à leur `Bitmap` ; orchestration identique à l'extracteur ;
    rapport sans phase nouvelle ; test opt-in non vide). Quatre constats bas, DEFER : A1 (P4) `data/BALANCE.BIN.json` du magasin
    porte `FileName` « BALANCE.BIN », sans effet (champ retiré par `UiWriter.cs:275`) ; A2 (P4) l'extracteur lit les options de
    disposition avant toute écriture, une valeur invalide ne laisse plus d'extraction partielle ; A3 (P3) le test opt-in ne refuse
    pas un manifeste de référence vide (cas dégénéré seulement) ; A4 (P4) le magasin n'a pas de test unitaire, couvert par le test
    de bout en bout, retiré en T8.1.

## Phases 4 à 7 — Lecture directe par famille (G4-G7, D1)

Pour chaque tâche : réécrire les lecteurs et rédacteurs copiés de la famille pour consommer les objets de l'analyseur
selon `mapping.md`, écrire directement les fichiers du projet recopiés autrefois avec les encodeurs d'`AlundraExtraction`
(mêmes options), retirer la famille du magasin, ajouter des tests ciblés. Validation : B égal à A hors E, `report.json`
normalisé compris (compteurs, erreurs et avertissements de la famille inchangés) ; tests verts.

### ✅ T4.1 — Texte, interface, police, balance, carte mémoire, générique, écran de chargement
- Commit : `feat(generator): text and UI read from the analyser objects`
- T4.1a, étape de chargement de DefaultExtraction (2026-11-07) :
  - API (`AlundraExtraction/DefaultExtraction.cs`) : `public sealed record DefaultExtractionContext(DefaultExtractionInputs
    Inputs, GameEngine GameEngine, BalanceBin BalanceBin, Font3 Font3, EtcRes EtcRes, AlunCdExe AlunCdExe, ClosingExeInspector
    ClosingExeInspector, byte[] Font3Tim, byte[] WindCl)` ; `public static DefaultExtractionContext Load(DefaultExtractionInputs
    inputs)` (même ordre qu'avant : lecteurs depuis les octets, `GameEngine` puis `InitializeEngine`, puis `AlunCdExe` et
    `ClosingExeInspector`) ; `public static void Write(DefaultExtractionContext context, TiledTilesetLayoutMode,
    SpriteSheetLayoutMode, SequencerTickProfile, IExtractionSink, Action<string> log, Action<string> notWritten)` (le reste,
    inchangé) ; `Write(DefaultExtractionInputs, ...)` reste, = `Load` puis `Write(context, ...)`. DatasBin, SoundBin et
    StaticVariables s'atteignent par `context.GameEngine`.
  - Résultats : `AlundraExtraction` et `AlundraDataExtractor` Release 0 erreur ; `Alundra.sln` « 4 Erreur(s) » (NU1605).
    Extraction fraîche (`t4.1a/data-extracted`, `extract.log`, exe Release lancé depuis son dossier) : code 0, 108 s, 4 536
    fichiers, `diff -rq` avec `t0.2/data-extracted-1` vide, journal identique à `extract-1.log` hors ligne « To ». Rien supprimé.
- T4.1b, lecture directe du texte et de l'interface (2026-11-07) :
  - Famille retirée du magasin : `ui/font3.json`, `ui/font3.png`, `ui/wind.json`, `ui/wind.png`, `memorycard/*.png` (3), `closing/*.png`
    (13), `data/loading_screen.png`, `data/BALANCE.BIN.json`, `data/ETC_RES.R.json` : 23 fichiers. Les lecteurs ne lisent plus aucun de
    ces chemins ; `rg` ne trouve aucun autre lecteur dans le générateur (hors la liste du magasin et le message du rapport).
  - Orchestration (`Program.cs`) : `DefaultExtraction.Load(inputs)` une fois, puis `TextAndUiData.Create(context)` (nouveau,
    `Readers/TextAndUiData.cs`, calculé AVANT l'extraction, comme l'extracteur écrivait cette famille en premier), puis
    `DefaultExtraction.Write(context, ...)` vers le `MemorySink` (l'extraction écrit encore ces 23 chemins vers le sink, qui les
    ignore ; le calcul est donc fait deux fois, durée mesurée ci-dessous). Les rédacteurs reçoivent l'objet `TextAndUiData` (signatures
    changées, `inputDirectory` supprimé là où il ne servait plus). `TextAndUiData` ne contient ni JSON ni PNG relu : objets
    (`FontCharTile`, `SpriteSheetTile`, `BalanceBin`, dictionnaire ETC, `Bitmap` du wind) et octets PNG de `ExtractionImages.EncodePng`
    (mêmes noms, mêmes octets que l'extracteur).
  - Sites convertis (fichier : ce qui vient de quel objet) :
    - `FontWriter.ConvertFont` : enregistrements des glyphes = `TextAndUiExtraction.ComputeFont3Records()` (`FontCharTile`, plus de
      `ReadGlyphRecords` ni de classe `FontGlyphRecord`) ; page = `DecodeFont3WithWindClut(Font3Tim, WindCl, 8)` encodée, écrite par
      `TextureAssetWriter.EnsureTexture` (surcharge par octets) dans `UI/Textures/font3.png`.
    - `UiWriter.ConvertWindSprites` : `ui/wind.json` = tuiles de `ComputeWind(Font3, StaticVariables)` (`SpriteSheetTile`, ordre
      `(U0, V0)`), via `UiSpriteReader.Read(IReadOnlyList<SpriteSheetTile>)` ; `ui/wind.png` = octets du `Bitmap` de `ComputeWind`.
    - `UiWriter.CopyStandaloneTextures` : `ComputeMemoryCardFrames(AlunCdExe)` (`memorycardframe{1..3}.png`),
      `ComputeClosingImages(ClosingExeInspector)` (`closing_NN.png`, triés par nom ordinal comme les listages), `ComputeLoadingScreen(DatasBin)` ;
      ordre d'enregistrement inchangé (wind, cartes mémoire, fermeture, chargement). Plus de contrôle d'existence ni d'avertissement
      « not found » (le cas ne peut plus se produire).
    - `UiWriter.ConvertBalance` : objet `BalanceBin` (voir l'exception ci-dessous). O1 / P9 : le compteur `Data.BalanceRecords` reste 0
      (constante commentée), le message du rapport est identique.
    - `UiBoxWriter.ConvertUiBoxes` : tuiles = `WindTiles`, pixels de l'atlas lus par `LockBits` sur le `Bitmap` de `ComputeWind` (plus
      de décodage PNG, même en mémoire) ; seuls les deux CSV restent des fichiers (`File.Exists`).
    - `StringTableReader.ReadGlobalTable(IReadOnlyDictionary<int, string?>)` remplace la lecture de `ETC_RES.R.json` : source =
      `ComputeSortedEtcStrings(EtcRes)` ; clé du texte = entier en décimal invariant (celui du JSON) ; `YarnDialogueWriter.ConvertDialogues`
      reçoit le dictionnaire et `ConvertEtcTable` n'a plus de chemin d'entrée. Les chaînes par carte (`map_{id}.json`) restent sur le magasin
      jusqu'à T7.1.
    - `TextureAssetWriter` : surcharge `EnsureTexture(cacheKey, fileName, pngBytes, ...)` qui écrit les octets tels quels ; le reste
      (catalogue, enveloppe `.texture`) est partagé avec la surcharge fichier (`RegisterTexture`).
  - Magasin : `Scaffold/DroppedPaths.cs` (nouveau) et `MemorySink.TextAndUiFamily` (liste nommée : trois fichiers `data/` et les dossiers `ui`,
    `memorycard`, `closing`, qui ne contiennent rien d'autre) ; `MemorySink(DroppedPaths?)` ignore et compte (`DroppedCount`) les écritures
    de ces chemins ; `MemoryInputStore` lève `InvalidOperationException` (chemin, clé et tranche « T4.1 text and interface ») pour toute
    lecture ou existence de ces chemins (`FileExists`, `DirectoryExists`, `EnumerateFiles`, `OpenRead`, `ReadAllText`, `ReadAllBytes`,
    `TryReadAllBytes`, `CopyToFile`, `OpenBitmap`). `IsUnderRoot` reste permis. Entrées du magasin : 4 536 avant, 4 513 après
    (4 536 - 23), `DroppedCount` 23 (ligne « Extraction » de `generate.log`).
  - Exception T8.1 (fichier du projet qui est la sérialisation directe d'un objet de l'analyseur) : `Data/balance.json` seul =
    `BalanceBin` sérialisé par `JsonSerializer` avec une copie de `ExtractionJson.Options` dont le résolveur de types retire le membre
    `FileName` de `BalanceBin` (`UiWriter.SerializeBalance`, UTF-8 sans BOM, sans saut de ligne final) ; octets égaux à ceux du projet A
    (sha1 identique dans le manifeste). Aucun autre fichier de la famille n'est sérialisé : les PNG sont des octets d'`EncodePng` écrits tels
    quels.
  - Tests (`alundra-project-generator.Tests`) : `TextAndUiFamilyTests` (19 tests, objets synthétiques, sans disque : `UiSpriteReader`,
    `ReadGlobalTable`, `DroppedPaths`, `MemorySink` avec et sans liste, 10 chemins retirés lus par les 9 accès du magasin, chemins voisins
    toujours servis, `SerializeBalance` égal à la sérialisation de l'extracteur sans la ligne `FileName` sur un `BalanceBin` synthétique
    d'un enregistrement, options de l'extracteur intactes, `TextAndUiData`) ; `TextAndUiRealDiscTests` (`Category=Generator`, 1 test,
    variables `ALUNDRA_GENERATOR_IMAGE` et `ALUNDRA_GENERATOR_REFERENCE_MANIFEST`, échec explicite si absentes) : charge le disque
    (`Load` + `TextAndUiData.Create`, moins d'une seconde), vérifie 256 glyphes, 277 tuiles, 916 chaînes dont 562 nulles, 3 + 13 images, et
    compare le sha1 de 20 fichiers du projet (`UI/Textures/` font3, wind, chargement, 3 cartes mémoire, 13 fermetures, plus
    `Data/balance.json`) à ceux du manifeste de A : 1/1. Choix : un test léger, plutôt qu'un second test de bout en bout de 3 à 7 min ; les fichiers
    dérivés (`font3.fnt`, sprites wind, boîtes, yarn Etc) sont comparés par le test de bout en bout existant et par la comparaison de manifestes
    ci-dessous. Résultats : hors `RealDisc` et `Generator` 79/79 (60 + 19) ; `RealDisc` (avec `PSXDISCIMAGE_REALDISC_PATHS`) 9/9 ; test
    `TextAndUiRealDiscTests` 1/1 ; builds Release du générateur et des tests 0 erreur.
  - Génération (Release, exe lancé depuis son dossier, `t4.1/project`, `t4.1/generate.log`) : code 0 ; extraction 105,3 s (`Load` + `Create` +
    `Write`), total 194,4 s (T3.3 Release : 201 s et 221 s) ; `Phase5.Font` 0,08 s, `Phase7.Ui` 0,111 s, `Phase7.UiBoxes` 0,110 s,
    `Phase5.Yarn` 9,0 s. « Output: 24082 files, 1868,96 MB », « Verification: PASSED (20132 loaded, 2477 existence-checked) » comme A.
    `manifest.py` : 24 083 fichiers ; `diff_manifests.py` contre `t0.2/manifest-1.sha1` : AJOUTÉS 0, RETIRÉS 0, CHANGÉS 1 (`report.json`), code 0 ;
    `compare_reports.py` : « equal after normalization », code 0 (compteurs, erreurs et avertissements de la famille inchangés, dont
    `Data.BalanceRecords` à 0). Ancien convertisseur : `git diff --stat -- alundra-casaengine-project-converter` vide ; analyseur et moteur non
    touchés.
- Vérification et clôture (2026-11-07) : écart au plan consigné, T4.1 a un commit de l'analyseur (étape `Load`) en plus du commit du
  générateur. Génération Release neuve par un vérificateur (`t4.1-verify`) : code 0, 168 s (extraction 83,6 s) ; seul `report.json`
  change contre A, rapports égaux après normalisation ; tests hors `Generator` 88/88. Relecture adverse : CONFIRMED (D1 tenu dans le
  générateur ; famille hors du magasin, lectures refusées ; correspondance des membres exacte ; étape `Load` = préfixe de `Write`
  déplacé tel quel ; tests non vides). Constats bas : A1 (P4) l'extraction transitoire sérialise et encode encore la famille en
  mémoire puis le magasin la jette, sans lecture : à faire disparaître en T8.1 (le générateur ne doit plus appeler
  `DefaultExtraction.Write`) ; A2 références de lignes du plan mises à jour (T8.1, O1) ; A3 (P3) pas de test sans disque contre
  l'ancien algorithme de recopie de `balance.json` (l'égalité avec A est prouvée par le manifeste et le test `Category=Generator`) et
  A4 (P4) un message d'erreur d'import nomme la clé de cache au lieu du chemin virtuel, seulement si l'écriture échoue : DEFER.

### ✅ T5.1 — Audio (musiques et effets sonores)
- Commit : `feat(generator): audio written from the rendered samples`
- T5.1a, étapes par famille de `DefaultExtraction` et calcul des musiques (2026-11-07) :
  - API (`AlundraExtraction/DefaultExtraction.cs`), toutes `public static`, dans l'ordre où `Write(context, ...)` les enchaîne :
    `void WriteTextAndUi(DefaultExtractionContext context, IExtractionSink sink)` (cartes mémoire, fermeture, balance, font3 et wind,
    chaînes ETC, puis écran de chargement) ; `void WriteMaps(DefaultExtractionContext context, TiledTilesetLayoutMode,
    SpriteSheetLayoutMode, IExtractionSink sink, Action<string> log)` (`CreateTileAnimDescriptors(0)`, `EntityNames.Load(French)`,
    `MapExtraction.WriteAllMaps`) ; `void WriteSoundEffects(DefaultExtractionContext context, IExtractionSink sink, Action<string> log)`
    (`ComputeSfx`, `WriteSfx`, les deux lignes) ; `void WriteMusic(DefaultExtractionContext context, SequencerTickProfile tickProfile,
    IExtractionSink sink, Action<string> log, Action<string> notWritten)` (ligne « Extract BGM », `ExtractBgm`, résumé, rapport du garde
    de hauteur). `Write(context, ...)` = ces quatre appels ; `Write(inputs, ...)` inchangé.
  - Écart d'ordre : l'écran de chargement s'écrit désormais avant `EntityNames.Load` et `CreateTileAnimDescriptors`. Vérifié : il ne
    journalise rien ; `DatasBin.LoadingScreen` est un champ `readonly` rempli au constructeur ; `CreateTileAnimDescriptors` est statique,
    pure (tableau local) ; `EntityNames.Load` ne touche que `EntityNames.SpriteNames` ; aucun état partagé. Preuve : arbre et journal
    identiques (ci-dessous).
  - `AudioExtraction` : `public sealed record BgmComputation(IReadOnlyList<BgmTrackResult> Tracks, BgmSummary Summary)` ;
    `public static BgmComputation ComputeBgm(string soundBinPath, SequencerTickProfile, Action<string> log)` et surcharge `byte[]` : tous les
    résultats de piste dans l'ordre (rendue : enregistrement et échantillons ; silencieuse, sans séquence ou en échec : statut et message ; une
    exception devient un résultat `Failed` de message « BGM n failed: ... ») et le résumé, sans écrire ; `log` reçoit le message de chaque
    piste non rendue, dans l'ordre. Garde tous les échantillons (environ 1,3 Go sur le disque français). `ExtractBgm` (deux surcharges)
    garde sa signature et ses lignes de journal ; écart : il ne passe pas par `ComputeBgm` public mais par la même boucle privée
    (`ComputeBgmTracks`) qui remet chaque résultat à un consommateur (écriture + `notWritten`), pour ne garder qu'une piste en mémoire.
  - Résultats : `AlundraExtraction` et `AlundraDataExtractor` Release 0 erreur ; `Alundra.sln` « 4 Erreur(s) » (NU1605). Extraction fraîche
    (`t5.1a/data-extracted`, `extract.log`, exe Release lancé depuis son dossier) : code 0, 77 s, 4 536 fichiers, `diff -rq` avec
    `t0.2/data-extracted-1` vide, journal identique à `extract-1.log` hors ligne « To ». `--extract-bgm` vers `t5.1a/bgm-only` : code 0, 63 s,
    45 WAV + `bgm.json`, `diff -rq` de `sound/bgm` et de `bgm.json` avec la référence vide. Rien supprimé.
- T5.1b, lecture directe de l'audio (2026-11-07) :
  - Orchestration (`Program.cs`) : après `DefaultExtraction.Load`, dans l'ordre de l'extracteur : `TextAndUiData.Create(context)` (lu
    directement), puis `DefaultExtraction.WriteMaps(...)` vers le `MemorySink` (seule famille encore stockée), puis `AudioData.Create`
    (nouveau, `Readers/AudioData.cs`) : `AudioExtraction.ComputeSfx(context.GameEngine.SoundBin)` puis
    `AudioExtraction.ComputeBgm(context.Inputs.SoundBin, SequencerTickProfile.PalBinary, log)`, pistes rendues seules gardées avec leurs
    échantillons (environ 1,3 Go) pour l'écrivain. Le générateur n'appelle plus `DefaultExtraction.Write`, ni `WriteTextAndUi`, ni
    `WriteSoundEffects`, ni `WriteMusic` : la double computation de la famille texte/interface (A1 de T4.1) a disparu, et l'audio n'est
    calculé qu'une fois. Ni JSON ni WAV intermédiaire n'est produit puis relu (D1).
  - Sites convertis :
    - `SoundManifestReader` : `ReadBgm(chemin)`/`ReadSfx(chemin)` (analyse JSON) remplacés par `FromBgm(IEnumerable<BgmExportRecord>)` et
      `FromSfx(IEnumerable<SfxExportRecord>)` : même chaîne de membres, `Looping` nullable gardé, `LoopStartFrame`, `LoopStartSample`,
      `TickRate`, `Volume`, `Pan`, `VabMasterVolume`, `ProgramVolume`, `ProgramPan` nullables gardés, enregistrement ignoré (`SkipReason`)
      sans tonalité = liste vide, tri par `SoundIndex`/`Id` et par `ToneIndex` ; les classes d'entrée (`BgmEntry`, `SfxRecord`, `SfxTone`)
      sont inchangées.
    - `AudioWriter.ConvertAudio(outputDirectory, AudioData, report)` : les WAV sont `AudioData.EncodeBgmWav` (`ExtractionAudio.EncodeStereoWav`,
      44 100 Hz) et `AudioData.EncodeSfxWav` (`EncodeMonoWav`), mêmes noms que l'extracteur, écrits par `File.WriteAllBytes` puis inscrits au
      catalogue (ids `Ids.For("sound/bgm|sfx/…")` inchangés) ; manifestes `bgm-manifest.json` et `sfx-manifest.json` = sérialisation du
      convertisseur (`AudioWriter.SerializeManifest`, options inchangées). L'avertissement « WAV non référencé » part des noms produits
      (échantillons calculés) ; l'avertissement « WAV référencé mais absent » est gardé (échantillon absent du calcul). Écarts de messages
      (jamais déclenchés sur le disque français) : plus d'avertissement « dossier sound introuvable » ni « dossier bgm/sfx introuvable »
      (plus de dossier), et le texte des deux avertissements restants dit « produced » au lieu de « exists on disk ».
  - Magasin : `MemorySink.AudioFamily` (dossier `sound`, tranche « T5.1 audio »), `DroppedPaths.Plus` et `MemorySink.ConvertedFamilies`
    (texte/interface + audio, tranche « T4.1 text and interface, T5.1 audio ») : garde de la copie (écriture ignorée, lecture refusée).
    Contenu du magasin : 3 470 entrées (famille des cartes seule) contre 4 513 avant ; 4 513 - 3 470 = 1 043 = 996 WAV d'effets + 45 WAV de
    musique + `bgm.json` + `sfx.json`. `DroppedCount` 0 (plus aucune écriture de ces familles).
  - Tests (`alundra-project-generator.Tests`) : `AudioFamilyTests` (6 tests, sans disque, échantillons synthétiques : membres de `FromBgm` et
    `FromSfx`, nullables, tris, enregistrement ignoré sans tonalité ; clés snake_case et `null` du manifeste ; octets du WAV stéréo et du WAV
    mono égaux à ceux d'`AudioExtraction.WriteBgmTrack` et `WriteSfx` vers un sink, en-têtes RIFF ; garde du magasin : écritures ignorées,
    5 accès refusés, cartes conservées) ; `AudioRealDiscTests` (`Category=Generator`, 1 test, mêmes variables que `TextAndUiRealDiscTests`,
    échec explicite si absentes) : calcule la famille sur le disque français complet (rendu des 45 pistes compris, 50,4 s) et compare le sha1 des
    1 041 WAV (45 + 996) à ceux du manifeste de A : 1 041/1041, avec 45 pistes, 961 enregistrements, 91 ignorés, 996 échantillons. Résultats :
    hors `RealDisc` et `Generator` 85/85 (79 + 6) ; `RealDisc` 9/9 ; `AudioRealDiscTests` et `TextAndUiRealDiscTests` 2/2 ; builds Release
    du générateur et des tests 0 erreur. Le test de bout en bout (`GeneratorEndToEndTests`) n'a pas été lancé ici.
  - Génération (Release, exe lancé depuis son dossier, `t5.1/project`, `t5.1/generate.log`) : code 0 ; extraction (`Load` + texte/interface +
    cartes) 13,2 s (105,3 s en T4.1b, qui calculait aussi l'audio), audio (effets + musiques) 51,6 s, total 128,3 s (194,4 s en T4.1b) ;
    `Phase4.Audio` 5,8 s. « Output: 24082 files, 1868,96 MB », « Verification: PASSED (20132 loaded, 2477 existence-checked) » comme A.
    `manifest.py` : 24 083 fichiers ; `diff_manifests.py` contre `t0.2/manifest-1.sha1` : AJOUTÉS 0, RETIRÉS 0, CHANGÉS 1 (`report.json`), code 0 ;
    `compare_reports.py` : « equal after normalization », code 0 (`Audio.Bgm` 45, `Audio.Sfx` 961, `Audio.SfxTones` 996, `Audio.SfxSkipped` 91,
    `Audio.WavCopied` 1041 ; erreurs et avertissements inchangés). Ancien convertisseur, analyseur (dernier commit) et moteur non touchés
    par cette partie ; l'analyseur garde ses modifications non commitées de T5.1a.
- Vérification et clôture (2026-11-07) : écart au plan consigné, T5.1 a un commit de l'analyseur (étapes par famille, `ComputeBgm`)
  en plus du commit du générateur. Génération Release neuve par un vérificateur (`t5.1-verify`) : code 0, 139 s (extraction 13,2 s,
  audio 52,3 s ; l'ancienne chaîne prenait 72,3 s + 65,9 s) ; magasin à 3 470 entrées (famille des cartes seule), 0 écriture de
  famille convertie ; seul `report.json` change contre A, rapports égaux après normalisation ; tests hors `Generator` 94/94.
  Relecture adverse : CONFIRMED (ordre et journal de l'extracteur gardés ; audio calculé une fois, après les cartes, des mêmes
  entrées ; aucun JSON ni WAV intermédiaire ; correspondance exacte des membres ; tests non vides). Constats bas, DEFER (P4) : A1 la
  seconde ligne console des effets sonores (« sibling of their RefSfxId chain ») n'est plus affichée par le générateur (console
  seulement) ; A2 un nom de ton en double ferait échouer `ToDictionary` là où l'ancienne chaîne écrasait, impossible sur le disque
  français (996 noms distincts) ; A3 les branches `NoSequence`, `Failed` et exception de `ComputeBgm` ne sont prouvées que par
  lecture ; A4 le test `AudioRealDiscTests` calcule l'audio sans passer par `WriteMaps` ni par `AudioWriter` (couverts par la
  génération complète et le manifeste).

### ✅ T6.1 — Sprites, effets, portraits, objets
- `Sprites/hero/hero_effects.json` est produit par la méthode de `mapping.md` (section « Octets de sortie ») ; un test
  ciblé le compare octet pour octet à la copie du projet A, et cette sérialisation figure dans la liste d'exceptions de
  T8.1 (elle écrit un fichier du projet, pas une donnée intermédiaire).
- Commit : `feat(generator): sprites and effects read from the analyser objects`
- T6.1a, consommateur par carte de MapExtraction (2026-11-07) :
  - API (`AlundraExtraction`, nouveau fichier `IMapFamilyConsumer.cs`) : interface `IMapFamilyConsumer` et `SinkMapFamilyConsumer`
    (écrit dans un `IExtractionSink` exactement les mêmes chemins, octets et ordre qu'avant). `MapExtraction.ProcessAllMaps(DatasBin,
    TileAnimDescriptor[], int psxFramesPerSecond, TiledTilesetLayoutMode, SpriteSheetLayoutMode, IMapFamilyConsumer, Action<string> log)`.
    Ordre des rappels : `AlundraMapSpriteSheet(byte[])`, `AlundraMapEffectSheet(byte[]?)` (toujours appelé, null sans quad d'effet),
    `AlundraMap(GameMap)` (après le marquage AtlasX/AtlasY) ; puis pour chacune des 483 cartes `MapTileSheet(id, byte[])`,
    `MapSpriteSheet(id, byte[])`, `MapEffectSheet(id, byte[]?)`, `Map(id, GameMap)` (après marquage), `TiledMap(id, GameMap, TiledMapResult)`
    (le résultat est libéré par l'appelant au retour : ne pas garder son bitmap). Chaque élément est calculé là où il l'était, une
    seule fois. Aides publiques ajoutées : `MapExtraction.ProcessMap`, `ProcessTiledMap`, `SpriteExtraction.ProcessAlundraMap`,
    `ProcessMapSheets`. `WriteAllMaps`, `WriteMap`, `WriteTiledMap`, `WriteAlundraMap`, `WriteMapSheets` gardent leur signature
    et délèguent au consommateur d'écriture.
  - Résultats : `AlundraExtraction` et `AlundraDataExtractor` Release 0 erreur ; `Alundra.sln` « 4 Erreur(s) » (NU1605). Extraction
    fraîche (`t6.1a/data-extracted`, `extract.log`, exe Release lancé depuis son dossier) : code 0, 73 s, 4 536 fichiers, `diff -rq`
    avec `t0.2/data-extracted-1` vide, journal identique à `extract-1.log` hors ligne « To ». Rien supprimé.

- T6.1b, lecture directe des sprites et effets (2026-11-07) :
  - Orchestration (`Program.cs`) : `DefaultExtraction.WriteMaps` est remplacé par `SpriteFamilyData.Create` (nouveau, `Readers/SpriteFamilyData.cs` ;
    le nom `SpriteData` est écarté : il entre en conflit avec `CasaEngine.Framework.Assets.Sprites.SpriteData`). Il refait le corps de `WriteMaps`
    (cadence 50 si l'ETC n'est pas USA, `GameInitializer.CreateTileAnimDescriptors(0)`, `EntityNames.Load(French)`, dispositions Compact/Compact),
    puis appelle `MapExtraction.ProcessAllMaps` avec `SpriteFamilyConsumer`, qui garde dans `SpriteFamilyData` le `GameMap` de `map_alundra`, les 483
    `GameMap` (marqués AtlasX/AtlasY) et les PNG des feuilles de sprites et d'effets (`map_alundra` et chaque carte ; feuille d'effets nulle sans quad
    d'effet), et confie le reste de la famille au magasin par `SinkMapFamilyConsumer`, mêmes chemins, octets et ordre que l'extracteur (feuille de
    tuiles, `map_{id}.json` sérialisé au rappel, fichiers Tiled). L'ordre texte/interface, cartes, audio et les réglages sont inchangés.
  - État des `GameMap` (vérifié, non supposé) : par lecture du code, les seules écritures sur ces objets après le chargement sont AtlasX/AtlasY
    (`GameMapHelper.cs:169-170` et `:355-356`, avant le rappel `Map`) ; `TiledMapExporter` ne fait que lire (aucune affectation sur le `GameMap`) et
    `EventCodesFSize` est écrit au chargement. Preuve par mesure : `SpriteFamilyRealDiscTests` sérialise les 484 cartes au moment du rappel (SHA-1,
    `map_alundra` comprise), puis une seconde fois à la fin de la boucle des cartes : 0 dérive sur 484 ; pour les 483 cartes le SHA-1 du rappel est aussi
    celui du `data/map_{id}.json` du magasin. Limite : le contrôle s'arrête à la fin de la boucle ; les phases suivantes ne font que lire ces objets
    (les lecteurs convertis n'affectent aucun membre).
  - Sites convertis (la chaîne de membres est l'ancien chemin de propriété JSON, `mapping.md` 2.1) :
    - `SpriteBankReader` : `ReadAllBanks(SpriteFamilyData, report, validSpriteIndicesByMap)` et `ReadInventoryPortrait(GameMap)` lisent `SpriteInfo.SpriteRecords`
      (`Header`, `AnimSets`, `PreloadedAnims`, `Frames`, `Images`, `CollisionData`, `DialoguePortrait`), `SpriteInfo.SpriteTable`, `InventoryPortrait` ; entiers
      et octets élargis en `int` (sbyte signés gardés), éléments nuls ignorés comme avant, ordre des cartes croissant, première occurrence canonique ;
      plus de `DiscoverNativeMapIndices` (les 483 cartes du holder) ;
    - `EffectBankReader.Read(GameMap)` : `SpriteInfo.MapEffectRecords` (`EffectId`, `AnimId`…) et `SpriteInfo.SpriteEffectRecords` (`AnimationCount`,
      `AnimationOffsets`, `PreloadedAnims`, `Frames`, `Delay`, `ImageSetPointer`, `Images`) ; une table nulle reste une table vide ;
    - `SpriteWriter` : `ConvertSprites(SpriteFamilyData, …)`, les feuilles de sprites passent par `TextureAssetWriter.EnsureTexture` (surcharge octets, clé et
      nom = nom de fichier de l'extracteur), portrait de l'inventaire, portraits de dialogue, `PreserveHeroEffects` ;
    - `EffectWriter` : `ConvertEffects(inputDirectory, SpriteFamilyData, …)` (le répertoire d'entrée ne sert plus qu'à `MapDiscovery`, T7.1) : banque globale,
      banques par carte, feuilles d'effets par la surcharge octets ;
    - `YarnDialogueWriter.ConvertDialogues(…, sharedStrings, …)` : table partagée = `GameMap.Strings` de `map_alundra` via `StringTableReader.ReadMapStrings(string?[]?)` ;
      la table de chaque carte reste lue par `map_{id}.json` (T7.1).
    Le `map_{id}.json` et ses lecteurs (événements, fonds, cellules, navigation, mondes, chaînes par carte) ne sont pas touchés (T7.1).
  - `hero_effects.json` (exception de la liste de T8.1) : `SpriteWriter.SerializeHeroEffects(SpriteEffectRecord[])` = `JsonSerializer.Serialize(records, ExtractionJson.Options)`
    puis quatre espaces après chaque saut de ligne (la profondeur du tableau dans `map_alundra.json`, méthode de `mapping.md` section 3). C'est la
    sérialisation directe d'un objet de l'analyseur vers la forme finale d'un fichier du projet, pas une donnée intermédiaire. Constat : le fichier de A
    est en CR LF (2 109 309 octets) ; la mesure par Python de `mapping.md` (LF) ne portait que sur le texte ; le C# donne les sauts de ligne du sérialiseur
    sous Windows (`Environment.NewLine`), identiques à A. Autres sérialisations/octets rendus par l'analyseur qui aboutissent à un fichier du projet (liste
    de T8.1, point 5) : les PNG des feuilles de sprites et d'effets (`ProcessAllMaps`), écrits tels quels.
  - Magasin : 3 470 entrées avant, 2 898 après (−572 = `map_alundra.json` + 2 feuilles + 483 feuilles de sprites + 86 feuilles d'effets de carte) ;
    `DroppedCount` 0 (plus aucune écriture de ces familles). Liste de retrait, tranche « T6.1 sprites and effects » (`MemorySink.SpritesAndEffectsFamily`) :
    `data/map_alundra.json`, `data/map_alundra_spritesheet.png`, `data/map_alundra_effectsheet.png` et le motif `^data/map_[0-9]+_(spritesheet|effectsheet)\.png$`
    (`DroppedPaths` gagne un paramètre optionnel `Patterns`) ; la garde combinée dit « T4.1 text and interface, T5.1 audio, T6.1 sprites and effects ».
    Toute lecture d'un de ces chemins échoue avec le nom de la tranche. Restent dans le magasin (T7.1) : `data/map_{id}.json`, `data/map_{id}_tilesheet.png`, `data/tiled/`.
  - Écarts de messages (jamais déclenchés sur le disque français, comptes inchangés) : plus d'avertissement « fichier de carte introuvable » pour `map_alundra`,
    les messages « feuille d'effets introuvable » et « table partagée introuvable » ne citent plus un chemin de fichier ; un `SpriteInfo` nul (l'ancien code lançait
    sur le JSON nul) est lu comme une carte sans enregistrement (aucune carte du disque français).
  - Tests (`alundra-project-generator.Tests`) : `SpriteFamilyTests` (9 tests, sans disque ; objets de l'analyseur construits par leurs constructeurs à partir
    d'octets : `SpriteRecord`, `SpriteEffectRecord`, `MapEffectRecord`, `SiImage`) : tous les membres d'une banque, largeurs numériques et nuls, accord
    avec la propriété JSON sérialisée du même chemin, banque canonique et conflit de boîte, désaccord avec `SpriteTable`, banque d'effets, `SerializeHeroEffects` égal
    au texte brut du tableau dans la carte sérialisée (ancienne méthode), `ReadMapStrings(tableau)`, noms des feuilles, consommateur, garde du magasin (écritures
    ignorées, accès refusés, `map_{id}.json`, feuilles de tuiles et Tiled conservés). `SpriteFamilyRealDiscTests` (`Category=Generator`, 1 test, mêmes variables
    d'environnement que `AudioRealDiscTests`, échec explicite si absentes, 43 s : boucle des cartes 21,8 s, contrôle d'état des 484 cartes 8,3 s, écrivain de
    sprites 9,3 s) : 484 cartes sans dérive, 191 feuilles (sprites et effets) égales au manifeste de A, `hero_effects.json` égal à A et au texte de l'ancienne
    méthode, et 17 160 fichiers de `SpriteWriter.ConvertSprites` (entités, animations, sprites, textures, `Data/sprite-records.json`…) égaux à A, `report.Errors` vide.
  - Résultats : builds Release du générateur et des tests 0 erreur ; hors `RealDisc` et `Generator` 94/94 (85 + 9) ; `RealDisc` 9/9 avec
    `PSXDISCIMAGE_REALDISC_PATHS` ; `SpriteFamilyRealDiscTests` 1/1. Génération (Release, exe lancé depuis son dossier, `t6.1/project`, `t6.1/generate.log`) :
    code 0 ; extraction 16,5 s (13,2 s en T5.1), audio 88,3 s (51,6 s en T5.1, même code audio, écart non analysé), total 181,9 s (128,3 s en T5.1) ;
    `Phase3.Sprites` 4,3 s, `Phase9.Effects` 0,16 s. « Output: 24082 files, 1868,96 MB », « Verification: PASSED (20132 loaded, 2477 existence-checked) ».
    `manifest.py` : 24 083 fichiers ; `diff_manifests.py` contre `t0.2/manifest-1.sha1` : AJOUTÉS 0, RETIRÉS 0, CHANGÉS 1 (`report.json`), code 0 ;
    `compare_reports.py` : « equal after normalization », code 0 (compteurs de sprites et d'effets, erreurs et avertissements inchangés). Ancien convertisseur,
    analyseur et moteur non touchés par cette partie.
- Vérification et clôture (2026-11-07) : écart au plan consigné, T6.1 a un commit de l'analyseur (consommateur par carte) en plus du
  commit du générateur. Génération Release neuve par un vérificateur (`t6.1-verify`) : code 0, 131 s (extraction 18,6 s, audio
  54,3 s) ; seul `report.json` change contre A, rapports égaux après normalisation ; tests hors bout en bout 106/106 avec les
  variables (dont `SpriteFamilyRealDiscTests`). Relecture adverse : CONFIRMED. Constats bas : A1 (P3) des littéraux du générateur
  contiennent encore `_spritesheet.png`, `_effectsheet.png` et `map_alundra_effectsheet.png` (noms de fichiers de texture du projet,
  liste de retrait du magasin) : la recherche 2 de T8.1 les trouvera ; T8.1 les renomme ou les inscrit comme exceptions avec leur
  raison ; A2 (P4) des messages qui ne se déclenchent jamais sur le disque français sont reformulés et un `SpriteInfo` nul est lu
  comme vide au lieu de lever : DEFER (sans effet sur le rapport du disque accepté) ; A3 (P4) le test sans disque de
  `hero_effects.json` ne prouve que la règle d'indentation, la preuve contre A est le test `Category=Generator` : DEFER.
- Correction d'une mesure de T0.3 : `hero_effects.json` de A est en **CRLF** (2 109 309 octets), pas en LF ; l'erreur venait de la
  lecture en mode texte de `tools/measure_reference.py`, corrigée (`newline=""`, relancé : « CRLF », méthode toujours égale) ;
  `mapping.md` section 3 corrigée.

### ✅ T7.1 — Cartes, tuiles, cellules, navigation, fonds, événements, mondes
- Dépend de T2.1 (import Tiled par contenu). L'objet jeu de tuiles du moteur est construit directement depuis le modèle
  de jeu de tuiles d'`AlundraExtraction`, sans `.tsj` ; seul le texte du `.tmj`, fichier du projet, est produit.
- Commit : `feat(generator): maps read from the analyser objects`
- T7.1a, lecture directe des fichiers Tiled (2026-11-07) :
  - Sites convertis : `SpriteFamilyConsumer.TiledMap` garde les trois modèles et les noms de fichiers et encode le PNG du jeu de
    tuiles dans le rappel (`ExtractionImages.EncodePng`, le résultat étant libéré après l'appel), sans rien écrire dans le magasin
    (`Readers/SpriteFamilyData.cs`, `Readers/TiledFamilyData.cs` : `TiledMapData`, `TiledFamilyData`, porteur ambiant transitoire
    `TiledFamily.Current` posé par `Program.cs`, retiré avec l'échafaudage) ; `TileMapWriter` (existence depuis le porteur, `.tmj`
    du projet = `TiledMapExporter.Serialize(modèle de carte)`, `PreSeedAssetCatalog` lit le nom d'image du modèle, import par
    contenu avec un résolveur qui construit la référence et `readImage` = les octets PNG tenus) ; `CellMetadataReader` (companion),
    `TileSetGidMapReader` (modèles du jeu de tuiles et de la carte), `CellMetadataWriter`, `NavigationWriter`, `MapDiscovery` (indices
    dans l'ordre d'énumération du magasin : noms `map_{id}.tmj`, ordinal insensible à la casse, « map_1 » avant « map_10 »).
  - Constructeur : `Readers/TiledTilesetReferenceBuilder.cs` reproduit `TiledMapImporter.ReadTilesetJsonObject` sur le modèle
    sérialisé : contrôle de la taille de tuile, image non vide, chemin d'image résolu contre le chemin du tileset, repli de
    `columns` et `tilecount` sur la taille de l'image, nom par défaut = nom d'image sans extension, propriétés par tuile (nom vide
    ignoré, doublon écrase, valeur en texte invariant), animations (image de durée nulle ou négative : avertissement, mêmes mots et
    même ordre ; tuile sans image restante : aucune entrée), `FirstGid` demandé. Aucune forme de collision : le modèle n'a pas de
    groupe d'objets par tuile, donc la table est vide comme pour le `.tsj` sérialisé. Aucun `.tsj` n'existe plus en mémoire.
  - Tests : `TiledFamilyTests` sans disque, 18 tests (constructeur contre `ReadTilesetJson` sur des modèles synthétiques : propriétés,
    animations et avertissements, collisions, noms, repli columns/tilecount, exceptions, ordre du porteur, table de gid, cellules) ;
    `TiledFamilyRealDiscTests` (`Category=Generator`) sur les 483 cartes : champ par champ, avertissements compris, contre
    `ReadTilesetJson`, plus table de gid et cellules contre l'ancienne navigation JSON : vert (24 s dont 14,6 s de boucle des cartes ;
    283 cartes à tuiles animées, 0 avertissement). Magasin : `data/tiled/` retiré (tranche « T7.1 Tiled », garde de lecture et
    d'écriture) ; il ne tient plus que `data/map_{id}.json` et `data/map_{id}_tilesheet.png`, 966 entrées (avant : 966 + 483 × 4 = 2 898).
    Tests existants mis à jour : la liste des tranches de la garde (`AudioFamilyTests`, `SpriteFamilyTests`).
  - Résultats : build 0 erreur ; hors `RealDisc` et `Generator` 112/112 ; `RealDisc` 39/39 (1 min 7 s) ; `SpriteFamilyRealDiscTests` 1/1 ;
    génération Release France dans `alundra-generator-work/t7.1a/project` : sortie 0, extraction 15,4 s, audio 85,4 s, total 175,5 s ;
    manifeste : 24 083 fichiers, seul `report.json` change contre A ; `compare_reports.py` : égal après normalisation ;
    « Tiled import failed » : 0.
- T7.1b, lecture directe des cartes natives (2026-11-07) :
  - Sites convertis (la chaîne de membres est l'ancien chemin de propriété JSON, `mapping.md` 2.1) : `SpriteFamilyConsumer` ne sérialise plus
    `map_{id}.json` ni n'écrit la feuille de tuiles (`MapTileSheet` ne fait rien ; aucun code du convertisseur ne lisait
    `map_{id}_tilesheet.png`, vérifié par `rg tilesheet` : seulement des commentaires et les tests du magasin) ; le `GameMap` de chaque carte
    est celui de `SpriteFamilyData.Maps` (rappel `Map`). Les écrivains reçoivent `SpriteFamilyData` (paramètre ajouté après `inputDirectory`,
    qui ne sert plus qu'à `MapDiscovery` et au chemin virtuel) et testent l'existence par `Maps.TryGetValue` :
    - `BackdropReader.Read(GameMap, int)` : `ScrollParameters` (`Infos.Enabled/AnimNum/ModeLayer/BGColorA`, `HasGraphics`, `Graphics` uint vers long,
      `Data`, `TileSheetImageData`, `PaletteWords`, `WaveLut` copiés, `Overlay` uint en `checked((int))` comme le `GetInt32` du JSON, `LayerInfos`,
      `Scrollars` (sbyte), `Cellulars`, `Cells` (short, sbyte)) ; un `ScrollParameters` nul donne un document vide ;
    - `EventCodeReader.Read(GameMap, int)` : `SpriteInfo.Header` (les 14 champs, dont `EventCodesFSize` tel qu'écrasé à la construction des
      codes, `mapping.md` 2.3) et `SpriteInfo.EventCodes` (six tables `short[]` et `Codes` `byte[]` élargis en `int[]`) ;
    - `CellMetadataReader.Read(companion, GameMap, int)` : `Map.MapTiles[i].WallTiles` (`Offset` sbyte, `Tiles` ushort élargis en `int`) ; les
      `WallTilesOffset` doublés viennent toujours du modèle companion (T7.1a), ceux de la carte ne sont pas relus ; un `Map` ou des `MapTiles` nuls
      lèvent `InvalidOperationException` comme le `GetProperty` du JSON ;
    - `WorldWriter.MapObjectCounts.Read(GameMap)` (devenu public pour les tests) : `SpriteInfo.Entities.Entities`, `SpriteInfo.MapEvents.Records`,
      `Info.Portals` (`DestMapId`) ; `YarnDialogueWriter` : `GameMap.Strings` par `StringTableReader.ReadMapStrings(string?[]?)` (la lecture par
      chemin est retirée) ; `CellMetadataWriter`, `NavigationWriter`, `BackdropWriter`, `EventCodeWriter` : existence et lecture par le `GameMap`.
  - État des `GameMap` (vérifié, non supposé) : les écritures sur ces objets après le chargement sont AtlasX/AtlasY (avant le rappel `Map`) ;
    `TiledMapExporter` (`ComputeTiledMap`, après le rappel `Map`) ne fait que lire ; aucun des lecteurs convertis n'affecte un membre (les tableaux
    sont copiés). Mesure : `NativeMapRealDiscTests` prend le SHA-1 de la sérialisation de chaque carte au rappel `Map`, la refait en lisant (après la
    boucle, avant les écrivains) puis une seconde fois après l'exécution des écrivains d'événements et de fonds : 0 dérive sur 483 cartes aux deux
    contrôles ; `SpriteFamilyRealDiscTests` fait toujours le contrôle des 484 cartes. Limite : les phases qui lisent ensuite (cellules, navigation,
    mondes, dialogues) ne sont pas rejouées dans ce test ; leur lecture est celle comparée ci-dessous et la génération complète les couvre par le manifeste.
  - Tests : `NativeMapFamilyTests` (13 tests, sans disque ; objets de l'analyseur construits par leurs constructeurs ou sans constructeur avec leurs
    champs posés) : chaque lecteur converti comparé au lecteur JSON qu'il remplace, appliqué à la sérialisation de l'extracteur du même objet
    (couche en mode Tiles avec scrollar, couche Cellular et cellule, teinte, table d'ondes, carte désactivée, sans graphiques, sans `ScrollParameters`,
    pointeur de teinte hors des données ; en-tête et tables absents ; piles de murs ; compteurs ; chaînes ; recherche par le détenteur). Les lecteurs JSON
    de référence sont dans `JsonReferenceReaders.cs`, **générés** par `git show HEAD:` à partir des lecteurs d'avant T7.1b (seule la partie `JsonElement`).
    `NativeMapRealDiscTests` (`Category=Generator`, 1 test, 29 à 36 s : boucle des cartes 14,6 s, comparaison des 483 cartes 7,7 s, écrivains
    d'événements 0,4 s et de fonds 1,5 s, contrôle d'état final 4,1 s) : magasin vide (0 entrée, 0 écriture ignorée), les cinq lecteurs égaux aux
    lecteurs JSON sur les 483 cartes (330 fonds activés, 163 881 piles de murs, compteurs 9 741 / 9 631 / 3 316 / 1 714 = les totaux de
    `WorldWriter.CheckInvariants`), et les 1 303 fichiers des écrivains d'événements et de fonds égaux au manifeste de A. Tests existants mis à jour :
    garde du magasin (`SpriteFamilyTests`, `AudioFamilyTests` : tranche « T7.1 native maps »), consommateur, `TiledFamilyTests` et
    `TiledFamilyRealDiscTests` (lecture des piles de murs par un `GameMap`), `SpriteFamilyRealDiscTests` (plus de `map_{id}.json` dans le magasin).
  - Magasin : 966 entrées avant, **0** après ; `DroppedCount` 0 (plus aucune écriture). Liste de retrait, tranche « T7.1 native maps »
    (`MemorySink.NativeMapsFamily`) : les motifs `^data/map_[0-9]+\.json$` et `^data/map_[0-9]+_tilesheet\.png$` ; la garde combinée dit
    « T4.1 text and interface, T5.1 audio, T6.1 sprites and effects, T7.1 Tiled, T7.1 native maps ». Toute lecture de ces chemins échoue avec le nom de
    la tranche. Le magasin, l'interface d'entrée et `InputFiles` restent (T8.1).
  - Résultats : builds Release du générateur et des tests 0 erreur ; hors `RealDisc` et `Generator` 125/125 (112 + 13) ; `RealDisc` 9/9 (générateur) et
    39/39 (`PsxDiscImage.Tests`, 18 s) avec `PSXDISCIMAGE_REALDISC_PATHS` ; `Category=Generator` hors bout en bout 5/5 (2 min 48 s : sprites 31 s, audio
    1 min 19 s, Tiled 19 s, cartes natives 36 s, texte et interface 0,3 s) ; bout en bout `GeneratorEndToEndTests` 1/1 (2 min 46 s). Génération
    (Release, exe lancé depuis son dossier, `t7.1b/project`, `t7.1b/generate.log`) : code 0 ; extraction 9,6 s (15,4 s en T7.1a), audio 54,8 s, total
    98,6 s (175,5 s en T7.1a ; écarts de charge de la machine, non analysés) ; « Extraction: 0 files in memory » ; `Phase2.CellMetadata` 2,3 s,
    `Phase6.Events` 0,12 s, `Phase9.Backdrops` 1,2 s. « Output: 24082 files, 1868,96 MB », « Verification: PASSED (20132 loaded, 2477
    existence-checked) ». `manifest.py` : 24 083 fichiers ; `diff_manifests.py` contre `t0.2/manifest-1.sha1` : AJOUTÉS 0, RETIRÉS 0, CHANGÉS 1
    (`report.json`), code 0 ; `compare_reports.py` : « equal after normalization », code 0 ; « Tiled import failed » : 0.
  - Écarts de messages (jamais déclenchés sur le disque français, comptes inchangés) : « fichier de carte natif introuvable » devient « the game map
    was not extracted » (sans chemin de fichier), l'avertissement « no 'Strings' array » ne cite plus de chemin ; un `SpriteInfo` ou un `Info` nul
    est lu comme vide (l'ancien code lançait sur le JSON nul dans le compteur d'objets) ; aucune carte du disque français n'est dans ces cas
    (0 carte sans table de chaînes, mesuré).
- Vérification et clôture (2026-11-07) : génération Release neuve par un vérificateur (`t7.1-verify`) : code 0, 99,9 s (extraction
  10,3 s, audio 54,5 s ; ancienne chaîne 72,3 s + 65,9 s) ; journal « Extraction: 0 files in memory » ; seul `report.json` change contre
  A, rapports égaux après normalisation, aucune « Tiled import failed » ; tests avec les variables, bout en bout excepté : 139/139
  (2 min 59 s). Relecture adverse : CONFIRMED (jeu de tuiles du moteur construit depuis le modèle sans texte `.tsj` ; aucun JSON ni PNG
  intermédiaire ; correspondance exacte des membres ; magasin vide, toute lecture refusée ; tests non vides). Constats bas, DEFER (P4,
  inatteignables sur le disque français) : A1 le constructeur ne tolère pas `Tiles` ou `Properties` nuls (l'exportateur rend toujours
  des listes) ; A2 une propriété texte au format date serait lue comme date par le moteur et pas par le constructeur (l'exportateur
  n'écrit que des entiers) ; A3 l'état des modèles Tiled après le rappel n'est prouvé que par lecture et par l'égalité du manifeste ;
  A4 un `SpriteInfo`, `Info` ou `ScrollParameters.Infos` nul ne lève plus comme le lecteur JSON (0 carte concernée, déjà consigné).

## Phase 8 — Retrait de l'échafaudage et clôture (G8)

### ✅ T8.1 — Retrait de l'échafaudage

- Objectif : supprimer le magasin en mémoire et l'interface d'entrée ; prouver qu'aucune donnée intermédiaire ne reste.
- Recherches sur les sources du générateur (`alundra-project-generator/`, hors `bin/` et `obj/`), chacune citée avec sa
  commande et son résultat dans la note de validation :
  1. les noms de types du magasin et de l'interface de P7 : 0 occurrence ;
  2. dans les **littéraux de chaîne** seulement (les commentaires ne comptent pas), en recherche sensible à la casse (le
     projet écrit `Data/`, `UI/`, `Sounds/`, qui ne doivent pas compter), les chemins et noms de `data-extracted/` ;
     seule exception admise : un texte de rapport identique, octet pour octet, à une chaîne du `report.json` normalisé du
     projet A, nommé dans la liste d'exceptions (au moins le message de `Writers/UiWriter.cs:292-293` du convertisseur,
     `UiWriter.cs:278-279` de la copie du générateur depuis T4.1, `Messages[6]`) ;
     motifs : (`data/`, `ui/`, `sound/`, `memorycard/`, `closing/`, `tiled/`,
     `map_alundra.json`, `map_` suivi d'un indice et de `.json`, `_spritesheet.png`, `_effectsheet.png`,
     `_tilesheet.png`, `_tileset.tsj`, `.alundra.json`, `bgm.json`, `sfx.json`, `BALANCE.BIN.json`, `ETC_RES.R.json`,
     `font3.json`, `wind.json`) : 0 occurrence ;
  3. `JsonSerializer.Serialize`, `JsonDocument.Parse`, `JsonNode.Parse`, `new Bitmap(`, `Image.FromStream`,
     `Image.FromFile` : chaque occurrence restante écrit ou relit un fichier **du projet**, ou lit une entrée hors disque
     de la section « Entrées » de `mapping.md` (par exemple `maps.json` par `Readers/MapCatalogReader.cs:98`, les CSV),
     et figure dans une liste d'exceptions nommées avec sa raison (dont la méthode de `hero_effects.json`) ; toute autre
     occurrence fait échouer la tâche ;
  4. l'entrée par chemin `ImportTiledMap(string, string)` du moteur : 0 appel ;
  5. la sérialisation faite pour le générateur hors de ses sources : liste de toutes les API d'`AlundraExtraction`
     qu'il appelle et qui rendent du texte JSON ou des octets PNG, WAV ou autre ; chacune doit aboutir à un fichier du
     projet (écrit tel quel ou passé à l'import du moteur comme contenu d'un fichier du projet) et figurer dans la liste
     d'exceptions nommées ; toute autre fait échouer la tâche.
- Validation : B égal à A hors E, `report.json` normalisé compris ; durées des deux chaînes rapportées (D11).
- Commit : `refactor(generator): transitional store removed`
- Validation faite (2026-11-07) :
  - Retiré : `alundra-project-generator/Scaffold/` en entier (`MemorySink.cs`, `MemoryInputStore.cs`, `IInputStore.cs`, `InputFiles.cs`,
    `DroppedPaths.cs`, `GlobalUsings.cs`) ; le porteur ambiant `TiledFamily.Current` (`Readers/TiledFamilyData.cs`) ; le paramètre `sink` de
    `SpriteFamilyData.Create` et le constructeur à sink de `SpriteFamilyConsumer` ; la racine d'entrée virtuelle (`inputRoot` de `Program.cs`)
    et tous les paramètres `inputDirectory` des rédacteurs (`TileMapWriter`, `CellMetadataWriter`, `NavigationWriter`, `EntityPrefabLinkWriter`,
    `YarnDialogueWriter`, `EventCodeWriter`, `WorldWriter`, `BackdropWriter`, `EffectWriter`) ; la branche « fichier du magasin » de
    `TextureAssetWriter.EnsureTexture(chemin)` (reste la copie d'un PNG cuit en dossier temporaire par `BackdropWriter`, `NavigationWriter`,
    `UiBoxWriter`). `MapDiscovery.DiscoverMapIndices` reçoit le `TiledFamilyData` ; les rédacteurs qui ont `SpriteFamilyData` lisent
    `spriteData.Tiled`, `TileMapWriter.ConvertMaps` et `EntityPrefabLinkWriter.LinkMaps` reçoivent le `TiledFamilyData` (`Program.cs` passe
    `spriteData.Tiled`). `Program.cs` garde l'ordre (`DefaultExtraction.Load`, `TextAndUiData.Create`, `SpriteFamilyData.Create` =
    `ProcessAllMaps` avec `SpriteFamilyConsumer`, `AudioData.Create`), sans `MemorySink`.
  - Chemin logique du `.tmj` pour l'import par contenu (`TileMapWriter`) : `<dossier du .tmj du projet>/logical-source/map_{id}.tmj`
    (jamais créé sur disque ; le moteur ne lit que les octets et modèles fournis). Les sorties sont égales à A (manifeste ci-dessous).
  - Clés de cache et messages reformulés (aucun ne peut figurer dans le rapport de A, qui n'a pas d'erreur et six avertissements dont
    aucun de ceux-ci) : clés `ui/wind.png`, `ui/font3.png` devenues `wind.png`, `font3.png` ; clés `memorycard/…`, `closing/…`, `data/…`
    devenues le nom de fichier (distincts entre les trois groupes ; compteur `Assets.UiTexture` inchangé, report.json égal) ; messages « source Tiled
    map not found at '<chemin>' », « companion file not found at '<chemin>' », « is not in wind.json », « rectangle of its ui/font3.json
    record » sans nom de fichier d'entrée ; l'avertissement « tileset or Tiled map not found » de `WriteWallPlacements` (inatteignable : la
    carte est déjà résolue) est retiré, `WriteWallPlacements` reçoit le `TiledMapData`.
  - Tests : 16 retirés (gardes du magasin : `TextAndUiFamilyTests` 14 dont les 10 cas du Theory, `AudioFamilyTests` 1, `SpriteFamilyTests` 1) ;
    ajouté `alundra-project-generator.Tests/CapturingSink.cs` (assistant de test, `IExtractionSink` qui garde les octets, pour comparer les WAV
    du générateur à ceux d'`AudioExtraction.WriteBgmTrack`/`WriteSfx`, 2 tests conservés) ; tous les tests de famille et le test de bout en bout
    conservés, appels recâblés (suppression de `store`, de `TiledFamily.Current`, de `InputFiles.Store`, argument `imagePath`/`"ignored"`).
  - Recherche 1, `rg -n --glob '!bin/**' --glob '!obj/**' "MemorySink|MemoryInputStore|IInputStore|InputFiles|DroppedPaths|TiledFamily\.Current|\bTiledFamily\b|Scaffold" .`
    dans `alundra-project-generator/` : 0 occurrence (code de sortie 1). Le dossier `Scaffold/` n'existe plus.
  - Recherche 2, littéraux de chaîne seulement (commentaires exclus), sensible à la casse, outil
    `python -I -X utf8 <scratchpad>/find_literals.py alundra-project-generator` (analyseur lexical C# : commentaires, littéraux réguliers, verbatim,
    interpolés, bruts ; motifs : `data/`, `ui/`, `sound/`, `memorycard/`, `closing/`, `tiled/`, `map_alundra\.json`, `map_(\d+|\{…\})\.json`,
    `_spritesheet\.png`, `_effectsheet\.png`, `_tilesheet\.png`, `_tileset\.tsj`, `\.alundra\.json`, `bgm\.json`, `sfx\.json`, `BALANCE\.BIN\.json`,
    `ETC_RES\.R\.json`, `font3\.json`, `wind\.json`) : 7 littéraux.
    - (a) `Writers/UiWriter.cs:278` « Data/balance.json is a structured recopy of BALANCE.BIN.json with unknown field names kept; … » : sixième
      message (`Messages`) du `report.json` de A, identique octet pour octet (`compare_reports.py` : égal après normalisation).
    - (b), AMENDEMENT décidé par la session principale le 2026-11-07 (constat A1 de T6.1 ; raison : ces littéraux nomment des fichiers du projet dont
      le nom est celui de A) :
      `Readers/SpriteBankReader.cs:238` `map_alundra_spritesheet.png` = `Sprites/Textures/map_alundra_spritesheet.png` (manifeste de A) ;
      `Readers/SpriteFamilyData.cs:69` `map_{id}_spritesheet.png` = `Sprites/Textures/map_100_spritesheet.png` et les autres cartes (manifeste de A) ;
      `Readers/SpriteFamilyData.cs:72` `map_{id}_effectsheet.png` = `Maps/Arena Melzas 1/Arena Melzas 1 (Boss)-327/effects/map_327_effectsheet.png`
      et 85 autres (manifeste de A, 87 lignes `_effectsheet.png` avec celle de `map_alundra`) ;
      `Writers/EffectWriter.cs:197` `map_alundra_effectsheet.png` = `Data/effects/map_alundra_effectsheet.png` (manifeste de A).
    - (c), AMENDEMENT décidé par la session principale le 2026-11-07 (T8.1 ; raison : une graine d'identité passée à `Ids.For` n'est pas un chemin
      lu, elle fixe l'identifiant d'un actif de A, l'égalité étant prouvée par le manifeste, et la changer changerait le catalogue de A) :
      `Writers/AudioWriter.cs:79` `sound/bgm/{fichier}` (graine de l'`AssetId` de chaque WAV de `Musics/`) et `:121` `sound/sfx/{fichier}` (idem
      pour `Sounds/`), 1 041 WAV du catalogue ; preuve : manifeste B égal à celui de A (CHANGÉS : `report.json` seul) ; changer la graine change les GUID (constat de la
      première passe) et sort le projet de cette égalité. Gardés tels quels, commentaire de chaque graine mis à jour (« exception T8.1 catégorie (c) »).
    - Total : (a) 1 littéral, (b) 4, (c) 2 = 7, aucun autre.
  - Recherche 3, `rg -n --glob '*.cs' --glob '!bin/**' --glob '!obj/**' 'JsonSerializer\.Serialize|JsonDocument\.Parse|JsonNode\.Parse|new Bitmap\(|Image\.FromStream|Image\.FromFile' .` :
    23 occurrences, toutes dans la liste ; aucun `JsonNode.Parse`, `Image.FromStream`, `Image.FromFile`.
    - Relance du 2026-11-07 (après l'amendement de l'analyseur) : mêmes 23 occurrences aux mêmes lignes.
    - Écrivent un fichier du projet : `CellMetadataWriter.cs:104, 151, 186` (propriétés personnalisées `AlundraCells`, `AlundraWallPlacements`,
      `AlundraFloorPlacements` du `.tileMap`) ; `BackdropWriter.cs:252` (compagnon de fond) ; `UiWriter.cs:145` (`UI/wind-sprites.json`) ;
      `UiWriter.cs:263` (`Data/balance.json`, sérialisation directe de `BalanceBin`, exception prévue en T4.1) ; `AudioWriter.cs:184` (manifestes
      `Musics/bgm-manifest.json`, `Sounds/sfx-manifest.json`) ; `SpriteWriter.cs:1148` (`Sprites/hero/hero_effects.json`, méthode de `mapping.md`),
      `:1235` (`Data/sprite-records.json`), `:1278` (`Data/map-sprite-indices.json`) ; `EventCodeWriter.cs:80` (compagnon d'événements) ;
      `FontWriter.cs:321` (`UI/font3-charset.json`) ; `EffectWriter.cs:271, 277, 293, 295` (morceaux du compagnon d'effets) ; `ConversionReport.cs:148`
      (`report.json`).
    - Bitmaps construits pour cuire un PNG du projet (pas une lecture d'entrée) : `UiBoxWriter.cs:143` (boîtes `UI/Textures/<boîte>.png`),
      `BackdropImageBuilder.cs:56, 124, 154` (couches, image transparente et feuille de tuiles de fond), `NavigationWriter.cs:100`
      (`Data/Navigation.png`).
    - Entrée hors disque (section « Entrées » de `mapping.md`) : `Readers/MapCatalogReader.cs:98` (`maps.json`, livré avec le générateur).
  - Recherche 4, `rg -n --glob '*.cs' --glob '!bin/**' --glob '!obj/**' 'ImportTiledMap\b' .` : 0 occurrence ; le seul appel est
    `ImportTiledMapContent` (`Writers/TileMapWriter.cs:79`).
  - Recherche 5, API d'`AlundraExtraction` appelées par le générateur qui rendent du JSON ou des octets (appels listés par `rg` sur
    `ExtractionImages|ExtractionAudio|TiledMapExporter\.Serialize|ProcessAllMaps|ComputeBgm|ComputeSfx|ExtractionJson`) :
    `ExtractionImages.EncodePng` (`Readers/TextAndUiData.cs:89, 95, 101, 106, 108` ; `Readers/SpriteFamilyData.cs:153`) : PNG écrits tels quels dans
    le projet par `TextureAssetWriter.EnsureTexture(octets)` (cartes mémoire, fermeture, chargement, `font3.png`, `wind.png`) ou donnés à l'import
    du moteur comme contenu du PNG de jeu de tuiles (`TileMapWriter`) ; `ExtractionAudio.EncodeStereoWav` et `EncodeMonoWav` (`Readers/AudioData.cs:62,
    69`) : WAV écrits tels quels (`Musics/`, `Sounds/`) ; `TiledMapExporter.Serialize` (`TileMapWriter.cs:67`) : octets du `.tmj` du projet, écrits tels
    quels et passés à `ImportTiledMapContent` ; `ExtractionJson.Options` (`SpriteWriter.cs:1148`, `UiWriter.cs:239`) : options seulement, pour
    `hero_effects.json` et `Data/balance.json` (recherche 3) ; `MapExtraction.ProcessAllMaps` (`SpriteFamilyData.cs:101`) rend par rappels les PNG de
    feuilles de sprites et d'effets (écrits tels quels dans le projet). `ComputeBgm`, `ComputeSfx` et les autres `Compute*` rendent des objets ou des
    échantillons, pas du texte ni des octets d'image.
    Relance du 2026-11-07 avec `rg -n --glob '*.cs' --glob '!bin/**' --glob '!obj/**' 'ExtractionImages|ExtractionAudio|TiledMapExporter\.Serialize|ProcessAllMaps|ComputeBgm|ComputeSfx|ExtractionJson|MapTileSheet|WantsTileSheets' alundra-project-generator` :
    mêmes appels (`SpriteFamilyData.cs:151` pour `EncodePng` du jeu de tuiles Tiled) ; `MapTileSheet` : 0 appel et 0 définition dans le générateur ;
    `WantsTileSheets` : seule occurrence `SpriteFamilyData.cs:134` (`=> false`). Plus d'exception : aucun calcul fait pour le générateur n'est jeté.
  - AMENDEMENT de l'analyseur, décidé par la session principale le 2026-11-07 (T8.1, constat de la première passe : `ProcessAllMaps` calculait puis le
    générateur jetait le PNG de feuille de tuiles, recherche 5 en échec). Changement (`alundra-datas-analyser/AlundraTools/AlundraExtraction/`) :
    `IMapFamilyConsumer.WantsTileSheets` (membre d'interface par défaut, `true`) ; `MapTileSheet` devient un membre d'interface par défaut sans effet
    (`SinkMapFamilyConsumer` le redéfinit, inchangé) ; `MapExtraction.ProcessMap` n'appelle `ComputeTileSheetPng` ni `MapTileSheet` que si
    `WantsTileSheets`. Le consommateur du générateur répond `false`. Contrôle d'état avant changement : `GameMapHelper.ComputeTileSheet` ne lit que la
    carte (`Map.MapTiles`, `Info.SpriteMapEntries`) et appelle `GameMap.GetTileBitmap`, dont le seul effet de bord est de remplir `_tileCache`
    (mémo par indice de tuile, valeur pure de `GenerateTileBitmap(tile, palette)`, jamais modifiée ni libérée : `TiledMapExporter.cs:114` la lit avec
    `DrawImage`, comme `ComputeTileSheet`) ; aucun autre lecteur de `_tileCache` ; rien d'autre n'est muté (pas d'AtlasX/AtlasY). Sauter le calcul
    ne peut donc changer aucune sortie suivante (au pire un `Info.Palettes[...]` hors bornes levé par la feuille de tuiles ne se lève plus, ce qui ne
    se produit pas aujourd'hui puisque l'extracteur termine). Preuve que l'extracteur est inchangé : `dotnet build Alundra.sln -c Release` et en Debug :
    « 4 Erreur(s) », toutes NU1605 (MonoGame 3.8.5.1 → 3.8.4.1) comme avant ; `AlundraDataExtractor` en Release : 0 erreur ; extraction fraîche
    (exe Release depuis son dossier, `EntityNames.csv` à côté, entrée `…/Alundra (France)_extracted`) dans `t8.1a/data-extracted` (72 s, journal
    `t8.1a/extract.log`) : `diff -rq t0.2/data-extracted-1 t8.1a/data-extracted` vide ; journal égal à `t0.2/extract-1.log` hors la ligne « To » ;
    les 483 `map_N_tilesheet.png` y sont toujours.
  - AMENDEMENT du critère de la recherche 2, catégories (a), (b), (c) : voir la liste ci-dessus, décidés par la session principale (b : T6.1 constat A1,
    c : T8.1).
  - Constructions : `dotnet build -c Release` du générateur et des tests, 0 erreur (avertissements CS8632 préexistants du moteur seulement).
    `dotnet test -c Release --no-build --blame-hang-timeout 10m --filter "Category!=RealDisc&Category!=Generator"` : 109/109 (125 − 16 retirés) ;
    `Category=RealDisc` avec `PSXDISCIMAGE_REALDISC_PATHS` : 9/9 ; `Category=Generator` avec les deux variables : 6/6 en 4,08 min, dont
    `GeneratorEndToEndTests` 1 min 46 s, `NativeMapRealDiscTests` 31 s, `SpriteFamilyRealDiscTests` 31 s, `AudioRealDiscTests` 1 min 1 s,
    `TiledFamilyRealDiscTests` 12 s, `TextAndUiRealDiscTests` 0,4 s (relance après l'amendement de l'analyseur ; les doublures de test
    `SnapshotConsumer` relaient `WantsTileSheets`, `SpriteFamilyTests` vérifie qu'il vaut `false`).
  - Génération après l'amendement (Release, exe lancé depuis son dossier, `t8.1b/project`, `t8.1b/generate.log`) : code 0 ; extraction 6,4 s, audio
    52,3 s, total 89,1 s ; « Output: 24082 files, 1868,96 MB », « Verification: PASSED (20132 loaded, 2477 existence-checked) » comme A.
    `manifest.py` : 24 083 fichiers, empreinte `7909d5c46141a40a7d2170ab87be892f8c0c53f4` (diffère de celle de la première passe par le seul
    `report.json`, qui contient les durées) ; `diff_manifests.py` contre `t0.2/manifest-1.sha1` : AJOUTÉS 0, RETIRÉS 0, CHANGÉS 1 (`report.json`),
    code 0 ; `compare_reports.py` (chemins absolus) : « equal after normalization », code 0 ; « Tiled import failed » : 0.
  - Durées (D11, rapportées sans seuil) : ancienne chaîne (`reference.md`) extraction 72,3 s + conversion 65,9 s = 138,2 s (second passage 85,4 s +
    82,2 s = 167,6 s) ; extracteur modifié, nouvelle extraction 72 s ; générateur 89,1 s (première passe de T8.1 : 88,0 s ; T7.1b : 98,6 s).

  - Passe de reprise (2026-11-07, constat CONFIRMED d'un audit indépendant : `ProcessAllMaps` calculait ET encodait en PNG la feuille de sprites des
    484 cartes, le générateur n'en écrivait que 104, 380 PNG étaient jetés, recherche 5 en échec ; constat bas : `BackdropWriter`, `NavigationWriter` et
    `UiBoxWriter` enregistraient leurs PNG cuits dans un dossier de `%TEMP%` que `TextureAssetWriter.EnsureTexture(chemin)` recopiait). Cette passe
    remplace l'état précédent des points « racine d'entrée / dossier temporaire » ci-dessus.
    - AMENDEMENT de l'analyseur (décidé par la session principale) : le tassement (AtlasX/AtlasY) est séparé du dessin et de l'encodage.
      `GameMapHelper.PackSpriteSheet(gameMap, mode)` (interne) résout la disposition et marque AtlasX/AtlasY ; `GameMapHelper.DrawSpriteSheet(gameMap, disposition)`
      (interne) dessine ; `ComputeSpriteSheet` = les deux, dans cet ordre (avant : dessin puis marquage ; le dessin ne lit pas AtlasX/AtlasY). API publique
      (`AlundraExtraction`) : `IMapFamilyConsumer.WantsSpriteSheetPngs` (membre par défaut, `true`), `AlundraMapSpriteSheetDeferred(DeferredSpriteSheet)` et
      `MapSpriteSheetDeferred(int, DeferredSpriteSheet)` (membres par défaut sans effet) ; `DeferredSpriteSheet.EncodePng()` dessine puis encode avec
      `ExtractionImages.EncodePng` (rien n'est mis en cache) ; `SpriteExtraction.PackSpriteSheet`. `ProcessAlundraMap` et `ProcessMapSheets` appellent la
      forme différée seulement si `WantsSpriteSheetPngs` est faux, au même point (avant `AlundraMap`/`Map`, après la feuille de sprites, avant la feuille
      d'effets) ; le défaut et `SinkMapFamilyConsumer` sont inchangés (encodent et écrivent aussitôt). Feuilles d'effets : inchangées (voir les comptes ci-dessous : 87 calculées, 87 écrites).
    - État relu, non supposé : le dessin lit la disposition (`DrawOrder`, `PositionBySignature`), les champs `Spritesheet`, `Palette`, `SourceX`, `SourceY`,
      `Swidth`, `Sheight` de chaque `SiImage` (`Signature` et tous sauf `Swidth` sont `readonly` ; `Swidth` n'est affecté qu'au constructeur : `rg` sur
      `Swidth =` ne trouve que `SiImage.cs:64`), `GameMap._spriteSheetImageData` (affecté seulement par `GameMap.Load`, appelé une fois par carte, `SiImage`
      de cartes distinctes) et `SpriteInfo.PaletteWords` (champ `readonly`, rempli au constructeur). Rien n'est modifié entre le tassement et un dessin
      ultérieur. Preuve par mesure : `SpriteSheetLazinessRealDiscTests` (ci-dessous) compare les 484 feuilles différées, encodées après la boucle, aux octets du chemin
      de l'extracteur (`SpriteExtraction.ComputeSpriteSheetPng`, au rappel de la carte) : 0 différence.
    - Preuve que l'extracteur est inchangé : `AlundraExtraction` et `AlundraDataExtractor` en Release : 0 erreur ; `dotnet build Alundra.sln` : « 4 Erreur(s) »,
      toutes NU1605 ; extraction fraîche (exe Release lancé depuis son dossier, `EntityNames.csv` à côté, entrée `…/Alundra (France)_extracted`) dans
      `t8.1c/data-extracted` (journal `t8.1c/extract.log`) : code 0, 68 s, 4 536 fichiers ; `diff -rq t0.2/data-extracted-1 t8.1c/data-extracted` : vide ;
      journal égal à `t0.2/extract-1.log` hors la ligne « To » (`diff` vide).
    - Générateur : `SpriteFamilyConsumer.WantsSpriteSheetPngs` = `false` ; `SpriteSheetSource` (nouveau, `Readers/SpriteFamilyData.cs`) tient la feuille et la
      dessine/encode à l'appel de `Encode()` (compte `EncodeCount`) ; `MapSpriteData.SpriteSheet`, `SpriteFamilyData.AlundraSpriteSheet`,
      `SpriteFamilyData.SpriteSheetsEncoded` (somme) remplacent les tableaux d'octets ; `TextureAssetWriter.EnsureTexture` gagne une surcharge qui prend un
      `Func<byte[]>` appelé seulement si la texture n'est pas déjà au cache (`SpriteWriter.EnsureSpritesheetTexture` l'utilise : l'ancien argument était évalué
      à chaque appel, même sur un succès de cache). La surcharge « chemin de fichier » est supprimée. `BackdropWriter`, `NavigationWriter` et `UiBoxWriter`
      encodent leur bitmap en mémoire (`ExtractionImages.EncodePng`, même encodeur que `Bitmap.Save(chemin, Png)`) et passent par la surcharge octets (clé de cache =
      chemin relatif du PNG du projet) ; plus aucun dossier ni fichier temporaire. `Program.cs` affiche « Sprite sheets: 484 packed, N drawn and encoded ».
    - Tests : `SpriteSheetLazinessRealDiscTests` (`Category=Generator`, nouveau) : 484 feuilles (map_alundra et 483 cartes) différées == octets de l'extracteur (0
      différence), 0 feuille encodée par la boucle, puis un passage de `SpriteWriter.ConvertSprites` : 104 encodées == 104 écrites (`Sprites/Textures/*_spritesheet.png`) ;
      boucle 6,1 s, encodage différé des 484 feuilles et comparaison 0,9 s, écrivain 8,0 s. `SpriteFamilyTests` : +2 (comptage des encodages, `EnsureTexture` ne
      produit pas le PNG d'une texture au cache). Les doublures `SnapshotConsumer` relaient `WantsSpriteSheetPngs` et les rappels différés ; `SpriteFamilyRealDiscTests`
      encode à la demande les feuilles qu'il compare au manifeste.
    - Résultats : builds Release du générateur et des tests 0 erreur ; hors `RealDisc` et `Generator` 111/111 ; `RealDisc` 9/9 avec `PSXDISCIMAGE_REALDISC_PATHS` ;
      `Category=Generator` avec les deux variables 7/7 en 3,95 min (`GeneratorEndToEndTests` 1 min 47 s, `AudioRealDiscTests` 54 s, `SpriteFamilyRealDiscTests` 25 s,
      `NativeMapRealDiscTests` 22 s, `SpriteSheetLazinessRealDiscTests` 16 s, `TiledFamilyRealDiscTests` 10 s, `TextAndUiRealDiscTests` 0,3 s).
    - Génération (Release, exe lancé depuis son dossier, `t8.1d/project`, `t8.1d/generate.log`) : code 0 ; extraction 5,4 s, audio 52,3 s, total 89,2 s (90 s mesurées par le
      shell) ; « Output: 24082 files, 1868,96 MB », « Verification: PASSED (20132 loaded, 2477 existence-checked) », « Sprite sheets: 484 packed, 104 drawn and encoded ».
      `manifest.py` : 24 083 fichiers, empreinte `3886932b36062ba20d0dd0c40b3e1e3114166699` (ne diffère de A que par `report.json`) ; `diff_manifests.py` contre
      `t0.2/manifest-1.sha1` : AJOUTÉS 0, RETIRÉS 0, CHANGÉS 1 (`report.json`), code 0 ; `compare_reports.py` : « equal after normalization », code 0.
    - Les cinq recherches relancées (mêmes commandes que ci-dessus, `alundra-project-generator/` hors `bin/` et `obj/`) : (1) 0 occurrence (code 1) ; (2) 7 littéraux,
      les mêmes que ci-dessus (a) 1, (b) 4, (c) 2, lignes de `SpriteFamilyData.cs` devenues 99 (`map_{id}_spritesheet.png`) et 102 (`map_{id}_effectsheet.png`), les
      autres inchangées ; (3) 23 occurrences, mêmes fichiers, lignes déplacées : `BackdropWriter.cs:243`, `UiBoxWriter.cs:131`, `NavigationWriter.cs:99` (les autres
      inchangées), toutes dans la liste ; (4) 0 occurrence ; (5) voir les comptes.
    - Recherche 5, comptes par type de PNG (encodés pour le générateur == fichiers du projet `t8.1d/project`, comptés avec `find`) : feuilles de sprites 484 tassées, 104
      encodées, 104 `*_spritesheet.png` ; feuilles d'effets 87 calculées par l'extracteur (`map_alundra` et 86 cartes, `Effects.Sheets` 87), 87 `*_effectsheet.png` ;
      jeux de tuiles Tiled 483 encodés (`SpriteFamilyConsumer.TiledMap`), 483 PNG de jeu de tuiles (`Assets.Texture` 483) ; images d'interface 19 par `TextAndUiData`
      (3 cartes mémoire, 13 fermetures, `font3.png`, `wind.png`, `loading_screen.png`) + 13 boîtes d'inventaire cuites par `UiBoxWriter` = 32, 32 PNG sous `UI/Textures/` ;
      fonds 153 couches/images + 92 feuilles cellulaires = 245 encodés (`Backdrop.FramesExported` 153, `Backdrop.CellularSheetsExported` 92), 245 PNG `backdrop` ;
      `Data/Navigation.png` 1 et 1. Aucun PNG calculé pour le générateur n'est jeté ; les tuiles (`WantsTileSheets` faux) et les feuilles de sprites non écrites ne sont
      ni dessinées ni encodées.
    - Fichier temporaire : `rg -n -i 'GetTempPath|GetTempFileName|TempDirectory|temp folder|tempPng|BakeDir' --glob '!bin/**' --glob '!obj/**' alundra-project-generator` : 0 occurrence (code 1).
      Les tests créent encore un dossier de sortie sous `%TEMP%` (code de test, pas du générateur).
    - Exceptions de la recherche 5 : aucune ; toute API d'`AlundraExtraction` qui rend du texte ou des octets (liste de la première passe) aboutit à un fichier du projet.
- Vérification et clôture (2026-11-07) : trois passes. La première a retiré l'échafaudage et s'est arrêtée honnêtement sur deux points
  hors règle (graines `Ids.For`, feuilles de tuiles jetées) ; la deuxième a ajouté l'exception (c) et l'option `WantsTileSheets` ; son
  audit indépendant l'a RÉFUTÉE (constat confirmé par contre-vérification : 380 des 484 feuilles de sprites encodées puis jetées) ; la
  troisième a séparé le placement de l'encodage (`WantsSpriteSheetPngs`, encodage différé, 0 différence sur les 484 feuilles) et retiré
  les fichiers temporaires des PNG cuits. Vérification finale : génération Release neuve (`t8.1-verify2`) code 0, aucun fichier créé
  sous `%TEMP%` par la génération, seul `report.json` change contre A, rapports égaux après normalisation ; tous les tests 127/127
  (dont le bout en bout). Audit indépendant des cinq recherches : CONFIRMED. Constat bas restant, DEFER (P4) : `BackdropWriter`,
  `UiBoxWriter` et `NavigationWriter` encodent avant de consulter le cache de textures (aucun encodage perdu sur le disque français :
  245 et 13 PNG encodés, autant écrits). Écarts au plan consignés : deux commits de l'analyseur dans T8.1 (options du consommateur par
  carte), et les amendements (b) et (c) de la recherche 2, décisions de la session principale.

### ✅ T8.2 — Documentation, ADR, vérification indépendante

- Objectif : README du générateur ; ADR-0139 mise à jour si un choix a changé (nouvelle ADR sinon) ; `verifier` frais
  sur le critère d'acceptation ; rapport de fin.
- Validation : CONFIRMED.
- Commit : `docs(plan): project-generator closed`
- Documentation écrite (2026-11-07, partie documentaire seule ; la vérification indépendante et le rapport de fin restent à faire,
  la tâche reste 🚧) :
  - `alundra-project-generator/README.md` (anglais) : fonction, ligne de commande (P6) et codes de sortie de `Program.cs`, entrées
    (neuf fichiers du disque, CSV et `maps.json` à côté de l'exécutable), règle d'acceptation du disque, fonctionnement, ancienne
    chaîne et outils de comparaison (E = { `report.json` }), tests, catégories et variables d'environnement, durées mesurées
    (D11, rapportées sans seuil), limites (France seule, P10, O1 à O3, constats bas reportés) et emplacement des décisions.
  - `docs/decisions/0139-…md` : section « Amendment of 2026-11-07 » ajoutée sous le texte d'origine, qui est conservé (orchestration
    et étapes par famille dans `AlundraExtraction`, options du consommateur `WantsTileSheets` et `WantsSpriteSheetPngs`, espaces de
    noms des fichiers copiés conservés, objet jeu de tuiles construit sans `.tsj`, échafaudage retiré en T8.1, amendements (b) et (c)
    de la recherche 2).
  - `docs/decisions/0141-only-the-french-alundra-disc-is-accepted-by-its-boot-line-and-the-sha-1-of-the-nine-input-files.md`
    (nouvelle ADR, avec sa ligne dans `docs/decisions/README.md`) : règle BOOT + SHA-1 des neuf fichiers, mesurée en T3.2. Numéro :
    0138 et 0140 existent sur `chantier/theme3-moteur-script` (`git ls-tree`), 0139 est cette ADR de ce chantier ; 0141 évite la collision.
  - `ai-agent/README.md` : ligne du plan mise à jour (T8.2 en cours).
- Vérification indépendante et clôture (2026-11-07), vérificateur neuf sur le critère d'acceptation entier :
  1. Générateur sur l'image France (`t8.2-verify/project-b`, Release) : code 0, 141 s (extraction 6,1 s, audio 87,6 s) ; seul
     `report.json` change contre A (24 083 fichiers), rapports égaux après normalisation ; manifeste de A recalculé, inchangé
     (`d869b631…`).
  2. Ancienne chaîne gardée (D7) : convertisseur inchangé depuis `45665e60` ; extraction neuve par l'extracteur actuel identique à
     `t0.2/data-extracted-1` (`diff -rq` vide, 4 536 fichiers, 92,8 s) ; conversion de cette extraction (65,8 s) égale à A hors
     `report.json`, rapports égaux après normalisation. Durées (D11, rapportées sans seuil) : ancienne chaîne 92,8 + 65,8 = 158,6 s,
     générateur 141 s, sur la même machine, l'une après l'autre.
  3. Tests : `PsxDiscImage.Tests` 364/364, `alundra-casaengine-project-converter.Tests` 812/812, `alundra-project-generator.Tests`
     127/127 (dont `RealDisc` et `Generator`, test de bout en bout compris).
  4. Documentation : réfutée trois fois (contenu des fichiers copiés, tâche d'ajout de `FrenchDisc.cs` (erreur introduite par la
     session principale en corrigeant la première), lecteurs restés sur les chemins, lieu de lecture d'`EntityNames.csv`, références
     des tests `Generator`, liste des refus de l'ADR-0141), corrigée par la session principale après recomptage (`cmp` : 28 fichiers
     copiés différents dont `Program.cs` et `CliOptions.cs`, 6 nouveaux), puis CONFIRMED par un vérificateur neuf. Remarques de
     formulation restantes, DEFER (P4) : l'ADR-0141 dit des deux images sans `SYSTEM.CNF` qu'elles « n'ont pas de ligne BOOT » (le
     refus est « SYSTEM.CNF not found ») ; la première phrase du README dit « fichier par fichier » sans rappeler le périmètre du
     manifeste (exclusions précisées plus bas) ; une redite sur `Program.cs`/`CliOptions.cs` ; « only » au lieu de « by default » pour
     le masque de `compare_reports.py`.
  - Rien poussé ; rien fusionné. Les branches `chantier/project-generator` des clones de l'analyseur et du moteur du worktree sont à
    rapatrier par l'auteur (P11).
- Fusion (2026-11-07, demande de l'auteur : « corriges le compteur BalanceRecords et fusionne ») : O1 corrigé d'abord (`6a216b11`).
  Sous-modules d'abord, en `--no-ff` sur des branches d'intégration `chantier/merge-project-generator` créées dans les clones du
  worktree depuis `master` `3cde0f8` (analyseur, fusion `59ed1ac`) et `main` `92d8e847` (moteur, fusion `7484d431`), arbres identiques
  aux branches vérifiées ; les deux branches rapatriées par `fetch` dans les dépôts de sous-modules du checkout principal, puis
  `master` de l'analyseur avancé sur `59ed1ac` (non extrait) et `main` du moteur avancé en `--ff-only` sur `7484d431` (extrait chez
  l'auteur, sa modification locale de `CasaEngine.Launcher/Program.cs` intacte). Ensuite le parent : pointeurs des sous-modules sur
  les deux commits de fusion, puis fusion `--no-ff` de `chantier/project-generator` dans `main` par une branche d'intégration et une
  avance rapide de `main`. Rien poussé.

---

## Points ouverts

| Réf | Sujet | Tâche concernée |
|---|---|---|
| O1 | ~~Défaut existant du convertisseur recopié tel quel : `UiWriter.cs:286` cherche `BalanceRecords`, le champ de l'analyseur est `EntriesBySpriteIndex` ; le compteur du rapport vaut toujours 0.~~ **Corrigé le 2026-11-07 à la demande de l'auteur (« corriges le compteur BalanceRecords »), dans les deux chaînes** : le convertisseur compte le tableau `EntriesBySpriteIndex` du JSON extrait (et son test fabriquait un faux `BalanceRecords` : corrigé), le générateur compte `BalanceBin.EntriesBySpriteIndex` (`UiWriter.CountBalanceRecords`, test qui le lie au tableau compté par le convertisseur). Preuve (`o1-fix/`) : ancienne chaîne et générateur relancés, manifestes égaux à `manifest-1.sha1` hors `report.json` ; rapports des deux chaînes égaux après normalisation ; contre le rapport A de T0.2, une seule différence, `Counters.Data.BalanceRecords` 0 → 512. Tests : convertisseur 812/812, générateur hors disque 112/112. Rapports de référence corrigés gardés : `o1-fix/report-a.json`, `o1-fix/report-b.json`. | T4.1 |
| O2 | Licence d'EPPlus héritée par le générateur (P12). | T0.1 |
| O3 | Images ISO fabriquées à la main : un enregistrement de racine ou de fichier de LBA `0xFFFFFFFF` lève une `OverflowException` dans `PsxDiscImage` (`Iso9660/Iso9660FileSystem.cs:203`, `:281`, conversions vérifiées) au lieu d'une `Iso9660Exception`, et un `SYSTEM.CNF` de taille `0xFFFFFFF0` en lève une dans `alundra-project-generator/FrenchDisc.cs:228` (`new byte[entry.Size]`) ; le générateur s'arrête alors sur une exception non gérée au lieu du refus « Cannot read the disc image », contrairement au commentaire de `FrenchDisc.Read`. Aucune image n'est acceptée à tort. Trouvé par le vérificateur de T3.2 (images dans le dossier temporaire de la session) ; P3, DEFER : à corriger dans `PsxDiscImage` (l'exception de format attendue) si l'auteur le souhaite. | T3.2 |

## Hors périmètre

- Les modes d'analyse de l'extracteur, les pistes XA, les films (P10).
- Toute autre version du jeu que la France (D3).
- La suppression de l'ancienne chaîne (une décision ultérieure, ADR-0137).
- La correction des défauts existants du convertisseur (P9).
- Le push et la fusion.
