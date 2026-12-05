using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class SubmitOnBaseDocumentOnly
    {
        public required string RequestID { get; init; }
        public required string FileTypeID { get; init; } // "16" in your code
        public required byte[] Image_Blob { get; init; }
    }

}
