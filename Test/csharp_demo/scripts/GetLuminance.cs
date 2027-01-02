using Godot;
using Lit;

public partial class GetLuminance : Node2D
{
    private LitSprite _skull;
    private LitPointLightNode2D _light;
    private Label _label;

    public override void _Ready()
    {
        _skull = LitSprite.From(GetNode("Skeleton/LitSprite2D"));
        _light = GetNode<LitPointLightNode2D>("Lights/LitPointLight2D");
        _label = GetNode<Label>("UI/LuminanceLabel");
        GetNode<CheckButton>("UI/MaskToggle").Toggled += OnMaskToggled;
    }

    public override void _Process(double delta)
    {
        _light.GlobalPosition = GetGlobalMousePosition();
        _label.Text = $"Skull luminance: {_skull.GetLuminance():F3}";
    }

    private void OnMaskToggled(bool ignore)
    {
        int bit = _light.LightMask;
        _skull.ReceiverMask = ignore ? _skull.ReceiverMask & ~bit : _skull.ReceiverMask | bit;
    }
}
