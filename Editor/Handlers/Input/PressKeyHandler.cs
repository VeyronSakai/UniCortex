using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.Input
{
    internal sealed class PressKeyHandler
    {
        private readonly PressKeyUseCase _useCase;

        public PressKeyHandler(PressKeyUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.InputKeyPress, HandleAsync);
        }

        /// <summary>
        /// Non-nullable fields for JsonUtility, which does not support nullable types.
        /// </summary>
        [Serializable]
        private class RawPressKeyRequest
        {
            public string[] keys;
            public float holdDuration;
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<RawPressKeyRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(PressKeyUseCase.KeysRequiredMessage);
                return;
            }


            try
            {
                await _useCase.ExecuteAsync(request.keys, request.holdDuration, cancellationToken);
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException
                                           or ArgumentException)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new PressKeyResponse(true));
        }
    }
}
