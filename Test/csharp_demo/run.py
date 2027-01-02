import hashlib, json, os, re, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
SCRIPTS = os.path.join(HERE, "scripts")
HASHES = os.path.join(HERE, "originals.json")
PROJECT = os.path.join(HERE, "project")
ORIGINAL = os.path.join(HERE, "original")
SHOTS = os.path.join(HERE, "shots")
HARNESS = "Test/integration_test_harness/"
TESTS = "Test/integration_tests/"
MENU = HARNESS + "integration_test_harness.gd"
REEL = "Test/lit_demo.gd"
PORTED = {
    MENU: "IntegrationTestHarness",
    REEL: "LitDemo",
    HARNESS + "harness_menu.gd": "HarnessMenu",
    HARNESS + "harness_stats.gd": "HarnessStats",
    HARNESS + "harness_tile.gd": "HarnessTile",
    TESTS + "edge_polygon/edge_polygon.gd": "EdgePolygon",
    TESTS + "light_range_test/range_demo.gd": "RangeDemo",
    TESTS + "line_light_test/line_light_camera.gd": "LineLightCamera",
    TESTS + "pixelated_scene/low_res_view.gd": "LowResView",
    TESTS + "pixelated_scene/player_move.gd": "PlayerMove",
    TESTS + "stencil_buffer/stencil_buffer.gd": "StencilBuffer",
    "Test/misc/auto_exposure.gd": "AutoExposure",
    "Test/misc/get_luminance.gd": "GetLuminance",
    "Test/misc/normal_map_rotation.gd": "NormalMapRotation",
    "Test/misc/post-runtime-examples/post_runtime_examples.gd": "PostRuntimeExamples",
}
LIGHTS = {f"addons/lit/nodes/lit_{kind}_light_2d.gd": f"addons/lit/csharp/Lit{kind.title()}LightNode2D.cs"
          for kind in ("point", "spot", "line", "directional")}
NODE_PROPERTIES = {
    "script", "position", "rotation", "scale", "skew", "visible", "modulate", "self_modulate", "light_mask",
    "visibility_layer", "z_index", "z_as_relative", "y_sort_enabled", "top_level", "show_behind_parent",
    "texture_filter", "texture_repeat", "unique_name_in_owner", "process_mode", "lit_version",
}
CLOCK_DRIVEN = {"scene Custom Shaders"}

godot = os.environ.get("GODOT_MONO")
if not godot:
    sys.exit("Set GODOT_MONO to a .NET Godot console executable.")


def read(path):
    with open(path, encoding="utf-8") as file:
        return file.read()


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as file:
        file.write(text)


def source(path):
    return read(os.path.join(REPO, path))


def pascal(name):
    return "".join(word.title() for word in name.split("_"))


def images(folder):
    return [folder + name for name in os.listdir(os.path.join(REPO, folder)) if name.endswith(".png")]


def demo_files():
    found = set()
    queue = [HARNESS + "integration_test_harness.tscn", "Test/nodes/skeleton_animated.tscn",
             "branding/Lit-Logo-Border.png", *images(HARNESS + "thumbnails/"), *images("Test/textures/cookies/")]
    while queue:
        path = queue.pop()
        if path in found or path.startswith("addons/") or not os.path.isfile(os.path.join(REPO, path)):
            continue
        found.add(path)
        if path.endswith((".tscn", ".tres", ".gd", ".gdshader")):
            queue += re.findall(r'res://([^"\n]+?\.\w+)"', source(path))
    return sorted(found)


def light_properties():
    types = source("addons/lit/csharp/LitTypes.g.cs")
    names = dict(re.findall(r'StringName (\w+) = "(\w+)"', types))
    return {names[field]: name for name, field in re.findall(r'\["(\w+)"\] = (\w+),', types)}


def convert_scene(path, properties):
    scripts = {}

    def swap_script(match):
        old = match["path"]
        new = LIGHTS.get(old) or (old in PORTED and f"{os.path.dirname(old)}/{PORTED[old]}.cs")
        if not new:
            return match[0]
        scripts[match["id"]] = old
        return f'[ext_resource type="Script" path="res://{new}" id="{match["id"]}"]'

    text = re.sub(r'\[ext_resource type="Script"(?: uid="[^"]*")? path="res://(?P<path>[^"]+)" id="(?P<id>[^"]+)"\]',
                  swap_script, source(path))
    sections = re.split(r"(?m)^(?=\[)", text)
    for i, section in enumerate(sections):
        used = re.search(r'(?m)^script = ExtResource\("([^"]+)"\)', section)
        script = used and section.startswith("[node") and scripts.get(used[1])
        if not script:
            continue
        head, _, body = section.partition("\n")
        if script in LIGHTS:
            renames = properties
            known = NODE_PROPERTIES | set(properties)
            for name in re.findall(r"(?m)^(\w+) =", body):
                if name not in known:
                    sys.exit(f"{path}: the C# lights have no '{name}'.")
            uid = source(LIGHTS[script] + ".uid").strip()
            body = re.sub(r"(?m)^metadata/_custom_type_script = .*$", f'metadata/_custom_type_script = "{uid}"', body)
        else:
            renames = {name: pascal(name) for name in re.findall(r"(?m)^@export[^\n]*?var (\w+)", source(script))}
            head = re.sub(r"node_paths=PackedStringArray\([^)]*\)",
                          lambda m: re.sub(r'"(\w+)"', lambda n: f'"{renames.get(n[1], n[1])}"', m[0]), head)
        body = re.sub(r"(?m)^(\w+) =", lambda m: renames.get(m[1], m[1]) + " =", body)
        sections[i] = f"{head}\n{body}"
    return "".join(sections)


def check_originals(files):
    hashes = {path: hashlib.sha256(source(path).encode()).hexdigest() for path in PORTED}
    if "--accept" in sys.argv:
        write(HASHES, json.dumps(hashes, indent=2) + "\n")
    saved = json.loads(read(HASHES))
    for path in PORTED:
        if saved.get(path) != hashes[path]:
            print(f"WARNING: {path} changed. Update scripts/{PORTED[path]}.cs to match, then run with --accept.")
    for path in files:
        if path.endswith(".gd") and path not in PORTED and re.search(r"\bLit\w*Light2D\b", source(path)):
            print(f"WARNING: {path} uses Lit's lights but has no C# version in scripts/.")


def generate_lists(folder):
    scenes = re.findall(r'\{"name": ("[^"]+"), "scene": ("[^"]+")\}', source(MENU))
    stages = re.findall(r'\{"id": ("[^"]+"),\s*"name": ("[^"]+"),\s*"desc": ("[^"]+"),\s*"dur": ([\d.]+),\s*"auto": (\w+)\}',
                        source(REEL))
    if len(scenes) != source(MENU).count('{"name": ') or len(stages) != source(REEL).count('{"id": '):
        sys.exit("Could not read every scene or stage from the original demo.")
    write(f"{folder}/{HARNESS}IntegrationTestHarness.g.cs",
          "public partial class IntegrationTestHarness\n{\n    private static readonly (string Name, string Scene)[] Scenes =\n    [\n"
          + "".join(f"        ({', '.join(scene)}),\n" for scene in scenes) + "    ];\n}\n")
    write(f"{folder}/Test/LitDemo.g.cs",
          "public partial class LitDemo\n{\n    private static readonly Stage[] Stages =\n    [\n"
          + "".join(f"        new({', '.join(stage)}),\n" for stage in stages) + "    ];\n}\n")
    return [stage[0].strip('"') for stage in stages]


def create_project(folder, files, csharp):
    os.makedirs(folder, exist_ok=True)
    for name in os.listdir(folder):
        path = os.path.join(folder, name)
        if name != ".godot":
            shutil.rmtree(path) if os.path.isdir(path) else os.remove(path)
    shutil.copytree(os.path.join(REPO, "addons", "lit"), os.path.join(folder, "addons", "lit"))
    properties = light_properties()
    for path in files:
        if csharp and path in PORTED:
            continue
        if csharp and path.endswith(".tscn"):
            write(f"{folder}/{path}", convert_scene(path, properties))
            continue
        for extra in ("", ".import", ".uid"):
            if os.path.isfile(f"{REPO}/{path}{extra}"):
                os.makedirs(os.path.dirname(f"{folder}/{path}"), exist_ok=True)
                shutil.copy2(f"{REPO}/{path}{extra}", f"{folder}/{path}{extra}")
    settings = re.sub(r"(?ms)^\[(dotnet|editor)\]\n.*?(?=^\[)", "", source("project.godot"))
    title = "Lit C# Demo" if csharp else "Lit Demo Original"
    settings = re.sub(r'(?m)^config/name=.*$', f'config/name="{title}"', settings)
    if csharp:
        settings = settings.replace("[editor_plugins]", '[dotnet]\n\nproject/assembly_name="LitCSharpDemo"\n\n[editor_plugins]')
    write(f"{folder}/project.godot", settings)
    write(f"{folder}/override.cfg", "[lit]\n\nstartup/precompile_shaders=false\n")
    shutil.copy2(os.path.join(HERE, "check.gd"), folder)
    write(f"{folder}/check.tscn", '[gd_scene format=3]\n\n[ext_resource type="Script" path="res://check.gd" id="1"]\n\n'
          '[node name="Check" type="Node"]\nscript = ExtResource("1")\n')


def build_csharp(files):
    create_project(PROJECT, files, True)
    for path, name in PORTED.items():
        shutil.copy2(f"{SCRIPTS}/{name}.cs", f"{PROJECT}/{os.path.dirname(path)}/{name}.cs")
    shutil.copy2(f"{SCRIPTS}/HarnessEntry.cs", f"{PROJECT}/{HARNESS}")
    stages = generate_lists(PROJECT)
    packages = os.path.join(os.path.dirname(godot), "GodotSharp", "Tools", "nupkgs")
    sdk = next(m[1] for m in (re.match(r"Godot\.NET\.Sdk\.(\d.+)\.nupkg", name) for name in os.listdir(packages)) if m)
    write(f"{PROJECT}/LitCSharpDemo.csproj", f'<Project Sdk="Godot.NET.Sdk/{sdk}">\n  <PropertyGroup>\n'
          "    <TargetFramework>net10.0</TargetFramework>\n    <EnableDynamicLoading>true</EnableDynamicLoading>\n"
          "  </PropertyGroup>\n</Project>\n")
    write(f"{PROJECT}/nuget.config", f'<configuration>\n  <packageSources>\n    <add key="godot" value="{packages}" />\n'
          "  </packageSources>\n</configuration>\n")
    subprocess.run(["dotnet", "new", "sln", "-n", "LitCSharpDemo", "-o", PROJECT], check=True, stdout=subprocess.DEVNULL)
    subprocess.run(["dotnet", "sln", PROJECT, "add", f"{PROJECT}/LitCSharpDemo.csproj"], check=True, stdout=subprocess.DEVNULL)
    subprocess.run(["dotnet", "build", "-v", "q", "-nologo", f"{PROJECT}/LitCSharpDemo.csproj"], check=True)
    import_project(PROJECT)
    return stages


def import_project(folder):
    subprocess.run([godot, "--headless", "--path", folder, "--import"], check=True, timeout=180,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def check(stages, renderer):
    folders = {"csharp": PROJECT, "original": ORIGINAL}
    shutil.rmtree(SHOTS, ignore_errors=True)
    for name in folders:
        os.makedirs(os.path.join(SHOTS, name))
    problems = []

    def play(job):
        name, *args = job
        result = subprocess.run([godot, "--path", folders[name], *renderer, "--fixed-fps", "60", "--disable-vsync", *args],
                                timeout=180, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8", errors="replace")
        if name == "csharp":
            lines = [line for line in result.stdout.splitlines() if re.search(r"ERROR|WARNING|Exception", line)]
            problems.extend(f"{args[-1]}: {line}" for line in lines)
            if result.returncode:
                problems.append(f"{args[-1]}: exit code {result.returncode}")
        return result.stdout

    for name in folders:
        play((name, "res://check.tscn", "--", f"shots={SHOTS}/{name}"))
    with ThreadPoolExecutor(4) as pool:
        list(pool.map(play, [(name, "res://Test/Test.tscn", "--", f"demo={stage}", f"capture={SHOTS}/{name}/stage {stage}.png")
                             for stage in stages for name in folders]))
    output = play(("original", "--headless", "res://check.tscn", "--", f"compare={SHOTS}/original|{SHOTS}/csharp"))
    results = re.findall(r"DIFF (.+)\|(.+)\|(.+)", output)
    expected = 1 + len(stages) + source(MENU).count('{"name": ')
    if len(results) != expected:
        problems.append(f"{len(results)} of {expected} pictures were compared")
    failed = 0
    for name, largest, mean in results:
        good = float(mean) < 1 if name in CLOCK_DRIVEN else float(mean) < 0.0002
        failed += not good
        print("PASS" if good else "FAIL", name, f"max={float(largest):.0f} mean={float(mean):.6f}")
    for problem in problems:
        print("FAIL", problem)
    print(f"RESULT passed={len(results) - failed} failed={failed + len(problems)}")
    return 1 if failed or problems else 0


files = demo_files()
check_originals(files)
stages = build_csharp(files)
renderer = [value for arg in sys.argv if arg.startswith("--renderer=") for value in ("--rendering-method", arg.split("=", 1)[1])]
if "--check" in sys.argv:
    create_project(ORIGINAL, files, False)
    import_project(ORIGINAL)
    sys.exit(check(stages, renderer))
if "--build" not in sys.argv:
    subprocess.run([godot, *(["-e"] if "--editor" in sys.argv else renderer), "--path", PROJECT])
