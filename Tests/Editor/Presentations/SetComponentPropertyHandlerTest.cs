using System.Threading;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Infrastructures;
using UniCortex.Editor.Tests.TestDoubles;
using UniCortex.Editor.UseCases;
using NUnit.Framework;
using UniCortex.Editor.Handlers.Component;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class SetComponentPropertyHandlerTest
    {
        [Test]
        public void HandleSetProperty_Returns200_WhenValid()
        {
            var dispatcher = new FakeMainThreadDispatcher();
            var ops = new SpyComponentOperations();
            var useCase = new SetComponentPropertyUseCase(dispatcher, ops);
            var handler = new SetComponentPropertyHandler(useCase);

            var router = new RequestRouter();
            handler.Register(router);

            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ComponentSetProperty,
                "{\"instanceId\":123,\"componentType\":\"UnityEngine.Transform\",\"assemblyName\":\"UnityEngine.CoreModule\",\"propertyPath\":\"m_LocalPosition.x\",\"value\":\"1.5\"}");

            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            StringAssert.Contains("true", context.ResponseBody);
            Assert.AreEqual(123, ops.LastSetPropertyInstanceId);
            Assert.AreEqual("UnityEngine.Transform", ops.LastSetPropertyComponentType);
            Assert.AreEqual("UnityEngine.CoreModule", ops.LastSetPropertyAssembly);
            Assert.AreEqual("m_LocalPosition.x", ops.LastSetPropertyPath);
            Assert.AreEqual("1.5", ops.LastSetPropertyValue);
            Assert.AreEqual(0, ops.LastSetPropertyComponentIndex);
        }

        [Test]
        public void HandleSetProperty_PassesComponentIndex()
        {
            // Arrange
            var dispatcher = new FakeMainThreadDispatcher();
            var ops = new SpyComponentOperations();
            var useCase = new SetComponentPropertyUseCase(dispatcher, ops);
            var handler = new SetComponentPropertyHandler(useCase);

            var router = new RequestRouter();
            handler.Register(router);

            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ComponentSetProperty,
                "{\"instanceId\":123,\"componentType\":\"UnityEngine.BoxCollider\",\"assemblyName\":\"UnityEngine.PhysicsModule\",\"componentIndex\":1,\"propertyPath\":\"m_IsTrigger\",\"value\":\"true\"}");

            // Act
            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.AreEqual(1, ops.LastSetPropertyComponentIndex);
        }

        [Test]
        public void HandleSetProperty_Returns400_WhenBodyEmpty()
        {
            var dispatcher = new FakeMainThreadDispatcher();
            var ops = new SpyComponentOperations();
            var useCase = new SetComponentPropertyUseCase(dispatcher, ops);
            var handler = new SetComponentPropertyHandler(useCase);

            var router = new RequestRouter();
            handler.Register(router);

            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ComponentSetProperty, "");

            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
        }

        [Test]
        public void HandleSetProperty_Returns400_WhenPropertyPathMissing()
        {
            var dispatcher = new FakeMainThreadDispatcher();
            var ops = new SpyComponentOperations();
            var useCase = new SetComponentPropertyUseCase(dispatcher, ops);
            var handler = new SetComponentPropertyHandler(useCase);

            var router = new RequestRouter();
            handler.Register(router);

            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.ComponentSetProperty,
                "{\"instanceId\":123,\"componentType\":\"UnityEngine.Transform\",\"assemblyName\":\"UnityEngine.CoreModule\"}");

            router.HandleRequestAsync(context, CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            StringAssert.Contains("propertyPath is required", context.ResponseBody);
        }
    }
}
