:: This script creates a symlink to the game binaries to account for different installation directories on different systems.
:: It also pulls the SeamlessClient submodule and links it to the Torch binaries and the shared NuGet packages folder.
:: Usage: run with no arguments to be prompted, or pass the Torch folder as the first argument (used by CI; no prompt or pause).

@echo off
setlocal
set "nopause="
if "%~1"=="" (
    set /p torchPath="Please enter the folder location of your Torch.Server.exe: "
) else (
    set "torchPath=%~1"
    set "nopause=1"
)
cd /d %~dp0
rmdir TorchBinaries > nul 2>&1
mklink /J TorchBinaries "%torchPath%"
if errorlevel 1 goto Error

git submodule update --init --recursive
if errorlevel 1 goto Error

rmdir SeamlessClient\GameBinaries > nul 2>&1
mklink /J SeamlessClient\GameBinaries "%~dp0TorchBinaries\DedicatedServer64"
if errorlevel 1 goto Error

if not exist packages mkdir packages
rmdir SeamlessClient\packages > nul 2>&1
mklink /J SeamlessClient\packages "%~dp0packages"
if errorlevel 1 goto Error

echo Done!

echo You can now open the plugin without issue.
set "exitCode=0"
goto EndFinal

:Error
echo An error occured during setup.
set "exitCode=1"
goto EndFinal

:EndFinal
if not defined nopause pause
exit /b %exitCode%
