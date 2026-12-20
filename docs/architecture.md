# Architecture

How the engine is put together, and why.

## How a request flows

1. `LoanRequest` → `LoanRequestMapper` → a domain `Loan` (pre-fee amount, LTV, car).
2. For each registered `LenderProfile` (today only Lykill): run the lender's rules against the
   pre-fee loan amount, and price the loan with `LoanPricer` (`CarLoan.Domain/Pricing`, behind
   `ILoanPricer`): look up the rate, compute the origination fee, and add it and the registration
   fee to the loan for the principal.
3. Return a `LenderLoanEvaluationResult`: rate, fees, principal, monthly payment (annuity plus
   payment fee) and every rule result.

Each `LoanRuleResult` carries the rule's code and a parameter dictionary, so the calculator can
word which rules failed and why, not just that the loan was declined.

## Specification pattern

Every validation rule is a class behind `ILoanRule` (`CarLoan.Domain/Validators/`), evaluated
and reported on its own. `LoanValidator` runs a lender's full rule set and collects every
result, so a caller can show all the reasons at once. A new rule is a new `ILoanRule` class (OCP);
existing rules, the validator and other lenders' rule sets stay untouched, and each rule is tested
in isolation, so a break names the rule.

## Strategy pattern

Rate lookup, fee calculation and payment calculation each sit behind an interface, so a lender
can swap in its own pricing without touching the engine.

## Composition

`LoanEngine.Create()` (`CarLoan.Application/LoanEngine.cs`) is the composition root: it wires
`LoanPricer` and `LoanCalculator` to the profiles from `LenderProfiles.Build()`. Hosts and tests
take the engine from there, never build it by hand.

## Per-lender policy objects

A `LenderProfile` (`CarLoan.Domain/Lenders/LenderProfile.cs`) bundles one lender's name, rule
set, rate provider, fee calculator, registration fee and payment fee. `LenderProfiles.Build()`
(`CarLoan.Application/LenderProfiles.cs`) is the registry: it builds each profile from a
`LenderSettings` record, keyed by name. Settings are JSON files under
`CarLoan.Application/Lenders/` (today `lykill.json`), embedded in the assembly and read by
`LenderSettingsReader`, which refuses a missing or unknown key. The engine fans out over the
registry: a new lender is one settings file, plus wiring in `Build()` if its rule set differs
from the standard one.

## Testing

TDD with Osherove naming, and mutation-tested with Stryker to catch assertions that pass without
exercising what they claim. The score is read, never targeted; how a pass runs and why:
`docs/mutation/README.md`.
