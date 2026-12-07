# 計画：出荷のテストの仕掛けの例外の扱い・ケース 1 OrdTfShipHook（MVC_Sample ＝ net48 ASP.NET MVC 5）

テスト仕様：[docs/spec/test3-testfirst-OrdTfShipHook-mvc-tests.md](../spec/test3-testfirst-OrdTfShipHook-mvc-tests.md)。アプリ・仕様は変えない（テストの仕掛けだけ）。

## 直すもの（`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs` の 1 ファイル）
編集のクラス（`OrdTfEditScreenTests`）の形に揃える（テスト仕様 2 章の 5 点）：欄 `hookError`、`SetUp` で null、`TearDown` の最後で `Assert.Fail`、`FinishRouteAsync`、確定・取消の route の `catch (Exception ex)`（説明のコメント付き）。共通の部品にはまとめない（理由はテスト仕様 2 章）。

## 手順
1. 直す。E2E のプロジェクトを msbuild で組む（Web は変えていない）。
2. 壊す確かめ（HEAD で 1 回、直した後で 1 回。テスト仕様 3.1・8.1）。一時の行は消す。
3. 出荷のクラス → 編集・一覧・詳細のクラスを順に流す（8.2）。流しの前後に `scripts\db-counts.ps1`。
