# 計画：受注管理の 3 ケースの片付け・ケース 2 OrdTfCleanup（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

テスト仕様：[docs/spec/test3-testfirst-OrdTfCleanup-mvc-core-tests.md](../spec/test3-testfirst-OrdTfCleanup-mvc-core-tests.md)。B（帳票種別の表示名を `DEC-ORD-97` に合わせる）と C（編集・出荷のテストの仕掛けの部品を共通にまとめる）。B層・D層・SQL・`ordtf-report.js`・共通のレイアウト・親クラス 1・2 は変えない。**実装の決定はテスト仕様の 2・3・7 章**を指す。使うスキル：`opentouryo-layer-p-mvc`（ビュー）、`opentouryo-test-e2e-web`（E2E の流し方）、`opentouryo-comment-convention`（更新履歴）。

## B：表示名（`MVC_Sample_Core\MVC_Sample\`）
- `Views\OrdTf\Report.cshtml`：`<div class="mb-3">` の先頭（`<select id="reportType">` の前）に `<label id="reportTypeLabel" for="reportType">帳票種別＊</label>` を足す（ケース 1 と同じ形。`for` を付けるかは実装の決定。`DEC-ORD-99`）。`@media print` の並びに `#reportTypeLabel` を足す（`#reportType` の次）。コメントを同じ趣旨に直し、更新履歴を 1 行足す。UTF-8 BOM のまま。

## C：`MVC_Sample_Core\MVC_Sample.E2ETests\`
- `HookGuard.cs`（新規）：ケース 1 と同じ内容（`<summary>` の参照先だけ違う）。
- `OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs`：欄・SetUp・TearDown（`Assert.Fail` は残す）・編集の private `FinishRouteAsync` の削除・仕掛けの `catch (Exception ex)` を `hook.RecordAsync` に（テスト仕様 3 章 #2〜#9）。

## 手順
1. B：ビューを直す。C：直す。`dotnet build` で E2E のプロジェクトを組む（アプリは `dotnet run` がビューごと組む）。
2. 帳票のクラスを流して、段 2 の 4 実行が通ることを確かめる。
3. 壊す確かめ：B（テスト仕様 2.3 の 3 つ）、C（4.1）。一時の変更は結果を取ったら戻す。
4. 全件：5 クラスをクラスごとに流す。流しの前後に `scripts\db-counts.ps1`。
