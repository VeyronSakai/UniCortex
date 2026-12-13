using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.CSharp
{
    internal sealed class ExecuteCSharpHandler
    {
        private readonly ExecuteCSharpUseCase _useCase;

        public ExecuteCSharpHandler(ExecuteCSharpUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /csharp/execute.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.CSharpExecute, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var body = await context.ReadBodyAsync();
            var request = string.IsNullOrEmpty(body) ? null : JsonUtility.FromJson<ExecuteCSharpRequest>(body);
            if (string.IsNullOrEmpty(request?.assembly))
            {
                throw new ArgumentException("assembly is required.");
            }

            byte[] assembly;
            try
            {
                assembly = Convert.FromBase64String(request.assembly);
            }
            catch (FormatException)
            {
                throw new ArgumentException("assembly is not valid Base64.");
            }

            // The code's exception is part of a 200 response, so that the logs it emitted are returned with it.
            var response = await _useCase.ExecuteAsync(assembly, cancellationToken);
            await context.WriteResponseAsync(HttpStatusCodes.Ok, JsonUtility.ToJson(response));
        }
    }
}
