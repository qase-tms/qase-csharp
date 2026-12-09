#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using Qase.Csharp.Commons.Attributes;
using Qase.Csharp.Commons.Utils;

#if QASE_REQNROLL
namespace Qase.Reqnroll.Reporter.NUnit
#else
namespace Qase.NUnit.Reporter
#endif
{
    /// <summary>
    /// Removes tests that are not linked to a case of <c>testops.plan.id</c> before NUnit runs them.
    /// The package adds it to the test assembly through its build props or targets.
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly)]
    public sealed class QasePlanFilterAttribute : Attribute, IApplyToTest
    {
        private const string CategoryKey = "Category";

        /// <inheritdoc />
        public void ApplyToTest(Test test)
        {
            try
            {
                // NUnit applies assembly attributes after the whole test tree is built.
                var planCaseIds = TestPlanSelection.GetCaseIds();
                if (planCaseIds == null || !(test is TestSuite assembly))
                    return;

                Prune(assembly, planCaseIds, Enumerable.Empty<string>());
                Console.WriteLine($"[Qase] Running only the {assembly.TestCaseCount} test(s) linked to a case of the test plan.");
            }
            catch (Exception ex)
            {
                // A failure here must never stop the tests from loading.
                Console.Error.WriteLine($"[Qase] Test plan filter skipped: {ex.Message}");
            }
        }

        internal static void Prune(TestSuite suite, IReadOnlyCollection<long> planCaseIds, IEnumerable<string> inheritedCategories)
        {
            var categories = inheritedCategories.Concat(GetCategories(suite)).ToList();

            foreach (var child in suite.Tests.ToList())
            {
                bool keep;
                if (child.Method != null)
                {
                    // A test method, or the suite of a parameterized method's cases.
                    keep = TestPlanSelection.IsSelected(GetCaseIds(child, categories), planCaseIds);
                }
                else if (child is TestSuite childSuite)
                {
                    Prune(childSuite, planCaseIds, categories);
                    keep = childSuite.Tests.Count > 0;
                }
                else
                {
                    keep = true;
                }

                if (!keep)
                    suite.Tests.Remove(child);
            }
        }

        private static IEnumerable<long> GetCaseIds(ITest test, IEnumerable<string> inheritedCategories)
        {
            var ids = test.Method?.MethodInfo.GetCustomAttribute<QaseIdsAttribute>()?.Ids ?? Enumerable.Empty<long>();
            // Reqnroll turns @QaseId:N scenario tags into NUnit categories.
            return ids.Concat(TestPlanSelection.ParseTagIds(inheritedCategories.Concat(GetCategories(test))));
        }

        private static IEnumerable<string> GetCategories(ITest test)
        {
            return test.Properties[CategoryKey].OfType<string>();
        }
    }
}
