# 計画：受注詳細（照会・削除）と一覧からの遷移・復帰・ケース 3 OrdTfDetailCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfDetailCase13.md](../spec/test3-testfirst-OrdTfDetailCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md](../spec/test3-testfirst-OrdTfDetailCase13-webforms-tests.md)（NorthwindDbSampleSpec@de77dfc。段 2 承認済み・Red のコミット 6ee81cd）。形の参考：ケース 1 の計画 [test3-testfirst-OrdTfDetailCase13-mvc.md](./test3-testfirst-OrdTfDetailCase13-mvc.md)（**形の参考だけ。Web Forms の画面モデル〔ViewState・UOC メソッド・見えない送信元のポストバック・YES/NO 確認ダイアログ〕に合わせて作る**）。

## 1. 作るもの（P層だけ。B層・SQL・`Shared\`・`footerScreen.master`・共通の JS・CSS・設定は変えない）

| # | 今 | 作る |
| --- | --- | --- |
| 1 | `OrdTfDetail.aspx` は要素の無い土台 | 受注情報（I01〜I10）・出荷先（I11〜I16）・明細（I17。`GridView`）・小計・送料・合計（I18〜I20）・メインボタン（`btnMain1` = 削除。出荷済は非活性。残りは非活性）・`#btnEdit`（上部）・`#btnBack`（下部）・共通メッセージ領域（`#messageArea`）。`UOC_FormInit` で `OrdTfDetail` を呼ぶ（`ErrorFlag` なら一覧へ戻る）。削除は `UOC_footerScreen_btnMain1_Click` → `ShowYesNoMessageDialog` → `UOC_YesNoDialog_Yes_Click`（`OrdTfDelete`） |
| 2 | 一覧状態は ViewState だけ（一覧の中でしか持てない） | 実行した検索のたび（初期表示・検索・ページ移動・並べ替え・ページ番号の入力）に、最後に実行した検索の条件・現在ページ・並べ替え（`P*`）を Session に保持する（`RetainPage` の中）。直接開いた一覧（`?back=1` なし）は既定の一覧状態で上書きする（`DEC-ORD-20`）。検証エラーの検索は保持を更新しない（`DEC-ORD-03`） |
| 3 | 一覧に受注 ID の選択・新規登録が無い | 1 列目のセルに `<a>`（script が見えない送信元 `btnOpenGo` を押す）。上部に `#btnNew`（`UOC_btnNew_Click`。メインボタンに含めない） |
| 4 | 一覧は直接開くと既定のみ | `?back=1` のとき、Session の一覧状態を復元して再検索する（無ければ既定）。戻ったときのメッセージ（削除の完了・`ERR-NOTFOUND`）は Session に 1 回だけ持たせる |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTfDetail.aspx`（土台に足す） | 上の 1。サーバ コントロールは `ClientIDMode="Static"`。`#btnEdit` は `WebCustomButton`（`OnClientClick="return false;"` でポストバックしない。`Enabled` で活性を決める。`UOC_btnEdit_Click` は何もしない。`<button runat="server">`〔HtmlButton〕は `btn` 接頭辞の型の検査で `ControlTypeError` になるため使えない）、`#btnBack` は `<a href="OrdTf.aspx?back=1">`（サーバ コントロールでない＝結線されない） |
| `...\OrdTfDetail.aspx.cs`・`.aspx.designer.cs` | 画面コード。受注 ID・`RowVersion`・活性を ViewState で持つ。明細は `GridView`（`EnableViewState=true`。毎回バインドし直さない＝確認の 1 回目のポストバックで DB を読まない）。`.designer.cs` は手で追随する |
| `...\OrdTf.aspx`・`.aspx.cs`・`.aspx.designer.cs` | `openId`（`HiddenField`）・`btnOpenGo`（見えない送信元）・`btnNew`・受注 ID のリンクの script（`OrdTfOpen`）。`OrdTfListState`（`[Serializable]`。Session の保持・読み出し・1 回だけ出すメッセージ）。`UOC_FormInit` の復帰。`UOC_btnOpenGo_Click`・`UOC_btnNew_Click` |
| `...\WebForms_Sample.csproj` | 段 2 で登録済み（変えない） |
| テスト（`WebForms_Sample.E2ETests\`） | 変えない |

- **実装の決定（作り方。人に上げない。テスト仕様 7 章の 1〜10 に従う）**
  - 一覧状態の保持：Session（キー `OrdTfListState`。`web.config` の `sessionState` は StateServer なので `[Serializable]`）。受注 ID の選択・`#btnNew` は、状態を送らずに URL を返すだけ（状態は検索のたびに Session に入っている）。入力欄だけ変えた値は Session に入らない（`DEC-ORD-19`・`DEC-ORD-86`）。
  - 遷移：`FxScreenTransitionMode` = `off`（`app.config`）なので UOC が返す文字列は URL。`ScreenTransitionMethod` = `2` で Redirect（アドレスが変わる）。確認ダイアログの後処理（`void`）と `UOC_FormInit` は `FxRedirect(url)` で移る。
  - 一覧へ戻る（`?back=1`）・削除の完了・`ERR-NOTFOUND` の後：Session の一覧状態で復元して再検索する（`DEC-ORD-28`）。ページが無くなっていれば B層が最終ページを返す（`DEC-ORD-23`・`DEC-ORD-06`）。メッセージは Session に持たせて 1 回だけ出す（エラー 1 件・情報 1 件。読んだら消す）。0 件の知らせは `ShowList` が後ろに足す。
  - `#btnBack`：GET のリンク（決定のレポート 決定 2：二重送信の防止の対象外）。
  - 削除：`btnMain1`（`UOC_footerScreen_btnMain1_Click`）が `ShowYesNoMessageDialog`（1 回目。DB は読まない）、「はい」の `UOC_YesNoDialog_Yes_Click` が `OrdTfDelete` を呼ぶ（2 回目）。「いいえ」・「×」は何もしない。出荷済は `btnMain1` を非活性（`CanEdit`。`DEC-ORD-78`）。
  - 失敗の扱い：`ErrorFlag` の削除は最新を読み直す。受注が無ければ `ERR-NOTFOUND` で一覧へ、あれば詳細を最新で再表示し、エラーを出す（`ERR-CONFLICT`・`ERR-BIZ`）。`BusinessApplicationException` は `catch` しない（B層が `ErrorFlag` に変える）。
  - 警告：商品マスタに無い明細（`MissingProduct`）があれば「商品マスタに無い商品の明細があります。」を 1 行足す（`DEC-ORD-73`）。メッセージは表示のたびに作り直す（ViewState の前の警告と重ねない）。
  - 分離レベル：`ReadCommitted`（一覧と同じ `Iso`）。
  - 編集ボタン（`#btnEdit`）：活性・非活性だけ（`CanEdit`）。押したときの振る舞いは作らない（`EV-ORD-202` は範囲外）。`/OrdTf/OrdTfEdit.aspx` の画面は作らない。
  - 詳細のフォームの `defaultbutton`（`footerScreen.master` は変えない）：詳細に入力欄が無く、Enter を押す入力欄が無いので、外す処理は作らない（テストの期待にしない。テスト仕様 7 章の 6）。
- 直さない範囲：`footerScreen.master`・共通の JS（`Scripts\touryo\common.js`）・CSS・親クラス 1・2、B層・SQL・`Shared\`（B層のテストは流さない）、ケース 1・2、`app.config`・`Web.config`。
- 更新履歴：既存の `.cs` はファイルヘッダの履歴表に 1 行足す。新規の `.cs` はヘッダ付き。新規・変更のファイルは UTF-8 の BOM（`opentouryo-comment-convention`）。

## 3. 使用スキル

`opentouryo-layer-p-webforms-screen`（画面コード・`UOC_FormInit`／`UOC_FormInit_PostBack`）、`opentouryo-layer-p-webforms-event`（`btn` 接頭辞の自動結線・`UOC_（コントロール名）_Click`）、`opentouryo-webforms-dialog`（`ShowYesNoMessageDialog`・`UOC_YesNoDialog_Yes_Click` は `void`・別ポストバック）、`opentouryo-p-call-business`（引数クラスと `DoBusinessLogic`・`ErrorFlag`）、`opentouryo-exception`（業務例外は `ErrorFlag` で受ける）、`opentouryo-screen-transition`（`FxScreenTransitionMode` = `off` では URL を返す／`FxRedirect`）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層だけ。B層は `Shared\` の `OrdTfDetail`・`OrdTfDelete` を `new OrdTfBusiness().DoBusinessLogic(pv, Iso)` で直呼び。トランザクションの境界は B層） |
| 例外・メッセージ | 文言は B層の `ErrorMessage`（`ERR-NOTFOUND`・`ERR-CONFLICT`・`ERR-BIZ`）と、P層が出す完了・警告。1 件 1 行・エラー → 警告 → 情報 |
| 画面設計（遷移・二重送信の防止・ダイアログ） | 削除は YES/NO 確認ダイアログ（OpenTouryo の機能）。フォームの `onSubmit`（`FxDoubleTransmissionCheck` = `on`）は基底クラスが付ける。復帰・受注 ID の選択・新規登録は遷移だけ |
| セッション・セキュリティ | 一覧状態は Session（StateServer。`[Serializable]`）。ViewState の MAC・イベント検証は既定のまま（`Web.config` は変えない）。詳細の `id` は `int.TryParse`（数値でない値は一覧へ戻す＝`DEC-ORD-21` は定めない）。出力は HtmlEncode する（DB の文字列を `asp:Label` の `Text` に入れるときは `HttpUtility.HtmlEncode` を通す。メッセージ領域の行・一覧の受注 ID のリンクも `HtmlEncode`。`GridView` の `BoundField` は既定でエンコードされる） |
| 設定 | 変えない（`FxDoubleTransmissionCheck`・`FxScreenTransitionMode`・`ScreenTransitionMethod`・`FxButtonhistoryMaxQueueLength` は実物を読んだ。テスト仕様 0 章） |
| 親クラス 1・2 | 触らない |

## 4. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077。`sqlcmd` は SQL 認証）と、テストのプロセスが無いことを確かめる。
2. 上のファイルを作る・直す（BOM を確認）。MSBuild（`-nr:false`）で `WebForms_Sample.csproj` を組み、`aspnet_compiler`（終了コードも見る）で `.aspx` を確かめる。
3. E2E の全件を、クラスで分けて（`OrdTfScreenTests` 85 件・`OrdTfDetailScreenTests` 31 件）、trx 付きで、途中で止めずに流す。全件が合格すること。揺れ（時間切れ）は、待ちを延ばさず単独で流し直す。
4. 終わりに、Northwind2 の件数（始めと同じ）とテストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
5. テストのファイルは変えない。直す必要があれば理由を書いて止まる。壊す確かめは、段 2 に最初から通ったケースが無かったので要らない。

## 5. 仮・未決

なし（決定のレポートの決定 1・2 は決まった。テスト仕様 6 章のとおり、新しく人に上げる仕様の決定は無い）。
