using System;
using NUnit.Framework;

namespace Game.AutoBuilder.Tests
{
    public class BuildFileNameTests
    {
        private static readonly DateTime Time = new DateTime(2026, 10, 3, 15, 30, 45);

        [Test]
        public void ReleaseName_CarriesVersionCodeAndTime()
        {
            Assert.AreEqual("PortalQuest_v0.0.2_c3_2026-10-03_1530.aab",
                AutoBuilderPaths.BuildFileName("Portal Quest", "0.0.2", 3, AabBuildKind.Release, AndroidPackageFormat.Aab, Time));
        }

        [Test]
        public void DevelopmentName_IsMarked()
        {
            Assert.AreEqual("PortalQuest_v1.0.0_c12_dev_2026-10-03_1530.aab",
                AutoBuilderPaths.BuildFileName("Portal Quest", "1.0.0", 12, AabBuildKind.Development, AndroidPackageFormat.Aab, Time));
        }

        [Test]
        public void ApkName_EndsInApk()
        {
            Assert.AreEqual("PortalQuest_v1.0.0_c12_dev_2026-10-03_1530.apk",
                AutoBuilderPaths.BuildFileName("Portal Quest", "1.0.0", 12, AabBuildKind.Development, AndroidPackageFormat.Apk, Time));
        }

        [Test]
        public void CharactersWindowsCannotTake_AreDropped()
        {
            Assert.AreEqual("PortalQuest_v1.0_c1_2026-10-03_1530.aab",
                AutoBuilderPaths.BuildFileName("Portal: Quest?", "1/.0", 1, AabBuildKind.Release, AndroidPackageFormat.Aab, Time));
        }

        [Test]
        public void EmptyProductName_FallsBackToGame()
        {
            StringAssert.StartsWith("Game_v",
                AutoBuilderPaths.BuildFileName("", "1.0.0", 1, AabBuildKind.Release, AndroidPackageFormat.Aab, Time));
        }
    }
}
