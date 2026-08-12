# RFC 0001: Mutation Testing Demo

- **Status:** Accepted (implemented)
- **Full writeup:** [`docs/MUTATION-TESTING.md`](../MUTATION-TESTING.md)

## Summary

Add a small, self-contained demo of mutation testing to this repository:
one class library with two example classes, two xUnit test projects
against it (one strong, one deliberately weak), and Stryker.NET wired up
to run against each.

## Motivation

This repo started as a bare Aspire template with no business logic and no
tests. It's a convenient place to demonstrate mutation testing — a
practice that catches a real gap code coverage can't: tests that execute a
line without actually verifying its behavior. Having *two* test projects
against the same production code, one that kills all mutants and one that
doesn't, makes that gap visible and concrete instead of abstract.

## Guide-level explanation

Run `dotnet tool restore` once, then from either test project directory:

```bash
cd dotnet-mutation-tests.Domain.Tests   # or the .WithSurvivingMutants sibling
dotnet tool run dotnet-stryker
```

Open the HTML report link Stryker prints. The `.Tests` project reaches a
100% mutation score and exits `0`; `.WithSurvivingMutants` reaches 66.67%
against the same production code and exits non-zero, since both configs
enforce a `break: 70` threshold. Every survivor is traceable to a missing
boundary-value or exception-message assertion (full table in
`docs/MUTATION-TESTING.md` §6).

## Reference-level explanation

- **Production code:** `dotnet-mutation-tests.Domain/` — `PriceCalculator`
  (MS Learn's own canonical example) and `Grader` (boundary-value example),
  chosen to cover relational, arithmetic, and string mutation operators.
- **Test projects:** both xUnit, both reference `Domain`, matching class/
  method names so the two can be diffed directly.
- **Stryker config:** one `stryker-config.json` per test project
  (`solution` + `project` point at the shared `Domain` project; no `mutate`
  filter, so every file in it is in scope).
- **Tooling:** `dotnet-stryker` pinned via a local tool manifest
  (`.config/dotnet-tools.json`) at `4.16.0`. A `global.json` pins the SDK
  to a stable `10.0.203` — the preview SDK otherwise on `PATH` broke
  Stryker's bundled VSTest test discovery for `net10.0`.

## Drawbacks

- Two nearly-identical test projects is more to maintain than one project
  with some tests intentionally skipped or commented out. It was chosen
  anyway because a whole second project makes the "before/after" comparison
  runnable independently and side-by-side, rather than requiring the
  reader to toggle code.
- The demo logic (`PriceCalculator`, `Grader`) isn't wired into the actual
  `Server` API — it's a standalone library purely for the mutation-testing
  demo, so it doesn't showcase mutation testing against a "real" running
  service.

## Alternatives considered

- **One test project, `[Fact(Skip = ...)]` on the missing assertions** —
  rejected: a single Stryker run can't show two different scores at once,
  so you'd lose the direct side-by-side comparison.
- **Mutate the `Server` project's `weatherforecast` endpoint directly** —
  rejected: it's mostly randomness (`Random.Shared.Next`), which doesn't
  produce a meaningful, deterministic mutation-testing story.

## Unresolved questions

- Both configs now set `"thresholds": { "high": 80, "low": 70, "break": 70 }`,
  chosen so the comprehensive suite (100%) passes the gate and the weak one
  (66.67%) fails it with exit code `2` (see §8 of the full writeup). Once
  real application logic replaces the demo classes, the actual `break`
  value enforced in CI should be a team decision, not this repo's default.
- Should `PriceCalculator`/`Grader` eventually be exposed through a Server
  endpoint, to demonstrate mutation testing against integration-style
  tests too, not just unit tests?
