# Mutation testing

How Stryker is used on the engine (`CarLoan.Domain`, `CarLoan.Application`) and the UI's display
logic, and why.

## What a pass covers

Both, each judged against its own spec ("the spec" below):

| Code | Its spec |
|---|---|
| Engine | the lender's terms in `docs/rules/`, and `docs/api-contract.md` |
| Display logic | the story's Given/When/Then, `docs/api-contract.md`, `docs/ux-rules.md` and `docs/ux-findings.md` |

Rendering (components, markup, CSS, JS) has no tests, so it is never mutated. No test asserts on
wording (`docs/coding-rules.md`), so a mutant that only changes a message, label or exception
message is parked, never killed. Formatted figures are the exception: how an amount, rate or term
is written out is tested, and such a mutant is handled like any other.

## The goal

Find tests the spec calls for that nobody wrote, without an AI chasing 100% for its own sake.

100% can't be met honestly: some mutants change the code without changing what it does. An agent
given an impossible target, unwatched, doesn't reliably say so; it reaches the number another way
(suppression comments, loosened config, tests digging into private state, rewritten production
code), all tidy in a diff, and the score stops meaning anything.

So: **nothing is asked to raise the score.** Stryker's `break` threshold is 0, so no build fails on
it; the agents never see it, the scripts never print it. A human reads it in the HTML report.

Instead, **no survivor is left unexplained.** Each ends in exactly one place:

| Ends as | Meaning |
|---|---|
| Killed | A test was added, its expected value from the spec. |
| Excused | Judged equivalent. A `// Stryker disable once` comment with the reason sits above it. |
| Parked | Not killed, not excused. Stays a survivor in the report and is not retried until its code changes. |
| Bug flag | The mutated code fits the spec better than the real code. Written to `bug-flags.md`. |

Parked is a normal ending. The suite need not be perfect, only clearly better than with no mutation
testing, and honest about what is left.

## How a pass runs

The `mutation-pass` skill runs it once, before the branch is pushed, not after each change. One pass
covers every engine and display-logic change since `master` (one per story, not per layer), and is
skipped when neither changed since the branch's last pass.

1. `Start-Pass.ps1` runs Stryker on what changed since `master` (everything, if the last full run is
   over a week old) and lists the survivors.
2. For each, `mutant-test-writer` is asked: does this change break something the spec requires? If
   so, prove it with a test.
3. `Test-Attempt.ps1` checks the attempt without Stryker (guard, build, one test run on the real
   code) and keeps it if they pass. Two attempts per mutant.
4. Survivors without a kept test go to `mutant-judge`: killable (with a concrete input, giving the
   writer one more attempt), equivalent (with the reason), unsure, or a possible bug.
5. `End-Pass.ps1` ends the round: it places the excuses, then runs Stryker once, only if there is a
   kept test or excuse to check. That run confirms which kept tests killed their mutant and checks
   every excuse. A kept test whose mutant survived is removed; the mutant goes back to the writer
   while it has attempts left (with a note holding the removed test and Stryker's result), then to
   the judge unless it has ruled, else it is parked. When nothing goes round again, the script parks
   the rest, writes bug flags, runs the CI checks and stages the result.

Stryker runs once in `Start-Pass.ps1`, then once per round in `End-Pass.ps1`. Each round uses up an
attempt or the judge's one ruling, so a pass has at most three rounds. The `Stryker Mutation
Testing` GitHub workflow runs only when started by hand, for the dashboard report.

## What each piece is there to prevent

| Piece | Prevents |
|---|---|
| No score target, `break: 0`, score never shown to agents | The impossible goal that invites gaming. |
| `ignore-methods` in `stryker-config.json` | Tests that pin exception-message wording nobody depends on. One decision, made once, instead of an agent judging each mutant. |
| Writer and judge are separate subagents | An agent grading its own work. The one that would benefit from "equivalent" is not the one who decides it. |
| The judge is read-only and gets only the code, the mutation and the spec | A low score, or the effort already spent, making "equivalent" more tempting. |
| "Unsure" is parked, never excused | Silent skips. Only a confident, argued "equivalent" becomes an excuse. |
| The guard (`Test-WriterDiff.ps1`) checks the result, not the tool calls | The writer touching production code, config, scripts or Stryker comments, using reflection or mocks, or rewriting existing tests. It holds however the edit was made. |
| Stryker confirms every kill; new tests must pass on the real code | Taking the agent's word for it, and a test that fails on correct code "killing" every mutant for free. |
| Attempts are counted by a script | Grinding away at a mutant that cannot be killed. |
| Expected values must come from the spec | Tests that freeze today's output, bugs included. |
| No test asserts on wording; formatted figures are the one kind of text that is tested | Tests that break when a message is reworded, and a pass that chases text changes. |
| A script places each excuse and re-runs Stryker to check it covers that one mutant only | A misplaced comment hiding mutants nobody judged. A comment that covers anything else is taken out again. |
| An excuse is removed when the line under it changes | An old excuse quietly covering new code. |
| The bug flag | Pinning a wrong number with a test, where it would then look verified. |
| The pass log | Slow drift that no single pass shows. |

## What is automatic and what is manual

**Automatic, every pass:** running Stryker, finding survivors, writing, checking and confirming
tests, classifying leftovers, placing, checking and removing stale excuses, parking, flagging
possible bugs, the CI checks, the pass log.

**Manual:**

| What | When | Where |
|---|---|---|
| Reviewing the setup itself: the scripts, the two agent files, the skill, the config | Once, and again when one of them changes | `tools/mutation/`, `.claude/agents/mutant-*.md`, `.claude/skills/mutation-pass/` |
| Deciding a category of mutant is noise | When a new pattern shows up, e.g. the engine starts logging | `ignore-methods` in `stryker-config.json` |
| Reading bug flags | Whenever you like; they are rare | `docs/mutation/bug-flags.md` |
| Reading the score and the excuse trend | Whenever you like | The HTML report, `docs/mutation/log.md` |

Not automated on purpose: pushing, merging, and any change to the rules of the process.

## What we chose to accept

- **About one excuse in thirty may be wrong**: the error rate Meta's study measured for confident
  "equivalent" calls, on other code and an older model. Excuses are trusted without a human reading
  each; the excuse count in the pass log shows if they pile up.
- **A writer learns its test missed only at the end of the round**, when Stryker checks kills. A
  miss is removed and handed back to change or replace next round. `Test-Attempt.ps1` records the
  exact lines each attempt added and `End-Pass.ps1` takes those out; if they aren't found exactly
  once, it removes nothing and reports `CHECKS FAILED`.
- **Tests still describe the code as it is.** The bug flag catches some existing bugs, not all.
- **The referee runs on the agents' machine.** A script can't be argued with, but an agent with a
  shell set on defeating it could; nothing gives one a reason to, and the diff would show it.

## Settings

`tools/mutation/settings.json`. Changed by hand; never by an agent.

| Setting | Meaning |
|---|---|
| `sinceTarget` | The branch a normal pass compares against. |
| `fullRunMaxAgeDays` | A pass mutates everything when the last full run is older than this. |
| `attemptsPerMutant`, `hintedAttempts` | Tries the writer gets, and extra tries after a "killable" verdict. |
| `autoExcuseEquivalent` | `false` parks "equivalent" verdicts instead of excusing them. |

## Files

```
stryker-config.json            what Stryker ignores; break threshold 0
tools/mutation/*.ps1           the referee scripts
tools/mutation/settings.json   the settings above
tools/mutation/state/          excuses and parked mutants, as JSON
docs/mutation/log.md           one line per pass
docs/mutation/bug-flags.md     possible bugs
StrykerOutput/mutation/        one pass's working files and reports (not in git)
```

Sources: Google's "Practical Mutation Testing at Scale", Meta's "Mutation-Guided LLM-based Test
Generation at Meta" (FSE 2025), "Large Language Models for Equivalent Mutant Detection" (ISSTA
2024), and ImpossibleBench (2025).
