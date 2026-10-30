# ADR-0117: The hero's steps, dust and landing are the bodies of the binary, built by queued creators in `NativeEffects`

- **Status**: Accepted
- **Date**: 2026-10-30
- **Source**: this chantier: `docs/plan-e20-heros.md`, section 1.27c (E20.e2, revision 1.2), decisions D-E2-1 to D-E2-9, D-E20-89 (3), D-E20-91; ADR-0077 ("Consequences", queued creations), ADR-0116 (`DustEffectId`); results in `docs/plan-e20-annexe/e20-e2/` (T1 finding 1 for the Z)

## Context

- `CreatePlayerAnimationEffects(mode)` (`0x8002FB14`) of ALUN_CD.EXE (France) makes the dust and the sounds of the hero's run, charge, slide, dive, sand and landing, and the walk sounds. Until E20.e2 the three parts of `PlayerAnimationEffects` were stubs that only recorded their call.
- The other clouds of the DLL are queued on the effect stage (`EffectStage.Emit`), so that their random draws come at the application of the queue (ADR-0077). `NativeEffects.CreatedForTests` is read without an id filter by at least 14 benches.
- The binary reads the effect of the dust at `[[0x800E4334] + 0xA]` (exported as `DustEffectId` since ADR-0116; 7 on the 483 maps). `PlaySound` ignores an id <= 0; `SoundPlayer.PlaySfx` does not.
- Measured in T1: the DLL's `FloorHeight` is the binary's floor minus one on a bare ground and on a solid entity alike.

## Decision

- The three stubs become the binary's bodies (preparation `0x29`; walk, run, charge, slide, dive, sand; landing); each keeps its `Record(...)` for the dispatch tests.
- The five halfword tables (walk, landing and run sounds; ground and water dust) are constants of `Alundra/Hero/HeroStepTables.cs`, checked word by word against the executable.
- The creators (`CreateSprintPrepareDust`, `CreateRunDust`, `CreateSwimDashSplash`, `CreateSandDust`, `CreateLandingDust`) are members of `NativeEffects`, take what the binary reads at the site and carry their own cadence, mask and factor gates; the bodies only dispatch and call. They are queued with `EffectStage.Emit`, never created at once. A full reservoir creates nothing and draws nothing.
- The dust effect is read once per map through the default member `IScriptHost.DustEffectIndex` (7), set by `WorldProxy` from the property `DustEffectId`.
- A sound is asked for an id > 0 only; `SoundPlayer` is unchanged.
- The preparation's forces use the facing at the head of the tick (`PlayerManager.TickFacing`, passed by both callers), never `AnimationDirection`.
- The Z of an effect is `FloorHeight + 1` everywhere (corrects D-E2-7, which kept the entity-support value unchanged).
- The creators notify a dedicated seam (`NativeEffects.StepDustCreatedForTests`), not `CreatedForTests`.

## Consequences

- Recorded deviations: the aura (`CreateNow`) takes a lower slot than the queued cloud of the same tick (the binary's order is the reverse; only the sort id changes); frames of two ticks keep the approximations of D-E20-28; slope 3 has half the original small dust until the pass `0x80038E84` (theme 3).
- Out of scope and unchanged: that pass, the five other readers of the byte, the engine, the converter.
- Existing tests that compared sounds or generator keys moved by derivation from the oracle (27 cases in 7 methods, see the T2 results).
