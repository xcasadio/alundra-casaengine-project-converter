# Banc de qualification du décor Tiled

Ce banc Windows consomme un export CasaEngine **existant** et les TMJ/TSJ/PNG candidats correspondants. Il ne lit pas de disque PS1, ne génère pas d'assets depuis un disque et n'active aucune carte. Utiliser uniquement des exports et binaires locaux de confiance.

## Exécution

Prérequis : Python 3.11+, Pillow 12.3+, SDK .NET 9 avec référence Windows Desktop, session graphique permettant au lanceur d'ouvrir sa propre fenêtre. Utiliser des builds Release du même checkout pour le générateur, `CasaEngine.Launcher` et `Alundra`. Le moteur du lanceur et celui du gameplay doivent avoir la même empreinte.

```powershell
python -B .\tools\tiled-qualification\qualify.py --mode candidate `
  --source $export --candidates $candidats --scenarios $manifest --output $nouveauDossier `
  --generator $generatorReleaseDir --launcher $launcherReleaseDir --gameplay $gameplayReleaseDir `
  --sdk $dotnet9SdkDir --ref $net9RefDir --desktop-ref $windowsDesktop9RefDir
python -B -m unittest discover -s .\tools\tiled-qualification
```

`--sdk` désigne le dossier contenant `Roslyn\bincore\csc.dll`. `--ref` et `--desktop-ref` désignent les dossiers `ref\net9.0` dans les packs de référence. Le chemin de sortie doit être neuf et disjoint des entrées et du dépôt. Les jonctions et liens sont refusés dans les arbres copiés. Le banc écrit uniquement dans son dossier de preuve et dans des copies temporaires indépendantes ; aucune copie n'est réutilisée entre scénarios.

Le manifeste est un tableau JSON non vide, un scénario par ID. Chaque objet indique `id`, `layer` (`Render_N`), `cell` (`[x,y]` en base zéro), `old` et `new` (GID ; `0` est une case vide). `spawn` est facultatif : `[x,y,hauteur]` positionne **uniquement** le `PlayerStart` de la copie pour cadrer la tuile ; l'omettre pour une preuve de trajet natif. `ticks` vaut 120 par défaut. `input`, facultatif, est une liste de segments `{"ticks":N,"keys":[...]}` ; les noms sont ceux de `Microsoft.Xna.Framework.Input.Keys`, par exemple `["Up","Right"]`. Le reste du temps, aucun bouton n'est enfoncé. Le même script d'entrée passe par le routeur normal du jeu avant et après. La caméra n'est pas pilotée.

La capture neutralise les manettes physiques pour le gameplay et la navigation des vues MGUI, sans modifier le script clavier ni sa cadence. Les captures antérieures à cette isolation ont utilisé un banc différent ; ne pas leur attribuer rétroactivement une cause ni les considérer comme des rejeux effectués avec cette version.

La capture avance à pas fixe de 1/60 s, sans rattrapage de plusieurs mises à jour entre deux dessins. Une machine en retard allonge le rejeu au lieu d'empiler dans le même rendu les couches semi-transparentes soumises à chaque mise à jour. Pour exercer la régression contre la boucle MonoGame réelle, définir `TILED_CADENCE_LAUNCHER`, `TILED_CADENCE_SDK` et `TILED_CADENCE_REF` aux mêmes répertoires que `--launcher`, `--sdk` et `--ref`, puis lancer la commande `unittest` ci-dessus. Ce test ne charge pas de carte et ne présente pas de fenêtre.

Les mêmes variables activent aussi la régression sans fenêtre de l'isolation des manettes ; elle simule des états de manette dans le moteur et l'UI et vérifie que les touches du rejeu gardent leur passage par le routeur.

`candidate` compile dans le seul répertoire temporaire un exécutable distinct à partir des sources du générateur, sans son point d'entrée. Il ne consulte ni ne modifie la liste de production et n'appelle pas l'entrée CLI du générateur pour les essais. Les gardes d'import, notamment sol/mur, sont les mêmes. Après une promotion manuelle, relancer le même manifeste avec `--mode official` et une autre sortie neuve : ce mode appelle le vrai générateur Release, avec sa liste et ses gardes, sans compilation de l'exécutable candidat.

## Preuves et limite

`summary.json` donne le résultat par carte ; chaque sous-dossier contient le scénario, les diagnostics, `proof.json`, les captures du **backbuffer** et les traces par tick (scène, pose Q16.16 et caméra). Le banc vérifie les empreintes, le no-op à l'octet près, le refus de chaque type de placement présent sans écriture, le JSON entier du `.tileMap` et les prefabs liés. Le seul changement attendu est le GID déclaré. Les deux traces doivent être identiques et le diff RVB, non vide, doit rester dans la tuile projetée sur un backbuffer de 960 × 720. Ce résultat ne qualifie ni l'audio ni le parcours complet du jeu.

Un échec individuel est enregistré et le lot continue. Codes de sortie : `0` si toutes les preuves passent, `1` si une carte au moins échoue, `2` si les entrées ou le banc ne permettent pas le lancement. Conserver les manifestes d'exports réels et les preuves en local, hors dépôt.

## Catalogue reprenable

`catalog.py` réutilise le même banc et requiert les mêmes répertoires, plus `--baseline` : CSV du lot précédent, trié de 0 à 482, colonnes `map`, `class` et `cli_enabled`, avec les 33 validations initiales. En mode `candidate`, il choisit une retouche déterministe dans un plan graphique hors placements, puis estime un cadrage à partir d'un départ proche et praticable. Si aucun pixel ne change, il tente au plus une autre case à partir de la caméra mesurée. Pour la carte 41, il part du cadre déjà observé et évite le plan de l'essai antérieur. Seules les captures réelles font foi.

```powershell
$inputs = @('--source', $export, '--candidates', $candidats, '--baseline', $classement,
    '--generator', $generatorReleaseDir, '--launcher', $launcherReleaseDir,
    '--gameplay', $gameplayReleaseDir, '--sdk', $dotnet9SdkDir,
    '--ref', $net9RefDir, '--desktop-ref', $windowsDesktop9RefDir)
python -B .\tools\tiled-qualification\catalog.py @inputs --mode candidate --output $preuves --limit 25
# Relancer la même commande pour poursuivre.
python -B .\tools\tiled-qualification\catalog.py --mode audit --output $preuves --details
```

`--ids 2,41` restreint une exécution à un sous-ensemble ; `--limit` borne le nombre de nouveaux IDs et `--seconds` le temps avant de cesser d'en démarrer. Une seule copie et une seule capture tournent à la fois. La copie `robocopy` bornée à 60 secondes utilise quatre threads, sans liens ni partage de fichiers modifiables. Les commandes d'édition sont bornées à 30 secondes et chaque capture à 45 secondes.

La sortie est dédiée au lot. `run.json` fixe les entrées et les empreintes de l'outil et des binaires ; une modification des entrées identifiées exige une nouvelle sortie. Une tentative interrompue sans `checkpoint.json` reste sur disque et la reprise démarre une nouvelle tentative. Une preuve achevée, même en échec, est vérifiée (SHA-256 de ses artefacts) et n'est pas rejouée ; une incohérence arrête la reprise. L'audit distingue `passed`, `failed` (IDs et diagnostics) et `incomplete`. Pour le catalogue, le code `0` signifie que le lot ou l'audit a pu s'exécuter, pas que toutes les cartes ont réussi ; le code `2` signale un blocage d'entrée, de preuve durable ou d'infrastructure du banc.

Pour rejouer par la CLI officielle, utiliser `--mode official --scenarios <manifeste>` avec les variantes candidates réussies, un binaire Release et une autre sortie. Le banc ne modifie jamais la liste des cartes activées.
