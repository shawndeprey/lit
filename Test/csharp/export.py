import os, re, shutil, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.abspath(os.path.join(HERE, "..", "..", "addons", "lit"))
godot = os.environ.get("GODOT_MONO")
if not godot:
    sys.exit("Set GODOT_MONO to a .NET Godot console executable.")
PACKAGES = os.path.join(os.path.dirname(godot), "GodotSharp", "Tools", "nupkgs")
SDK = next(re.match(r"Godot\.NET\.Sdk\.(.+)\.nupkg", f)[1] for f in os.listdir(PACKAGES) if f.startswith("Godot.NET.Sdk."))
SCRIPTS = sorted(f for f in os.listdir(os.path.join(SOURCE, "csharp")) if f.endswith(".cs"))

PROJECT = '''config_version=5

[application]

config/name="Game"
run/main_scene="res://main.tscn"

[autoload]

LitManager="*res://addons/lit/runtime/lit_manager.gd"

[dotnet]

project/assembly_name="Game"
project/solution_directory="%s"

[editor_plugins]

enabled=PackedStringArray("res://addons/lit/plugin.cfg")
'''
SCENE = '''[gd_scene format=3]
[ext_resource type="Script" path="res://addons/lit/nodes/lit_point_light_2d.gd" id="1"]
[ext_resource type="Script" path="res://main.gd" id="2"]
[node name="Main" type="Node2D"]
script = ExtResource("2")
[node name="Light" type="Node2D" parent="."]
script = ExtResource("1")
'''
GAME = '''extends Node2D
func _ready():
	await get_tree().process_frame
	print("GAME light=%s luminance=%s" % [$Light.get("energy"), get_node("/root/LitManager").sample_luminance($Light.global_position) > 0.5])
	get_tree().quit()
'''
PRESET = '''[preset.0]
name="Windows"
platform="Windows Desktop"
runnable=true
export_filter="%s"
export_files=PackedStringArray("res://main.tscn")
include_filter=""
exclude_filter=""
export_path=""
[preset.0.options]
lit/check_precompile_config=false
'''


def write(folder, name, text):
    path = os.path.join(folder, name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def export(folder, solution, setting, stray, mode="all_resources"):
    shutil.copytree(SOURCE, os.path.join(folder, "addons", "lit"))
    write(folder, "project.godot", PROJECT % setting)
    write(folder, "main.tscn", SCENE)
    write(folder, "main.gd", GAME)
    write(folder, "export_presets.cfg", PRESET % mode)
    if stray:
        subprocess.run(["dotnet", "new", "sln", "-n", "Native", "-o", folder], check=True, stdout=subprocess.DEVNULL, timeout=60)
    if solution is not None:
        write(folder, "Game.csproj", '<Project Sdk="Godot.NET.Sdk/%s"><PropertyGroup><TargetFramework>net10.0</TargetFramework>'
              '<EnableDynamicLoading>true</EnableDynamicLoading></PropertyGroup></Project>' % SDK)
        write(folder, "nuget.config", '<configuration><packageSources><add key="godot" value="%s" /></packageSources></configuration>' % PACKAGES)
        where = os.path.join(folder, solution)
        os.makedirs(where, exist_ok=True)
        for command in (["new", "sln", "-n", "Game", "-o", where], ["sln", where, "add", os.path.join(folder, "Game.csproj")]):
            subprocess.run(["dotnet", *command], check=True, stdout=subprocess.DEVNULL, timeout=60)
    log = ""
    for args in (["--import"], ["--export-pack", "Windows", os.path.join(folder, "game.pck")]):
        run = subprocess.run([godot, "--headless", "--path", folder, *args], timeout=150, stdout=subprocess.PIPE,
                             stderr=subprocess.STDOUT, encoding="utf-8", errors="replace")
        log = run.stdout
    return run.returncode, log


def check(case):
    name, solution, setting, stray, want = case
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as parent:
        folder = os.path.join(parent, "game")
        code, log = export(folder, solution, setting, stray)
    stored = sorted(set(re.findall(r"Storing File: res://addons/lit/csharp/(\w[\w.]*\.cs)\b", log)))
    errors = [line for line in log.splitlines() if "ERROR" in line or "no solution file" in line]
    ok = code == 0 and not errors and stored == want and "lit_point_light_2d" in log
    print("PASS" if ok else "FAIL", name, "" if ok else f"rc={code} stored={len(stored)} errors={errors[:3]}", flush=True)
    return ok


def check_selected(mode):
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as parent:
        folder = os.path.join(parent, "game")
        code, log = export(folder, None, "", False, mode)
        with open(os.path.join(folder, "project.godot"), encoding="utf-8") as f:
            clean = f.read().count("autoload/") + log.count("_LitExport") == 0
        try:
            run = subprocess.run([godot, "--headless", "--main-pack", os.path.join(folder, "game.pck")], cwd=parent, timeout=30,
                                 stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8", errors="replace").stdout
        except subprocess.TimeoutExpired:
            run = "ERROR: the game never finished"
    ok = code == 0 and clean and "GAME light=1.0 luminance=true" in run and "ERROR" not in run.split("GAME")[0]
    print("PASS" if ok else "FAIL", f"game exported with {mode} runs with its Lit lights", "" if ok else run[:600], flush=True)
    return ok


CASES = [("export without a C# solution leaves the C# files out", None, "", False, []),
         ("export with another program's solution leaves the C# files out", None, "", True, []),
         ("export with a C# solution keeps the C# files", "", "", False, SCRIPTS),
         ("export with a C# solution in a subfolder keeps the C# files", "sln", "sln", False, SCRIPTS),
         ("export with a C# solution in a res:// folder keeps the C# files", "sln", "res://sln", False, SCRIPTS),
         ("export with a C# solution above the project keeps the C# files", "..", "..", False, SCRIPTS)]
with ThreadPoolExecutor(3) as pool:
    results = [*pool.map(check, CASES), *pool.map(check_selected, ["all_resources", "scenes", "resources"])]
sys.exit(0 if all(results) else 1)
