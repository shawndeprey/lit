#nullable disable
#pragma warning disable

using Godot;

namespace Lit;

internal static class LitMethods
{
    public static readonly StringName GetItemCullMask = "get_item_cull_mask";
    public static readonly StringName SetItemCullMask = "set_item_cull_mask";
    public static readonly StringName GetLuminance = "get_luminance";
    public static readonly StringName RefreshLightRanges = "refresh_light_ranges";
    public static readonly StringName MakeMaterialUnique = "make_material_unique";
    public static readonly StringName AddEffect = "add_effect";
    public static readonly StringName ApplyParams = "apply_params";
}

public sealed partial class LitSprite
{
    public float GetLuminance() => LitNode.Call(LitMethods.GetLuminance).AsSingle();

    public void RefreshLightRanges() => LitNode.Call(LitMethods.RefreshLightRanges);

    public ShaderMaterial MakeMaterialUnique() => LitNode.Call(LitMethods.MakeMaterialUnique).As<ShaderMaterial>();
}

public sealed partial class LitAnimatedSprite
{
    public float GetLuminance() => LitNode.Call(LitMethods.GetLuminance).AsSingle();

    public void RefreshLightRanges() => LitNode.Call(LitMethods.RefreshLightRanges);

    public ShaderMaterial MakeMaterialUnique() => LitNode.Call(LitMethods.MakeMaterialUnique).As<ShaderMaterial>();
}

public sealed partial class LitTileMapLayer
{
    public void RefreshLightRanges() => LitNode.Call(LitMethods.RefreshLightRanges);

    public ShaderMaterial MakeMaterialUnique() => LitNode.Call(LitMethods.MakeMaterialUnique).As<ShaderMaterial>();
}

public sealed partial class LitPostProcess
{
    public void AddEffect(LitPostEffect effect) => LitNode.Call(LitMethods.AddEffect, effect.LitNode);
}

public partial class LitPostEffect
{
    public void ApplyParams() => LitNode.Call(LitMethods.ApplyParams);
}
