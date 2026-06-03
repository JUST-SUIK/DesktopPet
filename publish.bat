@echo off
setlocal enabledelayedexpansion

echo ============================================================
echo   DesktopPet - One-Click Publish Script
echo ============================================================
echo.

:: Check .NET 8 SDK
echo [1/4] Checking .NET 8 SDK...
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK not found. Please install .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0
    exit /b 1
)
for /f "tokens=*" %%i in ('dotnet --version') do set DOTNET_VER=%%i
echo       Found .NET SDK version: %DOTNET_VER%
echo.

:: Publish
echo [2/4] Publishing DesktopPet (Release, win-x64, self-contained single file)...
dotnet publish src\DesktopPet.Application\DesktopPet.Application.csproj ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -o publish\

if errorlevel 1 (
    echo ERROR: Publish failed. Check the build output above for details.
    exit /b 1
)
echo       Publish succeeded.
echo.

:: Copy config
echo [3/4] Copying config files...
if exist config\ (
    xcopy /E /I /Y config\ publish\config\ >nul
    echo       Copied config/ to publish/config/
) else (
    echo       WARNING: config/ directory not found, skipping.
)

:: Copy Assets
echo [4/4] Copying Assets...
if exist assets\ (
    xcopy /E /I /Y assets\ publish\assets\ >nul
    echo       Copied assets/ to publish/assets/
) else (
    echo       WARNING: assets/ directory not found, skipping.
)
echo.

:: Copy voice-presets.json
if exist src\DesktopPet.Application\voice-presets.json (
    copy /Y src\DesktopPet.Application\voice-presets.json publish\ >nul
    echo       Copied voice-presets.json to publish/
)

:: Done
echo ============================================================
echo   SUCCESS: DesktopPet published to publish\
echo.
echo   To run:
echo     1. Open the publish\ folder
echo     2. Edit appsettings.json to configure your AI API key
echo     3. Double-click DesktopPet.Application.exe
echo.
echo   For detailed instructions, see docs\QUICKSTART.md
echo ============================================================

endlocal
