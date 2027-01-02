<p align="center">
  <img src="branding/Lit-Logo-Text.png" alt="Lit" width="220">
</p>

<p align="center"><b>Drop-in 2D lighting for Godot 4 - with no light limit.</b></p>

<p align="center">
  <img alt="Godot 4.5+" src="https://img.shields.io/badge/Godot-4.5%2B-478CBF?logo=godotengine&logoColor=white">
  <img alt="License: MIT" src="https://img.shields.io/badge/License-MIT-ffca60">
  <a href="https://fadinglantern.com/docs/lit"><img alt="Docs" src="https://img.shields.io/badge/Docs-read-d9a441"></a>
  <a href="https://www.youtube.com/@FadingLanternGames"><img alt="YouTube" src="https://img.shields.io/badge/YouTube-subscribe-FF0000?logo=youtube&logoColor=white"></a>
</p>

<p align="center">
  <a href="https://discord.gg/nfqeRGnM7P">
	<img src="branding/Lit-Discord-CTA.svg" alt="The lantern's lit - come sit by the fire. Join the Fading Lantern Discord." width="830">
  </a>
</p>

---

Lit is an alongside replacement for Godot's built-in 2D lights. It keeps the parts you
like (add a node, set some values, done) and fixes the part you don't: the hard cap of
~15 lights per object. Light a whole scene with as many lights as you want, get real soft
shadows, and stack on a pile of post-processing - all without leaving the node workflow.

<p align="center">
  <a href="https://www.youtube.com/watch?v=mWrhQRTlI8w"><em>▶ Watch the tech demo</em></a>
</p>

> **Requires Godot 4.5+.** Forward+ and Mobile are fully supported. Compatibility works on desktop OpenGL, where shaders compile more slowly on first use; web and GLES phones aren't supported yet.

---

## Support

Lit is made and maintained by **Fading Lantern Games**. Questions, bugs, or just want to
show off what you built? Come hang out in our Discord:

**→ https://discord.gg/nfqeRGnM7P**

---

## Installation

**From the Godot Asset Library** *(recommended)*

1. In Godot, open the **Asset Store** tab (**AssetLib** in older versions), search for
   **Lit**, and download it.
2. Enable it under **Project → Project Settings → Plugins**.

**Manually**

1. Download this repo (Code → Download ZIP, or `git clone`).
2. Copy the **`addons/lit`** folder into your project's `addons/` folder.
3. Enable **Lit** under **Project → Project Settings → Plugins** (reload the project if asked).

---

## Quickstart ([Lit Docs](https://fadinglantern.com/docs/lit))

1. **Enable the plugin.** Project → Project Settings → Plugins → turn on **Lit**. Reload
   the project if Godot asks.
2. **Make it dark.** Add a **`LitCanvasModulate`** node to your scene and set its color to
   something dark. Your world is now in shadow, waiting to be lit. *(Use this instead of
   Godot's `CanvasModulate`, not alongside it.)*
3. **Let your art catch light.** Either drop in a **`LitSprite2D`** or a
   **`LitAnimatedSprite2D`** (both come ready to go), or select existing `Sprite2D` /
   `AnimatedSprite2D` / `TileMapLayer` / other 2D nodes and run
   **Project → Tools → Make Selected Nodes Lit**.
4. **Add a light.** Drop a **`LitPointLight2D`** over your art and watch it light up. Tweak
   color, energy, and range to taste.
5. **Want shadows?** On the light, tick **Shadow Enabled**. Then give the world something to
   block the light: add a `LightOccluder2D` to a sprite, or for tiles enable **SDF
   Collision** on your TileSet's occlusion layer. A sprite carrying the receiver
   material - `LitSprite2D`, tool-converted, or hand-assigned - never shadows itself:
   its occluder's shadow falls behind it (flip **Self Shadow** on the sprite if you
   want plain SDF shadowing back).
6. **Want a look?** Add a **`LitPostProcess`** node and switch on bloom, color grade, CRT,
   or any of the other effects.

That's it - everything updates live in the editor as you build.

---

## What you get

- **Uncapped lights & shadows.** No 15-light limit. Use as many as your scene needs.
- **Four light types.** Point, Directional (a sun), Spot (a cone), and Line (a tube of
  light you can bend).
- **Light textures (cookies).** Drop a texture on a point, spot or line light to shape it -
  window panes, canopy dapple, blinds - just like the engine's `PointLight2D` texture.
  **Texture Offset** slides the cookie off the node while shadows and shading stay
  put - cycle it and a hanging lamp swings.
- **Soft or hard shadows.** From razor-sharp to feathery, set per light.
- **Three shadow algorithms, per light.** **Cone Traced** (the default: a single
  signed-coverage cone march driven by a physical **Source Radius** - penumbras widen
  with distance, the umbra tapers closed behind small occluders, and an antumbra
  re-brightens, beyond Unreal's penumbra-only SDF shadows at a modest cost),
  **Raymarched** (the fastest, stylized option - penumbra shaped by the hardness
  slider alone), and **Stochastic** (splits the source into sampled sub-cones -
  ground truth, correct even where several occluders share one penumbra, with
  samples/jitter dials; a cone penumbra gate keeps its cost down outside true
  penumbra). Pick per light with the **Shadow Algorithm** dropdown.
- **Normal maps & specular, free.** Reads them straight from your `CanvasTexture` - no wiring.
- **Blinn–Phong or PBR.** Pick the lighting model in Project Settings → Lit. PBR adds
  optional metallic / roughness / AO inputs on the receiver material; switch back to
  Blinn–Phong any time and the extra maps are simply ignored.
- **Darkness & ambient.** One `LitCanvasModulate` node sets the mood for the whole scene.
- **Light masks.** Make a light affect only the things you want it to.
- **Negative lights.** Flip a light to *subtract* to carve pools of extra darkness.
- **Works on any 2D node.** Sprites, tilemaps, polygons - if it draws, it can be lit.
- **Live in the editor.** See your lighting while you build, no need to hit play.
- **20+ post-processing effects** on a single node: auto exposure (eye adaptation),
  bloom, threshold, color grade, LUT presets, vignette, CRT, VHS, film grain, chromatic
  aberration, posterize, pixelate, halftone, dither, outline, halation, letterbox,
  lens distortion, light leaks, glitch, and a focus/blur-to-sharpen dial.

---

## The nodes

| Node | What it does |
|---|---|
| `LitPointLight2D` | A light that shines in all directions from a point. |
| `LitDirectionalLight2D` | A sun - parallel light across the whole scene. |
| `LitSpotLight2D` | A cone of light you can aim. |
| `LitLineLight2D` | A line of light, straight or curved: lasers, tube lights, neon signs, light sabers. |
| `LitCanvasModulate` | Sets the scene's darkness/ambient color. |
| `LitSprite2D` | A `Sprite2D` that's already set up to receive light. |
| `LitAnimatedSprite2D` | An `AnimatedSprite2D` that's already set up to receive light, normal maps and all, frame by frame. |
| `LitTileMapLayer` | A `TileMapLayer` that's already set up to receive light. |
| `LitPostProcess` | The post-processing stack (bloom, grading, CRT, and friends). |
| `LitSplashScreen` | A drop-in branded splash (glitch-fade logo, skippable). |

---

## Good to know

- A Lit-lit object is lit **only** by Lit; a normal object is lit only by Godot's built-in
  `Light2D`. The two systems live side by side, so you can convert a project piece by piece.
- For **tilemaps to cast shadows**, the TileSet's occlusion layer needs **SDF Collision**
  turned on (it's off by default).
- **Curved line lights.** Select a `LitLineLight2D` and use **Add Path** in the inspector to
  pick a starting shape, or add a `Path2D` child yourself. The light follows the curve. Turn
  on **Closed** to join the ends into a loop.
- **Already have a project with Godot's own lights?** Commit it first, then run **Project →
  Tools → Port Project to Lit**. It converts lights, sprites, tilemaps and GDScript files.
  It's experimental and can't be undone, so check the changes it makes.
- **After installing a new Lit version**, run **Project → Tools → Update Project to Lit** to
  bring your scenes up to date.
- **Animated sprites with normal maps.** `LitAnimatedSprite2D` reads normal and specular
  maps from each frame's `CanvasTexture`, just like `LitSprite2D`. For a sprite sheet, put
  the diffuse, normal, and specular sheets on **one** `CanvasTexture`, save it as a
  resource, and point the SpriteFrames panel's **Create Frames from Sprite Sheet** at it:
  every frame becomes an `AtlasTexture` over that `CanvasTexture`. Don't go the other way
  round - a `CanvasTexture` whose *own* slots are `AtlasTexture`s makes Godot sample the
  whole sheet instead of the region (that's an engine limitation, and it bites plain
  `Sprite2D` too).

---

## Using C#

Lit works in C# projects and comes with typed C# lights and wrappers. See the
[C# guide](addons/lit/csharp/README.md) for setup and examples. GDScript projects don't
need to do anything.

---

## Contributing

Lit is open source and we'd love the help. Found a bug, have an idea, or want to build out a
feature? Open an issue or pull request right here on GitHub.

Want to talk an idea through first? The [Discord](https://discord.gg/nfqeRGnM7P) is the
quickest way to reach us.

---

## License

Lit is free and open-source under the **MIT License** - use it in anything, commercial or
not, no credit required. See the [`LICENSE`](LICENSE) file for the details.
