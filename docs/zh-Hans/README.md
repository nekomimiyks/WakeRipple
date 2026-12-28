# WakeRipple

[日本語](../../README.md) · [English](../../docs/en/README.md) · [한국어](../../docs/ko/README.md) · **简体中文** · [繁體中文](../../docs/zh-Hant/README.md) · [Deutsch](../../docs/de/README.md) · [Français](../../docs/fr/README.md) · [Español](../../docs/es/README.md) · [Português (Brasil)](../../docs/pt-BR/README.md)

Windows 熄屏时让电视进入待机状态，唤醒屏幕时自动打开电视。

![WakeRipple](home.png)

## 获取应用

[WakeRipple-0.21.0-Setup.exe](https://github.com/nekomimiyks/WakeRipple/releases/download/v0.21.0/WakeRipple-0.21.0-Setup.exe)

Windows 10/11 · Google TV / Android TV (Android TV Remote Service)

能否唤醒电视取决于型号和待机时的网络设置。

## 使用方法

1. 搜索并选择同一网络中的兼容电视。
2. 开始配对，保持电视显示验证码，用电脑键盘输入六位验证码。
3. 选择要同步的电视，设置开关机条件和延迟时间并保存。

暂停自动同步不会中断手动电源操作或 30 秒唤醒测试。

![使用方法](devices.png)

![WakeRipple](sync.png)

## 最新版本 0.21.0

改进了电脑从睡眠中唤醒时的电源同步，以及多台电视更换 IP 地址后的重新连接。设置损坏时，应用会尝试从备份恢复。
