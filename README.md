# CarLoan

[![CI](https://github.com/ArnarFreyrKristinsson/CarLoan/actions/workflows/ci.yml/badge.svg)](https://github.com/ArnarFreyrKristinsson/CarLoan/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![codecov](https://codecov.io/gh/ArnarFreyrKristinsson/CarLoan/branch/master/graph/badge.svg)](https://codecov.io/gh/ArnarFreyrKristinsson/CarLoan)
[![Mutation testing badge](https://img.shields.io/endpoint?style=flat&url=https%3A%2F%2Fbadge-api.stryker-mutator.io%2Fgithub.com%2FArnarFreyrKristinsson%2FCarLoan%2Fmaster)](https://dashboard.stryker-mutator.io/reports/github.com/ArnarFreyrKristinsson/CarLoan/master)

A .NET 8 eligibility and pricing calculator for a car loan from one lender, Lykill, built on
Lykill's gjaldskrá. Give it a loan request and it shows every detail of
the loan: the interest rate, the origination fee, the monthly payment and total interest, and when
the loan is not available on those terms, exactly which rules failed and why.

The engine is built so more lenders can be added later, but the scope today is one lender. A
Blazor Server calculator in Icelandic sits on top of it (`CarLoan.Web`).

## Status

| Piece | State |
|---|---|
| Engine | Working end to end, validated against Lykill's gjaldskrá |
| Lender | **Lykill.** The engine is structured so a lender can be added without changing it. None is planned in the current scope |
| UI | Single-lender calculator for Lykill, Blazor Server, in Icelandic (`CarLoan.Web`) |

## Rules and pricing

Lykill's rules and pricing come from its gjaldskrá, written up as a spec in
[docs/rules/lykill.md](docs/rules/lykill.md). Every rule in the spec has an ID, and the spec is
the source of truth: where it and the code disagree, the code is the bug.

Adding a lender later means adding its spec to [`docs/rules/`](docs/rules/) and registering it
(see [docs/architecture.md](docs/architecture.md)).

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Getting Started

```bash
# Clone the repository
git clone https://github.com/ArnarFreyrKristinsson/CarLoan.git
cd CarLoan

# Build
dotnet build

# Run tests
dotnet test

# Run the calculator, then open http://localhost:5135
dotnet run --project CarLoan.Web --launch-profile http
```

## Architecture

How a request flows, design patterns and testing practice: [docs/architecture.md](docs/architecture.md).
