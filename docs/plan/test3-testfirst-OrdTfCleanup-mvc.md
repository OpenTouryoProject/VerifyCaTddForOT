# 計画：受注管理の 3 ケースの片付け・ケース 1 OrdTfCleanup（MVC_Sample ＝ net48 ASP.NET MVC 5）

テスト仕様：[docs/spec/test3-testfirst-OrdTfCleanup-mvc-tests.md](../spec/test3-testfirst-OrdTfCleanup-mvc-tests.md)。アプリ・仕様は変えない。ケース 1 は C（テストの仕掛けの部品を共通にまとめる）だけ。**実装の決定はテスト仕様 2 章**を指す。

## 直すもの（`MVC_Sample\MVC_Sample.E2ETests\`）
- `HookGuard.cs`（新規）：`Reset`・`Error`・`RecordAsync`・`FinishRouteAsync`（テスト仕様 2 章・3 章 #1）。
- `OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs`：欄・SetUp・TearDown（`Assert.Fail` は残す）・`FinishRouteAsync` の削除・仕掛けの `catch (Exception ex)` を `hook.RecordAsync` に（3 章 #2〜#8）。

## 手順
1. 直す。E2E のプロジェクトを `MSBuild.exe <csproj> -restore -nr:false` で組む（Web は変えていない）。
2. 壊す確かめ（テスト仕様 4 章）：一時の行（throw 4 か所・URL の目印 1 行）を足して、出荷 2 ＋ 編集 3 ＋ 持ち越し 1 を 1 回のスクリプトで流し、結果を取ったら消す。
3. 全件（5 章）：5 クラスをクラスごとに流す。流しの前後に `scripts\db-counts.ps1`。
