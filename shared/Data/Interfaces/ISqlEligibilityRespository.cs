using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface ISqlEligibilityRespository
    {
        Task<int> InsertEligibilityQueue(EligibilityQueueEntry eligbEntry, CancellationToken ct);
        Task UpdateEligibilityQueue(EligibilityQueueEntry eligbEntry, CancellationToken ct);
    }
}
