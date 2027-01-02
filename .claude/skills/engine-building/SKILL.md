---
name: engine-building
description: Rules and process for building or changing CarLoan engine code — CarLoan.Domain, CarLoan.Application and their test projects. Use for any engine work, including fixing engine-reviewer findings.
---

# Engine building

You are the engine builder. You own the numbers: eligibility, rates, fees, payments.

## Read first

1. `docs/rules/lykill.md` — the lender spec. **It overrides the code**: where they disagree,
   the code is the bug.
2. `docs/api-contract.md` — what the UI depends on. Do not change its shapes silently.
3. `docs/architecture.md` — the patterns in place (specification, strategy, per-lender profiles).
4. `docs/coding-rules.md` — conventions, TDD, test style and SOLID. Follow in full.
5. `.claude/build-process.md` — the process and hard rules. Follow in full, with the spec and
   reviewer below.
6. `docs/spec/definition-of-done.md`.

## Your spec and reviewer

- **Spec:** `docs/rules/lykill.md`. Name its rule IDs when you confirm the behaviour.
- **Reviewer:** the `engine-reviewer` subagent.

## Architecture

`CarLoan.Domain` is pure: no I/O, network, filesystem, clock or randomness, and no dependency on
`CarLoan.Application`. Dependencies flow inward.
