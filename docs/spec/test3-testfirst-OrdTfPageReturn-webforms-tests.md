# テスト仕様：一覧のページの戻りの補助を共通にし、出荷の成功の後のページの戻りの E2E を足す・ケース 3 OrdTfPageReturn（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`・`HLD/Common.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読む（食い違うときは決定記録が正）。**A の章は期待を足さない・変えないので、仕様の ID は既存のケースの `[Basis]` のまま**。B の章（O-1）の期待は、B の段 1 で仕様から起こす（ケース 3 は O-1 だけ。O-6 はケース 2 だけ）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「Web Forms」（子画面表示は ShowModalScreen が開く別のウィンドウ）、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfPageReturn.md`。
参考（形だけ。**写すときはケース 3 のコードと 1 件ずつ突き合わせた**）：同じ回の [ケース 1 のテスト仕様](./test3-testfirst-OrdTfPageReturn-mvc-tests.md)（A の章）・40 回目の [OrdTfNotFoundPage のケース 3](./test3-testfirst-OrdTfNotFoundPage-webforms-tests.md)。決定のレポート：[test3-testfirst-OrdTfPageReturn-decisions.md](./test3-testfirst-OrdTfPageReturn-decisions.md)（司令役が書く）。B層のテストは作らない（ケース 3 は net48 で、ケース 1 の `MVC_Sample.Tests` が同じ B層を流す。B層は変えない）。

**この文書の章**：A（補助を共通にする。**この段 1 で書いた**）／B（O-1 の足し方。**次の段で書く**）。ケース 3 の A の読み方：写しは **WebForms_Sample.E2ETests の 5 クラス**（`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。**ケース 3 に `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` は無い**（`grep` で 5 クラスとも 0 件。ケース 2 だけ）。**ケース 1 の表を写していない**。ケース 3 は、(1) 出荷ダイアログが**別ウィンドウの子画面**（`dlg`。親が `page`）、(2) 「押す」操作の待ち方がクラスで違う（`ClickAsync` が Detail・Ship は「POST の応答＋ Load」、Edit は「`PostbackAsync`＝古い文書の印が消えるまで」）、(3) 画面の移動を待つ `Long`（60 秒）の確かめが多い、の 3 点がケース 1 と違う。

---

# A. 補助を共通にする（テストの期待は変えない・弱めない）

## A.0 進め方の前提

- 作る・変えるのは、**テストのプロジェクトだけ**（`WebForms_Sample\WebForms_Sample.E2ETests\`）：新しいファイル 1 つ（A.2）と、5 クラスの private な写しの削除・呼び出しの呼び替え。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs`・`LoginWait.cs` は変えない（読むだけ）。
- **P層・B層・SQL・`Shared\` は変えない**（アプリは触らない。A はテストの補助の整理だけ）。
- **既存のケースの `Expect`・`Assert`・`[Basis]`・`[Test]`・`[TestCase]` を 1 行も消さない・弱めない**。呼び替えるのは、補助の呼び出し行の引数（`page`・`data` などを足す）だけ。期待値の変更（`QUALITY.common.md` 3 節）は無い。ただし、**共通の補助へ移した写しの中の `Expect` の行が、検出器の「検証の削除」に数えられうる**（ケース 1 の A で、写しの `Expect` の移動が数えられ、`Expectation-Change:`〔移動。確かめは減らない〕を付けた）。コミットの文面は、司令役が同じ形で提案する。
- 段 2 で、全 5 クラスの既存のケースがすべて通ること（A.5）と、共通の補助が読む先が正しいこと（A.4）を確かめる。

## A.1 写しの比較（ケース 3 のコードを読んで比べた。2026-12-19。`verify` の `9bd165a`）

**範囲の表の補助の、ケース 3 での所在**（定義の行。呼び出しの行は定義を除く）：

| 補助 | 定義のあるクラス（行） | 呼び出し |
| --- | --- | --- |
| `Range` | Scr:131・Report:217・Detail:221・Edit:269・Ship:2055（5 クラス） | Scr 25・Report 6・Detail 16＋補助内 3・Edit 2＋補助内 3・Ship 補助内 3（`Detail` の `RangeAsc` は別。表の補助でない） |
| `ExpectListAsync` | Scr:123・Report:203・Detail:207・Edit:261・Ship:2063（5 クラス） | Scr 45・Report 8・Detail 25＋補助内 3・Edit 2＋補助内 4・Ship 補助内 4 |
| `OpenLastPageAsync` | Edit:2716・Ship:2071 | Edit 5（2778・2797・2817・2836・2858）・Ship 9（2162・2183・2201・2221・2242・2262・2282・2303・2327） |
| `ExpectLastPageReturnAsync` | Detail:1310・Edit:2731・Ship:2092 | Detail 3（1358・1377・1459）・Edit 5（2786・2806・2825・2848・2863）・Ship 9（2172・2189・2210・2231・2251・2272・2290・2313・2337）。**どれも `[TestCase("前へ")]`・`[TestCase("復帰")]` の 2 ケース**（計 34 ケース） |
| `OpenDetailFromLastPageAsync` | Ship:2081 | Ship 6（2184・2222・2263・2283・2304・2328） |
| `RouteDeleteAfterFirstPostAsync` | Ship:2129（**引数 `(IPage dlg, int orderId, int postNo)`**） | Ship 2（2307＝`postNo` 1・2331＝`postNo` 2） |
| `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` | **ケース 3 に無い** | — |

### A.1.1 `Range`・`ExpectListAsync`（5 クラス）

| 観点 | Scr | Report | Detail | Edit | Ship | 差 |
| --- | --- | --- | --- | --- | --- | --- |
| 行の Locator | `Rows` | `Rows` | `Rows` | `ListRows` | `ListRows` | **名前だけ**。実体はどれも `page.Locator("#orderList tbody tr")`（`page` は親。Ship の `Rows(IPage dlg)` は子画面の在庫の表で、別物） |
| セルの Locator | `Cell(i, 0)` | 同 | 同 | `ListCell` | `ListCell` | 名前だけ。実体は `行.Nth(i).Locator("td").Nth(0)` |
| `Expect` の並び | 行数 `ToHaveCountAsync(ids.Count)` → 各行の 1 列目 `ToHaveTextAsync(ids[i].ToString())` | 同 | 同 | 同 | 同 | **無い**（待ちは既定の 5 秒。`Long` は付いていない） |
| `Range` の本体 | 降順で `topI` から `bottomI` | 同 | 同 | 同 | 同 | **無い** |

### A.1.2 `OpenLastPageAsync`（Edit・Ship）

| 観点 | Edit | Ship | 差 |
| --- | --- | --- | --- |
| 一覧を開く | `ListSearchAsync(k)`：`GotoAsync(ListUrl)`（`ListUrl` = `/Aspx/OrdTf/OrdTf.aspx`）→ `#CustomerID` が見える → `page.SelectOptionAsync("#CustomerID", k)`（顧客の選択はポストバックしない）→ `ClickAsync("#btnMain1")` | `ListSearchAsync(k)`：`GotoAsync("/Aspx/OrdTf/OrdTf.aspx")` → `SelectAsync("#CustomerID", k)`（見えるのを待って `SelectOptionAsync`）→ `ClickAsync("#btnMain1")` | **手順は同じ**。違いは private の `ClickAsync` の待ち方だけ（A.1.5） |
| 最後のページ | `ClickAsync("#btnPageLast")` →`#pageInfo` =「3 / 3 ページ」→`#totalCount` =「全 41 件」→ `ExpectListAsync([ids[0]])` | 同じ | **無い** |

### A.1.3 `ExpectLastPageReturnAsync`（Detail・Edit・Ship）

| 観点 | Detail | Edit | Ship |
| --- | --- | --- | --- |
| 引数 | `(k, ids, check)` | `(k, ids, check, bool notFoundRow, Action afterDisplay = null)` | `(k, ids, check, params MsgRow[] rows)` |
| 先頭の確かめ | `#orderList` が見える（`Long`＝60 秒） | 同 | 同 |
| `#orderId` が 0 件 | ○ | ○ | ○ |
| `#messageArea` | **常に** `ExpectRowsAsync(ErrorRow(MsgNotFound))`（1 行） | `notFoundRow` が真なら `ErrorRow(MsgNotFound)` の 1 行、偽なら `ExpectNoRowsAsync` | `rows` が空なら `ExpectNoRowsAsync`、あれば `ExpectRowsAsync(rows)` |
| `#CustomerID` = k | ○ | ○ | ○ |
| ページ・総件数 | `ExpectPageAsync("2 / 2 ページ", "全 40 件")`（`#pageInfo` → `#totalCount`） | 直書き（同じ 2 つ・同じ順） | 直書き（同じ） |
| 一覧・`#pageNo` | `ExpectListAsync(Range(ids, 21, 2))`・`#pageNo` =「2」 | 同 | 同 |
| 表示の後の仕掛け | なし | **`afterDisplay()`（`#pageNo` の直後・「前へ」「復帰」の前。同期の `Action`）** | なし |
| 子画面が閉じた確かめ | **補助には無い**（呼び出し側が `ExpectNoDialogAsync()`・`ExpectDialogClosedAsync(dlg)`・`ExpectParentReloadedAsync()` を呼ぶ） | 同 | **補助には無い**（ケース 1 の Ship と違い、ダイアログが閉じた確かめは補助の外） |
| 「前へ」の押し方 | `ClickAsync("#btnPagePrev")`＝`#btnPagePrev` が活性 → `page.RunAndWaitForResponseAsync(click, POST)`（60 秒）→ `WaitForLoadStateAsync(Load)` | `ClickAsync`＝活性 → **`PostbackAsync`**（`window.__pbOld` の印 → POST の応答（60 秒）→ 印が消える〔新しい文書に替わる〕のを 60 秒待つ） | Detail と同じ（POST の応答＋ Load） |
| 「前へ」の期待 | 「1 / 2 ページ」「全 40 件」→ 一覧 `Range(ids, 41, 22)` → `ExpectNoRowsAsync` | 同 | 同 |
| 「復帰」の仕込み | `data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j))` を j = 1〜20 | 同 | 同 |
| 「復帰」で詳細へ | `ClickOrderIdAsync(0)`：`Cell(0, 0).Locator("a")` が見える → `link.ClickAsync()` → **URL が `/Aspx/OrdTf/OrdTfDetail.aspx?` を含む（60 秒）**。続けて `#orderId` = `ids[20]`（**既定の 5 秒**） | 直書き：`ListCell(0, 0).Locator("a")` が見える → **`PostbackAsync(() => link.ClickAsync())`**。**URL の確かめは無い**。`#orderId` = `ids[20]`（**60 秒**） | `ClickOrderIdLinkAsync(ids[20])`：**`RowOf(ids[20])` の `td:first-child a`**（`a:text-is` で受注 ID が一致）が見える → `link.ClickAsync()` → URL が `OrdTfDetail.aspx?` を含む（60 秒）→ `#orderId` = `ids[20]`（60 秒） |
| 「一覧へ戻る」（**`#btnBack` は GET のリンク**〔`<a id="btnBack" href="OrdTf.aspx?back=1">`〕。POST は出ず、3 つとも待ち無しで押す） | `BackAsync()`：`#btnBack` が活性 → `page.ClickAsync("#btnBack")` → `#orderList` が見える（`Long`） | 直書き：同じ 3 つ | 直書き：`#btnBack` が活性 → `Loc("#btnBack").ClickAsync()` → `#orderList` が見える（`Long`） |
| 「復帰」の期待 | 「2 / 3 ページ」「全 60 件」→ 一覧 `Range(ids, 41, 22)` → `#pageNo` =「2」→ `ExpectNoRowsAsync` | 同 | 同 |
| `check` の分岐 | `== "前へ"` なら「前へ」、**それ以外はすべて「復帰」** | 同 | 同 |

**まとめ**：3 つの本体の差は、(1) `#messageArea` の行（Detail は常に 1 行・Edit は 1 行か空・Ship は任意）、(2) `afterDisplay`（Edit だけ）、(3) **操作の待ち方**（「前へ」の押し方・「復帰」のリンクの押し方・`#orderId` を待つ秒数・URL の確かめの有無）の 3 つ。(3) は確かめ（`Expect`）の差でなく待ちの差だが、**URL の確かめ（`OrdTfDetail.aspx?`）は Detail・Ship にあり Edit に無い**（Edit は `#orderId` = `ids[20]`（60 秒）で詳細に着いたことを確かめる）。Ship の「復帰」のリンクは `RowOf(ids[20])`（受注 ID の一致）、Detail・Edit は 1 行目（`Cell(0, 0)`）だが、直前の `ExpectListAsync(Range(ids, 21, 2))` が 1 行目の文字 = `ids[20]` を確かめているので、同じ要素を押す。**ケース 1 と違い、`#shipDialog` が閉じた確かめは補助に無い**（ケース 3 の子画面は別ウィンドウで、閉じた確かめは `IPage.IsClosed`・`context.Pages.Count` で呼び出し側が行う）。`MsgNotFound` の定数は 4 クラスとも同じ文言で、共通の補助は定数を持たず、呼び出し元が `MsgRow` を渡す。

### A.1.4 `OpenDetailFromLastPageAsync`・`RouteDeleteAfterFirstPostAsync`（Ship だけ）

| 補助 | 本体 | ケース 3 内の写し |
| --- | --- | --- |
| `OpenDetailFromLastPageAsync(ids)` | `ClickOrderIdLinkAsync(ids[0])`（Ship の private。`RowOf(ids[0])` のリンクが見える → `link.ClickAsync()` → URL が `OrdTfDetail.aspx?`〔60 秒〕→ `#orderId` = ids[0]〔60 秒〕）→ `#btnShip` が活性 | 無い（Ship だけ）。ただし `ClickOrderIdLinkAsync` は表の補助でなく、Ship の別の 4 か所（782・1793・1852・1867）と、補助内の 2 か所（2083・2116）も使うので**残す** |
| `RouteDeleteAfterFirstPostAsync(dlg, orderId, postNo)` | **子画面 `dlg`** に `RouteAsync("**/*", …)`：`dlg` の POST を数え（`Interlocked.Increment(ref routed) == postNo`）、`postNo` 番目の POST だけ `route.FetchAsync(MaxRedirects = 0)` → `TestData.DeleteOrder(orderId)` → `FulfillAsync(r)`。ほかは `ContinueAsync`。`PlaywrightException` は無視、ほかの例外は `hook.RecordAsync(ex, route, r)` | **ほぼ同じ本体が `OrdTfShipScreenTests` の既存のケースの中に直書きである**（1800〜1815。`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`。`target` が確定 1・取消 2、削除する受注 ID は `e.O`）。表の補助でないので**触らない**（A.6） |

状態：`routed`（クラスの `int` のフィールド。`SetUp` で 0 に戻す。上の直書きも同じフィールドを使う）と `hook`（クラスの `HookGuard`。`TearDown` が `hook.Error` を見る）。**ケース 1 と違い、`postNo` で何番目の POST かを選ぶ**（取消は確認を出す送信が 1 番目、「はい」が 2 番目）。

### A.1.5 操作の部品（共通にしない・読み方の確認）

- **`ClickAsync` は 3 通りの本体がある**：Detail・Ship・Scr は「`#sel` が活性 → `RunAndWaitForResponseAsync`（POST。60 秒）→ `WaitForLoadStateAsync(Load)`」。Edit は「`#sel` が活性 → `PostbackAsync`（A.1.3）」。**Report は待ち無しの普通の押し方**（`page.ClickAsync`）。表に無い補助なので**共通にしない**が、**共通の補助は自分の中に 1 つの待ち方を持つ**（A.2。Edit の `PostbackAsync` の形）。
- `SelectAsync`（見えるのを待って `SelectOptionAsync`）・`Loc`・`ListRows`/`Rows`・`ListCell`/`Cell`・`Long` は、クラスの基本の部品。共通の補助は同じ待ち（`Long`＝`LocatorAssertionsToBeVisibleOptions { Timeout = 60000 }`）を自分の中に持つ。

### A.1.6 窓（親 `page` と子画面 `dlg`）

- ケース 3 の出荷ダイアログは `ShowModalScreen` が開く別のウィンドウ（`context.Pages` の 2 つ目）。**子画面にも `#messageArea`・`#btnMain1`・`#btnMain2` がある**（`OrdTfShipScreenTests` のコメント）。一覧・詳細の確かめ（`#orderList`・`#orderId`・`#messageArea`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnBack`）は**すべて親 `page`**。
- 共通の補助は、**引数 `IPage page` を親として使い、子画面を渡させない**。`RouteDeleteAfterFirstPostAsync` だけ `IPage dlg`（子画面）を受ける（既存どおり）。呼び出し元が `page` と `dlg` を取り違えたとき、共通の補助が**渡された窓の要素を読む**こと（親を渡せば親の `#messageArea` を、`dlg` を渡せば `dlg` の `#orderList` が無いことを）を A.4 の V-11・V-12 で確かめる。

## A.2 共通の補助（名前・置き方・シグネチャ）

**ファイル**：`WebForms_Sample\WebForms_Sample.E2ETests\ListPageReturn.cs`（ケース 1 の `ListPageReturn.cs` と同じ名前・置き方：UTF-8 BOM・ファイルヘッダ〔バナー・クラス情報・更新履歴〕・`namespace WebForms_Sample.E2ETests`・`internal static class ListPageReturn`）。ヘッダに出どころ（この文書）を書く。`MessageRows`（`ExpectRowsAsync`・`ExpectNoRowsAsync`・`ErrorRow` ほか）と `HookGuard` は既存を使う。

**呼び替えの形**：5 クラスは `using static WebForms_Sample.E2ETests.ListPageReturn;` を足し、写しの private メソッドを消す。`Range(ids, 41, 22)` の呼び出しは**そのまま**（net48 に `System.Range` は無い）。ほかの補助の呼び出しは、**`page`（と必要なら `data`・`hook`）を先頭の引数に足す**。

| 共通の補助（`internal static`） | シグネチャ | 本体（写しの和） |
| --- | --- | --- |
| `Range` | `List<int> Range(List<int> ids, int topI, int bottomI)` | A.1.1 のとおり |
| `ExpectListAsync` | `Task ExpectListAsync(IPage page, IList<int> ids)` | `Expect(page.Locator("#orderList tbody tr")).ToHaveCountAsync(ids.Count)` → 各行の 1 列目の文字（A.1.1） |
| `OpenLastPageAsync` | `Task OpenLastPageAsync(IPage page, string k, List<int> ids)` | A.1.2：`GotoAsync("/Aspx/OrdTf/OrdTf.aspx")` → `#CustomerID` が見える → `SelectOptionAsync(k)` → `#btnMain1`・`#btnPageLast` を**ポストバックの待ち付きで押す** →「3 / 3 ページ」「全 41 件」→ `ExpectListAsync(page, [ids[0]])` |
| `OpenDetailFromLastPageAsync` | `Task OpenDetailFromLastPageAsync(IPage page, List<int> ids)` | A.1.4：`RowOf(ids[0])` のリンク → 詳細（URL・`#orderId`）→ `#btnShip` が活性 |
| `ExpectLastPageReturnAsync`（主） | `Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, Action afterDisplay, params MsgRow[] rows)` | A.1.3 の 3 つの和（`dialogClosed` の引数は**無い**＝子画面の確かめは補助の外のまま） |
| `ExpectLastPageReturnAsync`（`afterDisplay` なし） | `Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, params MsgRow[] rows)` | 主に `afterDisplay: null` で委譲する薄い版 |
| `RouteDeleteAfterFirstPostAsync` | `Task RouteDeleteAfterFirstPostAsync(IPage dlg, HookGuard hook, int orderId, int postNo)` | A.1.4：`dlg` の POST を数え、`postNo` 番目だけ DB に届かせてから受注を消して成功を返す。**`routed` は呼び出しごとのローカル変数**（`int routed = 0;`。ラムダが捕まえる）。クラスのフィールド `routed` は、直書きの 1800〜1815 が使うので残す。この補助は 1 つの `dlg` に 1 回だけ呼ぶ（今の 2 か所もそう。フィールドは `SetUp` で 0 に戻り、この仕掛けの前に数える POST は無い）ので、フィールド版と同じ動き |

**共通の補助の中の「押す」操作**（実装の決定）：**共通の補助は、ポストバックを起こす操作を `PostbackAsync`（A.1.3 の Edit の形：印 → POST の応答 → 印が消える）で押す**。**`PostbackAsync` で押すもの**：`#btnMain1`・`#btnPageLast`（`OpenLastPageAsync`）、`#btnPagePrev`（「前へ」。`OrdTf.aspx` の WebCustomButton）、一覧の受注 ID のリンク（「復帰」と `OpenDetailFromLastPageAsync`。ポストバックの後に Redirect する）。**押さないもの**：`#btnBack`（「一覧へ戻る」）は GET のリンク（`OrdTfDetail.aspx` の `<a id="btnBack" href="OrdTf.aspx?back=1">`。POST が出ない）なので `PostbackAsync` を通さない（通すと POST の応答を 60 秒待って時間切れになり、「復帰」の 17 ケースが落ちる）。今の 3 つの写しと同じに、**活性を待つ → 押す → `#orderList` が見えるのを `Long` で待つ**。理由：Edit の形が一番強い（新しい文書に替わるまで待つ）。Detail・Ship の「POST の応答＋ Load」は、押す前の画面に対する `Expect` が古い画面で先に通る余地を残すが、Edit の形はそれを塞ぐ。**待ちが強くなるだけで、`Expect` の確かめは変わらない・減らない**（A.3 に Detail・Ship の呼び出し元ごとに書いた）。「復帰」のリンクは `PostbackAsync` の中で押し、さらに**URL の確かめ**（Detail・Ship にあり Edit に無い。A.3 の「増える」）と `#orderId` = `ids[20]`（60 秒）を行う。

**どの引数の既定値も、確かめを黙って外さない**（`ExpectLastPageReturnAsync`）：
- `rows`：`params` なので省略すると**空＝「`#messageArea` が空」を確かめる**（厳しい向き）。Edit の `notFoundRow = false` は「行なし」、`true` は `ErrorRow(MsgNotFound)`。Detail は常に `ErrorRow(MsgNotFound)`。
- `afterDisplay`：主の版では必須（`null` 可）。薄い版（省略）は「何も実行しない」＝今の Detail・Ship と同じ。実行する位置は今の Edit と同じ（`#pageNo` の確かめの直後・「前へ」「復帰」の分岐の前）。
- `check`：`"前へ"` なら「前へ」、**それ以外は「復帰」**（今の 3 つの写しと同じ）。タイプミスの `check` が黙って「復帰」になるのを避けるため、`"前へ"`・`"復帰"` 以外は `Assert.Fail` する（アプリへの確かめでなく、引数の確かめ。今の呼び出しは全部 2 値なので、挙動は変わらない）。
- 受注の追加（「復帰」の仕込み）は、**呼び出し元の `data`（`TestData` の実体）に作らせる**（後片付けは `data` が登録している）。

**呼び替えの数**（目安）：`ExpectListAsync(` → `ExpectListAsync(page, `（Scr 45・Report 8・Detail 25・Edit 2 の呼び出し行。補助内の行は補助ごと移る）／`OpenLastPageAsync(`（Edit 5・Ship 9）／`ExpectLastPageReturnAsync(` の引数（Detail 3・Edit 5・Ship 9）／`OpenDetailFromLastPageAsync(`（Ship 6）／`RouteDeleteAfterFirstPostAsync(`（Ship 2。`dlg, hook, orderId, postNo`）。**Detail の `ClickOrderIdAsync`・`ExpectPageAsync`・`BackAsync`、Ship の `ClickOrderIdLinkAsync`・`ExpectNoDialogAsync`・`ExpectDialogClosedAsync`・`ExpectParentReloadedAsync` は表に無く、補助の外でも使うので残す**。

## A.3 呼び出し元ごとの、共通化の前と後の確かめ（減るものが無いことの表）

**結論：確かめ（`Expect`・`Assert`）が減る呼び出し元は無い。確かめが増える呼び出し元が 1 つある**（Edit の `ExpectLastPageReturnAsync` の「復帰」。A.3.4）。待ちの強さは、Detail・Ship の「前へ」・リンクの押し方で強くなる（確かめは増えない）。

### A.3.1 `ExpectListAsync`・`Range`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfScreenTests` の呼び出し 45（`検索_*`・`ページ切替_*`・`ページ番号_*` など。`Range` 25） | `#orderList tbody tr` の件数＝ids の件数・各行の 1 列目の文字＝ids[i]（待ちは既定の 5 秒） | 同じ（同じ Locator・同じ順の `Expect`・同じ待ち） | 変わらない |
| `OrdTfReportScreenTests` の呼び出し 8（`帳票_*`・`戻る_*` など。`Range` 6） | 同じ | 同じ | 変わらない |
| `OrdTfDetailScreenTests` の呼び出し 25（`詳細_*`・`一覧_*` など。`Range` 16。`RangeAsc` は別） | 同じ | 同じ | 変わらない |
| `OrdTfEditScreenTests` の呼び出し 2（`顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ`・`保存_編集で消されていたらERR_NOTFOUNDで一覧へ`。`Range` 2） | 同じ（Locator の名前が `ListRows`・`ListCell`。実体は同じ） | 同じ | 変わらない |
| `OrdTfShipScreenTests`（直の呼び出しは 0。補助内の 4 つは A.3.2・A.3.3 の補助が移る） | — | — | — |

### A.3.2 `OpenLastPageAsync`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfEditScreenTests` の 5 つ（`キャンセル_登録で…`・`顧客選択_ERR_NOTFOUND…`・`商品選択_ERR_NOTFOUND…`・`保存_ERR_NOTFOUND…`・`編集_読み込みのERR_NOTFOUND…`） | 一覧を K で検索（`#btnMain1` を `PostbackAsync` で）→ `#btnPageLast`（同）→「3 / 3 ページ」「全 41 件」・一覧 1 行 = `ids[0]` | 同じ（`#btnPageLast` も `PostbackAsync`＝今と同じ） | 変わらない |
| `OrdTfShipScreenTests` の 9 つ（NP 系の `表示_*`・`確定_*`・`取消_*`・`閉じる_*`） | 同じ（押す操作は「POST の応答＋ Load」） | 同じ確かめ（押す操作は `PostbackAsync`＝待ちが強くなる） | 変わらない（確かめ）。待ちだけ強い |

### A.3.3 `ExpectLastPageReturnAsync`（各呼び出し元は 2 ケース。「前へ」「復帰」とも）

| 呼び出し元 | 前に確かめていたこと（Expect の並び） | 後に確かめること（共通の補助への引数） | 増減 |
| --- | --- | --- | --- |
| `OrdTfDetailScreenTests` の 3 つ（`詳細_読み込みの…`・`削除_ERR_NOTFOUNDで…`・`詳細の編集_ERR_NOTFOUNDで…`） | `#orderList`（`Long`）・`#orderId` 0 件・**`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行**・`#CustomerID`・「2 / 2 ページ」「全 40 件」・一覧・`#pageNo`・「前へ」：…／「復帰」：リンク → URL（60 秒）→ `#orderId`（5 秒）→ `#btnBack` → `#orderList`（`Long`）→ … | `rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` なし。同じ並び。**「復帰」の `#orderId` の待ちは 60 秒になる**（長くなるだけ） | 変わらない（確かめ） |
| `OrdTfEditScreenTests` `キャンセル_登録で…` | 同じ並び・**`#messageArea` が空**（`notFoundRow = false`）・`afterDisplay` なし | `rows` なし（空）・`afterDisplay` なし | 変わらない |
| 同 `顧客選択_ERR_NOTFOUND…`・`商品選択_ERR_NOTFOUND…`・`編集_読み込みのERR_NOTFOUND…` | 同じ並び・`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行（`notFoundRow = true`） | `rows = [ErrorRow(MsgNotFound)]` | 変わらない（「復帰」は A.3.4 の URL が増える） |
| 同 `保存_ERR_NOTFOUND…` | 同じ並び・1 行・**`afterDisplay` = `Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(40))`** | `rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` = **同じ `Assert`**（呼び出し元のラムダ。位置も同じ） | 変わらない（「復帰」は A.3.4 の URL が増える） |
| `OrdTfShipScreenTests` の NP-1〜NP-7（`表示_一覧から`・`表示_詳細から`・`確定_一覧から`・`確定_詳細から`・`取消_一覧から`・`取消_詳細から`・`閉じる_詳細の再読み込みの…`）の 7 つ | `#orderList`（`Long`）・`#orderId` 0 件・**`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行**・（以下同じ並び）。**補助の外で**：`表示_*` は `ExpectNoDialogAsync()`、`確定_*`・`取消_*` は `ExpectDialogClosedAsync(dlg)`・`ExpectParentReloadedAsync()`、`閉じる_*` は `ExpectParentReloadedAsync()` | `rows = [ErrorRow(MsgNotFound)]`。**補助の外の確かめは呼び出し元にそのまま残す**（`ExpectNoDialogAsync()` などは消さない） | 変わらない |
| 同 NP-8・NP-9（`確定_詳細の再読み込みの…完了の知らせも出す`・`取消_詳細の再読み込みの…`）の 2 つ | 同じ・`#messageArea` = `ErrorRow(MsgNotFound)` ＋ `InfoRow("受注 ID … の出荷情報を更新しました。" / "…を取り消しました。")` の 2 行。補助の外：`ExpectDialogClosedAsync(dlg)`・`ExpectParentReloadedAsync()` | `rows = [ErrorRow, InfoRow]`（今と同じ 2 行）。補助の外の確かめは残す | 変わらない |

### A.3.4 確かめが増える呼び出し元と、「増えた期待 → それを落とす壊し方」

| 呼び出し元 | 増える確かめ | 理由 | 増えた期待 → 落とす壊し方 |
| --- | --- | --- | --- |
| `OrdTfEditScreenTests` の `ExpectLastPageReturnAsync` の「復帰」5 ケース（`キャンセル_登録で…`・`顧客選択_ERR_NOTFOUND…`・`商品選択_ERR_NOTFOUND…`・`保存_ERR_NOTFOUND…`・`編集_読み込みのERR_NOTFOUND…` の「復帰」） | 先頭行のリンクを押した後、**URL が `/Aspx/OrdTf/OrdTfDetail.aspx?` を含む**（60 秒）こと | Detail・Ship の写しにある確かめが、Edit に新しく当たる。詳細に着いたことは、Edit が今も `#orderId` = `ids[20]`（60 秒）で確かめているので、通る見込み | **V-15**（共通の補助の URL の正規表現を一時に誤った値にして、Edit の「復帰」が URL の行で落ちること。時間切れの形〔60 秒〕なので 1 ケースだけ流す。A.4） |

**そのほかに増えるもの**：Ship の 6 つの `OpenDetailFromLastPageAsync` の呼び出し元と、Detail の「復帰」には、**無い**（Ship の `ClickOrderIdLinkAsync` と同じ確かめを共通の補助が持つので、Ship は変わらない。Detail の「復帰」の `#orderId` は待ちが 5 秒 → 60 秒になるだけ）。

### A.3.5 `OpenDetailFromLastPageAsync`・`RouteDeleteAfterFirstPostAsync`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfShipScreenTests` の 6 つ（NP-2・4・6・7・8・9） | `ClickOrderIdLinkAsync(ids[0])`（リンク → URL → `#orderId` = `ids[0]`）→ `#btnShip` が活性 | 同じ | 変わらない |
| `OrdTfShipScreenTests` の NP-8（`postNo` 1）・NP-9（`postNo` 2） | `dlg` の `postNo` 番目の POST だけ捕まえ、コミットの後に受注を消して成功を返す・仕掛けの中の例外を `hook` に控え、`TearDown` で失敗にする | 同じ（`routed` がローカルになるだけ。`hook`・`postNo` は同じ） | 変わらない |

**減る形：無し**。したがって共通化をやめる案・`Expectation-Change:`（確かめを減らす理由）は無い。

## A.4 段 2 の確かめ：共通の補助が読む先が正しいこと（Red の段。既存の画面で確かめる）

「テストの補助（窓・要素の探し方）を変えたら、変えた補助で読む先が正しいこと（同じ名前の要素が別の窓にあっても取り違えない）を、Red の段で既存の画面を使って確かめる」を、次のとおり当てる。**共通の補助にわざと違う値を渡して（一時の変更）、意図した行で落ちること**を、**呼び出し元のクラスごとに**確かめる。落ちた行・`But was:` は A.7 に写す。ケース 1 で分かったことを使う：**遷移の途中で `ToHaveCountAsync(0)` が一瞬満たされて空振りする形を避け、読む先が確かに在る安定した状態で補助を呼ぶ**。**時間切れで落ちる形（`#orderList` が見えない・URL に着かない。`Long`＝60 秒）は 1 ケースが約 65 秒かかるので避け、使うなら 1 ケースに絞る**（40 回目のケース 3 の実測）。

| # | 確かめること | 一時の変更（呼び出し元・渡す値） | 落ちるはずの行・値 | 走らせる範囲 |
| --- | --- | --- | --- | --- |
| V-1 | `ExpectListAsync`（Scr）が一覧の件数を読む | `OrdTfScreenTests.検索_すべての条件の指定` の最初の呼び出し（`new[] { hit }`）を `new[] { hit, hit }` に | `Rows` の件数：`expected count '2'／But was: '1'` | Scr の 1 ケース |
| V-2 | 同（Report） | `OrdTfReportScreenTests.戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される` の最初の `Range(ids, 5, 1)` に 1 件足す | `expected count '6'／But was: '5'` | Report の 1 ケース |
| V-3 | 同（Detail）。**1 列目のセルを読んでいること** | `OrdTfDetailScreenTests.詳細_存在しない受注は一覧へ戻りエラーを表示する` の最初の呼び出しで、先頭 2 件を入れ替える | `Cell(0, 0)` の文字：`expected text '<ids[3]>'／But was: '<ids[4]>'` | Detail の 1 ケース |
| V-4 | 同（Edit。写しの `ListRows`/`ListCell` → 共通では `page.Locator` 直） | `OrdTfEditScreenTests.顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ` の `Range(ids, 5, 1)` → `Range(ids, 5, 2)` | `expected count '4'／But was: '5'` | Edit の 1 ケース |
| V-5 | `OpenLastPageAsync` が**一覧の `#totalCount`** を読む（Edit・Ship） | 共通の補助の `全 41 件` → `全 42 件` | `#totalCount`：`expected text '全 42 件'／But was: '全 41 件'`。Edit `編集_読み込みのERR_NOTFOUND…`（2）・Ship `表示_一覧からERR_NOTFOUND…`（2）。**呼び出し元ごとに別の run** | Edit 1・Ship 1 |
| V-6 | 同 **`#pageInfo`** | `3 / 3 ページ` → `2 / 3 ページ` | `expected text '2 / 3 ページ'／But was: '3 / 3 ページ'`。同じ 4 ケース | Edit 1・Ship 1 |
| V-7 | `ExpectLastPageReturnAsync` が親の `#messageArea` の行を読む | Detail `詳細_読み込みの…`・Edit `顧客選択_ERR_NOTFOUND…`：`rows` を空にする。Ship `表示_一覧から…`：`rows` を `InfoRow("x")` にする | Detail・Edit：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。Ship：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（Error から判定する） | Detail・Edit・Ship 各 1（2 ケース） |
| V-8 | 同 `#CustomerID`（一覧の入力欄） | Ship `確定_一覧から…` の補助への `k` を `k + "x"` | `expected to have value '<k>x'／But was: '<k>'` | Ship 1（2 ケース） |
| V-9 | 同 一覧の行（`Range(ids, 21, 2)`） | Ship `確定_詳細から…` の補助への `ids` を反転した別のリストに | 1 列目の文字が違う | Ship 1 |
| V-10 | **`afterDisplay` が呼ばれ、位置が `#pageNo` の後**（Edit だけ） | `OrdTfEditScreenTests.保存_ERR_NOTFOUND…` の `Is.EqualTo(40)` → `Is.EqualTo(41)` | `Expected: 41／But was: 40`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる） | Edit 1（2 ケース） |
| V-11 | **窓**：補助が**親の `#messageArea`** を読み、子画面の同名の領域を読まない | Ship `確定_在庫不足は子画面に留まりエラーを出す` の、`ExpectRowsAsync(dlg.Locator("#messageArea"), ErrorRow(MsgShort + …))` の直後（**子画面にエラー 1 行・親の領域は空・親の一覧は安定**）に一時の行：`ExpectLastPageReturnAsync(page, data, e.K, <41 個の 0 のリスト>, "前へ", ErrorRow(MsgShort + data.ProductNames[e.P2]))` | 親の `#messageArea`：`行の数が違う（期待 1：Error:在庫が不足しています：…／実際 0：[]）`（子画面の行を読んでいれば、ここは通って後ろの `#CustomerID` などで落ちる） | Ship 1 ケース |
| V-12 | **窓**：補助が**渡した窓**を読む | 同じ位置（子画面が開いている）に一時の行：`ExpectListAsync(dlg, new List<int> { e.O })`（親を渡した場合は通る） | `Rows` の件数（子画面に `#orderList` は無い）：`expected count '1'／But was: '0'`（5 秒） | Ship 1 ケース（V-11 と別の組み立て） |
| V-13 | **`#orderId` が 0 件**（一覧の `#orderId` と詳細の同名の要素の取り違え。`ToHaveCountAsync(0)` が空振りしていないこと） | Ship `表示_詳細から…` の `OpenDetailFromLastPageAsync` の直後（**詳細が開いて安定した状態**）に一時の行：`ExpectLastPageReturnAsync(page, data, k, ids, check, ErrorRow(MsgNotFound))`。**この run だけ**共通の補助の先頭の `#orderList` が見える（`Long`）の行を一時に外す（時間切れの 60 秒を避ける） | `#orderId` の `ToHaveCountAsync(0)`：`expected count '0'／But was: '1'`（5 秒） | Ship 1（2 ケース） |
| V-14 | `RouteDeleteAfterFirstPostAsync` が**渡した受注 ID** で動く（`postNo` は、NP-8〔`postNo` 1〕と NP-9〔`postNo` 2〕が通ることで示す。`postNo` を無視して最初の POST を捕まえると、NP-9 は `#messageArea` がエラー 1 行だけになって落ちる） | Ship `確定_詳細の再読み込みの…完了の知らせも出す` の `ids[0]` → `ids[1]`（`ids[0]` が消えず、詳細の再読み込みが成功して詳細に残る）。**「前へ」の 1 ケースだけ流す** | 補助の先頭の `#orderList` が見える（`Long`）で落ちる（詳細に `#orderList` は無い）。**時間切れの形（約 65 秒）なので 1 ケースに絞る** | Ship 1 ケース（約 70 秒） |
| V-15 | **URL の確かめ**（A.3.4 の増えた期待） | 共通の補助の「復帰」の URL の正規表現を `…\/Nope\.aspx\?` にする。Edit `編集_読み込みのERR_NOTFOUND…` の「復帰」の 1 ケースだけ流す | 「復帰」のリンクを押した後の `ToHaveURLAsync`（60 秒の時間切れ）：`Page URL expected to match regex …Nope…／Actual …OrdTfDetail.aspx?id=…`。**時間切れの形（約 65 秒）なので 1 ケースに絞る** | Edit 1 ケース（約 70 秒） |
| V-16 | `RouteDeleteAfterFirstPostAsync` の仕掛けの中の例外が `hook` に控えられ、`TearDown` で失敗にする | 共通の補助の `route.FetchAsync` の直後に `throw new InvalidOperationException("v-16");`。Ship `確定_詳細の再読み込みの…` の「前へ」の 1 ケース | **2 つの失敗**：(1) 本体：受注が消えず詳細に残るので、補助の `#orderList` が見える（`Long`）で落ちる（約 65 秒）。(2) `TearDown`：`仕掛け（確定・取消の route）の中で例外が起きた：…v-16` | Ship 1 ケース（約 70 秒） |

- **確かめの順**：一時の変更は、(1) V-1〜V-4・V-7〜V-10（呼び出し側の値の変更。1 回の組み立てで全部入れてよい。run はクラスごと）、(2) V-5・V-6（共通の補助の定数。1 つずつ変えて組み直す）、(3) V-11（呼び出し側の一時の行）、(4) V-12（同。V-11 と同じ位置なので別の組み立て）、(5) V-13（一時の行＋共通の補助の `#orderList` の行を外す）、(6) V-14（呼び出し側の値）、(7) V-15（共通の補助の定数）、(8) V-16（共通の補助の `throw`）。**戻した後は、戻したファイルの更新時刻を今にして組み直し、各クラスの該当のケースが通ることを確かめる**。壊す前後で `md5` を取る。組み立ての終了コードとエラーの数を読んでから流す。
- **これらは壊す確かめでなく「読む先の確かめ」**。A.3.4 の増えた期待は V-15 で示す。

## A.5 段 2 で流すクラスと、流しの分け方・長さの見積もり

**補助を使う全クラス**（`WebForms_Sample.E2ETests` の E2E は 5 クラスで全部）：`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`。**全件に近い（この 5 クラスで E2E の全件）。全件の流しは、レビュー役の最後の 1 回だけ**。実装役が流すのは、この 5 クラスを分けて（クラスごとに別のコマンド）。B層のテストは流さない（B層を変えない）。

**件数**（`dotnet test --no-build --list-tests --filter "FullyQualifiedName~.<クラス>."` で数えた。2026-12-19。`verify` の `9bd165a`。**テストの DLL が最新か**は段 2 の組み立てで数え直す）：Scr 94・Report 27・Detail 52・Edit 111・Ship 94。**合計 378**（`--list-tests` の全体 378 と一致）。

**1 件あたりの時間**：40 回目のケース 3 の全件の流し（E2E 378 件＋B層 382 件）が約 33 分 42 秒 → E2E は **1 件約 5 秒**（ケース 1 の約 3 秒より遅い。子画面・ポストバックの待ちが多い）。**1 回 2 分ほど＝約 24 件**。

**分け方**（クラスごとに別のコマンド。テストの名前の「最初の `_` の前」で分ける。**`Name~` は部分一致なので、各回の件数を `--list-tests --filter` で数え、分けた回の合計がクラスの件数と一致することを確かめてから流す**。重なる・漏れるなら、`Name!~` で除く書き方に直す。最後の回は、ほかの回の `Name!~` の積にして漏れを防ぐ）：

| 回 | クラス | 絞り（予定。件数は段 2 で数え直す） | 件数の見込み | 長さの見込み |
| --- | --- | --- | --- | --- |
| 1 | Scr | `ページ番号_`（24） | 24 | 約 2 分 |
| 2 | Scr | `並べ替え_`（20）＋`初期表示_`（3）＋`一覧_`（2） | 25 | 約 2 分 10 秒 |
| 3 | Scr | `検索_`（13）＋`送信_`（10）＋`新規登録_`（2） | 25 | 約 2 分 10 秒 |
| 4 | Scr | 上の 3 つ以外（`メッセージ_`7・`クリア_`7・`ページ切替_`6） | 20 | 約 1 分 40 秒 |
| 5 | Report | `帳票_`（14）＋`戻る_`（3） | 17 | 約 1 分 25 秒 |
| 6 | Report | 上以外（`横断_`5・`印刷_`5） | 10 | 約 50 秒 |
| 7 | Detail | `詳細_`（18）＋`詳細の編集_`（6） | 24 | 約 2 分 |
| 8 | Detail | 上以外（`削除_`16・`一覧_`7・`次の操作_`4・`クリア_`1） | 28 | 約 2 分 20 秒 |
| 9 | Edit | `保存_`の前半（`保存_`34 のうち約 17。名前の途中の語〔例 `ERR_`・`出荷`・`受注日`・`入力途中`〕で分ける。段 2 で件数を数えて決める） | 約 17 | 約 1 分 30 秒 |
| 10 | Edit | `保存_`の後半（残り約 17） | 約 17 | 約 1 分 30 秒 |
| 11 | Edit | `編集_`（19）＋`日付入力途中_`（6）（`保存_`を除く） | 25 | 約 2 分 10 秒 |
| 12 | Edit | `キャンセル_`（11）＋`顧客選択_`（10） | 21 | 約 1 分 45 秒 |
| 13 | Edit | `商品選択_`（9）＋`在庫超過_`（6）＋`送料_`（5） | 20 | 約 1 分 40 秒 |
| 14 | Edit | 上以外（`明細の再計算_`4・`警告_`2・`登録_`2・`明細行削除_`2・`明細行追加_`1） | 11 | 約 55 秒 |
| 15 | Ship | `確定_`の前半（`確定_`33 のうち約 16。名前の途中の語で分ける） | 約 16 | 約 1 分 20 秒 |
| 16 | Ship | `確定_`の後半（約 17） | 約 17 | 約 1 分 25 秒 |
| 17 | Ship | `取消_`（15）＋`子画面_`（3）＋`出荷_`（2）（`確定_`を除く。`確定_取消_…` は `確定_` の回） | 20 | 約 1 分 40 秒 |
| 18 | Ship | `閉じる_`（18）＋`一覧_`（4）＋`詳細_`（3）（`確定_` を除く） | 25 | 約 2 分 10 秒 |
| 19 | Ship | `表示_`（16）（`確定_`・`取消_`・`閉じる_` を除く） | 16 | 約 1 分 20 秒 |

合計 19 回・約 33 分（件数の合計 378 が `--list-tests` の全体と一致）。**2 分を大きく超える回が出たら、その場で分け直して記録する**。各回の前に、起動の前の確かめ（テストのプロセスの残り・外の E2E・物理メモリの空き 2 GB 以上）を**流しと別のコマンドで**行って結果を読み、各回の後に、外の E2E のプロセスの起動時刻（`CreationDate`）を流しの範囲と比べる（途中に始まっていたら、その回は無効）。テストのデータは、始めと終わりに `scripts/db-counts.ps1`（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。

**消した写しが残っていないことの確かめ（呼び替えの前後で件数を取る）**：同名の private が残ると、`using static` より先に選ばれ、共通の補助を通らずに全部通ってしまう。5 クラスで `grep -cE "private .*\b(Range|ExpectListAsync|OpenLastPageAsync|ExpectLastPageReturnAsync|OpenDetailFromLastPageAsync|RouteDeleteAfterFirstPostAsync)\(" WebForms_Sample/WebForms_Sample.E2ETests/OrdTf*ScreenTests.cs`（**パスはスラッシュ**。Git Bash ではクォートしない `\` が消える。Grep の道具を使うなら、パスを `WebForms_Sample\WebForms_Sample.E2ETests`・glob を `OrdTf*ScreenTests.cs` にして同じ式を流す）。**呼び替えの前の件数**（2026-12-19 に取った。式が効いている＝0 件でない）：Scr 2・Report 2・Detail 3・Edit 4・Ship 6（合計 17）。**呼び替えの後は 0 件であること**を確かめ、前後を A.7 に並べて書く（段 2 で、呼び替えの前にもう一度同じ式で取り直して書く）。除くのは名前を挙げたものだけ：`RangeAsc`（Detail。式に当たらない）・`ExpectPageAsync`（式に入っていない）・`ClickOrderIdLinkAsync`・`ClickOrderIdAsync`（残す）。旧形の呼び出し（`page` の無い `ExpectListAsync(ids)`・`OpenLastPageAsync(k, ids)` など）が 0 件であることも `grep` で確かめる。

**A.4 の読む先の確かめの流しの分け方と長さの見積もり**（値で落ちる形は 1 ケース約 8〜10 秒＋起動。時間切れの形〔`#orderList` が見えない・URL に着かない〕は約 65 秒で、1 ケースに絞る）：

| 回 | 内容 | 落ちるケース数 | 長さの見込み |
| --- | --- | --- | --- |
| a | V-1（Scr）1 件 | 1 | 約 30 秒 |
| b | V-2（Report）1 件 | 1 | 約 30 秒 |
| c | V-3・V-7（Detail）：1＋2 件 | 3 | 約 50 秒 |
| d | V-4・V-7・V-10（Edit）：1＋2＋2 件 | 5 | 約 1 分 20 秒 |
| e | V-7・V-8・V-9（Ship）：2＋2＋2 件 | 6 | 約 1 分 20 秒 |
| f | V-5（共通の補助の `全 42 件`）：Edit 2 件・Ship 2 件（クラスごとに 1 回） | 4（2 回） | 各約 40 秒 |
| g | V-6（`2 / 3 ページ`）：同じ | 4（2 回） | 各約 40 秒 |
| h | V-11（Ship 1 件） | 1 | 約 30 秒 |
| i | V-12（Ship 1 件。別の組み立て） | 1 | 約 30 秒 |
| j | V-13（Ship 2 件。共通の補助の `#orderList` の行を外す） | 2 | 約 50 秒 |
| k | V-14（Ship 1 件。時間切れの形） | 1 | 約 70 秒 |
| l | V-15（Edit 1 件。時間切れの形） | 1 | 約 70 秒 |
| m | V-16（Ship 1 件。時間切れの形） | 1 | 約 70 秒 |

合計 約 15 回・各 2 分未満。

## A.6 範囲外で見つけたもの（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）

**O-1 以外の E2E の不足は、A の比較の中で読んだ範囲では見つからなかった**（A で読んだのは補助の本体と、それを呼ぶ周りだけ。道の洗い出しは B の段 1）。

**範囲の表に無い補助の写し**（共通にしない。ケース 3 で見つけたもの）：

| 見つけたもの | どこに | 備考 |
| --- | --- | --- |
| `ClickAsync` | Scr・Detail・Ship は「POST の応答＋ Load」、**Edit は `PostbackAsync`**、**Report は待ち無し** | **本体が違う（待ち方）ので、写しではない**。共通にするなら待ち方をそろえる判断が要る（A.2 の共通の補助は Edit の形） |
| `ClickOrderIdAsync(int row)` | Scr:1522・Report:194・Detail:197 | 1 行目のリンクを押して URL を待つ。Ship の `ClickOrderIdLinkAsync`（`RowOf` ＋ URL ＋ `#orderId`）とは別の形 |
| `ExpectPageAsync(string pageInfo, string totalCount)` | Report:210・Detail:214。Edit・Ship は直書き | Scr:733 の同名は**別物**（`ExpectPageAsync(List<int> order, int p, int pages)`）。共通にするなら名前の衝突に注意 |
| `ExpectDefaultListAsync()` | Report:225・Detail:237 | 同じ本体かは比べていない（引き継ぐ） |
| `OpenListAsync`・`OpenAndSearchAsync`・`ListSearchAsync`・`BackAsync` | Detail・Report／Edit・Ship／Detail だけ（`BackAsync`） | 同じ手順（`GotoAsync` → 顧客を選ぶ → 検索）。Detail の `BackAsync` は Edit・Ship の「復帰」に直書きの同じ 3 手順 |
| 出荷の route の仕掛けの直書き | `OrdTfShipScreenTests:1800〜1815`（`RouteDeleteAfterFirstPostAsync` とほぼ同じ本体。`target`・`e.O`） | 共通の補助を呼べる形。**表の補助でない（既存のケースの本体）ので触らない** |
| `RowOf`・`NumRe`・`Long`/`LongUrl`/`SlowVisible`・`MsgNotFound` の定数・`SelectAsync` | 複数クラス | 基本の部品。共通のファイルに出すかは別の回 |
| `RangeAsc` | Detail だけ（写しではない） | 共通にするほどの写しがない |
| Detail の「最後のページを開く」の直書き（`OpenAndSearchAsync` → `ClickAsync("#btnPageLast")` → `ExpectPageAsync("3 / 3 ページ", "全 41 件")` → `ExpectListAsync([ids[0]])`） | Detail の複数箇所 | `OpenLastPageAsync` と近い。**この回で置き換えると待ち方が変わる**（`ClickAsync` が「POST の応答＋ Load」→ `PostbackAsync`）ので、置き換えない（別の回） |

**仕様の決定の候補：0 件**。

## A.7 段 2 の記録（実装役。2026-12-19〜20。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `0c00893` の上）

### A.7.1 変えたファイル

- 新規：`WebForms_Sample.E2ETests\ListPageReturn.cs`（UTF-8 BOM・ファイルヘッダ・`internal static class ListPageReturn`。SDK 形式の csproj なので csproj は変えていない）。A.2 のシグネチャのとおり（`Range`・`ExpectListAsync`・`OpenLastPageAsync`・`OpenDetailFromLastPageAsync`・`ExpectLastPageReturnAsync`〔2 つ〕・`RouteDeleteAfterFirstPostAsync(dlg, hook, orderId, postNo)`）。中の private：`Long`・`DetailUrl`・`PostbackAsync`・`ClickAsync`・`ClickOrderIdLinkAsync`。**`#btnBack` は `PostbackAsync` を通さず、活性を待つ → `page.ClickAsync` → `#orderList` が見える（`Long`）**（A.2 の 108 行のとおり）。
- 変更：`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`（`using static ListPageReturn;` を足し、写しの private を消し、呼び出しを呼び替えた。`git diff --stat`：5 ファイルで 125 行足し・372 行消し。`--ignore-cr-at-eol` でも同じ）。消した写し：Range×5・ExpectListAsync×5・OpenLastPageAsync×2・ExpectLastPageReturnAsync×3・OpenDetailFromLastPageAsync・RouteDeleteAfterFirstPostAsync。**残したもの**：`RangeAsc`・`ExpectPageAsync`・`ClickOrderIdAsync`（Scr・Report・Detail）・`BackAsync`・Ship の `ClickOrderIdLinkAsync`（別の 4 か所が使う）・`ExpectNoDialogAsync`・`ExpectDialogClosedAsync`・`ExpectParentReloadedAsync`・Ship の `routed` フィールド（1800〜1815 の直書きが使う）・Edit の `ListSearchAsync`・`PostbackAsync`・`ClickAsync`。
- 既存のケースの `Expect`・`Assert`・`[Basis]`・`[Test]`・`[TestCase]` は消していない・弱めていない（呼び出し行の引数が変わっただけ）。写しの中の `Expect` の行は共通の補助へ移った（`git diff` の削除の行のうち `Expect(`・`Assert.` を含むのは 50 行。すべて移った写しの中。コミットの文面は `Expectation-Change:`〔移動。確かめは減らない〕を付ける）。Ship の見出しコメント 1 行（「補助は … の写し」）を「補助は ListPageReturn.cs」に直した。
- 呼び替えの対応：Detail の 3 呼び出し＝`rows = [ErrorRow(MsgNotFound)]`／Edit の `notFoundRow = false`＝`rows` なし・`true`＝`ErrorRow(MsgNotFound)`、`afterDisplay` は同じラムダ（`保存_ERR_NOTFOUND…`）／Ship の 9 呼び出し＝`rows` はそのまま（補助の外の `ExpectNoDialogAsync` などは呼び出し元に残した）。

### A.7.2 消した写しが残っていないことの grep（A.5）

`grep -cE "private .*\b(Range|ExpectListAsync|OpenLastPageAsync|ExpectLastPageReturnAsync|OpenDetailFromLastPageAsync|RouteDeleteAfterFirstPostAsync)\(" OrdTf*ScreenTests.cs`（`WebForms_Sample/WebForms_Sample.E2ETests` で。パスはスラッシュ）：

| クラス | 呼び替えの前（23:42） | 呼び替えの後（00:3x） |
| --- | --- | --- |
| OrdTfScreenTests | 2 | 0 |
| OrdTfReportScreenTests | 2 | 0 |
| OrdTfDetailScreenTests | 3 | 0 |
| OrdTfEditScreenTests | 4 | 0 |
| OrdTfShipScreenTests | 6 | 0 |

前の合計 17 が 0 件になった（前が 0 件でないので、式は効いている）。旧形の呼び出し（`ExpectListAsync(ids`・`OpenLastPageAsync(k`・`OpenDetailFromLastPageAsync(ids` など `page` の無い形）：0 件。

### A.7.3 組み立て

`dotnet build WebForms_Sample.E2ETests.csproj`：終了コード 0・エラー 0・警告 13（既存の `NoWaitAfter` など）。Web のプロジェクトは変えていないので、組み直していない（IIS Express が既存の組み立てを使う）。一時の変更の前後のたびに、終了コードとエラーの数を読んでから流した（すべて 0）。

### A.7.4 既存のケースの流し（全 5 クラス・19 回。すべて合格・揺れ 0）

始めの件数（23:45）：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。起動の前の確かめ（別のコマンド）：テストのプロセス 0・外の E2E 0・物理メモリの空き 約 7.5〜8.1 GB。毎回の後に同じ確かめをして、外の E2E の起動が見つからなかったので、無効な回は無い（確かめは回の前後の 1 コマンドで、回の間に始まって終わったものは見えない）。件数は `--list-tests --filter` で数えてから流した（合計 378＝全体）。

| 回 | クラス・絞り | 件数 | 結果 | 流しの時刻（壁） | テストの所要 |
| --- | --- | --- | --- | --- | --- |
| 1 | Scr `ページ番号_` | 24 | 合格 24 | 23:45:22〜23:47:20 | 1 m 25 s |
| 2 | Scr `並べ替え_`・`初期表示_`・`一覧_` | 25 | 合格 25 | 23:47:32〜23:49:09 | 1 m 17 s |
| 3 | Scr `検索_`・`送信_`・`新規登録_` | 25 | 合格 25 | 23:49:22〜23:51:22 | 1 m 40 s |
| 4 | Scr 上の 7 つ以外 | 20 | 合格 20 | 23:51:30〜23:52:58 | 1 m 7 s |
| 5 | Report `帳票_`・`戻る_` | 17 | 合格 17 | 23:53:06〜23:54:03 | 37 s |
| 6 | Report 上以外 | 10 | 合格 10 | 23:54:11〜23:55:00 | 28 s |
| 7 | Detail `詳細_`・`詳細の編集_` | 24 | 合格 24 | 23:55:08〜23:56:24 | 58 s |
| 8 | Detail 上以外 | 28 | 合格 28 | 23:56:32〜23:58:58 | **2 m 6 s（2 分を超えた。壁は 2 分 26 秒）** |
| 9 | Edit `保存_`のうち `ERR_`・`出荷`・`受注日`・`要求納期` を含む | 18 | 合格 18 | 23:59:06〜00:00:42 | 1 m 16 s |
| 10 | Edit `保存_`の残り | 16 | 合格 16 | 00:00:50〜00:02:32 | 1 m 21 s |
| 11 | Edit `編集_`・`日付入力途中_`（`保存_`を除く） | 25 | 合格 25 | 00:02:40〜00:04:27 | 1 m 28 s |
| 12 | Edit `キャンセル_`・`顧客選択_` | 21 | 合格 21 | 00:04:35〜00:06:03 | 1 m 8 s |
| 13 | Edit `商品選択_`・`在庫超過_`・`送料_` | 20 | 合格 20 | 00:06:11〜00:07:32 | 1 m |
| 14 | Edit 上以外 | 11 | 合格 11 | 00:07:41〜00:08:31 | 30 s |
| 15 | Ship `確定_`のうち `ERR_`・`競合`・`検証`・`送料`・`出荷日` を含む | 16 | 合格 16 | 00:08:40〜00:10:10 | 1 m 11 s |
| 16 | Ship `確定_`の残り | 17 | 合格 17 | 00:10:17〜00:11:49 | 1 m 12 s |
| 17 | Ship `取消_`・`子画面_`・`出荷_`（`確定_`を除く） | 20 | 合格 20 | 00:11:57〜00:13:54 | 1 m 38 s |
| 18 | Ship `閉じる_`・`一覧_`・`詳細_`（`確定_`を除く） | 25 | 合格 25 | 00:14:03〜00:15:53 | 1 m 31 s |
| 19 | Ship `表示_`（`確定_`・`取消_`・`閉じる_`を除く） | 16 | 合格 16 | 00:16:01〜00:17:22 | 1 m |

合計 378 件・合格 378・失敗 0（Scr 94・Report 27・Detail 52・Edit 111・Ship 94）。**全部で約 32 分。2 分を超えたのは回 8（Detail の残り。28 件）だけ**。分け直さなかった（超過が小さい）。後の件数（00:17）：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### A.7.5 読む先の確かめ（V-1〜V-16）の実測

一時の変更は、呼び出し側の値（V-1〜4・7〜10）を 1 回の組み立てで入れ、共通の補助の定数（V-5・V-6）・呼び出し側の一時の行（V-11・V-12・V-13）・呼び出し側の値（V-14）・共通の補助の定数（V-15）・共通の補助の `throw`（V-16）は 1 つずつ入れて、そのつど組み直した（終了コード 0・エラー 0 を読んでから流した）。落ちた行は `ListPageReturn.cs` の行（57＝`ExpectListAsync` の件数／59＝同 1 列目の文字／92＝URL／104・105＝`OpenLastPageAsync` の `#pageInfo`・`#totalCount`／135＝`#orderList` が見える／136＝`#orderId` が 0 件／137・138＝`#messageArea`／139＝`#CustomerID`／144＝`afterDisplay`）。**どの確かめも A.4 の表の見込みどおりに落ちた。A.4 の表の記述は変えていない**（実際に流した形と同じ）。

| # | 一時の変更 | 落ちたケース・行 | 落ち方（実測） | 流した時刻（壁） |
| --- | --- | --- | --- | --- |
| V-1 | Scr `検索_すべての条件の指定`：`new[] { hit, hit }` | 57 | `Locator expected to have count '2'／But was: '1'` | 00:18:02〜00:18:29 |
| V-2 | Report `戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される`：ids を 1 件足す | 57 | `expected count '6'／But was: '5'` | 00:18:38〜00:19:05 |
| V-3 | Detail `詳細_存在しない受注は一覧へ戻りエラーを表示する`：先頭 2 件を入れ替え | 59 | `expected to have text '239294'／But was: '239295'` | 00:19:15〜00:19:59（V-7 の 2 ケースと同じ流し） |
| V-4 | Edit `顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ`：`Range(ids, 5, 2)` | 57 | `expected count '4'／But was: '5'` | 00:20:11〜00:21:09（V-7・V-10 と同じ流し） |
| V-5 | 共通の補助の `全 41 件` → `全 42 件` | 105（Edit `編集_読み込みのERR_NOTFOUND…`・Ship `表示_一覧からERR_NOTFOUND…` の各 2 ケース。別の run） | `expected to have text '全 42 件'／But was: '全 41 件'` | Edit 00:22:57〜00:23:35・Ship 00:23:42〜00:24:19 |
| V-6 | 同 `3 / 3 ページ` → `2 / 3 ページ` | 104（同じ 4 ケース） | `expected text '2 / 3 ページ'／But was: '3 / 3 ページ'` | Edit 00:24:37〜00:25:16・Ship 00:25:24〜00:26:01 |
| V-7 | Detail `詳細_読み込みの…`・Edit `顧客選択_ERR_NOTFOUND…`：`rows` なし／Ship `表示_一覧から…`：`InfoRow("x")` | Detail・Edit 各 2 ケース：137／Ship 2 ケース：138 | Detail・Edit：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。Ship：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]` | Detail 00:19:15〜／Edit 00:20:11〜／Ship 00:21:17〜00:22:36 |
| V-8 | Ship `確定_一覧から…`：`k + "x"` | 139（2 ケース） | `expected to have value 'YBVLSx'／But was: 'YBVLS'`（復帰：`'JZILLx'／'JZILL'`。K は実行ごとに違う） | Ship の同じ流し |
| V-9 | Ship `確定_詳細から…`：`ids` を反転 | 59（2 ケース） | `expected text '239690'／But was: '239688'`（復帰：`'239731'／'239729'`） | Ship の同じ流し |
| V-10 | Edit `保存_ERR_NOTFOUND…`：`Is.EqualTo(41)` | 144（2 ケース。表示の確かめを通ってから落ちた） | `Expected: 41／But was: 40` | Edit の同じ流し |
| V-11 | Ship `確定_在庫不足は子画面に留まりエラーを出す`：子画面にエラー 1 行が出た直後（親の領域は空・親の一覧は安定）に `ExpectLastPageReturnAsync(page, …, ErrorRow(MsgShort + …))` | 138 | `行の数が違う（期待 1：Error:在庫が不足しています：…／実際 0：[]）`（**親の領域を読んでいる**。子画面の行を読んでいれば通って後ろで落ちる） | 00:26:21〜00:26:50 |
| V-12 | 同じ位置：`ExpectListAsync(dlg, new List<int> { e.O })` | 57 | `Locator expected to have count '1'／But was: '0'`（子画面に `#orderList` は無い。渡した窓を読んでいる） | 00:27:06〜00:27:34 |
| V-13 | Ship `表示_詳細から…`：詳細が開いた直後（安定）に一時の行 `ExpectLastPageReturnAsync(page, …, ErrorRow(MsgNotFound))`＋補助の先頭の `#orderList`（`Long`）の行を一時にコメント | 136（2 ケース） | `expected to have count '0'／But was: '1'`（5 秒。遷移の途中でない安定した状態なので空振りしない） | 00:27:56〜00:28:33 |
| V-14 | Ship `確定_詳細の再読み込みの…完了の知らせも出す` の `ids[0]` → `ids[1]`（「前へ」の 1 ケース） | 135（時間切れの形。1 m 6 s） | `Locator expected to be visible`（`#orderList`。詳細の画面のまま） | 00:28:52〜00:30:19 |
| V-15 | 共通の補助の `DetailUrl` の `OrdTfDetail` → `Nope`。Edit `編集_読み込みのERR_NOTFOUND…` の「復帰」の 1 ケース | 92（`ClickOrderIdLinkAsync`。158 の「復帰」から。時間切れの形。1 m 5 s） | `Page URL expected to match regex '/Aspx/OrdTf/Nope\.aspx\?'／unexpected value "http://localhost:<port>/Aspx/OrdTf/OrdTfDetail.aspx?id=<id>&BrowserWindowGUID=…"`（**Edit の「復帰」に新しく当たる URL の確かめが、意図した行で落ちた**） | 00:30:46〜00:32:11 |
| V-16 | 共通の補助の `route.FetchAsync` の直後に `throw new InvalidOperationException("v-16");`。Ship `確定_詳細の再読み込みの…` の「前へ」の 1 ケース | 135 と TearDown（1 m 6 s） | **2 つの失敗が並んだ**：(1) 本体 `Locator expected to be visible`（`#orderList`）。(2) `TearDown`：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: v-16`（共通の補助が渡された `hook` を使っている） | 00:32:29〜00:33:56 |

**戻した後**：6 ファイル（5 クラス＋`ListPageReturn.cs`）の `md5sum` が壊す前と一致（`bf2d2872…`〔Detail〕・`5ee1c3c2…`〔Edit〕・`cf0d492a…`〔Report〕・`0af44a53…`〔Scr〕・`9404c681…`〔Ship〕・`fc8b7b8d…`〔ListPageReturn〕）。更新時刻を今にして組み直し（終了コード 0・エラー 0）、V で触ったケースを流し直した：Scr・Report・Detail の 5 件（合格 5・20 秒。00:34:20〜00:35:00）、Edit の 7 件（合格 7・33 秒。00:35:09〜00:36:01）、Ship の 11 件（合格 11・1 分 4 秒。00:36:09〜00:37:34）。**全 19 回の流しは戻した後に流し直していない**（A.7.4 のときのファイルと md5 が同じで、流し直したのは触ったケースだけ。全件の流しはレビュー役の最後の 1 回）。終わりの件数（00:37）：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ）。

### A.7.6 逸脱・気付き

- **起動の前の確かめと流しを 1 つのメッセージで出した**：各回の流しの直後に「次の回の起動の前の確かめ」を同じメッセージの 2 つ目の呼び出しとして出した（ツールが順に実行し、確かめは流しの後に動いた。結果を読んでから次の回を起動した）。確かめが起動を止められる順序（確かめ → 読む → 起動）は守った。
- **既存のケースの流しは、全 19 回が最初の流しで合格した**（共通化で確かめが減る形も、増えた確かめ〔Edit の「復帰」の URL〕が通らない形も出なかった。作りを直していない）。
- 行末（2026-12-20 に PowerShell でバイトを数えた）：6 ファイルとも全行 LF（CR 0。`ListPageReturn.cs` 202 行・Scr 1888・Report 928・Detail 1413・Edit 2826・Ship 2241）。作業ツリーの行末はそろえていない（コミットで正規化される）。
- 外の E2E・メモリ・外の作業・デスクトップの操作との重なりによる無効な回は無い。

---


# B. O-1 の足し方（O-6 はケース 2 だけ）

**次の段で書く**（A の段 2 の承認の後）。
