#nullable enable

using System.Reflection;
using Qase.Csharp.Commons.Utils;
using Xunit.v3;

namespace Qase.XUnit.V3.Reporter
{
    /// <summary>
    /// The default xUnit v3 framework, except that with <c>testops.plan.id</c> set it skips tests that are not
    /// linked to a case of the plan. The package registers it through build/Qase.XUnit.V3.Reporter.props;
    /// a project with its own test framework can derive from this class instead.
    /// </summary>
    public class QaseTestFramework : XunitTestFramework
    {
        /// <inheritdoc />
        public QaseTestFramework()
        {
        }

        /// <inheritdoc />
        public QaseTestFramework(string? configFileName) : base(configFileName)
        {
        }

        /// <inheritdoc />
        protected override ITestFrameworkDiscoverer CreateDiscoverer(Assembly assembly) =>
            new PlanFilter.Discoverer(base.CreateDiscoverer(assembly), TestPlanSelection.GetCaseIds);

        /// <inheritdoc />
        protected override ITestFrameworkExecutor CreateExecutor(Assembly assembly) =>
            new PlanFilter.Executor(base.CreateExecutor(assembly), TestPlanSelection.GetCaseIds);
    }
}
