@echo off
setlocal enabledelayedexpansion
set "SRC=%~dp0"
set "GODOT=D:\Desktop\project\sts2mod\symod\godot\Godot_v4.5.1-stable_mono_win64_console.exe"
set "DLLDIR=D:\Desktop\project\sts2mod\dll"
set "OUT=D:\Desktop\mods\CombineBosslnmod"
set "NEWIMG=D:\Desktop\11211322"

echo Copying new map icons...
copy /Y "%NEWIMG%\cmolic1112icci.png" "%SRC%CombineBosslnmod\images\cmolic1112icci.png" >nul
if errorlevel 1 exit /b 1
copy /Y "%NEWIMG%\cmol1ol111.png" "%SRC%CombineBosslnmod\images\cmol1ol111.png" >nul
if errorlevel 1 exit /b 1

echo Importing Godot resources...
"%GODOT%" --headless --path "%SRC%" --import
if errorlevel 1 exit /b 1

echo Building DLL...
dotnet build "%SRC%CombineBosslnmod.csproj" -c Debug
if errorlevel 1 exit /b 1

echo Exporting PCK...
"%GODOT%" --headless --path "%SRC%" --export-pack "Windows Desktop" "%SRC%CombineBosslnmod.pck"
if errorlevel 1 exit /b 1

echo Copying to Desktop mods...
if not exist "%OUT%" mkdir "%OUT%"
copy /Y "%DLLDIR%\mods\CombineBosslnmod\CombineBosslnmod.dll" "%OUT%\" >nul
if errorlevel 1 exit /b 1
copy /Y "%DLLDIR%\mods\CombineBosslnmod\CombineBosslnmod.json" "%OUT%\" >nul
if errorlevel 1 exit /b 1
copy /Y "%SRC%CombineBosslnmod.pck" "%OUT%\" >nul
if errorlevel 1 exit /b 1

echo Done. Files are in "%OUT%"
endlocal
