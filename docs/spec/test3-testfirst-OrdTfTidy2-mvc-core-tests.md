# テスト仕様：受注管理の後の回の候補を片付ける 2・ケース 2 OrdTfTidy2（MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC。A だけ）

起こした仕様の版：NorthwindDbSampleSpec@afa8439（ブランチ proxy/ord-management。読み取りだけ）。本文 `HLD/Common.md` 7 節（`ERR-BIZ`・`ERR-NOTFOUND`）・`LLD/EventSpec/Orders.md`（`EV-ORD-308`・`EV-ORD-201` 手順 1）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-28`・`94`・`95`・`100`・`101`・`102`）を合わせて読んだ。食い違いは見つけていない。`LLD/ImplementationNotes` は読んでいない・根拠にしていない。
規約：[cmn-framework.md](./cmn-framework.md)「画面共通」（同時に当たるメッセージをすべて出す）・「MVC」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfTidy2](./test3-testfirst-OrdTfTidy2.md)（このケースは A だけ。B〔温め〕はケース 3 だけで、このケースには無い）。決定のレポート：`test3-testfirst-OrdTfTidy2-decisions.md`（司令役が書く）。
ケース 1・3 のテスト仕様：[ケース 1（MVC）](./test3-testfirst-OrdTfTidy2-mvc-tests.md)・[ケース 3（Web Forms）](./test3-testfirst-OrdTfTidy2-webforms-tests.md)（**この文書はそれらの Core 版**。ケース 1・3 で決まったこと〔D-1＝`DEC-ORD-102`・壊す確かめの形・`ExpectBackToListAsync` を使う形・根拠に `DEC-ORD-94`・`95` を入れない〕を当てた。**写して作ったところは 1 章の表で、このケースの作りと 1 件ずつ突き合わせた**）。
写し元（Core の既存）：[OrdTfMsgCarry ケース 2](./test3-testfirst-OrdTfMsgCarry-mvc-core-tests.md) の `MC-1`〜`MC-3`（詳細の表示の前に受注を消す仕掛け）・[OrdTfTidy ケース 2](./test3-testfirst-OrdTfTidy-mvc-core-tests.md) の `A-2`（出荷日だけを入れて保存し、`DEC-ORD-101` で詳細へ戻る）。**そのケースの期待は変えない**（足すだけ）。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない。B層・D層・SQL・`Shared\`・ビュー・`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない。B層のテストは足さない・流さない**（作りを変えない見込み。B層のテストはケース 1 の回で net48・net10 を流した）。
- **作るもの**：E2E `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`（既存のクラス。`MC-1`〜`MC-3` と同じクラス）に `TD-1` の 1 メソッドを、`MC-3`（クラスの最後）の直後に足す（2 章）。**既存のケースの変更は無い**（期待値の変更は無い。トレーラーは要らない見込み）。
- **テストのデータは、テストが自分で作って消す**（`TestData` と `CleanUp`。出荷日の書き換え〔`TestData.SetShippedDate`。`RowVersion` を変えない〕も、仕掛けの削除〔`TestData.DeleteOrder`〕も、テストが作った受注 o に限る）。既存の行は書き換えない。件数は流す前後に `scripts/db-counts.ps1` で確かめる（始めの値：受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。在庫の合計と未出荷が始めと同じか）。
- 設定の確かめ：このケースの期待は画面遷移の設定に依らない（メッセージの表示とリダイレクトの結果の画面だけ）。`appsettings.json` を根拠に書いた期待は無い。
- 表示の文言は仕様の文言そのまま（`DEC-CMN-01`）：`MsgShipped` =「出荷済の受注は編集できません。」（`DEC-ORD-100`・`101`）、`MsgNotFound` は `ERR-NOTFOUND` の文言（既存の定数）。

## 1. 写し元との突き合わせ（1 件ずつ）

| 写し元の項目 | この回での扱い | 理由 |
| --- | --- | --- |
| ケース 1 の `TD-1`（MVC）・ケース 3 の `TD-1`（Web Forms） | 期待は**同じ**（一覧に戻る・`ERR-NOTFOUND` の 1 行だけ・次の画面に残らない）。作りの違いだけ合わせる：Core の保存は `OrdTfController.Save`（POST）が出荷済の `ERR-BIZ`（`MsgIdShipped`）で `PushMessage(TempDetailMessage, …Error(…))` し、`RedirectToDetail`（`LocalRedirect("~/OrdTf/Detail?id=" + id)`。302）で詳細へ戻す（`OrdTfController.cs` 657〜661 行付近）。`Detail`（GET。415〜437 行付近）が `ERR-NOTFOUND` のとき、運んだ行のうち情報と `ERR-CONFLICT` だけを `TempMessage` へ移し、`TempData.Remove(TempDetailMessage)` で消してから `BackWithMessage` する | 作りの違い（実装の決定）。ケース 1・3 から期待は変えない |
| `MC-1`（Core）：`HookSaveThenEditAsync(o)`（保存の POST の後、`Edit` の GET を `context.APIRequest` で自分で行ってから受注を消す） | **使わない**。`TD-1` は `Save` が `Detail` へ**直接** 302 する（`Edit` を経由しない）ので、保存の POST の 302 を捕まえて受注を消す既存の **`HookSaveAsync(new Regex(@"/OrdTf/Detail\?id=(\d+)$"), id => id == o, id => TestData.DeleteOrder(id))`**（`FU-1`・`FU-2` が使う。`Location` が合うとき消し、`hookId` に控える。2258 行付近）がそのまま使える | 実装の決定。ケース 1 と同じ |
| `MC-1`：保存を `ERR-CONFLICT` にするため `TestData.ShipOrder(o)`（`RowVersion` が進む） | **使わない**。`TestData.SetShippedDate(o, DateTime.Today)`（出荷日だけを入れる。`RowVersion` は 1 のまま）。`ShipOrder` だと `ERR-CONFLICT` の経路（`MC-1`）になる | `DEC-ORD-100` の経路。ケース 1・3 と同じ |
| `MC-1`：`ListSearchAsync(c.K)` → `RowOf(o2)` が見える → `RowOf(o)` のリンク → `#orderId` = o → `ClickAsync("#btnEdit")` → `SetAsync("#ShipCity", "Osaka")` | **同じ**（Core の既存の部品。`routed`・`hookId` は `[SetUp]` で初期化されるので、ケース 3 のようにテストの先頭では書かない） | Core の既存の作り |
| `MC-1`〜`MC-3` の `ExpectBackToListAsync(c, o, o2, rows)`（`#orderList` が見える・`#orderId` 0 件・`hookId` = o の `Assert`・`ExpectRowsAsync(#messageArea, rows)`・`#CustomerID` = K・「全 1 件」・`RowOf(o)` 0 件・`RowOf(o2)` 1 件・`ExpectNoStaleMessagesAsync(o2, true)`） | **同じ**（`TD-1` はそれを呼ぶ。行は `ErrorRow(MsgNotFound)` の 1 行。**表示の確かめは `ToBeVisibleAsync`・`ToHaveCountAsync(0)`。`ToBeEnabledAsync` にしない**） | DEC-ORD-28・規約「画面共通」 |
| `A-2`（Core）：保存の前の状況の確かめ（`ShippedDate` が今日・`RowVersion` が 1。`TestData.GetOrder(o)`） | **入れる**（状況を作れたことの確かめ。入れないと、`RowVersion` が進んで `ERR-CONFLICT` の経路で通っても気づけない） | `A-2` の前提 |
| `A-2`：入力を 3 か所変える（`#Freight`・`.line-quantity`） | **入れない**（`#ShipCity` を `Osaka` にするだけ。`MC-1` と同じ。この回の対象は、詳細が消えていたときの一覧の表示） | 範囲 |
| `A-2`：DB が書き換わっていない確かめ（`AssertNotWritten`）・詳細の画面の確かめ | **入れない**（受注 o は仕掛けが消すので、DB の写しの比較もできない） | 範囲 |
| `HookSaveAsync` の例外の扱い（`hookError` に控え、`TearDown` で `Assert.Fail`） | **同じ**（既存の部品） | 20 回目の指摘の直し |

## 2. ケース（`OrdTfEditScreenTests` に足す。1 メソッド）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| TD-1 | 保存_出荷済のエラーで受注詳細へ戻した受注が詳細の表示で消されていたら一覧にERR_NOTFOUNDだけが出て出荷済は出ず次の画面に残らない（メソッド名はケース 1・3 と同じ） | EV-ORD-308（保存。`ERR-BIZ` の戻り先は `DEC-ORD-101`）, EV-ORD-201 手順 1（`ERR-NOTFOUND`）, 共通仕様 7 節（`ERR-NOTFOUND`・`ERR-BIZ`）, 画面遷移 F-4, DEC-ORD-28, DEC-ORD-100, DEC-ORD-101, **DEC-ORD-102**（出荷済で保存が止まり受注詳細へ戻したが受注が消えていたときは `ERR-NOTFOUND` の 1 行だけ。出荷済のエラーは出さない）, 規約：画面共通（同時に当たるメッセージをすべて出す）。**DEC-ORD-94・95 は前例であって根拠にしない** | `Ctx c`（顧客 K・商品 P1・P2・担当者・配送業者）・編集用の受注 o（`NewMsgCarryOrders` の o。K。送料 5.00・`ShipCity` = `Chuo`・`RowVersion` 1・明細 1 行。未出荷）・同じ K の別の受注 o2（明細なし。未出荷） | ① `ListSearchAsync(c.K)` → `RowOf(o2)` が見えるのを待つ（一覧状態の保持）→ `RowOf(o)` のリンク → `#orderId` = o → `ClickAsync("#btnEdit")` → `#ShipCity` を `Osaka` にする（`SetAsync`）。② **アプリの外で出荷日だけが入った状態を模す**：`TestData.SetShippedDate(o, DateTime.Today)`（`RowVersion` は 1 のまま。B層が出荷日で `ERR-BIZ` にする〔`DEC-ORD-100`〕）。③ **状況を作れたことの確かめ**（保存の前）：`TestData.GetOrder(o)` の `ShippedDate` が今日・`RowVersion` が 1。④ **仕掛けを仕込む**：`HookSaveAsync(new Regex(@"/OrdTf/Detail\?id=(\d+)$"), id => id == o, id => TestData.DeleteOrder(id))`（保存の POST の最初の 1 回を捕まえ、302 の `Location` が `/OrdTf/Detail?id=<o>` のとき受注 o を消し、その 302 をブラウザに返す。ブラウザは続けて `Detail` の GET へ進む。この GET は route に回らない〔リダイレクトで続く要求〕ので、POST で捕まえる）。⑤ `ClickAsync("#btnMain1")`（保存） | `ExpectBackToListAsync(c, o, o2, ErrorRow(MsgNotFound))`：① **一覧に戻る**：`#orderList` が見える・`#orderId` が 0 件（受注詳細が出ない）。**仕掛けが働いたこと**：`hookId` = o（保存の POST の 302 が詳細へ向いた印）。② **一覧のメッセージの行**：`#messageArea` は `ERR-NOTFOUND` のエラー 1 行だけ（**出荷済〔`MsgShipped`〕の行・情報・警告の行は無い**。`ExpectRowsAsync` が行の数まで見る。種類は行ごとの class〔エラーは `text-danger`〕）。`#CustomerID` = K・`#totalCount` =「全 1 件」・`RowOf(o)` が 0 件・`RowOf(o2)` が 1 件（保持された一覧状態。DEC-ORD-28）。③ **次の画面に消えた受注のメッセージが残らない**：`ExpectNoStaleMessagesAsync(o2, true)`（o2 の詳細・`#btnBack` の一覧・o2 の詳細・o2 の編集の 4 画面で `#messageArea` が空） |

- **どの実装でも通る期待にならないこと**：(a) 詳細を表示してしまう実装は、① の `#orderList` の待ちで落ちる。(b) 出荷済の行を一覧へ移す実装は、`ExpectRowsAsync` の行の数で落ちる。(c) 運んだ行を `TempData` に残す実装は、`ExpectNoStaleMessagesAsync` で落ちる（o2 の詳細に出荷済の行が出る）。(d) `ERR-NOTFOUND` の行を出さない実装は、行が無くて落ちる。
- **仕掛けが働いたことを別に確かめる手段**：`hookId` = o の `Assert`（`ExpectBackToListAsync` の中）。働かなければ受注詳細が出て、① の `#orderList` の待ちで落ちる（`hookId` の `Assert` までは届かない）。`hookId` の `Assert` は、保存の 302 の先が詳細でなかったとき（`ERR-NOTFOUND` で一覧へ、`ERR-CONFLICT` で `Edit` へ 302 するなど）を見分ける。`ERR-CONFLICT` で `Edit` を経由して詳細へ戻る経路は、保存の 302 の先が `Edit` なので `hookId` が 0 のまま（このケースでは `RowVersion` が 1 の Assert と、仕掛けの `Location` の形でも見分けられる）。
- **メッセージの順は定めない**（規約）。この期待は 1 行だけなので順の問題は無い。

### 2.1 段 2 の確かめ方（HEAD の実装で流して確かめる。見込みで書かない）

- **`TD-1`：最初から通る見込み**（`OrdTfController.Detail` の `ERR-NOTFOUND` の分岐は、運んだ行のうち情報と `ERR-CONFLICT` だけを `TempMessage` へ移し、出荷済のエラーは移さない〔415〜437 行付近のコードを読んだ〕。`DEC-ORD-102` と今の作りは一致する）。流して確かめるのは段 2。
- **壊す確かめ**（実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめ、戻す。**壊すたびに Web を `dotnet build` で組み直し、テストを壊したときは E2E も組み直す。戻したファイルは更新時刻を今にしてから流す**。結果と落ち方の例〔`But was:` など実際の値〕を 9 章に書く）：
  1. **仕掛けを外す**（テストの `HookSaveAsync` の行をコメント アウト）：受注が消えず詳細が出て、`#orderList` の待ちで落ちる。
  2. **出荷済のエラーの行を一覧へ移す**（`OrdTfController.cs` の `Detail` の `ERR-NOTFOUND` の分岐の `else if (r.Css == OrdTfMessageRow.ClassError && r.Text == OrdTfBusiness.MsgConflict) PushMessage(TempMessage, r);` の `&& r.Text == OrdTfBusiness.MsgConflict` を外し、エラーの行をすべて移す）：`#messageArea` が 2 行（`MsgNotFound`・`MsgShipped`）になり、`ExpectRowsAsync` で落ちる。
  3. **運んだ行を次の画面へ残す**（`Detail` の `ERR-NOTFOUND` の分岐の `TempData.Remove(TempDetailMessage);`〔431 行付近〕の**行を消す**。`BackWithMessage` が `RedirectToAction`〔`IKeepTempDataResult`〕で終わり、`Keep()` が**読んだキーも次の要求へ残す**ので、読んだ行を消さずに次の要求へ残す形になる。コードのコメントにも「消さないと、次に開いた詳細に古い行が出る」とある）：o2 の詳細に出荷済の行が出て、`ExpectNoStaleMessagesAsync` で落ちる（落ち方の例で、o2 の詳細に出荷済の行が出たことを確かめる）。**ケース 1 の壊し方 3（`Remove` を `Keep` に替える）・ケース 3（`Take()` の後に `Put` で戻す）の Core 版**（Core は `Remove` が「残さない」を担っているので、その行を消すのが「読んだ行を残す」1 つの手順）。
  4. **`ERR-NOTFOUND` の行を出さない**（`Detail` の `ERR-NOTFOUND` の分岐の `return this.BackWithMessage(rv.ErrorMessage, true);`〔`BackWithMessage` は `TempMessage` に行を積んで `RedirectToAction("Back")` する〕を、行を積まずに一覧へ戻す `return RedirectToAction("Back");` に替える）：行が無くて `ExpectRowsAsync` で落ちる。
  - 各壊し方で、**どのケースが落ちたか**（この回は `TD-1` だけ）と、落ち方が意図した理由（上の (a)〜(d)）であることを見る（別の理由〔`TimeoutException`・仕掛けの例外〕で落ちていないこと）。
- 全件は段 4。

## 3. 仕様の決定の候補

**なし**。A の一覧の行は `DEC-ORD-102` で決まっている。

## 4. 期待値の変更に当たるか

- `TD-1` の**追加**は当たらない（ケースの追加。`[Test]`・`[Basis]`・`Assert.`・`Expect(` の行は減らない）。既存のケース・既存の補助メソッドは変えない（`ExpectBackToListAsync` などを呼ぶだけ）。**検出器の判定は司令役が確かめる**。

## 5. 実装の決定・申告

- 実装の決定：クラスの選び方（`OrdTfEditScreenTests` の最後。仕掛け・`ExpectBackToListAsync` がここにある）、仕掛けの選び方（既存の `HookSaveAsync`。`Save` が `Detail` へ直接 302 するので `Edit` を経由する `HookSaveThenEditAsync` は不要）。
- 申告：**なし**（表に無い条件・期待を足す必要は見つかっていない。1 章の「保存の前の状況の確かめ」は写し元〔`A-2`〕の前提を表に書いたもの）。
- 作りの変更は無い見込み（段 3。`Detail` の `ERR-NOTFOUND` の分岐は `DEC-ORD-102` と一致）。

## 6. 段 1 の結果

- 足すケース：**E2E `TD-1` の 1 メソッド**（1 実行）。既存のケースの変更は無い。B層のテストは足さない。
- 仕様の決定：なし。
- 段 2 の見込み：`TD-1` は最初から通る（壊す確かめを 4 つ行う。2.1）。
- テスト・DB は流していない（段 1）。

## 9. 段 2 の結果（実測。2026-12-10 02:30〜03:04。MVC_Sample_Core.E2ETests・net10.0。`dotnet build` で Web と E2E を組み、`dotnet test MVC_Sample_Core/MVC_Sample.E2ETests/MVC_Sample.E2ETests.csproj --no-build --filter "Name~出荷済のエラーで受注詳細へ戻した" --logger "console;verbosity=detailed"`。出力は `C:\Users\nishi\AppData\Local\Temp\res\t2c_*.log` に残した）

- 足したもの：`TD-1` を `OrdTfEditScreenTests.cs` の `MC-3` の直後に足した（2 章の表のとおり。表に無い条件・期待は足していない。`[Basis]` は根拠の列と一致。差分は 26 行の追加）。作り（`MVC_Sample/`）は変えていない。
- 事前の確かめ：テストのプロセス無し（MSBuild の常駐 `dotnet.exe` だけ）。DB は始めの値。

### 9.1 A（`TD-1`）

- **HEAD の実装（作りは変えていない）で、最初から通った**（02:30:26〜02:31:12。合格 1・失敗 0。ログ `t2c_td1.log`）。
- **壊す確かめ**（各回、壊して Web と E2E を組み直し〔壊し方 1 は E2E だけが変わる〕、`TD-1` だけを流した。ログ `t2c_brk1.log`〜`t2c_brk4.log`）：
  1. **仕掛けを外す**（テストの `HookSaveAsync` の行をコメント アウト。02:31:26〜02:31:55）：落ちた。`Microsoft.Playwright.PlaywrightException : Locator expected to be visible / Error: element(s) not found / Expect "ToBeVisibleAsync" Locator("#orderList") with timeout 5000ms / waiting for Locator("#orderList")`。
  2. **出荷済のエラーの行を一覧へ移す**（`OrdTfController.Detail` の ERR-NOTFOUND の分岐で、`else if (r.Css == OrdTfMessageRow.ClassError && r.Text == OrdTfBusiness.MsgConflict) PushMessage(TempMessage, r);` の `&& r.Text == OrdTfBusiness.MsgConflict` を除く。02:48:49〜02:49:16）：落ちた。`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 2：[(text-danger) 出荷済の受注は編集できません。 | (text-danger) 対象のデータは存在しません。]）領域の文字：出荷済の受注は編集できません。対象のデータは存在しません。`。
  3. **運んだ行を次の画面へ残す**（同じ分岐の `TempData.Remove(TempDetailMessage);` の行を消す。02:49:40〜02:50:10）：落ちた。`行の数が違う（期待 0：／実際 1：[(text-danger) 出荷済の受注は編集できません。]）領域の文字：出荷済の受注は編集できません。`（o2 の画面に出荷済の行が出た。`ExpectNoStaleMessagesAsync`）。
  4. **`ERR-NOTFOUND` の行を出さない**（同じ分岐の `return this.BackWithMessage(rv.ErrorMessage, true);` を `return RedirectToAction("Back");` に。03:02:14〜03:02:45）：落ちた。`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）領域の文字：`。
  - どれも意図した理由（2.1 の壊し方 1〜4）で落ちた。
  - 壊し方 2 の 1 回目の準備（02:32 ごろ）は、起動前の確かめで外の E2E が見えたので流さずに戻した（流した回に数えない）。壊し方 4 も 02:50 前に一度、同じ理由で流さずに戻した。
- **戻したことの確かめ**：戻したファイルは更新時刻を今にして Web と E2E を組み直した（0 エラー）。`git diff -- MVC_Sample_Core/MVC_Sample` の差分は 0 行。`TEMP-BREAK` は 0 件。`git status` の変更は、`OrdTfEditScreenTests.cs`（`TD-1` の追加 26 行）と、司令役の decisions だけ。

### 9.2 戻した後の流し（`TD-1` だけ）

- 03:03:12〜03:04:03：合格 1・失敗 0（`テストの実行に成功しました。 テストの合計数: 1 成功: 1`。`TD-1` 14 s。ログ `t2c_final.log`）。

### 9.3 DB の件数・揺れ

- 件数（`scripts/db-counts.ps1`。事前・壊し方の間・最後とも）：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値どおり。残ったテストのデータは無い）。
- 揺れ：テストの揺れは無し。外の E2E（`C:\OpenTouryo` の SpRp の BrowserE2E）が繰り返し動いたので、動いているときは流さず、止まった後に流した。
