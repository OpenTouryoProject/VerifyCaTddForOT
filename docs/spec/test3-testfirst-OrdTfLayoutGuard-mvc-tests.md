# テスト仕様：配置の確かめの穴とナビゲーションの待ちの片付け・ケース 1 OrdTfLayoutGuard（ケース1：MVC_Sample ＝ net48 ASP.NET MVC 5）

起こした仕様の版：NorthwindDbSampleSpec@de77dfc（ブランチ proxy/ord-management。本文 `LLD/UI_ElementsAndEventList/Orders.md`・`HLD/Common.md`・`LLD/EventSpec/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。**フッタのメインボタンは、画面定義書・決定記録に配置が書かれていない**〔`フッタ`・`メインボタン` を全文検索した。当たるのは `DEC-ORD-64`（帳票の印刷でフッタを除くか。ケース 2 の範囲）だけで、「フッタが画面定義書に無い」ことを述べている〕ので、フッタの配置の根拠は規約になる。`LLD/ImplementationNotes*`（実装の記録）は根拠にしていない）
規約：`docs/spec/cmn-framework.md` の「画面共通」（VerifyCaTddForOT@a71046b。`cmn-framework.md` の最後の変更。「すべての画面のメインボタンはフッタ部に 5 つ配置し」「このボタンはコンテンツのフッタ部に出るようにする」）、`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfLayoutGuard.md`（「直す範囲」1・3）、E2E のスキル `opentouryo-test-e2e-web`（VerifyCaTddForOT@815a7a7。ナビゲーションの待ち）
前の回のテスト仕様：[15 回目・ケース 1](./test3-testfirst-OrdTfDetailFollowup-mvc-tests.md)（承認・実装済み。**この文書は、その 4.1 の 3・4.2 のメインボタンの確かめに足す**）と [14 回目・ケース 1](./test3-testfirst-OrdTfDetailCase13-mvc-tests.md)。書いていないケースは変えない。決定のレポート：[test3-testfirst-OrdTfLayoutGuard-decisions.md](./test3-testfirst-OrdTfLayoutGuard-decisions.md)（司令役が書く）

対象：（1）ナビゲーションの待ち（E2E の 2 クラスの準備）、（2）メインボタンがコンテンツのフッタ `#footer-buttons` の中にあること・使うメインボタンが見えること（受注一覧・受注詳細）。
範囲外は対象の仕様のとおり（作り〔P層・B層〕の変更、`SC-ORD-03`〜`05` のケース 1 への追加、`_Layout.cshtml`・共通の JS・CSS の変更）。

> **この回の根拠の ID**：規約「画面共通」（メインボタンはコンテンツのフッタ部に 5 つ。機能トランザクションを起動するボタン）。ナビゲーションの待ちは仕様の期待ではなく、テストの書き方（E2E のスキル）なので根拠は付けない。既存のケースの根拠は変えない（足すだけ。`[Basis("規約：画面共通")]` を、まだ付いていないケースに 1 つ足す）。

## 0. 進め方の前提

- 作るのは、**既存の E2E のケースへの確かめの追加（2 件）と、準備の 1 行の追加（2 クラス）だけ**。新しいケース・新しいクラス・新しい補助データ・新しい補助メソッドは作らない。変えるファイルは `MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`・`OrdTfScreenTests.cs` の 2 つ。
- **P層・B層・SQL・`Shared\`・ビューは変えない見込み**。今の作りが満たす見込み（`_Layout.cshtml` の `#footer-buttons` が `FooterButtonsSection` を描画。`Detail.cshtml`・`Index.cshtml` が `@section FooterButtonsSection` に `#btnMain1`〜`#btnMain5` を置く）。**足した確かめは最初から通る**（Red にならない）ので、段 2 は、実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめる形で行う（`TESTING.md` 4 の 3。5 章）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行は、前の回のとおり。
- **データを書き換えるテストは無い**（足すのは表示の確かめだけ。DB に何も入れ・消しをしない）。始めと終わりに、受注 830・明細 2155・顧客 91・商品 77・既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 が同じか確かめる手順は、計画に入れる（テスト仕様の範囲外。段 0 の始めに同じ値が確かめ済み）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足すだけなので `Expectation-Change:` は要らない。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない）

| 対象 | 指定 |
| --- | --- |
| ナビゲーションの待ち | 2 クラスの `[SetUp]` で `page.SetDefaultTimeout(5000);` の**直後**に `page.SetDefaultNavigationTimeout(60000);` を足す（理由のコメントを 1 行付ける。WebForms のケース 3 〔`WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs:60`〜`61`（理由のコメントと設定の行）〕と同じ形）。`Expect` の待ち（既定 5000 ms）・明示の待ちは変えない。**GotoAsync・ReloadAsync（`OrdTfDetailScreenTests.cs:413`）・WaitForLoadStateAsync（NetworkIdle。`OrdTfDetailScreenTests.cs:77`・`629`・`888`、`OrdTfScreenTests.cs:45`・`905`）が 60 秒に従う。時間切れを期待にしたケースは無い（TimeoutException を捕まえていない）ので、期待は弱まらない。**ログインの `GotoAsync("/Home/Login")` も、この設定の後ろにあるので 60 秒になる（準備の順は変えない） |
| 「メインボタンがフッタの中にある・見える」 | `Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync()`（i = 1〜5）。`#footer-buttons` の子孫であること（セレクタの子孫結合子）と、見えること（幅・高さのある外接矩形）を 1 つの確かめで見る。**既存の `#contents #btnMain` は `#contents` がフッタ `#footer-buttons` を含むコンテンツ全体なので、本文に置かれても通る**（今回の穴）。`Loc("#footer-buttons #btnMain1")` が複数に当たれば strict mode の違反で落ちる（id の重複も落ちる）。`ToBeEnabledAsync`・`ToBeDisabledAsync` は非表示でも通るので使わない（見えることは `ToBeVisibleAsync` だけが落ちる） |
| 既存の確かめ | 変えない・消さない（アクセシブル名・活性・非活性は既存のまま）。足した確かめは、既存の確かめの**後ろ**に置く |
| 要素の id | 14 回目のとおり。**id・class の追加・変更は無い** |

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

足すのは、既存のケースの**末尾**への確かめだけ（準備の 1 行を除く）。既存の `Expect(`・`Assert.` の行は 1 行も変えない・消さない。

| 既存のケース | 足す確かめ | 既存の期待との関係 |
| --- | --- | --- |
| `OrdTfDetailScreenTests` の 3 `詳細_メインボタンと編集と削除の活性と状況`（TestCase 3 つ） | 3 章の表の C-1 | 既存の「`#contents #btnMain1` のアクセシブル名・活性／非活性、`#contents #btnMain2〜5` の可視・非活性」から、編集・一覧へ戻る・配置（A-1〜A-4）の確かめまでの**後ろ（メソッドの末尾）**に足す。変えない |
| `OrdTfScreenTests` の `初期表示_ボタン` | 3 章の表の C-2 | 既存の「`#contents #btnMain1` のアクセシブル名・活性、`#btnMain2〜5` の可視・非活性」の後ろ（ページングの確かめの前）に足す。変えない |
| 両クラスの `[SetUp]` | 準備の 1 行（ナビゲーションの待ち） | 期待ではない（待ちだけ）。検証の行ではないので、期待値の変更に当たらない |

- 結論：**変わるケースは無い**。ケース数は増えない（E2E は 79 メソッド〔OrdTfDetailScreenTests 29・OrdTfScreenTests 50〕・116 テストケースのまま）。
- 既存の期待を**弱めない**（足すだけ）ことを、段 2 でレビュー役が差分で確かめる（`git diff` で削除された行が 0 行。変えた行が、ナビゲーションの待ちの 2 行と、確かめの追加・根拠の追加だけであること）。

## 3. 洗い出し：メインボタンを持つ画面で、フッタの中・見えることを確かめているか

ケース 1 のメインボタンを持つ画面は、受注一覧（`/OrdTf`）と受注詳細（`/OrdTf/Detail`）の 2 つ（`Edit`・`Ship`・`Report` はケース 1 に作らない。`/OrdTf/Edit` は URL の確かめだけ）。`#contents #btnMain`・`#footer-buttons` を使う確かめの全件を、両ファイルで検索して突き合わせた。

| 画面 | メインボタン（`Index.cshtml`・`Detail.cshtml` の `@section FooterButtonsSection`） | 既存の確かめ | フッタの中・見えること | 足すか |
| --- | --- | --- | --- | --- |
| 受注一覧 | `#btnMain1` 検索（活性）、`#btnMain2`〜`5`（非活性） | `初期表示_ボタン`（`OrdTfScreenTests.cs:202`〜`207`）、`新規登録_…`（31。`:1550`〜`1553`） | **確かめていない**。1 は `#contents` の中のアクセシブル名・活性だけ。2〜5 は `#contents` の中で可視（`ToBeVisibleAsync`）・非活性。**どれも `#footer-buttons` の中とは限らない** | **足す（C-2）**。画面の初期表示の確かめ 1 つに足せば足りる（31 は新規登録の遷移の確かめで、メインボタンの確かめは付随。重複して足さない） |
| 受注詳細 | `#btnMain1` 削除（出荷日が無ければ活性、あれば非活性）、`#btnMain2`〜`5`（非活性） | `詳細_メインボタンと編集と削除の活性と状況`（3。`OrdTfDetailScreenTests.cs:286`〜`293`） | **確かめていない**（同上。1 は `ToBeVisibleAsync` も無い。削除が出荷済で非活性のときも見える） | **足す（C-1）** |
| 遷移だけのボタン（`#btnEdit`・`#btnBack`・`#btnNew`） | フッタに無い（メインボタンに含めない） | `#footer-buttons #btnEdit`・`#btnBack`・`#btnNew` の `ToHaveCountAsync(0)`（既存） | 既存の確かめがある | **足さない**（重複） |

- `#btnMain1`〜`5` をクリックする既存のケース（`ClickAsync("#btnMain1")`）は、ボタンの位置を見ない（`#btnMain1` はどこにあっても押せる）ので、配置の確かめにならない。
- ページングのボタン（`#btnPageNext` など）・`#btnCondClear` は、メインボタンに含まれず画面定義書の配置に従う（規約「画面共通」）。対象外。

## 4. 画面の E2E（既存のケースへの確かめの追加）

### 4.1 `OrdTfDetailScreenTests`：3 `詳細_メインボタンと編集と削除の活性と状況`（TestCase：出荷日 NULL／`2198/03/10`／`2198/04/02`）

既存の根拠（変えない）：`EV-ORD-201`・`SC-ORD-02-I02`・`ORD-T7`・`ORD-T4`・`SC-ORD-02-B01`・`SC-ORD-02-B02`・`SC-ORD-02-B06`・規約：画面共通・`DEC-ORD-78`。**根拠は足さない**（規約：画面共通は既にある）。

| 追加 | 前提 | 操作 | 期待（既存の期待の**後ろ**に足す。3 通りの TestCase のすべてで確かめる） |
| --- | --- | --- | --- |
| C-1 | 既存と同じ（受注 1 件。出荷日は TestCase） | 既存と同じ（詳細を開く） | **メソッドの末尾**（既存の配置の確かめ A-1〜A-4 の後ろ）に、`#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`）。削除（`#btnMain1`）が非活性（出荷済）のときも見える。**`#btnMain1`〜`5` が `#footer-buttons` の外（本文）にあると、`#footer-buttons #btnMainN` に当たらず落ちる** |

### 4.2 `OrdTfScreenTests`：`初期表示_ボタン`

既存の根拠（変えない）：`EV-ORD-101`・`SC-ORD-01-B01`・`SC-ORD-01-B05`。**根拠を 1 つ足す**：`[Basis("規約：画面共通")]`（足した確かめの根拠。メインボタンをフッタ部に置く規約。根拠の追加は期待値の変更に当たらない）。

| 追加 | 前提 | 操作 | 期待（既存の期待の**後ろ**、ページングの確かめの前に足す） |
| --- | --- | --- | --- |
| C-2 | 既存と同じ（K の受注 21 件） | 既存と同じ（`/OrdTf` を開く） | `#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`）。**1 つでも `#footer-buttons` の外にあると落ちる** |

### 4.3 数

- **追加：ケース 0 件・テストメソッド 0 件・テストケース 0 件・補助メソッド 0 件**（既存のメソッドの中に確かめを足すだけ）。確かめの追加：4.1 は 1 テストケースあたり 5 件（C-1）× TestCase 3 通り、4.2 は 5 件（C-2）。
- 既存の E2E は 79 メソッド（OrdTfDetailScreenTests 29・OrdTfScreenTests 50）・116 テストケースのまま（見込み。段 2 の報告で、実際に数えた数を書く）。
- B層のテストは流さない（B層・SQL・`Shared\` を変えない）。

## 5. 段 2 の確かめ方（予定）

- **土台は要らない**（要素・画面は作成済みで、ビルドが通る）。
- **最初から通るケース**：足した確かめのすべて（C-1・C-2）が最初から通る見込み。**HEAD の実装で実測して確かめる**（見込みで書かない）。
- **壊す確かめ**（`TESTING.md` 4 の 3。1 か所ずつ一時的に壊し、足した確かめが落ちることを確かめて戻す。**戻したファイルの更新時刻を今にしてから流す**）。段 2 の報告に、壊した箇所・落ちたケース・落ち方の例（実際の `Expected`／`Locator expected to be visible` など。壊し方が効いて意図した落ち方になっているか）・戻した後の全件の結果を書く。**ビューを書き換えた直後の 1 回目は、ビューのコンパイルで `GotoAsync` が長くかかる**（今回足す 60 秒の待ちで足りるはずだが、足りなければ 1 回流して捨て、2 回目を記録する）。

  | # | 壊す箇所（`MVC_Sample\MVC_Sample\Views\OrdTf\`。1 か所ずつ。戻してから次） | 落ちるはずのケース | 落ちるはずの確かめ |
  | --- | --- | --- | --- |
  | 1 | `Detail.cshtml`：削除のボタン（`#btnMain1`。`form="OrdTfDeleteForm"` を持つので本文に置いても送信できる）を `@section FooterButtonsSection` の外（本文。`#messageArea` の直後）へ移す | 3（TestCase 3 通りとも） | C-1（`#footer-buttons #btnMain1` の `ToBeVisibleAsync`）。**既存の `#contents #btnMain1` のアクセシブル名・活性（`:286`〜`288`）は通ることを実測で書く**（今回の穴が、既存の確かめでは見えないことの確かめ） |
  | 2 | `Detail.cshtml`：`#btnMain2`〜`5` の `@for` を `@section FooterButtonsSection` の外（本文。`#messageArea` の直後）へ移す | 3（TestCase 3 通りとも） | C-1（`#btnMain2` の `ToBeVisibleAsync`）。既存の `#contents #btnMain2〜5`（`:291`・`:292`）は通る |
  | 3 | `Index.cshtml`：検索のボタン（`#btnMain1`。`form="OrdTfForm"` を持つ）を `@section FooterButtonsSection` の外（本文。`@using (Html.BeginForm…) { … }` の後ろ）へ移す | `初期表示_ボタン` | C-2（`#btnMain1` の `ToBeVisibleAsync`）。既存の `#contents #btnMain1`（`:202`・`:203`）は通る |
  | 4 | `Index.cshtml`：`#btnMain2`〜`5` の `@for` を `@section FooterButtonsSection` の外へ移す | `初期表示_ボタン` | C-2（`#btnMain2`）。既存の `:206`・`:207` は通る |
  | 5 | `Detail.cshtml`：`#btnMain1` に `style="width:0;height:0;padding:0;border:0;overflow:hidden"` を付ける（アクセシブル名・活性は保ち、外接矩形だけ空にする） | 3（TestCase 3 通りとも） | C-1 の `#btnMain1` の `ToBeVisibleAsync` **だけ**（既存の `:286`〜`288` は通る。出荷済の非活性でも落ちる＝「非活性のときも見える」の確かめ） |
  | 6 | `Index.cshtml`：`#btnMain1` に同じ `style` を付ける | `初期表示_ボタン` | C-2 の `#btnMain1` の `ToBeVisibleAsync` **だけ**（既存の `:202`・`:203` は通る） |

  - 壊した後は、`aspnet_compiler` は要らない（要素の位置・style だけの変更）。IIS Express で動くアプリが、ビューの変更を読み直すこと（net48 のビューは実行時コンパイル）を確かめてから流す。**壊したビューが `@section` の外に出した要素で、`Fx_OnSubmit`・フォームの関連づけに影響しても、流すのは対象の 2 ケースだけ**（クリックの確かめは 1・2 のケースに無い）。
  - 5・6 は、`display:none` でなく、アクセシブル名・活性を保ったまま外接矩形を空にする壊し方（`display:none` だと既存の `ToHaveAccessibleNameAsync` が先に落ち、足した確かめだけが捕まえる壊れ方を示せない。15 回目の 4〜6 と同じ）。
  - **ナビゲーションの待ち（1 章）の壊す確かめ**：足した 1 行を外して落ちることは、決定的に示せない（コンパイルの時間による揺れ。14・15 回目に 7 回時間切れ）。**段 2 の確かめは、差分で 2 つの `SetUp` に足した行が `SetDefaultNavigationTimeout(60000)` だけであること**（レビュー役が確かめる）と、ビューを書き換えた直後（上の壊す確かめの 1 回目）に `GotoAsync` が時間切れにならないこと（60 秒で足りること）の観察とする。足りなければ、決定のレポートに書く。
- **既存のケース**：足した後に、`OrdTfDetailScreenTests`・`OrdTfScreenTests` の既存の 116 テストケースを全件流して 1 件も落ちないことを確かめる（`MVC_Sample.E2ETests`）。揺れ（時間切れ）が出たら、待ちを延ばさず単独で流し直し、そのときの時刻と、動いていたテストのプロセス（iisexpress・testhost・dotnet test・vstest）を書く。
- **B層のテストは流さない**。
- テストのファイル：`MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`・`OrdTfScreenTests.cs`（確かめの追加・`[Basis]` の追加・準備の 1 行）。`TestData.cs`・`MessageRows.cs`・`SubmitGuard.cs` は変えない。

## 6. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| `新規登録_…`（31）への C の追加 | 受注一覧の C-2 は `初期表示_ボタン` の 1 か所に足せば足りる（3 章）。重複して足さない |
| ケース 1 の受注詳細で、`#btnMain1` を押したときの振る舞いの配置への依存 | 範囲外（配置だけ） |
| 受注編集・出荷・帳票画面のメインボタンの確かめ | ケース 1 に画面が無い（ケース 2 の範囲） |
| メインボタンの位置（ピクセル・行数、フッタの中での並び順） | 規約が決めていない（フッタの中にあることだけを確かめる） |
| ナビゲーションの待ちの失敗を再現するケース | 決定的に作れない（コンパイル時間による揺れ。5 章） |
| `SC-ORD-03`〜`05` | 範囲外 |

## 7. 仕様の決定（人に上げる）

**なし**。メインボタンをフッタ部に置くことは規約「画面共通」が決めていて、決定記録に食い違う決定は無い（冒頭）。「見える」ことは、メインボタンがフッタに「配置される」（規約）ことの確かめで、位置の定義を新たに決めない。

## 8. 実装の決定（人に上げない。段 3 の計画に書く）

1. **既存のケースに足す形にした**（ケースを足す形にしない）。理由：同じ画面を開く手間が増えず、ケースの数・Basis の組を変えない（15 回目の実装の決定 1 と同じ）。壊す確かめで、足した確かめが**実際に落ちる**ことを 5 章の表で確かめる。
2. **確かめは `#footer-buttons #btnMainN` の 5 つの `ToBeVisibleAsync`**（補助メソッドにしない）。理由：2 か所（詳細・一覧）で 3 行ずつの `for`。既存の `#contents #btnMain` の `for` と同じ形で読める。
3. **段 4 の実装の変更は無い見込み**（5 章の「最初から通る」）。通らないときは、作りの誤りとして決定のレポートに書いて止まる（対象の仕様「範囲外」）。

## 9. 段 2 の実測（実装役。モデル claude-sonnet-5-5）

- 変えたファイル：`MVC_Sample\MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs`（`[SetUp]` に `SetDefaultNavigationTimeout(60000)`・#3 に C-1）・`OrdTfScreenTests.cs`（`[SetUp]` に同じ行・`初期表示_ボタン` に C-2 と `[Basis("規約：画面共通")]`）。ビュー・P層・B層は変えていない（`git status` はテストの 2 ファイルだけ）。
- **差分**：削除された行は 1 行（`初期表示_ボタン` の `[Test, Basis(…)]` の属性の行を、`Basis("規約：画面共通")` を足した 1 行で置き換えた。元の `Basis` は 3 つとも残っている）。そのほかは追加だけ。期待（`Expect(`・`Assert.`）の削除・変更は 0 行。
- **数**：実際に数えた（trx）。`OrdTfDetailScreenTests` 29 メソッド・31 テストケース、`OrdTfScreenTests` 50 メソッド・85 テストケース。**合計 79 メソッド・116 テストケース（見込みどおり）**。足したのは確かめだけで、メソッド・テストケースは増えていない。
- **最初から通ったケース**（HEAD の実装で実測。`dotnet test … --no-build --filter`。18:07。trx は `C:\Users\nishi\AppData\Local\Temp\e2e-trx\lg_first.trx`）：`詳細_メインボタンと編集と削除の活性と状況`（3 通り）・`初期表示_ボタン`。**合格 4／4**。足した確かめ（C-1・C-2）のすべてが最初から通った（Red にならない。5 章のとおり）。
- **壊す確かめ**（`Views\OrdTf\` を 1 か所ずつ壊し、2 ケース〔4 テストケース〕を流し、戻した。結果の trx は `e2e-trx\l2_brk<番号>.trx`。壊すスクリプトと元のビューの退避は `…\Temp\e2e-brk\`。どれも、壊した直後の 1 回目の記録。**ビューのコンパイルで `GotoAsync` が時間切れになった回は無かった**〔60 秒で足りた。ナビゲーションの待ちの観察〕）：

  | # | 壊した箇所 | 結果 | 落ちた確かめ（テストのファイルの行）と落ち方 |
  | --- | --- | --- | --- |
  | 1 | `Detail.cshtml`：削除の `#btnMain1` を `@section FooterButtonsSection` の外（`#messageArea` の直後）へ | 詳細 3 通りとも落ちた（`初期表示_ボタン` は通った） | C-1（`OrdTfDetailScreenTests.cs:311`）。`Locator expected to be visible`、`Error: element(s) not found`、`Expect "ToBeVisibleAsync" Locator("#footer-buttons #btnMain1")`。**失敗は 311 行だけで、既存の `#contents #btnMain1` の確かめ（`:288`〜`290`）は通った**（既存の確かめでは見えない穴が、C-1 で捕まる） |
  | 2 | `Detail.cshtml`：`#btnMain2`〜`5` の `@for` をセクションの外へ | 詳細 3 通りとも落ちた | C-1（`:311`）。`Locator("#footer-buttons #btnMain2")`、`element(s) not found`。既存の `#contents #btnMain2〜5`（`:293`・`:294`）は通った |
  | 3 | `Index.cshtml`：検索の `#btnMain1` をセクションの外（フォームの後ろ）へ | `初期表示_ボタン` が落ちた（詳細 3 通りは通った） | C-2（`OrdTfScreenTests.cs:213`）。`Locator("#footer-buttons #btnMain1")`、`element(s) not found`。既存の `:204`・`:205` は通った |
  | 4 | `Index.cshtml`：`#btnMain2`〜`5` の `@for` をセクションの外へ | `初期表示_ボタン` が落ちた | C-2（`:213`）。`Locator("#footer-buttons #btnMain2")`、`element(s) not found`。既存の `:208`・`:209` は通った |
  | 5 | `Detail.cshtml`：`#btnMain1` に `style="width:0;height:0;padding:0;border:0;overflow:hidden"` | 詳細 3 通りとも落ちた（出荷済・納期遅延の非活性でも、出荷日 NULL の活性でも） | C-1（`:311`）。`Locator expected to be visible`、`locator resolved to <button type="submit" id="btnMain1" … >`、`unexpected value "hidden"`。既存の `:288`〜`290`（アクセシブル名・活性・非活性）は通った |
  | 6 | `Index.cshtml`：`#btnMain1` に同じ `style` | `初期表示_ボタン` が落ちた | C-2（`:213`）。`Locator expected to be visible`、`locator resolved to <button type="submit" id="btnMain1" form="OrdTfForm" … >検索</button>`、`unexpected value "hidden"`。既存の `:204`・`:205` は通った |

  - 失敗の場所は、どれも足した確かめの `for` の行（C-1 は `:311`、C-2 は `:213`）だけ。意図した落ち方になっている（`element(s) not found` はフッタの外に出した 1〜4、`unexpected value "hidden"` は外接矩形を空にした 5・6）。
  - 壊したビューの `form=` 属性の関連づけで、本文に出した 1・3 も Razor のコンパイルは通った（`@if` のような落とし穴は無かった）。
- **戻した後**：ビューを退避した元のファイルでコピーし直し、更新時刻を今にした。`git status` で `MVC_Sample\MVC_Sample\` に差分が無いことを確かめた。
- **全件**（ケース 1 の E2E。クラスごと。`--no-build`。trx は `e2e-trx\l2_full_OrdTfDetailScreenTests.trx`・`l2_full_OrdTfScreenTests.trx`）：`OrdTfDetailScreenTests` 合格 31／31（18:17〜18:18。1 分 30 秒）、`OrdTfScreenTests` 合格 85／85（18:18〜18:23。4 分 20 秒）。合計 116 テストケース・失敗 0。**揺れて落ちたものなし**。
- **動いていたほかのプロセス**：このリポジトリの外のテスト（`C:\MultiPurposeAuthSite\root\programs\Tests\E2ETests` の `dotnet test`〔PID 7004。18:09 開始〕・`vstest.console`〔21100〕・`testhost`〔29736〕と、同じ場所の `iisexpress` 2 つ〔11476・25120。18:08 開始〕）が、壊す確かめの 2〜6 と全件の開始時（18:17）に重なっていた。全件の終了後（18:23）には無くなっていた。揺れは出ていない。
- データ：始めと終わりに、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（始めの値のまま）を確かめた（始め 18:07、終わり 18:23）。
