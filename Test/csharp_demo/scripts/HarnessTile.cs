using Godot;
using Lit;

public partial class HarnessTile : Button
{
    private const float Grow = 1.08f;
    private const float Zoom = 1.12f;
    private static readonly Color Dim = new(0.55f, 0.55f, 0.55f);
    private const float GlowEnergy = 1.6f;
    private const double InTime = 0.18;
    private const double OutTime = 0.4;

    private Sprite2D _thumb;
    private LitPointLightNode2D _glow;
    private Label _label;
    private Node2D _check;
    private Vector2 _thumbScale = Vector2.One;
    private Tween _tween;

    public override void _Ready()
    {
        _thumb = GetNode<Sprite2D>("Thumb");
        _glow = GetNode<LitPointLightNode2D>("Glow");
        _label = GetNode<Label>("Name");
        _check = GetNode<Node2D>("Check");
        MouseEntered += OnEnter;
        MouseExited += OnExit;
        _thumb.SelfModulate = Dim;
    }

    public void Setup(HarnessEntry entry)
    {
        _label.Text = entry.Name;
        _thumb.Texture = entry.Thumb;
        _thumb.Visible = entry.Thumb != null;
        _check.Visible = entry.Done;
    }

    public void SetTileSize(Vector2 tileSize, Texture2D cookie, float cookieScale)
    {
        CustomMinimumSize = tileSize;
        PivotOffset = tileSize * 0.5f;
        _thumb.Position = tileSize * 0.5f;
        if (_thumb.Texture != null)
        {
            _thumbScale = tileSize / _thumb.Texture.GetSize();
            _thumb.Scale = _thumbScale * (IsHovered() ? Zoom : 1f);
        }
        _glow.Position = tileSize * 0.5f;
        _glow.Texture = cookie;
        _glow.TextureScale = cookieScale;
        _glow.Range = tileSize.Length();
        _check.Position = new Vector2(tileSize.X - 44f, 44f);
    }

    private void OnEnter()
    {
        ZIndex = 1;
        _glow.Color = Color.FromHsv(GD.Randf(), 0.8f, 1f);
        _glow.Enabled = true;
        Animate(Grow, Zoom, Colors.White, GlowEnergy, InTime, Tween.EaseType.Out);
    }

    private void OnExit()
    {
        Animate(1f, 1f, Dim, 0f, OutTime, Tween.EaseType.InOut);
        _tween.Finished += () =>
        {
            ZIndex = 0;
            _glow.Enabled = false;
        };
    }

    private void Animate(float grow, float zoom, Color tint, float energy, double time, Tween.EaseType easing)
    {
        _tween?.Kill();
        _tween = CreateTween().SetParallel(true).SetTrans(Tween.TransitionType.Cubic).SetEase(easing);
        _tween.TweenProperty(this, "scale", Vector2.One * grow, time);
        _tween.TweenProperty(_thumb, "scale", _thumbScale * zoom, time);
        _tween.TweenProperty(_thumb, "self_modulate", tint, time);
        _tween.TweenProperty(_glow, nameof(LitPointLightNode2D.Energy), energy, time);
    }
}
