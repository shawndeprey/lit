using Godot;

public partial class PlayerMove : Node2D
{
    private static readonly (Key Key, Vector2 Direction)[] Keys =
    [
        (Key.A, Vector2.Left), (Key.Left, Vector2.Left),
        (Key.D, Vector2.Right), (Key.Right, Vector2.Right),
        (Key.W, Vector2.Up), (Key.Up, Vector2.Up),
        (Key.S, Vector2.Down), (Key.Down, Vector2.Down),
    ];

    [Export] public float Speed { get; set; } = 40f;

    public override void _Process(double delta)
    {
        Vector2 direction = Vector2.Zero;
        foreach (var (key, step) in Keys)
            if (Input.IsPhysicalKeyPressed(key))
                direction += step;
        Position += direction.LimitLength() * Speed * (float)delta;
    }
}
