using Godot;

namespace Lit;

public sealed partial class LitSprite : LitHandle<Sprite2D>
{
    private const string ScriptPath = "res://addons/lit/nodes/lit_sprite_2d.gd";

    private LitSprite(Node node) : base(node, ScriptPath) { }

    public static LitSprite From(Node node) => new(node);

    public static LitSprite Create() => new(New(ScriptPath));

    public float EmissiveStrength
    {
        get => LitNode.Get(LitNames.EmissiveStrength).AsSingle();
        set => LitNode.Set(LitNames.EmissiveStrength, value);
    }

    public int ReceiverMask
    {
        get => LitNode.Get(LitNames.ReceiverMask).AsInt32();
        set => LitNode.Set(LitNames.ReceiverMask, value);
    }

    public int ShadowIgnoreMask
    {
        get => LitNode.Get(LitNames.ShadowIgnoreMask).AsInt32();
        set => LitNode.Set(LitNames.ShadowIgnoreMask, value);
    }

    public bool SelfShadow
    {
        get => LitNode.Get(LitNames.SelfShadow).AsBool();
        set => LitNode.Set(LitNames.SelfShadow, value);
    }

    public float SpecularStrength
    {
        get => LitNode.Get(LitNames.SpecularStrength).AsSingle();
        set => LitNode.Set(LitNames.SpecularStrength, value);
    }

    public float SpecularK
    {
        get => LitNode.Get(LitNames.SpecularK).AsSingle();
        set => LitNode.Set(LitNames.SpecularK, value);
    }

    public float MetallicValue
    {
        get => LitNode.Get(LitNames.MetallicValue).AsSingle();
        set => LitNode.Set(LitNames.MetallicValue, value);
    }

    public float RoughnessValue
    {
        get => LitNode.Get(LitNames.RoughnessValue).AsSingle();
        set => LitNode.Set(LitNames.RoughnessValue, value);
    }

    public int ShadowSteps
    {
        get => LitNode.Get(LitNames.ShadowSteps).AsInt32();
        set => LitNode.Set(LitNames.ShadowSteps, value);
    }

    public float ShadowMinStep
    {
        get => LitNode.Get(LitNames.ShadowMinStep).AsSingle();
        set => LitNode.Set(LitNames.ShadowMinStep, value);
    }

    public float ShadowRamp
    {
        get => LitNode.Get(LitNames.ShadowRamp).AsSingle();
        set => LitNode.Set(LitNames.ShadowRamp, value);
    }

    public float DirectionalHorizontalScale
    {
        get => LitNode.Get(LitNames.DirectionalHorizontalScale).AsSingle();
        set => LitNode.Set(LitNames.DirectionalHorizontalScale, value);
    }
}

public sealed partial class LitAnimatedSprite : LitHandle<AnimatedSprite2D>
{
    private const string ScriptPath = "res://addons/lit/nodes/lit_animated_sprite_2d.gd";

    private LitAnimatedSprite(Node node) : base(node, ScriptPath) { }

    public static LitAnimatedSprite From(Node node) => new(node);

    public static LitAnimatedSprite Create() => new(New(ScriptPath));

    public float EmissiveStrength
    {
        get => LitNode.Get(LitNames.EmissiveStrength).AsSingle();
        set => LitNode.Set(LitNames.EmissiveStrength, value);
    }

    public int ReceiverMask
    {
        get => LitNode.Get(LitNames.ReceiverMask).AsInt32();
        set => LitNode.Set(LitNames.ReceiverMask, value);
    }

    public int ShadowIgnoreMask
    {
        get => LitNode.Get(LitNames.ShadowIgnoreMask).AsInt32();
        set => LitNode.Set(LitNames.ShadowIgnoreMask, value);
    }

    public bool SelfShadow
    {
        get => LitNode.Get(LitNames.SelfShadow).AsBool();
        set => LitNode.Set(LitNames.SelfShadow, value);
    }

    public float SpecularStrength
    {
        get => LitNode.Get(LitNames.SpecularStrength).AsSingle();
        set => LitNode.Set(LitNames.SpecularStrength, value);
    }

    public float SpecularK
    {
        get => LitNode.Get(LitNames.SpecularK).AsSingle();
        set => LitNode.Set(LitNames.SpecularK, value);
    }

    public float MetallicValue
    {
        get => LitNode.Get(LitNames.MetallicValue).AsSingle();
        set => LitNode.Set(LitNames.MetallicValue, value);
    }

    public float RoughnessValue
    {
        get => LitNode.Get(LitNames.RoughnessValue).AsSingle();
        set => LitNode.Set(LitNames.RoughnessValue, value);
    }

    public int ShadowSteps
    {
        get => LitNode.Get(LitNames.ShadowSteps).AsInt32();
        set => LitNode.Set(LitNames.ShadowSteps, value);
    }

    public float ShadowMinStep
    {
        get => LitNode.Get(LitNames.ShadowMinStep).AsSingle();
        set => LitNode.Set(LitNames.ShadowMinStep, value);
    }

    public float ShadowRamp
    {
        get => LitNode.Get(LitNames.ShadowRamp).AsSingle();
        set => LitNode.Set(LitNames.ShadowRamp, value);
    }

    public float DirectionalHorizontalScale
    {
        get => LitNode.Get(LitNames.DirectionalHorizontalScale).AsSingle();
        set => LitNode.Set(LitNames.DirectionalHorizontalScale, value);
    }
}

public sealed partial class LitTileMapLayer : LitHandle<TileMapLayer>
{
    private const string ScriptPath = "res://addons/lit/nodes/lit_tile_map_layer.gd";

    private LitTileMapLayer(Node node) : base(node, ScriptPath) { }

    public static LitTileMapLayer From(Node node) => new(node);

    public static LitTileMapLayer Create() => new(New(ScriptPath));

    public float EmissiveStrength
    {
        get => LitNode.Get(LitNames.EmissiveStrength).AsSingle();
        set => LitNode.Set(LitNames.EmissiveStrength, value);
    }

    public int ReceiverMask
    {
        get => LitNode.Get(LitNames.ReceiverMask).AsInt32();
        set => LitNode.Set(LitNames.ReceiverMask, value);
    }

    public int ShadowIgnoreMask
    {
        get => LitNode.Get(LitNames.ShadowIgnoreMask).AsInt32();
        set => LitNode.Set(LitNames.ShadowIgnoreMask, value);
    }

    public bool SelfShadow
    {
        get => LitNode.Get(LitNames.SelfShadow).AsBool();
        set => LitNode.Set(LitNames.SelfShadow, value);
    }

    public float SpecularStrength
    {
        get => LitNode.Get(LitNames.SpecularStrength).AsSingle();
        set => LitNode.Set(LitNames.SpecularStrength, value);
    }

    public float SpecularK
    {
        get => LitNode.Get(LitNames.SpecularK).AsSingle();
        set => LitNode.Set(LitNames.SpecularK, value);
    }

    public float MetallicValue
    {
        get => LitNode.Get(LitNames.MetallicValue).AsSingle();
        set => LitNode.Set(LitNames.MetallicValue, value);
    }

    public float RoughnessValue
    {
        get => LitNode.Get(LitNames.RoughnessValue).AsSingle();
        set => LitNode.Set(LitNames.RoughnessValue, value);
    }

    public int ShadowSteps
    {
        get => LitNode.Get(LitNames.ShadowSteps).AsInt32();
        set => LitNode.Set(LitNames.ShadowSteps, value);
    }

    public float ShadowMinStep
    {
        get => LitNode.Get(LitNames.ShadowMinStep).AsSingle();
        set => LitNode.Set(LitNames.ShadowMinStep, value);
    }

    public float ShadowRamp
    {
        get => LitNode.Get(LitNames.ShadowRamp).AsSingle();
        set => LitNode.Set(LitNames.ShadowRamp, value);
    }

    public float DirectionalHorizontalScale
    {
        get => LitNode.Get(LitNames.DirectionalHorizontalScale).AsSingle();
        set => LitNode.Set(LitNames.DirectionalHorizontalScale, value);
    }
}

public sealed partial class LitCanvasModulate : LitHandle<Node2D>
{
    private const string ScriptPath = "res://addons/lit/nodes/lit_canvas_modulate.gd";

    private LitCanvasModulate(Node node) : base(node, ScriptPath) { }

    public static LitCanvasModulate From(Node node) => new(node);

    public static LitCanvasModulate Create() => new(New(ScriptPath));

    public Color Color
    {
        get => LitNode.Get(LitNames.Color).AsColor();
        set => LitNode.Set(LitNames.Color, value);
    }

    public float AmbientEnergy
    {
        get => LitNode.Get(LitNames.AmbientEnergy).AsSingle();
        set => LitNode.Set(LitNames.AmbientEnergy, value);
    }
}

public sealed partial class LitPostProcess : LitHandle<CanvasLayer>
{
    private const string ScriptPath = "res://addons/lit/nodes/lit_post_process.gd";

    private LitPostProcess(Node node) : base(node, ScriptPath) { }

    public static LitPostProcess From(Node node) => new(node);

    public static LitPostProcess Create() => new(New(ScriptPath));
}

public partial class LitPostEffect : LitHandle<Node2D>
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_effect.gd";

    private LitPostEffect(Node node) : base(node, ScriptPath) { }

    private protected LitPostEffect(Node node, string scriptPath) : base(node, scriptPath) { }

    public static LitPostEffect From(Node node) => new(node);
}

public sealed partial class LitPostAberration : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_aberration.gd";

    private LitPostAberration(Node node) : base(node, ScriptPath) { }

    public static new LitPostAberration From(Node node) => new(node);

    public static LitPostAberration Create() => new(New(ScriptPath));

    public float Amount
    {
        get => LitNode.Get(LitNames.Amount).AsSingle();
        set => LitNode.Set(LitNames.Amount, value);
    }

    public float EdgeFalloff
    {
        get => LitNode.Get(LitNames.EdgeFalloff).AsSingle();
        set => LitNode.Set(LitNames.EdgeFalloff, value);
    }
}

public sealed partial class LitPostAutoExposure : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_auto_exposure.gd";

    private LitPostAutoExposure(Node node) : base(node, ScriptPath) { }

    public static new LitPostAutoExposure From(Node node) => new(node);

    public static LitPostAutoExposure Create() => new(New(ScriptPath));

    public float Amount
    {
        get => LitNode.Get(LitNames.Amount).AsSingle();
        set => LitNode.Set(LitNames.Amount, value);
    }

    public float TargetLevel
    {
        get => LitNode.Get(LitNames.TargetLevel).AsSingle();
        set => LitNode.Set(LitNames.TargetLevel, value);
    }

    public float ExposureCompensation
    {
        get => LitNode.Get(LitNames.ExposureCompensation).AsSingle();
        set => LitNode.Set(LitNames.ExposureCompensation, value);
    }

    public float MinExposure
    {
        get => LitNode.Get(LitNames.MinExposure).AsSingle();
        set => LitNode.Set(LitNames.MinExposure, value);
    }

    public float MaxExposure
    {
        get => LitNode.Get(LitNames.MaxExposure).AsSingle();
        set => LitNode.Set(LitNames.MaxExposure, value);
    }

    public float LightAdaptTime
    {
        get => LitNode.Get(LitNames.LightAdaptTime).AsSingle();
        set => LitNode.Set(LitNames.LightAdaptTime, value);
    }

    public float DarkAdaptTime
    {
        get => LitNode.Get(LitNames.DarkAdaptTime).AsSingle();
        set => LitNode.Set(LitNames.DarkAdaptTime, value);
    }

    public float AcclimateTime
    {
        get => LitNode.Get(LitNames.AcclimateTime).AsSingle();
        set => LitNode.Set(LitNames.AcclimateTime, value);
    }

    public float CenterWeight
    {
        get => LitNode.Get(LitNames.CenterWeight).AsSingle();
        set => LitNode.Set(LitNames.CenterWeight, value);
    }

    public float HistogramLow
    {
        get => LitNode.Get(LitNames.HistogramLow).AsSingle();
        set => LitNode.Set(LitNames.HistogramLow, value);
    }

    public float HistogramHigh
    {
        get => LitNode.Get(LitNames.HistogramHigh).AsSingle();
        set => LitNode.Set(LitNames.HistogramHigh, value);
    }

    public bool ShowMeter
    {
        get => LitNode.Get(LitNames.ShowMeter).AsBool();
        set => LitNode.Set(LitNames.ShowMeter, value);
    }
}

public sealed partial class LitPostBloom : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_bloom.gd";

    private LitPostBloom(Node node) : base(node, ScriptPath) { }

    public static new LitPostBloom From(Node node) => new(node);

    public static LitPostBloom Create() => new(New(ScriptPath));

    public float Threshold
    {
        get => LitNode.Get(LitNames.Threshold).AsSingle();
        set => LitNode.Set(LitNames.Threshold, value);
    }

    public float Intensity
    {
        get => LitNode.Get(LitNames.Intensity).AsSingle();
        set => LitNode.Set(LitNames.Intensity, value);
    }

    public float Radius
    {
        get => LitNode.Get(LitNames.Radius).AsSingle();
        set => LitNode.Set(LitNames.Radius, value);
    }
}

public sealed partial class LitPostColorGrade : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_color_grade.gd";

    private LitPostColorGrade(Node node) : base(node, ScriptPath) { }

    public static new LitPostColorGrade From(Node node) => new(node);

    public static LitPostColorGrade Create() => new(New(ScriptPath));

    public float Exposure
    {
        get => LitNode.Get(LitNames.Exposure).AsSingle();
        set => LitNode.Set(LitNames.Exposure, value);
    }

    public float Contrast
    {
        get => LitNode.Get(LitNames.Contrast).AsSingle();
        set => LitNode.Set(LitNames.Contrast, value);
    }

    public float Saturation
    {
        get => LitNode.Get(LitNames.Saturation).AsSingle();
        set => LitNode.Set(LitNames.Saturation, value);
    }

    public Color Tint
    {
        get => LitNode.Get(LitNames.Tint).AsColor();
        set => LitNode.Set(LitNames.Tint, value);
    }
}

public sealed partial class LitPostCrt : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_crt.gd";

    private LitPostCrt(Node node) : base(node, ScriptPath) { }

    public static new LitPostCrt From(Node node) => new(node);

    public static LitPostCrt Create() => new(New(ScriptPath));

    public float Curvature
    {
        get => LitNode.Get(LitNames.Curvature).AsSingle();
        set => LitNode.Set(LitNames.Curvature, value);
    }

    public float ScanlineStrength
    {
        get => LitNode.Get(LitNames.ScanlineStrength).AsSingle();
        set => LitNode.Set(LitNames.ScanlineStrength, value);
    }

    public float ScanlineCount
    {
        get => LitNode.Get(LitNames.ScanlineCount).AsSingle();
        set => LitNode.Set(LitNames.ScanlineCount, value);
    }

    public float MaskStrength
    {
        get => LitNode.Get(LitNames.MaskStrength).AsSingle();
        set => LitNode.Set(LitNames.MaskStrength, value);
    }

    public float Aberration
    {
        get => LitNode.Get(LitNames.Aberration).AsSingle();
        set => LitNode.Set(LitNames.Aberration, value);
    }

    public float Vignette
    {
        get => LitNode.Get(LitNames.Vignette).AsSingle();
        set => LitNode.Set(LitNames.Vignette, value);
    }

    public float Brightness
    {
        get => LitNode.Get(LitNames.Brightness).AsSingle();
        set => LitNode.Set(LitNames.Brightness, value);
    }
}

public sealed partial class LitPostDither : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_dither.gd";

    private LitPostDither(Node node) : base(node, ScriptPath) { }

    public static new LitPostDither From(Node node) => new(node);

    public static LitPostDither Create() => new(New(ScriptPath));

    public float Levels
    {
        get => LitNode.Get(LitNames.Levels).AsSingle();
        set => LitNode.Set(LitNames.Levels, value);
    }

    public float PatternScale
    {
        get => LitNode.Get(LitNames.PatternScale).AsSingle();
        set => LitNode.Set(LitNames.PatternScale, value);
    }

    public bool Monochrome
    {
        get => LitNode.Get(LitNames.Monochrome).AsBool();
        set => LitNode.Set(LitNames.Monochrome, value);
    }

    public float Strength
    {
        get => LitNode.Get(LitNames.Strength).AsSingle();
        set => LitNode.Set(LitNames.Strength, value);
    }
}

public sealed partial class LitPostFilmGrain : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_film_grain.gd";

    private LitPostFilmGrain(Node node) : base(node, ScriptPath) { }

    public static new LitPostFilmGrain From(Node node) => new(node);

    public static LitPostFilmGrain Create() => new(New(ScriptPath));

    public float Intensity
    {
        get => LitNode.Get(LitNames.Intensity).AsSingle();
        set => LitNode.Set(LitNames.Intensity, value);
    }

    public float Size
    {
        get => LitNode.Get(LitNames.Size).AsSingle();
        set => LitNode.Set(LitNames.Size, value);
    }

    public float LuminanceResponse
    {
        get => LitNode.Get(LitNames.LuminanceResponse).AsSingle();
        set => LitNode.Set(LitNames.LuminanceResponse, value);
    }

    public bool Colored
    {
        get => LitNode.Get(LitNames.Colored).AsBool();
        set => LitNode.Set(LitNames.Colored, value);
    }
}

public sealed partial class LitPostFocus : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_focus.gd";

    private LitPostFocus(Node node) : base(node, ScriptPath) { }

    public static new LitPostFocus From(Node node) => new(node);

    public static LitPostFocus Create() => new(New(ScriptPath));

    public float Amount
    {
        get => LitNode.Get(LitNames.Amount).AsSingle();
        set => LitNode.Set(LitNames.Amount, value);
    }

    public float Radius
    {
        get => LitNode.Get(LitNames.Radius).AsSingle();
        set => LitNode.Set(LitNames.Radius, value);
    }

    public float Dream
    {
        get => LitNode.Get(LitNames.Dream).AsSingle();
        set => LitNode.Set(LitNames.Dream, value);
    }
}

public sealed partial class LitPostGlitch : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_glitch.gd";

    private LitPostGlitch(Node node) : base(node, ScriptPath) { }

    public static new LitPostGlitch From(Node node) => new(node);

    public static LitPostGlitch Create() => new(New(ScriptPath));

    public float Intensity
    {
        get => LitNode.Get(LitNames.Intensity).AsSingle();
        set => LitNode.Set(LitNames.Intensity, value);
    }

    public float BlockSize
    {
        get => LitNode.Get(LitNames.BlockSize).AsSingle();
        set => LitNode.Set(LitNames.BlockSize, value);
    }

    public float RgbShift
    {
        get => LitNode.Get(LitNames.RgbShift).AsSingle();
        set => LitNode.Set(LitNames.RgbShift, value);
    }

    public float Speed
    {
        get => LitNode.Get(LitNames.Speed).AsSingle();
        set => LitNode.Set(LitNames.Speed, value);
    }
}

public sealed partial class LitPostHalation : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_halation.gd";

    private LitPostHalation(Node node) : base(node, ScriptPath) { }

    public static new LitPostHalation From(Node node) => new(node);

    public static LitPostHalation Create() => new(New(ScriptPath));

    public float Threshold
    {
        get => LitNode.Get(LitNames.Threshold).AsSingle();
        set => LitNode.Set(LitNames.Threshold, value);
    }

    public float Intensity
    {
        get => LitNode.Get(LitNames.Intensity).AsSingle();
        set => LitNode.Set(LitNames.Intensity, value);
    }

    public float Radius
    {
        get => LitNode.Get(LitNames.Radius).AsSingle();
        set => LitNode.Set(LitNames.Radius, value);
    }

    public Color Tint
    {
        get => LitNode.Get(LitNames.Tint).AsColor();
        set => LitNode.Set(LitNames.Tint, value);
    }
}

public sealed partial class LitPostHalftone : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_halftone.gd";

    private LitPostHalftone(Node node) : base(node, ScriptPath) { }

    public static new LitPostHalftone From(Node node) => new(node);

    public static LitPostHalftone Create() => new(New(ScriptPath));

    public float DotSize
    {
        get => LitNode.Get(LitNames.DotSize).AsSingle();
        set => LitNode.Set(LitNames.DotSize, value);
    }

    public float Angle
    {
        get => LitNode.Get(LitNames.Angle).AsSingle();
        set => LitNode.Set(LitNames.Angle, value);
    }

    public float Amount
    {
        get => LitNode.Get(LitNames.Amount).AsSingle();
        set => LitNode.Set(LitNames.Amount, value);
    }

    public Color InkColor
    {
        get => LitNode.Get(LitNames.InkColor).AsColor();
        set => LitNode.Set(LitNames.InkColor, value);
    }

    public Color PaperColor
    {
        get => LitNode.Get(LitNames.PaperColor).AsColor();
        set => LitNode.Set(LitNames.PaperColor, value);
    }
}

public sealed partial class LitPostLensDistortion : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_lens_distortion.gd";

    private LitPostLensDistortion(Node node) : base(node, ScriptPath) { }

    public static new LitPostLensDistortion From(Node node) => new(node);

    public static LitPostLensDistortion Create() => new(New(ScriptPath));

    public float Amount
    {
        get => LitNode.Get(LitNames.Amount).AsSingle();
        set => LitNode.Set(LitNames.Amount, value);
    }

    public float Zoom
    {
        get => LitNode.Get(LitNames.Zoom).AsSingle();
        set => LitNode.Set(LitNames.Zoom, value);
    }

    public Color EdgeColor
    {
        get => LitNode.Get(LitNames.EdgeColor).AsColor();
        set => LitNode.Set(LitNames.EdgeColor, value);
    }
}

public sealed partial class LitPostLetterbox : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_letterbox.gd";

    private LitPostLetterbox(Node node) : base(node, ScriptPath) { }

    public static new LitPostLetterbox From(Node node) => new(node);

    public static LitPostLetterbox Create() => new(New(ScriptPath));

    public float Size
    {
        get => LitNode.Get(LitNames.Size).AsSingle();
        set => LitNode.Set(LitNames.Size, value);
    }

    public float Softness
    {
        get => LitNode.Get(LitNames.Softness).AsSingle();
        set => LitNode.Set(LitNames.Softness, value);
    }

    public Color Color
    {
        get => LitNode.Get(LitNames.Color).AsColor();
        set => LitNode.Set(LitNames.Color, value);
    }
}

public sealed partial class LitPostLightLeaks : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_light_leaks.gd";

    private LitPostLightLeaks(Node node) : base(node, ScriptPath) { }

    public static new LitPostLightLeaks From(Node node) => new(node);

    public static LitPostLightLeaks Create() => new(New(ScriptPath));

    public float Intensity
    {
        get => LitNode.Get(LitNames.Intensity).AsSingle();
        set => LitNode.Set(LitNames.Intensity, value);
    }

    public float Speed
    {
        get => LitNode.Get(LitNames.Speed).AsSingle();
        set => LitNode.Set(LitNames.Speed, value);
    }

    public Color Color1
    {
        get => LitNode.Get(LitNames.Color1).AsColor();
        set => LitNode.Set(LitNames.Color1, value);
    }

    public Color Color2
    {
        get => LitNode.Get(LitNames.Color2).AsColor();
        set => LitNode.Set(LitNames.Color2, value);
    }

    public Texture2D Texture
    {
        get => LitNode.Get(LitNames.Texture).As<Texture2D>();
        set => LitNode.Set(LitNames.Texture, value);
    }
}

public sealed partial class LitPostLut : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_lut.gd";

    private LitPostLut(Node node) : base(node, ScriptPath) { }

    public static new LitPostLut From(Node node) => new(node);

    public static LitPostLut Create() => new(New(ScriptPath));

    public LutPreset Preset
    {
        get => (LutPreset)LitNode.Get(LitNames.Preset).AsInt32();
        set => LitNode.Set(LitNames.Preset, (int)value);
    }

    public Texture2D CustomTexture
    {
        get => LitNode.Get(LitNames.CustomTexture).As<Texture2D>();
        set => LitNode.Set(LitNames.CustomTexture, value);
    }

    public float Amount
    {
        get => LitNode.Get(LitNames.Amount).AsSingle();
        set => LitNode.Set(LitNames.Amount, value);
    }
}

public sealed partial class LitPostOutline : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_outline.gd";

    private LitPostOutline(Node node) : base(node, ScriptPath) { }

    public static new LitPostOutline From(Node node) => new(node);

    public static LitPostOutline Create() => new(New(ScriptPath));

    public Color Color
    {
        get => LitNode.Get(LitNames.Color).AsColor();
        set => LitNode.Set(LitNames.Color, value);
    }

    public float Thickness
    {
        get => LitNode.Get(LitNames.Thickness).AsSingle();
        set => LitNode.Set(LitNames.Thickness, value);
    }

    public float Threshold
    {
        get => LitNode.Get(LitNames.Threshold).AsSingle();
        set => LitNode.Set(LitNames.Threshold, value);
    }

    public float Softness
    {
        get => LitNode.Get(LitNames.Softness).AsSingle();
        set => LitNode.Set(LitNames.Softness, value);
    }

    public float Strength
    {
        get => LitNode.Get(LitNames.Strength).AsSingle();
        set => LitNode.Set(LitNames.Strength, value);
    }
}

public sealed partial class LitPostPixelate : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_pixelate.gd";

    private LitPostPixelate(Node node) : base(node, ScriptPath) { }

    public static new LitPostPixelate From(Node node) => new(node);

    public static LitPostPixelate Create() => new(New(ScriptPath));

    public float PixelSize
    {
        get => LitNode.Get(LitNames.PixelSize).AsSingle();
        set => LitNode.Set(LitNames.PixelSize, value);
    }
}

public sealed partial class LitPostPosterize : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_posterize.gd";

    private LitPostPosterize(Node node) : base(node, ScriptPath) { }

    public static new LitPostPosterize From(Node node) => new(node);

    public static LitPostPosterize Create() => new(New(ScriptPath));

    public float Levels
    {
        get => LitNode.Get(LitNames.Levels).AsSingle();
        set => LitNode.Set(LitNames.Levels, value);
    }

    public float Strength
    {
        get => LitNode.Get(LitNames.Strength).AsSingle();
        set => LitNode.Set(LitNames.Strength, value);
    }
}

public sealed partial class LitPostThreshold : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_threshold.gd";

    private LitPostThreshold(Node node) : base(node, ScriptPath) { }

    public static new LitPostThreshold From(Node node) => new(node);

    public static LitPostThreshold Create() => new(New(ScriptPath));

    public float Cutoff
    {
        get => LitNode.Get(LitNames.Cutoff).AsSingle();
        set => LitNode.Set(LitNames.Cutoff, value);
    }
}

public sealed partial class LitPostVhs : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_vhs.gd";

    private LitPostVhs(Node node) : base(node, ScriptPath) { }

    public static new LitPostVhs From(Node node) => new(node);

    public static LitPostVhs Create() => new(New(ScriptPath));

    public float WobbleStrength
    {
        get => LitNode.Get(LitNames.WobbleStrength).AsSingle();
        set => LitNode.Set(LitNames.WobbleStrength, value);
    }

    public float WobbleSpeed
    {
        get => LitNode.Get(LitNames.WobbleSpeed).AsSingle();
        set => LitNode.Set(LitNames.WobbleSpeed, value);
    }

    public float ChromaShift
    {
        get => LitNode.Get(LitNames.ChromaShift).AsSingle();
        set => LitNode.Set(LitNames.ChromaShift, value);
    }

    public float Bleed
    {
        get => LitNode.Get(LitNames.Bleed).AsSingle();
        set => LitNode.Set(LitNames.Bleed, value);
    }

    public float Grain
    {
        get => LitNode.Get(LitNames.Grain).AsSingle();
        set => LitNode.Set(LitNames.Grain, value);
    }

    public float TrackingStrength
    {
        get => LitNode.Get(LitNames.TrackingStrength).AsSingle();
        set => LitNode.Set(LitNames.TrackingStrength, value);
    }

    public float TrackingSpeed
    {
        get => LitNode.Get(LitNames.TrackingSpeed).AsSingle();
        set => LitNode.Set(LitNames.TrackingSpeed, value);
    }

    public float RollStrength
    {
        get => LitNode.Get(LitNames.RollStrength).AsSingle();
        set => LitNode.Set(LitNames.RollStrength, value);
    }
}

public sealed partial class LitPostVignette : LitPostEffect
{
    private const string ScriptPath = "res://addons/lit/nodes/post/lit_post_vignette.gd";

    private LitPostVignette(Node node) : base(node, ScriptPath) { }

    public static new LitPostVignette From(Node node) => new(node);

    public static LitPostVignette Create() => new(New(ScriptPath));

    public float Strength
    {
        get => LitNode.Get(LitNames.Strength).AsSingle();
        set => LitNode.Set(LitNames.Strength, value);
    }

    public float Softness
    {
        get => LitNode.Get(LitNames.Softness).AsSingle();
        set => LitNode.Set(LitNames.Softness, value);
    }
}
