# 兰斯2 存档修改器

`Rance2 Save Trainer` 是面向 xsystem35（System 3.5）版 1990 年原版《兰斯2》的离线存档修改器。

当前版本：`1.1.0`  
发布文件名：`Rance2Trainer-v1.1.0.zip`

## 下载

请从 [GitHub Releases](https://github.com/Hedrodenex/rance2-trainer/releases/latest) 下载 `Rance2Trainer-v1.1.0.zip` 及同名 `.sha256` 校验文件。

## 运行要求

- Windows 10/11
- .NET Framework 4.x（Windows 10/11 通常已自带）
- 一份通过合法途径取得、能够正常运行的 xsystem35 版《兰斯2》
- 不需要管理员权限，不需要联网，不需要安装

本工具只支持原版 System 3.5 存档，不支持后续重制版或其他平台的《兰斯2》。

## 快速开始

1. 保存游戏进度并完全退出游戏。
2. 解压发布包，运行 `R2Trainer.exe`。
3. 点击“浏览...”选择包含 `RANCE2.exe` 和 `.ALD` 文件的游戏目录。
4. 选择 `[a-z]sleep.asd` 存档槽。
5. 修改数值，然后点击“应用并保存”。
6. 看到保存成功提示后，重新启动游戏并读取该存档。

也可以从命令行预选游戏目录：

```powershell
.\R2Trainer.exe --game "<游戏目录>"
```

首次运行时不会猜测或写入任何本机路径，必须由用户选择游戏目录。

## 可修改内容

- 钱包 A / 钱包 B（`VAR94` / `VAR198`，分章节使用，STAGE6 才合并；支持两栏同步）
- 回复道具、糖果、元气药
- 五名角色的等级、经验、当前/上限 HP 与 SP
- 按原版规则升级：升级需求为 `(等级−9)×100` 经验，每级 HP/SP 上限 +5、六维各 +1；支持“升一级（扣经验）”“直升并清零经验”“补足下一级经验”
- 命中、回避、破坏、耐久、知识、好运
- 武器、武器破坏、武器 SP、防具、防御、道具编号
- 省时开关：自动战斗（`VAR195`）、关闭随机杂兵战（`VAR196`）、显示原版调试菜单（`VAR187`）
- 按索引或数值查找并修改任意 16 位存档变量

“一键操作”“省时开关”和升级助手只会先改变界面或待保存值，仍需点击“应用并保存”并在改动预览中确认后才会写盘。战斗属性和装备编号采用游戏内部数值，输入范围为 `0` 至 `65535`；不清楚含义时建议只修改当前 HP/SP、钱包和消耗品。

## 备份、写入与恢复

- 游戏运行中，程序会禁用写入，避免与游戏争用存档。
- 点击“应用并保存”后，程序会先显示改动预览（项目、原值、新值）；没有改动时不会写盘。
- 每次保存都会先写入临时文件并重新解析校验，确认格式有效后再替换原存档。
- 替换前会把当前存档复制为同目录的 `<存档名>.asd.bak`，同时在 `backups/<存档名>/` 下创建历史快照。
- 首次创建的快照标记为“原始”并永久保留；自动快照和手动快照各保留最近 20 份，旧快照及其备注会自动清理。
- “备份与恢复”页可以立即备份当前存档（可写备注）、给已有快照写备注、恢复任意快照。恢复前会先把当前状态另存为新的自动快照，游戏运行时禁止恢复。
- “撤销上次备份”会先验证 `.bak`，验证通过后才恢复。
- `.bak` 只保留最近一次修改前的版本；需要长期保留的存档请自行另存到其他目录。

修改存档可能破坏进度、触发数值异常或使当前周目无法继续。请先手动备份整个存档目录，并只对准备继续游玩的副本使用修改器。

## 隐私

程序完全离线运行，不联网、不收集遥测、不上传存档，也不会在注册表中保存设置。它只访问用户选择的游戏目录，并在其中创建或覆盖 `.tmp`、`.bak` 文件以及 `backups/` 下的历史快照与备注文件。详见 [PRIVACY.md](PRIVACY.md)。

发布包不包含游戏程序、游戏资源、补丁、截图或任何玩家存档。

## 校验发布包

下载后请将压缩包与同名 `.sha256` 文件放在同一目录，在 PowerShell 中核对：

```powershell
Get-FileHash .\Rance2Trainer-v1.1.0.zip -Algorithm SHA256
Get-Content .\Rance2Trainer-v1.1.0.zip.sha256
```

两者显示的 SHA-256 应完全一致。解压后可用包内的 `SHA256SUMS.txt` 核对各个发布文件。

当前构建没有使用 Authenticode 代码签名证书，Windows SmartScreen 可能显示“未知发布者”提示。请只从可信发布页下载并核对 SHA-256；正式长期发布时，建议先用自己的代码签名证书签名。

## 从源码构建

需要 Windows PowerShell 或 PowerShell 7，以及系统自带的 .NET Framework 4.x `csc.exe`。推荐使用 PowerShell 7：

```powershell
pwsh -NoProfile -File .\scripts\build.ps1
pwsh -NoProfile -File .\tests\Invoke-SmokeTests.ps1 -SkipBuild
pwsh -NoProfile -File .\scripts\package.ps1 -SkipBuild
pwsh -NoProfile -File .\scripts\verify-release.ps1
```

烟雾测试会在系统临时目录生成一份合成的 System 3.5 存档，验证读取、写入、备份、升级规则、改动差异、历史快照清理和界面加载，不读取真实玩家存档。发布审计会检查发布包文件清单、版本元数据、权限清单、校验和以及本机隐私字符串。

### 目录结构

```text
README.md / PRIVACY.md / DISCLAIMER.md / LICENSE / CHANGELOG.md
VERSION
src/            程序源码、程序集信息和权限/DPI 清单
scripts/        构建、打包、发布审计脚本
tests/          合成存档与界面烟雾测试
dist/           本地生成的发布 ZIP 与外侧 SHA-256 文件（不提交到 Git）
```

## 许可与声明

本项目的程序源码和文档采用 [MIT License](LICENSE)。该许可只覆盖本修改器代码与文档，不授予《兰斯2》游戏本体、素材或商标的任何权利。

这是非官方爱好者工具，与 AliceSoft 及其关联公司无隶属、合作或背书关系。使用前请阅读 [DISCLAIMER.md](DISCLAIMER.md)。
