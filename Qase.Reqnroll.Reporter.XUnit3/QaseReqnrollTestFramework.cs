#nullable enable

using System.Reflection;
using Qase.Csharp.Commons.Utils;
using Reqnroll.xUnit3.ReqnrollPlugin;
using Xunit.v3;

namespace Qase.Reqnroll.Reporter.XUnit3
{
    /// <summary>
    /// Reqnroll's xUnit v3 framework, except that with <c>testops.plan.id</c> set it skips scenarios that are not
    /// linked to a case of the plan. The package puts it into the assembly hooks file Reqnroll generates.
    /// </summary>
    public class QaseReqnrollTestFramework : XUnit3TestFrameworkWithAssemblyFixture
    {
        /// <inheritdoc />
        protected override ITestFrameworkDiscoverer CreateDiscoverer(Assembly assembly) =>
            new PlanFilter.Discoverer(base.CreateDiscoverer(assembly), TestPlanSelection.GetCaseIds);

        /// <inheritdoc />
        protected override ITestFrameworkExecutor CreateExecutor(Assembly assembly) =>
            new PlanFilter.Executor(base.CreateExecutor(assembly), TestPlanSelection.GetCaseIds);
    }
}
