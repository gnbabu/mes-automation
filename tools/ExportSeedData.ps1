param(
    [Parameter(Mandatory = $true)]
    [string]$Server,

    [Parameter(Mandatory = $true)]
    [string]$Database,

    [Parameter(Mandatory = $true)]
    [string]$RepoPath
)

$ErrorActionPreference = "Stop"

# ------------------------------------------------------------
# CONFIGURATION
# ------------------------------------------------------------

$SeedTableList = Join-Path $RepoPath "03_SeedTableScripts.txt"
$OutputPath = Join-Path $RepoPath "Seed_Data"
$DeploymentList = Join-Path $RepoPath "09_SeedDataScripts.txt"

$Utf8 = New-Object System.Text.UTF8Encoding($true)

$InvariantCulture = [System.Globalization.CultureInfo]::InvariantCulture

if (!(Test-Path -LiteralPath $SeedTableList)) {
    throw "Seed table list not found: $SeedTableList"
}

if (!(Test-Path -LiteralPath $OutputPath)) {
    New-Item -ItemType Directory -Path $OutputPath -Force |
        Out-Null
}

# ------------------------------------------------------------
# SQL CONNECTION
# ------------------------------------------------------------

$connectionString = "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;"

$connection = New-Object System.Data.SqlClient.SqlConnection(
    $connectionString
)

# ------------------------------------------------------------
# HELPER: EXECUTE SQL QUERY
# ------------------------------------------------------------

function Get-SqlData {

    param(
        [System.Data.SqlClient.SqlConnection]$Connection,
        [string]$Query,
        [int]$ObjectId = 0
    )

    $command = $Connection.CreateCommand()
    $command.CommandText = $Query
    $command.CommandTimeout = 120

    if ($ObjectId -ne 0) {
        [void]$command.Parameters.Add(
            "@ObjectId",
            [System.Data.SqlDbType]::Int
        )

        $command.Parameters["@ObjectId"].Value = $ObjectId
    }

    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter(
        $command
    )

    $table = New-Object System.Data.DataTable

    try {
        [void]$adapter.Fill($table)
    }
    finally {
        $adapter.Dispose()
        $command.Dispose()
    }

    return ,$table
}

# ------------------------------------------------------------
# HELPER: ESCAPE SQL IDENTIFIERS
# ------------------------------------------------------------

function Quote-SqlName {

    param([string]$Name)

    return "[" + $Name.Replace("]", "]]") + "]"
}

# ------------------------------------------------------------
# HELPER: CONVERT VALUES TO SQL LITERALS
# ------------------------------------------------------------

function Convert-ToSqlLiteral {

    param(
        $Value,
        [string]$DataType
    )

    if ($null -eq $Value -or $Value -is [DBNull]) {
        return "NULL"
    }

    $type = $DataType.ToLowerInvariant()

    switch ($type) {

        { $_ -in @(
            "nvarchar", "varchar",
            "nchar", "char",
            "text", "ntext",
            "xml"
        ) } {

            $escaped = ([string]$Value).Replace("'", "''")

            return "N'$escaped'"
        }

        "uniqueidentifier" {

            return "'$Value'"
        }

        "bit" {

            if ([bool]$Value) {
                return "1"
            }

            return "0"
        }

        { $_ -in @(
            "tinyint", "smallint",
            "int", "bigint",
            "decimal", "numeric",
            "money", "smallmoney"
        ) } {

            return [System.Convert]::ToString(
                $Value,
                $InvariantCulture
            )
        }

        { $_ -in @("float", "real") } {

            if ($type -eq "real") {
                return ([single]$Value).ToString(
                    "R",
                    $InvariantCulture
                )
            }

            return ([double]$Value).ToString(
                "R",
                $InvariantCulture
            )
        }

        { $_ -in @(
            "datetime", "datetime2",
            "smalldatetime", "date"
        ) } {

            $date = [datetime]$Value

            return "'$($date.ToString(
                "yyyy-MM-ddTHH:mm:ss.fffffff",
                $InvariantCulture
            ))'"
        }

        "datetimeoffset" {

            $date = [datetimeoffset]$Value

            return "'$($date.ToString(
                "yyyy-MM-ddTHH:mm:ss.fffffffzzz",
                $InvariantCulture
            ))'"
        }

        "time" {

            $time = [timespan]$Value

            return "'$($time.ToString("c", $InvariantCulture))'"
        }

        { $_ -in @("binary", "varbinary", "image") } {

            $bytes = [byte[]]$Value

            return "0x$([System.BitConverter]::ToString($bytes).Replace('-', ''))"
        }

        default {

            throw "Unsupported SQL data type: $DataType"
        }
    }
}

# ------------------------------------------------------------
# MAIN EXPORT
# ------------------------------------------------------------

$ExportedFiles = [System.Collections.Generic.List[string]]::new()

$TotalRows = 0

try {

    $connection.Open()

    Write-Host ""
    Write-Host "Starting seed data export..." -ForegroundColor Cyan
    Write-Host "Server  : $Server"
    Write-Host "Database: $Database"
    Write-Host ""

    $seedTables = @(
        Get-Content -LiteralPath $SeedTableList |
        ForEach-Object { $_.Trim() } |
        Where-Object {
            $_ -ne "" -and !$_.StartsWith("#")
        }
    )

    foreach ($tableEntry in $seedTables) {

        $parts = $tableEntry.Split(".")

        if ($parts.Count -ne 2) {
            throw "Invalid table name: $tableEntry"
        }

        $schema = $parts[0]
        $tableName = $parts[1]

        $quotedTable = "$(Quote-SqlName $schema).$(Quote-SqlName $tableName)"

        # ----------------------------------------------------
        # GET TABLE OBJECT ID
        # ----------------------------------------------------

        $objectIdQuery = @"
SELECT OBJECT_ID(N'$quotedTable', N'U') AS ObjectId;
"@

        $objectResult = Get-SqlData `
            -Connection $connection `
            -Query $objectIdQuery

        if ($objectResult.Rows[0].IsNull("ObjectId")) {
            throw "Table does not exist: $tableEntry"
        }

        $objectId = [int]$objectResult.Rows[0]["ObjectId"]

        # ----------------------------------------------------
        # GET INSERTABLE COLUMNS
        # ----------------------------------------------------

        $columnsQuery = @"
SELECT
    c.name AS ColumnName,
    TYPE_NAME(c.system_type_id) AS DataType,
    c.is_identity AS IsIdentity,
    c.column_id AS ColumnId
FROM sys.columns c
WHERE c.object_id = @ObjectId
  AND c.is_computed = 0
  AND c.system_type_id <> 189
  AND c.generated_always_type = 0
ORDER BY c.column_id;
"@

        $columns = Get-SqlData `
            -Connection $connection `
            -Query $columnsQuery `
            -ObjectId $objectId

        if ($columns.Rows.Count -eq 0) {
            throw "No insertable columns: $tableEntry"
        }

        # ----------------------------------------------------
        # GET PRIMARY KEY COLUMNS
        # ----------------------------------------------------

        $primaryKeyQuery = @"
SELECT
    c.name AS ColumnName
FROM sys.key_constraints kc
INNER JOIN sys.index_columns ic
    ON kc.parent_object_id = ic.object_id
    AND kc.unique_index_id = ic.index_id
INNER JOIN sys.columns c
    ON ic.object_id = c.object_id
    AND ic.column_id = c.column_id
WHERE kc.parent_object_id = @ObjectId
  AND kc.type = 'PK'
  AND ic.key_ordinal > 0
ORDER BY ic.key_ordinal;
"@

        $primaryKeys = Get-SqlData `
            -Connection $connection `
            -Query $primaryKeyQuery `
            -ObjectId $objectId

        if ($primaryKeys.Rows.Count -eq 0) {
            throw "Primary key not found: $tableEntry"
        }

        # ----------------------------------------------------
        # READ SOURCE DATA
        # ----------------------------------------------------

        $columnNames = @(
            foreach ($column in $columns.Rows) {
                Quote-SqlName ([string]$column["ColumnName"])
            }
        )

        $selectColumns = $columnNames -join ", "

        $dataQuery = "SELECT $selectColumns FROM $quotedTable;"

        $data = Get-SqlData `
            -Connection $connection `
            -Query $dataQuery

        $hasIdentity = @(
            $columns.Rows |
            Where-Object { [bool]$_["IsIdentity"] }
        ).Count -gt 0

        # ----------------------------------------------------
        # GENERATE INSERT SCRIPT
        # ----------------------------------------------------

        $scriptLines = [System.Collections.Generic.List[string]]::new()

        $scriptLines.Add("SET NOCOUNT ON;")
        $scriptLines.Add("GO")
        $scriptLines.Add("")

        if ($hasIdentity -and $data.Rows.Count -gt 0) {

            $scriptLines.Add(
                "SET IDENTITY_INSERT $quotedTable ON;"
            )

            $scriptLines.Add("GO")
            $scriptLines.Add("")
        }

        foreach ($row in $data.Rows) {

            $conditions = @()

            foreach ($pk in $primaryKeys.Rows) {

                $pkName = [string]$pk["ColumnName"]

                $columnMetadata = @(
                    $columns.Rows |
                    Where-Object {
                        $_["ColumnName"] -eq $pkName
                    }
                )

                if ($columnMetadata.Count -ne 1) {
                    throw "Primary key column cannot be exported: $tableEntry.$pkName"
                }

                $pkType = [string]$columnMetadata[0]["DataType"]

                $pkValue = Convert-ToSqlLiteral `
                    -Value $row[$pkName] `
                    -DataType $pkType

                $conditions += "$(Quote-SqlName $pkName) = $pkValue"
            }

            $whereClause = $conditions -join " AND "

            $values = @()

            foreach ($column in $columns.Rows) {

                $columnName = [string]$column["ColumnName"]
                $dataType = [string]$column["DataType"]

                $values += Convert-ToSqlLiteral `
                    -Value $row[$columnName] `
                    -DataType $dataType
            }

            $valuesText = $values -join ", "

            $scriptLines.Add(
                "IF NOT EXISTS (SELECT 1 FROM $quotedTable WHERE $whereClause)"
            )

            $scriptLines.Add("BEGIN")

            $scriptLines.Add(
                "    INSERT INTO $quotedTable ($selectColumns)"
            )

            $scriptLines.Add(
                "    VALUES ($valuesText);"
            )

            $scriptLines.Add("END;")
            $scriptLines.Add("")
        }

        if ($hasIdentity -and $data.Rows.Count -gt 0) {

            $scriptLines.Add(
                "SET IDENTITY_INSERT $quotedTable OFF;"
            )

            $scriptLines.Add("GO")
        }

        # ----------------------------------------------------
        # SAVE SQL FILE
        # ----------------------------------------------------

        $fileName = "$schema.$tableName.sql"
        $filePath = Join-Path $OutputPath $fileName

        [System.IO.File]::WriteAllLines(
            $filePath,
            [string[]]$scriptLines.ToArray(),
            $Utf8
        )

        $ExportedFiles.Add($fileName)

        $TotalRows += $data.Rows.Count

        Write-Host (
            "{0,-45} | {1,5} rows | EXPORTED" -f `
            $fileName,
            $data.Rows.Count
        ) -ForegroundColor Green
    }

    # --------------------------------------------------------
    # GENERATE DEPLOYMENT FILE LIST
    # --------------------------------------------------------

    [System.IO.File]::WriteAllLines(
        $DeploymentList,
        [string[]]$ExportedFiles.ToArray(),
        $Utf8
    )

    Write-Host ""
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "SEED DATA EXPORT SUMMARY" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan

    Write-Host "Tables Exported : $($ExportedFiles.Count)"
    Write-Host "Total Rows      : $TotalRows"
    Write-Host "Output Folder   : $OutputPath"
    Write-Host "Deployment List : $DeploymentList"

    Write-Host "========================================" -ForegroundColor Cyan
}
finally {

    $connection.Dispose()
}