# Terrain surface pilot: oracle and contract

Scope: authoring contract only, no runtime or Tiled authoring changes. The
starting converter revision is `55235748cdde5dc9783cb0c8dfbd3f7c65b12d9d`;
the engine submodule remains at `7c9ca36920c11a49fbf94dee48fb2340eb29c0df`.

The real-map tests use private copies of the reference export and the Tiled
candidate. Their no-edit oracle checks the entire `.tileMap` byte-for-byte both
after preparation and after reimport; this includes all cells, placements,
navigation, IDs and prefab links. Candidate TMJ and PNG hashes must match the
reference; candidate TSJ compatibility does not establish historical origin.
The tests also check that the copied inputs and prefabs remain unchanged.

SHA-256 of the reference `.tileMap` files:

- Map 5: `30C77E43D0589302A2F02BF87CD47A99489D9588C06009D563EBB84C22B378B0`
- Map 249: `F2D5336B4CCBF583D80C257ED84F55C184F7BA7C6E9D692BD39ABD46CF18F019`

Candidate TSJ SHA-256:

- Map 5: `194147F936217F0C1ED788987A5E97404BB818FFB15CB5B1438FD1166CF3F639`
- Map 249: `AC4F5A668B23866DD6D52F0E21350BA1CE44CB2FE11B4CF86FF2D53B4186B874`

The private manifest records all 37 copied inputs at
`C:\Users\casad\.copilot\session-state\951f18fb-c017-4210-9817-0e650e773220\files\terrain-pilot\inputs-sha256.csv`.
All 31 reference files and six candidate files still matched their sources
after the tests. The source export was read only.

## Headless checks

On Windows, set `ALUNDRA_PILOT249_REFERENCE` to the private reference copy,
`ALUNDRA_PILOT249_TILED_CANDIDATE` to the private candidate copy, and
`ALUNDRA_PILOT249_GENERATOR_DLL` to the built Release generator DLL. Then:

```powershell
dotnet test alundra-project-generator.Tests\alundra-project-generator.Tests.csproj -c Release --no-restore -p:EnableMGCBItems=false --filter 'Category!=RealDisc&Category!=Generator'
dotnet test Alundra.Tests\Alundra.Tests.csproj -c Release --no-restore -p:EnableMGCBItems=false --filter 'FullyQualifiedName~TiledAuthoring249QualificationTests'
```

Results: 214 generator tests passed, including all 3,120 cells of each map
through the typed contract; both real-map qualification tests passed. The
separate targeted contract run passed four tests. The first no-restore builds
reported missing NuGet assets; after restore the headless builds passed. An
initial build started the MonoGame content pipeline and was stopped; the
successful checks disable automatic MGCB items. No editor or game was launched.
These checks do not establish graphical behavior or gameplay trace parity.
