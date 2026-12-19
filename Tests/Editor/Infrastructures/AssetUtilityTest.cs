using System;
using NUnit.Framework;
using UniCortex.Editor.Infrastructures;
using UnityEditor;
using UnityEngine;

namespace UniCortex.Editor.Tests.Infrastructures
{
    [TestFixture]
    internal sealed class AssetUtilityTest
    {
        private const string RootFolder = "Assets/AssetUtilityTest";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(RootFolder);
        }

        [Test]
        public void EnsureParentFolderExists_CreatesNestedFolders_WhenMissing()
        {
            // Arrange
            const string assetPath = RootFolder + "/Nested/Deep/Foo.anim";

            // Act
            AssetUtility.EnsureParentFolderExists(assetPath);

            // Assert
            Assert.IsTrue(AssetDatabase.IsValidFolder(RootFolder + "/Nested/Deep"));
        }

        [Test]
        public void EnsureParentFolderExists_DoesNothing_WhenParentIsAssets()
        {
            // Act & Assert
            Assert.DoesNotThrow(() => AssetUtility.EnsureParentFolderExists("Assets/Foo.anim"));
        }

        [Test]
        public void EnsureParentFolderExists_Throws_WhenPathIsNotUnderAssets()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => AssetUtility.EnsureParentFolderExists("Foo.anim"));
            Assert.Throws<ArgumentException>(() =>
                AssetUtility.EnsureParentFolderExists("NotAssets/Sub/Foo.anim"));
        }

        [TestCase("Assets/../../Foo.anim")]
        [TestCase("Assets/AssetUtilityTest/../../../Foo.anim")]
        [TestCase("../Foo.anim")]
        [TestCase("Assets\\..\\..\\Foo.anim")]
        [TestCase("/tmp/Foo.anim")]
        [TestCase("C:/Foo.anim")]
        public void EnsureParentFolderExists_Throws_WhenPathLeavesTheProject(string assetPath)
        {
            // Act & Assert
            var ex = Assert.Throws<ArgumentException>(() => AssetUtility.EnsureParentFolderExists(assetPath));
            StringAssert.Contains("without '..'", ex.Message);
        }

        [Test]
        public void CreateAsset_CreatesAssetInMissingFolder()
        {
            // Arrange
            const string assetPath = RootFolder + "/Clips/Foo.anim";
            var asset = new AnimationClip();

            // Act
            AssetUtility.CreateAsset(asset, assetPath);

            // Assert
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath));
        }
    }
}
