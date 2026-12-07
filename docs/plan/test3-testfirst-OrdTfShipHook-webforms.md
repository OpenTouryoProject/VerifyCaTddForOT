# 計画：出荷のテストの仕掛けの例外の扱い・ケース 3 OrdTfShipHook（WebForms_Sample ＝ net48 ASP.NET Web Forms）

テスト仕様：[docs/spec/test3-testfirst-OrdTfShipHook-webforms-tests.md](../spec/test3-testfirst-OrdTfShipHook-webforms-tests.md)。アプリ・仕様は変えない（テストの仕掛けだけ）。

## 直すもの（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs` の 1 ファイル）
同じケースの編集のクラス（`OrdTfEditScreenTests`）の形（インライン。`FinishRouteAsync` の部品は無い）に揃える（テスト仕様 2 章の 4 点）：欄 `hookError`、`SetUp` で null、`TearDown` の最後で `Assert.Fail`、確定・取消の route の `catch (Exception ex)`（説明のコメント付き。`r` は try の外）。共通の部品にはまとめない。

## 手順
1. 直す。E2E のプロジェクトだけを msbuild で組む（Web は変えていない）。
2. 壊す確かめ（HEAD で 1 回、直した後で 1 回。テスト仕様 3.1・8.1）。一時の行は消す。直した後は `Long`（60 秒）の待ちで落ちるので長い。
3. 出荷のクラス → 編集・一覧・詳細のクラスを順に流す（8.2）。流しの前後に `scripts\db-counts.ps1`。
