#nullable disable
#pragma warning disable

using Godot;

namespace Lit;

[Tool, GlobalClass, Icon("res://addons/lit/icons/lit_line_light_2d.svg")]
public partial class LitLineLightNode2D : LitPositionalLightNode2D
{
    public LitLineLightNode2D() : base(LitLineLight.ScriptPath) { }
}
