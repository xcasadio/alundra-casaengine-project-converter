# Retouches de prefab (`Authoring/prefab-overrides.json`)

Source d'auteur versionnable, facultative, à la racine du projet CasaEngine exporté.
Conserver ce fichier dans le dépôt et le placer au même chemin dans la cible avant
un nouvel export. Ne pas versionner une retouche uniquement dans le
[compagnon généré](sprite-records.md). Pour reprendre une ancienne retouche directe
du compagnon, relever les valeurs modifiées puis les saisir de nouveau depuis un
export intact, afin d'attester les valeurs PSX et non les valeurs déjà retouchées.

```json
{
  "Version": 1,
  "Overrides": [
    {
      "PrefabId": "c54fd151-9651-539d-af84-a22024a10e44",
      "Anim": 2,
      "Box": {
        "Original": { "X": -12, "Y": -8, "Z": 0, "Width": 24, "Height": 16, "Depth": 16 },
        "Value": { "X": -13, "Y": -8, "Z": 0, "Width": 25, "Height": 16, "Depth": 16 }
      },
      "Sfx": { "Original": 51, "Value": 52, "Acceleration": 64 }
    }
  ]
}
```

- Chaque paire (`PrefabId`, `Anim`) est unique : GUID du prefab et indice `Anim` entier,
  positif ou nul, dans `AnimSets`. Renseigner `Box`, `Sfx` ou les deux. Les membres
  inconnus ou dupliqués sont refusés.
- `Box` décrit le coin minimal et les dimensions de **la boîte logique du prefab**.
  Elle s'applique à toutes ses animations et ne peut donc figurer que dans une entrée
  par prefab. Modifier la boîte depuis une autre animation met à jour l'entrée existante.
  Les dimensions doivent être positives et compatibles avec les bornes du format fixe 16.16.
  Ni la fixture, ni la capsule, ni les volumes des clips ne sont modifiés.
- `Sfx` ne s'applique qu'à l'animation désignée. `Original` et `Value` sont les octets
  bruts (0–255). `Acceleration` est l'octet original, jamais modifié ; son bit `0x20`
  ajoute 256 à la valeur de `Sfx` en jeu. Les cartes fournies à l'inspecteur servent à
  valider les liaisons audio, pas à restreindre la portée du réglage.

## Export et conflits

En phase 3, le générateur direct et le convertisseur historique appliquent ce fichier
aux fiches **fraîchement lues** depuis la source PSX, sans se servir de l'ancien compagnon.
Ils vérifient l'existence du GUID et de l'animation, puis confrontent les valeurs
originales de chaque champ retouché à la source. Une différence, même quand la nouvelle
valeur PSX coïncide avec la retouche, interrompt la génération avec le GUID, l'animation
et le motif sur stderr et dans `report.json`. Un conflit ne remplace ni le fichier d'auteur
ni le compagnon ; les autres fichiers déjà écrits pendant la génération ne sont pas restaurés.

Pour résoudre un conflit, inspecter un export neuf sans overrides : supprimer la
retouche devenue inutile, ou l'attester à nouveau après comparaison explicite avec
les nouvelles valeurs PSX. L'outil ne réécrit jamais de lui-même les valeurs attestées.
Sans fichier, avec `Overrides: []` ou avec des valeurs identiques aux originales,
le compagnon conserve les octets qu'aurait écrits le writer sans override.

L'inspecteur enregistre par défaut uniquement le fichier d'auteur. Avec
`--apply-companion`, il met également à jour le compagnon si ce dernier porte les valeurs
originales ou les valeurs précédemment enregistrées. Si le compagnon remonte à une version
plus ancienne du fichier d'auteur, régénérer pour le remettre à jour. Les écritures sont
atomiques fichier par fichier, mais la sauvegarde de la source et la mise à jour facultative
du compagnon ne forment pas une transaction. Remettre une valeur à son original la
matérialise encore explicitement jusqu'à suppression de l'entrée correspondante.
