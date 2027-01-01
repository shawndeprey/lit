using Godot;

namespace Lit;

public partial class LitDirectionalLightNode2D
{
    [ExportGroup("Shadow Shape")]
    [Export(PropertyHint.Range, "256.0,16384.0,1.0,or_greater")]
    public float ShadowReach
    {
        get { _shadowReach = LitNode.Get(LitNames.ShadowReach).AsSingle(); return _shadowReach; }
        set => LitNode.Set(LitNames.ShadowReach, value);
    }
    private float _shadowReach = 4096.0f;

    [Export(PropertyHint.Range, "0.0,60.0,0.05")]
    public float SourceAngle
    {
        get { _sourceAngle = LitNode.Get(LitNames.SourceAngle).AsSingle(); return _sourceAngle; }
        set => LitNode.Set(LitNames.SourceAngle, value);
    }
    private float _sourceAngle = 6.0f;
}
