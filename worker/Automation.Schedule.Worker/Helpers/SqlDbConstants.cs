using System;
using System.Collections.Generic;
using System.Text;

namespace Automation.Schedule.Worker.Helpers
{
    public static class SqlDbConstants
    {
        public const string ExecutionScheduleGetDue =
            "aut.usp_ExecutionSchedule_GetDue";

        public const string ExecutionScheduleCreateFromSchedule =
            "aut.usp_Execution_CreateFromSchedule";

        public const string ExecutionScheduleUpdateNextRun =
            "aut.usp_ExecutionSchedule_UpdateNextRun";

    }
}

