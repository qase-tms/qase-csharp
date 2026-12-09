using Qase.Csharp.Commons.Attributes;
using Qase.XUnit.Reporter;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Qase.XUnit.Reporter.Tests
{
    public class PlanSelectionTests
    {
        private static readonly IReadOnlyCollection<long> Plan = new HashSet<long> { 102, 501 };

        private static ITestMethod TestMethod(string name)
        {
            var testMethod = new Mock<ITestMethod>();
            testMethod.Setup(m => m.Method).Returns(Reflector.Wrap(typeof(PlanSample).GetMethod(name)!));
            return testMethod.Object;
        }

        [Theory]
        [InlineData(nameof(PlanSample.InPlan), true)]
        [InlineData(nameof(PlanSample.OneOfSeveralIdsInPlan), true)]
        [InlineData(nameof(PlanSample.ReqnrollScenario), true)]
        [InlineData(nameof(PlanSample.NotInPlan), false)]
        [InlineData(nameof(PlanSample.WithoutId), false)]
        public void IsSelected_KeepsOnlyTestsLinkedToPlanCases(string method, bool selected)
        {
            QaseTestFramework.IsSelected(TestMethod(method), Plan).Should().Be(selected);
        }

        [Fact]
        public void IsSelected_WithoutPlan_KeepsEveryTest()
        {
            QaseTestFramework.IsSelected(TestMethod(nameof(PlanSample.WithoutId)), null).Should().BeTrue();
        }

        [Fact]
        public void Framework_IsTheDefaultXunitFramework()
        {
            typeof(QaseTestFramework).Should().BeDerivedFrom<XunitTestFramework>();
        }
    }

    public class PlanSample
    {
        [QaseIds(102)]
        public void InPlan() { }

        [QaseIds(101, 501)]
        public void OneOfSeveralIdsInPlan() { }

        [QaseIds(101)]
        public void NotInPlan() { }

        public void WithoutId() { }

        [Trait("Category", "QaseId:501")]
        public void ReqnrollScenario() { }
    }
}
