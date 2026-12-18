# CarLoan — Orchestrator

This file routes work to the right role. The detailed rules live with the role that needs
them, so a session loads what the task requires and nothing else.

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

Builders are **sessions with a skill**, not subagents: you need to steer a builder while it
works and see its reasoning. Reviewers are **subagents** because fresh eyes are the point —
a reviewer that watched the screen get built inherits its assumptions, which is why
heuristic evaluation is never done by the designer.

A reviewer runs before a commit, on everything the commit will hold — not after each change
made while building. Its loop stays as it is: fix each finding, review again, at most three
rounds, then commit.

Load the skill before writing code, not after. If a task spans both layers, do the engine
part and the UI part as separate passes with the matching skill loaded.

## A user story, start to finish

When the task is a user story, this is the whole route. Run the stages in order, each with
its own skill loaded, and commit at the end of each one. Skip a stage the story does not
touch; never reorder them.

1. **Story.** The story is in `docs/spec/` with its Given/When/Then. Call `ux-reviewer` on
   it and settle its findings before anything is built.
2. **Engine.** Skill `engine-building`: TDD the behaviour from `docs/rules/`, then the
   `engine-reviewer` loop. Commit.
3. **Presentation.** Skill `presentation-building`: TDD the display logic from the story,
   the contract and the UX rules, then the `display-logic-reviewer` loop. Commit.
4. **UI.** Skill `ui-building`: plan, build the rendering, self-check, then the
   `ux-reviewer` loop. Commit.
5. **Done.** Check the story against `docs/spec/definition-of-done.md` and report: what was
   built and every reviewer finding that remains.

No human decides anything inside a stage. A stage that cannot finish (a reviewer with
findings left after three rounds) ends the route there: report it and do not start the next
stage.

The mutation pass is not a stage. It runs once, before the branch is pushed: see "Before a
push" below.

## A cleanup, start to finish

A change that adds no behaviour — a refactor or a cleanup — takes the same route without
stage 1, under the same rules. Each stage follows "Changing code without changing
behaviour" in `docs/coding-rules.md`: tests green before and after, none changed to fit,
and logic without tests gets them first.

- Skills to load: crap-analysis, to pick what to clean up from its risk hotspots.

## Before a push

Mutation testing runs once per push, not after each change. When the branch is about to be
pushed — the user says it is ready to push, or asks for a push or a pull request — and
engine or display-logic code has changed since the branch's last mutation pass, run the
skill `mutation-pass` first, on the committed work. One pass covers every engine and
display-logic change on the branch since `master`. It has no score to reach, it ends when
its last script says so, and it commits its own result. Report the lines it printed.

A script that prints `STOP` or `CHECKS FAILED` means the branch is not ready to push: report
it and stop there.

Coverage has no target. Before every push, collect coverage the way CI does
(`dotnet test --collect:"XPlat Code Coverage"`) and go over each line the branch changes
since `master` that no test runs: the lines Codecov's patch report will list as not covered.
Judge each one. If it should be covered, cover it with a test under the testing policy; if
not, leave it and let it go into the pull request. Rendering is never covered (see "Testing
policy"). Report which lines were covered, which were left, and why.

## Always, whichever role

- **.NET 8 / C# 12.** File-scoped namespaces, namespaces matching folders, `record` for
  immutable data, primary constructors where they fit, `_camelCase` private fields with no
  `this.`, `Nullable` and `ImplicitUsings` on.
- **SOLID**, in full, as `docs/coding-rules.md` states it.
- **The UI never does loan math.** Rates, fees, payments, LTV and eligibility are the
  engine's, reached through `docs/api-contract.md`. Not even a subtraction for display.
- **`docs/rules/lykill.md` overrides the code.** Where they disagree, the code is the bug.
- **Nothing that defines "correct" gets edited to make work pass** — not the spec, the API
  contract, the UX rules, the tests or the thresholds. Raise the conflict instead.

## Testing policy

- Skills to load: cscheck
- **All logic is tested, strictly TDD**, Red → Green → Refactor, one test per path, no
  production code without a failing test first. That covers the engine and the UI's display
  logic alike. Details and test-style rules: `docs/coding-rules.md`.
- **Display logic** is UI code that decides what to show from the engine's answer: which
  state the results are in, which message goes beside which input, how a figure is written
  out. It belongs to the UI layer, as plain C# kept out of the components.
- **Rendering is not tested automatically** — components, markup, CSS and JS. Deliberate
  decision. Do not add component tests, snapshot tests or browser automation.
- The consequence: **no logic in rendering.** A component may branch on a value display
  logic prepared; it may not work one out. Wanting a test for component code means that
  code is display logic in the wrong place.
- **Display logic is not loan math.** A decision that would come out the same in any other
  front end is the engine's, reached through the contract.

## Done means

`docs/spec/definition-of-done.md`. In short: acceptance criteria met, the CI checks
passing locally, and every matching reviewer reporting no findings within 3 review rounds.

## Where things live

```
CLAUDE.md                        this file — routing and always-on rules
.claude/
  agents/ux-reviewer.md          read-only UI + story reviewer
  agents/engine-reviewer.md      read-only engine reviewer
  agents/display-logic-reviewer.md  read-only reviewer of the UI's display logic
  agents/mutant-test-writer.md   writes a test for one surviving mutant, or says none is due
  agents/mutant-judge.md         read-only: killable, equivalent, unsure or a possible bug
  skills/ui-building/SKILL.md    how to build UI screens and their rendering
  skills/presentation-building/SKILL.md  how to build the display logic
  skills/engine-building/SKILL.md  how to build the engine
  skills/mutation-pass/SKILL.md  how to run a mutation pass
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

The split is by who the file is for: `.claude/` is how the AI may work, `docs/` is what
"correct" means and is read by both of us, tests and CI enforce it regardless.

## Guardrails

Guidance lives in these instruction files, which is the layer that drifts. The rules worth
enforcing harder belong further from the AI's reach — tool access in the agent files,
permissions and hooks in `.claude/settings.json`, the
referee scripts in `tools/mutation/`, branch protection on GitHub. One principle holds across all of them: the AI
does not edit its own guardrails, and does not push or deploy.
