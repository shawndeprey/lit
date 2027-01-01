using Godot;

namespace Lit;

public partial class LitPositionalLightNode2D
{
    [ExportGroup("Falloff")]
    [Export]
    public float Range
    {
        get { _range = LitNode.Get(LitNames.Range).AsSingle(); return _range; }
        set => LitNode.Set(LitNames.Range, value);
    }
    private float _range = 256.0f;

    [Export]
    public float Falloff
    {
        get { _falloff = LitNode.Get(LitNames.Falloff).AsSingle(); return _falloff; }
        set => LitNode.Set(LitNames.Falloff, value);
    }
    private float _falloff = 1.0f;

    [ExportGroup("Texture")]
    [Export]
    public Texture2D Texture
    {
        get { _texture = LitNode.Get(LitNames.Texture).As<Texture2D>(); return _texture; }
        set => LitNode.Set(LitNames.Texture, value);
    }
    private Texture2D _texture = null;

    [Export]
    public float TextureScale
    {
        get { _textureScale = LitNode.Get(LitNames.TextureScale).AsSingle(); return _textureScale; }
        set => LitNode.Set(LitNames.TextureScale, value);
    }
    private float _textureScale = 1.0f;

    [Export]
    public TextureSizeMode TextureSizeMode
    {
        get { _textureSizeMode = (TextureSizeMode)LitNode.Get(LitNames.TextureSizeMode).AsInt32(); return _textureSizeMode; }
        set => LitNode.Set(LitNames.TextureSizeMode, (int)value);
    }
    private TextureSizeMode _textureSizeMode = TextureSizeMode.Native;

    [Export]
    public Vector2 TextureOffset
    {
        get { _textureOffset = LitNode.Get(LitNames.TextureOffset).AsVector2(); return _textureOffset; }
        set => LitNode.Set(LitNames.TextureOffset, value);
    }
    private Vector2 _textureOffset = new(0.0f, 0.0f);

    [ExportGroup("Shadow Shape")]
    [Export(PropertyHint.Range, "0.0,256.0,0.5,or_greater")]
    public float SourceRadius
    {
        get { _sourceRadius = LitNode.Get(LitNames.SourceRadius).AsSingle(); return _sourceRadius; }
        set => LitNode.Set(LitNames.SourceRadius, value);
    }
    private float _sourceRadius = 32.0f;
}
