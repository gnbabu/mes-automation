using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class SubmitOnBaseDocument
    {
        public required string RequestID { get; init; }
        public required string FileTypeID { get; init; } // "16" in your code

        // Keywords / metadata
        public required string Tax_ID { get; init; }
        public required string Request_Type { get; init; }
        public required string Provider_ID { get; init; }
        public required string NPI { get; init; }
        public required string Taxonomy { get; init; }
        public required string Zip5 { get; init; }
        public required string Extended_Zip { get; init; }
        public required string PDMS_Reg_ID { get; init; }
        public required string Document_Type { get; init; }
        public required string Application_Type { get; init; }

        public required byte[] Image_Blob { get; init; }
    }

}
