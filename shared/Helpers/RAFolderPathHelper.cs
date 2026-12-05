using Shared.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{
    public static class RAFolderPathHelper
    {
        //Anthem
        public static (string toProcess, string error) ResolveForAnthemQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForAnthemExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForAnthemProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        //Aetna
        public static (string toProcess, string error) ResolveForAetnaQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForAetnaExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForAetnaProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        //AmeriHealth
        public static (string toProcess, string error) ResolveForAmeriHealthQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForAmeriHealthExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForAmeriHealthProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        //Buckeye
        public static (string toProcess, string error) ResolveForBuckeyeQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForBuckeyeExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForBuckeyeProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        //CareSource
        public static (string toProcess, string error) ResolveForCareSourceQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForCareSourceExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForCareSourceProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        //Molina
        public static (string toProcess, string error) ResolveForMolinaQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForMolinaExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForMolinaProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        //Humana
        public static (string toProcess, string error) ResolveForHumanaQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForHumanaExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForHumanaProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        //UnitedHealthcare
        public static (string toProcess, string error) ResolveForUnitedHealthcareQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string toProcess, string error) ResolveForUnitedHealthcareExtractorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToExtractPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (toProcess, error);
        }

        public static (string uploader, string toProcess, string error) ResolveForUnitedHealthcareProcessorReQueue(
            RAFileMoveOptions opt, string planName)
        {
            var uploader = Path.Combine(opt.BaseToUploadPath, planName);
            var toProcess = Path.Combine(opt.BaseSuccessPath, planName);
            var error = Path.Combine(opt.BaseErrorPath, planName);
            return (uploader, toProcess, error);
        }

        public static string ResolveForToProcessQueue(MQFolderOptions opt, string planName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, planName);
            return toProcess;
        }

        public static string GetPlanName(string? senderId)
        {
            if (string.IsNullOrWhiteSpace(senderId))
                return string.Empty;

            senderId = senderId.Trim();

            return senderId switch
            {
                "0021914" => "Aetna",

                "0021920" or "341858379" => "AmeriHealth",

                "0002937" or "ANTHEM" => "Anthem",

                "0004202" or "421406317" or "D004202" => "Buckeye",

                "0003150" => "CareSource",

                "0021919" or "0499441430000" => "Humana",

                "0007316" => "Molina",

                "0007610" => "UnitedHealthcare",

                _ => senderId
            };
        }

        public static IReadOnlyCollection<string> GetSenderIds(string? planName)
        {
            if (string.IsNullOrWhiteSpace(planName))
                return Array.Empty<string>();

            return planName.Trim().ToUpperInvariant() switch
            {
                "AETNA" => new[] { "0021914" },

                "AMERIHEALTH" => new[] { "0021920", "341858379" },

                "ANTHEM" => new[] { "0002937", "ANTHEM" },

                "BUCKEYE" => new[] { "0004202", "421406317", "D004202" },

                "CARESOURCE" => new[] { "0003150" },

                "HUMANA" => new[] { "0021919", "0499441430000" },

                "MOLINA" => new[] { "0007316" },

                "UNITEDHEALTHCARE" => new[] { "0007610" },

                _ => Array.Empty<string>()
            };
        }

        public static string? GetRoutingKey(
    string planName,
    RabbitMqOptions options)
        {
            switch (planName.Trim().ToUpperInvariant())
            {
                case "AETNA":
                    return options.RAMCEAetnaQueueRoutingKey;

                case "AMERIHEALTH":
                    return options.RAMCEAmeriHealthQueueRoutingKey;

                case "ANTHEM":
                    return options.RAMCEAnthemQueueRoutingKey;

                case "BUCKEYE":
                    return options.RAMCEBuckeyeQueueRoutingKey;

                case "CARESOURCE":
                    return options.RAMCECareSourceQueueRoutingKey;

                case "MOLINA":
                    return options.RAMCEMolinaQueueRoutingKey;

                case "UNITEDHEALTHCARE":
                    return options.RAMCEUnitedHealthCQueueRoutingKey;

                case "HUMANA":
                    return options.RAMCEHumanaQueueRoutingKey;

                default:
                    throw new InvalidOperationException(
                        $"No routing key configured for plan '{planName}'");
            }
        }
    }
}
