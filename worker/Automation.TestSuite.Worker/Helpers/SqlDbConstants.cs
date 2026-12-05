using System;
using System.Collections.Generic;
using System.Text;

namespace Automation.TestSuite.Worker.Helpers
{
    public static class SqlDbConstants
    {
        public const string TestSuiteGetPendingExtraction =
            "aut.usp_TestSuite_GetPendingExtraction";

        public const string TestSuiteMarkExtracted =
            "aut.usp_TestSuite_MarkExtracted";

        public const string TestSuiteMarkFailed =
            "aut.usp_TestSuite_MarkFailed";

        public const string WorkerServiceLogInsert =
            "aut.usp_WorkerServiceLog_Insert";

        public const string TestSuiteUpdateStatus =
            "aut.usp_TestSuite_UpdateStatus";

        public const string TestSuiteUpdateEntryAssembly =
            "aut.usp_TestSuite_UpdateEntryAssembly";

        public const string TestSuiteMarkActivated =
            "aut.usp_TestSuite_MarkActivated";

        public const string TestSuiteUpdateActiveFolderPath =
            "aut.usp_TestSuite_UpdateActiveFolderPath";

        public const string TestSuiteUpdateArchiveFolderPath =
            "aut.usp_TestSuite_UpdateArchiveFolderPath";

        public const string TestCaseInsert =
            "aut.usp_TestCase_Insert";

        public const string TestSuiteGetById =
            "aut.usp_GetTestSuiteById";

        public const string TestSuiteCreate =
            "aut.usp_TestSuiteCreate";

        public const string TestSuiteExists =
            "aut.usp_TestSuiteExists";


    }
}

