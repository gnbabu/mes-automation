// File: RaErrorFileGenerator.cs
using Shared.Bound;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization; // NEW
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using static Dapper.SqlMapper;
using static System.Runtime.InteropServices.JavaScript.JSType;
using CON = Shared.Data.Constants;

namespace Shared.Helpers
{
    /// <summary>
    /// Generates RA return XMLs (legacy behavior: always generate) and, on success,
    /// moves PDFs to SuccessPDF with the name: {MessageId:N}_{OriginalFileName}.pdf
    ///
    /// - All return XMLs (success & failure) are saved into ErrorXML folder.
    /// - Success PDFs are moved into SuccessPDF folder with MessageId prefix.
    /// </summary>
    public sealed class RaErrorFileGenerator
    {
        private readonly string _extractDir;   // Path.Combine(_raopt.BaseToExtractPath, _planName)
        private readonly string _errorXmlDir;  // Path.Combine(_raopt.BaseErrorXmlPath, _planName) -- ALL XMLs go here
        private const long SizeThresholdMb = 100;

        public RaErrorFileGenerator(string extractDir, string errorXmlDir)
        {
            _extractDir = extractDir ?? throw new ArgumentNullException(nameof(extractDir));
            _errorXmlDir = errorXmlDir ?? throw new ArgumentNullException(nameof(errorXmlDir));
        }

        /// <summary>
        /// Scans the extract folder for *.xml control files and emits a return XML (legacy behavior: always generate).
        /// Also: if the written return XML indicates success (empty ErrorCode), move referenced PDFs to successPdfDestinationDir
        /// and rename to "{messageId:N}_{originalFileName}".
        /// </summary>
        /// <param name="sqlRepoLoop">Repository to resolve REG_ID by MedicaidId/NPI.</param>
        /// <param name="stoppingToken">Cancellation token.</param>
        /// <param name="successPdfDestinationDir">Destination folder where PDFs are moved when the return XML is success.</param>
        /// <param name="messageId">Message ID (Guid) to prefix successful PDFs, using "N" format.</param>
        /// <returns>
        /// A list of results—each contains the path of the written return XML, success flag, moved PDFs,
        /// and (NEW) the parsed data from the original control XML when success.
        /// </returns>
        public async Task<IReadOnlyList<ControlXmlResult>> GenerateForAllControlXmlsAsync(
            IRAMCERepository sqlRepoLoop,
            CancellationToken stoppingToken,
            string successPdfDestinationDir,
            Guid messageId,
            BoundRADbLogger dbLog)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(successPdfDestinationDir))
                    throw new ArgumentException("Success PDF destination path is required.", nameof(successPdfDestinationDir));

                Directory.CreateDirectory(_errorXmlDir);
                Directory.CreateDirectory(successPdfDestinationDir);

                List<ControlXmlResult> results = null;
                
                foreach (var controlXmlPath in Directory.EnumerateFiles(_extractDir, "*.xml", SearchOption.TopDirectoryOnly))
                {
                    results = new List<ControlXmlResult>(capacity: 64);
                    var messageIdPrefix = messageId.ToString("N");
                    stoppingToken.ThrowIfCancellationRequested();

                    // 1) Generate the return file (always generates; success & failure -> _errorXmlDir)
                    var writtenPath = await GenerateForSingleControlXmlAsync(messageId, controlXmlPath, sqlRepoLoop, stoppingToken)
                                          .ConfigureAwait(false);

                    if (string.IsNullOrEmpty(writtenPath))
                        continue;

                    bool isSuccess = IsSuccessReturnFile(writtenPath);
                    if (!isSuccess)
                    {
                        dbLog.Warning($"Issue with XML nodes. Details saved. Path={writtenPath}, MessageId={messageId}");
                    }
                    
                    var moved = new List<string>();

                    // NEW: parsed control data (only populated on success)
                    RAControlParsed? parsed = null;

                    // 2) If success, move & rename PDFs
                    if (isSuccess)
                    {
                        var pdfs = GetPdfListFromEnvelope(writtenPath);
                 
                        foreach (var docName in pdfs)
                        {
                            stoppingToken.ThrowIfCancellationRequested();

                            var originalName = docName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                                ? docName
                                : docName + ".pdf";

                            //Check if fallback exists(handles both RA.pdf and 10f1.RA.pdf file names)
                            var src = FallbackPDFPath(_extractDir, Path.Combine(_extractDir, originalName));

                            if (src == null)
                            {
                                dbLog.Info($"PDF file missing. PDF={Path.Combine(_extractDir, originalName)}. Skip processig file. MessageId: {messageId}");
                                continue;
                            }
                            var renamed = $"{messageIdPrefix}_{originalName}";
                            var dst = Path.Combine(successPdfDestinationDir, renamed);

                            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);

                            // Replace destination if it already exists
                            if (File.Exists(dst))
                            {
                                dbLog.Info($"File {dst} exists. Deleting file.");
                                File.Delete(dst);
                                dbLog.Info("File deleted.");
                            }

                            dbLog.Info($"Copying file, src={src} dst={dst}.");
                            File.Copy(src, dst);
                            dbLog.Info("File copied.");
                            moved.Add(dst);
                        }

                        // NEW: Parse the ORIGINAL control XML (Remittance_Advice_ControlFile) on success
                        if (TryParseRemittanceAdviceControlFile(controlXmlPath, out var parsedEnv, out var _))
                        {
                            parsed = parsedEnv;
                        }
                    }

                    results.Add(new ControlXmlResult(
                        ReturnXmlPath: writtenPath,
                        IsSuccess: isSuccess,
                        PdfsMoved: moved,
                        Parsed: parsed,
                        ErrorCode: GetErrorCodeFromReturnXml(writtenPath)// NEW
                    ));
                }

                return results;
            }
            catch (Exception ex)
            {
                dbLog.Error($"Error GenerateForAllControlXmlsAsync:{ex.Message}");
                throw;
            }
        }

        private static string? GetErrorCodeFromReturnXml(string returnXmlPath)
        {
            try
            {
                var xdoc = XDocument.Load(returnXmlPath);

                return xdoc.Root?
                    .Element("Error")?
                    .Element("ErrorCode")?
                    .Value?
                    .Trim();
            }
            catch
            {
                return null;
            }
        }

        private string? FallbackPDFPath(string directory, string xmlPdfPath)
        {
            string? pdfPath = null;
            pdfPath = File.Exists(xmlPdfPath) ? xmlPdfPath :
                                File.Exists(xmlPdfPath.Replace(".RA.pdf", ".1of1.RA.pdf", StringComparison.OrdinalIgnoreCase))
                                ? xmlPdfPath!.Replace(".RA.pdf", ".1of1.RA.pdf") : null;

            if (string.IsNullOrEmpty(pdfPath))
            {
                pdfPath = Directory
                    .GetFiles(directory, "*.pdf", SearchOption.AllDirectories)
                    .FirstOrDefault();
            }
            return pdfPath;
        }

        /// <summary>
        /// Validates a single control XML and writes a return XML (legacy behavior: always generate).
        /// - Failures -> XML saved to _errorXmlDir
        /// - Success -> XML saved to _errorXmlDir (by request: all XMLs go to ErrorXML folder)
        /// Returns the path written.
        /// </summary>
        public async Task<string> GenerateForSingleControlXmlAsync(
            Guid messageId,
            string controlXmlPath,
            IRAMCERepository sqlRepoLoop,
            CancellationToken stoppingToken)
        {
            Directory.CreateDirectory(_errorXmlDir);

            // 1) Sender mismatch check (legacy "hard" error, code = -1)
            var folderName = new DirectoryInfo(_extractDir).Name;
            string part1, part2;
            TryExtractUnderscoreParts(TakeLeftBefore(folderName, '.'), out part1, out part2);
            var archiveSenderId = part2; // e.g., "0002937" from "<uuid>_<sender>"

            var controlFileName = Path.GetFileName(controlXmlPath);
            var controlSenderId = TakeLeftBefore(controlFileName, '.');

            if (!archiveSenderId.Equals(controlSenderId, StringComparison.OrdinalIgnoreCase) && controlFileName.Contains("-"))
            {
                controlSenderId = TakeLeftBefore(controlFileName, '-');
            }

            if (!archiveSenderId.Equals(controlSenderId, StringComparison.OrdinalIgnoreCase))
            {
                // Immediate error return (legacy: RA.Errors.xml, ErrorCode -1)
                var envelope1 = new XElement("RAErrorControlFile",
                    new XElement("EDITransaction_Type", "RA"),
                    new XElement("Error",
                        new XElement("ErrorCode", "-1"),
                        new XElement("ErrorDescription", "Invalid Control Filename"))
                );

                var errorFileName1 = ComputeErrorFileName(controlFileName);
                var errorFileNameWithMessageId =
                    $"{Path.GetFileNameWithoutExtension(errorFileName1)}.{messageId}{Path.GetExtension(errorFileName1)}";
                var errorPath = Path.Combine(_errorXmlDir, errorFileNameWithMessageId);
                SavePretty(envelope1, errorPath);
                return errorPath;
            }

            // 2) Parse control XML (legacy: 06 on parse/format issues)
            XDocument? controlDoc = null;
            string? parseError = null;
            try
            {
                var xmlText = await File.ReadAllTextAsync(controlXmlPath, stoppingToken).ConfigureAwait(false);
                controlDoc = XDocument.Parse(xmlText, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
            }
            catch (Exception ex)
            {
                parseError = ex.Message;
            }

            if (parseError != null)
            {
                var envelope2 = BuildEnvelope(controlDoc, new List<RaError>
                {
                    new RaError("06", "Invalid Control File Format" + (string.IsNullOrWhiteSpace(parseError) ? "" : $" - {parseError}"))
                }, controlXmlPath);

                var errorFileName1 = ComputeErrorFileName(controlFileName);

                var errorFileNameWithMessageId =
                    $"{Path.GetFileNameWithoutExtension(errorFileName1)}.{messageId}{Path.GetExtension(errorFileName1)}";

                var errorPath = Path.Combine(_errorXmlDir, errorFileNameWithMessageId);

                SavePretty(envelope2, errorPath);

                return errorPath;
            }

            // 3) Validations (match legacy codes/semantics)
            var root = controlDoc!.Root!;
            var errors = new List<RaError>();

            string? raNumber = (root.Element("RA_number") ?? root.Element("RA_Number"))?.Value?.Trim();
            string? medicaidId = root.Element("Provider_ID")?.Value?.Trim();
            string? npi = root.Element("Provider_NPI")?.Value?.Trim();
            string? senderId = root.Element("SenderID")?.Value?.Trim();

            if (string.IsNullOrEmpty(raNumber))
                errors.Add(new RaError("08", "Invalid RA Number"));

            if (string.IsNullOrEmpty(medicaidId) && string.IsNullOrEmpty(npi))
                errors.Add(new RaError("11", "No ProviderID or ProviderNPI provided"));

            if (string.IsNullOrEmpty(senderId))
                errors.Add(new RaError("12", "Invalid Sender ID"));

            var mqEntryInv = new RAMCEMessageEntry
            {
                MEDICAID_ID = medicaidId,
                NPI = npi
            };

            // Async DB call (REG_ID lookup). Error 01 when not found.
            int? regId = await sqlRepoLoop.GetRegIDFromMedAndOrNPI(mqEntryInv, stoppingToken).ConfigureAwait(false);
            if (regId.GetValueOrDefault(0) == 0)
                errors.Add(new RaError("01", "Provider Not Found in Database"));

            // DocumentName validations (exists & <= 100MB)
            var docNames = root.Elements("DocumentName")
                .Select(x => x.Value?.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();

            var normalizedPdfNames = new List<string>();
            foreach (var docName in docNames)
            {
                stoppingToken.ThrowIfCancellationRequested();

                var pdf = docName!.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? docName : (docName + ".pdf");
                normalizedPdfNames.Add(pdf);

                var pdfPath = FallbackPDFPath(_extractDir, Path.Combine(_extractDir, pdf));
                if (pdfPath == null)
                {
                    errors.Add(new RaError("02", "Invalid data file reference from control file"));
                    continue;
                }
                try
                {
                    var info = new FileInfo(pdfPath);
                    var lengthMb = info.Length / 1024.0 / 1024.0;
                    if (lengthMb > SizeThresholdMb)
                    {
                        errors.Add(new RaError("05", $"Data file {pdf} exceeds {SizeThresholdMb}MB in size"));
                    }
                }
                catch (Exception ioEx)
                {
                    errors.Add(new RaError("06", $"Error calculating file size - {ioEx.Message}"));
                }
            }

            // 4) Build the envelope (legacy: always include <Error>, even if empty)
            // Route: by request, ALL XMLs go into ErrorXML folder.
            var envelope = BuildEnvelope(controlDoc, errors, controlXmlPath, normalizedPdfNames);

            var errorFileName = ComputeErrorFileName(controlFileName);

            var finalErrorFileName =
                $"{Path.GetFileNameWithoutExtension(errorFileName)}.{messageId}{Path.GetExtension(errorFileName)}";

            var outputPath = Path.Combine(_errorXmlDir, finalErrorFileName);

            SavePretty(envelope, outputPath);
            return outputPath;
        }

        // ------------------------- Shared helpers -------------------------

        public static bool TryExtractUnderscoreParts(
            string value,
            out string firstPart,
            out string secondPart)
        {
            firstPart = string.Empty;
            secondPart = string.Empty;
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var parts = value.Split('_', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
                return false;

            firstPart = parts[0];
            secondPart = parts[1];
            return true;
        }

        /// <summary>
        /// A return file is considered "success" when the single <Error> node
        /// has an empty <ErrorCode> (legacy success contract).
        /// </summary>
        private static bool IsSuccessReturnFile(string returnXmlPath)
        {
            try
            {
                var xdoc = XDocument.Load(returnXmlPath);
                var errorCode = xdoc.Root?
                    .Element("Error")?
                    .Element("ErrorCode")?
                    .Value?
                    .Trim();

                // Success if ErrorCode is null/empty
                return string.IsNullOrEmpty(errorCode);
            }
            catch
            {
                // If we can't read/parse the file, treat as non-success (be conservative)
                return false;
            }
        }

        /// <summary>
        /// Reads <DocumentName> entries from the return envelope (echoed from control file).
        /// </summary>
        private static IReadOnlyList<string> GetPdfListFromEnvelope(string returnXmlPath)
        {
            try
            {
                var xdoc = XDocument.Load(returnXmlPath);
                var names = xdoc.Root?
                    .Elements("DocumentName")
                    .Select(x => (x.Value ?? string.Empty).Trim())
                    .Where(v => !string.IsNullOrEmpty(v))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                return names ?? new List<string>();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        private static string TakeLeftBefore(string value, char delimiter)
        {
            if (string.IsNullOrEmpty(value)) return value;
            var idx = value.IndexOf(delimiter);
            return idx >= 0 ? value.Substring(0, idx) : value;
        }

        private static string ComputeErrorFileName(string controlFileName)
        {
            // Legacy-style case-insensitive suffix replace: RA.xml -> RA.Errors.xml
            var rx = new Regex(@"(?i)RA\.xml$");
            if (rx.IsMatch(controlFileName))
                return rx.Replace(controlFileName, "RA.Errors.xml");

            // Fallback
            return Path.GetFileNameWithoutExtension(controlFileName) + ".RA.Errors.xml";
        }

        private static void SavePretty(XElement element, string fullPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), element);

            var settings = new XmlWriterSettings
            {
                Indent = true,
                OmitXmlDeclaration = false
            };

            using var writer = XmlWriter.Create(fullPath, settings);

            doc.Save(writer);
        }

        /// <summary>
        /// Builds the RAErrorControlFile envelope, echoing metadata + ONE Error node.
        /// - On success: ErrorCode and ErrorDescription are empty (legacy behavior).
        /// </summary>
        private static XElement BuildEnvelope(
            XDocument? controlDoc,
            IList<RaError> errors,
            string controlXmlPath,
            IList<string>? normalizedPdfNames = null)
        {
            var root = controlDoc?.Root;
            var env = new XElement("RAErrorControlFile",
                new XElement("EDITransaction_Type", "RA")
            );

            if (root != null)
            {
                var docType = root.Element("DocumentType")?.Value;
                if (!string.IsNullOrWhiteSpace(docType))
                    env.Add(new XElement("DocumentType", docType));

                var docNames = normalizedPdfNames ??
                               root.Elements("DocumentName")
                                   .Select(x => x.Value)
                                   .Where(s => !string.IsNullOrWhiteSpace(s))
                                   .ToList();

                foreach (var d in docNames)
                {
                    env.Add(new XElement("DocumentName", d));
                }

                var raNumber = root.Element("RA_number")?.Value;
                if (!string.IsNullOrWhiteSpace(raNumber))
                    env.Add(new XElement("RA_number", raNumber));

                var raNumber2 = root.Element("RA_Number")?.Value;
                if (!string.IsNullOrWhiteSpace(raNumber2))
                    env.Add(new XElement("RA_Number", raNumber2));

                var raDate = root.Element("RADate")?.Value;
                if (!string.IsNullOrWhiteSpace(raDate))
                    env.Add(new XElement("RADate", raDate));

                var payId = root.Element("PaymentIdentifier")?.Value;
                if (!string.IsNullOrWhiteSpace(payId))
                    env.Add(new XElement("PaymentIdentifier", payId));

                var provId = root.Element("Provider_ID")?.Value;
                if (!string.IsNullOrWhiteSpace(provId))
                    env.Add(new XElement("Provider_ID", provId));

                var npi = root.Element("Provider_NPI")?.Value;
                if (!string.IsNullOrWhiteSpace(npi))
                    env.Add(new XElement("Provider_NPI", npi));

                env.Add(new XElement("Status"));
                env.Add(new XElement("AttachmentControlNumber"));
                env.Add(new XElement("BatchDate", DateTime.Now.ToString("yyyyMMdd HH:mm")));

                var uuid = root.Element("UUID")?.Value;
                if (!string.IsNullOrWhiteSpace(uuid))
                    env.Add(new XElement("UUID", uuid));
            }

            // Legacy: always include a single Error node
            var first = errors.Count > 0 ? errors[0] : new RaError("", "");

            var err = new XElement("Error",
                string.IsNullOrWhiteSpace(first.Code)
                    ? new XElement("ErrorCode")
                    : new XElement("ErrorCode", first.Code),

                string.IsNullOrWhiteSpace(first.Description)
                    ? new XElement("ErrorDescription")
                    : new XElement("ErrorDescription", first.Description)
            );
            env.Add(err);

            return env;
        }

        private sealed record RaError(string Code, string Description);

        // ------------------------- NEW: Parsed data + parser for ORIGINAL control XML -------------------------

        /// <summary>
        /// Safely parses the ORIGINAL control XML (Remittance_Advice_ControlFile...),
        /// used only when the return XML indicates success.
        /// </summary>
        private static bool TryParseRemittanceAdviceControlFile( // NEW
            string controlXmlPath,
            out RAControlParsed? parsed,
            out string? error)
        {
            parsed = null;
            error = null;

            if (string.IsNullOrWhiteSpace(controlXmlPath) || !File.Exists(controlXmlPath))
            {
                error = "Control XML path not found.";
                return false;
            }

            try
            {
                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null, // Prevent XXE
                    IgnoreComments = true,
                    IgnoreProcessingInstructions = true,
                    IgnoreWhitespace = true,
                    MaxCharactersFromEntities = 1024,
                    MaxCharactersInDocument = 10 * 1024 * 1024 // 10 MB cap
                };

                // Same structure as before; only the Create(...) call is swapped

                using var reader = CreateXmlReaderUtf8OrUtf16(controlXmlPath, settings);
                var doc = XDocument.Load(reader, LoadOptions.None);
                var root = doc.Root;

                if (root == null || !string.Equals(root.Name.LocalName, "Remittance_Advice_ControlFile", StringComparison.Ordinal))
                {
                    // Not the new schema—silently return false so we don't affect existing behavior.
                    error = "Unexpected or missing root element.";
                    return false;
                }

                static string? S(XElement? e) => string.IsNullOrWhiteSpace(e?.Value) ? null : e!.Value.Trim();
                string? Get(string name) => S(root.Element(name));

                long? GetLong(string name)
                {
                    var s = Get(name);
                    return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
                }

                DateTime? GetDate(string name)
                {
                    var s = Get(name);
                    if (string.IsNullOrWhiteSpace(s)) return null;

                    // Both styles appear around these feeds: "yyyy-MM-dd HH:mm" and "yyyyMMdd HH:mm" (+ :ss)
                    var formats = new[]
                    {
                        "yyyy-MM-dd HH:mm", "yyyyMMdd HH:mm",
                        "yyyy-MM-dd HH:mm:ss", "yyyyMMdd HH:mm:ss"
                    };

                    return DateTime.TryParseExact(
                        s.Trim(),
                        formats,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeLocal,
                        out var dt)
                        ? dt
                        : null;
                }

                Guid? GetGuid(string name)
                {
                    var s = Get(name);
                    return Guid.TryParse(s, out var g) ? g : null;
                }

                var icns = root
                    .Elements("Detail")
                    .Elements("ICN")
                    .Select(x => (x.Value ?? string.Empty).Trim())
                    .Where(v => v.Length > 0)
                    .ToList();

                // Build the parsed payload
                parsed = new RAControlParsed(
                    EdiTransactionType: Get("EDITransaction_Type"),
                    DocumentType: Get("DocumentType"),
                    DocumentName: Get("DocumentName"),
                    ProviderId: Get("Provider_ID"),
                    ProviderNpi: Get("Provider_NPI"),
                    TaxId: Get("TaxID"),
                    SenderId: Get("SenderID"),
                    ReceiverId: Get("ReceiverID"),
                    RaNumber: Get("RA_number"),
                    RaDate: GetDate("RADate"),
                    TimeStamp: GetDate("TimeStamp"),
                    Uuid: GetGuid("UUID"),
                    Icns: icns
                );

                return true;
            }
            catch (XmlException xex)
            {
                error = $"XML parse error: {xex.Message}";
                return false;
            }
            catch (Exception ex)
            {
                error = $"Unexpected error: {ex.Message}";
                return false;
            }
        }


        private static XmlReader CreateXmlReaderUtf8OrUtf16(string path, XmlReaderSettings settings)
        {
            // Open once for actual reading (UNC-friendly share flags)
            var fs = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                bufferSize: 16 * 1024,
                options: FileOptions.SequentialScan);

            // Detect encoding (BOM or byte pattern); do not consume the stream
            var (enc, bomLength) = DetectUtf8OrUtf16(fs);

            //Skip past the actual BOM Bytes, if any so they aren't decoded as U+FFFF

            fs.Position = bomLength;
            // IMPORTANT: We've already chosen the encoding, so turn OFF BOM auto-detect
            // to prevent XmlReader from attempting to switch mid-stream.
            var sr = new StreamReader(fs, enc, detectEncodingFromByteOrderMarks: false);

            return XmlReader.Create(sr, settings);
        }

        private static (Encoding Encoding, int BomLength) DetectUtf8OrUtf16(Stream fs)
        {
            // Peek up to 4 bytes for BOM
            Span<byte> bom = stackalloc byte[4];
            fs.Position = 0;
            int read = fs.Read(bom);
            fs.Position = 0;

            // UTF-8 BOM
            if (read >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
                return (new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 3);
            // UTF-16 LE BOM
            if (read >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
                return (Encoding.Unicode, 2);
            // UTF-16 BE BOM
            if (read >= 2 && bom[0] == 0xFE && bom[1] == 0xFF)
                return (Encoding.BigEndianUnicode, 2);
            // UTF-32 BOMs (rare for XML, but harmless to handle)
            if (read >= 4 && bom[0] == 0xFF && bom[1] == 0xFE && bom[2] == 0x00 && bom[3] == 0x00)
                return (Encoding.UTF32, 4); // LE
            if (read >= 4 && bom[0] == 0x00 && bom[1] == 0x00 && bom[2] == 0xFE && bom[3] == 0xFF)
                return (new UTF32Encoding(bigEndian: true, byteOrderMark: true), 4);

            // No BOM: sample the first ~64 bytes and look for UTF-16 NUL patterns.
            var sampleLen = (int)Math.Min(64, Math.Max(0, fs.Length));
            byte[] sample = new byte[sampleLen];
            fs.Read(sample, 0, sampleLen);
            fs.Position = 0;

            if (LooksLikeUtf16LE(sample)) return (Encoding.Unicode, 0);
            if (LooksLikeUtf16BE(sample)) return (Encoding.BigEndianUnicode, 0);

            // Default to UTF-8 (works for ASCII and typical BOM-less XML)
            return (new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 0);
        }

        private static bool LooksLikeUtf16LE(byte[] bytes)
        {
            // Expect: '<' = 0x3C 0x00, '?' = 0x3F 0x00, 'x' = 0x78 0x00, 'm' = 0x6D 0x00, 'l' = 0x6C 0x00 ...
            // So even indexes mostly non-zero, odd indexes mostly zero.
            if (bytes.Length < 6) return false;
            int zerosAtOdd = 0, zerosAtEven = 0;
            for (int i = 0; i < bytes.Length; i++)
            {
                if ((i & 1) == 0) { if (bytes[i] == 0x00) zerosAtEven++; }
                else { if (bytes[i] == 0x00) zerosAtOdd++; }
            }
            // Heuristics: odd positions zero more often than even positions
            return zerosAtOdd > zerosAtEven && zerosAtOdd >= bytes.Length / 4;
        }

        private static bool LooksLikeUtf16BE(byte[] bytes)
        {
            // Expect the opposite pattern for BE: even indexes mostly zero, odd indexes non-zero.
            if (bytes.Length < 6) return false;
            int zerosAtOdd = 0, zerosAtEven = 0;
            for (int i = 0; i < bytes.Length; i++)
            {
                if ((i & 1) == 0) { if (bytes[i] == 0x00) zerosAtEven++; }
                else { if (bytes[i] == 0x00) zerosAtOdd++; }
            }
            return zerosAtEven > zerosAtOdd && zerosAtEven >= bytes.Length / 4;
        }
    }

    /// <summary>
    /// Returned per control file processed.
    /// (NEW) Adds 'Parsed' to carry original control XML data (when success).
    /// </summary>
    public sealed record ControlXmlResult(
        string ReturnXmlPath,
        bool IsSuccess,
        IReadOnlyList<string> PdfsMoved,
        RAControlParsed? Parsed,
        string? ErrorCode
    );


}
