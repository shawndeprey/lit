import os, shutil, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.abspath(os.path.join(HERE, "..", "..", "addons", "lit"))
COPY = os.path.join(HERE, "addons", "lit")
godot = os.environ.get("GODOT_MONO")
if not godot:
    sys.exit("Set GODOT_MONO to a .NET Godot console executable.")


def copy_addon():
    shutil.rmtree(COPY, ignore_errors=True)
    shutil.copytree(SOURCE, COPY)


def import_project():
    subprocess.run([godot, "--headless", "--path", HERE, "--import"], check=True, timeout=120,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


copy_addon()
import_project()
write = "--generate" in sys.argv
generated = subprocess.run([godot, "--headless", "--path", HERE, "-s", "res://generate.gd", "--",
                            "out=" + os.path.join(SOURCE, "csharp"), *([] if write else ["check"])],
                           timeout=60).returncode
if generated:
    sys.exit("The generated C# does not match Lit. Run run.py --generate, then review the changes.")
copy_addon()
subprocess.run(["dotnet", "build", "-v", "q", "-nologo", HERE], check=True)
import_project()
if "--headless" in sys.argv:
    runs = [["--headless"]]
else:
    picked = [a.split("=", 1)[1] for a in sys.argv if a.startswith("--renderer=")]
    runs = [["--rendering-method", r, "--fixed-fps", "60", "--disable-vsync"] for r in picked or ["forward_plus", "mobile", "gl_compatibility"]]
failed = []
if subprocess.run([godot, "--headless", "-e", "--path", HERE, "--script", "res://version.gd"], timeout=60).returncode:
    failed.append("version.gd")
for mode in runs:
    print("RUN", *mode, flush=True)
    if subprocess.run([godot, *mode, "--path", HERE], timeout=180).returncode:
        failed.append(" ".join(mode))
sys.exit("Failed: " + "; ".join(failed) if failed else 0)
