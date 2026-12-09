using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Sharpnado.Tasks.Tests
{
    public class TaskMonitorTest : IDisposable
    {
        public TaskMonitorTest()
        {
            ResetConfiguration();
        }

        public void Dispose()
        {
            ResetConfiguration();
        }

        [Fact]
        public async Task SimplestTest()
        {
            var monitor = TaskMonitor.Create(DelayAsync);

            await monitor.TaskCompleted;

            Assert.False(monitor.IsNotCompleted);
            Assert.True(monitor.IsSuccessfullyCompleted);
        }

        [Fact]
        public async Task NominalTest()
        {
            bool isCompleted = false;
            bool isSuccessfullyCompleted = false;
            bool isFaulted = false;
            string monitorName = "NominalTestTask";

            var monitor = TaskMonitor.Create(
                DelayAsync, 
                t => isCompleted = true, 
                t => isFaulted = true,
                t => isSuccessfullyCompleted = true, 
                name: monitorName);

            await monitor.TaskCompleted;

            Assert.True(isSuccessfullyCompleted && monitor.IsSuccessfullyCompleted);
            Assert.False(isFaulted || monitor.IsFaulted);
            Assert.False(monitor.IsCanceled);
            Assert.True(isCompleted && monitor.IsCompleted);
            Assert.Equal(monitorName, monitor.Name);
        }

        [Fact]
        public async Task NominalListTest()
        {
            bool isCompleted = false;
            bool isSuccessfullyCompleted = false;
            bool isFaulted = false;
            string monitorName = "NominalListTestTask";

            var monitor = TaskMonitor<List<string>>.Create(
                DelayListAsync, 
                t => isCompleted = true, 
                t => isFaulted = true,
                (t, r) =>
                {
                    isSuccessfullyCompleted = true;
                    Assert.Equal(3, r.Count);
                }, 
                name: monitorName);

            await monitor.TaskCompleted;

            Assert.True(isSuccessfullyCompleted && monitor.IsSuccessfullyCompleted);
            Assert.False(isFaulted || monitor.IsFaulted);
            Assert.False(monitor.IsCanceled);
            Assert.True(isCompleted && monitor.IsCompleted);
            Assert.Equal(monitorName, monitor.Name);
            Assert.Equal(3, monitor.Result.Count);
        }

        [Fact]
        public async Task NominalFaultTest()
        {
            bool isCompleted = false;
            bool isSuccessfullyCompleted = false;
            bool isFaulted = false;
            string monitorName = "NominalFaultTestTask";

            var monitor = TaskMonitor.Create(
                DelayFaultAsync, 
                t => isCompleted = true, 
                t => isFaulted = true,
                t => isSuccessfullyCompleted = true, 
                name: monitorName);

            await monitor.TaskCompleted;

            Assert.True(isCompleted && monitor.IsCompleted);
            Assert.True(isFaulted && monitor.IsFaulted);
            Assert.False(isSuccessfullyCompleted || monitor.IsSuccessfullyCompleted);
            Assert.False(monitor.IsCanceled);
            Assert.Equal(monitorName, monitor.Name);
        }

        [Fact]
        public async Task NominalFaultFirstTest()
        {
            bool isCompleted = false;
            bool isSuccessfullyCompleted = false;
            bool isFaulted = false;
            string monitorName = "NominalFaultTestTask";

            var monitor = TaskMonitor.Create(
                DelayFaultFirstAsync, 
                t => isCompleted = true, 
                t => isFaulted = true,
                t => isSuccessfullyCompleted = true, 
                name: monitorName);

            await monitor.TaskCompleted;

            Assert.True(isCompleted && monitor.IsCompleted);
            Assert.True(isFaulted && monitor.IsFaulted);
            Assert.False(isSuccessfullyCompleted || monitor.IsSuccessfullyCompleted);
            Assert.False(monitor.IsCanceled);
            Assert.Equal(monitorName, monitor.Name);
        }

        [Fact]
        public async Task InNewTaskTest()
        {
            int threadId = Thread.CurrentThread.ManagedThreadId;
            var monitor = TaskMonitor<int>.Create(
                DelayThreadIdAsync,
                inNewTask: true);

            await monitor.TaskCompleted;

            Assert.NotEqual(threadId, monitor.Result);
        }

        [Fact]
        public async Task UseMonitorAsDecoratedFaultTest()
        {
            TaskMonitorConfiguration.LogStatistics = true;
            TaskMonitorConfiguration.StatisticsHandler = TaskMonitorConfiguration.DefaultStatisticsTracer;

            var monitor = TaskMonitor.Create(DelayFaultAsync, name: "UseMonitorAsDecoratedFaultTest");

            await Assert.ThrowsAsync<Exception>(() => monitor.Task);
        }

        [Fact]
        public async Task DisplayStatisticsTest()
        {
            TaskMonitorConfiguration.LogStatistics = true;
            await NominalTest();
            TaskMonitorConfiguration.LogStatistics = false;
        }

        [Fact]
        public async Task CustomStatisticsHandlerTest()
        {
            bool statsHandlerCalled = false;
            TaskMonitorConfiguration.LogStatistics = true;
            TaskMonitorConfiguration.StatisticsHandler = (t, time) =>
            {
                statsHandlerCalled = true;
                Assert.True(time.TotalMilliseconds > 0);
            };

            await NominalTest();

            Assert.True(statsHandlerCalled);
            TaskMonitorConfiguration.LogStatistics = false;
        }

        [Fact]
        public async Task CustomErrorHandlerTest()
        {
            bool errorHandlerCalled = false;
            TaskMonitorConfiguration.LogStatistics = true;
            TaskMonitorConfiguration.ErrorHandler = (t, m, e) =>
            {
                errorHandlerCalled = true;
            };

            await NominalFaultTest();

            Assert.True(errorHandlerCalled);
            TaskMonitorConfiguration.LogStatistics = false;
        }

        [Fact]
        public async Task CancelTaskTest()
        {
            var cts = new CancellationTokenSource();
            bool isFaulted = false;
            bool isCanceled = false;
            bool isSuccess = false;

            var monitor = new TaskMonitor.Builder(() => DelayCanceledAsync(cts.Token))
                .WithWhenCanceled(t => isCanceled = true)
                .WithWhenFaulted(t => isFaulted = true)
                .WithWhenSuccessfullyCompleted(t => isSuccess = true)
                .Build();

            cts.Cancel();
            monitor.Start();

            await monitor.TaskCompleted;

            Assert.True(isCanceled);
            Assert.False(isFaulted);
            Assert.False(isSuccess);
        }

        [Fact]
        public async Task ConsiderCanceledAsFaultedTest()
        {
            var cts = new CancellationTokenSource();
            bool isFaulted = false;
            bool isCanceled = false;
            bool isSuccess = false;

            var monitor = new TaskMonitor.Builder(() => DelayCanceledAsync(cts.Token))
                .WithWhenCanceled(t => isCanceled = true)
                .WithWhenFaulted(t => isFaulted = true)
                .WithWhenSuccessfullyCompleted(t => isSuccess = true)
                .WithConsiderCanceledAsFaulted(true)
                .Build();

            cts.Cancel();
            monitor.Start();

            await monitor.TaskCompleted;

            Assert.True(!isCanceled && monitor.IsCanceled);
            Assert.True(isFaulted && monitor.IsFaulted);
            Assert.False(isSuccess || monitor.IsSuccessfullyCompleted);
        }

        [Fact]
        public async Task ConsiderCanceledAsFaultedConfigurationTest()
        {
            var cts = new CancellationTokenSource();
            TaskMonitorConfiguration.ConsiderCanceledAsFaulted = true;
            bool isFaulted = false;
            bool isCanceled = false;
            bool isSuccess = false;

            var monitor = new TaskMonitor.Builder(() => DelayCanceledAsync(cts.Token))
                .WithWhenCanceled(t => isCanceled = true)
                .WithWhenFaulted(t => isFaulted = true)
                .WithWhenSuccessfullyCompleted(t => isSuccess = true)
                .Build();

            cts.Cancel();
            monitor.Start();

            await monitor.TaskCompleted;

            Assert.True(!isCanceled && monitor.IsCanceled);
            Assert.True(isFaulted && monitor.IsFaulted);
            Assert.False(isSuccess || monitor.IsSuccessfullyCompleted);

            TaskMonitorConfiguration.ConsiderCanceledAsFaulted = false;
        }

        [Fact]
        public async Task StartMonitorsColdMonitorCreatedFromTask()
        {
            bool success = false;
            var monitor = TaskMonitor.Create(
                DelayAsync(),
                whenSuccessfullyCompleted: _ => success = true,
                isHot: false);

            Assert.Null(monitor.TaskCompleted);

            monitor.Start();
            await monitor.TaskCompleted;

            Assert.True(success);
            Assert.True(monitor.IsSuccessfullyCompleted);
        }

        [Fact]
        public async Task StartIsIdempotent()
        {
            int invocations = 0;
            var monitor = new TaskMonitor.Builder(() =>
                {
                    Interlocked.Increment(ref invocations);
                    return DelayAsync();
                })
                .Build();

            monitor.Start();
            var firstCompletion = monitor.TaskCompleted;
            monitor.Start();

            Assert.Same(firstCompletion, monitor.TaskCompleted);

            await monitor.TaskCompleted;
            Assert.Equal(1, invocations);
        }

        [Fact]
        public async Task ConcurrentStartReturnsInitializedCompletionTask()
        {
            using var sourceEntered = new ManualResetEventSlim();
            using var releaseSource = new ManualResetEventSlim();
            int invocations = 0;
            Task secondTaskCompleted = null;
            var monitor = new TaskMonitor.Builder(() =>
                {
                    Interlocked.Increment(ref invocations);
                    sourceEntered.Set();
                    releaseSource.Wait();
                    return Task.CompletedTask;
                })
                .Build();

            Task firstStart = Task.Run(monitor.Start);
            Assert.True(sourceEntered.Wait(TimeSpan.FromSeconds(1)));

            try
            {
                await Task.Run(() =>
                {
                    monitor.Start();
                    secondTaskCompleted = monitor.TaskCompleted;
                }).WaitAsync(TimeSpan.FromSeconds(1));

                Assert.NotNull(secondTaskCompleted);
            }
            finally
            {
                releaseSource.Set();
            }

            await firstStart;
            await secondTaskCompleted;
            Assert.Same(monitor.TaskCompleted, secondTaskCompleted);
            Assert.Equal(1, invocations);
        }

        [Fact]
        public async Task ResultOfNotStartedGenericMonitorIsDefaultResult()
        {
            var monitor = new TaskMonitor<int>.Builder(async () =>
                {
                    await Task.Delay(10);
                    return 1;
                })
                .WithDefaultResult(42)
                .Build();

            Assert.Equal(42, monitor.Result);

            monitor.Start();
            await monitor.TaskCompleted;

            Assert.Equal(1, monitor.Result);
        }

        [Fact]
        public async Task LocalConsiderCanceledAsFaultedFalseOverridesGlobalTrue()
        {
            using var cts = new CancellationTokenSource();
            TaskMonitorConfiguration.ConsiderCanceledAsFaulted = true;
            bool canceled = false;
            bool faulted = false;
            var monitor = new TaskMonitor.Builder(() => DelayCanceledAsync(cts.Token))
                .WithWhenCanceled(_ => canceled = true)
                .WithWhenFaulted(_ => faulted = true)
                .WithConsiderCanceledAsFaulted(false)
                .Build();

            cts.Cancel();
            monitor.Start();
            await monitor.TaskCompleted;

            Assert.True(canceled);
            Assert.False(faulted);
            Assert.True(monitor.IsCanceled);
            Assert.False(monitor.IsFaulted);
        }

        [Fact]
        public async Task ThrowingStatisticsHandlerDoesNotBreakMonitor()
        {
            bool completed = false;
            string message = null;
            TaskMonitorConfiguration.LogStatistics = true;
            TaskMonitorConfiguration.StatisticsHandler = (_, __) => throw new InvalidOperationException("stats boom");
            TaskMonitorConfiguration.ErrorHandler = (_, handlerMessage, __) => message = handlerMessage;
            var monitor = TaskMonitor.Create(DelayAsync, whenCompleted: _ => completed = true);

            await monitor.TaskCompleted;

            Assert.True(completed);
            Assert.True(monitor.IsSuccessfullyCompleted);
            Assert.Equal("Error while calling the statistics handler", message);
        }

        [Fact]
        public async Task ThrowingErrorHandlerDoesNotBreakMonitor()
        {
            bool faulted = false;
            TaskMonitorConfiguration.ErrorHandler = (_, __, ___) =>
                throw new InvalidOperationException("handler boom");
            var monitor = TaskMonitor.Create(DelayFaultAsync, whenFaulted: _ => faulted = true);

            await monitor.TaskCompleted;

            Assert.True(faulted);
            Assert.True(monitor.IsFaulted);
        }

        [Fact]
        public async Task GenericMonitorWithSynchronouslyThrowingSourceExposesTypedTask()
        {
            var monitor = TaskMonitor<int>.Create(() => throw new InvalidOperationException("sync"));

            await monitor.TaskCompleted;

            var typedTask = Assert.IsAssignableFrom<Task<int>>(monitor.Task);
            Assert.Same(typedTask, monitor.TaskWithResult);
            Assert.True(typedTask.IsFaulted);
            Assert.Equal(0, monitor.Result);
        }

        [Fact]
        public async Task OperationCanceledExceptionIsReportedAsCancellation()
        {
            using var cts = new CancellationTokenSource();
            bool canceled = false;
            bool faulted = false;
            string message = null;
            cts.Cancel();
            TaskMonitorConfiguration.ErrorHandler = (_, handlerMessage, __) => message = handlerMessage;
            var builderMonitor = new TaskMonitor.Builder(async () =>
                {
                    await Task.Yield();
                    cts.Token.ThrowIfCancellationRequested();
                })
                .WithWhenCanceled(_ => canceled = true)
                .WithWhenFaulted(_ => faulted = true)
                .Build();
            builderMonitor.Start();

            await builderMonitor.TaskCompleted;

            Assert.True(canceled);
            Assert.False(faulted);
            Assert.Equal("Task has been canceled", message);
        }

        [Fact]
        public async Task SynchronousOperationCanceledExceptionMarksMonitorCanceled()
        {
            using var cts = new CancellationTokenSource();
            bool canceled = false;
            bool faulted = false;
            cts.Cancel();
            var monitor = new TaskMonitor.Builder(() =>
                {
                    cts.Token.ThrowIfCancellationRequested();
                    return Task.CompletedTask;
                })
                .WithWhenCanceled(_ => canceled = true)
                .WithWhenFaulted(_ => faulted = true)
                .Build();

            monitor.Start();
            await monitor.TaskCompleted;

            Assert.True(canceled);
            Assert.False(faulted);
            Assert.True(monitor.IsCanceled);
            Assert.Equal(TaskStatus.Canceled, monitor.Status);
        }

        [Fact]
        public async Task InNewTaskRunsSynchronousPartOffCallerThread()
        {
            int sourceThreadId = 0;
            int callerThreadId = Thread.CurrentThread.ManagedThreadId;
            var monitor = TaskMonitor.Create(
                () =>
                {
                    sourceThreadId = Thread.CurrentThread.ManagedThreadId;
                    return Task.CompletedTask;
                },
                inNewTask: true);

            await monitor.TaskCompleted;

            Assert.NotEqual(callerThreadId, sourceThreadId);
        }

        [Fact]
        public async Task InNewTaskKeepsTypedTaskForGenericMonitor()
        {
            var monitor = TaskMonitor<int>.Create(
                async () =>
                {
                    await Task.Delay(10);
                    return 7;
                },
                inNewTask: true);

            await monitor.TaskCompleted;

            var typedTask = Assert.IsAssignableFrom<Task<int>>(monitor.Task);
            Assert.Same(typedTask, monitor.TaskWithResult);
            Assert.Equal(7, monitor.Result);
        }

        [Fact]
        public async Task NotStartedTaskCompletedIsNeverNull()
        {
            await TaskMonitor.NotStartedTask.TaskCompleted;
            await TaskMonitor<int>.NotStartedTask.TaskCompleted;

            Assert.True(TaskMonitor.NotStartedTask.IsNotStarted);
            Assert.True(TaskMonitor<int>.NotStartedTask.IsNotStarted);
        }

        [Fact]
        public async Task PerInstanceErrorHandlerOverridesGlobal()
        {
            bool globalCalled = false;
            bool instanceCalled = false;
            TaskMonitorConfiguration.ErrorHandler = (_, __, ___) => globalCalled = true;
            var monitor = new TaskMonitor.Builder(() => throw new InvalidOperationException("fault"))
                .WithErrorHandler((_, __, ___) => instanceCalled = true)
                .Build();

            monitor.Start();
            await monitor.TaskCompleted;

            Assert.True(instanceCalled);
            Assert.False(globalCalled);
        }

        private async Task DelayAsync()
        {
            await Task.Delay(200);
        }

        private async Task<int> DelayThreadIdAsync()
        {
            await Task.Delay(200);
            return Thread.CurrentThread.ManagedThreadId;
        }

        private Task DelayFaultFirstAsync() => throw new Exception("Fault");

        private async Task DelayFaultAsync()
        {
            await Task.Delay(200);
            throw new Exception("Fault");
        }

        private async Task DelayCanceledAsync(CancellationToken token)
        {
            await Task.Delay(200, token);
        }

        private async Task<List<string>> DelayListAsync()
        {
            await Task.Delay(200);
            return new List<string> {"1", "2", "3"};
        }

        private static void ResetConfiguration()
        {
            TaskMonitorConfiguration.LogStatistics = false;
            TaskMonitorConfiguration.ConsiderCanceledAsFaulted = false;
            TaskMonitorConfiguration.ErrorHandler = TaskMonitorConfiguration.DefaultExceptionTracer;
            TaskMonitorConfiguration.StatisticsHandler = TaskMonitorConfiguration.DefaultStatisticsTracer;
        }
    }
}
