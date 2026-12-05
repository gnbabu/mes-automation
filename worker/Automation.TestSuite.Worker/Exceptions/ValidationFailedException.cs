namespace Automation.TestSuite.Worker.Exceptions
{
    public class ValidationFailedException : Exception
    {
        public ValidationFailedException(
            string message)
            : base(message)
        {
        }

        public ValidationFailedException(
            string message,
            Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
