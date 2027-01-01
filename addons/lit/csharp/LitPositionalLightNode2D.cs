#nullable disable
#pragma warning disable

using Godot;

namespace Lit;

[Tool]
public abstract partial class LitPositionalLightNode2D : LitLightNode2D
{
    protected LitPositionalLightNode2D(string scriptPath) : base(scriptPath) { }
}
