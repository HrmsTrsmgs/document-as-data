$ErrorActionPreference = 'Stop'
$scriptPath = Join-Path $PSScriptRoot '../../scripts/Prepare-Release.ps1'
$tempDirectory = [IO.Directory]::CreateTempSubdirectory('document-release-verification-')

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

function Get-SelectedTests([string[]]$Filter) {
    $project = Join-Path $PSScriptRoot '../DocumentAsData.CodeGeneration.Tests'
    Push-Location (Join-Path $PSScriptRoot '../..')
    try {
        $output = @(& dotnet test --project $project --configuration Release --no-build --list-tests -- --filter-method @Filter 2>&1)
        if ($LASTEXITCODE -ne 0) { throw "MTP discovery failed: $output" }
        @($output | Where-Object { $_ -match '^\s+Marimo\.DocumentAsData\.' } | ForEach-Object { $_.Trim() })
    }
    finally {
        Pop-Location
    }
}
try {
    $scriptDirectory = Join-Path $tempDirectory.FullName 'CSharp/scripts'
    [IO.Directory]::CreateDirectory($scriptDirectory) | Out-Null
    $releaseScript = Copy-Item -LiteralPath $scriptPath -Destination $scriptDirectory -PassThru
    $visualStudioMSBuild = Join-Path $tempDirectory 'MSBuild.exe'
    New-Item -ItemType File -Path $visualStudioMSBuild | Out-Null

    $filter = @(Get-VisualStudioTestFilter $releaseScript.FullName $visualStudioMSBuild)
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
    $resolved = (Resolve-Path -LiteralPath $tempDirectory.FullName).Path
    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    if ((Split-Path -LiteralPath $resolved) -eq $tempRoot -and $tempDirectory.Name.StartsWith('document-release-verification-')) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
