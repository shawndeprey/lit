#nullable disable
#pragma warning disable

using Godot;

namespace Lit;

public abstract partial class LitLight : LitHandle<Node2D>
{
    private protected LitLight(Node node, string scriptPath) : base(node, scriptPath) { }

    public int LightMask
    {
        get => LitNode.Call(LitMethods.GetItemCullMask).AsInt32();
        set => LitNode.Call(LitMethods.SetItemCullMask, value);
    }
}

public abstract partial class LitPositionalLight : LitLight
{
    private protected LitPositionalLight(Node node, string scriptPath) : base(node, scriptPath) { }
}

public sealed partial class LitPointLight : LitPositionalLight
{
    internal const string ScriptPath = "res://addons/lit/nodes/lit_point_light_2d.gd";

    private LitPointLight(Node node) : base(node, ScriptPath) { }

    public static LitPointLight From(Node node) => new(node);
}

public sealed partial class LitSpotLight : LitPositionalLight
{
    internal const string ScriptPath = "res://addons/lit/nodes/lit_spot_light_2d.gd";

    private LitSpotLight(Node node) : base(node, ScriptPath) { }

    public static LitSpotLight From(Node node) => new(node);
}

public sealed partial class LitDirectionalLight : LitLight
{
    internal const string ScriptPath = "res://addons/lit/nodes/lit_directional_light_2d.gd";

    private LitDirectionalLight(Node node) : base(node, ScriptPath) { }

    public static LitDirectionalLight From(Node node) => new(node);
}

public sealed partial class LitLineLight : LitPositionalLight
{
    internal const string ScriptPath = "res://addons/lit/nodes/lit_line_light_2d.gd";

    private LitLineLight(Node node) : base(node, ScriptPath) { }

    public static LitLineLight From(Node node) => new(node);
}
