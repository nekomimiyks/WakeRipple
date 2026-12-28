# WakeRipple

**日本語** · [English](docs/en/README.md) · [한국어](docs/ko/README.md) · [简体中文](docs/zh-Hans/README.md) · [繁體中文](docs/zh-Hant/README.md) · [Deutsch](docs/de/README.md) · [Français](docs/fr/README.md) · [Español](docs/es/README.md) · [Português (Brasil)](docs/pt-BR/README.md)

Windowsの画面が消えるとテレビも待機状態になり、マウスやキーボードの操作で一緒に復帰します。

![WakeRipple](docs/ja/home.png)

## 入手方法

[WakeRipple-0.21.0-Setup.exe](https://github.com/nekomimiyks/WakeRipple/releases/download/v0.21.0/WakeRipple-0.21.0-Setup.exe)

Windows 10/11 · Google TV / Android TV (Android TV Remote Service)

機種や待機中のネットワーク設定によっては、テレビを起動できません。

## 使い方

1. 同じネットワークにある対応テレビを検索し、使いたいテレビを選びます。
2. ペアリングを開始し、テレビに確認コードを表示したまま、PCのキーボードで6桁を入力します。
3. テレビごとに自動連動の対象にするかを選び、消灯・復帰の条件と待ち時間を設定して保存します。

自動連動を一時停止しても、手動の電源操作と30秒復帰テストは続きます。

![使い方](docs/ja/devices.png)

![WakeRipple](docs/ja/sync.png)

## 最新バージョン 0.21.0

スリープ復帰時の電源連動と、複数のテレビのIPアドレスが変わったときの再接続を改善しました。設定が破損した場合はバックアップからの復旧を試みます。
