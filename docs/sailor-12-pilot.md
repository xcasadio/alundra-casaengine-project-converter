# Sailor 12 migration pilot — map 389

The pilot starts at the release of the sailor's scripted walk, and separately at
the player's post-intro interaction. It does not replace or replay the full
intro. The coverage key is `(map ID, owner kind, record ID, slot, program ID)`.
The slot matters: record 12 uses ID `140` (`0x8C`, table index `12`) in three
different tables.

## Entry points and initial census

| Slot | Runtime trigger and owner | Map 389 references | Seen in the checked-in intro trace |
| --- | --- | --- | --- |
| A — Load | An entity enters `Loaded`; the pick moves it to `Normal` | 13 IDs: `133–145` (records `0–17` share some IDs) | 13 |
| B — Map | `WorldProxy.RunMapEventsPass`, map-event records in order with their own state and gates, executing against the player | 7 IDs: `129–135`, one per `MapEvents` record | 7 |
| C — Tick | A normal entity on a logic tick without a higher-priority touch or interaction | 12 IDs: `133–143`, `146` (`146` belongs to dynamically spawned record `18`) | 12 |
| D — Touch | An eligible normal entity with `TouchingEntity` set | No scripted record reference | 0 |
| E — Deactivate | An entity deactivates or remains deactivated, subject to the pick guards | No scripted record reference | 0 |
| F — Interact | The hero's interaction check signals an eligible target; the entity pick consumes the signal once | 7 IDs: `139–145`, on records `11–17` | 0 |

References are from the [disassembly](intro-programs-389.txt) and
[roadmap, appendices A/C](intro-roadmap.md#annexes). The trace count is by distinct
`(slot, program ID)` with an opcode line (`MapEvent (prog ...)` for B, `slot ... prog ...`
for entities): **39 referenced, 32 seen at least once**. This is a map-389
baseline, not a corpus count or a count of fully understood programs. The eight
legs of `C:140` and the choice route `F:140 → C:140` are the paths understood and
exercised by the synthetic pilot; dependency behavior is classified below. A
dispatch seen in the trace does not imply that all branches or systems worked.

The behavior groups are load initialization (A); intro orchestration (`B:129`),
doors (`B:130–133`), progression (`B:134`) and ambience (`B:135`); walkability
(`C:133`), gull flight/return (`C:134–137`), camera travel (`C:138`), sailors
(`C:139–143`, including the `C:143` hatch) and the spawned intro handoff
(`C:146`); and sailor conversations (F). These labels describe references,
not validation of the other paths.

At runtime, [WorldProxy](../Alundra/Maps/WorldProxy.cs) loads one event document
per world via [MapEventProgramLoader](../Alundra/Events/MapEventProgramLoader.cs).
[EntityRecordMapper](../Alundra/Entities/Spawning/EntityRecordMapper.cs) installs
the entity indices. [EntityScriptProxy](../Alundra/Entities/EntityScriptProxy.cs)
picks A/C/D/E/F and sends a nonzero masked index to
[EventProgramRunner](../Alundra/Events/EventProgramRunner.cs); a zero masked index
goes to sprite dispatch instead. This separate native path includes save-book
and inline deactivation handling and the
[slot/code/sprite-type registry](../Alundra/Ai/NativeSpriteRegistry.cs). The
roadmap lists native header codes of zero for the banks referenced in map 389.
The port below owns two scripted record entries, not sprite handlers. Keep
those entry types separate from each other and from inter-program flag or
spawn dependencies.

## Route 1 — scripted walk

1. `A:140 @252` sets the sailor's animation to 0. If persistent `860` is clear,
   it ends without repositioning; if set on load, `@259/267` positions and
   turns the sailor. The checked-in trace takes the clear path; the existing
   [load harness](../Alundra.Tests/Arcs/Map389LoadProgramsTests.cs) documents both.
2. `B:129 @365` sets temporary `0x83E8`, releasing sailor 11's `C:139 @1173`.
   Sailor 11 sets temporary `0x83E9` at `@1338`. With persistent `860` clear,
   `C:140 @1356` goes to `@1433` and waits for that flag. In the checked-in
   [intro trace](intro-trace-389.txt), sailor 11 writes it at frame **1201** and
   sailor 12 takes the camera (`@1436`, record `12`) in the same frame.
3. `C:140` requests animation `1` and walks the following legs. `0x1F` can end
   on distance or `ForceAdjusted`; `0x1E` waits for distance and can use the
   navigation grid when available. Both read displacement written by the
   movement/physics path; the opcodes do not move the character themselves.

   | PC | Opcode | Direction | Distance (px) |
   | --- | --- | --- | --- |
   | 1442 | `0x1F` | South | 16 |
   | 1449 | `0x1F` | West | 120 |
   | 1456 | `0x1F` | South | 16 |
   | 1463 | `0x1F` | West | 24 |
   | 1470 | `0x1F` | South | 96 |
   | 1477 | `0x1E` | East | 120 |
   | 1484 | `0x1F` | South | 48 |
   | 1491 | `0x1F` | West | 72 |

4. At `@1494` the sailor requests idle/south, at `@1498` activates record `18`,
   and at `@1500` loops to the interaction wait `@1365`. The trace records the
   activation at **1524**. Record 18's `C:146` takes the camera, moves/falls and
   waits on ground contact, then writes persistent `860` at `@1628`, restores
   the camera to the player and destroys itself. The trace writes `860` at
   **1703**; `B:129 @394` sees it on the next frame and `@397` gives player
   control back at **1704**. `C:140` does not write `860` or return intro control.

The fixture drives the real pick/run and event interpreter with injected
fixed-point positions: each leg suspends one fixed-point unit short and advances
at the threshold. It verifies the camera target, idle request, one activation request
for record `18`, and the return to the interaction wait. The trigger from
`C:139` is injected; real bank 146 settings, map cells, collision/navigation,
record 18's lifecycle, and exact frame timing are not replayed. The existing
[real-map walk harness](../Alundra.Tests/Arcs/Sailor12EndOfIntroTests.cs)
documents the shortened south step at the wall and the subsequent west
walk (position `(467.75, 842.0)` before the idle turn); those are not synthetic
position expectations.

## Route 2 — interaction, choice, save

1. From a fresh post-intro entity state, `860` is set and `C:140 @1356` goes
   straight to the wait at `@1365`. Ordinary play also requires hero control to
   have returned. [PlayerManager](../Alundra/Hero/PlayerManager.cs) signals
   `ActiveCollisionEntity` when the player can interact; the `F` pick consumes
   it. `F:140 @1656` only sets temporary `0x800C` and ends. `C:140` resumes on
   the next eligible tick, locks control, requests player animation 0 and
   faces the hero (`@1368–1372`). F uses scratch interpreter state instead of
   replacing C's suspended state.
2. `@1373` tests persistent **871** (`0x0367`, bytes `[103,3]`). With 871 clear,
   `@1390` opens local text index `1` (`M389_S001`, control mode 1), then
   `@1393` sets script-only close mask `4`. The question's numeric marker
   `999` sets temporary `0x83E7`; `@1395` waits for it before `@1398` opens the
   choice. The first/second labels resolve from ETC indices `0x43`/`0x44`,
   not from the map node. `0x44` waits for selection and sets `Result`;
   `0x51 @1399` requests close and does not change `Result`. The true branch
   is first/yes → `@1410`, local index `2`; the false branch is second/no →
   `@1403`, local index `3`.
3. Both branches wait for the reply box to close (`@1417`), clear `0x83E7`
   and `0x800C`, write persistent **863** (`0x035F`, bytes `[95,3]`) at
   `@1424`, and release control at `@1427` before looping to `@1365`. If
   **871** is already set, the other route opens local index `9`, clears
   `0x800C` and releases control without passing through `@1424`. The
   observed write to **863** does not satisfy the **871** guard. Do not infer
   an automatic repeat-visit branch or identify a producer for 871 from
   these sources. `B:134 @689` reads 863 alongside 861, 862 and 864; its later
   checks (`@699/709`) also require 865–869 before it writes 870 at `@719`.
4. `863` is bit 31 of persistent word 26. [GameState](../Alundra/Session/GameState.cs)
   routes `0x8000`-tagged flags to a separate bank, cleared at map entry.
   [SaveGame](../Alundra/SaveGames/SaveGame.cs) captures/restores the first
   64 persistent words. [SaveGameDirector](../Alundra/SaveGames/SaveGameDirector.cs)
   validates the loaded document and applies it on the arrival map before the
   first entity tick. Saving is a separate player action, not an effect of
   the choice script.

The checked-in intro trace ends before any F interaction or choice dispatch.
The [earlier dialogue harness](../Alundra.Tests/Dialogues/DialogueOpcodesProductionTests.cs)
needs the real map export, seeds both entry flags, and checks the first choice.
The main fixture seeds only `860`, injects the interaction signal before the
real F pick, and runs both choices with an actual headless dialogue director,
compiled synthetic Yarn/ETC nodes and the existing dialogue input harness.
For each response it asserts the selected reply, control lock until closure,
temporary flag cleanup, the real `863` write (not `871`), and restoration from
a JSON slot using the engine save service and a fresh `GameState`.

## Native ownership and differential evidence

`WorldProxy` enables [the native pilot](../Alundra/Events/EventProgramRunner.Sailor12.cs)
in the existing runner. Only map `389`, entity record `12`, and slot `C` or `F`
with exact program byte `140` use it. `RunPickedEvent` still owns the choice of
slot; A, B, D, E, the sprite path, other record owners, other maps and other
program bytes (including global `12`) keep their previous dispatch. The legacy
interpreter remains available to standalone runners and supplies the fixture's
oracle. No exported event or dialogue format changes.

C keeps named progress on the entity's own event state. F resets the hero's
forces and raises the interaction latch without changing C's progress. The
runner still snapshots and restores C's animation/direction when another slot
interrupts it. The native path uses the same fixed-point walk and detour
actions, dialogue waits, flag banks and activation path as the interpreter.
The handoff to sailor 11, record 18 and the map's B programs stays legacy.

The fixture compares both runners tick by tick: camera, movement requests,
activation with birth-tick participation, dialogue/choice/close state,
control and flags. It checks that `ForceAdjusted` can finish collision legs
on their first tick, but the east leg detours only on cell contact and ends
on distance. It covers both replies, the 871-on greeting, headless/no-ETC
fallbacks, JSON save/load, legacy state reset, and the higher priority of
touch/deactivate. The opcode trace stays empty for native C/F and remains
active for nonpilot entries, including the same byte on another owner or slot.

The tests do not replay actual ship movement/collision or controller input,
record 18's lifecycle, [B:134's completed gate](ship-progression-389.md), rendering, authored text,
save-book UI, save validation/warp, or post-load interaction on the map. They
do not establish a producer for 871 or validate the original frame timings.

## Reproduce and close the remaining gap

With the pinned CasaEngine submodule initialized, run from the repository root:

```powershell
dotnet test .\Alundra.Tests\Alundra.Tests.csproj --filter FullyQualifiedName~Sailor12PilotTests
```

The [fixture](../Alundra.Tests/Arcs/Sailor12PilotTests.cs) uses no disc image,
original asset, generated map project, or GPU. For manual acceptance, use an
authorized local project: let the intro finish without bypassing input locks,
inspect the end of the sailor's walk and the camera handoff, interact and
select each response from an equivalent pre-interaction state, then save,
reload and check 863 and the conversation's behavior. The worker checkout
has no generated `alundra-project/Maps` export, so this manual recipe remains
unverified.
