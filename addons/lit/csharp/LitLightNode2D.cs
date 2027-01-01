#nullable disable
#pragma warning disable

using Godot;

namespace Lit;

[Tool]
public abstract partial class LitLightNode2D : Node2D
{
    private static readonly StringName HostName = "_csharp_host";
    private static readonly StringName VersionName = "lit_version";
    private static readonly StringName ValidateMethod = "_validate_property";
    private static readonly StringName WarningsMethod = "_get_configuration_warnings";

    public Node2D LitNode => _litNode;
    private Node2D _litNode;

    [Export]
    private string lit_version
    {
        get { _version = _litNode.Get(VersionName).AsString(); return _version; }
        set => _litNode.Set(VersionName, value);
    }
    private string _version = "";

    protected LitLightNode2D(string scriptPath)
    {
        foreach (Node child in GetChildren(true))
        {
            if (child.Get(HostName).As<Node>() == this && child.GetScript().As<Script>().ResourcePath == scriptPath)
            {
                _litNode = (Node2D)child;
                return;
            }
        }
        _litNode = (Node2D)GD.Load<GDScript>(scriptPath).New().AsGodotObject();
        _litNode.Name = $"_LitLight{_litNode.GetInstanceId()}";
        _litNode.Set(HostName, this);
        AddChild(_litNode, false, InternalMode.Front);
        _litNode.Connect(GodotObject.SignalName.PropertyListChanged, new Callable(this, GodotObject.MethodName.NotifyPropertyListChanged));
    }

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        if (property["name"].AsStringName() == VersionName)
            property["usage"] = (int)(PropertyUsageFlags.Storage | PropertyUsageFlags.ScriptVariable);
        if (_litNode == null || !LitNames.ByProperty.TryGetValue(property["name"].AsString(), out StringName name))
            return;
        Godot.Collections.Dictionary inner = property.Duplicate();
        inner["name"] = name;
        _litNode.Call(ValidateMethod, inner);
        property["usage"] = inner["usage"];
        property["hint_string"] = inner["hint_string"];
    }

    public override string[] _GetConfigurationWarnings() =>
        _litNode.HasMethod(WarningsMethod) ? _litNode.Call(WarningsMethod).AsStringArray() : [];
}
