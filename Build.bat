@echo off
echo Building ZENON Duplicator AddIn...

REM Set MSBuild path (adjust if needed)
set MSBUILD_PATH="C:\Program Files (x86)\Microsoft Visual Studio\2019\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
if not exist %MSBUILD_PATH% (
    set MSBUILD_PATH="C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe"
)
if not exist %MSBUILD_PATH% (
    set MSBUILD_PATH="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
)

REM Build the solution
echo Building solution...
%MSBUILD_PATH% ZenonDuplicator.sln /p:Configuration=Release /p:Platform="Any CPU" /v:minimal

if %ERRORLEVEL% EQU 0 (
    echo.
    echo Build completed successfully!
    echo Output location: ZenonDuplicator\bin\Release\
    echo.
    echo To install the AddIn:
    echo 1. Copy ZenonDuplicator.dll to your ZENON AddIn directory
    echo 2. Register the AddIn in ZENON Editor
    echo 3. Restart ZENON Editor
    echo.
) else (
    echo.
    echo Build failed with error code %ERRORLEVEL%
    echo Please check the output above for details.
    echo.
)

pause