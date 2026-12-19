# テスト仕様：一覧のページの戻りの補助を共通にし、出荷の成功の後のページの戻りの E2E を足す・ケース 2 OrdTfPageReturn（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`・`HLD/Common.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読む（食い違うときは決定記録が正）。**A の章は期待を足さない・変えないので、仕様の ID は既存のケースの `[Basis]` のまま**。B の章（O-1・O-6）の期待は、B の段 1 で仕様から起こす。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「ASP.NET Core MVC」、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfPageReturn.md`。
参考（形だけ。**写すときはケース 2 のコードと 1 件ずつ突き合わせた**）：同じ回の [ケース 1](./test3-testfirst-OrdTfPageReturn-mvc-tests.md)・[ケース 3](./test3-testfirst-OrdTfPageReturn-webforms-tests.md) のテスト仕様（A の章）・40 回目の [OrdTfNotFoundPage のケース 2](./test3-testfirst-OrdTfNotFoundPage-mvc-core-tests.md)。決定のレポート：[test3-testfirst-OrdTfPageReturn-decisions.md](./test3-testfirst-OrdTfPageReturn-decisions.md)（司令役が書く）。B層のテストは作らない（B層は変えない。最後の全件の流しでは、net10.0 の `MVC_Sample_Core\MVC_Sample.Tests` で B層を流す）。

**この文書の章**：A（補助を共通にする。**この段 1 で書いた**）／B（O-1・O-6 の足し方。**次の段で書く**）。ケース 2 の A の読み方：写しは **MVC_Sample_Core\MVC_Sample.E2ETests の 5 クラス**（`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。**ケース 2 だけに、`OrdTfEditScreenTests` の `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` がある**（ケース 1・3 に無い。**司令役の決定：別のメソッドとして共通にする**。A.1.5）。**ケース 1・3 の表を写していない**。ケース 2 の違いは次の 4 点：(1) **net10.0**（`using static` の `Range` が `System.Range` と衝突しないかの確かめ。A.2）、(2) 画面は MVC 系（ケース 1 と同じ作りで、出荷ダイアログは同じページの中の要素。`#shipDialog`）、(3) **Ship の `RouteDeleteAfterFirstPostAsync` が「仕掛けが働いた印」（`hooked` フィールド）を立て、2 つのケースがそれを `Assert` する**、(4) Edit に `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync`（45 件・保持したページが残る形）がある。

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

# B. O-1・O-6 の足し方

**次の段で書く**（A の段 2 の承認の後）。
