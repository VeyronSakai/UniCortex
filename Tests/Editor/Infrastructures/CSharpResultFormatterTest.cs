using System;
using System.Collections.Generic;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class CSharpResultFormatterTest
    {
        [Test]
        public void Format_ReturnsStringAsItIs()
        {
            // Act
            var result = CSharpResultFormatter.Format("a \"quoted\"\nline");

            // Assert
            Assert.AreEqual("a \"quoted\"\nline", result);
        }

        [Test]
        public void Format_ReturnsNumbersInInvariantCulture()
        {
            // Act
            var integer = CSharpResultFormatter.Format(42);
            var floating = CSharpResultFormatter.Format(1.5f);

            // Assert
            Assert.AreEqual("42", integer);
            Assert.AreEqual("1.5", floating);
        }

        [Test]
        public void Format_ReturnsBooleansAndEnumsAsJson()
        {
            // Act
            var boolean = CSharpResultFormatter.Format(true);
            var enumValue = CSharpResultFormatter.Format(LogType.Warning);

            // Assert
            Assert.AreEqual("true", boolean);
            Assert.AreEqual("\"Warning\"", enumValue);
        }

        [Test]
        public void Format_ReturnsSerializableValueAsJson()
        {
            // Act
            var result = CSharpResultFormatter.Format(new Vector3(1f, 2f, 3f));

            // Assert
            Assert.AreEqual("{\"x\":1.0,\"y\":2.0,\"z\":3.0}", result);
        }

        [Test]
        public void Format_ReturnsUnityObjectAsNameTypeAndInstanceId()
        {
            // Arrange
            var gameObject = new GameObject("Formatter \"Target\"");

            try
            {
                // Act
                var result = CSharpResultFormatter.Format(gameObject);

                // Assert
                Assert.AreEqual(
                    "{\"name\":\"Formatter \\\"Target\\\"\",\"type\":\"UnityEngine.GameObject\"," +
                    $"\"instanceId\":{gameObject.GetInstanceID()}}}", result);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void Format_ReturnsNull_WhenUnityObjectIsDestroyed()
        {
            // Arrange
            var gameObject = new GameObject("FormatterDestroyed");
            Object.DestroyImmediate(gameObject);

            // Act
            var result = CSharpResultFormatter.Format(gameObject);

            // Assert
            Assert.AreEqual("null", result);
        }

        [Test]
        public void Format_ReturnsCollectionAsArrayOfJsonValues()
        {
            // Arrange
            var values = new List<object> { "a\tb", 1, null, new Vector2(1f, 2f) };

            // Act
            var result = CSharpResultFormatter.Format(values);

            // Assert
            Assert.AreEqual("[\"a\\tb\",1,null,{\"x\":1.0,\"y\":2.0}]", result);
        }

        [Test]
        public void Format_ReturnsToStringInJsonString_WhenValueIsNotSerializable()
        {
            // Act
            var result = CSharpResultFormatter.Format(new Uri("https://example.com/"));

            // Assert
            Assert.AreEqual("\"https://example.com/\"", result);
        }
    }
}
