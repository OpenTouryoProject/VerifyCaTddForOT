# テスト仕様：出荷ステータス更新ダイアログ（ケース 5：WSClientWin_sample ＝ net48 Windows Forms・3 層 C/S）OrdTfShipCase5

起こした仕様の版：NorthwindDbSampleSpec@1b9cfe8（ブランチ proxy/ord-management。5c92f0d からの差分は `LLD/Decisions/Common.md` に DEC-CMN-20 を足しただけ。クローンで `git rev-parse --short HEAD`・`git branch --show-current` を確かめた。クローンは読み取りだけ）。本文 `HLD/Common.md`・`HLD/UI_FlowList.md`（F-5）・`LLD/EventSpec/Orders.md`（共通の処理・`EV-ORD-108`・`205`・`401`〜`404`）・`LLD/UI_ElementsAndEventList/Orders.md`（`SC-ORD-01` 列 10・`B04`、`SC-ORD-02-B03`、`SC-ORD-04`）・`LLD/TableSchema/Orders.md`・`LLD/TableSchema/Products.md` と、決定記録 `LLD/Decisions/Orders.md`（DEC-ORD-01〜109）・`LLD/Decisions/Common.md`（DEC-CMN-01〜20）を合わせて読んだ。食い違いは見つからなかった（DEC-ORD-75 が出荷の内訳の並びを決めているのに、ケース 2 の最初のテスト仕様〔2962688〕は「並びは期待にしない」としていた。後から決まったのは決定記録が正）。`LLD/ImplementationNotes` は根拠にしていない。
規約：`docs/spec/cmn-framework.md`「画面共通」・「WindowsForms」の 31〜37 回目の決定と、**コミット 640a386（38 回目の決定 1・2 を含む）**。`docs/spec/cmn-testfirst.md`、対象の仕様 [test3-testfirst-OrdTfShipCase5.md](./test3-testfirst-OrdTfShipCase5.md)。
スキル：`opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`（隠しボタンで B層を呼ぶときの作り）・`opentouryo-winforms-crud-screens`・`opentouryo-screen-transition`・`opentouryo-p-call-business`・`opentouryo-test-e2e-desktop`（`references/dialogs-and-navigation.md`・`inputs-and-grids.md`）。
前の回：[31](./test3-testfirst-OrdTfListCase5-winforms-tests.md)・[32](./test3-testfirst-OrdTfDetailCase5-winforms-tests.md)・[35](./test3-testfirst-OrdTfEditCase5-winforms-tests.md)・[36](./test3-testfirst-OrdTfEditGridCase5-winforms-tests.md)・[37](./test3-testfirst-OrdTfHiddenBtnCase5-winforms-tests.md)（以下「31」…「37」）。写し元（期待は仕様と規約から起こし、1 件ずつ突き合わせた。1.7）：ケース 1 の [出荷 ケース 1・3 の WebForms](./test3-testfirst-OrdTfShipCase13-webforms-tests.md)（`SH-xx`）・ケース 2 の [出荷](./test3-testfirst-OrdTfShip-mvc-core-tests.md)。決定のレポート：[test3-testfirst-OrdTfShipCase5-decisions.md](./test3-testfirst-OrdTfShipCase5-decisions.md)（司令役が書く）。

> **この回の決まり（作者の方針）**：画面の作りは仕様・規約・性能・保守で決め、**E2E（UIA）で読めるかを作りを選ぶ理由にしない**。読めない所は目で見る確認（38-x。7 章）に回し、作りは変えない。決定の推奨の理由にも「E2E で読めるか」を使っていない。
> **この回の性質**：B層（`OrdTfShipInit`・`OrdTfShipSave`・`OrdTfShipCancel`。`Shared\`）は作成済みで、**変えない**（B層のテストは足さない・流さない。B層の期待は `Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` が持つ）。この回は P層（Windows Forms）だけで、**新しいテストは E2E**（`WSClientWin_sample.E2ETests`）。Red は「ダイアログも、一覧・詳細の出荷更新ボタンも無い」ことによる失敗（要素が無い）。**段 1 では、テストも実装も書かず、E2E も流していない**（測りが要るものは 8 章に実測項目として書いた）。
> **仕様の決定は 5.1 に 2 件で、どちらも答えが出た**（SD-1：出荷ダイアログのキー〔Enter・Esc〕＝規約 38 回目の決定 1。SD-2：詳細の完了の知らせ＝DEC-CMN-20。決めた者：代行）。ほかの読みの分かれ目（1.3）は、仕様・規約から 1 つに決まったので、期待にした。SW-61・SW-62・SW-66 は作るケースにした（3.7）。

---

## 0. 進め方の前提

- **作るもの**：E2E のクラス（全件の時間を見て分ける。1 クラス 1 回 2 分ほど）。**`OrdTfShipScreenTests`（呼び出し元・表示。SW-04・SW-05・SW-07〜SW-19）・`OrdTfShipSaveTests`（確定。SW-20〜SW-38）・`OrdTfShipCancelTests`（取消。SW-39〜SW-45）・`OrdTfShipCloseTests`（閉じる・多重・結線・失敗。SW-46〜SW-65）**の新規 4 つ。一覧・詳細に足すものは作成済みのクラスに足す：SW-01・SW-02 → `OrdTfScreenTests`、SW-03 → `OrdTfSortTests.W3` の `TestCase` に 1 つ足す、SW-06 → `OrdTfDetailScreenTests`（段 2 の実数は報告に書く）。
- **E2E の基盤は作成済みのものを使う**（`E2EFixture`・`ClientApp`・`CountingProxy`〔`HoldMs`・`FailNext`・`Responded`〕・`TestData`・`Ui`・`OrdTfTestBase`・`OrdTfDetailTestBase`）。足すのは 8 章の補助だけ（足すだけで、既存の呼び出しは変えない）。
- **データを書き換えるテスト**（確定・取消。`Orders` と `Products.UnitsInStock` を書き換える）は、**テストが作った顧客・配送業者・商品・受注・明細だけ**を書き換える・消す（`TestData`。在庫の不足・ちょうど 0・複数の商品にまたがる明細も、テストが作った商品で作る）。既存の受注 830 件・商品 77 件は書き換えない。落ちても `TearDown` の `CleanUp` で消える（商品は明細・受注より後）。`TestData.UnshipOrder` は、その受注の明細の商品の在庫を戻すので、テストが作った受注にだけ使う。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値は受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（受注 ID の最大は比べない。段 1 の始めに確かめた：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`）。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。違ったら流さずに返す（環境の事故で残った行は、自分で消さずに報告に書く）。接続先は `Northwind2`。
- 日付は E2E が 2198 年（一覧のケースは 2197 年を使うものもある）。「今日」は `DateTime.Today` の `yyyy/MM/dd`。表示のメッセージは仕様の文言そのまま（DEC-CMN-01）。**本文に文言があるもの**（`ERR-NOTFOUND`・`ERR-CONFLICT`・在庫不足〔「在庫が不足しています：」＋商品名〕・取消の確認・完了メッセージ・`ORD-T3` の違反）だけを期待にする。**文言が無いもの**（項目単位の検証の文言）は「空でない」だけを確かめる（DEC-ORD-56 ②）。
- **`OrdTfDetail.cs` の先頭の BOM の 2 重**（`EF BB BF EF BB BF`。段 1 で `head -c 6` で確かめた：今も 2 重。ほかの `OrdTf*.cs` は 1 つ）を、**段 4 で 1 つに直す**（この回で詳細に `B03` を足すので、ファイルを書き換える機会に直す。書き換えた後に先頭 6 バイトが `EF BB BF 2F 2F 2A` であることを確かめる。直す理由は「新規・書き直したソースは UTF-8 BOM を 1 つ」）。
- **流し方**は `docs/plan/cmn-testfirst.md` の決まり（外の E2E を待つ・流しをつながない・RDP の窓を出したまま）。**Windows Forms の E2E は人が開いたクライアントがあると揺れるので、流す前に `WSClientWin_sample.exe` が残っていないか確かめる**（段 1 の確かめ：PID 13176 が残っていた。人の目で見る確認のもの。段 1 では流さないので触っていない）。

---

## 1. 段 1 の調べ

### 1.1 決定記録（`LLD/Decisions/Orders.md`・`Common.md`）の仕分け

仕分けの凡例：**ケース**＝この回の E2E のケースにする／**B層**＝B層のテストが持つ（P層は重ねて確かめない。DEC を `OrdTfBusinessTests` で確かめ済み）／**当たらない**＝理由／**WinForms 決定**＝Windows Forms で読みが分かれるので決定に上げる（5 章）。決定記録を 1 件ずつ見た。

**当たる（出荷ダイアログ・その呼び出し元）**

| DEC | 内容（短く） | 仕分け | ケース・理由 |
| --- | --- | --- | --- |
| DEC-ORD-01 | 送料が空のまま保存したら 0 | ケース＋B層 | SW-38（P層が空のまま送ること）。B層の値は `OrdTfBusinessTests` |
| DEC-ORD-04・19・86 | 保持する検索条件は、最後に実行した検索の条件（入力欄の今の値でない） | ケース | SW-49（検索せずに入力欄だけ変えたまま、ダイアログを開閉して再検索） |
| DEC-ORD-06・23 | 保持したページが無くなっていたら最終ページ（DEC-ORD-51 が一覧の再検索に当てる） | ケース | SW-50（一覧）・SW-54（詳細から戻る）。DEC-ORD-104 も同じ |
| DEC-ORD-16 | 現在の並べ替えを見出しに示す | 当たらない | 一覧の既存の期待（31）。再検索で並べ替えを保つことは SW-49 が見る（印は UIA で読めず、31 の目で見る確認 31-2・31-3） |
| DEC-ORD-22・35 | 削除・保存の完了は情報 | ケース（削除） | SW-42・SW-48（削除が競合しない。完了は情報） |
| DEC-ORD-27 | 状況の判定は日付の単位 | B層（`OrdTfShipInit_状況の判定`） | SW-11・SW-08 が表示の文言を見る |
| DEC-ORD-28 | `ERR-NOTFOUND` は保持した一覧状態の一覧へ | ケース | SW-18・SW-54・SW-55 |
| DEC-ORD-50 | 一覧の出荷更新は、`ShippedDate` が NULL でない行が「出荷変更」 | ケース | SW-02（納期遅延で出荷済の行も「出荷変更」）。表示名が UIA で読めるかは 8 章 M1 |
| DEC-ORD-51 | 閉じた後の一覧の再検索は、保持した一覧状態（条件・ページ・並べ替え）。ページが無ければ最終ページ | ケース | SW-34・SW-46・SW-49・SW-50・SW-51 |
| DEC-ORD-52 | 表示・確定・取消で `ERR-NOTFOUND` ならダイアログを閉じて一覧へ戻る（保持した一覧状態）。エラーを出す | ケース | SW-17・SW-18・SW-33・SW-44 |
| DEC-ORD-53 | 確定・取消の `ERR-CONFLICT` は、ダイアログに留まり、DB の最新で再表示（入力は捨てる。`RowVersion`・モードも最新） | ケース | SW-30・SW-31・SW-32・SW-43 |
| DEC-ORD-54 | 在庫不足（`ERR-BIZ`）は、ダイアログに留まり、入力を保持してエラー。内訳の在庫を最新にするかは定めない | ケース | SW-29（内訳の在庫は期待にしない） |
| DEC-ORD-55 | 確定・取消の完了は情報 | ケース | SW-20・SW-21・SW-39・SW-41 ほか |
| DEC-ORD-56 | 出荷日は `yyyy/MM/dd` で存在する日付だけ。空白だけは未指定。項目単位の文言・数値の上限・桁（②③）と ④（`1753/01/01` より前）・⑤（在庫の上限）は定めない | ケース | SW-24・SW-25（①）。②〜⑤は期待にしない |
| DEC-ORD-57 | 出荷日が受注日より前は、出荷日の直下だけ | ケース | SW-24 |
| DEC-ORD-58 | 出荷日の未来も受け付ける | ケース | SW-26（`9999/12/31`）。当日より後でも通る |
| DEC-ORD-59 | 在庫の更新で `Products.RowVersion` を +1 | B層 | P層に境界から見えない |
| DEC-ORD-60 | 画面の「表示時点の別」でなく DB の `ShippedDate` が正 | B層＋ケース | 食い違いの結果は SW-31・SW-32（他の利用者が先に確定・取消した後の再表示）で見る |
| DEC-ORD-61 | 在庫不足の商品名の区切り・並びは定めない | ケース | SW-29（不足の商品名を含み、不足でない商品名を含まない。区切り・並びは見ない） |
| DEC-ORD-62・63 | 在庫が NULL の商品・受注日が NULL の受注は定めない | 当たらない | 期待にしない（DEC のとおり） |
| DEC-ORD-73 | 商品マスタに無い明細の商品名の欄と警告（詳細・編集） | ケース | SW-15（内訳の商品名の欄）・SW-37（詳細の警告） |
| DEC-ORD-75 | 内訳の並び：商品名のある明細を商品名の昇順、その後に商品マスタに無い明細を `ProductID` の昇順 | ケース | SW-15 |
| DEC-ORD-77 | 商品マスタに無い明細は内訳に出し（在庫は空・強調しない）、確定・取消の対象外 | ケース＋B層 | SW-15（内訳）。確定の側は B層 |
| DEC-ORD-78 | 出荷済の受注は削除できない（詳細の削除を非活性） | ケース | SW-21・SW-41（確定後に削除が非活性、取消後に活性） |
| DEC-ORD-79 | 出荷ダイアログに「商品マスタに無い明細」の警告を出すかは定めない | 当たらない | SW-15 は、ダイアログの共通メッセージ領域を期待にしない |
| DEC-ORD-80 | 出荷済で版も古い受注の削除のエラー（検査の順は定めない） | 当たらない | 詳細の削除で、出荷済と版の古さが重なったときの検査の順。定めない。この回のケースは、確定・取消の後に詳細を最新にしてから削除する（SW-42・SW-48）ので重ならない |
| DEC-ORD-81・107 | 削除・編集が出荷済で止まったら詳細を最新に読み直す | 当たらない | 詳細の既存の期待（32・35）。ダイアログの閉じた後の最新化は SW-47 |
| DEC-ORD-85 | 確定・取消の送信中の 2 回目の押下は送らない | ケース | SW-56・SW-57（規約 31 回目の決定 2。要求は 1 回） |
| DEC-ORD-91 | 確定・取消が成功した後、詳細の再読み込みで受注が消えていたら、一覧に `ERR-NOTFOUND` と完了の 2 行 | ケース | SW-55 |
| DEC-ORD-98 | 廃番の商品を含む受注も確定できる | B層 | 出荷の確定は廃番を見ない（B層）。P層は商品の属性を見ない |
| DEC-ORD-103 | 送料が整数 `922337203685477` を超えたら項目単位の違反 | ケース＋B層 | SW-23（`922337203685478`）。値の境界は B層 |
| DEC-ORD-104・106 | 詳細の読み込み・一覧へ戻る ERR-NOTFOUND でページが無くなっていたら最終ページ | ケース | SW-54 |
| DEC-ORD-05 | ページ番号を直接選ぶ操作（DEC-CMN-08 に決め直し） | 当たらない | 一覧の既存の期待（31） |
| DEC-CMN-01 | メッセージは文言で定める | 当たる（前提） | 0 章 |
| DEC-CMN-02・03 | 明細が無い受注の小計は 0・送料 NULL は 0 | ケース | SW-34（明細なしの受注が一覧に出る。合計金額 `0.00`） |
| DEC-CMN-04・05 | 関連チェックは共通領域・項目単位は項目の直下だけ | ケース | SW-22〜SW-25（項目単位は `lbl…Error`、ダイアログの共通メッセージ領域に出さない） |
| DEC-CMN-10・11・12・16・17 | 共通メッセージ領域の重なり・前のエラーを次の操作の後に残さない | ケース | SW-36（完了＋0 件の知らせ）・SW-37（警告＋完了）・SW-46（閉じる後は空）・**SW-63（DEC-CMN-17）**。ダイアログを閉じた後の再検索は、`EV-ORD-108` 手順 2 が「`EV-ORD-102` と同じ条件で再検索」と定め、DEC-CMN-17 が `EV-ORD-102` を「次の操作」に挙げているので、DEC-CMN-17 の決定 1（次の操作の応答に前の知らせを出さない）が当たると読んだ（人に上げない。セルフレビューに書いた） |
| DEC-CMN-20 | 詳細に出ている操作の結果の知らせは、詳細での次の操作（再読み込み）の応答に出さない（決定 1。仕様 1b9cfe8 で足された） | ケース | **SW-66**（詳細で確定 → もう一度ダイアログを開いて閉じる → 領域が空） |
| DEC-CMN-07 | `ERR-DB`・システム エラーの画面の動きは定めない | ケース（ログだけ） | SW-60（`UOC_ABEND` のログ。ダイアログの出方・文言は期待にしない） |

**当たらない（理由）**：DEC-ORD-02・03・07〜15・17・18（一覧の検索・並べ替え・0 件の知らせ。31 の期待）／21（URL）／24〜26（詳細の金額・価格の表示）／29〜34・36〜49・88〜90・100・101・108・109（受注詳細〔登録・編集〕）／64〜72・74・97・99（帳票）／76・82〜84（編集・警告の重なり）／87・92〜96・102・105（編集・保存・帳票・削除が `ERR-NOTFOUND`・`ERR-CONFLICT` で止まった後のメッセージ。出荷ダイアログを通らない）／20（一覧を直接開いたときの一覧状態。32 の期待）／DEC-CMN-06（取り消し）・08・09・13・15（ページ番号の入力）・14（日付の入力途中。出荷日は `TextBox` で入力途中が無い。規約 31 回目の決定 3）・18（窓を閉じる操作の未保存の離脱。出荷ダイアログは登録・編集モードでなく、`EV-ORD-404` が確認を出さない）・19（入力のある表のセルの違反。出荷ダイアログに入力のある表は無い）。

### 1.2 規約「WindowsForms」31〜37 回目の決定の当て込み

| 規約の項目 | この回での当て方 | ケース |
| --- | --- | --- |
| 画面共通：メインボタンはフッタに 5 つ（ダイアログも「画面」）・遷移だけのボタンは含めない | ダイアログのフッタに `btnMain1`（出荷確定／出荷情報を更新）・`btnMain2`（出荷取消）・`btnMain3`〜`btnMain5`（非活性）。**閉じる（`btnClose`）は遷移だけなのでフッタの外（ダイアログ下部）**。詳細の `btnShip` は遷移だけ（ダイアログを開く）なのでフッタの外（画面上部。`btnEdit` と同じ）。一覧の行の出荷更新も、一覧の中の操作列 | SW-05・SW-08・SW-11・SW-13 |
| 画面共通：共通メッセージ領域（同時に当たるメッセージをすべて出す。エラー → 警告 → 情報） | ダイアログにも BaseForm の領域（`pnlMessageArea`）が付く。**ダイアログに留まるエラー（在庫不足・競合）はダイアログの領域**、**完了・`ERR-NOTFOUND` は元画面の領域** | SW-20・SW-29・SW-30・SW-36・SW-37 |
| WinForms：Form は `MyBaseControllerWin` 派生・BaseForm に共通レイアウト | ダイアログ `OrdTfShip` は `OrdTfBaseForm` を継承（5 つのメインボタン・共通メッセージ領域・画面端のサービス論理名） | SW-08・SW-19 |
| WinForms：ダイアログは `MessageBox.Show`（OK／YES・NO）、子画面は `ShowDialog(this)` | 出荷ダイアログは子 Form の `ShowDialog(this)`（モーダル。**F-5「元画面の上に重ねて表示」に当たる**）。取消の確認は `MessageBox`（YES/NO） | SW-04・SW-05・SW-39・SW-40 |
| WinForms：一覧表示は `DataGridView`（`DataSource` にバインド） | 在庫引落の内訳（I08）は読み取り専用の `DataGridView`。一覧の操作列は `DataGridViewButtonColumn`（1.3 R3） | SW-01・SW-08・SW-15 |
| 入力のある表（35 回目の決定 1 取消・36 回目の決定 3〜6：行ごとの操作・確定の受け方・コンボ列の型・呼び出しの間の表の停止） | **当たらない**（出荷ダイアログに入力のある表は無い。内訳は表示だけ。36 回目の決定 3 の「非活性のボタン列」も、一覧の操作列は常時活性なので当たらない） | — |
| 自動結線の対象外のイベントから B層を呼ぶなら隠しボタン（36 回目の決定 7・37 回目） | **一覧の行の出荷更新（`DataGridViewButtonColumn`。自動結線の対象外）は、`CellContentClick` で判定と行の識別の設定だけを行い、隠しボタンの `DoClick()` で `UOC_btn…_Click` に渡す**。その UOC の中で `ShowDialog` を開き、ダイアログが閉じた後の再検索（B層の呼び出し）もその UOC の中で行う。**ダイアログの初期表示の B層（`OrdTfShipInit`）は、ダイアログ自身の UOC（`UOC_FormInit`。子 Form の結線）で行う**（規約 38 回目の決定 2：元画面の UOC から子画面の B層を直接呼ばない）。**詳細の `btnShip`・ダイアログの `btnMain1`・`btnMain2`・`btnClose` は接頭辞 `btn` の通常のボタンなので隠しボタンは要らない**（`UOC_btnShip_Click` など） | SW-19・SW-59（アクセスログ） |
| 確認（`MessageBox`）の後に B層を呼ぶボタンは、UOC の中で確認してから呼ぶ（`BeginInvoke` で遅らせない。37 回目の決定 1。アクセスログの実行時間に確認の待ちが入るのは受け入れる） | 取消（`btnMain2`）は UOC の中で確認し、「はい」で B層を呼ぶ。E2E は `PostMessage` で押す（`ButtonPress`） | SW-39・SW-40・SW-57・SW-59 |
| 項目単位の検証の違反は項目の直下の `Label`（`lbl<項目>Error`）。共通メッセージ領域に出さない（31 回目・35 回目の決定 2。DEC-CMN-05） | `lblShippedDateError`・`lblShipViaError`・`lblFreightError`。違反が無いときは文字が空 | SW-22〜SW-25・SW-28 |
| 共通メッセージ領域：`pnlMessageArea` に 1 行 1 `Label`（`msgError`・`msgWarning`・`msgInfo` ＋連番）（31 回目の決定 1） | ダイアログ・元画面とも同じ読み方（`Messages()`） | 全般 |
| 多重クリックの抑止：呼び出しの間の 2 回目の操作は止め、要求は 1 回（31 回目の決定 2。作りは縛らない） | 確定・取消・出荷更新ボタン（行・詳細）。**E2E は中継の受信件数で確かめる**（ACCESS ログの `----->` の行数は数えない：積まれた押下も基盤が UOC に入って `----->` を出す。`----->` と `<-----` の組がそろうこと＝UOC が終わらずに残らないことだけ見る） | SW-56・SW-57・SW-58 |
| 日付の入力：`TextBox` に `yyyy/MM/dd`。`DateTimePicker` を使わない（31 回目の決定 3） | 出荷日（I05）は `TextBox`（`txtShippedDate`）。DEC-CMN-14（入力途中の値）は当たらない | SW-08・SW-24・SW-25 |
| 行の強調：背景色。E2E は画素の相対比較、揺れたら目で見る確認（31 回目の決定 4） | 内訳の在庫が不足する行（I08）の強調。商品マスタに無い明細の行は強調しない | SW-16（画素）・38-3 |
| 画面の遷移と復帰：主画面を切り替える。一覧状態は静的な保持 1 か所（32 回目の決定 4）。復帰は保持した状態で再検索 | **ダイアログは子画面（`ShowDialog`）で、主画面を切り替えない**。詳細が `ERR-NOTFOUND` で一覧へ戻るときだけ、主画面を切り替える（`OrdTfState.Pending` に積んで `OrdTfList` を開く。DEC-ORD-28）。一覧の再検索は元の Form の中で行う。窓を閉じる間にプロセスが終わらないこと（ダイアログを閉じてもクライアントは残る） | SW-04・SW-16〜SW-18・SW-53・SW-54 |
| 一覧から詳細へ行く項目の選択（リンク列。32 回目の決定 5） | 操作列は `DataGridViewButtonColumn`（ボタンの文字の上を押す）。リンク列とは別 | SW-04 |
| 画面定義書の「強調表示する」の未定のもの（32 回目の決定 6） | 内訳の強調は決定 4 に従う。ほかは当たらない | — |
| 画面端のサービス論理名の選択は、画面を替えても引き継ぐ（32 回目の決定 7） | ダイアログも `InitTransmission()` で同じ論理名を選び、その論理名で B層を呼ぶ | SW-19 |
| 31 回目の決定 2（止めるのは呼び出しの間だけ）・36 回目の決定 4（入力のある表の前例：応答が来ない・失敗したときも操作を戻す）・37 回目の失敗の道（`UOC_ABEND`・多重の旗を戻す） | 一覧の行ボタン・詳細の `btnShip` が失敗しても、画面の操作が戻る（多重の旗を戻す）。ダイアログの確定・取消の失敗は、ログ（`UOC_ABEND`）と DB が変わらないことだけ（DEC-CMN-07） | SW-60 |

### 1.3 Windows Forms で読みが分かれる所の確かめ

仕様（本文・決定記録）と規約から期待が決まるかを 1 件ずつ見た。**決まったものは R で、期待にした（人に上げない）。決まらないものは 5.1 の決定に上げた。**

| # | 読みが分かれる所 | 結論 | 根拠 |
| --- | --- | --- | --- |
| R1 | ダイアログの作り（F-5「元画面の上に重ねて表示」）と、閉じた後の元画面の再検索・最新化の作り | **決まる**：子 Form の `ShowDialog(this)`（モーダル。元画面は残り、無効になる）。閉じ方（閉じる・窓の ×・確定/取消の成功）によらず、`ShowDialog` が戻った後に元画面を再検索（一覧：`EV-ORD-102` と同じ条件＝保持した一覧状態。詳細：`EV-ORD-201`）する。確認は出さない。完了メッセージ・`ERR-NOTFOUND` は元画面の共通メッセージ領域 | 規約「WindowsForms」（子画面表示は `ShowDialog(this)`）・F-5（「閉じたとき」。ボタンに限らない）・`EV-ORD-108` 手順 2・`205` 手順 2・`404`・DEC-ORD-51・55・91・52 |
| R2 | 一覧の各行の出荷更新（`SC-ORD-01-B04`）を、表のボタン列にするか、行を選んで押す外のボタンにするか | **決まる：表のボタン列**（`DataGridViewButtonColumn`。列 10「操作」）。ボタンの表示名は行ごとに「出荷更新」「出荷変更」（DEC-ORD-50）。外のボタン案は採らない（行を選ぶ操作が増え、`B04` の「配置：一覧の各行」・`UI_FlowList` の「一覧行の『出荷更新』を選択」と合わない） | `SC-ORD-01-I06` 列 10・`B04`・規約「WindowsForms」（行ごとの操作はボタン列）・自動結線の対象外なので隠しボタン（36 回目の決定 7） |
| R3 | 在庫の明細（`I06`〜`I08`。表示だけの一覧）のコントロール | **決まる**：`DataGridView`（読み取り専用・`DataSource` にバインド）。列は商品名・数量・現在庫数。在庫が不足する行は行の背景色で強調（31 回目の決定 4）。出荷済のときは表示しない（`Visible = false`） | 規約「WindowsForms」（一覧表示は `DataGridView`）・`SC-ORD-04-I08`・`EV-ORD-401` 手順 5-4・6-2 |
| R4 | 確定・取消の確認の文言・ボタンと、確認で戻ったときの振る舞い | **決まる**：**確定には確認が無い**（`EV-ORD-402` に確認の手順が無い）。**取消だけ**確認（`MessageBox`・YES/NO。文言「出荷を取り消し、在庫を戻します。よろしいですか？」）。「いいえ」は何もしない（ダイアログに留まり、DB もメッセージ領域も変わらない。サーバも呼ばない）。確認は UOC の中で出す | `EV-ORD-403` 手順 1・規約「WindowsForms」（`MessageBox`）・37 回目の決定 1 |
| R5 | 完了メッセージの出し先 | **決まる**：元画面（一覧／詳細）の共通メッセージ領域に情報で出す。再読み込みの結果（0 件の知らせ・商品マスタに無い明細の警告）と同時に当たるときは、すべて出す（エラー → 警告 → 情報の順） | DEC-ORD-55・91・規約「画面共通」（同時に当たるメッセージ）・DEC-CMN-10 |
| R6 | 取消は出荷日・配送業者・送料の入力欄を見るか | **見ない**（入力は受注 ID と保持した `RowVersion` だけ） | `EV-ORD-403` 入力 |
| R7 | ダイアログのサービス論理名 | 元画面と同じ論理名（画面端のドロップダウンもダイアログに付く） | 規約 32 回目の決定 7・「WindowsForms」（BaseForm に共通レイアウト） |
| R8 | 窓の × で閉じたとき | R1 に含む（`EV-ORD-404` の閉じると同じ。確認なし・再読み込みあり） | F-5・`EV-ORD-404`・DEC-CMN-18（離脱の確認は登録・編集モードの未保存のとき） |
| R9 | **Enter・Esc のキー** | **決まった（SD-1 → GO 2。決めた者：代行）**：Esc だけ「閉じる」（`CancelButton` = `btnClose`。閉じると同じ結果）。Enter は何もしない（DB を更新するボタンを `AcceptButton` に割り当てない） | 規約 38 回目の決定 1・F-5・`EV-ORD-404`・`EV-ORD-402`。ケース SW-61・SW-62 |

### 1.4 既存の期待への影響の洗い出し（`WSClientWin_sample.E2ETests` の既存クラスを読んだ）

一覧に操作列（10 列目）を足し、詳細に `btnShip` を足し、ダイアログの窓（`OrdTfShip`）を足す。コードを読んで 1 件ずつ確かめた。

| # | 見たもの | 影響 | 扱い |
| --- | --- | --- | --- |
| E1 | `OrdTfScreenTests.I2_初期表示_一覧とページ情報`：`Ui.GridHeaders(grid).Take(9)` が 9 つの見出しと等しい | **変わらない**（`Take(9)` で先頭 9 つだけ比べる。31 回目に、10 列目を足す回に備えて `Take(9)` にしてある） | 足すもの：10 番目が「操作」（SW-01） |
| E2 | `OrdTfScreenTests`（約 163 行）：`Assert.That(rows[0], Is.EqualTo(new[] { 9 つの文字列 }), "先頭行")` | **変わる見込み**：`Ui.GridRows` は行の値（`;` 区切り）を列数（見出しの数）で分けるので、行の値に操作列のボタンの文字が入れば 10 要素になり、`Is.EqualTo`（9 要素）が落ちる。**期待は弱めず、確認を足す**：`rows[0].Take(9)` が 9 つの文字列と等しい・`rows[0][9]` が「出荷更新」（読めれば。読めなければ 38-1） | **変わる 1 件**。`Assert` の書き換え（差し引き 0 で、`Assert.` の行は減らない）。期待は同じか強くなるので、期待値の変更に当たらないと読むが、**司令役が判断**（`Expectation-Change:` を付けるなら理由は「`SC-ORD-01-I06` 列 10 の追加。OpenTouryoProject/OpenTouryoCodingAgentAssets#22」）。段 2 の M1 の実測で確定 |
| E3 | `Ui.GridRowElements(grid, columnCount)`：`v.Split(';').Length == columnCount` でなければ失敗にする（`OrdTfScreenTests` の 89・365 行、`OrdTfTestBase.Rows()` が使う）。`columnCount` は `GridHeaderElements(grid).Count` | **危険（全一覧テストに効く）**：操作列のボタンのセルが行の値（MSAA の `Value`）に入らず `;` の数が 9 のままだと、見出しが 10 なので、**一覧を読む全テストが落ちる**。逆に、入れば 10 で通る。.NET Framework の `DataGridViewRow` の `Value` は可視のセルの値を `;` でつなぐ見込み（ボタンの文字が入る） | **段 2 の最初の実測（M1）**。入るなら変更なし。入らないなら `Ui.GridRows`・`GridRowElements` の列数を「データ列（見出しの数 − 操作列）」に直す（補助の直しで、期待は変わらない） |
| E4 | `OrdTfScreenTests`・`OrdTfSortTests` 等の `rows[i][0]`〜`[8]`・`r[8]`・`GridHeaderElements(grid)[8]`（状況の見出し）の添字 | **変わらない**（操作列は最後の 10 列目。0〜8 の添字は同じ） | 確かめた（`Rows()` の添字を grep で全部見た：0・1・2・3・5・7・8 のみ） |
| E5 | `OrdTfSortTests.W3_並べ替え_不可の列の見出しは処理しない`：`TestCase("TotalAmount")`・`("Status")`。`OrdTfTestBase.Header(key)` が `HeaderText` の辞書で見出しを探す | **変わらない**。**足す**：`TestCase("Ship")` と `HeaderText` に `{ "Ship", "操作" }`（SW-03） | 足すだけ |
| E6 | 一覧の列幅：`OrdTfList` の列幅の合計は 950 px で、BaseForm の既定の窓（1000 × 760）に 10 列目を足すと横スクロールが出て、操作列が見切れる見込み。`OrdTfDetailTestBase`（63 行）の「ID 列は右端から 15 px を押す」・状況の画素のケース（375 行）は列の幅と位置に依る | **既存の列 0〜8 の幅は変えない**（受注 ID は 70 px のまま。状況の `Math.Min(hr.Width, 60)` も同じ）。**窓を広げる**（`OrdTfList` の `ClientSize` を 1100 前後。詳細が 1000 × 960 にしたのと同じ。1920 × 1080 に収まる）ことで 10 列を見せる（実装の決定。計画に書く）。広げても、各テストは矩形を実行時に読むので動く | 計画（段 3）。段 4 で既存の一覧のケースを流し直して確かめる |
| E7 | `OrdTfTestBase.VisibleButtons`（アクセスログの行の数え方）：見える（隠しでない）ボタンの名前の配列。これ以外の `btn…` は隠しボタンの行として数える | **変わらない**（既存のケースは出荷更新を押さない。既存の `HB1`〜`HB12` が数えるのは画面 `OrdTfList`・`OrdTfEdit`・`OrdTfDetail` の隠しボタンの行で、新しい隠しボタン `btnHdnShip` は押したときにしか行を出さない）。**足す**：`"btnShip"`・`"btnClose"`（見えるボタン。SW-59 が使う）。`btnMain1`〜`btnMain5` は既に入っている | 足すだけ |
| E8 | `OrdTfDetailScreenTests`（100〜112 行）：フッタの `btnMain` が 5 つ・`btnBack`・`btnEdit` の位置と活性 | **変わらない**（`btnShip` はフッタの外。数えるのは `btnMain` の接頭辞だけ）。`btnEdit` の位置は動かさない（`btnShip` はその下に置く。計画） | 足すもの：SW-05 |
| E9 | `OrdTfClearMessageTests`（17〜37 行）：`pnlSearch` の中の `btnClear` 等・フッタの `btnMain` が 5 つ | **変わらない** | — |
| E10 | `OrdTfHiddenBtnTests` の HB 系：アクセスログの行（`AccessLines`）を画面名・コントロール名で数える | **変わらない**（画面名が `OrdTfShip` の行は、既存のケースでは出ない。一覧・詳細の既存の操作は変えない） | — |
| E11 | `ClientApp.Dispose`：`FindDialog()` が出ていれば「いいえ」を押してから窓を閉じる（モーダルの間は主窓の `Close()` が効かず、5 秒で `Kill`） | **ダイアログの窓（`OrdTfShip`）が開いたまま残ると、`Close()` が効かず `Kill` まで 5 秒待つ**（落ちたテストの後始末が遅くなる。既存のケースには影響しない） | 補助を直す（8 章 M4）：`Dispose` で `OrdTfShip` の窓があれば先に閉じる。**探し方は、デスクトップの直下だけでなく、最上位の窓とその子孫（M3 で、開いている間に見つかると確かめた探し方。2.3）** |
| E12 | `OrdTfTestBase.C(id)`・`Win`・`UseWindow`：操作できる窓（`UsableWindow`＝有効・画面の中）から探す | **変わらない**。**ただし**ダイアログが開いている間、元画面は無効（`IsEnabled == false`）で `UsableWindow` が null になる。元画面を読むケース（SW-05・SW-07）は、有効でも読める窓の取り方（`App.Window(name)`）が要る（8 章 M3）。`OrdTfShip` の「出ていない・閉じた」も、M3 で確かめた探し方（最上位の窓とその子孫。2.3）で行う | 足すだけ |

**結論**：**変わる既存の期待は E2 の 1 件**（9 要素の `Is.EqualTo` を、先頭 9 つ＋操作列の確認に変える。弱めない）。E3 は実測で変わるかが決まる（変わるなら補助の列数の数え方。期待は変えない）。E1・E4・E5・E7・E8・E9・E10 は読んで変わらないと確かめた（上の表の「見たもの」の Assert）。

### 1.5 B層の契約（作成済み。変えない）

`OrdTfShipInit`（`ShipIsShipped`・`ShipDate`・`ShipViaID`・`Freight`・`StockLines`〔`ProductName`・`Quantity`・`UnitsInStock`・`Short`〕・`CustomerName`・`Status`・`RequiredDate`・`RowVersion`・`ShipperOptions`〔先頭に空白〕）・`OrdTfShipSave`（`ShippedDateText`・`ShipViaText`・`FreightText`・`RowVersion`・`DisplayedShipped`。検証の違反は `ErrorFields`〔`ShippedDate`・`ShipVia`・`Freight`〕と `ErrorFieldMessages`）・`OrdTfShipCancel`（`OrderID`・`RowVersion`）。業務エラーは `ErrorFlag = true` と `ErrorMessageID`（`MsgIdNotFound`・`MsgIdConflict`・`MsgIdShort`・`MsgIdValidation`・`MsgIdNotShipped`）。完了メッセージは P層が組み立てる（B層は文言を持たない）。分離レベルはサーバ側で決まる（3 層 C/S）。

### 1.6 画面のメッセージの文言

「対象のデータは存在しません。」（`ERR-NOTFOUND`）・「他の利用者によって更新されています。最新の内容を読み込み直してください。」（`ERR-CONFLICT`）・「在庫が不足しています：」＋商品名・「出荷日は受注日以降を指定してください。」（`ORD-T3`。出荷日の直下）・完了「受注 ID nnn の出荷情報を更新しました。」「受注 ID nnn の出荷を取り消しました。」・取消の確認「出荷を取り消し、在庫を戻します。よろしいですか？」・商品マスタに無い明細の行の商品名「（商品マスタに無い：ID n）」・警告「商品マスタに無い商品の明細があります。」。

### 1.7 写し元との突き合わせ（`SH-xx` → `SW-xx`）

写したものは、このケースの表（3 章）と 1 件ずつ突き合わせた。**変えた点**：

| 写し元 | この回での扱い | 理由 |
| --- | --- | --- |
| `SH-04`・`SH-06`（別ウィンドウの子画面・親が覆われる） | **`SW-05`・`SW-07`**：モーダルの子 Form。元画面は残り、`IsEnabled == false` | 規約「WindowsForms」（`ShowDialog(this)`）。元画面の要素が残ることを、有効でも読める窓の取り方で読む（M3） |
| `SH-14`（出荷日は date 型）・`SH-28`・`SH-29`・`SH-51`・`SH-56`・`SH-59`・`SH-61`（入力途中の値） | **作らない**（`SW-25` に、形式の違反〔`2198-05-01`・`2198/5/1`・存在しない日付・空白だけ〕を足した） | 規約 31 回目の決定 3（`TextBox`。DEC-CMN-14 は当たらない） |
| `SH-18`（DB の文字列のエンコード） | **作らない** | Web の出力のエスケープ。Windows Forms の `Label`・`TextBox` はエスケープの問題が無い |
| `SH-60`（処理中ダイアログ） | **作らない** | Web の `Fx_OnSubmit`。Windows Forms に当たる規約が無い |
| `SH-52`・`SH-53`（二重送信：route を通った POST の件数） | **`SW-56`・`SW-57`**：中継の受信件数（`----->` と `<-----` の組がそろうこと〔UOC が終わらずに残らない〕も見る。積まれた押下を待つのは、受信件数の前の固定 2 秒） | 規約 31 回目の決定 2（E2E は中継の受信件数で確かめる） |
| `SH-45`〜`SH-55` の「親がポップアップを開閉する」 | 元画面は同じ Form のまま（一覧は再検索、詳細は最新化）。**詳細が一覧へ戻る道だけ Form が替わる**（`ERR-NOTFOUND`） | R1 |
| `SH-37` の期待「警告が先、続いて情報」 | **同じ**（規約：エラー → 警告 → 情報の順。`Messages()` は上から読む） | 規約「画面共通」 |

---

## 2. 契約（テストが固定する名前。段 4 の実装はこれに従う。実装の作りは計画で決める）

### 2.1 出荷ダイアログ（`OrdTfShip`。`SC-ORD-04`）

窓の `Name`（UIA の AutomationId）は `OrdTfShip`。モーダルの子 Form（元画面の上に表示。元画面は残る）。

| 対象 | 名前・指定 |
| --- | --- |
| 表示項目（I01〜I04） | `lblShipOrderId`・`lblShipCustomerName`・`lblShipStatus`・`lblShipRequiredDate`（`Label`。日付は `yyyy/MM/dd`、NULL は空。文字と `AccessibleName` を同じにする） |
| 入力（I05〜I07） | `txtShippedDate`（`TextBox`。`yyyy/MM/dd`）・`ddlShipVia`（`ComboBox`・`DropDownList`。先頭に空白の選択肢。会社名の昇順。項目は `OrdTfComboItem`）・`txtFreight`（`TextBox`）。見出し（`Label`）：`lblShippedDateCaption`「出荷日＊」・`lblShipViaCaption`「配送業者＊」・`lblFreightCaption`「送料」 |
| 項目の直下のエラー | `lblShippedDateError`・`lblShipViaError`・`lblFreightError`（違反が無いときは文字が空。`AutoSize = false` で大きさを持たせる） |
| 在庫引落の内訳（I08） | `dgvStockList`（読み取り専用の `DataGridView`。列の見出し：商品名・数量・現在庫数）。未出荷のときだけ表示（出荷済は `Visible = false`＝UIA の木に出ない）。並びは DEC-ORD-75。在庫が不足する行は背景色で強調 |
| フッタのメインボタン | `btnMain1`（B01。未出荷「出荷確定」・出荷済「出荷情報を更新」。常に活性）・`btnMain2`（B02。「出荷取消」。出荷済のとき活性、未出荷は非活性）・`btnMain3`〜`btnMain5`（常に非活性） |
| 閉じる（B03。メインボタンに含めない） | `btnClose`（「閉じる」。常時活性。ダイアログ下部で、`pnlFooter` の外） |
| 共通メッセージ領域・画面端 | `pnlMessageArea`（`msgError`・`msgWarning`・`msgInfo` ＋連番）・`ddlTransmission`（BaseForm のまま） |

### 2.2 一覧・詳細への追加

- 一覧（`OrdTfList`）：`dgvOrderList` の **10 番目の列**＝操作列（`DataGridViewButtonColumn`。見出し「操作」。並べ替えない）。各行のボタンの文字は、`ShippedDate` が NULL の行は「出荷更新」、NULL でない行は「出荷変更」（DEC-ORD-50）。常時活性。押すと、その行の受注のダイアログを開く（`EV-ORD-108`）。隠しボタンの名前は契約にしない（接頭辞 `btn` だけ。見える `btnClear`・`btnNew`・`btnMain1`〜`btnMain5`・`btnPage*` を除いて数える。37 の決まり）。
- 詳細（`OrdTfDetail`）：`btnShip`（「出荷更新」。画面上部で `dgvDetailList` より上・`pnlFooter` の外・常時活性）。押すと、その受注のダイアログを開く（`EV-ORD-205`）。

### 2.3 押し方・読み方の規則（テストの手順）

- **ダイアログを開くボタン（一覧の行のボタン・詳細の `btnShip`）・確認を出すボタン（`btnMain2`）・窓が閉じるボタン（`btnClose`・成功する `btnMain1`）は、UIA の `Invoke` でなく `PostMessage`（`ButtonPress`・`PostClick`）で押す**（モーダルを UOC の中で出す・窓が閉じるので `Invoke` は戻らず、UIA の読みが時間切れになる。スキル `opentouryo-test-e2e-desktop`）。押す位置は、サーバの呼び出しの前に読む。検証エラーで留まる `btnMain1` は `Invoke` でよい。
- 「**一覧を開く**」＝`OpenOrdTf` → `K` を選んで検索。「**詳細を開く**」＝一覧から受注 ID のリンクを押す（`OpenDetail`）。「**ダイアログを開く**」＝一覧は o の行の操作列のボタン、詳細は `btnShip` を押し、窓 `OrdTfShip` が出て `lblShipOrderId` が対象の受注 ID になるまで待つ（読み込みの終わりの印）。以後の要素の探しは `UseWindow("OrdTfShip")`。「**ダイアログが閉じる**」＝窓 `OrdTfShip` が無くなる（上限 10 秒）。閉じた後は `UseWindow` を元画面に戻し、再読み込みの完了（中継の完了件数の増加と、表示の変化）を待つ。
- **ダイアログが開いている間の元画面**は `App.Window(<Name>)`（有効かを問わない）で読む。**ダイアログは元画面の子孫にいる（M3）ので、ダイアログの部分木の要素は除く**：AutomationId が一致する候補のうち、祖先をたどって最初に当たる Window の AutomationId が元画面のもの（`PC(id)`。ダイアログの `btnMain1` などと取り違えない）。
- **窓 `OrdTfShip` の探し方（段 2 の M3 の実測で決める）**：`ClientApp.Window`・`UsableWindow`・`Dispose` は今、デスクトップの直下の子だけを探す。所有された窓（`MessageBox`）は直下に出ず、所有する窓の子孫に出る（実測済み）。`ShowDialog(this)` の子 Form も同じなら、直下だけを探す「出ていない」「閉じた」の否定の確かめは**作りを問わず通る（空振り）**。**そこで、「出る」「出ていない」「閉じた」と `Dispose` は、すべて「最上位の窓とその子孫を探す」同じ探し方を使い、その探し方で SW-04 の「出る」が通ることを先に確かめる**（出る確かめが通らない探し方での否定は使わない）。
- `Es`（E2E の共通の受注）：顧客 K、配送業者 S0・S1、商品 P1（在庫 10）・P2（在庫 5）。**P1 は先に作り名前の目印を `M`、P2 は後に作り目印を `A`**（`NewProduct(mark:)`。登録の順・`ProductID` の順と、商品名の昇順が逆になる）。受注 o：K・受注日 `2198/03/01`・要求納期 `2198/12/31`・未出荷・配送業者 S0・送料 `12.50`・Ship* に値。明細：P1（単価 `10.00`・割引 0・数量 3）、P2（`10.00`・0・数量 2）。小計 `50.00`、合計 `62.50`。**`Es 不足`**：P2 の在庫が 1（数量 2 に足りない）。**`Es 出荷済`**：出荷日 `2198/04/05`・要求納期 `2198/12/31`・配送業者 S0・送料 `7.25`。P1 の在庫 7・P2 の在庫 3（引落済のつもり）。
- 「**確定の入力**」＝`txtShippedDate` に `2198/05/01`・`ddlShipVia` で S1・`txtFreight` に `20`。

---

## 3. E2E のケース

共通の前提：クライアントを起動 → ログイン → 選択ダイアログで受注一覧（環境変数 `OrdTfDefaultTransmission=ordTfWebApi`。中継を通る）。**操作の前に要素を待つ**（Red を「要素が無い」の失敗にする）。サーバを呼ぶ操作は、操作の前の中継の完了件数 n から n + 1 になるのを待ち（`Act`）、終わりに予期しないダイアログが無いことを確かめる（`AssertNoDialog`）。DB の確認は、画面の操作の結果が DB に届いたか（届いていないか）を見る最小限（`TestData.GetOrder`・`GetUnitsInStock`）。

### 3.1 呼び出し元（一覧・詳細）

| ID | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SW-01 | 一覧_操作列と出荷更新ボタン | SC-ORD-01-I06（列 10）・B04・EV-ORD-108 | K の受注 2 件（a：未出荷・要求納期 `2198/12/31`＝「未出荷」、b：未出荷・要求納期 `2001/01/01`＝「納期遅延」） | 一覧を開く | `Ui.GridHeaders(dgvOrderList)` の先頭 10 件が受注 ID…状況・「操作」。a・b の行の 10 番目のセルが「出荷更新」（**読めれば**。読めないなら 38-1 に移し、この確認は外す。8 章 M1）。行の数 2。a・b の行の受注 ID・状況は変わらない（9 つの文字列。E2 の `Take(9)`） |
| SW-02 | 一覧_出荷済の行は出荷変更 | SC-ORD-01-B04・ORD-T2・DEC-ORD-50 | K の受注 2 件（c：出荷日 `2198/03/05`・要求納期 `2198/12/31`＝「出荷済」、d：出荷日 `2198/03/05`・要求納期 `2198/03/01`＝出荷が遅れた「納期遅延」） | 一覧を開く | c・d の行の 10 番目のセルが「出荷変更」（d は状況が「納期遅延」でも `ShippedDate` が NULL でないので。読めなければ 38-1 だけ。K9 は文字が読めるときだけ SW-02 が落とす） |
| SW-03 | 一覧_操作列の見出しは並べ替えない（`OrdTfSortTests.W3` の `TestCase("Ship")`） | EV-ORD-105 手順 2（操作は並べ替えの対象外） | K の受注 3 件 | 一覧を開く → 「操作」の見出しを押す | サーバが呼ばれない・並びが変わらない（W3 と同じ確かめ） |
| SW-04 | 一覧_出荷更新は行ごとに対象が違う | EV-ORD-108 入力（選択された行の `OrderID`） | K の受注 2 件 a・b（`Es` の形でなくてよい） | 一覧を開く → b の行の操作列のボタン | 窓 `OrdTfShip` が出て、`lblShipOrderId` = b の受注 ID（a ではない）。閉じる（`btnClose`）で終える |
| SW-05 | 一覧_出荷更新でダイアログが元画面の上に重なる | EV-ORD-108 手順 1・F-5・規約 38 回目の決定 2（`ShowDialog(this)`） | `Es` | 一覧を開く（検索し終えた一覧の行・メッセージ領域を覚える）→ ダイアログを開く | 窓 `OrdTfShip` が有効で出る。**元画面（`OrdTfList`）の窓も残り**（`App.Window("OrdTfList")` が非 null）、`IsEnabled == false`（モーダル）。元画面の一覧の行（o）・`btnMain1` の文字「検索」・`btnMain2`〜`btnMain5` の非活性・共通メッセージ領域が、開く前と同じ。ダイアログの `pnlFooter` の中に `btnMain1`〜`btnMain5` が 5 つ・`btnClose` はその外。プロセスは 1 つ |
| SW-06 | 詳細_出荷更新ボタン（TestCase：未出荷／出荷済） | SC-ORD-02-B03（画面上部・常時活性）・EV-ORD-205 | 受注 1 件（未出荷、または出荷日 `2198/04/05`。要求納期 `2198/12/31`。明細 1 行） | 詳細を開く | `btnShip` の文字「出荷更新」・活性（常時。出荷済でも）。`pnlFooter` の中に `btnShip` が無い。`btnShip` が `dgvDetailList` より上。**既存の `btnEdit`・`btnMain1`（削除）の活性は出荷日の有無のまま**（未出荷は活性・出荷済は非活性） |
| SW-07 | 詳細_出荷更新でダイアログが元画面の上に重なる | EV-ORD-205 手順 1・F-5・規約 38 回目の決定 2 | `Es` | 詳細を開く → ダイアログを開く | 窓 `OrdTfShip` が出る。元画面（`OrdTfDetail`）の窓が残り・無効。元画面の `lblOrderId` = o・`dgvDetailList` の行・`btnMain1` の文字「削除」・共通メッセージ領域が、開く前と同じ（ダイアログの `lblShipOrderId` とは別の窓の要素） |

### 3.2 表示（`EV-ORD-401`）

| ID | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SW-08 | 表示_未出荷 | EV-ORD-401 手順 1〜5・SC-ORD-04-I01〜I08・B01〜B03・規約 31 回目の決定 3・DEC-ORD-75（内訳の並び） | `Es 不足` | 一覧を開く → ダイアログを開く | `lblShipOrderId` = o・`lblShipCustomerName` = K の会社名・`lblShipStatus` =「未出荷」・`lblShipRequiredDate` = `2198/12/31`・`txtShippedDate` = 今日（`yyyy/MM/dd`）・`ddlShipVia` の選択 = S0 の会社名・`txtFreight` が数値 12.5（`12.50`・`12.5` どちらでもよい）。`dgvStockList` が 2 行（行の文字：P1：数量 3・現在庫数 10、P2：2・1）。**行の並びは P2（目印 `A`）、P1（目印 `M`）の順**（商品名の昇順。DEC-ORD-75・EV-ORD-401 手順 5-4。登録の順・ID の順の実装は落ちる）。`btnMain1` の文字「出荷確定」・活性、`btnMain2` が非活性、`btnMain3`〜`btnMain5` が非活性、`btnClose` が活性。ダイアログの共通メッセージ領域が空・3 つの `lbl…Error` が空 |
| SW-09 | 表示_未出荷で配送業者が未設定なら未選択 | EV-ORD-401 手順 5-2 | 未出荷の受注（`ShipVia` NULL。明細 1 行） | ダイアログを開く | `ddlShipVia` の選択が空白（先頭の項目） |
| SW-10 | 表示_配送業者の選択肢 | EV-ORD-401 手順 4・選択肢の構築・SC-ORD-04-I06（会社名の昇順）・手順 5-2・6-1（未選択を表す空白） | 配送業者 s1（会社名の目印 `Z`）・s2（`A`）、受注 1 件 | ダイアログを開く | `ddlShipVia` の項目の先頭が空白（1 件だけ）。s1・s2 の会社名があり、s2 が s1 より前 |
| SW-11 | 表示_出荷済 | EV-ORD-401 手順 6・SC-ORD-04-I05〜I08・B01・B02 | 受注（出荷日 `2198/04/05`・要求納期 `2198/04/01`＝「納期遅延」・配送業者 S0・送料 `7.25`。明細 1 行） | 一覧を開く → ダイアログを開く | `lblShipStatus` =「納期遅延」・`txtShippedDate` = `2198/04/05`・`ddlShipVia` の選択 = S0・`txtFreight` が数値 7.25。**`dgvStockList` が見えない**（UIA の木に無い）。`btnMain1` の文字「出荷情報を更新」・活性、`btnMain2`（「出荷取消」）が活性、`btnMain3`〜`btnMain5` が非活性、`btnClose` が活性 |
| SW-12 | 表示_出荷済で納期内は出荷済 | EV-ORD-401 手順 3・状況の判定・ORD-T7 | 受注（出荷日 `2198/03/05`・要求納期 `2198/12/31`） | ダイアログを開く | `lblShipStatus` =「出荷済」 |
| SW-13 | 表示_詳細から開いても同じ内容 | EV-ORD-205 手順 1・EV-ORD-401 | `Es 不足` | 詳細を開く → ダイアログを開く | SW-08 と同じ（`lblShipOrderId`・`lblShipStatus`・`txtShippedDate` が今日・`dgvStockList` が 2 行で P2・P1 の順・`btnMain1`「出荷確定」・`btnMain2` 非活性） |
| SW-14 | 表示_必須の印 | 共通仕様 4 節（必須は表示名の末尾に「＊」）・SC-ORD-04-I05〜I07 | `Es` | ダイアログを開く | `lblShippedDateCaption` =「出荷日＊」・`lblShipViaCaption` =「配送業者＊」・`lblFreightCaption` =「送料」（＊なし） |
| SW-15 | 表示_商品マスタに無い明細は内訳に出て、並びは DEC-ORD-75 | EV-ORD-401 手順 5-4・DEC-ORD-77・73・75・79 | 受注（未出荷。`Es` の形。配送業者 S0）に、P1（在庫 10・数量 3）と、消した商品 Za・Zb（数量 5・2。名前は `Za` < `Zb`）の明細。**P1・Zb・Za の順に登録**（Za・Zb を先に作り、名前のある商品が複数なら M を A より先に作る。登録の後に `DeleteProduct`） | 一覧を開く → ダイアログを開く | `dgvStockList` が 3 行で、**P1・Za・Zb の順**（商品名のある明細が先、商品マスタに無い明細は `ProductID` の昇順）。Za・Zb の行の商品名が `（商品マスタに無い：ID n）`、数量が 5・2、現在庫数が空。`btnMain1` が活性。**ダイアログの共通メッセージ領域は期待にしない**（DEC-ORD-79）。強調しないことは 38-3 |
| SW-16 | 表示_在庫が不足する行は強調する | EV-ORD-401 手順 5-4・SC-ORD-04-I08・規約 31 回目の決定 4（画素の相対比較） | `Es 不足`（P1：在庫 10・数量 3、P2：在庫 1・数量 2＝不足） | 一覧を開く → ダイアログを開く（窓を前面にし、選択行が無く、ほかの窓に隠れていないことを確かめる） | `dgvStockList` の P2 の行の背景色が P1 の行と違う（相対。色の値は決め打ちしない）。**隠れ・拡大率・選択色で揺れるときは、強調の画素を期待から外し 38-3 に戻す**（規約）。「不足でない行を強調しない」は、ダイアログを開く前に写し取った、元画面の一覧の強調していない行（o は未出荷で納期内）の色と、P1 の行の色が同じこと（相対。色の値は決め打ちしない） |
| SW-17 | 表示_消された受注は一覧へ ERR-NOTFOUND（一覧から） | EV-ORD-401 手順 1・ERR-NOTFOUND・F-4・DEC-ORD-51・52・規約（同時に当たるメッセージ） | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷） | 一覧で K を検索 → 次へ（「2 / 2 ページ」）→ 2 ページ目の先頭の行（i = 5）を確かめた後、テストがその受注を `DeleteOrder` → その行の操作列のボタン | 窓 `OrdTfShip` が残っていない（ダイアログ自身の UOC で初期化して `ERR-NOTFOUND` なら自分で閉じる作り〔5.3〕なので、開いてすぐ閉じる。親の結果の後に確かめる）。**一覧の共通メッセージ領域がエラー「対象のデータは存在しません。」の 1 行**。保持された一覧状態：`ddlCustomer` = K・`lblPageInfo` =「2 / 2 ページ」・`lblTotalCount` =「全 24 件」・一覧 4 行。プロセスは残る |
| SW-18 | 表示_消された受注は保持した一覧状態の一覧へ ERR-NOTFOUND（詳細から） | EV-ORD-401 手順 1・ERR-NOTFOUND・F-4・DEC-ORD-28・52・規約（同時に当たるメッセージ） | K の受注 25 件（上と同じ）。一覧で K を検索 → 次へ → 先頭行の受注 ID のリンクを押す（詳細。`btnShip` が活性） | テストがその受注を `DeleteOrder` → `btnShip` | 一覧の窓（`OrdTfList`）が出て、詳細の窓が無い。共通メッセージ領域がエラー「対象のデータは存在しません。」の 1 行。`ddlCustomer` = K・`lblPageInfo` =「2 / 2 ページ」・`lblTotalCount` =「全 24 件」・一覧 4 行。窓 `OrdTfShip` が出ていない |
| SW-19 | 表示_サービス論理名を引き継ぐ | 規約 32 回目の決定 7（遷移先の画面も、その論理名で呼ぶ）・規約 38 回目の決定 2（ダイアログ自身の UOC） | `Es`。クライアントは `ordTfWebApi`（中継）で起動 | 一覧を開く → 中継の受信件数 m を読む → ダイアログを開く（**ダイアログ自身の UOC の初期表示の B層の呼び出しが中継を通る**）→ 受信件数 n を読む → 確定の入力 → `btnMain1` | 開いた後、**受信件数が m + 1 以上**（初期表示が `ordTfInProcess` で呼ばれる作りは増えず落ちる）。ダイアログの `ddlTransmission` の選択の文字が、元画面と同じ（「ASP.NET WebAPI呼出（E2E 中継）」）。確定が閉じた後、**受信件数が n + 2**（確定 1 件と一覧の再検索 1 件が、どちらも中継を通る。ダイアログが `ordTfInProcess` で呼ぶ作りは、確定が中継を通らず n + 1 になって落ちる） |

### 3.3 確定（`EV-ORD-402`）

| ID | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SW-20 | 確定_未出荷から確定して一覧へ戻る | EV-ORD-402 手順 6・8・9・EV-ORD-108 手順 2・OD-T5・DEC-ORD-55・R4・R5 | `Es` | 一覧を開く → ダイアログを開く → 確定の入力 → `btnMain1` | **確認のダイアログが出ない**（`AssertNoDialog`）。窓 `OrdTfShip` が閉じる。一覧の共通メッセージ領域が情報「受注 ID nnn の出荷情報を更新しました。」の 1 行（nnn = o）。o の行：出荷日 `2198/05/01`・配送業者 = S1 の会社名・合計金額 `70.00`（小計 50.00 + 送料 20）・状況「出荷済」（操作列は「出荷変更」。読めれば）。DB：`GetOrder` の ShippedDate = `2198/05/01`・ShipVia = S1・Freight = 20.00・RowVersion = 2・P1 の在庫 = 7・P2 = 3 |
| SW-21 | 確定_詳細から確定すると詳細が最新になる | EV-ORD-402 手順 9・EV-ORD-205 手順 2・EV-ORD-201・DEC-ORD-78・規約（同時に当たるメッセージ） | `Es` | 詳細を開く → ダイアログを開く → 確定の入力 → `btnMain1` | ダイアログが閉じる。詳細のまま：`lblOrderId` = o。共通メッセージ領域が情報「受注 ID nnn の出荷情報を更新しました。」の 1 行。`lblShippedDate` = `2198/05/01`・`lblShipperName` = S1 の会社名・`lblFreight` = `20.00`・`lblStatus` =「出荷済」・**`btnEdit` が非活性・`btnMain1`（削除）が非活性**（DEC-ORD-78） |
| SW-22 | 確定_検証エラーはダイアログに留まり項目の直下に出る | EV-ORD-402 手順 1・ERR-VALIDATION・VAL-REQUIRED・VAL-NUMERIC・DEC-CMN-05 | `Es` | 一覧を開く → ダイアログを開く → `txtShippedDate` を空・`ddlShipVia` を空白・`txtFreight` に `-1` → `btnMain1`（`Invoke`） | 窓 `OrdTfShip` が残る。`lblShippedDateError`・`lblShipViaError`・`lblFreightError` がどれも空でない。**ダイアログの共通メッセージ領域が空**（項目単位は共通領域に出さない）。入力値が保持される（`txtFreight` = `-1`）。元画面の共通メッセージ領域が空。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 5 |
| SW-23 | 確定_送料の不正値（TestCase：`-1`／`abc`／`922337203685478`） | VAL-NUMERIC・DEC-CMN-05・DEC-ORD-56・DEC-ORD-103（整数 `922337203685477` を超えたら違反） | `Es` | ダイアログを開く → `txtShippedDate` に `2198/05/01`（初期値の今日は受注日 `2198/03/01` より前で `ORD-T3` の違反になるので、受注日以後の日付を入れて、送料の違反だけにする）→ `txtFreight` に各値 → `btnMain1` | `lblFreightError` が空でない。`lblShippedDateError`・`lblShipViaError` は空。窓が残る。DB：ShippedDate が NULL・RowVersion = 1（`922337203685478` でも DB の失敗にならず、違反で止まる） |
| SW-24 | 確定_出荷日が受注日より前は出荷日の直下 | VAL-DATE・ORD-T3・DEC-ORD-57 | `Es`（受注日 `2198/03/01`） | ダイアログを開く → `txtShippedDate` に `2198/02/28` → `btnMain1` | `lblShippedDateError` が「出荷日は受注日以降を指定してください。」。`lblShipViaError`・`lblFreightError` は空。ダイアログの共通メッセージ領域が空。窓が残る。DB：ShippedDate が NULL・P1 = 10 |
| SW-25 | 確定_出荷日の形式の違反（TestCase：`2198-05-01`／`2198/5/1`／`2198/02/30`／半角空白だけ） | VAL-DATE・VAL-REQUIRED・共通仕様 4 節（`yyyy/MM/dd`）・DEC-ORD-56 ①（空白だけは未指定）・規約 31 回目の決定 3 | `Es` | ダイアログを開く → `txtShippedDate` に各値 → `btnMain1` | `lblShippedDateError` が空でない（文言は期待にしない）。窓が残る。DB：ShippedDate が NULL・P1 = 10 |
| SW-26 | 確定_出荷日の上端 `9999/12/31` は通る | VAL-DATE・DEC-ORD-58（未来も受け付ける）・DEC-ORD-56 ① | `Es` | ダイアログを開く → `txtShippedDate` に `9999/12/31`、`ddlShipVia` で S1 → `btnMain1` | ダイアログが閉じ、一覧に完了の情報 1 行。DB：ShippedDate = `9999/12/31`・P1 = 7・P2 = 3 |
| SW-27 | 確定_検証エラーの後に直せば確定できる | EV-ORD-402 手順 1（入力値を保持して留まる）・6 | `Es` | ダイアログを開く → `txtShippedDate` を空にして `btnMain1`（エラー）→ `txtShippedDate` に `2198/05/01` → `btnMain1` | 1 回目：`lblShippedDateError` が空でなく、窓が残る。2 回目：ダイアログが閉じ、一覧の共通メッセージ領域が完了の情報。DB：ShippedDate = `2198/05/01`・P1 = 7 |
| SW-28 | 確定_直した項目のエラーは消える | ERR-VALIDATION・共通仕様 4 節・DEC-CMN-05 | `Es` | ダイアログを開く → `txtShippedDate` を空・`txtFreight` に `-1` → `btnMain1`（2 つの違反）→ `txtShippedDate` に `2198/05/01` → `btnMain1` | 2 回目：`lblShippedDateError` が空になり、`lblFreightError` は残る。窓が残る。DB：ShippedDate が NULL |
| SW-29 | 確定_在庫不足はダイアログに留まりエラーを出す | EV-ORD-402 手順 4-2・PRD-T5・ERR-BIZ・DEC-ORD-54・61・規約（同時に当たるメッセージ） | `Es 不足`（P2 の在庫 1・数量 2） | 一覧を開く → ダイアログを開く → `txtShippedDate` に `2198/05/01` → `btnMain1` →（テストが P2 の在庫を 5 にする `SetUnitsInStock`）→ もう一度 `btnMain1` | 1 回目：窓が残る。**ダイアログの共通メッセージ領域がエラー 1 行**で、「在庫が不足しています：」で始まり、P2 の商品名を含み、P1 の商品名を含まない（区切り・並びは見ない）。`txtShippedDate` = `2198/05/01`（入力が保持される）。内訳の在庫は期待にしない（DEC-ORD-54）。元画面の共通メッセージ領域が空。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 1。2 回目：ダイアログが閉じ、一覧に完了の情報。DB：P1 = 7・P2 = 3 |
| SW-30 | 確定_競合は最新を再表示する | EV-ORD-402 手順 3・ERR-CONFLICT・共通仕様 7 節・DEC-ORD-53 | `Es` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `txtShippedDate` に `2198/05/01`・`txtFreight` に `20` → `btnMain1` → 再表示された `txtShippedDate` に `2198/05/01` を入れ直し（**先に検証が走るので、日付を入れずに押す手順にしない**）→ `btnMain1` | 1 回目：窓が残る。ダイアログの共通メッセージ領域がエラー「他の利用者によって更新されています。最新の内容を読み込み直してください。」の 1 行。`txtFreight` が数値 99（最新）・`txtShippedDate` = 今日（入力した `2198/05/01` を捨てる）。DB：ShippedDate が NULL・P1 = 10・P2 = 5・RowVersion = 2。2 回目：ダイアログが閉じ、一覧に完了の情報。DB：ShippedDate = `2198/05/01`・Freight = 99.00 のまま〔入れ直した値は日付だけ。送料は最新の 99 を送る〕・P1 = 7・P2 = 3・RowVersion = 3 |
| SW-31 | 確定_他の利用者が先に出荷確定したら出荷済として再表示する | EV-ORD-402 手順 3・ERR-CONFLICT・DEC-ORD-53・60・OD-T5（在庫を二重に引かない） | `Es` | 一覧を開く → ダイアログを開く →（テストが `ShipOrder`）→ `txtShippedDate` に `2198/05/01` → `btnMain1` | 窓が残る。共通メッセージ領域が競合の文言のエラー 1 行。`lblShipStatus` =「出荷済」・`btnMain1` の文字「出荷情報を更新」・`btnMain2` が活性・`dgvStockList` が見えない。DB：P1 = 10・P2 = 5（引いていない）・RowVersion = 2 |
| SW-32 | 確定・取消_他の利用者が先に出荷を取り消したら未出荷として再表示し在庫を二重に動かさない（TestCase：確定／取消） | EV-ORD-402 手順 3・EV-ORD-403 手順 3・ERR-CONFLICT・DEC-ORD-53・60・OD-T5 | `Es 出荷済`（P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕） | 一覧を開く → ダイアログを開く（出荷済のモード）→ テストが `UnshipOrder`（P1 = 10・P2 = 5）→ `確定`：`txtShippedDate` を `2198/05/01` にして `btnMain1`／`取消`：`btnMain2`（`ButtonPress`）→ 確認「はい」 | 窓が残る。共通メッセージ領域が競合の文言のエラー 1 行。**未出荷のモードで再表示**：`lblShipStatus` =「未出荷」・`btnMain1`「出荷確定」・`btnMain2` が非活性・`dgvStockList` が見えて 2 行。DB：ShippedDate が NULL・RowVersion = 2・**P1 = 10・P2 = 5 のまま** |
| SW-33 | 確定_消されていたら一覧へ ERR-NOTFOUND | EV-ORD-402 手順 3・ERR-NOTFOUND・F-4・DEC-ORD-51・52・規約（同時に当たるメッセージ） | `Es` と、同じ K の受注 o2（未出荷。明細なし） | 一覧を開く → ダイアログを開く →（テストが `DeleteOrder`：o）→ `txtShippedDate` に `2198/05/01`（検証が先に走る）→ `btnMain1` | ダイアログが閉じる。一覧の共通メッセージ領域がエラー「対象のデータは存在しません。」の 1 行。`ddlCustomer` = K・`lblTotalCount` =「全 1 件」・o の行が無く o2 の行がある。DB：P1 = 10・P2 = 5 |
| SW-34 | 確定_出荷済の情報を更新する | EV-ORD-402 手順 5・6・SC-ORD-04-B01（出荷済は「出荷情報を更新」）・DEC-CMN-02 | 受注（受注日 `2198/03/01`・出荷日 `2198/04/05`・配送業者 S0・送料 `7.25`。明細 P1 数量 3〔在庫 7〕・P2 数量 2〔在庫 3〕）と、同じ K の明細なしの受注 n（合計金額 `0.00`） | 一覧を開く → ダイアログを開く → `txtShippedDate` に `2198/04/10`・`ddlShipVia` で S1・`txtFreight` に `30` → `btnMain1` | ダイアログが閉じ、一覧に完了の情報 1 行。一覧に n の行がある（合計金額 `0.00`）。DB：ShippedDate = `2198/04/10`・ShipVia = S1・Freight = 30.00・RowVersion = 2・**P1 = 7・P2 = 3 のまま** |
| SW-35 | 確定_一覧状態を保って一覧へ戻る | EV-ORD-108 手順 2・F-5・DEC-ORD-51・DEC-ORD-04・19・23 | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷。確定する 1 件だけ明細 1 行〔商品 P1・在庫 10・数量 1。足りる〕。ほかは明細なし） | 一覧で K を検索 → 次へ（「2 / 2 ページ」）→ 2 ページ目の 1 件のダイアログを開く → `txtShippedDate` に `2198/05/01`・`ddlShipVia` で S0 → `btnMain1` | 一覧が `ddlCustomer` = K・`lblPageInfo` =「2 / 2 ページ」・`lblTotalCount` =「全 25 件」・一覧 5 行。確定した受注の行の出荷日 = `2198/05/01`。DB：P1 = 9 |
| SW-36 | 確定_一覧から確定すると完了と 0 件の知らせが両方出る | 規約（同時に当たるメッセージ）・DEC-CMN-10・DEC-ORD-55・51・EV-ORD-101 手順 7 | `Es` | 一覧で K・出荷状況「未出荷」を検索（1 行）→ o のダイアログを開く → 確定の入力 → `btnMain1` | 未出荷の絞り込みのまま再検索されて 0 件：`ddlShippedStatus` =「未出荷」。**共通メッセージ領域が情報 2 行**（「受注 ID nnn の出荷情報を更新しました。」と「該当するデータがありません。」。順は問わない）。`lblTotalCount` =「全 0 件」。DB：ShippedDate が NULL でない |
| SW-37 | 確定_詳細から確定すると警告と完了の情報が両方出る | 規約（同時に当たるメッセージ）・DEC-ORD-55・EV-ORD-402・EV-ORD-205 手順 2・DEC-ORD-77・73 | `Es` ＋ 消した商品 Z の明細（単価 `100.00`・数量 1。`DeleteProduct`） | 詳細を開く → ダイアログを開く → 確定の入力 → `btnMain1` | ダイアログが閉じ、詳細のまま `lblStatus` =「出荷済」。共通メッセージ領域が 2 行：**警告「商品マスタに無い商品の明細があります。」が先、続いて情報「受注 ID nnn の出荷情報を更新しました。」**（エラー → 警告 → 情報の順） |
| SW-38 | 確定_送料が空なら 0 で確定する | DEC-ORD-01・SC-ORD-04-I07（必須でない） | `Es` | ダイアログを開く → `txtFreight` を空にして、確定の入力のほかの 2 つを入れる → `btnMain1` | ダイアログが閉じる。DB：Freight = 0（NULL でない）・ShippedDate = `2198/05/01`。一覧の o の行の合計金額 `50.00` |

### 3.4 取消（`EV-ORD-403`）

| ID | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SW-39 | 取消_確認して承認すると未出荷に戻る | EV-ORD-403 手順 1・5〜9・OD-T5・DEC-ORD-55・規約 37 回目の決定 1 | `Es 出荷済` | 一覧を開く → ダイアログを開く → `btnMain2`（`ButtonPress`）→ 確認 | 確認の本文が「出荷を取り消し、在庫を戻します。よろしいですか？」・ボタンが「はい」（`6`）「いいえ」（`7`）の 2 つだけ。「はい」でダイアログが閉じ、一覧に情報「受注 ID nnn の出荷を取り消しました。」の 1 行。行：出荷日が空・配送業者 = S0 の会社名（変えない）・状況「未出荷」（操作列は「出荷更新」。読めれば）。DB：ShippedDate が NULL・ShipVia = S0・Freight = 7.25・RowVersion = 2・P1 = 10・P2 = 5 |
| SW-40 | 取消_確認でいいえなら何もしない | EV-ORD-403 手順 1（取り消された場合は何もしない）・R4 | `Es 出荷済` | ダイアログを開く（中継の完了件数 n）→ `btnMain2` → 確認で「いいえ」 | 窓が残る。ダイアログの共通メッセージ領域・元画面の領域が空。**完了件数が n のまま**（サーバを呼ばない。固定 2 秒の後に 1 回確かめる）。DB：ShippedDate = `2198/04/05`・RowVersion = 1・P1 = 7・P2 = 3 |
| SW-41 | 取消_詳細から取り消すと詳細が最新になる | EV-ORD-403 手順 9・EV-ORD-205 手順 2・EV-ORD-201・DEC-ORD-78 | `Es 出荷済` | 詳細を開く → ダイアログを開く → `btnMain2` → 承認 | ダイアログが閉じ、詳細のまま：共通メッセージ領域が情報「受注 ID nnn の出荷を取り消しました。」の 1 行。`lblShippedDate` が空・`lblStatus` =「未出荷」・**`btnEdit` が活性・`btnMain1`（削除）が活性** |
| SW-42 | 取消_詳細から取り消した後の削除は競合しない | EV-ORD-403 手順 9・EV-ORD-205 手順 2（保持していた `RowVersion` も更新される）・EV-ORD-203 手順 4・DEC-ORD-78・22 | SW-41 の取消の後（詳細） ＋ 同じ K の o2（出荷済・明細なし。`NewPlainOrder`。削除の後に一覧が 0 件にならないように置く） | `btnMain1`（削除。`ButtonPress`）→ 確認「はい」 | 一覧の窓が出て、共通メッセージ領域が情報「受注 ID nnn を削除しました。」の 1 行（`ERR-CONFLICT` にならない）。DB に o が無い |
| SW-43 | 取消_競合は最新を再表示する | EV-ORD-403 手順 3・ERR-CONFLICT・DEC-ORD-53 | `Es 出荷済` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `btnMain2` → 承認 | 窓が残る。ダイアログの共通メッセージ領域が競合の文言のエラー 1 行。`txtFreight` が数値 99・`btnMain2` が活性（出荷済のまま）。DB：ShippedDate = `2198/04/05` のまま・P1 = 7・P2 = 3（戻していない）・RowVersion = 2 |
| SW-44 | 取消_消されていたら一覧へ ERR-NOTFOUND | EV-ORD-403 手順 3・ERR-NOTFOUND・DEC-ORD-51・52 | 出荷済の受注 o（K。`Es 出荷済` の形）と、同じ K の o2（出荷済・明細なし。`NewPlainOrder`。一覧に残る別の受注として使うだけ） | 一覧を開く → o のダイアログを開く →（テストが `DeleteOrder`：o）→ `btnMain2` → 承認 | ダイアログが閉じる。一覧の共通メッセージ領域がエラー「対象のデータは存在しません。」の 1 行。`ddlCustomer` = K・`lblTotalCount` =「全 1 件」 |
| SW-45 | 取消_入力欄の値を見ない | EV-ORD-403 入力（受注 ID・`RowVersion` だけ）・R6 | `Es 出荷済` | ダイアログを開く → `txtShippedDate` に `abc`・`txtFreight` に `-1` → `btnMain2` → 承認 | 検証の違反が出ない（3 つの `lbl…Error` が空）。ダイアログが閉じ、一覧に情報「受注 ID nnn の出荷を取り消しました。」。DB：ShippedDate が NULL・Freight = 7.25（入力の `-1` を使わない）・P1 = 10・P2 = 5 |

### 3.5 閉じる（`EV-ORD-404`）と再読み込み

| ID | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SW-46 | 閉じる_一覧は変更がなくても再読み込みする | EV-ORD-404 手順 1・2・F-5・EV-ORD-108 手順 2・DEC-CMN-17 | `Es`（合計金額 `62.50`） | 一覧を開く → ダイアログを開く（o の行の合計金額 `62.50`）→（テストが `BumpOrder`：送料 99）→ `btnClose` | ダイアログが閉じる。**確認が出ない**。o の行の合計金額 = `149.00`（再読み込みされた）。元画面の共通メッセージ領域が空。DB：ShippedDate が NULL・RowVersion = 2（`BumpOrder` の値のまま。閉じるで更新しない）・P1 = 10 |
| SW-47 | 閉じる_詳細は再読み込みする | EV-ORD-404 手順 2・EV-ORD-205 手順 2・EV-ORD-201・DEC-ORD-78 | `Es` | 詳細を開く → ダイアログを開く →（テストが `ShipOrder`）→ `btnClose` | ダイアログが閉じる。詳細のまま：`lblShippedDate` = 今日・`lblStatus` が「未出荷」でない・`btnEdit` が非活性・`btnMain1`（削除）が非活性。共通メッセージ領域が空 |
| SW-48 | 閉じる_詳細の再読み込みの後の削除は競合しない | EV-ORD-404 手順 2・EV-ORD-205 手順 2（`RowVersion` も最新）・EV-ORD-203 手順 4・DEC-ORD-22 | `Es`（未出荷） ＋ 同じ K の o2（未出荷・明細なし。削除の後に一覧が 0 件にならないように置く） | 詳細を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `btnClose` → `btnMain1`（削除）→ 承認 | 閉じた後：`lblFreight` = `99.00`（最新）。削除の後：一覧に情報「受注 ID nnn を削除しました。」（`ERR-CONFLICT` にならない）。DB に o が無い |
| SW-49 | 閉じる_一覧の条件・ページ・並べ替えを保って再読み込みする（入力欄の今の値でなく、実行した検索の条件） | EV-ORD-404 手順 2・F-5・共通の処理（一覧状態の保持）・DEC-ORD-51・04・19 | K の受注 25 件（i 番目 = `2198/01/01` + i 日。未出荷） | 一覧で K を検索 → 受注 ID の見出しを押す → 次へ（「2 / 2 ページ」）→ 一覧 5 行の受注 ID の並びを覚える → **検索を実行せずに** `txtOrderDateFrom` に `2198/02/01` を入れる → 2 ページ目の 1 件のダイアログを開く → `btnClose` | ダイアログが閉じる。`ddlCustomer` = K・`lblPageInfo` =「2 / 2 ページ」・`lblTotalCount` =「全 25 件」。一覧 5 行の受注 ID の並びが覚えた並びと同じ。**`txtOrderDateFrom` は `2198/02/01` のまま**（入力欄は触らない）で、一覧は入力欄の条件で絞られていない |
| SW-50 | 閉じる_保持したページが無くなっていたら最終ページ（一覧） | EV-ORD-404 手順 2・DEC-ORD-51・23・06 | K の受注 21 件（未出荷） | 一覧で K を検索 → 次へ（「2 / 2 ページ」。1 行）→ その 1 件のダイアログを開く →（テストがその受注を `DeleteOrder`）→ `btnClose` | ダイアログが閉じる。`lblPageInfo` =「1 / 1 ページ」・`lblTotalCount` =「全 20 件」・一覧 20 行・`txtPageNo` = 1。共通メッセージ領域が空（閉じるは受注を取得しないので `ERR-NOTFOUND` は出ない） |
| SW-51 | 閉じる_出荷状況で絞った一覧は同じ条件で再検索する | EV-ORD-108 手順 2（同じ条件で再検索）・EV-ORD-404 手順 2・DEC-ORD-51 | K の受注 3 件 a・b・c（未出荷） | 一覧で K・出荷状況「未出荷」を検索（3 行）→ a のダイアログを開く →（テストが `ShipOrder`：a）→ `btnClose` | 一覧が 2 行（b・c）。`lblTotalCount` =「全 2 件」。a の行が無い。`ddlShippedStatus` =「未出荷」 |
| SW-52 | 閉じる_入力は破棄され開き直すと初期値 | EV-ORD-404 手順 1（入力内容を破棄）・SC-ORD-04-I05〜I07・EV-ORD-401（初期化） | `Es` | 一覧を開く → ダイアログを開く → `txtShippedDate` に `2198/05/01`・`txtFreight` に `-1` → `btnMain1`（`Invoke`。`lblFreightError` が出る）→ `txtFreight` に `99` → `btnClose` → もう一度ダイアログを開く（順に 1. 入力 2. 押す 3. 送料を `99` に 4. 閉じる 5. 開き直す。`99` では `btnMain1` を押さない） | DB：ShippedDate が NULL・Freight = 12.50・RowVersion = 1・P1 = 10。開き直した `txtShippedDate` = 今日・`txtFreight` が数値 12.5。**3 つの `lbl…Error` とダイアログの共通メッセージ領域が空**（前の回のエラーが残らない。EV-ORD-401 の初期化） |
| SW-53 | 閉じる_窓の × で閉じても同じ（再読み込みする。確認なし） | F-5（閉じたとき）・EV-ORD-404・規約 38 回目の決定 2・R1・R8 | `Es` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ 窓 `OrdTfShip` を閉じる（`WindowPattern.Close`。× と同じ） | 確認のダイアログが出ない。ダイアログが閉じ、元画面の o の行の合計金額 = `149.00`。**クライアントのプロセスが残る**（元画面が操作できる）。DB：ShippedDate が NULL・RowVersion = 2 |
| SW-54 | 閉じる_詳細の再読み込みで受注が消されていたら一覧へ ERR-NOTFOUND（保持したページが無くなっていたら最終ページ） | EV-ORD-404 手順 2・EV-ORD-205 手順 2・EV-ORD-201・ERR-NOTFOUND・F-4・DEC-ORD-28・104・23・規約（同時に当たるメッセージ） | K の受注 21 件（未出荷。2 ページ目の 1 件が o） | 一覧で K を検索 → 次へ → o の受注 ID のリンクを押す（詳細）→ ダイアログを開く →（テストが `DeleteOrder`：o）→ `btnClose` | ダイアログが閉じ、一覧の窓が出て詳細の窓が無い。共通メッセージ領域がエラー「対象のデータは存在しません。」の **1 行だけ**（閉じるは更新しないので、ほかのメッセージは出ない）。`ddlCustomer` = K・保持したページが無くなったので `lblPageInfo` =「1 / 1 ページ」・`lblTotalCount` =「全 20 件」・一覧 20 行 |
| SW-55 | 確定・取消_再読み込みの前に受注が消されても古い完了メッセージが次の画面に残らない（TestCase：確定／取消） | EV-ORD-402 手順 9・EV-ORD-403 手順 9・EV-ORD-205 手順 2・EV-ORD-201・ERR-NOTFOUND・F-4・DEC-ORD-28・52・**91**・規約（同時に当たるメッセージ。当たらないメッセージは出さない） | `確定`：`Es` と、同じ K の受注 o2（未出荷。明細なし）。`取消`：`Es 出荷済` の o と、同じ K の o2（出荷済。同じ形） | 一覧で K を検索 → o の受注 ID のリンクを押す（詳細）→ ダイアログを開く → `確定`：確定の入力／`取消`：入力なし → **中継を止める**（`HoldMs = 3500`）→ `確定`：`btnMain1`／`取消`：`btnMain2` → 承認 → **B層の応答を受けた（`Proxy.Responded` が増えた）後・クライアントが戻る前に、テストが `TestData.DeleteOrder(o)`** → `HoldMs = 0` | ダイアログが閉じ、一覧の窓が出て詳細の窓が無い。**共通メッセージ領域がエラー「対象のデータは存在しません。」と、完了の情報（確定は「受注 ID nnn の出荷情報を更新しました。」、取消は「受注 ID nnn の出荷を取り消しました。」）の 2 行**（エラー → 情報の順）。`ddlCustomer` = K・`lblTotalCount` =「全 1 件」。**次に o2 の行の受注 ID のリンクを押す → o2 の詳細の共通メッセージ領域が空**（古い完了が残らない）。`btnBack` で一覧へ戻ると、共通メッセージ領域が空 |
| SW-63 | 確定_完了の知らせは一覧の次の操作の後に残らない（TestCase：検索／別のダイアログを開いて閉じる） | DEC-CMN-17（決定 1）・DEC-ORD-55・EV-ORD-108 手順 2・EV-ORD-102（同じ再検索） | K の受注 o・o2（`Es` の形。未出荷） | 一覧で K を検索 → o のダイアログを開く → 確定の入力 → `btnMain1`（一覧に完了の情報 1 行）→ `検索`：`btnMain1` を押す／`別のダイアログ`：o2 のダイアログを開いて `btnClose` | 一覧の共通メッセージ領域が**空**（前の完了の知らせを出さない）。o の行は出荷済のまま |

### 3.6 多重クリック・結線・失敗

| ID | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SW-56 | 出荷_確定の送信中の 2 回目の押下は送らない（ダイアログが残る道） | DEC-ORD-85・規約 31 回目の決定 2・EV-ORD-402・DEC-ORD-54 | `Es 不足`（P2 の在庫 1・数量 2。確定は在庫不足で止まりダイアログが残る） | 一覧を開く → ダイアログを開く → `txtShippedDate` に `2198/05/01` → 中継の受信件数 n・ACCESS ログの目印を取る → `HoldMs = 3500` → `btnMain1` を `ButtonPress` で押す → 1 回目の要求が中継に届いた（`Received` が n + 1）後にもう一度押す → `HoldMs = 0` | ダイアログが**残る**。ダイアログの共通メッセージ領域が在庫不足のエラー 1 行（「在庫が不足しています：」で始まり P2 の商品名を含む）。**受信件数 = n + 1**（固定 2 秒の後に 1 回確かめる。再検索は無い）。**`OrdTfShip` の `btnMain1` の `----->` と `<-----` の組がそろう（UOC が終わらずに残らない）。積まれた押下を待つのは、受信件数の前の固定 2 秒。積まれた 2 回目も基盤が UOC に入るので `----->` は 2 行になりうる。数えるのは中継の受信件数**。DB：ShippedDate が NULL・RowVersion = 1・P1 = 10・P2 = 1（変わらない）。**窓が残る道なので、抑止を外すと 2 回目が送られて受信件数が n + 2 になり落ちる**（窓が破棄される道は、積まれた 2 回目が捨てられて抑止を外しても落ちない。スキル `dialogs-and-navigation.md`） |
| SW-57 | 出荷_取消の送信中の 2 回目の押下は送らない（ダイアログが残る道） | DEC-ORD-85・規約 31 回目の決定 2・規約 37 回目の決定 1・EV-ORD-403・DEC-ORD-53 | `Es 出荷済` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99。取消は `ERR-CONFLICT` で止まりダイアログが残る）→ 受信件数 n・ログの目印 → `btnMain2` を押し（確認が出る）→ **`HoldMs = 3500` を掛けてから**確認で「はい」→ 取消の要求が中継に届いた（`Received` が n + 1）後に `btnMain2` をもう一度 `ButtonPress` で押す → `HoldMs = 0` | **確認のダイアログは 1 回だけ**（2 回目の押下で 2 つ目が出ない。`AssertNoDialog`）。ダイアログが残り、共通メッセージ領域が競合のエラー 1 行・`txtFreight` が数値 99。受信件数 = n + 「取消 1 件と、競合の再表示の `OrdTfShipInit` 1 件」（件数は段 2 で実測して書く。見込み n + 2）。`OrdTfShip` の `btnMain2` の `----->` と `<-----` の組がそろう（UOC が終わらずに残らない）。積まれた押下を待つのは、受信件数の前の固定 2 秒。数えるのは中継の受信件数。DB：ShippedDate = `2198/04/05` のまま・P1 = 7・P2 = 3・RowVersion = 2。**抑止を外すと 2 回目で確認が 2 つ出る・`----->` が 2 行になり落ちる** |
| SW-64 | 出荷_確定が成功する道で完了が 1 行・在庫を二重に引かない（閉じる道。K7 の対象にしない） | DEC-ORD-85・EV-ORD-402・OD-T5 | `Es` | 一覧を開く → ダイアログを開く → 確定の入力 → 中継の受信件数 n・ACCESS ログの目印を取る → `HoldMs = 3500` → `btnMain1` を `ButtonPress` で 2 回続けて押す（2 回目は 1 回目の要求が中継に届いた後）→ `HoldMs = 0` | ダイアログが閉じる（上限 15 秒）。一覧の共通メッセージ領域が完了の情報の **1 行だけ**（`ERR-CONFLICT` の行が無い）。**`OrdTfShip` の `btnMain1` の `----->` と `<-----` の組がそろう（UOC が終わらずに残らない）。積まれた押下を待つのは、受信件数の前の固定 2 秒。積まれた 2 回目も基盤が UOC に入るので `----->` は 2 行になりうる。数えるのは中継の受信件数**。中継の受信件数 = n + 2（確定 1 件と、一覧の再検索 1 件。固定 2 秒の後に 1 回確かめる）。DB：ShippedDate = `2198/05/01`・RowVersion = 2・P1 = 7・P2 = 3（在庫を二重に引かない） |
| SW-65 | 出荷_取消が成功する道で完了が 1 行・在庫を二重に戻さない（閉じる道。K7 の対象にしない） | DEC-ORD-85・規約 37 回目の決定 1・EV-ORD-403・OD-T5 | `Es 出荷済` | 一覧を開く → ダイアログを開く → 受信件数 n・ログの目印 → `btnMain2` を押し（確認が出る）→ **`HoldMs = 3500` を掛けてから**確認で「はい」→ 取消の要求が中継に届いた（`Received` が n + 1）後に、`btnMain2` をもう一度 `ButtonPress` で押す（確認が出ないこと）→ `HoldMs = 0` | **確認のダイアログは 1 回だけ**（2 回目の押下で 2 つ目が出ない。`AssertNoDialog`）。ダイアログが閉じ、一覧の共通メッセージ領域が取消の完了の情報の 1 行だけ。`OrdTfShip` の `btnMain2` の `----->` と `<-----` の組がそろう（UOC が終わらずに残らない）。積まれた押下を待つのは、受信件数の前の固定 2 秒。数えるのは中継の受信件数。受信件数 = n + 2。DB：P1 = 10・P2 = 5（13・7 ではない）・RowVersion = 2 |
| SW-58 | 出荷_出荷更新ボタンの送信中の 2 回目は送らない（TestCase：一覧の行のボタン／詳細の `btnShip`） | 規約 31 回目の決定 2（要求は 1 回）・EV-ORD-108・EV-ORD-205 | `Es` | 開く（受信件数 n）→ `HoldMs = 3500` → ボタンを `PostMessage` で押す（1 回目の要求が中継に届くのを待つ）→ もう一度押す → `HoldMs = 0` | 窓 `OrdTfShip` が **1 つだけ**開く。受信件数 = n + 1（初期化の 1 件）。ダイアログの `lblShipOrderId` = o。（初期表示の B層はダイアログ自身の UOC が呼ぶ。元画面は呼び出し中〔`ShowDialog` の間〕に積まれた 2 回目を `IsBusy` で捨てる）**2 回目の押下の後、固定 2 秒を待って 1 回確かめる**（SW-56 と同じ。積まれた 2 回目が後から送られるのを見落とさない）。**閉じる前に確かめる**（閉じると再検索で件数が増える） |
| SW-59 | 出荷_B層の呼び出しが結線を通る（TestCase：一覧の行のボタン／詳細の `btnShip`／ダイアログの確定／ダイアログの取消） | 規約 36 回目の決定 7・37 回目の決定 1・38 回目の決定 2・EV-ORD-108・205・402・403 | `Es`（取消は `Es 出荷済`） | ACCESS ログの目印を取る → 一覧の行のボタン／詳細の `btnShip`（ダイアログを開く）／確定／取消（`btnMain2`→承認）を行う。`ダイアログの初期表示`（**失敗を入れて確かめる**）：ACCESS ログの目印を取る → `FailNext = 1` → 一覧の行のボタンを押す（ダイアログの初期表示の B層の呼び出しが失敗する）→ 出た ThreadException のダイアログは手順として閉じる（ダイアログが残っていれば `btnClose`）。**確定・取消の成功の場合は、`HoldMs = 3500` を掛けた状態で、ダイアログが閉じた後の再検索の要求を中継が受けた（`Received` が確定・取消の要求の分より 1 つ増えた）時点で ACCESS ログを読み、元画面（`OrdTfList` または `OrdTfDetail`）の `btn…` の行で、`----->` に対応する `<-----` がまだ無いものが 1 つ以上ある（呼び出し中の UOC がある）ことを確かめる。止めを解いた（`HoldMs = 0`）後、その UOC が `<-----` で終わることを確かめる** | 同じコントロール名（接頭辞 `btn`）の `<-----`（成功の形）が出る：一覧の行のボタンは画面 `OrdTfList` の**隠しボタン**（`VisibleButtons` に無い名前）の `----->`・`<-----` の組が 1 組以上、詳細は画面 `OrdTfDetail` の `btnShip`、確定は `OrdTfShip` の `btnMain1`、取消は `OrdTfShip` の `btnMain2`。**閉じた後の再検索の B層の呼び出しも、元画面の UOC（`UOC_btn…`）の中**（再検索の要求の最中に呼び出し中の UOC があり、応答の後に終わる。**どの `btn…` の UOC かは契約にしない**。別の隠しボタンの UOC で再検索する作りも通る。再検索を `DoClick` の戻りの後〔UOC の外〕で行う作りは、その時点で呼び出し中の UOC が無いので落ちる）。隠しボタンの名前は契約にしない。**`ダイアログの初期表示`：初期表示の B層（`OrdTfShipInit`）は、ダイアログ自身の UOC（`UOC_FormInit`。規約 38 回目の決定 2）で行われるので、失敗は基盤が `Form_Load` の `[ERROR]` の `<-----` の形（`[ERROR]`・`<-----`・画面名 `OrdTfShip`・`Form_Load`）で ACCESS ログに出す。その行が 1 行以上出る**（元画面の UOC から直接呼ぶ作りは、失敗が元画面の隠しボタンの UOC で起き、`OrdTfShip`・`Form_Load` の `[ERROR]` が出ないので落ちる。成功の道では、基盤は `Form_Load` を `----->`・`<-----` の組で出さず 1 行だけ〔`Form_Load` の行は出る作りでも出る〕なので、成功の道の行の有無は判定に使わない） |
| SW-60 | 出荷_B層の呼び出しが失敗する（TestCase：一覧の行のボタン／詳細の `btnShip`／ダイアログの確定／ダイアログの取消／元画面の再検索の失敗／詳細の最新化の失敗） | 規約 36 回目の決定 7・規約 31 回目の決定 2（止めるのは呼び出しの間だけ。呼び出しが終われば、失敗も含め次の押下は受ける）・36 回目の決定 4（入力のある表の前例）・37 回目の決定 1・DEC-CMN-07（ダイアログの出方・文言は期待にしない） | `Es`（取消は `Es 出荷済`） | ログの目印・完了件数 → `FailNext = 1` → 各操作 → 出た ThreadException のダイアログを手順として閉じる（出なくても失敗にしない）→ （一覧の行のボタン・詳細の `btnShip` は）もう一度押す | **ACCESS ログに `[ERROR]` の終了の行**が出る（`UOC_ABEND` を通る。確定は `OrdTfShip` の `btnMain1`、取消は `btnMain2`。**一覧の行のボタン・詳細の `btnShip` は、失敗する呼び出しがダイアログの初期表示になる**ので、`[ERROR]` の `<-----`（画面 `OrdTfShip`・`Form_Load`）が 1 行以上出る。ShowDialog を通って元画面の UOC にも例外が届くか〔元画面の `[ERROR]` が増えるか〕は M10 で測るだけで、期待にしない。ダイアログが残るかは期待にしない〔DEC-CMN-07〕。残っていれば手順として `btnClose` で閉じる）。**一覧の行のボタン・詳細の `btnShip`：失敗の後に同じボタンを押すと、ダイアログが開く**（多重の旗が戻る。古い行の識別を残さない：同じ o が開く）。**確定・取消：DB が変わらない**（ShippedDate が元のまま・在庫が元のまま・RowVersion = 1）。いずれもプロセスは残る **元画面の再検索の失敗・詳細の最新化の失敗**：ダイアログを普通に開き、`FailNext = 1` にして `btnClose` で閉じる（閉じた後の元画面の B層が、元画面の UOC の `RunGuarded` の中で失敗する）。元画面の `[ERROR]` の `<-----`（一覧は隠しボタン、詳細は `btnShip`）が出る。ThreadException のダイアログを閉じた後、元画面が残っていれば、同じボタンを押すとダイアログが開く（多重の旗が戻る。規約 31 回目の決定 2・38 回目の決定 2）。元画面が残るか（詳細の最新化が失敗しても詳細に残るか）は期待にしない（DEC-CMN-07）。残っていれば、同じボタンでダイアログが開く。**確定・取消**：ダイアログが残っていれば、失敗の後の再押下が動く（確定は出荷日を空にして `btnMain1` → 要求が送られる〔`Received` + 1〕。取消は `btnMain2` → 確認が出る →「いいえ」）。 |

### 3.7 決定の結果のケース（SD-1 → 規約 38 回目の決定 1、SD-2 → DEC-CMN-20）

| ID | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| SW-61 | 閉じる_Esc で閉じても閉じると同じ | 規約 38 回目の決定 1（`CancelButton` = 閉じる）・F-5・EV-ORD-404 | `Es` | 一覧を開く → ダイアログを開く →（テストが `BumpOrder`：送料 99）→ `txtFreight` にフォーカス → Esc（`PostMessage` のキー） | `btnClose` と同じ：ダイアログが閉じ、元画面の o の行の合計金額 = `149.00`（再読み込み）、確認が出ない、DB は更新されない（RowVersion = 2 のまま） |
| SW-62 | 出荷_Enter で確定しない | 規約 38 回目の決定 1（DB を更新するボタンを `AcceptButton` にしない）・EV-ORD-402（確定の操作は `btnMain1`） | `Es` | ダイアログを開く（中継の受信件数 n）→ `txtShippedDate` に `2198/05/01` → Enter（`txtShippedDate` にフォーカス。キーは `SendMessage` でなく `PostMessage` で、フォーカスのある入力欄のハンドルに送る）→ 固定 2 秒 | サーバが呼ばれない（受信件数が n のまま）・ダイアログが残る・DB が変わらない（P1 = 10・ShippedDate が NULL）。**同様に `txtFreight` の Enter でも何も起きない** |
| SW-66 | 閉じる_詳細の完了の知らせは次の操作の後に残らない | DEC-CMN-20（決定 1。詳細の次の操作の応答に前の知らせを出さない）・EV-ORD-205 手順 2・EV-ORD-201・DEC-ORD-55 | `Es` | 詳細を開く → ダイアログを開く → 確定の入力 → `btnMain1`（詳細に完了の情報 1 行）→ もう一度ダイアログを開く → `btnClose` | 詳細の共通メッセージ領域が**空**（前の完了の知らせが無い）。`lblShippedDate` = `2198/05/01`・`lblStatus` =「出荷済」（再読み込みはされている） |

---

## 4. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| `ERR-DB`・`PRE-DB`・システム エラーの画面の動き | DEC-CMN-07（定めない）。ログ（`UOC_ABEND`）だけ SW-60 |
| `EV-ORD-403` 手順 4 の `ERR-BIZ`（「この受注は出荷されていません。」） | 画面の操作では起こらない（出荷済のモードは、`RowVersion` が一致する出荷済の行からしか作れず、アプリはどの更新でも `RowVersion` を進める）。B層の `OrdTfShipCancel_未出荷の受注はERR_BIZ` が持つ |
| 検証の全項目・在庫の加減算の値の細部・複数の不足の列挙・版数・廃番（DEC-ORD-98）・`UnitsInStock` が NULL（DEC-ORD-62）・`Products.RowVersion`（DEC-ORD-59）・状況の判定の境界 | B層が持つ（`OrdTfBusinessTests`。重ねて確かめない） |
| 出荷日の入力途中（DEC-CMN-14）・date 型・エンコード・処理中ダイアログ | Web 固有（1.7）。`TextBox` の入力に入力途中が無い |
| 取消の確認の文言の「タイトル」・ボタンの文字（「はい(Y)」） | 仕様に無い（期待にしない）。本文と、ボタンの数・AutomationId（6・7）だけ |
| 内訳の強調の色の値・ボタン列の見た目・ダイアログの位置・大きさ・タブ順 | 目で見る確認（7 章） |
| 出荷更新ボタンのダブルクリック（実際のマウスの 2 回押下） | 目で見る確認 38-6（E2E は `PostMessage` の 2 回で SW-58 が代える） |
| `SC-ORD-05`（帳票）・`SC-SHP-04`（出荷追跡）からの表示・WCF（`protocol="4"`）・Web の E2E・ケース 1〜3・B層の変更 | 範囲外（対象の仕様） |
| 一覧・詳細の既存のケースの期待 | 変えない（1.4 の E2 の 1 件を除く） |

---

## 5. 決定

### 5.1 仕様の決定（人に上げる。1 件）

**SD-1 出荷ダイアログのキー（Enter・Esc）**

**決定：2（GO。決めた者：代行）。規約「WindowsForms」38 回目の決定 1 として入った**（Esc だけ「閉じる」＝`CancelButton`。Enter は何もしない＝DB を更新するボタンを `AcceptButton` にしない）。影響ケースは SW-61・SW-62（3.7。作る）。以下は上げたときの記録。

| 項目 | 内容 |
| --- | --- |
| 仕様の ID | `SC-ORD-04`・`EV-ORD-402`・`403`・`404`（キーの定めは画面定義書・イベント仕様書・決定記録のどこにも無い）。規約「WindowsForms」に、ダイアログのキーの定めも無い |
| 問い | 出荷ダイアログで、Enter キー・Esc キーを押したとき、何が起きるか（確定は確認が無く、在庫を動かす。`EV-ORD-402` に確認の手順が無い）。受注一覧のページ番号の入力欄は、検索の既定ボタンを置かず、Enter が検索に取られない作りにした（31 回目） |
| 選択肢 | 1. **どちらも割り当てない**（Enter も Esc も何もしない。既定ボタン・取消ボタンを置かない） ／ 2. **Esc だけ「閉じる」**（`btnClose` と同じ。再読み込みあり・確認なし）。Enter は何もしない ／ 3. **Esc は「閉じる」、Enter は主ボタン**（未出荷は「出荷確定」、出荷済は「出荷情報を更新」。確認なしで在庫を動かす） ／ 4. **定めない**（実装に任せ、テストの期待にしない） |
| 各選択肢の結果 | 1：キーでは何も起きない（マウスで押す）。誤操作で在庫が動かず、ダイアログも閉じない。2：Esc で閉じる（Windows の標準的なダイアログの作法）。入力は破棄されるが、閉じる・窓の ×（R8）と同じで、DB は更新しない。Enter では在庫が動かない。3：入力欄で Enter を押すと在庫が動く（誤操作の結果が重い）。4：期待が無い。実装が 3 を選ぶと、利用者が Enter で在庫を動かせる |
| 推奨と理由 | **2**。Esc の「閉じる」は DB を更新せず（`EV-ORD-404`）、窓の ×・閉じると同じ結果で、利用者の標準の期待に合う。Enter に確定を割り当てると、確認が無いので誤操作の結果（在庫の引き落とし）が重く、`EV-ORD-402` が確認を置かなかったのは、確定の押下を意図した操作と見るため。一覧が既定ボタンを置かない前例（31 回目）とも合う。4 は、在庫を動かす画面の誤操作を実装任せにするので採らない |
| 記録先 | Windows Forms の作り方（キーの割り当ては Windows Forms 固有。Web には当たらない）なので、**規約「WindowsForms」**（`cmn-framework.md`）。利用者に見える振る舞いなので、人の答えを待つ |
| 影響するケース | 答えが 2：SW-61・SW-62。答えが 1：SW-62（Esc は何もしないことは確かめない）。答えが 3：SW-61 と「Enter で確定する」（別に起こす）。答えが 4：どちらも作らない |

**SD-2 受注詳細に出ている操作の結果の知らせを、詳細での次の操作の後に残すか**

**決定：1（GO。決めた者：代行）。決定記録 DEC-CMN-20（仕様 1b9cfe8 の `LLD/Decisions/Common.md`）として入った**（消す。次の操作の応答では、その知らせを出さない。出すのは、その操作の結果に当たる知らせだけ）。影響ケースは SW-66（3.7。作る）。以下は上げたときの記録。

| 項目 | 内容 |
| --- | --- |
| 仕様の ID | `EV-ORD-205` 手順 2（ダイアログが閉じた後に `EV-ORD-201` を実行して詳細を最新化する）・`EV-ORD-402`・`403` 手順 8・9・DEC-ORD-55・DEC-CMN-17 |
| 問い | 詳細で出荷を確定・取消すると、詳細の共通メッセージ領域に完了の情報が出る。その後、同じ詳細で出荷ダイアログをもう一度開いて閉じる（`EV-ORD-201` の再読み込み）と、前の完了の知らせは残るか。DEC-CMN-17 が決めているのは**一覧**での次の操作の後で、詳細は本文にも決定記録にも無い |
| 選択肢 | 1. 消す（詳細の共通メッセージ領域に、前の完了の知らせを出さない。DEC-CMN-17 と同じ） ／ 2. 残す（次の操作の後も出し続ける） ／ 3. 定めない（実装に任せ、テストの期待にしない） |
| 各選択肢の結果 | 1：再読み込みの後の領域は、その再読み込みの結果に当たる知らせ（警告など）だけになる。2：完了の知らせが、利用者が別の操作をした後も残り、古い知らせと今の状態が食い違いうる。3：期待が無い |
| 推奨と理由 | **1**。DEC-CMN-17 の理由（操作の結果の知らせは、その操作の応答で一度出せば足り、次の操作の応答に出し続けると今の状態と食い違う）が、詳細にもそのまま当たる。一覧と詳細で知らせの扱いが分かれる理由が仕様に無い |
| 記録先 | 仕様の決定記録。**`LLD/Decisions/Common.md`**（DEC-CMN-17 は共通の決定で、一覧に限った対象を詳細へ広げる決定なので、DEC-CMN-17 の隣に書くのが合う。`Orders.md` に書くなら DEC-ORD-91 の隣） |
| 影響するケース | 答えが 1・2：SW-66（予約。作らない）＝詳細で確定（完了の知らせ）→ もう一度ダイアログを開いて閉じる → 詳細の共通メッセージ領域を見る（1：空／2：完了の知らせが残る）。答えが 3：作らない。今の SW-47 は空の状態から始まるので、この問いを確かめていない |

### 5.2 規約への追記（規約「WindowsForms」38 回目の決定 2 として入った。作業ツリー。未コミット）

上げた K-1（ダイアログ〔子画面〕の作りと、閉じた後の元画面の再検索・最新化）・K-2（一覧の行ごとの操作＝ボタン列と隠しボタン）・K-3（`ShowDialog` も UOC の中で行う）は、すべて規約に入った（**規約 38 回目の決定 2**。ケースの根拠はこれで引く）。代行の添えで、**子画面の中の B層の呼び出し（初期表示・確定・取消など）は子画面自身の UOC で行い、元画面の UOC から子画面の B層を直接呼ばない**が入った（5.3 に反映）。

### 5.3 実装の決定（計画に書く。人に上げない）

- ダイアログの結果の受け渡し：`OrdTfShip` に、閉じた理由（閉じる／確定・取消の成功〔完了メッセージ〕／`ERR-NOTFOUND`〔エラー〕）を持つ公開のプロパティを置き、元画面が `ShowDialog` の戻りの後で読んで再検索・最新化する（一覧：`DoSearchRetained` に先に出す知らせを渡す。詳細：`OrdTfDetail` の B層を呼んで `ShowDetail`。`ERR-NOTFOUND` なら `OrdTfState.Pending` に積んで `OrdTfList` へ切り替える）。
- **`OrdTfShipInit` は、ダイアログ自身の UOC（`UOC_FormInit`。子 Form の結線）で呼ぶ**（規約 38 回目の決定 2。元画面の UOC から子画面の B層を直接呼ばない）。元画面は、行の識別（受注 ID）と元画面の種類をダイアログのコンストラクタに渡して `ShowDialog` するだけ。**`ERR-NOTFOUND` のときの扱い**：ダイアログは `UOC_FormInit` で `ERR-NOTFOUND` を受けたら、結果の公開プロパティに「`ERR-NOTFOUND`＋エラーの文言」を置いて自分を閉じる（開いてすぐ閉じる。`DialogResult` を設定する）。元画面は `ShowDialog` が戻った後の UOC の中で、それを読んで、一覧は保持した一覧状態で再検索しながらエラーを共通メッセージ領域に出し（DEC-ORD-51・52）、詳細は `OrdTfState.Pending` に積んで一覧へ切り替える（DEC-ORD-28・52）。競合の再表示（DEC-ORD-53）は、ダイアログ自身が B層（`OrdTfShipInit`）を呼ぶ。
- 一覧：操作列の幅・窓の広さ（1.4 E6）、表示名の行ごとの切り替え、`CellContentClick` で `e.ColumnIndex` が操作列のとき隠しボタンへ。`SortableColumns` に入れない。
- 詳細：`btnShip` を `btnEdit` の下（画面上部）に置く。`UOC_btnShip_Click` で `RunGuarded`。
- ダイアログ：`UOC_btnMain1_Click`＝`RunGuarded(DoSave)`、`UOC_btnMain2_Click`＝`IsBusy` なら捨て、確認 → B層（`RunGuarded`）。`btnClose` と窓の ×（`FormClosing`）は B層を呼ばず閉じるだけ。モードの切り替え（キャプション・活性・内訳の表示）は 1 つの表示の関数にまとめ、競合の再表示（DEC-ORD-53）も同じ関数を通す。
- `OrdTfDetail.cs` の BOM の 2 重の修正（0 章）。ソースは新規・書き直しなので UTF-8 BOM を 1 つ。

---

## 6. 壊す確かめの案（段 2 で、最初から通るケースがあれば、実装を 1 か所ずつ一時的に壊して失敗を確かめる。段 4 の承認の後にも行う。`TESTING.md` 4）

落ち方の例（`But was:` など実際の値）は、段 2・段 4 で流して書く。**戻したファイルの更新時刻を今にしてから組み直す**。

| # | 壊す箇所（案） | 落ちるはずのケース |
| --- | --- | --- |
| K1 | 確定・取消の成功の後に、元画面を再検索・最新化しない（完了メッセージだけ） | SW-20・SW-21・SW-39・SW-41 |
| K1b | 閉じた後（閉じる・窓の ×）に、元画面を再検索・最新化しない | SW-46・SW-47・SW-53 |
| K19 | 閉じた後の再検索を UOC の外（`DoClick` の戻りの後）で行う | SW-59 |
| K20 | 完了の知らせを、一覧の次の操作（検索・別のダイアログの閉じた後の再検索）の後も出し続ける | SW-63 |
| K21 | ダイアログの初期表示の B層を、元画面の UOC から直接呼ぶ（ダイアログ自身の UOC で呼ばない） | SW-59（初期表示の失敗）・SW-60 |
| K22 | 確定ボタン（btnMain1）を `AcceptButton` にする | SW-62 |
| K23 | 閉じるボタンを `CancelButton` にしない | SW-61 |
| K24 | 詳細の再読み込みで、前の完了の知らせを残す | SW-66 |
| K2 | 一覧の再検索で、保持した条件でなく入力欄の今の値で検索する | SW-49 |
| K3 | 一覧の再検索で、ページを 1 に戻す／保持したページが無いときに空の一覧にする | SW-35・SW-49・SW-50 |
| K4 | 詳細の最新化で、保持する `RowVersion` を更新しない | SW-42・SW-48 |
| K5 | 取消の確認を省く／確定に確認を出す | SW-39・SW-40／SW-20 |
| K6 | 取消の「いいえ」でも B層を呼ぶ | SW-40 |
| K7 | 多重クリックの抑止（`IsBusy`・`RunGuarded`）を確定・取消・出荷更新ボタンから外す | SW-56・SW-57（窓が残る道）・SW-58（一覧の行のボタンだけ。詳細の `btnShip` はモーダルの間に 2 つ目の窓が開かず、抑止を外しても観測できる結果が変わらないので数えない）（SW-64・SW-65 は閉じる道なので落ちるとは限らない。落ちるものとして数えない） |
| K8 | モードを常に未出荷にする（`ShipIsShipped` を見ない）／出荷済のとき内訳を隠さない | SW-11・SW-31 |
| K9 | 出荷変更の判定を状況の文字（「出荷済」）にする（DEC-ORD-50） | SW-02（d の行） |
| K10 | 不足行の強調を付けない／すべての行に付ける | SW-16 |
| K11 | 競合のとき入力を残す／最新に再表示しない／モードを替えない | SW-30・SW-31・SW-32 |
| K12 | `ERR-NOTFOUND` の戻り先を保持した一覧状態でなく既定の一覧にする／エラーを出さない | SW-17・SW-18・SW-33・SW-44・SW-54 |
| K13 | 窓の × を閉じると別扱いにして再読み込みしない | SW-53 |
| K14 | ダイアログが既定の論理名（`ordTfInProcess`）で B層を呼ぶ | SW-19・SW-64（期待の行〔受信件数 n + 2〕で落ちる）。SW-55（`Proxy.Responded` が増えるのを待つ）・SW-56（`Received` が n + 1 になるまで待つ）は、手順の待ちの時間切れで落ちる。期待の行で落ちるものとして数えない |
| K15 | 完了メッセージをダイアログの領域に出し、元画面に出さない／再読み込みの結果（0 件・警告）を上書きする | SW-20・SW-36・SW-37・SW-55 |
| K16 | 取消で入力欄の検証を行う | SW-45 |
| K17 | 隠しボタンを経由せず、`CellContentClick` から B層を直接呼ぶ | SW-59 |
| K18 | 失敗のとき多重の旗を戻さない（`finally` を外す） | SW-60（元画面の再検索・最新化の失敗。確定・取消の再押下） |

---

## 7. 目で見る確認（38-x。`docs/plan/test3-testfirst-OrdTf-visual-check.md` に足す案。段 1 では一覧そのものは直していない）

「38 回目：出荷ステータス更新ダイアログと、一覧・詳細からの呼び出し（ケース 5。WSClientWin_sample）」の節として、次を足す案（準備は 31 回目と同じ。**保存・確定・取消は、見るためだけにテストが作った受注か、Northwind2 の受注なら押さずに閉じる**）。

| ID | 見るもの | 期待 |
| --- | --- | --- |
| 38-1 | 受注一覧の操作列（10 列目）：見出し「操作」・各行のボタンの見た目・「出荷更新」「出荷変更」の表示（出荷済・出荷が遅れた行）・横スクロールが出ないか・窓の広さ | ボタンと分かる見た目で、行ごとの表示名が合い、列が見切れない。押すとその行の受注のダイアログが開く。**操作列の文字が UIA で読めなかった場合は、SW-01・SW-02 の文字の確認をここへ移す** |
| 38-2 | ダイアログの見た目：位置（元画面の中央）・大きさ・項目の並び・ラベルの重なり・必須の「＊」・未出荷と出荷済の違い（出荷済は内訳が無く、余白が崩れない）・フッタの 5 つのボタンと下部の「閉じる」・窓の最大化・最小化の有無・タスクバーに出ないか | 元画面の上に重なり、元画面が見えたまま。項目が重ならず、出荷済で内訳の場所が空いても崩れない |
| 38-3 | 在庫引落の内訳：在庫が不足する行の強調（色・文字の読みやすさ）、商品マスタに無い明細の行（「（商品マスタに無い：ID n）」・在庫が空・**強調しない**）、不足でない行は強調しない | 不足の行だけ背景が違い、文字が読める。商品マスタに無い行は強調されない。**SW-16 が揺れて外れた場合の代え** |
| 38-4 | 取消の確認（文言・「はい」「いいえ」）と、確認を出している間のダイアログの状態（元画面・ダイアログとも反応しない）。**アクセスログの実行時間に確認の待ちが入る**（受け入れる。37 回目の決定 1）ことの確認 | 文言が仕様どおり。「いいえ」で何も変わらない |
| 38-5 | ダイアログを開いている間、元画面を押せない（クリックしても反応しない）。窓の ×・閉じる・Esc（規約 38 回目の決定 1。`CancelButton`）で閉じると、元画面が最新になる | モーダルで、閉じ方によらず元画面が再読み込みされる |
| 38-6 | 出荷更新ボタン（一覧の行・詳細）を**素早く 2 回押す**（ダブルクリック） | ダイアログが 1 つだけ開き、エラーのダイアログが出ない（E2E は `PostMessage` の 2 回で SW-58 が代える） |
| 38-7 | 一覧から確定・取消した後の一覧（出荷日・配送業者・合計・状況・「出荷変更」の表示）と、詳細から確定・取消した後の詳細（出荷日・状況・「編集」「削除」の活性）。詳細の「出荷更新」の位置（画面上部で「編集」と重ならない） | 最新になる。ボタンが重ならない |
| 38-8 | 出荷日・送料の違反の文（項目の直下）：違反の文が項目と重ならず、ほかの項目の下にはみ出さない。違反を直すと消える | 重ならず、見やすい |

---

## 8. 段 2 の確かめ方（予定）と、実測する項目

- **Red**：新しい E2E を流し、アサーション（要素が無い・期待と違う）で失敗することを確かめる。ビルドが通り、画面を開ける最小の土台（`OrdTfShip` の Form・一覧の操作列・詳細の `btnShip` は、**要素なし**）を先に置く。**既存の E2E が土台で壊れないこと**（一覧の操作列を要素なしで置く＝列を足さない。ダイアログの Form は閉じるだけ）を、影響するクラス（一覧・詳細の既存のクラス）を流して確かめる。
- **実測する項目**（結果で、本仕様の期待を直す。直したら承認を受け直す）：
  - **M1** 一覧に `DataGridViewButtonColumn` を足したとき、(a) 行の値（`LegacyIAccessible.Value`）に操作列のボタンの文字が `;` 区切りで入るか（入るなら E3 は変更なし。入らないなら `Ui.GridRows`・`GridRowElements` の列数をデータ列の数にする）、(b) 行の 10 番目のセルの文字が読めるか（読めなければ SW-01・SW-02 の文字の確認を 38-1 へ）、(c) ボタンのセルの `BoundingRectangle` の中心を `PostClick` して `CellContentClick` が起きるか。
  - **M2** 1000 px を超える列の合計で横スクロールが出るか／窓を広げれば出ないか（E6）。
  - **M3** 子 Form が `ShowDialog` で開いている間の UIA：**開いている間の `OrdTfShip` が、デスクトップの直下に出るか、元画面の子孫に出るかを実測する**（`MessageBox` は子孫に出る）。否定の確かめ（出ていない・閉じた）と `Dispose`（M4）は、開いている間に見つかると確かめた探し方（最上位の窓とその子孫を探す）を使う。**その探し方で、SW-04 の「出る」が通ることを先に確かめる**。元画面の `IsEnabled == false`・`App.Window` で読めるか（SW-05・SW-07）も測る。
  - **M4** ダイアログが開いたままの `ClientApp.Dispose`（先に `OrdTfShip` を閉じる必要。M3 の探し方で探す）。
  - **M8** K7 で（`IsBusy`・`RunGuarded` を外して）、**窓が残る道のケース（SW-56・SW-57・SW-58〔一覧の行のボタンだけ。詳細の `btnShip` はモーダルの間に 2 つ目の窓が開かず、抑止を外しても観測できる結果が変わらないので数えない〕）が落ちること**を確かめる。結果は 10.2（SW-56・57・58〔一覧〕は落ち、SW-58〔詳細〕は通った）（SW-64・SW-65 は閉じる道なので落ちるとは限らず、数えない）。
  - **M5** ダイアログの上の確認（`MessageBox`）が `FindDialog()` で見つかるか・`PostMessage` で押せるか（子 Form の中のボタン）。
  - **M6** 窓の × の模擬（`WindowPattern.Close`）がモーダルの子 Form に効くか（SW-53）。
  - **M7** 内訳の `dgvStockList`（小さい表）の画素の読み（SW-16）。揺れたら 38-3 に戻す。
  - **M9** SW-59・SW-57 ほかの受信件数の増え方（確定・取消・競合の再表示・再検索の数）を段 2 で実測し、表の件数（n + 1・n + 2 など）を確定させる。SW-56・SW-64・SW-65・SW-19 の件数も同じ。
  - **（段 2 で取り入れた補助）** 多重・失敗のケース（SW-56〜SW-60・SW-64・SW-65）は、押す前に中継へほかの要求が残っていないこと（受信件数と完了件数が等しいこと）を手順で待つ（`WaitProxyIdle`。レビュー役の任意の提案）。
  - **M10** ACCESS ログの行の形：ダイアログ自身の UOC（`UOC_FormInit`）が成功したとき、基盤は `Form_Load` を `----->`・`<-----` の組でなく 1 行だけ出す（実測のログ `ACCESS_2CS.2026-12-18.log` で確認済み）。失敗したときは `[ERROR]`・`<-----`・画面名・`Form_Load`・`0,0,other Exception` の形（`BaseControllerWin.Form_Load`）。SW-59（初期表示の失敗）・SW-60 で `OrdTfShip`・`Form_Load` の `[ERROR]` の行が出ること、ShowDialog を通って元画面の UOC にも例外が届くか（元画面の `[ERROR]` が増えるか。期待にしない）、ダイアログの `Load` で `ERR-NOTFOUND` のとき自分を閉じる作りが UIA の窓に残らないこと（SW-17・SW-18）を測る。
- **補助（足すだけ。既存の呼び出しは変えない）**：`OrdTfTestBase`：ACCESS ログの `Form_Load` の行（`AccessRe` は `btn` で始まるコントロール名しか拾わない）を拾い、`[ERROR]` の `<-----` の画面名・コントロール名を読む補助、`VisibleButtons` に `"btnShip"`・`"btnClose"`、`HeaderText` に `{ "Ship", "操作" }`、一覧の行のボタンを押す返事（`ShipButtonPress(orderId)`）、ダイアログ用の窓の取り方・読み取り（`ShipWindow`・`ShipField`・`StockRows`・`ShipErrors`）、`FillShip(date, via, freight)`。`ClientApp`：`Window(name)` を有効かを問わない読みに使う・`Dispose` で `OrdTfShip` を先に閉じる。**足した補助が、既存のテストの結果を変えないこと**を、既存のクラスを流して確かめる。
- **件数**：流しの前後に `db-counts.ps1`。始めと違えば止まって報告。
- **段 2 の流し**：足した・変えたテストのクラス（`OrdTfShip*Tests` の 4 つ、`OrdTfScreenTests`・`OrdTfSortTests`・`OrdTfDetailScreenTests`）と、補助を使うクラス（影響する一覧・詳細のクラス）。1 クラス 1 回 2 分ほどに `--filter` で分け、合計が `--list-tests` と一致することを確かめる。

---

## 9. 段 1 の調べの記録

- 仕様のクローン：`C:\Users\daisukenishino\OTR\NorthwindDbSampleSpec`、`proxy/ord-management`、`1b9cfe8`（5c92f0d から DEC-CMN-20 の追加だけ。読むだけ。切り替え・コミットなし）。
- 読んだ実コード（HEAD 520a4e0）：`OrdTfList.cs`・`OrdTfDetail.cs`・`OrdTfBaseForm.cs`・`OrdTfState.cs`・`OrdTfBusiness.cs`（ShipInit・ShipSave・ShipCancel）・`OrdTfReturnValue.cs`・`E2ETests` の `OrdTfTestBase`・`TestData`・`Ui`・`ClientApp`・`CountingProxy`・`OrdTfScreenTests`・`OrdTfSortTests`・`OrdTfDetailScreenTests`・`OrdTfHiddenBtnTests`・`OrdTfClearMessageTests`。
- 件数（段 1 の始め）：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`（始めの値と同じ）。E2E は流していない。`WSClientWin_sample.exe`（PID 13176。人が開いたもの）が残っていた。ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`）は無かった。

---

## 10. 段 2 の実測の結果（M1〜M10。2026-12-18 17:26〜18:16）

Red は、実装が無い状態（操作列・`btnShip`・ダイアログの中身が無い）で流して確かめた。実測 M1〜M4・M6 は、**一時の試作**（一覧に `DataGridViewButtonColumn` を足し、押すと空のダイアログ `OrdTfShip`〔`lblShipOrderId`・`btnClose` だけ〕を `ShowDialog(this)` で開く。測った後に戻した）で行った。

| M | 結果 | 仕様への影響 |
| --- | --- | --- |
| M1 | (a) 行の値に操作列のボタンの文字が `;` 区切りで入る（10 要素）。(b) 10 番目のセルの文字が読める（「出荷更新」「出荷変更」）。(c) セルの中心への `PostClick` で `CellContentClick` が起き、ダイアログが開く。試作で、既存の `Q1`・`I2`・`Q10`（画素）と SW-01・SW-02 が通った（1.4 の E3 の危険は起きない。`Ui.GridRows` は直さない）。 | SW-01・SW-02 の文字の確認は読める。38-1 へ移さない |
| M2 | 窓の既定（1000 × 760）で、一覧の 10 番目の見出しは X = 1412〜1502 で、一覧（X = 460〜1460）の右端を越える（横スクロールが出る）。中心 1457 は一覧の中に入るので押せたが、ぎりぎり。 | 1.4 E6 のとおり、段 4 で一覧の窓を広げる（`ClientSize` 1100 前後）。列 0〜8 の幅は変えない |
| M3 | **開いている間の `OrdTfShip` は、デスクトップの直下に出ない**（直下の子は `OrdTfList` だけ）。**元画面（`OrdTfList`）の子孫に出る**（`FindNestedWindow` で見つかる。有効）。元画面は `IsEnabled == false`。 | 2.3 の探し方（最上位の窓とその子孫）が必要。`ClientApp.Window`・`UsableWindow`・`Dispose` に反映した。SW-04 の「出る」が通ることを先に確かめた |
| M4 | ダイアログが開いたままのテストの終了：`Dispose` が `OrdTfShip` を先に閉じ、クライアントのプロセスが残らない（テスト 13 秒。`Kill` まで待たない）。 | 補助の直しは有効 |
| M5 | **未実測**（ダイアログの上の確認〔`MessageBox`〕は、実装〔取消〕が要る）。段 4 の後に確かめる | — |
| M6 | `WindowPattern.Close` がモーダルの子 Form に効く（約 0.8 秒で閉じ、元画面が有効に戻る） | SW-53 の手順は有効 |
| M7 | **未実測**（内訳の `dgvStockList` が要る） | — |
| M8 | **未実測**（実装が無いので、K7 の確かめは段 4） | — |
| M9 | **未実測**（件数は実装が要る。SW-19・56・57・64・65 の n + 1・n + 2 は見込みのまま） | 段 4 で実測して書き直す |
| M10 | **未実測**（`Form_Load` の行の形は実装が要る。補助 `FormLoadErrors` は段 1 で調べた形〔`[ERROR]`・`<-----`・画面名・`Form_Load`〕で書いた） | 段 4 で確かめる |

Red の結果は報告に書いた。**最初から通ったケースは、新しいケース（SW-01〜SW-66）に無い**（既存のケースで書き換えた `Q1` は、追加した確認〔`rows[0].Length >= 10`〕で落ちる）。

### 10.1 段 4 の実測（実装の後。2026-12-18 20:08〜21:58）

- **M5**（ダイアログの上の確認）：取消の確認は `FindDialog()` で見つかり、`PostMessage` で押せ、「はい」「いいえ」の 2 つだけ（SW-39・SW-40 が通った）。
- **M7**（内訳の画素）：SW-16 が通った（不足の行の色が、足りる行と、元画面の一覧の通常行の色と違い・同じ）。
- **M9**（件数）：SW-19（n + 2）・SW-56・SW-57 の受信件数（n + 1・n + 2）の確かめは通った。
- **M10**：`Form_Load` の `[ERROR]`（画面 `OrdTfShip`）が、初期表示の失敗で出る（SW-59「ダイアログの初期表示」・SW-60 の一覧の行・詳細が通った）。
- **実装の発見**：確定・取消の UOC の中で `Close()` すると、呼び出しの間に積まれた 2 回目の押下の `Button.OnClick` が `DialogResult` を `None` に戻し、ダイアログが閉じない（SW-64・SW-65 で見つけた）。UOC が終わった後（`RunGuarded` が積まれた押下を捨て終わった後）で閉じる作りに直した。
- **ACCESS ログの `----->` の数**：呼び出しの間に積まれた 2 回目の押下は、基盤が UOC に入る前に `----->` を出し（`UOC` の先頭の `IsBusy` で何もせず `<-----,0,0` で終わる）、**ダイアログの `btnMain1`・`btnMain2` の `----->` は 2 行になる**。テスト仕様の SW-56・57・64・65 の「`----->` が 1 行」は、実装がどうでも成り立たない（要求の件数は 1 件）。→ テストの側の誤り（段 4 では直さず返した）。

### 10.2 段 2 に戻した直し（テストの側の誤り 5 件。2026-12-18 22:00〜22:26）

段 4 の流しで見つかった、テストの側の誤りを直した（実装は変えていない）。

| # | 直し | 期待値の変更に当たるか・理由 |
| --- | --- | --- |
| 1 | `PC(id)`：ダイアログは元画面の子孫にいる（M3）ので、AutomationId が一致する候補のうち、祖先の最初の Window が元画面のものだけを返す（2.3 に書いた）。SW-05・SW-07・SW-19・SW-40・SW-46 の読みが、ダイアログの要素を元画面と取り違えなくなった。期待の行は変えていない | 当たらない（読み方の直し。期待は同じ） |
| 2 | SW-22・SW-29：「元画面の共通メッセージ領域が空」を、`PC("pnlMessageArea")` の `msg` が 0 件、に替えた（旧：`msgError1` が無いこと。ダイアログの `msgError1` を拾っていた） | 当たらない（期待の文は同じ） |
| 3 | SW-42・SW-48：前提に同じ K の o2（明細なし）を足した。削除の後の一覧が 0 件にならない（DEC-CMN-10 の 0 件の知らせが出ない）。期待「情報 1 行」は同じ。削除の後に o2 の行が残ることを足した | 当たらない（前提の追加と確認の追加） |
| 4 | SW-56・57・64・65：「`----->` が 1 行」を外し、「`----->` と `<-----` の組がそろうこと（UOC が終わらずに残らない。積まれた押下を待つのは、受信件数の前の固定 2 秒。この確かめは待ち合わせとしては効かない：2 回目の `----->` が出る前でも成り立つ）」に替えた。要求の件数は受信件数（n + 1・n + 2）で確かめる | **期待の変更**。理由：積まれた 2 回目の押下も、基盤が UOC に入る前に `----->` を出し、UOC の先頭の `IsBusy` で何もせず `<-----,0,0` で終わる（要求は送られない）ので、`----->` が 1 行という期待は、実装を問わず成り立たない（規約 31 回目の決定 2 は「作りは縛らず、E2E は中継の受信件数で確かめる」）。1.2・1.7 の表も同じく直した |
| 5 | SW-60「取消」：`ConfirmCancel` を使わず、前例（`OrdTfHiddenBtnTests` の HB12）と同じ手順（確認を待つ → `FailNext = 1` → 「はい」→ 件数を待つ → ThreadException のダイアログを閉じる）にした | 当たらない（手順の直し。期待は同じ） |

**壊す確かめの記録（直した確かめが、意図した行で落ちること）**
- **元画面の `btnMain2` を一時的に活性にする**（`OrdTfList.UOC_FormInit` に `btnMains[1].Enabled = true`）：SW-05 が `元画面の btnMain2 の活性`（`Assert.That(Ui.Enabled(PC("btnMain" + i)), Is.False)`）で落ちた。`Expected: False / But was: True`。
- **ダイアログの `ddlTransmission` の選択を、元画面と別にする**（`OrdTfShip.UOC_FormInit` で先頭に別の項目を差し込む）：SW-19 が `ddlTransmission の選択が元画面と同じ` で落ちた。`Expected: "ASP.NET WebAPI呼出（E2E 中継）" / But was: "BREAK2"`（旧：ダイアログを自分と比べて空振りしていた）。
- **K7（M8）**：多重クリックの抑止を外す（ダイアログの `btnMain1`・`btnMain2` の `RunGuarded`・`IsBusy`、一覧・詳細の出荷更新の `IsBusy`・`RunGuarded`）：
  - SW-56：`受信件数 n + 1（再検索は無い）` で `Expected: 5 / But was: 6`。
  - SW-57：`予期しないダイアログが出ている：出荷取消の確認：…`（積まれた 2 回目の確認が出た。`AssertNoDialog`）。
  - SW-58（一覧の行のボタン）：`窓 OrdTfShip は 1 つだけ` で `Expected: 1 / But was: 2`。
  - SW-58（詳細の `btnShip`）は、K7 を入れても通った。観測：K7 でも通る。仕組みは確かめていない。このケースは K7 を落とさない（K7 の落ちるケースとして数えない）。
- 戻した後：3 ファイルの差が無いことを、バックアップとの `cmp` で確かめ、組み直して、SW-05・07・19 と SW-56・57・58・64・65 が通ることを確かめた。

### 10.3 壊す確かめの記録（段 4。K1〜K24。2026-12-18 22:37〜23:32）

実装を 1 か所ずつ一時的に壊し、意図した期待の行で落ちることを確かめた（壊した変更は毎回元に戻し、組み直した）。K7 は 10.2 のとおり。**K18（失敗のとき多重の旗を戻さない）は、最初の SW-60 では落ちなかった**（失敗の例外が `ShowDialog` の中の `ThreadException` で受かり、元画面の `RunGuarded` に届かなかったため）。段 2 の直しで、SW-60 に「元画面の再検索の失敗」「詳細の最新化の失敗」と、確定・取消の再押下を足し、K18 が落ちるようになった（下の表）。**K22 の最初の記録（SW-62 が通った）は誤り**で、診断し直した結果、SW-62 は K22 で落ちる（下の表）。K3 は SW-49 で落ち、SW-50 は 1/1 ページで同じ結果になり通る。K19 は、`BeginInvoke` では UOC の外にならない（`RunGuarded` の `DoEvents` で UOC の中で走る）ので、`Timer` の `Tick` で壊した。

| K | 壊し方 | 落ちたケース・行・But was | 時刻 |
| --- | --- | --- | --- |
| K1 | 一覧の再検索・詳細の最新化を、メッセージの表示だけにする | SW20 `o の行`［5］（出荷日）が違う／SW21 `lblShippedDate` Expected "2198/05/01" But was ""（SW39・41 は未実行） | 22:37:35〜22:38:45 |
| K1b | 同上 | SW46 合計金額 Expected "149.00" But was 5 文字（62.50）／SW47 `lblShippedDate` Expected "2026/12/18" But was ""／SW53 SW46 と同じ | 22:38:50〜22:40:13 |
| K2 | 再検索の前に、条件を入力欄の今の値にする | SW49 `一覧 5 行の受注 ID の並び` Expected 5 elements, actual 0 elements | 22:40:27〜22:41:06 |
| K3 | 再検索のページを 1 にする | SW49 同上 Expected 5 elements, actual 20 elements（SW50 は通る） | 22:41:19〜22:42:11 |
| K4 | 詳細の最新化で `rowVersion` を更新しない | SW48 `復帰しない：OrdTfList の窓が出ない`（削除が競合して詳細に残る）Expected: True But was: False（SW42 は未実行） | 22:42:25〜22:43:25 |
| K5a | 取消の確認を省く | SW39・SW40 `期待するダイアログが出ない` Expected: True But was: False | 22:43:40〜22:44:37 |
| K6 | 取消の「いいえ」でも B層を呼ぶ | SW40 `いいえなのにサーバが呼ばれた` Expected: 4 But was: 6 | 22:44:50〜22:45:18 |
| K5b | 確定に確認を出す | SW20 `ダイアログが閉じない：OrdTfShip` Expected: True But was: False | 22:45:32〜22:46:14 |
| K8 | モードを常に未出荷にする | SW11 `dgvStockList が見えない（出荷済）` Expected: null But was: <AutomationId:dgvStockList…>（SW31 は未実行） | 22:46:28〜22:46:53 |
| K9 | 出荷変更の判定を状況の文字にする | SW02 `操作列の文字（出荷日がある行。納期遅延でも）` Expected "出荷変更" But was "出荷更新" | 22:47:06〜22:47:26 |
| K10 | 不足行の強調を付けない | SW16 `不足の行の色が足りる行と同じ` Expected: not equal to Color [A=255,R=255,G=255,B=255] But was: Color [A=255,R=255,G=255,B=255]（「すべての行に付ける」は未実施） | 22:47:39〜22:48:05 |
| K11 | 競合のとき最新に再表示しない | SW30 `txtFreight（最新）` Expected: 99m But was: 20m／SW31 `lblShipStatus` Expected "出荷済"／SW32（確定・取消）`lblShipStatus` Expected "未出荷"（4 本とも落ちた） | 22:48:18〜22:50:10 |
| K12 | ERR-NOTFOUND のエラーを元画面（一覧・詳細）に出さない | SW17・SW18 `Messages()（エラー 1 行）` Expected 1 elements, actual 0 elements（SW33・44・54 は未実行） | 22:50:25〜22:51:23 |
| K13 | 窓の × で閉じたとき再読み込みしない | SW53 `o の行の合計金額（再読み込みされた）` Expected "149.00" But was 5 文字 | 22:51:39〜22:52:15 |
| K14 | ダイアログが `ordTfInProcess` で B層を呼ぶ | SW19 `ダイアログの初期表示が中継を通る` Expected >= 4 But was: 3（SW64 は未実行） | 22:52:29〜22:53:14 |
| K15 | 完了メッセージを元画面に出さない | SW20 Messages() Expected 1, actual 0／SW36 Expected 2, actual 1／SW37 Expected 2, actual 1 | 22:53:39〜22:55:26 |
| K16 | 取消で入力欄の送料を検証する | SW45 `ダイアログが閉じない：OrdTfShip` Expected: True But was: False | 22:55:40〜22:56:26 |
| K17 | `CellContentClick` から B層を直接呼ぶ | SW59（一覧の行のボタン）`隠しボタンの終了の行（<-----,OrdTfList,btn…）が出ない` Expected >= 1 But was: 0 | 22:56:47〜22:57:22 |
| K18 | 失敗のとき多重の旗を戻さない（`RunGuarded` の `finally` で `busy` を戻さない） | **段 2 の直し後（SW-60 に「元画面の再検索の失敗」「詳細の最新化の失敗」と、確定・取消の再押下を足した）**：SW60（確定）`失敗の後の再押下が要求を送らない（多重の旗が戻っていない）` Expected >= 21 But was: 20／SW60（取消）`期待するダイアログが出ない` Expected: True But was: False／SW60（元画面の再検索の失敗）・SW60（詳細の最新化の失敗）`ダイアログが出ない：OrdTfShip の窓` Expected: True But was: False（直す前の SW-60 の 4 本は落ちなかった。今の実装では 6 本とも合格。**元画面の再押下は、元画面が残っていれば行う形**〔残るかは DEC-CMN-07 で期待にしない〕に直した後の再実行。exe 23:52:22 ＞ ソース 23:52:20。落ちた行は同じ） | 23:52:28〜23:55:31 |
| K19 | 閉じた後の再検索を UOC の外（`Timer` の `Tick`）で行う | SW59（確定）・SW59（取消）`再検索の要求の最中に、元画面の btn… の UOC が呼び出し中でない` Expected: >= 1 But was: 0 | 23:01:09〜23:02:06 |
| K20 | 完了の知らせを次の操作の後も出し続ける | SW63（検索）・SW63（別のダイアログ）`Messages()` Expected 0 elements, actual 1 elements | 23:02:22〜23:03:32 |
| K21 | 初期表示の B層を元画面の UOC から呼ぶ | SW59（初期表示）`OrdTfShip の Form_Load の [ERROR] の <----- が出ない` Expected >= 1 But was: 0／SW60（一覧の行のボタン）同じ | 23:03:49〜23:04:41 |
| K22 | btnMain1 を `AcceptButton` にする（`OrdTfShip` の `CancelButton` の次の行。exe 23:36:44 ＞ ソース 23:36:42） | **SW62 が落ちた**（1 回目の Enter で `----->,OrdTfShip,btnMain1` が ACCESS ログに出て確定が走り、ダイアログが閉じたので、`要素が無い：txtFreight`。2 回とも同じ。期待の行〔`ExpectReceived`〕の手前で落ちる）。**段 4 の最初の記録（「通った」）は誤り**（その実行は、`AcceptButton` の入った exe で動いていなかった可能性が高い。原因は確かめていない）。`PostEnter` の Enter は `AcceptButton` を動かす（実際のキー入力の試しは要らなかった）。**SW-62 の手順を直した後の再実行**（2 つの `HWND` を Enter の前に読む）：`サーバが呼ばれない（Enter で確定しない）` Expected: 4 But was: 6 で、意図した受信件数の行で落ちる（exe 23:55:40 ＞ ソース 23:55:38） | 23:55:46〜23:56:14 |
| K23 | 閉じるボタンを `CancelButton` にしない | SW61 `ダイアログが閉じない：OrdTfShip` Expected: True But was: False | 23:05:36〜23:06:15 |
| K24 | 詳細の再読み込みで前の完了の知らせを残す | SW66 `Messages()` Expected 0 elements, actual 1 elements | 23:06:30〜23:07:19 |

戻した後：4 ファイルがバックアップと一致し、組み直して、新しい 4 クラス（78 件）がすべて合格した（23:07:34〜23:32:21）。
