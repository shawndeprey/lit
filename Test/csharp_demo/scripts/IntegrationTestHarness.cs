using System.Collections.Generic;
using Godot;

public partial class IntegrationTestHarness : Node
{
    private const string ThumbDir = "res://Test/integration_test_harness/thumbnails/";

    private Button _back;
    private Button _statsButton;
    private HarnessStats _stats;
    private HarnessMenu _menu;
    private Node _scene;
    private readonly HashSet<string> _done = [];

    public override void _Ready()
    {
        _back = GetNode<Button>("BackLayer/Back");
        _statsButton = GetNode<Button>("BackLayer/StatsBtn");
        _stats = GetNode<HarnessStats>("BackLayer/Stats");
        _back.Pressed += ShowMenu;
        _statsButton.Pressed += _stats.Toggle;
        ShowMenu();
    }

    private void ShowMenu()
    {
        UnloadScene();
        _back.Visible = false;
        _menu = GD.Load<PackedScene>("res://Test/integration_test_harness/harness_menu.tscn").Instantiate<HarnessMenu>();
        AddChild(_menu);
        _menu.Build(Entries());
        _menu.Selected += Open;
    }

    private void Open(HarnessEntry entry)
    {
        UnloadScene();
        if (_menu != null)
        {
            RemoveChild(_menu);
            _menu.QueueFree();
            _menu = null;
        }
        _done.Add(entry.Scene);
        using var packed = GD.Load<PackedScene>(entry.Scene);
        _scene = packed.Instantiate();
        AddChild(_scene);
        _back.Visible = true;
    }

    private void UnloadScene()
    {
        if (_scene == null)
            return;
        RemoveChild(_scene);
        _scene.QueueFree();
        _scene = null;
        Viewport vp = GetViewport();
        vp.CanvasTransform = Transform2D.Identity;
        vp.GlobalCanvasTransform = Transform2D.Identity;
        vp.CanvasCullMask = 0xFFFFFFFF;
    }

    private List<HarnessEntry> Entries()
    {
        var entries = new List<HarnessEntry>();
        foreach ((string name, string scene) in Scenes)
        {
            string thumb = ThumbDir + scene.GetFile().GetBaseName() + ".png";
            entries.Add(new HarnessEntry(name, scene, ResourceLoader.Exists(thumb) ? GD.Load<Texture2D>(thumb) : null, _done.Contains(scene)));
        }
        return entries;
    }
}
