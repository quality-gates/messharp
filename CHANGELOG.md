# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Record an exploratory pass covering file discovery, suppression, and CI reports.

### Changed

- Add syntax-based `TypeShapes` (and `TypeSyntax` on field, parameter and method models) so `BooleanArgumentFlag`, `BooleanGetMethodName`, `CouplingBetweenObjects` and expression-body analysis share type classification instead of re-parsing or string-matching type text. `BooleanArgumentFlag` now also flags `System.Nullable<bool>`, `Nullable<System.Boolean>` and `System.Nullable<System.Boolean>`; boolean type names are now matched case-sensitively in `BooleanGetMethodName`; and `global::Ns.Type` no longer counts the namespace as a coupled type (#218).
- Share one `LexicalScopes` shadowing resolver across the design, explicitness and unused-code rules, replacing the separate `LocalShadowing` and `ShadowMap`. Indexer parameters and foreach variables now shadow consistently, and range variables now shadow in unused-code rules (#220).
- Classify assignments, increments, deconstruction targets and `out`/`ref` arguments in one `MutationClassifier` shared by the unused-code, design and explicitness rules; rule output is unchanged (#231).
- Scan each syntax tree for member reads once for both unused-private-member rules, skip classes without private candidates, and resolve shadowed locals through ancestors instead of searching every same-name scope (#254).
- Decide suppression from the flagged declaration's syntax ancestry (`Violation.Node`) instead of re-resolving types, methods and fields by name and line; a suppression on an outer type now also covers its nested types (#159).
- Discover declared locals once in `LocalDeclarations` so naming, camelCase and unused-local rules support the same declaration forms (#161).
- Remove the unused `Rules.Registry`, give `RuleRefResolver` a direct `Loader` dependency, and fold enable/disable filtering into `Loader.Load(spec, enable, disable)` (#162).
- Strengthen explicitness regression tests to preserve distinct findings and detect duplicate records.
- Cache parsed rule property lists, sets, and culture-aware regular expressions for reuse during analysis. Cache entries persist for the lifetime of each properties instance.
- Replace the public `RuleContext.CompileRegex` method with `Properties.Regex`.

### Fixed

- Explicitness: Lazy values that flow through generic or extension identity helpers, bounded recursion, and List or array element reads, so these report ImplicitInput instead of UnknownEffect (#245).
- Explicitness: a closure that rebinds a captured Lazy and is only invoked as a statement of its enclosing body is ordered at the invocation, so it no longer reports UnknownEffect on the closure or the body (#242).
- Explicitness: `out var` declarations take the callee parameter's type, a `ref` argument the callee always overwrites loses its earlier value, `out` through a write-only `ref` alias reads nothing, and a by-value overload beats an `in` overload for an unmarked argument (#243).
- Explicitness: an iterator reached through `Lazy<IEnumerable<T>>.Value` or a delegate is reported where it is iterated, not where it is created, and no longer adds an unresolved-deferred `UnknownEffect` (#247).
- Explicitness: a `ref` argument is reported as a read only when the callee reads it, write-only `ref` aliases no longer report reads, and tuple swaps such as `(f, g) = (g, f)` resolve callables from before the assignment (#252).
- Storage analysis of layered helpers that each call the next one twice no longer takes exponential time: call-memo keys cap the call-path scope at four frames and ignore cached call values that belong to other frames (#255).
- Forget a Lazy factory that a definite rebinding replaces: constant `if (true)` and `?:` conditions, both arms of an if/else, and loops that always assign (part of #241; closure-captured rebinding is not covered).
- Resolve an instance `Lazy` field read through another receiver (`holder.cell.Value`) to its initializer factory instead of reporting UnknownEffect (#244).
- Report a caller's implicit output when a captured alias is changed through an intermediate local function that never mentions the alias (#260).
- Warn through `Loader.Warn` (shown with `--verbose`) when a same-named rule from an earlier comma-separated ruleset is replaced by a later one; last-wins selection and in-ruleset overrides are unchanged (#169).
- Report iterator effects when sequences are consumed by `Contains`, spread, list construction, or `AddRange`.
- Group interleaved violations by file in XML, HTML, JSON, and Checkstyle reports, and combine Checkstyle processing errors with their file's findings.
- Detect static field access outside the scopes of catch variables and query range variables.
- Count paths inside `checked` and `unchecked` statement blocks when calculating NPath complexity.
- Apply `--ignore-tests` to explicit files and directories inside test-named directories.
- `UnusedPrivateMethod` no longer flags private generic methods referenced with explicit type arguments through a bare call, a bare method group, or a conditional access (`Echo<string>(1)`, `Grouped<string>`, `other?.Reset<int>()`) (#294).
- `UnusedPrivateMethod` no longer flags a private static `Main` entry point the runtime calls, for any compiler-accepted entry shape (`void`/`int`/`Task`/`Task<int>`, with no parameter or a single `string[]`); an instance `Main` or any other signature named `Main` is still reported (#295).
- Pin the .NET SDK to 8.x with a root `global.json` (`rollForward: latestFeature`) so Stryker test discovery no longer aborts when a newer SDK (e.g. 11) is installed on the runner: SDK 11 build output is incompatible with Stryker 4.16's bundled pre-18 TestPlatform, which `NullReferenceException`s in `GetTestHostPath` and reports 0 tests, while `dotnet test` with the SDK's own newer TestPlatform kept passing (#297).

## [0.2.23] - 2026-11-07

### Fixed

- Describe mutations in local functions, lambdas, and lazy factories as changes to captured storage rather than to an argument, including captured parameters.

## [0.2.22] - 2026-11-02

### Added

- Add `UnknownEffect` to the explicitness ruleset and propagate same-file callable effect summaries to a fixed point, including local functions, lambdas, recursive cycles, and simple returned-callback factories.
- Track iterator, LINQ, and `Lazy<T>` execution separately from deferred creation, and transfer recognized callback and constructor effects to their execution sites.

### Changed

- Document the explicitness ruleset's supported calculation subset and uncertainty boundaries, including shallow-copy reachable ownership and unresolved dynamic behavior.
- Treat receiver field reads as explicit inputs and receiver mutations as implicit outputs in the default explicitness ruleset. The strict ruleset retains its instance-state findings.
- Speed up explicitness storage analysis by reusing callee executions with matching call contexts and starting environments, and by indexing per-file declarations, writes, and callable owners once. Mutually recursive helpers no longer take minutes per file.

### Fixed

- `GlobalVariable` recognizes a catch variable that shadows a static field instead of treating assignment to that local as a field mutation.
- Resolve delegate values through reaching bindings across loops, tuple deconstruction, `ref` local aliases, `out` arguments, and captured variables, and select method-group and same-file call overloads by arity, named arguments, `ref`/`out`/`in` modifiers, and literal types.
- Execute implicit parameterless same-file constructors, instance initializers, and base constructor chains at the call or initializer line, run custom event accessors on `+=` and `-=` subscriptions, treat preset `Lazy<T>` values as non-factories while forwarding delegate presets through `.Value`, treat `out` arguments as write-only targets, and deduplicate findings per printed owner and rule at the earliest site.
- Give explicit and target-typed `Lazy<T>` factories in declarations, assignments, returns, switch expressions, and typed delegate results the `<lazy>` owner. Bind reordered `valueFactory` arguments by name, follow reaching bindings at `.Value`, and preserve earlier aliases after replacement.
- Resolve lazy factories through subclasses, identity helpers, static constructor assignments, `out` arguments, and non-virtual instance or extension force helpers. Direct parameter replacement forces only the replacement; partly known factory values retain uncertainty.
- Transfer default Lazy value-constructor effects and conditional `.Value` effects at the forcing site. Keep scalar defaults quiet and retain property-dispatch uncertainty when a subclass hides `Value`.
- Analyze expression-bodied properties, indexers, event accessors, and instance initializers. Keep lambdas nested inside a Lazy factory distinct from the `<lazy>` owner.
- Preserve unseeded `Random` input when target-typed constructors infer their types from assignments or returns.
- Preserve storage locations through `ref` locals and collection removal or reordering, and apply deferred iterator, LINQ callback, and `Lazy<T>` storage writes when the work executes.
- Resolve omitted callback parameter types from known delegate contexts, and prune literal-false loop bodies and conditional-expression arms without general constant folding.
- Retain caller aliases inserted into fresh list, array, and field holders, including helper writes and returns; preserve private storage after exact replacement.
- Report a callee's `ref` or `out` write through a caller parameter's field or element, such as `Set(ref box.Slot)`, as a change to the object holding that slot. Writes into a private copy's slot, such as `Set(ref clone[0])` or a `ref` local into a helper's cloned argument, stay quiet.
- Bind a method group's own parameters to the delegate call's arguments, so `Setter s = Set; s(ref xs[0]);` and `Action<int[]> drain = Drain; drain(xs);` report changes to `xs`.
- Normalize sized array types, execute target-typed constructors, and report uncertainty for compound operators, custom conversions, and conditional property or indexer dispatch.
- Ignore explicitness effects in statement arms guarded by literal `false`, while still analyzing the reachable arm of literal branches.
- Preserve lexical identity when resolving callback arguments, and substitute callback parameter effects through the callback invocation's actual arguments before propagating them to callers.
- Treat `Clone()` as a known shallow copy for explicitness ownership, so mutating a cloned array's outer storage does not become an unknown effect.
- Populate explicitness JSON metadata with the actual callable owner, including callbacks, instead of only embedding the callable name in the description.
- Preserve outer and reachable storage origins through shallow copies, conditional bindings, loop-carried aliases, and returned closures; keep captured bindings distinct from callback arguments.
- Recognize mutable readonly static storage changed through returned aliases, and report uncertainty for unsupported property, indexer, operator, and event dispatch.

### Known limitations

- Since 0.2.21, `GlobalVariable` can miss static field writes when a catch or query range variable elsewhere in the method has the same name ([#258](https://github.com/quality-gates/messharp/issues/258)).
- The opt-in explicitness rules can miss iterator effects consumed by `Contains`, spread expressions, the `List` constructor, or `AddRange` ([#250](https://github.com/quality-gates/messharp/issues/250)).
- Explicitness analysis of branching same-file helper chains can grow exponentially ([#255](https://github.com/quality-gates/messharp/issues/255)).

## [0.2.21] - 2026-10-04

### Fixed

- `ShortVariable` and `LongVariable` now check parameters declared by simple lambdas, parenthesized lambdas, and anonymous methods, so those names no longer escape member-body analysis (#227).
- `UnusedFormalParameter` no longer reports a `ref` parameter that is only written in the body, by assignment (`counter = 1;`), tuple deconstruction (`(a, b) = (1, 2);`) or an `out` argument (`Helper(out counter);`). As with `out` parameters, the write reaches the caller. A `ref` parameter that is neither read nor written is still reported, and so is a by-value parameter that is only overwritten (#223).
- `[SuppressMessage]` and `@SuppressWarnings` on a property now suppress matching violations from its accessors, including findings inside accessor bodies and the `CamelCaseMethodName` finding for `get_X`/`set_X`. A `[SuppressMessage]` attribute on a single accessor (`[SuppressMessage(...)] get { ... }`) now suppresses that accessor only. `--strict` still reports the suppressed findings (#226).

## [0.2.20] - 2026-09-30

### Fixed

- `UnusedLocalVariable` and `UnusedPrivateField` now treat `out` arguments as writes, not reads: a local or private field that is only passed as `Helper(out x)`, `Helper(out _f)` or `Helper(out this._f)` is reported. `ref` arguments still count as reads. As a consequence, `UnusedFormalParameter` now reports a non-`out` parameter that is only overwritten through an `out` argument, the same as `p = 1;`, and `UnusedPrivateField` reports a field assigned only as a qualified tuple target such as `(_a, this._b) = (1, 2);` (#196).
- `UnusedLocalVariable` no longer reports a variable declared by `using var x = …;`, `using (var x = …) { }` or `await using var x = …;`: disposal at scope exit is a use, matching the C# compiler and the already-exempt `using var _`. `ShortVariable` and `LongVariable` still check these names (#197).
- `UnusedLocalVariable` now reports unread variables declared by a `switch` statement case label (`case string s:`), a switch-expression arm (`string s => 1`) or a `catch` clause (`catch (Exception ex)`), as it already did for `is` patterns. A read in a `when` clause, section body or arm expression counts as use; discards and type-only catches declare nothing. `CamelCaseVariableName` checks the same names. Nested patterns are still not collected (#198).
- `UnusedFormalParameter` now reports unused class and struct primary constructor parameters. A read anywhere in the type (field or property initializer, member body, or `: Base(x)` argument) counts as use; reads bound to a member's own same-named parameter or local, or made inside a nested type, do not. Positional record parameters (public state) and `partial` types (another part may read the parameter) are not checked (#199).
- `ImplicitInput` now reports an unseeded `Random` created with target-typed `new()` in a declaration, such as `Random r = new();` or `Random? r = new();`, the same as `new Random()`. Seeded `new(1)` stays quiet. A target-typed `new()` whose type the syntax does not show (assignment, return, argument) is still not checked (#200).
- `CouplingBetweenObjects` now counts types that appear as generic type arguments, tuple elements or nested generics. For example, `Task<Customer>` counts `Customer`, and `List<Customer>` counts both `List` and `Customer`. Built-in wrappers (`Task`, `ValueTask`) and namespace qualifiers are still not counted (#201).
- `ImplicitOutput` (and `ImplicitInstanceOutput`) now reports state written inside a nested tuple deconstruction, such as `C` in `(B, (C, _)) = (1, (2, 3));`. Previously only the outer tuple level was flattened, so the inner tuple was treated as one target that named no state (#202).
- A ruleset whose `<rule ref>` chain leads back to a ruleset already being loaded (for example `a.xml` → `b.xml` → `a.xml`, or a file that refs itself) now fails the run with exit code 1 and `error: Cyclic ruleset ref: …`. Before, the cycle was skipped without a message, and an empty result exited 0 as a clean analysis (#203).
- The `gitlab` renderer now reports a parse error at its diagnostic's line (`location.lines.begin`), for example 4 for `CS1026: ) expected on line 4`. Before, it always used line 0, which does not exist. An error with no known line, such as an I/O failure, now uses line 1. Message text and other renderers' output are unchanged (#204).
- `BooleanGetMethodName` now reports `GetX()` methods that return a nullable boolean: `bool?`, `System.Boolean?`, `Nullable<bool>` or `System.Nullable<bool>`. Before, only `bool` and `System.Boolean` were checked. Nullable non-boolean returns such as `int?` stay quiet (#205).

### Changed

- The four explicitness rules now share one analysis per method: class state (including other partial parts) is gathered once per class and each method body is walked once per engine analysis, instead of each rule re-gathering and re-scanning. Findings, messages and report order are unchanged (#193).

## [0.2.19] - 2026-09-27

### Fixed

- `UnusedFormalParameter` no longer reports `out` parameters assigned via tuple deconstruction, such as `(x, y) = (1, 2);` or nested `(x, (y, _)) = ...` (#188).
- `GlobalVariable` now detects static fields mutated through a generic class qualifier (`Cache<T>.Counter++`) or assigned via tuple deconstruction (`(StateA, StateB) = (1, 2);`), including nested tuples (#189).

## [0.2.18] - 2026-09-23

### Fixed

- Expose expression bodies of expression-bodied destructors in `MethodModel.EffectiveBody`, making arrow-bodied destructors visible to body-based rules including `DevelopmentCodeFragment`, `CyclomaticComplexity`, `NPathComplexity`, and `StaticAccess` (#180).

## [0.2.17] - 2026-09-23

### Added

- Add the opt-in `explicitness` ruleset, based on the implicit inputs and outputs of *Grokking Simplicity*. `ImplicitInput` reports data that enters a method other than through its arguments: reads of the class's own mutable static state, the clock, environment, console input, file reads, and random or GUID sources. `ImplicitOutput` reports data that leaves a method other than through its return value: writes to static state or its objects, changes to argument objects, `ref`/`out` writes, and console, trace, file, environment and process effects. The `explicitness-strict` ruleset adds `ImplicitInstanceInput` and `ImplicitInstanceOutput`, which also report an instance method's reads and writes of its own fields and properties.

## [0.2.16] - 2026-09-22

### Added

- Add deep `Engine` entry points, `Engine.Analyze(string source, IEnumerable<IRule> rules)` and `Engine.Analyze(SourceFile file, IEnumerable<IRule> rules)`, that encapsulate AST parsing, dispatch across file, class, interface, and method rules, and suppression filtering behind a single call. Callers no longer need to parse via `ModelBuilder` or construct XML-modelled `RuleSet` containers to analyze code with a flat collection of rules (#160).

### Fixed

- Escape GitHub Actions workflow-command data segments, preventing rule descriptions, names, and processing-error messages from injecting additional commands when they contain `%`, carriage returns, or line feeds (#172).
- Strip characters that are illegal in XML 1.0 (U+0001–U+0008, U+000B, U+000C, U+000E–U+001F, U+FFFE, U+FFFF) from XML, Checkstyle, and HTML output via the shared escape path, so reports for files whose names contain control characters remain well-formed for strict XML consumers; legal tab, line feed, carriage return, and all other Unicode characters pass through unchanged (#171).
- Warn on malformed rule priorities and treat them as explicit priority 0, matching phpmd's filtering behavior instead of silently falling back to priority 3 (#170).
- Include enum declarations and enum members in the type model so naming and code-size rules analyze enum names and values (#168).
- Include executable property accessors, including expression-bodied accessors, operator overloads, conversion operators, and destructors in the method model so all rules can analyze their bodies (#167).
- Count C# pattern combinators (`and`, `or`, `not`) as cyclomatic complexity decision points, including nested and mixed patterns; NPath complexity semantics remain unchanged (#166).
- Route `CleanCodeRulesTests` through the production `Engine` dispatch instead of an ad-hoc in-test method-rule loop, so CleanCode test evidence now exercises production rule dispatch and suppression filtering (previously bypassed, making those results test-layer-only). A hand-rolled `.Apply(ctx, ...)` dispatch no longer remains anywhere in the test suite (#160).

## [0.2.15] - 2026-09-20

### Fixed

- Name the violated convention in the `CamelCasePropertyName` message: public fields and auto-properties report "is not named in PascalCase", private fields report "camelCase", and `static readonly` fields report "PascalCase or camelCase". The bundled message is now `The property {0} is not named in {1}.`; custom rulesets that keep the old message still work (#152).
- Percent-encode SARIF `artifactLocation.uri` values and normalize backslashes to forward slashes across all platforms, ensuring emitted SARIF validates against the OASIS SARIF 2.1.0 schema for paths containing spaces, ampersands, or non-ASCII characters (#151).
- Do not report `StaticAccess` for instance property chains (e.g. `obj.Prop.Method()`), `this`, `base`, field, and local variable member access chains, ensuring only static method invocations on type or namespace-qualified type receivers are reported (#150).
- Resolve private member usage across every part of a `partial` type in the analysed paths, so `UnusedPrivateField` and `UnusedPrivateMethod` no longer report members that are declared in one file and used only in another part of the same partial type (e.g. `*.Designer.cs` or generated parts). The runner now parses all files before analysing them. Parts are matched by namespace, containing types, name, and generic arity (#149).
- Do not report `CamelCaseParameterName` for positional parameters of `record`, `record class`, and `record struct` declarations, which declare public properties and are conventionally PascalCase; primary-constructor parameters on plain classes and structs are still checked (#148).
- Resolve `SuppressionFilter.FindClass`/`FindInterface` by namespace (and, when ambiguous, innermost enclosing span) in addition to bare name, so violations in same-named types declared in different namespaces no longer leak suppressions from, or ignore suppressions on, an unrelated same-named type earlier in the file (#137).
- Treat identifier targets inside tuple deconstruction assignments (e.g. `(x, y) = (1, 2);`, `(_a, _b) = (1, 2);`) as pure writes rather than reads, so `UnusedLocalVariable`, `UnusedPrivateField`, and `UnusedFormalParameter` correctly flag locals, fields, and parameters that are only ever assigned via deconstruction (#140).
- Do not treat `private protected` (or `protected private`) fields and methods as private in `ModelBuilderHelpers.IsPrivate`, since these members are visible to derived types across files in the assembly and were previously false-flagged by `UnusedPrivateField`/`UnusedPrivateMethod` (#139).
- Include reads from constructor initializers (`: base(...)`, `: this(...)`) when analyzing `UnusedFormalParameter`, since `ConstructorInitializerSyntax` is a sibling of the constructor body rather than a descendant and was previously excluded from the read analysis (#138).
- Count `foreach` statements with variable deconstruction (e.g. `foreach (var (k, v) in items)`, represented by Roslyn as `ForEachVariableStatementSyntax`) as a decision point in `CyclomaticComplexity`, and stop discarding their loop body's control flow when computing `NPathComplexity` (#136).
- Scope catch clause variables to their `CatchClauseSyntax` and `foreach` iteration variables to the `foreach` statement in `ShadowMap`, so bare uses of same-named private fields or methods outside those constructs no longer produce false `UnusedPrivateField`/`UnusedPrivateMethod` violations (#130).
- Count variable declaration initializer complexity in `for` loops for NPath analysis (#129).
- Include local variables declared in `out var` arguments in `ShortVariable` and `LongVariable` naming analysis (#128).
- Do not report `DuplicatedArrayKey` for multidimensional array initializer rows (e.g. `new int[,] { { 1, 2 }, { 1, 3 } }`); only `{ key, value }` element initializers are treated as keyed entries (#126).
- Resolve the innermost enclosing type when filtering suppressions, so `[SuppressMessage]` and `@SuppressWarnings` on nested classes/interfaces and their methods are honoured for violations reported without an explicit class name (#127).

## [0.2.14] - 2026-09-13

### Fixed

- Create missing parent directories when writing reports with `--reportfile`, preventing `DirectoryNotFoundException` on clean checkouts or new output paths (#117).
- Build constructor models for C# primary constructors declared on classes, structs, and records so rules such as `ExcessiveParameterList` evaluate primary constructor parameter signatures (#116).
- Do not treat member access selectors, member bindings, or argument/initializer labels as reads of local variables or parameters in BodyAnalysis, preventing false suppression of UnusedFormalParameter and UnusedLocalVariable (#112).
- Ensure custom rule property overrides, messages, and descriptions take precedence when `csharp` or another composite ruleset already includes the rule (#115).
- Resolve documented bare rule references (e.g. `<rule ref="LongVariable">`) to built-in rulesets in custom ruleset files, and allow subsequent rule definitions to override properties and priorities of earlier imported rules (#114).
- Collect local variables declared in `for`, `using`, and `fixed` statements across naming and unused code rules (`LongVariable`, `ShortVariable`, `CamelCaseVariableName`, `UnusedLocalVariable`) (#113).
- Count control flow nested inside `using`, `lock`, `fixed`, and `unsafe` statements when computing NPath complexity, instead of discarding the wrapped body and reporting an NPath of 1 (#111).

## [0.2.13] - 2026-09-11

### Fixed

- Error and exit 1 on unresolvable rulesets or unknown rule references in ruleset XML files, matching phpmd semantics, instead of silently dropping them and exiting 0 (#105).
- Use an OS-aware path comparer in `PhysicalFileDiscoverer` so file deduplication respects case-sensitive filesystems, preventing files differing only in case from being silently dropped (#104).
- Do not descend into directory symlinks during file discovery, preventing cyclic directory walks, duplicate violation reporting, and path length limit errors (#103).
- Strip array ranks (`int[]`, `int[,]`, `int?[]`) before built-in classification in `CouplingBetweenObjects`, so arrays of built-in types no longer count as dependencies and arrays of user-defined types count once by element type (#87).

## [0.2.12] - 2026-09-10

### Changed

- Cap development Docker containers (`scripts/dotnet.sh`, `scripts/fuzz.sh`) at `--cpus=2 --memory=2g`, run Stryker.NET with `--concurrency 1` in the pre-push hook, and document the resource-safe mutation and Docker guidance in `AGENTS.md` (#84).

### Fixed

- Escape reserved characters in GitHub Actions workflow-command file properties so paths with special characters produce valid annotations (#92).
- Include named locals from nested deconstruction declarations in `ShortVariable` and `UnusedLocalVariable`, while excluding discards (#91).
- Resolve bare identifier reads against enclosing lexical scopes in `UnusedPrivateField` and `UnusedPrivateMethod`, so local variables and parameters that shadow a private field or method name no longer count as member usage (#90).
- Recognize fully qualified `System.Boolean` parameter and return types in `BooleanArgumentFlag` and `BooleanGetMethodName` (#89).
- Do not report explicit interface implementations as unused private methods, including qualified and generic interface implementations (#88).
- Include simple and deconstructed `foreach` iteration variables in `ShortVariable` and `LongVariable` naming analysis (#86).
- Reject a value-taking option (`--reportfile`, `--suffixes`, `--exclude`, `--enable`/`--only`, `--disable`, `--minimumpriority`, `--maximumpriority`) with no value, instead of treating end of input as an empty value or swallowing the following option, and reject positional arguments beyond the required paths, format, and ruleset. Both cases now emit an argument error and exit 1 (#85).

## [0.2.11] - 2026-09-10

### Fixed

- Report the parser's recoverable syntax diagnostics as processing errors, so syntactically invalid files are listed as errors (in every renderer that shows errors) and drive exit code 1 instead of being silently reported as clean (#75).
- Resolve `GlobalVariable` mutation targets against enclosing lexical scopes, so a local or parameter that shadows a static field is no longer reported as a mutation of that field (#74).
- Include variables declared by direct C# declaration patterns in unused and naming rule analysis (#73).
- Report private fields that are only written by plain assignments as unused (#72).
- Assign each violation's package from the namespace of the declaring type, so files with multiple namespaces no longer attribute later types to the first namespace (#71).
- Analyze nested class, struct, record, and interface declarations instead of omitting them from the model (#70).
- Apply `--suffixes`, `--exclude`, and `--ignore-tests` filters to explicit file inputs as well as files discovered through directory walks (#69).

## [0.2.10] - 2026-09-09

### Fixed

- Count ternary conditional expressions (`? :`) in NPath complexity, including expression-bodied methods, returns, assignments, and local declarations (#58).
- Include processing errors in HTML, Checkstyle, GitLab, and SARIF reports so parse and I/O failures are visible in those formats (#59).

## [0.2.9] - 2026-09-08

### Fixed

- Accept `--help`, `-h`, and `--version` anywhere on the command line, not only as the first argument (#56).
- Resolve suppressions on overloaded methods by matching violations to the method's declared line range (#31).
- Honor `[SuppressMessage]` attributes and `@SuppressWarnings` comments placed on interface declarations and interface methods by resolving the declaring interface in `SuppressionFilter` (#53).
- Flag boolean parameters in public interface methods in `BooleanArgumentFlagRule` by treating interface methods as exported when declared without non-public accessibility in an exported interface (#54).
- Report every empty catch block in a method in `EmptyCatchBlockRule` instead of stopping after the first one, so multiple empty catch clauses in the same method are each flagged (#55).
- Include try, catch, and finally blocks when calculating NPath complexity, so try-catch control flow no longer reports a value of 1 (#57).


## [0.2.8] - 2026-09-08

### Fixed

- Detect static method invocations in expression-bodied methods and namespace-qualified receivers in `StaticAccessRule` (#32).
- Count C# 8+ switch expression arms in cyclomatic, NPath, and class complexity metrics (#33).
- Prevent `UnusedFormalParameter` false positives when parameters are read via compound assignments such as `count += 1` (#34).
- Do not flag constructors in `ShortMethodNameRule` when the containing class name is shorter than the configured minimum length (#35).
- Populate interface name on `ShortMethodNameRule` violations and model representation for interface methods, avoiding malformed messages like `::MethodName()` and setting `Violation.Class` to the interface name (#36).
- Detect duplicate negative integer keys in collection initializers in `DuplicatedArrayKeyRule` by recognizing `PrefixUnaryExpressionSyntax` unary minus numeric literals (#37).
- Report `UnusedPrivateField` violations at the field declaration line instead of the class declaration line via `RuleContext.ReportField`, enabling field-level suppression and accurate report locations (#38).
- Respect suppression attributes and comments on class constants and fields by searching constants in `SuppressionFilter.FindField` and associating `FieldModel.Node` with the field declaration syntax (#39).
- Count object creations in expression-bodied methods and constructors toward Coupling Between Objects (CBO) metrics in `CouplingBetweenObjectsRule` (#40).

## [0.2.7] - 2026-09-07

### Fixed

- Plumb `--strict` CLI flag through `RunOptions` to `Engine.Analyze`, enabling suppression filtering for BCL `[SuppressMessage]` attributes and phpmd `@SuppressWarnings` annotations, and reporting suppressed violations when `--strict` is passed (#24).

## [0.2.6] - 2026-09-06

### Added

- Development Dockerfile (`dev.Dockerfile`) for local containerized development (#27).

### Fixed

- Set runtime container `WORKDIR` to `/code` and default `CMD ["--help"]` in `Dockerfile` so relative scan paths resolve against mounted code and invoking the container without arguments displays usage help (#28).

## [0.2.5] - 2026-09-03

### Added

- Stable macOS Homebrew releases with self-contained Intel and Apple Silicon archives, checksums, immutable GitHub releases, and protected tap publication.
- Maintainer instructions for stable releases, tap publication, formula candidates, signing, and recovery.
- Committed git hooks mirroring CI locally: `githooks/pre-commit` (license check, `dotnet format`, warnings-as-errors build, unit tests, self-analysis — whole-tree, hard-failing) and `githooks/pre-push` (Stryker mutation testing scoped to the diff against `origin/main` via `--since`). Plain `sh` scripts, no hook-framework dependency; opt in once with `git config core.hooksPath githooks` (documented as a "Definition of Ready" step in `AGENTS.md`). Stryker is pinned in a new dotnet tool manifest (`.config/dotnet-tools.json`).

### Fixed

- Recursively resolve nested ruleset references in `RuleSet.Loader` (e.g. `<rule ref="csharp"/>` in custom rulesets) with circular reference protection (#15).
- Prevent `UnusedFormalParameter` false positives for C# `out` parameters assigned in method bodies (#16).
- Allow digits in constant names when `ConstantNamingConventions` is configured with `convention="upper"` (e.g. `HTTP_200_OK`, `SHA256`) (#17).
- Prevent 32-bit signed integer overflow in `NPathMetrics` via saturating arithmetic (#18).
- Fix `LinesOfCodeMetrics.EffectiveLinesOfCode` scanner to skip comment delimiters inside string and character literals (#19).
- Enable code rules and metrics (`CyclomaticComplexity`, `NPathComplexity`, `ExcessiveClassComplexity`, `ExitExpression`, `DevelopmentCodeFragment`, `DuplicatedArrayKey`, `IfStatementAssignment`, `ShortVariable`, `LongVariable`, `Lcom4Calculator`) to analyze expression-bodied methods and constructors via `MethodModel.EffectiveBody` (#20).
- Match namespace-qualified calls (`System.Environment.Exit`, `System.Console.WriteLine`, etc.) in `ExitExpressionRule` and `DevelopmentCodeFragmentRule` (#21).
- Prevent duplicate key false positives in `DuplicatedArrayKeyRule` when literal keys have different types (e.g. `0` vs `"0"`, `null` vs `""`) by including the literal syntax kind in the lookup key (#22).
- Wire up the CLI `--color` option to select `AnsiRenderer` when text report format is requested (#23).
- macOS release archives now retain a native ad hoc code signature, so current macOS security policy permits Homebrew-installed executables to start.

### Changed

- Release validation and immutable publication now use the SHA-pinned shared Homebrew tap actions.
- Built-in ruleset loading now uses the `BuiltInRuleSetReader` seam.
- `scripts/dotnet.sh` now persists the container's `/root/.dotnet` in a named volume (so restored local tools like Stryker survive between runs) and passes host proxy settings (`HTTPS_PROXY`, `NO_PROXY`, `SSL_CERT_FILE`) into the container when set, so restores work behind egress proxies.
- The mutation-testing workflow installs Stryker with `dotnet tool restore` (pinned via the tool manifest) instead of a floating global `dotnet tool install -g`, which the new local manifest would otherwise shadow.

- Agent skills configuration: `docs/agents/issue-tracker.md` (GitHub Issues) and `docs/agents/domain.md` (single-context domain doc layout), referenced from a new `## Agent skills` section in `AGENTS.md`.
- Vendored the 21 engineering/productivity skills from [`mattpocock/skills`](https://github.com/mattpocock/skills) (MIT) into `.claude/skills/`, with provenance and license text in `.claude/skills/THIRD_PARTY_NOTICES.md`.
- `docs/agents/triage-labels.md`, mapping the `triage` skill's five canonical roles to this repo's label vocabulary (defaults kept as-is).

## [0.2.2] - 2026-06-24

### Added

- Coverage-guided fuzzing harness for discovering crashes and edge cases. Added dedicated fuzz project (`fuzz/MessSharp.Fuzz`), corpus seeds, AFL++ runner script (`scripts/fuzz.sh`), and findings storage. Targets C# source code and ruleset XML parsing independently.

## [0.2.1] - 2026-06-24

### Fixed

- Corrected README quick-start wording so it no longer claims the default `csharp` example is the exact CI self-analysis command, and documented the stricter `csharp,codesize,design` CI ruleset combination.

### Changed

- Refactored `Runner` into an interface-driven pipeline (`IRunner`, `IFileDiscoverer`, `ISourceFileParser`), decoupling CLI orchestration and pipeline discovery from the physical file system.
- Added in-memory unit tests in `CliTests.cs` to verify option parsing, exit codes, and errors using virtual filesystem/parser fakes.

### Added

- Initial port of PHP Mess Detector to C#, mirroring messgo's architecture:
  Roslyn-based model builder, phpmd-pinned metrics (cyclomatic complexity,
  NPath, LOC), rule engine, phpmd-format ruleset XML loader with refs/
  excludes/overrides, file-discovery runner, and phpmd-compatible CLI with
  exit codes 0/1/2.
- Rule catalog across six rulesets: codesize (10), naming (7), unusedcode (4),
  cleancode (5), design (8), controversial (5) — adapted to C# semantics.
- Report renderers: text, xml, json, html, ansi, github, gitlab, checkstyle,
  sarif.
- Bundled `csharp` meta-ruleset (tuned default) and `opinionated` ruleset.
- Docker-only toolchain (`scripts/dotnet.sh`, runtime `Dockerfile`) and
  GitHub Actions CI with self-analysis.
