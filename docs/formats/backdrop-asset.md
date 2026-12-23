# Asset d'auteur de décor (pilote)

`BackdropAsset` est un document JSON versionné côté Alundra, distinct du compagnon historique.
Il n'est pas chargé par le jeu. `Id` est un GUID stable fourni par l'appelant, `Version` vaut 1
et `Source` conserve la provenance. `Parameters` porte les paramètres communs historiques ;
sa liste `Layers` doit être vide. La liste `Layers` de l'asset est ordonnée : chaque entrée
contient un nom unique, `Enabled` et `Data`, une couche historique `Tiles` ou `Cellular`.

Les champs bruts (y compris `CountBase` et `Divisions`), les GUID, la LUT et les champs JSON
inconnus à chaque niveau sont conservés à la sérialisation. Les données de texture restent
des références catalogue ; la validation reçoit un prédicat de résolution du catalogue et
signale les références absentes, fenêtres et palettes hors limites et LUT invalides. La
validation précède l'adaptation ; elle ne remplace pas un import ou un réimport avec gestion
des conflits.

`BackdropAssetAdapter.Build` produit les définitions de scroll, cellules et teinte existantes
ainsi que la LUT et la configuration, sans activer de service. Les couches désactivées sont
omises. La traduction réutilise la même politique que `BackdropStage` ; aucun chemin runtime,
catalogue ou éditeur n'est branché sur ce format dans ce pilote.

Les témoins JSON de `Alundra.Tests/Fixtures/BackdropPilot` proviennent d'une copie privée de
l'export de référence : carte 48 pour le décor et carte 163 pour l'effet historique. Leurs
wrappers `.texture` figent les GUID ; ils ne constituent pas une recette visuelle.
