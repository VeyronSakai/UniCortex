using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEngine;
using UnityEngine.TestTools;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class DomainReloadTimerTest
    {
        // Dedicated keys so that the test does not touch the Editor's own measurements.
        private const string KeyPrefix = "UniCortex.Tests.DomainReloadTimerTest";

        private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private DateTime _now;

        [SetUp]
        public void SetUp()
        {
            _now = Start;
        }

        [TearDown]
        public void TearDown()
        {
            CreateTimer().Clear();
        }

        [Test]
        public void OnUpdate_WithoutReload_MeasuresNothing()
        {
            // Arrange
            var timer = CreateTimer();

            // Act
            timer.OnUpdate();

            // Assert
            Assert.AreEqual(0, timer.LastMilliseconds);
            Assert.AreEqual(0, timer.FastestMilliseconds);
        }

        [Test]
        public void OnUpdate_AfterReload_MeasuresFromBeforeAssemblyReload()
        {
            // Arrange
            CreateTimer().OnBeforeAssemblyReload();
            _now = Start.AddMilliseconds(1_500);
            var timerOfNewDomain = CreateTimer();

            // Act
            timerOfNewDomain.OnUpdate();

            // Assert
            Assert.AreEqual(1_500, timerOfNewDomain.LastMilliseconds);
            Assert.AreEqual(1_500, timerOfNewDomain.FastestMilliseconds);
        }

        [Test]
        public void OnUpdate_MeasuresOnlyOnFirstCall()
        {
            // Arrange
            CreateTimer().OnBeforeAssemblyReload();
            _now = Start.AddMilliseconds(1_500);
            var timer = CreateTimer();
            timer.OnUpdate();
            _now = Start.AddMilliseconds(5_000);

            // Act
            timer.OnUpdate();

            // Assert
            Assert.AreEqual(1_500, timer.LastMilliseconds);
        }

        [Test]
        public void OnUpdate_SlowReload_KeepsFastestAndWarns()
        {
            // Arrange
            Reload(1_000);
            CreateTimer().OnBeforeAssemblyReload();
            _now = _now.AddMilliseconds(30_000);
            var timer = CreateTimer();
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[UniCortex\] The last domain reload took 30\.0 s"));

            // Act
            timer.OnUpdate();

            // Assert
            Assert.AreEqual(30_000, timer.LastMilliseconds);
            Assert.AreEqual(1_000, timer.FastestMilliseconds);
        }

        [Test]
        public void OnUpdate_ReloadSlightlySlowerThanFastest_DoesNotWarn()
        {
            // Arrange
            Reload(9_000);
            CreateTimer().OnBeforeAssemblyReload();
            _now = _now.AddMilliseconds(12_000);
            var timer = CreateTimer();

            // Act
            timer.OnUpdate();

            // Assert
            LogAssert.NoUnexpectedReceived();
            Assert.AreEqual(12_000, timer.LastMilliseconds);
            Assert.AreEqual(9_000, timer.FastestMilliseconds);
        }

        private DomainReloadTimer CreateTimer()
        {
            return new DomainReloadTimer(KeyPrefix, () => _now);
        }

        private void Reload(int milliseconds)
        {
            CreateTimer().OnBeforeAssemblyReload();
            _now = _now.AddMilliseconds(milliseconds);
            CreateTimer().OnUpdate();
        }
    }
}
