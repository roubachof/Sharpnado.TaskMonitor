using System;
using System.Threading.Tasks;

namespace Sharpnado.Tasks
{
    public abstract partial class TaskMonitorBase
    {
        /// <summary>
        /// Defines common configuration for task-monitor builders.
        /// </summary>
        public abstract class BuilderBase
        {
            /// <summary>
            /// Gets or sets the callback invoked after completion.
            /// </summary>
            protected Action<ITaskMonitor> WhenCompleted { get; set; }

            /// <summary>
            /// Gets or sets the callback invoked after cancellation.
            /// </summary>
            protected Action<ITaskMonitor> WhenCanceled { get; set; }

            /// <summary>
            /// Gets or sets the callback invoked after a fault.
            /// </summary>
            protected Action<ITaskMonitor> WhenFaulted { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the source runs through a new task.
            /// </summary>
            protected bool InANewTask { get; set; }

            /// <summary>
            /// Gets or sets the monitor name.
            /// </summary>
            protected string Name { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the monitor starts immediately.
            /// </summary>
            protected bool IsHot { get; set; }

            /// <summary>
            /// Gets or sets the monitor-level cancellation-as-fault behavior.
            /// </summary>
            protected bool? ConsiderCanceledAsFaulted { get; set; }

            /// <summary>
            /// Gets or sets the monitor-specific error handler.
            /// </summary>
            protected Action<ITaskMonitor, string, Exception> ErrorHandler { get; set; }
        }
    }

    public partial class TaskMonitor
    {
        /// <summary>
        /// Builds a task monitor with deferred execution.
        /// </summary>
        public class Builder : TaskMonitorBase.BuilderBase
        {
            /// <summary>
            /// Initializes a builder for the specified task source.
            /// </summary>
            public Builder(Func<Task> task)
            {
                TaskFunc = task;
            }

            /// <summary>
            /// Gets the task source to monitor.
            /// </summary>
            protected Func<Task> TaskFunc { get; }

            /// <summary>
            /// Gets the callback invoked after successful completion.
            /// </summary>
            protected Action<ITaskMonitor> WhenSuccessfullyCompleted { get; private set; }

            /// <summary>
            /// Sets the callback invoked after completion.
            /// </summary>
            public Builder WithWhenCompleted(Action<ITaskMonitor> whenCompleted)
            {
                WhenCompleted = whenCompleted;
                return this;
            }

            /// <summary>
            /// Sets the callback invoked after cancellation.
            /// </summary>
            public Builder WithWhenCanceled(Action<ITaskMonitor> whenCanceled)
            {
                WhenCanceled = whenCanceled;
                return this;
            }

            /// <summary>
            /// Sets the callback invoked after a fault.
            /// </summary>
            public Builder WithWhenFaulted(Action<ITaskMonitor> whenFaulted)
            {
                WhenFaulted = whenFaulted;
                return this;
            }

            /// <summary>
            /// Overrides whether cancellation is treated as a fault for this monitor.
            /// </summary>
            public Builder WithConsiderCanceledAsFaulted(bool canceledAsFaulted)
            {
                ConsiderCanceledAsFaulted = canceledAsFaulted;
                return this;
            }

            /// <summary>
            /// Sets the monitor name.
            /// </summary>
            public Builder WithName(string name)
            {
                Name = name;
                return this;
            }

            /// <summary>
            /// Runs the complete task source through a new task.
            /// </summary>
            public Builder InNewTask()
            {
                InANewTask = true;
                return this;
            }

            /// <summary>
            /// Starts the monitor as soon as it is built.
            /// </summary>
            public Builder WithIsHot()
            {
                IsHot = true;
                return this;
            }

            /// <summary>
            /// Sets the callback invoked after successful completion.
            /// </summary>
            public Builder WithWhenSuccessfullyCompleted(Action<ITaskMonitor> whenSuccessfullyCompleted)
            {
                WhenSuccessfullyCompleted = whenSuccessfullyCompleted;
                return this;
            }

            /// <summary>
            /// Sets a monitor-specific error handler instead of the process-wide default.
            /// </summary>
            public Builder WithErrorHandler(Action<ITaskMonitor, string, Exception> errorHandler)
            {
                ErrorHandler = errorHandler;
                return this;
            }

            /// <summary>
            /// Builds the configured task monitor.
            /// </summary>
            public TaskMonitor Build()
            {
                return new(
                    null,
                    TaskFunc,
                    WhenCanceled,
                    WhenFaulted,
                    WhenCompleted,
                    WhenSuccessfullyCompleted,
                    Name,
                    InANewTask,
                    IsHot,
                    ConsiderCanceledAsFaulted,
                    ErrorHandler);
            }
        }
    }

    public partial class TaskMonitor<TResult>
    {
        /// <summary>
        /// Builds a generic task monitor with deferred execution.
        /// </summary>
        public class Builder : TaskMonitorBase.BuilderBase
        {
            /// <summary>
            /// Initializes a builder for the specified task source.
            /// </summary>
            public Builder(Func<Task<TResult>> taskFunc)
            {
                TaskFunc = taskFunc;
            }

            /// <summary>
            /// Gets the task source to monitor.
            /// </summary>
            protected Func<Task<TResult>> TaskFunc { get; }

            /// <summary>
            /// Gets the callback invoked after successful completion.
            /// </summary>
            protected Action<ITaskMonitor, TResult> WhenSuccessfullyCompleted { get; private set; }

            /// <summary>
            /// Gets the value returned before successful completion.
            /// </summary>
            protected TResult DefaultResult { get; private set; }

            /// <summary>
            /// Sets the callback invoked after completion.
            /// </summary>
            public Builder WithWhenCompleted(Action<ITaskMonitor> whenCompleted)
            {
                WhenCompleted = whenCompleted;
                return this;
            }

            /// <summary>
            /// Sets the callback invoked after cancellation.
            /// </summary>
            public Builder WithWhenCanceled(Action<ITaskMonitor> whenCanceled)
            {
                WhenCanceled = whenCanceled;
                return this;
            }

            /// <summary>
            /// Sets the callback invoked after a fault.
            /// </summary>
            public Builder WithWhenFaulted(Action<ITaskMonitor> whenFaulted)
            {
                WhenFaulted = whenFaulted;
                return this;
            }

            /// <summary>
            /// Sets the monitor name.
            /// </summary>
            public Builder WithName(string name)
            {
                Name = name;
                return this;
            }

            /// <summary>
            /// Runs the complete task source through a new task.
            /// </summary>
            public Builder InNewTask()
            {
                InANewTask = true;
                return this;
            }

            /// <summary>
            /// Starts the monitor as soon as it is built.
            /// </summary>
            public Builder WithIsHot()
            {
                IsHot = true;
                return this;
            }

            /// <summary>
            /// Overrides whether cancellation is treated as a fault for this monitor.
            /// </summary>
            public Builder WithConsiderCanceledAsFaulted(bool canceledAsFaulted)
            {
                ConsiderCanceledAsFaulted = canceledAsFaulted;
                return this;
            }

            /// <summary>
            /// Sets the callback invoked with the task result after successful completion.
            /// </summary>
            public Builder WithWhenSuccessfullyCompleted(Action<ITaskMonitor, TResult> whenSuccessfullyCompleted)
            {
                WhenSuccessfullyCompleted = whenSuccessfullyCompleted;
                return this;
            }

            /// <summary>
            /// Sets the value returned before the monitor completes successfully.
            /// </summary>
            public Builder WithDefaultResult(TResult defaultResult)
            {
                DefaultResult = defaultResult;
                return this;
            }

            /// <summary>
            /// Sets a monitor-specific error handler instead of the process-wide default.
            /// </summary>
            public Builder WithErrorHandler(Action<ITaskMonitor, string, Exception> errorHandler)
            {
                ErrorHandler = errorHandler;
                return this;
            }

            /// <summary>
            /// Builds the configured generic task monitor.
            /// </summary>
            public TaskMonitor<TResult> Build()
            {
                return new(
                    null,
                    TaskFunc,
                    DefaultResult,
                    WhenCanceled,
                    WhenFaulted,
                    WhenCompleted,
                    WhenSuccessfullyCompleted,
                    Name,
                    InANewTask,
                    IsHot,
                    ConsiderCanceledAsFaulted,
                    ErrorHandler);
            }
        }
    }
}