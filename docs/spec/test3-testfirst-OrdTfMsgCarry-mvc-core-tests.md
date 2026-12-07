# テスト仕様：詳細へ運んだエラーの片付け・ケース 2（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@b8559cf（ブランチ proxy/ord-management。`git rev-parse` で b8559cf を確かめた。決定記録 `LLD/Decisions` を含む。本文 `HLD/Common.md` 7 節・`LLD/EventSpec/Orders.md`〔`EV-ORD-201`・`202`・`301`・`308`〕と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-28・34・81・87・91・92・93・94・95〕を合わせて読んだ。`Orders.md` は DEC-ORD-01〜95 の 95 件、`Common.md` は DEC-CMN-01〜15）。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT@01321ee）の「画面共通」（同時に当たるメッセージをすべて出す）・「MVC」（ASP.NET Core の項を含む）、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfMsgCarry](./test3-testfirst-OrdTfMsgCarry.md) の「直す範囲」の 1（DEC-ORD-94）と 2（既存の DEC-ORD-87・91・92・93 のケースが通り続けること）。DEC-ORD-95（決定 1）も当てる。
写し元（期待は仕様と規約から起こし、写したものは 1.2 の表で 1 件ずつ突き合わせた）：このケースの既存の E2E（`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`）の `FU-1`・`FU-2`（20 回目。DEC-ORD-92・93）と、`C-74b`（DEC-ORD-87）・`編集_出荷済は編集させず詳細へ戻す`（`EV-ORD-301` 手順 3-2）・`詳細の編集_表示後に出荷確定されたら遷移せずエラー`（`EV-ORD-202` 手順 1）。**そのケースの期待は変えない**（足すだけ）。ケース 1・3 の実装・テストは期待の根拠にしていない（仕掛けの作り方の参考にしただけ）。
`LLD/ImplementationNotes` は読んでいない・根拠にしていない。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（変えない見込み。段 4 の終わりに `git status` で確かめる）。
- **作るもの**：E2E `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス）に `MC-1`・`MC-2`・`MC-3` を足す（2 章）。**既存のケースの期待の変更は無い**（期待値の変更は無い。トレーラーは要らない）。
  - `OrdTfDetailScreenTests` に足さない理由（実装の決定）：仕掛け（`HookSaveAsync`・`routed`・`hookId`）・`RowOf`・`ExpectNoStaleMessagesAsync`・`NewCtx`・`ListSearchAsync` が `OrdTfEditScreenTests` にあり、`OrdTfDetailScreenTests` には無い。同じものを写すと直し方が二重になる。
  - **既存のメソッドの本体を足す箇所**（期待は変えない。実装の決定）：`[SetUp]` に `hookError = null;`、`[TearDown]` の末尾（`CleanUp` の後）に「`hookError` が null でなければ `Assert.Fail`」の 2 行。新しい仕掛けが `PlaywrightException` 以外の例外を控えるための部品（2.2）。`hookError` を設定するのは新しい仕掛けだけなので、既存のケースの結果は変わらない。**既存の `HookSaveAsync`（`PlaywrightException` しか捕まえない）は変えない**（この回の範囲外。直すかは司令役の判断。ケース 3 の段 2 の申し送りと同じ）。
- **直す実装（段 4）**：`Controllers\OrdTfController.cs` の `Detail`（GET）の `ERR-NOTFOUND` の分岐で、詳細向けに運んだ行のうち `ERR-CONFLICT` のエラーを一覧へ移し、出荷済のエラーは出さない（DEC-ORD-94）。**必ず直す**（`MC-1` が Red。3 章）。運び方（どの行を移すかの見分け方）は実装の決定で、計画（段 3）に書く。**`MC-2`・`MC-3` は今の作りで通る見込み**（Red にならない）。直しの後も通り続けること（「移すエラーを増やしすぎて、出荷済のエラーまで出す」直しを防ぐ守り）。
- **テストのプロジェクト・アプリの起動・ログイン・ブラウザ**は前の回のとおり（`AppHost`〔自己ホストの Kestrel〕・`TestData`・`MessageRows`・`Ctx`・`NewCtx`・`NewEditOrder`・`ListSearchAsync`・`SetAsync`・`ClickAsync`・`RowOf`・`ExpectRowsAsync`・`ExpectNoRowsAsync`・`ExpectNoStaleMessagesAsync`・`HookSaveAsync`・`OpenEditAsync` は作成済み。**新しいプロジェクトは作らない**）。E2E の日付は 2198 年。`[SetUp]` でログイン（`/Home/Login`）、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。**操作の前に `Expect` で要素を待つ**。確認ダイアログは使わない（この回のケースに確認は出ない）。
- **`TestData` に足すものは無い**（`NewOrder`・`NewDetail`・`ShipOrder`・`DeleteOrder`・`CleanUp` で足りる。確かめた）。`OrdTfEditScreenTests` に private で足す部品は、仕掛け 2 つ（2.2。`HookNavigationAsync`・`HookSaveThenEditAsync`）と、一覧の期待をまとめる `ExpectBackToListAsync`（2.2）だけ。
- **データを書き換えるテスト**：**テストが作った顧客・担当者・配送業者・商品・受注だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。`MC-1`〜`MC-3` は、画面の保存で受注を作らない（既存の受注に対する他の利用者の出荷・削除を `TestData` で行う）。落ちても `TearDown` の `CleanUp` で消える。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と終わりが違えば止まって報告（受注 ID の最大は比べない）。**段 1 は流さない**（件数だけ、段 1 の始めに取った：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。始めの値どおり）。接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`・自己ホストの `MVC_Sample.exe`）が、このリポジトリのものとして残っていないことをコマンド ラインで確かめる。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）：`MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`「他の利用者によって更新されています。最新の内容を読み込み直してください。」・`MsgShipped`「出荷済の受注は編集できません。」・`MsgShippedFromDetail`「出荷済の受注は編集できません。出荷を取り消してから編集してください。」（`EV-ORD-202` 手順 1。いずれも `OrdTfEditScreenTests` に定数がある）。
- **設定の実物**（`MVC_Sample_Core\MVC_Sample\Startup.cs` を読んだ）：`services.AddSession()`（328 行）・`AddMvc()`・`AddControllersWithViews()`。`TempData` の入れ物の設定は無い（既定＝Cookie の `CookieTempDataProvider`）。`appsettings.json` に `TempData` の語は無い（`grep` で 0 件を確かめた。20 回目の同ケースの 3.4 も同じ）。**`Session` は一覧状態（`OrdTfListState`）を保持する入れ物で、運ぶメッセージの入れ物ではない**。

## 1. 経路の洗い出しと突き合わせ

### 1.1 詳細（`/OrdTf/Detail`）へエラーを運ぶ経路（このケースのコードを読んだ。`PushMessage(TempDetailMessage, …)` の全呼び出しと、`TempDetailMessage` の読み出しを見た）

`Detail`（GET。`OrdTfController.cs` の 391〜409 行）が `ERR-NOTFOUND` で一覧へ戻るとき、詳細向けの入れ物（`TempDetailMessage`）に積まれている行が何から来たかを洗った。`PushMessage(TempDetailMessage, …)` は **5 行・4 か所の分岐**（548・549 行〔`Edit` の出荷済の分岐の 2 行〕・615 行〔`Save` の成功〕・665 行〔`EditStart`〕・1033 行〔`ShipDone`〕）。

| # | 経路（積む箇所） | 詳細向けに積む行 | DEC-ORD-94・95 | 詳細で受注が消えていたときの一覧（期待） | 今の作り（`Detail` の `ERR-NOTFOUND` の分岐。情報の行だけ一覧へ移し、`TempData.Remove(TempDetailMessage)` で残りを捨てる） | ケース |
| --- | --- | --- | --- | --- | --- | --- |
| P-1 | 編集の保存が `ERR-CONFLICT`（`Save` が `TempEditMessage` を積み、`RedirectToEdit`）→ 編集の読み直し（`Edit` GET）が出荷済と分かって詳細へ戻す（`Edit` の 548〜550 行。DEC-ORD-87） | `ERR-CONFLICT`（エラー。`carried`）・出荷済（エラー） | **(i)** | `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行。出荷済は出さない | 両方とも捨てる → 一覧は `ERR-NOTFOUND` の 1 行（**不一致。Red**） | `MC-1` |
| P-2 | 編集の画面を開いた時点で出荷済と分かって詳細へ戻す（`Edit` GET。`EV-ORD-301` 手順 3-2。同じ箇所で `carried` が空） | 出荷済（エラー）だけ | **(ii)** | `ERR-NOTFOUND` の 1 行。出荷済は出さない | 捨てる → 1 行（一致。通る見込み） | `MC-2` |
| P-3 | 詳細の「編集」（`EditStart` GET。`EV-ORD-202` 手順 1。656〜668 行）が、表示後に出荷されたと分かって詳細へ戻す（`RedirectToDetail`） | `MsgShippedFromDetail`（エラー）だけ | **DEC-ORD-95**（`EV-ORD-301` 手順 3-2 でなく `EV-ORD-202` 手順 1 の出荷済。決定記録の「対象」に入っている） | `ERR-NOTFOUND` の 1 行。出荷済のエラーは出さない | 捨てる → 1 行（一致。通る見込み） | `MC-3` |
| P-4 | 登録・編集の保存が成功して詳細へ（`Save`。615 行。DEC-ORD-92） | 保存の完了（情報）だけ | 当たらない（`FU-1` が確かめ済み。情報の行は今までどおり移す） | `ERR-NOTFOUND` と保存の完了の 2 行 | 情報を移す（一致） | `FU-1`（既存） |
| P-5 | 詳細から開いた出荷ダイアログの確定・取消が成功して詳細へ（`ShipDone`。1033 行。DEC-ORD-91） | 完了（情報）だけ | 当たらない（`SH-54` 系が確かめ済み） | `ERR-NOTFOUND` と完了の 2 行 | 情報を移す（一致） | `SH-54` 系（既存。`OrdTfShipScreenTests`） |
| P-6 | 編集の保存が `ERR-CONFLICT` → `Edit` GET で受注が消えていた（`Edit` の 552〜554 行。DEC-ORD-93） | 詳細を経由しない（`carried` を `TempMessage` へ積み、一覧へ直接） | 当たらない（`FU-2 削除` が確かめ済み） | `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行 | 一覧へ移す（一致） | `FU-2 削除`（既存） |

- 詳細へ運ぶ**エラーの行**を積む箇所は、`Edit` の出荷済の分岐（P-1・P-2。548・549 行）と `EditStart`（P-3。665 行）の 2 か所だけ。残る 2 か所（615・1033 行）は情報の行（確かめた）。**`Delete` の失敗**（`ERR-CONFLICT`・`ERR-BIZ`。DEC-ORD-81）は、最新を読み直して詳細を再表示（`View`）するだけで、リダイレクトで運ばない（受注が消えていれば、その場の `ERR-NOTFOUND` で一覧へ戻る。運んだ行は無い）。
- **詳細の「編集」（`EV-ORD-202`。P-3）の経路は起きる**（コードで確かめた）：`EditStart` は `CallDetail(id)` で出荷日を読み直し、出荷済なら **`PushMessage(TempDetailMessage, Error(MsgShippedFromDetail))` の後に `RedirectToDetail(id)`（`LocalRedirect("~/OrdTf/Detail?id=…")`）で詳細へ戻す**。`Detail`（GET）が `EV-ORD-201` で受注を読み直すので、その間に受注が消えれば `ERR-NOTFOUND` で一覧へ戻る。ケース 3（Web Forms）のように「同じ要求の中で詳細を描き直す」作りではないので、**DEC-ORD-95 の前提（出荷済のエラーを持たせて詳細を表示し直す作り）に当たる**。よって**ケースを作る**（`MC-3`）。
- **「詳細へ運ぶ経路」と「運ぶ行」の組み合わせ**：同じ経路 P-1 でも、積む行が 2 行（`ERR-CONFLICT`＋出荷済）。**見分け**が要る（`ERR-CONFLICT` は一覧へ移し、出荷済は移さない）ことを、`MC-1` と `MC-2`・`MC-3` の組み合わせで確かめる（片方だけでは、「全部移す」「何も移さない」のどちらかの作りで通る）。

### 1.2 写し元との突き合わせ（1 件ずつ）

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| `FU-2 削除`：保存の POST を `HookSaveAsync` で捕まえ、`Location` が `/OrdTf/Edit?mode=edit&id=<o>`（末尾 `$`。Core の `LocalRedirect` の `Location` は、ゲート無しの相対 URL でこの形。既存のケースで合っている）のとき `DeleteOrder` | `MC-1` は**この仕掛けだけでは足りない**：受注を消す時機が、`Edit` の GET（出荷済と判定して詳細へ 302）の**後**・`Detail` の GET の**前**で、どちらもリダイレクトで続く GET（Chromium 系の Playwright は route に回さない。20 回目の実測と、ケース 1 の段 2 の実測）。**POST の応答を返す前に、その `Edit` の GET を `context.APIRequest` で自分で行い、`Detail` へ 302 と分かってから受注を消し、その 302 をブラウザに返す**（2.2） | 実装の決定（作り方だけが変わる） |
| **運ぶ入れ物が Cookie（`CookieTempDataProvider`）である点**（ケース 1 は Session。この回の固有の前提） | 保存の POST の 302 は、`Save` が積んだ `TempEditMessage` を **`Set-Cookie` で運ぶ**。**`context.APIRequest` で `Edit` の GET を行うとき、この Cookie を送れているか**が、`MC-1` の前提（`Edit` が `carried` を読めること）になる。送れていなければ `carried` が空になり、`Edit` は出荷済の 1 行だけを積んで詳細へ 302 する（`Detail` の 2 行にならない。そのときも `MC-1` は HEAD で「期待 2／実際 1」で落ちるので、**落ち方では (a) の成否を見分けられない**。直しの後も通らない）。**確かめ方は 2.2「不確かなこと」(a)**。フレームワークの振る舞い（`LocalRedirectResult` が `IKeepTempDataResult` を実装しないこと等）は、20 回目の同ケースの 3.1 に、共有フレームワーク 10.0.15 の `Microsoft.AspNetCore.Mvc.Core.dll`・`ViewFeatures.dll` を IL で読んで確かめた記録がある（ここでは読み直していない。**推測を足さず、その記録を前提に書く。段 2 の実測で動作として確かめる**） | 推測を書かないため。段 2 で実測する |
| `FU-2 出荷済`：`TestData.ShipOrder(o)` を保存の前に行う（C-74b と同じ） | **同じ**（`MC-1` も保存の前に `ShipOrder(o)`。保存が `ERR-CONFLICT` になり、`Edit` が出荷済と分かる） | `EV-ORD-308` 手順 4-2・`EV-ORD-301` 手順 3-2・DEC-ORD-87 |
| `FU-1`・`FU-2` の `ListSearchAsync(c.K)` → `Expect(RowOf(o2)).ToBeVisibleAsync()`（一覧状態の保持を待つ） | **同じ**（保持された一覧状態＝顧客 K で戻る期待〔DEC-ORD-28〕のため） | DEC-ORD-28 |
| `FU-1`・`FU-2` の一覧の期待：`#orderList` が見え `#orderId` が 0 件 → `ExpectRowsAsync(#messageArea, …)` → `#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` 0 件・`RowOf(o2)` 1 件 | **同じ**（`MC-1`〜`MC-3` の期待に、この 5 点を全部入れる。**表示の確かめは `ToBeVisibleAsync`・`ToHaveCountAsync(0)`・`ToHaveValueAsync`・`ToHaveTextAsync`。`ToBeEnabledAsync` にしない**。ただし `MC-3` の前提の「`#btnEdit` が活性になるのを待つ」は、**活性の確かめ**そのものなので `ToBeEnabledAsync` でよい） | 規約・DEC-ORD-28。`ExpectRowsAsync` は行の数も見るので、**余計な行（出荷済・情報）が出れば落ちる** |
| `FU-1`・`FU-2` の「次の画面に古い行が残らない」：`ExpectNoStaleMessagesAsync(o2, backFirst)` | **同じ**（`MC-1`〜`MC-3` とも `backFirst = true`：o2 の詳細 → `#btnBack` の一覧 → o2 の詳細 → `#btnEdit` の編集の 4 画面で `#messageArea` が空） | 対象の仕様「その後に開いた詳細・編集・一覧に古い行が残らない」・規約「画面共通」 |
| `FU-2 出荷済`：詳細に `MsgConflict`・`MsgShipped` の 2 行（`ExpectRowsAsync`） | **変える**：受注が消えるので詳細は出ない。一覧で `MC-1` は `MsgNotFound`・`MsgConflict`（2 行）、`MC-2`・`MC-3` は `MsgNotFound`（1 行） | DEC-ORD-94・95 |
| `編集_出荷済は編集させず詳細へ戻す`（既存）：`OpenEditAsync(o)`（`GotoAsync`）で出荷済の受注を開く | `MC-2` も同じ入り方（`OpenEditAsync`）。直接開く要求（`GotoAsync`）は**リダイレクトで続く要求ではない**ので route に回る。**`Edit` の GET を `FetchAsync(MaxRedirects = 0)` で捕まえ**、302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注を消す（2.2 の `HookNavigationAsync`）。URL を必ず絞る（`**/*` は JS・CSS の GET も通るので、URL が合う最初の 1 回だけを捕まえ、ほかは `ContinueAsync`） | `EV-ORD-301` 手順 3-2。実装の決定 |
| `詳細の編集_表示後に出荷確定されたら遷移せずエラー`（既存）：`OpenDetailAsync(o)` → `#btnEdit` が活性 → `ShipOrder(o)` → `page.ClickAsync("#btnEdit")` | `MC-3` も同じ入り方（ただし **一覧から `RowOf(o)` のリンクで詳細へ入る**＝保持された一覧状態を作るため。`OpenDetailAsync` は一覧を経由しないので、一覧状態の保持が空になる）。`#btnEdit` の押下は `location.href = '/OrdTf/EditStart?id=<o>'` の遷移（初めの要求）なので route に回る。**`EditStart` の GET を `FetchAsync(MaxRedirects = 0)` で捕まえ**、302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注を消す（`HookNavigationAsync`） | `EV-ORD-202` 手順 1・DEC-ORD-95。実装の決定 |
| `SH-54`：確定・取消の後に受注が消えたとき（DEC-ORD-91） | 当たらない（情報の行は `FU-1`・`SH-54` 系が確かめ済み。この回のケースは**エラーの行**） | DEC-ORD-91 |
| 仕掛けの例外の扱い（既存の `HookSaveAsync` は `PlaywrightException` しか捕まえない） | **新しい仕掛け 2 つは、`PlaywrightException` 以外の例外を `hookError` に控え、route を終わらせ、`TearDown` で `Assert.Fail`**（0 章の「既存のメソッドの本体を足す箇所」。ケース 3 の段 1 の指摘〔低〕で決めた形と同じ）。既存の `HookSaveAsync` は変えない（範囲外・司令役に申し送り済み） | ケース 3 の指摘 1 の決定 (a) |

## 2. ケース

### 2.1 DEC-ORD-94・95（`MC-1`・`MC-2`・`MC-3`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| MC-1 | 保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDとERR_CONFLICTが出て出荷済は出ず次の画面に残らない | EV-ORD-308 手順 4-2（`ERR-CONFLICT`）, EV-ORD-301 手順 3-2（出荷済）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`・`ERR-CONFLICT`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-87, DEC-ORD-93, **DEC-ORD-94 (i)**, 規約：画面共通（同時に当たるメッセージをすべて出す。当たらないメッセージは出さない） | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）・編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)` の明細 1 行。未出荷）・**同じ K の別の受注 o2**（`data.NewOrder(customerId: c.K, orderDate: 2198/03/02, requiredDate: 2198/12/31)`。明細なし。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンク → `#orderId` = o → `#btnEdit` → `#ShipCity` を `Osaka` にする（`SetAsync`）。② **他の利用者の出荷**：`TestData.ShipOrder(o)`（`RowVersion` が進み、保存が `ERR-CONFLICT` になる。出荷済になる）。③ **仕掛けを仕込む**（2.2 の `HookSaveThenEditAsync`。保存の POST の最初の 1 回を捕まえ、302 の `Location` が `/OrdTf/Edit?mode=edit&id=<o>` なら、**ブラウザの代わりにその `Edit` の GET を自分で行い**、302 の `Location` が `/OrdTf/Detail?id=<o>` と確かめてから受注 o を消し、**その `Edit` の 302 をブラウザに返す**）。④ `#btnMain1`（保存）を押す | **（保存は `ERR-CONFLICT`。`Edit` が出荷済と判定して詳細へ 302 し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は 0 件）。**仕掛けが働いたこと**を `Assert`（`hookId` = o。「`Edit` の 302 が `Detail` へ向いていた」まで確かめた印）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`（**エラー 2 行。順は問わない。DEC-ORD-94 (i)**。出荷済〔`MsgShipped`〕の行・情報・警告の行は無い。種類は行ごとの class〔エラーは `text-danger`〕）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：`ExpectNoStaleMessagesAsync(o2, true)`（o2 の詳細・`#btnBack` の一覧・o2 の詳細・o2 の編集の 4 画面で `#messageArea` が空） |
| MC-2 | 編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない | EV-ORD-301 手順 3-2（出荷済。`ERR-BIZ`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, **DEC-ORD-94 (ii)**, 規約：画面共通（当たらないメッセージは出さない） | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。K。明細 1 行）・同じ K の別の受注 o2（`MC-1` と同じ形）。**o を出荷済にする**（`TestData.ShipOrder(o)`。**保存は行わない**。`ERR-CONFLICT` は出ない） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（一覧状態の保持）。② **仕掛けを仕込む**（2.2 の `HookNavigationAsync`。`GET /OrdTf/Edit?mode=edit&id=<o>` の最初の 1 回を捕まえ、`FetchAsync(MaxRedirects = 0)` で 302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注 o を消し、応答をそのまま返す）。③ `OpenEditAsync(o)`（`GotoAsync("/OrdTf/Edit?mode=edit&id=" + o)`） | **（編集を開いた時点で出荷済。`Edit` が詳細へ 302 し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は 0 件）。**仕掛けが働いたこと**を `Assert`（`hookId` = o）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（**エラー 1 行だけ。DEC-ORD-94 (ii)**。**出荷済〔`MsgShipped`〕・`ERR-CONFLICT` の行は無い**）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：`ExpectNoStaleMessagesAsync(o2, true)` |
| MC-3 | 詳細の編集_出荷済と分かって詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない | EV-ORD-202 手順 1（出荷済。`ERR-BIZ`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, **DEC-ORD-95**, 規約：画面共通（当たらないメッセージは出さない） | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。未出荷）・同じ K の別の受注 o2（`MC-1` と同じ形） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンク → `#orderId` = o → `#btnEdit` が活性（`ToBeEnabledAsync`）になるのを待つ。② **他の利用者の出荷**：`TestData.ShipOrder(o)`。③ **仕掛けを仕込む**（`HookNavigationAsync`。`GET /OrdTf/EditStart?id=<o>` の最初の 1 回を捕まえ、302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注 o を消し、応答をそのまま返す）。④ `#btnEdit` を押す（`page.ClickAsync`。`location.href` の遷移。初めの要求なので route に回る） | **DEC-ORD-95 の期待**：一覧が表示される（`#orderList` が見え `#orderId` は 0 件）。**仕掛けが働いたこと**を `Assert`（`hookId` = o）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（**1 行だけ。`MsgShippedFromDetail` は出ない**）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。`ExpectNoStaleMessagesAsync(o2, true)`。出荷済のエラーを出さないことは、行の数まで見る `ExpectRowsAsync` の 1 行の期待で守られる |

- **`MC-1` の 2 行は DEC-ORD-94 (i)**、**`MC-2` の 1 行は同 (ii)**、**`MC-3` の 1 行は DEC-ORD-95** で決まった。**出荷済のエラー（`MsgShipped`・`MsgShippedFromDetail`）を出さないこと**は、`ExpectRowsAsync` が行の数まで見るので、2 行・1 行の期待で守られる。**次の画面に残らないこと**は、規約「画面共通」（当たらないメッセージは出さない。o2 の画面に o の出荷済・競合は当たらない）で決まる。
- **メッセージの順は定めない**（規約）。`MC-1` の 2 行は順に依らずに確かめる。
- **`MC-3` の位置づけ**：`EV-ORD-202` 手順 1 の出荷済は、詳細に「遷移せず」出す文言（`MsgShippedFromDetail`）で、`EV-ORD-301` 手順 3-2（`ERR-BIZ` として `SC-ORD-02` へ戻す）と文言も経路も違う。DEC-ORD-94 は `EV-ORD-301` 手順 3-2 だけを挙げる。**DEC-ORD-95（NorthwindDbSampleSpec@b8559cf）が「`ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない」と決めた**（決めた者：代行。ケース 1 の D-1）。DEC-ORD-95 の問いは「出荷済のエラーを持たせて詳細を表示し直す作り」を前提にし、**ケース 2 はその作り**（1.1 の P-3）。
- 操作の前に**画面が替わったこと**は、その画面にだけある要素（`#orderId`・`#CustomerID`・`#detailList`）で待ってから次の操作をする（`ClickAsync` の後の待ちは、既存のケースと同じ作り）。

### 2.2 仕掛け・部品（`OrdTfEditScreenTests` の private。仕掛け 2 つと部品 1 つ）

**既存の `HookSaveAsync` は変えない**（既存のケースの期待・仕掛けを変えない）。同じ形（`routed` で最初の 1 回・`hookId`・`PlaywrightException` の扱い）で足し、`PlaywrightException` 以外の例外は `hookError` に控える（0 章）。

**`HookNavigationAsync(Regex urlRe, Regex locationRe, Func<int, bool> shouldAct, Action<int> act)`（`MC-2`・`MC-3`）**：初めの要求（`GotoAsync`・ボタンの押下。リダイレクトで続く要求ではない）の GET を捕まえる。

```text
ハンドラ（page.RouteAsync("**/*", …)。操作の直前に仕込む）：
  try
    if (route.Request.Method == "GET" && urlRe.IsMatch(route.Request.Url) && Interlocked.Exchange(ref routed, 1) == 0)   // URL が合う最初の 1 回だけ
      r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });   // サーバに処理させる（TempData の Cookie に行が積まれる）
      loc = 302 のとき、HeadersArray から Name が "Location"（OrdinalIgnoreCase）の値
      if (loc が locationRe に合い、id = (数字) を読めて shouldAct(id)) { act(id); hookId = id; }
      await route.FulfillAsync(new RouteFulfillOptions { Response = r });
    else await route.ContinueAsync();
  catch (PlaywrightException) { }
  catch (Exception ex) { hookError = ex; r があれば Fulfill、無ければ Continue（PlaywrightException は無視）}
```

- `MC-2` の `urlRe` は `/OrdTf/Edit\?mode=edit&id=<o>$`、`locationRe` は `/OrdTf/Detail\?id=(<o>)$`。`MC-3` の `urlRe` は `/OrdTf/EditStart\?id=<o>$`、`locationRe` は同じ。**Core の `LocalRedirect("~/…")` の `Location` は、アプリ内の相対 URL（`/OrdTf/Detail?id=<o>`）で、WebForms の `BrowserWindowGUID` のような余計な引数は付かない**（既存の `HookSaveAsync` の呼び出しの正規表現〔`$` 付き〕が通っている。ただし `Edit`・`EditStart` の GET の応答で同じ形かは、**段 2 の実測で確かめる**。付いていれば `(?:&|$)` に直し、直したことを 3.2 に書く）。

**`HookSaveThenEditAsync(int o)`（`MC-1`）**：保存の POST を捕まえ、`Edit` の GET を代わりに行ってから受注を消す。

```text
ハンドラ（page.RouteAsync("**/*", …)。保存を押す直前に仕込む）：
  try
    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)   // POST の最初の 1 回だけ
      r1 = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });       // 保存の ERR-CONFLICT をコミットさせ（TempEditMessage を Cookie に積ませ）る
      loc1 = 302 のときの Location。/OrdTf/Edit\?mode=edit&id=<o>$ に合うときだけ続ける（合わなければ何もせず r1 を返す）
      r2 = await context.APIRequest.GetAsync(<loc1 を絶対 URL（AppHost.BaseUrl + loc1）にしたもの>, new APIRequestContextOptions { MaxRedirects = 0 });
           // ブラウザの代わりに Edit の GET を行う（Cookie は context で共有。Edit が出荷済と判定し、TempDetailMessage に 2 行積んで 302 する）
      loc2 = 302 のときの Location。/OrdTf/Detail\?id=<o>$ に合うときだけ { TestData.DeleteOrder(o); hookId = o; }
      // 合わなければ消さない（hookId は 0 のまま → テストが「仕掛けが働いていない」で落ちる）
      await route.FulfillAsync(new RouteFulfillOptions { Response = (loc2 が合ったときだけ r2、そうでなければ r1) });   // ブラウザは Detail の GET へ進む
    else await route.ContinueAsync();
  catch (PlaywrightException) { }
  catch (Exception ex) { hookError = ex; 上と同じに route を終わらせる }
```

**`ExpectBackToListAsync(Ctx c, int o, int o2, params MsgRow[] rows)`**：一覧の期待の 5 点（`#orderList` が見え `#orderId` が 0 件 → `hookId` = o の `Assert` → `ExpectRowsAsync(#messageArea, rows)` → `#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件 → `ExpectNoStaleMessagesAsync(o2, true)`）を、`MC-1`〜`MC-3` で共有する（作り方の決定。期待は変えない）。`NewMsgCarryOrders(c, out o, out o2)`（受注 o・o2 を作る）も同じ扱い。

- **仕掛けが働かなければ**：`MC-1`〜`MC-3` は、受注が消えず詳細が表示されて「一覧が表示される」の期待で落ち、`hookId` の `Assert` も別に落ちる。
- **GET を絞る理由**：`**/*` の route は JS・CSS・画像の GET も通る。`urlRe` で、`Edit`・`EditStart` の URL だけを捕まえ、ほかは `ContinueAsync`（さもないと、ページの部品の最初の GET を捕まえて `hookId` が 0 のままになる）。
- **不確かなこと（段 2 で実測し、3.2 に書く。できなかったときは、段 2 で止まって報告する）**：
  - (a) **`context.APIRequest` が、ブラウザの Cookie（認証・Session・TempData の Cookie）を引き継ぐ**。特に、**`route.FetchAsync` で受けた保存の POST の応答の `Set-Cookie`（`TempEditMessage` を運ぶ TempData の Cookie）が、`context.APIRequest` の次の GET の Cookie に入っているか**（入っていなければ `Edit` が `carried` を読めず、`MC-1` の前提が崩れる。そのときも `MC-1` は HEAD で「期待 2／実際 1」で落ちる（`Edit` が出荷済の 1 行だけを詳細へ運び、`Detail` がそれを捨てて ERR-NOTFOUND の 1 行になる）ので、**落ち方では (a) を見分けられない（直しの後も通らない）**。見分ける確かめ：**仕掛けの中で受注を消さず（`shouldAct` を false にした一時の観測用のテスト〔`TmpProbe`。コミットしない〕）、詳細に `MsgConflict`・`MsgShipped` の 2 行が出るか**を見る。1 行なら引き継いでいない）。引き継がないときの代替（実測を見て決める）：`r1` の `Set-Cookie` の名前と値を、`APIRequest.GetAsync` の `Headers["Cookie"]` に足す。
  - (b) **ブラウザが、`FulfillAsync` で返した 302 に追従し、`Detail` の GET が TempData を読める**（`FU-1`・`FU-2` の 302 は追従した〔20 回目の実測〕。`Edit` の 302 〔`r2`〕は、`APIRequest` の応答なので `Set-Cookie`〔`TempDetailMessage`〕を、ブラウザへも返す形になる）。
  - (c) **`Set-Cookie` の二重**（`APIRequest` が受けた分と、`Fulfill` で返した分。TempData の Cookie は同名で上書きされる）で、Cookie が壊れないか。
  - (d) `MC-3` の `#btnEdit` の押下（`location.href` の遷移）と、`MC-2` の `GotoAsync` が、`HookNavigationAsync` の route に回り、`Location` を読めること。
  - (e) `Edit`・`EditStart` の 302 の `Location` の形（上記）。

## 3. 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

- **`MC-1`：Red の見込み**。コードの根拠：`Detail`（GET）の `ERR-NOTFOUND` の分岐（`OrdTfController.cs` の 395〜404 行。`Remove` は 403 行）は、`PopMessages(TempDetailMessage)` の**情報の行だけ**を `TempMessage`（一覧へ）に移し、`TempData.Remove(TempDetailMessage)` で `ERR-CONFLICT`・出荷済のエラーを捨てて `BackWithMessage(rv.ErrorMessage, true)` する。一覧のエラーは `ERR-NOTFOUND` の 1 行になり、**一覧の `ExpectRowsAsync` の時点で落ちる**見込み（期待 2 行／実際 1 行。実際の値は流して書く）。**ただし 2.2 (a) が成り立つことが前提**（成り立たなければ、`Edit` が `carried` を持たず、直しの後も `MC-1` が通らない。HEAD の「期待 2／実際 1」の落ち方は (a) の成否で変わらないので、(a) は一時の観測用テストで確かめる）。**次の画面に古い行が残らないことの確かめ（o2 の画面）には、HEAD では届かない**（`TempData.Remove(TempDetailMessage)` が既に有るので、直しの後でも通る見込み。直しの後に、届くようになってから結果を書き足す）。
- **`MC-2`：最初から通る見込み**（Red にならない）。根拠：同じ分岐が、出荷済のエラーも捨てるので、一覧は `ERR-NOTFOUND` の 1 行になる（DEC-ORD-94 (ii) と一致）。**HEAD で流して確かめる**。通るので、**4 章の壊す確かめを行う**（TESTING.md 4 の 3）。`MC-2` は、直しの後も通り続けることで、「移すエラーを増やして出荷済まで出す」直しを守る。
- **`MC-3`：最初から通る見込み**（DEC-ORD-95 の答えは、同じ分岐が出荷済を捨てる今の作りと一致する）。通るので、壊す確かめを行う。
- **回帰として残すか：残す**。`MC-1`〜`MC-3` は、DEC-ORD-94 の (i)(ii) と DEC-ORD-95 を守る唯一のケース。`FU-1`・`FU-2`・`SH-54` 系・`C-74b` は、いずれも一覧の行（情報・`ERR-CONFLICT`）の運び方を見るが、**出荷済から詳細へ戻した後に消える経路**は見ていない（`OrdTfEditScreenTests` の `FU-1`・`FU-2`・`C-74b`・出荷済関係の既存のケース名と中身を確かめた）。

### 3.1 既存のケースが通り続けること（対象の仕様の「直す範囲」の 2。DEC-ORD-87・91・92・93）

直しの後（段 4）に、次の既存のケースが通ることを、クラスの全件で確かめる（**期待は変えない**）。

| 決定 | 既存のケース（クラス） | 確かめること |
| --- | --- | --- |
| DEC-ORD-87 | `保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`（C-74b）・`FU-2 出荷済`（`OrdTfEditScreenTests`） | 受注が消えていなければ、詳細に `ERR-CONFLICT` と出荷済の 2 行（運ぶ行を**詳細では**減らさない） |
| DEC-ORD-91 | `SH-54` 系（`OrdTfShipScreenTests`。`FU-3` を含む） | 一覧に `ERR-NOTFOUND` と完了（情報）の 2 行 |
| DEC-ORD-92 | `FU-1`（`登録`・`編集`。`OrdTfEditScreenTests`） | 一覧に `ERR-NOTFOUND` と保存の完了（情報）の 2 行。次の画面に残らない |
| DEC-ORD-93 | `FU-2 削除`（`OrdTfEditScreenTests`） | 一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行。次の画面に残らない |
| EV-ORD-202 | `詳細の編集_表示後に出荷確定されたら遷移せずエラー`（`OrdTfEditScreenTests`） | 受注が消えていなければ、詳細に `MsgShippedFromDetail` の 1 行 |

### 3.2 段 2 の結果（HEAD の実装で流した。2026-12-07 14:3x〜14:50。MVC_Sample_Core.E2ETests・net10.0。`OrdTfEditScreenTests.cs` に `MC-1`〜`MC-3` を 2.1・2.2 の表のとおりに足した。表に無い条件・期待は足していない）

**2.2 の不確かなことの実測（最初に、一時の観測用テスト `TmpProbe` で。`HookSaveThenEditAsync` の受注を消す処理を止めて、保存の後の詳細を見た。観測用テストと、そのための `bool delete` の引数は、実測の後に消した〔作業ツリーに残っていない〕）**

- (a) `context.APIRequest` が TempData の Cookie を引き継ぐ：**引き継いだ**。詳細が表示され、`ExpectRowsAsync(#messageArea, ErrorRow(MsgConflict), ErrorRow(MsgShipped))` が通った（`Edit` が `TempEditMessage` を読んで `carried` を持ち、詳細向けに 2 行を積んだ）。代替案（`Cookie` ヘッダーを足す）は要らなかった。**Red の落ち方は (a) の成否で変わらないので、`TmpProbe` の実測を (a) の根拠とし、段 4 で `MC-1` が通ることで確かめ直す**。
- (b) 返した 302 にブラウザは追従した：`url=…/OrdTf/Detail?id=<o>` の詳細が表示された（`hookId` = o）。
- (c) `Set-Cookie` の二重：問題は出なかった（`TmpProbe` で詳細に 2 行が出た。o2 の画面まで Cookie が壊れないかは、直しの後に `MC-1` が o2 の 4 画面まで届くことで確かめる）。
- (d) `MC-2` の `GotoAsync` と `MC-3` の `#btnEdit` の押下が `HookNavigationAsync` の route に回り、`Location` を読めた（`MC-2`・`MC-3` の `hookId` の `Assert` が通り、一覧まで届いた）。
- (e) `Edit`・`EditStart` の 302 の `Location` は `/OrdTf/Detail?id=<o>`（余計な引数は付かない）。`$` 付きの正規表現で合った。

**足したケース**

| ケース | HEAD の結果 | 落ちた Expect と落ち方（`But was:` に当たる実際の値） |
| --- | --- | --- |
| `MC-1` | **Red（期待で落ちる。見込みどおり）** | 一覧の `ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`。**仕掛けは働いた**（`hookId` = o の `Assert` は通り、その先の一覧が表示された）。次の画面に残らない確かめ（o2 の 4 画面）には HEAD では届いていない（直しの後に書き足す） |
| `MC-2` | **最初から通った**（見込みどおり） | — |
| `MC-3` | **最初から通った**（見込みどおり） | — |

**全件（このケースの OrdTf の E2E のクラスをすべて。クラスごとに `dotnet test --filter` を 1 回ずつ、1 つのスクリプトで 1 回だけ起動。流しの前後に `db-counts.ps1`。起動の前に、`iisexpress`・`testhost`・`vstest`・`MVC_Sample`・`dotnet test|run` のプロセスが 0 件だったことを確かめた）**

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests` | 14:35:35〜14:39:43 | 96 件中 95 合格・1 失敗（`MC-1`。上の期待で落ちた） |
| `OrdTfShipScreenTests` | 14:39:45〜14:42:04 | 53 件すべて合格 |
| `OrdTfScreenTests` | 14:42:07〜14:48:21 | 106 件すべて合格 |
| `OrdTfDetailScreenTests` | 14:48:23〜14:49:51 | 29 件すべて合格 |
| `OrdTfReportScreenTests` | 14:49:53〜14:50:47 | 21 件すべて合格 |

- 件数は、どの流しの前後も始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。実測・壊す確かめ・一時のテストの前後を含む）。テストが作った行の取り残しは無い。
- **揺れ（期待以外の失敗）：0**。時間の上限で止めていない。
- **ほかのテストのプロセス**：このリポジトリのテストのプロセスは、起動の前に 0 件。**14:45:40 に、別のセッションのプロセス（`dotnet run --no-build --no-launch-profile --urls https://localhost:44335`〔親 PID 344〕とその子 `C:\OpenTouryo\root\programs\CS\Samples4NetCore\Backend\ASPNETWebService`）が起動し、`OrdTfScreenTests` の終わり〜`OrdTfReportScreenTests` の終わり（14:50:47）まで動いていた**（このリポジトリのものではない。ポート・DB は別。触っていない。重なりの影響は見えなかった）。

## 4. 壊す確かめ（段 2・段 4。実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す）

`MC-2`・`MC-3` は HEAD で通る見込みなので、**壊して落ちることを確かめる**（TESTING.md 4 の 3）。`MC-1` は段 2 で Red、段 4 の直しの後に、直した箇所を壊して落ちることを確かめる。戻したファイルは更新時刻を今にしてから流す。落ち方の例（`But was:` など実際の値）が意図した壊し方の値になっているかを見る。

| 壊す箇所（`Controllers\OrdTfController.cs`） | 壊し方 | 落ちる見込みのケースと落ち方 |
| --- | --- | --- |
| `Detail`（GET）の `ERR-NOTFOUND` の分岐（取り出し。403 行） | **`TempData.Remove(TempDetailMessage);` の 1 行だけを外す**（HEAD で行う。`BackWithMessage` は `RedirectToActionResult`〔`IKeepTempDataResult`〕で終わり、`Keep()` が読んだキーも残すので、これだけで運んだ行が次の画面に残る。20 回目に実測） | `MC-2`：一覧の 1 行は通り、**o2 の詳細の `#messageArea` に出荷済が残って**落ちる（`ExpectNoRowsAsync`。期待 0／実際 1：`[(text-danger) 出荷済の受注は編集できません。]`）。`MC-3`：同じ形（`…出荷を取り消してから編集してください。`）。`MC-1` は HEAD ではすでに一覧の行の数で Red |
| 同じ分岐（捨てる処理） | **HEAD の「情報の行だけを移す」を「すべてのエラーの行も一覧へ移す」に変える**（ループの中で `TempMessage` に足す形。`BackWithMessage` が `TempMessage` に `ERR-NOTFOUND` を足すので、上書きされず 2 行になるはず。**効くかを実測し、効かない作りなら実際の作りに合わせて、落ち方の例を書く**） | `MC-2`：一覧が 2 行（`MsgNotFound`・`MsgShipped`）になり、`行の数が違う（期待 1／実際 2）`（**実際に出荷済を含むかを、落ち方の例に記録する**）。`MC-3`：一覧が 2 行（`MsgNotFound`・`MsgShippedFromDetail`）。`MC-1`：3 行（出荷済が余計）で落ちる |
| `Detail` の `ERR-NOTFOUND` の分岐（段 4 の直しの後。`ERR-CONFLICT` を移す処理） | 直しで足す、`ERR-CONFLICT` の行を一覧へ移す 1 行を外す | `MC-1` だけが落ちる：期待 2 行（`MsgNotFound`・`MsgConflict`）／実際 1 行（`[(text-danger) 対象のデータは存在しません。]`）。`MC-2`・`MC-3`・`FU-1`・`FU-2`・`SH-54` 系は通る |
| `Detail` の `ERR-NOTFOUND` の分岐（段 4 の直しの後。移す行の条件） | 移す行の条件を「`ERR-CONFLICT` の文言のエラー」から「エラーの行すべて」に変える | `MC-1`（期待 2／実際 3。3 行目が出荷済）・`MC-2`（期待 1／実際 2）・`MC-3`（同）の 3 つが落ちる。`FU-1`・`FU-2`・`SH-54` 系は通る |
| `Edit`（GET）の出荷済の分岐（`carried` の積み直し。548 行） | `foreach (OrdTfMessageRow r in carried) PushMessage(TempDetailMessage, r);` の 1 行を外す | `MC-1`：**仕掛けの前提（`Edit` が出荷済へ 302 する）は変わらない**ので、一覧の期待は（直しの後）`MsgConflict` が移らず 1 行で落ちる。`FU-2 出荷済`・`C-74b` は詳細の 2 行が 1 行になって落ちる（既存のケースの守りが効くことの確認） |

- `MC-2`・`MC-3` が HEAD で通ったときだけ、1・2 行目を HEAD に当てて壊す（2 行目は「直す前の」形で試し、作りに合わなければ、段 4 の後に当てる）。段 2 の報告に、壊した箇所・落ちたケース・落ち方の例・戻した後の全件の結果（クラスごと）を書く。

**段 2 の結果（HEAD の `Detail` の `ERR-NOTFOUND` の分岐を 1 か所ずつ一時的に壊し、戻した。戻した後は SHA-1 が壊す前と同じ〔`git status` に出ない〕で、更新時刻を今にした。流したのは、`OrdTfEditScreenTests` の「消されていたら」を含む 6 実行〔`MC-1`〜`MC-3`・`FU-1`（`保存_成功の後に詳細の表示で受注が消されていたら…`）2 実行・`保存_編集で消されていたらERR_NOTFOUNDで一覧へ`〕）**

| 壊した箇所 | 落ちたケースと落ち方（実際の値） |
| --- | --- |
| 1 行目：`TempData.Remove(TempDetailMessage);`（403 行）をコメントにした | 5 失敗（6 実行中 1 合格。合格は `保存_編集で消されていたらERR_NOTFOUNDで一覧へ`）。`MC-3`：`行の数が違う（期待 0：／実際 1：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]）`。`MC-2`：`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]`（一覧の 1 行は通り、o2 の詳細で落ちた）。`MC-1`：一覧の行の数で Red のまま（`期待 2／実際 1`）。`FU-1`（`登録`・`編集`の 2 実行）：`期待 0／実際 1：[(text-info) 受注 ID … を保存しました。]`（既存のケースの守りが効く） |
| 2 行目：`if (r.Css == OrdTfMessageRow.ClassInfo) PushMessage(TempMessage, r);` の条件を外し、運んだ行をすべて `TempMessage` へ積んだ（出荷済を含む） | 3 失敗（6 実行中 3 合格）。`MC-2`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 出荷済の受注は編集できません。\| (text-danger) 対象のデータは存在しません。]）`（**出荷済を含む**）。`MC-3`：`期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。\| (text-danger) 対象のデータは存在しません。]`。`MC-1`：`期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 3：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。\| (text-danger) 出荷済の受注は編集できません。\| (text-danger) 対象のデータは存在しません。]`（**3 行目に出荷済**）。`FU-1` は通った |

- 2 行目は、ループの中で `TempMessage` に足す形が**効いた**（`BackWithMessage` が `TempMessage` に `ERR-NOTFOUND` を足すので上書きされず、2 行・3 行になった。4 章の予想どおり。ケース 1 の `TempError` の上書きは起きない）。
- 3・4・5 行目（`ERR-CONFLICT` を移す処理・移す行の条件・`Edit` の `carried` の積み直し）は、段 4 の直しの後に当てる。

**段 4 の結果（Green。2026-12-07 15:1x〜15:36。実装は `Controllers\OrdTfController.cs` の `Detail` の `ERR-NOTFOUND` の分岐だけ。計画：[docs/plan/test3-testfirst-OrdTfMsgCarry-mvc-core.md](../plan/test3-testfirst-OrdTfMsgCarry-mvc-core.md)）**

- 直し：`PopMessages(TempDetailMessage)` の行のうち、情報は今までどおり `TempMessage` へ、**文言が `OrdTfBusiness.MsgConflict` のエラーの行だけ**も `TempMessage` へ足す（`BackWithMessage` が `ERR-NOTFOUND` を同じ `TempMessage` に足す）。`TempData.Remove(TempDetailMessage)` は残す。出荷済のエラーは移さない。テストは変えていない。B層・ビュー・JS・CSS・設定は変えていない。`OrdTfController.cs` は BOM のまま。
- **`MC-1`〜`MC-3` を含む「消されていたら」の 6 実行がすべて通った**。**`MC-1` は o2 の 4 画面（詳細・一覧・詳細・編集）まで届いて通った**（Cookie の TempData の引き継ぎ〔2.2 (a)〕は、段 4 で `MC-1` が通ったことで確かめ直せた。o2 の画面まで Cookie は壊れなかった〔(c)〕）。
- **壊す確かめ**（直した実装を 1 か所ずつ壊し、戻した。戻した後は SHA-1 が直した版と同じで、更新時刻を今にした。流したのは `OrdTfEditScreenTests` の「消されていたら」・`保存_出荷確定の後の保存`・`保存_ERR_CONFLICTの後の編集の読み込みで` を含む 9 実行）：

| 壊した箇所 | 落ちたケースと落ち方（実際の値） |
| --- | --- |
| (a) `ERR-CONFLICT` を移す 1 行（`else if (… MsgConflict) PushMessage(TempMessage, r);`）を外した | `MC-1` だけが落ちた（9 実行中 1 失敗）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）` |
| (b) `TempData.Remove(TempDetailMessage);` をコメントにした | 5 失敗（9 実行中 4 合格）：`MC-2`：`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]`、`MC-3`：`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]`、`MC-1`（一覧の 2 行は通り、**o2 の詳細で**）：`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]`、`FU-1` の 2 実行：`期待 0／実際 1：[(text-info) 受注 ID … を保存しました。]` |
| (c) 移す行の条件を「エラーの行すべて」（`r.Css == ClassError`。出荷済を含む）にした | 3 失敗（9 実行中 6 合格）：`MC-2`：`期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 出荷済の受注は編集できません。 \| (text-danger) 対象のデータは存在しません。]`、`MC-3`：`期待 1／実際 2：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。 \| (text-danger) 対象のデータは存在しません。]`、`MC-1`：`期待 2／実際 3：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。 \| (text-danger) 対象のデータは存在しません。]`（**3 行目に出荷済**） |
| (d) `Edit` の出荷済の分岐の `foreach (OrdTfMessageRow r in carried) PushMessage(TempDetailMessage, r);` をコメントにした | 3 失敗（9 実行中 6 合格）：`MC-1`：`期待 2／実際 1：[(text-danger) 対象のデータは存在しません。]`、既存の `FU-2 出荷済` と `C-74b`（`保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`）：`期待 2：Error:他の利用者によって更新されています。最新の内容を読み込み直してください。, Error:出荷済の受注は編集できません。／実際 1：[(text-danger) 出荷済の受注は編集できません。]`（既存のケースの守りが効く）。`MC-2`・`MC-3` は通った |

- **全件（このケースの OrdTf の E2E のクラスをすべて。クラスごとに `dotnet test --filter` を 1 回ずつ、1 つのスクリプトで 1 回だけ起動。流しの前後に `db-counts.ps1`。起動の前に、`iisexpress`・`testhost`・`vstest`・`MVC_Sample`・`dotnet test|run` のプロセスが 0 件だったことを確かめた）**：

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests` | 15:20:33〜15:24:34 | 96 件すべて合格（`MC-1`〜`MC-3` を含む） |
| `OrdTfShipScreenTests` | 15:24:37〜15:26:42 | 53 件すべて合格 |
| `OrdTfScreenTests` | 15:26:44〜15:32:21 | 106 件すべて合格 |
| `OrdTfDetailScreenTests` | 15:32:26〜15:34:23 | 29 件すべて合格 |
| `OrdTfReportScreenTests` | 15:34:26〜15:35:39 | 21 件すべて合格 |

  - **揺れ 0**（失敗なし）。時間の上限で止めていない。件数はどの流しの前後も、壊す確かめの前後も始めの値どおり（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。残ったテストのデータは無い。
  - **ほかのテストのプロセス**：このリポジトリの外のテスト（OpenTouryo の `CS/Frameworks/Tests/NUnit/TestPublic` の `dotnet test -f net48`・`vstest.console`・`testhost.net48`。DB を使わない）が、壊す確かめの前（流しの前の確認）には動いていた。全件の流しの起動の前（15:20）の確認には出ず、流しの前後のプロセスの一覧も 0 件だった（重なり 0。流しの最中は見ていない）。
- 戻した後：`OrdTfController.cs` は直した版と SHA-1 が同じ。`git status` に出るのは `OrdTfController.cs` の直しと計画だけ。

## 5. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜95）・`Common.md`（DEC-CMN-01〜15）から、`ERR-NOTFOUND`・`ERR-CONFLICT`・出荷済・保存の完了・メッセージの残りに触れるものを見た。

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま | 全ケース（0 章の文言） |
| DEC-CMN-06 | 共通メッセージ領域に前の知らせがあるときの表示（取り消し。規約が同時に当たるメッセージをすべて出すと決めた〔DEC-CMN-10〕） | **当たらない**（取り消し済み。DEC-CMN-10 で決め直したのは 0 件の知らせとの重なりで、この回の場面ではない。`MC-1`〜`MC-3` は規約「画面共通」を直接の根拠にする） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | `MC-1`〜`MC-3`（`#CustomerID` = K・`#totalCount`） |
| DEC-ORD-34 | 保存の `ERR-CONFLICT`：入力を捨てて DB の最新を再表示 | `MC-1`（前提。保存が `ERR-CONFLICT` になること） |
| DEC-ORD-52 | 出荷ダイアログの `ERR-NOTFOUND` の戻り先 | **当たらない**（出荷ダイアログの回） |
| DEC-ORD-81 | 削除が出荷済で止まった後の詳細の再表示（最新を読み直す） | **当たらない**（`Delete` の失敗は詳細を再表示するだけで、リダイレクトで運ぶ行が無い。1.1） |
| DEC-ORD-87 | 保存の `ERR-CONFLICT` の再表示で出荷済と分かったら、詳細へ戻し 2 行 | `MC-1`（前提。その後に受注が消える）。既存の C-74b・`FU-2 出荷済`が通り続けること（3.1） |
| DEC-ORD-91 | 出荷の確定・取消の後に受注が消えていたら、`ERR-NOTFOUND` と完了の 2 行 | **当たらない**（`SH-54` 系が確かめ済み。通り続けること。3.1） |
| DEC-ORD-92 | 登録・編集の保存の後に受注が消えていたら、`ERR-NOTFOUND` と保存の完了の 2 行 | **当たらない**（`FU-1` が確かめ済み。通り続けること。3.1） |
| DEC-ORD-93 | 編集の保存が `ERR-CONFLICT` になり、再表示の前に受注が消えていたら、`ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行 | **当たらない**（`FU-2 削除`が確かめ済み。通り続けること。3.1） |
| DEC-ORD-94 | 詳細へ戻すエラーを運んだが、詳細の表示で受注が消えていたら、(i) `ERR-NOTFOUND` と `ERR-CONFLICT`、(ii) `ERR-NOTFOUND` だけ。出荷済は出さない | `MC-1`（i）・`MC-2`（ii） |
| DEC-ORD-95 | 詳細の「編集」（`EV-ORD-202`）で出荷済と分かったが、詳細の表示で受注が消えていたら、`ERR-NOTFOUND` の 1 行だけ。出荷済は出さない（(ii) と同じ） | `MC-3` |

## 6. 仕様の決定

**人に上げるものは無い**（DEC-ORD-94・95 が、この回の経路を全部決めている。経路の洗い出し〔1.1〕で、どれにも当たらない経路は見つからなかった。`Delete` の失敗は運ぶ行が無く当たらない）。ケース 2 は DEC-ORD-95 の前提の作り（詳細へ戻して表示し直す）なので、`MC-3` を作る。

## 7. 段 1 の結果

- 足すケース：**E2E `MC-1`・`MC-2`・`MC-3` の 3 メソッド**（各 1 実行。計 3 実行）。既存のケースの期待の変更は無い（期待値の変更は無い。トレーラーは要らない）。`[SetUp]`・`[TearDown]` に `hookError` の 2 行を足す（0 章。期待ではなく部品）。B層のテストは足さない。
- 経路の洗い出し：1.1 の表（詳細へエラーを運ぶ経路は P-1〜P-3 の 3 つ。P-1 が (i)、P-2 が (ii)、P-3 が DEC-ORD-95。**詳細の「編集」（`EV-ORD-202`）の経路は、このケースでは起きる**〔`EditStart` が `LocalRedirect` で詳細へ戻し、`Detail` が読み直す〕ので、`MC-3` を作る）。
- 仕様の決定：なし（6 章）。
- 実装の決定：クラスの選び方（`OrdTfEditScreenTests` に足す。0 章）・仕掛けと部品の作り方（2.2）・`hookError` の足し方（0 章）。作りの直し方（どの行を移すかの見分け方）は計画（段 3）に書く。
- 段 2 の見込み：`MC-1` は Red（ただし 2.2 (a)〔TempData の Cookie を `context.APIRequest` が引き継ぐこと〕が前提。段 2 の最初に実測する）、`MC-2`・`MC-3` は通る（壊す確かめを行う）。
- 規約（`cmn-framework.md`）・本文・決定記録の食い違いは見つからなかった。

## 8. 既存の仕掛け `HookSaveAsync` の例外の扱いの直し（終わりの判断 2。代行役の答え）

- **何を**：`OrdTfEditScreenTests` の既存の `HookSaveAsync`（`FU-1`・`FU-2` が使う）を、新しい仕掛け（`HookNavigationAsync`・`HookSaveThenEditAsync`）と同じ形にした。応答 `r` を try の外で宣言し、`PlaywrightException` 以外の例外は `catch (Exception ex)` で `hookError = ex` に控え、route を終わらせる（`r` があれば Fulfill、無ければ Continue。その中の `PlaywrightException` は受ける）。`TearDown` の `Assert.Fail` の文言に挙げる仕掛けの名前に `HookSaveAsync` を足した。`hookError` の欄・`SetUp` の初期化は、すでにあった。ケース 1（MVC_Sample）の 20 回目の直し（c31dec2）と同じ形。
- **なぜ**：直す前は `PlaywrightException` だけを受けていたので、ほかの例外（`Location` の解釈・DB の削除など）で route が終わらず、保存が時間切れになって落ち方が原因を指さなかった。0 章・1.2・2.2（75 行）の「既存の `HookSaveAsync` は変えない（範囲外）」の判断を、終わりの判断 2 で改めた。**期待を確かめる行は変えていない**（差分は 14 行の追加・2 行の変更だけ。変更の 2 行は `IAPIResponse r = await …` の宣言の位置と、`Assert.Fail` の文言）。
- **壊す確かめ**（`保存_ERR_CONFLICTの後の編集の読み込みで受注が消えるか出荷されても古いERR_CONFLICTが次の画面に残らない` の `削除` の `HookSaveAsync` の呼び出しの act を、一時的に `id => { throw new InvalidOperationException("BREAK-HOOK"); }` にした。戻した後は SHA-1 が直しの版と同じ）：`削除` が 11.95 秒で落ち（`Multiple failures or warnings in test`）、1) テスト本体の `Expect(#orderList).ToBeVisible`（受注が消えず。`timeout 5000ms`）、2) `TearDown` の `仕掛け（HookSaveAsync・HookNavigationAsync・HookSaveThenEditAsync）の中で例外が起きた：System.InvalidOperationException: BREAK-HOOK` が出た。**route は終わった**（時間切れの落ち方ではなく、2) が原因を指す）。`出荷済`（act を使わない）は通った。
- **全件**（`OrdTfEditScreenTests` だけ。クラスごとに 1 回だけ起動）：16:11:35〜16:15:33、**96 件すべて合格**。`db-counts.ps1` は流しの前後とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21`（`MaxOrderID=11077`）で、始めと同じ。流しの前に、`iisexpress`・`testhost`・`vstest`・`MVC_Sample`・`dotnet test|run` のプロセスは 0 件。揺れ 0。このリポジトリの外のテストのプロセスとの重なりは見えなかった。
- **範囲外（直していない）**：出荷のクラスの確定・取消の仕掛け（インライン。`MVC_Sample_Core` は `OrdTfShipScreenTests.cs` の 1278 行）は、同じ形の catch（`PlaywrightException` だけ）のまま。終わりの判断 2 の範囲（`HookSaveAsync`）の外で、ケース 1 の c31dec2 の 8 章と同じく直していない（司令役の決定のレポートに記録する）。
