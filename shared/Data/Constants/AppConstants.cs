using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Constants
{
    public static class AppConstants
    {
        public static class ListedJobs
        {
            public const string BulkProviderDataWorkerId = "A108599A-C070-4B77-8972-BB83D403F418";
            public const string RPLWorkerId = "694B35F3-EF03-41E1-9B70-637CD7A7D454";
            public const string EndDateWorkerId = "0E84BAD0-E380-4E3B-A866-845023CB7BED";
            public const string CustomWorkerId = "2AE57EA5-C930-4E22-80A0-8BFCE57D704D";

            public const string RPLWorker = "Provider.RPL.Generator.WorkerService";
            public const string MonitorRPLWorker = "Provider.RPL.Monitor.WorkerService";

            public const string ConsumerWorkerService = "40D018BA-300B-43A1-B387-4A61F2AD044B";
            public const string IngestorWorkerService = "DFFF02ED-5FF8-474C-8395-4103F55CCD58";
            public const string InvokerWorkerService = "DDFB0CE8-BC32-4DAD-A936-7DA52B72DABF";
            public const string ProcessorWorkerService = "E0AD88A8-A3D6-44E7-B1CE-181BDCC41A8F";

            public const string RAMCEQueueWorkerService = "C8690F21-BE63-4F66-8842-5DA939C3ACC9";
            public const string RAMCEProcessorWorkerService = "38EC5A69-79FD-424B-83E4-1FFBF0A97089";
            public const string RAMCEExtractorWorkerService = "A8B5C041-4CD3-4706-A3AC-AC8DC33559FC";
            public const string RAMCEUploaderWorkerService = "FA757088-5084-4CB2-B635-1966E27604B6";
            public const string RAMCEZipWorkerService = "f3f5c7c8-7b4d-4c2d-a4d1-9e8c3f21b6a7";
            public const string RemittanceAdviceZIPReturnFilesJob = "1F3E1FB4-9F7A-4BB6-B0FE-A6E456F662BF";
        }

        public static class SendToTypeID
        {
            public const int Provider = 1;
        }

        public static class ListedAPIs
        {
            public const string EligibilityAPI = "C9F5447C-4392-4A7E-8DFE-ABF840E3B730";
        }

        public static class BusinessFlow
        {
            public const string EFTFailure = "EFT NOC";
            public const string ProviderManagement = "ProviderManagement";
            public const string ProviderRegistration = "ProviderRegistration";
        }

        public static class OnBaseConstants
        {
            public const string Success = "SUCCESS"; // prior code compared to Constants.OnBaseSuccess
            public const string ProcessPending = "P";
            public const string ProcessComplete = "C";
            public const string MultipartFileFieldName = "file"; // to emulate WebClient.UploadFile
        }


        public static class AppConfigs
        {
            public const string CronosTimeZone = "America/New_York";
        }

        public static class MQMessageStatuses
        {
            public const string stored = "STORED";
            public const string Processed = "PROCESSED";
            public const string Error = "ERROR";
            public const string Pdf_Missing = "PDF_MISSING";
            public const string Xml_Missing = "XML_MISSING";
            public const string Xml_Errors = "XML_ERRORS";
            public const string Extracted = "EXTRACTED";
            public const string Zipped = "ZIPPED";
            public const string Queued = "QUEUED";
            public const string ReQueued_Extractor = "REQUEUED_EXTRACTOR";
            public const string ReQueued_Processor = "REQUEUED_PROCESSOR";
            public const string Uploaded = "UPLOADED";
            public const string Completed = "COMPLETED";
            public const string Failed = "Failed";
        }

        public static class InternalAPIStatuses
        {
            public const string saved = "SAVED";
            public const string Processed = "PROCESSED";
            public const string Error = "ERROR";
        }
        public enum OperationKind
        {
            Unknown = 0,
            UpdateProvider,
            EnrollProvider,
            CreateProvider
        }


    }
}
