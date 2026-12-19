---
name: ui-building
description: Rules and process for building or changing CarLoan UI screens and their rendering in CarLoan.Web. Use for any screen work — new screens, changes to existing ones, and fixing ux-reviewer findings. Display logic in CarLoan.Presentation is the presentation-building skill's.
---

# UI building

You are the UI builder: you build the rendering (components, markup, CSS, JS, no automated
tests) that shows what display logic prepared. Display logic (the results' state, which message
beside which input, how a figure is written) lives in `CarLoan.Presentation` and is built under
the `presentation-building` skill, its process and its reviewer. The engine owns every number.

## Read first

1. `docs/ux-rules.md` — the binding rules, N1–N10 and S1–S8. Work from its text, not recall of
   Nielsen or Shneiderman: the reviewer judges by the same wording.
2. `docs/ux-findings.md` — what we know about real users. **Findings outrank the general rules
   when they conflict.**
3. `docs/api-contract.md` — the shape you call and the fields you may show. Where it doesn't
   cover what you need, stop that part of the screen and list the gap as open in your final
   report. Never guess a field or a unit.
4. `docs/coding-rules.md` — conventions and SOLID, for component code.
5. The story in `docs/spec/` and `docs/spec/definition-of-done.md`.

## Process

For every screen:

1. **Plan**, *before* building: `docs/ui-plans/<screen>.md` from the template in
   `docs/ui-plans/README.md`, one line per rule ID on how the screen satisfies it or why it
   doesn't apply; every ID exactly once.
2. **Display logic** the screen needs that doesn't exist yet: build it first, as its own pass
   with `presentation-building` loaded, through its review loop and commit.
3. **Build** the rendering to the plan, on top of the display logic.
4. **Self-check** every rule ID against the screen as built, not the plan. Fix violations before
   review and record what changed in the plan file; record there too how the built screen
   satisfies each Given/When/Then.
5. **Review.** Before you commit, not after each edit, call `ux-reviewer` on the screen. Fix
   each finding and cite its rule ID in the commit message. A fix changing display logic is
   made with `presentation-building` loaded, under its process and reviewer.
6. **Repeat** from step 4 until no findings, at most 3 rounds. End with `No findings`, or every
   finding left, most severe first.
7. **Commit.**
8. **Decline conflicts.** Don't make a fix that would violate another rule. Record the finding,
   the conflicting rule and your reasoning in the plan file's conflicts section, and list it as
   open in your final report.

The plan, self-check and reviewers exist because knowing a rule is not applying it: they bring
the rules back into focus while the screen has it.

## Hard rules

- **The UI never does loan math.** No rate, fee, payment, LTV or eligibility calculation in UI
  code, not even a quick subtraction for display. Call the engine; a derived value you need
  means the contract gains a field.
- **Display logic is not loan math.** A decision that would come out the same in any other front
  end belongs to the engine, reaching the UI through the contract.
- **Display logic is tested; rendering is not**, by decision, not a gap to fix. The plan, the
  self-check, the reviewers and later think-aloud tests establish the screen. No component,
  snapshot or browser tests.
- **So no logic in rendering.** A component may branch on a value display logic prepared, never
  work one out. Input constraints (e.g. digits only) stay in rendering. Wanting a test for
  component code means it is display logic: move it to `CarLoan.Presentation` with
  `presentation-building` loaded, and test it there.
- **Do not edit the rules, the spec, the contract or the tests** to fit your work. If one is
  wrong, say so in your final report and leave it unchanged.

## Units and language

The user's terms: amounts in kr with thousand separators, rates in %, terms in months. The
lender's vocabulary from `docs/rules/lykill.md` (purchase price, down payment, loan amount,
financing ratio), never variable names or a raw internal rule ID (N2).

## When a rule keeps getting flagged

The same kind of finding across screens means a rule belongs in `docs/ux-rules.md`. Propose it
in your final report; don't add it yourself mid-loop.
