# Contributing to PC Optimizer

## Branching

- `main`: stable, release-ready code only
- `develop`: integration branch
- `feature/<name>`: new features branched from `develop`
- `fix/<name>`: bug fixes branched from `develop`
- `hotfix/<name>`: urgent fixes branched from `main`

## Commit Convention & DCO Sign-Off

All commits must follow Conventional Commits **and** include a Developer Certificate of Origin (DCO) `Signed-off-by` line (`git commit -s`):

```text
type(scope): clear description

Signed-off-by: Your Name <your.email@example.com>
```

By adding `Signed-off-by`, you certify that you wrote the contribution or otherwise have the right to submit it under the project's [MIT License](LICENSE).

Examples:
- `feat(cleaner): add safe temporary file scanner`
- `fix(ram): correct available memory calculation`
- `test(core): add ByteFormatter unit tests`

## Community Standards

Please follow our [Code of Conduct](CODE_OF_CONDUCT.md) in all issues, pull requests, and discussions.

## Pre-Commit Checklist

1. Build both `Release|x86` and `Release|x64`.
2. Run all test suites for both architectures.
3. Run `git diff --check`.
4. Never commit build outputs, logs, `.env` files, or private keys.
