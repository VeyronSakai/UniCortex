using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;

namespace UniCortex.Editor.UseCases
{
    internal sealed class SetComponentPropertyUseCase
    {
        private readonly IMainThreadDispatcher _dispatcher;
        private readonly IComponentOperations _operations;

        public SetComponentPropertyUseCase(IMainThreadDispatcher dispatcher, IComponentOperations operations)
        {
            _dispatcher = dispatcher;
            _operations = operations;
        }

        /// <summary>
        /// Sets the property of the component at componentIndex among the components of the same type, on the
        /// main thread.
        /// </summary>
        public async Task ExecuteAsync(int instanceId, string componentType, string assemblyName,
            int componentIndex, string propertyPath, string value, CancellationToken cancellationToken = default)
        {
            await _dispatcher.RunOnMainThreadAsync(
                () => _operations.SetProperty(instanceId, componentType, assemblyName, componentIndex, propertyPath,
                    value),
                cancellationToken);
        }
    }
}
