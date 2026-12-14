# Mutation pass log

One line per pass that had survivors to work through, appended by
`tools/mutation/End-Pass.ps1`. Nothing here is a target. The
column to watch is the standing total of excuses: true equivalents should be rare in
`CarLoan.Domain` and somewhat more common in `CarLoan.Application`. A total that keeps
climbing means the judge is excusing more than this kind of code should produce.

| Date | Mode | Queue | Killed | Excused | Parked | Bug flags | Standing totals |
|---|---|---|---|---|---|---|---|
| 2026-10-11 | full | 2 | 0 | 1 | 1 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 0 excused, 1 parked |
| 2026-10-11 | full | 1 | 1 | 0 | 0 | 0 | CarLoan.Application: 1 excused, 0 parked |
| 2026-11-02 | full | 1 | 0 | 0 | 1 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 0 excused, 1 parked |
| 2026-11-22 | full | 3 | 2 | 1 | 0 | 0 | CarLoan.Application: 2 excused, 0 parked; CarLoan.Domain: 0 excused, 1 parked |
| 2026-11-22 | since | 1 | 1 | 0 | 0 | 0 | CarLoan.Application: 2 excused, 0 parked; CarLoan.Domain: 0 excused, 1 parked |
| 2026-12-06 | full | 5 | 4 | 1 | 0 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 1 excused, 0 parked |
| 2026-12-09 | since | 1 | 1 | 0 | 0 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 1 excused, 0 parked |
| 2026-12-09 | since | 31 | 10 | 2 | 19 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 1 excused, 0 parked; CarLoan.Presentation: 2 excused, 19 parked |
| 2026-12-10 | since | 3 | 0 | 0 | 3 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 1 excused, 0 parked; CarLoan.Presentation: 2 excused, 22 parked |
| 2026-12-10 | since | 1 | 0 | 1 | 0 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 1 excused, 0 parked; CarLoan.Presentation: 3 excused, 22 parked |
| 2026-12-13 | full | 25 | 0 | 4 | 21 | 0 | CarLoan.Application: 1 excused, 0 parked; CarLoan.Domain: 1 excused, 0 parked; CarLoan.Presentation: 4 excused, 21 parked |
