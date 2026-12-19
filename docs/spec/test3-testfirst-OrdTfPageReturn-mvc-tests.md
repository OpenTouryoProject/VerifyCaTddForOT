# テスト仕様：一覧のページの戻りの補助を共通にし、出荷の成功の後のページの戻りの E2E を足す・ケース 1 OrdTfPageReturn（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ。A の段 1・2 は ea5860d で起こした。384b3d2 への更新は `LLD/Decisions/Orders.md` に DEC-ORD-113 を足しただけで、A の内容は変えていない）。本文 `LLD/EventSpec/Orders.md`・`HLD/Common.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読む（食い違うときは決定記録が正）。**A の章は期待を足さない・変えないので、仕様の ID は既存のケースの `[Basis]` のまま**。B の章（O-1・O-6）の期待は、B の段 1 で仕様から起こす。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md`、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfPageReturn.md`。
参考（形だけ。**写すときはこのケースのコードと 1 件ずつ突き合わせた**）：39 回目 [OrdTfEditCatchup のケース 1](./test3-testfirst-OrdTfEditCatchup-mvc-tests.md)・40 回目 [OrdTfNotFoundPage のケース 1](./test3-testfirst-OrdTfNotFoundPage-mvc-tests.md)。決定のレポート：[test3-testfirst-OrdTfPageReturn-decisions.md](./test3-testfirst-OrdTfPageReturn-decisions.md)（司令役が書く）。

**この文書の章**：A（補助を共通にする。**この段 1 で書いた**）／B（O-1 の足し方。**段 1 で書いた**。O-6 はケース 2 だけ）。ケース 1 の A の読み方：写しは **MVC_Sample.E2ETests の 5 クラス**（`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。**ケース 1 に `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` は無い**（`grep` で 0 件。ケース 2 だけ）。

---

# A. 補助を共通にする（テストの期待は変えない・弱めない）

## A.0 進め方の前提

- 作る・変えるのは、**テストのプロジェクトだけ**（`MVC_Sample\MVC_Sample.E2ETests\`）：新しいファイル 1 つ（A.2）と、5 クラスの private な写しの削除・呼び出しの呼び替え。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` は変えない（読むだけ）。
- **P層・B層・SQL・`Shared\` は変えない**（アプリは触らない。作りが合っていなかったときの段 3・4 は A には無い。A はテストの補助の整理だけ）。
- **既存のケースの `Expect`・`Assert`・`[Basis]`・`[Test]`・`[TestCase]` を 1 行も消さない・弱めない**。呼び替えるのは、補助の呼び出し行の引数（`page` などを足す）だけ。期待値の変更（`QUALITY.common.md` 3 節）は無い。`Expectation-Change:` は要らない（A.3 のとおり、確かめが減る呼び出し元が無いので、減らす案は作らない）。
- 段 2 で、全 5 クラスの既存のケースがすべて通ること（A.5）と、共通の補助が読む先が正しいこと（A.4）を確かめる。**壊す確かめは「確かめが増える呼び出し元」の分は要らない（増える呼び出し元が無い。A.3）**。A.4 の確かめは、わざと違う値を渡して落ちることの確かめ（一時の変更）。

## A.1 写しの比較（ケース 1 のコードを読んで比べた。2026-12-19。`verify` の `8c37e60`）

**範囲の表の 8 つの補助の、ケース 1 での所在**（定義の行は 2026-12-19 時点）：

| 補助 | 定義のあるクラス（行） | 呼び出しの行（定義を除く。補助の中の行は「補助内」） |
| --- | --- | --- |
| `Range` | Scr:138・Report:155・Detail:172・Edit:203・Ship:1754（5 クラス） | Scr 25（`ids.GetRange(0, 30)` の 2 か所〔690・1231〕は `List<T>.GetRange` で別物。名前が違うので `using static` の `Range` と衝突しない）・Report 6・Detail 16＋補助内 3・Edit 2＋補助内 3・Ship 補助内 3 |
| `ExpectListAsync` | Scr:130・Report:141・Detail:158・Edit:195・Ship:1762（5 クラス） | Scr 44・Report 8・Detail 25＋補助内 3・Edit 2＋補助内 4・Ship 補助内 4 |
| `OpenLastPageAsync` | Edit:2708・Ship:1770 | Edit 5（2768・2787・2807・2826・2848）・Ship 9（1870・1886・1903・1921・1941・1959・1978・1999・2022） |
| `ExpectLastPageReturnAsync` | Detail:1222・Edit:2723・Ship:1800 | Detail 3（1268・1287・1368）・Edit 5（2776・2796・2815・2838・2853）・Ship 9（1876・1892・1910・1930・1948・1968・1986・2008・2031）。**どれも `[TestCase("前へ")]`・`[TestCase("復帰")]` の 2 ケース**（計 34 ケース） |
| `OpenDetailFromLastPageAsync` | Ship:1788 | Ship 6（1887・1922・1960・1979・2000・2023） |
| `RouteDeleteAfterFirstPostAsync` | Ship:1837 | Ship 2（2004・2027） |
| `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` | **ケース 1 に無い** | — |

### A.1.1 `Range`・`ExpectListAsync`（5 クラス）

| 観点 | Scr | Report | Detail | Edit | Ship | 差 |
| --- | --- | --- | --- | --- | --- | --- |
| 行の Locator | `Rows` | `Rows` | `Rows` | `ListRows` | `ListRows` | **名前だけ**。実体はどれも `page.Locator("#orderList tbody tr")` |
| セルの Locator | `Cell(i, 0)` | `Cell` | `Cell` | `ListCell` | `ListCell` | 名前だけ。実体はどれも `行.Nth(i).Locator("td").Nth(0)` |
| `Expect` の並び | 行数 `ToHaveCountAsync(ids.Count)` → 各行の 1 列目 `ToHaveTextAsync(ids[i].ToString())` | 同じ | 同じ | 同じ | 同じ | **無い** |
| `Range` の本体 | `for i = topI..bottomI（降順）: ids[i-1]` | 同じ | 同じ | 同じ | 同じ | **無い**（XML コメントも同じ） |
| 引数 | `IList<int> ids` | 同じ | 同じ | 同じ | 同じ | **無い** |

`Detail` にだけ `RangeAsc`（昇順。2 か所で使用）があるが、写しではない（表の補助でない）。**共通にしない**（A.6）。

### A.1.2 `OpenLastPageAsync`（Edit・Ship）

2 つの本体は**一字違わず同じ**（読んで比べた）：`ListSearchAsync(k)`（`GotoAsync("/OrdTf")` → `SelectAsync("#CustomerID", k)` → `ClickAsync("#btnMain1")`。2 クラスの `ListSearchAsync` も同じ）→ `ClickAsync("#btnPageLast")` → `#pageInfo` =「3 / 3 ページ」→ `#totalCount` =「全 41 件」→ `ExpectListAsync([ids[0]])`。差は **無い**。`SelectAsync`（表示を待って `SelectOptionAsync`）・`ClickAsync`（`ToBeEnabledAsync` を待って `ClickAsync`）は、5 クラスとも同じ本体（A.1.5）。

### A.1.3 `ExpectLastPageReturnAsync`（Detail・Edit・Ship）

| 観点 | Detail | Edit | Ship |
| --- | --- | --- | --- |
| 引数 | `(k, ids, check)` | `(k, ids, check, bool notFoundRow, Action afterDisplay = null)` | `(k, ids, check, params MsgRow[] rows)` |
| 先頭の確かめ | なし | なし | **`ExpectDialogClosedAsync()`（`#shipDialog` が `ToBeHidden`）** |
| `#orderList` が見える | ○（1 番目） | ○（1 番目） | ○（2 番目） |
| `#orderId` が 0 件 | ○ | ○ | ○ |
| `#messageArea` | **常に** `ExpectRowsAsync(ErrorRow(MsgNotFound))`（1 行） | `notFoundRow` が真なら `ErrorRow(MsgNotFound)` の 1 行、偽なら `ExpectNoRowsAsync`（空） | `rows` が空なら `ExpectNoRowsAsync`、あれば `ExpectRowsAsync(rows)`（`ErrorRow(MsgNotFound)` ＋任意で `InfoRow`） |
| `#CustomerID` = k | ○ | ○ | ○ |
| ページ・総件数 | `ExpectPageAsync("2 / 2 ページ", "全 40 件")`（`#pageInfo` → `#totalCount`） | 同じ 2 つを直書き（同じ順） | 同じ（直書き） |
| 一覧 | `ExpectListAsync(Range(ids, 21, 2))` | 同じ | 同じ |
| `#pageNo` =「2」 | ○ | ○ | ○ |
| 表示の後の仕掛け | なし | **`afterDisplay()`（`#pageNo` の確かめの直後・「前へ」「復帰」の前。同期の `Action`）** | なし |
| 「前へ」 | `ClickAsync("#btnPagePrev")` → ページ「1 / 2 ページ」・「全 40 件」→ 一覧 `Range(ids, 41, 22)` → `ExpectNoRowsAsync` | 同じ（直書き） | 同じ（直書き） |
| 「復帰」の仕込み | `data.NewOrder(customerId: k, orderDate: new DateTime(2198, 3, 1).AddDays(j))` を j = 1〜20 | 同じ | 同じ |
| 「復帰」で詳細へ | **`ClickOrderIdAsync(0)`**（`Cell(0,0).Locator("a")` が見えるのを待って押す） | **直書き**（`ListCell(0,0).Locator("a")` が見えるのを待って押す） | **`ClickFirstRowLinkAsync()`**（同じ手順） |
| 詳細の確認 | `#orderId` = `ids[20]` | 同じ | 同じ |
| 戻る | `ClickAsync("#btnBack")` | 同じ | 同じ |
| 戻った後 | 「2 / 3 ページ」・「全 60 件」→ 一覧 `Range(ids, 41, 22)` → `#pageNo` =「2」→ `ExpectNoRowsAsync` | 同じ | 同じ |
| `check` の分岐 | `== "前へ"` なら「前へ」、**それ以外はすべて「復帰」** | 同じ | 同じ |

**まとめ**：3 つの本体の差は、(1) `#shipDialog` が閉じていること（Ship だけ）、(2) `#messageArea` の行（Detail は常に 1 行・Edit は 1 行か空・Ship は任意）、(3) `afterDisplay`（Edit だけ）の 3 つ。「復帰」の詳細へのリンクの押し方は 3 つの書き方（`ClickOrderIdAsync`・直書き・`ClickFirstRowLinkAsync`）だが、**手順は同じ**（先頭行の 1 列目の `<a>` が見えるのを待って押す）。待ち方・`Expect` の並び・数値・文言は、上のとおり同じ。`MsgNotFound` の定数は 4 クラスとも同じ文言（「対象のデータは存在しません。」）で、共通の補助は定数を持たず、呼び出し元が `MsgRow` を渡す。

### A.1.4 `OpenDetailFromLastPageAsync`・`RouteDeleteAfterFirstPostAsync`（Ship だけ）

| 補助 | 本体 | ケース 1 内の写し |
| --- | --- | --- |
| `OpenDetailFromLastPageAsync(ids)` | `ClickFirstRowLinkAsync()`（`ListCell(0,0)` の `<a>` が見えるのを待って押す）→ `#orderId` = `ids[0]` → `#btnShip` が `ToBeEnabledAsync` | 無い（Ship だけ） |
| `RouteDeleteAfterFirstPostAsync(orderId)` | `page.RouteAsync("**/*", …)`：POST の最初の 1 回（`Interlocked.Exchange(ref routed, 1) == 0`）だけ `route.FetchAsync(MaxRedirects = 0)` → `TestData.DeleteOrder(orderId)` → `FulfillAsync(r)`。ほかは `ContinueAsync`。`PlaywrightException` は無視、ほかの例外は `hook.RecordAsync(ex, route, r)`（TearDown で失敗にする） | **同じ本体が `OrdTfShipScreenTests` の既存のケースの中に直書きである**（1534。`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`。削除する受注 ID は `e.O`）。表の補助でないので**触らない**（A.6） |

状態：`routed`（クラスの `int` のフィールド。`SetUp` で 0 に戻す。上の 1534 の直書きも同じフィールドを使う）と `hook`（クラスの `HookGuard`。`TearDown` が `hook.Error` を見る）。

### A.1.5 操作の部品（共通にしない・読み方の確認）

`SelectAsync`・`ClickAsync`・`Loc`・`ListRows`/`Rows`・`ListCell`/`Cell` は、5 クラスとも**同じ本体**（`Expect` で表示・活性を待ってから操作する。`ClickAsync` は `ToBeEnabledAsync`、`SelectAsync` は `ToBeVisibleAsync`）。表に無い補助なので**共通にしない**が、共通の補助は同じ待ち方を自分の中に持つ（A.2）。

## A.2 共通の補助（名前・置き方・シグネチャ）

**ファイル**：`MVC_Sample\MVC_Sample.E2ETests\ListPageReturn.cs`（`MessageRows.cs` と同じ置き方：UTF-8 BOM・ファイルヘッダ〔バナー・クラス情報・更新履歴〕・`namespace MVC_Sample.E2ETests`・`internal static class ListPageReturn`）。ヘッダに仕様の出どころ（この文書）を書く。**クラス名は `ListPageReturn`**（一覧のページの戻りの補助。`Range` と `ExpectListAsync` も入れる：どちらも `ExpectLastPageReturnAsync` の部品で、写しが同じ 5 クラスにあるため）。

**呼び替えの形**：5 クラスは `using static MVC_Sample.E2ETests.ListPageReturn;`（`MessageRows` と同じ書き方）を足し、写しの private メソッドを消す。`Range(ids, 41, 22)` の呼び出しは**そのまま**（名前が同じ。net48 に `System.Range` は無い。**ケース 2（net10.0）の段 1 で、`System.Range` との名前の衝突を確かめる**〔引き継ぎ〕）。ほかの補助の呼び出しは、**`page`（と必要なら `data`）を先頭の引数に足す**。

| 共通の補助（`internal static`） | シグネチャ | 本体（写しの和） |
| --- | --- | --- |
| `Range` | `List<int> Range(List<int> ids, int topI, int bottomI)` | A.1.1 のとおり（5 つとも同じ本体） |
| `ExpectListAsync` | `Task ExpectListAsync(IPage page, IList<int> ids)` | `Expect(page.Locator("#orderList tbody tr")).ToHaveCountAsync(ids.Count)` → 各行 `td` の 0 列目 `ToHaveTextAsync(ids[i].ToString())`（A.1.1） |
| `OpenLastPageAsync` | `Task OpenLastPageAsync(IPage page, string k, List<int> ids)` | A.1.2 のとおり（`GotoAsync("/OrdTf")` → `#CustomerID` を k に（表示を待つ）→ `#btnMain1`（活性を待つ）→ `#btnPageLast`（活性を待つ）→「3 / 3 ページ」「全 41 件」→ `ExpectListAsync(page, [ids[0]])`） |
| `ExpectLastPageReturnAsync`（主） | `Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, bool dialogClosed, Action afterDisplay, params MsgRow[] rows)` | A.1.3 の 3 つの和。**`dialogClosed`・`afterDisplay` は引数で選ぶ**（下） |
| `ExpectLastPageReturnAsync`（`afterDisplay` なし） | `Task ExpectLastPageReturnAsync(IPage page, TestData data, string k, List<int> ids, string check, bool dialogClosed, params MsgRow[] rows)` | 主に `afterDisplay: null` で委譲する薄い版（Detail・Ship の呼び出しを短くする。確かめは足さない・外さない） |
| `OpenDetailFromLastPageAsync` | `Task OpenDetailFromLastPageAsync(IPage page, List<int> ids)` | A.1.4 のとおり |
| `RouteDeleteAfterFirstPostAsync` | `Task RouteDeleteAfterFirstPostAsync(IPage page, HookGuard hook, int orderId)` | A.1.4 のとおり。**`routed` は呼び出しごとのローカル変数**（`int routed = 0;` をラムダが捕まえる）にする。クラスのフィールド `routed` は、直書きの 1534 が使うので残す。この補助は 1 つの `page` に 1 回だけ呼ぶ（今の 2 か所もそう）ので、フィールド版と同じ動き（最初の POST だけ）。`hook` は呼び出し元のクラスの `HookGuard` を渡し、`TearDown` の `hook.Error` の確かめは変えない |

**どの引数の既定値も、確かめを黙って外さない**（`ExpectLastPageReturnAsync`）：
- `dialogClosed`（`#shipDialog` が `ToBeHidden`）：**既定値なし・必須**。Ship の呼び出しは `true`、Detail・Edit は `false`（Ship だけが確かめていた。Detail・Edit は今まで確かめていないので `false` は確かめを外すのでなく、今までと同じ）。
- `rows`：`params` なので省略すると**空＝「`#messageArea` が空」を確かめる**（確かめを外す向きでなく、厳しい向き）。Edit の `notFoundRow = false` は「行なし」、`true` は `ErrorRow(MsgNotFound)`。Detail は常に `ErrorRow(MsgNotFound)`。
- `afterDisplay`：主の版では必須（`null` 可）。省略した版（上の薄い版）は **「何も実行しない」＝今の Detail・Ship と同じ**（確かめを持たない呼び出し元が、確かめを外すことにならない）。実行する位置は今の Edit と同じ（`#pageNo` の確かめの直後・「前へ」「復帰」の分岐の前）。
- `check`：`"前へ"` なら「前へ」、**それ以外は「復帰」**（今の 3 つの写しと同じ）。**今の呼び出しは 2 値だけ**。タイプミスの `check` が黙って「復帰」になるのを避けるため、`"前へ"`・`"復帰"` 以外は `Assert.Fail` する（呼び出し元が増やす確かめ。アプリへの確かめでなく、引数の確かめ。今の呼び出しは全部 2 値なので、挙動は変わらない）。
- 受注の追加（「復帰」の仕込み）は、**呼び出し元の `data`（`TestData` の実体）に作らせる**（後片付けは `data` が登録している。共通の補助が別の `TestData` を作らない）。

**呼び替えの数**（目安）：`ExpectListAsync(` → `ExpectListAsync(page, `（Scr 44・Report 8・Detail 25・Edit 2 の呼び出し行。補助内の行は補助ごと移る）／`OpenLastPageAsync(` → `OpenLastPageAsync(page, `（Edit 5・Ship 9）／`ExpectLastPageReturnAsync(` の引数（Detail 3・Edit 5・Ship 9）／`OpenDetailFromLastPageAsync(`（Ship 6）／`RouteDeleteAfterFirstPostAsync(`（Ship 2）。Edit・Ship・Detail の写しは、`ClickOrderIdAsync`・`ClickFirstRowLinkAsync` の呼び出しが補助内だけなら、写しの `ClickFirstRowLinkAsync`（Ship）は補助と一緒に消す（ほかの呼び出しが残る場合は残す。`grep` で確かめて決める）。**Detail の `ClickOrderIdAsync`・`ExpectPageAsync` は表に無く、補助の外でも使うので残す**。

## A.3 呼び出し元ごとの、共通化の前と後の確かめ（減るものが無いことの表）

**結論：確かめが減る呼び出し元は無い。確かめが増える呼び出し元も無い**（`check` の引数の確かめを除く：今の呼び出しは全部 `"前へ"`・`"復帰"` なので、通る・落ちるは変わらない）。下の表の「後」は、A.2 の呼び出しを置いたときの確かめ。

### A.3.1 `ExpectListAsync`・`Range`

| 呼び出し元（クラスのテスト） | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfScreenTests` の呼び出し 44（`検索_*`・`並べ替え_*`・`ページ番号_*` など。`Range` 25） | `#orderList tbody tr` の件数＝ids の件数・各行の 1 列目の文字＝ids[i] | 同じ（同じ Locator・同じ順の `Expect`） | 変わらない |
| `OrdTfReportScreenTests` の呼び出し 8（`戻る_*`・`帳票_*`。`Range` 6） | 同じ | 同じ | 変わらない |
| `OrdTfDetailScreenTests` の呼び出し 25（`詳細_*`・`一覧_*` など。`Range` 16。`RangeAsc` は別） | 同じ | 同じ | 変わらない |
| `OrdTfEditScreenTests` の呼び出し 2（`顧客選択_他の利用者が消した顧客は…`・`保存_編集で消されていたら…`。`Range` 2） | 同じ（Locator の名前が `ListRows`・`ListCell`。実体は同じ） | 同じ | 変わらない |
| `OrdTfShipScreenTests`（直の呼び出しは 0。補助内の 4 つは、A.3.2・A.3.3 の補助が移る） | — | — | — |

### A.3.2 `OpenLastPageAsync`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfEditScreenTests` の 5 つ（`キャンセル_登録で保持した…`・`顧客選択_ERR_NOTFOUND…`・`商品選択_ERR_NOTFOUND…`・`保存_ERR_NOTFOUND…`・`編集_読み込みのERR_NOTFOUND…`） | 一覧を K で検索 → `#btnPageLast` →「3 / 3 ページ」・「全 41 件」・一覧 1 行 = `ids[0]` | 同じ | 変わらない |
| `OrdTfShipScreenTests` の 9 つ（`表示_*`・`確定_*`・`取消_*`・`閉じる_*` の NP） | 同じ | 同じ | 変わらない |

### A.3.3 `ExpectLastPageReturnAsync`（各呼び出し元は 2 ケース。「前へ」「復帰」とも）

| 呼び出し元 | 前に確かめていたこと（Expect の並び） | 後に確かめること（共通の補助への引数） | 増減 |
| --- | --- | --- | --- |
| `OrdTfDetailScreenTests` の 3 つ（`詳細_読み込みの…`・`削除_ERR_NOTFOUNDで…`・`詳細の編集_ERR_NOTFOUNDで…`） | `#orderList` 見える・`#orderId` 0 件・**`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行**・`#CustomerID` = k・「2 / 2 ページ」「全 40 件」・一覧 `Range(21, 2)`・`#pageNo` =「2」・「前へ」：…／「復帰」：… | `dialogClosed: false`・`rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` なし。同じ並び（`#shipDialog` は確かめない＝今と同じ） | 変わらない |
| `OrdTfEditScreenTests` `キャンセル_登録で…` | 同じ並び・**`#messageArea` が空**・**`afterDisplay` = `Assert.That(dialogs, Is.Empty, "変更が無いので確認は出ない")`** | `dialogClosed: false`・`rows` なし（空）・`afterDisplay` = **同じ `Assert`**（呼び出し元のラムダ。位置も同じ） | 変わらない |
| 同 `顧客選択_ERR_NOTFOUND…`・`商品選択_ERR_NOTFOUND…`・`編集_読み込みのERR_NOTFOUND…` | 同じ並び・`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行（`notFoundRow = true`） | `dialogClosed: false`・`rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` なし | 変わらない |
| 同 `保存_ERR_NOTFOUND…` | 同じ並び・1 行・**`afterDisplay` = `Assert.That(TestData.CountOrdersOfCustomer(c.K), Is.EqualTo(40))`** | `dialogClosed: false`・`rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` = **同じ `Assert`** | 変わらない |
| `OrdTfShipScreenTests` の NP-1〜NP-7（`表示_一覧から`・`表示_詳細から`・`確定_一覧から`・`確定_詳細から`・`取消_一覧から`・`取消_詳細から`・`閉じる_詳細の再読み込みの…`）の 7 つ | **`#shipDialog` が閉じている**・`#orderList` 見える・`#orderId` 0 件・**`#messageArea` = `ErrorRow(MsgNotFound)` の 1 行**・（以下同じ並び） | **`dialogClosed: true`**・`rows = [ErrorRow(MsgNotFound)]`・`afterDisplay` なし | 変わらない（`#shipDialog` の確かめを**引数で残す**） |
| 同 NP-8・NP-9（`確定_詳細の再読み込みの…完了の知らせも出す`・`取消_詳細の再読み込みの…`）の 2 つ | 同じ・`#messageArea` = `ErrorRow(MsgNotFound)` ＋ `InfoRow("受注 ID … の出荷情報を更新しました。" / "…を取り消しました。")` の 2 行 | `dialogClosed: true`・`rows = [ErrorRow, InfoRow]`（今と同じ 2 行） | 変わらない |

**Ship の `ExpectDialogClosedAsync()`**（クラスの private。`#shipDialog` が `ToBeHidden`。Ship のほかの場所でも使うので残す）は、共通の補助の中では **`page.Locator("#shipDialog")` の `ToBeHiddenAsync`** と書く（同じ確かめ。`ExpectDialogClosedAsync` を共通のファイルに出さない：1 つの場所だけが使うため）。共通の補助の位置は今の Ship と同じ（**最初**）。

### A.3.4 `OpenDetailFromLastPageAsync`・`RouteDeleteAfterFirstPostAsync`

| 呼び出し元 | 前に確かめていたこと | 後に確かめること | 増減 |
| --- | --- | --- | --- |
| `OrdTfShipScreenTests` の 6 つ（NP-2・4・6・7・8・9） | 先頭行のリンクを押す → `#orderId` = `ids[0]` → `#btnShip` が活性 | 同じ | 変わらない |
| `OrdTfShipScreenTests` の NP-8・NP-9（2 つ） | 最初の POST だけ捕まえて、コミットの後に受注を消して成功の応答を返す・route の中の例外を `hook` に控え、`TearDown` で失敗にする | 同じ（`routed` がローカルになるだけ。`hook` は同じ実体） | 変わらない |

**確かめが増える呼び出し元：無し**。したがって「増えた期待 → それを落とす壊し方」は無い。**減る形：無し**。したがって共通化をやめる案・`Expectation-Change:` は無い。

## A.4 段 2 の確かめ：共通の補助が読む先が正しいこと（Red の段。既存の画面で確かめる）

「テストの補助（窓・要素の探し方）を変えたら、変えた補助で読む先が正しいこと（同じ名前の要素が別の窓にあっても取り違えない）を、Red の段で既存の画面を使って確かめる」を、次のとおり当てる。**共通の補助にわざと違う値を渡して（一時の変更）、意図した行で落ちること**を、**呼び出し元のクラスごとに**確かめる（共通化では、全クラスが同じ実体を読むので、1 クラスが通っても、別のクラスの `page` の渡し間違い・補助の中の取り違えは分からない）。**落ちるはずの値は、`But was:` などで読んで記録する**。壊したのに通ったら、まず壊し方が効いたか（`--no-build` でないか・組み直したか）を疑う。

ケース 1 に「窓」は 1 つ（`page`。ダイアログは同じ `page` の中の要素）。取り違えうるのは（(a) は V-14〔V-12 は `#orderList` で落ちるので (a) には届かない〕、(d) は V-11 で確かめる）、(a) 一覧の `#orderId`（0 件のはず）と詳細の `#orderId`、(b) 一覧の `#messageArea` と詳細・ダイアログの同名の領域、(c) 一覧の `#pageInfo`・`#totalCount`・`#pageNo`、(d) `#shipDialog` が閉じていること。

| # | 確かめること | 一時の変更（呼び出し元・渡す値） | 落ちるはずの行・値 | 走らせる範囲 |
| --- | --- | --- | --- | --- |
| V-1 | `ExpectListAsync`（Scr）が一覧の件数を読む | `OrdTfScreenTests.検索_すべての条件の指定` の最初の `ExpectListAsync(page, …)` の引数に、ids を 1 件足す | `Rows` の件数：`expected N+1／But was: N`（`ToHaveCountAsync`） | Scr の 1 回 |
| V-2 | 同（Report） | `OrdTfReportScreenTests.戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される` の最初の呼び出しに 1 件足す | 同じ形 | Report の 1 回 |
| V-3 | 同（Detail）。**1 列目のセルを読んでいること**（行の中の別の列でない） | `OrdTfDetailScreenTests.詳細_存在しない受注は一覧へ戻りエラーを表示する` の最初の呼び出しで、先頭 2 件の並びを入れ替える | `Cell(0, 0)` の文字：`expected '<ids[1]>'／But was: '<ids[0]>'` | Detail の 1 回 |
| V-4 | 同（Edit。写しが `ListRows`/`ListCell` を使っていたのが、共通では `page.Locator` 直） | `OrdTfEditScreenTests.顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ` の `ExpectListAsync(Range(ids, 5, 1))` を `Range(ids, 5, 2)` にする（件数が 1 件少ない） | 件数：`expected 4／But was: 5` | Edit の 1 回 |
| V-5 | `OpenLastPageAsync` が**一覧の `#totalCount`** を読む（Edit・Ship） | 共通の補助の `"全 41 件"` を `"全 42 件"` にする | `#totalCount`：`expected '全 42 件'／But was: '全 41 件'`。`OrdTfEditScreenTests.編集_読み込みのERR_NOTFOUND…`（2 ケース）・`OrdTfShipScreenTests.表示_一覧から…`（2 ケース）の 4 ケース。**呼び出し元ごとに別の run** | Edit 1 回・Ship 1 回 |
| V-6 | `OpenLastPageAsync` が**一覧の `#pageInfo`** を読む | 共通の補助の `"3 / 3 ページ"` を `"2 / 3 ページ"` にする | `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。同じ 4 ケース（呼び出し元ごとに別の run） | Edit 1 回・Ship 1 回 |
| V-7 | `ExpectLastPageReturnAsync` が一覧の `#messageArea` を読む（空と 1 行の取り違え。詳細の同名の領域でない） | `OrdTfDetailScreenTests.詳細_読み込みのERR_NOTFOUNDでページが無くなっていたら最終ページ` の `rows` を空にする（`ExpectLastPageReturnAsync(page, data, k, ids, check, false)`）。Ship は `表示_一覧から…` の `rows` を `InfoRow("x")` にする。Edit は `顧客選択_ERR_NOTFOUND…` の `rows` を空にする | `#messageArea`：`行の数が違う（期待 0／実際 1：…対象のデータは存在しません。）`（Detail・Edit）／Ship は期待が `InfoRow("x")` の 1 行で行の数は同じ。判定は Error から順に回るので、最初に返るのは `種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（Detail・Edit の落ち方は上の `行の数が違う`） | Detail・Edit・Ship の各 1 回（それぞれ 2 ケース） |
| V-8 | 同 `#CustomerID`（一覧の入力欄） | Ship `確定_一覧から…` の `k` を `k + "x"`（`ExpectLastPageReturnAsync` の第 3 引数だけ。`OpenLastPageAsync` には元の `k`） | `#CustomerID`：`expected value '<k>x'／But was: '<k>'` | Ship 1 回 |
| V-9 | 同 一覧の行（`Range(ids, 21, 2)`）が一覧のものであること | Ship `確定_詳細から…` の `ids` を、並びを反転した別の `List<int>` にして `ExpectLastPageReturnAsync` だけに渡す | `Cell(0, 0)` の文字が違う | Ship 1 回 |
| V-10 | **`afterDisplay` が呼ばれ、呼ばれる位置が `#pageNo` の確かめの後（Edit だけの確かめ）** | `OrdTfEditScreenTests.保存_ERR_NOTFOUND…` の `Is.EqualTo(40)` を `Is.EqualTo(41)` にする。`キャンセル_登録で…` の `Is.Empty` を `Is.Not.Empty` にする | `Expected: 41／But was: 40`・`Expected: not <empty>／But was: <empty>`（`Assert` の失敗）。**表示の確かめ（`#pageNo` まで）は通ってから `Assert` で落ちる**ことを、落ちた行（スタックの `afterDisplay`）で確かめる | Edit 1 回（4 ケース） |
| V-11 | **`dialogClosed: true` が実際に `#shipDialog` を読んで確かめ、`false` では確かめが外れる**（遷移の途中で満たされる形を避け、ダイアログが**開いている時点**で補助を呼ぶ。共通の補助は変えない） | `OrdTfShipScreenTests.確定_詳細から…`（`閉じる_詳細の再読み込みの…`でもよい）で、`await Expect(Loc("#shipDialog")).ToBeVisibleAsync();` の直後に、一時の行として `await ExpectLastPageReturnAsync(page, data, k, ids, check, true, ErrorRow(MsgNotFound));` を足す。2 回目は同じ位置を `dialogClosed: false` にする | (1) `true`：補助の最初の行（`#shipDialog` の `ToBeHiddenAsync`）で落ちる（ダイアログは visible のまま。`Expected: hidden／But was: visible` の形）。(2) `false`：その確かめが外れ、落ちる行が次の `#orderList` の `ToBeVisibleAsync`（詳細の画面のまま。一覧は無い）に移る（`#shipDialog` の行では落ちない）。**落ちた行を、スタックの行番号と `Expect` の対象で記録する** | Ship 2 回（(1)(2)。各 2 ケース。一時の行の組み直しを挟む） |
| V-12 | `RouteDeleteAfterFirstPostAsync` が**渡した受注 ID** を消す | Ship `確定_詳細の再読み込みの…完了の知らせも出す` の `RouteDeleteAfterFirstPostAsync(page, hook, ids[0])` を `ids[1]` にする（`ids[0]` が消えないので、詳細の再読み込みが成功して詳細に残る） | `#orderList` の `ToBeVisibleAsync` で落ちる（詳細の画面に `#orderList` は無い。`#orderId` の行には届かない。届かせるのは V-14）。`Expect` の待ち 5 秒 | Ship 1 回（2 ケース） |
| V-13 | `RouteDeleteAfterFirstPostAsync` の route の中の例外が `hook` に控えられ、`TearDown` で失敗にする | 共通の補助の `route.FetchAsync` の直後（`TestData.DeleteOrder` の前）に `throw new InvalidOperationException("v-13");` を足す | **2 つの失敗が並ぶ**：(1) 本体の失敗：受注が消えないので、共通の補助の `#orderList` の `ToBeVisibleAsync`（見えない）で落ちる。(2) `TearDown` の `Assert.Fail`：`仕掛け（確定・取消の route）の中で例外が起きた：…v-13`（共通の補助が渡された `hook` を使っていること。クラスの `hook` と別の実体を作っていないこと）。TearDown の失敗だけを見たい run は、`throw` を `DeleteOrder` の後・`FulfillAsync` の前に置く形に直す（本体が通ってから TearDown だけが失敗する） | Ship 1 回（2 ケース） |
| V-14 | **`#orderId` が 0 件であること**（一覧の `#orderId` と詳細の同名の要素の取り違え。`ToHaveCountAsync(0)` がセレクターの書き誤りで空振りして通っていないこと。上の取り違え (a)） | Ship `確定_詳細から…` の `OpenDetailFromLastPageAsync` の直後（詳細が開いて安定した状態）に、一時の行 `ExpectLastPageReturnAsync(page, data, k, ids, check, false, ErrorRow(MsgNotFound))` を足し、**この run だけ**共通の補助の `#orderList` の `ToBeVisibleAsync` の行を一時に外す。**V-12 の変更（`ids[1]`）と組み合わせる形は使わない**：確定の成功の後に画面が読み直される途中で `#orderId` が一瞬 0 件に見え、`ToHaveCountAsync(0)` がその一瞬で満たされて空振りする（A.7.5 の実測） | 詳細が残るので、`#orderId` の `ToHaveCountAsync(0)`：`expected 0／But was: 1`。**「But was: 1」で落ちる**ことを記録する（0 件のまま通るなら、セレクターの書き誤りか、一覧側の要素を読んでいる） | Ship 1 回（2 ケース） |

- **確かめの順**：一時の変更は、(1) V-1〜4・V-7〜10・V-12（呼び出し側の値の変更。1 回の組み立てで全部入れてよい。run はクラスごと）、(2) V-5・V-6（共通の補助の定数。1 つずつ変えて組み直す）、(3) V-11（呼び出し側の一時の行。`true`・`false` の 2 回、組み直す）、(4) V-13（共通の補助。組み直す）、(5) V-14（Ship `確定_詳細から…` の一時の行＋共通の補助の `#orderList` の行。組み直す）。**戻した後は、戻したファイルの更新時刻を今にして組み直し、各クラスの該当のケースが通ることを確かめる**。壊す前後で `md5` を取る。組み立ての終了コードと `BUILD OK`／エラーの数を読んでから流す。
- **これらは壊す確かめでなく、「読む先の確かめ」**（A.3 の結論のとおり増えた期待が無い）。記録は、決定のレポート用に、この文書の A.7 に段 2 で書く（値と戻した後の結果）。

## A.5 段 2 で流すクラスと、流しの分け方・長さの見積もり

**補助を使う全クラス**（`MVC_Sample.E2ETests` の E2E は 5 クラスで全部。ほかのテストのクラスは無い）：`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`。**全件に近い（この 5 クラスで E2E の全件）。全件の流しは、レビュー役の最後の 1 回だけ**。実装役が流すのは、この 5 クラスの分け（全件を一度に流さない。クラスごとに別のコマンド）。B層のテスト（`Shared\`）は流さない（B層を変えない）。

**件数**（`dotnet test --no-build --list-tests --filter "FullyQualifiedName~.<クラス>."` で数えた。2026-12-19。`verify` の `8c37e60`）：Scr 94・Report 27・Detail 52・Edit 112・Ship 89。**合計 374**（`--list-tests` の全体の 374 と一致）。

**1 件あたりの時間**：40 回目の全件（E2E 372 件＋B層 382 件）の流しがケース 1 で約 25 分 44 秒 → E2E は **1 件約 4 秒**（4.1 秒）として見積もる。**1 回 2 分ほど＝約 30 件**。

**分け方**（クラスごとに別のコマンド。テストの名前の「最初の `_` の前」で分ける。**`Name~`は部分一致なので、各回の件数を `--list-tests --filter` で数え、分けた回の合計がクラスの件数と一致することを確かめてから流す**。重なる・漏れるなら、`Name!~` で除く書き方に直す。最後の回は、ほかの回の `Name!~` の積にして漏れを防ぐ）：

| 回 | クラス | 絞り（予定。件数は段 2 で数え直す） | 件数の見込み | 長さの見込み |
| --- | --- | --- | --- | --- |
| 1 | Scr | `ページ番号_`（24）＋`初期表示_`（3）＋`一覧_`（2）＋`新規登録_`（2） | 31 | 約 2 分 |
| 2 | Scr | `並べ替え_`（20）＋`検索_`（13） | 33 | 約 2 分 15 秒 |
| 3 | Scr | 上の 2 つ以外（`送信_`10・`メッセージ_`7・`クリア_`7・`ページ切替_`6） | 30 | 約 2 分 |
| 4 | Report | 全部 | 27 | 約 1 分 50 秒 |
| 5 | Detail | `削除_`（16）＋`次の操作_`（4）＋`クリア_`（1）＋`一覧_`（7） | 28 | 約 1 分 55 秒 |
| 6 | Detail | 上以外（`詳細_`18・`詳細の編集_`6） | 24 | 約 1 分 40 秒 |
| 7 | Edit | `保存_`（34） | 34 | 約 2 分 20 秒 |
| 8 | Edit | `編集_`（19、`詳細の編集_`1 を含むかを数えて確かめる）＋`在庫超過_`（6）＋`警告_`（2） | 28 | 約 1 分 55 秒 |
| 9 | Edit | `キャンセル_`（17）＋`顧客選択_`（10）＋`登録_`（2） | 29 | 約 2 分 |
| 10 | Edit | 上以外（`商品選択_`9・`送料_`5・`明細の再計算_`4・`明細行削除_`2・`明細行追加_`1） | 21 | 約 1 分 25 秒 |
| 11 | Ship | `確定_`（32） | 32 | 約 2 分 10 秒 |
| 12 | Ship | `取消_`（14）＋`閉じる_`（18） | 32 | 約 2 分 10 秒 |
| 13 | Ship | 上以外（`表示_`16・`一覧_`4・`詳細_`3・`出荷_`2） | 25 | 約 1 分 40 秒 |

合計 13 回・約 25 分（件数の合計 374 が `--list-tests` の全体と一致）。**2 分を大きく超える回（1 件の時間が長いクラス）が出たら、その場で分け直して記録する**（件数を数え直す）。各回の前に、起動の前の確かめ（テストのプロセスの残り・外の E2E・物理メモリの空き 2 GB 以上）を**流しと別のコマンドで**行って結果を読み、各回の後に、外の E2E のプロセスの起動時刻（`CreationDate`）を流しの範囲と比べる（途中に始まっていたら、その回は無効）。テストのデータは、始めと終わりに `scripts/db-counts.ps1`（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。

**呼び替えの後の確かめ（消した写しが残っていないこと。段 2 の最初の流しの前に行い、件数を A.7 に書く）**：同名の private が残ると、`using static` より先に選ばれ、共通の補助を通らずに全部通ってしまう。5 クラスで `grep -nE "private .*\b(Range|ExpectListAsync|OpenLastPageAsync|ExpectLastPageReturnAsync|OpenDetailFromLastPageAsync|RouteDeleteAfterFirstPostAsync)\(" MVC_Sample/MVC_Sample.E2ETests/OrdTf*ScreenTests.cs` が **0 件**であること（Git Bash ではクォートしない `\` が消えてファイルが見つからないので、パスはスラッシュで書く。Grep の道具を使うなら、パスを `MVC_Sample\MVC_Sample.E2ETests`・glob を `OrdTf*ScreenTests.cs` にして同じ式を流す）。**0 件がパスの誤りで出た 0 件でないことを示すため、呼び替えの前に、同じ式で 5 クラスの件数（0 件でない。写しの定義があるので少なくとも Scr・Report に `Range`・`ExpectListAsync`、Detail・Edit・Ship に定義の件数が出る）を一度取り、A.7 に、呼び替えの後の 0 件と並べて書く。**除くのは名前を挙げたものだけ：`RangeAsc`（Detail。写しでなく、名前が違うので上の式に当たらない）・`ExpectPageAsync`（式に入っていない。Scr の `(List<int> order, int p, int pages)` は別物、Report・Detail の `(string, string)` は範囲外で残す）。`ClickFirstRowLinkAsync`（Ship）は、補助内だけの使用なら消す対象（A.2）として `grep -n "ClickFirstRowLinkAsync"` で 0 件を確かめる（ほかに使用があって残すなら、その行を A.7 に書く）。呼び出しの側も、旧形（`ExpectListAsync(ids)`・`OpenLastPageAsync(k, ids)` など `page` の無い形）が 0 件であることを `grep` で確かめる。

**A.4 の読む先の確かめの流しの分け方と長さの見積もり**（値で落ちる形だけ。**時間切れで落ちる形を避ける**：落ちるまでは 1 ケースが `Expect` の待ち 5 秒＋前の手順で約 8〜10 秒。`MessageRows` の確かめは待ちの上限が 5 秒）：

| 回 | 内容 | 落ちるケース数 | 長さの見込み |
| --- | --- | --- | --- |
| a | V-1・2・3・4・7（Detail・Edit）・10・12 の呼び出し側の変更を 1 回の組み立てで入れる。クラスごとに `--filter` の `Name~` で当該のケースだけを流す：Scr（V-1）1 件 | 1 | 約 30 秒（起動＋1 ケース） |
| b | Report（V-2）1 件 | 1 | 約 30 秒 |
| c | Detail（V-3・V-7）：1＋2 件 | 3 | 約 45 秒 |
| d | Edit（V-4・V-7・V-10）：1＋2＋4 件 | 7 | 約 1 分 15 秒 |
| e | Ship（V-7・V-8・V-9・V-12）：2＋2＋2＋2 件 | 8 | 約 1 分 30 秒 |
| f | V-5（共通の補助の `全 42 件`）：Edit 2 件・Ship 2 件（クラスごとに 1 回） | 4（2 回） | 各約 30 秒 |
| g | V-6（`2 / 3 ページ`）：同じ | 4（2 回） | 各約 30 秒 |
| h | V-11：Ship `確定_詳細から…` の一時の行（ダイアログを開いたまま補助を呼ぶ）。`true`・`false` の 2 回（組み直す） | 2＋2（各 2 ケースが落ちる） | 各約 30 秒 |
| i | V-13：Ship 2 件 | 2 | 約 30 秒 |
| j | V-14：Ship `確定_詳細から…` の一時の行（詳細を開いた直後）＋補助の `#orderList` の一時の外し（組み直す） | 2 | 約 30 秒 |

合計 約 14 回・各 2 分未満。**落ちる件数 × 約 8〜10 秒＋起動**で見積もった。時間切れ（要素が出ない・遷移しない）で落ちる壊し方は使っていない（V-12 だけ `Expect` の待ち 5 秒で落ちる形。落ちるケースは 2 件なので 2 分を超えない）。

## A.6 範囲外で見つけたもの（作らない。決定のレポートの「次の回へ引き継ぐこと」に司令役が書く）

**O-1・O-6 以外の E2E の不足は、A の比較の中で読んだ範囲では見つからなかった**（A で読んだのは補助の本体と、それを呼ぶ周りだけ。道の洗い出しは B の段 1）。

**範囲の表に無い補助の写し**（共通にしない。ケース 1 で見つけたもの）：

| 見つけたもの | どこに | 備考 |
| --- | --- | --- |
| `ExpectPageAsync(string pageInfo, string totalCount)` | Report:148・Detail:165。Edit・Ship は直書き（同じ 2 つの `Expect`） | Scr:740 の同名は**別物**（`ExpectPageAsync(List<int> order, int p, int pages)`）。共通にするなら名前の衝突に注意 |
| `ClickOrderIdAsync(int row)`／`ClickFirstRowLinkAsync()` | Report:134・Detail:151／Ship:1780。Edit は直書き（`ListCell(0, 0).Locator("a")`。2748〔補助内〕・2827・994〔`ListCell(0, 0).Locator("a").ClickAsync()`〕） | 手順は同じ（`<a>` が見えるのを待って押す）。A.2 で Ship の `ClickFirstRowLinkAsync` は、補助内だけの使用なら補助と一緒に消し、ほかに使用があれば残す |
| `ExpectDefaultListAsync()` | Report:163・Detail:188 | 同じ本体かは比べていない（引き継ぐ） |
| `OpenListAsync`・`OpenAndSearchAsync` | Report・Detail（・Scr:109 の `OpenAndSearchAsync`）／`ListSearchAsync`＝Edit・Ship | 同じ手順（`GotoAsync("/OrdTf")` → 顧客を選ぶ → 検索） |
| `SelectAsync`・`ClickAsync`・`Loc`・`Rows`/`ListRows`・`Cell`/`ListCell`・`MsgNotFound` の定数・`NumRe`（Edit・Ship） | 全クラス | A.1.5。クラスごとの基本の部品。共通のファイルに出すかは別の回 |
| 出荷の route の仕掛けの直書き | `OrdTfShipScreenTests:1534`（`RouteDeleteAfterFirstPostAsync` と同じ本体。削除する受注 ID だけ `e.O`） | 共通の補助を呼べる形。**範囲の表の補助でない（既存のケースの本体）ので触らない**。共通化した後に呼び替えるかは別の回 |
| `RowOf(int orderId)` | Edit:2336・Ship:119 | 同じ式。表に無い |
| `RangeAsc` | Detail だけ（写しではない） | 共通にするほどの写しがない |
| Detail の「最後のページを開く」の直書き（`OpenAndSearchAsync` → `#btnPageLast` → `ExpectPageAsync("3 / 3 ページ", "全 41 件")`。`ExpectListAsync` は付かない） | Detail:620・689・1262・1280・1359 | `OpenLastPageAsync` と近いが、**確かめが少ない（一覧の 1 行を確かめない）ので置き換えない**（置き換えると確かめが増える。別の回） |

**仕様の決定の候補：0 件**。

## A.7 段 2 の記録（実装役。2026-12-19。仕様 NorthwindDbSampleSpec@ea5860d。`verify` の `152221a` の上）

### A.7.1 変えたファイル

- 新規：`MVC_Sample.E2ETests\ListPageReturn.cs`（UTF-8 BOM・ファイルヘッダ・`internal static class ListPageReturn`。SDK 形式の csproj なので csproj は変えていない）。A.2 のシグネチャのとおり（`Range`・`ExpectListAsync`・`OpenLastPageAsync`・`ExpectLastPageReturnAsync`〔2 つ〕・`OpenDetailFromLastPageAsync`・`RouteDeleteAfterFirstPostAsync`）。
- 変更：`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`（`using static ListPageReturn;` を足し、写しの private を消し、呼び出しを呼び替えた。`git diff --stat`：5 ファイルで 124 行足し・378 行消し）。消した写し：Range×5・ExpectListAsync×5・OpenLastPageAsync×2・ExpectLastPageReturnAsync×3・OpenDetailFromLastPageAsync・RouteDeleteAfterFirstPostAsync・ClickFirstRowLinkAsync（Ship。補助内だけの使用だった）。残したもの：`RangeAsc`・`ExpectPageAsync`・`ClickOrderIdAsync`・`ExpectDialogClosedAsync`・Edit の `ListSearchAsync`・Ship の `routed` フィールド（1 か所の直書きが使う）。
- 既存のケースの `Expect`・`Assert`・`[Basis]`・`[Test]`・`[TestCase]` は 1 行も消していない。呼び出し行の引数が変わっただけ。Ship の見出しコメント 1 行（「補助は … の写し」）を「補助は ListPageReturn.cs」に直した。
- 呼び替えの対応：Detail の 3 呼び出し＝`(page, data, k, ids, check, false, ErrorRow(MsgNotFound))`／Edit の `notFoundRow = false`＝`rows` なし・`true`＝`ErrorRow(MsgNotFound)`、`afterDisplay` は同じラムダ（`キャンセル_登録で…` と `保存_ERR_NOTFOUND…` の 2 つ）／Ship の 9 呼び出し＝`dialogClosed: true`（位置引数 `true`）。

### A.7.2 消した写しが残っていないことの grep（A.5）

`grep -cE "private .*\b(Range|ExpectListAsync|OpenLastPageAsync|ExpectLastPageReturnAsync|OpenDetailFromLastPageAsync|RouteDeleteAfterFirstPostAsync)\(" OrdTf*ScreenTests.cs`（`MVC_Sample/MVC_Sample.E2ETests` で。パスはスラッシュ）：

| クラス | 呼び替えの前 | 呼び替えの後 |
| --- | --- | --- |
| OrdTfScreenTests | 2 | 0 |
| OrdTfReportScreenTests | 2 | 0 |
| OrdTfDetailScreenTests | 3 | 0 |
| OrdTfEditScreenTests | 4 | 0 |
| OrdTfShipScreenTests | 6 | 0 |

前の合計 17 が 0 件になった（前が 0 件でないので、式は効いている）。`grep -c "ClickFirstRowLinkAsync" OrdTfShipScreenTests.cs`：前 3 → 後 0。旧形の呼び出し（`ExpectListAsync(ids`・`OpenLastPageAsync(k`・`OpenDetailFromLastPageAsync(ids` など `page` の無い形）：0 件。

### A.7.3 組み立て

`dotnet build MVC_Sample.E2ETests.csproj`：終了コード 0・エラー 0・警告 11（`NoWaitAfter` の古い形式。既存）。組み立ては、流しの前と、一時の変更の前後のたびに、終了コードとエラーの数を読んだ（すべて 0）。

### A.7.4 既存のケースの流し（全 5 クラス・13 回。すべて合格・揺れ 0）

始めの件数（20:58）：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。起動の前の確かめ（別のコマンド）：テストのプロセス 0・外の E2E 0・物理メモリの空き 約 7.8〜8.3 GB。毎回の後に同じ確かめをして、外の E2E の起動が見つからなかったので、無効な回は無い（確かめは回の前後の 1 コマンドで、回の間に始まって終わったものは見えない）。件数は `--list-tests --filter` で数えてから流した（合計 374＝全体）。

| 回 | クラス・絞り | 件数 | 結果 | 流しの時刻（壁） | テストの所要 |
| --- | --- | --- | --- | --- | --- |
| 1 | Scr `ページ番号_`・`初期表示_`・`一覧_`・`新規登録_` | 31 | 合格 31 | 21:02:12〜21:04:03 | 1 m 35 s |
| 2 | Scr `並べ替え_`・`検索_` | 33 | 合格 33 | 21:04:14〜21:05:57 | 1 m 30 s |
| 3 | Scr 上の 6 つ以外 | 30 | 合格 30 | 21:06:05〜21:08:18 | **2 m（2 分ちょうど。壁は 2 分 13 秒）** |
| 4 | Report 全部 | 27 | 合格 27 | 21:08:28〜21:09:40 | 59 s |
| 5 | Detail `削除_`・`次の操作_`・`クリア_`・`一覧_` | 28 | 合格 28 | 21:09:48〜21:11:38 | 1 m 36 s |
| 6 | Detail 上以外 | 24 | 合格 24 | 21:11:46〜21:12:53 | 53 s |
| 7 | Edit `保存_` | 34 | 合格 34 | 21:13:01〜21:15:16 | **2 m 1 s（2 分を超えた）** |
| 8 | Edit `編集_`・`在庫超過_`・`警告_`（`保存_` を除く） | 28 | 合格 28 | 21:15:24〜21:16:44 | 1 m 7 s |
| 9 | Edit `キャンセル_`・`顧客選択_`・`登録_` | 29 | 合格 29 | 21:16:52〜21:18:24 | 1 m 19 s |
| 10 | Edit 上以外 | 21 | 合格 21 | 21:18:32〜21:19:29 | 43 s |
| 11 | Ship `確定_` | 32 | 合格 32 | 21:19:36〜21:21:27 | 1 m 37 s |
| 12 | Ship `取消_`・`閉じる_`（`確定_` を除く） | 32 | 合格 32 | 21:21:36〜21:23:21 | 1 m 31 s |
| 13 | Ship 上以外 | 25 | 合格 25 | 21:23:28〜21:24:56 | 1 m 13 s |

合計 374 件・合格 374・失敗 0（Scr 94・Report 27・Detail 52・Edit 112・Ship 89）。**全部で約 23 分。見積もり（A.5）の 1 件約 4 秒より速く（実測 約 3 秒）、2 分を超えた回は回 3（壁 2 分 13 秒）・回 7（2 分 1 秒）だけ。**分け直さなかった（超過が小さい）。後の件数（流しの終わり 21:25）：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めの値と同じ。テストのデータの残りなし）。

### A.7.5 読む先の確かめ（V-1〜V-14）の実測

一時の変更は、呼び出し側の値（V-1〜4・7〜10・12）を 1 回の組み立てで入れ、共通の補助の定数（V-5・V-6）・呼び出し側の一時の行（V-11・V-14）・共通の補助の `throw`（V-13）は 1 つずつ入れて、そのつど組み直した（終了コード 0・エラー 0 を読んでから流した）。戻した後は、壊す前の状態（A.7.4 の流しのときのファイル）のコピーから戻し、`md5sum` が 6 ファイルとも壊す前と同じなことを確かめ、更新時刻を今にして組み直した。

| # | 一時の変更 | 落ちたケース・行 | 落ち方（実測） |
| --- | --- | --- | --- |
| V-1 | Scr `検索_すべての条件の指定`：`ExpectListAsync(page, new[] { hit, hit })` | `ListPageReturn.cs:49`（呼び出し元 `OrdTfScreenTests.cs:266`） | `Locator expected to have count '2'／But was: '1'` |
| V-2 | Report `戻る_帳票から戻った詳細から一覧へ戻ると一覧状態が復元される`：ids を 1 件足す | `ListPageReturn.cs:49`（`OrdTfReportScreenTests.cs:694`） | `expected to have count '6'／But was: '5'` |
| V-3 | Detail `詳細_存在しない受注は一覧へ戻りエラーを表示する`：先頭 2 件を入れ替え | `ListPageReturn.cs:51`（`OrdTfDetailScreenTests.cs:412`） | `expected to have text '216024'／But was: '216025'`（1 列目のセルの文字を読んでいる） |
| V-4 | Edit `顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ`：`Range(ids, 5, 2)` | `ListPageReturn.cs:49`（`OrdTfEditScreenTests.cs:460`） | `expected to have count '4'／But was: '5'` |
| V-5 | 共通の補助の `全 41 件` → `全 42 件` | Edit `編集_読み込みのERR_NOTFOUND…`（前へ・復帰）・Ship `表示_一覧からERR_NOTFOUND…`（前へ・復帰）。`ListPageReturn.cs:77`（`OpenLastPageAsync`。呼び出し元 Edit:2780・Ship:1761） | `expected to have text '全 42 件'／But was: '全 41 件'`（4 ケースとも。Edit と Ship は別の run） |
| V-6 | 共通の補助の `3 / 3 ページ` → `2 / 3 ページ` | 同じ 4 ケース。`ListPageReturn.cs:76` | `expected to have text '2 / 3 ページ'／But was: '3 / 3 ページ'`（Edit・Ship は別の run） |
| V-7 | Detail `詳細_読み込みの…`：`rows` なし／Edit `顧客選択_ERR_NOTFOUND…`：`rows` なし／Ship `表示_一覧から…`：`InfoRow("x")` | Detail・Edit 各 2 ケース：`ListPageReturn.cs:113`（`ExpectNoRowsAsync`）。Ship 2 ケース：`ListPageReturn.cs:114`（`ExpectRowsAsync`） | Detail・Edit：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。Ship：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（**見込みどおり**。Error から判定する） |
| V-8 | Ship `確定_一覧から…`：`k + "x"` | `ListPageReturn.cs:115`（`#CustomerID`。前へ・復帰） | `expected to have value 'ZDHQPx'／But was: 'ZDHQP'`（復帰：`'CBNBNx'／'CBNBN'`。K は実行ごとに違う） |
| V-9 | Ship `確定_詳細から…`：`ids` を反転した別のリストで補助だけ | `ListPageReturn.cs:51`（`ExpectListAsync` ← `ExpectLastPageReturnAsync:118`） | `expected to have text '216502'／But was: '216500'`（復帰：`'216543'／'216541'`） |
| V-10 | Edit `キャンセル_登録で…`：`Is.Not.Empty`／`保存_ERR_NOTFOUND…`：`Is.EqualTo(41)` | `ListPageReturn.cs:120`（`afterDisplay` の呼び出し。`#pageNo` の確かめの後）。各 2 ケース | `Expected: not <empty>／But was: <empty>`（`変更が無いので確認は出ない`）・`Expected: 41／But was: 40`。**表示の確かめ（`#pageNo` まで）を通ってから落ちた** |
| V-11 | Ship `確定_詳細から…`：`#shipDialog` の `ToBeVisibleAsync` の直後に一時の行 `ExpectLastPageReturnAsync(…, true, ErrorRow(MsgNotFound))`（(1)）と `false`（(2)） | (1) `ListPageReturn.cs:110`（`#shipDialog` の `ToBeHiddenAsync`）。(2) `ListPageReturn.cs:111`（`#orderList` の `ToBeVisibleAsync`） | (1) `Locator expected to be hidden／unexpected value "visible"`（`Expect "ToBeHiddenAsync" Locator("#shipDialog")`）。(2) `Locator expected to be visible`（`Locator("#orderList")`。`#shipDialog` の行では落ちない＝`false` では確かめが外れる）。**見込みどおり** |
| V-12 | Ship `確定_詳細の再読み込みの…完了の知らせも出す`：route に `ids[1]` | `ListPageReturn.cs:111`（`#orderList` の `ToBeVisibleAsync`。`OrdTfShipScreenTests.cs:1899`）。前へ・復帰とも | `Locator expected to be visible`（`#orderList` が見えない。詳細の画面のまま）。**どちらか、でなく `#orderList` で落ちた**（承認済みの A.4 の直し方のとおり） |
| V-13 | 共通の補助の `route.FetchAsync` の直後に `throw new InvalidOperationException("v-13")` | Ship `確定_詳細の再読み込みの…完了の知らせも出す`（前へ・復帰） | **2 つの失敗が並んだ**：(1) 本体 `ListPageReturn.cs:111`（`#orderList` が見えない）。(2) `TearDown`（`OrdTfShipScreenTests.cs:107`）：`仕掛け（確定・取消の route）の中で例外が起きた：System.InvalidOperationException: v-13`（`ListPageReturn.cs:160`＝共通の補助の route の中。**クラスの `hook` を使っている**） |
| V-14 | **見込みと違った（下）。** 組み直した形：Ship `確定_詳細から…` の `OpenDetailFromLastPageAsync` の直後（詳細が開いて安定した状態）に一時の行 `ExpectLastPageReturnAsync(page, data, k, ids, check, false, ErrorRow(MsgNotFound))`、共通の補助の `#orderList` の行を一時にコメントにする | `ListPageReturn.cs:112`（`#orderId` の `ToHaveCountAsync(0)`）。前へ・復帰とも | `Locator expected to have count '0'／But was: '1'`（`Expect "ToHaveCountAsync" Locator("#orderId")`）。**「But was: 1」で落ちた** |

**V-14 が見込みと違った理由**（承認済みの A.4 は、V-12 の変更〔`ids[1]`〕と組み合わせる形だった）：V-12 の変更と共通の補助の `#orderList` の行のコメント化を組み合わせて流したところ、**`#orderId` の確かめでは落ちず**（`ListPageReturn.cs:114` の `#messageArea` の行で落ちた：`行の数が違う（期待 2：…／実際 1：[(text-info) 受注 ID … の出荷情報を更新しました。]）`）。確定の成功の後、ページが読み直される途中の一瞬、`#orderId` が 0 件に見え、`ToHaveCountAsync(0)` がその一瞬で満たされた（遷移の途中。V-11 の直しで指摘された「遷移の途中で満たされる形」と同じ）。`#orderId` の `ToHaveCountAsync(0)` が空振りしていないことは、**詳細が開いて安定した状態で補助を呼ぶ形**で示した（上の行）。A.4 の V-14 の行・取り違えの一覧（(a)）・確かめの順 (5)・流しの回 j は、実際に流した「詳細を開いた直後に一時の行で補助を呼ぶ」形に直した（V-12 と組み合わせる形は使わない）。**補助の `ToHaveCountAsync(0)` が遷移の途中で満たされうること自体は、今の補助（写しと同じ）の性質であり、一覧へ戻った後の確かめは、後ろの `#CustomerID`・`#pageInfo` などが一覧が出るまで待つので、誤って通ることは無い**（写しも同じ並び。確かめを変えていない）。

**戻した後**：6 ファイルの `md5sum`（Detail `7ade733d…`・Edit `51bf634b…`・Report `9905fe70…`・Scr `6a180bfd…`・Ship `7914d284…`・`ListPageReturn.cs` `58d6494c…`）が壊す前（A.7.4 の流しのとき）と一致（`diff` で `MD5-SAME`）。更新時刻を今にして組み直し（終了コード 0・エラー 0）、V で触ったケースを流し直した：Scr・Report・Detail の 5 件（合格 5・19 秒）、Edit・Ship の 17 件（合格 17・1 分 12 秒）。**全 13 回の流しは戻した後に流し直していない**（A.7.4 のときのファイルと md5 が同じで、流し直したのは触ったケースだけ。全件の流しはレビュー役の最後の 1 回）。終わりの件数（21:40）：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ）。

### A.7.6 逸脱・気付き

- **V-14 の組み方を直した**（上。A.4 を直した：「V-12 と組み合わせる」でなく「詳細を開いた直後に一時の行」）。落ちる行・値は承認済みの見込み（`#orderId` の `ToHaveCountAsync(0)` が `But was: 1`）どおり。
- **共通化で確かめが減る・増える呼び出し元は無かった**（A.3 のとおり）。申告する期待値の変更は無い。
- 外の E2E・メモリの重なりによる無効な回は無い。2 分を超えた回：回 3（Scr。壁 2 分 13 秒）・回 7（Edit `保存_`。2 分 1 秒）。
- 行末（2026-12-19 に PowerShell でバイトを数えた。`grep -c` では CR を数えられなかったため）：`ListPageReturn.cs` は全行 CRLF（LF 176・CR 176・CR の無い LF 0。`MessageRows.cs` に合わせた）。**5 つのテストのクラスは、作業ツリーでは CRLF でなく LF**（改行が LF だけ：Detail 1322 行・Ship 1926 行は CR 0。Scr 1868 行・Report 853 行・Edit 2818 行は、CR が各 1 個だけで、`using static ListPageReturn;` を足した行の直前に入っている〔足すときに CR と LF を 1 つの置換で書いた〕）。司令役の確かめ（2026-12-19 21:5x。`tr -cd '\r' | wc -c` と PowerShell のバイト数え）は私の実測と一致し、その CR 1 個はどれも `using static Microsoft.Playwright.Assertions;` の行末の CRLF の対（次のバイトが LF）だった。リポジトリは LF で保存している（`core.autocrlf=true`。5 クラスと `MessageRows.cs` の HEAD の blob は CR 0）。CRLF の対はコミットで LF に正規化されるので、保存される内容に行末の差は出ない（`git diff --ignore-cr-at-eol --stat` も 124 行足し・378 行消しで同じ）。6 ファイルとも UTF-8 BOM あり。**決定：作業ツリーの行末はそろえない（司令役の判断）。**レビュー役の「6 ファイルとも全行 CRLF」は数え方の違いで、実際とは合わなかった。`git diff --stat` の行数は変更の行だけで、コンパイルは通る。
` を使った〕）。`git diff --stat` の行数は変更の行だけで、コンパイルは通る。**5 クラスの行末を全行 CRLF にそろえるかは未判断**（指摘で「全行 CRLF」とあったのは、この数え方と合わない。リポジトリの `core.autocrlf` は true）。

---

# B. O-1：出荷ダイアログの成功の後の再検索で、保持したページが無くなっている道を足す（O-6 はケース 2 だけ。ここでは作らない）

## B.0 進め方の前提

- 作るのは、**E2E の追加だけ**（`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`）。**共通の補助 `ListPageReturn.cs` は変えない**（A の承認済み）。足すのはテストのクラスの private なメソッド 1 つ（B.5）と、テストのメソッド 3 つ（B.4。各 `[TestCase("前へ")]`・`[TestCase("復帰")]` の 2 ケース、計 6 ケース）。
- **P層・B層・SQL・`Shared\` は変えない**。段 1 で `Controllers\OrdTfController.cs`（`ShipSave`・`ShipCancel`・`ShipDone`・`Back`・`ExecuteSearch`）・`Scripts\app\ordtf-ship.js`・`Views\OrdTf\Ship.cshtml` を読み、成功・閉じるの後の一覧への戻りが `Back`（保持した一覧状態で再検索。`ExecuteSearch(model, st.PageNo)`。ページが無いときの最終ページへの寄せは B層の検索）を通ると確かめた（B.3）。**読んだだけで、この段では流していない**。したがって足したテストは**最初から通る見込み**で、段 3・4 は無い見込み。通ったケースは壊す確かめで、意図した行で落ちることを示す（B.10）。落ちたら、作りの誤りとして段 3・4 で直す（直す見込みの場所は `OrdTfController.cs` の `Back`・`ShipDone`、`ordtf-ship.js` の閉じる）。
- **テストのデータは、テストが自分で作った行だけ**を書き換える・消す：顧客 K・配送業者 S・商品 P（在庫 10）・K の受注 41 件（`NewOrdersSequence`。受注日 = 2198/01/01 + i 日）・i = 1 の受注の明細 1 行（P・数量 1）。ページを無くす仕掛けで消す受注は **K の受注 i = 2（`ids[1]`）**＝テストが作った行。**既存の受注（830 件）・商品（77 件）は書き換えない**。確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った P で行う。「復帰」で足す受注 20 件は `data.NewOrder` で作る（後片付けは `data`）。落ちても `TearDown` の `CleanUp` で消える。**始めと終わりに `scripts/db-counts.ps1`**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（足すだけ。既存のケースの `Expect`・`Assert` は 1 行も変えない・消さない）。`Expectation-Change:` は要らない。

## B.1 テストが固定する契約（既存のとおり。変えない）

- 画面の id・class は A・40 回目のとおり（一覧：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageLast`・`#btnMain1`・`#messageArea`・行の `button.btn-ship`・行の受注 ID の `<a>`。詳細：`#orderId`・`#btnBack`。出荷ダイアログ：`#shipDialog`・`#shipShippedDate`・`#shipShipVia`・`#shipMain1`〔確定〕・`#shipMain2`〔取消〕・`#btnShipClose`〔閉じる〕）。**新しい id・class・URL は足さない**。
- 完了の知らせ（情報）：確定「受注 ID nnn の出荷情報を更新しました。」・取消「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8。種類は情報＝`DEC-ORD-55`）。取消の確認「出荷を取り消し、在庫を戻します。よろしいですか？」（`EV-ORD-403` 手順 1。承認する）。
- **「ページが無くなる」の作り方**（A の `ExpectLastPageReturnAsync` と同じ盤面）：K の受注 41 件（3 ページ。1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**）。「最後のページへ」で「3 / 3 ページ」「全 41 件」・1 行 = i = 1 にして、その行（i = 1）の出荷更新を押す。

## B.2 決定記録の洗い出し（読んで確かめた ID だけ）

| ID | 内容（読んだ）| 当たるか | 使うケース・理由 |
| --- | --- | --- | --- |
| EV-ORD-108 手順 2 | ダイアログが閉じられた後、`EV-ORD-102` と同じ条件で一覧を再検索して表示を更新する（画面遷移 F-5） | 当たる | OP-1〜OP-3（一覧から開いたダイアログが閉じた後） |
| EV-ORD-402 手順 7〜9・EV-ORD-403 手順 7〜9 | コミット → 完了メッセージ（情報）→ ダイアログを閉じる → 呼び出し元（`SC-ORD-01`）を再読み込みする | 当たる | OP-1・OP-2 |
| EV-ORD-404 手順 2 | 閉じた後に呼び出し元を再読み込みする（変更がなくても） | 当たる | OP-3 |
| DEC-ORD-51 | ダイアログを閉じた後（確定・取消・閉じる・`ERR-NOTFOUND`）の再検索は、保持された一覧状態（条件・現在ページ・並べ替え）で行い、**ページが無くなっていれば最終ページ（DEC-ORD-23）** | 当たる（表示するページの根拠） | OP-1〜OP-3 |
| DEC-ORD-23 | 一覧へ戻ったとき、保持したページが無くなっていたら、取り直した総ページ数の最終ページを表示する（理由：表示と保持しているページ番号が食い違わない） | 当たる | OP-1〜OP-3 |
| DEC-ORD-06 | 移動先のページが無くなっていたら最終ページ。**保持しているページ番号も最終ページにする** | 保持の理由の参考（対象は `EV-ORD-104` の移動先）。DEC-ORD-113 の対象に挙がり理由が引いている（「2 は DEC-ORD-06 で退けた形」）ので、`[Basis]` に残す | OP-1〜OP-3 の「前へ」「復帰」 |
| DEC-ORD-55 | 完了メッセージの種類は情報 | 当たる | OP-1・OP-2 の `#messageArea` |
| DEC-ORD-111 | 出荷ダイアログの `ERR-NOTFOUND` のときの同じ決め（一覧から開いたもの・詳細から開いたもの） | **成功・閉じるの道は対象外**（`ERR-NOTFOUND` の道。40 回目の NP が確かめた）。理由の線（DEC-ORD-06・23 と同じ）の参考にする | — |
| DEC-ORD-113（NorthwindDbSampleSpec@384b3d2。決めた者：代行。依頼 113） | 一覧から開いた出荷ダイアログの確定・取消・閉じるが成功し、保持された一覧状態（DEC-ORD-51）で再検索したとき、保持しているページが無くなっていたら、**最終ページを表示し、保持しているページ番号も最終ページにする**（決定 1。理由：DEC-ORD-23 の理由が成功・閉じるにも当たり、同じダイアログの `ERR-NOTFOUND` の戻りを DEC-ORD-111 が同じに決めている） | 当たる（保持の根拠） | OP-1〜OP-3 の全部（`#pageNo`・「前へ」・「復帰」） |
| DEC-CMN-08 | 入力欄 `#pageNo` に今のページ番号を出す | 当たる | OP-1〜OP-3（`#pageNo` = 最終ページ） |
| DEC-CMN-17 | 一覧へ戻ったときの知らせを、一覧での次の操作の後に残さない | 当たる | OP-1〜OP-3（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-ORD-91・DEC-ORD-52 | 確定・取消の成功の後に、呼び出し元の再読み込みで受注が消えていたとき／ダイアログの `ERR-NOTFOUND` | **当たらない**（受注 i = 1 は消えない。消えるのは i = 2） | — |
| DEC-ORD-112 | 検証の違反と消えた受注が重なったときの先後は定めない | 当たらない（入力は有効） | — |

## B.3 道の洗い出し（確かめる／代表で済ませる／作らない）

**どの道を確かめるか（選んだ理由）**：39 回目の `DEC-ORD-106` の線（入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由〔作りのファイル:行〕を書く）で選んだ。出荷ダイアログを**一覧から開いた**後の戻りは、出口が `Back`（`OrdTfController.cs:331`。`ExecuteSearch(model, st.PageNo)` が `:362`）で共通だが、**入口は道ごとに別**（確定＝`ShipSave`→`ShipDone`〔`:571-575`〕、取消＝`ShipCancel`→`ShipDone`、閉じる＝`ordtf-ship.js:101` が `data-back-url`＝`Back` へ移る）なので、3 つとも確かめる。

| # | 道 | 入口（作り） | 戻り | 扱い |
| --- | --- | --- | --- | --- |
| 1 | 一覧から開いた確定が成功 | `ShipSave` の成功 → `ShipDone(from = "list")`：`TempData[TempInfo] = 完了の知らせ`・`{ redirect = Url.Action("Back") }`（`:573-575`）。script の `handle` が `window.location.href` で移る（`ordtf-ship.js:41`） | `Back`：保持した一覧状態で再検索（`:362`）。最終ページへ寄せる・完了の情報 1 行 | **確かめる（OP-1）** |
| 2 | 一覧から開いた取消が成功 | `ShipCancel` の成功 → `ShipDone` | 同じ | **確かめる（OP-2）**（入口が別のメソッド。確認ダイアログを承認する経路も別） |
| 3 | 一覧から開いて閉じる | script が `form` の `data-back-url`（`Ship.cshtml:47`＝`Back`）へ `window.location.href` で移る（`ordtf-ship.js:101`）。サーバは呼ばれない（DB は更新しない） | `Back`：保持した一覧状態で再検索。知らせは出ない | **確かめる（OP-3）**（入口が script の別の分岐） |
| 4 | 詳細から開いた確定・取消が成功 | `ShipDone(from = "detail")`：詳細へ戻す指示（`Url.Action("Detail", …)`。`:571-572`） | **詳細へ戻る**。一覧の再検索は無い | **作らない**：O-1 の対象は「一覧から開いたダイアログの戻りの再検索」。詳細の起点のページ喪失は、その後の詳細から一覧への戻り（`Back`。`EV-ORD-206`・`DEC-ORD-23`）で、既存の `OrdTfDetailScreenTests.一覧_詳細から戻るとページが無くなっていたら最終ページ`（`btnBack` ＝ `Back`）と、ここの OP-1〜OP-3 が通る `Back` の最終ページの寄せが同じ処理（`:362`）。詳細の起点の成功は、40 回目の NP-8・NP-9（`ERR-NOTFOUND` の道）が詳細の再読み込みの道を見ている |
| 5 | 詳細から開いて閉じる | script が `data-detail-url`（詳細）へ移る（`:101`） | 詳細へ戻る | **作らない**（理由は 4 と同じ。一覧の再検索が無い） |
| 6 | ダイアログに留まる（検証の違反・`ERR-CONFLICT`・`ERR-BIZ`） | `ShipSave`・`ShipCancel` が部分ビューを返す（`ShipSave`・`ShipCancel` の後半） | 一覧へ戻らない | **作らない**（範囲外。戻りが無い） |
| 7 | 確定が出荷済の受注の「出荷情報の更新」（未出荷でなく出荷済から） | 1 と同じ `ShipSave`→`ShipDone`（`displayedShipped` の別は B層に渡るだけ。`ShipSave` の XML コメント・DEC-ORD-60） | 1 と同じ | **代表で済ませる**（OP-1 は未出荷からの確定。戻りの処理は 1 と同じ `ShipDone`→`Back`。在庫の引き落としの有無は B層の既存のケースが確かめる） |
| 8 | `ERR-NOTFOUND`（受注 i = 1 が消えた） | `ShipNotFound` → `Back` | 40 回目の NP-1・3・5 が確かめ済み | 作らない（範囲外。既存） |

**「意図した道（成功の後の再検索）を通り、`ERR-NOTFOUND` の道に入っていない」ことの確かめ**（B.5 の仕掛けの確かめ）：(1) 消すのは i = 2（`ids[1]`）で、操作の対象 i = 1（`ids[0]`）は消さない。操作の後に `TestData.GetOrder(ids[0])` が取れる。(2) OP-1・OP-2 は、`#messageArea` が **完了の情報 1 行だけ**（`ErrorRow` が無い。行の数・種類を `MessageRows` が確かめる）で、`ERR-NOTFOUND` のエラー行が出ない。(3) DB の結果（確定：出荷日が入り・行バージョン 2・在庫 9。取消：出荷日が NULL・行バージョン 2・在庫 11）が、**操作が成功したこと**を示す。(4) 操作の前の確かめで、K の受注が 40 件になっていて、画面はまだ「3 / 3 ページ」のまま（ダイアログは再検索しない）。

## B.4 ケース（足す。`OrdTfShipScreenTests`）

**共通の準備**：`k = data.NewCustomer('K')`・`s = data.NewShipper()`・`p = data.NewProduct(mark: 'P', unitsInStock: 10)`・`ids = data.NewOrdersSequence(k, 41, Start2198)`・`data.NewDetail(ids[0], p, 10.00m, 1, 0f)`（OP-1・OP-2 だけ。OP-3 は在庫を動かさないので不要）。取消の OP-2 は `TestData.SetShippedDate(ids[0], Shipped0405)`（出荷済）。`OpenLastPageAsync(page, k, ids)` →「3 / 3 ページ」「全 41 件」・1 行 = i = 1 → `OpenRowDialogAsync(ids[0])`（ダイアログが見える）。

**ページを無くす仕掛け**：ダイアログを開いた**後**・操作を押す**前**に、`TestData.DeleteOrder(ids[1])`（K の i = 2。テストが作った受注）。その直後の確かめ（状況を作れたことの確かめ）：`Assert.That(TestData.CountOrdersOfCustomer(k), Is.EqualTo(40))`・`#pageInfo` が「3 / 3 ページ」のまま。**なぜ操作の前に消すか**：成功の操作は対象の受注を消さないので、再検索の前に総件数が 40 件（2 ページ）になっていれば、保持した 3 ページ目が無くなる。確定・取消の POST も閉じるの移動も、再検索（`Back`）の**前**に完了する（再検索は `Back` の GET で行われる）ので、前でも後（POST の後・`Back` の前）でも同じ盤面になる。後に消す仕掛け（route）は要らない（A の `RouteDeleteAfterFirstPostAsync` は使わない）。

**補助の呼び出し**：`ExpectLastPageReturnAsync(page, data, k, 並べ替えた ids, check, true, afterDisplay, rows…)`（B.5 の `ids` の並べ替えを渡す）。

| # | ケース名（`[TestCase("前へ")]`・`[TestCase("復帰")]` の各 2 ケース） | 操作（仕掛けの後） | 戻った一覧の期待（共通の補助。`dialogClosed: true`） | `afterDisplay`（戻った一覧の確かめの直後・DB） | 根拠（`[Basis]`） |
| --- | --- | --- | --- | --- | --- |
| OP-1 | `確定_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る` | `#shipDialog` を埋める（出荷日 2198-05-01・配送業者 S。送料は変えない。`FillShipAsync("2198-05-01", s, null)`）→ `#shipMain1` | `#shipDialog` が閉じる・`#orderList` が見える・`#orderId` が 0 件・**`#messageArea` = `InfoRow("受注 ID " + ids[0] + " の出荷情報を更新しました。")` の 1 行だけ**・`#CustomerID` = K・`#pageInfo` =「2 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行・`#pageNo` = `2`。**「前へ」**：「1 / 2 ページ」「全 40 件」・一覧 20 行（i = 41〜22）・`#messageArea` が空。**「復帰」**：受注 20 件を足す → 先頭行の詳細 → `#btnBack` →「2 / 3 ページ」「全 60 件」・一覧 20 行・`#pageNo` = `2`・`#messageArea` が空 | `GetOrder(ids[0])`：`ShippedDate` = 2198/05/01・`RowVersion` = 2・`GetUnitsInStock(p)` = 9・`CountOrdersOfCustomer(k)` = 40・`CountOrders(ids[1])` = 0 | `EV-ORD-108`・`EV-ORD-402`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17` |
| OP-2 | `取消_一覧からの成功の後に保持したページが無くなっていたら最終ページの一覧へ戻る` | 出荷済の i = 1。`#shipMain2` が活性なのを待つ → `#shipMain2`（確認は承認） | OP-1 と同じ。ただし `#messageArea` = `InfoRow("受注 ID " + ids[0] + " の出荷を取り消しました。")` の 1 行だけ | `GetOrder(ids[0])`：`ShippedDate` = NULL・`RowVersion` = 2・`GetUnitsInStock(p)` = 11・`CountOrdersOfCustomer(k)` = 40・`CountOrders(ids[1])` = 0・確認ダイアログ（`dialogs`）= 取消の確認の 1 件 | `EV-ORD-108`・`EV-ORD-403`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-ORD-55`・`DEC-CMN-08`・`DEC-CMN-17` |
| OP-3 | `閉じる_一覧からの閉じるの後に保持したページが無くなっていたら最終ページの一覧へ戻る` | `#btnShipClose` | OP-1 と同じ。ただし **`#messageArea` が空**（`rows` なし） | `GetOrder(ids[0])`：`ShippedDate` = NULL・`RowVersion` = 1（更新しない）・`CountOrdersOfCustomer(k)` = 40・`CountOrders(ids[1])` = 0・`dialogs` が空（確認は出ない） | `EV-ORD-108`・`EV-ORD-404`・`F-5`・`DEC-ORD-113`・`DEC-ORD-51`・`DEC-ORD-23`・`DEC-ORD-06`・`DEC-CMN-08`・`DEC-CMN-17` |

- **`ids` の並べ替え**（B.5）：補助が読む「最終ページの一覧」は i = 21〜2 の 20 行の位置を読む。消えた受注が i = 2 のとき、残る受注の古い順は「i = 1、i = 3、i = 4、…」になるので、補助に渡す ids は**先頭 2 件を入れ替えた並び**にする（補助は変えない）。
- **ケース名の根拠の列は、テストのメソッドの `[Basis]` と同じ書き方にする**（40 回目の差し戻しの指摘）。
- **根拠の手順の注記**（根拠の列の外に移した）：`EV-ORD-108` は手順 2、`EV-ORD-402` は手順 8・9、`EV-ORD-403` は手順 1・7〜9、`EV-ORD-404` は手順 1・2（前に B.4 の根拠の列に書いていた注記。B.2 の表は、決定記録との対応として 402・403 を手順 7〜9、404 を手順 2 で挙げている。403 の手順 1 は取消の確認、404 の手順 1 は DB を更新しないことに当たる）。
- 件数：足すケース 6（OP-1〜OP-3 × 2）。`OrdTfShipScreenTests` は 89 → 95 ケース、E2E の全体は 374 → 380。

## B.5 テストのクラスに足す private なメソッド（補助のファイルは変えない）

| 足すもの（`OrdTfShipScreenTests`） | 内容 |
| --- | --- |
| `SwapFirstTwo(List<int> ids)` | `ids` の先頭 2 件を入れ替えた新しい `List<int>` を返す（B.4。i = 2 の受注が消えた後の「古い順の並び」を、補助の `ExpectLastPageReturnAsync` の位置の読み方に合わせる。補助の `Range(ids, 21, 2)` が、残る受注の古い方から 2〜21 番目＝i = 3〜21 と i = 1 を読む）。**実装の決定**：補助を変えずに、呼び出し側で並べ替えて渡す |
| `OpenAndVanishAsync(string k, List<int> ids)`（名前は段 2 で決める） | `OpenLastPageAsync(page, k, ids)` → `OpenRowDialogAsync(ids[0])` → `TestData.DeleteOrder(ids[1])` → 状況の確かめ（`CountOrdersOfCustomer(k)` = 40・`#pageInfo` が「3 / 3 ページ」のまま）。3 つのテストで同じ手順なので 1 つにまとめる（入力の埋め・押す操作・期待はテストごと） |

**補助（`ListPageReturn.cs`）を変える必要は出ていない**。変える必要が出たら、変える前に申告する。

## B.6 数

- 足すケース：OP-1・OP-2・OP-3 の 3 メソッド × 2（「前へ」「復帰」）＝ 6。
- 道ごとの重複（同じ処理を通ると作りで確かめたため、代表で済ませたもの）：B.3 の 7 のみ。

## B.7 作らないケースと理由

B.3 の 4・5・6・7・8 のとおり。ほかに：
- **「確定」「取消」の `ERR-NOTFOUND`（受注 i = 1 が消えた）**：40 回目の NP-3・5。
- **ページが無くなる形のほかの作り方**（例：条件の変更で件数が減る）：O-1 の対象外（保持した条件で再検索する道は `DEC-ORD-51` のとおり。条件を変えるのは利用者の新しい検索）。

## B.8 仕様の決定の候補

**D-1（決まった：DEC-ORD-113・NorthwindDbSampleSpec@384b3d2。決めた者：代行。依頼 113。決定は 1）：出荷ダイアログの確定・取消・閉じる（成功・一覧から開いたもの）の再検索で、保持したページが無くなっていたとき、保持しているページ番号（画面の hidden・Session の一覧状態）も最終ページにするか**

- **問い**：`DEC-ORD-51` は「ページが無くなっていれば最終ページ（DEC-ORD-23）」と決め、`DEC-ORD-23` の決定の文は「取り直した総ページ数の最終ページを**表示する**」まで。保持しているページ番号を最終ページにする旨は、`DEC-ORD-06`・`96`・`104`・`106`・`111`（出荷ダイアログの `ERR-NOTFOUND`）の決定の文にあるが、**成功・閉じるの道は決定の文に無い**（`DEC-ORD-111` の問いが「`DEC-ORD-51`・23 の決定の文は『最終ページを表示する』までで…」と述べている）。
- **選択肢**：1. 保持しているページ番号も最終ページにする（`DEC-ORD-06`・23・96・104・106・111 とそろえる。「前へ」は最終ページの 1 つ前、詳細からの「復帰」は最終ページに戻る） ／ 2. 保持は元のページ番号のまま（表示だけ最終ページ。次の「前へ」で存在しないページ・「復帰」で古いページが再現） ／ 3. 定めない（表示と `#pageNo` だけを期待にし、「前へ」「復帰」を作らない）
- **決定（DEC-ORD-113）**：1。最終ページを表示し、保持しているページ番号も最終ページにする（理由は決定記録のとおり。推奨も 1 だった）。推奨の理由：`DEC-ORD-23` の理由（表示と保持しているページ番号が食い違わない。`DEC-ORD-02`・`DEC-ORD-06`）が成功・閉じるにもそのまま当たる。`DEC-ORD-111` が同じ理由で出荷ダイアログの `ERR-NOTFOUND` を 1 にしており、同じダイアログの戻りの成功・閉じるだけを違える理由が無い。2 は `DEC-ORD-06` で退けた食い違いの形。
- **影響するケース**：OP-1〜OP-3 の「前へ」「復帰」の 6 ケース（`#pageNo` の確かめと「前へ」「復帰」の分岐）。**3 を選ぶと「前へ」「復帰」の枝が要らなくなり、3 メソッドは `TestCase` 無し（3 ケース）になる**。
- 対象の仕様の本文は、`DEC-ORD-111`「保持しているページ番号も最終ページ」を O-1 の根拠に挙げている。このテスト仕様は D-1 が 1 に決まる前提で書いた。**1 に決まった（DEC-ORD-113）ので、直しは要らない**。
- **1 に決まったので（DEC-ORD-113）**、OP-1〜OP-3 の根拠の列（B.4）とコードの `[Basis]` に、`DEC-ORD-113` を書く（B.4 の根拠の列は書き換えた。コードの `[Basis]` は段 2 で書く）（コミットの後に足すと根拠の変更になり承認が要るので、段 2 の `[Basis]` の前に決めてもらう）。`DEC-ORD-06` は `[Basis]` に残す（DEC-ORD-113 の対象に挙がり、理由が「2 は DEC-ORD-06 で退けた形」と引いている。B.2）。

## B.9 申告・範囲外で見つけたもの

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **A の `ExpectLastPageReturnAsync` を変えずに使うために、`ids` の先頭 2 件を入れ替える**（B.5。補助の読み方が「消えた受注は i = 1」と決め打ちのため）。補助に「消えた受注の位置」を引数に足す案もあるが、A の承認済みの補助を変えるので、この段では採らない（足すなら、段 2 の前に申告する）。
- **範囲外で見つけたもの**（作らない。決定のレポートで司令役が判断する）：
  - **詳細から開いた確定・取消の成功の後に、詳細の「一覧へ戻る」で保持したページが無くなっている道**（B.3 の 4）：戻りは `Back`（`btnBack`）で、`OrdTfDetailScreenTests.一覧_詳細から戻るとページが無くなっていたら最終ページ` が `Back` の同じ処理を見ている。確定・取消の完了の知らせと最終ページが同時に出る形（詳細へ戻る前に一覧は再検索されない）は、成功の後の詳細の再読み込みの道（`確定_詳細から確定すると詳細が最新になる` など）が見ている。**作らない**。
  - **出荷済の受注の「出荷情報の更新」（確定）の成功**（B.3 の 7）：代表で済ませた。
  - **A.6 に挙げた補助の写し**（`ExpectPageAsync`・`ClickOrderIdAsync` など）は、今回も変えない。
  - **O-1 以外の不足は、読んだ範囲では見つからなかった**。

## B.10 段 2 の確かめ方（予定）

### B.10.1 最初から通る見込み

- **OP-1〜OP-3 の 6 ケースは、最初から通る見込み**（`OrdTfController.cs` を読んで、B.3 のとおり、成功・閉じるが `Back` を通ると確かめた。**HEAD の実装で流して確かめる。見込みで書かない**）。通らなければ、作りの誤りとして段 3・4 で直す。通ったケースは、壊す確かめで、意図した行で落ちることを示す（`TESTING.md` 4）。
- **壊す確かめを組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりを次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenLastPageAsync` は `Index`・`Search`・`Move` を通り、`Back` を通らないので前提で先に落ちない）。(2) 知らせが「次の操作で消える」ことの壊し方は、`TempData.Keep` でなく、**取り出し側が消さない別の置き場（Session の別のキー）**に置き換える（S-14）。(3) 2 回目の `Back` だけ壊す形は、**1 回目の `Back` が知らせを持つかどうか**に依らず、`Back` の呼び出し回数（Session のカウンタ）で分ける（OP-3 の 1 回目の `Back` は知らせが無いので、40 回目の「知らせが空のとき」の条件では 1 回目に当たる。S-17〜S-19）。(4) 壊し方が手前の前提で先に落ちないこと・時間切れで落ちる形を避けることは、B.10.4 に書いた。

### B.10.2 期待 → それを落とす壊し方

壊すのは `Controllers\OrdTfController.cs`（C）・`Scripts\app\ordtf-ship.js`（J）・`Views\OrdTf\Index.cshtml`（V）を一時的に、1 つ（または流すケースが重ならない 2〜3 つ）ずつ。Web を組み直して流し、戻す（戻したファイルは更新時刻を今にして組み直す。組み立ての終了コードと `BUILD OK`／エラーの数を読んでから流す。壊す前後で `md5`）。行番号は HEAD（`99ec80c`）のもの（40 回目の 11 章の行から変わっていない：これらの 3 ファイルは 40 回目以降に変更が無い）。

**40 回目と同じ壊し方を、新しい 6 ケースにも当てる**（`Back` の行は共通：S-1〜S-3・S-10〜S-16。`ExpectLastPageReturnAsync` の期待は共通のメソッドの同じ行なので、落ち方の値は 40 回目の 11 章と同じ形になる）。40 回目の S-17〜S-19 は、条件を「Session のカウンタ」に変える（S-17′〜S-19′）。

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| S-1 | C:362 の `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` を `ExecuteSearch(model, 1)` | 6 ケース全部：戻った一覧の `#pageInfo`：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| S-2 | C:363 の `SaveState(model)` の後に `model.PPageNo = st.PageNo;`（hidden だけ元のページ 3） | 「前へ」3 ケースが「前へ」の後の `#pageInfo`：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」3 ケースは通る |
| S-3 | C:363 の `SaveState` の前後で `PPageNo` を一時的に `st.PageNo` にし、Session にだけ元のページ 3 を保持する | 「復帰」3 ケースが復帰の後の `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」3 ケースは通る |
| S-10 | C:343 `model.CustomerID = st.CustomerID;` を外す | 6 ケースが `#CustomerID`：`expected value '<K>'／But was: ''` |
| S-11 | V:173 `value="@Model.PageNo"` を `value="@(Model.PageNo + 1)"` | 6 ケースが `#pageNo`：`expected '2'／But was: '3'` |
| S-12 | C:362 の次に `model.TotalCount += 1;` | 6 ケースが `#totalCount`：`expected '全 40 件'／But was: '全 41 件'` |
| S-13 | C:362 の次に `model.Rows.RemoveAt(0);` | 6 ケースが一覧の行（`ExpectListAsync`）：`expected to have count '20'／But was: '19'` |
| S-14 | C `Back`：読んだ `error`・`info` を Session の別のキー（`OrdTfStaleErr`・`OrdTfStaleInfo`）にも書き、TempData が空のときそこから補う。`Move`（`RetainPage` の後）も同じキーから足す（キーは消さない） | OP-1・OP-2 の「前へ」「復帰」4 ケースが最後の `#messageArea` の空の確かめ（`期待 0／実際 1：[(text-info) 受注 ID … ]`）。**OP-3 の 2 ケースは通る**（OP-3 は 1 回目の `Back` で読む知らせが無いので、Session に書くものが無い）。OP-3 の「最後の `#messageArea` が空」は S-14′ で落とす |
| S-14′ | C `Back`：1 回目の `Back` で、Session の別のキーに**固定の知らせ**を書いておく（`TempData` が空でも）。2 回目以降の `Back`・`Move` が、そのキーの知らせを `model.InfoMessages` に足す（`Back` の呼び出し回数は Session のカウンタ） | OP-3 の 2 ケースが最後の `#messageArea`：`期待 0／実際 1：[(text-info) …]`（「前へ」は `Move`、「復帰」は 2 回目の `Back` が出す）。OP-1・OP-2 も同じ行で落ちる（S-14 と重なる） |
| S-15 | C `Move`（`RetainPage` の後）に `if (dir == "prev") model.TotalCount += 1;` | 「前へ」3 ケースが「前へ」の後の `#totalCount`：`expected '全 40 件'／But was: '全 41 件'`。「復帰」3 ケースは通る |
| S-16 | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | 「前へ」3 ケースが「前へ」の後の一覧の行：`expected to have count '20'／But was: '19'` |
| S-17′ | C `Back`：Session のカウンタが 2 以上（2 回目以降の `Back`）のとき、`ExecuteSearch` の直後に `model.TotalCount += 1;` | 「復帰」3 ケースが復帰の後の `#totalCount`：`expected '全 60 件'／But was: '全 61 件'`。「前へ」は通る。1 回目の `Back` は通る |
| S-18′ | 同じ条件で `model.Rows.RemoveAt(0);` | 「復帰」3 ケースが復帰の後の一覧の行：`expected to have count '20'／But was: '19'` |
| S-19′ | 同じ条件で `ViewBag.StalePageNo = true;`、V:173 の value を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)` に | 「復帰」3 ケースが復帰の後の `#pageNo`：`expected '2'／But was: '3'`。1 回目の戻りの `#pageNo` は通る |
| S-20 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V（`Index.cshtml`）の **`#orderList`（:131）より前**（`#messageArea`〔:82〕の直前）に、印があるときだけ空の `<span id="orderId"></span>` を出す（40 回目の S-20 は `#pageNo`〔:173 付近〕＝`#orderList` より後ろに出したので、読み込みの途中で 0 件に見えて通りえた。ここは一覧の他の要素より前に出すので、新しい画面が出る前に 0 件で通ることが無い） | 6 ケースとも `ListPageReturn.cs:112` の `#orderId`（`ToHaveCountAsync(0)`）：`expected 0／But was: '1'`。**この 6 ケースは、ダイアログを開いたまま `window.location.href` で移る（`ordtf-ship.js:41・101`）ので、補助の最初の `#shipDialog` の `ToBeHiddenAsync` は古い画面が離れた後に満たされ、40 回目の一覧の起点〔ダイアログを開かない〕と条件が違う**。段 2 で流して、それでも通るなら、そのときの実測を添えて「落とせない」と申告する |

**成功・閉じるの入口を壊す（新しい。N 系）**：

| 壊し方 | 壊す箇所と壊し方 | 落ちるはずのケースと行（見込み） |
| --- | --- | --- |
| N-1 | C:574 の `TempData[TempInfo] = message;` を外す（`ShipDone` の一覧の起点。完了の情報を一覧へ運ばない） | OP-1・OP-2 の 4 ケースが `#messageArea`：`行の数が違う（期待 1：Info:受注 ID … ／実際 0：[]）`。OP-3 は通る |
| N-4a | J:101 の `window.location.href = …` を `return;` に（閉じるがダイアログを残して何もしない） | OP-3 の 2 ケースが最初の `#shipDialog` の `ToBeHiddenAsync`：`unexpected value "visible"`。OP-1・OP-2 は通る |
| N-4b | J:101 の `window.location.href = …` を、`#shipHost` を空にする処理に（ダイアログは消すが、一覧を再読み込みしない） | OP-3 の 2 ケースが `#pageInfo`：`expected '2 / 2 ページ'／But was: '3 / 3 ページ'`（`#shipDialog` は消えて通る。再読み込みしないので、一覧は 3 ページ目のまま） |
| N-5 | C `ShipSave`：B層の呼び出しを外し、空の戻り値（`ErrorFlag = false`）で `ShipDone` へ（確定が DB を更新しないのに成功の知らせと戻りを出す） | OP-1 の 2 ケースが `afterDisplay` の DB の確かめ（`ShippedDate` が入っていない：`Expected: not null／But was: null`）。表示の確かめ（`#pageNo` まで）は通ってから落ちる（落ちた行が `ListPageReturn.cs` の `afterDisplay` の行） |
| N-6 | C `ShipCancel`：同じ（B層の呼び出しを外す） | OP-2 の 2 ケースが `afterDisplay`（出荷日が NULL でない／在庫が 10 のまま） |
| N-7 | C:574 の `TempData[TempInfo] = message;` を `TempData[TempError] = message;`（成功の知らせをエラーとして運ぶ。「`ERR-NOTFOUND` の道に入っていない」確かめの種類の確認） | OP-1・OP-2 の 4 ケースが `#messageArea`：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 受注 ID … ]` |
| N-8 | C `Back`：`error`・`info` がどちらも空のとき `model.ErrorMessages.Add(MsgNotFound)`（閉じるの戻りにエラー行が出る） | OP-3 の 2 ケースが `#messageArea`：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。OP-1・OP-2 は通る（TempData に info がある） |
| N-9 | C:575 の `Url.Action("Back")`（`ShipDone` の一覧の起点）を `Url.Action("Detail", new { id })` に。J:101 の `data-back-url` を `data-detail-url` に（戻り先が詳細） | OP-1・OP-2・OP-3 の 6 ケースが `#orderList` の `ToBeVisibleAsync`（詳細の画面に一覧は無い）。OP-1〜OP-3 とも `#shipDialog` の確かめは通る（画面を離れる） |
| N-3 | J:101 の `data-back-url` を `'/OrdTf'`（`Index`。保持した一覧状態を使わない戻り）に（閉じるの一覧の起点だけ） | OP-3 の 2 ケースが `#CustomerID`：`expected value '<K>'／But was: ''` |
| S-9 | J:41 `handle` の `if (j && j.redirect) { window.location.href = j.redirect; return true; }` を `if (j && j.redirect) { return false; }` | OP-1・OP-2 の 4 ケースが最初の `#shipDialog` の `ToBeHiddenAsync`（ダイアログが閉じない）。OP-3 の 2 ケースは通る（閉じるは `handle` を通らない） |

**組み立ての分け方（壊し方が影響するケースが重ならないものを同じ組み立てにする）**：S 系（S-1・2・3・10〜16・14′・17′〜19′・20）は 1 つずつ別の組み立て。N 系は 5 つの組み立て：G1＝N-5＋N-6＋N-4a（確定・取消・閉じるにそれぞれ別の壊し方）／G2＝N-1＋N-4b／G3＝N-7＋N-8／G4＝N-9／G5＝S-9＋N-3。

**足した期待のどれもが、いずれかの壊し方で落ちる**（対応）：

| 足した期待（共通のメソッド・各ケース） | それを落とす壊し方 |
| --- | --- |
| `#shipDialog` が閉じる（OP-1・OP-2／OP-3） | S-9／N-4a |
| `#orderList` が見える | N-9 |
| `#orderId` が 0 件 | S-20（`#orderList` より前に印を出す形。段 2 で実測し、通るなら「落とせない」と申告する） |
| `#messageArea` = 完了の情報 1 行（OP-1・OP-2）／空（OP-3）・エラー行が無い | N-1・N-7／N-8 |
| `#CustomerID` = K | S-10（OP-3 の閉じるの入口は N-3） |
| `#pageInfo` =「2 / 2 ページ」 | S-1（OP-3 の再読み込みは N-4b） |
| `#totalCount` =「全 40 件」 | S-12 |
| 一覧 20 行（i = 21〜3・1） | S-13 |
| `#pageNo` = `2` | S-11 |
| 「前へ」：`#pageInfo` =「1 / 2 ページ」 | S-2 |
| 「前へ」：`#totalCount` =「全 40 件」 | S-15 |
| 「前へ」：一覧 20 行（i = 41〜22） | S-16 |
| 「前へ」：`#messageArea` が空 | S-14（OP-1・OP-2）・S-14′（OP-3） |
| 「復帰」：`#pageInfo` =「2 / 3 ページ」 | S-3 |
| 「復帰」：`#totalCount` =「全 60 件」 | S-17′ |
| 「復帰」：一覧 20 行 | S-18′ |
| 「復帰」：`#pageNo` = `2` | S-19′ |
| 「復帰」：`#messageArea` が空 | S-14・S-14′ |
| `afterDisplay`：確定が DB を更新した（出荷日・行バージョン・在庫） | N-5 |
| `afterDisplay`：取消が DB を更新した（出荷日 NULL・行バージョン・在庫） | N-6 |
| `afterDisplay`：閉じるが DB を更新していない（行バージョン 1・出荷日 NULL） | （壊し方は作らない：壊すと、閉じるが DB を更新する作りが要る。閉じるは script だけでサーバを呼ばず、DB を更新する分岐が無い。この確かめは、期待が実装の固定でなく、**仕様の値**〔`EV-ORD-404` 手順 1〕を見るもの。落とす壊し方が無いことを、段 2 の報告に書く） |
| `afterDisplay`：K の受注が 40 件・`ids[1]` が無い（意図した盤面） | 「操作の前の状況の確かめ」と同じ値。読む先の確かめの V-B2 で落とす |

### B.10.3 読む先・仕掛けの確かめ（テストの側の一時の変更。Web は組み直さない）

Red の段で、足した補助・仕掛けが意図した先を読み、意図した道を通っていることを確かめる。**1 回の組み立て・1 回の流し（6 ケース）にまとめる**：

| # | 一時の変更 | 落ちるはずの行・値 |
| --- | --- | --- |
| V-B1 | OP-3：補助に渡す `ids` を並べ替えずに渡す（`ids` のまま） | 一覧の最後の行（`Range(ids, 21, 2)` が i = 2 の受注を期待）：`expected to have text '<ids[1]>'／But was: '<ids[0]>'`（`ListPageReturn.cs:51`）。**仕掛けの並べ替えが要ること**を示す |
| V-B2 | OP-2：`afterDisplay` の `CountOrdersOfCustomer(k)` の期待を 40 → 41 に | `Expected: 41／But was: 40`（`afterDisplay` の `Assert`。表示の確かめを通ってから落ちる） |
| V-B3 | OP-1 の**テストの本体だけ**：共有の `OpenAndVanishAsync` の後に、一時の行 `TestData.DeleteOrder(ids[0]);` を足す（K は 39 件・確定は `ERR-NOTFOUND` の道に入る）。**共有のメソッドは変えない**（OP-2・OP-3 に影響させず、V-B1・V-B2 が意図した行まで届くようにして、V-B1〜V-B3 を 1 回の流しにまとめたままにする） | `#messageArea`：`種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（期待は完了の情報 1 行）。**意図した道が `ERR-NOTFOUND` でないことを、`#messageArea` が見分ける**ことを示す |

### B.10.4 流し方（段 2 の実装役）

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは、足した・変えたテストのクラス（`OrdTfShipScreenTests`）だけ。B層のテストは流さない（B層・SQL・`Shared\` を変えない）。決まり（流しをつながない・起動の前の確かめを別のコマンドで・外の E2E が動いていたら起動しない・メモリ 2 GB・一時の変更の後と戻した後は組み直す・組み立ての終了コードと `BUILD OK`／エラーの数・各回の後に外の E2E の `CreationDate`・一時ファイルを作らない・テストのデータの件数）は A.5 と同じ。
- **足した 6 ケースの最初の流し**：`FullyQualifiedName~.OrdTfShipScreenTests.&Name~の後に保持したページが無くなっていたら`（件数は `--list-tests --filter` で数える。6 の見込み）。1 回（約 1 分）。
- **既存のケースが通ること**（`OrdTfShipScreenTests` の 89 ケース＋足した 6 ＝ 95）：`--filter` で 1 回 2 分ほどに分ける。分け方（件数は `--list-tests --filter` で数え、合計が 95 と一致することを確かめる）：1＝`確定_`（32＋2＝34）／2＝`取消_`（14＋2＝16）・`一覧_`・`詳細_`・`出荷_`（4＋3＋2）＝25（**`Name!~確定_` を足す**：`確定_取消_再読み込みの前に受注が消されても…` の 2 件が `取消_` にも当たり、1 回目と重なるため）／3＝`閉じる_`（18＋2＝20。同じく `Name!~確定_` を足す）／4＝`表示_`（16）。各回の件数が 34・25・20・16（計 95）になることを `--list-tests --filter` で数えて確かめてから流す。4 回の合計 34＋25＋20＋16＝95。`確定_` は 2 分を少し超える見込み（A の回 7 の `保存_` と同じ 34 件で 2 分 1 秒）。
- **壊す確かめの流しの分け方と長さの見積もり**：1 回の流しは**足した 6 ケース**（`Name~の後に保持したページが無くなっていたら`）。**落ちるケースの数 × 1 ケースの時間**：値が違って落ちる形は 1 ケース約 8〜10 秒（`Expect` の待ち 5 秒＋前の手順。A の V 系・40 回目の実測）。6 ケース全部が落ちる壊し方で約 60 秒＋起動の約 15 秒＝約 75 秒、一部が落ちる壊し方（S-2・S-3・S-14・S-15〜S-19′・G1〜G5 の一部）はそれより短い。**どれも 1 回 2 分未満**。
  - 組み立て（Web）：S 系 14 回（S-1・2・3・10・11・12・13・14・14′・15・16・17′・18′・19′）＋S-20 1 回＋N 系 5 回（G1〜G5）＋テスト側の一時の変更 1 回（B.10.3）＝ **21 回の組み立て・21 回の流し**。壊す確かめ全体で約 45 分（組み立て約 1 分＋流し約 1〜1.5 分 × 21）の見込み（40 回目の壊す確かめ 20 件分より短い。流す件数が少ない）。
  - **時間切れで落ちる壊し方（要素が出ない・遷移しない）**：S-9（ダイアログが閉じない。`ToBeHiddenAsync` が 5 秒の待ちで落ちる。4 ケース）・N-4a（同じ。2 ケース）・N-9（`#orderList` が見えない。6 ケース）。これらも落ちる形は 1 ケースが `Expect` の待ち 5 秒の約 8〜10 秒で、Web Forms のような約 65 秒の形ではない（MVC_Sample の 40 回目の S-9 の実測：16 ケースで約 2.7 分）。**6 ケース以内なので 1 分強で収まる**。N-9 は 6 ケース全部が時間切れ（約 6 × 9 秒＋起動）で、約 70 秒の見込み。
  - 戻した後：壊した 3 ファイル（C・J・V）の `md5` が壊す前と同じこと、更新時刻を今にして組み直し（終了コード 0・エラー 0）、足した 6 ケース＋触った既存のケース（`確定_一覧状態を保って一覧へ戻る`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする` など。壊し方が通る既存のケース）を流し直す。

## B.11 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。
- **最初から通る見込み**の期待に、B.10.2 の「期待 → 壊し方」の対応を書いた。**落とす壊し方が作れない期待が 1 つ**ある（B.10.2 の表）：閉じるが DB を更新していないこと（`afterDisplay`。壊す作りが無い）。申告する。さらに、`afterDisplay` の付随の確かめ（行バージョン・在庫・`CountOrdersOfCustomer`・`CountOrders(ids[1])`・`dialogs`）の一部は、その行自身では落とさない（B.12.3 の「例外は 2 つ」の (2)。B層の SQL を壊す必要があり、範囲外）。`#orderId` が 0 件は S-20（`#orderList` より前に印を出す形）で落とす計画で、段 2 で通ってしまった場合だけ、実測を添えて申告する。
- 仕様の決定の候補は 1 件（B.8 の D-1。1 に決まった：DEC-ORD-113）。
- 補助（`ListPageReturn.cs`）を変える必要は出ていない（B.5）。

## B.12 段 2 の記録（実装役。2026-12-19。仕様 NorthwindDbSampleSpec@384b3d2。`verify` の `e74eaf7` の上）

### B.12.1 変えたファイル

- `MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`：B.4 の OP-1〜OP-3（各 `[TestCase("前へ")]`・`[TestCase("復帰")]`。計 6 ケース）と、private な補助 2 つ（`SwapFirstTwo`・`OpenAndVanishAsync`）を、ファイルの末尾に足した。`[Basis]` は B.4 の根拠の列のとおり（OP-1：EV-ORD-108・EV-ORD-402・F-5・DEC-ORD-113・DEC-ORD-51・DEC-ORD-23・DEC-ORD-06・DEC-ORD-55・DEC-CMN-08・DEC-CMN-17。OP-2 は EV-ORD-403、OP-3 は EV-ORD-404 で DEC-ORD-55 無し）。既存のケースの `Expect`・`Assert`・`[Basis]` は変えていない。
- **共通の補助 `ListPageReturn.cs` は変えていない**（`SwapFirstTwo` で `ids` を並べ替えて渡した。B.5）。P層（`OrdTfController.cs`・`ordtf-ship.js`・`Index.cshtml`）は壊す確かめで一時に変えたが、戻した（B.12.4）。
- この文書：B.12 を足し、426 行の「推奨の理由：理由：」を「推奨の理由：」にした（文の中身は変えていない）。

### B.12.2 最初の流し（足した 6 ケース）

組み立て：`dotnet build MVC_Sample.E2ETests.csproj`（終了コード 0・エラー 0）。起動の前の確かめ（22:10）：テストのプロセス 0・外の E2E 0・物理メモリの空き 約 7.9 GB・件数は始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。`--list-tests --filter` で数えて 6 件。
**22:10:27〜22:11:11、6 件すべて合格（30 秒）**。**足した 6 ケースは最初から通った**（作りは合っている。段 3・4 は無い）。

### B.12.3 壊す確かめの結果

壊したのは `Controllers\OrdTfController.cs`（C）・`Scripts\app\ordtf-ship.js`（J）・`Views\OrdTf\Index.cshtml`（V）。行番号は壊す前のもの。**流したのは、足した 6 ケース（`Name~の後に保持したページが無くなっていたら`）**。組み立ては `MSBuild MVC_Sample.csproj`（終了コード 0・エラー 0 を読んでから流した。J・V は組み立てを待たずに効く）。落ちた行は `ListPageReturn.cs` の行（共通の補助。110＝`#shipDialog` が閉じる／111＝`#orderList` が見える／112＝`#orderId` が 0 件／113・114＝`#messageArea`／115＝`#CustomerID`／116＝`#pageInfo`／117＝`#totalCount`／118・49＝一覧の行／119＝`#pageNo`／120＝`afterDisplay`／「前へ」125〜128／「復帰」137〜141）か、`OrdTfShipScreenTests.cs` の行（`afterDisplay` の中）。

| 壊し方 | 壊した箇所と壊し方 | 失敗数 | 落ちた行と期待 | 落ち方（実際の値） | 流した時刻（壁。テストの所要） |
| --- | --- | --- | --- | --- | --- |
| S-1 | C:362 の `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` → `ExecuteSearch(model, 1)` | 6/6 | 116 `#pageInfo` =「2 / 2 ページ」 | `expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'` | 22:11:53〜22:13:13（55 秒） |
| S-2 | C:363 の `SaveState` の後に `model.PPageNo = st.PageNo;` | 3/6（「前へ」3） | 125 「前へ」の後の `#pageInfo` =「1 / 2 ページ」。「復帰」3 は合格 | `expected '1 / 2 ページ'／But was: '2 / 2 ページ'` | 22:14:59〜22:15:55（41 秒）。**最初の 22:13:47〜22:14:53 は、結果の整形スクリプトの誤りで読めず、無効として流し直した** |
| S-3 | C:363 の前後で `PPageNo` を一時的に `st.PageNo`（Session にだけ元のページ 3） | 3/6（「復帰」3） | 137 「復帰」の後の `#pageInfo` =「2 / 3 ページ」。「前へ」3 は合格 | `expected '2 / 3 ページ'／But was: '3 / 3 ページ'` | 22:16:10〜22:17:16（43 秒） |
| S-10 | C:343 `model.CustomerID = st.CustomerID;` をコメントに | 6/6 | 115 `#CustomerID` = K | `expected to have value '<K>'／But was: ''`（K は実行ごとに違う） | 22:17:33〜22:18:51（55 秒） |
| S-11 | V:173 `value="@Model.PageNo"` → `value="@(Model.PageNo + 1)"` | 6/6 | 119 `#pageNo` = 2 | `expected to have value '2'／But was: '3'` | 22:19:05〜22:20:22（55 秒） |
| S-12 | C:362 の次に `model.TotalCount += 1;` | 6/6 | 117 `#totalCount` =「全 40 件」 | `expected '全 40 件'／But was: '全 41 件'` | 22:20:37〜22:21:54（55 秒） |
| S-13 | C:362 の次に `model.Rows.RemoveAt(0);` | 6/6 | 一覧の行（`ExpectListAsync`:49。118 から） | `expected to have count '20'／But was: '19'` | 22:22:08〜22:23:25（54 秒） |
| S-14 | C `Back`：読んだ `error`・`info` を Session の別のキー（`OrdTfStaleErr`・`OrdTfStaleInfo`）にも書き、TempData が空のときそこから補う。`Move`（`ShowList` の後）も同じキーから足す | 4/6（OP-1・OP-2 の 4）。**OP-3 の 2 は合格**（見込みどおり） | 128（「前へ」の最後の `#messageArea` が空）・141（「復帰」の最後の `#messageArea` が空） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID <id> の出荷情報を更新しました。]）`（取消は「の出荷を取り消しました。」） | 22:23:49〜22:25:02（49 秒） |
| S-14′ | C `Back`：1 回目に Session のキーへ固定の知らせを書き、2 回目以降の `Back` と `Move` がそれを `InfoMessages` に足す（`Back` の回数は Session のカウンタ） | 6/6 | 128（「前へ」）・141（「復帰」）の `#messageArea` が空。OP-3 も落ちた | `行の数が違う（期待 0：／実際 1：[(text-info) 固定の知らせ]）領域の文字：固定の知らせ` | 22:25:22〜22:26:43（59 秒） |
| S-15 | C `Move`（`RetainPage` の後）に `if (dir == "prev") model.TotalCount += 1;` | 3/6（「前へ」3） | 126 「前へ」の後の `#totalCount` | `expected '全 40 件'／But was: '全 41 件'` | 22:26:59〜22:28:06（43 秒） |
| S-16 | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | 3/6（「前へ」3） | 「前へ」の後の一覧の行（49。127） | `expected count '20'／But was: '19'` | 22:28:21〜22:29:28（44 秒） |
| S-17′ | C `Back`：Session のカウンタが 2 以上のとき `model.TotalCount += 1;` | 3/6（「復帰」3） | 138 「復帰」の後の `#totalCount` | `expected '全 60 件'／But was: '全 61 件'` | 22:29:46〜22:30:53（43 秒） |
| S-18′ | 同じ条件で `model.Rows.RemoveAt(0);` | 3/6（「復帰」3） | 「復帰」の後の一覧の行（49。139） | `expected count '20'／But was: '19'` | 22:31:08〜22:32:13（44 秒） |
| S-19′ | 同じ条件で `ViewBag.StalePageNo = true;`、V:173 の value を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)` | 3/6（「復帰」3） | 140 「復帰」の後の `#pageNo` | `expected value '2'／But was: '3'` | 22:32:29〜22:33:35（44 秒） |
| S-20 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`。V：`#messageArea`（:82）の直前（`#orderList` より前）に、印があるときだけ `<span id="orderId"></span>`（コードのブロックの中なので `@` を付けない） | **6/6** | **112 `#orderId` が 0 件。落ちた**（見込みどおり。「落とせない」は不要） | `Locator expected to have count '0'／But was: '1'`（6 ケースとも） | 22:37:26〜22:38:37（56 秒）。**最初の 22:33:52〜22:35:03 は無効**：V に `@if` と書いたため、ビューがコンパイルできず（`"@" 文字の後に予期しない "if" キーワード`）、`/OrdTf` が開かず前提の `#CustomerID` で落ちた（落ちた行 72＝`OpenLastPageAsync`）。`@` を外して組み直し、流し直した |
| N-1 | C:574 の `TempData[TempInfo] = message;` をコメントに | 4/6（OP-1・OP-2。OP-3 は N-4b と同じ組み立てで別の行） | 114 `#messageArea` = 完了の情報 1 行 | `行の数が違う（期待 1：Info:受注 ID <id> の出荷情報を更新しました。／実際 0：[]）`（取消は「を取り消しました。」） | 22:40:16〜22:41:33（54 秒）。N-4b と同じ組み立て（G2） |
| N-4b | J:101 の `window.location.href = …` → `#shipHost` を空にして `return`（ダイアログは消すが、一覧を再読み込みしない） | 2/6（OP-3） | 116 `#pageInfo` =「2 / 2 ページ」（`#shipDialog` は消えて通る） | `expected '2 / 2 ページ'／But was: '3 / 3 ページ'` | G2 の同じ流し |
| N-5 | C:454（`ShipSave` の B層の呼び出し）→ `new OrdTfReturnValue()`（DB を更新せず成功を返す） | 2/6（OP-1） | `afterDisplay` の DB の確かめ（`OrdTfShipScreenTests.cs:1973`。出荷日）。表示の確かめは通ってから落ちた | `Expected: 2198-05-01 00:00:00／But was: null` | 22:39:01〜22:39:59（35 秒）。N-6・N-4a と同じ組み立て（G1） |
| N-6 | C:515（`ShipCancel` の B層の呼び出し）→ `new OrdTfReturnValue()` | 2/6（OP-2） | `afterDisplay`（`OrdTfShipScreenTests.cs:2001`。出荷日が NULL） | `Expected: null／But was: 2198-04-05 00:00:00` | G1 の同じ流し |
| N-4a | J:101 の `window.location.href = …` → `return;`（閉じるが何もしない） | 2/6（OP-3） | 110 `#shipDialog` が閉じる | `Locator expected to be hidden／unexpected value "visible"`（`Expect "ToBeHiddenAsync" Locator("#shipDialog")`） | G1 の同じ流し |
| N-7 | C:574 の `TempData[TempInfo]` → `TempData[TempError]`（成功の知らせをエラーで運ぶ） | 4/6（OP-1・OP-2） | 114 `#messageArea`（種類） | `種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 受注 ID <id> の出荷情報を更新しました。]` | 22:41:49〜22:43:07（54 秒）。N-8 と同じ組み立て（G3） |
| N-8 | C `Back`：`error`・`info` がどちらも空のとき `model.ErrorMessages.Add(OrdTfBusiness.MsgNotFound)`（閉じるの戻りにエラー行） | 2/6（OP-3） | 113 `#messageArea` が空 | `行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）` | G3 の同じ流し |
| N-9 | C:575 の `Url.Action("Back")`（`ShipDone` の一覧の起点）→ `Url.Action("Detail", new { id })`。J:101 の `data-back-url` → `data-detail-url` | 6/6 | 111 `#orderList` が見える（詳細に一覧は無い） | `Locator expected to be visible`（6 ケースとも） | 22:43:22〜22:44:38（54 秒）（G4） |
| S-9 | J:41 `handle` の `{ window.location.href = j.redirect; return true; }` → `{ return false; }` | 4/6（OP-1・OP-2） | 110 `#shipDialog` が閉じる（ダイアログが閉じない）。OP-3 は S-9 の影響を受けない | `Locator expected to be hidden`（`unexpected value "visible"`） | 22:44:55〜22:46:10（53 秒）。N-3 と同じ組み立て（G5） |
| N-3 | J:101 の `data-back-url` → `'/OrdTf'`（保持した一覧状態を使わない戻り。閉じるだけ） | 2/6（OP-3） | 115 `#CustomerID` = K | `expected to have value '<K>'／But was: ''` | G5 の同じ流し |
| V-B1 | OP-3：補助に渡す `ids` を並べ替えず（`ids`）渡す | 2/6（OP-3） | `ListPageReturn.cs:51`（一覧の行の 1 列目の文字） | `expected text '226889'／But was: '226888'`（復帰：`'226930'／'226929'`）。**並べ替え（`SwapFirstTwo`）が要ること**を示した | 22:46:42〜22:47:50（45 秒）。V-B2・V-B3 と同じ組み立て・同じ流し |
| V-B2 | OP-2：`afterDisplay` の `CountOrdersOfCustomer(k)` の期待を 40 → 41 | 2/6（OP-2） | `OrdTfShipScreenTests.cs:2005`（`afterDisplay`。表示の確かめを通ってから） | `Expected: 41／But was: 40` | 同じ流し |
| V-B3 | OP-1 の本体：`OpenAndVanishAsync` の後に一時の行 `TestData.DeleteOrder(ids[0]);`（共有のメソッドは変えない。確定が `ERR-NOTFOUND` の道へ） | 2/6（OP-1） | 114 `#messageArea`（期待は完了の情報 1 行） | `種類 Error の行の数が違う（期待 0／実際 1）：[(text-danger) 対象のデータは存在しません。]`（**意図した道が `ERR-NOTFOUND` でないことを `#messageArea` が見分ける**） | 同じ流し |

- **足した期待のどれもが、いずれかの壊し方で落ちた**（B.10.2 の「期待 → 壊し方」の対応のとおり）。**例外は 2 つ**：(1) `afterDisplay`「閉じるが DB を更新していない」（行バージョン 1・出荷日 NULL）は、落とす壊し方が作れない（閉じるは script だけでサーバを呼ばず、DB を更新する分岐が無い。B.10.2 の見込みどおり）。(2) `afterDisplay` の付随の確かめのうち、その行自身では落としていないもの：行バージョン（OP-1〜OP-3）・在庫の 9・11（OP-1・OP-2）・`CountOrdersOfCustomer(k)` = 40（OP-1・OP-3。OP-2 は V-B2 で落ちた）・`CountOrders(ids[1])` = 0（OP-1〜OP-3）・`dialogs`（OP-2 の確認 1 件・OP-3 の空）。理由：成功したことは N-5・N-6（出荷日）で示した。在庫・行バージョンの決まりは B層の既存のテスト（`OrdTfShipSave_*`・`OrdTfShipCancel_*`）が受け持つ。落とすには B層の SQL を壊す必要があり、この回の範囲（B層は変えない）の外。**S-20（`#orderId` が 0 件）は、`#orderList` より前に印を出す形で、6 ケースとも落ちた**（40 回目の S-20 が一覧の起点で通ったのと、印の位置の違い。B.10.2 のとおり）。
- 壊し方が手前の前提（開く画面・件数・知らせ）で先に落ちたものは無い（S-20 の最初の流しだけ、ビューの誤りで前提の `#CustomerID` で落ちた。無効として流し直した）。時間切れの形（S-9・N-4a・N-9）も 1 ケース約 8 秒で、6 ケースとも 1 分以内に収まった。

### B.12.4 戻した後

- 壊した 3 ファイル（C・J・V）の `md5` が壊す前と一致（`7ca024172f07f4ea5df9097fa23d448d`・`03f71758aff65e00cb21f98272557255`・`ed8a42cc5a9a7680dc90bcf74ca1df43`）。更新時刻を今にして組み直した（22:46:17。`BUILD_EXIT=0`・エラー 0）。テストのファイル（V-B の一時の変更）は、壊す前の `OrdTfShipScreenTests.cs` と `md5` が同じことを確かめ、組み直した（終了コード 0・エラー 0）。
- `OrdTfShipScreenTests` を B.10.4 の 4 回に分けて流した（`--list-tests --filter` で数えて 34＋25＋20＋16＝95＝クラスの全体）。**すべて合格**：

| 回 | 絞り | 件数 | 結果 | 時刻（壁。テストの所要） |
| --- | --- | --- | --- | --- |
| 1 | `確定_`（足した 2 ケースを含む） | 34 | 合格 34 | 22:48:35〜22:50:37（**1 分 48 秒**） |
| 2 | `Name!~確定_` かつ `取消_`・`一覧_`・`詳細_`・`出荷_` | 25 | 合格 25 | 22:50:45〜22:52:18（1 分 20 秒） |
| 3 | `Name!~確定_` かつ `閉じる_` | 20 | 合格 20 | 22:52:27〜22:53:46（1 分 4 秒） |
| 4 | `表示_`（`確定_`・`取消_`・`閉じる_` を除く） | 16 | 合格 16 | 22:54:10〜22:55:14（49 秒） |

- 起動の前の確かめ（各回の前後。テストのプロセス 0・外の E2E 0・物理メモリの空き 約 7.4〜8.0 GB）で、途中に始まった外のプロセスは無かった（残っていたのは、組み立てで使った自分の `MSBuild.exe` の待機のプロセスだけ）。2 分を超えた回は無い。
- 件数（`scripts/db-counts.ps1`）：始め（22:10）・終わり（22:55）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（始めと同じ。テストのデータの残りなし）。

### B.12.5 逸脱・気付き

1. **S-2 の最初の流しが無効**（結果の整形スクリプトの正規表現の誤りで、結果が読めなかった）。流し直した（B.12.3）。
2. **S-20 の最初の流しが無効**（V の Razor の書き方の誤り。コードのブロックの中なので `@` を付けない）。MSBuild はビューをコンパイルしない（`AGENTS.md` の既知の罠）ので、組み立ては通った。直して流し直した。
3. **S-14 の `Move` の足し場所**：B.10.2 は「`RetainPage` の後」だが、実際は `ShowList` の後・`RetainPage` の前に足した（結果は同じ）。S-15・S-16 は `RetainPage` の後。
4. **N-1 と N-4b、N-5・N-6・N-4a、N-7・N-8、S-9・N-3 を同じ組み立て・同じ流しにした**（B.10.2 の G1〜G5）。それぞれ別のケースが別の行で落ちた。
5. 最初の 4 回（既存のケースの流し）の前に、起動の前の確かめと流しを 1 つのメッセージで出したのは、回 1 の後の確かめ（回 2 の起動の前の確かめを兼ねた）だけ。確かめの値（0 件・メモリ）は流しに影響しなかった。
