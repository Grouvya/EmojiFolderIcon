@echo off
REM Build script for EmojiFolderIcon
REM Builds Core and UI projects and publishes to publish folder

setlocal enabledelayedexpansion
set BUILD_DIR=%~dp0

echo.
echo ========================================
echo Building EmojiFolderIcon v2.0.0
echo ========================================
echo.

REM Find dotnet SDK
for /d %%D in ("%PROGRAMFILES%\dotnet\sdk\*") do (
    set "DOTNET_SDK=%%D"
)

if not defined DOTNET_SDK (
    echo ERROR: .NET SDK not found!
    echo Please install .NET 8.0 SDK from https://dotnet.microsoft.com/download
    exit /b 1
)

echo Detected .NET SDK: !DOTNET_SDK!
echo.

REM Build Core
echo Building Core project...
cd /d "%BUILD_DIR%Core"
"!DOTNET_SDK!\bin\msbuild.exe" EmojiFolderIcon.Core.csproj /p:Configuration=Release /p:Platform=x64
if !errorlevel! neq 0 (
    echo ERROR: Failed to build Core project
    exit /b 1
)
echo Core build completed successfully!
echo.

REM Build UI
echo Building UI project...
cd /d "%BUILD_DIR%UI"
"!DOTNET_SDK!\bin\msbuild.exe" EmojiFolderIcon.UI.csproj /p:Configuration=Release /p:Platform=x64
if !errorlevel! neq 0 (
    echo ERROR: Failed to build UI project
    exit /b 1
)
echo UI build completed successfully!
echo.

REM Copy binaries to publish folder
echo Publishing binaries to publish folder...
if not exist "%BUILD_DIR%publish" mkdir "%BUILD_DIR%publish"
copy /y "%BUILD_DIR%UI\bin\Release\net8.0-windows\*.*" "%BUILD_DIR%publish\"
copy /y "%BUILD_DIR%Core\bin\Release\net8.0\*.*" "%BUILD_DIR%publish\"

echo.
echo ========================================
echo Build completed successfully!
echo Executable: %BUILD_DIR%publish\EmojiFolderIcon.UI.exe
echo ========================================
echo.

pause
