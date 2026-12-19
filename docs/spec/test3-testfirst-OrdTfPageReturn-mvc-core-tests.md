# テスト仕様：一覧のページの戻りの補助を共通にし、出荷の成功の後のページの戻りの E2E を足す・ケース 2 OrdTfPageReturn（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`・`HLD/Common.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読む（食い違うときは決定記録が正）。**A の章は期待を足さない・変えないので、仕様の ID は既存のケースの `[Basis]` のまま**。B の章（O-1・O-6）の期待は、B の段 1 で仕様から起こす。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「ASP.NET Core MVC」、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfPageReturn.md`。
参考（形だけ。**写すときはケース 2 のコードと 1 件ずつ突き合わせた**）：同じ回の [ケース 1](./test3-testfirst-OrdTfPageReturn-mvc-tests.md)・[ケース 3](./test3-testfirst-OrdTfPageReturn-webforms-tests.md) のテスト仕様（A の章）・40 回目の [OrdTfNotFoundPage のケース 2](./test3-testfirst-OrdTfNotFoundPage-mvc-core-tests.md)。決定のレポート：[test3-testfirst-OrdTfPageReturn-decisions.md](./test3-testfirst-OrdTfPageReturn-decisions.md)（司令役が書く）。B層のテストは作らない（B層は変えない。最後の全件の流しでは、net10.0 の `MVC_Sample_Core\MVC_Sample.Tests` で B層を流す）。

**この文書の章**：A（補助を共通にする。**この段 1 で書いた**）／B（O-1・O-6 の足し方。**B の段 1 で書いた**）。ケース 2 の A の読み方：写しは **MVC_Sample_Core\MVC_Sample.E2ETests の 5 クラス**（`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。**ケース 2 だけに、`OrdTfEditScreenTests` の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` がある**（ケース 1・3 に無い。**司令役の決定：別のメソッドとして共通にする**。A.1.5）。**ケース 1・3 の表を写していない**。ケース 2 の違いは次の 4 点：(1) **net10.0**（`using static` の `Range` が `System.Range` と衝突しないかの確かめ。A.2）、(2) 画面は MVC 系（ケース 1 と同じ作りで、出荷ダイアログは同じページの中の要素。`#shipDialog`）、(3) **Ship の `RouteDeleteAfterFirstPostAsync` が「仕掛けが働いた印」（`hooked` フィールド）を立て、2 つのケースがそれを `Assert` する**、(4) Edit に `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`（45 件・保持したページが残る形）がある。

---

# A. 補助を共通にする（テストの期待は変えない・弱めない）

## A.0 進め方の前提

- 作る・変えるのは、**テストのプロジェクトだけ**（`MVC_Sample_Core\MVC_Sample.E2ETests\`）：新しいファイル 1 つ（A.2）と、5 クラスの private な写しの削除・呼び出しの呼び替え。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` は変えない（読むだけ）。
- **P層・B層・SQL・`Shared\` は変えない**（アプリは触らない。A はテストの補助の整理だけ）。
- **既存のケースの `Expect`・`Assert`・`[Basis]`・`[Test]`・`[TestCase]` を 1 行も消さない・弱めない**。呼び替えるのは、補助の呼び出し行の引数だけ。期待値の変更（`QUALITY.common.md` 3 節）は無い。ただし、**共通の補助へ移した写しの中の `Expect` の行が、検出器の「検証の削除」に数えられうる**（ケース 1・3 の A と同じ。`Expectation-Change:`〔移動。確かめは減らない〕を付ける。コミットの文面は司令役が同じ形で提案する）。
- 段 2 で、全 5 クラスの既存のケースがすべて通ること（A.5）と、共通の補助が読む先が正しいこと（A.4）を確かめる。

## A.1 写しの比較（ケース 2 のコードを読んで比べた。2026-12-20。`verify` の `7c1aa3f`）

**範囲の表の補助の、ケース 2 での所在**（定義の行。呼び出しの行は定義を除く）：

| 補助 | 定義のあるクラス（行） | 呼び出し |
| --- | --- | --- |
| `Range` | Scr:129・Report:123・Detail:138・Edit:168・Ship:1485（5 クラス） | Scr 23（`ids.GetRange(0, 30)`〔565・1521〕は `List<T>.GetRange`、`AscRange`〔700 の定義と呼び出し〕は別名で別物。**`Enumerable.Range(1, 45)`（1332）は型名で限定した呼び出しで、`using static` の `Range` とも `System.Range` ともぶつからない**）・Report 4・Detail 13＋補助内 3・Edit 2＋補助内 3＋`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` の中 4（補助ごと移る）・Ship 補助内 3 |
| `ExpectListAsync` | Scr:121・Report:109・Detail:124・Edit:160・Ship:1493（5 クラス） | Scr 41・Report 4・Detail 21＋補助内 3・Edit 2＋補助内 4（＋`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` の中 4）・Ship 補助内 4 |
| `OpenLastPageAsync` | Edit:2629・Ship:1501 | Edit 6（2689・2708・2728・2747・2769・2787）・Ship 9（1598・1614・1631・1649・1669・1687・1706・1727・1751） |
| `ExpectLastPageReturnAsync` | Detail:1092・Edit:2644・Ship:1525 | Detail 2（1138・1157）・Edit 6（2697・2717・2736・2759・2777・2792）・Ship 9（1604・1620・1638・1658・1676・1696・1714・1736・1760）。**どれも `[TestCase("前へ")]`・`[TestCase("復帰")]` の 2 ケース**（計 34 ケース） |
| `OpenDetailFromLastPageAsync` | Ship:1511 | Ship 6（1615・1650・1688・1707・1728・1752） |
| `RouteDeleteAfterFirstPostAsync` | Ship:1564（`(int orderId)`） | Ship 2（1732・1756）。**呼び出しの後に `Assert.That(hooked, Is.EqualTo(1), …)` が続く**（1738・1762） |
| `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` | Edit:2829・2842（写しは 1 つだけ。**共通にする**。A.1.5） | Edit 1 つのテスト（2883・2891）の 2 ケース |

### A.1.1 `Range`・`ExpectListAsync`（5 クラス）

| 観点 | Scr | Report | Detail | Edit | Ship | 差 |
| --- | --- | --- | --- | --- | --- | --- |
| 行の Locator | `Rows` | `Rows` | `Rows` | `ListRows` | `ListRows` | **名前だけ**。実体はどれも `page.Locator("#orderList tbody tr")` |
| セルの Locator | `Cell(i, 0)` | 同 | 同 | `ListCell` | `ListCell` | 名前だけ。実体は `行.Nth(i).Locator("td").Nth(0)` |
| `Expect` の並び | 行数 `ToHaveCountAsync(ids.Count)` → 各行の 1 列目 `ToHaveTextAsync(ids[i].ToString())` | 同 | 同 | 同 | 同 | **無い** |
| `Range` の本体 | 降順で `topI` から `bottomI` | 同 | 同 | 同 | 同 | **無い**（XML コメントも同じ） |

`Detail` にだけ `RangeAsc`（昇順。2 か所で使用）があるが、写しではない。**共通にしない**（A.6）。

### A.1.2 `OpenLastPageAsync`（Edit・Ship）

2 つの本体は**一字違わず同じ**：`ListSearchAsync(k)`（`GotoAsync("/OrdTf")` → `SelectAsync("#CustomerID", k)`〔表示を待って `SelectOptionAsync`〕→ `ClickAsync("#btnMain1")`。Edit・Ship の `ListSearchAsync` も同じ）→ `ClickAsync("#btnPageLast")` → `#pageInfo` =「3 / 3 ページ」→ `#totalCount` =「全 41 件」→ `ExpectListAsync([ids[0]])`。差は無い。`SelectAsync`・`ClickAsync` は 5 クラスとも同じ本体（`Expect` で表示・活性を待ってから操作する。ポストバックの待ちは無い）。

### A.1.3 `ExpectLastPageReturnAsync`（Detail・Edit・Ship）

| 観点 | Detail | Edit | Ship |
| --- | --- | --- | --- |
| 引数 | `(k, ids, check)` | `(k, ids, check, bool notFoundRow, Action afterDisplay = null)` | `(k, ids, check, params MsgRow[] rows)` |
| 先頭の確かめ | なし | なし | **`ExpectDialogClosedAsync()`（`#shipDialog` が `ToBeHidden`）** |
| `#orderList` が見える・`#orderId` 0 件 | ○（1・2 番目） | ○ | ○（2・3 番目） |
| `#messageArea` | **常に** `ExpectRowsAsync(ErrorRow(MsgNotFound))`（1 行） | `notFoundRow` が真なら `ErrorRow(MsgNotFound)` の 1 行、偽なら `ExpectNoRowsAsync` | `rows` が空なら `ExpectNoRowsAsync`、あれば `ExpectRowsAsync(rows)` |
| `#CustomerID` = k | ○ | ○ | ○ |
| ページ・総件数 | `ExpectPageAsync("2 / 2 ページ", "全 40 件")`（`#pageInfo` → `#totalCount`） | 直書き（同じ 2 つ・同じ順） | 直書き（同じ） |
| 一覧・`#pageNo` | `ExpectListAsync(Range(ids, 21, 2))`・`#pageNo` =「2」 | 同 | 同 |
| 表示の後の仕掛け | なし | **`afterDisplay()`（`#pageNo` の直後・「前へ」「復帰」の前。同期の `Action`）** | なし |
| 「前へ」 | `ClickAsync("#btnPagePrev")` →「1 / 2 ページ」「全 40 件」→ 一覧 `Range(ids, 41, 22)` → `ExpectNoRowsAsync` | 同（直書き） | 同（直書き） |
| 「復帰」の仕込み | `data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j))` を j = 1〜20 | 同 | 同 |
| 「復帰」で詳細へ | `ClickOrderIdAsync(0)`：`Cell(0, 0).Locator("a")` が見える → `link.ClickAsync()`。続けて `#orderId` = `ids[20]` | 直書き：`ListCell(0, 0).Locator("a")` が見える → `link.ClickAsync()` → `#orderId` = `ids[20]` | 直書き（Edit と同じ） |
| 「一覧へ戻る」 | `ClickAsync("#btnBack")`（活性を待って押す。MVC 系の GET のリンク） | 同 | 同 |
| 「復帰」の期待 | 「2 / 3 ページ」「全 60 件」→ 一覧 `Range(ids, 41, 22)` → `#pageNo` =「2」→ `ExpectNoRowsAsync` | 同 | 同 |
| `check` の分岐 | `== "前へ"` なら「前へ」、**それ以外はすべて「復帰」** | 同 | 同 |

**まとめ**：3 つの本体の差は、(1) `#shipDialog` が閉じていること（Ship だけ）、(2) `#messageArea` の行（Detail は常に 1 行・Edit は 1 行か空・Ship は任意）、(3) `afterDisplay`（Edit だけ）の 3 つ。「復帰」の詳細へのリンクの押し方は 2 つの書き方（`ClickOrderIdAsync`・直書き）だが、手順は同じ（先頭行の 1 列目の `<a>` が見えるのを待って押す）。待ち方・`Expect` の並び・数値・文言は同じ（ケース 2 は全クラスでポストバックの待ちが無く、待ちはすべて `Expect` の既定の 5 秒）。`MsgNotFound` の定数は 4 クラスとも同じ文言で、共通の補助は定数を持たず、呼び出し元が `MsgRow` を渡す。

### A.1.4 `OpenDetailFromLastPageAsync`・`RouteDeleteAfterFirstPostAsync`（Ship だけ）

| 補助 | 本体 | ケース 2 内の写し |
| --- | --- | --- |
| `OpenDetailFromLastPageAsync(ids)` | `ListCell(0, 0).Locator("a")` が見える → `link.ClickAsync()` → `#orderId` = `ids[0]` → `#btnShip` が活性 | 無い（Ship だけ） |
| `RouteDeleteAfterFirstPostAsync(orderId)` | `page.RouteAsync("**/*", …)`：POST の最初の 1 回（`Interlocked.Exchange(ref routed, 1) == 0`）だけ `route.FetchAsync(MaxRedirects = 0)` → `TestData.DeleteOrder(orderId)` → **`Interlocked.Exchange(ref hooked, 1)`（仕掛けが働いた印）** → `FulfillAsync(r)`。ほかは `ContinueAsync`。`PlaywrightException` は無視、ほかの例外は `hook.RecordAsync(ex, route, r)` | **ほぼ同じ本体が `OrdTfShipScreenTests` の既存のケースの中に直書きである**（1285〜1296 付近。`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`。削除する受注 ID は `e.O`。同じ `routed`・`hooked` を使い、1312 で `Assert.That(hooked, …)`）。表の補助でないので**触らない**（A.6） |

状態：`routed`（クラスの `int` のフィールド。`SetUp` で 0 に戻す。直書きも使う）・`hooked`（同。仕掛けが働いたことを、呼び出し元が `Assert.That(hooked, Is.EqualTo(1), "仕掛けが働いていない…")`〔1738・1762。直書きは 1312〕で確かめる）・`hook`（`HookGuard`。`TearDown` が `hook.Error` を見る）。**ケース 1・3 の `RouteDeleteAfterFirstPostAsync` と違い、`hooked` の印がある**。共通の補助が `hooked` を立てなければ、2 つのケースの `Assert` が落ちる（A.2 で `Action onFired` として引数にする）。

### A.1.5 `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`（Edit だけ。写しは 1 つ。**司令役の決定：共通にする**）

| 補助 | 本体 |
| --- | --- |
| `OpenSecondPageAsync(k, ids)`〔移すと `(page, k, ids)`〕 | `ListSearchAsync(k)` → `ClickAsync("#btnPageNext")` → `#pageInfo` =「2 / 3 ページ」→ `#totalCount` =「全 45 件」→ `ExpectListAsync(Range(ids, 25, 6))`（45 件の 2 ページ目。i = 25〜6 の 20 行） |
| `ExpectKeptPageReturnAsync(k, ids, check)`〔移すと `(page, k, ids, check)`〕 | `#orderList` 見える・`#orderId` 0 件・`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行・`#CustomerID` = k・「2 / 3 ページ」「全 44 件」・`Range(ids, 24, 5)`・`#pageNo` =「2」。「前へ」：「1 / 3 ページ」「全 44 件」・`Range(ids, 45, 26)`・`#messageArea` が空。「復帰」：先頭行のリンク → `#orderId` = `ids[23]` → `#btnBack` →「2 / 3 ページ」「全 44 件」・`Range(ids, 24, 5)`・`#pageNo` =「2」・`#messageArea` が空（**受注は足さない**） |

**共通にするか（司令役の決定：共通にする。別のメソッドとして `ListPageReturn.cs` へ移す。中身は変えない。`ExpectLastPageReturnAsync` には混ぜない）**。段 1 の最初の案は「共通にしない」（写しが 1 つ・呼び出し元が 1 つのテストだけで、減らせる重複が無い）だったが、レビュー役の指摘を受けて司令役が決めた。理由：(1) **範囲の表（対象の仕様の「A」）が、この 2 つを「ケース 2 の `OrdTfEditScreenTests` だけ」と知ったうえで共通化の対象に挙げている**（範囲 19 行）。(2) **B の O-6 は、同じ「保持したページが残る」形の確かめを Ship に足し、足したテストは A の共通の補助を使うと決めている**（範囲 31・49・50 行）。(3) A を先に承認して、B の落ち方と補助の変更を切り分ける（範囲 35 行）ためにも、A で移しておく。**移し方**：`OpenSecondPageAsync(IPage page, string k, List<int> ids)`・`ExpectKeptPageReturnAsync(IPage page, string k, List<int> ids, string check)`（A.2 の表）。**`data` は受けない**（今の本体は受注を足さない）。`check` が想定外の値なら `Assert.Fail`（主の補助とそろえる。今の呼び出しは 2 値）。**呼び出しの数は変わらない**（Edit の 1 つのテスト・2 ケース）。**B の O-6 で、ダイアログが閉じたことの確かめ（ケース 1 の `dialogClosed` に当たるもの）が要るなら、それは B の段 1 で、確かめが増える変更として扱う**（今の `ExpectKeptPageReturnAsync` は Edit の詳細の「編集」の戻り用で、ダイアログの確かめを持たない。引数を足すか別の補助にするかは B の段 1 で、補助を変える前に申告する）。したがって `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` は **Edit から消し**、消す写しの grep の式に入れる（A.5）。

### A.1.6 操作の部品（共通にしない・読み方の確認）

`SelectAsync`・`ClickAsync`・`Loc`・`ListRows`/`Rows`・`ListCell`/`Cell` は、5 クラスとも同じ本体（`Expect` で表示・活性を待ってから操作する）。表に無い補助なので**共通にしない**が、共通の補助は同じ待ち方を自分の中に持つ（A.2）。ケース 2 の出荷ダイアログは**同じページの中の要素**（`#shipDialog`）で、別のウィンドウは無い（ケース 3 と違う）。窓の取り違えは起きないが、一覧・詳細・ダイアログに同名の要素（`#messageArea`・`#orderId` など）があり、確かめる先は一覧のもの（ダイアログの要素の id は `ship` で始まる）。

## A.2 共通の補助（名前・置き方・シグネチャ）

**ファイル**：`MVC_Sample_Core\MVC_Sample.E2ETests\ListPageReturn.cs`（ケース 1 と同じ名前・置き方：UTF-8 BOM・ファイルヘッダ〔バナー・クラス情報・更新履歴〕・`namespace MVC_Sample.E2ETests`・`internal static class ListPageReturn`）。`MessageRows`（`ExpectRowsAsync`・`ExpectNoRowsAsync`・`ErrorRow` ほか）と `HookGuard` は既存を使う。

**呼び替えの形**：5 クラスは `using static MVC_Sample.E2ETests.ListPageReturn;` を足し、写しの private メソッドを消す。ほかの補助の呼び出しは、**`page`（と必要なら `data`・`hook`）を先頭の引数に足す**。

**`Range` と `System.Range` の衝突（net10.0。ケース 1 の段 1 の申告）を確かめた**：net10.0 の一時の小さなプロジェクト（scratchpad。`using System;`・`using static <静的クラス>;`・`List<int> x = Range(ids, 3, 1);`）を組んで流した。**組み立ては成功（警告 0・エラー 0）で、実行も正しい値（`3,2,1`）を返した**。`Range(...)` を**呼び出す**文脈では、型 `System.Range` は呼び出せないので選ばれず、`using static` のメソッドが選ばれる。`ids.GetRange(0, 30)`（Scr の 2 か所）はメンバー呼び出しで別物。**したがって名前は変えず、呼び出しはそのまま**（`Range(ids, 41, 22)`）。**段 2 で、本物の 5 クラスの組み立てで衝突が出ないことをもう一度確かめる**（出たら `ListPageReturn.Range(` に完全修飾する）。

| 共通の補助（`internal static`） | シグネチャ | 本体（写しの和） |
| --- | --- | --- |
| `Range` | `List<int> Range(List<int> ids, int topI, int bottomI)` | A.1.1 のとおり |
| `ExpectListAsync` | `Task ExpectListAsync(IPage page, IList<int> ids)` | `Expect(page.Locator("#orderList tbody tr")).ToHaveCountAsync(ids.Count)` → 各行 `td` の 0 列目 `ToHaveTextAsync`（A.1.1） |
| `OpenLastPageAsync` | `Task OpenLastPageAsync(IPage page, string k, List<int> ids)` | A.1.2：`GotoAsync("/OrdTf")` → `#CustomerID` を k に（表示を待つ）→ `#btnMain1`・`#btnPageLast`（活性を待って押す）→「3 / 3 ページ」「全 41 件」→ `ExpectListAsync(page, [ids[0]])` |
| `OpenDetailFromLastPageAsync` | `Task OpenDetailFromLastPageAsync(IPage page, List<int> ids)` | A.1.4 |
| `ExpectLastPageReturnAsync`（主） | `Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, bool dialogClosed, Action afterDisplay, params MsgRow[] rows)` | A.1.3 の 3 つの和。**`dialogClosed`・`afterDisplay` は引数で選ぶ** |
| `ExpectLastPageReturnAsync`（`afterDisplay` なし） | `Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, bool dialogClosed, params MsgRow[] rows)` | 主に `afterDisplay: null` で委譲する薄い版 |
| `RouteDeleteAfterFirstPostAsync` | `Task RouteDeleteAfterFirstPostAsync(IPage page, HookGuard hook, int orderId, Action onFired)` | A.1.4。**`routed` は呼び出しごとのローカル変数**（`int routed = 0;`。ラムダが捕まえる）。**`onFired`（必須・省略不可）は、`TestData.DeleteOrder(orderId)` の後・`FulfillAsync` の前に呼ぶ**（今の `Interlocked.Exchange(ref hooked, 1)` の位置）。呼び出し元は `() => Interlocked.Exchange(ref hooked, 1)` を渡し、**`Assert.That(hooked, …)` は呼び出し元に残す**。クラスのフィールド `routed`・`hooked` は、直書き（1285〜1296）が使うので残す。この補助は 1 つの `page` に 1 回だけ呼ぶ（今の 2 か所もそう。`routed` は `SetUp` で 0 に戻り、この仕掛けの前に数える POST は無い）ので、フィールド版と同じ動き |
| `OpenSecondPageAsync`（**別のメソッド**。`ExpectLastPageReturnAsync` に混ぜない） | `Task OpenSecondPageAsync(IPage page, string k, List<int> ids)` | A.1.5：`GotoAsync("/OrdTf")` → `#CustomerID` を k に → `#btnMain1`・`#btnPageNext`（活性を待って押す）→「2 / 3 ページ」「全 45 件」→ `ExpectListAsync(page, Range(ids, 25, 6))`（今の本体のまま。45 件の 2 ページ目） |
| `ExpectKeptPageReturnAsync`（**別のメソッド**） | `Task ExpectKeptPageReturnAsync(IPage page, string k, List<int> ids, string check)` | A.1.5（今の本体のまま。**`data` は受けない**：今の本体は受注を足さない〔「復帰」は先頭行から詳細へ行って戻るだけ〕。`dialogClosed`・`rows`・`afterDisplay` の引数は無い：`#messageArea` は常に `ErrorRow(MsgNotFound)` の 1 行・ダイアログの確かめは今も無い）。`check` が `"前へ"`・`"復帰"` 以外なら `Assert.Fail`（主の補助とそろえる。今の呼び出しは 2 値） |

**どの引数の既定値も、確かめを黙って外さない**（`ExpectLastPageReturnAsync`）：
- `dialogClosed`（`#shipDialog` が `ToBeHidden`）：**既定値なし・必須**。Ship の呼び出しは `true`、Detail・Edit は `false`（今も確かめていない）。
- `rows`：`params` なので省略すると**空＝「`#messageArea` が空」を確かめる**（厳しい向き）。Edit の `notFoundRow = false` は「行なし」、`true` は `ErrorRow(MsgNotFound)`。Detail は常に `ErrorRow(MsgNotFound)`。
- `afterDisplay`：主の版では必須（`null` 可）。薄い版は「何も実行しない」＝今の Detail・Ship と同じ。実行する位置は今の Edit と同じ（`#pageNo` の確かめの直後・「前へ」「復帰」の分岐の前）。
- `onFired`（`RouteDeleteAfterFirstPostAsync`）：**必須**（省略すると `hooked` が立たず、2 つのケースの `Assert` が落ちる。黙って外れるのでなく、コンパイルが通らない）。
- `check`：`"前へ"` なら「前へ」、**それ以外は「復帰」**（今の 3 つの写しと同じ）。タイプミスの `check` が黙って「復帰」になるのを避けるため、`"前へ"`・`"復帰"` 以外は `Assert.Fail` する（今の呼び出しは全部 2 値。挙動は変わらない）。
- 受注の追加（「復帰」の仕込み）は、**呼び出し元の `data`（`TestData` の実体）に作らせる**（後片付けは `data` が登録している）。

**呼び替えの数**（目安）：`ExpectListAsync(` → `ExpectListAsync(page, `（Scr 41・Report 4・Detail 21・Edit 2 の呼び出し行。補助内の行〔`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` の中の 4 を含む〕は補助ごと移る）／`OpenLastPageAsync(`（Edit 6・Ship 9）／`ExpectLastPageReturnAsync(` の引数（Detail 2・Edit 6・Ship 9）／`OpenDetailFromLastPageAsync(`（Ship 6）／`RouteDeleteAfterFirstPostAsync(`（Ship 2）／`OpenSecondPageAsync(`・`ExpectKeptPageReturnAsync(`（Edit 各 1。`(page, k, ids)`・`(page, k, ids, check)`）。**Detail の `ClickOrderIdAsync`・`ExpectPageAsync`、Edit の `ListSearchAsync`、Ship の `ExpectDialogClosedAsync`・`ListSearchAsync` は表に無く、補助の外でも使うので残す**。

## A.3 呼び出し元ごとの、共通化の前と後の確かめ（減るものが無いことの表）

**結論：確かめが減る呼び出し元は無い。確かめが増える呼び出し元も無い**（`check` の引数の確かめを除く：今の呼び出しは全部 `"前へ"`・`"復帰"`）。下の表の「後」は、A.2 の呼び出しを置いたときの確かめ。

### A.3.1 `ExpectListAsync`・`Range`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfScreenTests` の呼び出し 41（`検索_*`・`並べ替え_*`・`ページ番号_*` など。`Range` 23。`ids.GetRange(0, 30)`・`AscRange`・`Enumerable.Range(1, 45)` を除く） | `#orderList tbody tr` の件数＝ids の件数・各行の 1 列目の文字＝ids[i] | 同じ（同じ Locator・同じ順の `Expect`） | 変わらない |
| `OrdTfReportScreenTests` の呼び出し 4（`帳票_*`・`戻る_*`。`Range` 4） | 同じ | 同じ | 変わらない |
| `OrdTfDetailScreenTests` の呼び出し 21（`詳細_*`・`一覧_*` など。`Range` 13。`RangeAsc` は別） | 同じ | 同じ | 変わらない |
| `OrdTfEditScreenTests` の呼び出し 2（`顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ`・`保存_編集で消されていたらERR_NOTFOUNDで一覧へ`。`Range` 2） | 同じ（Locator の名前が `ListRows`・`ListCell`。実体は同じ） | 同じ | 変わらない |
| **`OrdTfEditScreenTests` の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` の中の 4 つ（補助ごと共通のファイルへ移る）** | 同じ（`ListRows`・`ListCell` の私有版） | 同じ（共通の版。移した補助の中で `ExpectListAsync(page, Range(ids, 25, 6))` など） | 変わらない |
| `OrdTfShipScreenTests`（直の呼び出しは 0。補助内の 4 つは A.3.2・A.3.3 の補助が移る） | — | — | — |

### A.3.2 `OpenLastPageAsync`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfEditScreenTests` の 6 つ（`キャンセル_登録で…`・`顧客選択_ERR_NOTFOUND…`・`商品選択_ERR_NOTFOUND…`・`保存_ERR_NOTFOUND…`・`詳細の編集_ERR_NOTFOUND…`・`編集_読み込みのERR_NOTFOUND…`） | 一覧を K で検索 → `#btnPageLast` →「3 / 3 ページ」「全 41 件」・一覧 1 行 = `ids[0]` | 同じ | 変わらない |
| `OrdTfShipScreenTests` の 9 つ（`表示_*`・`確定_*`・`取消_*`・`閉じる_*` の NP） | 同じ | 同じ | 変わらない |

### A.3.3 `ExpectLastPageReturnAsync`（各呼び出し元は 2 ケース。「前へ」「復帰」とも）

| 呼び出し元 | 前に確かめていたこと（Expect の並び） | 後に確かめること（共通の補助への引数） | 増減 |
| --- | --- | --- | --- |
| `OrdTfDetailScreenTests` の 2 つ（`詳細_読み込みの…`・`削除_ERR_NOTFOUNDで…`） | `#orderList` 見える・`#orderId` 0 件・**`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行**・`#CustomerID`・「2 / 2 ページ」「全 40 件」・一覧・`#pageNo`・「前へ」：…／「復帰」：… | `dialogClosed: false`・`rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` なし。同じ並び（`#shipDialog` は確かめない＝今と同じ） | 変わらない |
| `OrdTfEditScreenTests` `キャンセル_登録で…` | 同じ並び・**`#messageArea` が空**・**`afterDisplay` = `Assert.That(dialogs, Is.Empty, "変更が無いので確認は出ない")`** | `dialogClosed: false`・`rows` なし（空）・`afterDisplay` = **同じ `Assert`**（呼び出し元のラムダ。位置も同じ） | 変わらない |
| 同 `顧客選択_ERR_NOTFOUND…`・`商品選択_ERR_NOTFOUND…`・`詳細の編集_ERR_NOTFOUND…`・`編集_読み込みのERR_NOTFOUND…` の 4 つ | 同じ並び・`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行（`notFoundRow = true`） | `dialogClosed: false`・`rows = [ErrorRow(MsgNotFound)]` | 変わらない |
| 同 `保存_ERR_NOTFOUND…` | 同じ並び・1 行・**`afterDisplay` = `Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(40))`** | `dialogClosed: false`・`rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` = **同じ `Assert`** | 変わらない |
| `OrdTfShipScreenTests` の NP-1〜NP-7（`表示_一覧から`・`表示_詳細から`・`確定_一覧から`・`確定_詳細から`・`取消_一覧から`・`取消_詳細から`・`閉じる_詳細の再読み込みの…`）の 7 つ | **`#shipDialog` が閉じている**・`#orderList` 見える・`#orderId` 0 件・**`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行**・（以下同じ並び） | **`dialogClosed: true`**・`rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` なし | 変わらない（`#shipDialog` の確かめを**引数で残す**） |
| 同 NP-8・NP-9（`確定_詳細の再読み込みの…完了の知らせも出す`・`取消_詳細の再読み込みの…`）の 2 つ | 同じ・`#messageArea` = `ErrorRow(MsgNotFound)` ＋ `InfoRow("受注 ID … の出荷情報を更新しました。" / "…を取り消しました。")` の 2 行 | `dialogClosed: true`・`rows = [ErrorRow, InfoRow]`（今と同じ 2 行） | 変わらない |

### A.3.4 `OpenDetailFromLastPageAsync`・`RouteDeleteAfterFirstPostAsync`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfShipScreenTests` の 6 つ（NP-2・4・6・7・8・9） | 先頭行のリンク → `#orderId` = `ids[0]` → `#btnShip` が活性 | 同じ | 変わらない |
| `OrdTfShipScreenTests` の NP-8・NP-9（2 つ） | 最初の POST だけ捕まえて、コミットの後に受注を消して成功を返す・**仕掛けが働いた印 `hooked` を立てる**・route の中の例外を `hook` に控え、`TearDown` で失敗にする。呼び出し元が `Assert.That(hooked, Is.EqualTo(1), …)` | 同じ（`routed` がローカルになるだけ。`onFired` が `hooked` を立てる。`hook`・`Assert.That(hooked, …)` は呼び出し元のまま） | 変わらない |

### A.3.5 `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`（共通の補助へ移す。中身は変えない）

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfEditScreenTests.詳細の編集_ERR_NOTFOUNDで保持したページが残っていたらそのページの一覧へ戻る`（呼び出し元 1 つ。2 ケース） | `OpenSecondPageAsync` と `ExpectKeptPageReturnAsync` の確かめ（A.1.5） | **同じ**（補助を `ListPageReturn.cs` へ移し、`(page, k, ids)`・`(page, k, ids, check)` の呼び出しにするだけ。中身は変えない） | 変わらない |

**確かめが増える呼び出し元：無し**。したがって「増えた期待 → それを落とす壊し方」は無い。**減る形：無し**。したがって共通化をやめる案・`Expectation-Change:`（確かめを減らす理由）は無い。

## A.4 段 2 の確かめ：共通の補助が読む先が正しいこと（Red の段。既存の画面で確かめる）

「テストの補助（窓・要素の探し方）を変えたら、変えた補助で読む先が正しいこと（同じ名前の要素が別の窓にあっても取り違えない）を、Red の段で既存の画面を使って確かめる」を、次のとおり当てる。**共通の補助にわざと違う値を渡して（一時の変更）、意図した行で落ちること**を、**呼び出し元のクラスごとに**確かめる。ケース 1・3 で分かったことを使う：**遷移の途中で `ToHaveCountAsync(0)`・`ToBeHiddenAsync` が一瞬満たされて空振りする形を避け、読む先が確かに在る安定した状態で補助を呼ぶ**（V-10・V-12）。ケース 2 に別のウィンドウは無いが、取り違えうるのは、(a) 一覧の `#orderId`（0 件のはず）と詳細の `#orderId`、(b) 一覧の `#messageArea` と詳細・ダイアログの同名の領域、(c) 一覧の `#pageInfo`・`#totalCount`・`#pageNo`、(d) `#shipDialog` が閉じていること（(a) は V-12、(d) は V-10 で確かめる）。落ちた行・`But was:` は A.7 に写す。

| # | 確かめること | 一時の変更（呼び出し元・渡す値） | 落ちるはずの行・値 | 走らせる範囲 |
| --- | --- | --- | --- | --- |
| V-1 | `ExpectListAsync`（Scr）が一覧の件数を読む | `OrdTfScreenTests.検索_すべての条件の指定` の最初の呼び出し（`new[] { hit }`）を `new[] { hit, hit }` に | `Rows` の件数：`expected count '2'／But was: '1'` | Scr の 1 ケース |
| V-2 | 同（Report） | `OrdTfReportScreenTests.戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される` の最初の `Range(ids, 5, 1)` に 1 件足す | `expected count '6'／But was: '5'` | Report の 1 ケース |
| V-3 | 同（Detail）。**1 列目のセルを読んでいること** | `OrdTfDetailScreenTests.詳細_存在しない受注は一覧へ戻りエラーを表示する` の最初の呼び出しで、先頭 2 件を入れ替える | `Cell(0, 0)` の文字：`expected text '<ids[3]>'／But was: '<ids[4]>'` | Detail の 1 ケース |
| V-4 | 同（Edit。`ListRows`/`ListCell` → 共通では `page.Locator` 直） | `OrdTfEditScreenTests.顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ` の `Range(ids, 5, 1)` → `Range(ids, 5, 2)` | `expected count '4'／But was: '5'` | Edit の 1 ケース |
| V-5 | **移した補助（`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`）が、渡した `page` の一覧を正しく読む** | `OrdTfEditScreenTests.詳細の編集_ERR_NOTFOUNDで保持したページが残っていたらそのページの一覧へ戻る` で、共通の補助の `ExpectKeptPageReturnAsync` の最初の `Range(ids, 24, 5)` を `Range(ids, 24, 6)` に（件数が 1 件少ない）。**別の run**：共通の補助の `OpenSecondPageAsync` の `全 45 件` を `全 46 件` に | 共通の `ExpectListAsync` の件数：`expected count 19／But was: 20`（`#pageInfo`・`#totalCount` の行は通ってから）。別の run は `OpenSecondPageAsync` の `#totalCount`：`expected text '全 46 件'／But was: '全 45 件'` | Edit の 1 テストを 2 回（**実測：「前へ」「復帰」の 2 ケースとも落ちる**。`check` の分岐の前の確かめなので。A.7） |
| V-6 | `OpenLastPageAsync` が**一覧の `#totalCount`** を読む（Edit・Ship） | 共通の補助の `全 41 件` → `全 42 件` | `#totalCount`：`expected text '全 42 件'／But was: '全 41 件'`。Edit `編集_読み込みのERR_NOTFOUND…`（2）・Ship `表示_一覧からERR_NOTFOUND…`（2）。**呼び出し元ごとに別の run** | Edit 1・Ship 1 |
| V-7 | 同 **`#pageInfo`** | `3 / 3 ページ` → `2 / 3 ページ` | `#pageInfo`：`expected text '2 / 3 ページ'／But was: '3 / 3 ページ'`。同じ 4 ケース | Edit 1・Ship 1 |
| V-8 | `ExpectLastPageReturnAsync` が一覧の `#messageArea` の行を読む | Detail `詳細_読み込みの…`・Edit `顧客選択_ERR_NOTFOUND…`：`rows` を空にする。Ship `表示_一覧から…`：`rows` を `InfoRow("x")` にする | Detail・Edit：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。Ship：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（Error から判定する） | Detail・Edit・Ship 各 1（2 ケース） |
| V-9 | 同 `#CustomerID`（一覧の入力欄）・一覧の行 | Ship `確定_一覧から…` の補助への `k` を `k + "x"`。Ship `確定_詳細から…` の補助への `ids` を反転した別のリストに | `#CustomerID`：`expected to have value '<k>x'／But was: '<k>'`。一覧の 1 列目の文字が違う | Ship 1（`確定_一覧から…`・`確定_詳細から…` の各 2 ケース。1 回の組み立て・1 回の流し） |
| V-10 | **`afterDisplay` が呼ばれ、位置が `#pageNo` の後**（Edit だけ）。**`dialogClosed: true` が `#shipDialog` を読んで確かめ、`false` では確かめが外れる**（安定した状態で） | Edit `保存_ERR_NOTFOUND…` の `Is.EqualTo(40)` → `Is.EqualTo(41)`・`キャンセル_登録で…` の `Is.Empty` → `Is.Not.Empty`（4 ケース）。**別の run**：Ship `確定_詳細から…` の `ToBeVisibleAsync`（`#shipDialog`）の直後に一時の行 `ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound))`（(1)）と `false`（(2)） | `Expected: 41／But was: 40`・`Expected: not <empty>／But was: <empty>`（`afterDisplay` の `Assert`。`#pageNo` まで通ってから落ちる）。(1) `#shipDialog` の `ToBeHiddenAsync`（`unexpected value "visible"`）。(2) 次の `#orderList` の `ToBeVisibleAsync`（詳細の画面のまま）に移る | Edit 1（4 ケース）・Ship 2 回（各 2 ケース） |
| V-11 | `RouteDeleteAfterFirstPostAsync` が**渡した受注 ID** で動き、**`onFired` が `hooked` を立てる** | (1) Ship `確定_詳細の再読み込みの…完了の知らせも出す` の `ids[0]` → `ids[1]`（`ids[0]` が消えず、詳細に残る）。(2) 別の run：同じケースの `onFired` を `() => { }`（印を立てない）に | (1) 補助の `#orderList` が見える（`ToBeVisibleAsync`。詳細に一覧は無い。5 秒）。(2) 補助の後の `Assert.That(hooked, Is.EqualTo(1), "仕掛けが働いていない…")`：`Expected: 1／But was: 0`（**`Assert` が呼び出し元に残っていること**と、`onFired` が配線されていることを示す） | Ship 各 1（2 ケース） |
| V-12 | **`#orderId` が 0 件**（一覧の `#orderId` と詳細の同名の要素の取り違え。空振りしていないこと） | Ship `表示_詳細から…` の `OpenDetailFromLastPageAsync` の直後（**詳細が開いて安定した状態**）に一時の行 `ExpectLastPageReturnAsync(page, data, k, ids, check, false, ErrorRow(MsgNotFound))`。**この run だけ**共通の補助の先頭の `#orderList` が見える行を一時に外す | `#orderId` の `ToHaveCountAsync(0)`：`expected count '0'／But was: '1'`（5 秒） | Ship 1（2 ケース） |
| V-13 | `RouteDeleteAfterFirstPostAsync` の仕掛けの中の例外が `hook` に控えられ、`TearDown` で失敗にする | 共通の補助の `route.FetchAsync` の直後に `throw new InvalidOperationException("v-13");`。Ship `確定_詳細の再読み込みの…` の 2 ケース | **2 つの失敗が並ぶ**：(1) 本体：受注が消えず詳細に残るので、補助の `#orderList` が見える（5 秒）で落ちる。(2) `TearDown`：`仕掛け（確定・取消の route）の中で例外が起きた：…v-13`（共通の補助が渡された `hook` を使っていること） | Ship 1（2 ケース） |

- **確かめの順**：一時の変更は、(1) V-1〜V-4・V-5・V-8〜V-10 の前半（呼び出し側の値の変更。1 回の組み立てで全部入れてよい。run はクラスごと）、(2) V-6・V-7（共通の補助の定数。1 つずつ変えて組み直す）、(3) V-10 の後半（呼び出し側の一時の行。`true`・`false` の 2 回）、(4) V-11（1）・（2）（呼び出し側の値。別の組み立て）、(5) V-12（一時の行＋共通の補助の `#orderList` の行。組み直す）、(6) V-13（共通の補助の `throw`。組み直す）。**戻した後は、戻したファイルの更新時刻を今にして組み直し、各クラスの該当のケースが通ること**を確かめる。壊す前後で `md5` を取る。組み立ての終了コードとエラーの数を読んでから流す。
- **これらは壊す確かめでなく「読む先の確かめ」**。

## A.5 段 2 で流すクラスと、流しの分け方・長さの見積もり

**補助を使う全クラス**（`MVC_Sample_Core\MVC_Sample.E2ETests` の E2E は 5 クラスで全部）：`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`。**全件に近い（この 5 クラスで E2E の全件）。全件の流しは、レビュー役の最後の 1 回だけ**。実装役が流すのは、この 5 クラスを分けて（クラスごとに別のコマンド）。B層のテスト（`MVC_Sample_Core\MVC_Sample.Tests`）は流さない（B層を変えない）。

**件数**（`dotnet test --no-build --list-tests --filter "FullyQualifiedName~.<クラス>."` で数えた。2026-12-20。`verify` の `7c1aa3f`。DLL が最新かは段 2 の組み立てで数え直す）：Scr 115・Report 22・Detail 41・Edit 115・Ship 79。**合計 372**（`--list-tests` の全体 372 と一致）。

**1 件あたりの時間**：40 回目のケース 2 の全件の流し（E2E 372 件＋B層 382 件）が約 30 分 11 秒 → E2E は **1 件約 4.8 秒**として見積もる。**1 回 2 分ほど＝約 25 件**。

**分け方**（クラスごとに別のコマンド。テストの名前の「最初の `_` の前」で分ける。**`Name~` は部分一致なので、各回の件数を `--list-tests --filter` で数え、分けた回の合計がクラスの件数と一致することを確かめてから流す**。重なる・漏れるなら、`Name!~` で除く書き方に直す。最後の回は、ほかの回の `Name!~` の積にして漏れを防ぐ。**`編集_` は `詳細の編集_` の中にも当たる**ので、Edit の回 11 は両方を含む）：

| 回 | クラス | 絞り（予定。件数は段 2 で数え直す） | 件数の見込み | 長さの見込み |
| --- | --- | --- | --- | --- |
| 1 | Scr | `ページ番号_`（28） | 28 | 約 2 分 15 秒 |
| 2 | Scr | `検索_`（25） | 25 | 約 2 分 |
| 3 | Scr | `並べ替え_`（21）＋`初期表示_`（3）＋`一覧_`（1） | 25 | 約 2 分 |
| 4 | Scr | `送信_`（10）＋`メッセージ_`（10）＋`ページ切替_`（6） | 26 | 約 2 分 5 秒 |
| 5 | Scr | 上以外（`クリア_`7・`ページ移動_`4） | 11 | 約 55 秒 |
| 6 | Report | 全部 | 22 | 約 1 分 45 秒 |
| 7 | Detail | `削除_`（16）＋`次の操作_`（4） | 20 | 約 1 分 35 秒 |
| 8 | Detail | 上以外（`詳細_`12・`一覧_`6・`クリア_`2・`新規登録_`1） | 21 | 約 1 分 40 秒 |
| 9 | Edit | `保存_` の前半（`保存_` 32 のうち、`Name~保存_E`・`保存_他`・`保存_出`・`保存_受`・`保存_完`・`保存_形`・`保存_成` の 15。**段 2 で数えて決めた**） | 15 | 約 1 分 15 秒 |
| 10 | Edit | `保存_` の後半（`保存_` で、上の 7 つを `Name!~` で除いた 17。**段 2 で数えて決めた**） | 17 | 約 1 分 20 秒 |
| 11 | Edit | `編集_`（`詳細の編集_` を含む。26）（`保存_` を除く） | 26 | 約 2 分 5 秒 |
| 12 | Edit | `キャンセル_`（16）＋`顧客選択_`（10）（`保存_` を除く） | 26 | 約 2 分 5 秒 |
| 13 | Edit | `商品選択_`（9）＋`在庫超過_`（6）＋`送料_`（5）（`保存_` を除く） | 20 | 約 1 分 35 秒 |
| 14 | Edit | 上以外（`明細の再計算_`4・`警告_`2・`登録_`2・`明細行削除_`2・`明細行追加_`1） | 11 | 約 55 秒 |
| 15 | Ship | `確定_` の前半（`確定_` 26 のうち約 13。名前の途中の語で分ける） | 約 13 | 約 1 分 5 秒 |
| 16 | Ship | `確定_` の後半（約 13） | 約 13 | 約 1 分 5 秒 |
| 17 | Ship | `取消_`（13）＋`出荷_`（2）＋`一覧_`（4）＋`詳細_`（3）（`Name!~確定_`） | 22 | 約 1 分 45 秒 |
| 18 | Ship | `閉じる_`（16）（`Name!~確定_`） | 16 | 約 1 分 15 秒 |
| 19 | Ship | `表示_`（15）（`確定_`・`取消_`・`閉じる_` を除く） | 15 | 約 1 分 15 秒 |

合計 19 回・約 30 分（件数の合計 372 が `--list-tests` の全体と一致）。**2 分を大きく超える回が出たら、その場で分け直して記録する**。各回の前に、起動の前の確かめ（テストのプロセスの残り・外の E2E・物理メモリの空き 2 GB 以上）を**流しと別のコマンド（別のメッセージ）**で行って結果を読み、各回の後に、外の E2E のプロセスの起動時刻（`CreationDate`）を流しの範囲と比べる（途中に始まっていたら、その回は無効）。テストのデータは、始めと終わりに `scripts/db-counts.ps1`（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。

**消した写しが残っていないことの確かめ（呼び替えの前後で件数を取る）**：同名の private が残ると、`using static` より先に選ばれ、共通の補助を通らずに全部通ってしまう。5 クラスで `grep -cE "private .*\b(Range|ExpectListAsync|OpenLastPageAsync|ExpectLastPageReturnAsync|OpenDetailFromLastPageAsync|RouteDeleteAfterFirstPostAsync|OpenSecondPageAsync|ExpectKeptPageReturnAsync)\(" MVC_Sample_Core/MVC_Sample.E2ETests/OrdTf*ScreenTests.cs`（**パスはスラッシュ**。Git Bash ではクォートしない `\` が消える。Grep の道具を使うなら、パスを `MVC_Sample_Core\MVC_Sample.E2ETests`・glob を `OrdTf*ScreenTests.cs` にして同じ式を流す）。**呼び替えの前の件数**（2026-12-20 に取った。式が効いている＝0 件でない）：Scr 2・Report 2・Detail 3・Edit **6**（`Range`・`ExpectListAsync`・`OpenLastPageAsync`・`ExpectLastPageReturnAsync` の 4 つ＋`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`）・Ship 6（合計 19）。**呼び替えの後は 0 件であること**を確かめ、前後を A.7 に並べて書く（段 2 で、呼び替えの前にもう一度同じ式で取り直して書く）。除くのは名前を挙げたものだけ：`RangeAsc`（Detail。式に当たらない）・`ExpectPageAsync`・`ClickOrderIdAsync`（式に入っていない）。旧形の呼び出し（`page` の無い `ExpectListAsync(ids)`・`OpenLastPageAsync(k, ids)`・`OpenSecondPageAsync(k, ids)`・`ExpectKeptPageReturnAsync(k, ids, check)` など）が 0 件であることも `grep` で確かめる。

**A.4 の読む先の確かめの流しの分け方と長さの見積もり**（値で落ちる形は 1 ケース約 8〜10 秒＋起動。MVC は `Expect` の既定の待ちが 5 秒で、時間切れの形も約 10 秒。ケース 3 のような 60 秒の待ちは無い）：

| 回 | 内容 | 落ちるケース数 | 長さの見込み |
| --- | --- | --- | --- |
| a | V-1（Scr）1 件 | 1 | 約 30 秒 |
| b | V-2（Report）1 件 | 1 | 約 30 秒 |
| c | V-3・V-8（Detail）：1＋2 件 | 3 | 約 50 秒 |
| d | V-4・V-5・V-8・V-10 前半（Edit）：1＋1＋2＋4 件 | 8 | 約 1 分 40 秒 |
| e | V-8・V-9（Ship）：2＋2＋2 件 | 6 | 約 1 分 20 秒 |
| f | V-6（共通の補助の `全 42 件`）：Edit 2 件・Ship 2 件（クラスごとに 1 回） | 4（2 回） | 各約 40 秒 |
| g | V-7（`2 / 3 ページ`）：同じ | 4（2 回） | 各約 40 秒 |
| h | V-10 後半（Ship `確定_詳細から…` の一時の行。`true`・`false`） | 4（2 回） | 各約 40 秒 |
| i | V-11（1）・V-11（2）（Ship の呼び出し側の値。別の組み立て） | 4（2 回） | 各約 40 秒 |
| j | V-12（Ship 2 件。共通の補助の `#orderList` の行を外す） | 2 | 約 50 秒 |
| k | V-13（Ship 2 件） | 2 | 約 50 秒 |

合計 約 15 回・各 2 分未満。

## A.6 範囲外で見つけたもの（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）

**O-1・O-6 以外の E2E の不足は、A の比較の中で読んだ範囲では見つからなかった**（A で読んだのは補助の本体と、それを呼ぶ周りだけ。道の洗い出しは B の段 1）。

**範囲の表に無い補助の写し**（共通にしない。ケース 2 で見つけたもの）：

| 見つけたもの | どこに | 備考 |
| --- | --- | --- |
| `ExpectPageAsync(string pageInfo, string totalCount)` | Report:116・Detail:131。Edit・Ship は直書き（同じ 2 つの `Expect`） | Scr に同名は無い（ケース 1・3 の Scr には別物の `ExpectPageAsync(List<int> order, int p, int pages)` があるが、ケース 2 には無いことを `grep` で確かめた） |
| `ClickOrderIdAsync(int row)` | Report:102・Detail:117（Scr・Edit・Ship は直書き） | 手順は同じ（1 行目の `<a>` が見えるのを待って押す） |
| `OpenListAsync`・`OpenAndSearchAsync`・`ListSearchAsync` | Report・Detail・Scr／Edit・Ship | 同じ手順（`GotoAsync("/OrdTf")` → 顧客を選ぶ → 検索） |
| `SelectAsync`・`ClickAsync`・`Loc`・`Rows`/`ListRows`・`Cell`/`ListCell`・`MsgNotFound` の定数・`NumRe`（Edit・Ship） | 全クラス | A.1.6。クラスごとの基本の部品。共通のファイルに出すかは別の回 |
| 出荷の route の仕掛けの直書き | `OrdTfShipScreenTests` の 1285〜1296 付近（`RouteDeleteAfterFirstPostAsync` とほぼ同じ本体。削除する受注 ID だけ `e.O`。`hooked` も立てる） | 共通の補助を呼べる形。**表の補助でない（既存のケースの本体）ので触らない** |
| `RangeAsc` | Detail だけ（写しではない） | 共通にするほどの写しがない |
| Detail の「最後のページを開く」の直書き（`OpenAndSearchAsync` → `ClickAsync("#btnPageLast")` → `ExpectPageAsync("3 / 3 ページ", "全 41 件")` → `ExpectListAsync([ids[0]])`） | Detail の複数箇所（例 1134 付近） | `OpenLastPageAsync` と近いが、**一覧の確かめの形が違う**ので置き換えない（別の回） |

**仕様の決定の候補：0 件**。

## A.7 段 2 の記録（2026-12-20。実測。`verify` の `b4bf95b` から）

### A.7.1 作ったもの・消したもの

- **新規**：`MVC_Sample_Core\MVC_Sample.E2ETests\ListPageReturn.cs`（UTF-8 BOM・ファイルヘッダ・`internal static class ListPageReturn`・A.2 の 9 メソッド：`Range`・`ExpectListAsync`・`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`（2 版）・`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`・`RouteDeleteAfterFirstPostAsync`）。private の部品は `ClickAsync`・`ListSearchAsync`・`ClickFirstRowLinkAsync`・`MsgNotFound`（下の A.7.6 の差）。
- **変更**（5 クラス）：`using static MVC_Sample.E2ETests.ListPageReturn;` を足し、写しの private を消した（Scr：`ExpectListAsync`・`Range`／Report：同／Detail：`ExpectListAsync`・`Range`・`ExpectLastPageReturnAsync`／Edit：`ExpectListAsync`・`Range`・`OpenLastPageAsync`・`ExpectLastPageReturnAsync`・`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`／Ship：`Range`・`ExpectListAsync`・`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`・`RouteDeleteAfterFirstPostAsync`）。呼び出しは `page`（と `data`・`hook`）を先頭の引数に足した。`git diff --numstat`（追加／削除）：Scr 42／56・Report 5／19・Detail 24／73・Edit 17／133・Ship 28／134、合計 追加 116／削除 415。**追加の中身は、呼び替えの行（`await ExpectListAsync(page, …)` など、引数に `page`（と `data`・`hook`）を足しただけの行）と、`using static` の 5 行、Ship の見出しの注釈 1 行の書き換え**。削除のうち `Expect(` を含む行は 64（写しの定義の中の確かめの行。`ListPageReturn.cs` に移った。呼び出し元の確かめは A.3 のとおり減らしていない）。
- **呼び替えの数**（A.2 の目安と突き合わせた）：`await ExpectListAsync(page, ` は Scr 41・Report 4・Detail 21・Edit 2（A.2 の 41・4・21・2 と一致）。`ExpectLastPageReturnAsync` は Detail 2・Edit 6・Ship 9（A.1 の表と一致）。`OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` は Edit 各 1。`RouteDeleteAfterFirstPostAsync` は Ship 2（`() => Interlocked.Exchange(ref hooked, 1)` を渡し、`Assert.That(hooked, …)` の 2 行は呼び出し元に残した）。

### A.7.2 消した写しが残っていないことの確かめ（grep の件数）

`grep -cE "private .*\b(Range|ExpectListAsync|OpenLastPageAsync|ExpectLastPageReturnAsync|OpenDetailFromLastPageAsync|RouteDeleteAfterFirstPostAsync|OpenSecondPageAsync|ExpectKeptPageReturnAsync)\(" MVC_Sample_Core/MVC_Sample.E2ETests/OrdTf*ScreenTests.cs`（スラッシュのパス。同じ式）。

| クラス | 前（呼び替えの前） | 後 |
| --- | --- | --- |
| OrdTfScreenTests | 2 | 0 |
| OrdTfReportScreenTests | 2 | 0 |
| OrdTfDetailScreenTests | 3 | 0 |
| OrdTfEditScreenTests | 6 | 0 |
| OrdTfShipScreenTests | 6 | 0 |
| 合計 | **19**（A.5 の見込みと一致） | **0** |

### A.7.3 組み立て

- 呼び替えの後：`dotnet build MVC_Sample.E2ETests.csproj`：**終了コード 0・エラー 0・警告 12**（`CS0612` の `NoWaitAfter` が古い形式、だけ。既存の警告で、新しい警告は無い）。
- **`Range` と `System.Range` の衝突：本物の 5 クラスの組み立てで出なかった**（エラー 0。`Range(ids, 41, 22)` はそのまま通り、名前の付け替え・完全修飾は不要）。
- `--list-tests` の合計：372（A.5 の見積もりと一致）。

### A.7.4 全件の流し（A.5 の 19 回。**全回で失敗 0・揺れ 0**）

| 回 | クラス・絞り | 件数 | 結果 | 時間（test 時間／壁時計） |
| --- | --- | --- | --- | --- |
| 1 | Scr `ページ番号_` | 28 | 合格 28 | 1 m 44 s／02:38:30〜02:40:38（**2 分を少し超えた**） |
| 2 | Scr `検索_` | 25 | 合格 25 | 1 m 37 s |
| 3 | Scr `並べ替え_`・`初期表示_`・`一覧_` | 25 | 合格 25 | 1 m 24 s |
| 4 | Scr `送信_`・`メッセージ_`・`ページ切替_` | 26 | 合格 26 | 2 m／02:44:37〜02:46:51（**2 分ちょうど。壁時計は 2 分 14 秒**） |
| 5 | Scr 上以外（`Name!~` の積） | 11 | 合格 11 | 53 s |
| 6 | Report 全部 | 22 | 合格 22 | 47 s |
| 7 | Detail `削除_`・`次の操作_` | 20 | 合格 20 | 1 m 25 s |
| 8 | Detail 上以外 | 21 | 合格 21 | 59 s |
| 9 | Edit `保存_` 前半（`保存_E`・`他`・`出`・`受`・`完`・`形`・`成`） | 15 | 合格 15 | 1 m 6 s |
| 10 | Edit `保存_` 後半（上の 7 つを `Name!~` で除く） | 17 | 合格 17 | 1 m 1 s |
| 11 | Edit `編集_`（`保存_` を除く。`詳細の編集_` を含む） | 26 | 合格 26 | 1 m 19 s |
| 12 | Edit `キャンセル_`・`顧客選択_`（`保存_` を除く） | 26 | 合格 26 | 1 m 25 s |
| 13 | Edit `商品選択_`・`在庫超過_`・`送料_`（`保存_` を除く） | 20 | 合格 20 | 47 s |
| 14 | Edit 上以外 | 11 | 合格 11 | 30 s |
| 15 | Ship `確定_` 前半（`確定_一覧`・`他`・`出`・`取`・`在`・`成`・`未`） | 13 | 合格 13 | 44 s |
| 16 | Ship `確定_` 後半（上を `Name!~` で除く） | 13 | 合格 13 | 51 s |
| 17 | Ship `取消_`・`出荷_`・`一覧_`・`詳細_`（`Name!~確定_`） | 22 | 合格 22 | 1 m 39 s |
| 18 | Ship `閉じる_`（`Name!~確定_`） | 16 | 合格 16 | 51 s |
| 19 | Ship `表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 15 | 合格 15 | 52 s |
| 合計 | | **372** | **合格 372・失敗 0** | 合計 約 22 分（test 時間の和。`--list-tests` の全体 372 と件数が一致） |

- 各回の件数は、流す前に `--list-tests --filter` で数え、回の合計がクラスの件数（Scr 115・Report 22・Detail 41・Edit 115・Ship 79）と一致することを確かめた（Ship の `Name!~` の積は 0 件）。
- 各回の前に、起動の前の確かめ（テストのプロセス・Chrome・Node の残り無し、`CommandLine` に `E2ETests` を含む `dotnet`・`testhost` の無し、物理メモリの空き 7.5〜8.1 GB）を別のコマンドで行い、結果を読んでから流した。**外の E2E は一度も見えなかった**（1 回目の後に、流しの `bash` と確かめの `powershell` の自分のプロセスが `E2ETests` を含む `CommandLine` で見えたが、起動時刻が流しの始まり・終わりと同じで、外の E2E ではない）。
- `scripts/db-counts.ps1`：始め・終わりとも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値と同じ。残りなし）。

### A.7.5 A.4 の読む先の確かめ（V-1〜V-13）：一時の変更と落ちた値

**どの確かめも、一時の変更を入れて組み立て（終了コード 0・エラー 0）、意図した行で落ちたことを読んだ。** 落ちた行は `ListPageReturn.cs`（H）・各クラス（C）の行番号（`line N`）。H の行は、変更を入れたファイルでの行。

| # | 一時の変更 | 落ちたケース | 落ちた値（実測） | 落ちた行 |
| --- | --- | --- | --- | --- |
| V-1 | Scr `検索_すべての条件の指定` の `new[] { hit }` → `new[] { hit, hit }` | 1 | `Locator expected to have count '2'／But was: '1'` | H:52（`ExpectListAsync` の行数）／C:257 |
| V-2 | Report `戻る_帳票から戻った…` の最初の `Range(ids, 5, 1)` に `ids[0]` を 1 件足す | 1 | `expected to have count '6'／But was: '5'` | H:52／Report:546 |
| V-3 | Detail `詳細_存在しない受注は…` の最初の呼び出しで先頭 2 件を入れ替える | 1 | `Locator expected to have text '261538'／But was: '261539'`（**1 列目のセルを読んでいる**） | H:54／Detail:331 |
| V-4 | Edit `顧客選択_他の利用者が消した顧客は…` の `Range(ids, 5, 1)` → `Range(ids, 5, 2)` | 1 | `expected to have count '4'／But was: '5'` | H:52／Edit:419 |
| V-5(1) | 共通の `ExpectKeptPageReturnAsync` の最初の `Range(ids, 24, 5)` → `(24, 6)` | **2（前へ・復帰）** | `expected to have count '19'／But was: '20'` | H:52／H:177（`ExpectKeptPageReturnAsync`）／Edit:2767 |
| V-5(2) | 共通の `OpenSecondPageAsync` の `全 45 件` → `全 46 件`（別の run） | **2** | `expected to have text '全 46 件'／But was: '全 45 件'` | H:160／Edit:2767 |
| V-6 | 共通の `OpenLastPageAsync` の `全 41 件` → `全 42 件`（Edit・Ship で別の run） | 各 2 | `expected to have text '全 42 件'／But was: '全 41 件'` | H:86／Edit:2719・Ship:1492 |
| V-7 | 同 `3 / 3 ページ` → `2 / 3 ページ`（Edit・Ship で別の run） | 各 2 | `expected to have text '2 / 3 ページ'／But was: '3 / 3 ページ'` | H:85／Edit:2719・Ship:1492 |
| V-8 | Detail `詳細_読み込みの…`・Edit `顧客選択_ERR_NOTFOUND…` の `rows` を空に。Ship `表示_一覧から…` の `rows` を `InfoRow("x")` に | Detail 2・Edit 2・Ship 2 | Detail・Edit：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`。Ship：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（A.4 の予定どおり） | MessageRows.cs:73（`ExpectRowsAsync`） |
| V-9 | Ship `確定_一覧から…` の `k` → `k + "x"`。`確定_詳細から…` の `ids` → `Enumerable.Reverse(ids).ToList()` | 各 2 | `#CustomerID`：`expected to have value 'OEGOBx'／But was: 'OEGOB'`（復帰は `GZWXVx`／`GZWXV`）。一覧：`expected to have text '262106'／But was: '262104'`（復帰は `262147`／`262145`） | H:54（一覧） |
| V-10(a) | Edit `保存_ERR_NOTFOUND…` の `Is.EqualTo(40)` → `41`、`キャンセル_登録で…` の `Is.Empty` → `Is.Not.Empty` | 各 2 | `Expected: 41／But was: 40`、`Expected: not <empty>／But was: <empty>`（`afterDisplay` の `Assert`。`ExpectLastPageReturnAsync` の中から呼ばれ、`#pageNo` の確かめの後） | Edit の `Assert` の行（ラムダ）／H の `ExpectLastPageReturnAsync` |
| V-10(1) | Ship `確定_詳細から…` の `#shipDialog` の `ToBeVisibleAsync` の直後に一時の行 `ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound))` | 2 | `Locator expected to be hidden／unexpected value "visible"` | H:119／Ship:1547 |
| V-10(2) | 同じ一時の行を `false` に（別の run） | 2 | `Locator expected to be visible`（次の `#orderList` の `ToBeVisibleAsync`。詳細の画面のまま） | H:120／Ship:1547 |
| V-11(1) | Ship `確定_詳細の再読み込みの…` の `ids[0]` → `ids[1]` | 2 | `Locator expected to be visible`（`#orderList`。`ids[0]` が消えず詳細に残る） | H:120／Ship:1630 |
| V-11(2) | 同じケースの `onFired` → `() => { }`（別の run） | 2 | `仕掛けが働いていない（最初の POST が確定でない）／Expected: 1／But was: 0`（呼び出し元に `Assert.That(hooked, …)` が残り、`onFired` が配線されている） | Ship:1632 |
| V-12 | Ship `表示_詳細から…` の `OpenDetailFromLastPageAsync` の直後（詳細が開いた状態）に一時の行 `ExpectLastPageReturnAsync(page, data, k, ids, check, false, ErrorRow(MsgNotFound))`。この run だけ補助の `#orderList` の `ToBeVisibleAsync` を外す | 2 | `Locator expected to have count '0'／But was: '1'`（**「But was: 1」で落ちた**） | H:121／Ship:1510 |
| V-13 | 補助の `route.FetchAsync` の直後に `throw new InvalidOperationException("v-13");`（警告 13：到達できないコード） | 2 | **2 つの失敗が並ぶ**：(1) `Locator expected to be visible`（`#orderList`。受注が消えず詳細に残る）、(2) `TearDown`：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: v-13`（共通の補助が渡された `hook` を使っている） | (1) H:120／Ship:1630。(2) H:217（`catch (Exception ex)` の `hook.RecordAsync`）／Ship:87（`TearDown`） |

**A.4 の予定との差**：(1) **V-5 は「前へ」だけでなく「復帰」の 2 ケースとも落ちた**（確かめが `check` の分岐の前にあるため。A.4 の表を直した）。(2) 一時の変更は、A.4 の確かめの順の (1) をクラスごとに 1 回の組み立てにまとめ、V-1 は落ちた行の取り逃しで 2 回流した（初回は行番号の出力を取っていなかった）。(3) V-11・V-12・V-13 以外は A.4 の予定の値・行どおり。

**戻した後**：一時の変更を戻す手順は、各回の後に「退避した写しを戻す→更新時刻を今にする→`md5sum` が壊す前と同じ→組み立て（終了コード 0・エラー 0）」。**最後の戻しの後**（03:31:53）：6 ファイル（5 クラスと `ListPageReturn.cs`）の `md5` が壊す前と**同一**（`md5sum … | diff` で差なし）、一時の行の印（`V-1x temp`・`v-13`）は 0 件。組み立て：終了コード 0・エラー 0・警告 12。**戻した後の流し**（触れたケースを全部。Scr＋Report 2 件・Detail 3 件・Edit 11 件・Ship 10 件の 4 回）：**全部合格**（2・3・11・10 件）。

### A.7.6 逸脱・実測した事実

- **`MsgNotFound`**：A.2 は共通の補助が定数を持たないとしたが、`ExpectKeptPageReturnAsync` の中身（今の本体）が `ErrorRow(MsgNotFound)` を使う。シグネチャ `(page, k, ids, check)` を変えないため、`ListPageReturn` に **private const の同じ文言**（`対象のデータは存在しません。`）を持たせた。呼び出し元の 4 クラスの private const はそのまま（残り）。
- **A.5 の `保存_` 前半・後半**：見込み「約 16」ずつを、名前で分けて 15・17 にした（A.7.4）。
- **改行コード**：5 クラスと `ListPageReturn.cs` は、PowerShell で `ReadAllBytes` して `0x0D 0x0A` と単独の `0x0A` を数えた。**すべて LF のみ（CRLF=0）**で、BOM あり。件数（LF）：Scr 2063・Report 632・Detail 1168・Edit 2778・Ship 1659・ListPageReturn 234。`git ls-files --eol` は 5 クラスとも `i/lf w/lf`。統一は行っていない（実測のみ）。
- 制御文字（`\x00-\x08` など）：`ListPageReturn.cs` に 0 件。
- **起動の前の確かめの抜け 1 回**：V-2 の 1 回（03:10 台）は、直前の V-1 の流しの直後に、確かめのメッセージを置かずに流した（流しの補助スクリプトの行番号の出力を直す作業の中で、`awk` の出力の確かめと同じコマンドで流した）。結果（落ちた値）は他の回と同じ形で、外の E2E の影響は見えなかった（直前・直後の確かめにプロセスなし）が、決まりどおりではない。
- **流しでない 180 秒の停止 1 回**：V-6 の準備で、標準入力を待つ `cat` を誤って付けたコマンドが 180 秒止まった（テストは流れていない。DB・ファイルへの影響なし。件数は終わりに確かめた）。
- **リポジトリの外に 0 バイトのファイルを作り、止まったバックグラウンドのコマンドが残った 1 件**：上の 180 秒の停止の `cat > ../../../fmt.sh`（標準入力を待つ）が、リポジトリの外の `C:\Users\daisukenishino\OTR\fmt.sh`（0 バイト、03:16:28 作成）を作り、コマンドがバックグラウンドで残っていた。司令役の指示でコマンドを止め、0 バイト・自分が作ったものであることを確かめてから `fmt.sh` を消した（消えたことを確認）。ほかに自分が始めたバックグラウンドの処理は残っていない。
- 一時の変更の途中で、`/tmp` に短い一時のファイル 2 つ（BOM を付け直す途中のものと、挿入する文字列）を作った。作ってすぐ消した（決まりでは scratchpad を使う）。

---

# B. O-1・O-6：出荷ダイアログの成功の後で保持したページが無くなる道（O-1）と、閉じた後の詳細の再読み込みでページが残る形（O-6）を足す

## B.0 進め方の前提

- 作るのは、**E2E の追加だけ**（`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`）。**共通の補助 `ListPageReturn.cs` は変えない**（A の承認済み）。足すのはテストのクラスの private なメソッド 2 つ（B.5）と、テストのメソッド 4 つ（B.4。各 `[TestCase("前へ")]`・`[TestCase("復帰")]` の 2 ケース、計 8 ケース）。`TestData.cs`・`AppHost.cs`・`MessageRows.cs` ほかの補助のファイルも変えない。
- **P層・B層・SQL・`Shared\` は変えない**。段 1 で `MVC_Sample\Controllers\OrdTfController.cs`（`Back`:480・`Move`:149・`Detail`:418・`ShipSave`:943・`ShipCancel`:1009・`ShipDone`:1066・`ShipNotFound`:1078）・`wwwroot\js\app\ordtf-ship.js`（`handle`:36・閉じる:100）・`Views\OrdTf\Ship.cshtml`（`data-back-url`・`data-detail-url`:46）・`Views\OrdTf\Index.cshtml` を読み、B.3 の道がそれぞれ `Back`（保持した一覧状態で再検索。`ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)`＝C:505。ページが無いときの最終ページへの寄せは B層の検索）を通ると確かめた。**読んだだけで、この段では流していない**（件数・カウントは `--list-tests` と `scripts/db-counts.ps1` の読み取りだけ）。したがって足したテストは**最初から通る見込み**で、段 3・4 は無い見込み。通ったケースは壊す確かめで、意図した行で落ちることを示す（B.10）。落ちたら、作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTfController.cs` の `Back`・`Detail`・`ShipDone`、`ordtf-ship.js` の閉じる）。
- **ケース 2 の作り（ケース 1 との違い）**：(a) 非同期（`DoBusinessLogicAsync`）。(b) **TempData は Core の既定（Cookie）で、メッセージの行を JSON の一覧で持つ**（`PushMessage`・`PopMessages`。`TempMessage`＝一覧へ戻ったときの行・`TempDetailMessage`＝詳細の行）。成功の完了の知らせは `ShipDone`（:1073）が `TempMessage` に積み、JSON の `redirect`（`Back`）を返す。(c) **`.cshtml` はビルドで組まれる**（ビューを壊したら `dotnet build` を通す。ケース 1 の MSBuild と違う）。(d) アプリは `dotnet run` の子（Kestrel。`AppHost.cs`）。(e) 出荷ダイアログは同じページの中の要素（`#shipDialog`）で、別のウィンドウは無い（ケース 3 と違う）。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S・商品 P（在庫 10）・K の受注（O-1 は 41 件、O-6 は 45 件。`NewOrdersSequence`。受注日 = 2198/01/01 + i 日）。O-1 の仕掛けで消す受注は **K の受注 i = 2（`ids[1]`）**、O-6 で消す受注は **K の受注 i = 25（`ids[24]`）**＝どちらもテストが作った行。**既存の受注（830 件）・商品（77 件）は書き換えない**。確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った P で行う（OP-1・OP-2 の i = 1 の明細 1 行）。「復帰」で足す受注 20 件（O-1）は `data.NewOrder` で作る（後片付けは `data`）。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない。段 1 の始めに確かめた値は 03:51 に始めの値と同じ）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。
- **期待は、ほかのケースのテスト・実装からでなく、仕様（本文・決定記録）と規約から起こした**（`LLD/ImplementationNotes` は読まず、根拠にしない）。ケース 1 の B の章は形の参考にし、**ケース 2 のコード（`OrdTfShipScreenTests`・`ListPageReturn`・コントローラ・ビュー）と 1 件ずつ突き合わせた**（突き合わせの結果の違いは B.9）。O-6 の期待は、ケース 1・3 の `閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND` からでなく、`EV-ORD-205`・`EV-ORD-404`・`EV-ORD-201`・`ERR-NOTFOUND`・`DEC-ORD-28` などから起こした（B.2・B.4）。

## B.1 テストが固定する契約（既存のとおり。変えない）

- 画面の id・class は A・40 回目のとおり（一覧：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`・`#messageArea`・行の `button.btn-ship`・行の受注 ID の `<a>`。詳細：`#orderId`・`#btnShip`・`#btnBack`。出荷ダイアログ：`#shipDialog`・`#shipShippedDate`・`#shipShipVia`・`#shipMain1`〔確定〕・`#shipMain2`〔取消〕・`#btnShipClose`〔閉じる〕）。**新しい id・class・URL は足さない**。ダイアログの要素の id はすべて `ship` で始まり、一覧・詳細の `#orderId`・`#messageArea` と重ならない。
- 完了の知らせ（情報）：確定「受注 ID nnn の出荷情報を更新しました。」・取消「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8。種類は情報＝`DEC-ORD-55`）。取消の確認「出荷を取り消し、在庫を戻します。よろしいですか？」（`EV-ORD-403` 手順 1。承認する）。`ERR-NOTFOUND` のメッセージは「対象のデータは存在しません。」（エラー。共通仕様 7 節）。
- **O-1 の「ページが無くなる」の作り方**（A の `ExpectLastPageReturnAsync` と同じ盤面）：K の受注 41 件（3 ページ。1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**）。「最後のページへ」で「3 / 3 ページ」「全 41 件」・1 行 = i = 1 にして、その行（i = 1）の出荷更新を押す。
- **O-6 の「ページが残る」の作り方**（A の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` と同じ盤面。40 回目の NP-10 と同じ数）：K の受注 45 件（3 ページ。1 ページ目 = i = 45〜26、**2 ページ目 = i = 25〜6**、3 ページ目 = i = 5〜1）。「次へ」で「2 / 3 ページ」「全 45 件」・20 行（i = 25〜6）にして、**先頭行（i = 25 = `ids[24]`）の詳細を開き、詳細の出荷更新（`#btnShip`）でダイアログを開く**。

## B.2 決定記録の洗い出し（読んで確かめた ID だけ。版は NorthwindDbSampleSpec@384b3d2）

| ID | 内容（読んだ） | 当たるか | 使うケース・理由 |
| --- | --- | --- | --- |
| EV-ORD-108 手順 2 | ダイアログが閉じられた後、`EV-ORD-102` と同じ条件で一覧を再検索して表示を更新する（画面遷移 F-5） | 当たる | OP-1〜OP-3（一覧から開いたダイアログが閉じた後） |
| EV-ORD-402 手順 6〜9・EV-ORD-403 手順 6〜9 | 出荷日（取消は NULL）を更新 → コミット → 完了メッセージ（情報）→ ダイアログを閉じる → 呼び出し元（`SC-ORD-01`）を再読み込みする | 当たる | OP-1（402）・OP-2（403）。出荷日が入る・NULL になる（手順 6）を `afterDisplay` の DB で確かめる |
| EV-ORD-404 手順 1・2 | 入力を破棄してダイアログを閉じる（DB は更新しない）。呼び出し元画面を再読み込みする（変更がなくても） | 当たる | OP-3（一覧から）・OP-4（詳細から。手順 2 の再読み込みが `EV-ORD-201`） |
| EV-ORD-205 手順 2 | 詳細から開いたダイアログが閉じられた後、`EV-ORD-201` を実行して詳細表示を最新化する | 当たる | OP-4（閉じた後の詳細の再読み込み） |
| EV-ORD-201 手順 1・エラーハンドリング | `Orders` が 0 件の場合は `ERR-NOTFOUND` | 当たる | OP-4（再読み込みの時に受注が消えている） |
| ERR-NOTFOUND（共通仕様 7 節。`HLD/Common.md`）・画面遷移 F-4 | 「対象のデータは存在しません。」を表示し、当該モジュールの一覧画面へ戻る／キーのデータが存在しない場合は一覧画面へ遷移する | 当たる | OP-4（エラー 1 行・一覧へ） |
| DEC-ORD-28 | `ERR-NOTFOUND` で詳細から一覧へ戻るとき、**保持された一覧状態（条件・ページ・並べ替え）で戻る** | 当たる（保持したページが**残る**ことの根拠） | OP-4。保持したページが存在するので、そのページで戻る（最終ページに替えるのは、ページが無くなったときだけ） |
| 画面遷移 F-2・共通仕様 4 節「検索条件の保持」、DEC-ORD-04・19・`EV-ORD-102` 手順 5 | 一覧から詳細へ遷移し戻った際、直前の検索条件・ページ・並び順を復元する。保持するのは最後に実行した検索の条件・現在ページ・並べ替え | 当たる | OP-4（一覧 → 詳細 → ダイアログ → 閉じる → 一覧で、ページ 2 が復元される） |
| DEC-ORD-51 | ダイアログを閉じた後（確定・取消・閉じる・`ERR-NOTFOUND`）の再検索は、保持された一覧状態で行い、**ページが無くなっていれば最終ページ（DEC-ORD-23）** | 当たる（表示するページの根拠） | OP-1〜OP-3 |
| DEC-ORD-23 | 一覧へ戻ったとき、保持したページが無くなっていたら、取り直した総ページ数の最終ページを表示する（理由：表示と保持しているページ番号が食い違わない） | 当たる | OP-1〜OP-3 |
| DEC-ORD-06 | 移動先のページが無くなっていたら最終ページ。**保持しているページ番号も最終ページにする** | 保持の理由の参考（対象は `EV-ORD-104`）。DEC-ORD-113 の理由が「2 は DEC-ORD-06 で退けた形」と引くので `[Basis]` に残す | OP-1〜OP-3 の「前へ」「復帰」 |
| **DEC-ORD-113**（決めた者：代行。依頼 113） | 一覧から開いた出荷ダイアログの確定・取消・閉じるが成功し、保持された一覧状態（DEC-ORD-51）で再検索したとき、保持しているページが無くなっていたら、**最終ページを表示し、保持しているページ番号も最終ページにする** | 当たる（保持の根拠）。**ケース 1 の B で決まったとおり、ケース 2 にもそのまま当てる**（O-1 は 3 ケースとも同じ期待。決定は道・ケースによらない） | OP-1〜OP-3 の全部（`#pageNo`・「前へ」・「復帰」） |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たる | OP-1・OP-2 の `#messageArea` |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | OP-1〜OP-4（`#pageNo`） |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作の後に残さない | 当たる | OP-1〜OP-4（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-ORD-52・DEC-ORD-111 | 出荷ダイアログの `ERR-NOTFOUND`（表示・確定・取消）の戻り先・ページ | **当たらない**（OP-1〜OP-3 は成功・閉じる、OP-4 は閉じるの後の詳細の再読み込み。ダイアログの `ERR-NOTFOUND` ではない）。40 回目の NP-1〜NP-6 が確かめ済み | — |
| DEC-ORD-91 | 確定・取消の成功の後の、呼び出し元の再読み込みで受注が消えていたときのメッセージ（完了の情報も出す） | **当たらない**（OP-1〜OP-3 は i = 1 が消えない。OP-4 は閉じるで、完了の知らせが無い）。40 回目の NP-8・NP-9 | — |
| DEC-ORD-104・DEC-ORD-106 | 詳細の読み込み・削除／登録・編集の `ERR-NOTFOUND` で、**保持したページが無くなっていたら**最終ページ | **当たらない**（OP-4 は保持したページが無くならない）。「無くなったときだけ最終ページ」の補集合は DEC-ORD-28 が決める | — |
| DEC-ORD-112 | 検証の違反と消えた受注が重なったときの先後は定めない | 当たらない（入力は有効） | — |

## B.3 道の洗い出し（確かめる／代表で済ませる／作らない）

**どの道を確かめるか（選んだ理由）**：39 回目の `DEC-ORD-106` の線（入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由〔作りのファイル:行〕を書く）で選んだ。出荷ダイアログを**一覧から開いた**後の戻りは、出口が `Back`（`OrdTfController.cs:480`。`ExecuteSearch` が :505）で共通だが、**入口は道ごとに別**（確定＝`ShipSave`〔:943〕→`ShipDone`〔:1066〕、取消＝`ShipCancel`〔:1009〕→`ShipDone`、閉じる＝`ordtf-ship.js:100` が `data-back-url`〔`Ship.cshtml:46`＝`Back`〕へ移る）なので、3 つとも確かめる。**詳細から開いて閉じる**道は、`ordtf-ship.js:100` が `data-detail-url`（`Detail`）へ移り、`Detail`（:418）が `ERR-NOTFOUND` で `BackWithMessage`（:433）→`Back` を通る別の入口なので、O-6 として確かめる。

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 一覧から開いた確定が成功 | `ShipSave` の成功 → `ShipDone(from = "list")`：`PushMessage(TempMessage, Info(完了))`（:1073）・JSON `{ redirect = Url.Action("Back") }`（:1074）。script の `handle` が `window.location.href` で移る（`ordtf-ship.js:40`） | `Back`：保持した一覧状態で再検索（:505）。最終ページへ寄せる・完了の情報 1 行 | **確かめる（OP-1）** |
| 2 | 一覧から開いた取消が成功 | `ShipCancel` の成功 → `ShipDone` | 同じ | **確かめる（OP-2）**（入口が別のメソッド。確認ダイアログを承認する経路も別） |
| 3 | 一覧から開いて閉じる | script が `form` の `data-back-url`（`Ship.cshtml:46`＝`Back`）へ `window.location.href` で移る（`ordtf-ship.js:100`）。サーバは呼ばれない（DB は更新しない） | `Back`：保持した一覧状態で再検索。知らせは出ない | **確かめる（OP-3）**（入口が script の別の分岐） |
| 4 | **詳細から開いて閉じる。詳細の再読み込みで受注が消えている。ページが残る** | script が `data-detail-url`（`Ship.cshtml:46`＝`Detail`〔`id`〕）へ移る（`ordtf-ship.js:100`）。`Detail`（:418）：`CallDetail` が `ErrorFlag` → `BackWithMessage(MsgNotFound, true)`（:433。`PushMessage(TempMessage, Error)`・`RedirectToAction("Back")`） | `Back`：保持した一覧状態（ページ 2）で再検索。エラー 1 行（完了の知らせは無い） | **確かめる（OP-4。O-6）** |
| 5 | 詳細から開いた確定・取消が成功 | `ShipDone(from = "detail")`：`PushMessage(TempDetailMessage, Info)`・`Url.Action("Detail", id)`（:1068-1071）。詳細へ戻る | 詳細の再読み込み。**一覧の再検索は無い**。受注が残っていれば詳細のまま | **作らない**（O-1 の対象は「一覧から開いたダイアログの戻りの再検索」。詳細の起点で受注が消えていた形は 6） |
| 6 | 詳細から開いた確定・取消の成功の後、詳細の再読み込みで受注が消えている。**ページが残る** | 5 の後に `Detail`（:418）が `ERR-NOTFOUND`。運ばれた完了の情報（`TempDetailMessage`）を `TempMessage` へ移し（:429）、`BackWithMessage` | `Back`（エラー＋完了の 2 行） | **作らない（範囲外）**：O-6 の定義は「閉じる」。出口（`Detail`→`BackWithMessage`→`Back`）は 4 と同じだが入口が別（`ShipSave`・`ShipCancel`）なので、DEC-ORD-106 の線では本来は代表で済ませない形。ページが無くなる形は 40 回目の NP-8・NP-9 が確かめ済み。**ページが残る形は B.9 の「範囲外で見つけたもの」に挙げる** |
| 7 | ダイアログに留まる（検証の違反・`ERR-CONFLICT`・`ERR-BIZ`） | `ShipSave`・`ShipCancel` が部分ビューを返す | 一覧へ戻らない | **作らない**（戻りが無い） |
| 8 | 確定が出荷済の受注の「出荷情報の更新」（未出荷でなく出荷済から） | 1 と同じ `ShipSave`→`ShipDone`（`displayedShipped` の別は B層に渡るだけ。`ShipSave` の XML コメント・DEC-ORD-60） | 1 と同じ | **代表で済ませる**（OP-1 は未出荷からの確定。戻りの処理は 1 と同じ `ShipDone`→`Back`。在庫の引き落としの有無は B層の既存のケースが確かめる） |
| 9 | `ERR-NOTFOUND`（受注 i = 1 が消えた） | `Ship`・`ShipSave`・`ShipCancel` の `ShipNotFound`（:1078）→ `Back` | 40 回目の NP-1〜NP-6 が確かめ済み | 作らない（範囲外。既存） |

**「意図した道を通り、`ERR-NOTFOUND` の道に入っていない」ことの確かめ（OP-1〜OP-3。B.5 の仕掛けの確かめ）**：(1) 消すのは i = 2（`ids[1]`）で、操作の対象 i = 1（`ids[0]`）は消さない。(2) OP-1・OP-2 は `#messageArea` が**完了の情報 1 行だけ**（`ErrorRow` が無い。行の数・種類を `MessageRows` が確かめる）、OP-3 は**空**（エラー行が無い）。(3) OP-1・OP-2 は DB の結果（`afterDisplay`：確定は出荷日が入る、取消は出荷日が NULL）が、**操作が成功したこと**を示す。(4) 操作の前の確かめ（B.5 の `OpenAndVanishAsync`）で、K の受注が 40 件になっていて、画面はまだ「3 / 3 ページ」のまま（ダイアログは再検索しない）。

**「意図した道（閉じる → 詳細の再読み込み → `ERR-NOTFOUND` → `Back`）を通り、ページが残る」ことの確かめ（OP-4）**：(1) 消すのは i = 25（`ids[24]`）で、ダイアログを開いた**後**・閉じる**前**に消す（B.4）。消した直後に K の受注が 44 件（`CountOrdersOfCustomer(k)`）であることと、画面（詳細）がまだ `#orderId` = `ids[24]` のままであることを確かめる（詳細はダイアログを開いても再読み込みしない）。(2) 閉じた後、`#messageArea` が **`MsgNotFound` のエラー 1 行だけ**＝`Detail` の再読み込みが `ERR-NOTFOUND` になって `Back` を通った印（`ordtf-ship.js` が `Back` へ直行する作りなら、エラーが出ない。B.10.2 の N-10）。(3) 戻った一覧が「2 / 3 ページ」「全 44 件」＝ページが残り、件数が 1 減った印。

## B.4 ケース（足す。`OrdTfShipScreenTests`）

**共通の準備（OP-1〜OP-3）**：`k = data.NewCustomer('K')`・`s = data.NewShipper()`・`p = data.NewProduct(mark: 'P', unitsInStock: 10)`・`ids = data.NewOrdersSequence(k, 41, Start2198)`・`data.NewDetail(ids[0], p, 10.00m, 1, 0f)`（OP-1・OP-2 だけ。OP-3 は在庫を動かさないので不要）。取消の OP-2 は `TestData.SetShippedDate(ids[0], Shipped0405)`（出荷済。`RowVersion` は変わらない）。`OpenAndVanishAsync(k, ids)`（B.5）＝ `OpenLastPageAsync(page, k, ids)` →「3 / 3 ページ」「全 41 件」・1 行 = i = 1 → `OpenRowDialogAsync(ids[0])`（ダイアログが見える）→ 仕掛け。

**ページを無くす仕掛け（OP-1〜OP-3）**：ダイアログを開いた**後**・操作を押す**前**に、`TestData.DeleteOrder(ids[1])`（K の i = 2。テストが作った受注）。その直後の確かめ（状況を作れたことの確かめ）：`Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40))`・`#pageInfo` が「3 / 3 ページ」のまま。**なぜ操作の前に消すか**：成功の操作は対象の受注を消さないので、再検索の前に総件数が 40 件（2 ページ）になっていれば、保持した 3 ページ目が無くなる。確定・取消の POST も閉じるの移動も、再検索（`Back`）の**前**に完了する（再検索は `Back` の GET で行われる）ので、前でも後（POST の後・`Back` の前）でも同じ盤面になる。後に消す仕掛け（route）は要らない（A の `RouteDeleteAfterFirstPostAsync` は使わない）。

**補助の呼び出し（OP-1〜OP-3）**：`ExpectLastPageReturnAsync(page, data, k, 並べ替えた ids, check, true, afterDisplay, rows…)`（OP-3 は `afterDisplay` なしの版）。`ids` の並べ替えは B.5。

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 操作（仕掛けの後） | 戻った一覧の期待（共通の補助。`dialogClosed: true`） | `afterDisplay`（戻った一覧の確かめの直後・DB） | 根拠（`[Basis]`。コードの並びと同じ） |
| --- | --- | --- | --- | --- | --- |
| OP-1 | `確定_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る` | `#shipDialog` を埋める（出荷日 2198-05-01・配送業者 S。送料は変えない。`FillShipAsync("2198-05-01", s, null)`）→ `#shipMain1` | `#shipDialog` が閉じる・`#orderList` が見える・`#orderId` が 0 件・**`#messageArea` = `InfoRow("受注 ID " + ids[0] + " の出荷情報を更新しました。")` の 1 行だけ**・`#CustomerID` = K・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行・`#pageNo` = `2`。**「前へ」**：「1 / 2 ページ」「全 40 件」・一覧 20 行（i = 41〜22）・`#messageArea` が空。**「復帰」**：受注 20 件を足す → 先頭行の詳細 → `#btnBack` →「2 / 3 ページ」「全 60 件」・一覧 20 行・`#pageNo` = `2`・`#messageArea` が空 | `GetOrder(ids[0]).ShippedDate` = 2198/05/01 | `EV-ORD-108`・`EV-ORD-402`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17` |
| OP-2 | `取消_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る` | 出荷済の i = 1。`#shipMain2` が活性なのを待つ → `#shipMain2`（確認は承認） | OP-1 と同じ。ただし `#messageArea` = `InfoRow("受注 ID " + ids[0] + " の出荷を取り消しました。")` の 1 行だけ | `GetOrder(ids[0]).ShippedDate` = NULL | `EV-ORD-108`・`EV-ORD-403`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17` |
| OP-3 | `閉じる_一覧からの閉じるの後に保持したページが無くなっていたら最終ページの一覧へ戻る` | `#btnShipClose` | OP-1 と同じ。ただし **`#messageArea` が空**（`rows` なし。エラー行・完了の行が無い） | なし | `EV-ORD-108`・`EV-ORD-404`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-CMN-08`・`DEC-CMN-17` |

- **`ids` の並べ替え**（B.5）：補助が読む「最終ページの一覧」は i = 21〜2 の 20 行の位置を読む。消えた受注が i = 2 のとき、残る受注の古い順は「i = 1、i = 3、i = 4、…」になるので、補助に渡す ids は**先頭 2 件を入れ替えた並び**にする（補助は変えない。`Range(ids, 41, 22)` と「復帰」の `ids[20]` は入れ替えの影響を受けない）。
- **`afterDisplay` の中身（ここで足す確かめ）は、落とせるものに絞った**：OP-1 の出荷日が入る・OP-2 の出荷日が NULL は、確定・取消の B層の呼び出しを外す壊し方（N-5・N-6）で落ちる。在庫（9・11）・行バージョン（2）・`dialogs`・閉じるの「DB を更新しない」は、足さない（B.7。落とす壊し方が範囲内に無く、B層の既存のテストと、既存の E2E〔`確定_未出荷から確定して一覧へ戻る` ほか〕が確かめている）。

**O-6（OP-4）**：

**準備と仕掛け**：`k = data.NewCustomer('K')`・`ids = data.NewOrdersSequence(k, 45, Start2198)`（受注に明細・担当者・配送業者は要らない。ダイアログの表示に要らない〔40 回目の NP-7 も同じ〕）。`OpenSecondPageAsync(page, k, ids)`（A の共通の補助。「2 / 3 ページ」「全 45 件」・20 行 i = 25〜6）→ 先頭行の受注 ID のリンクを押す（`ListPageReturn` の `OpenDetailFromLastPageAsync` は `ids[0]` 決め打ちで使えないので、テストの本体に 3 行：行の受注 ID の `<a>` が見える → 押す → `#orderId` = `ids[24]`）→ `#btnShip` が活性 → 押す → `#shipDialog` が見える。**仕掛け**：ここで `TestData.DeleteOrder(ids[24])`（K の i = 25＝2 ページ目の先頭。ページは 3 ページのまま）。直後の確かめ：`Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(44))`・`#orderId` が `ids[24]` のまま（ダイアログも詳細も再読み込みしない）。**なぜ閉じる前に消すか**：閉じるは `data-detail-url`（`Detail`）へ移り、その GET が再読み込み（EV-ORD-205 手順 2・EV-ORD-201）。ダイアログを開く前に消すと、`Ship` の取得が `ERR-NOTFOUND`（40 回目の NP-2・NP-4 の道）になり、道が違う。

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の 2 ケース） | 操作（仕掛けの後） | 期待 | 根拠（`[Basis]`。コードの並びと同じ） |
| --- | --- | --- | --- | --- |
| OP-4 | `閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが残っていたらそのページの一覧へ戻る` | `#btnShipClose` | **`#shipDialog` が閉じる**（テストの本体の `ExpectDialogClosedAsync()`。B.5・B.10.2）→ **A の `ExpectKeptPageReturnAsync(page, k, ids, check)`**（変えずに使う）：`#orderList` が見える・`#orderId` が 0 件・`#messageArea` = `ErrorRow(MsgNotFound)` の **1 行だけ**・`#CustomerID` = K・**`#pageInfo` =「2 / 3 ページ」**・`#totalCount` =「全 44 件」・一覧 20 行（i = 24〜5。**`ids[24]` が無い**）・`#pageNo` = `2`。**「前へ」**：「1 / 3 ページ」「全 44 件」・一覧 20 行（i = 45〜26）・`#messageArea` が空。**「復帰」**（受注は足さない）：先頭行（i = 24）の詳細 → `#orderId` = `ids[23]` → `#btnBack` →「2 / 3 ページ」「全 44 件」・一覧 20 行（i = 24〜5）・`#pageNo` = `2`・`#messageArea` が空 | `EV-ORD-205`・`EV-ORD-404`・`EV-ORD-201`・`ERR-NOTFOUND`・`F-4`・`F-5`・`F-2`・`DEC-ORD-28`・`DEC-ORD-04`・`DEC-ORD-19`・`EV-ORD-102`・`DEC-CMN-08`・`DEC-CMN-17` |

- **期待の導き方（仕様から。ケース 1・3 のテストからでない）**：閉じた後に詳細を再読み込みする（`EV-ORD-205` 手順 2・`EV-ORD-404` 手順 2）ので `EV-ORD-201` が走り、受注が無ければ `ERR-NOTFOUND`（`EV-ORD-201` 手順 1）。`ERR-NOTFOUND` は「対象のデータは存在しません。」を出して一覧へ戻り（共通仕様 7 節・F-4）、**保持された一覧状態で戻る**（`DEC-ORD-28`。条件・ページ・並べ替え。`F-2`・`DEC-ORD-04`・`19`・`EV-ORD-102` 手順 5）。保持したページ（2）は無くならない（3 ページのまま。`DEC-ORD-104` が最終ページに替えるのは「保持したページが無くなっていたら」だけ）ので、**ページ 2 のまま**（「2 / 3 ページ」）で、**件数が 1 減る**（「全 44 件」。消えた i = 25 は一覧に無く、2 ページ目は i = 24〜5）。保持しているページ番号も 2（`#pageNo` = 2・「前へ」で 1 ページ目・「復帰」で 2 ページ目。`DEC-CMN-08`）。閉じるは更新しないので完了の知らせは無く、`#messageArea` はエラーの 1 行だけ（`DEC-CMN-17` で、次の操作の後は空）。
- **補助 `ExpectKeptPageReturnAsync` を変えずに使える**（確かめた）：その期待（エラー 1 行・「2 / 3 ページ」・「全 44 件」・i = 24〜5・「前へ」「1 / 3 ページ」・「復帰」で `ids[23]`）は上の導き方と一致し、盤面（45 件・先頭行 i = 25）も NP-10 と同じ。**補助に無い確かめ**は `#shipDialog` が閉じたことだけ（B.5 のとおり、テストの本体に足す）。
- **40 回目の NP-7 との違い**（`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`）：NP-7 は 41 件の**最終ページ（1 件）の受注が消え、ページが減る**（3 → 2 ページ。期待は最終ページ「2 / 2 ページ」）。OP-4 は 45 件の 2 ページ目の先頭が消え、**ページ数が変わらない**（3 ページのまま。期待は保持したページ「2 / 3 ページ」）。**「いつも最終ページへ戻す」実装は、NP-7 の最初の戻りでは期待どおりに通る**が、OP-4 では最終ページ（3）になって落ちる。「いつも 1 ページ目へ戻す」実装は、どちらも落ちる。
- **ダイアログが閉じたことの確かめ**（ケース 1 の `dialogClosed: true` に当たるもの）：`ExpectKeptPageReturnAsync` は持たない（A.2。ダイアログの確かめは今もそこに無い）。**この確かめは増える変更として扱う**（A の段 1 の承認で決めた）。**理由**：閉じる（`EV-ORD-404`）はダイアログを閉じる操作で、`EV-ORD-205` 手順 2 は「ダイアログが閉じられた後」に再読み込みする。同じ出口の NP-7 とほかの `Back` の戻りは `#shipDialog` が閉じたことを確かめている（`dialogClosed: true`）ので、OP-4 だけ確かめないと、閉じない実装（N-4a）の落ち方が、後ろの `#orderList` の確かめになって、原因を指さなくなる。**補助は変えず、テストの本体に 1 行**（`await ExpectDialogClosedAsync();`。`OrdTfShipScreenTests` の既存の private）。**壊し方**：N-4a（B.10.2。閉じるが何もしない。落ちる行がこの 1 行）。**追加で見る確かめは、既存のケース・補助の期待を弱めない**（足すだけ）。
- 件数：足すケース 8（OP-1〜OP-4 × 2）。`OrdTfShipScreenTests` は 79 → 87 ケース、E2E の全体は 372 → 380。

## B.5 テストのクラスに足す private なメソッド（補助のファイルは変えない）

| 足すもの（`OrdTfShipScreenTests`） | 内容 |
| --- | --- |
| `SwapFirstTwo(List<int> ids)` | `ids` の先頭 2 件を入れ替えた新しい `List<int>` を返す（B.4。i = 2 の受注が消えた後の「古い順の並び」を、補助の `ExpectLastPageReturnAsync` の位置の読み方に合わせる。補助の `Range(ids, 21, 2)` が、残る受注の古い方から 2〜21 番目＝i = 3〜21 と i = 1 を読む）。**実装の決定**：補助を変えずに、呼び出し側で並べ替えて渡す |
| `OpenAndVanishAsync(string k, List<int> ids)` | `OpenLastPageAsync(page, k, ids)` → `OpenRowDialogAsync(ids[0])` → `TestData.DeleteOrder(ids[1])` → 状況の確かめ（`CountOrdersOfCustomer(k)` = 40・`#pageInfo` が「3 / 3 ページ」のまま）。OP-1〜OP-3 で同じ手順なので 1 つにまとめる（入力の埋め・押す操作・期待はテストごと） |

O-6（OP-4）はこの 2 つを使わない（盤面が違う）。**補助（`ListPageReturn.cs`）を変える必要は出ていない**。変える必要が出たら、変える前に申告する。ケース 1・3 の B と同じ形（`SwapFirstTwo`・`OpenAndVanishAsync`）で、盤面の数・並びはケース 2 のコードで確かめた（`ListPageReturn.ExpectLastPageReturnAsync` が `Range(ids, 21, 2)`・`Range(ids, 41, 22)`・`ids[20]` を読む）。

## B.6 数

- 足すケース：OP-1〜OP-4 の 4 メソッド × 2（「前へ」「復帰」）＝ 8。
- 道ごとの重複（同じ処理を通ると作りで確かめたため、代表で済ませたもの）：B.3 の 8 のみ。

## B.7 作らないケースと理由

B.3 の 5〜9 のとおり。ほかに：
- **在庫（9・11）・行バージョン（2。閉じるは 1）・取消の確認ダイアログの記録（`dialogs`）・閉じるが DB を更新していないこと**：O-1 の関心は「ページの戻り」で、成功したことは出荷日（`afterDisplay`）と完了の知らせの行で示す。これらは落とす壊し方が範囲内に無く（B層の SQL を壊す必要がある。B層は変えない）、B層の既存のテスト（`OrdTfShipSave_*`・`OrdTfShipCancel_*`）と既存の E2E（`確定_未出荷から確定して一覧へ戻る`・`取消_確認して承認すると未出荷に戻る`・`閉じる_一覧は変更がなくても再読み込みする` ほか）が確かめている。**落とせない期待を足さない**ため、ここでは作らない（B.11 の申告）。
- **ページが無くなる形のほかの作り方**（例：条件の変更で件数が減る）：O-1 の対象外（保持した条件で再検索する道は `DEC-ORD-51` のとおり。条件を変えるのは利用者の新しい検索）。
- **OP-4 の詳細の起点の確定・取消**（B.3 の 6）：範囲外（B.9）。

## B.8 仕様の決定の候補

**なし（0 件）**。

- O-1 の期待（最終ページを表示し、保持しているページ番号も最終ページ）は、**決定記録 DEC-ORD-113**（NorthwindDbSampleSpec@384b3d2。決めた者：代行。依頼 113。ケース 1 の B で決まった）がそのまま当たる。ケース 2 の画面・道は、ケース 1 と同じ決めを使う（決定は道・ケースによらず、理由は 1 行：DEC-ORD-23 の理由が成功・閉じるにも当たり、同じダイアログの `ERR-NOTFOUND` の戻りを DEC-ORD-111 が同じに決めている。DEC-ORD-113 の理由のとおり）。
- O-6 の期待は、本文（`EV-ORD-205`・`EV-ORD-404`・`EV-ORD-201`・共通仕様 7 節）と決定記録（`DEC-ORD-28`）で決まる。**決まらない点は見つからなかった**：(1) 保持したページが**残る**ときの表示（保持したページ）は `DEC-ORD-28`・`F-2`・`DEC-ORD-04`・`19` が決める（`DEC-ORD-104` は「無くなっていたら最終ページ」だけで、残るときは触れない＝補集合は保持）。(2) 閉じるの後の詳細の再読み込みで受注が消えていたときのメッセージは、`EV-ORD-201` の `ERR-NOTFOUND` の 1 行だけ（`EV-ORD-404` は更新しないので、完了の知らせが無い。`DEC-ORD-91` の対象は確定・取消）。**ここを仕様の決定として上げることもできたが、本文の読みで決まる**と判断した（上げるなら、問い＝「閉じる → 詳細の再読み込みの `ERR-NOTFOUND` で、ページが残るとき何を表示するか」、選択肢＝1. 保持したページ ／ 2. 最終ページ ／ 3. 1 ページ目 ／ 4. 定めない、推奨＝1〔`DEC-ORD-28`・`F-2`・`DEC-ORD-06` の理由「いた位置から離れすぎる選択肢を採らない」〕。影響するケース＝OP-4 の 2 ケース）。**段 1 のレビュー役が、これは仕様の決定ではなく、DEC-ORD-28（`EV-ORD-201` の `ERR-NOTFOUND` は保持された一覧状態で戻る）・`EV-ORD-102` 手順 5・`DEC-ORD-04`・`19` で決まると確かめた**（記録。期待は変えない）。

## B.9 申告・範囲外で見つけたもの

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **A の `ExpectLastPageReturnAsync` を変えずに使うために、O-1 は `ids` の先頭 2 件を入れ替える**（B.5。補助の読み方が「消えた受注は i = 1」と決め打ちのため）。補助に「消えた受注の位置」を引数に足す案もあるが、A の承認済みの補助を変えるので、この段では採らない（足すなら、段 2 の前に申告する）。
- **`OpenDetailFromLastPageAsync` は `ids[0]`（3 ページ目の i = 1）決め打ち**で、OP-4（2 ページ目の先頭 i = 25）には使えない。テストの本体に 3 行を書く（Edit の NP-10 の `ListCell(0, 0).Locator("a")` と同じ形）。補助に「何番目の受注か」の引数を足す案もあるが、A の承認済みの補助を変えるので採らない（足すなら、段 2 の前に申告する）。
- **ケース 1 の B の章との違い（ケース 2 のコードと突き合わせた）**：(1) 行番号・メソッドの名前（`Back`:480・`ExecuteSearch`:505・`SaveState`:506・`ShipDone`:1066・`ordtf-ship.js` :40・:100）。(2) 完了の知らせの運び方（`TempData[TempInfo]` の文字列でなく、`PushMessage(TempMessage, Info)` の JSON の一覧）。(3) Razor のビューは `dotnet build` で組まれる（`#orderId` の印の `if` の書き方は B.10.2 の S-20）。(4) 出荷ダイアログは同じページの中の要素。**期待（表示・保持・メッセージの行）はケース 1 と同じ**で、仕様から起こして一致した。
- **範囲外で見つけたもの**（作らない。決定のレポートで司令役が判断する）：
  - **ページが残る形の `ERR-NOTFOUND` の戻りの E2E の不足（ケース 2。`OrdTfShipScreenTests` を読んだ）**：`表示_消された受注は一覧へERR_NOTFOUND_一覧から`・`…_詳細から`（25 件・2 ページ目＝ページが残る）はあるが、**確定・取消の `ERR-NOTFOUND`（一覧から開いた `確定_消されていたら一覧へERR_NOTFOUND`・`取消_消されていたら一覧へERR_NOTFOUND` は 1 ページ・全 1 件）と、詳細から開いた確定・取消**（B.3 の 6。`確定_取消_再読み込みの前に受注が消されても…` は 1 ページ）は、**ページが残る形（複数ページの 2 ページ目）が無い**。入口が別（`ShipSave`・`ShipCancel`）で、DEC-ORD-106 の線では代表で済ませない形。**読んだのはこの 5 つのテストの本体だけ**で、ほかのクラス・ケース 1・3 は読んでいない。
  - **一覧の先頭行の受注 ID を押して詳細へ行く手順の写し**（`OrdTfShipScreenTests` の既存の `ListCell(0, 0).Locator("a").ClickAsync()` を含む箇所・`OrdTfEditScreenTests` の NP-10・A の `ListPageReturn.ClickFirstRowLinkAsync`〔private〕）：同じ手順の小さな写しが複数ある。**範囲の表に無い**ので共通にしない。
  - **A.6 に挙げた補助の写し**は、今回も変えない。
  - **O-1・O-6 以外の不足は、上の 1 つのほか読んだ範囲では見つからなかった**。

## B.10 段 2 の確かめ方（予定）

### B.10.1 最初から通る見込み

- **OP-1〜OP-4 の 8 ケースは、最初から通る見込み**（B.0 のとおり、作りを読んで確かめた。**HEAD の実装で流して確かめる。見込みで書かない**）。通らなければ、作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめを組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりと、ケース 1・3 の B・40 回目のケース 2 の学びを、ケース 2 の作りに合わせて次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenLastPageAsync`・`OpenSecondPageAsync` は `Index`・`Move` を通り、`Back` を通らないので前提で先に落ちない）。(2) 知らせが「次の操作で消える」ことの壊し方は、`TempData.Keep` でなく、**取り出し側が消さない別の置き場（Session の別のキー）**に置き換える（S-14）。(3) 「復帰」の 2 回目の戻りだけ壊す形は、**`Back` の呼び出し回数（Session のカウンタ）**で分ける（OP-3 の 1 回目の `Back` は知らせが無いので、「知らせが空のとき」の条件では 1 回目に当たる。S-14′・S-17′〜S-19′。OP-1・OP-2・OP-4 の 1 回目の `Back` は知らせを持つ）。(4) **`#orderId` の 0 件は、印を `#orderList`（V:144）より前に出す形**（S-20。ケース 1・3 で落とせた形。ケース 2 のビューの並びで同じ形が作れる：`#messageArea` の部分ビュー〔V:101〕が `#orderList` の前）。(5) **テスト側の一時の変更は、共有のメソッドに入れず、テストの本体に入れる**（V-B1〜V-B4・V-B6。**V-B5 だけは `OpenAndVanishAsync` の前提の確かめを落とすので、そのメソッドを変えるが、ほかの V-B と同じ流しにまとめず、1 回だけ別に流す**）。(6) 壊し方が手前の前提で先に落ちないこと・時間切れで落ちる形を絞ることは、B.10.4 に書いた。

### B.10.2 期待 → それを落とす壊し方

壊すのは `MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`（C）・`Views\OrdTf\Index.cshtml`（V）・`wwwroot\js\app\ordtf-ship.js`（J）を一時的に、1 つ（または流すケースが重ならない 2〜3 つ）ずつ。**組み直して流し**（`dotnet build MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj` の終了コードとエラーの数を読んでから流す。アプリは `dotnet run` の子なので、`.cs`・`.cshtml` の変更は組み直さないと効かない）、戻す（戻したファイルは更新時刻を今にして組み直す。壊す前後で `md5`）。行番号は HEAD（`edbcbeb`）のもの。C・V・J の `md5` は 40 回目の記録と同じ（`367fcc38c09d9bda95e576cb007303ce`・`c9ad2dcd3cfddd0cf84c552fec10fefc`・`73304d0ca66f7af08efbad5e76a0fb09`。段 1 で確かめた）で、40 回目以降に変更が無い。流すのは**足した 8 ケース**（OP-1〜OP-3 の 6＋OP-4 の 2）。

**40 回目と同じ壊し方を、新しい 8 ケースにも当てる**（`Back` の行は共通：S-1〜S-3・S-10〜S-13・S-20。`ExpectLastPageReturnAsync`・`ExpectKeptPageReturnAsync` の期待は共通のメソッドの同じ行で、落ち方の値は 40 回目の 11 章と同じ形になる。**行番号は段 2 で実測の値に直す**）。

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| S-1 | C:505 の `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` を `ExecuteSearch(model, 1)` | 8 ケース全部：戻った一覧の `#pageInfo`：OP-1〜OP-3 は `expected '2 / 2 ページ'／But was: '1 / 2 ページ'`、OP-4 は `expected '2 / 3 ページ'／But was: '1 / 3 ページ'` |
| S-2 | C:506 の `SaveState(model)` の後に `model.PPageNo = st.PageNo;`（hidden だけ元のページ 3） | OP-1〜OP-3 の「前へ」3 ケースが「前へ」の後の `#pageInfo`：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」3 は通る。**OP-4 は通る**（元のページ 2 は戻ったページと同じ。E-4 で見る） |
| S-3 | C:506 の `SaveState` の前に `int keepP = model.PPageNo; model.PPageNo = st.PageNo;`、後に `model.PPageNo = keepP;`（Session にだけ元のページ 3） | OP-1〜OP-3 の「復帰」3 ケースが復帰の後の `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」3 は通る。**OP-4 は通る**（E-3 で見る） |
| S-7 | C:433 `return this.BackWithMessage(rv.ErrorMessage, true);`（`Detail` の `ERR-NOTFOUND`）を `return this.RedirectToAction("Back");`（エラーを積まない） | OP-4 の 2 ケースが `#messageArea`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。OP-1〜OP-3 は通る |
| S-9 | J:40 `handle` の `if (j && j.redirect) { window.location.href = j.redirect; return true; }` を `if (j && j.redirect) { return false; }` | OP-1・OP-2 の 4 ケースが最初の `#shipDialog` の `ToBeHiddenAsync`：`unexpected value "visible"`（ダイアログが閉じない）。OP-3・OP-4 の 4 ケースは通る（閉じるは `handle` を通らない） |
| S-10 | C:492 `model.CustomerID = st.CustomerID;` を外す | 8 ケースが `#CustomerID`：`expected value '<K>'／But was: ''` |
| S-11 | V:187 の `value="@Model.PageNo"` を `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"` とし、`Back` の `ExecuteSearch` の次に `ViewBag.StalePageNo = true;`（`Back` のときだけ。`OpenLastPageAsync`・`OpenSecondPageAsync` は `Back` を通らないので前提で先に落ちない） | 8 ケースが `#pageNo`：`expected '2'／But was: '3'`（`#pageInfo`・`#totalCount`・行は通ってから） |
| S-12 | C:505 の次に `model.TotalCount += 1;` | 8 ケースが `#totalCount`：OP-1〜OP-3 は `expected '全 40 件'／But was: '全 41 件'`、OP-4 は `'全 44 件'／But was: '全 45 件'` |
| S-13 | C:505 の次に `model.Rows.RemoveAt(0);` | 8 ケースが一覧の行（`ExpectListAsync`）：`expected to have count '20'／But was: '19'` |
| S-14 | C `Back`：`PopMessages(TempMessage)` の結果（空でないとき）を Session の別のキー（`OrdTfStale`）にも書き、`PopMessages` の結果が空のときはそのキーから補う。`Move`（C:171 の次）も、そのキーがあれば `model.Messages` に足す（キーは消さない）。TempData と Session の 2 重にはならない | OP-1・OP-2・OP-4 の「前へ」「復帰」6 ケースが最後の `#messageArea` の空の確かめ（`期待 0／実際 1：[(text-info) 受注 ID … ]`、OP-4 は `[(text-danger) 対象のデータは存在しません。]`）。**OP-3 の 2 ケースは通る**（OP-3 は 1 回目の `Back` で読む知らせが無いので、Session に書くものが無い。S-14′ で落とす）。戻った一覧の確かめ（1 回目）の `#messageArea` は通る |
| S-14′ | C `Back`：1 回目の `Back` で、Session の別のキーに**固定の知らせ**（`OrdTfMessageRow.Info("固定の知らせ")`）を書いておく（`PopMessages` が空でも）。2 回目以降の `Back`・`Move` が、そのキーの知らせを `model.Messages` に足す（`Back` の呼び出し回数は Session のカウンタ `HttpContext.Session.GetInt32`・`SetInt32`） | OP-3 の 2 ケースが最後の `#messageArea`：`期待 0／実際 1：[(text-info) 固定の知らせ]`（「前へ」は `Move`、「復帰」は 2 回目の `Back` が出す）。OP-1・OP-2・OP-4 も同じ行で落ちる（S-14 と重なる）。**1 回目の戻りの確かめは通る** |
| S-15 | C `Move`（:171 の `RetainPage` の後）に `if (dir == "prev") model.TotalCount += 1;` | 「前へ」4 ケース（OP-1〜OP-4）が「前へ」の後の `#totalCount`：OP-1〜OP-3 は `expected '全 40 件'／But was: '全 41 件'`、OP-4 は `'全 44 件'／But was: '全 45 件'`。「復帰」は通る |
| S-16 | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | 「前へ」4 ケースが「前へ」の後の一覧の行：`expected to have count '20'／But was: '19'`。「復帰」は通る |
| S-17′ | C `Back`：Session のカウンタが 2 以上（2 回目以降の `Back`）のとき、`ExecuteSearch` の直後に `model.TotalCount += 1;` | 「復帰」4 ケース（OP-1〜OP-4）が復帰の後の `#totalCount`：OP-1〜OP-3 は `expected '全 60 件'／But was: '全 61 件'`、OP-4 は `'全 44 件'／But was: '全 45 件'`。「前へ」と 1 回目の戻りは通る |
| S-18′ | 同じ条件で `model.Rows.RemoveAt(0);` | 「復帰」4 ケースが復帰の後の一覧の行：`expected to have count '20'／But was: '19'` |
| S-19′ | 同じ条件で `ViewBag.StalePageNo = true;`（V の value は S-11 と同じ形） | 「復帰」4 ケースが復帰の後の `#pageNo`：`expected '2'／But was: '3'`。1 回目の戻りの `#pageNo` は通る |
| S-20 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V（`Index.cshtml`）の **`#messageArea` の部分ビュー（V:101）の直前**（`#orderList`〔V:144〕より前。フォームの本体のコードのブロックの中なので、`@` を付けずに）`if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }` を出す（40 回目の S-20 は `#pageNo`＝`#orderList` より後ろに出したので、一覧の起点で、読み込みの途中に 0 件に見えて通った。ここは一覧の他の要素より前に出す。**`@if` と書くとビューがコンパイルできない**〔ケース 1 の実測〕。ケース 2 は `dotnet build` が `.cshtml` を組むので、**組み立ての終了コード・エラーの数と、最初の流しでページが開くこと**〔前提の `#CustomerID` で落ちない〕を読む） | **8 ケース全部が `#orderId` の 0 件**（`ListPageReturn.cs` の `#orderId` の行）：`Locator expected to have count '0'／But was: '1'`。OP-1〜OP-3（一覧の起点）は、ダイアログを開いたまま `window.location.href` で移る（`ordtf-ship.js:40・100`）ので、補助の最初の `#shipDialog` の `ToBeHiddenAsync` は古い画面が離れた後に満たされ、その後の `#orderList` が見える・`#orderId` の 0 件は新しい画面で確かめる。**段 2 で流して、通るなら、そのときの実測を添えて「落とせない」と申告する**（ケース 1 の B では 6/6 落ちた） |
| E-1 | C:505 を `await this.ExecuteSearch(model, 9999);`（B層が最終ページに寄せる。「いつも最終ページ」。**OP-4 の主な壊し方**） | **OP-4 の 2 ケースが最初の戻りの `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`**。OP-1〜OP-3 の「前へ」は通る（最初の戻りの期待が最終ページ）。OP-1〜OP-3 の「復帰」は、足した受注の後の 2 回目の戻りも最終ページに寄せるので、復帰の後の `#pageInfo`（`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`）で落ちる（40 回目の EC-5 の実測と同じ見込み。実測で確かめる） |
| E-3 | C:506 の `SaveState` の前に `int keepP = model.PPageNo; model.PPageNo = 1;`、後に `model.PPageNo = keepP;`（Session にだけ 1 ページ目） | OP-4 の「復帰」が復帰の後の `#pageInfo`：`expected '2 / 3 ページ'／But was: '1 / 3 ページ'`。OP-1〜OP-3 の「復帰」も同じ行で落ちる（`'2 / 3 ページ'／But was: '1 / 3 ページ'`）。「前へ」は通る |
| E-4 | C:506 の `SaveState` の後に `model.PPageNo = model.PTotalPages;`（hidden だけ最終ページ） | OP-4 の「前へ」が「前へ」の後の `#pageInfo`：`expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。「復帰」は通る。OP-1〜OP-3 は通る（最終ページ＝保持したページ） |

**成功・閉じるの入口を壊す（新しい。N 系）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み） |
| --- | --- | --- |
| N-1 | C:1073 の `PushMessage(TempMessage, OrdTfMessageRow.Info(message));` を外す（`ShipDone` の一覧の起点。完了の情報を一覧へ運ばない） | OP-1・OP-2 の 4 ケースが `#messageArea`：`行の数が違う（期待 1：Info:受注 ID … ／実際 0：[]）`。OP-3・OP-4 は通る |
| N-3 | J:100 の `form.getAttribute('data-back-url')` を `'/OrdTf'`（`Index`。保持した一覧状態を使わない戻り。一覧の起点の閉じるだけ） | OP-3 の 2 ケースが `#CustomerID`：`expected value '<K>'／But was: ''`。OP-4 は通る（`data-detail-url`） |
| N-4a | J:100 の `window.location.href = …` を `return;`（閉じるがダイアログを残して何もしない） | OP-3 の 2 ケースが最初の `#shipDialog` の `ToBeHiddenAsync`：`unexpected value "visible"`。**OP-4 の 2 ケースも、足した `ExpectDialogClosedAsync()` の 1 行で落ちる**（同じ値）。OP-1・OP-2 は通る |
| N-4b | J:100 の `window.location.href = …` を、`#shipHost` を空にする処理に（ダイアログは消すが、画面を移さない） | OP-3 の 2 ケースが `#pageInfo`：`expected '2 / 2 ページ'／But was: '3 / 3 ページ'`（`#shipDialog` は消えて通る。再読み込みしないので、一覧は 3 ページ目のまま）。OP-4 の 2 ケースが `#orderList` の `ToBeVisibleAsync`（詳細の画面のまま。`#shipDialog` は消えて通る） |
| N-5 | C `ShipSave`（:953）：B層の呼び出しを外し、空の戻り値（`ErrorFlag = false`）で `ShipDone` へ（確定が DB を更新しないのに成功の知らせと戻りを出す） | OP-1 の 2 ケースが `afterDisplay` の DB の確かめ（`ShippedDate` が入っていない：`Expected: 2198-05-01…／But was: null`）。表示の確かめ（`#pageNo` まで）は通ってから落ちる（落ちた行が `OrdTfShipScreenTests.cs` の `afterDisplay` の行） |
| N-6 | C `ShipCancel`（:1014）：同じ（B層の呼び出しを外す） | OP-2 の 2 ケースが `afterDisplay`（出荷日が NULL でない：`Expected: null／But was: 2198-04-05…`） |
| N-7 | C:1073 の `OrdTfMessageRow.Info(message)` を `OrdTfMessageRow.Error(message)`（成功の知らせをエラーとして運ぶ。「`ERR-NOTFOUND` の道に入っていない」確かめの種類の確認） | OP-1・OP-2 の 4 ケースが `#messageArea`：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 受注 ID … の出荷情報を更新しました。]`（取消は「…を取り消しました。」）。種類ごとの判定はエラー → 警告 → 情報の順（`MessageRows.cs` 165〜170 行）なので、期待「情報 1 行」・実際「エラー 1 行」は行の数が同じでも、最初に返るのはエラーの判定 |
| N-8 | C `Back`：`PopMessages(TempMessage)` の結果が空のとき `model.Messages.Add(OrdTfMessageRow.Error(OrdTfBusiness.MsgNotFound))`（閉じるの戻りにエラー行が出る） | OP-3 の 2 ケースが `#messageArea`：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。**OP-4 の「復帰」も落ちる（実測）**：OP-4 の 1 回目の戻りは `TempMessage` に行がある（通る）が、「復帰」の 2 回目の `Back` は `TempMessage` が空なので、エラー行が足されて最後の `#messageArea` の空の確かめ（`ListPageReturn.cs:197`）で落ちる。OP-1・OP-2 の 4 ケースは N-7 で先に落ちる（N-8 の影響は分けて見えない）。OP-4 の「前へ」は通る。**G3 の失敗は 7 件**（N-7 の 4＋N-8 の OP-3 の 2＋OP-4 の「復帰」1） |
| N-9 | C:1074 の `Url.Action("Back")`（`ShipDone` の一覧の起点）を `Url.Action("Detail", new { id })` に。J:100 の `data-back-url` を `data-detail-url` に（戻り先が詳細） | OP-1・OP-2・OP-3 の 6 ケースが `#orderList` の `ToBeVisibleAsync`（詳細の画面に一覧は無い。受注 ID は存在する）。OP-4 は通る |
| N-10 | J:100 の `form.getAttribute('data-detail-url')` を `form.getAttribute('data-back-url')`（詳細から開いて閉じても、`Detail` の再読み込みを通らず、`Back` へ直行する。EV-ORD-205 手順 2 を外す） | OP-4 の 2 ケースが `#messageArea`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`（一覧は保持したページ 2・「全 44 件」で出るが、エラーが出ない。`#shipDialog`・`#orderList`・`#orderId` の確かめは通る）。OP-1〜OP-3 は通る |

**テスト側の一時の変更（Red の段の読む先・仕掛けの確かめ。Web は組み直さない。テストの本体に入れる）**：

| # | 一時の変更 | 落ちるはずの行・値 |
| --- | --- | --- |
| V-B1 | OP-3 の本体：補助に渡す `ids` を並べ替えずに（`ids` のまま）渡す | 一覧の最後の行（`Range(ids, 21, 2)` が i = 2 の受注を期待）：`expected to have text '<ids[1]>'／But was: '<ids[0]>'`（`ListPageReturn.cs` の `ExpectListAsync` の文字の行）。**仕掛けの並べ替えが要ること**を示す |
| V-B2 | **OP-2**（OP-1 は V-B3 が先に落とすので別のケースにした）：`afterDisplay` の `Is.Null` を `Is.Not.Null` に | `Expected: not null／But was: null`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる＝`afterDisplay` が `#pageNo` の確かめの後に呼ばれること） |
| V-B3 | OP-1 の**テストの本体だけ**：`OpenAndVanishAsync` の後に、一時の行 `TestData.DeleteOrder(ids[0]);`（K は 39 件・確定は `ERR-NOTFOUND` の道に入る）。**共有のメソッドは変えない** | `#messageArea`：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（期待は完了の情報 1 行）。**意図した道が `ERR-NOTFOUND` でないことを、`#messageArea` が見分ける**ことを示す |
| V-B4 | OP-4 の本体：`TestData.DeleteOrder(ids[24]);` の行と、直後の `CountOrdersOfCustomer(k)` = 44 の `Assert` の 2 行を外す（詳細の再読み込みが成功し、詳細のまま。件数の `Assert` を残すと、V-B6 と同じ行で先に落ちる） | `ExpectDialogClosedAsync` は通り、補助の最初の `#orderList` の `ToBeVisibleAsync`：`Locator expected to be visible`（詳細の画面に一覧は無い。**時間切れの形**＝1 ケースが約 5 秒＋前の手順。2 ケース）。**仕掛けの消去が、意図した道を作っていること**を示す |
| V-B5（**別の流し**） | `OpenAndVanishAsync` の前提の確かめ `CountOrdersOfCustomer(k)` の `40` を `41` に。**共有のメソッドを変えるので、V-B1〜V-B4 とは別に 1 回だけ流す** | OP-1〜OP-3 の 6 ケースが前提の `Assert`：`Expected: 41／But was: 40`（操作の前に落ちる） |
| V-B6 | OP-4 の本体：仕掛けの直後の `CountOrdersOfCustomer(k)` の `44` を `45` に | `Expected: 45／But was: 44`（操作の前の状況の確かめ。2 ケース） |

**組み立ての分け方（壊し方が影響するケースが重ならないものを同じ組み立てにする）**：S 系（S-1・2・3・10・11・12・13・14・14′・15・16・17′・18′・19′・20）・E 系（E-1・E-3・E-4）・S-7 は 1 つずつ別の組み立て（S-14 と S-14′ は同じ `Back` の壊し方の別形なので別）。N 系は 6 つの組み立て：G1＝N-5＋N-6＋N-4a（確定・取消・閉じる〔一覧・詳細〕にそれぞれ別の壊し方。落ちるケースが重ならない：OP-1／OP-2／OP-3＋OP-4）／G2＝N-1＋N-4b（OP-1・OP-2／OP-3＋OP-4）／G3＝N-7＋N-8（OP-1・OP-2／OP-3）／G4＝N-9（OP-1〜OP-3）／G5＝S-9＋N-3（OP-1・OP-2／OP-3）／G6＝N-10（OP-4）。テスト側の一時の変更は、V-B1〜V-B4（落ちるケースが重ならない）で 1 つの組み立て、V-B5・V-B6 を別に 2 つ（V-B6 は OP-4 だけなので V-B1〜V-B4 と重ならないが、V-B4 が同じ OP-4 を別の行で落とすので別に流す）。

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待（共通のメソッド・各ケース） | それを落とす壊し方 |
| --- | --- |
| `#shipDialog` が閉じる（OP-1・OP-2／OP-3／OP-4。OP-4 はテストの本体の 1 行） | S-9／N-4a／N-4a |
| `#orderList` が見える | N-9（OP-1〜OP-3）・N-4b（OP-3・OP-4。OP-4 は V-B4 も） |
| `#orderId` が 0 件 | S-20（`#orderList` より前に印を出す形。段 2 で実測し、通るなら「落とせない」と申告する） |
| `#messageArea` = 完了の情報 1 行（OP-1・OP-2）／空（OP-3）／エラー 1 行（OP-4）・エラー行が無い（OP-1・OP-2） | N-1・N-7／N-8／S-7・N-10 |
| `#CustomerID` = K | S-10（OP-3 の閉じるの入口は N-3） |
| `#pageInfo` =「2 / 2 ページ」（OP-1〜OP-3）／「2 / 3 ページ」（OP-4） | S-1（OP-3 の再読み込みは N-4b。OP-4 の「いつも最終ページ」は E-1） |
| `#totalCount`（OP-1〜OP-3「全 40 件」／OP-4「全 44 件」） | S-12 |
| 一覧 20 行 | S-13 |
| `#pageNo` = `2` | S-11 |
| 「前へ」：`#pageInfo` | S-2（OP-1〜OP-3）・E-4（OP-4） |
| 「前へ」：`#totalCount`・一覧 20 行 | S-15・S-16 |
| 「前へ」：`#messageArea` が空 | S-14（OP-1・OP-2・OP-4）・S-14′（OP-3） |
| 「復帰」：`#pageInfo` | S-3（OP-1〜OP-3）・E-3（OP-4） |
| 「復帰」：`#totalCount`・一覧 20 行・`#pageNo` | S-17′・S-18′・S-19′ |
| 「復帰」：`#messageArea` が空 | S-14・S-14′ |
| `afterDisplay`：確定が DB を更新した（出荷日が入る。OP-1） | N-5（`afterDisplay` が呼ばれる位置は V-B2） |
| `afterDisplay`：取消が DB を更新した（出荷日が NULL。OP-2） | N-6 |
| 操作の前の確かめ（OP-1〜OP-3：K の受注 40 件・「3 / 3 ページ」のまま） | V-B5（件数）。「3 / 3 ページ」のままの確かめを落とす壊し方は作れない（ダイアログが再検索する作りを足す必要がある）ので、**落とせない期待として申告する**（B.11） |
| 操作の前の確かめ（OP-4：K の受注 44 件・`#orderId` = `ids[24]` のまま） | V-B6（件数）。`#orderId` のままの確かめは、落とす壊し方が範囲内に無い（ダイアログを開くと詳細を再読み込みする作りを足す必要がある）ので、**落とせない期待として申告する**（B.11） |

### B.10.3 読む先・仕掛けの確かめ（V-B1〜V-B6。上の表）

Red の段で、足した補助・仕掛けが意図した先を読み、意図した道を通っていることを確かめる。V-B1〜V-B4 は **1 回の組み立て・1 回の流し（8 ケース）にまとめる**。V-B5・V-B6 は別に 1 回ずつ。**A の段 2 の確かめ（V-1〜V-13）は、A の共通の補助が読む先の確かめで、既に済んでいる**（A.7.5）。B の確かめは、足したテストの本体・仕掛けの確かめ。

### B.10.4 流し方（段 2 の実装役）

- **全件の流しは、ケースの最後のレビュー役の 1 回だけ**。この文書の流しは、足した・変えたテストのクラス（`OrdTfShipScreenTests`）だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない）。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと 0 エラー・各回の後に外の E2E の `CreationDate`・一時ファイルをリポジトリの外に作らない〔作るなら scratchpad の中だけ〕・標準入力を待つコマンドを書かない・自分が始めたバックグラウンドの処理は報告の前にすべて終わらせる・テストのデータの件数）は A.5・A.7 と同じ。
- **足した 8 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&(Name~の後に保持したページが無くなっていたら|Name~保持したページが残っていたらそのページ)`（件数は `--list-tests --filter` で数える。8 の見込み。**既存のケースの名前に `の後に保持したページ`・`保持したページが残っていたらそのページ` を含むものが無いことを確かめた**：5 クラスで 0 件）。1 回（約 1 分 30 秒）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の既存 79 ケース＋足した 8 ＝ 87）：`--filter` で 1 回 2 分ほどに分ける。A.5 の 15〜19 回の分け方に、足した 8 ケースが入る回を足す：15＝`確定_一覧`・`確定_他`・`確定_出`・`確定_取`・`確定_在`・`確定_成`・`確定_未`（13＋OP-1 の 2＝15）／16＝`確定_` の残り（13）／17a＝`Name!~確定_` かつ `取消_`（13＋OP-2 の 2＝15。`確定_取消_再読み込み…` が `取消_` にも当たるので `Name!~確定_` を足す）／17b＝`Name!~確定_` かつ `出荷_`・`一覧_`・`詳細_`（2＋4＋3＝9）／18＝`Name!~確定_` かつ `閉じる_`（16＋OP-3 の 2＋OP-4 の 2＝20）／19＝`表示_`（15）。**各回の件数を `--list-tests --filter` で数えて、15＋13＋15＋9＋20＋15＝87 になることを確かめてから流す**（A の 17 は 22 件で 1 分 39 秒だったので、足した 2 ケースで 2 分を超えるのを避けて 17 を 2 つに分けた）。
- **壊す確かめの流しの分け方と長さの見積もり**：1 回の流しは**足した 8 ケース**（上の `Name~` の組み合わせ）。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順。A の V 系・40 回目の実測）。8 ケース全部が落ちる壊し方（S-1・S-10〜S-13・S-20・S-14′）で約 80 秒＋起動の約 15 秒＝約 95 秒、一部が落ちる壊し方はそれより短い。**どれも 1 回 2 分未満**。
  - **時間切れで落ちる壊し方（要素が出ない・遷移しない）**：S-9（ダイアログが閉じない。`ToBeHiddenAsync` が 5 秒の待ちで落ちる。4 ケース）・N-4a（同じ。4 ケース）・N-9（`#orderList` が見えない。6 ケース）・N-4b の OP-4 の 2 ケース・V-B4（2 ケース）。これらも落ちる形は 1 ケースが `Expect` の待ち 5 秒の約 8〜10 秒で、6 ケース以内なので 1 分強で収まる（40 回目のケース 2 の S-9 は 18 ケースで約 3 分 30 秒だった。ここは 4〜6 ケースなので分けない）。
  - 組み立て（Web）：S 系 15 回（S-1・2・3・7・10・11・12・13・14・14′・15・16・17′・18′・19′）＋S-20 1 回＋E 系 3 回（E-1・E-3・E-4）＋N 系 6 回（G1〜G6）＋テスト側の一時の変更 3 回（V-B1〜V-B4・V-B5・V-B6）＝ **28 回の組み立て・28 回の流し**。壊す確かめ全体で約 1 時間 10 分（組み立て約 30 秒〜1 分＋流し約 1〜1.5 分 × 28。40 回目の 24 件の壊す確かめと同じ規模）。
  - 戻した後：壊した 3 ファイル（C・V・J）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 8 ケース＋触った既存のケース（`確定_一覧状態を保って一覧へ戻る`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする`・`閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る` など。壊し方が通る既存のケース）を流し直す。

## B.11 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ。`--list-tests` の件数と `scripts/db-counts.ps1` の読み取りだけ）。
- **最初から通る見込み**の期待に、B.10.2 の「期待 → 壊し方」の対応を書いた。**落とす壊し方が作れない期待が 2 つ**ある（上の対応表）：(1) OP-1〜OP-3 の操作の前の確かめ「画面がまだ『3 / 3 ページ』のまま」（件数の確かめは V-B5 で落とせる）。(2) OP-4 の操作の前の確かめ「`#orderId` が `ids[24]` のまま」（件数は V-B6）。**どちらも、仕掛けの確かめで、振る舞いの期待ではない**（落とすには、ダイアログを開くと再検索・再読み込みする作りを足す必要がある）。**足さない案**（確かめを外す）もあるが、仕掛けが意図した盤面を作れたことを示すので残す（レビュー役の判断に任せる）。
- **ケース 1 の B と違い、`afterDisplay` の付随の確かめ（在庫・行バージョン・`dialogs`・閉じるが DB を更新しない）は足さなかった**（B.7。落とせない期待を増やさないため）。ケース 1 と同じに揃える案もある（B.12.3 の「例外は 2 つ」の形）。レビュー役の判断に任せる。
- **`#orderId` が 0 件**は S-20（`#orderList` より前に印を出す形）で落とす計画。段 2 で通ってしまった場合だけ、実測を添えて申告する。ビューの `if` の書き方（`@` を付けない）は、組み立てと最初の流しで確かめる（B.10.2 の S-20）。
- **ダイアログが閉じたことの確かめ（OP-4）は増える変更**（B.4。理由と壊し方〔N-4a〕を書いた）。補助は変えない。
- 仕様の決定の候補は 0 件（B.8。O-1 は DEC-ORD-113、O-6 は本文と DEC-ORD-28 で決まる）。
- 補助（`ListPageReturn.cs`）を変える必要は出ていない（B.5・B.9。`OpenDetailFromLastPageAsync` が `ids[0]` 決め打ちで OP-4 に使えないのは、テストの本体に 3 行を書いて対処する）。

## B.12 段 2 の記録（実装役。2026-12-20。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `62afdf8` の上）

### B.12.1 変えたファイル

- `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`：ファイルの末尾に、B.4 の OP-1〜OP-4（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`。計 8 ケース）と、private な補助 2 つ（`SwapFirstTwo`・`OpenAndVanishAsync`。B.5）を足した。`[Basis]` は B.4 の根拠の列と同じ ID・同じ並び。`git diff --numstat` は追加 101・削除 0（既存のケースの `Expect`・`Assert`・`[Basis]` は 1 行も変えていない）。BOM あり・LF・制御文字 0。
- **共通の補助 `ListPageReturn.cs` は変えていない**（`md5` が A の段 2 の後と同じ `4fee53c594de4cd554e267c2b219baec`）。P層（`OrdTfController.cs`・`Index.cshtml`・`ordtf-ship.js`）は壊す確かめで一時に変えたが、戻した（B.12.4）。
- この文書：B.10 の表のうち、実測と違った 3 か所（N-8・V-B2・V-B4）を実際に流した形に直した。B.12 を足した。

### B.12.2 最初の流し（足した 8 ケース）

組み立て：`dotnet build MVC_Sample.E2ETests.csproj`（終了コード 0・エラー 0・警告 12＝既存の `CS0612`）。`--list-tests --filter` で数えて 8 件（`の後に保持したページが無くなっていたら` 6＋`保持したページが残っていたらそのページ` 2。クラス全体 87）。起動の前の確かめ（04:00:56。別のコマンド）：テストのプロセス 0・外の E2E 0・物理メモリの空き 7.81 GB。件数は始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。
**04:01:04〜04:02:12、8 件すべて合格（43 秒）**。**足した 8 ケースは最初から通った**（作りは合っている。段 3・4 は無い）。なお、この流しは `scripts/db-counts.ps1` と同じコマンドで始めた（件数の読み取りで、起動の前の確かめ〔プロセス・メモリ〕は別のコマンドで済ませてあった）。

### B.12.3 壊す確かめの結果

壊したのは `MVC_Sample_Core\MVC_Sample\` の `Controllers\OrdTfController.cs`（C）・`Views\OrdTf\Index.cshtml`（V）・`wwwroot\js\app\ordtf-ship.js`（J）と、テスト側（T＝`OrdTfShipScreenTests.cs`）。行番号は壊す前のもの。**流したのは、足した 8 ケース**（`Name~の後に保持したページが無くなっていたら` または `Name~保持したページが残っていたらそのページ`。OP-1〜OP-3 の 6 と OP-4 の 2）。壊す・組み直す・流すは別のコマンドで、組み立て（`dotnet build MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj`。Razor はここで組まれる）は終了コード 0・エラー 0 を読んでから流した。各回の前に、起動の前の確かめ（テストのプロセス・Chrome・node の有無、`CommandLine` に `E2ETests`・`MultiPurposeAuthSite`・`BrowserE2E`・`ASPNETWebService`・`vite` を含む `dotnet`・`testhost`・`node` の有無、物理メモリの空き 7.0〜7.8 GB）を別のコマンドで行い、結果を読んでから流した。落ちた行は `ListPageReturn.cs`（H）の行か `OrdTfShipScreenTests.cs`（T）の行。H の行：119＝`#shipDialog` が閉じる／120＝`#orderList` が見える／121＝`#orderId` が 0 件／122・123＝`#messageArea`／124＝`#CustomerID`／125＝`#pageInfo`（OP-1〜OP-3）／126＝`#totalCount`／127＝一覧（`ExpectListAsync` の 52 から）／128＝`#pageNo`／129＝`afterDisplay`／「前へ」134〜137／「復帰」146〜150。OP-4（`ExpectKeptPageReturnAsync`）：171＝`#orderList` が見える／172＝`#orderId` が 0 件／173＝`#messageArea`／174＝`#CustomerID`／175＝`#pageInfo`／176＝`#totalCount`／177＝一覧／178＝`#pageNo`／「前へ」183〜186／「復帰」193〜197。T の行：1692〜1698＝OP-1／1712〜1719＝OP-2／1729〜1734＝OP-3／1757 付近＝OP-4（1756＝`ExpectDialogClosedAsync()` の呼び出し）。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実際の値） | 流した時刻（壁。テストの所要） |
| --- | --- | --- | --- | --- | --- |
| S-1 | C:505 の `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 8/8 | OP-1〜OP-3 は H:125 `#pageInfo`、OP-4 は H:175 | `expected '2 / 2 ページ'／But was: '1 / 2 ページ'`（OP-4 は `'2 / 3 ページ'／'1 / 3 ページ'`） | 04:02:48〜04:04:22（1 分 19 秒） |
| S-2 | C:506 の `SaveState(model)` の後に `model.PPageNo = st.PageNo;` | 3/8（OP-1〜OP-3 の「前へ」） | H:134 「前へ」の後の `#pageInfo` | `expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」3 と OP-4 の 2 は合格（見込みどおり） | 04:06:20〜04:07:28（53 秒）。**最初の 04:04:55〜04:06:05 は無効**：結果の整形スクリプトの `awk` の正規表現の誤りで、結果が読めなかった。流し直した |
| S-3 | C:506 の前後で `PPageNo` を一時的に `st.PageNo` にし、Session にだけ元のページ 3 を保持 | 3/8（OP-1〜OP-3 の「復帰」） | H:146 復帰の後の `#pageInfo` | `expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」3 と OP-4 は合格 | 04:07:45〜04:08:59（57 秒） |
| S-7 | C:433 `return this.BackWithMessage(rv.ErrorMessage, true);` → `return this.RedirectToAction("Back");` | 2/8（OP-4） | H:173 `#messageArea`（`MessageRows.cs:73`） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。OP-1〜OP-3 は合格 | 04:09:17〜04:10:22（49 秒） |
| S-10 | C:492 `model.CustomerID = st.CustomerID;` をコメントに | 8/8 | OP-1〜OP-3 は H:124、OP-4 は H:174 `#CustomerID` | `expected to have value '<K>'／But was: ''`（K は実行ごとに違う） | 04:10:41〜04:12:09（1 分 13 秒） |
| S-11 | C:505 の次に `ViewBag.StalePageNo = true;`、V:187 の `value="@Model.PageNo"` → `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"` | 8/8 | OP-1〜OP-3 は H:128、OP-4 は H:178 `#pageNo` | `expected to have value '2'／But was: '3'` | 04:12:28〜04:14:01（1 分 16 秒） |
| S-12 | C:505 の次に `model.TotalCount += 1;` | 8/8 | OP-1〜OP-3 は H:126、OP-4 は H:176 `#totalCount` | `expected '全 40 件'／But was: '全 41 件'`（OP-4 は `'全 44 件'／'全 45 件'`） | 04:14:19〜04:15:54（1 分 19 秒） |
| S-13 | C:505 の次に `model.Rows.RemoveAt(0);` | 8/8 | OP-1〜OP-3 は H:127（`ExpectListAsync` の 52）、OP-4 は H:177（52） | `expected to have count '20'／But was: '19'` | 04:16:10〜04:17:46（1 分 20 秒） |
| S-14 | C `Back`（:502 の次）：読んだ `Messages` を Session の別のキー（`OrdTfStale`）にも書き、空のときそこから補う。`Move`（:171 の次）も同じキーから足す | 6/8（OP-1・OP-2・OP-4）。**OP-3 の 2 は合格**（見込みどおり） | 「前へ」H:137（OP-4 は 186）・「復帰」H:150（OP-4 は 197）の最後の `#messageArea` が空 | OP-2：`行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID <id> の出荷を取り消しました。…`（OP-1 は「の出荷情報を更新しました。」）。OP-4：`[(text-danger) 対象のデータは存在しません。]` | 04:18:06〜04:19:34（1 分 13 秒） |
| S-14′ | C `Back`：1 回目に Session のキーへ固定の知らせを書き、2 回目以降の `Back` と `Move` がそれを足す（`Back` の回数は Session のカウンタ） | 8/8 | 「前へ」H:137・「復帰」H:150（OP-4 は 186・197）の最後の `#messageArea` が空。OP-3 も落ちた | `行の数が違う（期待 0：／実際 1：[(text-info) 固定の知らせ]）領域の文字：固定の知らせ` | 04:19:53〜04:21:27（1 分 18 秒） |
| S-15 | C `Move`（:171 の `RetainPage` の後）に `if (dir == "prev") model.TotalCount += 1;` | 4/8（「前へ」4） | H:135（OP-4 は 184）「前へ」の後の `#totalCount` | `expected '全 40 件'／But was: '全 41 件'`（OP-4 は `'全 44 件'／'全 45 件'`） | 04:21:43〜04:23:02（1 分 3 秒） |
| S-16 | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | 4/8（「前へ」4） | H:136（OP-4 は 185）の一覧（52） | `expected to have count '20'／But was: '19'` | 04:23:19〜04:24:33（59 秒） |
| S-17′ | C `Back`：Session のカウンタが 1 以上（2 回目以降）のとき `model.TotalCount += 1;` | 4/8（「復帰」4） | H:147（OP-4 は 194）復帰の後の `#totalCount` | `expected '全 60 件'／But was: '全 61 件'`（OP-4 は `'全 44 件'／'全 45 件'`） | 04:24:50〜04:26:05（1 分） |
| S-18′ | 同じ条件で `model.Rows.RemoveAt(0);` | 4/8（「復帰」4） | H:148（OP-4 は 195）復帰の後の一覧（52） | `expected to have count '20'／But was: '19'` | 04:26:22〜04:27:44（1 分 6 秒） |
| S-19′ | 同じ条件で `ViewBag.StalePageNo = true;`（V の value は S-11 と同じ形） | 4/8（「復帰」4） | H:149（OP-4 は 196）復帰の後の `#pageNo` | `expected to have value '2'／But was: '3'` | 04:28:04〜04:29:21（1 分 1 秒） |
| S-20 | C `Back`：`ExecuteSearch` の次に `ViewBag.StaleOrderId = true;`。V：`#messageArea` の部分ビュー（:101）の直前（`#orderList`〔:144〕より前）に `if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }`（`@` なし。フォーム本体のコードのブロックの中） | **8/8**（**落とせた**） | OP-1〜OP-3 は H:121、OP-4 は H:172 `#orderId` が 0 件 | `Locator expected to have count '0'／But was: '1'`（8 ケースとも） | 04:29:39〜04:31:11（1 分 16 秒）。ビューは `dotnet build` で組めた（終了コード 0・エラー 0）。**最初の流しでページが開いた**（前提の `OpenLastPageAsync`・`OpenSecondPageAsync` を通って、落ちた行が H:121・172 の `#orderId`） |
| E-1 | C:505 → `ExecuteSearch(model, 9999)`（いつも最終ページ） | 5/8 | **OP-4 の 2 ケースが H:175 `#pageInfo`**。OP-1〜OP-3 の「復帰」3 が H:146（2 回目の戻りも最終ページ）。OP-1〜OP-3 の「前へ」3 は合格 | `expected '2 / 3 ページ'／But was: '3 / 3 ページ'`（5 ケースとも）。見込みどおり | 04:31:28〜04:32:51（1 分 8 秒） |
| E-3 | C:506 の前後で `PPageNo` を一時的に 1 に（Session にだけ 1 ページ目） | 4/8（「復帰」4） | OP-1〜OP-3 は H:146、OP-4 は H:193 復帰の後の `#pageInfo` | `expected '2 / 3 ページ'／But was: '1 / 3 ページ'`。「前へ」は合格 | 04:33:08〜04:34:22（59 秒） |
| E-4 | C:506 の `SaveState` の後に `model.PPageNo = model.PTotalPages;` | 1/8（OP-4 の「前へ」） | H:183 「前へ」の後の `#pageInfo` | `expected '1 / 3 ページ'／But was: '2 / 3 ページ'`。OP-4 の「復帰」と OP-1〜OP-3 は合格（見込みどおり） | 04:34:39〜04:35:43（48 秒） |
| N-5＋N-6＋N-4a（G1） | C:953（`ShipSave` の B層の呼び出し）→ `new OrdTfReturnValue()`。C:1014（`ShipCancel`）→ 同じ。J:100 の `window.location.href = …` → `return;` | 8/8（OP-1 の 2・OP-2 の 2・OP-3 の 2・OP-4 の 2） | OP-1：T:1698 の `afterDisplay`（H:129 から）。OP-2：T:1718。OP-3：H:119 `#shipDialog` が閉じる。OP-4：**T:1756 `ExpectDialogClosedAsync()`（`OrdTfShipScreenTests.cs:221`）** | OP-1：`Expected: 2198-05-01 00:00:00／But was: null`。OP-2：`Expected: null／But was: 2198-04-05 00:00:00`。OP-3・OP-4：`Locator expected to be hidden`（`unexpected value "visible"`） | 04:36:03〜04:37:14（56 秒） |
| N-1＋N-4b（G2） | C:1073 の `PushMessage(TempMessage, Info(message))` をコメントに。J:100 → `#shipHost` を空にして `return;`（ダイアログは消すが画面を移さない） | 8/8 | OP-1・OP-2：H:123 `#messageArea`。OP-3：H:125 `#pageInfo`。OP-4：H:171 `#orderList` が見える | OP-1・OP-2：`行の数が違う（期待 1：Info:受注 ID <id> の出荷情報を更新しました。／実際 0：[]）`（取消は「の出荷を取り消しました。」）。OP-3：`expected '2 / 2 ページ'／But was: '3 / 3 ページ'`。OP-4：`Locator expected to be visible` | 04:37:34〜04:39:04（1 分 15 秒） |
| N-7＋N-8（G3） | C:1073 の `Info(message)` → `Error(message)`。C `Back`（:502 の次）：`Messages` が空のとき `Error(MsgNotFound)` を足す | **7/8**（見込みの 6 と違った） | OP-1・OP-2（4）：H:123 `#messageArea`（種類）。OP-3（2）：H:122 `#messageArea` が空。**OP-4 の「復帰」（1）：H:197**（2 回目の `Back` は `TempMessage` が空でエラー行が足される）。OP-4 の「前へ」は合格 | OP-1・OP-2：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 受注 ID <id> の出荷情報を更新しました。]`（取消は「…を取り消しました。」）。OP-3・OP-4：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）` | 04:39:22〜04:40:47（1 分 9 秒） |
| N-9（G4） | C:1074 の `Url.Action("Back")`（`ShipDone` の一覧の起点）→ `Url.Action("Detail", new { id })`。J:100 の `data-back-url` → `data-detail-url` | 6/8（OP-1〜OP-3） | H:120 `#orderList` が見える | `Locator expected to be visible`（6 ケースとも）。OP-4 は合格（見込みどおり） | 04:41:06〜04:42:36（1 分 14 秒） |
| S-9＋N-3（G5） | J:40 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }`。J:100 の `data-back-url` → `'/OrdTf'` | 6/8 | OP-1・OP-2（4）：H:119 `#shipDialog` が閉じる。OP-3（2）：H:124 `#CustomerID` | `Locator expected to be hidden`。`expected to have value '<K>'／But was: ''`。OP-3 は S-9 に、OP-4 は両方に影響されず合格 | 04:42:52〜04:44:16（1 分 8 秒） |
| N-10（G6） | J:100 の `data-detail-url` → `data-back-url`（詳細から閉じても `Detail` の再読み込みを通らず `Back` へ直行） | 2/8（OP-4） | H:173 `#messageArea`（`MessageRows.cs:73`） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。`#shipDialog`・`#orderList`・`#orderId` の確かめは通ってから | 04:44:32〜04:45:38（50 秒） |
| V-B1〜V-B4 | T：V-B1 OP-3 に `ids` を並べ替えずに渡す。V-B2 **OP-2** の `afterDisplay` の `Is.Null` → `Is.Not.Null`（OP-1 は V-B3 が先に落とすので変えた）。V-B3 OP-1 の `OpenAndVanishAsync` の後に `TestData.DeleteOrder(ids[0]);`。V-B4 OP-4 の `DeleteOrder(ids[24])` と直後の件数の `Assert` を外す | 8/8 | V-B1：H:54（一覧の 1 列目の文字）。V-B2：T:1719。V-B3：H:123 `#messageArea`。V-B4：H:171 `#orderList` が見える（T:1758） | V-B1：`expected to have text '<ids[1]>'／But was: '<ids[0]>'`（`'276399'／'276398'`・`'276440'／'276439'`）。V-B2：`Expected: not null／But was: null`。V-B3：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`。V-B4：`Locator expected to be visible` | 04:46:16〜04:47:40（1 分 6 秒）。最初の組み立て（V-B2 を OP-1 に当てた形）は、V-B3 と同じケースで落ちる行が重なるため、流す前に OP-2 に直して組み直した |
| V-B5 | T：`OpenAndVanishAsync` の `CountOrdersOfCustomer(k)` の `40` → `41`（共有のメソッド。別の流し） | 6/8（OP-1〜OP-3） | T:1678（操作の前の確かめ） | `Expected: 41／But was: 40` | 04:47:57〜04:48:48（33 秒） |
| V-B6 | T：OP-4 の仕掛けの直後の `44` → `45` | 2/8（OP-4） | T:1751 | `Expected: 45／But was: 44` | 04:49:05〜04:50:02（40 秒） |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（B.10.2 の「期待 → 壊し方」の対応のとおり）。**例外は 2 つ**（B.11 で申告した落とせない期待。実測でも落とせなかった）：(1) OP-1〜OP-3 の操作の前の確かめ「画面がまだ『3 / 3 ページ』のまま」（`OpenAndVanishAsync` の `#pageInfo`。件数の `Assert` は V-B5 で落ちた）。(2) OP-4 の操作の前の確かめ「`#orderId` が `ids[24]` のまま」（件数の `Assert` は V-B6 で落ちた）。**付随の確かめでその行自身では落としていないもの**は、足した `afterDisplay` が出荷日だけ（N-5・N-6・V-B2 で落ちた）なので、この回は無い（在庫・行バージョン・`dialogs`・閉じるが DB を更新しないことは足していない。B.7）。
- **見込みと違った点**：(1) G3 の失敗が 7 件（N-8 が OP-4 の「復帰」も落とした。2 回目の `Back` は `TempMessage` が空）。B.10.2 の N-8 の行を直した。(2) V-B2 を OP-1 から OP-2 に変えた（V-B3 と同じケースだと、V-B3 が先に落ちて `afterDisplay` に届かない）。V-B4 は件数の `Assert` も外す必要があった（残すと V-B6 と同じ行で先に落ちる）。B.10.2 の表を直した。**S-20 は落とせた**（「落とせない」の申告は要らない）。
- **E-1 の見込みどおり**：OP-4 が最初の戻りの `#pageInfo`（H:175）で落ち、NP-7 型（最終ページが期待）の OP-1〜OP-3 の「前へ」は通った。OP-1〜OP-3 の「復帰」は 2 回目の戻りも最終ページに寄せられて落ちた（40 回目の EC-5 と同じ）。
- 壊し方が手前の前提（開く画面・件数・知らせ）で先に落ちたものは無い（S-2 の最初の流しだけ結果が読めず無効）。時間切れの形（S-9・N-4a・N-9・N-4b の OP-4・V-B4）も 1 ケース約 8〜10 秒で、1 分半以内に収まった。**2 分（テストの所要）を超えた回は無い**（壁時計の最長は S-12・S-13 の約 1 分 35 秒）。

### B.12.4 戻した後

- 壊した 3 ファイル（C・V・J）の `md5` が壊す前と同じ（`367fcc38c09d9bda95e576cb007303ce`・`c9ad2dcd3cfddd0cf84c552fec10fefc`・`73304d0ca66f7af08efbad5e76a0fb09`）。テストの `OrdTfShipScreenTests.cs` は壊す確かめの前（段 2 で足した後）の `md5`（`109244cf44c102a64681c3949a35bc52`）と同じ。`ListPageReturn.cs` は `4fee53c594de4cd554e267c2b219baec` のまま。戻したファイルは更新時刻を今にして、アプリ（`dotnet build MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj`）とテスト（`dotnet build MVC_Sample.E2ETests.csproj`）を組み直した（04:50。どちらも終了コード 0・エラー 0）。
- `OrdTfShipScreenTests` を B.10.4 の 6 回に分けて流した（`--list-tests --filter` で数えて 15＋13＋15＋9＋20＋15＝87＝クラスの全体。重なり・漏れなし。`Name!~` の積は 0 件）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。テストの所要） |
| --- | --- | --- | --- | --- |
| 15 | `確定_一覧`・`確定_他`・`確定_出`・`確定_取`・`確定_在`・`確定_成`・`確定_未`（足した OP-1 の 2 を含む） | 15 | 合格 15 | 04:50:49〜04:51:58（54 秒） |
| 16 | `確定_` の残り（`Name!~` の積） | 13 | 合格 13 | 04:52:06〜04:53:24（1 分 3 秒） |
| 17a | `Name!~確定_` かつ `取消_`（足した OP-2 の 2 を含む） | 15 | 合格 15 | 04:53:33〜04:54:54（1 分 4 秒） |
| 17b | `Name!~確定_` かつ `出荷_`・`一覧_`・`詳細_` | 9 | 合格 9 | 04:55:02〜04:55:52（32 秒） |
| 18 | `Name!~確定_` かつ `閉じる_`（足した OP-3・OP-4 の 4 を含む） | 20 | 合格 20 | 04:56:00〜04:57:29（1 分 12 秒） |
| 19 | `Name!~確定_` かつ `表示_`（`取消_`・`閉じる_` を除く） | 15 | 合格 15 | 04:57:38〜04:58:46（50 秒） |

- 件数（`scripts/db-counts.ps1`）：始め（04:00）・終わり（04:58）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（`MaxOrderID` は 11077 のまま）。残ったテストのデータなし。
- 外の E2E：各回の前の確かめで 0 件。途中に始まったかは、各回の後に別のコマンドで `CreationDate` を比べず、次の回の前の確かめ（プロセスが無いこと）で確かめた。**流しの途中に始まって終わった外のプロセスは、この方法では見えない**（逸脱として記す）。

### B.12.5 逸脱・気付き

1. **S-2 の最初の流しが無効**（結果の整形スクリプトの `awk` の正規表現の誤り。落ちた値が読めず、流し直した。壊し方・組み立ては有効）。
2. **最初の流し（B.12.2）を `scripts/db-counts.ps1` と同じコマンドにした**（件数の読み取り。起動の前の確かめ〔プロセス・外の E2E・メモリ〕は別のコマンドで済ませた）。
3. **各回の後の外の E2E の `CreationDate` の比べ方**：別のコマンドで流しの範囲と比べず、次の回の前の確かめで代えた（B.12.4）。
4. V-B2 は仕様（B.10.2）の OP-1 から OP-2 に、V-B4 は件数の `Assert` を外す形に直した。N-8 に OP-4 の「復帰」が足された。表を実際の形に直した。
5. 一時のファイルは scratchpad の中だけ（リポジトリの外の一時ファイルなし）。標準入力を待つコマンド・バックグラウンドの処理は使っていない。
