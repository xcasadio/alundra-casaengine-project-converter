import argparse
import copy
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import tempfile

from PIL import Image, ImageChops


TOOL = Path(__file__).resolve().parent
REPO = TOOL.parents[1]
SIZE = (960, 720)


class ProofError(ValueError):
    pass


def require(condition, message):
    if not condition:
        raise ProofError(message)


def read(path):
    return json.loads(path.read_bytes())


def write(path, value):
    path.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def reject_link(path):
    info = path.lstat()
    require(not (stat.S_ISLNK(info.st_mode) or
                 getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT),
            f"Link or reparse point not allowed: {path}")


def absolute(path):
    path = Path(os.path.abspath(path))
    for parent in (*reversed(path.parents), path):
        if parent.exists() or parent.is_symlink():
            reject_link(parent)
    return path


def separate(output, inputs):
    for source in inputs:
        require(not output.is_relative_to(source) and not source.is_relative_to(output),
                f"Output must be disjoint from input: {output} / {source}")


def reject_links(root):
    for parent, dirs, files in os.walk(root, onerror=raise_error):
        for name in dirs + files:
            reject_link(Path(parent, name))


def raise_error(error):
    raise error


def asset_path(project, relative):
    path = Path(relative)
    require(not path.anchor and ".." not in path.parts, f"Asset path must be relative: {relative}")
    return project / path


def single(items, description):
    items = list(items)
    require(len(items) == 1, f"Expected exactly one {description}, found {len(items)}")
    return items[0]


def run(args, cwd, log, status=0, timeout=120):
    env = {**os.environ, "ALSOFT_DRIVERS": "null"}
    with log.open("a", encoding="utf-8") as stream:
        stream.write(f"\n> {subprocess.list2cmdline(list(map(str, args)))}\n")
        stream.flush()
        result = subprocess.run(args, cwd=cwd, env=env, stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT, timeout=timeout, check=False)
        message = result.stdout.decode("utf-8", errors="replace").strip()
        stream.write(message + "\n")
    require(result.returncode == status,
            f"Exit {result.returncode}, expected {status}; see {log.name}: {message[-1000:]}")
    return message


def compile_tool(args, work, log):
    generator, launcher = work / "generator", work / "launcher"
    shutil.copytree(args.generator, generator)
    shutil.copytree(args.launcher, launcher)
    ref = sorted(args.ref.glob("*.dll"))

    def compile_exe(folder, program, name, sources, references):
        response = work / f"{name}.rsp"
        flags = ["/nologo", "/nostdlib+", "/langversion:13", "/nullable:enable", "/optimize+",
                 f"/out:{folder / (name + '.dll')}", *(f"/r:{path}" for path in references), *sources]
        response.write_text("\n".join(subprocess.list2cmdline([str(arg)]) for arg in flags), encoding="utf-8")
        run(["dotnet", args.sdk / "Roslyn" / "bincore" / "csc.dll", "/noconfig", f"@{response}"], work, log)
        for suffix in ("deps.json", "runtimeconfig.json"):
            require((folder / f"{program}.{suffix}").is_file(), f"Missing {program}.{suffix}")

    compile_exe(launcher, "CasaEngine.Launcher", "Capture", [TOOL / "Capture.cs"],
                [*ref, *(launcher / f"{name}.dll"
                         for name in ("CasaEngine", "MGUI.MonoGame.Integration", "MGUI.Core", "MGUI.Shared",
                                      "MonoGame.Framework"))])
    if args.mode == "candidate":
        sources = REPO / "alundra-project-generator"
        source_files = sorted([*(p for p in sources.glob("*.cs") if p.name != "Program.cs"),
                               *(p for folder in ("Readers", "Text", "Writers")
                                 for p in (sources / folder).rglob("*.cs"))])
        references = {p.name: p for p in ref}
        for p in [*sorted(args.desktop_ref.glob("*.dll")), *sorted(generator.glob("*.dll"))]:
            if p.name != "alundra-project-generator.dll":
                references.setdefault(p.name, p)
        compile_exe(generator, "alundra-project-generator", "Candidate",
                    [TOOL / "Candidate.cs", *source_files], references.values())
    return generator, launcher


def launch(folder, name, host):
    return ["dotnet", "exec", "--depsfile", folder / f"{host}.deps.json",
            "--runtimeconfig", folder / f"{host}.runtimeconfig.json", folder / f"{name}.dll"]


def capture(project, scene, launcher, scenario, output, log):
    settings_path = project / "AlundraGame.json"
    settings_bytes, scene_bytes = settings_path.read_bytes(), scene.read_bytes()
    settings, world = json.loads(settings_bytes), json.loads(scene_bytes)
    settings.update(FirstWorldLoaded=str(scene.relative_to(project)), DebugWidth=SIZE[0],
                    DebugHeight=SIZE[1], DebugIsFullScreen=False, VSyncEnabled=False,
                    IsFixedTimeStep=True, AllowUserResizing=False)
    spawn = scenario.get("spawn")
    try:
        if spawn is not None:
            start = single((c for ref in world["entity_references"] if (e := ref.get("entity")) and
                            (c := e.get("root_component")) and c["type"] == "PlayerStartComponent"),
                           "PlayerStartComponent")
            x, y, height = spawn
            start["local_transform"]["position"] = dict(x=x * 24 + 12, y=y * 16 + 8, z=height * 16)
            write(scene, world)
        write(settings_path, settings)
        run([*launch(launcher, "Capture", "CasaEngine.Launcher"), settings_path, output,
             output.parent / "scenario.json"], launcher, log, timeout=45)
    finally:
        settings_path.write_bytes(settings_bytes)
        if spawn is not None:
            scene.write_bytes(scene_bytes)
    result = read(output.with_suffix(".json"))
    require((result["Width"], result["Height"]) == SIZE, "Unexpected backbuffer dimensions")
    require(result["Trace"][-1]["World"] == world["name"], "Capture ended in a different world")
    return result


def measure(before, after, projected):
    with Image.open(before) as first, Image.open(after) as second:
        require(first.size == second.size == SIZE, "Unexpected PNG dimensions")
        diff = ImageChops.difference(first.convert("RGB"), second.convert("RGB"))
        red, green, blue = diff.split()
        changed = ImageChops.lighter(ImageChops.lighter(red, green), blue)
        return dict(diff_bounds=diff.getbbox(),
                    changed_pixels=SIZE[0] * SIZE[1] - changed.histogram()[0],
                    projected_tile=projected)


def require_visual(measurement):
    left, top, right, bottom = measurement["projected_tile"]
    box = measurement["diff_bounds"]
    require(box, f"No changed backbuffer pixels; projected tile is {measurement['projected_tile']}")
    require(left <= box[0] < box[2] <= right and top <= box[1] < box[3] <= bottom,
            f"Diff {box} falls outside projected tile {measurement['projected_tile']}")


def verify_guard(code_message, layer, x, y, original, actual):
    require(f"'{layer}', cell ({x},{y}): baked wall/floor" in code_message,
            f"Protected edit rejected for the wrong reason: {code_message}")
    require(original == actual, f"Protected edit wrote to the tileMap at ({x},{y})")


def prove(project, scenario, args, generator, launcher, evidence, proof):
    map_id, name, (x, y), old, new = (scenario[k] for k in ("id", "layer", "cell", "old", "new"))
    log = evidence / "commands.log"
    scene = single(project.glob(f"Maps/**/*-{map_id}.world"), f"scene for {map_id}")
    tilemap = single(scene.parent.glob(f"tilemap/*-{map_id}.tileMap"), f"tileMap for {map_id}")
    tmj = tilemap.with_suffix(".tmj")
    png = tilemap.parent / f"map_{map_id}_tileset.png"
    tsj = png.with_suffix(".tsj")
    original_bytes = tilemap.read_bytes()
    original = json.loads(original_bytes)
    unchanged = {path: sha(path) for path in (scene, project / "AssetInfos.json", project / "AlundraGame.json", png)}
    candidate_tmj, candidate_png, candidate_tsj = (
        args.candidates / n for n in (f"map_{map_id}.tmj", png.name, tsj.name))
    proof.update(world=str(scene.relative_to(project)), source_hashes=dict(
        tmj=sha(tmj), candidate_tmj=sha(candidate_tmj), png=sha(png), candidate_png=sha(candidate_png),
        candidate_tsj=sha(candidate_tsj), tilemap=sha(tilemap)))
    require(proof["source_hashes"]["tmj"] == proof["source_hashes"]["candidate_tmj"], "Candidate TMJ differs")
    require(proof["source_hashes"]["png"] == proof["source_hashes"]["candidate_png"], "Candidate PNG differs")
    if tsj.exists():
        require(sha(tsj) == proof["source_hashes"]["candidate_tsj"], "Native TSJ differs from candidate")
    else:
        shutil.copyfile(candidate_tsj, tsj)
    unchanged[tsj] = proof["source_hashes"]["candidate_tsj"]
    tileset = read(tsj)
    animation = {entry["id"] + 1 for entry in tileset.get("tiles", []) if "animation" in entry}
    require(0 <= old <= tileset["tilecount"] and 0 < new <= tileset["tilecount"] and new != old and
            not {old, new} & animation, "Edit requires distinct, non-animated GIDs from the graphic atlas")
    proof["atlas"] = [tileset[key] for key in ("imagewidth", "imageheight", "tilecount")]

    prefab_ids = {prefab.lower() for layer in original["object_layers"] if layer["name"] == "Entities"
                  for entity in layer["objects"]
                  if (prefab := entity.get("custom_properties", {}).get("PrefabAssetId"))}
    linked = {}
    for entry in read(project / "AssetInfos.json")["asset_infos"]:
        key = entry["id"].lower()
        if key in prefab_ids:
            require(key not in linked, f"Duplicate prefab catalogue entry: {key}")
            path = asset_path(project, entry["file_name"])
            linked[key] = path
            unchanged[path] = sha(path)
    require(linked.keys() == prefab_ids, "Missing linked prefab catalogue entries")
    proof["linked_prefabs"] = {str(path.relative_to(project)): unchanged[path] for path in linked.values()}
    placements = {}
    for kind in ("Wall", "Floor"):
        data = json.loads(original["custom_properties"][f"Alundra{kind}Placements"])
        placements[kind] = list(zip(data["plane"], data["x"], data["y"], data["gid"], strict=True))
        require(len(placements[kind]) == data["count"], f"Incorrect {kind} placement count")
    require(not any((f"Render_{plane}", px, py) == (name, x, y)
                    for cells in placements.values() for plane, px, py, _ in cells),
            f"Selected {name} ({x},{y}) is protected")

    command = (["dotnet", generator / "alundra-project-generator.dll"] if args.mode == "official" else
               launch(generator, "Candidate", "alundra-project-generator"))

    def author(operation, status=0):
        return run([*command, f"--{operation}-tiled", str(map_id), project], project, log, status, timeout=30)

    author("prepare")
    prepared_bytes = tmj.read_bytes()
    prepared = json.loads(prepared_bytes)
    author("reimport")
    require(tilemap.read_bytes() == original_bytes, "No-op reimport changed tileMap bytes")
    width, height = prepared["width"], prepared["height"]
    require(0 <= x < width and 0 <= y < height, "Target lies outside map")
    proof.update(noop_sha256=sha(tilemap), prepared_tmj_sha256=sha(tmj), runtime=[old - 1, new - 1],
                 map_dimensions=[width, height], protected={k: len(v) for k, v in placements.items()}, refusals=[])
    for kind, cells in placements.items():
        if not cells:
            continue
        plane, px, py, gid = cells[0]
        layer_name = f"Render_{plane}"
        changed = copy.deepcopy(prepared)
        layer = single((layer for layer in changed["layers"] if layer["name"] == layer_name), layer_name)
        index = py * width + px
        require(layer["data"][index] == gid > 0, f"Protected {kind} placement GID does not match its layer")
        layer["data"][index] = 0
        write(tmj, changed)
        error = author("reimport", status=1)
        verify_guard(error, layer_name, px, py, original_bytes, tilemap.read_bytes())
        proof["refusals"].append(dict(kind=kind, layer=layer_name, cell=[px, py], diagnostic=error))

    index = y * width + x
    graphic = single((layer for layer in prepared["layers"] if layer["name"] == name), name)
    require(graphic["data"][index] == old, f"Selected case does not contain declared GID {old}")
    graphic["data"][index] = new
    write(tmj, prepared)
    author("reimport")
    expected = copy.deepcopy(original)
    layer = single((layer for layer in expected["layers"] if layer["name"] == name), name)
    require(layer["tiles"][index] == old - 1, "Original runtime tile differs from the TMJ")
    layer["tiles"][index] = new - 1
    require(expected == read(tilemap), "Something other than the intended runtime graphic tile changed")
    proof.update(runtime_diff_local=True, edited_sha256=sha(tilemap))

    before, after = evidence / "before.png", evidence / "after.png"
    edited_bytes = tilemap.read_bytes()
    try:
        tilemap.write_bytes(original_bytes)
        first = capture(project, scene, launcher, scenario, before, log)
    finally:
        tilemap.write_bytes(edited_bytes)
    second = capture(project, scene, launcher, scenario, after, log)
    require(first == second, "Before and after world, pose or camera traces differ")
    require(tilemap.read_bytes() == edited_bytes, "Capture changed the edited tileMap bytes")
    require(all(sha(path) == value for path, value in unchanged.items()),
            "Scene, settings, catalogue, graphic bundle or a linked prefab changed")
    camera_x, camera_y, _ = first["Trace"][-1]["Camera"]
    tx, ty = (x * 24 - camera_x + 160) * 3, (y * 16 + camera_y + 120) * 3
    proof.update(frame=first["Trace"][-1], png={p.name: sha(p) for p in (before, after)})
    proof.update(measure(before, after, [tx, ty, tx + 72, ty + 48]))
    require_visual(proof)


def validate_scenario(value):
    require(isinstance(value, dict), "Scenario must be an object")
    require(type(value.get("id")) is int and value["id"] >= 0, "Expected a nonnegative map ID")
    require(isinstance(value.get("layer"), str) and re.fullmatch(r"Render_\d+", value["layer"]),
            "Expected a Render_N layer")
    for key, size in (("cell", 2), ("spawn", 3)):
        if key == "spawn" and value.get(key) is None:
            continue
        values = value.get(key)
        require(isinstance(values, list) and len(values) == size and all(type(v) is int for v in values),
                f"Expected {size} integers for {key}")
    require(all(type(value.get(k)) is int for k in ("old", "new")), "Expected integer GIDs")
    value = {"ticks": 120, "input": [], **value}
    require(type(value["ticks"]) is int and 1 <= value["ticks"] <= 3600, "ticks must be in 1..3600")
    require(isinstance(value["input"], list) and all(
        isinstance(s, dict) and type(s.get("ticks")) is int and s["ticks"] > 0 and
        isinstance(s.get("keys"), list) and all(isinstance(k, str) and re.fullmatch(r"[A-Za-z0-9]+", k)
                                               for k in s["keys"]) for s in value["input"]),
        "Expected input segments with positive ticks and key names")
    require(sum(s["ticks"] for s in value["input"]) <= value["ticks"], "Input exceeds capture tick")
    return value


def batch(scenarios, evidence, qualify):
    results = []
    for scenario in scenarios:
        folder = evidence / str(scenario["id"])
        folder.mkdir()
        write(folder / "scenario.json", scenario)
        proof = {"scenario": scenario}
        try:
            qualify(scenario, folder, proof)
            proof["status"] = "passed"
        except (ValueError, KeyError, IndexError, TypeError, OSError, subprocess.SubprocessError) as error:
            proof.update(status="failed", error=f"{type(error).__name__}: {error}")
        write(folder / "proof.json", proof)
        result = {key: proof[key] for key in ("status", "error", "changed_pixels") if key in proof}
        results.append({"id": scenario["id"], **result})
        print(results[-1], flush=True)
    write(evidence / "summary.json", results)
    return 0 if all(r["status"] == "passed" for r in results) else 1


def main():
    parser = argparse.ArgumentParser(description="Qualify one decor edit per map, without promoting any ID.")
    directories = ("source", "candidates", "generator", "launcher", "gameplay", "sdk", "ref", "desktop_ref")
    paths = (*directories, "scenarios", "output")
    for name in paths:
        parser.add_argument(f"--{name.replace('_', '-')}", required=True)
    parser.add_argument("--mode", choices=("candidate", "official"), required=True)
    args = parser.parse_args()
    try:
        for name in paths:
            setattr(args, name, absolute(getattr(args, name)))
        roots = [getattr(args, name) for name in directories]
        require(all(path.is_dir() for path in roots), "Inputs must be existing directories")
        separate(args.output, [*roots, REPO, args.scenarios])
        scratch = absolute(tempfile.gettempdir())
        require(not any(scratch.is_relative_to(root) for root in [*roots, REPO]),
                "Temporary directory must not be contained in any input or repository")
        for root in roots[:4]:
            reject_links(root)
        gameplay = args.gameplay / "Alundra.dll"
        for file in (gameplay, args.gameplay / "CasaEngine.dll"):
            reject_link(file)
        require(sha(args.gameplay / "CasaEngine.dll") == sha(args.launcher / "CasaEngine.dll"),
                "Gameplay and launcher must use the same CasaEngine build")
        raw = read(args.scenarios)
        require(isinstance(raw, list) and raw, "Expected a nonempty scenario array")
        scenarios = [validate_scenario(s) for s in raw]
        ids = [s["id"] for s in scenarios]
        require(len(ids) == len(set(ids)), "A batch may contain only one scenario per map ID")
        args.output.mkdir(parents=True, exist_ok=False)
        write(args.output / "run.json", {"mode": args.mode, "ids": ids,
              "inputs": {name: str(getattr(args, name)) for name in directories},
              "generator_sha256": sha(args.generator / "alundra-project-generator.dll"),
              "gameplay_sha256": sha(gameplay), "engine_sha256": sha(args.launcher / "CasaEngine.dll")})
        with tempfile.TemporaryDirectory(prefix="tiled-qualification-", dir=scratch) as tmp:
            work = Path(tmp)
            generator, launcher = compile_tool(args, work, args.output / "build.log")

            def qualify(scenario, evidence, proof):
                with tempfile.TemporaryDirectory(prefix=f"map-{scenario['id']}-", dir=work) as temp:
                    project = Path(temp) / "project"
                    shutil.copytree(args.source, project)
                    (project / ".qualification-copy").touch(exist_ok=False)
                    shutil.copyfile(gameplay, project / "Alundra.dll")
                    prove(project, scenario, args, generator, launcher, evidence, proof)

            return batch(scenarios, args.output, qualify)
    except (ValueError, OSError, subprocess.SubprocessError) as error:
        parser.exit(2, f"{type(error).__name__}: {error}\n")


if __name__ == "__main__":
    raise SystemExit(main())
