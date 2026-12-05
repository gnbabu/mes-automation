# cd C:\Users\284904\source\repos\mes-automation\.codeshuttle
# .\build-automation.ps1 `
#      -RepoRoot "C:\Users\284904\source\repos\mes-automation" `
#      -DropLocation "C:\Users\284904\source\repos\mes-automation\package" `
#      -Environment Development `
#      -Configuration Release

param(
    [Parameter(Mandatory = $true)]
    [string]$RepoRoot,

    [Parameter(Mandatory = $true)]
    [string]$DropLocation,

    [string]$Environment = "Development",

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

# ============================================================
# BUILD INFO
# ============================================================

$BuildStamp = Get-Date -Format "yyyyMMdd_HHmmss"

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Automation Portal Build"
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Repository Root : $RepoRoot"
Write-Host "Drop Location   : $DropLocation"
Write-Host "Environment     : $Environment"
Write-Host "Configuration   : $Configuration"
Write-Host "Build Stamp     : $BuildStamp"

# ============================================================
# VALIDATE PATHS
# ============================================================

if (-not (Test-Path $RepoRoot))
{
    throw "Repository root not found: $RepoRoot"
}

if (-not (Test-Path $DropLocation))
{
    New-Item `
        -ItemType Directory `
        -Path $DropLocation `
        -Force | Out-Null
}

# ============================================================
# PROJECT PATHS
# ============================================================

$ApiProject = Join-Path `
    $RepoRoot `
    "api\AutomationAPI.csproj"

$AngularRoot = Join-Path `
    $RepoRoot `
    "portal-ui"

$TestsRoot = Join-Path `
    $RepoRoot `
    "tests"

$DirectoryBuildTargets = Join-Path `
    $TestsRoot `
    "Directory.Build.targets"

$ReleasePackages = Join-Path `
    $TestsRoot `
    "ReleasePackages"

$BulkTestsuitesReadyFile = Join-Path `
    $ReleasePackages `
    "bulk-testsuites.ready.json"

$WorkerProjects = @(
    (Join-Path $RepoRoot "worker\Automation.Cleanup.Worker\Automation.Cleanup.Worker.csproj"),
    (Join-Path $RepoRoot "worker\Automation.Execution.Worker\Automation.Execution.Worker.csproj"),
    (Join-Path $RepoRoot "worker\Automation.Notification.Worker\Automation.Notification.Worker.csproj"),
    (Join-Path $RepoRoot "worker\Automation.TestSuite.Worker\Automation.TestSuite.Worker.csproj"),
    (Join-Path $RepoRoot "worker\Automation.Schedule.Worker\Automation.Schedule.Worker.csproj")
)

# ============================================================
# VALIDATE PROJECT PATHS
# ============================================================

if (-not (Test-Path $ApiProject))
{
    throw "API project not found: $ApiProject"
}

if (-not (Test-Path $AngularRoot))
{
    throw "Angular project not found: $AngularRoot"
}

if (-not (Test-Path $TestsRoot))
{
    throw "Tests folder not found: $TestsRoot"
}

if (-not (Test-Path $DirectoryBuildTargets))
{
    throw "Directory.Build.targets not found: $DirectoryBuildTargets"
}

# ============================================================
# LOCATE TEST SUITE PROJECTS
# ============================================================

$TestSuiteProjects = @(
    Get-ChildItem `
        -Path $TestsRoot `
        -Directory `
        -Filter "TC.*" |
    ForEach-Object {
        Get-ChildItem `
            -Path $_.FullName `
            -Filter "*.csproj" `
            -File |
        Select-Object -First 1
    } |
    Where-Object { $null -ne $_ } |
    Sort-Object FullName
)

if ($TestSuiteProjects.Count -eq 0)
{
    throw "No TC.* TestSuite projects found under: $TestsRoot"
}

# ============================================================
# OUTPUT FOLDERS
# ============================================================

$PublishRoot = Join-Path `
    $DropLocation `
    "$Environment\$BuildStamp"

$ApiOutput = Join-Path `
    $PublishRoot `
    "API"

$WorkersOutput = Join-Path `
    $PublishRoot `
    "Workers"

$AngularOutput = Join-Path `
    $PublishRoot `
    "PortalUI"

$TestsOutput = Join-Path `
    $PublishRoot `
    "Tests"

New-Item `
    -ItemType Directory `
    -Path $ApiOutput `
    -Force | Out-Null

New-Item `
    -ItemType Directory `
    -Path $WorkersOutput `
    -Force | Out-Null

New-Item `
    -ItemType Directory `
    -Path $AngularOutput `
    -Force | Out-Null

New-Item `
    -ItemType Directory `
    -Path $TestsOutput `
    -Force | Out-Null

Write-Host ""
Write-Host "Publish Root : $PublishRoot" -ForegroundColor Green

# ============================================================
# RESTORE
# ============================================================

Write-Host ""
Write-Host "=== RESTORE ===" -ForegroundColor Cyan

$SolutionFile = Get-ChildItem `
    -Path $RepoRoot `
    -Filter *.sln `
    -Recurse `
    | Select-Object -First 1

if ($SolutionFile)
{
    Write-Host "Restoring solution: $($SolutionFile.FullName)"

    dotnet restore $SolutionFile.FullName
}
else
{
    Write-Host "No solution found. Restoring API project."

    dotnet restore $ApiProject
}

if ($LASTEXITCODE -ne 0)
{
    throw "Restore failed."
}

# ============================================================
# PUBLISH API
# ============================================================

Write-Host ""
Write-Host "=== PUBLISH API ===" -ForegroundColor Cyan

dotnet publish `
    $ApiProject `
    -c $Configuration `
    -o $ApiOutput `
    --no-restore `
    --self-contained false

if ($LASTEXITCODE -ne 0)
{
    throw "API publish failed."
}

Write-Host "API published successfully." -ForegroundColor Green

# ============================================================
# PUBLISH WORKERS
# ============================================================

Write-Host ""
Write-Host "=== PUBLISH WORKERS ===" -ForegroundColor Cyan

foreach ($project in $WorkerProjects)
{
    if (-not (Test-Path $project))
    {
        Write-Warning "Worker project not found: $project"
        continue
    }

    $workerName = Split-Path `
        (Split-Path $project -Parent) `
        -Leaf

    $workerOutput = Join-Path `
        $WorkersOutput `
        $workerName

    Write-Host ""
    Write-Host "Publishing $workerName" -ForegroundColor Yellow

    dotnet publish `
        $project `
        -c $Configuration `
        -o $workerOutput `
        --no-restore `
        --self-contained false

    if ($LASTEXITCODE -ne 0)
    {
        throw "$workerName publish failed."
    }

    Write-Host "$workerName published." -ForegroundColor Green
}

# ============================================================
# BUILD ANGULAR
# ============================================================

Write-Host ""
Write-Host "=== BUILD ANGULAR ===" -ForegroundColor Cyan

Push-Location $AngularRoot

try
{
    npm ci

    if ($LASTEXITCODE -ne 0)
    {
        throw "npm ci failed."
    }

    npx ng build --configuration $Environment

    if ($LASTEXITCODE -ne 0)
    {
        throw "Angular build failed."
    }

    # ========================================================
    # LOCATE DIST FOLDER
    # ========================================================

    $AngularDistRoot = Join-Path `
        $AngularRoot `
        "dist"

    if (-not (Test-Path $AngularDistRoot))
    {
        throw "Angular dist root folder not found: $AngularDistRoot"
    }

    $ProjectDistFolder = Get-ChildItem `
        -Path $AngularDistRoot `
        -Directory `
        | Select-Object -First 1

    if (-not $ProjectDistFolder)
    {
        throw "Angular project dist folder not found."
    }

    # Angular's application builder in Angular 17+ places the
    # deployable static files inside the browser subfolder.
    # Older builders place the files directly in the project
    # dist folder. This supports both output formats.

    $BrowserFolder = Join-Path `
        $ProjectDistFolder.FullName `
        "browser"

    if (Test-Path $BrowserFolder)
    {
        $DistFolder = Get-Item $BrowserFolder
    }
    else
    {
        $DistFolder = $ProjectDistFolder
    }

    Write-Host "Angular Dist Folder: $($DistFolder.FullName)"

    Copy-Item `
        -Path "$($DistFolder.FullName)\*" `
        -Destination $AngularOutput `
        -Recurse `
        -Force
}
finally
{
    Pop-Location
}

Write-Host "Angular files copied." -ForegroundColor Green

# ============================================================
# PREPARE TEST SUITE RELEASE PACKAGES
# ============================================================

Write-Host ""
Write-Host "=== PREPARE TEST SUITE RELEASE PACKAGES ===" `
    -ForegroundColor Cyan

if (-not (Test-Path $ReleasePackages))
{
    Write-Host "Creating ReleasePackages folder: $ReleasePackages"

    New-Item `
        -ItemType Directory `
        -Path $ReleasePackages `
        -Force | Out-Null
}

# Remove only previously generated ZIP files.
# Do not remove bulk-testsuites.ready.json because that file
# is manually maintained.

$ExistingZipPackages = @(
    Get-ChildItem `
        -Path $ReleasePackages `
        -Filter "*.zip" `
        -File `
        -ErrorAction SilentlyContinue
)

if ($ExistingZipPackages.Count -gt 0)
{
    Write-Host ""
    Write-Host "Removing existing TestSuite ZIP packages..." `
        -ForegroundColor Yellow

    foreach ($existingZipPackage in $ExistingZipPackages)
    {
        Write-Host "Removing $($existingZipPackage.Name)"

        Remove-Item `
            -Path $existingZipPackage.FullName `
            -Force
    }
}
else
{
    Write-Host "No existing TestSuite ZIP packages found."
}

if (-not (Test-Path $BulkTestsuitesReadyFile))
{
    throw "Manually maintained bulk-testsuites.ready.json not found: $BulkTestsuitesReadyFile"
}

Write-Host "Preserving bulk-testsuites.ready.json." `
    -ForegroundColor Green

# ============================================================
# BUILD TEST SUITE RELEASE PACKAGES
# ============================================================

Write-Host ""
Write-Host "=== BUILD TEST SUITE RELEASE PACKAGES ===" `
    -ForegroundColor Cyan

Write-Host ""
Write-Host "TestSuite projects found: $($TestSuiteProjects.Count)" `
    -ForegroundColor Yellow

foreach ($testProject in $TestSuiteProjects)
{
    $testSuiteProjectName = [System.IO.Path]::GetFileNameWithoutExtension(
        $testProject.Name
    )

    Write-Host ""
    Write-Host "Building TestSuite: $testSuiteProjectName" `
        -ForegroundColor Yellow

    Write-Host "Project           : $($testProject.FullName)"

    # Directory.Build.targets automatically:
    # 1. Builds the TestSuite project.
    # 2. Writes suite-manifest.settings.
    # 3. Runs SuiteManifestGenerator with that settings file.
    # 4. Creates testsuite-manifest.json.
    # 5. Creates ReleasePackages\<AssemblyName>.zip.
    #
    # Restore is allowed here because an individual test project
    # might not be included in the repository solution.

    dotnet build `
        $testProject.FullName `
        -c $Configuration

    if ($LASTEXITCODE -ne 0)
    {
        throw "TestSuite build failed: $testSuiteProjectName"
    }

    Write-Host "$testSuiteProjectName built successfully." `
        -ForegroundColor Green
}

Write-Host ""
Write-Host "TestSuite project builds completed." `
    -ForegroundColor Green

# ============================================================
# VALIDATE GENERATED TEST PACKAGES
# ============================================================

Write-Host ""
Write-Host "=== VALIDATE TEST SUITE RELEASE PACKAGES ===" `
    -ForegroundColor Cyan

if (-not (Test-Path $ReleasePackages))
{
    throw "ReleasePackages folder not found after building TestSuite projects: $ReleasePackages"
}

$ZipPackages = @(
    Get-ChildItem `
        -Path $ReleasePackages `
        -Filter "*.zip" `
        -File `
        | Sort-Object Name
)

if ($ZipPackages.Count -eq 0)
{
    throw "No TestSuite ZIP packages were generated in: $ReleasePackages"
}

if (-not (Test-Path $BulkTestsuitesReadyFile))
{
    throw "bulk-testsuites.ready.json not found: $BulkTestsuitesReadyFile"
}

Write-Host ""
Write-Host "Generated TestSuite packages:" `
    -ForegroundColor Yellow

foreach ($zipPackage in $ZipPackages)
{
    Write-Host "  $($zipPackage.Name)"
}

Write-Host ""
Write-Host "TestSuite ZIP packages found : $($ZipPackages.Count)"
Write-Host "Ready JSON file              : $BulkTestsuitesReadyFile"

# ============================================================
# COPY TEST SUITE RELEASE PACKAGES
# ============================================================

Write-Host ""
Write-Host "=== COPY TEST SUITE RELEASE PACKAGES ===" `
    -ForegroundColor Cyan

foreach ($zipPackage in $ZipPackages)
{
    Write-Host "Copying $($zipPackage.Name)" `
        -ForegroundColor Yellow

    Copy-Item `
        -Path $zipPackage.FullName `
        -Destination $TestsOutput `
        -Force
}

Write-Host "Copying bulk-testsuites.ready.json" `
    -ForegroundColor Yellow

Copy-Item `
    -Path $BulkTestsuitesReadyFile `
    -Destination $TestsOutput `
    -Force

Write-Host ""
Write-Host "TestSuite release packages copied successfully." `
    -ForegroundColor Green

# ============================================================
# SUMMARY
# ============================================================

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "BUILD COMPLETED SUCCESSFULLY"
Write-Host "========================================" -ForegroundColor Green

Write-Host ""
Write-Host "Environment        : $Environment"
Write-Host "Configuration      : $Configuration"
Write-Host "Build Stamp        : $BuildStamp"
Write-Host "Publish Root       : $PublishRoot"
Write-Host "TestSuite Projects : $($TestSuiteProjects.Count)"
Write-Host "TestSuite Packages : $($ZipPackages.Count)"
Write-Host ""

Write-Host "Published Contents:" -ForegroundColor Cyan
Write-Host "  API      : $ApiOutput"
Write-Host "  Workers  : $WorkersOutput"
Write-Host "  PortalUI : $AngularOutput"
Write-Host "  Tests    : $TestsOutput"
Write-Host ""