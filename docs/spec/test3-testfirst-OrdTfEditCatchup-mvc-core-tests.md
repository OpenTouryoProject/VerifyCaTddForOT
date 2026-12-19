# テスト仕様：受注詳細（登録・編集）・受注詳細・出荷ダイアログを DEC-ORD-106・107・109・DEC-CMN-20 に合わせる・ケース 2 OrdTfEditCatchup（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@1520a56（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-201`・`202`・`205`・`301`〜`303`・`306`・`308`・`309`・`404`）・`HLD/Common.md`（6・7 節）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-01`・`06`・`23`・`28`・`40`・`51`・`52`・`55`・`73`・`78`・`81`・`87`・`95`・`96`・`100`・`101`・`104`・`106`・`107`・`108`・`109`・`110`）・`LLD/Decisions/Common.md`（`DEC-CMN-03`・`05`・`08`・`17`・`18`・`19`・`20`・`21`）を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「MVC」（ASP.NET MVC と ASP.NET Core MVC の共通の節。最後の変更は 640a386）、スキル `opentouryo-test-e2e-web`、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfEditCatchup.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は各ケースの「ケース 1 との違い」の列で、このケースの画面の作り〔コントローラー・ビュー・JS〕・テストのクラスに照らして 1 件ずつ突き合わせた）：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfEditCatchup-mvc-tests.md)（EC-1〜EC-11・壊す確かめの型。ケース 1 の実装は期待の根拠にしていない）と、ケース 2 の前の回の [OrdTfDetailCatchup](./test3-testfirst-OrdTfDetailCatchup-mvc-core-tests.md)（ページが無くなる道・「前へ」と「復帰」の分け方）。決定のレポート：[test3-testfirst-OrdTfEditCatchup-decisions.md](./test3-testfirst-OrdTfEditCatchup-decisions.md)（司令役が書く）。

対象：4 つの決定の、ケース 2 の E2E を足す。(a) `DEC-ORD-106`：登録・編集から一覧へ戻るとき、保持したページが無くなっていたら最終ページ（6 本の道）。(b) `DEC-ORD-107`：詳細の「編集」で出荷済と分かったとき、詳細を最新（出荷日・編集と削除の非活性）に表示し直す（既存の 2 ケースの期待を強める）。(c) `DEC-ORD-109`：送料を空にして確定したら、違反にせず 0 として合計を求める。(d) `DEC-CMN-20`：詳細の完了の知らせ・エラーの知らせは、詳細での次の操作（出荷ダイアログを開いて閉じた後の再読み込み）の応答に出さない。
範囲外は対象の仕様のとおり（ケース 1・3・5、新しい画面、`SC-ORD-05`、Windows Forms、`DEC-ORD-108`、`_Layout.cshtml`・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-201`（手順 5・8）・`202`（手順 1）・`205`（手順 2）・`301`（手順 3-1・3-2）・`302`（手順 2）・`303`（手順 1・2）・`306`（手順 3）・`308`（手順 4-2・6）・`309`（手順 1・2）・`402`・`403`（手順 8）・`404`、`ERR-NOTFOUND`（共通仕様 7 節）、`VAL-NUMERIC`、`ORD-T4`・`ORD-T7`、画面遷移 F-2・F-3・F-4、決定記録（`DEC-ORD-06`・`23`・`28`・`40`・`55`・`73`・`78`・`81`・`87`・`95`・`96`・`100`・`101`・`104`・`106`・`107`・`109`・`110`、`DEC-CMN-05`・`08`・`17`・`20`・`21`）、規約（「画面共通」の同時に当たるメッセージ）。
> **決めた者**：`DEC-ORD-106`・`107`・`109`・`110`・`DEC-CMN-20`・`21` は代行（決定記録の「出どころ」・決定のレポートの決定 1〜3）。この回で人に上げる仕様の決定は **0 件**（6 章）。

## 0. 進め方の前提

- 作るのは、**E2E の追加と、既存の 2 ケースの期待の追加だけ**（`MVC_Sample_Core\MVC_Sample.E2ETests\`。net10.0）。**テストの補助のファイル（`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`HookGuard.cs` など）は変えない**。足すのはテストのクラスの中の private なメソッドと定数だけ（4.1）。ケースは作成済みのクラスに足す。**ケース 2 では `OrdTfEditScreenTests` と `OrdTfShipScreenTests` にだけ足す**（詳細の「編集」〔`EV-ORD-202`〕のケースは、ケース 1・3 と違い、`OrdTfDetailScreenTests` でなく `OrdTfEditScreenTests` にある）。新しいクラスを作らない。
- **P層・B層・SQL・`Shared\` は変えない**（代行役が作りは合っている見込みと読んだ）。したがって、足したテストは最初から通る見込みで、**段 3・4 は無い見込み**。最初から通ったケースは、**壊す確かめ**（`TESTING.md` 4）で、意図した行で落ちることを示す（8 章に計画。実際の落ち方は段 2 の報告と 9 章）。
- 作りが合っていなかった（足したテストが落ちた）ときは、段 3・4 で直す。直す見込みの場所は `MVC_Sample\Controllers\OrdTfController.cs`（`Back`・`Missing`・`Save`・`EditStart`・`Edit`・`Detail`・`ShipDone`）と `Views\OrdTf\Edit.cshtml`（`btnCancel`・`checkFreight`）。
- **ケース 2 の作り（ケース 1 との違い）**：(a) **Core の `.cshtml` はビルドで組まれる**（ビューを壊したら、`dotnet build` を通して `BUILD OK` を確かめる。ケース 1 のように、ビューを書き換えるだけでは反映されない）。(b) **TempData は Core の既定（Cookie）で、メッセージの行を JSON の一覧で持つ**（`PushMessage`・`PopMessages`）。**リダイレクトの結果（`RedirectToAction`・`LocalRedirect`）は `IKeepTempDataResult` で、そのアクションが読んだ TempData のキーも残す**（`Detail` の ERR-NOTFOUND・`Edit` が読んだ後に `TempData.Remove` で消している）。(c) 非同期（`DoBusinessLogicAsync`）。(d) 出荷ダイアログの JS は `wwwroot\js\app\ordtf-ship.js`。(e) 削除の確認は、削除ボタンの `onclick="return window.confirm(…)"`（画面の側。要求が出ない。ケース 1 と同じ）。
- テストのプロジェクト・アプリの起動（Kestrel。空きポート）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。
- 表示のメッセージ・文言は、既存の定数を使う（`MsgNotFound`・`MsgConflict`・`MsgShipped`〔編集の画面〕「出荷済の受注は編集できません。」・`MsgShippedFromDetail`〔詳細の編集〕「出荷済の受注は編集できません。出荷を取り消してから編集してください。」〔どちらも `OrdTfEditScreenTests`〕・`MsgCancel`）。`MsgMissing`「商品マスタに無い商品の明細があります。」は `OrdTfShipScreenTests` に無いので足す（4.1）。出荷の完了の知らせは「受注 ID nnn の出荷情報を更新しました。」・取消は「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8）。
- **データを書き換えるテスト**（受注・顧客・商品の削除、出荷の確定・取消）は、**テストが自分で作った受注・明細・顧客・商品だけ**を書き換える・消す。Northwind2 の既存の受注（830 件）・商品（77 件）は書き換えない。ページが無くなる道は、**テストが作った受注だけで最後のページを作る**（K の受注 41 件の最後のページの 1 件を消す）。出荷の確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った商品（`NewEs` の P1・P2）で行う。後片付けは落ちても行う。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- 流し方（実装役）：足した・変えたテストのクラス（`OrdTfEditScreenTests`・`OrdTfShipScreenTests`）を、クラスごとに別のコマンドで、1 回 2 分ほどに `--filter` で分けて流す（分けた回の件数の合計が `--list-tests` の全体と一致することを確かめる。重ならない書き方で）。全件はレビュー役の最後の 1 回だけ。
- **期待値の変更は無い**（2 章）。強める変更（既存の 2 ケースへの `Expect` の追加）と足すだけ。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

### 1.1 画面の id・class（新しいものは足さない）

一覧（`/OrdTf`。復帰は `/OrdTf/Back`）：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（検索）・`#btnNew`・`#messageArea`、一覧の行の受注 ID の `<a>`。詳細（`/OrdTf/Detail?id=`）：`#orderId`・`#status`・`#shippedDate`・`#freight`・`#btnEdit`・`#btnMain1`（削除）・`#btnShip`・`#btnBack`・`#messageArea`。登録・編集（`/OrdTf/Edit?mode=new|edit&id=`）：`#orderId`・`#CustomerID`・`#Freight`・`#FreightError`・`#subtotal`・`#total`・`#btnCancel`・`#btnMain1`（保存）・`#btnAddLine`・`.line-product`・`.line-quantity`。出荷ダイアログ：`#shipDialog`・`#shipMain1`（確定）・`#shipMain2`（取消）・`#btnShipClose`。**新しい id・class・URL は足さない**。

### 1.2 「ページが無くなる」の作り方（`OrdTfDetailCatchup` の CU-1・CU-2 と同じ。補助は足さない）

- K（テストが作った顧客）の受注 41 件（`NewOrdersSequence(k, 41, 2198/01/01)`。i = 1〜41、受注日 = `2198/01/01` + i 日）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。**3 ページ**：1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**。
- 「最後のページへ」（`#btnPageLast`）で「3 / 3 ページ」・「全 41 件」・1 行 = i = 1 にした後、**テストが i = 1 の受注を `DeleteOrder` で消す**（総件数 40・2 ページ）。その後に各道（4.3）で一覧へ戻る。保持しているページは 3、取り直した総ページ数は 2。
- 戻った一覧の「最終ページ」の確かめ（共通。4.1 の `ExpectLastPageReturn`）：一覧が見える・`#orderId` が無い／`#messageArea`（道ごとに 4.3 の表）／`#CustomerID` = K／**`#pageInfo` =「2 / 2 ページ」**・`#totalCount` =「全 40 件」・一覧 20 行（i = 21 から i = 2）・**`#pageNo` = `2`**（1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる。DEC-CMN-08）。
- **保持するページ番号が 2 か所ある**（画面の hidden `PPageNo`＝「前へ」が使う／Session の一覧状態〔`OrdTfListState` の JSON〕＝復帰が使う）。`DEC-ORD-106`「保持しているページ番号も最終ページにする」を両方で確かめるため、各道を **TestCase「前へ」・「復帰」**に分ける。
  - **「前へ」**：戻った一覧の確かめの後、`#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行（i = 41 から i = 22）・`#messageArea` が空（hidden が 3 のままだと「前へ」で 2 ページ目になる。`DEC-CMN-17`）。
  - **「復帰」（手順 R）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20〕。総件数 60・3 ページ）→ **一覧の先頭行の受注 ID を選ぶ**（画面は 2 ページ目のまま。先頭行 = i = 21）→ `#orderId` = i = 21 → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 60 件」・一覧 20 行（i = 41 から i = 22）・`#pageNo` = `2`・`#messageArea` が空（Session に保持したページが最終ページ〔2〕に直っていること。「3」のままは「3 / 3 ページ」になる）。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけと強めるだけ。**既存のケースの期待を弱める・外すものは無い**。
- 強める 2 ケース（`OrdTfEditScreenTests` の `詳細の編集_表示後に出荷確定されたら遷移せずエラー`・`詳細の編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る`）は、**既存の `Expect`・`Assert` を 1 行も変えず消さず、足す**（4.2。`DEC-ORD-107`。位置は 4.2 に書く）。ケースの名前・根拠（`[Basis]`）も消さない（足す）。
- 既存の `送料_不正値はエラーで合計を変えない`（`-1`・`abc`）・`詳細_読み込みのERR_NOTFOUNDでページが無くなっていたら最終ページ` ほか（`OrdTfDetailCatchup` の CU-1〜CU-4）は触らない。
- 段 2（足した後）に、足したクラスの既存のケースがすべて通り続けることを、クラスごとに流して確かめる。**既存のケースの期待を弱める・外す変更が要ると思ったら、止まって理由を書く**。

## 3. 決定記録の洗い出し

### 3.1 当たるもの

| ID | 当たるか | 使うケース・理由 |
| --- | --- | --- |
| DEC-ORD-106（登録・編集から一覧へ戻るとき、保持したページが無くなっていたら最終ページ。保持するページ番号も最終ページ） | 当たる | EC-1〜EC-6（4.3 の 6 本の道） |
| DEC-ORD-107（詳細の「編集」で出荷済と分かったとき、エラーを出し、詳細を最新に表示し直す：出荷日を出し、編集・削除を非活性にする） | 当たる | EC-8・EC-9（既存の 2 ケースを強める） |
| DEC-ORD-109（送料を空にして確定したら、違反にせず 0 として合計を求める） | 当たる | EC-7（登録・編集） |
| DEC-ORD-110（送料の欄が空白だけのとき：定めない） | 当たる（期待にしない） | EC-7 に「空白だけ」の TestCase を足さない（5 章） |
| DEC-CMN-20（詳細に出ている操作の結果の知らせは、詳細での次の操作の応答に出さない。エラーの知らせも「など」に入る〔決定のレポートの決定 2〕） | 当たる | EC-10・EC-11（積み手ごとに 1 つ。4.5） |
| DEC-CMN-21（受注詳細に知らせが出ている状態での削除の確認の表示と「いいえ」は、DEC-CMN-20 の「次の操作」に当たらない。残ってよい） | **当たらない（この作りでは起きない）** | ケース 2 の削除の確認は、削除ボタンの `onclick="return window.confirm(…)"`（`Views\OrdTf\Detail.cshtml`）で、**画面の側で出る**。確認の表示も「いいえ」も**サーバへの要求にならない**（「いいえ」は送信を止めるだけ）ので、前の知らせが消える・残る応答が無い（ケース 1 と同じ。ケース 3 だけの経路）。ケースにしない |
| DEC-ORD-23・96・104（最終ページ・保持ページ番号。106 が同じに決めた） | 当たる（106 の理由） | EC-1〜EC-6 |
| DEC-ORD-06・DEC-CMN-08（移動先のページが無いとき最終ページ・入力欄には今のページ番号） | 当たる | EC-1〜EC-6（`#pageNo`） |
| DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態で戻る） | 当たる | EC-2〜EC-6 |
| DEC-ORD-40（顧客選択・商品選択の `ERR-NOTFOUND` は一覧へ戻る） | 当たる | EC-2・EC-3 |
| DEC-ORD-81・95（出荷済で止まったら詳細を最新に読み直す・詳細の「編集」で出荷済と分かった後の表示） | 当たる（107 の理由・同じ形） | EC-8・EC-9 |
| DEC-ORD-78（出荷済の受注は削除できない＝削除ボタンを非活性） | 当たる | EC-8・EC-9（`#btnMain1` の非活性） |
| DEC-ORD-73（商品マスタに無い明細の警告） | 当たる | EC-9・EC-10 の警告あり |
| DEC-ORD-87・100・101（保存の衝突と出荷済・保存の出荷済 ERR-BIZ で詳細へ戻る） | 当たる | EC-11 |
| DEC-CMN-03（NULL の送料は 0 として合計に足す）・DEC-ORD-01（空のまま保存すると 0 で保存） | 当たる（DEC-ORD-109 の理由。EC-7 の根拠には付けない） | 保存の 0 は B層のテストの `[Basis("DEC-ORD-01")]` が守る |
| DEC-CMN-17（一覧へ戻ったときの知らせを次の操作で残さない） | 当たる | EC-1〜EC-6（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-CMN-05（項目単位の検証は項目の直下） | 当たる | EC-7（`#FreightError` が空） |
| DEC-ORD-51・52（出荷ダイアログを閉じた後・ERR-NOTFOUND の一覧の再検索） | 当たらない（この回の範囲外） | 出荷ダイアログからの一覧の再検索の道。7 章の申告 |
| DEC-ORD-108（明細の単価を空にして確定するか：定めない） | 当たらない | 範囲外（定めない。期待にしない） |

### 3.2 DEC-CMN-18・19 が Core（ケース 2）に当たるか（確かめた）

- **DEC-CMN-18**（窓・ブラウザを閉じる操作は「離脱操作」に入るか。決定：**定めない**）：決定記録が Web に当たると書いている。**当たるが、定めない決定なので、テストの期待にしない**（ケースは作らない）。ケース 2 の作りの確かめ：画面の script・ビュー・コントローラーに `beforeunload` は無い（`MVC_Sample_Core\MVC_Sample` の `Views`・`wwwroot\js`・`Controllers` を検索した。ライブラリを除く）。確認を出す作りにするときは、キャンセル（`EV-ORD-309` 手順 1・DEC-ORD-37）と同じ文言・判定にする（決定記録の条件）。**新しい仕様の決定は要らない**。
- **DEC-CMN-19**（表の中の項目〔セル〕の違反の文言を常に見える形で出すか）：決定記録が「Web（項目の直下に文言を出す作り）では、この問いは起きない」と書いている。**当たらない**（ケース 2 の明細入力表は HTML の `<input>` と直下の文言）。ケースは作らない。

## 4. 画面の E2E（足す・強める）

共通の前提：`[SetUp]` でログイン（既存）、テストが入れたデータ（2198 年）を使う。「K」はテストが入れた顧客。`i 番目` は `NewOrdersSequence`（受注日 = `2198/01/01` + i 日）の i 番目（1 から）。一覧の検索は `ListSearchAsync(k)`（`OrdTfEditScreenTests`）。確認ダイアログは `page.Dialog` で受けて `dialogs` に記録し、承認する（既存。`acceptDialog = true`）。`MsgCancel` =「入力内容は保存されません。よろしいですか？」。

### 4.1 テストのクラスに足す private なメソッド・定数（補助のファイルは変えない）

| 足すもの | 内容 |
| --- | --- |
| `OpenLastPageAsync(string k, List<int> ids)`（`OrdTfEditScreenTests`） | 一覧を開いて K で検索し、`#btnPageLast` →「3 / 3 ページ」・「全 41 件」・1 行 = i = 1（`ExpectListAsync`）まで。EC-1〜EC-6 が使う |
| `ExpectLastPageReturnAsync(string k, List<int> ids, string check, bool notFoundRow, Action afterDisplay = null)`（`OrdTfEditScreenTests`） | 1.2 の共通の確かめ。`notFoundRow` が true なら `#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ、false なら空。`afterDisplay` は戻った一覧の確かめの直後（「復帰」で受注を足す前）の追加の確かめ。「前へ」「復帰」は 1.2 のとおり。**`OrdTfDetailScreenTests` の同名の既存メソッド（`MsgNotFound` の 1 行に決め打ち。`ExpectPageAsync`・`ClickOrderIdAsync` を使う）の写し**で、既存は変えない。`OrdTfEditScreenTests` には `ExpectPageAsync`・`ClickOrderIdAsync` が無いので、同じ中身をその場に書く（`#pageInfo`・`#totalCount` の 2 つの `Expect`、`ListCell(0, 0).Locator("a")`） |
| `NewSavableOrder()`（`OrdTfShipScreenTests`。EC-10 の `保存`・EC-11 が使う） | `NewCustomer`・`data.NewEmployee`・`NewShipper`・`NewProduct`・`data.NewOrder`（担当者・送料 5.00・出荷先 5 項目）・`NewDetail`（数量 1）で、編集できる受注を作って返す。**既存の `NewEs`・`NewEsOrder` は変えない**。`TestData.cs` に足さない |
| `SaveEditedAsync`（計画。**足さなかった**） | EC-10 の `保存` は詳細から `#btnEdit` で編集の画面へ入り、EC-11 は保存の操作をその場に書いたので、共通のメソッドは作らなかった（9.7） |
| `OpenAndCloseThenExpectNoCarriedAsync(int o, params MsgRow[] rowsAfterClose)`（`OrdTfShipScreenTests`。EC-10・EC-11 の共通の後半） | 前提の確かめ（知らせが出ていること）の後に、`#btnShip`（ダイアログが見える）→ `BumpOrder(o, 99.00)` → `#btnShipClose` → ダイアログが閉じ（`ExpectDialogClosedAsync`）・`#freight` =「99.00」・`#orderId` = o・`#messageArea` が `rowsAfterClose` の行（無ければ空）。定数 3 つ（`MsgShipped`＝「出荷済の受注は編集できません。」・`MsgShippedFromDetail`＝「出荷済の受注は編集できません。出荷を取り消してから編集してください。」・`MsgMissing`＝「商品マスタに無い商品の明細があります。」）も同じクラスに足す（`MsgConflict` は既存） |

### 4.2 `DEC-ORD-107`：既存の 2 ケースに最新の表示の期待を足す（期待を強める変更）

| # | ケース | 根拠 | 前提 | 操作 | 期待（**既存の `Expect`・`Assert` は変えず足す**） | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-8 | `詳細の編集_表示後に出荷確定されたら遷移せずエラー`（既存。**`OrdTfEditScreenTests`**）に足す | 既存の根拠（`EV-ORD-202`・`ORD-T4`・`ERR-BIZ`・規約：同時に当たるメッセージ）に、**`DEC-ORD-107`・`EV-ORD-201` 手順 8・`DEC-ORD-78`・`ORD-T7`** を `[Basis]` で足す | 既存のまま（`NewEditOrder`。詳細を開き `#btnEdit` が活性。`TestData.ShipOrder(o)`＝出荷日が今日） | 既存のまま（`#btnEdit` を押す） | 既存（エラーの 1 行・`#orderId` が `o`・`#CustomerID` が無い）に**足す**（既存の最後の `#CustomerID` の期待の後）：`#shippedDate` =**今日**（`yyyy/MM/dd`）・`#status` =「出荷済」・**`#btnEdit` が非活性・`#btnMain1`（削除）が非活性** | ケース 1 の EC-8 と同じ中身。**置き場がケース 2 は `OrdTfEditScreenTests`**（ケース 1・3 は `OrdTfDetailScreenTests`）。応答は `EditStart` が詳細へリダイレクトし、`Detail` の GET が読み直す（ケース 1 と同じ作り）。読み直さない作りは、出荷日が空・ボタンが活性のまま残り、足した行で落ちる |
| EC-9 | `詳細の編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る`（既存。`OrdTfEditScreenTests`）に足す | 既存の根拠に、**`DEC-ORD-107`・`DEC-ORD-78`** を足す | 既存のまま（`NewOrderWithMissingAsync`：商品マスタに無い明細のある受注） | 既存のまま | 既存（エラーが先・警告が後の 2 行。`#CustomerID` が無い）に**足す**（既存の `#CustomerID` の期待の後。最後の `ExpectRowsAsync` の前でも後でもよい。実物の位置を 9 章に書く）：`#shippedDate` =**今日**・**`#btnEdit`・`#btnMain1` が非活性**。警告は 1 行のまま（重ねて出さない） | ケース 1 の EC-9 と同じ。置き場が `OrdTfEditScreenTests` |

- 足す `Expect` は、`ToHaveTextAsync`（`#shippedDate`・`#status`）・`ToBeDisabledAsync`（`#btnEdit`・`#btnMain1`）。

### 4.3 `DEC-ORD-106`：登録・編集から一覧へ戻る 6 本の道（保持したページが無くなっていたら最終ページ）

**どの道を確かめるか（選んだ理由）**：`DEC-ORD-106` の対象は 6 本の道で、**どれも省かず、1 本ずつケースにする**（ケース 1・3 と同じ考え）。**一覧の復元（`Back`。`/OrdTf/Back`）は 6 本とも共通**だが、道ごとに**入口のアクションと画面の script の引き金が別**で、一覧へ持たせる知らせ（`PushMessage(TempMessage, …)`）の積み方も別である：登録のキャンセル（`Edit.cshtml` の `btnCancel` の script が `cancelUrl`〔`Back`〕へ移す）／顧客選択と商品選択（画面の script が `Missing` へ移す。**ケース 2 は `Missing` の 1 つのアクションに集まる**〔ケース 1 と同じ〕が、引き金の script が別〔顧客の `change`・商品の `change`〕）／保存（`Save` の `BackWithMessage`）／詳細の編集（`EditStart` の `BackWithMessage`）／編集の読み込み（`Edit` の `BackWithMessage`）。代表で済ませると入口の 1 本が一覧の復元を通らなくなっても気付けないので、**代表では足りない**。**「前へ」と「復帰」（hidden と Session の 2 か所）は、各道で同じ確かめをするので、道ごとに TestCase を 2 つ**にする（6 メソッド × 2 = 12 ケース）。重くなる分（受注の作成 41〜61 件）は、受注の作成だけで DB の読み書きは軽いので許す。

| 道 | `DEC-ORD-106` の対象 | ケース | クラス |
| --- | --- | --- | --- |
| 登録のキャンセル | `EV-ORD-309` 手順 2 | EC-1 | `OrdTfEditScreenTests` |
| 顧客選択の `ERR-NOTFOUND` | `EV-ORD-302` 手順 2 | EC-2 | `OrdTfEditScreenTests` |
| 商品選択の `ERR-NOTFOUND` | `EV-ORD-306` 手順 3 | EC-3 | `OrdTfEditScreenTests` |
| 保存の `ERR-NOTFOUND` | `EV-ORD-308` 手順 4-2 | EC-4 | `OrdTfEditScreenTests` |
| 詳細の「編集」（編集への遷移）の `ERR-NOTFOUND` | `EV-ORD-202` | EC-5 | **`OrdTfEditScreenTests`**（ケース 2 の `OrdTfDetailScreenTests` に詳細の編集のケースは無く、既存の `詳細の編集_` は `OrdTfEditScreenTests` にある） |
| 編集の読み込みの `ERR-NOTFOUND` | `EV-ORD-301` 手順 3-1 | EC-6 | `OrdTfEditScreenTests`（既存の `編集_存在しない受注はERR_NOTFOUNDで一覧へ` と同じクラス） |

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-1 | キャンセル_登録で保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-309 手順 1・2, 画面遷移 F-3, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件（1.2） | `OpenLastPageAsync`（「3 / 3 ページ」・i = 1 の 1 行）→ `#btnNew`（`#orderId` =「（登録時に採番）」・`#CustomerID` が見える。**入力は変えない**）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → `#btnCancel` → 戻った一覧で、TestCase「前へ」＝1.2 の「前へ」／「復帰」＝1.2 の手順 R | **確認ダイアログが 0 回**（`dialogs` が空。変更が無いので確認なし。EV-ORD-309 手順 1）。戻った一覧：1.2 の共通の確かめ。**`#messageArea` が空** | ケース 1 の EC-1 と同じ（`window.confirm` の `dialogs` で直接見る）。既存の `キャンセル_登録で変更が無ければ確認なしで一覧へ`（ページが残る）とは別（ここはページが減る） |
| EC-2 | 顧客選択_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-302 手順 2, ERR-NOTFOUND, DEC-ORD-40, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、顧客 K2（`NewCustomer('L')`） | `OpenLastPageAsync` → `#btnNew` → `#CustomerID` の選択肢に K2 がある（`option[value=K2]` が 1 件）→ **テストが i = 1 の受注を `DeleteOrder`・K2 を `DeleteCustomer` で消す** → `SelectAsync("#CustomerID", K2)`（顧客情報の取得が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | 戻った一覧：1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**。保持された一覧状態で戻る（`#CustomerID` = K。選んだ K2 ではない） | ケース 1 の EC-2 と同じ。既存の `顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ`（25 件・2 ページ目が残る）は、受注を消さないのでページは減らない（別のケース） |
| EC-3 | 商品選択_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-306 手順 3, ERR-NOTFOUND, DEC-ORD-40, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、商品 P（`NewProduct('A', 12.50)`） | `OpenLastPageAsync` → `#btnNew` → 行 0 の商品の選択肢に P がある（`.line-product option[value=P]` が 1 件）→ **テストが i = 1 の受注を `DeleteOrder`・P を `DeleteProduct` で消す** → `LineSelectAsync(0, P)`（商品情報の取得が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ・`#CustomerID` = K） | EC-2 から写した。違いは、消すものが顧客でなく商品・選ぶ要素が行の商品の選択（1 件ずつ突き合わせた） |
| EC-4 | 保存_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-308 手順 4-2, ERR-NOTFOUND, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewCtx` の K・担当者・商品。K の受注 41 件（`employeeId` を付ける。保存の検証を通すため）。**i = 1 の受注に明細 1 行**（`NewDetail`） | `OpenLastPageAsync` → 先頭行（i = 1）の受注 ID を選ぶ（詳細。`#orderId` = i = 1）→ `#btnEdit`（編集の画面。`#CustomerID` が見える・`#orderId` = i = 1）→ `#Freight` を `7` に変える（変更あり）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → `#btnMain1`（保存）→ 戻った一覧で「前へ」／「復帰」 | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ。**保存の完了の情報を含まない**）。**戻った一覧の共通の確かめの直後（「復帰」で受注を足す前）に `TestData.CountOrdersOfCustomer(K)` が 40**（保存が受注を作らなかった。EV-ORD-308 手順 4-2：更新 0 件はロールバックして ERR-NOTFOUND。編集モードは挿入しない） | 既存の `保存_編集で消されていたらERR_NOTFOUNDで一覧へ`（25 件・ページは残る）の写し。違いは受注の数（41 件）と、最後のページの 1 件が消えること |
| EC-5 | 詳細の編集_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-202, ERR-NOTFOUND, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件（`employeeId` を付ける） | `OpenLastPageAsync` → 先頭行（i = 1）の受注 ID を選ぶ（詳細。`#orderId` = i = 1。`#btnEdit` が活性）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → `page.ClickAsync("#btnEdit")`（`EditStart` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ。**出荷済のエラーは出さない**） | **ケース 2 には、詳細の「編集」の `ERR-NOTFOUND`（ページが残る）の既存のケースが無い**（ケース 1・3 の `詳細の編集_消された受注は一覧へ` に当たるものが `OrdTfEditScreenTests` に見つからない）ので、写し元は無く、この操作はケース 1 の EC-5 の形を、ケース 2 の部品（`RowOf`・`ListCell`）に合わせて書く |
| EC-6 | 編集_読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-301 手順 3-1, ERR-NOTFOUND, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync`（保持した一覧状態＝3 ページ目）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → **`OpenEditAsync(i = 1 の受注 ID)`**（編集の URL を直接開く。`Edit` の読み込みが `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ） | 既存の `編集_存在しない受注はERR_NOTFOUNDで一覧へ`（保持した一覧状態が無い）と違い、**一覧状態を保持してから開く** |

- **EC-2・EC-3 で消すのは、受注（最後のページの 1 件）と、選ぶ顧客・商品の両方**。顧客・商品だけを消すとページは減らない。どの道も、**消す受注は i = 1（最後のページのただ 1 件）**。
- **一覧へ戻るときに運ばれる知らせ**：EC-1 は無し、EC-2〜EC-6 は `MsgNotFound` の 1 行（`DEC-ORD-28`・`40`）。EC-4 は、保存の完了の情報を含まない。

### 4.4 `DEC-ORD-109`：送料を空にして確定したら、違反にせず 0 として合計を求める

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-7 | 送料_空にして確定したら違反にせず0として合計を出し直す（TestCase：登録／編集） | EV-ORD-303 手順 1・2, VAL-NUMERIC, DEC-ORD-109, DEC-CMN-05 | `登録`：`NewCtx`。**`編集`**：`NewCtx` と、K・担当者・配送業者の編集用の受注（`NewEditOrder`：送料 5.00）に**明細 1 行**（P1・単価 10.00・数量 2・割引 0。小計 20.00） | `登録`：`OpenNewWithLineAsync`（行 1 に P1 を数量 2 で入れた。小計 20.00）→ `#Freight` を `5.5`（`SetAsync`）→ `#total` が `25.50`（**前提の確かめ**）→ `#Freight` を空（`SetAsync("#Freight", "")`）。`編集`：`OpenEditAsync(o)` → `#subtotal` が `20.00`・`#total` が `25.00`（**前提の確かめ**。送料 5.00）→ `#Freight` を空 | **`#FreightError` が空**（違反を出さない）。**`#total` が `20.00`**（送料 0 として小計に足す）・**`#subtotal` が `20.00`**。`#messageArea` が空。（`#Freight` 自体の値は期待にしない。空白だけは `DEC-ORD-110` で定めない） | ケース 1 の EC-7 と同じ（送料の確定は画面の script：`checkFreight`）。既存の `送料_変更で合計が変わる`・`送料_不正値はエラーで合計を変えない` に足す形で別のケース（既存は変えない） |

- **空白だけ（`"  "`）は期待にしない**（`DEC-ORD-110`：定めない。TestCase を足さない）。**保存の E2E は足さない**（`DEC-ORD-01` は B層のテストが守る）。

### 4.5 `DEC-CMN-20`：詳細の知らせは、閉じた後の再読み込みに残らない

**ケース 2 で詳細へ運ばれる知らせの積み手を洗い出した**（`MVC_Sample\Controllers\OrdTfController.cs`）。**詳細へ運ぶ入れ物は TempData の `OrdTfDetailMessage`（`PushMessage`＝JSON の一覧に足す・`Detail` の `PopMessages`＝読んで消す。Core の既定の Cookie の TempData）**で、一覧へ運ぶ `TempMessage`・編集へ運ぶ `TempEditMessage` とは別。取り出しは `Detail` の GET の 1 か所（`dm.Messages.AddRange(PopMessages(TempDetailMessage))`。ビューを返す結果なので、読んだキーは消える）。積み手は次のとおり。

| # | 積み手（アクション） | 入れ物 | 知らせ | 確かめる TestCase |
| --- | --- | --- | --- | --- |
| (i)(ii) | `ShipDone`（`ShipSave`・`ShipCancel` の成功。呼び出し元が詳細） | `PushMessage(TempDetailMessage, Info)` | 出荷の確定・取消の完了（情報） | EC-10 の `確定`・`取消`（`確定と警告`は警告が残る側） |
| (iii) | `Save` の成功 | 同 | 保存の完了（情報） | EC-10 の `保存` |
| (iv) | `EditStart` の出荷済 | 同（エラー） | 詳細の「編集」の出荷済のエラー | EC-10 の `詳細の編集のエラー` |
| (v) | `Save` の `ERR-CONFLICT` → `RedirectToEdit` → `Edit` が、読み直した受注が出荷済のとき、運ばれた衝突の行（`TempEditMessage`）と出荷済のエラーを積む | 同（`Edit` の `foreach … PushMessage` ＋ `PushMessage`） | 衝突と出荷済のエラーの 2 行 | EC-11 の `保存の衝突と出荷済` |
| (vi-a) | `Save` の出荷済 `ERR-BIZ`（`DEC-ORD-100`・`101`） | 同（エラー） | 出荷済のエラー | EC-11 の `保存の出荷済` |
| (vi-b) | `Edit` の読み込みの出荷済 | 同（エラー。衝突の行を伴わない） | 出荷済のエラー | EC-11 の `編集の読み込みの出荷済` |

- **ケース 1 と同じ線**（決定のレポートの決定 2：エラーの知らせも「など」に入る。DEC-ORD-106 とそろえて、**積み手が別の入口ごとに 1 つ、代表で済ませない**）。**ケース 1 と同じ作り・同じ入れ物の型**（TempData）で、違いは (a) JSON の一覧で持つこと・(b) リダイレクトの結果が `IKeepTempDataResult` で、読んだキーも残すこと（`Detail` の ERR-NOTFOUND・`Edit` が読んだ後に `TempData.Remove` している。**詳細の GET〔ビューを返す結果〕は読んだキーを消す**ので、EC-10・EC-11 は消える側を見る）。**(iv) も入れ物に積む**（ケース 3 と違い、ケース 1 と同じ）。
- **衝突だけで出荷済でない保存の `ERR-CONFLICT`** は、編集の画面に留まり（詳細へ運ばれない）、詳細の出荷ダイアログが無いので対象外。
- **`DEC-CMN-21`（削除の確認の表示・「いいえ」）は、ケース 2 では起きない**（3.1。確認は画面の `window.confirm` で、要求にならない）。ケースにしない。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-10 | 閉じる_詳細の完了の知らせは次の操作の後に残らない（TestCase：確定／取消／確定と警告／保存／詳細の編集のエラー） | DEC-CMN-20, EV-ORD-205 手順 2, EV-ORD-201, EV-ORD-402・403 手順 8, EV-ORD-404 手順 2, DEC-ORD-55, DEC-CMN-17, DEC-ORD-73（確定と警告）, EV-ORD-308 手順 6（保存）, EV-ORD-202 手順 1・ORD-T4（詳細の編集のエラー） | `確定`：`NewEs()`（未出荷。明細 P1 数量 3・P2 数量 2）。`取消`：`NewEs(7, 3, Shipped0405, 7.25m)`（出荷済）。`確定と警告`：`NewEs()` に、商品マスタに無い明細（`NewProduct('Z')` の明細を足し、商品を `DeleteProduct`）を足す。`保存`：`NewSavableOrder()`（4.1）。`詳細の編集のエラー`：`NewEs()`（未出荷） | `OpenFromDetailAsync(o)`（詳細からダイアログを開く）→ `確定`・`確定と警告`：`FillShipAsync("2198-05-01", S1, "20")` → `#shipMain1`／`取消`：`#shipMain2`（確認は承認）／`保存`：詳細を開く → `#btnEdit`（編集の画面。`#CustomerID` が見える）→ `#Freight` を `7` に変える（`SetAsync`）→ `#btnMain1`（保存）→ `#detailList` が見え、保存の完了の知らせが出る／`詳細の編集のエラー`：詳細を開く → `#btnEdit` が活性 → `TestData.ShipOrder(o)` → `#btnEdit`（遷移せずエラー）。→ **前提の確かめ**：`確定`・`確定と警告`＝`受注 ID o の出荷情報を更新しました。`の情報 1 行〔`確定と警告`は警告 `MsgMissing` の 1 行も。警告が先・情報が後〕、`取消`＝`受注 ID o の出荷を取り消しました。`の情報 1 行、`保存`＝`受注 ID o を保存しました。`の情報 1 行、`詳細の編集のエラー`＝`MsgShippedFromDetail` のエラー 1 行 → `OpenAndCloseThenExpectNoCarriedAsync(o, …)`（4.1：もう一度 `#btnShip` → `BumpOrder(o, 99.00)`〔再読み込みの印〕→ `#btnShipClose`） | ダイアログが閉じる。**`#freight` =「99.00」**（詳細が再読み込みされた）。**`#messageArea` が、`確定`・`取消`・`保存`・`詳細の編集のエラー`は空**（`ExpectNoRowsAsync`。前の知らせが無い）、**`確定と警告`は警告 `MsgMissing` の 1 行だけ**。`#orderId` = o | ケース 1 の EC-10 と同じ。`確定`・`取消`・`確定と警告`の前提の確かめは、`OrdTfShipScreenTests` の既存の `ExpectRowsAsync(…, InfoRow(…))` の形（`ExpectListMessageAsync` は種類の正規表現を取る別の署名なので使わない）。ケース 2 の `詳細の編集のエラー`は、`EditStart` が `TempData` に積んで詳細へリダイレクトする（ケース 3 と違う） |
| EC-11 | 閉じる_保存と編集の出荷済のエラーは次の操作の後に残らない（TestCase：保存の衝突と出荷済／保存の出荷済／編集の読み込みの出荷済） | DEC-CMN-20（決定 2：エラーの知らせも「など」に入る）, DEC-CMN-17, EV-ORD-205 手順 2, EV-ORD-404 手順 2, EV-ORD-201 手順 8, DEC-ORD-87（保存の衝突と出荷済）, DEC-ORD-100・101（保存の出荷済）, EV-ORD-308, EV-ORD-301 手順 3-2, ERR-CONFLICT, ERR-BIZ, ORD-T4 | 3 ケースとも `NewSavableOrder()`。`編集の読み込みの出荷済`は、それに `TestData.SetShippedDate(o, 今日)` を当てて出荷済にする | `保存の衝突と出荷済`・`保存の出荷済`：編集の URL を開く（`#orderId` = o）→ `#Freight` を `7` に変える（`SetAsync`）→ 他の利用者の更新を模す（`保存の衝突と出荷済`＝`TestData.ShipOrder(o)`＝出荷日と RowVersion + 1・衝突と出荷済が同時。`保存の出荷済`＝`TestData.SetShippedDate(o, 今日)`＝出荷日だけ。RowVersion は変えない。DEC-ORD-100）→ `#btnMain1`（保存）→ `#detailList` が見え・`#CustomerID` が無い。`編集の読み込みの出荷済`：`SetShippedDate` の後に `OpenEditAsync(o)`（詳細へ戻る）。→ **前提の確かめ**：詳細が出て `#CustomerID` が無く、`#messageArea` が `保存の衝突と出荷済`＝`ExpectRowsAsync((エラー, MsgConflict), (エラー, MsgShipped))` の 2 行、ほかの 2 つ＝`MsgShipped` の 1 行だけ → `OpenAndCloseThenExpectNoCarriedAsync(o)` | EC-10 と同じ（ダイアログが閉じ・`#freight` =「99.00」・`#messageArea` が空・`#orderId` = o） | ケース 1 の EC-11 と同じ。既存の `保存_出荷確定の後の保存は…ERR_CONFLICTと出荷済のエラーを出す`・`保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻りERR_BIZを出す`・`編集_出荷済は編集させず詳細へ戻す` と同じ前提・同じ戻りの行。**3 ケースは積み手と運ぶ行が違う**（8 章の M-14e〜g が別々に落とす） |

### 4.6 数

- **追加：E2E 9 メソッド・22 テストケース**（EC-1〜EC-6 が各 2 ケース＝12、EC-7 が 2 ケース〔登録・編集〕、EC-10 が 5 ケース、EC-11 が 3 ケース）。**強める既存のメソッド 2**（EC-8・EC-9。ケース数は増えない）。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 根拠はすべて仕様の ID（`EV-*`・`ERR-*`・`VAL-*`・`DEC-*`・画面遷移 `F-*`）。**仕様に無い期待は無い**（`#pageNo` の値は `DEC-CMN-08`、`#status` =「出荷済」は `ORD-T7` と `EV-ORD-201` 手順 5）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 6 本の道（EC-1〜EC-6）以外の、`DEC-ORD-106` の対象 | 6 本で全部（`EV-ORD-309` 手順 2・`302` 手順 2・`306` 手順 3・`308` 手順 4-2・`202`・`301` 手順 3-1）。足りない道は無い（下の編集モードの行を除く） |
| 編集モードの顧客選択・商品選択の `ERR-NOTFOUND`（`EV-ORD-302`・`306` はモードを限らない） | 入口が登録モードと同じ画面の script（`loadCustomer`・`loadProduct`）と同じ `Missing` で、モードで分かれない。EC-2・EC-3 で足りると判断した。モードで分かれる作りに変わったら足す |
| 保存の `ERR-CONFLICT` のあと編集の読み込みで受注が消える道（既存の `保存_ERR_CONFLICTの後の編集の読み込みで受注が消えるか出荷されても…`） | 別の決定（`DEC-ORD-93`〜`95`・`102`）の道。ページが減る形は、一覧の復元が共通なので EC-6 で足りる |
| 詳細の読み込み・削除・帳票の `ERR-NOTFOUND` でページが無くなる道 | 作成済み（`OrdTfDetailCatchup` の CU-1・CU-2。帳票は `OrdTfReportScreenTests`）。`DEC-ORD-106` の対象でない |
| 保存の成功の後に詳細の表示で受注が消える道 | 別の決定（`DEC-ORD-92`）の既存のケース |
| 登録のキャンセルで入力がある（確認を出す）道でページが無くなる形 | 確認の有無は `DEC-ORD-37`・既存のケースが守る。ページの復元は確認の後の同じ `Back`（EC-1 が変更なしで確かめる） |
| 登録のキャンセル以外のモード（編集のキャンセル） | `EV-ORD-309` 手順 2 の編集の戻り先は詳細で、一覧でない（`DEC-ORD-106` の対象は登録のキャンセルだけ） |
| 空白だけの送料 | `DEC-ORD-110`：定めない。EC-7 に「空白だけ」の TestCase を足さない |
| 送料を空のまま保存するケース | `DEC-ORD-01`。B層のテストが守る（`[Basis("DEC-ORD-01")]`）。`DEC-ORD-109` の対象は確定のときの合計 |
| 窓・ブラウザを閉じる操作 | `DEC-CMN-18`：定めない（3.2） |
| 削除の確認の表示・「いいえ」（`DEC-CMN-21`） | ケース 2 では、確認が画面の `window.confirm` で、要求が出ないので、この経路が起きない（3.1）。ケースにしない |
| 出荷ダイアログの `ERR-NOTFOUND`・確定・取消・閉じるで再検索した一覧でページが無くなる道 | `DEC-ORD-51`・`52` が決めた。この回の 4 つの決定でない。範囲外（7 章の申告） |
| 衝突だけで出荷済でない保存の `ERR-CONFLICT` | 編集の画面に留まり、詳細へ運ばれない（4.5） |
| `DEC-CMN-20` の一覧への知らせ（`DEC-CMN-17`） | 作成済み（`次の操作_…` のケース） |

## 6. 仕様の決定（人に上げる）

**0 件。** 4 つの決定が期待を決めている。**根拠の ID を付けられないケースは無い**。**仕様の決定の候補も無い**：ケース 1・3 で出た 3 件（空白だけの送料＝`DEC-ORD-110`・`DEC-CMN-20` の「など」の線＝決定のレポートの決定 2・削除の確認の表示と「いいえ」＝`DEC-CMN-21`）は決まっており、このケースにそのまま当てた（`DEC-CMN-21` は起きない経路。3.1。3.2 で DEC-CMN-18・19 も確かめた）。

## 7. 申告（表に無い条件・期待・範囲外の気付き）

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **ケース 2 に固有の気付き**：(a) ケース 2 の `OrdTfEditScreenTests` には、**詳細の「編集」の `ERR-NOTFOUND`（ページが残る）の既存のケースが見つからない**（ケース 1・3 の `詳細の編集_消された受注は一覧へ` に当たるもの）。EC-5 は、ページが減る形でこの道を確かめるので、`DEC-ORD-28`（`ERR-NOTFOUND` で一覧へ戻る）の道としては守られる。ページが残る形を足すかは、この回の範囲外（司令役の判断）。(b) `EV-ORD-202` のケース（EC-8・EC-9 の強める 2 ケース）が `OrdTfDetailScreenTests` でなく `OrdTfEditScreenTests` にある（ケース 1・3 と置き場が違う）。
- **ケース 1・3 から引き継いだ範囲外の気付き**：出荷ダイアログの `ERR-NOTFOUND`（`DEC-ORD-52`）で一覧へ戻るとき、保持したページが無くなっている道を確かめる E2E が `OrdTfShipScreenTests` にあるかは、この回で確かめていない（`DEC-ORD-51` は最終ページと決めている）。
- 既存の `キャンセル_登録で変更があり承認すると保持した一覧状態の一覧へ戻る` は、EC-1 とは別（確認を出す・ページが残る 2 / 3）。

## 8. 段 2 の確かめ方（予定）

- **最初から通る見込み**：EC-1〜EC-11 の全部（代行役が作りは合っていると読んだ。HEAD の実装で流して確かめる。**見込みで書かない**）。通らないものがあれば、作りの誤りとして段 3・4 で直す。通ったケースは、**壊す確かめで、意図した期待の行で落ちることを示す**（`TESTING.md` 4。壊す箇所・落ちたケース・**落ち方の例（`But was:` など実際の値を省略せずに）**・戻した後の結果を 9 章に書く。壊し方が効かず別の形で壊れても「落ちた」になるので、落ち方の値が意図した壊し方の値かを見る。**起動の失敗・時間切れ・別の行で落ちたものは「落ちた」に数えない**。壊す・組み立て・流しを `&&`・`;` でつながない。**組み立ての失敗を必ず確かめる**。起動の前の外の E2E・メモリの確かめも別のコマンド）。**ケース 2 は `.cshtml` もビルドで組まれる**ので、ビューを壊すときも `dotnet build` を通し、`BUILD OK` を確かめてから流す。
- **段 2 の最初の実測（積む側に印を足すだけでは効かないか）**：ケース 1 では、積む側に `TempData.Keep` を足すだけでは 8 ケースが通ることが実測で分かった。**ケース 2（Core の Cookie の TempData）で同じことが起きるかを、最初に実測する**：積み手（`ShipDone`・`Edit` の出荷済・`Save` の成功・出荷済・`EditStart`）の `PushMessage(TempDetailMessage, …)` の直後に `TempData.Keep(TempDetailMessage)` を足し、EC-10・EC-11 の 8 ケースを流す。**通る見込み**（`Detail` の GET がビューを返す結果で、読んだキーを消す。積む側の `Keep` は、書いただけの値には効かない）。通らなければ、その落ち方を書く。
- **壊す確かめの計画**（`MVC_Sample\Controllers\OrdTfController.cs`・`Views\OrdTf\*.cshtml`・`wwwroot\js\app\ordtf-ship.js` を 1 か所ずつ一時的に壊し、`dotnet build` を通し、流し、戻す。戻したファイルは更新時刻を今にしてから組み直す）。**足した期待のどれもが、いずれかの壊し方で落ちる**ようにした（下の「期待と壊し方の対応」）。行番号は計画の時点（HEAD）のもの。

| 壊す箇所 | 壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| M-1：`Back` の復元のページ（`OrdTfController.cs` の 505 行付近） | `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)` を `ExecuteSearch(model, 1)` にする | EC-1〜EC-6 の全 12 ケース。戻った一覧の `#pageInfo`：`Locator expected to have text '2 / 2 ページ' But was: '1 / 2 ページ'` |
| M-2：hidden の保持ページ | `Back` の `SaveState(model)` の後に `model.PPageNo = st.PageNo;`（hidden だけ元のページ 3） | 「前へ」6 ケース（「復帰」6 ケースは通る）。`expected '1 / 2 ページ' But was: '2 / 2 ページ'` |
| M-3：Session の保持ページ | `SaveState` の間だけ `model.PPageNo = st.PageNo`（Session にだけ元のページ 3 を保持） | 「復帰」6 ケース（「前へ」6 ケースは通る）。`expected '2 / 3 ページ' But was: '3 / 3 ページ'` |
| M-4（EC-1 の入口）：`Edit.cshtml` の `cancelUrl`（33 行） | 登録のとき `Url.Action("Back")` を `Url.Action("Index")` にする | EC-1 の 2 ケース。戻った一覧の `#CustomerID`：`expected value '<K>' But was: ''`（既定の一覧） |
| M-5（EC-2・EC-3 の入口）：`Missing`（757〜759 行） | `return this.BackWithMessage(OrdTfBusiness.MsgNotFound, true);` を `return RedirectToAction("Index");` にする | EC-2・EC-3 の 4 ケース。`#messageArea`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` |
| M-6（EC-4 の入口）：`Save` の ERR-NOTFOUND（658 行） | 同上（`BackWithMessage` → `RedirectToAction("Index")`） | EC-4 の 2 ケース。同じ形 |
| M-7（EC-5 の入口）：`EditStart` の ERR-NOTFOUND（698 行） | 同上 | EC-5 の 2 ケース。同じ形 |
| M-8（EC-6 の入口）：`Edit` の ERR-NOTFOUND（585 行） | 同上 | EC-6 の 2 ケース。同じ形 |
| M-9（EC-8・EC-9）：編集・削除の非活性 | `Detail.cshtml` の `#btnEdit`（79 行）の `disabled="@(!d.CanEdit)"` を `disabled="@(false)"`（M-9a）。`#btnMain1`（59 行）の同じ属性を `disabled="@(false)"`（M-9b。削除だけ） | EC-8・EC-9。足した `#btnEdit`（M-9a）・`#btnMain1`（M-9b）の `ToBeDisabledAsync`：`Locator expected to be disabled` |
| M-10（EC-8・EC-9）：出荷日の表示 | `Detail.cshtml` の `#shippedDate`（95 行）の中身を空にする | EC-8・EC-9。足した `#shippedDate`：`expected '<今日>' But was: ''` |
| M-11（EC-8・EC-9：読み直さない形） | **当てない**（ケース 1 と同じ理由：詳細の「編集」の応答が詳細の再 GET で、`Detail` が必ず読み直す。自然に壊せない。M-9・M-10 で代える） | — |
| M-12（EC-7）：空の送料を違反にする | `Edit.cshtml` の `checkFreight`（415 行）の `if (t === '') { … }` を `el.textContent = '送料は 0 以上の数値で入力してください。'; return;`（`freightCents` は前のまま）にする | EC-7 の 2 ケース。`#FreightError`：`Locator expected to have text matching regex '^\s*$' But was: '送料は 0 以上の数値で入力してください。'` |
| M-13（EC-7）：空の送料で合計を出し直さない | 同じ分岐から `freightCents = 0n;` だけを外す（違反は出さないが、前の送料が合計に残る） | EC-7 の 2 ケース。`#total`：`登録`＝`expected '20.00' But was: '25.50'`、`編集`＝`But was: '25.00'` |
| M-14：取り出し側（`Detail` の GET） | `dm.Messages.AddRange(PopMessages(TempDetailMessage));`（437 行）の直後に `TempData.Keep(TempDetailMessage);` を足す | EC-10 の 5 ケース・EC-11 の 3 ケースの **8 ケースすべて**（ケース 2 は (iv) も `TempData` に積むので、`詳細の編集のエラー`も落ちる見込み。ケース 3 は (iv) を積まないので 7 ケースだった。段 2 で実測して書く）。最後の `#messageArea`：`期待 0／実際 1：[(text-info) …]` など |
| M-14b：積み手 (iii) `Save` の成功（646 行） | `PushMessage(TempDetailMessage, …)` を、TempData でなく **Session の別キー `OrdTfDetailStale` にだけ書く**形に置き換え（`PushStale`。JSON の一覧）、`Detail` の GET がそのキーを**消さずに**毎回 `dm.Messages` に足す（同じ知らせを 2 重に置かない。前提の確かめが 1 行で通る） | EC-10 の `保存` だけ。最後の `#messageArea`：`期待 0／実際 1：[(text-info) 受注 ID … を保存しました。]` |
| M-14c：積み手 (iv) `EditStart`（702 行） | 同上（出荷済のエラーの `PushMessage` を `PushStale` に置き換える） | EC-10 の `詳細の編集のエラー` だけ。`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]` |
| M-14d：積み手 (i)(ii) `ShipDone`（1070 行） | 同上（詳細向けの `PushMessage` を `PushStale` に） | EC-10 の `確定`・`取消`・`確定と警告`。`期待 0／実際 1：[(text-info) 受注 ID … の出荷情報を更新しました。]` など。`確定と警告`は `期待 1：Warning:商品マスタに無い商品の明細があります。／実際 2：[(text-warning) 商品マスタに無い商品の明細があります。 \| (text-info) 受注 ID nnn の出荷情報を更新しました。]` |
| M-14e：積み手 (v)・(vi-b) `Edit` の出荷済（579〜580 行。衝突の行を運ぶ `foreach` と出荷済のエラー） | 同上（2 つの `PushMessage` を `PushStale` に） | EC-11 の `保存の衝突と出荷済`・`編集の読み込みの出荷済`（`保存の出荷済`は通る）。`保存の衝突と出荷済`＝`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]`、`編集の読み込みの出荷済`＝`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]` |
| M-14f：積み手 (vi-a) `Save` の出荷済（663 行） | 同上 | EC-11 の `保存の出荷済` だけ。`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]` |
| M-15：閉じるが再読み込みしない | `wwwroot\js\app\ordtf-ship.js` の「閉じる」の再読み込み（100 行）を、ダイアログを閉じるだけ（中身を空にする）に | EC-10・EC-11 の全 8 ケース。`#freight`：`expected '99.00' But was: '<前の送料>'`（前提の完了の知らせは `ShipDone` のリダイレクトで出るので、前提は通る見込み。**前提で先に落ちるケースが出たら、2 回目の閉じるだけ再読み込みしない形（M-15b）に替える**） |
| M-16：保存が受注を作る | `Save` の ERR-NOTFOUND の分岐の `return` の前に `pv.Mode = "new"; await new OrdTfBusiness().DoBusinessLogicAsync(pv, Iso);`（消えた受注を登録として作り直す。B層は変えない） | EC-4 の 2 ケース。作り直した受注は編集の画面の受注日（消した i = 1 と同じ）で 3 ページ目の 1 件になり、41 件・3 ページに戻る。`#pageInfo` が `expected '2 / 2 ページ' But was: '3 / 3 ページ'` で落ちる見込み（ケース 1・3 と同じ） |
| M-17：詳細の状況 | `Detail.cshtml` の `#status`（90 行）の中身を `未出荷` に固定する | EC-8 の足した `#status`：`expected '出荷済' But was: '未出荷'`（EC-9 は `#status` を見ないので通る） |
| M-18：確認が出ないこと | `Edit.cshtml` の `btnCancel` の条件（533 行）を `!window.confirm(MSG_CANCEL)` にする（いつも確認を出す） | EC-1 の 2 ケース。`Assert.That(dialogs, Is.Empty, "変更が無いので確認は出ない")`：`Expected: <empty> But was: < "入力内容は保存されません。よろしいですか？" >`（Core は `.cshtml` を組み直す） |
| M-19b：一覧の総件数（`?back` の要求のときだけ） | `Back` の `ExecuteSearch` の後で、結果の総件数の表示を 1 つ減らす（`Back` のときだけ。`Index`・`Search` では壊さない） | EC-1〜EC-6 の `#totalCount`：`expected '全 40 件' But was: '全 39 件'`（`#pageInfo` が通ってから落ちる） |
| M-20b：一覧の行（`Back` のときだけ） | `Back` で、一覧の先頭の 1 行を除く | EC-1〜EC-6 の `ExpectListAsync`：`expected count '20' But was: '19'` |
| M-21b：入力欄のページ番号（`Back` のときだけ） | `Index.cshtml` の `#pageNo` の `value`（187 行）を、`Back` のときだけ `1` に固定する | EC-1〜EC-6 の `#pageNo`：`expected value '2' But was: '1'` |

- **期待と壊し方の対応（足した期待のどれもが、いずれかの壊し方で落ちる）**：
  - EC-1〜EC-6：`#orderList` が見える・`#orderId` が無い＝M-4〜M-8／`#messageArea`＝M-4〜M-8／`#CustomerID` = K＝M-4／`#pageInfo`＝M-1／`#totalCount`＝M-19b／一覧の行＝M-20b／`#pageNo`＝M-21b／「前へ」＝M-2／「復帰」＝M-3／EC-1 の確認なし＝M-18／EC-4 の受注数 40＝M-16。
  - EC-7：`#FreightError`＝M-12／`#total`＝M-13／`#subtotal`・`#messageArea` は単独では落ちない（前提の確かめと同じ値を見る補助。申告）。
  - EC-8・EC-9：`#shippedDate`＝M-10／`#btnEdit`＝M-9a／`#btnMain1`＝M-9b／`#status`（EC-8）＝M-17。
  - EC-10・EC-11：`#freight` =「99.00」＝M-15／`#messageArea`＝M-14（取り出し側）・M-14b〜f（積み手ごと）／`#orderId` は単独では落ちない（補助）。
- **M-19b・M-20b・M-21b を「戻る要求のときだけ」にする理由**：一覧の表示を常に壊すと、最終ページを開くとき（`OpenLastPageAsync`）の前提の確かめ（`全 41 件`）で先に落ちる（ケース 3 で実測）。
- **既存のケースへの影響**：壊す確かめのたびに、壊した箇所を通る既存のケースが落ちるのは当然。見るのは、**足したケースが意図した行で落ちること**。
- **補助を変えない**ので、「補助を変えたら読む先が正しいことを Red で確かめる」は、**Edit クラスに足す private な 2 つのメソッド（4.1）と、Ship クラスに足す private な 2 つのメソッド**で行う：既存の画面を使って、`ExpectLastPageReturnAsync` が読む要素が**戻った一覧のもの**であり、直前の登録・編集の画面の同名の要素でない（`#orderList` が見える・`#orderId` が 0 件を先に確かめる）こと、`OpenAndCloseThenExpectNoCarriedAsync` が読む `#freight`・`#messageArea` が**親（詳細）のもの**であることを、M-1〜M-8・M-15 の落ち方で確かめる。段 2 の報告に、その確かめ方を書く。
- **探り（段 1 では流していない）**：(1) 登録の `#btnCancel`（変更なし）が、確認を出さず `/OrdTf/Back` へ移ること。(2) 顧客・商品の選択の `ERR-NOTFOUND` が `/OrdTf/Missing` を通ること。(3) 編集の URL の直接の GET（EC-6）が、保持した一覧状態で一覧へ戻ること。(4) 空の送料の合計が、`25.50` から `20.00` に変わること。(5) 詳細の「編集」の後の `#shippedDate` が今日の日付で、`#btnEdit`・`#btnMain1` が非活性であること。(6) 出荷済の受注（`ShipOrder` の後）でも、`#btnShip` でダイアログが開くこと。(7) **ケース 2 の TempData の `Keep` の効き方**（上の最初の実測）。
- **既存のケース**：足した後に、`OrdTfEditScreenTests`・`OrdTfShipScreenTests` の既存のケースを（クラスごとに別のコマンドで）流して、1 件も落ちないことを確かめる（2 章）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs`（EC-1〜EC-9 と 4.1 の 2 つのメソッド）・`OrdTfShipScreenTests.cs`（EC-10・EC-11 と 4.1 の 2 つのメソッド・定数 3 つ）。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs` は変えない。

## 9. 段 2（Red）の結果（実装役。2026-12-19。仕様 NorthwindDbSampleSpec@1520a56。時刻は 07:37〜08:40）

### 9.1 結論

- **足した 22 ケース（E2E 9 メソッド）と、強めた既存の 2 ケース（EC-8・EC-9）は、すべて最初から通った**（Red の落ちるテストは無い。代行役の読みどおり、作りは 4 つの決定に合っている）。**作りの誤りでもテストの誤りでもない。段 3・4 は無い**。`--list-tests` は 352 件（既存 330 + 足した 22）。
- 通ったテストが実装を見ていることを、**壊す確かめ**（9.3）で示した。**8 章の M-1〜M-10・M-12〜M-18（M-14b〜f を含む）・M-19b〜M-21b を 1 つずつ当て、足したケースが意図した行で落ちた**。M-11 は当てなかった（8 章の計画どおり。M-9・M-10 で代える）。**M-14 は 8 ケースすべて**が落ちた（見込みどおり。ケース 3 の 7 とは違う）。
- **段 2 の最初の実測（Core）**：積む側の `TempData.Keep` だけでは **8 件中 8 合格**（9.2。効かない。ケース 1・3 と同じ）。
- 戻した後：`OrdTfController.cs`・`Edit.cshtml`・`Detail.cshtml`・`Index.cshtml`・`ordtf-ship.js` の md5 が壊す前と同じ（`367fcc38c09d9bda95e576cb007303ce`・`be936f1960bb4d060d13bf7fa4315d2d`・`13c8c2d977d31ba487770fb6a8e9e1fe`・`c9ad2dcd3cfddd0cf84c552fec10fefc`・`73304d0ca66f7af08efbad5e76a0fb09`）。`git diff --stat MVC_Sample_Core\MVC_Sample` が空。更新時刻を今にして組み直した（BUILD OK 08:27:39）。`git status` は E2E のテスト 2 ファイルだけ（このテスト仕様は別に直した）。
- テストのファイル：`OrdTfEditScreenTests.cs`（EC-1〜EC-7（EC-5 を含む）と private 2 つ〔`OpenLastPageAsync`・`ExpectLastPageReturnAsync`〕。EC-8・EC-9 は既存 2 ケースの足し：**EC-8 は既存の最後の `#CustomerID` の期待の後（テストの末尾）に 4 行、EC-9 は既存の `#CustomerID` の期待の後（最後の `ExpectRowsAsync(…, ErrorRow, Missing)` の前）に 3 行**。`[Basis]` も足した）・`OrdTfShipScreenTests.cs`（EC-10・EC-11。private 2 つ〔`NewSavableOrder`・`OpenAndCloseThenExpectNoCarriedAsync`〕と定数 3 つ〔`MsgShipped`・`MsgMissing`・`MsgShippedFromDetail`〕）。**補助のファイル（`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs` など）は変えていない**。`OrdTfDetailScreenTests.cs` も変えていない。

### 9.2 足したテストの最初の流し（HEAD の実装。`dotnet test --no-build`。アプリは `dotnet run` で起動）

| 流し | 開始〜終了 | 件数・結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests` の足した 14 ケース（EC-1〜EC-7。EC-5 を含む） | 07:49:05〜07:50:35 | 14 件中 14 合格 |
| `OrdTfEditScreenTests` の `詳細の編集_`（EC-5 の 2 ケースと、強めた EC-8・EC-9 を含む 6 件） | 07:50:42〜07:51:21 | 6 件中 6 合格 |
| `OrdTfShipScreenTests` の足した 8 ケース（EC-10 の 5・EC-11 の 3） | 07:51:22〜07:52:02 | 8 件中 8 合格 |

- 件数（`scripts/db-counts.ps1`）：段の始め（07:47）・足したテストの流しの後（07:52）・最後（08:40）とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値どおり。残ったテストのデータなし）。
- **M-14pre（段 2 の最初の実測：積む側に `TempData.Keep` を足すだけ）**：積み手（`Save` の成功・出荷済、`Edit` の出荷済、`EditStart`、`ShipDone`）の `PushMessage(TempDetailMessage, …)` の直後に `TempData.Keep(TempDetailMessage);` を足し、`dotnet build` を通して（BUILD OK 07:52:56）、EC-10・EC-11 の 8 ケースを流した（07:52:59〜07:53:44）：**8 件中 8 合格**。**Core の Cookie の TempData でも、積む側の `Keep` は効かない**（`Detail` の GET がビューを返す結果で、読んだキーを消す。書いただけの値に `Keep` は効かない）。そのため M-14b〜f は、Session の別キー（`OrdTfDetailStale`）に置き換える形にした。

### 9.3 壊す確かめ（`Controllers\OrdTfController.cs`・`Views\OrdTf\*.cshtml`・`wwwroot\js\app\ordtf-ship.js` を 1 か所ずつ一時的に壊し、`dotnet build MVC_Sample.csproj` を通し〔毎回 BUILD OK を確かめた〕、足したケースを流し、戻した）

「行」は、落ちた `Expect` の行（`OrdTfEditScreenTests.cs`＝Edit、`OrdTfShipScreenTests.cs`＝Ship）。**前提の確かめを通り、意図した最後の行で落ちたものだけを「落ちた」に数えた**。

| 壊し | 壊した箇所 | 落ちたケース（件数） | 落ちた行・落ち方の例 |
| --- | --- | --- | --- |
| M-1 | `Back` の `ExecuteSearch(model, st.PageNo < 1 ? 1 : st.PageNo)`（505 行）を `ExecuteSearch(model, 1)` に | EC-1〜EC-6 の全 12 ケース（07:53:59〜07:56:11） | Edit 2651：`Locator expected to have text '2 / 2 ページ' But was: '1 / 2 ページ'`（`#pageInfo`） |
| M-2 | `SaveState(model)` の後に `model.PPageNo = st.PageNo;`（hidden だけ元のページ 3） | 「前へ」6 ケース（「復帰」6 ケースは通った。07:56:26〜07:58:26） | Edit 2660：`expected '1 / 2 ページ' But was: '2 / 2 ページ'` |
| M-3 | `SaveState` の間だけ `model.PPageNo = st.PageNo`（Session にだけ元のページ 3） | 「復帰」6 ケース（「前へ」6 ケースは通った。07:58:42〜08:00:46） | Edit 2674：`expected '2 / 3 ページ' But was: '3 / 3 ページ'` |
| M-4 | `Edit.cshtml` 33 行の `cancelUrl`（登録）を `Url.Action("Index")` に | EC-1 の 2 ケース（08:01:02〜08:01:50） | Edit 2650：`Locator expected to have value 'ACQNH' But was: ''`（「前へ」）・`'OSPXB' But was: ''`（「復帰」）（戻った一覧の `#CustomerID`＝既定の一覧） |
| M-5 | `Missing`（759 行）の `BackWithMessage(MsgNotFound, true)` を `RedirectToAction("Index")` に | EC-2・EC-3 の 4 ケース（08:02:08〜08:03:01） | Edit 2648：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` |
| M-6 | `Save` の ERR-NOTFOUND（658 行）を同上に | EC-4 の 2 ケース（08:03:14〜08:03:51） | Edit 2648：同上（期待 1／実際 0） |
| M-7 | `EditStart` の ERR-NOTFOUND（698 行）を同上に | EC-5 の 2 ケース（08:04:03〜08:04:40） | Edit 2648：同上（期待 1／実際 0）。**EC-5 の操作が通ること（詳細を開き、受注を消し、`#btnEdit`）と、M-7 で意図した行で落ちることを確かめた** |
| M-8 | `Edit` の ERR-NOTFOUND（585 行）を同上に | EC-6 の 2 ケース（08:04:52〜08:05:28） | Edit 2648：同上 |
| M-9a | `Detail.cshtml` の `#btnEdit`（79 行）の `disabled="@(!d.CanEdit)"` を `disabled="@(false)"` に | EC-8・EC-9（08:05:41〜08:06:16） | EC-8 は Edit 805、EC-9 は Edit 1731（足した `#btnEdit`）：`Locator expected to be disabled` |
| M-9b | `#btnMain1`（59 行）の同じ属性を `disabled="@(false)"` に（削除だけ） | EC-8・EC-9（08:06:31〜08:07:03） | EC-8 は Edit 806、EC-9 は Edit 1732（足した `#btnMain1`）：`Locator expected to be disabled` |
| M-10 | `Detail.cshtml` の `#shippedDate`（95 行）の `@Date(d.ShippedDate)` を消す | EC-8・EC-9（08:07:16〜08:07:49） | EC-8 は Edit 803、EC-9 は Edit 1730（足した `#shippedDate`）：`Locator expected to have text '2026/12/19' But was: ''` |
| M-17 | `#status`（90 行）の `@d.Status` を `未出荷` に | EC-8 だけ（EC-9 は通った。08:08:01〜08:08:30） | Edit 804：`Locator expected to have text '出荷済' But was: '未出荷'` |
| M-12 | `Edit.cshtml` の `checkFreight`（415 行）の `if (t === '')` を違反を出す形に | EC-7 の 2 ケース（08:08:46〜08:09:19） | Edit 2819：`Locator expected to have text matching regex '^\s*$' But was: '送料は 0 以上の数値で入力してください。'`（`#FreightError`） |
| M-13 | 同じ分岐から `freightCents = 0n;` を外す | EC-7 の 2 ケース（08:09:31〜08:10:05） | Edit 2820：`登録`＝`expected '20.00' But was: '25.50'`、`編集`＝`But was: '25.00'` |
| M-14 | `Detail` の GET の `PopMessages(TempDetailMessage)`（437 行）の直後に `TempData.Keep(TempDetailMessage)`（取り出し側） | EC-10 の 5・EC-11 の 3 の **8 ケースすべて**（08:10:20〜08:11:40）。**ケース 2 は `詳細の編集のエラー`も TempData に積むので 8（ケース 3 は 7）** | Ship 1375（`確定と警告` は 1376。最後の `#messageArea`）：`確定`＝`期待 0／実際 1：[(text-info) 受注 ID 147007 の出荷情報を更新しました。]`、`取消`＝`期待 0／実際 1：[(text-info) 受注 ID 147008 の出荷を取り消しました。]`、`確定と警告`＝`期待 1：Warning:商品マスタに無い商品の明細があります。／実際 2：[(text-warning) 商品マスタに無い商品の明細があります。 \| (text-info) 受注 ID 1470nn の出荷情報を更新しました。]`、`保存`＝`期待 0／実際 1：[(text-info) 受注 ID 147010 を保存しました。]`、`詳細の編集のエラー`＝`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]`、`保存の出荷済`・`編集の読み込みの出荷済`＝`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]`、`保存の衝突と出荷済`＝`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]`（前提の確かめと `#freight` =「99.00」は通った） |
| M-14b | `Save` の成功（646 行）の `PushMessage(TempDetailMessage, …)` を `PushStale`（Session の別キー `OrdTfDetailStale` にだけ書き、`Detail` の GET が消さずに毎回足す）に置き換え | EC-10 の `保存` だけ（7 ケースは通った。08:11:53〜08:12:41） | Ship 1375：`行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 147018 を保存しました。]）`（前提の確かめは 1 行で通った） |
| M-14c | `EditStart`（702 行）を `PushStale` に | EC-10 の `詳細の編集のエラー` だけ（08:12:54〜08:13:39） | Ship 1375：`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]`（前提の確かめは 1 行で通り、最後の `#messageArea` で落ちた） |
| M-14d | `ShipDone`（1070 行）を `PushStale` に | EC-10 の `確定`・`取消`・`確定と警告` の 3 ケース（08:13:52〜08:14:49） | Ship 1375（`確定と警告` は 1376）：`確定`＝`期待 0／実際 1：[(text-info) 受注 ID 147031 の出荷情報を更新しました。]`、`取消`＝`期待 0／実際 1：[(text-info) 受注 ID 147032 の出荷を取り消しました。]`、`確定と警告`＝`期待 1：Warning:商品マスタに無い商品の明細があります。／実際 2：[(text-warning) 商品マスタに無い商品の明細があります。 \| (text-info) 受注 ID nnn の出荷情報を更新しました。]` |
| M-14e | `Edit` の出荷済（579〜580 行。衝突の行を運ぶ `foreach` と出荷済のエラー）を `PushStale` に | EC-11 の `保存の衝突と出荷済`・`編集の読み込みの出荷済`（`保存の出荷済` は通った。08:15:02〜08:15:52） | Ship 1375：`保存の衝突と出荷済`＝`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]`、`編集の読み込みの出荷済`＝`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]` |
| M-14f | `Save` の出荷済（663 行）を `PushStale` に | EC-11 の `保存の出荷済` だけ（08:16:06〜08:16:51） | Ship 1375：`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]` |
| M-15 | `ordtf-ship.js` の「閉じる」の再読み込み（100 行）を `host().innerHTML = '';`（ダイアログを閉じるだけ）に | EC-10・EC-11 の全 8 ケース（08:17:26〜08:18:48）。**前提（`ShipDone` のリダイレクトで完了の知らせが出る）は通り、全 8 ケースが意図した `#freight` の行で落ちた**（ケース 3 のように前提で先に落ちたものは無い。M-15b は要らなかった） | Ship 1373（`#freight`）：`expected '99.00' But was: '20.00'`（`確定`・`確定と警告`）・`'7.25'`（`取消`）・`'7.00'`（`保存`）・`'12.50'`（`詳細の編集のエラー`）・`'5.00'`（EC-11 の 3 ケース） |
| M-16 | `Save` の ERR-NOTFOUND の分岐の `return` の前に `pv.Mode = "new"; await new OrdTfBusiness().DoBusinessLogicAsync(pv, Iso);` | EC-4 の 2 ケース（08:19:01〜08:19:40） | Edit 2651（`#pageInfo`。受注数 40 の行より前）：`expected '2 / 2 ページ' But was: '3 / 3 ページ'`（作り直した受注は編集の画面の受注日〔消した i = 1 と同じ〕で 3 ページ目の 1 件になり、41 件・3 ページに戻る。ケース 1・3 と同じ。受注数の行そのものには届かなかったが、受注を作り直す作りは捕まった） |
| M-18 | `Edit.cshtml` の `btnCancel`（533 行）の条件を `!window.confirm(MSG_CANCEL)` に（いつも確認を出す） | EC-1 の 2 ケース（08:19:52〜08:20:21） | Edit 2655（`afterDisplay` の `Assert.That(dialogs, Is.Empty, "変更が無いので確認は出ない")`）：`Expected: <empty> But was: < "入力内容は保存されません。よろしいですか？" >`（呼び出し元は 2697） |
| M-19b | `Index.cshtml` の `#totalCount`（142 行）を、`Back` のときだけ 1 つ減らす | EC-1〜EC-6 の全 12 ケース（08:20:36〜08:22:53） | Edit 2652（`#totalCount`）：`Locator expected to have text '全 40 件' But was: '全 39 件'`（`#pageInfo` の行は通ってから） |
| M-20b | `Index.cshtml` の一覧の行（159 行）の先頭 1 行を、`Back` のときだけ除く | EC-1〜EC-6 の全 12 ケース（08:23:06〜08:25:13） | Edit 2653（`ExpectListAsync`。Edit 162 から）：`Locator expected to have count '20' But was: '19'` |
| M-21b | `Index.cshtml` の `#pageNo` の `value`（187 行）を、`Back` のときだけ `1` に | EC-1〜EC-6 の全 12 ケース（08:25:26〜08:27:29） | Edit 2654：`Locator expected to have value '2' But was: '1'` |

- **M-11 は当てなかった**（8 章の計画どおり。ケース 1 と同じ理由で、詳細の「編集」の応答が詳細の再 GET〔`Detail` が必ず読み直す〕で、自然に壊せない）。M-9・M-10 が、DEC-ORD-107 が決める最新の表示（出荷日・編集と削除の非活性）が落ちることを示している。
- **M-14・M-14b〜f で、落ちるケースの集合が違う**：取り出し側は 8 ケースすべて（ケース 2 は `詳細の編集のエラー`も TempData に積むため）、積む側は積み手ごとに 1〜3 ケース。**積み手ごとにケースを分けた理由が、この結果で裏付けられた**。
- **補助を変えた確かめ（テストのクラスの private なメソッド）**：Edit クラスの `ExpectLastPageReturnAsync` が読む `#pageInfo`・`#totalCount`・`#pageNo`・`#CustomerID`・`#messageArea` は、**戻った一覧のもの**であることを、M-4（戻り先を既定の一覧に変えると `#CustomerID` が空で落ちる＝一覧の復元の結果を読んでいる）・M-5〜M-8・M-1〜M-3・M-19b〜M-21b で確かめた。先に `#orderList` が見える・`#orderId` が 0 件を確かめている（登録・編集の画面の同名の要素と取り違えない）。Ship クラスの `OpenAndCloseThenExpectNoCarriedAsync` が読む `#freight`・`#messageArea` は詳細（親）のもので、ダイアログ（`#shipDialog`）の要素でないことを、M-15（閉じても再読み込みされないと `#freight` が前の値のままで落ちる）で確かめた。**`OrdTfDetailScreenTests` の既存の `ExpectLastPageReturnAsync` は変えていない**。
- **壊す確かめにしていない期待**：`#subtotal`・`#messageArea`（EC-7）と `#orderId`（EC-10・EC-11）は、8 章に書いたとおり単独では落とせない補助の確かめ。EC-4 の受注数 40 は M-16 では受注数の行に届かず、`#pageInfo` で先に落ちた（ケース 1・3 と同じ）。

### 9.4 探り (1)〜(7)

- (1) 登録の `#btnCancel`（変更なし）が、確認を出さず `/OrdTf/Back` へ移る：EC-1 が通った（M-18 で確認を出すと `dialogs` に 1 件）。(2) 顧客・商品の選択の `ERR-NOTFOUND` が `/OrdTf/Missing` を通る：EC-2・EC-3 が通り、M-5（`Missing` を変えると落ちる）。(3) 編集の URL の直接の GET（EC-6）が保持した一覧状態で一覧へ戻る：EC-6 が通った。(4) 空の送料の合計：EC-7 が通った（`25.50`／`25.00` → `20.00`）。(5) 詳細の「編集」の後の `#shippedDate` が今日・`#btnEdit`・`#btnMain1` が非活性：EC-8・EC-9 が通った。(6) 出荷済の受注（`ShipOrder` の後）でも `#btnShip` でダイアログが開く：EC-10 の `詳細の編集のエラー`が通った。(7) Core の TempData の `Keep` の効き方：9.2 の M-14pre（8 ケースとも通る）。

### 9.5 戻した後の流し（足した・変えた 2 つのクラス。全件は流していない）

壊す確かめの後、5 つのファイルを元に戻し（md5 一致）、更新時刻を今にして組み直した（08:27:39）。そのあと、2 つのクラスを `--filter` で分けて流した（分けた回の件数の合計が `--list-tests` と一致：Edit 30+17+16+18+6+26 = 113、Ship 20+16+25 = 61）。

| 回 | 内容（フィルター） | 開始〜終了 | 結果 |
| --- | --- | --- | --- |
| E1 | `OrdTfEditScreenTests`：`.登録_`・`.顧客選択_`・`.送料_`・`.明細`・`.詳細の編集_` | 08:28:28〜08:29:55 | 30 件中 30 合格 |
| E2 | 同：`.商品選択_`・`.在庫超過_`・`.警告_` | 08:30:03〜08:31:02 | 17 件中 17 合格 |
| E3 | 同：`.キャンセル_` | 08:31:05〜08:32:17 | 16 件中 16 合格 |
| E4 | 同：`.編集_` | 08:32:20〜08:33:24 | 18 件中 18 合格 |
| E5 | 同：`.保存_ERR` | 08:33:27〜08:34:13 | 6 件中 6 合格 |
| E6 | 同：`.保存_` から `.保存_ERR` を除く | 08:34:16〜08:36:02 | 26 件中 26 合格 |
| S1 | `OrdTfShipScreenTests`：`.確定_` | 08:36:21〜08:37:34 | 20 件中 20 合格 |
| S2 | 同：`.取消_`・`.一覧_`・`.詳細_`・`.出荷_` | 08:37:37〜08:38:43 | 16 件中 16 合格 |
| S3 | 同：`.閉じる_`・`.表示_` | 08:38:46〜08:40:07 | 25 件中 25 合格 |

- **合計 174 件中 174 合格・失敗 0**（既存 152 件と足した 22 件。強めた EC-8・EC-9 を含む）。**揺れ 0 件**。
- 各回の前後：外の E2E（`MultiPurposeAuthSite|BrowserE2E|ASPNETWebService|vite`・`C:\MultiPurposeAuthSite\*`・`C:\OpenTouryo\*`）0 件、`iisexpress`・`testhost`・`vstest` の残り 0 件、メモリの空き 7.3〜8.1 GB。途中に始まった外のプロセスは無い。デスクトップの操作との重なりは無い（Web のみ）。

### 9.6 流し方の記録（逸脱）

- 「壊す・組み立て・流しをつながない」は、すべて別のコマンドで行った（壊す＝壊し方の適用と置いた行の確認、組み立て＝BUILD OK の確認、流し）。**起動の前の外の E2E・メモリの確かめ（`ext.ps1`）は、流しと同じコマンドの先頭で行った**（指示は「別のコマンド」）。結果の読み方に影響は無いが、指示に反する。流しはバックグラウンドの実行にしていない。
- 最初の組み立ての 1 回（EC-10・EC-11 を足した直後）で、足したコードの `[Test]` の属性が重複して失敗した（ケース 1 のコードを写したときの行の重なり）。重なりを消して直し、組み立てが通ってから流した（流しの前の失敗で、結果には影響しない）。

### 9.7 段 2 の判定のための申告

- 足したテストは 22 ケースとも**最初から通った**ので、Red（落ちる確かめ）は無い。壊す確かめは上のとおり。
- 表に無い条件・期待は足していない。**テスト仕様の表との差**：(a) **EC-9 の足した 3 行（`#shippedDate`・`#btnEdit`・`#btnMain1`）は、既存の `#CustomerID` の期待の後、最後の `ExpectRowsAsync` の前に挟んだ**（4.2 は「最後の ExpectRows の前でも後でもよい。実物の位置を書く」）。EC-8 は末尾。既存の行は変えず、消さず、順も変えていない。(b) **`OpenAndCloseThenExpectNoCarriedAsync` は `ExpectDialogClosedAsync` の後に `#freight` を待つ**（4.1 のとおり）。
- **実物との差（段 2 の承認の後に、文書を実物に合わせた）**：**`SaveEditedAsync` は足さなかった**（4.1 の計画にあったが、EC-10 の `保存` は詳細から `#btnEdit` で編集の画面へ入って保存し、EC-11 は保存の操作をその場に書いたので、共通のメソッドが要らなかった）。Ship クラスに足した private は `NewSavableOrder`・`OpenAndCloseThenExpectNoCarriedAsync` の 2 つ（定数 3 つは計画どおり）。4.1・4.5（EC-10 の `保存`・EC-11 の操作）・9.1 を実物に合わせて書き直した。**EC-10 の `保存` の入り方は、詳細 → `#btnEdit` → 編集の画面 → 保存**（EC-11 は編集の URL を直接開く）。テストのコードは変えていない。
