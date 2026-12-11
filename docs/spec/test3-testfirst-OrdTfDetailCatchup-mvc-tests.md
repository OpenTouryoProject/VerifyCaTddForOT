# テスト仕様：受注詳細を DEC-ORD-104・105 に合わせる・ケース 1 OrdTfDetailCatchup（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-101` 手順 3・`201`・`203`・`206`）・`HLD/Common.md`（7 節）・`HLD/UI_FlowList.md`（F-2・F-4）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-02`・`06`・`22`・`23`・`28`・`78`・`81`・`93`〜`96`・`102`・`104`・`105`）・`LLD/Decisions/Common.md`（`DEC-CMN-01`・`08`・`17`）を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」（最後の変更は 5d35a59）、スキル `opentouryo-test-e2e-web`、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfDetailCatchup.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は 4 章の「写し元との違い」で 1 件ずつ突き合わせた）：同じケース 1 の [受注詳細](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)（22・17・27 の形）と、ケース 5 の [受注詳細](./test3-testfirst-OrdTfDetailCase5-winforms-tests.md)（T-4・DEL-12・DEL-14・DEL-15 の考え方。Web には中継が無いので仕掛けは別）。決定のレポート：[test3-testfirst-OrdTfDetailCatchup-decisions.md](./test3-testfirst-OrdTfDetailCatchup-decisions.md)（司令役が書く）。

対象：受注詳細（`SC-ORD-02`）の読み込み（`EV-ORD-201` 手順 1）と削除（`EV-ORD-203` 手順 4）が止まって受注一覧へ戻るときの、(a) 保持したページが無くなっていたときの最終ページ（`DEC-ORD-104`）、(b) 削除が `ERR-CONFLICT`・出荷済の `ERR-BIZ` で止まり、最新の読み直しの前に受注が消えていたときのメッセージ（`DEC-ORD-105`）。
範囲外は対象の仕様のとおり（ケース 5・2・3、ほかの画面、`SC-ORD-03`〜`05`、Windows Forms、`_Layout.cshtml`・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-201`（手順 1）・`203`（手順 4）・`206`、`ERR-NOTFOUND`・`ERR-CONFLICT`・`ERR-BIZ`（共通仕様 7 節）、画面遷移 F-2・F-4、決定記録（`DEC-ORD-06`・`23`・`28`・`78`・`81`・`93`〜`96`・`102`・`104`・`105`、`DEC-CMN-08`・`17`）、規約（「画面共通」の同時に当たるメッセージ）。
> **決めた者**：`DEC-ORD-104`・`105` は代行（決定記録の「出どころ」のとおり）。この回で人に上げた仕様の決定は **0 件**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`MVC_Sample\MVC_Sample.E2ETests\`）。テストの補助 1 つ（新規 `DeleteRace.cs`）と、`TestData.cs` に接続を開く口を 1 つ、`AppHost.cs` に起こしたアプリのプロセスの ID を読む口を 1 つ足す。ケースは作成済みの `OrdTfDetailScreenTests` に足す（新しいクラスを作らない。1.4 の補助は別ファイルのクラスで、テストのコードの写しは出ない）。
- **P層の直し**（`Controllers\OrdTfController.cs` の `Delete`）は段 4。段 2 の土台は不要（ビルドも画面も既にある。新しいケースは既存の要素を使う）。**B層・SQL・`Shared\` は変えない**（B層に足りないものは見つからなかった：`OrdTfDelete` は `ERR-CONFLICT`・`ERR-BIZ`・`ERR-NOTFOUND` を分けて返し、`OrdTfDetail` は無い受注を `ERR-NOTFOUND` で返す。B層のテストは足さない）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。
- 表示のメッセージ・文言は、既存の定数（`OrdTfDetailScreenTests` の `MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`「他の利用者によって更新されています。最新の内容を読み込み直してください。」・`MsgShipped`「出荷済の受注は削除できません。」。共通仕様 7 節・`DEC-ORD-78`）を使う。削除の確認の文言は「受注 ID nnn を削除します。よろしいですか？」（`EV-ORD-203` 手順 1。**承認する**。確認ダイアログは `page.Dialog` で受ける）。
- **データを書き換えるテスト**（削除。1.4 の仕掛けは受注・明細の行ロックを取る）は、**テストが自分で作った受注・明細・顧客だけ**を書き換える・消す。Northwind2 の既存の受注（830 件）は書き換えない・ロックしない。後片付けは落ちても行う（`TearDown` の `CleanUp`。1.4 の補助も落ちたときにロックを手放す）。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21 件。受注 ID の最大 11077 は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章。足すだけ。トレーラー `Expectation-Change:` は要らない）。

## 1. テストが固定する契約と、受注を消す仕掛け（実装の決定。振る舞いは変えない）

### 1.1 画面の id・class（既存のとおり。変えない）

`#orderList`・`#orderId`・`#messageArea`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（削除）・`#btnBack`、一覧の行の受注 ID の `<a>`（1.2）。ケース 1 の受注詳細（`docs/spec/test3-testfirst-OrdTfDetailCase13-mvc-tests.md` 1 章）で決めたものを使う。**新しい id・class・URL は足さない**（P層の画面の見た目・要素は変えない）。

### 1.2 受注を消す仕掛け（調査の結論：実装も DB も変えずに、テストの側だけで作れる）

**求めるもの**：(i)(ii) の道は、「B層が削除を止めた後（`ERR-CONFLICT`・出荷済の `ERR-BIZ` を返した後）・詳細を読み直す前」に受注が消えるときだけ通る。ケース 1 は、削除と読み直しが **1 つの要求の中**（`Delete` アクションが `OrdTfDelete` を呼び、止まったら続けて `OrdTfDetail` を呼ぶ）で、20・21 回目の仕掛け（リダイレクトの間に Playwright の route で消す）も、ケース 5 の中継（`CountingProxy`）も使えない。

**使うもの（`Shared\Business\OrdTfBusiness.cs` の `UOC_OrdTfDelete`・`resource/Sql/OrdTfLockOrderShipped.sql` を読んで確かめた。B層は変えない）**：削除の B層は、トランザクションの最初に `Orders WITH (UPDLOCK, ROWLOCK) WHERE OrderID = @OrderID` で受注の行に更新ロックを取り（DEC-ORD-78 の出荷済の確かめ）、そのトランザクションの最後（業務例外でロールバックするとき）までロックを持つ。詳細の読み直しは、B層が閉じた**後**に始まる。**そこで、DB のロックの待ち行列で順番を作る**（別の接続を 2 本使う。どちらもテストが作った受注の行だけを触る）。

1. 接続 T0：トランザクションを開き、受注の行に更新を入れて**書き込みロック（X）を持ったまま**にする（(i) は `BumpOrder` 相当〔送料 `99.00`・`RowVersion + 1`〕、(ii) は `SetShippedDate` 相当〔出荷日だけ。`RowVersion` は変えない〕）。この後に確認の「はい」を押す（削除の要求の `rowVersion` は、T0 が更新する前に読み込んだ詳細の古い値）。
2. 削除の要求が B層に入ると、最初の `UPDLOCK` の読みが T0 のロックで**待つ**（`LCK_M_U`）。**待っていることを DMV（`sys.dm_exec_requests`）で確かめる**（条件で待つ。固定の時間は待たない）。
3. 接続 T2：`DELETE FROM Orders WHERE OrderID = @o` を非同期で送る。**B層の後ろの待ち行列に並ぶ**（T2 の要求が `LCK_M_X` で、`blocking_session_id` が B層の接続になる。これも DMV で確かめる）。
4. T0：自分の受注の**明細を削除して**（後片付けを単純にするため。Northwind2 には Orders を参照する外部キーが無く〔`sys.foreign_keys` は 0 行〕、明細が残っていても T2 の削除は止まらない。B層の明細の削除はロールバックされる）**コミット**する。T0 のロックが外れると、待ち行列の順（B層 → T2）で B層が先にロックを得て、**出荷日が設定された（(ii)）／版が更新された（(i)。削除の要求の版は古い）**受注を読み、`ERR-BIZ`・`ERR-CONFLICT` でロールバックし、ロックを手放す。その瞬間に T2 が受注を削除してコミットする。**詳細の読み直しはその後なので、受注は無い**（`ERR-NOTFOUND`。RCSI は off なので、T2 のコミットまで読み直しは待つ）。

- **実測（段 1。この VM の SQL Server）**：同じ順（T0 が X → B層役が `UPDLOCK` の読みで `LCK_M_U` 待ち → T2 が `DELETE` で `LCK_M_X` 待ち、`blocking_session_id` は B層役の接続 → T0 コミット）を、tempdb のグローバル一時表（Northwind2 は触らない）で流した。B層役は T0 のコミット後に行を読み（版は更新後）、ロールバックの後に T2 が削除を終え、一時表は 0 行になった。`Northwind2` の `is_read_committed_snapshot_on` = 0。**実アプリ（IIS Express と B層）での確かめは段 2 の最初の探りで行う**（1.5）。
- **仕掛けが働いたことを、テストで確かめる**（共通の観点。早く消すと `ERR-NOTFOUND` の道〔既存の 22・DEL-5 と同じ〕を通り、(ii) は期待が同じ 1 行で意図しない道でも通ってしまう）：
  - B層の削除の要求が、T0 のロックを `LCK_M_U` で待っていること（`blocking_session_id` = T0 の接続、SQL の文に `UPDLOCK` を含む）。**この時点で T2 はまだ無い**＝B層は受注が消える前に削除の最初の読みを始めている。
  - T2 が B層の接続の後ろで `LCK_M_X` を待っていること。
  - 解放の後、T2 の `DELETE` が **1 行**を消したこと（B層がロックを手放した後に受注が残っていた）。
  - (i) は、画面の 2 行（`ERR-CONFLICT` の行があること自体）が、B層が `OrderExists` で受注を確かめた後に消えた印にもなる。
  - **どれかが崩れたら、期待の Assert の前に、仕掛けが働かなかった理由が分かる文言で落とす**（`Assert.Fail`／`Expect` の前の `Assert.That(…, message)`）。**固定の時間を待って受注を消す形にしない**（B層が遅いと、削除の要求が届く前に消して意図しない道になる）。
- **仕掛けが壊れる条件（前提。段 2 の探りと、将来の変更で崩れたときに落ちる）**：(1) B層の削除の最初の文が `UPDLOCK` の読みであること（上の確かめで崩れたら落ちる）。(2) `Northwind2` が RCSI でないこと（補助が最初に `sys.databases` で確かめ、on なら仕掛けを組まずに落とす）。(3) テストの接続に `VIEW SERVER STATE` があること（この環境のテストの接続は持つ。実測）。(4) 全体がアプリの SQL のコマンド時間切れ（`FxSqlCommandTimeout` = 30 秒。`MVC_Sample\app.config`）より短く終わること（補助の各待ちは 5 秒で切り、全体で 30 秒を超えない）。

**検討して採らなかった案**（どれも実装か DB に手を入れる。この回では不要になった。手元の記録として）：

| 案 | 結果 | 手間 | 本番に残るか | 採らない理由 |
| --- | --- | --- | --- | --- |
| A. P層の `Delete` に、テストのときだけ効く差し込み口（読み直しの前のフック）を足す | 確実 | 実装に分岐を足す | 残る（無効化の仕掛けが要る） | 仕様に無い振る舞い・コードを本番に足す |
| B. DB の `AFTER DELETE`・`INSTEAD OF` のトリガーで消す | 不可 | — | DB に残る | 失敗した削除（0 件）ではトリガーの動きがロールバックで消える。別の接続の呼び出しは重い |
| C. 中継（プロキシ）を挟む | Web は B層を InProcess で呼ぶので、間に挟めない | 構成を変える | — | 使えない |
| D. 時間差（読み直しの前に固定の時間待って消す） | 不安定 | 小 | 残らない | 意図しない道で通る・揺れる（共通の観点で禁止） |

### 1.3 テストの補助への足し込み（`TestData.cs`・`AppHost.cs`。既存の呼び出しは変えない）

| 足すもの | 内容 |
| --- | --- |
| `TestData.OpenConnection()` | 接続を開いて返す（`ConnectionString` は `TestData` が持つので、同じ接続先に別の接続を張る補助が使えるように） |
| `AppHost.AppProcessId`（`AppHost.cs`） | `AppHost` が起こしたアプリのプロセス（`private static Process app`）の ID を読むだけのプロパティ。`DeleteRace` が `sys.dm_exec_sessions.host_process_id` と比べる。起こし方・停止は変えない |

既存の `NewCustomer`・`NewOrdersSequence`・`NewOrder`・`NewDetail`・`BumpOrder`・`SetShippedDate`・`DeleteOrder` を使う。

### 1.4 テストの補助 `DeleteRace`（新規。`MVC_Sample\MVC_Sample.E2ETests\DeleteRace.cs`）

`IAsyncDisposable` 相当（`Dispose` で後片付け。net48 の C# の範囲で書く）。1.2 の手順を部品にする。

| メンバ | 内容 |
| --- | --- |
| `BeginAsync(orderId, Mode)`（`Mode` = `Conflict`／`Shipped`） | RCSI が off であることを `sys.databases` で確かめる（on なら `Assert.Fail`）。T0 を開き、トランザクションを始め、受注の行を更新する（`Conflict`：`UPDATE Orders SET Freight = 99.00, RowVersion = RowVersion + 1 WHERE OrderID = @o`。`Shipped`：`UPDATE Orders SET ShippedDate = '2198-03-10' WHERE OrderID = @o`＝`RowVersion` は変えない）。書き込みロックが T0 に付いたまま |
| `WaitForDeleteRequestAsync()` | `sys.dm_exec_requests` と `sys.dm_exec_sql_text` で、`blocking_session_id` = T0 の接続・`wait_type` = `LCK_M_U`・SQL の文に `UPDLOCK` を含み、**接続元がアプリの IIS Express のプロセス（`sys.dm_exec_sessions.host_process_id` = `AppHost` が起こしたプロセスの ID）**である要求が**ちょうど 1 つ**になるまで待つ（50 ms ごと・最大 5 秒）。その接続の `session_id` を覚える。5 秒で崩れたら `Assert.Fail("B層の削除の要求が受注の行ロックの更新ロックで待っていない（…）")` |
| `QueueRemovalAsync()` | T2 を開き、`DELETE FROM Orders WHERE OrderID = @o` を非同期で送る。その要求が、待ちの種類 **`LCK_M_X`（Orders に対する実測値。段 2 の探りで確かめた。1.5・9.1）**で待ち、`blocking_session_id` が B層の接続になるまで待つ（最大 5 秒。待ちの種類が違うときは、種類の不一致が分かる文言で `Assert.Fail`。**`blocking_session_id` が B層の接続であることは必須**＝後ろに並んでいない T2 では、読み直しが先にロックを取る別の道に入る。崩れたら `Assert.Fail`） |
| `ReleaseAsync()` | T0 で `DELETE FROM [Order Details] WHERE OrderID = @o` を実行して**コミット**する。T2 の完了を待つ（最大 5 秒）。T2 が **1 行**を消したことを `Assert`（B層がロックを手放した後に受注が残っていた印。受注が消えたことの保証はこれで足りるので、CU-3・CU-4 の期待に `CountOrders`・`CountDetails` は書かない） |
| `Dispose()` | T0 が開いたままならロールバックする。T2 が残っていれば完了を待って閉じる（`TearDown` の `CleanUp` の前に、ロックを手放す） |

- 削除の確認は、テストの `page.Dialog` が承認する（既存）。**「はい」の送信は待たない**（`ClickAsync` を `NoWaitAfter = true` で。27〜29 と同じ道具）。
- 一覧の並び・ページ情報・メッセージの確かめは既存の部品（`ExpectPageAsync`・`ExpectListAsync`・`ExpectRowsAsync`・`Range`・`ClickOrderIdAsync`・`OpenAndSearchAsync`）を使う。

### 1.5 段 2 の探り（流すのは段 2。段 1 ではアプリを起動していない）

段 2 の最初に、実アプリで次を確かめて報告する：(1) 削除の要求が `LCK_M_U` で待つ（SQL の文に `UPDLOCK`）、(2) T2 が B層の接続の後ろに並ぶ（**待ちの種類を Orders〔クラスタ化された主キーと非クラスタ化の索引 6 つ〕に対して実測し、1.4 の表に書く**。tempdb の一時表の実測は索引が違う。`LCK_M_U` なら `LCK_M_U` に直す）、(3) T0 のコミットの後、画面が一覧を出し、`ERR-CONFLICT`・出荷済の行の有無が期待と同じ形で観測できる。崩れたら、1.2 の前提の (1)〜(4) のどれかを書いて止まる。**結果は 9.1（3 点とも仕様のとおり。T2 の待ちは Orders で `LCK_M_X`、待たせている接続は B層）**。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけ。既存のケース（`OrdTfDetailScreenTests` の 22・17・19・20・21・23・25・26・27〜29 ほか、`OrdTfScreenTests`。削除の完了・`ERR-CONFLICT`・出荷済・`ERR-NOTFOUND`・`DEC-ORD-23`・`28`・`81`・`93`〜`95` の型）の期待は変わらない（`Delete` の直しは、読み直しの `ERR-NOTFOUND` に `ERR-CONFLICT` の行を足すことだけで、読み直しが成功する既存のケース〔21・23・25・26〕の期待と、受注が消えていた `ERR-NOTFOUND` だけのケース〔22。`ERR-CONFLICT` では止まっていない〕に触れない）。**変わるケースは無い**ので、`Expectation-Change:` は要らない。段 2（足した後）と段 4（実装の後）に、`OrdTfDetailScreenTests` と `OrdTfScreenTests` の既存のケースを全件流して、1 件も落ちないことを確かめる。

## 3. 決定記録の洗い出し

| ID | 当たるか | 使うケース・理由 |
| --- | --- | --- |
| DEC-ORD-104（詳細の読み込み・削除の `ERR-NOTFOUND` で戻るとき、保持したページが無くなっていたら最終ページ。保持するページ番号も最終ページ） | 当たる | CU-1（読み込み）・CU-2（削除） |
| DEC-ORD-105（削除が (i) `ERR-CONFLICT`・(ii) 出荷済の `ERR-BIZ` で止まり、読み直しで受注が消えていたとき。(i) は `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行〔順は問わない〕、(ii) は `ERR-NOTFOUND` の 1 行。出荷済のエラーは出さない） | 当たる | CU-3（(i)）・CU-4（(ii)） |
| DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態で戻る） | 当たる | CU-1〜CU-4（戻った一覧が K・ページ・総件数・行を復元している） |
| DEC-ORD-23・06・96（最終ページ・保持ページ番号の直し・帳票の同じ形） | 当たる（104 の理由） | CU-1・CU-2 |
| DEC-ORD-78・81（出荷済の受注は削除できない。出荷済で止まったら詳細を最新に読み直す） | 当たる | CU-4（読み直しの前に消えたとき） |
| DEC-CMN-17（一覧へ戻ったときの操作の結果の知らせを、次の操作で残さない） | 当たる | CU-3・CU-4（戻った後に開いた詳細・一覧に古い行が残らない） |
| DEC-ORD-93〜95・102（編集の保存の同じ形） | 当たらない | 範囲外（編集）。理由づけの参考（105 が編集とそろえた） |
| DEC-ORD-80（出荷済かつ版が古いときの先後は定めない） | 当たらない | CU-3 は出荷日を設定しない、CU-4 は版を変えない（先後の違いが出ない） |
| DEC-CMN-01（メッセージは文言で定める） | 当たる | 文言で確かめるすべて |

## 4. 画面の E2E（`OrdTfDetailScreenTests` に足す。既存のケースは変えない）

共通の前提：`[SetUp]` でログイン（既存）、テストが入れたデータ（2198 年）を使う。「K」はテストが入れた顧客。`i 番目` は `NewOrdersSequence`（受注日 = `2198/01/01` + i 日）の i 番目（1 から）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。一覧の検索は `OpenAndSearchAsync(k)`。**「戻った一覧」の確かめ**：`#orderList` が見える・`#orderId` が無い。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| CU-1 | 詳細_読み込みのERR_NOTFOUNDでページが無くなっていたら最終ページ（TestCase：確認＝前へ／復帰） | EV-ORD-201 手順 1, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-104（DEC-ORD-23・96 と同じ最終ページ・保持するページ番号も最終ページ）, DEC-ORD-06, DEC-CMN-08（入力欄に今のページ番号を出す）, DEC-CMN-17 | K の受注 41 件（i = 1〜41。**3 ページ**：「3 / 3 ページ」の 1 行 = i = 1。最終ページと 1 ページ目が違う表示になる） | `OpenAndSearchAsync(k)` → `#btnPageLast`（「3 / 3 ページ」・「全 41 件」。1 行 = i = 1）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → その行の受注 ID を選ぶ（`ClickOrderIdAsync(0)`。詳細の読み込みが `ERR-NOTFOUND`）→ 戻った一覧で、**TestCase「前へ」なら `#btnPagePrev`／「復帰」なら下の手順 R** | 戻った一覧：`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行（`text-danger`。ほかの行・種類が無い）。`#CustomerID` = K、**`#pageInfo` = 「2 / 2 ページ」**、`#totalCount` = 「全 40 件」、一覧 20 行（i = 21 から i = 2）、`#pageNo` = `2`（**1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる**）。**TestCase「前へ」：続けて `#btnPagePrev`**：`#pageInfo` = 「1 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行（i = 41 から i = 22）、`#messageArea` が空（**画面が保持するページ番号〔hidden の `PPageNo`〕が最終ページ〔2〕に直っていること**を見る。「3」のまま残ると「前へ」で 2 ページ目になる。DEC-CMN-17 で、知らせは次の操作で消える）。**TestCase「復帰」（手順 R。Session に保持したページを見る。「前へ」は hidden しか読まず、Session の値は復帰でしか使われないので、別の TestCase にする）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20。i = 41 の `2198/02/11` より新しく、一覧の先頭に来る。2198 年の中〕。総件数 60・3 ページ）→ **一覧の行の受注 ID を選ぶ**（`ClickOrderIdAsync(0)`。画面は 2 ページ目のままで先頭行 = i = 21。リンクは GET で Session を書き換えない）→ `#btnBack` → `#pageInfo` = 「2 / 3 ページ」、`#totalCount` = 「全 60 件」、一覧 20 行（i = 41 から i = 22）、`#pageNo` = `2`、`#messageArea` が空（**Session に保持したページが最終ページ〔2〕に直っていること**。「3」のままの実装は「3 / 3 ページ」〔3 ページ目 = i = 21〜2〕になり、ここで落ちる） | 17（詳細から復帰して消えた最後の 1 件）は復帰（`#btnBack`）の側。ここは**詳細の読み込みの失敗**で戻る道。ケース 5 の T-4 と同じ考え（`#pageInfo`・`#pageNo` で見る）。「前へ」の確かめを足したのは DEC-ORD-104 の「保持するページ番号も最終ページ」から。ケース 1 は保持するページ番号が 2 か所（hidden と Session）あるので、TestCase で別々に確かめる |
| CU-2 | 削除_ERR_NOTFOUNDでページが無くなっていたら最終ページ（TestCase：確認＝前へ／復帰） | EV-ORD-203 手順 4, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-104, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | CU-1 と同じ（K の受注 41 件） | `OpenAndSearchAsync(k)` → `#btnPageLast`（「3 / 3 ページ」。1 行 = i = 1）→ その行の受注 ID を選ぶ（詳細。`#orderId` = その受注 ID）→ **テストがその受注を `DeleteOrder` で消す** → `#btnMain1`（削除）→ 確認を承認 → 戻った一覧で、**TestCase「前へ」なら `#btnPagePrev`／「復帰」なら CU-1 の手順 R** | CU-1 と同じ（一覧が戻る・`#messageArea` が (エラー, MsgNotFound) の 1 行だけ〔`MsgConflict`・`MsgShipped` を含まない〕・「2 / 2 ページ」・「全 40 件」・20 行〔i = 21〜2〕・`#pageNo` = `2`。TestCase「前へ」は続けて「1 / 2 ページ」・i = 41〜22・`#messageArea` が空。TestCase「復帰」は CU-1 の手順 R と同じ期待） | 22（既存。2 ページ目の途中の 1 件が消える。ページは減らない）と違い、**最後のページの最後の 1 件**を消してページを減らす。20（削除の完了のページ消滅）と同じ形の `ERR-NOTFOUND` 版。ケース 5 の DEL-12 と同じ考え |
| CU-3 | 削除_ERR_CONFLICTで止まり読み直しで受注が消えていたらERR_NOTFOUNDとERR_CONFLICTの2行で一覧へ戻る | EV-ORD-203 手順 4, ERR-CONFLICT, ERR-NOTFOUND, DEC-ORD-105（(i)）, DEC-ORD-28, DEC-ORD-81, DEC-CMN-17, 規約：画面共通（同時に当たるメッセージ） | K の受注 25 件（i = 1〜25。i = 5 の受注 `t` に**明細 1 行**。一覧状態が観測できるよう 2 ページ目を使う。`t` は未出荷・`RowVersion` は作ったまま） | `OpenAndSearchAsync(k)` → `#btnPageNext`（「2 / 2 ページ」・「全 25 件」）→ 先頭行（`t`）の受注 ID を選ぶ（詳細。`#orderId` = `t`）→ **仕掛け（1.2・1.4）**：`DeleteRace.BeginAsync(t, Conflict)`（T0 が受注の行を更新して書き込みロックを持つ）→ `#btnMain1` を押して確認を承認（**応答を待たない**）→ `WaitForDeleteRequestAsync()` → `QueueRemovalAsync()` → `ReleaseAsync()` → 結果を待つ。**続けて**、残った受注の詳細を直接開く（`/OrdTf/Detail?id=` に i = 4 の受注 ID）→ `#btnBack` | 仕掛けの 3 つの確かめ（1.2）が通る。**一覧が表示される**（`#orderList` が見える・`#orderId` が無い）。`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound), (エラー, MsgConflict))`（**2 行**。同じ種類の中の順は問わない。**`ExpectRowsAsync` の 1 対 1 の対応で、行が足りなくても多くても落ちる**）。保持された一覧状態で戻る：`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 24 件」、一覧 4 行（i = 4 から i = 1）。**続けて**：開いた詳細は `#orderId` = i = 4 の受注 ID で、`#messageArea` が空（`ExpectNoRowsAsync`。**運んだエラーが次の詳細に残らない**）。`#btnBack` の後の一覧は、`#messageArea` が空・`#CustomerID` = K・「2 / 2 ページ」・「全 24 件」・4 行（**古い 2 行が戻った一覧にも残らない**） | **新しい**（22・21 は ERR-NOTFOUND だけ・ERR-CONFLICT だけ。ここは**同時に当たる 2 つ**）。**21（`BumpOrder` の後に削除。詳細に留まる）と違い、B層の後で・読み直しの前に受注が消える**。ケース 5 の DEL-14 と同じ考えだが、仕掛けはロック（1.2）。続けての確かめは、対象の仕様 1 章の「その後に開いた詳細・一覧に古い行が残らない」から |
| CU-4 | 削除_出荷済のERR_BIZで止まり読み直しで受注が消えていたらERR_NOTFOUNDの1行で一覧へ戻る | EV-ORD-203 手順 4, ERR-BIZ, ERR-NOTFOUND, DEC-ORD-105（(ii)）, DEC-ORD-78, DEC-ORD-81, DEC-ORD-28, DEC-CMN-17, 規約：画面共通 | CU-3 と同じ（K の受注 25 件。`t` は未出荷で明細 1 行） | CU-3 と同じ手順で、**仕掛けを `DeleteRace.BeginAsync(t, Shipped)`**（T0 が受注の出荷日だけを設定して書き込みロックを持つ。`RowVersion` は変えない）にする。続けての詳細・`#btnBack` も同じ | 仕掛けの 3 つの確かめ（1.2）が通る。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**（**出荷済のエラー `MsgShipped` を出さない**。`ExpectRowsAsync` の 1 対 1 の対応で、足りなくても多くても落ちる）。保持された一覧状態で戻る：`#CustomerID` = K、「2 / 2 ページ」、「全 24 件」、一覧 4 行（i = 4 から i = 1）。続けての詳細・一覧は CU-3 と同じ（`#messageArea` が空） | **新しい**。**23（出荷済で止まり詳細に留まる。受注はある）と違い、読み直しの前に受注が消える**。期待が 1 行で、早く消した道（22 と同じ）でも同じ表示になるので、**仕掛けの確かめ（1.2 の 3 点）が必須**（ケース 5 の DEL-15 と同じ注意）。CU-3 から写した所は、`Shipped` の仕掛けと、期待の行（2 行 → 1 行）だけが違う。ほかは 1 件ずつ突き合わせた |

### 4.1 数

- **追加：E2E 4 メソッド・6 テストケース**（CU-1・CU-2 が各 2 ケース〔「前へ」＝hidden、「復帰」＝Session〕、CU-3・CU-4 が各 1 ケース。すべて `OrdTfDetailScreenTests`）。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 4 ケースの「根拠」はすべて仕様の ID（`EV-*`・`ERR-*`・`DEC-*`）。**仕様に無い期待は無い**（ページは `DEC-ORD-104`、入力欄 `#pageNo` の値は `DEC-CMN-08`（入力欄には今のページ番号を出す））。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 詳細の読み込みの `ERR-NOTFOUND` で戻る道の、保持したページが無いとき以外（ページが残る・一覧状態が無い） | 既存のケース（8・9・10）が守る。この回はページが無くなる道だけを足す |
| 復帰（`#btnBack`）でページが無くなる道（17）・削除の完了でページが無くなる道（20） | 既存のケースが守る（`DEC-ORD-23`） |
| 削除が `ERR-CONFLICT`・出荷済で止まり、読み直しが成功する道（受注が残る） | 既存のケース（21・23・25・26）が守る |
| 出荷済かつ版が古い受注の削除（`ERR-BIZ` と `ERR-CONFLICT` の先後） | `DEC-ORD-80`：定めない（CU-3 は出荷日を変えず、CU-4 は版を変えない） |
| 削除が止まり、読み直しの前に受注が消えて、**ページも無くなる**組み合わせ | 組み合わせの全パターンは作らない。ページの道は CU-1・CU-2、メッセージの道は CU-3・CU-4（一覧の復元は同じ処理を通る。段 4 の実装が共通の復元を通すことは計画で確かめる） |
| 編集・出荷・帳票の同じ形（`DEC-ORD-93`〜`96`・`102`） | 範囲外（編集・出荷・帳票は別の回で作成済み） |
| 受注詳細の削除の CSRF 対策 | 仕様に無い。`QUALITY.md` 4 節のレビューの観点（既存のまま） |

## 6. 仕様の決定（人に上げる）

**0 件。** この回で仕様から決められないこと・規約から決められないことは見つからなかった（`DEC-ORD-104`・`105` が期待を決めている）。受注を消す仕掛け（1.2）は、実装にも DB にも手を入れずに作れたので、選択肢を並べる決定には上げない（テストの作り方＝実装の決定。7 章）。

## 7. 実装の決定（人に上げない。計画に書く）

1. **受注を消す仕掛け**：DB のロックの待ち行列で順番を作る（1.2・1.4）。**テストの補助だけ**（`DeleteRace.cs`・`TestData.OpenConnection`・`AppHost.AppProcessId`）。実装・DB・B層を変えない。ケース 3・2 も同じ仕掛けを使える見込み（ケース 3 の WebForms も B層を InProcess で呼ぶ。接続文字列の置き場所だけがプロジェクトごとに違う）。
2. **段 4 の直しの形**（`Controllers\OrdTfController.cs` の `Delete`）：削除が失敗し、最新の読み直しが `ERR-NOTFOUND` のとき、`ERR-NOTFOUND` に加えて、止まった理由が `ERR-CONFLICT` のときだけその行を一覧へ運ぶ（出荷済の `ERR-BIZ` は運ばない）。運び方は、既存の `Detail` の `BackWithErrors`（TempData に改行でつないだ複数のエラー）に合わせる（`DEC-ORD-93` の形）。
3. **ページが無くなる道（CU-1・CU-2）**：今の `Back` は B層が最終ページにする（`ExecuteSearch`）ので、実装が通る見込み。最初から通るなら、`Back` の復元のページの扱いを 1 か所ずつ壊して失敗を確かめる（8 章）。**ケース 1 は保持するページ番号が 2 か所**（画面の hidden `PPageNo`〔`RetainPage`〕と Session〔`SaveState`〕）。hidden は「前へ」が、Session は復帰が使うので、壊し方ごとに落ちる行が違う。
4. **分離レベル・ビュー**：変えない（`ReadCommitted`・既存のビュー）。

## 8. 段 2 の確かめ方（予定）

- **Red**：CU-3 は、今の実装が `ERR-NOTFOUND` の 1 行だけを運ぶので、**`ExpectRowsAsync` の行の数（2 行を期待、1 行）で落ちる**見込み（起動の失敗・窓が出ない・時間切れ・仕掛けの確かめの失敗は Red でない）。落ち方の例（`But was:` など）を報告に書く。
- **最初から通りうるケース**：CU-4（今の実装が `ERR-NOTFOUND` の 1 行だけ。見込み）、CU-1・CU-2（今の `Back` が B層で最終ページにするため。見込み。確かめていない）。**通ったケースは、段 2 の報告に書き、実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめる**（`TESTING.md` 4）：
  - CU-4：`Delete` の読み直しの失敗のとき、止まった理由のエラー（出荷済・`ERR-CONFLICT`）を常に運ぶ形に壊す → `ExpectRowsAsync` の行の数で落ちること。
  - CU-3（段 4 の後）・CU-4：運んだエラーを次の要求まで残す形に壊す（例：`Back` で `TempData.Keep` する、または運んだ行を詳細向けの入れ物〔`TempDetailMessage`〕にも積む）→ 「続けて」の、詳細の `ExpectNoRowsAsync`（`#messageArea` が空）か、復帰した一覧の `#messageArea` が空の期待で落ちること（戻った一覧の行の数の期待は通る。この壊し方は、CU-4 の「止まった理由のエラーを常に運ぶ」とは落ちる行が違う）。**段 2 の報告に、落ちた行とその落ち方の例（`But was:` など実際の値）を書く**。
  - CU-1・CU-2（壊し方ごとに落ちる行）：
    - 復元したページを 1 ページ目に戻す形 → 戻った一覧の「2 / 2 ページ」で落ちる（両 TestCase）。
    - hidden（`RetainPage`）に 3 を残す形（最終ページへの直しをしない）→ TestCase「前へ」が、「前へ」の後の「1 / 2 ページ」で落ちる。「復帰」は通る（Session は別）。
    - Session（`SaveState`）に 3 を残す形（`Back` の `SaveState` の前でページ番号を直さない）→ TestCase「復帰」が、足した受注の後の復帰の「2 / 3 ページ」で落ちる（「3 / 3 ページ」）。「前へ」は通る（hidden は別）。
- **探り**（1.5）：実アプリで仕掛けの 3 点を確かめる。
- **既存のケース**：足した後に、`OrdTfDetailScreenTests` と `OrdTfScreenTests` の既存のケースを全件流す（2 章の結論の実測）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`（CU-1〜CU-4 を足す）・`DeleteRace.cs`（新規）・`TestData.cs`（`OpenConnection` を足す）・`AppHost.cs`（`AppProcessId` を足す。1.3）。`MessageRows.cs`・`SubmitGuard.cs` は変えない。

## 9. 段 2（Red）の結果（実装役。2026-12-12）

### 9.1 1.5 の探り（実アプリ。仕掛けは仕様のとおり働いた）

- 流し方：アプリは `AppHost` が起こした IIS Express。テストは `DeleteRace`（`MVC_Sample.E2ETests\DeleteRace.cs`）。
- (1) 削除の要求が、T0 の書き込みロックを `LCK_M_U` で待つ（`blocking_session_id` = T0・SQL の文に `UPDLOCK`・接続元が起こしたアプリのプロセス）：**CU-3・CU-4 で成立**（`WaitForDeleteRequestAsync` の確かめが通った。要求はちょうど 1 件）。
- (2) T2 の `DELETE FROM Orders` が B層の接続の後ろに並ぶ：**待ちの種類は Orders に対して `LCK_M_X`、`blocking_session_id` は B層の接続**（`QueueRemovalAsync` の確かめが通った。`LCK_M_U` ではなかった）。1.4 の表に書いた。
- (3) T0 のコミットの後、画面が一覧を出す：CU-3 は戻った一覧で `ERR-NOTFOUND` の 1 行（`ERR-CONFLICT` が無い）、CU-4 は 1 行。`ReleaseAsync` の「T2 が 1 行を消した」も通った。
- 前の流し（00:49〜00:52）は、ASP.NET State Service が無く、ログインが残らず、すべてのケースがログインの先で落ちた**無効な回**（環境の欠落）。人が登録・起動した後（01:12）にやり直した。

### 9.2 Red の落ち方（足した 6 テストケース）

| ケース | 結果 | 失敗の行と実際の値 |
| --- | --- | --- |
| CU-3 | **失敗（Red）** | `ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。仕掛けの確かめ（1.2 の 3 点）は通ってからの、意図した行 |
| CU-4 | **最初から通った**（見込みどおり） | 9.3 で壊して確かめた |
| CU-1「前へ」「復帰」・CU-2「前へ」「復帰」 | **最初から通った**（見込みどおり。今の `Back` が B層で最終ページにする） | 9.3 で壊して確かめた |

### 9.3 壊す確かめ（`Controllers\OrdTfController.cs` を 1 か所ずつ一時的に壊し、Web を組み直して流し、戻した）

| 壊した箇所 | 流したケース | 結果と落ち方の例 |
| --- | --- | --- |
| `Delete` の読み直しが失敗したとき、止まった理由のエラーも常に運ぶ（`BackWithErrors(new[] { latest.ErrorMessage, rv.ErrorMessage })`） | CU-4 | 失敗：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 出荷済の受注は削除できません。]）` |
| `Back` の `TempData.Keep(TempError)`・`Keep(TempInfo)`（運んだエラーを次の要求まで残す） | CU-4 | 失敗：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`（スタックの呼び出し元は `OrdTfDetailScreenTests.cs` の `DeleteVanishedAsync` の**行 1322**＝復帰した一覧の `#messageArea` が空の期待。戻った一覧の行の数と、詳細の期待〔行 1319〕は通る。2 回目の確かめ：01:55） |
| `Delete` で運んだ行を詳細向けの入れ物（`TempDetailMessage`）にも積む（`PushRow`） | CU-4 | 失敗：同じ文言（`期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]`）。スタックの呼び出し元は `OrdTfDetailScreenTests.cs` の `DeleteVanishedAsync` の**行 1319**＝次の詳細（`ids[3]`）の `#messageArea` が空の期待（`Keep` の壊し方の行 1322 とは別の行）。2 回目の確かめ：01:54 |
| `Back` が復元したページを使わず 1 ページ目にする（`ExecuteSearch(model, 1)`） | CU-1 ×2・CU-2 ×2（4 件） | 全件失敗：`Locator expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'`（`#pageInfo`） |
| `Back` の後に hidden だけ元のページ（3）を残す（`model.PPageNo = st.PageNo;` を `SaveState` の後に） | CU-1 ×2・CU-2 ×2 | 「前へ」の 2 件が失敗：`Locator expected to have text '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」の 2 件は通った（Session は別）。仕様のとおり |
| `Back` が Session にだけ元のページ（3）を保持する（`SaveState` の間だけ `model.PPageNo = st.PageNo`） | CU-1 ×2・CU-2 ×2 | 「復帰」の 2 件が失敗：`Locator expected to have text '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」の 2 件は通った。仕様のとおり |

- 戻した後：`OrdTfController.cs` は壊す前と同じ（md5 `41185c96a63a822bc977831f491eb85b`。`git status` の差なし）。更新時刻を今にして Web を組み直した。
- **CU-3 の「続けて」の確かめを落とす壊し方**は、CU-3 が段 4 の前で Red のため、段 4 の後に同じ壊し方（`Keep`・`PushRow`）で確かめる（8 章のとおり）。

### 9.4 全件の流し（`MVC_Sample.E2ETests` の全体。`--list-tests` は 334 件＝既存 328 件＋足した 6 件）

- 2026-12-12 01:24:12〜01:49:24。32 回（`OrdTfScreenTests` 94 件を 9 回・`OrdTfDetailScreenTests` 50 件を 5 回・`OrdTfEditScreenTests` 100 件を 9 回・`OrdTfReportScreenTests` 27 件を 3 回・`OrdTfShipScreenTests` 63 件を 6 回）。回ごとの件数の合計は 334 で、各回の `--list-tests` の件数は計画と一致し、重なりは無い。
- 結果：**334 件中 333 件合格・失敗 1 件（CU-3。意図した Red）**。揺れ（TimeoutException など期待以外の落ち方）は 0 件。外の E2E・外の組み立ては、各回の後に 0 件（途中に始まったもの無し）。メモリの空きは 10 GB 前後。
- 件数の前後：始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。流しの前〔01:23〕・後〔01:49〕）。残ったテストのデータは無い。

## 10. 段 4（Green）の結果（実装役。2026-12-12）

- 直したのは `Controllers\OrdTfController.cs` の `Delete` の 1 か所（削除が止まり、最新の読み直しが `ERR-NOTFOUND` のとき、止まった理由が `ERR-CONFLICT`〔B層のメッセージ `OrdTfBusiness.MsgConflict`〕なら、`ERR-NOTFOUND` に加えて `ERR-CONFLICT` も一覧へ運ぶ。出荷済の `ERR-BIZ` は運ばない）。テスト・B層・ビューは変えていない。計画：[docs/plan/test3-testfirst-OrdTfDetailCatchup-mvc.md](../plan/test3-testfirst-OrdTfDetailCatchup-mvc.md)。
- 足した 6 ケース（CU-1・CU-2 が各 2 ケース、CU-3、CU-4）は **6 件すべて合格**（01:58）。

### 10.1 段 4 の後の壊す確かめ（`OrdTfController.cs` を 1 か所ずつ一時的に壊し、Web を組み直して流し、戻した）

| 壊した箇所 | 流したケース | 結果と落ちた行（`OrdTfDetailScreenTests.cs` の `DeleteVanishedAsync`）・落ち方の例 |
| --- | --- | --- |
| `Back` の `TempData.Keep(TempError)`・`Keep(TempInfo)` | CU-3・CU-4 | 両方失敗。**行 1322**（復帰した一覧の `#messageArea` が空の期待）。CU-3：`行の数が違う（期待 0：／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。]）`、CU-4：`期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]` |
| `Delete` で運んだ行（`ERR-NOTFOUND`）を詳細向けの入れ物（`TempDetailMessage`）にも積む | CU-3・CU-4 | 両方失敗。**行 1319**（次の詳細の `#messageArea` が空の期待）。`期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]` |
| 止まった理由を問わず `ERR-CONFLICT` 側の行を常に運ぶ（`if (rv.ErrorMessage == MsgConflict)` を外す。(ii) でも出荷済のエラーを運ぶ） | CU-3・CU-4 | CU-4 だけ失敗、CU-3 は通った。**行 1311**（戻った一覧の行の数）：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 出荷済の受注は削除できません。]）` |

- 戻した後：`OrdTfController.cs` は直した版（md5 `7ca024172f07f4ea5df9097fa23d448d`。`git diff` は `Delete` の 5 行の追加・1 行の削除と更新履歴の 1 行だけ）。更新時刻を今にして Web を組み直した（エラー 0 件）。
- 壊す確かめの合間の確かめ（毎回、起動と別のコマンド）：件数は始めの値どおり、テストのプロセス・外の E2E は無し、メモリの空きは約 9.7 GB。

### 10.2 全件の流し（334 件）

- 2026-12-12 02:02:43〜02:29:58。32 回（段 2 と同じ分け方・同じ件数）。**334 件中 334 件合格・失敗 0**。揺れ 0。外の E2E・外の組み立ては、各回の前後で 0 件（途中に始まったものも無い）。メモリの空きは約 9.6〜9.9 GB。
- 件数の前後：始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。02:02 と 02:30）。残ったテストのデータは無い。
- 記録（流し方の逸脱）：2 回目（chunk 2）の起動の前の確かめを、同じ呼び出しの中で起動と並べて行った（結果を読んでから起動する形になっていなかった）。ほかの回は、起動と別のコマンドで確かめ、結果を読んでから起動した。
