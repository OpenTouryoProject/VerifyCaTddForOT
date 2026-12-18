# テスト仕様：受注詳細（登録・編集）・受注詳細・出荷ダイアログを DEC-ORD-106・107・109・DEC-CMN-20 に合わせる・ケース 3 OrdTfEditCatchup（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@1520a56（ブランチ proxy/ord-management。`git rev-parse --short HEAD` で確かめた。クローンは読むだけ）。本文 `LLD/EventSpec/Orders.md`（`EV-ORD-201`・`202`・`205`・`301`〜`303`・`306`・`308`・`309`・`404`）・`HLD/Common.md`（6・7 節）と、決定記録 `LLD/Decisions/Orders.md`（`DEC-ORD-01`・`06`・`23`・`28`・`40`・`51`・`52`・`55`・`73`・`78`・`81`・`87`・`95`・`96`・`100`・`101`・`104`・`106`・`107`・`108`・`109`・`110`）・`LLD/Decisions/Common.md`（`DEC-CMN-03`・`05`・`08`・`17`・`18`・`19`・`20`・`21`）を合わせて読んだ。食い違うときは決定記録が正。`LLD/ImplementationNotes*`（実装の記録）は読んでおらず、期待に使っていない。
規約：`docs/spec/cmn-framework.md` の「画面共通」「WebForms」（最後の変更は 640a386）、スキル `opentouryo-test-e2e-web`・`opentouryo-webforms-dialog`（確認ダイアログ・子画面）、`docs/spec/cmn-testfirst.md`、対象の仕様 `docs/spec/test3-testfirst-OrdTfEditCatchup.md`、`docs/plan/cmn-testfirst.md`。
形の参考（**期待は仕様と規約から起こした**。写した形は各ケースの「ケース 1 との違い」の列で、このケースの画面の作り・テストのクラスに照らして 1 件ずつ突き合わせた）：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfEditCatchup-mvc-tests.md)（EC-1〜EC-11・壊す確かめの型。ケース 1 の実装は期待の根拠にしていない）と、ケース 3 の前の回の [OrdTfDetailCatchup](./test3-testfirst-OrdTfDetailCatchup-webforms-tests.md)（ページが無くなる道・「前へ」と「復帰」の分け方）。決定のレポート：[test3-testfirst-OrdTfEditCatchup-decisions.md](./test3-testfirst-OrdTfEditCatchup-decisions.md)（司令役が書く）。

対象：4 つの決定の、ケース 3 の E2E を足す。(a) `DEC-ORD-106`：登録・編集から一覧へ戻るとき、保持したページが無くなっていたら最終ページ（6 本の道）。(b) `DEC-ORD-107`：詳細の「編集」で出荷済と分かったとき、詳細を最新（出荷日・編集と削除の非活性）に表示し直す（既存の 2 ケースの期待を強める）。(c) `DEC-ORD-109`：送料を空にして確定したら、違反にせず 0 として合計を求める。(d) `DEC-CMN-20`：詳細の完了の知らせ・エラーの知らせは、詳細での次の操作（出荷ダイアログ〔子画面〕を開いて閉じた後の再読み込み）の応答に出さない。
範囲外は対象の仕様のとおり（ケース 1・2・5、新しい画面、`SC-ORD-05`、Windows Forms、`DEC-ORD-108`、`footerScreen.master`・共通の JS・CSS の変更、B層の変更）。

> **この回の根拠の ID**：`EV-ORD-201`（手順 5・8）・`202`（手順 1）・`205`（手順 2）・`301`（手順 3-1・3-2）・`302`（手順 2）・`303`（手順 1・2）・`306`（手順 3）・`308`（手順 4-2・6）・`309`（手順 1・2）・`402`・`403`（手順 8）・`404`、`ERR-NOTFOUND`（共通仕様 7 節）、`VAL-NUMERIC`、`ORD-T4`・`ORD-T7`、画面遷移 F-2・F-3・F-4、決定記録（`DEC-ORD-06`・`23`・`28`・`40`・`55`・`73`・`78`・`81`・`87`・`95`・`96`・`100`・`101`・`104`・`106`・`107`・`109`・`110`、`DEC-CMN-05`・`08`・`17`・`20`・`21`）、規約（「画面共通」の同時に当たるメッセージ）。
> **決めた者**：`DEC-ORD-106`・`107`・`109`・`110`・`DEC-CMN-20` は代行（決定記録の「出どころ」のとおり。`DEC-CMN-20` の「など」の線はケース 1 の決定のレポートの決定 2）。この回で人に上げる仕様の決定は **0 件**（6 章）。詳細の削除の確認の表示・「いいえ」の応答は `DEC-CMN-21`（当たらない。残ってよい）で決まった（6 章。決定のレポートの決定 3。代行）。

## 0. 進め方の前提

- 作るのは、**E2E の追加と、既存の 2 ケースの期待の追加だけ**（`WebForms_Sample\WebForms_Sample.E2ETests\`）。**テストの補助のファイル（`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs`・`EventRecord.cs` など）は変えない**。足すのはテストのクラスの中の private なメソッドと定数だけ（4.1）。ケースは作成済みの `OrdTfEditScreenTests`・`OrdTfDetailScreenTests`・`OrdTfShipScreenTests` に足す（新しいクラスを作らない）。
- **P層・B層・SQL・`Shared\` は変えない**（代行役が作りは合っている見込みと読んだ）。したがって、足したテストは最初から通る見込みで、**段 3・4 は無い見込み**。最初から通ったケースは、**壊す確かめ**（`TESTING.md` 4）で、意図した行で落ちることを示す（8 章に、壊す箇所と落ちる行の計画を書いた。実際の落ち方は段 2 の報告とこの文書の 9 章に書く）。
- 作りが合っていなかった（足したテストが落ちた）ときは、段 3・4 で直す。直す見込みの場所は `Aspx\OrdTf\OrdTfEdit.aspx.cs`・`OrdTfDetail.aspx.cs`・`OrdTfShip.aspx.cs`・`OrdTf.aspx.cs`（一覧の復元・`OrdTfListState`・`OrdTfDetailNotice`）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行しないことは、前の回のとおり。**ケース 3 は、確認が OpenTouryo の YES/NO 擬似ダイアログ（`#AjaxYesNoPseudoDialog`。ブラウザの `confirm` ではない）、出荷ダイアログが別のウィンドウの子画面（`ShowModalScreen`）、値を変える操作（顧客・商品・送料）と保存・キャンセルがポストバック**で、ケース 1（`window.confirm`・JavaScript・Ajax の JSON）と作りが違う。操作の待ち方は各クラスの既存の部品（`PostbackAsync`・`ClickAsync`・`OpenByAsync`・`CloseDialogAsync`・`ExpectParentReloadedAsync`）に従う。
- 表示のメッセージ・文言は、既存の定数を使う（`MsgNotFound`「対象のデータは存在しません。」・`MsgConflict`・`MsgShipped`〔編集の画面〕「出荷済の受注は編集できません。」・`MsgShippedEdit`〔詳細の編集〕「出荷済の受注は編集できません。出荷を取り消してから編集してください。」〔`OrdTfDetailScreenTests`〕・`MsgMissing`「商品マスタに無い商品の明細があります。」・`MsgCancel`）。出荷の完了の知らせは「受注 ID nnn の出荷情報を更新しました。」・取消は「受注 ID nnn の出荷を取り消しました。」（`EV-ORD-402`・`403` 手順 8）。
- **データを書き換えるテスト**（受注・顧客・商品の削除、出荷の確定・取消）は、**テストが自分で作った受注・明細・顧客・商品だけ**を書き換える・消す。Northwind2 の既存の受注（830 件）・商品（77 件）は書き換えない。ページが無くなる道は、**テストが作った受注だけで最後のページを作る**（K の受注 41 件の最後のページの 1 件を消す）。出荷の確定・取消は `Products.UnitsInStock` を書き換えるので、テストが作った商品（`NewEs` の P1・P2）で行う。後片付けは落ちても行う（`TearDown` の `CleanUp`）。**始めと終わりに `scripts/db-counts.ps1` で件数を確かめる**（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21。受注 ID の最大は進むので比べない）。接続先は RowVersion 付きの `Northwind2`。
- 流し方（実装役）：足した・変えたテストのクラス（`OrdTfEditScreenTests`・`OrdTfDetailScreenTests`・`OrdTfShipScreenTests`）を、クラスごとに別のコマンドで、1 回 2 分ほどに `--filter` で分けて流す（分けた回の件数の合計が `--list-tests` の全体と一致することを確かめる。重ならない書き方で）。全件はレビュー役の最後の 1 回だけ。
- **期待値の変更は無い**（2 章）。強める変更（既存の 2 ケースへの `Expect` の追加）と足すだけ。`Expectation-Change:` は要らない。

## 1. テストが固定する契約（既存のとおり。変えない）

### 1.1 画面の id・class（新しいものは足さない）

一覧（`/Aspx/OrdTf/OrdTf.aspx`。復帰は `?back=1`）：`#orderList`・`#CustomerID`・`#pageInfo`・`#totalCount`・`#pageNo`・`#btnPagePrev`・`#btnPageNext`・`#btnPageLast`・`#btnMain1`（検索）・`#btnNew`・`#messageArea`、一覧の行の受注 ID の `<a>`。詳細（`OrdTfDetail.aspx?id=`）：`#orderId`・`#status`・`#shippedDate`・`#freight`・`#btnEdit`・`#btnMain1`（削除。フッタ）・`#btnShip`・`#btnBack`・`#messageArea`。登録・編集（`OrdTfEdit.aspx?mode=new|edit&id=`）：`#orderId`・`#CustomerID`・`#Freight`・`#FreightError`・`#subtotal`・`#total`・`#btnCancel`・`#btnMain1`（保存。フッタ）・`#btnAddLine`・`.line-product`・`.line-quantity`、確認ダイアログ（`#AjaxYesNoPseudoDialog` の `#FxIFrame` の `#lblmessage`・`#btnYes`・`#btnNo`）。出荷ダイアログ（子画面）：`#shipOrderId`・`#btnMain1`（確定）・`#btnMain2`（取消。確認あり）・`#btnShipClose`。**新しい id・class・URL は足さない**。

### 1.2 「ページが無くなる」の作り方（`OrdTfDetailCatchup` の CU-1・CU-2 と同じ。補助は足さない）

- K（テストが作った顧客）の受注 41 件（`NewOrdersSequence(k, 41, 2198/01/01)`。i = 1〜41、受注日 = `2198/01/01` + i 日）。一覧の既定の並びは受注日の降順（i の降順）、1 ページ 20 件。**3 ページ**：1 ページ目 = i = 41〜22、2 ページ目 = i = 21〜2、**3 ページ目 = i = 1 の 1 行**。
- 「最後のページへ」（`#btnPageLast`）で「3 / 3 ページ」・「全 41 件」・1 行 = i = 1 にした後、**テストが i = 1 の受注を `DeleteOrder` で消す**（総件数 40・2 ページ）。その後に各道（4.3）で一覧へ戻る。保持しているページは 3、取り直した総ページ数は 2。
- 戻った一覧の「最終ページ」の確かめ（共通。4.1 の `ExpectLastPageReturn`）：一覧が見える（`Long` の待ち）・`#orderId` が無い／`#messageArea`（道ごとに 4.3 の表）／`#CustomerID` = K／**`#pageInfo` =「2 / 2 ページ」**・`#totalCount` =「全 40 件」・一覧 20 行（i = 21 から i = 2）・**`#pageNo` = `2`**（1 ページ目に戻す実装は「1 / 2 ページ」になり落ちる。DEC-CMN-08）。
- **保持するページ番号が 2 か所ある**（ViewState の `PPageNo`＝「前へ」が使う／Session の一覧状態 `OrdTfListState`＝復帰が使う）。`DEC-ORD-106`「保持しているページ番号も最終ページにする」を両方で確かめるため、各道を **TestCase「前へ」・「復帰」**に分ける。
  - **「前へ」**：戻った一覧の確かめの後、`#btnPagePrev` → `#pageInfo` =「1 / 2 ページ」・`#totalCount` =「全 40 件」・一覧 20 行（i = 41 から i = 22）・`#messageArea` が空（ViewState が 3 のままだと「前へ」で 2 ページ目になる。`DEC-CMN-17`）。
  - **「復帰」（手順 R）**：戻った一覧の確かめの後、**テストが K の受注を 20 件足す**（受注日 `2198/03/01` + j 日〔j = 1〜20〕。総件数 60・3 ページ）→ **一覧の先頭行の受注 ID を選ぶ**（画面は 2 ページ目のまま。先頭行 = i = 21）→ `#orderId` = i = 21 → `#btnBack` → `#pageInfo` =「2 / 3 ページ」・`#totalCount` =「全 60 件」・一覧 20 行（i = 41 から i = 22）・`#pageNo` = `2`・`#messageArea` が空（Session に保持したページが最終ページ〔2〕に直っていること。「3」のままは「3 / 3 ページ」になる）。

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すだけと強めるだけ。**既存のケースの期待を弱める・外すものは無い**。
- 強める 2 ケース（`OrdTfDetailScreenTests` の `詳細の編集_表示後に出荷確定されたら遷移せずエラー`・`詳細の編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る`）は、**既存の `Expect`・`Assert` を 1 行も変えず消さず、後ろに `Expect` を足す**（4.2。`DEC-ORD-107`）。ケースの名前・根拠（`[Basis]`）も消さない（足す）。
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
| DEC-CMN-20（詳細に出ている操作の結果の知らせは、詳細での次の操作の応答に出さない。**エラーの知らせも「など」に入る**〔ケース 1 の決定のレポートの決定 2〕） | 当たる | EC-10・EC-11（積み手ごとに 1 つ。4.5） |
| DEC-ORD-23・96・104（最終ページ・保持ページ番号。106 が同じに決めた） | 当たる（106 の理由） | EC-1〜EC-6 |
| DEC-ORD-06・DEC-CMN-08（移動先のページが無いとき最終ページ・入力欄には今のページ番号） | 当たる | EC-1〜EC-6（`#pageNo`） |
| DEC-ORD-28（`ERR-NOTFOUND` で戻るときは保持された一覧状態で戻る） | 当たる | EC-2〜EC-6（戻った一覧が K・ページ・総件数・行を復元） |
| DEC-ORD-40（顧客選択・商品選択の `ERR-NOTFOUND` は一覧へ戻る） | 当たる | EC-2・EC-3 |
| DEC-ORD-81・95（出荷済で止まったら詳細を最新に読み直す・詳細の「編集」で出荷済と分かった後の表示） | 当たる（107 の理由・同じ形） | EC-8・EC-9 |
| DEC-ORD-78（出荷済の受注は削除できない＝削除ボタンを非活性） | 当たる | EC-8・EC-9（`#btnMain1` の非活性） |
| DEC-ORD-73（商品マスタに無い明細の警告） | 当たる | EC-9・EC-10 の警告あり |
| DEC-ORD-87・100・101（保存の衝突と出荷済・保存の出荷済 ERR-BIZ で詳細へ戻る） | 当たる | EC-11 |
| DEC-CMN-03（NULL の送料は 0 として合計に足す）・DEC-ORD-01（空のまま保存すると 0 で保存） | 当たる（DEC-ORD-109 の理由。EC-7 の根拠には付けない） | 保存の 0 は B層のテストの `[Basis("DEC-ORD-01")]` が守る |
| DEC-CMN-17（一覧へ戻ったときの知らせを次の操作で残さない） | 当たる | EC-1〜EC-6（「前へ」「復帰」の後に `#messageArea` が空） |
| DEC-CMN-05（項目単位の検証は項目の直下） | 当たる | EC-7（`#FreightError` が空） |
| DEC-CMN-21（受注詳細に知らせが出ている状態での削除の確認の表示と「いいえ」は、DEC-CMN-20 の「次の操作」に当たらない。残ってよい） | 当たる（ケースにしない。「残る」も期待にしない） | ケース 3 だけの経路（5 章） |
| DEC-ORD-51・52（出荷ダイアログを閉じた後・ERR-NOTFOUND の一覧の再検索） | 当たらない（この回の範囲外） | 一覧の再検索の道。7 章の申告 |
| DEC-ORD-108（明細の単価を空にして確定するか：定めない） | 当たらない | 範囲外（定めない。期待にしない） |

### 3.2 DEC-CMN-18・19 が Web Forms（ケース 3）に当たるか（確かめた）

- **DEC-CMN-18**（窓・ブラウザを閉じる操作は「離脱操作」に入るか。決定：**定めない**）：決定記録が Web に当たると書いている。**当たるが、定めない決定なので、テストの期待にしない**（ケースは作らない）。ケース 3 の作りの確かめ：画面（`.aspx`・`.aspx.cs`・マスタ）の script に `beforeunload` は無い（`WebForms_Sample\Aspx` 以下と `Scripts` 以下を検索した。出るのはフレームワークの `Scripts\WebForms\SmartNav.js`〔IE の履歴の `attachEvent`〕だけで、確認を出さない）。確認を出す作りにするときは、キャンセル（`EV-ORD-309` 手順 1・DEC-ORD-37）と同じ文言・判定にする（決定記録の条件）。**新しい仕様の決定は要らない**。
- **DEC-CMN-19**（表の中の項目〔セル〕の違反の文言を常に見える形で出すか）：決定記録が「Web（項目の直下に文言を出す作り）では、この問いは起きない」と書いている。**当たらない**（ケース 3 の明細入力表は `GridView` の中の `<input>` と直下の文言）。ケースは作らない。

## 4. 画面の E2E（足す・強める）

共通の前提：`[SetUp]` でログイン（既存）、テストが入れたデータ（2198 年）を使う。「K」はテストが入れた顧客。`i 番目` は `NewOrdersSequence`（受注日 = `2198/01/01` + i 日）の i 番目（1 から）。一覧の検索は `ListSearchAsync(k)`（`OrdTfEditScreenTests`）・`OpenAndSearchAsync(k)`（`OrdTfDetailScreenTests`）。確認ダイアログは YES/NO の擬似ダイアログ（`ExpectDialogAsync`・`AnswerAsync`）。

### 4.1 テストのクラスに足す private なメソッド・定数（補助のファイルは変えない）

| 足すもの | 内容 |
| --- | --- |
| `OpenLastPageAsync(string k, List<int> ids)`（`OrdTfEditScreenTests`） | 一覧を開いて K で検索し、`#btnPageLast` →「3 / 3 ページ」・「全 41 件」・1 行 = i = 1（`ExpectListAsync`）まで。EC-1〜EC-4・EC-6 が使う |
| `ExpectLastPageReturnAsync(string k, List<int> ids, string check, bool notFoundRow, Action afterDisplay = null)`（`OrdTfEditScreenTests`） | 1.2 の共通の確かめ。`notFoundRow` が true なら `#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ、false なら空。`afterDisplay` は戻った一覧の確かめの直後（「復帰」で受注を足す前）の追加の確かめ。「前へ」「復帰」は 1.2 のとおり。**`OrdTfDetailScreenTests` の同名の既存メソッド（`MsgNotFound` の 1 行に決め打ち）の写し**で、既存は変えない。「復帰」の一覧の先頭行のリンク・詳細の `#btnBack` の操作は、`OrdTfEditScreenTests` の既存の操作（`PostbackAsync`・`ClickNoPostAsync`）に合わせる（`OrdTfDetailScreenTests` の `ClickOrderIdAsync`・`BackAsync` の中身と同じ） |
| `NewSavableOrder()`（`OrdTfShipScreenTests`。EC-10 の `保存`・EC-11 が使う） | `NewCustomer`・`data.NewEmployee`・`NewShipper`・`NewProduct`・`data.NewOrder`（担当者・送料 5.00・出荷先 5 項目）・`NewDetail`（数量 1）で、編集できる受注を作って返す。**既存の `NewEs`・`NewEsOrder` は変えない**。`TestData.cs` に足さない |
| `SaveEditedAsync(int o, Action beforeSave)`（`OrdTfShipScreenTests`。EC-10 の `保存`・EC-11 の保存 2 ケースが使う） | 編集の画面（`/Aspx/OrdTf/OrdTfEdit.aspx?mode=edit&id=o`）を**直接開き**（EC-10 の `保存`・EC-11 とも同じ。詳細の `#btnEdit` からは入らない）、`#orderId` = o を確かめ、`#Freight` を `7` に変えて（ポストバック）、`beforeSave`（EC-11 が他の利用者の更新を模す）を呼び、`#btnMain1`（保存）を押して、詳細が出る（`#detailList` が見える・`#CustomerID` が無い）まで待つ。ポストバックの待ちは `OrdTfEditScreenTests` の `PostbackAsync`・`ClickSaveAndWaitPostAsync` と同じ中身（`window.__pbOld` の印と POST の応答） |
| `ClickEditAsync()`（`OrdTfShipScreenTests`。EC-10 の `詳細の編集のエラー`が使う） | 詳細の `#btnEdit` を押し、ポストバックの応答を待つ。`OrdTfDetailScreenTests` の同名の既存メソッド（`window.__pbOld` の印と POST の応答。遷移する場合に応答が無いときは待ちを切る）と同じ中身。**既存は変えない** |
| `OpenAndCloseThenExpectNoCarriedAsync(int o, params MsgRow[] rowsAfterClose)`（`OrdTfShipScreenTests`。EC-10・EC-11 の共通の後半） | 前提の確かめ（知らせが出ていること）の後に、`OpenByAsync(Loc("#btnShip"))`（子画面が見える）→ `BumpOrder(o, 99.00)` → `CloseDialogAsync(dlg)` → 親の再読み込みは `#freight` =「99.00」（待ちは既存の `閉じる_詳細は再読み込みする` と同じ 15 秒）で待つ（**`ExpectParentReloadedAsync` は使わない**）・`#orderId` = o・`#messageArea` が `rowsAfterClose` の行（無ければ空）。定数 2 つ（`MsgShipped`＝「出荷済の受注は編集できません。」〔`OrdTfEditScreenTests` の同名と同じ。`OrdTfDetailScreenTests` の `MsgShippedEdit` は長い文を指すので、この名前は使わない〕・`MsgShippedFromDetail`＝「出荷済の受注は編集できません。出荷を取り消してから編集してください。」）も同じクラスに足す（`MsgConflict` は既存） |

### 4.2 `DEC-ORD-107`：既存の 2 ケースに最新の表示の期待を足す（期待を強める変更）

| # | ケース | 根拠 | 前提 | 操作 | 期待（**既存の `Expect`・`Assert` は変えず足す。EC-8 は末尾、EC-9 は `#CustomerID` の期待の後（最後の `ExpectRowsAsync` の前）**） | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-8 | `詳細の編集_表示後に出荷確定されたら遷移せずエラー`（既存。`OrdTfDetailScreenTests`）に足す | 既存の根拠に、**`DEC-ORD-107`・`EV-ORD-201` 手順 8・`DEC-ORD-78`・`ORD-T7`** を `[Basis]` で足す | 既存のまま（`NewEditableOrder`。詳細を開き `#btnEdit` が活性。`TestData.ShipOrder(o)`＝出荷日が今日） | 既存のまま（`ClickEditAsync`） | 既存（エラーの 1 行・`#orderId` が `o`・`#CustomerID` が無い）に**足す**：`#shippedDate` =**今日**（`yyyy/MM/dd`）・`#status` =「出荷済」・**`#btnEdit` が非活性・`#btnMain1`（削除）が非活性**。`#messageArea` は引き続きエラーの 1 行だけ | ケース 1 は詳細の再 GET（Redirect）、**ケース 3 は同じポストバックの応答で `UOC_btnEdit_Click` が `Show(latest)` で描き直す**。読み直さない作りは、出荷日が空・ボタンが活性（ViewState の古い値）のまま残り、足した行で落ちる |
| EC-9 | `詳細の編集_出荷済のエラーと商品マスタに無い明細の警告が両方出る`（既存）に足す | 既存の根拠に、**`DEC-ORD-107`・`DEC-ORD-78`** を足す | 既存のまま（`NewOrderWithMissing`） | 既存のまま | 既存（エラーが先・警告が後の 2 行。`#CustomerID` が無い）に**足す**：`#shippedDate` =**今日**・**`#btnEdit`・`#btnMain1` が非活性**。警告は 1 行のまま（重ねて出さない） | EC-8 のエラーに警告が同居する形。`Show` は共通メッセージ領域を作り直す（前の警告を重ねない）ので、警告は 1 行のまま |

- 足す `Expect` は、`ToHaveTextAsync`（`#shippedDate`・`#status`）・`ToBeDisabledAsync`（`#btnEdit`・`#btnMain1`）。**EC-8 は既存の最後の `#CustomerID` の期待の後（テストの末尾）、EC-9 は既存の `#CustomerID` の期待の後（最後の `ExpectRowsAsync(…, ErrorRow, WarningRow)` の前）に足す**（既存の行は変えず、消さず、順も変えない）。

### 4.3 `DEC-ORD-106`：登録・編集から一覧へ戻る 6 本の道（保持したページが無くなっていたら最終ページ）

**どの道を確かめるか（選んだ理由）**：`DEC-ORD-106` の対象は 6 本の道で、**どれも省かず、1 本ずつケースにする**（ケース 1 と同じ考え）。**一覧の復元（`OrdTf.aspx` の `?back=1`）は 6 本とも共通**だが、道ごとに**入口のイベントと戻り先の組み立てが別**で、一覧へ持たせる知らせ（`OrdTfListState.PutMessage`）の積み方も別である：登録のキャンセル（`UOC_btnCancel_Click`。変更なしは `CancelUrl` を返す）／顧客選択（`CustomerID_Changed` の `FxRedirect`）／商品選択（`LineProduct_Changed` の `FxRedirect`）／保存（`UOC_footerScreen_btnMain1_Click` の `return ListBackUrl`）／詳細の編集（`OrdTfDetail` の `UOC_btnEdit_Click` の `return BackUrl`）／編集の読み込み（`OrdTfEdit` の `UOC_FormInit` の `FxRedirect`）。**顧客選択と商品選択は、ケース 1 では 1 つのアクション（`Missing`）に集まるが、ケース 3 は別のイベントハンドラ（`CustomerID_Changed`・`LineProduct_Changed`）で、6 本の道が 6 つの別のハンドラになる（戻り先を別々に組み立てる）**。代表で済ませると入口の 1 本が一覧の復元を通らなくなっても気付けないので、**代表では足りない**。**「前へ」と「復帰」（ViewState と Session の 2 か所）は、各道で同じ確かめをするので、道ごとに TestCase を 2 つ**にする（6 メソッド × 2 = 12 ケース）。重くなる分（受注の作成 41〜61 件）は、受注の作成だけで DB の読み書きは軽いので許す。

| 道 | `DEC-ORD-106` の対象 | ケース | クラス |
| --- | --- | --- | --- |
| 登録のキャンセル | `EV-ORD-309` 手順 2 | EC-1 | `OrdTfEditScreenTests` |
| 顧客選択の `ERR-NOTFOUND` | `EV-ORD-302` 手順 2 | EC-2 | `OrdTfEditScreenTests` |
| 商品選択の `ERR-NOTFOUND` | `EV-ORD-306` 手順 3 | EC-3 | `OrdTfEditScreenTests` |
| 保存の `ERR-NOTFOUND` | `EV-ORD-308` 手順 4-2 | EC-4 | `OrdTfEditScreenTests` |
| 詳細の「編集」（編集への遷移）の `ERR-NOTFOUND` | `EV-ORD-202` | EC-5 | `OrdTfDetailScreenTests`（既存の `詳細の編集_消された受注は一覧へ` と同じクラス） |
| 編集の読み込みの `ERR-NOTFOUND` | `EV-ORD-301` 手順 3-1 | EC-6 | `OrdTfEditScreenTests`（既存の `編集_存在しない受注はERR_NOTFOUNDで一覧へ` と同じクラス） |

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-1 | キャンセル_登録で保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-309 手順 1・2, 画面遷移 F-3, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件（1.2） | `OpenLastPageAsync`（「3 / 3 ページ」・i = 1 の 1 行）→ `#btnNew`（`#orderId` =「（登録時に採番）」・`#CustomerID` が見える。**入力は変えない**）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → `#btnCancel`（ポストバック）→ 戻った一覧で、TestCase「前へ」＝1.2 の「前へ」／「復帰」＝1.2 の手順 R | **確認ダイアログ（`#AjaxYesNoPseudoDialog`）を答えずに、一覧が表示される**（変更が無いので確認なし。EV-ORD-309 手順 1。確認が出ると編集の画面に留まり、一覧は出ない）。戻った一覧：1.2 の共通の確かめ。**`#messageArea` が空** | **ケース 1 は `window.confirm` が 0 回（`dialogs` が空）を直接見る**。ケース 3 の確認は擬似ダイアログで、出ると画面が編集のまま止まるので、「答えずに一覧が出ること」＝確認が出ないこと。`Long` の待ちで一覧が出るのを待つ |
| EC-2 | 顧客選択_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-302 手順 2, ERR-NOTFOUND, DEC-ORD-40, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、顧客 K2（`NewCustomer('L')`） | `OpenLastPageAsync` → `#btnNew` → `#CustomerID` の選択肢に K2 がある（`option[value=K2]` が 1 件）→ **テストが i = 1 の受注を `DeleteOrder`・K2 を `DeleteCustomer` で消す** → `SelectAsync("#CustomerID", K2)`（ポストバック。顧客情報の取得が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | 戻った一覧：1.2 の共通の確かめ。**`#messageArea` が `ExpectRowsAsync((エラー, MsgNotFound))` の 1 行だけ**。保持された一覧状態で戻る（`#CustomerID` = K。選んだ K2 ではない） | ケース 3 の既存の `顧客選択_他の利用者が消した顧客はERR_NOTFOUNDで一覧へ`（25 件・2 ページ目が残る）は、受注を消さないのでページは減らない（別のケース） |
| EC-3 | 商品選択_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-306 手順 3, ERR-NOTFOUND, DEC-ORD-40, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件、商品 P（`NewProduct('A', 12.50)`） | `OpenLastPageAsync` → `#btnNew` → 行 0 の商品の選択肢に P がある（`.line-product option[value=P]` が 1 件）→ **テストが i = 1 の受注を `DeleteOrder`・P を `DeleteProduct` で消す** → `LineSelectAsync(0, P)`（ポストバック。商品情報の取得が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ・`#CustomerID` = K） | EC-2 から写した。違いは、消すものが顧客でなく商品・選ぶ要素が行の商品の選択（1 件ずつ突き合わせた）。入口はケース 3 では別のイベント（`LineProduct_Changed`） |
| EC-4 | 保存_ERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-308 手順 4-2, ERR-NOTFOUND, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | `NewCtx` の K・担当者・商品。K の受注 41 件（`employeeId` を付ける。保存の検証を通すため）。**i = 1 の受注に明細 1 行**（`NewDetail`） | `OpenLastPageAsync` → 先頭行（i = 1）の受注 ID を選ぶ（詳細。`#orderId` = i = 1）→ `#btnEdit`（編集の画面。`#CustomerID` が見える・`#orderId` = i = 1）→ `#Freight` を `7` に変える（ポストバック）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → `#btnMain1`（保存）→ 戻った一覧で「前へ」／「復帰」 | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ。**保存の完了の情報を含まない**）。**戻った一覧の共通の確かめの直後（「復帰」で受注を足す前）に `TestData.CountOrdersOfCustomer(K)` が 40**（保存が受注を作らなかった。EV-ORD-308 手順 4-2：更新 0 件はロールバックして ERR-NOTFOUND。編集モードは挿入しない） | 既存の `保存_編集で消されていたらERR_NOTFOUNDで一覧へ`（25 件・ページは残る）の写し。違いは受注の数（41 件）と、最後のページの 1 件が消えること。前提・操作は 1 件ずつ突き合わせた（担当者・明細 1 行・`#Freight` の変更は同じ） |
| EC-5 | 詳細の編集_ERR_NOTFOUNDでページが無くなっていたら最終ページ（TestCase：前へ／復帰） | EV-ORD-202, ERR-NOTFOUND, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件（`employeeId` を付ける。既存の `詳細の編集_消された受注は一覧へ` と同じ作り） | `OpenAndSearchAsync(k)` → `#btnPageLast`（「3 / 3 ページ」・「全 41 件」）→ 先頭行（i = 1）の受注 ID を選ぶ（詳細。`#orderId` = i = 1。`#btnEdit` が活性）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → `ClickEditAsync()`（`UOC_btnEdit_Click` が `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」（既存の `ExpectLastPageReturnAsync`） | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ。**出荷済のエラーは出さない**） | 既存の `詳細の編集_消された受注は一覧へ`（ページは残る）の写し。違いは受注の数と、最後のページの 1 件が消えること |
| EC-6 | 編集_読み込みのERR_NOTFOUNDで保持したページが無くなっていたら最終ページの一覧へ戻る（TestCase：前へ／復帰） | EV-ORD-301 手順 3-1, ERR-NOTFOUND, DEC-ORD-106, DEC-ORD-28, DEC-ORD-06, DEC-CMN-08, DEC-CMN-17 | K の受注 41 件 | `OpenLastPageAsync`（保持した一覧状態＝3 ページ目）→ **テストが i = 1 の受注を `DeleteOrder` で消す** → **`OpenEditAsync(i = 1 の受注 ID)`**（編集の URL を直接開く。`UOC_FormInit` の読み込みが `ERR-NOTFOUND`）→ 戻った一覧で「前へ」／「復帰」 | EC-2 と同じ（共通の確かめ・`#messageArea` が `MsgNotFound` の 1 行だけ） | 既存の `編集_存在しない受注はERR_NOTFOUNDで一覧へ`（保持した一覧状態が無い）と違い、**一覧状態を保持してから開く** |

- **EC-2・EC-3 で消すのは、受注（最後のページの 1 件）と、選ぶ顧客・商品の両方**。顧客・商品だけを消すとページは減らない。どの道も、**消す受注は i = 1（最後のページのただ 1 件）**。
- **一覧へ戻るときに運ばれる知らせ**：EC-1 は無し、EC-2〜EC-6 は `MsgNotFound` の 1 行（`DEC-ORD-28`・`40`）。EC-4 は、保存の完了の情報を含まない。

### 4.4 `DEC-ORD-109`：送料を空にして確定したら、違反にせず 0 として合計を求める

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-7 | 送料_空にして確定したら違反にせず0として合計を出し直す（TestCase：登録／編集） | EV-ORD-303 手順 1・2, VAL-NUMERIC, DEC-ORD-109, DEC-CMN-05 | `登録`：`NewCtx`。**`編集`**：`NewCtx` と、K・担当者・配送業者の編集用の受注（`NewEditOrder`：送料 5.00）に**明細 1 行**（P1・単価 10.00・数量 2・割引 0。小計 20.00） | `登録`：`OpenNewWithLineAsync`（行 1 に P1 を数量 2 で入れた。小計 20.00）→ `#Freight` を `5.5`（`SetAsync`。ポストバック）→ `#total` が `25.50`（**前提の確かめ**）→ `#Freight` を空（`SetAsync("#Freight", "")`。ポストバック）。`編集`：`OpenEditAsync(o)` → `#subtotal` が `20.00`・`#total` が `25.00`（**前提の確かめ**。送料 5.00）→ `#Freight` を空 | **`#FreightError` が空**（違反を出さない）。**`#total` が `20.00`**（送料 0 として小計に足す。前の合計 `25.50`・`25.00` から変わる）・**`#subtotal` が `20.00`**。`#messageArea` が空。（`#Freight` 自体の値は期待にしない：空のまま保つか `0` に直すかは定めていない。空白だけは `DEC-ORD-110` で定めない） | **ケース 3 は、送料の確定がサーバのポストバック**（`Freight_Changed`。ケース 1 は画面の script）。`SetAsync` の「同じ値の確定は change が起きずポストバックしない」の判定（`SameValue`）は、初期値と違う値（`5.5`→空）なので通る。既存の `送料_変更で合計が変わる`・`送料_不正値はエラーで合計を変えない` に足す形で別のケース（既存は変えない） |

- **空白だけ（`"  "`）は期待にしない**（`DEC-ORD-110`：定めない。TestCase を足さない）。**保存の E2E は足さない**（`DEC-ORD-01` は B層のテストが守る）。

### 4.5 `DEC-CMN-20`：詳細の知らせは、閉じた後の再読み込みに残らない

**ケース 3 で詳細へ運ばれる知らせの積み手を洗い出した**（`WebForms_Sample\Aspx\OrdTf`）。**詳細へ運ぶ入れ物は Session の `OrdTfDetailNotice`（`Put`＝積む・`Take`＝取り出して消す。`OrdTfDetail.aspx.cs` の `UOC_FormInit` が `Take()` で受ける）**で、一覧へ運ぶ `OrdTfListState` の `ErrorKey`・`InfoKey` とは別。積み手は次のとおり。

| # | 積み手（ファイル・イベント） | 入れ物 | 知らせ | 確かめる TestCase |
| --- | --- | --- | --- | --- |
| (i)(ii) | `OrdTfShip.aspx.cs` の `Done`（確定・取消の成功。呼び出し元が詳細） | `OrdTfDetailNotice.Put(false, …)` | 出荷の確定・取消の完了（情報） | EC-10 の `確定`・`取消`（`確定と警告`は警告が残る側） |
| (iii) | `OrdTfEdit.aspx.cs` の保存の成功（`UOC_footerScreen_btnMain1_Click`） | 同 | 保存の完了（情報） | EC-10 の `保存` |
| (iv) | `OrdTfDetail.aspx.cs` の `UOC_btnEdit_Click`（出荷済と分かった） | **入れ物に積まない**（同じポストバックの応答で `Show(latest)` の後に `AddMessage`。次の GET では ViewState も新しい） | 詳細の「編集」の出荷済のエラー | EC-10 の `詳細の編集のエラー` |
| (v) | `OrdTfEdit.aspx.cs` の保存の `ERR-CONFLICT`（読み直した受注が出荷済のとき） | `OrdTfDetailNotice.Put(true, …)` ×2（衝突・出荷済） | 衝突と出荷済のエラーの 2 行 | EC-11 の `保存の衝突と出荷済` |
| (vi-a) | `OrdTfEdit.aspx.cs` の保存の出荷済 `ERR-BIZ`（`DEC-ORD-100`・`101`） | 同（1 回） | 出荷済のエラー | EC-11 の `保存の出荷済` |
| (vi-b) | `OrdTfEdit.aspx.cs` の `UOC_FormInit`（編集の読み込みの出荷済） | 同（1 回） | 出荷済のエラー | EC-11 の `編集の読み込みの出荷済` |

- **ケース 1 と同じ線**（決定のレポートの決定 2：エラーの知らせも「など」に入る。DEC-ORD-106 とそろえて、**積み手が別の入口ごとに 1 つ、代表で済ませない**）。ケース 1 との違いは 2 点：(a) **入れ物がケース 1 は `TempData`、ケース 3 は Session の `OrdTfDetailNotice`**（積む側は `Put`・取り出す側は `Take` で消す。5 つの積み手が 1 つの静的メソッドを共有するが、積み手のイベントが別）。(b) **(iv) は入れ物に積まない**（ケース 1 の `EditStart` は `TempData` に積む）。入れ物が無くても、閉じた後の再読み込み（`UOC_ModalDialog_End` の `FxRedirect`）で消えることを、同じ形で確かめる。
- **衝突だけで出荷済でない保存の `ERR-CONFLICT`** は、編集の画面に留まり（詳細へ運ばれない）、詳細の出荷ダイアログが無いので対象外（DEC-CMN-20 は詳細の次の操作）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 | ケース 1 との違い |
| --- | --- | --- | --- | --- | --- | --- |
| EC-10 | 閉じる_詳細の完了の知らせは次の操作の後に残らない（TestCase：確定／取消／確定と警告／保存／詳細の編集のエラー） | DEC-CMN-20, EV-ORD-205 手順 2, EV-ORD-201, EV-ORD-402・403 手順 8, EV-ORD-404 手順 2, DEC-ORD-55, DEC-CMN-17, DEC-ORD-73（確定と警告）, EV-ORD-308 手順 6（保存）, EV-ORD-202 手順 1・ORD-T4（詳細の編集のエラー） | `確定`：`NewEs()`（未出荷。明細 P1 数量 3・P2 数量 2）。`取消`：`NewEs(7, 3, Shipped0405, 7.25m)`（出荷済）。`確定と警告`：`NewEs()` に、商品マスタに無い明細（`NewProduct('Z')` の明細を足し、商品を `DeleteProduct`）を足す。`保存`：`NewSavableOrder()`（4.1）。`詳細の編集のエラー`：`NewEs()`（未出荷） | `確定`・`確定と警告`：`OpenFromDetailAsync(o)`（子画面）→ `FillShipAsync(dlg, "2198-05-01", S1, "20")` → `PostAsync(dlg, "#btnMain1")`／`取消`：`OpenFromDetailAsync` → `AskCancelAsync(dlg)` → `AnswerAsync(dlg, true)`／`保存`：`SaveEditedAsync(o, null)`（編集の URL を直接開いて保存。4.1。保存の後に詳細へ移り、保存の完了の知らせが出る）／`詳細の編集のエラー`：詳細を開く → `#btnEdit` が活性 → `TestData.ShipOrder(o)` → `ClickEditAsync()`（遷移せずエラー）。→ **前提の確かめ**（子画面が閉じる・親が再読み込みされ〔`ExpectParentReloadedAsync`〕、知らせが出ている）：`確定`・`確定と警告`＝`受注 ID o の出荷情報を更新しました。`の情報 1 行〔`確定と警告`は警告 `MsgMissing` の 1 行も。警告が先・情報が後〕、`取消`＝`受注 ID o の出荷を取り消しました。`の情報 1 行、`保存`＝`受注 ID o を保存しました。`の情報 1 行、`詳細の編集のエラー`＝`MsgShippedFromDetail` のエラー 1 行 → `OpenAndCloseThenExpectNoCarriedAsync(o, …)`（4.1：もう一度 `#btnShip`〔子画面〕→ `BumpOrder(o, 99.00)`〔再読み込みの印〕→ 閉じる） | 子画面が閉じる。親が再読み込みされ、**`#freight` =「99.00」**。**`#messageArea` が、`確定`・`取消`・`保存`・`詳細の編集のエラー`は空**（`ExpectNoRowsAsync`。**前の知らせが無い**）、**`確定と警告`は警告 `MsgMissing` の 1 行だけ**（完了の知らせは無く、再読み込みの結果に当たる警告は出る）。`#orderId` = o | ケース 5 の SW-66 に、**再読み込みの印（`BumpOrder`）と、取消・警告あり・保存・詳細の編集のエラーを足した**（ケース 1 の EC-10 と同じ形）。ケース 3 は、子画面を閉じると親の `UOC_ModalDialog_End` が `FxRedirect`（GET）で詳細を再読み込みする。**親の再読み込みが起きたこと**を `#freight` で見る（待ちは `ExpectParentReloadedAsync`＋15 秒）。**ケース 3 の詳細の編集のエラーは、出荷ダイアログの前に詳細を最新で描き直した状態**（`ShipOrder` の後なので出荷済。ダイアログは出荷済の状態で開く） |
| EC-11 | 閉じる_保存と編集の出荷済のエラーは次の操作の後に残らない（TestCase：保存の衝突と出荷済／保存の出荷済／編集の読み込みの出荷済） | DEC-CMN-20（決定 2：エラーの知らせも「など」に入る）, DEC-CMN-17, EV-ORD-205 手順 2, EV-ORD-404 手順 2, EV-ORD-201 手順 8, DEC-ORD-87（保存の衝突と出荷済）, DEC-ORD-100・101（保存の出荷済）, EV-ORD-308, EV-ORD-301 手順 3-2, ERR-CONFLICT, ERR-BIZ, ORD-T4 | 3 ケースとも `NewSavableOrder()`。`編集の読み込みの出荷済`は、それに `TestData.SetShippedDate(o, 今日)` を当てて出荷済にする | `保存の衝突と出荷済`：`SaveEditedAsync(o, () => TestData.ShipOrder(o))`（編集を開き `#Freight` を変え、保存の前に出荷日と RowVersion + 1 を入れる＝衝突と出荷済が同時）。`保存の出荷済`：`SaveEditedAsync(o, () => TestData.SetShippedDate(o, 今日))`（出荷日だけ。RowVersion は変えない。DEC-ORD-100）。`編集の読み込みの出荷済`：`SetShippedDate` の後に `OpenEditAsync(o)`（詳細へ戻る）。→ **前提の確かめ**：詳細が出て `#CustomerID` が無く、`#messageArea` が `保存の衝突と出荷済`＝`ExpectRowsAsync((エラー, MsgConflict), (エラー, MsgShipped))` の 2 行、ほかの 2 つ＝`MsgShipped` の 1 行だけ → `OpenAndCloseThenExpectNoCarriedAsync(o)` | EC-10 と同じ（子画面が閉じ・`#freight` =「99.00」・`#messageArea` が空・`#orderId` = o） | EC-10 の `保存`・`詳細の編集のエラー`と同じ形。違いは、知らせがエラー（衝突・出荷済）で、積む入口が `OrdTfEdit` の別のイベント（保存の衝突・保存の出荷済・読み込み）であること。**3 ケースは積み手と運ぶ行が違う**（8 章の M-14e〜g が別々に落とす）。既存の `保存_出荷確定の後の保存は…ERR_CONFLICTと出荷済のエラーを出す`・`保存_開いた後に出荷日だけが入った受注の保存は受注詳細へ戻りERR_BIZを出す`・`編集_出荷済は編集させず詳細へ戻す` と同じ前提・同じ戻りの行 |

### 4.6 数

- **追加：E2E 9 メソッド・22 テストケース**（EC-1〜EC-6 が各 2 ケース＝12、EC-7 が 2 ケース〔登録・編集〕、EC-10 が 5 ケース、EC-11 が 3 ケース）。**強める既存のメソッド 2**（EC-8・EC-9。ケース数は増えない）。B層のテストの追加は無い。段 2 の報告で実数（既存の件数と合わせた全体）を書く。
- 根拠はすべて仕様の ID（`EV-*`・`ERR-*`・`VAL-*`・`DEC-*`・画面遷移 `F-*`）。**仕様に無い期待は無い**（`#pageNo` の値は `DEC-CMN-08`、`#status` =「出荷済」は `ORD-T7` と `EV-ORD-201` 手順 5）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 6 本の道（EC-1〜EC-6）以外の、`DEC-ORD-106` の対象 | 6 本で全部（`EV-ORD-309` 手順 2・`302` 手順 2・`306` 手順 3・`308` 手順 4-2・`202`・`301` 手順 3-1）。足りない道は無い（下の編集モードの行を除く） |
| 編集モードの顧客選択・商品選択の `ERR-NOTFOUND`（`EV-ORD-302`・`306` はモードを限らない） | 入口が登録モードと同じイベント（`CustomerID_Changed`・`LineProduct_Changed`）で、モードで分かれない（`CustomerID_Changed` の `ERR-NOTFOUND` の分岐は `m.Mode` の判定より前）。戻り先の組み立ても同じ。EC-2・EC-3 で足りると判断した。モードで分かれる作りに変わったら足す |
| 保存の `ERR-CONFLICT` のあと編集の読み込みで受注が消える道（既存の `保存_ERR_CONFLICTの後の再読み込みで受注が消えるか出荷されても…`） | 別の決定（`DEC-ORD-93`〜`95`・`102`）の道。ページが減る形は、一覧の復元が共通なので EC-6 で足りる |
| 詳細の読み込み・削除・帳票の `ERR-NOTFOUND` でページが無くなる道 | 作成済み（`OrdTfDetailCatchup` の CU-1・CU-2。帳票は `OrdTfReportScreenTests`）。`DEC-ORD-106` の対象でない |
| 保存の成功の後に詳細の表示で受注が消える道 | 別の決定（`DEC-ORD-92`）の既存のケース |
| 登録のキャンセルで入力がある（確認を出す）道でページが無くなる形 | 確認の有無は `DEC-ORD-37`・既存のケースが守る。ページの復元は確認の後の同じ `?back=1`（EC-1 が変更なしで確かめる） |
| 登録のキャンセル以外のモード（編集のキャンセル） | `EV-ORD-309` 手順 2 の編集の戻り先は詳細で、一覧でない（`DEC-ORD-106` の対象は登録のキャンセルだけ） |
| 空白だけの送料 | `DEC-ORD-110`：定めない（空白だけを空と同じにするか違反にするかを決めない）。EC-7 に「空白だけ」の TestCase を足さない |
| 送料を空のまま保存するケース | `DEC-ORD-01`（空のまま保存すると 0 で保存）。B層のテストが守る（`OrdTfBusinessTests` の `[Basis("DEC-ORD-01")]`）。`DEC-ORD-109` の対象は確定のときの合計 |
| 窓・ブラウザを閉じる操作 | `DEC-CMN-18`：定めない（3.2） |
| 出荷ダイアログの `ERR-NOTFOUND`・確定・取消・閉じるで再検索した一覧でページが無くなる道 | `DEC-ORD-51`・`52` が決めた（保持された一覧状態で再検索・最終ページ）。この回の 4 つの決定でない。範囲外（7 章の申告） |
| 衝突だけで出荷済でない保存の `ERR-CONFLICT` | 編集の画面に留まり、詳細へ運ばれない（4.5） |
| `DEC-CMN-20` の一覧への知らせ（`DEC-CMN-17`） | 作成済み（`次の操作_…` のケース） |
| 詳細の「削除」（`#btnMain1`）を押したときの確認の表示と、「いいえ」のポストバック（**ケース 3 だけ**。共通メッセージ領域が ViewState で持ち越され、前の知らせが残る見込み） | **`DEC-CMN-21`（決定のレポートの決定 3。代行）：当たらない（前の知らせは残ってよい）**。削除の確認の表示と「いいえ」は、`DEC-CMN-20` の「次の操作」に当たらない。**ケースにしない。「残る」も期待にしない**（`DEC-CMN-21` は「残ってよい」で、消す作りを禁じない）。実測（8 章の探り (7)）は記録として 9 章に書くだけで、期待にしない |

## 6. 仕様の決定（人に上げる）

**0 件。** 4 つの決定が期待を決めている。**根拠の ID を付けられないケースは無い**。**仕様の決定の候補は無い**：ケース 1 で出た 2 件（空白だけの送料＝`DEC-ORD-110`・`DEC-CMN-20` の「など」の線＝決定のレポートの決定 2）と、ケース 3 で出た 1 件（決定 3）は、すべて決まっており、このケースに当てた（3.2 で DEC-CMN-18・19 も確かめた）。

**ケース 3 だけの経路（決定のレポートの決定 3。決めた者：代行。依頼 108）**：受注詳細に知らせが出ている状態での、削除（`#btnMain1`）の確認の表示と、確認の「いいえ」の応答（ケース 3 は共通メッセージ領域が ViewState で持ち越されるので、前の知らせが残る見込み）は、**`DEC-CMN-21`（当たらない。前の知らせは残ってよい）で決まった**。**ケースにしない。「残る」も期待にしない**（`DEC-CMN-21` は「残ってよい」で、消す作りを禁じない。EC-10 に TestCase を足さない）。

## 7. 申告（表に無い条件・期待・範囲外の気付き）

- **表に無い条件・期待を足す必要は、今のところ無い**。
- **ケース 1 から引き継いだ範囲外の気付き（作らない。決定のレポートで司令役が判断する）**：出荷ダイアログの `ERR-NOTFOUND`（`DEC-ORD-52`）で一覧へ戻るとき、保持したページが無くなっている道を確かめる E2E が `OrdTfShipScreenTests` にあるかは、この回で確かめていない（`DEC-ORD-51` は最終ページと決めている）。
- **ケース 3 に固有の気付き**：詳細の編集のエラー（4.5 の (iv)）は入れ物に積まないので、ケース 1 と違って「積む側だけを別の置き場に置き換える」壊し方は、描き直しの応答に出る行と別に、次の GET が読む置き場を足す形になる（8 章の M-14c）。ほかの積み手（(i)〜(iii)・(v)・(vi)）は `OrdTfDetailNotice.Put` を `PutStale` に置き換える形で、ケース 1 と同じ型。
- 既存の `キャンセル_登録で変更があり承認すると保持した一覧状態の一覧へ戻る` は、EC-1 とは別（確認を出す・ページが残る 2 / 3）。

## 8. 段 2 の確かめ方（予定）

- **最初から通る見込み**：EC-1〜EC-11 の全部（代行役が作りは合っていると読んだ。HEAD の実装で流して確かめる。**見込みで書かない**）。通らないものがあれば、作りの誤りとして段 3・4 で直す。通ったケースは、**壊す確かめで、意図した期待の行で落ちることを示す**（`TESTING.md` 4。壊す箇所・落ちたケース・**落ち方の例（`But was:` など実際の値を省略せずに）**・戻した後の結果を 9 章に書く。壊し方が効かず別の形で壊れても「落ちた」になるので、落ち方の値が意図した壊し方の値かを見る。**起動の失敗・時間切れ・別の行で落ちたものは「落ちた」に数えない**。壊す・組み立て・流しを `&&`・`;` でつながない。組み立ての失敗を必ず確かめる）。
- **段 2 の最初の実測（積む側に印を足すだけでは効かないか）**：ケース 1 では、積む側に `TempData.Keep` を足すだけでは 8 ケースが通ることが実測で分かった。**ケース 3 の入れ物（Session の `OrdTfDetailNotice`）で同じことが起きるかを、最初に実測する**：積み手（`OrdTfShip.aspx.cs` の `Done`・`OrdTfEdit.aspx.cs` の保存の成功・衝突と出荷済・保存の出荷済・読み込みの出荷済）の `OrdTfDetailNotice.Put(…)` の直後に、同じ `Put` をもう一度呼ぶ（積む側で重ねるだけ。`Take` が全部消し、`AddMessage` が同じ種類・同じ文言を重ねないので、通る見込み）。EC-10・EC-11 の 7 ケース（積み手を持つもの）を流し、**通ること**を書く（通らなければ、その落ち方を書く）。
- **壊す確かめの計画**（`Aspx\OrdTf\*.aspx.cs` を 1 か所ずつ一時的に壊し、Web を組み直して流し、戻す。戻したファイルは更新時刻を今にしてから組み直す。**`.aspx`・`.master` は組み直しが要らない**が、`.aspx.cs` は組み直しが要る）。**足した期待のどれもが、いずれかの壊し方で落ちる**ようにした（下の「期待と壊し方の対応」）。

| 壊す箇所 | 壊し方 | 落ちるはずのケースと行 |
| --- | --- | --- |
| M-1：一覧の復元のページ（`OrdTf.aspx.cs` の `UOC_FormInit`） | `pageNo = st.PageNo < 1 ? 1 : st.PageNo;` を `pageNo = 1;` にする（復元したページを使わず 1 ページ目に戻す） | EC-1〜EC-6 の全 12 ケース。戻った一覧の `#pageInfo`：`Locator expected to have text '2 / 2 ページ' But was: '1 / 2 ページ'` |
| M-2：ViewState の保持ページ（hidden 相当） | `UOC_FormInit` の `this.ExecuteSearch(pageNo);` の後に `this.PPageNo = <復元前の st.PageNo>;`（ViewState だけ元のページ 3 を残す。Session は `RetainPage` が直す） | 「前へ」6 ケース（「復帰」6 ケースは通る）。「前へ」の後の `#pageInfo`：`expected '1 / 2 ページ' But was: '2 / 2 ページ'` |
| M-3：Session の保持ページ | `ExecuteSearch(pageNo)` の後に、`OrdTfListState.Load()` の `PageNo` を復元前の値に戻して `Save`（Session にだけ元のページ 3 を保持） | 「復帰」6 ケース（「前へ」6 ケースは通る）。足した受注の後の復帰の `#pageInfo`：`expected '2 / 3 ページ' But was: '3 / 3 ページ'` |
| M-4（EC-1 の入口）：`OrdTfEdit.aspx.cs` の `CancelUrl` | 登録の戻り先 `ListBackUrl`（`?back=1`）を `?back=1` なしの一覧にする | EC-1 の 2 ケース。戻った一覧の `#CustomerID`：`expected value '<K>' But was: ''`（既定の一覧） |
| M-5a（EC-2 の入口）：`CustomerID_Changed` の ERR-NOTFOUND | `FxRedirect(ListBackUrl)` を `?back=1` なしの一覧への `FxRedirect` にする | EC-2 の 2 ケース。`#messageArea`：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` |
| M-5b（EC-3 の入口）：`LineProduct_Changed` の ERR-NOTFOUND | 同上 | EC-3 の 2 ケース。同じ形（期待 1／実際 0） |
| M-6（EC-4 の入口）：保存の ERR-NOTFOUND（`UOC_footerScreen_btnMain1_Click`） | `return ListBackUrl;` を `?back=1` なしの一覧にする | EC-4 の 2 ケース。同じ形 |
| M-7（EC-5 の入口）：`OrdTfDetail.aspx.cs` の `UOC_btnEdit_Click` の ERR-NOTFOUND | `return BackUrl;` を `?back=1` なしの一覧にする | EC-5 の 2 ケース。同じ形 |
| M-8（EC-6 の入口）：`OrdTfEdit.aspx.cs` の `UOC_FormInit` の ERR-NOTFOUND | `FxRedirect(ListBackUrl)` を `?back=1` なしの一覧にする | EC-6 の 2 ケース。同じ形 |
| M-9（EC-8・EC-9）：編集・削除の非活性 | `OrdTfDetail.aspx.cs` の `Show` の `this.btnEdit.Enabled = rv.CanEdit;` を `true` に（M-9a）。`SetFooterButtons(rv.CanEdit)` の `main1.Enabled = canDelete` を `true` に（M-9b。削除だけ） | EC-8・EC-9。足した `#btnEdit`（M-9a）・`#btnMain1`（M-9b）の `ToBeDisabledAsync`：`Locator expected to be disabled` |
| M-10（EC-8・EC-9）：出荷日の表示 | `Show` の `this.shippedDate.Text = Date(rv.ShippedDate);` を空にする | EC-8・EC-9。足した `#shippedDate`：`expected '<今日>' But was: ''` |
| M-11（EC-8・EC-9：読み直さない形）：`UOC_btnEdit_Click` の `!CanEdit` の分岐 | `this.Show(latest);` を消す（エラーだけを出し、詳細は ViewState の古い値のまま。**ケース 3 では、読み直さない作りを自然に再現できる**） | EC-8・EC-9。足した `#shippedDate`：`expected '<今日>' But was: ''`（古い表示） |
| M-12（EC-7）：空の送料を違反にする | `OrdTfEdit.aspx.cs` の `Freight_Changed` の `bool ok = t == "" \|\| (…)` から `t == "" \|\|` を外す（空を違反にする） | EC-7 の 2 ケース。`#FreightError`：`Locator expected to have text matching regex '^\s*$' But was: '送料は 0 以上の数値で入力してください。'` |
| M-13（EC-7）：空の送料で合計を出し直さない | 送料の取り込み（`if (t == "") m.FreightValue = 0m;`）を `if (t == "") { }` にする（`else if` の文法を保つため、代入だけを外さず、空の枝を残す。違反は出さないが、前の送料が合計に残る） | EC-7 の 2 ケース。`#total`：`登録`＝`expected '20.00' But was: '25.50'`、`編集`＝`But was: '25.00'`（`#FreightError` の行は通る） |
| M-14：取り出し側（`OrdTfDetailNotice.Take`） | `HttpContext.Current.Session.Remove(Key);` を外す（取り出しても消さない） | EC-10 の `確定`・`取消`・`確定と警告`・`保存`、EC-11 の 3 ケース（計 7 ケース。`詳細の編集のエラー`は積まないので通る）。最後の `#messageArea`：`期待 0／実際 1：[(text-info) 受注 ID … …]` など（前提の確かめと `#freight` =「99.00」は通る） |
| M-14b：積み手 (iii) 保存の成功 | `OrdTfEdit.aspx.cs` の保存の成功の `OrdTfDetailNotice.Put(false, …)` を `PutStale`（Session の別キー `OrdTfDetailStale` にだけ書く）に置き換え、`OrdTfDetail.aspx.cs` の `UOC_FormInit` が `Take()` の後にそのキーを**消さずに**毎回足して出す（**同じ知らせを 2 重に置かない**。前提の確かめが 1 行で通る） | EC-10 の `保存` だけ（ほかは通る）。最後の `#messageArea`：`期待 0／実際 1：[(text-info) 受注 ID … を保存しました。]` |
| M-14c：積み手 (iv) 詳細の編集のエラー | `UOC_btnEdit_Click` の `AddMessage(MsgKind.Error, MsgShippedFromDetail)` の直後に、同じ文言を Session の別キーにも書き、`UOC_FormInit` が次の GET でそのキーを消さずに足して出す（積まない入れ物の代わりに、次の GET が読む置き場を足す。描き直しの応答は `UOC_FormInit` を通らないので、前提の確かめは 1 行で通る） | EC-10 の `詳細の編集のエラー` だけ。最後の `#messageArea`：`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]` |
| M-14d：積み手 (i)(ii) 確定・取消 | `OrdTfShip.aspx.cs` の `Done` の `OrdTfDetailNotice.Put(false, message)`（詳細から）を `PutStale` に置き換える（M-14b と同じ型） | EC-10 の `確定`・`取消`・`確定と警告`。最後の `#messageArea`：`期待 0／実際 1：[(text-info) 受注 ID … の出荷情報を更新しました。]`／`…の出荷を取り消しました。]`。`確定と警告`は `期待 1：Warning:商品マスタに無い商品の明細があります。／実際 2：[(text-warning) 商品マスタに無い商品の明細があります。 \| (text-info) 受注 ID nnn の出荷情報を更新しました。]` |
| M-14e：積み手 (v) 保存の衝突と出荷済 | `OrdTfEdit.aspx.cs` の `OrdTfDetailNotice.Put(true, rv.ErrorMessage); Put(true, fresh.ErrorMessage);`（衝突と出荷済）を `PutStale` に置き換える | EC-11 の `保存の衝突と出荷済` だけ。最後の `#messageArea`：`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]` |
| M-14f：積み手 (vi-a) 保存の出荷済 | 保存の出荷済 `ERR-BIZ` の `OrdTfDetailNotice.Put(true, rv.ErrorMessage)` を `PutStale` に置き換える | EC-11 の `保存の出荷済` だけ。`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]` |
| M-14g：積み手 (vi-b) 編集の読み込みの出荷済 | `UOC_FormInit` の出荷済の `OrdTfDetailNotice.Put(true, rv.ErrorMessage)` を `PutStale` に置き換える | EC-11 の `編集の読み込みの出荷済` だけ。同じ形（期待 0／実際 1） |
| M-15：閉じるが再読み込みしない | `OrdTfDetail.aspx.cs` の `UOC_ModalDialog_End` の `FxRedirect(…)` を外す（子画面を閉じるだけで、親を再読み込みしない） | EC-10・EC-11 の全 8 ケース。`#freight`（`ExpectParentReloadedAsync` の待ちまたは `expected '99.00' But was: '<前の送料>'`）：再読み込みの印の行で落ちる |
| M-16：保存が受注を作る | 保存の ERR-NOTFOUND の分岐の `return ListBackUrl;` の前に `pv.Mode = "new"; new OrdTfBusiness().DoBusinessLogic(pv, Iso);` を足す（消えた受注を登録として作り直す。B層は変えない） | EC-4 の 2 ケース。作り直した受注の受注日は編集の画面の受注日（消した i = 1 と同じ）で、3 ページ目の 1 件になり、41 件・3 ページになる。`#pageInfo` が `expected '2 / 2 ページ' But was: '3 / 3 ページ'` で落ちる見込み（受注数 40 の行そのものに届くか、先に落ちる行はそのまま書く） |
| M-17：詳細の状況 | `OrdTfDetail.aspx.cs` の `Show` の `this.status.Text = HttpUtility.HtmlEncode(rv.Status);` を `未出荷` に固定する | EC-8 の足した `#status`：`expected '出荷済' But was: '未出荷'`（EC-9 は `#status` を見ないので通る） |
| M-18：確認を出さずに戻ること | `UOC_btnCancel_Click` の「変更が無ければ確認なしで `CancelUrl` を返す」分岐を外す（いつも確認を出す） | EC-1 の 2 ケース。**確認を答えない EC-1 は、編集の画面に留まり、一覧が出ない**：`#orderList` の `Locator expected to be visible`（`Long` の待ちで落ちる。確認が出た印は、画面の `#AjaxYesNoPseudoDialog` が見えている） |
| M-19：一覧の総件数 | `OrdTf.aspx.cs` の `ShowList` の `this.totalCount.Text = "全 " + rv.TotalCount … " 件";` の件数を 1 つ減らす | EC-1〜EC-6 の `#totalCount`：`expected '全 40 件' But was: '全 39 件'`（`#pageInfo` が通ってから落ちる） |
| M-20：一覧の行 | `ShowList` で一覧の先頭の 1 行を除く（`rows.Skip(1)`） | EC-1〜EC-6 の `ExpectListAsync`：`Expected: 20 … But was: 19`（行の数）。`#pageInfo`・`#totalCount` は通ってから落ちる |
| M-21：入力欄のページ番号 | `ShowList` の `this.pageNo.Text = rv.PageNo.ToString(inv);` を `1` に固定する | EC-1〜EC-6 の `#pageNo`：`expected value '2' But was: '1'`（`#pageInfo`・`#totalCount`・一覧の行は通ってから落ちる） |

- **期待と壊し方の対応（足した期待のどれもが、いずれかの壊し方で落ちる）**：
  - EC-1〜EC-6：`#orderList` が見える・`#orderId` が無い＝M-4〜M-8（戻り先が別の一覧）／`#messageArea`＝M-4〜M-8／`#CustomerID` = K＝M-4／`#pageInfo`＝M-1／`#totalCount`＝M-19／一覧の行＝M-20／`#pageNo`＝M-21／「前へ」＝M-2／「復帰」＝M-3／EC-1 の確認なし＝M-18／EC-4 の受注数 40＝M-16。
  - EC-7：`#FreightError`＝M-12／`#total`＝M-13／`#subtotal`・`#messageArea` は、いずれの壊し方でも単独では落ちない（前提の確かめと同じ値を見る補助。申告）。
  - EC-8・EC-9：`#shippedDate`＝M-10・M-11／`#btnEdit`＝M-9a／`#btnMain1`＝M-9b／`#status`（EC-8）＝M-17。
  - EC-10・EC-11：`#freight` =「99.00」＝M-15／`#messageArea`＝M-14（取り出し側）・M-14b〜g（積み手ごと）／`#orderId` は単独では落ちない（補助）。
- **既存のケースへの影響**：壊す確かめのたびに、壊した箇所を通る既存のケースが落ちるのは当然。見るのは、**足したケースが意図した行で落ちること**。
- **補助を変えない**ので、「補助を変えたら読む先が正しいことを Red で確かめる」は、**Edit クラスに足す private な 2 つのメソッド（4.1）と、Ship クラスに足す private な 4 つのメソッド**で行う：既存の画面（一覧・登録・編集・詳細・子画面）を使って、`ExpectLastPageReturnAsync` が読む要素が**戻った一覧のもの**であり、直前の登録・編集の画面の同名の要素でない（`#orderList` が見える・`#orderId` が 0 件を先に確かめる）こと、`OpenAndCloseThenExpectNoCarriedAsync` が読む `#freight`・`#messageArea` が**親（詳細）のもの**で、子画面（`dlg`）の要素でないこと（親は `page`、子は `dlg` を使う。取り違えない）を、M-1〜M-8・M-15 の落ち方で確かめる。段 2 の報告に、その確かめ方を書く。
- **探り（段 1 では流していない）**：(1) 登録の `#btnCancel`（変更なし）が、確認を出さず一覧（`?back=1`）へ移ること。(2) 顧客・商品の選択の `ERR-NOTFOUND` が一覧へ戻ること。(3) 編集の URL の直接の GET（EC-6）が、保持した一覧状態で一覧へ戻ること。(4) 空の送料の合計が、`25.50` から `20.00` に変わること（ポストバック）。(5) 詳細の「編集」の後の `#shippedDate` が今日の日付で、`#btnEdit`・`#btnMain1` が非活性であること。(6) 出荷済の受注（`ShipOrder` の後）でも、`#btnShip` で子画面が開くこと。 (7) `DEC-CMN-21` の経路の実測（記録。期待にしない）：未出荷の受注を保存して詳細に「受注 ID o を保存しました。」を出した状態で、詳細の削除（`#btnMain1`）を押す。確認の擬似ダイアログが見えるときの `#messageArea` の行を記録し、続けて「いいえ」を答えた後の `#messageArea` の行を記録する（受注・在庫は変わらない）。結果は 9 章に記録として書き、司令役に報告する（`DEC-CMN-21` で期待にしない。決定のレポートの欄は司令役が書く）。
- **段 2 で守ること**：M-18 を当てたときは、落ちたときに画面に `#AjaxYesNoPseudoDialog` が見えていたこと（確認が出た印）も 9 章に書く。M-14c は、前提の確かめが 1 行で通り、最後の `#messageArea` で落ちたことを記録する。M-19〜M-21 は、落ちた行が意図した行（`#totalCount`・一覧の行・`#pageNo`）であることを記録する。
- **既存のケース**：足した後に、`OrdTfEditScreenTests`・`OrdTfDetailScreenTests`・`OrdTfShipScreenTests` の既存のケースを（クラスごとに別のコマンドで）流して、1 件も落ちないことを確かめる（2 章）。
- **B層のテストは流さない**（B層・SQL・`Shared\` を変えない）。
- テストのファイル：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfEditScreenTests.cs`（EC-1〜EC-4・EC-6・EC-7 と 4.1 の 2 つのメソッド）・`OrdTfDetailScreenTests.cs`（EC-5・EC-8・EC-9）・`OrdTfShipScreenTests.cs`（EC-10・EC-11 と 4.1 の 4 つのメソッド・定数 2 つ）。`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs` は変えない。

## 9. 段 2（Red）の結果（実装役。2026-12-19。仕様 NorthwindDbSampleSpec@1520a56。時刻は 05:39〜07:00）

### 9.1 結論

- **足した 22 ケース（E2E 9 メソッド）と、強めた既存の 2 ケース（EC-8・EC-9）は、すべて最初から通った**（Red の落ちるテストは無い。代行役の読みどおり、作りは 4 つの決定に合っている）。**作りの誤りでもテストの誤りでもない。段 3・4 は無い**。`--list-tests` は 360 件の出力行（既存 + 足した 22）。
- 通ったテストが実装を見ていることを、**壊す確かめ**（9.3）で示した。**8 章の M-1〜M-18・M-20〜M-21 を 1 つずつ当て、足したケースが意図した行で落ちた**。ただし (a) **M-19・M-20・M-21 は、8 章の書き方（一覧の表示を常に壊す）だと「戻った一覧」より前の前提の確かめで落ちるので、「戻った一覧（`?back=1`）のときだけ壊す」形（M-19b・M-20b・M-21b）に替えた**（理由は 9.3 の末尾）。(b) **M-15 は 3 ケース（確定・取消・確定と警告）が前提の確かめで先に落ちるので、M-15b を足して意図した行で落とした**。
- **探り (1)〜(7)**：(1)〜(6) は足したテストが通ったことで確かめた（9.4）。(7)（`DEC-CMN-21` の経路の実測。記録だけ・期待にしない）は 9.4 に結果を書いた。
- 戻した後：`OrdTf.aspx.cs`・`OrdTfEdit.aspx.cs`・`OrdTfDetail.aspx.cs`・`OrdTfShip.aspx.cs` の md5 が壊す前と同じ（`b663515e98055565221b46f74c04f6ba`・`873cff5d9a840e91596b11307ae15c5b`・`485621eb633b0eca161c1214e6d2d290`・`d36af2639c3c1569b3a38ef4a433e356`）。`git diff --stat WebForms_Sample\WebForms_Sample` が空。更新時刻を今にして Web を組み直した（BUILD OK 06:39:39）。`git status` は E2E のテスト 3 ファイルとこのテスト仕様だけ。
- テストのファイル：`OrdTfEditScreenTests.cs`（EC-1〜EC-4・EC-6・EC-7 と private 2 つ）・`OrdTfDetailScreenTests.cs`（EC-5。EC-8・EC-9 は既存 2 ケースに 4 行・3 行〔EC-8 は末尾、EC-9 は `#CustomerID` の期待の後〕と `[Basis]`）・`OrdTfShipScreenTests.cs`（EC-10・EC-11。private 4 つ〔`NewSavableOrder`・`ClickEditAsync`・`SaveEditedAsync`・`OpenAndCloseThenExpectNoCarriedAsync`〕と定数 2 つ〔`MsgShipped`・`MsgShippedFromDetail`〕）。**補助のファイル（`TestData.cs`・`AppHost.cs`・`MessageRows.cs`・`DeleteRace.cs` など）は変えていない**。

### 9.2 足したテストの最初の流し（HEAD の実装。`dotnet test --no-build`）

| 流し | 開始〜終了 | 件数・結果 |
| --- | --- | --- |
| `OrdTfEditScreenTests` の足した 12 ケース（EC-1〜EC-4・EC-6・EC-7） | 05:41:46〜05:43:13 | 12 件中 12 合格 |
| `OrdTfDetailScreenTests` の `詳細の編集_`（EC-5 の 2 ケースと、強めた EC-8・EC-9 を含む 6 件） | 05:43:20〜05:44:00 | 6 件中 6 合格 |
| `OrdTfShipScreenTests` の足した 8 ケース（EC-10 の 5・EC-11 の 3） | 05:44:02〜05:44:57 | 8 件中 8 合格 |

- 件数（`scripts/db-counts.ps1`）：段の始め（05:39）・足したテストの流しの後（05:45）・壊す確かめの全部の後（07:00）とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値どおり。残ったテストのデータなし）。
- **M-14pre（段 2 の最初の実測：積む側で同じ `Put` を重ねるだけ）**：`OrdTfDetailNotice.Put` の本体で、同じ知らせを 2 回積むようにした（積む側に「残す」印を足すだけに当たる）。EC-10・EC-11 の 8 ケースを流した（05:47:14〜05:48:17）：**8 件中 8 合格**。`Take` が全部消し、`AddMessage` が同じ種類・同じ文言を重ねないので、**積む側に重ねるだけでは落ちない**（ケース 1 の `TempData.Keep` と同じ結果）。そのため M-14b〜g は、積む側を別の置き場（Session の `OrdTfDetailStale`）に置き換える形にした。

### 9.3 壊す確かめ（`Aspx\OrdTf\*.aspx.cs` を 1 か所ずつ一時的に壊し、`WebForms_Sample.csproj` を組み直し〔毎回 BUILD OK を確かめた〕、足したケースを流し、戻した）

「行」は、落ちた `Expect` の行（`OrdTfEditScreenTests.cs`＝Edit、`OrdTfDetailScreenTests.cs`＝Detail、`OrdTfShipScreenTests.cs`＝Ship）。**前提の確かめを通り、意図した最後の行で落ちたものだけを「落ちた」に数えた**。

| 壊し | 壊した箇所 | 落ちたケース（件数） | 落ちた行・落ち方の例 |
| --- | --- | --- | --- |
| M-1 | `OrdTf.aspx.cs` の `UOC_FormInit`：`pageNo = st.PageNo < 1 ? 1 : st.PageNo;` を `pageNo = 1;` | EC-1〜EC-6 の全 12 ケース（05:48:34〜05:50:52） | Edit 2738（Detail 1316。EC-5）：`Locator expected to have text '2 / 2 ページ' But was: '1 / 2 ページ'`（`#pageInfo`） |
| M-2 | 同：`ExecuteSearch(pageNo)` の後に `if (st != null) this.PPageNo = st.PageNo;`（ViewState だけ元のページ 3） | 「前へ」6 ケース（「復帰」6 ケースは通った。05:51:09〜05:53:07） | Edit 2747（Detail 1323）：`expected '1 / 2 ページ' But was: '2 / 2 ページ'`（「前へ」の後の `#pageInfo`） |
| M-3 | 同：`ExecuteSearch(pageNo)` の後に、Session の一覧状態の `PageNo` を元のページ 3 に戻して `Save` | 「復帰」6 ケース（「前へ」6 ケースは通った。05:53:21〜05:55:18） | Edit 2763（Detail 1334）：`expected '2 / 3 ページ' But was: '3 / 3 ページ'`（足した受注の後の復帰の `#pageInfo`） |
| M-4 | `OrdTfEdit.aspx.cs` の `CancelUrl`：登録の戻り先を `?back=1` なしの一覧 `~/Aspx/OrdTf/OrdTf.aspx` に | EC-1 の 2 ケース（05:55:29〜05:56:17） | Edit 2737：`Locator expected to have value 'CVRUS' But was: ''`（「復帰」）・`'HWUKI' But was: ''`（「前へ」）（戻った一覧の `#CustomerID`＝既定の一覧。`#messageArea` が空の行は通った） |
| M-5a | `CustomerID_Changed` の ERR-NOTFOUND の `FxRedirect(ListBackUrl)` を同上の一覧に | EC-2 の 2 ケース（05:56:30〜05:57:19） | Edit 2735：`行の数が違う（期待 1：Error:対象のデータは存在しません。／実際 0：[]）` |
| M-5b | `LineProduct_Changed` の ERR-NOTFOUND の `FxRedirect(ListBackUrl)` を同上に | EC-3 の 2 ケース（05:57:30〜05:58:20） | Edit 2735：同上（期待 1／実際 0） |
| M-6 | 保存の ERR-NOTFOUND の `return ListBackUrl;` を同上に | EC-4 の 2 ケース（05:58:32〜05:59:22） | Edit 2735：同上 |
| M-7 | `OrdTfDetail.aspx.cs` の `UOC_btnEdit_Click` の ERR-NOTFOUND の `return BackUrl;` を同上に | EC-5 の 2 ケース（05:59:36〜06:00:24） | Detail 1314：同上（期待 1／実際 0） |
| M-8 | `OrdTfEdit.aspx.cs` の `UOC_FormInit` の ERR-NOTFOUND の `FxRedirect(ListBackUrl)` を同上に | EC-6 の 2 ケース（06:00:42〜06:01:29） | Edit 2735：同上 |
| M-9a | `OrdTfDetail.aspx.cs` の `Show` の `this.btnEdit.Enabled = rv.CanEdit;` を `true` に | EC-8・EC-9（06:01:41〜06:02:26） | EC-8 は Detail 1042、EC-9 は Detail 1059（足した `#btnEdit` の行）：`Locator expected to be disabled` |
| M-9b | `Show` の `SetFooterButtons(rv.CanEdit)` を `SetFooterButtons(true)` に（削除だけ） | EC-8・EC-9（06:02:40〜06:03:24） | EC-8 は Detail 1043、EC-9 は 1060（足した `#btnMain1` の行）：`Locator expected to be disabled` |
| M-10 | `Show` の `this.shippedDate.Text = Date(rv.ShippedDate);` を空に | EC-8・EC-9（06:03:35〜06:04:19） | EC-8 は Detail 1040、EC-9 は 1058（足した `#shippedDate` の行）：`Locator expected to have text '2026/12/19' But was: ''` |
| M-11 | `UOC_btnEdit_Click` の `!CanEdit` の分岐の `this.Show(latest);` を消す（読み直さない形） | EC-8・EC-9（06:04:31〜06:05:15） | M-10 と同じ行・同じ値（EC-8 は 1040、EC-9 は 1058：`expected '2026/12/19' But was: ''`。既存の「エラーの行」の期待は通った） |
| M-17 | `Show` の `this.status.Text` を `未出荷` に固定 | EC-8 だけ（EC-9 は通った。06:05:26〜06:06:05） | Detail 1041：`Locator expected to have text '出荷済' But was: '未出荷'` |
| M-12 | `OrdTfEdit.aspx.cs` の `Freight_Changed` の `bool ok = t == "" \|\| (…)` から `t == "" \|\|` を外す | EC-7 の 2 ケース（06:06:16〜06:07:00） | Edit 2890：`Locator expected to have text matching regex '^\s*$' But was: '送料は 0 以上の数値で入力してください。'`（`#FreightError`） |
| M-13 | 送料の取り込みの `if (t == "") m.FreightValue = 0m;` を `if (t == "") { }` に | EC-7 の 2 ケース（06:07:18〜06:08:03） | Edit 2891：`登録`＝`expected '20.00' But was: '25.50'`、`編集`＝`expected '20.00' But was: '25.00'`（`#FreightError` の行は通った） |
| M-14 | `OrdTfDetailNotice.Take` の `Session.Remove(Key)` を外す（取り出し側） | EC-10 の `確定`・`取消`・`確定と警告`・`保存`、EC-11 の 3 ケースの 7 ケース。`詳細の編集のエラー`は通った（積まないので。06:08:18〜06:13:00） | Ship 1952（`確定と警告` は 1953。最後の `#messageArea`）：`確定`＝`期待 0：／実際 1：[(text-info) 受注 ID 135365 の出荷情報を更新しました。]`、`取消`＝`期待 0／実際 1：[(text-info) 受注 ID 135366 の出荷を取り消しました。]`、`確定と警告`＝`期待 1：Warning:商品マスタに無い商品の明細があります。／実際 2：[(text-warning) 商品マスタに無い商品の明細があります。 \| (text-info) 受注 ID 1353nn の出荷情報を更新しました。]`、`保存`＝`期待 0／実際 1：[(text-info) 受注 ID 135368 を保存しました。]`、`保存の出荷済`・`編集の読み込みの出荷済`＝`期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]`、`保存の衝突と出荷済`＝`期待 0／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]`（前提の確かめと `#freight` =「99.00」は通った） |
| M-14b | 保存の成功の `OrdTfDetailNotice.Put(false, …)` を `PutStale`（Session の別キー `OrdTfDetailStale` にだけ書き、詳細の `UOC_FormInit` が消さずに毎回足す）に置き換える（積み手 (iii)） | EC-10 の `保存` だけ（7 ケースは通った。06:13:19〜06:14:26） | Ship 1952：`行の数が違う（期待 0：／実際 1：[(text-info) 受注 ID 135376 を保存しました。]）`（前提の確かめは 1 行で通った） |
| M-14c | `UOC_btnEdit_Click` の `AddMessage(MsgKind.Error, MsgShippedFromDetail)` の直後に、同じ文言を `OrdTfDetailStale` にも書く（積み手 (iv)。描き直しの応答は `UOC_FormInit` を通らないので、前提の確かめは 1 行で通る） | EC-10 の `詳細の編集のエラー` だけ（06:14:38〜06:15:44） | Ship 1952：`期待 0：／実際 1：[(text-danger) 出荷済の受注は編集できません。出荷を取り消してから編集してください。]`（前提の確かめは 1 行で通り、最後の `#messageArea` で落ちた） |
| M-14d | `OrdTfShip.aspx.cs` の `Done` の `OrdTfDetailNotice.Put(false, message)`（詳細から）を `PutStale` に（積み手 (i)(ii)） | EC-10 の `確定`・`取消`・`確定と警告` の 3 ケース（06:15:56〜06:17:14） | Ship 1952（`確定と警告` は 1953）：`確定`＝`期待 0／実際 1：[(text-info) 受注 ID 135389 の出荷情報を更新しました。]`、`取消`＝`期待 0／実際 1：[(text-info) 受注 ID 135390 の出荷を取り消しました。]`、`確定と警告`＝`期待 1：Warning:商品マスタに無い商品の明細があります。／実際 2：[(text-warning) 商品マスタに無い商品の明細があります。 \| (text-info) 受注 ID nnn の出荷情報を更新しました。]` |
| M-14e | 保存の衝突と出荷済の `Put(true, …)` ×2 を `PutStale` に（積み手 (v)） | EC-11 の `保存の衝突と出荷済` だけ（06:17:28〜06:18:34） | Ship 1952：`期待 0：／実際 2：[(text-danger) 他の利用者によって更新されています。最新の内容を読み込み直してください。 \| (text-danger) 出荷済の受注は編集できません。]` |
| M-14f | 保存の出荷済 `ERR-BIZ` の `Put(true, …)` を `PutStale` に（積み手 (vi-a)） | EC-11 の `保存の出荷済` だけ（06:18:46〜06:19:54） | Ship 1952：`期待 0：／実際 1：[(text-danger) 出荷済の受注は編集できません。]` |
| M-14g | `OrdTfEdit.aspx.cs` の `UOC_FormInit` の出荷済の `Put(true, …)` を `PutStale` に（積み手 (vi-b)） | EC-11 の `編集の読み込みの出荷済` だけ（06:20:05〜06:21:12） | Ship 1952：同上（期待 0／実際 1：[(text-danger) 出荷済の受注は編集できません。]） |
| M-15 | `OrdTfDetail.aspx.cs` の `UOC_ModalDialog_End` の `FxRedirect(…)` を外す（親を再読み込みしない） | 8 ケースすべて失敗（06:21:26〜06:23:51）。**ただし意図した行（`#freight`）で落ちたのは 5 ケース**：`保存`・`詳細の編集のエラー`・EC-11 の 3 ケース | Ship 1950（`#freight`）：`Locator expected to have text '99.00' But was: '7.00'`（`保存`）・`'12.50'`（`詳細の編集のエラー`）・`'5.00'`（EC-11 の 3 ケース）。**`確定`・`取消`・`確定と警告` は、子画面を閉じたあとの前提の確かめ（親の再読み込みで完了の知らせが親に出ること）で先に落ちた**（`行の数が違う（期待 1：Info:受注 ID … ／実際 0：[]）`。`確定と警告` は `期待 2／実際 1`）ので、「落ちた」に数えない |
| M-15b | `UOC_ModalDialog_End` の先頭に「2 回目以降は何もしない」（Session の印で、最初の閉じるだけ親を再読み込みする）を足す | EC-10 の `確定`・`取消`・`確定と警告` の 3 ケース（`保存`・`詳細の編集のエラー` は通った。06:24:09〜06:25:43） | Ship 1950（`#freight`。前提の確かめを通ってから）：`expected '99.00' But was: '20.00'`（`確定`・`確定と警告`）・`'7.25'`（`取消`） |
| M-16 | 保存の ERR-NOTFOUND の分岐の `return ListBackUrl;` の前に `pv.Mode = "new"; new OrdTfBusiness().DoBusinessLogic(pv, Iso);`（消えた受注を登録として作り直す。B層は変えない） | EC-4 の 2 ケース（06:25:54〜06:26:42） | Edit 2738（`#pageInfo`。受注数 40 の行より前）：`expected '2 / 2 ページ' But was: '3 / 3 ページ'`（作り直した受注は編集の画面の受注日〔消した i = 1 と同じ〕で 3 ページ目の 1 件になり、41 件・3 ページに戻る。ケース 1 と同じ結果。受注数の行そのものには届かなかったが、受注を作り直す作りは捕まった） |
| M-18 | `UOC_btnCancel_Click` の「変更が無ければ確認なしで `CancelUrl` を返す」分岐を外す（いつも確認を出す） | EC-1 の 2 ケース（06:26:57〜06:29:35。`#orderList` の待ちが `Long`＝60 秒なので長い） | Edit 2733：`Locator expected to be visible Error: element(s) not found`（`#orderList`。**画面は編集の画面（`受注 ID （登録時に採番）`）に留まり、失敗時の aria snapshot の末尾に `- iframe`（YES/NO 擬似ダイアログの iframe）が出ていた**＝確認が出て答えられず止まった。`#AjaxYesNoPseudoDialog` 自体の可視は、失敗の応答の snapshot の `iframe` で確かめた） |
| M-19b | `ShowList` の `#totalCount` の件数を、`?back=1` のときだけ 1 つ減らす | EC-1〜EC-6 の全 12 ケース（06:32:19〜06:34:34） | Edit 2739（Detail 1316 の次。`#totalCount`）：`Locator expected to have text '全 40 件' But was: '全 39 件'`（`#pageInfo` の行は通ってから） |
| M-20b | `ShowList` で、`?back=1` のときだけ一覧の先頭の 1 行を除く（`rows.RemoveAt(0)`） | EC-1〜EC-6 の全 12 ケース（06:34:46〜06:37:01） | Edit 2740（Detail 1317。`ExpectListAsync` の行の数）：`Locator expected to have count '20' But was: '19'`（`#pageInfo`・`#totalCount` の行は通ってから） |
| M-21b | `ShowList` の `#pageNo` を、`?back=1` のときだけ `1` に固定 | EC-1〜EC-6 の全 12 ケース（06:37:12〜06:39:28） | Edit 2741（Detail 1318）：`Locator expected to have value '2' But was: '1'`（`#pageInfo`・`#totalCount`・一覧の行の行は通ってから） |

- **M-19・M-20・M-21 を b に替えた理由**：8 章の書き方（`ShowList` を常に壊す）で最初に流した M-19（06:29:56〜06:32:02）は、12 ケースすべてが**前提の確かめ**（`OpenLastPageAsync` の `#totalCount` =「全 41 件」。Edit 2721）で先に落ちた（`expected '全 41 件' But was: '全 40 件'`）。**意図した「戻った一覧」の行で落ちていない**ので「落ちた」に数えず、戻った一覧（`?back=1`）のときだけ壊す M-19b に替えた。M-20・M-21 も同じ理由で最初から b の形で当てた（M-20・M-21 の「常に壊す」形は流していない）。
- **M-14・M-14b〜g で、落ちるケースの集合が違う**：取り出し側は 7 ケース、積む側は積み手ごとに 1〜3 ケース（`保存`／`詳細の編集のエラー`／`確定`・`取消`・`確定と警告`／`保存の衝突と出荷済`／`保存の出荷済`／`編集の読み込みの出荷済`）。**積み手ごとにケースを分けた理由が、この結果で裏付けられた**。M-14（取り出し側）は `詳細の編集のエラー`を落とさない（入れ物に積まないので）。
- **補助を変えた確かめ（テストのクラスの private なメソッド）**：Edit クラスの `ExpectLastPageReturnAsync` が読む `#pageInfo`・`#totalCount`・`#pageNo`・`#CustomerID`・`#messageArea` は、**戻った一覧のもの**であることを、M-4（戻り先を既定の一覧に変えると `#CustomerID` が空で落ちる＝一覧の復元の結果を読んでいる）・M-5〜M-8・M-1〜M-3・M-19b〜M-21b で確かめた。先に `#orderList` が見える・`#orderId` が 0 件を確かめている（登録・編集の画面の同名の要素と取り違えない）。Ship クラスの `OpenAndCloseThenExpectNoCarriedAsync` が読む `#freight`・`#messageArea` は親（詳細。`page`）のもので、子画面（`dlg`）の要素でないことを、M-15・M-15b（親を再読み込みしないと `#freight` が前の値のままで落ちる）で確かめた。**Detail クラスの既存の `ExpectLastPageReturnAsync` は変えていない**。
- **壊す確かめにしていない期待**：`#subtotal`・`#messageArea`（EC-7）と `#orderId`（EC-10・EC-11）は、8 章に書いたとおり単独では落とせない補助の確かめ。EC-4 の受注数 40 は M-16 では受注数の行に届かず、`#pageInfo` で先に落ちた（ケース 1 と同じ）。

### 9.4 探り (1)〜(7)

- (1) 登録の `#btnCancel`（変更なし）が、確認を出さず一覧（`?back=1`）へ移る：EC-1 が通った（M-18 で確認を出すと一覧が出ず止まる）。
- (2) 顧客・商品の選択の `ERR-NOTFOUND` が一覧へ戻る：EC-2・EC-3 が通った。
- (3) 編集の URL の直接の GET（EC-6）が保持した一覧状態で一覧へ戻る：EC-6 が通った。
- (4) 空の送料の合計：EC-7 が通った（`25.50`／`25.00` → `20.00`。ポストバック）。
- (5) 詳細の「編集」の後の `#shippedDate` が今日・`#btnEdit`・`#btnMain1` が非活性：EC-8・EC-9 が通った。
- (6) 出荷済の受注（`ShipOrder` の後）でも `#btnShip` で子画面が開く：EC-10 の `詳細の編集のエラー`が通った。
- **(7) `DEC-CMN-21` の経路の実測（記録だけ。期待にしない）**：一時の探りのテスト（`ProbeTmp.cs`。05:45:33〜05:45:58。**使い終わったら消し、組み直して、差分に残っていないことを確かめた**）で、未出荷の受注（`NewSavableOrder` と同じ作り）の編集を直接開き、`#Freight` を `7` に変えて保存し、詳細に「受注 ID o を保存しました。」を出した状態で、詳細の削除（`#btnMain1`）を押した。結果：**確認の擬似ダイアログが見えるとき、`#messageArea` は「受注 ID 133133 を保存しました。」のまま（前の知らせが残る）。続けて確認の「いいえ」を答えた後も、`#messageArea` は「受注 ID 133133 を保存しました。」のまま。擬似ダイアログは消え、受注は 1 件のまま**（削除されない）。コードから読んだ見込み（共通メッセージ領域が ViewState で持ち越される）どおり。`DEC-CMN-21`（当たらない。残ってよい）と矛盾しない。期待にしない。

### 9.5 戻した後の流し（足した・変えた 3 つのクラス。全件は流していない）

壊す確かめの後、4 つのファイルを元に戻し（md5 一致）、更新時刻を今にして Web を組み直した（06:39:39）。そのあと、3 つのクラスを `--filter` で分けて流した（分けた回の件数の合計が `--list-tests` と一致：Edit 30+17+11+19+6+28 = 111、Detail 25+27 = 52、Ship 27+21+28 = 76）。

| 回 | 内容（フィルター） | 開始〜終了 | 結果 |
| --- | --- | --- | --- |
| E1 | `OrdTfEditScreenTests`：`.登録_`・`.顧客選択_`・`.送料_`・`.明細`・`.日付入力途中_` | 06:40:44〜06:42:51 | 30 件中 30 合格 |
| E2 | 同：`.商品選択_`・`.在庫超過_`・`.警告_` | 06:42:58〜06:44:09 | 17 件中 17 合格 |
| E3 | 同：`.キャンセル_` | 06:44:12〜06:45:06 | 11 件中 11 合格 |
| E4 | 同：`.編集_` | 06:45:09〜06:46:31 | 19 件中 19 合格 |
| E5 | 同：`.保存_ERR` | 06:46:35〜06:47:37 | 6 件中 6 合格 |
| E6 | 同：`.保存_` から `.保存_ERR` を除く | 06:47:44〜06:50:10 | 28 件中 28 合格 |
| D1 | `OrdTfDetailScreenTests`：`.詳細_`・`.一覧_` | 06:50:13〜06:51:32 | 25 件中 25 合格 |
| D2 | 同：`.削除_`・`.詳細の編集_`・`.次の操作_`・`.クリア_` | 06:51:35〜06:53:56 | 27 件中 27 合格 |
| S1 | `OrdTfShipScreenTests`：`.確定_` | 06:54:16〜06:56:20 | 27 件中 27 合格 |
| S2 | 同：`.取消_`・`.一覧_`・`.詳細_`・`.出荷_`・`.子画面_` | 06:56:23〜06:57:58 | 21 件中 21 合格 |
| S3 | 同：`.閉じる_`・`.表示_` | 06:58:01〜06:59:58 | 28 件中 28 合格 |

- **合計 239 件中 239 合格・失敗 0**（既存 217 件と足した 22 件。強めた EC-8・EC-9 を含む）。**揺れ 0 件**。
- 各回の前後：外の E2E（`MultiPurposeAuthSite|BrowserE2E|ASPNETWebService|vite`・`C:\MultiPurposeAuthSite\*`・`C:\OpenTouryo\*`）0 件、`iisexpress`・`testhost`・`vstest` の残り 0 件、メモリの空き 7.6〜8.2 GB。途中に始まった外のプロセスは無い。デスクトップの操作との重なりは無い（この回は Web のみ）。

### 9.6 流し方の記録（逸脱）

- 「壊す・組み立て・流しをつながない」は、すべて別のコマンドで行った（壊す＝壊し方の適用と置いた行の確認、組み立て＝BUILD OK の確認、流し）。**起動の前の外の E2E・メモリの確かめ（`ext.ps1`）は、流しと同じコマンドの先頭で行った**（指示は「別のコマンド」）。結果の読み方に影響は無いが、指示に反する。
- M-14 の流し（06:08:18〜06:13:00）は、180 秒を超えてバックグラウンドの実行になった（待ちの確認は出力ファイルの末尾の `end` で行い、完了の通知を受けた）。
- M-19 の最初の流し（06:29:56〜06:32:02）は、前提の確かめで落ちたので**無効**（9.3 末尾）。M-19b に替えて流し直した。
- 一時の探りのテスト（`ProbeTmp.cs`）を足して使い、**消した**（`git status` に残っていない）。

### 9.7 段 2 の判定のための申告

- 足したテストは 22 ケースとも**最初から通った**ので、Red（落ちる確かめ）は無い。壊す確かめは上のとおり。
- 表に無い条件・期待は足していない。**テスト仕様の表との差**：4.1 の `SaveEditedAsync` の `#Freight` のポストバックの待ちは、`OrdTfEditScreenTests` の `PostbackAsync` を足さず、Ship クラスの中で `window.__pbOld` の印と POST の応答を直接書いた（表の「同じ中身」）。
- **実物との差（段 2 の承認の後に、文書を実物に合わせた）**：(a) **EC-9 の足した 3 行（`#shippedDate`・`#btnEdit`・`#btnMain1`）は、既存の最後の `ExpectRowsAsync(…, ErrorRow(MsgShippedEdit), WarningRow(MsgMissing))` の前（既存の `#CustomerID` の期待の後）に挟まっている**（表の「後ろに足す」「末尾」とは違う）。既存の行は変えず、消さず、順も変えていないので、期待は弱まっていない（EC-8 は末尾に足した）。4.2・9.1 を実物に合わせて書き直した。(b) **`OpenAndCloseThenExpectNoCarriedAsync` は `ExpectParentReloadedAsync` を呼ばない**。親の再読み込みは `#freight` =「99.00」（15 秒）で待つ（M-15 が `#freight` の行で落ちるのはこのため）。4.1 を実物に合わせて書き直した。**テストのコードは変えていない**（全件の流しの後にコードを動かさないため、文書側を直した）。
