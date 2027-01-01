#nullable disable
#pragma warning disable

using Godot;

public partial class MaskOverride : Lit.LitPointLightNode2D
{
    public override bool _Set(StringName property, Variant value) => false;
}
