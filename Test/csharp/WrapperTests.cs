#nullable disable
#pragma warning disable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Lit;

public partial class Tests
{
    private static readonly Type[] Wrappers = typeof(LitSprite).Assembly.GetTypes()
        .Where(t => t.Namespace == "Lit" && t.GetMethod("Create", BindingFlags.Public | BindingFlags.Static) != null).ToArray();

    private static Node NodeOf(object wrapper) => (Node)wrapper.GetType().GetProperty("LitNode").GetValue(wrapper);

    private static object Make(Type type) => type.GetMethod("Create").Invoke(null, null);

    private static object Wrap(Type type, Node node) =>
        type.GetMethod("From", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Invoke(null, new object[] { node });

    private void WrapperCoverage()
    {
        var wrapped = new HashSet<string>();
        foreach (Type type in Wrappers)
        {
            Node node = NodeOf(Make(type));
            wrapped.Add(node.GetScript().As<Script>().ResourcePath);
            node.Free();
        }
        foreach (string folder in new[] { "res://addons/lit/nodes/", "res://addons/lit/nodes/post/" })
            foreach (string file in DirAccess.GetFilesAt(folder).Where(f => f.EndsWith(".gd") && !f.Contains("_light_2d")
                && f is not ("lit_post_effect.gd" or "lit_precompile_overlay.gd" or "lit_splash_screen.gd")))
                Check($"wrapper exists for {file}", wrapped.Contains(folder + file));
    }

    private void WrapperProperties(Type type)
    {
        object made = Make(type);
        Node node = NodeOf(made);
        object wrapper = Wrap(type, node);
        var names = new HashSet<string>();
        foreach (var prop in node.GetPropertyList())
        {
            var usage = prop["usage"].As<PropertyUsageFlags>();
            string name = prop["name"].AsString();
            if (!usage.HasFlag(PropertyUsageFlags.ScriptVariable) || !usage.HasFlag(PropertyUsageFlags.Storage) || name == "lit_version") continue;
            names.Add(name.ToPascalCase());
            PropertyInfo info = type.GetProperty(name.ToPascalCase());
            if (info == null) { Check($"{type.Name}.{name} exists", false); continue; }
            Variant def = node.Get(name), other = name == "preset" ? 5 : Other(def, name);
            object before = info.GetValue(wrapper);
            node.Set(name, other);
            object read = info.GetValue(wrapper);
            string stored = node.Get(name).ToString();
            node.Set(name, def);
            bool restored = Equals(info.GetValue(wrapper), before);
            info.SetValue(wrapper, read);
            Check($"{type.Name}.{name} reads and writes", restored && !Equals(before, read) && node.Get(name).ToString() == stored && stored == other.ToString(),
                $"before={before} read={read} stored={stored} other={other}");
        }
        string[] declared = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).Where(n => n != "LitNode").ToArray();
        Check($"{type.Name} has exactly the GDScript settings", names.SetEquals(declared), string.Join(",", declared.Except(names)));
        node.Free();
        foreach (Type wrong in Wrappers.Where(t => t != type).Take(3).Append(null))
        {
            Node bad = wrong == null ? new Node2D() : NodeOf(Make(wrong));
            bool threw = false;
            try { Wrap(type, bad); } catch (TargetInvocationException e) when (e.InnerException is ArgumentException) { threw = true; }
            Check($"{type.Name} rejects {wrong?.Name ?? "a plain node"}", threw);
            bad.Free();
        }
    }

    private static Texture2D White(int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8); image.Fill(Colors.White);
        return ImageTexture.CreateFromImage(image);
    }

    private async Task Receivers()
    {
        var modulate = LitCanvasModulate.Create();
        modulate.Color = new Color(0.1f, 0.1f, 0.1f); modulate.AmbientEnergy = 0.5f; AddChild(modulate.LitNode); await Frames(3);
        float dim = LitManager.SampleLuminance(P);
        modulate.AmbientEnergy = 1f; await Frames(2);
        Check("LitCanvasModulate changes the ambient light", LitManager.SampleLuminance(P) > dim);

        var sprite = LitSprite.Create(); sprite.LitNode.Texture = White(32); sprite.LitNode.Position = P;
        var animated = LitAnimatedSprite.Create(); var frames = new SpriteFrames(); frames.AddFrame("default", White(32));
        animated.LitNode.SpriteFrames = frames; animated.LitNode.Position = P;
        var tiles = LitTileMapLayer.Create();
        AddChild(sprite.LitNode); AddChild(animated.LitNode); AddChild(tiles.LitNode);
        var light = Net(); AddChild(light); await Frames(3);
        foreach ((string name, Node node, Func<float> lum) in new (string, Node, Func<float>)[] { ("LitSprite", sprite.LitNode, sprite.GetLuminance), ("LitAnimatedSprite", animated.LitNode, animated.GetLuminance) })
        {
            float want = node.Call("get_luminance").AsSingle();
            Check($"{name} GetLuminance", lum() == want && want > 0.2f, $"want={want} got={lum()}");
        }
        light.RangeZMax = 5; await Frames(2);
        void Raise(CanvasItem item, int z) { item.ZIndex = z; }
        foreach ((string name, Node2D node, Action refresh, Func<ShaderMaterial> unique) in new (string, Node2D, Action, Func<ShaderMaterial>)[]
        {
            ("LitSprite", sprite.LitNode, sprite.RefreshLightRanges, sprite.MakeMaterialUnique),
            ("LitAnimatedSprite", animated.LitNode, animated.RefreshLightRanges, animated.MakeMaterialUnique),
            ("LitTileMapLayer", tiles.LitNode, tiles.RefreshLightRanges, tiles.MakeMaterialUnique),
        })
        {
            Variant Z() => node.GetInstanceShaderParameter("receiver_z").VariantType != Variant.Type.Nil
                ? node.GetInstanceShaderParameter("receiver_z") : ((ShaderMaterial)node.Material).GetShaderParameter("receiver_z");
            string before = Z().ToString();
            Raise(node, 9); string stale = Z().ToString(); refresh(); string after = Z().ToString();
            Check($"{name} RefreshLightRanges", stale == before && after != before && after.StartsWith("9"), $"{before} {stale} {after}");
            ShaderMaterial material = unique();
            Check($"{name} MakeMaterialUnique", material != null && material == node.Material && unique() == material);
        }
        foreach (Node n in new Node[] { light, sprite.LitNode, animated.LitNode, tiles.LitNode, modulate.LitNode }) n.Free();
        await Frames(2);
    }

    private void PostChain()
    {
        var chain = LitPostProcess.Create(); AddChild(chain.LitNode);
        var vignette = LitPostVignette.Create(); var bloom = LitPostBloom.Create();
        Node gdVignette = NodeOf(LitPostVignette.Create()), gdBloom = NodeOf(LitPostBloom.Create());
        var gdChain = LitPostProcess.Create();
        gdChain.LitNode.Call("add_effect", gdVignette); gdChain.LitNode.Call("add_effect", gdBloom);
        chain.AddEffect(vignette); chain.AddEffect(bloom);
        Check("LitPostProcess AddEffect orders like GDScript", chain.LitNode.GetChildCount() == 2
            && bloom.LitNode.GetIndex() == gdBloom.GetIndex() && vignette.LitNode.GetIndex() == gdVignette.GetIndex());
        var custom = (Node)GD.Load<GDScript>("res://custom_effect.gd").New().AsGodotObject();
        LitPostEffect wrapped = LitPostEffect.From(custom);
        chain.AddEffect(wrapped); wrapped.ApplyParams();
        Check("LitPostEffect accepts a custom effect", custom.GetIndex() == 2);
        Check("LitPostEffect accepts a built-in effect", LitPostEffect.From(bloom.LitNode).LitNode == bloom.LitNode);
        gdChain.LitNode.Free(); chain.LitNode.Free();
    }

    private async Task Manager()
    {
        Node manager = GetNode("/root/LitManager");
        Check("LitManager settings", (int)LitManager.LightingModel == manager.Get("lighting_model").AsInt32() && LitManager.ShadowStepsMax == manager.Get("shadow_steps_max").AsInt32()
            && LitManager.ShadowSamplesMax == manager.Get("shadow_samples_max").AsInt32() && LitManager.ShadowStepScaling == manager.Get("shadow_step_scaling").AsBool());
        manager.Set("lighting_model", 1); manager.Set("shadow_step_scaling", true);
        Check("LitManager settings follow changes", LitManager.LightingModel == LightingModel.Pbr && LitManager.ShadowStepScaling);
        manager.Set("lighting_model", 0); manager.Set("shadow_step_scaling", false);

        var method = manager.GetMethodList().Single(m => m["name"].AsString() == "sample_luminance");
        var args = method["args"].AsGodotArray<Godot.Collections.Dictionary>();
        var defaults = method["default_args"].AsGodotArray();
        ParameterInfo[] mine = typeof(LitManager).GetMethod("SampleLuminance").GetParameters();
        bool same = mine.Length == args.Count;
        for (int i = 0; same && i < mine.Length; i++)
        {
            same = mine[i].Name.ToPascalCase() == args[i]["name"].AsString().ToPascalCase();
            int d = i - (args.Count - defaults.Count);
            if (same && d >= 0) same = (mine[i].DefaultValue?.ToString() ?? "") == (defaults[d].VariantType == Variant.Type.Nil ? "" : defaults[d].ToString().TrimSuffix(".0"));
        }
        Check("LitManager SampleLuminance has GDScript's arguments and defaults", same, $"{args} {defaults}");

        var light = Net(); light.ShadowEnabled = true; light.RangeZMax = 5; light.LightMask = 2;
        var occ = new LightOccluder2D { Position = P, Occluder = new OccluderPolygon2D { Polygon = new Vector2[] { new(40, -20), new(60, -20), new(60, 20), new(40, 20) } } };
        AddChild(light); AddChild(occ); await Frames(3);
        Vector2 probe = P + new Vector2(100, 0);
        float dark = LitManager.SampleLuminance(probe, 1), shadowed = LitManager.SampleLuminance(probe, 2);
        Check("LitManager receiverMask", LitManager.SampleLuminance(P, 2) > LitManager.SampleLuminance(P, 1));
        Check("LitManager shadowIgnoreMask", LitManager.SampleLuminance(probe, 2, shadowIgnoreMask: 1) > shadowed);
        Check("LitManager excludeOccludersOf", LitManager.SampleLuminance(probe, 2, excludeOccludersOf: occ) > shadowed);
        Check("LitManager receiverZ", LitManager.SampleLuminance(P, 2, receiverZ: 9) == dark);
        light.Free(); occ.Free(); await Frames(2);

        var heard = new List<string>();
        Action<int, int, string> progress = (done, total, label) => heard.Add($"{done}/{total} {label}");
        Action finished = () => heard.Add("finished");
        LitManager.PrecompileProgress += progress; LitManager.PrecompileFinished += finished;
        manager.EmitSignal("precompile_progress", 2, 7, "x"); manager.EmitSignal("precompile_finished");
        LitManager.PrecompileProgress -= progress; LitManager.PrecompileFinished -= finished;
        manager.EmitSignal("precompile_progress", 3, 7, "y"); manager.EmitSignal("precompile_finished");
        Check("LitManager events arrive and unsubscribe", heard.SequenceEqual(new[] { "2/7 x", "finished" }), string.Join("|", heard));
        var busy = new Node(); manager.Set("_api_precompiler", busy);
        Check("LitManager PrecompileShaders reports busy", !LitManager.PrecompileShaders());
        manager.Set("_api_precompiler", default); busy.Free();

        manager.Name = "Elsewhere";
        bool threw = false;
        try { _ = LitManager.LightingModel; } catch (InvalidOperationException) { threw = true; }
        Check("LitManager explains a missing autoload", threw);
        manager.Name = "LitManager";
    }

    private static Variant Strong(Godot.Collections.Dictionary prop, Variant def)
    {
        string name = prop["name"].AsString();
        if (name == "preset") return 3;
        if (def.VariantType == Variant.Type.Bool) return true;
        if (def.VariantType == Variant.Type.Color) return new Color(0.9f, 0.3f, 0.2f);
        if (def.VariantType == Variant.Type.Float)
        {
            string[] range = prop["hint_string"].AsString().Split(',');
            float low = range[0].ToFloat(), high = range[1].ToFloat(), share = name is "threshold" or "zoom" ? 0.3f : 0.6f;
            return low + (high - low) * share;
        }
        return new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial };
    }

    private async Task PostRendering(Func<string, Task<Image>> shoot)
    {
        foreach (Type type in Wrappers.Where(t => t.IsSubclassOf(typeof(LitPostEffect))))
        {
            bool adapts = type == typeof(LitPostAutoExposure);
            Engine.TimeScale = adapts ? 1 : 0;
            Image plain = await shoot(null);
            var mine = (LitPostEffect)Make(type);
            string path = mine.LitNode.GetScript().As<Script>().ResourcePath, name = path.GetFile().TrimPrefix("lit_post_").TrimSuffix(".gd");
            async Task<Image> Render(bool csharp, string file)
            {
                var gdChain = (Node)GD.Load<GDScript>("res://addons/lit/nodes/lit_post_process.gd").New().AsGodotObject();
                var gd = (Node)GD.Load<GDScript>(path).New().AsGodotObject();
                var chain = LitPostProcess.Create(); var effect = (LitPostEffect)Make(type);
                foreach (var prop in gd.GetPropertyList())
                {
                    var usage = prop["usage"].As<PropertyUsageFlags>(); string setting = prop["name"].AsString();
                    if (!usage.HasFlag(PropertyUsageFlags.ScriptVariable) || !usage.HasFlag(PropertyUsageFlags.Storage) || setting is "lit_version" or "custom_texture") continue;
                    Variant value = Strong(prop, gd.Get(setting));
                    if (!csharp) { gd.Set(setting, value); continue; }
                    PropertyInfo info = type.GetProperty(setting.ToPascalCase());
                    object typed = info.PropertyType.IsEnum ? Enum.ToObject(info.PropertyType, value.AsInt32())
                        : info.PropertyType == typeof(bool) ? value.AsBool() : info.PropertyType == typeof(float) ? value.AsSingle()
                        : info.PropertyType == typeof(Color) ? value.AsColor() : value.As<Texture2D>();
                    info.SetValue(effect, typed);
                }
                if (csharp) { AddChild(chain.LitNode); chain.AddEffect(effect); gdChain.Free(); gd.Free(); }
                else { AddChild(gdChain); gdChain.Call("add_effect", gd); chain.LitNode.Free(); effect.LitNode.Free(); }
                if (adapts) await Frames(300);
                Image shot = await shoot($"effect_{name}_{file}");
                if (csharp) chain.LitNode.Free(); else gdChain.Free();
                return shot;
            }
            mine.LitNode.Free();
            Image want = await Render(false, "gdscript"), again = await Render(false, "gdscript"), got = await Render(true, "csharp");
            bool shimmers = name == "crt" && RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
            bool Same(Image a, Image b)
            {
                byte[] x = a.GetData(), y = b.GetData();
                return x.Length == y.Length && x.Zip(y).Count(v => v.First != v.Second) <= (shimmers ? x.Length / 500 : 0);
            }
            Check($"{name} effect renders the same twice", Same(want, again));
            Check($"{name} effect changes the picture", !Same(want, plain));
            Check($"{name} effect render identical to GDScript", Same(want, got));
        }
        Engine.TimeScale = 1;
    }

    private async Task Precompile()
    {
        var precompiler = GD.Load<GDScript>("res://addons/lit/runtime/lit_shader_precompiler.gd");
        string marker = precompiler.GetScriptConstantMap()["MARKER_PATH"].AsString();
        Godot.Collections.Array work = precompiler.Call("work_list").AsGodotArray();
        DirAccess.RemoveAbsolute(marker);
        var steps = new List<(int Done, int Total)>();
        int finished = 0;
        Action<int, int, string> onProgress = (done, total, label) => steps.Add((done, total));
        Action onFinished = () => finished++;
        LitManager.PrecompileProgress += onProgress; LitManager.PrecompileFinished += onFinished;
        Check("precompile starts", LitManager.PrecompileShaders());
        Check("precompile refuses a second start while running", !LitManager.PrecompileShaders());
        ulong start = Time.GetTicksMsec();
        int baked = 0;
        while (finished == 0 && Time.GetTicksMsec() - start < 90000)
        {
            await Frames(1);
            baked = Math.Max(baked, DirAccess.DirExistsAbsolute("user://lit_worker") ? DirAccess.GetFilesAt("user://lit_worker").Count(f => f.EndsWith(".done")) : 0);
        }
        await Frames(5);
        LitManager.PrecompileProgress -= onProgress; LitManager.PrecompileFinished -= onFinished;
        Check("precompile finishes once", finished == 1, $"{finished} after {Time.GetTicksMsec() - start} ms");
        Check("precompile workers report shaders", baked > 0, $"{baked}");
        Check("precompile progress counts up to the whole list", steps.Count > 1 && steps[^1] == (work.Count, work.Count)
            && steps.Zip(steps.Skip(1)).All(s => s.First.Done <= s.Second.Done), string.Join(" ", steps));
        Check("precompile records this renderer as done", precompiler.Call("marker_fresh", work).AsBool());
        GD.Print($"PRECOMPILE shaders={work.Count} ms={Time.GetTicksMsec() - start} steps={string.Join(" ", steps.Distinct())}");
    }
}
