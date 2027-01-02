using Godot;

public partial class HarnessStats : Label
{
    private double _accum;
    private int _frames;
    private double _cpu;
    private double _gpu;
    private readonly bool _gpuTimer = !RenderingServer.GetVideoAdapterName().StartsWith("ANGLE");

    public override void _Ready()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.H })
            Toggle();
    }

    public void Toggle() => Visible = !Visible;

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        Rid vp = GetViewport().GetViewportRid();
        _frames++;
        _cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp);
        _gpu += GpuMs(vp);
        _accum += delta;
        if (_accum < 0.2)
            return;
        double fps = Engine.GetFramesPerSecond();
        string gpu = _gpuTimer ? $"{_gpu / _frames,6:F2} ms" : "   n/a";
        int draws = (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        Text = $"FPS    {Mathf.RoundToInt(fps),4}\nFrame  {1000.0 / Mathf.Max(fps, 1.0),6:F2} ms\nCPU    {_cpu / _frames,6:F2} ms\n"
            + $"GPU    {gpu}\nLights {LightCount(),4}\nDraws  {draws,5}";
        _accum = 0;
        _frames = 0;
        _cpu = 0;
        _gpu = 0;
    }

    private int LightCount()
    {
        int n = 0;
        foreach (Node node in GetTree().GetNodesInGroup("lit_lights"))
            if (node is Node2D light && light.Get("enabled").AsBool() && light.IsVisibleInTree())
                n++;
        return n;
    }

    private double GpuMs(Rid vp)
    {
        double ms = RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp);
        return _gpuTimer && ms >= 0 && ms < 10000 ? ms : 0;
    }
}
