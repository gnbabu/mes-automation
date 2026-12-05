using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Common
{
    /// <summary>
    /// Represents a non-recoverable error condition.
    /// Throwing this will intentionally terminate the host and process.
    /// </summary>
    public sealed class FatalServiceException : Exception
    {
        public FatalServiceException(string message)
            : base(message)
        {
        }

        public FatalServiceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}