# Revue critique de la découverte « e2-dust » (E20.e2, les pas et la poussière du héros)

Lecture seule. Rien n'a été écrit dans le dépôt ni dans le sous-module, rien n'a été commité, aucune construction ni aucun test dotnet n'a été lancé. `git status` est identique avant et après mon travail. Étiquettes : [FAIT] lu au binaire, aux données ou au code ; [MESURÉ] rejoué dans l'émulateur du dépôt ; [INFÉRENCE] déduit.

## 0. Verdict global

Tous les faits porteurs de décision tiennent. J'ai trouvé 3 corrections de détail, 1 citation d'ADR à redresser et 10 ajouts. Le plus important : une couture de test partagée que le rapport ne mentionne pas (`NativeEffects.CreatedForTests`), et un écart entre la promesse de D-E20-88 (« poussière de marche ») et ce que l'original fait réellement.

## 1. Ce que j'ai refait moi-même

- **Désassemblage.** J'ai redésassemblé `0x8002FB14-0x80030680` avec ma copie de `bx.py`. La sortie est identique à leur `dis_full.txt`. J'ai relu les 733 lignes et revérifié chaque site de création, chaque son, chaque formule de force et chaque tirage.
- **Tables.** J'ai redécodé les 3 tables de saut et les 8 + 8 + 32 + 32 demi-mots.
- **Appelants.** J'ai balayé tout le texte `0x80010000-0x800F0000` à la recherche de `jal` ou `j` vers `0x8002FB14`.
- **Création d'effet.** J'ai désassemblé `CreateEffect` (`0x8003BDD8`), `GetFreeEffect` (`0x8003B9C4`) et `PlaySound` (`0x800490FC`).
- **Passe d'entités.** J'ai redésassemblé `0x80038E84-0x80039150` et décodé sa table de saut `0x800238DC`.
- **Sondes.** J'ai rejoué `dust_probe.py` depuis ma copie : les 22 scénarios sortent byte-identiques à `out_probe_all.txt`. J'ai ajouté un scénario filtré (la corniche, tous les ticks 86 à 104).
- **Données.** Histogramme de `Info.C` sur les 483 `map_*.json`, `.tileMap` exporté, `effects-global.json`, `sfx-manifest.json`, `sprite-records.json`, trames de l'oracle E20.d et E20.f2.
- **DLL et moteur.** Lecture au HEAD de `PlayerAnimationEffects`, `PlayerManager`, `NativeEffects`, `EffectStage`, `EffectReservoir`, `EffectQuadBuilder`, `TileEffect`, `EntityScriptProxy`, `SoundPlayer`, `EntityDepthKey`, des tests concernés, des ADR 0057, 0077, 0079 et 0083, et du moteur (`EffectQuadService`, `EffectQuadComponent`).

## 2. Verdict par fait porteur

| Fait | Verdict | Preuve et précisions |
|---|---|---|
| F1 : appelants et modes | **CONFIRMÉ** | Deux appels seulement, `0x80031BDC` (`a0 = 1` posé dans le delay slot de `0x80031BD8`) et `0x80031C3C` (`a0 = 0`, inchangé depuis `0x80031BD8`). Le mode ne sert qu'en `0x8003020C` (`beqz s5`) et `0x800303D8` (`bnez s5`). DLL : `PlayerManager.cs:350` et `:377`. |
| F2 : aiguillages | **CONFIRMÉ** | 15 états de coupe, 8 états de pas, 20 états d'atterrissage, identiques aux listes de `PlayerAnimationEffects.cs:195, 198, 201-202`. |
| F3 : six sites, gardes, formules | **CONFIRMÉ** avec précisions (§3) | Sites `0x8002FC4C`, `0x8002FF30`, `0x8003001C`, `0x800300C8`, `0x800302A4`, `0x80030308`. Sons aux sites `0x8002FB9C`, `0x8002FE58`, `0x8002FEA4`, `0x80030260`. Offsets d'effet : forces en `+0x54/+0x58/+0x5C`, position en `+0x3C/+0x40/+0x44`. |
| F4 : tables et générateur | **CONFIRMÉ** | Mots `0x80098708` (générateur) et `0x80098F30` (verrou) relus. Ordre des tirages relu dans le désassemblage. |
| F5 : `CreateEffect`, 128 slots | **CONFIRMÉ** | `GetFreeEffect` parcourt 128 slots de `0x80` octets depuis `0x80138608` sur `[slot+0x68] == 0`. DLL : `EffectReservoir.SlotCount = 128`. Retour 0 sans tirage si plein. |
| F6 : octet de carte `+0xA` = `C` = 7 | **CONFIRMÉ** | Structure : `MapId` (0), `Gravity` (4), `ZViscosity` (6), `SlideEffectId` (8), octet 9 (`TileCutEffectId`), `C` (`0xA`), `D` (`0xB`, `BalanceTables.cs:27`). J'ai recompté : `C = 7` sur 483 cartes sur 483. Le `.tileMap` exporté porte `"C": "7"` (vérifié sur « A big mess (unused)-428 »). La DLL n'a aucun lecteur de `C`. |
| F7 : `PlaySound(≤ 0)` ne fait rien | **CONFIRMÉ** | `0x80049134 blez s3`. DLL : `SoundPlayer.PlaySfx` (`:119-141`) n'a pas de garde, et `TryRegisterForThisFrame(0)` inscrit l'id 0 (`:415-431`). |
| F8 : sons et effets existent | **CONFIRMÉ** | Sons 11, 12, 16 à 21 : `vab_id = -1` (VAB global, toujours jouables), sans `skip_reason`. Effet 6 : 7 images × 4 ticks = 28. Effet 7 : 9 images × 3 ticks = 27. Les deux finissent par `Destroy`. Attention : dans `Frames`, le premier nombre est la durée, et `Idsv` est un biais de tri, pas une durée. |
| F9 : recensement des pentes | **CONFIRMÉ** (cases) | Recalcul de la pente 1 : 5 981 + 2 018 + 119 + 28 = 8 146 cases. Réserve : le recensement est par case, alors que la pente du héros est le minimum des quatre coins, non nul seulement si les quatre coins « portent » (`UpdateGroundSlope`). Ces chiffres sont des bornes hautes de ce que le héros rencontre. |
| F10 : mesures de l'émulateur | **CONFIRMÉ** sauf un détail | Rejeu byte-identique. Détail corrigé en §3 (la corniche). |
| F11 : passe `0x80038E84` hors périmètre | **CONFIRMÉ** | Table `0x800238DC` : pentes 1 et 2 vont en `0x80039004`, pente 3 en `0x8003906C`, pente 4 en `0x80039010`, les autres en `0x800390C8`. L'oracle E20.d neutralise bien cette passe (`machine.py:188`, `pass_38E84_effects_stub`). Précisions en §4 (ajout 9). |
| F12 : `ArrowLifeTests.cs:510` | **CONFIRMÉ** | Deuxième preuve indépendante : `docs/plan-e20-annexe/e20-f2/oracle/f-weapons/out/F-sound-callers.txt` donne au tick 22 le son 11 d'adresse de retour `0x80030268` et trois effets 7 d'adresse de retour `0x80030310`. Ces adresses sont celles de l'atterrissage. |
| §3 : capacités de la DLL | **CONFIRMÉ** | `Emit`, `CreateNow`, `CreatedForTests`, `CreateBallPuff` (loi `0x30001/0x20001` identique à l'atterrissage), `ResolveCutEffectIndex` : tout existe comme décrit. `AnimationTables.cs` est dans `Alundra/Entities/`, pas `Alundra/Hero/`. |
| §3 : moteur | **CONFIRMÉ** | `EffectQuadService.SetFrame` n'a pas de plafond. `EffectQuadComponent` ne trie pas : l'ordre vient de `RenderSortKey2D`. |
| ADR suivant | **CONFIRMÉ** | `0106` est le dernier, donc 0107 est libre. Le plan ne réserve aucun numéro ≥ 0107. Risque de collision avec la tranche en cours (`EarthTome1Ai`). |

## 3. Corrections

1. **F10, la corniche.** Le rapport dit « aucun nuage pendant les 3 ticks en l'air ». Le vol dure en réalité 11 ticks : état `0x2D` au tick 90, `0x2C` du tick 91 au tick 100, atterrissage au tick 101. La conclusion (aucun nuage en l'air, nuages de course à `Z = 0x200001`, atterrissage à `Z = 1`) tient. Mes tableaux sont dans `drop_all.py`.
2. **F3, la garde `FX|FY ≠ 0`.** Elle est commune à tout le second aiguillage (`0x8002FDCC-0x8002FDE8`) : états `0x01`, `0x07`, `0x03`, `0x04`, `0x2A`, `0x28`, `0x23`, `0x24`. Le tableau du rapport ne la montre que pour certaines lignes. Le code de la DLL l'a déjà (`PlayerAnimationEffects.cs:71`), donc aucun risque de port.
3. **F3, le sable.** `X` (`+0x3C`) et `Y` (`+0x40`) sont des décalages de position du nouveau slot ; seul `Z` (`+0x5C`) est une force. La colonne « Forces » induit en erreur. De plus, le test de zéro sur l'octet de carte est absent au site du sable (`0x800300B4`) mais présent aux trois autres sites.
4. **Citation d'ADR (§3 « Risques » n° 2 du rapport).** Le rapport écrit « En file (ADR-0077/0083), le héros tire à l'application ». ADR-0083 dit le contraire pour la coupe d'herbe : elle garde ses tirages dans l'ordre du binaire, parce que son effet en file ne tire aucun nombre. Les bonnes références sont ADR-0077 (paragraphe Consequences : « the port no longer matches the original draw for draw ») et le code de `CreateChargeSpark` et `CreateBallPuff`.

   Il faut aussi trancher D-E20-28 / ADR-0057 / ADR-0077 : « créer tout de suite » est limité aux « effets propres du héros », terme ambigu. Le futur ADR doit dire que le nuage n'a pas de poignée et passe donc en file, comme `CreateSprintBounce` et `CreateChargeSpark`.

## 4. Manques et ajouts

1. **Couture `NativeEffects.CreatedForTests` partagée (manque important du §7).**
   - [FAIT] C'est une couture statique par thread, lue par au moins 14 bancs. Plusieurs ne filtrent pas par id :
     - `HeroChargeTests.cs:163` ;
     - `HeroChargeArenaTests.cs:94` et `:168` ;
     - `RandomPerTickTests.Advance.cs:205`, qui exige `Count == 19` ;
     - `WaveSwordLifeTests.cs:79`, qui compte toutes les créations ;
     - `BombRun.cs:132`, `BallRun.cs:236`, `ChargedArrowRun.cs:175` et `BallFlamesTests.cs:71`, qui gardent tout effet global (`!TargetMapTable`).
   - [FAIT] `RunMontage.cs:112` filtre ensuite sur `Id == 9`, donc il est sûr.
   - [INFÉRENCE] Si les créateurs de poussière notifient cette couture, tout banc qui court ou atterrit avec le héros (arcs de flèche en l'air, vague, bombe, balles) reçoit des 6 et des 7 en trop.
   - Recommandation : une couture dédiée pour les créateurs de pas, ou un audit explicite des consommateurs ci-dessus. C'est une décision d'ingénierie du plan.

2. **Garde d'export pour `C`.** Le repli « 7 si absent » masquerait un nom d'export faux. Le dépôt a déjà le modèle `TileCutEffectIdExportGuardTests` (cartes 10, 14, 16). À prévoir en T1.

3. **Précédent ADR-0079.** Pour l'octet 9, l'auteur a fait renommer `BalanceLevel` en `TileCutEffectId` à la source (analyseur, ré-extraction, miroir, export complet). Pour `C`, le choix « lire `C` tel quel » est le moins cher, mais le plan doit le dire expressément ou le demander. Le rapport le classe en « décision d'ingénierie » ; c'est l'auteur qui avait tranché le cas voisin.

4. **Cinq autres lecteurs de `[map+0xA]`.** Le lecteur de `C` doit donc être générique (un membre par défaut sur `IScriptHost`, comme `TileCutEffectIndex`) et non propre au héros :
   - la passe `0x80038E84` en `0x800390A0` ;
   - quatre gestionnaires natifs non portés, fonctions `0x80066250` (site `0x800663B8`), `0x8006790C` (`0x80067BC4`), `0x80069F44` (`0x8006A1B0`), `0x8006B234` (`0x8006B4B0`), chacun un nuage tous les 8 ticks via le compteur `+0x28C`.

5. **Écart avec D-E20-88 (2).** La décision et la ligne d'enveloppe E20.e2 parlent de « poussière de marche ».
   - [FAIT] La fonction n'en a aucune : les états `0x01` et `0x07` ne jouent qu'un son, et seulement sur les pentes 1, 2 et 3.
   - [FAIT] La seule poussière de marche de l'original est la petite poussière de la pente 3 (sable, désert), dans la passe `0x80038E84` : tous les 8 ticks, force non nulle, aucun tirage, aucune force.
   - À demander à l'auteur (voir §6) : la tranche ne livre pas de poussière de marche, sauf si on y ajoute cette passe, qui touche toutes les entités (ombres, anneaux d'eau) et relève du thème 3.

6. **Cas non mesurés par la découverte (à couvrir en T0).**
   - **Préparation `0x29`.** Seul le regard 3 (est) est mesuré, avec `b0 = 1` et `2` (le scénario s'arrête à 70 ticks). Les rangs `b0 = 3` et `4` (masques 3, `t2` = 512 et 640) et les regards 0 à 2 sont déduits du désassemblage, jamais mesurés. La table d'eau (pentes 1, 2 et 4) en préparation n'est pas mesurée non plus.
   - **Sable.** `out_sand.txt` ne couvre que le tick 1 (compteur à 0) : les cadences `FC & 7` et `FC & 3` sont lues, pas mesurées dans le temps.
   - **Autres cas.**
     - L'atterrissage depuis les états autres que `0x2C` et `0x2D`.
     - Le mode 1 (verrouillé) pour les pas et la poussière.
     - Le réservoir plein pour la poussière.
     - Les pentes 5, 6 et 7 à l'atterrissage.
     - La course et le plongeon verticaux (le chemin `FY`).

7. **Portée de la préparation.** [MESURÉ] La course démarre dès que `b0 ≥ 1` et que la direction est cardinale (tick 26). La poussière de préparation n'apparaît donc que si le joueur tient une diagonale plus de 25 ticks. Seul le son 12 de préparation est visible en jeu normal. On peut sortir la poussière de préparation (`0x29`) de T2a sans toucher à ce que l'auteur a vu.

8. **Tri nuage/héros (risque 4), éléments chiffrés.**
   - [FAIT] Les images de course du héros (enregistrement `192c2eeb-…`, animation 3, direction 3) ont un biais de tri `Idsv` de 4, 0, 0, 0, 0, 4. L'effet 7 porte 8, 8, 7, 6, 7, 8, 8, 8, 8.
   - [FAIT] Le seau d'élévation est `((Y + Idsv + Z) >> 4) * 16 + 6` (`WallPlacementOverlay.ComputeEntityElevation`, issu du `DepthEntity` du binaire), et la DLL ne connaît que l'`Idsv` de l'image 0 pour les entités (« second deviation » de `ComputeEntityElevation`).
   - [INFÉRENCE] Le nuage tombe dans le même seau que le héros environ trois rangées sur quatre, puis le seau d'au-dessus (devant) sinon. Le rendu variera avec la rangée de pixels, comme dans l'original. À valider en jeu, sans correctif a priori.

9. **Précisions sur la passe `0x80038E84` (thème 3, utile pour la recette).**
   - Elle s'applique à toutes les entités de statut 2 ou 3, héros en tête.
   - La logique de pente n'a lieu que si le type d'ombre (`+0x6E & 7`) est non nul, que `+0xB4 & 0x10` est nul et que `+0x28` est nul. Un clignotement de dégâts (`+0x1CC & 3 == 3`) retire le slot d'ombre pour ce tick.
   - L'effet 6 d'entrée ou de sortie d'eau compare `+0x18C` à `+0x190`. Le plan note déjà que `Slope_190` n'est pas tenu par la DLL (`docs/plan-e20-heros.md:3501`).

10. **Ordre des slots.**
    - Le binaire crée d'abord le nuage (`0x80031C3C`), puis l'aura ou l'étincelle de charge (`UpdatePlayerWeaponEffect`, `0x80031D68`).
    - La DLL crée l'aura tout de suite (`CreateNow`) et met le nuage en file : l'aura prend un slot plus bas que le nuage du même tick, soit l'inverse du binaire.
    - Seul l'indice de slot (identifiant de tri stable) change. `HeroChargeTests` enregistre `slot.Index`.

11. **Rang de la tranche dans l'arbre partagé.** D-E20-88 ordonne h4c1, le correctif de l'ordre de dessin de l'objet porté, h4c2, h4d1, h4d2, h4e1, h1, h2 puis i2b (`plan-e20-heros.md:3849-3851`). E20.e2 n'y figure pas. Elle partage `IScriptHost.cs`, `WorldProxy.cs` et `PlayerManager.cs` avec ces tranches, qui s'exécutent une à la fois.

12. **Tests de dispatch sur héros nu.** Les tests `FlailBounceTests.cs:411-512` appellent `Create` sur un héros sans hôte. Les corps réels doivent donc être sûrs sans hôte, sans scène et sans lecteur de son, ce que le rapport note. Il faut ajouter que le facing (`TickFacing`) est déjà calculé en tête de `MovePlayer` (`PlayerManager.cs:301`) : le passer en paramètre à `Create` évite un second calcul.

13. **Tests qui bougent.**
    - La liste « certains » du §7 est confirmée. Les exclusions `IsStubbedSound` (11, 12) et `StubbedSounds` (21, 6) ne cassent rien : elles retirent le son des deux côtés. Elles deviennent périmées, et les lever est un gain de couverture.
    - [MESURÉ] Le son 6 de `StubbedSounds` n'apparaît dans aucune des 382 trames de nage : seul le 21 apparaît (125 événements), 21 après un état aérien d'atterrissage ou 21 d'un état de nage `0x1D` ou `0x0F`.
    - Les seuls tests qui cassent à coup sûr sont ceux qui comparent une liste de sons ou d'effets sans filtre : `UJSND` (`HeroJumpTests.cs:268`, `[10]` devient `[10, 11]`) et les tests déjà listés.
    - `docs/hero-trace-389-*` ne bougent pas : leurs colonnes (position, animation, sol, pente) ne portent ni son, ni effet, ni générateur.

## 5. Découpage, oracles, risques : compléments

- **Découpage.** Le découpage T0, T1, T2a/b/c, T3 tient. Ajustements proposés :
  - garder l'ordre course, atterrissage, nage et sable ;
  - sortir de T2a la poussière de préparation (point 7) ;
  - mettre `C` (lecteur générique plus garde d'export) et les tables de sons dans T2a.
- **Oracle T0.** Il faut étendre les scénarios (point 6) et garder le pool de slots. Les traces E20.d (`out/g1..g10`, `out-swim/w1..w10`) portent bien les positions des `fx6` et `fx7` mais ni forces ni générateur. Comptes vérifiés : g1 = 26 traces, g2 = 2, g3 = 52, g4 = 48, g5 = 13, g6 = 7, g8 = 5, g9 = 9, g10 = 63.
- **Risque 3 du rapport (décalage d'un tick au sol).** Il tient : `FloorHeight` de la DLL vaut le terrain, alors que le binaire vaut terrain + 1 (la trame `floor` de l'oracle donne 1 pour `terrain = 0`). Le `+1` du rapport est donc juste sur sol nu. Sur un support d'entité, la DLL porte déjà la valeur du binaire (`candidateTop + 1`) : ajouter 1 compterait deux fois. À épingler par un test.
- **Risque 2 (ordre des tirages).** La queue applique les opérations après tous les scripts d'entités de la trame. Les 6 tirages d'un atterrissage passent donc après les tirages directs des autres entités du même tick. C'est le cas d'ADR-0077 (« Consequences »), à acter dans l'ADR neuf.

## 6. Questions à l'auteur (compléments, défaut « comme l'original »)

1. **Poussière de marche.** Dans l'original, marcher sur sol ordinaire ne lève aucune poussière et ne fait aucun bruit. Marcher dans le sable du désert lève une petite poussière toute les 8 ticks, plus un bruit tous les 16 ticks. La décision du 27 octobre parle de « poussière de marche ». Veux-tu :
   - (A, défaut) seulement les sons de pas de marche avec cette tranche, la petite poussière du sable venant avec les ombres du thème 3 ;
   - (B) la petite poussière du sable dès maintenant ?
2. **Où voir chaque cas en jeu.**
   - Course sur sol plat : carte 14, `herbe-m14`.
   - Pente 1 : Magyscar Entrance (144), Coast house (Nava) (420).
   - Pente 2 : Overworld 3,3 (16), Lars' Crypt (24), Coal Mine (62).
   - Pente 3 (désert) : Overworld 4,2 (19), Desert (450), Overworld 4,1 (18), Ancient Shrine (26).
3. **Nom de l'octet de carte.** Lire `C` tel quel (pas de ré-extraction) ou le renommer à la source comme pour `TileCutEffectId` (ré-extraction et export complet) ? Défaut : le lire tel quel, et le documenter.

## 7. Non vérifiable ici

- L'ordre de tri visuel nuage/héros (point 8) : il faut le jeu.
- La liste exacte des tests qui bougent au-delà de §4.13 : il faut un compteur de tirages et une passe complète de la suite avant et après T2b.
- Le comportement en trames de 2 ticks.

## 8. Chemins de mes scripts et sorties

Dossier : `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/e2-dust-critic/`

- `bx.py` : copie de l'aide de désassemblage.
- `dis_full_mine.txt` : désassemblage complet de la fonction.
- `callers.py` : appelants de `0x8002FB14`.
- `mytables.py` : tables et sauts décodés.
- `t38e84.py` : table de saut de la passe `0x80038E84`.
- `drop_all.py` : tous les ticks 86 à 104 de la corniche.
- `census_names.py` : cartes par pente, avec leurs noms.
- `who_reads_c.py`, `fstart.py` : lecteurs de `[map+0xA]`.
- `dust_probe.py`, `sand_probe.py`, `oracle/` : copies du harnais.
- `out_probe_all.txt` et `run_all_critic.log` : rejeu byte-identique des 22 scénarios.