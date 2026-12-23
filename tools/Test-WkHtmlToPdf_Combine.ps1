# ==========================================
# SMART PDF MERGER
# Automatically skips damaged PDF files
# ==========================================

$ErrorActionPreference = "Stop"

# CONFIGURATION

$qpdf = "C:\Program Files\qpdf\bin\qpdf.exe"

$folder = "C:\Users\284904\source\repos\MailPdfChunks"

$output = "C:\Users\284904\source\repos\OHPNM_MAIL_20261214.pdf"

$report = "C:\Users\284904\source\repos\DamagedPdfReport.csv"

# VALIDATION

if (!(Test-Path $qpdf)) {
    throw "qpdf.exe not found: $qpdf"
}

if (!(Test-Path $folder)) {
    throw "PDF folder not found: $folder"
}

if (Test-Path $output) {
    throw "Output PDF already exists: $output"
}

# GET PDF CHUNKS

$pdfFiles = @(
    Get-ChildItem $folder -File -Filter "MailChunk_*.pdf" |
    Where-Object {
        $_.Name -match '^MailChunk_\d{4}\.pdf$'
    } |
    Sort-Object Name
)

$validFiles = [System.Collections.Generic.List[string]]::new()

$damagedFiles = [System.Collections.Generic.List[object]]::new()

Write-Host ""
Write-Host "=========================================="
Write-Host "SMART PDF VALIDATION"
Write-Host "=========================================="

Write-Host "Total PDF chunks: $($pdfFiles.Count)"

# VALIDATE EACH PDF

foreach ($file in $pdfFiles) {

    Write-Host "Checking $($file.Name)..." -NoNewline

    $validationOutput = @(
        & $qpdf --check $file.FullName 2>&1 |
            ForEach-Object { $_.ToString() }
    )

    $exitCode = $LASTEXITCODE

    if ($exitCode -eq 0) {

        $validFiles.Add($file.FullName)

        Write-Host " VALID" -ForegroundColor Green

    }
    else {

        Write-Host " SKIPPED (Exit Code: $exitCode)" -ForegroundColor Yellow

        $damagedFiles.Add([PSCustomObject]@{
            FileName = $file.Name
            FilePath = $file.FullName
            SizeKB   = [math]::Round($file.Length / 1KB, 2)
            ExitCode = $exitCode
            Error    = ($validationOutput -join " ")
        })
    }
}

# VALIDATION SUMMARY

Write-Host ""
Write-Host "=========================================="
Write-Host "VALIDATION SUMMARY"
Write-Host "=========================================="

Write-Host "Total PDFs   : $($pdfFiles.Count)"
Write-Host "Valid PDFs   : $($validFiles.Count)"
Write-Host "Skipped PDFs : $($damagedFiles.Count)"

# EXPORT DAMAGED FILE REPORT

if ($damagedFiles.Count -gt 0) {

    $damagedFiles |
        Export-Csv $report -NoTypeInformation -Encoding UTF8

    Write-Host ""
    Write-Host "Damaged PDF report: $report"

    Write-Host ""
    Write-Host "Skipped files:"

    $damagedFiles |
        Select-Object FileName, ExitCode, Error |
        Format-Table -AutoSize
}

# CHECK VALID FILES

if ($validFiles.Count -eq 0) {
    throw "No valid PDF files available for merging."
}

# MERGE VALID PDFS

Write-Host ""
Write-Host "=========================================="
Write-Host "MERGING VALID PDF FILES"
Write-Host "=========================================="

$mergeArguments = @("--empty", "--pages")

$mergeArguments += $validFiles.ToArray()

$mergeArguments += "--"
$mergeArguments += $output

& $qpdf @mergeArguments

$mergeExitCode = $LASTEXITCODE

if ($mergeExitCode -ne 0) {
    throw "PDF merge failed. Exit code: $mergeExitCode"
}

if (!(Test-Path $output)) {
    throw "Combined PDF was not generated."
}

# VALIDATE FINAL PDF

& $qpdf --check $output

if ($LASTEXITCODE -ne 0) {
    throw "Combined PDF failed validation."
}

# FINAL SUMMARY

$finalFile = Get-Item $output

Write-Host ""
Write-Host "=========================================="
Write-Host "PDF MERGE COMPLETED"
Write-Host "=========================================="

Write-Host "Total Chunks    : $($pdfFiles.Count)"
Write-Host "Merged Chunks   : $($validFiles.Count)"
Write-Host "Skipped Chunks  : $($damagedFiles.Count)"
Write-Host "Final PDF       : $output"
Write-Host "Final Size MB   : $([math]::Round($finalFile.Length / 1MB, 2))"

if ($damagedFiles.Count -gt 0) {
    Write-Host ""
    Write-Host "WARNING: Combined PDF is incomplete." -ForegroundColor Yellow
    Write-Host "Some mail records were excluded due to damaged PDFs."
}

Write-Host "=========================================="