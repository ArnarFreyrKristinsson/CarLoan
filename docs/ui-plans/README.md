# UI Plans

One file per screen, `docs/ui-plans/<screen>.md`, written by the builder **before** building
the screen and updated after the self-check and each review round: what the UI decided and why,
without reading the code.

## Template

```markdown
# <Screen name>

**Story:** link or ID from docs/spec/
**Status:** planned | built | in review (round N) | done | blocked on human decision

## Rule plan

One line per rule in docs/ux-rules.md: how this screen satisfies it, or why it does not apply.
Every ID N1–N10 and S1–S8 exactly once; overlapping pairs may share a line.

| ID | How this screen satisfies it, or why it doesn't apply |
|---|---|
| N1 | |
| … | |

## Acceptance criteria

One line per Given/When/Then in the story: how the built screen satisfies it, filled in at the
self-check against the screen as built.

| Criterion | How the built screen satisfies it |
|---|---|
| | |

## Findings applied

Which entries from docs/ux-findings.md shaped this screen, and how ("None yet" while it is empty).

## Self-check

Date, and the result per rule that needed a fix: what was wrong, what changed.

## Review rounds

### Round N — <date>
| Finding | Rule | Severity | Action |
|---|---|---|---|
| | | | fixed / declined (conflict) / for human |

## For human decision

Rule conflicts the builder declined to resolve, and anything left after the last round: the
finding, both rules involved, and the reasoning. Empty is the normal case.
```
