#nullable disable
#pragma warning disable

using Godot;

namespace Lit;

[Tool, GlobalClass, Icon("res://addons/lit/icons/lit_point_light_2d.svg")]
public partial class LitPointLightNode2D : LitPositionalLightNode2D
{
    public LitPointLightNode2D() : base(LitPointLight.ScriptPath) { }
}
