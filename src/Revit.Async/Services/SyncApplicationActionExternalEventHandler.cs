using Autodesk.Revit.UI;

namespace Revit.Async.ExternalEvents
{
    internal sealed class SyncApplicationActionExternalEventHandler :
        SyncGenericExternalEventHandler<Action<UIApplication>, bool>
    {
        public override string GetName()
        {
            return $"SyncApplicationActionExternalEventHandler-{Id}";
        }

        public override object Clone()
        {
            return new SyncApplicationActionExternalEventHandler();
        }

        protected override bool Handle(UIApplication app, Action<UIApplication> parameter)
        {
            parameter(app);
            return true;
        }
    }
}
