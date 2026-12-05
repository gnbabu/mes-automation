using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Cleanup.Worker.Helpers
{
    public static class SqlDbConstants
    {
        public const string CleanupRuleGetActive =
            "aut.usp_CleanupRule_GetActive";

        public const string CleanupRuleUpdateExecution =
            "aut.usp_CleanupRule_UpdateExecution";

    }
}