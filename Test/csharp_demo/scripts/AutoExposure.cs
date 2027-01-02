using System.Collections.Generic;
using Godot;
using Lit;

public partial class AutoExposure : Node2D
{
    [Export] public double StartDelay { get; set; } = 0.5;
    [Export] public double CascadeWindow { get; set; } = 4.0;
    [Export] public float FlashEnergy { get; set; } = 5f;
    [Export] public float FlashRange { get; set; } = 1536f;
    [Export] public double RampUp { get; set; } = 0.05;
    [Export] public double RampDown { get; set; } = 0.1;

    private sealed class Flash
    {
        public LitPointLightNode2D Light;
        public float Energy;
        public float Range;
        public double Start;
    }

    private readonly List<Flash> _flashes = [];
    private double _time;

    public override void _Ready()
    {
        foreach (Node child in GetNode("Lights").GetChildren())
        {
            var light = (LitPointLightNode2D)child;
            light.Color = Color.FromHsv(GD.Randf(), (float)GD.RandRange(0.6, 1.0), 1f);
            _flashes.Add(new Flash { Light = light, Energy = light.Energy, Range = light.Range });
        }
        GetNode<Button>("UI/FlashButton").Pressed += StartCascade;
        StartCascade();
    }

    private void StartCascade()
    {
        foreach (Flash flash in _flashes)
            flash.Start = _time + StartDelay + GD.Randf() * CascadeWindow;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        foreach (Flash flash in _flashes)
        {
            double phase = 0;
            if (_time > flash.Start && _time < flash.Start + RampUp)
                phase = (_time - flash.Start) / RampUp;
            else if (_time >= flash.Start + RampUp && _time < flash.Start + RampUp + RampDown)
                phase = 1 - (_time - flash.Start - RampUp) / RampDown;
            float energy = Mathf.Lerp(flash.Energy, FlashEnergy, (float)phase);
            float range = Mathf.Lerp(flash.Range, FlashRange, (float)phase);
            if (flash.Light.Energy != energy)
                flash.Light.Energy = energy;
            if (flash.Light.Range != range)
                flash.Light.Range = range;
        }
    }
}
