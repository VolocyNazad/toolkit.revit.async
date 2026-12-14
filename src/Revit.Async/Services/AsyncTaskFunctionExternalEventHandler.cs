using Autodesk.Revit.UI;

namespace Revit.Async.ExternalEvents
{
    internal sealed class AsyncTaskFunctionExternalEventHandler :
        AsyncActionGenericExternalEventHandler<Func<Task>>
    {
        public override string GetName()
        {
            return $"AsyncTaskFunctionExternalEventHandler-{Id}";
        }

        public override object Clone()
        {
            return new AsyncTaskFunctionExternalEventHandler();
        }

        protected override Task Handle(UIApplication app, Func<Task> parameter)
        {
            return parameter();
        }
    }
}
