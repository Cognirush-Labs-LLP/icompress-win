# Releasing Mass Image Compressor

Three builds come out of a release:

| Build | Made by | Published to |
|---|---|---|
| Installer `MassImageCompressorInstallerV<x_y_z>.exe` | `build-release.ps1`, run by GitHub Actions on a tag push | GitHub release (draft), winget, SourceForge |
| Portable `MassImageCompressorPortableV<x_y_z>.zip` | same run | GitHub release (draft), SourceForge |
| Store `miCompressor_<x.y.z>.0_x64.msixupload` | `build-store.ps1`, run locally | Partner Center, uploaded by hand |

## Prerequisites (local)

- .NET 10 SDK
- Visual Studio with the WinUI application development workload and the C++ desktop tools (native AOT needs the C++ linker)
- Inno Setup 6 or 7

## 1. Set the version

The version is set by hand in four places. Both scripts stop if they differ:

- `miCompressor/core/common/CodeConsts.cs`: `Version = "4.3.0"`
- `miCompressor/miCompressor.csproj`: `<Version>4.3.0</Version>`
- `miCompressor/Package.appxmanifest`: `Version="4.3.0.0"` (the Store needs the 4th part to be 0)
- `miCompressorSetup/MIC_Setup.iss`: `#define MICAppVersion "4.3.0"`

## 2. Build and test locally

```powershell
.\build-release.ps1              # tests, publish, zip, installer
.\build-release.ps1 -SkipTests   # quicker, for trying the installer
```

Output goes to `Output\`: the installer, the portable zip, `release-notes.md` (a draft) and `symbols\` (the native .pdb, for reading crash dumps; not a release asset). GitHub Actions runs this same script.

To test the GitHub build without releasing: Actions > Release build > Run workflow (on `main`). The files come back as a workflow artifact and no release is made.

## 3. Release on GitHub

```powershell
git tag V4.3.0
git push origin V4.3.0
```

Tags are `V` plus the version, capital V. The workflow builds and creates a **draft** release titled `v4.3.0` with both files. The notes have the changelog link and the SHA256 table filled in. Write the changes for users (short bullets, issue numbers like (#5)), test the files, then publish.

If the build fails or the draft is wrong, nothing is public yet:

1. Delete the draft release on GitHub.
2. Delete the tag: `git tag -d V4.3.0` and `git push origin :refs/tags/V4.3.0`
3. Fix, commit, tag again, push.

After publishing, never move the tag or replace a file: winget pins the installer's SHA256. Fix with a new patch version instead.

## 4. winget

After the release is published, from your PC. Change the version in both places. Note the x64 flag.

```
wingetcreate update Cognirush.MassImageCompressor --urls "https://github.com/Cognirush-Labs-LLP/icompress-win/releases/download/V4.3.0/MassImageCompressorInstallerV4_3_0.exe|x64" --version 4.3.0
```

## 5. SourceForge

Upload the installer and zip by hand.

## Microsoft Store

```powershell
.\build-store.ps1
```

Builds `Output\store\miCompressor_<x.y.z>.0_x64.msixupload` with the Store flag on (no donation, SourceForge or macOS links; Store review link; no update check). No code or project file needs editing. The package is unsigned; the Store signs it. It includes the native symbols, so Partner Center can show crash stacks. Upload it in Partner Center.
