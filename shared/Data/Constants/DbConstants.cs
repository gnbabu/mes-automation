using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Constants
{
    public static class DbConstants
    {
        public const string appAdminUserId = "3C14DD11-AF58-4CB7-972C-A0E51E47903F";

        public static class Schemas
        {
            public const string dbo = "dbo"; // SQL Server default
        }
        public static class ErrorStatusType
        {
            public const int Open = 1;
            public const int Pending = 2;
            public const int Closed = 3;
            public const int DataUpdate = 4;
        }

        public static class SsisJobStatuses
        {
            public const int Failed = 0;
            public const int Succeeded = 1;
            public const int Retry = 2;
            public const int Canceled = 3;
            public const int Unknown = 5;
        }

        public static class WorkerDStatuses
        {
            public const string Failed = "Failed";
            public const string Succeeded = "Succeeded";
            public const string Retry = "Retry";
            public const string Canceled = "Canceled";
            public const string Pending = "Pending";
            public const string Running = "Running";
        }


        public static class ErrorType
        {
            public const string Error = "ERR";
            public const string Information = "INFO";
            public const string Warning = "WARN";
        }

        public static class ErrorTypeId
        {
            public const int Error = 1;
            public const int Information = 2;
            public const int Warning = 3;
        }


        public static class Connections
        {
            public const string primary = "primary";
            public const string provregistration = "provregistration";
        }

        public static class StoredProcs
        {
            public const string Insert = "dbo.worker_logs_insert";
            public const string SelectJobCronExp = "dbo.usp_SelectJobCronExp";
            public const string MsdbStartJob = "msdb.dbo.sp_start_job";
            public const string InsertErrorLog = "dbo.usp_InsertErrorLog";
            public const string InsertJobRunHistory = "dbo.usp_InsertJobRunHistory";
            public const string StartEndDateJob = "dbo.usp_StartEndDateWorkerJob";

            public const string RunCustomScriptPR = "dbo.usp_RunCustomScriptPR";
            public const string PromoteProviderRegistrationLoadToPerm = "dbo.usp_PromoteProviderRegistrationLoadToPerm";

            public const string UpdateJobRunHistory = "dbo.usp_UpdateJobRunHistory";
            public const string CloseAllJobRunHistory = "dbo.usp_CloseAllJobRunHistory";

            public const string InsertMQ_MESSAGE = "dbo.usp_InsertMQ_MESSAGE";
            public const string UpdateMQ_MESSAGE = "dbo.usp_UpdateMQ_MESSAGE";
            public const string UpdateTRANSACTION_QUEUEBySIKey = "dbo.usp_updateTRANSACTION_QUEUEBySIKey";
            public const string InsertUpdateEFTTransactionQueue = "dbo.InsertUpdateEFT_Transaction_QueueCustom";
            public const string UpdateSelectREGIDByMedicaidID = "dbo.usp_SelectREG_ID_By_Medicaid_ID";
            public const string SelectEmailRecipients = "dbo.usp_SelectEmailRecipients";
            public const string SelectCommunicationEventTypes = "dbo.sp_SelectCommunicationEventTypes";
            public const string SelectRegProvider = "dbo.usp_SelectREG_PROVIDER";
            public const string InsertCommunicationEvent = "dbo.sp_insertCOMMUNICATIONEVENT_AND_EMAIL";
            public const string InsertSms = "dbo.sp_insertSMS";
            public const string SelectProviderAddressInfo = "dbo.usp_SelectProviderAddressInfo";

            public const string UpsertProviderRegTransactionQueue = "dbo.usp_UpsertProviderRegTransactionQueue";

            public const string UpdateOUTBOUNDREQRESSIACK = "dbo.usp_Update_OUTBOUND_REQ_RES_SI_ACK";
            public const string UpdateOUTBOUNDREQRESFIACK = "dbo.usp_Update_OUTBOUND_REQ_RES_FI_ACK";
            public const string UpdateOUTBOUNDREQRESSPBMACK = "dbo.usp_Update_OUTBOUND_REQ_RES_SPBM_ACK";

            public const string InsertRAMCE_MESSAGE = "dbo.usp_InsertRAMCE_MESSAGE";
            public const string UpdateRAMCE_MESSAGE = "dbo.usp_UpdateRAMCE_MESSAGE";
            public const string UpdateRAMCE_MESSAGEStatus = "dbo.usp_UpdateRAMCE_MESSAGEStatus";
            public const string UpdateRAMCE_MESSAGEStatusBulk = "dbo.usp_RAMCE_MESSAGEStatusBulkUpdate";
            public const string UpdateRACByMsgId = "dbo.usp_UpdateRACByMsgId";
            public const string UpdateRACOnBaseIdByMsgId = "dbo.usp_UpdateRACOnBaseIdByMsgId";
            public const string GetRegIDFromMedAndOrNPI = "dbo.usp_getRegIDFromMedAndOrNPI";
            public const string InsertRAMCEFailedFileRetryUpsert = "dbo.usp_RAMCE_Failed_File_Retry_Upsert";
            public const string GetRAMCECanRetryFailedFile = "dbo.usp_RAMCE_CanRetryFailedFile";
            public const string InsertRAMCEZipBatch = "dbo.usp_RAMCEZipBatch_Insert";
            public const string InsertRAMCEZipBatchDetailBulk = "dbo.usp_RAMCEZipBatchDetailBulkInsert";
            public const string GetJobById = "dbo.usp_GetJobById";
            public const string UpdateJobLastRan = "dbo.usp_UpdateJobLastRan";
            public const string GetRAMCEZipBatchByName = "dbo.usp_GetRAMCEZipBatchByName";
            public const string UpdateRAMCEZipBatchS3Key = "dbo.usp_RAMCEZipBatchUpdateS3Key";
            public const string GetRAMCEGetNextBatchNumber = "dbo.usp_RAMCEGetNextBatchNumber";
            //MQ System Errors Stored Procs
            public const string InsertMQ_WorkerLog = "dbo.usp_InsertMQ_WorkerLog";

            //RA MCE System Errors Stored Procs
            public const string InsertLogRemittanceAdviceMCE = "dbo.usp_InsertLogRemittanceAdviceMCE";

            public const string InsertEligibilityQueue = "dbo.usp_InsertEligibilityQueue";
            public const string UpdateEligibilityQueue = "dbo.usp_UpdateEligibilityQueue";

            public const string DeleteOnbaseDocumentProcessById = "dbo.USP_DELETE_ONBASE_DOCUMENT_PROCESS_BY_ID";
            public const string SelectOnbaseDocumentProcessByFileName = "dbo.usp_SELECT_ONBASE_DOCUMENT_PROCESS_BY_FILENAME";
            public const string UpdateOnbaseDocumentProcess = "dbo.usp_UpdateRAMCEDocumentID";
            public const string GetOnBaseDocumentDetail = "dbo.usp_GetOnBaseDocumentDetail";
            public const string SetOnBaseDocumentID = "dbo.usp_SetOnBaseDocumentID";
            public const string GetOnbaseIDByDocId = "dbo.usp_GetOnbaseIDByDocId";
            public const string GetDocumentIDByFileName = "dbo.usp_GetDocumentIDByFileName";
            public const string InsertRAMCEDocumentID = "dbo.usp_GenerateRAMCEDocumentID";
            public const string RAMCETryAcquireQueueWork = "dbo.usp_RAMCE_TryAcquireQueueWork";
            public const string RAMCEGetS3SourceByMessageId = "usp_GetRAMCES3SourceByMessageId";

            public const string InsertDocument =
                "aut.usp_InsertDocument";

            public const string GetDocumentById =
                "aut.usp_GetDocumentById";

            public const string UpdateDocumentStoragePath =
                "aut.usp_UpdateDocumentStoragePath";

            public const string UpdateDocumentUploadStatus =
                "aut.usp_UpdateDocumentUploadStatus";

            // In-app notifications
            public const string InAppNotificationCreate =
                "aut.usp_InAppNotificationCreate";

            public const string InAppNotificationGetUnread =
                "aut.usp_InAppNotificationGetUnread";

            public const string InAppNotificationGetRecipientUserIds =
                "aut.usp_InAppNotificationGetRecipientUserIds";

            public const string InAppNotificationMarkAsRead =
                "aut.usp_InAppNotificationMarkAsRead";

            public const string InAppNotificationMarkAllAsRead =
                "aut.usp_InAppNotificationMarkAllAsRead";

            public const string InAppNotificationGetByUser =
                "aut.usp_InAppNotificationGetByUser";

            public const string InAppNotificationGetUnreadCount =
                "aut.usp_InAppNotificationGetUnreadCount";


            // Email notification queue
            public const string EmailNotificationGetPending =
                "aut.usp_EmailNotificationGetPending";

            public const string EmailNotificationMarkProcessing =
                "aut.usp_EmailNotificationMarkProcessing";

            public const string EmailNotificationMarkProcessed =
                "aut.usp_EmailNotificationMarkProcessed";

            public const string EmailNotificationMarkRetry =
                "aut.usp_EmailNotificationMarkRetry";

            public const string EmailNotificationMarkFailed =
                "aut.usp_EmailNotificationMarkFailed";

            public const string EmailNotificationInsertHistory =
                "aut.usp_EmailNotificationInsertHistory";

            public const string EmailNotificationCreate =
                "aut.usp_EmailNotificationCreate";

            public const string EmailNotificationGetRecipientEmails =
                "aut.usp_EmailNotificationGetRecipientEmails";
        }

        public static class NotificationTemplates
        {
            public const string EmailTemplateEftError = "EMAIL_TEMPLATE_EFT_ERROR";
            public const string EftErrorTemplateFile = "EFTError.txt";
        }


        public static class ErrorPriority
        {
            public const int Information = 1;
            public const int Warning = 2;
            public const int Error = 3;
        }

        public static class SqlText
        {
            // Poll last run outcome (0=Failed, 1=Succeeded, 2=Retry, 3=Canceled, 5=Unknown)
            public const string MsdbAgentJobStatusQuery = @"
                SELECT TOP (1)
                    ja.start_execution_date,
                    ja.stop_execution_date,
                    CAST(js.last_run_outcome AS INT) AS last_run_outcome
                FROM msdb.dbo.sysjobs AS j
                JOIN msdb.dbo.sysjobservers AS js ON j.job_id = js.job_id
                JOIN msdb.dbo.sysjobactivity AS ja ON j.job_id = ja.job_id
                WHERE j.name = @job_name
                ORDER BY ja.start_execution_date DESC;";
        }
    }
}
