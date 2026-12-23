using System.Globalization;
using System.Text.Json;

namespace AlundraPrefabInspector
{
    internal static class InspectorCommand
    {
        private static int Main(string[] args) => Run(args, Console.Out, Console.Error);

        private const string Usage = """
            AlundraPrefabInspector list <export>
            AlundraPrefabInspector inspect <export> <GUID|BankKey> <anim> <map-id[,map-id...]>
            AlundraPrefabInspector edit <export> <GUID|BankKey> <anim> <map-id[,map-id...]> --expect <SHA256>
                --expect-overrides <SHA256|missing> [--box <OffsetX,OffsetY,OffsetZ,SizeX,SizeY,SizeZ>]
                [--sfx <0..255>] --save [--apply-companion]
            """;

        internal static int Run(string[] args, TextWriter output, TextWriter error)
        {
            if (args is ["--help"] or ["-h"])
            {
                output.WriteLine(Usage);
                return 0;
            }
            if (args is not (["list", _] or ["inspect", _, _, _, _] or ["edit", _, _, _, _, ..]))
            {
                error.WriteLine(Usage);
                return 2;
            }

            try
            {
                var root = Path.GetFullPath(args[1]);
                var companion = Path.Combine(root, "Data", "sprite-records.json");
                var document = new SpriteRecordDocument(companion);
                var project = new ExportProject(root);
                var banks = document.Banks();
                if (args[0] == "list")
                {
                    foreach (var (id, name) in banks.OrderBy(bank => bank.Value, StringComparer.Ordinal))
                    {
                        var prefab = project.Prefab(id);
                        output.WriteLine($"{name}\t{id}\t{prefab.Name}\t{prefab.RelativePath}");
                    }
                    return 0;
                }

                var prefabId = Guid.TryParseExact(args[2], "D", out var guid)
                    ? guid : banks.SingleOrDefault(bank => bank.Value == args[2]).Key;
                if (!banks.TryGetValue(prefabId, out var bankKey))
                    throw new InvalidDataException($"No sprite record for '{args[2]}'.");
                var animation = NonNegative(args[3], "Animation");
                var maps = args[4].Split(',').Select(value => NonNegative(value, "Map ID")).Distinct().ToArray();
                var editing = args[0] == "edit";
                var edit = editing ? ParseEdit(args.AsSpan(5)) : default;
                if (editing && !string.Equals(edit.Fingerprint, document.Fingerprint, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The companion has changed since inspection; inspect again before saving.");
                var authoring = PrefabOverrides.Open(root);
                if (editing && !string.Equals(edit.OverridesFingerprint, authoring.Fingerprint, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The prefab overrides have changed since inspection; inspect again before saving.");

                var generated = document.Read(prefabId, animation);
                var current = authoring.Preview(prefabId, animation, generated);
                var box = edit.Box ?? current.Box;
                var sfx = edit.Sfx ?? current.Sfx;
                var audio = project.AudioFor(maps);
                var logicalEnd = document.Directions(prefabId, animation);
                project.DescribePrefab(prefabId, animation, logicalEnd, output);
                output.WriteLine($"BankKey: {bankKey}; animation: {animation}");
                output.WriteLine($"Logical box: min ({box.X}, {box.Y}, {box.Z}), size ({box.Width}, {box.Height}, {box.Depth})");
                output.WriteLine($"Companion SHA256: {document.Fingerprint}");
                output.WriteLine($"Overrides SHA256: {authoring.Fingerprint}");
                if (generated != current)
                    output.WriteLine("Showing authored values; the generated companion has different values.");
                var entries = editing ? authoring.Edit(prefabId, animation, generated, edit.Box, edit.Sfx) : null;
                var extension = (current.Acceleration & 0x20) == 0 ? 0 : 256;
                var cue = sfx + extension;
                output.WriteLine($"Sfx: {sfx}; extension: +{extension}; effective: {cue}");
                try
                {
                    foreach (var link in audio.Resolve(cue))
                        output.WriteLine($"  {link}");
                }
                catch (InvalidDataException exception) when (!editing)
                {
                    error.WriteLine($"Cue not resolved: {exception.Message}");
                    return 1;
                }

                if (entries is not null)
                {
                    if (edit.ApplyCompanion)
                        authoring.StageCompanion(document, entries);
                    document.EnsureUnchanged();
                    var savedOverrides = authoring.Save(entries);
                    if (savedOverrides)
                        output.WriteLine($"Saved {PrefabOverrides.RelativePath}.");
                    var savedCompanion = edit.ApplyCompanion && document.Save();
                    if (savedCompanion)
                        output.WriteLine("Updated Data/sprite-records.json.");
                    if (!savedOverrides && !savedCompanion)
                        output.WriteLine("No changes; nothing written.");
                }
                return 0;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException
                                               or JsonException or KeyNotFoundException or FormatException or OverflowException
                                               or InvalidOperationException or ArgumentException)
            {
                error.WriteLine($"Prefab inspector: {exception.Message}");
                return 1;
            }
        }

        private readonly record struct Edit(string? Fingerprint, string? OverridesFingerprint,
            SpriteRecordDocument.BodyBox? Box, int? Sfx, bool ApplyCompanion);

        private static Edit ParseEdit(ReadOnlySpan<string> args)
        {
            string? fingerprint = null;
            string? overrides = null;
            SpriteRecordDocument.BodyBox? box = null;
            int? sfx = null;
            var save = false;
            var applyCompanion = false;
            for (var index = 0; index < args.Length; index++)
            {
                switch (args[index])
                {
                    case "--save" when !save:
                        save = true;
                        break;
                    case "--expect" when fingerprint == null && index + 1 < args.Length:
                        fingerprint = args[++index];
                        if (!IsSha256(fingerprint))
                            throw new ArgumentException("--expect requires the SHA256 printed by inspect.");
                        break;
                    case "--expect-overrides" when overrides == null && index + 1 < args.Length:
                        overrides = args[++index];
                        if (overrides != "missing" && !IsSha256(overrides))
                            throw new ArgumentException("--expect-overrides requires the SHA256 or 'missing' printed by inspect.");
                        break;
                    case "--apply-companion" when !applyCompanion:
                        applyCompanion = true;
                        break;
                    case "--box" when box == null && index + 1 < args.Length:
                        var parts = args[++index].Split(',');
                        if (parts.Length != 6)
                            throw new ArgumentException("--box requires six comma-separated integers.");
                        var values = parts.Select(value => int.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)).ToArray();
                        box = new SpriteRecordDocument.BodyBox(values[0], values[1], values[2], values[3], values[4], values[5]);
                        break;
                    case "--sfx" when sfx == null && index + 1 < args.Length:
                        sfx = NonNegative(args[++index], "Sfx");
                        break;
                    default:
                        throw new ArgumentException($"Unknown, repeated or incomplete option '{args[index]}'.");
                }
            }
            if (!save || fingerprint == null || overrides == null || (box == null && sfx == null))
                throw new ArgumentException("edit requires --expect, --expect-overrides, at least one of --box or --sfx, and explicit --save.");
            return new Edit(fingerprint, overrides, box, sfx, applyCompanion);
        }

        private static bool IsSha256(string text) => text.Length == 64 && text.All(Uri.IsHexDigit);

        private static int NonNegative(string text, string name)
            => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
                ? value : throw new ArgumentException($"{name} must be a non-negative integer, got '{text}'.");
    }
}
