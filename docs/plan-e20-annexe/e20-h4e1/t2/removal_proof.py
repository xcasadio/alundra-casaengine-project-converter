import subprocess, sys, re
R = 'D:/development/repo/alundra-casaengine-project-converter'
SK = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets'
WM = 'Alundra/Ai/Items/WindTome1Ai.cs'
PM = 'Alundra/Hero/PlayerManager.cs'
TQ = 'Alundra/Combat/TargetQuery.cs'
NR = 'Alundra/Ai/NativeSpriteRegistry.cs'
START = 'item == FireTome1Item || item == FireTome2Item || item == WindTome1Item ? TomeStart(player, item)'
START_OFF = 'item == FireTome1Item || item == FireTome2Item ? TomeStart(player, item)'
DRIVER = 'item == WindTome1Item ? WindTome1Ai.Drive(player) : ItemDriverStub(item)'
CANCEL = '        else if (item == WindTome1Item)\n        {\n            WindTome1Ai.Cancel(player);\n        }\n'
# each mutation: a list of (path, old, new) applied together; the mutations are real edits of the source, undone after the run
M = {
 'entries_stub': [(PM, START, START_OFF), (PM, DRIVER, 'ItemDriverStub(item)'), (PM, CANCEL, '')],
 'start_stub': [(PM, START, START_OFF)],
 'driver_stub': [(PM, DRIVER, 'ItemDriverStub(item)')],
 'cancel_stub': [(PM, CANCEL, '')],
 'drive_neutral': [(WM, '    private static int Run(EntityScriptProxy hero, int? count, bool strikeDuringPose, bool inclusiveBound, int sortThreshold)\n    {\n', '    private static int Run(EntityScriptProxy hero, int? count, bool strikeDuringPose, bool inclusiveBound, int sortThreshold)\n    {\n        if (hero != null) { return 0; }\n')],
 'query_empty': [(WM, '        if (world is null)\n        {\n            return null;\n        }\n\n        var entities', '        if (world is null || hero != null)\n        {\n            return null;\n        }\n\n        var entities')],
 'guard_neutral': [(WM, 'var guard = PlayerManager.TomeSlopeGuard(hero);', 'var guard = 0;')],
 'ignore_pose': [(WM, 'if (!strikeDuringPose && hero.TargetAnimationId', 'if (hero.TargetAnimationId')],
 'key_always_6401': [(TQ, 'public static int DistanceKey(EntityScriptProxy caller, EntityScriptProxy entity) => unchecked((int)Key(entity, caller));', 'public static int DistanceKey(EntityScriptProxy caller, EntityScriptProxy entity) => 0x6401;')],
 'key_64bit': [(TQ, 'public static int DistanceKey(EntityScriptProxy caller, EntityScriptProxy entity) => unchecked((int)Key(entity, caller));', 'public static int DistanceKey(EntityScriptProxy caller, EntityScriptProxy entity)\n    {\n        long dx = (entity.PosX - caller.PosX) >> 16;\n        long dy = (entity.PosY - caller.PosY) >> 16;\n        return (int)System.Math.Min(dx * dx + dy * dy, (long)int.MaxValue);\n    }')],
 'floor_neutral': [(WM, 'if (born.PosZ <= born.FloorHeight)', 'if (born.PosZ <= born.FloorHeight && born == null)')],
 'registry_add': [(NR, '        FireTome1Ai.Register(registry);\n        return registry;', '        FireTome1Ai.Register(registry);\n        registry.Register(ScriptHelper.ProgramEDeactivate, 1, new[] { 22 }, (entity, context, state) => { });\n        return registry;')],
}
name = sys.argv[1]
saved = {}
for path, old, new in M[name]:
    full = R + '/' + path
    if path not in saved:
        saved[path] = open(full, encoding='utf-8', newline='').read()
    s = open(full, encoding='utf-8', newline='').read()
    nl = '\r\n' if '\r\n' in s else '\n'
    o = old.replace('\n', nl); n = new.replace('\n', nl)
    assert s.count(o) == 1, (name, path, old[:40])
    open(full, 'w', encoding='utf-8', newline='').write(s.replace(o, n))
try:
    flt = 'FullyQualifiedName~WindTome1|FullyQualifiedName~TargetQueryDistanceKey|FullyQualifiedName~NativeSpriteRegistryTests|FullyQualifiedName~LiftableAiRegistrationTests|FullyQualifiedName~ChargedArrowAiTests|FullyQualifiedName~WaveSwordLifeTests|FullyQualifiedName~BallFlamesTests'
    out = subprocess.run(['dotnet', 'test', R + '/Alundra.Tests/Alundra.Tests.csproj', '-c', 'Release', '-p:CustomAfterMicrosoftCommonTargets=' + SK, '--filter', flt, '--blame-hang-timeout', '60s'], capture_output=True, text=True, encoding='utf-8', errors='replace').stdout
finally:
    for path, s in saved.items():
        open(R + '/' + path, 'w', encoding='utf-8', newline='').write(s)
failed = sorted(set(re.findall(r'Échoué (Alundra\.Tests.*?) \[', out)))
print(name, len(failed))
for f in failed:
    print('  ', f[len('Alundra.Tests.'):][:230])
print([l for l in out.splitlines() if 'Échoué!' in l or 'Réussi!' in l or ' error ' in l.lower()][:3])
