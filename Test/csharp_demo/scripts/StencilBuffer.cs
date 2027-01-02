using Godot;
using Lit;

public partial class StencilBuffer : Node2D
{
    private LitPointLightNode2D _light;
    private Camera2D _camera;
    private Label _label;

    public override void _Ready()
    {
        _light = GetNode<LitPointLightNode2D>("LitPointLight2D");
        _camera = GetNode<Camera2D>("Camera2D");
        _label = GetNode<Label>("UI/Label");
        UpdateLabel();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion)
            _light.GlobalPosition = GetGlobalMousePosition();
        if (@event is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.WheelUp)
                _camera.Zoom *= 1.1f;
            else if (button.ButtonIndex == MouseButton.WheelDown)
                _camera.Zoom /= 1.1f;
            UpdateLabel();
        }
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.S })
        {
            _light.ShadowEnabled = !_light.ShadowEnabled;
            UpdateLabel();
        }
    }

    private void UpdateLabel() =>
        _label.Text = $"Mouse: light   Wheel: zoom {_camera.Zoom.X:F2}   S: shadows {(_light.ShadowEnabled ? "on" : "off")}";
}
