# Asset d'auteur d'effet (pilote)

`EffectAsset` est un document JSON versionné côté Alundra, non branché au jeu.
L'appelant fournit un GUID stable et une provenance. Un asset décrit une banque
locale ou globale : GUID de texture, tables ordonnées, clips nommés (clés
`[ticks, imageSet]`, fin `Loop` ou `Destroy`) et image sets ordonnés. Chaque
image set conserve son biais de profondeur et ses quads, leurs fenêtres,
quatre coins, `Semi` et `Abr`. Une durée de zéro signifie 256 ticks.

`FromDocument` retourne séparément la définition et les records d'instance :
les zones, flags, positions et indices de clip ne sont pas dupliqués dans
l'asset. La carte 163 produit une table partagée et quatre records. Les champs
inconnus du compagnon, des tables, animations, image sets, quads et records sont
conservés ; `SourceExtra` garde ceux du compagnon et des tables, et `Extra`
ceux des enveloppes de l'asset.
Les GUID, la provenance et les autres données sont conservés au chargement et
à la sauvegarde. Ce pilote ne réalise pas le réimport ni la résolution des
conflits.

La validation vérifie version, identifiant, références de texture, noms,
durées 0..255, fins, indices d'image set et géométrie des quads.
`EffectAssetAdapter.Build` valide également les indices de table et de clip
des records, en distinguant les banques locale et globale, puis construit une
copie indépendante des documents historiques pour `EffectBank` et le
réservoir existant. Le moteur conserve sa sémantique : un clip `Destroy`
reste visible au tick de fin et libère son slot au suivant ; un miroir à
l'origine d'atlas peut produire une fenêtre à -1.

Cette parité compare des données et commandes de rendu sans GPU ; elle ne
constitue pas une comparaison d'images ni une validation visuelle PS1.
