using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.Profiler
{
    internal sealed class GetProfilerSettingsHandler
    {
        private readonly GetProfilerSettingsUseCase _useCase;

        public GetProfilerSettingsHandler(GetProfilerSettingsUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers GET /profiler/settings.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Get, ApiRoutes.ProfilerSettings, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            try
            {
                var settings = await _useCase.ExecuteAsync(cancellationToken);
                await context.WriteResponseAsync(HttpStatusCodes.Ok, JsonUtility.ToJson(settings));
            }
            catch (InvalidOperationException ex)
            {
                // An unsupported Unity version.
                var errorJson = JsonUtility.ToJson(new ErrorResponse(ex.Message));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
            }
        }
    }
}
