This is common guide to package and release Mass Image Compressor. 

# Building a release
Release builds are scripted; no project or code file needs editing. See `../miCompressorSetup/README.md`.
- `build-release.ps1`: installer and portable zip (unpackaged). GitHub Actions runs it on a tag push.
- `build-store.ps1`: Microsoft Store `.msixupload`, built with `-p:StoreBuild=true`, which turns on `CodeConsts.IsForStoreDistribution`. If you are not Cognirush Labs, change `Package.appxmanifest` > `Identity` (`Name`, `Publisher`) to your own Store reservation.

# Native AOT
Publishing compiles the app to native code (`PublishAot` in `miCompressor.csproj`). Normal builds and debugging still run as usual.
- Publishing needs the Visual Studio C++ build tools ("Desktop development with C++"). The release scripts put `vswhere.exe` on `PATH` so the compiler can find them.
- `build-release.ps1` leaves the native `.pdb` (~68 MB) out of `dist` and copies it to `Output\symbols\`; keep a copy with each release to read crash dumps. The Store package carries it in its `.appxsym`.
- Code that native AOT can't run fails the build: reflection-based JSON, late-bound COM (`dynamic`), WinRT classes not marked `partial`, and XAML `{Binding}` paths. Use `x:Bind`; `FileTreeSelectionView.xaml` shows what to do where `{Binding}` can't be avoided. Settings types saved through `AppSettingsManager` must be listed in `SettingsJsonContext`.

# Version Upgrade
**General rules for version increase** - Increase Major version if code is rewritten. Increase minor version if you want user to update the software (shows notification in software). Increase patch version if you want to make a new release but do not want to in-software notification to prompt user to update the software. 

The version is set by hand in four files. The release scripts stop if they differ:
  - `CodeConsts.cs` > `Version`
  - `miCompressor.csproj` > `PropertyGroup` > `Version`
  - `Package.appxmanifest` > `Identity[Version]` (as `x.y.z.0`)
  - `../miCompressorSetup/MIC_Setup.iss` > `MICAppVersion`



# Creating your own distribution

Modifying software source for personal/closed group release: Make sure source is publicly available (AGPL license terms) and binaries are NOT publicly available. 

Below rules apply for public release of binaries.

## Basic Rules
- Change the name of application to something like `Mass Image Compressor (<YOUR PORT NAME>)` if it is a public release. 
- If your changes aren't major rewrite, update only minor version.
- Modify VersionChecker.cs > VersionUrl to something yours, or just keep VersionUrl an empty string. 

You are free to distribute without any changes mentioned below if you are redistributing binaries created by Cognirush Labs LLP. But if you have built the binary yourselves, you must follow below practice to disassociate your distribution from Cognirush Labs LLP. 

## Do not change original license
You are bound by AGPL license with which this software (original)  is distributed. Any redistribution must carry the same license.

## Disclosure 
Please make sure you do not imply it in anyway affiliated with Cognirush Labs LLP. So please put below notice in your software description. 

```
This is an independent fork of Mass Image Compressor licensed under the GNU AGPL.
Source code (this version): `<your source-code link>`· 
Not affiliated with or endorsed by the original authors i.e. Cognirush Labs LLP.
```

## Removing Cognirush Support Channels
We are a small team with limited resources. **To avoid confusion for everyone, please handle support request for your custom distribution yourself**. Here is general guidance:  

1. Simplest way to do this, is, find all `HyperlinkButton` in the xaml files and either remove it, or change it to point to your support channels. 
2. Modify references to Cognirush Labs in `csproj` file, such as `Authors`, `PackageProjectUrl`, `RepositoryUrl`
3. Modify Copyright in `csproj` file to add your own copyright (as a fork maintainer), without removing original copyright of Cognirush Labs LLP.

Again, nothing to be paranoid about redistributing the modified version of Mass Image Compressor. If you are confused, contact us 🙂 We will help you.

