using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed record ProviderContactInfo
    {
        public string RegId { get; init; } = string.Empty;
        public string ContactName { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string ContactQuadrant { get; init; } = string.Empty;
        public string ContactAddress1 { get; init; } = string.Empty;
        public string ContactAddress2 { get; init; } = string.Empty;
        public string ContactCity { get; init; } = string.Empty;
        public string ContactState { get; init; } = string.Empty;
        public string ContactZip { get; init; } = string.Empty;
        public string ContactExtZip { get; init; } = string.Empty;
        public string EmailAddress { get; init; } = string.Empty;

        public string Npi { get; init; } = string.Empty;
        public string MedicaidId { get; init; } = string.Empty;
        public string TaxonomyCode { get; init; } = string.Empty;
        public string Dba { get; init; } = string.Empty;

        public DateTime? ChangeEffectiveDate { get; init; }

        public string FormattedToAddress()
        {
            var displayName = string.IsNullOrWhiteSpace(ContactName)
                ? Name
                : ContactName;

            var address2 = string.IsNullOrWhiteSpace(ContactAddress2)
                ? string.Empty
                : $"<br />{ContactAddress2}";

            var extZip = string.IsNullOrWhiteSpace(ContactExtZip)
                ? string.Empty
                : $"-{ContactExtZip}";

            return $"""
                {displayName}<br />
                {ContactAddress1} {ContactQuadrant}{address2}<br />
                {ContactCity}, {ContactState} {ContactZip}{extZip}
                """;
        }
    }

}
