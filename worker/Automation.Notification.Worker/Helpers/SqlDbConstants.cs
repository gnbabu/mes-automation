using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Notification.Worker.Helpers
{
    public static class SqlDbConstants
    {
        public const string NotificationQueueGetPending =
            "aut.usp_NotificationQueue_GetPending";

        public const string NotificationQueueMarkProcessed =
            "aut.usp_NotificationQueue_MarkProcessed";

        public const string NotificationQueueMarkFailed =
            "aut.usp_NotificationQueue_MarkFailed";

        public const string NotificationHistoryInsert =
            "aut.usp_NotificationHistory_Insert";

        public const string NotificationQueueMarkRetry =
            "aut.usp_NotificationQueue_MarkRetry";

    }
}