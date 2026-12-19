# テスト仕様：一覧のページの戻りの補助を共通にし、出荷の成功の後のページの戻りの E2E を足す・ケース 3 OrdTfPageReturn（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`・`HLD/Common.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読む（食い違うときは決定記録が正）。**A の章は期待を足さない・変えないので、仕様の ID は既存のケースの `[Basis]` のまま**。B の章（O-1）の期待は、B の段 1 で仕様から起こす（ケース 3 は O-1 だけ。O-6 はケース 2 だけ）。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「Web Forms」（子画面表示は ShowModalScreen が開く別のウィンドウ）、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfPageReturn.md`。
参考（形だけ。**写すときはケース 3 のコードと 1 件ずつ突き合わせた**）：同じ回の [ケース 1 のテスト仕様](./test3-testfirst-OrdTfPageReturn-mvc-tests.md)（A の章）・40 回目の [OrdTfNotFoundPage のケース 3](./test3-testfirst-OrdTfNotFoundPage-webforms-tests.md)。決定のレポート：[test3-testfirst-OrdTfPageReturn-decisions.md](./test3-testfirst-OrdTfPageReturn-decisions.md)（司令役が書く）。B層のテストは作らない（ケース 3 は net48 で、ケース 1 の `MVC_Sample.Tests` が同じ B層を流す。B層は変えない）。

**この文書の章**：A（補助を共通にする。**この段 1 で書いた**）／B（O-1 の足し方。**段 1 で書いた**）。ケース 3 の A の読み方：写しは **WebForms_Sample.E2ETests の 5 クラス**（`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。**ケース 3 に `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` は無い**（`grep` で 5 クラスとも 0 件。ケース 2 だけ）。**ケース 1 の表を写していない**。ケース 3 は、(1) 出荷ダイアログが**別ウィンドウの子画面**（`dlg`。親が `page`）、(2) 「押す」操作の待ち方がクラスで違う（`ClickAsync` が Detail・Ship は「POST の応答＋ Load」、Edit は「`PostbackAsync`＝古い文書の印が消えるまで」）、(3) 画面の移動を待つ `Long`（60 秒）の確かめが多い、の 3 点がケース 1 と違う。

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


# B. O-1：出荷ダイアログ（子画面）の成功の後の再検索で、保持したページが無くなっている道を足す（O-6 はケース 2 だけ。ここでは作らない）

## B.0 進め方の前提

- 作るのは、**E2E の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs`）。**共通の補助 `ListPageReturn.cs` は変えない**（A の承認済み。変える必要が出たら、変える前に止まって申告する）。足すのは、テストのクラスの private なメソッド 2 つ（B.5）と、テストのメソッド 3 つ（B.4。各 `[TestCase("前へ")]`・`[TestCase("復帰")]` の 2 ケース、計 6 ケース）。
- **P層・B層・SQL・`Shared\` は変えない**。段 1 で `Aspx\OrdTf\OrdTfShip.aspx.cs`（子画面）・`OrdTf.aspx.cs`（親の一覧）・`OrdTfDetail.aspx.cs` を読み、**成功・閉じるの後の一覧への戻りが、親の `UOC_ModalDialog_End`（`OrdTf.aspx.cs:328`）→ `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")` → `UOC_FormInit`（`:105`。`OrdTfListState.Load()` → `pageNo = st.PageNo`〔`:128`〕→ `ExecuteSearch(pageNo)`〔`:150`〕。ページが無ければ B層が最終ページにして `RetainPage` する〕を通る**と確かめた（B.3）。**読んだだけで、この段では流していない**。したがって足したテストは**最初から通る見込み**で、段 3・4 は無い見込み。通ったケースは壊す確かめで、意図した行で落ちることを示す（B.10）。落ちたら、作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTf.aspx.cs` の `UOC_FormInit`・`OrdTfShip.aspx.cs` の `Done`・`UOC_btnShipClose_Click`）。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S・商品 P（在庫 10）・K の受注 41 件（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日）・i = 1 の受注の明細 1 行（P・数量 1）。ページを無くす仕掛けで消す受注は **K の受注 i = 2（`ids[1]`）**＝テストが作った行。**既存の受注（830 件）・商品（77 件）は書き換えない**。確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った P で行う。「復帰」で足す受注 20 件は `data.NewOrder` で作る。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## B.1 テストが固定する契約（既存のとおり。変えない）

- 画面の id・class は A・40 回目のとおり。親の一覧：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageLast`・`#btnMain1`・`#messageArea`・行の `button.btn-ship`・行の受注 ID の `<a>`。親の詳細：`#orderId`・`#btnBack`。**子画面（`dlg`。別のウィンドウ）**：`#shipOrderId`・`#shipShippedDate`・`#shipShipVia`・`#btnMain1`（確定）・`#btnMain2`（取消）・`#btnShipClose`（閉じる）・`#messageArea`（**親と同名**。A.1.6）。**新しい id・class・URL は足さない**。
- 完了の知らせ（情報）：確定「受注 ID nnn の出荷情報を更新しました。」・取消「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8。種類は情報＝`DEC-ORD-55`）。取消の確認は YES/NO の擬似ダイアログ「出荷を取り消し、在庫を戻します。よろしいですか？」（`AskCancelAsync`・`AnswerAsync(dlg, true)`。ネイティブの確認は出ない）。
- **「ページが無くなる」の作り方**（A の `ExpectLastPageReturnAsync` と同じ盤面）：K の受注 41 件（3 ページ。1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**）。「最後のページへ」で「3 / 3 ページ」「全 41 件」・1 行 = i = 1 にして、その行（i = 1）の出荷更新を押して子画面を開く。

## B.2 決定記録の洗い出し（読んで確かめた ID だけ）

| ID | 内容（読んだ） | 当たるか | 使うケース・理由 |
| --- | --- | --- | --- |
| EV-ORD-108 手順 2 | ダイアログが閉じられた後、`EV-ORD-102` と同じ条件で一覧を再検索して表示を更新する（画面遷移 F-5） | 当たる | OP-1〜OP-3（一覧から開いた子画面が閉じた後） |
| EV-ORD-402 手順 7〜9・EV-ORD-403 手順 1・7〜9 | コミット → 完了メッセージ（情報）→ ダイアログを閉じる → 呼び出し元（`SC-ORD-01`）を再読み込みする。取消は先に確認 | 当たる | OP-1・OP-2 |
| EV-ORD-404 手順 1・2 | 入力を破棄して閉じる（DB は更新しない）→ 呼び出し元を再読み込みする（変更がなくても） | 当たる | OP-3 |
| DEC-ORD-51 | ダイアログを閉じた後（確定・取消・閉じる・`ERR-NOTFOUND`）の再検索は、保持された一覧状態で行い、**ページが無くなっていれば最終ページ（DEC-ORD-23）** | 当たる（表示するページの根拠） | OP-1〜OP-3 |
| DEC-ORD-23 | 一覧へ戻ったとき、保持したページが無くなっていたら、取り直した総ページ数の最終ページを表示する | 当たる | OP-1〜OP-3 |
| **DEC-ORD-113**（NorthwindDbSampleSpec@384b3d2。決めた者：代行。依頼 113） | 一覧から開いた出荷ダイアログの確定・取消・閉じるが成功し、保持された一覧状態で再検索したとき、保持しているページが無くなっていたら、**最終ページを表示し、保持しているページ番号も最終ページにする**（決定 1） | 当たる（保持の根拠）。**ケース 1 と同じ決定をそのまま当てる**（子画面が別ウィンドウでも、戻りは親の一覧の再検索で、決定の対象〔一覧から開いたダイアログの成功・閉じる〕に当たる） | OP-1〜OP-3 の全部（`#pageNo`・「前へ」・「復帰」） |
| DEC-ORD-06 | 移動先のページが無くなっていたら最終ページ。保持しているページ番号も最終ページ | DEC-ORD-113 の対象に挙がり、理由が引いている（`[Basis]` に残す。ケース 1 と同じ） | OP-1〜OP-3 |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たる | OP-1・OP-2 の `#messageArea` |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | OP-1〜OP-3（`#pageNo` = 最終ページ） |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作の後に残さない | 当たる | OP-1〜OP-3（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-ORD-111・DEC-ORD-91・DEC-ORD-52・DEC-ORD-112 | `ERR-NOTFOUND` の道・成功の後の詳細の再読み込みで消えていた道・検証と消えた受注の先後 | **当たらない**（受注 i = 1 は消えない。消えるのは i = 2） | — |

## B.3 道の洗い出し（確かめる／代表で済ませる／作らない）

**どの道を確かめるか（選んだ理由）**：39 回目の `DEC-ORD-106` の線（入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由〔作りのファイル:行〕を書く）で選んだ。出荷ダイアログを**一覧から開いた**後の戻りは、**出口が共通**（子画面が `CloseModalScreen()` で閉じた後の親の `UOC_ModalDialog_End`〔`OrdTf.aspx.cs:328`〕→ `FxRedirect("OrdTf.aspx?back=1")`〔`:330`〕→ `UOC_FormInit`〔`:105`〕の復元〔`:112-150`〕）だが、**入口は道ごとに別のメソッド**：確定＝`UOC_dialogScreen_btnMain1_Click`（`OrdTfShip.aspx.cs:132`）、取消＝確認を出す `UOC_dialogScreen_btnMain2_Click`（`:200`。POST 1 回目）と「はい」の `UOC_YesNoDialog_Yes_Click`（`:222`。POST 2 回目）、閉じる＝`UOC_btnShipClose_Click`（`:211`）。確定・取消の成功は `Done`（`:291`。`PFrom != "detail"` なら `OrdTfListState.PutMessage(InfoKey, 完了の知らせ)`）を通して閉じ、閉じるは知らせを持たせずに閉じる。3 つとも確かめる。

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 一覧から開いた確定が成功 | `UOC_dialogScreen_btnMain1_Click`（`:132`）の成功 → `Done(…)`（`:148`）→ `CloseModalScreen()`（`:295`） | 親が `UOC_ModalDialog_End`（`OrdTf.aspx.cs:328`）→ `?back=1` の `UOC_FormInit`：保持した一覧状態で再検索（`:128`・`:150`）。最終ページへ寄せる・完了の情報 1 行（`TakeMessage(InfoKey)`〔`:142`〕） | **確かめる（OP-1）** |
| 2 | 一覧から開いた取消が成功 | `UOC_dialogScreen_btnMain2_Click`（確認を出す。DB は読まない・書かない）→ 「はい」`UOC_YesNoDialog_Yes_Click`（`:222`）の成功 → `Done(…)`（`:234`） | 同じ | **確かめる（OP-2）**（入口が別のメソッド・POST が 2 回） |
| 3 | 一覧から開いて閉じる | `UOC_btnShipClose_Click`（`:211`）→ `CloseModalScreen()`（`:213`。DB は更新しない・知らせを持たせない） | 同じ。知らせは出ない | **確かめる（OP-3）**（入口が別のメソッド） |
| 4 | 詳細から開いた確定・取消が成功 | `Done`：`PFrom == "detail"` なら `OrdTfDetailNotice.Put`（`:293`）→ 詳細の `UOC_ModalDialog_End`（`OrdTfDetail.aspx.cs:167`）が**詳細（`OrdTfDetail.aspx?id=`）を再読み込み** | **詳細へ戻る**。一覧の再検索は無い | **作らない**：O-1 の対象は「一覧から開いたダイアログの戻りの再検索」（DEC-ORD-113 の対象も一覧から開いたもの）。詳細の起点のページ喪失は、その後の詳細から一覧への戻り（`btnBack`＝`?back=1`。`EV-ORD-206`・`DEC-ORD-23`）で、既存の `OrdTfDetailScreenTests.一覧_詳細から戻るとページが無くなっていたら最終ページ` と、ここの OP-1〜OP-3 が通る `UOC_FormInit` の同じ処理（`:128`・`:150`）が見ている。詳細の起点の成功は、既存の `確定_詳細から確定すると詳細が最新になる` などが見ている |
| 5 | 詳細から開いて閉じる | `UOC_btnShipClose_Click` → 詳細の `UOC_ModalDialog_End`（詳細を再読み込み） | 詳細へ戻る | **作らない**（理由は 4 と同じ） |
| 6 | 子画面に留まる（検証の違反・`ERR-CONFLICT`・`ERR-BIZ`） | `UOC_dialogScreen_btnMain1_Click` の後半・`UOC_YesNoDialog_Yes_Click` の後半（`CloseModalScreen` を呼ばない） | 一覧へ戻らない | **作らない**（範囲外。戻りが無い） |
| 7 | 出荷済の受注の「出荷情報の更新」（確定。未出荷でなく出荷済から） | 1 と同じ `UOC_dialogScreen_btnMain1_Click`→`Done`（出荷済／未出荷の別は B層が決める） | 1 と同じ | **代表で済ませる**（OP-1 は未出荷からの確定。戻りの処理は 1 と同じ。在庫の引き落としの有無は B層の既存のテストが確かめる） |
| 8 | `ERR-NOTFOUND`（受注 i = 1 が消えた） | `NotFound`（`:300`）→ `ErrorKey` を持たせて閉じる | 40 回目の NP-1・3・5 が確かめ済み | 作らない（範囲外。既存） |

**「意図した道（成功の後の再検索）を通り、`ERR-NOTFOUND` の道に入っていない」ことの確かめ**（B.5 の仕掛けの確かめ）：(1) 消すのは i = 2（`ids[1]`）で、操作の対象 i = 1（`ids[0]`）は消さない。操作の後に `TestData.GetOrder(ids[0])` が取れる。(2) OP-1・OP-2 は、`#messageArea` が **完了の情報 1 行だけ**（`ErrorRow` が無い。行の数・種類を `MessageRows` が確かめる）で、`ERR-NOTFOUND` のエラー行が出ない。(3) DB の結果（確定：出荷日が入り・行バージョン 2・在庫 9。取消：出荷日が NULL・行バージョン 2・在庫 11）が、**操作が成功したこと**を示す。(4) 操作の前の確かめで、K の受注が 40 件になっていて、**親の画面はまだ「3 / 3 ページ」のまま**（子画面は親の一覧を再検索しない）。(5) 子画面が閉じ、親が再読み込みされた**後**に補助を呼ぶ（B.4 のとおり。`ExpectDialogClosedAsync`・`ExpectParentReloadedAsync` は呼び出し元）ので、`#orderId` の 0 件などの確かめは新しい画面で行われる（ケース 1 と違う点。40 回目の W-15 と同じ）。

## B.4 ケース（足す。`OrdTfShipScreenTests`）

**共通の準備**：`k = data.NewCustomer('K')`・`s = data.NewShipper()`・`p = data.NewProduct(mark: 'P', unitsInStock: 10)`・`ids = data.NewOrdersSequence(k, 41, Start2198)`・`data.NewDetail(ids[0], p, 10.00m, 1, 0f)`（OP-1・OP-2 だけ。OP-3 は在庫を動かさないので不要）。取消の OP-2 は `TestData.SetShippedDate(ids[0], Shipped0405)`（出荷済）。`OpenLastPageAsync(page, k, ids)` →「3 / 3 ページ」「全 41 件」・1 行 = i = 1 → `OpenRowDialogAsync(ids[0])`（子画面 `dlg` が出る。親に `window.__shipBefore` の印が付く）。

**ページを無くす仕掛け**：子画面を開いた**後**・操作を押す**前**に、`TestData.DeleteOrder(ids[1])`（K の i = 2。テストが作った受注）。その直後の確かめ（状況を作れたことの確かめ）：`Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40))`・**親**の `#pageInfo` が「3 / 3 ページ」のまま。**なぜ操作の前に消すか**：成功の操作は対象の受注を消さないので、再検索の前に総件数が 40 件（2 ページ）になっていれば、保持した 3 ページ目が無くなる。確定・取消の POST も閉じるの POST も、親の再検索（`?back=1` の GET）の**前**に完了するので、前でも後（POST の後・`?back=1` の前）でも同じ盤面になる。後に消す仕掛け（route）は要らない（A の `RouteDeleteAfterFirstPostAsync` は使わない）。取消の確認を出す POST（1 回目）は DB を読まない（`:200` の注）ので、消した後に押しても確認が出る。

**呼び出しの順**（呼び出し元に残す確かめを、40 回目の NP と同じ順に）：確定＝`PostAsync(dlg, "#btnMain1")` → `ExpectDialogClosedAsync(dlg)` → `ExpectParentReloadedAsync()` → 補助。取消＝`AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` → `ExpectParentReloadedAsync()` → 補助。閉じる＝`CloseDialogAsync(dlg)`（閉じたことを含む）→ `ExpectParentReloadedAsync()` → 補助。補助の後に `ExpectNoDialogAsync()`（子画面が残っていない）。**補助へ渡すのは親の `page`**。

**補助の呼び出し**：`ExpectLastPageReturnAsync(page, data, k, SwapFirstTwo(ids), check, afterDisplay, rows…)`（B.5 の `ids` の並べ替えを渡す）。

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 操作（仕掛けの後） | 戻った一覧の期待（共通の補助。すべて親） | `afterDisplay`（戻った一覧の確かめの直後・DB） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- | --- |
| OP-1 | `確定_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る` | 子画面に出荷日 2198-05-01・配送業者 S を入れて（`FillShipAsync(dlg, "2198-05-01", s, null)`）確定 | `#orderList` が見える（`Long`）・`#orderId` が 0 件・**`#messageArea` = `InfoRow("受注 ID " + ids[0] + " の出荷情報を更新しました。")` の 1 行だけ**・`#CustomerID` = K・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行・`#pageNo` = `2`。**「前へ」**：「1 / 2 ページ」「全 40 件」・一覧 20 行（i = 41〜22）・`#messageArea` が空。**「復帰」**：受注 20 件を足す → 先頭行の詳細 → `#btnBack` →「2 / 3 ページ」「全 60 件」・一覧 20 行・`#pageNo` = `2`・`#messageArea` が空 | `GetOrder(ids[0])`：`ShippedDate` = 2198/05/01・`RowVersion` = 2・`GetUnitsInStock(p)` = 9・`CountOrdersOfCustomer(k)` = 40・`CountOrders(ids[1])` = 0・`dialogs` が空（ネイティブの確認は出ない） | `EV-ORD-108`・`EV-ORD-402`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17` |
| OP-2 | `取消_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る` | 出荷済の i = 1。`#btnMain2` が活性なのを待つ → 取消 → 確認（擬似ダイアログ）→「はい」 | OP-1 と同じ。ただし `#messageArea` = `InfoRow("受注 ID " + ids[0] + " の出荷を取り消しました。")` の 1 行だけ | `GetOrder(ids[0])`：`ShippedDate` = NULL・`RowVersion` = 2・`GetUnitsInStock(p)` = 11・`CountOrdersOfCustomer(k)` = 40・`CountOrders(ids[1])` = 0・`dialogs` が空 | `EV-ORD-108`・`EV-ORD-403`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17` |
| OP-3 | `閉じる_一覧からの閉じるの後に保持したページが無くなっていたら最終ページの一覧へ戻る` | 閉じる | OP-1 と同じ。ただし **`#messageArea` が空**（`rows` なし） | `GetOrder(ids[0])`：`ShippedDate` = NULL・`RowVersion` = 1（更新しない）・`CountOrdersOfCustomer(k)` = 40・`CountOrders(ids[1])` = 0・`dialogs` が空 | `EV-ORD-108`・`EV-ORD-404`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-CMN-08`・`DEC-CMN-17` |

- **根拠の手順の注記**（根拠の列の外）：`EV-ORD-108` は手順 2、`EV-ORD-402` は手順 7〜9、`EV-ORD-403` は手順 1・7〜9、`EV-ORD-404` は手順 1・2。**根拠の列は、テストのメソッドの `[Basis]` と同じ ID・同じ並びで書く**（ケース 1 の差し戻しを受けて）。
- **`ids` の並べ替え**（B.5）：補助が読む「最終ページの一覧」は i = 21〜2 の 20 行の位置を読む。消えた受注が i = 2 のとき、残る受注の古い順は「i = 1、i = 3、i = 4、…」になるので、補助に渡す ids は**先頭 2 件を入れ替えた並び**にする（補助は変えない。ケース 1 と同じ）。
- 件数：足すケース 6（OP-1〜OP-3 × 2）。`OrdTfShipScreenTests` は 94 → 100 ケース、E2E の全体は 378 → 384。

## B.5 テストのクラスに足す private なメソッド（補助のファイルは変えない）

| 足すもの（`OrdTfShipScreenTests`） | 内容 |
| --- | --- |
| `SwapFirstTwo(List<int> ids)` | `ids` の先頭 2 件を入れ替えた新しい `List<int>` を返す（B.4。i = 2 の受注が消えた後の「古い順の並び」を、補助の位置の読み方に合わせる）。**実装の決定**：補助を変えずに、呼び出し側で並べ替えて渡す（ケース 1 と同じ） |
| `OpenAndVanishAsync(string k, List<int> ids)`（名前は段 2 で決める。戻り値は `Task<IPage>`＝子画面） | `OpenLastPageAsync(page, k, ids)` → `OpenRowDialogAsync(ids[0])` → `TestData.DeleteOrder(ids[1])` → 状況の確かめ（`CountOrdersOfCustomer(k)` = 40・**親**の `#pageInfo` が「3 / 3 ページ」のまま）→ `dlg` を返す。3 つのテストで同じ手順なので 1 つにまとめる（入力の埋め・押す操作・戻りの待ち・期待はテストごと） |

**補助（`ListPageReturn.cs`）を変える必要は出ていない**。変える必要が出たら、変える前に申告する。

## B.6 数

- 足すケース：OP-1・OP-2・OP-3 の 3 メソッド × 2（「前へ」「復帰」）＝ 6。
- 道ごとの重複（同じ処理を通ると作りで確かめたため、代表で済ませたもの）：B.3 の 7 のみ。

## B.7 作らないケースと理由

B.3 の 4・5・6・7・8 のとおり。ほかに：
- **「確定」「取消」の `ERR-NOTFOUND`（受注 i = 1 が消えた）**：40 回目の NP-3・5。
- **ページが無くなる形のほかの作り方**（例：条件の変更で件数が減る）：O-1 の対象外（保持した条件で再検索する道は `DEC-ORD-51` のとおり。条件を変えるのは利用者の新しい検索）。

## B.8 仕様の決定の候補

**0 件**。ケース 1 の D-1 は **DEC-ORD-113**（決めた者：代行。依頼 113。NorthwindDbSampleSpec@384b3d2）で「保持しているページ番号も最終ページにする」に決まっており、ケース 3 も同じ期待（OP-1〜OP-3 の「前へ」「復帰」）をそのまま当てる。ケース 3 の作り（親の `?back=1` の復元。`OrdTf.aspx.cs:128`・`:150`）が、決定の対象（一覧から開いたダイアログの成功・閉じるの再検索）に当たることは B.3 で確かめた。

## B.9 申告・範囲外で見つけたもの

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **A の `ExpectLastPageReturnAsync` を変えずに使うために、`ids` の先頭 2 件を入れ替える**（B.5。補助の読み方が「消えた受注は i = 1」と決め打ちのため。ケース 1 と同じ）。
- **範囲外で見つけたもの**（作らない。決定のレポートで司令役が判断する）：
  - **詳細から開いた確定・取消の成功の後に、詳細の「一覧へ戻る」で保持したページが無くなっている道**（B.3 の 4）：戻りは `?back=1`（`btnBack`）の同じ処理で、`OrdTfDetailScreenTests.一覧_詳細から戻るとページが無くなっていたら最終ページ` が見ている。**作らない**。
  - **出荷済の受注の「出荷情報の更新」（確定）の成功**（B.3 の 7）：代表で済ませた。
  - **A.6 に挙げた補助の写し**（`ClickAsync` の待ち方の差・`ClickOrderIdAsync`・`ExpectPageAsync` など）は、今回も変えない。
  - **O-1 以外の不足は、読んだ範囲では見つからなかった**。

## B.10 段 2 の確かめ方（予定）

### B.10.1 最初から通る見込み

- **OP-1〜OP-3 の 6 ケースは、最初から通る見込み**（`OrdTfShip.aspx.cs`・`OrdTf.aspx.cs` を読んで、B.3 のとおり、成功・閉じるが親の `UOC_ModalDialog_End` → `?back=1` を通ると確かめた。**HEAD の実装で流して確かめる。見込みで書かない**）。通らなければ、作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめを組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりと、ケース 1・40 回目のケース 3 の学びを、ケース 3 の作りに合わせて次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`?back=1`）のときだけ**壊す（`OpenLastPageAsync` は `?back=1` を通らない）。(2) 知らせが「次の操作で消える」ことの壊し方は、`PutMessage` の積み直しでなく**別の置き場（Session の別のキー）**に置き換える。(3) 2 回目以降の `?back=1` だけ壊す形は、**1 回目の `?back=1` が知らせを持つかどうか**に依らず、`?back=1` の回数（Session のカウンタ）で分ける（OP-3 の 1 回目の `?back=1` は知らせが無い。40 回目の「`ErrorKey`・`InfoKey` がどちらも空」の条件は 1 回目に当たってしまう）。(4) **ケース 1 の学び**：読む先が確かに在る状態で確かめる（遷移の途中で `ToHaveCountAsync(0)` が満たされる形を避ける）。ケース 3 は、補助を呼ぶ前に `ExpectParentReloadedAsync()`（親の印が消える）を待つので、`#orderId` の 0 件の確かめは新しい画面で行われる。40 回目の W-15 の形（`messageArea` の親の末尾に `<span id="orderId">`）で落とせる（B.10.2 の S 系）。(5) 時間切れの形（`#orderList` が見えない〔`Long`＝60 秒〕・URL に着かない）は 1 ケース約 65 秒で、1 回 2 分を超えやすいので、避けるか 1 ケースに絞る。

### B.10.2 期待 → それを落とす壊し方

壊すのは `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs`（L）・`OrdTfShip.aspx.cs`（C）を、1 つ（または流すケースが重ならない 2〜3 つ）ずつ一時的に。Web を組み直して流し、戻す（戻したファイルは更新時刻を今にして組み直す。組み立ての終了コードとエラーの数を読んでから流す。壊す前後で `md5`）。行番号は HEAD（`3e5cd01`）のもの（この 2 ファイルは 40 回目以降に変更が無い）。**流すのは足した 6 ケース**（`Name~の後に保持したページが無くなっていたら`）。

**40 回目と同じ壊し方を、新しい 6 ケースにも当てる**（`UOC_FormInit` の `?back=1`・`ShowList`・`MovePage` は共通。`ExpectLastPageReturnAsync` の期待は共通のメソッドの同じ行なので、落ち方の値は 40 回目の 11 章と同じ形になる）。

| 壊し方 | 壊す箇所と壊し方 | 失敗するはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| S-1（40 回目の W-1） | L:128 `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` → `pageNo = 1;` | 6/6：戻った一覧の `#pageInfo`：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| S-2（W-2） | L:150 の `ExecuteSearch(pageNo)` の後に `if (st != null) this.PPageNo = st.PageNo;`（ViewState だけ元のページ 3） | 3/6（「前へ」）：「前へ」の後の `#pageInfo`：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'` |
| S-3（W-3） | L:150 の後に `if (st != null) OrdTfListState.Save(st);`（Session だけ元のページ 3） | 3/6（「復帰」）：復帰の後の `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'` |
| S-4（W-4） | L:120 `SelectIfExists(this.CustomerID, st.CustomerID);` を外す | 6/6：`#CustomerID`：`expected value '<K>'／But was: ''` |
| S-5（W-5） | `ShowList` の `totalCount.Text`（L:596）の件数を、`?back=1` のときだけ 1 つ増やす | 6/6：`#totalCount`：`expected '全 40 件'／But was: '全 41 件'` |
| S-6（W-6） | `orderList.DataBind()`（L:545）の後に、`?back=1` のときだけ `this.orderList.Rows[0].Visible = false;` | 6/6：一覧の行（`ExpectListAsync`）：`expected count '20'／But was: '19'` |
| S-7（W-7） | `pageNo.Text`（L:599）を、`?back=1` のときだけ `"1"` に固定 | 6/6：`#pageNo`：`expected value '2'／But was: '1'` |
| S-8（W-8） | L:305 `UOC_btnPagePrev_Click` の `MovePage(...)` の後に `this.totalCount.Text = "全 41 件";` | 3/6（「前へ」）：「前へ」の後の `#totalCount`：`expected '全 40 件'／But was: '全 41 件'` |
| S-9（W-9） | 同じ場所で `this.orderList.Rows[0].Visible = false;` | 3/6（「前へ」）：一覧の行：`count '20'／But was: '19'` |
| S-10′（W-10 の置き換え） | L:150 の後に、**`?back=1` の回数（Session のカウンタ）が 2 以上**のとき `this.totalCount.Text = "全 61 件";`（OP-3 の 1 回目は知らせが空なので、40 回目の「空のとき」の条件は使えない） | 3/6（「復帰」）：復帰の後の `#totalCount`：`expected '全 60 件'／But was: '全 61 件'` |
| S-11′（W-11 の置き換え） | 同じ条件で `this.orderList.Rows[0].Visible = false;` | 3/6（「復帰」）：復帰の後の一覧の行：`count '20'／But was: '19'` |
| S-12′（W-12 の置き換え） | 同じ条件で `this.pageNo.Text = (this.PPageNo + 1).ToString();` | 3/6（「復帰」）：復帰の後の `#pageNo`：`expected '2'／But was: '3'` |
| S-13′（W-13・W-14 の置き換え。知らせが次の操作に残る） | L:150 の後（1 回目の `?back=1`）に、Session の**別のキー**へ固定の知らせを書く。**2 回目以降の `?back=1`** と、**`MovePage`**（L:347 の `ClearMessages()` の後）が、そのキーの知らせを `AddMessage(false, …)` で足す（40 回目の W-13・W-14 は `ErrorKey` の積み直しで、OP-3〔知らせなし〕では落ちない） | 6/6：「前へ」の後・「復帰」の後の `#messageArea` が空：`行の数が違う（期待 0：／実際 1：[(text-info) 固定の知らせ]）`。1 回目の戻りの確かめは通る |
| S-14（W-15） | L:150 の後、`?back=1` のときだけ `this.messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"));` | 6/6：`#orderId` が 0 件：`expected count '0'／But was: '1'`（40 回目の実測でも、ケース 3 は親の再読み込みの印が消えるのを待ってから確かめるので、一覧の起点でも落ちた）。**段 2 で通ってしまったら、実測を添えて「落とせない」と申告する** |
| S-15（W-16） | L:330 `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")` → `?back=1` なし | OP-1・OP-2 の 4 ケースが `#messageArea`（期待 1：Info／実際 0。親は再読み込みされ印は消えるので、待ちは通る）。OP-3 の 2 ケースは `#CustomerID`：`expected value '<K>'／But was: ''` |
| S-16（W-17） | L:330 `FxRedirect(...)` を外す | **時間切れの形**（`#orderList` が見えない。`Long`＝60 秒。1 ケース約 65 秒）。**OP-3 の「前へ」の 1 ケースに絞って流す**（約 70 秒）。ほかの 5 ケースは同じ行で落ちる見込み（流さない） |

**成功・閉じるの入口を壊す（新しい。N 系）**：

| 壊し方 | 壊す箇所と壊し方 | 失敗するはずのケースと行（見込み） |
| --- | --- | --- |
| N-1 | C:294 の `else OrdTfListState.PutMessage(OrdTfListState.InfoKey, message);`（`Done` の一覧の起点）を外す | OP-1・OP-2 の 4 ケースが `#messageArea`：`行の数が違う（期待 1：Info:受注 ID … ／実際 0：[]）`。OP-3 は通る（G の組み立て：N-1＋N-5） |
| N-2 | 同じ場所を `OrdTfListState.PutMessage(OrdTfListState.ErrorKey, message);`（成功の知らせをエラーで運ぶ。「`ERR-NOTFOUND` の道に入っていない」確かめの種類の確認） | OP-1・OP-2 の 4 ケースが `#messageArea`：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 受注 ID … ]` |
| N-3 | C:144（確定の B層の呼び出し）→ `new OrdTfReturnValue()`（DB を更新せず成功を返す） | OP-1 の 2 ケースが `afterDisplay` の DB の確かめ（`ShippedDate`：`Expected: 2198-05-01／But was: null`）。表示の確かめは通ってから落ちる（G の組み立て：N-3＋N-3b＋N-4） |
| N-3b | C:230（取消の「はい」の B層の呼び出し）→ `new OrdTfReturnValue()` | OP-2 の 2 ケースが `afterDisplay`（`ShippedDate`：`Expected: null／But was: 2198-04-05`） |
| N-4 | C:213 の `this.CloseModalScreen();`（閉じる）を外す（閉じるが何もしない） | OP-3 の 2 ケースが `CloseDialogAsync` の `ExpectDialogClosedAsync`：`子画面が閉じていない`（10 秒）。OP-1・OP-2 は通る |
| N-5 | C:213 の前に、一覧の `ErrorKey` へ `MsgNotFound` を持たせる（`OrdTfListState.PutMessage(OrdTfListState.ErrorKey, "対象のデータは存在しません。")`。閉じるの戻りにエラー行） | OP-3 の 2 ケースが `#messageArea`：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。OP-1・OP-2 は通る |
| N-6 | C:295（`Done` の `this.CloseModalScreen();`）を外す（確定・取消が閉じない） | OP-1・OP-2 の 4 ケースが `ExpectDialogClosedAsync` / `AnswerAsync` の閉じる待ち：`子画面が閉じていない`（10 秒）。OP-3 は通る |

**組み立ての分け方（壊し方が影響するケースが重ならないものを同じ組み立てにする）**：S 系（S-1〜S-16。S-10′〜S-12′ は 1 つずつ別）は 1 つずつ別の組み立て。N 系は 4 つの組み立て：GA＝N-3＋N-3b＋N-4（確定・取消・閉じるにそれぞれ別の壊し方）／GB＝N-1＋N-5／GC＝N-2／GD＝N-6。

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待（共通のメソッド・各ケース） | それを落とす壊し方 |
| --- | --- |
| 子画面が閉じる（OP-1・OP-2・OP-3。呼び出し元の `ExpectDialogClosedAsync`・`CloseDialogAsync`）・子画面が残っていない（`ExpectNoDialogAsync`） | N-6（OP-1・OP-2）／N-4（OP-3） |
| `#orderList` が見える（`Long`。親が一覧へ戻って再読み込みされる） | S-16（1 ケースに絞る）。S-15 は親は再読み込みされるので通る側 |
| `ExpectParentReloadedAsync`（親の印〔`window.__shipBefore`〕が消えるのを待つ。**待ちであって期待ではない**） | **落とす壊し方を持たない**。40 回目の W-17（`OrdTfNotFoundPage-webforms-tests.md` の 174 行）の実測で、`FxRedirect` を外しても、子画面が閉じた後の親のポストバックの応答で文書が入れ替わり、印は消えた（待ちは通り、落ちたのは補助の先頭の `#orderList`〔`Long`〕）。段 2 で実測が違えば直す |
| `#orderId` が 0 件 | S-14（段 2 で落とせなければ申告） |
| `#messageArea` = 完了の情報 1 行（OP-1・OP-2）／空（OP-3）・エラー行が無い | N-1・N-2・S-15／N-5 |
| `#CustomerID` = K | S-4（OP-3 の閉じるの戻りは S-15） |
| `#pageInfo` =「2 / 2 ページ」 | S-1 |
| `#totalCount` =「全 40 件」 | S-5 |
| 一覧 20 行（i = 21〜3・1） | S-6 |
| `#pageNo` = `2` | S-7 |
| 「前へ」：`#pageInfo` =「1 / 2 ページ」 | S-2 |
| 「前へ」：`#totalCount` =「全 40 件」 | S-8 |
| 「前へ」：一覧 20 行（i = 41〜22） | S-9 |
| 「前へ」：`#messageArea` が空 | S-13′ |
| 「復帰」：`#pageInfo` =「2 / 3 ページ」 | S-3 |
| 「復帰」：`#totalCount` =「全 60 件」 | S-10′ |
| 「復帰」：一覧 20 行 | S-11′ |
| 「復帰」：`#pageNo` = `2` | S-12′ |
| 「復帰」：`#messageArea` が空 | S-13′ |
| `afterDisplay`：確定が DB を更新した（出荷日・行バージョン・在庫） | N-3 |
| `afterDisplay`：取消が DB を更新した（出荷日 NULL・行バージョン・在庫） | N-3b |

**落とせない期待（理由とともに申告する）**：
- **(1) `afterDisplay`「閉じるが DB を更新していない」**（行バージョン 1・出荷日 NULL）：落とす壊し方が作れない（閉じるは `CloseModalScreen()` だけで、DB を更新する分岐が無い）。値は仕様（`EV-ORD-404` 手順 1）から取った。
- **(2) `afterDisplay` の付随の確かめのうち、その行自身では落とさないもの**：行バージョン（OP-1〜OP-3）・在庫の 9・11（OP-1・OP-2）・`CountOrdersOfCustomer(k)` = 40（OP-1・OP-3。OP-2 は V-B2 で落とす）・`CountOrders(ids[1])` = 0（OP-1〜OP-3）・`dialogs` が空（OP-1〜OP-3。ネイティブの確認が出ない）。成功したことは N-3・N-3b（出荷日）で示す。在庫・行バージョンの決まりは B層の既存のテスト（`OrdTfShipSave_*`・`OrdTfShipCancel_*`）が受け持つ。落とすには B層の SQL を壊す必要があり、この回の範囲（B層は変えない）の外。`dialogs` は子画面の `Dialog` イベントを数える仕掛けの値で、落とすには子画面の script にネイティブの `confirm`・`alert` を足す必要があり、P層の作りを変える（B.10.3 の V-B2 で `dialogs` 以外の期待が読む先を確かめる）。

### B.10.3 読む先・仕掛けの確かめ（テストの側の一時の変更。Web は組み直さない）

Red の段で、足した補助・仕掛けが意図した先を読み、意図した道を通っていることを確かめる。**共有のメソッド（`OpenAndVanishAsync`・`SwapFirstTwo`）は変えず、一時の変更はテストの本体に入れる**（同じ流しのほかの確かめを潰さない）。**1 回の組み立て・1 回の流し（6 ケース）にまとめる**：

| # | 一時の変更 | 落ちるはずの行・値 |
| --- | --- | --- |
| V-B1 | OP-3 の本体：補助に渡す `ids` を並べ替えず（`ids`）渡す | 一覧の行の 1 列目の文字（`ListPageReturn.cs:59`）：`expected text '<ids[1]>'／But was: '<ids[0]>'`。**並べ替え（`SwapFirstTwo`）が要ること**を示す |
| V-B2 | OP-2 の本体：`afterDisplay` の `CountOrdersOfCustomer(k)` の期待を 40 → 41 に | `Expected: 41／But was: 40`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる） |
| V-B3 | OP-1 の本体：`OpenAndVanishAsync` の後に一時の行 `TestData.DeleteOrder(ids[0]);`（K は 39 件・確定は `ERR-NOTFOUND` の道へ） | `#messageArea`：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（**意図した道が `ERR-NOTFOUND` でないことを `#messageArea` が見分ける**）。ただし、`ids[0]` が消えるので OP-1 の確定は `ERR-NOTFOUND` で子画面が閉じ、`ExpectDialogClosedAsync` は通る |

### B.10.4 流し方（段 2 の実装役）

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは、足した・変えたテストのクラス（`OrdTfShipScreenTests`）だけ。B層のテストは流さない。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードとエラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルを作らない・テストのデータの件数）は A.5 と同じ。
- **足した 6 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~の後に保持したページが無くなっていたら`（件数は `--list-tests --filter` で数える。6 の見込み）。1 回（約 1 分）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 94 ケース＋足した 6 ＝ 100）：`--filter` で 1 回 2 分ほどに分ける。分け方（件数は `--list-tests --filter` で数え、合計が 100 と一致することを確かめる。**`Name~` は部分一致で、`確定_取消_…` が `確定_` にも `取消_` にも当たるので、`Name!~確定_` を付けて重ならないようにする**）：1＝`確定_` のうち `ERR_`・`競合`・`検証`・`送料`・`出荷日` を含むもの（16）／2＝`確定_` の残り（足した 2 ケースを含む。17＋2＝19）／3＝`取消_`・`子画面_`・`出荷_`（`Name!~確定_`。足した 2 ケースを含む。20＋2＝22）／4＝`閉じる_`（`Name!~確定_`。18＋2＝20）／5＝`一覧_`・`詳細_`・`表示_`（`Name!~確定_`・`Name!~取消_`・`Name!~閉じる_`。7＋16＝23）。合計 16＋19＋22＋20＋23＝100。1 件約 5 秒なので 1 回 2 分未満の見込み（A の実測で、`確定_` の前半 16 件は 1 分 11 秒）。
- **壊す確かめの流しの分け方と長さの見積もり**：1 回の流しは**足した 6 ケース**（`Name~の後に保持したページが無くなっていたら`）。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順）＋起動の約 20〜30 秒。6 ケース全部が落ちる壊し方で約 70〜90 秒、一部が落ちる壊し方（S-2・S-3・S-8〜S-12′・N 系の多く）はそれより短い。**どれも 1 回 2 分未満**。
  - 組み立て（Web。`WebForms_Sample\WebForms_Sample.csproj` を MSBuild で）：S 系 16 回（S-1〜S-9・S-10′〜S-13′・S-14・S-15・S-16）＋N 系 4 回（GA・GB・GC・GD）＋テスト側の一時の変更 1 回（B.10.3）＝ **21 回の組み立て・21 回の流し**。壊す確かめ全体で約 40 分の見込み。
  - **時間切れで落ちる壊し方**：**S-16 だけ**（親が再読み込みしない。`#orderList` が見えない〔`Long`〕で落ちる。1 ケース約 65 秒）→ **OP-3 の「前へ」の 1 ケースに絞る**（約 70 秒）。N-4・N-6 の「子画面が閉じていない」は 10 秒で落ちる（`ExpectDialogClosedAsync` の上限）ので時間切れの形ではない。
  - 戻した後：壊した 2 ファイル（L・C）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 6 ケースと、上の 5 回の分け方で `OrdTfShipScreenTests` 全体を流し直す。

## B.11 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。
- **最初から通る見込み**の期待に、B.10.2 の「期待 → 壊し方」の対応を書いた。**落とす壊し方が作れない期待**：(1) 閉じるが DB を更新していないこと。(2) `afterDisplay` の付随の確かめの一部（行バージョン・在庫・`CountOrdersOfCustomer`・`CountOrders(ids[1])`・`dialogs`）。理由は B.10.2 のとおり。申告する。`#orderId` が 0 件は S-14 で落とす計画で、段 2 で通ってしまった場合だけ、実測を添えて申告する。
- 仕様の決定の候補は 0 件（ケース 1 の D-1 は DEC-ORD-113 に決まっており、そのまま当てる）。
- 補助（`ListPageReturn.cs`）を変える必要は出ていない（B.5）。

## B.12 段 2 の記録（実装役。2026-12-20。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `be9092f` の上）

### B.12.1 変えたファイル

- `WebForms_Sample.E2ETests\OrdTfShipScreenTests.cs`：B.4 の OP-1〜OP-3（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`。計 6 ケース）と、private な補助 2 つ（`SwapFirstTwo`・`OpenAndVanishAsync`＝子画面 `dlg` を返す）を、ファイルの末尾に足した（`git diff` の足しだけ。削除は 0 行）。`[Basis]` は B.4 の根拠の列と同じ ID・同じ並び（OP-1：EV-ORD-108・EV-ORD-402・F-5・DEC-ORD-113・DEC-ORD-51・DEC-ORD-23・DEC-ORD-06・DEC-ORD-55・DEC-CMN-08・DEC-CMN-17。OP-2 は EV-ORD-402 → EV-ORD-403。OP-3 は EV-ORD-404 で DEC-ORD-55 無し）。既存のケースの `Expect`・`Assert`・`[Basis]` は変えていない。
- **共通の補助 `ListPageReturn.cs` は変えていない**（`SwapFirstTwo` で `ids` を並べ替えて渡した）。P層（`OrdTf.aspx.cs`・`OrdTfShip.aspx.cs`）は壊す確かめで一時に変えたが、戻した（B.12.4）。`.aspx`（ビュー）は変えていない（`#orderId` の印は code-behind の `LiteralControl` で足した）。
- 呼び出しの順（B.4 のとおり）：確定＝`PostAsync(dlg, "#btnMain1")` → `ExpectDialogClosedAsync(dlg)` → `ExpectParentReloadedAsync()` → 補助 → `ExpectNoDialogAsync()`。取消＝`AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)` → `ExpectParentReloadedAsync()` → 補助 → `ExpectNoDialogAsync()`。閉じる＝`CloseDialogAsync(dlg)` → `ExpectParentReloadedAsync()` → 補助 → `ExpectNoDialogAsync()`。

### B.12.2 最初の流し（足した 6 ケース）

組み立て：`dotnet build WebForms_Sample.E2ETests.csproj`（終了コード 0・エラー 0）。起動の前の確かめ（00:55）：テストのプロセス 0・外の E2E 0・物理メモリの空き 約 7.9 GB・件数は始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。`--list-tests --filter` で数えて 6 件。
**00:55:53〜00:56:48、6 件すべて合格（33 秒）**。**足した 6 ケースは最初から通った**（作りは合っている。段 3・4 は無い）。

### B.12.3 壊す確かめの結果

壊したのは `WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs`（L）・`OrdTfShip.aspx.cs`（C）。行番号は壊す前のもの。**流したのは、足した 6 ケース**（`Name~の後に保持したページが無くなっていたら`。S-16 だけ 1 ケース）。組み立ては `MSBuild WebForms_Sample.csproj`（終了コード 0・エラー 0 を読んでから流した。P層の変更は code-behind だけで、`.aspx` は変えていないので、ビューが開かない形の無効は無い）。落ちた行は `ListPageReturn.cs` の行（57＝`ExpectListAsync` の件数／59＝同 1 列目の文字／135＝`#orderList` が見える〔`Long`〕／136＝`#orderId` が 0 件／137・138＝`#messageArea`／139＝`#CustomerID`／140＝`#pageInfo`／141＝`#totalCount`／143＝`#pageNo`／「前へ」149〜152／「復帰」163〜167）か、`OrdTfShipScreenTests.cs` の行（`afterDisplay` の中・`ExpectDialogClosedAsync` の 286）。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実測） | 流した時刻（壁。テストの所要） |
| --- | --- | --- | --- | --- | --- |
| S-1 | L:128 `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` → `pageNo = 1;` | 6/6 | 140 `#pageInfo` =「2 / 2 ページ」 | `expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'` | 00:57:13〜00:58:43（59 秒） |
| S-2 | L:150 の `ExecuteSearch(pageNo)` の後に `if (st != null) this.PPageNo = st.PageNo;` | 3/6（「前へ」） | 149 「前へ」の後の `#pageInfo` =「1 / 2 ページ」。「復帰」3 は合格 | `expected '1 / 2 ページ'／But was: '2 / 2 ページ'` | 00:59:10〜01:00:29（49 秒） |
| S-3 | 同じ後に `if (st != null) OrdTfListState.Save(st);` | 3/6（「復帰」） | 163 「復帰」の後の `#pageInfo` =「2 / 3 ページ」。「前へ」3 は合格 | `expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 01:00:46〜01:02:04（49 秒） |
| S-4 | L:120 `SelectIfExists(this.CustomerID, st.CustomerID);` をコメントに | 6/6 | 139 `#CustomerID` = K | `expected to have value '<K>'／But was: ''`（K は実行ごとに違う） | 01:02:21〜01:03:49（59 秒） |
| S-5 | L:596 の `rv.TotalCount` を、`?back=1` のときだけ +1 | 6/6 | 141 `#totalCount` =「全 40 件」 | `expected '全 40 件'／But was: '全 41 件'` | 01:04:07〜01:05:38（59 秒） |
| S-6 | L:545 の `DataBind()` の後に、`?back=1` のときだけ `Rows[0].Visible = false;` | 6/6 | 57 一覧の行の数 | `expected to have count '20'／But was: '19'` | 01:05:54〜01:07:24（1 分） |
| S-7 | L:599 の `pageNo.Text` を、`?back=1` のときだけ `"1"` | 6/6 | 143 `#pageNo` = 2 | `expected to have value '2'／But was: '1'` | 01:07:40〜01:09:11（59 秒） |
| S-8 | L:305 `UOC_btnPagePrev_Click` の `MovePage` の後に `totalCount.Text = "全 41 件";` | 3/6（「前へ」） | 150 「前へ」の後の `#totalCount` | `expected '全 40 件'／But was: '全 41 件'` | 01:09:27〜01:10:47（50 秒） |
| S-9 | 同じ場所で `Rows[0].Visible = false;` | 3/6（「前へ」） | 57 「前へ」の後の一覧の行 | `expected count '20'／But was: '19'` | 01:11:07〜01:12:27（49 秒） |
| S-10′ | L:150 の後（`?back=1` のときだけ）に、Session のカウンタが 2 以上のとき `totalCount.Text = "全 61 件";` | 3/6（「復帰」） | 164 「復帰」の後の `#totalCount` | `expected '全 60 件'／But was: '全 61 件'` | 01:12:43〜01:14:03（49 秒） |
| S-11′ | 同じ条件で `Rows[0].Visible = false;` | 3/6（「復帰」） | 57 「復帰」の後の一覧の行 | `expected count '20'／But was: '19'` | 01:14:23〜01:15:41（49 秒） |
| S-12′ | 同じ条件で `pageNo.Text = (PPageNo + 1).ToString();` | 3/6（「復帰」） | 166 「復帰」の後の `#pageNo` | `expected value '2'／But was: '3'` | 01:15:57〜01:17:18（49 秒） |
| S-13′ | `?back=1` の 1 回目に Session の別のキーへ固定の知らせを書き、2 回目以降の `?back=1`（L:147 の後）と `MovePage`（L:347 の後）が `AddMessage(false, …)` で足す | **6/6** | 152（「前へ」の最後の `#messageArea` が空）・167（「復帰」の最後の `#messageArea` が空）。1 回目の戻りの確かめは通った | `行の数が違う（期待 0：／実際 1：[(text-info) 固定の知らせ]）領域の文字：固定の知らせ` | 01:17:44〜01:19:20（1 分 4 秒） |
| S-14 | L:150 の後（`?back=1` のときだけ）に `this.messageArea.Parent.Controls.Add(new LiteralControl("<span id=\"orderId\"></span>"))` | **6/6** | **136 `#orderId` が 0 件。落ちた**（見込みどおり。「落とせない」は不要） | `Locator expected to have count '0'／But was: '1'`（6 ケースとも。子画面が閉じ親が再読み込みされるのを待ってから補助を呼ぶので、新しい画面で確かめている） | 01:19:36〜01:21:06（1 分） |
| S-15 | L:330 `FxRedirect("~/Aspx/OrdTf/OrdTf.aspx?back=1")` → `?back=1` なし | 6/6 | OP-1・OP-2 は 138 `#messageArea`。OP-3 は 139 `#CustomerID` | OP-1・OP-2：`行の数が違う（期待 1：Info:受注 ID … ／実際 0：[]）`。OP-3：`expected to have value '<K>'／But was: ''` | 01:21:23〜01:22:55（1 分 1 秒） |
| S-16 | L:330 の `FxRedirect(...)` をコメントに。**OP-3 の「前へ」の 1 ケースだけ**流した（時間切れの形） | 1/1 | 135 `#orderList` が見える（`Long`） | `Locator expected to be visible`（**1 m 5 s**） | 01:23:12〜01:24:47 |
| N-3 | C:144（確定の B層の呼び出し）→ `new OrdTfReturnValue()`（DB を更新せず成功を返す） | 2/6（OP-1） | `afterDisplay` の DB の確かめ（`OrdTfShipScreenTests.cs:2292`。出荷日。表示の確かめは通ってから落ちた） | `Expected: 2198-05-01 00:00:00／But was: null` | 01:25:04〜01:26:25（49 秒）。N-3b・N-4 と同じ組み立て・同じ流し（GA） |
| N-3b | C:230（取消の「はい」の B層の呼び出し）→ `new OrdTfReturnValue()` | 2/6（OP-2） | `afterDisplay`（`:2324`。出荷日が NULL） | `Expected: null／But was: 2198-04-05 00:00:00` | GA の同じ流し |
| N-4 | C:213 の `this.CloseModalScreen();`（閉じる）をコメントに | 2/6（OP-3） | `CloseDialogAsync` の `ExpectDialogClosedAsync`（`OrdTfShipScreenTests.cs:286`。10 秒） | `Expected: True／But was: False`（`Assert.That(dlg.IsClosed, Is.True, "子画面が閉じていない")`） | GA の同じ流し |
| N-1 | C:294 の `else OrdTfListState.PutMessage(OrdTfListState.InfoKey, message);` をコメントに | 4/6（OP-1・OP-2） | 138 `#messageArea` = 完了の情報 1 行 | `行の数が違う（期待 1：Info:受注 ID … の出荷情報を更新しました。／実際 0：[]）`（取消は「の出荷を取り消しました。」） | 01:26:43〜01:28:13（1 分）。N-5 と同じ組み立て（GB） |
| N-5 | C:213 の前に `OrdTfListState.PutMessage(OrdTfListState.ErrorKey, "対象のデータは存在しません。");`（閉じるの戻りにエラー行） | 2/6（OP-3） | 137 `#messageArea` が空 | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）` | GB の同じ流し |
| N-2 | C:294 の `InfoKey` → `ErrorKey`（成功の知らせをエラーで運ぶ） | 4/6（OP-1・OP-2） | 138 `#messageArea`（種類） | `種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 受注 ID … の出荷情報を更新しました。]` | 01:28:29〜01:29:52（51 秒）（GC） |
| N-6 | C:295（`Done` の `this.CloseModalScreen();`）をコメントに | 4/6（OP-1・OP-2） | `ExpectDialogClosedAsync`（`OrdTfShipScreenTests.cs:286`） | `Expected: True／But was: False`（子画面が閉じていない。13〜16 秒） | 01:30:08〜01:31:46（1 分 8 秒）（GD） |
| V-B1 | OP-3 の本体：補助に渡す `ids` を並べ替えず（`ids`） | 2/6（OP-3） | `ListPageReturn.cs:59`（一覧の行の 1 列目の文字） | `expected text '248872'／But was: '248871'`（復帰：`'248913'／'248912'`。**並べ替え（`SwapFirstTwo`）が要ること**を示した） | 01:32:19〜01:33:39（49 秒）。V-B2・V-B3 と同じ組み立て・同じ流し |
| V-B2 | OP-2 の本体：`afterDisplay` の `CountOrdersOfCustomer(k)` の期待を 40 → 41 | 2/6（OP-2） | `OrdTfShipScreenTests.cs:2328`（`afterDisplay`。表示の確かめを通ってから） | `Expected: 41／But was: 40` | 同じ流し |
| V-B3 | OP-1 の本体：`OpenAndVanishAsync` の後に一時の行 `TestData.DeleteOrder(ids[0]);`（共有のメソッドは変えない。確定が `ERR-NOTFOUND` の道へ） | 2/6（OP-1） | 138 `#messageArea`（期待は完了の情報 1 行） | `種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（**意図した道が `ERR-NOTFOUND` でないことを `#messageArea` が見分ける**） | 同じ流し |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（B.10.2 の「期待 → 壊し方」の対応のとおり）。**S-14（`#orderId` が 0 件）は 6 ケースとも落ちた**（B.10.2 の見込みどおり。「落とせない」の申告は不要）。**B.10.2 の表の記述は、実際に流した形と同じ**（見込みと違った行は無いので、変えていない）。
- **落とせなかった期待（例外は 2 つ）**：(1) `afterDisplay`「閉じるが DB を更新していない」（行バージョン 1・出荷日 NULL）：落とす壊し方が作れない（閉じるは `CloseModalScreen()` だけで、DB を更新する分岐が無い。B.10.2 の見込みどおり）。(2) `afterDisplay` の付随の確かめのうち、その行自身では落としていないもの：行バージョン（OP-1〜OP-3）・在庫の 9・11（OP-1・OP-2）・`CountOrdersOfCustomer(k)` = 40（OP-1・OP-3。OP-2 は V-B2 で落ちた）・`CountOrders(ids[1])` = 0（OP-1〜OP-3）・`dialogs` が空（OP-1〜OP-3）。理由：成功したことは N-3・N-3b（出荷日）で示した。在庫・行バージョンの決まりは B層の既存のテスト（`OrdTfShipSave_*`・`OrdTfShipCancel_*`）が受け持つ。落とすには B層の SQL を壊す必要があり、この回の範囲（B層は変えない）の外。`dialogs` は子画面の script にネイティブの `confirm`・`alert` を足す P層の変更が要る。
- **`ExpectParentReloadedAsync`（親の印が消えるのを待つ）は待ちであって期待ではない**ので、落とす壊し方を持たない（B.10.2 のとおり。S-16 の実測でも、`FxRedirect` を外して落ちたのは `#orderList`〔`Long`〕で、印の待ちは通った）。
- 壊し方が手前の前提（開く画面・件数・完了の知らせ）で先に落ちたものは無い。時間切れの形は S-16 だけで、1 ケースに絞って 1 m 5 s だった。

### B.12.4 戻した後

- 壊した 2 ファイル（`OrdTf.aspx.cs`・`OrdTfShip.aspx.cs`）の `md5sum` が壊す前と一致（`b663515e…`・`d36af263…`。`OrdTf.aspx` は変えていない。`cd253bdc…`）。`git status` も P層のファイルは変更なし。更新時刻を今にして Web を組み直した（01:31:55。終了コード 0）。テストのファイル（V-B の一時の変更）は、壊す前の `OrdTfShipScreenTests.cs` と `md5sum` が同じ（`eaccc7a5…`。`ListPageReturn.cs` は `fc8b7b8d…`）ことを確かめ、組み直した（終了コード 0・エラー 0）。
- `OrdTfShipScreenTests` を B.10.4 の 5 回に分けて流した（`--list-tests --filter` で数えて 16＋19＋22＋20＋23＝100＝クラスの全体）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。テストの所要） |
| --- | --- | --- | --- | --- |
| 1 | `確定_` のうち `ERR_`・`競合`・`検証`・`送料`・`出荷日` を含む | 16 | 合格 16 | 01:34:25〜01:35:55（1 分 10 秒） |
| 2 | `確定_` の残り（足した 2 ケースを含む） | 19 | 合格 19 | 01:36:04〜01:37:48（1 分 24 秒） |
| 3 | `取消_`・`子画面_`・`出荷_`（`Name!~確定_`。足した 2 ケースを含む） | 22 | 合格 22 | 01:37:56〜01:40:05（**1 分 50 秒。壁は 2 分 9 秒**） |
| 4 | `閉じる_`（`Name!~確定_`。足した 2 ケースを含む） | 20 | 合格 20 | 01:40:14〜01:42:02（1 分 27 秒） |
| 5 | `一覧_`・`詳細_`・`表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 23 | 合格 23 | 01:42:13〜01:43:44（1 分 11 秒） |

- 起動の前の確かめ（各回の前後。テストのプロセス 0・外の E2E 0・物理メモリの空き 約 7.7〜8.1 GB）で、途中に始まった外のプロセスは無かった。壁の時間が 2 分を超えた回は、回 3（2 分 9 秒。テストの所要は 1 分 50 秒）だけで、分け直していない。
- 件数（`scripts/db-counts.ps1`）：始め（00:55）・終わり（01:43）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### B.12.5 逸脱・気付き

1. **S-14 の `#orderId` の印は、`.aspx` でなく code-behind の `LiteralControl` で足した**（40 回目の W-15 と同じ形）。そのため、ビューが開かない形の無効は無く、Web の組み立ては `MSBuild` の終了コード 0 だけで足りた。
2. **確かめと流しを別のメッセージで出した**（今回の指示）。ただし、壊す確かめの組み立て（Web）と起動の前の確かめを同じメッセージで出した回が複数あった（組み立ては流しでない。確かめは組み立ての後に動き、結果を読んでから流しを起動した）。
3. 行末（2026-12-20 に PowerShell でバイトを数えた）：`OrdTfShipScreenTests.cs` は全行 LF（2360 行・CR 0）。そろえていない。
4. 外の E2E・メモリ・外の作業・デスクトップの操作との重なりによる無効な回は無い。
