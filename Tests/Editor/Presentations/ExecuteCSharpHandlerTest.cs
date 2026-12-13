using System;
using System.Threading;
using NUnit.Framework;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers.CSharp;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class ExecuteCSharpHandlerTest
    {
        private SpyCSharpScriptOperations _operations;
        private RequestRouter _router;

        [SetUp]
        public void SetUp()
        {
            _operations = new SpyCSharpScriptOperations();
            _router = new RequestRouter();
            new ExecuteCSharpHandler(new ExecuteCSharpUseCase(new FakeMainThreadDispatcher(), _operations))
                .Register(_router);
        }

        [Test]
        public void HandleRequest_Returns200WithResponse_AndPassesDecodedAssembly()
        {
            // Arrange
            var assembly = new byte[] { 1, 2, 3 };
            var body = $"{{\"assembly\":\"{Convert.ToBase64String(assembly)}\"}}";
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.CSharpExecute, body);

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("\"result\":\"42\"", context.ResponseBody);
            CollectionAssert.AreEqual(assembly, _operations.LastAssembly);
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"assembly\":\"\"}")]
        public void HandleRequest_Returns400_WhenAssemblyMissing(string body)
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.CSharpExecute, body);

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("assembly is required", context.ResponseBody);
            Assert.AreEqual(0, _operations.ExecuteCallCount);
        }

        [Test]
        public void HandleRequest_Returns400_WhenAssemblyIsNotBase64()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.CSharpExecute,
                "{\"assembly\":\"not base64!\"}");

            // Act
            _router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("assembly is not valid Base64", context.ResponseBody);
            Assert.AreEqual(0, _operations.ExecuteCallCount);
        }
    }
}
