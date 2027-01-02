using Godot;

public partial class LineLightCamera : Camera2D
{
    private const float Step = 1.15f;

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } button)
            return;
        float factor;
        if (button.ButtonIndex == MouseButton.WheelUp)
            factor = Step;
        else if (button.ButtonIndex == MouseButton.WheelDown)
            factor = 1f / Step;
        else
            return;
        Vector2 anchor = GetGlobalMousePosition();
        Vector2 oldZoom = Zoom;
        Zoom = (Zoom * factor).Clamp(new Vector2(0.1f, 0.1f), new Vector2(16f, 16f));
        GlobalPosition += (anchor - GlobalPosition) * (Vector2.One - oldZoom / Zoom);
    }
}
