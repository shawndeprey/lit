using Godot;
using Lit;

public partial class PostRuntimeExamples : Node2D
{
    private ShaderMaterial _dissolve;
    private ShaderMaterial _frost;

    public override void _Ready()
    {
        _dissolve = (ShaderMaterial)GetNode<CanvasItem>("GroupDissolve/CanvasGroup").Material;
        _frost = (ShaderMaterial)GetNode<CanvasItem>("ScreenTextureFrost/Skull/Frost").Material;
        LitSprite skull = LitSprite.From(GetNode("PrePassHueShift/Skull"));
        using ViewportTexture prePass = GetNode<SubViewport>("PrePassHueShift/PrePass").GetTexture();
        using var texture = (CanvasTexture)skull.LitNode.Texture;
        texture.DiffuseTexture = prePass;
    }

    public override void _Process(double delta)
    {
        double t = Time.GetTicksMsec() / 1000.0;
        _dissolve.SetShaderParameter("threshold", 0.5 + 0.45 * Mathf.Sin(t * 0.8));
        _frost.SetShaderParameter("amount", 0.5 + 0.5 * Mathf.Sin(t * 0.6));
    }
}
