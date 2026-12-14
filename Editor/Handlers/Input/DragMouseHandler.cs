using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.Input
{
    internal sealed class DragMouseHandler
    {
        private const string StartRequiredMessage = "Specify either fromX and fromY, or fromInstanceId.";

        private readonly DragMouseUseCase _useCase;

        public DragMouseHandler(DragMouseUseCase useCase)
        {
            _useCase = useCase;
        }

        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.InputMouseDrag, HandleAsync);
        }

        /// <summary>
        /// Non-nullable fields for JsonUtility (see PointerRequestParser).
        /// </summary>
        [Serializable]
        private class RawDragMouseRequest
        {
            public float fromX;
            public float fromY;
            public int fromInstanceId;
            public float toX;
            public float toY;
            public int toInstanceId;
            public string button;
            public float duration;
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var body = await context.ReadBodyAsync();

            if (string.IsNullOrEmpty(body))
            {
                await context.WriteBadRequestAsync(StartRequiredMessage);
                return;
            }

            var request = JsonUtility.FromJson<RawDragMouseRequest>(body);

            var start = PointerRequestParser.ParsePosition(body, request.fromX, request.fromY,
                request.fromInstanceId, "fromX", "fromY", "fromInstanceId", out var startError);
            if (start == null)
            {
                await context.WriteBadRequestAsync(startError);
                return;
            }

            var end = PointerRequestParser.ParsePosition(body, request.toX, request.toY, request.toInstanceId,
                "toX", "toY", "toInstanceId", out var endError);
            if (end == null)
            {
                await context.WriteBadRequestAsync(endError);
                return;
            }

            var button = string.IsNullOrEmpty(request.button) ? MouseButton.Left : request.button;
            var duration = PointerRequestParser.HasField(body, "duration")
                ? request.duration
                : DragMouseUseCase.DefaultDuration;

            DragMouseResponse response;
            try
            {
                response = await _useCase.ExecuteAsync(start, end, button, duration, cancellationToken);
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException
                                           or ArgumentException)
            {
                await context.WriteBadRequestAsync(ex.Message);
                return;
            }

            await context.WriteOkAsync(response);
        }
    }
}
