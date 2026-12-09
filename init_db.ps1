param(
    [string]$Server = "localhost\SQLEXPRESS01",
    [string]$Database = "VisDb"
)

$ErrorActionPreference = "Stop"

$visDir = Join-Path $PSScriptRoot "VIS Projekt"
$createSqlPath = Join-Path $visDir "create_mssql.sql"
$seedSqlPath = Join-Path $visDir "seed_mssql.sql"
$sourceJsonPath = Join-Path $visDir "SRC\App\data.json"
$appBinDir = Join-Path $visDir "SRC\App\bin"

if (-not (Test-Path $createSqlPath)) { throw "Nenalezen soubor: $createSqlPath" }
if (-not (Test-Path $seedSqlPath)) { throw "Nenalezen soubor: $seedSqlPath" }
if (-not (Test-Path $sourceJsonPath)) { throw "Nenalezen soubor: $sourceJsonPath" }

function Invoke-SqlBatches {
    param(
        [System.Data.SqlClient.SqlConnection]$Connection,
        [string]$SqlText
    )

    $batches = [System.Text.RegularExpressions.Regex]::Split(
        $SqlText,
        "(?im)^\s*GO\s*$"
    )

    foreach ($batch in $batches) {
        $trimmed = $batch.Trim()
        if ($trimmed.Length -eq 0) { continue }
        $cmd = $Connection.CreateCommand()
        $cmd.CommandText = $trimmed
        $null = $cmd.ExecuteNonQuery()
    }
}

$masterConnStr = "Data Source=$Server;Initial Catalog=master;Integrated Security=True;TrustServerCertificate=True"
$dbConnStr = "Data Source=$Server;Initial Catalog=$Database;Integrated Security=True;TrustServerCertificate=True"

Write-Host "Vytvarim databazi [$Database] na $Server..."
$masterConn = New-Object System.Data.SqlClient.SqlConnection $masterConnStr
$masterConn.Open()
try {
    $recreateSql = @"
IF DB_ID(N'$Database') IS NOT NULL
BEGIN
    ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$Database];
END
CREATE DATABASE [$Database];
"@
    Invoke-SqlBatches -Connection $masterConn -SqlText $recreateSql
}
finally {
    $masterConn.Close()
}

$createSql = [System.IO.File]::ReadAllText($createSqlPath, [System.Text.Encoding]::UTF8)
$seedSql = [System.IO.File]::ReadAllText($seedSqlPath, [System.Text.Encoding]::UTF8)
$seedSql = $seedSql -replace "(?im)^\s*USE\s+VisDb\s*;\s*$", "USE [$Database];"

Write-Host "Spoustim create_mssql.sql a seed_mssql.sql..."
$dbConn = New-Object System.Data.SqlClient.SqlConnection $dbConnStr
$dbConn.Open()
try {
    Invoke-SqlBatches -Connection $dbConn -SqlText $createSql
    Invoke-SqlBatches -Connection $dbConn -SqlText $seedSql
}
finally {
    $dbConn.Close()
}

# Obnovi data.json i v pripadnych jiz sestavenych vystupech aplikace
if (Test-Path $appBinDir) {
    Get-ChildItem -Path $appBinDir -Filter "data.json" -Recurse | ForEach-Object {
        Copy-Item -Path $sourceJsonPath -Destination $_.FullName -Force
    }
}

Write-Host "Hotovo."
Write-Host "  SQL databaze: $Server / $Database"
Write-Host "  JSON data:    $sourceJsonPath"
Write-Host "  Ucty:         admin/admin, user/user"
