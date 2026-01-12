@echo off
setlocal enabledelayedexpansion

echo ========================================
echo   PostItNotes Build Script
echo ========================================
echo.

:: Clean previous builds
echo [1/4] Cleaning previous builds...
if exist "bin" rmdir /s /q "bin"
if exist "obj" rmdir /s /q "obj"
if exist "publish" rmdir /s /q "publish"
if exist "publish-standalone" rmdir /s /q "publish-standalone"
echo       Done.
echo.

:: Restore NuGet packages
echo [2/4] Restoring packages...
dotnet restore
if errorlevel 1 (
    echo       ERROR: Package restore failed!
    exit /b 1
)
echo       Done.
echo.

:: Build Release
echo [3/4] Building Release...
dotnet build -c Release
if errorlevel 1 (
    echo       ERROR: Build failed!
    exit /b 1
)
echo       Done.
echo.

:: Publish framework-dependent
echo [4/4] Publishing...
echo       - Framework-dependent version...
dotnet publish -c Release -o "publish" --no-build
if errorlevel 1 (
    echo       ERROR: Publish failed!
    exit /b 1
)

:: Publish self-contained
echo       - Self-contained version (win-x64)...
dotnet publish -c Release -r win-x64 --self-contained true -o "publish-standalone"
if errorlevel 1 (
    echo       ERROR: Self-contained publish failed!
    exit /b 1
)
echo       Done.
echo.

echo ========================================
echo   Build completed successfully!
echo ========================================
echo.
echo   Output locations:
echo   - Framework-dependent: publish\
echo   - Self-contained:      publish-standalone\
echo.

endlocal
pause
