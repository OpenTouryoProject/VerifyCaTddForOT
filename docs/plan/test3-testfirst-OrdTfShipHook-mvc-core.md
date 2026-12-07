# 計画：出荷のテストの仕掛けの例外の扱い・ケース 2 OrdTfShipHook（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

テスト仕様：[docs/spec/test3-testfirst-OrdTfShipHook-mvc-core-tests.md](../spec/test3-testfirst-OrdTfShipHook-mvc-core-tests.md)。アプリ・仕様は変えない（テストの仕掛けだけ）。

## 直すもの（`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` の 1 ファイル）
同じケースの編集のクラスの `HookSaveAsync`（0afc625。インライン・コメントつき。`FinishRouteAsync` は呼ばない）の形に揃える（テスト仕様 2 章の 4 点）：欄 `hookError`、`SetUp` で null、`TearDown` の最後で `Assert.Fail`、確定・取消の route の `catch (Exception ex)`（`r` は try の外）。`hooked` は変えない。ファイルヘッダは足さない（ヘッダが無いファイル）。共通の部品にはまとめない。

## 手順
1. 直す。`dotnet test` がテストとアプリを組む。
2. 壊す確かめ（HEAD で 1 回、直した後で 1 回。テスト仕様 3.1・8.1）。一時の行は消す。
3. 出荷のクラス → 編集・一覧・詳細・帳票のクラスを順に流す（8.2）。流しの前後と最中に外のプロセスを見る。流しの前後に `scripts\db-counts.ps1`。
