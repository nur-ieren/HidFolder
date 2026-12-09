# HidFolder

[English](README.md)

Unity EditorのProjectウィンドウで、フォルダを非表示にしたり、再表示したりするためのツールです。

## 概要

- **Unityバージョン：** 6000.0.67f1
- **非表示・再表示メニュー：** `Assets > Hide Folder`
- **管理ウィンドウ：** `nur_ieren > HidFolder > Hidden Folders`

## 機能

- **フォルダの非表示** — 選択したフォルダのProjectウィンドウ上での表示・非表示を切り替えます。
- **名前変更・移動への対応** — アセットのGUIDを使用してフォルダを識別するため、フォルダのパスが変更されても追跡できます。
- **個別フォルダの再表示** — 管理ウィンドウに非表示フォルダの一覧を表示し、個別に再表示できます。
- **すべてのフォルダの再表示** — `すべて表示` ボタンから、非表示にしたすべてのフォルダを一括で再表示できます。
- **ファイルの安全性** — 実際のアセットファイル、`.meta` ファイル、GUIDを削除・変更しません。

## 使い方

### フォルダを非表示にする

1. UnityのProjectウィンドウを開きます。
2. 非表示にしたいフォルダを1つ以上選択します。
3. 選択したフォルダを右クリックします。
4. `Hide Folder` を選択します。

### 非表示にしたフォルダを再表示する

1. `nur_ieren > HidFolder > Hidden Folders` を開きます。
2. 再表示したいフォルダを一覧から探します。
3. 対象フォルダの横にある `表示` をクリックします。

## 注意事項

- このツールが変更するのはProjectウィンドウ上のフォルダ階層の表示状態のみであり、プロジェクト内の実際のファイルやデータには影響しません。
- 非表示フォルダのGUIDは `UserSettings/HiddenProjectFolders.txt` に保存され、アセットファイルとは別に管理されます。
- このツールはReflectionを通じてUnity Editorの内部APIを利用しています。UnityのProjectウィンドウの内部実装が変更された場合、互換性に影響する可能性があります。

## 作者

- nur_ieren
- vor_ges

## ライセンス

このプロジェクトは [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0)（SPDX: `PolyForm-Noncommercial-1.0.0`）で提供します。

- 個人利用、趣味、研究、教育機関・非営利団体・公的機関などでの**非営利目的**の利用・改変・再配布が可能です
- 営利目的での利用（会社の業務での利用など）は許可されません
- 再配布する場合は、ライセンスの条件（または上記 URL）と、下記の `Required Notice` の行を付けてください
- OSI の定義する「オープンソース」ではなく、ソース公開型のライセンスです

`Required Notice: Copyright (C) 2026 vor_ges and nur_ieren`
