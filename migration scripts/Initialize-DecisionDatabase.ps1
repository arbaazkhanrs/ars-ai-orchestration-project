#requires -Version 5.1
[CmdletBinding()]
param(
    [ValidateNotNullOrEmpty()]
    [string]$ServerInstance = '(localdb)\MSSQLLocalDB',
    [ValidateLength(1, 128)]
    [string]$Database = 'AIDecisionOrchestrator'
)

$ErrorActionPreference = 'Stop'
if ($Database -in 'master', 'model', 'msdb', 'tempdb') {
    throw 'Choose a dedicated application database.'
}

$settings = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$settings['Data Source'] = $ServerInstance
$settings['Initial Catalog'] = 'master'
$settings['Integrated Security'] = $true
$settings['TrustServerCertificate'] = $true
$settings['Connect Timeout'] = 12
$connection = New-Object System.Data.SqlClient.SqlConnection($settings.ConnectionString)

try {
    $connection.Open()
    $command = $connection.CreateCommand()
    try {
        $command.CommandText = @'
IF DB_ID(@database) IS NULL
BEGIN
    DECLARE @sql nvarchar(300) = N'CREATE DATABASE ' + QUOTENAME(@database);
    EXEC sys.sp_executesql @sql;
END;
'@
        $parameter = $command.Parameters.Add('@database', [System.Data.SqlDbType]::NVarChar, 128)
        $parameter.Value = $Database
        [void]$command.ExecuteNonQuery()
        $command.Parameters.Clear()
        $connection.ChangeDatabase($Database)

        foreach ($file in '001-create-decision-runs.sql', '002-verify-decision-runs.sql') {
            $sql = [IO.File]::ReadAllText((Join-Path $PSScriptRoot $file))
            foreach ($batch in ($sql -split '(?im)^[ \t]*GO[ \t]*\r?$')) {
                if ([string]::IsNullOrWhiteSpace($batch)) { continue }
                $command.CommandText = $batch
                [void]$command.ExecuteNonQuery()
            }
            Write-Host "Applied $file"
        }
    } finally {
        $command.Dispose()
    }
} catch {
    throw ("Unable to initialize $Database on $ServerInstance. {0}" -f $_.Exception.GetBaseException().Message)
} finally {
    $connection.Dispose()
}

$settings['Initial Catalog'] = $Database
$env:ConnectionStrings__DecisionHistory = $settings.ConnectionString
Write-Host "Database '$Database' is ready on '$ServerInstance'. Start Aspire from this terminal."
