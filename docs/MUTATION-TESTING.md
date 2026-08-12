# Mutation Testing in This Repository

This repository is a working demo of mutation testing on .NET, built with
[**Stryker.NET**](https://stryker-mutator.io/docs/stryker-net/) and **xUnit**,
following the guidance in
[Mutation testing - .NET (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/core/testing/mutation-testing).
The general concepts (mutants, mutation operators, killed/survived/equivalent)
follow the definitions on [Wikipedia: Mutation testing](https://en.wikipedia.org/wiki/Mutation_testing).

If you only want the short version, see the RFC at
[`docs/rfc/0001-mutation-testing-demo.md`](rfc/0001-mutation-testing-demo.md).

## 1. What mutation testing is, and why it's here

Code coverage answers "did my tests *execute* this line?" It says nothing
about whether the tests would actually **notice** if the line's logic broke.

Mutation testing answers that second question. A tool (Stryker.NET here)
makes a small, automatic change to your production code — a **mutant** —
such as flipping `<=` to `<`, or replacing a string literal with `""`. It
then reruns your test suite against that mutated build:

- If a test fails → the mutant is **killed**. Good: your tests would catch
  this exact class of regression.
- If every test still passes → the mutant **survived**. Your tests exercised
  the code but didn't verify its behavior precisely enough to notice the bug.
- If the mutated code causes tests to hang → **timeout** (typically an
  infinite loop introduced by the mutation).
- Some mutants are **equivalent** — they change the code text but can never
  produce an observably different result. These are a known limitation of
  mutation testing in general (see the Wikipedia article) and are excluded
  from the score by design, not by omission.

The **mutation score** is `killed / (killed + survived + timeout)`. Per the
MS Learn guidance, the goal is **not** 100% everywhere — chase it in
business-critical logic, and accept that some code just isn't worth the
effort.

## 2. Repository layout

```
dotnet-mutation-tests.Domain/                          production logic under test
dotnet-mutation-tests.Domain.Tests/                     xUnit suite with strong assertions — 100% mutation score
dotnet-mutation-tests.Domain.Tests.WithSurvivingMutants/xUnit suite with weaker assertions — leaves obvious survivors
docs/MUTATION-TESTING.md                                this file
docs/rfc/0001-mutation-testing-demo.md                  short RFC version
.config/dotnet-tools.json                               pins dotnet-stryker as a local tool
global.json                                             pins the .NET SDK (see §6, "gotcha")
```

Both test projects reference the same `dotnet-mutation-tests.Domain` project
and have matching test class/method names, so a `diff` between them shows
exactly which assertions are missing.

## 3. The code under test

Two small classes were chosen to demonstrate distinct mutation-operator
families from the Wikipedia taxonomy (arithmetic, relational/boundary,
logical, and string mutations). These four are only a subset — see Stryker's
[full list of supported mutators](https://stryker-mutator.io/docs/mutation-testing-elements/supported-mutators/)
for every mutator it can apply to C#:

- **`PriceCalculator.CalculatePrice(decimal price, decimal discountPercent)`**
  — the canonical example from the MS Learn article itself. Validates
  `price` and `discountPercent`, then computes a discounted price. Produces
  relational (`<=`, `<`, `>`), arithmetic (`*`, `-`, `/`), and string
  (exception message) mutants.
- **`Grader.ToLetterGrade(int score)`** — a classic boundary-value example
  (`>= 90` → `A`, `>= 80` → `B`, …). Every threshold is a relational-operator
  mutant target (`>=` → `>`, `>` → `<`, etc.), complementing
  `PriceCalculator`'s arithmetic/string mutants with boundary mutants.

## 4. Setup

### Install the pinned tools

```bash
dotnet tool restore
```

This restores `dotnet-stryker` at the version pinned in
`.config/dotnet-tools.json` (`4.16.0`).

### Run mutation testing

Stryker is configured **per test project** (see §5), so run it from inside
each test project's directory:

```bash
cd dotnet-mutation-tests.Domain.Tests
dotnet tool run dotnet-stryker
```

```bash
cd dotnet-mutation-tests.Domain.Tests.WithSurvivingMutants
dotnet tool run dotnet-stryker
```

Each run writes a timestamped folder under that project's `StrykerOutput/`
directory containing an HTML report (open
`StrykerOutput/<timestamp>/reports/mutation-report.html`) and a console
summary.

## 5. Stryker configuration

Each test project has its own `stryker-config.json`:

```json
{
  "stryker-config": {
    "solution": "../dotnet-mutation-tests.sln",
    "project": "dotnet-mutation-tests.Domain.csproj",
    "reporters": ["html", "progress", "cleartext"],
    "test-runner": "vstest",
    "thresholds": { "high": 80, "low": 70, "break": 70 }
  }
}
```

- `solution` / `project`: tells Stryker which project to mutate
  (`dotnet-mutation-tests.Domain`), since a test project could otherwise
  reference several.
- No `mutate` filter is set, so every `.cs` file in the mutated project is
  in scope. If you add files you want excluded (generated code, migrations,
  etc.), add a `mutate` array of globs — **note**: those globs are resolved
  relative to the *mutated project's* directory, not the test project's.
- Running the same source project against two different test projects means
  two independent reports — nothing is shared between the runs.

## 6. Walkthrough: 100% vs. 66.67%

Running Stryker against both test projects against the same 36 testable
mutants (5 additional mutants are auto-`Ignored` by Stryker's "already
covered by a killed mutant in the same block" filter) gives:

| Test project | Killed | Survived | Mutation score |
|---|---|---|---|
| `dotnet-mutation-tests.Domain.Tests` | 36 | 0 | **100.00%** |
| `dotnet-mutation-tests.Domain.Tests.WithSurvivingMutants` | 24 | 12 | **66.67%** |

Both projects' tests **pass** (green) in both cases — the weak project isn't
broken, it's just not asking precise enough questions. Here is the exact set
of 12 survivors in `.WithSurvivingMutants`, and the assertion in
`.Tests` that kills each one:

| File | Line | Mutation | Survives because... | Killed in `.Tests` by... |
|---|---|---|---|---|
| `Grader.cs` | 11 | `score < 0` → `score <= 0` | weak tests never call `ToLetterGrade(0)` | `[InlineData(0, 'F')]` boundary theory case |
| `Grader.cs` | 11 | `score > 100` → `score >= 100` | weak tests never call `ToLetterGrade(100)` | `[InlineData(100, 'A')]` boundary theory case |
| `Grader.cs` | 13 | exception message → `""` | weak test never inspects `ex.Message` | `Assert.Contains("Score must be between 0 and 100.", ex.Message)` |
| `Grader.cs` | 16 | `score >= 90` → `score > 90` | weak tests never call `ToLetterGrade(90)` | `[InlineData(90, 'A')]` |
| `Grader.cs` | 17 | `score >= 80` → `score > 80` | weak tests never call `ToLetterGrade(80)` | `[InlineData(80, 'B')]` |
| `Grader.cs` | 18 | `score >= 70` → `score > 70` | weak tests never call `ToLetterGrade(70)` | `[InlineData(70, 'C')]` |
| `Grader.cs` | 19 | `score >= 60` → `score > 60` | weak tests never call `ToLetterGrade(60)` | `[InlineData(60, 'D')]` |
| `PriceCalculator.cs` | 11 | `price <= 0` → `price < 0` | weak test uses `price = -10`, not `0` | `InvalidPrice_...` calls `CalculatePrice(0, 10)` |
| `PriceCalculator.cs` | 13 | exception message → `""` | weak test never inspects `ex.Message` | `Assert.Equal("Price must be greater than zero.", ex.Message)` |
| `PriceCalculator.cs` | 16 | `discountPercent < 0` → `<= 0` | weak test uses `-1`, not `0` | `NoExceptionForZeroAnd100Discount` calls `CalculatePrice(100, 0)` |
| `PriceCalculator.cs` | 16 | `discountPercent > 100` → `>= 100` | weak test uses `101`, not `100` | `NoExceptionForZeroAnd100Discount` calls `CalculatePrice(100, 100)` |
| `PriceCalculator.cs` | 18 | exception message → `""` | weak test never inspects `ex.Message` | `Assert.Equal("Discount percent must be between 0 and 100.", ex.Message)` |

The pattern across all 12: **boundary values were never tested, and
exception messages were never checked.** That's the entire fix — no
production code changes are needed, only the additional assertions already
present in `dotnet-mutation-tests.Domain.Tests`. This mirrors the MS Learn
article's own before/after narrative almost exactly.

## 7. Reading a report

The console summary after a run shows totals (`Killed` / `Survived` /
`Timeout` / `Errors`) and a per-file breakdown. The HTML report
(`StrykerOutput/<timestamp>/reports/mutation-report.html`) lets you drill
into a file and see each mutant highlighted inline with its status — hover
over a highlighted span to see the mutation applied and which tests covered
it.

## 8. CI integration and thresholds

Both `stryker-config.json` files set:

```json
"thresholds": { "high": 80, "low": 70, "break": 70 }
```

- `high` / `low` only affect report coloring (green/yellow/red bands in the
  HTML report and dashboards) — they don't fail anything.
- `break` makes `dotnet stryker` **exit non-zero** when the score falls
  below it. Stryker requires `high >= low >= break`, which is why `low` and
  `break` are both `70` here — `70` sits between the two projects' scores
  on purpose:

  | Test project | Score | vs. `break: 70` | Exit code |
  |---|---|---|---|
  | `dotnet-mutation-tests.Domain.Tests` | 100.00% | passes | `0` |
  | `dotnet-mutation-tests.Domain.Tests.WithSurvivingMutants` | 66.67% | fails | `2` (`Crashing...`) |

  This is exactly what wiring `dotnet stryker` into a CI pipeline (Azure
  Pipelines / GitHub Actions) as a gate would do: the comprehensive suite
  passes the build, the weak one fails it. Adjust `break` to whatever score
  your team wants to enforce once this is a template for real code.

## 9. A setup gotcha worth knowing about

While building this demo, `dotnet stryker` initially failed test discovery
entirely (`NullReferenceException` inside VSTest's `DotnetTestHostManager`)
even though `dotnet test` worked fine directly. The cause: the ambient
`dotnet` on `PATH` resolved to an `11.0.100-preview` SDK, and Stryker's
bundled VSTest engine couldn't resolve the `net10.0` testhost under it. The
fix was a `global.json` at the repo root pinning the SDK to the latest
*stable* release (`10.0.203`) with `"rollForward": "latestFeature"`. If you
see the same VSTest discovery failure in your own setup, check `dotnet
--version` first.

## 10. References

- [Mutation testing - .NET (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/core/testing/mutation-testing)
- [Mutation testing (Wikipedia)](https://en.wikipedia.org/wiki/Mutation_testing)
- [Stryker.NET documentation](https://stryker-mutator.io/docs/stryker-net/)
- [Stryker.NET supported mutators](https://stryker-mutator.io/docs/mutation-testing-elements/supported-mutators/) — the full reference list of every mutator Stryker can apply
