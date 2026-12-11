# Kısa, sessiz test: pencere ekran dışında açılır. Kullanım: .\test.ps1
$kok = 'D:\HavayoluSimulatoru'
if (Test-Path "$kok\test") { Remove-Item -Recurse -Force "$kok\test" -Confirm:$false }
$p = Start-Process "$kok\Oyna\HavayoluSimulatoru.exe" -ArgumentList '-cekim',"$kok\test",'-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-logFile',"$kok\oyun.log" -PassThru
if (-not $p.WaitForExit(300000)) { Stop-Process -Id $p.Id; 'ZAMAN ASIMI' }
Select-String "$kok\oyun.log" -Pattern 'Exception|TEST |model yok|at Oyun|at Helikopter|at Ucak|at Sirket' | Select-Object -First 40 -ExpandProperty Line
