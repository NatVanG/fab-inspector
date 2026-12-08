namespace FabInspector.Core.Exceptions
{
    public class FabInspectorException : Exception
    {
        public FabInspectorException()
        {
        }

        public FabInspectorException(string message)
            : base(message)
        {
        }

        public FabInspectorException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
