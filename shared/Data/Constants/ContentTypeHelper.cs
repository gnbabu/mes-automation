using System;
using System.Collections.Generic;
using System.Net.Mime;
using System.Text;

namespace Shared.Data.Constants
{
    public static class ContentTypeHelper
    {
        public static string Guess(string? filenameOrExt)
        {
            if (string.IsNullOrWhiteSpace(filenameOrExt))
                return MediaTypeNames.Application.Octet;

            var ext = Path.GetExtension(filenameOrExt);
            switch (ext.ToLowerInvariant())
            {
                case ".json": return "application/json";
                case ".xml": return "application/xml";
                case ".txt": return "text/plain";
                case ".csv": return "text/csv";
                case ".pdf": return "application/pdf";
                case ".zip": return "application/zip";
                default: return MediaTypeNames.Application.Octet;
            }
        }
    }

}
