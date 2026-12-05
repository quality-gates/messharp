# Exploratory testing of unused members, suppression, and team policies

- Date: 2026-12-05.
- Base: `3bdb44cc3854c75ed076d093337b9556bd3c1d2f` (`origin/main`).
- Comparison builds: `v0.2.23` (`86bd54fa4d9a225d2708e992b45690bda4a31cd4`), and an installed Homebrew `messharp 0.2.18` for the two bugs.
- Interface: the Release CLI in `mcr.microsoft.com/dotnet/sdk:8.0`, with a two-CPU, 2 GB limit.
- Starting state: synthetic [fixtures](fixtures/) in a fresh worktree. No product code was changed or instrumented.

## Results

Two bugs were confirmed and filed. Both make the default `csharp` ruleset exit 2 on working code.

| Issue | Bug |
| :--- | :--- |
| [#294](https://github.com/quality-gates/messharp/issues/294) | `UnusedPrivateMethod` misses uses written with explicit type arguments |
| [#295](https://github.com/quality-gates/messharp/issues/295) | `UnusedPrivateMethod` reports a private `Main` entry point |

Open and closed issues were searched for generic methods, type arguments, `Main`, entry points and `UnusedPrivateMethod` titles. The nearest matches (#88, #90, #130, #149) describe different failures. No `wontfix` issue or `.out-of-scope` record covered either bug.

### #294: generic method uses are not counted

- **User impact:** a called private method is reported as dead code. The gate fails, and deleting the method as advised breaks the build.
- **Starting conditions:** [fixtures/generic](fixtures/generic/), no configuration.
- **Replay:** `messharp fixtures/generic text unusedcode --only UnusedPrivateMethod`.
- **Expected:** no findings, exit 0.
- **Actual:** `Echo`, `Reset`, `Generic` and `Grouped` are [reported](outputs/generic.out), exit 2. The uses are `Echo<string>(1)`, `other?.Reset<int>()`, `Generic<int>()` and the method group `Grouped<string>`.
- **Controls:** `this.Qualified<int>()` in the same fixture is not reported. A [non-generic call](fixtures/control/Control.cs) [exits 0](outputs/control.exit).
- **Repeats:** `main`, [`v0.2.23`](outputs/v0.2.23-generic.out) and [0.2.18](outputs/installed-0.2.18-generic.out). The fixture [compiles](outputs/compile.log) with no warnings.

### #295: `Main` is reported as unused

- **User impact:** a console application with a private or implicitly private `Main` fails the gate. The runtime calls the method without a source reference.
- **Starting conditions:** [fixtures/entry](fixtures/entry/), no configuration.
- **Replay:** `messharp fixtures/entry text unusedcode --only UnusedPrivateMethod`.
- **Expected:** no findings, exit 0.
- **Actual:** both `Main` methods are [reported](outputs/entry.out), exit 2.
- **Repeats:** `main`, [`v0.2.23`](outputs/v0.2.23-entry.out) and [0.2.18](outputs/installed-0.2.18-entry.out). Each file [compiles and runs](outputs/compile.log) as its own executable with exit 0.

## Journeys

### 1. Adopt the `csharp` gate on modern C#

The goal was a run over idiomatic C# whose findings are all actionable. The [fixtures](fixtures/idioms/) cover primary constructors, records, partial classes, patterns, deconstruction, query expressions, local functions, accessors and operators. They were scanned with [`csharp,opinionated`](outputs/idioms.out). `v0.2.23` gave the [same findings](outputs/v0.2.23-idioms.out). `Echo<int>(...)` and the method group `Convert<int>` in `Idioms.cs`, and `Generic<int>()` across the partial files, are further instances of #294.

`get_Name`, `set_Name`, `init_Title` and `operator +` are reported by `CamelCaseMethodName`. This is already recorded in open issue [#185](https://github.com/quality-gates/messharp/issues/185), so nothing new was filed.

### 2. Suppress intentional findings and audit them

The goal was to silence reviewed findings only, and to see them again under `--strict`. [The fixture](fixtures/suppression/Sup.cs) was scanned [normally](outputs/suppression.out) and [strictly](outputs/suppression-strict.out). Suppressions worked on fields (including a multi-declarator field), an auto property, a constant, methods, an interface method, a primary-constructor class, a record, an enum, a block-bodied property and an operator. `--strict` restored those findings. Both runs exited 2, and `v0.2.23` produced the same [normal](outputs/v0.2.23-suppression.out) and [strict](outputs/v0.2.23-suppression-strict.out) output.

Two parts of the fixture prove nothing about suppression, because the finding is absent even under `--strict`: `ElseExpression` on the indexer, and `UnusedFormalParameter` on the local function.

### 3. Apply a team ruleset and publish CI reports

The goal was to tune the recommended rules and hand the findings to CI. The fixtures are in [fixtures/policy](fixtures/policy/).

| Variation | Observed | Evidence |
| :--- | :--- | :--- |
| Exclude a rule, override `LongVariable` | Override applied. A parse error in one file gave exit 1 and the other files were still scanned. | [output](outputs/policy.out) |
| Add a second ruleset | `ShortVariable` override and exceptions applied. | [output](outputs/policy-two.out) |
| Combine `csharp` with the team file, `--verbose` | A replacement warning named `LongVariable`. The rule excluded by the team file still ran because `csharp` was listed separately. | [output](outputs/policy-warn.out) |
| Both ignore-on-exit flags | Exit 0. | [exit](outputs/policy-ignore-exits.exit) |
| Duplicate input path | Findings were not duplicated. | [output](outputs/policy-duplicate-path.out) |
| Non-integer priority, missing path, directory as report file | Each printed an error and exited 1. | [priority](outputs/policy-bad-priority.out), [path](outputs/policy-missing-path.out), [report file](outputs/policy-reportfile-dir.out) |
| All eight non-text formats, stdout and `--reportfile` | Written in both modes, exit 1 because of the parse error. | `outputs/report-*.out`, `outputs/reportfile-*.report` |

The JSON, GitLab, SARIF, XML and Checkstyle outputs parsed with Python's standard library in both modes. This checks syntax, not each consumer's schema. The HTML, GitHub, ANSI, SARIF, GitLab and Checkstyle files were byte-identical between modes. JSON and XML differed only in their timestamp. A file named `A & B.cs` was escaped in Checkstyle and percent-encoded in SARIF.

## Unresolved observations

None of these was filed. Each lacks a clear promise or reference behaviour to call it a bug.

| Observation | Evidence | Missing check |
| :--- | :--- | :--- |
| Unused designations in recursive, property, positional and list patterns, and in `is var`, are not reported. `is int declared` is. | [fixture](fixtures/idioms/Pat.cs), [output](outputs/idioms.out) | #198 left nested and recursive patterns out of scope. It does not clearly decide `is var`. |
| Unused local-function parameters are not reported. | [fixture](fixtures/gaps/Idx.cs), [output](outputs/gaps.out) | PHPMD has no local functions, so a maintainer needs to say whether they are in scope. |
| `ElseExpression` skips indexers. | same | Known coverage gap, tracked in [#185](https://github.com/quality-gates/messharp/issues/185). |
| A private `[OnDeserialized]` method is reported as unused. | [fixture](fixtures/idioms/Idioms.cs) | Attribute-driven invocation is outside what syntax alone shows. Needs a policy decision. |
| A write-only private auto property is reported as an "unused private field". | same | Consistent with the treatment accepted in #72. Only the wording is in question. |
| A comment above a local statement, or an attribute on a parameter, does not suppress. | [fixture](fixtures/suppression/Sup.cs) | Neither placement is promised. |
| A non-integer property value silently uses the default. | [fixture](fixtures/policy/bad-value.xml), [output](outputs/policy-bad-value.out) | No PHPMD comparison was run. Related to #170, which covered priority. |
| A misspelled property name, an exclusion of a nonexistent rule, and `--only NoSuchRule` are silently accepted. The last exits 0 with no output. | [property](outputs/policy-property-typo.out), [exclude](outputs/policy-exclude-typo.out), [only](outputs/policy-only-typo.exit) | `docs/usage.md` says `--only` filters the loaded rules and does not say what an unknown name should do. No PHPMD comparison was run for the XML cases. |
| `class` is empty for `ShortClassName` and `LongVariable` in JSON, but set for `UnusedPrivateField`. | [JSON](outputs/report-json.out) | No documented field contract. |
| A finding on an attributed member points at the attribute line, not the declaration line (`Dead` is reported at line 20 and declared on line 21). | [fixture](fixtures/suppression/Sup.cs), [output](outputs/suppression-strict.out) | Needs a decision on where annotations should land. No issue search or PHPMD comparison was run. |
| A private method called only by itself (`Recursive`) and an unused indexer parameter are not reported. | [fixture](fixtures/idioms/Orders.cs), [output](outputs/idioms.out) | No reference comparison was run. The indexer gap is related to [#185](https://github.com/quality-gates/messharp/issues/185). |
| Checkstyle parse errors use `line="0"`. | [Checkstyle](outputs/report-checkstyle.out) | #204 changed only GitLab. No Checkstyle consumer was run. |

Usability:

- The silent acceptance of typos means a user can believe a policy is active when it is not. A warning under `--verbose` would help.
- A directory passed to `--reportfile` produces "Access to the path ... is denied", which points the user at permissions. Saying that the path is a directory would help.

## Not explored

The pass did not cover the explicitness rulesets, discovery options (`--suffixes`, `--exclude`, symlinks), `--color`, the Docker runtime image, a fresh Homebrew install, the full rule catalog, a PHPMD differential, or ingestion by a real CI service. No selected journey was blocked.

## Limitations and run notes

- The Docker daemon was stopped at the start. Starting OrbStack also restarted unrelated containers that were configured to start with it.
- The first builds of both revisions ran an implicit restore before the locked restore. Each was repeated with `restore --locked-mode` and a `--no-restore` Release build. Both bugs recurred.
- A helper script first used the wrong assembly name. The command was corrected and rerun.
- One draft fixture line, `raw is int[] [var head, ..] list`, was invalid C#. messharp and the compiler both rejected it. It was corrected and the candidate dropped.
- `--verbose` does not warn when a re-exported rule definition is identical. The loader does this deliberately, so that candidate was rejected.
- Temporary files stayed in the pass's scratch directory. The published fixtures and outputs are evidence, not scratch files.

## Review and cleanup

An independent agent reproduced both bugs, repeated the duplicate search and checked the report against the evidence. Its verdict was PASS+NOTES, and the notes on accuracy and omissions were applied. The candidate passed `githooks/pre-commit` (format, warnings-as-errors build, 1,484 tests, self-analysis) and a `csharp` self-analysis.

On the report's pull request, the Mutation Testing workflow failed at Stryker test discovery. `main` at the base commit fails the same way, and the abort has appeared intermittently on earlier `main` runs. This is outside the three journeys and was filed as [#297](https://github.com/quality-gates/messharp/issues/297). GitHub does not require the check for merging, but step 7 of the shipping workflow in `CLAUDE.md` asks for green Actions. Five attempts of run 47461575113 (head `27dd51e`) all failed. The scoped command from `CLAUDE.md`, run locally in Docker, discovered 1,484 tests, so discovery succeeded. It exited 0 but tested no mutants and could not calculate a score: its `--since` comparison listed 761 changed files, including 8 under `Metrics/` that this branch does not change, and it logged 1,749 mutants with compile errors. The cause of either was not established, so this run is not a passing mutation gate. The pass therefore stopped without merging the pull request.

The pass owned one container (`et-messharp-teekdc`) and a detached `v0.2.23` worktree. Both were removed before this report was committed. The report worktree and the scratch directory are removed at the end of the pass. The branch is kept for the open pull request.

## Replay

Run from the repository root.

```console
scripts/dotnet.sh restore --locked-mode
scripts/dotnet.sh build -c Release --no-restore
docs/exploratory-testing/2026-12-05-unused-members-suppression-policy/replay.sh
```

[replay.sh](replay.sh) writes each case's output and exit code to `.explore-replay`. Delete that directory afterwards. The `v0.2.23-*` and `installed-0.2.18-*` files were captured by running the same fixtures against those builds, so their paths differ.
