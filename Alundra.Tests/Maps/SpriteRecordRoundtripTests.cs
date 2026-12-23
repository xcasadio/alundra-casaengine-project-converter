using System.IO;
using System.Security.Cryptography;
using Alundra.Audio;
using Alundra.Entities;
using Alundra.Entities.Spawning;
using AlundraPrefabInspector;
using CasaEngine.Engine.Geometry;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Assets.TileMap;
using CasaEngine.Framework.Configuration.Project;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using Xunit;
using Xunit.Abstractions;
using BodyBox = AlundraPrefabInspector.SpriteRecordDocument.BodyBox;

namespace Alundra.Tests.Maps;

public sealed class SpriteRecordRoundtripTests(ITestOutputHelper output)
{
    private const string ExportVariable = "ALUNDRA_PREFAB_REFERENCE";
    private const string Companion = @"Data\sprite-records.json";
    private const string ChestKey = "c54fd151-9651-539d-af84-a22024a10e44";
    private const string OrcKey = "a135a585-ba4d-5807-82b2-dc1b663f2d38";
    private const string SyntheticRecord = "{\"OffsetX\":-12, \"OffsetY\":-8,\"OffsetZ\":0,\"SizeX\":24,\"SizeY\":16,\"SizeZ\":16,"
        + "\"Unknown\":{\"text\":\"\\u00e9\",\"SizeX\":24,\"value\":1e2},\"AnimSets\":["
        + "{\"Anim\":2,\"Acceleration\":32,\"Sfx\":51},{\"Anim\":4,\"Acceleration\":0,\"Sfx\":51}]}";

    [PrefabExportFact]
    public void Logical_box_and_cue_survive_authoring_regeneration_and_spawn_in_two_unchanged_maps()
    {
        var source = Path.GetFullPath(Environment.GetEnvironmentVariable(ExportVariable)!);
        var root = Directory.CreateTempSubdirectory("alundra-sprite-roundtrip-");
        var originalHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var catalog = Read(Copy("AssetInfos.json"))["asset_infos"]!.Cast<JObject>().Select(node =>
            {
                var asset = new AssetInfo();
                asset.Load(node);
                return asset;
            }).ToDictionary(asset => asset.Id);
            var headers = Copy(Companion);
            Copy(@"Sounds\sfx-manifest.json");
            Copy(@"Maps\sound-group-index.json");
            var groups = new SoundGroupIndexTable(root.FullName);
            var sounds = new SfxBank(root.FullName);
            var manager = new AssetContentManager
            {
                RuntimeContext = new EngineRuntimeContext(new ProjectSettings(), root.FullName, id => catalog.GetValueOrDefault(id)!),
            };
            manager.RegisterAssetLoader(typeof(TileMapData), new AssetLoader<TileMapData>());
            manager.RegisterAssetLoader(typeof(Entity), new AssetLoader<Entity>());
            manager.RegisterAssetLoader(typeof(Animation2dData), new AssetLoader<Animation2dData>());

            var maps = new[]
            {
                LoadMap(18, "Overworld 4,1-18", "e84d1286-00f3-57e9-9fb7-07a0230dc10e"),
                LoadMap(19, "Overworld 4,2-19", "c8b1d841-0cd6-50de-a853-9208d95da1d3"),
            };
            var chest = LoadBank(ChestKey, 10, 31, 2, "3dff34c0-14aa-561e-9714-222ccaf29081", "b90e3b0a-1c98-5007-9b86-3bddd05b8947");
            var orc = LoadBank(OrcKey, 19, 33, 3, "451ca715-545f-5567-858b-5d05707260a7", "76f537ee-8fd0-5407-9756-5c03b21236e7");
            foreach (var cue in new[] { 29, 30, 51, 52 })
            {
                Assert.True(sounds.TryResolve(cue, 21, out var resolution));
                Copy(catalog[Assert.Single(resolution.Tones).AssetId].FileName);
            }
            var before = new SpriteRecordCatalog(root.FullName);
            var chestInstances = Spawn(chest, before);
            var orcInstances = Spawn(orc, before);
            var chestBox = new BodyBox(-12, -8, 0, 24, 16, 16);
            var orcBox = new BodyBox(-10, -7, 0, 20, 14, 32);
            var chestEdited = chestBox with { X = -13, Width = 25 };
            var orcEdited = orcBox with { Y = -8, Width = 21, Height = 15 };
            Assert.Contains($"alundra_30\t{ChestKey}", RunCli(0, "list", root.FullName));
            var chestInspection = RunCli(0, "inspect", root.FullName, "alundra_30", "2", "18,19");
            Assert.Contains("Native fixture (read-only): Box", chestInspection);
            Assert.Contains("Native capsule (read-only): radius=8", chestInspection);
            Assert.Contains("down: Chain -> 1", chestInspection);
            Assert.Contains("sfx_0051.wav", chestInspection);
            var fingerprint = Fingerprint(chestInspection, "Companion");
            var overrides = Fingerprint(chestInspection, "Overrides");
            Assert.Equal(originalHashes[Companion], fingerprint);
            Assert.Equal("missing", overrides);
            var authorPath = Path.Combine(root.FullName, PrefabOverrides.RelativePath);
            Assert.Contains("nothing written", Edit(0, ChestKey, "2", fingerprint, overrides, "--sfx", "51", "--save"));
            Assert.False(File.Exists(authorPath));
            Assert.Contains("explicit --save", Edit(1, ChestKey, "2", fingerprint, overrides, "--sfx", "52"));
            Assert.Contains("valid sound group", RunCli(1, "edit", root.FullName, ChestKey, "2", "99999",
                "--expect", fingerprint, "--expect-overrides", overrides, "--sfx", "52", "--save"));
            Assert.Contains("unsigned byte", Edit(1, ChestKey, "2", fingerprint, overrides, "--sfx", "256", "--save"));
            Assert.Equal(originalHashes[Companion], Hash(headers));
            Assert.Contains("Saved Authoring", Edit(0, ChestKey, "2", fingerprint, overrides, "--box", "-13,-8,0,25,16,16", "--sfx", "52", "--save"));
            var chestSave = Hash(authorPath);
            Assert.Equal(fingerprint, Hash(headers));
            Assert.Contains("prefab overrides have changed since inspection", Edit(1, OrcKey, "3", fingerprint, overrides, "--sfx", "30", "--save"));
            Assert.Equal(chestSave, Hash(authorPath));
            var pendingChest = RunCli(0, "inspect", root.FullName, ChestKey, "2", "18,19");
            Assert.Contains("Showing authored values", pendingChest);
            Assert.Contains("sfx_0052.wav", pendingChest);
            Assert.Contains("nothing written", Edit(0, ChestKey, "2", fingerprint, chestSave, "--sfx", "52", "--save"));
            Assert.Equal(chestSave, Hash(authorPath));
            Assert.Equal(fingerprint, Hash(headers));
            var orcInspection = RunCli(0, "inspect", root.FullName, OrcKey, "3", "18,19");
            Assert.Contains("down: Hold", orcInspection);
            Assert.Contains("3 collision key(s)", orcInspection);
            Assert.Contains("sfx_0029.wav", orcInspection);
            Assert.Contains("Updated Data/sprite-records.json", Edit(0, OrcKey, "3", Fingerprint(orcInspection, "Companion"),
                Fingerprint(orcInspection, "Overrides"), "--box", "-10,-8,0,21,15,32", "--sfx", "30", "--save", "--apply-companion"));
            var authoredBytes = File.ReadAllBytes(authorPath);
            var previewBytes = File.ReadAllBytes(headers);
            PrefabOverrides.WriteGenerated(root.FullName, headers, File.ReadAllText(Path.Combine(source, Companion)));
            Assert.Equal(authoredBytes, File.ReadAllBytes(authorPath));
            Assert.Equal(previewBytes, File.ReadAllBytes(headers));

            var reopened = new SpriteRecordDocument(headers);
            Assert.Equal(new SpriteRecordDocument.Selection(chestEdited, 52, 64), reopened.Read(chest.Id, 2));
            Assert.Equal(new SpriteRecordDocument.Selection(orcEdited, 30, 0), reopened.Read(orc.Id, 3));
            var expected = Read(Path.Combine(source, Companion));
            expected[ChestKey]!["OffsetX"] = -13;
            expected[ChestKey]!["SizeX"] = 25;
            expected[OrcKey]!["OffsetY"] = -8;
            expected[OrcKey]!["SizeX"] = 21;
            expected[OrcKey]!["SizeY"] = 15;
            expected[ChestKey]!["AnimSets"]!.Single(set => (int)set["Anim"]! == 2)["Sfx"] = 52;
            expected[OrcKey]!["AnimSets"]!.Single(set => (int)set["Anim"]! == 3)["Sfx"] = 30;
            Assert.True(JToken.DeepEquals(expected, Read(headers)), "Only the seven intended scalars may change.");

            var after = new SpriteRecordCatalog(root.FullName);
            CheckBank(chest, chestInstances, Spawn(chest, after), chestBox, chestEdited, 8, 16, 51, 52,
                "7f4dcb89-4040-5721-8653-d5cc6aa03d2f", "f4fddbd7-f17f-5ba9-bbc9-5aba5aba7948", 0);
            CheckBank(orc, orcInstances, Spawn(orc, after), orcBox, orcEdited, 7, 32, 29, 30,
                "92ad9323-f83a-5d95-b684-1219fe9e2db7", "5599204a-de2b-50bf-acda-5a0b9a060a79", 1);
            foreach (var (relative, hash) in originalHashes)
            {
                Assert.Equal(hash, Hash(Path.Combine(source, relative)));
                if (relative != Companion)
                    Assert.Equal(hash, Hash(Path.Combine(root.FullName, relative)));
            }
            Assert.Equal(originalHashes.Count + 1, Directory.GetFiles(root.FullName, "*", SearchOption.AllDirectories).Length);

            string Edit(int exitCode, string prefab, string anim, string hash, string authorHash, params string[] options)
                => RunCli(exitCode, ["edit", root.FullName, prefab, anim, "18,19", "--expect", hash, "--expect-overrides", authorHash, ..options]);

            static string Fingerprint(string inspection, string kind)
            {
                var label = $"{kind} SHA256: ";
                return inspection.Split(Environment.NewLine).Single(line => line.StartsWith(label, StringComparison.Ordinal))[label.Length..];
            }

            TileMapData LoadMap(int number, string name, string tileMapKey)
            {
                var directory = Path.Combine("Maps", "Overworld", name);
                var world = Read(Copy(Path.Combine(directory, name + ".world")));
                var reference = new EntityReference();
                reference.Load(world["entity_references"]!.Cast<JObject>().Single(node => (string?)node["entity"]?["name"] == "tileMap"));
                reference.Load(manager);
                var tileMapId = Guid.Parse(tileMapKey);
                Assert.Equal(tileMapId, Assert.IsType<TileMapComponent>(reference.Entity.RootComponent).TileMapDataAssetId);
                Copy(Path.Combine(directory, "tilemap", name + ".tmj"));
                Copy(catalog[tileMapId].FileName);
                Assert.True(groups.TryGetGroup(number, out var group));
                Assert.Equal(21, group);
                return manager.LoadCopy<TileMapData>(tileMapId);
            }

            Bank LoadBank(string key, int object18, int object19, uint animation, string idleKey, string cueClipKey)
            {
                var id = Guid.Parse(key);
                Copy(catalog[id].FileName);
                var entity = manager.LoadCopy<Entity>(id);
                Assert.Equal(id, entity.Id);
                foreach (var clip in entity.GetComponent<AnimatedSpriteComponent>().AnimationAssetIds)
                    Copy(catalog[clip].FileName);
                var idle = Guid.Parse(idleKey);
                var cue = Guid.Parse(cueClipKey);
                return new Bank(id, [object18, object19], animation, idle, cue);
            }

            Entity[] Spawn(Bank bank, SpriteRecordCatalog records) => maps.Select((map, index) =>
            {
                var record = map.ObjectLayers.Single(layer => layer.Name == "Entities").Objects.Single(obj => obj.Id == bank.Objects[index]);
                Assert.True(EntitySpawnFactory.TryGetPrefabAssetId(record, out var linkedId));
                Assert.Equal(bank.Id, linkedId);
                Assert.True(EntitySpawnFactory.ShouldSpawnRecord(record, false, 24, 29, out var reason), reason);
                return EntitySpawnFactory.CreateEntityFromRecord(record, manager.LoadCopy<Entity>, records, tileMapData: map);
            }).ToArray();

            void CheckBank(Bank bank, Entity[] initial, Entity[] current, BodyBox originalBox, BodyBox editedBox,
                float radius, float height, int oldSfx, int newSfx, string oldTone, string newTone, int idleCollisions)
            {
                for (var index = 0; index < current.Length; index++)
                {
                    var oldEntity = initial[index];
                    var newEntity = current[index];
                    Assert.NotSame(oldEntity, newEntity);
                    var oldProxy = Assert.IsType<EntityScriptProxy>(oldEntity.GameplayProxy);
                    var newProxy = Assert.IsType<EntityScriptProxy>(newEntity.GameplayProxy);
                    CheckBox(oldProxy, originalBox);
                    CheckBox(newProxy, editedBox);
                    Assert.Equal(oldProxy.EntityRefId, newProxy.EntityRefId);
                    Assert.Equal(oldProxy.ContentsGameFlag, newProxy.ContentsGameFlag);
                    Assert.Equal(oldEntity.RootComponent.LocalTransform.Position, newEntity.RootComponent.LocalTransform.Position);
                    var oldFixture = Assert.Single(oldEntity.GetComponent<CollisionComponent>().Fixtures);
                    var newFixture = Assert.Single(newEntity.GetComponent<CollisionComponent>().Fixtures);
                    var shape = Assert.IsType<Box>(newFixture.Shape);
                    Assert.Equal(oldFixture.Shape.Id, shape.Id);
                    Assert.Equal(new Vector3(originalBox.Width, originalBox.Height, originalBox.Depth), shape.Size);
                    Assert.Equal(oldFixture.LocalPosition, newFixture.LocalPosition);
                    Assert.Equal(oldFixture.LocalRotation, newFixture.LocalRotation);
                    var controller = newEntity.GetComponent<CharacterControllerComponent>();
                    Assert.Equal(radius, controller.Settings.Radius);
                    Assert.Equal(height, controller.Settings.Height);
                    var clips = newEntity.GetComponent<AnimatedSpriteComponent>().AnimationAssetIds;
                    Assert.Equal(oldEntity.GetComponent<AnimatedSpriteComponent>().AnimationAssetIds.ToArray(), clips.ToArray());
                    Assert.Contains(bank.IdleClip, clips);
                    Assert.Contains(bank.CueClip, clips);
                    CheckSound(oldProxy, bank.Animation, oldSfx, oldTone);
                    CheckSound(newProxy, bank.Animation, newSfx, newTone);
                }
                Assert.NotEqual(current[0].RootComponent.LocalTransform.Position, current[1].RootComponent.LocalTransform.Position);
                var idle = manager.LoadCopy<Animation2dData>(bank.IdleClip);
                var cue = manager.LoadCopy<Animation2dData>(bank.CueClip);
                Assert.Equal(bank.IdleClip, idle.Id);
                Assert.Equal(bank.CueClip, cue.Id);
                Assert.Equal(AnimationType.Loop, idle.AnimationType);
                Assert.Equal(AnimationType.Once, cue.AnimationType);
                Assert.Equal(idleCollisions, idle.CollisionKeyframes.Count);
                if (idleCollisions != 0)
                    Assert.Equal(21f, Assert.IsType<Box>(Assert.Single(Assert.Single(idle.CollisionKeyframes).Fixtures).Shape).Size.X);
                output.WriteLine($"{bank.Id}: maps 18/{bank.Objects[0]} and 19/{bank.Objects[1]}, logical X {originalBox.Width} -> {editedBox.Width}; fixture X {originalBox.Width}, capsule {radius}/{height}, SFX {oldSfx} -> {newSfx}.");
            }

            void CheckSound(EntityScriptProxy proxy, uint animation, int expectedSfx, string expectedTone)
            {
                Assert.Equal(expectedSfx, proxy.AnimationSoundOf(animation));
                Assert.True(sounds.TryResolve(expectedSfx, 21, out var resolution));
                var tone = Assert.Single(resolution.Tones);
                Assert.Equal(expectedSfx, resolution.ResolvedId);
                Assert.Equal(Guid.Parse(expectedTone), tone.AssetId);
                Assert.Equal($"sfx_{expectedSfx:D4}.wav", tone.File);
                Assert.Equal(tone.File, Path.GetFileName(catalog[tone.AssetId].FileName));
            }

            string Copy(string relative)
            {
                var destination = Path.Combine(root.FullName, relative);
                if (originalHashes.ContainsKey(relative))
                    return destination;
                var path = Path.Combine(source, relative);
                originalHashes.Add(relative, Hash(path));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(path, destination);
                return destination;
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("\"OffsetX\":-12", "\"OffsetX\":-13", "Box")]
    [InlineData("\"Sfx\":51", "\"Sfx\":52", "Sfx")]
    [InlineData("\"Acceleration\":32", "\"Acceleration\":0", "Acceleration")]
    [InlineData("\"Anim\":2", "\"Anim\":3", "Unknown Anim")]
    public void Conflicts_do_not_publish_any_changes(string original, string changed, string field)
    {
        WithCompanion(Synthetic(), path =>
        {
            var root = Directory.GetParent(Path.GetDirectoryName(path)!)!.FullName;
            var prefab = Guid.Parse(ChestKey);
            var stock = new SpriteRecordDocument(path).Read(prefab, 2);
            var overrides = PrefabOverrides.Open(root);
            overrides.Save(overrides.Edit(prefab, 2, stock, stock.Box with { X = -13 }, 52));
            var authorPath = Path.Combine(root, PrefabOverrides.RelativePath);
            var authored = File.ReadAllBytes(authorPath);
            var before = File.ReadAllBytes(path);
            var drifted = Synthetic(SyntheticRecord.Replace(original, changed, StringComparison.Ordinal));

            var failure = Assert.Throws<PrefabOverrideException>(() => PrefabOverrides.WriteGenerated(root, path, drifted));
            Assert.Contains($"Conflict for prefab {prefab}, Anim 2", failure.Message);
            Assert.Contains(field, failure.Message);
            Assert.Equal(authored, File.ReadAllBytes(authorPath));
            Assert.Equal(before, File.ReadAllBytes(path));
        });
    }

    [Fact]
    public void Edits_on_another_animation_share_the_box_without_touching_its_sound()
    {
        WithCompanion(Synthetic(), path =>
        {
            var prefab = Guid.Parse(ChestKey);
            var root = Directory.GetParent(Path.GetDirectoryName(path)!)!.FullName;
            var baseDocument = new SpriteRecordDocument(path);
            var stock = baseDocument.Read(prefab, 2);
            var overrides = PrefabOverrides.Open(root);
            overrides.Save(overrides.Edit(prefab, 2, stock, stock.Box with { X = -13 }, 52));
            overrides = PrefabOverrides.Open(root);
            overrides.Save(overrides.Edit(prefab, 4, baseDocument.Read(prefab, 4), stock.Box with { X = -14 }, null));
            PrefabOverrides.WriteGenerated(root, path, Synthetic());
            var actual = new SpriteRecordDocument(path);
            Assert.Equal(stock with { Box = stock.Box with { X = -14 }, Sfx = 52 }, actual.Read(prefab, 2));
            Assert.Equal(new SpriteRecordDocument.Selection(stock.Box with { X = -14 }, 51, 0), actual.Read(prefab, 4));
        });
    }

    [Fact]
    public void A_cue_can_be_overridden_without_creating_a_body_box()
    {
        var source = Synthetic(SyntheticRecord.Replace("\"SizeZ\":16", "\"SizeZ\":0", StringComparison.Ordinal));
        WithCompanion(source, path =>
        {
            var root = Directory.GetParent(Path.GetDirectoryName(path)!)!.FullName;
            var prefab = Guid.Parse(ChestKey);
            var stock = new SpriteRecordDocument(path).Read(prefab, 2);
            var overrides = PrefabOverrides.Open(root);
            overrides.Save(overrides.Edit(prefab, 2, stock, null, 52));
            PrefabOverrides.WriteGenerated(root, path, source);
            Assert.Equal(stock with { Sfx = 52 }, new SpriteRecordDocument(path).Read(prefab, 2));
        });
    }

    [Fact]
    public void Empty_author_file_preserves_generated_bytes_and_incomplete_original_is_rejected()
    {
        WithCompanion(Synthetic(), path =>
        {
            var root = Directory.GetParent(Path.GetDirectoryName(path)!)!.FullName;
            var before = File.ReadAllBytes(path);
            var authoring = Path.Combine(root, PrefabOverrides.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(authoring)!);
            File.WriteAllText(authoring, """{"Version":1,"Overrides":[]}""");
            PrefabOverrides.WriteGenerated(root, path, Synthetic());
            Assert.Equal(before, File.ReadAllBytes(path));
            File.WriteAllText(authoring, $$$"""
                {"Version":1,"Overrides":[{"PrefabId":"{{{ChestKey}}}","Anim":2,"Box":{
                  "Original":{"X":-12,"Y":-8,"Width":24,"Height":16,"Depth":16},
                  "Value":{"X":-13,"Y":-8,"Z":0,"Width":24,"Height":16,"Depth":16}
                }}]}
                """);
            Assert.Throws<PrefabOverrideException>(() => PrefabOverrides.WriteGenerated(root, path, Synthetic()));
            Assert.Equal(before, File.ReadAllBytes(path));
        });
    }

    [Fact]
    public void Save_replaces_only_the_selected_integer_literals_and_does_not_change_extension()
    {
        WithCompanion(Synthetic(), path =>
        {
            var original = File.ReadAllBytes(path);
            var bank = Guid.Parse(ChestKey);
            var draft = new SpriteRecordDocument(path);
            var before = draft.Read(bank, 2);
            draft.Stage(bank, 2, before.Box, before.Sfx);
            Assert.False(draft.Save());
            Assert.Equal(original, File.ReadAllBytes(path));
            var newBox = new BodyBox(-13, -9, 1, 25, 17, 18);
            draft.Stage(bank, 2, newBox, 0);
            Assert.Equal(original, File.ReadAllBytes(path));
            Assert.True(draft.Save());
            var after = new SpriteRecordDocument(path);
            Assert.Equal(new SpriteRecordDocument.Selection(newBox, 0, 32), after.Read(bank, 2));
            Assert.Equal(51, after.Read(bank, 4).Sfx);
            var expected = SyntheticRecord.Replace("\"OffsetX\":-12, \"OffsetY\":-8,\"OffsetZ\":0,\"SizeX\":24,\"SizeY\":16,\"SizeZ\":16",
                                                   "\"OffsetX\":-13, \"OffsetY\":-9,\"OffsetZ\":1,\"SizeX\":25,\"SizeY\":17,\"SizeZ\":18", StringComparison.Ordinal)
                .Replace("\"Acceleration\":32,\"Sfx\":51", "\"Acceleration\":32,\"Sfx\":0", StringComparison.Ordinal);
            Assert.Equal(System.Text.Encoding.UTF8.GetBytes(Synthetic(expected)), File.ReadAllBytes(path));
            var proxy = new EntityScriptProxy { AnimSetsByAnim = LoadRecord(path, bank).AnimSets };
            Assert.Equal(256, proxy.AnimationSoundOf(2));
        });
    }

    [Theory]
    [InlineData("\"OffsetX\":-12", "\"OffsetX\":-12.5")]
    [InlineData("\"SizeX\":24,", "\"SizeX\":0,")]
    [InlineData("\"SizeX\":24,", "\"SizeX\":24,\"SizeX\":99,")]
    [InlineData("\"SizeX\":24,", "")]
    [InlineData("\"Sfx\":51", "\"Sfx\":256")]
    [InlineData("\"Anim\":4", "\"Anim\":2")]
    [InlineData("\"Anim\":2", "\"Anim\":3")]
    public void Invalid_or_ambiguous_source_data_is_not_written(string oldValue, string newValue)
    {
        WithCompanion(Synthetic(SyntheticRecord.Replace(oldValue, newValue, StringComparison.Ordinal)), path =>
        {
            var bytes = File.ReadAllBytes(path);
            var draft = new SpriteRecordDocument(path);
            Assert.Throws<InvalidDataException>(() => draft.Stage(Guid.Parse(ChestKey), 2, new BodyBox(-12, -8, 0, 25, 16, 16), 52));
            Assert.False(draft.Save());
            Assert.Equal(bytes, File.ReadAllBytes(path));
        });
    }

    [Fact]
    public void Ambiguous_guid_keys_are_rejected_even_when_their_casing_differs()
    {
        var json = $"{{\"{ChestKey}\":{SyntheticRecord},\"{ChestKey.ToUpperInvariant()}\":{SyntheticRecord}}}";
        WithCompanion(json, path =>
        {
            var bytes = File.ReadAllBytes(path);
            Assert.Throws<InvalidDataException>(() => new SpriteRecordDocument(path));
            Assert.Equal(bytes, File.ReadAllBytes(path));
        });
    }

    [Fact]
    public void Ambiguous_animation_directions_are_rejected()
    {
        var record = SyntheticRecord.Replace("\"AnimSets\"",
            "\"IdsvAnimDirs\":[{\"Anim\":2,\"Direction\":0,\"End\":\"Loop\"},{\"Anim\":2,\"Direction\":0,\"End\":\"Hold\"}],\"AnimSets\"",
            StringComparison.Ordinal);
        WithCompanion(Synthetic(record), path =>
            Assert.Throws<InvalidDataException>(() => new SpriteRecordDocument(path).Directions(Guid.Parse(ChestKey), 2)));
    }

    [Fact]
    public void Cue_preview_agrees_with_runtime_redirection_and_rejects_bad_groups_or_cycles()
    {
        WithCompanion(Synthetic(), path =>
        {
            var root = Directory.GetParent(Path.GetDirectoryName(path)!)!.FullName;
            Write("AssetInfos.json", """
                {"asset_infos":[{"id":"f4fddbd7-f17f-5ba9-bbc9-5aba5aba7948","name":"cue","file_name":"Sounds\\cue.wav"}]}
                """);
            Write("Maps/sound-group-index.json", """{"18":21,"19":22,"20":-1,"21":999}""");
            Write("Sounds/cue.wav", "");
            Write("Sounds/sfx-manifest.json", """
                [
                  {"id":51,"vab_id":22,"ref_sfx_id":52},
                  {"id":52,"vab_id":21,"ref_sfx_id":0,"tones":[{"asset_id":"f4fddbd7-f17f-5ba9-bbc9-5aba5aba7948","file":"cue.wav"}]},
                  {"id":53,"vab_id":22,"ref_sfx_id":54},
                  {"id":54,"vab_id":22,"ref_sfx_id":53}
                ]
                """);
            var project = new ExportProject(root);
            Assert.True(new SfxBank(root).TryResolve(51, 21, out var resolution));
            Assert.Equal(52, resolution.ResolvedId);
            var links = project.AudioFor([18]);
            Assert.Contains("SFX 51 -> 52", Assert.Single(links.Resolve(51)));
            Assert.Throws<InvalidDataException>(() => project.AudioFor([18, 19]).Resolve(51));
            Assert.Throws<InvalidDataException>(() => project.AudioFor([20]));
            Assert.Throws<InvalidDataException>(() => project.AudioFor([21]).Resolve(0));
            Assert.Throws<InvalidDataException>(() => links.Resolve(53));
            Assert.Contains("no cue", Assert.Single(links.Resolve(0)));

            void Write(string relative, string data)
            {
                var file = Path.Combine(root, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, data);
            }
        });
    }

    [Theory]
    [InlineData(0, 51)]
    [InlineData(32768, 51)]
    [InlineData(24, -1)]
    [InlineData(24, 256)]
    public void Invalid_edits_are_rejected_before_staging(int width, int sfx)
    {
        WithCompanion(Synthetic(), path =>
        {
            var bytes = File.ReadAllBytes(path);
            var draft = new SpriteRecordDocument(path);
            Assert.Throws<InvalidDataException>(() => draft.Stage(Guid.Parse(ChestKey), 2, new BodyBox(-13, -8, 0, width, 16, 16), sfx));
            Assert.False(draft.Save());
            Assert.Equal(bytes, File.ReadAllBytes(path));
        });
    }

    [Fact]
    public void Save_refuses_to_replace_a_file_changed_since_opening()
    {
        WithCompanion(Synthetic(), path =>
        {
            var draft = new SpriteRecordDocument(path);
            draft.Stage(Guid.Parse(ChestKey), 2, new BodyBox(-12, -8, 0, 25, 16, 16), 52);
            File.AppendAllText(path, "\r\n");
            var changed = File.ReadAllBytes(path);
            Assert.Throws<IOException>(() => draft.Save());
            Assert.Equal(changed, File.ReadAllBytes(path));
            Assert.Single(Directory.GetFiles(Path.GetDirectoryName(path)!));
        });
    }

    private static void CheckBox(EntityScriptProxy proxy, BodyBox box)
    {
        Assert.Equal(box.X << 16, proxy.ModX);
        Assert.Equal(box.Y << 16, proxy.ModY);
        Assert.Equal(box.Z << 16, proxy.ModZ);
        Assert.Equal((box.Width << 16) - 1, proxy.Width);
        Assert.Equal((box.Height << 16) - 1, proxy.Height);
        Assert.Equal((box.Depth << 16) - 1, proxy.Depth);
    }

    private static string RunCli(int expected, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var actual = InspectorCommand.Run(args, output, error);
        Assert.True(actual == expected, $"CLI returned {actual}, expected {expected}: {error}");
        return expected == 0 ? output.ToString() : error.ToString();
    }

    private static string Synthetic(string record = SyntheticRecord) => $"{{\r\n  \"{ChestKey}\": {record},\r\n  \"{OrcKey}\": {SyntheticRecord}\r\n}}";

    private static void WithCompanion(string json, Action<string> use)
    {
        var root = Directory.CreateTempSubdirectory("alundra-sprite-probe-");
        try
        {
            var path = Path.Combine(root.FullName, Companion);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json);
            use(path);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    private static SpriteRecordHeader LoadRecord(string path, Guid bank)
    {
        var root = Directory.GetParent(Path.GetDirectoryName(path)!)!.FullName;
        Assert.True(new SpriteRecordCatalog(root).TryGet(bank, out var record));
        return record;
    }

    private static JObject Read(string path) => JObject.Parse(File.ReadAllText(path));
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    private sealed record Bank(Guid Id, int[] Objects, uint Animation, Guid IdleClip, Guid CueClip);

    private sealed class PrefabExportFactAttribute : FactAttribute
    {
        public PrefabExportFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ExportVariable)))
                Skip = $"Set {ExportVariable} to an existing Alundra export.";
        }
    }
}
