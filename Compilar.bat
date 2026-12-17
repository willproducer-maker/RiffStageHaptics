@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /main:RiffStageHaptics /out:RiffStageHaptics.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll RiffStageHaptics.cs RiffInput.cs ScoreReader.cs ScoreTracker.cs PruebaDualSenseUSB.cs HapticEnvelope.cs
pause
