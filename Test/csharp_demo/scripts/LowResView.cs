using Godot;

public partial class LowResView : CanvasLayer
{
    [Export] public Node2D Target { get; set; }

    private SubViewport _world;
    private SubViewport _player;
    private Control _worldView;
    private Control _playerView;

    public override void _Ready()
    {
        _worldView = GetNode<Control>("World");
        _playerView = GetNode<Control>("Player");
        _world = GetNode<SubViewport>("World/SubViewport");
        _player = GetNode<SubViewport>("Player/SubViewport");
        Show();
        _world.World2D = GetViewport().World2D;
        _player.World2D = GetViewport().World2D;
        GetViewport().CanvasCullMask = 1;
    }

    public override void _Process(double delta)
    {
        Viewport root = GetViewport();
        Vector2 screen = root.GetVisibleRect().Size;
        Vector2 center = ((Vector2)_world.Size / 2f).Floor();
        Vector2 cell = Target.Position.Floor();
        _world.CanvasTransform = new Transform2D(0f, center - cell);
        _player.CanvasTransform = new Transform2D(0f, center - Target.Position.Round());
        root.CanvasTransform = _world.CanvasTransform.Scaled(screen / _world.Size);
        _playerView.Position = screen / 2f - center * _playerView.Scale;
        _worldView.Position = _playerView.Position - (Target.Position - cell) * _worldView.Scale;
    }
}
