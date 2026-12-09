#nullable enable

using System;
using System.Linq;
using System.Reflection;
using Microsoft.Testing.Platform.Builder;
using Qase.Csharp.Commons.Utils;

namespace Qase.Reqnroll.Reporter.MSTest
{
    /// <summary>
    /// Registers the test plan filter in Reqnroll projects that run on MSTest over Microsoft.Testing.Platform.
    /// </summary>
    public static class TestingPlatformBuilderHook
    {
        /// <summary>
        /// Called by the platform's generated extension registration.
        /// </summary>
        public static void AddExtensions(ITestApplicationBuilder testApplicationBuilder, string[] arguments)
        {
            try
            {
                // The filter selects MSTest methods; any other framework on the platform keeps all its tests.
                var usesMSTest = Assembly.GetEntryAssembly()?.GetReferencedAssemblies().Any(a => a.Name == "MSTest.TestFramework") == true;
                if (!usesMSTest)
                    return;

                if (!QasePlanFilterProvider.TryRegister(testApplicationBuilder) && TestPlanSelection.GetCaseIds() != null)
                    Console.Error.WriteLine("[Qase] Running only the scenarios of a test plan needs MSTest 4.4 or later; running all scenarios.");
            }
            catch (Exception ex)
            {
                // Test plan selection is optional; it must never stop the tests from running.
                Console.Error.WriteLine($"[Qase] Test plan filter skipped: {ex.Message}");
            }
        }
    }
}
