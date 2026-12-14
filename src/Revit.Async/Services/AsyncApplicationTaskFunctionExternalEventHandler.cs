using Autodesk.Revit.UI;

namespace Revit.Async.ExternalEvents
{
    internal sealed class AsyncApplicationTaskFunctionExternalEventHandler :
        AsyncActionGenericExternalEventHandler<Func<UIApplication, Task>>
    {
        public override string GetName()
        {
            return $"AsyncApplicationTaskFunctionExternalEventHandler-{Id}";
        }

        public override object Clone()
        {
            return new AsyncApplicationTaskFunctionExternalEventHandler();
        }

        protected override Task Handle(UIApplication app, Func<UIApplication, Task> parameter)
        {
            return parameter(app);
        }
    }
}
