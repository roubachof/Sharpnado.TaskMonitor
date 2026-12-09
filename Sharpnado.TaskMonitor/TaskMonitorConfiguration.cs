using System;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace Sharpnado.Tasks
{
    /// <summary>
    /// Provides process-wide defaults for task monitoring, error reporting, and statistics.
    /// </summary>
    public static class TaskMonitorConfiguration
    {
        /// <summary>
        /// Gets or sets a value indicating whether execution statistics are collected.
        /// </summary>
        public static bool LogStatistics { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether cancellations are treated as faults by default.
        /// </summary>
        public static bool ConsiderCanceledAsFaulted { get; set; } = false;

        /// <summary>
        /// Gets or sets the default handler used to report task and callback errors.
        /// </summary>
        public static Action<ITaskMonitor, string, Exception> ErrorHandler { get; set; } = DefaultExceptionTracer;

        /// <summary>
        /// Gets or sets the handler called with execution statistics.
        /// </summary>
        public static Action<ITaskMonitor, TimeSpan> StatisticsHandler { get; set; } = DefaultStatisticsTracer;

        /// <summary>
        /// Gets a value indicating whether <see cref="ErrorHandler"/> is the built-in trace handler.
        /// </summary>
        public static bool HasDefaultErrorHandler => ErrorHandler == DefaultExceptionTracer;

        /// <summary>
        /// Gets a value indicating whether <see cref="StatisticsHandler"/> is the built-in trace handler.
        /// </summary>
        public static bool HasDefaultStatsTracer => StatisticsHandler == DefaultStatisticsTracer;

        /// <summary>
        /// Writes a task-monitor error to <see cref="Trace"/>.
        /// </summary>
        public static void DefaultExceptionTracer(ITaskMonitor taskMonitor, string message, Exception exception)
        {
            Trace.WriteLine(ExceptionTracerFormatter(taskMonitor, message, exception));
        }

        /// <summary>
        /// Formats a task-monitor error for diagnostics.
        /// </summary>
        public static string ExceptionTracerFormatter(ITaskMonitor taskMonitor, string message, Exception exception)
            => $"TaskMonitor|ERROR|{Thread.CurrentThread.ManagedThreadId:000}|{message}{Environment.NewLine}Exception:{exception}";

        /// <summary>
        /// Writes task execution statistics to <see cref="Trace"/>.
        /// </summary>
        public static void DefaultStatisticsTracer(ITaskMonitor taskMonitor, TimeSpan taskExecutionTime)
        {
            Trace.WriteLine(StatisticsTracerFormatter(taskMonitor, taskExecutionTime));
        }

        /// <summary>
        /// Formats task execution statistics for diagnostics.
        /// </summary>
        public static string StatisticsTracerFormatter(ITaskMonitor taskMonitor, TimeSpan taskExecutionTime)
        {
            var statisticsBuilder = new StringBuilder($"TaskMonitor|STATS|{Thread.CurrentThread.ManagedThreadId:000}|");
            statisticsBuilder.Append(taskMonitor);
            statisticsBuilder.Append(", Executed in ");
            statisticsBuilder.Append(taskExecutionTime.TotalMilliseconds);
            statisticsBuilder.Append(" ms");
            return statisticsBuilder.ToString();
        }
    }
}
