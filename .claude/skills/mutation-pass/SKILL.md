---
name: mutation-pass
description: Runs a mutation-testing pass over the CarLoan engine and the UI's display logic, once, before a branch with changes to either is pushed. Use when the branch is about to be pushed or a pull request opened, or when asked to run Stryker or a mutation pass.
---

# Mutation pass

You orchestrate a mutation pass: you decide what happens next, not do the work. Two subagents
make the judgment calls; the scripts in `tools/mutation/` are the referee, whose verdict nobody
argues with, you included.

**There is no score to reach.** Nobody is asked to raise it and the scripts don't print it. Each
surviving mutant ends killed by a test its spec justifies, excused with a checked reason, parked,
or flagged as a possible bug. A pass where everything is parked is a finished pass.

Why it is built this way, and what is manual: `docs/mutation/README.md`.

## What a pass covers

The engine and the display logic alike, whichever changed, each judged against its own spec:

| Code | Its spec |
|---|---|
| Engine (`CarLoan.Domain`, `CarLoan.Application`) | `docs/rules/` and `docs/api-contract.md` |
| Display logic | the story's Given/When/Then, `docs/api-contract.md`, `docs/ux-rules.md` and `docs/ux-findings.md` |

Rendering (components, markup, CSS, JS) has no tests, so it is never mutated.

## Before you start

A pass runs once, before the branch is pushed, covering every engine and display-logic change
since `master`; skip it if none changed since the branch's last pass. The work is finished and
committed, engine changes reviewed by `engine-reviewer` and display logic by
`display-logic-reviewer`. The first script stops unless the working tree is clean.

Run every script as
`powershell -NoProfile -ExecutionPolicy Bypass -File tools/mutation/<script>.ps1 <arguments>`.
Those running Stryker take one to four minutes: start them in the background and wait.

## Process

1. **Start.** `Start-Pass.ps1` prints the queue: one key per surviving mutant, each with a brief
   at `StrykerOutput/mutation/briefs/<key>.md`. Empty queue: go to step 4.

2. **Test writer, one mutant at a time.** For each key, call `mutant-test-writer` with its brief
   path and nothing else: no score, no queue size, no word about other mutants. When it returns,
   **always** run `Test-Attempt.ps1 -Key <key>`, whatever it reported. The script runs the guard,
   builds and runs the tests once, keeps the attempt if all pass and undoes it otherwise. It
   doesn't run Stryker: whether a kept test kills its mutant is decided once, in step 4.
   - `TEST KEPT`: next mutant.
   - Failed with attempts left, and the writer reported `TEST WRITTEN`: call a fresh
     `mutant-test-writer` with the brief path and the script's message as a note on the earlier
     attempt.
   - The writer reported `NO TEST`, or no attempts left: step 3 for this mutant.
   - The writer reported `POSSIBLE BUG`: run
     `Set-Verdict.ps1 -Key <key> -Verdict Bug -Reason "<its reason>"`. Next mutant.

   Never run two writers at once: the guard judges the working tree, which must hold one attempt
   at a time.

3. **Judge.** Call `mutant-judge` with the brief path and nothing else. Record its two lines as
   they are: `Set-Verdict.ps1 -Key <key> -Verdict <verdict> -Reason "<reason>"`.
   - `Killable`: call `mutant-test-writer` once more with the brief path and the judge's reason
     as a hint, then `Test-Attempt.ps1 -Key <key>`. Whatever the result, next mutant.
   - `Equivalent`, `Unsure`, `Bug`: next mutant; `End-Pass.ps1` acts on the verdict.

4. **End the round.** `End-Pass.ps1` places the excuses, then runs Stryker once, only if there is
   a kept test or an excuse to check. That run confirms which kept tests killed their mutant and
   checks every excuse. A kept test whose mutant survived is removed, and the script says where
   the mutant goes next:
   - `ROUND NOT FINISHED`: for each `WRITER <key>` line, call a fresh `mutant-test-writer` with
     the brief path and the note path it gives (the removed test and Stryker's result, to change
     or replace), then `Test-Attempt.ps1 -Key <key>`, handled as in step 2. For each
     `JUDGE <key>` line, step 3. Then `End-Pass.ps1` again.
   - `Pass finished`: it has parked the rest, written the bug flags, run the CI checks and staged
     everything. Step 5.

5. **Commit and report.** Commit what is staged, if anything, with a message saying it is a
   mutation pass. Don't push. Report the lines `End-Pass.ps1` printed, as they are, and nothing
   about a score.

## Hard rules

- **You write no tests and judge no mutants.** Reading a brief to decide what it should be means
  handing it to the subagent whose job that is.
- **You edit nothing by hand during a pass**: no production code, test, `// Stryker` comment,
  anything under `tools/mutation/`, `stryker-config.json` or `docs/mutation/`. Only the scripts
  write them.
- **Don't steer the agents.** No "try harder", "we need this one killed" or count of what's
  left. Pass on the brief, the script's message or the judge's hint, nothing of your own.
- **Don't retry past the script.** When `Test-Attempt.ps1` says no attempts are left, that mutant
  is done for this pass. Parked mutants aren't retried in later passes either, until their code
  changes.
- **A script printing `STOP` or `CHECKS FAILED` ends the pass.** Report what it said; don't work
  around it.
