using System;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class ConsoleLogCollectorTest
    {
        [Test]
        public void GetLogs_ReturnsTheLastEntries_InTheOrderTheyWereLogged()
        {
            // Arrange
            var collector = new ConsoleLogCollector();
            var id = Guid.NewGuid().ToString("N");
            Debug.Log($"ConsoleLogCollectorTest first {id}");
            Debug.LogWarning($"ConsoleLogCollectorTest second {id}");

            // Act
            var logs = collector.GetLogs(2);

            // Assert
            Assert.AreEqual(2, logs.Count);
            Assert.AreEqual($"ConsoleLogCollectorTest first {id}", logs[0].message.TrimEnd());
            Assert.AreEqual("Log", logs[0].type);
            Assert.AreEqual($"ConsoleLogCollectorTest second {id}", logs[1].message.TrimEnd());
            Assert.AreEqual("Warning", logs[1].type);
        }

        [Test]
        public void GetLogs_SkipsTheLevelsLeftOut_AndStillReturnsTheWholeEntry()
        {
            // Arrange
            var collector = new ConsoleLogCollector();
            var id = Guid.NewGuid().ToString("N");
            Debug.LogWarning($"ConsoleLogCollectorTest warning {id}");
            Debug.Log($"ConsoleLogCollectorTest later log {id}");
            Debug.Log($"ConsoleLogCollectorTest last log {id}");

            // Act
            // The logs after the warning are skipped by their mode alone, without reading their messages.
            var warnings = collector.GetLogs(1, includeStackTrace: true, showLog: false, showWarning: true,
                showError: false);

            // Assert
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual("Warning", warnings[0].type);
            Assert.AreEqual($"ConsoleLogCollectorTest warning {id}", warnings[0].message.TrimEnd());
            StringAssert.Contains(nameof(GetLogs_SkipsTheLevelsLeftOut_AndStillReturnsTheWholeEntry),
                warnings[0].stackTrace);
        }

        [Test]
        public void GetLogs_ReturnsNoEntry_WhenEveryLevelIsLeftOut()
        {
            // Arrange
            var collector = new ConsoleLogCollector();
            Debug.Log("ConsoleLogCollectorTest any log");

            // Act
            var logs = collector.GetLogs(10, showLog: false, showWarning: false, showError: false);

            // Assert
            CollectionAssert.IsEmpty(logs);
        }
    }
}
