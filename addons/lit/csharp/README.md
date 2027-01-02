# Lit for C#

Lit itself is written in GDScript, and everything in it works from a C# project. This
folder adds typed C# access on top, so you don't have to go through `Get`, `Set` and
`Call`:

- **C# light nodes** you can add to scenes, create from code and extend.
- **Typed wrappers** for the Lit nodes that stay in GDScript: sprites, tilemaps,
  post-processing and the rest.
- **`LitManager`** as a typed static class.

It is optional. If your project only uses GDScript, ignore this folder: there is nothing
to set up, and exports leave these files out.

---

## Requirements

- The .NET version of Godot. Lit's C# files are tested on 4.6, 4.7 and 4.8.
- A C# solution in your project.

---

## Setup

1. Copy `addons/lit` into your project, the same way as for a GDScript project.
2. Create the C# solution: **Project → Tools → C# → Create C# solution**. Skip this if
   your project already has one.
3. Build it with the **Build Project** button at the top right of the editor.
4. Turn on **Lit** under **Project → Project Settings → Plugins**.

The four C# lights now show up in the Create Node dialog. Everything is in the `Lit`
namespace.

If you do these in another order, Godot may print an error that mentions
`p_element->data != this`. It comes from the engine, and Lit keeps working.

---

## Lights

| C# node | GDScript version |
|---|---|
| `LitPointLightNode2D` | `LitPointLight2D` |
| `LitDirectionalLightNode2D` | `LitDirectionalLight2D` |
| `LitSpotLightNode2D` | `LitSpotLight2D` |
| `LitLineLightNode2D` | `LitLineLight2D` |

Add them in the editor like any other node, or create them from code. They have the same
properties as the GDScript lights, in C# naming: `shadow_enabled` is `ShadowEnabled`.

```csharp
using Godot;
using Lit;

public partial class Level : Node2D
{
    public override void _Ready()
    {
        var torch = new LitPointLightNode2D
        {
            Position = new Vector2(300, 200),
            Color = Colors.Orange,
            Energy = 1.5f,
            Range = 400f,
            ShadowEnabled = true,
            ShadowAlgorithm = ShadowAlgorithm.Raymarched,
        };
        AddChild(torch);
    }
}
```

You can also extend them:

```csharp
using Godot;
using Lit;

[GlobalClass]
public partial class Torch : LitPointLightNode2D
{
    public override void _Process(double delta) =>
        Energy = (float)GD.RandRange(0.9, 1.2);
}
```

Add `[Tool]` to your class if its light should also show in the editor.

To bend a `LitLineLightNode2D`, give it a `Path2D` child, just like the GDScript version.
The **Add Path** button in the inspector works too.

---

## Everything else

The other Lit nodes stay in GDScript, so you add them to your scene as usual and wrap them
in code with `From`:

```csharp
using Godot;
using Lit;

public partial class Player : Node2D
{
    public override void _Ready()
    {
        LitSprite sprite = LitSprite.From(GetNode("Sprite"));
        sprite.EmissiveStrength = 0.5f;

        LitPostBloom bloom = LitPostBloom.From(GetNode("/root/Main/Post/Bloom"));
        bloom.Intensity = 1.2f;
    }
}
```

`From` throws an `ArgumentException` if the node isn't the type you asked for. The
wrapper's `LitNode` property gives you the real node back.

| Wrapper | Node |
|---|---|
| `LitSprite` | `LitSprite2D` |
| `LitAnimatedSprite` | `LitAnimatedSprite2D` |
| `LitTileMapLayer` | `LitTileMapLayer` |
| `LitCanvasModulate` | `LitCanvasModulate` |
| `LitPostProcess` | `LitPostProcess` |
| `LitPostBloom`, `LitPostCrt`, ... | The post effect with the same name |
| `LitPostEffect` | Any post effect, including your own |
| `LitPointLight`, `LitDirectionalLight`, `LitSpotLight`, `LitLineLight` | The GDScript light nodes |

The sprite, tilemap, modulate and post-processing wrappers can also make a new node with
`Create`. Add its `LitNode` to the tree:

```csharp
using Godot;
using Lit;

public partial class Look : Node2D
{
    public override void _Ready()
    {
        LitPostProcess post = LitPostProcess.Create();
        AddChild(post.LitNode);

        LitPostVignette vignette = LitPostVignette.Create();
        post.AddEffect(vignette);
    }
}
```

---

## LitManager

```csharp
using Godot;
using Lit;

public partial class StealthMeter : Node2D
{
    public override void _Process(double delta)
    {
        float light = LitManager.SampleLuminance(GlobalPosition);
        GD.Print(light > 0.5f ? "Spotted" : "Hidden");
    }
}
```

`LitManager` also has `PrecompileShaders()`, the `PrecompileProgress` and
`PrecompileFinished` events, and the current lighting settings. It only works while the
game is running, not in the editor.

---

## Good to know

- **Web:** Godot 4 can't export C# projects to the web. Use a GDScript project for web
  games.
- **Updating Lit:** build your C# solution before you run **Project → Tools → Update
  Project to Lit**. Scenes whose C# lights haven't been built are skipped and listed in
  the report.
- **Port Project to Lit** only changes `.gd` scripts. Update your C# scripts by hand.
- **Events:** adding the same handler to a `LitManager` event twice calls it once.
- **Don't edit the `.g.cs` files.** They are generated from Lit's GDScript nodes.
