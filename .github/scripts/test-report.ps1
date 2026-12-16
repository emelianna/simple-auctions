param([string]$ResultsDir = "results")

$rows = @()
$failures = @()

$dotnetJobs = @(
    @{ Name = "Unit tests";        Folder = "unit-test-results";        File = "unit.trx" },
    @{ Name = "Integration tests"; Folder = "integration-test-results"; File = "integration.trx" }
)

foreach ($job in $dotnetJobs)
{
    $folder = Join-Path $ResultsDir $job.Folder
    $path = Join-Path $folder $job.File

    if (-not (Test-Path $path))
    {
        $rows += "| $($job.Name) | Not run | - | - | - | - |"
        continue
    }
    
    $trx = [xml](Get-Content $path -Raw)
    $c = $trx.TestRun.ResultSummary.Counters
    $other = [int]$c.total - [int]$c.passed - [int]$c.failed

    foreach ($result in ($trx.TestRun.Results.UnitTestResult | Where-Object { $_.outcome -eq "Failed"}))
    {
        $failures += "- **$($job.Name)**: $($result.testName)"
    }

    $coverageFile = Get-ChildItem $folder -Recurse -Filter "coverage.cobertura.xml" | Select-Object -First 1

    $coverage = "-"
    if ($coverageFile)
    {
        $cobertura = [xml](Get-Content $coverageFile.FullName -Raw)
        $rate = [double]$cobertura.coverage.'line-rate'
        $coverage = "{0:N1} %" -f ($rate * 100)
    }

    $rows += "| $($job.Name) | $($c.total) | $($c.passed) | $($c.failed) | $other | $coverage |"
}


$apiDir = Join-Path $ResultsDir "api-test-results"

if (-not (Test-Path $apiDir))
{
    $rows += "| API tests | Not run | - | - | - | - |"
} 
else 
{
    $total = 0
    $failed = 0

    foreach ($file in Get-ChildItem $apiDir -Filter *.xml) 
    {
        $junit = [xml](Get-Content $file.FullName -Raw)

        foreach ($suite in $junit.testsuites.testsuite)
        {
            $total += [int]$suite.tests
            $failed += [int]$suite.failures

            foreach ($case in $suite.testcase)
            {
                if ($case.failure)
                {
                    $failures += "- **$($file.Name)**: $($case.name) - $($case.failure.message)"
                }
            }
        }
    }

    $rows += "| API tests | $total | $($total - $failed) | $failed | 0 | - |"
}


$lines = @(
    "## Test results",
    "",
    "| Job | Total | Passed | Failed | Other | Line coverage |",
    "|---|---|---|---|---|---|"
) + $rows

if ($failures.Count -gt 0)
{
    $lines += @("", "### Failed tests") + $failures
}

$text = $lines -join "`n"

if ($env:GITHUB_STEP_SUMMARY)
{
    Add-Content -Path $env:GITHUB_STEP_SUMMARY -Value $text
}
else
{
    Write-Output $text
}
