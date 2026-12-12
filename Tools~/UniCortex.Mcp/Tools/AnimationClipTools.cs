using System.ComponentModel;
using System.Text.Json.Serialization;
using JetBrains.Annotations;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Core.UseCases;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Mcp.Tools;

[McpServerToolType, UsedImplicitly]
public class AnimationClipTools(AnimationClipUseCase animationClipUseCase, IAsyncOperationSequencer sequencer)
{
    private const string AssetPathDescription =
        "AnimationClip asset path (e.g. \"Assets/Animations/FadeIn.anim\").";

    private const string AnimatorRelativePathDescription =
        "Path of the animated object relative to the Animator root (e.g. \"Root/Child\"); " +
        "empty for the Animator's own GameObject.";

    private const string ComponentTypeDescription =
        "Fully qualified type of the animated component " +
        "(e.g. \"UnityEngine.Transform\", \"UnityEngine.RectTransform\", \"UnityEngine.UI.Image\", \"UnityEngine.GameObject\").";

    private const string AssemblyNameDescription =
        "Assembly of the component type " +
        "(e.g. \"UnityEngine.CoreModule\" for Transform/RectTransform/GameObject, \"UnityEngine.UI\" for Image).";

    private const string PropertyNameDescription =
        "Serialized float property to animate (e.g. \"m_Color.a\", \"m_AnchoredPosition.y\", \"m_IsActive\").";

    [McpServerTool(Name = "create_animation_clip", ReadOnly = false),
     Description("Create a new empty AnimationClip (.anim file) at the asset path."),
     UsedImplicitly]
    public ValueTask<CallToolResult> CreateAnimationClipAsync(
        [Description("Asset path ending with \".anim\" (e.g. \"Assets/Animations/FadeIn.anim\").")]
        string assetPath,
        [Description("Whether the clip loops (Loop Time).")]
        bool loop = false,
        [Description("Sample rate in frames per second.")]
        float frameRate = 60f,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => animationClipUseCase.CreateAsync(assetPath, loop, frameRate, ct), cancellationToken);

    [McpServerTool(Name = "get_animation_curves", ReadOnly = true),
     Description(
         "Get an AnimationClip's settings (frameRate, loop, length) and all float curves with their keys " +
         "and keyCount. Infinite tangents (stepped keys) are ±3.4028235E+38 (float max). For a large clip, list " +
         "the curves with includeKeys=false first, then get the keys of the curves you need."),
     UsedImplicitly]
    public ValueTask<CallToolResult> GetAnimationCurvesAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description("Return only the curves of this path ('' for the GameObject with the Animator).")]
        string? animatorRelativePath = null,
        [Description("Return only the curves of this property, e.g. 'm_LocalPosition.x'.")]
        string? propertyName = null,
        [Description("Include the keys of each curve. Defaults to true.")]
        bool? includeKeys = null,
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => animationClipUseCase.GetCurvesAsync(assetPath, animatorRelativePath, propertyName, includeKeys,
                ct), cancellationToken);

    [McpServerTool(Name = "set_animation_curve", ReadOnly = false),
     Description(
         "Set one float curve of an AnimationClip, replacing all of its existing keys. " +
         "Creates the curve if it does not exist."),
     UsedImplicitly]
    public ValueTask<CallToolResult> SetAnimationCurveAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(ComponentTypeDescription)] string componentType,
        [Description(AssemblyNameDescription)] string assemblyName,
        [Description(PropertyNameDescription)] string propertyName,
        [Description("Keys of the curve (at least one; unique times).")]
        AnimationKeyParameter[] keys,
        [Description(AnimatorRelativePathDescription)] string animatorRelativePath = "",
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => animationClipUseCase.SetCurveAsync(assetPath, animatorRelativePath, componentType, assemblyName,
                propertyName, keys.Select(k => k.ToInput()).ToList(), ct),
            cancellationToken);

    [McpServerTool(Name = "remove_animation_curve", ReadOnly = false),
     Description("Remove one float curve from an AnimationClip."),
     UsedImplicitly]
    public ValueTask<CallToolResult> RemoveAnimationCurveAsync(
        [Description(AssetPathDescription)] string assetPath,
        [Description(ComponentTypeDescription)] string componentType,
        [Description(AssemblyNameDescription)] string assemblyName,
        [Description(PropertyNameDescription)] string propertyName,
        [Description(AnimatorRelativePathDescription)] string animatorRelativePath = "",
        CancellationToken cancellationToken = default)
        => McpToolExecution.ExecuteTextAsync(sequencer,
            ct => animationClipUseCase.RemoveCurveAsync(assetPath, animatorRelativePath, componentType,
                assemblyName, propertyName, ct),
            cancellationToken);
}

[UsedImplicitly]
public sealed class AnimationKeyParameter
{
    [JsonPropertyName("time"), Description("Key time in seconds.")]
    public float Time { get; init; }

    [JsonPropertyName("value"), Description("Key value.")]
    public float Value { get; init; }

    [JsonPropertyName("inTangent"),
     Description("Incoming tangent (slope), used only with tangentMode Free. " +
                 "±3.4028235E+38 is infinite (holds the value until the next key).")]
    public float InTangent { get; init; }

    [JsonPropertyName("outTangent"),
     Description("Outgoing tangent (slope), used only with tangentMode Free. " +
                 "±3.4028235E+38 is infinite (holds the value until the next key).")]
    public float OutTangent { get; init; }

    [JsonPropertyName("tangentMode"),
     Description("Tangent mode for both sides: Free (default; uses inTangent/outTangent, and 0 tangents give " +
                 "a smooth ease in/out), Auto, ClampedAuto, Linear or Constant.")]
    public string? TangentMode { get; init; }

    internal AnimationCurveKeyInput ToInput() => new()
    {
        time = Time,
        value = Value,
        inTangent = InTangent,
        outTangent = OutTangent,
        tangentMode = TangentMode ?? string.Empty
    };
}
