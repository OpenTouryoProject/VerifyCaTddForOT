# テスト仕様：出荷ダイアログの 19 回目の申し送りの片付け・ケース 2（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@aa8dbca（ブランチ proxy/ord-management。決定記録 DEC-ORD-93・94 を含む。本文 `HLD/Common.md` 7 節・`LLD/EventSpec/Orders.md`〔`EV-ORD-201`・`301`・`308`・`402`・`403`〕と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-28・34・35・52・55・87・91・92・93・94〕を合わせて読んだ。食い違いは見つからなかった）。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT@ad944bb）の「画面共通」（同時に当たるメッセージをすべて出す）・「MVC」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfShipFollowup](./test3-testfirst-OrdTfShipFollowup.md) の「直す範囲」の **1（DEC-ORD-92 のケース）・2（ケース 2 を DEC-ORD-91・92 に合わせる）・3（TempData の残りの型があるか。DEC-ORD-93 を含む）**。
写し元（期待は仕様と規約から起こし、写したものは 1.1 の表で 1 件ずつ突き合わせた）：[ケース 1 のテスト仕様](./test3-testfirst-OrdTfShipFollowup-mvc-tests.md) の `FU-1`・`FU-2`（仕掛けの作りと次の画面の確かめ）と、[出荷ダイアログ ケース 1](./test3-testfirst-OrdTfShipCase13-mvc-tests.md) の `SH-54`（確定・取消の後に受注が消えたとき。DEC-ORD-91）、ケース 2 の既存の E2E（`OrdTfEditScreenTests.cs` の `保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`〔DEC-ORD-87〕、`OrdTfShipScreenTests.cs` の `確定_消されていたら一覧へERR_NOTFOUND`）。**既存のケースの期待は変えない**（足すだけ）。ケース 1 の実装は、作り方（`TempData.Remove`）の参考にしただけで、期待の根拠にしていない。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（B層は変えないので、`docs/plan/cmn-testfirst.md`「B層を共用する構成」の全件の流しは要らない。段 4 の終わりに `git status` で確かめる）。
- **作るもの**：E2E `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存）に `FU-1`（`登録`・`編集`の 2 実行）・`FU-2`（`削除`・`出荷済`の 2 実行）、`OrdTfShipScreenTests.cs`（既存）に `FU-3`（`確定`・`取消`の 2 実行）を足す（2 章）。**既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない）。
- **直す実装（段 4）**：`MVC_Sample\Controllers\OrdTfController.cs` の次の 2 か所（計画〔段 3〕に書く。振る舞いが変わる）。
  1. `Detail`（GET）の `ERR-NOTFOUND` の分岐：詳細向けに運んだ情報の行（保存の完了・確定・取消の完了）を一覧へ移し（DEC-ORD-91・92）、読んだ後に `TempData.Remove(TempDetailMessage)` で消す（3 章の持ち越し。`Keep()` で残るため）。
  2. `Edit`（GET）の `ERR-NOTFOUND` の分岐：取り出した `carried`（保存の `ERR-CONFLICT` の行）を一覧へ移し（DEC-ORD-93）、`TempData.Remove(TempEditMessage)` で消す。
- **テストのプロジェクト・アプリの起動・ログイン・ブラウザ**は登録・編集・出荷の前の回のとおり（`AppHost`・`TestData`・`MessageRows`・`Ctx`・`NewCtx`・`NewEditOrder`・`Es`・`NewEs`・`FillRegisterAsync`・`ListSearchAsync`・`SetAsync`・`ClickAsync`・`FillShipAsync`・`ExpectRowsAsync`・`ExpectNoRowsAsync` は作成済み。**新しいプロジェクトは作らない**）。E2E の日付は 2198 年。`[SetUp]` でログイン、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。**操作の前に `Expect` で要素を待つ**。この回のケースに確認ダイアログは出ない（`取消`の確認は `page.Dialog` が承認する。出る回数は見ない）。
- **`TestData` に足すものは無い**（`NewOrder`・`NewDetail`・`BumpOrder`・`ShipOrder`・`DeleteOrder`・`CleanUp` で足りる。確かめた）。ケース 1 の `TestData.Track` は、**ケース 2 の `TestData` に無い**。FU-1 `登録`が画面の保存で作る受注は顧客 K の受注なので、`CleanUp`（顧客ごとに受注・明細を消す。`TestData.cs` 403 行〜）が消す。**仕掛けは DB の削除だけを行う**（記録は要らない）。
- **足す部品**：`OrdTfEditScreenTests` に private で `RowOf(orderId)`（`#orderList tbody tr` のうち `td:first-child a:text-is('<id>')` を持つ行。`OrdTfShipScreenTests` の同名と同じ）・`routed`（int。`[SetUp]` で 0）・`hookId`（int。`[SetUp]` で 0）・仕掛け `HookSaveAsync`・次の画面の確かめ（2.4）。`OrdTfShipScreenTests` に private で `routed`・`hooked`（`[SetUp]` で 0）。`using System.Threading;` を足す（`Interlocked`）。
- **データを書き換えるテスト**：**テストが作った顧客・担当者・配送業者・商品・受注だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。落ちても `TearDown` の `CleanUp` で消える。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と終わりが違えば止まって報告（受注 ID の最大は比べない）。**段 1 は流さない**。接続先は `Northwind2`（`appsettings.json` の `connectionStrings` の `ConnectionString_SQL`：`Initial Catalog=Northwind2`）。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。流しは 1 つのスクリプトを 1 回だけ起動する。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）：`MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`「他の利用者によって更新されています。最新の内容を読み込み直してください。」・`MsgShipped`「出荷済の受注は編集できません。」（`OrdTfEditScreenTests` に定数がある）・保存の完了「受注 ID nnn を保存しました。」（`EV-ORD-308` 手順 6）・確定「受注 ID nnn の出荷情報を更新しました。」・取消「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 9。DEC-ORD-91）。`OrdTfShipScreenTests` には `MsgNotFound` の定数がある（`MsgConflict` と同じ置き場。無ければ足す）。
- **設定の実物**：`MVC_Sample_Core\MVC_Sample\Startup.cs` は `services.AddSession()`・`app.UseSession(new SessionOptions())`・`services.AddMvc()`・`AddControllersWithViews()`（315〜355 行。`TempData` の入れ物は既定＝Cookie）。`appsettings.json` に、この回のケースに効く設定は無い（`FxScreenTransitionMode` などは読んでいない。ケースは設定を根拠にしない）。ビューは `Microsoft.NET.Sdk.Web`（net10.0）のビルドでコンパイルされ、起動したてのビューの動的コンパイルによる時間切れは想定しない（ケース 3 〔Web Forms〕と違う）。

## 1. 契約と突き合わせ

### 1.1 写し元との突き合わせ

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| ケース 1 `FU-1`：保存の POST を `page.RouteAsync("**/*")` で捕まえ、`FetchAsync(MaxRedirects = 0)` → `Location` が `/OrdTf/Detail?id=<n>` のとき `DeleteOrder` → `FulfillAsync` | **同じ形**（2.4）。**Location の形はケース 2 の実物で確かめた**：ケース 2 の保存は `LocalRedirect("~/OrdTf/Detail?id=" + id)`（`RedirectToDetail`）・`LocalRedirect("~/OrdTf/Edit?mode=edit&id=" + id)`（`RedirectToEdit`）で、302 の `Location` は `/OrdTf/Detail?id=<n>`・`/OrdTf/Edit?mode=edit&id=<n>`（先頭が `/`。PathBase は無い）。**ブラウザが fulfill した 302 に追従するか・`Location` の見出しの綴り**は、ケース 1 の実測（追従する）に頼らず、段 2 で実測して 3 章に書く。**運ぶ TempData が Cookie で、仕掛けを通しても届くか**も 3.4 で確かめる（ケース 2 は Kestrel で、ケース 1 は IIS Express） | 実装の決定（作り方だけが変わる）。Chromium 系の Playwright はリダイレクトで続く要求を route に回さない（ケース 1 の段 1 で、同梱のソースで確かめた）ので、遷移先の GET を捕まえる作りは使えない |
| ケース 1 `FU-1` の期待：エラー → 情報の 2 行（保存の完了） | **同じ**（`ExpectRowsAsync(…, ErrorRow(MsgNotFound), InfoRow("受注 ID <o> を保存しました。"))`）。ケース 2 の共通メッセージ領域は `_OrdTfMessages.cshtml` が同じ文言の重複を除き、**種類の順（エラー → 警告 → 情報）に並べ替える**（`OrderBy(r => r.Rank)`。26 行）ので、運ぶ側の積む順は期待に影響しない | DEC-ORD-92・35（保存の完了は情報）・`EV-ORD-308` 手順 6 |
| ケース 1 `FU-1`：o2（同じ K の別の受注）の詳細・一覧（`#btnBack`）・編集の `#messageArea` が空 | **同じ形**（2.4）。ケース 2 の `Detail`・`Back`・`Edit` は、それぞれ `TempDetailMessage`・`TempMessage`・`TempEditMessage` を取り出して `#messageArea` に出すので、**3 つの画面のどれに古い行が残っても分かる** | 対象の仕様「あわせて、その後に開いた詳細・編集の画面に古い完了・エラーが残らない」・規約「画面共通」（当たらないメッセージは出さない） |
| ケース 1 `FU-2`：`削除`（保存の `ERR-CONFLICT` の後、編集の読み込みで受注が消える）の期待が、一覧にエラー 2 行（順は問わない）。o2 の詳細・編集が空 | **同じ**（DEC-ORD-93。`Edit` の `ERR-NOTFOUND` の分岐が `carried` を一覧へ移す）。保存を `ERR-CONFLICT` にするのは、ケース 1 と同じく保存の前の `TestData.BumpOrder`。仕掛けは、保存の POST の `Location` が `/OrdTf/Edit?mode=edit&id=<o>` のときに `DeleteOrder(o)` | DEC-ORD-93・34 |
| ケース 1 `FU-2` `出荷済`：保存の前に `TestData.ShipOrder(o)`（仕掛けなし）。詳細に 2 行（DEC-ORD-87）、次の画面に古い行が無い | **同じ**。既存の `保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す`（DEC-ORD-87）は、詳細の 2 行と、**次に開いた登録（`mode=new`）の `#messageArea` が空**までを見ている。FU-2 `出荷済`はそのほかに、**一覧（`#btnBack`）・o2 の詳細・o2 の編集**の `#messageArea` が空を足す。既存のケースは変えない | DEC-ORD-87・規約「画面共通」 |
| `SH-54`（ケース 1 の出荷ダイアログ）：確定・取消の POST（Ajax）を捕まえ、`FetchAsync` → `DeleteOrder` → `FulfillAsync`。詳細から開く。エラー → 情報の 2 行。o2 の詳細・一覧（`#btnBack`）の `#messageArea` が空 | **同じ形**（`FU-3`）。**ケース 2 の確定・取消は Ajax の POST で、応答は JSON（`{ redirect: <Detail の URL> }`。`ShipDone` の `from == "detail"`）**。画面の script（`wwwroot/js/app/ordtf-ship.js` 40 行）が `window.location.href = j.redirect` で詳細へ移る。つまり捕まえる応答は **302 でなく 200 の JSON**（`FulfillAsync` は同じ形で使える）。確定・取消のコミットの後・詳細の GET より前に受注を消す | `EV-ORD-402`・`403` 手順 8・9、DEC-ORD-91 |
| `SH-54`：一覧から開いたときは DEC-ORD-91 は当たらない（一覧に留まる） | **足さない**（`FU-3` は詳細から開く）。ケース 2 の一覧からの確定・取消は `ShipDone` が `TempMessage` に完了を積み `Back` へ移る（一覧は再検索する）ので、受注が消えていても、一覧に完了の情報だけが出る（`ERR-NOTFOUND` は当たらない。`EV-ORD-402` 手順 9 の再読み込みが一覧の検索で、受注の取得でないため）。既存の確定・取消の一覧のケースが守る | `EV-ORD-402`・`403` 手順 9 |
| `SH-54` の `#CustomerID` = K（保持された一覧状態） | **同じ**（`#CustomerID` = K。FU-1 は `#totalCount` =「全 1 件」も見る）。FU-3 は一覧の検索を経て詳細を開くので、一覧状態が保持されている | DEC-ORD-28・52 |
| ケース 1 の `FU-1` の `登録`が `data.Track(id)` で記録 | **しない**（ケース 2 の `TestData` に無い。`CleanUp` が顧客ごとに消す。上の 0 章） | 実装の決定 |

### 1.2 登録・編集の両方に当てる（対象の仕様の「段 1 で決める」）

**決めた：FU-1 は登録（新規）と編集の両方に足す**（`TestCase`：`登録`・`編集`。ケース 1・3 と同じ）。
根拠：`EV-ORD-308` の手順 5（コミット）・6（完了メッセージ・`SC-ORD-02` へ遷移）は、登録モード（手順 3）・編集モード（手順 4）に共通で、DEC-ORD-92 の問いも「受注詳細（登録・編集）の保存」。ケース 2 の実装でも `Save` の成功は 1 本（`PushMessage(TempDetailMessage, …)` → `RedirectToDetail`）で、登録・編集で分かれない。**登録だけ・編集だけにすると、片方が壊れても通る**。決定記録・本文が既に決めている適用範囲なので、仕様の決定ではない。

### 1.3 テストが固定する契約（実装の決定。振る舞いは変えない）

| 対象 | 指定 |
| --- | --- |
| 戻り先 | 保持された一覧状態の一覧（`#orderList` が見え、`#orderId` は無い。`#CustomerID` = K）。DEC-ORD-28 |
| 一覧の `#messageArea` | **FU-1・FU-3：エラー → 情報の 2 行**。**FU-2 `削除`：エラー 2 行**（順は問わない。DEC-ORD-93）。種類は行ごとの class。当たらない種類の行は出ない |
| 運び方・入れ物 | **固定しない**（`TempData`・Session どちらでも、画面の結果だけを見る）。**次の画面（o2 の詳細・一覧・編集）に古い行が残らないこと**だけを期待にする |
| 遷移の仕掛け | 2.3（FU-3）・2.4（FU-1・FU-2 `削除`） |

## 2. ケース

### 2.1 DEC-ORD-92（FU-1）。`OrdTfEditScreenTests` に足す

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-1 | 保存_成功の後に詳細の表示で受注が消されていたら一覧にERR_NOTFOUNDと保存の完了が出て次の画面に残らない（TestCase：`登録`／`編集`） | EV-ORD-308 手順 6, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-35（保存の完了は情報）, DEC-ORD-92, 規約：画面共通（同時に当たるメッセージをすべて出す。当たらないメッセージは出さない） | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）と、**同じ K の別の受注 o2**（`data.NewOrder(customerId: c.K, orderDate: 2198/03/02, requiredDate: 2198/12/31)`。明細なし）。**`編集`だけ**：編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)` の明細 1 行。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（一覧状態が保持された後に次へ進むため）。② `登録`：`FillRegisterAsync(c)`。`編集`：`RowOf(o)` の受注 ID のリンク → `#orderId` = o → `#btnEdit` → `#Freight` を `7` に変える（`SetAsync`）。③ **仕掛けを仕込む**（2.4。保存の POST を捕まえ、`Location` が `/OrdTf/Detail?id=<n>` のとき、その受注を消す。`<n>` を `hookId` に記録）。④ `#btnMain1`（保存）を押す | **（保存は成功し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), InfoRow("受注 ID <o> を保存しました。"))` の 2 行（`<o>` は、`編集`は o、`登録`は `hookId`。**仕掛けが働いたこと**を `Assert`：`hookId` が正の整数で、`編集`は o と一致）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)`（`編集`）／`RowOf(hookId)`（`登録`）が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：2.4 の `ExpectNoStaleMessagesAsync(o2, backFirst: true)` |

### 2.2 DEC-ORD-93 と TempData の持ち越し（FU-2）。`OrdTfEditScreenTests` に足す

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-2 | 保存_ERR_CONFLICTの後の編集の読み込みで受注が消えるか出荷されても古いERR_CONFLICTが次の画面に残らない（TestCase：`削除`／`出荷済`） | EV-ORD-308 手順 4-2（`ERR-CONFLICT`）, EV-ORD-301 手順 3-1（`ERR-NOTFOUND`）・手順 3-2（出荷済）, 共通仕様 7 節, HLD/Common.md 4 節（種類の区別）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-34, DEC-ORD-87, DEC-ORD-93, 規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない） | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)`）・**同じ K の別の受注 o2**（FU-1 と同じ形。明細なし。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンク → `#orderId` = o → `#btnEdit` → `#ShipCity` を `Osaka` にする（`SetAsync`）。② **他の利用者の更新**：`削除`は `TestData.BumpOrder(o, 99.00m)`（保存を `ERR-CONFLICT` にする。`RowVersion` が進む）。`出荷済`は `TestData.ShipOrder(o)`（保存を `ERR-CONFLICT` にし、出荷済にする。既存のケースと同じ）。③ **`削除`だけ**仕掛けを仕込む（2.4。保存の POST を捕まえ、`Location` が `/OrdTf/Edit?mode=edit&id=<o>`〔id が o〕のとき `TestData.DeleteOrder(o)`。`hookId` に記録）。④ `#btnMain1`（保存）を押す（保存の POST は `ERR-CONFLICT` で、編集の GET へ 302 する） | **`削除`**：一覧が表示される（`#orderList` が見え `#orderId` は無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`（**エラー 2 行。順は問わない**。DEC-ORD-93。情報・警告の行は無い）。**仕掛けが働いたこと**：`hookId` = o。`#CustomerID` = K・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面**：2.4 の `ExpectNoStaleMessagesAsync(o2, backFirst: false)`（`MsgConflict` が残らない）。**`出荷済`**：受注詳細が表示される（`#detailList` が見え `#orderId` = o・`#CustomerID` は無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgConflict), ErrorRow(MsgShipped))`（DEC-ORD-87 の 2 行。順は問わない）。**次の画面**：`#btnBack` → 一覧が表示され `#messageArea` が空 → 2.4 の `ExpectNoStaleMessagesAsync(o2, backFirst: false)` |

- **FU-2 `削除`の一覧の 2 行は DEC-ORD-93 で決まった**（`ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行。順は問わない）。ケース 2 の `Edit` は、`carried` を取り出した後、`ERR-NOTFOUND` で `BackWithMessage(rv.ErrorMessage, true)` するだけなので、`carried` を捨てている（`OrdTfController.cs` 530・541 行）。
- FU-2 `出荷済`は、**仕掛けを使わず `TestData.ShipOrder(o)` を保存の前に行う**（保存の POST の後に出荷されたときと、サーバの経路は同じ。ケース 1 と同じ理由）。既存の DEC-ORD-87 のケースは変えない。FU-2 `出荷済`は、そこに無い「一覧・o2 の詳細・o2 の編集」の確かめを足す。

### 2.3 DEC-ORD-91（FU-3）。`OrdTfShipScreenTests` に足す

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-3 | 確定_取消_再読み込みの前に受注が消されても一覧にERR_NOTFOUNDと完了が出て次の画面に残らない（TestCase：`確定`／`取消`） | EV-ORD-402 手順 9・EV-ORD-403 手順 9（呼び出し元を再読み込みする）, EV-ORD-205 手順 2, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節, F-4, DEC-ORD-28, DEC-ORD-52, DEC-ORD-55（完了メッセージは情報）, DEC-ORD-91, 規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない） | `確定`：`NewEs()` の o と、同じ K の受注 o2（未出荷。明細なし）。`取消`：`NewEs(7, 3, Shipped0405, 7.25m)`（出荷済）の o と、同じ K の o2（`NewEsOrder(e, Shipped0405, 7.25m)`。出荷済。同じ形） | ① `ListSearchAsync(e.K)` → `RowOf(e.O)` の受注 ID のリンク → 詳細（`#orderId` = o）→ `#btnShip` → `#shipDialog` が見える。② `確定`：`FillShipAsync("2198-05-01", e.S1, "20")`。`取消`：入力なし。③ **仕掛けを仕込む**（下）。④ `確定`は `#shipMain1`、`取消`は `#shipMain2` を押す（承認） | **確定・取消は成功した**（DB：`確定`＝P1 = 7・P2 = 3、`取消`＝P1 = 10・P2 = 5）。**仕掛けが働いたこと**を `Assert`（`hooked` = 1）。**`#shipDialog` が見えなくなり、一覧が表示される**（`#orderList` が見え `#orderId` は無い。詳細の再読み込みで受注が無いので `ERR-NOTFOUND`）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), InfoRow(完了の文言))` の 2 行（エラー → 情報。`確定`は「受注 ID nnn の出荷情報を更新しました。」、`取消`は「受注 ID nnn の出荷を取り消しました。」）。`#CustomerID` = K（保持された一覧状態）・`RowOf(e.O)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い行が残らない**：`RowOf(o2)` のリンク → 詳細（`#orderId` = o2。`#detailList` が見える）で `#messageArea` が空（`ExpectNoRowsAsync`）→ `#btnBack` → 一覧が表示されたら `#messageArea` が空 |

**FU-3 の仕掛け**（`OrdTfShipScreenTests` の private。`routed` は `[SetUp]` で 0 に戻す）：

```text
page.RouteAsync("**/*", async route =>
  try
    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)   // POST の最初の 1 回だけ（確定・取消の Ajax）
      IAPIResponse r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });   // サーバにコミットさせる
      TestData.DeleteOrder(e.O);
      Interlocked.Exchange(ref hooked, 1);
      await route.FulfillAsync(new RouteFulfillOptions { Response = r });   // 応答（200 の JSON { redirect }）をそのまま返す
    else
      await route.ContinueAsync();
  catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }
```

- URL・応答の形に頼らない（SH-54 と同じ）。仕掛けを仕込む時点で、ダイアログの取得（GET）は済んでいる。POST の最初の 1 回が確定・取消である（ダイアログを開いた後、押すまでに POST は無い。段 2 で、`hooked` の `Assert` と一覧の 2 行で働いたことを確かめる）。
- 確認の `window.confirm`（`取消`）は `page.Dialog` が承認する（`acceptDialog` = true）。
- **応答が 200 の JSON なので、`FulfillAsync` は応答をそのまま返すだけでよい**（302 のように `Location` を読まない）。

### 2.4 仕掛け（FU-1 の 2 実行と FU-2 `削除`。FU-2 `出荷済`と FU-3 の仕掛けは別。2.3）。`OrdTfEditScreenTests` の private

**保存の POST そのものを捕まえる**（ケース 1 の `FU-1`・`FU-2` と同じ形。遷移先の GET を捕まえる作りは使えない。1.1 の最初の行）。

```text
HookSaveAsync(Regex locationRe, Func<int, bool> shouldAct, Action<int> act)：
  page.RouteAsync("**/*", route =>
    try
      if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)   // POST の最初の 1 回だけ
        IAPIResponse r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });   // サーバにコミットさせる
        if (r.Status == 302)
           r.HeadersArray から Name が "Location" に StringComparison.OrdinalIgnoreCase で合う値を探す（辞書の添字は使わない）
        locationRe に合えば id を読み、shouldAct(id) のとき act(id) を呼び、hookId = id
        await route.FulfillAsync(new RouteFulfillOptions { Response = r });   // 合わない応答（検証エラーの 200 など）は消さずにそのまま返す
      else
        await route.ContinueAsync();
    catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }

FU-1：locationRe = /OrdTf/Detail\?id=(\d+)$、shouldAct = (id を o2 でないとき)、act = TestData.DeleteOrder
FU-2 削除：locationRe = /OrdTf/Edit\?mode=edit&id=(\d+)$、shouldAct = (id == o)、act = TestData.DeleteOrder
```

**次の画面の確かめ `ExpectNoStaleMessagesAsync(int o2, bool backFirst)`**（`OrdTfEditScreenTests` の private）：一覧が表示されている状態から、`RowOf(o2)` のリンク → 詳細（`#orderId` = o2・`#detailList` が見える）で `#messageArea` が空（`ExpectNoRowsAsync`）。`backFirst` なら `#btnBack` → 一覧が表示されて `#messageArea` が空 → `RowOf(o2)` のリンク → 詳細。そのあと `#btnEdit` → 編集画面（`#CustomerID` が見え `#orderId` = o2）で `#messageArea` が空。**画面が替わったことを、その画面にだけある要素で待ってから `#messageArea` を見る**（古い画面の空の領域を見て通らないように）。

## 3. 持ち越しの型と段 2 の見込み（対象の仕様の 3。ASP.NET Core 10 の実物で確かめた）

### 3.1 持ち越しの型（ケース 1 の `Edit` の TempData の残り）はケース 2 にあるか

**ある。`Edit` と `Detail` の、どちらも `ERR-NOTFOUND` の分岐に。**（段 1 の初版は「無い見込み」と書いたが、実物と逆だった。レビュー役の指摘で直した）

**実物で確かめたこと**（ASP.NET Core 共有フレームワーク `10.0.15`〔`C:\Program Files\dotnet\shared\Microsoft.AspNetCore.App\10.0.15`〕の `Microsoft.AspNetCore.Mvc.Core.dll`・`Microsoft.AspNetCore.Mvc.ViewFeatures.dll` を、PowerShell で `Assembly.LoadFrom` し、リフレクションと IL〔`GetMethodBody().GetILAsByteArray()` を読み、メソッドの呼び出しの token を `ResolveMember` で解決〕で読んだ。実行はしていない）：

- `RedirectToActionResult`・`RedirectResult`・`RedirectToRouteResult` は `IKeepTempDataResult` を実装する。**`LocalRedirectResult` は実装しない**（`GetInterfaces()` の結果。`LocalRedirectResult : IActionResult` だけ）。
- `SaveTempDataFilter.SaveTempData` の IL は、`IKeepTempDataResult` の型の検査の後に `ITempDataDictionary.Keep()`、その後に `ITempDataDictionary.Save()` を呼ぶ。
- `TempDataDictionary.Keep()`（引数なし）の IL は `AssertLoaded` → `HashSet<string>.Clear`（`_retainedKeys` を空にする）→ `Dictionary.get_Keys` → `HashSet.UnionWith`（`_data` のキーをすべて足す）。**この要求で読んだキーも、`Keep()` で残す対象に入る**。`Save()` は、残す対象に無いキーを `Dictionary.Remove` で消してから保存する。

**ケース 2 の経路との突き合わせ**（`OrdTfController.cs`）：

| 経路 | 終わり方 | `Keep()` | 読んだキーが残るか |
| --- | --- | --- | --- |
| `Edit` の `ERR-NOTFOUND`（541 行） | `BackWithMessage` → `RedirectToAction("Back")`（`RedirectToActionResult`） | 呼ばれる | **残る**：`PopMessages(TempEditMessage)`（530 行）が読んだ `TempEditMessage` が次の要求へ残る（ケース 1 と同じ型）。DEC-ORD-93 の直し（`carried` を一覧へ移す）だけを入れると、一覧の 2 行は出るが、**o2 の編集の `#messageArea` に `MsgConflict` が出る**（FU-2 `削除`の最後の確かめが捕まえる） |
| `Detail` の `ERR-NOTFOUND`（395 行） | 同じ（`BackWithMessage`） | 呼ばれる | **残る**：`TempDetailMessage` は今は読まれもしない（`PopMessages(TempDetailMessage)` は成功の分岐の後ろ）。**読むだけでは消えない**（`Keep()` で残る）ので、**読んだ後に `TempData.Remove(TempDetailMessage)` で消す**（作り方の参考。期待の根拠ではない） |
| `Edit` の出荷済（535〜539 行） | `RedirectToDetail` → `LocalRedirect`（`LocalRedirectResult`） | **呼ばれない** | 残らない（読んだ `TempEditMessage` は `Save()` で消える）。**既存の DEC-ORD-87 のケースが通るのは、この経路が `LocalRedirect` で終わるから**（実物と合う。18 回目に `carried` を先に取り出して直した経路の結果） |
| `Save` の成功・`ERR-CONFLICT`（`RedirectToDetail`・`RedirectToEdit`＝`LocalRedirect`）| `LocalRedirectResult` | 呼ばれない | 書いたキーは次の要求で読まれる。ここは問題にならない |

- 結論：**型は `Edit` と `Detail` の `ERR-NOTFOUND` の分岐（どちらも `BackWithMessage` で終わる）にある。出荷済の経路には無い**。
- **FU-2 `削除`の o2 の編集の確かめ**が `Edit` の持ち越しを、**FU-1・FU-3 の o2 の詳細の確かめ**が `Detail` の持ち越しを守る。
- **FU-2 `出荷済`の位置づけ**：`LocalRedirect` の経路の**回帰の確かめ**（HEAD で通る見込み。`carried` の取り出しを外すと落ちることを、壊す確かめで見る。4 章）。持ち越しの型を実測するケースではない。

### 3.2 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

| ケース | 見込み | 理由（コード） |
| --- | --- | --- |
| FU-1 `登録`・`編集` | **Red（期待で落ちる）**：一覧の `ExpectRowsAsync` が `行の数が違う（期待 2：…／実際 1：[(text-danger) 対象のデータは存在しません。]）` | `Detail` の `ERR-NOTFOUND` は `BackWithMessage(rv.ErrorMessage, true)` だけで、詳細向けの完了の行を移さない（395 行）。**仕掛けは働く見込み**（`hookId` の `Assert` は通る）。ただし、運ぶ TempData が Cookie なので、仕掛けを通しても届くかを 3.4 で確かめる |
| FU-2 `削除` | **Red（期待で落ちる）**：一覧の `ExpectRowsAsync` が `行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：…）` | `Edit` の `ERR-NOTFOUND` が `carried` を移さない（541 行）。DEC-ORD-93 |
| FU-2 `出荷済` | **通る見込み**（Red にならない） | 3.1 の表（`LocalRedirect` の経路。既存の DEC-ORD-87 のケースが通る理由と同じ）。**通る見込みで期待を弱めない** |
| FU-3 `確定`・`取消` | **Red（期待で落ちる）**：一覧が `行の数が違う（期待 2：…／実際 1：…）` | `Detail` の `ERR-NOTFOUND` が詳細向けの完了の情報を移さない（395 行）。**確定・取消の DB の更新は通る**（コミットの後に消す） |

- **直し（段 4。DEC-ORD-91・92・93）**：
  1. `Detail` の `ERR-NOTFOUND` の分岐で、`PopMessages(TempDetailMessage)` を読み、**情報の行だけ**を一覧（`TempMessage`）へ移し、エラー・警告の行は移さず捨てる（DEC-ORD-94 は範囲外。5 章）。**読んだ後に `TempData.Remove(TempDetailMessage)` で消す**（読むだけでは `Keep()` で残る）。一覧の共通メッセージ領域は種類の順に並べるので、積む順は問わない。
  2. `Edit` の `ERR-NOTFOUND` の分岐で、`carried`（`ERR-CONFLICT` の行）を一覧（`TempMessage`）へ移し（DEC-ORD-93。エラーの行なので全部移す）、**`TempData.Remove(TempEditMessage)` で消す**。

### 3.3 ケース 1・3 の `3.1`（コードを読むだけで書いた）の確かめ直し

| ケース 1 の 3.1 の記述（ケース 2 の行） | ケース 2 の実物 |
| --- | --- |
| 「`Edit`（GET）は `PopMessages(TempEditMessage)` を**先に取り出す**」 | **合っている**（530 行） |
| 「Core もリダイレクトの結果（`IKeepTempDataResult`）では `TempData` を残す（推測。読んだキーもリダイレクトで終わる要求では残る見込み）」 | **合っている（実物で確かめた）**。ただし**結果の型で分かれる**：`RedirectToActionResult`・`RedirectResult`・`RedirectToRouteResult` は残し、`LocalRedirectResult` は残さない（3.1） |
| 「有る見込み（ケース 1 と同じ形）」 | **有る**。`Edit` と `Detail` の `ERR-NOTFOUND`（`BackWithMessage`＝`RedirectToAction`）の分岐。出荷済の経路（`LocalRedirect`）には無い |
| 「DEC-ORD-93 もケース 2 に当たる（`Edit` の `ERR-NOTFOUND` の分岐で、取り出した `carried` を一覧へ移す。今は捨てている）」 | **合っている**（541 行。FU-2 `削除`） |
| 対象の仕様の「ケース 2：エラーだけを一覧へ運び、詳細向けの完了の情報を移さず、取り出しもしない」 | **合っている**（395 行。FU-1・FU-3） |

### 3.4 段 2 で実測して書く項目（仕掛けを通しても、運ぶ TempData が届くか）

ケース 2 の `TempData` の入れ物は**既定の Cookie**（`Startup.cs` の `AddMvc()`・`AddControllersWithViews()`。`appsettings.json` に `TempData` の設定は無い）。運ぶ行は、**保存の POST の 302 の `Set-Cookie`**（FU-1・FU-2 `削除`）と、**確定・取消の 200 の JSON の `Set-Cookie`**（FU-3）に乗る。**`route.FetchAsync` → `FulfillAsync` で、その `Set-Cookie` がブラウザに届くか**は確かめていない（ケース 1 は Session なので問題にならなかった）。届かないと、段 2 の Red が「直しが無いから」か「Cookie が落ちたから」か、段 4 で正しく直しても落ちるのか、見分けられない。

- **確かめ方（段 2 の最初。テストには入れない。入れ物を固定しない。1.3）**：仕掛けを仕込んだまま、**消すのだけを止めた**（`shouldAct` を常に false、FU-3 は `DeleteOrder` を呼ばない）一時的な流しで、FU-1・FU-2 `削除`・FU-3 を流す。Cookie が届けば、FU-1 は**詳細**に「受注 ID n を保存しました。」、FU-2 `削除`は**編集**に `MsgConflict`、FU-3 は**詳細**に完了の行が出る。届かなければ、詳細・編集にそれらが出ない。
- 流したら**一時的な変更を戻し**（SHA-1 を確かめ、更新時刻を今にして組み直す）、結果（届いた・届かない）と戻したことを 3 章に書く。**届かないときは、止まって報告する**（直し方は仕掛けの作りを見直す。入れ物の変更は範囲外）。
- 仕掛けの実測のほかの項目（302 への追従・`Location` の綴り・FU-3 で最初の POST が確定・取消か）も、段 2 で 3 章に書く。
### 3.5 段 2 の結果（HEAD の実装で流した。2026-12-07 06:13〜06:30。MVC_Sample_Core.E2ETests・net10.0。動いた ASP.NET Core は **10.0.15**〔アプリの `MVC_Sample.exe` が読み込んだ `Microsoft.AspNetCore.Mvc.Core.dll` が `shared\Microsoft.AspNetCore.App\10.0.15`〕）

**3.4 の Cookie の実測（段 2 の最初）**：一時の観測用のテスト（`TmpCookieProbe`。仕掛けは `FetchAsync` → `FulfillAsync` を通すだけで、受注は消さない）で、**Cookie は届いた**。保存（編集）は詳細に「受注 ID n を保存しました。」、保存の `ERR-CONFLICT` は編集に `MsgConflict`、確定（詳細から）は詳細に「の出荷情報を更新しました。」が出た（3 実行すべて合格。06:13:15〜06:13:57）。保存の 302 の応答の見出しは `Content-Length;Date;Server;Location;Set-Cookie`（`Location` の綴りはこのとおり）、確定の 200 は `Content-Type;Date;Server;Set-Cookie;Transfer-Encoding`。**一時のファイルは消した**（`git status` に出ない）。したがって、段 2 の Red は「直しが無い」ためで、Cookie が落ちたためではない。

**足したケース（6 実行）**

| ケース | HEAD の結果 | 落ちた Expect と落ち方（`But was:` に当たる実際の値） |
| --- | --- | --- |
| FU-1 `登録` | **Red（期待で落ちる）。見込みどおり** | 一覧の `ExpectRowsAsync`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID 227351 を保存しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。**仕掛けは働いた**（`hookId` の `Assert` は通り、その先の一覧が表示された） |
| FU-1 `編集` | **Red。同じ** | 同じ形（受注 ID 227353）。`hookId` = o の `Assert` も通った |
| FU-2 `削除` | **Red。見込みどおり** | `行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。`hookId` = o の `Assert` は通った。**このため、o2 の編集の確かめには HEAD では届いていない**（DEC-ORD-93 の直しの後に書き足す） |
| FU-2 `出荷済` | **最初から通った**（見込みどおり） | — |
| FU-3 `確定`・`取消` | **Red。見込みどおり** | 一覧の `ExpectRowsAsync`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID 227427 の出荷情報を更新しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）`（`取消`は 227429・「の出荷を取り消しました。」）。**`hooked` = 1 の `Assert` は通り**、`#shipDialog` が閉じ、一覧が表示された。確定・取消の DB の在庫の `Assert` は、一覧の期待より後ろにあるので、HEAD では届いていない（直しの後に確かめる）。**`hooked` = 1 までは確かめた**が、HEAD の実行では、最初の POST が確定・取消であったことは見分けられない（早い POST で消しても `ShipNotFound` で一覧に同じ 1 行が出る）。コードの読みでは確定・取消が最初の POST（`ordtf-ship.js` 49 行は GET、55 行の送信だけが POST）。実行での確かめは段 4 で、一覧の完了の行と DB の在庫の `Assert` による |

**確かめたこと（見込みを実測で）**

- **返した 302（保存）・200 の JSON（確定・取消）にブラウザは追従した**：`FulfillAsync` で返した応答の先（詳細・編集・一覧）へ進んだ。
- **`Location` の見出しの綴り**：`Location`（`HeadersArray` を `OrdinalIgnoreCase` で探して読めた）。
- **FU-3 の最初の POST が確定・取消であること**：HEAD の実行では見分けられない（確定・取消より前に別の POST があれば、仕掛けがそこで受注を消し、確定・取消は `ShipNotFound` になって、一覧に同じ `ERR-NOTFOUND` の 1 行が出るため）。**コードの読みによる**（`wwwroot/js/app/ordtf-ship.js` 49 行のダイアログを開く処理は GET の fetch、POST は 55 行の送信だけ）。**実行での確かめは段 4 で行う**：一覧の完了の行（確定・取消が成功したときだけ出る）と、DB の在庫の `Assert`。
- **FU-2 `出荷済`は HEAD で通る**（3.1 のとおり。`LocalRedirect` の経路）。

**壊す確かめ（FU-2 `出荷済`。HEAD の `Controllers\OrdTfController.cs` の `Edit` の `carried` の取り出し〔`List<OrdTfMessageRow> carried = PopMessages(TempEditMessage);`〕を、空の一覧に一時的に替え、戻した）**

| 壊した箇所 | 落ちたケースと落ち方 |
| --- | --- |
| `carried` の取り出し（4 章の 5 行目） | FU-2 `出荷済`：`行の数が違う（期待 2：Error:他の利用者によって更新されています。最新の内容を読み込み直してください。, Error:出荷済の受注は編集できません。／実際 1：[(text-danger) 出荷済の受注は編集できません。]）`。FU-2 `削除`は、元の Red（一覧の 1 行）のまま |

戻した後：`Controllers\OrdTfController.cs` は SHA-1 が壊す前と同じ（`14fd3af8…`。`git status` に出ない）、更新時刻を今にして Web を組み直した（06:30）。**実装は変えていない**。

**全件（クラスごと。流しの前後に `db-counts.ps1`。1 つのスクリプトを 1 回だけ起動し、起動の後に重複が無いことを確かめた）**

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests` | 06:14:09〜06:18:16（4.06 分） | 93 件中 90 合格・3 失敗（FU-1 の 2 実行・FU-2 `削除`。上の期待で落ちた） |
| `OrdTfShipScreenTests` | 06:18:27〜06:20:56 | 53 件中 51 合格・2 失敗（FU-3 の 2 実行。上の期待で落ちた） |
| `OrdTfDetailScreenTests` | 06:21:09〜06:22:41 | 29 件すべて合格 |
| `OrdTfScreenTests` | 06:22:41〜06:28:26 | 106 件すべて合格 |
| `OrdTfReportScreenTests` | 06:28:26〜06:29:20 | 21 件すべて合格 |

- **揺れ 0**（期待以外の例外 0。時間切れ 0。ログインの接続拒否 0）。**温め**：クラスごとの流しの最初のログインは、どの流しも時間切れにならなかった（`dotnet test` が先にビルドし、アプリを起動してから流す。Web は流しの前に組み直した）。
- 件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）は、どの流しの前後も始めの値どおり（壊す確かめの前後も）。テストが作った行の取り残しは無い。
- **ほかのテストのプロセス**（`iisexpress`・`testhost`・`vstest.console`）：流しの前後は 0 件（外のリポジトリのものも無かった）。流しの間は、自分の `dotnet test`・`vstest.console`・`testhost`・アプリ（`MVC_Sample.exe`）だけで、重なり 0。

### 3.6 段 4 の結果（Green。2026-12-07 06:53〜07:23。実装は `Controllers\OrdTfController.cs` の `Detail`・`Edit`。計画：[docs/plan/test3-testfirst-OrdTfShipFollowup-mvc-core.md](../plan/test3-testfirst-OrdTfShipFollowup-mvc-core.md)。動いた ASP.NET Core は 10.0.15）

- 直し：`Detail` の `ERR-NOTFOUND` で、`TempDetailMessage` を読んで情報の行だけ `TempMessage` へ積み直し、`TempData.Remove(TempDetailMessage)`（DEC-ORD-91・92）。`Edit` は `PopMessages(TempEditMessage)` の直後に `TempData.Remove(TempEditMessage)`、`ERR-NOTFOUND` の分岐で `carried` を `TempMessage` へ積み直す（DEC-ORD-93）。テスト・ビュー・B層は変えていない。
- **FU-2 `削除`は o2 の編集まで届いて通った**。FU-3 `確定`・`取消`は、DB の在庫の `Assert`（確定 P1 = 7・P2 = 3、取消 P1 = 10・P2 = 5）と一覧の完了の行まで通った（**最初の POST が確定・取消だったことの、実行での確かめ**）。
- **全件（クラスごと。流しの前後に `db-counts.ps1`。1 つのスクリプトを 1 回起動し、重複が無いことを確かめた）**

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests`（1 回目） | 06:53:12〜06:57:29 | 93 件中 92 合格・1 失敗：**揺れ（テストの側）**。既存の `保存_登録の後に詳細を再読み込みしても二重登録しない`：`RegisterAsync` の `#detailList` が 5000ms 見えず（`PlaywrightException : Locator expected to be visible`）。登録画面のままで、aria snapshot の 2 行目の単価の欄に「単価は必須です。」（下の原因） |
| `OrdTfShipScreenTests` | 06:57:29〜06:59:50 | 53 件すべて合格（FU-3 の 2 実行を含む） |
| `OrdTfDetailScreenTests` | 06:59:50〜07:01:21 | 29 件すべて合格 |
| `OrdTfScreenTests` | 07:01:21〜07:07:01 | 106 件すべて合格 |
| `OrdTfReportScreenTests` | 07:07:01〜07:07:56 | 21 件すべて合格 |
| `OrdTfEditScreenTests`（2 回目） | 07:08:15〜07:12:06 | 93 件中 92 合格・1 失敗：**FU-1 `登録`**。`#orderList` が 5000ms 見えず。同じく登録画面のままで、2 行目の単価の欄に「単価は必須です。」 |
| `OrdTfEditScreenTests`（3 回目） | 07:12:25〜07:16:20 | 93 件中 92 合格・1 失敗：**FU-1 `登録`**（同じ） |
| FU の 6 実行だけ（絞り） | 〔`保存_成功の後に詳細の表示で`の 2 実行〕 | 2 実行とも合格（単独では通る） |

- **揺れの原因（テストの側。実装ではない）**：`FillRegisterAsync` の 2 行目は、`LineSelectAsync(1, c.P2)` で商品を選んだ後、**単価の自動入力（商品情報の取得）を待たずに**保存を押す。取得が間に合わないと、単価が空のまま保存され、`単価は必須です。` の検証エラーで登録画面に留まる。既存の `二重登録しない`（`RegisterAsync` 経由）にも同じ競合があり、負荷の高い全件の流しでだけ出る（FU-1 `登録`の保存の前に、仕掛けの `RouteAsync` が挟まるが、これが原因とは限らない）。**テストは段 4 では変えられない**ので、司令役が決める（直す案：`FillRegisterAsync` の末尾で、2 行目の単価の欄が空でなくなるのを `Expect` で待つ。**期待値の変更ではない**が、テストの変更）。
- 件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）は、どの流しの前後も始めの値どおり。取り残しは無い。**ほかのテストのプロセス**（`iisexpress`・`testhost`・`vstest.console`）：流しの前後は 0 件、流しの間は自分のものだけ（重なり 0）。**温め**：どの流しも最初のログインは時間切れにならなかった。

**壊す確かめ（4 章の 1〜4 行目。直した実装を 1 か所ずつ、その行だけ `;` に替えて一時的に壊し、戻した。FU の 6 実行だけを流した。戻した後は元と同じ〔`cmp`〕で、更新時刻を今にして組み直した）**

| # | 壊した箇所（行） | 落ちたケースと落ち方（`But was:` に当たる実際の値） |
| --- | --- | --- |
| 1 | `Detail` の情報の行を `TempMessage` へ積む行（401 行） | FU-1 `登録`・`編集`、FU-3 `確定`・`取消`の 4 実行：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID 236440 を保存しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）`（`確定`は 236441「の出荷情報を更新しました。」、`取消`は 236443「の出荷を取り消しました。」）。FU-2 の 2 実行は通る |
| 2 | `Detail` の `TempData.Remove(TempDetailMessage)`（403 行） | 同じ 4 実行：一覧の 2 行は通り、o2 の詳細で `行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 236450 を保存しました。]）`（`編集`は 236452、`確定`は 236453「の出荷情報を更新しました。」、`取消`は 236455「の出荷を取り消しました。」） |
| 3 | `Edit` の `carried` を `TempMessage` へ移す行（553 行） | FU-2 `削除`だけ：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`（FU-2 `出荷済`・FU-1・FU-3 は通る） |
| 4 | `Edit` の `TempData.Remove(TempEditMessage)`（541 行） | FU-2 `削除`だけ：一覧の 2 行は通り、**o2 の編集で `行の数が違う（期待 0：／実際 1：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。]）`**（FU-2 `出荷済`は通る。`LocalRedirect` の経路は `Keep()` されない） |
| 5 | `carried` の取り出し | 段 2 で、HEAD の実装を壊して確かめた（3.5） |

- 壊す確かめの 1 回目（3 行目だけが有効）は、正規表現の `.` を含む行で `sed` の置換が当たらず、1・2・4 行目は壊れていないコードを流して通った（`touch` はしたが、置換前後の `diff` が空）。行番号で置換し直して 1・2・4 をやり直した（上の表。`diff` が 1 行の置換になることを確かめた）。

## 4. 壊す確かめ（段 2・段 4。実装を 1 か所ずつ壊して落ちることを確かめ、戻す）

**段 2**（HEAD で通る見込みの FU-2 `出荷済`は、`carried` の取り出しを壊す確かめだけ。下の表の 5 行目）。**段 4 の直しの後**に、直した実装を 1 か所ずつ一時的に壊し、壊した箇所・落ちたケース・**落ち方の例（`But was:` など実際の値）**・戻した後の結果を報告に書く。戻したファイルは更新時刻を今にしてから組み直して流す。

| 壊す箇所（`Controllers\OrdTfController.cs`） | 壊し方 | 落ちる見込みのケースと落ち方 |
| --- | --- | --- |
| `Detail` の `ERR-NOTFOUND`（一覧へ移す処理） | 情報の行を `TempMessage` へ積む処理を外す（取り出しは残す） | FU-1 `登録`・`編集`、FU-3 `確定`・`取消`：一覧の `ExpectRowsAsync` が行の数で落ちる（期待 2／実際 1） |
| `Detail` の `ERR-NOTFOUND`（持ち越し） | `TempData.Remove(TempDetailMessage)` だけを外す（一覧へ移す処理は残す） | FU-1 `登録`・`編集`、FU-3 `確定`・`取消`：一覧は 2 行で通り、**o2 の詳細の `#messageArea` に情報の行が残って**落ちる（`ExpectNoRowsAsync`。`行の数が違う（期待 0：／実際 1：[(text-info) …]）`） |
| `Edit` の `ERR-NOTFOUND`（DEC-ORD-93） | `carried` を `TempMessage` へ移す処理（`ERR-CONFLICT` の行）を外す | FU-2 `削除`だけが落ちる：一覧の行の数（期待 2／実際 1） |
| `Edit` の `ERR-NOTFOUND`（持ち越し） | `TempData.Remove(TempEditMessage)` だけを外す（`carried` を一覧へ移す処理は残す） | FU-2 `削除`だけが落ちる：一覧の 2 行は通り、**o2 の編集の `#messageArea` に `MsgConflict` が残って**落ちる（`行の数が違う（期待 0：／実際 1：[(text-danger) 他の利用者によって更新されています。…]）`） |
| `Edit` の `carried` の取り出し（`LocalRedirect` の経路の回帰） | `PopMessages(TempEditMessage)` を呼ばない（`carried` を空の一覧にする） | FU-2 `出荷済`：詳細に `MsgConflict` が出ず 1 行で落ちる。FU-2 `削除`：一覧が `ERR-NOTFOUND` の 1 行で先に落ちる（落ちた位置を書く） |

## 5. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜94）・`Common.md`（DEC-CMN-01〜15）から、保存の完了・確定・取消の完了・`ERR-NOTFOUND`・`ERR-CONFLICT`・TempData の残りに触れるものを見た。

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま | 全ケース（0 章の文言） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | FU-1・FU-2 `削除`・FU-3（`#CustomerID` = K） |
| DEC-ORD-34 | 保存の `ERR-CONFLICT`：入力を捨てて DB の最新を再表示 | FU-2（前提。保存が `ERR-CONFLICT` になること） |
| DEC-ORD-35 | 保存の完了メッセージは情報 | FU-1（`InfoRow`） |
| DEC-ORD-52 | 出荷ダイアログの `ERR-NOTFOUND` の戻り先 | FU-3 の戻り先の根拠（確定・取消そのものが `ERR-NOTFOUND` のケースは既存の `確定_消されていたら一覧へERR_NOTFOUND` ほか） |
| DEC-ORD-55 | 出荷の完了メッセージは情報 | FU-3（`InfoRow`） |
| DEC-ORD-87 | 保存の `ERR-CONFLICT` の再表示で出荷済になっていたら、詳細へ戻し 2 行（順は問わない） | FU-2 `出荷済` |
| DEC-ORD-91 | 出荷の確定・取消の後に受注が消えていたら、`ERR-NOTFOUND` と完了の 2 行 | FU-3 |
| DEC-ORD-92 | 登録・編集の保存の後に受注が消えていたら、`ERR-NOTFOUND` と保存の完了の 2 行 | FU-1 |
| DEC-ORD-93 | 編集の保存が `ERR-CONFLICT` になり、最新の再表示の前に受注が消えていたら、`ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行（順は問わない） | FU-2 `削除` |
| DEC-ORD-94 | 詳細へ戻すエラー（保存の `ERR-CONFLICT` から出荷済で詳細へ戻したが、詳細の表示で受注が消えていた）の扱い：一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` の 2 行、編集を開いた時点の出荷済から来たなら `ERR-NOTFOUND` だけ（出荷済のエラーは出さない） | **この回の範囲外**（対象の仕様のとおり、次の回の候補で、3 ケース共通。**ケースを足さない・直さない**）。ケース 2 では `Detail` の `ERR-NOTFOUND` の直し（3.2 の 1）は情報の行だけを移し、エラーの行を捨てる（今と同じ）。DEC-ORD-94 のケースは、次の回で 3 ケースにそろえて足す |
| DEC-ORD-30・33・43・44・82〜84・88〜90 | 登録・編集の決定（項目の文言・出荷先の上書きの確認・在庫超過の警告・単価の＊・廃番の選択など） | 当たらない |

## 6. 仕様の決定（人に上げるものは無い）

**無し**。DEC-ORD-91・92・93 が、この回のケースの期待を決めている（本文・決定記録に食い違いは無い）。DEC-ORD-94 は範囲外（5 章）。持ち越しの直し（`TempData.Remove`）は画面の結果が仕様どおりになるための実装の決定で、仕様の決定ではない。

## 7. 段 1 の結果

- 足すケース：**E2E 3 メソッド**（`OrdTfEditScreenTests` に FU-1・FU-2、`OrdTfShipScreenTests` に FU-3。FU-1・FU-2・FU-3 とも TestCase で 2 実行ずつ。実行数は計 6）。既存のケースの変更は無い（期待値の変更は無い）。B層のテストは足さない。
- 仕様の決定：なし。
- 実装の決定：仕掛けは DB の削除だけを行い、後片付けは `CleanUp` に任せる（`TestData.Track` が無い）。`Detail` の `ERR-NOTFOUND` の直しは情報の行だけを移し（DEC-ORD-94 は範囲外）、`Detail`・`Edit` の `ERR-NOTFOUND` の分岐で読んだ後に `TempData.Remove` で消す（`Keep()` で残るため。3.1）。
- 申し送り（ケース 2 の段 2〜4 へ）：段 2 の最初に、**仕掛けを通しても運ぶ TempData（Cookie）が届くか**を、消すのを止めた一時的な流しで確かめる（3.4。結果と戻したことを 3 章に書く。届かなければ止まって報告）。あわせて仕掛けの実測（`FulfillAsync` の応答にブラウザが追従するか・`Location` の綴り・FU-3 で最初の POST が確定・取消か）を 3 章に書く。持ち越しの型は **`Edit`・`Detail` の `ERR-NOTFOUND` の分岐にある**（3.1。実物で確かめた）ので、段 4 の直しは `TempData.Remove` を含む。FU-2 `出荷済`は `LocalRedirect` の経路の回帰の確かめ。
- 規約（`cmn-framework.md`）・本文・決定記録の変更は無い（食い違う点も見つからなかった）。

## 8. 終わりの直し：テストの待ちの不足（2026-12-07。決定のレポートの終わり 2。期待を確かめる行は変えていない。待ちを足しただけ）

段 4 で見つかった揺れ（3.6）の原因は、`FillRegisterAsync` が 2 行目の商品を選んだ後、**単価の自動入力（商品情報の取得）を待たずに保存を押す**ことだった。`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs` の `FillRegisterAsync` の末尾に、`await Expect(Row(1).Locator(".line-unitprice")).Not.ToHaveValueAsync("");` を足した（期待を確かめる行は変えていない。既存の `二重登録しない`・FU-1 `登録`の両方に効く）。ケース 1 の同じ型の洗い出しは、ケース 1 の 8 章。

**流した結果**（`OrdTfEditScreenTests` の全件を 2 回。1 つのスクリプトを 1 回起動し、重複が無いことを確かめた。流しの前後に `db-counts.ps1`：どちらも始めの値どおり）：1 回目 07:45:55〜07:50:04、2 回目 07:50:04〜07:54:13。**どちらも 93 件すべて合格**（3.6 では 3 回とも 1 件落ちていた）。揺れ 0。ほかのテストのプロセス（`iisexpress`・`testhost`）：流しの前後は 0 件、重なり 0。
