# ============================================================
# PDMS MAIL - CHUNKED HTML TO PDF CONVERSION
# OHIO PNM - E2E ENVIRONMENT
#
# 1. Read original HTML
# 2. Identify notices using $$MAILPIECE$$
# 3. Preserve original HTML and CSS
# 4. Preserve existing page breaks
# 5. Generate HTML chunks without adding HTML wrappers
# 6. Convert all chunks using wkhtmltopdf
# 7. Generate consolidated PDF with bookmarks
# 8. Verify PDF and generate execution report
#
# IMPORTANT:
# All HTML chunks are processed in one wkhtmltopdf process.
# ============================================================

$ErrorActionPreference = "Stop"

# ============================================================
# CONFIGURATION
# ============================================================

$exe = "C:\Users\284904\source\repos\ohpnm-src-p3\PDMS\ProviderDataManagementSystemService\WkHtmlToPdf\wkhtmltopdf.exe"

$html = "C:\Users\284904\source\repos\OHPNM_MAIL_20261215.html"

$baseFolder = "C:\Users\284904\source\repos"

$finalPdf = Join-Path $baseFolder "OHPNM_MAIL_20261215.pdf"

$chunkSize = 100

$timeoutMinutes = 60

$outlineDepth = 4

$marginTop = 3

$runId = Get-Date -Format "yyyyMMdd_HHmmss_fff"

$outputFolder = Join-Path $baseFolder "MailPdfChunks_$runId"

$report = Join-Path $outputFolder "ConversionReport.txt"

# ============================================================
# VALIDATION
# ============================================================

Write-Host ""
Write-Host "=========================================="
Write-Host "VALIDATING EXECUTABLE AND INPUT FILE"
Write-Host "=========================================="

if (!(Test-Path -LiteralPath $exe -PathType Leaf)) {
    throw "wkhtmltopdf.exe not found: $exe"
}

Write-Host "wkhtmltopdf found." -ForegroundColor Green

& $exe --version

if ($LASTEXITCODE -ne 0) {
    throw "wkhtmltopdf version verification failed."
}

if (!(Test-Path -LiteralPath $html -PathType Leaf)) {
    throw "HTML input file not found: $html"
}

if (!(Test-Path -LiteralPath $baseFolder -PathType Container)) {
    throw "Base folder does not exist: $baseFolder"
}

if ($chunkSize -lt 1) {
    throw "Chunk size must be greater than zero."
}

if ($timeoutMinutes -lt 1 -or $timeoutMinutes -gt 35791) {
    throw "Invalid conversion timeout."
}

if (Test-Path -LiteralPath $finalPdf) {
    throw "Final PDF already exists: $finalPdf"
}

New-Item `
    -ItemType Directory `
    -Path $outputFolder `
    -Force `
    -ErrorAction Stop | Out-Null

Write-Host "Output folder: $outputFolder"

# ============================================================
# INITIALIZATION
# ============================================================

$startTime = Get-Date

$htmlFiles = [System.Collections.Generic.List[string]]::new()

$records = [System.Collections.Generic.List[string]]::new()

Write-Host ""
Write-Host "=========================================="
Write-Host "PDMS MAIL HTML TO PDF CONVERSION"
Write-Host "=========================================="

$file = Get-Item -LiteralPath $html

Write-Host "HTML File    : $($file.Name)"
Write-Host "HTML Size MB : $([math]::Round($file.Length / 1MB, 2))"
Write-Host "Chunk Size   : $chunkSize"
Write-Host "Bookmarks    : Enabled"

# ============================================================
# READ ORIGINAL HTML
# ============================================================

$content = [System.IO.File]::ReadAllText($html)

if ([string]::IsNullOrWhiteSpace($content)) {
    throw "HTML file is empty."
}

# ============================================================
# IDENTIFY MAILPIECE MARKERS
# ============================================================

Write-Host ""
Write-Host "=========================================="
Write-Host "IDENTIFYING MAIL NOTICES"
Write-Host "=========================================="

$mailPiecePattern = '(?is)<h1\b[^>]*>\s*<add0>\s*\$\$MAILPIECE\$\$\s*</add0>\s*</h1>'

$mailMatches = [regex]::Matches(
    $content,
    $mailPiecePattern
)

if ($mailMatches.Count -eq 0) {
    throw "No MAILPIECE markers found."
}

Write-Host "MAILPIECE markers found: $($mailMatches.Count)"

# ============================================================
# IDENTIFY ORIGINAL PAGE-BREAK BOUNDARIES
# ============================================================

# Find the ORIGINAL page-break element immediately
# preceding each MAILPIECE marker.
#
# No new page-break HTML will be generated.

$pageBreakBeforeMailPattern = @'
(?is)<div\s+style\s*=\s*['"]\s*page-break-before\s*:\s*always\s*;?\s*['"]\s*>\s*</div>\s*(?=<h1\b[^>]*>\s*<add0>\s*\$\$MAILPIECE\$\$\s*</add0>\s*</h1>)
'@.Trim()

$boundaryMatches = [regex]::Matches(
    $content,
    $pageBreakBeforeMailPattern
)

# The first notice should not have a preceding page break.
# Every subsequent notice should have one.

$expectedBoundaries = $mailMatches.Count - 1

if ($boundaryMatches.Count -ne $expectedBoundaries) {

    throw (
        "Page-break boundary count mismatch. " +
        "Expected $expectedBoundaries, found $($boundaryMatches.Count). " +
        "Source HTML requires review."
    )
}

# Verify the original page-break elements correspond
# to the MAILPIECE markers in their original sequence.

for ($i = 0; $i -lt $boundaryMatches.Count; $i++) {

    $boundaryEnd = (
        $boundaryMatches[$i].Index +
        $boundaryMatches[$i].Length
    )

    if ($boundaryEnd -ne $mailMatches[$i + 1].Index) {

        throw "Page-break alignment mismatch at notice $($i + 2)."
    }
}

# ============================================================
# EXTRACT ORIGINAL MAIL NOTICES
# ============================================================

# Each extracted section contains the original HTML.
# No tags, CSS, or page breaks are recreated.

for ($i = 0; $i -lt $mailMatches.Count; $i++) {

    if ($i -eq 0) {

        $start = 0

    }
    else {

        $start = $boundaryMatches[$i - 1].Index

    }

    if ($i -lt $mailMatches.Count - 1) {

        $end = $boundaryMatches[$i].Index

    }
    else {

        $end = $content.Length

    }

    $record = $content.Substring(
        $start,
        $end - $start
    )

    if ([string]::IsNullOrWhiteSpace($record)) {
        throw "Empty notice detected at index $i."
    }

    $records.Add($record)
}

$totalRecords = $records.Count

if ($totalRecords -ne $mailMatches.Count) {
    throw "Extracted record count does not match MAILPIECE count."
}

$totalChunks = [int][math]::Ceiling(
    $totalRecords / $chunkSize
)

Write-Host ""
Write-Host "=========================================="
Write-Host "HTML ANALYSIS"
Write-Host "=========================================="

Write-Host "Total Mail Notices : $totalRecords"
Write-Host "Records Per Chunk  : $chunkSize"
Write-Host "Expected Chunks    : $totalChunks"

# ============================================================
# GENERATE HTML CHUNKS
# ============================================================

Write-Host ""
Write-Host "=========================================="
Write-Host "GENERATING HTML CHUNKS"
Write-Host "=========================================="

$chunkNumber = 0

for ($i = 0; $i -lt $totalRecords; $i += $chunkSize) {

    $chunkNumber++

    $end = [Math]::Min(
        $i + $chunkSize,
        $totalRecords
    )

    $chunkName = "MailChunk_{0:D4}" -f $chunkNumber

    $chunkHtml = Join-Path $outputFolder "$chunkName.html"

    $builder = New-Object System.Text.StringBuilder

    for ($j = $i; $j -lt $end; $j++) {

        $record = $records[$j]

        # A new HTML input already begins a new PDF page.
        # Remove the existing leading page-break separator
        # ONLY from the first notice of this chunk.

        if ($j -eq $i -and $j -gt 0) {

            $leadingBreak = [regex]::Match(
                $record,
                "\A(?is)<div\s+style\s*=\s*['""]\s*page-break-before\s*:\s*always\s*;?\s*['""]\s*>\s*</div>\s*"
            )

            if (!$leadingBreak.Success) {
                throw "Expected leading page break missing from chunk $chunkNumber."
            }

            $record = $record.Substring(
                $leadingBreak.Length
            )
        }

        [void]$builder.Append($record)
    }

    $chunkContent = $builder.ToString()

    # Write ORIGINAL HTML content.
    # No DOCTYPE, HTML, HEAD, BODY, or CSS is inserted.

    [System.IO.File]::WriteAllText(
        $chunkHtml,
        $chunkContent,
        [System.Text.UTF8Encoding]::new($false)
    )

    $htmlFiles.Add($chunkHtml)

    $chunkFile = Get-Item -LiteralPath $chunkHtml

    Write-Host ""
    Write-Host "Chunk $chunkNumber / $totalChunks"
    Write-Host "Records : $($end - $i)"
    Write-Host "Range   : $($i + 1) - $end"
    Write-Host "Size MB : $([math]::Round($chunkFile.Length / 1MB, 2))"
}

if ($htmlFiles.Count -ne $totalChunks) {
    throw "HTML chunk generation incomplete."
}

# ============================================================
# BUILD WKHTMLTOPDF ARGUMENTS
# ============================================================

Write-Host ""
Write-Host "=========================================="
Write-Host "PREPARING CONSOLIDATED PDF CONVERSION"
Write-Host "=========================================="

$arguments = [System.Collections.Generic.List[string]]::new()

$arguments.Add("--page-size")
$arguments.Add("Letter")

$arguments.Add("--margin-top")
$arguments.Add($marginTop.ToString())

$arguments.Add("--disable-javascript")
$arguments.Add("--stop-slow-scripts")

# Enable bookmarks
$arguments.Add("--outline")

$arguments.Add("--outline-depth")
$arguments.Add($outlineDepth.ToString())

# Add original HTML chunks in sequence
foreach ($chunkHtml in $htmlFiles) {

    $arguments.Add('"' + $chunkHtml + '"')

}

# Final PDF
$arguments.Add('"' + $finalPdf + '"')

$argumentString = $arguments -join " "

if ($argumentString.Length -gt 30000) {

    throw (
        "Command line too long: $($argumentString.Length) characters."
    )
}

Write-Host "HTML files to process: $($htmlFiles.Count)"
Write-Host "Output PDF: $finalPdf"

# ============================================================
# CONVERT HTML CHUNKS INTO ONE PDF
# ============================================================

Write-Host ""
Write-Host "=========================================="
Write-Host "STARTING WKHTMLTOPDF"
Write-Host "=========================================="

$conversionStart = Get-Date

$psi = New-Object System.Diagnostics.ProcessStartInfo

$psi.FileName = $exe

$psi.Arguments = $argumentString

$psi.UseShellExecute = $false

$psi.CreateNoWindow = $true

$psi.RedirectStandardOutput = $false
$psi.RedirectStandardError = $false

$process = New-Object System.Diagnostics.Process

$process.StartInfo = $psi

try {

    $started = $process.Start()

    if (!$started) {
        throw "Unable to start wkhtmltopdf."
    }

    Write-Host "wkhtmltopdf Process ID: $($process.Id)"

    # Correct timeout calculation
    $timeoutMilliseconds = [int](
        $timeoutMinutes * 60 * 1000
    )

    $completed = $process.WaitForExit(
        $timeoutMilliseconds
    )

    if (!$completed) {

        try {

            $process.Kill()
            $process.WaitForExit()

        }
        catch {

            Write-Warning "Unable to terminate timed-out process: $($_.Exception.Message)"
        }

        throw "Conversion exceeded $timeoutMinutes minutes."
    }

    $process.Refresh()

    $exitCode = $process.ExitCode

    Write-Host "wkhtmltopdf Exit Code: $exitCode"

    if ($exitCode -ne 0) {
        throw "wkhtmltopdf conversion failed with exit code $exitCode."
    }

}
finally {

    $process.Dispose()

}

$conversionDuration = (Get-Date) - $conversionStart

Write-Host ""
Write-Host "Conversion Duration: $([math]::Round($conversionDuration.TotalMinutes, 2)) minutes"

# ============================================================
# VERIFY GENERATED PDF
# ============================================

Write-Host ""
Write-Host "=========================================="
Write-Host "VERIFYING GENERATED PDF"
Write-Host "=========================================="

if (!(Test-Path -LiteralPath $finalPdf -PathType Leaf)) {
    throw "Final PDF was not generated."
}

$generatedPdf = Get-Item -LiteralPath $finalPdf

if ($generatedPdf.Length -eq 0) {
    throw "Generated PDF is empty."
}

Write-Host "PDF generated successfully." -ForegroundColor Green

Write-Host "PDF Size MB: $([math]::Round($generatedPdf.Length / 1MB, 2))"

# ============================================================
# FINAL EXECUTION REPORT
# ============================================================

$endTime = Get-Date

$totalDuration = $endTime - $startTime

$finalFile = Get-Item -LiteralPath $finalPdf

$summary = @"
PDMS MAIL PDF CONVERSION REPORT

Environment        : E2E
Original HTML      : $html
Total Mail Notices : $totalRecords
Total HTML Chunks  : $totalChunks
PDF Conversion     : wkhtmltopdf
PDF Validation     : Exit code, file existence and nonzero size
Bookmarks          : Enabled
Conversion Minutes : $([math]::Round($conversionDuration.TotalMinutes, 2))
Total Minutes      : $([math]::Round($totalDuration.TotalMinutes, 2))
Final PDF          : $finalPdf
Final PDF Size MB  : $([math]::Round($finalFile.Length / 1MB, 2))
Execution Date     : $endTime
"@

$summary |
    Set-Content -Path $report -Encoding UTF8

Write-Host ""
Write-Host "=========================================="
Write-Host "PDF CONVERSION COMPLETED"
Write-Host "=========================================="

Write-Host $summary

Write-Host "=========================================="