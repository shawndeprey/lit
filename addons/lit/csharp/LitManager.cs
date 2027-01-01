#nullable disable
#pragma warning disable

using System;
using Godot;

namespace Lit;

public static class LitManager
{
    private static readonly NodePath AutoloadPath = "LitManager";
    private static readonly StringName SampleLuminanceMethod = "sample_luminance";
    private static readonly StringName PrecompileShadersMethod = "precompile_shaders";
    private static readonly StringName PrecompileProgressSignal = "precompile_progress";
    private static readonly StringName PrecompileFinishedSignal = "precompile_finished";
    private static readonly StringName LightingModelName = "lighting_model";
    private static readonly StringName ShadowStepScalingName = "shadow_step_scaling";
    private static readonly StringName ShadowStepsMaxName = "shadow_steps_max";
    private static readonly StringName ShadowSamplesMaxName = "shadow_samples_max";

    public static Node LitNode =>
        (Engine.GetMainLoop() as SceneTree)?.Root.GetNodeOrNull(AutoloadPath)
        ?? throw new InvalidOperationException("The LitManager autoload is not running. Enable the Lit plugin; it only runs in the game, not the editor.");

    public static LightingModel LightingModel => (LightingModel)LitNode.Get(LightingModelName).AsInt32();

    public static bool ShadowStepScaling => LitNode.Get(ShadowStepScalingName).AsBool();

    public static int ShadowStepsMax => LitNode.Get(ShadowStepsMaxName).AsInt32();

    public static int ShadowSamplesMax => LitNode.Get(ShadowSamplesMaxName).AsInt32();

    public static event Action<int, int, string> PrecompileProgress
    {
        add => Subscribe(PrecompileProgressSignal, Callable.From(value));
        remove => Unsubscribe(PrecompileProgressSignal, Callable.From(value));
    }

    public static event Action PrecompileFinished
    {
        add => Subscribe(PrecompileFinishedSignal, Callable.From(value));
        remove => Unsubscribe(PrecompileFinishedSignal, Callable.From(value));
    }

    public static bool PrecompileShaders() => LitNode.Call(PrecompileShadersMethod).AsBool();

    public static float SampleLuminance(Vector2 worldPos, int receiverMask = 1, int shadowIgnoreMask = 0,
        Node excludeOccludersOf = null, float directionalHorizontalScale = 32f, int receiverZ = 0, int receiverLayer = 0) =>
        LitNode.Call(SampleLuminanceMethod, worldPos, receiverMask, shadowIgnoreMask, excludeOccludersOf,
            directionalHorizontalScale, receiverZ, receiverLayer).AsSingle();

    private static void Subscribe(StringName signal, Callable handler) =>
        LitNode.Connect(signal, handler, (uint)GodotObject.ConnectFlags.ReferenceCounted);

    private static void Unsubscribe(StringName signal, Callable handler)
    {
        if (LitNode.IsConnected(signal, handler))
            LitNode.Disconnect(signal, handler);
    }
}
