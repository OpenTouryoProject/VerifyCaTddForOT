# テスト仕様：受注管理の後の回の候補を片付ける 2・ケース 1 OrdTfTidy2（MVC_Sample ＝ net48 ASP.NET MVC 5。A だけ）

起こした仕様の版：NorthwindDbSampleSpec@afa8439（ブランチ proxy/ord-management。読み取りだけ。初版は 80fc706 から起こし、afa8439 に追随した。80fc706..afa8439 の差分は `LLD/Decisions.md` の件数と `LLD/Decisions/Orders.md` の `DEC-ORD-102` の追加だけで、本文は変わっていない。`DEC-ORD-102` は 4 章の D-1 に答えたもの。期待は変わらない）。本文 `HLD/Common.md` 7 節（`ERR-BIZ`・`ERR-NOTFOUND`）・`LLD/EventSpec/Orders.md`（`EV-ORD-308`・`EV-ORD-201` 手順 1）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-28`・`94`・`95`・`100`・`101`・`102`）を合わせて読んだ。食い違いは見つけていない。`LLD/ImplementationNotes` は読んでいない・根拠にしていない。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」（同時に当たるメッセージをすべて出す）・「MVC」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfTidy2](./test3-testfirst-OrdTfTidy2.md)（A。B はケース 3 だけで、このケースには無い）。決定のレポート：`test3-testfirst-OrdTfTidy2-decisions.md`（司令役が書く）。
写し元（**期待は仕様から起こし、写したものは 1 章の表で 1 件ずつ突き合わせた**）：[OrdTfMsgCarry ケース 1](./test3-testfirst-OrdTfMsgCarry-mvc-tests.md) の `MC-1`〜`MC-3`（詳細の表示の前に受注を消す仕掛けと、一覧の期待）・[OrdTfTidy ケース 1](./test3-testfirst-OrdTfTidy-mvc-tests.md) の `A-2`（出荷日だけを入れて保存し、`DEC-ORD-101` で詳細へ戻す）。**そのケースの期待は変えない**（足すだけ）。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない**（B層は変えないので、B層のテストは、この回のケース 1 の段 4 で net48・net10 を 1 回だけ流す）。
- **作るもの**：E2E `MVC_Sample\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス。`MC-1`〜`MC-3` と同じクラス）に `TD-1` の 1 メソッドを、`MC-3` の直後に足す。**既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない見込み）。
- **既存の部品をそのまま使う**（新しい仕掛けは作らない）：`HookSaveAsync`（保存の POST の最初の 1 回を捕まえ、302 の `Location` が `/OrdTf/Detail?id=<数字>` に合うときに `act` で受注を消す。`hookId` に受注 ID を控える）・`ExpectBackToListAsync`（一覧が表示される・`#orderId` が 0 件・`hookId` = o の `Assert`・`#messageArea` の行・`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` 0 件・`RowOf(o2)` 1 件・`ExpectNoStaleMessagesAsync(o2, true)`）・`NewMsgCarryOrders`（編集用の受注 o〔明細 1 行〕と同じ K の別の受注 o2）・`ListSearchAsync`・`RowOf`・`ErrorRow`・`MsgNotFound`・`MsgShipped`。
- **テストのデータは、テストが自分で作って消す**（`TestData` と `CleanUp`。出荷日の書き換え〔`TestData.SetShippedDate`。`RowVersion` を変えない〕も、仕掛けの削除〔`TestData.DeleteOrder`〕も、テストが作った受注 o に限る）。既存の行は書き換えない。件数は流す前後に `scripts/db-counts.ps1` で確かめる（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。在庫の合計と未出荷が始めと同じか）。
- 設定の確かめ：このケースの期待は画面遷移の設定（`FxScreenTransitionMode` など）に依らない（メッセージの表示と、リダイレクトの結果の画面だけ）。設定を根拠に書いた期待は無い。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgShipped` =「出荷済の受注は編集できません。」（`DEC-ORD-100`・`DEC-ORD-101`）、`MsgNotFound` は `ERR-NOTFOUND` の文言（`HLD/Common.md` 7 節。既存の定数）。

## 1. 写し元との突き合わせ（1 件ずつ）

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| `MC-1`：保存の POST の後、**`Edit` の GET を自分で行ってから**受注を消す（`HookSaveThenEditAsync`） | **使わない**。`DEC-ORD-101` の経路は `Save` が `ERR-BIZ` のとき `Edit` を経由せず、保存の POST の応答の 302 が**直接** `/OrdTf/Detail?id=<o>` へ向く（`RedirectToDetail`）。受注を消す時機は、その 302 の後・`Detail` の GET の前。**既存の `HookSaveAsync`（`FU-1`・`FU-2` が使う。POST の応答の `Location` が `Detail` のとき消す）がそのまま使える** | 実装の決定（作り方だけが変わる）。`Edit` が出荷済と判定して `Detail` へ 302 する `MC-1` の経路とは違う（`Save` が直接 302 する） |
| `MC-1`：保存を `ERR-CONFLICT` にするため `TestData.ShipOrder(o)`（`RowVersion` が進む） | **使わない**。`TestData.SetShippedDate(o, DateTime.Today)`（出荷日だけを入れる。`RowVersion` は 1 のまま）。`ShipOrder` だと保存が `ERR-CONFLICT` になり `DEC-ORD-87`（`MC-1`）の経路になる | `DEC-ORD-100`（B層が DB の出荷日で止める）・`DEC-ORD-101`。27 回目の `A-1`・`A-2` と同じ |
| `MC-1`〜`MC-3` の一覧の期待：`#orderList` が見え `#orderId` が 0 件 → 仕掛けが働いた `Assert` → `ExpectRowsAsync(#messageArea, …)` → `#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` 0 件・`RowOf(o2)` 1 件 → `ExpectNoStaleMessagesAsync(o2, true)` | **同じ**（`ExpectBackToListAsync` に全部入っている。`TD-1` はそれを呼ぶ。**表示の確かめは `ToBeVisibleAsync`・`ToHaveCountAsync(0)`。`ToBeEnabledAsync` にしない**。`ExpectRowsAsync` は行の数も見るので、余計な行〔出荷済〕が出れば落ちる） | DEC-ORD-28（保持された一覧状態で戻る）・規約「画面共通」 |
| `MC-1`〜`MC-3` の `#messageArea` の行 | **変える**：`ErrorRow(MsgNotFound)` の 1 行（**`DEC-ORD-102`**。4 章） | 4 章 |
| `MC-3`：`ListSearchAsync(c.K)` → `RowOf(o2)` が見える → `RowOf(o)` のリンク → `#orderId` → `#btnEdit` が活性 | `TD-1` は詳細の「編集」の後、**`#btnEdit` を押して編集の画面を開き**（`MC-1` と同じ入り方。`#ShipCity` を `Osaka` にする）、出荷日を入れてから保存する。`#btnEdit` の押下は `Edit` の GET で、**この回の仕掛けは保存の POST だけを捕まえる**ので、ここでは route に回らない（仕掛けは保存の直前に仕込む。`MC-1` と同じ並び） | 実装の決定 |
| `A-2`（27 回目）：`OpenEditAsync(o)`（`GotoAsync`）で編集を開く | **使わない**（`MC-1` と同じく、一覧から詳細→編集へ進む。一覧状態〔顧客 K〕を保持し、戻った一覧の `#CustomerID` = K を確かめるため。`ListSearchAsync` が一覧状態を作る） | DEC-ORD-28 |
| `A-2`：保存の前の状況の確かめ（`ShippedDate` が今日・`RowVersion` が 1）の Assert | **入れる**（状況を作れたことの確かめ。B層が `ERR-CONFLICT` でなく出荷日で止めた〔`DEC-ORD-100`〕ことの前提。**入れないと、`RowVersion` が進んでいて `ERR-CONFLICT` の経路で通ってしまっても気づけない**）。仕掛けの `hookId` の `Assert` が、`Save` が `Detail` へ直接 302 した（= `ERR-BIZ` の経路。`ERR-CONFLICT` なら `Edit?mode=edit` へ 302 するので `hookId` は 0 のまま）印にもなる | 表に無い条件ではなく、写し元の前提 |
| `A-2`：DB が書き換わっていない確かめ（`AssertNotWritten`）・詳細の画面の確かめ | **入れない**（この回の対象は、詳細が消えていたときの**一覧の表示**。DB の確かめは `A-1`・`A-2` が見ている。受注 o は仕掛けが消すので、DB の写しの比較もできない） | 範囲 |
| `HookSaveAsync` の例外の扱い（`hookError` に控え、`TearDown` で `Assert.Fail`） | **同じ**（既存の部品。新しい例外の扱いは足さない） | 20 回目の指摘の直し |

## 2. ケース（`OrdTfEditScreenTests` に足す。1 メソッド）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| TD-1 | 保存_出荷済のエラーで受注詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない（メソッド名：`保存_出荷済のエラーで受注詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない`） | EV-ORD-308（保存。`ERR-BIZ` の戻り先は `DEC-ORD-101`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`・`ERR-BIZ`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-100, DEC-ORD-101, 規約：画面共通（同時に当たるメッセージをすべて出す）。**DEC-ORD-102（出荷済で保存が止まり受注詳細へ戻したが受注が消えていたときは `ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない。`[Basis("DEC-ORD-102")]` にも書く）。DEC-ORD-94・95 は前例であって根拠にしない** | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）・編集用の受注 o（`NewMsgCarryOrders` の o。K。送料 5.00・`ShipCity` = `Chuo`・`RowVersion` 1・明細 1 行。未出荷）・同じ K の別の受注 o2（明細なし。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（一覧状態の保持）→ `RowOf(o)` のリンク → `#orderId` = o → `#btnEdit` → `#ShipCity` を `Osaka` にする（`SetAsync`。編集の画面が開いて入力できるのを待つ）。② **アプリの外で出荷日だけが入った状態を模す**：`TestData.SetShippedDate(o, DateTime.Today)`（`RowVersion` は 1 のまま。`ERR-CONFLICT` にならず、B層が出荷日で `ERR-BIZ` にする〔`DEC-ORD-100`〕）。③ **状況を作れたことの確かめ**（保存の前）：`TestData.GetOrder(o)` の `ShippedDate` が今日・`RowVersion` が 1。④ **仕掛けを仕込む**：`HookSaveAsync(new Regex(@"/OrdTf/Detail\?id=(\d+)"), id => id == o, id => TestData.DeleteOrder(id))`（保存の POST の最初の 1 回を捕まえ、302 の `Location` が `Detail?id=<o>` のとき受注 o を消し、その 302 をブラウザに返す。**ブラウザは続けて `Detail` の GET へ進む。この GET は route に回らない〔リダイレクトで続く要求〕ので、POST で捕まえる**）。⑤ `#btnMain1`（保存）を押す | **（保存は `ERR-BIZ` で止まり、`Save` が受注詳細へ 302 し、詳細の表示の前に受注が消えている）**：`ExpectBackToListAsync(c, o, o2, ErrorRow(MsgNotFound))` — ① **一覧に戻る**：`#orderList` が見える・`#orderId` が 0 件（受注詳細が出ない）。**仕掛けが働いたこと**：`hookId` = o（`Save` が `Detail` へ直接 302 したことの印でもある。働かなければ受注は消えず、詳細が表示されて ① の「一覧に戻る」の `#orderList` の待ちで落ちる。`hookId` の `Assert` までは届かない）。② **一覧のメッセージの行**：`#messageArea` は `ERR-NOTFOUND` のエラー 1 行だけ（**出荷済〔`MsgShipped`〕の行・情報・警告の行は無い**。`ExpectRowsAsync` が行の数まで見る。種類は行ごとの class〔エラーは `text-danger`〕）。この行の期待は `DEC-ORD-102`。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件（保持された一覧状態。DEC-ORD-28）。③ **次の画面に消えた受注のメッセージが残らない**：`ExpectNoStaleMessagesAsync(o2, true)`（o2 の詳細・`#btnBack` の一覧・o2 の詳細・o2 の編集の 4 画面で `#messageArea` が空） |

- **メッセージの順は定めない**（規約）。この期待は 1 行だけなので順の問題は無い。
- **どの実装でも通る期待にならないこと**：(a) 詳細を表示してしまう実装（受注が消えても詳細を描く）は、① の `#orderList` が見えるで落ちる。(b) 出荷済の行を一覧へ移す実装は、`ExpectRowsAsync` の行の数（2 行）で落ちる。(c) 運んだ行を捨てずに次の画面へ残す実装は、`ExpectNoStaleMessagesAsync` で落ちる（o2 の詳細に出荷済の行が出る）。(d) 何も出さない実装は、`ERR-NOTFOUND` の行が無くて落ちる。
- **仕掛けが働いたことを別に確かめる手段**：`hookId` = o の `Assert`（`ExpectBackToListAsync` の中）。さらに、働かなければ受注詳細が出て ① の `#orderList` の待ちで落ちる。**この 2 つは別の落ち方**：`hookId` の `Assert` は、一覧には戻ったが仕掛けが働かなかったとき（保存が `ERR-NOTFOUND`・`ERR-CONFLICT` で `Detail` へ 302 しなかったなど）を見分ける（段 2 の壊す確かめで、仕掛けを外したときの落ち方の例を書く）。

## 3. 段 2 の確かめ方（HEAD の実装で流して確かめる。見込みで書かない。段 2 の結果をここに書く）

- **`TD-1`：最初から通る見込み**（`Detail` の `ERR-NOTFOUND` の分岐は、運んだ行のうち `ERR-CONFLICT` だけを足し、出荷済のエラーは出さない〔`OrdTfController.cs` 253〜258 行付近のコードを読んだ〕。`DEC-ORD-102` と今の作りは一致する）。**流して確かめるのは段 2**（最初から通ったケースとして報告する）。
- **壊す確かめ**（実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す。**戻したファイルは更新時刻を今にしてから流す**。壊し方と、落ちたケース・落ち方の例〔`But was:` など実際の値〕を、結果の節に書く）：
  1. **仕掛けを外す**（テストの `HookSaveAsync` を呼ばない形にして一時に流す。テストのファイルを壊すので、壊す確かめの後に必ず戻し、`git diff` で戻ったことを確かめる）：受注が消えず、詳細が出て `#orderList` が見えるで落ちる。落ち方の例を書く。
  2. **出荷済のエラーの行を一覧へ移す**（`Detail` の `ERR-NOTFOUND` の分岐で、`ClassError` の行を `MsgConflict` に限らず `errors` に足す）：`#messageArea` が 2 行（`MsgNotFound`・`MsgShipped`）になり、`ExpectRowsAsync` で落ちる。
  3. **運んだ行を捨てずに次の画面へ残す**（`Detail` の `ERR-NOTFOUND` の分岐で、`PopRows(TempDetailMessage)` を読む形のまま、`TempData.Remove(TempDetailMessage)`〔258 行付近〕を `TempData.Keep(TempDetailMessage)` に替える。読んだ行を消さずに次の要求へ残す）：o2 の詳細に出荷済の行が出て、`ExpectNoStaleMessagesAsync` で落ちる（落ち方の例で、o2 の詳細に出荷済の行が出たことを確かめる）。
  4. **`ERR-NOTFOUND` の行を出さない**（`errors` から `rv.ErrorMessage` を外す）：行が無くて `ExpectRowsAsync` で落ちる。
  - 各壊し方で、**どのケースが落ちたか**（この回は `TD-1` だけ）と、落ち方が意図した理由（上の (a)〜(d)）であることを見る（別の理由〔`TimeoutException`・仕掛けの例外〕で落ちていないこと）。
- 全件（`OrdTfEditScreenTests` のクラス）は段 4（Green。作りを変えない見込みなので、段 2 の後に同じ結果になる）。

## 4. 仕様の決定（人に上げる）

### D-1（**決まった：`DEC-ORD-102`＝1. `ERR-NOTFOUND` の 1 行だけ**。NorthwindDbSampleSpec@afa8439。決めた者：代行。以下は上げたときの表。推奨と同じ。期待は変わらない）：出荷済で保存が止まり（`DEC-ORD-101`）受注詳細へ戻した後、詳細の表示の前に受注が消えていたとき、一覧のメッセージに何を出すか

| 項目 | 内容 |
| --- | --- |
| 仕様の ID | `DEC-ORD-101`（出荷済のために編集の保存が止まったときの戻り先＝受注詳細）、`DEC-ORD-100`、`EV-ORD-201` 手順 1（受注が無ければ `ERR-NOTFOUND` で一覧へ）、`HLD/Common.md` 7 節、`DEC-ORD-28`、`DEC-ORD-94`（(i)(ii)）・`DEC-ORD-95` の同型の決め、規約「画面共通」（同時に当たるメッセージをすべて出す） |
| 問い | 編集の保存が、DB の受注が出荷済のために `ERR-BIZ`「出荷済の受注は編集できません。」で止まり、`DEC-ORD-101` で受注詳細へ戻した。その詳細の表示の前に受注が消えていて、`EV-ORD-201` 手順 1 のとおり `ERR-NOTFOUND` で一覧へ戻るとき、戻った一覧の共通メッセージ領域に何を出すか。この経路は画面の通常の操作では起こらない（開いた後のアプリでの出荷は `RowVersion` が進み、保存は `ERR-CONFLICT`＝`DEC-ORD-87`・`94` (i) になる）。起こるのは、細工した要求（出荷済の受注に今の `RowVersion` で保存を送る）か、アプリの外で出荷日だけが書き換わったとき（`DEC-ORD-100` の問い）で、そこに、詳細の表示の前の削除が重なったときである。（`DEC-ORD-94` は (i) 保存の `ERR-CONFLICT` の後に出荷済で詳細へ戻した場合と (ii) 編集を開いた時点で出荷済の場合、`DEC-ORD-95` は詳細の「編集」の場合を決めたが、`DEC-ORD-101` の経路はどれにも名指しされていない） |
| 選択肢 | 1. `ERR-NOTFOUND` の 1 行だけ（出荷済のエラーは出さない）。`DEC-ORD-94` (ii)・`DEC-ORD-95` と同じ ／ 2. `ERR-NOTFOUND` と出荷済のエラー（`ERR-BIZ`）の 2 行 ／ 3. 定めない（実装に任せ、メッセージの行はテストの期待にしない。「一覧に戻る」と「次の画面に残らない」だけ守る） |
| 推奨 | **1**。理由：`DEC-ORD-94`・`DEC-ORD-95` の理由「出荷済のエラー（編集できない理由）は、受注が無いので当たらず、出すと食い違う 2 つの事実を見せる」がそのまま当たる。詳細へ出荷済のエラーを運ぶ 3 つの経路〔`DEC-ORD-94` の (ii)、`DEC-ORD-95`、`DEC-ORD-101`〕の扱いがそろう。**今の作りと一致する**（`Detail` が運んだ行のうち出荷済を一覧へ移さない）ので、作りは変わらない。2 は、受注が消えたのに「編集できない」と見せる。3 は、本文と前例から 1 つに決まるのに決めずに残す |
| 影響するケース | `TD-1`（このケース。`#messageArea` の行の期待）。ケース 3・2 の同じ経路（3 ケースで同じにする） |
| 決まったあとの扱い | `DEC-ORD-102`（案 1）。仮で書いた期待と同じなので、期待は変えない。TD-1 の根拠の列と `[Basis]` に `DEC-ORD-102` を書く |

## 5. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜102）・`Common.md` から、`ERR-NOTFOUND`・`ERR-BIZ`・出荷済・TempData の残りに触れるものを見た。

| 決定 | 内容（要点） | 扱い |
| --- | --- | --- |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | `TD-1`（`#CustomerID` = K・`#totalCount`） |
| DEC-ORD-87 | 保存の `ERR-CONFLICT` の再表示で出荷済と分かったら詳細へ戻し 2 行 | 当たらない（`ERR-CONFLICT` の経路。`MC-1`・C-74b が確かめ済み。通り続けること） |
| DEC-ORD-94 | (i)(ii) 出荷済のエラーは出さない | 当たらない（`MC-1`・`MC-2` が確かめ済み。D-1 の前例であって、根拠にはしない） |
| DEC-ORD-95 | 詳細の「編集」の経路。`ERR-NOTFOUND` の 1 行だけ | 当たらない（`MC-3` が確かめ済み。D-1 の前例であって、根拠にはしない） |
| DEC-ORD-100 | 出荷済の編集の保存は B層が `ERR-BIZ` で止める | `TD-1` の前提（保存が `ERR-BIZ` になる） |
| DEC-ORD-101 | 出荷済で保存が止まったときは受注詳細へ戻す | `TD-1`（戻った後に消える） |
| DEC-ORD-102 | 出荷済で保存が止まり受注詳細へ戻したが受注が消えていたときは、一覧に `ERR-NOTFOUND` の 1 行だけ（出荷済のエラーは出さない） | `TD-1`（根拠。D-1 の答え） |

## 6. 期待値の変更に当たるか

- `TD-1` の**追加**は当たらない（ケースの追加）。`[Test]`・`[Basis]`・`Assert.`・`Expect(` の行は減らない。既存のケース・既存の補助メソッドは変えない（`ExpectBackToListAsync` などを呼ぶだけ）。**検出器の判定は司令役が確かめる**。

## 7. 申告・実装の決定

- 申告：**無し**（表に無い条件・期待を足す必要は見つかっていない。1 章の「保存の前の状況の確かめ」は写し元〔`A-2`〕の前提を表に書いたもの）。
- 実装の決定：クラスの選び方（`OrdTfEditScreenTests` の `MC-3` の直後。仕掛け・`ExpectBackToListAsync` がここにある）、仕掛けの選び方（既存の `HookSaveAsync`。`Save` が `Detail` へ直接 302 するので `Edit` を経由する `HookSaveThenEditAsync` は不要）。
- **作りの変更は無い見込み**（段 3。`Detail` の `ERR-NOTFOUND` の分岐は `DEC-ORD-102` と一致）。（27 回目のケース 1 の計画が `DEC-ORD-95` を根拠のように書いている点は、直すとしても計画の追記で直す）。

## 8. 段 1 の結果

- 足すケース：**E2E `TD-1` の 1 メソッド**（1 実行）。既存のケースの変更は無い。B層のテストは足さない。
- 仕様の決定：4 章に 1 件（D-1。**決まった：`DEC-ORD-102`＝案 1**。メッセージの行の期待は仮から確定に変わった。期待は変えていない）。
- 段 2 の見込み：`TD-1` は最初から通る（壊す確かめを 4 つ行う。3 章）。
- テスト・DB は流していない（段 1）。

## 9. 段 2 の結果（実測。2026-12-09 23:40〜23:47。MVC_Sample.E2ETests・net48。MSBuild で E2E を組み、`dotnet test --no-build --filter "Name~出荷済のエラーで受注詳細へ戻した"`）

- `TD-1` を `OrdTfEditScreenTests.cs` の `MC-3` の直後に足した（表のとおり。表に無い条件・期待は足していない。`[Basis]` は 2 章の根拠の列と一致）。
- **HEAD の実装（作りは変えていない）で、最初から通った**（合格 1・失敗 0。23:40:56〜23:41:42）。
- **壊す確かめ**（壊し方 1 の後、E2E を組み直さずに流した 1 回は、仕掛けを外した古い DLL で `#orderList` の待ちで落ちた。組み直して流し直し、その回は記録から外した。壊し方 2 以降は、壊すたびに Web と E2E を組み直した。各回、壊して組み直し、`TD-1` だけを流した。壊し方はテストの外から入れ、戻したことは `git diff` でテストの追加の 26 行だけが残り `OrdTfController.cs` に差分が無いことで確かめた。戻したファイルは更新時刻を今にして組み直した）：
  1. **仕掛けを外す**（テストの `HookSaveAsync` の行をコメント アウト。23:41:53〜）：落ちた。`Locator expected to be visible ... Locator("#orderList") ... element(s) not found`（`ToBeVisibleAsync` の待ち）。受注詳細が表示された（aria snapshot に「出荷済の受注は編集できません。」と受注詳細のボタンが出た）。`hookId` の `Assert` までは届かない。
  2. **出荷済のエラーの行を一覧へ移す**（`Detail` の `ERR-NOTFOUND` の分岐の `r.Text == OrdTfBusiness.MsgConflict` の条件を外し、エラーの行をすべて移す。23:44:12〜）：落ちた。`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 | (text-danger) 出荷済の受注は編集できません。]）`。
  3. **運んだ行を次の画面へ残す**（`TempData.Remove(TempDetailMessage)` を `TempData.Keep(TempDetailMessage)` に替える。MVC の `TempData` は読むと消える印が付くので、`Keep` で残すのが「`Peek` で読み、`Remove` を外す」と同じ効果。23:44:55〜）：落ちた。`行の数が違う（期待 0：／実際 1：[(text-danger) 出荷済の受注は編集できません。]）`（次の画面〔o2 の詳細〕に出荷済の行が出た）。
  4. **`ERR-NOTFOUND` の行を出さない**（`Detail` の `errors` の初期値から `rv.ErrorMessage` を外す。23:45:45〜）：落ちた。`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。
  - どれも意図した理由（3 章の (a)〜(d)）で落ちた（`TimeoutException`・仕掛けの例外ではない）。ただし壊し方 1 の落ち方は、`#orderList` の待ちの失敗（`PlaywrightException`）。
- 戻した後：`TD-1` が通る（合格 1・失敗 0。23:46:31〜23:47:12）。
- 件数（`scripts/db-counts.ps1`。流す前後）：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値どおり。後片付けで残った行は無い）。
