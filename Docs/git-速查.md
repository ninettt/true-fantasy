# Git 速查 · True Fantasy 专用

## 一句话模型

```
你改的文件  →  暂存区  →  本地仓库  →  GitHub
 (工作区)     (git add)   (git commit)   (git push)
```

`Library/`、`Temp/`、`*.sln`、`*.csproj` 都不在这个链条里，它们被 `.gitignore` 挡住了。

## 不想敲命令：用 VS Code 的图形界面

1. VS Code → `文件 → 打开文件夹` → 选 `C:\GameDev\True Fantasy`（**打开文件夹，不是打开文件**）
2. 左边活动栏第三个图标（分叉的那个）就是「源代码管理」
3. 顶部输入框写提交信息 → 点 `✓ 提交`
4. 底部状态栏会出现 `同步更改 / Sync Changes`，点它就是 pull + push
5. 左下角分支名点一下 → 切分支、建分支、合并

小提示：

- 安装完 git 之后要**重启 VS Code**，否则它读不到新的 PATH，图标会显示「未找到源代码管理提供程序」
- 想让界面变中文：扩展里搜 `Chinese (Simplified) Language Pack` 装上，重启
- 写 C# 装 `C# Dev Kit`（本机已装 .NET SDK 10，能直接用）

## 每天都用的六条

```powershell
git pull                          # 开工前：把别人的改动拉下来
git status                        # 随时：我现在是什么状态
git add Assets/Scripts/Foo.cs     # 挑文件；git add -A 是全都要
git commit -m "feat(battle): 受击加震屏"
git push                          # 收工：推上去
git log --oneline -10             # 看看最近发生了什么
```

## 提交信息怎么写

`类型(范围): 一句话`

| 类型 | 什么时候用 |
| --- | --- |
| `feat` | 新功能 |
| `fix` | 修 bug |
| `art` | 美术资源 |
| `balance` | 数值调整 |
| `chore` | 工程配置、依赖、目录整理 |
| `docs` | 文档 |

例子：`fix(player): 跳跃落地时穿地`、`art(tiles): 补草地变体`、`chore: 升级 Cinemachine 到 3.1.7`

## 撤销三兄弟（按危险程度排）

| 目的 | 命令 | 说明 |
| --- | --- | --- |
| 丢掉某个文件没暂存的改动 | `git restore Assets/Foo.cs` | 安全，改了就没了 |
| 取消暂存（改动还在） | `git restore --staged Assets/Foo.cs` | 安全 |
| 撤销最后一次提交，改动留着 | `git reset --soft HEAD~1` | 安全，改完再提交 |
| 撤销最后一次提交，改动也丢 | `git reset --hard HEAD~1` | **危险**，先在 Unity 外备份 |
| 已经推送了想回滚 | `git revert <hash>` | 生成一个反向提交，最安全 |

## 分支（大功能才需要）

```powershell
git switch -c feat/battle-system   # 开分支
# ...做几天...
git switch master
git pull
git merge feat/battle-system       # 合回来
git branch -d feat/battle-system   # 删掉
```

小改动（改个数值、补张图）直接提交到 `master`，不用开分支。

## 看历史

```powershell
git log --oneline --graph --all    # 整个提交图
git show <hash>                    # 某次提交改了什么
git diff                           # 还没 add 的改动
git diff --staged                  # 已经 add 的改动
git blame Assets/Scripts/Player.cs # 某一行是谁改的
```

## Unity 三条铁律

1. **一次只让一个人改同一个场景**（`.unity` 冲突最难修）
2. **提交前在 Unity 里 Save Project，并退出播放模式**
3. **`.meta` 跟着资源一起提交**，`Library/` 永远不进仓库

## LFS

```powershell
git lfs ls-files    # 哪些文件走了 LFS
git lfs status      # 待提交的 LFS 对象
git lfs pull        # 拉了仓库但图是几 KB 的指针时用这个补下来
```

## 出事了对照表

| 情况 | 怎么办 |
| --- | --- |
| 误删了文件，还没提交 | `git restore 路径` |
| 提交错了想重来 | `git reset --soft HEAD~1` 改完再提交 |
| 已经推送到 GitHub 了 | `git revert <hash>` 然后 push |
| 场景合并冲突 | 关掉 Unity，`git status` 看冲突文件，选一个完整的版本（`git checkout --theirs 文件`），再开会话补对方改动 |
| 拉取失败说本地有未提交改动 | 先 `git stash`，`git pull`，再 `git stash pop` |
| 大文件误提交进去了 | 还没 push：`git reset --soft HEAD~1`，把文件加进 `.gitattributes` 后重来；已经 push：`git lfs migrate import --include="路径"` |
| 手滑 reset --hard 丢了东西 | `git reflog` 找回来，`git reset --hard <reflog里的hash>` |

## 每天五分钟的节奏

```
早上：git pull
做完一个能跑的小功能：git add -A && git commit -m "..."
晚上：git push
```

**小步提交。** 一次提交只做一件事，出问题好回退，也好看。
