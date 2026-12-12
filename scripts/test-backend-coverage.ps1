#Requires -Version 7.0
[CmdletBinding()]
param([switch] $ReportOnly)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($env:JOELITAIRE_SQL_TEST_CONNECTION)) {
    throw 'Set JOELITAIRE_SQL_TEST_CONNECTION to a SQL Server connection that can create and drop disposable test databases.'
}
$previousSolo = $env:JOELITAIRE_SOLO_TEST_SQL
$previousRace = $env:JOELITAIRE_RACE_TEST_SQL
$env:JOELITAIRE_SOLO_TEST_SQL = $env:JOELITAIRE_SQL_TEST_CONNECTION
$env:JOELITAIRE_RACE_TEST_SQL = $env:JOELITAIRE_SQL_TEST_CONNECTION

$root = Split-Path -Parent $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $results = Join-Path $root ('TestResults/backend-' + [Guid]::NewGuid().ToString('N'))
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Could not restore repository tools.' }
    dotnet build Joelitaire.slnx -c Release -p:Optimize=false
    if ($LASTEXITCODE -ne 0) { throw 'Backend build failed.' }

    $projects = ([xml](Get-Content -LiteralPath Joelitaire.slnx -Raw)).Solution.Folder.Project.Path
    $testProjects = @($projects | Where-Object { $_ -like 'src/Tests/*' })
    if (!$testProjects.Count) { throw 'No backend test projects were found.' }
    $reports = [System.Collections.Generic.List[string]]::new()
    foreach ($project in $testProjects) {
        $name = [IO.Path]::GetFileNameWithoutExtension($project)
        $directory = Join-Path $results $name
        dotnet test $project -c Release --no-build --no-restore --collect 'XPlat Code Coverage' --settings coverage.runsettings --results-directory $directory --logger 'trx;LogFileName=results.trx'
        if ($LASTEXITCODE -ne 0) { throw "Tests failed in $name." }

        $document = ([xml](Get-Content -LiteralPath (Join-Path $directory 'results.trx') -Raw)).TestRun
        if ([int]$document.ResultSummary.Counters.notExecuted -gt 0) {
            throw "A test was skipped in $name during coverage collection."
        }
        $attachment = $document.ResultSummary.CollectorDataEntries.Collector.UriAttachments.UriAttachment.A.href |
            Where-Object { $_ -like '*coverage.cobertura.xml' }
        if (!$attachment) { throw "$name did not attach its coverage report." }
        $deployment = Join-Path $directory $document.TestSettings.Deployment.runDeploymentRoot
        $report = Get-Item -LiteralPath (Join-Path (Join-Path $deployment 'In') $attachment)
        $reports.Add($report.FullName)
    }

    $output = Join-Path $results 'merged'
    dotnet reportgenerator "-reports:$($reports -join ';')" "-targetdir:$output" '-reporttypes:Cobertura;TextSummary;Html'
    if ($LASTEXITCODE -ne 0) { throw 'Coverage merge failed.' }

    $coverage = ([xml](Get-Content -LiteralPath (Join-Path $output 'Cobertura.xml') -Raw)).coverage
    # These projects contain interfaces, constants, or generated record members only.
    $declarationsOnly = @('Joelitaire.Foundations.Eventing.Abstractions', 'Joelitaire.Foundations.Shared')
    $expected = $projects | Where-Object {
        $_ -match '^src/(Foundations|Modules|Host)/' -and $_ -notlike '*/Joelitaire.Migrations.SqlServer/*'
    } | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_) } |
        Where-Object { $_ -notin $declarationsOnly }
    $missing = @($expected | Where-Object { $_ -notin $coverage.packages.package.name })
    if ($missing.Count) { throw "No coverage was collected for: $($missing -join ', ')." }

    $assessed = [int]$coverage.'lines-valid'
    $covered = [int]$coverage.'lines-covered'
    if (!$assessed) { throw 'Coverage report contains no executable lines.' }

    $percentage = 100.0 * $covered / $assessed
    'Backend line coverage {0:N2}% ({1}/{2}). Report: {3}' -f $percentage, $covered, $assessed, $output
    if (!$ReportOnly -and $covered * 100L -lt $assessed * 95L) {
        throw 'Coverage is below the required 95% backend line coverage.'
    }
}
finally {
    $env:JOELITAIRE_SOLO_TEST_SQL = $previousSolo
    $env:JOELITAIRE_RACE_TEST_SQL = $previousRace
    Pop-Location
}
