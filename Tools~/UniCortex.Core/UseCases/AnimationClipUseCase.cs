using System.Text.Json;
using UniCortex.Core.Domains;
using UniCortex.Core.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Core.UseCases;

public class AnimationClipUseCase(IUnityEditorClient client)
{
    private static readonly JsonSerializerOptions s_keysJsonOptions =
        new(JsonOptions.Default) { PropertyNameCaseInsensitive = true };

    public async ValueTask<string> CreateAsync(string assetPath, bool loop, float frameRate,
        CancellationToken cancellationToken = default)
    {
        var request = new CreateAnimationClipRequest { assetPath = assetPath, loop = loop, frameRate = frameRate };
        var response = await client.PostAsync<CreateAnimationClipRequest, CreateAnimationClipResponse>(
            ApiRoutes.AnimationClipCreate, request, cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    /// <summary>
    /// Gets the clip settings and its float curves, optionally only the curves of a path ("" for the GameObject with
    /// the Animator) and a property, and without their keys.
    /// </summary>
    public async ValueTask<string> GetCurvesAsync(string assetPath, string? animatorRelativePath = null,
        string? propertyName = null, bool? includeKeys = null, CancellationToken cancellationToken = default)
    {
        var request = new GetAnimationCurvesRequest
        {
            assetPath = assetPath,
            animatorRelativePath = animatorRelativePath,
            propertyName = propertyName,
            includeKeys = includeKeys
        };
        var response = await client.GetAsync<GetAnimationCurvesRequest, GetAnimationCurvesResponse>(
            ApiRoutes.AnimationClipCurves, request, cancellationToken);
        return JsonSerializer.Serialize(response, JsonOptions.Default);
    }

    public async ValueTask<string> SetCurveAsync(string assetPath, string animatorRelativePath, string componentType,
        string assemblyName, string propertyName, List<AnimationCurveKeyInput> keys,
        CancellationToken cancellationToken = default)
    {
        var request = new SetAnimationCurveRequest
        {
            assetPath = assetPath,
            animatorRelativePath = animatorRelativePath,
            componentType = componentType,
            assemblyName = assemblyName,
            propertyName = propertyName,
            keys = keys
        };
        await client.PostAsync<SetAnimationCurveRequest, SetAnimationCurveResponse>(
            ApiRoutes.AnimationClipSetCurve, request, cancellationToken);
        return $"Curve '{animatorRelativePath}:{componentType}.{propertyName}' set with {keys.Count} key(s).";
    }

    public async ValueTask<string> RemoveCurveAsync(string assetPath, string animatorRelativePath, string componentType,
        string assemblyName, string propertyName, CancellationToken cancellationToken = default)
    {
        var request = new RemoveAnimationCurveRequest
        {
            assetPath = assetPath,
            animatorRelativePath = animatorRelativePath,
            componentType = componentType,
            assemblyName = assemblyName,
            propertyName = propertyName
        };
        await client.PostAsync<RemoveAnimationCurveRequest, RemoveAnimationCurveResponse>(
            ApiRoutes.AnimationClipRemoveCurve, request, cancellationToken);
        return $"Curve '{animatorRelativePath}:{componentType}.{propertyName}' removed.";
    }

    /// <summary>
    /// Parses a JSON array of keys (e.g. [{"time":0,"value":0,"tangentMode":"Linear"}]).
    /// </summary>
    public static List<AnimationCurveKeyInput> ParseKeys(string keysJson)
    {
        return JsonSerializer.Deserialize<List<AnimationCurveKeyInput>>(keysJson, s_keysJsonOptions)
               ?? throw new ArgumentException("keys must be a JSON array.");
    }
}
