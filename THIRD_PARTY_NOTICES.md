# Third-Party Notices

PC Optimizer is licensed under the [MIT License](LICENSE).

## Runtime & Platform Components

- **Microsoft .NET Framework 4.8** — Standard Windows runtime and Base Class Library (`System`, `System.Core`, `System.Drawing`, `System.Windows.Forms`, `System.Management`, `System.Security`, `System.Web.Extensions`). Used dynamically on Windows; not redistributed inside this repository.
- **Segoe UI Font** — Standard Windows system typeface referenced by name at runtime; not bundled or redistributed.

## Build & Packaging Tools (Not Bundled in Source)

- **Inno Setup** — Used during release builds to compile `installer/setup-x64.iss` and `installer/setup-x86.iss` into Windows setup executables.

## Project-Owned Assets

- `src/PCOptimizer.UI/Controls/VectorIcons.cs` — Custom GDI+ vector icons written for PC Optimizer.
- `src/PCOptimizer.UI/Assets/app.ico` and `src/PCOptimizer.UI/Assets/logo.png` — Project-owned application icon and logo.
