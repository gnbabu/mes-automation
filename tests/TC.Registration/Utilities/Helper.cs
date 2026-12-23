using OpenQA.Selenium;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TC.ProviderDataEntry.Utilities
{
    public static class Helper
    {

        public static void PrintScreenShot(IWebDriver TestWebDriver,string title)
        {
            string screenshotPath = @"C:\Projects\" + title + "_" + DateTime.Now.ToString("MMddyyyyhhmmssfff") + ".png";
           // Screenshot screenshot = (TestWebDriver as ITakesScreenshot).GetScreenshot();
           // screenshot.SaveAsFile(screenshotPath);
        }

        // Accepts a full path, or a path relative to the test DLL folder (e.g. TestFiles\SampleAttachment.pdf,
        // shipped with the tests), and fails clearly instead of letting the browser report "File not found".
        public static string ResolveTestFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("No upload file path was configured.", nameof(filePath));

            var testFolder = Path.GetDirectoryName(typeof(Helper).Assembly.Location) ?? AppContext.BaseDirectory;
            var fullPath = Path.IsPathRooted(filePath) ? filePath : Path.GetFullPath(Path.Combine(testFolder, filePath));

            return File.Exists(fullPath)
                ? fullPath
                : throw new FileNotFoundException($"Upload file \"{filePath}\" was not found (looked at {fullPath}).", fullPath);
        }
    }
}
