# テスト仕様：出荷ステータス更新ダイアログ・ケース 1（MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@348509b（ブランチ proxy/ord-management。a415b5d からの差分は DEC-ORD-92 の追加だけ〔80dbe49 からは DEC-ORD-91・92 の追加〕。決定記録 `LLD/Decisions` を含む）。本文 `HLD/Common.md`・`HLD/UI_FlowList.md`・`LLD/EventSpec/Orders.md`・`LLD/UI_ElementsAndEventList/Orders.md`・`LLD/TableSchema/Orders.md`・`LLD/TableSchema/Products.md` と、決定記録 `LLD/Decisions/Common.md`〔DEC-CMN-01〜15〕・`LLD/Decisions/Orders.md`〔DEC-ORD-01〜92〕を合わせて読んだ（`SC-ORD-04`・`EV-ORD-401`〜`404` を直接決めた決定記録は DEC-ORD-50〜63・77・79・85。洗い出しは 2 章）。
規約：[cmn-framework.md](./cmn-framework.md)（VerifyCaTddForOT@ad944bb）の「画面共通」（ダイアログのメインボタン・日付の入力・入力途中の値・同時に当たるメッセージ）・「MVC」、[cmn-testfirst.md](./cmn-testfirst.md)。
対象の仕様：[OrdTfShipCase13](./test3-testfirst-OrdTfShipCase13.md)（ケース 1・3 のうち**ケース 1 だけ**）。
写し元（期待は仕様と規約から起こし、写したものは 1.1 の表で 1 件ずつ突き合わせた）：ケース 2 の[出荷ダイアログ](./test3-testfirst-OrdTfShip-mvc-core-tests.md)（4 章）と、その後の回で足した出荷の確かめ（[OrdTfRevise](./test3-testfirst-OrdTfRevise-mvc-core-tests.md) 3.2・[OrdTfMessages](./test3-testfirst-OrdTfMessages-mvc-core-tests.md)・[OrdTfDoubleSubmit](./test3-testfirst-OrdTfDoubleSubmit-mvc-core-tests.md) 4.5・[OrdTfLayoutGuard](./test3-testfirst-OrdTfLayoutGuard-mvc-core-tests.md)）。**ケース 2 のテスト仕様は変えない**（承認済みの記録）。
同じケース 1 の前の回：[受注一覧](./test3-testfirst-OrdTf-mvc-tests.md)・[受注詳細](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)・[登録・編集](./test3-testfirst-OrdTfEditCase13-mvc-tests.md)・[メッセージの重なり](./test3-testfirst-OrdTfMessagesCase13-mvc-tests.md)・[17 回目の片付け](./test3-testfirst-OrdTfEditFollowup-mvc-tests.md)（承認・実装済み。このケースはその上に足す）。

対象：`SC-ORD-04`（`I01`〜`I08`、`B01`〜`B03`）、`EV-ORD-401`〜`404`、`EV-ORD-108`（一覧の `SC-ORD-01-B04` から）、`EV-ORD-205`（詳細の `SC-ORD-02-B03` から）。
範囲外：`SC-ORD-05`（帳票）とそこへの遷移（`EV-ORD-204`。詳細の `B04`・`B05` は置かない）。配送管理の出荷追跡画面（`SC-SHP-04`）からの表示。ケース 2 の変更、ケース 3、Windows Forms、`_Layout.cshtml`・共通の JS・CSS の変更。

> **仕様の決定は 6 章に 2 件で、どちらも答えが出た**（1：出荷日が入力途中のときの出荷取消＝止めない〔決定 1。SH-59 を足した〕。2：ERR-NOTFOUND で一覧へ戻るときに完了の情報も出す＝両方出す〔DEC-ORD-91。SH-54 の保留を解いた〕）。人に上げるものは残っていない。ケース 2 の 3 回目の決定のうち、このケースで同じ読みにするものは 1.1 と 2 章で確かめた。

## 0. 進め方の前提

- **B層・D層・SQL は変えない**（`Shared\` の `OrdTfBusiness`・`OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel`、`resource\Sql\` は作成済み。ケース 2 の回と、その後の `OrdTfRevise`〔DEC-ORD-73・75・77・78〕で承認済みのテストが net10.0・net48 の両方で流れている）。**B層のテストは足さない**。B層のテストは `MVC_Sample\MVC_Sample.Tests`（net48）にあり、この回は変えないので流さない（段 4 の終わりに、変えていないことを `git status` で確かめる）。足りないものが見つかったら、止まって報告する。
- **作るもの**：
  - E2E：`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests.cs`（**新規のクラス**。3 章）。既存の `OrdTfScreenTests.cs` の 1 か所を変える（3 章）。
  - 実装（段 4。見込み）：`Controllers\OrdTfController.cs` にアクション、`Views\OrdTf\Ship.cshtml`（ダイアログの中身。部分ビュー）、`Views\OrdTf\Index.cshtml`（操作列・ボタン）・`Detail.cshtml`（`#btnShip`）、ダイアログの script（`Scripts\app\` に新しいファイル）。**`_Layout.cshtml`・`Scripts\touryo\common.js`・CSS・設定・親クラス 1・2 は変えない**。
- **テストのプロジェクト・アプリの起動・ログイン・ブラウザ**は受注一覧・受注詳細のとおり（`AppHost`・`TestData`・`MessageRows`・`SubmitGuard`・`DateInput`・`QualityAttributes` は作成済み。**新しいプロジェクトは作らない**）。E2E の日付は 2198 年。`[SetUp]` でログイン、`page.SetDefaultTimeout(5000)`・`SetDefaultNavigationTimeout(60000)`。**操作の前に `Expect` で要素を待つ**（要素が無いときに、操作が待ち続けて `TimeoutException` になるのでなく、`Expect` の失敗で落ちる）。確認ダイアログは `page.Dialog` で受けて `dialogs` に記録し、`acceptDialog` で承認か取り消し。入力は `FillAsync`・選択は `SelectOptionAsync`。
- **`TestData` に足すのは 2 つだけ**：`UnshipOrder(orderId)`（他の利用者の出荷取消を模す。`ShippedDate = NULL`・`RowVersion + 1`・その受注の明細の数量だけ `Products.UnitsInStock` を戻す〔テストが作った商品だけ〕。SH-58）と、`NewCustomer` の任意の引数 `companyName`（既定は今の「Tf＋目印＋GUID 8 桁」。SH-18）。既存の呼び出しは変わらない。この回の準備に要るもの（`NewCustomer`・`NewShipper`・`NewProduct(unitsInStock:)`・`NewOrder`・`NewDetail`・`NewOrdersSequence`・`GetOrder`・`GetUnitsInStock`・`SetUnitsInStock`・`GetProductRowVersion`・`BumpOrder`・`ShipOrder`・`DeleteOrder`・`DeleteProduct`・`CountOrders`・`CleanUp`）は、`MVC_Sample.E2ETests\TestData.cs` にある（確かめた）。後片付けは落ちても行う（`TearDown` の `CleanUp`。商品は明細・受注より後に消す）。
- **データを書き換えるテスト**（出荷の確定・取消。`Orders` と `Products.UnitsInStock` を書き換える）は、**テストが作った顧客・受注・明細・配送業者・商品だけ**を書き換える・消す。既存の受注（830 件）・商品（77 件）は書き換えない。在庫の不足・ちょうど 0 になる、も、テストが作った商品で作る。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と終わりが違えば止まって報告（受注 ID の最大は比べない）。**段 1 は流さない**（この文書を書いた時点の値：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`）。接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- 表示のメッセージは仕様の文言そのまま（`DEC-CMN-01`）。**本文に文言があるもの**（`ERR-NOTFOUND`・`ERR-CONFLICT`・在庫不足・取消の確認・完了メッセージ・`ORD-T3` の違反・削除の完了）だけを期待にする。**文言が無いもの**（項目単位の検証の文言）は「空でない」「`text-danger`」だけを確かめる（DEC-ORD-56）。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない。段 4 の実装はこれに従う）

ケース 2 の契約（[ケース 2 のテスト仕様](./test3-testfirst-OrdTfShip-mvc-core-tests.md) 1.2・2.1・2.2）を、規約の後の改訂と、ケース 1 の作りに合わせて書き直した。**ダイアログの取得・確定・取消・閉じるのアクション名・URL は固定しない**（画面の操作だけで確かめる。例外：`SH-54` は、確定・取消の POST を `page.RouteAsync` で捕まえる〔パスは固定しない。メソッドが POST の最初の 1 回。1.2 のとおり確定・取消は Ajax の POST に固定〕。詳しくは 4.6）。

### 1.1 写し元（ケース 2）との突き合わせ

| 写し元の項目 | ケース 1 での扱い | 理由 |
| --- | --- | --- |
| 出荷日の入力欄（`#shipShippedDate`）の値の形 `yyyy/MM/dd` のテキスト | **`<input type="date">`。値は `yyyy-MM-dd`**（入れる値も読む値も）。表示のテキスト（`#shipRequiredDate`・一覧の日付の列・詳細の日付）は `yyyy/MM/dd` のまま | 規約「画面共通」（Web 画面の日付の入力は `type="date"`）。ケース 2 は OrdTfRevise で直した（E-13） |
| 出荷日の入力途中の値の確かめが無い | **足す**（`SH-14`・`SH-28`・`SH-29`・`SH-51`） | 規約「画面共通」（入力途中の値は画面の script が送信を止め、項目の直下に形式の違反として出す。**閉じる〔B03〕は入力を捨てる操作で止めない**）。対象の仕様（入力途中の値） |
| `確定_詳細から確定した後の削除は競合しない`（確定の後に削除して成功） | **変える**：確定の後は削除が**非活性**（`SH-22`）。`RowVersion` の更新の確かめは取消の後の削除（`SH-42`）と閉じるの後の削除（`SH-47`）に移す | DEC-ORD-78（出荷済の受注は削除できない）。ケース 2 は OrdTfRevise で同じに直した（E-15・E-16） |
| `閉じる_詳細は再読み込みする` の後半（`ShipOrder` の後に削除して成功） | **変える**：後半は「`#btnMain1`（削除）が非活性」 | DEC-ORD-78 |
| 確認ダイアログ（取消）は `window.confirm` | **同じ**（`dialogs` に記録。文言は `MsgCancelConfirm`） | 規約「MVC」（ダイアログは JavaScript 機能）・`EV-ORD-403` 手順 1 |
| ボタン `#shipMain1`〜`#shipMain5`・`#btnShipClose`（ダイアログの下部に 5 つのメインボタンと閉じる） | **同じ**。ケース 2 では仕様の決定（決定 1）だったが、**規約「画面共通」が、ダイアログのメインボタンはダイアログのフッタ部に 5 つ・閉じるはメインボタンに含めないと書いた**（ケース 2 の LayoutGuard の回）ので、ケース 1 は規約の適用で、決定に上げない | 規約「画面共通」（ダイアログ）。`SC-ORD-04-B01`〜`B03` の配置は「ダイアログ下部」 |
| `#shipMessage` の行の確かめ（`ExpectRowsAsync`） | **同じ**（`MessageRows` はケース 1 にある。行は 1 件 1 要素、種類は行ごとの class） | 規約「画面共通」（同時に当たるメッセージ） |
| 一覧の保持された状態で戻る（`OrdTfListState`。Session） | 同じ。ケース 1 は `OrdTfController` の `Back`（`TempData` で完了・エラーを運ぶ）。**作りは固定しない**（画面の結果だけを見る） | DEC-ORD-51・28 |
| 二重送信（`DEC-ORD-85`。Ajax の確定・取消） | **同じ**（`SH-52`・`SH-53`）。`SubmitGuard` はケース 1 にある | DEC-ORD-85、スキル `opentouryo-layer-p-mvc`（Ajax は送信中の印で 2 回目を送らない）、スキル `opentouryo-test-e2e-web` の `references/submit-guard.md` |
| 内訳の商品マスタに無い明細（`DEC-ORD-77`・`73`・`75`）・警告（`DEC-ORD-79`：定めない） | **同じ**（`SH-15`。`#shipMessage` は期待にしない） | DEC-ORD-77・73・75・79 |
| 完了の情報と 0 件の知らせ・警告の同時表示（OrdTfMessages の N-3・N-4 当たり） | **同じ**（`SH-36`・`SH-37`。ケース 1 の一覧・詳細は OrdTfMessagesCase13 で作成済み） | 規約「画面共通」（同時に当たるメッセージ）。DEC-ORD-82 (a) とDEC-ORD-44 の「重なりは定めない」は、規約が決める（OrdTfMessages の読み） |
| 一覧の `操作` 列を足す前の `初期表示_一覧とページ情報` の 9 列の期待 | **変える（期待値の変更）**（3 章） | `SC-ORD-01-I06`（列 10）・`SC-ORD-01-B04` |
| 画面の出力のエンコード（ケース 2 に確かめが無い） | **足す**（`SH-18`） | 対象の仕様「画面の出力」。ケース 1 の編集に前例（`編集_DBの文字列と入力の文字列はエンコードして出す`。OrdTfEditCase13 の決定 2 の答え） |
| 古い完了メッセージが次の画面に残らない確かめ（ケース 2 に無い） | **足す**（`SH-54`・`SH-55`） | `EV-ORD-402` 手順 9・`403` 手順 9・`205` 手順 2・`EV-ORD-201`（`ERR-NOTFOUND`）・F-4・DEC-ORD-28。ケース 1 は `TempData` で完了メッセージを運ぶので、取り出す前に別の画面へ戻す分岐が起こりうる（17 回目の MC-2 と同じ型） |
| 検証エラーの後に、違反の無くなった項目のエラーが消える確かめ（ケース 2 に無い） | **足す**（`SH-27`） | `ERR-VALIDATION`・DEC-CMN-05（項目単位の違反は該当入力項目の直下。違反の無い項目には出ない） |
| 入力途中で止めた後の確かめ（処理中ダイアログが残らない・直せば送れる） | **足す**（`SH-29`） | 規約「画面共通」（止めたときは送信の処理を呼ばない。呼ぶと送信済みの印と処理中ダイアログが残り、以後の送信もできない）。`references/submit-guard.md` の 1・2 |

### 1.2 P層（MVC）の動き

| 対象 | 指定 |
| --- | --- |
| 一覧の出荷更新（`SC-ORD-01-B04`） | 各行の「操作」列（10 列目。`td` の 10 番目）の `<button type="button" class="btn-ship">`。表示名は「出荷更新」。**`ShippedDate` が NULL でない行（出荷が遅れた「納期遅延」の行を含む）は「出荷変更」**（DEC-ORD-50）。常時活性。押すと、一覧の上にダイアログを重ねて表示する（`EV-ORD-108`）。**`type="button"`**（検索のフォームを送信しない） |
| 詳細の出荷更新（`SC-ORD-02-B03`） | `<button type="button" id="btnShip">`（キャプション「出荷更新」。画面上部＝`#detailList` より前。`#contents` の中で `#footer-buttons` の外。常時活性）。押すと、詳細の上にダイアログを重ねて表示する（`EV-ORD-205`） |
| ダイアログ（`SC-ORD-04`） | `#shipDialog`。**元画面の上に重ねて表示する**（F-5）：開いている間も元画面の URL は変わらず、元画面の要素（一覧は `#orderList`、詳細は `#orderId`）はそのまま残る。重ねる作り（部分ビューを取って差し込む・`<dialog>`・Bootstrap の modal・iframe など）は計画で決める（実装の決定。`Views\OrdTf\Ship.cshtml`）。**ダイアログを閉じる経路は B03 だけにする**（背景のクリック・Esc で、再読み込みをせずに閉じる作りにしない。仕様の経路ではない。**これは計画への条件**で、テストは固定しない。5 章） |
| 確認ダイアログ | `window.confirm`。取消だけ（「出荷を取り消し、在庫を戻します。よろしいですか？」）。**出荷の確定・情報更新には確認を出さない**（`EV-ORD-402` に確認の手順が無い）。**閉じる〔B03〕にも確認を出さない**（`EV-ORD-404`。入力途中の値があっても） |
| 確定・取消の成功 | ダイアログを閉じ、元画面を再読み込みする（一覧は DEC-ORD-51、詳細は `EV-ORD-201`）。元画面の `#messageArea` に完了メッセージ（情報 `text-info`。DEC-ORD-55）。**成功の後の再読み込みで二重に確定しない**（POST の結果を返さず、再読み込みは GET） |
| 閉じる（`EV-ORD-404`） | ダイアログを閉じ、元画面を、変更がなくても再読み込みする。DB は更新しない。`#messageArea` は空 |
| 検証の違反（`ERR-VALIDATION`） | ダイアログに留まり、入力値を保持し、項目の直下に違反を出す（DEC-CMN-05。出荷日の受注日以前も項目の直下：DEC-ORD-57）。**項目単位は `#shipMessage` に出さない** |
| 業務エラー・競合・消された | 在庫不足（`ERR-BIZ`）はダイアログに留まり入力値を保持（DEC-ORD-54）。`ERR-CONFLICT` はダイアログに留まり DB の最新で再表示（入力は捨てる。モード・ボタン・内訳も最新。DEC-ORD-53）。`ERR-NOTFOUND` はダイアログを閉じ、保持された一覧状態の一覧へ戻りエラー（DEC-ORD-52・28） |
| 送信 | 確定・取消は POST（`[ValidateAntiForgeryToken]`）。**確定・取消は Ajax（`fetch` 等）の POST に固定する**（テストが固定する契約。応答は JSON などで返し、成功したらスクリプトがダイアログを閉じ、元画面を再読み込みする。フォームの送信にしない。理由：DEC-ORD-85 が Ajax の送信中の 2 回目を対象にした決定で、フォームの送信なら規約「画面共通」の `Fx_OnSubmit`〔処理中ダイアログ〕が別に当たり、その期待を持たないため）。**「表示時点の出荷済／未出荷の別」と `RowVersion` をダイアログが保持する方法（hidden か Session か）も計画で決める**（どちらでも、B層は DB の `Orders` の行で業務の検証をする。DEC-ORD-60）。**送信中の 2 回目は送らない**（DEC-ORD-85。印・無効化など作り方は実装に任せる）。**出荷日の入力途中の値は、画面の script が確定の Ajax の送信を止める**（規約）。止めたときは送信中の印を立てない（6.2）。フォームの送信の `Fx_OnSubmit`（処理中ダイアログ）は、Ajax に固定したので当たらない |

### 1.3 ダイアログの id・class（E2E が決める。段 4 の実装が付ける）

| 対象 | 指定 |
| --- | --- |
| ダイアログ | `#shipDialog`（開いているとき可視。閉じたら不可視か DOM に無い）。元画面の id と重ならない（ダイアログの要素はすべて `ship` で始める。**ただし `#shipName`・`#shipAddress`・`#shipCity`・`#shippedDate`・`#shipperName` などは詳細画面が既に使っているので、ダイアログの id には使わない**。ダイアログの id はすべて `#ship` ＋ 大文字始まりの語、または `#btnShip…`）。**ダイアログの入力欄（`#shipShippedDate`・`#shipShipVia`・`#shipFreight`）は、開くまでは詳細・一覧の `#contents` の DOM に置かない**（開いたときに差し込むか、`#contents` の外に置く）。既存の `OrdTfDetailScreenTests` の照会モードの確かめ（`#contents` の入力欄〔hidden・submit・button の `input` を除く `input`・`select`・`textarea`〕が 0）は変えない。この作り方の幅の狭めは、計画への条件 |
| 表示項目（I01〜I04） | `#shipOrderId`・`#shipCustomerName`・`#shipStatus`・`#shipRequiredDate`（テキスト。日付は `yyyy/MM/dd`、NULL は空） |
| 入力（I05〜I07） | `<input id="shipShippedDate" type="date">`（値は `yyyy-MM-dd`）・`<select id="shipShipVia">`（先頭に `<option value="">` の空白。会社名の昇順。option の value は `ShipperID`）・`<input id="shipFreight">`（**`type="number"` にしない**：送料の不正値〔`abc`〕を入れて違反を確かめるため）。必須の表示名の末尾は「＊」 |
| 項目の直下のエラー | `#shipShippedDateError`・`#shipShipViaError`・`#shipFreightError`（違反が無いときは空。違反のときは class に `text-danger`） |
| 在庫引落の内訳（I08） | `<table id="shipStockList">`。`tbody tr` が明細の 1 行ずつ。行の中：`.ship-product`・`.ship-qty`・`.ship-stock`（テキスト。在庫が NULL・商品マスタに無いは空）。**在庫が足りない行（`Quantity > UnitsInStock`）の `tr` は class に `table-danger`**。出荷済のときは表示しない（`ToBeHiddenAsync`） |
| 共通メッセージ領域 | `#shipMessage`（直下の子要素が 1 行 1 メッセージ。エラーは `text-danger`、情報は `text-info`。領域自身は種類の class を持たない）。ダイアログに留まったときのエラーだけがここに出る（完了メッセージは元画面の `#messageArea`） |
| ボタン | `#shipMain1`（B01。キャプション：未出荷は「出荷確定」、出荷済は「出荷情報を更新」。**常に活性**〔`EV-ORD-401` 手順 6-3。出荷済でも押せる〕）・`#shipMain2`（B02。キャプション「出荷取消」。出荷済のとき活性、未出荷は非活性）・`#shipMain3`〜`#shipMain5`（常に非活性。キャプションなし）。**5 つとも常に見える**。B03 は別に `#btnShipClose`（キャプション「閉じる」。常時活性。メインボタンに含めない）。6 つとも `#shipDialog` の下部。元画面のフッタ（`#footer-buttons`）の `#btnMain1`〜`#btnMain5` は、ダイアログが開いている間も変えない |

### 1.4 一覧・詳細への追加

- 一覧：`#orderList thead th` の 10 番目に「操作」（並べ替えない。`button`・`a`・`input` を持たない）。各行の 10 番目の `td` に `button.btn-ship`。
- 詳細：`#contents` の中に `#btnShip`（`#footer-buttons` の外。`#detailList` より前）。

### 1.5 テストの共通の部品（`OrdTfShipScreenTests` の private。ケース 2 の同名のものを写し、ケース 1 の部品に合わせる）

- `Loc`・`ListRows`（`#orderList tbody tr`）・`ListCell(row, col)`・`RowOf(orderId)`（受注 ID のリンク `td:first-child a:text-is('<id>')` を持つ行）・`StockRows`（`#shipStockList tbody tr`）・`StockRowOf(商品名)`・`Today`（`yyyy/MM/dd`）・`TodayIso`（`yyyy-MM-dd`）・`SelectAsync`・`SetAsync`（`FillAsync` の後に `BlurAsync`）・`ClickAsync`（`Expect(..).ToBeEnabledAsync` の後に押す）・`NumRe(decimal)`（数値の入力欄の値：`12.5` と `12.50` のどちらでもよい）・`ListSearchAsync(customerId)`（`/OrdTf` を開き、`#CustomerID` で選び、`#btnMain1`）・`OpenDetailAsync(orderId)`（`/OrdTf/Detail?id=`）・`OpenRowDialogAsync(orderId)`（その行の `button.btn-ship` を押し、`#shipDialog` が見えるのを待つ）・`OpenFromListAsync(customerId, orderId)`・`OpenFromDetailAsync(orderId)`（`#btnShip` を押し、`#shipDialog` が見えるのを待つ）・`FillShipAsync(date, shipVia, freight)`（null は変えない。**日付は `yyyy-MM-dd`**）・`ExpectDialogClosedAsync`（`#shipDialog` が `ToBeHiddenAsync`）・`ExpectListMessageAsync(orderId, 末尾, 種類)`（`ExpectRowsAsync(Loc("#messageArea"), …Row("受注 ID <id> " + 末尾))`）・`ExpectBeforeAsync(first, second)`（`OrdTfDetailScreenTests` の同名を写す）。
- 文言の定数：`MsgNotFound`・`MsgConflict`・`MsgShort`（「在庫が不足しています：」）・`MsgCancelConfirm`・`MsgBeforeOrder`（「出荷日は受注日以降を指定してください。」）・`MsgNone`（「該当するデータがありません。」）・`MsgMissing`（「商品マスタに無い商品の明細があります。」）。
- **`Es`（E2E の共通の受注）**：顧客 K、配送業者 S0（`mark: 'A'`）・S1（`'B'`）、商品 P1（在庫 10）・P2（在庫 5。`mark: 'A'`・`'B'`）。受注 o：K・受注日 `2198/03/01`・要求納期 `2198/12/31`・未出荷・配送業者 S0・送料 `12.50`・Ship* に値。明細：P1（単価 `10.00`・割引 0・数量 3）、P2（`10.00`・0・数量 2）。小計 `50.00`、合計 `62.50`。`Es 不足`：P2 の在庫が 1（数量 2 に足りない）。`Es 出荷済`：`NewEs(7, 3, 2198/04/05, 7.25)`（出荷日 `2198/04/05`・送料 `7.25`・P1 在庫 7・P2 在庫 3）。
- 「一覧を開く」＝`ListSearchAsync(K)`。「詳細を開く」＝`OpenDetailAsync`。「ダイアログを開く」＝一覧の o の行の `button.btn-ship`、または詳細の `#btnShip` を押し、`#shipDialog` が見えるのを待つ。

## 2. 決定記録の洗い出し（この回に当たるもの・当たらないもの）

`LLD/Decisions/Orders.md`（DEC-ORD-01〜91）・`Common.md`（DEC-CMN-01〜15）を 1 件ずつ見た。**規約を当てるケースで、同じ規約に触れる逆の向きの決定記録**（重なりを「定めない」とした DEC-ORD-44・82 (a)・(c)、検証エラーの文言を「定めない」とした DEC-ORD-30・56、ダイアログの種類を決めた DEC-ORD-33）も洗い出した。

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-CMN-01 | メッセージは仕様の文言そのまま。本文に文言が無いものは期待にしない | 全ケース（0 章） |
| DEC-CMN-02 | 明細が無い受注の小計は 0 | SH-35（確定する 1 件以外の 24 件は明細なし） |
| DEC-CMN-05 | 項目単位の違反は項目の直下だけ | SH-23〜SH-29 |
| DEC-CMN-10 | 同時に当たるメッセージ（検証エラー＋ 0 件の知らせ）を両方出す。**規約「同時に当たるメッセージ」の根拠**。「定めない」と書いた DEC-ORD-44・82 (a)・(c) の重なりも、規約が決める（OrdTfMessages の読み） | SH-36（完了の情報＋ 0 件の知らせ）・SH-37（完了の情報＋警告） |
| DEC-CMN-14 | 入力途中の値で違反が出た後、次の操作の後のその日付欄の値は定めない | 当たる範囲だけ：SH-28 は「送信しないので、入力途中のまま」（規約）を期待にし、**次の操作の後の欄の値は期待にしない**。SH-51 は閉じて開き直すと初期値（`EV-ORD-404` 手順 1。入力内容の破棄） |
| DEC-ORD-01 | 送料が空なら 0 で保存 | B層（`OrdTfShipSave_確定で送料が空なら0`）。E2E は作らない |
| DEC-ORD-04・19・23 | 一覧状態の保持（最後に実行した検索の条件・ページ・保持したページが無くなっていたら最終ページ） | SH-35・SH-48・SH-49 |
| DEC-ORD-16 | 並べ替え列の `aria-sort` | SH-48 |
| DEC-ORD-17 | 0 件の知らせ「該当するデータがありません。」 | SH-36 |
| DEC-ORD-22・35 | 削除・保存の完了は情報 | SH-42・SH-47（削除の完了）。出荷の完了は DEC-ORD-55 |
| DEC-ORD-24・73・75・77 | 商品マスタに無い明細は内訳に出す（「（商品マスタに無い：ID n）」・在庫は空・強調しない・商品名のある明細の後に `ProductID` の昇順）。確定できる | SH-15・SH-37 |
| DEC-ORD-27 | 状況の判定は日付の単位 | B層・SH-07・SH-10・SH-11（状況の文言だけ。時刻の差は B層） |
| DEC-ORD-28 | `ERR-NOTFOUND` で一覧へ戻るときは保持された一覧状態 | SH-17・SH-54・SH-55 |
| DEC-ORD-50 | 一覧のボタンは `ShippedDate` が NULL でない行で「出荷変更」 | SH-02・SH-19・SH-38 |
| DEC-ORD-51 | ダイアログを閉じた後の一覧の再検索は保持された一覧状態（最終ページに詰める） | SH-19・SH-35・SH-48・SH-49 |
| DEC-ORD-52 | `ERR-NOTFOUND` はダイアログを閉じ、保持された一覧状態の一覧へ戻り、エラー | SH-16・SH-17・SH-33・SH-44・SH-54・SH-55 |
| DEC-ORD-53 | `ERR-CONFLICT` はダイアログに留まり最新で再表示 | SH-31・SH-32・SH-43・SH-58 |
| DEC-ORD-54 | 在庫不足はダイアログに留まり入力値を保持 | SH-30 |
| DEC-ORD-55 | 完了メッセージは情報 | SH-19・SH-21・SH-38・SH-41 ほか |
| DEC-ORD-56 | 項目単位の文言は定めない。日付の形式（`yyyy/MM/dd`）・空白だけは B層 | SH-23・SH-24・SH-56（空でない・`text-danger`）。形式・空白は B層（E2E は `type="date"` の値 `yyyy-MM-dd` を P層が `yyyy/MM/dd` に直して B層に渡すので、B層の形式のケースは変わらない） |
| DEC-ORD-57 | 出荷日が受注日より前は出荷日の直下だけ | SH-25 |
| DEC-ORD-58 | 未来の出荷日も受け付ける | B層（`出荷日の上端は通る`）。E2E は 2198 年の出荷日を使い、上端 `9999-12-31` は SH-57 |
| DEC-ORD-59 | 在庫の更新で `Products.RowVersion` も +1 | B層 |
| DEC-ORD-60 | 表示時点の別を使わず DB を正とする | B層。SH-32（他の利用者が先に確定した後の再表示）・SH-58（先に取り消した後の再表示）が画面の側 |
| DEC-ORD-61・62・63 | 複数の不足の区切り・在庫 NULL・受注日 NULL は定めない | 作らない（5 章） |
| DEC-ORD-78 | 出荷済の受注は削除できない（詳細の `#btnMain1` が非活性） | SH-22・SH-42・SH-46・SH-47 |
| DEC-ORD-79 | 出荷ダイアログに商品マスタに無い明細の警告を出すかは定めない | SH-15（`#shipMessage` は期待にしない） |
| DEC-ORD-85 | 確定・取消（Ajax）の送信中の 2 回目を送らない | SH-52・SH-53 |
| DEC-ORD-91 | 確定・取消が成功した後、**詳細から開いたとき**の再読み込みで受注が消えていたら、戻った一覧に `ERR-NOTFOUND` のエラーと完了の情報の 2 行を出す（一覧から開いたときは一覧に留まる） | SH-54（詳細から開く。エラー → 情報の 2 行） |
| DEC-ORD-92 | 編集（登録）の保存が成功した後、受注詳細の表示で受注が消えていたときも、戻った一覧に `ERR-NOTFOUND` のエラーと保存の完了の 2 行を出す | 当たる。ただし編集の保存の流れで、この回の範囲（出荷）の外なのでケースは足さない（次の回の候補）。実装は Detail の ERR-NOTFOUND の分岐が詳細向けの情報行を絞らず移すので満たす |
| DEC-ORD-30・33・43・44・82・83・84・87〜90 | 登録・編集の決定（項目の文言・出荷先の上書きの確認・在庫超過の警告・保存の ERR-CONFLICT の再表示・単価の＊・廃番の選択） | 当たらない（出荷ダイアログに該当する項目・画面が無い）。重なりの「定めない」（DEC-ORD-44・82）は、上の DEC-CMN-10 の行のとおり規約が決める |
| DEC-ORD-02・03・05〜15・18・20・21・25・26・29・31・32・34・36〜42・45〜49・64〜72・74・76・80・81・86 | 一覧の検索・ページ・並べ替えの細部、受注詳細の表示の丸め・住所、編集の保存、帳票、削除の ERR-BIZ など | 当たらない（出荷ダイアログ・その呼び出し元の追加部分に関わらない。DEC-ORD-21 の `PRE-PARAM` は 5 章）。DEC-ORD-49 の考え方（画面の値で業務の検証を外さない）は DEC-ORD-60 として B層で確かめ済み |
| DEC-CMN-03・04・06〜09・11〜13・15 | 送料 NULL の合計・関連チェックの表示先・ERR-DB・ページ番号・一覧の検索の重なり | 当たらない（一覧の検索・ページ移動。出荷日の受注日以前は項目単位〔DEC-ORD-57〕で関連チェックでない）。DEC-CMN-07（ERR-DB）は 5 章 |

## 3. 期待値の変更（既存のケースの期待を変えるもの）

**1 件ある**。受注一覧の E2E `初期表示_一覧とページ情報`（`MVC_Sample.E2ETests\OrdTfScreenTests.cs`。`[Basis("SC-ORD-01-I06")]` ほか）は、`#orderList thead th` が 9 個の見出しだけを期待している。`SC-ORD-01-I06` の 10 列目「操作」（`SC-ORD-01-B04`）が足されるので、**期待の配列の末尾に `"操作"` を足す**（今あるケースの期待を変える変更で、期待値の変更に当たる）。変わったのは仕様ではなく**作る範囲**：前の回のテスト仕様（`test3-testfirst-OrdTf-mvc-tests.md`）は「範囲外の『操作』列は置かない」としていて、この回の範囲の文書 `docs/spec/test3-testfirst-OrdTfShipCase13.md`「作る範囲」が `SC-ORD-01` に `B04` を足す。ケース 2 の OrdTfShip の回で同じ直し（2.3）をした。

- コミットのトレーラー（案）：`Expectation-Change: SC-ORD-01 の 10 列目「操作」（SC-ORD-01-I06・B04。範囲の変更：test3-testfirst-OrdTfShipCase13.md「作る範囲」。前の回の範囲外の記述を置き換える。NorthwindDbSampleSpec@a415b5d）`。突き合わせ役（`opentouryo-expectation-reviewer`）に通す。
- **変えない既存のテスト**（確かめた）：`OrdTfDetailScreenTests` の照会モードの確かめ（`#contents` の入力欄が 0。1.3 のとおり、ダイアログの入力欄を開く前から置かない条件を計画に付ける）。同じクラスの明細一覧の `th`・`td` の確かめ（`#detailList`。`#btnShip` は `#detailList` の外）。`OrdTfScreenTests` の並べ替えの確かめ（`ths.Nth(7)`・`Nth(8)` が button・a・input を持たない。10 番目は `SH-01` が確かめる）。`詳細_メインボタンと編集の活性`（`#btnEdit`・`#btnBack` の確かめ。`#btnShip` は別の要素）。
- 段 2 では、これらが今のまま（足したボタンが無い HEAD で）通ること、足したケースで落ちることを流して確かめる（4 章）。

## 4. 画面の E2E（`MVC_Sample\MVC_Sample.E2ETests\OrdTfShipScreenTests`。新しいクラス）

B層で確かめることは繰り返さない（検証の全項目・在庫の加減算の値の細部・複数の不足の列挙・版数は B層）。画面の表示・活性・遷移（重ねて表示・閉じる・再読み込み）・確認ダイアログ・メッセージの区別・ダイアログに留まるときの入力の扱い・出力のエンコードを確かめる。DB の確認は、画面の操作の結果が DB に届いたか（届いていないか）を見る最小限にする。
**クラスの先頭に `[Basis]` は付けず、メソッドごとに付ける**（根拠の列の ID を `[Basis("<ID>")]` で）。確定・取消の DB の確認は `TestData.GetOrder`・`GetUnitsInStock`。

### 4.1 一覧の B04・詳細の B03（`EV-ORD-108`・`EV-ORD-205`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SH-01 | 一覧_操作列と出荷更新ボタン | SC-ORD-01-I06（列 10）, SC-ORD-01-B04, EV-ORD-108 | K の受注 2 件（a：未出荷で要求納期 `2198/12/31`＝状況「未出荷」、b：未出荷で要求納期 `2001/01/01`＝「納期遅延」） | 一覧を開く | `#orderList thead th` が 10 個で、10 番目が「操作」で `button`・`a`・`input` を持たない。a・b の行の `td` 10 番目の `button.btn-ship` が 1 つずつ、**`type` 属性が `button`**、表示名「出荷更新」、活性 |
| SH-02 | 一覧_出荷済の行は出荷変更 | SC-ORD-01-B04（出荷済の行では表示名を「出荷変更」）, ORD-T2, DEC-ORD-50 | K の受注 2 件（c：出荷日 `2198/03/05`・要求納期 `2198/12/31`＝「出荷済」、d：出荷日 `2198/03/05`・要求納期 `2198/03/01`＝出荷が遅れた「納期遅延」） | 一覧を開く | c・d の行の `td` 10 番目の `button.btn-ship` の表示名が「出荷変更」（d は状況が「納期遅延」でも `ShippedDate` が NULL でないので）。活性 |
| SH-03 | 一覧_出荷更新は行ごとに対象が違う | EV-ORD-108 入力（選択された行の `OrderID`） | K の受注 2 件 a・b（未出荷） | 一覧を開く → b の行の `.btn-ship` | `#shipOrderId` = b の受注 ID（a ではない） |
| SH-04 | 一覧_出荷更新で元画面の上に重ねて表示される | EV-ORD-108 手順 1, F-5（ダイアログは元画面の上に重ねて表示）, 規約：画面共通（ダイアログのメインボタンはダイアログのフッタ部に 5 つ。閉じるはメインボタンに含めない） | `Es` | 一覧を開く（検索し終えたときのパスを覚える）→ ダイアログを開く | `#shipDialog` が見える。URL のパスが、覚えたパス（ダイアログを開く前）と同じまま。`#orderList` が 1 つあり、o の行が見える（元画面が DOM に残る）。元画面のフッタは変わらない：`#btnMain1` の名前が「検索」で活性、`#btnMain2`〜`#btnMain5` が非活性。`#footer-buttons` の中に `#shipMain1`〜`#shipMain5`・`#btnShipClose` が無い。この 6 つは `#shipDialog` の中に 1 つずつあり、`#shipMain1`・`#shipMain2`・`#shipMain3`〜`#shipMain5` は見え、`#shipMain3`〜`#shipMain5` は非活性 |
| SH-05 | 詳細_出荷更新ボタン（TestCase：未出荷／出荷済） | SC-ORD-02-B03（画面上部・常時活性）, EV-ORD-205 | 受注 1 件（未出荷、または出荷日 `2198/04/05`。要求納期 `2198/12/31`） | 詳細を開く | `#contents #btnShip` の名前が「出荷更新」で活性。`#footer-buttons #btnShip` が無い。**`#btnShip` が `#detailList` より前**（文書の順。`ExpectBeforeAsync`）。既存の `#btnEdit`（編集）の活性は出荷日の有無のまま（未出荷＝活性、出荷済＝非活性） |
| SH-06 | 詳細_出荷更新で元画面の上に重ねて表示される | EV-ORD-205 手順 1, F-5, 規約：画面共通 | `Es` | 詳細を開く → ダイアログを開く | `#shipDialog` が見える。URL のパスが `/OrdTf/Detail` のまま。`#orderId` = o と `#detailList` が詳細のまま残る（`#shipOrderId` とは別の要素）。`#btnMain1` の名前が「削除」のまま。`#footer-buttons` の中に `#shipMain1`〜`#shipMain5`・`#btnShipClose` が無く、`#shipDialog` の中に 1 つずつある |

### 4.2 表示（`EV-ORD-401`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SH-07 | 表示_未出荷 | EV-ORD-401 手順 1〜5, SC-ORD-04-I01〜I08・B01〜B03, 規約：画面共通（ダイアログのメインボタン）, 規約：日付の入力 | `Es 不足` | 一覧を開く → ダイアログを開く | `#shipOrderId` = o、`#shipCustomerName` = K の会社名、`#shipStatus` =「未出荷」、`#shipRequiredDate` = `2198/12/31`、`#shipShippedDate` の値 = 今日（`yyyy-MM-dd`）、`#shipShipVia` の選択が S0、`#shipFreight` が数値 12.5（`12.50`・`12.5` どちらでもよい）。`#shipStockList tbody tr` が 2 行：P1（`.ship-qty` = 3・`.ship-stock` = 10・`table-danger` を持たない）、P2（2・1・**`table-danger` を持つ**）。`#shipMain1` の名前が「出荷確定」で活性、`#shipMain2` が非活性、`#shipMain3`〜`#shipMain5` が見えて非活性、`#btnShipClose` が活性。`#shipMessage`・3 つの `…Error` が空 |
| SH-08 | 表示_未出荷で配送業者が未設定なら未選択 | EV-ORD-401 手順 5-2 | 未出荷の受注（ShipVia NULL。明細 1 行） | 一覧を開く → ダイアログを開く | `#shipShipVia` の選択の value が空（先頭の空白） |
| SH-09 | 表示_配送業者の選択肢 | EV-ORD-401 手順 4, 選択肢の構築, SC-ORD-04-I06（会社名の昇順）, 手順 5-2・6-1（未選択を表す空白の選択肢） | 配送業者 s1（`mark: 'Z'`）・s2（`mark: 'A'`）（ID の昇順と会社名の昇順が逆）、受注 1 件 | 一覧を開く → ダイアログを開く | `#shipShipVia` の最初の option が空白（value が空）で、s1・s2 の会社名があり、s2 が s1 より前 |
| SH-10 | 表示_出荷済 | EV-ORD-401 手順 6, SC-ORD-04-I05〜I08・B01・B02 | 受注（出荷日 `2198/04/05`・要求納期 `2198/04/01`＝「納期遅延」・配送業者 S0・送料 `7.25`。明細 1 行） | 一覧を開く → ダイアログを開く | `#shipStatus` =「納期遅延」、`#shipShippedDate` の値 = `2198-04-05`、`#shipShipVia` の選択が S0、`#shipFreight` が数値 7.25。**`#shipStockList` が見えない**。`#shipMain1` の名前が「出荷情報を更新」で活性、`#shipMain2` の名前が「出荷取消」で活性、`#shipMain3`〜`#shipMain5` が非活性 |
| SH-11 | 表示_出荷済で納期内は出荷済 | EV-ORD-401 手順 3, 状況の判定 | 受注（出荷日 `2198/03/05`・要求納期 `2198/12/31`） | 一覧を開く → ダイアログを開く | `#shipStatus` =「出荷済」 |
| SH-12 | 表示_詳細から開いても同じ内容 | EV-ORD-205 手順 1, EV-ORD-401 | `Es 不足` | 詳細を開く → ダイアログを開く | 「SH-07」と同じ：`#shipOrderId`・`#shipStatus`・`#shipShippedDate`（今日。`yyyy-MM-dd`）・`#shipStockList` が 2 行で P2 だけ `table-danger`・`#shipMain1`「出荷確定」・`#shipMain2` 非活性 |
| SH-13 | 表示_必須の印 | 共通仕様 4 節（必須項目は表示名の末尾に「＊」）, SC-ORD-04-I05〜I07 | `Es` | 一覧を開く → ダイアログを開く | `label[for=shipShippedDate]` が「出荷日＊」、`label[for=shipShipVia]` が「配送業者＊」、`label[for=shipFreight]` が「送料」（＊なし） |
| SH-14 | 表示_出荷日の入力欄はdate型 | 規約：日付の入力（cmn-framework.md「画面共通」） | `Es` | 一覧を開く → ダイアログを開く | `#shipShippedDate` の `type` 属性が `date` |
| SH-15 | 表示_商品マスタに無い明細は内訳に出て強調しない | EV-ORD-401 手順 5-4, DEC-ORD-77, DEC-ORD-73, DEC-ORD-75, DEC-ORD-79 | 受注（未出荷。`Es` の形。配送業者 S0・送料 `12.50`）に、P1（在庫 10・数量 3）と消した商品 Za・Zb（数量 5・2。`Za` < `Zb`）の明細。P1・Zb・Za の順に登録（商品を作る順：Za・Zb を先に作り〔ID は名前のある商品より小さく、Za < Zb〕、名前のある商品が複数なら M を A より先に作る。ID の順と名前の順を逆にする。登録の後に Za・Zb を `DeleteProduct`） | 一覧を開く → ダイアログを開く | `#shipStockList tbody tr` が 3 行で P1・Za・Zb の順。Za・Zb の行：`.ship-product` が `（商品マスタに無い：ID n）`、`.ship-qty` = 数量、`.ship-stock` が空、**`table-danger` を持たない**。`#shipMain1` が活性。**`#shipMessage` は期待にしない**（出荷ダイアログに警告を出すかは DEC-ORD-79：定めない） |
| SH-16 | 表示_消された受注は一覧へERR_NOTFOUND_一覧から | EV-ORD-401 手順 1, ERR-NOTFOUND, F-4, DEC-ORD-51, DEC-ORD-52, 規約：同時に当たるメッセージ | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷） | 一覧で K を検索 → 次へ（「2 / 2 ページ」）→ 2 ページ目の先頭の行（i = 5）を確かめた後、テストがその受注を `DeleteOrder` → その行の `.btn-ship`（活性を待ってから押す） | `#shipDialog` が見えない。一覧が再読み込みされ、`#messageArea` が `ExpectRowsAsync` で「対象のデータは存在しません。」のエラー 1 行。保持された一覧状態：`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 24 件」、一覧 4 行 |
| SH-17 | 表示_消された受注は保持した一覧状態の一覧へERR_NOTFOUND_詳細から | EV-ORD-401 手順 1, ERR-NOTFOUND, F-4, DEC-ORD-28, DEC-ORD-52, 規約：同時に当たるメッセージ | K の受注 25 件（上と同じ）。一覧で K を検索 → 次へ → 先頭行の受注 ID のリンクを押す（詳細。`#orderId` = i = 5 の受注。`#btnShip` が活性） | テストがその受注を `DeleteOrder` → `#btnShip` | 一覧が表示される（`#orderList` が見え、`#orderId` は無い）。`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 24 件」、一覧 4 行 |
| SH-18 | 表示_DBの文字列と入力の文字列はエンコードして出す | 対象の仕様 OrdTfShipCase13「画面の出力」（仕様の ID は無い。OrdTfEditCase13 の決定 2 と同じ読み）, QUALITY.md 4 節（Web のセキュリティ） | 配送業者 S（会社名 `<i>Sh</i>&amp;` + 目印）、商品 P1（名前 `<u>P1</u>&amp;` + 目印。在庫 10・数量 3）・P2（名前 `<b>P2</b>` + 目印。在庫 1・数量 2＝不足）。受注（未出荷。配送業者 S。明細 P1・P2）。顧客 K は `NewCustomer(companyName: "<s>K</s>&amp;" + 目印)` で作る。**名前は `NewShipper(name:)`・`NewProduct(name:)` で作り、目印（GUID 8 桁）を付けて他のテストと重ねない** | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipFreight` に `<em>y</em>` → `#shipMain1`（検証エラー）→ `#shipFreight` に `5` → `#shipMain1`（在庫不足） | 開いた直後：`#shipShipVia` の選択された option のテキストが S の会社名の文字そのまま、`.ship-product` のテキストが P1・P2 の名前の文字そのまま（`<u>`・`&amp;` を含む）。`#shipCustomerName` のテキストが K の会社名の文字そのままで、子要素が 0 件。`#shipStockList` の中に `u`・`b` の要素が 0 件、`#shipShipVia` の `option` の中に要素が 0 件。検証エラーの後：`#shipFreightError` が空でなく、その中の `em` が 0 件。`#shipFreight` の値 = `<em>y</em>`（そのままの文字）で、その親の要素の中の `em` が 0 件。在庫不足の後：`ExpectRowsAsync(#shipMessage, ErrorRow("在庫が不足しています：" + P2 の名前の文字そのまま))`（行の textContent の完全一致。タグとして解釈されていれば合わない）、`#shipMessage` の中に `b` が 0 件 |

### 4.3 確定（`EV-ORD-402`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SH-19 | 確定_未出荷から確定して一覧へ戻る | EV-ORD-402 手順 6・8・9, EV-ORD-108 手順 2, OD-T5, DEC-ORD-55, 規約：同時に当たるメッセージ, 規約：日付の入力 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S1、`#shipFreight` に `20` → `#shipMain1` | **確認ダイアログが出ない**（`dialogs` が空）。`#shipDialog` が見えない。一覧が表示され、`#messageArea` が「受注 ID nnn の出荷情報を更新しました。」（nnn = o）の情報 1 行（`text-info`）。o の行：出荷日 = `2198/05/01`、配送業者 = S1 の会社名、合計金額 = `70.00`（小計 50.00 + 送料 20）、状況 =「出荷済」、`.btn-ship` の表示名「出荷変更」。DB：`GetOrder` の ShippedDate = `2198/05/01`・ShipVia = S1・Freight = 20.00・RowVersion = 2、P1 の在庫 = 7、P2 = 3 |
| SH-20 | 確定_成功の後に再読み込みしても二重に確定しない | EV-ORD-402 手順 9, 引き継ぎ（POST の再送） | SH-19 の確定の後 | `page.ReloadAsync` | 一覧が表示される（`#orderList` が見える）。DB：P1 の在庫 = 7・P2 = 3 のまま、o の RowVersion = 2 のまま |
| SH-21 | 確定_詳細から確定すると詳細が最新になる | EV-ORD-402 手順 9, EV-ORD-205 手順 2・EV-ORD-201, 規約：同時に当たるメッセージ | `Es` | 詳細を開く → ダイアログを開く → SH-19 と同じ入力 → `#shipMain1` | `#shipDialog` が見えない。詳細のまま：`#orderId` = o。`#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 1 行。`#shippedDate` = `2198/05/01`、`#shipperName` = S1 の会社名、`#freight` = `20.00`、`#status` =「出荷済」、`#btnEdit` が非活性 |
| SH-22 | 確定_詳細から確定すると削除は非活性になる | EV-ORD-205 手順 2, EV-ORD-203, DEC-ORD-78（出荷済の受注は削除できない） | `Es` | 詳細を開く → ダイアログを開く → SH-19 と同じ入力 → `#shipMain1` | `#shipDialog` が見えない。`#status` =「出荷済」、`#shippedDate` = `2198/05/01`。**`#btnMain1`（削除）が非活性**・`#btnEdit` が非活性。DB に o がある（`CountOrders` = 1） |
| SH-23 | 確定_検証エラーはダイアログに留まり項目の直下に出る | EV-ORD-402 手順 1, ERR-VALIDATION, VAL-REQUIRED・VAL-NUMERIC, DEC-CMN-05 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空、`#shipShipVia` を空白、`#shipFreight` に `-1` → `#shipMain1` | `#shipDialog` が見えたまま。`#shipShippedDateError`・`#shipShipViaError`・`#shipFreightError` がどれも空でなく `text-danger`。`#shipMessage` が空（項目単位は共通メッセージ領域に出さない）。入力値が保持される（`#shipFreight` = `-1`、`#shipShippedDate` が空、`#shipShipVia` の選択が空白）。元画面の `#messageArea` が空。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 5 |
| SH-24 | 確定_送料の不正値（TestCase：`-1`／`abc`） | VAL-NUMERIC, DEC-CMN-05, DEC-ORD-56 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01`（初期値の今日は受注日 `2198/03/01` より前で ORD-T3 の違反になるので、検証の対象を送料だけにするため、受注日以後の日付を入れる）→ `#shipFreight` に各値 → `#shipMain1` | `#shipFreightError` が空でなく `text-danger`。`#shipShippedDateError`・`#shipShipViaError` は空。`#shipDialog` が見えたまま。DB：ShippedDate が NULL |
| SH-25 | 確定_出荷日が受注日より前は出荷日の直下 | VAL-DATE, ORD-T3, DEC-ORD-57 | `Es`（受注日 `2198/03/01`） | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-02-28` → `#shipMain1` | `#shipShippedDateError` が「出荷日は受注日以降を指定してください。」で `text-danger`。`#shipMessage` が空。`#shipDialog` が見えたまま。DB：ShippedDate が NULL・P1 = 10 |
| SH-26 | 確定_検証エラーの後に直せば確定できる | EV-ORD-402 手順 1（入力値を保持して留まる）・6, 規約：同時に当たるメッセージ | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空にして `#shipMain1`（エラー）→ `#shipShippedDate` に `2198-05-01` → `#shipMain1` | 1 回目は `#shipShippedDateError` が空でなく、ダイアログに留まる。2 回目で `#shipDialog` が見えなくなり、一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 1 行。DB：ShippedDate = `2198/05/01`・P1 = 7 |
| SH-27 | 確定_直した項目のエラーは消える | ERR-VALIDATION, 共通仕様 4 節（項目単位のエラーは該当入力項目の直下）, DEC-CMN-05（違反の無い項目には出ない） | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空、`#shipFreight` に `-1` → `#shipMain1`（2 つのエラー）→ `#shipShippedDate` に `2198-05-01`（`#shipFreight` は `-1` のまま）→ `#shipMain1` → `#shipFreight` に `20` → `#shipMain1` | 1 回目：`#shipShippedDateError`・`#shipFreightError` がどちらも空でなく `text-danger`、`#shipShipViaError` は空。2 回目：**`#shipShippedDateError` が空**、`#shipFreightError` が空でなく `text-danger`、ダイアログに留まる（DB：ShippedDate が NULL）。3 回目：`#shipDialog` が見えなくなり、一覧の `#messageArea` が完了の情報 1 行。DB：ShippedDate = `2198/05/01`・Freight = 20.00 |
| SH-28 | 確定_出荷日の入力途中は形式の違反として扱い確定しない | 規約：日付の入力（未入力として扱わない・入力途中の値は画面の script が送信を止める）, VAL-DATE, DEC-CMN-05, DEC-ORD-56, DEC-CMN-14（次の操作の後の欄の値は期待にしない） | `Es` | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync(page, "#shipShippedDate")`（入力途中の値）→ `DateInput.RecordPosts` を始める → `#shipMain1` | `#shipDialog` が見えたまま。`#shipShippedDateError` が空でなく `text-danger`。`#shipShipViaError`・`#shipFreightError` は空。`#shipMessage` が空。**操作の後も `#shipShippedDate` の `validity.badInput` が true のまま**。**確定の POST が 0 件**（`DateInput.ExpectNoPostAsync`。NetworkIdle を待つ。出荷日は必須で、空として送られても必須エラーが出て DB も変わらないため、DB・エラー表示だけでは「未入力として扱う」実装と区別できない。送信を止めたことを直に確かめる）。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 5 |
| SH-29 | 確定_入力途中で止めた後に直せば確定できる | 規約：画面共通（止めたときは送信の処理を呼ばない。呼ぶと送信済みの印と処理中ダイアログが残り、以後の送信もできない）, `references/submit-guard.md` の 1・2, EV-ORD-402 手順 6・8 | `Es` | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync` → `#shipMain1`（止まる）→ `SubmitGuard.ExpectNoProgressDialogAsync`（処理中ダイアログの 2000 ms を過ぎるまで固定で 1 回だけ待ち、`#AjaxProgressDialog`・`.dialog-mask` が 0 件）→ `#shipShippedDate` に `2198-05-01` → `#shipMain1` | 止めたとき：`#shipShippedDateError` が空でなく、ダイアログに留まる。**処理中ダイアログ・マスクが無い**（Ajax で送信の処理を呼ばない作りでも、呼ぶ作りで止めたときに呼ばない作りでも通る。呼んだままなら残って落ちる）。直した後：`#shipDialog` が見えなくなり、一覧の `#messageArea` が完了の情報 1 行（送信できた。送信済みの印が残っていない）。DB：ShippedDate = `2198/05/01`・P1 = 7 |
| SH-30 | 確定_在庫不足はダイアログに留まりエラーを出す | EV-ORD-402 手順 4-2, PRD-T5, ERR-BIZ, DEC-ORD-54, 規約：同時に当たるメッセージ | `Es 不足`（P2 の在庫 1・数量 2） | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01` → `#shipMain1` →（テストが P2 の在庫を 5 にする `SetUnitsInStock`）→ もう一度 `#shipMain1` | 1 回目：`#shipDialog` が見えたまま。`ExpectRowsAsync(#shipMessage, ErrorRow("在庫が不足しています：" + P2 の商品名))`。`#shipStockList` が見える。`#shipShippedDate` の値 = `2198-05-01`（入力が保持される）。元画面の `#messageArea` が空。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 1。2 回目：`#shipDialog` が見えなくなり、一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」。DB：P1 = 7・P2 = 3 |
| SH-31 | 確定_競合は最新を再表示する | EV-ORD-402 手順 3, ERR-CONFLICT, 共通仕様 7 節（最新データを再表示）, DEC-ORD-53, 規約：同時に当たるメッセージ | `Es` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `#shipShippedDate` に `2198-05-01`、`#shipFreight` に `20` → `#shipMain1` → 再表示された `#shipShippedDate` に `2198-05-01` を入れ直し（初期値の今日のままにしない。**先に検証が走る**ので、日付を入れずに押す手順にしない）→ `#shipMain1` | 1 回目：`#shipDialog` が見えたまま。`ExpectRowsAsync(#shipMessage, ErrorRow(MsgConflict))`。`#shipFreight` が数値 99（最新）、`#shipShippedDate` の値 = 今日（入力した `2198-05-01` を捨てる）。DB：ShippedDate が NULL・Freight = 99.00・RowVersion = 2・P1 = 10。2 回目：`#shipDialog` が見えなくなり、一覧の `#messageArea` が完了の情報 1 行。DB：ShippedDate = `2198/05/01`・RowVersion = 3・P1 = 7 |
| SH-32 | 確定_他の利用者が先に出荷確定したら出荷済として再表示する | EV-ORD-402 手順 3, ERR-CONFLICT, DEC-ORD-53, DEC-ORD-60, OD-T5（在庫を二重に引かない） | `Es` | 一覧を開く → ダイアログを開く →（テストが `ShipOrder`：出荷日が今日になり RowVersion 2）→ `#shipShippedDate` に `2198-05-01` を入れる（検証が先に走る）→ `#shipMain1` | `#shipDialog` が見えたまま。`ExpectRowsAsync(#shipMessage, ErrorRow(MsgConflict))`。`#shipStatus` =「出荷済」、`#shipMain1` の名前が「出荷情報を更新」、`#shipMain2` が活性、`#shipStockList` が見えない。DB：P1 = 10・P2 = 5（引いていない）・RowVersion = 2 |
| SH-33 | 確定_消されていたら一覧へERR_NOTFOUND | EV-ORD-402 手順 3, ERR-NOTFOUND, F-4, DEC-ORD-51, DEC-ORD-52, 規約：同時に当たるメッセージ | `Es` と、同じ K の受注 o2（未出荷。`Es` の形。明細なし） | 一覧を開く → ダイアログを開く →（テストが `DeleteOrder`：o）→ `#shipShippedDate` に `2198-05-01` を入れる（検証が先に走る。受注が消されたときの出荷日の検証は仕様で決まらないので、検証を通る入力にする）→ `#shipMain1` | `#shipDialog` が見えなくなる。一覧が表示され、`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。`#CustomerID` = K、`#totalCount` =「全 1 件」、o の行が無く o2 の行がある。DB：P1 = 10・P2 = 5 |
| SH-34 | 確定_出荷済の情報を更新する | EV-ORD-402 手順 5・6, SC-ORD-04-B01（出荷済は「出荷情報を更新」） | `Es 出荷済`（受注日 `2198/03/01`・出荷日 `2198/04/05`・配送業者 S0・送料 `7.25`。P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く（`#shipMain1` の名前が「出荷情報を更新」）→ `#shipShippedDate` に `2198-04-10`、`#shipShipVia` で S1、`#shipFreight` に `30` → `#shipMain1` | `#shipDialog` が見えなくなり、一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 1 行。DB：ShippedDate = `2198/04/10`・ShipVia = S1・Freight = 30.00・RowVersion = 2。**P1 = 7・P2 = 3 のまま** |
| SH-35 | 確定_一覧状態を保って一覧へ戻る | EV-ORD-108 手順 2, F-5, DEC-ORD-51, DEC-ORD-04（保持する条件）・19・23, DEC-CMN-02 | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷。確定する 1 件〔i = 5〕だけ明細 1 行〔テストが作った商品 P・在庫 10・数量 1。在庫が足りる〕。ほかの 24 件は明細なしで、表示されるだけ）、配送業者 S0 | 一覧で K を検索 → 次へ（「2 / 2 ページ」）→ 2 ページ目の i = 5 の行のダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S0 を選ぶ → `#shipMain1` | 一覧が表示され、`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 25 件」、一覧 5 行。確定した受注の行の出荷日 = `2198/05/01`。DB：P の在庫 = 9（10 − 1） |
| SH-36 | 確定_一覧から確定すると完了と0件の知らせが両方出る | 規約：同時に当たるメッセージ, DEC-CMN-10, DEC-ORD-55, DEC-ORD-51, EV-ORD-101 手順 7, DEC-ORD-17 | `Es` | `ListSearchAsync(K)` → `#ShippedStatus` で「未出荷」→ `#btnMain1`（1 行）→ o のダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S1、`#shipFreight` に `20` → `#shipMain1` | 未出荷の絞り込みのまま再検索されて 0 件（o は出荷済になった）：`#shipDialog` が見えない。`#ShippedStatus` =「未出荷」。`ExpectRowsAsync(#messageArea, InfoRow("受注 ID nnn の出荷情報を更新しました。"), InfoRow(MsgNone))`（2 行。順は問わない）。`#totalCount` =「全 0 件」。DB：ShippedDate が NULL でない |
| SH-37 | 確定_詳細から確定すると完了の情報と商品マスタに無い明細の警告が両方出る | 規約：同時に当たるメッセージ, DEC-ORD-55, EV-ORD-402, EV-ORD-205 手順 2, DEC-ORD-77, DEC-ORD-73, DEC-ORD-82 (a)（定めない。規約が決める） | `Es` ＋ 消した商品 Z の明細（単価 `100.00`・数量 1。`DeleteProduct` で Z を消す） | 詳細を開く → ダイアログを開く → `#shipShippedDate` に `2198-05-01`、`#shipShipVia` で S1、`#shipFreight` に `20` → `#shipMain1` | `#shipDialog` が見えなくなり、詳細のまま `#status` =「出荷済」。`ExpectRowsAsync(#messageArea, WarningRow(MsgMissing), InfoRow("受注 ID nnn の出荷情報を更新しました。"))`（**警告が先、続いて情報**） |
| SH-56 | 確定_出荷日の5桁の年は形式の違反として扱い確定しない | 規約：画面共通（日付の入力）, VAL-DATE, DEC-ORD-56 ①, DEC-CMN-05 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` に 5 桁の年（`FillAsync("#shipShippedDate", "12345-01-02")`。受け付けなければ値を直接入れて `input`・`change` を送る。OrdTfEditScreenTests の `C-75` と同じ。`value` が `yyyy-MM-dd` に合わないことを前提にする）→ `#shipMain1` →（`SubmitGuard.ExpectNoProgressDialogAsync`） | `#shipDialog` が見えたまま。`#shipShippedDateError` が空でなく `text-danger`。`#shipMessage` が空。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 5。待った後に `#AjaxProgressDialog`・`.dialog-mask` が 0 件。**Playwright で作れない場合は作らず、5 章に理由を書く**（段 2 で確かめる） |
| SH-57 | 確定_出荷日の上端9999-12-31は通る | VAL-DATE, DEC-ORD-58（未来の出荷日も受け付ける。型の上端）, DEC-ORD-56 ①, 規約：日付の入力（`yyyy-MM-dd` → `yyyy/MM/dd` の置き換えはこの回の P層の処理で、B層のテストは通らない） | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` に `9999-12-31` → `#shipMain1` | `#shipDialog` が見えなくなり、一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 1 行。DB：ShippedDate = `9999/12/31`・RowVersion = 2・P1 = 7・P2 = 3 |

### 4.4 取消（`EV-ORD-403`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SH-38 | 取消_確認して承認すると未出荷に戻る | EV-ORD-403 手順 1・5〜9, OD-T5, DEC-ORD-55, 規約：同時に当たるメッセージ | `Es 出荷済`（出荷日 `2198/04/05`・要求納期 `2198/12/31`・配送業者 S0・送料 `7.25`。P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く → `#shipMain2`（確認は承認） | 確認ダイアログが 1 回（`dialogs` が `MsgCancelConfirm` だけ）。`#shipDialog` が見えなくなり、一覧の `#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行。o の行：出荷日が空、配送業者 = S0 の会社名（変えない）、状況 =「未出荷」、`.btn-ship` の表示名「出荷更新」。DB：ShippedDate が NULL・ShipVia = S0・Freight = 7.25・RowVersion = 2、P1 = 10・P2 = 5 |
| SH-39 | 取消_確認を取り消すと何もしない | EV-ORD-403 手順 1（取り消された場合は何もしない） | `Es 出荷済` | `acceptDialog = false` → 一覧を開く → ダイアログを開く → `#shipMain2` | 確認ダイアログが 1 回（`MsgCancelConfirm`）。`#shipDialog` が見えたまま。`#shipMessage`・元画面の `#messageArea` が空。DB：ShippedDate = `2198/04/05`・RowVersion = 1・P1 = 7・P2 = 3 のまま |
| SH-40 | 取消_成功の後に再読み込みしても二重に戻さない | EV-ORD-403 手順 9, 引き継ぎ（POST の再送） | SH-38 の承認の後 | `page.ReloadAsync` | 一覧が表示される。DB：P1 = 10・P2 = 5 のまま（13・7 ではない）、RowVersion = 2 |
| SH-41 | 取消_詳細から取り消すと詳細が最新になる | EV-ORD-403 手順 9, EV-ORD-205 手順 2・EV-ORD-201, 規約：同時に当たるメッセージ | `Es 出荷済` | 詳細を開く → ダイアログを開く → `#shipMain2` → 承認 | `#shipDialog` が見えなくなる。詳細のまま：`#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行。`#shippedDate` が空、`#status` =「未出荷」、`#btnEdit` が活性 |
| SH-42 | 取消_詳細から取り消した後の削除は競合しない | EV-ORD-403 手順 9, EV-ORD-205 手順 2（保持していた `RowVersion` も更新される）, EV-ORD-203 手順 4, DEC-ORD-78（出荷を取り消してから削除する）, DEC-ORD-22 | `Es 出荷済` | 詳細を開く（`#btnMain1` が非活性）→ ダイアログを開く → `#shipMain2` → 承認 →（取消の後）`#btnMain1`（削除）→ 承認 | 取消の後：詳細のまま、`#status` =「未出荷」、`#btnMain1` が活性。削除の後：一覧が表示され、`#messageArea` が「受注 ID nnn を削除しました。」の情報 1 行（`ERR-CONFLICT` にならない）。DB に o が無い |
| SH-43 | 取消_競合は最新を再表示する | EV-ORD-403 手順 3, ERR-CONFLICT, DEC-ORD-53, 規約：同時に当たるメッセージ | `Es 出荷済` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `#shipMain2` → 承認 | `#shipDialog` が見えたまま。`ExpectRowsAsync(#shipMessage, ErrorRow(MsgConflict))`。`#shipFreight` が数値 99、`#shipMain2` が活性（出荷済のまま）。DB：ShippedDate = `2198/04/05` のまま・P1 = 7・P2 = 3（戻していない）・RowVersion = 2 |
| SH-44 | 取消_消されていたら一覧へERR_NOTFOUND | EV-ORD-403 手順 3, ERR-NOTFOUND, DEC-ORD-51, DEC-ORD-52, 規約：同時に当たるメッセージ | 出荷済の受注 o・o2（K。`Es 出荷済` の形） | 一覧を開く → o のダイアログを開く →（テストが `DeleteOrder`：o）→ `#shipMain2` → 承認 | `#shipDialog` が見えなくなる。一覧が表示され、`#messageArea` が「対象のデータは存在しません。」のエラー 1 行。`#CustomerID` = K、`#totalCount` =「全 1 件」、o2 の行がある |
| SH-58 | 確定・取消_他の利用者が先に出荷を取り消したら未出荷として再表示し在庫を二重に動かさない（TestCase：`確定`／`取消`） | EV-ORD-402 手順 3・EV-ORD-403 手順 3, ERR-CONFLICT, DEC-ORD-53（最新で再表示）, DEC-ORD-60（DB を正とする）, OD-T5 | `Es 出荷済`（P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く（出荷済のモード）→ **テストが `TestData.UnshipOrder(o)`**（他の利用者の出荷取消を模す：ShippedDate = NULL・RowVersion + 1・明細の数量だけ在庫を戻す → P1 = 10・P2 = 5）→ `確定`：`#shipMain1`／`取消`：`#shipMain2` → 承認 | `#shipDialog` が見えたまま。`ExpectRowsAsync(#shipMessage, ErrorRow(MsgConflict))`。**未出荷のモードで再表示**：`#shipStatus` =「未出荷」、`#shipMain1` の名前が「出荷確定」、`#shipMain2` が非活性、`#shipStockList` が見えて 2 行（P1・P2）。DB：ShippedDate が NULL・RowVersion = 2・**P1 = 10・P2 = 5 のまま**（`確定` で引いていない・`取消` で二重に戻していない。13・7 でも 7・3 でもない） |
| SH-59 | 取消_出荷日が入力途中でも確認して取り消せる | 規約：画面共通（日付の入力。決定のレポートの決定 1 で、取消は止める送信に当たらないと読んだ）, EV-ORD-403 手順 1・5〜9, OD-T5, DEC-ORD-55 | `Es 出荷済`（P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync(page, "#shipShippedDate")`（入力途中の値）→ `#shipMain2` → 承認 | 確認ダイアログが 1 回（`dialogs` が `MsgCancelConfirm` だけ。入力途中でも止められない）。`#shipDialog` が見えなくなり、一覧の `#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行。DB：ShippedDate が NULL・RowVersion = 2・P1 = 10・P2 = 5 |

### 4.5 閉じる（`EV-ORD-404`）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SH-45 | 閉じる_一覧は変更がなくても再読み込みする | EV-ORD-404 手順 1・2, F-5, EV-ORD-108 手順 2 | `Es`（合計金額 `62.50`） | 一覧を開く → ダイアログを開く（o の行の合計金額 `62.50` を確かめる）→（テストが `BumpOrder`：送料 99）→ `#btnShipClose` | `#shipDialog` が見えなくなる。o の行の合計金額 = `149.00`（小計 50.00 + 99。再読み込みされた）。`#messageArea` が空。**確認ダイアログが出ない**（`dialogs` が空）。DB：ShippedDate が NULL・RowVersion = 2（`BumpOrder` の値のまま。閉じるで更新しない）・P1 = 10 |
| SH-46 | 閉じる_詳細は再読み込みする | EV-ORD-404 手順 2, EV-ORD-205 手順 2・EV-ORD-201, DEC-ORD-78 | `Es` | 詳細を開く → ダイアログを開く →（テストが `ShipOrder`）→ `#btnShipClose` | `#shipDialog` が見えなくなる。詳細のまま：`#shippedDate` = 今日（`yyyy/MM/dd`）、`#status` が「未出荷」でない、`#btnEdit` が非活性。`#messageArea` が空。**`#btnMain1`（削除）が非活性**（出荷済は削除できない）。DB に o がある |
| SH-47 | 閉じる_詳細の再読み込みの後の削除は競合しない | EV-ORD-404 手順 2, EV-ORD-205 手順 2・EV-ORD-201, EV-ORD-203 手順 4, DEC-ORD-22 | `Es`（未出荷） | 詳細を開く → ダイアログを開く →（テストが `BumpOrder`：送料 `99.00`）→ `#btnShipClose` → `#btnMain1`（削除）→ 承認 | 閉じた後：`#freight` = `99.00`（再読み込みされた）・`#btnMain1` が活性。削除の後：一覧が表示され、`#messageArea` が「受注 ID nnn を削除しました。」の情報 1 行（保持していた `RowVersion` も最新になっているので `ERR-CONFLICT` にならない）。DB に o が無い |
| SH-48 | 閉じる_一覧の条件・ページ・並べ替えを保って再読み込みする | EV-ORD-404 手順 2, F-5, 共通の処理「一覧状態の保持」, DEC-ORD-51, DEC-ORD-16 | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷） | 一覧で K を検索 → `#sortOrderID` を押す → 次へ（「2 / 2 ページ」）→ このときの一覧 5 行の受注 ID の並びと、先頭の列見出しの `aria-sort` を覚える → 2 ページ目の 1 件のダイアログを開く → `#btnShipClose` | `#shipDialog` が見えなくなる。`#CustomerID` = K、`#pageInfo` =「2 / 2 ページ」、`#totalCount` =「全 25 件」。一覧 5 行の受注 ID の並びと並べ替え列の `aria-sort` が、覚えた値と同じ |
| SH-49 | 閉じる_出荷状況で絞った一覧は同じ条件で再検索する | EV-ORD-108 手順 2（同じ条件で再検索）, EV-ORD-404 手順 2, DEC-ORD-51 | K の受注 3 件 a・b・c（未出荷） | 一覧で K・出荷状況「未出荷」を検索（3 行）→ a のダイアログを開く →（テストが `ShipOrder`：a）→ `#btnShipClose` | 一覧が 2 行（b・c）。`#totalCount` =「全 2 件」。a の行が無い |
| SH-50 | 閉じる_入力は破棄され開き直すと初期値 | EV-ORD-404 手順 1（入力内容を破棄）, EV-ORD-401 手順 5（初期化）, SC-ORD-04-I05〜I07 | `Es` | 一覧を開く → ダイアログを開く → `#shipShippedDate` を空、`#shipFreight` に `-1` → `#shipMain1`（エラー）→ `#shipShippedDate` に `2198-05-01`、`#shipFreight` に `99` → `#btnShipClose` → もう一度ダイアログを開く | DB：ShippedDate が NULL・Freight = 12.50・RowVersion = 1・P1 = 10。開き直した `#shipShippedDate` の値 = 今日（`yyyy-MM-dd`）、`#shipFreight` が数値 12.5。**3 つの `…Error`・`#shipMessage` が空**（前のエラーが残らない） |
| SH-51 | 閉じる_日付が入力途中でも確認なしで閉じて入力を捨てる | EV-ORD-404 手順 1・2（入力内容を破棄してダイアログを閉じる。検証内容なし）, 規約：日付の入力（入力を捨てる操作は止めない）, DEC-CMN-14 | `Es` | 一覧を開く → ダイアログを開く → `DateInput.TypePartialAsync(page, "#shipShippedDate")` →（テストが `BumpOrder`：送料 99）→ `#btnShipClose` → もう一度ダイアログを開く | **確認ダイアログが出ない**（`dialogs` が空）。`#shipDialog` が見えなくなる（閉じるが止められない）。**o の行の合計金額 = `149.00`（再読み込みされた）**。`#messageArea` が空。DB：ShippedDate が NULL・RowVersion = 2。開き直した後：`#shipShippedDate` の値 = 今日（`yyyy-MM-dd`）で `validity.badInput` が false、`#shipShippedDateError` が空 |

### 4.6 二重送信（`DEC-ORD-85`）と、古い完了メッセージ

**二重送信**：確定・取消は Ajax に固定した（1.2）ので、当たるのは DEC-ORD-85 だけ（フォームの送信の `Fx_OnSubmit` は当たらない）。期待は DEC-ORD-85 の範囲だけ（送信が 1 件・在庫と出荷日が 1 回分だけ変わる・1 回目の結果だけが見える）。**ボタンの無効化・送信中の印・処理中ダイアログ・2 回目の押下で確認が出るかは見ない**（実装に任せる）。`HoldAndCountPostsAsync(page, SubmitGuard.HoldMs)` は、ダイアログを開いた**後**に呼ぶ（開くのは GET で、数えるのは POST だけ）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SH-52 | 出荷_確定の送信中の2回目の押下は送らない | DEC-ORD-85, EV-ORD-402, OD-T5, スキル opentouryo-layer-p-mvc（Ajax は送信中の印で 2 回目を送らない） | `Es` | 一覧を開く → ダイアログを開く → `FillShipAsync("2198-05-01", S1, "20")` → `HoldAndCountPostsAsync(3500)` → `#shipMain1` を `ClickTwiceWhileSendingAsync` で 2 回押す（1 回目の応答は待たない。確定では確認ダイアログは出ない） | 応答が届くと、`#shipDialog` が見えなくなり（待ちの上限 10 秒）、一覧の `#messageArea` が「受注 ID nnn の出荷情報を更新しました。」の情報 **1 行だけ**（`ERR-CONFLICT` の行が無い）。**route を通った POST の件数 = 1**。DB：ShippedDate = `2198/05/01`・RowVersion = 2・P1 = 7・P2 = 3 |
| SH-53 | 出荷_取消の送信中の2回目の押下は送らない | DEC-ORD-85, EV-ORD-403, OD-T5 | `Es 出荷済` | 一覧を開く → ダイアログを開く → `HoldAndCountPostsAsync(3500)` → `#shipMain2` を `ClickTwiceWhileSendingAsync` で 2 回押す（確認ダイアログは既存の `page.Dialog` のハンドラが承認する。**確認が出る回数は期待にしない**：2 回目の押下で再び出うる） | 応答が届くと、`#shipDialog` が見えなくなり、一覧の `#messageArea` が「受注 ID nnn の出荷を取り消しました。」の情報 1 行だけ。**POST の件数 = 1**。DB：ShippedDate が NULL・RowVersion = 2・P1 = 10・P2 = 5 |

**古い完了メッセージが次の画面に残らない**：ケース 1 は完了メッセージを `TempData` で次の GET へ運ぶので、「運んだ後、取り出す前に、別の画面へ戻す（リダイレクトする）分岐」があると、古いメッセージが次に開いた画面に出る（17 回目の `MC-2` と同じ型。詳細の読み込み〔`ERR-NOTFOUND`〕は、メッセージを取り出す前に一覧へ戻る作りになりうる）。**画面の結果だけで確かめる**（仕組みは固定しない）。

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SH-54 | 確定・取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない（TestCase：`確定`／`取消`） | EV-ORD-402 手順 9・EV-ORD-403 手順 9（呼び出し元を再読み込みする）, EV-ORD-205 手順 2, EV-ORD-201（`ERR-NOTFOUND`）, F-4, DEC-ORD-28, DEC-ORD-52, DEC-ORD-91, 規約：画面共通（同時に当たるメッセージ。当たらないメッセージは出さない） | `確定`：`Es` と、同じ K の受注 o2（未出荷。`Es` の形。明細なし）。`取消`：`Es 出荷済` の o と、同じ K の o2（出荷済。同じ形） | 一覧で K を検索 → o の受注 ID のリンクを押す（詳細。`#orderId` = o）→ ダイアログを開く → `確定`：`FillShipAsync("2198-05-01", S1, "20")`／`取消`：入力なし → **`page.RouteAsync("**/*", …)` で、メソッドが POST の最初の 1 回だけを捕まえる**：ハンドラの中で `var r = await route.FetchAsync(new RouteFetchOptions { MaxRedirects = 0 });`（サーバに確定・取消をコミットさせる）→ `TestData.DeleteOrder(o)` → `await route.FulfillAsync(new RouteFulfillOptions { Response = r });`（成功の応答を返す。URL・Ajax か 302 かに依らず、再読み込みの GET より前に受注が消える）。2 回目以降は `route.ContinueAsync`。→ `#shipMain1`（`確定`）／`#shipMain2` を押して承認（`取消`）→ 一覧が表示されたら、o2 の行の受注 ID のリンクを押す → 詳細が表示されたら `#btnBack` | 確定・取消は成功した（DB：`確定`＝P1 = 7・P2 = 3、`取消`＝P1 = 10・P2 = 5）。**`#shipDialog` が見えなくなり、一覧が表示される**（`#orderList` が見え `#orderId` は無い。再読み込みで受注が無いので `ERR-NOTFOUND`）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound), InfoRow(完了の文言))` の 2 行（エラー → 情報。`確定`は「受注 ID nnn の出荷情報を更新しました。」、`取消`は「受注 ID nnn の出荷を取り消しました。」）。`#CustomerID` = K（保持された一覧状態）。**o2 の詳細（`#orderId` = o2）の `#messageArea` が空**（`ExpectNoRowsAsync`。o の完了メッセージが残らない）。`#btnBack` の後の一覧の `#messageArea` も空（`ExpectNoRowsAsync`） |
| SH-55 | 閉じる_詳細の再読み込みで受注が消されていたら一覧へERR_NOTFOUND | EV-ORD-404 手順 2, EV-ORD-205 手順 2, EV-ORD-201（`ERR-NOTFOUND`）, F-4, DEC-ORD-28, 規約：同時に当たるメッセージ | `Es` と、同じ K の受注 o2（未出荷。明細なし） | 一覧で K を検索 → o のリンクを押す（詳細）→ ダイアログを開く →（テストが `DeleteOrder`：o）→ `#btnShipClose` | `#shipDialog` が見えなくなる。一覧が表示される（`#orderList` が見え `#orderId` は無い）。`ExpectRowsAsync(#messageArea, ErrorRow(MsgNotFound))`（1 行。閉じるは更新しないので、ほかのメッセージは出ない）。`#CustomerID` = K、`#totalCount` =「全 1 件」、o の行が無く o2 の行がある |

- 追加：**E2E 59 メソッド**（表の SH-01〜SH-59。SH-05・SH-24・SH-54・SH-58 は TestCase で、実行数は 59 より多い。段 2 の報告で実数を書く）。**既存のケースの変更は 3 章の 1 か所**。
- **すべて作る**（6 章の決定は 2 件とも答えが出たので、保留のケースは無い）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| B層（検証の全項目・在庫の加減算・版数・DB の状態と表示時点の別の食い違い・不足の列挙など） | 作成済みの B層のテスト（`OrdTfBusinessTests`。net10.0・net48 で全件合格）。この回は B層を変えない。画面の側の確かめだけを E2E に置いた |
| `ERR-DB`・`PRE-DB`・システム エラー | `DEC-CMN-07`：定めない |
| 項目単位の検証の文言・数値の上限と桁・出荷日が `1753/01/01` より前・取消の加算で在庫が `smallint` を超える | DEC-ORD-56（定めない）。「空でない」「`text-danger`」だけ確かめる（SH-23・SH-24） |
| 在庫が NULL の商品の確定・取消・受注日が NULL の受注の確定・不足の商品名を列挙するときの区切りと並び | DEC-ORD-62・63・61（定めない） |
| 未出荷の受注の取消（`ERR-BIZ`）の E2E | `B02` は未出荷で非活性で、画面の操作からは起こらない。B層 `OrdTfShipCancel_未出荷の受注はERR-BIZ` で確かめる |
| 確定の更新件数が 0 件（`EV-ORD-402` 手順 6 の分岐） | 手順 3 で行を取得した後は、順次の呼び出しでは起こらない。同時に更新する 2 つの要求は再現が不安定。B層の同じ行バージョンの 2 回目の呼び出しで、分岐の結果（競合・在庫を二重に引かない）を確かめる |
| 呼び出し元（画面 ID）・受注 ID が無い・不正（`PRE-PARAM`） | 本文に扱いが無い。`DEC-ORD-21` と同じ（定めない） |
| ダイアログを背景のクリック・Esc・ブラウザの戻る・メニューなどで閉じる／離れる | 仕様の経路は B03（`EV-ORD-404`）だけで、ほかの経路の振る舞いは本文に無い。**計画で、閉じる経路を B03 だけにする**（背景のクリック・Esc の無効化）ことを条件にし、テストは固定しない |
| ※ SH-56（5桁の年）が Playwright で作れない場合 | 段 2 で確かめ、作れなければここに理由を書く（今は「作る」） |
| 配送管理の出荷追跡画面（`SC-SHP-04`）から | 対象の仕様の範囲外 |
| 確定・取消の CSRF 対策、分離レベル、在庫の更新が `UnitsInStock ± Quantity` の SQL の加減算か | 仕様に無い（`QUALITY.md` 4 節のレビューの観点）／境界から観測できない。B層は作成済みで、この回は変えない |
| 一覧の行ごとのボタンの Tab 移動・フォーカス | 仕様に無い |

## 6. 仕様の決定（人に上げる。**答えが出るまで該当ケースを作らない**）

本文（`EV-ORD-108`・`205`・`401`〜`404`、`SC-ORD-04`、`HLD/Common.md`、`TableSchema`）と決定記録（`DEC-CMN-01`〜`15`・`DEC-ORD-01`〜`90`）、規約（`cmn-framework.md`「画面共通」）を合わせて読み、**どれにも決まりが無く、期待が変わるもの**を上げた。ケース 2 の 3 回目の決定（決定 1〜15。決めた者：代行）は、決定記録の DEC-ORD-50〜63 か規約に入っているので、このケースでは同じ読みを使い、決めなおさない（1.1 のとおり）。

| # | 仕様の ID | 問い | 選択肢（間引かない） | 推奨と理由 | 影響するケース | 答え |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 規約「画面共通」（日付の入力。入力途中の値は画面の script が、値を反映・保存する送信を止め、入力を捨てる送信は止めない）、`EV-ORD-403`（出荷の取消。入力は受注 ID と保持された `RowVersion` だけ）、`SC-ORD-04-B02` | 出荷日（`#shipShippedDate`）が入力途中（`validity.badInput`。ブラウザは空として送る）のまま、出荷取消（B02）を押したとき、どうなるか。取消は出荷日を送らない（`EV-ORD-403` の入力に出荷日が無い）。ただし規約が分けた「値を反映・保存する送信」と「入力を捨てる送信」のどちらにも、取消は文字どおりには当たらない | 1. 止めない：確認 → 取消が実行される（出荷日の入力は取消に使わない）。入力途中の欄はそのまま残る ／ 2. 止める：出荷日の直下に形式の違反を出し、確認も出さない（入力途中の欄がある間は、ダイアログの送信をすべて止める） ／ 3. 定めない（実装に任せ、テストの期待にしない。ケースを作らない） | 3。1 は「取消は入力を使わない」という規約の文字どおりの読みで自然だが、規約の本文は 2 つの分類（反映・保存／捨てる）に取消を書いていない。2 は利用者が取消のために日付を直させられる。どちらも仕様に無い振る舞いで、利用者はどの答えでも日付を直して押し直せる。決めるなら 1 | SH-59（答えが出たので作る：確認が出て、承認で取消が実行され、`#shipDialog` が閉じる。DB：ShippedDate が NULL・在庫が戻る） | **GO：1（止めない）**。決めた者：代行。規約が止める送信は「値を反映・保存する送信」で、取消は出荷日を送らず値を反映しないので当たらない（決定のレポート `test3-testfirst-OrdTfShipCase13-decisions.md` の決定 1）。根拠はテスト仕様では「決定 1」と書く |
| 2 | EV-ORD-402 手順 9・EV-ORD-403 手順 9、EV-ORD-201（`ERR-NOTFOUND`）、DEC-ORD-52、規約「画面共通」（同時に当たるメッセージをすべて出す） | 確定・取消は成功したが、元画面（詳細）の再読み込みで受注が消えていて `ERR-NOTFOUND` で一覧へ戻るとき、完了の情報「受注 ID nnn の出荷情報を更新しました。」も一覧の `#messageArea` に出すか | 1. 両方出す（エラー → 情報の 2 行。規約「同時に当たるメッセージ」に当てる）／ 2. エラーだけ出す（完了は出さない）／ 3. 定めない（期待にしない） | 1。確定・取消は実際に成功しており、規約は同時に当たるメッセージをすべて出す。2 は成功を利用者に伝えない。ただし本文は ERR-NOTFOUND を「エラーを表示して一覧へ戻る」とだけ書く | SH-54（保留を解いた。エラー → 情報の 2 行を期待にした） | **GO：1（両方出す）**。決定記録 DEC-ORD-91（NorthwindDbSampleSpec@a415b5d）に記録済み。詳細から開いたときだけに当たる（一覧から開いたときは一覧に留まる） |

### 6.1 決定を待たずに決めたこと（本文・決定記録・規約から読めるので、期待にした）

- **ダイアログのメインボタン**：規約「画面共通」が、ダイアログのメインボタンはダイアログのフッタ部に 5 つ、閉じるは遷移だけでメインボタンに含めないと書く。ケース 2 の決定 1（`#shipMain1`〜`#shipMain5` と `#btnShipClose`。ダイアログの下部）と同じ読みで、決定に上げない（1.1）。
- **B01 は出荷済でも活性**（`EV-ORD-401` 手順 6-3。画面定義書の `B01` の活性条件〔未出荷のとき〕と食い違うが、手順 6-3 と `EV-ORD-402` 手順 5 が出荷済で押せることを前提にしている）。ケース 2 の 6.1 と同じ。
- **出荷の確定・取消では、`ERR-NOTFOUND` はダイアログを閉じて一覧へ**（DEC-ORD-52）。**詳細から開いた場合も一覧へ**（保持された一覧状態。DEC-ORD-28・52）。
- **完了メッセージと 0 件の知らせ・警告が重なるとき**は、規約が決める（両方出す。エラー → 警告 → 情報。DEC-CMN-10 と同じ読み）。決定記録（DEC-ORD-44・82）の「重なりは定めない」は、OrdTfMessages で規約が決めると読んだ（ケース 2 の N-3・N-4 と同じ）。
- **`EV-ORD-404` は、入力途中の値があっても確認を出さず閉じ、再読み込みする**（検証内容なし。規約：入力を捨てる送信は止めない）。
- **取消の確認は 1 回**（`window.confirm`）。**2 回目の送信は止める**（DEC-ORD-85。確認が出る回数は 2 回目の押下では期待にしない）。

### 6.2 実装の決定（人に上げない。計画に書く）

- ダイアログを元画面に重ねる作り（部分ビューを取って差し込む・`<dialog>`・Bootstrap の modal など）。ケース 2 の `ordtf-ship.js` の作りを写すかは計画で決める（net48 は `Scripts\app\` に置く）。**E2E が固定するのは、元画面の URL が変わらず、元画面の要素が残り、ダイアログの要素が `ship` で始まる id を持つことだけ**（1.2・1.3）。
- 確定・取消の送り方は **Ajax に固定済み**（1.2。実装の決定でなく契約）。成功後の元画面の再読み込みの方式（リダイレクトして GET。一覧は `OrdTfListState`、詳細は `Detail`）、完了メッセージを運ぶ入れ物（`TempData`）。**取り出す前に別の画面へ戻す分岐の後に古いメッセージが残らない作り**にする（SH-54）。
- `RowVersion` と「表示時点の出荷済／未出荷の別」の保持の方法（hidden か Session か）。どちらでも B層は DB の行で検証する（DEC-ORD-60）。
- 閉じる経路を B03 だけにする（背景のクリック・Esc の無効化）。
- 日付の入力途中の判定（`validity.badInput`）と、止めるときに送信の処理を呼ばない順序（規約）。Ajax なら送信中の印で 2 回目を止めるが、止めたとき（入力途中）は印を立てない。
- 在庫の更新の SQL・D層は変えない（B層は作成済み）。

## 7. 段 2 の確かめ方（予定）

- **Red**：P層の土台は要らない（net48 のビューは実行時にコンパイルされ、ビルドに入らない。`Ship.cshtml`・アクション・ボタンは段 4）。ビルドが通り、一覧・詳細が今のとおり開ける状態で、E2E が **`Expect` の失敗**で落ちること（要素が無いので `#shipDialog`・`button.btn-ship`・`#btnShip`・`操作` の見出しの `Expect` で落ちる。ビルドや `TimeoutException`・操作の失敗で落ちるのは Red ではない）。**最初から通りうるケースは無い**（すべてダイアログまたは追加のボタンを前提にする。SH-01・SH-05 も `Expect` で落ちる）。通るケースがあれば、実装の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめる（戻したファイルは更新時刻を今にしてから流す。TESTING.md 4）。
- **既存のケース**：`OrdTfScreenTests`（`初期表示_一覧とページ情報` は 3 章の期待で落ちる。ほかはすべて通る）、`OrdTfDetailScreenTests`・`OrdTfEditScreenTests` は変えずに通る。段 2 では、足した 1 行以外の既存の期待を変えていないことを `git diff` で確かめる。
- **SH-54 の仕掛け**：段 2 にはダイアログの実装が無く確かめられない。**段 4 の実装の後に、SH-54 が仕掛けどおり（`FetchAsync` → `DeleteOrder` → `FulfillAsync`）に受注を消して ERR-NOTFOUND の経路を通ることを確かめる**。
- **SH-54 の足した確かめが効くこと**：HEAD の作りでは先に落ちる（ダイアログが無い）ので、**段 4 の実装の後に、足した確かめが効くことを確かめる**（例：実装を一時的に、確定の成功で `TempDetailMessage` を積み、詳細の `ERR-NOTFOUND` の分岐が積んだメッセージを取り出さずに一覧へ戻る作りにして、o2 の詳細に古い完了メッセージが出て落ちることを見る。戻したファイルは更新時刻を今にしてから流す）。
- **テストを流す前後**に `scripts/db-counts.ps1` を流し、始めの値と比べる。E2E は新しいクラス `OrdTfShipScreenTests` のあとに、`OrdTfScreenTests`・`OrdTfDetailScreenTests`・`OrdTfEditScreenTests` を、**アプリのプロセス（`iisexpress`）が残っていないこと**を確かめてから流す。全件の流しでは、時間・結果・揺れの有無・ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet`）との重なりを 0 件でも報告する。
