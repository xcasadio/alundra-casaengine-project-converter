# Recensement et traduction des événements

`AlundraEventTranslator` est un outil hors jeu : il ne modifie ni le dispatch
runtime ni l'export source. Il ne valide pas la jouabilité d'une carte.

```powershell
dotnet run -c Release --project .\tools\AlundraEventTranslator -- --census C:\export 389
dotnet run -c Release --project .\tools\AlundraEventTranslator -- --census C:\export
dotnet run -c Release --project .\tools\AlundraEventTranslator -- C:\export\map.events.json F 140 .\Map389_F140.cs
```

Le recensement lit `Maps\world-index.json`, les `.tileMap` et leurs compagnons
`.events.json`, sans lire le disque du jeu. Sans ID, il traite toutes les cartes
indexées. Le JSON sur stdout conserve chaque record, slot et octet complet,
résout les entrées locales et signale les tables globales, compagnons, offsets
et références non résolus. Il distingue les sites dynamiques possibles et les
erreurs de parcours ; ce parcours statique ne prouve ni la naissance d'un
acteur ni la faisabilité d'un chemin. `Candidate` indique seulement que le
corps C/F satisfait le contrat du traducteur. Historiquement 483 cartes étaient
lisibles ; cela ne signifie pas qu'elles étaient jouables.

La traduction accepte uniquement les octets locaux non nuls 129 à 255 des slots
C/F. Elle valide tout le corps jusqu'au premier `FF`, les limites et cibles de
branches, les dépendances et le budget legacy ; un opcode non pris en charge,
une branche invalide ou une boucle pouvant tourner sans suspension provoque un
refus complet. Le sous-ensemble comprend `00`, `02`, `05`, `06`, `10`, `11`,
`30`, `31`, `35`, `36` et `FF` ; les instructions suspendables ne sont pas
admises en F. C produit une coroutine, F une méthode synchrone. La sortie ne
remplace pas le scheduler et doit être revue avant intégration.

La sortie est déterministe et publiée uniquement après validation, sans jamais
écraser un fichier existant. Les entrées sont ouvertes en lecture seule. La CLI
renvoie 0 en cas de succès, 1 pour un refus ou une erreur d'entrée/sortie, et 2
pour une invocation invalide. Un recensement réussi peut contenir des
diagnostics de références non résolues.
