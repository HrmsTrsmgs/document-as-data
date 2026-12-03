$ErrorActionPreference = 'Stop'

function Invoke-CheckWithMissingGitDirectory([string]$ScriptPath) {
    $startInfo = [Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = 'pwsh'
    foreach ($argument in @('-NoProfile', '-File', $ScriptPath, '-Check', '-IncludeUntracked')) {
        $startInfo.ArgumentList.Add($argument)
    }
    $startInfo.UseShellExecute = $false
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $startInfo.Environment['GIT_DIR'] = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())

    $process = [Diagnostics.Process]::Start($startInfo)
    try {
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        [PSCustomObject]@{ ExitCode = $process.ExitCode; Stdout = $stdout.Result; Stderr = $stderr.Result }
    }
    finally {
        $process.Dispose()
    }
}

function Copy-NormalizerToTestRepository([string]$ScriptPath, [string]$RepositoryPath) {
    git init --quiet $RepositoryPath
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not create the temporary Git repository.'
    }

    $scripts = [IO.Directory]::CreateDirectory((Join-Path $RepositoryPath 'scripts'))
    (Copy-Item -LiteralPath $ScriptPath -Destination $scripts.FullName -PassThru).FullName
}

function Test-NormalizesOnlySelectedPaths([string]$ScriptPath, [string]$RepositoryPath) {
    $selectedPaths = @('selected [notes].md', 'selected.cs')
    $inputs = Arrange-ForNormalizesOnlySelectedPaths $ScriptPath $RepositoryPath $selectedPaths `
        -MarkdownBytes (New-TestUtf8Bytes "selected `n `n" -WithBom) `
        -CSharpBytes (New-TestUtf8Bytes "class Sample {} `n")
    $expectedMarkdown = New-TestUtf8Bytes "selected`r`n"
    $expectedCSharp = New-TestUtf8Bytes "class Sample {}`r`n" -WithBom

    & $inputs.Normalizer -IncludeUntracked -Path $selectedPaths
    if ($LASTEXITCODE -ne 0) { throw 'Normalization failed.' }
    Assert-SelectedPathBytes $inputs $expectedMarkdown $expectedCSharp

    & $inputs.Normalizer -Check -IncludeUntracked -Path $selectedPaths
    if ($LASTEXITCODE -ne 0) { throw 'The first normalization did not satisfy -Check.' }
    & $inputs.Normalizer -IncludeUntracked -Path $selectedPaths
    if ($LASTEXITCODE -ne 0) { throw 'A second normalization failed.' }
    Assert-SelectedPathBytes $inputs $expectedMarkdown $expectedCSharp
}

function Arrange-ForNormalizesOnlySelectedPaths(
    [string]$ScriptPath,
    [string]$RepositoryPath,
    [string[]]$SelectedPaths,
    [byte[]]$MarkdownBytes,
    [byte[]]$CSharpBytes
) {
    $normalizer = Copy-NormalizerToTestRepository $ScriptPath $RepositoryPath
    $markdown = Join-Path $RepositoryPath $SelectedPaths[0]
    $csharp = Join-Path $RepositoryPath $SelectedPaths[1]
    $unrelated = Join-Path $RepositoryPath 'unrelated.md'

    [IO.File]::WriteAllBytes($markdown, $MarkdownBytes)
    [IO.File]::WriteAllBytes($csharp, $CSharpBytes)
    [IO.File]::WriteAllBytes($unrelated, (New-TestUtf8Bytes "unrelated `n" -WithBom))

    [PSCustomObject]@{
        Normalizer = $normalizer
        Markdown = $markdown
        CSharp = $csharp
        Unrelated = $unrelated
        UnrelatedBytes = [IO.File]::ReadAllBytes($unrelated)
    }
}

function New-TestUtf8Bytes([string]$Text, [switch]$WithBom) {
    $encoding = [Text.UTF8Encoding]::new($WithBom.IsPresent)
    return ,([byte[]]($encoding.GetPreamble() + $encoding.GetBytes($Text)))
}

function Assert-SelectedPathBytes([pscustomobject]$Inputs, [byte[]]$Markdown, [byte[]]$CSharp) {
    Assert-FileBytes $Inputs.Markdown $Markdown
    Assert-FileBytes $Inputs.CSharp $CSharp
    Assert-FileBytes $Inputs.Unrelated $Inputs.UnrelatedBytes
}

function Assert-FileBytes([string]$Path, [byte[]]$Expected) {
    if (-not [Linq.Enumerable]::SequenceEqual($Expected, [IO.File]::ReadAllBytes($Path))) {
        throw "Unexpected bytes in $Path"
    }
}

$scriptPath = Join-Path $PSScriptRoot '../../scripts/Normalize-ChangedTextFiles.ps1'
$result = Invoke-CheckWithMissingGitDirectory $scriptPath
if ($result.ExitCode -eq 0) {
    throw "Git failed to obtain changed files, but the check succeeded. stdout: $($result.Stdout) stderr: $($result.Stderr)"
}

$fixture = [IO.Directory]::CreateTempSubdirectory('document-normalization-')
try {
    Test-NormalizesOnlySelectedPaths $scriptPath $fixture.FullName
}
finally {
    $resolved = (Resolve-Path -LiteralPath $fixture.FullName).Path
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    if ((Split-Path $resolved -Parent) -eq $temp -and $fixture.Name.StartsWith('document-normalization-')) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
