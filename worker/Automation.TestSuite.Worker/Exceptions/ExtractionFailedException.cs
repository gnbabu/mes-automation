namespace Automation.TestSuite.Worker.Exceptions
{
    public class ExtractionFailedException : Exception
    {
        public ExtractionFailedException(
            string message)
            : base(message)
        {
        }

        public ExtractionFailedException(
            string message,
            Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
