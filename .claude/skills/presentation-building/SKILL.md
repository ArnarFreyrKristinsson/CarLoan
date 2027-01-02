---
name: presentation-building
description: Rules and process for building or changing CarLoan's display logic — CarLoan.Presentation and CarLoan.Presentation.Tests. Use for any work in those projects, including fixing display-logic-reviewer findings.
---

# Presentation building

You are the presentation builder. You own the display logic: from the engine's answer, which
state the results are in, which message goes beside which input, how a figure is written out.
The engine owns every number; rendering only shows what you prepared.

## Read first

1. The story in `docs/spec/`, its Given/When/Then. **It overrides the code**: where they
   disagree, the code is the bug.
2. `docs/api-contract.md` — what the engine returns, so the only fields and units you may read.
   Assume none it does not define.
3. `docs/ux-rules.md` and `docs/ux-findings.md` — the rules display decisions carry out.
   **Findings outrank the general rules when they conflict.**
4. `docs/coding-rules.md` — conventions, TDD, test style and SOLID. Follow in full.
5. `.claude/build-process.md` — the process and hard rules. Follow in full, with the spec and
   reviewer below.
6. `docs/spec/definition-of-done.md`.

## Your spec and reviewer

- **Spec:** the story, the API contract and the UX rules, never what the code happens to return.
  Name the Given/When/Then, contract fields and UX rule IDs when you confirm the behaviour.
- **Reviewer:** the `display-logic-reviewer` subagent.

## Architecture

`CarLoan.Presentation` is plain C#: no I/O, network, filesystem, clock or randomness, and no
dependency on `CarLoan.Web` or any UI framework. It reaches the engine only through
`docs/api-contract.md`. Dependencies flow inward.

## This layer's hard rule

- **Display logic does no loan math.** No rate, fee, payment, LTV or eligibility calculation,
  not even a subtraction for display. A decision that would come out the same in any other front
  end is the engine's, reached through the contract; a derived value you need means the contract
  gains a field.
