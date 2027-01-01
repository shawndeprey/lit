using Godot;

namespace Lit;

public partial class LitLineLightNode2D
{
    [ExportGroup("Line")]
    [Export(PropertyHint.Range, "0.0,4096.0,1.0,or_greater")]
    public float Length
    {
        get { _length = LitNode.Get(LitNames.Length).AsSingle(); return _length; }
        set => LitNode.Set(LitNames.Length, value);
    }
    private float _length = 128.0f;

    [Export(PropertyHint.Range, "0.0,1024.0,0.5,or_greater")]
    public float Width
    {
        get { _width = LitNode.Get(LitNames.Width).AsSingle(); return _width; }
        set => LitNode.Set(LitNames.Width, value);
    }
    private float _width = 0.0f;

    [Export(PropertyHint.Range, "0.0,1.0,0.01")]
    public float Glow
    {
        get { _glow = LitNode.Get(LitNames.Glow).AsSingle(); return _glow; }
        set => LitNode.Set(LitNames.Glow, value);
    }
    private float _glow = 1.0f;

    [Export]
    public bool Closed
    {
        get { _closed = LitNode.Get(LitNames.Closed).AsBool(); return _closed; }
        set => LitNode.Set(LitNames.Closed, value);
    }
    private bool _closed = false;

    [Export]
    public CloseMode CloseMode
    {
        get { _closeMode = (CloseMode)LitNode.Get(LitNames.CloseMode).AsInt32(); return _closeMode; }
        set => LitNode.Set(LitNames.CloseMode, (int)value);
    }
    private CloseMode _closeMode = CloseMode.Symmetric;

    [Export]
    public bool Tessellate
    {
        get { _tessellate = LitNode.Get(LitNames.Tessellate).AsBool(); return _tessellate; }
        set => LitNode.Set(LitNames.Tessellate, value);
    }
    private bool _tessellate = false;

    [Export(PropertyHint.Range, "2.0,32.0,1.0,prefer_slider")]
    public int TessellationSegments
    {
        get { _tessellationSegments = LitNode.Get(LitNames.TessellationSegments).AsInt32(); return _tessellationSegments; }
        set => LitNode.Set(LitNames.TessellationSegments, value);
    }
    private int _tessellationSegments = 16;
}
