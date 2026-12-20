@echo off
cd /d "%~dp0"
echo Camp Registration 1.2 - ASP.NET Core MVC / .NET 8
echo Open http://localhost:5188 after the app starts.
echo Keep this window open while using the app. Press Ctrl+C to stop.
if exist "runtime\CampRegistration.exe" (
    "runtime\CampRegistration.exe" --contentRoot "%CD%" --urls http://localhost:5188
) else (
    dotnet run --project CampRegistration.csproj --no-launch-profile --urls http://localhost:5188
)
pause
