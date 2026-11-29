# 测试

## 自动测试（不需要 NIIMBOT）

```powershell
.\build.ps1
.\test.ps1
```

测试使用新建的 GUID 临时目录和合成文件，覆盖：

- 内嵌补丁元数据及偏移范围；
- 安装、重复安装、精确恢复；
- 第二个文件被锁定时，第一个文件回滚；
- 未知文件及损坏备份的拒绝逻辑；
- JSON 字符串字段转数组且不修改原记录；
- JCPS ZIP 结构、中文名称、版本、码内容保留；
- 同名自动编号及资源侧文件夹。

CI 不包含精臣原文件、数据库或真实模板，因此**不能验证真实渲染和实物打印**。

## 使用自有原件做集成测试（可选）

将你自己的官方原件放在一个私有测试目录的 `original` 子目录：

```text
private-test/
  original/
    niimbot_netal.dll
    data/app.so
```

然后运行：

```powershell
Start-Process .\artifacts\bin\Niimbot.PatchInstaller.exe `
  -ArgumentList '--selftest', 'D:\private-test' -Wait
Get-Content D:\private-test\result.txt
```

该模式仅修改 `private-test/fixture` 中的复制文件。
请勿将这些原件、fixture 或测试数据提交到 GitHub。

真实界面验证还需自行检查：自动/固定尺寸切换、保存重开、JCPS 导入、二维码独立解码和打印结果。
