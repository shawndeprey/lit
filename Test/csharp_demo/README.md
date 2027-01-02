# C# demo

A C# version of the integration test harness: the same menu and scenes, with Lit's C#
lights and C# scripts. Use it to try out C# support by hand, and to check that C# lights
still look the same as the GDScript ones.

You need the .NET version of Godot 4.8, the .NET 10 SDK and Python. Point `GODOT_MONO` at
the Godot console executable before running anything:

```
export GODOT_MONO="/path/to/Godot_v4.8-stable_mono_win64_console.exe"
```

## Play it

```
python Test/csharp_demo/run.py
python Test/csharp_demo/run.py --editor
python Test/csharp_demo/run.py --renderer=mobile
```

Each run rebuilds the demo in `project/` from the current Lit addon and the original
scenes, so new lights, settings and menu scenes are picked up on their own. Anything you
change in `project/` is lost on the next run. `--build` rebuilds it without opening it.

## Compare it with the original

```
python Test/csharp_demo/run.py --check
```

It plays the GDScript and C# versions, takes a picture of the menu, every scene and every
stage of the Old Showcase reel, and compares them. It takes about a minute, prints
`PASS` or `FAIL` for each picture and ends with `RESULT passed=.. failed=..`. The exit code
is 0 when everything passes. The pictures are saved in `shots/`.

The check moves the mouse cursor for the scenes whose light follows it, so leave the mouse
alone while it runs. Custom Shaders is animated by the clock, so its limit is looser.

## After changing a demo script

Scenes are converted automatically, but the scripts in `scripts/` are written by hand. If
an original `.gd` script changes, `run.py` prints a warning with its name. Update the C#
version to match, then run:

```
python Test/csharp_demo/run.py --accept --check
```

A new demo script that talks to Lit's lights also needs a C# version in `scripts/` and an
entry in `PORTED` in `run.py`. Scripts that aren't ported keep running as GDScript, such as
the custom sepia effect and the tilemap script, which extend Lit's GDScript nodes.
