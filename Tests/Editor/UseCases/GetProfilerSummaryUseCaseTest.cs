using System;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.UseCases
{
    [TestFixture]
    internal sealed class GetProfilerSummaryUseCaseTest
    {
        [Test]
        public void ExecuteAsync_PassesMarkerCount_And_ReturnsSummary()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var summary = new GetProfilerSummaryResponse { frameCount = 300 };
            var operations = new SpyProfilerOperations { SummaryResult = summary };
            var useCase = new GetProfilerSummaryUseCase(dispatcher, operations);

            // Act
            var result = useCase.ExecuteAsync(3, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreSame(summary, result);
            Assert.AreEqual(3, operations.LastMarkerCount);
            Assert.AreEqual(1, dispatcher.CallCount);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void ExecuteAsync_WithMarkerCountLessThanOne_ThrowsWithoutDispatching(int markerCount)
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new GetProfilerSummaryUseCase(dispatcher, operations);

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                useCase.ExecuteAsync(markerCount, CancellationToken.None).GetAwaiter().GetResult());

            // Assert
            StringAssert.Contains("markerCount must be 1 or more", ex.Message);
            CollectionAssert.IsEmpty(operations.Calls);
            Assert.AreEqual(0, dispatcher.CallCount);
        }
    }
}
