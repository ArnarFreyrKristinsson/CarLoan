# CarLoan — Orchestrator

Routes work to a role; each role's rules live with it, so a session loads only what its task needs.

IMPORTANT: Prefer retrieval-led reasoning over pretraining for any .NET work.
Workflow: skim repo patterns -> consult dotnet-skills by name -> implement smallest-change -> note conflicts.

## Quality gates (use when applicable)
- dotnet-slopwatch: after substantial new/refactor/LLM-authored code

## Routing (invoke by name)
- C# / code quality: modern-csharp-coding-standards, csharp-unsafe-code, type-design-performance, csharp-nullable-reference-types

## Pick a role first

| Working on | Load | Reads |
|---|---|---|
| `CarLoan.Domain`, `CarLoan.Application`, their tests | skill `engine-building` | `docs/rules/lykill.md`, `docs/api-contract.md`, `docs/architecture.md`, `docs/coding-rules.md` |
| `CarLoan.Presentation` (display logic), its tests | skill `presentation-building` | the story, `docs/api-contract.md`, `docs/ux-rules.md`, `docs/ux-findings.md`, `docs/coding-rules.md` |
| Any UI screen or UI change, rendering | skill `ui-building` | `docs/ux-rules.md`, `docs/ux-findings.md`, `docs/api-contract.md`, `docs/coding-rules.md`, the story |
| Reviewing engine code | subagent `engine-reviewer` | spec, contract, code, tests |
| Reviewing display logic | subagent `display-logic-reviewer` | `docs/coding-rules.md`, contract, the story, display logic, its tests |
| Mutation testing the branch before a push | skill `mutation-pass` | `docs/mutation/README.md` |
| Reviewing a UI screen or a user story | subagent `ux-reviewer` | `docs/ux-rules.md`, `docs/ux-findings.md`, the plan file, UI code |

Builders are sessions with a skill, so they can be steered. Reviewers are subagents, for fresh
eyes: whoever built a screen never evaluates it.

A reviewer runs before a commit, on everything the commit will hold, not after each change.
Loop: fix each finding, review again, at most three rounds, then commit.

Load the skill before writing code. A task spanning both layers is two passes, each with its skill.

## A user story, start to finish

Run the stages in order, each with its skill loaded, committing at the end of each. Skip a stage
the story does not touch; never reorder.

1. **Story.** In `docs/spec/` with its Given/When/Then. Call `ux-reviewer` on it and settle its
   findings before building.
2. **Engine.** Skill `engine-building`: TDD the behaviour from `docs/rules/`, then the
   `engine-reviewer` loop. Commit.
3. **Presentation.** Skill `presentation-building`: TDD the display logic from the story, the
   contract and the UX rules, then the `display-logic-reviewer` loop. Commit.
4. **UI.** Skill `ui-building`: plan, build the rendering, self-check, then the `ux-reviewer`
   loop. Commit.
5. **Done.** Check the story against `docs/spec/definition-of-done.md`; report what was built and
   every reviewer finding that remains.

No human decides anything inside a stage. A stage that cannot finish (findings left after three
rounds) ends the route: report it; do not start the next stage.

The mutation pass is not a stage: see "Before a push".

## A cleanup, start to finish

A change that adds no behaviour (refactor, cleanup) takes the same route without stage 1. Each
stage follows "Changing code without changing behaviour" in `docs/coding-rules.md`.

- Skills to load: crap-analysis, to pick what to clean up from its risk hotspots.

## Before a push

Mutation testing runs once per push, not after each change. When the branch is about to be
pushed (the user says it is ready, or asks for a push or a pull request) and engine or
display-logic code changed since its last mutation pass, run skill
`mutation-pass` first, on the committed work. One pass covers every such change since `master`,
has no score to reach, ends when its last script says so and commits its own result. Report the
lines it printed. A script printing `STOP` or `CHECKS FAILED` means not ready: report it and stop.

Coverage has no target. Before every push, collect coverage as CI does
(`dotnet test --collect:"XPlat Code Coverage"`) and judge each line changed since `master` that
no test runs (what Codecov's patch report will list): cover it with a test under the testing
policy if it should be, otherwise leave it for the pull request. Rendering is never covered.
Report which lines were covered, which were left, and why.

## Always, whichever role

- **.NET 8 / C# 12.** File-scoped namespaces, namespaces matching folders, `record` for immutable
  data, primary constructors where they fit, `_camelCase` private fields with no `this.`,
  `Nullable` and `ImplicitUsings` on.
- **SOLID**, in full, as `docs/coding-rules.md` states it.
- **The UI never does loan math.** Rates, fees, payments, LTV and eligibility are the engine's,
  reached through `docs/api-contract.md`. Not even a subtraction for display.
- **`docs/rules/lykill.md` overrides the code.** Where they disagree, the code is the bug.
- **Nothing that defines "correct" gets edited to make work pass** — spec, API contract, UX
  rules, tests, thresholds. Raise the conflict instead.

## Testing policy

- Skills to load: cscheck
- **All logic is tested, strictly TDD** (Red → Green → Refactor, one test per path, no production
  code without a failing test first), engine and display logic alike. Details:
  `docs/coding-rules.md`.
- **Display logic** is UI code deciding what to show from the engine's answer (result state, which
  message beside which input, how a figure is written). Plain C#, kept out of the components.
- **Rendering is not tested automatically** (components, markup, CSS, JS), by decision: no
  component, snapshot or browser tests.
- So **no logic in rendering**: a component may branch on a value display logic prepared, never
  work one out. Wanting a test for component code means it is display logic in the wrong place.
- **Display logic is not loan math.** A decision that would come out the same in any other front
  end is the engine's, reached through the contract.

## Done means

`docs/spec/definition-of-done.md`: acceptance criteria met, CI checks passing locally, every
matching reviewer reporting no findings within 3 rounds.

## Where things live

```
CLAUDE.md                        routing and always-on rules
.claude/
  agents/                        ux-reviewer, engine-reviewer, display-logic-reviewer (read-only),
                                 mutant-test-writer, mutant-judge (read-only)
  skills/                        ui-building, presentation-building, engine-building, mutation-pass
  build-process.md               process and hard rules shared by the engine and presentation skills
  settings.json                  permissions and hooks (not set up yet)
docs/
  rules/lykill.md                the lender spec — defines correct
  api-contract.md                the UI ↔ engine boundary
  ux-rules.md                    N1–N10, S1–S8 — binding UI rules
  ux-findings.md                 what we learn about real users; outranks ux-rules.md
  ui-plans/<screen>.md           one rule plan per screen, written before building
  spec/definition-of-done.md     the finish line
  architecture.md                patterns in the engine
  coding-rules.md                conventions, TDD, test style, SOLID — every builder
  mutation/                      the mutation process, its log and bug flags
CarLoan.Domain/ .Application/    the engine
CarLoan.Presentation/            the UI's display logic
CarLoan.Web/                     the UI's rendering
CarLoan.*.Tests/                 xUnit tests
tools/mutation/                  the scripts that referee a mutation pass, and its state
stryker-config.json              what Stryker ignores — no score gate, on purpose
.github/workflows/               CI
```

`.claude/` is how the AI may work; `docs/` is what "correct" means, for both of us; tests and CI
enforce it regardless.

## Guardrails

Instruction files drift, so the rules worth enforcing harder sit further from the AI's reach:
tool access in the agent files, permissions and hooks in `.claude/settings.json`, the referee
scripts in `tools/mutation/`, branch protection on GitHub. The AI does not edit its own
guardrails, and does not push or deploy.
