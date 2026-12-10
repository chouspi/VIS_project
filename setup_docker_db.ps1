param(
    [string]$VolumeName = "vis-mssql-data",
    [string]$ContainerName = "vis-mssql",
    [string]$Password = "VisPassword123!",
    [int]$Port = 1433,
    [string]$Database = "VisDb"
)

$ErrorActionPreference = "Stop"

$visDir = Join-Path $PSScriptRoot "VIS Projekt"
$createSqlPath = Join-Path $visDir "create_mssql.sql"
$seedSqlPath = Join-Path $visDir "seed_mssql.sql"
$appDir = Join-Path $visDir "SRC\App"
$sourceJsonPath = Join-Path $appDir "data.json"
$envPath = Join-Path $appDir ".env"
$appBinDir = Join-Path $appDir "bin"

if (-not (Test-Path $createSqlPath)) { throw "Nenalezen soubor: $createSqlPath" }
if (-not (Test-Path $seedSqlPath)) { throw "Nenalezen soubor: $seedSqlPath" }
if (-not (Test-Path $sourceJsonPath)) { throw "Nenalezen soubor: $sourceJsonPath" }

# Overi, ze bezi Docker
docker info | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "Docker nebezi. Spust nejdriv Docker Desktop (a pripadne nastav Disk image location na D:)."
}

# Spusti nebo zalozi kontejner s SQL Serverem (named volume kvuli NTFS na Windows)
$existing = docker ps -a --filter "name=^/$ContainerName$" --format "{{.Status}}"
if ([string]::IsNullOrWhiteSpace($existing)) {
    Write-Host "Spoustim novy kontejner $ContainerName (volume $VolumeName)..."
    docker run -d --name $ContainerName `
        -e "ACCEPT_EULA=Y" `
        -e "MSSQL_SA_PASSWORD=$Password" `
        -e "MSSQL_PID=Express" `
        -p "${Port}:1433" `
        -v "${VolumeName}:/var/opt/mssql" `
        mcr.microsoft.com/mssql/server:2022-latest | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Nepodarilo se spustit kontejner $ContainerName." }
}
elseif ($existing -notlike "Up*") {
    Write-Host "Startuji zastaveny kontejner $ContainerName..."
    docker start $ContainerName | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Nepodarilo se spustit kontejner $ContainerName." }
}
else {
    Write-Host "Kontejner $ContainerName uz bezi."
}

# Najde sqlcmd uvnitr kontejneru
$sqlcmdPath = "/opt/mssql-tools18/bin/sqlcmd"
$sqlcmdExtra = @("-C")
$prevPref = $ErrorActionPreference
$ErrorActionPreference = "Continue"
docker exec $ContainerName test -x $sqlcmdPath *> $null
if ($LASTEXITCODE -ne 0) {
    $sqlcmdPath = "/opt/mssql-tools/bin/sqlcmd"
    $sqlcmdExtra = @()
}

# Pocka, az SQL Server nastartuje
Write-Host "Cekam na nabehnuti SQL Serveru..."
$ready = $false
for ($i = 0; $i -lt 30; $i++) {
    docker exec $ContainerName $sqlcmdPath -S localhost -U sa -P $Password -l 3 @sqlcmdExtra -Q "SELECT 1" *> $null
    if ($LASTEXITCODE -eq 0) {
        $ready = $true
        break
    }
    Start-Sleep -Seconds 2
}
$ErrorActionPreference = $prevPref
if (-not $ready) {
    Write-Host "Posledni logy kontejneru ${ContainerName}:"
    docker logs --tail 25 $ContainerName
    throw "SQL Server v kontejneru $ContainerName nenabehl v casovem limitu."
}

# Zkopiruje SQL skripty do kontejneru (seed upravi pro zvoleny nazev DB)
$tempSeed = [System.IO.Path]::GetTempFileName()
try {
    $seedText = [System.IO.File]::ReadAllText($seedSqlPath, [System.Text.Encoding]::UTF8)
    $seedText = $seedText -replace "(?im)^\s*USE\s+VisDb\s*;\s*$", "USE [$Database];"
    [System.IO.File]::WriteAllText($tempSeed, $seedText, (New-Object System.Text.UTF8Encoding $false))

    docker cp $createSqlPath "${ContainerName}:/tmp/create_mssql.sql" | Out-Null
    docker cp $tempSeed "${ContainerName}:/tmp/seed_mssql.sql" | Out-Null
}
finally {
    if (Test-Path $tempSeed) { Remove-Item $tempSeed -Force }
}

# Znovu vytvori databazi a spusti create + seed
Write-Host "Vytvarim databazi [$Database] a nahravam data..."
$recreateSql = "IF DB_ID(N'$Database') IS NOT NULL BEGIN ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]; END CREATE DATABASE [$Database];"
docker exec $ContainerName $sqlcmdPath -S localhost -U sa -P $Password @sqlcmdExtra -b -Q $recreateSql
if ($LASTEXITCODE -ne 0) { throw "Chyba pri vytvareni databaze $Database." }

docker exec $ContainerName $sqlcmdPath -S localhost -U sa -P $Password @sqlcmdExtra -b -f 65001 -d $Database -i /tmp/create_mssql.sql
if ($LASTEXITCODE -ne 0) { throw "Chyba pri spousteni create_mssql.sql." }

docker exec $ContainerName $sqlcmdPath -S localhost -U sa -P $Password @sqlcmdExtra -b -f 65001 -d $Database -i /tmp/seed_mssql.sql
if ($LASTEXITCODE -ne 0) { throw "Chyba pri spousteni seed_mssql.sql." }

# Vytvori .env pro aplikaci
$envContent = @"
CONNECTION_TYPE=Json
SQL_CONNECTION_STRING=Data Source=localhost,$Port;Initial Catalog=$Database;User Id=sa;Password=$Password;TrustServerCertificate=True
JSON_FILE_PATH=data.json
"@
[System.IO.File]::WriteAllText($envPath, $envContent, (New-Object System.Text.UTF8Encoding $false))

# Obnovi data.json v pripadnych jiz sestavenych vystupech aplikace
if (Test-Path $appBinDir) {
    Get-ChildItem -Path $appBinDir -Filter "data.json" -Recurse | ForEach-Object {
        Copy-Item -Path $sourceJsonPath -Destination $_.FullName -Force
    }
}

Write-Host ""
Write-Host "Hotovo."
Write-Host "  Kontejner: $ContainerName (volume: $VolumeName)"
Write-Host "  Databaze:  localhost,$Port / $Database (sa)"
Write-Host "  Konfig:    $envPath"
Write-Host "  Ucty:      admin/admin, user/user"
Write-Host ""
Write-Host "Spusteni aplikace s NuGet cache na D: :"
Write-Host '  $env:NUGET_PACKAGES = "D:\nuget-cache"'
Write-Host '  dotnet run --project "VIS Projekt\SRC\App"'
