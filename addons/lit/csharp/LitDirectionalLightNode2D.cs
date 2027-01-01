#nullable disable
#pragma warning disable

using Godot;

namespace Lit;

[Tool, GlobalClass, Icon("res://addons/lit/icons/lit_directional_light_2d.svg")]
public partial class LitDirectionalLightNode2D : LitLightNode2D
{
    public LitDirectionalLightNode2D() : base(LitDirectionalLight.ScriptPath) { }
}
