# 計画：受注詳細の 14 回目の申し送りの片付け・ケース 3 OrdTfDetailFollowup（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms。受注一覧の出力のエンコード）

仕様：[docs/spec/test3-testfirst-OrdTfDetailFollowup.md](../spec/test3-testfirst-OrdTfDetailFollowup.md)（「直す範囲」2。段 1・2 は無い）。規約：[docs/spec/cmn-framework.md](../spec/cmn-framework.md)「Web Forms」。レビューの観点：段 4（出力のエンコード）。使うスキル：`opentouryo-layer-p-webforms-screen`・`opentouryo-comment-convention`（更新履歴の表に 1 行足す）・`opentouryo-test-e2e-web`（テストの流し方）。

## 1. 直すもの（P層の 2 行だけ。B層・SQL・`Shared\`・テストは変えない）

`WebForms_Sample\WebForms_Sample\Aspx\OrdTf\OrdTf.aspx.cs` の `ShowError`：受注日のエラー（`asp:Label` の `Text`。`asp:Label` は `Text` をエンコードせずに出力する）に B層のメッセージを入れる 2 行を、`HttpUtility.HtmlEncode` を通す（14 回目の `OrdTfDetail.aspx.cs` と同じ）。

| 行 | 今 | 直す |
| --- | --- | --- |
| `OrderDateFromError`（受注日（開始）の直下） | `this.OrderDateFromError.Text = rv.ErrorMessage;` | `this.OrderDateFromError.Text = HttpUtility.HtmlEncode(rv.ErrorMessage);` |
| `OrderDateToError`（受注日（終了）の直下） | `this.OrderDateToError.Text = rv.ErrorMessage;` | `this.OrderDateToError.Text = HttpUtility.HtmlEncode(rv.ErrorMessage);` |

- 更新履歴の表（ファイルヘッダ）に 1 行足す。`using System.Web;` は既にある。
- 今入るのは B層の固定の文言だけで、利用者の入力は入らない（対象の仕様）。文言に HTML の特殊文字が無いので、画面に出る文字列は変わらない。**テストは足さない・変えない**。

## 2. ほかに同じ書き方があるかの探し方と結果

対象：ケース 3 の受注一覧・受注詳細の画面のコード（`Aspx\OrdTf\` の `OrdTf.aspx`・`OrdTf.aspx.cs`・`OrdTfDetail.aspx`・`OrdTfDetail.aspx.cs`。designer は生成物）。「DB・B層・利用者の入力から来る文字列を、エンコードせずに `asp:Label` の `Text`・`Literal`・`InnerHtml`・`LiteralControl` などに入れる」書き方を探した。

**探した方法**
1. コードビハインドを `.Text =`・`.InnerHtml`・`.InnerText`・`Literal`・`LiteralControl`・`Response.Write`・`Dialog(`・`ToolTip`・`Attributes[` で検索し、`HtmlEncode` を通っていない代入を 1 件ずつ、代入する値の出どころを読んで分けた。
2. `.aspx` を `<%`（`<%= %>`・`<%# Eval %>` など）・`Literal`・`asp:Label`・`HtmlEncode=`・`BoundField`・`TemplateField` で検索した（コメント `<%-- --%>` と `<%@ %>` 以外の式は無い）。

**結果**

| 箇所 | 値の出どころ | 判定 |
| --- | --- | --- |
| `OrdTf.aspx.cs` `OrderDateFromError.Text`・`OrderDateToError.Text`（`ShowError`） | B層のメッセージ（`rv.ErrorMessage`） | **直す**（1 章） |
| `OrdTf.aspx.cs` `OrderDateFromError.Text = ""`・`OrderDateToError.Text = ""`（消去） | 固定の空文字 | 直さない |
| `OrdTf.aspx.cs` 共通メッセージ領域（`messageArea.InnerHtml`）・受注 ID／見出しのリンク（`LiteralControl`） | すべて `HttpUtility.HtmlEncode` を通している | 直さない（済） |
| `OrdTf.aspx.cs` `totalCount`・`pageInfo`・`pageNo` の `Text` | 整数の書式（`ToString(inv)`）と固定の文言 | 直さない（文字列が特殊文字を含まない） |
| `OrdTf.aspx.cs` `OrderDateFrom.Text = st.OrderDateFrom`・`OrderDateTo.Text = st.OrderDateTo`（復帰時に入力欄を復元） | 利用者が入力した値（Session）。ただし `TextBox` の `Text` は描画時にエンコードされる | 直さない（`asp:TextBox` はエンコードする） |
| `OrdTf.aspx.cs` ドロップダウンの `ListItem(o.Text, o.Value)`・`ListItem(s, s)`（顧客・担当者・出荷状況） | DB の会社名・担当者名 | 直さない（`ListItem` のテキストは描画時にエンコードされる） |
| `OrdTf.aspx` の `GridView`（`BoundField` 9 列） | DB の値 | 直さない（`BoundField.HtmlEncode` の既定は `true`。`HtmlEncode="false"` の指定は無い） |
| `OrdTfDetail.aspx.cs` 受注情報・出荷先の `Label`（`status`・`customerName`・`customerPhone`・`customerAddress`・`employeeName`・`shipperName`・`shipName`・`shipAddress`・`shipCity`・`shipRegion`・`shipPostalCode`・`shipCountry`） | DB の文字列 | 直さない（済。14 回目に `HtmlEncode` を通している） |
| `OrdTfDetail.aspx.cs` `orderId`・`orderDate`・`requiredDate`・`shippedDate`・`subtotal`・`freight`・`total` の `Text` | 整数・日付・金額の書式 | 直さない（特殊文字を含まない書式） |
| `OrdTfDetail.aspx` の `GridView`（`BoundField` 7 列。商品名は DB の値） | DB の値 | 直さない（`BoundField` の既定でエンコード） |
| `OrdTfDetail.aspx.cs` `messageArea.InnerHtml` | `HtmlEncode` を通している | 直さない（済） |
| `OrdTfDetail.aspx.cs` 削除の確認ダイアログ（`ShowYesNoMessageDialog`）の文言 | 固定の文言と受注 ID（整数） | 直さない（利用者・DB の文字列が入らない） |

**結論**：同じ書き方は `OrdTf.aspx.cs` の 2 行だけ。ほかは直さない。

## 3. 手順

1. 始めに、Northwind2 の件数（受注 830・明細 2155・顧客 91・商品 77・既存商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077。`sqlcmd` は SQL 認証）と、テストのプロセス（`iisexpress`・`testhost`）が無いことを確かめる。
2. 1 章の 2 行と更新履歴を直す（BOM を確認。バックスラッシュを書かないので制御文字の確認は 0 件を数える）。
3. MSBuild（`-nr:false`）で `WebForms_Sample.csproj` を組み、`aspnet_compiler`（終了コードも見る）で `.aspx` を確かめる。
4. E2E の全件を、クラスで分けて（`OrdTfScreenTests`・`OrdTfDetailScreenTests`）、trx 付きで、途中で止めずに流す。全件が合格すること。揺れ（時間切れ）は、待ちを延ばさず単独で流し直す。
5. 終わりに、Northwind2 の件数（始めと同じ）とテストのプロセスが残っていないことを確かめる。テストのデータが残ったら、自分で消さずに止まって報告する。
6. テストのファイルは変えない。直す必要があれば理由を書いて止まる。

## 4. 仮・未決

なし（仕様の決定は無い）。
