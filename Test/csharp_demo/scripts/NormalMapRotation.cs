using Godot;
using Lit;

public partial class NormalMapRotation : Node2D
{
    private const double SpinRate = 0.6;

    private Node2D _spinner;
    private Node2D _skull;
    private LitPointLightNode2D _point;
    private LitDirectionalLightNode2D _directional;
    private double _time;

    public override void _Ready()
    {
        _spinner = GetNode<Node2D>("Rows/Spinner");
        _skull = GetNode<Node2D>("Skulls/Spinning");
        _point = GetNode<LitPointLightNode2D>("Lights/LitPointLight2D");
        _directional = GetNode<LitDirectionalLightNode2D>("Lights/LitDirectionalLight2D");
        GetNode<CheckButton>("UI/MouseLightToggle").Toggled += OnToggle;
        OnToggle(false);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _spinner.Rotation = (float)(_time * SpinRate);
        _skull.Rotation = _spinner.Rotation;
        if (_point.Enabled)
            _point.GlobalPosition = GetGlobalMousePosition();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_point.Enabled)
            DrawCircle(ToLocal(_point.GlobalPosition), 6f, Colors.Yellow);
    }

    private void OnToggle(bool mouseLight)
    {
        _point.Enabled = mouseLight;
        _directional.Enabled = !mouseLight;
    }
}
