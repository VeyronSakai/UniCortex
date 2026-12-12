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
        private static readonly string[] s_noCounters = Array.Empty<string>();

        [Test]
        public void ExecuteAsync_PassesParameters_And_ReturnsSummary()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var summary = new GetProfilerSummaryResponse { frameCount = 300 };
            var operations = new SpyProfilerOperations { SummaryResult = summary };
            var useCase = new GetProfilerSummaryUseCase(dispatcher, operations);
            var counters = new[] { "Batches Count" };

            // Act
            var result = useCase.ExecuteAsync(3, "Render Thread", counters, 5, CancellationToken.None)
                .GetAwaiter().GetResult();

            // Assert
            Assert.AreSame(summary, result);
            Assert.AreEqual(3, operations.LastMarkerCount);
            Assert.AreEqual("Render Thread", operations.LastThreadName);
            Assert.AreSame(counters, operations.LastCounterNames);
            Assert.AreEqual(5, operations.LastCallStackCount);
            Assert.AreEqual(1, dispatcher.CallCount);
        }

        [Test]
        public void ExecuteAsync_WithCallStackCountZero_Summarizes()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new GetProfilerSummaryUseCase(dispatcher, operations);

            // Act
            useCase.ExecuteAsync(1, GetProfilerSummaryRequest.MainThreadName, s_noCounters, 0,
                CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(0, operations.LastCallStackCount);
        }

        [TestCase(0, "Main Thread", 10, "markerCount must be 1 or more")]
        [TestCase(-1, "Main Thread", 10, "markerCount must be 1 or more")]
        [TestCase(10, "Main Thread", -1, "callStackCount must be 0 or more")]
        [TestCase(10, "", 10, "threadName must not be empty")]
        public void ExecuteAsync_WithInvalidParameter_ThrowsWithoutDispatching(int markerCount, string threadName,
            int callStackCount, string expectedMessage)
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var operations = new SpyProfilerOperations();
            var useCase = new GetProfilerSummaryUseCase(dispatcher, operations);

            // Act
            var ex = Assert.Throws<ArgumentException>(() =>
                useCase.ExecuteAsync(markerCount, threadName, s_noCounters, callStackCount, CancellationToken.None)
                    .GetAwaiter().GetResult());

            // Assert
            StringAssert.Contains(expectedMessage, ex.Message);
            CollectionAssert.IsEmpty(operations.Calls);
            Assert.AreEqual(0, dispatcher.CallCount);
        }
    }
}
