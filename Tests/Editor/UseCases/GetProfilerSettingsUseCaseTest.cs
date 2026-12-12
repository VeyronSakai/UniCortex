using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class GetProfilerSettingsUseCaseTest
    {
        [Test]
        public void ExecuteAsync_ReturnsSettings_OnMainThread()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var settings = new GetProfilerSettingsResponse { deepProfiling = true };
            var operations = new SpyProfilerOperations { SettingsResult = settings };
            var useCase = new GetProfilerSettingsUseCase(dispatcher, operations);

            // Act
            var result = useCase.ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreSame(settings, result);
            CollectionAssert.AreEqual(new[] { nameof(SpyProfilerOperations.GetSettings) }, operations.Calls);
            Assert.AreEqual(1, dispatcher.CallCount);
        }
    }
}
