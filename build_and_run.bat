@echo off
echo Building C# UIA Inspector PRO...
dotnet build UIAInspectorPro.csproj

if %ERRORLEVEL% EQU 0 (
    echo Build successful! Starting application...
    dotnet run --project UIAInspectorPro.csproj
) else (
    echo Build failed!
    pause
)