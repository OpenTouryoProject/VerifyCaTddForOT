# テスト仕様：詳細へ運んだエラーの片付け・ケース 3（WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@b8559cf（ブランチ proxy/ord-management。aa8dbca からの差分は決定記録 DEC-ORD-95 の追加だけ〔`LLD/Decisions/Orders.md`・`LLD/Decisions.md` の件数。本文の変更は無い〕。決定記録 `LLD/Decisions` を含む。本文 `HLD/Common.md` 7 節・`LLD/EventSpec/Orders.md`〔`EV-ORD-201`・`202`・`301`・`308`〕と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-28・34・87・91・92・93・94・95〕を合わせて読んだ）。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT。最後の変更は 01321ee）の「画面共通」（同時に当たるメッセージをすべて出す）・「Web Forms」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfMsgCarry](./test3-testfirst-OrdTfMsgCarry.md) の「直す範囲」の 1（DEC-ORD-94・95）と 2（既存の DEC-ORD-87・91・92・93 のケースが通り続けること）。
写し元（期待は仕様と規約から起こし、写したものは 1.2 の表で 1 件ずつ突き合わせた）：[OrdTfShipFollowup ケース 3](./test3-testfirst-OrdTfShipFollowup-webforms-tests.md) の `FU-1`（DEC-ORD-92）・`FU-2`（DEC-ORD-93・87）と既存の `編集_出荷済は編集させず詳細へ戻す`（`EV-ORD-301` 手順 3-2）。**形の参考だけ。ケース 1（MVC_Sample）の実装・テスト仕様の期待は根拠にしない**。**そのケースの期待は変えない**（足すだけ）。
`LLD/ImplementationNotes` は読んでいない・根拠にしていない。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・マスタ ページ（`footerScreen.master`）・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（段 4 の終わりに `git status` で確かめる）。
- **作るもの**：E2E `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス）に `MC-1`・`MC-2` を足す（2 章）。**`MC-3`（詳細の「編集」〔`EV-ORD-202`〕。DEC-ORD-95）は、ケース 3 では起きない経路なので作らない**（1.1 に、コードを読んだ根拠を書いた）。**既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない）。
  - `OrdTfDetailScreenTests` に足さない理由（実装の決定）：仕掛け（`HookSaveAsync`・`hookId`・`routed`）・`RowOf`・`ExpectNoStaleMessagesAsync`・`NewCtx`・`ListSearchAsync` が `OrdTfEditScreenTests` にあるため（ケース 1 と同じ。司令役が了承済み）。
- **直す実装（段 4）**：`WebForms_Sample\Aspx\OrdTf\OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の分岐で、詳細向けに運ばれたエラーのうち `ERR-CONFLICT` を一覧のエラーに足し（`OrdTfListState.PutMessages`。DEC-ORD-93 で足したもの）、出荷済のエラーは移さない（DEC-ORD-94）。**必ず直す**（`MC-1` が Red。3 章）。運び方（どの行を移すかの見分け方）は実装の決定で、計画（段 3）に書く。`MC-2` は今の作りで通る見込み（Red にならない）。
- **テストのプロジェクト・アプリの起動・ログイン・ブラウザ**は前の回のとおり（`AppHost`・`TestData`・`MessageRows`・`Ctx`・`NewCtx`・`NewEditOrder`・`ListSearchAsync`・`SetAsync`・`ClickAsync`・`ClickNoPostAsync`・`PostbackAsync`・`RowOf`・`HookSaveAsync`・`ExpectRowsAsync`・`ExpectNoRowsAsync`・`ExpectNoStaleMessagesAsync` は作成済み。**新しいプロジェクトは作らない**）。E2E の日付は 2198 年。`[SetUp]` でログイン、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。**操作の前に `Expect` で要素を待つ**。この回のケースに確認ダイアログは出ない。
- **設定（実物を読んだ）**：`WebForms_Sample\app.config` は `FxScreenTransitionMode` = `off`（このため `FxScreenTransitionCheck` = `on` は効かない）・`FxDoubleTransmissionCheck` = `on`（画面の script が二重送信を止める。仕掛けは POST を 1 回だけ捕まえて返すので影響しない。前の回の実測）。
- **`TestData` に足すものは無い**（`NewOrder`・`NewDetail`・`ShipOrder`・`DeleteOrder`・`CleanUp` で足りる。確かめた）。`OrdTfEditScreenTests` に private で足す部品は、`HookNavigationAsync`（2.2）だけ。
- **データを書き換えるテスト**：**テストが作った顧客・担当者・配送業者・商品・受注だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。`MC-1`・`MC-2` は画面の保存で受注を作らない（既存の受注に対する他の利用者の出荷・削除を `TestData` で行う）。落ちても `TearDown` の `CleanUp` で消える。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と終わりが違えば止まって報告（受注 ID の最大は比べない）。**段 1 は流さない**（件数だけ、段 1 の始めに取った：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。始めの値どおり）。接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセス（`iisexpress`・`testhost`・`dotnet test`・`vstest.console`）が残っていないことを確かめる。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）：`MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`「他の利用者によって更新されています。最新の内容を読み込み直してください。」・`MsgShipped`「出荷済の受注は編集できません。」（いずれも `OrdTfEditScreenTests` に定数がある）。

## 1. 経路の洗い出しと突き合わせ

### 1.1 詳細（`OrdTfDetail.aspx`）へエラーを運ぶ経路（ケース 3 のコードを読んだ。`OrdTfDetailNotice.Put(…)` の全呼び出しを見た）

ケース 3 は、詳細向けのメッセージを Session の `OrdTfDetailNotice`（`Put(isError, text)`・`Take()`）で運ぶ。詳細の `UOC_FormInit` は**先頭で `Take()` して消し**、`CallDetail` が `ERR-NOTFOUND` なら、取り出した行のうち**情報（`!n.Key`）だけ**を一覧向けの `OrdTfListState.InfoKey` へ移し、エラーの行は移さず、`ErrorKey` に `ERR-NOTFOUND` だけを積んで `FxRedirect(BackUrl)` する。

| # | 経路（積む箇所） | 詳細向けに積む行 | DEC-ORD-94・95 | 詳細で受注が消えていたときの一覧（期待） | 今の作り（情報だけ移し、エラーは捨てる） | ケース |
| --- | --- | --- | --- | --- | --- | --- |
| P-1 | 編集の保存が `ERR-CONFLICT`。**保存と同じ要求の中**で最新を読み直し（`CallEditInit`）、出荷済と分かって詳細へ 302（`OrdTfEdit.aspx.cs` の保存。250〜251 行付近。DEC-ORD-87） | `ERR-CONFLICT`（エラー）・出荷済（エラー） | **(i)** | `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行。出荷済は出さない | 両方捨てる → 一覧は `ERR-NOTFOUND` の 1 行（**不一致。Red**） | `MC-1` |
| P-2 | 編集の画面を開いた時点で出荷済と分かって詳細へ 302（`OrdTfEdit.aspx.cs` の `UOC_FormInit`。152 行付近。`EV-ORD-301` 手順 3-2） | 出荷済（エラー）だけ | **(ii)** | `ERR-NOTFOUND` の 1 行。出荷済は出さない | 捨てる → 1 行（一致。通る見込み） | `MC-2` |
| P-3 | 詳細の「編集」（`OrdTfDetail.aspx.cs` の `UOC_btnEdit_Click`。`EV-ORD-202` 手順 1）が、表示後に出荷されたと分かる | **積まない**。同じ要求の中で、`CallDetail` の結果で詳細を `Show(latest)` し直し、`AddMessage(MsgKind.Error, MsgShippedFromDetail)` で出す（リダイレクトしない。`EV-ORD-202` 手順 1 の「遷移せず」どおり） | **起きない**（DEC-ORD-95 は「詳細を表示し直す作り」を問いの前提にしている。ケース 3 はその作りでない。「起きない経路のケースは作らなくてよい」は、DEC-ORD-95 の本文でなく、決定のレポート `test3-testfirst-OrdTfMsgCarry-decisions.md` の決定 1 の判断の欄〔代行の判断〕による） | — | — | **作らない**（下の注） |
| P-4 | 登録・編集の保存が成功して詳細へ（`OrdTfEdit.aspx.cs`。237 行付近。DEC-ORD-92） | 保存の完了（情報）だけ | 当たらない（`FU-1` が確かめ済み。情報は今までどおり移す） | `ERR-NOTFOUND` と保存の完了の 2 行 | 情報を移す（一致） | `FU-1`（既存） |
| P-5 | 詳細から開いた出荷ダイアログの確定・取消が成功して詳細へ（`OrdTfShip.aspx.cs` の完了。`OrdTfDetailNotice.Put(false, …)`。DEC-ORD-91） | 完了（情報）だけ | 当たらない（`SH-54` が確かめ済み） | `ERR-NOTFOUND` と完了の 2 行 | 情報を移す（一致） | `SH-54`（既存） |
| P-6 | 編集の保存が `ERR-CONFLICT`、再読み込みで受注が消えていた（`OrdTfListState.PutMessages`。DEC-ORD-93） | 詳細を経由しない（一覧へ直接） | 当たらない（`FU-2 削除`が確かめ済み） | `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行 | 一覧へ運ぶ（一致） | `FU-2 削除`（既存） |

- **P-3（`EV-ORD-202`）が起きない根拠**：`UOC_btnEdit_Click` は、`CallDetail` を **1 回だけ**読み、`latest.ErrorFlag`（受注が消えていた）なら `ErrorKey` に `ERR-NOTFOUND` を積んで一覧へ（その場の判定。既存のケース `詳細の編集_消された受注は一覧へ`）、`!latest.CanEdit`（出荷済）なら、**その同じ読みの結果で詳細を描き直してエラーを足す**（`OrdTfDetailNotice` を使わない。リダイレクトしない）。「出荷済と分かった後に、詳細を読み直す別の要求」が無いので、「出荷済と分かったが、詳細の表示で受注が消えていた」は起きない。既存のケース `詳細の編集_表示後に出荷確定されたら遷移せずエラー`（`OrdTfDetailScreenTests`）が、遷移しない振る舞いを確かめている。**ケース 3 の作りが将来「出荷済で詳細へリダイレクトする」に変わったら、この経路が起きるので、そのときに DEC-ORD-95 のケースを足す**（今は足さない）。
- **P-1 が窓を持つ理由**（ケース 1 との違い。コードを読んだ）：ケース 3 は、保存の `ERR-CONFLICT` の再読み込みを**保存と同じ要求の中**で行い、出荷済ならその要求が詳細（`OrdTfDetail.aspx?id=<o>`）へ **302** を返す。この 302 は保存の POST の応答なので、**ブラウザ（`page.RouteAsync`）が捕まえられる**（FU-1 の `HookSaveAsync` と同じ形）。詳細の GET の前に受注を消せる。**ケース 1 のように、サーバの中の GET を自分で行う必要は無い**。
- **P-2 の入り方**：編集の画面を直接開く要求（`GotoAsync("/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=<o>")`。`OpenEditAsync`）は、**リダイレクトで続く要求ではない**ので route に回る。出荷済なら、その GET が詳細へ 302 を返す（`FxRedirect(DetailUrl(id))`）。**これを GET の route で捕まえ**、302 の `Location` が `OrdTfDetail.aspx?id=<o>` のとき受注を消す。
- 詳細へエラーの行を積む箇所は、`OrdTfEdit.aspx.cs` の 2 か所（P-1・P-2。`OrdTfDetailNotice.Put(true, …)` は 152・250・251 行。情報の行は 237 行と `OrdTfShip.aspx.cs`）だけ（確かめた）。**詳細で受注が消えていれば、運んだ行は `Take()` で取り出して消されるので、次の画面に残らない**（Session の値は 1 回だけ。ケース 1 の TempData の `Keep()` の型は無い。前の回に確かめた）。

### 1.2 写し元との突き合わせ（1 件ずつ）

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| `FU-1`：保存の POST を `HookSaveAsync` で捕まえ、`Location` が `OrdTfDetail\.aspx\?id=(\d+)` のとき `DeleteOrder` | **`MC-1` はそのまま使う**（保存の POST が詳細へ 302 するのは、`FU-1` と同じ。違いは、保存が `ERR-CONFLICT` で、出荷済と分かったときの 302 であること）。`shouldAct` は `id == o`。**`HookSaveAsync` は変えない** | 実装の決定（作り方だけが変わる）。E2E は `Channel = "msedge"`・Chromium 系はリダイレクトで続く要求を route に回さない（前の回の実測。POST の応答は捕まえられる） |
| `FU-2 出荷済`：`TestData.ShipOrder(o)` を保存の前に行う（C-74b と同じ）→ 詳細の 2 行 → 一覧・o2 の詳細・o2 の編集に古い行が残らない | **`MC-1` の前提に同じ形**（保存の前に `ShipOrder(o)`。保存が `ERR-CONFLICT` になり、再読み込みが出荷済と分かる）。**期待は変える**：詳細の 2 行でなく、受注が消えるので一覧の 2 行（`MsgNotFound`・`MsgConflict`）。`FU-2 出荷済`は変えない | DEC-ORD-94 (i) |
| `FU-1`・`FU-2` の `ListSearchAsync(c.K)` → `Expect(RowOf(o2)).ToBeVisibleAsync()`（一覧状態の保持を待つ） | **同じ**（保持された一覧状態＝顧客 K で戻る期待のため） | DEC-ORD-28 |
| `FU-1`・`FU-2` の一覧の期待：`#orderList` が見え `#orderId` が 0 件 → `ExpectRowsAsync(#messageArea, …)` → `#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` 0 件・`RowOf(o2)` 1 件 | **同じ**（`MC-1`・`MC-2` の期待に、この 5 点を全部入れる。**表示の確かめは `ToBeVisibleAsync`・`ToHaveCountAsync(0)`。`ToBeEnabledAsync` にしない**）。`ExpectRowsAsync` は行の数も見るので、**余計な行（出荷済・情報）が出れば落ちる** | 規約・DEC-ORD-28 |
| `FU-1`・`FU-2` の「次の画面に古い行が残らない」：`ExpectNoStaleMessagesAsync(o2, backFirst)` | **同じ**（`MC-1`・`MC-2` とも `backFirst = true`：o2 の詳細 → `#btnBack` の一覧 → o2 の詳細 → `#btnEdit` の編集の 4 画面で `#messageArea` が空） | 対象の仕様「その後に開いた詳細・編集・一覧に古い行が残らない」・規約「画面共通」 |
| `FU-2 削除`の窓（保存の要求が最新の読み直しで待たされている間に受注を消す。顧客 K2 の行のロック） | **使わない**：この回の窓は、保存の POST の応答（詳細への 302）と詳細の GET の間にあり、HTTP に現れる（1.1）。DB のロックは要らない。`TestData` に足さない | 実装の決定 |
| 既存の `編集_出荷済は編集させず詳細へ戻す`：`OpenEditAsync(o)`（`GotoAsync`）で出荷済の受注を開く | `MC-2` も同じ入り方（`OpenEditAsync`）。**その GET を `FetchAsync(MaxRedirects = 0)` で捕まえ**、302 の `Location` が `OrdTfDetail.aspx?id=<o>` のとき受注を消す（2.2 の `HookNavigationAsync`）。**URL を必ず絞る**（`**/*` は JS・CSS の GET も通るので、URL が合う最初の 1 回だけを捕まえ、ほかは `ContinueAsync`）。リダイレクトで続く GET でなく、直接開く GET なので route に回る（実測する。3.2） | `EV-ORD-301` 手順 3-2。実装の決定 |
| `SH-54`：確定・取消の後に受注が消えたとき（DEC-ORD-91） | 当たらない（情報の行は `FU-1`・`SH-54` が確かめ済み。この回のケースは**エラーの行**） | DEC-ORD-91 |
| 仕掛けの例外の扱い（20 回目の終わり 2・3 の (b)） | **決めた：(a)**。`OrdTfEditScreenTests` に `hookError` の欄（`private volatile Exception hookError`）を足し、**`TearDownAsync` の頭〔ブラウザを閉じ・データを消した後〕で `hookError` が null でなければ `Assert.Fail("仕掛け（HookNavigationAsync）の中で例外が起きた：" + …)`** にする（既存のケースの期待は変えない。`[SetUp]` で `hookError = null`）。`HookNavigationAsync`（新規）は、`PlaywrightException` 以外を `hookError` に控え、route を終わらせる。**既存の `HookSaveAsync`（`MC-1` が使う）は `PlaywrightException` しか捕まえない**（コードを読んだ）。**直すかどうかはこの回の範囲外として、司令役に申し送る**（`MC-1` は既存のままで足りる。直すなら、`TearDown` の確かめを使う） | 20 回目の指摘（レビュー役の低）。TESTING.md 2「テストは表のとおりに」に合わせ、段 2 の実装役の判断にしない |

## 2. ケース

### 2.1 DEC-ORD-94（`MC-1`・`MC-2`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| MC-1 | 保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDとERR_CONFLICTが出て出荷済は出ず次の画面に残らない | EV-ORD-308 手順 4-2（`ERR-CONFLICT`）, EV-ORD-301 手順 3-2（出荷済）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`・`ERR-CONFLICT`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-87, DEC-ORD-93, **DEC-ORD-94 (i)**, 規約：画面共通（同時に当たるメッセージをすべて出す。当たらないメッセージは出さない） | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）・編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)` の明細 1 行。未出荷）・**同じ K の別の受注 o2**（`data.NewOrder(customerId: c.K, orderDate: 2198/03/02, requiredDate: 2198/12/31)`。明細なし。未出荷）。`routed = 0; hookId = 0` | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンクをクリック → `#orderId` = o → `ClickNoPostAsync("#btnEdit")` → `#CustomerID` が見える → `SetAsync("#ShipCity", "Osaka")`。② **他の利用者の出荷**：`TestData.ShipOrder(o)`（`RowVersion` が進み、保存が `ERR-CONFLICT` になる。出荷済になる）。③ **仕掛けを仕込む**（既存の `HookSaveAsync`。保存の POST の最初の 1 回を捕まえ、302 の `Location` が `OrdTfDetail\.aspx\?id=(\d+)` で id が o のとき `TestData.DeleteOrder(o)`、`hookId` = o）。④ `ClickAsync("#btnMain1")`（保存） | **（保存は `ERR-CONFLICT`。同じ要求の中の再読み込みが出荷済と判定して詳細へ 302 し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は 0 件）。**仕掛けが働いたこと**を `Assert`（`hookId` = o。保存の 302 が詳細〔o〕へ向いていた印）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`（**エラー 2 行。順は問わない。DEC-ORD-94 (i)**。出荷済〔`MsgShipped`〕の行・情報・警告の行は無い。種類は行ごとの class〔エラーは `text-danger`〕）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：`ExpectNoStaleMessagesAsync(o2, true)`（o2 の詳細・`#btnBack` の一覧・o2 の詳細・o2 の編集の 4 画面で `#messageArea` が空） |
| MC-2 | 編集_開いた時点で出荷済で詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない | EV-ORD-301 手順 3-2（出荷済。`ERR-BIZ`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, **DEC-ORD-94 (ii)**, 規約：画面共通（当たらないメッセージは出さない） | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。K。明細 1 行）・同じ K の別の受注 o2（`MC-1` と同じ形）。**o を出荷済にする**（`TestData.ShipOrder(o)`。**保存は行わない**。`ERR-CONFLICT` は出ない）。`routed = 0; hookId = 0` | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（一覧状態の保持）。② **仕掛けを仕込む**（2.2 の `HookNavigationAsync`。`GET …/OrdTfEdit.aspx?mode=edit&id=<o>` の最初の 1 回を捕まえ、`FetchAsync(MaxRedirects = 0)` で 302 の `Location` が `OrdTfDetail\.aspx\?id=(<o>)` のとき受注 o を消し、応答をそのまま返す）。③ `OpenEditAsync(o)`（`GotoAsync("/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=" + o)`） | **（編集を開いた時点で出荷済。編集の読み込みが詳細へ 302 し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は 0 件）。**仕掛けが働いたこと**を `Assert`（`hookId` = o）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（**エラー 1 行だけ。DEC-ORD-94 (ii)**。**出荷済〔`MsgShipped`〕・`ERR-CONFLICT` の行は無い**）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：`ExpectNoStaleMessagesAsync(o2, true)` |

- **`MC-1` の 2 行は DEC-ORD-94 (i)**、**`MC-2` の 1 行は同 (ii)** で決まった。**出荷済のエラー（`MsgShipped`）を出さないこと**は、`ExpectRowsAsync` が行の数まで見るので、2 行・1 行の期待で守られる。**次の画面に残らないこと**は、規約「画面共通」（当たらないメッセージは出さない。o2 の画面に o の出荷済・競合は当たらない）で決まる。
- **メッセージの順は定めない**（規約）。`MC-1` の 2 行は順に依らずに確かめる。
- **`MC-3`（DEC-ORD-95。詳細の「編集」で出荷済と分かった後に受注が消えていたら `ERR-NOTFOUND` の 1 行だけ）は、ケース 3 では起きないので作らない**（1.1 の P-3）。ケース 3 の詳細の「編集」の出荷済は、同じ要求の中で詳細を描き直し、リダイレクトしない（`EV-ORD-202` 手順 1 の「遷移せず」どおり）。受注が消えている場合は、その場で `ERR-NOTFOUND` の 1 行で一覧へ戻る（既存のケース `詳細の編集_消された受注は一覧へ`）。

### 2.2 仕掛け（`OrdTfEditScreenTests` の private。`MC-1` は既存の `HookSaveAsync`、`MC-2` は新規の `HookNavigationAsync`）

**`HookNavigationAsync(Regex urlRe, Regex locationRe, Func<int, bool> shouldAct, Action<int> act)`**：直接開く要求（`GotoAsync`。リダイレクトで続く要求ではない）の GET のうち、URL が `urlRe` に合う最初の 1 回を捕まえる。

```text
ハンドラ（page.RouteAsync("**/*", …)。GotoAsync の直前に仕込む）：
  try
    if (route.Request.Method == "GET" && urlRe.IsMatch(route.Request.Url) && Interlocked.Exchange(ref routed, 1) == 0)   // URL が合う最初の 1 回だけ
      r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });   // サーバに処理させる（Session に行が積まれる）
      loc = 302 のとき、HeadersArray から Name が "Location"（OrdinalIgnoreCase）の値
      if (loc が locationRe に合い、id = (数字) を読めて shouldAct(id)) { act(id); hookId = id; }
      await route.FulfillAsync(new RouteFulfillOptions { Response = r });
    else await route.ContinueAsync();
  catch (PlaywrightException) { }
  catch (Exception ex) { hookError = ex; r があれば Fulfill、無ければ Continue }   // TearDown で Assert.Fail にする（1.2 の (a)）
```

- **仕掛けが働かなければ**：`MC-1`・`MC-2` は、受注が消えず詳細が表示されて「一覧が表示される」の期待で落ち、`hookId` の `Assert` も別に落ちる。
- **GET を絞る理由**：`**/*` の route は JS・CSS・画像の GET も通る。`urlRe`（`OrdTfEdit\.aspx\?mode=edit&id=<o>`）で、編集の画面の URL だけを捕まえ、ほかは `ContinueAsync`。
- **不確かなこと（段 2 で実測し、3.2 に書く）**：(a) 直接開く GET の 302 を捕まえて `FulfillAsync` で返したとき、ブラウザが追従し、詳細の GET が Session の値を読める（`FU-1` の 302〔POST の応答〕は追従した〔前の回の実測〕。GET の直接の遷移は未確認）。(b) `FxRedirect`（`Response.Redirect`）が 302 か（`Location` を読めるか。`FU-1` の POST では読めた）。**できなかったときは、段 2 で止まって報告する**（直し方は実測を見て決める）。
- 部品の `ExpectBackToListAsync`（5 点の期待をまとめる private）は、`MC-1`・`MC-2` で共有してよい（作り方の決定。期待は変えない）。

## 3. 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

- **`MC-1`：Red の見込み**。コードの根拠：`OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の分岐は、`Take()` した行の**情報だけ**を `InfoKey` に移し、`ErrorKey` に `ERR-NOTFOUND` を積む。`ERR-CONFLICT`・出荷済は捨てる。一覧は `ERR-NOTFOUND` の 1 行になり、**一覧の `ExpectRowsAsync` の時点で落ちる**見込み（期待 2 行／実際 1 行。実際の値は流して書く）。次の画面に残らないことの確かめ（o2 の画面）には、HEAD では届かない（`Take()` が消すので、直しの後でも通る見込み。直しの後に、届くようになってから結果を書き足す）。
- **`MC-2`：最初から通る見込み**（Red にならない）。根拠：同じ分岐が、出荷済のエラーも捨てるので、一覧は `ERR-NOTFOUND` の 1 行になる（DEC-ORD-94 (ii) と一致）。**HEAD で流して確かめる**。通るので、**4 章の壊す確かめを行う**（TESTING.md 4 の 3）。`MC-2` は、直しの後も通り続けることで、「移すエラーを増やして出荷済まで出す」直しを守る。
- **回帰として残すか：残す**。`MC-1`・`MC-2` は、DEC-ORD-94 の (i)(ii) を守る唯一のケース。`FU-1`・`FU-2 出荷済`・`FU-2 削除`・`SH-54`・`C-74b` は、いずれも一覧の行（情報・`ERR-CONFLICT`）の運び方を見るが、**出荷済から詳細へ戻した後に消える経路**は見ていない（確かめた）。
- **直し（この回の範囲に入る。DEC-ORD-94）**：`OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の分岐で、`Take()` した行のうち `ERR-CONFLICT` の文言のエラーを、`ERR-NOTFOUND` と一緒に `OrdTfListState.PutMessages(ErrorKey, …)` で一覧へ運ぶ。出荷済のエラーは移さない。**実装の決定**：どの行を移すかの見分け方は計画（段 3）に書く（行の形式〔種類 1 文字＋文言〕は変えない見込み）。

### 3.1 既存のケースが通り続けること（対象の仕様の「直す範囲」の 2。DEC-ORD-87・91・92・93）

直しの後（段 4）に、次の既存のケースが通ることを、クラスの全件で確かめる（**期待は変えない**）。

| 決定 | 既存のケース（クラス） | 確かめること |
| --- | --- | --- |
| DEC-ORD-87 | `保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`（C-74b）・`FU-2 出荷済`（`OrdTfEditScreenTests`） | 受注が消えていなければ、詳細に `ERR-CONFLICT` と出荷済の 2 行（運ぶ行を**詳細では**減らさない） |
| DEC-ORD-91 | `SH-54` 系（`OrdTfShipScreenTests`） | 一覧に `ERR-NOTFOUND` と完了（情報）の 2 行 |
| DEC-ORD-92 | `FU-1`（`登録`・`編集`。`OrdTfEditScreenTests`） | 一覧に `ERR-NOTFOUND` と保存の完了（情報）の 2 行。次の画面に残らない |
| DEC-ORD-93 | `FU-2 削除`（`OrdTfEditScreenTests`） | 一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行。次の画面に残らない |

### 3.2 段 2 の結果（HEAD の実装で流した）

- **`MC-1`：Red（期待どおり）**。落ち方：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）領域の文字：対象のデータは存在しません。`（`ExpectRowsAsync`〔一覧のメッセージ領域〕の Expect。仕掛けは働いた＝一覧が表示された後の期待で落ちた）。
- **`MC-2`：最初から通った**（見込みどおり。`hookId` の `Assert` も通った＝仕掛けが受注を消せた）。
- **不確かなことの実測**（段 2 で、HEAD の実装に対して）：
  - (a) 直接開く GET の 302 を `FetchAsync(MaxRedirects=0)` で受けて `FulfillAsync` で返すと、ブラウザは追従して詳細へ行く（追従した）。詳細の GET は Session の値を読めた（`MC-2` の壊す確かめ 1 で、Session に残した出荷済の行が詳細に出た）。
  - (b) `FxRedirect` は 302 で、`Location` は読めた（`OrdTfDetail.aspx?id=<o>&BrowserWindowGUID=<GUID>`。**`&BrowserWindowGUID=…` が付く**ので、`HookNavigationAsync` に渡す正規表現は、末尾を `$` でなく `(?:&|$)` にした。最初の版は `$` で、仕掛けが働かず〔`hookId` 0〕落ちた＝テストの作りの誤りで直した。表の期待は変えていない）。
  - 編集の画面の GET の URL にも `BrowserWindowGUID` が付き得るので、`urlRe` も `(?:&|$)` にした。
- **既存のケースが通り続けること**（3.1）：下の全件で、`MC-1` 以外が全件通った。
- **全件（クラスごと。`dotnet test --no-build`、1 回起動。流しの前後に `db-counts.ps1`）**：

| クラス | 件数 | 合格 | 失敗 | 時間 | 時間切れ |
| --- | --- | --- | --- | --- | --- |
| `OrdTfEditScreenTests` | 96 | 95 | 1（`MC-1`） | 12:41:00〜12:47:22 | 0 |
| `OrdTfShipScreenTests` | 65 | 65 | 0 | 12:47:24〜12:51:50 | 0 |
| `OrdTfScreenTests` | 85 | 85 | 0 | 12:51:52〜12:57:18 | 0 |
| `OrdTfDetailScreenTests` | 35 | 35 | 0 | 12:57:21〜13:00:13 | 0 |

  - `db-counts.ps1` は、流しの前後とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21`（`MaxOrderID=11077`）で、始めと同じ。残ったテストのデータは無い。
  - 温め（WU-1）：4619 ms（Web を組み直した後の単発の流しで取った値。全件の流しの値は取れていない〔出力の取り込みを `--logger trx` にしたため〕）。時間切れ・再起動は無い。
  - 外部の E2E（`C:\MultiPurposeAuthSite`）は、単発の流し〔12:28〜12:34〕では動いていた。全件の流しの始め〔12:41〕には、iisexpress・testhost は動いていなかった（流しの前の一覧で確かめた）。揺れは無い。

## 4. 壊す確かめ（段 2・段 4。実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す）

`MC-2` は HEAD で通る見込みなので、**壊して落ちることを確かめる**（TESTING.md 4 の 3）。`MC-1` は段 2 で Red、段 4 の直しの後に、直した箇所を壊して落ちることを確かめる。戻したファイルは更新時刻を今にしてから流す。落ち方の例（`But was:` など実際の値）が意図した壊し方の値になっているかを見る。

| 壊す箇所（`Aspx\OrdTf\OrdTfDetail.aspx.cs` の `UOC_FormInit` の `ERR-NOTFOUND` の分岐ほか） | 壊し方 | 落ちる見込みのケースと落ち方 |
| --- | --- | --- |
| 詳細の表示の先頭の `OrdTfDetailNotice.Take()`（取り出して消す） | **`Take()` を、消さずに読むだけ（`Session.Remove` の無い読み）に変える**（HEAD で行う。運んだ行が Session に残り、次に開く詳細〔o2〕に出る） | `MC-2`：一覧の 1 行は通り、**o2 の詳細の `#messageArea` に出荷済が残って**落ちる（`ExpectNoRowsAsync`。期待 0／実際 1：`[(text-danger) 出荷済の受注は編集できません。]`）。`MC-1` は HEAD ではすでに一覧の行の数で Red。既存の `FU-1` も、情報の行が残って落ちる見込み |
| 同じ分岐（捨てる処理） | **HEAD の「情報の行だけを移す」を「エラーの行も一覧へ移す」に変える**（`ErrorKey` に `ERR-NOTFOUND` と、取り出したエラーの行すべて〔出荷済を含む〕を `PutMessages` で積む） | `MC-2`：一覧が 2 行（`MsgNotFound`・`MsgShipped`）になり、`行の数が違う（期待 1／実際 2）`（**実際に出荷済を含むかを、落ち方の例に記録する**）。`MC-1`：3 行（出荷済が余計）で落ちる |
| 同じ分岐（段 4 の直しの後。`ERR-CONFLICT` を移す処理） | 直しで足す、`ERR-CONFLICT` の行を一覧のエラーに足す処理を外す | `MC-1` だけが落ちる：期待 2 行（`MsgNotFound`・`MsgConflict`）／実際 1 行（`[(text-danger) 対象のデータは存在しません。]`）。`MC-2`・`FU-1`・`FU-2`・`SH-54` は通る |
| `OrdTfEdit.aspx.cs` の保存の `ERR-CONFLICT` の分岐（出荷済のとき `OrdTfDetailNotice.Put(true, rv.ErrorMessage)` で `ERR-CONFLICT` を積む行） | その 1 行を外す | `MC-1`：（直しの後）一覧が `ERR-CONFLICT` を移せず 1 行で落ちる。`FU-2 出荷済`・`C-74b` は詳細の 2 行が 1 行になって落ちる（既存のケースの守りが効くことの確認） |

- `MC-2` が HEAD で通ったときだけ、1・2 行目を HEAD に当てて壊す（2 行目は「直す前の」形で試し、作りに合わなければ、段 4 の後に当てる）。段 2 の報告に、壊した箇所・落ちたケース・落ち方の例・戻した後の全件の結果（クラスごと）を書く。

**段 2 の結果（HEAD に当てた。1 か所ずつ壊し、戻して、更新時刻を今にして組み直した）**

| 壊した箇所（`OrdTfDetail.aspx.cs`） | 落ちたケースと実際の値 |
| --- | --- |
| `OrdTfDetailNotice.Take()` の `HttpContext.Current.Session.Remove(Key);` の行をコメントにした（読むだけ） | `MC-2` が落ちた：`行の数が違う（期待 0：／実際 1：[(text-danger) 出荷済の受注は編集できません。]）領域の文字：出荷済の受注は編集できません。`（`ExpectNoStaleMessagesAsync` の、次の詳細 o2 の `#messageArea`。**o2 の詳細に出荷済が残って落ちた**） |
| `ERR-NOTFOUND` の分岐を、`Take()` した行のうちエラーのすべて〔出荷済を含む〕と `rv.ErrorMessage` を `PutMessages(ErrorKey, …)` で一覧へ運ぶ形にした | `MC-2` が落ちた：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 出荷済の受注は編集できません。\| (text-danger) 対象のデータは存在しません。]）` |

- 壊し方の途中の誤り：最初に `PutMessage(ErrorKey, n.Value)` を取り出した行ごとに足す形にしたところ、直後の `PutMessage(ErrorKey, rv.ErrorMessage)` が**上書き**して〔`PutMessage` は 1 キーに 1 つ〕、`MC-2` は通った。足すには `PutMessages` に配列で渡す（上の表の形）。
- **戻した後**：`OrdTfDetail.aspx.cs` は HEAD と同じ（`git status` に出ない）。更新時刻を今にして Web を組み直し、`消されていたら` を含むケース 5 件を流した：`MC-2` を含む 4 件が通り、`MC-1` だけが失敗〔3.2 と同じ落ち方〕。`db-counts.ps1` は始めと同じ。

**段 4 の結果（直した後の形に当てた。1 か所ずつ壊し、戻して〔SHA-1 が直した版と同じ〕、更新時刻を今にして組み直した。流したのは、`消されていたら`・`保存_出荷確定の後の保存`・`保存_ERR_CONFLICTの後の再読み込みで` を含む 8 件）**

| 壊した箇所 | 落ちたケースと実際の値 |
| --- | --- |
| (a) `OrdTfDetail.aspx.cs` の `ERR-CONFLICT` を移す行（`else if (n.Value == OrdTfBusiness.MsgConflict) errors.Add(n.Value);`）を外した | `MC-1` だけが落ちた：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。`MC-2` と既存の 6 件は通った（8 件中 7 件合格） |
| (b) `Take()` の `HttpContext.Current.Session.Remove(Key);` をコメントにした | 5 件が落ちた（3 件合格）。`MC-1`：`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。\| (text-danger) 出荷済の受注は編集できません。]`（**o2 の詳細に、運んだ 2 行が残った**）。`MC-2`：`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]`。ほかに、保存の成功の後に消えるケースが `期待 0／実際 1：[(text-info) 受注 ID … を保存しました。]`、`FU-2 出荷済`（`保存_ERR_CONFLICTの後の再読み込みで…`）が `期待 0／実際 2` で落ちた |
| (c) 移す行の条件を、運んだエラーのすべてにした（`else errors.Add(n.Value);`） | `MC-1`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 3：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]）`、`MC-2`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-danger) 出荷済の受注は編集できません。]）` の 2 件だけが落ちた（8 件中 6 件合格） |
| (d) `OrdTfEdit.aspx.cs` の保存の `ERR-CONFLICT` 分岐の `OrdTfDetailNotice.Put(true, rv.ErrorMessage);`（250 行目）をコメントにした | 3 件が落ちた：`MC-1`（`期待 2：…対象のデータは存在しません。, …他の利用者によって…／実際 1：[(text-danger) 対象のデータは存在しません。]`）、`C-74b`（`保存_出荷確定の後の保存は…`。`期待 2：…／実際 1：[(text-danger) 出荷済の受注は編集できません。]`）、`FU-2 出荷済`（同じ形）。`MC-2` は通った（8 件中 5 件合格） |

- **戻した後**：`OrdTfDetail.aspx.cs` は直した版、`OrdTfEdit.aspx.cs` は HEAD と同じ。更新時刻を今にして組み直し、全件を流した（下）。
- **直した後の全件（クラスごと。`dotnet test --no-build`、1 回起動。流しの前後に `db-counts.ps1`）**：

| クラス | 件数 | 合格 | 失敗 | 時間 | WU-1 | 時間切れ |
| --- | --- | --- | --- | --- | --- | --- |
| `OrdTfEditScreenTests` | 96 | 96 | 0 | 13:42:26〜13:48:55 | 6196 ms | 0 |
| `OrdTfShipScreenTests` | 65 | 65 | 0 | 13:48:57〜13:53:27 | 5209 ms | 0 |
| `OrdTfScreenTests` | 85 | 85 | 0 | 13:53:29〜13:58:38 | 4875 ms | 0 |
| `OrdTfDetailScreenTests` | 35 | 35 | 0 | 13:58:40〜14:00:58 | 4824 ms | 0 |

  - `db-counts.ps1` は、流しの前後とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21`（`MaxOrderID=11077`）で、始めと同じ。残ったテストのデータは無い。
  - 時間切れ・再起動は無い（Web を組み直した直後の最初のクラスも、WU-1 は 6196 ms）。流しの前に、この repo の iisexpress・testhost・dotnet test が無いことを確かめた。別のセッションの iisexpress は、流しの前の確認では動いていなかった。揺れは無い。
- **MC-1 が直しの後に通る**：HEAD で `期待 2／実際 1` で落ちたのが通る。MC-2・既存の全件は、直しの前後とも通った。

## 5. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜95）・`Common.md`（DEC-CMN-01〜）から、`ERR-NOTFOUND`・`ERR-CONFLICT`・出荷済・保存の完了・運んだ行の残りに触れるものを見た。

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま | 全ケース（0 章の文言） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | `MC-1`・`MC-2`（`#CustomerID` = K・`#totalCount`） |
| DEC-ORD-34 | 保存の `ERR-CONFLICT`：入力を捨てて DB の最新を再表示 | `MC-1`（前提。保存が `ERR-CONFLICT` になること） |
| DEC-ORD-52 | 出荷ダイアログの `ERR-NOTFOUND` の戻り先 | **当たらない**（出荷ダイアログの回） |
| DEC-ORD-87 | 保存の `ERR-CONFLICT` の再表示で出荷済と分かったら、詳細へ戻し 2 行 | `MC-1`（前提。その後に受注が消える）。既存の C-74b・`FU-2 出荷済`が通り続けること（3.1） |
| DEC-ORD-91 | 出荷の確定・取消の後に受注が消えていたら、`ERR-NOTFOUND` と完了の 2 行 | **当たらない**（`SH-54` が確かめ済み。通り続けること。3.1） |
| DEC-ORD-92 | 登録・編集の保存の後に受注が消えていたら、`ERR-NOTFOUND` と保存の完了の 2 行 | **当たらない**（`FU-1` が確かめ済み。通り続けること。3.1） |
| DEC-ORD-93 | 編集の保存が `ERR-CONFLICT` になり、再読み込みの前に受注が消えていたら、`ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行 | **当たらない**（`FU-2 削除`が確かめ済み。通り続けること。3.1） |
| DEC-ORD-94 | 詳細へ戻すエラーを運んだが、詳細の表示で受注が消えていたら、(i) `ERR-NOTFOUND` と `ERR-CONFLICT`、(ii) `ERR-NOTFOUND` だけ。出荷済は出さない | `MC-1`（i）・`MC-2`（ii） |
| DEC-ORD-95 | 詳細の「編集」（`EV-ORD-202`）で出荷済と分かったが、詳細の表示で受注が消えていたら、`ERR-NOTFOUND` の 1 行だけ | **ケース 3 では起きない**（P-3。「遷移せず」どおりに、同じ要求の中で詳細を描き直す。ケースを作らない） |

## 6. 仕様の決定

**人に上げるものは無い**（DEC-ORD-94・95 が、この回の経路を全部決めている。ケース 3 の経路の洗い出し〔1.1〕で、どれにも当たらない経路は見つからなかった。P-3 は、DEC-ORD-95 が前提にする「詳細を表示し直す作り」でないので起きず、ケースを作らない。作らなくてよいことは、決定のレポートの決定 1 の判断〔代行〕による）。

## 7. 段 1 の結果

- 足すケース：**E2E `MC-1`・`MC-2` の 2 メソッド**（各 1 実行。計 2 実行）。`MC-3` は起きない経路なので作らない。既存のケースの変更は無い（期待値の変更は無い。トレーラーは要らない）。B層のテストは足さない。
- 経路の洗い出し：1.1 の表（詳細へエラーを運ぶ経路は P-1・P-2。P-3〔`EV-ORD-202`〕はリダイレクトしないので起きない）。
- 仕様の決定：無し。
- 実装の決定：クラスの選び方（`OrdTfEditScreenTests` に足す。0 章）・仕掛けの作り方（2.2。`MC-1` は既存の `HookSaveAsync`、`MC-2` は `HookNavigationAsync`）。作りの直し方（どの行を移すかの見分け方）は計画（段 3）に書く。
- 段 2 の見込み：`MC-1` は Red、`MC-2` は通る（壊す確かめを行う）。
- 規約（`cmn-framework.md`）・本文・決定記録の食い違いは見つからなかった。

## 8. 既存の仕掛け `HookSaveAsync` の例外の扱いの直し（終わりの判断 2。代行役の答え）

- **何を**：`OrdTfEditScreenTests` の既存の `HookSaveAsync`（`MC-1` が使う。`FU-1`・`FU-2` も使う）を、新しい仕掛け（`HookNavigationAsync`）と同じ形にした。応答 `r` を try の外で宣言し、`PlaywrightException` 以外の例外は `catch (Exception ex)` で `hookError = ex` に控え、route を終わらせる（`r` があれば Fulfill、無ければ Continue。その中の `PlaywrightException` は受ける）。`TearDown` の `Assert.Fail` の文言に挙げる仕掛けの名前に `HookSaveAsync` を足した。`hookError` の欄・`SetUp` の初期化は、すでにあった。ケース 1（MVC_Sample）の 20 回目の直し（c31dec2）と同じ形。
- **なぜ**：直す前は `PlaywrightException` だけを受けていたので、ほかの例外（`Location` の解釈・DB の削除など）で route が終わらず、保存が時間切れになって落ち方が原因を指さなかった。1.2 の「既存の `HookSaveAsync` は範囲外」の判断（段 1 の申し送り）を、終わりの判断 2 で改めた。**期待を確かめる行は変えていない**（差分は 14 行の追加・2 行の変更だけ。変更の 2 行は `IAPIResponse r = await …` の宣言の位置と、`Assert.Fail` の文言）。
- **壊す確かめ**（`MC-1`〔`保存_ERR_CONFLICTの後に出荷済で詳細へ戻した受注が詳細の表示で消されていたら…`〕の `HookSaveAsync` の呼び出しの act を、一時的に `id => { throw new InvalidOperationException("BREAK-HOOK"); }` にした。戻した後は SHA-1 が直しの版と同じ）：`Multiple failures or warnings in test` として 2 つ落ちた。1) テスト本体の `Expect(#orderList).ToBeVisible`（受注が消えず詳細に留まったため。`Locator expected to be visible … timeout 60000ms`。**この待ちが 1 分 5 秒**。Web Forms の `Long`）、2) `TearDown` の `仕掛け（HookSaveAsync・HookNavigationAsync）の中で例外が起きた：System.InvalidOperationException: BREAK-HOOK`（場所は `OrdTfEditScreenTests.cs` の `HookSaveAsync` の呼び出しの 2567 行）。**route は終わった**（保存の応答は返り、詳細へ進んだ。時間切れの落ち方ではなく、2) が原因を指す）。
- **全件**（`OrdTfEditScreenTests` だけ。`dotnet test --no-build` を 1 回だけ起動）：16:04:32〜16:11:20、**96 件すべて合格**（時間切れ 0）。WU-1（温め）は 5682 ms（Web を組み直した後ではなく、E2E のテストだけを組み直した直後。Web は変えていない）。`db-counts.ps1` は流しの前後とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21`（`MaxOrderID=11077`）で、始めと同じ。流しの前に、`iisexpress`・`testhost`・`vstest`・`dotnet test|run` のプロセスは 0 件（`dotnet` の MSBuild のサーバだけ）。揺れ 0。このリポジトリの外のテストのプロセスとの重なりは見えなかった。
- **範囲外（直していない）**：出荷のクラスの確定・取消の仕掛け（インライン。`WebForms_Sample` は `OrdTfShipScreenTests.cs` の 1745 行）は、同じ形の catch（`PlaywrightException` だけ）のまま。終わりの判断 2 の範囲（`HookSaveAsync`）の外で、ケース 1 の c31dec2 の 8 章と同じく直していない（司令役の決定のレポートに記録する）。
