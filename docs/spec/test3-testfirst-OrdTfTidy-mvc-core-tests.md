# テスト仕様：受注管理の後の回の候補を片付ける・ケース 2 OrdTfTidy（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@80fc706（ブランチ proxy/ord-management。読み取りだけ）。起こしたのは `HLD/Common.md` 4 節（メッセージ表示）・7 節の `ERR-BIZ`、`LLD/EventSpec/Orders.md` の `EV-ORD-308`・`EV-ORD-301`（手順 3-2）・`EV-ORD-102`〜`EV-ORD-105`・`EV-ORD-203`・`EV-ORD-206`、`LLD/Decisions/Orders.md` の `DEC-ORD-100`・`DEC-ORD-101`・`DEC-ORD-87`・`DEC-ORD-22`、`LLD/Decisions/Common.md` の `DEC-CMN-08`・`DEC-CMN-17`。本文と決定記録を合わせて読んだ（2026-12-09 に、仕様のリポジトリの `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md`・`HLD/Common.md`・`LLD/EventSpec/Orders.md` の該当の節を読み直した）。食い違いは見つけていない。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」「MVC」・[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfTidy](./test3-testfirst-OrdTfTidy.md)（A・B・C をこのケースで。**C の B 層のテストはケース 1 で済み**、このケースは MVC_Sample_Core の E2E のコメントだけ）。決定のレポート：`test3-testfirst-OrdTfTidy-decisions.md`（司令役が書く）。
ケース 1・3 のテスト仕様：[OrdTfTidy（ケース 1）](./test3-testfirst-OrdTfTidy-mvc-tests.md)・[OrdTfTidy（ケース 3）](./test3-testfirst-OrdTfTidy-webforms-tests.md)（**この文書は、作りが同じ MVC のケース 1 に当てはめたもの**。ケース 1・3 の段 1〜4 で決まったこと・レビューで直したことを当てた：A-1・A-2 の手順と期待の順、B は詳細の E2E のクラスに置き前段で知らせ・顧客・総件数・「1 / 2 ページ」を確かめる、C は前の空白を残し更新履歴は欄のあるファイルだけ）。**要素の ID・画面の移り方・既存の補助は、MVC_Sample_Core の E2E と画面〔`Views\OrdTf\Index.cshtml`・`Detail.cshtml`・`Edit.cshtml` と `Controllers\OrdTfController.cs`〕で確かめて書いた**。写したところは、この文書の表と 1 件ずつ突き合わせた（突き合わせて変えた点は 8 章に書いた）。
前の回のテスト仕様：[OrdTfComplete（ケース 2）](./test3-testfirst-OrdTfComplete-mvc-core-tests.md)（CL-8。作成済み。`OrdTfDetailScreenTests.cs` の `クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない`）・[詳細（ケース 2）](./test3-testfirst-OrdTfDetail-mvc-core-tests.md)・[編集（ケース 2）](./test3-testfirst-OrdTfEdit-mvc-core-tests.md)・[編集の追加（ケース 2）](./test3-testfirst-OrdTfEditFollowup-mvc-core-tests.md)。

対象：
- A：編集の保存で、DB の受注が出荷済のとき（`DEC-ORD-100`）の `ERR-BIZ` を画面に出す（E2E。`OrdTfEditScreenTests`）。遷移先は `DEC-ORD-101`（受注詳細へ戻し、エラーを 1 行出す）。
- B：`DEC-CMN-17`（戻ったときの知らせは、一覧での次の操作の後に消す）のテストの抜け（E2E。`OrdTfDetailScreenTests`）。**条件クリアの CL-8 は作成済み**（OrdTfComplete。`OrdTfDetailScreenTests.cs`。変えない・足さない）。足すのは、検索・ページ移動・ページ番号の入力・並べ替えの 4 ケース。
- C：テストのコメントに残る仕様の版を消す（コメントだけ。E2E 5 ファイル）。

範囲外：ケース 1・3、B 層の `DEC-ORD-100` の作り（26 回目に作った）・B 層のテスト（`Shared/WSServer_sample.Tests`。ケース 1 で C が済み。**B 層のテストは、既存の `MVC_Sample_Core/MVC_Sample.Tests`〔net10.0。`Shared\WSServer_sample.Tests` をリンクで取り込む〕で流す**）、一覧の知らせのほかの種類の次の操作ごとのテスト（B は削除の完了で代表させる）、テスト仕様・決定のレポート・計画（`docs/`）の版の記述、`_Layout.cshtml`・共通の JS・CSS、Windows Forms。ほかに直したい所を見つけたら、直さずに決定のレポートに書く。

> **この回の根拠の ID**：A は `DEC-ORD-101`（保存が `ERR-BIZ` で止まったとき、受注詳細〔`SC-ORD-02`〕へ戻し、共通メッセージ領域にエラー「出荷済の受注は編集できません。」を 1 行出す。入力は捨て、DB の今の受注を出す）、`DEC-ORD-100`、`EV-ORD-308`（エラーハンドリングの `ERR-BIZ`）、`EV-ORD-301`（手順 3-2。同じ ERR-BIZ の戻り先）、`DEC-ORD-87`（前例）、`ERR-BIZ`（`HLD/Common.md` 7 節）、`ORD-T4`、共通仕様 4 節（メッセージ表示：画面上部の共通メッセージ領域に、情報／警告／エラーを区別して表示する）、規約「画面共通」。B は `DEC-CMN-17`、`DEC-ORD-22`（削除の完了は情報）、`EV-ORD-203`（手順 6）、`EV-ORD-206`、`EV-ORD-102`（検索）・`EV-ORD-104`（ページ移動。ページ番号の入力は `DEC-CMN-08`）・`EV-ORD-105`（並べ替え）。C は `TESTING.md` 37 行（版はテスト仕様の先頭にだけ書き、テストのコードのコメントには書かない）。
> **決まっていること（テストの前提）**：
> - `DEC-ORD-100`：保存のトランザクションの中で DB の `Orders.ShippedDate` を確かめ、NULL でなければ `ERR-BIZ`「出荷済の受注は編集できません。」で止め、受注・明細を何も更新しない。**画面の活性や画面が送る値は根拠にしない**。出荷日が入るのは編集を開いた後。このとき `RowVersion` は進まない場合（出荷日だけが書き換わる場合）があり、B 層は `ERR-BIZ` で止める。出荷の確定の操作は `RowVersion` を進めるので、その流れは `ERR-CONFLICT`（`DEC-ORD-87`）で、既存の E2E が見ている。
> - `DEC-ORD-101`：上のとおり（遷移先は受注詳細。ケース 1・3 と同じ）。
> - `DEC-CMN-17`：一覧へ戻ったときに出ている知らせ（削除の完了など）は、一覧での次の操作（検索・条件クリア・ページ移動・ページ番号の入力・並べ替え）の応答では共通メッセージ領域に出さない（出すのは、その操作の結果に当たる知らせ〔検証の違反・0 件の知らせ〕だけ）。
> - `DEC-ORD-22`：削除の完了「受注 ID nnn を削除しました。」は情報の行。

## 0. 進め方の前提

- 作るのは、**E2E の追加**（A・B）と、**コメントの書き換え**（C）だけ。この段（段 1）ではテストのコードも実装も書かない。
- 補助メソッドは既存を使う。
  - 編集（`OrdTfEditScreenTests`）：`Loc`・`Lines`・`SetAsync`・`LineSetAsync`・`OpenEditAsync`・`NewCtx`・`NewEditOrder`・`ClickSaveAndWaitPostAsync`・`TestData`・`ExpectRowsAsync`・`ErrorRow`・定数 `MsgShipped`（「出荷済の受注は編集できません。」）。
  - 詳細（`OrdTfDetailScreenTests`）：`Loc`・`Rows`・`Cell`・`ClickAsync`・`SelectAsync`・`OpenAndSearchAsync`・`ClickOrderIdAsync`・`ExpectListAsync`・`ExpectPageAsync`・`SearchAsync`・`MarkOldPageAsync`・`ExpectNewPageAsync`・`TestData`・`Start2198`・`ExpectRowsAsync`・`ExpectNoRowsAsync`・`InfoRow`・定数 `Empty`。確認ダイアログは SetUp の `dialogs` が自動で承認する（確認の文言は既存のケースが見るので、ここでは確かめない）。
- 画面の起動（`dotnet run`。ビューは起動のたびにビルドされる）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・待ち時間（`Expect` は 5 秒、ナビゲーションは 60 秒）は、前の回のとおり。E2E は逐次。
- **テストのデータは、テストが自分で作って消す**（`TestData` と `CleanUp`。A の出荷日の書き換えも、テストが作った受注に限る）。既存の行は書き換えない。件数は流す前後に `scripts/db-counts.ps1` で確かめる。
- **この段の確かめ**（2026-12-09 20:49 に、読むだけで行った）：`scripts/db-counts.ps1` の値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（最大 ID 11077）で、始めの値どおり。テストのプロセス（iisexpress・testhost・dotnet・vstest・node・MVC_Sample）と外の E2E（MultiPurposeAuthSite・BrowserE2E）は無かった。**テストは流していない**。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgShipped` =「出荷済の受注は編集できません。」（`DEC-ORD-100`。`EV-ORD-301` 手順 3-2 と同じ文言。**詳細の「編集」を押したときの `MsgShippedFromDetail`「…出荷を取り消してから編集してください。」ではない**）、削除の完了 =「受注 ID nnn を削除しました。」。

## 1. 作りの決まり（実装の決定。振る舞いは変えない）

| 対象 | 決め |
| --- | --- |
| A のケースの置き場所 | `MVC_Sample_Core/MVC_Sample.E2ETests/OrdTfEditScreenTests.cs` の、出荷確定のケース（`保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`・`保存_編集中に出荷確定された後の保存は受注を書き換えない`）の直後（次の `保存_編集で足した行の商品が廃番になっても…` の前）。既存の部品を使う |
| A の出荷日の書き換え | `TestData.SetShippedDate(o, DateTime.Today)`（既存。`RowVersion` を変えない。`DEC-ORD-78` の確かめ用）。**`TestData.ShipOrder` は使わない**（`RowVersion` が進み、`ERR-CONFLICT` の流れになる。既存の 2 ケースが見ている） |
| A の編集の操作（Core の作り） | `#ShipCity`・`#Freight`・`.line-quantity` は `SetAsync`・`LineSetAsync`（`FillAsync` の後に `BlurAsync`）で変える。**Core の編集は、金額の再計算を script で行い、ポストバックしない**（`fetch` するのは顧客・商品の選択のときだけ〔`Edit.cshtml`〕。ケース 3 の Web Forms とは違う）。保存は `ClickSaveAndWaitPostAsync`（`/OrdTf/` への POST の応答を待つ。302 でよい） |
| B のケースの置き場所 | `OrdTfDetailScreenTests.cs`（削除の操作と、`dialogs` の自動承認がある。作成済みの CL-8 もここ）。足す補助：`SortAsync(key)`（`ClickAsync("#sort" + key)`。見出しのボタンの送信）・`GoPageAsync(text)`（`#pageNo` に入れて Enter。`OrdTfScreenTests` の `EnterPageNoAsync` と同じ作り）・`DeleteFirstAndBackAsync(n, onCustomer)`（下記の前段。ケース 3 と同じ形）。**検索の応答の待ちは、既存の `MarkOldPageAsync`・`ExpectNewPageAsync`（CL-8 の `ClearAsync` が使う。押す前に古い画面に印を付け、印の無い画面に替わるのを待つ）を使い、`ReloadedAsync` は足さない**（Core の `OrdTfDetailScreenTests` には同じ役の補助がある） |
| B の待ち方 | 「知らせが無い」の確かめは、**操作の応答の画面に替わったことを先に確かめてから**行う（戻った一覧の知らせは操作の前から出ているので、新しい画面を待たずに不在を確かめると、古い画面を見て通る）。検索は `MarkOldPageAsync` → 押す → `ExpectNewPageAsync`（表示が操作の前と同じになる操作なので）、ページ移動・並べ替えは操作の結果が見える表示（`#pageInfo`・先頭の行）を `Expect` で待つ。ページ番号の入力（`GoPageAsync`）は待たないので、結果の表示を `Expect` で待つ |
| C | コメントの `（NorthwindDbSampleSpec@xxxxxxx）` の形だけを消す。**括弧と一緒に前後の空白を消さない**（`…-tests.md（…）の 4 章` → `…-tests.md の 4 章`。`.mdの` にしない）。仕様のファイル名・節・ケースの ID は残す。**Core の E2E の 5 ファイル（Detail・Edit・Report・Screen・Ship）には、更新履歴の欄が無い**（`grep -n 更新履歴` で `HookGuard.cs` にだけある）ので、**履歴の行は足さず、見出しも作らない** |

## 2. A：出荷済の受注の編集の保存の `ERR-BIZ`（E2E。`OrdTfEditScreenTests` に足す。2 メソッド・2 ケース）

遷移先は `DEC-ORD-101` で決まっているので、A-1・A-2 を作る。

| ケース | 根拠 | 前提 | 入力 | 期待 |
| --- | --- | --- | --- | --- |
| A-1 保存_開いた後に出荷日だけが入った受注の保存は出荷済のエラーを出し受注と明細を書き換えない（メソッド名：`保存_開いた後に出荷日だけが入った受注の保存は出荷済のエラーを出し受注と明細を書き換えない`） | DEC-ORD-100, EV-ORD-308（エラーハンドリングの ERR-BIZ）, ERR-BIZ, ORD-T4, 共通仕様 4 節（メッセージ表示：画面上部の共通メッセージ領域に、情報／警告／エラーを区別して表示する）, 規約：画面共通（エラーは共通メッセージ領域に種類を区別して出す） | 未出荷の受注 o（`NewEditOrder`：顧客 K・送料 5.00・`ShipCity` = `Chuo`・`RowVersion` 1）。明細 2 行：P1（10.00・数量 1・割引 0）と P2（20.00・数量 2・割引 0）（`data.NewDetail(o, c.P1, 10.00m, 1, 0f)`・`data.NewDetail(o, c.P2, 20.00m, 2, 0f)`） | (1) `OpenEditAsync(o)` で編集を開く（`#orderId` が o の文字になるのを待つ）。(2) **前と違う値に変える**：`#ShipCity` を `Osaka`、`#Freight` を `9.25`、P1 の行（0 行目。商品名の昇順で P1 が先）の `.line-quantity` を `3`。(3) `TestData.SetShippedDate(o, DateTime.Today)`（他の利用者が出荷日だけを入れた状態。`RowVersion` は 1 のまま）。(4) **写しを取る**：`TestData.GetOrder(o)`・`GetDetails(o)`（出荷日を入れた後）。**保存の前に、写しが状況どおりであることを Assert する**（状況を作れたことの確かめ）：`ShippedDate` が今日・`RowVersion` が 1・`ShipCity` が `Chuo`・送料が 5.00・明細が P1（数量 1）と P2（数量 2）。(5) 保存（`ClickSaveAndWaitPostAsync`） | **期待の順：保存の POST の応答の後に、先に DB を確かめ（受注の全列〔`OrderRow` の 14 項目〕・明細〔`DetailRow` の 5 項目〕を (4) の写しと比べる）、次に `#messageArea` の行を確かめる**（メッセージを先にすると、Red でそこで止まり、受注が書き換わったために落ちていないことを示せない）。`#messageArea` は「出荷済の受注は編集できません。」のエラーの行 1 行だけ（`ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgShipped))`。種類はエラー。`ERR-CONFLICT` の行・情報の行・ほかの行が無い）。**DB は (4) の写し（出荷日を入れた後）のまま**（応答の後に読む）：受注の全列が (4) の写しと同じ（`ShipCity` = `Chuo`・送料 5.00・出荷日 = 今日〔`NULL` にならない〕・**`RowVersion` = 1**）、明細は P1（数量 1）・P2（数量 2）の 2 行だけで各行の単価・数量・割引・`RowVersion` が写しと同じ |
| A-2 保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻る（メソッド名：`保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻りERR_BIZを出す`） | DEC-ORD-101, DEC-ORD-100, EV-ORD-301（手順 3-2。同じ ERR-BIZ の戻り先）, DEC-ORD-87（前例）, ORD-T4, ERR-BIZ, 共通仕様 4 節（メッセージ表示） | A-1 と同じ | A-1 と同じ | **期待の順は A-1 と同じ（先に DB、次に `#messageArea`、最後に画面）**。DB と `#messageArea`（エラー 1 行だけ）は A-1 と同じ。画面：保存の応答の後、**受注詳細（照会。`Detail.cshtml`）が出る**：`#detailList` が見える・`#orderId` が o の文字・**`#CustomerID` が 0 個**（編集の入力が無い）。**入力を捨て、DB の今の受注を出す**（`DEC-ORD-101`）：`#shipCity` が `Chuo`（保存で送った `Osaka` でない）・`#freight` が `5.00`（送った `9.25` でない）・`#shippedDate` が今日の `yyyy/MM/dd`（(3) で DB に入れた値。詳細が DB を読み直している確かめ。詳細の `#shippedDate` の書式は `yyyy/MM/dd`）・`#detailList tbody tr` が 2 行 |

- **Red の見込み（段 2 で確かめる）**：今の `OrdTfController.Save`（`Controllers\OrdTfController.cs`）は、`ERR-CONFLICT`・`ERR-NOTFOUND` 以外のエラーを入力の検証エラーの扱い（編集の画面に留まり、`rv.ErrorMessages` の行を出す。業務例外の `ERR-BIZ` は `ErrorMessages` に入らない読み。ケース 1・3 で同じ作りを確かめた）に回す。**読んで書いた見込みで、流して確かめるのは段 2**。見込みどおりなら、A-1 は保存の応答の後の `ExpectRowsAsync`（`#messageArea` の行の確かめ）で落ちる（行が無い）。**受注が書き換わるために落ちるのではない**（B 層がもう止めている）。DB の確かめは通る見込み。
- **A-2**：A-1 と同じく、DB の確かめが通り、`#messageArea` の `ExpectRowsAsync` で落ちる（行が無い）ことを見る。画面の確かめまでは届かない。
- **A-1 が「どの実装でも通る」にならないこと**：(2) で入力を 3 か所変えるので、止めずに保存する実装なら送料・`ShipCity`・数量が変わって落ちる。(3) で出荷日だけを入れ `RowVersion` を動かさないので、版の確かめ（`ERR-CONFLICT`）では止まらず、出荷日の確かめ（`DEC-ORD-100`）でだけ止まる。
- 範囲：`ERR-CONFLICT`・`ERR-NOTFOUND`・入力の検証エラーの画面の扱いは変えない（既存のケースが見ている）。

## 3. B：`DEC-CMN-17`（E2E。`OrdTfDetailScreenTests` に足す。4 メソッド・4 ケース）

**条件クリアの CL-8 は作成済み**（OrdTfComplete。`クリア_削除して戻った一覧でクリアすると削除の完了の知らせは出ない`。変えない）。

**どのケースも、同じ前提と操作の前段**（補助 `DeleteFirstAndBackAsync(22, …)`）：

- 前提：顧客 K（`data.NewCustomer('K')`）の受注 22 件（`ids = data.NewOrdersSequence(k, 22, Start2198)`。`ids[21]` が最も新しい＝一覧の 1 行目。明細なし）。削除する受注 `t = ids[21]`。
- 前段（操作の前に確かめる）：(1) `OpenAndSearchAsync(k)`（22 件・2 ページ）。**ここで `#pageInfo` が「1 / 2 ページ」・`#totalCount` が「全 22 件」であることを確かめる**（検索の前の画面でなく、検索した結果の画面であること）。(2) `ClickOrderIdAsync(0)` → 詳細（`#orderId` = `t`）。(3) 削除（`#btnMain1`。確認のダイアログは `dialogs` が自動承認）→ 一覧へ戻る（`#orderList` が見える）。(4) **戻った一覧で、知らせが出ていること**を確かめる：`#messageArea` が「受注 ID `t` を削除しました。」の情報 1 行だけ・`#CustomerID` が K・`#totalCount` が「全 21 件」・`#pageInfo` が「1 / 2 ページ」。（この確かめが無いと、知らせが出ていない前提で通る）

| ケース | 根拠 | 操作 | 期待 |
| --- | --- | --- | --- |
| B-1 次の操作_削除して戻った一覧で検索すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-102 | 前段の後、**押す前に `MarkOldPageAsync()`**（古い画面に印を付ける）→ `#btnMain1`（検索。条件は K のまま）を押す（`SearchAsync`）→ `ExpectNewPageAsync()`（印の無い画面＝応答の画面に替わるのを待つ。表示が操作の前と同じになる操作なので） | 応答の画面：`#CustomerID` が K・`#totalCount` が「全 21 件」・`#pageInfo` が「1 / 2 ページ」・**`#messageArea` に行が無い** |
| B-2 次の操作_削除して戻った一覧でページ移動すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-104 | 前段の後、`#btnPageNext`（次へ）を押す（`ClickAsync`） | **先に**：`#pageInfo` が「2 / 2 ページ」・一覧が 1 行で、その受注 ID が `ids[0]`（K の 21 件のうち最も古い＝2 ページ目の 1 件）。その後：`#CustomerID` が K・`#totalCount` が「全 21 件」・**`#messageArea` に行が無い** |
| B-3 次の操作_削除して戻った一覧でページ番号を入力すると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-104, DEC-CMN-08 | 前段の後、`#pageNo` に `2` を入れて Enter（`GoPageAsync("2")`） | B-2 と同じ（「2 / 2 ページ」・1 行 `ids[0]`・「全 21 件」・K・**`#messageArea` に行が無い**） |
| B-4 次の操作_削除して戻った一覧で並べ替えると削除の完了の知らせは出ない | DEC-CMN-17, DEC-ORD-22, EV-ORD-203（手順 6）, EV-ORD-206, EV-ORD-105 | 前段の後、受注 ID の見出し（`#sortOrderID`。見出しのボタン）を押す（`SortAsync("OrderID")`。現在の並べ替え列は受注日なので、受注 ID の昇順になる） | **先に**：一覧の 1 行目の受注 ID が `ids[0]`（受注 ID の昇順の先頭。操作の前は `ids[20]`）・20 行・`#pageInfo` が「1 / 2 ページ」。その後：`#CustomerID` が K・`#totalCount` が「全 21 件」・**`#messageArea` に行が無い** |

- **Core の作り**：戻ったときの知らせは、削除の後の `Back` が TempData から取り出して `model.Messages` に足す（`PopMessages(TempMessage)`。読むと消える）。`Search`・`Move`・`Sort` は、要求ごとにモデルを作り直すか POST のモデルを使い、TempData の知らせを読まない（`Messages` を足さない）。**読んだところ、4 つの操作とも今の作りで知らせは出ない**（`Clear` の説明コメントが同じ読みを書いている〔DEC-CMN-17〕）。
- **Red の見込み**：**どれも今の作りで最初から通る見込み**（上のとおり。流して確かめるのは段 2）。最初から通るので、段 2 は**壊す確かめ**（6 章）で、各ケースが落ちることを確かめる。
- **どの実装でも通る期待にならないこと**：「知らせが無い」だけでは、操作の応答を待たずに（古い画面で）通りうる。そのため各ケースは、応答の画面に替わったことを先に確かめる（B-1＝印の待ち、B-2・B-3＝「2 / 2 ページ」、B-4＝先頭の行が変わる）。前段で「1 / 2 ページ」を確かめるので、B-2・B-3 の印が古い画面で当たらない。

## 4. C：テストのコメントに残る仕様の版を消す

期待を変えないので、ケースは作らない。**消す箇所は 22 か所・5 ファイル**（`grep -c "NorthwindDbSampleSpec@"` で確かめた。ケース 1 の B 層の分は済み。`MVC_Sample_Core/MVC_Sample.Tests`・`MVC_Sample`・`Shared` には無い）。

| ファイル | 箇所数 | 行（今の行番号。A・B を足す前） |
| --- | --- | --- |
| `MVC_Sample_Core/MVC_Sample.E2ETests/OrdTfDetailScreenTests.cs` | 4 | 14・638・696・785 |
| `MVC_Sample_Core/MVC_Sample.E2ETests/OrdTfEditScreenTests.cs` | 7 | 16・1072・1244・1598・1676・1905・1993 |
| `MVC_Sample_Core/MVC_Sample.E2ETests/OrdTfReportScreenTests.cs` | 2 | 15・576 |
| `MVC_Sample_Core/MVC_Sample.E2ETests/OrdTfScreenTests.cs` | 5 | 15・335・907・1208・1313 |
| `MVC_Sample_Core/MVC_Sample.E2ETests/OrdTfShipScreenTests.cs` | 4 | 16・1070・1179・1220 |

- 直し方：`（NorthwindDbSampleSpec@xxxxxxx）` の括弧ごと消す。**前の空白を残す**（`…-tests.md（NorthwindDbSampleSpec@ec66d6e）の 4 章。` → `…-tests.md の 4 章。`。消した後に `.mdの` になった箇所は `.md の` に直す）。ほかの文言・ケースの ID の参照は変えない。**更新履歴の行は足さない**（欄が無い。1 章）。
- **確かめ方**：(a) `grep -rn "NorthwindDbSampleSpec@" MVC_Sample_Core/MVC_Sample.E2ETests --include=*.cs` が **0 件**、`grep -rnE "@[0-9a-f]{7}\b"` も 0 件、`grep -rn "\.mdの"` も 0 件。(b) **期待を確かめる行に差分が出ない**：`git diff -U0 -- <5 ファイル>` の**削除された行**のうち、`[Test`・`[Basis(`・`Assert.`・`Expect(` を含む行が 0 件（A・B で足した行は追加なので、削除の行だけを見る）。(c) E2E のプロジェクトが組める（コメントだけの変更なので、テストの結果は変わらない）。(d) UTF-8 の BOM が先頭に残る（5 ファイルとも `efbbbf`）。

## 5. 仕様の決定（人に上げる）

**なし**。A の遷移先は `DEC-ORD-101` で決まっている（ケース 1 の決定。3 ケースで同じ）。仕様が決めていない期待は見つけていない。

## 6. 段 2 の確かめ方（Red と壊す確かめ。段 2 で結果をここに書く）

- **A-1**：今の作りで Red（`ExpectRowsAsync` の失敗）になることを確かめる。**期待の順（先に DB、次にメッセージ）で、DB の確かめが通ってからメッセージの確かめで落ちること**を見る（受注が書き換わったために落ちていないことを示す）。DB の確かめで落ちたら、B 層が止めていない（範囲外の不具合）なので止めて報告する。落ち方の実際の値を書く。
- **A-2**：上のとおり（`#messageArea` の `ExpectRowsAsync` で落ちる。画面の確かめまでは届かない）。
- **B（B-1〜B-4）**：今の作りで通る見込み。**実装（`OrdTfController`）を 1 か所ずつ一時的に壊し、各ケースが落ちることを確かめてから戻す**（戻したファイルは更新時刻を今にして流す。Core はビューもコントローラも、流すときの `dotnet run` が組み直す）。壊し方（案。段 2 で、結果と `But was:` などの落ち方の例〔全文〕を書く）：
  - 共通の準備：`Back` で読んだ削除の完了の知らせを、次の操作の応答にも出す仕掛け（`Back` で取り出した行を Session に写し、`Display(model)` が、`OT_BREAK` の値と今のアクション〔`RouteData` の `action`。`Move` は `dir` で `goto` とそれ以外を分ける〕に当たるとき、写した行を `model.Messages` に足す）を入れ、**環境変数 `OT_BREAK` の値で、有効にする操作を 1 つだけ切り替える**：(a) `search` → B-1。(b) `move`（`dir` が `first`・`prev`・`next`・`last`）→ B-2。(c) `goto`（`dir` が `goto`）→ B-3。(d) `sort` → B-4。(e) 4 つとも有効 → 4 件とも落ちる。
  - **`Back` の応答には足さない**（`Back` も同じ `Display` を通る。足すと戻った直後の一覧に知らせが 2 行出て、前段の確かめで落ちる。ケース 1 の `all` がそうだった）。`Clear` の応答にも足さない（CL-8 は 26 回目に壊す確かめを済ませた。ここでは範囲外）。
  - **各ケースが、自分の壊し方でだけ落ち、ほかの操作の壊し方では落ちない**ことを見る（落ちたケースの一覧を書く）。
  - 落ち方が「知らせの行が出ている（`#messageArea` に行がある）」になっていること（別の理由〔画面を待てず `TimeoutException` など〕でないこと）。
  - 壊す確かめでも、**前段（操作の前）の確かめは通る**ことを見る（壊し方が前段に効いていない）。
- **C**：Red は無い。4 章の確かめ方。
- **流し方**：E2E は、テストのクラスで分けて、**1 クラスごとに別のコマンドで**流す（段 4 も同じ。ケース 3 で、長い 1 本のコマンドがメモリ不足で止められ、テストのデータが残ったため）。起動の前に、テストのプロセス（iisexpress・testhost・dotnet・vstest・node・`MVC_Sample`）と外の E2E（`C:\MultiPurposeAuthSite`・`C:\OpenTouryo` の SpRp の BrowserE2E）が動いていないことを、起動と**別のコマンドで**確かめて読む。重ねて流さない。

## 7. 期待値の変更に当たるか

- A-1・A-2・B-1〜B-4 の**追加**は当たらない（ケースの追加）。`[Test]`・`[Basis]`・`Assert.`・`Expect(` の行は減らない。
- C は、コメントの行の書き換えだけ（`[Test`・`[Basis(`・`Assert.`・`Expect(` を含む行に差分が出たら差し戻し）。
- 既存のケース・既存の補助メソッドの期待は変えない。**検出器の判定は司令役が確かめる**。コミットは、A・B の追加なので `Expectation-Change:` は要らない見込み（司令役が判断）。

## 8. 申告（表に書き戻して承認を受けたいこと）と、ケース 1・3 から当てはめて変えた点

- **B の置き場所**：削除の操作の部品が詳細（`OrdTfDetailScreenTests`）にあり、作成済みの CL-8 も詳細の側にあるので、**詳細に足す**（ケース 1・3 と同じ）。
- **B の件数**：4 メソッド（根拠の `[Basis]` が操作ごとに違う）。ページ移動は「次へ」で代表させた。CL-8 は作成済みなので足さない。
- **ケース 1・3 から変えた点（Core の作りに合わせた）**：
  - A の編集の操作：Core はポストバックしない（ケース 3 の Web Forms は `#Freight`・`.line-quantity` でポストバックし、出荷日の書き換えの順に気を付けた）。ケース 1 と同じ作りで、出荷日の書き換えは編集の後・保存の前。
  - B の前段：削除は確認ダイアログが `dialogs` の自動承認（ケース 3 の擬似ダイアログの `AskDeleteAsync`・`ExpectConfirmMessageAsync`・`AnswerAsync` は無い）。確認の文言は既存のケースが見るので、ここでは確かめない。
  - B-1 の待ち：ケース 1 の `ReloadedAsync` は足さず、詳細のクラスにある `MarkOldPageAsync`・`ExpectNewPageAsync` を使う。
  - C：更新履歴の欄が無いので、履歴の行は足さない（ケース 1・3 は、Detail・Report・Ship に足した）。
  - A-1 の待ち：Core の編集のテストには `Long` が無く、既定の 5 秒の `Expect` で待つ（ケース 3 のレビュー役の低〔5 秒の待ち〕と同じ。揺れたら段 4 で上げる）。
- **壊す確かめの `Back`**：上に書いた（`Back` に足さない）。
- **B 層のテスト**：Core は B 層を変えないので、既存の `MVC_Sample_Core/MVC_Sample.Tests`（net10.0）を段 4 で全件流す（ケース 1 の段 4 で 367 件だった）。

## 9. 段 2 の結果（実測）

流す前に、テストのプロセス（iisexpress・testhost・dotnet・vstest・node・MVC_Sample）と外の E2E が無いことを、起動と別のコマンドで確かめて読んだ（毎回。`dotnet build` が残す MSBuild の常駐プロセス〔`dotnet.exe` の `MSBuild.dll /nodemode:1`〕が 1 つ見えたことが 1 回あり、テストのプロセスでないことを確かめ、`dotnet build-server shutdown` で止めてから流した）。`scripts/db-counts.ps1` は、流す前・壊す確かめの後・戻した後とも受注 830・明細 2155・顧客 91・商品 77・在庫 3119・未出荷 21（最大 ID 11077）で始めの値のまま。

### A（2026-12-09 20:55:53〜20:56:38。`dotnet build` の後、`dotnet test --no-build --filter "Name~出荷日だけが入った"`）
- **2 ケースとも Red（失敗 2・合格 0）**。どちらも、DB の確かめ（`AssertNotWritten`：受注の全列・明細）が**通ってから**`ExpectRowsAsync(#messageArea)` で落ちた：`行の数が違う（期待 1：Error:出荷済の受注は編集できません。／実際 0：[]）領域の文字：`（`OrdTfEditScreenTests.cs` の A-1 は 2135 行、A-2 は 2147 行＝メッセージの確かめ。A-2 は画面の確かめに届かない）。受注が書き換わったために落ちたのではない（B 層が止めている）。
- 保存の前の状況の Assert（出荷日が今日・`RowVersion` が 1・`Chuo`・5.00・明細 2 行。**明細は商品ごと**：`GetDetails` が ProductID の昇順で返すので、0 行目が P1・数量 1、1 行目が P2・数量 2。レビュー役の低の指摘で、数量の並べ替えの比べから直した。直した後に A を流し直した〔21:09:44〜21:10:29〕が、落ち方は同じ）は通った。Core は `#Freight`・`.line-quantity` をポストバックしないので、編集の後に出荷日を入れる順で状況を作れた。

### B（CL-8 と B-1〜B-4）
- **今の作りで流した**（20:56:46〜20:57:17。`Name~削除して戻った一覧`）：**5 件とも最初から通った**（合格 5・失敗 0。CL-8 は作成済みのケース）。
- **壊す確かめ**（20:58:01〜21:03:22。`OrdTfController.cs` に一時の仕掛けを入れ、環境変数 `OT_BREAK` の値ごとに、`Name~削除して戻った一覧` の 5 件を流した。Web は流すときの `dotnet run` が組み直す）：
  - 仕掛け：`Back` で取り出した知らせを Session（`BreakCarry`）に写し、`Display` が、`OT_BREAK` の値と今のアクション（`RouteData` の `action`。`Move` は `dir` で `goto` とそれ以外を分ける）に当たるとき、その知らせを `model.Messages` に足す。`Back`・`Clear` の応答には足さない。
  - 結果（**どの壊し方も、狙った 1 ケースだけが落ち、ほかの 4 件〔CL-8 を含む〕は通った**）：

| `OT_BREAK` | 壊した箇所 | 落ちたケース | 落ち方の例（全文。受注 ID は流すたびに変わる） |
| --- | --- | --- | --- |
| `search` | `Search` の応答にだけ知らせを出す | B-1 検索（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 112455 を削除しました。]）領域の文字：受注 ID 112455 を削除しました。` |
| `move` | `Move`（`dir` が `goto` 以外）にだけ | B-2 ページ移動（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 112501 を削除しました。]）領域の文字：受注 ID 112501 を削除しました。` |
| `goto` | `Move` の `dir` が `goto` のときだけ | B-3 ページ番号の入力（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 112613 を削除しました。]）領域の文字：受注 ID 112613 を削除しました。` |
| `sort` | `Sort` の応答にだけ | B-4 並べ替え（1/5） | `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 112747 を削除しました。]）領域の文字：受注 ID 112747 を削除しました。` |
| `all` | `Search`・`Sort`・`Move` の 3 つとも | B-1〜B-4 の 4 件（4/5。CL-8 は通る） | B-2：`…実際 1：[(text-info) 受注 ID 112861 を削除しました。]）領域の文字：受注 ID 112861 を削除しました。`（ほか 3 件も同じ形で、受注 ID だけが違う） |

  - どの落ち方も「知らせの行が出ている」（`TimeoutException` などではない）。前段（操作の前）の確かめは通った。`Move` は `dir` で B-2 と B-3 に分けられた（計画どおり）。
  - **やり直しの記録**：`all` の最初の流し（21:01:12〜21:02:05）は、仕掛けの条件が `Back`・`Clear` も含めていたので、CL-8 を含む 5 件が落ちた（`Clear` の応答に足したため。前段は通った）。条件を `Search`・`Sort`・`Move` に絞り直し（21:02:19〜21:03:22）、上の表の結果（4 件）になった。仕掛けの条件の誤りで、テストの結果ではない。
  - **戻した後**：`OrdTfController.cs` を元の写しに戻し、更新時刻を今にして Web を組み直した（0 エラー）。`git status` に `OrdTfController.cs` は出ない（`OT_BREAK` は 0 件。一時の変更は残っていない）。B を流し直して **5 件とも通り**（21:03:53〜21:04:32）、A は **2 件とも Red のまま**（21:04:40〜21:05:18。同じ落ち方）。

### C
- `grep -rn "NorthwindDbSampleSpec@" MVC_Sample_Core/MVC_Sample.E2ETests --include=*.cs` が 0 件、`grep -rnE "@[0-9a-f]{7}\b"` も 0 件、`grep -rn "\.mdの"` も 0 件（22 か所を消し、`.md の` の空白を残した）。`git diff -U0` の削除行に `[Test`・`[Basis(`・`Assert.`・`Expect(` を含む行は 0 件。E2E のプロジェクトは 0 エラーで組めた。更新履歴の行は足していない（欄が無い）。5 ファイルとも UTF-8 の BOM が先頭に残り（`efbbbf`）、行末は元のまま（git の索引も作業ツリーも LF。`git ls-files --eol` で `i/lf w/lf`）。
