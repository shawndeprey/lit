#nullable disable
#pragma warning disable

using System.Linq;
using Godot;
using Lit;

public partial class Odd : Node2D
{
    [Export] public Texture2D ShadowMask { get; set; }
}

public partial class Tests
{
    private const string UpdateRoot = "user://update";

    private void WrappedMask(Kind kind)
    {
        LitLightNode2D net = kind.New();
        object handle = kind.From(net.LitNode);
        var mask = kind.Handle.GetProperty("LightMask");
        mask.SetValue(handle, 4);
        Check($"{kind.Name} wrapper around the inner light sets the real light mask", net.LightMask == 4 && net.LitNode.Call("get_item_cull_mask").AsInt32() == 4, $"{net.LightMask}");
        net.LightMask = 2;
        Check($"{kind.Name} wrapper around the inner light reads the real light mask", Equals(mask.GetValue(handle), 2), $"{mask.GetValue(handle)}");
        net.Free();
        Node2D gd = kind.NewGd();
        mask.SetValue(kind.From(gd), 4);
        Check($"{kind.Name} wrapper around a GDScript light sets its light mask", gd.LightMask == 4, $"{gd.LightMask}");
        gd.Free();
    }

    private void ScanPastOtherScripts()
    {
        var config = GD.Load<GDScript>("res://addons/lit/editor/lit_precompile_config.gd");
        string child = "user://scan_child.tscn", parent = "user://scan_parent.tscn";
        WriteScene(child, $"""
            [gd_scene format=3]
            [ext_resource type="Script" path="res://UpdateTests.cs" id="1"]
            [ext_resource type="Script" path="res://addons/lit/csharp/LitPointLightNode2D.cs" id="2"]
            [sub_resource type="GradientTexture2D" id="t"]
            [node name="Main" type="Node2D"]
            [node name="Odd" type="Node2D" parent="."]
            script = ExtResource("1")
            ShadowMask = SubResource("t")
            [node name="Light" type="Node2D" parent="."]
            script = ExtResource("2")
            ShadowAlgorithm = 2
            """);
        WriteScene(parent, $"""
            [gd_scene format=3]
            [ext_resource type="PackedScene" path="{child}" id="1"]
            [sub_resource type="GradientTexture2D" id="t"]
            [node name="Main" type="Node2D"]
            [node name="Child" parent="." instance=ExtResource("1")]
            [node name="Odd" parent="Child" index="0"]
            ShadowMask = SubResource("t")
            [node name="Light" parent="Child" index="1"]
            ShadowMask = 3
            [editable path="Child"]
            """);
        foreach ((string what, string path, string key) in new[] { ("script", child, "stoch"), ("override", parent, "masks") })
        {
            Variant found = config.Call("scan_begin");
            config.Call("scan_scene", found, path);
            Check($"precompile scan gets past another script's ShadowMask, {what}", found.AsGodotDictionary()[key].AsBool());
        }
    }

    private static void WriteScene(string path, string text)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        file.StoreString(text + "\n");
    }

    private Godot.Collections.Dictionary RunUpdate()
    {
        var tool = GD.Load<GDScript>("res://addons/lit/editor/lit_update_tool.gd");
        var migrations = new Godot.Collections.Array { GD.Load<GDScript>("res://rename_migration.gd").New() };
        var roots = new Godot.Collections.Array<string> { UpdateRoot };
        Variant scan = tool.Call("scan", roots, migrations);
        return tool.Call("run", scan, "user://update_report.txt", migrations).AsGodotDictionary();
    }

    private static Node Reopen(string file) =>
        ResourceLoader.Load<PackedScene>($"{UpdateRoot}/{file}", "", ResourceLoader.CacheMode.ReplaceDeep).Instantiate();

    private void UpdateTool()
    {
        foreach (var name in LitNamesByProperty())
            Check($"{name.Key} converts to {name.Value} and back", name.Key.ToSnakeCase() == name.Value && name.Value.ToPascalCase() == name.Key);
        DirAccess.MakeDirRecursiveAbsolute(UpdateRoot);
        foreach (string old in DirAccess.GetFilesAt(UpdateRoot)) DirAccess.RemoveAbsolute($"{UpdateRoot}/{old}");
        WriteScene($"{UpdateRoot}/lights.tscn", """
            [gd_scene format=3]
            [ext_resource type="Script" path="res://addons/lit/csharp/LitPointLightNode2D.cs" id="1"]
            [ext_resource type="Script" path="res://addons/lit/nodes/lit_point_light_2d.gd" id="2"]
            [sub_resource type="Animation" id="a"]
            tracks/0/type = "value"
            tracks/0/path = NodePath("Cs:OldJitter")
            tracks/0/keys = {
            "times": PackedFloat32Array(0),
            "transitions": PackedFloat32Array(1),
            "update": 0,
            "values": [0.5]
            }
            [sub_resource type="AnimationLibrary" id="l"]
            _data = {
            "move": SubResource("a")
            }
            [node name="Main" type="Node2D"]
            [node name="Cs" type="Node2D" parent="."]
            script = ExtResource("1")
            OldJitter = 0.7
            OldBoost = 1.5
            Range = 321.0
            [node name="Gd" type="Node2D" parent="."]
            script = ExtResource("2")
            old_jitter = 0.7
            old_boost = 1.5
            range = 321.0
            [node name="Player" type="AnimationPlayer" parent="."]
            libraries/ = SubResource("l")
            """);
        WriteScene($"{UpdateRoot}/parent.tscn", $"""
            [gd_scene format=3]
            [ext_resource type="PackedScene" path="{UpdateRoot}/lights.tscn" id="1"]
            [node name="Parent" type="Node2D"]
            [node name="Lights" parent="." instance=ExtResource("1")]
            [node name="Cs" parent="Lights" index="0"]
            OldJitter = 0.9
            [editable path="Lights"]
            """);
        WriteScene($"{UpdateRoot}/newer.tscn", """
            [gd_scene format=3]
            [ext_resource type="Script" path="res://addons/lit/csharp/LitPointLightNode2D.cs" id="1"]
            [node name="Main" type="Node2D"]
            script = ExtResource("1")
            lit_version = "99.0.0"
            Range = 321.0
            """);
        string newer = FileAccess.GetFileAsString($"{UpdateRoot}/newer.tscn");
        var result = RunUpdate();
        string report = string.Join("\n", result["report"].AsStringArray());
        string current = GD.Load<GDScript>("res://addons/lit/runtime/lit_shader_library.gd").Call("_get_version").AsString();
        Node lights = Reopen("lights.tscn");
        Node cs = lights.GetNode("Cs"), gd = lights.GetNode("Gd");
        foreach (string name in new[] { "shadow_jitter", "energy", "range", "lit_version" })
        {
            Variant want = gd.Get(name), got = cs.Get(name == "lit_version" ? name : name.ToPascalCase());
            Check($"update tool gives a C# light the same {name} as a GDScript light", Same(want, got), $"gd={want} cs={got}\n{report}");
        }
        Check("update tool carries the renamed value over", Mathf.IsEqualApprox(cs.Get("ShadowJitter").AsSingle(), 0.7f) && Mathf.IsEqualApprox(cs.Get("Energy").AsSingle(), 3f), report);
        Check("update tool stamps a C# light", cs.Get("lit_version").AsString() == current, report);
        string track = lights.GetNode<AnimationPlayer>("Player").GetAnimation("move").TrackGetPath(0).ToString();
        Check("update tool renames a C# light's animation track", track == "Cs:ShadowJitter", track);
        lights.Free();
        Node parent = Reopen("parent.tscn");
        float over = parent.GetNode("Lights/Cs").Get("ShadowJitter").AsSingle();
        Check("update tool renames an override on an instanced C# light", Mathf.IsEqualApprox(over, 0.9f), $"{over}\n{report}");
        parent.Free();
        Check("update tool leaves a newer C# light alone", FileAccess.GetFileAsString($"{UpdateRoot}/newer.tscn") == newer && report.Contains("99.0.0"), report);
        Check("update tool reports the C# light by its own name", report.Contains("MIGRATED Cs:") && !report.Contains("_LitLight"), report);
        int again = RunUpdate()["changed_scenes"].AsGodotArray().Count;
        Check("update tool has nothing to do the second time", again == 0, $"{again}");
    }

    private static System.Collections.Generic.IEnumerable<(string Key, string Value)> LitNamesByProperty()
    {
        var names = typeof(LitLightNode2D).Assembly.GetType("Lit.LitNames").GetField("ByProperty").GetValue(null);
        return ((System.Collections.Generic.Dictionary<string, StringName>)names).Select(n => (n.Key, n.Value.ToString()));
    }
}
