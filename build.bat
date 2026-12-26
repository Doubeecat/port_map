@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\MSBuild.exe" set "FX=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
rem Use the Windows framework assemblies on machines without a developer pack.
set "_TargetFrameworkDirectories=%FX%;%FX%\WPF"
set "_FullFrameworkReferenceAssemblyPaths=%FX%"
if /i "%~1"=="test" (
    "%FX%\MSBuild.exe" PortMapper.csproj /nologo /verbosity:minimal /p:Configuration=Test
    if errorlevel 1 goto failed
    build\tests\PortMapper.exe
    if errorlevel 1 goto failed
    popd
    exit /b 0
)
"%FX%\MSBuild.exe" PortMapper.csproj /nologo /verbosity:minimal /p:Configuration=Release
if errorlevel 1 goto failed
echo Built "%CD%\dist\PortMapper.exe"
popd
exit /b 0
:failed
popd
exit /b 1
