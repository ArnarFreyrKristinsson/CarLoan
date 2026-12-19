# CarLoan

[![CI](https://github.com/ArnarFreyrKristinsson/CarLoan/actions/workflows/ci.yml/badge.svg)](https://github.com/ArnarFreyrKristinsson/CarLoan/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![codecov](https://codecov.io/gh/ArnarFreyrKristinsson/CarLoan/branch/master/graph/badge.svg)](https://codecov.io/gh/ArnarFreyrKristinsson/CarLoan)
[![Mutation testing badge](https://img.shields.io/endpoint?style=flat&url=https%3A%2F%2Fbadge-api.stryker-mutator.io%2Fgithub.com%2FArnarFreyrKristinsson%2FCarLoan%2Fmaster)](https://dashboard.stryker-mutator.io/reports/github.com/ArnarFreyrKristinsson/CarLoan/master)

A .NET 8 eligibility and pricing calculator for a car loan from one lender, Lykill, built on its
gjaldskrá. Give it a loan request and it shows the interest rate, the origination fee, the monthly
payment and total interest, or, when the loan isn't available on those terms, exactly which rules
failed and why. A Blazor Server calculator in Icelandic (`CarLoan.Web`) sits on top.

## Status

| Piece | State |
|---|---|
| Engine | Working end to end, validated against Lykill's gjaldskrá |
| Lender | **Lykill.** A lender can be added without changing the engine; none is planned in the current scope |
| UI | Single-lender calculator for Lykill, Blazor Server, in Icelandic (`CarLoan.Web`) |

## Rules and pricing

Lykill's gjaldskrá is written up as a spec, every rule with an ID, in
[docs/rules/lykill.md](docs/rules/lykill.md). It is the source of truth: where it and the code
disagree, the code is the bug. A new lender adds its spec to [`docs/rules/`](docs/rules/) and
registers it (see [docs/architecture.md](docs/architecture.md)).

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Getting Started

```bash
git clone https://github.com/ArnarFreyrKristinsson/CarLoan.git
cd CarLoan
dotnet build
dotnet test
# Run the calculator, then open http://localhost:5135
dotnet run --project CarLoan.Web --launch-profile http
```

## Architecture

How a request flows, design patterns and testing practice: [docs/architecture.md](docs/architecture.md).
