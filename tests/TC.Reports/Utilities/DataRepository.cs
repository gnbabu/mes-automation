using Selenium.BaseComponents.Utilities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using TestDataModels;

namespace TC.MSPSupInfo.Utilities
{
    public static class DataRepository
    {
        private static readonly string DataFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "Data",
                "MspSupplementalInfo.json");

        public static List<MspSupplementalInfo> GetMspSupplementalInfos()
        {
            if (!File.Exists(DataFilePath))
            {
                throw new FileNotFoundException(
                    $"Test data file not found: {DataFilePath}");
            }

            string json = File.ReadAllText(DataFilePath);

            return JsonSerializer.Deserialize<List<MspSupplementalInfo>>(json)
                   ?? new List<MspSupplementalInfo>();
        }

        public static object GetAutomationData(string flowName)
        {
            return Selenium.BaseComponents.Utilities.AutomationDataRepository
                .GetAutomationData<TestDataModels.MspSupplementalInfo>(flowName, "MSPReports");
        }

    }
}