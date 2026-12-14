using Autodesk.Revit.UI;

namespace Revit.Async.ExternalEvents
{
    internal sealed class SyncActionExternalEventHandler :
        SyncGenericExternalEventHandler<Action, bool>
    {
        public override string GetName()
        {
            return $"SyncActionExternalEventHandler-{Id}";
        }

        public override object Clone()
        {
            return new SyncActionExternalEventHandler();
        }

        protected override bool Handle(UIApplication app, Action parameter)
        {
            parameter();
            return true;
        }
    }
}
