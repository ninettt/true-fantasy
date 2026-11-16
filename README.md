# True Fantasy

2D 像素风 RPG 原型。Unity 工程，双人协作开发。

## 环境

| 项目 | 版本 |
| --- | --- |
| Unity | **6000.6.7f1**（`b22767f04f04`） |
| 渲染管线 | URP 17.6.0 |
| 主要包 | 2D Animation 16.0.1 / Aseprite Importer 6.0.0 / Cinemachine 3.1.7 / Input System 1.20.1 / Localization 1.5.13 |
| Git | ≥ 2.40（含 Git LFS） |

> **版本必须一致。** 用别的 Unity 版本打开会触发资源升级，升级过的 scene / prefab 别人就打不开了。安装时在 Unity Hub 里添加 `6000.6.7f1`。

## 第一次打开

```powershell
git clone https://github.com/ninettt/true-fantasy.git "True Fantasy"
```

> 仓库是**私有**的。协作者要先被邀请（Settings → Collaborators），接受邀请后用自己的 GitHub 账号登录才能 clone；
> 命令行第一次推送会弹浏览器授权，或者用 Personal Access Token 当密码。

1. 用 Unity Hub「Add project from disk」选中 `True Fantasy` 目录
2. 首次导入会重新生成 `Library/`，等几分钟
3. 打开 `Assets/Scenes/` 下的主场景，直接 Play

`Library/`、`Temp/`、`obj/`、`Logs/`、`UserSettings/`、`*.csproj`、`*.sln` 都不进仓库，**别手动提交它们**。

## 目录

```
Assets/
  _Project/       项目自建内容与编辑器工具（构建器、导入器、初始化脚本）
  Scenes/         场景
  Scripts/        运行时 C# 脚本
  Prefabs/        预制体
  Settings/       URP 渲染管线与质量设置
  AI/             生成式 AI 产出的美术素材
  Pixelfx/        像素特效贴图与动画片段
  Fonts/          字体（含思源黑体可变字重）
  Undead Survivor/ 参考教程工程（音效、字体、图集）
  TextMesh Pro/   TMP 必需资源
  Welcome/        Unity 2D 欢迎页（可留可删）

tools/            辅助脚本（git 初始化等）
GDD.md            游戏设计文档
GDD.v*.md         按日期存档的历史版本
```

游戏设计文档在根目录 `GDD.md`。

## 协作规则

> 命令记不住就看 [`docs/git-速查.md`](docs/git-速查.md)，日常六条 + 撤销 + 出事对照都在里面。

### 分支

- `master` 永远可玩：能打开、能 Play、不报编译错
- 每个人开自己的分支：`feat/xxx`、`fix/xxx`
- 改完往 `master` 提 PR（两个人就直接看 diff 后合并）

### 动手前

```powershell
git pull            # 每次都先拉
```

### 提交前 Checklist

1. Unity 里 **File → Save Project**，关掉播放模式
2. `git status` 扫一眼：有没有 `Library`、`*.csproj`、`*.sln` 混进来
3. 新增文件必须有对应的 `.meta`（Unity 自动生成，一起提交，**别忽略**）
4. 提交信息写清改了什么：`feat(battle): 加受击闪白`

### 冲突

- `.unity` / `.prefab` / `.asset` 冲突时**别硬合并**：`git checkout --theirs` 或 `--ours` 选一个完整的，再手工补对方那部分
- 已经配好 `UnityYAMLMerge`（`tools/setup-git.ps1` 里设的），能自动合掉大部分非重叠改动
- 场景文件最容易打架：**同时只让一个人改同一个场景**，改完立刻提交

### 大文件

`.gitattributes` 已经把常见美术/音频/模型格式挂到 **Git LFS**：png、psd、aseprite、wav、ogg、fbx、ttf、mp4…

- 克隆前先装 Git LFS，否则拿到的是指针文件（几 KB 的文本，不是图）
- 免费额度 1 GB 存储 + 1 GB/月流量；用完可以买 $5/月 的 data pack，或者把历史素材外置
- **不要**把整个 `Library/` 或视频原片塞进仓库

## 我写的工具

- `tools/setup-git.ps1` — 装完 git 后跑一次，把 LFS、行尾、合并驱动、远程仓库配好：

  ```powershell
  powershell -ExecutionPolicy Bypass -File .\tools\setup-git.ps1 -GitHubUser ninettt
  ```

  （本机没有 `pwsh`，要用 `powershell`；脚本可以重复跑，不会重复添加）

- `Assets/_Project/` 里的 Editor 脚本：`ProjectSetup`（一键初始化项目设置）、`QualitySetup`（画质档位）、`PixelfxImporter`（批量导入像素特效）、`UpgradeBuilder` / `CharacterSelectBuilder` / `TrueFantasyMenuBuilder`（场景与 UI 构建）

## 许可

私有项目，保留所有权利。以后要开源再换许可证。
