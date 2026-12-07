# テスト仕様：詳細へ運んだエラーの片付け・ケース 1（MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@b8559cf（ブランチ proxy/ord-management。aa8dbca からの差分は決定記録 DEC-ORD-95 の追加だけ〔`LLD/Decisions/Orders.md`・`LLD/Decisions.md` の件数。本文の変更は無い。`git diff aa8dbca b8559cf` で読んで確かめた。46c2472 からの差分は DEC-ORD-94・95 の追加だけ〕。決定記録 `LLD/Decisions` を含む。本文 `HLD/Common.md` 7 節・`LLD/EventSpec/Orders.md`〔`EV-ORD-201`・`202`・`301`・`308`〕と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-28・34・87・91・92・93・94・95〕を合わせて読んだ）。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT@01321ee）の「画面共通」（同時に当たるメッセージをすべて出す）・「MVC」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfMsgCarry](./test3-testfirst-OrdTfMsgCarry.md) の「直す範囲」の 1（DEC-ORD-94）と 2（既存の DEC-ORD-87・91・92・93 のケースが通り続けること）。
写し元（期待は仕様と規約から起こし、写したものは 1.1 の表で 1 件ずつ突き合わせた）：[OrdTfShipFollowup ケース 1](./test3-testfirst-OrdTfShipFollowup-mvc-tests.md) の `FU-1`（DEC-ORD-92）・`FU-2`（DEC-ORD-93）、[登録・編集 ケース 1](./test3-testfirst-OrdTfEditCase13-mvc-tests.md) の `C-74b`（DEC-ORD-87）と既存の `編集_出荷済は編集させず詳細へ戻す`（`EV-ORD-301` 手順 3-2）。**そのケースの期待は変えない**（足すだけ）。
`LLD/ImplementationNotes` は読んでいない・根拠にしていない。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（変えない見込み。段 4 の終わりに `git status` で確かめる）。
- **作るもの**：E2E `MVC_Sample\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス）に `MC-1`・`MC-2`・`MC-3` を足す（2 章）。`MC-3` は D-1 が DEC-ORD-95 で決まったので起こした（6 章）。**既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない）。
  - `OrdTfDetailScreenTests` に足さない理由（実装の決定）：3 ケースとも、仕掛け（`HookSaveAsync`・`hookId`・`hookError`・`routed`）・`RowOf`・`ExpectNoStaleMessagesAsync`・`NewCtx`・`ListSearchAsync` が `OrdTfEditScreenTests` にあり、`OrdTfDetailScreenTests` には無い。同じものを写すと、直し方が二重になる（19・20 回目の「同じ型」の洗い出しの手間が増える）。対象の仕様は「（各ケースの `*.E2ETests\`）に足す」と書くので、**クラスの選び方だけ**を変える（司令役が反対なら、段 2 の前に言ってほしい）。
- **直す実装（段 4）**：`Controllers\OrdTfController.cs` の `Detail`（GET）の `ERR-NOTFOUND` の分岐で、詳細向けに運んだ行のうち `ERR-CONFLICT` のエラーを一覧へ移し、出荷済のエラーは出さない（DEC-ORD-94）。**必ず直す**（`MC-1` が Red。3 章）。運び方（どの行を移すかをどう見分けるか）は実装の決定で、計画（段 3）に書く。**`MC-2`・`MC-3` は今の作りで通る見込み**（Red にならない。3 章）。直しの後も通り続けること（「移すエラーを増やしすぎて、出荷済のエラーまで出す」直しを防ぐ守り）。
- **テストのプロジェクト・アプリの起動・ログイン・ブラウザ**は前の回のとおり（`AppHost`・`TestData`・`MessageRows`・`Ctx`・`NewCtx`・`NewEditOrder`・`ListSearchAsync`・`SetAsync`・`ClickAsync`・`RowOf`・`ExpectRowsAsync`・`ExpectNoRowsAsync`・`ExpectNoStaleMessagesAsync`・`HookSaveAsync` は作成済み。**新しいプロジェクトは作らない**）。E2E の日付は 2198 年。`[SetUp]` でログイン、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。**操作の前に `Expect` で要素を待つ**。確認ダイアログは使わない（この回のケースに確認は出ない）。
- **`TestData` に足すものは無い**（`NewOrder`・`NewDetail`・`ShipOrder`・`DeleteOrder`・`CleanUp` で足りる。確かめた）。`OrdTfEditScreenTests` に private で足す部品は、仕掛け 2 つ（2.2。`HookNavigationAsync`・`HookSaveThenEditAsync`）だけ。
- **データを書き換えるテスト**：**テストが作った顧客・担当者・配送業者・商品・受注だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。`MC-1`・`MC-2` は、画面の保存で受注を作らない（既存の受注に対する他の利用者の出荷・削除を `TestData` で行う）。落ちても `TearDown` の `CleanUp` で消える。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と終わりが違えば止まって報告（受注 ID の最大は比べない）。**段 1 は流さない**（件数だけ、段 1 の始めに取った：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。始めの値どおり）。接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）：`MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`「他の利用者によって更新されています。最新の内容を読み込み直してください。」・`MsgShipped`「出荷済の受注は編集できません。」・`MsgShippedFromDetail`「出荷済の受注は編集できません。出荷を取り消してから編集してください。」（`EV-ORD-202` 手順 1。いずれも `OrdTfEditScreenTests` に定数がある）。

## 1. 経路の洗い出しと突き合わせ

### 1.1 詳細（`/OrdTf/Detail`）へエラーを運ぶ経路（対象の仕様の「段 1 で 3 ケースの経路を洗い出す」。ケース 1 のコードを読んだ。`PushRow(TempDetailMessage, …)` の全呼び出しを見た）

`Detail`（GET）が `ERR-NOTFOUND` で一覧へ戻るとき、詳細向けの入れ物（`TempDetailMessage`）に積まれている行が、何から来たかを洗った（`Controllers\OrdTfController.cs`）。

| # | 経路（積む箇所） | 詳細向けに積む行 | DEC-ORD-94 | 詳細で受注が消えていたときの一覧（期待） | 今の作り（`Detail` の `ERR-NOTFOUND` の分岐。情報の行だけ移し、残りは捨てる） | ケース |
| --- | --- | --- | --- | --- | --- | --- |
| P-1 | 編集の保存が `ERR-CONFLICT` → 編集の読み直し（`Edit` GET）が出荷済と分かって詳細へ戻す（`Edit` の 591〜592 行付近。DEC-ORD-87） | `ERR-CONFLICT`（エラー）・出荷済（エラー） | **(i)** | `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行。出荷済は出さない | 両方とも捨てる → 一覧は `ERR-NOTFOUND` の 1 行（**不一致。Red**） | `MC-1` |
| P-2 | 編集の画面を開いた時点で出荷済と分かって詳細へ戻す（`Edit` GET。`EV-ORD-301` 手順 3-2。同じ箇所で `carried` が空） | 出荷済（エラー）だけ | **(ii)** | `ERR-NOTFOUND` の 1 行。出荷済は出さない | 捨てる → 1 行（一致。通る見込み） | `MC-2` |
| P-3 | 詳細の「編集」（`EditStart` GET。`EV-ORD-202` 手順 1。716 行付近）が、表示後に出荷されたと分かって詳細へ戻す | `MsgShippedFromDetail`（エラー）だけ | **(i)(ii) のどちらでもない**（`EV-ORD-301` 手順 3-2 でなく `EV-ORD-202` 手順 1。決定記録の「対象」に `EV-ORD-202` が無い）。**DEC-ORD-95 で決まった**（D-1。6 章） | `ERR-NOTFOUND` の 1 行。出荷済のエラーは出さない（DEC-ORD-95） | 捨てる → 1 行（一致。通る見込み） | `MC-3` |
| P-4 | 登録・編集の保存が成功して詳細へ（`Save`。DEC-ORD-92） | 保存の完了（情報）だけ | 当たらない（`FU-1` が確かめ済み。情報の行は今までどおり移す） | `ERR-NOTFOUND` と保存の完了の 2 行 | 情報を移す（一致） | `FU-1`（既存） |
| P-5 | 詳細から開いた出荷ダイアログの確定・取消が成功して詳細へ（`ShipDone`。DEC-ORD-91） | 完了（情報）だけ | 当たらない（`SH-54` が確かめ済み） | `ERR-NOTFOUND` と完了の 2 行 | 情報を移す（一致） | `SH-54`（既存） |
| P-6 | 編集の保存が `ERR-CONFLICT` → `Edit` GET で受注が消えていた（`BackWithErrors`。DEC-ORD-93） | 詳細を経由しない（一覧へ直接） | 当たらない（`FU-2 削除` が確かめ済み） | `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行 | 一覧へ移す（一致） | `FU-2 削除`（既存） |

- 詳細へ運ぶ**エラーの行**を積む箇所は、`Edit` の出荷済の分岐（P-1・P-2。1 か所）と `EditStart`（P-3）の 2 か所だけ（`PushRow(TempDetailMessage, …)` は 4 か所。残る 2 か所は情報の行。確かめた）。**`Delete` の失敗**（`ERR-CONFLICT`・`ERR-BIZ`）は詳細を再表示（`View`）するだけで、リダイレクトで運ばない（詳細で受注が消えていれば、その場の `ERR-NOTFOUND` で一覧へ戻る。運んだ行は無い）。
- **「詳細へ運ぶ経路」と「運ぶ行」の組み合わせ**：同じ経路 P-1 でも、積む行が 2 行（`ERR-CONFLICT`＋出荷済）。**見分け**が要る（`ERR-CONFLICT` は一覧へ移し、出荷済は移さない）ことを、`MC-1` と `MC-2` の組み合わせで確かめる（片方だけでは、「全部移す」「何も移さない」のどちらかの作りで通る）。

### 1.2 写し元との突き合わせ（1 件ずつ）

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| `FU-2 削除`：保存の POST を `HookSaveAsync` で捕まえ、`Location` が `/OrdTf/Edit?mode=edit&id=<o>` のとき `DeleteOrder` | `MC-1` は**この仕掛けだけでは足りない**：受注を消す時機が、`Edit` の GET（出荷済と判定して詳細へ 302）の**後**・`Detail` の GET の**前**で、どちらもリダイレクトで続く GET（Chromium 系の Playwright は route に回さない。Playwright 1.63.0 同梱の `coreBundle.js` 36250〜36260 行）。**POST の応答を返す前に、その `Edit` の GET を `context.APIRequest` で自分で行い（Cookie は context で共有）、`Detail` へ 302 と分かってから受注を消し、その 302 をブラウザに返す**（2.2）。ブラウザの `Detail` の GET は、消えた後に行く | 実装の決定（作り方だけが変わる）。ブラウザが追従するか・Cookie（Session の TempData）が共有されるかは推測。段 2 で「仕掛けが働いた」の Assert と、画面の結果で実測する（3.2） |
| `FU-2 出荷済`：`TestData.ShipOrder(o)` を保存の前に行う（C-74b と同じ） | **同じ**（`MC-1` も保存の前に `ShipOrder(o)`。保存が `ERR-CONFLICT` になり、`Edit` が出荷済と分かる） | `EV-ORD-308` 手順 4-2・`EV-ORD-301` 手順 3-2・DEC-ORD-87 |
| `FU-2`・`FU-1` の `ListSearchAsync(c.K)` → `Expect(RowOf(o2)).ToBeVisibleAsync()`（一覧状態の保持を待つ） | **同じ**（保持された一覧状態＝顧客 K で戻る期待（DEC-ORD-28）のため） | DEC-ORD-28 |
| `FU-1`・`FU-2` の一覧の期待：`#orderList` が見え `#orderId` が 0 件 → `ExpectRowsAsync(#messageArea, …)` → `#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` 0 件・`RowOf(o2)` 1 件 | **同じ**（`MC-1`・`MC-2` の期待に、この 5 点を全部入れる。**表示の確かめは `ToBeVisibleAsync`・`ToHaveCountAsync(0)`。`ToBeEnabledAsync` にしない**） | 規約・DEC-ORD-28。`ExpectRowsAsync` は行の数も見るので、**余計な行（出荷済・情報）が出れば落ちる** |
| `FU-1`・`FU-2` の「次の画面に古い行が残らない」：`ExpectNoStaleMessagesAsync(o2, backFirst)` | **同じ**（`MC-1`・`MC-2` とも `backFirst = true`：o2 の詳細 → `#btnBack` の一覧 → o2 の詳細 → `#btnEdit` の編集の 4 画面で `#messageArea` が空） | 対象の仕様「その後に開いた詳細・編集・一覧に古い行が残らない」・規約「画面共通」 |
| `FU-2 出荷済`：詳細に `MsgConflict`・`MsgShipped` の 2 行（`ExpectRowsAsync`） | **変える**：受注が消えるので詳細は出ない。一覧で `MC-1` は `MsgNotFound`・`MsgConflict`（2 行）、`MC-2` は `MsgNotFound`（1 行） | DEC-ORD-94 |
| `既存の編集_出荷済は編集させず詳細へ戻す`：`OpenEditAsync(o)`（`GotoAsync`）で出荷済の受注を開く | `MC-2` も同じ入り方（`OpenEditAsync`）。直接開く要求（`GotoAsync`）は**リダイレクトで続く要求ではない**ので route に回る。**`Edit` の GET を `FetchAsync(MaxRedirects = 0)` で捕まえ**、302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注を消す（2.2 の `HookNavigationAsync`）。POST でない GET を捕まえるので、**URL を必ず絞る**（`**/*` は JS・CSS の GET も通るので、URL が合う最初の 1 回だけを捕まえ、ほかは `ContinueAsync`） | `EV-ORD-301` 手順 3-2。実装の決定 |
| `SH-54`：確定・取消の後に受注が消えたとき（DEC-ORD-91） | 当たらない（情報の行は `FU-1`・`SH-54` が確かめ済み。この回のケースは**エラーの行**） | DEC-ORD-91 |
| 仕掛けの例外の扱い（`HookSaveAsync` の `catch` が `hookError` に控え、route を終わらせ、`TearDown` で `Assert.Fail`） | **同じ形**（新しい仕掛け 2 つも、`PlaywrightException` 以外は `hookError` に控えて route を終わらせる）。20 回目の終わり 2・3 の (b) の直し | 20 回目の指摘（レビュー役の低） |

## 2. ケース

### 2.1 DEC-ORD-94・95（`MC-1`・`MC-2`・`MC-3`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| MC-1 | 保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDとERR_CONFLICTが出て出荷済は出ず次の画面に残らない | EV-ORD-308 手順 4-2（`ERR-CONFLICT`）, EV-ORD-301 手順 3-2（出荷済）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`・`ERR-CONFLICT`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-87, DEC-ORD-93, **DEC-ORD-94 (i)**, 規約：画面共通（同時に当たるメッセージをすべて出す。当たらないメッセージは出さない） | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）・編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)` の明細 1 行。未出荷）・**同じ K の別の受注 o2**（`data.NewOrder(customerId: c.K, orderDate: 2198/03/02, requiredDate: 2198/12/31)`。明細なし。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンク → `#orderId` = o → `#btnEdit` → `#ShipCity` を `Osaka` にする（`SetAsync`）。② **他の利用者の出荷**：`TestData.ShipOrder(o)`（`RowVersion` が進み、保存が `ERR-CONFLICT` になる。出荷済になる）。③ **仕掛けを仕込む**（2.2 の `HookSaveThenEditAsync`。保存の POST の最初の 1 回を捕まえ、302 の `Location` が `/OrdTf/Edit?mode=edit&id=<o>` なら、**ブラウザの代わりにその `Edit` の GET を自分で行い**、302 の `Location` が `/OrdTf/Detail?id=<o>` と確かめてから受注 o を消し、**その `Edit` の 302 をブラウザに返す**）。④ `#btnMain1`（保存）を押す | **（保存は `ERR-CONFLICT`。`Edit` が出荷済と判定して詳細へ 302 し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は 0 件）。**仕掛けが働いたこと**を `Assert`（`hookId` = o。「`Edit` の 302 が `Detail` へ向いていた」まで確かめた印）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`（**エラー 2 行。順は問わない。DEC-ORD-94 (i)**。出荷済〔`MsgShipped`〕の行・情報・警告の行は無い。種類は行ごとの class〔エラーは `text-danger`〕）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：`ExpectNoStaleMessagesAsync(o2, true)`（o2 の詳細・`#btnBack` の一覧・o2 の詳細・o2 の編集の 4 画面で `#messageArea` が空） |
| MC-2 | 編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない | EV-ORD-301 手順 3-2（出荷済。`ERR-BIZ`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, **DEC-ORD-94 (ii)**, 規約：画面共通（当たらないメッセージは出さない） | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。K。明細 1 行）・同じ K の別の受注 o2（`MC-1` と同じ形）。**o を出荷済にする**（`TestData.ShipOrder(o)`。**保存は行わない**。`ERR-CONFLICT` は出ない） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（一覧状態の保持）。② **仕掛けを仕込む**（2.2 の `HookNavigationAsync`。`GET /OrdTf/Edit?mode=edit&id=<o>` の最初の 1 回を捕まえ、`FetchAsync(MaxRedirects = 0)` で 302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注 o を消し、応答をそのまま返す）。③ `OpenEditAsync(o)`（`GotoAsync("/OrdTf/Edit?mode=edit&id=" + o)`） | **（編集を開いた時点で出荷済。`Edit` が詳細へ 302 し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は 0 件）。**仕掛けが働いたこと**を `Assert`（`hookId` = o）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（**エラー 1 行だけ。DEC-ORD-94 (ii)**。**出荷済〔`MsgShipped`〕・`ERR-CONFLICT` の行は無い**）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：`ExpectNoStaleMessagesAsync(o2, true)` |
| MC-3 | 詳細の編集_出荷済と分かって詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない | EV-ORD-202 手順 1（出荷済。`ERR-BIZ`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, **DEC-ORD-95**, 規約：画面共通 | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。未出荷）・同じ K の別の受注 o2 | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンク → `#orderId` = o → `#btnEdit` が活性（`ToBeEnabledAsync`）になるのを待つ。② **他の利用者の出荷**：`TestData.ShipOrder(o)`。③ **仕掛けを仕込む**（`HookNavigationAsync`。`GET /OrdTf/EditStart?id=<o>` の最初の 1 回を捕まえ、302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注 o を消し、応答をそのまま返す。`#btnEdit` の押下は初めの要求なので route に回る）。④ `#btnEdit` を押す | **DEC-ORD-95 の期待**：一覧が表示される。**仕掛けが働いたこと**を `Assert`。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（**1 行だけ。`MsgShippedFromDetail` は出ない**）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。`ExpectNoStaleMessagesAsync(o2, true)`。出荷済のエラーを出さないことは、行の数まで見る `ExpectRowsAsync` の 1 行の期待で守られる |

- **`MC-1` の 2 行は DEC-ORD-94 (i)**、**`MC-2` の 1 行は同 (ii)** で決まった。**出荷済のエラー（`MsgShipped`）を出さないこと**は、`ExpectRowsAsync` が行の数まで見るので、2 行・1 行の期待で守られる。**次の画面に残らないこと**は、規約「画面共通」（当たらないメッセージは出さない。o2 の画面に o の出荷済・競合は当たらない）で決まる。
- **メッセージの順は定めない**（規約）。`MC-1` の 2 行は順に依らずに確かめる。
- **`MC-3` の位置づけ（DEC-ORD-95）**：`EV-ORD-202` 手順 1 の出荷済は、詳細に「遷移せず」出す文言（`MsgShippedFromDetail`）で、`EV-ORD-301` 手順 3-2（`ERR-BIZ` として `SC-ORD-02` へ戻す）と文言も経路も違う。DEC-ORD-94 は `EV-ORD-301` 手順 3-2 だけを挙げる。**同じ理由（受注が無いので出荷済は当たらない）が当たると読めるが、決定記録に無かったので仕様の決定 D-1 として上げ、DEC-ORD-95（NorthwindDbSampleSpec@b8559cf）で「`ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない」と決まった**（決めた者：代行）。

### 2.2 仕掛け（`OrdTfEditScreenTests` の private。2 つ）

**既存の `HookSaveAsync` は変えない**（既存のケースの期待・仕掛けを変えない）。同じ形（`routed` で最初の 1 回・`hookId`・`hookError`・`PlaywrightException` の扱い）で足す。

**`HookNavigationAsync(Regex urlRe, Regex locationRe, Func<int, bool> shouldAct, Action<int> act)`（`MC-2`・`MC-3`）**：初めの要求（`GotoAsync`・ボタンの押下。リダイレクトで続く要求ではない）の GET を捕まえる。

```text
ハンドラ（page.RouteAsync("**/*", …)。操作の直前に仕込む）：
  try
    if (route.Request.Method == "GET" && urlRe.IsMatch(route.Request.Url) && Interlocked.Exchange(ref routed, 1) == 0)   // URL が合う最初の 1 回だけ
      r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });   // サーバに処理させる（TempData に行が積まれる）
      loc = 302 のとき、HeadersArray から Name が "Location"（OrdinalIgnoreCase）の値
      if (loc が locationRe に合い、id = (数字) を読めて shouldAct(id)) { act(id); hookId = id; }
      await route.FulfillAsync(new RouteFulfillOptions { Response = r });
    else await route.ContinueAsync();
  catch (PlaywrightException) { }
  catch (Exception ex) { hookError = ex; r があれば Fulfill、無ければ Continue }
```

**`HookSaveThenEditAsync(int o)`（`MC-1`）**：保存の POST を捕まえ、`Edit` の GET を代わりに行ってから受注を消す。

```text
ハンドラ（page.RouteAsync("**/*", …)。保存を押す直前に仕込む）：
  try
    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)   // POST の最初の 1 回だけ
      r1 = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });       // 保存の ERR-CONFLICT をコミットさせ（TempEditMessage を積ませ）る
      loc1 = 302 のときの Location。/OrdTf/Edit\?mode=edit&id=<o> に合うときだけ続ける（合わなければ何もせず r1 を返す）
      r2 = await context.APIRequest.GetAsync(<loc1 を絶対 URL にしたもの>, new APIRequestContextOptions { MaxRedirects = 0 });
           // ブラウザの代わりに Edit の GET を行う（Cookie は context で共有。Edit が出荷済と判定し、TempDetailMessage に 2 行積んで 302 する）
      loc2 = 302 のときの Location。/OrdTf/Detail\?id=<o> に合うときだけ { TestData.DeleteOrder(o); hookId = o; }
      // 合わなければ消さない（hookId は 0 のまま → テストが「仕掛けが働いていない」で落ちる）
      await route.FulfillAsync(new RouteFulfillOptions { Response = (loc2 が合ったときだけ r2、そうでなければ r1) });   // ブラウザは Detail の GET へ進む
    else await route.ContinueAsync();
  catch (PlaywrightException) { }
  catch (Exception ex) { hookError = ex; 上と同じに route を終わらせる }
```

- **仕掛けが働かなければ**：`MC-1`・`MC-2`・`MC-3` は、受注が消えず詳細が表示されて「一覧が表示される」の期待で落ち、`hookId` の `Assert` も別に落ちる。
- **GET を絞る理由**：`**/*` の route は JS・CSS・画像の GET も通る。`urlRe` で、受注の編集・編集の開始の URL だけを捕まえ、ほかは `ContinueAsync`（さもないと、ページの部品の最初の GET を捕まえて `hookId` が 0 のままになる）。
- **不確かなこと（段 2 で実測し、3.2 に書く）**：(a) `context.APIRequest` が、ブラウザの Cookie（ASP.NET のセッション・Forms 認証）を引き継ぎ、`Edit` の GET が TempData（Session）の `TempEditMessage` を読める（できなければ `Edit` が「保存の衝突の行」を持たず、`MC-1` の前提が崩れる。`hookId` の `Assert` と、詳細〔受注が消える前〕の 2 行を見る確かめでは区別しにくいので、**仕掛けの中で `r2` の `Location` が `Detail` を指すこと**〔出荷済の分岐に入った印〕を使う）。(b) ブラウザが、`FulfillAsync` で返した 302 に追従し、`Detail` の GET が TempData を読める（`FU-1`・`FU-2` の 302 は追従した〔前の回の実測〕）。(c) `Set-Cookie` の二重（`context.APIRequest` が受けた分と、返した応答の分）で、セッションが壊れないか。**できなかったときは、段 2 で止まって報告する**（直し方は実測を見て決める。例：`Edit` の GET を `context.APIRequest` でなく `route.FetchAsync(new RouteFetchOptions { Url = …, Method = "GET", PostData = null })` に替える）。

## 3. 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

- **`MC-1`：Red の見込み**。コードの根拠：`Detail`（GET）の `ERR-NOTFOUND` の分岐は、`PopRows(TempDetailMessage)` の**情報の行だけ**を `TempData[TempInfo]` に移し、`ERR-CONFLICT`・出荷済のエラーは捨てて `BackWithMessage(rv.ErrorMessage, true)` する。一覧のエラーは `ERR-NOTFOUND` の 1 行になり、**一覧の `ExpectRowsAsync` の時点で落ちる**見込み（期待 2 行／実際 1 行。実際の値は流して書く）。**次の画面に古い行が残らないことの確かめ（o2 の画面）には、HEAD では届かない**（`TempData.Remove(TempDetailMessage)` が既に有るので、直しの後でも通る見込み。直しの後に、届くようになってから結果を書き足す）。
- **`MC-2`：最初から通る見込み**（Red にならない）。根拠：同じ分岐が、出荷済のエラーも捨てるので、一覧は `ERR-NOTFOUND` の 1 行になる（DEC-ORD-94 (ii) と一致）。**HEAD で流して確かめる**。通るので、**「通ることが、実装を見ていること」を示すため、4 章の壊す確かめを行う**（TESTING.md 4 の 3）。`MC-2` は、直しの後も通り続けることで、「移すエラーを増やして出荷済まで出す」直しを守る。
- **`MC-3`：最初から通る見込み**（DEC-ORD-95 の答えは、同じ分岐が出荷済を捨てる今の作りと一致する）。通るので、壊す確かめを行う。
- **回帰として残すか（対象の仕様の「段 1 で決める」ではないが）：残す**。`MC-1`・`MC-2` は、DEC-ORD-94 の (i)(ii) を守る唯一のケース。`FU-1`・`FU-2`・`SH-54`・`C-74b` は、いずれも一覧の行（情報・`ERR-CONFLICT`）の運び方を見るが、**出荷済から詳細へ戻した後に消える経路**は見ていない（確かめた）。

### 3.1 既存のケースが通り続けること（対象の仕様の「直す範囲」の 2。DEC-ORD-87・91・92・93）

直しの後（段 4）に、次の既存のケースが通ることを、クラスの全件で確かめる（**期待は変えない**）。

| 決定 | 既存のケース（クラス） | 確かめること |
| --- | --- | --- |
| DEC-ORD-87 | `保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`（C-74b）・`FU-2 出荷済`（`OrdTfEditScreenTests`） | 受注が消えていなければ、詳細に `ERR-CONFLICT` と出荷済の 2 行（運ぶ行を**詳細では**減らさない） |
| DEC-ORD-91 | `SH-54` 系（`OrdTfShipScreenTests`） | 一覧に `ERR-NOTFOUND` と完了（情報）の 2 行 |
| DEC-ORD-92 | `FU-1`（`登録`・`編集`。`OrdTfEditScreenTests`） | 一覧に `ERR-NOTFOUND` と保存の完了（情報）の 2 行。次の画面に残らない |
| DEC-ORD-93 | `FU-2 削除`（`OrdTfEditScreenTests`） | 一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行。次の画面に残らない |

### 3.2 段 2 の結果（HEAD の実装で流す。**段 2 で書く**）

段 2（HEAD の実装〔`Controllers\OrdTfController.cs` は変えていない〕で流した。2026-12-07 10:44〜11:24。MVC_Sample.E2ETests・net48。`OrdTfEditScreenTests.cs` に `MC-1`〜`MC-3` を 2.1・2.2 の表のとおりに足した。表に無い条件・期待は足していない）。

**足したケース（3 実行）**

| ケース | HEAD の結果 | 落ちた Expect と落ち方（`But was:` に当たる実際の値） |
| --- | --- | --- |
| `MC-1` | **Red（期待で落ちる。見込みどおり）** | 一覧の `ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。**仕掛けは働いた**（`hookId` = o の `Assert` は通り、その先の一覧が表示された）。次の画面に残らない確かめ（o2 の 4 画面）には HEAD では届いていない（直しの後に書き足す） |
| `MC-2` | **最初から通った**（見込みどおり。Red にならない） | — |
| `MC-3` | **最初から通った**（見込みどおり） | — |

**2.2 の不確かなことの実測**

- (a) `context.APIRequest` が Cookie を引き継ぐ：**引き継ぐ**。`[Authorize]` の `Edit` の GET が、ログイン画面でなく詳細への 302 を返した（`hookId` = o）。**Session の TempData も引き継いだ**：4 章の壊す確かめ 2（`ERR-CONFLICT` も一覧へ移す壊し方）で、一覧に `ERR-CONFLICT` の行が出た（`TempEditMessage` が `Edit` に読まれ、詳細向けに積み直されていた）。
- (b) 返した 302 にブラウザは追従した：`MC-1`・`MC-2`・`MC-3` とも、`FulfillAsync` で返した 302 の先（詳細の GET）へ進み、受注が消えた後の `ERR-NOTFOUND` で一覧に戻った。
- (c) `Set-Cookie` の二重：問題は出なかった（セッションは壊れず、`MC-1` は Detail へ進み、o2 の画面を開けた〔壊す確かめ 2 で o2 の画面まで通った〕）。
- `MC-3` の route：`#btnEdit` の押下（`location.href` の遷移。初めの要求）が `HookNavigationAsync` に回り、`EditStart` の 302（`Location` が `/OrdTf/Detail?id=o`）を読めた（壊す確かめで `hookId` の `Assert` が通り、一覧まで届いた）。

**全件（クラスごと。流しの前後に `db-counts.ps1`。1 つのスクリプトを 1 回だけ起動し、起動前に同じテストのプロセスが残っていないことを確かめた）**

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests` | 11:05:18〜11:12:41 | 97 件中 96 合格・1 失敗（`MC-1`。上の期待で落ちた） |
| `OrdTfShipScreenTests` | 11:12:50〜11:17:14 | 63 件すべて合格 |
| `OrdTfScreenTests` | 11:17:16〜11:22:07 | 85 件すべて合格 |
| `OrdTfDetailScreenTests` | 11:22:10〜11:24:18 | 35 件すべて合格 |

- 件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）は、どの流しの前後も、壊す確かめの前後も始めの値どおり。テストが作った行の取り残しは無い。
- **揺れ（期待以外の失敗）：0**。
- **ほかのテストのプロセス**：このリポジトリのテストのプロセスは、起動の前に 0 件（`dotnet` の MSBuild のサーバだけ）。**このリポジトリの外の `C:\MultiPurposeAuthSite` の E2E（`dotnet test`・`testhost`・`iisexpress` 2〜3）が、`OrdTfEditScreenTests` の終わり〜`OrdTfShipScreenTests` の始め（11:12 前後）まで動いていた**（このリポジトリのポート 8090・`Northwind2` は使っていない。重なりの影響は見えなかった）。`OrdTfScreenTests`・`OrdTfDetailScreenTests` の前後は 0 件。なお、最初に流した全件の 1 回目（10:49〜11:04）は、結果の読み取りに失敗した（出力の文字化け）ので流し直した。1 回目も件数は始めの値どおりで、重なりはなかった。

**壊す確かめ（`MC-2`・`MC-3`。HEAD の `Detail` の `ERR-NOTFOUND` の分岐を 1 か所ずつ一時的に壊し、戻した。戻した後は SHA-1 が壊す前と同じ〔`git status` に出ない〕で、更新時刻を今にして Web を組み直した）**

| 壊した箇所 | 落ちたケースと落ち方 |
| --- | --- |
| `TempData.Remove(TempDetailMessage);` の 1 行 | `MC-2`：`行の数が違う（期待 0：／実際 1：[(text-danger) 出荷済の受注は編集できません。]）`（一覧の 1 行は通り、o2 の画面で落ちた）。`MC-3`：同じ形で `[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]`。`MC-1` は一覧の行の数で Red のまま（落ち方は上と同じ）。既存の `FU-1`（`登録`・`編集`）も `[(text-info) 受注 ID … を保存しました。]` が残って落ちた（守りが効く） |
| 「情報の行だけを移す」を「すべてのエラーの行も一覧へ移す」に変える（ループの中で `TempError` に足すだけでは、後の `BackWithMessage` が上書きするので効かない。`BackWithErrors` に、`ERR-NOTFOUND` と運んだエラーの行を渡す形にした） | `MC-2`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 出荷済の受注は編集できません。]）`（**出荷済を含む**）。`MC-3`：`実際 2：[… 対象のデータは存在しません。 \| … 出荷済の受注は編集できません。出荷を取り消してから編集してください。]`。`MC-1`：`期待 2／実際 3：[対象のデータは存在しません。 \| 他の利用者によって更新されています。… \| 出荷済の受注は編集できません。]`（**3 行目が出荷済**。`ERR-CONFLICT` も出たので、(a) の TempData の引き継ぎが確かめられた） |

**段 4 の直しの後**に、`MC-1` の次の画面（o2 の 4 画面）が通ること、4 章 3・4 行目の壊す確かめを書き足す。

### 3.3 段 4 の結果（Green。2026-12-07 11:42〜12:02。実装は `Controllers\OrdTfController.cs` の `Detail` の `ERR-NOTFOUND` の分岐だけ。計画：[docs/plan/test3-testfirst-OrdTfMsgCarry-mvc.md](../plan/test3-testfirst-OrdTfMsgCarry-mvc.md)）

- 直し：`PopRows(TempDetailMessage)` の行のうち、情報は今までどおり `TempData[TempInfo]` へ、**文言が `OrdTfBusiness.MsgConflict` のエラーの行だけ**を一覧のエラーに足し、`BackWithErrors`（DEC-ORD-93 で足したもの）で一覧へ戻す。`TempData.Remove(TempDetailMessage)` は残す。出荷済のエラーは移さない（既定は移さない）。テストは変えていない。B層・ビュー・JS・CSS・設定は変えていない。
- `MC-1`〜`MC-3` の 3 実行が通った（11:43）。**`MC-1` は o2 の 4 画面（詳細・一覧・詳細・編集）まで届いて通った**。
- **壊す確かめ**（直した実装を 1 か所ずつ壊し、戻した。戻した後は SHA-1 が同じ〔30D606C6…〕で、更新時刻を今にして組み直した。絞った流し：`OrdTfEditScreenTests` の `MC-1`〜`MC-3`・`FU-1`〔2 実行〕・`FU-2`〔2 実行〕・`C-74b`・`C-37` の 9 実行）：

| 壊した箇所 | 落ちたケースと落ち方（`But was:` に当たる実際の値） |
| --- | --- |
| (a) `ERR-CONFLICT` を移す 1 行（`else if (… MsgConflict) errors.Add(r.Text);`）を外す | `MC-1` だけが落ちた（9 実行中 1 失敗）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。…／実際 1：[(text-danger) 対象のデータは存在しません。]）` |
| (b) `TempData.Remove(TempDetailMessage);` の 1 行を外す | 5 失敗：`MC-1`（一覧の 2 行は通り、**o2 の詳細で**）`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。… \| (text-danger) 出荷済の受注は編集できません。]`、`MC-2`：`実際 1：[(text-danger) 出荷済の受注は編集できません。]`、`MC-3`：`実際 1：[(text-danger) …出荷を取り消してから編集してください。]`、`FU-1` の 2 実行：`実際 1：[(text-info) 受注 ID … を保存しました。]` |
| (c) 移す条件を「エラーの行すべて」（`r.Css == ClassError`。出荷済を含む）に変える | 3 失敗：`MC-2`：`期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 出荷済の受注は編集できません。]`（**出荷済を含む**）、`MC-3`：同じ形で `…出荷を取り消してから編集してください。`、`MC-1`：`期待 2／実際 3：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]` |
| (d) `Edit` の出荷済の分岐の `foreach (OrdTfMessageRow r in carried) this.PushRow(TempDetailMessage, r);` を外す | 3 失敗：`MC-1`（一覧が `ERR-NOTFOUND` の 1 行：`期待 2／実際 1`）、既存の `C-74b`（`保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`）と `FU-2 出荷済`：`期待 2：Error:他の利用者によって更新されています。…, Error:出荷済の受注は編集できません。／実際 1：[(text-danger) 出荷済の受注は編集できません。]`（既存のケースの守りが効く） |

- **全件（クラスごと。流しの前後に `db-counts.ps1`。1 つのスクリプトを 1 回だけ起動し、起動の前に同じテストのプロセスが残っていないことを確かめた）**：`OrdTfEditScreenTests` 11:48:56〜11:53:10 は 97 件すべて合格（`MC-1`〜`MC-3` を含む）。`OrdTfShipScreenTests` 11:53:12〜11:55:53 は 63 件すべて合格。`OrdTfScreenTests` 11:55:55〜12:00:09 は 85 件すべて合格。`OrdTfDetailScreenTests` 12:00:11〜12:01:53 は 35 件すべて合格。**揺れ 0**（失敗なし）。件数はどの流しの前後も、壊す確かめの前後も始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。**ほかのテストのプロセス**（`iisexpress`・`testhost`・`dotnet test`・`vstest`）：各流しの前後とも 0 件（外のリポジトリの E2E は、この間は見えなかった。外のコンテナ `mpas-e2e-*` は、指示によれば動いていたが、プロセスの一覧には出なかった）。重なり 0。

## 4. 壊す確かめ（段 2・段 4。実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す）

`MC-2`・`MC-3`は HEAD で通る見込みなので、**壊して落ちることを確かめる**（TESTING.md 4 の 3）。`MC-1` は段 2 で Red、段 4 の直しの後に、直した箇所を壊して落ちることを確かめる。戻したファイルは更新時刻を今にしてから流す。落ち方の例（`But was:` など実際の値）が意図した壊し方の値になっているかを見る。

| 壊す箇所（`Controllers\OrdTfController.cs`） | 壊し方 | 落ちる見込みのケースと落ち方 |
| --- | --- | --- |
| `Detail`（GET）の `ERR-NOTFOUND` の分岐（取り出し） | **`TempData.Remove(TempDetailMessage);` の 1 行だけを外す**（HEAD で行う。リダイレクトの結果が `Keep()` で読んだキーも残すので、これだけで残る。20 回目に実測） | `MC-2`：一覧の 1 行は通り、**o2 の詳細の `#messageArea` に出荷済が残って**落ちる（`ExpectNoRowsAsync`。期待 0／実際 1：`[(text-danger) 出荷済の受注は編集できません。]`）。`MC-3`：同じ形（o2 の詳細に `[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]` が残る）。`MC-1` は HEAD ではすでに一覧の行の数で Red |
| 同じ分岐（捨てる処理） | **HEAD の「情報の行だけを移す」を「すべてのエラーの行も一覧へ移す」に変える**（**HEAD の `Detail` は、ループの後の `BackWithMessage(rv.ErrorMessage, true)` が `TempData[TempError]` を上書きするので、ループの中で `TempError` に足すだけの壊し方は上書きされて効かない**。壊し方は、`BackWithErrors` に、`ERR-NOTFOUND` と運んだ全エラーの行（出荷済を含む）を渡す形にする。作りは実装後の形に合わせて段 4 の前後で選ぶ） | `MC-2`：一覧が 2 行（`MsgNotFound`・`MsgShipped`）になり、`行の数が違う（期待 1／実際 2）`（**実際に出荷済を含むかを、落ち方の例に記録する**）。`MC-3`：一覧が 2 行（`MsgNotFound`・`MsgShippedFromDetail`）になって落ちる。`MC-1`：3 行（出荷済が余計）で落ちる |
| `Detail` の `ERR-NOTFOUND` の分岐（段 4 の直しの後。`ERR-CONFLICT` を移す処理） | 直しで足す、`ERR-CONFLICT` の行を一覧へ移す 1 行を外す | `MC-1` だけが落ちる：期待 2 行（`MsgNotFound`・`MsgConflict`）／実際 1 行（`[(text-danger) 対象のデータは存在しません。]`）。`MC-2`・`FU-1`・`FU-2`・`SH-54` は通る |
| `Edit`（GET）の出荷済の分岐（`carried` の積み直し。591 行付近） | `foreach (OrdTfMessageRow r in carried) this.PushRow(TempDetailMessage, r);` の 1 行を外す | `MC-1`：**仕掛けの前提（`Edit` が出荷済へ 302 する）は変わらない**ので、一覧の期待は（直しの後）`MsgConflict` が移らず 1 行で落ちる。`FU-2 出荷済`・`C-74b` は詳細の 2 行が 1 行になって落ちる（既存のケースの守りが効くことの確認） |

- `MC-2`・`MC-3` が HEAD で通ったときだけ、1・2 行目を HEAD に当てて壊す（2 行目は「直す前の」形で試し、作りに合わなければ、段 4 の後に当てる）。段 2 の報告に、壊した箇所・落ちたケース・落ち方の例・戻した後の全件の結果（クラスごと）を書く。

## 5. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜95）・`Common.md`（DEC-CMN-01〜）から、`ERR-NOTFOUND`・`ERR-CONFLICT`・出荷済・保存の完了・TempData の残りに触れるものを見た。

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま | 全ケース（0 章の文言） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | `MC-1`・`MC-2`（`#CustomerID` = K・`#totalCount`） |
| DEC-ORD-34 | 保存の `ERR-CONFLICT`：入力を捨てて DB の最新を再表示 | `MC-1`（前提。保存が `ERR-CONFLICT` になること） |
| DEC-ORD-52 | 出荷ダイアログの `ERR-NOTFOUND` の戻り先 | **当たらない**（出荷ダイアログの回） |
| DEC-ORD-87 | 保存の `ERR-CONFLICT` の再表示で出荷済と分かったら、詳細へ戻し 2 行 | `MC-1`（前提。その後に受注が消える）。既存の C-74b・`FU-2 出荷済`が通り続けること（3.1） |
| DEC-ORD-91 | 出荷の確定・取消の後に受注が消えていたら、`ERR-NOTFOUND` と完了の 2 行 | **当たらない**（`SH-54` が確かめ済み。通り続けること。3.1） |
| DEC-ORD-92 | 登録・編集の保存の後に受注が消えていたら、`ERR-NOTFOUND` と保存の完了の 2 行 | **当たらない**（`FU-1` が確かめ済み。通り続けること。3.1） |
| DEC-ORD-93 | 編集の保存が `ERR-CONFLICT` になり、再表示の前に受注が消えていたら、`ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行 | **当たらない**（`FU-2 削除`が確かめ済み。通り続けること。3.1） |
| DEC-ORD-94 | 詳細へ戻すエラーを運んだが、詳細の表示で受注が消えていたら、(i) `ERR-NOTFOUND` と `ERR-CONFLICT`、(ii) `ERR-NOTFOUND` だけ。出荷済は出さない | `MC-1`（i）・`MC-2`（ii） |
| DEC-ORD-95 | 詳細の「編集」（`EV-ORD-202`）で出荷済と分かったが、詳細の表示で受注が消えていたら、`ERR-NOTFOUND` の 1 行だけ。出荷済は出さない（(ii) と同じ） | `MC-3` |

## 6. 仕様の決定（決まった。人に上げるものは残っていない）

| # | 仕様の ID | 問い | 選択肢 | 答え | 影響するケース |
| --- | --- | --- | --- | --- | --- |
| D-1 | `EV-ORD-202` 手順 1（詳細の「編集」で、表示後に出荷されたと分かる。`ERR-BIZ`）、`EV-ORD-201` 手順 1（`ERR-NOTFOUND`）、DEC-ORD-94・28、規約「画面共通」の同時に当たるメッセージ | **前提**：`EV-ORD-202` 手順 1 は「遷移せず」詳細に出すと書くが、ケース 1・2 の作りは `EditStart` が詳細へリダイレクトし、`Detail` が `EV-ORD-201`（トリガー「`SC-ORD-02` が表示されたとき」。読み直しも当たる）で受注を読み直すので、その間に受注が消えると `ERR-NOTFOUND` で一覧へ戻る（作りを「`EditStart` が読んだ値で詳細をそのまま描く」にすれば起こらない。ケース 3 も段 1 で確かめる）。この経路は、作りから生まれるが利用者に見えるので問いにする。問い：詳細の「編集」（`EV-ORD-202`）で出荷済と分かって詳細へ戻したが、詳細の表示の前に受注が消えていて `ERR-NOTFOUND` で一覧へ戻るとき、一覧に何を出すか（DEC-ORD-94 の (i)(ii) は `EV-ORD-301` 手順 3-2 までで、`EV-ORD-202` の出荷済〔文言は「…出荷を取り消してから編集してください。」〕は挙げていない） | 1. **(ii) と同じ**：`ERR-NOTFOUND` の 1 行だけ（出荷済のエラーは出さない）／ 2. `ERR-NOTFOUND` と出荷済（`MsgShippedFromDetail`）の 2 行 ／ 3. 定めない（実装に任せ、テストの期待にしない） | **1（DEC-ORD-95。NorthwindDbSampleSpec@b8559cf。決めた者：代行）**。戻った一覧に `ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない。理由：DEC-ORD-94 の理由（出荷済は受注が無いので当たらず、出すと食い違う 2 つの事実を見せる）がそのまま当たる。推奨どおり | `MC-3`（起こした）。ケース 2・3 の同じ経路 |

## 7. 段 1 の結果

- 足すケース：**E2E `MC-1`・`MC-2`・`MC-3` の 3 メソッド**（各 1 実行。計 3 実行）。既存のケースの変更は無い（期待値の変更は無い。トレーラーは要らない）。B層のテストは足さない。
- 経路の洗い出し：1.1 の表（詳細へエラーを運ぶ経路は P-1〜P-3 の 3 つ。P-1 が (i)、P-2 が (ii)、P-3 はどちらにも当たらないので D-1 として上げ、DEC-ORD-95 で決まった）。
- 仕様の決定：6 章に 1 件（D-1。**答えが出た**：DEC-ORD-95＝`ERR-NOTFOUND` の 1 行だけ。NorthwindDbSampleSpec@b8559cf に追随した）。
- 実装の決定：クラスの選び方（`OrdTfEditScreenTests` に足す。0 章）・仕掛けの作り方（2.2）。作りの直し方（どの行を移すかの見分け方）は計画（段 3）に書く。
- 段 2 の見込み：`MC-1` は Red、`MC-2`・`MC-3` は通る（壊す確かめを行う）。ケース 2・3 への申し送り：`Detail` の同じ型（情報の行だけを移す）は、ケース 2 は同じ形の見込み（コードを読んだ範囲。各ケースの段 1 で確かめ直す）、ケース 3 は `OrdTfDetail.aspx.cs` のページ読み込み。
- 規約（`cmn-framework.md`）・本文・決定記録の食い違いは見つからなかった（`EV-ORD-301` 手順 3-2 の「`SC-ORD-02` へ戻す」と DEC-ORD-87 の「詳細へ戻す」は同じ画面）。
