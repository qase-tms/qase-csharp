using System;
using FluentAssertions;
using Qase.Csharp.Commons.Utils;
using Xunit;

namespace Qase.Csharp.Commons.Tests
{
    public class ExceptionFormatterTests
    {
        [Fact]
        public void FormatStackTrace_ShouldReturnNull_ForNullException()
        {
            ExceptionFormatter.FormatStackTrace(null).Should().BeNull();
        }

        [Fact]
        public void FormatStackTrace_ShouldReturnOwnStackTrace_WhenNoInnerException()
        {
            var exception = Capture(() => throw new InvalidOperationException("outer"));

            ExceptionFormatter.FormatStackTrace(exception).Should().Be(exception.StackTrace);
        }

        [Fact]
        public void FormatStackTrace_ShouldIncludeInnerExceptionChain()
        {
            var exception = Capture(() => ThrowWrapped());

            var result = ExceptionFormatter.FormatStackTrace(exception);

            result.Should().StartWith(exception.StackTrace);
            result.Should().Contain("----- Inner exception: System.ArgumentException: middle -----");
            result.Should().Contain("----- Inner exception: System.FormatException: root cause -----");
            result.Should().Contain(nameof(ThrowRootCause));
        }

        [Fact]
        public void FormatStackTrace_ShouldIncludeEveryAggregateInnerException()
        {
            var aggregate = new AggregateException(
                new InvalidOperationException("first"),
                new TimeoutException("second"));

            var result = ExceptionFormatter.FormatStackTrace(aggregate);

            result.Should().Contain("System.InvalidOperationException: first");
            result.Should().Contain("System.TimeoutException: second");
        }

        private static void ThrowWrapped()
        {
            try
            {
                try
                {
                    ThrowRootCause();
                }
                catch (Exception e)
                {
                    throw new ArgumentException("middle", e);
                }
            }
            catch (Exception e)
            {
                throw new InvalidOperationException("outer", e);
            }
        }

        [Fact]
        public void GetExceptionTypes_ReturnsChainOutermostFirst()
        {
            var exception = new InvalidOperationException("outer", new FormatException("inner"));

            ExceptionFormatter.GetExceptionTypes(exception).Should()
                .Equal("System.InvalidOperationException", "System.FormatException");
        }

        [Fact]
        public void GetExceptionTypes_SkipsReflectionAndSingleTaskWrappers()
        {
            var exception = new System.Reflection.TargetInvocationException(
                new AggregateException(new ArgumentException("thrown by the test")));

            ExceptionFormatter.GetExceptionTypes(exception).Should().Equal("System.ArgumentException");
        }

        [Fact]
        public void GetExceptionTypes_KeepsAggregateOfSeveralExceptions()
        {
            var exception = new AggregateException(new ArgumentException("a"), new FormatException("b"));

            ExceptionFormatter.GetExceptionTypes(exception)![0].Should().Be("System.AggregateException");
        }

        [Fact]
        public void GetExceptionTypes_Null_ReturnsNull()
        {
            ExceptionFormatter.GetExceptionTypes(null).Should().BeNull();
        }

        private static void ThrowRootCause() => throw new FormatException("root cause");

        private static Exception Capture(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                return e;
            }

            throw new InvalidOperationException("Expected an exception");
        }
    }
}
