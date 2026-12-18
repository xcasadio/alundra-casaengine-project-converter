using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Alundra.Dialogues;
using Alundra.Entities;
using Alundra.Entities.Spawning;
using Alundra.Events;
using Alundra.Hero;
using Alundra.Maps;
using Alundra.Session;
using Alundra.Tests.Support;
using CasaEngine.Framework.AI.Navigation;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Dialogue.Assets;
using CasaEngine.Framework.Dialogue.Runtime;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Alundra.Tests.Arcs;

public sealed class ImmediateLocalDialogueTests
{
    private const int A = ScriptHelper.ProgramALoad, C = ScriptHelper.ProgramCTick, F = ScriptHelper.ProgramFInteract;
    private const int TickPc = 1, InteractPc = 8;
    private const int PendingScratchMarker = 71;
    private const uint Marker = 0x8006, MarkerMask = 1 << 6, OtherControl = GameState.PlayerControlBits.ForcedWeapon;
    private const uint Box = GameState.PlayerControlBits.MessageBox;
    private const uint Menu = GameState.PlayerControlBits.MenuOpen;

    public static TheoryData<int, int, int, int> Entries => new()
    {
        { 198, 0, 129, 0 }, { 198, 1, 130, 1 }, { 198, 2, 131, 2 },
        { 198, 3, 132, 3 }, { 198, 4, 133, 4 }, { 198, 5, 134, 5 },
        { 205, 0, 129, 5 }, { 205, 1, 130, 0 }, { 205, 2, 131, 1 },
        { 205, 3, 132, 2 }, { 205, 4, 133, 3 }, { 205, 5, 134, 4 }, { 205, 6, 135, 6 },
        { 203, 0, 129, 2 },
        { 204, 0, 129, 0 }, { 204, 1, 130, 1 },
        { 208, 0, 129, 0 }, { 208, 1, 130, 1 }, { 208, 2, 131, 2 },
        { 209, 0, 129, 0 }, { 209, 1, 130, 2 }, { 209, 2, 131, 1 },
        { 216, 0, 129, 0 }, { 216, 1, 130, 2 }, { 216, 2, 131, 3 },
        { 218, 0, 129, 0 }, { 218, 1, 130, 1 },
        { 222, 0, 129, 0 }, { 222, 1, 130, 1 }, { 222, 2, 131, 2 }, { 222, 3, 132, 3 },
        { 223, 0, 129, 0 }, { 223, 1, 130, 1 }, { 223, 2, 131, 3 }, { 223, 3, 132, 2 },
        { 244, 0, 129, 0 }, { 244, 1, 130, 1 }, { 244, 2, 131, 2 },
        { 250, 0, 129, 0 },
        { 264, 0, 129, 2 }, { 264, 1, 130, 4 }, { 264, 2, 131, 3 },
        { 268, 0, 129, 0 },
        { 200, 3, 132, 4 }, { 200, 4, 133, 5 },
        { 201, 0, 129, 0 }, { 201, 1, 130, 1 },
        { 207, 2, 131, 2 }, { 207, 3, 132, 3 },
        { 210, 0, 129, 2 }, { 210, 2, 131, 3 },
        { 211, 2, 131, 2 }, { 215, 4, 133, 4 },
        { 219, 0, 129, 0 }, { 219, 1, 130, 1 }, { 219, 2, 131, 2 }, { 219, 3, 132, 3 },
        { 224, 0, 129, 2 }, { 224, 2, 131, 3 }, { 224, 3, 132, 5 },
        { 225, 0, 129, 0 },
        { 232, 2, 131, 2 }, { 232, 3, 132, 3 },
        { 233, 0, 129, 0 }, { 233, 1, 130, 1 },
        { 235, 0, 129, 2 }, { 235, 2, 131, 3 }, { 235, 3, 132, 5 },
        { 236, 0, 129, 0 },
        { 245, 2, 131, 2 }, { 245, 3, 132, 3 }, { 246, 2, 131, 3 },
        { 262, 0, 129, 0 }, { 262, 1, 130, 1 },
        { 263, 2, 131, 5 }, { 263, 3, 132, 4 },
        { 273, 0, 129, 0 },
    };

    public static TheoryData<int, int, int, int> MenuEntries => new()
    {
        { 171, 0, 129, 1 }, { 171, 1, 130, 2 },
        { 173, 0, 129, 1 }, { 173, 1, 130, 2 }, { 173, 2, 131, 3 },
        { 174, 0, 129, 1 }, { 175, 0, 129, 1 },
        { 228, 1, 130, 2 }, { 239, 0, 129, 0 }, { 243, 2, 131, 2 },
    };

    public static TheoryData<int, int, int, int> EntriesWithoutFacing => new()
    {
        { 202, 4, 131, 4 }, { 225, 1, 130, 1 }, { 262, 2, 131, 2 },
    };

    public static TheoryData<int, int, int> SharedMenuEntries => new()
    {
        { 163, 9, 135 }, { 170, 0, 133 }, { 177, 2, 130 }, { 184, 2, 130 },
        { 187, 3, 131 }, { 194, 4, 132 }, { 206, 3, 131 },
        { 213, 3, 131 }, { 220, 5, 133 }, { 227, 3, 131 }, { 238, 3, 131 },
    };

    [Theory]
    [MemberData(nameof(Entries))]
    public void SyntheticEntryMatchesLegacy(int map, int record, int program, int node)
        => CompareSynthetic(map, record, program, node, mode: 1);

    [Theory]
    [MemberData(nameof(MenuEntries))]
    public void SyntheticMenuEntryMatchesLegacy(int map, int record, int program, int node)
        => CompareSynthetic(map, record, program, node, mode: 0);

    [Theory]
    [MemberData(nameof(EntriesWithoutFacing))]
    public void SyntheticEntryWithoutFacingMatchesLegacy(int map, int record, int program, int node)
        => CompareSynthetic(map, record, program, node, mode: 1, faceHero: false);

    [Theory]
    [MemberData(nameof(SharedMenuEntries))]
    public void SyntheticSharedMenuEntryMatchesLegacy(int map, int record, int program)
        => CompareSynthetic(map, record, program, node: 9, mode: 0, faceHero: false, shared: true);

    private static void CompareSynthetic(int map, int record, int program, int node, int mode, bool faceHero = true, bool shared = false)
    {
        string title = shared ? $"Shared_S{node:000}" : $"M{map}_S{node:000}";
        var asset = DialogueTestAssets.BuildMultiNode("Fixture", (title, ["Synthetic[flag id=6/]"]));
        var mapAsset = shared ? DialogueTestAssets.BuildMultiNode("Map", ($"M{map}_S{node:000}", ["Local fixture"])) : asset;
        var fixture = (SyntheticDocument(map, node, mode, faceHero, shared), mapAsset, shared ? asset : null);
        Compare(() => fixture, record, program, title, mode, faceHero, synthetic: true, shared);
    }

    [Theory]
    [MemberData(nameof(Entries))]
    public void ExportedEntryMatchesLegacy(int map, int record, int program, int node)
        => CompareExported(map, record, program, node, mode: 1);

    [Theory]
    [MemberData(nameof(MenuEntries))]
    public void ExportedEntryMenuMatchesLegacy(int map, int record, int program, int node)
        => CompareExported(map, record, program, node, mode: 0);

    [Theory]
    [MemberData(nameof(EntriesWithoutFacing))]
    public void ExportedEntryWithoutFacingMatchesLegacy(int map, int record, int program, int node)
        => CompareExported(map, record, program, node, mode: 1, faceHero: false);

    [Theory]
    [MemberData(nameof(SharedMenuEntries))]
    public void ExportedEntrySharedMenuMatchesLegacy(int map, int record, int program)
        => CompareExported(map, record, program, node: 9, mode: 0, faceHero: false, shared: true);

    [Fact]
    public void ExportedEntryMap13SharedMenuMatchesLegacy()
        => CompareExported(13, 21, 129, node: 36, mode: 0, faceHero: false, shared: true);

    [Fact]
    public void ExportedEntryMap249ChestSharedMenuMatchesLegacy()
        => CompareExported(249, 6, 131, node: 9, mode: 0, faceHero: false, shared: true);

    [Fact]
    public void ExportedEntryMap253ChestSharedMenuMatchesLegacy()
        => CompareExported(253, 7, 131, node: 9, mode: 0, faceHero: false, shared: true);

    [Fact]
    public void ExportedEntryMap272ChestSharedMenuMatchesLegacy()
        => CompareExported(272, 11, 129, node: 9, mode: 0, faceHero: false, shared: true, onLoad: (129, 2));

    [Fact]
    public void ExportedEntryMap298ChestSharedMenuMatchesLegacy()
        => CompareExported(298, 9, 136, node: 2, mode: 0, faceHero: false, shared: true);

    [Fact]
    public void ExportedEntryMap302ChestSharedMenuMatchesLegacy()
        => CompareExported(302, 9, 136, node: 2, mode: 0, faceHero: false, shared: true);

    [Fact]
    public void ExportedEntryMap365ChestSharedMenuMatchesLegacy()
        => CompareExported(365, 6, 130, node: 9, mode: 0, faceHero: false, shared: true);

    [Fact]
    public void ExportedEntryMap372ChestSharedMenuMatchesLegacy()
        => CompareExported(372, 8, 133, node: 9, mode: 0, faceHero: false, shared: true);

    [Theory]
    [InlineData(267, 2, 129, 130)]
    [InlineData(276, 3, 129, 131)]
    [InlineData(283, 2, 129, 130)]
    [InlineData(290, 3, 132, 132)]
    [InlineData(294, 1, 130, 130)]
    public void ExportedEntrySharedMenuMatchesLegacyAfterLoadAndOnRevisit(int map, int record, int loadProgram, int program)
        => CompareExported(map, record, program, node: 2, mode: 0, faceHero: false, shared: true, onLoad: (loadProgram, 2));

    [Theory]
    [InlineData(210)]
    [InlineData(224)]
    [InlineData(235)]
    [InlineData(246)]
    public void ExportedEntryLocalMessageMatchesLegacyAfterLoadAndOnRevisit(int map)
        => CompareExported(map, record: 1, program: 130, node: 4, mode: 1, faceHero: false, onLoad: (130, 13));

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void ExportedEntryMap202UsesThePickedOwnerAfterLoadAndOnRevisit(int record)
    {
        const int map = 202, program = 131;
        var root = DialogueTestAssets.FindExportRoot();
        var (document, asset) = DialogueTestAssets.LoadExportedMap(root, map);
        int fStart = document.EventCodesFTable[program & 0x7f];
        Assert.Equal(ImmediateBody(4, mode: 1, faceHero: false, shared: false), document.Codes[fStart..(fStart + 4)]);

        var index = JsonSerializer.Deserialize<Dictionary<int, string>>(
            File.ReadAllText(Path.Combine(root, "Maps", "world-index.json")));
        Assert.NotNull(index);
        var world = Path.Combine(root, index[map]);
        var tileMap = new TileMapData();
        tileMap.Load(JObject.Parse(File.ReadAllText(Path.Combine(
            Path.GetDirectoryName(world)!, "tilemap", Path.GetFileNameWithoutExtension(world) + ".tileMap"))));
        var records = tileMap.ObjectLayers.Single(layer => layer.Name == "Entities").Objects;
        var record2 = Assert.Single(records, r => r.CustomProperties["Index"] == "2");
        var record4 = Assert.Single(records, r => r.CustomProperties["Index"] == "4");
        Compare(() => (document, asset, null), record, program, "M202_S004", mode: 1, faceHero: false,
            synthetic: false, shared: false, initializeVisit: LoadBoth);

        void LoadBoth(Scene scene)
        {
            var other = new EntityScriptProxy { ScriptHost = scene };
            var actor2 = record == 2 ? scene.Actor : other;
            var actor4 = record == 4 ? scene.Actor : other;
            EntitySpawnFactory.ApplyRecord(record2, actor2);
            EntitySpawnFactory.ApplyRecord(record4, actor4);
            Assert.Equal(new[] { 129, 0, 0, 0, 0, program }, actor2.ProgramIndexes);
            Assert.Equal(new[] { 0, 0, 0, 0, 0, program }, actor4.ProgramIndexes);
            scene.SpawnedEntities = [scene.Player, actor2, actor4];
            actor2.TargetDirection = 11;
            actor4.TargetDirection = 19;
            actor2.TargetAnimationId = 7;
            actor2.Flags |= EntityFlags.Gravity;
            var origin = (actor2.PosX, actor2.PosY);
            int raisedZ = actor2.PosZ + (4 << 16);
            var otherPose = (actor4.PosX, actor4.PosY, actor4.PosZ, actor4.TargetAnimationId, actor4.Flags);
            var loadTrace = new List<(int Slot, int Opcode, int Z, uint Animation, bool Gravity)>();
            scene.Runner.TraceSink = step =>
            {
                loadTrace.Add((step.ProgramSlot, step.Opcode, actor2.PosZ, actor2.TargetAnimationId,
                    (actor2.Flags & EntityFlags.Gravity) != 0));
                Assert.Equal(otherPose, (actor4.PosX, actor4.PosY, actor4.PosZ, actor4.TargetAnimationId, actor4.Flags));
            };
            scene.Step(actor2);
            scene.Step(actor4);
            scene.Runner.TraceSink = scene.Trace.Add;

            Assert.Equal(new[]
            {
                (A, 0x65, raisedZ, 7u, true),
                (A, 0x1a, raisedZ, 13u, true),
                (A, 0x17, raisedZ, 13u, false),
                (A, 0xff, raisedZ, 13u, false),
            }, loadTrace);
            Assert.Equal(EntityStatus.Normal, actor2.Status);
            Assert.Equal(EntityStatus.Normal, actor4.Status);
            Assert.Equal(origin, (actor2.PosX, actor2.PosY));
            Assert.Equal((11u, 19u), (actor2.TargetDirection, actor4.TargetDirection));
            Assert.Empty(scene.Attempts);
            Assert.Empty(scene.Opens);
            Assert.Equal(OtherControl, scene.GameState.PlayerControlFlags);
        }
    }

    private static void CompareExported(int map, int record, int program, int node, int mode, bool faceHero = true,
        bool shared = false, (int Program, uint Animation)? onLoad = null)
    {
        var root = DialogueTestAssets.FindExportRoot();
        Compare(() =>
        {
            var (document, asset) = DialogueTestAssets.LoadExportedMap(root, map);
            int entry = document.EventCodesFTable[program & 0x7f];
            var body = ImmediateBody(node, mode, faceHero, shared);
            Assert.Equal(body, document.Codes[entry..(entry + body.Length)]);
            var sharedAsset = shared ? DialogueTestAssets.LoadFromDisk(Path.Combine(root, "Dialogues", "Shared.dialogue")) : null;
            return (document, asset, sharedAsset);
        }, record, program, shared ? $"Shared_S{node:000}" : $"M{map}_S{node:000}", mode, faceHero, synthetic: false, shared, onLoad);
    }

    [Theory]
    [InlineData(206, 1, 130)]
    [InlineData(220, 1, 130)]
    [InlineData(220, 2, 131)]
    [InlineData(221, 0, 132)]
    [InlineData(221, 1, 129)]
    [InlineData(221, 3, 131)]
    [InlineData(227, 0, 129)]
    [InlineData(229, 3, 132)]
    [InlineData(230, 0, 129)]
    [InlineData(230, 1, 130)]
    [InlineData(230, 2, 131)]
    [InlineData(230, 3, 132)]
    [InlineData(230, 4, 133)]
    [InlineData(230, 5, 134)]
    [InlineData(231, 1, 130)]
    [InlineData(236, 1, 130)]
    [InlineData(241, 0, 129)]
    [InlineData(241, 3, 132)]
    [InlineData(241, 4, 133)]
    [InlineData(242, 0, 129)]
    [InlineData(242, 1, 130)]
    [InlineData(249, 0, 129)]
    [InlineData(249, 1, 130)]
    [InlineData(261, 3, 132)]
    [InlineData(265, 1, 130)]
    [InlineData(267, 0, 129)]
    [InlineData(358, 0, 130)]
    [InlineData(84, 47, 175)]
    [InlineData(411, 47, 175)]
    [InlineData(422, 1, 129)]
    [InlineData(423, 27, 155)]
    [InlineData(169, 1, 130)]
    [InlineData(169, 2, 131)]
    [InlineData(176, 2, 131)]
    [InlineData(176, 3, 132)]
    [InlineData(177, 0, 129)]
    [InlineData(178, 3, 132)]
    [InlineData(181, 0, 129)]
    [InlineData(181, 1, 130)]
    [InlineData(184, 0, 129)]
    [InlineData(199, 1, 130)]
    [InlineData(213, 1, 130)]
    [InlineData(227, 1, 130)]
    [InlineData(238, 0, 130)]
    [InlineData(238, 1, 129)]
    [InlineData(389, 15, 143)]
    public void ExportedEntryOutsidePortStaysInterpreted(int map, int record, int program)
    {
        var (document, asset) = DialogueTestAssets.LoadExportedMap(DialogueTestAssets.FindExportRoot(), map);
        var scene = new Scene(true, record, program, document, asset);
        scene.Dialogue.IsOpen = true;
        scene.Interact();

        Assert.NotEmpty(scene.Trace);
        Assert.Equal(document.EventCodesFTable[program & 0x7f], scene.Trace[0].CodeIndex);
        Assert.All(scene.Trace, step => Assert.Equal(F, step.ProgramSlot));
        Assert.Empty(scene.Opens);
    }

    [Theory]
    [InlineData(10, 116, 150, 70)]
    [InlineData(242, 4, 131, 9)]
    [InlineData(331, 116, 150, 70)]
    [InlineData(358, 12, 131, 9)]
    public void ExportedEntryOutsideSharedMenuPortStaysInterpreted(int map, int record, int program, int operand)
    {
        var root = DialogueTestAssets.FindExportRoot();
        var (document, asset) = DialogueTestAssets.LoadExportedMap(root, map);
        var sharedAsset = DialogueTestAssets.LoadFromDisk(Path.Combine(root, "Dialogues", "Shared.dialogue"));
        int entry = document.EventCodesFTable[program & 0x7f];
        Assert.Equal(ImmediateBody(operand, mode: 0, faceHero: false, shared: true), document.Codes[entry..(entry + 4)]);
        var scene = new Scene(true, record, program, document, asset, sharedAsset: sharedAsset);
        scene.Dialogue.IsOpen = true;
        scene.Interact();

        var step = Assert.Single(scene.Trace);
        Assert.Equal((F, entry, 0), (step.ProgramSlot, step.CodeIndex, step.Size));
        Assert.Single(scene.Attempts);
        Assert.Empty(scene.Opens);
    }

    private static void Compare(Func<(EventProgramDocument Document, DialogueAsset MapAsset, DialogueAsset? SharedAsset)> load,
        int record, int program, string title, int mode, bool faceHero, bool synthetic, bool shared,
        (int Program, uint Animation)? onLoad = null, Action<Scene>? initializeVisit = null)
    {
        var director = DialogueDirector.Instance;
        uint openedBit = mode == 0 ? Menu : Box;
        uint busyBit = mode == 0 ? Box : Menu;
        try
        {
            Assert.Equal(Run(native: false), Run(native: true));
        }
        finally
        {
            director.ResetForTests();
        }

        Snapshot[] Run(bool native)
        {
            var (document, mapAsset, sharedAsset) = load();
            var asset = shared ? Assert.IsType<DialogueAsset>(sharedAsset) : mapAsset;
            Assert.True(global::Yarn.Program.Parser.ParseFrom(asset.ProgramBytes).Nodes.ContainsKey(title));
            Assert.True(asset.TryGetLineText($"line:{title}_p0", out _));
            director.ResetForTests();

            var scene = new Scene(native, record, program, document, mapAsset, director, sharedAsset);
            if (onLoad is null && initializeVisit is null)
            {
                return Visit(scene, document, native, leaveOpen: false);
            }

            var firstVisit = Visit(scene, document, native, leaveOpen: true);
            Assert.True(director.IsOpen);
            Assert.Equal(OtherControl | openedBit, scene.GameState.PlayerControlFlags);
            var revisit = new Scene(native, record, program, document, mapAsset, director, sharedAsset, scene.GameState);
            return [.. firstVisit, .. Visit(revisit, document, native, leaveOpen: false)];
        }

        Snapshot[] Visit(Scene scene, EventProgramDocument document, bool native, bool leaveOpen)
        {
            director.AttachToWorld(new DialogueService(), scene.GameState);
            director.InstallForMapEntry();
            Assert.False(director.IsOpen);
            Assert.Equal(OtherControl, scene.GameState.PlayerControlFlags);
            initializeVisit?.Invoke(scene);

            if (onLoad is { } initialization)
            {
                int aStart = document.EventCodesATable[initialization.Program & 0x7f];
                Assert.Equal(new[] { 0x1a, (int)initialization.Animation, 0xff }, document.Codes[aStart..(aStart + 3)]);
                scene.Actor.ProgramIndexes[A] = initialization.Program;
                scene.Actor.TargetAnimationId = 7;
                scene.Actor.Status = EntityStatus.Loaded;
                scene.Step();
                Assert.Equal(EntityStatus.Normal, scene.Actor.Status);
                Assert.Equal(initialization.Animation, scene.Actor.TargetAnimationId);
                Assert.Equal(15u, scene.Actor.TargetDirection);
                Assert.Equal(new[] { (A, aStart), (A, aStart + 2) }, scene.Trace.Select(step => (step.ProgramSlot, step.CodeIndex)));
                scene.Step();
                Assert.Empty(scene.Trace);
                Assert.Empty(scene.Attempts);
                Assert.Empty(scene.Opens);
                Assert.Equal(OtherControl, scene.GameState.PlayerControlFlags);
            }

            int fStart = document.EventCodesFTable[program & 0x7f];
            int dialoguePc = faceHero ? fStart + 1 : fStart;
            var expectedFlags = (uint[])scene.GameState.GameFlags.Clone();
            var temporary = (uint[])scene.GameState.TemporaryFlags.Clone();
            if (synthetic)
            {
                scene.Actor.ProgramIndexes[C] = program;
                scene.Step();
                Assert.Equal(TickPc, scene.Actor.EventProgramState.Parameters[1]);
            }

            director.OpenComposed("Busy", controlMode: mode == 0 ? 1 : 0);
            scene.Dialogue.IsOpen = director.IsOpen;
            var busySerial = director.OpenSerial;
            Assert.Equal(OtherControl | busyBit, scene.GameState.PlayerControlFlags);
            Interact(busy: true);
            Assert.Equal(busySerial, director.OpenSerial);
            Assert.Equal(OtherControl | busyBit, scene.GameState.PlayerControlFlags);
            Assert.Empty(scene.Opens);
            Assert.Equal(temporary, scene.GameState.TemporaryFlags);
            var refused = scene.Observe();

            scene.Close();
            scene.Step();
            Assert.Single(scene.Attempts);
            Assert.Empty(scene.Opens);
            Assert.Equal(OtherControl, scene.GameState.PlayerControlFlags);
            if (synthetic)
            {
                Assert.Equal(C, Assert.Single(scene.Trace).ProgramSlot);
                Assert.Equal(TickPc, scene.Actor.EventProgramState.Parameters[1]);
                Assert.Equal(15u, scene.Actor.TargetDirection);
            }

            var afterClose = scene.Observe();
            scene.Player.PosY = -scene.Player.PosY;
            Interact(busy: false);
            Assert.Equal(!faceHero, scene.Attempts[0].Direction == scene.Attempts[1].Direction);
            Assert.Equal((title, mode, scene.Attempts[1].Direction, OtherControl), Assert.Single(scene.Opens));
            Assert.Equal(busySerial + 1, director.OpenSerial);
            Assert.Equal(OtherControl | openedBit, scene.GameState.PlayerControlFlags);
            Assert.Equal(temporary, scene.GameState.TemporaryFlags);
            var opened = scene.Observe();

            if (leaveOpen)
            {
                return [refused, afterClose, opened];
            }

            if (mode == 0)
            {
                if (synthetic)
                {
                    Assert.Equal(TickPc, scene.Actor.EventProgramState.Parameters[1]);
                }

                scene.Close();
            }

            scene.Step();
            Assert.Equal(2, scene.Attempts.Count);
            Assert.Single(scene.Opens);
            Assert.Equal(busySerial + 1, director.OpenSerial);
            Assert.Equal(mode == 0 ? OtherControl : OtherControl | openedBit, scene.GameState.PlayerControlFlags);
            if (synthetic)
            {
                Assert.All(scene.Trace, step => Assert.Equal(C, step.ProgramSlot));
                Assert.Contains(scene.Trace, step => step.CodeIndex == TickPc + 2);
            }

            scene.Close();
            scene.Director = null;
            Interact(busy: false);
            Assert.Equal(2, scene.Attempts.Count);
            Assert.Single(scene.Opens);
            Assert.Equal(busySerial + 1, director.OpenSerial);
            Assert.Equal(OtherControl, scene.GameState.PlayerControlFlags);
            if (synthetic)
            {
                temporary[0] |= MarkerMask;
            }

            Assert.Equal(temporary, scene.GameState.TemporaryFlags);
            Assert.Equal(expectedFlags, scene.GameState.GameFlags);
            return [refused, afterClose, opened, scene.Observe()];

            void Interact(bool busy)
            {
                var previousControl = scene.GameState.PlayerControlFlags;
                var previousDirection = scene.Actor.TargetDirection;
                var previousAnimation = scene.Actor.TargetAnimationId;
                scene.Runner.SharedProgramStateForTests.Parameters[1] = PendingScratchMarker;
                scene.Runner.SharedProgramStateForTests.Result = 42;
                scene.Interact();
                Assert.Equal((0, 0, 0, 0, 5), (scene.Player.ForceX, scene.Player.ForceY, scene.Player.ForceStepX,
                    scene.Player.ForceStepY, scene.Player.ForceZ));
                Assert.Equal(busy && !faceHero ? PendingScratchMarker : 0, scene.Runner.SharedProgramStateForTests.Parameters[1]);
                Assert.Equal(42, scene.Runner.SharedProgramStateForTests.Result);
                uint facing = ScriptHelper.GetDirectionToTarget(scene.Player.PosX, scene.Player.PosY);
                Assert.Equal(faceHero ? facing : previousDirection, scene.Actor.TargetDirection);
                Assert.Equal(previousAnimation, scene.Actor.TargetAnimationId);
                if (scene.Director != null)
                {
                    Assert.Equal((scene.Actor.TargetDirection, previousControl, faceHero ? 0 : PendingScratchMarker), scene.Attempts[^1]);
                }

                if (native)
                {
                    Assert.Empty(scene.Trace);
                }
                else
                {
                    int[] steps = busy ? [dialoguePc] : [dialoguePc, dialoguePc + 3];
                    Assert.Equal(faceHero ? [fStart, .. steps] : steps, scene.Trace.Select(step => step.CodeIndex));
                    Assert.All(scene.Trace, step => Assert.Equal(F, step.ProgramSlot));
                    Assert.Equal(busy ? 0 : 3, scene.Trace[faceHero ? 1 : 0].Size);
                }
            }
        }
    }

    [Theory]
    [InlineData(197, 0, F, 129)]
    [InlineData(198, 0, F, 1)]
    [InlineData(198, 0, F, 130)]
    [InlineData(198, 6, F, 135)]
    [InlineData(205, 7, F, 136)]
    [InlineData(205, 11, F, 129)]
    [InlineData(198, 6, ScriptHelper.ProgramALoad, 129)]
    [InlineData(205, 11, ScriptHelper.ProgramALoad, 129)]
    [InlineData(198, 0, ScriptHelper.ProgramBMap, 129)]
    [InlineData(205, 4, ScriptHelper.ProgramBMap, 133)]
    [InlineData(198, 0, C, 129)]
    [InlineData(198, 0, ScriptHelper.ProgramDTouch, 129)]
    [InlineData(205, 6, ScriptHelper.ProgramEDeactivate, 135)]
    [InlineData(219, 0, F, 130)]
    [InlineData(223, 2, F, 132)]
    [InlineData(223, 4, F, 133)]
    [InlineData(223, 2, F, 3)]
    [InlineData(223, 2, C, 131)]
    [InlineData(230, 0, F, 129)]
    [InlineData(249, 1, F, 130)]
    [InlineData(273, 1, F, 129)]
    [InlineData(171, 2, F, 131)]
    [InlineData(173, 0, F, 130)]
    [InlineData(173, 0, F, 1)]
    [InlineData(173, 0, C, 129)]
    [InlineData(202, 4, F, 3)]
    [InlineData(202, 2, F, 130)]
    [InlineData(225, 1, C, 130)]
    [InlineData(262, 2, F, 130)]
    [InlineData(170, 0, F, 5)]
    [InlineData(170, 0, F, 132)]
    [InlineData(170, 1, F, 133)]
    [InlineData(170, 0, C, 133)]
    [InlineData(194, 1, F, 130)]
    [InlineData(267, 1, F, 130)]
    [InlineData(276, 3, F, 130)]
    [InlineData(294, 1, F, 2)]
    [InlineData(210, 2, F, 130)]
    [InlineData(224, 1, F, 131)]
    [InlineData(235, 1, F, 2)]
    [InlineData(246, 1, C, 130)]
    public void OtherTuplesStayInterpreted(int map, int record, int slot, int program)
    {
        var scene = new Scene(true, record, program, SyntheticDocument(map, 0), null);
        scene.Actor.ProgramIndexes[slot] = program;
        scene.Runner.RunScript(scene.Actor, slot);
        Assert.NotEmpty(scene.Trace);
        Assert.All(scene.Trace, step => Assert.Equal(slot, step.ProgramSlot));
    }

    private static int[] ImmediateBody(int node, int mode, bool faceHero, bool shared)
    {
        int[] open = [0x0d, shared ? node : 0x80 | node, mode, 0xff];
        return faceHero ? [0x27, .. open] : open;
    }

    private static EventProgramDocument SyntheticDocument(int map, int node, int mode = 1, bool faceHero = true, bool shared = false)
    {
        var end = Enumerable.Repeat(0, 9).ToArray();
        return new EventProgramDocument
        {
            MapIndex = map,
            EventCodesATable = end,
            EventCodesBTable = end,
            EventCodesCTable = Enumerable.Repeat(TickPc, 9).ToArray(),
            EventCodesDTable = end,
            EventCodesETable = end,
            EventCodesFTable = Enumerable.Repeat(InteractPc, 9).ToArray(),
            Codes = [0xff, 0x37, 1, 0xff, 0xff, 0xff, 0xff, 0xff, .. ImmediateBody(node, mode, faceHero, shared)],
        };
    }

    private sealed record Snapshot(uint Direction, uint Animation, uint Control, bool Open, int Attempts, int Opens, uint Marker, int TickPc);

    private sealed class Scene : IScriptHost, IEntityWorldContext
    {
        private readonly DialogueDirector? _productionDialogue;

        public Scene(bool native, int record, int program, EventProgramDocument document, DialogueAsset? asset,
            DialogueDirector? productionDialogue = null, DialogueAsset? sharedAsset = null, GameState? gameState = null)
        {
            _productionDialogue = productionDialogue;
            GameState = gameState ?? new GameState();
            if (gameState is null)
            {
                GameState.PlayerControlFlags = OtherControl;
                GameState.AddFlag(5, 1 << 5);
                GameState.AddFlag(0x8008, 1 << 8);
            }

            Runner = new EventProgramRunner(document, GameState, this)
            {
                ImmediateLocalDialoguesEnabled = native,
                MapDialogueAsset = asset,
                SharedDialogueAsset = sharedAsset,
                TraceSink = Trace.Add,
            };
            Actor = new EntityScriptProxy { ScriptHost = this, Status = EntityStatus.Normal, EntityRefId = record, TargetDirection = 15 };
            Actor.ProgramIndexes[F] = program;
            SpawnedEntities = [Player, Actor];
            Dialogue = new FakeDialogueDirector
            {
                OnOpenSpeaker = speaker =>
                {
                    Assert.Same(Actor, speaker);
                    Attempts.Add((Actor.TargetDirection, GameState.PlayerControlFlags, Runner.SharedProgramStateForTests.Parameters[1]));
                },
                OnOpen = (openedAsset, title, mode) =>
                {
                    Assert.Same(sharedAsset ?? asset, openedAsset);
                    Opens.Add((title, mode, Actor.TargetDirection, GameState.PlayerControlFlags));
                    if (_productionDialogue != null)
                    {
                        _productionDialogue.Open(openedAsset, title, mode);
                        Dialogue.IsOpen = _productionDialogue.IsOpen;
                    }
                },
            };
            Director = Dialogue;
        }

        public EventProgramRunner Runner { get; }
        IEventProgramRunner IScriptHost.Runner => Runner;
        public GameState GameState { get; }
        public EntityScriptProxy Actor { get; }
        public EntityScriptProxy Player { get; } = new() { IsPlayer = true, PosY = 16 << 16 };
        public EntityScriptProxy PlayerEntity => Player;
        public EntityScriptProxy? ActiveCollisionEntity { get; set; }
        public EntityScriptProxy? EntityFollowedByCamera { get; set; }
        public HeroController? PlayerController => null;
        public NavigationGrid2D? NavigationGrid => null;
        public IReadOnlyList<EntityScriptProxy> SpawnedEntities { get; set; }
        public IReadOnlyList<EntityScriptProxy> Collidables => [];
        public FakeDialogueDirector Dialogue { get; }
        public IDialogueDirector? Director { get; set; }
        IDialogueDirector? IEntityWorldContext.DialogueDirector => Director;
        public List<(uint Direction, uint Control, int ScratchMarker)> Attempts { get; } = [];
        public List<(string? Node, int Mode, uint Direction, uint Control)> Opens { get; } = [];
        public List<EventTraceRecord> Trace { get; } = [];

        public Snapshot Observe() => new(Actor.TargetDirection, Actor.TargetAnimationId, GameState.PlayerControlFlags, Dialogue.IsOpen,
            Attempts.Count, Opens.Count, GameState.GetFlag(Marker), Actor.EventProgramState.CodeIndex);

        public void Close()
        {
            _productionDialogue?.NotifyPresenterClosed();
            Dialogue.IsOpen = false;
        }

        public void Interact()
        {
            Player.ForceX = 1;
            Player.ForceY = 2;
            Player.ForceStepX = 3;
            Player.ForceStepY = 4;
            Player.ForceZ = 5;
            ActiveCollisionEntity = Actor;
            Step();
            Assert.Null(ActiveCollisionEntity);
            Assert.Equal(F, Actor.MapEventProgramId);
        }

        public void Step(EntityScriptProxy? actor = null)
        {
            Trace.Clear();
            (actor ?? Actor).TickPrograms();
        }

        public int LogicTicksThisFrame(float elapsedTime) => 1;
        public EntityScriptProxy? SpawnEntityByRecordId(EntityScriptProxy entity, int record) => throw new NotSupportedException();
        public void SetForcedCameraLookAt(int x, int y, int z) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity) => throw new NotSupportedException();
        public void DestroyEntity(EntityScriptProxy entity, int effectId) => throw new NotSupportedException();
    }
}
