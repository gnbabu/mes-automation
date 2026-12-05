using Automation.TestSuite.Worker.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.TestSuite.Worker.Interfaces
{
    public interface ITestSuiteArchiveService
    {
        Task<string> ArchiveAsync(
            TestSuiteModel testSuite,
            CancellationToken cancellationToken);
    }
}

