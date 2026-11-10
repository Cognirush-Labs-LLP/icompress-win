@echo off
setlocal
SET DIST_DIR=dist
REM The installer ships the unpackaged app, so MSIX packaging (which needs a signing certificate) stays off.
SET PORTABLE=-p:WindowsPackageType=None -p:GenerateAppxPackageOnBuild=false
REM Publish compiles to native code (AOT), which needs the Visual Studio C++ build tools. The compiler finds them through vswhere.exe, which Visual Studio installs here.
SET "PATH=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer;%PATH%"
REM The native .pdb (~68 MB) stays out of dist. It is kept in bin\Release\...\win-x64\native\ for reading crash dumps.
SET NO_PDB=-p:CopyOutputSymbolsToPublishDirectory=false


echo Cleaning dist directory...
IF EXIST %DIST_DIR% (
    rmdir /s /q %DIST_DIR% || exit /b 1
)
mkdir %DIST_DIR% || exit /b 1

PUSHD ..\miCompressor || exit /b 1

dotnet clean || exit /b 1
dotnet build -c Release %PORTABLE% || exit /b 1
dotnet publish -c Release -r win-x64 --self-contained true %PORTABLE% %NO_PDB% -o ../miCompressorSetup/dist || exit /b 1

POPD

echo ****Build and publish completed successfully****