@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /out:MemoryManager.exe /optimize+ /platform:x64 /r:System.Management.dll src\Program.cs src\MainForm.cs src\ThemeControls.cs src\ProcessMonitor.cs src\AudioMonitor.cs src\NativeMethods.cs src\RamHardwareInfo.cs src\ConfigStore.cs
if errorlevel 1 (
    echo Build FAILED.
    exit /b 1
)
echo Build SUCCEEDED: MemoryManager.exe
