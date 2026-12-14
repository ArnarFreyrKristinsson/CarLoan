# Checks one test-writer attempt at one mutant, without Stryker. The agent's word is not
# enough: the attempt must pass the guard, build, and pass on the unmutated code. Otherwise
# it is undone. Whether the kept test kills its mutant is decided once, by Stryker, in
# End-Pass.ps1, which removes the test again if it does not.
#
#   powershell -ExecutionPolicy Bypass -File tools/mutation/Test-Attempt.ps1 -Key <mutant key>
#
# Exit 0: TEST KEPT, staged for End-Pass.ps1. Exit 1: the attempt failed and was undone.
# Exit 3: no attempts left for this mutant. Process and reasons: docs/mutation/README.md.
param([Parameter(Mandatory)][string]$Key)

. (Join-Path $PSScriptRoot 'Common.ps1')

function Stop-Attempt([string]$message) {
    # Back to the last accepted state: index first (in case it was touched), then the files.
    $acceptedTree = (Get-Content (Join-Path $PassDir 'accepted-tree.txt') -Raw -Encoding UTF8).Trim()
    Invoke-Git read-tree $acceptedTree | Out-Null
    Undo-Pending
    Write-Output $message
    Write-Output "Attempt $($attempt.used) of $allowed for $Key failed and was undone."
    exit 1
}

function Read-Lines([string]$path) {
    return @([IO.File]::ReadAllText($path) -split "`r?`n")
}

function Get-AddedBlocks([string]$path) {
    # The guard allows additions only, so the attempt is the accepted file with lines inserted.
    # Each run of inserted lines is one block, kept so End-Pass.ps1 can take it out again.
    $now = Read-Lines (Join-Path $RepoRoot $path)
    if (@(Invoke-Git ls-files -- $path).Count -eq 0) {
        return @([pscustomobject]@{ file = $path; newFile = $true; lines = $now })
    }
    $temp = Join-Path $RepoRoot ((Invoke-Git checkout-index --temp -- $path | Select-Object -First 1) -split "`t")[0]
    try { $before = Read-Lines $temp } finally { Remove-Item $temp -Force }

    $blocks = @()
    $run = New-Object System.Collections.Generic.List[string]
    $i = 0
    foreach ($line in $now) {
        if ($i -lt $before.Count -and $line -ceq $before[$i]) {
            if ($run.Count -gt 0) {
                $blocks += [pscustomobject]@{ file = $path; newFile = $false; lines = $run.ToArray() }
                $run.Clear()
            }
            $i++
        }
        else { $run.Add($line) }
    }
    if ($run.Count -gt 0) { $blocks += [pscustomobject]@{ file = $path; newFile = $false; lines = $run.ToArray() } }
    return $blocks
}

$mutant =Read-Pass 'queue' | Where-Object { $_.Key -eq $Key } | Select-Object -First 1
if (-not $mutant) { throw "No mutant with key $Key in this pass's queue." }

# --- 1. Attempts are counted here, by the script, so no mutant gets ground away at.
$attempts = @(Read-Pass 'attempts')
$attempt = $attempts | Where-Object { $_.key -eq $Key } | Select-Object -First 1
if (-not $attempt) {
    $attempt = [pscustomobject]@{ key = $Key; used = 0; hinted = $false; tested = $false; blocks = @() }
    $attempts += $attempt
}
$allowed = $Settings.attemptsPerMutant + $(if ($attempt.hinted) { $Settings.hintedAttempts } else { 0 })
if ($attempt.tested) { Write-Output "$Key already has a kept test. End-Pass.ps1 checks it with Stryker."; exit 0 }
if ($attempt.used -ge $allowed) {
    Undo-Pending
    Write-Output "NO ATTEMPTS LEFT for $Key ($($attempt.used) used). Any pending change was undone."
    exit 3
}
$attempt.used++
Write-Pass 'attempts' $attempts

# --- 2. The guard: only test files, only additions, nothing that reaches around the public API.
$guardOutput = & (Join-Path $PSScriptRoot 'Test-WriterDiff.ps1')
if ($LASTEXITCODE -ne 0) { Stop-Attempt ($guardOutput -join "`n") }

$pending = @(Get-PendingPaths)
if ($pending.Count -eq 0) { Stop-Attempt 'NOTHING WRITTEN: the working tree has no new test.' }

# --- 3. The new tests must pass on the real code. A test that fails on correct code would
#        "kill" every mutant for free. One run: the code under test does not change between runs.
$solution = Join-Path $RepoRoot 'CarLoan.sln'
& dotnet build $solution --nologo --verbosity quiet | Out-File (Join-Path $PassDir 'build.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { Stop-Attempt 'DOES NOT BUILD. Log: StrykerOutput/mutation/build.log' }

& dotnet test $solution --no-build --nologo --verbosity quiet | Out-File (Join-Path $PassDir 'test.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { Stop-Attempt 'TESTS FAIL on the unmutated code. Log: StrykerOutput/mutation/test.log' }

# --- 4. Keep it and stage it. Stryker judges the kill once, at the end of the pass, and
#        End-Pass.ps1 removes these blocks again if the test kills nothing.
$attempt.tested = $true
$attempt.blocks = @(foreach ($path in $pending) { Get-AddedBlocks $path })
Write-Pass 'attempts' $attempts
Save-Accepted

Write-Output "TEST KEPT: $Key. Staged: $($pending -join ', '). End-Pass.ps1 checks the kill with Stryker."
exit 0
