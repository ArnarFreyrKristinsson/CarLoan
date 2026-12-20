# Ends a round of a mutation pass, and the pass once nothing is left open. It acts on the
# verdicts, places the excuses, then runs Stryker once to confirm every kept test's kill and
# check every excuse together. This is the only place Stryker decides whether a mutant was
# killed.
#
#   powershell -ExecutionPolicy Bypass -File tools/mutation/End-Pass.ps1
#
# A kept test whose mutant survived is removed. The mutant goes back to the writer, with the
# removed test and Stryker's result in a note, while it has attempts left; after that to the
# judge, or it is parked. Each round ends with this script, so Stryker runs once per round.
#
# Exit 0: the pass is finished and staged. Exit 4: ROUND NOT FINISHED, the mutants listed go
# to the writer or the judge and this script runs again. Exit 1: CHECKS FAILED. Exit 2: STOP.
#
# Every survivor in the queue ends up in exactly one place: killed (Stryker confirmed a kept
# test kills it), excused (a checked Stryker comment), parked (left as a survivor, not
# retried) or flagged as a possible bug. Nothing is asked to raise the score, and it is not
# printed here. Process and reasons: docs/mutation/README.md.

. (Join-Path $PSScriptRoot 'Common.ps1')

function Get-Description($mutant) {
    return "$($mutant.File):$($mutant.Line)  $($mutant.Mutator):  $($mutant.Original)  ->  $($mutant.Replacement)"
}

function Edit-Lines([string]$file, [scriptblock]$edit) {
    # Rewrites a source file line by line, keeping its line endings.
    $path = Join-Path $RepoRoot $file
    $text = [IO.File]::ReadAllText($path)
    $newline = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.AddRange([string[]]($text -split "`r?`n"))
    & $edit $lines
    Write-Text $path ($lines -join $newline)
}

function Remove-Block($block) {
    # Takes out one run of lines an attempt added, found by its exact text. Returns false when
    # the run is not there exactly once, so a removal never guesses.
    $path = Join-Path $RepoRoot $block.file
    if (-not (Test-Path $path)) { return $false }
    $lines = @([IO.File]::ReadAllText($path) -split "`r?`n")
    $want = @($block.lines)
    if ($block.newFile) {
        if (($lines -join "`n") -cne ($want -join "`n")) { return $false }
        Remove-Item $path -Force
        return $true
    }
    $hits = @(for ($start = 0; $start -le $lines.Count - $want.Count; $start++) {
            $same = $true
            for ($k = 0; $k -lt $want.Count; $k++) { if ($lines[$start + $k] -cne $want[$k]) { $same = $false; break } }
            if ($same) { $start }
        })
    if ($hits.Count -ne 1) { return $false }
    $at = $hits[0]
    Edit-Lines $block.file { param($fileLines) $fileLines.RemoveRange($at, $want.Count) }
    return $true
}

function Set-Outcome([string]$key, [string]$outcome, [string]$reason, [hashtable]$extra = @{}) {
    # One outcome per mutant. A later round replaces an earlier one.
    $entry = [ordered]@{ key = $key; outcome = $outcome; reason = $reason; comment = ''; bug = $false }
    foreach ($name in $extra.Keys) { $entry[$name] = $extra[$name] }
    $script:outcomes = @($script:outcomes | Where-Object { $_.key -ne $key }) + @([pscustomobject]$entry)
}

function Write-RetryNote($mutant, $attempt, [string]$status) {
    # What the next writer is told: the test it is to fix or replace, and what Stryker said.
    $removed = foreach ($block in @($attempt.blocks)) {
        "From ``$($block.file)``:`n`n``````csharp`n$(@($block.lines) -join "`n")`n```````n"
    }
    $note = "# The earlier test did not kill this mutant`n`n" +
        "Stryker $status. The test was removed again. Change it so it kills the mutant, or " +
        "write a new test in its place. The rules in your brief still apply.`n`n" +
        "The removed lines:`n`n" + ($removed -join "`n")
    Write-Text (Join-Path $PassDir "retries\$($mutant.Key).md") $note
}

if (-not (Test-Path (Join-Path $PassDir 'queue.json'))) {
    Write-Output 'STOP: no pass is running. Start one with Start-Pass.ps1.'
    exit 2
}
if (@(Get-PendingPaths).Count -gt 0) {
    Write-Output 'STOP: the working tree holds an attempt nobody checked. Run Test-Attempt.ps1 for it first.'
    exit 2
}

$today = (Get-Date).ToString('yyyy-MM-dd')
$queue = @(Read-Pass 'queue')
$verdicts = @(Read-Pass 'verdicts')
$attempts = @(Read-Pass 'attempts')
$outcomes = @(Read-Pass 'outcomes')
$settledKeys = @($outcomes | Where-Object { $_.outcome -in 'killed', 'excused', 'parked' } | ForEach-Object { $_.key })
$open = @($queue | Where-Object { $settledKeys -notcontains $_.Key })
$testedKeys = @($attempts | Where-Object { $_.tested } | ForEach-Object { $_.key })
$toConfirm = @($open | Where-Object { $testedKeys -contains $_.Key })

$toExcuse = @()
$failedChecks = @()

# --- 1. Sort every open survivor that has no kept test. Those with one wait for Stryker in step 3.
foreach ($mutant in $open | Where-Object { $testedKeys -notcontains $_.Key }) {
    $verdict = $verdicts | Where-Object { $_.key -eq $mutant.Key } | Select-Object -First 1
    $kind = if ($verdict) { $verdict.verdict } else { 'None' }
    $reason = if ($verdict) { $verdict.reason } else { '' }
    $mutatorType = Get-MutatorType $mutant.Mutator

    switch ($kind) {
        'Bug' { Set-Outcome $mutant.Key 'parked' "flagged as a possible bug: $reason" @{ bug = $true; comment = $reason } }
        'Equivalent' {
            if (-not $Settings.autoExcuseEquivalent) {
                Set-Outcome $mutant.Key 'parked' "judged equivalent while automatic excuses are switched off: $reason"
            }
            elseif (-not $mutatorType) {
                Set-Outcome $mutant.Key 'parked' "judged equivalent, but Common.ps1 has no comment name for this mutator: $reason"
            }
            else {
                $toExcuse += [pscustomobject]@{
                    mutant  = $mutant
                    reason  = $reason
                    comment = "// Stryker disable once ${mutatorType}: equivalent, because $reason"
                }
            }
        }
        'Killable' { Set-Outcome $mutant.Key 'parked' "judged killable, but no test written with the hint was kept: $reason" }
        'Unsure' { Set-Outcome $mutant.Key 'parked' "the judge was unsure. $reason".Trim() }
        default { Set-Outcome $mutant.Key 'parked' 'not killed and not judged' }
    }
}

# --- 2. Place the excuses. A script does this so the comment always goes in the same spot:
#        directly above the mutant's line, naming one mutator. Bottom-up, so line numbers hold.
foreach ($group in $toExcuse | Group-Object { $_.mutant.File }) {
    $inFile = @($group.Group | Sort-Object { $_.mutant.Line } -Descending)
    Edit-Lines $group.Name {
        param($lines)
        foreach ($excuse in $inFile) {
            $target = $lines[$excuse.mutant.Line - 1]
            $indent = $target.Substring(0, $target.Length - $target.TrimStart().Length)
            $lines.Insert($excuse.mutant.Line - 1, $indent + $excuse.comment)
        }
    }
}

# --- 3. One Stryker run for the round, over the files of every kept test's mutant and every
#        excuse, and only when there is at least one of either. Stryker, not the agent, says
#        whether a mutant was killed.
$checkFiles = @(@($toConfirm | ForEach-Object { $_.File }) + @($toExcuse | ForEach-Object { $_.mutant.File }))
if ($checkFiles.Count -gt 0) {
    $reportPath = Invoke-Stryker 'end' (Get-MutateArguments $checkFiles)
    $after = if ($reportPath) { @(Read-Mutants $reportPath) } else { @() }

    # A kept test whose mutant survived is removed. While attempts are left the mutant goes
    # back to the writer, with the removed test in a note to change or replace; after that to
    # the judge, unless the judge has already ruled on it.
    foreach ($mutant in $toConfirm) {
        $result = $after | Where-Object { $_.Key -eq $mutant.Key } | Select-Object -First 1
        if ($result -and $result.Status -in 'Killed', 'Timeout') { Set-Outcome $mutant.Key 'killed' ''; continue }

        $status = if ($result) { "reports it as $($result.Status)" } else { 'did not report it again' }
        $attempt = $attempts | Where-Object { $_.key -eq $mutant.Key } | Select-Object -First 1
        $removed = $true
        foreach ($block in @($attempt.blocks)) { if (-not (Remove-Block $block)) { $removed = $false } }
        if (-not $removed) {
            $failedChecks += "removing the test that did not kill $($mutant.Key)"
            Set-Outcome $mutant.Key 'parked' "a test was written, but Stryker $status, and the test could not be removed cleanly"
            continue
        }

        Write-RetryNote $mutant $attempt $status
        $attempt.tested = $false
        $attempt.blocks = @()
        $allowed = $Settings.attemptsPerMutant + $(if ($attempt.hinted) { $Settings.hintedAttempts } else { 0 })
        $hasVerdict = [bool]($verdicts | Where-Object { $_.key -eq $mutant.Key })
        if ($attempt.used -lt $allowed) { Set-Outcome $mutant.Key 'retry' "Stryker $status" }
        elseif (-not $hasVerdict) { Set-Outcome $mutant.Key 'judge' "Stryker $status, and no attempts are left" }
        else { Set-Outcome $mutant.Key 'parked' "the tests written in $($attempt.used) attempts did not kill it, so they were removed" }
    }

    # An excuse stands only if Stryker now ignores that one mutant for that reason, and no
    # other. Anything else is taken back out and parked, so a comment can never quietly
    # cover a mutant nobody judged.
    foreach ($excuse in $toExcuse) {
        $expectedReason = "equivalent, because $($excuse.reason)"
        $covered = @($after | Where-Object { $_.File -eq $excuse.mutant.File -and $_.Status -eq 'Ignored' -and $_.StatusReason.Trim() -eq $expectedReason })

        if ($covered.Count -eq 1 -and $covered[0].Key -eq $excuse.mutant.Key) {
            Set-Outcome $excuse.mutant.Key 'excused' $excuse.reason @{ comment = $excuse.comment }
            continue
        }

        Edit-Lines $excuse.mutant.File {
            param($lines)
            for ($i = $lines.Count - 1; $i -ge 0; $i--) { if ($lines[$i].Trim() -eq $excuse.comment) { $lines.RemoveAt($i) } }
        }
        Set-Outcome $excuse.mutant.Key 'parked' "judged equivalent, but the comment covered $($covered.Count) mutant(s) instead of this one alone, so it was removed: $($excuse.reason)"
    }
}

Write-Pass 'outcomes' $outcomes
Write-Pass 'attempts' $attempts

if ($failedChecks.Count -gt 0) {
    Write-Output "CHECKS FAILED: $($failedChecks -join ', '). The pass ends here. Do not commit."
    exit 1
}

# --- 4. Another round when a mutant goes back to the writer or the judge.
$retry = @($outcomes | Where-Object { $_.outcome -eq 'retry' })
$judge = @($outcomes | Where-Object { $_.outcome -eq 'judge' })
if ($retry.Count + $judge.Count -gt 0) {
    Save-Accepted
    Write-Output 'ROUND NOT FINISHED. Stryker checked this round; these mutants go round again:'
    foreach ($item in $retry) {
        Write-Output "  WRITER $($item.key): brief StrykerOutput/mutation/briefs/$($item.key).md, note StrykerOutput/mutation/retries/$($item.key).md"
    }
    foreach ($item in $judge) {
        Write-Output "  JUDGE  $($item.key): brief StrykerOutput/mutation/briefs/$($item.key).md"
    }
    Write-Output 'Then run End-Pass.ps1 again.'
    exit 4
}

# --- 5. The pass is finished. Write down what outlives it.
function Find-Mutant([string]$key) { return $queue | Where-Object { $_.Key -eq $key } | Select-Object -First 1 }
$killed = @($outcomes | Where-Object { $_.outcome -eq 'killed' })
$excused = @($outcomes | Where-Object { $_.outcome -eq 'excused' })
$toPark = @($outcomes | Where-Object { $_.outcome -eq 'parked' })
$bugFlags = @($toPark | Where-Object { $_.bug })

if ($excused.Count -gt 0) {
    $ledger = @(Read-State 'excuses')
    foreach ($item in $excused) {
        $mutant = Find-Mutant $item.key
        $ledger += [pscustomobject]@{
            key      = $mutant.Key
            date     = $today
            project  = $mutant.Project
            file     = $mutant.File
            comment  = $item.comment
            lineHash = Get-Sha1 $mutant.LineText
            mutant   = Get-Description $mutant
            reason   = $item.reason
        }
    }
    Write-State 'excuses' $ledger
}

if ($toPark.Count -gt 0) {
    $parked = @(Read-State 'parked')
    foreach ($item in $toPark) {
        $mutant = Find-Mutant $item.key
        $parked += [pscustomobject]@{
            key     = $mutant.Key
            date    = $today
            project = $mutant.Project
            mutant  = Get-Description $mutant
            reason  = $item.reason
        }
    }
    Write-State 'parked' $parked
}

if ($bugFlags.Count -gt 0) {
    $entries = foreach ($flag in $bugFlags) {
        $mutant = Find-Mutant $flag.key
        "## $today  $($mutant.File):$($mutant.Line)`n`n" +
        "- [ ] Checked by a human`n" +
        "- Real code: ``$($mutant.Original)```n" +
        "- Mutated code: ``$($mutant.Replacement)```n" +
        "- Why the mutated code may be the correct one: $($flag.comment)`n"
    }
    [IO.File]::AppendAllText((Join-Path $DocsDir 'bug-flags.md'), "`n" + ($entries -join "`n"), (New-Object Text.UTF8Encoding($false)))
}

# --- 6. The CI checks from the definition of done, on the result. Formatting is fixed in the
#        test projects only; production code is not rewritten here. CI formats it on push.
$solution = Join-Path $RepoRoot 'CarLoan.sln'
$testFolders = @($TestDirs | ForEach-Object { "$_/" })
$checks = [ordered]@{
    'dotnet format (tests)' = { & dotnet format $solution --include $testFolders --verbosity quiet }
    'dotnet build'          = { & dotnet build $solution --configuration Release --nologo --verbosity quiet }
    'dotnet test'           = { & dotnet test $solution --configuration Release --no-build --nologo --verbosity quiet }
}
foreach ($name in $checks.Keys) {
    & $checks[$name] | Out-File (Join-Path $PassDir 'checks.log') -Encoding utf8 -Append
    if ($LASTEXITCODE -ne 0) { $failedChecks += $name }
}

# --- 7. One line per pass, so a human can watch the excuse count over time.
$allExcuses = @(Read-State 'excuses')
$allParked = @(Read-State 'parked')
$perProject = foreach ($project in @($allExcuses + $allParked | ForEach-Object { $_.project } | Sort-Object -Unique)) {
    '{0}: {1} excused, {2} parked' -f $project,
        @($allExcuses | Where-Object { $_.project -eq $project }).Count,
        @($allParked | Where-Object { $_.project -eq $project }).Count
}
$totals = if ($perProject) { $perProject -join '; ' } else { 'nothing excused or parked' }
$mode = (Read-Pass 'info' | Select-Object -First 1).mode
if ($queue.Count -gt 0) {
    $logLine = "| $today | $mode | $($queue.Count) | $($killed.Count) | $($excused.Count) | $($toPark.Count) | $($bugFlags.Count) | $totals |`n"
    [IO.File]::AppendAllText((Join-Path $DocsDir 'log.md'), $logLine, (New-Object Text.UTF8Encoding($false)))
}

Save-Accepted
$stagedCount = @(Invoke-Git diff --cached --name-only).Count

Write-Output "Pass finished. Survivors in the queue: $($queue.Count)"
Write-Output "  killed by a new test:  $($killed.Count)"
Write-Output "  excused as equivalent: $($excused.Count)"
Write-Output "  parked:                $($toPark.Count)"
Write-Output "  flagged as a possible bug (docs/mutation/bug-flags.md): $($bugFlags.Count)"
Write-Output "Standing totals. $totals"
if (Test-Path (Join-Path $PassDir 'run\reports\mutation-report.html')) {
    Write-Output 'Stryker report for a human to read: StrykerOutput/mutation/run/reports/mutation-report.html'
}
if ($failedChecks.Count -gt 0) {
    Write-Output "CHECKS FAILED: $($failedChecks -join ', '). Log: StrykerOutput/mutation/checks.log. Do not commit until they pass."
    exit 1
}
if ($stagedCount -eq 0) { Write-Output 'The CI checks pass. The pass changed nothing, so there is nothing to commit.' }
else { Write-Output 'All changes are staged and the CI checks pass. Commit them; do not push.' }
exit 0
