@echo off
echo GugaLauncher - read-only check
echo Checks the saved folders and the XXMI settings required by GugaEFMI.
echo It does NOT start XXMI, the official launcher, or the game, and changes no settings.
echo Close the game and fully exit XXMI before running this check.
echo Results are shown in the language chosen in Setup.cmd. Run Setup.cmd again to change it.
echo.
"%~dp0app\GugaLauncher.exe" check
echo.
pause
