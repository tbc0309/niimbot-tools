# niimbot-tools

NIIMBOT（精臣）Windows 辅助工具：**Data Matrix 24×24 菜单补丁**与**可预览的 JCPS 批量导出工具**。

> 非官方项目，与 NIIMBOT / 精臣没有隶属关系。当前仅验证 **NIIMBOT 4.2.8 x64** 的特定文件构建，按 SHA-256 严格匹配，不是通用版本补丁。

## 下载与运行

在 [Releases](https://github.com/tbc0309/niimbot-tools/releases) 分别下载所需 EXE，直接运行：

[下载补丁安装器](https://github.com/tbc0309/niimbot-tools/releases/latest/download/Niimbot.PatchInstaller.exe) · [下载 JCPS 导出工具](https://github.com/tbc0309/niimbot-tools/releases/latest/download/Niimbot.JcpsExporter.exe)

| 程序 | 用途 |
| --- | --- |
| `Niimbot.PatchInstaller.exe` | 一键安装 `DATA_MATRIX_24` 菜单补丁、恢复官方原版 |
| `Niimbot.JcpsExporter.exe` | 预览、搜索、勾选并批量导出已保存模板 |

要求：Windows 10/11 x64、.NET Framework 4.8，以及本机已安装的兼容 NIIMBOT。无需 Python、PowerShell 或额外安装器；从源码构建时需要 PowerShell。

## 界面预览

以下为工具界面，使用演示模板；路径来自本机实际位置，用户名已遮挡。

### DATA_MATRIX_24 补丁安装器

![DATA_MATRIX_24 补丁安装器](docs/images/patch-installer.jpg)

### JCPS 模板导出工具

![JCPS 模板导出工具](docs/images/jcps-exporter.jpg)

## 1. Data Matrix 24×24 菜单补丁

此补丁**复用原 AZTEC 菜单项**：

| 菜单项 | 安装后的行为 |
| --- | --- |
| `DATA_MATRIX` | 保留原自动选择矩阵尺寸的行为；`123456789` 的已验证示例为 12×12 |
| `DATA_MATRIX_24` | 原 AZTEC 项，固定生成 24×24 码元矩阵 |
| `QR_CODE`、`PDF417` | 不改变其码制映射 |

24×24 指**码元阵列**，不是标签的毫米尺寸。切换码制时，编辑器可能调整元素外框，请自行检查排版。

### 反色与边框

`DATA_MATRIX_24` 的“容错率”列表提供以下模式，其他码制保持原来的容错率含义：

| 选项 | 效果 |
| --- | --- |
| 低 / 中 | 正常颜色的 24×24 矩阵 |
| 反色+边框 | 反色矩阵，外侧直接加黑色边框；左框约为另外三边的两倍粗 |
| 反色 | 仅反色，不添加外框 |

| 正常 | 反色 | 反色+边框 |
| --- | --- | --- |
| ![正常 24×24](docs/images/data-matrix24-normal.png) | ![反色 24×24](docs/images/data-matrix24-inverted.png) | ![反色加左框加粗](docs/images/data-matrix24-framed.png) |

边框按码元比例生成：左框 2 个码元宽，其余三边各 1 个；黑框直接围住反色码，不添加白色外框或额外间隔。内部编码矩阵仍为 24×24。比例根据参考照片近似实现，整体随元素外框缩放。

模板用 `correctLevel=2` 保存“反色+边框”，用 `correctLevel=3` 保存“反色”；JCPS 导出保留该状态。已有 DATA_MATRIX_24 元素选择这两项时，安装后也会使用对应效果。

### 安装 / 恢复

1. 保存模板并退出 NIIMBOT 及其子进程。
2. 运行 `Niimbot.PatchInstaller.exe`，自动检测或手动选择安装目录。
3. 点击“一键安装补丁”。工具先验证两个文件，再备份、写入并校验；中途失败会尝试回滚本次已写入的文件。
4. 重启 NIIMBOT，在编码格式里选择 `DATA_MATRIX_24`。
5. 恢复时再次退出 NIIMBOT，点击“恢复官方原版”。

原版备份位于安装目录的 `NIIMBOT_DM24_Backup`。受保护的安装目录可能需要右键“以管理员身份运行”。工具不会自动关闭 NIIMBOT，也不修改模板数据库。

### 必须了解的兼容性


- 补丁占用了 **AZTEC / `codeType=34`**。已有 AZTEC 元素在打补丁的软件中会按固定 Data Matrix 处理。
- 含 `DATA_MATRIX_24` 的模板在**未打相同补丁**的软件中会被识别为 AZTEC。跨电脑使用时，两端都需匹配的补丁。
- 24×24 容量有限，超容量内容可能编码失败，不会自动升级到更大的矩阵。
- 修改程序文件会使其原数字签名失效。升级 NIIMBOT 后，不要强行套用旧补丁；未知哈希会拒绝修改。
- “恢复官方原版”同时恢复两个程序文件及 AZTEC 行为。

详细版本哈希和实现范围见 [兼容性说明](docs/compatibility.md)。

## 2. JCPS 模板导出

1. 先在 NIIMBOT 中**保存模板**，建议退出软件后刷新导出工具。
2. 工具自动定位本地数据库；也可选择离线备份中的 `.isar` 文件，选择后自动刷新。
3. 点击行查看已保存缩略图和元素内容，勾选要导出的模板。
4. 可按名称 / ID 搜索；筛选时保留隐藏项的勾选，按钮会显示总勾选数量。
5. 点击“导出已选”，默认输出到桌面的 `NIIMBOT_JCPS导出` 文件夹，可更改目录。

同名文件会自动编号，不覆盖旧导出。工具先复制数据库，只在临时副本中打开 Isar 读取事务，原库不发起写事务。运行中的软件仍可能更新原库，因此连续两次读数相同不等于离线一致备份。

### 预览和资源范围

- 预览优先使用软件保存的本地缩略图，**不是实时条码渲染**；没有缩略图时显示布局示意。
- JCPS 是 ZIP，包含 `template.json`；保留模板版本、元素、码制和资源引用。
- 可选择另存 `.resources` 文件夹，备份能找到的本地图片、匹配的应用字体、原始记录及数据源信息。
- 资源备份**不代表跨电脑自动重绑**。复杂 Excel 模板重建、远程资源和任意图片/字体打包的可移植性尚未验证。
- 仅导出已保存内容，不会读取编辑器里尚未保存的修改。

更多细节见 [数据处理说明](docs/data-handling.md)。

## 构建

不依赖 NuGet。Windows 上使用 .NET Framework 自带的 C# 编译器：

```powershell
git clone https://github.com/tbc0309/niimbot-tools.git
cd niimbot-tools
.\build.ps1
.\test.ps1
```

结果在 `artifacts/bin`。`build.ps1` 也会将两个 EXE 及 SHA-256 清单输出至 `artifacts/dist`。

自动测试使用合成模板和合成补丁文件，**不需要也不包含真实数据库或精臣二进制**。
真实文件集成测试需要使用者自行提供原件，见 [测试说明](docs/testing.md)。

## 已验证 / 未验证

- 已在一个 NIIMBOT 4.2.8 x64 环境验证菜单切换、缩小后截图解码、模板保存和含 3/4/6/12 mm 元素的 JCPS 导入。
- 高分辨率原生渲染测试中，上述四种物理尺寸均保持 24×24 并正确解码；较小元素的低分辨率屏幕预览可能损失码元细节。
- 已在独立程序副本验证安装、恢复、重复安装、写入失败回滚与未知文件拒绝。
- 未完成跨机器现场验证、实物打印、复杂 Excel 或通用多版本支持。

## 贡献

欢迎提交问题与改进，见 [CONTRIBUTING.md](CONTRIBUTING.md)。请不要上传账号信息、真实客户标签、数据库、字体包或 NIIMBOT 原始/修改后的二进制。

## 许可证

[MIT](LICENSE)。第三方软件和用户数据不因本项目开源而改变其权利归属，见 [NOTICE.md](NOTICE.md)。
