# テスト仕様：一覧のページの戻りの補助を共通にし、出荷の成功の後のページの戻りの E2E を足す・ケース 1 OrdTfPageReturn（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@ea5860d（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`・`HLD/Common.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読む（食い違うときは決定記録が正）。**A の章は期待を足さない・変えないので、仕様の ID は既存のケースの `[Basis]` のまま**。B の章（O-1・O-6）の期待は、B の段 1 で仕様から起こす。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md`、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfPageReturn.md`。
参考（形だけ。**写すときはこのケースのコードと 1 件ずつ突き合わせた**）：39 回目 [OrdTfEditCatchup のケース 1](./test3-testfirst-OrdTfEditCatchup-mvc-tests.md)・40 回目 [OrdTfNotFoundPage のケース 1](./test3-testfirst-OrdTfNotFoundPage-mvc-tests.md)。決定のレポート：[test3-testfirst-OrdTfPageReturn-decisions.md](./test3-testfirst-OrdTfPageReturn-decisions.md)（司令役が書く）。

**この文書の章**：A（補助を共通にする。**この段 1 で書いた**）／B（O-1 の 3 ケース分の足し方。**次の段で書く**）。ケース 1 の A の読み方：写しは **MVC_Sample.E2ETests の 5 クラス**（`OrdTfScreenTests`・`OrdTfReportScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）。**ケース 1 に `OpenSecondPageAsync`・`ExpectKeptPageReturnAsync` は無い**（`grep` で 0 件。ケース 2 だけ）。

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

# B. O-1 の足し方（O-6 はケース 2 だけ）

**次の段で書く**（A の段 2 の承認の後）。
