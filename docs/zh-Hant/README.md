# WakeRipple

[日本語](../../README.md) · [English](../../docs/en/README.md) · [한국어](../../docs/ko/README.md) · [简体中文](../../docs/zh-Hans/README.md) · **繁體中文** · [Deutsch](../../docs/de/README.md) · [Français](../../docs/fr/README.md) · [Español](../../docs/es/README.md) · [Português (Brasil)](../../docs/pt-BR/README.md)

Windows 螢幕關閉時讓電視進入待機模式，喚醒螢幕時自動開啟電視。

![WakeRipple](home.png)

## 取得應用程式

[WakeRipple-0.21.0-Setup.exe](https://github.com/nekomimiyks/WakeRipple/releases/download/v0.21.0/WakeRipple-0.21.0-Setup.exe)

Windows 10/11 · Google TV / Android TV (Android TV Remote Service)

能否喚醒電視取決於機型與待機時的網路設定。

## 使用方式

1. 搜尋並選取同一網路中的相容電視。
2. 開始配對，讓電視持續顯示驗證碼，使用電腦鍵盤輸入六位驗證碼。
3. 選取要同步的電視，設定開關機條件和延遲時間後儲存。

暫停自動連動不會中斷手動電源操作或 30 秒喚醒測試。

![使用方式](devices.png)

![WakeRipple](sync.png)

## 最新版本 0.21.0

改善電腦從睡眠喚醒時的電源連動，以及多台電視變更 IP 位址後的重新連線。設定損毀時，應用程式會嘗試從備份還原。
