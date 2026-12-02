$ErrorActionPreference = 'Stop'

$scriptPath = Join-Path $PSScriptRoot '../../scripts/Normalize-ChangedTextFiles.ps1'
$startInfo = [System.Diagnostics.ProcessStartInfo]::new()
$startInfo.FileName = 'pwsh'
$startInfo.ArgumentList.Add('-NoProfile')
$startInfo.ArgumentList.Add('-File')
$startInfo.ArgumentList.Add($scriptPath)
$startInfo.ArgumentList.Add('-Check')
$startInfo.ArgumentList.Add('-IncludeUntracked')
$startInfo.UseShellExecute = $false
$startInfo.RedirectStandardOutput = $true
$startInfo.RedirectStandardError = $true
$startInfo.Environment['GIT_DIR'] = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())

$process = [System.Diagnostics.Process]::Start($startInfo)
try {
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
    $process.WaitForExit()
    if ($process.ExitCode -eq 0) {
        throw "Git failed to obtain changed files, but the check succeeded. stdout: $($stdoutTask.Result) stderr: $($stderrTask.Result)"
    }
}
finally {
    $process.Dispose()
}

$fixture = [IO.Directory]::CreateTempSubdirectory('document-normalization-')
try {
    git init --quiet $fixture.FullName
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not create the temporary Git repository.'
    }

    $scriptDirectory = New-Item -ItemType Directory -Path (Join-Path $fixture.FullName 'scripts')
    $fixtureScript = Join-Path $scriptDirectory.FullName 'Normalize-ChangedTextFiles.ps1'
    Copy-Item -LiteralPath $scriptPath -Destination $fixtureScript
    $selected = Join-Path $fixture.FullName 'selected [notes].md'
    $unrelated = Join-Path $fixture.FullName 'unrelated.md'
    [IO.File]::WriteAllText($selected, "selected `n `n")
    [IO.File]::WriteAllText($unrelated, "unrelated `n")

    & $fixtureScript -IncludeUntracked -Path 'selected [notes].md'
    if ($LASTEXITCODE -ne 0 -or [IO.File]::ReadAllText($selected) -cne "selected`r`n") {
        throw 'The selected file was not normalized.'
    }
    $normalizedBytes = [IO.File]::ReadAllBytes($selected)
    & $fixtureScript -Check -IncludeUntracked -Path 'selected [notes].md'
    if ($LASTEXITCODE -ne 0) {
        throw 'The first normalization did not satisfy -Check.'
    }
    & $fixtureScript -IncludeUntracked -Path 'selected [notes].md'
    if ($LASTEXITCODE -ne 0 -or -not [Linq.Enumerable]::SequenceEqual($normalizedBytes, [IO.File]::ReadAllBytes($selected))) {
        throw 'A second normalization changed the selected file.'
    }

    if ([IO.File]::ReadAllText($unrelated) -cne "unrelated `n") {
        throw 'The unrelated file was normalized.'
    }
}
finally {
    $resolved = (Resolve-Path -LiteralPath $fixture.FullName).Path
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    if ((Split-Path $resolved -Parent) -eq $temp -and $fixture.Name.StartsWith('document-normalization-')) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
