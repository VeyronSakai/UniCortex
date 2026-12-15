using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.GameObject
{
    internal sealed class CreateGameObjectHandler
    {
        private readonly CreateGameObjectUseCase _useCase;

        public CreateGameObjectHandler(CreateGameObjectUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.GameObjectCreate, HandleAsync);
        }

        /// <summary>
        /// JsonUtility does not support Nullable&lt;T&gt;, so use a non-nullable helper for deserialization.
        /// Field presence is detected via string matching where the default value is meaningful.
        /// </summary>
        [Serializable]
        private class RawCreateRequest
        {
            public string name;
            public int parentInstanceId;
            public int siblingIndex;
            public bool useRectTransform;
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var body = await context.ReadBodyAsync();

            if (string.IsNullOrEmpty(body))
            {
                await context.WriteBadRequestAsync("name is required.");
                return;
            }

            var request = JsonUtility.FromJson<RawCreateRequest>(body);

            if (string.IsNullOrEmpty(request.name))
            {
                await context.WriteBadRequestAsync("name is required.");
                return;
            }

            var siblingIndex = body.Contains("\"siblingIndex\"") ? (int?)request.siblingIndex : null;
            if (siblingIndex < 0)
            {
                await context.WriteBadRequestAsync("siblingIndex must be 0 or greater.");
                return;
            }

            var result = await _useCase.ExecuteAsync(request.name, request.parentInstanceId, siblingIndex,
                request.useRectTransform, cancellationToken);
            await context.WriteOkAsync(result);
        }
    }
}
