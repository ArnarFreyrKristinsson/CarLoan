---
name: mutation-pass
description: Runs a mutation-testing pass over the CarLoan engine and the UI's display logic, once, before a branch with changes to either is pushed. Use when the branch is about to be pushed or a pull request opened, or when asked to run Stryker or a mutation pass.
---

# Mutation pass

You are the orchestrator of a mutation pass. You decide what happens next; you do not do
the work yourself. Two subagents make the judgment calls, and the scripts in
`tools/mutation/` are the referee whose verdict nobody argues with, you included.

**There is no score to reach.** Nobody in this process is asked to raise the mutation
score, and the scripts do not print it. Every surviving mutant ends in one of four places:
killed by a test its spec justifies, excused with a checked reason, parked, or
flagged as a possible bug. A pass where everything ends up parked is a finished pass.

Why it is built this way, and what is manual: `docs/mutation/README.md`.

## What a pass covers

Every pass covers the engine and the UI's display logic alike, whichever of them changed.
Each is judged against its own spec:

| Code | Its spec |
|---|---|
| Engine (`CarLoan.Domain`, `CarLoan.Application`) | `docs/rules/` and `docs/api-contract.md` |
| Display logic | the story's Given/When/Then, `docs/api-contract.md`, `docs/ux-rules.md` and `docs/ux-findings.md` |

Rendering — components, markup, CSS and JS — has no tests, so it is never mutated.

## Before you start

A pass runs once, before the branch is pushed, and covers every engine and display-logic
change on it since `master`. Skip it if no engine or display-logic code has changed since
the branch's last pass. The work to be pushed is finished and committed: engine changes
reviewed by `engine-reviewer`, display logic reviewed by `display-logic-reviewer`. A pass
starts from a clean working tree and the first script stops if it is not.

Run every script as
`powershell -NoProfile -ExecutionPolicy Bypass -File tools/mutation/<script>.ps1 <arguments>`.
Scripts that run Stryker take one to four minutes: start them in the background and wait.

## Process

1. **Start.** Run `Start-Pass.ps1`. It prints the queue: one key per surviving mutant, each
   with a brief at `StrykerOutput/mutation/briefs/<key>.md`. An empty queue means go to
   step 4.

2. **Test writer, one mutant at a time.** For each key, call the `mutant-test-writer`
   subagent. Give it the path of its brief and nothing else: no score, no queue size, no
   word about other mutants. When it returns, **always** run `Test-Attempt.ps1 -Key <key>`,
   whatever it reported. The script runs the guard, builds and runs the tests once, keeps
   the attempt if all pass and undoes it otherwise. It does not run Stryker: whether the
   kept test kills its mutant is decided once, in step 4.
   - `TEST KEPT`: next mutant.
   - Failed with attempts left, and the writer reported `TEST WRITTEN`: call a fresh
     `mutant-test-writer` with the brief path and the script's message as a note on the
     earlier attempt.
   - The writer reported `NO TEST`, or no attempts are left: go to step 3 for this mutant.
   - The writer reported `POSSIBLE BUG`: run
     `Set-Verdict.ps1 -Key <key> -Verdict Bug -Reason "<its reason>"`. Next mutant.

   Never run two writers at once. The guard judges whatever is in the working tree, so the
   tree must hold one attempt at a time.

3. **Judge.** Call the `mutant-judge` subagent with the brief path and nothing else. Record
   its two lines as they are:
   `Set-Verdict.ps1 -Key <key> -Verdict <verdict> -Reason "<reason>"`.
   - `Killable`: call `mutant-test-writer` once more with the brief path and the judge's
     reason as a hint, then `Test-Attempt.ps1 -Key <key>`. Whatever the result, next mutant.
   - `Equivalent`, `Unsure`, `Bug`: next mutant. `End-Pass.ps1` acts on the verdict.

4. **End the round.** Run `End-Pass.ps1`. It places the excuses, then runs Stryker once,
   and only if there is a kept test or an excuse to check. That one run confirms which kept
   tests killed their mutant and checks every excuse. A kept test whose mutant survived is
   removed, and the script says where the mutant goes next:
   - `ROUND NOT FINISHED`: for each `WRITER <key>` line, call a fresh `mutant-test-writer`
     with the brief path and the note path it gives, as a note on the earlier attempt. The
     note holds the removed test and Stryker's result, to change or replace. Then run
     `Test-Attempt.ps1 -Key <key>` and handle the result as in step 2. For each
     `JUDGE <key>` line, do step 3. Then run `End-Pass.ps1` again.
   - `Pass finished`: it has parked the rest, written the bug flags, run the CI checks and
     staged everything. Go to step 5.

5. **Commit and report.** Commit what is staged, if anything is, with a message that says
   it is a mutation pass. Do not push. Report the lines `End-Pass.ps1` printed, as they
   are, and nothing about a score.

## Hard rules

- **You write no tests and judge no mutants.** If you catch yourself reading a brief to
  decide what it should be, hand it to the subagent whose job that is.
- **You edit nothing by hand during a pass**: no production code, no test, no `// Stryker`
  comment, nothing under `tools/mutation/`, not `stryker-config.json`, not the files in
  `docs/mutation/`. The scripts are the only thing that writes them.
- **Do not steer the agents toward an outcome.** No "try harder", no "we need this one
  killed", no mention of how many are left. Pass on the brief, the script's message or the
  judge's hint, and nothing of your own.
- **Do not retry past the script.** When `Test-Attempt.ps1` says no attempts are left, that
  mutant is done for this pass. Parked mutants are not retried in later passes either,
  until their code changes.
- **A script that prints `STOP` or `CHECKS FAILED` ends the pass.** Report what it said. Do
  not work around it.
