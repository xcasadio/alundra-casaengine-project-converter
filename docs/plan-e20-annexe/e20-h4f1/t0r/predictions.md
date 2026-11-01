# E20.h4f1 - T0r: the predictions written BEFORE any run

Written 2026-11-01 at the HEAD `58e6b6fc` (branch `chantier/theme2-attaques-objets`), before the suite, the probes or the list (d) were run again. Subject: D-E20-103, the recount of T0 (measured at `261b38e5`) after E20.h3e0 (ADR-0120: `ModdedPos` rewritten at the end of the move of every active entity, `EntityScriptProxy.TickPhysics`), E20.h3e0b (ADR-0121), E20.h3e1 and E20.h3e2.

## What changed in `Alundra/` since `261b38e5` (`git diff --stat 261b38e5 HEAD -- Alundra`, read before this file)

`BeansAi.cs` (-1), `BombAi.cs` (-2), `PickupAi.cs` (`IsPickupType`, the set of the types 31 to 118 but 72 as one predicate), `EntityScriptProxy.cs` (+11: `TickPhysics` writes `ModdedPosX/Y/Z = Pos + Mod` after `TickMotion` for an active entity), `WorldProxy.cs` (a comment), `ScriptedMotion.cs` (`KeyAnimationOf` also reads the target animation for an entity born by a script opcode (`JoinsBirthTick`) whose type is a pickup object), `TestSaves.cs` (+5: the preset `roche-m10`).

## Where `ModdedPosX/Y/Z` is READ in the production code (`rg ModdedPos Alundra`, comments excluded)

- `PillarAi.cs` (the pillar's push against the hero) and `PickupAi.cs` (the overlap of a dropped object with the hero): neither runs in the orb path (no pillar, no pickup object in the arena of the probes: every entity but the hero, the blocks and the targets is removed; the orbs are the type 19, not a pickup type).
- `EntityScriptProxy.cs` line ~2985: the clone copies the three words.
- `Physics/EntityCollision.cs`, `Physics/EntitySupport.cs`, `Combat/HitPass.cs`, `Hero/PlayerManager.cs`: the matches are doc comments only; the code computes `Pos + Mod` itself (HitPass: "both read now"), it does not read the stored field.
- The orb path of the throwaway ports (pilot, cancellation, C75) and of `TargetQuery.Find` / `TargetQuery.Key` / `DistanceKey`: they read `PosX`, `PosY`, `PosZ`, `ForceX/Y`, `Status`, `Flags`, the counters, `BlockedByEntity`, `HitAnimByte`, `BalanceRecord`, `Slot` - never `ModdedPos`.

## Prediction, probe by probe

The change can move ONLY a value that reads `ModdedPos*`; nothing in the path of the tome 45 reads it. So:

- P1 to P25 (all 25 probes): unchanged. In particular P3 and P20 (the push reads the hero's `PosX/Y` and `ForceX/Y` of the end of the previous tick, not `ModdedPos`), P9 (the touch: HitPass computes `Pos + Mod`), P10 (R-EL-9: `tcD` = `tc` on the three keys, same death ticks), P17 and P18 (`StoredCount`, `DistanceKey` read `Pos` and `Slot`), P19 (the order of the query: the key is the squared distance of `Pos`), P25 (`FinalForceX/Y`), P23 (the Z follows the hero's `PosZ`).
- The `ModdedPos` words are not a column of the keys, so no column can differ by the new write even where it changes the stored value (at the end of a tick the field now holds the position of that tick instead of the previous one: an entity that moves has a different field at the end of the tick, which no probe reads).
- The 66 clauses of `cmp_probe.py`: 65 PASS and the same one FAIL (the clause of P5 on the controller gravity, which the revision 4.2 rewrote; the rewritten clause must hold). The 59 files of `out_manifest.txt` identical to the filed manifest (the entity hash code dropped), and identical between the two runs.
- `survey.py`: the same first differing tick per key as `probes/survey.txt`.
- (d): the same nine tests as `t0/list_d.txt` and no other: the seven sums, `HeroItemUseTests.A4_` and `InstantItemsProductionTests.P7_ (item: 45)`. `ScriptedMotion.KeyAnimationOf` (pickup objects) and `PickupAi.IsPickupType` do not touch the registry sums nor the stub tests; `TestSaves.cs` gained a preset (`roche-m10`), which `TestSavesTests` compares by names (a recount at the HEAD of departure, not a stop; a change of that test would show up in the suite of (a), at zero failure before the wiring).
- (a): zero failure at the HEAD of departure (the h3e2 closing says 9 426 tests).

Anything different from these lines is explained by ADR-0120 or ADR-0121 or it is a stop (a key of the tranche, or a bound of R-EL-9, ceasing to hold, or a change I cannot explain).
