using Godot;

namespace Lit;

public partial class LitLightNode2D
{
    [Export]
    public bool Enabled
    {
        get { _enabled = LitNode.Get(LitNames.Enabled).AsBool(); return _enabled; }
        set => LitNode.Set(LitNames.Enabled, value);
    }
    private bool _enabled = true;

    [Export]
    public Color Color
    {
        get { _color = LitNode.Get(LitNames.Color).AsColor(); return _color; }
        set => LitNode.Set(LitNames.Color, value);
    }
    private Color _color = new(1.0f, 1.0f, 1.0f, 1.0f);

    [Export]
    public float Energy
    {
        get { _energy = LitNode.Get(LitNames.Energy).AsSingle(); return _energy; }
        set => LitNode.Set(LitNames.Energy, value);
    }
    private float _energy = 1.0f;

    [ExportGroup("Shading")]
    [Export]
    public float Height
    {
        get { _height = LitNode.Get(LitNames.Height).AsSingle(); return _height; }
        set => LitNode.Set(LitNames.Height, value);
    }
    private float _height = 16.0f;

    [ExportGroup("Shadow")]
    [Export]
    public bool ShadowEnabled
    {
        get { _shadowEnabled = LitNode.Get(LitNames.ShadowEnabled).AsBool(); return _shadowEnabled; }
        set => LitNode.Set(LitNames.ShadowEnabled, value);
    }
    private bool _shadowEnabled = false;

    [Export(PropertyHint.Layers2DRender)]
    public int ShadowMask
    {
        get { _shadowMask = LitNode.Get(LitNames.ShadowMask).AsInt32(); return _shadowMask; }
        set => LitNode.Set(LitNames.ShadowMask, value);
    }
    private int _shadowMask = 1;

    [Export]
    public bool ExcludeSceneOccluders
    {
        get { _excludeSceneOccluders = LitNode.Get(LitNames.ExcludeSceneOccluders).AsBool(); return _excludeSceneOccluders; }
        set => LitNode.Set(LitNames.ExcludeSceneOccluders, value);
    }
    private bool _excludeSceneOccluders = false;

    [Export]
    public ShadowAlgorithm ShadowAlgorithm
    {
        get { _shadowAlgorithm = (ShadowAlgorithm)LitNode.Get(LitNames.ShadowAlgorithm).AsInt32(); return _shadowAlgorithm; }
        set => LitNode.Set(LitNames.ShadowAlgorithm, (int)value);
    }
    private ShadowAlgorithm _shadowAlgorithm = ShadowAlgorithm.ConeTraced;

    [Export]
    public Color ShadowColor
    {
        get { _shadowColor = LitNode.Get(LitNames.ShadowColor).AsColor(); return _shadowColor; }
        set => LitNode.Set(LitNames.ShadowColor, value);
    }
    private Color _shadowColor = new(0.0f, 0.0f, 0.0f, 1.0f);

    [Export(PropertyHint.Range, "0.0,1.0")]
    public float ShadowHardness
    {
        get { _shadowHardness = LitNode.Get(LitNames.ShadowHardness).AsSingle(); return _shadowHardness; }
        set => LitNode.Set(LitNames.ShadowHardness, value);
    }
    private float _shadowHardness = 0.5f;

    [Export(PropertyHint.Range, "0.0,1.0,0.001")]
    public float ShadowLength
    {
        get { _shadowLength = LitNode.Get(LitNames.ShadowLength).AsSingle(); return _shadowLength; }
        set => LitNode.Set(LitNames.ShadowLength, value);
    }
    private float _shadowLength = 1.0f;

    [Export(PropertyHint.Range, "1.0,32.0")]
    public int ShadowSamples
    {
        get { _shadowSamples = LitNode.Get(LitNames.ShadowSamples).AsInt32(); return _shadowSamples; }
        set => LitNode.Set(LitNames.ShadowSamples, value);
    }
    private int _shadowSamples = 8;

    [Export(PropertyHint.Range, "0.0,1.0")]
    public float ShadowJitter
    {
        get { _shadowJitter = LitNode.Get(LitNames.ShadowJitter).AsSingle(); return _shadowJitter; }
        set => LitNode.Set(LitNames.ShadowJitter, value);
    }
    private float _shadowJitter = 0.35f;

    [ExportGroup("Advanced")]
    [Export]
    public BlendMode BlendMode
    {
        get { _blendMode = (BlendMode)LitNode.Get(LitNames.BlendMode).AsInt32(); return _blendMode; }
        set => LitNode.Set(LitNames.BlendMode, (int)value);
    }
    private BlendMode _blendMode = BlendMode.Add;

    [Export(PropertyHint.Range, "-4096.0,4096.0")]
    public int RangeZMin
    {
        get { _rangeZMin = LitNode.Get(LitNames.RangeZMin).AsInt32(); return _rangeZMin; }
        set => LitNode.Set(LitNames.RangeZMin, value);
    }
    private int _rangeZMin = -4096;

    [Export(PropertyHint.Range, "-4096.0,4096.0")]
    public int RangeZMax
    {
        get { _rangeZMax = LitNode.Get(LitNames.RangeZMax).AsInt32(); return _rangeZMax; }
        set => LitNode.Set(LitNames.RangeZMax, value);
    }
    private int _rangeZMax = 4096;

    [Export(PropertyHint.Range, "-4096.0,4096.0")]
    public int RangeLayerMin
    {
        get { _rangeLayerMin = LitNode.Get(LitNames.RangeLayerMin).AsInt32(); return _rangeLayerMin; }
        set => LitNode.Set(LitNames.RangeLayerMin, value);
    }
    private int _rangeLayerMin = -4096;

    [Export(PropertyHint.Range, "-4096.0,4096.0")]
    public int RangeLayerMax
    {
        get { _rangeLayerMax = LitNode.Get(LitNames.RangeLayerMax).AsInt32(); return _rangeLayerMax; }
        set => LitNode.Set(LitNames.RangeLayerMax, value);
    }
    private int _rangeLayerMax = 4096;
}
