using Autodesk.Revit.UI;

namespace Revit.Async.ExternalEvents
{
    internal sealed class AsyncFunctionExternalEventHandler<TResult> :
        AsyncGenericExternalEventHandler<Func<Task<TResult>>, TResult>
    {
        public override string GetName()
        {
            return $"AsyncFunctionExternalEventHandler-{Id}";
        }

        public override object Clone()
        {
            return new AsyncFunctionExternalEventHandler<TResult>();
        }

        protected override Task<TResult> Handle(UIApplication app, Func<Task<TResult>> parameter)
        {
            return parameter();
        }
    }
}
