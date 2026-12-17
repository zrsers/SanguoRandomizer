@echo off
chcp 65001 >nul
rem 1) needs .NET 9 SDK and git
rem 2) fetches the exact SoulsFormatsNEXT version this tool was tested against
if not exist "..\SoulsFormatsNEXT" (
  git clone https://github.com/soulsmods/SoulsFormatsNEXT.git ..\SoulsFormatsNEXT || goto :err
  git -C ..\SoulsFormatsNEXT checkout dbdb6da || goto :err
)
rem 3) patch: let SoulsFormats load older oo2core DLLs (such as the one shipped with Elden Ring)
rem    "copy" keeps the old file date, which makes MSBuild think nothing changed, so write a new file instead.
set "OODLE_DIR=..\SoulsFormatsNEXT\SoulsFormats\Utilities\Compression\Oodle"
if not exist "%OODLE_DIR%\OodleCompressor.cs" (
  echo Cannot find %OODLE_DIR%\OodleCompressor.cs
  goto :err
)
type "patches\OodleCompressor.cs" > "%OODLE_DIR%\OodleCompressor.cs.new" || goto :err
move /Y "%OODLE_DIR%\OodleCompressor.cs.new" "%OODLE_DIR%\OodleCompressor.cs" >nul || goto :err
rem 4) full rebuild so the patch is really compiled in: delete old build output first
if exist "..\SoulsFormatsNEXT\SoulsFormats\obj" rmdir /s /q "..\SoulsFormatsNEXT\SoulsFormats\obj"
if exist "..\SoulsFormatsNEXT\SoulsFormats\bin" rmdir /s /q "..\SoulsFormatsNEXT\SoulsFormats\bin"
if exist "obj" rmdir /s /q "obj"
if exist "bin" rmdir /s /q "bin"
if exist "publish" rmdir /s /q "publish"
dotnet publish SanguoRandomizer.csproj -c Release -r win-x64 --self-contained false -o publish || goto :err
echo.
echo Done. Run: publish\SanguoRandomizer.exe
pause
exit /b 0
:err
echo Build failed.
pause
exit /b 1
