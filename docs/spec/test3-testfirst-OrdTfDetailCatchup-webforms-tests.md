# テスト仕様：受注詳細を DEC-ORD-104・105 に合わせる・ケース 3 OrdTfDetailCatchup（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-101` 手順 3・`201`・`203`・`206`）・`HLD/Common.md`（7 節）・`HLD/UI_FlowList.md`（F-2・F-4）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-02`・`06`・`22`・`23`・`28`・`78`・`81`・`93`〜`96`・`102`・`104`・`105`）・`LLD/Decisions/Common.md`（`DEC-CMN-01`・`08`・`17`）を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「WebForms」（最後の変更は 5d35a59）、スキル `opentouryo-test-e2e-web`・`opentouryo-webforms-dialog`（確認ダイアログ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfDetailCatchup.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は 4 章の「ケース 1 との違い」の列で、このケースの作りに照らして 1 件ずつ突き合わせた）：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfDetailCatchup-mvc-tests.md)（CU-1〜CU-4・仕掛け・手順 R・壊す確かめの考え方。ケース 1 の実装は期待の根拠にしていない）と、ケース 3 の [受注詳細（作成済み）](./test3-testfirst-OrdTfDetailCase13-webforms-tests.md)。決定のレポート：[test3-testfirst-OrdTfDetailCatchup-decisions.md](./test3-testfirst-OrdTfDetailCatchup-decisions.md)（司令役が書く）。

対象：受注詳細（`SC-ORD-02`）の読み込み（`EV-ORD-201` 手順 1）と削除（`EV-ORD-203` 手順 4）が止まって受注一覧へ戻るときの、(a) 保持したページが無くなっていたときの最終ページ（`DEC-ORD-104`）、(b) 削除が `ERR-CONFLICT`・出荷済の `ERR-BIZ` で止まり、最新の読み直しの前に受注が消えていたときのメッセージ（`DEC-ORD-105`）。
範囲外は対象の仕様のとおり（ケース 5・1・2、ほかの画面、`SC-ORD-03`〜`05`、Windows Forms、`footerScreen.master`・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-201`（手順 1）・`203`（手順 4）・`206`、`ERR-NOTFOUND`・`ERR-CONFLICT`・`ERR-BIZ`（共通仕様 7 節）、画面遷移 F-2・F-4、決定記録（`DEC-ORD-06`・`23`・`28`・`78`・`81`・`93`〜`96`・`102`・`104`・`105`、`DEC-CMN-08`・`17`）、規約（「画面共通」の同時に当たるメッセージ）。
> **決めた者**：`DEC-ORD-104`・`105` は代行（決定記録の「出どころ」のとおり）。この回で人に上げた仕様の決定は **0 件**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\`）。テストの補助 1 つ（新規 `DeleteRace.cs`。ケース 1 と同じ作り）と、`TestData.cs` に接続を開く口を 1 つ足す。**`AppHost.AppProcessId` は作成済み**（ケース 1 と違い、足さない）。ケースは作成済みの `OrdTfDetailScreenTests` に足す（新しいクラスを作らない）。
- **P層の直し**（`Aspx\OrdTf\OrdTfDetail.aspx.cs` の `UOC_YesNoDialog_Yes_Click`）は段 4。段 2 の土台は不要（ビルドも画面も既にある）。**B層・SQL・`Shared\` は変えない**（B層に足りないものは見つからなかった。B層のテストは足さない）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。
- 表示のメッセージ・文言は、既存の定数（`OrdTfDetailScreenTests` の `MsgNotFound`・`MsgConflict`・`MsgShipped`。共通仕様 7 節・`DEC-ORD-78`）を使う。削除の確認は OpenTouryo の YES/NO の擬似ダイアログ（`#AjaxYesNoPseudoDialog`。文言「受注 ID nnn を削除します。よろしいですか？」。**承認する**）。確認を出す 1 回目のポストバックは DB を読まない。「はい」の 2 回目のポストバックで削除する。
- **データを書き換えるテスト**は、**テストが自分で作った受注・明細・顧客だけ**を書き換える・消す・ロックする。後片付けは落ちても行う（`TearDown` の `CleanUp`。仕掛けの補助も落ちたときにロックを手放す）。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21 件。受注 ID の最大 11077 は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章。足すだけ。トレーラー `Expectation-Change:` は要らない）。

## 1. テストが固定する契約と、受注を消す仕掛け（実装の決定。振る舞いは変えない）

### 1.1 画面の id・class（既存のとおり。変えない）

`#orderList`・`#orderId`・`#messageArea`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（削除。フッタ）・`#btnBack`、確認ダイアログ（`#AjaxYesNoPseudoDialog` の `#FxIFrame` の `#lblmessage`・`#btnYes`・`#btnNo`）、一覧の行の受注 ID の `<a>`。ケース 3 の受注詳細（`docs/spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md` 1 章）で決めたもの。**新しい id・class・URL は足さない**。URL は一覧 `/Aspx/OrdTf/OrdTf.aspx`（直接＝既定の一覧）・`?back=1`（復帰）、詳細 `/Aspx/OrdTf/OrdTfDetail.aspx?id=<受注 ID>`。

### 1.2 受注を消す仕掛け（ケース 1 の仕掛けと同じ。ケース 3 の作りで成り立つことを確かめた）

**求めるもの**：(i)(ii) の道は、「B層が削除を止めた後（`ERR-CONFLICT`・出荷済の `ERR-BIZ` を返した後）・詳細を読み直す前」に受注が消えるときだけ通る。ケース 3 も、確認の「はい」のポストバックの**1 つの要求の中**で、`UOC_YesNoDialog_Yes_Click` が `OrdTfDelete` を呼び、止まったら続けて `OrdTfDetail`（`CallDetail`）を呼ぶ。HTTP の間に窓は無い。

**使うもの**：ケース 1 の 1.2 と同じ（B層は共用。削除の B層は最初の文が `Orders WITH (UPDLOCK, ROWLOCK)` の読みで、ロールバックまでロックを持つ。詳細の読み直しは B層が閉じた後に始まる）。DB のロックの待ち行列で順番を作る（別の接続 2 本。どちらもテストが作った受注の行だけを触る）。

1. T0：トランザクションを開き、受注の行を更新して書き込みロックを持ったままにする（(i) は送料と `RowVersion + 1`、(ii) は出荷日だけ）。**確認ダイアログが出た後**（1 回目のポストバックは DB を読まない）に組む。ケース 3 は、削除の要求の `rowVersion` を ViewState（`PRowVersion`。詳細を読み込んだときの値）で持つので、T0 の更新は読み込みの後（古い値で送る）。
2. 確認の「はい」を押す（**応答は待たない**）。削除の要求が B層に入ると、最初の `UPDLOCK` の読みが T0 のロックで待つ（`LCK_M_U`）。DMV で確かめる。
3. T2：`DELETE FROM Orders WHERE OrderID = @o` を非同期で送る。B層の後ろの待ち行列に並ぶ（DMV で確かめる）。
4. T0：自分の受注の明細を削除して（後片付けを単純にするため。Northwind2 には Orders を参照する外部キーが無い）コミットする。B層が先にロックを得て、`ERR-BIZ`（(ii)）／`ERR-CONFLICT`（(i)）でロールバックし、ロックを手放す。その直後に T2 が受注を削除してコミットする。詳細の読み直しはその後なので、受注は無い（`ERR-NOTFOUND`。RCSI は off）。

- **ケース 1 の実測（同じ DB・同じ B層。この回の段 2 の探りで、ケース 3 の実アプリでも確かめる）**：T2 の待ちは Orders に対して `LCK_M_X`、`blocking_session_id` は B層の接続。**ケース 3 の作りでの違い（段 2 の探りの確かめ点）**：(a) 要求を出すのは確認ダイアログの「はい」（iframe 内の `#btnYes`。親のフォームを送信する）。(b) アプリのセッションは StateServer で、要求がセッションを持つが、テストは別の要求を出さない。(c) `AppHost.AppProcessId` と接続の `host_process_id` が一致する（既存の保存のケースが使っている）。
- **仕掛けが働いたことを、テストで確かめる**：ケース 1 と同じ 3 点（B層の削除の要求が T0 を `LCK_M_U` で待ち〔SQL の文に `UPDLOCK`・接続元がアプリのプロセス・ちょうど 1 件〕、そのとき T2 は無い／T2 が B層の接続の後ろで `LCK_M_X` を待つ／解放の後に T2 が 1 行を消した）。**どれかが崩れたら、期待の前に、仕掛けが働かなかった理由が分かる文言で落とす**。固定の時間を待って受注を消す形にしない。
- **前提**：ケース 1 の 1.2 の (1)〜(4)（B層の最初の文が `UPDLOCK` の読み・RCSI が off・テストの接続に `VIEW SERVER STATE`・全体が `FxSqlCommandTimeout` = 30 秒〔`WebForms_Sample\app.config`〕より短い）。

検討して採らなかった案は、ケース 1 の 1.2 の表のとおり（P層へのフック・DB のトリガー・中継・時間差。どれも不採用）。ケース 3 には既存の `TestData.CustomerLock`（顧客の行ロックで、保存の読み直しを待たせる）があるが、`CustomerLock` が待たせるのは、顧客の索引（CompanyName）を読む SELECT（`TestData.cs` のコメント）。削除の B層は顧客を読まず、最初の読みは受注の `UPDLOCK` なので、`CustomerLock` では B層の削除の最初の読みを待たせられない。そこで、受注の行ロックの待ち行列で作る。

### 1.3 テストの補助への足し込み（`TestData.cs`。既存の呼び出しは変えない）

| 足すもの | 内容 |
| --- | --- |
| `TestData.OpenConnection()` | 接続を開いて返す（`ConnectionString` は `TestData` が持つので、同じ接続先に別の接続を張る補助が使えるように）。呼び出し側が閉じる |

`AppHost.AppProcessId`（作成済み）・`NewCustomer`・`NewOrdersSequence`・`NewOrder`・`NewDetail`・`DeleteOrder`・`BumpOrder`・`SetShippedDate` を使う。

### 1.4 テストの補助 `DeleteRace`（新規。`WebForms_Sample\WebForms_Sample.E2ETests\DeleteRace.cs`）

ケース 1 の `DeleteRace`（同名）と同じ構成・同じ内容。名前空間だけが違う（`WebForms_Sample.E2ETests`）。

| メンバ | 内容 |
| --- | --- |
| `BeginAsync(orderId, Mode)`（`Mode` = `Conflict`／`Shipped`） | RCSI が off であることを確かめる（on なら `Assert.Fail`）。T0 を開き、トランザクションを始め、受注の行を更新する（`Conflict`：`UPDATE Orders SET Freight = 99.00, RowVersion = RowVersion + 1`。`Shipped`：`UPDATE Orders SET ShippedDate = '2198-03-10'`＝`RowVersion` は変えない） |
| `WaitForDeleteRequestAsync()` | `sys.dm_exec_requests` と `sys.dm_exec_sql_text` で、`blocking_session_id` = T0・`wait_type` = `LCK_M_U`・SQL の文に `UPDLOCK` を含み・接続元が `AppHost.AppProcessId` の要求が**ちょうど 1 つ**になるまで待つ（50 ms ごと・最大 5 秒）。その接続を覚える。崩れたら `Assert.Fail`（理由の分かる文言） |
| `QueueRemovalAsync()` | T2 を開き、`DELETE FROM Orders WHERE OrderID = @o` を非同期で送る。待ちの種類 `LCK_M_X`（Orders に対する実測値。ケース 3 の実アプリでも同じだった。9.1）で、`blocking_session_id` が B層の接続になるまで待つ（最大 5 秒。待ちの種類が違うときは種類の不一致が分かる文言で `Assert.Fail`。B層の後ろに並んでいることは必須） |
| `ReleaseAsync()` | T0 で `DELETE FROM [Order Details] WHERE OrderID = @o` を実行してコミットする。T2 の完了を待ち（最大 5 秒）、T2 が 1 行を消したことを `Assert` |
| `Dispose()` | T0 が開いたままならロールバックする。T2 が残っていれば完了を待って閉じる |

- 確認の「はい」は `ConfirmFrame.Locator("#btnYes")` を **`NoWaitAfter = true` で**押す（既存の `AnswerAsync` は応答を待つので使わない。「はい」が見えるまでは `Expect` で待つ）。
- 一覧の並び・ページ情報・メッセージの確かめは既存の部品（`ExpectPageAsync`・`ExpectListAsync`・`ExpectRowsAsync`・`Range`・`ClickOrderIdAsync`・`AskDeleteAsync`・`OpenAndSearchAsync`・`BackAsync`・`OpenDetailAsync`）を使う。

### 1.5 段 2 の探り（流すのは段 2。段 1 ではアプリを起動していない）

段 2 の最初に、実アプリ（ケース 3）で次を確かめて報告する：(1) 「はい」の削除の要求が `LCK_M_U` で待つ（SQL の文に `UPDLOCK`・接続元がアプリ）、(2) T2 が B層の接続の後ろに並ぶ（待ちの種類を Orders に対して確かめる。`LCK_M_U` なら表を直す）、(3) T0 のコミットの後、画面が一覧を出し、`ERR-CONFLICT`・出荷済の行の有無が期待と同じ形で観測できる。
（4）**セッションのロック**：アプリのセッションは StateServer で、要求がセッションのロックを持つ。確認ダイアログの iframe が「はい」の後に別の要求（iframe 自身の GET・POST など）を出すか、それがセッションのロックで待つか（待つと、B層の要求と T2 の順が崩れる・要求が時間切れになる）を、ネットワークの要求の記録と DMV の待ちで確かめる。待って崩れるなら、止めて報告する（期待を弱めない）。崩れたら、1.2 の前提のどれかを書いて止まる。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけ。既存のケース（`OrdTfDetailScreenTests` の削除の完了・`ERR-CONFLICT`・出荷済・`ERR-NOTFOUND`・`DEC-ORD-23`・`28`・`81`・`93`〜`95` の型、`OrdTfScreenTests`）の期待は変わらない（`UOC_YesNoDialog_Yes_Click` の直しは、読み直しが `ERR-NOTFOUND` のときに `ERR-CONFLICT` の行を足すことだけで、読み直しが成功する既存のケースと、`ERR-CONFLICT` で止まっていない `ERR-NOTFOUND` のケースに触れない）。**変わるケースは無い**ので、`Expectation-Change:` は要らない。段 2（足した後）と段 4（実装の後）に、`OrdTfDetailScreenTests` と `OrdTfScreenTests` の既存のケースを全件流して、1 件も落ちないことを確かめる。

## 3. 決定記録の洗い出し

| ID | 当たるか | 使うケース・理由 |
| --- | --- | --- |
| DEC-ORD-104（詳細の読み込み・削除の `ERR-NOTFOUND` で戻るとき、保持したページが無くなっていたら最終ページ。保持するページ番号も最終ページ） | 当たる | CU-1（読み込み）・CU-2（削除） |
| DEC-ORD-105（削除が (i) `ERR-CONFLICT`・(ii) 出荷済の `ERR-BIZ` で止まり、読み直しで受注が消えていたとき。(i) は `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行〔順は問わない〕、(ii) は `ERR-NOTFOUND` の 1 行。出荷済のエラーは出さない） | 当たる | CU-3（(i)）・CU-4（(ii)） |
| DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態で戻る） | 当たる | CU-1〜CU-4 |
| DEC-ORD-23・06・96（最終ページ・保持ページ番号の直し・帳票の同じ形） | 当たる（104 の理由） | CU-1・CU-2 |
| DEC-ORD-78・81（出荷済の受注は削除できない。出荷済で止まったら詳細を最新に読み直す） | 当たる | CU-4 |
| DEC-CMN-08（ページ番号の入力欄には今のページ番号を出す） | 当たる | CU-1・CU-2（`#pageNo` の値） |
| DEC-CMN-17（一覧へ戻ったときの操作の結果の知らせを、次の操作で残さない） | 当たる | CU-1〜CU-4（戻った後に開いた詳細・一覧に古い行が残らない） |
| DEC-ORD-93〜95・102（編集の保存の同じ形） | 当たらない | 範囲外（編集）。理由づけの参考（105 が編集とそろえた） |
| DEC-ORD-80（出荷済かつ版が古いときの先後は定めない） | 当たらない | CU-3 は出荷日を設定しない、CU-4 は版を変えない |
| DEC-CMN-01（メッセージは文言で定める） | 当たる | 文言で確かめるすべて |

## 4. 画面の E2E（`OrdTfDetailScreenTests` に足す。既存のケースは変えない）

共通の前提：`[SetUp]` でログイン（既存）、テストが入れたデータ（2198 年）を使う。「K」はテストが入れた顧客。`i 番目` は `NewOrdersSequence`（受注日 = `2198/01/01` + i 日）の i 番目（1 から）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。一覧の検索は `OpenAndSearchAsync(k)`。**「戻った一覧」の確かめ**：`#orderList` が見える・`#orderId` が無い（待ちは `Long`）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| CU-1 | 詳細_読み込みのERR_NOTFOUNDでページが無くなっていたら最終ページ（TestCase：確認＝前へ／復帰） | EV-ORD-201 手順 1, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-104（DEC-ORD-23・96 と同じ最終ページ・保持するページ番号も最終ページ）, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件（i = 1〜41。**3 ページ**：「3 / 3 ページ」の 1 行 = i = 1） | `OpenAndSearchAsync(k)` → `#btnPageLast`（「3 / 3 ページ」・「全 41 件」。1 行 = i = 1）→ その行の受注 ID を選ぶ（`ClickOrderIdAsync(0)`。詳細。`#orderId` = i = 1 の受注 ID）→ **テストがその受注を `DeleteOrder` で消す** → **詳細を再読み込みする**（`page.ReloadAsync()`。詳細の読み込みが `ERR-NOTFOUND`）→ 戻った一覧で、**TestCase「前へ」なら `#btnPagePrev`／「復帰」なら下の手順 R** | 戻った一覧：`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行（`text-danger`。ほかの行・種類が無い）。`#CustomerID` = K、**`#pageInfo` = 「2 / 2 ページ」**、`#totalCount` = 「全 40 件」、一覧 20 行（i = 21 から i = 2）、`#pageNo` = `2`（1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる）。**TestCase「前へ」：続けて `#btnPagePrev`**：`#pageInfo` = 「1 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行（i = 41 から i = 22）、`#messageArea` が空（**画面が保持するページ番号〔ViewState の `PPageNo`〕が最終ページ〔2〕に直っていること**。「3」のまま残ると「前へ」で 2 ページ目になる。DEC-CMN-17 で、知らせは次の操作で消える）。**TestCase「復帰」（手順 R。Session に保持したページを見る。「前へ」は ViewState しか読まず、Session の値は `?back=1` の復帰でしか使われないので、別の TestCase にする）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20。i = 41 の `2198/02/11` より新しい。総件数 60・3 ページ〕）→ **一覧の行の受注 ID を選ぶ**（`ClickOrderIdAsync(0)`。画面は 2 ページ目のままで先頭行 = i = 21。受注 ID の選択は一覧状態を書き換えない）→ `BackAsync()`（`#btnBack`。`?back=1`）→ `#pageInfo` = 「2 / 3 ページ」、`#totalCount` = 「全 60 件」、一覧 20 行（i = 41 から i = 22）、`#pageNo` = `2`、`#messageArea` が空（**Session に保持したページが最終ページ〔2〕に直っていること**。「3」のままの実装は「3 / 3 ページ」になり、ここで落ちる） | ケース 1 は一覧の行を選ぶ**前**に受注を消し、選んだ要求が `ERR-NOTFOUND` で戻る。ケース 3 の受注 ID の選択は一覧のポストバックの後に詳細へ Redirect する作りで、受注が無いと詳細の URL が見えないまま一覧へ戻る（`ClickOrderIdAsync` の待ちが合わない）ので、**既存の 8（`詳細_存在しない受注は一覧へ戻りエラーを表示する`）と同じ、詳細を開いてから消して再読み込みする形**にした。保持するページ番号は、ケース 1 の hidden（`PPageNo`）がケース 3 では ViewState（`PPageNo`。一覧の `UOC_FormInit` が `ExecuteSearch` → `RetainPage` で設定）、Session は `OrdTfListState`（`RetainPage` が保存）。受注 ID の選択がどちらも書き換えないことは、実装（`UOC_btnOpenGo_Click` は URL を返すだけ）を読んで確かめた |
| CU-2 | 削除_ERR_NOTFOUNDでページが無くなっていたら最終ページ（TestCase：確認＝前へ／復帰） | EV-ORD-203 手順 4, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-104, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | CU-1 と同じ（K の受注 41 件） | `OpenAndSearchAsync(k)` → `#btnPageLast`（「3 / 3 ページ」）→ その行の受注 ID を選ぶ（詳細。`#orderId` = その受注 ID）→ **テストがその受注を `DeleteOrder` で消す** → `DeleteAsync()`（`#btnMain1` → 確認 → 「はい」。「はい」で DB を見て `ERR-NOTFOUND`）→ 戻った一覧で、**TestCase「前へ」なら `#btnPagePrev`／「復帰」なら CU-1 の手順 R** | CU-1 と同じ（一覧が戻る・`#messageArea` が (エラー, MsgNotFound) の 1 行だけ〔`MsgConflict`・`MsgShipped` を含まない〕・「2 / 2 ページ」・「全 40 件」・20 行〔i = 21〜2〕・`#pageNo` = `2`。TestCase「前へ」は続けて「1 / 2 ページ」・「全 40 件」・i = 41〜22・`#messageArea` が空。TestCase「復帰」は CU-1 の手順 R と同じ期待） | ケース 1 の CU-2 は `#btnMain1`（`window.confirm`・1 回の POST）。ケース 3 は確認ダイアログの 2 回のポストバック（既存の `DeleteAsync` が両方を待つ）。既存の 22 相当（`削除_既に消されていたらERR_NOTFOUNDで一覧へ戻る`。2 ページ目の途中の 1 件。ページは減らない）と違い、最後のページの最後の 1 件を消してページを減らす |
| CU-3 | 削除_ERR_CONFLICTで止まり読み直しで受注が消えていたらERR_NOTFOUNDとERR_CONFLICTの2行で一覧へ戻る | EV-ORD-203 手順 4, ERR-CONFLICT, ERR-NOTFOUND, DEC-ORD-105（(i)）, DEC-ORD-28, DEC-ORD-81, DEC-CMN-17, 規約：画面共通（同時に当たるメッセージ） | K の受注 25 件（i = 1〜25。i = 5 の受注 `t` に**明細 1 行**。一覧状態が観測できるよう 2 ページ目を使う。`t` は未出荷・`RowVersion` は作ったまま） | `OpenAndSearchAsync(k)` → `#btnPageNext`（「2 / 2 ページ」・「全 25 件」）→ 先頭行（`t`）の受注 ID を選ぶ（詳細。`#orderId` = `t`）→ `AskDeleteAsync()`（`#btnMain1`。確認ダイアログが出る。DB は読まない）→ **仕掛け（1.2・1.4）**：`DeleteRace.BeginAsync(t, Conflict)` → 確認の「はい」を **`NoWaitAfter` で押す**（応答は待たない）→ `WaitForDeleteRequestAsync()` → `QueueRemovalAsync()` → `ReleaseAsync()` → 結果を待つ。**続けて**、残った受注の詳細を直接開く（`OpenDetailAsync` に i = 4 の受注 ID）→ `BackAsync()` | 仕掛けの 3 つの確かめ（1.2）が通る。**一覧が表示される**（`#orderList` が見える・`#orderId` が無い）。`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound), (エラー, MsgConflict))`（**2 行**。同じ種類の中の順は問わない。`ExpectRowsAsync` の 1 対 1 の対応で、行が足りなくても多くても落ちる）。保持された一覧状態で戻る：`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 24 件」、一覧 4 行（i = 4 から i = 1）。**続けて**：開いた詳細は `#orderId` = i = 4 の受注 ID で、`#messageArea` が空（**運んだエラーが次の詳細に残らない**）。`BackAsync()` の後の一覧は、`#messageArea` が空・`#CustomerID` = K・「2 / 2 ページ」・「全 24 件」・4 行（**古い 2 行が戻った一覧にも残らない**） | **新しい**。ケース 1 の CU-3 との違い：(a) 削除の要求は確認の「はい」のポストバック（2 回目）。T0 は 1 回目〔確認が出る〕の後に組む。(b) 「はい」の押し方は `NoWaitAfter`（既存の `AnswerAsync` は応答を待つので使えない）。(c) 戻り先への運び方は Session（`OrdTfListState.PutMessages`）で、ケース 1 の TempData と違うが、期待は同じ（仕様と規約から）。(d) 期待に `CountOrders`・`CountDetails` は書かない（ケース 1 の承認の指摘のとおり。`ReleaseAsync` の確かめで足りる） |
| CU-4 | 削除_出荷済のERR_BIZで止まり読み直しで受注が消えていたらERR_NOTFOUNDの1行で一覧へ戻る | EV-ORD-203 手順 4, ERR-BIZ, ERR-NOTFOUND, DEC-ORD-105（(ii)）, DEC-ORD-78, DEC-ORD-81, DEC-ORD-28, DEC-CMN-17, 規約：画面共通 | CU-3 と同じ（K の受注 25 件。`t` は未出荷で明細 1 行） | CU-3 と同じ手順で、**仕掛けを `DeleteRace.BeginAsync(t, Shipped)`**（T0 が受注の出荷日だけを設定して書き込みロックを持つ。`RowVersion` は変えない）にする。続けての詳細・`BackAsync()` も同じ | 仕掛けの 3 つの確かめ（1.2）が通る。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**（**出荷済のエラー `MsgShipped` を出さない**。1 対 1 の対応で、足りなくても多くても落ちる）。保持された一覧状態で戻る：`#CustomerID` = K、「2 / 2 ページ」、「全 24 件」、一覧 4 行（i = 4 から i = 1）。続けての詳細・一覧は CU-3 と同じ（`#messageArea` が空） | **新しい**。既存の 23 相当（出荷済で止まり詳細に留まる。受注はある）と違い、読み直しの前に受注が消える。期待が 1 行で、早く消した道（既存の `削除_既に消されていたらERR_NOTFOUND…`）でも同じ表示になるので、**仕掛けの確かめ（1.2 の 3 点）が必須**。CU-3 から写した所は、`Shipped` の仕掛けと、期待の行（2 行 → 1 行）だけが違う。ほかは 1 件ずつ突き合わせた |

### 4.1 数

- **追加：E2E 4 メソッド・6 テストケース**（CU-1・CU-2 が各 2 ケース〔「前へ」＝ViewState、「復帰」＝Session〕、CU-3・CU-4 が各 1 ケース。すべて `OrdTfDetailScreenTests`）。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 4 ケースの「根拠」はすべて仕様の ID（`EV-*`・`ERR-*`・`DEC-*`）。**仕様に無い期待は無い**（ページは `DEC-ORD-104`、入力欄 `#pageNo` の値は `DEC-CMN-08`）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 詳細の読み込みの `ERR-NOTFOUND` で戻る道の、保持したページが無いとき以外 | 既存のケース（8・9・10 相当）が守る |
| 復帰（`#btnBack`）でページが無くなる道・削除の完了でページが無くなる道 | 既存のケースが守る（`DEC-ORD-23`） |
| 削除が `ERR-CONFLICT`・出荷済で止まり、読み直しが成功する道（受注が残る） | 既存のケースが守る |
| 出荷済かつ版が古い受注の削除（先後） | `DEC-ORD-80`：定めない |
| 削除が止まり、読み直しの前に受注が消えて、ページも無くなる組み合わせ | 組み合わせの全パターンは作らない。ページの道は CU-1・CU-2、メッセージの道は CU-3・CU-4（復元は同じ処理を通る） |
| 編集・出荷・帳票の同じ形（`DEC-ORD-93`〜`96`・`102`） | 範囲外（別の回で作成済み） |
| 詳細の削除の「いいえ」・「×」の後の確かめ | 既存のケースが守る（変えない） |

## 6. 仕様の決定（人に上げる）

**0 件。** この回で仕様から決められないこと・規約から決められないことは見つからなかった（`DEC-ORD-104`・`105` が期待を決めている）。受注を消す仕掛けは、ケース 1 と同じく実装にも DB にも手を入れずに作れるので、選択肢を並べる決定には上げない（テストの作り方＝実装の決定。7 章）。

## 7. 実装の決定（人に上げない。計画に書く）

1. **受注を消す仕掛け**：DB のロックの待ち行列（1.2・1.4）。**テストの補助だけ**（`DeleteRace.cs`・`TestData.OpenConnection`。`AppHost.AppProcessId` は作成済み）。実装・DB・B層を変えない。
2. **段 4 の直しの形**（`Aspx\OrdTf\OrdTfDetail.aspx.cs` の `UOC_YesNoDialog_Yes_Click`）：削除が失敗し、最新の読み直しが `ERR-NOTFOUND` のとき、`ERR-NOTFOUND` に加えて、止まった理由が `ERR-CONFLICT`（`rv.ErrorMessage == OrdTfBusiness.MsgConflict`）のときだけその行も一覧へ運ぶ（出荷済の `ERR-BIZ` は運ばない）。運び方は、既存の `UOC_FormInit` の `OrdTfListState.PutMessages(OrdTfListState.ErrorKey, errors.ToArray())`（DEC-ORD-93 の形）に合わせる。
3. **ページが無くなる道（CU-1・CU-2）**：今の一覧の復帰（`UOC_FormInit` の `?back=1`）は B層が最終ページにするので、実装が通る見込み。最初から通るなら、壊す確かめで効くことを確かめる（8 章）。**ケース 3 は保持するページ番号が 2 か所**（ViewState の `PPageNo`＝「前へ」が読む、Session の `OrdTfListState.PageNo`＝復帰が読む）。壊し方ごとに落ちる行が違う。
4. **分離レベル・ビュー**：変えない。`.aspx` を変えないので `aspnet_compiler` は要らない。

## 8. 段 2 の確かめ方（予定）

- **Red**：CU-3 は、今の実装が `ERR-NOTFOUND` の 1 行だけを運ぶので、`ExpectRowsAsync` の行の数（2 行を期待、1 行）で落ちる見込み。落ち方の例（`But was:` など）を報告に書く。
- **最初から通りうるケース**：CU-4（今の実装が `ERR-NOTFOUND` の 1 行だけ）、CU-1・CU-2（今の復帰が B層で最終ページにするため。見込み。確かめていない）。**通ったケースは、実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめる**（`TESTING.md` 4）：
  - CU-4：`UOC_YesNoDialog_Yes_Click` の読み直しの失敗のとき、止まった理由のエラーも常に運ぶ形に壊す → `ExpectRowsAsync` の行の数で落ちること。
  - CU-1・CU-2（壊し方ごとに落ちる行）：
    - 復帰で復元したページを使わず 1 ページ目にする形（`UOC_FormInit` の `pageNo = 1`）→ 戻った一覧の「2 / 2 ページ」で落ちる（両 TestCase）。
    - ViewState の `PPageNo` に元のページ（3）を残す形（`ExecuteSearch` の後に `this.PPageNo = st.PageNo`）→ TestCase「前へ」が、「前へ」の後の「1 / 2 ページ」で落ちる。「復帰」は通る（Session は別）。
    - Session にだけ元のページ（3）を保持する形（`RetainPage` の `Save` に渡す `PageNo` だけを復元前の値にする）→ TestCase「復帰」が、足した受注の後の復帰の「2 / 3 ページ」で落ちる（「3 / 3 ページ」）。「前へ」は通る。
- **段 4 の後に確かめる壊し方**（CU-3 が段 4 の前で Red のため）：運んだ知らせを次の要求まで残す形 → 「続けて」の落ちる行を確かめる。
  - 一覧の `UOC_FormInit` で、`TakeMessage` の後に Session のキーを戻す（例：`OrdTfListState.PutMessages(ErrorKey, error)`）→ 復帰した一覧（`BackAsync` の後）の `#messageArea` が空の期待で落ちること。
  - 運んだ行を詳細向けの入れ物（`OrdTfDetailNotice.Put(true, …)`）にも積む → 次の詳細の `#messageArea` が空の期待で落ちること。
  - 段 2 の報告・段 4 の報告に、落ちた行（行番号）と落ち方の例を書く。
- **探り**（1.5）：ケース 3 の実アプリで仕掛けの 3 点を確かめる。
- **既存のケース**：足した後に、`OrdTfDetailScreenTests` と `OrdTfScreenTests` の既存のケースを全件流す（2 章の結論の実測）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs`（CU-1〜CU-4 を足す）・`DeleteRace.cs`（新規）・`TestData.cs`（`OpenConnection` を足す）。`MessageRows.cs`・`SubmitGuard.cs`・`AppHost.cs` は変えない。

## 9. 段 2（Red）の結果（実装役。2026-12-12）

### 9.1 1.5 の探り（ケース 3 の実アプリ。仕掛けは仕様のとおり働いた）

- (1) 「はい」の削除の要求が、T0 の書き込みロックを `LCK_M_U` で待つ（`blocking_session_id` = T0・SQL の文に `UPDLOCK`・接続元が `AppHost.AppProcessId`・ちょうど 1 件）：CU-3・CU-4 で成立（`WaitForDeleteRequestAsync` の確かめが通った）。
- (2) T2 の `DELETE FROM Orders` は B層の接続の後ろに並び、待ちの種類は **`LCK_M_X`**（ケース 1 と同じ。`LCK_M_U` ではない）。1.4 の表に書いた。
- (3) T0 のコミットの後、画面が一覧を出す：CU-3 は `ERR-NOTFOUND` の 1 行（`ERR-CONFLICT` が無い）、CU-4 は 1 行。`ReleaseAsync` の「T2 が 1 行を消した」も通った。
- (4) セッションのロック：CU-4 で、ページの要求を記録して確かめた（一時的に記録を足して流し、戻した）。**「はい」の後に出た要求は、親ページの POST `OrdTfDetail.aspx?id=…` が 1 つだけ**。確認ダイアログの iframe（`myYesNoMessageDialog.aspx`）の GET は、ダイアログを出したとき（「はい」の前）に済んでいて、「はい」の後に iframe が出す別の要求は無かった。したがって、待ちの間にセッションのロックで待つ別の要求は無い。POST の応答は、T0 のコミットの後に返った（待ちを含めて約 0.8 秒）。
- 前の確かめ：ケース 1 の段 2 で ASP.NET State Service が無く止まった。ケース 3 の確かめは、起動後（03:05 以降）。

### 9.2 Red の落ち方（足した 6 テストケース）

| ケース | 結果 | 失敗の行と実際の値 |
| --- | --- | --- |
| CU-3 | **失敗（Red）** | `OrdTfDetailScreenTests.cs` の `DeleteVanishedAsync`（行 1403。戻った一覧の `ExpectRowsAsync(…, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。仕掛けの確かめ（1.2 の 3 点）が通ってからの、意図した行 |
| CU-4 | **最初から通った**（見込みどおり） | 9.3 で壊して確かめた |
| CU-1「前へ」「復帰」・CU-2「前へ」「復帰」 | **最初から通った**（見込みどおり。今の復帰が B層で最終ページにする） | 9.3 で壊して確かめた |

### 9.3 壊す確かめ（`Aspx\OrdTf\OrdTfDetail.aspx.cs`・`OrdTf.aspx.cs` を 1 か所ずつ一時的に壊し、Web を組み直して流し、戻した）

| 壊した箇所 | 流したケース | 結果と落ちた行（`OrdTfDetailScreenTests.cs`）・落ち方の例 |
| --- | --- | --- |
| `UOC_YesNoDialog_Yes_Click` の読み直しの失敗で、止まった理由のエラーも常に運ぶ（`PutMessages(ErrorKey, latest.ErrorMessage, rv.ErrorMessage)`） | CU-4 | 失敗。`DeleteVanishedAsync` の**行 1403**（戻った一覧の行の数）：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 出荷済の受注は削除できません。]）` |
| `UOC_FormInit` の復帰で復元したページを使わず 1 ページ目にする（`pageNo = 1`） | CU-1 ×2・CU-2 ×2（4 件） | 全件失敗。`ExpectLastPageReturnAsync` の**行 1309**（戻った一覧の `#pageInfo` が「2 / 2 ページ」の期待）：`But was: '1 / 2 ページ'` |
| 復帰の後に ViewState の `PPageNo` だけ元のページ（3）を残す（`ExecuteSearch(pageNo)` の後に `this.PPageNo = st.PageNo`） | CU-1 ×2・CU-2 ×2 | 「前へ」の 2 件が失敗。`ExpectLastPageReturnAsync` の**行 1316**（「前へ」の後の `#pageInfo` が「1 / 2 ページ」の期待）：`But was: '2 / 2 ページ'`。「復帰」の 2 件は通った（Session は別）。仕様のとおり |
| Session にだけ元のページ（3）を保持する（`RetainPage` の `Save` の `PageNo` に復元前の値） | CU-1 ×2・CU-2 ×2 | 「復帰」の 2 件が失敗。`ExpectLastPageReturnAsync` の**行 1327**（足した受注の後の復帰の `#pageInfo` が「2 / 3 ページ」の期待）：`But was: '3 / 3 ページ'`。「前へ」の 2 件は通った。仕様のとおり |

- 戻した後：`OrdTfDetail.aspx.cs` は md5 `8b5be72c8cfdced1dc758128d08ff0f1`、`OrdTf.aspx.cs` は md5 `b663515e98055565221b46f74c04f6ba`（壊す前と同じ。`git status` の差なし）。更新時刻を今にして Web を組み直した（エラー 0 件）。`.aspx` は変えていないので、`aspnet_compiler` は要らない。
- **CU-3 の「続けて」を落とす壊し方**（運んだ知らせを次の要求まで残す形。8 章）は、CU-3 が段 4 の前で Red のため、段 4 の後に確かめる。

### 9.4 全件の流し（`WebForms_Sample.E2ETests` の全体。`--list-tests` は 338 件＝既存 332 件＋足した 6 件）

- **VM の再起動（03:45）を挟んで、止まる前の流し（03:18〜03:39。32 回のうち 16 回まで、すべて合格〔CU-3 の意図した失敗だけ〕）は無効とし、再起動の後の状態で全件をやり直した**。止まったのは 16 回目の後、17 回目の起動の前後（記録は 03:39 の確かめまで。17 回目〔`OrdTfEditScreenTests`〕を起動した可能性があり、司令役が消した取り残しの行〔商品 1658〜1660・顧客 UFKJV・MEJNH・配送業者 670・社員 524〕は、その回のテストのデータと見られる。確かめてはいない）。止まった時点の実装は壊す確かめの後に戻した状態で、md5 は 8b5be72c8cfdced1dc758128d08ff0f1・b663515e98055565221b46f74c04f6ba のまま（再起動の後に確かめた）。
- 全件の流し（やり直し）：**2026-12-12 22:45:01〜23:27:24**（この VM の時計。再起動で 03 時台から 22 時台へ戻った）。32 回（`OrdTfScreenTests` 94 件を 9 回・`OrdTfDetailScreenTests` 50 件を 5 回・`OrdTfEditScreenTests` 99 件を 9 回・`OrdTfReportScreenTests` 27 件を 3 回・`OrdTfShipScreenTests` 68 件を 6 回）。回ごとの `--list-tests` の件数は計画と一致し、合計は 338 件で重なりも欠けも無い。
- 結果：**338 件中 336 件合格・失敗 2 件（別の理由）**：
  - CU-3（意図した Red）が 1 件失敗（`行の数が違う（期待 2：…／実際 1：…）`）。
  - `OrdTfReportScreenTests` の `帳票_存在しない受注で保持された一覧状態で一覧へ戻る("#btnDelivery","delivery")` が 1 回失敗：`System.InvalidOperationException : コレクションが変更されました。列挙操作は実行されない可能性があります`（`OrdTfReportScreenTests.cs` の `AssertReportRequest`〔行 130〕が、ページの要求の記録の `List` を数えている間に別の要求が足されるテストの側の競合）。**揺れ**。同じ 1 件だけを続けて 2 回流して、1 回失敗・1 回合格（流した直後の再実行は 23:27 に失敗、23:28 に合格）。再起動の前の全件の流し（03:23）では同じケースが合格していた。このケースと ViewState・Session の変更は無関係で、触っていない（段 2 の変更は詳細のテストと補助だけ）。報告に書く。
- 揺れ以外の記録：全件の流しの 6・13・14・18 回目の起動に、テストの実行時間（30 秒前後）より長い 3〜4 分の待ちがあった（出力が止まっていて、ツールの 2 分の上限でバックグラウンドへ移った。二重起動なし。外の E2E・外の組み立ては無し。待った後は正常に完了）。起動の待ちの原因は確かめていない。
- 外の E2E・外の組み立ては、各回の前後で 0 件（途中に始まったもの無し）。メモリの空きは約 10 GB。件数の前後：始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。流しの前〔22:45〕・後〔23:27〕）。残ったテストのデータは無い（流しの後の件数で確かめた）。

## 10. 段 4（Green）の結果（実装役。2026-12-12〜13）

- 直したのは `Aspx\OrdTf\OrdTfDetail.aspx.cs` の `UOC_YesNoDialog_Yes_Click` の 1 か所（削除が止まり、最新の読み直しが `ERR-NOTFOUND` のとき、止まった理由が `ERR-CONFLICT`〔B層のメッセージ `OrdTfBusiness.MsgConflict`〕なら、`ERR-NOTFOUND` に加えて `ERR-CONFLICT` も `OrdTfListState.PutMessages` で一覧へ運ぶ。出荷済の `ERR-BIZ` は運ばない）。BOM・CRLF は保った。テスト・B層・`.aspx`・マスタ・Web.config は変えていない。計画：[docs/plan/test3-testfirst-OrdTfDetailCatchup-webforms.md](../plan/test3-testfirst-OrdTfDetailCatchup-webforms.md)。
- 足した 6 ケース（CU-1・CU-2 が各 2 ケース、CU-3、CU-4）は **6 件すべて合格**（23:34）。

### 10.1 段 4 の後の壊す確かめ（実装を 1 か所ずつ一時的に壊し、Web を組み直して流し、戻した）

| 壊した箇所 | 流したケース | 結果と落ちた行（`OrdTfDetailScreenTests.cs` の `DeleteVanishedAsync`）・落ち方の例 |
| --- | --- | --- |
| `UOC_YesNoDialog_Yes_Click`：止まった理由を問わず `ERR-CONFLICT` 側の行を常に運ぶ（`if (rv.ErrorMessage == MsgConflict)` を外す） | CU-3・CU-4 | CU-4 だけ失敗、CU-3 は通った。**行 1403**（戻った一覧の行の数）：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 出荷済の受注は削除できません。]）` |
| 一覧の `UOC_FormInit`：`TakeMessage` で取り出したエラーを、そのまま Session に戻す（運んだ知らせを次の要求まで残す） | CU-3・CU-4 | 両方失敗。**行 1413**（`BackAsync()` の後の一覧の `#messageArea` が空の期待）。CU-3：`期待 0：／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。]`、CU-4：`期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]` |
| `UOC_YesNoDialog_Yes_Click`：運んだ行を詳細向けの入れ物（`OrdTfDetailNotice.Put(true, latest.ErrorMessage)`）にも積む | CU-3・CU-4 | 両方失敗。**行 1411**（次の詳細の `#messageArea` が空の期待）：`期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]`。上の壊し方（行 1413）とは別の行 |

- 戻した後：`OrdTfDetail.aspx.cs` は直した版（md5 `485621eb633b0eca161c1214e6d2d290`）、`OrdTf.aspx.cs` は壊す前（md5 `b663515e98055565221b46f74c04f6ba`）。`git diff` は `OrdTfDetail.aspx.cs` の追加 5 行・削除 1 行（`Yes_Click` の分岐 4 行と更新履歴 1 行）だけ。更新時刻を今にして Web を組み直した（エラー 0 件）。
- 各壊し方の前に、プロセス・件数・メモリの確かめを、起動と別のコマンドで行った。1 回目の壊し方の最初の起動は、ツールの時間切れ（`timeout 170`）で結果が出なかったので（起動の待ちが 3 分を超えた。下の「起動の待ち」）、`timeout 400` に直して流し直した。

### 10.2 全件の流し（338 件）

- 2026-12-12 23:40:48〜2026-12-13 00:13:20（この VM の時計）。32 回（段 2 と同じ分け方・同じ件数）。各回の起動の時刻・終わりの時刻は回ごとに記録した（後述の遅れを除き、起動から約 3〜80 秒で終わった）。
- 結果：**338 件中 337 件合格・失敗 1 件（既存の揺れ。流し直して合格）**。各回の出力（32 回分）を数え直した：失敗の合計 1・合格の合計 337・件数の合計 338（回ごとの合計が 338 件）。初めの記録の「336 件・失敗 2 件」は、段 2（9.4。CU-3 の Red と揺れで失敗 2 件）の数え方を写した誤りだった：
  - `OrdTfReportScreenTests.帳票_存在しない受注で保持された一覧状態で一覧へ戻る("#btnDelivery","delivery")` が 1 回失敗（00:04）：`System.InvalidOperationException : コレクションが変更されました`（テストの側の `AssertReportRequest` の競合。段 2 で記録した既存の揺れ。直さない）。同じケースを流し直すと**合格**（00:13）。
  - **足した 6 件は全件合格**。全体のほかの失敗は無し（意図した Red だった CU-3 も合格）。
- 起動の待ち（r1）：この回の全件の流しでは、起動の待ちの遅れは出なかった（32 回すべて、起動から終わりまで 20〜80 秒）。壊す確かめの 1 回目の流し（23:34:49。CU-3・CU-4）だけ、`dotnet test` の起動に 3 分を超える待ちがあった。外の作業は無し。
- 外の E2E・外の組み立ては、各回の前後で 0 件（途中に始まったもの無し）。メモリの空きは約 10 GB。件数の前後：始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。流しの前〔23:40〕・後〔00:13〕）。残ったテストのデータは無い。
