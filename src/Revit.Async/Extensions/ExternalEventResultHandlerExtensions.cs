using Revit.Async.Interfaces;


namespace Revit.Async.Extensions
{
    /// <summary>
    ///     Extensions for <see cref="IExternalEventResultHandler{TResult}"/>
    /// </summary>
    public static class ExternalEventResultHandlerExtensions
    {
        /// <summary>
        ///     Await a <see cref="Task{TSource}"/>
        /// </summary>
        /// <typeparam name="TSource">The type of the task result to wait</typeparam>
        /// <typeparam name="TResult">The type of the result to generate</typeparam>
        /// <param name="resultHandler">The instance of handler to handle the result</param>
        /// <param name="source">The task to wait</param>
        /// <param name="onComplete">Callback to invoke when the task is completed</param>
        /// <returns>The handler itself</returns>
        public static IExternalEventResultHandler<TResult> Await<TSource, TResult>(
            this IExternalEventResultHandler<TResult>             resultHandler,
            Task<TSource>                                         source,
            Action<TSource, IExternalEventResultHandler<TResult>> onComplete)
        {
            Guard.ThrowIfNull(resultHandler, nameof(resultHandler));
            Guard.ThrowIfNull(source, nameof(source));
            Guard.ThrowIfNull(onComplete, nameof(onComplete));

            source.ContinueWith(
                static (task, state) =>
                {
                    var awaitState = (AwaitWithResultHandlerState<TSource, TResult>)state!;
                    var resultHandler = awaitState.ResultHandler;
                    if (task.IsFaulted)
                    {
                        // A faulted task always carries the aggregate exception, so no placeholder is needed.
                        resultHandler.ThrowException(task.Exception!);
                    }
                    else if (task.IsCanceled)
                    {
                        resultHandler.Cancel();
                    }
                    else
                    {
                        awaitState.OnComplete(task.Result, resultHandler);
                    }
                },
                new AwaitWithResultHandlerState<TSource, TResult>(resultHandler, onComplete),
                TaskScheduler.Current);
            return resultHandler;
        }

        /// <summary>
        ///     Await a <see cref="Task{TSource}"/>
        /// </summary>
        /// <typeparam name="TSource">The type of the task result to wait</typeparam>
        /// <typeparam name="TResult">The type of the result to generate</typeparam>
        /// <param name="resultHandler">The instance of handler to handle the result</param>
        /// <param name="source">The task to wait</param>
        /// <param name="onComplete">Callback to invoke when the task is completed</param>
        /// <returns></returns>
        public static IExternalEventResultHandler<TResult> Await<TSource, TResult>(
            this IExternalEventResultHandler<TResult> resultHandler,
            Task<TSource>                             source,
            Action<TSource>                           onComplete)
        {
            Guard.ThrowIfNull(resultHandler, nameof(resultHandler));
            Guard.ThrowIfNull(source, nameof(source));
            Guard.ThrowIfNull(onComplete, nameof(onComplete));

            source.ContinueWith(
                static (task, state) =>
                {
                    var awaitState = (AwaitState<TSource, TResult>)state!;
                    var resultHandler = awaitState.ResultHandler;
                    if (task.IsFaulted)
                    {
                        // A faulted task always carries the aggregate exception, so no placeholder is needed.
                        resultHandler.ThrowException(task.Exception!);
                    }
                    else if (task.IsCanceled)
                    {
                        resultHandler.Cancel();
                    }
                    else
                    {
                        awaitState.OnComplete(task.Result);
                    }
                },
                new AwaitState<TSource, TResult>(resultHandler, onComplete),
                TaskScheduler.Current);
            return resultHandler;
        }

        /// <summary>
        ///     Await a <see cref="Task{TResult}"/>
        /// </summary>
        /// <typeparam name="TResult">The type of the result</typeparam>
        /// <param name="resultHandler"></param>
        /// <param name="task">The task to wait</param>
        public static Task Await<TResult>(
            this IExternalEventResultHandler<TResult> resultHandler,
            Task<TResult>                             task)
        {
            if (resultHandler is null)
            {
                return Task.FromException(new ArgumentNullException(nameof(resultHandler)));
            }

            if (task is null)
            {
                return Task.FromException(new ArgumentNullException(nameof(task)));
            }

            if (task.IsCompleted)
            {
                Complete(resultHandler, task);
                return Task.CompletedTask;
            }

            return AwaitSlow(resultHandler, task);
        }

        /// <summary>
        ///     Wait for an sync delegate to complete
        /// </summary>
        /// <typeparam name="TResult"></typeparam>
        /// <param name="resultHandler"></param>
        /// <param name="function"></param>
        public static void Wait<TResult>(this IExternalEventResultHandler<TResult> resultHandler, Func<TResult> function)
        {
            Guard.ThrowIfNull(resultHandler, nameof(resultHandler));
            Guard.ThrowIfNull(function, nameof(function));

            try
            {
                var result = function();
                resultHandler.SetResult(result);
            }
            catch (Exception e)
            {
                resultHandler.ThrowException(e);
            }
        }

        /// <summary>
        ///     Waits for a sync delegate that takes call-site state without allocating a closure.
        /// </summary>
        internal static void Wait<TResult, TState>(
            this IExternalEventResultHandler<TResult> resultHandler,
            TState                                    state,
            Func<TState, TResult>                     function)
        {
            Guard.ThrowIfNull(resultHandler, nameof(resultHandler));
            Guard.ThrowIfNull(function, nameof(function));

            try
            {
                var result = function(state);
                resultHandler.SetResult(result);
            }
            catch (Exception e)
            {
                resultHandler.ThrowException(e);
            }
        }

        /// <summary>
        ///     Completes a boolean result handler from a non-generic task, used by the internal async action handlers.
        /// </summary>
        internal static Task AwaitAction(this IExternalEventResultHandler<bool> resultHandler, Task task)
        {
            if (task.IsCompleted)
            {
                CompleteAction(resultHandler, task);
                return Task.CompletedTask;
            }

            return AwaitActionSlow(resultHandler, task);
        }

        /// <summary>
        ///     Invokes an asynchronous delegate with call-site state and forwards its completion to the result handler.
        /// </summary>
        internal static Task AwaitAction<TState>(
            this IExternalEventResultHandler<bool> resultHandler,
            TState                                    state,
            Func<TState, Task>                        function)
        {
            Guard.ThrowIfNull(resultHandler, nameof(resultHandler));
            Guard.ThrowIfNull(function, nameof(function));

            Task task;
            try
            {
                task = function(state);
            }
            catch (Exception e)
            {
                resultHandler.ThrowException(e);
                return Task.CompletedTask;
            }

            if (task is null)
            {
                resultHandler.ThrowException(
                    new InvalidOperationException("The asynchronous handler returned a null task."));
                return Task.CompletedTask;
            }

            return resultHandler.AwaitAction(task);
        }

        private static void Complete<TResult>(
            IExternalEventResultHandler<TResult> resultHandler,
            Task<TResult>                             task)
        {
            try
            {
                resultHandler.SetResult(task.GetAwaiter().GetResult());
            }
            catch (OperationCanceledException)
            {
                resultHandler.Cancel();
            }
            catch (Exception e)
            {
                resultHandler.ThrowException(e);
            }
        }

        private static async Task AwaitSlow<TResult>(
            IExternalEventResultHandler<TResult> resultHandler,
            Task<TResult>                             task)
        {
            try
            {
                var result = await task.ConfigureAwait(false);
                resultHandler.SetResult(result);
            }
            catch (OperationCanceledException)
            {
                resultHandler.Cancel();
            }
            catch (Exception e)
            {
                resultHandler.ThrowException(e);
            }
        }

        private static void CompleteAction(IExternalEventResultHandler<bool> resultHandler, Task task)
        {
            try
            {
                task.GetAwaiter().GetResult();
                resultHandler.SetResult(true);
            }
            catch (OperationCanceledException)
            {
                resultHandler.Cancel();
            }
            catch (Exception e)
            {
                resultHandler.ThrowException(e);
            }
        }

        private static async Task AwaitActionSlow(IExternalEventResultHandler<bool> resultHandler, Task task)
        {
            try
            {
                await task.ConfigureAwait(false);
                resultHandler.SetResult(true);
            }
            catch (OperationCanceledException)
            {
                resultHandler.Cancel();
            }
            catch (Exception e)
            {
                resultHandler.ThrowException(e);
            }
        }

        private sealed class AwaitState<TSource, TResult>
        {
            public AwaitState(
                IExternalEventResultHandler<TResult> resultHandler,
                Action<TSource>                      onComplete)
            {
                ResultHandler = resultHandler;
                OnComplete = onComplete;
            }

            public IExternalEventResultHandler<TResult> ResultHandler { get; }

            public Action<TSource> OnComplete { get; }
        }

        private sealed class AwaitWithResultHandlerState<TSource, TResult>
        {
            public AwaitWithResultHandlerState(
                IExternalEventResultHandler<TResult>             resultHandler,
                Action<TSource, IExternalEventResultHandler<TResult>> onComplete)
            {
                ResultHandler = resultHandler;
                OnComplete = onComplete;
            }

            public IExternalEventResultHandler<TResult> ResultHandler { get; }

            public Action<TSource, IExternalEventResultHandler<TResult>> OnComplete { get; }
        }
    }
}
