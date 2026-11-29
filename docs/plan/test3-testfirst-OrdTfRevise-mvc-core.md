# 計画：受注管理の直し OrdTfRevise（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

テスト仕様：[test3-testfirst-OrdTfRevise-mvc-core-tests.md](../spec/test3-testfirst-OrdTfRevise-mvc-core-tests.md)（NorthwindDbSampleSpec@2388fa0。決定は DEC-ORD-24・27・44・66・73〜83、DEC-CMN-08・09）
Red のコミット：7d0d086（DEC-ORD-83 のテストは 216e13c）。範囲：新しい画面は作らず、作成済みの `SC-ORD-01`〜`05` を直す。前の回の計画：[test3-testfirst-OrdTfReport-mvc-core.md](./test3-testfirst-OrdTfReport-mvc-core.md)。

## 使うスキル
`opentouryo-app-design`（設計事項）・`opentouryo-layer-b`・`opentouryo-layer-d`・`opentouryo-dao-common`（`CmnDao`）・`opentouryo-query-definition`（SQL 定義）・`opentouryo-transaction-control`（削除の出荷済の検査と削除を同じトランザクションで）・`opentouryo-layer-p-mvc`（コントローラ・ビュー）・`opentouryo-mvc-crud-screens`（一覧・詳細・編集の型）・`opentouryo-comment-convention`（更新履歴）。

## 設計事項（`opentouryo-app-design`）
| 設計事項 | 決め |
| --- | --- |
| レイヤ分割 | 変えない。P層（`OrdTfController`・ビュー・script）→ B層 `OrdTfBusiness`（`DoBusinessLogic`）→ D層（`CmnDao` ＋ `resource\Sql\`）。業務の判定（状況・削除の出荷済・`VAL-EXISTS`）は B層、日付の入力の形と警告の出し方・ページ番号の解釈は P層。親クラス 1・2 は直さない |
| 商品マスタに無い明細（`DEC-ORD-24`・66・73〜77） | 明細を読む SQL（`OrdTfDetailLines.sql`・`OrdTfEditLines.sql`）の `Products` を**外部結合**にし、`Missing`（0/1）を返す。並びは `ORDER BY CASE WHEN p.ProductID IS NULL THEN 1 ELSE 0 END, p.ProductName, od.ProductID`（NULL の先頭を使わない。`DEC-ORD-75`）。商品名の表示は B層が画面ごとに決めて返す：詳細・編集・出荷の内訳は `（商品マスタに無い：ID n）`、帳票は ID だけ（`DEC-ORD-74`）。`OrdTfDetailLine`・`OrdTfEditLine` に `MissingProduct` を持つ |
| 出荷の在庫（`DEC-ORD-77`） | 出荷ダイアログの内訳の表示だけ新しい SQL `OrdTfShipDisplayLines.sql`（外部結合）で読む。在庫の検査・引き落とし・戻しは既存の `OrdTfShipStockLines.sql`（内部結合）のまま＝商品マスタに無い明細は対象外（更新件数 0 で不足にしない） |
| 削除の出荷済（`DEC-ORD-78`・81） | `UOC_OrdTfDelete` の先頭（同じトランザクション。`ReadCommitted`）で、新しい SQL `OrdTfLockOrderShipped.sql`（`SELECT ShippedDate FROM Orders WITH (UPDLOCK, ROWLOCK)`）を読み、`ShippedDate` が NULL でなければ `BusinessApplicationException`（`MsgIdDeleteShipped` = `ORDTF009`・「出荷済の受注は削除できません。」。ロールバックはフレームワーク）。更新ロックは、検査と削除の間に出荷が割り込まないため。0 件は従来どおり後ろの `ERR-NOTFOUND`。**引数は足さない**（画面の活性・送る値を根拠にしない）。`RowVersion` の検査との先後は `DEC-ORD-80`（定めない）。P層の削除の失敗の処理は既に最新を読み直して詳細に留まる（`DEC-ORD-81`）。詳細の削除ボタンは `CanEdit`（`ShippedDate` が NULL か）で活性にする |
| 状況の判定（`DEC-ORD-27`） | `JudgeStatus` を日付の単位に：未出荷 `要求納期の日付 < 当日`、出荷済 `出荷日の日付 > 要求納期の日付`。一覧の「納期遅延」の抽出（`OrdTfSearch.xml`・`OrdTfCount.xml`）は、出荷済の側を `CAST(o.ShippedDate AS date) > CAST(o.RequiredDate AS date)`。**検索と件数の両方を直す**（`TotalCount` で確かめる） |
| 編集の保存の `VAL-EXISTS`（`DEC-ORD-76`・83） | `ValidateSave` の商品の存在の検査で、商品が無いとき、**`ResolveOrigins` が DB の `Order Details`（`OrderID`・`ProductID` の一致）で認めた行で、商品が同じ**なら違反にしない（画面が送る `Original*` を信じない。`DEC-ORD-49`）。それ以外（登録モードの行・新しい行・商品を変えた行・DB に無いのに名乗る行）は従来どおり違反。重複の検査（`VAL-DUP`）には数える。選び直して読み込み時の商品に戻した行（`DEC-ORD-83`）も、この経路で通る |
| 日付の入力（規約） | 入力欄は `<input type="date">`。値は `yyyy-MM-dd`。**P層が `yyyy-MM-dd` に厳密に合う値だけ `yyyy/MM/dd` に直して B層に渡し**（`ToSlashDate`。`^[0-9]{4}-[0-9]{2}-[0-9]{2}\z`）、合わない値（5 桁以上の年など）はそのまま B層に渡す（B層が形式の違反にする）。B層の日付の検証は変えない。入力欄に出す値・再描画・復元は `yyyy-MM-dd`。表示のテキストは `yyyy/MM/dd` のまま |
| 入力途中の日付（規約） | script が送信を止めて項目の直下に形式の違反を出す（未入力として扱わない）：一覧は検索（検索ボタン・入力欄の Enter）だけ、編集は保存、出荷は確定（`fetch` の POST を出さない）。一覧と編集のフォームは `novalidate`（ブラウザの検証の吹き出しで submit が止まると script が受けられないため）。ページ移動・並べ替えは止めない（既存の「検証エラーの後も直前の検索条件で移る」を保つ） |
| ページ番号の入力（`DEC-CMN-08`・09） | 先頭・前・`#pageNo`（`type="text"`）・次・末尾の順。Enter は見えない submit（`#btnPageGo`）を押して `Move`（`dir=goto`、`pageNoText`）へ。解釈は `ParsePageNo`：`BigInteger.TryParse` で読み、総ページ数より大きければ最終、1 未満なら 1、空・整数でない値は今のページ（Int32 を超える整数も整数）。全角・空白・符号・先頭の 0 は定めない（`BigInteger` の標準の読みに任せる）。入力欄は常に今のページ番号を出す |
| 警告（`DEC-ORD-44`・73・82） | 詳細：商品マスタに無い明細が 1 行でもあれば、`#messageArea` に警告（`text-warning`）。ほかのメッセージ（保存の完了・エラー）があるときはそちらを優先（重なりは定めない）。編集：script の `refreshWarning()` が**全行で判定**し、商品の選択・数量の変更・行の削除・読み込みのたびに呼ぶ。在庫超過（在庫が空の行は数えない）を優先して出し、無ければ商品マスタに無い行（hidden `line_missing`＝1 で、選択が読み込み時の商品のままの行）が残る間は警告、どちらも無ければ警告だけを消す。読み込み時にサーバが出したメッセージ（エラー・競合）は上書きしない |
| 選び直し（`DEC-ORD-83`） | `Edit.cshtml` の `loadProduct`：選んだ商品が、その行の読み込み時の商品で `line_missing` = 1（`isMissingRow(row)`）なら、**商品の情報を取りに行かず**、在庫の欄・hidden `line_stock` を空にし、単価・割引率・数量は今の入力のまま、`refreshWarning()` を呼ぶ（警告は `DEC-ORD-82` (b) のとおり再び出る）。保存は上の `VAL-EXISTS` の経路（B層が DB で確かめる） |
| トランザクション・データアクセス | 削除の検査は同じ B層のトランザクション。ほかは読み取りだけで変えない。`CmnDao`・SQL 定義ファイル（ASCII・CRLF）。パラメタ化は既存と同じ（`@OrderID` ほか） |
| 認証・CSRF | 変えない（コントローラ全体が `[Authorize(Cookie)]`。状態を変える POST は `[ValidateAntiForgeryToken]`。新しい POST は作らない。`Move` に `pageNoText` の引数を足すだけ） |
| 設定・メッセージ | 構成ファイルは変えない。文言は仕様のまま（`DEC-CMN-01`：メッセージ ID は実装で決める＝`ORDTF009`） |

## 実装の決定（振る舞いは変えない）
- 日付の変換を P層に置く（テスト仕様 1.1）。B層の日付のケースは変えない。
- `FillLines(rv, orderId, markDiscontinued)` の `markDiscontinued` を、商品マスタに無い行の商品名の形（詳細は付記、帳票は ID だけ）の切替にも使う（詳細 = true、帳票 = false。画面ごとの差が 1 つの真偽で足りるため引数は足さない）。
- 出荷の内訳の読み込みだけ `ReadShipDisplayLines`（外部結合）に分け、在庫の操作の `ReadShipLines`（内部結合）は変えない。
- 編集の画面の「商品マスタに無い行」の選択肢は、廃番の行（`OrigName`）と同じ仕組み（`ProductOptionsFor`）でその行にだけ足す。`OrdTfEditRow.Missing` と hidden `line_missing` で、描き直し（検証エラー）の後も保つ。
- `OrdTfController.ToSlashDate`・`ParsePageNo` は private static（共通の部品として切り出さない。一覧・編集・出荷の 3 つのアクションだけが使う）。

## 対象ファイル
- B層・SQL（`Shared\`・`resource\Sql\`。ケース1・3 と共用）
  - `Shared\Business\OrdTfBusiness.cs`（`JudgeStatus`・`UOC_OrdTfDelete`・`FillLines`・`UOC_OrdTfEditInit`・`UOC_OrdTfShipInit`・`ReadShipDisplayLines`・`ValidateSave`・定数）
  - `Shared\IfType\OrdTfReturnValue.cs`（段 2 で足し済み。変えない）
  - `resource\Sql\OrdTfDetailLines.sql`・`OrdTfEditLines.sql`（外部結合・並び・`Missing`）、`OrdTfShipDisplayLines.sql`・`OrdTfLockOrderShipped.sql`（新規）、`OrdTfSearch.xml`・`OrdTfCount.xml`（納期遅延）
- P層（`MVC_Sample_Core\MVC_Sample\`）
  - `Controllers\OrdTfController.cs`（`Move`・`ParsePageNo`・`ToSlashDate`・`CallSearch`・`BuildEditModel`・`ReadEditForm`・`Save`・`ShipSave`・`BuildShipModel`）
  - `Models\ViewModels\OrdTfEditViewModel.cs`（`OrdTfEditRow.Missing`）
  - `Views\OrdTf\Index.cshtml`（日付の型・`#pageNo`・送信の止め方）・`Detail.cshtml`（警告・削除の活性）・`Edit.cshtml`（日付の型・警告・`line_missing`・選び直し）・`Ship.cshtml`（日付の型）
  - `wwwroot\js\app\ordtf-ship.js`（出荷日の入力途中）
- 変えない：テストのファイル（`Shared\WSServer_sample.Tests\`・`MVC_Sample_Core\MVC_Sample.E2ETests\`・`MVC_Sample_Core\MVC_Sample.Tests\`）、親クラス 1・2、構成ファイル。新規・書き直したソースとビューは UTF-8 BOM（SQL 定義は ASCII・CRLF）。

## 手順
1. B層・SQL（`DEC-ORD-24`・27・66・73〜78）を直し、B層のテストを net10.0 で全件流して通す。
2. P層（日付・ページ番号・警告・削除の活性・商品マスタに無い行）を直し、ビューをビルドで確かめる（Core の `.cshtml` は `dotnet build` でコンパイルされる）。
3. **`DEC-ORD-83` の直し（`loadProduct`）の前に**、DEC-ORD-83 の E2E 2 ケースを流し、選び直しの期待で落ちることを確かめてテスト仕様 8.4 に書く。その後 `loadProduct` を直す。
4. E2E（net10.0）を全件流す。B層のテストを net48（`MVC_Sample\MVC_Sample.Tests`。MSBuild で組んでから `dotnet test <csproj> --no-build`）で全件流す。**B層は net10.0 → net48 の順に、同時にでなく**。
5. 後始末の確かめ（下の「データの確かめ」）。

## 前の回からの引き継ぎ・範囲の約束
1. **前の回の終わり 3（E2E の一時的な失敗）**：段 4 で E2E を全件流すとき、`保存_編集に成功すると詳細へ遷移し最新が出る` と、出荷のロック待ちのタイムアウト（`確定_…` 系）が再び出ないかを見る。出たら報告に書く（2 回目なので原因を調べる対象）。
2. **ケース1・3 への波及**：`JudgeStatus` と `OrdTfSearch.xml`・`OrdTfCount.xml` の直しは、ケース 1（`MVC_Sample`。net48）・ケース 3（`WebForms_Sample`）の受注一覧の状況にも効く。**終わりに、ケース 1・3 の画面の既存の E2E を流す**（段 4 の承認の後に、司令役の依頼で流す。ここは手順だけ）。
   - ケース 1（`MVC_Sample\MVC_Sample.E2ETests`。net48）：IIS Express で `MVC_Sample` を起動する（`opentouryo-test-e2e-web`。`AppHost` が起動する構成なら不要）。ポートは E2E の設定（8090）。`dotnet test <csproj>`。
   - ケース 3（`WebForms_Sample\WebForms_Sample.E2ETests`）：IIS Express で `WebForms_Sample` を起動する（`.aspx` は `aspnet_compiler` で事前検証しない＝この回は変えない）。ASP.NET State Service が要る構成なら起動する（**管理者の権限が要る操作**：`aspnet_state-stop.bat` の対の起動。`SETUP-CHANGES.md` に記録する）。
   - 通らないときは、この回の変更によるものかを切り分けて、終わりの判断に上げる。
3. **データの確かめ**（終わりに、始めと同じか）：`Northwind2` で、受注 830・明細 2155・顧客 91・商品 77、既存の商品の在庫の合計 3119、未出荷（`ShippedDate IS NULL`）21 件。`sqlcmd -S localhost -U sa -P <appsettings.json の値> -d Northwind2 -C -Q "SELECT (SELECT COUNT(*) FROM Orders), (SELECT COUNT(*) FROM [Order Details]), (SELECT COUNT(*) FROM Customers), (SELECT COUNT(*) FROM Products), (SELECT SUM(CAST(UnitsInStock AS int)) FROM Products), (SELECT COUNT(*) FROM Orders WHERE ShippedDate IS NULL)"`（テストのデータが 0 件の状態で数える。始めの値：830・2155・91・77・3119・21）。`Tf` で始まるテストのデータが 0 件か。

## 実装の確認（段 4 のレビューで残すこと）
- **5 桁の年（テスト仕様 1.1）**：画面（一覧・編集・出荷）の script が、入力途中の値と `yyyy-MM-dd` に合わない値（5 桁以上の年）を形式の違反として送信の前に止め、項目の直下に文言を出す（`type="date"` の 5 桁の年は、Chromium がフォームの送信自体を黙って止めるため。`novalidate` を付けて script が受ける）。したがって E2E `検索_5桁の年の日付は形式の違反として扱う` は、サーバの経路（P層が変換せずにそのまま B層へ渡し、B層が形式の違反にする）を通らない。表示は仕様（`DEC-ORD-09`）どおり。
- **サーバの経路**は E2E では確かめられない（script を通らない要求でしか通らない）ので、`OrdTfController.ToSlashDate` を読んで確かめた：正規表現 `^[0-9]{4}-[0-9]{2}-[0-9]{2}\z` に合う値だけを `yyyy/MM/dd` に直し、合わない値はそのまま返す（契約どおり）。レビュー役も同じく確かめた。
