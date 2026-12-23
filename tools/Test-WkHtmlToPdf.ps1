# ============================================================
# PDMS MAIL - CHUNKED HTML TO PDF CONVERSION
# ============================================================
# 1. Read original HTML
# 2. Extract body content
# 3. Split at mail notice boundaries
# 4. Generate valid HTML chunks
# 5. Convert each chunk to PDF
# 6. Validate each PDF using qpdf
# 7. Skip failed or damaged chunks
# 8. Merge valid PDFs in original order
# 9. Generate a failure report
# ============================================================

$ErrorActionPreference = "Stop"

# ============================================================
# CONFIGURATION
# ============================================================

$exe = "C:\Users\284904\source\repos\ohpnm-src-p3\PDMS\ProviderDataManagementSystemService\WkHtmlToPdf\wkhtmltopdf.exe"

$qpdf = "C:\Program Files\qpdf\bin\qpdf.exe"

$html = "C:\Users\284904\source\repos\OHPNM_MAIL_20261214.html"

$baseFolder = "C:\Users\284904\source\repos"

$finalPdf = Join-Path $baseFolder "OHPNM_MAIL_20261214.pdf"

# Number of mail notices per chunk
$chunkSize = 10

# Maximum conversion time per chunk (seconds)
$timeoutSeconds = 180

# Create a unique folder for each execution
$runId = Get-Date -Format "yyyyMMdd_HHmmss_fff"

$outputFolder = Join-Path $baseFolder "MailPdfChunks_$runId"

$report = Join-Path $outputFolder "FailedChunks.csv"

# ============================================================
# VALIDATION
# ============================================================

if (!(Test-Path -LiteralPath $exe -PathType Leaf)) {
    throw "wkhtmltopdf.exe not found: $exe"
}

if (!(Test-Path -LiteralPath $qpdf -PathType Leaf)) {
    throw "qpdf.exe not found: $qpdf"
}

if (!(Test-Path -LiteralPath $html -PathType Leaf)) {
    throw "HTML file not found: $html"
}

if ($chunkSize -lt 1) {
    throw "Chunk size must be greater than zero."
}

if ($timeoutSeconds -lt 1) {
    throw "Timeout must be greater than zero."
}

if (Test-Path -LiteralPath $finalPdf) {
    throw "Final PDF already exists: $finalPdf"
}

# ============================================================
# CREATE CHUNK FOLDER IF NOT EXISTS
# ============================================================

if (!(Test-Path -LiteralPath $outputFolder -PathType Container)) {

    New-Item `
        -ItemType Directory `
        -Path $outputFolder `
        -Force `
        -ErrorAction Stop | Out-Null

    Write-Host "Chunk folder created: $outputFolder"

}
else {

    Write-Host "Chunk folder already exists: $outputFolder"

}

# ============================================================
# INITIALIZATION
# ============================================================

$startTime = Get-Date

$validFiles = [System.Collections.Generic.List[string]]::new()

$failedChunks = [System.Collections.Generic.List[object]]::new()

Write-Host ""
Write-Host "=========================================="
Write-Host "PDMS MAIL HTML TO PDF CONVERSION"
Write-Host "=========================================="

$file = Get-Item -LiteralPath $html

Write-Host "HTML File     : $($file.Name)"
Write-Host "HTML Size MB  : $([math]::Round($file.Length / 1MB, 2))"
Write-Host "Output Folder : $outputFolder"
Write-Host "Chunk Size    : $chunkSize"
Write-Host "Timeout       : $timeoutSeconds seconds"

# ============================================================
# READ ORIGINAL HTML
# ============================================================

$content = [System.IO.File]::ReadAllText($html)

if ([string]::IsNullOrWhiteSpace($content)) {
    throw "HTML file is empty."
}

# ============================================================
# EXTRACT BODY CONTENT
# ============================================================

Write-Host ""
Write-Host "Extracting original HTML body..."

# Preserve original head content if present
$headMatch = [regex]::Match(
    $content,
    '(?is)<head\b[^>]*>(.*?)</head>'
)

$headContent = ""

if ($headMatch.Success) {
    $headContent = $headMatch.Groups[1].Value
}

# Extract content between body tags
$bodyMatch = [regex]::Match(
    $content,
    '(?is)<body\b[^>]*>(.*?)</body>'
)

if ($bodyMatch.Success) {

    $bodyContent = $bodyMatch.Groups[1].Value

}
else {

    # Original PDMS HTML may consist only of
    # concatenated mail bodies without a wrapper.

    Write-Host "No body wrapper found. Using original content."

    $bodyContent = $content

    # Remove document-level wrappers if present
    $bodyContent = [regex]::Replace(
        $bodyContent,
        '(?is)<!DOCTYPE[^>]*>',
        ''
    )

    $bodyContent = [regex]::Replace(
        $bodyContent,
        '(?is)</?(?:html|head|body)\b[^>]*>',
        ''
    )
}

if ([string]::IsNullOrWhiteSpace($bodyContent)) {
    throw "No mail content found inside HTML."
}

# ============================================================
# SPLIT MAIL NOTICES
# ============================================================

Write-Host "Splitting mail notices..."

# Match the specific separator generated by MailInterface.
# Do not split on page breaks inside individual notices.

$pageBreakPattern = "(?i)<div\s+style\s*=\s*['""]\s*page-break-before\s*:\s*always\s*;?\s*['""]\s*>\s*</div>"

$separator = "<div style='page-break-before:always;'></div>"

$records = @(
    [regex]::Split(
        $bodyContent,
        $pageBreakPattern
    ) | Where-Object {
        -not [string]::IsNullOrWhiteSpace($_)
    }
)

$totalRecords = $records.Count

if ($totalRecords -eq 0) {
    throw "No mail records found."
}

$totalChunks = [int][math]::Ceiling(
    $totalRecords / $chunkSize
)

Write-Host ""
Write-Host "=========================================="
Write-Host "HTML ANALYSIS"
Write-Host "=========================================="
Write-Host "Total Mail Segments : $totalRecords"
Write-Host "Records Per Chunk   : $chunkSize"
Write-Host "Expected Chunks     : $totalChunks"
Write-Host "=========================================="

# ============================================================
# PROCESS CHUNKS
# ============================================================

$chunkNumber = 0

for ($i = 0; $i -lt $totalRecords; $i += $chunkSize) {

    $chunkNumber++

    $end = [Math]::Min(
        $i + $chunkSize,
        $totalRecords
    )

    $chunkRecords = @(
        $records[$i..($end - 1)]
    )

    $recordCount = $end - $i

    $chunkName = "MailChunk_{0:D4}" -f $chunkNumber

    $chunkHtml = Join-Path $outputFolder "$chunkName.html"

    $chunkPdf = Join-Path $outputFolder "$chunkName.pdf"

    $errorFile = Join-Path $outputFolder "${chunkName}_stderr.log"

    $outputLog = Join-Path $outputFolder "${chunkName}_stdout.log"

    $validationLog = Join-Path $outputFolder "${chunkName}_validation.log"

    $chunkStart = Get-Date

    Write-Host ""
    Write-Host "=========================================="
    Write-Host "PROCESSING CHUNK $chunkNumber / $totalChunks"
    Write-Host "=========================================="

    try {

        # ====================================================
        # BUILD CHUNK CONTENT
        # ====================================================

        $chunkContent = $chunkRecords -join $separator

        # ====================================================
        # GENERATE COMPLETE HTML DOCUMENT
        # ====================================================

        # Every chunk receives its own document wrapper.
        # Preserve original notice HTML, inline styles,
        # Base64 images, and hidden mailing metadata.

        $chunkDocument = @"
<!DOCTYPE html>
<html>
<head>
<meta charset="utf-8">
$headContent
</head>
<body>
$chunkContent
</body>
</html>
"@

        [System.IO.File]::WriteAllText(
            $chunkHtml,
            $chunkDocument,
            [System.Text.UTF8Encoding]::new($false)
        )

        $chunkFile = Get-Item -LiteralPath $chunkHtml

        Write-Host "Records      : $recordCount"
        Write-Host "Record Range : $($i + 1) - $end"
        Write-Host "HTML Size MB : $([math]::Round($chunkFile.Length / 1MB, 2))"

        # ====================================================
        # CONVERT HTML TO PDF
        # ====================================================

        Write-Host "Starting wkhtmltopdf..."

        $arguments = @(
            "--page-size",
            "Letter",
            "--margin-top",
            "3",
            "--disable-javascript",
            "--stop-slow-scripts",
            "`"$chunkHtml`"",
            "`"$chunkPdf`""
        )

        $process = $null

        try {

            $process = Start-Process `
                -FilePath $exe `
                -ArgumentList $arguments `
                -PassThru `
                -NoNewWindow `
                -RedirectStandardError $errorFile `
                -RedirectStandardOutput $outputLog

            $completed = $process.WaitForExit(
                $timeoutSeconds * 1000
            )

            if (!$completed) {

                try {
                    $process.Kill()
                    $process.WaitForExit()
                }
                catch {
                    Write-Warning "Unable to terminate timed-out process: $($_.Exception.Message)"
                }

                throw "Conversion exceeded $timeoutSeconds seconds."
            }

            $exitCode = $process.ExitCode

            if ($exitCode -ne 0) {

                $details = ""

                if (Test-Path -LiteralPath $errorFile) {
                    $details = Get-Content $errorFile -Raw
                }

                throw "wkhtmltopdf exit code $exitCode. $details"
            }

        }
        finally {

            if ($null -ne $process) {
                $process.Dispose()
            }

        }

        # ====================================================
        # VERIFY GENERATED PDF
        # ====================================================

        if (!(Test-Path -LiteralPath $chunkPdf)) {
            throw "PDF file was not generated."
        }

        $generatedPdf = Get-Item -LiteralPath $chunkPdf

        if ($generatedPdf.Length -eq 0) {
            throw "Generated PDF is empty."
        }

        # ====================================================
        # VALIDATE PDF WITH QPDF
        # ====================================================

        Write-Host "Validating PDF structure..."

        # Capture qpdf diagnostics without treating stderr
        # text itself as a terminating PowerShell error.

        $previousErrorPreference = $ErrorActionPreference

        try {

            $ErrorActionPreference = "Continue"

            $validationOutput = @(
                & $qpdf --check $chunkPdf 2>&1 |
                    ForEach-Object { $_.ToString() }
            )

            $validationExitCode = $LASTEXITCODE

        }
        finally {

            $ErrorActionPreference = $previousErrorPreference

        }

        $validationOutput |
            Set-Content -Path $validationLog -Encoding UTF8

        if ($validationExitCode -ne 0) {

            throw "PDF validation failed. qpdf exit code $validationExitCode. See $validationLog"
        }

        # ====================================================
        # SUCCESS
        # ====================================================

        $validFiles.Add($chunkPdf)

        $duration = (Get-Date) - $chunkStart

        Write-Host ""
        Write-Host "STATUS   : SUCCESS" -ForegroundColor Green
        Write-Host "Duration : $([math]::Round($duration.TotalSeconds, 2)) seconds"
        Write-Host "PDF MB   : $([math]::Round($generatedPdf.Length / 1MB, 2))"

    }
    catch {

        # ====================================================
        # FAILED OR DAMAGED CHUNK
        # ====================================================

        $errorMessage = $_.Exception.Message

        Write-Host ""
        Write-Host "STATUS : SKIPPED" -ForegroundColor Yellow
        Write-Host "REASON : $errorMessage" -ForegroundColor Yellow

        $failedChunks.Add([PSCustomObject]@{

            ChunkNumber = $chunkNumber

            FileName = "$chunkName.pdf"

            HtmlFile = $chunkHtml

            PdfFile = $chunkPdf

            StartRecord = $i + 1

            EndRecord = $end

            RecordCount = $recordCount

            Error = $errorMessage

        })

        # Continue with the next chunk
        continue
    }
}

# ============================================================
# CONVERSION SUMMARY
# ============================================================

Write-Host ""
Write-Host "=========================================="
Write-Host "CONVERSION SUMMARY"
Write-Host "=========================================="

Write-Host "Total Chunks   : $totalChunks"
Write-Host "Valid Chunks   : $($validFiles.Count)"
Write-Host "Skipped Chunks : $($failedChunks.Count)"

# ============================================================
# EXPORT FAILED CHUNKS REPORT
# ============================================================

if ($failedChunks.Count -gt 0) {

    $failedChunks |
        Export-Csv `
            -Path $report `
            -NoTypeInformation `
            -Encoding UTF8

    Write-Host ""
    Write-Host "Failure Report: $report"

    Write-Host ""
    Write-Host "Skipped Chunks:"

    $failedChunks |
        Select-Object `
            ChunkNumber,
            FileName,
            StartRecord,
            EndRecord,
            Error |
        Format-Table -AutoSize
}

# ============================================================
# CHECK VALID FILES
# ============================================================

if ($validFiles.Count -eq 0) {
    throw "No valid PDF files available for merging."
}

# ============================================================
# MERGE VALID PDF FILES
# ============================================================

Write-Host ""
Write-Host "=========================================="
Write-Host "MERGING VALID PDF FILES"
Write-Host "=========================================="

# Valid files were added sequentially,
# preserving original mail notice order.

$mergeArguments = @(
    "--empty",
    "--pages"
)

$mergeArguments += $validFiles.ToArray()

$mergeArguments += "--"

$mergeArguments += $finalPdf

& $qpdf @mergeArguments

$mergeExitCode = $LASTEXITCODE

if ($mergeExitCode -ne 0) {
    throw "PDF merge failed. Exit code: $mergeExitCode"
}

if (!(Test-Path -LiteralPath $finalPdf)) {
    throw "Combined PDF was not generated."
}

# ============================================================
# VALIDATE FINAL PDF
# ============================================================

Write-Host ""
Write-Host "Validating combined PDF..."

& $qpdf --check $finalPdf

if ($LASTEXITCODE -ne 0) {
    throw "Combined PDF failed validation."
}

# ============================================================
# FINAL SUMMARY
# ============================================================

$endTime = Get-Date

$totalDuration = $endTime - $startTime

$finalFile = Get-Item -LiteralPath $finalPdf

Write-Host ""
Write-Host "=========================================="
Write-Host "PDF CONVERSION COMPLETED"
Write-Host "=========================================="

Write-Host "Original HTML       : $html"
Write-Host "Total Mail Segments : $totalRecords"
Write-Host "Total Chunks        : $totalChunks"
Write-Host "Merged Chunks       : $($validFiles.Count)"
Write-Host "Skipped Chunks      : $($failedChunks.Count)"
Write-Host "Total Duration      : $([math]::Round($totalDuration.TotalMinutes, 2)) minutes"
Write-Host "Final PDF           : $finalPdf"
Write-Host "Final PDF Size MB   : $([math]::Round($finalFile.Length / 1MB, 2))"

if ($failedChunks.Count -gt 0) {

    Write-Host ""
    Write-Host "WARNING: COMBINED PDF IS INCOMPLETE" -ForegroundColor Yellow

    Write-Host "$($failedChunks.Count) chunks were excluded."
    Write-Host "Failure report: $report"
    Write-Host "Recover missing notices before production use."

}
else {

    Write-Host ""
    Write-Host "All chunks converted and merged successfully." -ForegroundColor Green

}

Write-Host "=========================================="