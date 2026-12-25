# Contributing to PC Optimizer

## Branching

- `main`: stable, release-ready code only
- `develop`: integration branch
- `feature/<name>`: new features branched from `develop`
- `fix/<name>`: bug fixes branched from `develop`
- `hotfix/<name>`: urgent fixes branched from `main`

## Commit Convention

Use Conventional Commits:

```text
type(scope): clear description
```

Examples:
- `feat(cleaner): add safe temporary file scanner`
- `fix(ram): correct available memory calculation`
- `test(core): add ByteFormatter unit tests`

## Pre-Commit Checklist

1. Build both `Release|x86` and `Release|x64`.
2. Run all test suites for both architectures.
3. Run `git diff --check`.
4. Never commit build outputs, logs, `.env` files, or private keys.
