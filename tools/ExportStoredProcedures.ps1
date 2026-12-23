param(
    [string]$Server = "Uoradmmsql03OHP",
    [string]$Database = "DisposableDev",
    [string]$OutputPath = "C:\SQLRepository\Stored_Procedures"
)

$ErrorActionPreference = "Stop"

if (!(Test-Path $OutputPath)) {
    New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
}

$connectionString = "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;"

$query = @"
SELECT
    s.name AS SchemaName,
    p.name AS ProcedureName,
    m.definition AS ProcedureDefinition
FROM sys.procedures p
INNER JOIN sys.schemas s
    ON p.schema_id = s.schema_id
INNER JOIN sys.sql_modules m
    ON p.object_id = m.object_id
WHERE s.name = 'aut'
  AND p.is_ms_shipped = 0
ORDER BY p.name;
"@

$connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)

try {
    $connection.Open()

    $command = $connection.CreateCommand()
    $command.CommandText = $query
    $command.CommandTimeout = 120

    $reader = $command.ExecuteReader()

    $count = 0

    while ($reader.Read()) {

        $schema = $reader["SchemaName"]
        $procedure = $reader["ProcedureName"]

        if ($reader.IsDBNull(2)) {
            Write-Warning "Skipping encrypted procedure: $schema.$procedure"
            continue
        }

        $definition = [string]$reader["ProcedureDefinition"]

        # Convert CREATE/ALTER to CREATE OR ALTER
        $pattern = '(?i)\b(?:CREATE\s+OR\s+ALTER|CREATE|ALTER)\s+(?:PROC|PROCEDURE)\b'

        $definition = [regex]::Replace(
            $definition,
            $pattern,
            "CREATE OR ALTER PROCEDURE",
            1
        )

        $fileName = "$schema.$procedure.sql"
        $filePath = Join-Path $OutputPath $fileName

        $script = @"
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

$definition
GO
"@

        [System.IO.File]::WriteAllText(
            $filePath,
            $script,
            [System.Text.UTF8Encoding]::new($true)
        )

        Write-Host "Exported: $fileName" -ForegroundColor Green

        $count++
    }

    $reader.Close()

    Write-Host ""
    Write-Host "Total stored procedures exported: $count" -ForegroundColor Cyan
    Write-Host "Output directory: $OutputPath"
}
finally {
    if ($null -ne $connection) {
        $connection.Dispose()
    }
}