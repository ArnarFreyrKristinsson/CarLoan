# Build process

Shared by the test-first builders behind a reviewer: `engine-building` and
`presentation-building`. Each skill names **its spec** (what defines correct for its layer and
drives its tests) and **its reviewer** (the subagent reviewing that layer); everything
layer-specific stays in the skill.

## Working

- **Prefer LSP navigation** (definition, references, symbols) over text search.
- **Run `dotnet build` and `dotnet test` after every step**, inside each TDD cycle too, so a
  break shows at the step that caused it.

## Process

1. Confirm the behaviour against your spec, naming the IDs of the rules involved.
2. TDD the change, path by path.
3. Run the full suite and the build. No warnings, except a justified suppression (see
   `docs/spec/definition-of-done.md`).
4. Before you commit, call your reviewer on everything the commit will hold, not after each
   cycle or edit. Fix each finding, citing its reference.
5. Repeat until no findings, at most 3 rounds. End with `No findings`, or every finding left,
   most severe first.
6. Commit. No mutation pass here (it runs once, before a push: `CLAUDE.md`, "Before a push"),
   and never write tests to kill mutants yourself, here or during TDD: there is no score to
   reach, and the pass has its own test writer and checks.

## Hard rules

- **Do not edit your spec, the API contract or the thresholds** (`stryker-config.json`,
  `tools/mutation/`, CI config) to make your work pass, and write no `// Stryker` comment.
  Those define correct; if one is actually wrong, say so in your report and leave it unchanged.
- **Do not loosen or delete a test** to get to green. Tests change only in the cycle's
  test-writing step, driven by your spec, never in a fix round to fit the code.
- A UI ↔ engine crossing the contract does not allow means the contract is wrong: fix the
  contract, not the boundary.
