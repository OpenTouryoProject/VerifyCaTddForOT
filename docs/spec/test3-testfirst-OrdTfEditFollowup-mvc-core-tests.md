# テスト仕様：受注詳細（登録・編集）の 17 回目の申し送りの片付け・ケース 2（MVC_Sample_Core・net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@80dbe49（ブランチ proxy/ord-management。決定記録 `LLD/Decisions` を含む）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「MVC」・「データベース」。
対象の仕様：[OrdTfEditFollowup](./test3-testfirst-OrdTfEditFollowup.md) の **2（顧客住所の期待。ケース 2 の E2E 3 か所）と 3（出荷済になっていた受注の競合の再表示・単価と割引率の＊・廃番の商品の選択・明細 0 件の編集）**。1（キャンセルで入力途中の日付）は対象の仕様でケース 1 だけと書かれていたが、**ケース 2 にも同じ欠けがあり、決定のレポートの決定 2（代行。依頼 053。GO：この回で直す）で範囲を広げた**（10 章。対象の仕様のファイルは直さず、範囲の根拠は決定 2）。4（温め）はケース 3 だけ（ケース 2 の扱いは 5 章 5-3）。
決定のレポート：[decisions](./test3-testfirst-OrdTfEditFollowup-decisions.md)の**決定 1**（顧客住所・宛先の「詰め」の確かめ方。(a) に決まった。代行。依頼 052）と**決定 2**（ケース 2 のキャンセルをこの回で直す。GO。代行。依頼 053）をここに当てる。
写し元（期待は仕様と決定記録から起こし、写したものは 2.2 の表で 1 件ずつ突き合わせた）：[OrdTfEditCase13 ケース 1](./test3-testfirst-OrdTfEditCase13-mvc-tests.md) の C-1・C-70・C-74・C-74b・C-76・C-77・C-78（`MVC_Sample\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs` の対応するテスト）。顧客住所の確かめ方：[ケース 1 のテスト仕様 5.2](./test3-testfirst-OrdTfEditFollowup-mvc-tests.md)・[ケース 3 のテスト仕様 1.1](./test3-testfirst-OrdTfEditFollowup-webforms-tests.md)（同じ考え方。承認済み）。
ケース 2 の前の回：[OrdTfEdit](./test3-testfirst-OrdTfEdit-mvc-core-tests.md)・[OrdTfDetail](./test3-testfirst-OrdTfDetail-mvc-core-tests.md)・[OrdTfReport](./test3-testfirst-OrdTfReport-mvc-core-tests.md)。**そのケースの期待は、この文書が書き換えるもの（MA-1〜MA-3・MC-4）のほかは変えない**（足すだけ）。

## 0. 進め方の前提

- **作るのは E2E の変更だけ**：`MVC_Sample_Core\MVC_Sample.E2ETests\` の `OrdTfEditScreenTests.cs`（MC-1〜MC-7・MA-2・MF-1〜MF-4）、`OrdTfDetailScreenTests.cs`（MA-1）、`OrdTfReportScreenTests.cs`（MA-3）、`AddressGap.cs`（新規。MA-1 の部品）。**B層（`Shared\`）・SQL は変えない**（顧客住所の B層のテストはケース 1 の回で直した）。足した確かめが B層の誤りで落ちたら、作りの誤りとして決定のレポートに書いて止まる（対象の仕様の範囲外）。
- 変える実装（段 4 の見込み。段 2 の実測で確かめる）：`MVC_Sample_Core\MVC_Sample\Controllers\OrdTfController.cs`（`Save` の ERR-CONFLICT と、`Edit` の出荷済の戻し。DEC-ORD-87。検証エラーの描き直しの商品の選択肢。DEC-ORD-89）、`Views\OrdTf\Edit.cshtml`（単価・割引率の列見出しの＊。DEC-ORD-88。明細入力表の見出しは 226〜232 行。**`btnCancel`〔519〜522 行〕の、入力途中の日付を変更ありとみなす判定と、確認で取り消したときの形式の違反の表示。決定 2。MF-1〜MF-4**）。**`_Layout.cshtml`・共通の JS・CSS・設定（`appsettings.json`）・親クラス 1・2 は変えない**。
- 共通の前提（OrdTfEdit のケース 2 と同じ）：`[SetUp]` でログイン、E2E の日付は 2198 年、操作の前に `Expect` で要素を待つ、メッセージ領域は `MessageRows.ExpectRowsAsync`（**同じ種類の行の並びは問わない**。`MessageRows.cs` の (d) 種類ごとの 1 対 1 の対応）で確かめる。
- **件数**：テストを流す前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と違えば止まって報告（受注 ID の最大 11077 は比べない）。**段 1 は流さない**（この文書を書いた時点の値は上と同じ：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。2026-12-05 20:31）。
- 接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- **B層（`Shared\`）を壊す確かめをしたとき**（MA-1 の 3.3、MC-3 の 2.3）は、戻した後に B層のテストを net10.0 → net48 の順に全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」。ケース 1 の段 2 の教訓：戻した後の全件を流す）。壊さなければ、B層は変えないので流さない。
- **設定の実物**：`MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj` は `Microsoft.NET.Sdk.Web`（net10.0）で、`Startup.cs` に `AddRazorRuntimeCompilation` は無い（`MapRazorPages` だけ）。ビューはビルド時にコンパイルされるので、起動したてのビューの動的コンパイルによる時間切れは、ケース 3（Web Forms）と違って想定しない（5-3）。このケースの回は、設定を根拠にするケースを足さない。

## 1. 顧客住所の期待を決定記録より強くしない（対象の仕様の 2。決定 1）

### 1.1 決定記録と確かめ方

- DEC-ORD-18・45・65：住所・宛先の区切りは**定めない**。「テストは、各要素が順に含まれることと、空の要素が詰められることを確かめる」。**区切りの同一・先頭と末尾に何も無いことは、決定記録が定めない**（期待にすると強い）。
- **確かめ方（決定 1 の (a)。ケース 1 の 5.2・ケース 3 の 1.1 と同じ）**：**同じテストの中で、空の要素だけが違う組**の、全要素がある住所の文字列 F と、空の要素がある住所の文字列 S を取る（S は F から空にした要素を除いたもの。ほかの要素の文字は同じ）。要素を順に探し、要素と要素の間の文字列（区切り）の長さの最大を求め、**S の最大が F の最大以下**であること。順に含まれなければ失敗。区切りが空でも通る。前後の文字列・区切りの文字は見ない。
  - 部品：`AddressGap.MaxGap(string text, params string[] elems)`（新規 `AddressGap.cs`。`namespace MVC_Sample.E2ETests`。ケース 1・3 の `AddressGap.cs` と同じ考え方のケースごとの写し）。
  - **限界**（決定 1。ケースは足さない）：区切りが位置ごとに長さが違う作りで、残る区切りの長さが、ほかの位置の区切りの長さの最大以下のときは、詰めていなくても通る。区切りを 1 種類とする作り（`string.Join`。`Shared\Business\OrdTfBusiness.cs` の `JoinAddress`）が普通で、そのときは確実に落ちる。
  - E2E で文字列を取るときは `TextContentAsync`（DOM の文字そのまま）で読み、先に `Expect(...).ToContainTextAsync(...)` で待つ。**`InnerTextAsync`・`ToHaveTextAsync` は使わない**（空白が畳まれ、空白の区切りの残りが見えなくなる）。**詰めを見ない MA-2・MA-3 は、順に含まれることだけなので `ToHaveTextAsync`（正規表現）でよい**。

### 1.2 各か所の判断（ケース 2 の E2E。`MVC_Sample_Core` の `MVC_Sample.E2ETests\*.cs` と `MVC_Sample.Tests\*.cs` で `\1`・`[\s\S]`・`Jp`・`Japan`・`Ginza` を `grep` した。全部のヒットを見た）

| # | 場所 | ケース | 今 | 決定記録より強いか | この回の期待 |
| --- | --- | --- | --- | --- | --- |
| MA-1 | `OrdTfDetailScreenTests.cs` 222〜228 行 | `詳細_顧客住所は空の要素を詰めて連結する`（SC-ORD-02-I05, DEC-ORD-18） | `^A1([\s\S]*)C1\1Jp$` | **強い**（区切りの同一・前後の無し） | 顧客 K（Address `A1`・City `C1`・Region NULL・PostalCode 空文字・Country `Jp`）に加え、**全要素がある顧客 K2（`A1`・`C1`・`R1`・`P1`・`Jp`。K と A1・C1・Jp の文字が同じで、空の要素だけが違う）の受注を足し**、K の詳細で A1・C1・Jp が順に含まれ、K2 の詳細で 5 要素が順に含まれる。**詰め：`MaxGap`（K）≤ `MaxGap`（K2）**。詳細を K・K2 の順に 1 回ずつ開く（`#customerAddress` を `TextContentAsync` で読む） |
| MA-2 | `OrdTfEditScreenTests.cs` 282 行（`顧客選択_顧客情報と出荷先の既定値`。EV-ORD-302, DEC-ORD-45） | `顧客選択_顧客情報と出荷先の既定値` | `^A1([\s\S]*)C1\1R1\1P1\1Jp$`（コメントは「区切りは期待にしない」だが、期待は区切りの同一と前後の無しを求める） | **強い**（17 回目に直したのはケース 1・3 だけ。ケース 2 は残っていた） | A1・C1・R1・P1・Jp が順に含まれる（`A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp`。全要素あり。詰めは MA-1 が確かめる） |
| MA-3 | `OrdTfReportScreenTests.cs` 30〜31 行の `ShipToPattern`（`帳票_納品書の表示` 209 行・`帳票_請求書の表示` 242 行で使う。EV-ORD-501 手順 6, DEC-ORD-65） | 宛先の連結 | `^\s*ShipTo Co([\s\S]*)4-5-6 Ginza([\s\S]*)Chuo([\s\S]*)Tokyo([\s\S]*)104-0061([\s\S]*)Japan\s*$`（`\1` は無い。**前後に何も無いこと**を求める） | **強い**（前後の無し。ケース 1 の AD-5 と同じ形） | 6 要素が順に含まれる（`^\s*`・`\s*$` を外す）。`Not.ToContainTextAsync`（顧客の住所を使わない。`CustStreet`・`CustCity`・`CustLand`）は変えない。**宛先の詰めは、E2E に足さない**（ケース 1 の AD-6 は B層のテスト。E2E のレポートは全要素ありの 1 件だけで、空の要素の宛先を持たない。足すと範囲が広がる） |
| MA-4 | `OrdTfEditScreenTests.cs` 183〜200 行・673〜693 行（受注・顧客のデータの作成と `ToHaveValueAsync`） | — | 値の個別の確かめ（`#ShipAddress` = `4-5-6 Ginza` など） | 住所の連結の期待でない | **変えない** |
| MA-5 | `OrdTfEditScreenTests.cs` 編集の `編集_DBの文字列と入力の文字列はエンコードして出す`（`#customerAddress` を `ToContainTextAsync("<i>A&amp;B</i>")`） | — | エンコードの確かめ | 住所の連結の期待でない | **変えない** |
| 範囲外 | B層 `OrdTfBusinessTests.cs`・ケース 1・3 の E2E | — | — | — | ケース 1・3 の回で直した |

- **旧文書**（ケース 2 の前の回のテスト仕様の、強い正規表現を書いた行〔`test3-testfirst-OrdTfDetail-mvc-core-tests.md` 113・173・220 行、`…OrdTfEdit-mvc-core-tests.md` 144 行、`…OrdTfReport-mvc-core-tests.md` 97・109 行〕）は**書き換えない**（承認済みの記録。ケース 3 の 1.2 と同じ扱い。この文書が後の版として優先する）。
- **司令役の `grep` との差**：対象の仕様の 2 に挙がっていたのは `OrdTfEditScreenTests.cs`・`OrdTfDetailScreenTests.cs`。ケース 1 の 5.4 で申告された `OrdTfReportScreenTests.cs`（31 行。MA-3）を足した。ほかに拾えるものは無い（上の `grep` の全部のヒットを MA-1〜MA-5 で分けた）。

### 1.3 MA-1 の段 2 の見込み

- **最初から通る**（HEAD の `JoinAddress` は空の要素を詰め、区切りは 1 種類）。MA-2・MA-3 も最初から通る（緩めるだけ）。
- **壊す確かめ**（TESTING.md 4。`Shared\Business\OrdTfBusiness.cs` を一時的に壊す。ケース 3 の 9.2 と同じ）：
  - **壊し方 A**：`JoinAddress` の、空の要素を除く条件 `if (!string.IsNullOrWhiteSpace(s)) list.Add(s);` を `list.Add(s);` にして Core のサイトを組み直し、MA-1 が `But was:`（区切りの長さの超過）で落ちることを確かめる。落ち方の例（実際の値）を書く。
  - **壊し方 B**：`JoinAddress` の連結の前に要素の並びを逆にして（`list.Reverse()`）組み直し、**MA-1・MA-2・MA-3 が落ちる**ことを確かめる（要素の順を確かめていること。MA-2・MA-3 は緩めた後も順は見ている）。
  - 戻した後：元の内容に戻し、更新時刻を今にして組み直し、`git diff` で `Shared\` に差分が無いことを見る。**B層を net10.0 → net48 の順に全件流す**（0 章）。

## 2. 出荷済になっていた受注の競合の再表示・＊・廃番の選択・明細 0 件（対象の仕様の 3。DEC-ORD-87〜90）

### 2.1 決定記録（`LLD/Decisions/Orders.md` 1039〜1085 行）

| 決定 | 内容（要点） | この回のケース |
| --- | --- | --- |
| DEC-ORD-87 | 編集中に他の利用者が出荷を確定し（`RowVersion` が進んだ）、保存して `ERR-CONFLICT` になったとき、**受注詳細（照会）へ戻し、共通メッセージ領域に `ERR-CONFLICT` のエラーと「出荷済の受注は編集できません。」のエラーの 2 行**を出す（順は問わない） | MC-2・MC-3 |
| DEC-ORD-88 | **単価・割引率の列見出しにも＊**を付ける（顧客・担当者・受注日・商品・数量の見出しの＊は元から） | MC-1 |
| DEC-ORD-89 | 保存の検証エラーで描き直すとき、廃番になった商品の選択は**その行の選択を残し、その行の選択肢だけに廃番の商品を足す**（編集で開いた既存の廃番の明細と同じ形）。保存は、そのまま廃番の検証で止まる | MC-4・MC-5・MC-6 |
| DEC-ORD-90 | 明細が 0 件の受注を編集で開いたら、登録の初期表示と同じ**空行を 1 行**出す（小計 0.00・合計は送料だけ）。そのまま保存すれば、空の行は必須の検証で止まる（DEC-ORD-43） | MC-7 |

### 2.2 写し元（ケース 1 の C-1・C-70・C-74・C-74b・C-76・C-77・C-78）との突き合わせ

| 写し元の項目 | ケース 2（MVC_Sample_Core）での扱い | 理由 |
| --- | --- | --- |
| C-1 は登録の初期表示の全体（受注情報・出荷先・明細・ボタン・配置・＊） | **足すのは「＊」だけ**：ケース 2 の `登録_初期表示`（205〜245 行）は C-1 の期待のうち＊の確かめだけを持たない。残りは既にある | 既存のテストへの追加。HEAD の見出し：顧客・担当者・受注日のラベルと、明細の商品・数量の列見出しは＊が付いている（`Edit.cshtml` 125・135・157・226・230 行）が、**テストは持っていない**ので、DEC-ORD-88 の列も含めて足す（C-1 と同じ 7 か所） |
| C-74b の「`#btnMain1` は保存の POST の応答を待って押す」 | ケース 2 も同じ：保存の POST（`/OrdTf/Save`）の応答（302）を待つ（`page.RunAndWaitForResponseAsync`。`WaitForLoadStateAsync` は押した直後の前のページの状態ですぐ戻るので使わない）。**応答の後に `GetOrder` で DB を読む**（応答の前に読むと保存の処理より前） | ケース 2 の保存は PRG（成功・ERR-CONFLICT・ERR-NOTFOUND は `RedirectTo…`。`OrdTfController.cs` 545〜612 行）。POST の応答は 302 |
| C-74b の「受注詳細へ戻る」 | 保存の POST の後は、302 の先（`/OrdTf/Edit` → 出荷済なら `/OrdTf/Detail`）まで追い、最後に**受注詳細**が表示される。画面は `Expect` が待つ | ケース 2 は、ケース 1 と違い、編集の再読み込み（GET）が間に入る。メッセージは TempData で引き渡される（`TempEditMessage`・`TempDetailMessage`） |
| ケース 1 の作りとの違い（C-74b の「残らない」の確かめ） | ケース 2 の今の作りは、`Save` が ERR-CONFLICT を `TempEditMessage` に積んで編集へリダイレクトし（604 行）、`Edit` は出荷済なら `TempEditMessage` を取り出す（540 行の `PopMessages`）**より前に**詳細へ戻る（530〜534 行）。TempData は読まれるまで残る（`PushMessage` は `Peek` で積み足す。366〜372 行）ので、**古い ERR-CONFLICT が次に開いた画面に出うる**。ケース 1（`MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs` 391〜399 行）は先に取り出してから詳細へ運ぶので残らない | MC-2 の最後に、同じページで登録を開いて `#messageArea` が空であることを足した。段 4 の直し方（Save の側で 2 行を積む等）によっては、詳細の 2 行が通ったままこの残りが続くため |
| C-74b の「`#messageArea` がエラーの 2 行（順は問わない）」 | `ExpectRowsAsync(Loc("#messageArea"), ErrorRow(MsgConflict), ErrorRow(MsgShipped))`。`MsgConflict` は `OrdTfEditScreenTests.cs` 21 行、`MsgShipped` は 22 行（ケース 2 の既存の定数。**詳細の「編集」の文言 `MsgShippedFromDetail`〔23 行〕とは別**。DEC-ORD-87 は「出荷済の受注は編集できません。」） | `ExpectRowsAsync` は同じ種類の行の並びを問わない（`MessageRows.cs` の (d)） |
| C-70 の「顧客・担当者・受注日・要求納期が保持される」 | 既存の `保存_検証エラーが複数なら1行ずつ出る`（1629〜1647 行）が既に確かめている（`#CustomerID`・`#EmployeeID`・`#OrderDate`・`#RequiredDate`）。**足すのは、廃番にした商品の選択が残ること**（コメント「廃番にした商品の明細の選択は期待にしない」を、DEC-ORD-89 の期待に変える） | 既存のテストの書き換え（弱める側ではなく、強める側） |
| C-76・C-78 の商品名 `EditTf A`・`EditTf B` | `data.NewProduct(name: "EditTf A", …)`（ケース 2 の `TestData.NewProduct` は `name` を持つ） | 商品名の昇順で開いたときの 1 行目を A にする（EV-ORD-301 手順 3-4。C-78 のため） |
| C-76・C-78 の「行は位置でなく選択で探す」 | 同じ：`Lines.Filter(Has = ".line-product option:checked[value='<ID>']")` | 描き直しの後の並びは仕様に無い |
| C-77 の「`.line-product-error` が空でなく `text-danger`」 | 同じ（`Edit.cshtml` 249 行に `line-product-error text-danger`）。`Danger`・`NonEmpty` は `OrdTfEditScreenTests.cs` の既存の補助 | — |
| C-77 の「送料 `5.00`・明細を入れない」 | `NewEditOrder(c)`（送料 5.00。明細を入れない）。ケース 1 と同じ | — |
| ケース 1 は `OpenEditChangeAndShipAsync`・`ClickSaveAndWaitPostAsync`（補助） | ケース 2 の `OrdTfEditScreenTests.cs` に同じ形の補助を足す（作り方の決定。7 章） | ケース 2 の `TestData.ShipOrder` は既に有る（334 行。`ShippedDate` = 今日・`RowVersion + 1`） |

### 2.3 ケース

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| MC-1 | 登録_初期表示（**既存のテストへの追加**。`登録_初期表示`） | DEC-ORD-88, 共通仕様 4 節（必須の＊）, SC-ORD-03-I01・I16（既存の根拠に足す） | Ctx | 登録を開く（`/OrdTf/Edit?mode=new`。既存の操作のまま） | 既存の期待のまま、**足す**：**必須の「＊」**：`label[for='CustomerID']`・`label[for='EmployeeID']`・`label[for='OrderDate']` のテキストが「＊」で終わる。`#lineList thead th` のうち、先頭が「商品」「単価」「割引率」「数量」の見出しが、それぞれ 1 つで、テキストが「＊」で終わる（**単価・割引率が DEC-ORD-88**。ほかは元から付いているが、テストが無かったので足す） |
| MC-2 | 保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す | DEC-ORD-87, EV-ORD-301（ページ読み込みの出力に ERR-CONFLICT は無い）, ORD-T4, ERR-CONFLICT, EV-ORD-301 手順 3-2, EV-ORD-308 手順 4-2, 規約：同時に当たるメッセージ, 規約：画面共通（当たらないメッセージは出さない） | `NewCtx()` の編集用の受注（`NewEditOrder`。未出荷）に明細 1 行（`c.P1`・単価 10.00・数量 1・割引 0） | 編集を開く（`#orderId` を待つ）→ `#ShipCity` に `Osaka` → テストが `TestData.ShipOrder(o)`（他の利用者の出荷確定。`RowVersion` が進む）→ `#btnMain1`（保存の POST の応答を待つ） | **受注詳細**が表示される（`#detailList` が見える・`#orderId` = 受注 ID。編集の `#CustomerID` が 0 件）。`#messageArea` がエラーの 2 行：「他の利用者によって更新されています。最新の内容を読み込み直してください。」（`MsgConflict`）と「出荷済の受注は編集できません。」（`MsgShipped`）。DB：`ShipCity` = `Chuo`（元のまま）・`ShippedDate` = 今日・`RowVersion` が `ShipOrder` の後の値のまま。**詳細を確かめた後、同じページで `/OrdTf/Edit?mode=new` を開き、`#orderId` =「（登録時に採番）」を待ってから `#messageArea` が空**（ERR-CONFLICT の行が古いまま残って、次に開いた画面に出ない） |
| MC-3 | 保存_編集中に出荷確定された後の保存は受注を書き換えない | ORD-T4, EV-ORD-308 手順 4-2, ERR-CONFLICT, DEC-ORD-34 | MC-2 と同じ（明細 1 行。無いと検証エラーで止まり、RowVersion の守りが無くても通る） | MC-2 と同じ操作（保存の POST の応答を待つ） | **DB の状態だけ**：`ShipCity` = `Chuo`・`ShippedDate` = 今日・`RowVersion` が `ShipOrder` の後の値のまま（書き換わっていない）。保存の後の画面・メッセージは確かめない（MC-2 が確かめる）。**応答の後に `GetOrder` で DB を読む**（応答の前に読むと保存の処理より前で、必ず `Chuo` になり通ってしまう） |
| MC-4 | 保存_検証エラーが複数なら1行ずつ出る（**既存のテストの期待の書き換え**。登録で廃番にした商品の選択が残る） | EV-ORD-308 手順 1, ERR-VALIDATION, ORD-T3, OD-T3, DEC-CMN-04, DEC-ORD-31, DEC-ORD-89（既存の根拠に足す） | 既存のまま（登録を開く。K・E、`#OrderDate` `2198-04-02`・`#RequiredDate` `2198-04-01`、在庫のある商品 P を 1 行。保存の前にテストが `SetDiscontinued(P)`）→ `#btnMain1` | 既存の操作のまま | 既存の期待のまま、**足す**：**廃番にした P の選択は残る**（DEC-ORD-89）：再描画の後、選択された `option` の value が P の ID の行が 1 行あり、その行の選択肢に P がある。**コメント「廃番にした商品の明細の選択は期待にしない」は、この期待に書き換える**（根拠 DEC-ORD-89） |
| MC-5 | 保存_編集で足した行の商品が廃番になっても再描画でその行の選択を残す | DEC-ORD-89, ERR-VALIDATION, OD-T3, EV-ORD-308 手順 1・4-3 | 編集用の受注（明細 1 行：`c.P1`）。商品 P（廃番でない。在庫 100） | 編集を開く → `#btnAddLine` → 2 行目の `.line-product` で P を選ぶ（数量 1）→ テストが `SetDiscontinued(P)` → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#messageArea` が「廃番商品は指定できません。」のエラー 1 行。**行は位置でなく選択で探す**：`#lineList tbody tr` が 2 行。選択された `option` の value が P の ID の行が 1 行あり、その行の選択肢に P がある。選択が `c.P1` の行の選択肢に P が無い（その行の選択肢だけに足す）。DB：明細は 1 行のまま・受注の `RowVersion` = 1 |
| MC-6 | 保存_編集で商品を替えた行の商品が廃番になっても再描画でその行の選択を残す | DEC-ORD-89, ERR-VALIDATION, OD-T3, EV-ORD-308 手順 1・4-3, DEC-ORD-49 | 編集用の受注（明細 A・B の 2 行。A・B は廃番でない商品。在庫 100。**商品名は A =「EditTf A」・B =「EditTf B」**で、開いたときの 1 行目が A になる）。商品 P（廃番でない。在庫 100） | 編集を開く → 1 行目（A の行。`.line-product` が A であることを前提として確かめる）の `.line-product` を P に替える（数量はそのまま）→ テストが `SetDiscontinued(P)` → `#btnMain1` | 編集に留まる（`#orderId` = 受注 ID）。`#messageArea` が「廃番商品は指定できません。」のエラー 1 行。**行は位置でなく選択で探す**：`#lineList tbody tr` が 2 行。選択された `option` の value が P の ID の行が 1 行あり、その行の選択肢に P がある。もう一方の行は選択が B で、その行の選択肢に P が無い（その行の選択肢だけに足す。P の選択が失われる作りは、P を選んだ行が 0 行になり落ちる）。DB：明細は A・B のまま・受注の `RowVersion` = 1 |
| MC-7 | 編集_明細が0件の受注は空行を1行出す | DEC-ORD-90, DEC-CMN-02, ORD-T5, DEC-ORD-43, EV-ORD-301 手順 3-4, SC-ORD-03-I16 | 編集用の受注（送料 `5.00`。明細を入れない） | 編集を開く → そのまま `#btnMain1` | 開いた後：`#lineList tbody tr` が 1 行（`.line-product` が空・`.line-discount` = 0・`.line-quantity` = 1・`.line-remove` が非活性）。`#subtotal` = `0.00`・`#total` = `5.00`。`#btnMain1` が活性。保存の後：編集に留まる（`#orderId` = 受注 ID）。`.line-product-error` が空でなく `text-danger`（空の行は必須の検証で止まる。DEC-ORD-43）。DB：受注の `RowVersion` = 1・明細 0 行 |

### 2.4 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

「見込み」は `OrdTfController.cs`・`Edit.cshtml` を読んだ限りの推測で、**段 2 で実測して書き直す**。

- **MC-1**：単価・割引率の見出しが「単価」「割引率」（＊なし。`Edit.cshtml` 227・228 行）なので、その 2 つの確かめで落ちる。ほかの 5 か所は通る見込み。
- **MC-2**：保存の ERR-CONFLICT は編集の画面を再読み込みする（`Save` の `RedirectToEdit`。603〜606 行）が、`Edit` は出荷済なら詳細へ出荷済のエラーだけを引き渡して戻す（530〜534 行）ので、**詳細に出荷済の 1 行だけが出て、`ERR-CONFLICT` が出ない**見込み（決定のレポートの終わり 2 (a)）。落ちる：`#messageArea` の行の数が違う（期待 2・実際 1）。
- **MC-2 の最後の確かめ（次に開いた登録画面の `#messageArea` が空）**：HEAD では手前の 2 行の確かめで先に落ちる見込みなので、足した確かめが効くかは段 2 では分からない。**段 4 の実装の後に、足した確かめが効くことを確かめる**（例：実装を一時的に、`Save` が `TempEditMessage` にも積んだままにして、次に開いた登録画面に古い ERR-CONFLICT が出て落ちることを見る。落ち方の例を書く）。
- **MC-3**：B層が RowVersion の一致だけを見る（`UOC_OrdTfSave`）ので、**最初から通る**見込み（`row.ShipCity` = `Chuo`）。**壊す確かめ**：`Shared\Business\OrdTfBusiness.cs` の編集の更新の条件（`RowVersion` の一致）を一時的に外して組み直し、`ShipCity` が `Osaka` に書き換わって落ちることを確かめる（落ち方の例を書く）。戻した後は 0 章のとおり B層の全件を流す。
- **MC-4**：検証エラーの描き直しの商品の選択肢は、初期化の選択肢（廃番を含まない。`Save` の 615〜619 行）なので、廃番にした P の選択が残らない見込み。落ちる：選択された `option` が P の行が 0 行（`ToHaveCountAsync(1)` の失敗）。
- **MC-5・MC-6**：MC-4 と同じ原因で落ちる見込み。MC-6 は、もう一方の行（B）が B の選択のまま、という期待は通る見込み。
- **MC-7**：`BuildEditModel` が明細 0 件のときに空行を 1 行足す（`OrdTfController.cs` 763 行）ので、**最初から通る**見込み。**壊す確かめ**：その行（`if (m.Lines.Count == 0) m.Lines.Add(new OrdTfEditRow());`）を一時的に外して組み直し、`#lineList tbody tr` が 0 行で落ちることを確かめる（落ち方の例を書く）。戻したファイルは更新時刻を今にしてから組み直す。
- **MA-1〜MA-3**：1.3 のとおり（最初から通る。壊す確かめ A・B）。

## 3. 期待値の変更

**ある**（トレーラーに `Expectation-Change:`。突き合わせ役に通す）：

| ファイル | テスト | 変える期待 | 根拠 |
| --- | --- | --- | --- |
| `OrdTfDetailScreenTests.cs` | `詳細_顧客住所は空の要素を詰めて連結する`（MA-1） | `^A1([\s\S]*)C1\1Jp$`（区切りの同一・前後の無し）を、全要素ありの顧客 K2 の受注を足して `TextContentAsync` と `MaxGap` の比較（K の最大 ≤ K2 の最大）に変える。区切りを定める部分を緩め、詰めの確かめを強める | DEC-ORD-18・45（決定 1。仕様 NorthwindDbSampleSpec@80dbe49） |
| `OrdTfEditScreenTests.cs` | `顧客選択_顧客情報と出荷先の既定値`（MA-2） | `^A1([\s\S]*)C1\1R1\1P1\1Jp$` を `A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp`（要素が順に含まれること）に緩める | DEC-ORD-45 |
| `OrdTfReportScreenTests.cs` | `帳票_納品書の表示`・`帳票_請求書の表示`（MA-3。`ShipToPattern`） | `^\s*`・`\s*$` を外す（前後の無しを求めない）。6 要素が順に含まれること | DEC-ORD-65 |
| `OrdTfEditScreenTests.cs` | `保存_検証エラーが複数なら1行ずつ出る`（MC-4） | コメント「廃番にした商品の明細の選択は期待にしない」を、廃番にした商品の選択が残る期待（足す）に変える。**期待を強める変更**（弱めない） | DEC-ORD-89 |

足すだけ（期待値の変更でない）：MF-1〜MF-4（キャンセルのケース。既存のキャンセルのテストの期待は変えない）・MC-1（＊の確かめを足す）・MC-2・MC-3・MC-5・MC-6・MC-7・`AddressGap.cs`。**MC-2 は、既存のテストの期待を変えない**（ケース 2 にこの経路〔出荷済になっていた受注の保存〕のテストは無かった。対象の仕様の「1 行から 2 行へ」は、ケース 2 の期待ではなく、実装の出方の食い違い〔決定のレポート 終わり 2 (a)〕）。

## 4. 決定記録の洗い出し

| 決定 | 内容 | この回のケース |
| --- | --- | --- |
| DEC-ORD-18・45・65 | 住所・宛先の区切りは定めない・空の要素を詰める | MA-1〜MA-3（決定 1） |
| DEC-ORD-87 | 出荷済になっていた受注の ERR-CONFLICT の再表示 | MC-2・MC-3 |
| DEC-ORD-88 | 単価・割引率の列見出しの＊ | MC-1 |
| DEC-ORD-89 | 検証エラーの描き直しでの廃番の商品の選択 | MC-4・MC-5・MC-6 |
| DEC-ORD-90 | 明細 0 件の編集 | MC-7 |
| DEC-ORD-34・49 | ERR-CONFLICT で入力を捨てて最新を再表示・`OriginalProductID` | MC-3（34）・MC-6（49）。既存の期待は変えない |
| DEC-ORD-37・EV-ORD-309・規約「画面共通」・OrdTfEditCase13 の決定 8・9 | キャンセルの「変更あり」の判定（読み込み値と違うこと。入力途中の日付は変更あり）・確認で取り消したらその欄の直下に形式の違反 | MF-1〜MF-4（範囲の根拠は決定 2） |
| 当たらないもの | DEC-ORD-86（一覧へ戻るときは保持した一覧状態）は MF-2 の `登録` が戻ることだけを見る（既存の `キャンセル_登録で変更があり承認すると保持した一覧状態の一覧へ戻る` が確かめている） | — |

## 5. 作らないケースと理由

| # | 内容 | 理由 |
| --- | --- | --- |
| 5-1 | 宛先（`#shipTo`）の「詰め」の E2E | ケース 1 の AD-6 は B層のテスト。E2E のレポートは全要素ありの宛先 1 件だけで、空の要素の宛先を持たない。足すと範囲が広がる（MA-3 は順だけ） |
| 5-2 | MC-2 の ERR-CONFLICT（出荷済でない）の再表示の変更 | DEC-ORD-87 は出荷済になっていた受注だけ。出荷済でない競合は、既存の `保存_他の利用者が更新していたらERR_CONFLICTで最新を再表示する`（編集に留まり 1 行）のまま |
| 5-3 | 流しの始めの温め（WU-1 相当）を `MVC_Sample_Core\MVC_Sample.E2ETests\AppHost.cs` に足す | 対象の仕様の 4：「ケース 1・2 は、同じ形の揺れが出ていなければ足さない」。Core はビルド時にビューをコンパイルし（0 章の設定の実物）、`AppHost.cs` は `/Ping` の 200 を待ってから流す。**段 2・4 の全件の流しで、流しの始めの揺れを記録し、出れば決定のレポートに書いて人に上げる** |
| 5-4 | （作らないケースではない）キャンセルで入力途中の日付 | 決定 2（GO）で決まり、10 章に MF-1〜MF-4 を足した（旧：決まるまでケースを作らない） |

## 6. 仕様の決定

**決定 1（顧客住所の詰めの確かめ方）と決定 2（ケース 2 のキャンセルをこの回で直す）は、代行が答え済みで、ここに当てた。** 新しく人に上げる仕様の決定は無い。根拠の ID を付けられないケースも無い（MC-1〜MC-7・MA-1〜MA-3 は DEC-ORD-18・45・65・87〜90、MF-1〜MF-4 は規約「画面共通」・EV-ORD-309・DEC-ORD-37・決定 8・9）。

- **決定 2 で決まった**（決めた者：代行。依頼 053。GO：1。この回で直す。推奨どおり）。旧「決定の候補 1」（ケース 2 のキャンセルの入力途中の日付）。**事実**：`Edit.cshtml` の `btnCancel`（519〜522 行）は、変更の判定を入力欄の値の比較（`snapshot() !== initial`）だけで行い、入力途中の日付（`validity.badInput` が true で `value` が空）だけを入れてキャンセルすると確認なしで捨て、確認で取り消したときに形式の違反を出す作りも無い。範囲を広げた根拠は決定 2（対象の仕様のファイルは直さない。対象の仕様が「ケース 1 だけ」としたのは、ケース 2 の作りを確かめなかった見落とし）。
- 決定 2 の条件：ケース 1 の承認済みの形（49ad56e。[ケース 1 のテスト仕様](./test3-testfirst-OrdTfEditFollowup-mvc-tests.md) 1 章）とケース 2 の作り・テスト仕様の表を 1 件ずつ突き合わせる（ケース 1 の期待をそのまま写さない。違いは表に書く）。→ 10.1。

## 7. 実装の決定（作り方だけが変わる。テストは見えるふるまいだけを見る）

- `OrdTfEditScreenTests.cs` に、`OpenEditChangeAndShipAsync(int o)`（編集を開き `#ShipCity` を `Osaka` に変え、`TestData.ShipOrder(o)` で出荷確定を模す。出荷確定の後の `RowVersion` を返す）と、`ClickSaveAndWaitPostAsync()`（`#btnMain1` が活性なのを待ち、保存の POST の応答〔302 でよい〕を待ってから返す）を足す（ケース 1 の同名の補助の写し）。
- MC-5・MC-6 の行の探し方（`Lines.Filter(Has = ...)`）と、MC-6 の商品名（`EditTf A`・`EditTf B`）。
- `AddressGap.cs` の置き場所（`MVC_Sample_Core\MVC_Sample.E2ETests`。ケース 1・3 の写し）。
- 実装（段 4）の直し方（`Save` の ERR-CONFLICT で、出荷済になっていたかをどう見分けて詳細へ戻すか・商品の選択肢に廃番の商品をどう足すか・見出しの＊）は、段 3 の計画（`docs/plan/test3-testfirst-OrdTfEditFollowup-mvc-core.md`）で決める。**ケース 1 の作り（`MVC_Sample\MVC_Sample\Controllers\OrdTfController.cs`）を、コピーでなく見比べて決める**。
- MF-1〜MF-4 の補助：`OpenNewAsync`・`OpenEditAsync`・`DateInput`（`TypePartialAsync`・`RecordPosts`・`ExpectNoPostAsync`・`IsBadInputAsync`。**ケース 2 に既にある**）・`SubmitGuard.ExpectNoProgressDialogAsync`・`dialogs`・`acceptDialog`・`MsgCancel`・`Danger`・`NonEmpty`・`Empty` をそのまま使う。**要求納期が NULL の受注**は、`NewEditOrder` が `RequiredDate` を入れるので使わず、同じ値で `requiredDate` を省いて `data.NewOrder` で作る補助を足す（10.1 の表）。文言 T を取る手順と、各期待は 10.2。
- 実装（段 4）の直し方（`btnCancel` の判定に入力途中の日付を足す・確認で取り消したときの形式の違反の出し方）は、ケース 1 の `Views\OrdTf\Edit.cshtml`（49ad56e）を見比べて段 3 の計画で決める。**文言は保存を止めたときと同じ定数 `MSG_DATE`（292 行）を使い、同じ要素 `#<欄>Error`（`#OrderDateError`・`#RequiredDateError`）に出す**（FU-3 の T が一致するため）。
- 計画：`docs/plan/test3-testfirst-OrdTfEditFollowup-mvc-core.md`（段 3）。

## 8. 起こした仕様の更新への追随

この文書は新規。仕様（NorthwindDbSampleSpec）の版は @80dbe49（DEC-ORD-87〜90 を含む）。

## 9. 流しの方針（段 2 以降。件数は `scripts/db-counts.ps1`）

- E2E（Core）はクラスごとに trx を付けて流す（`OrdTfEditScreenTests`・`OrdTfDetailScreenTests`・`OrdTfReportScreenTests`、必要なら `OrdTfScreenTests`）。流すたびに、**時間・結果・流しの始めの揺れ（`TimeoutException`・`Expect` 以外の例外）の有無・ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet test`）との重なり**を 0 件でも報告する。
- B層は、`Shared\` を壊す確かめをしたときだけ、net10.0 → net48 の順に全件流す（0 章）。

## 10. キャンセルで入力途中の日付を変更ありとみなす（決定 2。ケース 1 の FU-1〜FU-4 に当たる MF-1〜MF-4）

根拠（範囲の根拠は決定 2）：規約 cmn-framework.md「画面共通」（キャンセルは送信を止めない。入力途中の値を変更ありとみなして確認を出し、確認で取り消したらその項目の直下に形式の違反を出す）・EV-ORD-309・DEC-ORD-37・OrdTfEditCase13 の決定 8・9（形式の違反を欄の直下に出す）・DEC-CMN-05（項目単位は項目の直下だけ）・DEC-ORD-29・30（日付の形式。文言は定めない）。

### 10.1 写し元（ケース 1 のテスト仕様 1.1・1.2 の FU-1〜FU-4。49ad56e で承認済み）との突き合わせ

| 写し元（ケース 1）の項目 | ケース 2（MVC_Sample_Core）での扱い | 理由 |
| --- | --- | --- |
| 確認は `window.confirm`（`dialogs` の記録。文言 `MsgCancel` の 1 回） | **同じ**。`dialogs`・`acceptDialog`・`MsgCancel`（26・42・45 行）が既にある | ケース 2 の `btnCancel` も `window.confirm(MSG_CANCEL)`（`Edit.cshtml` 520 行）。規約「MVC」 |
| POST は 0 件（MVC のキャンセルは入力を送らない遷移） | **同じ**：`DateInput.RecordPosts`／`ExpectNoPostAsync`（ケース 2 の `DateInput.cs` に既にある。ネットワークが落ち着いてから POST が 0 件） | ケース 2 の取り消しの後の遷移は `location.href = cancelUrl`（GET。521 行）。送信しない |
| 戻り先：登録＝保持した一覧状態の一覧、編集＝詳細 | **同じ**：登録の `cancelUrl` は `Url.Action("Back")`（`/OrdTf/Back`。保持した一覧状態を使う）、編集は `/OrdTf/Detail?id=<受注>`（`Edit.cshtml` 32 行）。登録の FU-2・FU-4 は、既存の `キャンセル_登録で変更が無ければ確認なしで一覧へ`（1043 行）と同じく `/OrdTf` を開いて `#btnNew` で入る | 戻り先の確かめは `#orderList`／`#detailList` が見えること（一覧の状態の細部は既存の C-42 に当たるテストが確かめている） |
| 入力途中の日付の入れ方（`TypePartialAsync`） | **同じ**：`DateInput.TypePartialAsync`（ケース 2 の `DateInput.cs`。`FillAsync("")` で空にしてから年月日の最初の欄に数字を 1 つ入れ、`validity.badInput` と value が空であることを前提として確かめる） | ケース 1 と同じ部品 |
| 文言 T を、同じモードの同じ欄で `#btnMain1` を押して取り（`SubmitGuard.ExpectNoProgressDialogAsync`）、同じ URL を開き直した画面で本番を行う | **同じ**：ケース 2 の submit の script も、止めたときに `#<欄>Error` に `MSG_DATE` を出したままにする（`Edit.cshtml` 524〜534 行）。同じ画面で取ると、キャンセルで何も出さない作りでも期待が通るので、開き直す。`SubmitGuard.ExpectNoProgressDialogAsync` がケース 2 に既にある | 同じ理由（FU-3 の期待が空振りにならないように） |
| 「編集」は要求納期が NULL の受注 | **同じ**：ケース 2 の `NewEditOrder` は `RequiredDate` を入れるので使わず、同じ値で `requiredDate` を省いた受注を作る（要求納期が入っていると、入力途中〔value が空〕にした時点で値が変わり、現状でも確認が出る。FU-1 の目的に当たらない） | `data.NewOrder` の引数で省ける |
| 登録の `#orderId` =「（登録時に採番）」・`#orderList` が 0 件、編集の `#orderId` = 受注 ID・`#detailList` が 0 件で「画面は移らない」 | **同じ**（ケース 2 の登録・編集の画面は `#orderId`〔登録は「（登録時に採番）」〕・`#lineList` を持ち、`#orderList`・`#detailList` を持たない） | 一覧・詳細の画面にある要素で、移っていないことを見る |
| FU-2 `登録`：`#messageArea` にエラーの行（`text-danger`）が 0 件 | **同じ**：`MessageRows.ExpectNoRowOfKindAsync(Loc("#messageArea"), MsgKind.Error)`（`OrdTfEditScreenTests.cs` で既に使っている）。登録画面の日付の欄は一覧に無いので、形式の違反の文言は期待にしない（DEC-ORD-30） | — |
| DB：登録＝K の受注数、編集＝`RowVersion` = 1・`ShipCity` が元のまま | **同じ**：`TestData.CountOrdersOfCustomer(K)`・`TestData.GetOrder(o)` | — |
| ケース 1 は初期値のある `#OrderDate` の FU-3 で「確認は現状でも出る。確かめたいのは形式の違反が直下に出ること」 | **同じ**：ケース 2 の `#OrderDate` も初期値（今日）がある。入力途中にすると value が空になり `snapshot()` が変わるので、確認は現状でも出る | — |
| 実装は `Edit.cshtml` の `btnCancel` だけ。FU-4 の壊し方はリスナー + 条件の 2 か所 | **同じ**形（ケース 2 の `Edit.cshtml` 519〜522 行）。行番号はケース 1 と違う | ケース 2 の変更は 1 ファイル |

### 10.2 ケース（ケース 1 の FU-1〜FU-4 と同じ件数：TestCase 9 件。`OrdTfEditScreenTests.cs` の「キャンセル」節に足す）

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| MF-1 | キャンセル_日付が入力途中なら変更ありとみなして確認する（TestCase：`登録`／`編集`） | EV-ORD-309 手順 1, F-3, DEC-ORD-37, 規約：画面共通, 決定 2（範囲） | `登録`：Ctx（顧客 K の受注は 0 件）。**`編集`**：Ctx と、要求納期が NULL の受注（`RequiredDate` を入れない。ほかは `NewEditOrder` と同じ）。**どちらも、入力途中にする欄以外は読み込んだ値のまま** | `登録`：`/OrdTf/Edit?mode=new` を開く（`#RequiredDate` が空）。`編集`：`/OrdTf/Edit?mode=edit&id=<受注>` を開く（`#RequiredDate` が空）。→ `#RequiredDate` に入力途中の値（`DateInput.TypePartialAsync`）→ `acceptDialog = false` → `RecordPosts` を始める → `#btnCancel` | 確認ダイアログが **1 回**出る（`dialogs` が `MsgCancel` だけ）。**POST が 0 件**（`ExpectNoPostAsync`）。**その後に**画面は移らない（`登録`：`#orderId` =「（登録時に採番）」・`#orderList` が 0 件。`編集`：`#orderId` = 受注 ID・`#detailList` が 0 件）。`#RequiredDate` の `validity.badInput` が true のまま。DB：`登録`＝K の受注が 0 件。`編集`＝`RowVersion` = 1・`ShipCity` が元のまま |
| MF-2 | キャンセル_日付が入力途中でも確認で承認すると一覧か詳細へ戻る（TestCase：`登録`／`編集`） | EV-ORD-309 手順 2・3, F-2・F-3, 規約：画面共通（入力を捨てる送信は止めない）, 決定 2 | MF-1 と同じ。`登録`：顧客 K の受注 1 件を入れ、`/OrdTf` を開いて `#btnNew` → 登録画面 | `#RequiredDate` に入力途中の値 → `acceptDialog = true` → `#btnCancel` | 確認が 1 回（`MsgCancel`）。`登録`：一覧が表示される（`#orderList` が見え `#orderId` は無い）・`#messageArea` にエラーの行が 0 件・K の受注が 1 件のまま。`編集`：受注詳細が表示される（`#detailList` が見え `#orderId` = 受注 ID）・`#messageArea` が空・DB の受注の `RowVersion` = 1 |
| MF-3 | キャンセル_日付が入力途中のまま確認で取り消すとその欄の直下に形式の違反が出る（TestCase：`登録の要求納期`／`登録の受注日`／`編集の要求納期`） | 規約：画面共通（確認で取り消したら、その項目の直下に形式の違反を出す。未入力として扱わない）, EV-ORD-309 手順 1（取り消された場合は何もしない）, F-3, VAL-DATE, DEC-ORD-30, DEC-CMN-05, 決定のレポートの決定 8・9, 決定 2（範囲） | **文言の取得**：`登録の*` は登録画面、`編集の要求納期` は**同じ受注の編集画面**を開き、対象の欄（`#RequiredDate`。`登録の受注日` は `#OrderDate`）に入力途中の値 → `#btnMain1`（画面の script が止める。`SubmitGuard.ExpectNoProgressDialogAsync`）→ その欄の `Error` の文言を `T` として控える（`T` は空でない。同じモードの同じ欄の文言と比べる。決定 9 (1)）。**次に同じ URL を開き直して**、ここから本番 | 開き直した画面で、対象の欄に入力途中の値（`TypePartialAsync`）→ **前提の確かめ：その欄の `Error` が空** → `acceptDialog = false` → `RecordPosts` を始める → `#btnCancel` | 確認が 1 回（`MsgCancel`）。**POST が 0 件**。**その後に**画面は移らない（`#orderId` が登録は「（登録時に採番）」・編集は受注 ID）。**その欄の `Error`（`#RequiredDateError` か `#OrderDateError`）が空でなく `text-danger` で、文言が `T` と同じ**（同じ欄に 2 種類の文言を出さない）。もう一方の日付の `Error` は空。入力した欄の `validity.badInput` が true のまま（入力途中の値がそのまま残る）。`#messageArea` は空。DB：`登録`＝K の受注が 0 件。`編集`＝`RowVersion` = 1 |
| MF-4 | キャンセル_日付を入力途中にしてから空に戻せば確認なしで戻る（TestCase：`登録`／`編集`） | EV-ORD-309 手順 1, DEC-ORD-37（変えて元に戻したら変更なし。選択肢 2「入力の操作をしたら変更あり」は退けられた）, 規約：画面共通, 決定 2 | MF-1 と同じ（`編集`は要求納期が NULL の受注）。`登録`：顧客 K の受注 1 件を入れ、`/OrdTf` を開いて `#btnNew` | `#RequiredDate` に入力途中の値（`TypePartialAsync`）→ `FillAsync("#RequiredDate", "")` で空に戻す → **前提の確かめ**：`IsBadInputAsync` が false で `InputValueAsync` が空 → `acceptDialog = true` → `#btnCancel` | 確認ダイアログが **0 回**（`dialogs` が空）。`登録`：一覧が表示される（`#orderList` が見え `#orderId` は無い）。`編集`：受注詳細が表示される（`#detailList` が見え `#orderId` = 受注 ID）。DB は変わらない（`登録`＝K の受注が 1 件のまま。`編集`＝`RowVersion` = 1） |

- MF-3 は、MF-1 と同じ確認の 1 回を確かめるが、MF-1 は「確認が出ること」、MF-3 は「取り消した後の欄の直下」を見る。重なりは意図（取り消しの経路であることを固定するため）。
- MF-4 は、日付の欄に入力（`input`・`keydown`）があったら変更ありの印を立てたままにする作り（DEC-ORD-37 が退けた選択肢 2）を止めるためのケース。既存の `キャンセル_編集で変更があれば確認し取り消すと何もしない` などは `#ShipCity`・`#Freight` だけを使うので、この作りを止めない。
- 取り消した後の「次の送信の判定」（決定 9 の (2)）は、このケースの外。保存の送信の止め方は既存の `保存_受注日の入力途中は形式の違反として扱い保存しない`・`保存_要求納期の入力途中は…`・`保存_形式違反で止めた後に直して保存すると送信され詳細へ遷移する` が確かめている。

### 10.3 段 2 の見込みと壊す確かめ（HEAD の実装で流して確かめる。見込みで書かない）

- **MF-1 `登録`・`編集`**：確認が出ずに一覧・詳細へ移り、確認ダイアログが 0 回で落ちる（`dialogs` の `Expected` と `But was: < >`）。
- **MF-2 `登録`・`編集`**：確認が 0 回のまま一覧・詳細へ移るので、確認の回数の確かめで落ちる。
- **MF-3 `登録の要求納期`・`編集の要求納期`**：確認が出ないので落ちる。`登録の受注日`：確認は出る（初期値のある欄で、入力途中にすると value が空になり判定が変わる）が、`#OrderDateError` が空のままで落ちる（`Expect` の失敗）。
- **MF-4 `登録`・`編集`は、HEAD の作り（値の比較）では最初から通る見込み**（値が空に戻れば読み込み値と同じ）。**壊す確かめ**（TESTING.md 4）：`Edit.cshtml` の script に一時的に足して落ちることを確かめる：`#OrderDate`・`#RequiredDate` の `input` で変更ありの印（`dateTouched`）を立てるリスナーと、`btnCancel` の判定でその印を見る条件（**2 か所で 1 つの壊し方**。入力途中にした後に空に戻しても確認が出る作り）。落ちる見込み：`dialogs` が `MsgCancel` の 1 件になり、`Expected: empty But was: < "入力内容は保存されません。よろしいですか？" >`。足した 2 か所と戻したことを段 2 の記録に書く。**戻したファイルは更新時刻を今にしてから流す**（`Edit.cshtml` は UTF-8 BOM 付きのまま。書き換えるたびに確認）。
- **MF-1〜MF-3 で最初から通るケースがあれば**、`btnCancel` の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめる。
- **`Edit.cshtml` を書き換えた直後の最初の画面は、ビューのコンパイルで時間切れになることがある**（ケース 1 の段 2 の FU-4 の最初の壊す確かめで、`#btnNew` の click が 5 秒を超えた。Core はビルド時にコンパイルされるので、組み直した後の最初のアプリの起動の遅さによる可能性がある）。流し直して意図した落ち方を得る。時間切れは流しの揺れとして記録する。
- 段 4（実装）の後、B層は変えない（ビューだけ）ので、B層は流さない。

## 11. 段 2（Red）の結果（2026-12-05。HEAD の実装で実測。見込み 2.4・10.3 を実測で置き換えた）

### 11.1 流しの記録（件数は `scripts/db-counts.ps1`：どの流しの前後も `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。テストのデータの残りなし。trx：`C:\Users\nishi\AppData\Local\Temp\res2\r2_*.trx`）

| 流し | 開始〜終了 | 結果 | 重なり（流しの始めに見えたもの） |
| --- | --- | --- | --- |
| E2E `OrdTfEditScreenTests` 全件 | 20:44:55〜20:50:14 | 合格 77・失敗 12・合計 89（失敗は 11.2 の 12 件だけ） | 0 件 |
| E2E `OrdTfDetailScreenTests` 全件 | 20:50:15〜20:52:28 | 合格 29・失敗 0 | **このリポジトリの外の E2E**：`iisexpress.exe`（PID 32568。`/config:C:\MultiPurposeAuthSite\root\programs\Tests\E2ETests\Result\applicationhost.config /site:MPAS48`）と `iisexpresstray.exe`（PID 25512） |
| E2E `OrdTfReportScreenTests` 全件 | 20:52:32〜20:54:46 | 合格 21・失敗 0 | 上に加え、外の `iisexpress.exe`（PID 11508。`applicationhost.xs.config`）・`dotnet.exe`（PID 2072。`dotnet test C:\MultiPurposeAuthSite\root\programs\Tests\E2ETests\E2ETests.csproj …`）・`testhost.exe`（PID 30588。`…\MultiPurposeAuthSite.Tests.E2E…`） |
| B層 net10.0 全件（`MVC_Sample_Core\MVC_Sample.Tests`。**`Shared\` を壊して戻した後**） | 20:59:53〜21:00:55 | 合格 355・失敗 0 | 0 件 |
| B層 net48 全件（MSBuild で組んで `dotnet test --no-build`。同上） | 21:00:56〜21:02:02 | 合格 355・失敗 0 | 0 件 |
| E2E `OrdTfScreenTests` 全件 | 21:02:18〜21:07:55 | 合格 106・失敗 0 | 0 件（外の E2E は終わっていた） |
| E2E `OrdTfShipScreenTests` 全件 | 21:07:56〜21:09:52 | 合格 51・失敗 0 | 0 件 |

- **流しの始めの揺れ：無し**。どの流しも、`TimeoutException`・`Expect` 以外の例外は 0 件（失敗はすべて `Expect`・`Assert` の期待での失敗）。Core の `dotnet run` で組み直した後の最初の流し（Edit 20:44）も、起動の待ちを含めて揺れなし。**温め（WU-1 相当）は足さない**（5-3 のとおり）。
- 重なり：Detail・Report の流しの間、外のリポジトリの E2E（`C:\MultiPurposeAuthSite`）が動いていた。Detail は 29 件で 2 分 13 秒、Report は 21 件で 2 分 14 秒（Report は件数に対して遅い。外の E2E との重なりによる負荷とみる。結果・揺れへの影響は無し）。Screen・Ship の流しの前には外のプロセスは見えなかった。
- 流しの前後で、このリポジトリの `iisexpress`・`testhost`・`vstest` は 0 件。**終わりの確かめ（21:09 の後）で、外のリポジトリのものを含めて `iisexpress`・`testhost`・`vstest` は 0 件**。

### 11.2 Red：落ちた 12 件と落ち方（HEAD の実装。すべて `Expect`・`Assert` の失敗）

| ケース | 落ち方（実際の値） |
| --- | --- |
| MC-1 `登録_初期表示` | `Locator expected to have text matching regex '＊$' / But was: '単価'`（`#lineList thead th` の `^単価`）。顧客・担当者・受注日・商品の＊は通り、単価で止まる（割引率は単価の次なので、まだ評価されていない） |
| MC-2 `保存_出荷確定の後の保存は受注詳細へ戻りERR_CONFLICTと出荷済のエラーを出す` | `行の数が違う（期待 2：Error:他の利用者によって更新されています。… , Error:出荷済の受注は編集できません。／実際 1：[(text-danger) 出荷済の受注は編集できません。]）`。**2.4 の見込みどおり**、詳細に出荷済の 1 行だけで、`ERR-CONFLICT` が出ない。**その後の「次に開いた登録画面の `#messageArea` が空」は、手前の 2 行の確かめで落ちるので、HEAD では評価されない**（段 4 の実装の後に効くことを確かめる。段 4 の確かめに回した） |
| MC-4 `保存_検証エラーが複数なら1行ずつ出る` | `Locator expected to have count '1' / But was: '0'`（`#lineList tbody tr` を `.line-product option:checked[value='15121']` で探した行が 0 行。廃番にした P の選択が残らない） |
| MC-5 `保存_編集で足した行の商品が廃番になっても再描画でその行の選択を残す` | 同じ形：`count '1' / But was: '0'`（`value='15154'`） |
| MC-6 `保存_編集で商品を替えた行の商品が廃番になっても再描画でその行の選択を残す` | 同じ形：`count '1' / But was: '0'`（`value='15149'`） |
| MF-1 `登録`・`編集` | `Assert.That(dialogs, Is.EqualTo(new List<string> { MsgCancel }))`：`Expected is … with 1 elements, actual is … with 0 elements`（確認ダイアログが 0 回） |
| MF-2 `登録`・`編集` | 同じ：`actual is … with 0 elements`／`Missing: < "入力内容は保存されません。よろしいですか？" >` |
| MF-3 `登録の要求納期`・`編集の要求納期` | MF-1 と同じ（確認が 0 回で落ちる） |
| MF-3 `登録の受注日` | 確認は出る（初期値のある欄）が、`Locator expected to have text '日付は yyyy/MM/dd の形式で指定してください。' / But was: ''`（`#OrderDateError` が空のまま） |

- **見込み（2.4・10.3）との差**：なし（MC-1・MC-2・MC-4〜MC-6・MF-1〜MF-3 の 12 件が Red、MC-3・MC-7・MF-4×2・MA-1〜MA-3 が最初から通る、のとおり）。MC-1 の落ち方だけ、見込みの「単価・割引率の 2 つ」ではなく単価の 1 つ目で止まる（`Expect` は先に落ちた所で止まる）。

### 11.3 最初から通ったケースと壊す確かめ（TESTING.md 4。壊したファイルはすべて元に戻し、更新時刻を今にして `git status`・`git diff --stat` で差分が無いことを確かめた）

| ケース | 壊し方 | 落ち方（実際の値） |
| --- | --- | --- |
| MF-4 `登録`・`編集`（HEAD で合格） | `Edit.cshtml` に 2 か所を足した：`btnCancel` の登録の前に `var dateTouched = false; ['OrderDate','RequiredDate'].forEach(function (id) { byId(id).addEventListener('input', function () { dateTouched = true; }); });`、判定を `if ((snapshot() !== initial || dateTouched) && !window.confirm(MSG_CANCEL)) return;` に（入力途中にした後に空に戻しても確認が出る作り） | 2 件とも落ちた（20:55:52〜20:56:49）：`Assert.That(dialogs, Is.Empty) / Expected: <empty> / But was: < "入力内容は保存されません。よろしいですか？" >` |
| MC-7 `編集_明細が0件の受注は空行を1行出す`（HEAD で合格） | `OrdTfController.cs` の `if (m.Lines.Count == 0) m.Lines.Add(new OrdTfEditRow());` をコメントアウト | 落ちた（20:57:02〜20:57:45）：`Locator expected to have count '1' / But was: '0'`（`#lineList tbody tr`） |
| MC-3 `保存_編集中に出荷確定された後の保存は受注を書き換えない`（HEAD で合格） | `resource\Sql\OrdTfUpdateOrder.sql` の `AND RowVersion = @RowVersion` を `AND 1 = 1`（RowVersion の守りを外す。B層の更新の条件。この SQL は B層から読まれる） | 落ちた（20:57:56〜20:58:26）：`Expected: "Chuo" / But was: "Osaka"`（`ShipCity`。出荷確定の後の保存が受注を書き換えた）。同じ流しで MC-2 も落ちた |
| MA-1 `詳細_顧客住所は空の要素を詰めて連結する`（HEAD で合格） | **壊し方 A**：`Shared\Business\OrdTfBusiness.cs` の `JoinAddress` の `if (!string.IsNullOrWhiteSpace(s)) list.Add(s);` を `list.Add(s);` に | 落ちた（20:58:34〜20:58:52）：`空の要素の分の区切りが残っている：K=[A1 C1   Jp] K2=[A1 C1 R1 P1 Jp] / Expected: less than or equal to 1 / But was: 3` |
| MA-1・MA-2・MA-3（HEAD で合格） | **壊し方 B**：`JoinAddress` の `return string.Join(AddressSeparator, list);` を `list.Reverse(); return string.Join(…);` に | **4 件とも落ちた**（20:59:00〜20:59:30）：MA-1 `要素「C1」が順に含まれない：[Jp C1 A1]`、MA-2 `顧客選択_顧客情報と出荷先の既定値`：`Locator expected to have text matching regex 'A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp' / But was: 'Jp P1 R1 C1 A1'`、MA-3 `帳票_納品書の表示`・`帳票_請求書の表示`：`… matching regex 'ShipTo Co(…)Japan' / But was: 'Japan 104-0061 Tokyo Chuo 4-5-6 Ginza ShipTo Co'`（緩めた後も要素の順は見ている） |

- **`Shared\`（B層・`OrdTfBusiness.cs`）と `resource\Sql\` を壊したので、戻した後に B層を net10.0 → net48 の順に全件流した**（11.1。355・355 合格）。壊した 4 つのファイル（`Edit.cshtml`・`OrdTfController.cs`・`OrdTfUpdateOrder.sql`・`OrdTfBusiness.cs` の 4 つ）は、退避した写しを戻して更新時刻を今にし、`git status` で変更が残っていないことを確かめた（`Edit.cshtml` は UTF-8 BOM 付きのまま）。

### 11.4 期待値の変更に当たる差分（トレーラー `Expectation-Change:`。仕様 NorthwindDbSampleSpec@80dbe49）

| ファイル | テスト | 変えた期待 | 根拠 |
| --- | --- | --- | --- |
| `MVC_Sample_Core\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs` | `詳細_顧客住所は空の要素を詰めて連結する`（MA-1） | `^A1([\s\S]*)C1\1Jp$` を、全要素ありの顧客 K2 の受注を足して `TextContentAsync` と `AddressGap.MaxGap` の比較（K の最大 ≤ K2 の最大）に変えた（区切りを定める部分を緩め、詰めを強めた） | DEC-ORD-18・45（決定 1） |
| `…\OrdTfEditScreenTests.cs` | `顧客選択_顧客情報と出荷先の既定値`（MA-2） | `^A1([\s\S]*)C1\1R1\1P1\1Jp$` を `A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp`（要素が順に含まれること）に緩めた | DEC-ORD-45 |
| `…\OrdTfReportScreenTests.cs` | `ShipToPattern`（`帳票_納品書の表示`・`帳票_請求書の表示`。MA-3） | `^\s*`・`\s*$` を外した（前後に何も無いことを求めない。6 要素が順に含まれること） | DEC-ORD-65 |
| `…\OrdTfEditScreenTests.cs` | `保存_検証エラーが複数なら1行ずつ出る`（MC-4） | 「廃番にした商品の明細の選択は期待にしない」を、廃番にした商品の選択が残る期待（足す。`Basis("DEC-ORD-89")` も足した）に変えた。**強める側** | DEC-ORD-89 |

足しただけ（期待値の変更でない）：`登録_初期表示` への＊の確かめ（MC-1。`Basis` に DEC-ORD-88・共通仕様 4 節を足した）・MC-2・MC-3・MC-5・MC-6・MC-7・MF-1〜MF-4・補助（`NewEditOrderNoRequired`・`OpenFromAsync`・`ClickSaveAndWaitPostAsync`・`OpenEditChangeAndShipAsync`）・`AddressGap.cs`（新規）。

### 11.5 段 2 で置いた土台

- **実装（ビュー・コントローラ・B層・SQL）は変えていない**（Red のために作りを変える必要が無かった。MC-1・MC-2・MC-4〜MC-6・MF-1〜MF-3 は、HEAD の作りで期待が落ちた）。壊す確かめで一時的に変えたものは、すべて戻した（11.3）。
- 段 4 で確かめること：MC-2 の最後の確かめ（次に開いた登録画面の `#messageArea` が空）が効くこと（実装を一時的に、`Save` が `TempEditMessage` にも積んだままにして落ちることを見る）。

## 12. 段 4（Green）の結果（2026-12-05。実装を直した後）

計画：[docs/plan/test3-testfirst-OrdTfEditFollowup-mvc-core.md](../plan/test3-testfirst-OrdTfEditFollowup-mvc-core.md)。変えたもの：`MVC_Sample_Core\MVC_Sample` の `Views\OrdTf\Edit.cshtml`・`Controllers\OrdTfController.cs`・`Models\ViewModels\OrdTfEditViewModel.cs`（ケース 1 の作りと見比べて）。**テスト・B層・`Shared\`・SQL・設定は変えていない**（B層は流さない）。

### 12.1 流しの記録（件数は `scripts/db-counts.ps1`：どの流しの前後も `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。データの残りなし。trx：`C:\Users\nishi\AppData\Local\Temp\res3\r3_*.trx`）

| 流し | 開始〜終了 | 結果 | 重なり |
| --- | --- | --- | --- |
| E2E `OrdTfEditScreenTests` 全件 | 21:25:04〜21:29:46 | **合格 89・失敗 0**（段 2 で Red だった 12 件がすべて合格。MC-1 の割引率の見出しも評価されて合格） | 0 件 |
| E2E `OrdTfDetailScreenTests` 全件 | 21:29:47〜21:31:49 | 合格 29・失敗 0 | 0 件 |
| E2E `OrdTfReportScreenTests` 全件 | 21:31:51〜21:33:03 | 合格 21・失敗 0 | 0 件 |
| E2E `OrdTfScreenTests` 全件 | 21:33:04〜21:39:49 | 合格 106・失敗 0 | 0 件 |
| E2E `OrdTfShipScreenTests` 全件 | 21:39:50〜21:42:27 | 合格 51・失敗 0 | 0 件 |

- **流しの始めの揺れ：無し**（TimeoutException・Expect 以外の例外 0 件。ビューを書き換えた後の最初の流し〔Edit 21:25〕も、組み直しを含めて揺れなし）。外のリポジトリのものを含めて、流しの前後・終わりに `iisexpress`・`testhost`・`vstest` は 0 件。
- `dotnet build MVC_Sample_Core\MVC_Sample\MVC_Sample.csproj` は 0 エラー（Core のビューはビルドでコンパイルされる）。UTF-8 BOM は 3 ファイルとも付いたまま。制御文字 0 件。

### 12.2 MC-2 の最後の確かめ（次に開いた登録画面の `#messageArea` が空）が効くことの実測

壊し方：`OrdTfController.cs` の `Edit` の出荷済の分岐で、詳細へ積んだ後に `carried` を `TempEditMessage` にも積み直した（取り出した行が残る作り。古い `ERR-CONFLICT` が次の画面に残る）。MC-2 だけ流した（21:42:44〜21:43:31）。**落ちた**（詳細の 2 行は通り、最後の確かめで落ちる）：`Locator expected to have text matching regex '^\s*$' / But was: '他の利用者によって更新されています。最新の内容を読み込み直してください。'`（次に開いた `/OrdTf/Edit?mode=new` の `#messageArea`）。戻した後（退避した写しを戻し、更新時刻を今にして組み直し）：差分は計画のとおりの 3 ファイルだけ。MC-2・MF・MC-5・MC-6 の 12 件が合格（`--no-build`）。
