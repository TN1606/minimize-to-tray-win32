$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}

if (-not (Test-Path $csc)) {
    Write-Error "Không tìm thấy trình biên dịch csc.exe của .NET Framework!"
    exit 1
}

Write-Host "Đang biên dịch MinimizeToTray.exe..." -ForegroundColor Cyan
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /r:System.Windows.Forms.dll,System.Drawing.dll,System.dll,System.Core.dll /win32icon:app.ico /out:MinimizeToTray.exe Program.cs

if ($LASTEXITCODE -eq 0) {
    Write-Host "[THÀNH CÔNG] Đã tạo file MinimizeToTray.exe!" -ForegroundColor Green
} else {
    Write-Host "[THẤT BẠI] Lỗi biên dịch: $LASTEXITCODE" -ForegroundColor Red
}
