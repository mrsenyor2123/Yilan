# Yılan.exe'yi derler: masaüstünde "Yılan" klasörü varsa oraya (yılan başı simgesiyle), yoksa doğrudan masaüstüne koyar.
# Başı ya da deriyi değiştirirsen önce: Pisir.cs'i derle, "Pisir hepsi bas.png" ve "Pisir deri deri.png" çalıştır.
$k = Join-Path $PSScriptRoot 'kaynak'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$masa = [Environment]::GetFolderPath('Desktop'); $hedef = Join-Path $masa "Y$([char]0x131)lan"; $klasor = Test-Path $hedef; if (-not $klasor) { $hedef = $masa }
& $csc /nologo /target:winexe /optimize /unsafe /platform:x64 /codepage:65001 "/out:$k\cikti.exe" "/win32icon:$k\yilan.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/resource:$k\deri.png,deri.png" "/resource:$k\bas.png,bas.png" "/resource:$k\kapak.jpg,kapak.jpg" "$k\Ortak.cs" "$k\Hareket.cs" "$k\Cizim.cs" "$k\Yilan.cs"
if ($LASTEXITCODE) { exit 1 }
$exe = Join-Path $hedef "Y$([char]0x131)lan.exe"
# Açık program silinemez ama taşınabilir; eskisi kapanana dek geçici klasörden çalışır.
if (Test-Path $exe) { Move-Item -Force $exe (Join-Path $env:TEMP "Yilan-eski-$(Get-Date -Format yyyyMMddHHmmss).exe") -ErrorAction Stop }
Move-Item -Force "$k\cikti.exe" $exe
if (-not $klasor) { Get-Item $exe | Select-Object Name, Length, LastWriteTime; exit }
$ico = Join-Path $hedef 'yilan.ico'; $ini = Join-Path $hedef 'desktop.ini'
foreach ($f in $ico, $ini) { if (Test-Path $f) { (Get-Item -Force $f).Attributes = 'Normal' } }
Copy-Item -Force "$k\yilan.ico" $ico
"[.ShellClassInfo]`r`nIconResource=yilan.ico,0`r`nInfoTip=Masaüstünde gezen yılan`r`n" | Set-Content -Encoding Unicode $ini
(Get-Item $ico).Attributes = 'Hidden'; (Get-Item $ini).Attributes = 'Hidden, System'
$d = Get-Item $hedef; $d.Attributes = $d.Attributes -bor [IO.FileAttributes]::ReadOnly
Add-Type -Namespace K -Name S -MemberDefinition '[DllImport("shell32", CharSet=CharSet.Unicode)] public static extern void SHChangeNotify(int e, uint f, string a, string b);'
[K.S]::SHChangeNotify(0x1000, 5, $hedef, $null); [K.S]::SHChangeNotify(0x8000000, 0, $null, $null)
Get-ChildItem -Force $hedef | Select-Object Name, Length, Attributes
