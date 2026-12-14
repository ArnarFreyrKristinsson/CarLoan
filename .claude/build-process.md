# Build process

The process and hard rules shared by the builders that work test-first behind a reviewer:
`engine-building` and `presentation-building`. Each skill names two things this file refers
to:

- **its spec** — what defines correct for that layer, and what its tests are driven from;
- **its reviewer** — the subagent that reviews that layer.

Everything layer-specific — what to read, the architecture, rules only one layer has — stays
in the skill.

## Working

- **Prefer LSP navigation** — go to definition, find references, symbols — over text search
  when finding where code is defined or used.
- **Run `dotnet build` and `dotnet test` after every step**, below and inside each TDD
  cycle, so a break shows up at the step that caused it.

## Process

1. Confirm the behaviour against your spec, naming the IDs it uses for the rules involved.
2. TDD the change, path by path.
3. Run the full suite and the build. No warnings, except a justified suppression (see
   `docs/spec/definition-of-done.md`).
4. Before you commit, call your reviewer on everything the commit will hold, not after
   each TDD cycle or edit. Fix each finding, citing its reference.
5. Repeat until the reviewer reports no findings, at most 3 rounds. End with the result:
   `No findings`, or every finding that remains, most severe first.
6. Commit. Do not run a mutation pass here: it runs once, before the branch is pushed
   (`CLAUDE.md`, "Before a push"). Do not write tests to kill mutants yourself, here or
   during TDD: there is no mutation score to reach, and the pass has its own test writer and
   its own checks.

## Hard rules

- **Do not edit your spec, the API contract or the thresholds** (`stryker-config.json`,
  `tools/mutation/`, CI config) to make your work pass, and do not write a `// Stryker`
  comment. Those define correct. If one of them is actually wrong, say so in your report and
  leave it unchanged.
- **Do not loosen or delete a test** to get to green. Tests change in the test-writing step
  of the cycle, driven by your spec — never during a fix round to accommodate the code.
- If you are asked to cross the UI ↔ engine boundary in a way the contract does not allow,
  the contract is wrong. Fix the contract, not the boundary.
