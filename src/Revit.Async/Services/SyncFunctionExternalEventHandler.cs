using Autodesk.Revit.UI;

namespace Revit.Async.ExternalEvents
{
    internal sealed class SyncFunctionExternalEventHandler<TResult> :
        SyncGenericExternalEventHandler<Func<TResult>, TResult>
    {
        public override string GetName()
        {
            return $"SyncFunctionExternalEventHandler-{Id}";
        }

        public override object Clone()
        {
            return new SyncFunctionExternalEventHandler<TResult>();
        }

        protected override TResult Handle(UIApplication app, Func<TResult> parameter)
        {
            return parameter();
        }
    }
}
