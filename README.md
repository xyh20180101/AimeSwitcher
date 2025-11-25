# AimeSwitcher

虚拟读卡器卡号切换工具

通过长按不同键位实现写入不同卡号到aime.txt，然后再触发长按enter

## 使用方法

0. 请先确保已经可以通过长按enter来刷卡

1. 根据实际情况修改`config.yaml`
```yaml
AimeFile: D:\SDEZ\DEVICE\aime.txt
LongPressDuration: 1000 # ms
Mappings:
  0xA1: 10000000000000000000 # Right Shift
  0xA3: 10000000000000000001 # Right Ctrl
  0xA5: 10000000000000000002 # Right Alt
  # ...
```
键码可查阅<https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes>

2. 在原先的`start.bat`开头插入执行本程序的命令（将xxx替换为实际目录）
```bat
start "" /d "D:\xxx" "D:\xxx\AimeSwitcher.exe"
```

3. 主界面长按卡号对应的键即可，无需再长按enter
