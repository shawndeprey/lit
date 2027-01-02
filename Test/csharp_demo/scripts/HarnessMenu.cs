using System;
using System.Collections.Generic;
using Godot;

public partial class HarnessMenu : Control
{
    private static readonly Vector2I CookieSize = new(320, 180);

    [Export] public int Columns { get; set; } = 4;

    public event Action<HarnessEntry> Selected;

    private GridContainer _grid;
    private Sprite2D _backdrop;
    private ImageTexture _cookie;

    public override void _Ready()
    {
        _grid = GetNode<GridContainer>("Scroll/Grid");
        _backdrop = GetNode<Sprite2D>("Backdrop");
    }

    public void Build(List<HarnessEntry> entries)
    {
        GD.Randomize();
        _grid.Columns = Columns;
        var packed = GD.Load<PackedScene>("res://Test/integration_test_harness/harness_tile.tscn");
        foreach (HarnessEntry entry in entries)
        {
            var tile = packed.Instantiate<HarnessTile>();
            _grid.AddChild(tile);
            tile.Setup(entry);
            tile.Pressed += () => Selected?.Invoke(entry);
        }
        Layout();
        GetViewport().Connect(Viewport.SignalName.SizeChanged, new Callable(this, MethodName.Layout));
    }

    private void Layout()
    {
        Vector2 screen = GetViewport().GetVisibleRect().Size;
        var tileSize = new Vector2(screen.X / Columns, screen.X / Columns * 9f / 16f);
        if (_backdrop.Texture == null)
        {
            Image px = Image.CreateEmpty(2, 2, false, Image.Format.Rgba8);
            px.Fill(Colors.White);
            _backdrop.Texture = ImageTexture.CreateFromImage(px);
        }
        _backdrop.Scale = screen / _backdrop.Texture.GetSize();
        _cookie ??= ImageTexture.CreateFromImage(MakeCookie());
        foreach (Node child in _grid.GetChildren())
            ((HarnessTile)child).SetTileSize(tileSize, _cookie, 2f * tileSize.X / CookieSize.X);
    }

    private static Image MakeCookie()
    {
        Image img = Image.CreateEmpty(CookieSize.X, CookieSize.Y, false, Image.Format.Rgba8);
        Vector2 half = (Vector2)CookieSize * 0.25f;
        float reach = half.Y;
        for (int y = 0; y < CookieSize.Y; y++)
        {
            for (int x = 0; x < CookieSize.X; x++)
            {
                Vector2 q = (new Vector2(x + 0.5f, y + 0.5f) - (Vector2)CookieSize * 0.5f).Abs() - half;
                float d = new Vector2(Mathf.Max(q.X, 0f), Mathf.Max(q.Y, 0f)).Length() + Mathf.Min(Mathf.Max(q.X, q.Y), 0f);
                float a = Mathf.Clamp(1f - d / reach, 0f, 1f);
                img.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        return img;
    }
}
