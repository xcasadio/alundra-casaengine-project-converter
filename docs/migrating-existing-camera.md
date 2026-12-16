# Updating an existing Alundra project for CasaEngine

The converter and the disc generator now target CasaEngine `99903019a30e11e30664b62c8b1135c7a6aebb1b`. Run `git submodule update --init --recursive` after switching to this revision and rebuild the gameplay DLL (`dotnet build Alundra\Alundra.csproj`). Deploy the rebuilt `Alundra.dll` and its deployment companions to the existing project's gameplay DLL location; the old binary calls a removed camera API.

To keep local edits in a previously generated project, **do not regenerate it**. Back up the affected files, then change only the camera's pose:

1. In `Entities\AlundraCamera.entity`, read the old `root_component.target` (`x`, `y`, `z`). Set `root_component.local_transform.position` to `(x, y, z + 500)` and delete `root_component.target`. For the unedited camera this gives `{"x":624,"y":-480,"z":500}`. Keep the entity and component IDs, `zoom`, `pixel_snap`, viewport and other fields. If the editor has saved the transform as `coordinates`, update its position instead: CasaEngine gives it precedence over `local_transform`.
2. In every `.world` that references this camera, find the `entity_references` entry whose `asset_id` matches the entity's ID. Set its `initial_local_transform.position` to the **same optical position** (or update `initial_coordinates` if present). The world loader copies this transform over the root component; editing only the `.entity` leaves legacy world instances at the wrong depth. Do not change the entry's ID, name, order, scale or rotation.
3. If you have manually changed the camera's rotation, check the framing in the editor: the old camera ignored rotation; the new one uses it. To reproduce the old view exactly, use identity rotation (`x:0, y:0, z:0, w:1`) on both transforms. The generated camera and Alundra's scroll logic assume an unparented camera facing down `-Z`.

There is no automatic conversion on load. The engine logs and ignores any remaining legacy `target` key; it does not fix a world's reference pose. Other assets and project settings do not need to be rewritten.
