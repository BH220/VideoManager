# VideoManager 배포 스크립트 (Velopack + GitHub Releases)
#
#   .\release.ps1 -Version 1.0.1                 # 패키지만 만들고 확인
#   .\release.ps1 -Version 1.0.1 -Upload         # GitHub Releases 에 초안으로 올림
#   .\release.ps1 -Version 1.0.1 -Upload -Publish  # 초안이 아니라 바로 공개
#
# GitHub 토큰은 GITHUB_TOKEN 환경 변수에서 읽는다 (repo 쓰기 권한 필요).

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version,

    # win-x64 가 기본이다. 캡처카드 DirectShow 필터의 비트수와 반드시 맞아야 한다.
    [ValidateSet('win-x64', 'win-x86')]
    [string]$Runtime = 'win-x64',

    [switch]$Upload,
    [switch]$Publish,

    # 코드 서명을 건너뛴다. 인증서가 없는 PC 에서 시험 패키징할 때 쓴다.
    [switch]$NoSign
)

$ErrorActionPreference = 'Stop'
$repoRoot = $PSScriptRoot
$publishDir = Join-Path $repoRoot "artifacts\publish-$Runtime"
$releaseDir = Join-Path $repoRoot 'artifacts\Releases'
$repoUrl = 'https://github.com/BH220/VideoManager'
$packId = 'VideoManager'

Write-Host "=== VideoManager $Version ($Runtime) ===" -ForegroundColor Cyan

# --- 1. 게시 -------------------------------------------------------------
# Velopack 은 파일 목록 기반이라 단일 파일(PublishSingleFile) 게시와 맞지 않는다.
# 자체 포함(self-contained)으로 만들어 대상 PC 에 .NET 런타임 설치를 요구하지 않는다.
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

Write-Host "`n[1/3] 게시 중..." -ForegroundColor Yellow
dotnet publish "$repoRoot\VideoManager\VideoManager.csproj" `
    --configuration Release `
    --runtime $Runtime `
    --self-contained true `
    --output $publishDir `
    -p:PublishSingleFile=false `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -p:Version=$Version `
    -p:AppVersion="$Version.0" `
    --nologo
if ($LASTEXITCODE -ne 0) { throw "게시 실패" }

$mainExe = Join-Path $publishDir 'VideoManager.exe'
if (-not (Test-Path $mainExe)) { throw "실행 파일을 찾을 수 없습니다: $mainExe" }
Write-Host ("  게시 완료: {0:N0}개 파일" -f (Get-ChildItem $publishDir -Recurse -File).Count)

# --- 2. 패키징 -----------------------------------------------------------
Write-Host "`n[2/3] Velopack 패키징..." -ForegroundColor Yellow
$packArgs = @(
    'pack',
    '--packId', $packId,
    '--packVersion', $Version,
    '--packDir', $publishDir,
    '--mainExe', 'VideoManager.exe',
    '--packTitle', 'VideoManager',
    '--packAuthors', 'BH Soft',
    '--outputDir', $releaseDir
)

# vpk 가 게시된 파일과 Setup.exe 를 함께 서명한다.
# csproj 의 PostPublish 서명 대상(VideoManager*.dll/exe)보다 범위가 넓다.
if (-not $NoSign) {
    $packArgs += @('--signParams', '/a /v /s MY /n "DEEPNOID Inc." /fd sha256 /tr http://timestamp.digicert.com /td sha256')
}
else {
    Write-Host "  (-NoSign) 코드 서명을 건너뜁니다." -ForegroundColor DarkYellow
}

vpk @packArgs
if ($LASTEXITCODE -ne 0) {
    # vpk 는 같은(또는 더 낮은) 버전이 Releases 에 이미 있으면 거부한다.
    # 델타 업데이트를 만들기 위해 이전 릴리스 파일은 남겨 두는 것이 정상이므로,
    # 다시 만들려면 버전을 올리거나 해당 파일만 지운다.
    $existing = Get-ChildItem $releaseDir -Filter "$packId-$Version-*.nupkg" -ErrorAction SilentlyContinue
    if ($existing) {
        Write-Host "`n  $Version 이 이미 $releaseDir 에 있습니다:" -ForegroundColor Yellow
        $existing | ForEach-Object { "    $($_.Name)" }
        Write-Host "  버전을 올리거나, 다시 만들려면 위 파일을 지우고 실행하세요." -ForegroundColor Yellow
    }
    throw "패키징 실패"
}

Write-Host "`n  산출물:" -ForegroundColor Green
Get-ChildItem $releaseDir -File | Sort-Object Name |
    ForEach-Object { "    {0,-46} {1,10:N0} KB" -f $_.Name, ($_.Length / 1KB) }

# --- 3. 업로드 -----------------------------------------------------------
if (-not $Upload) {
    Write-Host "`n업로드하려면 -Upload 를 붙이세요." -ForegroundColor DarkGray
    return
}

if (-not $env:GITHUB_TOKEN) { throw "GITHUB_TOKEN 환경 변수가 없습니다 (repo 쓰기 권한 필요)." }

Write-Host "`n[3/3] GitHub Releases 업로드..." -ForegroundColor Yellow
$uploadArgs = @(
    'upload', 'github',
    '--outputDir', $releaseDir,
    '--repoUrl', $repoUrl,
    '--token', $env:GITHUB_TOKEN,
    '--tag', "v$Version",
    '--releaseName', "VideoManager v$Version",
    '--merge'
)
if ($Publish) { $uploadArgs += @('--publish', 'true') }

vpk @uploadArgs
if ($LASTEXITCODE -ne 0) { throw "업로드 실패" }

Write-Host "`n완료. $repoUrl/releases" -ForegroundColor Green
