# テスト仕様：受注詳細を DEC-ORD-104・105 に合わせる・ケース 2 OrdTfDetailCatchup（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@401ef15（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-101` 手順 3・`201`・`203`・`206`）・`HLD/Common.md`（7 節）・`HLD/UI_FlowList.md`（F-2・F-4）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-02`・`06`・`22`・`23`・`28`・`78`・`81`・`93`〜`96`・`102`・`104`・`105`）・`LLD/Decisions/Common.md`（`DEC-CMN-01`・`08`・`17`）を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」（最後の変更は 5d35a59）、スキル `opentouryo-test-e2e-web`・`opentouryo-layer-p-mvc`、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfDetailCatchup.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は 4 章の「ケース 1・3 との違い」の列で、このケースの作りに照らして 1 件ずつ突き合わせた）：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfDetailCatchup-mvc-tests.md)・ケース 3 の [テスト仕様](./test3-testfirst-OrdTfDetailCatchup-webforms-tests.md)（CU-1〜CU-4・仕掛け・手順 R・壊す確かめの考え方。ケース 1・3 の実装は期待の根拠にしていない）と、ケース 2 の [受注詳細（作成済み）](./test3-testfirst-OrdTfDetail-mvc-core-tests.md)。決定のレポート：[test3-testfirst-OrdTfDetailCatchup-decisions.md](./test3-testfirst-OrdTfDetailCatchup-decisions.md)（司令役が書く）。

対象：受注詳細（`SC-ORD-02`）の読み込み（`EV-ORD-201` 手順 1）と削除（`EV-ORD-203` 手順 4）が止まって受注一覧へ戻るときの、(a) 保持したページが無くなっていたときの最終ページ（`DEC-ORD-104`）、(b) 削除が `ERR-CONFLICT`・出荷済の `ERR-BIZ` で止まり、最新の読み直しの前に受注が消えていたときのメッセージ（`DEC-ORD-105`）。
範囲外は対象の仕様のとおり（ケース 5・1・3、ほかの画面、`SC-ORD-03`〜`05`、Windows Forms、`_Layout.cshtml`・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-201`（手順 1）・`203`（手順 4）・`206`、`ERR-NOTFOUND`・`ERR-CONFLICT`・`ERR-BIZ`（共通仕様 7 節）、画面遷移 F-2・F-4、決定記録（`DEC-ORD-06`・`23`・`28`・`78`・`81`・`93`〜`96`・`102`・`104`・`105`、`DEC-CMN-08`・`17`）、規約（「画面共通」の同時に当たるメッセージ）。
> **決めた者**：`DEC-ORD-104`・`105` は代行（決定記録の「出どころ」のとおり）。この回で人に上げた仕様の決定は **0 件**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`MVC_Sample_Core\MVC_Sample.E2ETests\`）。テストの補助 1 つ（新規 `DeleteRace.cs`。ケース 1 と同じ作り）と、`TestData.cs` に接続を開く口を 1 つ、`AppHost.cs` に**アプリのプロセスの ID を読む口を 1 つ**足す（ケース 1 と同じ。ただし取り方が違う。1.3）。ケースは作成済みの `OrdTfDetailScreenTests` に足す（新しいクラスを作らない）。
- **P層の直し**（`Controllers\OrdTfController.cs` の `Delete`）は段 4。段 2 の土台は不要（ビルドも画面も既にある。ビューは Core なので `dotnet build` でコンパイルされる）。**B層・SQL・`Shared\` は変えない**（B層に足りないものは見つからなかった。B層のテストは足さない）。
- テストのプロジェクト・アプリの起動（`dotnet run --no-launch-profile`。起動のたびに Web を組み直す）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。
- 表示のメッセージ・文言は、既存の定数（`OrdTfDetailScreenTests` の `MsgNotFound`・`MsgConflict`。共通仕様 7 節）を使う。**出荷済の文言（`DEC-ORD-78`）は、このクラスに定数が無く**（既存のケースは文字列をじかに書いている）、CU-2・CU-4 の期待は `ERR-NOTFOUND` の 1 行だけ（`ExpectRowsAsync` の 1 対 1 の対応で、出荷済の行が無いことを確かめる）なので、使わない（定数は足さない）。削除の確認は `window.confirm`（ビューの script が出す。ケース 2 の既存のテストが `page.Dialog` で受け、`acceptDialog` で承認か取り消しを切り替える。文言「受注 ID nnn を削除します。よろしいですか？」。**承認する**）。
- **データを書き換えるテスト**は、**テストが自分で作った受注・明細・顧客だけ**を書き換える・消す・ロックする。後片付けは落ちても行う（`TearDown` の `CleanUp`。仕掛けの補助も落ちたときにロックを手放す）。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21 件。受注 ID の最大 11077 は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章。足すだけ。トレーラー `Expectation-Change:` は要らない）。

## 1. テストが固定する契約と、受注を消す仕掛け（実装の決定。振る舞いは変えない）

### 1.1 画面の id・class（既存のとおり。変えない）

`#orderList`・`#orderId`・`#messageArea`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（削除。フッタ）・`#btnBack`、一覧の行の受注 ID の `<a>`（`<a href="/OrdTf/Detail?id=…">`。GET のリンク）。**新しい id・class・URL は足さない**。URL は一覧 `/OrdTf`（直接＝既定の一覧）、復帰 `/OrdTf/Back`、詳細 `/OrdTf/Detail?id=<受注 ID>`。

### 1.2 受注を消す仕掛け（ケース 1 の仕掛けと同じ。ケース 2 の作りで成り立つことを確かめた）

**求めるもの**：(i)(ii) の道は、「B層が削除を止めた後・詳細を読み直す前」に受注が消えるときだけ通る。ケース 2 も、`Delete` アクションが `OrdTfDelete`（`DoBusinessLogicAsync`）を呼び、止まったら**同じ要求の中で**続けて `OrdTfDetail`（`CallDetail`）を呼ぶ。HTTP の間に窓は無い。

**使うもの**：ケース 1 の 1.2 と同じ（B層は共用。削除の B層の最初の文は `Orders WITH (UPDLOCK, ROWLOCK)` の読みで、ロールバックまでロックを持つ。読み直しは B層が閉じた後に始まる）。DB のロックの待ち行列で順番を作る（別の接続 2 本。テストが作った受注の行だけを触る）。手順 1〜4・仕掛けが働いたことの確かめ（B層の要求が T0 を `LCK_M_U` で待つ／T2 が B層の接続の後ろで待つ／解放の後に T2 が 1 行を消した）・前提 (1)〜(4)（B層の最初の文が `UPDLOCK` の読み・RCSI が off・テストの接続に `VIEW SERVER STATE`・全体が `FxSqlCommandTimeout` = 30 秒〔`MVC_Sample_Core\MVC_Sample\appsettings.json`〕より短い）は、ケース 1 の 1.2 のとおり。**固定の時間を待って受注を消す形にしない。**

**ケース 2 の作りでの違い（段 2 の探りの確かめ点）**：
- (a) 削除は `window.confirm` の 1 回の POST（ケース 1 と同じ）。T0 は詳細を読み込んだ後に組み、`#btnMain1` を `NoWaitAfter = true` で押して応答を待たない（確認は `page.Dialog` が承認する）。
- (b) B層の呼び出しは **非同期**（`DoBusinessLogicAsync`）。ロックの待ちはスレッドを塞がず、要求は SQL の待ちの間、接続を持ったまま待つ。DMV で見える待ち（`LCK_M_U`）は同じと見込むが、**段 2 の探りで確かめる**。
- (c) **接続元のプロセス**：ケース 1（IIS Express の `app.Id`）・ケース 3 と違い、`AppHost` が起こすのは `dotnet run`（ビルドをして、アプリを**子のプロセス**として起こす）。SQL の接続の `host_process_id` は、起こしたプロセス（`dotnet run`）でなく**子のアプリ**の ID になる。1.3 で、`AppHost` にアプリ（子）の ID を読む口を足す。
- (d) 一覧状態は Session（`HttpContext.Session`。`AddDistributedMemoryCache` のプロセス内。JSON）、戻り先のメッセージは TempData（`OrdTfMessage` のキーの JSON の行の一覧。Cookie の TempData）。**ケース 1（Session は `Session[...]`・TempData は文字列）・ケース 3（Session だけ）と持ち方が違う**が、期待は同じ（仕様と規約から）。

検討して採らなかった案は、ケース 1 の 1.2 の表のとおり（不採用）。

### 1.3 テストの補助への足し込み（`TestData.cs`・`AppHost.cs`。既存の呼び出しは変えない）

| 足すもの | 内容 |
| --- | --- |
| `TestData.OpenConnection()` | 接続を開いて返す（`ConnectionString` は `TestData` が持つ。`appsettings.json` から読む）。呼び出し側が閉じる |
| `AppHost.AppProcessId`（`AppHost.cs`） | **アプリ（`dotnet run` の子のプロセス）の ID**。`private static Process app`（`dotnet run`）の子孫のうち、実際にアプリを動かしているプロセスの ID を返す。取り方は**段 2 の探りで確かめる**：`Get-CimInstance Win32_Process` で `ParentProcessId` が `app.Id` のプロセスをたどる（`powershell` を 1 回呼んで読む。`System.Management` は足さない）。ビルドのプロセス（MSBuild のノードなど）が子に混ざって 1 つに決まらないときは、**アプリの待ち受けのポート（`AppHost` の `FreePort()` が決める `BaseUrl` のポート）を持つプロセスから取る**（例：`Get-NetTCPConnection -LocalPort <port> -State Listen` の `OwningProcess`。絞りを弱めずに済む。レビュー役の助言）。**子が 1 つに決まらない・取れないときは、止めて報告する**（`host_process_id` がテスト自身のプロセスでないこと＋ T0 に待たされていること＋要求がちょうど 1 件、に弱めて絞るのは、期待でなく確かめの絞りの話だが、弱めるので申告する）。起こし方・停止は変えない |

### 1.4 テストの補助 `DeleteRace`（新規。`MVC_Sample_Core\MVC_Sample.E2ETests\DeleteRace.cs`）

ケース 1 の `DeleteRace`（同名）と同じ構成・同じ内容。名前空間は `MVC_Sample.E2ETests`（ケース 1 と同じ名前空間名。別のプロジェクト）。net10.0 の言語の範囲で書く。`WaitForDeleteRequestAsync` の接続元の絞りは `AppHost.AppProcessId`（1.3）。

| メンバ | 内容 |
| --- | --- |
| `BeginAsync(orderId, Mode)`（`Mode` = `Conflict`／`Shipped`） | RCSI が off であることを確かめる（on なら `Assert.Fail`）。T0 を開き、トランザクションを始め、受注の行を更新する（`Conflict`：`UPDATE Orders SET Freight = 99.00, RowVersion = RowVersion + 1`。`Shipped`：`UPDATE Orders SET ShippedDate = '2198-03-10'`＝`RowVersion` は変えない） |
| `WaitForDeleteRequestAsync()` | `sys.dm_exec_requests` と `sys.dm_exec_sql_text` で、`blocking_session_id` = T0・`wait_type` = `LCK_M_U`・SQL の文に `UPDLOCK` を含み・接続元が `AppHost.AppProcessId` の要求が**ちょうど 1 つ**になるまで待つ（50 ms ごと・最大 5 秒）。崩れたら `Assert.Fail`（理由の分かる文言） |
| `QueueRemovalAsync()` | T2 を開き、`DELETE FROM Orders WHERE OrderID = @o` を非同期で送る。待ちの種類 `LCK_M_X`（ケース 1・3 の実測値。段 2 の探りで、ケース 2 でも確かめる）で、`blocking_session_id` が B層の接続になるまで待つ（最大 5 秒。待ちの種類が違うときは種類の不一致が分かる文言で `Assert.Fail`。B層の後ろに並んでいることは必須） |
| `ReleaseAsync()` | T0 で `DELETE FROM [Order Details] WHERE OrderID = @o` を実行してコミットする。T2 の完了を待ち（最大 5 秒）、T2 が 1 行を消したことを `Assert` |
| `Dispose()` | T0 が開いたままならロールバックする。T2 が残っていれば完了を待って閉じる |

- 削除の確認は `page.Dialog` が承認する（既存）。`#btnMain1` は `NoWaitAfter = true` で押す（応答は待たない）。
- 一覧の並び・ページ情報・メッセージの確かめは既存の部品（`ExpectPageAsync`・`ExpectListAsync`・`ExpectRowsAsync`・`ExpectNoRowsAsync`・`Range`・`ClickOrderIdAsync`・`OpenAndSearchAsync`・`OpenDetailAsync`）を使う。`#btnBack` は `ClickAsync("#btnBack")`（リンク。活性は既存のケースが確かめている。押して一覧へ戻る形は、ケース 1 の既存のケースと同じ）。

### 1.5 段 2 の探り（流すのは段 2。段 1 ではアプリを起動していない）

段 2 の最初に、ケース 2 の実アプリで次を確かめて報告する：(1) 削除の要求が `LCK_M_U` で待つ（SQL の文に `UPDLOCK`・接続元がアプリの子のプロセス）、(2) T2 が B層の接続の後ろに並ぶ（待ちの種類を Orders に対して確かめる。`LCK_M_U` なら表を直す）、(3) T0 のコミットの後、画面が一覧を出し、`ERR-CONFLICT`・出荷済の行の有無が期待と同じ形で観測できる、(4) **`AppHost.AppProcessId` の取り方**（`dotnet run` の子のプロセスが 1 つに決まり、SQL の `host_process_id` と一致するか。ビルドの子〔`dotnet build` の子など〕が混ざらないか）、(5) 非同期の B層（`DoBusinessLogicAsync`）でも待ちの形が同じか。崩れたら、1.2 の前提のどれかを書いて止まる。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけ。既存のケース（`OrdTfDetailScreenTests` の削除の完了・`ERR-CONFLICT`・出荷済・`ERR-NOTFOUND`・`DEC-ORD-23`・`28`・`81`・`93`〜`95` の型、`OrdTfScreenTests`）の期待は変わらない（`Delete` の直しは、読み直しが `ERR-NOTFOUND` のときに `ERR-CONFLICT` の行を足すことだけで、読み直しが成功する既存のケースと、`ERR-CONFLICT` で止まっていない `ERR-NOTFOUND` のケースに触れない）。**変わるケースは無い**ので、`Expectation-Change:` は要らない。段 2（足した後）と段 4（実装の後）に、`OrdTfDetailScreenTests` と `OrdTfScreenTests` の既存のケースを全件流して、1 件も落ちないことを確かめる。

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
| DEC-ORD-93〜95・102（編集の保存の同じ形） | 当たらない | 範囲外（編集）。理由づけの参考 |
| DEC-ORD-80（出荷済かつ版が古いときの先後は定めない） | 当たらない | CU-3 は出荷日を設定しない、CU-4 は版を変えない |
| DEC-CMN-01（メッセージは文言で定める） | 当たる | 文言で確かめるすべて |

## 4. 画面の E2E（`OrdTfDetailScreenTests` に足す。既存のケースは変えない）

共通の前提：`[SetUp]` でログイン（既存）、テストが入れたデータ（2198 年）を使う。「K」はテストが入れた顧客。`i 番目` は `NewOrdersSequence`（受注日 = `2198/01/01` + i 日）の i 番目（1 から）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。一覧の検索は `OpenAndSearchAsync(k)`。**「戻った一覧」の確かめ**：`#orderList` が見える・`#orderId` が無い。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1・3 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| CU-1 | 詳細_読み込みのERR_NOTFOUNDでページが無くなっていたら最終ページ（TestCase：確認＝前へ／復帰） | EV-ORD-201 手順 1, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-104（DEC-ORD-23・96 と同じ最終ページ・保持するページ番号も最終ページ）, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件（i = 1〜41。**3 ページ**：「3 / 3 ページ」の 1 行 = i = 1） | `OpenAndSearchAsync(k)` → `#btnPageLast`（「3 / 3 ページ」・「全 41 件」。1 行 = i = 1）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → その行の受注 ID を選ぶ（`ClickOrderIdAsync(0)`。GET のリンク。詳細の読み込みが `ERR-NOTFOUND`）→ 戻った一覧で、**TestCase「前へ」なら `#btnPagePrev`／「復帰」なら下の手順 R** | 戻った一覧：`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行（`text-danger`。ほかの行・種類が無い）。`#CustomerID` = K、**`#pageInfo` = 「2 / 2 ページ」**、`#totalCount` = 「全 40 件」、一覧 20 行（i = 21 から i = 2）、`#pageNo` = `2`（1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる）。**TestCase「前へ」：続けて `#btnPagePrev`**：`#pageInfo` = 「1 / 2 ページ」、`#totalCount` = 「全 40 件」、一覧 20 行（i = 41 から i = 22）、`#messageArea` が空（**画面が保持するページ番号〔hidden の `PPageNo`〕が最終ページ〔2〕に直っていること**。「3」のまま残ると「前へ」で 2 ページ目になる。DEC-CMN-17 で、知らせは次の操作で消える）。**TestCase「復帰」（手順 R。Session に保持したページを見る。「前へ」は hidden しか読まず、Session の値は `/OrdTf/Back` の復帰でしか使われないので、別の TestCase にする）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20。i = 41 の `2198/02/11` より新しい。総件数 60・3 ページ〕）→ **一覧の行の受注 ID を選ぶ**（`ClickOrderIdAsync(0)`。画面は 2 ページ目のままで先頭行 = i = 21。リンクは GET で、Session を書き換えない）→ `#orderId` = i = 21 の受注 ID → `ClickAsync("#btnBack")`（`/OrdTf/Back`）→ `#pageInfo` = 「2 / 3 ページ」、`#totalCount` = 「全 60 件」、一覧 20 行（i = 41 から i = 22）、`#pageNo` = `2`、`#messageArea` が空（**Session に保持したページが最終ページ〔2〕に直っていること**。「3」のままの実装は「3 / 3 ページ」になり、ここで落ちる） | ケース 1 と同じ作り（一覧の受注 ID は GET のリンク。受注を消してから選ぶ）。ケース 3（再読み込みの形）と違う。保持するページ番号は、ケース 1 と同じく hidden（`PPageNo`）と Session（`SaveState`。Core は `HttpContext.Session` の JSON）の 2 か所。リンクが Session を書き換えないことは、一覧が GET のリンクで、状態を書くのは検索・ページ移動・並べ替え・`Back` の `SaveState` だけであることをコードで確かめた |
| CU-2 | 削除_ERR_NOTFOUNDでページが無くなっていたら最終ページ（TestCase：確認＝前へ／復帰） | EV-ORD-203 手順 4, ERR-NOTFOUND, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-104, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | CU-1 と同じ（K の受注 41 件） | `OpenAndSearchAsync(k)` → `#btnPageLast`（「3 / 3 ページ」）→ その行の受注 ID を選ぶ（詳細。`#orderId` = その受注 ID）→ **テストがその受注を `DeleteOrder` で消す** → `ClickAsync("#btnMain1")`（確認を承認。`Delete` が `ERR-NOTFOUND`）→ 戻った一覧で、**TestCase「前へ」なら `#btnPagePrev`／「復帰」なら CU-1 の手順 R** | CU-1 と同じ（一覧が戻る・`#messageArea` が (エラー, MsgNotFound) の 1 行だけ〔`MsgConflict` と出荷済の文言を含まない。1 対 1 の対応で確かめ、定数は使わない〕・「2 / 2 ページ」・「全 40 件」・20 行〔i = 21〜2〕・`#pageNo` = `2`。TestCase「前へ」は続けて「1 / 2 ページ」・「全 40 件」・i = 41〜22・`#messageArea` が空。TestCase「復帰」は CU-1 の手順 R と同じ期待） | ケース 1 の CU-2 と同じ（`window.confirm`・1 回の POST。既存の 22 相当〔`削除_既に消されていたらERR_NOTFOUNDで一覧へ戻る`。2 ページ目の途中の 1 件〕と違い、最後のページの最後の 1 件を消してページを減らす） |
| CU-3 | 削除_ERR_CONFLICTで止まり読み直しで受注が消えていたらERR_NOTFOUNDとERR_CONFLICTの2行で一覧へ戻る | EV-ORD-203 手順 4, ERR-CONFLICT, ERR-NOTFOUND, DEC-ORD-105（(i)）, DEC-ORD-28, DEC-ORD-81, DEC-CMN-17, 規約：画面共通（同時に当たるメッセージ） | K の受注 25 件（i = 1〜25。i = 5 の受注 `t` に**明細 1 行**。一覧状態が観測できるよう 2 ページ目を使う。`t` は未出荷・`RowVersion` は作ったまま） | `OpenAndSearchAsync(k)` → `#btnPageNext`（「2 / 2 ページ」・「全 25 件」）→ 先頭行（`t`）の受注 ID を選ぶ（詳細。`#orderId` = `t`。`#btnMain1` が活性）→ **仕掛け（1.2・1.4）**：`DeleteRace.BeginAsync(t, Conflict)` → `#btnMain1` を `NoWaitAfter` で押す（確認は承認。応答は待たない）→ `WaitForDeleteRequestAsync()` → `QueueRemovalAsync()` → `ReleaseAsync()` → 結果を待つ。**続けて**、残った受注の詳細を直接開く（`OpenDetailAsync` に i = 4 の受注 ID）→ `ClickAsync("#btnBack")` | 仕掛けの 3 つの確かめ（1.2）が通る。**一覧が表示される**（`#orderList` が見える・`#orderId` が無い）。`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound), (エラー, MsgConflict))`（**2 行**。同じ種類の中の順は問わない。`ExpectRowsAsync` の 1 対 1 の対応で、行が足りなくても多くても落ちる）。保持された一覧状態で戻る：`#CustomerID` = K、`#pageInfo` = 「2 / 2 ページ」、`#totalCount` = 「全 24 件」、一覧 4 行（i = 4 から i = 1）。**続けて**：開いた詳細は `#orderId` = i = 4 の受注 ID で、`#messageArea` が空（**運んだエラーが次の詳細に残らない**）。`#btnBack` の後の一覧は、`#messageArea` が空・`#CustomerID` = K・「2 / 2 ページ」・「全 24 件」・4 行（**古い 2 行が戻った一覧にも残らない**） | **新しい**。ケース 1 の CU-3 と同じ手順。違い：(a) B層は非同期（`DoBusinessLogicAsync`）。(b) 戻り先への運び方が TempData の JSON の行（`PushMessage`。ケース 1 の TempData の文字列・ケース 3 の Session と違う）。**期待は同じ**（仕様と規約から）。(c) Core の TempData は、`RedirectToAction`（`IKeepTempDataResult`）で終わる要求が読んだキーも残す作りで（実装のコメント）、運んだ行の消し忘れが起きやすい。そのため「続けて」の確かめ（運んだ行が次の詳細・戻った一覧に残らない）が効く。(d) 期待に `CountOrders`・`CountDetails` は書かない（ケース 1 の承認の指摘のとおり） |
| CU-4 | 削除_出荷済のERR_BIZで止まり読み直しで受注が消えていたらERR_NOTFOUNDの1行で一覧へ戻る | EV-ORD-203 手順 4, ERR-BIZ, ERR-NOTFOUND, DEC-ORD-105（(ii)）, DEC-ORD-78, DEC-ORD-81, DEC-ORD-28, DEC-CMN-17, 規約：画面共通 | CU-3 と同じ（K の受注 25 件。`t` は未出荷で明細 1 行） | CU-3 と同じ手順で、**仕掛けを `DeleteRace.BeginAsync(t, Shipped)`**（T0 が受注の出荷日だけを設定して書き込みロックを持つ。`RowVersion` は変えない）にする。続けての詳細・`#btnBack` も同じ | 仕掛けの 3 つの確かめ（1.2）が通る。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**（**出荷済のエラー（「出荷済の受注は削除できません。」）を出さない**（定数は使わない）。1 対 1 の対応で、足りなくても多くても落ちる）。保持された一覧状態で戻る：`#CustomerID` = K、「2 / 2 ページ」、「全 24 件」、一覧 4 行（i = 4 から i = 1）。続けての詳細・一覧は CU-3 と同じ（`#messageArea` が空） | **新しい**。既存の 23 相当（出荷済で止まり詳細に留まる。受注はある）と違い、読み直しの前に受注が消える。期待が 1 行で、早く消した道（既存の `削除_既に消されていたらERR_NOTFOUND…`）でも同じ表示になるので、**仕掛けの確かめ（1.2 の 3 点）が必須**。CU-3 から写した所は、`Shipped` の仕掛けと、期待の行（2 行 → 1 行）だけが違う。ほかは 1 件ずつ突き合わせた |

### 4.1 数

- **追加：E2E 4 メソッド・6 テストケース**（CU-1・CU-2 が各 2 ケース〔「前へ」＝hidden、「復帰」＝Session〕、CU-3・CU-4 が各 1 ケース。すべて `OrdTfDetailScreenTests`）。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 4 ケースの「根拠」はすべて仕様の ID（`EV-*`・`ERR-*`・`DEC-*`）。**仕様に無い期待は無い**（ページは `DEC-ORD-104`、入力欄 `#pageNo` の値は `DEC-CMN-08`）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 詳細の読み込みの `ERR-NOTFOUND` で戻る道の、保持したページが無いとき以外 | 既存のケース（`詳細_存在しない受注は一覧へ戻りエラーを表示する` ほか）が守る |
| 復帰（`#btnBack`）でページが無くなる道・削除の完了でページが無くなる道 | 既存のケースが守る（`DEC-ORD-23`） |
| 削除が `ERR-CONFLICT`・出荷済で止まり、読み直しが成功する道（受注が残る） | 既存のケースが守る |
| 出荷済かつ版が古い受注の削除（先後） | `DEC-ORD-80`：定めない |
| 削除が止まり、読み直しの前に受注が消えて、ページも無くなる組み合わせ | 組み合わせの全パターンは作らない。ページの道は CU-1・CU-2、メッセージの道は CU-3・CU-4 |
| 編集・出荷・帳票の同じ形（`DEC-ORD-93`〜`96`・`102`） | 範囲外（別の回で作成済み） |

## 6. 仕様の決定（人に上げる）

**0 件。** この回で仕様から決められないこと・規約から決められないことは見つからなかった（`DEC-ORD-104`・`105` が期待を決めている）。受注を消す仕掛けは、ケース 1・3 と同じく実装にも DB にも手を入れずに作れる見込みなので、選択肢を並べる決定には上げない（テストの作り方＝実装の決定。7 章）。**ただし、ケース 2 だけ、接続元のプロセスの ID の取り方（1.3）が未確認**。段 2 の探りで決まらないときは、期待は弱めずに、確かめの絞りだけの話として申告する（止めて報告）。

## 7. 実装の決定（人に上げない。計画に書く）

1. **受注を消す仕掛け**：DB のロックの待ち行列（1.2・1.4）。**テストの補助だけ**（`DeleteRace.cs`・`TestData.OpenConnection`・`AppHost.AppProcessId`）。実装・DB・B層を変えない。
2. **段 4 の直しの形**（`Controllers\OrdTfController.cs` の `Delete`）：削除が失敗し、最新の読み直しが `ERR-NOTFOUND` のとき、`ERR-NOTFOUND` に加えて、止まった理由が `ERR-CONFLICT`（`rv.ErrorMessage == OrdTfBusiness.MsgConflict`）のときだけその行も一覧へ運ぶ（出荷済の `ERR-BIZ` は運ばない）。運び方は、既存の `Detail` が運ばれた `ERR-CONFLICT` を一覧へ移すのと同じ `PushMessage(TempMessage, …)`（TempData の JSON の行）。
3. **ページが無くなる道（CU-1・CU-2）**：今の `Back` は B層が最終ページにする（`ExecuteSearch`）ので、実装が通る見込み。最初から通るなら、壊す確かめで効くことを確かめる（8 章）。**ケース 2 は保持するページ番号が 2 か所**（hidden の `PPageNo`＝「前へ」が読む、Session の `OrdTfListState.PageNo`＝`Back` が読む）。壊し方ごとに落ちる行が違う。
4. **ビュー**：変えない（Core のビューはビルドでコンパイルされる。ビューを変えないので `aspnet_compiler` の対象外）。
5. **アプリの組み直し**：`dotnet run` が起動のたびに Web を組み直すので、壊す確かめでは、コードを変えて流すだけでよい（別に組まない）。**戻したときは、更新時刻を今にして、組み直しが走ることを確かめる**（組み直しが古い出力を使わない）。起動に時間がかかるので、起動の待ち（`AppHost` の 3 分）を超えないかを見る。

## 8. 段 2 の確かめ方（予定）

- **Red**：CU-3 は、今の実装が `ERR-NOTFOUND` の 1 行だけを運ぶので、`ExpectRowsAsync` の行の数（2 行を期待、1 行）で落ちる見込み。落ち方の例（`But was:` など）を報告に書く。
- **最初から通りうるケース**：CU-4（今の実装が `ERR-NOTFOUND` の 1 行だけ）、CU-1・CU-2（今の `Back` が B層で最終ページにするため。見込み。確かめていない）。**通ったケースは、実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめる**（`TESTING.md` 4）：
  - CU-4：`Delete` の読み直しの失敗のとき、止まった理由のエラーも常に運ぶ形に壊す → `ExpectRowsAsync` の行の数で落ちること。
  - CU-1・CU-2（壊し方ごとに落ちる行）：
    - `Back` の復元で復元したページを使わず 1 ページ目にする形（`ExecuteSearch(model, 1)`）→ 戻った一覧の「2 / 2 ページ」で落ちる（両 TestCase）。
    - `Back` の `SaveState` の後に hidden の `PPageNo` だけ元のページ（3）を残す形（`model.PPageNo = st.PageNo`）→ TestCase「前へ」が、「前へ」の後の「1 / 2 ページ」で落ちる。「復帰」は通る（Session は別）。
    - Session にだけ元のページ（3）を保持する形（`SaveState` の間だけ `model.PPageNo = st.PageNo`）→ TestCase「復帰」が、足した受注の後の復帰の「2 / 3 ページ」で落ちる（「3 / 3 ページ」）。「前へ」は通る。
- **段 4 の後に確かめる壊し方**（CU-3 が段 4 の前で Red のため）：運んだ知らせを次の要求まで残す形 → 「続けて」の落ちる行を確かめる。
  - `Back` で `TempData.Keep(TempMessage)` する → 戻った一覧（`#btnBack` の後）の `#messageArea` が空の期待で落ちること。
  - `Delete` で運んだ行を詳細向けの入れ物（`PushMessage(TempDetailMessage, …)`）にも積む → 次の詳細の `#messageArea` が空の期待で落ちること。
  - 段 2・段 4 の報告に、落ちた行（行番号）と落ち方の例を書く。
- **探り**（1.5）：ケース 2 の実アプリで仕掛けの確かめ点（1.5 の (1)〜(5)）を確かめる。
- **既存のケース**：足した後に、`OrdTfDetailScreenTests` と `OrdTfScreenTests` の既存のケースを全件流す（2 章の結論の実測）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`（CU-1〜CU-4 を足す）・`DeleteRace.cs`（新規）・`TestData.cs`（`OpenConnection` を足す）・`AppHost.cs`（`AppProcessId` を足す）。`MessageRows.cs`・`SubmitGuard.cs` は変えない。

## 9. 段 2（Red）の結果（実装役。2026-12-13）

### 9.1 1.5 の探り（ケース 2 の実アプリ。仕掛けは仕様のとおり働いた）

- (1) 削除の要求が、T0 の書き込みロックを `LCK_M_U` で待つ（`blocking_session_id` = T0・SQL の文に `UPDLOCK`・接続元がアプリのプロセス・ちょうど 1 件）：CU-3・CU-4 で成立（`WaitForDeleteRequestAsync` の確かめが通った）。
- (2) T2 の `DELETE FROM Orders` は B層の接続の後ろに並び、待ちの種類は **`LCK_M_X`**（ケース 1・3 と同じ）。
- (3) T0 のコミットの後、画面が一覧を出す：CU-3 は `ERR-NOTFOUND` の 1 行（`ERR-CONFLICT` が無い）、CU-4 は 1 行。
- (4) **`AppHost.AppProcessId` の取り方**：**アプリの待ち受けのポート（`FreePort()` が決める `BaseUrl` のポート）を持つプロセスから取る**（`powershell` で `Get-NetTCPConnection -LocalPort <port> -State Listen` の `OwningProcess`。レビュー役の助言の案）形にした。このプロセスの ID が、SQL の接続の `host_process_id` と一致した（`WaitForDeleteRequestAsync` の絞りが通った）。親子をたどる案は採らなかった（ビルドのプロセスが子に混ざりうるため）。絞りは弱めていない。
- (5) 非同期の B層（`DoBusinessLogicAsync`）でも、待ちの形（`LCK_M_U`・`LCK_M_X`）は同じだった。
- 起動にかかった時間（`dotnet run` の組み立てと起動。テストの `期間` と各回の実時間の差）：全件の流しの各回で約 10〜20 秒（例：1 回目は実時間 51 秒・テストの期間 37 秒）。壊す確かめの直後（実装を変えた直後の初回）は、組み直しを含めて約 20 秒。`AppHost` の待ち（3 分）に収まった。

### 9.2 Red の落ち方（足した 6 テストケース）

| ケース | 結果 | 失敗の行と実際の値 |
| --- | --- | --- |
| CU-3 | **失敗（Red）** | `OrdTfDetailScreenTests.cs` の `DeleteVanishedAsync`（**行 1188**。戻った一覧の `ExpectRowsAsync(…, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。仕掛けの確かめ（1.2 の 3 点）が通ってからの、意図した行 |
| CU-4 | **最初から通った**（見込みどおり） | 9.3 で壊して確かめた |
| CU-1「前へ」「復帰」・CU-2「前へ」「復帰」 | **最初から通った**（見込みどおり。今の `Back` が B層で最終ページにする） | 9.3 で壊して確かめた |

### 9.3 壊す確かめ（`Controllers\OrdTfController.cs` を 1 か所ずつ一時的に壊して流し、戻した。`dotnet run` が起動のたびに組み直す）

| 壊した箇所 | 流したケース | 結果と落ちた行（`OrdTfDetailScreenTests.cs`）・落ち方の例 |
| --- | --- | --- |
| `Delete` の読み直しの失敗のとき、止まった理由のエラーも常に運ぶ（`PushMessage(TempMessage, OrdTfMessageRow.Error(rv.ErrorMessage))`） | CU-4 | 失敗。`DeleteVanishedAsync` の**行 1188**（戻った一覧の行の数）：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 出荷済の受注は削除できません。 \| (text-danger) 対象のデータは存在しません。]）` |
| `Back` の復元で 1 ページ目にする（`ExecuteSearch(model, 1)`） | CU-1 ×2・CU-2 ×2 | 4 件すべて失敗。`ExpectLastPageReturnAsync` の**行 1098**（戻った一覧の `#pageInfo`「2 / 2 ページ」の期待）：`But was: '1 / 2 ページ'` |
| `Back` の `SaveState` の後に hidden の `PPageNo` だけ元のページ（3）を残す（`model.PPageNo = st.PageNo`） | CU-1 ×2・CU-2 ×2 | 「前へ」の 2 件が失敗。**行 1105**（「前へ」の後の `#pageInfo`「1 / 2 ページ」の期待）：`But was: '2 / 2 ページ'`。「復帰」の 2 件は通った。仕様のとおり |
| `Back` が Session にだけ元のページ（3）を保持する（`SaveState` の間だけ `model.PPageNo = st.PageNo`） | CU-1 ×2・CU-2 ×2 | 「復帰」の 2 件が失敗。**行 1116**（足した受注の後の復帰の `#pageInfo`「2 / 3 ページ」の期待）：`But was: '3 / 3 ページ'`。「前へ」の 2 件は通った。仕様のとおり |

- 戻した後：`OrdTfController.cs` は壊す前と同じ（md5 `c3233402bee01fced81cc2d63febe2bd`。`git status` の差なし）。更新時刻を今にした。**壊した版の出力が残らないことの確かめ**：戻した後に足した 6 ケースを流し直し、CU-4 が合格・CU-3 が行 1188 の同じ Red の落ち方になった（壊した版なら CU-4 が落ちる）。さらに、その後の全件の流しでも、ほかのケースが合格した。
- 各壊し方の前に、プロセス・件数・メモリの確かめを、起動と別のコマンドで行った。
- **CU-3 の「続けて」を落とす壊し方**（8 章）は、CU-3 が段 4 の前で Red のため、段 4 の後に確かめる。

### 9.4 全件の流し（`MVC_Sample_Core\MVC_Sample.E2ETests` の全体。`--list-tests` は 330 件＝既存 324 件＋足した 6 件）

- 2026-12-13 01:01:49〜01:31:57。30 回（`OrdTfScreenTests` 115 件を 10 回・`OrdTfDetailScreenTests` 41 件を 4 回・`OrdTfEditScreenTests` 99 件を 9 回・`OrdTfReportScreenTests` 22 件を 2 回・`OrdTfShipScreenTests` 53 件を 5 回）。各回の `--list-tests` の件数は計画と一致し、合計は 330 件で重なりも欠けも無い。各回の出力を数えた：合格 325・失敗 5・合計 330。
- 失敗 5 件の内訳：
  - CU-3（意図した Red）が 1 件。
  - **揺れ 4 件**（既存の `OrdTfEditScreenTests` の「保存」のケース。17・18 回目〔01:19〜01:22〕に集中）：`保存_成功の後に詳細の表示で受注が消されていたら一覧にERR_NOTFOUNDと保存の完了が出て次の画面に残らない("登録")`・`保存_正しい入力は送信され処理中ダイアログが出る("登録")`・`保存_編集に成功すると詳細へ遷移し最新が出る`・`保存_送信中の2回目の送信は止める("登録")`。落ち方は `Locator expected to be visible／#orderList（または #detailList）`（保存の後の画面が出ない。時間切れ）。
  - この 4 件の流し直し（01:32）：3 件は合格、`保存_正しい入力は送信され処理中ダイアログが出る("登録")` だけ 1 回失敗（同じ落ち方）。その 1 件だけをもう一度流す（01:33）と**合格**。つまり**すべて、流し直して合格した揺れ**。保存の処理（ケース 2 の `Save`）は、この回で触っていない（足したのは詳細のテストと補助だけ。`AppHost.AppProcessId` は `DeleteRace` からしか呼ばれない）。
- 外の E2E・外の組み立ては、各回の前後で 0 件（途中に始まったもの無し）。メモリの空きは約 10 GB。件数の前後：始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。流しの前〔01:01〕・後〔01:32〕）。残ったテストのデータは無い。

## 10. 段 4（Green）の結果（実装役。2026-12-13）

- 直したのは `Controllers\OrdTfController.cs` の `Delete` の 1 か所（削除が止まり、最新の読み直しが `ERR-NOTFOUND` のとき、止まった理由が `ERR-CONFLICT`〔B層のメッセージ `OrdTfBusiness.MsgConflict`〕なら、`ERR-NOTFOUND` に加えて `ERR-CONFLICT` の行も `PushMessage(TempMessage, …)` で一覧へ運ぶ。出荷済の `ERR-BIZ` は運ばない）。BOM・CRLF は保った。テスト・B層・ビュー・appsettings.json は変えていない。計画：[docs/plan/test3-testfirst-OrdTfDetailCatchup-mvc-core.md](../plan/test3-testfirst-OrdTfDetailCatchup-mvc-core.md)。
- 足した 6 ケース（CU-1・CU-2 が各 2 ケース、CU-3、CU-4）は **6 件すべて合格**（01:39）。

### 10.1 段 4 の後の壊す確かめ（実装を 1 か所ずつ一時的に壊して流し、戻した。`dotnet run` が起動のたびに組み直す）

| 壊した箇所 | 流したケース | 結果と落ちた行（`OrdTfDetailScreenTests.cs` の `DeleteVanishedAsync`）・落ち方の例 |
| --- | --- | --- |
| `Delete`：止まった理由を問わず `ERR-CONFLICT` 側の行を常に運ぶ（`if (rv.ErrorMessage == MsgConflict)` を外す） | CU-3・CU-4 | CU-4 だけ失敗、CU-3 は通った。**行 1188**（戻った一覧の行の数）：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 出荷済の受注は削除できません。 \| (text-danger) 対象のデータは存在しません。]）` |
| `Back`：取り出した知らせを `TempData.Keep(TempMessage)` で残す | CU-3・CU-4 | 両方失敗。**行 1199**（`#btnBack` の後の一覧の `#messageArea` が空の期待）。CU-3：`期待 0：／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 対象のデータは存在しません。]`、CU-4：`期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]` |
| `Delete`：運んだ行を詳細向けの入れ物（`PushMessage(TempDetailMessage, OrdTfMessageRow.Error(latest.ErrorMessage))`）にも積む | CU-3・CU-4 | 両方失敗。**行 1196**（次の詳細の `#messageArea` が空の期待）：`期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]`。上の `Keep` の壊し方（行 1199）とは別の行 |

- 戻した後：`OrdTfController.cs` は直した版（md5 `367fcc38c09d9bda95e576cb007303ce`）。`git diff` は追加 3 行（`Delete` の 2 行〔コメントと分岐〕と更新履歴 1 行）だけ。更新時刻を今にした。**組み直しで古い出力が残らないことの確かめ**：戻した後に足した 6 ケースを流し直し、6 件すべて合格した（壊した版が残っていれば CU-3・CU-4 が落ちる）。その後の全件の流しでも同じ。
- 各壊し方の前に、プロセス・件数・メモリの確かめを、起動と別のコマンドで行った。

### 10.2 全件の流し（330 件）

- 2026-12-13 01:43:44〜02:14:33。30 回（段 2 と同じ分け方・同じ件数）。各回の出力を数えた：合格 329・失敗 1・合計 330。**足した 6 件は全件合格**（段 2 で意図した Red だった CU-3 も合格）。
- 失敗 1 件は、既存の `OrdTfEditScreenTests.保存_正しい入力は送信され処理中ダイアログが出る("登録")`（17 回目。02:02〜02:03）：段 2 と同じ揺れ（`Locator expected to be visible／#detailList`。保存の後の画面が出ない時間切れ）。**流し直して合格**（02:14。1 回）。保存の処理は触っていない。段 2 の全件の流しでは、同じ「保存」のケースが 4 件揺れ、流し直しで合格している。
- 外の E2E・外の組み立ては、各回の前後で 0 件（途中に始まったもの無し）。メモリの空きは約 10 GB。件数の前後：始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。流しの前〔01:43〕・後〔02:14〕）。残ったテストのデータは無い。
- 起動の待ち：各回の実時間とテストの期間の差は約 10〜20 秒（`dotnet run` の組み立てと起動）で、遅れは出なかった。
