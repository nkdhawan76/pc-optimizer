# Development Guide

## Architectural Rules

1. **Separate Read-Only Monitoring from System-Changing Actions**: UI controls must never invoke destructive file, registry, or process APIs directly.
2. **Preview, Confirm, Log, Rollback**: Every system-modifying feature must scan/preview first, require explicit user confirmation, write structured logs, and support undo/restore where practical.
3. **C# / .NET Framework 4.8 Compatibility**: Avoid platform APIs unavailable on Windows 7 SP1–11 without explicit OS checks, and ensure both `x86` and `x64` builds compile cleanly.

## Branch Workflow

```bash
git checkout develop
git pull origin develop
git checkout -b feature/smart-cleaner
```

Build and test both `x86` and `x64` before committing.
