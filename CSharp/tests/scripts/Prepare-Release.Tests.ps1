$ErrorActionPreference = 'Stop'
$scriptPath = Join-Path $PSScriptRoot '../../scripts/Prepare-Release.ps1'


function Get-VisualStudioTestFilter([string]$ReleaseScript, [string]$MSBuildPath) {
    # この関数のスコープでだけ dotnet を置き換え、追加検証のフィルターを取得します。
    $LASTEXITCODE = 0
    function dotnet {
        $filterIndex = [array]::IndexOf($args, '--filter-method')
        if ($filterIndex -ge 0) {
            Write-Error -Message 'Captured Visual Studio test filter.' -ErrorId 'CapturedFilter' -TargetObject @($args[($filterIndex + 1)..($args.Count - 2)]) -ErrorAction Stop
        }
    }
    try {
        & $ReleaseScript -VisualStudioMSBuild $MSBuildPath
    }
    catch {
        if ($_.FullyQualifiedErrorId -ne 'CapturedFilter,dotnet') { throw }
        return $_.TargetObject
    }
    throw 'Visual Studio validation was not invoked.'
}

function Invoke-ReleaseWithPackageInventory([string]$ReleaseScript, [string]$Scenario) {
    $LASTEXITCODE = 0
    function dotnet {
        if ($args[0] -eq '--version') { return '11.0.100' }
        if ($args[0] -ne 'pack') { return }

        $project = [IO.Path]::GetFileNameWithoutExtension($args[1])
        $output = $args[[Array]::IndexOf($args, '--output') + 1]
        $ids = switch ($project) {
            'DocumentAsData' { 'Marimo.DocumentAsData.Core.0.4.0' }
            'DocumentAsData.CodeGeneration' { 'Marimo.DocumentAsData.CodeGeneration.0.4.0' }
            'DocumentAsData.Build' { 'Marimo.DocumentAsData.Build.0.4.0' }
            'DocumentAsData.Package' {
                if ($Scenario -ne 'Missing') { 'Marimo.DocumentAsData.0.4.0' }
                if ($Scenario -eq 'Duplicate') { 'Marimo.DocumentAsData.0.4.1' }
                if ($Scenario -eq 'Unexpected') { 'OtherPackage.0.4.0' }
            }
        }
        foreach ($id in $ids) { [IO.File]::WriteAllText((Join-Path $output "$id.nupkg"), '') }
    }
    function git {
        if ($args -contains 'rev-parse') { return 'test-commit' }
    }

    & $ReleaseScript
}

function Assert-ReleasePackageInventory([string]$ReleaseScript, [string]$RepositoryPath, [string]$Scenario, [string]$ExpectedError) {
    $before = Arrange-ForReleasePackageInventory $RepositoryPath
    $failed = $false
    try {
        Invoke-ReleaseWithPackageInventory $ReleaseScript $Scenario
    }
    catch {
        if (-not $ExpectedError -or -not $_.Exception.Message.StartsWith($ExpectedError)) { throw }
        $failed = $true
    }

    $run = Get-ChildItem -LiteralPath $before.Artifacts -Directory | Where-Object Name -NotIn $before.RunNames
    $verification = Join-Path $run.FullName 'VERIFICATION.md'
    $checksums = Join-Path $run.FullName 'SHA256SUMS.txt'
    if ($ExpectedError) {
        if (-not $failed -or (Test-Path -LiteralPath $verification) -or (Test-Path -LiteralPath $checksums)) {
            throw "Failed package inventory must not write verification or hashes: $Scenario"
        }
    }
    elseif (-not (Test-Path -LiteralPath $verification) -or @(Get-Content -LiteralPath $checksums).Count -ne 4) {
        throw 'Four packages must produce a success record and four checksums.'
    }
}

function Arrange-ForReleasePackageInventory([string]$RepositoryPath) {
    $artifacts = Join-Path $RepositoryPath 'artifacts/release'
    [PSCustomObject]@{
        Artifacts = $artifacts
        RunNames = @(Get-ChildItem -LiteralPath $artifacts -Directory -ErrorAction SilentlyContinue).Name
    }
}

function Get-SelectedTests([string[]]$Filter) {
    $project = Join-Path $PSScriptRoot '../DocumentAsData.CodeGeneration.Tests'
    Push-Location (Join-Path $PSScriptRoot '../..')
    try {
        $output = @(& dotnet test --project $project --configuration Release --no-build --list-tests -- --filter-method @Filter 2>&1)
        if ($LASTEXITCODE -ne 0) { throw "MTP discovery failed: $output" }
    }
    finally {
        Pop-Location
    }
    @($output | Where-Object { $_ -match '^\s+Marimo\.DocumentAsData\.' } | ForEach-Object { $_.Trim() })
}
function Arrange-ReleaseTestInputs([string]$RepositoryPath, [string]$ScriptPath) {
    $scripts = [IO.Directory]::CreateDirectory((Join-Path $RepositoryPath 'CSharp/scripts'))
    $releaseScript = Copy-Item -LiteralPath $ScriptPath -Destination $scripts.FullName -PassThru
    $visualStudioMSBuild = Join-Path $RepositoryPath 'MSBuild.exe'
    [IO.File]::WriteAllText($visualStudioMSBuild, '')
    [PSCustomObject]@{ Script = $releaseScript.FullName; MSBuild = $visualStudioMSBuild }
}

$fixture = [IO.Directory]::CreateTempSubdirectory('document-release-test-')
try {
    $inputs = Arrange-ReleaseTestInputs $fixture.FullName $scriptPath

    Assert-ReleasePackageInventory $inputs.Script $fixture.FullName 'Missing' 'パッケージ不足'
    Assert-ReleasePackageInventory $inputs.Script $fixture.FullName 'Duplicate' 'パッケージが重複'
    Assert-ReleasePackageInventory $inputs.Script $fixture.FullName 'Unexpected' '予定外のパッケージ'
    Assert-ReleasePackageInventory $inputs.Script $fixture.FullName 'Complete'

    $filter = @(Get-VisualStudioTestFilter $inputs.Script $inputs.MSBuild)
    $previousSelection = @(Get-SelectedTests '*パッケージ*')
    if ($previousSelection.Count -eq 0) { throw 'MTP did not discover the existing package tests.' }
    $selection = @(Get-SelectedTests $filter)
    $required = @(
        $previousSelection
        'Marimo.DocumentAsData.CodeGeneration.Test.MSBuild連携タスクのテスト.共用ライブラリのBuild参照を非公開にしてもCoreは利用アプリへ渡ります'
        'Marimo.DocumentAsData.CodeGeneration.Test.MSBuild連携タスクのテスト.共用ライブラリの利用アプリにはCoreだけが渡り生成用DLLは配布されません'
    )
    $missing = @($required | Where-Object { $_ -notin $selection })
    if ($missing.Count -gt 0) { throw "Visual Studio validation omitted tests: $($missing -join ', ')" }
}
finally {
    $resolved = (Resolve-Path -LiteralPath $fixture.FullName).Path
    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    if ((Split-Path $resolved -Parent) -eq $tempRoot -and $fixture.Name.StartsWith('document-release-test-')) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
