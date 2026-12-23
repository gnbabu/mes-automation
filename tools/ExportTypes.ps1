param(
    [string]$Server = "Uoradmmsql03OHP",
    [string]$Database = "DisposableDev",
    [string]$OutputPath = "C:\SQLRepository\Types",
    [string]$ListPath = "C:\SQLRepository\02_TypeScripts.txt"
)

$ErrorActionPreference = "Stop"

if (!(Test-Path $OutputPath)) {
    New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null
}

$connectionString = "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True;"

$connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)

function Get-SqlDataType {
    param($row)

    $type = [string]$row["DataType"]
    $length = [int]$row["MaxLength"]
    $precision = [int]$row["PrecisionValue"]
    $scale = [int]$row["ScaleValue"]

    $result = "[$type]"

    if ($type -in @("varchar", "char", "binary", "varbinary")) {
        $size = if ($length -eq -1) { "MAX" } else { $length }
        $result += "($size)"
    }
    elseif ($type -in @("nvarchar", "nchar")) {
        $size = if ($length -eq -1) { "MAX" } else { $length / 2 }
        $result += "($size)"
    }
    elseif ($type -in @("decimal", "numeric")) {
        $result += "($precision,$scale)"
    }
    elseif ($type -in @("datetime2", "datetimeoffset", "time")) {
        $result += "($scale)"
    }

    return $result
}

try {
    $connection.Open()

    # --------------------------------------------------------
    # GET ALL USER-DEFINED TABLE TYPES
    # --------------------------------------------------------

    $typesQuery = @"
SELECT
    tt.type_table_object_id AS ObjectId,
    s.name AS SchemaName,
    tt.name AS TypeName
FROM sys.table_types tt
INNER JOIN sys.schemas s
    ON tt.schema_id = s.schema_id
WHERE s.name = 'aut'
ORDER BY tt.name;
"@

    $command = $connection.CreateCommand()
    $command.CommandText = $typesQuery

    $typesTable = New-Object System.Data.DataTable
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter($command)
    [void]$adapter.Fill($typesTable)

    $fileList = @()

    foreach ($typeRow in $typesTable.Rows) {

        $objectId = [int]$typeRow["ObjectId"]
        $schema = [string]$typeRow["SchemaName"]
        $typeName = [string]$typeRow["TypeName"]

        # ----------------------------------------------------
        # GET TABLE TYPE COLUMNS
        # ----------------------------------------------------

        $columnsQuery = @"
SELECT
    c.name AS ColumnName,
    t.name AS DataType,
    c.max_length AS MaxLength,
    c.precision AS PrecisionValue,
    c.scale AS ScaleValue,
    c.is_nullable AS IsNullable,
    c.is_identity AS IsIdentity
FROM sys.columns c
INNER JOIN sys.types t
    ON c.user_type_id = t.user_type_id
WHERE c.object_id = @ObjectId
ORDER BY c.column_id;
"@

        $columnCommand = $connection.CreateCommand()
        $columnCommand.CommandText = $columnsQuery
        [void]$columnCommand.Parameters.AddWithValue("@ObjectId", $objectId)

        $columnsTable = New-Object System.Data.DataTable
        $columnAdapter = New-Object System.Data.SqlClient.SqlDataAdapter($columnCommand)
        [void]$columnAdapter.Fill($columnsTable)

        $definitions = @()

        foreach ($column in $columnsTable.Rows) {

            $columnName = [string]$column["ColumnName"]
            $dataType = Get-SqlDataType $column

            $nullable = if ([bool]$column["IsNullable"]) {
                "NULL"
            }
            else {
                "NOT NULL"
            }

            $identity = if ([bool]$column["IsIdentity"]) {
                " IDENTITY(1,1)"
            }
            else {
                ""
            }

            $definitions += "    [$columnName] $dataType$identity $nullable"
        }

        # ----------------------------------------------------
        # GET PRIMARY KEY
        # ----------------------------------------------------

        $pkQuery = @"
SELECT
    c.name AS ColumnName,
    ic.is_descending_key AS IsDescending
FROM sys.key_constraints kc
INNER JOIN sys.index_columns ic
    ON kc.parent_object_id = ic.object_id
    AND kc.unique_index_id = ic.index_id
INNER JOIN sys.columns c
    ON ic.object_id = c.object_id
    AND ic.column_id = c.column_id
WHERE kc.parent_object_id = @ObjectId
  AND kc.type = 'PK'
ORDER BY ic.key_ordinal;
"@

        $pkCommand = $connection.CreateCommand()
        $pkCommand.CommandText = $pkQuery
        [void]$pkCommand.Parameters.AddWithValue("@ObjectId", $objectId)

        $pkTable = New-Object System.Data.DataTable
        $pkAdapter = New-Object System.Data.SqlClient.SqlDataAdapter($pkCommand)
        [void]$pkAdapter.Fill($pkTable)

        if ($pkTable.Rows.Count -gt 0) {

            $pkColumns = @()

            foreach ($pk in $pkTable.Rows) {

                $direction = if ([bool]$pk["IsDescending"]) {
                    "DESC"
                }
                else {
                    "ASC"
                }

                $pkColumns += "[$($pk["ColumnName"])] $direction"
            }

            $definitions += "    PRIMARY KEY ($($pkColumns -join ', '))"
        }

        # ----------------------------------------------------
        # GENERATE CREATE TYPE SCRIPT
        # ----------------------------------------------------

        $definitionText = $definitions -join ",`r`n"

        $script = @"
IF TYPE_ID(N'[$schema].[$typeName]') IS NULL
BEGIN
    EXEC(N'
        CREATE TYPE [$schema].[$typeName] AS TABLE
        (
$definitionText
        )
    ');
END;
GO
"@

        $fileName = "$schema.$typeName.sql"
        $filePath = Join-Path $OutputPath $fileName

        [System.IO.File]::WriteAllText(
            $filePath,
            $script,
            [System.Text.UTF8Encoding]::new($true)
        )

        $fileList += $fileName

        Write-Host "Exported: $fileName" -ForegroundColor Green
    }

    # --------------------------------------------------------
    # GENERATE DEPLOYMENT FILE LIST
    # --------------------------------------------------------

    $fileList | Set-Content -Path $ListPath -Encoding UTF8

    Write-Host ""
    Write-Host "Total table types exported: $($fileList.Count)" -ForegroundColor Cyan
    Write-Host "Deployment list: $ListPath"
}
finally {
    $connection.Dispose()
}