# Installs, opens and removes Deskchin for real on a throwaway Windows. Never run this on your own PC: it presses keys and changes the desktop.
param([string]$Setup, [string]$Expect)
if (-not $env:GITHUB_ACTIONS) { throw 'Only for GitHub runners' }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $out = New-Item -ItemType Directory -Force seen; $bad = 0
function Check($what, $ok) { if ($ok) { "ok    $what" } else { "FAIL  $what"; $script:bad++ } }
function Shot($name) { $s = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object Drawing.Bitmap $s.Width, $s.Height; [Drawing.Graphics]::FromImage($b).CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$out\$name.png") }
function Wait-For($test, $seconds) { for ($i = 0; $i -lt $seconds * 2; $i++) { if (& $test) { return $true }; Start-Sleep -Milliseconds 500 }; $false }
$app = "$env:LOCALAPPDATA\Programs\Deskchin"; $exe = "$app\Deskchin.exe"; $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Deskchin'; $data = "$env:LOCALAPPDATA\Deskchin"
$start = [Environment]::GetFolderPath('Programs') + '\Deskchin.lnk'; $desk = [Environment]::GetFolderPath('Desktop'); $temps = { @(Get-ChildItem $env:TEMP -Filter 'deskchin-*.tmp' -ErrorAction SilentlyContinue).Count }
(Get-CimInstance Win32_OperatingSystem).Caption + ', ' + $env:PROCESSOR_ARCHITECTURE + ', ' + (Split-Path $Setup -Leaf); Get-ChildItem $desk -Force | Out-Null

# ---- the ARM64 runner still shows Windows' first-run pages on top of everything, so there the window part is left out
if (Get-Process -Name WWAHost, CloudExperienceHostBroker, UserOOBEBroker -ErrorAction SilentlyContinue) {
    Shot '0-first-run'; $p = Start-Process $Setup -ArgumentList '--silent', '--lang=fa' -Wait -PassThru; Check "silent install (code $($p.ExitCode))" ($p.ExitCode -eq 0)
    $b = [IO.File]::ReadAllBytes($exe); $m = [BitConverter]::ToUInt16($b, [BitConverter]::ToInt32($b, 60) + 4); Check "this PC got the $Expect build" ($m -eq @{ x64 = 0x8664; arm64 = 0xAA64; x86 = 0x14c }[$Expect]); Check 'Start has it' (Test-Path $start); Check 'the desktop has it' (Test-Path "$desk\Deskchin.lnk")
    $a = Start-Process $exe -PassThru; Check 'Deskchin opens its window' (Wait-For { $a.Refresh(); $a.MainWindowHandle -ne 0 } 60); Start-Sleep 5; $a.Refresh(); Check 'it keeps running' (-not $a.HasExited -and -not (Test-Path "$data\crash.txt"))
    $p = Start-Process "$app\Uninstall.exe" -ArgumentList '--silent' -Wait -PassThru; Check "silent removal (code $($p.ExitCode))" ($p.ExitCode -eq 0 -and -not (Test-Path $app) -and -not (Test-Path $key)); if ($bad) { exit 1 } else { 'all good'; exit 0 }
}

# ---- with the window, the way a person does it
$w = Start-Process $Setup -ArgumentList '--lang=fa' -PassThru; Start-Sleep 6; Shot '1-start'; [Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep -Milliseconds 1500; Shot '2-working'
Check 'the window installs it' (Wait-For { Test-Path $key } 90); Start-Sleep 3; Shot '3-done'
$b = [IO.File]::ReadAllBytes($exe); $pe = [BitConverter]::ToInt32($b, 60); $kind = @{ 0x8664 = 'x64'; 0xAA64 = 'arm64'; 0x14c = 'x86' }[[int][BitConverter]::ToUInt16($b, $pe + 4)]; Check "this PC got the $Expect build (got $kind)" ($kind -eq $Expect)
Check 'Start has it' (Test-Path $start); Check 'the desktop has it' (Test-Path "$desk\Deskchin.lnk"); Check 'Windows settings lists it' ((Get-ItemProperty $key).DisplayVersion -eq '0.1.0'); Check 'it speaks Persian' ((Get-Content "$data\settings.json" -Raw) -match 'fa')
[Windows.Forms.SendKeys]::SendWait('{ENTER}'); Check 'Open starts Deskchin' (Wait-For { Get-Process Deskchin -ErrorAction SilentlyContinue | Where-Object MainWindowHandle -ne 0 } 60); Start-Sleep 8; Shot '4-deskchin'; Check 'it did not crash' (-not (Test-Path "$data\crash.txt")); Check 'the setup window closed' (Wait-For { $w.HasExited } 10)

# ---- installing over a running one closes it politely
$p = Start-Process $Setup -ArgumentList '--silent', '--no-desktop-icon' -Wait -PassThru; Check "installing again works while it is open (code $($p.ExitCode))" ($p.ExitCode -eq 0); Check 'it was closed first' (-not (Get-Process Deskchin -ErrorAction SilentlyContinue)); Check 'nothing half-finished is left' (-not (Test-Path "$app\.new"))

# ---- a shortcut whose icon Deskchin changed gets it back
$lnk = "$desk\Notepad test.lnk"; $ico = "$data\icons\test.ico"; New-Item -ItemType Directory -Force "$data\icons" | Out-Null; Copy-Item "$env:SystemRoot\System32\OneDrive.ico" $ico -ErrorAction SilentlyContinue; if (-not (Test-Path $ico)) { Set-Content $ico 'x' }
$shell = New-Object -ComObject WScript.Shell; $s = $shell.CreateShortcut($lnk); $s.TargetPath = "$env:SystemRoot\notepad.exe"; $s.IconLocation = "$ico,0"; $s.Save()
[IO.File]::WriteAllText("$data\changed-icons.json", (@{ $lnk = @{ Path = $lnk; Original = "$env:SystemRoot\System32\shell32.dll,3"; IconFile = $ico; Values = $null } } | ConvertTo-Json))

# ---- remove it with the window
Start-Process "$app\Uninstall.exe"; Start-Sleep 5; Shot '5-remove'; [Windows.Forms.SendKeys]::SendWait('{ENTER}'); Check 'the window removes it' (Wait-For { -not (Test-Path $key) } 60); Start-Sleep 3; Shot '6-removed'
Check 'the folder is gone' (-not (Test-Path $app)); Check 'Start is clean' (-not (Test-Path $start)); Check 'the desktop is clean' (-not (Test-Path "$desk\Deskchin.lnk")); Check 'settings stay unless asked' (Test-Path "$data\settings.json")
Check 'the changed icon is back' ($shell.CreateShortcut($lnk).IconLocation -match 'shell32.dll,\s*3'); [Windows.Forms.SendKeys]::SendWait('{ENTER}'); Check 'the uninstaller cleans up after itself' (Wait-For { (& $temps) -eq 0 } 60)

# ---- and without a window
$p = Start-Process $Setup -ArgumentList '--silent', '--lang=en', '"--dir=C:\Some folder\Deskchin"' -Wait -PassThru; Check "silent install in another folder (code $($p.ExitCode))" ($p.ExitCode -eq 0 -and (Test-Path 'C:\Some folder\Deskchin\Deskchin.exe'))
$p = Start-Process 'C:\Some folder\Deskchin\Uninstall.exe' -ArgumentList '--silent' -Wait -PassThru; Check "silent removal (code $($p.ExitCode))" ($p.ExitCode -eq 0 -and -not (Test-Path 'C:\Some folder\Deskchin'))
if ($bad) { "$bad checks failed"; exit 1 } else { 'all good' }
