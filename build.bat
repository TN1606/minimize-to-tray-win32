@echo off
setlocal
echo ========================================================
echo       Bien dich MinimizeToTray...
echo ========================================================

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    set "CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

if not exist "%CSC%" (
    echo [ERROR] Khong tim thay csc.exe cua .NET Framework!
    goto :end
)

"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /r:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll /win32icon:app.ico /out:MinimizeToTray.exe Program.cs

if %ERRORLEVEL% EQU 0 (
    echo [SUCCESS] Da tao file MinimizeToTray.exe thanh cong!
) else (
    echo [FAILED] Bien dich that bai. Ma loi: %ERRORLEVEL%
)

:end
if "%1"=="" (
    timeout /t 3 >nul 2>&1
)
endlocal
