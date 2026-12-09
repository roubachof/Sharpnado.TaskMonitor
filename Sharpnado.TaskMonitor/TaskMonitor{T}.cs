using System;
using System.Threading.Tasks;

namespace Sharpnado.Tasks
{
    /// <summary>
    /// Monitors a task that returns a result and invokes callbacks after it completes.
    /// </summary>
    public partial class TaskMonitor<TResult> : TaskMonitorBase, ITaskMonitor<TResult>
    {
        /// <summary>
        /// Gets a reusable generic monitor representing an operation that has not started.
        /// </summary>
        public static readonly ITaskMonitor<TResult> NotStartedTask = new NotStartedTask<TResult>();

        /// <summary>
        /// The "result" of the task when it has not yet completed.
        /// </summary>
        private readonly TResult _defaultResult;
        private readonly Func<Task<TResult>> _taskSource;

        /// <summary>
        /// Callback called when the task successfully completed.
        /// </summary>
        private readonly Action<ITaskMonitor, TResult> _whenSuccessfullyCompleted;

        /// <inheritdoc />
        internal TaskMonitor(
            Task<TResult> task = null,
            Func<Task<TResult>> taskSource = null,
            TResult defaultResult = default(TResult),
            Action<ITaskMonitor> whenCanceled = null,
            Action<ITaskMonitor> whenFaulted = null,
            Action<ITaskMonitor> whenCompleted = null,
            Action<ITaskMonitor, TResult> whenSuccessfullyCompleted = null,
            string name = null,
            bool inNewTask = false,
            bool isHot = false,
            bool? considerCanceledAsFaulted = null,
            Action<ITaskMonitor, string, Exception> errorHandler = null)
            : base(task, taskSource, whenCanceled, whenFaulted, whenCompleted, name, inNewTask, isHot, considerCanceledAsFaulted, errorHandler)
        {
            _defaultResult = defaultResult;
            _whenSuccessfullyCompleted = whenSuccessfullyCompleted;
            _taskSource = taskSource;
            Task = task;

            if (isHot)
            {
                TaskCompleted = MonitorTaskAsync();
            }
        }

        /// <summary>
        /// Gets the task being watched. This property never changes and is never <c>null</c>.
        /// </summary>
        public Task<TResult> TaskWithResult => (Task<TResult>)Task;

        /// <summary>
        /// Gets the result of the task. Returns the "default result" value specified in the constructor if the task has not yet completed successfully. This property raises a notification when the task completes successfully.
        /// </summary>
        public TResult Result => Task?.Status == TaskStatus.RanToCompletion ? TaskWithResult.Result : _defaultResult;

        /// <inheritdoc />
        protected override bool HasCallbacks => base.HasCallbacks || _whenSuccessfullyCompleted != null;

        /// <summary>
        /// Creates a new task monitor watching the specified task.
        /// </summary>
        public static TaskMonitor<TResult> Create(
            Task<TResult> task,
            Action<ITaskMonitor> whenCompleted = null,
            Action<ITaskMonitor> whenFaulted = null,
            Action<ITaskMonitor, TResult> whenSuccessfullyCompleted = null,
            string name = null,
            bool isHot = true,
            bool inNewTask = false,
            TResult defaultResult = default(TResult))
        {
            return new(
                task,
                whenCompleted: whenCompleted,
                whenFaulted: whenFaulted,
                whenSuccessfullyCompleted: whenSuccessfullyCompleted,
                defaultResult: defaultResult,
                name: name,
                isHot: isHot,
                inNewTask: inNewTask);
        }

        /// <summary>
        /// Creates a new task monitor watching the specified task.
        /// </summary>
        public static TaskMonitor<TResult> Create(
            Func<Task<TResult>> taskSource,
            Action<ITaskMonitor> whenCompleted = null,
            Action<ITaskMonitor> whenFaulted = null,
            Action<ITaskMonitor, TResult> whenSuccessfullyCompleted = null,
            string name = null,
            bool isHot = true,
            bool inNewTask = false,
            TResult defaultResult = default(TResult))
        {
            return new(
                taskSource: taskSource,
                whenCompleted: whenCompleted,
                whenFaulted: whenFaulted,
                whenSuccessfullyCompleted: whenSuccessfullyCompleted,
                defaultResult: defaultResult,
                name: name,
                isHot: isHot,
                inNewTask: inNewTask);
        }

        /// <inheritdoc />
        protected override void OnSuccessfullyCompleted()
        {
            try
            {
                _whenSuccessfullyCompleted?.Invoke(this, Result);
            }
            catch (Exception exception)
            {
                InvokeErrorHandler("Error while calling the WhenSuccessfullyCompleted callback", exception);
            }
        }

        private protected override Task RunTaskSourceInNewTask()
        {
            return Task.Run(_taskSource);
        }

        private protected override Task CreateCanceledTask(OperationCanceledException exception)
        {
            var source = new TaskCompletionSource<TResult>();
            source.TrySetCanceled(exception.CancellationToken);
            return source.Task;
        }

        private protected override Task CreateFaultedTask(Exception exception)
        {
            return Task.FromException<TResult>(exception);
        }
    }

    /// <summary>
    /// Represents a reusable generic monitor in the not-started state.
    /// </summary>
    public class NotStartedTask<TResult> : ITaskMonitor<TResult>
    {
        /// <inheritdoc />
        public TResult Result => default(TResult);

        /// <inheritdoc />
        public Task Task { get; }

        /// <inheritdoc />
        public Task TaskCompleted => Task.CompletedTask;

        /// <inheritdoc />
        public TaskStatus Status => TaskStatus.Created;

        /// <inheritdoc />
        public bool IsNotStarted => true;

        /// <inheritdoc />
        public bool IsCompleted { get; }

        /// <inheritdoc />
        public bool IsNotCompleted => true;

        /// <inheritdoc />
        public bool IsSuccessfullyCompleted { get; }

        /// <inheritdoc />
        public bool IsCanceled { get; }

        /// <inheritdoc />
        public bool IsFaulted { get; }

        /// <inheritdoc />
        public string Name { get; }

        /// <inheritdoc />
        public bool HasName { get; }

        /// <inheritdoc />
        public AggregateException Exception { get; }

        /// <inheritdoc />
        public Exception InnerException { get; }

        /// <inheritdoc />
        public string ErrorMessage { get; }

        /// <inheritdoc />
        public void Start()
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public void CancelCallbacks()
        {
            throw new NotSupportedException();
        }
    }
}