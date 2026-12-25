# Testing Guide

## Automated Test Suites

The solution includes three self-hosted test executables that run on both `x86` and `x64` without external package dependencies:

1. `PCOptimizer.Core.Tests`: Unit tests for `ByteFormatter` and `DashboardService` (including fault isolation).
2. `PCOptimizer.System.Tests`: Live system monitoring tests for `MemoryMonitorService`, `CpuMonitorService`, `DiskMonitorService`, and `SystemInfoService`.
3. `PCOptimizer.Integration.Tests`: End-to-end test verifying `DashboardService`, `CleanupHistoryStore`, and `FileAppLogger` using isolated temporary directories.

## Running Tests Locally

After building `Release|x64` and `Release|x86`:

```powershell
.\tests\PCOptimizer.Core.Tests\bin\x64\Release\PCOptimizer.Core.Tests.exe
.\tests\PCOptimizer.System.Tests\bin\x64\Release\PCOptimizer.System.Tests.exe
.\tests\PCOptimizer.Integration.Tests\bin\x64\Release\PCOptimizer.Integration.Tests.exe

.\tests\PCOptimizer.Core.Tests\bin\x86\Release\PCOptimizer.Core.Tests.exe
.\tests\PCOptimizer.System.Tests\bin\x86\Release\PCOptimizer.System.Tests.exe
.\tests\PCOptimizer.Integration.Tests\bin\x86\Release\PCOptimizer.Integration.Tests.exe
```
