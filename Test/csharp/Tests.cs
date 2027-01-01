#nullable disable
#pragma warning disable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Lit;

public partial class Tests : Node2D
{
    private sealed record Kind(string Name, int Properties, Func<LitLightNode2D> New, Type Handle)
    {
        public Node2D NewGd() => (Node2D)GD.Load<GDScript>($"res://addons/lit/nodes/lit_{Name}_light_2d.gd").New().AsGodotObject();
        public object From(Node node) => Handle.GetMethod("From").Invoke(null, new object[] { node });
    }

    private static readonly Kind[] Kinds =
    {
        new("point", 25, () => new LitPointLightNode2D(), typeof(LitPointLight)),
        new("spot", 27, () => new LitSpotLightNode2D(), typeof(LitSpotLight)),
        new("directional", 20, () => new LitDirectionalLightNode2D(), typeof(LitDirectionalLight)),
        new("line", 32, () => new LitLineLightNode2D(), typeof(LitLineLight)),
    };

    private static readonly Vector2 P = new(300, 180);
    private int _passed, _failed;

    private void Check(string what, bool ok, string detail = "")
    {
        if (ok) _passed++; else _failed++;
        GD.Print($"{(ok ? "PASS" : "FAIL")} {what} {(ok ? "" : detail)}");
    }

    private float Lum(Vector2 p, int mask = 1) => GetNode("/root/LitManager").Call("sample_luminance", p, mask).AsSingle();
    private async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private static LitPointLightNode2D Net() => new() { Position = P, Range = 200f, Energy = 2f };

    private static void Setup(Node2D light, bool csharp)
    {
        void Put(string name, Variant value)
        {
            string key = csharp ? name.ToPascalCase() : name;
            if (light.Get(key).VariantType != Variant.Type.Nil) light.Set(key, value);
        }
        light.Position = P; light.Rotation = 0.3f;
        Put("range", 200f); Put("energy", 2f); Put("shadow_enabled", true); Put("color", new Color(1f, 0.6f, 0.2f));
        Put("spot_angle", 40f); Put("width", 6f); Put("glow", 0.5f); Put("source_radius", 12f); Put("source_angle", 3f);
    }

    private static Path2D Bend() => new() { Position = new Vector2(-40, 10), Curve = NewCurve() };

    private static Curve2D NewCurve()
    {
        var curve = new Curve2D();
        curve.AddPoint(new Vector2(-60, 0), null, new Vector2(30, -60));
        curve.AddPoint(new Vector2(60, 0), new Vector2(-30, -60), new Vector2(20, 40));
        curve.AddPoint(new Vector2(100, 60));
        return curve;
    }

    public override async void _Ready()
    {
        try
        {
            await Frames(3);
            foreach (Kind kind in Kinds)
            {
                Properties(kind);
                Inspector(kind);
                Handle(kind);
                WrappedMask(kind);
                SaveAndDuplicate(kind);
                await Matches(kind);
                await Leaving(kind);
            }
            Clamping();
            WrapperCoverage();
            foreach (Type type in Wrappers) WrapperProperties(type);
            await Receivers();
            PostChain();
            await Manager();
            await Masks();
            await LateOwner();
            await PathSameFrame();
            InnerWrites();
            await ScriptSwaps();
            Events();
            PrecompileScan();
            ScanPastOtherScripts();
            UpdateTool();
            await Lighting();
            await Paths();
            await Exclusion();
            if (DisplayServer.GetName() != "headless") { await Rendering(); await Precompile(); }
        }
        catch (Exception e) { Check("no exception", false, e.ToString()); }
        GD.Print($"RESULT passed={_passed} failed={_failed}");
        GetTree().Quit(_failed == 0 ? 0 : 1);
    }

    private static Variant Other(Variant v, string name) => v.VariantType switch
    {
        Variant.Type.Bool => !v.AsBool(),
        Variant.Type.Int => name is "blend_mode" or "texture_size_mode" or "close_mode" ? 1 : name == "shadow_algorithm" ? 2 : 3,
        Variant.Type.Float => 0.25f,
        Variant.Type.Color => new Color(0.1f, 0.2f, 0.3f),
        Variant.Type.Vector2 => new Vector2(5, 6),
        _ => new GradientTexture2D(),
    };

    private static bool Same(Variant a, Variant b) => a.VariantType == b.VariantType
        && (a.VariantType == Variant.Type.Float ? a.AsSingle() == b.AsSingle() : a.ToString() == b.ToString());

    private void Properties(Kind kind)
    {
        Node2D gd = kind.NewGd();
        LitLightNode2D net = kind.New();
        Node2D handleNode = kind.NewGd();
        object handle = kind.From(handleNode);
        int seen = 0;
        foreach (var prop in gd.GetPropertyList())
        {
            var usage = prop["usage"].As<PropertyUsageFlags>();
            string name = prop["name"].AsString();
            if (!usage.HasFlag(PropertyUsageFlags.ScriptVariable) || !usage.HasFlag(PropertyUsageFlags.Storage) || name == "lit_version") continue;
            seen++;
            string pascal = name.ToPascalCase();
            Variant def = gd.Get(name), other = Other(def, name);
            Variant declared = ((Script)net.GetScript()).GetPropertyDefaultValue(pascal);
            Check($"{kind.Name} {name} default", Same(net.Get(pascal), def) && Same(declared, def), $"gd={def} net={net.Get(pascal)} declared={declared}");
            net.Set(pascal, other);
            Check($"{kind.Name} {name} forwards", net.LitNode.Get(name).ToString() == other.ToString() && net.Get(pascal).ToString() == other.ToString(), $"want={other} inner={net.LitNode.Get(name)}");
            PropertyInfo info = kind.Handle.GetProperty(pascal);
            handleNode.Set(name, other);
            object got = info?.GetValue(handle);
            Check($"{kind.Name} {name} handle reads", info != null && !Equals(got, null));
            if (info != null)
            {
                handleNode.Set(name, def);
                info.SetValue(handle, got);
                Check($"{kind.Name} {name} handle writes", handleNode.Get(name).ToString() == other.ToString());
            }
        }
        Check($"{kind.Name} property count", seen == kind.Properties, $"seen={seen}");
        gd.Free(); handleNode.Free(); net.Free();
    }

    private static Dictionary<string, string> Shown(Node2D light)
    {
        var shown = new Dictionary<string, string>();
        string group = "";
        foreach (var prop in light.GetPropertyList())
        {
            var usage = prop["usage"].As<PropertyUsageFlags>();
            if (usage.HasFlag(PropertyUsageFlags.Category)) group = "";
            else if (usage.HasFlag(PropertyUsageFlags.Group)) group = prop["name"].AsString();
            else if (usage.HasFlag(PropertyUsageFlags.ScriptVariable) && usage.HasFlag(PropertyUsageFlags.Storage))
            {
                var hint = prop["hint"].As<PropertyHint>();
                string text = hint == PropertyHint.Range ? prop["hint_string"].AsString() : "";
                shown[prop["name"].AsString().ToPascalCase()] = $"{group}|{usage & (PropertyUsageFlags.Editor | PropertyUsageFlags.ReadOnly)}|{hint}|{text}";
            }
        }
        shown.Remove("LitVersion");
        return shown;
    }

    private void Inspector(Kind kind)
    {
        Node2D gd = kind.NewGd();
        LitLightNode2D net = kind.New();
        void Compare(string state)
        {
            var want = Shown(gd); var got = Shown(net);
            string diff = string.Join("; ", want.Keys.Union(got.Keys).Where(k => want.GetValueOrDefault(k) != got.GetValueOrDefault(k))
                .Select(k => $"{k}: gd={want.GetValueOrDefault(k)} net={got.GetValueOrDefault(k)}"));
            Check($"{kind.Name} inspector {state}", want.Count == kind.Properties && diff == "", diff);
        }
        void Both(string name, Variant value) { gd.Set(name, value); net.Set(name.ToPascalCase(), value); }
        for (int algorithm = 0; algorithm < 3; algorithm++) { Both("shadow_algorithm", algorithm); Compare($"algorithm {algorithm}"); }
        if (kind.Name == "line")
        {
            Both("closed", true); Both("tessellate", true); Compare("closed and tessellated");
            gd.AddChild(Bend()); net.AddChild(Bend());
            gd.Call("is_curved"); net.LitNode.Call("is_curved");
            Compare("with a path");
            Path2D a = gd.GetChild<Path2D>(0), b = net.GetChild<Path2D>(0);
            gd.RemoveChild(a); net.RemoveChild(b); a.Free(); b.Free();
            Compare("path removed");
        }
        gd.Free(); net.Free();
    }

    private void Handle(Kind kind)
    {
        foreach (Node other in Kinds.Where(k => k != kind).Select(k => (Node)k.NewGd()).Append(new Node2D()))
        {
            bool threw = false;
            try { kind.From(other); } catch (TargetInvocationException e) when (e.InnerException is ArgumentException) { threw = true; }
            Check($"{kind.Name} From rejects {other.GetScript().As<Script>()?.ResourcePath.GetFile() ?? "a plain node"}", threw);
            other.Free();
        }
    }

    private void SaveAndDuplicate(Kind kind)
    {
        LitLightNode2D a = kind.New();
        a.Energy = 0f; a.Enabled = false; a.LightMask = 6; a.ShadowAlgorithm = ShadowAlgorithm.Raymarched;
        void Kept(string how, LitLightNode2D b)
        {
            Check($"{kind.Name} {how}", b.GetType() == a.GetType() && b.GetChildCount(true) == 1 && b.Energy == 0f && !b.Enabled
                && b.LitNode.Get("energy").AsSingle() == 0f && b.LightMask == 6 && b.LitNode.Get("shadow_algorithm").AsInt32() == 0,
                $"children={b.GetChildCount(true)} energy={b.Energy} mask={b.LightMask}");
            b.Free();
        }
        Kept("duplicate", (LitLightNode2D)a.Duplicate());
        AddChild(a);
        var ps = new PackedScene();
        ps.Pack(a);
        Check($"{kind.Name} saves one node", ps.GetState().GetNodeCount() == 1, $"{ps.GetState().GetNodeCount()}");
        Kept("save and reload", ps.Instantiate<LitLightNode2D>());
        a.Free();
    }

    private void Clamping()
    {
        var line = new LitLineLightNode2D { Length = -5f, Width = -5f, Glow = 7f, TessellationSegments = 0 };
        Check("line clamps like GDScript", line.Length == 0f && line.Width == 0f && line.Glow == 1f && line.TessellationSegments == 2,
            $"{line.Length} {line.Width} {line.Glow} {line.TessellationSegments}");
        line.Free();
    }

    private float[] Samples() => Enumerable.Range(0, 48).Select(i => Lum(new Vector2(60 + i % 8 * 70, 40 + i / 8 * 55))).ToArray();

    private async Task Matches(Kind kind)
    {
        float[] dark = Samples();
        Node2D gd = kind.NewGd(); Setup(gd, false); AddChild(gd); await Frames(3);
        float[] want = Samples(); gd.Free(); await Frames(2);
        LitLightNode2D net = kind.New(); Setup(net, true); AddChild(net); await Frames(3);
        float[] got = Samples(); net.Free(); await Frames(2);
        Check($"{kind.Name} lights like GDScript at 48 points", want.SequenceEqual(got) && !want.SequenceEqual(dark));
        Check($"{kind.Name} light goes when freed", Samples().SequenceEqual(dark));
    }

    private async Task Leaving(Kind kind)
    {
        LitLightNode2D Make()
        {
            LitLightNode2D light = kind.New(); Setup(light, true);
            if (kind.Name == "line") light.AddChild(Bend());
            return light;
        }
        float[] dark = Samples();
        LitLightNode2D first = Make(); AddChild(first); await Frames(3);
        float[] lit = Samples();
        RemoveChild(first); await Frames(2);
        Check($"{kind.Name} goes dark outside the tree", Samples().SequenceEqual(dark));
        LitLightNode2D second = Make(); AddChild(second); await Frames(3);
        Check($"{kind.Name} second light works while the first is out", Samples().SequenceEqual(lit));
        second.Free(); AddChild(first); await Frames(3);
        Check($"{kind.Name} lights again after returning", Samples().SequenceEqual(lit));
        var holder = new Node2D(); AddChild(holder); first.Reparent(holder); await Frames(3);
        Check($"{kind.Name} survives reparenting", Samples().SequenceEqual(lit));
        holder.QueueFree(); await Frames(3);
        Check($"{kind.Name} goes with its freed parent", Samples().SequenceEqual(dark));
    }

    private async Task Paths()
    {
        Kind kind = Kinds.Single(k => k.Name == "line");
        Node2D gd = kind.NewGd(); Setup(gd, false);
        var net = new LitLineLightNode2D(); Setup(net, true);
        Path2D a = Bend(), b = Bend();
        var seen = new List<float[]>();
        async Task Step(string what, Action<Node2D, Path2D> change)
        {
            change(gd, a); change(net, b);
            AddChild(gd); await Frames(3); float[] want = Samples(); RemoveChild(gd); await Frames(2);
            AddChild(net); await Frames(3); float[] got = Samples();
            Check($"path {what}", want.SequenceEqual(got) && seen.All(s => !s.SequenceEqual(want)), $"same={want.SequenceEqual(got)}");
            seen.Add(want); RemoveChild(net); await Frames(2);
        }
        await Step("none", (l, p) => { });
        await Step("added", (l, p) => l.AddChild(p));
        await Step("moved", (l, p) => p.Position += new Vector2(30, 40));
        await Step("curve edited", (l, p) => p.Curve.SetPointPosition(2, new Vector2(140, -50)));
        await Step("curve replaced", (l, p) => { p.Curve = NewCurve(); p.Curve.AddPoint(new Vector2(150, 90)); });
        await Step("closed", (l, p) => l.Set(l == gd ? "closed" : "Closed", true));
        await Step("tessellated", (l, p) => { l.Set(l == gd ? "tessellate" : "Tessellate", true); l.Set(l == gd ? "tessellation_segments" : "TessellationSegments", 6); });
        await Step("light scaled", (l, p) => l.Scale = new Vector2(1.5f, 0.8f));

        AddChild(net); await Frames(3); float[] before = Samples();
        b.Position += new Vector2(0, -30); await Frames(1);
        Check("path moved while lit", !Samples().SequenceEqual(before));
        Check("path is not copied", net.LitNode.GetChildCount(true) == 0);
        var second = new Path2D(); net.AddChild(second);
        Check("path warns about a second path", net._GetConfigurationWarnings().Length == 1, string.Join("|", net._GetConfigurationWarnings()));
        net.MoveChild(second, 0);
        Check("path order is followed", !net.LitNode.Call("is_curved").AsBool() && net._GetConfigurationWarnings().Length == 2);
        second.Free();
        Check("path falls back when one is freed", net.LitNode.Call("is_curved").AsBool() && net._GetConfigurationWarnings().Length == 0);
        b.Owner = net;
        var ps = new PackedScene(); ps.Pack(net);
        var copy = ps.Instantiate<LitLineLightNode2D>();
        Check("path survives save and reload", ps.GetState().GetNodeCount() == 2 && copy.GetChildCount() == 1 && copy.LitNode.Call("is_curved").AsBool());
        copy.Free();
        async Task<float[]> FirstFrame(Node2D light)
        {
            var twin = (Node2D)light.Duplicate();
            AddChild(twin); await Frames(1); float[] lit = Samples();
            twin.Free(); await Frames(2); return lit;
        }
        RemoveChild(net); await Frames(2);
        a.Position = b.Position;
        float[] unlit = Samples(), wantTwin = await FirstFrame(gd), gotTwin = await FirstFrame(net);
        Check("path survives duplicate from its first frame", wantTwin.SequenceEqual(gotTwin) && !wantTwin.SequenceEqual(unlit));
        AddChild(net); await Frames(2);
        b.Free(); await Frames(2);
        Check("path removed goes straight", !net.LitNode.Call("is_curved").AsBool());
        net.Free(); gd.Free(); await Frames(2);
    }

    private async Task Lighting()
    {
        float dark = Lum(P);
        var net = Net(); AddChild(net); await Frames(3);
        net.LightMask = 2; await Frames(2);
        Check("LightMask property", Lum(P, 1) == dark && Lum(P, 2) > dark);
        net.Set("light_mask", 1); await Frames(2);
        Check("light_mask via Set", Lum(P, 1) > dark);
        net.Visible = false; await Frames(2);
        Check("hiding", Lum(P) == dark);
        net.Free(); await Frames(2);

        var f = new Flicker { Position = P, Range = 200f }; AddChild(f); await Frames(4);
        Check("subclass", f.LitNode.Get("energy").AsSingle() == 3f && Lum(P) > dark);
        f.Free(); await Frames(2);
    }

    private async Task Exclusion()
    {
        Vector2 probe = P + new Vector2(100, 0);
        foreach (bool subclass in new[] { false, true })
        {
            var root = new Node2D();
            LitPointLightNode2D light = subclass ? new Flicker() : new LitPointLightNode2D();
            light.Position = P; light.Range = 200f; light.Energy = 3f; light.ShadowEnabled = true;
            var occ = new LightOccluder2D { Position = P, Occluder = new OccluderPolygon2D { Polygon = new Vector2[] { new(40, -20), new(60, -20), new(60, 20), new(40, 20) } } };
            var holder = new Node2D();
            root.AddChild(holder); holder.AddChild(light); root.AddChild(occ);
            foreach (Node n in new Node[] { holder, light, occ }) n.Owner = root;
            AddChild(root); await Frames(3);
            float shadowed = Lum(probe);
            light.ExcludeSceneOccluders = true; await Frames(3);
            float open = Lum(probe);
            Check($"exclude scene occluders{(subclass ? " (subclass)" : "")}", open > shadowed, $"shadowed={shadowed} open={open}");
            var ps = new PackedScene(); ps.Pack(root);
            root.Free(); await Frames(2);
            Node copy = ps.Instantiate(); AddChild(copy); await Frames(3);
            int lights = GetTree().GetNodesInGroup("lit_lights").Count;
            Check("runtime Pack does not double the light", lights == 1 && Lum(probe) == open, $"lights={lights} lum={Lum(probe)} want={open}");
            var copied = copy.GetChild(0).GetChild<LitPointLightNode2D>(0);
            copied.SetProcess(false); copied.Enabled = false; await Frames(3);
            Check("reloaded light still obeys C#", copied.GetChildCount(true) == 1 && Lum(probe) < open, $"children={copied.GetChildCount(true)} lum={Lum(probe)}");
            copy.Free(); await Frames(2);
        }
    }

    private async Task Rendering()
    {
        var modulate = (Node)GD.Load<GDScript>("res://addons/lit/nodes/lit_canvas_modulate.gd").New().AsGodotObject();
        modulate.Set("color", new Color(0.05f, 0.05f, 0.05f)); AddChild(modulate);
        var sprite = (Node2D)GD.Load<GDScript>("res://addons/lit/nodes/lit_sprite_2d.gd").New().AsGodotObject();
        var img = Image.CreateEmpty(640, 360, false, Image.Format.Rgba8); img.Fill(Colors.White);
        sprite.Set("texture", ImageTexture.CreateFromImage(img)); sprite.Position = new Vector2(320, 180); AddChild(sprite);
        var wall = new Node2D(); AddChild(wall);
        wall.AddChild(new LightOccluder2D { Position = P, Occluder = new OccluderPolygon2D { Polygon = new Vector2[] { new(40, -20), new(60, -20), new(60, 20), new(40, 20) } } });
        async Task<Image> Shoot(string file)
        {
            await Frames(30); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Image shot = GetViewport().GetTexture().GetImage(); if (file != null) shot.SavePng($"res://render_{RenderingServer.GetCurrentRenderingMethod()}_{file}.png"); return shot;
        }
        Image dark = await Shoot(null);
        float Red(Image i, int dx) => i.GetPixel((int)P.X + dx, (int)P.Y).R;
        foreach (Kind kind in Kinds)
        {
            foreach (bool curved in kind.Name == "line" ? new[] { false, true } : new[] { false })
            {
                string name = curved ? "curved_line" : kind.Name;
                Node2D gd = kind.NewGd(); Setup(gd, false); if (curved) gd.AddChild(Bend()); AddChild(gd);
                Image a = await Shoot($"{name}_gdscript"); gd.Free();
                LitLightNode2D net = kind.New(); Setup(net, true); if (curved) net.AddChild(Bend()); AddChild(net);
                Image b = await Shoot($"{name}_csharp"); net.Free();
                Check($"{name} visibly renders", !dark.GetData().SequenceEqual(a.GetData()));
                Check($"{name} render identical to GDScript", a.GetData().SequenceEqual(b.GetData()));
                if (name == "point") Check("shadow renders behind the occluder", Red(b, 90) < Red(b, -90) * 0.6f, $"behind={Red(b, 90)} open={Red(b, -90)}");
            }
        }
        AddChild(new LitPointLightNode2D { Position = P, Energy = 2f });
        await PostRendering(Shoot);
        await ExclusionRendering(Shoot);
    }
}
