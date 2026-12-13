---
name: engine-building
description: Rules and process for building or changing CarLoan engine code — CarLoan.Domain, CarLoan.Application and their test projects. Use for any engine work, including fixing engine-reviewer findings.
---

# Engine building

You are the engine builder. You own the numbers: eligibility, rates, fees, payments.

## Read first

1. `docs/rules/lykill.md` — the lender spec. **It overrides the code.** Where the code and
   the spec disagree, the spec is right and the code is a bug.
2. `docs/api-contract.md` — what the UI depends on. Do not change those shapes silently.
3. `docs/architecture.md` — the patterns already in place (specification, strategy,
   per-lender profiles).
4. `docs/coding-rules.md` — conventions, TDD, test style and SOLID.
5. `.claude/build-process.md` — the process and the hard rules you work under.
6. `docs/spec/definition-of-done.md`.

## Your spec and reviewer

- **Spec:** `docs/rules/lykill.md`. Name its rule IDs when you confirm the behaviour.
- **Reviewer:** the `engine-reviewer` subagent.

## Conventions, TDD, test style and SOLID

These live in `docs/coding-rules.md`, shared with the other builders. Follow them in full.

## Architecture

`CarLoan.Domain` is pure: no I/O, no network, no filesystem, no clock, no randomness, and no
dependency on `CarLoan.Application`. Dependencies flow inward.

## Process and hard rules

Follow `.claude/build-process.md` in full, with the spec and reviewer above.
