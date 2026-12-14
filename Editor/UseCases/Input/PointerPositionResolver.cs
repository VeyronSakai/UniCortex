using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;

namespace UniCortex.Editor.UseCases
{
    /// <summary>
    /// Converts a PointerPosition into Game View coordinates.
    /// </summary>
    internal sealed class PointerPositionResolver
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IUIPointerTargetOperations _uiPointerTargetOperations;

        public PointerPositionResolver(IMainThreadDispatcher dispatcher,
            IUIPointerTargetOperations uiPointerTargetOperations)
        {
            _dispatcher = dispatcher;
            _uiPointerTargetOperations = uiPointerTargetOperations;
        }

        /// <summary>
        /// Returns Coordinates as they are. For a Target, goes to the main thread to look up the center of its UI
        /// object.
        /// </summary>
        public async Task<(float x, float y)> ResolveAsync(PointerPosition position,
            CancellationToken cancellationToken)
        {
            switch (position)
            {
                case PointerPosition.Coordinates coordinates:
                    return (coordinates.X, coordinates.Y);

                case PointerPosition.Target target:
                    var task = await _dispatcher.RunOnMainThreadAsync(
                        () => _uiPointerTargetOperations.GetTargetCenterAsync(target.InstanceId, cancellationToken),
                        cancellationToken);
                    return await task;

                default:
                    throw new ArgumentException($"Unsupported pointer position: {position}.");
            }
        }
    }
}
