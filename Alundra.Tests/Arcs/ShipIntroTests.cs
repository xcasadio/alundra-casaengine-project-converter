#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alundra.Audio;
using Alundra.Cells;
using Alundra.Entities;
using Alundra.Events;
using Alundra.Maps;
using Alundra.Physics;
using Alundra.SaveGames;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.SaveGames;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class ShipIntroTests
{
    private const int Map = 389;
    private const int B = ScriptHelper.ProgramBMap;
    private const int C = ScriptHelper.ProgramCTick;
    private const int F = ScriptHelper.ProgramFInteract;
    private const uint OtherControl = GameState.PlayerControlBits.ForcedWeapon;
    private const uint Locked = OtherControl | GameState.PlayerControlBits.ControlLocked;

    [Fact]
    public void NewIntroMatchesLegacyOnEveryPass_AndCannotUnlockBeforeTheLastThreeBreaks()
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            scene.Record.Entity = scene.AddEntity(99, 0);
        }

        for (var tick = 1; tick <= 927; tick++)
        {
            if (tick == 3)
            {
                pair.Native.SetFlag(860);
                pair.Legacy.SetFlag(860);
            }

            pair.Step();
            Assert.Equal(tick < 926 ? Locked : OtherControl, pair.Native.State.PlayerControlFlags);
            Assert.Equal(tick >= 554, pair.Native.HasFlag(0x83E8));
            Assert.Equal((17, 29, 41), Position(pair.Native.Player));
            Assert.Equal(tick == 1 ? (804, 872, 0) : (444, 920, 80), Position(pair.Native.Record.Entity!));
        }

        Assert.Equal((ushort)439, pair.Native.State.MapIdToInternalMapIndexTable[17]);
        Assert.Equal((ushort)443, pair.Native.State.MapIdToInternalMapIndexTable[55]);
        Assert.Equal(new[] { (1, 6, OtherControl, false), (554, 11, Locked, true) }, pair.Native.CameraChanges);
        Assert.Equal(new[] { (370, 10, 99), (555, 7, 99), (678, 8, 99), (801, 9, 99) }, pair.Native.Spawns);
        Assert.Equal((200, 364, 68), Position(pair.Native.Find(10)));
        Assert.All(new[] { 10, 7, 8, 9 }, id => Assert.True(pair.Native.Find(id).JoinsBirthTick));
        Assert.Equal(927, pair.Native.Runner.ScriptRunCount);
    }

    [Fact]
    public void LiveHandoffParallelsLegacy_FromSailor11ToHatchSailor12AndCabinArrival()
    {
        var pair = new Comparison();
        for (var tick = 1; tick <= 1705; tick++)
        {
            pair.Step(runEntities: true);
            Assert.Equal(tick < 1704 ? Locked : OtherControl, pair.Native.State.PlayerControlFlags);
            Assert.Equal(tick >= 1703, pair.Native.HasFlag(860));
            if (tick == 554)
            {
                Assert.Contains((C, 1176), pair.Native.Trace); // C:139 sees a flag from B in the same tick.
            }
        }

        Assert.Equal(new[] { 0x83E8u, 0x83EAu, 0x83E9u, 860u }, pair.Native.FlagOrder);
        Assert.Equal(new[] { 6, 10, 11, 12, 18, 0 }, pair.Native.CameraChanges.Select(change => change.Target));
        Assert.Equal(370, pair.Native.CameraChanges[1].Tick); // C:138 joins the birth tick and takes camera.
        Assert.Equal(1703, pair.Native.CameraChanges[^1].Tick);
        Assert.Equal(12, Assert.Single(pair.Native.Spawns, spawn => spawn.Record == 18).Parent);
        Assert.Equal(new[] { 61 }, pair.Native.Sound.Requests);
        Assert.Equal(new[] { 23, 26, 26, 23, 20 }, pair.Native.TileCopies);
        Assert.Equal(new[] { 15, 18 }, pair.Native.Destroyed);
    }

    [Fact]
    public void BlockedPassPausesWait_EligibleExitRearmsWithoutUndoingSideEffects()
    {
        var pair = new Comparison();
        pair.Step();
        pair.Step();
        for (var i = 0; i < 12; i++)
        {
            pair.Step(freeze: GameState.PlayerControlBits.MenuOpen, x: 52);
        }

        for (var i = 0; i < 367; i++)
        {
            pair.Step();
        }

        Assert.Empty(pair.Native.Spawns);
        pair.Step();
        Assert.Equal((382, 10, 0), Assert.Single(pair.Native.Spawns));

        pair.Step(x: 52);
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags);
        Assert.Equal((444, 920, 80), Position(pair.Native.Player));
        pair.Step(x: 51, y: 59); // Inclusive edge; runs the entry again.
        Assert.Equal((804, 872, 0), Position(pair.Native.Player));
        for (var i = 0; i < 368; i++)
        {
            pair.Step();
        }

        Assert.Single(pair.Native.Spawns);
        pair.Step();
        Assert.Equal((753, 10, 0), pair.Native.Spawns[1]);
    }

    [Fact]
    public void CompletedIntroStaysInertEvenWhenFlagIsCleared_UntilRearmed()
    {
        var pair = new Comparison();
        foreach (var scene in pair.Scenes)
        {
            scene.SetFlag(860);
            scene.State.PlayerControlFlags = Locked;
        }

        pair.Step();
        Assert.Equal(Locked, pair.Native.State.PlayerControlFlags); // Visiting must not even unlock.
        Assert.Empty(pair.Native.CameraChanges);
        Assert.Equal((ushort)17, pair.Native.State.MapIdToInternalMapIndexTable[17]);
        foreach (var scene in pair.Scenes)
        {
            scene.State.SetFlag(860, ~(1u << (860 & 31)));
        }

        pair.Step();
        Assert.Empty(pair.Native.CameraChanges);
        pair.Step(x: -1);
        pair.Step();
        Assert.Equal(6, Assert.Single(pair.Native.CameraChanges).Target);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReloadedV1SaveKeepsRemapsAndPersistentFlag_ButNotTemporaryFlagOrMapProgress(bool finished)
    {
        var beforeSave = new Fixture(true);
        for (var i = 0; i < (finished ? 925 : 554); i++)
        {
            beforeSave.Step();
        }

        if (finished)
        {
            beforeSave.SetFlag(860);
            beforeSave.Step();
        }

        Assert.True(beforeSave.HasFlag(0x83E8));
        Assert.Equal(finished ? OtherControl : Locked, beforeSave.State.PlayerControlFlags);

        var directory = Directory.CreateTempSubdirectory("ship-intro-save-");
        try
        {
            var saves = new SaveGameService(directory.FullName);
            var result = saves.Save("intro", SaveGame.Capture(beforeSave.State, Map, 18, 57, 5), SaveGameFormat.Json);
            Assert.True(result.Status == SaveGameSaveStatus.Saved, result.Message);
            var load = saves.TryLoad<SaveGame>("intro", out var restored);
            Assert.True(load.IsLoaded, load.Message);
            Assert.NotNull(restored);
            Assert.Equal(1, restored.LoadedDataVersion);
            var pair = new Comparison();
            foreach (var scene in pair.Scenes)
            {
                scene.State.InstallForMapEntry();
                scene.State.ResetSessionForLoad();
                restored.ApplyTo(scene.State);
                Assert.Equal(finished, scene.HasFlag(860));
                Assert.False(scene.HasFlag(0x83E8));
                Assert.Equal((ushort)439, scene.State.MapIdToInternalMapIndexTable[17]);
                Assert.Equal((ushort)443, scene.State.MapIdToInternalMapIndexTable[55]);
            }

            pair.Step();
            pair.Step();
            Assert.Empty(pair.Native.Spawns);
            if (finished)
            {
                Assert.Empty(pair.Native.CameraChanges);
                Assert.Equal((17, 29, 41), Position(pair.Native.Player));
                Assert.Equal(0u, pair.Native.State.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
            }
            else
            {
                Assert.Equal(6, Assert.Single(pair.Native.CameraChanges).Target);
                Assert.Equal((444, 920, 80), Position(pair.Native.Player));
                Assert.Equal(GameState.PlayerControlBits.ControlLocked,
                    pair.Native.State.PlayerControlFlags & GameState.PlayerControlBits.ControlLocked);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(390, 0, 129, 129, 300)]
    [InlineData(Map, 1, 129, 129, 300)]
    [InlineData(Map, 0, 130, 129, 300)]
    [InlineData(Map, 0, 129, 130, 400)]
    [InlineData(Map, 0, 1, 1, 300)]
    public void OnlyExactMapRecordAndBothLocalBytesOwnTheIntro(int map, int record, int original, int current, int pc)
    {
        var scene = new Fixture(true, map);
        var wrong = scene.NewRecord(record, original);
        wrong.ProgramBMap = current;
        scene.Step(events: [wrong]);

        Assert.Equal((B, pc), scene.Trace[0]);
        Assert.Equal(1, scene.Runner.ScriptRunCount);
    }

    [Fact]
    public void OtherSlotsRemainLegacyAndExistingBHandlersStillOwnTheirRecords()
    {
        var scene = new Fixture(true);
        for (uint flag = 861; flag <= 869; flag++)
        {
            scene.SetFlag(flag);
        }

        var other = scene.NewRecord(6, 135);
        var gate = scene.NewRecord(5, 134);
        MapEvent[] events = [other, scene.Record, gate]; // Record 0 need not be first in the compact list.
        scene.Step(events: events);
        Assert.Equal((B, 401), Assert.Single(scene.Trace));
        Assert.False(scene.HasFlag(870));
        scene.Step(events: events);
        Assert.Equal((B, 402), Assert.Single(scene.Trace));
        Assert.True(scene.HasFlag(870));
        Assert.Equal(6, scene.Runner.ScriptRunCount);

        scene.Trace.Clear();
        foreach (var slot in new[] { C, F })
        {
            var entity = scene.AddEntity(19, 0);
            entity.ProgramIndexes[slot] = 129;
            scene.Runner.RunScript(entity, slot);
        }

        Assert.Equal(new[] { (C, 400), (F, 400) }, scene.Trace);
    }

    private static (int X, int Y, int Z) Position(EntityScriptProxy entity) =>
        (entity.PosX >> 16, entity.PosY >> 16, entity.PosZ >> 16);

    private sealed class Comparison
    {
        public Fixture Legacy { get; } = new(false);
        public Fixture Native { get; } = new(true);
        public Fixture[] Scenes => [Legacy, Native];

        public void Step(bool runEntities = false, uint freeze = 0, int x = 18, int y = 57)
        {
            Legacy.Step(runEntities, freeze, x, y);
            Native.Step(runEntities, freeze, x, y);
            Assert.Equal(Legacy.State.PlayerControlFlags, Native.State.PlayerControlFlags);
            Assert.Equal(Legacy.State.MapIdToInternalMapIndexTable, Native.State.MapIdToInternalMapIndexTable);
            Assert.Equal(Position(Legacy.Record.Entity!), Position(Native.Record.Entity!));
            Assert.Equal(Legacy.Record.EventData.Result, Native.Record.EventData.Result);
            Assert.Equal(Legacy.Record.ProgramBMap, Native.Record.ProgramBMap);
            Assert.Equal(Legacy.CameraChanges, Native.CameraChanges);
            Assert.Equal(Legacy.Spawns, Native.Spawns);
            Assert.Equal(Legacy.FlagOrder, Native.FlagOrder);
            Assert.Equal(Legacy.TileCopies, Native.TileCopies);
            Assert.Equal(Legacy.Destroyed, Native.Destroyed);
            Assert.Equal(Legacy.Sound.Requests, Native.Sound.Requests);
            Assert.Equal(Legacy.SpawnedEntities.Select(Snapshot), Native.SpawnedEntities.Select(Snapshot));
            Assert.DoesNotContain(Native.Trace, step => step.Slot == B);
            Assert.Equal(Legacy.Runner.ScriptRunCount, Native.Runner.ScriptRunCount);
        }

        private static (int Id, EntityStatus Status, int X, int Y, int Z, bool JoinsBirthTick) Snapshot(EntityScriptProxy entity) =>
            (entity.EntityRefId, entity.Status, entity.PosX, entity.PosY, entity.PosZ, entity.JoinsBirthTick);
    }

    private sealed class Fixture : IEntityWorldContext
    {
        private readonly List<EntityScriptProxy> _entities = new();
        private readonly CellsRecords _cells = new()
        {
            Walkability = new int[52 * 60], GroundProperty = new int[52 * 60],
            Slope = new int[52 * 60], Height = new int[52 * 60],
            TileId = new int[52 * 60], WallTilesOffset = Enumerable.Repeat(-1, 52 * 60).ToArray(),
        };
        private EntityScriptProxy? _camera;
        private int _tick;

        public Fixture(bool native, int map = Map)
        {
            Runner = new EventProgramRunner(ShipIntroPrograms.Create(map), State, this)
            {
                ShipIntroEnabled = native,
                ShipProgressionEnabled = native,
                Sailor12Enabled = native,
            };
            Runner.TraceSink = step => Trace.Add((step.ProgramSlot, step.CodeIndex));
            Player = AddEntity(0, 0, 17, 29, 41);
            Player.IsPlayer = true;
            AddEntity(6, 0, 200, 300, 20);
            AddEntity(11, 139);
            AddEntity(12, 140);
            AddEntity(15, 143);
            Record = NewRecord(0, 129);

            foreach (var row in new[] { 20, 23, 26 })
            {
                _cells.TileId[row * 52] = row;
                _cells.TileId[(row + 1) * 52] = row + 1;
            }

            Assert.True(CellStore.TryCreate(_cells, 52, 60, "ship intro fixture", out var cells));
            CellMutator = cells!;
            cells!.CellsMutated += _ => TileCopies.Add(_cells.TileId[37 * 52 + 18]);
        }

        public GameState State { get; } = new() { PlayerControlFlags = OtherControl };
        public EntityScriptProxy Player { get; }
        public EntityScriptProxy PlayerEntity => Player;
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities => _entities;
        public ICellMutator CellMutator { get; }
        public RecordingSoundPlayer Sound { get; } = new();
        public ISoundPlayer SoundPlayer => Sound;
        public NavigationGrid2D? NavigationGrid => null;
        public MapEvent Record { get; }
        public EventProgramRunner Runner { get; }
        public List<(int Slot, int Pc)> Trace { get; } = new();
        public List<(int Tick, int Target, uint Control, bool Released)> CameraChanges { get; } = new();
        public List<(int Tick, int Record, int Parent)> Spawns { get; } = new();
        public List<int> TileCopies { get; } = new();
        public List<int> Destroyed { get; } = new();
        public List<uint> FlagOrder { get; } = new();

        public EntityScriptProxy? EntityFollowedByCamera
        {
            get => _camera;
            set
            {
                _camera = value;
                CameraChanges.Add((_tick, value?.EntityRefId ?? -1, State.PlayerControlFlags, HasFlag(0x83E8)));
            }
        }

        public bool HasFlag(uint id) => (State.GetFlag(id) & (1u << (int)(id & 31))) != 0;
        public void SetFlag(uint id) => State.AddFlag(id, 1u << (int)(id & 31));
        public EntityScriptProxy Find(int id) => _entities.Single(entity => entity.EntityRefId == id);

        public MapEvent NewRecord(int record, int program) =>
            new() { Id = record, ProgramBMap = program, OriginalProgramBMap = program, X2 = 51, Y2 = 59, Entity = Player };

        public EntityScriptProxy AddEntity(int id, int program, int x = 0, int y = 0, int z = 0)
        {
            var entity = new EntityScriptProxy
            {
                EntityRefId = id, Status = EntityStatus.Normal, EventTrigger = ScriptHelper.ProgramUnknown,
                PosX = x << 16, PosY = y << 16, PosZ = z << 16,
            };
            entity.ProgramIndexes[C] = program;
            _entities.Add(entity);
            return entity;
        }

        public EntityScriptProxy SpawnEntityByRecordId(EntityScriptProxy logicEntity, int entityRecordId)
        {
            Spawns.Add((_tick, entityRecordId, logicEntity.EntityRefId));
            return AddEntity(entityRecordId, entityRecordId is 10 or 18 ? 128 + entityRecordId : 0);
        }

        public void DestroyEntity(EntityScriptProxy entity)
        {
            Destroyed.Add(entity.EntityRefId);
            entity.Status = EntityStatus.FlagToDestroy;
        }

        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();

        public void Step(bool runEntities = false, uint freeze = 0, int x = 18, int y = 57, MapEvent[]? events = null)
        {
            _tick++;
            Trace.Clear();
            Player.TileX = x;
            Player.TileY = y;
            State.PlayerControlFlags = (State.PlayerControlFlags & ~GameState.PlayerControlBits.GameplayBlockedMask) | freeze;
            WorldProxy.RunMapEventsPass(Player, events ?? [Record], Runner, State.PlayerControlFlags);
            ObserveFlags();
            if (!runEntities)
            {
                return;
            }

            for (var i = 1; i < _entities.Count; i++)
            {
                var entity = _entities[i];
                if (entity.ProgramIndexes[C] == 0 || entity.Status != EntityStatus.Normal)
                {
                    continue;
                }

                // Synthetic physics: supply walk displacement, area arrivals and a controlled landing tick.
                if (entity.EntityRefId is 11 or 12 or 15 or 18)
                {
                    entity.PosX += 256 << 16;
                }

                switch (entity.EventProgramState.CodeIndex)
                {
                    case 1131: (entity.TileX, entity.TileY, entity.TileZ) = (18, 36, 20); break;
                    case 1149: (entity.TileX, entity.TileY, entity.TileZ) = (18, 36, 11); break;
                    case 1215: (entity.TileX, entity.TileY, entity.TileZ) = (18, 36, 12); break;
                    case 1254: (entity.TileX, entity.TileY, entity.TileZ) = (19, 38, 9); break;
                }

                entity.IsOnGround = _tick >= 1703 ? 1 : 0;
                entity.EventTrigger = C;
                entity.RunPickedEvent(Runner);
                ObserveFlags();
            }
        }

        private void ObserveFlags()
        {
            foreach (var flag in new[] { 0x83E8u, 0x83EAu, 0x83E9u, 860u })
            {
                if (HasFlag(flag) && !FlagOrder.Contains(flag))
                {
                    FlagOrder.Add(flag);
                }
            }
        }
    }
}
