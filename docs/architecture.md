# Architecture

How the engine is put together, and why.

## How a request flows

1. `LoanRequest` → `LoanRequestMapper` → a domain `Loan` (pre-fee amount, LTV, car).
2. For each registered `LenderProfile` (today only Lykill): run the lender's rules against the
   pre-fee loan amount, and price the loan with `LoanPricer` (`CarLoan.Domain/Pricing`), behind
   `ILoanPricer`: look up the interest rate, compute the origination fee, and add it and the
   registration fee to the loan for the principal.
3. Return a `LenderLoanEvaluationResult`: rate, fees, principal, monthly payment (the annuity plus
   the payment fee), and every rule result.

Each `LoanRuleResult` carries the rule's code and a parameter dictionary, so the calculator can
word which rules failed and why, not just that the loan was declined.

## Specification pattern

Every validation rule is a class behind `ILoanRule`, evaluated independently and reported
individually. See `CarLoan.Domain/Validators/`. A `LoanValidator` runs a lender's full
rule set and collects every result, so a caller can show all the reasons a loan was declined at once.

This shows the Open/Closed principle in practice: a new rule is a new class implementing `ILoanRule`. 
Existing rules, the validator and every other lender's rule set stay untouched. The test suite verifies
each rule in isolation, so when one breaks you know exactly which rule and why.

## Strategy pattern

Rate lookup, fee calculation, and payment calculation are each behind an interface so a lender can swap
in its own pricing behavior without touching the engine that drives it.

## Composition

`LoanEngine.Create()` (`CarLoan.Application/LoanEngine.cs`) is the composition root: it wires
`LoanPricer` and `LoanCalculator` to the profiles from `LenderProfiles.Build()`. Hosts and tests
take the engine from there instead of building it by hand.

## Per-lender policy objects

A `LenderProfile` (`CarLoan.Domain/Lenders/LenderProfile.cs`) bundles one lender's name, rule set,
rate provider, fee calculator, registration fee and payment fee into a single record. `LenderProfiles.Build()`
(`CarLoan.Application/LenderProfiles.cs`) is the registry: it builds each lender's `LenderProfile`
from a `LenderSettings` record and returns them keyed by name. A lender's settings live in a JSON
file under `CarLoan.Application/Lenders/` (today `lykill.json`), embedded in the assembly;
`Build()` reads every one of them through `LenderSettingsReader`, which refuses a file with a missing or unknown key.
The engine fans out over whatever is in that registry — adding a lender is adding one settings
JSON file and, if its rule set differs from the standard one, wiring that up in `Build()`.

## Testing

Built with the TDD method, using Osherove naming. Mutation-tested regularly with Stryker to catch
assertions that pass without actually exercising the behavior they claim to check. The mutation
score is read, never targeted; how a pass runs and why is in `docs/mutation/README.md`.