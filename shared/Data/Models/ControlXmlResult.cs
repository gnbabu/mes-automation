using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed record ControlXmlResult(
        string ReturnXmlPath,
        bool IsSuccess,
        IReadOnlyList<string> PdfsMoved
    );
}
