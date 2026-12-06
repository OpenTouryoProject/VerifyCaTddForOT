# テスト仕様：出荷ダイアログの 19 回目の申し送りの片付け・ケース 1（MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@46c2472（ブランチ proxy/ord-management。348509b からの差分は決定記録 DEC-ORD-93 の追加だけ〔`LLD/Decisions/Orders.md`・`LLD/Decisions.md` の件数。本文の変更は無い〕。決定記録 `LLD/Decisions` を含む。本文 `HLD/Common.md` 7 節・`LLD/EventSpec/Orders.md`〔`EV-ORD-201`・`301`・`308`〕と、決定記録 `LLD/Decisions/Orders.md`〔DEC-ORD-28・34・35・52・87・91・92・93〕を合わせて読んだ）。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT@ad944bb）の「画面共通」（同時に当たるメッセージをすべて出す）・「MVC」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfShipFollowup](./test3-testfirst-OrdTfShipFollowup.md) の「直す範囲」の **1（DEC-ORD-92 のケース）と 3（`Edit` の TempData の残り）。2 はケース 2 の回**。
写し元（期待は仕様と規約から起こし、写したものは 1.1 の表で 1 件ずつ突き合わせた）：[出荷ダイアログ ケース 1](./test3-testfirst-OrdTfShipCase13-mvc-tests.md) の `SH-54`（確定・取消の後に受注が消えたとき。DEC-ORD-91）と、[登録・編集 ケース 1](./test3-testfirst-OrdTfEditCase13-mvc-tests.md) の `C-37`（保存で消されていたとき）・`C-74b`（DEC-ORD-87）。**そのケースの期待は変えない**（足すだけ）。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（この回は変えない。段 4 の終わりに `git status` で確かめる）。
- **作るもの**：E2E `MVC_Sample\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス）に `FU-1`（`登録`・`編集`の 2 実行）・`FU-2`（`削除`・`出荷済`の 2 実行）を足す（2 章）。**既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない）。
- **直す実装（段 4）**：`Controllers\OrdTfController.cs` の `Edit`（GET）の `ERR-NOTFOUND` の分岐で、運んだ `ERR-CONFLICT` を一覧へ移す（DEC-ORD-93。**必ず直す**）。**古い行の持ち越しの直し（`TempData.Remove(TempEditMessage)`）も行う**（FU-2 `出荷済`が段 2 で落ちたので。3.2）。計画（段 3）に両方の直しを書く。FU-1 は、今の作りが満たす見込み（Red にならない。3 章）。
- **テストのプロジェクト・アプリの起動・ログイン・ブラウザ**は登録・編集の前の回のとおり（`AppHost`・`TestData`・`MessageRows`・`Ctx`・`NewCtx`・`NewEditOrder`・`FillRegisterAsync`・`ListSearchAsync`・`SetAsync`・`ClickAsync`・`ExpectRowsAsync`・`ExpectNoRowsAsync` は作成済み。**新しいプロジェクトは作らない**）。E2E の日付は 2198 年。`[SetUp]` でログイン、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。**操作の前に `Expect` で要素を待つ**。確認ダイアログは使わない（この回のケースに確認は出ない）。
- **`TestData` に足すものは無い**（`NewOrder`・`NewDetail`・`BumpOrder`・`ShipOrder`・`DeleteOrder`・`Track`・`CleanUp` で足りる。確かめた）。`OrdTfEditScreenTests` に private で足す部品は `RowOf(orderId)`（`#orderList tbody tr` のうち、`td:first-child a:text-is('<id>')` を持つ行。`OrdTfShipScreenTests` の同名と同じ）と、仕掛け（2.3）だけ。
- **データを書き換えるテスト**：**テストが作った顧客・担当者・配送業者・商品・受注だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。FU-1 `登録`が画面の保存で作る受注は、**仕掛けの中で `data.Track(id)` に記録し**、テストが消す（顧客 K の受注として `CleanUp` も消す。二重の守り）。落ちても `TearDown` の `CleanUp` で消える。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と終わりが違えば止まって報告（受注 ID の最大は比べない）。**段 1 は流さない**。接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）：`MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`「他の利用者によって更新されています。最新の内容を読み込み直してください。」・`MsgShipped`「出荷済の受注は編集できません。」（いずれも `OrdTfEditScreenTests` に定数がある）・保存の完了「受注 ID nnn を保存しました。」（`EV-ORD-308` 手順 6）。

## 1. 契約と突き合わせ

### 1.1 写し元との突き合わせ

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| `SH-54`：確定・取消の POST（Ajax）を `page.RouteAsync("**/*")` で捕まえ、`FetchAsync`（コミット）→ `DeleteOrder` → `FulfillAsync` | **同じ形（保存の POST そのものを捕まえる）**。保存はフォームの送信（302）だが、**遷移先の GET を route で捕まえる作りは使えない**（Chromium 系の Playwright はリダイレクトで続く要求を route に回さない。Playwright 1.63.0 同梱の `coreBundle.js` 36250〜36260 行。E2E は `Channel = "msedge"`）。POST の最初の 1 回を `FetchAsync(MaxRedirects = 0)` でコミットさせ、`Status` が 302 で `Location` が期待の URL に合うときだけ id を読んで消し、`FulfillAsync` で返す。合わない応答は消さずに返す（2.3）。**ブラウザが fulfill した 302 に追従するか**は推測なので、段 2 で「仕掛けが働いた」の Assert と遷移先の画面で実測し、結果を 3 章に書く | 実装の決定（作り方だけが変わる）。順序は同じ（応答の後・遷移の前） |
| `SH-54` の期待：エラー → 情報の 2 行（`確定`は「…の出荷情報を更新しました。」） | **変える**：情報の行は保存の完了「受注 ID nnn を保存しました。」。エラー → 情報の 2 行 | DEC-ORD-92（DEC-ORD-91 と同じ扱い）・`EV-ORD-308` 手順 6 |
| `SH-54`：o2（同じ K の別の受注）の詳細を開く → `#messageArea` が空 → `#btnBack` → 一覧の `#messageArea` も空 | **同じ形**（FU-1 に `#btnBack` の後の一覧の `#messageArea` が空を足す）。さらに、**o2 の `#btnEdit`（編集画面）の `#messageArea` も空**を足す（DEC-ORD-92 の問い「その後に開いた詳細・編集の画面」）。FU-2 は 2.2 | 対象の仕様「あわせて、その後に開いた詳細・編集の画面に古い完了・エラーが残らない」・規約「画面共通」 |
| `SH-54`：詳細から開いたときだけ DEC-ORD-91 が当たる（一覧から開いたときは一覧に留まる） | **当たらない**：保存は、登録・編集の画面から詳細へ遷移する（`EV-ORD-308` 手順 6）ので、**起点の別（一覧から・詳細から）が無い**。一覧から登録・編集の画面へ入る道を使う | `EV-ORD-308` |
| `SH-54` の `#CustomerID` = K（保持された一覧状態） | **同じ**（`#CustomerID` = K・`#totalCount` =「全 1 件」） | DEC-ORD-28・52 |
| `C-37`：保存で消されていたら一覧へ ERR-NOTFOUND（`DeleteOrder` を保存の前に行う。保存の中の `ERR-NOTFOUND`） | **別のケース**：C-37 は保存そのものが `ERR-NOTFOUND`（更新されない）。FU-1 は**保存が成功した後**に詳細の表示で消えていた場合 | `EV-ORD-308` 手順 4-2・手順 6 と `EV-ORD-201` 手順 1 は別の分岐 |
| `C-74b`：`ERR-CONFLICT` の後に出荷済 → 詳細に 2 行（`ExpectRowsAsync`。`OpenEditChangeAndShipAsync` で `ShipOrder` を保存の前に行う） | FU-2 `出荷済`は、**C-74b と同じく `ShipOrder` を保存の前に行い、仕掛けは使わない**（サーバの経路は同じ）。詳細の 2 行は同じ期待に、次の画面（一覧・o2 の詳細・編集）に古い行が残らない確かめを足す。C-74b は変えない | DEC-ORD-87。仕掛け（POST の捕まえ）は、保存の後に受注を**消す**必要がある `削除`だけに使う（出荷は保存の前でも、サーバの経路が同じ） |

### 1.2 登録・編集の両方に当てる（対象の仕様の「段 1 で決める」）

**決めた：FU-1 は登録（新規）と編集の両方に足す**（`TestCase`：`登録`・`編集`）。
根拠：`EV-ORD-308` の手順 5（コミット）・6（完了メッセージ・`SC-ORD-02` へ遷移）は、登録モード（手順 3）・編集モード（手順 4）に共通で、DEC-ORD-92 の問いも「受注詳細（登録・編集）の保存」。実装の側でも `Save` の成功は 1 本（`PushRow(TempDetailMessage, …)` → `RedirectToDetail`）で、登録・編集で分かれない。**登録だけ・編集だけにすると、片方が壊れても通る**（例：登録の保存だけ完了を別の入れ物で運ぶ作りにされる）。2 つとも、これは仕様の決定ではない（決定記録・本文が既に決めている適用範囲）。

### 1.3 テストが固定する契約（実装の決定。振る舞いは変えない）

| 対象 | 指定 |
| --- | --- |
| 戻り先 | 保持された一覧状態の一覧（`#orderList` が見え、`#orderId` は無い。`#CustomerID` = K・`#totalCount`）。DEC-ORD-28 |
| 一覧の `#messageArea` | **FU-1：エラー → 情報の 2 行**（`ExpectRowsAsync(…, ErrorRow(MsgNotFound), InfoRow("受注 ID <o> を保存しました。"))`。種類は行ごとの class。順は規約どおり〔エラーが先〕）。DEC-ORD-92 |
| 運び方・入れ物 | **固定しない**（`TempData` でも Session でも、画面の結果だけを見る）。**次の画面（o2 の詳細・編集）に古い行が残らないこと**だけを期待にする |
| 遷移の仕掛け | 2.3 |

## 2. ケース

### 2.1 DEC-ORD-92（FU-1）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-1 | 保存_成功の後に詳細の表示で受注が消されていたら一覧にERR_NOTFOUNDと保存の完了が出て次の画面に残らない（TestCase：`登録`／`編集`） | EV-ORD-308 手順 6, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-35（保存の完了は情報）, DEC-ORD-92, 規約：画面共通（同時に当たるメッセージをすべて出す。当たらないメッセージは出さない） | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）と、**同じ K の別の受注 o2**（`data.NewOrder(customerId: c.K, orderDate: 2198/03/02, requiredDate: 2198/12/31)`。明細なし）。**`編集`だけ**：編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)` の明細 1 行。未出荷） | ① `ListSearchAsync(c.K)` → o2 の行が見えるのを待つ（`RowOf(o2)` が `ToBeVisibleAsync`。一覧状態が保持された後に次へ進むため）。② `登録`：`FillRegisterAsync(c)`（`/OrdTf/Edit?mode=new` を開き、顧客・担当者・配送業者・日付・送料・明細 2 行を入れる）。`編集`：`RowOf(o)` の受注 ID のリンク → `#orderId` = o → `#btnEdit` → `#Freight` を `7` に変える（`SetAsync`）。③ **仕掛けを仕込む**（2.3。保存の POST を捕まえ、`Location` が `/OrdTf/Detail?id=<n>` のとき、その受注を消す。**`登録`は `<n>` を `data.Track` に記録**）。④ `#btnMain1`（保存）を押す | **（保存は成功し、詳細の表示で受注が無い）**：一覧が表示される（`#orderList` が見え `#orderId` は無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), InfoRow("受注 ID <o> を保存しました。"))` の 2 行（`<o>` は、`編集`は o、`登録`は仕掛けが `Location` から読んだ ID。**仕掛けが働いたこと**を `Assert`：読んだ ID が正の整数で、`編集`は o と一致）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面に古い完了・エラーが残らない**：`RowOf(o2)` のリンク → 詳細（`#orderId` = o2）が表示されたら `#messageArea` が空（`ExpectNoRowsAsync`）→ `#btnBack` → 一覧が表示されたら `#messageArea` が空（`ExpectNoRowsAsync`。SH-54 と同じ形）→ `RowOf(o2)` のリンク → 詳細 → `#btnEdit` → 編集画面（`#CustomerID` が見え `#orderId` = o2）が表示されたら `#messageArea` が空（`ExpectNoRowsAsync`） |

### 2.2 `Edit`（GET）の TempData の残り（対象の仕様の 3。FU-2）

**FU-2 は「再現するケース」**（**DEC-ORD-93 の一覧の 2 行の直しと、古い行の持ち越しの直しの両方を行う**。FU-2 `出荷済`が段 2 で落ちて持ち越しが出たので。3.2）。保存の `ERR-CONFLICT` が運んだ行（`TempEditMessage`）を `Edit`（GET）が読んだ後、出荷済（詳細へ）・削除（一覧へ）でリダイレクトするとき、その行が次の画面に出うるかを見る。

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-2 | 保存_ERR_CONFLICTの後の編集の読み込みで受注が消えるか出荷されても古いERR_CONFLICTが次の画面に残らない（TestCase：`削除`／`出荷済`） | EV-ORD-308 手順 4-2（`ERR-CONFLICT`）, EV-ORD-301 手順 3-1（`ERR-NOTFOUND`）・手順 3-2（出荷済）, 共通仕様 7 節, HLD/Common.md 4 節（種類の区別）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-34, DEC-ORD-87, DEC-ORD-93, 規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない） | `Ctx c`・編集用の受注 o（`NewEditOrder(c)`。K。`data.NewDetail(o, c.P1, 10.00m, 1, 0f)`）・**同じ K の別の受注 o2**（FU-1 と同じ形。明細なし。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ → `RowOf(o)` のリンク → `#orderId` = o → `#btnEdit` → `#ShipCity` を `Osaka` にする（`SetAsync`）。② **他の利用者の更新**：`削除`は `TestData.BumpOrder(o, 99.00m)`（保存を `ERR-CONFLICT` にする。`RowVersion` が進む）。`出荷済`は `TestData.ShipOrder(o)`（C-74b と同じ。保存を `ERR-CONFLICT` にし、出荷済にする）。③ **`削除`だけ**仕掛けを仕込む（2.3。保存の POST を捕まえ、`Location` が `/OrdTf/Edit?mode=edit&id=<o>` のとき `TestData.DeleteOrder(o)`）。④ `#btnMain1`（保存）を押す（保存の POST は `ERR-CONFLICT` で、編集の GET へ 302 する） | **`削除`**：一覧が表示される（`#orderList` が見え `#orderId` は無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`（**エラー 2 行。順は問わない**。DEC-ORD-93。種類は行ごとの class〔エラーは `text-danger`〕で、情報・警告の行は無い）。`#CustomerID` = K・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件。**次の画面**：`RowOf(o2)` のリンク → 詳細（`#orderId` = o2）で `#messageArea` が空 → `#btnEdit` → 編集画面（`#orderId` = o2）で `#messageArea` が空（`ExpectNoRowsAsync`。`MsgConflict` が残らない）。**`出荷済`**：受注詳細が表示される（`#detailList` が見え `#orderId` = o・`#CustomerID` は無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgConflict), ErrorRow(MsgShipped))`（DEC-ORD-87 の 2 行。順は問わない）。**次の画面**：`#btnBack` → 一覧が表示され `#messageArea` が空 → `RowOf(o2)` のリンク → 詳細（`#orderId` = o2）で `#messageArea` が空 → `#btnEdit` → 編集画面（`#orderId` = o2）で `#messageArea` が空 |

- **FU-2 `削除`の一覧の 2 行は DEC-ORD-93 で決まった**（`ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行。順は問わない。種類は `HLD/Common.md` 4 節・規約「画面共通」・「MVC」）。**次の画面に残らないこと**は、規約「画面共通」（当たらないメッセージは出さない。o2 の画面に o の保存の衝突は当たらない）で決まる。
- FU-2 `出荷済`は、**仕掛けを使わず、C-74b と同じく `TestData.ShipOrder(o)` を保存の前に行う**（`BumpOrder` は要らない。`ShipOrder` も `RowVersion` を進める）。サーバの経路は、保存の POST の後に出荷されたときと同じ（保存が `ERR-CONFLICT` → 編集の GET が出荷済と分かる → 詳細へ戻る）で、`Edit` の `carried` の取り出しも同じ。仕掛け（POST の捕まえ）の不確かさを避けるため。C-74b は詳細の 2 行まで。FU-2 `出荷済`はその後の一覧・o2 の詳細・編集に古い行が残らないことを足す。C-74b は変えない。

### 2.3 仕掛け（FU-1 の 2 実行と、FU-2 `削除`。FU-2 `出荷済`は仕掛けが要らない）。`OrdTfEditScreenTests` の private

**保存の POST そのものを捕まえる**（`OrdTfShipScreenTests` の `SH-54` と同じ形）。**遷移先の GET を `page.RouteAsync` で捕まえる作りは使えない**：Chromium 系の Playwright は、リダイレクトで続く要求を route に回さない（Playwright 1.63.0 同梱の `coreBundle.js` の 36250〜36260 行：`redirectedFrom` があれば `Fetch.continueRequest`、無ければ `RouteImpl`。E2E は `Channel = "msedge"`〔`AppHost.cs`〕）ので、仕掛けが一度も呼ばれない。

```text
ハンドラ（page.RouteAsync("**/*", …)。保存を押す直前に仕込む）：
  try
    if (route.Request.Method == "POST" && Interlocked.Exchange(ref routed, 1) == 0)   // POST の最初の 1 回だけ
      IAPIResponse r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });   // サーバにコミットさせる
      if (r.Status == 302 && r.HeadersArray から Name が "Location" に StringComparison.OrdinalIgnoreCase で合う値が見つかり、それが期待の URL に合う)
         FU-1：/OrdTf/Detail?id=(数字)  →  その id を読む
         FU-2 削除：/OrdTf/Edit?mode=edit&id=<o>（id が o のときだけ）
         FU-1 登録：data.Track(id)（画面の保存が作った受注の後片付け）
         FU-1：TestData.DeleteOrder(id)（id が o2 なら消さない）／FU-2 削除：TestData.DeleteOrder(o)
         読んだ id を記録する（Assert 用：仕掛けが働いたこと）
      // Location の見出しが無い・合わない応答は、消さずにそのまま返す（辞書の添字は使わない。大文字小文字に依らず取り出す。KeyNotFoundException は catch されず、保存がタイムアウトして原因を指さないため）
      await route.FulfillAsync(new RouteFulfillOptions { Response = r });   // 応答をそのまま返す
    else
      await route.ContinueAsync();
  catch (PlaywrightException) { /* 待つ間にページが閉じた・要求が取り消された */ }
```

- **合わない応答（検証エラーの 200 など）は、消さずにそのまま返す**（`FulfillAsync`）。
- 保存の POST が 302 を返した後（コミットされた後）・遷移先の GET より前に受注が消える。URL・応答の形（Location の値）に頼るのは、id を読むためだけ。
- **ブラウザが `FulfillAsync` で返した 302 に追従するか**は推測。段 2 で、「仕掛けが働いた」の Assert と遷移先の画面（詳細・編集の GET の結果）で実測し、結果を 3 章に書く。追従しないときは、段 2 で止まって報告する（直し方は実測を見て決める）。
- 仕掛けが働かなければ（消されない）、FU-1 は詳細が表示されて「一覧が表示される」の期待で落ち、FU-2 `削除`は編集画面が表示されて落ちる（働いたことの `Assert` も別に置く）。

## 3. 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

- **FU-1 `登録`・`編集`：最初から通る見込み**（Red にならない）。根拠（コード）：`Detail`（GET）の `ERR-NOTFOUND` の分岐が、`PopRows(TempDetailMessage)` の情報の行を `TempData[TempInfo]` に移し、`TempData.Remove(TempDetailMessage)` で消してから `BackWithMessage` する（19 回目に DEC-ORD-91・92 に合わせて作った）。**HEAD で流して確かめる**。
- **FU-2：Red の見込み**（ケース 1 の HEAD で、古い `ERR-CONFLICT` が次の画面に残る見込み）。コードの根拠：`Edit`（GET）は `TempEditMessage` を `PopRows`（`TempData[key]` の読み）で取り出すが、**リダイレクトで終わる要求では、MVC 5 の `RedirectResult.ExecuteResult` と `RedirectToRouteResult.ExecuteResult` が `TempDataDictionary.Keep()`（引数なし。全キーを残す）を呼ぶ**（Microsoft.AspNet.Mvc 5.3.0 の IL で確認済み）。`Edit` は出荷済なら `RedirectToDetail`（`Redirect`）、削除なら `BackWithMessage`（`RedirectToAction`）で終わるので、読んだ `TempEditMessage` も残る。残った行は、後で o2 の `#btnEdit`（`EditStart` → `Edit(o2)`）が読むまで持ち越され、**o2 の編集画面の `#messageArea` に `MsgConflict` が出て、FU-2 の最後の確かめで落ちる**見込み（`削除`。`出荷済`は詳細向けに積み直すので詳細の 2 行は通り、`#btnBack` の後の一覧・o2 の詳細・o2 の編集のどこかで落ちる見込み）。`Detail` の `ERR-NOTFOUND` の分岐が `TempData.Remove(TempDetailMessage)` を明示しているのも、この挙動のため。**さらに、DEC-ORD-93 で一覧の期待が 2 行になったので、`削除`は、一覧の `ExpectRowsAsync` の時点で先に落ちる見込み**（HEAD の `Edit` は、取り出した `ERR-CONFLICT` の行を一覧へ移さず、一覧は `ERR-NOTFOUND` の 1 行だけ）。**合否は段 2 で流した結果で確かめる**（見込みで書かない）。落ちたら、落ち方の例（`But was:`）を書き、直し（段 4）を計画に書く。
  - **直し（この回の範囲に入る。DEC-ORD-93 の答えのとおり）**：ケース 1 の `Edit` の `ERR-NOTFOUND` の分岐で、取り出した `carried`（`ERR-CONFLICT` の行）を一覧へ移す（振る舞いが変わる。DEC-ORD-93）。**実装の決定**：今の `BackWithMessage` は一覧のエラーを 1 件（`TempError` の文字列）しか運べないので、エラーを 2 件運べるようにする（運び方は固定しない。例：行の一覧として運ぶ。計画に書く）。あわせて、読んだ `TempEditMessage` が `Keep()` で残らないように `TempData.Remove(TempEditMessage)` を足す（古い行の持ち越しの直し。**FU-2 `出荷済`が段 2 で落ちたので、段 4 で行う**。3.2）。
- **回帰として残すか（対象の仕様の「段 1 で決める」）：残す**。通る場合も、FU-2 は「保存の `ERR-CONFLICT` の後、編集の読み込みで受注が消える・出荷される」経路の後に古いエラーが残らないことを守る**唯一のケース**（C-74b は詳細の 2 行まで。次の画面を見ない。C-37 は保存そのものが `ERR-NOTFOUND` で `TempEditMessage` を使わない）。

### 3.2 段 2 の結果（HEAD の実装で流した。2026-12-07 01:33〜02:15。MVC_Sample.E2ETests・net48）

**足したケース（4 実行）**

| ケース | HEAD の結果 | 落ちた Expect と落ち方（`But was:` に当たる実際の値） |
| --- | --- | --- |
| FU-1 `登録`・`編集` | **最初から通った**（Red にならない。見込みどおり） | — |
| FU-2 `削除` | **Red（期待で落ちる）** | 一覧の `ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), ErrorRow(MsgConflict))`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。DEC-ORD-93 の 2 行が出ない（見込みどおり。HEAD の `Edit` は取り出した `ERR-CONFLICT` の行を一覧へ移さない）。**仕掛けは働いた**（`hookId` = o の `Assert` は通り、その先の一覧が表示された）。**このため、`削除`の「次の画面に古い `ERR-CONFLICT` が残らない」確かめ（o2 の詳細・編集）には、HEAD では届いていない**（DEC-ORD-93 の直しの後に、届くようになってから結果を書き足す） |
| FU-2 `出荷済` | **Red（期待で落ちる）。HEAD で通る見込みは外れた** | 詳細の 2 行（DEC-ORD-87）・`#btnBack` の後の一覧が空・o2 の詳細が空までは通り、**o2 の編集画面の `ExpectNoRowsAsync`** で `行の数が違う（期待 0：／実際 1：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。]）`。**古い `ERR-CONFLICT` が次の画面（o2 の `#btnEdit` の編集画面）に残る**。MVC 5 の持ち越し（`Edit` が `TempEditMessage` を読んでも、リダイレクトで終わる要求では `Keep()` で残る）を**実物で確かめた**（3 章の Red の見込みの根拠と一致）。直しは `Edit` で `TempData.Remove(TempEditMessage)` を足す（実装の決定。段 4） |

**確かめたこと（見込みを実測で）**

- **返した 302 にブラウザは追従した**：FU-1・FU-2 `削除`とも、`FulfillAsync` で返した 302 の先（詳細・編集の GET）へ進み、一覧に戻った。
- **`Location` の見出し**：`HeadersArray` を `OrdinalIgnoreCase` で探して読めた（`hookId` の `Assert` が通った）。実際の綴りは記録していない（綴りに依らない作りにした）。
- **FU-2 `出荷済`が HEAD で通るか**：通らない（上の表。見込みが外れた）。
- **MVC 5 の `TempData` の持ち越し**：実物で確認（FU-2 `出荷済`）。壊す確かめ 2 でも、`TempData.Remove(TempDetailMessage)` の 1 行だけで残ることを確かめた（4 章）。

**壊す確かめ（FU-1。HEAD の `Controllers\OrdTfController.cs` の `Detail` の `ERR-NOTFOUND` の分岐を 1 か所ずつ一時的に壊し、戻した。壊しは 1・2 とも FU-1 の 2 実行が落ちた）**

| 壊した箇所 | 落ちたケースと落ち方 |
| --- | --- |
| 一覧へ移す処理（`if (r.Css == OrdTfMessageRow.ClassInfo) TempData[TempInfo] = r.Text;` の行） | FU-1 `登録`：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Info:受注 ID 206447 を保存しました。／実際 1：[(text-danger) 対象のデータは存在しません。]）`。`編集`：同じ形（受注 ID 206449） |
| `TempData.Remove(TempDetailMessage);` の行だけ | FU-1 `登録`：`行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 206451 を保存しました。]）`（一覧の 2 行は通り、o2 の次の画面で落ちる）。`編集`：同じ形（受注 ID 206453） |

戻した後：`Controllers\OrdTfController.cs` は SHA-1 が壊す前と同じ（`git status` に出ない）、更新時刻を今にして再ビルドし、FU-1 の 2 実行が通ること（FU-2 の 2 実行は Red のまま）を確かめた（02:12〜02:14）。

**全件（クラスごと。流しの前後に `db-counts.ps1`）**

| クラス | 時刻 | 結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests` | 01:35:56〜01:42:51 | 94 件中 92 合格・2 失敗（FU-2 の `削除`・`出荷済`。上の期待で落ちた） |
| `OrdTfShipScreenTests`（1 回目） | 01:42:53〜01:45:26 | **揺れ（環境）**：63 件中 22 合格・41 失敗。41 件はすべて `[SetUp]` のログインの `net::ERR_CONNECTION_REFUSED`（`http://localhost:8090`。アプリの IIS Express が応答しなくなった）。期待の失敗ではないので、Red／Green の判定に使わず流し直した |
| `OrdTfShipScreenTests`（2 回目） | 02:00:10〜02:04:16 | 63 件すべて合格 |
| `OrdTfScreenTests` | 01:45:36〜01:52:32 | 85 件すべて合格 |
| `OrdTfDetailScreenTests`（1 回目） | 01:52:37〜01:57:36 | **揺れ**：35 件中 34 合格・1 失敗（`削除_削除の完了と0件の知らせが出る`：`#btnMain1` のクリックで `System.TimeoutException : Timeout 5000ms exceeded`〔`<p class="text-muted"> from <footer> subtree intercepts pointer events` の再試行の後〕。期待の失敗ではない） |
| `OrdTfDetailScreenTests`（2 回目） | 02:04:40〜02:07:09 | 35 件すべて合格 |

- 件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）は、どの流しの前後も始めの値どおり（壊す確かめの前後も）。テストが作った行の取り残しは無い。
- **ほかのテストのプロセス**（`iisexpress`・`testhost`・`vstest.console`。流しの前後のスナップショット）：このリポジトリの外の `C:\MultiPurposeAuthSite`（`testhost`・`iisexpress` 2・`dotnet`）が、作業の間ずっと動いていた（止めていない。このリポジトリのパス・`Northwind2` は使っていない）。01:33 の始めの確認では 3 つ（`iisexpress` 2・`testhost` 1）あった。**流しのスナップショット**：`OrdTfEditScreenTests` の前後・`OrdTfShipScreenTests`（1 回目）の前後・`OrdTfScreenTests` の前は 0 件。`OrdTfScreenTests` の後と、`OrdTfDetailScreenTests`（1・2 回目）・`OrdTfShipScreenTests`（2 回目）の前後は、その 3 つ（外のリポジトリのもの）。**Ship の 1 回目の接続拒否（01:43〜01:45）の最中に重なりがあったかは、前後が 0 件のため分からない**（外のプロセスが 8090 を使った証拠は無い）。

### 3.3 段 4 の結果（Green。2026-12-07 02:36〜02:54。実装は `Controllers\OrdTfController.cs` の `Edit`・`Back` と `BackWithErrors`〔新規〕。計画：[docs/plan/test3-testfirst-OrdTfShipFollowup-mvc.md](../plan/test3-testfirst-OrdTfShipFollowup-mvc.md)）

- FU-1・FU-2 の 4 実行が通った（02:36:56〜02:37:55）。テストは変えていない。
- **壊す確かめ**（直した実装を 1 か所ずつ壊し、戻した。戻した後は SHA-1 が同じで、更新時刻を今にして組み直した）：

| 壊した箇所 | 落ちたケースと落ち方（`But was:` に当たる実際の値） |
| --- | --- |
| DEC-ORD-93 の直し：`Edit` の `ERR-NOTFOUND` の分岐で、`carried` のエラー行を足す 1 行（`errors.Add(r.Text)`）を外す | FU-2 `削除`だけが落ちた（FU-1 の 2 実行・FU-2 `出荷済`は通る）：`行の数が違う（期待 2：Error:対象のデータは存在しません。, Error:他の利用者によって更新されています。最新の内容を読み込み直してください。／実際 1：[(text-danger) 対象のデータは存在しません。]）` |
| 持ち越しの直し：`TempData.Remove(TempEditMessage)` の 1 行だけを外す（DEC-ORD-93 の直しは残す） | FU-2 `削除`・`出荷済`の 2 実行が落ちた（FU-1 は通る）。どちらも一覧・詳細の 2 行などは通り、o2 の編集画面で `行の数が違う（期待 0：／実際 1：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。]）`（`TempEditMessage` を読むのは `Edit` だけなので、落ちた位置は o2 の編集画面） |

- **全件（クラスごと。流しの前後に `db-counts.ps1`）**：`OrdTfEditScreenTests` 02:40:18〜02:44:46 は 94 件すべて合格。`OrdTfShipScreenTests` 02:44:47〜02:47:41 は 63 件すべて合格。`OrdTfScreenTests` 02:47:43〜02:52:18 は 85 件すべて合格。`OrdTfDetailScreenTests` 02:52:19〜02:54:11 は 35 件すべて合格。**揺れ 0**（期待以外の例外 0）。件数はどの流しの前後も始めの値どおり。**ほかのテストのプロセス**（`iisexpress`・`testhost`・`vstest.console`）は、どの流しの前後も 0 件（段 2 の時に動いていた外のリポジトリのものも無かった）。重なり 0。

### 3.1 ケース 2・3 に同じ型があるか（対象の仕様の「段 1 で確かめる」。コードを読んだ。**各ケースの段 1 で、実物で確かめ直す**）

| ケース | `Edit` の読み込みと `ERR-CONFLICT` の運び方 | 同じ型 |
| --- | --- | --- |
| ケース 2（ASP.NET Core） | `MVC_Sample_Core\...\OrdTfController.cs` の `Edit`（GET）は `PopMessages(TempEditMessage)` を**先に取り出す**（コメント：「出荷済で詳細へ戻るときも、古い行が次の画面に残らないように」）。**Core もリダイレクトの結果（`IKeepTempDataResult`）では `TempData` を残す**（推測。読んだキーもリダイレクトで終わる要求では残る見込み） | **有る見込み（ケース 1 と同じ形）** → ケース 2 の段 1 で、実物で確かめてから FU-2 に当たるケースを起こす（ケース 2 の回）。**DEC-ORD-93 もケース 2 に当たる**（`Edit` の `ERR-NOTFOUND` の分岐で、取り出した `carried` を一覧へ移す。今は捨てている） |
| ケース 3（WebForms） | `ERR-CONFLICT` は**保存と同じ要求の中**で最新を読み直し、出荷済なら `OrdTfDetailNotice.Put`、無ければ `OrdTfListState.PutMessage` で運ぶ（`OrdTfEdit.aspx.cs` の保存の処理）。**`Edit` の読み込みが読む「保存の衝突の行」の入れ物が無い** | **無い見込み**（運ぶ入れ物が、読み込みの要求にまたがらない）。ケース 3 の回で確かめる（ケース 3 の FU-1 に当たるケースは足す）。**ただし DEC-ORD-93 は当たる**：ケース 3 の保存の `ERR-CONFLICT` で、最新の読み直しが `ERR-NOTFOUND` のとき（`fresh.ErrorFlag` の分岐）、今は `ERR-NOTFOUND` だけを積んでいる。`rv.ErrorMessage`（`ERR-CONFLICT`）も一覧のエラーに足す直しが要る（ケース 3 の回） |

## 4. 壊す確かめ（段 2・段 4。HEAD の実装を 1 か所ずつ壊して落ちることを確かめ、戻す）

FU-1 が最初から通る見込みなので、**実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめ**（TESTING.md 4 の 3）、壊した箇所・落ちたケース・**落ち方の例（`But was:` など実際の値）**・戻した後の全件の結果を、段 2 の報告に書く（FU-2 は Red の見込み。通ったときだけ 3 行目を使う）。戻したファイルは更新時刻を今にしてから流す。

| 壊す箇所（`Controllers\OrdTfController.cs`） | 壊し方 | 落ちる見込みのケースと落ち方 |
| --- | --- | --- |
| `Detail`（GET）の `ERR-NOTFOUND` の分岐（一覧へ移す処理） | `foreach` の移す処理（`TempData[TempInfo] = r.Text`）を外す | FU-1 `登録`・`編集`：一覧の `#messageArea` がエラー 1 行だけで、`ExpectRowsAsync` が行の数で落ちる |
| 同じ分岐（取り出し） | 一覧へ移した後も `TempDetailMessage` を残す（**`TempData.Remove(TempDetailMessage)` の 1 行だけを外す**。移す処理・`PopRows` は残す。リダイレクトの結果が `Keep()` で読んだキーも残すので、これだけで残る。段 2 で実測した） | FU-1：一覧は 2 行で通り、**o2 の詳細の `#messageArea` に保存の完了が残って**落ちる（`ExpectNoRowsAsync`） |
| `Edit`（GET）の `carried` の取り出し | **FU-2 `出荷済`が段 2 で通ったときに、`出荷済`の確かめが効くことを見る**（`削除`は DEC-ORD-93 で HEAD から Red の見込み）。`PopRows(TempEditMessage)` を呼ばない（`carried` を空の一覧にする） | FU-2 `出荷済`：詳細に `MsgConflict` が出ず 1 行で落ちる。FU-2 `削除`：`TempEditMessage` が残り、o2 の編集画面に `MsgConflict` が出て落ちる |

（FU-2 は `削除`・`出荷済`とも段 2 で Red だったので、この表の 3 行目は使わない。）

**DEC-ORD-93 の直し（`Edit` が運んだ行を一覧へ移す処理）を足した後**、その処理を外すと FU-2 `削除`が一覧の行の数で落ちること（`ErrorRow(MsgConflict)` が無い）を、段 4 の後に確かめる。

## 5. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜93）・`Common.md`（DEC-CMN-01〜15）から、保存の完了・`ERR-NOTFOUND`・`ERR-CONFLICT`・TempData の残りに触れるものを見た。

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま | 全ケース（0 章の文言） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | FU-1・FU-2 `削除`（`#CustomerID` = K・`#totalCount`） |
| DEC-ORD-34 | 保存の `ERR-CONFLICT`：入力を捨てて DB の最新を再表示 | FU-2（前提。保存が `ERR-CONFLICT` になること） |
| DEC-ORD-35 | 保存の完了メッセージは情報 | FU-1（`InfoRow`。情報の `text-info`） |
| DEC-ORD-52 | 出荷ダイアログの `ERR-NOTFOUND` の戻り先 | **当たらない**（出荷ダイアログの回。FU-1・FU-2 は保存） |
| DEC-ORD-87 | 保存の `ERR-CONFLICT` の再表示で出荷済になっていたら、詳細へ戻し 2 行（順は問わない） | FU-2 `出荷済` |
| DEC-ORD-91 | 出荷の確定・取消の後に受注が消えていたら、`ERR-NOTFOUND` と完了の 2 行 | **当たらない**（ケース 1 の `SH-54` が確かめ済み。FU-1 は同じ形を保存に当てる DEC-ORD-92） |
| DEC-ORD-93 | 編集の保存が `ERR-CONFLICT` になり、最新の再表示の前に受注が消えていたら、一覧に `ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行（順は問わない） | FU-2 `削除` |
| DEC-ORD-92 | 登録・編集の保存の後に受注が消えていたら、`ERR-NOTFOUND` と保存の完了の 2 行 | FU-1 |

## 6. 仕様の決定（決まった。人に上げるものは残っていない）

| # | 仕様の ID | 問い | 選択肢 | 答え | 影響するケース |
| --- | --- | --- | --- | --- | --- |
| D-1 | `EV-ORD-308` 手順 4-2（`ERR-CONFLICT`）、`EV-ORD-301` 手順 3-1（`ERR-NOTFOUND`）、DEC-ORD-87・92、規約「画面共通」の同時に当たるメッセージ | 編集の保存が `ERR-CONFLICT` になり（更新は取り消され）、最新を再表示する前に受注が消されていたとき、戻った一覧に `ERR-NOTFOUND` のエラーに加えて `ERR-CONFLICT` のエラーも出すか | 1. 両方出す（2 行）／ 2. `ERR-NOTFOUND` だけ出す／ 3. 定めない | **1（DEC-ORD-93。NorthwindDbSampleSpec@46c2472。決めた者：代行）**。戻った一覧の共通メッセージ領域に、`ERR-NOTFOUND` と `ERR-CONFLICT` のエラー 2 行（順は問わない）。この直しは、この回の範囲に入る | FU-2 `削除`（期待を 2 行に変えた）。ケース 1 の `Edit` の直し（3 章）。ケース 2・3 にも当たる（3.1） |

## 7. 段 1 の結果

- 足すケース：**E2E 2 メソッド**（FU-1・FU-2。ともに TestCase で 2 実行ずつ。実行数は計 4）。既存のケースの変更は無い（期待値の変更は無い）。B層のテストは足さない。
- 仕様の決定：6 章に 1 件（D-1。**答えが出た**：DEC-ORD-93＝両方出す。NorthwindDbSampleSpec@46c2472 に追随した）。
- ケース 2・3 への申し送り：3.1 の表。ケース 2 は FU-2 に当たるケースを足す見込み。
- 規約（`cmn-framework.md`）・本文・決定記録の変更は無い（食い違う点も見つからなかった）。

## 8. 終わりの直し：テストの待ちの不足（2026-12-07。決定のレポートの終わり 2。期待を確かめる行は変えていない。待ちと例外の扱いを足しただけ）

ケース 2 の段 4 で見つかった「選んだ後の自動入力の応答を待たずに、その欄に入れる・保存を押す」型を、ケース 1 でも直した（`MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`）。

- **B-1**：`保存_検証エラーは項目の直下と共通メッセージ領域に出て画面に留まる`（`SelectAsync("#CustomerID", c.K)` の後に出荷先名称を入れる）は、顧客情報の応答が後に届くと、入れた出荷先名称が顧客名で上書きされる。**`#customerPhone` が空でなくなる（顧客情報が入る）のを `Expect` で待ってから**出荷先名称を入れる（`NewCtx` の顧客 K は電話を持つ）。
- **同じ型の洗い出し**（`SelectAsync("#CustomerID", …)` の使用箇所を全部見た）：
  - 直した（上の 1 件）。
  - **直していない・挙げる**：`FillRegisterAsync`（830 行。顧客を選んだ後、顧客情報の応答を待たずに担当者・日付を入れて保存する。出荷先名称は入れないので、上書きで落ちる経路は無い。ただし保存される出荷先名称が自動入力の有無で変わりうる）、`保存_入力途中の日付…`の 3 件（1354・1377・1396 行付近。顧客選択の後に待たず、検証エラーを見るだけで、出荷先の値を見ない）、`FillReversedDatesAsync`（1861 行。呼び出しは 1874・1902 行）、`保存_受注日の5桁の年は形式の違反として扱い保存しない`（2090 行）。この 2 か所も、入力途中の日付と同じく、顧客情報の応答を待たないが出荷先の値を入れも読みもしないので、落ちる経路は見当たらない。ほかは、選んだ直後に自動入力の値を `Expect` で待つ（345・364・418・435 行付近）か、`ShipName` を先に入れて上書きの確認を見る（388・403 行付近）ので、型に当たらない。一覧の画面の顧客の選択（191・468 行。一覧には自動入力が無い）も型に当たらない。
  - ケース 1 の `FillRegisterAsync` は 2 行目の単価の自動入力も待っている（`ToHaveValueAsync(NumRe(20.00m))`）。ケース 2 には無かったので足した（ケース 2 の 8 章）。
- **B-2**：`HookSaveAsync` の `catch` は `PlaywrightException` だけで、ほかの例外（`Location` の解釈・DB の削除など）では route が終わらず、保存が時間切れになって落ち方が原因を指さない（段 2 のレビュー役の低）。**ほかの例外は `hookError` に控え、route を終わらせ**（`FetchAsync` の応答があれば `FulfillAsync`、無ければ `ContinueAsync`）、**`TearDown` で `Assert.Fail`**（「仕掛け（HookSaveAsync）の中で例外が起きた：…」）にする。期待は変えない。例外を起こす確かめ（壊す確かめ）はしていない（正常系が通ることだけ確かめた）。ケース 2 の `HookSaveAsync` と、`OrdTfShipScreenTests` の確定・取消の仕掛け（インライン）は同じ形の `catch` のまま（司令役が扱いを決める）。

**流した結果**（`OrdTfEditScreenTests` の全件を 2 回。1 つのスクリプトを 1 回起動し、重複が無いことを確かめた。流しの前後に `db-counts.ps1`：どちらも始めの値どおり）：1 回目 07:54:13〜07:58:44、2 回目 07:58:44〜08:03:11。**どちらも 94 件すべて合格**。揺れ 0（失敗なし）。ほかのテストのプロセス（`iisexpress`・`testhost`）：流しの前後は 0 件、重なり 0。
