# UX Findings

What we learn about real CarLoan users. This file grows; `docs/ux-rules.md` does not.

**Findings outrank the general rules in `docs/ux-rules.md` when they conflict**: a rule is a
default, a finding is evidence about the people using this.

## Status

No findings, no think-aloud test, no personas yet. Until then, work from the rules alone.

## Format

One short, concrete entry per finding:

```
### <short title>
- **Observed:** what the person did or said, not what it means.
- **Source:** think-aloud round 1 / support question / analytics / your own observation, with date.
- **Implication:** what the UI should do differently, if clear. Leave blank if it isn't.
- **Rules touched:** IDs from docs/ux-rules.md, if any.
```

For example (not a real finding):

```
### Interest rate field goes unnoticed
- **Observed:** 3 of 5 participants scrolled past the rate and compared monthly payments only.
- **Source:** think-aloud round 1, 2026-11-14.
- **Implication:** rate belongs in the comparison row, not below it.
- **Rules touched:** N6, S8.
```

## Personas

None yet. When written, they go here, grounded in the findings, not invented.
