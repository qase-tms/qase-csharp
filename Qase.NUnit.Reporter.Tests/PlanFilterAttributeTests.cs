using System.Collections.Generic;
using System.Linq;
using NUnit.Framework.Internal;
using Qase.Csharp.Commons.Attributes;

namespace Qase.NUnit.Reporter.Tests
{
    public class PlanFilterAttributeTests
    {
        private static readonly IReadOnlyCollection<long> Plan = new HashSet<long> { 102, 501 };

        private static TestMethod Method(string name) =>
            new TestMethod(new MethodWrapper(typeof(PlanSample), name));

        private static TestFixture Fixture(params Test[] tests)
        {
            var fixture = new TestFixture(new TypeWrapper(typeof(PlanSample)));
            foreach (var test in tests)
                fixture.Add(test);
            return fixture;
        }

        private static List<string> Names(TestSuite suite) =>
            suite.Tests.SelectMany(t => t is TestSuite s && t.Method == null ? Names(s) : new List<string> { t.Name }).ToList();

        [Fact]
        public void Prune_KeepsOnlyTestsLinkedToPlanCases()
        {
            var assembly = new TestAssembly("Probe");
            assembly.Add(Fixture(
                Method(nameof(PlanSample.InPlan)),
                Method(nameof(PlanSample.OneOfSeveralIdsInPlan)),
                Method(nameof(PlanSample.NotInPlan)),
                Method(nameof(PlanSample.WithoutId))));

            QasePlanFilterAttribute.Prune(assembly, Plan, Enumerable.Empty<string>());

            Names(assembly).Should().BeEquivalentTo(nameof(PlanSample.InPlan), nameof(PlanSample.OneOfSeveralIdsInPlan));
        }

        [Fact]
        public void Prune_KeepsEveryCaseOfASelectedParameterizedMethod()
        {
            var method = new MethodWrapper(typeof(PlanSample), nameof(PlanSample.Parameterized));
            var cases = new ParameterizedMethodSuite(method);
            cases.Add(new TestMethod(method) { Name = "Parameterized(1)" });
            cases.Add(new TestMethod(method) { Name = "Parameterized(2)" });
            var assembly = new TestAssembly("Probe");
            assembly.Add(Fixture(cases));

            QasePlanFilterAttribute.Prune(assembly, Plan, Enumerable.Empty<string>());

            assembly.Tests.Single().Tests.Single().Tests.Should().HaveCount(2);
        }

        [Fact]
        public void Prune_RemovesFixturesLeftWithoutTests()
        {
            var assembly = new TestAssembly("Probe");
            assembly.Add(Fixture(Method(nameof(PlanSample.NotInPlan))));

            QasePlanFilterAttribute.Prune(assembly, Plan, Enumerable.Empty<string>());

            assembly.Tests.Should().BeEmpty();
        }

        [Fact]
        public void Prune_ReadsReqnrollQaseIdCategoriesFromTheTestAndItsFixture()
        {
            var tagged = Method(nameof(PlanSample.WithoutId));
            tagged.Properties.Add("Category", "QaseId:102");
            var inTaggedFixture = Fixture(Method(nameof(PlanSample.NotInPlan)));
            inTaggedFixture.Properties.Add("Category", "QaseId:501");
            var assembly = new TestAssembly("Probe");
            assembly.Add(Fixture(tagged));
            assembly.Add(inTaggedFixture);

            QasePlanFilterAttribute.Prune(assembly, Plan, Enumerable.Empty<string>());

            Names(assembly).Should().BeEquivalentTo(nameof(PlanSample.WithoutId), nameof(PlanSample.NotInPlan));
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

        [QaseIds(501)]
        public void Parameterized(int value) { }
    }
}
