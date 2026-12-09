# テスト仕様：受注管理の後の回の候補を片付ける・ケース 3 OrdTfTidy（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@80fc706（ブランチ proxy/ord-management。読み取りだけ）。起こしたのは `HLD/Common.md` 4 節（メッセージ表示）・7 節の `ERR-BIZ`、`LLD/EventSpec/Orders.md` の `EV-ORD-308`・`EV-ORD-301`（手順 3-2）・`EV-ORD-102`〜`EV-ORD-105`・`EV-ORD-203`・`EV-ORD-206`、`LLD/Decisions/Orders.md` の `DEC-ORD-100`・`DEC-ORD-101`・`DEC-ORD-87`・`DEC-ORD-22`、`LLD/Decisions/Common.md` の `DEC-CMN-08`・`DEC-CMN-17`。本文と決定記録を合わせて読んだ。食い違いは見つけていない。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」「WebForms」・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfTidy](./test3-testfirst-OrdTfTidy.md)（A・B・C をこのケースで。**C の B 層のテストはケース 1 で済み**、このケースは WebForms_Sample の E2E のコメントだけ）。決定のレポート：`test3-testfirst-OrdTfTidy-decisions.md`（司令役が書く）。
ケース 1 のテスト仕様：[OrdTfTidy（ケース 1）](./test3-testfirst-OrdTfTidy-mvc-tests.md)（**この文書はその Web Forms 版**。ケース 1 の段 1〜4 で決まったこと・レビューで直したことを当てた。**要素の ID・画面の移り方・既存の補助は、WebForms_Sample の E2E と画面〔`OrdTfEdit.aspx`・`OrdTfDetail.aspx`・`OrdTf.aspx` とコードビハインド〕で確かめて書いた**。写したところは、この文書の表と 1 件ずつ突き合わせた）。
前の回のテスト仕様：[OrdTfComplete（ケース 3）](./test3-testfirst-OrdTfComplete-webforms-tests.md)（CL-8。作成済み）・[編集（ケース 3）](./test3-testfirst-OrdTfEditCase13-webforms-tests.md)・[詳細（ケース 3）](./test3-testfirst-OrdTfDetailCase13-webforms-tests.md)。

対象：
- A：編集の保存で、DB の受注が出荷済のとき（`DEC-ORD-100`）の `ERR-BIZ` を画面に出す（E2E。`OrdTfEditScreenTests`）。遷移先は `DEC-ORD-101`（受注詳細へ戻し、エラーを 1 行出す）。
- B：`DEC-CMN-17`（戻ったときの知らせは、一覧での次の操作の後に消す）のテストの抜け（E2E。`OrdTfDetailScreenTests`）。**条件クリアの CL-8 は作成済み**（OrdTfComplete。`OrdTfDetailScreenTests.cs`。変えない）。足すのは、検索・ページ移動・ページ番号の入力・並べ替えの 4 ケース。
- C：テストのコメントに残る仕様の版を消す（コメントだけ。E2E 5 ファイル）。

範囲外：ケース 1・2、B 層の `DEC-ORD-100` の作り（26 回目に作った）・B 層のテスト（`Shared/WSServer_sample.Tests`。ケース 1 で C が済み。**B 層のテストは既存の `MVC_Sample.Tests`〔net48〕で流す**）、一覧の知らせのほかの種類の次の操作ごとのテスト（B は削除の完了で代表させる）、テスト仕様・決定のレポート・計画（`docs/`）の版の記述、`footerScreen.master`・共通の JS・CSS、Windows Forms。ほかに直したい所を見つけたら、直さずに決定のレポートに書く。

> **この回の根拠の ID**：A は `DEC-ORD-101`（保存が `ERR-BIZ` で止まったとき、受注詳細〔`SC-ORD-02`〕へ戻し、共通メッセージ領域にエラー「出荷済の受注は編集できません。」を 1 行出す。入力は捨て、DB の今の受注を出す）、`DEC-ORD-100`、`EV-ORD-308`（エラーハンドリングの `ERR-BIZ`）、`EV-ORD-301`（手順 3-2。同じ ERR-BIZ の戻り先）、`DEC-ORD-87`（前例）、`ERR-BIZ`（`HLD/Common.md` 7 節）、`ORD-T4`、共通仕様 4 節（メッセージ表示：画面上部の共通メッセージ領域に、情報／警告／エラーを区別して表示する）、規約「画面共通」。B は `DEC-CMN-17`、`DEC-ORD-22`（削除の完了は情報）、`EV-ORD-203`（手順 6）、`EV-ORD-206`、`EV-ORD-102`（検索）・`EV-ORD-104`（ページ移動。ページ番号の入力は `DEC-CMN-08`）・`EV-ORD-105`（並べ替え）。C は `TESTING.md` 37 行（版はテスト仕様の先頭にだけ書き、テストのコードのコメントには書かない）。
> **決まっていること（テストの前提）**：
> - `DEC-ORD-100`：保存のトランザクションの中で DB の `Orders.ShippedDate` を確かめ、NULL でなければ `ERR-BIZ`「出荷済の受注は編集できません。」で止め、受注・明細を何も更新しない。**画面の活性や画面が送る値は根拠にしない**。出荷日が入るのは編集を開いた後。このとき `RowVersion` は進まない場合（出荷日だけが書き換わる場合）があり、B 層は `ERR-BIZ` で止める。出荷の確定の操作は `RowVersion` を進めるので、その流れは `ERR-CONFLICT`（`DEC-ORD-87`）で、既存の E2E が見ている。
> - `DEC-ORD-101`：上のとおり（遷移先は受注詳細。ケース 1・2 と同じ）。
> - `DEC-CMN-17`：一覧へ戻ったときに出ている知らせ（削除の完了など）は、一覧での次の操作（検索・条件クリア・ページ移動・ページ番号の入力・並べ替え）の応答では共通メッセージ領域に出さない（出すのは、その操作の結果に当たる知らせ〔検証の違反・0 件の知らせ〕だけ）。
> - `DEC-ORD-22`：削除の完了「受注 ID nnn を削除しました。」は情報の行。

## 0. 進め方の前提

- 作るのは、**E2E の追加**（A・B）と、**コメントの書き換え**（C）だけ。この段（段 1）ではテストのコードも実装も書かない。
- 補助メソッド（`Loc`・`Rows`・`Cell`・`ClickAsync`・`SelectAsync`・`OpenAndSearchAsync`・`ClickOrderIdAsync`・`ExpectListAsync`・`ExpectPageAsync`・`AskDeleteAsync`・`ExpectConfirmMessageAsync`・`AnswerAsync`・`Long`・`TestData`・`ExpectRowsAsync`・`ExpectNoRowsAsync`・`InfoRow`・`ErrorRow`）は既存を使う。
- 画面の起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）は、前の回のとおり。E2E は逐次。
- **テストのデータは、テストが自分で作って消す**（`TestData` と `CleanUp`。A の出荷日の書き換えも、テストが作った受注に限る）。既存の行は書き換えない。件数は流す前後に `scripts/db-counts.ps1` で確かめる。
- **この段の確かめ**（2026-12-09 に、読むだけで行った）：`scripts/db-counts.ps1` の値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（最大 ID 11077）で、始めの値どおり。**テストは流していない**。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgShipped` =「出荷済の受注は編集できません。」（`DEC-ORD-100`。**編集の E2E の `MsgShipped` は同じ文言。詳細の E2E の `MsgShipped`〔「出荷済の受注は削除できません。」〕とは別**。`MsgShippedFromDetail`「…出荷を取り消してから編集してください。」でもない）、削除の完了 =「受注 ID nnn を削除しました。」。

## 1. 作りの決まり（実装の決定。振る舞いは変えない）

| 対象 | 決め |
| --- | --- |
| A のケースの置き場所 | `WebForms_Sample.E2ETests/OrdTfEditScreenTests.cs` の、出荷確定のケース（`保存_出荷確定の後の保存は…`・`保存_編集中に出荷確定された後の保存は受注を書き換えない`）の直後。既存の部品（`NewCtx`・`NewEditOrder`・`OpenEditAsync`・`SetAsync`・`LineSetAsync`・`ClickSaveAndWaitPostAsync`・`ExpectRowsAsync`・`Long`）を使う |
| A の出荷日の書き換え | `TestData.SetShippedDate(o, DateTime.Today)`（既存。`RowVersion` を変えない）。**`TestData.ShipOrder` は使わない**（`RowVersion` が進み、`ERR-CONFLICT` の流れになる。既存の 2 ケースが見ている） |
| A の編集の操作（Web Forms の作り） | **`#Freight` の確定と明細の `.line-quantity` の確定はポストバックする**（`SetAsync("#Freight", …)`・`LineSetAsync` が `PostbackAsync` で待つ）。`#ShipCity` はしない。**出荷日の書き換えは、ポストバックを伴う編集の後**にする（編集の後・保存の前）。これらのポストバックは DB の出荷日を見ない前提（編集の画面の再描画は、送った値を ViewState から描く）。保存は `ClickSaveAndWaitPostAsync`（`OrdTfEdit.aspx` への POST の応答を待つ。302 でよい） |
| B のケースの置き場所 | `OrdTfDetailScreenTests.cs`（削除の操作〔`AskDeleteAsync`・`ExpectConfirmMessageAsync`・`AnswerAsync`〕がある。作成済みの CL-8 もここ）。足す補助：`SortAsync(key)`（`ClickAsync("#sort" + key)`。見出しのリンクは見えない送信元 `btnSortGo` を押し、ポストバックの完了まで待つ）・`GoPageAsync(text)`・`ReloadedAsync(action)`（`OrdTfScreenTests` の同名と同じ作り）・`DeleteFirstAndBackAsync(n, onCustomer)`（下記の前段） |
| B の待ち方 | 「知らせが無い」の確かめは、**操作の応答の画面に替わったことを先に確かめてから**行う（戻った一覧の知らせは操作の前から出ているので、新しい画面を待たずに不在を確かめると、古い画面を見て通る）。検索は `ReloadedAsync`（画面が読み直されるまで待つ。`ClickAsync` は POST の応答と読み込みを待つ）、ページ移動・並べ替えは操作の結果が見える表示（`#pageInfo`・先頭の行）を `Expect` で待つ。ページ番号の入力（`GoPageAsync`）は待たないので、結果の表示を `Expect` で待つ |
| C | コメントの `（NorthwindDbSampleSpec@xxxxxxx）` の形だけを消す。**括弧と一緒に前後の空白を消さない**（`…-tests.md（…）の 4 章` → `…-tests.md の 4 章`。`.mdの` にしない）。仕様のファイル名・節・ケースの ID は残す。**更新履歴の欄がある 3 ファイル（Detail・Report・Ship）だけに 1 行足し、欄の無いファイル（Edit・Screen）には見出しを作らない** |

## 2. A：出荷済の受注の編集の保存の `ERR-BIZ`（E2E。`OrdTfEditScreenTests` に足す。2 メソッド・2 ケース）

遷移先は `DEC-ORD-101` で決まっているので、A-1・A-2 を作る。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| A-1 保存_開いた後に出荷日だけが入った受注の保存は出荷済のエラーを出し受注と明細を書き換えない（メソッド名：`保存_開いた後に出荷日だけが入った受注の保存は出荷済のエラーを出し受注と明細を書き換えない`） | DEC-ORD-100, EV-ORD-308（エラーハンドリングの ERR-BIZ）, ERR-BIZ, ORD-T4, 共通仕様 4 節（メッセージ表示：画面上部の共通メッセージ領域に、情報／警告／エラーを区別して表示する）, 規約：画面共通（エラーは共通メッセージ領域に種類を区別して出す） | 未出荷の受注 o（`NewEditOrder`：顧客 K・送料 5.00・`ShipCity` = `Chuo`・`RowVersion` 1）。明細 2 行：P1（10.00・数量 1・割引 0）と P2（20.00・数量 2・割引 0） | (1) `OpenEditAsync(o)` で編集を開く（`#orderId` が o の文字になるのを待つ）。(2) **前と違う値に変える**：`#ShipCity` を `Osaka`、`#Freight` を `9.25`（ポストバックする）、P1 の行（0 行目。商品名の昇順で P1 が先）の `.line-quantity` を `3`（ポストバックする）。(3) `TestData.SetShippedDate(o, DateTime.Today)`（他の利用者が出荷日だけを入れた状態。`RowVersion` は 1 のまま）。(4) **写しを取る**：`TestData.GetOrder(o)`・`GetDetails(o)`（出荷日を入れた後）。**保存の前に、写しが状況どおりであることを Assert する**（状況を作れたことの確かめ）：`ShippedDate` が今日・`RowVersion` が 1・`ShipCity` が `Chuo`・送料が 5.00・明細が P1（数量 1）と P2（数量 2）。(5) 保存（`ClickSaveAndWaitPostAsync`） | **期待の順：保存の POST の応答の後に、先に DB を確かめ（受注の全列・明細を (4) の写しと比べる）、次に `#messageArea` の行を確かめる**（メッセージを先にすると、Red でそこで止まり、受注が書き換わったために落ちていないことを示せない）。`#messageArea` は「出荷済の受注は編集できません。」のエラーの行 1 行だけ（`ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped))`。種類はエラー。`ERR-CONFLICT` の行・情報の行・ほかの行が無い）。**DB は (4) の写し（出荷日を入れた後）のまま**（応答の後に読む）：受注の全列が (4) の写しと同じ（`ShipCity` = `Chuo`・送料 5.00・出荷日 = 今日〔`NULL` にならない〕・**`RowVersion` = 1**）、明細は P1（数量 1）・P2（数量 2）の 2 行だけで各行の単価・数量・割引・`RowVersion` が写しと同じ |
| A-2 保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻る（メソッド名：`保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻りERR_BIZを出す`） | DEC-ORD-101, DEC-ORD-100, EV-ORD-301（手順 3-2。同じ ERR-BIZ の戻り先）, DEC-ORD-87（前例）, ORD-T4, ERR-BIZ, 共通仕様 4 節（メッセージ表示） | A-1 と同じ | A-1 と同じ | **期待の順は A-1 と同じ（先に DB、次に `#messageArea`、最後に画面）**。DB と `#messageArea`（エラー 1 行だけ）は A-1 と同じ。画面：保存の応答の後、**受注詳細（照会。`OrdTfDetail.aspx`）が出る**：`#detailList` が見える（`Long`。画面の移動の後なので待ちは長い）・`#orderId` が o の文字・**`#CustomerID` が 0 個**（編集の入力が無い）。**入力を捨て、DB の今の受注を出す**（`DEC-ORD-101`）：`#shipCity` が `Chuo`（保存で送った `Osaka` でない）・`#freight` が `5.00`（送った `9.25` でない）・`#shippedDate` が今日の `yyyy/MM/dd`（(3) で DB に入れた値。詳細が DB を読み直している確かめ。詳細の `#shippedDate` の書式は `yyyy/MM/dd`）・`#detailList tbody tr` が 2 行 |

- **Red の見込み（段 2 で確かめる）**：今の `OrdTfEdit.aspx.cs` の `UOC_footerScreen_btnMain1_Click` は、`ERR-CONFLICT`・`ERR-NOTFOUND` 以外のエラーを入力の検証エラーの扱い（編集の画面に留まり、`rv.ErrorMessages` の行を出す。業務例外の `ERR-BIZ` は `ErrorMessages` に入らない読み）に回す。**読んで書いた見込みで、流して確かめるのは段 2**。見込みどおりなら、A-1 は保存の応答の後の `ExpectRowsAsync`（`#messageArea` の行の確かめ）で落ちる（行が無い）。**受注が書き換わるために落ちるのではない**（B 層がもう止めている）。DB の確かめは通る見込み。
- **A-2**：A-1 と同じく、DB の確かめが通り、`#messageArea` の `ExpectRowsAsync` で落ちる（行が無い）ことを見る。画面の確かめまでは届かない。
- **A-1 が「どの実装でも通る」にならないこと**：(2) で入力を 3 か所変えるので、止めずに保存する実装なら送料・`ShipCity`・数量が変わって落ちる。(3) で出荷日だけを入れ `RowVersion` を動かさないので、版の確かめ（`ERR-CONFLICT`）では止まらず、出荷日の確かめ（`DEC-ORD-100`）でだけ止まる。
- 範囲：`ERR-CONFLICT`・`ERR-NOTFOUND`・入力の検証エラーの画面の扱いは変えない（既存のケースが見ている）。

## 3. B：`DEC-CMN-17`（E2E。`OrdTfDetailScreenTests` に足す。4 メソッド・4 ケース）

**条件クリアの CL-8 は作成済み**（OrdTfComplete。`クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない`。変えない）。

**どのケースも、同じ前提と操作の前段**（補助 `DeleteFirstAndBackAsync(22, …)`）：

- 前提：顧客 K（`data.NewCustomer('K')`）の受注 22 件（`ids = data.NewOrdersSequence(k, 22, Start2198)`。`ids[21]` が最も新しい＝一覧の 1 行目。明細なし）。削除する受注 `t = ids[21]`。
- 前段（操作の前に確かめる）：(1) `OpenAndSearchAsync(k)`（22 件・2 ページ）。(2) `ClickOrderIdAsync(0)` → 詳細（`#orderId` = `t`）。(3) 削除：`AskDeleteAsync()` → `ExpectConfirmMessageAsync(t)` → `AnswerAsync(true)`（OpenTouryo の擬似ダイアログ。window.confirm でない）→ 一覧へ戻る（`#orderList` が見える。`Long`）。(4) **戻った一覧で、知らせが出ていること**を確かめる：`#messageArea` が「受注 ID `t` を削除しました。」の情報 1 行だけ・`#CustomerID` が K・`#totalCount` が「全 21 件」・`#pageInfo` が「1 / 2 ページ」。（この確かめが無いと、知らせが出ていない前提で通る）

| ケース | 根拠 | 操作 | 期待 |
| --- | --- | --- | --- |
| B-1 次の操作_削除して戻った一覧で検索すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-102 | 前段の後、`#btnMain1`（検索。条件は K のまま）を押す。**`ReloadedAsync` で包む**（画面が読み直されるまで待つ。表示が操作の前と同じになる操作なので） | 応答の画面：`#CustomerID` が K・`#totalCount` が「全 21 件」・`#pageInfo` が「1 / 2 ページ」・**`#messageArea` に行が無い** |
| B-2 次の操作_削除して戻った一覧でページ移動すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-104 | 前段の後、`#btnPageNext`（次へ）を押す（`ClickAsync`） | **先に**：`#pageInfo` が「2 / 2 ページ」・一覧が 1 行で、その受注 ID が `ids[0]`（K の 21 件のうち最も古い＝2 ページ目の 1 件）。その後：`#CustomerID` が K・`#totalCount` が「全 21 件」・**`#messageArea` に行が無い** |
| B-3 次の操作_削除して戻った一覧でページ番号を入力すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-104, DEC-CMN-08 | 前段の後、`#pageNo` に `2` を入れて Enter（`GoPageAsync("2")`） | B-2 と同じ（「2 / 2 ページ」・1 行 `ids[0]`・「全 21 件」・K・**`#messageArea` に行が無い**） |
| B-4 次の操作_削除して戻った一覧で並べ替えると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-105 | 前段の後、受注 ID の見出し（`#sortOrderID`。見出しのリンク）を押す（`SortAsync("OrderID")`。現在の並べ替え列は受注日なので、受注 ID の昇順になる） | **先に**：一覧の 1 行目の受注 ID が `ids[0]`（受注 ID の昇順の先頭。操作の前は `ids[20]`）・20 行・`#pageInfo` が「1 / 2 ページ」。その後：`#CustomerID` が K・`#totalCount` が「全 21 件」・**`#messageArea` に行が無い** |

- **Web Forms の作り**：戻ったときの知らせは `#messageArea` の `InnerHtml` が ViewState で持ち越される（`ClearMessages` を呼ばないと残る。OrdTfComplete の CL-8 で確かめた作り）。読んだところ、`OrdTf.aspx.cs` の検索（`UOC_footerScreen_btnMain1_Click`）・並べ替え（`UOC_btnSortGo_Click`）・ページ移動（`MovePage`）はすべて先頭で `ClearMessages()` を呼ぶ。
- **Red の見込み**：**どれも今の作りで最初から通る見込み**（上のとおり。流して確かめるのは段 2）。最初から通るので、段 2 は**壊す確かめ**（6 章）で、各ケースが落ちることを確かめる。
- **どの実装でも通る期待にならないこと**：「知らせが無い」だけでは、操作の応答を待たずに（古い画面で）通りうる。そのため各ケースは、応答の画面に替わったことを先に確かめる（B-1＝`ReloadedAsync`、B-2・B-3＝「2 / 2 ページ」、B-4＝先頭の行が変わる）。前段で「1 / 2 ページ」を確かめるので、B-2・B-3 の印が古い画面で当たらない。

## 4. C：テストのコメントに残る仕様の版を消す

期待を変えないので、ケースは作らない。**消す箇所は 13 か所・5 ファイル**（`grep -c "NorthwindDbSampleSpec@"` で確かめた。ケース 1 の B 層の分は済み）。

| ファイル | 箇所数 | 行（今の行番号） |
| --- | --- | --- |
| `WebForms_Sample/WebForms_Sample.E2ETests/OrdTfDetailScreenTests.cs` | 3 | 33・978・1080 |
| `WebForms_Sample/WebForms_Sample.E2ETests/OrdTfEditScreenTests.cs` | 5 | 16・1212・1566・1641・1855 |
| `WebForms_Sample/WebForms_Sample.E2ETests/OrdTfReportScreenTests.cs` | 1 | 32 |
| `WebForms_Sample/WebForms_Sample.E2ETests/OrdTfScreenTests.cs` | 3 | 14・695・1511 |
| `WebForms_Sample/WebForms_Sample.E2ETests/OrdTfShipScreenTests.cs` | 1 | 35 |

- 直し方：`（NorthwindDbSampleSpec@xxxxxxx）` の括弧ごと消す。**前の空白を残す**（`…-tests.md（NorthwindDbSampleSpec@0b7e58a）の 4 章。` → `…-tests.md の 4 章。`。消した後に `.mdの` になった箇所は `.md の` に直す）。ほかの文言・ケースの ID の参照は変えない。
- **確かめ方**：(a) `grep -rn "NorthwindDbSampleSpec@" WebForms_Sample/WebForms_Sample.E2ETests --include=*.cs` が **0 件**、`grep -rnE "@[0-9a-f]{7}\b"` も 0 件、`grep -rn "\.mdの"` も 0 件。(b) **期待を確かめる行に差分が出ない**：`git diff -U0 -- <5 ファイル>` の**削除された行**のうち、`[Test`・`[Basis(`・`Assert.`・`Expect(` を含む行が 0 件（A・B で足した行は追加なので、削除の行だけを見る）。(c) E2E のプロジェクトが組める（コメントだけの変更なので、テストの結果は変わらない）。

## 5. 仕様の決定（人に上げる）

**なし**。A の遷移先は `DEC-ORD-101` で決まっている（ケース 1 の決定。3 ケースで同じ）。仕様が決めていない期待は見つけていない。

## 6. 段 2 の確かめ方（Red と壊す確かめ。段 2 で結果をここに書く）

- **A-1**：今の作りで Red（`ExpectRowsAsync` の失敗）になることを確かめる。**期待の順（先に DB、次にメッセージ）で、DB の確かめが通ってからメッセージの確かめで落ちること**を見る（受注が書き換わったために落ちていないことを示す）。DB の確かめで落ちたら、B 層が止めていない（範囲外の不具合）なので止めて報告する。落ち方の実際の値を書く。
- **A-2**：上のとおり（`#messageArea` の `ExpectRowsAsync` で落ちる。画面の確かめまでは届かない）。
- **B（B-1〜B-4）**：今の作りで通る見込み。**実装（`OrdTf.aspx.cs`）を 1 か所ずつ一時的に壊し、各ケースが落ちることを確かめてから戻す**（戻したファイルは更新時刻を今にして流す。Web Forms は `.aspx.cs` を MSBuild で組み直す）。壊し方（案。段 2 で、結果と `But was:` などの落ち方の例〔全文〕を書く）：`ClearMessages()` の呼び出しを、操作ごとに 1 つずつ外す（ケース 3 は、戻ったときの知らせが ViewState で持ち越されるので、外すだけで知らせが残る）：(a) 検索（`UOC_footerScreen_btnMain1_Click`）の先頭 → B-1。(b) 並べ替え（`UOC_btnSortGo_Click`）の先頭 → B-4。(c) ページ移動（`MovePage(int target, bool fromInput)` の `ClearMessages()`。347 行）：`fromInput` が false のとき（先頭・前・次・末尾のボタン）だけ外す → B-2。(d) `fromInput` が true のとき（`btnPageGo`＝ページ番号の入力）だけ外す → B-3。（読んだところ、`MovePage` は 1 つで `fromInput` の引数を持つので、2 つに分けられる。分けられない形なら、1 つの壊し方で 2 件が落ちることを記録する）
  - **各ケースが、自分の壊し方でだけ落ち、ほかの操作の壊し方では落ちない**ことを見る（落ちたケースの一覧を書く）。
  - 落ち方が「知らせの行が出ている（`#messageArea` に行がある）」になっていること（別の理由〔画面を待てず `TimeoutException` など〕でないこと）。
  - 壊す確かめでも、**前段（操作の前）の確かめは通る**ことを見る（壊し方が前段に効いていない）。
- **C**：Red は無い。4 章の確かめ方。

## 7. 期待値の変更に当たるか

- A-1・A-2・B-1〜B-4 の**追加**は当たらない（ケースの追加）。`[Test]`・`[Basis]`・`Assert.`・`Expect(` の行は減らない。
- C は、コメントの行の書き換えだけ（`[Test`・`[Basis(`・`Assert.`・`Expect(` を含む行に差分が出たら差し戻し）。
- 既存のケース・既存の補助メソッドの期待は変えない。**検出器の判定は司令役が確かめる**。コミットは、A・B の追加なので `Expectation-Change:` は要らない見込み（司令役が判断）。

## 8. 申告（表に書き戻して承認を受けたいこと）

- **B の置き場所**：削除の操作の部品が詳細（`OrdTfDetailScreenTests`）にあり、作成済みの CL-8 も詳細の側にあるので、**詳細に足す**（ケース 1 と同じ。決定のレポートに記録済み）。
- **B の件数**：4 メソッド（根拠の `[Basis]` が操作ごとに違う）。ページ移動は「次へ」で代表させた。
- **A の編集の操作でポストバックが走る**（`#Freight`・`.line-quantity`）：ケース 1（MVC）にない作りの違い。出荷日の書き換えは、これらのポストバックの後にする（1 章）。書き換えの後にポストバックを足す必要が出たら、段 2 で申告する。
- **壊す確かめの B-2・B-3 の分け方**（6 章）：`MovePage` の `fromInput` で分ける。段 2 で、実際の形で分けられるかを確かめる。

## 9. 段 2 の結果（実測）

### A（2026-12-09 19:34:07〜19:34:50。MSBuild で E2E のプロジェクトを組んだ後、`dotnet test --no-build --filter "Name~出荷日だけが入った"`）
- **2 ケースとも Red（失敗 2・合格 0）**。どちらも、DB の確かめ（`AssertNotWritten`：受注の全列・明細）が**通ってから**`ExpectRowsAsync(#messageArea)` で落ちた：`行の数が違う（期待 1：Error:出荷済の受注は編集できません。／実際 0：[]）領域の文字：`（`OrdTfEditScreenTests.cs` の A-1 は 2058 行、A-2 は 2070 行＝メッセージの確かめ。A-2 は画面の確かめに届かない）。受注が書き換わったために落ちたのではない（B 層が止めている）。
- 保存の前の状況の Assert（出荷日が今日・`RowVersion` が 1・`Chuo`・5.00・明細 2 行）は通った（`#Freight`・`.line-quantity` のポストバックの後に出荷日を入れる順で、状況を作れた）。

### B（CL-8 と B-1〜B-4）
- **今の作りで流した**（19:35:01〜19:35:40）：**5 件とも最初から通った**（合格 5・失敗 0。CL-8 は作成済みのケース）。
- **壊す確かめ**（19:35:52〜19:39:00。`OrdTf.aspx.cs` の `ClearMessages()` を、環境変数 `OT_BREAK` の値で外す一時の仕掛けに替え、Web を MSBuild で組み、`Name~削除して戻った一覧` の 5 件を値ごとに流した）。**どの壊し方も、狙った 1 ケースだけが落ち、ほかの 4 件（CL-8 を含む）は通った**：

| `OT_BREAK` | 壊した箇所 | 落ちたケース | 落ち方の例（全文。受注 ID は流すたびに変わる） |
| --- | --- | --- | --- |
| `search` | 検索（`UOC_footerScreen_btnMain1_Click`）の先頭の `ClearMessages()` | B-1 検索（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 101774 を削除しました。]）領域の文字：受注 ID 101774 を削除しました。` |
| `sort` | 並べ替え（`UOC_btnSortGo_Click`）の先頭の `ClearMessages()` | B-4 並べ替え（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 101886 を削除しました。]）領域の文字：受注 ID 101886 を削除しました。` |
| `move` | `MovePage` の `ClearMessages()` を `fromInput` が false のときだけ外す | B-2 ページ移動（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 101910 を削除しました。]）領域の文字：受注 ID 101910 を削除しました。` |
| `goto` | `MovePage` の `ClearMessages()` を `fromInput` が true のときだけ外す | B-3 ページ番号の入力（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 102022 を削除しました。]）領域の文字：受注 ID 102022 を削除しました。` |

  - どの落ち方も「知らせの行が出ている」（`TimeoutException` などではない）。前段（操作の前）の確かめは通った。`MovePage` は `fromInput` で B-2 と B-3 に分けられた（計画どおり）。
  - **戻した後**：`OrdTf.aspx.cs` を元の写しに戻し、更新時刻を今にして Web を組み直した。`git status` に `OrdTf.aspx.cs` は出ない（一時の変更は残っていない）。A・B を流し直した（19:39:16〜19:40:20）：**B の 5 件は通り、A の 2 件は Red のまま**。
  - DB の件数：流す前後・壊す確かめの後とも始めの値のまま（受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21）。

### C
- `grep -rn "NorthwindDbSampleSpec@\|\.mdの" WebForms_Sample/WebForms_Sample.E2ETests --include=*.cs` が 0 件、`@[0-9a-f]{7}` も 0 件。`git diff -U0` の削除行に `[Test`・`[Basis(`・`Assert.`・`Expect(` を含む行は 0 件。E2E のプロジェクトは 0 エラーで組めた。更新履歴は Detail・Report・Ship だけに 1 行足した。

