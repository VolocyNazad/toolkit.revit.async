using Autodesk.Revit.UI;
using Revit.Async.Extensions;
using Revit.Async.Interfaces;

namespace Revit.Async.ExternalEvents
{
    internal abstract class AsyncActionGenericExternalEventHandler<TParameter> :
        GenericExternalEventHandler<TParameter, bool>
    {
        protected sealed override void Execute(
            UIApplication                        app,
            TParameter                           parameter,
            IExternalEventResultHandler<bool>    resultHandler)
        {
            Guard.ThrowIfNull(resultHandler, nameof(resultHandler));

            _ = resultHandler.AwaitAction(
                (handler: this, app, parameter),
                static state => state.handler.Handle(state.app, state.parameter));
        }

        protected abstract Task Handle(UIApplication app, TParameter parameter);
    }
}
