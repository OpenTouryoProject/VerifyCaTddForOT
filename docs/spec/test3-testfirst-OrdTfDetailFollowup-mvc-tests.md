# テスト仕様：受注詳細の 14 回目の申し送りの片付け・ケース 1 OrdTfDetailFollowup（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5。ボタンの配置の確かめ）

起こした仕様の版：NorthwindDbSampleSpec@de77dfc（ブランチ proxy/ord-management。本文 `LLD/UI_ElementsAndEventList/Orders.md`〔`SC-ORD-01-B03`・`SC-ORD-02-B01`・`B06` の「配置」の列〕・`HLD/Common.md`・`LLD/EventSpec/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。**配置を決める決定は決定記録に無い**〔`配置`・`画面上部`・`画面下部`・`一覧の上部`・`遷移だけ` を全文検索した。当たるのは共通メッセージ領域の位置の記述だけで、ボタンの配置ではない〕ので、配置の根拠は本文の画面定義書と規約になる。`LLD/ImplementationNotes*`（実装の記録）は根拠にしていない）
規約：`docs/spec/cmn-framework.md` の「画面共通」（遷移だけのボタンはメインボタンに含めず、画面定義書の配置に従う）・「MVC」（VerifyCaTddForOT@a71046b。`cmn-framework.md` の最後の変更）、`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfDetailFollowup.md`（「直す範囲」1）
前の回のテスト仕様：[受注詳細・ケース 1（14 回目）](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)（承認・実装済み。**この文書は、その 4.1 の 3 と 4.2 の 31 に確かめを足す**。書いていないケースは変えない）。
形の参考：ケース 3 の [14 回目のテスト仕様](./test3-testfirst-OrdTfDetailCase13-webforms-tests.md)の 3・31（**形の参考だけ。期待は画面定義書と規約から起こした**。突き合わせは 2 章の表の「ケース 3 との突き合わせ」の列）。決定のレポート：[test3-testfirst-OrdTfDetailFollowup-decisions.md](./test3-testfirst-OrdTfDetailFollowup-decisions.md)（司令役が書く）

対象：`SC-ORD-02-B01`（編集。画面上部）・`SC-ORD-02-B06`（一覧へ戻る。画面下部）・`SC-ORD-01-B03`（新規登録。一覧の上部）の**配置**（見えること・要素の文書の順）。
範囲外は対象の仕様のとおり（受注一覧・受注詳細のほかの直し、`SC-ORD-03`〜`05`、ケース 2 の変更、`_Layout.cshtml`・共通の JS・CSS の変更、B層・SQL の変更、ケース 3 の画面のコード）。

> **この回の根拠の ID**：`SC-ORD-02-B01`・`SC-ORD-02-B06`・`SC-ORD-01-B03`（画面定義書の「配置」の列）、規約「画面共通」（遷移だけのボタンはメインボタンに含めず、画面定義書の配置に従う）。既存のケースの根拠（`EV-ORD-107`・`EV-ORD-201`・`EV-ORD-206`・`DEC-ORD-78` ほか）は変えない。

## 0. 進め方の前提

- 作るのは、**既存の E2E のケースに確かめを足すだけ**。新しいケース・新しいクラス・新しい補助データは作らない。変えるファイルは `MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`（4.1 の 3）と `OrdTfScreenTests.cs`（4.2 の 31）の 2 つ。
- **P層・B層・SQL・`Shared\` は変えない見込み**。今の作りが満たす見込み（`Views\OrdTf\Detail.cshtml` の `#btnEdit` は `#detailList` の前、`#btnBack` は後。`Views\OrdTf\Index.cshtml` の `#btnNew` は `#orderList` の前）。**段 2 で足した確かめが最初から通る**（Red にならない）ので、段 2 は、実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめる形で行う（`TESTING.md` 4 の 3。3 章）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行は、前の回のとおり。
- **データを書き換えるテストは無い**（足す確かめは表示の順と可視だけ。DB に何も入れ・消しをしない）。始めと終わりに、受注 830・明細 2155・顧客 91・商品 77・既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 が同じか確かめる手順は、計画に入れる（テスト仕様の範囲外。段 0 の始めに同じ値が確かめ済み〔司令役の指示：15:49〕）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足すだけなので `Expectation-Change:` は要らない。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない）

仕様が決めていない「確かめの書き方」。仕様の振る舞いは変えない。

| 対象 | 指定 |
| --- | --- |
| 「文書の順」の確かめ | ブラウザの DOM の `compareDocumentPosition`（`first` が `second` より前なら `Node.DOCUMENT_POSITION_FOLLOWING`〔4〕の印が立つ）。ケース 3 の `OrdTfDetailScreenTests.ExpectBeforeAsync(first, second)` と同じ形の**補助メソッド**を、足すクラスの中に置く（`private async Task ExpectBeforeAsync(string first, string second)`。**先に `Expect(Loc(first)).ToHaveCountAsync(1)`・`Expect(Loc(second)).ToHaveCountAsync(1)` で両方の要素が 1 つあることを待ってから**、評価して、**`pos & FOLLOWING` が立ち、かつ包含の関係が無い**（`!(pos & (Node.DOCUMENT_POSITION_CONTAINS | Node.DOCUMENT_POSITION_CONTAINED_BY))`）ことを `Assert.That(ok, Is.True, first + " が " + second + " より前にない（文書の順）")`）。2 つのクラス（`OrdTfDetailScreenTests`・`OrdTfScreenTests`）に 1 つずつ置く（**包含の関係が無いことも求める理由**：`second` が `first` の子孫のときは、`CONTAINED_BY`（16）と `FOLLOWING`（4）が両方立つ〔pos = 20〕ので、`FOLLOWING` だけを見ると、`#btnBack` を `#detailList` の中〔`<caption>`・`thead` の行など〕に置いても「後」で通ってしまう。「画面下部＝明細一覧より後」に反する）。共通のファイルにまとめない。`MessageRows.cs`・`SubmitGuard.cs`・`TestData.cs` は変えない） |
| 「見えること」 | `Expect(Loc(...)).ToBeVisibleAsync()`（**非表示でも通るのは `ToBeEnabledAsync`・`ToBeDisabledAsync` だけ**。`ToHaveAccessibleNameAsync` は `display:none`・`visibility:hidden` の要素では名前が空になって落ちる〔Playwright 1.63.0。`includeHidden = false`〕。幅・高さが 0 で外接矩形が空の要素は、アクセシブル名・活性のまま見えなくなるので、`ToBeVisibleAsync` だけが落ちる） |
| 要素の id | 14 回目のとおり（`#btnEdit`・`#btnBack`・`#detailList`・`#btnNew`・`#orderList`・`#footer-buttons`）。**id・class の追加・変更は無い** |

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すのは、既存のケースの**末尾**への確かめだけ。既存の `Expect(`・`Assert.` の行は 1 行も変えない・消さない。

| 既存のケース | 足す確かめ | 既存の期待との関係 | ケース 3 との突き合わせ（`test3-testfirst-OrdTfDetailCase13-webforms-tests.md` の 3・31） |
| --- | --- | --- | --- |
| 4.1 の 3 `詳細_メインボタンと編集と削除の活性と状況`（TestCase 3 つ） | 4 章の表の追加 A | 既存の「アクセシブル名・活性・フッタの外（`ToHaveCountAsync(0)`）」の後ろに足す。変えない | ケース 3 は `#btnEdit`・`#btnBack` が「見えて」・`#btnEdit` は `#detailList` より前、`#btnBack` は後。ケース 1 の既存は「見える」を確かめず、順も確かめない。**足りないものを足す**（A-1〜A-4） |
| 4.2 の 31 `新規登録_一覧状態を保持して登録のURLへ遷移する` | 4 章の表の追加 B | 既存の「`#btnNew` のアクセシブル名・活性・フッタの外・メインボタン・押した後の URL・復元」の前後に足す。変えない | ケース 3 は `#btnNew` が「見えて」・`#orderList` より前。ケース 1 の既存は「見える」を確かめず、順も確かめない。**足りないものを足す**（B-1〜B-3） |

- 写し元（ケース 3 の表）にあって、ケース 1 に足さないもの：なし（ケース 3 の 3・31 の配置の期待は、4 章の追加 A・B で全件を足す）。**ケース 3 に無くて足すもの**：`#btnBack` の `ToBeVisibleAsync` を、TestCase の 3 通りのすべてで確かめる（ケース 3 も同じ。差は無い）。
- 既存の期待を**弱めない**（足すだけ）ことを、段 2 でレビュー役が差分で確かめる（`git diff` で削除された行が 0 行）。
- 結論：**変わるケースは無い**。ケース数は増えない（E2E は 88 メソッド・116 テストケースのまま）。

## 3. 決定記録の洗い出し

配置を決める決定は、`DEC-CMN-01〜15`・`DEC-ORD-01〜86` の全件の題と対象を読んで**無い**。ボタンの配置は本文の画面定義書（`SC-ORD-01-B03` ＝「一覧の上部」、`SC-ORD-02-B01` ＝「画面上部」、`SC-ORD-02-B06` ＝「画面下部」）と、規約「画面共通」（遷移だけのボタンはメインボタンに含めず、画面定義書の配置に従う）が決める。

- `DEC-ORD-78`（出荷済の受注は削除できない）は、削除（`B02`）の**活性**を決める。画面定義書の `B02` の配置は「画面上部」だが、削除は機能トランザクションを起動するのでメインボタン（フッタ）に置く（規約「画面共通」。14 回目から変わらない）。**`B02` の配置の確かめは作らない**（範囲外。対象の仕様「直す範囲」1 は `B01`・`B06`・`B03` だけ。ケース 1 の既存の #3 は `#contents #btnMain1` だけを確かめ、`#footer-buttons` の中にあることは確かめていない）。
- 「画面上部」「画面下部」「一覧の上部」を、**要素の文書の順**で確かめる範囲は、対象の仕様の「直す範囲」1（`B01` は明細一覧より前、`B06` は明細一覧より後、`B03` は一覧より前）による。「ヘッダの直下」「最上段」のような、ピクセルや行数での位置は決めていない（確かめない）。

## 4. 画面の E2E（既存のケースへの確かめの追加）

### 4.1 `OrdTfDetailScreenTests`：3 `詳細_メインボタンと編集と削除の活性と状況`（TestCase：出荷日 NULL／`2198/03/10`／`2198/04/02`）

既存の根拠（変えない）：`EV-ORD-201`・`SC-ORD-02-I02`・`ORD-T7`・`ORD-T4`・`SC-ORD-02-B01`・`SC-ORD-02-B02`・`SC-ORD-02-B06`・規約：画面共通・`DEC-ORD-78`。**根拠は足さない**（`SC-ORD-02-B01`・`B06`・規約：画面共通は既にある）。

| 追加 | 前提 | 操作 | 期待（既存の期待の**後ろ**に足す。3 通りの TestCase のすべてで確かめる） |
| --- | --- | --- | --- |
| A-1 | 既存と同じ（受注 1 件。出荷日は TestCase） | 既存と同じ（詳細を開く） | `#btnEdit` が**見える**（`ToBeVisibleAsync`。出荷日ありのとき〔非活性〕も見える。`ToBeDisabledAsync` は非表示でも通るので、可視を別に確かめる） |
| A-2 | 同上 | 同上 | `#btnBack` が**見える**（`ToBeVisibleAsync`） |
| A-3 | 同上 | 同上 | **`#btnEdit` が `#detailList` より前**（文書の順。`ExpectBeforeAsync("#btnEdit", "#detailList")`。`SC-ORD-02-B01` の「画面上部」＝明細一覧より前） |
| A-4 | 同上 | 同上 | **`#btnBack` が `#detailList` より後**（文書の順。**子孫でないことも求める**＝`#btnBack` を `#detailList` の中に置くと落ちる。`ExpectBeforeAsync("#detailList", "#btnBack")`。`SC-ORD-02-B06` の「画面下部」＝明細一覧より後） |

- `#detailList` は、受注 1 件（明細 0 行）でも `<table id="detailList">` が出る（14 回目のケース 6 が確かめている）ので、順の確かめの前提（両方の要素が 1 つ）を満たす見込み。
- 確かめるのは**画面の要素の順**で、`#btnEdit`・`#btnBack` を押したときの振る舞いは確かめない（`EV-ORD-202` は範囲外。`#btnBack` の遷移は 14 回目の 11〜17 が確かめている）。

### 4.2 `OrdTfScreenTests`：31 `新規登録_一覧状態を保持して登録のURLへ遷移する`

既存の根拠（変えない）：`EV-ORD-107`・`SC-ORD-01-B03`・規約：画面共通・`EV-ORD-206`。**根拠は足さない**。

| 追加 | 前提 | 操作 | 期待（既存の `OpenAsync` の直後と、検索・ページ移動の後の 2 時点で確かめる） |
| --- | --- | --- | --- |
| B-1 | 既存と同じ（K の受注 45 件） | 既存と同じ（`/OrdTf` を開く。ここが 1 時点目） | `#btnNew` が**見える**（`ToBeVisibleAsync`。既存の `ToHaveAccessibleNameAsync`〔`OrdTfScreenTests.cs:1525`〕の**後**に置く。順は結果に影響しない） |
| B-2 | 同上 | 同上 | **`#btnNew` が `#orderList` より前**（文書の順。`ExpectBeforeAsync("#btnNew", "#orderList")`。`SC-ORD-01-B03` の「一覧の上部」＝一覧より前）。検索の前の初期表示でも `#orderList` は出る（`Index.cshtml` の `<table id="orderList">` は条件の外） |
| B-3 | 同上 | 既存の検索 → `#btnPageNext`（「2 / 3 ページ」）の後（2 時点目。`#btnNew` の活性を再度確かめている所） | `#btnNew` が見える・`#btnNew` が `#orderList` より前（B-1・B-2 を、検索・ページ移動の後にも。検索後も順が変わらない。`SC-ORD-01-B03` の活性「常時」を、検索の前も後も確かめる既存の期待に合わせる） |

- ケース 3 の 31 は「検索の前も後も」の活性と、`#orderList` より前を 1 回確かめる。**ケース 1 は、検索の前後の 2 時点で確かめる**（検索で一覧が再描画されても `#btnNew` が一覧の上部にあること。表の根拠は同じ `SC-ORD-01-B03`）。
- 押したときの遷移・一覧状態の復元は既存のまま（変えない）。

### 4.3 数

- **追加：ケース 0 件・テストメソッド 0 件・テストケース 0 件**（既存のメソッドの中に確かめを足すだけ）。足す補助メソッドは `ExpectBeforeAsync` の 2 つ（各クラスに 1 つ）。
- 確かめの追加：4.1 は 1 テストケースあたり 4 件（A-1〜A-4）× TestCase 3 通り、4.2 は B-1〜B-3（1 ケース）。
- 既存の E2E は 88 メソッド・116 テストケースのまま（見込み。段 2 の報告で実数を書く）。
- B層のテストは流さない（B層・SQL・`Shared\` を変えない。0 章）。

## 5. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| `SC-ORD-02-B02`（削除）の配置の確かめ | 削除は機能トランザクションを起動するメインボタンで、フッタ（`#btnMain1`）に置く（規約「画面共通」）。**範囲外**（対象の仕様「直す範囲」1 は `B01`・`B06`・`B03` だけ）。ケース 1 の既存の #3 は `#contents #btnMain1` だけを確かめ、`#footer-buttons` の中にあることは確かめていない（`#contents` はフッタを含むコンテンツ全体。`OrdTfDetailScreenTests.cs:274`〜`276`）。足すかは作者の判断（0 章・3 章） |
| `#btnEdit` を押したときの振る舞い | 範囲外（`EV-ORD-202`） |
| ピクセル・行数での位置（「画面上部」の最上段など） | 仕様が決めていない。要素の文書の順だけを確かめる（対象の仕様） |
| ケース 2（net10.0）・ケース 3（WebForms）の配置の確かめ | ケース 3 は 14 回目に足してある（テスト仕様の 3・31）。ケース 2 は範囲外（対象の仕様） |
| 受注一覧・受注詳細のほかの直し、`SC-ORD-03`〜`05` | 範囲外 |

## 6. 仕様の決定（人に上げる）

**なし**。配置は本文の画面定義書（`SC-ORD-01-B03`・`SC-ORD-02-B01`・`B06`）と規約「画面共通」が決めていて、決定記録に食い違う決定は無い（3 章）。「画面上部」「画面下部」「一覧の上部」を**要素の文書の順**で確かめるのは、対象の仕様の「直す範囲」1 の指示であり、位置の定義を新たに決めるものではない（ピクセルでの位置は期待にしない）。

## 7. 実装の決定（人に上げない。段 3 の計画に書く）

1. **既存のケースに足す形にした**（ケースを足す形にしない）。理由：対象の仕様が両方を許し、ケース 3（14 回目）も既存の 3・31 に足している。同じ画面を開く手間が増えず、ケースの数・Basis の組を変えない。壊す確かめで、足した確かめが**実際に落ちる**ことを 8 章の表で確かめる。
2. **`ExpectBeforeAsync` は、各クラスに 1 つ**（共通のファイルにしない）。ケース 3 も `OrdTfDetailScreenTests` の中に持つ。
3. **段 4 の実装の変更は無い見込み**（8 章の「最初から通る」）。通らないときは、`Detail.cshtml`・`Index.cshtml` の要素の位置だけを直す（id・class は変えない）。

## 8. 段 2 の確かめ方（予定）

- **土台は要らない**（要素・画面は 14 回目に作成済みで、ビルドが通る）。
- **最初から通るケース**：足した確かめのすべて（A-1〜A-4、B-1〜B-3）が最初から通る見込み。**HEAD の実装で実測して確かめる**（見込みで書かない）。
- **壊す確かめ**（`TESTING.md` 4 の 3。1 か所ずつ一時的に壊し、足した確かめが落ちることを確かめて戻す。**戻したファイルの更新時刻を今にしてから流す**）。段 2 の報告に、壊した箇所・落ちたケース・落ち方の例（実際の `Expected`／`But was` など。壊し方が効いて意図した落ち方になっているか）・戻した後の全件の結果を書く。

  | # | 壊す箇所（`MVC_Sample\MVC_Sample\Views\OrdTf\`。1 か所ずつ。戻してから次） | 落ちるはずのケース | 落ちるはずの確かめ |
  | --- | --- | --- | --- |
  | 1 | `Detail.cshtml`：`#btnEdit` を含む `<div class="mb-2">` を `<table id="detailList">` の**後**へ移す | 3（TestCase 3 通りとも） | A-3（`ExpectBeforeAsync("#btnEdit", "#detailList")` の `Assert`：「#btnEdit が #detailList より前にない（文書の順）」） |
  | 2 | `Detail.cshtml`：`#btnBack` を含む `<div class="mt-2">` を `<table id="detailList">` の**前**へ移す | 3（TestCase 3 通りとも） | A-4（`ExpectBeforeAsync("#detailList", "#btnBack")` の `Assert`） |
  | 3 | `Index.cshtml`：`#btnNew` を含む `<div class="mb-2">` を `<table id="orderList">` の**後**へ移す | 31 | B-2（1 時点目）・B-3（2 時点目）の順の `Assert` |
  | 4 | `Detail.cshtml`：`#btnEdit` に `style="width:0;height:0;padding:0;border:0;overflow:hidden"` を付ける（アクセシブル名・活性は保ち、外接矩形だけ空にする） | 3（TestCase 3 通りとも） | A-1（`ToBeVisibleAsync`）**だけ**。既存の確かめ（`OrdTfDetailScreenTests.cs:283` の `ToHaveAccessibleNameAsync`、`:284`〜`285` の活性・非活性）は通ることを実測で書く |
  | 5 | `Detail.cshtml`：`#btnBack` に同じ `style` を付ける | 3（TestCase 3 通りとも） | A-2（`ToBeVisibleAsync`）**だけ**。既存（`:286`・`:287`）は通る |
  | 6 | `Index.cshtml`：`#btnNew` に同じ `style` を付ける | 31 | B-1（`ToBeVisibleAsync`。1 時点目）**だけ**。既存（`OrdTfScreenTests.cs:1525`・`:1526`）は通る |
  | 7 | `Detail.cshtml`：`#btnBack` を `<table id="detailList">` の `<caption>` の中へ移す（`#detailList` の子孫。文書の順では後ろ） | 3（TestCase 3 通りとも） | A-4（子孫でないことも求める判定。`FOLLOWING` だけを見る判定なら通ってしまうので、判定が効くことの確かめ） |
  | 8 | `Index.cshtml`：`#btnNew` の `<div>` を `if (Request.HttpMethod == "POST") { … }`（`#btnNew` の元の位置は `if (Request.HttpMethod != "POST") { … }` で囲む。`@using { … }` の中はコードの文脈なので `@` を付けない。`@if` はコンパイルできない）で、POST（検索 `Search`・ページ移動 `Move` の後の描画）のときだけ `<table id="orderList">` の**後**に出し、`else`（GET の初期表示）では元の位置（`#orderList` の前）に出す。**`TotalCount` は条件に使えない**：`/OrdTf` の GET の初期表示も既定の条件で検索し（`EV-ORD-101` 手順 3 以降）、Northwind2 に受注が 830 件あるので `TotalCount > 0` が真になり、1 時点目から崩れる | 31 | **B-3 だけ**（B-1・B-2 は GET の初期表示なので通る。B-3 が独自に落ちることの確かめ。実測で、1 時点目が通り 2 時点目だけが落ちることを書く） |

  - 壊した後は、`aspnet_compiler` は要らない（要素の位置・style だけの変更）。IIS Express で動くアプリが、ビューの変更を読み直すこと（net48 のビューは実行時コンパイル）を確かめてから流す。
  - **MVC の検索はページ全体を描き直す**（`Index.cshtml` の `Html.BeginForm("Search", …, FormMethod.Post)` の送信。`#btnNew` も検索のたびに描き直される）ので、検索の後の描画だけで配置が崩れる壊れ方がありうる。8 はそれで（GET の初期表示では元の位置、POST の後だけ後ろ）、B-3 だけが独自に落ちる（B-1・B-2 は GET の初期表示なので通る）。
  - **4〜6 は、`display:none` でなく、アクセシブル名・活性を保ったまま外接矩形を空にする壊し方**にした（`display:none`・`visibility:hidden` だと既存の `ToHaveAccessibleNameAsync` が先に落ち、A-1・A-2・B-1 だけが捕まえる壊れ方を示せない。1 章）。段 2 の報告では、**A-1・A-2・B-1 の `ToBeVisibleAsync` の失敗が記録に出ること**（既存の確かめでなく足した確かめが落ちていること）を確かめて書く。
- **既存のケース**：足した後に、`OrdTfDetailScreenTests`・`OrdTfScreenTests` の既存の 116 テストケースを全件流して 1 件も落ちないことを確かめる（`MVC_Sample.E2ETests`）。
- **B層のテストは流さない**。
- テストのファイル：`MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`・`OrdTfScreenTests.cs`（確かめの追加と `ExpectBeforeAsync`）。`TestData.cs`・`MessageRows.cs`・`SubmitGuard.cs` は変えない。

## 9. 段 2 の実測（実装役。モデル claude-sonnet-5-5）

- 変えたファイル：`MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`（#3 に A-1〜A-4、`ExpectBeforeAsync`）・`OrdTfScreenTests.cs`（#31 に B-1〜B-3〔B-1・B-2 は `OpenAsync` の直後、B-3 は検索・ページ移動の後〕、`ExpectBeforeAsync`）。`git diff` で削除された行は 0 行（足しただけ）。`ExpectBeforeAsync` は 1 章のとおり（`FOLLOWING` かつ包含なし）。
- **最初から通ったケース**（HEAD の実装で実測。結果：合格 4／4）：`詳細_メインボタンと編集と削除の活性と状況`（3 通り）・`新規登録_一覧状態を保持して登録のURLへ遷移する`。足した確かめのすべてが最初から通った（Red にならない。8 章のとおり）。
- **壊す確かめ**（1 か所ずつ入れ、2 つのケース〔4 テストケース〕を流し、戻した。結果の trx は `C:\Users\nishi\AppData\Local\Temp\e2e-trx\brk<番号>.trx`。ビューを書き換えた直後の 1 回目は、ビューのコンパイルで `GotoAsync` が 5 秒を超えるので、1 回流して捨て、2 回目を記録した）：

  | # | 壊した箇所 | 結果 | 落ちた確かめ（テストのファイルの行）と落ち方 |
  | --- | --- | --- | --- |
  | 1 | `Detail.cshtml`：`#btnEdit` の `<div>` を `#detailList` の後へ | 3 通りとも落ちた（`#3` 以外は通った） | A-3（`OrdTfDetailScreenTests.cs:305`）。`#btnEdit が #detailList より前にない（文書の順）`、`Expected: True`、`But was:  False` |
  | 2 | `Detail.cshtml`：`#btnBack` の `<div>` を `#detailList` の前へ | 3 通りとも落ちた | A-4（`:306`）。`#detailList が #btnBack より前にない（文書の順）`、`Expected: True`、`But was:  False` |
  | 3 | `Index.cshtml`：`#btnNew` の `<div>` を `#orderList` の後へ | `新規登録_…` が落ちた | B-2（1 時点目。`OrdTfScreenTests.cs:1540`）。`#btnNew が #orderList より前にない（文書の順）`、`Expected: True`、`But was:  False` |
  | 4 | `Detail.cshtml`：`#btnEdit` に `style="width:0;height:0;padding:0;border:0;overflow:hidden"` | 3 通りとも落ちた | A-1（`:303`）。`Locator expected to be visible`、`unexpected value "hidden"`。**既存の `ToHaveAccessibleNameAsync`・`ToBeEnabledAsync`・`ToBeDisabledAsync` は通った**（失敗は `:303` だけ） |
  | 5 | `Detail.cshtml`：`#btnBack` に同じ `style` | 3 通りとも落ちた | A-2（`:304`）。`Locator expected to be visible`、`unexpected value "hidden"`。既存の確かめは通った（失敗は `:304` だけ） |
  | 6 | `Index.cshtml`：`#btnNew` に同じ `style` | `新規登録_…` が落ちた | B-1（`OrdTfScreenTests.cs:1538`）。`Locator expected to be visible`、`unexpected value "hidden"`。既存の `ToHaveAccessibleNameAsync`（`:1537`）は通った |
  | 7 | `Detail.cshtml`：`#btnBack` を `<table id="detailList">` の `<caption>` の中へ | 3 通りとも落ちた | A-4（`:306`）。`#detailList が #btnBack より前にない（文書の順）`、`But was:  False`（子孫。`FOLLOWING` だけを見る判定なら通る。包含も見る判定で落ちた） |
  | 8 | `Index.cshtml`：`if (Request.HttpMethod != "POST") { #btnNew の div }`（元の位置）＋ `if (Request.HttpMethod == "POST") { #btnNew の div }`（`#orderList` の後） | `新規登録_…` が落ちた | **B-3 だけ**（2 時点目。`OrdTfScreenTests.cs:1548`）。`#btnNew が #orderList より前にない（文書の順）`、`But was:  False`。1 時点目（`:1538`〜`:1540`）は通った |

  - 8 章の壊し方 8 を実測に合わせて直した（実測で分かったこと）：壊し方 8 は、ビューの `@using { … }` の中（コードの文脈）では `@if` と書くと `ASPPARSE: "@" の後に予期しない "if"` でコンパイルできない。`if (…)` と書く（`@` を付けない）。最初に `@if` で入れたときは、ビューのコンパイルの失敗でエラー画面へ移り、B-1 より前の既存の確かめ（`#contents #btnNew` のアクセシブル名。`:1537`）が落ちた＝意図した落ち方でなかったので、直して流し直した（`aspnet_compiler` でコンパイルできることを確かめた上で）。
- **戻した後**：8 件ともビューを元に戻し（退避したファイルからコピーし、更新時刻を今にした）、`git status` で未変更を確かめた（ビューは差分なし）。IIS Express の残りなし（診断用に 8095 で起動したものは停止した）。
- **全件**（ケース 1 の E2E。クラスごと。`--no-build`）：`OrdTfDetailScreenTests` 合格 31／31（1 分 22 秒。`C:\Users\nishi\AppData\Local\Temp\e2e-trx\full_detail.trx`）、`OrdTfScreenTests` 合格 85／85（4 分 5 秒。`full_list.trx`）。合計 116 テストケース・失敗 0。揺れて落ちたものなし。
