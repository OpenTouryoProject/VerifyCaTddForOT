# テスト仕様：出荷ダイアログの 19 回目の申し送りの片付け・ケース 3（WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@aa8dbca（ブランチ proxy/ord-management。46c2472 からの差分は決定記録 DEC-ORD-94 の追加だけ〔`LLD/Decisions/Orders.md`・`LLD/Decisions.md` の件数。本文の変更は無い。ケースと期待は変わらない〕。決定記録 `LLD/Decisions` を含む）。本文 `HLD/Common.md` 7 節・`LLD/EventSpec/Orders.md`〔`EV-ORD-201`・`301`・`308`〕と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-28・34・35・52・87・91・92・93・94〕を合わせて読んだ。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT。最後の変更は 01321ee）の「画面共通」（同時に当たるメッセージをすべて出す）・「Web Forms」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfShipFollowup](./test3-testfirst-OrdTfShipFollowup.md) の「直す範囲」の **1（DEC-ORD-92 のケース）と、2・3 のうちケース 3 に当たる部分（DEC-ORD-93 と、持ち越しの型の有無の確かめ）**。ケース 2（MVC_Sample_Core）は別の回。
写し元（期待は仕様と規約から起こし、写したものは 1.1 の表で 1 件ずつ突き合わせた）：[ケース 1 のテスト仕様](./test3-testfirst-OrdTfShipFollowup-mvc-tests.md)（FU-1・FU-2。**形の参考だけ。ケース 1 の実装は根拠にしない**）、[出荷ダイアログ ケース 3](./test3-testfirst-OrdTfShipCase13-webforms-tests.md) の `SH-54`（確定・取消の後に受注が消えたとき。DEC-ORD-91）、[登録・編集 ケース 3](./test3-testfirst-OrdTfEditCase13-webforms-tests.md) の `C-37`（保存で消されていたとき）・`C-74b`（DEC-ORD-87）。**そのケースの期待は変えない**（足すだけ）。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・マスタ ページ（`footerScreen.master`）・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（段 4 の終わりに `git status` で確かめる）。
- **作るもの**：E2E `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス）に `FU-1`（`登録`・`編集`の 2 実行）・`FU-2`（`削除`・`出荷済`の 2 実行）を足す（2 章）。`TestData.cs` に、**窓を作る補助**（行のロック。2.3）を足す。**既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない）。
- **直す実装（段 4）**：保存の `ERR-CONFLICT` の後の再読み込みで受注が消えていたとき（`OrdTfEdit.aspx.cs` の保存の処理の `fresh.ErrorFlag` で出荷済でない分岐）、一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行を運ぶ（DEC-ORD-93。**必ず直す**）。一覧へ運ぶ入れ物（`OrdTfListState` の `ErrorKey`）は文字列 1 件なので、2 件運べるようにする（3 章）。**FU-1 と FU-2 `出荷済`は、今の作りが満たす見込み**（3 章。段 2 で実測する）。
- **テストのプロジェクト・アプリの起動・ログイン・ブラウザ**は登録・編集の前の回のとおり（`AppHost`・`TestData`・`MessageRows`・`Ctx`・`NewCtx`・`NewEditOrder`・`FillRegisterAsync`・`ListSearchAsync`・`SetAsync`・`ClickAsync`・`ClickNoPostAsync`・`PostbackAsync`・`ExpectRowsAsync`・`ExpectNoRowsAsync` は作成済み。**新しいプロジェクトは作らない**）。E2E の日付は 2198 年。`[SetUp]` でログイン、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。**操作の前に `Expect` で要素を待つ**。この回のケースに確認ダイアログは出ない。
- **設定（実物を読んだ）**：`WebForms_Sample\app.config` は `FxScreenTransitionMode` = `off`（このため `FxScreenTransitionCheck` = `on` は効かない）・`FxDoubleTransmissionCheck` = `on`（画面の script が二重送信を止める。仕掛けは保存の POST を 1 回だけ捕まえて返すので影響しない見込み。段 2 で確かめる）。
- **`TestData` に足すもの**：窓を作る補助（`HoldCustomerLock`。2.3）だけ。それ以外（`NewOrder`・`NewDetail`・`BumpOrder`・`ShipOrder`・`DeleteOrder`・`Track`・`CleanUp`）は足りる（確かめた）。`OrdTfEditScreenTests` に private で足す部品は `RowOf(orderId)`・`HookSaveAsync`・`ExpectNoStaleMessagesAsync`・フィールド `routed`・`hookId`（`OrdTfShipScreenTests` の同名と同じ形）。
- **データを書き換えるテスト**：**テストが作った顧客・担当者・配送業者・商品・受注だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。FU-1 `登録`が画面の保存で作る受注は、**仕掛けの中で `data.Track(id)` に記録し**、テストが消す（顧客 K の受注として `CleanUp` も消す。二重の守り）。落ちても `TearDown` の `CleanUp` で消える。**FU-2 `削除`の行のロックは、テストが作った顧客 K2 の行にだけかける**（コミットせずに書き換えて持ち、必ずロールバックする。`TearDown` の前に必ず外す。2.3）。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と終わりが違えば止まって報告（受注 ID の最大は比べない）。接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- **段 1 でテストは流していない**。DB への問い合わせは、窓の作り方（2.3）が成り立つかの読み取りだけ（`sys.databases` の `is_read_committed_snapshot_on` = 0・`snapshot_isolation_state` = 0、`VIEW SERVER STATE` の権限あり。更新なし）。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）：`MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`「他の利用者によって更新されています。最新の内容を読み込み直してください。」・`MsgShipped`「出荷済の受注は編集できません。」（いずれも `OrdTfEditScreenTests` に定数がある）・保存の完了「受注 ID nnn を保存しました。」（`EV-ORD-308` 手順 6）。

## 1. 契約と突き合わせ

### 1.1 写し元との突き合わせ

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| ケース 1 FU-1：保存の POST（フォーム送信。302）を `page.RouteAsync("**/*")` で捕まえ、`FetchAsync(MaxRedirects = 0)`（コミット）→ `Location` から id を読む → `DeleteOrder` → `FulfillAsync` | **同じ形**。ケース 3 の保存はポストバックで、成功すると `OrdTfEdit.aspx` への POST が 302（`OrdTfDetail.aspx?id=<n>` へ）を返す（`C-74b` の補助 `ClickSaveAndWaitPostAsync` のコメントが「302 でよい」）。遷移先の GET を route で捕まえる作りは使えない（ケース 1 の段 2 で、Chromium 系は続く要求を route に回さないと確かめ済み。E2E は `Channel = "msedge"`）。`Location` は `HeadersArray` を `OrdinalIgnoreCase` で探す（辞書の添字は使わない）。**ブラウザが返した 302 に追従するか・`PostbackAsync` の POST 応答の待ちが捕まえた応答で満たされるか**は推測なので、段 2 で実測し 3 章に書く | 実装の決定（作り方だけが変わる）。順序は同じ（応答の後・遷移の前）。`SH-54`（ケース 3。`OrdTfShipScreenTests`）も `FetchAsync` → `DeleteOrder` → `FulfillAsync` の形で動いている |
| ケース 1 FU-1 の期待：エラー → 情報の 2 行（`ErrorRow(MsgNotFound)`・`InfoRow("受注 ID … を保存しました。")`） | **同じ**（仕様から起こした期待。ケース 3 の画面の結果でも同じ） | DEC-ORD-92・`EV-ORD-308` 手順 6・`EV-ORD-201` 手順 1 |
| ケース 1 FU-1 の次の画面の確かめ：o2 の詳細の `#messageArea` が空 → 一覧へ戻って空 → o2 の編集の `#messageArea` が空 | **同じ形**（ケース 3 の部品に合わせる：一覧の行のリンクは通常のクリックで詳細へ、`#btnBack` は `<a href="OrdTf.aspx?back=1">`、`#btnEdit` は `ClickNoPostAsync`。2.3 の `ExpectNoStaleMessagesAsync`）。対象の仕様の「あわせて、その後に開いた詳細・編集の画面に古い完了・エラーが残らない」 | 規約「画面共通」（当たらないメッセージは出さない。o2 の画面に o の保存の完了・衝突は当たらない） |
| ケース 1 FU-2 `削除`：保存の POST が 302（編集の読み込み `Edit?mode=edit&id=<o>` へ）を返した後、**編集の GET の前**に受注を消す | **使えない**：ケース 3 の保存の `ERR-CONFLICT` は、**保存と同じ要求の中**で最新を読み直す（`CallEditInit("edit", id)`）ので、「衝突の判定の後・再読み込みの前」はブラウザとサーバの間（HTTP）に現れない。別の作りで窓を作る（2.3 の行のロック）。期待（2 行）はケース 1 と同じ | DEC-ORD-93。実装の決定（窓の作り方だけが変わる） |
| ケース 1 FU-2 `出荷済`：`ShipOrder` を保存の前に行う（C-74b と同じ）→ 詳細の 2 行 → 一覧・o2 の詳細・o2 の編集に古い行が残らない | **同じ形**。ケース 3 でも C-74b は詳細の 2 行まで（次の画面を見ない）。持ち越しの型が無い見込み（3.1）の**回帰の確かめ**として足す | 対象の仕様 3「ケース 3 に同じ型があるかも段 1 で確かめる」。DEC-ORD-87 |
| `SH-54`（ケース 3）：確定・取消の POST を捕まえて受注を消す。`#CustomerID` = K（保持された一覧状態）・`#totalCount` | **形だけ使う**（出荷の経路は範囲外）。FU-1 の `#CustomerID` = K・`#totalCount` =「全 1 件」は同じ | DEC-ORD-28・52 |
| `SH-54`：詳細から開いたときだけ DEC-ORD-91 が当たる（一覧から開いたときは一覧に留まる） | **当たらない**：保存は、登録・編集の画面から詳細へ遷移する（`EV-ORD-308` 手順 6）ので、起点の別が無い | `EV-ORD-308` |
| `C-37`：保存で消されていたら一覧へ `ERR-NOTFOUND`（`DeleteOrder` を保存の前に行う） | **別のケース**：C-37 は保存そのものが `ERR-NOTFOUND`（更新されない。一覧は 1 行）。FU-1 は保存が成功した後、詳細の表示で消えていた場合。FU-2 `削除`は保存が `ERR-CONFLICT` になった後、再読み込みで消えていた場合 | `EV-ORD-308` 手順 4-2・手順 6 と `EV-ORD-201` 手順 1 は別の分岐 |

### 1.2 登録・編集の両方に当てる（対象の仕様の「段 1 で決める」）

**決めた：FU-1 は登録（新規）と編集の両方に足す**（`TestCase`：`登録`・`編集`。ケース 1 と同じ）。
根拠：`EV-ORD-308` の手順 5（コミット）・6（完了メッセージ・`SC-ORD-02` へ遷移）は登録モード（手順 3）・編集モード（手順 4）に共通で、DEC-ORD-92 の問いも「登録・編集の保存」。実装の側でも、保存の成功は 1 本（`OrdTfDetailNotice.Put(false, …)` → `DetailUrl`）で登録・編集が分かれない。**登録だけ・編集だけにすると、片方が壊れても通る**。これは仕様の決定ではない（決定記録・本文が既に決めている適用範囲）。FU-2 は編集（保存の `ERR-CONFLICT` は編集だけ）。

### 1.3 テストが固定する契約（実装の決定。振る舞いは変えない）

| 対象 | 指定 |
| --- | --- |
| 戻り先 | 保持された一覧状態の一覧（`#orderList` が見え、`#orderId` は無い。`#CustomerID` = K・`#totalCount`）。DEC-ORD-28 |
| 一覧の `#messageArea` | **FU-1：エラー → 情報の 2 行**。**FU-2 `削除`：エラー 2 行**（`ERR-NOTFOUND` と `ERR-CONFLICT`。順は問わない：`ExpectRowsAsync` は同じ種類の行の順を問わない）。DEC-ORD-92・93 |
| 運び方・入れ物 | **固定しない**（Session の入れ物でも別でも、画面の結果だけを見る）。**次の画面（o2 の詳細・編集・一覧）に古い行が残らないこと**だけを期待にする |
| 遷移の仕掛け・窓の作り方 | 2.3 |

## 2. ケース

### 2.1 DEC-ORD-92（FU-1）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-1 | 保存_成功の後に詳細の表示で受注が消されていたら一覧にERR_NOTFOUNDと保存の完了が出て次の画面に残らない（TestCase：`登録`／`編集`） | EV-ORD-308 手順 6, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-35（保存の完了は情報）, DEC-ORD-92, 規約：画面共通（同時に当たるメッセージをすべて出す。当たらないメッセージは出さない） | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）と、**同じ K の別の受注 o2**（`data.NewOrder(customerId: c.K, orderDate: 2198/03/02, requiredDate: 2198/12/31)`。明細なし。未出荷）。**`編集`だけ**：編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)` の明細 1 行。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（検索の結果・一覧状態が保持された後に次へ進むため）。② `登録`：`FillRegisterAsync(c)`。`編集`：`RowOf(o)` の受注 ID のリンクをクリック → `#orderId` = o → `ClickNoPostAsync("#btnEdit")` → `#CustomerID` が見える → `SetAsync("#Freight", "7")`。③ **仕掛けを仕込む**（2.3。保存の POST を捕まえ、`Location` が `OrdTfDetail.aspx?id=<n>` で n が o2 でないとき、`登録`は `data.Track(n)` の後、どちらも `TestData.DeleteOrder(n)`。n を `hookId` に記録）。④ `ClickAsync("#btnMain1")`（保存） | ① 保存が成功し（応答の 302 を捕まえて返す）、**一覧が表示される**（`#orderList` が見え、`#orderId` は無い）。② `hookId` > 0（仕掛けが働いた。`編集`は `hookId` = o）。③ `#messageArea` が **エラー 1 行 `MsgNotFound`・情報 1 行「受注 ID `hookId` を保存しました。」の 2 行**（`ExpectRowsAsync(…, ErrorRow(MsgNotFound), InfoRow(…))`。エラーが先）。④ `#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(hookId)` が 0 件・`RowOf(o2)` が 1 件。⑤ **次の画面に残らない**：`ExpectNoStaleMessagesAsync(o2, true)`（o2 の詳細の `#messageArea` が空 → `#btnBack` → 一覧の `#messageArea` が空 → o2 の詳細 → `#btnEdit` → o2 の編集の `#messageArea` が空） |

### 2.2 DEC-ORD-93 と持ち越しの回帰（FU-2）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-2 | 保存_ERR_CONFLICTの後の再読み込みで受注が消えるか出荷されても古いメッセージが次の画面に残らない（TestCase：`削除`／`出荷済`） | EV-ORD-308 手順 4-2（`ERR-CONFLICT`）, EV-ORD-301 手順 3-1（`ERR-NOTFOUND`）・手順 3-2（出荷済）, 共通仕様 7 節, HLD/Common.md 4 節（種類の区別）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-34, DEC-ORD-87, DEC-ORD-93, 規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない） | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)`）・**同じ K の別の受注 o2**（FU-1 と同じ形） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンクをクリック → `#orderId` = o → `ClickNoPostAsync("#btnEdit")` → `#CustomerID` が見える → `SetAsync("#ShipCity", "Osaka")`。② **他の利用者の更新**：`削除`は `TestData.BumpOrder(o, 99.00m)`（保存を `ERR-CONFLICT` にする）。`出荷済`は `TestData.ShipOrder(o)`（C-74b と同じ。保存を `ERR-CONFLICT` にし、出荷済にする）。③ **`削除`だけ**：窓を作る（2.3。顧客 K2 の行のロックを保持し、保存を押す → 保存の要求が最新の読み直しで待たされるのを待つ → `TestData.DeleteOrder(o)` → ロックを外す）。**`出荷済`は仕掛けを使わない**。④ `#btnMain1`（保存）を押す（`削除`は押した後に③の続きを行ってから応答を待つ） | **`削除`**：① 一覧が表示される（`#orderList` が見え、`#orderId` は無い）。② `#messageArea` が **エラー 2 行（`MsgNotFound`・`MsgConflict`。順は問わない）**。③ `#CustomerID` = K・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。④ `ExpectNoStaleMessagesAsync(o2, false)`（一覧の次の画面に古い行が残らない）。**`出荷済`**：① 詳細が表示される（`#detailList` が見え、`#orderId` = o・`#CustomerID` は無い）。② `#messageArea` が **エラー 2 行（`MsgConflict`・`MsgShipped`。C-74b と同じ）**。③ `#btnBack` → 一覧が表示され、`#messageArea` が空。④ `ExpectNoStaleMessagesAsync(o2, false)` |

- **FU-2 `削除`の一覧の 2 行は DEC-ORD-93 で決まった**（順は問わない）。**次の画面に残らないこと**は、規約「画面共通」（当たらないメッセージは出さない）で決まる。
- FU-2 `出荷済`は、**C-74b と同じく `TestData.ShipOrder(o)` を保存の前に行い、仕掛けは使わない**（`ShipOrder` も `RowVersion` を進めるので保存は `ERR-CONFLICT`）。C-74b は変えない（詳細の 2 行まで。FU-2 は次の画面を見る）。

### 2.3 仕掛け・窓の作り方・部品（`OrdTfEditScreenTests` と `TestData`）

**(a) 保存の POST を捕まえる仕掛け（FU-1 の 2 実行）**：ケース 1 の `HookSaveAsync` と同じ形。

```text
HookSaveAsync(locationRe, shouldAct, act)：page.RouteAsync("**/*", …)。保存を押す直前に仕込む
  try
    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)   // POST の最初の 1 回だけ
      IAPIResponse r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });   // サーバにコミットさせる
      if (r.Status == 302 && r.HeadersArray から Name が "Location" に OrdinalIgnoreCase で合う値が locationRe に合う)
         id を読む → shouldAct(id) なら act(id) を行い、hookId = id
      // Location が無い・合わない応答は、何もせずそのまま返す
      await route.FulfillAsync(new RouteFulfillOptions { Response = r });
    else
      await route.ContinueAsync();
  catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }
```

- FU-1 の `locationRe` は `OrdTfDetail\.aspx\?id=(\d+)`。`shouldAct` は id が o2 でないこと。`act` は `登録`なら `data.Track(id)` の後 `TestData.DeleteOrder(id)`、`編集`は `TestData.DeleteOrder(id)`。
- 仕掛けは保存の**直前**に仕込む（仕込んだ後の最初の POST が保存になるよう、`SetAsync("#Freight", …)` の POST〔`#Freight` はポストバックする〕の後に仕込む）。
- 仕掛けが働かなければ（消されない）、FU-1 は詳細が表示されて「一覧が表示される」の期待で落ちる（`hookId` > 0 の `Assert` も別に置く）。

**(b) 窓を作る（FU-2 `削除`）：行のロック**。ケース 3 では、保存の `ERR-CONFLICT` の判定と最新の読み直し（受注が消えていたかの判定）が**同じ要求の中**で続けて起きるので、HTTP の間には窓が無い。**DB で窓を作る**：

```text
TestData（static クラスのメンバー。テストの補助）
  class CustomerLock : IDisposable
    HoldCustomerLock(customerId)：専用の接続を開き、トランザクションを始め（既定の READ COMMITTED）、
        UPDATE Customers SET CompanyName = CompanyName + N'x' WHERE CustomerID = @k（値が変わる更新。**変える列は、顧客の選択肢の SELECT が読む索引に入っている CompanyName**。段 2 の実測：`Phone` では、その SELECT が索引だけを読み、待たされなかった）を実行し、コミットせずに持つ。@@SPID を覚える
    WaitUntilBlockedAsync(hostProcessId, timeoutMs)（**非同期**：同期で待つと NUnit の同期コンテキストが塞がり、保存の click の続きが進まない。段 2 の実測）：sys.dm_exec_requests を sys.dm_exec_sessions と結合し、blocking_session_id = 覚えた SPID で、
        かつ host_process_id が AppHost の起動した iisexpress の PID（`AppHost.AppProcessId`）の要求だけを拾う（**program_name では絞れない**：アプリもテストも「Framework Microsoft SqlClient Data Provider」。段 2 の実測）
        （別のプロセスの同じ SELECT を取り違えない）。現れるまで、短い間隔で確かめる（上限つき）。
        現れたら、その要求の SQL（sys.dm_exec_sql_text）を返す。上限までに現れなければ null
    Dispose()：ROLLBACK して接続を閉じる（ロックを外す）
```

- **使い方**（FU-2 `削除`）：`K2`（`Ctx` の `c.K2`。受注 o の顧客 K ではない、テストが作った顧客）の行をロック → 保存を押す（応答を待たない：`Task save = ClickAsync("#btnMain1")`。`PostbackAsync` は POST の応答を待つので、ロックを外すまで終わらない）→ `await WaitUntilBlockedAsync`（上限 10 秒）→ **`Assert`：待たされている SQL が顧客の選択肢の SELECT（`OrdTfCustomers.sql`。`FROM Customers`・`ORDER BY`・`WHERE` なし）であること**（保存の要求が、衝突の判定の後、最新の読み直し〔`OrdTfEditInit` の手順 1。顧客の選択肢が先〕で待たされている印。違えば、窓の作り方が合っていないので `Assert.Fail` する）→ `TestData.DeleteOrder(o)` → `CustomerLock.Dispose()` → `await save`。ロックは `finally`／`TearDown` でも必ず外す。
- **成り立つ理由（コードを読んだ。段 2 で実測する）**：B層 `UOC_OrdTfSave` の編集は、受注の UPDATE（RowVersion の条件）→ 0 件ならその受注の件数で `ERR-CONFLICT`／`ERR-NOTFOUND` を分ける。その後、P層が `CallEditInit("edit", id)`（別の B層の呼び出し）で最新を読み直す。その手順 1 は**顧客の選択肢（`Customers` の全行の SELECT）が最初**で、受注の SELECT（手順 3-1）はその後。保存の中の顧客の確かめは `OrdTfExistsCustomer.sql`（主キーの 1 行）で、K2 の行には触れない。DB は `is_read_committed_snapshot_on` = 0（読み取りが、コミットされていない変更のある行で待たされる）。
- **壊れうる点**（段 2 で実測して書く）：保存の前に待たされる（読み直しより前に K2 の行を読む処理がある）と、`DeleteOrder` の後の保存が `ERR-NOTFOUND`（`C-37` の形）になり、一覧は 1 行。**待たされている SQL の `Assert` がこれを見分ける**。**窓が作れないと分かったら、段 2 で止まって報告する**（直し方は実測を見て決める）。
- **ロールバックする書き込みである**：テストが作った顧客 K2 の行を、コミットせずに書き換えて持ち、**必ずロールバックする**（`Dispose`・`finally`・`TearDown` でも）。コミットしないので DB には残らない。**読み取りだけの `SELECT … WITH (XLOCK)` は使わない**：READ COMMITTED には、コミットされていない変更が無いページは行の共有ロックを取らずに読む最適化があり、行を変えない X ロックでは顧客の全行の SELECT が待たされない見込みのため。値を変える更新なら、全行を読む SELECT は K2 の行で待たされる（ほかの行は待たされない）。**待たされることは段 2 で実測し、窓が成り立ったことを書く**。`PAGLOCK` は同じページの K の行（保存の中の確かめ）も止めうるので採らない。

**(c) 部品**（`OrdTfEditScreenTests` の private）：

```text
RowOf(orderId)：#orderList tbody tr のうち、td:first-child a:text-is('<id>') を持つ行（OrdTfShipScreenTests の同名と同じ）
ExpectNoStaleMessagesAsync(o2, backFirst)：
  #orderList が見える → RowOf(o2) のリンクをクリック → #orderId = o2・#detailList が見える → #messageArea が空
  backFirst なら：#btnBack（<a href="OrdTf.aspx?back=1">）をクリック → #orderList が見える → #messageArea が空 → RowOf(o2) のリンクをクリック → #detailList・#orderId = o2
  ClickNoPostAsync("#btnEdit") → #CustomerID が見える・#orderId = o2 → #messageArea が空
  （画面が替わったことを、その画面にだけある要素で待ってから #messageArea を見る。待ちは Long）
```

## 3. 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

- **FU-1 `登録`・`編集`：最初から通る見込み**（Red にならない）。根拠（コード）：`OrdTfDetail.aspx.cs` の `UOC_FormInit` は、**先頭で `OrdTfDetailNotice.Take()`（Session の値を取り出して消す）**、`CallDetail` が `ERR-NOTFOUND` なら、取り出した**情報の行を一覧向けの `OrdTfListState.InfoKey` へ移し**（DEC-ORD-91・92）、エラーを `ErrorKey` に積んで `FxRedirect(BackUrl)`（`?back=1`）する。一覧の `UOC_FormInit` は `back=1` のときだけ `ErrorKey`・`InfoKey` を取り出して消し、エラー → 情報の順に出す。**HEAD で流して確かめる**。
- **FU-2 `出荷済`：通る見込み**（持ち越しの型が無い。3.1）。**HEAD で流して確かめる**。
- **FU-2 `削除`：Red の見込み**。`OrdTfEdit.aspx.cs` の保存の `ERR-CONFLICT` の分岐は、`fresh.ErrorFlag` で出荷済でなければ `OrdTfListState.PutMessage(ErrorKey, fresh.ErrorMessage)`（`ERR-NOTFOUND` だけ）として `ListBackUrl` へ返し、`rv.ErrorMessage`（`ERR-CONFLICT`）を捨てる。一覧の `ExpectRowsAsync` が行の数（期待 2・実際 1）で落ちる見込み。**窓が成り立っていること（2.3 の `Assert`）が前提**。
- **直し（この回の範囲に入る。DEC-ORD-93）**：上の分岐で `ERR-CONFLICT` も一覧へ運ぶ。**実装の決定**：`ErrorKey` は文字列 1 件（`PutMessage` が上書き・`TakeMessage` が 1 件を返す・一覧が 1 行を足す）なので、**エラーを 2 件運べるようにする**（運び方は固定しない。例：複数の行を 1 つの値に持ち、一覧が行ごとに足す。計画に書く）。既存の呼び出し（1 件）の振る舞いは変えない。
- **回帰として残すか（対象の仕様の「段 1 で決める」）：残す**。FU-1 は編集の保存の後の経路（DEC-ORD-92）を守る唯一のケース（`SH-54` は出荷の経路、`C-37` は保存そのものの `ERR-NOTFOUND`）。FU-2 `出荷済`は、`C-74b` が見ない「詳細の次の画面に古い行が残らない」を守る。

### 3.1 ケース 3 に持ち越しの型（読んだキーが残って次の画面に出る）があるか（実物のコードで確かめた。段 2 で実測する）

| 運び方（Session） | 取り出し | 持ち越しの余地 |
| --- | --- | --- |
| `OrdTfDetailNotice`（キー `OrdTfDetailNotice`。保存の完了・出荷済・`ERR-CONFLICT`・出荷の完了） | 詳細の `UOC_FormInit` の**先頭**で `Take()`（`Session.Remove`）。受注 ID の無い・数値でない URL でも、先に取り出して捨てる。画面に出すかは取り出した後に決める | **無い**：取り出しと消去が 1 つの操作で、取り出さずに残る分岐が無い（コードを読んだ）。ケース 1 の持ち越しは、MVC 5 の `TempData` が「読んだキーを、リダイレクトで終わる要求では残す」ことで起きた。Session には当たらない |
| `OrdTfListState.ErrorKey`・`InfoKey`（一覧へ戻ったときのエラー・情報） | 一覧の `UOC_FormInit` が `back=1` のときに `TakeMessage`（`Session.Remove`） | **無い**：`PutMessage` を呼ぶ所（編集の保存・編集の読み込み・詳細・出荷）は、すべて `?back=1` の一覧へ返す（`ListBackUrl`・`BackUrl`。コードを読んだ。出荷ダイアログ経由は `SH-54`・`55` が確かめ済みで範囲外）。`back=1` でない一覧を開いても残る値は、次に `back=1` で開くまで持ち越されうるが、その経路は今の画面遷移に無い |
| 保存の `ERR-CONFLICT` の再読み込み | **保存と同じ要求の中**で行い、運ぶ入れ物が読み込みの要求にまたがらない（ケース 1 のように、`Edit` の GET が保存の行を読む形が無い） | **無い** |

**結論：持ち越しの型は無い見込み**。FU-2 `出荷済`と FU-1 の次の画面の確かめを**回帰として残す**（段 2 で通れば、実測でも無いことになる）。**ただし DEC-ORD-93 は当たる**（上の FU-2 `削除`）。

詳細の `ERR-NOTFOUND` の分岐は、**取り出した情報の行だけ**を一覧へ移し、エラーの行は移さない（`if (!n.Key)`）。保存の `ERR-CONFLICT` の後、再読み込みが出荷済で詳細へ戻し（`Put(true, ERR-CONFLICT)`・`Put(true, 出荷済)`。DEC-ORD-87）、**その詳細の表示の前に受注が消えていた**とき、一覧にはどちらのエラーも運ばれない（`ERR-NOTFOUND` だけ）。**この組み合わせの期待は仕様に無い**ので、ケースを作らない（6 章の D-1。DEC-ORD-94 で決まり、この回の範囲外）。

### 3.2 段 2 の結果（HEAD の実装で流した。2026-12-07 04:09〜04:41。WebForms_Sample.E2ETests・net48。実装役の流し）

**足したケース（4 実行）**

| ケース | HEAD の結果 | 落ちた Expect と落ち方（`But was:` に当たる実際の値） |
| --- | --- | --- |
| FU-1 `登録`・`編集` | **最初から通った**（見込みどおり） | — |
| FU-2 `出荷済` | **最初から通った**（見込みどおり。持ち越しの型は無い） | — |
| FU-2 `削除` | **Red（期待で落ちる）** | 一覧の `ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。DEC-ORD-93 の `ERR-CONFLICT` が出ない（見込みどおり）。**窓は成り立った**（下の実測）。このため、`削除`の「次の画面に古い行が残らない」確かめ（o2 の詳細・編集）には、HEAD では届いていない（Green の後に書き足す） |

**確かめたこと（見込みを実測で）**

- **窓（2.3(b)）は成り立つ**。待たされた SQL の実測値：`-- OrdTfCustomers : customer choices for SC-ORD-01 (CompanyName ascending) SELECT CustomerID, CompanyName FROM Customers ORDER BY CompanyName ASC, CustomerID ASC`（顧客の選択肢の SELECT。保存の `ERR-CONFLICT` の後の最新の読み直しで、K2 の書き換え済みの行に待たされている）。`host_process_id` は iisexpress の PID と一致（例：18924 = 18924）。`program_name` はアプリもロックの接続も `Framework Microsoft SqlClient Data Provider` で、絞れない。
- **設計の訂正が 2 つ要った（実測）**：(1) 書き換える列が `Phone` では待たされない（顧客の選択肢の SELECT は `CompanyName` の索引だけを読む）→ `CompanyName` の書き換えにした（コミットしない）。(2) 待ちを同期で行うと、NUnit の同期コンテキストが塞がり、保存の click の続きが進まず POST が出ない → 非同期（`WaitUntilBlockedAsync`）にした。
- **`PostbackAsync` は、捕まえて返した応答で終わる**：保存の POST は 150〜300 ms で 302 が返る（応答のイベントに現れる）。**ブラウザは返した 302 に追従した**（FU-1 は一覧、FU-2 削除は一覧に遷移した）。`Location` は `HeadersArray` を `OrdinalIgnoreCase` で探して読めた（`hookId` の `Assert` が通った）。
- **`FxDoubleTransmissionCheck` = `on` の影響**：保存の POST を 1 回だけ捕まえて返す仕掛けに影響は無かった。
- **持ち越しの型**：FU-2 `出荷済`が通ったので、実測でも無い（3.1 の結論どおり）。

**壊す確かめ（4 章。HEAD の実装を 1 か所ずつ壊して FU-1・FU-2 の 4 実行を流し、戻した。FU-2 `削除`は壊す前から Red なので、ここでは見ない）**

| 壊した箇所 | 落ちたケースと落ち方（`But was:` に当たる実際の値） |
| --- | --- |
| 1：`OrdTfDetail.aspx.cs` の `ERR-NOTFOUND` の分岐の、情報の行を `InfoKey` へ移す行（100 行） | FU-1 `登録`・`編集`が落ちた（FU-2 `出荷済`は通る）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID 219343 を保存しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）`（`編集`は受注 ID 219345 で同じ形） |
| 2：`OrdTfDetailNotice.Take()` の `Session.Remove(Key)`（416 行） | FU-1 `登録`・`編集`が落ちた：一覧の 2 行は通り、o2 の詳細で `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 219351 を保存しました。]）`。FU-2 `出荷済`も落ちた：o2 の詳細で `行の数が違う（期待 0：／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 | (text-danger) 出荷済の受注は編集できません。]）` |
| 3：`OrdTfListState.TakeMessage` の `Session.Remove(key)`（`OrdTf.aspx.cs` の 665 行） | FU-1 `登録`・`編集`が落ちた：一覧の 2 行は通り、`#btnBack` の後の一覧で `行の数が違う（期待 0：／実際 2：[(text-danger) 対象のデータは存在しません。 | (text-info) 受注 ID 219359 を保存しました。]）`。FU-2 `出荷済`は通る |
| 4：運ばれたメッセージを詳細に足す行（110 行の `foreach (… notices) this.AddMessage(…)`） | FU-2 `出荷済`だけが落ちた：詳細の `行の数が違う（期待 2：Error:他の利用者によって更新されています。最新の内容を読み込み直してください。, Error:出荷済の受注は編集できません。／実際 0：[]）`（FU-1 は通る） |

戻した後：`OrdTfDetail.aspx.cs`・`OrdTf.aspx.cs` は壊す前の控えと同一（`cmp`。`git status` に出ない）。更新時刻を今にして MSBuild で組み直した。戻した後の流しで FU-1 `登録`が 1 回落ちた（6 秒。**落ち方は不明（記録なし。流しのログに失敗の行だけが残り、`But was:`・例外の型を控えていない。trx も出していない）**。段 4 で同じ揺れが出たら、落ち方を控える）。組み直した直後の最初の流しで出た**揺れ**。原因は確かめていない（画面のコンパイルの待ちの疑いはあるが、落ち方を控えていないので確かめられない）。単独で流し直して FU-1 の 2 実行とも合格（04:40〜04:41）。FU-2 `出荷済`は戻した後も通り、`削除`は Red のまま。

**全件（クラスごとに 1 回ずつ。流しの前後に `db-counts.ps1`）**

| クラス | 時刻 | 結果 | WU-1 の温め |
| --- | --- | --- | --- |
| `OrdTfEditScreenTests` | 04:09:09〜04:16:34（7 分 21 秒） | 94 件中 93 合格・1 失敗（FU-2 `削除`。上の期待で落ちた） | 8.0 秒 |
| `OrdTfShipScreenTests` | 04:16:37〜04:22:39 | 65 件すべて合格 | 4.9 秒 |
| `OrdTfScreenTests` | 04:22:43〜04:29:02 | 85 件すべて合格 | 8.6 秒 |
| `OrdTfDetailScreenTests` | 04:29:03〜04:31:32 | 35 件すべて合格 | 4.9 秒 |

- **件数**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）は、どの流しの前後も、壊す確かめの前後も始めの値どおり。K2 の書き換えのロールバックも確かめた（顧客 91）。
- **WU-1 の温め**：4.9〜10.4 秒で、時間切れ無し。温めの後の各クラスの最初の画面の揺れは無かった（上の戻した後の 1 件は、温めの後ではなく、Web の組み直しの直後）。
- **揺れ（期待以外の例外）**：全件の流しでは 0 件。上の戻した後の 1 件のみ（流し直して合格）。
- **ほかのテストのプロセス**：このリポジトリの外の `C:\MultiPurposeAuthSite` の E2E（`dotnet test`・iisexpress 2 つ・testhost）が 04:04 から動いていた（止めていない。このリポジトリのパス・`Northwind2` は使っていない）。各流しの前後のスナップショットに、その iisexpress・testhost が重なって出た（ID は流しごとに変わる）。結果と揺れには影響が無かったとみられる。**環境の事故**：最初の全件の流しは、私がスクリプトを二重に起動したため無効にして（テストのデータが残った。司令役が確かめて消した）、04:09 からやり直した。

### 3.3 段 4 の結果（Green。2026-12-07 05:07〜05:36。実装は `OrdTfEdit.aspx.cs`・`OrdTf.aspx.cs`〔`OrdTfListState.PutMessages` の追加と、一覧の `UOC_FormInit` の行ごとの出し方〕。計画：[docs/plan/test3-testfirst-OrdTfShipFollowup-webforms.md](../plan/test3-testfirst-OrdTfShipFollowup-webforms.md)）

- FU-1・FU-2 の 4 実行が通った（05:07〜05:08）。テストは変えていない。**FU-2 `削除`は、一覧の 2 行（`ERR-NOTFOUND`・`ERR-CONFLICT`）に加えて、「次の画面（o2 の詳細・編集）に古い行が残らない」確かめ（`ExpectNoStaleMessagesAsync(o2, false)`）まで届いて通った**（HEAD では一覧の行の数で先に落ちて届いていなかった）。窓は Green の後も成り立った（待たされた SQL は 3.2 と同じ顧客の選択肢の SELECT。`host_process_id` = iisexpress の PID、例：22244 = 22244）。
- **壊す確かめ**（直した実装を 1 か所ずつ壊し、FU の 4 実行を流して戻した。戻した後は `cmp` で同一・更新時刻を今にして組み直した）：

| 壊した箇所 | 落ちたケースと落ち方（`But was:` に当たる実際の値） |
| --- | --- |
| a：`OrdTfEdit.aspx.cs` の `PutMessages(ErrorKey, fresh.ErrorMessage, rv.ErrorMessage)` の 2 件目 `rv.ErrorMessage` を外す（DEC-ORD-93 の直し） | FU-2 `削除`だけが落ちた（FU-1 の 2 実行・FU-2 `出荷済`は通る）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）` |
| b：`OrdTf.aspx.cs` の一覧が、取り出したエラーを改行で割らず 1 つの `AddMessage(true, error)` で出す | FU-2 `削除`だけが落ちた：`行の数が違う（期待 2：…／実際 1：[(text-danger) 対象のデータは存在しません。…`（2 つの文言が 1 行に入る）。FU-1 の 2 実行・FU-2 `出荷済`は通る |

- 壊す確かめ a の 1 回目の流しは、**揺れ**（環境）で無効にした：`OneTimeSetUp` の温め（WU-1）が「画面「ログイン」（/Aspx/start/login.aspx）：Timeout 180000ms exceeded」（`System.InvalidOperationException` の中の `System.TimeoutException`）で落ち、4 実行すべてが SetUp で落ちた（各 3 分 25 秒）。直前に全件の流しを終えた後で Web を組み直した直後の最初のアクセス（05:28:52〜05:32）。期待の失敗ではない。a だけを流し直して（05:35）上の落ち方を得た。**段 2 の「戻した後」の揺れと同じ型かは分からない**（段 2 では落ち方を控えていない）。
- **全件（クラスごとに 1 回ずつ、スクリプトは 1 回だけ起動。起動の後に、スクリプトと `dotnet test` の親子が 1 組だけであることを確かめた。流しの前後に `db-counts.ps1`）**：

| クラス | 時刻 | 結果 | WU-1 の温め |
| --- | --- | --- | --- |
| `OrdTfEditScreenTests` | 05:09:03〜05:15:32 | 94 件すべて合格 | 7.2 秒 |
| `OrdTfShipScreenTests` | 05:15:33〜05:20:14 | 65 件すべて合格 | 4.6 秒 |
| `OrdTfScreenTests` | 05:20:15〜05:26:04 | 85 件すべて合格 | 5.8 秒 |
| `OrdTfDetailScreenTests` | 05:26:06〜05:28:42 | 35 件すべて合格 | 5.8 秒 |

- 件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）は、どの流しの前後も、壊す確かめの前後も始めの値どおり。**揺れ**：全件の流しで 0 件（上の壊す確かめ a の 1 回だけ）。**ほかのテストのプロセス**：どの流しの前後も 0 件（外の `C:\MultiPurposeAuthSite` の E2E は、この間は動いていなかった）。重なり 0。**WU-1 の温め**：4.6〜7.2 秒、全件の流しで時間切れ無し。

## 4. 壊す確かめ（段 2・段 4。HEAD の実装を 1 か所ずつ壊して落ちることを確かめ、戻す）

FU-1 と FU-2 `出荷済`が最初から通る見込みなので、**実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめ**（TESTING.md 4 の 3）、壊した箇所・落ちたケース・**落ち方の例（`But was:` など実際の値）**・戻した後の全件の結果を、段 2 の報告に書く。戻したファイルは更新時刻を今にしてから流す。

| 壊す箇所 | 壊し方 | 落ちる見込みのケースと落ち方 |
| --- | --- | --- |
| `OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の分岐（一覧へ移す処理） | 情報の行を `InfoKey` へ移す `foreach`（`PutMessage(InfoKey, …)`）を外す | FU-1 `登録`・`編集`：一覧の `#messageArea` がエラー 1 行だけで、`ExpectRowsAsync` が行の数で落ちる |
| `OrdTfDetailNotice.Take()`（`OrdTfDetail.aspx.cs`） | `Session.Remove(Key)` を外す（取り出しても残す） | FU-1：一覧の 2 行は通り、o2 の詳細の `#messageArea` に保存の完了が出て落ちる（`ExpectNoStaleMessagesAsync`）。FU-2 `出荷済`：詳細の 2 行の後、o2 の詳細で `MsgConflict`・`MsgShipped` が出て落ちる |
| `OrdTfListState.TakeMessage`（`OrdTf.aspx.cs`） | `Session.Remove(key)` を外す | FU-1：一覧の 2 行は通り、`#btnBack` の後の一覧の `#messageArea` に残って落ちる |
| `OrdTfDetail.aspx.cs` の `UOC_FormInit`（運ばれたメッセージを詳細に足す `foreach (… notices) AddMessage`） | 足す行を外す | FU-2 `出荷済`：詳細の `#messageArea` が空で、2 行の期待で落ちる（C-74b も落ちる） |

**DEC-ORD-93 の直し（保存の `ERR-CONFLICT` を一覧へ運ぶ処理）を足した後**、その処理を外すと FU-2 `削除`が一覧の行の数（期待 2・実際 1）で落ちること、**窓を壊す**（`DeleteOrder(o)` を行わない）と一覧が出ずに編集画面が出て落ちることを、段 4 の後に確かめる。

## 5. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜93）・`Common.md`（DEC-CMN-01〜15）から、保存の完了・`ERR-NOTFOUND`・`ERR-CONFLICT`・メッセージの持ち越しに触れるものを見た。

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま | 全ケース（0 章の文言） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | FU-1・FU-2 `削除`（`#CustomerID` = K・`#totalCount`） |
| DEC-ORD-34 | 保存の `ERR-CONFLICT`：入力を捨てて DB の最新を再表示 | FU-2（前提。保存が `ERR-CONFLICT` になること） |
| DEC-ORD-35 | 保存の完了メッセージは情報 | FU-1（`InfoRow`） |
| DEC-ORD-52 | 出荷ダイアログの `ERR-NOTFOUND` の戻り先 | **当たらない**（出荷ダイアログの回） |
| DEC-ORD-87 | 保存の `ERR-CONFLICT` の再表示で出荷済になっていたら、詳細へ戻し 2 行（順は問わない） | FU-2 `出荷済`。**組み合わせ（詳細の表示の前に受注が消える）は決定 D-1（6 章）** |
| DEC-ORD-91 | 出荷の確定・取消の後に受注が消えていたら、`ERR-NOTFOUND` と完了の 2 行 | **当たらない**（`SH-54`・`55` が確かめ済み。FU-1 は同じ形を保存に当てる DEC-ORD-92） |
| DEC-ORD-92 | 登録・編集の保存の後に受注が消えていたら、`ERR-NOTFOUND` と保存の完了の 2 行 | FU-1 |
| DEC-ORD-93 | 編集の保存が `ERR-CONFLICT` になり、最新の再表示の前に受注が消えていたら、一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行（順は問わない） | FU-2 `削除` |

## 6. 仕様の決定（決まった。人に上げるものは残っていない）

| # | 仕様の ID | 問い | 選択肢 | 答え | 影響するケース |
| --- | --- | --- | --- | --- | --- |
| D-1 | `EV-ORD-308` 手順 4-2（`ERR-CONFLICT`）・`EV-ORD-301` 手順 3-2（出荷済）・`EV-ORD-201` 手順 1（`ERR-NOTFOUND`）、DEC-ORD-87・92・93、規約「画面共通」の同時に当たるメッセージ | (i) 編集の保存が `ERR-CONFLICT` になり、最新の再表示で出荷済と分かって詳細へ戻した（DEC-ORD-87）、または (ii) 編集を開いた時点で出荷済と分かって詳細へ戻したが、**その詳細の表示の前に受注が消えていた**とき、戻った一覧に何を出すか | 1. `ERR-NOTFOUND` だけ ／ 2. (i) は `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行、(ii) は `ERR-NOTFOUND` だけ（出荷済のエラーは出さない）／ 3. 運んだエラーをすべて（出荷済も）出す ／ 4. 定めない | **2（DEC-ORD-94。NorthwindDbSampleSpec@aa8dbca。決めた者：代行。決定のレポートの決定 2）**。(i) は `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行（順は問わない）、(ii) は `ERR-NOTFOUND` の 1 行。出荷済のエラーは出さない。**作りの直しとケースはこの回の範囲外**（3 ケースとも次の回の候補。この回はケースを作らない） | 無し（ケースを作らないので、この回の Green に影響しない）。**ケース 1（`MVC_Sample/MVC_Sample/Controllers/OrdTfController.cs` の `Detail` の `ERR-NOTFOUND` の分岐。`PopRows(TempDetailMessage)` の `foreach`）・ケース 2 にも同じ型の分岐がある**（情報の行だけを一覧へ移し、エラーの行は捨てる）。3 ケースとも次の回の候補 |

**この回の Green に影響する決定は無い**（FU-1・FU-2 の期待は、決定記録 DEC-ORD-87・92・93 で決まっている。D-1 は DEC-ORD-94 で決まり、この回の範囲外）。

## 7. 段 1 の結果

- 足すケース：**E2E 2 メソッド**（FU-1・FU-2。ともに TestCase で 2 実行ずつ。実行数は計 4）と、`TestData` の窓を作る補助。既存のケースの変更は無い（期待値の変更は無い）。B層のテストは足さない。
- 見込み：FU-1 の 2 実行・FU-2 `出荷済`は最初から通る（回帰）。**FU-2 `削除`だけ Red**（DEC-ORD-93）。段 4 で、保存の `ERR-CONFLICT` を一覧へ運ぶ（`OrdTfEdit.aspx.cs`・`OrdTf.aspx.cs`・`OrdTfListState`）。持ち越しの型は無い見込み（3.1）。
- 仕様の決定：6 章に 1 件（D-1。**答えが出た**：DEC-ORD-94＝2。この回の範囲外で、ケースを作らない。3 ケースとも次の回の候補）。
- **リスク（段 2 で実測）**：FU-2 `削除`の窓（行のロック）が成り立つか。成り立たないときは止まって報告する。ブラウザが捕まえた 302 に追従するか・`PostbackAsync` が捕まえた POST 応答で終わるか。
- 規約（`cmn-framework.md`）・本文・決定記録の変更は無い（食い違う点も見つからなかった）。
