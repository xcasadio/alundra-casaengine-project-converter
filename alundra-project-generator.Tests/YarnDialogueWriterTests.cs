using AlundraCasaEngineProjectConverter;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;
using AlundraEngine.DatasBin;
using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Dialogue.Assets;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AlundraProjectGenerator.Tests;

public sealed class YarnDialogueWriterTests
{
    [Fact]
    public void GenerateAndRepublish_PreserveEditedSourcesAndReferences_AndReportInvalidYarn()
    {
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var previousOutput = Console.Out;
        var previousErrors = Console.Error;
        var previousProjectPath = EngineEnvironment.ProjectPath;
        var project = Directory.CreateTempSubdirectory("generator-yarn-");
        try
        {
            const int mapId = 4;
            var map = NativeMapFamilyTests.Uninitialized<GameMap>();
            map.Strings = ["Map seed", null!, "Other node"];
            var sheet = SpriteSheetSource.FromBytes([]);
            var sprites = new SpriteFamilyData(map, sheet, null,
                new Dictionary<int, MapSpriteData> { [mapId] = new(mapId, map, sheet, null) });
            var location = new MapLocation("Test Zone", "Test Map-4");
            var locations = new Dictionary<int, MapLocation> { [mapId] = location };
            var etc = new Dictionary<int, string?> { [3656] = "ETC seed" };
            EngineEnvironment.ProjectPath = project.FullName;

            void Generate()
            {
                EditorAssetCatalogService.Clear();
                var report = new ConversionReport();
                YarnDialogueWriter.ConvertDialogues(sprites, project.FullName, [mapId], locations, etc,
                    ["Shared seed"], report);
                Assert.Empty(report.Errors);
            }

            Generate();
            var mapDialogue = Path.Combine(location.DialoguesDirectory, "Test Map-4.dialogue");
            var mapYarn = Path.Combine(project.FullName, Path.ChangeExtension(mapDialogue, ".yarn"));
            var edited = File.ReadAllText(mapYarn).Replace("Map seed", "Author edit", StringComparison.Ordinal);
            File.WriteAllText(mapYarn, edited);
            Generate();
            Assert.Equal(edited, File.ReadAllText(mapYarn));
            AssertAsset(mapDialogue, "dialogue:map:4", "dialogue_4", "M4_S000", "Author edit");

            var shared = Path.Combine(project.FullName, "Dialogues", "Shared.yarn");
            File.WriteAllText(shared, File.ReadAllText(shared).Replace("Shared seed", "Published edit", StringComparison.Ordinal));
            Console.SetOut(output);
            Console.SetError(errors);
            var args = new[] { "--publish-dialogues", project.FullName, project.FullName };
            Assert.True(YarnDialoguePublication.TryRun(args, out var exitCode));
            Assert.Equal(0, exitCode);
            AssertAsset(Path.Combine("Dialogues", "Shared.dialogue"), "dialogue:shared", "dialogue_shared", "Shared_S000", "Published edit");
            AssertAsset(Path.Combine("Dialogues", "Etc.dialogue"), "dialogue:etc", "dialogue_etc", "Etc_0067", "ETC seed");
            AssertAsset(mapDialogue, "dialogue:map:4", "dialogue_4", "M4_S000", "Author edit");

            var fullDialoguePath = Path.Combine(project.FullName, mapDialogue);
            var lastGoodDialogue = File.ReadAllBytes(fullDialoguePath);
            File.WriteAllText(mapYarn, "title: M4_S000\n---\n-> \n===\n");
            Assert.True(YarnDialoguePublication.TryRun(args, out exitCode));
            Assert.Equal(1, exitCode);
            Assert.Contains("Test Map-4.yarn:", errors.ToString(), StringComparison.Ordinal);
            Assert.Contains("were not updated", errors.ToString(), StringComparison.Ordinal);
            Assert.Equal(lastGoodDialogue, File.ReadAllBytes(fullDialoguePath));
            AssertAsset(mapDialogue, "dialogue:map:4", "dialogue_4", "M4_S000", "Author edit");

            void AssertAsset(string relativePath, string key, string name, string startNode, string text)
            {
                var asset = new DialogueAsset();
                asset.Load(JObject.Parse(File.ReadAllText(Path.Combine(project.FullName, relativePath))));
                Assert.Equal(Ids.For(key), asset.Id);
                Assert.Equal(startNode, asset.StartNode);
                Assert.True(asset.TryGetLineText($"line:{startNode}_p0", out var line));
                Assert.Equal(text, line);
                var info = Assert.Single(EditorAssetCatalogService.AssetInfos, entry => entry.Name == name);
                Assert.Equal(relativePath, info.FileName);
                Assert.Equal(asset.Id, info.Id);
            }
        }
        finally
        {
            Console.SetOut(previousOutput);
            Console.SetError(previousErrors);
            EditorAssetCatalogService.Clear();
            EngineEnvironment.ProjectPath = previousProjectPath;
            project.Delete(recursive: true);
        }
    }
}
