#nullable disable
#pragma warning disable

public partial class Flicker : Lit.LitPointLightNode2D
{
    public override void _EnterTree() { }
    public override void _Process(double delta) => Energy = 3f;
}
