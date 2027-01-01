using System.Collections.Generic;
using Godot;

namespace Lit;

public enum ShadowAlgorithm { Raymarched = 0, ConeTraced = 1, Stochastic = 2 }

public enum BlendMode { Add = 0, Subtract = 1 }

public enum TextureSizeMode { Native = 0, FitRange = 1 }

public enum CloseMode { Symmetric = 3, Biarc = 1, CurvatureArc = 4, SoftArc = 5, Straight = 2 }

public enum LutPreset { Neutral = 0, Warm = 1, Cool = 2, Sepia = 3, Noir = 4, TealOrange = 5, Vintage = 6, Vibrant = 7 }

public enum LightingModel { Phong = 0, Pbr = 1 }

internal static class LitNames
{
    public static readonly StringName Enabled = "enabled";
    public static readonly StringName Color = "color";
    public static readonly StringName Energy = "energy";
    public static readonly StringName Height = "height";
    public static readonly StringName ShadowEnabled = "shadow_enabled";
    public static readonly StringName ShadowMask = "shadow_mask";
    public static readonly StringName ExcludeSceneOccluders = "exclude_scene_occluders";
    public static readonly StringName ShadowAlgorithm = "shadow_algorithm";
    public static readonly StringName ShadowColor = "shadow_color";
    public static readonly StringName ShadowHardness = "shadow_hardness";
    public static readonly StringName ShadowLength = "shadow_length";
    public static readonly StringName ShadowSamples = "shadow_samples";
    public static readonly StringName ShadowJitter = "shadow_jitter";
    public static readonly StringName BlendMode = "blend_mode";
    public static readonly StringName RangeZMin = "range_z_min";
    public static readonly StringName RangeZMax = "range_z_max";
    public static readonly StringName RangeLayerMin = "range_layer_min";
    public static readonly StringName RangeLayerMax = "range_layer_max";
    public static readonly StringName Range = "range";
    public static readonly StringName Falloff = "falloff";
    public static readonly StringName Texture = "texture";
    public static readonly StringName TextureScale = "texture_scale";
    public static readonly StringName TextureSizeMode = "texture_size_mode";
    public static readonly StringName TextureOffset = "texture_offset";
    public static readonly StringName SourceRadius = "source_radius";
    public static readonly StringName SpotAngle = "spot_angle";
    public static readonly StringName SpotSoftness = "spot_softness";
    public static readonly StringName ShadowReach = "shadow_reach";
    public static readonly StringName SourceAngle = "source_angle";
    public static readonly StringName Length = "length";
    public static readonly StringName Width = "width";
    public static readonly StringName Glow = "glow";
    public static readonly StringName Closed = "closed";
    public static readonly StringName CloseMode = "close_mode";
    public static readonly StringName Tessellate = "tessellate";
    public static readonly StringName TessellationSegments = "tessellation_segments";
    public static readonly StringName EmissiveStrength = "emissive_strength";
    public static readonly StringName ReceiverMask = "receiver_mask";
    public static readonly StringName ShadowIgnoreMask = "shadow_ignore_mask";
    public static readonly StringName SelfShadow = "self_shadow";
    public static readonly StringName SpecularStrength = "specular_strength";
    public static readonly StringName SpecularK = "specular_k";
    public static readonly StringName MetallicValue = "metallic_value";
    public static readonly StringName RoughnessValue = "roughness_value";
    public static readonly StringName ShadowSteps = "shadow_steps";
    public static readonly StringName ShadowMinStep = "shadow_min_step";
    public static readonly StringName ShadowRamp = "shadow_ramp";
    public static readonly StringName DirectionalHorizontalScale = "directional_horizontal_scale";
    public static readonly StringName AmbientEnergy = "ambient_energy";
    public static readonly StringName Amount = "amount";
    public static readonly StringName EdgeFalloff = "edge_falloff";
    public static readonly StringName TargetLevel = "target_level";
    public static readonly StringName ExposureCompensation = "exposure_compensation";
    public static readonly StringName MinExposure = "min_exposure";
    public static readonly StringName MaxExposure = "max_exposure";
    public static readonly StringName LightAdaptTime = "light_adapt_time";
    public static readonly StringName DarkAdaptTime = "dark_adapt_time";
    public static readonly StringName AcclimateTime = "acclimate_time";
    public static readonly StringName CenterWeight = "center_weight";
    public static readonly StringName HistogramLow = "histogram_low";
    public static readonly StringName HistogramHigh = "histogram_high";
    public static readonly StringName ShowMeter = "show_meter";
    public static readonly StringName Threshold = "threshold";
    public static readonly StringName Intensity = "intensity";
    public static readonly StringName Radius = "radius";
    public static readonly StringName Exposure = "exposure";
    public static readonly StringName Contrast = "contrast";
    public static readonly StringName Saturation = "saturation";
    public static readonly StringName Tint = "tint";
    public static readonly StringName Curvature = "curvature";
    public static readonly StringName ScanlineStrength = "scanline_strength";
    public static readonly StringName ScanlineCount = "scanline_count";
    public static readonly StringName MaskStrength = "mask_strength";
    public static readonly StringName Aberration = "aberration";
    public static readonly StringName Vignette = "vignette";
    public static readonly StringName Brightness = "brightness";
    public static readonly StringName Levels = "levels";
    public static readonly StringName PatternScale = "pattern_scale";
    public static readonly StringName Monochrome = "monochrome";
    public static readonly StringName Strength = "strength";
    public static readonly StringName Size = "size";
    public static readonly StringName LuminanceResponse = "luminance_response";
    public static readonly StringName Colored = "colored";
    public static readonly StringName Dream = "dream";
    public static readonly StringName BlockSize = "block_size";
    public static readonly StringName RgbShift = "rgb_shift";
    public static readonly StringName Speed = "speed";
    public static readonly StringName DotSize = "dot_size";
    public static readonly StringName Angle = "angle";
    public static readonly StringName InkColor = "ink_color";
    public static readonly StringName PaperColor = "paper_color";
    public static readonly StringName Zoom = "zoom";
    public static readonly StringName EdgeColor = "edge_color";
    public static readonly StringName Softness = "softness";
    public static readonly StringName Color1 = "color1";
    public static readonly StringName Color2 = "color2";
    public static readonly StringName Preset = "preset";
    public static readonly StringName CustomTexture = "custom_texture";
    public static readonly StringName Thickness = "thickness";
    public static readonly StringName PixelSize = "pixel_size";
    public static readonly StringName Cutoff = "cutoff";
    public static readonly StringName WobbleStrength = "wobble_strength";
    public static readonly StringName WobbleSpeed = "wobble_speed";
    public static readonly StringName ChromaShift = "chroma_shift";
    public static readonly StringName Bleed = "bleed";
    public static readonly StringName Grain = "grain";
    public static readonly StringName TrackingStrength = "tracking_strength";
    public static readonly StringName TrackingSpeed = "tracking_speed";
    public static readonly StringName RollStrength = "roll_strength";

    public static readonly Dictionary<string, StringName> ByProperty = new()
    {
        ["Enabled"] = Enabled,
        ["Color"] = Color,
        ["Energy"] = Energy,
        ["Height"] = Height,
        ["ShadowEnabled"] = ShadowEnabled,
        ["ShadowMask"] = ShadowMask,
        ["ExcludeSceneOccluders"] = ExcludeSceneOccluders,
        ["ShadowAlgorithm"] = ShadowAlgorithm,
        ["ShadowColor"] = ShadowColor,
        ["ShadowHardness"] = ShadowHardness,
        ["ShadowLength"] = ShadowLength,
        ["ShadowSamples"] = ShadowSamples,
        ["ShadowJitter"] = ShadowJitter,
        ["BlendMode"] = BlendMode,
        ["RangeZMin"] = RangeZMin,
        ["RangeZMax"] = RangeZMax,
        ["RangeLayerMin"] = RangeLayerMin,
        ["RangeLayerMax"] = RangeLayerMax,
        ["Range"] = Range,
        ["Falloff"] = Falloff,
        ["Texture"] = Texture,
        ["TextureScale"] = TextureScale,
        ["TextureSizeMode"] = TextureSizeMode,
        ["TextureOffset"] = TextureOffset,
        ["SourceRadius"] = SourceRadius,
        ["SpotAngle"] = SpotAngle,
        ["SpotSoftness"] = SpotSoftness,
        ["ShadowReach"] = ShadowReach,
        ["SourceAngle"] = SourceAngle,
        ["Length"] = Length,
        ["Width"] = Width,
        ["Glow"] = Glow,
        ["Closed"] = Closed,
        ["CloseMode"] = CloseMode,
        ["Tessellate"] = Tessellate,
        ["TessellationSegments"] = TessellationSegments,
    };
}
