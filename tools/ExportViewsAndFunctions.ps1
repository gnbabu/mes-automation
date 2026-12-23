param(
    [string]$Server = "Uoradmmsql03OHP",
    [string]$Database = "DisposableDev",
    [string]$RepoPath = "C:\SQLRepository",
    [string]$Schema = "aut"
)

$ErrorActionPreference = "Stop"

# ------------------------------------------------------------
# CONFIGURATION
# ------------------------------------------------------------

$ViewsPath = Join-Path $RepoPath "Views"
$FunctionsPath = Join-Path $RepoPath "Functions"

$ViewsListPath = Join-Path $RepoPath "03_ViewScripts.txt"
$FunctionsListPath = Join-Path $RepoPath "04_FunctionScripts.txt"

foreach ($path in @($ViewsPath, $FunctionsPath)) {
    if (!(Test-Path -LiteralPath $path)) {
        New-Item -ItemType Directory -Path $path -Force | Out-Null
    }
}

# ------------------------------------------------------------
# SQL CONNECTION
# ------------------------------------------------------------

$connectionString = "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;"

$connection = New-Object System.Data.SqlClient.SqlConnection(
    $connectionString
)

$query = @"
SELECT
    s.name AS SchemaName,
    o.name AS ObjectName,
    o.type AS ObjectType,
    m.definition AS ObjectDefinition,
    m.uses_ansi_nulls AS UsesAnsiNulls,
    m.uses_quoted_identifier AS UsesQuotedIdentifier
FROM sys.objects o
INNER JOIN sys.schemas s
    ON o.schema_id = s.schema_id
INNER JOIN sys.sql_modules m
    ON o.object_id = m.object_id
WHERE s.name = @Schema
  AND o.type IN ('V', 'FN', 'IF', 'TF')
  AND o.is_ms_shipped = 0
ORDER BY
    CASE WHEN o.type = 'V' THEN 0 ELSE 1 END,
    o.name;
"@

try {
    $connection.Open()

    $command = $connection.CreateCommand()
    $command.CommandText = $query
    $command.CommandTimeout = 120

    [void]$command.Parameters.Add(
        "@Schema",
        [System.Data.SqlDbType]::NVarChar,
        128
    )

    $command.Parameters["@Schema"].Value = $Schema

    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter(
        $command
    )

    $dataTable = New-Object System.Data.DataTable

    [void]$adapter.Fill($dataTable)

    $viewFiles = [System.Collections.Generic.List[string]]::new()
    $functionFiles = [System.Collections.Generic.List[string]]::new()

    # --------------------------------------------------------
    # EXPORT OBJECTS
    # --------------------------------------------------------

    foreach ($row in $dataTable.Rows) {

        $schemaName = [string]$row["SchemaName"]
        $objectName = [string]$row["ObjectName"]
        $objectType = [string]$row["ObjectType"]

        if ($row.IsNull("ObjectDefinition")) {
            Write-Warning "Skipping unavailable definition: $schemaName.$objectName"
            continue
        }

        $definition = [string]$row["ObjectDefinition"]

        $ansiNulls = if ([bool]$row["UsesAnsiNulls"]) {
            "ON"
        }
        else {
            "OFF"
        }

        $quotedIdentifier = if ([bool]$row["UsesQuotedIdentifier"]) {
            "ON"
        }
        else {
            "OFF"
        }

        # ----------------------------------------------------
        # DETERMINE OBJECT TYPE
        # ----------------------------------------------------

        if ($objectType -eq "V") {

            $folder = $ViewsPath
            $objectKeyword = "VIEW"
        }
        else {

            $folder = $FunctionsPath
            $objectKeyword = "FUNCTION"
        }

        # ----------------------------------------------------
        # CONVERT CREATE/ALTER TO CREATE OR ALTER
        # ----------------------------------------------------

        $pattern = "(?i)\b(?:CREATE\s+OR\s+ALTER|CREATE|ALTER)\s+$objectKeyword\b"

        $definition = [regex]::Replace(
            $definition,
            $pattern,
            "CREATE OR ALTER $objectKeyword",
            1
        )

        # ----------------------------------------------------
        # GENERATE SQL SCRIPT
        # ----------------------------------------------------

        $script = @"
SET ANSI_NULLS $ansiNulls
GO

SET QUOTED_IDENTIFIER $quotedIdentifier
GO

$definition
GO
"@

        $fileName = "$schemaName.$objectName.sql"
        $filePath = Join-Path $folder $fileName

        [System.IO.File]::WriteAllText(
            $filePath,
            $script,
            [System.Text.UTF8Encoding]::new($true)
        )

        if ($objectType -eq "V") {
            $viewFiles.Add($fileName)
        }
        else {
            $functionFiles.Add($fileName)
        }

        Write-Host "Exported: $fileName" -ForegroundColor Green
    }

    # --------------------------------------------------------
    # GENERATE DEPLOYMENT LISTS
    # --------------------------------------------------------

    $viewFiles |
        Set-Content -LiteralPath $ViewsListPath -Encoding UTF8

    $functionFiles |
        Set-Content -LiteralPath $FunctionsListPath -Encoding UTF8

    Write-Host ""
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "EXPORT SUMMARY" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan

    Write-Host "Views exported    : $($viewFiles.Count)"
    Write-Host "Functions exported: $($functionFiles.Count)"

    Write-Host ""
    Write-Host "Views folder      : $ViewsPath"
    Write-Host "Functions folder  : $FunctionsPath"

    Write-Host "========================================" -ForegroundColor Cyan
}
finally {
    $connection.Dispose()
}