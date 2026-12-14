using Revit.Async.Interfaces;

namespace Revit.Async.Entities
{
    /// <summary>
    ///     Combines the completion source and the result-handler adapter in one object, avoiding a second
    ///     allocation for every prepared external-event request.
    /// </summary>
    internal sealed class ResultTaskCompletionSource<TResult> :
        TaskCompletionSource<TResult>,
        IExternalEventResultHandler<TResult>
    {
        void IExternalEventResultHandler<TResult>.Cancel()
        {
            TrySetCanceled();
        }

        void IExternalEventResultHandler<TResult>.SetResult(TResult result)
        {
            TrySetResult(result);
        }

        void IExternalEventResultHandler<TResult>.ThrowException(Exception exception)
        {
            TrySetException(exception);
        }
    }
}
