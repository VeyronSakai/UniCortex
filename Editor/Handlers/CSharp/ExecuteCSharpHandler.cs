using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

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
            var request = await context.ReadJsonBodyAsync<ExecuteCSharpRequest>();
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
            await context.WriteOkAsync(response);
        }
    }
}
