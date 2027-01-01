#nullable disable
#pragma warning disable

using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Lit;

public partial class Tests
{
    private static LightOccluder2D Box() => new()
    {
        Occluder = new OccluderPolygon2D { Polygon = new Vector2[] { new(40, -20), new(60, -20), new(60, 20), new(40, 20) } },
    };

    private static Node2D Caster(bool csharp, bool exclude, float energy = 3f)
    {
        Node2D light = csharp ? new LitPointLightNode2D() : Kinds[0].NewGd();
        void Put(string name, Variant value) => light.Set(csharp ? name.ToPascalCase() : name, value);
        light.Position = P;
        Put("range", 200f); Put("energy", energy); Put("shadow_enabled", true); Put("exclude_scene_occluders", exclude);
        return light;
    }

    private async Task Masks()
    {
        foreach ((string how, LitPointLightNode2D light, Action<LitPointLightNode2D> set) in new (string, LitPointLightNode2D, Action<LitPointLightNode2D>)[]
        {
            ("the property", new LitPointLightNode2D(), l => l.LightMask = 2),
            ("a Node2D variable", new LitPointLightNode2D(), l => ((Node2D)l).LightMask = 2),
            ("set_item_cull_mask", new LitPointLightNode2D(), l => l.LitNode.Call("set_item_cull_mask", 2)),
            ("Set", new LitPointLightNode2D(), l => l.Set("light_mask", 2)),
            ("Set on a subclass overriding _Set", new MaskOverride(), l => l.Set("light_mask", 2)),
        })
        {
            light.Position = P; AddChild(light); await Frames(2);
            float dark = Lum(P, 2);
            set(light);
            Check($"light mask through {how}, same frame", Lum(P, 2) > dark && Lum(P, 1) == dark, $"{Lum(P, 1)} {Lum(P, 2)}");
            await Frames(2);
            Check($"light mask through {how}", Lum(P, 2) > dark && Lum(P, 1) == dark, $"{Lum(P, 1)} {Lum(P, 2)}");
            Check($"light mask through {how}, read back", light.LightMask == 2 && light.LitNode.Call("get_item_cull_mask").AsInt32() == 2, $"{light.LightMask}");
            light.Free(); await Frames(2);
        }
    }

    private async Task LateOwner()
    {
        Vector2 probe = P + new Vector2(100, 0);
        var lit = new float[2];
        for (int i = 0; i < 2; i++)
        {
            var root = new Node2D(); var holder = new Node2D(); Node2D light = Caster(i == 1, true); LightOccluder2D box = Box(); box.Position = P;
            root.AddChild(holder); holder.AddChild(light); root.AddChild(box); AddChild(root); await Frames(3);
            float before = Lum(probe);
            light.Owner = root; await Frames(3);
            lit[i] = Lum(probe);
            Check($"owner set late changes the exclusion ({(i == 1 ? "C#" : "GDScript")})", lit[i] > before, $"{before} {lit[i]}");
            root.Free(); await Frames(2);
        }
        Check("owner set late matches GDScript", lit[0] == lit[1]);
    }

    private async Task PathSameFrame()
    {
        var net = new LitLineLightNode2D(); Setup(net, true); Path2D path = Bend(); net.AddChild(path); AddChild(net); await Frames(3);
        float[] before = Samples();
        path.Position += new Vector2(40, 60);
        float[] now = Samples();
        await Frames(2);
        Check("path moved is seen in the same frame", !now.SequenceEqual(before) && now.SequenceEqual(Samples()));
        net.Free(); await Frames(2);
    }

    private void InnerWrites()
    {
        foreach (Kind kind in Kinds)
        {
            LitLightNode2D net = kind.New();
            net.LitNode.Set("energy", 4f); net.LitNode.Set("shadow_hardness", 0.25f);
            var copy = (LitLightNode2D)net.Duplicate();
            Check($"{kind.Name} sees changes made in GDScript", net.Energy == 4f && net.ShadowHardness == 0.25f && net.Get("Energy").AsSingle() == 4f);
            Check($"{kind.Name} duplicates changes made in GDScript", copy.Energy == 4f && copy.LitNode.Get("energy").AsSingle() == 4f);
            net.Free(); copy.Free();
        }
    }

    private async Task ScriptSwaps()
    {
        int Lights() => GetTree().GetNodesInGroup("lit_lights").Count;
        Script Cs(string name) => GD.Load<Script>($"res://addons/lit/csharp/{name}.cs");
        float dark = Lum(P);
        foreach (string from in new[] { "LitPointLightNode2D", "LitLineLightNode2D" })
        {
            var node = new Node2D(); ulong id = node.GetInstanceId(); node.Position = P; AddChild(node);
            node.SetScript(Cs(from)); await Frames(3);
            var light = (Node2D)InstanceFromId(id);
            light.SetScript(Cs("LitSpotLightNode2D")); await Frames(3);
            var spot = InstanceFromId(id) as LitSpotLightNode2D;
            Check($"{from} swapped to a spot light", spot != null && Lights() == 1 && spot.GetChildCount(true) == 1
                && spot.LitNode.GetScript().As<Script>().ResourcePath.GetFile() == "lit_spot_light_2d.gd", $"lights={Lights()}");
            if (spot != null)
            {
                spot.SpotAngle = 10f;
                Check($"{from} swapped light obeys its new settings", spot.LitNode.Get("spot_angle").AsSingle() == 10f);
                spot.AddChild(new Path2D());
            }
            ((Node2D)InstanceFromId(id)).SetScript(default); await Frames(3);
            Check($"{from} light goes with its script", Lights() == 0 && Lum(P) == dark, $"lights={Lights()} {Lum(P)}");
            ((Node2D)InstanceFromId(id)).Free(); await Frames(2);
        }
    }

    private void Events()
    {
        int heard = 0;
        Action handler = () => heard++;
        Node manager = LitManager.LitNode;
        void Emit() => manager.EmitSignal("precompile_finished");
        LitManager.PrecompileFinished -= handler;
        LitManager.PrecompileFinished += handler; LitManager.PrecompileFinished += handler;
        Emit(); Check("LitManager event subscribed twice still arrives", heard >= 1, $"{heard}");
        heard = 0; LitManager.PrecompileFinished -= handler; Emit();
        Check("LitManager event stays until every unsubscribe", heard == 1, $"{heard}");
        heard = 0; LitManager.PrecompileFinished -= handler; Emit();
        Check("LitManager event goes after the last unsubscribe", heard == 0, $"{heard}");
    }

    private void PrecompileScan()
    {
        var config = GD.Load<GDScript>("res://addons/lit/editor/lit_precompile_config.gd");
        string Scan(Node2D light)
        {
            var root = new Node2D(); root.AddChild(light); var sprite = LitSprite.Create(); root.AddChild(sprite.LitNode);
            light.Owner = root; sprite.LitNode.Owner = root;
            var scene = new PackedScene(); scene.Pack(root); ResourceSaver.Save(scene, "user://scan.tscn"); root.Free();
            Variant found = config.Call("scan_begin");
            config.Call("scan_scene", found, "user://scan.tscn");
            var keys = new[] { "receivers", "cone", "stoch", "lines", "masks" };
            return string.Join(",", keys.Select(k => $"{k}={found.AsGodotDictionary()[k]}"));
        }
        foreach (Kind kind in Kinds)
            foreach ((string what, string name, Variant value) in new (string, string, Variant)[] { ("defaults", "energy", 2f), ("stochastic", "shadow_algorithm", 2), ("shadow mask", "shadow_mask", 3), ("exclusion", "exclude_scene_occluders", true) })
            {
                Node2D gd = kind.NewGd(); gd.Set(name, value);
                LitLightNode2D net = kind.New(); net.Set(name.ToPascalCase(), value);
                string want = Scan(gd), got = Scan(net);
                Check($"precompile scan of a {kind.Name} light, {what}", want == got, $"gd={want} cs={got}");
            }
    }

    private async Task ExclusionRendering(Func<string, Task<Image>> shoot)
    {
        async Task<Image[]> Run(bool csharp)
        {
            var root = new Node2D(); Node2D light = Caster(csharp, false); LightOccluder2D box = Box(); box.Position = P;
            var elsewhere = new Node2D(); elsewhere.AddChild(Caster(csharp, true, 0f)); root.AddChild(elsewhere);
            root.AddChild(light); root.AddChild(box); light.Owner = root; box.Owner = root; AddChild(root);
            Image off = await shoot(null);
            light.Set(csharp ? "ExcludeSceneOccluders" : "exclude_scene_occluders", true);
            Image on = await shoot(null);
            root.Free(); await Frames(2);
            root = new Node2D(); Node2D a = Caster(csharp, true), b = Caster(csharp, false, 0f); box = Box();
            root.AddChild(a); root.AddChild(b); b.AddChild(box);
            foreach (Node n in new Node[] { a, b, box }) n.Owner = root;
            AddChild(root);
            Image under = await shoot(null);
            root.Free(); await Frames(2);
            return new[] { off, on, under };
        }
        Image[] want = await Run(false), got = await Run(true);
        bool Same(int i) => want[i].GetData().SequenceEqual(got[i].GetData());
        Check("exclusion changes the picture", !want[0].GetData().SequenceEqual(want[1].GetData()));
        Check("exclusion off renders like GDScript", Same(0));
        Check("exclusion turned on renders like GDScript", Same(1));
        Check("exclusion of an occluder under another light renders like GDScript", Same(2));
    }
}
