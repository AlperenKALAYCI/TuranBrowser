<#
 Yeni surum yayinlama yardimcisi.
 1) VERSION dosyasini guncelle (ve README/CHANGELOG/Program.cs surum yazilari)
 2) Degisiklikleri commit et
 3) .\release.ps1          -> yerel olarak build + test (ZIP + kurulum exe) yapar, etiketi olusturup GitHub'a gonderir
    .\release.ps1 -DryRun  -> yalnizca yerel build/test, etiket ve push yok
 Etiket gonderilince GitHub Actions ayni dogrulamayi tekrarlar ve Release'i yayimlar.
#>
[CmdletBinding()]
param(
    [switch]$DryRun,
    [switch]$SkipLocalBuild,
    [string]$Remote = 'origin',
    [string]$Branch = 'main'
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Set-Location -LiteralPath $PSScriptRoot

$version = (Get-Content -LiteralPath 'VERSION' -Raw).Trim()
if ($version -cnotmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must be X.Y.Z' }
$tag = "v$version"

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'git is required.' }
if (git status --porcelain) { throw 'Working tree is not clean. Commit or stash your changes first.' }
$current = (git rev-parse --abbrev-ref HEAD).Trim()
if ($current -ne $Branch) { throw "Switch to '$Branch' first (currently '$current')." }
if (git tag --list $tag) { throw "Tag $tag already exists. Bump VERSION for a new release." }
if (git ls-remote --tags $Remote "refs/tags/$tag") { throw "Tag $tag already exists on $Remote." }
if ((Get-Content -LiteralPath 'CHANGELOG.md' -Raw) -notmatch [regex]::Escape("## $version")) {
    throw "CHANGELOG.md has no '## $version' section."
}

if (-not $SkipLocalBuild) { & "$PSScriptRoot\build.ps1" -Tag $tag }
if ($DryRun) { Write-Host "Dry run OK for $tag. Nothing was tagged or pushed."; return }

git push $Remote $Branch
if ($LASTEXITCODE -ne 0) { throw "Branch push failed." }
git tag -a $tag -m "TuranBrowser $tag"
if ($LASTEXITCODE -ne 0) { throw "Tag creation failed." }
git push $Remote $tag
if ($LASTEXITCODE -ne 0) { throw "Tag push failed." }
Write-Host "Pushed $tag. Follow the 'Windows build and release' run in the repository's Actions tab."
