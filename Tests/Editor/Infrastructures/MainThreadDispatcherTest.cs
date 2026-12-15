using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Infrastructures;
using NUnit.Framework;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class MainThreadDispatcherTest
    {
        [Test]
        public void OnUpdate_ExecutesQueuedActionsInEnqueueOrder()
        {
            var dispatcher = new MainThreadDispatcher();
            var order = new List<int>();

            var first = dispatcher.RunOnMainThreadAsync(() => order.Add(1));
            var second = dispatcher.RunOnMainThreadAsync(() => order.Add(2));
            var third = dispatcher.RunOnMainThreadAsync(() => order.Add(3));

            Assert.IsFalse(first.IsCompleted);
            Assert.IsFalse(second.IsCompleted);
            Assert.IsFalse(third.IsCompleted);

            dispatcher.OnUpdate();

            first.GetAwaiter().GetResult();
            second.GetAwaiter().GetResult();
            third.GetAwaiter().GetResult();

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, order);
        }

        [Test]
        public void RunOnMainThreadAsync_CanceledBeforeUpdate_DoesNotExecuteAction()
        {
            var dispatcher = new MainThreadDispatcher();
            var executed = false;
            using var cts = new CancellationTokenSource();

            var task = dispatcher.RunOnMainThreadAsync(() => executed = true, cts.Token);

            cts.Cancel();
            dispatcher.OnUpdate();

            Assert.IsFalse(executed);
            Assert.Throws<TaskCanceledException>(() => task.GetAwaiter().GetResult());
        }

        [Test]
        public void RunOnMainThreadAsync_DoesNotKeepResults_WhileTheTokenLives()
        {
            // Arrange
            const int runCount = 20;
            var dispatcher = new MainThreadDispatcher();
            using var cts = new CancellationTokenSource();
            var results = new List<WeakReference>(runCount);

            // Act
            for (var i = 0; i < runCount; i++)
            {
                results.Add(RunAndForgetResult(dispatcher, cts.Token));
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            // Assert
            // The token of the HTTP server lives until the domain reloads, so a result still reachable from it would
            // stay until then. Mono's collector is conservative and may keep a few, but not all of them.
            Assert.Less(results.FindAll(result => result.IsAlive).Count, runCount / 2);
        }

        [Test]
        public void RunOnMainThreadAsync_WithAction_CancelsTheTask_WhenCanceledBeforeUpdate()
        {
            // Arrange
            var dispatcher = new MainThreadDispatcher();
            using var cts = new CancellationTokenSource();
            var task = dispatcher.RunOnMainThreadAsync(() => { }, cts.Token);

            // Act
            cts.Cancel();

            // Assert
            // Canceled right away, without waiting for the next update.
            Assert.IsTrue(task.IsCanceled);
            Assert.DoesNotThrow(() => dispatcher.OnUpdate());
        }

        /// <summary>
        /// Runs a function through the dispatcher and returns only a weak reference to what it returned.
        /// Not inlined, so that no local of the test keeps the result reachable.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference RunAndForgetResult(MainThreadDispatcher dispatcher, CancellationToken token)
        {
            var task = dispatcher.RunOnMainThreadAsync(() => new byte[1024], token);
            dispatcher.OnUpdate();
            return new WeakReference(task.GetAwaiter().GetResult());
        }
    }
}