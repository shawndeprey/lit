using System.Collections.Generic;
using System.Linq;
using Godot;
using Lit;

public partial class RangeDemo : Node2D
{
    private const double ColorInterval = 0.5;
    private const int None = 4096;

    private LitPointLightNode2D _light;
    private (LitPointLightNode2D Light, LitPointLightNode2D Floor)[] _pairs;
    private List<BaseButton> _boxes;
    private double _accumulator;

    public override void _Ready()
    {
        _light = GetNode<LitPointLightNode2D>("Lights/LitSpotLight2D");
        _pairs =
        [
            (_light, GetNode<LitPointLightNode2D>("Lights/FloorLight")),
            (GetNode<LitPointLightNode2D>("Lights/LitSpotLight2D2"), GetNode<LitPointLightNode2D>("Lights/FloorLight2")),
        ];
        _boxes = GetNode("UILayer/UI").GetChildren().Cast<BaseButton>().ToList();
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        foreach (BaseButton box in _boxes)
            box.Toggled += _ => ApplyRanges();
        ApplyRanges();
    }

    public override void _Process(double delta)
    {
        foreach (var (light, floor) in _pairs)
            floor.Color = light.Color;
        _accumulator += delta;
        if (_accumulator < ColorInterval)
            return;
        _accumulator = 0;
        foreach (var (light, _) in _pairs)
            CreateTween().TweenProperty(light, nameof(LitPointLightNode2D.Color), Color.FromHsv(GD.Randf(), 1f, 1f), ColorInterval);
    }

    private void ApplyRanges()
    {
        List<int> zs = _boxes.Where(b => b.ButtonPressed && IsZ(b)).Select(BoxValue).ToList();
        List<int> layers = _boxes.Where(b => b.ButtonPressed && !IsZ(b)).Select(BoxValue).ToList();
        foreach (var (light, _) in _pairs)
        {
            light.RangeZMin = zs.Count > 0 ? zs.Min() : None;
            light.RangeZMax = zs.Count > 0 ? zs.Max() : None;
            light.RangeLayerMin = layers.Count > 0 ? layers.Min() : None;
            light.RangeLayerMax = layers.Count > 0 ? layers.Max() : None;
        }
        foreach (BaseButton box in _boxes)
        {
            int value = BoxValue(box);
            int low = IsZ(box) ? _light.RangeZMin : _light.RangeLayerMin;
            int high = IsZ(box) ? _light.RangeZMax : _light.RangeLayerMax;
            box.SetPressedNoSignal(value >= low && value <= high);
        }
    }

    private static bool IsZ(Node box) => box.Name.ToString().StartsWith('Z');

    private static int BoxValue(Node box) => box.Name.ToString()[(IsZ(box) ? 1 : 5)..].ToInt();
}
