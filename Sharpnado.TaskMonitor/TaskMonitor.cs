using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Sharpnado.Tasks
{
    /// <summary>
    /// Monitors a task and invokes callbacks after it completes.
    /// </summary>
    public partial class TaskMonitor : TaskMonitorBase
    {
        /// <summary>
        /// Gets a reusable monitor representing an operation that has not started.
        /// </summary>
        public static readonly ITaskMonitor NotStartedTask = new NotStartedTask();

        /// <summary>
        /// Callback called when the task successfully completed.
        /// </summary>
        private readonly Action<ITaskMonitor> _whenSuccessfullyCompleted;

        /// <inheritdoc />
        internal TaskMonitor(
            Task task = null,
            Func<Task> taskSource = null,
            Action<ITaskMonitor> whenCanceled = null,
            Action<ITaskMonitor> whenFaulted = null,
            Action<ITaskMonitor> whenCompleted = null,
            Action<ITaskMonitor> whenSuccessfullyCompleted = null,
            string name = null,
            bool inNewTask = false,
            bool isHot = false,
            bool? considerCanceledAsFaulted = null,
            Action<ITaskMonitor, string, Exception> errorHandler = null)
            : base(task, taskSource, whenCanceled, whenFaulted, whenCompleted, name, inNewTask, isHot, considerCanceledAsFaulted, errorHandler)
        {
            _whenSuccessfullyCompleted = whenSuccessfullyCompleted;

            if (isHot)
            {
                TaskCompleted = MonitorTaskAsync();
            }
        }

        /// <inheritdoc />
        protected override bool HasCallbacks => base.HasCallbacks || _whenSuccessfullyCompleted != null;

        /// <summary>
        /// Creates a new task monitor watching the specified task.
        /// </summary>
        public static TaskMonitor Create(
            Task task,
            Action<ITaskMonitor> whenCompleted = null,
            Action<ITaskMonitor> whenFaulted = null,
            Action<ITaskMonitor> whenSuccessfullyCompleted = null,
            bool isHot = true,
            string name = null,
            bool inNewTask = false)
        {
            return new(
                task,
                whenCompleted: whenCompleted,
                whenFaulted: whenFaulted,
                whenSuccessfullyCompleted: whenSuccessfullyCompleted,
                name: name,
                isHot: isHot,
                inNewTask: inNewTask);
        }

        /// <summary>
        /// Creates a new task monitor watching the specified task.
        /// </summary>
        public static TaskMonitor Create(
            Func<Task> taskSource,
            Action<ITaskMonitor> whenCompleted = null,
            Action<ITaskMonitor> whenFaulted = null,
            Action<ITaskMonitor> whenSuccessfullyCompleted = null,
            bool isHot = true,
            string name = null,
            bool inNewTask = false)
        {
            return new(
                taskSource: taskSource,
                whenCompleted: whenCompleted,
                whenFaulted: whenFaulted,
                whenSuccessfullyCompleted: whenSuccessfullyCompleted,
                name: name,
                isHot: isHot,
                inNewTask: inNewTask);
        }

        /// <inheritdoc />
        protected override void OnSuccessfullyCompleted()
        {
            try
            {
                _whenSuccessfullyCompleted?.Invoke(this);
            }
            catch (Exception exception)
            {
                InvokeErrorHandler("Error while calling the WhenSuccessfullyCompleted callback", exception);
            }
        }
    }

    /// <summary>
    /// Represents a reusable monitor in the not-started state.
    /// </summary>
    public class NotStartedTask : ITaskMonitor
    {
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