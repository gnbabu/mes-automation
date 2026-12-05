using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    // Inside RaErrorFileGenerator.cs (unchanged namespace & class)
    public sealed record RAControlParsed(
        string? EdiTransactionType,
        string? DocumentType,
        string? DocumentName,
        string? ProviderId,    // <Provider_ID> (kept for back-compat; may be null)
        string? ProviderNpi,   // <Provider_NPI>
        string? TaxId,         // <TaxID>
        string? SenderId,      // <SenderID>
        string? ReceiverId,    // <ReceiverID>
        string? RaNumber,      // <RA_number> or <RA_Number>
        DateTime? RaDate,      // <RADate>
        DateTime? TimeStamp,   // <TimeStamp>
        Guid? Uuid,          // <UUID>
        IReadOnlyList<string> Icns // <Detail><ICN>... multiple allowed
    );
}
