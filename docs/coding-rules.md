# Coding rules

The rules for every piece of C# in this repo, whichever builder writes it: the engine builder
(skill `engine-building`) and the presentation builder writing display logic (skill
`presentation-building`).
Each skill adds the rules for its own layer on top of these.

## Language and conventions

- **.NET 8**, **C# 12**.
- File-scoped namespaces (`namespace X;`) in every file.
- Namespaces match the folder structure — files in `LoanValidatorTests/` use
  `namespace CarLoan.Domain.Tests.LoanValidatorTests;`.
- `ImplicitUsings` and `Nullable` enabled where applicable.
- Primary constructors where appropriate.
- `record` for immutable data types.
- `_camelCase` for private fields, and never `this.` to reach them.

## Comments

Default to no comments. Only add one if a competent developer would otherwise change the code
and break something. One line at most. Don't explain what the code does, defend a design
choice, or point to docs. If code needs explaining, rename or restructure it first.

## TDD — Red → Green → Refactor

**Never write production code without a failing test driving it first.** Run the tests
after each step.

Start by writing the test and only enough implementation to compile: the signature exists,
the body is empty or minimal. Write one test per path — a function with three paths gets
three tests, each exercising one path.

Then, per test case:

1. **Red** — write a failing test for the next small piece of behaviour. Run it; confirm it
   fails for the reason you expect.
2. **Green** — the minimum production code to pass it. No more.
3. **Refactor** — clean up production and test code without changing behaviour. Re-run.
4. Repeat until only the necessary code exists.

Drive the tests from the spec, not from the implementation. The spec is whatever defines
correct for the code under test: the lender spec in `docs/rules/` for the engine; the
story's Given/When/Then, `docs/api-contract.md` and `docs/ux-rules.md` for display logic. A
test written by reading the code passes forever and proves nothing — that is the first
thing a reviewer looks for. For each spec rule you touch, cover its boundaries: zero,
negative, empty, maximum, and both sides of every threshold the spec names.

Mock only process-boundary dependencies: network, database, filesystem, third-party SDKs,
time, randomness. Nothing else.

### Changing code without changing behaviour

A refactor or cleanup is the Refactor step on its own. The tests are green before it
starts and green after, and no test is changed to fit the new code. Logic that has no tests
yet gets them first, written from the spec as above, before it is moved or reshaped.

## Test style

- **xUnit**.
- Osherove naming: `[UnitOfWork]_[ExpectedResult]_[StateUnderTest]`.
- Describe state in broader context — `WhenLoanTermsProvided`, not
  `WhenPurchasePriceAndDownPaymentProvided`.
- `[Fact]` for a single case, `[Theory]` with `[InlineData]` for parameterized ones.
- FluentAssertions, `Should().BeEquivalentTo(...)` style, for collection comparisons.
- **No assertions on wording or strings** — not a message's text, a label or an exception
  message. Assert on what the code decided: the value, the state, which rule failed, which
  message is shown and beside which input. Wording changes without the behaviour changing,
  and a test that pins it breaks for no reason. Whether a text is empty, a message's or a label's,
  is wording too (owner decision, 2026-12-10): a test shows which message appears through its
  kind, and never asserts that a text is non-blank.
- **Formatting is the exception, and it is tested.** How a figure is written out — an
  amount in kr with thousand separators, a rate in %, a term in months — is behaviour the
  UX rules require. A formatting test asserts on the exact formatted figure, with the
  expected text worked out from those rules, not copied from the code's output.

## SOLID

Apply these as general design principles to all code you write, including code with no
precedent in this repo yet. Each principle is stated in general terms first; the
*Example* after it shows how it already looks in this codebase and is an illustration, not
the limit of the rule.

- **SRP, Single Responsibility.** A class has one reason to change: it serves one concern.
  When a class starts serving a second concern, extract it.
  *Example:* validation, calculation and data representation live in separate classes.
- **OCP, Open/Closed.** Add behaviour by adding code, not by editing code that already
  works. Put the thing that varies behind an abstraction, so a new case is a new
  implementation or new configuration.
  *Example:* a new validation rule is a new `ILoanRule` class; a new lender is a new
  settings JSON file under `CarLoan.Application/Lenders/`.
- **LSP, Liskov Substitution.** Every implementation must work wherever its abstraction is
  expected, without the caller knowing which one it got. Never demand more of the inputs
  (a stronger precondition), promise less about the result (a weaker postcondition), or
  throw where the abstraction does not.
  *Example:* any `ILoanRule` can go into a lender's rule list, and `LoanValidator` runs it
  without knowing which rule it is.
- **ISP, Interface Segregation.** Keep interfaces small and shaped by what one kind of
  consumer needs. No consumer should depend on members it does not use; split a broad
  interface instead.
  *Example:* `ILoanValidator` and `ILoanCalculator` are separate interfaces.
- **DIP, Dependency Inversion.** High-level policy depends on abstractions, not on concrete
  details; the details implement those abstractions. Inject dependencies through
  constructors (primary constructors where they fit), and expose interfaces, not concrete
  types, in public APIs.
  *Example:* `MultiLenderLoanApplicationService` receives an `ILoanPricer`.
