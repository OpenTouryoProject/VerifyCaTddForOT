# 計画：受注管理の 3 ケースの片付け・ケース 3 OrdTfCleanup（WebForms_Sample ＝ net48 ASP.NET Web Forms）

テスト仕様：[docs/spec/test3-testfirst-OrdTfCleanup-webforms-tests.md](../spec/test3-testfirst-OrdTfCleanup-webforms-tests.md)。A（出荷ステータス更新の子画面を子画面用のマスタに替える）と C（編集・出荷のテストの仕掛けの部品を共通にまとめる）。B層・D層・SQL・親クラス 1・2・`footerScreen.master` は変えない。

## A：子画面用のマスタ（`WebForms_Sample\WebForms_Sample\`）
- `Aspx\Common\Master\dialogScreen.master`・`.cs`・`.designer.cs`（新規。UTF-8 BOM。`.cs` はファイルヘッダ付き）：`footerScreen.master` から、ヘッダ（`.page-header`）・左メニュー（`.nav-side-menu`）・ページのフッタ（`<footer>`）を除いたもの。`form#form1`・ScriptManager・`ContentPlaceHolder_A`・`#footer-buttons` の `btnMain1`〜`5`・`<!--FxCode：add-start-->` の隠し項目・`bundles/touryo`・`bundles/app`・`cphHeaderScripts`・`cphFooterScripts` は今のまま。
  - **実装の決定**：`<body onload>` から `Fx_AdjustStyle()` を外す（左メニューの位置を調整する関数で、左メニューが無いと `.nav-side-menu` の offset が未定義になる）。`Fx_Document_OnLoad`・`Fx_Document_OnClose` は残す。コンテンツは `container-fluid` の `div#dialog-contents` で包む（`footerScreen.master` の `#contents` は左メニューの隣に浮かせるための CSS なので使わない）。
- `Aspx\OrdTf\OrdTfShip.aspx`：`MasterPageFile` を `dialogScreen.master` に替える。`OrdTfShip.aspx.cs`：ハンドラ名の接頭辞 `UOC_footerScreen_btnMain1/2_Click` を `UOC_dialogScreen_btnMain1/2_Click` に替える（マスタのファイル名が接頭辞に入る）。更新履歴を 1 行足す。
- `WebForms_Sample.csproj`：`Content` と `Compile`（`DependentUpon`）を `footerScreen.master` と同じ形で足す。

## C：`WebForms_Sample.E2ETests\`
- `HookGuard.cs`（新規）：ケース 1 と同じ内容（名前空間と `<summary>` の参照先だけ違う）。`OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs` の欄・SetUp・TearDown・仕掛けの `catch` を `hook` に替える（テスト仕様 3 章）。

## 手順
1. Web を `msbuild WebForms_Sample.csproj -nr:false` で組み、`aspnet_compiler -v / -p <Web のフォルダ>` で `.master`・`.aspx` を事前に検証する。E2E のプロジェクトを組む。
2. CL-A-1・CL-A-2 が通ることを確かめる（IIS Express は流しごとに起動し直される）。
3. 壊す確かめ：A（テスト仕様 2.3）・C（4.1）。一時の変更は結果を取ったら戻す。
4. 全件：5 クラスをクラスごとに流す。流しの前後に `scripts\db-counts.ps1`。
