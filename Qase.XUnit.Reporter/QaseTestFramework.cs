#nullable enable

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Qase.Csharp.Commons.Utils;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Qase.XUnit.Reporter
{
    /// <summary>
    /// The default xUnit framework, except that with <c>testops.plan.id</c> set it skips tests that are not
    /// linked to a case of the plan. The package registers it through build/Qase.XUnit.Reporter.props;
    /// a project with its own test framework can derive from this class instead.
    /// </summary>
    public class QaseTestFramework : XunitTestFramework
    {
        /// <inheritdoc />
        public QaseTestFramework(IMessageSink messageSink) : base(messageSink)
        {
        }

        /// <inheritdoc />
        protected override ITestFrameworkDiscoverer CreateDiscoverer(IAssemblyInfo assemblyInfo) =>
            new PlanFilteringDiscoverer(assemblyInfo, SourceInformationProvider, DiagnosticMessageSink);

        /// <inheritdoc />
        protected override ITestFrameworkExecutor CreateExecutor(AssemblyName assemblyName) =>
            new PlanFilteringExecutor(assemblyName, SourceInformationProvider, DiagnosticMessageSink);

        internal static bool IsSelected(ITestMethod testMethod, IReadOnlyCollection<long>? planCaseIds)
        {
            if (planCaseIds == null)
                return true;

            var method = testMethod.Method.ToRuntimeMethod();
            return method == null || TestPlanSelection.IsSelected(TestPlanSelection.GetLinkedCaseIds(method), planCaseIds);
        }

        private sealed class PlanFilteringDiscoverer : XunitTestFrameworkDiscoverer
        {
            internal PlanFilteringDiscoverer(IAssemblyInfo assemblyInfo, ISourceInformationProvider sourceProvider, IMessageSink diagnosticMessageSink)
                : base(assemblyInfo, sourceProvider, diagnosticMessageSink)
            {
            }

            protected override bool FindTestsForMethod(ITestMethod testMethod, bool includeSourceInformation,
                IMessageBus messageBus, ITestFrameworkDiscoveryOptions discoveryOptions)
            {
                // Returning true without reporting a test case skips the method and keeps discovery going.
                return !IsSelected(testMethod, TestPlanSelection.GetCaseIds())
                       || base.FindTestsForMethod(testMethod, includeSourceInformation, messageBus, discoveryOptions);
            }
        }

        private sealed class PlanFilteringExecutor : XunitTestFrameworkExecutor
        {
            internal PlanFilteringExecutor(AssemblyName assemblyName, ISourceInformationProvider sourceProvider, IMessageSink diagnosticMessageSink)
                : base(assemblyName, sourceProvider, diagnosticMessageSink)
            {
            }

            protected override void RunTestCases(IEnumerable<IXunitTestCase> testCases, IMessageSink executionMessageSink,
                ITestFrameworkExecutionOptions executionOptions)
            {
                var planCaseIds = TestPlanSelection.GetCaseIds();
                base.RunTestCases(testCases.Where(t => IsSelected(t.TestMethod, planCaseIds)), executionMessageSink, executionOptions);
            }
        }
    }
}
