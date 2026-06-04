# Contributing

Thanks for your interest in improving BackendCacheLab.

This repository is intended to stay small, readable, and educational. Contributions should improve clarity, correctness, tests, documentation, or the learning value of the project.

## Local Setup

```bash
dotnet restore
dotnet build
dotnet test
```

Run the API:

```bash
dotnet run --project src/BackendCacheLab.Api --urls http://localhost:5000
```

Run benchmarks:

```bash
dotnet run --project src/BackendCacheLab.Benchmarks -c Release
```

## Contribution Guidelines

- Keep the core cache implementation easy to read.
- Prefer focused changes over broad rewrites.
- Add or update tests when behavior changes.
- Update the README when public behavior, commands, or examples change.
- Avoid adding infrastructure that distracts from the learning goal.

## Pull Request Checklist

- Code builds successfully.
- Tests pass.
- Public behavior is documented.
- New code follows the existing style.
- Benchmarks are updated if performance claims change.

