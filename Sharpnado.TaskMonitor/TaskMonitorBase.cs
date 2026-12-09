using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace Sharpnado.Tasks
{
    /// <summary>
    /// Watches a task and calls callbacks when the task completes.
    /// </summary>
    public abstract partial class TaskMonitorBase : ITaskMonitor
    {
        /// <summary>
        /// Instance logger.
        /// </summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.MaintainabilityRules",
            "SA1401:Fields should be private",
            Justification = "Public API kept for compatibility.")]
        protected readonly Action<ITaskMonitor, string, Exception> ErrorHandler;

        /// <summary>
        /// If true we monitor the task in the constructor to start it.
        /// </summary>
        private readonly bool _isHot;

        /// <summary>
        /// If true wrap the task in a new Task.
        /// </summary>
        private readonly bool _inNewTask;

        private readonly bool? _considerCanceledAsFaulted;

        /// <summary>
        /// Callback called when the task has been canceled.
        /// </summary>
        private readonly Action<ITaskMonitor> _whenCanceled;

        /// <summary>
        /// Callback called when the task is faulted.
        /// </summary>
        private readonly Action<ITaskMonitor> _whenFaulted;

        /// <summary>
        /// Callback called when the task completed (successfully or not).
        /// </summary>
        private readonly Action<ITaskMonitor> _whenCompleted;

        private readonly object _startSync = new();

        private bool _areCallbacksCancelled;
        private bool _isStarted;

        /// <summary>
        /// Initializes a task notifier watching the specified task.
        /// </summary>
        protected TaskMonitorBase(
            Task task = null,
            Func<Task> taskSource = null,
            Action<ITaskMonitor> whenCanceled = null,
            Action<ITaskMonitor> whenFaulted = null,
            Action<ITaskMonitor> whenCompleted = null,
            string name = null,
            bool inNewTask = false,
            bool isHot = false,
            bool? considerCanceledAsFaulted = null,
            Action<ITaskMonitor, string, Exception> errorHandler = null)
        {
            if (task == null && taskSource == null)
            {
                throw new ArgumentException("You have to set either the task or the taskSource parameter");
            }

            if (task != null && taskSource != null)
            {
                throw new ArgumentException("You cannot set both the task and taskSource parameters at the same time");
            }

            Task = task;
            TaskSource = taskSource;
            _whenCanceled = whenCanceled;
            _whenFaulted = whenFaulted;
            _whenCompleted = whenCompleted;
            _inNewTask = inNewTask;
            _isHot = isHot;
            _considerCanceledAsFaulted = considerCanceledAsFaulted;
            Name = name;
            ErrorHandler = errorHandler ?? TaskMonitorConfiguration.ErrorHandler;
        }

        /// <inheritdoc />
        public Task Task { get; protected set; }

        /// <inheritdoc />
        public Task TaskCompleted { get; protected set; }

        /// <inheritdoc />
        public TaskStatus Status => Task?.Status ?? TaskStatus.Created;

        /// <inheritdoc />
        public bool IsCompleted => Task?.IsCompleted ?? false;

        /// <inheritdoc />
        public bool IsNotStarted => Status == TaskStatus.Created;

        /// <inheritdoc />
        public bool IsNotCompleted => !IsCompleted;

        /// <inheritdoc />
        public bool IsSuccessfullyCompleted => Status == TaskStatus.RanToCompletion;

        /// <inheritdoc />
        public bool IsCanceled => Task?.IsCanceled ?? false;

        /// <inheritdoc />
        public bool IsFaulted => (Task?.IsFaulted ?? false) || (ConsiderCanceledAsFaulted && IsCanceled);

        /// <inheritdoc />
        public string Name { get; }

        /// <summary>
        /// Gets a value indicating whether cancellation is treated as a fault. A monitor-level value takes precedence over the global configuration.
        /// </summary>
        public bool ConsiderCanceledAsFaulted =>
            _considerCanceledAsFaulted ?? TaskMonitorConfiguration.ConsiderCanceledAsFaulted;

        /// <inheritdoc />
        public bool HasName => Name != null;

        /// <inheritdoc />
        public AggregateException Exception => Task?.Exception;

        /// <inheritdoc />
        public Exception InnerException => Exception?.InnerException;

        /// <inheritdoc />
        public string ErrorMessage => InnerException?.Message;

        /// <summary>
        /// Gets a value indicating whether callbacks are configured.
        /// </summary>
        protected virtual bool HasCallbacks => _whenCanceled != null || _whenCompleted != null || _whenFaulted != null;

        /// <summary>
        /// Gets the task factory used by a cold monitor.
        /// </summary>
        protected Func<Task> TaskSource { get; }

        /// <inheritdoc />
        public void Start()
        {
            if (_isHot)
            {
                return;
            }

            Task<Task> runner;
            lock (_startSync)
            {
                if (_isStarted)
                {
                    return;
                }

                _isStarted = true;
                runner = new Task<Task>(MonitorTaskAsync);
                TaskCompleted = runner.Unwrap();
            }

            runner.RunSynchronously();
        }

        /// <inheritdoc />
        public void CancelCallbacks()
        {
            _areCallbacksCancelled = true;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            var builder = new StringBuilder();
            if (HasName)
            {
                builder.Append(Name);
                builder.Append(" => ");
            }

            builder.Append("Status: ");
            if (IsNotStarted)
            {
                builder.Append(nameof(IsNotStarted));
            }
            else if (IsNotCompleted)
            {
                builder.Append(nameof(IsNotCompleted));
            }
            else if (IsSuccessfullyCompleted)
            {
                builder.Append(nameof(IsSuccessfullyCompleted));
            }
            else if (IsCanceled)
            {
                builder.Append(nameof(IsCanceled));
            }
            else
            {
                builder.Append(nameof(IsFaulted));
            }

            return builder.ToString();
        }

        /// <summary>
        /// Runs and observes the configured task source.
        /// </summary>
        protected async Task MonitorTaskAsync()
        {
            Stopwatch stopWatch = null;
            if (TaskMonitorConfiguration.LogStatistics)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }

            try
            {
                if (TaskSource != null)
                {
                    Task = _inNewTask ? RunTaskSourceInNewTask() : TaskSource();
                    await Task;
                }
                else if (_inNewTask)
                {
                    await Task.Run(async () => await Task);
                }
                else
                {
                    await Task;
                }
            }
            catch (OperationCanceledException canceledException)
            {
                Task ??= CreateCanceledTask(canceledException);

                InvokeErrorHandler("Task has been canceled", canceledException);
            }
            catch (Exception exception)
            {
                Task ??= CreateFaultedTask(exception);

                InvokeErrorHandler("Error in wrapped task", exception);
            }
            finally
            {
                if (stopWatch != null)
                {
                    stopWatch.Stop();
                    try
                    {
                        TaskMonitorConfiguration.StatisticsHandler?.Invoke(this, stopWatch.Elapsed);
                    }
                    catch (Exception exception)
                    {
                        InvokeErrorHandler("Error while calling the statistics handler", exception);
                    }
                }

                OnTaskCompleted();
            }
        }

        /// <summary>
        /// Invokes the successful-completion callback.
        /// </summary>
        protected abstract void OnSuccessfullyCompleted();

        private protected virtual Task RunTaskSourceInNewTask()
        {
            return Task.Run(TaskSource);
        }

        private protected virtual Task CreateCanceledTask(OperationCanceledException exception)
        {
            var source = new TaskCompletionSource();
            source.TrySetCanceled(exception.CancellationToken);
            return source.Task;
        }

        private protected virtual Task CreateFaultedTask(Exception exception)
        {
            return Task.FromException(exception);
        }

        private protected void InvokeErrorHandler(string message, Exception exception)
        {
            try
            {
                ErrorHandler?.Invoke(this, message, exception);
            }
            catch (Exception handlerException)
            {
                Trace.WriteLine(
                    TaskMonitorConfiguration.ExceptionTracerFormatter(
                        this,
                        "Error while calling the error handler",
                        handlerException));
            }
        }

        private void OnTaskCompleted()
        {
            if (_areCallbacksCancelled || !HasCallbacks)
            {
                return;
            }

            try
            {
                _whenCompleted?.Invoke(this);
            }
            catch (Exception exception)
            {
                InvokeErrorHandler("Error while calling the WhenCompleted callback", exception);
            }

            if (IsCanceled && !ConsiderCanceledAsFaulted)
            {
                try
                {
                    _whenCanceled?.Invoke(this);
                }
                catch (Exception exception)
                {
                    InvokeErrorHandler("Error while calling the WhenCanceled callback", exception);
                }
            }
            else if (IsFaulted)
            {
                try
                {
                    _whenFaulted?.Invoke(this);
                }
                catch (Exception exception)
                {
                    InvokeErrorHandler("Error while calling the WhenFaulted callback", exception);
                }
            }
            else
            {
                OnSuccessfullyCompleted();
            }
        }
    }
}