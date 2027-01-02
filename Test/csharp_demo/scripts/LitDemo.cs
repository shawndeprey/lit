using System;
using System.Collections.Generic;
using Godot;
using Lit;

public partial class LitDemo : Node2D
{
    private const int MaxLights = 128;
    private const int CookieMaxLights = 64;
    private const int PropCount = 7;
    private const int CircleTexSize = 64;
    private const float CircleTexRadius = 30f;
    private const int AlgoStageLights = 12;
    private const int SkeletonRow = 5;
    private const float SkeletonRowDrop = 150f;
    private const double SweepSeconds = 4.0;
    private const int CaptureFrames = 90;
    private const string CookieDir = "res://Test/textures/cookies/";
    private const string SkeletonScene = "res://Test/nodes/skeleton_animated.tscn";

    private static readonly Color Brand = new("#ffca60");
    private static readonly Color DemoAmbient = new(0.02f, 0.02f, 0.03f);
    private static readonly Color TwilightAmbient = new(0.33f, 0.22f, 0.20f);
    private static readonly Color DayAmbient = new(0.30f, 0.28f, 0.24f);
    private static readonly Color NightAmbient = new(0.022f, 0.028f, 0.055f);
    private static readonly StringName LightingModelGlobal = "lit_lighting_model";

    private static readonly string[] CookieFiles =
        ["cookie_window.png", "cookie_blinds.png", "cookie_canopy.png", "cookie_flashlight.png", "cookie_soft_radial.png"];

    private enum Kind { Point, Spot, Dir, Cookie, DayNight, Stage, Swing }

    private sealed record Stage(string Id, string Name, string Description, double Duration, bool Auto);

    private sealed class DemoLight
    {
        public LitLightNode2D Node;
        public Kind Kind;
        public float BaseEnergy;
        public Vector2 Center;
        public double Rx;
        public double Ry;
        public double Speed;
        public double Phase;
        public double PulseSpeed;
        public double Hue = -1;
        public double DirSpeed;
        public Vector2? SweepFrom;
        public Vector2 SweepTo;

        public LitPositionalLightNode2D Positional => (LitPositionalLightNode2D)Node;
    }

    private sealed record Prop(Node2D Root, LitSprite Sprite);

    private static readonly Kind[] MixedKinds = [Kind.Point, Kind.Spot, Kind.Point, Kind.Dir];
    private static readonly Kind[] PointKinds = [Kind.Point];

    private bool _running;
    private bool _hold;
    private string _capture = "";
    private int _captureFrames;
    private int _stageIndex = -1;
    private double _stageTime;
    private double _clock;

    private ImageTexture _circleTexture;
    private Vector2 _areaCenter = new(576, 324);
    private Vector2 _areaHalf = new(560, 320);

    private readonly List<DemoLight> _lights = [];
    private readonly List<Prop> _props = [];
    private readonly List<Node> _originalLights = [];
    private LitCanvasModulate _modulate;
    private Color _originalAmbient = Colors.Black;
    private LitPostProcess _post;
    private bool _postWasVisible;
    private readonly Dictionary<Node2D, bool> _sceneEffects = [];
    private readonly List<LitPostEffect> _demoEffects = [];
    private LightingModel _originalModel;

    private readonly List<Texture2D> _cookies = [];
    private Texture2D _skullDiffuse;
    private Texture2D _skullNormal;
    private Texture2D _skullRoughness;
    private Texture2D _skullAo;
    private bool _propsAreSkulls;
    private bool _propsAreSkeletons;

    private CanvasLayer _ui;
    private Button _startButton;
    private Button _restartButton;
    private Button _skipButton;
    private Button _stopButton;
    private Button _splashButton;
    private Button _precompileButton;
    private Label _featureLabel;
    private Label _descriptionLabel;
    private Label _counterLabel;

    public override void _Ready()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        _circleTexture = MakeCircleTexture();
        BuildUi();
        SetUiState("idle");
        string stageId = "";
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("demo="))
                stageId = arg[5..];
            else if (arg.StartsWith("capture="))
                _capture = arg[8..];
        }
        int index = Array.FindIndex(Stages, s => s.Id == stageId);
        if (index < 0)
            return;
        GD.Seed(1);
        _hold = true;
        Begin();
        EnterStage(index);
    }

    public override void _ExitTree() => UnhookPrecompile();

    private static ImageTexture MakeCircleTexture()
    {
        Image img = Image.CreateEmpty(CircleTexSize, CircleTexSize, false, Image.Format.Rgba8);
        Vector2 center = new Vector2(CircleTexSize, CircleTexSize) * 0.5f;
        for (int y = 0; y < CircleTexSize; y++)
        {
            for (int x = 0; x < CircleTexSize; x++)
            {
                float distance = (new Vector2(x + 0.5f, y + 0.5f) - center).Length();
                img.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp(CircleTexRadius - distance + 0.5f, 0f, 1f)));
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    private void BuildUi()
    {
        _ui = new CanvasLayer { Layer = 128 };
        AddChild(_ui);
        var root = new Control();
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.MouseFilter = Control.MouseFilterEnum.Ignore;
        _ui.AddChild(root);

        _featureLabel = MakeLabel(root, 46, Brand);
        SetRect(_featureLabel, 0, 0, 1, 0, 0, 22, 0, 86);
        _descriptionLabel = MakeLabel(root, 21, new Color(0.9f, 0.92f, 0.96f));
        SetRect(_descriptionLabel, 0, 0, 1, 0, 0, 84, 0, 120);
        _counterLabel = MakeLabel(root, 15, new Color(0.7f, 0.72f, 0.8f));
        SetRect(_counterLabel, 0, 0, 1, 0, 0, 120, 0, 144);

        _startButton = MakeButton(root, "Start Performance Demo", Begin);
        SetRect(_startButton, 0, 1, 0, 1, 16, -58, 340, -16);
        _restartButton = MakeButton(root, "Restart Demo", Restart);
        SetRect(_restartButton, 0.5f, 0.5f, 0.5f, 0.5f, -150, 18, 150, 74);
        _skipButton = MakeButton(root, "Skip", Skip);
        SetRect(_skipButton, 1, 1, 1, 1, -150, -58, -16, -16);
        _stopButton = MakeButton(root, "Stop", Stop);
        SetRect(_stopButton, 0, 1, 0, 1, 16, -58, 150, -16);
        _splashButton = MakeButton(root, "Splash Screen", PlaySplash);
        SetRect(_splashButton, 0, 1, 0, 1, 356, -58, 560, -16);
        _precompileButton = MakeButton(root, "Precompile Shaders", Precompile);
        SetRect(_precompileButton, 0, 1, 0, 1, 576, -58, 826, -16);
    }

    private static Label MakeLabel(Control parent, int size, Color color)
    {
        var label = new Label();
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.9f));
        label.AddThemeConstantOverride("outline_size", 6);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Top;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        parent.AddChild(label);
        return label;
    }

    private static Button MakeButton(Control parent, string text, Action pressed)
    {
        var button = new Button { Text = text };
        button.AddThemeFontSizeOverride("font_size", 20);
        button.Pressed += pressed;
        parent.AddChild(button);
        return button;
    }

    private static void SetRect(Control control, float la, float ta, float ra, float ba, float lo, float to, float ro, float bo)
    {
        control.AnchorLeft = la;
        control.AnchorTop = ta;
        control.AnchorRight = ra;
        control.AnchorBottom = ba;
        control.OffsetLeft = lo;
        control.OffsetTop = to;
        control.OffsetRight = ro;
        control.OffsetBottom = bo;
    }

    private void SetUiState(string state)
    {
        bool running = state is "running" or "finale";
        _startButton.Visible = state == "idle";
        _restartButton.Visible = state == "finale";
        _skipButton.Visible = state == "running";
        _stopButton.Visible = running;
        _featureLabel.Visible = running;
        _descriptionLabel.Visible = running;
        _counterLabel.Visible = running;
        _splashButton.Visible = state == "idle";
        _precompileButton.Visible = state == "idle";
    }

    private void Begin()
    {
        ComputeArea();
        CaptureSceneState();
        SpawnProps();
        _running = true;
        SetUiState("running");
        EnterStage(0);
    }

    private void Restart()
    {
        Teardown();
        Begin();
    }

    private void Stop()
    {
        Teardown();
        SetUiState("idle");
    }

    private void Skip()
    {
        if (_running)
            NextStage();
    }

    private void PlaySplash()
    {
        _splashButton.Disabled = true;
        var splash = (CanvasLayer)GD.Load<GDScript>("res://addons/lit/nodes/lit_splash_screen.gd").New().AsGodotObject();
        splash.Connect("finished", Callable.From(() => _splashButton.Disabled = false));
        AddChild(splash);
    }

    private void Precompile()
    {
        if (!LitManager.PrecompileShaders())
            return;
        _precompileButton.Disabled = true;
        LitManager.PrecompileProgress += OnPrecompileProgress;
        LitManager.PrecompileFinished += OnPrecompileFinished;
    }

    private void OnPrecompileProgress(int done, int total, string label) =>
        _precompileButton.Text = $"{done}/{total} Shaders";

    private void OnPrecompileFinished()
    {
        UnhookPrecompile();
        _precompileButton.Text = "Precompile Shaders";
        _precompileButton.Disabled = false;
    }

    private void UnhookPrecompile()
    {
        if (!GetTree().Root.HasNode("LitManager"))
            return;
        LitManager.PrecompileProgress -= OnPrecompileProgress;
        LitManager.PrecompileFinished -= OnPrecompileFinished;
    }

    private void Teardown()
    {
        _running = false;
        _stageIndex = -1;
        ClearLights();
        ClearProps();
        foreach (Node light in _originalLights)
            if (IsInstanceValid(light))
                light.Set("enabled", true);
        _originalLights.Clear();
        if (_modulate != null)
            _modulate.Color = _originalAmbient;
        foreach (LitPostEffect effect in _demoEffects)
            if (IsInstanceValid(effect.LitNode))
                effect.LitNode.QueueFree();
        _demoEffects.Clear();
        foreach (var (node, visible) in _sceneEffects)
            if (IsInstanceValid(node))
                node.Visible = visible;
        _sceneEffects.Clear();
        if (_post != null)
            _post.LitNode.Visible = _postWasVisible;
        RenderingServer.GlobalShaderParameterSet(LightingModelGlobal, (int)_originalModel);
        _propsAreSkulls = false;
        _propsAreSkeletons = false;
    }

    private void CaptureSceneState()
    {
        _originalLights.AddRange(GetTree().GetNodesInGroup("lit_lights"));
        foreach (Node light in _originalLights)
            light.Set("enabled", false);
        _originalModel = LitManager.LightingModel;

        Node scene = GetTree().CurrentScene;
        Node modulate = FindLitNode(scene, "LitCanvasModulate");
        _modulate = modulate == null ? null : LitCanvasModulate.From(modulate);
        if (_modulate != null)
        {
            _originalAmbient = _modulate.Color;
            _modulate.Color = DemoAmbient;
        }

        Node post = FindLitNode(scene, "LitPostProcess");
        _post = post == null ? null : LitPostProcess.From(post);
        if (_post == null)
            return;
        _postWasVisible = _post.LitNode.Visible;
        foreach (Node2D effect in PostEffectNodes())
            _sceneEffects[effect] = effect.Visible;
        PostAllOff();
    }

    private void ComputeArea()
    {
        Camera2D camera = GetViewport().GetCamera2D();
        Vector2 size = GetViewportRect().Size;
        _areaCenter = camera?.GetScreenCenterPosition() ?? size * 0.5f;
        _areaHalf = size * 0.5f / (camera?.Zoom ?? Vector2.One) * 0.9f;
    }

    private static bool IsLitNode(Node node, string className)
    {
        for (Script script = node.GetScript().As<Script>(); script != null; script = script.GetBaseScript())
            if (script.GetGlobalName() == className)
                return true;
        return false;
    }

    private static Node FindLitNode(Node node, string className)
    {
        if (IsLitNode(node, className))
            return node;
        foreach (Node child in node.GetChildren())
            if (FindLitNode(child, className) is { } found)
                return found;
        return null;
    }

    private void SpawnProps()
    {
        for (int i = 0; i < PropCount; i++)
        {
            float angle = Mathf.Tau * i / PropCount;
            Vector2 offset = new(Mathf.Cos(angle) * _areaHalf.X * 0.55f, Mathf.Sin(angle) * _areaHalf.Y * 0.55f);
            MakeProp(_areaCenter + offset, Random(40, 68));
        }
    }

    private void MakeProp(Vector2 position, float radius)
    {
        var root = new Node2D { Position = position };
        AddChild(root);

        LitSprite sprite = LitSprite.Create();
        sprite.LitNode.Texture = _circleTexture;
        sprite.LitNode.Scale = Vector2.One * (radius / CircleTexRadius);
        sprite.LitNode.Modulate = new Color(0.82f, 0.84f, 0.92f);
        root.AddChild(sprite.LitNode);

        root.AddChild(MakeOccluder(CirclePolygon(radius)));
        _props.Add(new Prop(root, sprite));
    }

    private static LightOccluder2D MakeOccluder(Vector2[] polygon) =>
        new() { Occluder = new OccluderPolygon2D { Polygon = polygon } };

    private static Vector2[] CirclePolygon(float radius, int segments = 20)
    {
        var points = new Vector2[segments];
        for (int i = 0; i < segments; i++)
            points[i] = Vector2.FromAngle(Mathf.Tau * i / segments) * radius;
        return points;
    }

    private void ClearProps()
    {
        foreach (Prop prop in _props)
            prop.Root.QueueFree();
        _props.Clear();
    }

    private void ResetProps()
    {
        ClearProps();
        SpawnProps();
    }

    private static Texture2D LoadTexture(string path) =>
        ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

    private bool EnsureCookies()
    {
        if (_cookies.Count == 0)
            foreach (string file in CookieFiles)
                if (LoadTexture(CookieDir + file) is { } cookie)
                    _cookies.Add(cookie);
        return _cookies.Count > 0;
    }

    private bool EnsureSkullTextures()
    {
        _skullDiffuse ??= LoadTexture("res://Test/cinderskull_preview.png");
        _skullNormal ??= LoadTexture("res://Test/cinderskull_preview_n.png");
        _skullRoughness ??= LoadTexture("res://Test/cinderskull_preview_r.png");
        _skullAo ??= LoadTexture("res://Test/cinderskull_preview_o.png");
        return _skullDiffuse != null && _skullNormal != null;
    }

    private void SpawnSkullGrid()
    {
        if (!EnsureSkullTextures())
        {
            SpawnProps();
            return;
        }
        const int count = 5;
        float spacing = Mathf.Min(_areaHalf.X * 2f / (count + 1), 220f);
        for (int i = 0; i < count; i++)
            MakeSkullProp(new Vector2(_areaCenter.X + (i - (count - 1) * 0.5f) * spacing, _areaCenter.Y), 3f);
    }

    private void MakeSkullProp(Vector2 position, float scale)
    {
        var root = new Node2D { Position = position };
        AddChild(root);

        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://addons/lit/shaders/receiver/lit_receiver_fast.gdshader") };
        material.SetShaderParameter("self_shadow", true);
        material.SetShaderParameter("roughness_map", _skullRoughness);
        material.SetShaderParameter("roughness_value", 1.0);
        material.SetShaderParameter("ao_map", _skullAo);
        material.SetShaderParameter("metallic_value", 0.0);
        root.AddChild(new Sprite2D
        {
            Texture = new CanvasTexture { DiffuseTexture = _skullDiffuse, NormalTexture = _skullNormal },
            Scale = new Vector2(scale, scale),
            Material = material,
        });

        Vector2 half = _skullDiffuse.GetSize() * scale * 0.5f;
        root.AddChild(MakeOccluder([new(-half.X, -half.Y), new(half.X, -half.Y), new(half.X, half.Y), new(-half.X, half.Y)]));
        _props.Add(new Prop(root, null));
    }

    private bool SpawnSkeletonRow()
    {
        if (!ResourceLoader.Exists(SkeletonScene))
            return false;
        var packed = GD.Load<PackedScene>(SkeletonScene);
        for (int i = 0; i < SkeletonRow; i++)
        {
            var root = packed.Instantiate<Node2D>();
            root.Position = new Vector2(_areaCenter.X + (i - (SkeletonRow - 1) * 0.5f) * SkeletonSpacing, _areaCenter.Y + SkeletonRowDrop);
            AddChild(root);
            AnimatedSprite2D sprite = LitAnimatedSprite.From(FindLitNode(root, "LitAnimatedSprite2D")).LitNode;
            sprite.Play();
            sprite.Frame = i % Mathf.Max(sprite.SpriteFrames.GetFrameCount(sprite.Animation), 1);
            _props.Add(new Prop(root, null));
        }
        return true;
    }

    private float SkeletonSpacing => Mathf.Min(_areaHalf.X * 2f / (SkeletonRow + 1), 220f);

    private static float Random(double from, double to) => (float)GD.RandRange(from, to);

    private static double RandomSign() => GD.Randf() > 0.5f ? 1 : -1;

    private DemoLight SpawnLight(Kind kind, Color color, bool hueCycle = false)
    {
        LitLightNode2D node;
        switch (kind)
        {
            case Kind.Cookie:
                node = new LitPointLightNode2D
                {
                    Range = Random(220, 380),
                    Height = Random(12, 26),
                    Falloff = 0f,
                    Texture = _cookies[(int)(GD.Randi() % _cookies.Count)],
                    TextureSizeMode = TextureSizeMode.FitRange,
                    TextureScale = Random(0.72, 1.0),
                };
                break;
            case Kind.Spot:
                node = new LitSpotLightNode2D
                {
                    Range = Random(280, 460),
                    SpotAngle = Random(18, 42),
                    SpotSoftness = Random(0.45, 0.95),
                    Height = Random(20, 60),
                };
                break;
            case Kind.Dir:
                node = new LitDirectionalLightNode2D { Height = Random(10, 22) };
                break;
            default:
                node = new LitPointLightNode2D { Range = Random(220, 380), Height = Random(12, 26) };
                break;
        }
        node.Color = color;
        node.Energy = Random(1.3, 2.4);
        node.ShadowEnabled = true;
        node.ShadowAlgorithm = ShadowAlgorithm.ConeTraced;
        node.ShadowHardness = 0.5f;
        AddChild(node);

        var light = new DemoLight
        {
            Node = node,
            Kind = kind,
            BaseEnergy = node.Energy,
            Center = _areaCenter + new Vector2(
                Random(-_areaHalf.X * 0.18, _areaHalf.X * 0.18), Random(-_areaHalf.Y * 0.18, _areaHalf.Y * 0.18)),
            Rx = GD.RandRange(_areaHalf.X * 0.30, _areaHalf.X * 0.88),
            Ry = GD.RandRange(_areaHalf.Y * 0.30, _areaHalf.Y * 0.88),
            Speed = GD.RandRange(0.25, 0.9) * RandomSign(),
            Phase = GD.Randf() * Mathf.Tau,
            PulseSpeed = GD.Randf() > 0.45f ? GD.RandRange(1.5, 3.5) : 0,
            Hue = hueCycle ? GD.Randf() : -1,
            DirSpeed = GD.RandRange(0.15, 0.4) * RandomSign(),
        };
        _lights.Add(light);
        return light;
    }

    private DemoLight SpawnSteadyPoint(Color color, float range, float energy)
    {
        DemoLight light = SpawnLight(Kind.Point, color);
        light.Positional.Range = range;
        light.Node.Energy = energy;
        light.BaseEnergy = energy;
        light.PulseSpeed = 0;
        return light;
    }

    private void EnsureCount(int target, Kind[] kinds, bool colorful = true)
    {
        while (_lights.Count < target)
        {
            Kind kind = kinds[_lights.Count % kinds.Length];
            Color color = colorful ? Color.FromHsv(GD.Randf(), 0.85f, 1f) : new Color(1f, 0.94f, 0.82f);
            SpawnLight(kind, color, colorful);
        }
        while (_lights.Count > target)
        {
            _lights[^1].Node.QueueFree();
            _lights.RemoveAt(_lights.Count - 1);
        }
    }

    private void ClearLights()
    {
        foreach (DemoLight light in _lights)
            light.Node.QueueFree();
        _lights.Clear();
    }

    private void UpdateLights()
    {
        foreach (DemoLight light in _lights)
        {
            LitLightNode2D node = light.Node;
            switch (light.Kind)
            {
                case Kind.DayNight or Kind.Stage:
                    continue;
                case Kind.Swing:
                    light.Positional.TextureOffset = new Vector2((float)Math.Sin(_clock * 2.0) * 120f, 0f);
                    continue;
                case Kind.Dir:
                    node.Rotation = (float)(light.Phase + _clock * light.DirSpeed);
                    break;
                default:
                    double angle = _clock * light.Speed + light.Phase;
                    node.Position = light.Center + new Vector2((float)(Math.Cos(angle) * light.Rx), (float)(Math.Sin(angle) * light.Ry));
                    if (light.Kind == Kind.Spot)
                        node.Rotation = (_areaCenter - node.Position).Angle();
                    else if (light.Kind == Kind.Cookie)
                        node.Rotation = (float)(light.Phase + _clock * light.DirSpeed);
                    break;
            }
            if (light.PulseSpeed > 0)
                node.Energy = (float)(light.BaseEnergy * (0.72 + 0.28 * Math.Sin(_clock * light.PulseSpeed + light.Phase)));
            if (light.Hue >= 0)
                node.Color = Color.FromHsv((float)Mathf.PosMod(light.Hue + _clock * 0.05, 1.0), 0.85f, 1f);
        }
    }

    private IEnumerable<Node2D> PostEffectNodes()
    {
        foreach (Node child in _post.LitNode.GetChildren())
            if (IsLitNode(child, "LitPostEffect"))
                yield return (Node2D)child;
    }

    private void PostAllOff()
    {
        if (_post == null)
            return;
        _post.LitNode.Visible = false;
        foreach (Node2D effect in PostEffectNodes())
            effect.Visible = false;
    }

    private T Effect<T>(Func<Node, T> from, Func<T> create) where T : LitPostEffect
    {
        T effect = null;
        foreach (Node2D node in PostEffectNodes())
        {
            if (IsLitNode(node, typeof(T).Name))
            {
                effect = from(node);
                break;
            }
        }
        if (effect == null)
        {
            effect = create();
            _post.AddEffect(effect);
            _demoEffects.Add(effect);
        }
        effect.LitNode.Visible = true;
        return effect;
    }

    private LitPostBloom Bloom() => Effect(LitPostBloom.From, LitPostBloom.Create);

    private void EnterStage(int index)
    {
        _stageIndex = index;
        _stageTime = 0;
        Stage stage = Stages[index];
        _featureLabel.Text = stage.Name;
        _descriptionLabel.Text = stage.Description;
        _counterLabel.Text = $"{index + 1} / {Stages.Length}";
        SetUiState(stage.Id == "finale" ? "finale" : "running");

        if (!stage.Id.StartsWith("fx_") && stage.Id != "finale")
            PostAllOff();
        if (stage.Id != "daynight" && _modulate != null)
            _modulate.Color = DemoAmbient;
        RenderingServer.GlobalShaderParameterSet(LightingModelGlobal, (int)(stage.Id == "pbr" ? LightingModel.Pbr : LightingModel.Phong));
        if (stage.Id != "pbr" && _propsAreSkulls)
        {
            ResetProps();
            _propsAreSkulls = false;
        }
        if (stage.Id != "animated" && _propsAreSkeletons)
        {
            ResetProps();
            _propsAreSkeletons = false;
        }

        switch (stage.Id)
        {
            case "intro":
                ClearLights();
                SpawnLight(Kind.Point, new Color(1f, 0.9f, 0.75f));
                break;
            case "point":
                ClearLights();
                SpawnLight(Kind.Point, new Color(1f, 0.92f, 0.8f));
                break;
            case "dir":
                ClearLights();
                SpawnLight(Kind.Dir, new Color(1f, 0.95f, 0.85f));
                break;
            case "daynight":
                ClearLights();
                SpawnLight(Kind.Dir, new Color(1f, 0.6f, 0.35f)).Kind = Kind.DayNight;
                UpdateDayNight(0);
                break;
            case "spot":
                ClearLights();
                SpawnLight(Kind.Spot, new Color(0.6f, 0.8f, 1f));
                break;
            case "algo_ray":
                ClearLights();
                EnsureCount(AlgoStageLights, PointKinds);
                SetShadowAlgorithm(ShadowAlgorithm.Raymarched);
                break;
            case "algo_cone":
                EnsureCount(AlgoStageLights, PointKinds);
                SetShadowAlgorithm(ShadowAlgorithm.ConeTraced);
                break;
            case "algo_stoch":
                EnsureCount(AlgoStageLights, PointKinds);
                SetShadowAlgorithm(ShadowAlgorithm.Stochastic);
                break;
            case "colors":
                ClearLights();
                EnsureCount(12, MixedKinds);
                break;
            case "shadows":
                EnsureCount(24, [Kind.Point, Kind.Spot, Kind.Point]);
                break;
            case "negative":
                EnsureCount(18, [Kind.Point, Kind.Spot]);
                for (int i = 0; i < 2; i++)
                    SpawnSteadyPoint(Colors.White, 360f, 1.7f).Node.BlendMode = BlendMode.Subtract;
                break;
            case "masks":
                ClearLights();
                for (int i = 0; i < _props.Count; i++)
                    _props[i].Sprite.ReceiverMask = i % 2 == 0 ? 1 : 2;
                for (int i = 0; i < 6; i++)
                {
                    bool red = i % 2 == 0;
                    SpawnLight(Kind.Point, red ? new Color(1f, 0.3f, 0.3f) : new Color(0.4f, 0.55f, 1f)).Node.LightMask = red ? 1 : 2;
                }
                break;
            case "stress":
                foreach (Prop prop in _props)
                    prop.Sprite.ReceiverMask = 1;
                ClearLights();
                EnsureCount(8, MixedKinds);
                break;
            case "cookies":
                ClearLights();
                if (EnsureCookies())
                {
                    if (EnsureSkullTextures())
                    {
                        MakeSkullProp(_areaCenter, 3f);
                        _propsAreSkulls = true;
                    }
                    SpawnSwingLight();
                }
                EnsureCount(8, CookieKinds());
                break;
            case "pbr":
                ClearProps();
                ClearLights();
                SpawnSkullGrid();
                _propsAreSkulls = true;
                SpawnSteadyPoint(new Color(1f, 0.9f, 0.72f), 520f, 2f);
                SpawnSteadyPoint(new Color(0.7f, 0.82f, 1f), 520f, 1.6f).Phase = Mathf.Pi;
                break;
            case "animated":
                EnterAnimated();
                break;
            case "finale":
                EnsureCount(8, MixedKinds);
                break;
        }

        if (stage.Id == "fx_bloom")
            EnsureCount(8, MixedKinds);
        if (_post != null && (stage.Id.StartsWith("fx_") || stage.Id == "finale"))
            EnterEffects(stage.Id);
    }

    private void EnterAnimated()
    {
        ClearProps();
        ClearLights();
        if (SpawnSkeletonRow())
            _propsAreSkeletons = true;
        else
            SpawnProps();
        float rowY = _areaCenter.Y + SkeletonRowDrop;
        float reach = (SkeletonRow - 1) * 0.5f * SkeletonSpacing + 160f;
        DemoLight key = SpawnSteadyPoint(new Color(1f, 0.88f, 0.7f), 620f, 2.2f);
        key.Kind = Kind.Stage;
        key.Node.Height = 90f;
        key.SweepFrom = new Vector2(_areaCenter.X - reach, rowY - 40f);
        key.SweepTo = new Vector2(_areaCenter.X + reach, rowY - 40f);
        key.Node.Position = key.SweepFrom.Value;
        DemoLight fill = SpawnSteadyPoint(new Color(0.55f, 0.66f, 1f), 760f, 0.9f);
        fill.Kind = Kind.Stage;
        fill.Node.Position = new Vector2(_areaCenter.X, rowY - 260f);
        fill.Node.Height = 160f;
    }

    private void EnterEffects(string id)
    {
        LitPostBloom bloom = Bloom();
        switch (id)
        {
            case "fx_bloom":
                bloom.Threshold = 0.45f;
                bloom.Intensity = 1.1f;
                bloom.Radius = 4f;
                break;
            case "fx_halation":
                bloom.Threshold = 0.42f;
                bloom.Intensity = 1.2f;
                bloom.Radius = 4.5f;
                LitPostHalation halation = Effect(LitPostHalation.From, LitPostHalation.Create);
                halation.Threshold = 0.5f;
                halation.Intensity = 0.95f;
                halation.Radius = 6f;
                halation.Tint = new Color(1f, 0.3f, 0.1f);
                break;
            case "fx_grade":
                LitPostColorGrade grade = Effect(LitPostColorGrade.From, LitPostColorGrade.Create);
                grade.Contrast = 1.12f;
                grade.Saturation = 1.2f;
                Effect(LitPostLut.From, LitPostLut.Create).Preset = LutPreset.TealOrange;
                break;
            case "fx_crt":
                Effect(LitPostCrt.From, LitPostCrt.Create);
                break;
            case "fx_vhs":
                Effect(LitPostVhs.From, LitPostVhs.Create);
                break;
            case "fx_glitch":
                Effect(LitPostGlitch.From, LitPostGlitch.Create).Intensity = 0.5f;
                break;
        }
        _post.LitNode.Visible = true;
    }

    private void SetShadowAlgorithm(ShadowAlgorithm algorithm)
    {
        foreach (DemoLight light in _lights)
            light.Node.ShadowAlgorithm = algorithm;
    }

    private Kind[] CookieKinds() => EnsureCookies() ? [Kind.Cookie] : PointKinds;

    private void SpawnSwingLight()
    {
        var node = new LitPointLightNode2D
        {
            Position = _areaCenter + new Vector2(0f, -120f),
            Range = 380f,
            Height = 60f,
            Falloff = 0f,
            Texture = _cookies.Find(t => t.ResourcePath.Contains("window")) ?? _cookies[0],
            TextureSizeMode = TextureSizeMode.FitRange,
            TextureScale = 0.5f,
            Color = new Color(1f, 0.85f, 0.6f),
            Energy = 2f,
            ShadowEnabled = true,
            ShadowAlgorithm = ShadowAlgorithm.ConeTraced,
            ShadowHardness = 0.5f,
        };
        AddChild(node);
        _lights.Add(new DemoLight { Node = node, Kind = Kind.Swing });
    }

    private void UpdateStage(double time)
    {
        Stage stage = Stages[_stageIndex];
        switch (stage.Id)
        {
            case "stress":
                Ramp(time, stage.Duration, MixedKinds, MaxLights);
                break;
            case "cookies":
                Ramp(time, stage.Duration, CookieKinds(), CookieMaxLights);
                break;
            case "daynight":
                UpdateDayNight(Math.Clamp(time / stage.Duration, 0, 1));
                break;
            case "animated":
                UpdateSweep(time);
                break;
        }
    }

    private void Ramp(double time, double duration, Kind[] kinds, int max)
    {
        int target = (int)Mathf.Lerp(8.0, max, Math.Clamp(time / (duration * 0.75), 0, 1));
        if (target != _lights.Count)
            EnsureCount(target, kinds);
    }

    private void UpdateSweep(double time)
    {
        float weight = (float)Mathf.SmoothStep(0.0, 1.0, Mathf.PingPong(time / SweepSeconds, 1.0));
        foreach (DemoLight light in _lights)
            if (light.SweepFrom is { } from)
                light.Node.Position = from.Lerp(light.SweepTo, weight);
    }

    private void UpdateDayNight(double progress)
    {
        if (_lights.Count == 0)
            return;
        var node = (LitDirectionalLightNode2D)_lights[0].Node;
        bool day = progress < 0.5;
        float sweep = (float)Mathf.PosMod(progress * 2.0, 1.0);
        float elevation = Mathf.Sin(sweep * Mathf.Pi);
        node.Rotation = Mathf.Lerp(Mathf.Pi, 0f, sweep);
        node.ShadowLength = 0.008f + 0.992f * Mathf.Pow(1f - elevation, 1.6f);
        node.SourceAngle = Mathf.Lerp(8f, 18f, elevation);
        node.Height = Mathf.Lerp(20f, 110f, elevation);
        float lift = Mathf.SmoothStep(0f, 0.35f, elevation);
        node.Color = day
            ? new Color(1f, 0.5f, 0.25f).Lerp(new Color(1f, 0.93f, 0.82f), lift)
            : new Color(0.45f, 0.52f, 0.85f).Lerp(new Color(0.6f, 0.68f, 0.95f), lift);
        node.Energy = day ? lift : 0.45f * lift;
        if (_modulate != null)
            _modulate.Color = TwilightAmbient.Lerp(day ? DayAmbient : NightAmbient, Mathf.SmoothStep(0f, 0.5f, elevation));
    }

    private void NextStage()
    {
        if (_stageIndex + 1 < Stages.Length)
            EnterStage(_stageIndex + 1);
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        if (!_running)
            return;
        UpdateLights();
        _stageTime += delta;
        UpdateStage(_stageTime);
        Stage stage = Stages[_stageIndex];
        if (stage.Auto && _stageTime >= stage.Duration && !_hold)
            NextStage();
        if (_capture != "" && ++_captureFrames == CaptureFrames)
        {
            GetViewport().GetTexture().GetImage().SavePng(_capture);
            GD.Print($"DEMO capture={_capture}");
            GetTree().Quit();
        }
    }
}
