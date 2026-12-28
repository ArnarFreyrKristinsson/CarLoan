# Possible bugs found by mutation testing

Written by `tools/mutation/End-Pass.ps1`. An entry lands here when an agent found a mutant
whose behaviour matches its spec **better** than the real code does. That is not a
gap in the tests; it may be a wrong number shown to a user. No test is written for it, because
a test would lock the wrong behaviour in.

Reading these is optional and unscheduled. For each one: compare the real code with
its spec — `docs/rules/` for the engine; the story, the API contract and the UX rules for
display logic. If the flag is right, fix the code through the `engine-building` skill for the
engine or the `presentation-building` skill for display logic. Tick the box either way.
