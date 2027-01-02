# C# tests

Tests for Lit's C# files in `addons/lit/csharp`. This folder is its own Godot project, so
the main project doesn't need a C# solution.

You need the .NET version of Godot 4.8, the .NET 10 SDK and Python. Point `GODOT_MONO` at
the Godot console executable before running anything:

```
export GODOT_MONO="/path/to/Godot_v4.8-stable_mono_win64_console.exe"
```

## Lights, wrappers and the update tool

```
python Test/csharp/run.py
python Test/csharp/run.py --renderer=mobile
python Test/csharp/run.py --headless
```

It copies Lit into this folder, checks the generated files, builds the project and runs
the tests on Forward+, Mobile and Compatibility. Each run ends with
`RESULT passed=.. failed=..`, and the exit code is 0 when everything passes.
`--renderer=` picks one renderer and can be repeated. `--headless` skips the
rendering and shader precompile checks.

## Exports

```
python Test/csharp/export.py
```

It exports small test games and checks that the C# files are left out of GDScript projects
and kept in C# ones, and that Lit's lights work in every export mode. Each check prints
`PASS` or `FAIL`.

## After changing a Lit node

The `.g.cs` files are generated from the GDScript nodes. If you add, rename or remove an
exported property, `run.py` stops and says the generated C# doesn't match. Write the files
again and review the changes:

```
python Test/csharp/run.py --generate
```
