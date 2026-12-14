
using Autodesk.Revit.UI;
using Revit.Async.Entities;
using Revit.Async.Interfaces;


namespace Revit.Async.ExternalEvents
{
    /// <inheritdoc />
    public abstract class GenericExternalEventHandler<TParameter, TResult> :
        IGenericExternalEventHandler<TParameter, TResult>
    {

        /// <summary>
        /// Initializes a new handler with a unique identifier.
        /// </summary>
        protected GenericExternalEventHandler()
        {
            Id = Guid.NewGuid();
        }



        /// <summary>
        /// Gets the unique identifier of this handler instance.
        /// </summary>
        public  Guid                                 Id            { get; }
        private TParameter?                           Parameter     { get; set; }
        private IExternalEventResultHandler<TResult>? ResultHandler { get; set; }



        /// <inheritdoc />
        public void Execute(UIApplication app)
        {
            var resultHandler = ResultHandler ??
                throw new InvalidOperationException("The external-event handler was executed without a prepared request.");
            var parameter = Parameter;
            Parameter = default;
            ResultHandler = null;
            Execute(app, parameter!, resultHandler);
        }

        /// <inheritdoc />
        public abstract string GetName();

        /// <inheritdoc />
        public Task<TResult> Prepare(TParameter parameter)
        {
            Parameter = parameter;
            var completionSource = new ResultTaskCompletionSource<TResult>();
            ResultHandler = completionSource;
            return completionSource.Task;
        }



        /// <summary>
        ///     Override this method to execute some business code
        /// </summary>
        /// <param name="app">The revit top-level object, <see cref="UIApplication" /></param>
        /// <param name="parameter">The parameter passed in</param>
        /// <param name="resultHandler">The result handler</param>
        protected abstract void Execute(UIApplication                        app,
                                        TParameter                           parameter,
                                        IExternalEventResultHandler<TResult> resultHandler);


        /// <inheritdoc />
        public abstract object Clone();
    }
}
