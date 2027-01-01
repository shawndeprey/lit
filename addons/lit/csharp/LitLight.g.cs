using Godot;

namespace Lit;

public partial class LitLight
{
    public bool Enabled
    {
        get => LitNode.Get(LitNames.Enabled).AsBool();
        set => LitNode.Set(LitNames.Enabled, value);
    }

    public Color Color
    {
        get => LitNode.Get(LitNames.Color).AsColor();
        set => LitNode.Set(LitNames.Color, value);
    }

    public float Energy
    {
        get => LitNode.Get(LitNames.Energy).AsSingle();
        set => LitNode.Set(LitNames.Energy, value);
    }

    public float Height
    {
        get => LitNode.Get(LitNames.Height).AsSingle();
        set => LitNode.Set(LitNames.Height, value);
    }

    public bool ShadowEnabled
    {
        get => LitNode.Get(LitNames.ShadowEnabled).AsBool();
        set => LitNode.Set(LitNames.ShadowEnabled, value);
    }

    public int ShadowMask
    {
        get => LitNode.Get(LitNames.ShadowMask).AsInt32();
        set => LitNode.Set(LitNames.ShadowMask, value);
    }

    public bool ExcludeSceneOccluders
    {
        get => LitNode.Get(LitNames.ExcludeSceneOccluders).AsBool();
        set => LitNode.Set(LitNames.ExcludeSceneOccluders, value);
    }

    public ShadowAlgorithm ShadowAlgorithm
    {
        get => (ShadowAlgorithm)LitNode.Get(LitNames.ShadowAlgorithm).AsInt32();
        set => LitNode.Set(LitNames.ShadowAlgorithm, (int)value);
    }

    public Color ShadowColor
    {
        get => LitNode.Get(LitNames.ShadowColor).AsColor();
        set => LitNode.Set(LitNames.ShadowColor, value);
    }

    public float ShadowHardness
    {
        get => LitNode.Get(LitNames.ShadowHardness).AsSingle();
        set => LitNode.Set(LitNames.ShadowHardness, value);
    }

    public float ShadowLength
    {
        get => LitNode.Get(LitNames.ShadowLength).AsSingle();
        set => LitNode.Set(LitNames.ShadowLength, value);
    }

    public int ShadowSamples
    {
        get => LitNode.Get(LitNames.ShadowSamples).AsInt32();
        set => LitNode.Set(LitNames.ShadowSamples, value);
    }

    public float ShadowJitter
    {
        get => LitNode.Get(LitNames.ShadowJitter).AsSingle();
        set => LitNode.Set(LitNames.ShadowJitter, value);
    }

    public BlendMode BlendMode
    {
        get => (BlendMode)LitNode.Get(LitNames.BlendMode).AsInt32();
        set => LitNode.Set(LitNames.BlendMode, (int)value);
    }

    public int RangeZMin
    {
        get => LitNode.Get(LitNames.RangeZMin).AsInt32();
        set => LitNode.Set(LitNames.RangeZMin, value);
    }

    public int RangeZMax
    {
        get => LitNode.Get(LitNames.RangeZMax).AsInt32();
        set => LitNode.Set(LitNames.RangeZMax, value);
    }

    public int RangeLayerMin
    {
        get => LitNode.Get(LitNames.RangeLayerMin).AsInt32();
        set => LitNode.Set(LitNames.RangeLayerMin, value);
    }

    public int RangeLayerMax
    {
        get => LitNode.Get(LitNames.RangeLayerMax).AsInt32();
        set => LitNode.Set(LitNames.RangeLayerMax, value);
    }
}

public partial class LitPositionalLight
{
    public float Range
    {
        get => LitNode.Get(LitNames.Range).AsSingle();
        set => LitNode.Set(LitNames.Range, value);
    }

    public float Falloff
    {
        get => LitNode.Get(LitNames.Falloff).AsSingle();
        set => LitNode.Set(LitNames.Falloff, value);
    }

    public Texture2D Texture
    {
        get => LitNode.Get(LitNames.Texture).As<Texture2D>();
        set => LitNode.Set(LitNames.Texture, value);
    }

    public float TextureScale
    {
        get => LitNode.Get(LitNames.TextureScale).AsSingle();
        set => LitNode.Set(LitNames.TextureScale, value);
    }

    public TextureSizeMode TextureSizeMode
    {
        get => (TextureSizeMode)LitNode.Get(LitNames.TextureSizeMode).AsInt32();
        set => LitNode.Set(LitNames.TextureSizeMode, (int)value);
    }

    public Vector2 TextureOffset
    {
        get => LitNode.Get(LitNames.TextureOffset).AsVector2();
        set => LitNode.Set(LitNames.TextureOffset, value);
    }

    public float SourceRadius
    {
        get => LitNode.Get(LitNames.SourceRadius).AsSingle();
        set => LitNode.Set(LitNames.SourceRadius, value);
    }
}

public partial class LitSpotLight
{
    public float SpotAngle
    {
        get => LitNode.Get(LitNames.SpotAngle).AsSingle();
        set => LitNode.Set(LitNames.SpotAngle, value);
    }

    public float SpotSoftness
    {
        get => LitNode.Get(LitNames.SpotSoftness).AsSingle();
        set => LitNode.Set(LitNames.SpotSoftness, value);
    }
}

public partial class LitDirectionalLight
{
    public float ShadowReach
    {
        get => LitNode.Get(LitNames.ShadowReach).AsSingle();
        set => LitNode.Set(LitNames.ShadowReach, value);
    }

    public float SourceAngle
    {
        get => LitNode.Get(LitNames.SourceAngle).AsSingle();
        set => LitNode.Set(LitNames.SourceAngle, value);
    }
}

public partial class LitLineLight
{
    public float Length
    {
        get => LitNode.Get(LitNames.Length).AsSingle();
        set => LitNode.Set(LitNames.Length, value);
    }

    public float Width
    {
        get => LitNode.Get(LitNames.Width).AsSingle();
        set => LitNode.Set(LitNames.Width, value);
    }

    public float Glow
    {
        get => LitNode.Get(LitNames.Glow).AsSingle();
        set => LitNode.Set(LitNames.Glow, value);
    }

    public bool Closed
    {
        get => LitNode.Get(LitNames.Closed).AsBool();
        set => LitNode.Set(LitNames.Closed, value);
    }

    public CloseMode CloseMode
    {
        get => (CloseMode)LitNode.Get(LitNames.CloseMode).AsInt32();
        set => LitNode.Set(LitNames.CloseMode, (int)value);
    }

    public bool Tessellate
    {
        get => LitNode.Get(LitNames.Tessellate).AsBool();
        set => LitNode.Set(LitNames.Tessellate, value);
    }

    public int TessellationSegments
    {
        get => LitNode.Get(LitNames.TessellationSegments).AsInt32();
        set => LitNode.Set(LitNames.TessellationSegments, value);
    }
}
