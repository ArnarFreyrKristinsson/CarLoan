# Coding rules

For every piece of C# here, whoever writes it: the engine builder (skill `engine-building`) and
the display-logic builder (skill `presentation-building`). Each skill adds its own layer's rules.

## Language and conventions

- **.NET 8**, **C# 12**.
- File-scoped namespaces (`namespace X;`) in every file.
- Namespaces match the folders: files in `LoanValidatorTests/` use
  `namespace CarLoan.Domain.Tests.LoanValidatorTests;`.
- `ImplicitUsings` and `Nullable` enabled where applicable.
- Primary constructors where appropriate; `record` for immutable data.
- `_camelCase` private fields, never reached through `this.`.

## Comments

Default to no comments, except summaries. Only add any other if a competent developer would
otherwise change the code and break something. One line at most. Don't explain what the code does,
defend a design choice, or point to docs. If code needs explaining, rename or restructure it first.

### Method summaries

Every method has an XML comment (`/// <summary>`) saying what it is for and why it is there.
Test methods have none.

- 1–2 sentences, in plain language.
- Let the reason come through naturally, without phrases like "needed because", "required for"
  or "this is necessary".
- Don't describe how it works, step by step or otherwise.
- Don't just repeat the method name or list its parameters.
- Base the reason on how the method is actually used: check what calls it first.
- Changing what a method is for means rewriting its summary to match.
- If you can't find a reason, don't make one up: leave the summary out and report the method.
  Report any method that traces back to no requirement or user story too, with what calls it.

Bad: "Calculates the fee by multiplying the loan amount by the rate and comparing it to the
minimum."
Good: "Works out the origination fee, which is added to the loan and raises the monthly payment."

## TDD — Red → Green → Refactor

**Never write production code without a failing test driving it first.** Run the tests after
each step.

Start with the test and only enough implementation to compile (signature, empty or minimal
body). One test per path: three paths, three tests. Then, per test case:

1. **Red** — a failing test for the next small piece of behaviour; confirm it fails for the
   reason you expect.
2. **Green** — the minimum production code to pass it. No more.
3. **Refactor** — clean up production and test code without changing behaviour. Re-run.
4. Repeat until only the necessary code exists.

Drive tests from the spec, never the implementation: `docs/rules/` for the engine; the story's
Given/When/Then, `docs/api-contract.md` and `docs/ux-rules.md` for display logic. A test written
by reading the code proves nothing, and is the first thing a reviewer looks for. For each spec
rule you touch, cover zero, negative, empty, maximum, and both sides of every threshold it names.

Mock only process-boundary dependencies: network, database, filesystem, third-party SDKs, time,
randomness. Nothing else.

### Changing code without changing behaviour

A refactor or cleanup is the Refactor step alone: tests green before and after, none changed to
fit the new code. Logic without tests gets them first, from the spec, before it is moved or
reshaped.

## Test style

- **xUnit**; `[Fact]` for one case, `[Theory]` with `[InlineData]` for parameterized ones.
- Osherove naming: `[UnitOfWork]_[ExpectedResult]_[StateUnderTest]`, state in broad terms
  (`WhenLoanTermsProvided`, not `WhenPurchasePriceAndDownPaymentProvided`).
- FluentAssertions, `Should().BeEquivalentTo(...)`, for collection comparisons.
- **No assertions on wording or strings**: not a message's text, a label or an exception message.
  Assert on what the code decided: the value, the state, which rule failed, which message is shown
  beside which input. Whether a text is empty is wording too (owner decision, 2026-12-10): show
  which message appears through its kind; never assert a text is non-blank.
- **Formatting is the exception, and is tested.** How a figure is written (kr with thousand
  separators, a rate in %, a term in months) is behaviour the UX rules require: assert on the exact
  formatted figure, worked out from those rules, not copied from the code's output.

## SOLID

General principles for all code, including code with no precedent here yet. Each *Example*
illustrates the rule in this codebase; it is not its limit.

- **SRP.** A class has one reason to change, one concern; extract a second concern.
  *Example:* validation, calculation and data representation live in separate classes.
- **OCP.** Add behaviour by adding code, not editing working code: the thing that varies sits
  behind an abstraction, so a new case is a new implementation or new configuration.
  *Example:* a new validation rule is a new `ILoanRule`; a new lender is a new settings JSON
  file under `CarLoan.Application/Lenders/`.
- **LSP.** Every implementation works wherever its abstraction is expected, the caller not
  knowing which it got: no stronger precondition, no weaker postcondition, no throw where the
  abstraction doesn't.
  *Example:* `LoanValidator` runs any `ILoanRule` in a lender's list without knowing which.
- **ISP.** Small interfaces shaped by one kind of consumer; none depends on members it doesn't
  use. Split a broad one.
  *Example:* `ILoanValidator` and `ILoanCalculator` are separate.
- **DIP.** High-level policy depends on abstractions the details implement. Inject through
  constructors (primary ones where they fit); public APIs expose interfaces, not concrete types.
  *Example:* `MultiLenderLoanApplicationService` receives an `ILoanPricer`.
