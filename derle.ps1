# Oyunu derler. Kullanım: .\derle.ps1
$kok = 'D:\HavayoluSimulatoru'
$env:UPM_CACHE_ROOT = "$kok\.cache"; $log = "$kok\derleme.log"
$pr = Start-Process 'D:\6000.0.40f1\Editor\Unity.exe' -ArgumentList '-batchmode','-quit','-projectPath',"$kok\Oyun",'-executeMethod','Derle.Windows','-logFile',$log -PassThru
$null = $pr.WaitForExit(590000)
Select-String -Path $log -Pattern 'error CS|DERLEME ' | Select-Object -First 15 -ExpandProperty Line
