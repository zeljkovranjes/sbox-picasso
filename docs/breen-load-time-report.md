# Breen load time (filed as Facepunch/sbox-public#12485)

Standalone repro and CPU profile: https://gist.github.com/60e1b59a4184f4ca82fa3c74d329b00b

26.11.24a (Breen 1.0.0-rc.48). Also reproduces on rc.52.

### Describe the bug

`ScriptModule.ApplyBatch` slows down with the square of the code size. Our addon (Workshop 3847505906, 5.5 MB of `.csx`) takes about 66 s to load, and players sit on the loading screen for it.

Standalone, generated code, no s&box (seconds):

| Code | rc.48 | rc.52 |
|---|---|---|
| 100 classes (0.5 MB) | 5.8 | 3.9 |
| 200 classes (1.1 MB) | 14.2 | 12.7 |
| 300 classes (1.6 MB) | 28.5 | 32.2 |
| 400 classes (2.1 MB) | 47.2 | 52.0 |

```mermaid
xychart-beta
    title "ApplyBatch time vs code size"
    x-axis "classes" [100, 200, 300, 400]
    y-axis "seconds" 0 --> 55
    line [5.8, 14.2, 28.5, 47.2]
    line [3.9, 12.7, 32.2, 52.0]
```

CPU profile of rc.52, 300 classes:

| Where the time goes | Share |
|---|---|
| `Emitter.BudgetRegions` → `IsPure` | 36% |
| `PreparedCode.State.Copy` / `CopyStack` | 20% |
| `PreparedCode.MergeExceptionEdges` | 16% |
| GC polling (allocation pressure, overlaps the above) | 32% |

### To Reproduce

A console app with only the Breen NuGet package: https://gist.github.com/60e1b59a4184f4ca82fa3c74d329b00b (`Program.cs`, `BreenRepro.csproj`). Run `dotnet run -c Release`. It times `ApplyBatch` on generated code at 100, 200 and 400 classes.

The same gist has the profile as collapsed stacks (`breen-rc52-applybatch.folded.txt`), which opens in speedscope.app.

#### Then a second compile when the first object is made

After `ApplyBatch`, the first construction of any script type (the first `GameObjectSystem` in `Scene.InitSystems`, so on the loading screen) runs `ScriptTypeHost.CheckConstruction`. That compiles the module's startup program on the main thread. Our addon (829 files, 12,567 methods; editor process, Breen rc.48, stages from `CompilationTiming.Observe`):

| Step | Time |
|---|---|
| `ApplyBatch` | 78-83 s |
| First construction | 42-43 s |
| ↳ `Prepare` (x2) | 14.8 s |
| ↳ `BodyExpressions` (12,567 bodies, again) | 28.6 s |
| Each later first construction | 2 ms to 1 s |

`ModuleCompilationCache` reuses a body built by `ApplyBatch` only if `DescribeBody` accepts it. A body is refused for any of these: a lambda, `foreach` over a disposable enumerator, a `try`, a non-numeric cast, a pattern local, an implicit conversion, a captured local. Most real methods have one. Standalone, 150 one-class files with 12 methods each:

| Method bodies | `ApplyBatch` | First construction |
|---|---|---|
| A lambda and a `foreach` over a `List` | 7.0 s | 7.0 s |
| A lambda, no loop | 4.1 s | 3.5 s |
| A `foreach`, no lambda | 5.3 s | 4.1 s |
| A `for` loop, no lambda | 4.0 s | 0.4 s |
| Neither | 2.8 s | 0.2 s |

So players wait for the scripts to be compiled once in `ApplyBatch` and mostly again on the first construction.

### Expected behavior

Load time grows in step with the code: a few seconds for a few MB. Bodies built by `ApplyBatch` are reused on the first construction, not built again.
