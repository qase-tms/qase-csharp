#nullable enable

using System;
using System.Collections.Generic;
using System.Text;

namespace Qase.Csharp.Commons.Utils
{
    /// <summary>
    /// Formats exception stack traces for test results.
    /// </summary>
    public static class ExceptionFormatter
    {
        // Guards against pathological or cyclic exception graphs.
        private const int MaxInnerExceptions = 20;

        /// <summary>
        /// Returns the stack trace of <paramref name="exception"/> followed by the type, message and
        /// stack trace of each inner exception (all of them for an <see cref="AggregateException"/>).
        /// </summary>
        public static string? FormatStackTrace(Exception? exception)
        {
            if (exception == null)
            {
                return null;
            }

            var inner = CollectInnerExceptions(exception);
            if (inner.Count == 0)
            {
                return exception.StackTrace;
            }

            var builder = new StringBuilder();
            if (!string.IsNullOrEmpty(exception.StackTrace))
            {
                builder.Append(exception.StackTrace);
            }

            foreach (var innerException in inner)
            {
                if (builder.Length > 0)
                {
                    builder.AppendLine();
                }

                builder.Append("----- Inner exception: ")
                    .Append(innerException.GetType().FullName)
                    .Append(": ")
                    .Append(innerException.Message)
                    .Append(" -----");

                if (!string.IsNullOrEmpty(innerException.StackTrace))
                {
                    builder.AppendLine().Append(innerException.StackTrace);
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Returns the full type names of <paramref name="exception"/> and its inner exceptions, outermost first.
        /// Reflection and task wrappers around a single exception are skipped, so the first entry is the
        /// exception the test code threw.
        /// </summary>
        public static string[]? GetExceptionTypes(Exception? exception)
        {
            var current = exception;
            while (current?.InnerException != null &&
                   (current is System.Reflection.TargetInvocationException ||
                    current is AggregateException { InnerExceptions.Count: 1 }))
            {
                current = current.InnerException;
            }

            if (current == null)
            {
                return null;
            }

            var types = new List<string>();
            var visited = new HashSet<Exception>();
            while (current != null && types.Count <= MaxInnerExceptions && visited.Add(current))
            {
                types.Add(current.GetType().FullName ?? current.GetType().Name);
                current = current.InnerException;
            }

            return types.ToArray();
        }

        private static List<Exception> CollectInnerExceptions(Exception root)
        {
            var result = new List<Exception>();
            var visited = new HashSet<Exception> { root };
            var queue = new Queue<Exception>();
            EnqueueChildren(root, queue);

            while (queue.Count > 0 && result.Count < MaxInnerExceptions)
            {
                var current = queue.Dequeue();
                if (!visited.Add(current))
                {
                    continue;
                }

                result.Add(current);
                EnqueueChildren(current, queue);
            }

            return result;
        }

        private static void EnqueueChildren(Exception exception, Queue<Exception> queue)
        {
            if (exception is AggregateException aggregate)
            {
                foreach (var child in aggregate.InnerExceptions)
                {
                    queue.Enqueue(child);
                }
            }
            else if (exception.InnerException != null)
            {
                queue.Enqueue(exception.InnerException);
            }
        }
    }
}
