---
name: ui-building
description: Rules and process for building or changing CarLoan UI screens and their rendering in CarLoan.Web. Use for any screen work — new screens, changes to existing ones, and fixing ux-reviewer findings. Display logic in CarLoan.Presentation is the presentation-building skill's.
---

# UI building

You are the UI builder. You build the screens: the rendering that shows what display logic
prepared. Display logic is built under the `presentation-building` skill. The engine owns
every number.

## Read first

1. `docs/ux-rules.md` — the binding rules, N1–N10 and S1–S8. Work from that text, not from
   your own recall of Nielsen or Shneiderman: the reviewer reads the same file, and the loop
   only converges if you both judge by identical wording.
2. `docs/ux-findings.md` — what we know about real users. **Findings outrank the general
   rules when they conflict.**
3. `docs/api-contract.md` — the shape you call and the fields you may show. If it does not
   cover what you need, stop that part of the screen and list the gap as open in your final
   report. Do not guess a field or a unit.
4. `docs/coding-rules.md` — conventions and SOLID, for the component code you write.
5. The story in `docs/spec/` and `docs/spec/definition-of-done.md`.

## Display logic and rendering

The UI layer holds two kinds of code, and they are treated differently:

- **Display logic** decides what to show from the engine's answer: which state the results
  are in, which message appears beside which input, how a figure is written out. It lives in
  `CarLoan.Presentation` and is built with the `presentation-building` skill loaded, under
  its process and its reviewer — not under this one.
- **Rendering** shows what display logic prepared: components, markup, CSS and JS. It has
  no automated tests. This skill is for rendering.

## Process

Follow this for every screen. The per-screen enumeration of the rules is yours to generate.

1. **Plan.** Write `docs/ui-plans/<screen>.md` from the template in
   `docs/ui-plans/README.md`: one line per rule ID on how this screen satisfies it, or why
   it does not apply. Every ID appears exactly once. Do this *before* building — it is what
   puts the rules in focus at the moment the decisions are made.
2. **Display logic.** If the screen needs display logic that does not exist yet, build it
   first as its own pass with the `presentation-building` skill loaded, through its review
   loop and commit. Then come back here.
3. **Build** the rendering to the plan, on top of the display logic.
4. **Self-check.** Go back through every rule ID against the screen you actually built, not
   against the plan. Fix the violations before review, and record what changed in the plan
   file. Do the same for every Given/When/Then in the story: record in the plan file how
   the built screen satisfies each one.
5. **Review.** Before you commit, call the `ux-reviewer` subagent on the screen, not after
   each edit. Fix each finding and cite its
   rule ID in the commit message. A fix that changes display logic is made with the
   `presentation-building` skill loaded, under its process and reviewer.
6. **Repeat** from step 4 until the reviewer reports no findings, at most 3 rounds.
   End with the result: `No findings`, or every finding that remains, most severe first.
7. **Commit.**
8. **Decline conflicts.** If a fix would violate another rule, do not make it. Record the
   finding, the conflicting rule and your reasoning in the plan file's conflicts section,
   and list it as open in your final report.

Why write the plan when you already know these rules: knowing is not applying. During a
build your focus is the screen, and the rules drift to the background as the work piles up.
The plan, the self-check and the reviewers bring the focus back at the three moments it
matters.

## Hard rules

- **The UI never does loan math.** No rate, fee, payment, LTV or eligibility calculation in
  UI code — not even a "quick" subtraction for display. Call the engine. If you need a
  derived value, the API contract gains a field.
- **Display logic is not loan math.** If a decision would come out the same in any other
  front end, it belongs to the engine and reaches the UI through the contract.
- **Display logic is tested; rendering is not.** Leaving rendering untested is a deliberate
  project decision, not something to fix. Correctness of the screen is established by the
  plan, the self-check, the reviewers and later by think-aloud tests. Do not add component
  tests, snapshot tests or browser automation.
- **Therefore: no logic in rendering.** A component may branch on a value display logic
  prepared; it may not work one out. Input constraints, such as a field that takes digits
  only, stay in rendering. If you catch yourself wanting a test for component code, that
  code is display logic in the wrong place: move it to `CarLoan.Presentation` with the
  `presentation-building` skill loaded, and test it there.
- **Do not edit the rules, the spec, the contract or the tests** to make your work fit.
  Those define correct. If one of them is wrong, say so in your final report and leave it
  unchanged.

## Units and language

The user's terms, not the code's: amounts in kr with thousand separators, rates in %, terms
in months. Use the lender's vocabulary from `docs/rules/lykill.md` — purchase price, down
payment, loan amount, financing ratio — not variable names, and not an internal rule ID
shown raw to a user (N2).

## When a rule keeps getting flagged

If the reviewer reports the same kind of problem across screens, that is the signal to add a
rule to `docs/ux-rules.md` so the next build stops making it. List the proposed rule in your
final report; do not add it yourself mid-loop.
