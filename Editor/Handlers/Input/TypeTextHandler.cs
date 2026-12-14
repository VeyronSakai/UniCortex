using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Handlers.Input
{
    internal sealed class TypeTextHandler
    {
        private readonly TypeTextUseCase _useCase;

        public TypeTextHandler(TypeTextUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.InputTextType, HandleAsync);
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var request = await context.ReadJsonBodyAsync<TypeTextRequest>();
            if (request == null)
            {
                await context.WriteBadRequestAsync(TypeTextUseCase.TextRequiredMessage);
                return;
            }


            try
            {
                await _useCase.ExecuteAsync(request.text, cancellationToken);
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException
                                           or ArgumentException)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(new TypeTextResponse(true));
        }
    }
}
