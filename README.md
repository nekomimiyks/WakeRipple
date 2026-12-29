# WakeRipple – テレビの自動電源連動

**日本語** · [English](docs/en/README.md) · [한국어](docs/ko/README.md) · [简体中文](docs/zh-Hans/README.md) · [繁體中文](docs/zh-Hant/README.md) · [Deutsch](docs/de/README.md) · [Français](docs/fr/README.md) · [Español](docs/es/README.md) · [Português (Brasil)](docs/pt-BR/README.md)

Windowsの画面が消えるとテレビも待機状態になり、マウスやキーボードの操作で一緒に復帰します。

![WakeRipple](docs/ja/home.png)

## 入手方法

GitHub版は初回インストール時だけデスクトップにショートカットを作成します。更新時に削除済みのショートカットは復元しません。

[WakeRipple-0.23.0-Setup.exe](https://github.com/nekomimiyks/WakeRipple/releases/download/v0.23.0/WakeRipple-0.23.0-Setup.exe)

Windows 10/11 · Google TV / Android TV (Android TV Remote Service)

機種や待機中のネットワーク設定によっては、テレビを起動できません。

## 使い方

1. 同じネットワークにある対応テレビを検索し、使いたいテレビを選びます。
2. ペアリングを開始し、テレビに確認コードを表示したまま、PCのキーボードで6桁を入力します。
3. テレビごとに自動連動の対象にするかを選び、消灯・復帰の条件と待ち時間を設定して保存します。

タスクトレイのアイコンを右クリックし、「監視を一時停止（再起動まで）」を選ぶと、すべてのテレビの自動連動を一時停止できます。手動の電源操作と30秒復帰テストは続きます。「監視を再開」を選ぶか、WakeRippleまたはPCを再起動すると、設定済みの条件で自動連動が再開します。ウィンドウを閉じてトレイに戻しただけでは再開しません。

![使い方](docs/ja/devices.png)

![WakeRipple](docs/ja/sync.png)

## 最新バージョン 0.23.0

アプリ名に各言語の機能説明を追加しました。GitHub版は初回インストール時にデスクトップショートカットを作成します。更新時には削除したショートカットを復元しません。
