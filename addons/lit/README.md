# Lit

**Drop-in 2D lighting for Godot 4 - with no light limit.** ([Docs](https://fadinglantern.com/docs/lit))

Lit is an alongside replacement for Godot's built-in 2D lights. It keeps the parts you
like (add a node, set some values, done) and fixes the part you don't: the hard cap of
~15 lights per object. Light a whole scene with as many lights as you want, get real soft
shadows, and stack on a pile of post-processing - all without leaving the node workflow.

*▶ [Watch the tech demo](https://www.youtube.com/watch?v=mWrhQRTlI8w)*

> **Requires Godot 4.5+.** Forward+ and Mobile are fully supported. Compatibility works on desktop OpenGL, where shaders compile more slowly on first use; web and GLES phones aren't supported yet.

---

## Support

Lit is made and maintained by **Fading Lantern Games**. Questions, bugs, or just want to
show off what you built? Come hang out in our Discord:

**→ https://discord.gg/nfqeRGnM7P**

Prefer videos? Subscribe on YouTube:

**→ https://www.youtube.com/@FadingLanternGames**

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
[C# guide](csharp/README.md) for setup and examples. GDScript projects don't need to do
anything.

---

## Contributing

Lit is open source and we'd love the help. Found a bug, have an idea, or want to build out a
feature? Open an issue or pull request on GitHub:

**→ https://github.com/shawndeprey/lit**

Want to talk an idea through first? The [Discord](https://discord.gg/nfqeRGnM7P) is the
quickest way to reach us.

---

## License

Lit is free and open-source under the **MIT License** - use it in anything, commercial or
not, no credit required. See the [`LICENSE`](LICENSE) file for the details.


---

## Shader precompilation

Shader precompilation is off by default. Turn on `lit/startup/precompile_shaders` in
**Project Settings → Lit → Startup** to use it. While it's off, each shader compiles the
first time it's needed, which can cause a short hitch.

With it on, the first time your game runs on a machine, Lit prepares that machine to run
your lighting. A GPU can only run machine code built for it, and that code can't ship in a
download; games that build it mid-play are the ones that hitch the first time an
effect appears on screen. So Lit builds all of it up front: the player's graphics
driver translates every lighting and shadow shader into machine code for that exact
GPU, saved as a cache in the game's user data folder (the pipeline cache file is
literally named after the graphics card it was built for). What that preparation gets
you:

- **No lighting stutter, ever.** Every lighting and shadow shader's machine code is
  on disk before play begins; from then on, launches just load the cache. Post effects
  saved in your scenes are included. (The one exception is a post effect you add purely
  from code: Lit can't see it ahead of time, so it compiles on first use. If you need it
  hitch-free, add it once during your own loading flow.)
- **Every moment covered, not just the common ones.** Lit swaps shaders as your game
  changes state (a masked light appears, a shadow algorithm changes) - lazily-built
  caches hitch exactly there; a complete one never does.
- **Once per machine.** Precompilation returns only when the shaders change (a game
  update or a new Lit version).
- **Same fps.** Shaders run at whatever speed the card runs them - preparation just
  moves the build cost out of gameplay.

In the editor the same warm-up always happens silently in the background, so this setting
only affects the running game. You choose how it runs:

**Synchronous (the default once it's on).** A **Lit Shaders Precompiling** screen covers the game
until every shader is built - the classic "preparing shaders" boot screen. The build
runs inside the game itself, so everything is in memory when the screen lifts: the
first session is as clean as every later one.

**Asynchronous** (`lit/startup/precompile_async`). The game starts immediately and
plays normally while hidden worker processes build the shaders into the on-disk
caches; a small floating progress box shows the countdown. One worker starts for every
3 hardware threads of the player's CPU, up to `lit/startup/precompile_max_workers`
(8 by default, 1 to 16). The graphics driver builds one shader at a time per process,
so the build finishes about as many times faster as there are workers. Each worker is
a whole hidden copy of the game, so lower the cap if they cost too much memory or
frame rate while the build runs.
The game's own frames never wait on that build. A graphics driver only picks its
cache up when a process starts, so the build pays off from the next launch on: in
this first session, shaders your scenes use still compile on the spot the first time
they appear (a menu scene typically hits one or two). This trades a guaranteed-clean
first session for an instant start.

**API-initiated.** Leave `lit/startup/precompile_shaders` off and run the same
worker-backed build yourself, wherever it fits your flow (a settings screen, behind
your own loader, after a "prepare shaders?" prompt):

```gdscript
if LitManager.precompile_shaders():          # false if one is already running
	LitManager.precompile_progress.connect(
		func(done, total, label): my_bar.value = float(done) / total)
	await LitManager.precompile_finished
```

**Precompile only what you use.** **Project → Tools → Generate Lit Precompile
Config** scans your scenes for actual Lit usage and writes the exact shader list to
`res://lit_precompile.cfg`. While that file exists, only what it names is built;
delete it to build everything again. Exports pack the file automatically. Regenerate
when your Lit usage changes - usage created purely from code is invisible to the
scan, and debug builds warn when a shader compiles outside the list.
