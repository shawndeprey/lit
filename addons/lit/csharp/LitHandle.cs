#nullable disable
#pragma warning disable

using System;
using Godot;

namespace Lit;

public abstract class LitHandle<T> where T : Node
{
    public T LitNode { get; }

    private protected LitHandle(Node node, string scriptPath)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (!Extends(node, scriptPath))
            throw new ArgumentException($"{node.Name} does not use {scriptPath.GetFile()}.", nameof(node));
        LitNode = (T)node;
    }

    private protected static Node New(string scriptPath) =>
        (Node)GD.Load<GDScript>(scriptPath).New().AsGodotObject();

    private static bool Extends(Node node, string scriptPath)
    {
        for (Script s = node.GetScript().As<Script>(); s != null; s = s.GetBaseScript())
            if (s.ResourcePath == scriptPath)
                return true;
        return false;
    }
}
