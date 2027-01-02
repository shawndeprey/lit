using Godot;
using Lit;

public partial class EdgePolygon : Node2D
{
    private LitPointLightNode2D _light;
    private Label _label;

    public override void _Ready()
    {
        _light = GetNode<LitPointLightNode2D>("LitPointLight2D");
        _label = GetNode<Label>("Label");
        UpdateLabel();
    }

    public override void _Process(double delta) => _light.GlobalPosition = GetGlobalMousePosition();

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.S })
        {
            _light.ShadowEnabled = !_light.ShadowEnabled;
            UpdateLabel();
        }
    }

    private void UpdateLabel() => _label.Text = $"Mouse: light   S: shadows {(_light.ShadowEnabled ? "on" : "off")}";
}
