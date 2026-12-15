[CmdletBinding()]
param(
    [string]$Tag = '',
    [string]$SdkDirectory = '',
    [switch]$SkipInstaller,
    [switch]$SkipInstallTest
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($env:OS -ne 'Windows_NT') { throw 'Windows x64 is required.' }
$root = $PSScriptRoot
$deps = Join-Path $root '.deps'
$bin = Join-Path $root 'bin'
$artifacts = Join-Path $root 'artifacts'
$version = (Get-Content -LiteralPath "$root\VERSION" -Raw).Trim()
if ($version -cnotmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must be X.Y.Z' }
if ($Tag -and $Tag -cne "v$version") { throw "Expected v$version, got $Tag" }
$sdkVersion = '1.0.3967.48'
$dlls = @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll')
foreach ($folder in @($deps,$artifacts)) {
    [void][IO.Directory]::CreateDirectory($folder)
}
$run = Join-Path $artifacts ([guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($run)

function Confirm-WebViewComponent([string]$Path) {
    $item = Get-Item -LiteralPath $Path
    $sig = Get-AuthenticodeSignature -LiteralPath $Path
    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation(,|$)') {
        throw "Expected Microsoft signature on $Path"
    }
    if ($item.VersionInfo.FileVersion -ne $sdkVersion) {
        throw "Expected WebView2 SDK $sdkVersion for $Path"
    }
}

if ($SdkDirectory) {
    $sdkPath = (Resolve-Path -LiteralPath $SdkDirectory).Path
    foreach ($name in $dlls) {
        $path = Join-Path $sdkPath $name
        Confirm-WebViewComponent $path
        if ($sdkPath -ne $deps) { Copy-Item -LiteralPath $path -Destination $deps -Force }
    }
}
$missing = @($dlls | Where-Object { -not (Test-Path -LiteralPath "$deps\$_" -PathType Leaf) })
if ($missing.Count -gt 0) {
    $url = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$sdkVersion/microsoft.web.webview2.$sdkVersion.nupkg"
    Write-Host "Restoring WebView2 $sdkVersion from nuget.org"
    Invoke-WebRequest -Uri $url -OutFile "$run\webview.zip" -UseBasicParsing
    Expand-Archive -LiteralPath "$run\webview.zip" -DestinationPath "$run\sdk"
    foreach ($name in $dlls) {
        if ($name -eq 'WebView2Loader.dll') {
            $path = "$run\sdk\runtimes\win-x64\native\$name"
        } else {
            $choices = @(Get-ChildItem -Path "$run\sdk\lib\net4*\$name" -File | Sort-Object FullName -Descending)
            if ($choices.Count -eq 0) { throw "Missing .NET Framework assembly $name" }
            $path = $choices[0].FullName
        }
        Confirm-WebViewComponent $path
        Copy-Item -LiteralPath $path -Destination $deps -Force
    }
}
foreach ($name in $dlls) { Confirm-WebViewComponent "$deps\$name" }

$locator = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
if (Test-Path -LiteralPath $locator) {
    $msbuild = & $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
} else { $msbuild = $null }
if (-not $msbuild) { $msbuild = (Get-Command MSBuild.exe -ErrorAction Stop).Source }
& $msbuild "$root\src\Turan.csproj" /t:Rebuild /nologo /v:minimal /p:Configuration=Release /p:UseSharedCompilation=false
if ($LASTEXITCODE -ne 0) { throw 'MSBuild failed.' }
if ([Reflection.AssemblyName]::GetAssemblyName("$bin\Turan.exe").Version.ToString(3) -cne $version) {
    throw 'AssemblyVersion and VERSION differ.'
}

$stage = Join-Path $run 'package'
[void][IO.Directory]::CreateDirectory($stage)
foreach ($file in @('Turan.exe') + $dlls) {
    Copy-Item -LiteralPath "$bin\$file" -Destination $stage
}
Copy-Item -LiteralPath "$root\src\KULLANIM.txt","$root\THIRD-PARTY-NOTICES.txt" -Destination $stage
$name = "TURAN_Coin_$($version)_Windows_x64.zip"
Compress-Archive -Path "$stage\*" -DestinationPath "$run\$name"
$testDir = Join-Path $run 'validation'
Expand-Archive -LiteralPath "$run\$name" -DestinationPath $testDir
foreach ($dll in $dlls) { Confirm-WebViewComponent "$testDir\$dll" }
$proc = Start-Process -FilePath "$testDir\Turan.exe" -ArgumentList '--test' -WorkingDirectory $testDir -WindowStyle Hidden -PassThru
if (-not $proc.WaitForExit(150000)) {
    $proc.Kill()
    throw 'Test timeout.'
}
$log = @(Get-Content -LiteralPath "$testDir\test.log" -Encoding UTF8)
$log | ForEach-Object { Write-Host $_ }
if ($proc.ExitCode -ne 0 -or $log[-1] -cne 'PASS') { throw "Self-test failed: $($proc.ExitCode)" }
$outputs = @($name)

if (-not $SkipInstaller) {
    $iscc = $null
    $candidates = @(
        (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6\ISCC.exe'),
        (Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    )
    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { $iscc = $candidate; break }
    }
    if (-not $iscc) {
        $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
        if ($cmd) { $iscc = $cmd.Source }
    }
    if (-not $iscc) {
        throw 'Inno Setup 6.4 or newer is required for the installer (https://jrsoftware.org/isdl.php). Install it or pass -SkipInstaller.'
    }
    $setupName = "TURAN_Coin_$($version)_Setup_x64.exe"
    & $iscc "/DAppVersion=$version" "/DSourceDir=$bin" "/O$run" /Qp "$root\installer\Turan.iss"
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup compile failed.' }
    $setup = Join-Path $run $setupName
    if (-not (Test-Path -LiteralPath $setup -PathType Leaf)) { throw "Installer was not produced: $setupName" }
    if ((Get-Item -LiteralPath $setup).VersionInfo.FileVersion -notmatch ('^' + [regex]::Escape($version))) {
        throw 'Installer version differs from VERSION.'
    }

    if ($SkipInstallTest) {
        Write-Warning 'Installer smoke test skipped.'
    } else {
        # Kurulum sinamasi: sessiz kur, kurulu kopyada --test calistir, sessiz kaldir.
        $appId = '{6F2B8C14-3A7D-4E59-9B61-5D0C7A21E8F3}_is1'
        $unKeys = @("HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$appId",
                    "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$appId",
                    "HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\$appId")
        if (@($unKeys | Where-Object { Test-Path -LiteralPath $_ }).Count -gt 0) {
            Write-Warning 'TURAN is already installed on this PC. Installer smoke test skipped to keep that installation intact.'
        } else {
            $installDir = Join-Path $run 'installed'
            $setupLog = Join-Path $run 'setup.log'
            $setupArgs = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CURRENTUSER /NOICONS /DIR=`"$installDir`" /LOG=`"$setupLog`""
            $sp = Start-Process -FilePath $setup -ArgumentList $setupArgs -PassThru -Wait
            if ($sp.ExitCode -ne 0) { throw "Installer exited with $($sp.ExitCode). See $setupLog" }
            $marker = Join-Path $installDir "unmanaged-ci-file.txt"
            [IO.File]::WriteAllText($marker, "must survive uninstall")
            try {
                foreach ($file in @('Turan.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','KULLANIM.txt','THIRD-PARTY-NOTICES.txt','unins000.exe')) {
                    if (-not (Test-Path -LiteralPath "$installDir\$file" -PathType Leaf)) { throw "Installed file missing: $file" }
                }
                $ip = Start-Process -FilePath "$installDir\Turan.exe" -ArgumentList '--test' -WorkingDirectory $installDir -WindowStyle Hidden -PassThru
                if (-not $ip.WaitForExit(150000)) { $ip.Kill(); throw 'Installed app test timeout.' }
                $ilog = @(Get-Content -LiteralPath "$installDir\test.log" -Encoding UTF8)
                if ($ip.ExitCode -ne 0 -or $ilog[-1] -cne 'PASS') { throw "Installed app self-test failed: $($ip.ExitCode)" }
                Write-Host 'Installed app self-test: PASS'
            } finally {
                # Delete only the test artifact generated in this unique CI directory.
                $testLog = Join-Path $installDir 'test.log'
                if (Test-Path -LiteralPath $testLog -PathType Leaf) { Remove-Item -LiteralPath $testLog }
                if (Test-Path -LiteralPath "$installDir\unins000.exe") {
                    $up = Start-Process -FilePath "$installDir\unins000.exe" -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -PassThru -Wait
                    if ($up.ExitCode -ne 0) { throw "Uninstaller exited with $($up.ExitCode)." }
                    for ($i = 0; $i -lt 60 -and ((Test-Path -LiteralPath "$installDir\unins000.exe") -or (Test-Path -LiteralPath "$installDir\Turan.exe")); $i++) { Start-Sleep -Milliseconds 500 }
                }
            }
            $managed = @('Turan.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','KULLANIM.txt','THIRD-PARTY-NOTICES.txt','unins000.exe','unins000.dat')
            $left = @($managed | Where-Object { Test-Path -LiteralPath (Join-Path $installDir $_) })
            if ($left.Count -gt 0) { throw ("Uninstall left installed files: " + ($left -join ', ')) }
            if (@($unKeys | Where-Object { Test-Path -LiteralPath $_ }).Count -gt 0) { throw 'Uninstall registration still exists.' }
            if (-not (Test-Path -LiteralPath $marker -PathType Leaf) -or [IO.File]::ReadAllText($marker) -ne 'must survive uninstall') {
                throw 'Uninstall modified an unrelated file.'
            }
            Write-Host 'Install / uninstall smoke test: PASS'
        }
    }
    $outputs += $setupName
}

foreach ($file in $outputs) {
    $hash = (Get-FileHash -LiteralPath "$run\$file" -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $file" | Set-Content -LiteralPath "$run\$file.sha256" -Encoding ascii
    Copy-Item -LiteralPath "$run\$file","$run\$file.sha256" -Destination $artifacts -Force
    Write-Host "Verified release file: $artifacts\$file"
}
