using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.Handlers;
using UniCortex.Editor.Tests.TestDoubles;
using NUnit.Framework;
using UnityEngine;

namespace UniCortex.Editor.Tests.Presentations
{
    [TestFixture]
    internal sealed class RequestContextExtensionsTest
    {
        [Test]
        public void ReadJsonBodyAsync_ReturnsRequest_WhenBodyIsJson()
        {
            // Arrange
            var body = JsonUtility.ToJson(new StopTimelineRequest { instanceId = 42 });
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.TimelineStop, body);

            // Act
            var request = context.ReadJsonBodyAsync<StopTimelineRequest>().GetAwaiter().GetResult();

            // Assert
            Assert.IsNotNull(request);
            Assert.AreEqual(42, request.instanceId);
        }

        [Test]
        public void ReadJsonBodyAsync_ReturnsNull_WhenBodyIsEmpty()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.TimelineStop, "");

            // Act
            var request = context.ReadJsonBodyAsync<StopTimelineRequest>().GetAwaiter().GetResult();

            // Assert
            Assert.IsNull(request);
        }

        [Test]
        public void WriteOkAsync_Writes200WithJson()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.TimelineStop);

            // Act
            context.WriteOkAsync(new StopTimelineResponse(true)).GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.Ok, context.ResponseStatusCode);
            Assert.IsTrue(JsonUtility.FromJson<StopTimelineResponse>(context.ResponseBody).success);
        }

        [Test]
        public void WriteBadRequestAsync_Writes400WithErrorMessage()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.TimelineStop);

            // Act
            context.WriteBadRequestAsync("instanceId is required.").GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.BadRequest, context.ResponseStatusCode);
            Assert.AreEqual("instanceId is required.",
                JsonUtility.FromJson<ErrorResponse>(context.ResponseBody).error);
        }

        [Test]
        public void WriteErrorAsync_WritesStatusCodeWithErrorMessage()
        {
            // Arrange
            var context = new FakeRequestContext(HttpMethodType.Post, ApiRoutes.MenuItemExecute);

            // Act
            context.WriteErrorAsync(HttpStatusCodes.NotFound, "Not found").GetAwaiter().GetResult();

            // Assert
            Assert.AreEqual(HttpStatusCodes.NotFound, context.ResponseStatusCode);
            Assert.AreEqual("Not found", JsonUtility.FromJson<ErrorResponse>(context.ResponseBody).error);
        }
    }
}
