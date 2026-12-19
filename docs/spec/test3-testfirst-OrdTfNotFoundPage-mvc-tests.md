# テスト仕様：出荷ダイアログの ERR-NOTFOUND の戻りで、保持したページが無くなっている道（DEC-ORD-51・52・91）・ケース 1 OrdTfNotFoundPage（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@ea5860d（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-108`・`205`・`401`〜`404`）・`HLD/Common.md`（7 節 `ERR-NOTFOUND`）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-06`・`23`・`28`・`40`・`51`・`52`・`91`・`96`・`104`・`106`・`111`・`112`）・`LLD/Decisions/Common.md`（`DEC-CMN-08`・`17`・`20`・`21`）を合わせて読んだ（版 1520a56 から ea5860d への差分は、決定記録に `DEC-ORD-111`・`112` を足したことと、`DEC-ORD-112` の「決定」「出どころ」の書き足し（B層の返す順を含まない）だけ。この 2 つで 6 章の決定待ちが決まり、期待・ケース・壊し方は変えていない）。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」、スキル `opentouryo-test-e2e-web`（`references/break-checks.md` を読んだ）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfNotFoundPage.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は「写し元との違い」の列で 1 件ずつ突き合わせた）：39 回目の [OrdTfEditCatchup のケース 1](./test3-testfirst-OrdTfEditCatchup-mvc-tests.md)（EC-1〜EC-6＝ページが無くなる道の作り方・「前へ」と「復帰」の分け方・壊す確かめ）。ケース 5 の実装は写していない。決定のレポート：[test3-testfirst-OrdTfNotFoundPage-decisions.md](./test3-testfirst-OrdTfNotFoundPage-decisions.md)（司令役が書く）。

対象：(a) 出荷ダイアログの `ERR-NOTFOUND`（`DEC-ORD-52`）で一覧へ戻るとき、**保持したページが無くなっていたら最終ページの一覧へ戻り、エラーを出す**（`DEC-ORD-51`「ページが無くなっていれば最終ページ」。一覧から開いたもの・詳細から開いたもののどちらも `DEC-ORD-111`）。ケース 1 の `OrdTfShipScreenTests` に足す。
(b) はケース 2 だけ（この文書では作らない）。範囲外は対象の仕様のとおり（ケース 5、新しい画面、`_Layout.cshtml`・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-205`（手順 2）・`401`（手順 1）・`402`（手順 3・8・9）・`403`（手順 3・8・9）・`404`（手順 2）、`ERR-NOTFOUND`（共通仕様 7 節）、画面遷移 F-4・F-5、決定記録（`DEC-ORD-111`（出荷ダイアログの戻りの最終ページ）・`DEC-ORD-06`・`23`・`28`・`51`・`52`・`91`・`104`・`106`、`DEC-CMN-08`・`17`）。
> **決めた者**：この回で新しく決まった仕様の決定は、`DEC-ORD-111`・`DEC-ORD-112`（決めた者：代行。決定記録の「出どころ」のとおり）。それ以外の決定記録は既存。人に上げる仕様の決定は **0 件**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加だけ**（`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`）。**テストの補助のファイル（`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` など）は変えない**。足すのはテストのクラスの中の private なメソッドだけ（4.1）。新しいクラスは作らない。
- **P層・B層・SQL・`Shared\` は変えない**（対象の仕様のとおり。代行役が作りは合っている見込みと読んだ。段 1 で `Controllers\OrdTfController.cs`・`Scripts\app\ordtf-ship.js`・`Views\OrdTf\Ship.cshtml` を読み、4.2 の表のとおり、出荷の `ERR-NOTFOUND` が `Back`（一覧の復元）を通ることを確かめた。**読んだだけで、流していない**）。したがって足したテストは**最初から通る見込み**で、段 3・4 は無い見込み。最初から通ったケースは、**壊す確かめ**（`TESTING.md` 4）で、意図した行で落ちることを示す（8 章に「期待 → それを落とす壊し方」の対応を書いた）。
- 作りが合っていなかった（足したテストが落ちた）ときは、段 3・4 で直す。直す見込みの場所は `Controllers\OrdTfController.cs`（`Ship`・`ShipSave`・`ShipCancel`・`ShipNotFound`・`Detail`・`Back`）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。
- 表示のメッセージ・文言は、既存の定数を使う（`MsgNotFound`「対象のデータは存在しません。」・`MsgCancelConfirm`「出荷を取り消し、在庫を戻します。よろしいですか？」）。出荷の完了の知らせは「受注 ID nnn の出荷情報を更新しました。」・取消は「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8。`DEC-ORD-91`）。
- **データを書き換えるテスト**（受注の削除、出荷の確定・取消）は、**テストが自分で作った受注・明細・顧客・商品・配送業者だけ**を書き換える・消す。Northwind2 の既存の受注（830 件）・商品（77 件）は書き換えない。ページが無くなる道は、**テストが作った受注だけで最後のページを作る**（K の受注 41 件の最後のページの 1 件を消す。既存の受注を消してページを減らさない）。出荷の確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った商品（NP-8・NP-9 の P）で行う。後片付けは落ちても行う（`TearDown` の `CleanUp`）。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足すだけで、既存のケースの `Expect`・`Assert` は 1 行も変えず消さない。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

### 1.1 画面の id・class（新しいものは足さない）

一覧：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（検索）・`#messageArea`、一覧の行の受注 ID の `<a>`・行の `button.btn-ship`。詳細：`#orderId`・`#btnShip`・`#btnBack`・`#messageArea`。出荷ダイアログ：`#shipDialog`・`#shipShippedDate`・`#shipShipVia`・`#shipFreight`・`#shipMain1`（確定）・`#shipMain2`（取消）・`#btnShipClose`。**新しい id・class・URL は足さない**。ダイアログの要素の id はすべて `ship` で始まり（`Ship.cshtml`。`#shipOrderId` など）、一覧・詳細の `#orderId`・`#messageArea` と重ならない。

### 1.2 「ページが無くなる」の作り方（39 回目の EC-1〜EC-6 と同じ。補助のファイルは足さない）

- K（テストが作った顧客）の受注 41 件（`NewOrdersSequence(k, 41, Start2198)`。i = 1〜41、受注日 = `2198/01/01` + i 日）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。**3 ページ**：1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**。
- 「最後のページへ」（`#btnPageLast`）で「3 / 3 ページ」・「全 41 件」・1 行 = i = 1 にした後、**テストが i = 1 の受注を `DeleteOrder` で消す**（総件数 40・2 ページ）。その後に各道（4 章）で一覧へ戻る。**保持しているページは 3、取り直した総ページ数は 2**。
- 戻った一覧の「最終ページ」の確かめ（共通。4.1 の `ExpectLastPageReturnAsync`）：ダイアログが閉じている・一覧が見える・`#orderId` が無い／`#messageArea`（道ごとに 4.3 の表）／`#CustomerID` = K／**`#pageInfo` =「2 / 2 ページ」**・`#totalCount` =「全 40 件」・一覧 20 行（i = 21 から i = 2）・**`#pageNo` = `2`**（1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる。`DEC-CMN-08`：入力欄に今のページ番号を出す）。
- **保持するページ番号が 2 か所ある**（画面の hidden `PPageNo`＝「前へ」が使う／Session の一覧状態＝復帰が使う）。「最終ページ」＝保持しているページ番号も最終ページ（一覧から開いたもの・詳細から開いたもののどちらも `DEC-ORD-111`）を両方で確かめるため、各道を **TestCase「前へ」・「復帰」**に分ける（39 回目の EC-1〜EC-6 と同じ）。
  - **「前へ」**：戻った一覧の確かめの後、`#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行（i = 41 から i = 22）・`#messageArea` が空（hidden が 3 のままだと「前へ」で 2 ページ目になる。`DEC-CMN-17`：知らせは次の操作で消える）。
  - **「復帰」（手順 R）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20。i = 41 の `2198/02/11` より新しく、一覧の先頭に来る〕。総件数 60・3 ページ）→ **一覧の先頭行の受注 ID を選ぶ**（画面は 2 ページ目のままで先頭行 = i = 21。リンクは GET で Session を書き換えない）→ `#orderId` = i = 21 の受注 ID → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 60 件」・一覧 20 行（i = 41 から i = 22）・`#pageNo` = `2`・`#messageArea` が空（Session に保持したページが最終ページ〔2〕に直っていること。「3」のままの実装は「3 / 3 ページ」になる）。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけ。**既存のケースの期待を弱める・外すものは無い**。既存の `表示_消された受注は一覧へERR_NOTFOUND_一覧から`・`…_詳細から`・`確定_消されていたら一覧へERR_NOTFOUND`・`取消_消されていたら一覧へERR_NOTFOUND`・`確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない`・`閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND`（**ページが残る形**。25 件で 2 ページ目を 1 件消して「2 / 2 ページ」のまま）は触らない。段 2（足した後）に、`OrdTfShipScreenTests` の既存のケースがすべて通り続けることを、`--filter` で分けて流して確かめる（9 章）。**既存のケースの期待を弱める・外す変更が要ると思ったら、止まって理由を書く**。

## 3. 決定記録の洗い出し

| ID | 当たるか | 使うケース・理由 |
| --- | --- | --- |
| DEC-ORD-52（出荷ダイアログの表示・確定・取消で `ERR-NOTFOUND` のとき、ダイアログを閉じ、保持された一覧状態の一覧へ戻りエラーを出す。元画面が一覧なら DEC-ORD-51 の状態で再読み込み、詳細なら保持された一覧状態の一覧へ遷移） | 当たる | NP-1〜NP-6 |
| DEC-ORD-51（保持された一覧状態で再検索する。ページが無くなっていれば最終ページ〔DEC-ORD-23〕） | 当たる | NP-1・NP-3・NP-5（一覧の起点。DEC-ORD-51 は EV-ORD-108〔一覧から〕の再検索の決定。詳細の起点とページ番号の保持は DEC-ORD-111） |
| DEC-ORD-91（確定・取消が成功した後、詳細の再読み込みで受注が消えていたら、戻った一覧に `ERR-NOTFOUND` のエラーと完了の情報の 2 行） | 当たる | NP-8・NP-9 |
| EV-ORD-205 手順 2・EV-ORD-404 手順 2（閉じた後に呼び出し元〔詳細〕を再読み込みする）・DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態） | 当たる | NP-7 |
| DEC-ORD-104（詳細の読み込み・削除の `ERR-NOTFOUND` で一覧へ戻るとき、保持したページが無くなっていたら最終ページ。保持しているページ番号も最終ページ。`EV-ORD-201` 手順 1 の読み込み） | 当たる | NP-7〜NP-9（詳細の再読み込みの `ERR-NOTFOUND`。作りも `Detail`） |
| DEC-ORD-111（出荷ダイアログの表示・確定・取消の `ERR-NOTFOUND` で一覧へ戻るとき、保持したページが無くなっていたら最終ページ。保持しているページ番号も最終ページ。一覧から開いたもの・詳細から開いたもののどちらも） | 当たる | NP-1〜NP-6（表示するページは一覧の起点で `DEC-ORD-51` も） |
| DEC-ORD-23・96・106（保持したページが無くなっていたら最終ページ。対象は `EV-ORD-203`・`206`・帳票・登録・編集の戻り） | 出荷ダイアログの道は対象に含まない（`DEC-ORD-111` が同じ決めにした） | — |
| DEC-ORD-112（検証の違反と消えた受注が重なったときの先後は定めない） | 当たる（期待にしない） | ケースを作らない（4.2 の 12） |
| DEC-ORD-06・DEC-CMN-08（移動先のページが無いとき最終ページ・入力欄には今のページ番号） | 当たる | NP-1〜NP-9（`#pageNo`） |
| DEC-CMN-17（一覧へ戻ったときの知らせを次の操作で残さない） | 当たる | NP-1〜NP-9（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-CMN-20（詳細での次の操作の応答に、前の操作の完了の知らせを出さない） | 当たらない（この回は一覧への戻り） | 作成済み（`閉じる_詳細の完了の知らせは次の操作の後に残らない`） |
| DEC-ORD-40（顧客選択・商品選択の `ERR-NOTFOUND`） | 当たらない（出荷ダイアログでない） | 39 回目の EC-2・EC-3 |

## 4. 画面の E2E（足す）

### 4.1 テストのクラスに足す private なメソッド（補助のファイルは変えない）

**共通にするか写すかの決め（実装の決定）**：**`OrdTfShipScreenTests` の private なメソッドとして写す**。理由：共通のファイルに出すと、全クラスが使う補助（テストの基盤）を変えることになり、全クラスを流し直す必要が出る（`docs/plan/cmn-testfirst.md` の流し方）。39 回目も同じ理由で `OrdTfEditScreenTests` に写した（`OrdTfDetailScreenTests` の既存を変えずに）。写しは 3 つ目になる（Detail・Edit・Ship）。共通にするかは、決定のレポートの「次の回へ引き継ぐこと」に書く（この回では変えない）。写しは、**このケースの表（4.3）と 1 件ずつ突き合わせて**書く（写し元の `ExpectLastPageReturnAsync` は `#messageArea` を `MsgNotFound` の 1 行に決め打ち〔Detail〕か、あり・なし〔Edit〕で、NP-8・NP-9 の「エラーと完了の 2 行」を持てないので、行を引数で受ける形にする）。

| 足すもの（`OrdTfShipScreenTests`） | 内容 |
| --- | --- |
| `Range(List<int> ids, int topI, int bottomI)` | i 番目（1 から）の受注 = `ids[i - 1]`。新しい順（i の降順）で topI から bottomI まで（`OrdTfDetailScreenTests` の同名の写し） |
| `ExpectListAsync(IList<int> ids)` | 一覧の行数 = ids の件数・各行の 1 列目 = 受注 ID（同上の写し） |
| `OpenLastPageAsync(string k, List<int> ids)` | 既存の `ListSearchAsync(k)` → `#btnPageLast` →「3 / 3 ページ」・「全 41 件」・1 行 = i = 1（`ExpectListAsync`）まで（`OrdTfEditScreenTests.OpenLastPageAsync` の写し）。**削除の前に、戻りの確かめと同じ要素（`#pageInfo`・`#totalCount`・一覧の行）を既存の画面で読むので、読む先の確かめを兼ねる**（8 章） |
| `ClickFirstRowLinkAsync()` | 一覧の先頭行（`ListCell(0, 0)`）の受注 ID の `<a>` が見えるのを待って押す（`OrdTfDetailScreenTests.ClickOrderIdAsync(0)` の写し。既存の `RowOf(o).Locator("td:first-child a")` でもよいが、「復帰」の先頭行で使うので 1 つにまとめる） |
| `ExpectLastPageReturnAsync(string k, List<int> ids, string check, params MsgRow[] rows)` | 1.2 の共通の確かめ。先頭で `ExpectDialogClosedAsync()`（既存）・`#orderList` が見える・`#orderId` が 0 件。`#messageArea` は `rows` が無ければ空（`ExpectNoRowsAsync`）、あればその行（`ExpectRowsAsync`。`MsgNotFound` のエラー〔＋完了の情報〕）。`#CustomerID` = K・`#pageInfo`・`#totalCount`・`ExpectListAsync(Range(ids, 21, 2))`・`#pageNo` = `2`。「前へ」「復帰」は 1.2 のとおり |
| `OpenDetailFromLastPageAsync(List<int> ids)` | 最後のページの先頭行（i = 1）のリンクを押して詳細を開き、`#orderId` = i = 1 の受注 ID と `#btnShip` が活性になるまで待つ（NP-2・4・6・7・8・9 が使う。段 2 で足した。仕様の 4.1 の 5 つに加える） |
| `RouteDeleteAfterFirstPostAsync(int orderId)` | NP-8・NP-9 の route の仕掛け：`page.RouteAsync("**/*", …)` で、確定・取消の POST の最初の 1 回だけを捕まえ、サーバにコミットさせてから受注を消し、成功の応答を返す。既存の `確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない` と同じ仕掛け（`hook`・`routed`・`HookGuard` を使う。route の中の例外は `hook` に控える）（段 2 で足した） |

`NewSavableOrder`・`NewEs` などの既存の private は変えない。`Es`（`NewEs`）は使わない（K の 41 件を使うため）。

### 4.2 出荷ダイアログに関わる `ERR-NOTFOUND` の戻りの洗い出し（確かめる／代表で済ませる／作らない）

**どの道を確かめるか（選んだ理由）**：39 回目の `DEC-ORD-106` の線（入口が道ごとに別なら代表で済ませない。作りで同じ処理を通ると確かめたものだけ代表で済ませ、理由〔作りのファイル:行〕を書く）で選んだ。`Controllers\OrdTfController.cs` を読んで、出荷ダイアログに関わる `ERR-NOTFOUND` が一覧へ戻る場所を洗い出した。

| # | 道 | 入口（作りのファイル:行） | 戻りの処理 | 判断 |
| --- | --- | --- | --- | --- |
| 1 | 表示（`EV-ORD-401`）・**一覧から**（`from=list`） | `Ship`（`OrdTfController.cs:425-433`。`:430` が `ShipNotFound`） | `ShipNotFound`（`:579-583`）→ JSON の `redirect` が `Back`（`:331-366`） | **確かめる（NP-1）** |
| 2 | 表示・**詳細から**（`from=detail`） | 同じ `Ship`（`:430`）。`from` は成功のときだけ使う（`:432`）。画面の起点が詳細 | 同上 | **確かめる（NP-2）**。入口のアクションは 1 と同じだが、`DEC-ORD-52` が「元画面が一覧なら再読み込み、詳細なら遷移」と起点で書き分け、既存のページが残るケースも一覧・詳細で別（`表示_消された受注は…_一覧から`・`…_詳細から`）。起点が別なので代表にしない |
| 3 | 確定（`EV-ORD-402` 手順 3）・一覧から | `ShipSave`（`:444-463`。`:460-463` が `ShipNotFound`） | 同上 | **確かめる（NP-3）** |
| 4 | 確定・詳細から | 同じ `ShipSave`（`:462`）。`from` は `ShipNotFound` に渡らない | 同上 | **確かめる（NP-4）**。2 と同じ理由（起点が別。`DEC-ORD-52` の書き分け）。既存の確定の `ERR-NOTFOUND` は一覧からだけ |
| 5 | 取消（`EV-ORD-403` 手順 3）・一覧から | `ShipCancel`（`:510-524`。`:521-524` が `ShipNotFound`） | 同上 | **確かめる（NP-5）** |
| 6 | 取消・詳細から | 同じ `ShipCancel`（`:523`） | 同上 | **確かめる（NP-6）** |
| 7 | 閉じた後の詳細の再読み込み（`EV-ORD-205` 手順 2・`404` 手順 2。`from=detail`）で受注が消えていた | 画面の script（`ordtf-ship.js`：閉じるが `data-detail-url`＝`Detail` へ移す）→ `Detail`（`OrdTfController.cs:246-265`。`:260` が `BackWithErrors`） | `BackWithErrors`（`:384-388`）→ `Back` | **確かめる（NP-7）**。入口が `Detail` の読み込みで、1〜6 の `ShipNotFound` と別の場所 |
| 8 | 確定が成功した後の詳細の再読み込み（`DEC-ORD-91`）で受注が消えていた | `ShipSave` の成功（`:458`）→ `ShipDone`（`:567-576`。詳細なら `TempDetailMessage` に完了を積み `Detail` へ）→ `Detail`（`:260`。積んだ完了を `TempInfo` に移す `:256`） | `BackWithErrors` → `Back`（エラー＋完了の 2 行） | **確かめる（NP-8）**。完了の情報を一覧へ運ぶ行（`:253-258`）が 7 にない |
| 9 | 取消が成功した後の詳細の再読み込み（`DEC-ORD-91`）で受注が消えていた | `ShipCancel` の成功（`:519`）→ `ShipDone` → `Detail` | 同上 | **確かめる（NP-9）**。8 と同じ形で、積む側（`ShipCancel`）が別 |
| 10 | 確定・取消が成功した後の**一覧**の再読み込みで、保持したページが無くなる（受注は `ERR-NOTFOUND` にならない。一覧が再検索するだけ） | `ShipDone`（`:574-575`）→ `Back` | `Back` | **作らない（範囲外。7 章 O-1）**。`ERR-NOTFOUND` の戻りでない。`DEC-ORD-51` の別の道 |
| 11 | 閉じた後の**一覧**の再読み込みでページが無くなる（`ERR-NOTFOUND` にならない） | `ordtf-ship.js` の閉じる（`data-back-url`＝`Back`） | `Back` | **作らない（範囲外。7 章 O-1）** |
| 12 | 確定・取消が `ERR-CONFLICT`・`ERR-BIZ`・検証違反でダイアログに留まる再表示（`CallShipInit`）で、受注が消えていた | `ShipSave`（`:466-470`）・`ShipCancel`（`:527-531`）の `latest.ErrorFlag` → `ShipNotFound` | `ShipNotFound`（1〜6 と同じ関数） | **作らない**。(i) `ERR-CONFLICT`・`ERR-BIZ` の後は、B層の呼び出しと再表示の 2 回の間に受注を消す必要があり、E2E から確定的に起こせない。(ii) 検証違反の後は、起こせるが**期待にしない**（`DEC-ORD-112`：先後は定めない）。7 章 O-2 |
| 13 | 配送管理の出荷追跡画面から開いたダイアログ（`EV-ORD-401` の 3 つ目の入口） | この画面（OrdTf）に無い | — | 範囲外（OrdTf の画面でない） |

**1〜9 の 9 つを 1 本ずつケースにし、どれも代表で済ませない**。`ShipNotFound`（1〜6）は共通の関数だが、**呼び出しの場所が別**（`:430`・`:462`・`:523`）で、`Detail`（7〜9）の入口も別なので、1 か所だけ戻り先を変える変更（8 章 S-4〜S-8）に気付くには、場所ごとのケースが要る。**1 と 2、3 と 4、5 と 6 は、同じ場所を通るが起点（一覧・詳細）が別**で、`DEC-ORD-52` が起点で戻り方を書き分けているため、代表にしない（起点で戻り方を分ける実装に変わっても気付けるように）。重くなる分（受注の作成 41〜61 件）は、受注の作成だけで DB の読み書きは軽いので、許す（39 回目と同じ重さ）。**「前へ」と「復帰」の分け方（hidden と Session の 2 か所）は、各道で同じ確かめをするので、道ごとに TestCase を 2 つ**にする（9 メソッド × 2 = 18 ケース）。

### 4.3 ケース（足す）

共通の前提：`[SetUp]` でログイン（既存）、テストが作ったデータ（2198 年）を使う。K は `data.NewCustomer('K')`、`ids = data.NewOrdersSequence(k, 41, Start2198)`（`ids[0]` = i = 1）。確認ダイアログは `page.Dialog` で受けて承認する（既存。`acceptDialog = true`）。**消す受注は i = 1（最後のページのただ 1 件）**。ページが減るのは、受注を 1 件消したときだけ（既存の受注を消さない）。

| # | ケース（TestCase：前へ／復帰） | 根拠 | 前提 | 操作 | 期待 | 写し元との違い |
| --- | --- | --- | --- | --- | --- | --- |
| NP-1 | 表示_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-401 手順 1, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → **i = 1 を `DeleteOrder`**（行はまだ画面に残る）→ i = 1 の行の `button.btn-ship` が活性なのを待って押す（`Ship` の取得が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | 戻った一覧：1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**。`#CustomerID` = K（保持された一覧状態で戻る）。ダイアログは出ない | 既存の `表示_消された受注は一覧へERR_NOTFOUND_一覧から`（25 件・2 ページ目が残る。`ids[4]`）の形。違いは受注の数（41 件）と、消すのが最後のページの 1 件（ページが減る）であること。**期待（`#pageInfo`・`#pageNo` の最終ページ・「前へ」「復帰」）は仕様から起こした** |
| NP-2 | 表示_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-401 手順 1, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → 先頭行（i = 1）の受注 ID を選ぶ（詳細。`#orderId` = i = 1・`#btnShip` が活性）→ **i = 1 を `DeleteOrder`** → `#btnShip`（`Ship` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ・`#CustomerID` = K）。**詳細ではなく一覧が出る**（`#orderList` が見え `#orderId` が 0 件） | 既存の `表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から` の形。NP-1 から写し、違いは起点が詳細（先頭行のリンクで詳細へ）であること（1 件ずつ突き合わせた） |
| NP-3 | 確定_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-402 手順 3, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、配送業者 S（`data.NewShipper()`） | `OpenLastPageAsync` → `OpenRowDialogAsync(ids[0])`（`#shipDialog` が見える）→ `FillShipAsync("2198-05-01", S, null)`（出荷日は受注日 2198/01/02 以降。検証を通す）→ **i = 1 を `DeleteOrder`** → `#shipMain1`（`ShipSave` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**完了の情報は出ない**〔確定は成立していない〕）。ダイアログが閉じている | 既存の `確定_消されていたら一覧へERR_NOTFOUND`（`NewEs`・1 ページ）の形。違いは K の 41 件と最後のページの 1 件を消すこと。検証を通す入力（出荷日・配送業者）は既存の呼び方 |
| NP-4 | 確定_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-402 手順 3, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、配送業者 S | `OpenLastPageAsync` → 先頭行のリンク（詳細。`#orderId` = i = 1）→ `#btnShip`（`#shipDialog` が見える）→ `FillShipAsync("2198-05-01", S, null)` → **i = 1 を `DeleteOrder`** → `#shipMain1` → 戻った一覧で「前へ」／「復帰」 | NP-3 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ）。**詳細ではなく一覧が出る** | NP-3 から写した。違いは起点が詳細（NP-2 と同じ違い）。1 件ずつ突き合わせた |
| NP-5 | 取消_一覧からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-403 手順 3, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-51, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件。**i = 1 を出荷済にする**（`TestData.SetShippedDate(ids[0], Shipped0405)`。取消が活性になる） | `OpenLastPageAsync` → `OpenRowDialogAsync(ids[0])` → `#shipMain2` が活性なのを確かめる → **i = 1 を `DeleteOrder`** → `#shipMain2`（確認は承認。`ShipCancel` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-3 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**取消の完了の情報は出ない**） | 既存の `取消_消されていたら一覧へERR_NOTFOUND`（`NewEs`・出荷済・1 ページ）の形。違いは K の 41 件で最後のページの 1 件を消すこと |
| NP-6 | 取消_詳細からERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-403 手順 3, EV-ORD-205, ERR-NOTFOUND, F-4, DEC-ORD-52, DEC-ORD-111, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | NP-5 と同じ（i = 1 が出荷済） | `OpenLastPageAsync` → 先頭行のリンク（詳細。`#orderId` = i = 1）→ `#btnShip`（ダイアログが見える。`#shipMain2` が活性）→ **i = 1 を `DeleteOrder`** → `#shipMain2`（確認は承認）→ 戻った一覧で「前へ」／「復帰」 | NP-5 と同じ。**詳細ではなく一覧が出る** | NP-5 から写した。違いは起点が詳細。1 件ずつ突き合わせた |
| NP-7 | 閉じる_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る | EV-ORD-205 手順 2, EV-ORD-404 手順 2, EV-ORD-201, ERR-NOTFOUND, F-4, F-5, DEC-ORD-28, DEC-ORD-104, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync` → 先頭行のリンク（詳細。`#orderId` = i = 1）→ `#btnShip`（ダイアログが見える）→ **i = 1 を `DeleteOrder`** → `#btnShipClose`（詳細の再読み込みが `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | NP-1 と同じ（`#messageArea` が `MsgNotFound` の 1 行だけ。**閉じるは更新しないので、ほかの知らせは出ない**） | 既存の `閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND`（`NewEs`・1 ページ）の形。違いは K の 41 件で最後のページの 1 件を消すこと |
| NP-8 | 確定_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す | EV-ORD-402 手順 8・9, EV-ORD-201, ERR-NOTFOUND, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：同時に当たるメッセージ | K の受注 41 件、配送業者 S、商品 P（`data.NewProduct(mark: 'A', unitsInStock: 10)`）。**i = 1 に明細 1 行**（`data.NewDetail(ids[0], P, 10.00m, 1, 0f)`。在庫の引落が通る） | `OpenLastPageAsync` → 先頭行のリンク（詳細）→ `#btnShip`（ダイアログが見える）→ `FillShipAsync("2198-05-01", S, null)` → **確定の POST の最初の 1 回だけを捕まえ、サーバにコミットさせてから i = 1 を消し、成功の応答を返す**（`page.RouteAsync("**/*", …)`。既存の `確定_取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない` と同じ仕掛け。`hook`・`routed`・`HookGuard`）→ `#shipMain1` → 戻った一覧で「前へ」／「復帰」 | 1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound), (情報, 「受注 ID {ids[0]} の出荷情報を更新しました。」))` の 2 行**（エラーが先・完了が後。既存の 1518 行目のケースと同じ並び）。完了の情報が出ること自体が、確定がコミットされた前提の確かめ（成功のときだけ出る） | 既存の `確定_取消_再読み込みの前に受注が消されても…`（`NewEs`・1 ページ・消した後に別の受注の詳細へ）の仕掛けを写した。違いは K の 41 件の最後のページの 1 件を消すこと・消した後は「前へ」「復帰」で見ること（別の受注の詳細へは行かない）。route の中の例外の控え（`hook`）は既存と同じ |
| NP-9 | 取消_詳細の再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻り完了の知らせも出す | EV-ORD-403 手順 8・9, EV-ORD-201, ERR-NOTFOUND, DEC-ORD-91, DEC-ORD-104, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17, 規約：同時に当たるメッセージ | NP-8 と同じ（商品 P・i = 1 の明細）。**i = 1 を出荷済にする**（`SetShippedDate`） | `OpenLastPageAsync` → 先頭行のリンク（詳細）→ `#btnShip` → **取消の POST の最初の 1 回だけ**を NP-8 と同じ仕掛けで捕まえる → `#shipMain2`（確認は承認）→ 戻った一覧で「前へ」／「復帰」 | NP-8 と同じ（2 行）。完了の情報は「受注 ID {ids[0]} の出荷を取り消しました。」 | NP-8 から写した。違いは取消（`#shipMain2`・確認の承認・出荷済から始める・完了の文言）。1 件ずつ突き合わせた |

- **「前へ」「復帰」の確かめは、共通のメソッド 1 つ**（4.1）。NP-1〜NP-9 の期待の違いは、`#messageArea` の行（NP-1〜NP-7 は `MsgNotFound` の 1 行、NP-8・NP-9 は 2 行）だけ。
- どの道も `ids[0]` を消すが、**戻る前の保持したページは 3**（`OpenLastPageAsync` が最終ページ検索の POST で Session に 3 を保持する）。

### 4.4 数

- **追加：E2E 9 メソッド・18 テストケース**（NP-1〜NP-9 が各 2 ケース）。強める既存のメソッドは無い。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 根拠はすべて仕様の ID（`EV-*`・`ERR-*`・`DEC-*`・画面遷移 `F-*`・規約）。**仕様に無い期待は無い**。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 4.2 の 10・11（確定・取消・閉じるの**一覧**の再読み込みでページが無くなる道） | `ERR-NOTFOUND` の戻りでない（この回の範囲外）。7 章 O-1 に書いた |
| 4.2 の 12（再表示で受注が消えていた） | 確定的に起こせない／`ERR-CONFLICT`・`ERR-BIZ` の後は起こせない、検証違反の後は `DEC-ORD-112`（定めない）。7 章 O-2・O-4 |
| 出荷ダイアログの `ERR-NOTFOUND` のうち、ページが残る形 | 作成済み（上の 6 つの既存のケース。2 章） |
| 配送管理の出荷追跡画面からの入口 | この画面（OrdTf）に無い（4.2 の 13） |
| `DEC-CMN-18`（窓・ブラウザを閉じる操作）・`DEC-CMN-19`（表のセルの違反の文言） | この回の対象でない（Web のこの道に当たらない。39 回目の 3.2 で確かめ済み） |

## 6. 仕様の決定（決まった）

**人に上げる仕様の決定は 0 件。** 前の版で上げた 2 件は、代行が決めて決定記録に入った（NorthwindDbSampleSpec@caff0dd。決めた者：代行。決定記録の「出どころ」のとおり）。期待・ケース・壊し方は変えない。作るケースは、すべて根拠の ID（`EV-*`・`DEC-*`・規約）を付けられる。

### D-2 → `DEC-ORD-111`（決まった）：出荷ダイアログの `ERR-NOTFOUND` で一覧へ戻るとき、保持したページが無くなっていたら

| 項目 | 内容 |
| --- | --- |
| 決定 | 1。一覧から開いたもの・詳細から開いたもののどちらも、取り直した総ページ数の最終ページを表示し、保持しているページ番号も最終ページにする（`DEC-ORD-23`・`96`・`104`・`106` とそろえる）。テスト仕様の推奨どおり |
| 影響するケース | NP-1〜NP-6（根拠に `DEC-ORD-111` を書いた。NP-1・NP-3・NP-5 の表示するページは `DEC-ORD-51`、保持しているページ番号は `DEC-ORD-111`）。NP-7〜NP-9 は `DEC-ORD-104`・`91` |
| ケースの扱い | 根拠の列は `DEC-ORD-111` で確定。段 2 のテストの `[Basis]` に `DEC-ORD-111` を書く（`D-2` の語は使わない） |

### D-1 → `DEC-ORD-112`（決まった）：検証の違反と消えた受注が重なったとき

| 項目 | 内容 |
| --- | --- |
| 決定 | 3。どちらを先に出すかは定めない（実装に任せ、テストの期待にしない。確定・取消の両方）。テスト仕様の推奨どおり。ea5860d で書き足された：定めないのは画面がどちらを先に出すかだけで、B層の確定（`OrdTfShipSave`）は `EV-ORD-402` の手順の並びどおり検証の違反を先に返す（7 章 O-4）。 |
| 影響するケース | 無い（この回は作らない。4.2 の 12・5 章・7 章 O-2 の「期待が決まらない」は `DEC-ORD-112`＝定めない、のこと） |
| 既存のケースの確かめ | 「検証の違反の入力」と「消えた受注」が重なる形を期待にしている既存のケースが、ケース 1 の E2E に無いか調べた結果を 7 章 O-4 に書いた |

## 7. 申告（表に無い条件・期待・範囲外の気付き）

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **範囲外で見つけたこと（作らない。決定のレポートで司令役が判断する）**
  - **O-1（`DEC-ORD-51` の、出荷ダイアログの確定・取消・閉じるが成功したときの一覧の再検索で、保持したページが無くなる道）**：確定・取消の成功（元画面が一覧）と閉じる（元画面が一覧）は、保持された一覧状態で再検索し、**ページが無くなっていれば最終ページ**（`DEC-ORD-51`）。`OrdTfShipScreenTests` には、**ページが残る**形の `確定_一覧状態を保って一覧へ戻る`・`閉じる_一覧の条件_ページ_並べ替えを保って再読み込みする`（25 件・2 ページ目のまま）はあるが、**ページが無くなる**形（最後のページの 1 件が他の利用者に消され、確定・取消・閉じるの後の再検索で総ページ数が減る）は、`3 / 3`・「最終ページ」を探しても見つからない（`grep` で確かめた）。作りは `Back` を通る（`OrdTfController.cs:574-575`・`ordtf-ship.js` の閉じる＝`data-back-url`）ので、39 回目の EC-1〜EC-6 と同じ形で守られる見込みだが、E2E が無い。**この回（`ERR-NOTFOUND` の戻り）の範囲外なので作らない**。次の回に引き継ぐなら、確定・取消・閉じる（一覧から）の 3 道 × 2（前へ／復帰）。
  - **O-2（`ShipSave`・`ShipCancel` のダイアログに留まる再表示で受注が消えていた道）**：`ERR-CONFLICT`・`ERR-BIZ`（取消の「出荷されていません」）・検証の違反の後の `CallShipInit` が `ERR-NOTFOUND` になると `ShipNotFound`（1〜6 と同じ関数）へ行く（`OrdTfController.cs:466-470`・`527-531`）。`ERR-CONFLICT`・`ERR-BIZ` の後は、B層の呼び出しと再表示の間に受注を消す必要があり、E2E から確定的に起こせない（`DeleteRace` のような DB のロックの順番づけが要る）。検証の違反の後は起こせるが、`DEC-ORD-112` が先後を定めないので期待にしない（6 章）。E2E では守られていない（既存にも無い）。
  - **O-4（`DEC-ORD-112`〔定めない〕と、既存のケースの確かめ）**：検証の違反の入力と消えた受注が重なる形を期待にしている既存のケースを探した。
    - ケース 1 の E2E（`OrdTfShipScreenTests`）：`DeleteOrder` を使う 6 か所（`:573`・`:597`・`:982`・`:1252`・`:1542`・`:1596`）は、どれも入力が有効（入力なし・出荷日 `2198-05-01`・既定の送料）で、検証の違反と重ならない。検証の違反の入力（`-1`・`abc`・空の出荷日など）を使うケースは、受注を消さない。**E2E には無い**。
    - **B層のテストに 1 件ある（上げる）**：`Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` の `OrdTfShipSave_検証が先`（`[Basis("EV-ORD-402")]`）の `TestCase("deleted")`。受注を消し、出荷日を空にして `OrdTfShipSave` を呼び、`ErrorFields` が `ShippedDate`・`ErrorMessage` が `MsgNotFound` でないことを期待している（B層は検証を先にする、という期待）。`DEC-ORD-112` は「どちらを先に出すかは定めない（テストの期待にしない）」ので、この `deleted` の期待は決定と食い違いうる。`bumped`（衝突との先後。`DEC-ORD-112` の対象外）は関係しない。この回は B層を変えないので触っていない。**答え（決定のレポートの決定 3、依頼 111。決めた者：代行）：`DEC-ORD-112`（ea5860d の書き足し）の「定めない」は画面の振る舞い（ダイアログに留まるか一覧へ戻るか）の先後だけで、B層の確定（`OrdTfShipSave`）が検証の違反と受注が無いことのどちらを先に返すかは含まない（`EV-ORD-402` の手順の並びどおり、検証の違反を先に返す）。したがって `OrdTfShipSave_検証が先` の `TestCase("deleted")` は残す（期待値の変更 0。B層のテストは触らない）**。
  - **O-3（`Detail` の `ERR-NOTFOUND` が運ぶ行）**：`Detail`（`:246-265`）は、積まれた情報（完了）を `TempInfo` に移し、`ERR-CONFLICT` だけをエラーに足し、出荷済のエラーなどは移さない（`DEC-ORD-94 (ii)`・`95`）。NP-8・NP-9 は完了の情報（`DEC-ORD-91`）だけを確かめる。ほかの運ぶ行（保存の完了・保存の衝突）は 39 回目以前のケースが守る。この回の不足ではない。
- **補助を写したことの影響**：`OrdTfShipScreenTests` に `Range`・`ExpectListAsync`・`OpenLastPageAsync`・`ClickFirstRowLinkAsync`・`ExpectLastPageReturnAsync` を足す。同じ名前の写しが Detail・Edit クラスにある（Ship は 3 つ目）。共通にするかは次の回に引き継ぐ（4.1）。

## 8. 段 2 の確かめ方（予定）

- **最初から通る見込み**：NP-1〜NP-9 の 18 ケースの全部（`OrdTfController.cs` を読んで、4.2 の表のとおり、すべて `Back` を通ると確かめた。**HEAD の実装で流して確かめる。見込みで書かない**）。通らないものがあれば、作りの誤りとして段 3・4 で直す。通ったケースは、**壊す確かめで、意図した行で落ちることを示す**（`TESTING.md` 4。壊す箇所・落ちたケース・**落ち方の例（`But was:` など実際の値）**・戻した後の結果を 11 章に書いた。**壊し方が効かず別の形で壊れても「落ちた」になるので、落ち方の値が意図した壊し方の値かを見る**）。
- **壊し方を組む前に、`opentouryo-test-e2e-web` の `references/break-checks.md` を読んだ**。その決まりを、次のように使う：(1) 一覧の共通の確かめ（件数・行・ページ番号）を落とす壊し方は、**一覧へ戻る要求（`Back`）のときだけ**壊す（`OpenLastPageAsync` は `Index`・`Search`・`Move` を通り、`Back` を通らないので、前提で先に落ちない）。(2) 画面をまたいで運ぶ知らせが「次の操作で消える」ことの壊し方（S-16）は、積む側に `Keep` を当てるのでなく、**取り出し側が消さない別の置き場（Session の別のキー）に置き、次の要求が出す**形にする（`Keep` は効かない）。(3) 壊したのに通ったら、まず壊し方が効いたか（後の処理に上書きされていないか・組み直したか）を疑う。

### 8.1 期待 → それを落とす壊し方

壊すのは `Controllers\OrdTfController.cs`・`Scripts\app\ordtf-ship.js`・`Views\OrdTf\Index.cshtml` を 1 か所ずつ一時的に壊し、Web を組み直して流し、戻す（戻したファイルは更新時刻を今にして組み直す。組み立ての終了コードと `BUILD OK`／エラーの数を読んでから流す）。**足した期待のどれもが、いずれかの壊し方で落ちる**ように対応を書いた（下の表の右端の列が、期待の側から引いた結果）。

| 壊す箇所 | 壊し方 | 落ちるはずのケースと行（見込み。段 2 で実測の値に直す） |
| --- | --- | --- |
| S-1：`Back` の復元のページ | `OrdTfController.cs:362` の `this.ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo);` を `ExecuteSearch(model, 1)` にする（復元したページを使わず 1 ページ目に戻す） | NP-1〜NP-9 の 18 ケースすべて。戻った一覧の `#pageInfo`：`expected '2 / 2 ページ'／But was: '1 / 2 ページ'` |
| S-2：`Back` の hidden | `:363` の `SaveState(model)` の後に `model.PPageNo = st.PageNo;`（hidden だけ元のページ 3 を残す） | NP-1〜NP-9 の「前へ」9 ケースが、「前へ」の後の `#pageInfo`：`expected '1 / 2 ページ'／But was: '2 / 2 ページ'`。「復帰」9 ケースは通る（Session は別） |
| S-3：`Back` の Session | `SaveState` の間だけ `model.PPageNo = st.PageNo;`（`:363` の前に足して、直後に戻す。Session にだけ元のページ 3 を保持する） | NP-1〜NP-9 の「復帰」9 ケースが、足した受注の後の復帰の `#pageInfo`：`expected '2 / 3 ページ'／But was: '3 / 3 ページ'`。「前へ」9 ケースは通る |
| S-4：`Ship` の入口（NP-1・NP-2） | `:430` の `return this.ShipNotFound(rv.ErrorMessage);` を `return Json(new { redirect = Url.Action("Back") }, JsonRequestBehavior.AllowGet);` にする（`TempData` の `OrdTfBackError` に積まず、同じ戻り先〔`Back`〕へ移す。`RedirectToAction("Index")` にすると、fetch が移った先を追って一覧の HTML 全体を `#shipHost` に差し込み、`#orderList`・`#messageArea` が 2 つになって手前の確かめで先に落ちるので使わない） | NP-1・NP-2 の 4 ケースが、戻った一覧の `#messageArea`（行の数が違う：期待 1／実際 0）。ダイアログが閉じる・一覧・`#orderId` が 0 件・最終ページの手前の確かめは通る。ほかの道は通る |
| S-5：`ShipSave` の入口（NP-3・NP-4） | `:462` の `return this.ShipNotFound(rv.ErrorMessage);` を S-4 と同じ `return Json(new { redirect = Url.Action("Back") }, JsonRequestBehavior.AllowGet);` にする | NP-3・NP-4 の 4 ケースが同じ形（`#messageArea` の行の数。期待 1／実際 0） |
| S-6：`ShipCancel` の入口（NP-5・NP-6） | `:523` の同じ行を S-4 と同じ `Json(… Url.Action("Back") …)` にする | NP-5・NP-6 の 4 ケースが同じ形 |
| S-7：`Detail` の戻り（NP-7〜NP-9） | `:260` の `return this.BackWithErrors(errors);` を `return this.RedirectToAction("Back");` にする（`ERR-NOTFOUND` の分岐だけ。`TempData` のエラーに積まない。`:256` が完了の情報を `TempInfo` に移すところは残る） | NP-7〜NP-9 の 6 ケースが `#messageArea`（行の数。NP-7 は期待 1／実際 0、NP-8・NP-9 は期待 2／実際 1〔完了の情報だけ〕）。戻った一覧・最終ページの手前の確かめは通る |
| S-8：`Detail` が運ぶ完了の情報（NP-8・NP-9） | `:256` の `if (r.Css == OrdTfMessageRow.ClassInfo) TempData[TempInfo] = r.Text;` を外す（完了の情報を一覧へ運ばない） | NP-8・NP-9 の 4 ケースが `#messageArea`：`期待 2／実際 1：[(text-danger) 対象のデータは存在しません。]`（完了の行が無い）。NP-7 は通る |
| S-9：戻りの script（`#shipDialog`・`#orderList`・`#messageArea`） | `ordtf-ship.js` の `handle` の `if (j && j.redirect) { window.location.href = j.redirect; return true; }` を `if (j && j.redirect) { return false; }`（戻り先へ移らない） | **実測**（11 章）：NP-3〜NP-6・NP-8・NP-9 の 12 ケース（詳細の起点でダイアログを開いていたものを含む）は 1802 の `ExpectDialogClosedAsync`（`ToBeHiddenAsync`。ダイアログが閉じない）で落ちる。NP-2 は 1803 の `#orderList` が見えない（`ToBeVisibleAsync`）、NP-1 は 1806 の `#messageArea`（期待 1／実際 0）で落ちる。NP-7（閉じるは `window.location.href` を直接使う）は通る |
| S-10：`Back` の入力欄の復元 | `OrdTfController.cs:343` の `model.CustomerID = st.CustomerID;` を外す（`Retain` が検索条件を持つので、一覧の行は K のまま。入力欄だけ既定に戻る） | NP-1〜NP-9（代表で NP-1 の「前へ」と NP-8 の「復帰」）が `#CustomerID`：`expected value 'K'／But was: ''` |
| S-11：`Back` の `#pageNo` | `Views\OrdTf\Index.cshtml:173` の `value="@Model.PageNo"` を `value="@(Model.PageNo + 1)"` にする | NP-1〜NP-9（代表で NP-1 の「前へ」・NP-8 の「復帰」）が `#pageNo`：`expected '2'／But was: '3'`（`#pageInfo`・`#totalCount`・行は通った後） |
| S-12：`Back` の総件数 | `Back` の `this.ExecuteSearch(...)` の直後（`:362` の次）に `model.TotalCount += 1;` を足す（`Back` だけ。一覧の検索は通常どおり） | NP-1（前へ）・NP-8（復帰）が `#totalCount`：`expected '全 40 件'／But was: '全 41 件'`（`#pageInfo` の行は通った後） |
| S-13：`Back` の行 | `:362` の次に `model.Rows.RemoveAt(0);`（先頭の 1 行を落とす。`Rows` は `List<OrdTfRow>`。`System.Linq` を使わない） | NP-1（前へ）・NP-8（復帰）が `ExpectListAsync`：`行の数 期待 20／実際 19`（`#pageInfo`・`#totalCount` は通った後） |
| S-14：知らせが次の操作に残る（「前へ」「復帰」の最後の `#messageArea`・DEC-CMN-17） | `Back` で TempData から読んだ `error`・`info` を **Session の別のキー**（`OrdTfStaleErr`・`OrdTfStaleInfo`）にも書く（TempData と Session の 2 重にはならない：画面は TempData を出す）。`Back` で TempData が空のときは、Session のキーから `error`・`info` を補って出す。`Move`（`ShowList` の後。`:156` 付近）も、Session のキーがあれば `model.ErrorMessages`・`InfoMessages` に足す。**どちらも Session のキーを消さない** | NP-1〜NP-9 の「前へ」が最後の `#messageArea`（`Move` が出す。`ExpectNoRowsAsync`）、「復帰」が最後の `#messageArea`（2 回目の `Back` が出す）：`期待 0／実際 1（NP-8・NP-9 は 2）：[(text-danger) 対象のデータは存在しません。 …]`。**戻った一覧の確かめ（`#messageArea` が `MsgNotFound`）は通る**（1 回目の `Back` は TempData を出す。2 重に出さない） |
| S-15：「前へ」の総件数（`Move` の `prev` だけ） | `Move`（`:156` 付近の `ShowList` の後）に `if (dir == "prev") model.TotalCount += 1;`（`OpenLastPageAsync` は `last` しか使わないので、前提で先に落ちない） | NP-1〜NP-9 の「前へ」9 ケースが、「前へ」の後の `#totalCount`：`expected '全 40 件'／But was: '全 41 件'`（`#pageInfo` の行は通った後）。「復帰」は通る |
| S-16：「前へ」の行（`Move` の `prev` だけ） | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | NP-1〜NP-9 の「前へ」9 ケースが、「前へ」の後の `ExpectListAsync`：`行の数 期待 20／実際 19`（`#pageInfo`・`#totalCount` は通った後）。「復帰」は通る |
| S-17：「復帰」の総件数（2 回目の `Back` だけ） | `Back` の `ExecuteSearch` の直後に、`TempData` から読んだ `error`・`info` が**どちらも空**のとき（1 回目の `Back` は NP-1〜NP-9 のどれもエラーが入っているので、2 回目だけに効く）`model.TotalCount += 1;` | NP-1〜NP-9 の「復帰」9 ケースが、復帰の後の `#totalCount`：`expected '全 60 件'／But was: '全 61 件'`（`#pageInfo` の行は通った後）。1 回目の戻った一覧の確かめと「前へ」は通る |
| S-18：「復帰」の行（2 回目の `Back` だけ） | 同じ条件で `model.Rows.RemoveAt(0);` | NP-1〜NP-9 の「復帰」9 ケースが、復帰の後の `ExpectListAsync`：`行の数 期待 20／実際 19` |
| S-19：「復帰」の `#pageNo`（2 回目の `Back` だけ） | 同じ条件で `ViewBag.StalePageNo = true;` とし、`Views\OrdTf\Index.cshtml:173` の `value="@Model.PageNo"` を `value="@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)"` にする（`data-current` は変えない） | NP-1〜NP-9 の「復帰」9 ケースが、復帰の後の `#pageNo`：`expected '2'／But was: '3'`（`#pageInfo`・`#totalCount`・行は通った後）。1 回目の戻った一覧の `#pageNo` は通る（S-11 とは落ちる場所が違う） |
| S-20：`#orderId` が 0 件（`Back` の画面だけ） | `Back` の `ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;` とし、`Views\OrdTf\Index.cshtml` に、印があるときだけ空の `<span id="orderId"></span>` を出す（`OpenLastPageAsync` は `Back` を通らないので前提で先に落ちない） | **実測**（11 章）：**詳細の起点（確定_詳細の再読み込みなど）だけが 1804 の `#orderId` の `ToHaveCountAsync(0)`（期待 0／実際 1）で落ちる**。一覧の起点（表示_一覧からなど）は通る（戻る前の古い画面〔ダイアログの背後の一覧〕に `#orderId` が無く `#orderList` が見えるので、1803・1804 は移動の完了前でも通りうる。その場合も、戻った一覧の確かめは、一覧にしか無い要素で新しい画面を待つ 1806〜1811 が受け持つ） |

- **既存のケースへの影響**：壊す確かめのたびに、壊した箇所を通る既存のケースが落ちるのは当然（`Back` を壊せば、既存の `Back` を通るケースも落ちる）。見るのは、**足したケースが意図した行で落ちること**。S-10〜S-13 で全部の道を流さないのは、期待の行が共通のメソッド 1 つ（4.1）で、`Back` の表示は 9 道とも同じ処理だから（S-1〜S-3・S-9 は 18 ケース全部を見る）。
- **期待 → 壊し方の対応（足した期待のどれもが落ちる）**：

| 足した期待（共通のメソッド・各ケース） | それを落とす壊し方 |
| --- | --- |
| `#shipDialog` が閉じている（一覧の起点の確定・取消） | S-9 |
| `#orderList` が見える | S-9（NP-2。ほかの詳細の起点はダイアログが閉じない 1802 で先に落ちる） |
| `#orderId` が 0 件（詳細が残らない） | S-20（詳細の起点だけで落ちる。11 章） |
| `#messageArea` が `MsgNotFound` の 1 行（NP-1〜NP-7）／2 行（NP-8・NP-9） | S-4（NP-1・NP-2）・S-5（NP-3・NP-4）・S-6（NP-5・NP-6）・S-7（NP-7〜NP-9）。NP-8・NP-9 の 2 行目（完了の情報）は S-8 |
| `#CustomerID` = K | S-10 |
| `#pageInfo` =「2 / 2 ページ」 | S-1 |
| `#totalCount` =「全 40 件」 | S-12（1 回目の戻り） |
| 一覧 20 行（i = 21〜2） | S-13（1 回目の戻り） |
| `#pageNo` = `2` | S-11 |
| 「前へ」：`#pageInfo` =「1 / 2 ページ」 | S-2 |
| 「前へ」：`#totalCount` =「全 40 件」 | S-15 |
| 「前へ」：一覧 20 行（i = 41〜22） | S-16 |
| 「前へ」：`#messageArea` が空 | S-14 |
| 「復帰」：`#pageInfo` =「2 / 3 ページ」 | S-3 |
| 「復帰」：`#totalCount` =「全 60 件」 | S-17 |
| 「復帰」：一覧 20 行（i = 41〜22） | S-18 |
| 「復帰」：`#pageNo` = `2` | S-19 |
| 「復帰」：`#messageArea` が空 | S-14 |
| NP-8・NP-9 の完了の情報の行（確定・取消が成功した前提） | S-8（行が無いと落ちる）。**成功しなかった実装は、完了の情報が出ず、同じ行で落ちる** |

- **補助を変えたことの確かめ（「読む先が正しいこと」を Red の段で既存の画面を使って確かめる計画）**：補助のファイルは変えず、`OrdTfShipScreenTests` に足す private なメソッド（4.1）が読む要素は、次のとおり正しい先を読んでいることを、既存の画面で確かめる。
  - **削除の前**：`OpenLastPageAsync` が `#pageInfo`・`#totalCount`・一覧の行を、**既存の一覧**（K を検索して最後のページへ。ケース 1 の既存の画面そのもの）で「3 / 3 ページ」・「全 41 件」・i = 1 の 1 行と読む。ここで読めない・値が違うなら、補助が読む先を取り違えている（Red の最初の確かめ）。
  - **戻った後**：`ExpectLastPageReturnAsync` が読む `#pageInfo`・`#totalCount`・`#pageNo`・`#CustomerID`・`#messageArea` は、**一覧のもの**であること。ダイアログの要素の id は `ship` で始まり（1.1）、一覧・詳細の同名の要素と重ならない。先に `#orderList` が見える・`#orderId` が 0 件を確かめる（詳細の画面の同名の要素と取り違えない）。S-10（`#CustomerID`）・S-11（`#pageNo`）・S-12（`#totalCount`）・S-13（行）・S-1（`#pageInfo`）・S-4〜S-8（`#messageArea`）が、それぞれの行**だけ**を落とす（手前の行は通る）ことで、読んでいる先が戻った一覧の要素だと示す。
  - **既存の補助の写し元との突き合わせ**：写し元（Detail・Edit の同名のメソッド）が `#messageArea` を決め打ちしていた部分は、引数の行（4.1）にした。引数の行が空のとき `ExpectNoRowsAsync`、あるとき `ExpectRowsAsync`。**Ship クラスの既存の `ExpectListMessageAsync`（完了の情報 1 行だけ）とは別**で、使わない。
- **探り（段 1 では流していない。画面を開いて振る舞いを見る確かめは、段 2 の最初に行う）**：(1) 一覧から開いたダイアログで、`#shipMain2`（取消）が出荷済の i = 1 で活性なこと（NP-5）。(2) 確定の検証を通す入力（出荷日 2198-05-01・配送業者 S・送料は注文の 0.00 のまま）で、受注が無ければ `ERR-NOTFOUND` になること（NP-3・NP-4）。(3) i = 1 に ShipVia が無くても、`#shipShipVia` に S を選べば確定が通ること（NP-8。受注の `ShipVia` は NULL）。(4) K の i = 1 に明細を足したとき、K の一覧の行（20 行・1 行）が変わらないこと。
- **既存のケース**：足した後に、`OrdTfShipScreenTests` の既存のケースを（`--filter` で分けて）流して、1 件も落ちないことを確かめる（2 章）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`（NP-1〜NP-9 と 4.1 の private なメソッド 5 つ）。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` は変えない。

## 9. 流し方（段 2 の実装役）

- **全件の流しは、1 ケースにつき段 4 のレビュー役の 1 回だけ**。この文書の流しは、足した・変えたテストのクラス（`OrdTfShipScreenTests`）だけ（Red の確かめ・壊す確かめ）。
- 全件の流しは 1 回だけ起動し、**起動の前に、同じテストのプロセス（`testhost`・`vstest`・`iisexpress`）が残っていないことを確かめる**。このリポジトリの外の E2E（`MultiPurposeAuthSite`・`BrowserE2E`・`ASPNETWebService`・`vite`・`C:\MultiPurposeAuthSite\*`・`C:\OpenTouryo\*`）が動いていたら、**起動しないで返す**（司令役の再開の指示を待つ。自分で待って流し始めない）。物理メモリの空きも確かめ、2 GB を切っていたら起動せず、待って確かめ直す。
- **起動の前の確かめは、起動と別のコマンドで行い、結果を読んでから起動する**（確かめのスクリプトを流しのコマンドの前に付けない。`--filter` で分けた回ごとにも行う）。**スクリプト・ループ・`&&` などで複数の流しをつないで 1 つのコマンドにしない。1 回の起動で 1 組だけ流す**。バックグラウンドの長い待ちも使わない。
- 大きいクラスは、1 回 2 分ほどに `--filter` で分け、分けた回の件数の合計が `--list-tests` の全体と一致することを確かめる。`--filter` の `Name~` は部分一致なので、分けた回が重ならない書き方（`Name!~` で除くなど）にし、**各回の件数を `--list-tests --filter` で数えてから流す**。足した 18 ケースは、たとえば `Name~ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る`（NP-1〜NP-6・NP-7 の一部）と、`Name~再読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページ`（NP-7〜NP-9）に分ける（段 2 で名前を確かめて決める。既存の 6 つの ERR_NOTFOUND のケースは名前が違う）。
- **一時の変更（壊す確かめなど）の後と、それを戻した後は、組み直してから流す**（`--no-build` で古い DLL を流さない）。壊し方の組み立てのコマンドの終了コードと `BUILD OK`／エラーの数を読んでから流す（組み立ての失敗に気付かず古い DLL を流すと、壊したのに通ったように見える）。戻したファイルは更新時刻を今にしてから組み直す。壊す前後で `md5` を取る。
- **各回の後に、外の E2E のプロセスの起動時刻（`CreationDate`）を流しの範囲と比べ、途中に始まったものがあれば、その回を無効として記録し、外の E2E の終わりを待って流し直す**（外の E2E で止まったときは返して待つ）。メモリ不足などで止められたら流し直さず、どこで止まったかと件数を返す（**残ったテストのデータは消さずに、その行を報告に書く**）。
- **テストのデータ**：始めと終わりに `powershell -NoProfile -File scripts/db-counts.ps1`（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）。始めの値は段 1 の時点で 2026-12-19 13:34 に司令役が確かめた。

## 10. 段 1 の終わりの申告

- 段 1 では、**テストのコードは書いていない。流してもいない**（作りを読んだだけ）。
- **最初から通る見込み**の期待に、8.1 の「期待 → 壊し方」の対応を書いた。壊し方の S-14（知らせが次の操作に残る）は仕掛けが重い（`Back`・`Move` と Session）。仕掛けが重すぎて組めなければ、`Move` の `ShowList` の後に固定の `model.ErrorMessages.Add(MsgNotFound)` を足す形（「前へ」だけ）と、`Back` の入口で固定の知らせを足す形（「復帰」の 2 回目の `Back` だけ。1 回目と区別するため `Request` の回数を Session で数える）に分けて当てる（落ち方の値が意図した形かを見る）。

## 11. 壊す確かめの結果（段 2。実装役。2026-12-19。仕様 NorthwindDbSampleSpec@ea5860d）

### 11.1 結論

- **足した 18 ケース（NP-1〜NP-9）は、最初から全部通った**（Red の落ちるテストは無い。作りは合っている。段 3・4 は無い）。最初の流し：14:03:33〜14:06:01（8 件＋4 件＋6 件、すべて合格）。
- **8.1 の S-1〜S-20 を 1 つずつ当て、足した期待のどれもが意図した行で落ちた**（起動の失敗・時間切れ・前提の行で先に落ちていない）。実測が見込みと違ったのは S-9（詳細の起点のうちダイアログを開いていたものは、手前の `ExpectDialogClosedAsync` で落ちた）と S-20（一覧の起点は通った）。8.1 の表は実測に直した。
- 戻した後：`Controllers\OrdTfController.cs`・`Scripts\app\ordtf-ship.js`・`Views\OrdTf\Index.cshtml` の md5 が壊す前と同じ（`7ca024172f07f4ea5df9097fa23d448d`・`03f71758aff65e00cb21f98272557255`・`ed8a42cc5a9a7680dc90bcf74ca1df43`）。更新時刻を新しくして Web を組み直した（14:46:54。`BUILD_EXIT=0`・エラー 0・`MVC_Sample -> …bin\MVC_Sample.dll`）。
- 行の対応（`OrdTfShipScreenTests.cs`。`ExpectLastPageReturnAsync` は 1801 行から）：1802 ダイアログが閉じる（`ExpectDialogClosedAsync` :238）／1803 `#orderList` が見える／1804 `#orderId` が 0 件／1806 `#messageArea` の行（`MessageRows.cs:91`）／1807 `#CustomerID`／1808 `#pageInfo`／1809 `#totalCount`／1810 一覧の行（`ExpectListAsync`:1764 の件数）／1811 `#pageNo`／「前へ」1816 `#pageInfo`・1817 総件数・1818 行・1819 `#messageArea` が空／「復帰」1828 `#pageInfo`・1829 総件数・1830 行・1831 `#pageNo`・1832 `#messageArea` が空。

### 11.2 壊す確かめの表

壊したのは `Controllers\OrdTfController.cs`（C）・`Scripts\app\ordtf-ship.js`（J）・`Views\OrdTf\Index.cshtml`（V）。行番号は壊す前のもの。**範囲＝全：新 18 ケースの全部を流した。代表：表示_一覧から（NP-1。前へ／復帰）と 確定_詳細の再読み込み（NP-8。前へ／復帰）の 4 ケースを流した（期待の行は共通のメソッド 1 つなので、道ごとに同じ値になる）**。壊す・組み直す・流すは別のコマンドで、組み立ては終了コード 0 とエラー 0 を読んでから流した。

| 壊し方 | 壊した箇所と壊し方 | 流した範囲と件数 | 落ちた行と期待 | 落ち方の例（実際の値） | 流した時刻 |
| --- | --- | --- | --- | --- | --- |
| S-1 | C:362 `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` を `ExecuteSearch(model, 1)` に | 全・18 件。18 失敗 | 1808 `#pageInfo` = 「2 / 2 ページ」（18 ケース全部） | `Locator expected to have text '2 / 2 ページ'／But was: '1 / 2 ページ'` | 14:07:58〜14:10:57（組み立て 14:07:41） |
| S-2 | C:363 の `SaveState(model)` の後に `model.PPageNo = st.PageNo;` | 全・18 件。9 失敗・9 合格 | 「前へ」9 ケースが 1816 `#pageInfo` = 「1 / 2 ページ」。「復帰」9 は合格 | `Locator expected to have text '1 / 2 ページ'／But was: '2 / 2 ページ'` | 14:12:09〜14:14:33 |
| S-3 | C:363 の `SaveState` の前に `int keepP = model.PPageNo; model.PPageNo = st.PageNo;`、後に `model.PPageNo = keepP;`（Session にだけ元のページ 3） | 全・18 件。9 失敗・9 合格 | 「復帰」9 ケースが 1828 `#pageInfo` = 「2 / 3 ページ」。「前へ」9 は合格 | `Locator expected to have text '2 / 3 ページ'／But was: '3 / 3 ページ'` | 14:14:50〜14:17:16 |
| S-4 | C:430（`Ship` の `ShipNotFound`）を `return Json(new { redirect = Url.Action("Back") }, JsonRequestBehavior.AllowGet);`（TempData に積まない） | 全・18 件。4 失敗・14 合格 | NP-1・NP-2 の 4 ケースが 1806 `#messageArea`（行の数） | `行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` | 14:17:31〜14:19:31 |
| S-5 | C:462（`ShipSave` の `ShipNotFound`）を同じ Json に | 全・18 件。4 失敗・14 合格 | NP-3・NP-4 の 4 ケースが 1806 | S-4 と同じ値 | 14:19:49〜14:21:50 |
| S-6 | C:523（`ShipCancel` の `ShipNotFound`）を同じ Json に | 全・18 件。4 失敗・14 合格 | NP-5・NP-6 の 4 ケースが 1806 | S-4 と同じ値 | 14:22:01〜14:24:00 |
| S-7 | C:260 `return this.BackWithErrors(errors);` を `return this.RedirectToAction("Back");`（`ERR-NOTFOUND` の分岐だけ） | 全・18 件。6 失敗・12 合格 | NP-7 の 2 ケースが 1806（期待 1／実際 0）。NP-8・NP-9 の 4 ケースが 1806（期待 2／実際 1） | NP-7：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）`。NP-8：`期待 2：Error:対象のデータは存在しません。, Info:受注 ID <id> の出荷情報を更新しました。／実際 1：[(text-info) 受注 ID <id> の出荷情報を更新しました。]`。NP-9：同じ形で「の出荷を取り消しました。」 | 14:24:11〜14:26:19 |
| S-8 | C:256 `if (r.Css == OrdTfMessageRow.ClassInfo) TempData[TempInfo] = r.Text; else if (…` を `if (…`（完了の情報を一覧へ運ばない） | 全・18 件。4 失敗・14 合格 | NP-8・NP-9 の 4 ケースが 1806（期待 2／実際 1）。NP-7 は合格 | `期待 2：Error:対象のデータは存在しません。, Info:受注 ID <id> の出荷を取り消しました。／実際 1：[(text-danger) 対象のデータは存在しません。]`（確定は「の出荷情報を更新しました。」） | 14:26:30〜14:28:27 |
| S-9 | J `handle` の `if (j && j.redirect) { window.location.href = j.redirect; return true; }` を `if (j && j.redirect) { return false; }` | 全・18 件。16 失敗・2 合格 | **NP-3〜NP-6・NP-8・NP-9 の 12 ケースが 1802（`ExpectDialogClosedAsync` :238。ダイアログが閉じない。詳細の起点を含む）**。NP-2 の 2 ケースが 1803 `#orderList` が見える。NP-1 の 2 ケースが 1806（期待 1／実際 0）。**NP-7 の 2 ケースは合格**（閉じるは `window.location.href` を直接使う） | 1802：`Locator expected to be hidden／Expect "ToBeHiddenAsync" Locator("#shipDialog") with timeout 5000ms／14 × locator resolved to <div role="dialog" id="shipDialog" …>／unexpected value "visible"`。1803：`Locator expected to be visible／Error: element(s) not found`。1806：S-4 と同じ値 | 14:28:39〜14:31:24 |
| S-10 | C:343 `model.CustomerID = st.CustomerID;` を外す | 代表 4 件。4 失敗 | 4 ケースが 1807 `#CustomerID` = K | `Locator expected to have value '<K>'／But was: ''`（K は流すたびに変わる） | 14:31:52〜14:32:52 |
| S-11 | V:173 `value="@Model.PageNo"` を `value="@(Model.PageNo + 1)"` | 代表 4 件。4 失敗 | 4 ケースが 1811 `#pageNo` = 2（手前の行は通った） | `Locator expected to have value '2'／But was: '3'` | 14:33:03〜14:34:03 |
| S-12 | C:362 の次に `model.TotalCount += 1;` | 代表 4 件。4 失敗 | 4 ケースが 1809 `#totalCount` = 「全 40 件」 | `Locator expected to have text '全 40 件'／But was: '全 41 件'` | 14:34:14〜14:35:16 |
| S-13 | C:362 の次に `model.Rows.RemoveAt(0);` | 代表 4 件。4 失敗 | 4 ケースが 1810（`ExpectListAsync`:1764）一覧の行 20 | `Locator expected to have count '20'／But was: '19'` | 14:35:27〜14:36:29 |
| S-14 | C `Back`：読んだ `error`・`info` を Session の別のキー（`OrdTfStaleErr`・`OrdTfStaleInfo`）にも書き、TempData が空のときはそこから補う。`Move`（`RetainPage` の後）も同じキーから足す（キーは消さない） | 全・18 件。18 失敗 | 「前へ」9 ケースが 1819、「復帰」9 ケースが 1832（`#messageArea` が空）。戻った一覧の確かめ（1806）は通った | 「前へ」・NP-1〜NP-7：`行の数が違う（期待 0：／実際 1：[(text-danger) 対象のデータは存在しません。]）`。NP-8・NP-9：`期待 0／実際 2：[(text-danger) 対象のデータは存在しません。 \| (text-info) 受注 ID <id> の出荷情報を更新しました。]`（取消は「の出荷を取り消しました。」） | 14:36:59〜14:40:11（最初の組み立ては失敗。11.4 の逸脱 3。やり直しの組み立て 14:36:54） |
| S-15 | C `Move`（`RetainPage` の後）に `if (dir == "prev") model.TotalCount += 1;` | 代表 4 件。2 失敗・2 合格 | 「前へ」2 ケースが 1817 `#totalCount`。「復帰」2 は合格 | `Locator expected to have text '全 40 件'／But was: '全 41 件'` | 14:40:30〜14:41:23 |
| S-16 | 同じ場所に `if (dir == "prev") model.Rows.RemoveAt(0);` | 代表 4 件。2 失敗・2 合格 | 「前へ」2 ケースが 1818（`ExpectListAsync`:1764） | `Locator expected to have count '20'／But was: '19'` | 14:41:34〜14:42:29 |
| S-17 | C `Back`：`ExecuteSearch` の直後に、`error`・`info` がどちらも空のとき `model.TotalCount += 1;`（2 回目の `Back` だけ） | 代表 4 件。2 失敗・2 合格 | 「復帰」2 ケースが 1829 `#totalCount`。「前へ」2 は合格 | `Locator expected to have text '全 60 件'／But was: '全 61 件'` | 14:42:40〜14:43:35 |
| S-18 | 同じ条件で `model.Rows.RemoveAt(0);` | 代表 4 件。2 失敗・2 合格 | 「復帰」2 ケースが 1830（`ExpectListAsync`:1764） | `Locator expected to have count '20'／But was: '19'` | 14:43:46〜14:44:39 |
| S-19 | 同じ条件で `ViewBag.StalePageNo = true;`、V:173 の value を `@(ViewBag.StalePageNo == true ? Model.PageNo + 1 : Model.PageNo)` に | 代表 4 件。2 失敗・2 合格 | 「復帰」2 ケースが 1831 `#pageNo` = 2。1 回目の戻りは通った | `Locator expected to have value '2'／But was: '3'` | 14:44:51〜14:45:45 |
| S-20 | C `Back`：`ExecuteSearch` の直後に `ViewBag.StaleOrderId = true;`、V の `<input type="text" id="pageNo"` の前に `@if (ViewBag.StaleOrderId == true) { <span id="orderId"></span> }` | 代表 4 件。2 失敗・2 合格 | **確定_詳細の再読み込み（詳細の起点）の 2 ケースが 1804 `#orderId` が 0 件**。表示_一覧から（一覧の起点）の 2 ケースは合格 | `Locator expected to have count '0'／But was: '1'` | 14:45:56〜14:46:48 |

- **S-20 が一覧の起点で通った理由**：一覧の起点（NP-1・3・5）は、戻る前の画面（ダイアログの背後の一覧）に `#orderId` が無く `#orderList` が見えるので、1803・1804 は**移動の完了前の古い画面でも通りうる**。その場合も、戻った一覧の確かめは、一覧にしか無い要素で新しい画面を待つ 1806〜1811（`#messageArea` の行・`#CustomerID`・`#pageInfo`・`#totalCount`・一覧の行・`#pageNo`）が受け持つ（S-1・S-4〜S-6・S-10〜S-13・S-19 が、これらの行を意図した値で落とした）。1804 が移動の完了を確かめるのは詳細の起点だけ（S-20 の落ち方）。
- 期待 → 壊し方の対応（8.1 の表）は、すべての足した期待がいずれかの壊し方で落ちた（8.1 のとおり）。

### 11.3 戻した後の流し

壊した 3 ファイルを元に戻し（md5 一致）、Web を組み直してから、足した・変えたクラス（`OrdTfShipScreenTests`）を、1 回 2 分ほどに分けて流した（分けた回の件数の合計 26 + 17 + 28 + 18 = 89 が `--list-tests` の全体 89 と一致）。

| 回 | フィルター | 結果 | 時刻 |
| --- | --- | --- | --- |
| 既存 1 | `.確定_`（`Name!~保持したページが無くなっていたら`） | 26 件中 26 合格 | 14:47:37〜14:49:16 |
| 既存 2 | `.取消_`・`.一覧_`・`.詳細_`・`.出荷_`（同） | 17 件中 17 合格 | 14:49:24〜14:50:25 |
| 既存 3 | `.閉じる_`・`.表示_`（同） | 28 件中 28 合格 | 14:50:33〜14:51:55 |
| 新 18 | `Name~保持したページが無くなっていたら` | 18 件中 18 合格 | 14:52:04〜14:53:35 |

- 件数（`scripts/db-counts.ps1`）：段の始め（14:02）・壊す確かめの途中・戻した後（14:53）とも受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（`MaxOrderID` は 11077 のまま）。残ったテストのデータなし。
- 各回の前後の確かめ：テストのプロセス（`iisexpress`・`testhost`・`vstest`・`MSBuild`）0 件・外の E2E 0 件・メモリの空き 7.9〜8.2 GB。途中に始まった外のプロセスは無い（逸脱 2 の S-1 を除く）。

### 11.4 流し方の逸脱

1. **並列の呼び出し**：14:05 に、起動の前の確かめ（プロセス・メモリ）と最後の 1 組の流し（`再読み込みのERR_NOTFOUND…` の 6 件）を、同じメッセージの 2 つの呼び出しで出した。結果を読んでから起動する形になっていない。確かめの値（0 件・7.9 GB）は流しに影響しなかった。以降は、確かめを別のコマンドで行い、結果を読んでから流した。
2. **外の E2E の確かめ（CreationDate）の失敗**：S-1（14:07:58〜14:10:57）の流しの後の確認が、スクリプトの正規表現の誤り（`C:\OpenTouryo\` のエスケープ）で動かなかった。この回だけ事後の確認が無い（直前 14:07 の確かめは 0 件、直後 14:11 の確かめも 0 件）。S-2 以降は動き、途中に始まった外のプロセスは 0 件。
3. **S-14 の最初の組み立ての失敗と組み直し**：壊し方の C# の `'\n'` が、壊し方を作るスクリプトの中で本物の改行になり、`BUILD_EXIT=1`・エラー 10（`CS1010`・`CS1011`）。**古い DLL では流さず**、壊し方を直して組み直し（14:36:54。`BUILD_EXIT=0`・エラー 0）てから流した。
4. **2 分を超えた回**：ほとんどのケースが落ちる回は、落ちる 1 ケースが約 8 秒（5 秒の時間切れ）かかるので、S-1（約 3 分）・S-9（約 2.7 分）・S-14（約 3.2 分）・S-3（約 2.4 分）・S-2（約 2.4 分）が「1 回 2 分ほど」を超えた。S-1・S-14 は、流しの途中でツールが自動でバックグラウンドに回した（自分で待ちは使っていない）。
