#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.SaveGames;
using Alundra.Session;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class ShipDoorTests
{
    private const int Map = 389;
    private const int B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick;
    private const uint OtherControl = GameState.PlayerControlBits.ForcedWeapon;
    private const uint Locked = GameState.PlayerControlBits.ControlLocked | OtherControl;
    private const uint Frozen = GameState.PlayerControlBits.MenuOpen;

    private static readonly DoorCase[] Doors =
    [
        new(1, 130, 400, 18, 38, 8, 20, 23, 26),
        new(2, 131, 472, 15, 28, 7, 29, 32, 35),
        new(3, 132, 544, 21, 28, 7, 39, 42, 45),
        new(4, 133, 616, 16, 42, 5, 48, 51, 54),
    ];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OpeningMatchesLegacyOnEveryPass_ThroughDenialsWaitsAndReentry(int doorIndex)
    {
        var door = Doors[doorIndex];
        var pair = new Comparison(door);
        var bottom = door.Y * Fixture.Width + door.X;
        var top = bottom - Fixture.Width;

        pair.Step(freeze: Frozen, runs: false);
        Assert.Empty(pair.Native.Effects);
        Assert.Equal(0x85, pair.Native.Bottom.Ground);

        // The entry Break prevents opening even though all the guards already hold.
        pair.Step();
        Assert.Equal(OtherControl, pair.Native.State.PlayerControlFlags);
        Assert.Equal(9u, pair.Native.PlayerEntity.TargetAnimationId);
        Assert.Collection(pair.Native.Effects,
            effect => Assert.Equal(new Effect("bits", bottom, 0, 5, OtherControl), effect),
            effect => Assert.Equal(new Effect("copy", top, door.Closed, 5, OtherControl), effect));
        Assert.Equal(door.Closed + 1, pair.Native.Bottom.Tile);

        pair.Denied(dx: -1);
        pair.Denied(dy: 1);
        pair.Denied(dz: -1);
        pair.Denied(dz: 1);
        pair.Denied(buttons: PadState.Down);
        pair.Denied(ground: 0);
        pair.Step(ground: 2);
        Assert.Equal(0u, pair.Native.State.TickPad.ButtonsJustPressed);
        Assert.Empty(pair.Native.Effects);
        Assert.Equal(1, pair.Native.Record.EventData.Result);
        Assert.Equal(0u, pair.Native.PlayerEntity.TargetAnimationId);
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);

        pair.Step(freeze: Frozen, runs: false);
        Assert.Empty(pair.Native.Effects);
        pair.Step(dx: 2, ground: 0, buttons: 0); // Past the guards, only the map event's outer zone matters.
        Assert.Collection(pair.Native.Effects,
            effect => Assert.Equal(new Effect("sound", 61, 0, 0, Locked), effect),
            effect => Assert.Equal(new Effect("copy", top, door.Middle, 0x25, Locked), effect));

        for (var i = 0; i < 8; i++)
        {
            pair.Step();
            Assert.Empty(pair.Native.Effects);
            Assert.Equal(door.Middle, pair.Native.Top.Tile);
        }

        pair.Step(freeze: Frozen, runs: false);
        Assert.Empty(pair.Native.Effects);
        pair.Step();
        Assert.Collection(pair.Native.Effects,
            effect => Assert.Equal(new Effect("copy", top, door.Open, 0xC5, Locked), effect),
            effect => Assert.Equal(new Effect("bits", bottom, door.Open + 1, 0x45, Locked), effect));
        Assert.Equal(0x41, pair.Native.Bottom.Walkability);
        Assert.Equal(door.Open, pair.Native.Top.WallTile);

        for (var i = 0; i < 15; i++)
        {
            pair.Step();
            Assert.Empty(pair.Native.Effects);
            Assert.Equal(0x45, pair.Native.Bottom.Ground);
            Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);
        }

        pair.Step();
        Assert.Equal(new Effect("bits", bottom, door.Open + 1, 0xC5, Locked), Assert.Single(pair.Native.Effects));
        Assert.Equal(OtherControl, pair.Native.State.PlayerControlFlags);
        pair.Step();
        Assert.Empty(pair.Native.Effects); // Still eligible and Up held: remains complete.

        pair.Step(dx: Fixture.Width - door.X, runs: false);
        Assert.Empty(pair.Native.Effects);
        Assert.Equal(0, pair.Native.Record.EventData.Result);
        Assert.Equal(0xC5, pair.Native.Bottom.Ground);
        pair.Step();
        Assert.Equal(2, pair.Native.Effects.Count);
        Assert.Equal(door.Closed, pair.Native.Top.Tile);
        pair.Step();
        Assert.Empty(pair.Native.Effects);
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);
    }

    [Fact]
    public void FrozenOuterExitDoesNotRearm_ButEligibleExitDuringWaitRestartsOnReturn()
    {
        var door = Doors[0];
        var pair = new Comparison(door);
        pair.Step();
        pair.Step();
        pair.Step(); // sound and middle template
        pair.Step(dx: -door.X - 1, freeze: Frozen, runs: false);
        Assert.Equal(1, pair.Native.Record.EventData.Result);
        pair.Step();
        Assert.Empty(pair.Native.Effects);
        Assert.Equal(door.Middle, pair.Native.Top.Tile);

        pair.Step(dx: -door.X - 1, runs: false);
        Assert.Equal(0, pair.Native.Record.EventData.Result);
        Assert.Equal(door.Middle, pair.Native.Top.Tile); // No rollback of cells or unlock on out-of-zone reset.
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);
        pair.Step();
        Assert.Equal(door.Closed, pair.Native.Top.Tile);
        pair.Step();
        Assert.Empty(pair.Native.Effects);
        pair.Step();
        Assert.Equal(61, pair.Native.Effects[0].CellOrSound);
    }

    [Fact]
    public void GroundAndAnimationUseTheLogicEntity_ButTheZoneUsesTheHero()
    {
        var pair = new Comparison(Doors[0]);
        var legacyLogic = new EntityScriptProxy { IsOnGround = 0, TargetAnimationId = 8 };
        var nativeLogic = new EntityScriptProxy { IsOnGround = 0, TargetAnimationId = 8 };
        pair.Legacy.Record.Entity = legacyLogic;
        pair.Native.Record.Entity = nativeLogic;
        pair.Step();
        pair.Denied(); // Hero on ground, role entity not.
        legacyLogic.IsOnGround = nativeLogic.IsOnGround = -1;
        pair.Step(ground: 0); // Logic entity still at (0,0,0); area tests the hero.
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);
        Assert.Equal(9u, pair.Native.PlayerEntity.TargetAnimationId);
        Assert.Equal(0u, legacyLogic.TargetAnimationId);
        Assert.Equal(legacyLogic.TargetAnimationId, nativeLogic.TargetAnimationId);
    }

    [Fact]
    public void ExistingVersionOneSaveRestoresFlags_ButMapEntryClosesTheHatchAgain()
    {
        var door = Doors[0];
        var legacy = new Fixture(false, door);
        for (var i = 0; i < 28; i++)
        {
            legacy.Step();
        }

        Assert.Equal(door.Open, legacy.Top.Tile);
        Assert.Equal(OtherControl, legacy.State.PlayerControlFlags);
        legacy.State.AddFlag(863, 1u << (863 & 31));

        var directory = Directory.CreateTempSubdirectory("ship-hatch-save-");
        try
        {
            var saves = new SaveGameService(directory.FullName);
            var save = saves.Save("hatch", SaveGame.Capture(legacy.State, Map, door.X, door.Y, door.Z), SaveGameFormat.Json);
            Assert.True(save.Status == SaveGameSaveStatus.Saved, save.Message);
            var load = saves.TryLoad<SaveGame>("hatch", out var restored);
            Assert.True(load.IsLoaded, load.Message);
            Assert.NotNull(restored);
            Assert.Equal(1, restored.LoadedDataVersion);
            var pair = new Comparison(door);
            foreach (var scene in new[] { pair.Legacy, pair.Native })
            {
                scene.State.InstallForMapEntry();
                scene.State.ResetSessionForLoad();
                restored.ApplyTo(scene.State);
                Assert.NotEqual(0u, scene.State.GetFlag(863) & (1u << (863 & 31)));
            }

            pair.Step();
            Assert.Equal(door.Closed, pair.Native.Top.Tile);
            Assert.Equal(5, pair.Native.Bottom.Ground);
            Assert.Equal(0, pair.Native.Record.EventData.Result);
            pair.Step();
            Assert.Equal(GameState.PlayerControlBits.ControlLocked, pair.Native.State.PlayerControlFlags);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(390, 1, 130, 130, 400)]
    [InlineData(Map, 5, 130, 130, 400)]
    [InlineData(Map, 1, 131, 131, 472)]
    [InlineData(Map, 1, 130, 131, 472)]
    [InlineData(Map, 1, 131, 130, 400)]
    [InlineData(Map, 1, 2, 2, 400)]
    public void MapEventWithWrongOwnerOrByteStaysLegacy(int map, int record, int original, int current, int pc)
    {
        var scene = new Fixture(true, Doors[0], map);
        var wrong = scene.NewRecord(record, original);
        wrong.ProgramBMap = current;
        scene.Step(events: [wrong]);

        Assert.Equal((record, B, pc), scene.Trace[0]);
        Assert.Equal(3, scene.Trace.Count); // Clear, copy, initial Break.
    }

    [Fact]
    public void AllFourRunInRecordOrder_WithoutCapturingProgressionOrEntityTick()
    {
        var native = new Fixture(true, Doors[0]);
        var legacy = new Fixture(false, Doors[0]);
        int[] expectedOrder = [18, 15, 21, 16];
        foreach (var scene in new[] { legacy, native })
        {
            var gate = scene.NewRecord(5, 134);
            MapEvent[] events = [.. Doors.Select(door => scene.NewRecord(door.Record, door.Program)), gate];
            for (uint flag = 861; flag <= 869; flag++)
            {
                scene.State.AddFlag(flag, 1u << (int)(flag & 31));
            }

            scene.Step(events: events);
            Assert.Equal(expectedOrder, scene.Effects.Where(e => e.Kind == "copy").Select(e => e.CellOrSound % Fixture.Width));
            Assert.Equal(0u, scene.State.GetFlag(870) & (1u << (870 & 31)));
            scene.Step(events: events);
            Assert.NotEqual(0u, scene.State.GetFlag(870) & (1u << (870 & 31)));
            Assert.Equal(1, gate.EventData.Result);
            Assert.Equal(10, scene.Runner.ScriptRunCount);
        }

        Assert.Empty(native.Trace); // Four native doors and the existing native B:134.
        Assert.Contains((5, B, 719), legacy.Trace);
        var blocker = new EntityScriptProxy { EntityRefId = 5 };
        blocker.ProgramIndexes[C] = 5; // Global byte remains legacy.
        native.Runner.RunScript(blocker, C);
        Assert.Equal((0, C, 772), Assert.Single(native.Trace));
        native.Trace.Clear();
        blocker = new EntityScriptProxy { EntityRefId = 5 };
        blocker.ProgramIndexes[C] = 133;
        native.Runner.RunScript(blocker, C);
        Assert.Empty(native.Trace); // Local C:133 is native without affecting the native B:133 door.
    }

    private readonly record struct DoorCase(int Record, int Program, int Pc, int X, int Y, int Z, int Closed, int Middle, int Open);
    private readonly record struct Effect(string Kind, int CellOrSound, int Tile, int Ground, uint Control);
    private readonly record struct Cell(int Tile, int Ground, int Walkability, int Slope, int Height, int? WallTile);

    private sealed class Comparison(DoorCase door)
    {
        public Fixture Legacy { get; } = new(false, door);
        public Fixture Native { get; } = new(true, door);

        public void Denied(int dx = 0, int dy = 0, int dz = 0, int ground = 1, uint buttons = PadState.Up)
        {
            Step(dx, dy, dz, ground, buttons);
            Assert.Empty(Native.Effects);
            Assert.Equal(0, Native.Record.EventData.Result);
            Assert.Equal(OtherControl, Native.State.PlayerControlFlags);
            Assert.Equal(9u, Native.PlayerEntity.TargetAnimationId);
        }

        public void Step(int dx = 0, int dy = 0, int dz = 0, int ground = 1, uint buttons = PadState.Up, uint freeze = 0, bool runs = true)
        {
            var before = Native.Runner.ScriptRunCount;
            Legacy.Step(dx, dy, dz, ground, buttons, freeze);
            Native.Step(dx, dy, dz, ground, buttons, freeze);
            Assert.Equal(Legacy.Effects, Native.Effects);
            Assert.Equal(Legacy.Top, Native.Top);
            Assert.Equal(Legacy.Bottom, Native.Bottom);
            Assert.Equal(Legacy.State.PlayerControlFlags, Native.State.PlayerControlFlags);
            Assert.Equal(Legacy.PlayerEntity.TargetAnimationId, Native.PlayerEntity.TargetAnimationId);
            Assert.Equal(Legacy.Record.ProgramBMap, Native.Record.ProgramBMap);
            Assert.Equal(Legacy.Record.EventData.Result, Native.Record.EventData.Result);
            Assert.Empty(Native.Trace);
            Assert.Equal(runs, Legacy.Trace.Count > 0);
            Assert.Equal(before + (runs ? 1 : 0), Native.Runner.ScriptRunCount);
        }
    }

    private sealed class Fixture : IEntityWorldContext, ISoundPlayer
    {
        public const int Width = 52;
        private const int Height = 60;
        private readonly DoorCase _door;
        private readonly CellsRecords _cells = new()
        {
            Walkability = new int[Width * Height],
            GroundProperty = new int[Width * Height],
            Slope = new int[Width * Height],
            Height = new int[Width * Height],
            TileId = new int[Width * Height],
            WallTilesOffset = Enumerable.Repeat(-1, Width * Height).ToArray(),
        };

        public Fixture(bool native, DoorCase door, int map = Map)
        {
            _door = door;
            var codes = Enumerable.Repeat(0xFF, 773).ToArray();
            foreach (var entry in Doors)
            {
                DoorBody(entry).CopyTo(codes, entry.Pc);
                Template(entry.Closed, 5);
                Template(entry.Middle, 0x25);
                Template(entry.Open, 0xC5);
                _cells.GroundProperty[entry.Y * Width + entry.X] = 0x85;
            }

            // Existing B:134 gate; C:133 needs only its initial Break to prove selection.
            int[] gate =
            [
                0x00, 0x33, 93, 3, 94, 3, 95, 3, 96, 3, 0x4B, 0x33, 97, 3, 98, 3, 99, 3, 100, 3, 0x4B,
                0x33, 101, 3, 101, 3, 101, 3, 101, 3, 0x4B, 0x05, 102, 3, 0xFF,
            ];
            gate.CopyTo(codes, 688);
            codes[772] = 0x00;

            Runner = new EventProgramRunner(new EventProgramDocument
            {
                MapIndex = map,
                EventCodesBTable = [0, 0, 400, 472, 544, 616, 688],
                EventCodesCTable = [0, 0, 0, 0, 0, 772],
                Codes = codes,
            }, State, this)
            {
                ShipDoorsEnabled = native,
                ShipBlocksEnabled = native,
                ShipProgressionEnabled = native,
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot == B ? PlayerEntity.EventTrigger : 0, step.ProgramSlot, step.CodeIndex));
            Assert.True(CellStore.TryCreate(_cells, Width, Height, "ship doors fixture", out var store));
            Store = store!;
            Store.CellsMutated += affected =>
            {
                var index = affected[0];
                var bottom = affected[^1];
                Effects.Add(new Effect(affected.Count == 1 ? "bits" : "copy", index, _cells.TileId[index],
                    _cells.GroundProperty[bottom], State.PlayerControlFlags));
            };
            Record = NewRecord(door.Record, door.Program);
        }

        private void Template(int y, int ground)
        {
            for (var row = y; row <= y + 1; row++)
            {
                var index = row * Width;
                _cells.TileId[index] = row;
                _cells.GroundProperty[index] = ground;
                _cells.Walkability[index] = 0x41;
                _cells.Slope[index] = 4;
                _cells.Height[index] = row - y + 5;
                _cells.WallTiles[index.ToString()] = new WallTileStack { Offset = 2, Tiles = [row] };
                _cells.WallTilesOffset[index] = 2;
            }
        }

        // Homologous documented code (offsets 400..686), encoded separately from the C# port.
        private static int[] DoorBody(DoorCase door) =>
        [
            0x55, door.X, door.Y, 0, 128, 0x85, 0, door.Closed, 1, 2, door.X, door.Y - 1, 0x00,
            0x3B, door.X, door.X, door.Y, door.Y, door.Z, door.Z, 0x04, 248, 255,
            0x70, 0x04, 244, 255, 0x2F, 0, 16, 0, 0x04, 237, 255, 0x1A, 0, 0x10, 0x00,
            0xBD, 61, 0, 0x85, 0, door.Middle, 1, 2, door.X, door.Y - 1, 0x37, 8,
            0x85, 0, door.Open, 1, 2, door.X, door.Y - 1, 0x55, door.X, door.Y, 0, 128, 0x37, 15,
            0x54, door.X, door.Y, 0, 128, 0x11, 0xFF,
        ];

        public GameState State { get; } = new() { PlayerControlFlags = OtherControl };
        public EntityScriptProxy PlayerEntity { get; } = new() { IsPlayer = true, TargetAnimationId = 9 };
        public MapEvent Record { get; }
        public EventProgramRunner Runner { get; }
        private CellStore Store { get; }
        public ICellMutator CellMutator => Store;
        public ISoundPlayer SoundPlayer => this;
        public EntityScriptProxy? EntityFollowedByCamera { get; set; }
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities => [];
        public NavigationGrid2D? NavigationGrid => null;
        public List<(int Record, int Slot, int Pc)> Trace { get; } = new();
        public List<Effect> Effects { get; } = new();
        public Cell Top => Read(_door.X, _door.Y - 1);
        public Cell Bottom => Read(_door.X, _door.Y);

        private Cell Read(int x, int y)
        {
            var offset = y * Width + x;
            return new Cell(_cells.TileId[offset], _cells.GroundProperty[offset], _cells.Walkability[offset],
                _cells.Slope[offset], _cells.Height[offset], Store.GetWallTileStack(x, y)?.Tiles.Single());
        }

        public MapEvent NewRecord(int record, int program) =>
            new() { Id = record, ProgramBMap = program, OriginalProgramBMap = program, X2 = Width - 1, Y2 = Height - 1, Entity = PlayerEntity };

        public void Step(int dx = 0, int dy = 0, int dz = 0, int ground = 1, uint buttons = PadState.Up, uint freeze = 0, IReadOnlyList<MapEvent>? events = null)
        {
            Trace.Clear();
            Effects.Clear();
            PlayerEntity.TileX = _door.X + dx;
            PlayerEntity.TileY = _door.Y + dy;
            PlayerEntity.TileZ = _door.Z + dz;
            PlayerEntity.IsOnGround = ground;
            State.TickPad.Update(buttons);
            State.LastPadState = new PadState { ButtonsHold = buttons ^ PadState.Up };
            State.PlayerControlFlags = (State.PlayerControlFlags & ~GameState.PlayerControlBits.GameplayBlockedMask) | freeze;
            WorldProxy.RunMapEventsPass(PlayerEntity, events ?? [Record], Runner, State.PlayerControlFlags);
        }

        public void PlaySfx(int sfxId) => Effects.Add(new Effect("sound", sfxId, 0, 0, State.PlayerControlFlags));
        public void RemixVoice(int sfxId, int left, int right) => throw new NotSupportedException();
        public void FlushFrameSounds() => throw new NotSupportedException();
        public void StopAllSfx() => throw new NotSupportedException();
        public EntityScriptProxy? SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId) => throw new NotSupportedException();
        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
    }
}
