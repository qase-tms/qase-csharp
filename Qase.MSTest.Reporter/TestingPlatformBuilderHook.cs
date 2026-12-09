using System;
using Microsoft.Testing.Platform.Builder;
using Microsoft.Testing.Platform.Extensions;
using Qase.Csharp.Commons.Utils;

namespace Qase.MSTest.Reporter
{
    public static class TestingPlatformBuilderHook
    {
        public static void AddExtensions(ITestApplicationBuilder testApplicationBuilder, string[] arguments)
        {
            var compositeFactory = new CompositeExtensionFactory<QaseMSTestExtension>(
                () => new QaseMSTestExtension());
            testApplicationBuilder.TestHost.AddDataConsumer(compositeFactory);
            testApplicationBuilder.TestHost.AddTestSessionLifetimeHandle(compositeFactory);

            try
            {
                if (!QasePlanFilterProvider.TryRegister(testApplicationBuilder) && TestPlanSelection.GetCaseIds() != null)
                    Console.Error.WriteLine("[Qase] Running only the tests of a test plan needs MSTest 4.4 or later; running all tests.");
            }
            catch (Exception ex)
            {
                // Test plan selection is optional; it must never stop the tests from running.
                Console.Error.WriteLine($"[Qase] Test plan filter skipped: {ex.Message}");
            }
        }
    }
}
