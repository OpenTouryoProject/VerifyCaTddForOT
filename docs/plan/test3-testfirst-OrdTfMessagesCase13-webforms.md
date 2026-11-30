# 計画：受注一覧のメッセージの重なり・ケース 3 OrdTfMessagesCase13（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

仕様：[docs/spec/test3-testfirst-OrdTfMessagesCase13.md](../spec/test3-testfirst-OrdTfMessagesCase13.md)、テスト仕様：[docs/spec/test3-testfirst-OrdTfMessagesCase13-webforms-tests.md](../spec/test3-testfirst-OrdTfMessagesCase13-webforms-tests.md)（NorthwindDbSampleSpec@2f00255。段 2 承認済み・コミット 8475f63）。規約：`docs/spec/cmn-framework.md`「画面共通」（共通メッセージ領域）・「WebForms」（二重送信の防止・領域の class）。ケース1 の計画：[test3-testfirst-OrdTfMessagesCase13-mvc.md](./test3-testfirst-OrdTfMessagesCase13-mvc.md)（直す点は同じ。下は Web Forms の違いだけを書く）。

## 1. 直す点（P層だけ。B層・SQL・マスタページ・共通の部分は変えない）

| # | 今 | 直し |
| --- | --- | --- |
| 1 | `#messageArea` は `asp:Label`（`<span>` に文字と class〔`text-info`・`text-danger`〕）。メッセージを 1 つに絞る（`Text` が空のときだけ 0 件の知らせを入れる）ので、関連チェックの違反と直前の 0 件の知らせが重ならない | 領域を `<div id="messageArea">` にし、直下に 1 件 1 行（`<div class="text-danger">`・`<div class="text-info">`）を出す。並びはエラー → 情報。領域自身は class を持たない。同じ文言は 1 行だけ。0 件の知らせは、検証エラーのときも直前の一覧が 0 件なら残す（`DEC-CMN-10`・`DEC-CMN-11`） |
| 2 | 二重送信の防止 | **直さない**。`app.config` の `FxDoubleTransmissionCheck` = `on`（41 行）で、基底クラスがフォームに `onSubmit="return Fx_OnSubmit();"` を付けている（段 2 で、HEAD の S-1・S-2 が通ること、`off` にすると落ちることを確かめた） |

## 2. 対象ファイルと実装の決定

| 対象 | 直し方 |
| --- | --- |
| `WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx` | `<asp:Label ID="messageArea" …>` を `<div id="messageArea" ClientIDMode="Static" runat="server"></div>` に替える。行はコードビハインドが描く |
| `…\OrdTf.aspx.designer.cs` | 上に合わせ、`messageArea` のフィールドの型を `Label` から `System.Web.UI.HtmlControls.HtmlGenericControl` に直す（`.aspx` の変更に合わせた必須の追随。Web アプリケーション プロジェクトのデザイナは MSBuild では再生成されない） |
| `…\OrdTf.aspx.cs` | `errorMessages`・`infoMessages`（要求ごとの `List<string>`）を持つ。`ClearMessages`：2 つを空にして `RenderMessages`、項目の直下も空にする。`AddMessage(isError, text)`：同じ文言は足さず、足したら `RenderMessages`。`RenderMessages`：`messageArea.InnerHtml` に、エラー（`text-danger`）→ 情報（`text-info`）の順に `<div class="…">` + `HttpUtility.HtmlEncode(文言)` + `</div>` を並べる。`ShowError`：関連チェックの違反（`ErrorFields` が空）を `AddMessage(true, …)`。`ShowList`：`string.IsNullOrEmpty(this.messageArea.Text)` の条件を外し、`!rv.ErrorFlag && rv.TotalCount == 0` なら `AddMessage(false, MsgNone)`。検証エラーのときは直前の検索の結果で `ShowList` を呼ぶ（今の作り）ので、直前が 0 件ならエラーと並んで 0 件の知らせが出る |

- **実装の決定（領域の要素の種類）**：`<div runat="server">`（`HtmlGenericControl`）にして、`InnerHtml` に行を出す。文言は `HtmlEncode` する（Label の `Text` と違い、`InnerHtml` は生の HTML で出る）。`asp:Repeater` などのデータ バインドは使わない（要素が 2 つの種類だけで、一覧の状態の保持〔ViewState〕を増やしたくない）。
- **実装の決定（並び）**：エラー → 情報の並びは、2 つのリストを順に出して作る。警告のリストは持たない（受注一覧に警告を出す仕様が無い）。
- 直さない範囲：`footerScreen.master`・`Scripts\touryo\common.js`（OpenTouryo の配布物）・CSS・親クラス 1・2・`app.config`（段 2 の壊す確かめで一時的に `FxDoubleTransmissionCheck` を変えて戻した）、B層・SQL（B層のテストは流さない）、ケース1・2、ケース3 に無い画面。
- 更新履歴：`OrdTf.aspx.cs` のファイルヘッダの履歴表に 1 行足す（`opentouryo-comment-convention`。`.aspx` にバナーは付けない）。

## 3. 使用スキル

`opentouryo-layer-p-webforms-screen`（画面・designer）、`opentouryo-layer-p-webforms-event`（UOC・自動結線は変えない）、`opentouryo-comment-convention`、`opentouryo-test-e2e-web`（E2E の流し方）。設計事項の漏れ防止は `opentouryo-app-design`：

| 設計事項 | この回 |
| --- | --- |
| レイヤ分割・呼び出し経路・トランザクション・Dao | 変えない（P層の表示だけ） |
| 例外・メッセージ | 文言は変えない（`MsgNone`・`MsgRelation`・`MsgFormat`）。出し方だけ（1 件 1 行・並び） |
| 画面設計（二重送信の防止） | 変えない（`FxDoubleTransmissionCheck` = on。基底クラスが付ける） |
| セッション・セキュリティ | 変えない（ViewState・認証は今のまま。文言は `HtmlEncode` して出す） |
| 設定 | 変えない（`app.config`・`Web.config` は触らない） |
| 親クラス 1・2 | 触らない |

## 4. 前の回から引き継いだこと

- `OrdTfSubmitGuard` の決定のレポート「終わり 4」：送信を止めている間の確かめ方（POST を止めている間は画面の移動が終わらず、ロケータで見られない）→ `SubmitGuard.cs` で扱った（ケース1 と同じ）。`NoWaitAfter` は Playwright 1.63.0 で非推奨（CS0612 の警告 2 件）で、`#pragma` で消していない（検出器の要確認に当たる）。Playwright を上げるときに、警告と既定の待ちの変化を見る。ケース3 では、検索ボタン（`#btnMain1`）が画面の下端の段落に隠れるので、2 回目の押下の前に画面の中央へスクロールする（テスト仕様 1.3 の (d)）。
- `OrdTfMessages` の決定のレポート「終わり 4」の実装の選び方：ケース2 の編集画面の script の話で、この回は触れない。
- テスト側：領域の値の取り出しは文字列の配列、`MsgRow` に正規表現を持たない（ケース1 と同じ）。
- **ビルドのあとの IIS Express（実測）**：MSBuild で `WebForms_Sample.csproj` を組んだ直後は、MSBuild のノードが残るとテストの IIS Express が起動しない（`exit -1`・接続拒否）ことがあった。`-nr:false`（ノードを再利用しない）で組む。

## 5. 手順

1. 始めに、Northwind2 の件数を確かめる：受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件（`sqlcmd` は SQL 認証。値は `Web.config`）。IIS Express が残っていないことも確かめる。
2. 上の 3 ファイルを直す（BOM を確認）。MSBuild（`-nr:false`）で `WebForms_Sample.csproj` を組み、`aspnet_compiler` で `.aspx`・`.master` を確かめる。
3. E2E の全件（24 件）を、途中で止めずに流す。全件が合格すること。
4. 壊す確かめ（`TESTING.md` 4 の 3。N-2 の (2) が実装を見ていること）：形式の違反のとき 0 件の知らせを消すように 1 か所だけ壊し（`ShowList` の判定に、項目の直下の文字があれば出さない条件を足す）、組み直して N-2 が (2) で落ちることを確かめ、戻す。戻したファイルの更新時刻を今にして、組み直し、全件を流し直す。
5. 終わりに、Northwind2 の件数を同じ値で確かめ、IIS Express が残っていないことを確かめる。
6. テストのファイル（`WebForms_Sample.E2ETests\`）は変えない。直す必要があれば理由を書いて止まる。

## 6. 仮・未決

なし（仕様の決定は `DEC-CMN-11` で決まっている）。テスト仕様 3.1 の「関連チェックの違反の後のページ移動」（仕様が決めていない）は、司令役が終わりの判断で扱う。今の実装は、ページ移動の `ClearMessages` で消える。
