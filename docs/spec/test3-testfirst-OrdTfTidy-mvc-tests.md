# テスト仕様：受注管理の後の回の候補を片付ける・ケース 1 OrdTfTidy（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5。C の B 層を含む）

起こした仕様の版：NorthwindDbSampleSpec@80fc706（ブランチ proxy/ord-management。読み取りだけ。**初版は 529ce4d から起こし、80fc706 に追随した。529ce4d..80fc706 の差分は `LLD/Decisions.md` の件数と `LLD/Decisions/Orders.md` の `DEC-ORD-101` の追加だけで、本文は変わっていない。`DEC-ORD-101` は、このテスト仕様の 5 章の D-1 に答えたもの（影響は A-2 と 5 章だけ）。**）。以下は初版の起こし方：起こしたのは `HLD/Common.md` 7 節の `ERR-BIZ`、`LLD/EventSpec/Orders.md` の `EV-ORD-308`・`EV-ORD-301`（手順 3-2）・`EV-ORD-102`〜`EV-ORD-105`・`EV-ORD-203`・`EV-ORD-206`、`LLD/Decisions/Orders.md` の `DEC-ORD-100`・`DEC-ORD-101`・`DEC-ORD-87`・`DEC-ORD-22`、`LLD/Decisions/Common.md` の `DEC-CMN-08`・`DEC-CMN-17`。本文と決定記録を合わせて読んだ。食い違いは見つけていない。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」「MVC」・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfTidy](./test3-testfirst-OrdTfTidy.md)（A・B・C をこのケースで。C は E2E のコメントに加えて B 層のテストも）。決定のレポート：`test3-testfirst-OrdTfTidy-decisions.md`（司令役が書く）。
前の回のテスト仕様：[OrdTfComplete（ケース 1）](./test3-testfirst-OrdTfComplete-mvc-tests.md)（`DEC-ORD-100` の B 層のケース・条件クリアの E2E。**この文書はその差分**。書いていないケースは変えない）・[詳細（ケース 1）](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)・[編集（ケース 1）](./test3-testfirst-OrdTfEditCase13-mvc-tests.md)。**写して作ったところ（ケース 2 の `クリア_削除して戻った一覧で…`・編集の出荷確定のケース）は、この文書の表と 1 件ずつ突き合わせた**。

対象：
- A：編集の保存で、DB の受注が出荷済のとき（`DEC-ORD-100`）の `ERR-BIZ` を画面に出す（E2E。`OrdTfEditScreenTests`）。
- B：`DEC-CMN-17`（戻ったときの知らせは、一覧での次の操作の後に消す）のテストの抜け（E2E。`OrdTfDetailScreenTests`）。
- C：テストのコメントに残る仕様の版を消す（コメントだけ。E2E 5 ファイルと B 層 1 ファイル）。

範囲外：ケース 3・2、B 層の `DEC-ORD-100` の作り（26 回目に作った）、一覧の知らせのほかの種類（出荷の知らせ・戻りのエラー）の次の操作ごとのテスト（B は削除の完了で代表させる）、テスト仕様・決定のレポート・計画（`docs/`）の版の記述、`_Layout.cshtml`・共通の JS・CSS、Windows Forms。ほかに直したい所を見つけたら、直さずに決定のレポートに書く。

> **この回の根拠の ID**：A は `DEC-ORD-100`（決定 1：保存のトランザクションの中で DB の `ShippedDate` を確かめ、NULL でなければ `ERR-BIZ`「出荷済の受注は編集できません。」で止め、受注・明細を何も更新しない）、`EV-ORD-308`（手順 2・4 とエラーハンドリングの `ERR-BIZ`）、`ERR-BIZ`（`HLD/Common.md` 7 節：「違反内容に応じたメッセージを表示し、処理を行わない」）、`ORD-T4`、`DEC-ORD-87`（遷移先の前例。D-1）、規約「画面共通」（エラーは共通メッセージ領域に、種類を区別して出す）。B は `DEC-CMN-17`、`DEC-ORD-22`（削除の完了は情報）、`EV-ORD-203`（手順 6）、`EV-ORD-206`、`EV-ORD-102`（検索）・`EV-ORD-104`（ページ移動。ページ番号の入力は `DEC-CMN-08`）・`EV-ORD-105`（並べ替え）・`EV-ORD-103`（条件クリア）。C は規約 `TESTING.md` 37 行（版はテスト仕様の先頭にだけ書き、テストのコードのコメントには書かない）。
> **決まっていること（テストの前提）**：
> - `DEC-ORD-100`：上のとおり。**画面の活性や画面が送る値は根拠にしない**。出荷日が入るのは編集を開いた後（開く時点の出荷済は `EV-ORD-301` 手順 3-2 が `SC-ORD-02` へ戻す）。このとき `RowVersion` は進まない場合（出荷日だけが書き換わる場合）があり、B 層は `ERR-BIZ` で止める。出荷の確定の操作は `RowVersion` を進めるので、その流れは `ERR-CONFLICT`（`DEC-ORD-87`）で、既存の E2E が見ている。
> - `DEC-CMN-17`：一覧へ戻ったときに出ている知らせ（削除の完了・保存の戻りのエラー・出荷の完了など）は、一覧での次の操作（検索・条件クリア・ページ移動・ページ番号の入力・並べ替え）の応答では共通メッセージ領域に出さない（出すのは、その操作の結果に当たる知らせ〔検証の違反・0 件の知らせ〕だけ）。
> - `DEC-ORD-22`：削除の完了「受注 ID nnn を削除しました。」は情報の行。

## 0. 進め方の前提

- 作るのは、**E2E の追加**（A・B）と、**コメントの書き換え**（C）だけ。この段（段 1）ではテストのコードも実装も書かない。
- 補助メソッド（`Loc`・`Rows`・`Cell`・`ClickAsync`・`SelectAsync`・`OpenListAsync`・`OpenAndSearchAsync`・`ClickOrderIdAsync`・`ExpectListAsync`・`ExpectPageAsync`・`Range`・`TestData`・`ExpectRowsAsync`・`ExpectNoRowsAsync`・`InfoRow`・`ErrorRow`）は既存を使う。
- 画面の起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）は、前の回のとおり。E2E は逐次。
- **テストのデータは、テストが自分で作って消す**（`TestData` と `CleanUp`。A の出荷日の書き換えも、テストが作った受注に限る）。既存の行は書き換えない。件数は流す前後に `scripts/db-counts.ps1` で確かめる。
- **この段の確かめ**（2026-12-09 18:00 に、読むだけで行った）：`scripts/db-counts.ps1` は `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値どおり）。**テストは流していない**（外の E2E が動いている間は起動しない）。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgShipped` =「出荷済の受注は編集できません。」（`DEC-ORD-100`。`EV-ORD-301` 手順 3-2 と同じ文言。**詳細の「編集」を押したときの `MsgShippedFromDetail`「…出荷を取り消してから編集してください。」ではない**）、削除の完了 =「受注 ID nnn を削除しました。」。

## 1. 作りの決まり（実装の決定。振る舞いは変えない）

| 対象 | 決め |
| --- | --- |
| A のケースの置き場所 | `MVC_Sample.E2ETests/OrdTfEditScreenTests.cs` の、出荷確定のケース（`保存_出荷確定の後の保存は…`・`保存_編集中に出荷確定された後の保存は受注を書き換えない`）の直後。既存の部品（`NewCtx`・`NewEditOrder`・`OpenEditAsync`・`SetAsync`・`LineSetAsync`・`ClickSaveAndWaitPostAsync`・`ExpectRowsAsync`）を使う |
| A の出荷日の書き換え | `TestData.SetShippedDate(o, DateTime.Today)`（既存。`RowVersion` を変えない。`DEC-ORD-78` の確かめ用）。**`TestData.ShipOrder` は使わない**（`RowVersion` が進み、`ERR-CONFLICT` の流れになる。既存の 2 ケースが見ている） |
| B のケースの置き場所 | `OrdTfDetailScreenTests.cs`（削除の操作と、`dialogs` の自動承認がある。ケース 3・2 の CL-8 も詳細の側のクラスにある）。足す補助：`ClearAsync`（`ClickAsync("#btnClear")`）・`SortAsync(key)`・`GoPageAsync(text)`・`ReloadedAsync(action)`（`OrdTfScreenTests` の同名と同じ作り）・`ExpectInitialInputsAsync`（5 つの入力が初期） |
| B の待ち方 | 「知らせが無い」の確かめは、**操作の応答の画面に替わったことを先に確かめてから**行う（戻った一覧の知らせは操作の前から出ているので、新しい画面を待たずに不在を確かめると、古い画面を見て通る）。検索は `ReloadedAsync`（画面が読み直されるまで待つ）、ページ移動・ページ番号の入力・並べ替え・条件クリアは、操作の結果が見える表示（`#pageInfo`・先頭の行・`#CustomerID`）を `Expect` で待つ |
| C | コメントの `（NorthwindDbSampleSpec@xxxxxxx）` の形だけを消す。仕様のファイル名・節・ケースの ID は残す。更新履歴の欄がある 3 ファイル（Detail・Report・Ship）だけに 1 行足し、欄の無いファイル（Edit・Screen・`OrdTfBusinessTests.cs`）には見出しを作らない |

## 2. A：出荷済の受注の編集の保存の `ERR-BIZ`（E2E。`OrdTfEditScreenTests` に足す）

A-1 は遷移先に依らない（どの遷移先でも、共通メッセージ領域にこの 1 行が出て、DB は変わらない）ので、**遷移先の決定（D-1）を待たずに作る**。A-2（遷移先）は D-1 が決まった（`DEC-ORD-101`。案 2）ので、A-1 と合わせて作る。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| A-1 保存_開いた後に出荷日だけが入った受注の保存は出荷済のエラーを出し受注と明細を書き換えない（メソッド名：`保存_開いた後に出荷日だけが入った受注の保存は出荷済のエラーを出し受注と明細を書き換えない`） | DEC-ORD-100, EV-ORD-308（エラーハンドリングの ERR-BIZ）, ERR-BIZ, ORD-T4, 共通仕様 4 節（メッセージ表示：画面上部の共通メッセージ領域に、情報／警告／エラーを区別して表示する）, 規約：画面共通（エラーは共通メッセージ領域に種類を区別して出す） | 未出荷の受注 o（`NewEditOrder`：顧客 K・送料 5.00・`ShipCity` = `Chuo`・`RowVersion` 1）。明細 2 行：P1（10.00・数量 1・割引 0）と P2（20.00・数量 2・割引 0） | (1) `OpenEditAsync(o)` で編集を開く（`#orderId` が o の文字になるのを待つ）。(2) **前と違う値に変える**：`#ShipCity` を `Osaka`、`#Freight` を `9.25`、P1 の行（0 行目。商品名の昇順で P1 が先）の `.line-quantity` を `3`。(3) `TestData.SetShippedDate(o, DateTime.Today)`（他の利用者が出荷日だけを入れた状態。`RowVersion` は 1 のまま）。(4) **写しを取る**：`TestData.GetOrder(o)`・`GetDetails(o)`（出荷日を入れた後）。**保存の前に、写しが状況どおりであることを Assert する**（状況を作れたことの確かめ）：`ShippedDate` が今日・`RowVersion` が 1・`ShipCity` が `Chuo`・送料が 5.00・明細が P1（数量 1）と P2（数量 2）。(5) 保存（`ClickSaveAndWaitPostAsync`） | **期待の順：保存の POST の応答の後に、先に DB を確かめ（受注の全列・明細を (4) の写しと比べる）、次に `#messageArea` の行を確かめる**（メッセージを先にすると、Red でそこで止まり、受注が書き換わったために落ちていないことを示せない）。`#messageArea` は「出荷済の受注は編集できません。」のエラーの行 1 行だけ（`ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped))`。種類はエラー。`ERR-CONFLICT` の行・情報の行・ほかの行が無い）。**DB は (4) の写し（出荷日を入れた後）のまま**（応答の後に読む）：受注の全列が (4) の写しと同じ（`ShipCity` = `Chuo`・送料 5.00・出荷日 = 今日〔`NULL` にならない〕・**`RowVersion` = 1**）、明細は P1（数量 1）・P2（数量 2）の 2 行だけで各行の単価・数量・割引・`RowVersion` が写しと同じ |
| A-2 保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻る（メソッド名：`保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻りERR_BIZを出す`） | DEC-ORD-101, DEC-ORD-100, EV-ORD-301（手順 3-2。同じ ERR-BIZ の戻り先）, DEC-ORD-87（前例）, ORD-T4, ERR-BIZ, 共通仕様 4 節（メッセージ表示） | A-1 と同じ | A-1 と同じ | **期待の順は A-1 と同じ（先に DB、次に `#messageArea`、最後に画面）**。DB と `#messageArea`（エラー 1 行だけ）は A-1 と同じ。画面：保存の応答の後、**受注詳細（照会）が出る**：`#detailList` が見える・`#orderId` が o の文字・**`#CustomerID` が 0 個**（編集の入力が無い）。**入力を捨て、DB の今の受注を出す**（`DEC-ORD-101`）：`#shipCity` が `Chuo`（保存で送った `Osaka` でない）・`#freight` が `5.00`（送った `9.25` でない）・`#shippedDate` が今日の `yyyy/MM/dd`（(3) で DB に入れた値。詳細が DB を読み直している確かめ。受注詳細の `#shippedDate` の書式は `yyyy/MM/dd`）・`#detailList tbody tr` が 2 行 |

- **Red の見込み（段 2 で確かめる）**：今の `OrdTfController.Save` は、`ERR-CONFLICT`・`ERR-NOTFOUND` 以外のエラーを入力の検証エラーの扱い（編集の画面に留まり、`rv.ErrorMessages` の行を出す。業務例外の `ERR-BIZ` は `ErrorMessages` に入らない読み）に回す。**読んで書いた見込みで、流して確かめるのは段 2**。見込みどおりなら、A-1 は保存の応答の後の `ExpectRowsAsync`（`#messageArea` の行の確かめ）で落ちる（行が無い）。**受注が書き換わるために落ちるのではない**（B 層がもう止めている）。DB の確かめは通る見込み。
- **A-1 が「どの実装でも通る」にならないこと**：(2) で入力を 3 か所変えるので、止めずに保存する実装なら送料・`ShipCity`・数量が変わって落ちる。(3) で出荷日だけを入れ `RowVersion` を動かさないので、版の確かめ（`ERR-CONFLICT`）では止まらず、出荷日の確かめ（`DEC-ORD-100`）でだけ止まる。
- 範囲：`ERR-CONFLICT`・`ERR-NOTFOUND`・入力の検証エラーの画面の扱いは変えない（既存のケースが見ている）。

## 3. B：`DEC-CMN-17`（E2E。`OrdTfDetailScreenTests` に足す。5 メソッド・5 ケース）

**どのケースも、同じ前提と操作の前段**：

- 前提：顧客 K（`data.NewCustomer('K')`）の受注 22 件（`ids = data.NewOrdersSequence(k, 22, Start2198)`。`ids[21]` が最も新しい＝一覧の 1 行目。明細なし）。削除する受注 `t = ids[21]`。
- 前段（操作の前に確かめる）：(1) `OpenAndSearchAsync(k)`（22 件・2 ページ）。(2) `ClickOrderIdAsync(0)` → 詳細（`#orderId` = `t`）。(3) 削除（`#btnMain1`。確認のダイアログは `dialogs` が自動承認）→ 一覧へ戻る（`#orderList` が見える）。(4) **戻った一覧で、知らせが出ていること**を確かめる：`#messageArea` が「受注 ID `t` を削除しました。」の情報 1 行だけ・`#CustomerID` が K・`#totalCount` が「全 21 件」・`#pageInfo` が「1 / 2 ページ」。（この確かめが無いと、知らせが出ていない前提で通る）

| ケース | 根拠 | 操作 | 期待 |
| --- | --- | --- | --- |
| CL-8 クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない（ケース 3・2 の同名と同じ期待。前段は ケース 2 と同じ：K の受注 2 件〔`NewOrdersSequence(k, 2, …)`〕で、`t = ids[1]`・残る受注 `r = ids[0]`。**この 1 ケースだけ 2 件**。K で検索して 1 行目を削除。一覧の「全 1 件」） | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-103 | 前段（4 のとおり。「全 1 件」）の後、`#btnClear` を押す | **待ち方：先に `#CustomerID` が空に戻る**（K の検索条件が戻った画面から、クリアの応答の画面に替わった印）。その後：5 つの入力が初期（`ExpectInitialInputsAsync`）、一覧が条件なしの 1 ページ目（20 行・`#pageNo` = 1・総件数が「全 1 件」でない・1 行目が `r`）、**`#messageArea` に行が無い**、`#OrderDateFromError`・`#OrderDateToError` が空。DB：`t` の受注は 0 件（削除は済み。読むだけ） |
| B-1 次の操作_削除して戻った一覧で検索すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-102 | 前段の後、`#btnMain1`（検索。条件は K のまま）を押す。**`ReloadedAsync` で包む**（画面が読み直されるまで待つ。表示が操作の前と同じになる操作なので） | 応答の画面：`#CustomerID` が K・`#totalCount` が「全 21 件」・`#pageInfo` が「1 / 2 ページ」・**`#messageArea` に行が無い** |
| B-2 次の操作_削除して戻った一覧でページ移動すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-104 | 前段の後、`#btnPageNext`（次へ）を押す | **先に**：`#pageInfo` が「2 / 2 ページ」・一覧が 1 行で、その受注 ID が `ids[0]`（K の 21 件のうち最も古い＝2 ページ目の 1 件）。その後：`#CustomerID` が K・`#totalCount` が「全 21 件」・**`#messageArea` に行が無い** |
| B-3 次の操作_削除して戻った一覧でページ番号を入力すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-104, DEC-CMN-08 | 前段の後、`#pageNo` に `2` を入れて Enter（`GoPageAsync("2")`） | B-2 と同じ（「2 / 2 ページ」・1 行 `ids[0]`・「全 21 件」・K・**`#messageArea` に行が無い**） |
| B-4 次の操作_削除して戻った一覧で並べ替えると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-105 | 前段の後、受注 ID の見出し（`#sortOrderID`）を押す（現在の並べ替え列は受注日なので、受注 ID の昇順になる） | **先に**：一覧の 1 行目の受注 ID が `ids[0]`（受注 ID の昇順の先頭。操作の前は `ids[20]`）・20 行・`#pageInfo` が「1 / 2 ページ」。その後：`#CustomerID` が K・`#totalCount` が「全 21 件」・**`#messageArea` に行が無い** |

- **範囲**：知らせは削除の完了で代表させる（範囲外に書いたとおり）。ケース 1 には CL-8 が無かったので足す（条件クリアの応答の知らせは、MVC は要求ごとにモデルを作り直すので、今の作りで消えている見込み）。
- **Red の見込み**：**どれも今の作りで最初から通る見込み**（`Back` が `TempData` を読んで消し、POST の応答のモデルは知らせを持たない。26 回目の司令役の見立てと同じ読み。流して確かめるのは段 2）。最初から通るので、段 2 は**壊す確かめ**（6 章）で、各ケースが落ちることを確かめる。
- **どの実装でも通る期待にならないこと**：「知らせが無い」だけでは、操作の応答を待たずに（古い画面で）通りうる。そのため各ケースは、応答の画面に替わったことを先に確かめる（CL-8＝`#CustomerID` が空、B-1＝`ReloadedAsync`、B-2・B-3＝「2 / 2 ページ」、B-4＝先頭の行が変わる）。

## 4. C：テストのコメントに残る仕様の版を消す

期待を変えないので、ケースは作らない。**消す箇所は 21 か所・6 ファイル**（`grep -rc "NorthwindDbSampleSpec@"` で確かめた。ケース 3・2 の分は、それぞれの回）。

| ファイル | 箇所数 | 行（今の行番号） |
| --- | --- | --- |
| `MVC_Sample/MVC_Sample.E2ETests/OrdTfDetailScreenTests.cs` | 2 | 32・1003 |
| `MVC_Sample/MVC_Sample.E2ETests/OrdTfEditScreenTests.cs` | 6 | 16・1139・1311・1665・1743・1957 |
| `MVC_Sample/MVC_Sample.E2ETests/OrdTfReportScreenTests.cs` | 1 | 32 |
| `MVC_Sample/MVC_Sample.E2ETests/OrdTfScreenTests.cs` | 4 | 14・700・1516・1620 |
| `MVC_Sample/MVC_Sample.E2ETests/OrdTfShipScreenTests.cs` | 1 | 35 |
| `Shared/WSServer_sample.Tests/OrdTfBusinessTests.cs` | 7 | 15・1006・1491・3168・4298・4642・5078 |

- 直し方：`（NorthwindDbSampleSpec@xxxxxxx）` の括弧ごと消す（例 `…-tests.md（NorthwindDbSampleSpec@72e156e）の 4 章。` → `…-tests.md の 4 章。`。`OrdTfScreenTests.cs` 1620 は `の 2 章（NorthwindDbSampleSpec@d535620）。` → `の 2 章。`）。ほかの文言・ケースの ID の参照は変えない。
- **確かめ方**：(a) `grep -rn "NorthwindDbSampleSpec@" MVC_Sample/MVC_Sample.E2ETests Shared/WSServer_sample.Tests --include=*.cs` が **0 件**、`grep -rnE "@[0-9a-f]{7}\b"` も 0 件。(b) **期待を確かめる行に差分が出ない**：`git diff -U0 -- <6 ファイル>` の追加・削除の行のうち、`[Test`・`[Basis(`・`Assert.`・`Expect(` を含む行が 0 件（A・B で足したケースの行を除くので、C のコメントの書き換えだけを見るときは、A・B を足す前か、足したファイルの差分から足した部分を除いて確かめる）。(c) ビルドが通る（コメントだけの変更なので、テストの結果は変わらない）。
- B 層のテストは、`OrdTfBusinessTests.cs` のコメントだけを触る。**net48・net10 の両方で全件を流す**（段 4）。

## 5. 仕様の決定（人に上げる）

### D-1：編集の保存が、DB の受注が出荷済のために `ERR-BIZ` で止まったとき、どの画面に何を出すか（A-2）（**決まった：`DEC-ORD-101`＝2. 受注詳細へ戻す**。NorthwindDbSampleSpec@80fc706。決めた者：代行（依頼 074）。以下は上げたときの表。**案 1・3・4 の列は、却下された案の記録として残す**）

- **対象の ID**：`EV-ORD-308`（エラーハンドリングに `ERR-BIZ` を挙げるが、遷移先を決めていない。出力は成功時の `SC-ORD-02` への遷移だけ）、`HLD/Common.md` 7 節の `ERR-BIZ`（「違反内容に応じたメッセージを表示し、処理を行わない」。表示する場所を決めない）、`DEC-ORD-100`（B 層が `ERR-BIZ` で止める。画面での扱いは決めない）。
- **前例**：編集を開くときの出荷済（`EV-ORD-301` 手順 3-2）は「`ERR-BIZ` として `SC-ORD-02` へ戻す」。`DEC-ORD-87`（開いた後の出荷で `ERR-CONFLICT` になる保存）は受注詳細へ戻し、**編集画面に残らないので、出荷済の受注を書き換える 2 回目の保存が起きない**ことを理由にしている。`ERR-VALIDATION` は「入力値を保持したまま画面に留まる」（`HLD/Common.md` 7 節）。`ERR-NOTFOUND` は一覧へ戻る。
- **現状**：今の作りは、編集の画面に留まるが、メッセージを出さない（読んだ見込み）。
- **問い**：画面の操作だけでは起こらない（開いた後の出荷は `RowVersion` が進んで `ERR-CONFLICT` になる）が、細工した要求や、出荷日だけを書き換える他の経路では起こる。起こったとき、保存の応答はどの画面にし、何を出すか。**3 ケースで同じにする**（最初のケース 1 で決める）。

| 選択肢 | 結果（A-1 の期待。DB と共通メッセージ領域の 1 行は全選択肢で同じ） | A-2 の期待（**採用は 2 だけ**。ほかは参考） |
| --- | --- | --- |
| 1. 編集の画面に留まる（入力値を保持し、共通メッセージ領域に `ERR-BIZ` のエラー 1 行を出す） | 利用者は同じ編集画面で、出荷済と知らされる。保存を押すたびに同じエラーになる（キャンセルで出られる）。`ERR-VALIDATION` の「留まる」と揃う。`DEC-ORD-87` が避けた「出荷済の受注を書き換える 2 回目の保存」は、B 層が止めるので起きないが、編集画面に残る | `#orderId` が o・`#CustomerID`（編集の入力）が 1 個・`#ShipCity` の値が `Osaka`（入力を保持）・`#Freight` が `9.25`・`#detailList` が 0 個。`#messageArea` はエラー 1 行 |
| 2. 受注詳細（`SC-ORD-02`）へ戻す（保存した入力は捨て、DB の今の受注を出す。共通メッセージ領域にエラー 1 行） | `EV-ORD-301` 手順 3-2 の出荷済の戻り先と同じで、`DEC-ORD-87` の理由に沿う。入力は失われるが、出荷済で保存できないので保存しても意味が無い。`ERR-CONFLICT` と同時には起きない（`RowVersion` が進んでいれば `ERR-CONFLICT` が先。`DEC-ORD-87`）ので、行は 1 行 | 上の A-2 の期待（`#detailList` が見える・`#orderId` が o・`#CustomerID` が 0 個・エラー 1 行・DB 変更なし） |
| 3. 受注一覧（`SC-ORD-01`）へ戻す | 受注は存在するので、一覧へ戻す理由が薄い（`ERR-NOTFOUND` と同じ扱いになる） | `#orderList` が見える・`#orderId` が 0 個・`#messageArea` はエラー 1 行（保持された一覧状態の一覧） |
| 4. 定めない（遷移先は期待にしない。メッセージが共通メッセージ領域に出て、DB が変わらないことだけを確かめる） | 作りは自由。A-2 を作らない | A-2 を作らない（A-1 だけ） |

- **推奨：2（受注詳細へ戻す）**。理由：(1) 同じ ERR-BIZ・同じ文言の `EV-ORD-301` 手順 3-2 が `SC-ORD-02` へ戻すと決めていて、**出荷済の受注の編集の拒否の戻り先が揃う**。(2) `DEC-ORD-87` が、開いた後の出荷を詳細へ戻す理由（編集画面に残らないので出荷済の受注を書き換える 2 回目の保存が起きない）を決めていて、保存が `ERR-BIZ` で止まる場合にもそのまま当たる。(3) 1 は `ERR-VALIDATION` の「入力を保持して留まる」に寄るが、入力を直しても保存できない（出荷済は入力の誤りでない）ので、留まる意味が無い。(4) 3 は受注が存在するのに一覧へ戻す理由が無い。4 は、26 回目に起こした範囲（遷移先を決める）を果たさない。**推奨と違う案を選んでも、A-1 は変わらない**。
- **決定（`DEC-ORD-101`）**：2。受注詳細（照会）へ戻し、共通メッセージ領域にエラー「出荷済の受注は編集できません。」を 1 行出す。入力は捨て、DB の今の受注を出す。**推奨と同じ**。
- **影響するケース**：A-2（ケース 1・3・2。3 ケースで同じ）。

## 6. 段 2 の確かめ方（Red と壊す確かめ。段 2 で結果をここに書く）

- **A-1**：今の作りで Red（`ExpectRowsAsync` の失敗）になることを確かめる。**期待の順（先に DB、次にメッセージ）で、DB の確かめが通ってからメッセージの確かめで落ちること**を見る（受注が書き換わったために落ちていないことを示す）。DB の確かめで落ちたら、B 層が止めていない（範囲外の不具合）なので止めて報告する。
- **A-2**：A-1 と同じく、DB の確かめが通り、`#messageArea` の `ExpectRowsAsync` で落ちる（行が無い）ことを見る。画面の確かめまでは届かない。
- **B（CL-8・B-1〜B-4）**：今の作りで通る見込み。**実装（`OrdTfController`）を 1 か所ずつ一時的に壊し、各ケースが落ちることを確かめてから戻す**（戻したファイルは更新時刻を今にして流す）。壊し方（案。段 2 で、結果と `But was:` などの落ち方の例を書く）：
  - 共通の準備：戻ったときの知らせを、次の操作の応答にも出す仕掛け（`Back` で読んだ `TempInfo` を、`TempData` に残す〔`Peek` で読む〕か、`Session` に写し、`Display(model)` で `model.InfoMessages` に足す）を入れ、**操作ごとに有効にする行を 1 つだけ切り替える**：(a) `Clear` だけ → CL-8 が落ちる。(b) `Search` だけ → B-1。(c) `Move` の `dir` が `first`・`prev`・`next`・`last` のときだけ → B-2。(d) `Move` の `dir` が `goto` のときだけ → B-3。(e) `Sort` だけ → B-4。(f) 全部 → 5 件とも落ちる。
  - **各ケースが、自分の壊し方でだけ落ち、ほかの操作の壊し方では落ちない**ことを見る（落ちたケースの一覧を書く）。
  - 落ち方が「知らせの行が出ている（`#messageArea` に行がある）」になっていること（別の理由〔画面を待てず `TimeoutException` など〕でないこと）。
- **C**：Red は無い。4 章の確かめ方。

## 7. 期待値の変更に当たるか

- A-1・CL-8・B-1〜B-4（と A-2）の**追加**は当たらない（ケースの追加）。`[Test]`・`[Basis]`・`Assert.`・`Expect(` の行は減らない。
- C は、コメントの行の書き換えだけ（`[Test]`・`[Basis(`・`Assert.`・`Expect(` を含む行に差分が出たら差し戻し）。
- 既存のケース・既存の補助メソッドの期待は変えない。**検出器の判定は司令役が確かめる**。コミットは、A・B の追加なので `Expectation-Change:` は要らない見込み（司令役が判断。`TESTING.md` 4 の 4 とは違い、仕様の追随ではなく追加）。

## 8. 申告（表に書き戻して承認を受けたいこと）

- **B の置き場所**：対象の仕様の「名前（固定）」は B のテストを一覧（`OrdTfScreenTests`）に足すと読めるが、削除の操作の部品が詳細（`OrdTfDetailScreenTests`）にあり、ケース 3・2 の CL-8 も詳細の側にあるので、**詳細に足す**と決めた（実装の決定）。一覧に寄せるべきなら返してほしい。
- **B の件数**：対象の仕様は「4 つ（検索・ページ移動・ページ番号の入力・並べ替え）」と書くので、4 メソッドにした（`TestCase` で 1 メソッドにしない理由：根拠の `[Basis]`〔EV-ORD-102・104・105〕が操作ごとに違う）。ページ移動は「次へ」で代表させた（先頭・前へ・末尾は、同じ `Move` の `dir` の違いだけで、`DEC-CMN-17` の「ページ移動」に当たる）。
- **A-2 の遷移先は、仕様が決めていない**（5 章）。

## 9. 段 2 の結果（実測）

### A（2026-12-09 18:14:44〜18:15:28。`dotnet test --no-build --filter "Name~出荷日だけが入った"`。MSBuild で E2E のプロジェクトを組んだ後）
- **2 ケースとも Red（2 件失敗）**。どちらも、DB の確かめ（`AssertNotWritten`：受注の全列・明細）が**通ってから**`ExpectRowsAsync(#messageArea)` で落ちた：`行の数が違う（期待 1：Error:出荷済の受注は編集できません。／実際 0：[]）`（A-1 は `OrdTfEditScreenTests.cs` 2162 行、A-2 は 2174 行＝メッセージの確かめ。画面の確かめには届かない）。受注が書き換わったために落ちたのではない（B 層が止めている）。
- **注意**：この流しは、外の E2E（`C:\OpenTouryo` の SpRp の BrowserE2E）が動いている間に起動してしまった（起動前の確認で、同じコマンドの中の出力を読む前に流した）。流しは短く（約 45 秒）、DB の件数は前後とも始めの値のまま（受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21）。Red の落ち方は見込みどおりで、重なりの影響は無いとみるが、**司令役の判断を仰ぐ**。以後の流しは、外の E2E が終わるまで起動していない。

### B・C
- **B（CL-8・B-1〜B-4）を今の作りで流した**（18:33:55〜18:34:27。外の E2E は 18:33:37 に終わっていた）：**5 件とも最初から通った**（合格 5・失敗 0）。見込みどおり。
- **B の壊す確かめ**（2026-12-09 18:34:49〜18:38:39。`OrdTfController.cs` に一時の仕掛けを入れ、MSBuild で Web を組み、`Name~削除して戻った一覧` の 5 件を、環境変数 `OT_BREAK` の値ごとに流した）：
  - 仕掛け：`Back` で読んだ削除の完了の知らせを Session（`BreakCarry`）に写し、`Display` が、`OT_BREAK` の値と今のアクション（`RouteData` の `action`。`Move` は `dir` で `goto` とそれ以外を分ける）に当たるとき、その知らせを `model.InfoMessages` に足す。
  - 結果（**どの壊し方も、狙った 1 ケースだけが落ち、ほかの 4 件は通った**）：

| `OT_BREAK` | 壊した箇所 | 落ちたケース | 落ち方の例（全文。受注 ID は流すたびに変わる） |
| --- | --- | --- | --- |
| `clear` | `Clear` の応答にだけ知らせを出す | CL-8（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 88820 を削除しました。]）領域の文字：受注 ID 88820 を削除しました。` |
| `search` | `Search` の応答にだけ | B-1 検索（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 88976 を削除しました。]）領域の文字：受注 ID 88976 を削除しました。` |
| `move` | `Move`（`dir` が `goto` 以外）にだけ | B-2 ページ移動（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 89022 を削除しました。]）領域の文字：受注 ID 89022 を削除しました。` |
| `goto` | `Move` の `dir` が `goto` のときだけ | B-3 ページ番号の入力（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 89134 を削除しました。]）領域の文字：受注 ID 89134 を削除しました。` |
| `sort` | `Sort` の応答にだけ | B-4 並べ替え（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 89268 を削除しました。]）領域の文字：受注 ID 89268 を削除しました。` |
| `all` | 全部 | 5 件とも | 前段（操作の前）の確かめで落ちた。`Back` も同じ `Display` を通るので、戻った直後の一覧に知らせが 2 行出た（例 CL-8）：`行の数が違う（期待 1：Info:受注 ID 89270 を削除しました。／実際 2：[(text-info) 受注 ID 89270 を削除しました。 \| (text-info) 受注 ID 89270 を削除しました。]）領域の文字：受注…`（メッセージの末尾は取っていない）。操作の後の確かめには届いていない。操作ごとの 5 行が各ケースの確かめを示す |

  - どの落ち方も「知らせの行が出ている」（`TimeoutException` などではない）。操作の応答の画面に替わった印（`#CustomerID` が空・「2 / 2 ページ」・先頭の行・`ReloadedAsync`）を待った後の確かめで落ちた。
  - **戻した後**：`OrdTfController.cs` を元の写しに戻し、更新時刻を今にして Web を組み直した。`git status` に `OrdTfController.cs` は出ない（一時の変更は残っていない）。B を流し直して **5 件とも通った**（18:38:53〜18:39:30）。
  - DB の件数：流す前後・壊す確かめの後とも、始めの値のまま（受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21）。
- C：`grep -rn "NorthwindDbSampleSpec@"`（`MVC_Sample/MVC_Sample.E2ETests`・`Shared/WSServer_sample.Tests` の `.cs`）が 0 件、`grep -rnE "@[0-9a-f]{7}\b"` も 0 件。B 層のテスト（`MVC_Sample.Tests`。`OrdTfBusinessTests.cs` を含む）は net48（MSBuild）・net10（`dotnet build`）とも 0 エラーで組めた（18:16。全件の流しは段 4）。
