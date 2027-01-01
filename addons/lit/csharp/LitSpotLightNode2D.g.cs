using Godot;

namespace Lit;

public partial class LitSpotLightNode2D
{
    [ExportGroup("Cone")]
    [Export(PropertyHint.Range, "0.0,90.0")]
    public float SpotAngle
    {
        get { _spotAngle = LitNode.Get(LitNames.SpotAngle).AsSingle(); return _spotAngle; }
        set => LitNode.Set(LitNames.SpotAngle, value);
    }
    private float _spotAngle = 30.0f;

    [Export(PropertyHint.Range, "0.0,1.0")]
    public float SpotSoftness
    {
        get { _spotSoftness = LitNode.Get(LitNames.SpotSoftness).AsSingle(); return _spotSoftness; }
        set => LitNode.Set(LitNames.SpotSoftness, value);
    }
    private float _spotSoftness = 0.5f;
}
