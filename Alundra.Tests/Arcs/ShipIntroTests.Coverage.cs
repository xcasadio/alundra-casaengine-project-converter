#nullable enable
using System.Collections.Generic;
using System.Linq;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Session;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed partial class ShipIntroTests
{
    public static IEnumerable<object[]> KnownMap389References()
    {
        // Inventory by layer and record in docs/intro-roadmap.md, appendix C.
        (int Load, int Tick, int Interact)[] entities =
        [
            (133, 0, 0), (133, 0, 0), (133, 0, 0), (133, 0, 0), (133, 0, 0), (133, 133, 0),
            (134, 134, 0), (135, 135, 0), (136, 136, 0), (137, 137, 0), (138, 138, 0),
            (139, 139, 139), (140, 140, 140), (141, 141, 141), (142, 142, 142), (143, 143, 143),
            (144, 0, 144), (145, 0, 145), (0, 146, 0),
        ];
        for (var record = 0; record < entities.Length; record++)
        {
            var (load, tick, interact) = entities[record];
            if (load != 0) yield return [A, record, load];
            if (tick != 0) yield return [C, record, tick];
            if (interact != 0) yield return [F, record, interact];
        }

        for (var record = 0; record < 7; record++)
        {
            yield return [B, record, 129 + record];
        }
    }

    [Theory]
    [MemberData(nameof(KnownMap389References))]
    public void KnownMap389ReferenceDispatchesWithoutInterpretingBytecode(int slot, int record, int program)
    {
        // A sentinel makes even an accidental legacy fallback that finds no real body observable.
        const int sentinel = 1;
        var table = Enumerable.Repeat(sentinel, 19).ToArray();
        var document = new EventProgramDocument
        {
            MapIndex = Map,
            Codes = [0xFF, 0x00, 0xFF],
            EventCodesATable = table,
            EventCodesBTable = table,
            EventCodesCTable = table,
            EventCodesFTable = table,
        };

        var legacy = Run(new EventProgramRunner(document, new GameState()));
        Assert.Equal((slot, sentinel), Assert.Single(legacy));

        // Same opt-ins as WorldProxy.InitializeWithWorld, without the asset/engine bootstrap.
        var native = Run(new EventProgramRunner(document, new GameState())
        {
            Sailor12Enabled = true,
            ShipProgressionEnabled = true,
            ShipSailorsEnabled = true,
            ShipDoorsEnabled = true,
            ShipIntroEnabled = true,
            ShipAmbienceEnabled = true,
            ShipCabinArrivalEnabled = true,
            ShipCameraEnabled = true,
            ShipBlocksEnabled = true,
            ShipSailorRoutinesEnabled = true,
            ShipGullsEnabled = true,
            ShipCrewRelaysEnabled = true,
        });
        Assert.Empty(native);

        List<(int Slot, int Pc)> Run(EventProgramRunner runner)
        {
            var trace = new List<(int Slot, int Pc)>();
            runner.TraceSink = step => trace.Add((step.ProgramSlot, step.CodeIndex));
            var owner = new EntityScriptProxy { IsPlayer = slot == B, EntityRefId = slot == B ? 0 : record };
            if (slot == B)
            {
                var mapEvent = new MapEvent
                {
                    Id = record, ProgramBMap = program, OriginalProgramBMap = program, X2 = 51, Y2 = 59, Entity = owner,
                };
                WorldProxy.RunMapEventsPass(owner, [mapEvent], runner, 0);
            }
            else
            {
                owner.ProgramIndexes[slot] = program;
                runner.RunScript(owner, slot);
            }

            Assert.Equal(slot, owner.MapEventProgramId);
            Assert.Equal(1, runner.ScriptRunCount);
            return trace;
        }
    }
}
