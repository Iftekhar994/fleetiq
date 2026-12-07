# Developer-operated only. Codex must not execute this procedure.
[CmdletBinding()]
param(
    [ValidateSet('Test', 'Development')][string]$Target = 'Test',
    [switch]$TestSuitePassed,
    [switch]$DevelopmentAuthorized,
    [string]$PsqlPath = 'C:\Program Files\PostgreSQL\18\bin\psql.exe'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($Target -eq 'Development' -and (!$TestSuitePassed -or !$DevelopmentAuthorized)) {
    throw 'Development requires passing test migration/integration evidence and explicit developer authorization. Supply both declaration switches only after those conditions are satisfied.'
}
$repository = Split-Path -Parent $PSScriptRoot
$database = if ($Target -eq 'Test') { 'fleetiq_test' } else { 'fleetiq_dev' }
$login = if ($Target -eq 'Test') { 'fleetiq_test_user' } else { 'fleetiq_dev_user' }
$migration = '20261207005216_InitialIdentity'
$dotnet = (Get-Command dotnet -CommandType Application).Source
if (!(Test-Path -LiteralPath $PsqlPath -PathType Leaf)) { throw 'Supply the installed PostgreSQL 18 psql.exe path with -PsqlPath.' }

function Invoke-PrivateChild {
    param([string]$Executable, [string]$Arguments, [string]$InputSql = '')
    $start = New-Object System.Diagnostics.ProcessStartInfo
    $start.FileName = $Executable
    $start.Arguments = $Arguments # Fixed arguments only; credentials are never arguments.
    $start.WorkingDirectory = $repository
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.RedirectStandardInput = $true
    # Allowlist platform paths; discard inherited connection, hosting-startup, EF and PG settings.
    $start.EnvironmentVariables.Clear()
    foreach ($key in @('SystemRoot','WINDIR','PATH','TEMP','TMP','USERPROFILE','APPDATA','LOCALAPPDATA',
                       'ProgramFiles','ProgramFiles(x86)','ProgramW6432','DOTNET_ROOT','DOTNET_ROOT_X64')) {
        $value = [Environment]::GetEnvironmentVariable($key, 'Process')
        if ($null -ne $value) { $start.EnvironmentVariables[$key] = $value }
    }
    $start.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Production'
    $start.EnvironmentVariables['ASPNETCORE_ENVIRONMENT'] = 'Production'
    $start.EnvironmentVariables['ConnectionStrings__FleetIQ'] = $connection.ConnectionString
    $start.EnvironmentVariables['PGPASSWORD'] = $plainPassword
    $start.EnvironmentVariables['PGOPTIONS'] = '-c search_path=public'
    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $start
    try {
        $null = $process.Start()
        $outputTask = $process.StandardOutput.ReadToEndAsync()
        $errorTask = $process.StandardError.ReadToEndAsync()
        if ($InputSql) { $process.StandardInput.WriteLine($InputSql) }
        $process.StandardInput.Close()
        $process.WaitForExit()
        $output = $outputTask.GetAwaiter().GetResult()
        $null = $errorTask.GetAwaiter().GetResult() # Never disclose underlying credential-bearing diagnostics.
        if ($process.ExitCode -ne 0) { throw 'A private migration/verification command failed; execution stopped. Inspect service availability and restricted permissions locally without publishing credentials.' }
        return $output.Trim()
    } finally {
        $process.Dispose()
        $start.EnvironmentVariables.Clear()
    }
}

$securePassword = Read-Host "Password for $login on localhost:5432/$database" -AsSecureString
$plainPassword = $null
$connection = $null
try {
    $plainPassword = ([System.Net.NetworkCredential]::new('', $securePassword)).Password
    if ([string]::IsNullOrWhiteSpace($plainPassword)) { throw 'A non-empty restricted-login password is required.' }
    # Generic builder quotes special characters safely without requiring Npgsql in PowerShell itself.
    $connection = New-Object System.Data.Common.DbConnectionStringBuilder
    $connection['Host'] = 'localhost'
    $connection['Port'] = 5432
    $connection['Database'] = $database
    $connection['Username'] = $login
    $connection['Password'] = $plainPassword
    $connection['Timeout'] = 5
    $connection['Command Timeout'] = 30
    $connection['Include Error Detail'] = $false
    $connection['Options'] = '-c search_path=public'
    $psqlArguments = "-X --no-password --host=localhost --port=5432 --dbname=$database --username=$login --set=ON_ERROR_STOP=1 --tuples-only --no-align --quiet"
    $guardSql = "SELECT current_database()='$database' AND session_user='$login' AND current_user='$login'"
    if ($Target -eq 'Test') { $guardSql += " AND NOT has_database_privilege(current_user,'fleetiq_dev','CONNECT')" }
    $guardSql += ';'
    if ((Invoke-PrivateChild $PsqlPath $psqlArguments $guardSql) -ne 't') { throw 'Database/login/isolation guard failed; migration was not attempted.' }

    # Prevent a targeted update from rolling back an unexpected later migration.
    $historyMissing = Invoke-PrivateChild $PsqlPath $psqlArguments "SELECT to_regclass('public.`"__EFMigrationsHistory`"') IS NULL;"
    if ($historyMissing -eq 'f') {
        $unexpected = Invoke-PrivateChild $PsqlPath $psqlArguments "SELECT NOT EXISTS (SELECT 1 FROM `"__EFMigrationsHistory`" WHERE `"MigrationId`" <> '$migration');"
        if ($unexpected -ne 't') { throw 'Unexpected migration history; stop for review before updating.' }
    } elseif ($historyMissing -ne 't') { throw 'Migration history preflight did not return the expected result.' }

    $efArguments = "ef database update $migration --no-build --project src/FleetIQ.Infrastructure --startup-project src/FleetIQ.Web --context FleetIQDbContext"
    $null = Invoke-PrivateChild $dotnet $efArguments
    if ((Invoke-PrivateChild $PsqlPath $psqlArguments $guardSql) -ne 't') { throw 'Post-application identity verification failed.' }
    $historySql = "SELECT count(*)=1 AND bool_and(`"MigrationId`"='$migration' AND `"ProductVersion`"='10.0.15') FROM `"__EFMigrationsHistory`";"
    if ((Invoke-PrivateChild $PsqlPath $psqlArguments $historySql) -ne 't') { throw 'Expected migration history was not verified.' }
    Write-Output "Verified $migration on localhost:5432/$database as $login."
} finally {
    if ($null -ne $connection) { $connection.Clear() }
    $plainPassword = $null
    $securePassword.Dispose()
    # Parent environment is never changed. Child-only configuration is discarded on process exit.
}
