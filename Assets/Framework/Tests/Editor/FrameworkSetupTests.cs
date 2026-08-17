using System.Linq;
using Framework.Editor;
using NUnit.Framework;

namespace Framework.Editor.Tests
{
    public class FrameworkSetupTests
    {
        [Test]
        public void MergeDefines_AddsEveryRequiredDefine()
        {
            var merged = FrameworkSetup.MergeDefines("", FrameworkSetup.RequiredDefines);
            var symbols = merged.Split(';');

            Assert.IsTrue(FrameworkSetup.RequiredDefines.All(symbols.Contains));
        }

        [Test]
        public void MergeDefines_PreservesExistingSymbolsWithoutDuplicates()
        {
            var merged = FrameworkSetup.MergeDefines("PHY2D_ENABLED;ODIN_INSPECTOR", FrameworkSetup.RequiredDefines);
            var symbols = merged.Split(';');

            Assert.AreEqual(symbols.Length, symbols.Distinct().Count());
            Assert.IsTrue(symbols.Contains("PHY2D_ENABLED"));
            Assert.IsTrue(symbols.Contains("ODIN_INSPECTOR"));
        }

        [Test]
        public void MergeDefines_IsIdempotent()
        {
            var once = FrameworkSetup.MergeDefines("", FrameworkSetup.RequiredDefines);
            var twice = FrameworkSetup.MergeDefines(once, FrameworkSetup.RequiredDefines);

            Assert.AreEqual(once, twice);
        }
    }
}
