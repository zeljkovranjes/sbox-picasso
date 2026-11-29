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

### Expected behavior

Load time grows in step with the code: a few seconds for a few MB.
