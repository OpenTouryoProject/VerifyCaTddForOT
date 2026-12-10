# 計画：受注管理の後の回の候補を片付ける 3・ケース 3 OrdTfTidy3（WebForms_Sample ＝ net48 ASP.NET Web Forms。A と B）

仕様：NorthwindDbSampleSpec@afa8439（読み取りだけ）、テスト仕様：[docs/spec/test3-testfirst-OrdTfTidy3-webforms-tests.md](../spec/test3-testfirst-OrdTfTidy3-webforms-tests.md)（A：SU-1、B：WU-2）。
B層・SQL・`Shared\`・`Aspx\`・`app.config`・`Web.config`・親クラス 1・2 は変えない。テストの期待・`[Basis]`・`SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`・温めの待ち 180 秒・やり直しの回数は変えない。

## 1. 直すもの

| # | 直す所 | 内容 |
| --- | --- | --- |
| A | 5 つのクラスの `[SetUp]`（`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`・`OrdTfReportScreenTests`）と、新規 `LoginWait.cs` | ログインの押下と `menu.aspx` への移りの待ちを、部品 `LoginWait.ClickAndWaitForMenuAsync` にまとめる |
| B | `AppHost.cs` | `WarmUpFailure` に `Where`（画面の表記）を足し、ログ 2 か所と例外 1 か所で使う |

## 2. A の実装の決定（作り方。人に上げない）

**Playwright 1.63.0（.NET）の API の待ちの意味**（確かめたこと）：
- `ClickAsync` は、押した後に始まった画面の移り（scheduled navigations）の終わりまで待つ。段 2 の落ち方のメッセージ「waiting for scheduled navigations to finish」と、落ちた時刻が 5012〜5029 ms（操作の待ち 5 秒）だったことによる。この待ちは `PageClickOptions.Timeout`（既定は `SetDefaultTimeout` の 5 秒）に従う。`NoWaitAfter` は `[Obsolete]`（ビルドの警告 CS0612）で、既存の他の箇所も使うため、**ここでは頼らない**。
- `WaitForURLAsync` は、`PageWaitForURLOptions.Timeout` を渡さなければ `SetDefaultNavigationTimeout`（60 秒）に従う。

| 決めたこと | 理由 |
| --- | --- |
| **押下に `Timeout = 60000` を渡す**（`SetDefaultTimeout` は 5000 のまま。ほかの待ちは変えない） | 押下の操作の全体（ボタンが押せるようになるまでの待ちと、押した後の画面の移り）の待ちを 60 秒にする。ボタンが見えるかは、その前の `txtUserID` の `Expect`（5 秒）で、ほぼ画面が出たことを確かめている。押下から `menu.aspx` までは合わせて 60 秒を上限にする。`SetDefaultTimeout` を長くすると各テストの `Expect` が長くなる（範囲外） |
| **`WaitForURLAsync` の待ちは、60 秒から押下に使った時間を引いた残りを渡す**（最小 1 ms） | SU-1 の「押下から `menu.aspx` に移るまで合わせて 60 秒を上限にする（重ねない）」。押下 60 秒と URL の待ち 60 秒を重ねると 120 秒になる |
| **`menu.aspx` に移ったことの確かめ（`WaitForURLAsync`）は残す** | SU-1 |
| **部品にまとめる**（`LoginWait.cs`。5 つのクラスが使う。`internal static class`。`AddressGap.cs` と同じフォルダ・同じ名前空間・UTF-8 BOM） | 5 つのクラスに同じ形を 5 回書くと、残りの時間の計算まで 5 回複製され、1 つだけ直し忘れる（今回の不具合がそれ）。部品は押下以降の 3 行だけ（`GotoAsync`・`Expect(...).ToBeVisibleAsync()`・`FillAsync` は各クラスのまま。`Expect` は各クラスの基底の機能で部品に持ち込まない） |

## 3. B の実装の決定

| 決めたこと | 理由 |
| --- | --- |
| `WarmUpFailure.Where` を足す：`「画面「名前」」＋（URL が空でなければ「（URL）」）` | WU-2。URL のある画面の文言は同じ（`画面「受注詳細」（/Aspx/…）`）、URL の無い「ブラウザの起動」だけ括弧が消える |
| ログ（1 回目・2 回目）と例外は同じ `Where` を使う | 3 か所の組み立てを 1 つにして食い違いを防ぐ。1 回目のログの形は変わらない |

## 4. 段 3 の確かめ

段 2 と同じ一時の壊し方（テスト仕様 10 章）で、A は 5 クラスの SetUp が通ること（8 秒の遅れを含む所要時間）、B は文言・1 回目のログの画面と URL の部分・プロセスが残らないこと（`chk2.ps1`）を確かめ、戻す。
