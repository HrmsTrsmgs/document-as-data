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
    $normalizer = Copy-NormalizerToTestRepository $scriptPath $fixture.FullName
    $markdown = Join-Path $fixture.FullName 'selected [notes].md'
    $csharp = Join-Path $fixture.FullName 'selected.cs'
    $unrelated = Join-Path $fixture.FullName 'unrelated.md'
    $withoutBom = [Text.UTF8Encoding]::new($false)
    $withBom = [Text.UTF8Encoding]::new($true)
    [IO.File]::WriteAllText($markdown, "selected `n `n", $withBom)
    [IO.File]::WriteAllText($csharp, "class Sample {} `n", $withoutBom)
    [IO.File]::WriteAllText($unrelated, "unrelated `n", $withBom)
    $unrelatedBytes = [IO.File]::ReadAllBytes($unrelated)
    $selectedPaths = @('selected [notes].md', 'selected.cs')

    & $normalizer -IncludeUntracked -Path $selectedPaths
    if ($LASTEXITCODE -ne 0) { throw 'Normalization failed.' }

    $markdownBytes = $withoutBom.GetBytes("selected`r`n")
    $csharpBytes = [byte[]]($withBom.GetPreamble() + $withoutBom.GetBytes("class Sample {}`r`n"))
    Assert-FileBytes $markdown $markdownBytes
    Assert-FileBytes $csharp $csharpBytes
    Assert-FileBytes $unrelated $unrelatedBytes

    & $normalizer -Check -IncludeUntracked -Path $selectedPaths
    if ($LASTEXITCODE -ne 0) { throw 'The first normalization did not satisfy -Check.' }
    & $normalizer -IncludeUntracked -Path $selectedPaths
    if ($LASTEXITCODE -ne 0) { throw 'A second normalization failed.' }
    Assert-FileBytes $markdown $markdownBytes
    Assert-FileBytes $csharp $csharpBytes
    Assert-FileBytes $unrelated $unrelatedBytes
}
finally {
    $resolved = (Resolve-Path -LiteralPath $fixture.FullName).Path
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    if ((Split-Path $resolved -Parent) -eq $temp -and $fixture.Name.StartsWith('document-normalization-')) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
