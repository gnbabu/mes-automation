using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using System;
using System.Collections.Generic;
using System.Linq;
using BasePageHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.ClaimsSearch.Pages
{
    // Like ORP/Correspondence Search, this page's own controls use plain ids with no
    // "ctl00_MainContent_..." prefix - confirmed from the recorded session (#ddlMangedCarePlan,
    // #txtRaDate, #btnSearch). Note the real dropdown id's own typo ("Manged", not "Managed") -
    // confirmed from the recording, not a transcription mistake here.
    public class ClaimsSearchPage : BasePage
    {
        IWebDriver webDriver;
        public ClaimsSearchPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
        }

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.Id("ddlMangedCarePlan"), TimeoutConfiguration.Element);
        }

        public IWebElement ddlPayerName
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ddlMangedCarePlan")).Element;
            }
        }

        public IWebElement txtRaDate
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("txtRaDate")).Element;
            }
        }

        public IWebElement btnSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("btnSearch")).Element;
            }
        }

        public void SetPayerName(string payerName)
        {
            if (!string.IsNullOrEmpty(payerName))
            {
                new SelectElement(ddlPayerName).SelectByText(payerName);
            }
        }

        // The claim search result grid renders each claim number as a <button> inside a
        // table cell rather than plain cell text (confirmed from the recorded session -
        // ".../table/tbody/tr/td/button" for the claim number) - a plain <th>-based reader
        // like the other search projects use would miss the button's own text, so this
        // reads either the cell's button text or its own text, whichever is present.
        private const string ReadRowsScript = @"
var clean = t => (t || '').replace(/\s+/g, ' ').trim();
var tables = Array.from(document.querySelectorAll('table'));
var table = tables.find(t => Array.from(t.querySelectorAll('tbody tr td button')).length > 0) || tables[0];
if (!table) return '[]';
var headerRow = table.querySelector('tr');
var heads = headerRow ? Array.from(headerRow.querySelectorAll('th')).map(h => clean(h.textContent)) : [];
var bodyRows = Array.from(table.querySelectorAll('tbody tr')).filter(r => r.querySelectorAll('td').length > 0);
return JSON.stringify(bodyRows.map(r => {
  var cells = Array.from(r.querySelectorAll('td'));
  var o = {};
  cells.forEach((c, i) => {
    var btn = c.querySelector('button');
    var text = clean(btn ? btn.textContent : c.textContent);
    var key = heads[i] || ('Column' + i);
    o[key] = text;
  });
  return o;
}));";

        public IReadOnlyList<Dictionary<string, string>> ResultRows()
        {
            var json = ((IJavaScriptExecutor)webDriver).ExecuteScript(ReadRowsScript) as string;
            return string.IsNullOrEmpty(json)
                ? new List<Dictionary<string, string>>()
                : System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json) ?? new List<Dictionary<string, string>>();
        }

        // More robust than relying on ResultRows()'s guessed column headers - a claim number
        // button is unambiguous regardless of which column it's rendered in.
        public bool HasClaimNumberButton(string claimNumber)
        {
            return webDriver.FindElements(By.XPath($"//button[normalize-space()='{claimNumber}']")).Any(e => e.Displayed);
        }

        public bool HasNoResults() =>
            webDriver.FindElements(By.XPath("//*[contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no record') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no search result') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no claim')]")).Any(e => e.Displayed);

        // Clicking the claim number button (confirmed from the recorded session, Step 26)
        // expands that row's own claim record panel inline - it's the same button used to
        // read the result rows above, just clicked instead of only read.
        public IWebElement? ClaimNumberButton(string claimNumber) =>
            webDriver.FindElements(By.XPath($"//button[normalize-space()='{claimNumber}']")).FirstOrDefault(e => e.Displayed);

        public void OpenClaimRecord(string claimNumber)
        {
            var button = ClaimNumberButton(claimNumber)
                ?? throw new NoSuchElementException($"Claim number button '{claimNumber}' was not found on the results grid.");
            button.Click();
        }

        // Confirmed live (diagnostic body-text diff before/after clicking the claim number
        // button) that opening a claim record replaces the results grid with a full claim
        // detail form - "RECIPIENT INFORMATION", "DIAGNOSIS CODES" and "SERVICE DETAILS" are
        // section headers that only appear once a record is actually open, unlike the
        // generic "Claim Type"/"CLAIM SEARCH RESULT" text which can appear on the page
        // regardless (that was a false-positive "already open" signal - this checks for
        // content that only exists once the claim's own data has loaded).
        public bool IsClaimRecordOpen() =>
            GetDetailText().Contains("DIAGNOSIS CODES", StringComparison.OrdinalIgnoreCase)
            && GetDetailText().Contains("SERVICE DETAILS", StringComparison.OrdinalIgnoreCase);

        public string GetDetailText() => ((IJavaScriptExecutor)webDriver).ExecuteScript("return document.body.innerText;") as string ?? "";

        // The opened claim's own Destination Payer Name field - confirmed live to render as
        // "<Payer ID> - <Payer Name>" (e.g. "MMISODJFS - Ohio Department of Medicaid") - used
        // to confirm the opened record's own payer matches what was searched for, not just
        // that *some* record opened.
        public bool DetailShowsPayer(string payerName) =>
            !string.IsNullOrEmpty(payerName) && GetDetailText().Contains(payerName, StringComparison.OrdinalIgnoreCase);
    }
}
