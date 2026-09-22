@echo off
setlocal
set ROOT=%~dp0
set OUTPUT=%ROOT%bin\Release

if exist "%OUTPUT%" rmdir /s /q "%OUTPUT%"

dotnet restore "%ROOT%ScreenStream.slnx" || exit /b 1
dotnet publish "%ROOT%src\ScreenStream.App\ScreenStream.App.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o "%OUTPUT%" || exit /b 1

echo Build completed. Output: %OUTPUT%\ScreenStream.exe
endlocal
