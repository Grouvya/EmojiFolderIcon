#!/usr/bin/env pwsh
<#
.SYNOPSIS
Build script for EmojiFolderIcon v2.0.0 (Grid-based Emoji Picker)

.DESCRIPTION
Compiles the Core and UI projects, then copies binaries to the publish folder.
Requires .NET 8.0 SDK to be installed.
#>

param(
    [switch]$Clean,
    [switch]$Publish
)

$ErrorActionPreference = "Stop"
$BuildDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Building EmojiFolderIcon v2.0.0 (Grid UI)" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

# Find .NET SDK
$dotnetPath = & { 
    try { 
        return (Get-Command dotnet -ErrorAction Stop).Source 
    } catch { 
        return $null 
    } 
}

if (-not $dotnetPath) {
    Write-Host "ERROR: .NET SDK not found!" -ForegroundColor Red
    Write-Host "Please install .NET 8.0 SDK from https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    exit 1
}

$dotnetVersion = & dotnet --version
Write-Host "Detected .NET: $dotnetVersion`n" -ForegroundColor Green

# Clean if requested
if ($Clean) {
    Write-Host "Cleaning build artifacts..." -ForegroundColor Yellow
    Remove-Item -Path "$BuildDir\Core\bin" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -Path "$BuildDir\Core\obj" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -Path "$BuildDir\UI\bin" -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -Path "$BuildDir\UI\obj" -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Clean completed.`n" -ForegroundColor Green
}

# Build Core
Write-Host "Building Core project..." -ForegroundColor Yellow
Push-Location "$BuildDir\Core"
try {
    & dotnet build -c Release
    if ($LASTEXITCODE -ne 0) {
        throw "Core project build failed"
    }
    Write-Host "Core build completed successfully!`n" -ForegroundColor Green
} finally {
    Pop-Location
}

# Build UI
Write-Host "Building UI project..." -ForegroundColor Yellow
Push-Location "$BuildDir\UI"
try {
    & dotnet build -c Release
    if ($LASTEXITCODE -ne 0) {
        throw "UI project build failed"
    }
    Write-Host "UI build completed successfully!`n" -ForegroundColor Green
} finally {
    Pop-Location
}

# Publish if requested
if ($Publish) {
    Write-Host "Publishing to 'publish' folder..." -ForegroundColor Yellow
    
    # Create publish directory
    if (-not (Test-Path "$BuildDir\publish")) {
        New-Item -ItemType Directory -Path "$BuildDir\publish" -Force | Out-Null
    }
    
    # Copy binaries
    Copy-Item "$BuildDir\UI\bin\Release\net8.0-windows\*" "$BuildDir\publish\" -Force -Recurse
    Copy-Item "$BuildDir\Core\bin\Release\net8.0\*" "$BuildDir\publish\" -Force -Recurse
    
    Write-Host "Publish completed!`n" -ForegroundColor Green
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Build completed successfully!" -ForegroundColor Green
Write-Host "Executable: $BuildDir\UI\bin\Release\net8.0-windows\EmojiFolderIcon.UI.exe" -ForegroundColor Green
if ($Publish) {
    Write-Host "Published to: $BuildDir\publish\EmojiFolderIcon.UI.exe" -ForegroundColor Green
}
Write-Host "========================================`n" -ForegroundColor Cyan
