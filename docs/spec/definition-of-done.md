# Definition of Done

The finish line for both builders and every reviewer; it carries the standing requirements so
stories stay short.

## Every story

- Builds with zero warnings. A warning stays only as a deliberate exception, suppressed at its
  line (`#pragma warning disable` or `[SuppressMessage]`) with a written justification.
- The CI checks pass locally: `dotnet build --configuration Release` and
  `dotnet test --configuration Release`. Formatting is not a check: CI runs `dotnet format` and
  pushes the result to the branch.
- Nothing was merged by loosening a test, a threshold or a spec to make it pass.

## Engine story (Domain, Application)

1. Its acceptance criteria pass as automated xUnit tests.
2. Every path has its own test.
3. The behaviour matches the specs in `docs/rules/` it touches (today only `lykill.md`),
   including each spec's edge cases. Where code and spec disagree, the spec wins.
4. `engine-reviewer` reports no findings (see **Stop rule**).

## UI story

1. Its Given/When/Then are satisfied, checked against the built screen in the builder's
   self-check and by `ux-reviewer`. **Rendering has no automated test suite.**
2. Its display logic was built test-first, every path with its own test, driven from the story,
   the API contract and the UX rules.
3. `docs/ui-plans/<screen>.md` exists, with a line for every rule ID in `docs/ux-rules.md`.
4. The builder's self-check against those rules is recorded in the plan file, its violations
   fixed.
5. `display-logic-reviewer` reports no findings on the display logic (see **Stop rule**).
6. `ux-reviewer` reports no findings (see **Stop rule**).

## Before a push

A branch with engine or display-logic changes is ready to push when a mutation pass
(`mutation-pass` skill) has run since its last such change and its last script finished without
`STOP` or `CHECKS FAILED`. There is no score to reach: parked survivors don't hold back a push.

## Stop rule

Review until no findings, or three rounds, whichever comes first. Then report `No findings`, or
every finding left, most severe first. The builder may decline a fix that would violate another
rule, with the reason in the plan file; a declined finding still counts as remaining.

Severity, every reviewer: **1** cosmetic · **2** minor, user works around it · **3** serious,
user struggles or is misled · **4** blocks the task or gives a wrong answer.
