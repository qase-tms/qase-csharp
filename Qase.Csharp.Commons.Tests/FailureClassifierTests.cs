using FluentAssertions;
using Qase.Csharp.Commons.Models.Domain;
using Qase.Csharp.Commons.Utils;
using Xunit;

namespace Qase.Csharp.Commons.Tests
{
    public class FailureClassifierTests
    {
        [Fact]
        public void Classify_NUnitErrorLabel_ReturnsInvalid()
        {
            var status = FailureClassifier.Classify("Error", null, null, null);
            status.Should().Be(TestResultStatus.Invalid);
        }

        [Fact]
        public void Classify_ZeroAsserts_ReturnsInvalid()
        {
            var status = FailureClassifier.Classify(null, 0, null, null);
            status.Should().Be(TestResultStatus.Invalid);
        }

        [Fact]
        public void Classify_PositiveAsserts_ReturnsFailed()
        {
            var status = FailureClassifier.Classify(null, 3, null, null);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_XUnitAssertionInStackTrace_ReturnsFailed()
        {
            var stackTrace = "   at Xunit.Assert.Equal(String expected, String actual)";
            var status = FailureClassifier.Classify(null, null, null, stackTrace);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_NUnitAssertionInStackTrace_ReturnsFailed()
        {
            var stackTrace = "   at NUnit.Framework.Assert.That(Object actual, IResolveConstraint)";
            var status = FailureClassifier.Classify(null, null, null, stackTrace);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_NoHints_ReturnsFailed()
        {
            var status = FailureClassifier.Classify(null, null, null, null);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_NonAssertionStackTrace_ReturnsFailed()
        {
            var stackTrace = "   at MyApp.Service.DoWork() in Service.cs:line 42";
            var status = FailureClassifier.Classify(null, null, null, stackTrace);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_ErrorLabelWithPositiveAsserts_ReturnsInvalid()
        {
            var status = FailureClassifier.Classify("Error", 5, null, null);
            status.Should().Be(TestResultStatus.Invalid);
        }

        [Fact]
        public void Classify_XUnitAssertTrue_ReturnsFailed()
        {
            var stackTrace = "   at Xunit.Assert.True(Boolean condition)";
            var status = FailureClassifier.Classify(null, null, null, stackTrace);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_XUnitAssertThrows_ReturnsFailed()
        {
            var stackTrace = "   at Xunit.Assert.Throws[T](Func`1 testCode)";
            var status = FailureClassifier.Classify(null, null, null, stackTrace);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_NUnitConstraints_ReturnsFailed()
        {
            var stackTrace = "   at NUnit.Framework.Constraints.EqualConstraint.ApplyTo[T](T actual)";
            var status = FailureClassifier.Classify(null, null, null, stackTrace);
            status.Should().Be(TestResultStatus.Failed);
        }
    
        [Theory]
        [InlineData("   at FluentAssertions.Execution.LateBoundTestFramework.Throw(String message)")]
        [InlineData("   at Shouldly.ShouldlyCoreExtensions.AssertAwesomely[T](T actual)")]
        public void Classify_ThirdPartyAssertionUnderNUnit_ReturnsFailed(string stackTrace)
        {
            // NUnit labels foreign exceptions "Error" and counts no asserts for them.
            var status = FailureClassifier.Classify("Error", 0, null, stackTrace);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_AssertionExceptionType_ReturnsFailed()
        {
            var status = FailureClassifier.Classify(null, null, new[] { "Xunit.Sdk.EqualException" }, null);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_RuntimeErrorUnderNUnit_StaysInvalid()
        {
            var status = FailureClassifier.Classify("Error", 0, null, "   at MyApp.Service.Load() in Service.cs:line 10");
            status.Should().Be(TestResultStatus.Invalid);
        }
        [Theory]
        [InlineData("System.InvalidOperationException")]
        [InlineData("System.NullReferenceException")]
        [InlineData("MyApp.DomainException")]
        public void Classify_NonAssertionExceptionType_ReturnsInvalid(string exceptionType)
        {
            var status = FailureClassifier.Classify(null, null, new[] { exceptionType }, "   at MyApp.Service.Load()");
            status.Should().Be(TestResultStatus.Invalid);
        }

        [Theory]
        [InlineData("Moq.MockException")]
        [InlineData("NSubstitute.Exceptions.ReceivedCallsException")]
        [InlineData("NFluent.Kernel.FluentCheckException")]
        [InlineData("Shouldly.ShouldAssertException")]
        public void Classify_ThirdPartyAssertionExceptionType_ReturnsFailed(string exceptionType)
        {
            var status = FailureClassifier.Classify(null, null, new[] { exceptionType }, null);
            status.Should().Be(TestResultStatus.Failed);
        }

        [Fact]
        public void Classify_NonAssertionTypeWithRunnerFramesInStackTrace_ReturnsInvalid()
        {
            // Reqnroll under NUnit: the exception has passed through the runner before it is read.
            var stackTrace = "   at Steps.Throws() in Steps.cs:line 7\n" +
                             "   at NUnit.Framework.Internal.Commands.TestMethodCommand.RunTestMethod(TestExecutionContext context)";
            var status = FailureClassifier.Classify(null, null, new[] { "System.InvalidOperationException" }, stackTrace);
            status.Should().Be(TestResultStatus.Invalid);
        }

        [Fact]
        public void Classify_EmptyExceptionType_ReturnsFailed()
        {
            var status = FailureClassifier.Classify(null, null, new[] { "" }, null);
            status.Should().Be(TestResultStatus.Failed);
        }
}
}
