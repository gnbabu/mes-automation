using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IRAFileMoveHelper
    {
        Task MoveAllAsync(CancellationToken cancellation);
    }
}