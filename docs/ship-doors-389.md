# Écoutilles de la carte 389

Le lot T2.2.3 porte exclusivement les records MapEvents `1–4` de la
carte `389`. Le [recensement](intro-roadmap.md#11-qui-pilote-la-cinématique--les-map-events-slot-b-sur-lentité-joueur)
et la [trace de la première passe](intro-trace-389.txt#L30-L41) établissent
l'ordre des records et des programmes. `TiledMapExporter.CreateMapEventLayer`
exporte l'index du record, que `WorldProxy.BuildMapEvents` conserve dans
`MapEvent.Id` : ce n'est ni l'index local masqué ni la position dans la liste
compactée. L'octet **d'origine et courant** doit correspondre au record.

| Record | Entrée locale et offset | Garde héros `(X,Y,Z)` | Destination `1×2` | Sources `(X,Y)`, fermé → mi-ouvert → ouvert |
| --- | --- | --- | --- | --- |
| 1 | `B:130` · 400 | `(18,38,8)` | `(18,37)` | `(0,20)` → `(0,23)` → `(0,26)` |
| 2 | `B:131` · 472 | `(15,28,7)` | `(15,27)` | `(0,29)` → `(0,32)` → `(0,35)` |
| 3 | `B:132` · 544 | `(21,28,7)` | `(21,27)` | `(0,39)` → `(0,42)` → `(0,45)` |
| 4 | `B:133` · 616 | `(16,42,5)` | `(16,41)` | `(0,48)` → `(0,51)` → `(0,54)` |

Les quatre corps du [désassemblage, offsets 400–686](intro-programs-389.txt)
partagent un comportement C# paramétré. Les quatre records ont aussi le
même rectangle de passe externe, `(0,0)–(51,59)`, distinct de la garde
interne d'une seule case à une hauteur précise. B:129 et B:135 restent
interprétés, [B:134](ship-progression-389.md) conserve sa progression
native, et C:133 (bloc 5) conserve son propre script de collision.

## Ordre d'une ouverture

- Premier passage éligible : effacer `0x80` de `GroundProperty` de la cellule
  basse, recopier le motif fermé et suspendre l'appel sur le premier `Break`.
- La garde exige la case exacte du **héros**, une valeur `IsOnGround` non
  nulle sur **l'entité logique**, et Haut (`0x1000`) maintenu sur le **pad du
  tick**, indépendamment du front de pression. Un refus ne fait que repasser
  par le `Break`. Au passage accepté `t`, régler l'animation de l'entité
  logique à `0`, verrouiller le contrôle et suspendre au second `Break`.
- `t+1` : demander le son `61`, puis copier le motif mi-ouvert. `t+10` :
  copier le motif ouvert, puis effacer `0x80` de la cellule basse. `t+26` :
  remettre ce bit, puis rendre le contrôle. Les attentes `8` et `15`
  arment d'abord leur compteur ; les nombres ci-dessus comptent les
  passages **éligibles**. Le masque de `Walkability` de ces écritures est `0` ;
  la copie, elle, utilise toutes les colonnes de cellule habituelles.
- Le record terminé reste inerte jusqu'au réarmement. Une passe bloquée
  par l'UI n'avance pas le compteur et ne réarme rien. Une sortie du
  rectangle externe réarme le record, y compris pendant une attente, sans
  annuler la dernière copie ni rendre le contrôle. Au retour, le premier
  passage ferme de nouveau l'écoutille. L'état reste attaché au record
  chargé, pas à un flag ni au format de sauvegarde.

## Preuves et recette restante

```powershell
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --filter FullyQualifiedName~ShipDoorTests
```

Des motifs synthétiques alimentent le vrai `CellStore` et les deux chemins
passent par `WorldProxy.RunMapEventsPass`. Les comparaisons par tick
vérifient les deux cellules, l'ordre des mutations et du son, le verrou
et sa restitution, les refus X/Y/Z/sol/pad, le blocage UI, le retour
pendant et après l'ouverture, l'exclusivité et les autres propriétaires.
Une sauvegarde JSON v1 capturée dans le parcours legacy est rechargée dans
les deux chemins : les flags reviennent et l'écoutille est réinitialisée.

La trace versionnée confirme l'initialisation et les gardes refusées,
pas une ouverture au joueur. Sur un projet local autorisé, il reste à
ouvrir les quatre écoutilles en jeu, vérifier le rendu, le son audible,
la collision et la restitution du contrôle, puis refaire le trajet
après retour sur la carte. Aucun export du jeu n'a été utilisé ici.
