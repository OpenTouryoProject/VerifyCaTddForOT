# テスト仕様：受注詳細（登録・編集）の 17 回目の申し送りの片付け・ケース 1（MVC_Sample・net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@80dbe49（ブランチ proxy/ord-management。決定記録 `LLD/Decisions` を含む）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」（入力途中の値・キャンセル）・「MVC」。
対象の仕様：[OrdTfEditFollowup](./test3-testfirst-OrdTfEditFollowup.md) の 1（キャンセルで入力途中の日付）と 2（顧客住所の期待。B層を含む）。**3 と 4 はケース 2・3 の回**。
写し元（期待は仕様と規約から起こし、写したものは 1.1 の表で 1 件ずつ突き合わせた）：[OrdTfEditCase13 ケース 3](./test3-testfirst-OrdTfEditCase13-webforms-tests.md) の C-81〜C-83（入力途中の日付のキャンセル。決定 8・9）。
同じケース 1 の前の回：[OrdTfEditCase13 ケース 1](./test3-testfirst-OrdTfEditCase13-mvc-tests.md)（C-38〜C-43 がキャンセル。C-45 が入力途中の日付）。**そのケースの期待は変えない**（足すだけ）。

## 0. 進め方の前提

- **新しい画面は作らない。仕様（本文・決定記録）は変えない**（決定記録に書いた規約の適用の確かめを足す）。
- 作るもの：
  - **E2E（キャンセル）**：`MVC_Sample\MVC_Sample.E2ETests\OrdTfEditScreenTests.cs` に FU-1〜FU-4 を足す（1 章）。
  - **顧客住所の期待の直し**：B層 `Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` と、ケース 1 の `OrdTfDetailScreenTests.cs`（5 章）。**B層の作り（`Shared\Business\`）は変えない**。足した確かめが落ちたら、作りの誤りとして決定のレポートに書いて止まる（対象の仕様の範囲外）。
- 変える実装（段 4 の見込み）：`Views\OrdTf\Edit.cshtml` の `btnCancel` の click だけ（キャンセルの変更の判定に「入力途中の日付」を足し、確認で取り消したら項目の直下に形式の違反を出す）。**`_Layout.cshtml`・共通の JS・CSS・設定・親クラス 1・2 は変えない**。
- 共通の前提（OrdTfEditCase13 ケース 1 と同じ）：`[SetUp]` でログイン、E2E の日付は 2198 年、操作の前に `Expect` で要素を待つ、確認ダイアログは `page.Dialog` で受けて `dialogs` に記録し、`acceptDialog` で承認か取り消し。`MsgCancel` =「入力内容は保存されません。よろしいですか？」。
- **件数**：テストの前後に `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/db-counts.ps1`。始めの値（受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21）と違えば止まって報告（受注 ID の最大 11077 は比べない）。**段 1 は流さない**（この文書を書いた時点の値は上と同じ：`Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`）。流すのは段 2・3・4 のテストの前と後（流すたびの後）。
- 接続先は `Northwind2`。**環境の事故で残ったテストのデータは、自分で消さずに止まって報告する**。
- **B層のテストを変えるので、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す**（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。

## 1. キャンセルで入力途中の日付を変更ありとみなす（対象の仕様の 1）

### 1.1 写し元（ケース 3 の C-81〜C-83）との突き合わせ

| 写し元の項目 | ケース 1（MVC）での扱い | 理由 |
| --- | --- | --- |
| 確認は `#AjaxYesNoPseudoDialog`（サーバが応答で出す擬似ダイアログ） | **`window.confirm`**（`dialogs` の記録）。文言は `MsgCancel` の 1 回 | 規約「MVC」。確認の文言・回数は C-39 と同じ形で確かめる |
| 「キャンセルの送信は止まらない（`#btnCancel` の POST が 1 件）」 | **POST は 0 件**（MVC のキャンセルは入力を送らない遷移。`/OrdTf/Back` か詳細への GET） | 規約「画面共通」：入力を捨てる送信（キャンセル）は止めない。MVC はそもそも送らない |
| 「いいえ」の後はサーバが描き直す（欄が空で戻る） | **描き直さない**。入力欄はそのまま（`validity.badInput` が true のまま）。確認で取り消したら**画面の script がその欄の直下に形式の違反を出す** | 規約「画面共通」。ユーザーの依頼文：入力途中の値はそのまま残る（送信しないので） |
| 「文言が `T`（保存を止めたときの文言）と同じ」の `T` は、同じ画面で `#btnMain1` を押して取る | **`T` は、`登録の*` は登録画面、`編集の要求納期` は同じ受注の編集画面で `#btnMain1` を押して取り**（同じモードの同じ欄の文言と比べる。決定 9 (1)）、**その後に同じ URL を開き直した画面**（`#btnMain1` を押していない）で実際のケースを行う | MVC の script は、保存を止めた時点でエラーを欄の直下に出したままにする。同じ画面で取ると、キャンセルで何も出さない作りでも期待が通る（C-83 の期待が空振りになる） |
| 登録だけ | **登録と編集**（編集は要求納期が NULL の受注） | キャンセルは登録・編集の両方（対象の仕様の 1「ケース 1 の登録・編集のキャンセル」） |
| 受注日・要求納期のうち `#RequiredDate` だけ | 確認が出るかは `#RequiredDate`（初期値が空）で確かめる。形式の違反を出すかは `#OrderDate`（初期値あり）も確かめる | **現状**は、入力欄の値の比較で判定する（`snapshot() !== initial`）。初期値が空の欄だけ、入力途中（`value` が空）で判定が変わらず、確認が出ない。初期値ありの欄は、入力途中にすると `value` が空になり差が出るので確認は出るが、形式の違反は出ない |

### 1.2 ケース

| # | ケース | 根拠 | 前提 | 操作 | 期待 |
| --- | --- | --- | --- | --- | --- |
| FU-1 | キャンセル_日付が入力途中なら変更ありとみなして確認する（TestCase：`登録`／`編集`） | EV-ORD-309 手順 1, F-3, DEC-ORD-37, 規約：画面共通（キャンセルの変更の判定では入力途中の値を変更ありとみなす） | `登録`：Ctx。**`編集`**：Ctx と、要求納期が NULL の受注（`RequiredDate` を入れない。ほかは `NewEditOrder` と同じ）。**どちらの前提も、入力途中にする欄以外は読み込んだ値のまま** | `登録`：`/OrdTf/Edit?mode=new` を開く（`#RequiredDate` が空）。`編集`：`/OrdTf/Edit?mode=edit&id=<受注>` を開く（`#RequiredDate` が空）。→ `#RequiredDate` に入力途中の値（`DateInput.TypePartialAsync`）→ `acceptDialog = false` → `RecordPosts` を始める → `#btnCancel` | 確認ダイアログが **1 回**出る（`dialogs` が `MsgCancel` だけ）。**POST が 0 件**（`DateInput.ExpectNoPostAsync`。NetworkIdle を待つ）。**その後に**画面は移らない（`登録`：`#orderId` =「（登録時に採番）」・`#orderList` が 0 件。`編集`：`#orderId` = 受注 ID・`#detailList` が 0 件。取り消されても移る作りを、移る前の評価で通さないため）。`#RequiredDate` の `validity.badInput` が true のまま。DB：`登録`＝顧客 K の受注が 0 件。`編集`＝受注の `RowVersion` = 1・`ShipCity` が元のまま |
| FU-2 | キャンセル_日付が入力途中でも確認で承認すると一覧か詳細へ戻る（TestCase：`登録`／`編集`） | EV-ORD-309 手順 2・3, F-2・F-3, 規約：画面共通（入力を捨てる送信は止めない） | FU-1 と同じ。`登録`：顧客 K の受注 1 件を入れ、`/OrdTf` を開いて `#btnNew` → 登録画面 | `#RequiredDate` に入力途中の値 → `acceptDialog = true` → `#btnCancel` | 確認が 1 回（`MsgCancel`）。`登録`：一覧が表示される（`#orderList` が見え `#orderId` は無い）・`#messageArea` にエラーの行（`text-danger`）が 0 件（登録画面の日付の欄は一覧に無いので、形式の違反の文言は期待にしない。DEC-ORD-30）・K の受注が 1 件のまま。`編集`：受注詳細が表示される（`#detailList` が見え `#orderId` = 受注 ID）・`#messageArea` が空・DB の受注の `RowVersion` = 1 |
| FU-3 | キャンセル_日付が入力途中のまま確認で取り消すとその欄の直下に形式の違反が出る（TestCase：`登録の要求納期`／`登録の受注日`／`編集の要求納期`） | 規約：画面共通（確認で取り消したら、その項目の直下に形式の違反を出す。未入力として扱わない）, EV-ORD-309 手順 1（取り消された場合は何もしない）, F-3, VAL-DATE, DEC-ORD-30, DEC-CMN-05, 決定のレポートの決定 8・9（ケース 3 の判断。規約の適用） | **文言の取得**：`登録の*` は登録画面、`編集の要求納期` は**同じ受注の編集画面**を開き、対象の欄（`#RequiredDate`。`登録の受注日` は `#OrderDate`）に入力途中の値 → `#btnMain1`（画面の script が止める。`SubmitGuard.ExpectNoProgressDialogAsync`）→ その欄の `Error` の文言を `T` として控える（`T` は空でない。同じモードの同じ欄の文言と比べる。決定 9 (1)）。**次に同じ URL を開き直して**、**ここから本番** | 開き直した画面で、対象の欄に入力途中の値（`TypePartialAsync`）→ **前提の確かめ：その欄の `Error` が空**（まだ何も出ていない）→ `acceptDialog = false` → `RecordPosts` を始める → `#btnCancel` | 確認が 1 回（`MsgCancel`）。**POST が 0 件**（`ExpectNoPostAsync`。NetworkIdle を待つ）。**その後に**画面は移らない（`#orderId` が登録は「（登録時に採番）」・編集は受注 ID）。**その欄の `Error`（`#RequiredDateError` か `#OrderDateError`）が空でなく `text-danger` で、文言が `T` と同じ**（同じ欄に 2 種類の文言を出さない）。もう一方の日付の `Error` は空。入力した欄の `validity.badInput` が true のまま（入力途中の値がそのまま残る）。`#messageArea` は空。DB：`登録`＝K の受注が 0 件。`編集`＝`RowVersion` = 1 |
| FU-4 | キャンセル_日付を入力途中にしてから空に戻せば確認なしで戻る（TestCase：`登録`／`編集`） | EV-ORD-309 手順 1, DEC-ORD-37（決定 1：変えて元に戻したら変更なし。選択肢 2「入力の操作をしたら変更あり」は退けられた）, 規約：画面共通 | FU-1 と同じ（`編集`は要求納期が NULL の受注）。`登録`：顧客 K の受注 1 件を入れ、`/OrdTf` を開いて `#btnNew` | `#RequiredDate` に入力途中の値（`TypePartialAsync`）→ `FillAsync("#RequiredDate", "")` で空に戻す → **前提の確かめ**：`IsBadInputAsync` が false で `InputValueAsync` が空 → `acceptDialog = true` → `#btnCancel` | 確認ダイアログが **0 回**（`dialogs` が空）。`登録`：一覧が表示される（`#orderList` が見え `#orderId` は無い）。`編集`：受注詳細が表示される（`#detailList` が見え `#orderId` = 受注 ID）。DB は変わらない（`登録`＝K の受注が 1 件のまま。`編集`＝`RowVersion` = 1） |

- FU-1・FU-3 の `編集` は、要求納期が **NULL** の受注（`NewEditOrder` は `RequiredDate` を入れるので使わず、同じ値で `requiredDate` を省く）。要求納期が入っている受注では、入力途中（`value` が空）にすると入力欄の値が変わるので、現状でも確認が出る（FU-1 の目的に当たらない）。
- FU-3 の `登録の受注日` は、初期値（今日）がある欄なので、確認は現状でも出る。**確かめたいのは形式の違反が直下に出ること**（現状は出ない）。
- **FU-3 は、FU-1 と同じ確認の 1 回を確かめる**が、FU-1 は「確認が出ること」、FU-3 は「取り消した後の欄の直下」を見る。重なりは意図（FU-3 の期待のうち確認の 1 回は、取り消しの経路であることを固定するため）。
- FU-4 は、日付の欄に入力（`input`・`keydown`）があったら変更ありの印を立てたままにする作り（DEC-ORD-37 が退けた選択肢 2）を止めるためのケース。既存の `キャンセル_変更を元の値に戻せば確認なしで戻る`（C-41）は `#ShipCity` だけを使うので、この作りを止めない。
- 取り消した後の「次の送信の判定」（決定 9 の (2)）は、このケースの外。保存の送信の止め方は C-45〜C-48 が確かめている。

### 1.3 段 2 の見込み（HEAD の実装で流して確かめる。見込みで書かない）

- FU-1 `登録`・`編集`：確認が出ずに一覧・詳細へ移り、確認ダイアログが 0 回で落ちる（`dialogs` の `Expected` と `But was: < >`）。
- FU-2 `登録`・`編集`：確認が 0 回のまま一覧・詳細へ移るので、確認の回数の確かめで落ちる。
- FU-3 `登録の要求納期`・`編集の要求納期`：確認が出ないので落ちる。`登録の受注日`：確認は出るが、`#OrderDateError` が空のままで落ちる（`Expect` の失敗）。
- **FU-4 `登録`・`編集`は、HEAD の作り（値の比較）では最初から通る見込み**（値が空に戻れば読み込み値と同じ）。HEAD の実装で流して確かめる。通ったら、`Edit.cshtml` の script に一時的に足して落ちることを確かめる：`#OrderDate`・`#RequiredDate` の `input` で変更ありの印を立てるリスナーと、`btnCancel` の判定でその印を見る条件（**2 か所で 1 つの壊し方**。入力途中にした後に空に戻しても確認が出る作り）。段 2 の記録には、足した 2 か所と、戻したことを書く。落ちる見込み：`dialogs` が `MsgCancel` の 1 件になり、`Expected: empty But was: < "入力内容は保存されません。よろしいですか？" >`。実際の値を書く。戻したファイルは更新時刻を今にしてから流す。
- **FU-1〜FU-3 で最初から通るケースがあれば**、`Edit.cshtml` の `btnCancel` の該当箇所を 1 か所ずつ一時的に壊して落ちることを確かめる（戻したファイルは更新時刻を今にしてから流す。TESTING.md 4）。

## 2. 決定記録の洗い出し（この回に当たるもの）

| 決定 | 内容（要点） | ケース |
| --- | --- | --- |
| DEC-ORD-37 | 「変更あり」は読み込み値と違うこと（値を変えて元に戻したら変更なし） | FU-1・FU-2・FU-3・FU-4（FU-4 は入力途中にして空に戻したら変更なし）。**入力途中の値は、読み込み値と違うものとして扱う**（規約「画面共通」。決定記録は入力途中の値に触れない。規約の適用） |
| DEC-ORD-86 | 一覧へ戻るときは保持した一覧状態 | FU-2 `登録`（一覧の復帰。C-42 が詳細に確かめている。ここでは戻ることだけ） |
| DEC-ORD-29・30 | 日付の形式。形式の違反の文言は定めない | FU-3（文言は `T` と同じことだけ。文言そのものは期待にしない） |
| DEC-CMN-05 | 項目単位は項目の直下だけ | FU-3 |
| DEC-ORD-18・45・65 | 住所の区切りは定めない・空の要素を詰める | 5 章 |
| 当たらないもの | DEC-ORD-87〜90 はケース 2 の回（対象の仕様の 3）。ケース 1 は OrdTfEditCase13 で確かめ済み | — |

## 3. 期待値の変更

**ある**（5 章の B層・ケース 1 の `OrdTfDetailScreenTests`）。トレーラーに `Expectation-Change:`（根拠は `DEC-ORD-18`・`45`・`65`）。1 章（キャンセル）は足すだけ。
- 5 章の変更は、**区切りの文字を定める部分を緩め**（`^`・`$`・後方参照の削除）、**空の要素が詰められること（区切りの残りが無いこと）を区切りの文字を使わない形で強める**（5.2）。弱めるだけでなく強めるので、レビューは強める側も見る。

## 5. 顧客住所の期待を決定記録より強くしない（対象の仕様の 2）

### 5.1 決定記録（`LLD/Decisions/Orders.md`）

- DEC-ORD-18：住所の区切りを**定めない**。「テストは、各要素が順に含まれることと、空の要素が詰められることを確かめる」。
- DEC-ORD-45：登録・編集の顧客住所も同じ（区切りは定めない・空の要素を詰める）。
- DEC-ORD-65：帳票の宛先も同じ。
- **決定記録が定めないもの**：区切りの文字・**要素の間の区切りがすべて同じ文字列であること**・**先頭と末尾に何も無いこと**。これらを期待にすると、決定記録より強い。

### 5.2 「空の要素が詰められること」を、区切りの文字を使わずに確かめる形

- **方法**：**同じテストの中で、空の要素だけが違う組**の、**全要素がある住所の文字列 F**と、**空の要素がある住所の文字列 S**を取る（**S は F から空にした要素を除いたもの。ほかの要素の文字は同じ**。区切りが要素の値に依る作りでの取り違えを減らす。決定のレポートの決定 1 の条件）。それぞれ、要素を**順に**探し、要素と要素の間の文字列（区切り）の**長さ**を求める。**S の区切りの長さの最大が、F の区切りの長さの最大以下**であること。
  - 詰めていない（空の要素の分の区切りが残る）と、S の区切りは区切り 2 つ以上の長さになり、F の区切りの最大を超える。区切りが無い（長さ 0）作りでは、残りも長さ 0 で、利用者に見えない。
  - 区切りの文字は定めない（空白・読点・全角空白・改行・区切りなしのどれでも通る）。**区切りが位置ごとに違う作り**でも、S の最大が F の最大を超えない限り通る（超えるのは、空の要素の分の区切りが残ったときだけ）。
  - 前後（先頭・末尾）の文字列は見ない。
- 部品（テストのコードに足す。仕様ではない）：`MaxGap(string text, params string[] elems)`。`elems` が `text` に**順に**含まれなければテストを失敗させ（`Assert.Fail`。どの要素で探せなかったかをメッセージに入れる）、含まれていれば、隣り合う要素の間の文字列の長さの最大を返す。要素の探索は `StringComparison.Ordinal`、前の要素の終わりから探す。**隣り合う要素の間が空（区切りなしの作り）なら長さ 0 として数え、区切りを 1 つも見つけられなくても通る**（S の最大 0 ≤ F の最大 0）。**1 つの考え方**にして、B層と各ケースの E2E で同じ定義を使う（ケースごとの写しは可）。
  - B層のテスト：`OrdTfBusinessTests` の private static。E2E：`MVC_Sample.E2ETests` の `AddressGap.cs`（新規。`namespace MVC_Sample.E2ETests`）。
- E2E で文字列を取るときは、`TextContentAsync`（DOM の文字そのまま）で読み、先に `Expect(...).ToContainTextAsync("Jp")` で待つ。**`InnerTextAsync`・`ToHaveTextAsync` は使わない**（空白が畳まれ、空白の区切りの残りが見えなくなる）。
- **決め方**：6 章の決定 1（決定のレポートで (a) に決まった）。限界は 6 章。

### 5.3 各か所の判断（司令役の `grep` に無かった箇所を足した。5.4）

「今」の列は、HEAD のコードの正規表現。「決定記録より強いか」の「強い」は、区切りの同一・前後の無しを求めること。

| # | 場所（`OrdTfBusinessTests.cs`・ケース 1 の E2E） | ケース | 今 | 決定記録より強いか | この回の期待 |
| --- | --- | --- | --- | --- | --- |
| AD-1 | B層 1085・1087 行 | `OrdTfDetail_顧客住所は空の要素を詰めて連結する` | K0：`^A1([\s\S]*)C1\1Jp$`、K2：`^A1([\s\S]*)C1\1R1\1P1\1Jp$`。K1 == K0 | **強い**（`\1` で区切りを同じ文字列にそろえ、`^`・`$` で前後に何も無いことを求める） | K0 は A1・C1・Jp が順に含まれる。K2 は A1・C1・R1・P1・Jp が順に含まれる。**詰め：`MaxGap(a0, A1, C1, Jp)` ≤ `MaxGap(a2, A1, C1, R1, P1, Jp)`**。K1 == K0（そのまま。空文字と NULL が同じ扱い） |
| AD-2 | B層 1724 行 | `OrdTfEditInit_編集の読み込み`（`CustomerAddress`） | `^A1([\s\S]*)C1\1R1\1P1\1Jp$` | **強い** | A1・C1・R1・P1・Jp が順に含まれる（全要素あり。詰めは AD-1・AD-4 が確かめる） |
| AD-3 | B層 1919 行 | `OrdTfCustomer_電話と住所` | 同上 | **強い** | 同上 |
| AD-4 | B層 1951 行 | `OrdTfCustomer_空の要素は空`（`K0`：Region NULL・PostalCode 空文字） | `^A1([\s\S]*)C1\1Jp$`（全要素ありの基準が無く、詰めを見る形が作れない） | **強い**（区切りの同一・前後の無し）。**弱い面もある**（全要素ありの基準が無いので、後方参照を外すと詰めを見ない） | **全要素がある顧客 K2（Address `A1`・City `C1`・Region `R1`・PostalCode `P1`・Country `Jp`。K0 と A1・C1・Jp の文字が同じで、空の要素だけが違う）を足し**（`CustomerInfo(k2)`）、A1・C1・Jp が順に含まれる。**詰め：`MaxGap(K0 の住所, A1, C1, Jp)` ≤ `MaxGap(K2 の住所, A1, C1, R1, P1, Jp)`**。ほかの `Assert`（電話・Region・PostalCode が空など）は変えない |
| AD-5 | B層 4314 行 | `OrdTfReport_宛先は出荷先情報で顧客の住所ではない`（`ShipToText`） | `^ShipTo Co([\s\S]*)4-5-6 Ginza([\s\S]*)Chuo([\s\S]*)Tokyo([\s\S]*)104-0061([\s\S]*)Japan$`（`\1` なし。`^`・`$` あり） | **前後に何も無い**ことを求める点が強い（区切りの同一は求めない） | 6 要素が順に含まれる（`^`・`$` を外す）。`Not.Contain`（顧客の住所を使わない）は変えない |
| AD-6 | B層 4566・4568 行 | `OrdTfReport_宛先は空の要素を詰めて連結する` | `o0`：`^S1([\s\S]*)A1\1C1\1Jp$`、`o2`：`^S1([\s\S]*)A1\1C1\1R1\1P1\1Jp$`。`t1 == t0`・`t3 == ""` | **強い**（DEC-ORD-65 は 18・45 と同じ） | `t0`：S1・A1・C1・Jp が順に含まれる。`t2`：S1・A1・C1・R1・P1・Jp が順に含まれる。**詰め：`MaxGap(t0, S1, A1, C1, Jp)` ≤ `MaxGap(t2, S1, A1, C1, R1, P1, Jp)`**。`t1 == t0`・`t3 == ""` は変えない |
| AD-7 | ケース 1 E2E `OrdTfDetailScreenTests` 271 行 | `詳細_顧客住所は空の要素を詰めて連結する` | `^A1([\s\S]*)C1\1Jp$` | **強い** | 顧客 K（Region NULL・PostalCode 空文字）に加え、**全要素がある顧客 K2（A1・C1・R1・P1・Jp。K と A1・C1・Jp の文字が同じで、空の要素だけが違う）の受注を足し**、K の詳細で A1・C1・Jp が順に含まれ、K2 の詳細で 5 要素が順に含まれる。**詰め：`MaxGap`（K）≤ `MaxGap`（K2）**（`TextContentAsync`。5.2）。K の詳細を 1 回、K2 の詳細を 1 回開く |
| AD-8 | ケース 1 E2E `OrdTfEditScreenTests` C-3・C-7（322・399 行） | `顧客選択_顧客情報と出荷先の既定値`・`…手入力があれば確認して取り消しなら…` | `A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp`（17 回目の 15e98c5 で緩め済み） | 強くない（要素が順に含まれることだけ。全要素ありで、詰めは対象外） | **変えない** |
| AD-9 | ケース 1 E2E `OrdTfEditScreenTests` 2028・2029 行（C-72） | `編集_DBの文字列と入力の文字列はエンコードして出す` | `ToContainTextAsync`（エンコードの確かめ） | 住所の連結の期待でない | 変えない |

### 5.4 司令役の `grep` との差（申告）

司令役の `grep`（`A1([`）に挙がった「B層 3 か所」は、実際は**テストのメソッド 4 つ・`Assert` 5 行**（AD-1〜AD-4）。さらに、`grep` の式（`^A1`）で拾えなかった**宛先の B層 2 メソッド・`Assert` 3 行**（AD-5・AD-6。要素が `S1` から始まる）と、**ケース 2 の `OrdTfReportScreenTests.cs`（31 行。`^\s*ShipTo Co(…)…Japan\s*$`）**がある。
**この回（ケース 1）で変えるのは、B層（AD-1〜AD-6）とケース 1 の `OrdTfDetailScreenTests`（AD-7）**。ケース 2 の `OrdTfEditScreenTests.cs` 282 行・`OrdTfDetailScreenTests.cs` 228 行・`OrdTfReportScreenTests.cs` 31 行、ケース 3 の `OrdTfDetailScreenTests.cs` 320 行は、それぞれのケースの回。
**旧文書**（`test3-testfirst-OrdTfDetail-mvc-core-tests.md` 113・173・220 行、`…OrdTfEdit-mvc-core-tests.md` 144 行、`…OrdTfReport-mvc-core-tests.md` 97・109 行、`…OrdTfDetailCase13-mvc-tests.md` 180 行、`…OrdTfDetailCase13-webforms-tests.md` 196 行）は、**書き換えない**（承認済みの記録。この文書が後の版として優先する）。ケース 2・3 の回で、各ケースの対応する行を直す。

### 5.5 段 2 の確かめ方（予定）

- **足した確かめ（詰め）が落ちること**：`Shared\Business\OrdTfBusiness.cs` の `JoinAddress`（1091 行）を一時的に壊す（空の要素を除く条件 `!string.IsNullOrWhiteSpace(s)` を外す）。AD-1・AD-4・AD-6・AD-7 の「詰め」が、`But was:` に区切りの長さの超過を出して落ちること（B層は net10.0 で確かめる。AD-7 は E2E で、サイトを組み直す）。**落ち方の例（実際の値）を書く**。戻した後の全件の結果も書く。
- 既存の期待（緩める側）は、HEAD の実装で通ることを確かめる（緩めるだけなので、最初から通る）。
- **B層は net10.0 → net48 の順に全件**、E2E は `OrdTfEditScreenTests`（FU-1〜FU-4 と既存すべて）・`OrdTfDetailScreenTests` を流す。全件の流しでは、時間・結果・揺れの有無・ほかのテストのプロセス（`iisexpress`・`testhost`・`vstest`・`dotnet`）との重なりを 0 件でも報告する。

## 6. 仕様の決定（決定のレポートの決定 1。(a) に決まった。決めた者：代行。依頼 052）

| # | 問い | 選択肢 | 推奨と理由 | 影響するケース |
| --- | --- | --- | --- | --- |
| 決定 1（根拠：DEC-ORD-18・45・65。「空の要素が詰められること」を、区切りの文字を定めずにどう確かめるか） | 5.2 の方法でよいか | (a) 全要素がある住所の区切りの長さの最大を上限にして、空の要素がある住所の区切りの長さの最大が超えないこと（5.2）／(b) 要素が順に含まれることだけ（詰めを確かめない。15e98c5 の形）／(c) 区切りが同じ文字列であることを期待にする（今の形。決定記録より強い）／(d) 区切りに使える文字を決める（例：半角空白。DEC-ORD-18 の選択肢 1 を選び直す。仕様の決定の変更） | **(a)**。決定記録の「空の要素が詰められること」を確かめ、区切りの文字を定めない。(b) は決定記録が確かめるとしたことを落とす。(c) は 15e98c5 で強すぎると判断された形。(d) は決定記録を変える。**限界（ケースは足さない）**：区切りが位置ごとに長さが違う作りで、残る区切りの長さが、ほかの位置の区切りの長さの最大以下のとき（例：区切りが「、」と「 / 」の 2 種類で、短いほうが 2 つ残る）は、詰めていなくても通る。区切りを 1 種類とする作り（`string.Join`）が普通で、そのときは確実に落ちる | AD-1・AD-4・AD-6・AD-7 |

- **決定 1 は GO（(a)）**。段 2 で AD-1・AD-4・AD-6・AD-7 を書く。答えに添えられた条件（5.2 に反映済み）：比べる 2 つの住所は同じテストの中で空の要素だけが違う組にする／位置ごとに長さが違う区切りの限界はここ（決定 1 の限界）に書き、ケースは足さない／部品は 1 つの考え方にして B層と各ケースの E2E で同じにし、区切りなしの作りも通る形にする。
- 上のほかに、人に上げる仕様の決定は無い。**根拠の ID を付けられないケースも無い**（FU-3 の「欄の直下に出す」は規約「画面共通」。**決定記録に ID は無い**ので、根拠の欄に規約を書いた）。

## 7. 実装の決定（作り方だけが変わる。テストは見えるふるまいだけを見る）

- `btnCancel` の click の変更の判定の足し方（`snapshot() !== initial` に、入力途中の日付があるかの判定を足す）と、取り消したときの形式の違反の出し方（保存を止めたときの `MSG_DATE` と同じ文言・同じ要素 `#<欄>Error`）は、`Edit.cshtml` の中の作り方。**文言は保存を止めたときと同じ定数を使う**（FU-3 の `T` が一致するため）。
- `Edit.cshtml` は UTF-8 BOM 付きのまま（書き直すたびに確認）。`aspnet_compiler` で検証する。
- `AddressGap.cs`（E2E）と B層の `MaxGap` は、5.2 の定義。コードの置き場所は 5.2。
- 計画：`docs/plan/test3-testfirst-OrdTfEditFollowup-mvc.md`（段 3）。

## 8. 起こした仕様の更新への追随

この文書は新規（OrdTfEditCase13 ケース 1 の C-1〜C-78 を変えない）。**仕様（NorthwindDbSampleSpec）の版は @80dbe49**。

## 9. 段 2（Red）の結果（2026-12-05。HEAD の実装で実測）

### 9.1 流しの記録（開始〜終了。件数は `scripts/db-counts.ps1`：どの流しの前後も `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21`。受注 ID の最大は 11077 のまま。テストのデータの残りなし）

| 流し | 開始〜終了 | 結果 |
| --- | --- | --- |
| B層 net10.0（全件。`MVC_Sample_Core\MVC_Sample.Tests`） | 18:11:55〜18:13:23 | 合格 355・失敗 0 |
| B層 net48（全件。MSBuild で組んで `dotnet test --no-build`） | 18:14:45〜18:18:51 | 合格 355・失敗 0 |
| E2E FU のケースだけ（`キャンセル_日付`） | 18:19:05〜18:20:55 | 合格 2・失敗 7（9.2） |
| E2E `OrdTfEditScreenTests` 全件 | 18:23:16〜18:27:41 | 合格 83・失敗 7（FU の 7 件だけ）・合計 90 |
| E2E `OrdTfDetailScreenTests` 全件 | 18:27:50〜18:29:34 | 合格 35・失敗 0 |
| E2E `OrdTfScreenTests` 全件 | 18:29:34〜18:33:50 | 合格 85・失敗 0 |

- 揺れ：`TimeoutException`・`Expect` 以外の例外は、**壊す確かめの 1 回を除いて無し**。例外の 1 回：9.4 の FU-4 の最初の壊す確かめで、`登録` が `#btnNew` の click の待ちで 5 秒を超えた（`Edit.cshtml` を書き換えた直後の最初の画面。流し直して 9.4 の結果を得た）。全件の流しでは出ていない。
- 外の E2E（`C:\MultiPurposeAuthSite`）との重なり：流しの始めに見たこのリポジトリの外のプロセスは、`dotnet.exe` の MSBuild のノード 2 つ（待機中）だけ。`iisexpress`・`testhost`・`vstest` は、この回の流しの前後で 0 件。
- B層は net10.0 → net48 の順に流した（同時にでなく）。期待値を緩める側（AD-1〜AD-6）と詰めの確かめ（AD-1・AD-4・AD-6）は、HEAD の実装で最初から通った。

### 9.2 Red：落ちたケースと落ち方（FU-1〜FU-3）

HEAD の `Edit.cshtml` の `btnCancel` は、入力欄の値の比較だけで判定する。

| ケース | 落ちたか | 落ち方（実際の値） |
| --- | --- | --- |
| FU-1 `登録` | 落ちた | `Assert.That(dialogs, Is.EqualTo(...))`：`Expected is <List<String>> with 1 elements, actual is <List<String>> with 0 elements ／ Missing: < "入力内容は保存されません。よろしいですか？" >`（確認が出ずに一覧へ移った） |
| FU-1 `編集` | 落ちた | 同上（確認が 0 回で詳細へ移った） |
| FU-2 `登録`・`編集` | 落ちた | 同上（`dialogs` が 0 件。一覧・詳細へは移る） |
| FU-3 `登録の要求納期`・`編集の要求納期` | 落ちた | 同上（確認が 0 回） |
| FU-3 `登録の受注日` | 落ちた | 確認は出て（初期値あり）、`Expect(#OrderDateError).ToHaveTextAsync("日付は yyyy/MM/dd の形式で指定してください。")` が `Locator expected to have text '…' But was: ''`（`<span id="OrderDateError" class="text-danger"></span>` が空のまま） |

### 9.3 最初から通ったケース：FU-4（`登録`・`編集`）

HEAD の作り（値の比較）では、入力途中にして空に戻すと読み込み値と同じなので、確認が出ずに戻る。**最初から通る**（想定どおり）。壊す確かめで、このケースが実装を見ていることを確かめた（9.4）。

### 9.4 壊す確かめ（TESTING.md 4）

| 壊した箇所 | 壊し方 | 落ちたケース | 落ち方（実際の値） | 戻した後 |
| --- | --- | --- | --- | --- |
| `MVC_Sample\MVC_Sample\Views\OrdTf\Edit.cshtml`（2 か所で 1 つの壊し方） | script に `var dateTouched = false;` と、`#OrderDate`・`#RequiredDate` の `input` で `dateTouched = true` にするリスナーを足し（1 か所目）、`btnCancel` の判定を `(snapshot() !== initial \|\| dateTouched) && !window.confirm(MSG_CANCEL)` にした（2 か所目。日付欄に入力があれば変更ありの印を立てたままにする作り） | FU-4 `登録`・`編集`（2 件とも） | `Assert.That(dialogs, Is.Empty, "確認ダイアログが出ない")`：`Expected: <empty> But was: < "入力内容は保存されません。よろしいですか？" >` | 元の内容に戻し、更新時刻を今にした（`git status` に `Views` の差分なし）。FU-4 は戻した後の `OrdTfEditScreenTests` 全件で合格 |
| `Shared\Business\OrdTfBusiness.cs` の `JoinAddress`（1 か所） | 空の要素を除く条件 `if (!string.IsNullOrWhiteSpace(s)) list.Add(s);` を `list.Add(s);` にした（空の要素が詰められない） | B層（net10.0）の AD-1 `OrdTfDetail_顧客住所は空の要素を詰めて連結する`・AD-4 `OrdTfCustomer_空の要素は空`・AD-6 `OrdTfReport_宛先は空の要素を詰めて連結する`（3 件）／E2E AD-7 `詳細_顧客住所は空の要素を詰めて連結する`（net48。サイトを組み直して） | AD-1：`空の要素の分の区切りが残っている：K0=[A1 C1   Jp] K2=[A1 C1 R1 P1 Jp] ／ Expected: less than or equal to 1 ／ But was: 3`。AD-6：`o0=[S1 A1 C1   Jp] o2=[S1 A1 C1 R1 P1 Jp]`・同じ `1`・`3`。AD-4：`空の要素を詰める：K0=[A1 C1   Jp] K2=[A1 C1 R1 P1 Jp]`。AD-7：`K=[A1 C1   Jp] K2=[A1 C1 R1 P1 Jp]`・`Expected: less than or equal to 1 But was: 3` | `JoinAddress` を元に戻し、更新時刻を今にしてから、net48 のサイトを組み直した（`git status` に `Shared\Business` の差分なし）。B層の全件は、壊す確かめの前に両ランタイムで合格（上の表）。壊した後の B層の流しは壊した 3 件だけで、戻した後の B層の全件の流しは、コードが元と同一のため上の表の結果を戻した後の結果とする |

### 9.5 期待値の変更に当たる差分（トレーラー `Expectation-Change:`。根拠 DEC-ORD-18・45・65。仕様 NorthwindDbSampleSpec@80dbe49）

| ファイル | テスト | 変えた期待 |
| --- | --- | --- |
| `Shared\WSServer_sample.Tests\OrdTfBusinessTests.cs` | `OrdTfDetail_顧客住所は空の要素を詰めて連結する`（AD-1） | `^A1([\s\S]*)C1\1Jp$`（K0）・`^A1([\s\S]*)C1\1R1\1P1\1Jp$`（K2）を、`MaxGap(K0, A1, C1, Jp)` ≤ `MaxGap(K2, A1, C1, R1, P1, Jp)`（順に含まれなければ失敗）に変えた（区切りの同一・前後の無しを外し、詰めを強めた） |
| 同上 | `OrdTfEditInit_編集の読み込み`（AD-2）・`OrdTfCustomer_電話と住所`（AD-3） | `^A1([\s\S]*)C1\1R1\1P1\1Jp$` を `A1[\s\S]*C1[\s\S]*R1[\s\S]*P1[\s\S]*Jp` に緩めた |
| 同上 | `OrdTfCustomer_空の要素は空`（AD-4） | `^A1([\s\S]*)C1\1Jp$` を、全要素ありの顧客 K2 を足して `MaxGap` の比較に変えた（ほかの `Assert` は変えず） |
| 同上 | `OrdTfReport_宛先は出荷先情報で顧客の住所ではない`（AD-5） | `^…Japan$` の `^`・`$` を外した（6 要素が順に含まれる） |
| 同上 | `OrdTfReport_宛先は空の要素を詰めて連結する`（AD-6） | `^S1([\s\S]*)A1\1C1\1Jp$`・`…R1\1P1\1Jp$` を `MaxGap` の比較に変えた（`t1 == t0`・`t3 == ""` は変えず） |
| `MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs` | `詳細_顧客住所は空の要素を詰めて連結する`（AD-7） | `^A1([\s\S]*)C1\1Jp$` を、全要素ありの顧客 K2 の受注を足して `TextContentAsync` と `AddressGap.MaxGap` の比較に変えた |

- 足しただけ（期待値の変更でない）：FU-1〜FU-4（`OrdTfEditScreenTests.cs`）、`AddressGap.cs`（新規）、B層の `MaxGap`。

### 9.6 差し戻しの直し（段 2 のレビュー 1 往復目）の後の流し

- FU-1・FU-3 の `登録` を、表どおり**登録画面を直接開き**（`OpenNewAsync`。顧客 K の受注は入れない）、DB の確かめを「K の受注が 0 件」に直した。一覧から入る経路は FU-2・FU-4 だけ。FU-3 に `[Basis]`（決定のレポートの決定 8・9）を足し、FU-4 の `[Basis]` を規約が言う内容に直した。
- 流し直し：18:46:50〜18:47:49、E2E の `キャンセル_日付` の 9 件。合格 2（FU-4 の 2 件）・失敗 7（FU-1・FU-2・FU-3 の 7 件。落ち方は 9.2 と同じ）。件数は前後とも `Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077`。揺れ無し。
