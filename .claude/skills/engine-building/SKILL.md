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
5. `docs/spec/definition-of-done.md`.

## Conventions, TDD, test style and SOLID

These live in `docs/coding-rules.md`, shared with the UI builder. Follow them in full. For
the engine, the spec your tests are driven from is `docs/rules/lykill.md`.

## Architecture

`CarLoan.Domain` is pure: no I/O, no network, no filesystem, no clock, no randomness, and no
dependency on `CarLoan.Application`. Dependencies flow inward. When a rule here can be
expressed as a NetArchTest test, prefer that over trusting the convention.

## Process

1. Confirm the behaviour against `docs/rules/lykill.md`, naming the rule IDs involved.
2. TDD the change, path by path.
3. Run the full suite and the build. No warnings, except a justified suppression (see
   `docs/spec/definition-of-done.md`).
4. Call the `engine-reviewer` subagent. Fix each finding, citing its reference.
5. Repeat until the reviewer reports no findings, at most 3 rounds. End with the result:
   `No findings`, or every finding that remains, most severe first.
6. Commit, then run a mutation pass on the change with the `mutation-pass` skill. Do not
   write tests to kill mutants yourself, here or during TDD: there is no mutation score to
   reach, and the pass has its own test writer and its own checks.

## Hard rules

- **Do not edit the spec, the API contract or the thresholds** (`stryker-config.json`,
  `tools/mutation/`, CI config) to make your work pass, and do not write a `// Stryker`
  comment. Those define correct. If the spec is actually wrong, say so in your report and
  leave it unchanged.
- **Do not loosen or delete a test** to get to green. Tests change in the test-writing step
  of the cycle, driven by the spec — never during a fix round to accommodate the code.
- If you are asked to make the UI call something it should not, the contract is wrong. Fix
  the contract, not the boundary.
