# Contributing

## Build and test

Building requires PowerShell 7.6 or newer and the .NET 10 SDK or newer.

```powershell
pwsh -NoProfile -File ./build.ps1
Import-Module ./output/ISpy.psd1
pwsh -NoProfile -File ./build.ps1 -Task Package
```

The build restores tools listed in `requirements.psd1`, builds both targets, generates help, and runs tests. Newer installed stable tool versions are accepted. Missing tools are restored from `pwsh.gallery`, with an explicit PSGallery fallback. Test results are written to `artifacts/test-results`; packages are written to `artifacts/packages`.

GitHub Actions validates changes on Windows, Linux, and macOS, with a Windows PowerShell 5.1 smoke check. The manual **Release minor** workflow increments the minor version; **Release bugfix (+1 build)** increments the third component. Releases require `PSGALLERY_API_KEY` and permission to push the version commit to the default branch.

Edit command help under `docs/en-US`. Help generation reads these files without rewriting them. Include parameter descriptions and explained examples when adding or changing commands.
