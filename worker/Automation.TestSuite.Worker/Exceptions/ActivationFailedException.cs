namespace Automation.TestSuite.Worker.Exceptions
{
    public class ActivationFailedException : Exception
    {
        public ActivationFailedException(
            string message)
            : base(message)
        {
        }

        public ActivationFailedException(
            string message,
            Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
