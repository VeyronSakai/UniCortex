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
    internal sealed class CSharpReferencesHandlerTest
    {
        [Test]
        public void HandleRequest_Returns200WithReferencePaths()
        {
            // Arrange
            var operations = new SpyCSharpScriptOperations();
            var router = new RequestRouter();
            new CSharpReferencesHandler(new GetCSharpReferencesUseCase(new FakeMainThreadDispatcher(), operations))
                .Register(router);
            var context = new FakeRequestContext(HttpMethodType.Get, ApiRoutes.CSharpReferences);

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("/path/to/UnityEngine.CoreModule.dll", context.ResponseBody);
        }
    }
}
