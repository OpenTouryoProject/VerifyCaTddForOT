# 計画：受注詳細（登録・編集）と詳細の「編集」・ケース 3 OrdTfEditCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfEditCase13.md](../spec/test3-testfirst-OrdTfEditCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfEditCase13-webforms-tests.md](../spec/test3-testfirst-OrdTfEditCase13-webforms-tests.md)（NorthwindDbSampleSpec@80dbe49。段 2 承認済み・Red のコミット f2f089a）、決定のレポート：[decisions](../spec/test3-testfirst-OrdTfEditCase13-decisions.md)。
形の参考：ケース 1 の計画 [test3-testfirst-OrdTfEditCase13-mvc.md](./test3-testfirst-OrdTfEditCase13-mvc.md)（作りの決定 DEC-ORD-87〜90 の当て方）、ケース 3 の詳細の計画 [test3-testfirst-OrdTfDetailCase13-webforms.md](./test3-testfirst-OrdTfDetailCase13-webforms.md)（YES/NO 確認ダイアログ・Session の 1 回だけ出す値・`MyBaseController` の書き方）。

## 1. 作るもの（P層だけ。B層・SQL・`Shared\`・`footerScreen.master`・共通の JS・CSS・設定は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `OrdTfEdit.aspx` が無い（`/Aspx/OrdTf/OrdTfEdit.aspx` は 404） | `OrdTfEdit.aspx`・`.aspx.cs`・`.aspx.designer.cs`（新規）。登録（`mode=new`。14 回目の約束）・編集（`mode=edit&id=`）。B層 `OrdTfEditInit`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfSave` を直呼び。出荷済なら詳細へ・受注が無ければ一覧へ |
| 2 | 詳細の `#btnEdit` は `OnClientClick="return false;"` で何もしない | ポストバックし、`UOC_btnEdit_Click` が `OrdTfDetail` を呼んで `CanEdit` で判定する（出荷済は詳細を最新で再表示してエラーを足す。未出荷は編集の URL へ。受注が無ければ一覧へ）（EV-ORD-202） |
| 3 | 詳細は他の画面からのメッセージを受け取らない | `OrdTfDetail.aspx.cs` の `UOC_FormInit` が、編集・保存から運ばれたメッセージ（保存の完了・出荷済・ERR-CONFLICT）を `#messageArea` に出す。持ち方は Session の「1 回だけ出す値」（`OrdTfDetailNotice`。直列化できる文字列。複数件） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfEdit.aspx`（新規） | **ほかの OrdTf の画面と同じ親クラス・同じマスタ ページ（`footerScreen.master`）の下に置き、構成ファイルは変えない**。サーバ コントロールは `ClientIDMode="Static"`（明細の行の中は `AutoID`。CSS の class で指す）。メインボタンはマスタ上の `btnMain1`（保存）。`#btnAddLine`・`#btnCancel` は `WebCustomButton`（接頭辞 `btn` でフレームワークが `Click` を自動結線） |
| `...\OrdTfEdit.aspx.cs`・`.aspx.designer.cs`（新規） | 画面コード（`MyBaseController` の派生）。今の入力・読み込み時の明細・自動で入れた出荷先・未保存の変更の比較用の写し・共通メッセージ領域のエラーは、画面モデル（`OrdTfEditModel`。`[Serializable]`）として ViewState に持つ。`.designer.cs` は手で作る |
| `...\OrdTfDetail.aspx`・`.aspx.cs` | `#btnEdit` の `OnClientClick` を外す・`UOC_btnEdit_Click`・`OrdTfDetailNotice`（新規のクラス。Session の 1 回だけ出す値）・`UOC_FormInit` で運ばれたメッセージを出す。照会・削除の期待は変えない |
| `...\WebForms_Sample.csproj` | `OrdTfEdit.aspx`（`Content`）・`.aspx.cs`・`.aspx.designer.cs`（`Compile`）を足す |
| テスト（`WebForms_Sample.E2ETests\`） | **変えない** |

- **実装の決定（作り方。人に上げない。テスト仕様 7 章に従う）**
  - **処理の流れ**：ポストバックのたびに、(1) 最初にモデルが使われたとき ViewState から読み、画面の入力（ポストバックで届いた値）をモデルへ重ねる、(2) イベント（顧客・商品の選択、単価・割引率・数量・送料の確定、行削除、明細行追加、保存、キャンセル、確認の応答）がモデルを直す、(3) `OnPreRender` で、モデルを計算し直し（価格・金額・小計・送料・警告）、画面の部品へ出し、モデルを ViewState に持つ。描き直しは毎回モデルから行うので、ERR-CONFLICT の再表示では送られた値でなく最新に置き換わる（C-36）。
  - **値を変える操作はポストバック**：`AutoPostBack`（`CustomerID`・`Freight`・行の商品・単価・割引率・数量。`OnSelectedIndexChanged`・`OnTextChanged`）。これらの id は接頭辞（`ddl`・`txt`・`btn` など）で始めず、フレームワークの自動結線に任せない（GridView の行の中の id にも接頭辞を付けない）。担当者・配送業者・日付・出荷先の入力はポストバックしない。行削除は `Button`（`CommandName`。`OnRowCommand`）。
  - **明細入力表**：`GridView`（`EnableViewState=true`。`UseAccessibleHeader` で見出しを `thead`、描き直しのたび `HeaderRow.TableSection` を指定）。見出しの文言の末尾に「＊」（商品・単価・割引率・数量。C-1・DEC-ORD-88）。顧客・担当者・受注日の見出しは `Label` の `AssociatedControlID`（`<label for="…">`）。空のセルは `BoundField` が `&nbsp;` を出す。
  - **再計算（共通仕様 3 節・DEC-ORD-46）**：価格 = 単価 × (1 − 割引率) を小数第 3 位で四捨五入、明細金額 = 単価 × (1 − 割引率) × 数量（丸める前の価格に数量を掛けて丸める）、小計 = 明細金額の合計、合計 = 小計 + 送料。**入力が不正な行（単価 0 未満・割引率が 0〜1 の外・数量 1 未満・数値でない）は、前の価格・金額のまま**（項目の直下にエラー。C-12・C-23）。送料が不正なら前の値のまま。
  - **共通メッセージ領域（規約「画面共通」の同時に当たるメッセージ）**：エラー（保存の検証エラー・ERR-CONFLICT・商品の重複）はモデルが持ち、次のポストバックの後も残す（保存を押すたびに作り直す。重複のエラーは次の商品の選択で消す。DEC-ORD-84）。警告（在庫超過・商品マスタに無い明細）は描き直しのたびに今の明細から判定し直す（DEC-ORD-44・73・82）。並びはエラー → 警告（1 件 1 行・全部出す）。
  - **顧客の選択（EV-ORD-302）**：顧客情報（電話・住所）は常に反映する。編集では出荷先を変えない。登録では、出荷先の各項目が「自動で入れた値」（モデルの `Auto`）と同じなら確認なしで上書きし、違えば確認ダイアログ（`ShowYesNoMessageDialog`）を出す。どちらの確認かは**モデルの `Dialog`** で持ち（`ButtonID` に頼らない。顧客の選択は自動結線のボタンでない）、「はい」の `UOC_YesNoDialog_Yes_Click` が上書き、キャンセルなら戻る。上書きする値は確認を出すときにモデルへ持つ（「はい」で DB を読み直さない）。
  - **商品の選択（EV-ORD-306）**：空 → 単価・在庫を消す。重複 → 選択を元に戻してエラー。読み込み時から商品マスタに無い行の商品を選び直した → 商品の情報を取りに行かず、単価・割引率・数量は今の入力のまま、在庫は空（DEC-ORD-83）。それ以外 → `OrdTfProduct` で単価・在庫を取る。ERR-NOTFOUND は一覧へ（DEC-ORD-40）。
  - **保存（EV-ORD-308）**：画面の入力から引数クラスを作り（日付は `yyyy-MM-dd` → `yyyy/MM/dd`。合わない値はそのまま B層へ）、読み込み時の明細（ViewState）を画面の主張として渡す（DEC-ORD-49。P層で検証を外さない）。成功 → 完了メッセージ（情報）を Session で運び、詳細へ（Redirect。再読み込みで二重登録しない）。ERR-CONFLICT → 入力を捨てて `OrdTfEditInit` で読み直し、エラーを残して編集に留まる。読み直した受注が出荷済なら、詳細へ戻し ERR-CONFLICT と出荷済の 2 行（DEC-ORD-87）。ERR-NOTFOUND → 一覧へ。検証エラー → 項目の直下・共通メッセージ領域に出し、**商品の選択肢を最新に取り直して、選択中の商品をその行の選択肢だけに残す**（DEC-ORD-89）。
  - **キャンセル（EV-ORD-309）**：入力の写し（モデルの `Initial`。読み込み時）と今の入力が違えば確認する（DEC-ORD-37。元の値に戻せば確認しない）。編集は詳細へ、登録は `OrdTf.aspx?back=1`。
  - **日付の入力欄（D-1）と入力途中の値（決定 8・9。段 4 の 1 往復目のレビュー）**：`TextBox` の `TextMode="Date"`（`type="date"`）。ブラウザは入力途中の日付（`validity.badInput`）を空として送るので、画面の script で扱う。
    - **値を反映・保存する送信の前に検査して止める**：保存（`btnMain1`）・`#btnAddLine`・行削除（`.line-remove`）のボタンの click を文書の捕捉（capture）の段階で、`AutoPostBack`（顧客・商品の選択、送料・単価・割引率・数量の確定）は `__doPostBack` を包んで、検査する。入力途中・`yyyy-MM-dd` に合わない値なら、項目の直下に形式の違反（「日付は yyyy/MM/dd の形式で指定してください。」）を出し、`preventDefault`・`stopImmediatePropagation`（ボタン）か呼ばない（`__doPostBack`）ことで送信しない（`Fx_OnSubmit` も呼ばれない）。止めないときは何もせず、元の送信（`onSubmit` の `Fx_OnSubmit`）が通る。
    - **キャンセルは止めない**（入力を捨てる送信。決定 8）：`#btnCancel` に `formnovalidate` を付け、ブラウザの標準の入力検査（`badInput` のボタンによる送信を止める）でも止めない。ほかのボタンは標準の検査を外さない（画面の script が先に形式の違反を出して止める）。
    - **入力途中の日付をサーバに知らせる**：すべての送信の前に、該当する欄の名前を送信の直前に作る hidden（`dateBad`。読み込み時には無いので、`#contents` の `input` の数は変わらない）で送る。サーバはそれを `BadDates` として読む。
    - **キャンセルの確認の判定（決定 8）**：`BadDates` が空でなければ「変更あり」とみなす（空として届く値に頼らない）。確認を出すとき、`BadDates` を `PendingBad` としてモデルに持つ。「はい」は遷移（変えない）。
    - **「いいえ」「×」の後（決定 9）**：`PendingBad` の欄を `ShowBad` に写し、その描き直しの 1 回だけ、その欄の直下に同じ文言の形式の違反を出す（描き直しの後に空にして ViewState に持たない。次の送信は、その時点の欄の値で判定し直す）。
  - **要求の検証**：`<` を含む入力（C-72）は、`.aspx` の `@Page` に `ValidateRequest="false"` を付けて受ける（`Web.config` は変えない）。出力は必ずエンコードする：`TextBox`・`DropDownList` は自動でエンコードされる。`asp:Label` の `Text` と共通メッセージ領域（`InnerHtml`）は `HttpUtility.HtmlEncode` を通す。
  - **詳細の「編集」（EV-ORD-202）**：押すとポストバックし、`OrdTfDetail` を呼んで判定する（表示の後の出荷確定を検出するため、ViewState の値でなく DB の値）。
  - **分離レベル**：`ReadCommitted`（一覧・詳細と同じ `Iso`）。`new OrdTfBusiness().DoBusinessLogic(pv, Iso)`（Web は直呼び）。`BusinessApplicationException` は `catch` しない（`ErrorFlag` で受ける）。
  - **CSRF（決定 7。代行の答え 048）**：保存はフレームワークの仕組みで守られていることを代行役が確かめた。`ViewStateUserKey` など独自の守りは足さない。
- 直さない範囲：`footerScreen.master`・共通の JS・CSS・`app.config`・`Web.config`・親クラス 1・2、B層・SQL・`Shared\`（B層のテストは流さない）、ケース 1・2。B層を変える必要が出たら止まって報告する。
- 更新履歴：既存の `.cs` はファイルヘッダの履歴表に 1 行足す。新規の `.cs` はヘッダ付き。新規・変更のファイルは UTF-8 の BOM（`opentouryo-comment-convention`）。

## 3. 使用スキル・設計事項

`opentouryo-layer-p-webforms-screen`（画面コード・`UOC_FormInit`／`UOC_FormInit_PostBack`）、`opentouryo-layer-p-webforms-event`（`btn` 接頭辞の自動結線・`UOC_（コントロール名）_Click`）、`opentouryo-webforms-dialog`（`ShowYesNoMessageDialog`・`UOC_YesNoDialog_Yes_Click` は `void`・別ポストバック）、`opentouryo-webforms-crud-screens`（明細の一覧と編集中の状態の持ち方）、`opentouryo-p-call-business`（引数クラスと `DoBusinessLogic`・`ErrorFlag`）、`opentouryo-exception`、`opentouryo-test-e2e-web`（`references/submit-guard.md`）、`opentouryo-comment-convention`、`opentouryo-app-design`（下の表）。

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。`Shared\` の `OrdTfEditInit`・`OrdTfSave`・`OrdTfCustomer`・`OrdTfProduct`・`OrdTfDetail` を直呼び。トランザクションの境界は B層） |
| 例外・メッセージ | 文言は B層の `ErrorMessage`・`ErrorMessages`・`ErrorFieldMessages` と、P層が出す完了・警告・画面で検査する項目の文言。1 件 1 行・エラー → 警告 → 情報（規約「同時に当たるメッセージ」） |
| 画面設計（遷移・二重送信の防止・ダイアログ） | 保存は検証（日付）の後に `Fx_OnSubmit`（`FxDoubleTransmissionCheck` = `on`。基底クラスがフォームの `onSubmit` に付ける）。確認は OpenTouryo の YES/NO 擬似ダイアログ（出荷先の上書き・キャンセル）。キャンセル・明細行追加は遷移・入力支援なのでメインボタンに含めない |
| セッション・セキュリティ | 一覧状態・運ぶメッセージは既存の Session（StateServer。直列化できる型）。ViewState の MAC・イベント検証は既定のまま。**`ValidateRequest="false"` は入力の検証を飛ばす分岐なので、値を HTML に出すときは必ずエンコードする**。受注 ID は `int.TryParse`（数値でない値は一覧へ戻す） |
| 設定 | 変えない（`FxDoubleTransmissionCheck` = `on`・`FxScreenTransitionMode` = `off`・`ScreenTransitionMethod` = `2`・`FxButtonhistoryMaxQueueLength` = `100` は実物を読んだ。テスト仕様 0 章） |
| 親クラス 1・2 | 触らない |

## 4. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21 件。`scripts/db-counts.ps1`）と、テストのプロセスが無いことを確かめる。
2. 上のファイルを作る・直す（BOM を確認）。MSBuild（`-nr:false`）で `WebForms_Sample.csproj` を組み、`aspnet_compiler`（終了コードも見る）で `.aspx` を確かめる。
3. E2E の全件を、クラスで分けて（`OrdTfEditScreenTests` 81 件・`OrdTfDetailScreenTests` 35 件・`OrdTfScreenTests` 85 件）、trx 付きで、途中で止めずに流す。全件が合格すること。`OrdTfEditScreenTests` は全件合格の後にもう 1 回流す。揺れ（時間切れ）は、待ちを延ばさず単独で流し直す。実装で吸収せず、テストの側の待ちの不足として報告して止まる。
4. 終わりに、Northwind2 の件数（始めと同じ）とテストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
5. テストのファイルは変えない（`git diff f2f089a -- '*E2ETests*'` が空）。直す必要があれば理由を書いて止まる。

## 5. 仮・未決

- 擬似ダイアログ（`ShowYesNoMessageDialog`）を、自動結線のボタンでない顧客の選択から出して「はい」「いいえ」の応答が呼ばれるか：C-6・C-7 で確かめた（顧客の選択の `AutoPostBack` から出しても `UOC_YesNoDialog_Yes_Click`・`No_Click` が呼ばれる。どちらの確認かはモデルの `Dialog` で判別する）。
- 日付の検査を click の捕捉の段階（と `__doPostBack` の包み）で行って送信を止められるか：実行して確かめた（`submit` の捕捉は、ボタンが `submit` イベントを起こさない描画のため効かなかった。click の捕捉で通った。C-47・C-48）。
