<#
    True Fantasy · Git 初始化脚本
    -------------------------------------------------------------
    装好 git（winget install Git.Git）之后，在项目根目录跑一次：

        pwsh -File .\tools\setup-git.ps1 -GitHubUser 你的GitHub用户名

    想先不连远程，只做本地配置：

        pwsh -File .\tools\setup-git.ps1

    脚本做的事（全部可以重复跑，不会重复添加）：
      1. 检查 git / git-lfs
      2. 关掉行尾自动转换、打开长路径
      3. 配 UnityYAMLMerge 合并驱动
      4. git lfs install --local
      5. 按新的 .gitattributes 重新规范化已跟踪文件（大文件转成 LFS 指针）
      6. 配远程 origin
      7. 打印下一步该敲的命令
#>

[CmdletBinding()]
param(
    [string]$GitHubUser = "",
    [string]$RepoName = "true-fantasy",
    [string]$RemoteUrl = "",
    [string]$UnityYamlMerge = ""
)

$ErrorActionPreference = "Stop"

function Write-Step($text) {
    Write-Host ""
    Write-Host "== $text" -ForegroundColor Cyan
}

function Fail($text) {
    Write-Host "✗ $text" -ForegroundColor Red
    exit 1
}

# --- 0. 项目根目录 ------------------------------------------------------
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not (Test-Path (Join-Path $projectRoot "ProjectSettings\ProjectVersion.txt"))) {
    Fail "看起来不是在 True Fantasy 项目里（找不到 ProjectSettings\ProjectVersion.txt）"
}
Set-Location $projectRoot
Write-Host "项目目录：$projectRoot" -ForegroundColor DarkGray

# --- 1. 依赖 ------------------------------------------------------------
Write-Step "检查 git / git-lfs"

$gitCmd = Get-Command git -ErrorAction SilentlyContinue
if (-not $gitCmd) {
    Write-Host "这台机器还没装 git。" -ForegroundColor Yellow
    Write-Host "  装上再来：" -ForegroundColor Yellow
    Write-Host "    winget install Git.Git" -ForegroundColor White
    Write-Host "  或者去 https://git-scm.com/download/win 下安装包（自带 Git LFS）。" -ForegroundColor Yellow
    Write-Host "  装完关掉终端重开，确认 git --version 有输出。" -ForegroundColor Yellow
    exit 1
}
Write-Host "git: $((git --version))" -ForegroundColor DarkGray

$lfsOk = $true
try { git lfs version | Out-Null } catch { $lfsOk = $false }
if (-not $lfsOk) {
    Fail "git 有了但没有 git-lfs。装 Git for Windows 时勾上 Git LFS，或单独装：winget install GitHub.GitLFS"
}

# --- 2. 本地配置 --------------------------------------------------------
Write-Step "配置行尾与路径"

# git 往 stderr 写提示是常态，别让它把脚本打断；关键步骤自己查 $LASTEXITCODE
$ErrorActionPreference = "Continue"

git config --local core.autocrlf false
git config --local core.longpaths true
git config --local core.safecrlf false
# 中文文件名正常显示；提交信息统一 UTF-8（不然会像上次那样变成「娣诲姞」）
git config --local core.quotepath false
git config --local i18n.commitEncoding utf-8
git config --local i18n.logOutputEncoding utf-8
Write-Host "core.autocrlf=false, core.longpaths=true, 提交信息 UTF-8" -ForegroundColor DarkGray

# --- 3. UnityYAMLMerge --------------------------------------------------
Write-Step "配置 UnityYAMLMerge 合并驱动"

if (-not $UnityYamlMerge) {
    # 先从注册表找 Unity 安装位置，找不到再扫 Program Files
    $candidates = @()
    $regRoot = "HKLM:\SOFTWARE\Unity Technologies\Installer"
    if (Test-Path $regRoot) {
        Get-ChildItem $regRoot -ErrorAction SilentlyContinue | ForEach-Object {
            $loc = (Get-ItemProperty $_.PSPath -ErrorAction SilentlyContinue).Location
            if ($loc) { $candidates += (Join-Path $loc "Editor\Data\Tools\UnityYAMLMerge.exe") }
        }
    }
    $candidates += (Get-ChildItem "C:\Program Files\Unity*\Editor\Data\Tools\UnityYAMLMerge.exe" -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
    $UnityYamlMerge = ($candidates | Where-Object { Test-Path $_ } | Select-Object -First 1)
}

if ($UnityYamlMerge -and (Test-Path $UnityYamlMerge)) {
    # 驱动字符串里不能带引号（有些 git 版本会在带引号的值上报 "no action specified"），
    # 所以路径有空格时换成 8.3 短路径，比如 C:/PROGRA~1/UNITY6~1.7F1/Editor/Data/Tools/UNITYY~1.EXE
    $forward = $UnityYamlMerge.Replace('\', '/')
    if ($forward -match '\s') {
        $short = (& cmd /c "for %I in (`"$UnityYamlMerge`") do @echo %~sI") -join ''
        if ($short -and $short -notmatch '\s' -and (Test-Path $short)) {
            $forward = $short.Replace('\', '/')
        }
        else {
            Write-Host "警告：找不到不含空格的短路径，合并驱动可能配不上。" -ForegroundColor Yellow
        }
    }

    $driver = "$forward merge -p %O %A %B %L %P"
    git config --local merge.unityyamlmerge.name "Unity SmartMerge"
    git config --local merge.unityyamlmerge.driver $driver
    git config --local merge.unityyamlmerge.recursive binary

    $check = (git config --get merge.unityyamlmerge.driver) -join ''
    if ($check -eq $driver) {
        Write-Host "UnityYAMLMerge: $forward" -ForegroundColor DarkGray
    }
    else {
        Write-Host "合并驱动没写进去（拿到的是：$check）。场景冲突时手工处理。" -ForegroundColor Yellow
    }
}
else {
    Write-Host "没找到 UnityYAMLMerge.exe，跳过。场景冲突时要手工处理。" -ForegroundColor Yellow
    Write-Host "  用 -UnityYamlMerge 'C:\Program Files\Unity 6000.6.7f1\Editor\Data\Tools\UnityYAMLMerge.exe' 指定" -ForegroundColor Yellow
}

# --- 4. LFS -------------------------------------------------------------
Write-Step "初始化 Git LFS"

git lfs install --local 2>&1 | Out-Host
if ($LASTEXITCODE -ne 0) { Fail "git lfs install 失败" }

# 各版本 git-lfs 输出格式不一样，直接读 .gitattributes 里声明的类型
$lfsTypes = (Select-String -Path .gitattributes -Pattern 'filter=lfs' -ErrorAction SilentlyContinue |
    ForEach-Object { ($_.Line -split '\s+')[0] }) -join '  '
Write-Host "LFS 类型：$lfsTypes" -ForegroundColor DarkGray

# --- 5. 重新规范化 ------------------------------------------------------
Write-Step "按新规则重新整理已跟踪文件"

# 先让索引和磁盘对齐（有人删过/移动过文件时，--renormalize 会在缺失路径上报错）
git add -A 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "git add -A 有问题，继续尝试。" -ForegroundColor Yellow }

git add --renormalize . 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "renormalize 有报错，看下面 git status 再决定。" -ForegroundColor Yellow }

$changed = git status --porcelain
if ($changed) {
    $staged = $changed | Where-Object { $_ -notmatch '^\?\?' }
    Write-Host ("已暂存改动：{0} 个；未跟踪：{1} 个" -f $staged.Count, ($changed.Count - $staged.Count)) -ForegroundColor DarkGray
}

# 安全检查：Library 绝对不该被跟踪
$bad = git ls-files | Select-String -Pattern '^Library/|^Temp/|^obj/|\.csproj$|\.sln$'
if ($bad) {
    Write-Host ""
    Write-Host "注意：这些文件不该进仓库，先 git rm --cached 掉：" -ForegroundColor Yellow
    $bad | Select-Object -First 10 | ForEach-Object { Write-Host "  $($_.Line)" -ForegroundColor Yellow }
}

# --- 6. 远程 ------------------------------------------------------------
Write-Step "配置远程仓库"

$hasOrigin = ((git remote 2>$null) -join ' ') -split '\s+' -contains 'origin'

if (-not $RemoteUrl -and $GitHubUser) {
    $RemoteUrl = "https://github.com/$GitHubUser/$RepoName.git"
}

if ($RemoteUrl) {
    if ($hasOrigin) {
        git remote set-url origin $RemoteUrl
        Write-Host "已更新 origin -> $RemoteUrl" -ForegroundColor DarkGray
    }
    else {
        git remote add origin $RemoteUrl
        Write-Host "已添加 origin -> $RemoteUrl" -ForegroundColor DarkGray
    }
}
else {
    Write-Host "没给 GitHubUser / RemoteUrl，先不配远程。" -ForegroundColor Yellow
}

# --- 7. 下一步 ----------------------------------------------------------
Write-Step "好了，接下来你自己敲这几条"

Write-Host @"
  1) 在 GitHub 上建一个空仓库（不要勾 README / .gitignore / license）
     名字建议：$RepoName   可见性：Private 也可以，免费账号照样能加协作者

  2) 确认身份（只设一次，全局的）：
     git config --global user.name  "你的名字"
     git config --global user.email "你的邮箱"

  3) 看看暂存了什么：
     git status

  4) 提交（上面已经 git add 过了）：
     git commit -m "chore: 初始化项目与 LFS 协作规范"

  5) 首次推送（第一次会弹浏览器登录 GitHub）：
     git push -u origin master

  6) 拉朋友进来：
     GitHub 仓库 -> Settings -> Collaborators -> Add people

  7) 朋友那边第一次：
     git lfs install
     git clone https://github.com/<你的用户名>/$RepoName.git
"@ -ForegroundColor White

Write-Host "提醒：推之前把 Unity 关掉，避免 Temp/ 文件被锁或者状态写一半。" -ForegroundColor DarkYellow
