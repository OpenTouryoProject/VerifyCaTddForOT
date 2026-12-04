# テスト仕様：配置の確かめの穴とナビゲーションの待ちの片付け・ケース 3 OrdTfLayoutGuard（ケース3：WebForms_Sample ＝ net48 ASP.NET Web Forms）

起こした仕様の版：NorthwindDbSampleSpec@de77dfc（ブランチ proxy/ord-management。本文 `LLD/UI_ElementsAndEventList/Orders.md`・`HLD/Common.md`・`LLD/EventSpec/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。**フッタのメインボタンは、画面定義書・決定記録に配置が書かれていない**〔`フッタ`・`メインボタン` を全文検索した。当たるのは `DEC-ORD-64`（帳票の印刷でフッタを除くか。ケース 2 の範囲）だけで、「フッタが画面定義書に無い」ことを述べている〕ので、フッタの配置の根拠は規約になる。`LLD/ImplementationNotes*`（実装の記録）は根拠にしていない）
規約：`docs/spec/cmn-framework.md` の「画面共通」（VerifyCaTddForOT@a71046b。`cmn-framework.md` の最後の変更。「すべての画面のメインボタンはフッタ部に 5 つ配置し」「このボタンはコンテンツのフッタ部に出るようにする」）・「WebForms」、`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfLayoutGuard.md`（「直す範囲」1〜3）、E2E のスキル `opentouryo-test-e2e-web`（VerifyCaTddForOT@815a7a7。ナビゲーションの待ち）
前の回のテスト仕様：[14 回目・ケース 3](./test3-testfirst-OrdTfDetailCase13-webforms-tests.md)（承認・実装済み。**この文書は、その 4 章の 3（詳細）の補助メソッド `ExpectBeforeAsync` を強め、3（詳細）と受注一覧の `初期表示_ボタン` に確かめを足す**。書いていないケースは変えない）。形の参考：同じ回のケース 1 の [テスト仕様](./test3-testfirst-OrdTfLayoutGuard-mvc-tests.md)（**形の参考だけ。期待は規約から起こし、WebForms の作り〔メインボタンはマスタ ページ `footerScreen.master` が `#footer-buttons` の中に置く〕に合わせて突き合わせた**）。決定のレポート：[test3-testfirst-OrdTfLayoutGuard-decisions.md](./test3-testfirst-OrdTfLayoutGuard-decisions.md)（司令役が書く）

対象：（1）`ExpectBeforeAsync`（文書の順）の確かめの穴（15 回目の終わり 2）、（2）メインボタンがコンテンツのフッタ `#footer-buttons` の中にあること・使うメインボタンが見えること（受注一覧・受注詳細。15 回目の終わり 3）、（3）ナビゲーションの待ち（既にあることの確認）。
範囲外は対象の仕様のとおり（作り〔P層・B層〕の変更、`SC-ORD-03`〜`05` のケース 3 への追加、マスタ ページ・共通の JS・CSS の変更）。

> **この回の根拠の ID**：（1）は `SC-ORD-02-B01`・`B06`（画面定義書の「配置」の列。既存のケース 3 の根拠）、（2）は規約「画面共通」。既存のケースの根拠は変えない（足すだけ。`[Basis("規約：画面共通")]` を、まだ付いていないケースに 1 つ足す）。

## 0. 進め方の前提

- 作るのは、**補助メソッド 1 つの強化（`OrdTfDetailScreenTests.ExpectBeforeAsync`）と、既存の E2E のケースへの確かめの追加（2 件）だけ**。新しいケース・新しいクラス・新しい補助データは作らない。変えるファイルは `WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs`・`OrdTfScreenTests.cs` の 2 つ。
- **P層・B層・SQL・`Shared\`・`.aspx`・`.master` は変えない見込み**。今の作りが満たす見込み（`footerScreen.master` の `<div id="footer-buttons">` の中に `btnMain1`〜`btnMain5` がある〔`ClientIDMode="Static"`〕。`OrdTfDetail.aspx` の `#btnBack` は `#detailList`〔GridView が出す `<table>`〕の後ろの `<div class="mt-2">` の中の `<a>`）。**足した確かめ・強めた判定は最初から通る**（Red にならない）ので、段 2 は、実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめる形で行う（`TESTING.md` 4 の 3。5 章）。
- **ナビゲーションの待ちは、2 クラスとも既に置いてある**（確かめた）：`OrdTfDetailScreenTests.cs:59`〜`61`・`OrdTfScreenTests.cs:39`〜`41` に、`page.SetDefaultTimeout(5000);` の直後に `page.SetDefaultNavigationTimeout(60000);`（理由のコメント付き）がある。**足さない**（対象の仕様の「直す範囲」1 はケース 1・2 だけ）。
- テストのプロジェクト・アプリの起動（IIS Express）・ログイン・ブラウザ・日付の範囲（E2E は 2198 年）・並行実行は、前の回のとおり。
- **データを書き換えるテストは無い**（足すのは表示の確かめだけ。DB に何も入れ・消しをしない）。始めと終わりに、受注 830・明細 2155・顧客 91・商品 77・既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 が同じか確かめる手順は、計画に入れる（テスト仕様の範囲外）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足す・強めるだけなので `Expectation-Change:` は要らない。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない）

| 対象 | 指定 |
| --- | --- |
| 「文書の順」の確かめ（`OrdTfDetailScreenTests.ExpectBeforeAsync(first, second)`） | **`pos & FOLLOWING` が立ち、かつ包含の関係が無い**（`!(pos & (Node.DOCUMENT_POSITION_CONTAINS | Node.DOCUMENT_POSITION_CONTAINED_BY))`）ことを求める形にする。ケース 1 の補助メソッド（`MVC_Sample.E2ETests\OrdTfDetailScreenTests.cs` の `ExpectBeforeAsync`）と同じ判定。**先に `Expect(Loc(first)).ToHaveCountAsync(1)`・`Expect(Loc(second)).ToHaveCountAsync(1)` で両方の要素が 1 つあることを待つ**（今のまま）。`Assert.That(ok, Is.True, first + " が " + second + " より前にない（文書の順）")` の文言は変えない。**理由**：`second` が `first` の子孫のときは、`CONTAINED_BY`（16）と `FOLLOWING`（4）が両方立つ〔pos = 20〕ので、`FOLLOWING` だけを見ると、`#btnBack` を `#detailList` の中〔GridView の `<thead>` の行など〕に置いても「後」で通ってしまう。「画面下部＝明細一覧より後」に反する（15 回目の終わり 2）。`#btnEdit` の側（`ExpectBeforeAsync("#btnEdit", "#detailList")`）は、`#btnEdit` が `#detailList` の中にあると `CONTAINS`＋`PRECEDING` になって落ちるので、元から穴が無い。判定は両方向で同じ式にする（共通のファイルにまとめない。`SubmitGuard.cs`・`MessageRows.cs`・`TestData.cs` は変えない） |
| 「メインボタンがフッタの中にある・見える」 | `Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync()`（i = 1〜5）。`#footer-buttons` の子孫であること（セレクタの子孫結合子）と、見えること（幅・高さのある外接矩形）を 1 つの確かめで見る。**既存の `#contents #btnMain` は `#contents` がフッタ `#footer-buttons` を含むコンテンツ全体なので、フッタの外に置かれても通る**（今回の穴）。`Loc("#footer-buttons #btnMain1")` が複数に当たれば strict mode の違反で落ちる（id の重複も落ちる）。`ToBeEnabledAsync`・`ToBeDisabledAsync` は非表示でも通るので使わない |
| 既存の確かめ | 変えない・消さない（アクセシブル名・可視・活性・非活性は既存のまま）。足した確かめは、既存の確かめの**後ろ**に置く |
| 要素の id | 14 回目のとおり。**id・class の追加・変更は無い** |

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

| 既存の対象 | 変えること | 既存の期待との関係 |
| --- | --- | --- |
| `OrdTfDetailScreenTests.ExpectBeforeAsync`（補助メソッド。使っているのは詳細の 3 の `:356`・`:357` の 2 回だけ。`grep` で確かめた） | 判定に「包含の関係が無いこと」を足す（1 章） | **強める**（通る入力の集合が狭まる）。`Assert.That(…)` の行・文言は変えない。`/// <summary>` は、判定の説明（子孫のときは `CONTAINED_BY` と `FOLLOWING` が両方立つので、包含の関係が無いことも求める）を足して書き直す（ケース 1 の補助メソッドの summary と同じ）。**既存の確かめを弱めない**（元の `FOLLOWING` の条件を残して足す） |
| `OrdTfDetailScreenTests` の 3 `詳細_メインボタンと編集と削除の活性と状況`（TestCase 3 つ） | 4.1 の C-1 を**メソッドの末尾**（`ExpectBeforeAsync` の 2 行の後ろ）に足す | 既存の確かめの後ろに足す。変えない |
| `OrdTfScreenTests` の `初期表示_ボタン` | 4.2 の C-2 を、既存のボタンの確かめの後ろ・ページングの確かめの前に足す。`[Basis("規約：画面共通")]` を 1 つ足す | 既存の確かめの後ろに足す。変えない |

- **強めた `ExpectBeforeAsync` を、既存の使用箇所（A-3・A-4 に当たる 2 回）が満たす**ことが前提（見込み。`#btnEdit` は `#detailList` の前の `<div>` の中、`#btnBack` は後ろの `<div class="mt-2">` の中で、どちらも `#detailList` と包含の関係が無い）。段 2 で実測する。
- 結論：**変わる期待は無い**（強めるだけ）。ケース数は増えない。既存の期待を**弱めない**ことを、段 2 でレビュー役が差分で確かめる（`git diff` で削除された行が、`ExpectBeforeAsync` の判定の式の行〔強めた式に置き換わる 1 行〕、`ExpectBeforeAsync` の `/// <summary>` のコメントの行〔`OrdTfDetailScreenTests.cs:134`。包含の関係が無いことを求める説明を、ケース 1 の補助メソッドと同じに書き直す 1 行〕、`初期表示_ボタン` の属性の行（`Basis` を足す 1 行）の 3 行だけであること）。
- **同じ形が他にあるか**：`OrdTfScreenTests.cs:1563`〜`1565`（31 の `#btnNew` が `#orderList` より前。`evaluate` の式の中に `FOLLOWING` だけを見る形がある）は、補助メソッドではなく**インライン**で、第 1 引数が `#btnNew`（ボタン）・第 2 引数が `#orderList`（表）。`#orderList` が `#btnNew` の子孫になる（ボタンの中に表がある）ことは起こりえないので、包含の確かめを足しても期待は変わらない。**この回は直さない**（範囲外。作者が足せと判断するなら、同じ形にする。決定のレポートの「申告」に書く）。

## 3. 洗い出し：メインボタンを持つ画面で、フッタの中・見えることを確かめているか

ケース 3 のメインボタンを持つ画面は、受注一覧（`/Aspx/OrdTf/OrdTf.aspx`）と受注詳細（`/Aspx/OrdTf/OrdTfDetail.aspx`）の 2 つ（`OrdTfEdit.aspx` などはケース 3 に作らない。`/Aspx/OrdTf/OrdTfEdit.aspx` は URL の確かめだけ）。メインボタンは、どちらの画面もマスタ ページ `Aspx\Common\Master\footerScreen.master` の `<div id="footer-buttons">` の中の `btnMain1`〜`btnMain5` で、画面のコードビハインドがキャプション・活性を決める。`#contents #btnMain`・`#footer-buttons` を使う確かめの全件を、両ファイルで検索して突き合わせた。

| 画面 | メインボタン | 既存の確かめ | フッタの中・見えること | 足すか |
| --- | --- | --- | --- | --- |
| 受注一覧 | `#btnMain1` 検索（活性）、`#btnMain2`〜`5`（非活性） | `初期表示_ボタン`（`OrdTfScreenTests.cs:198`〜`204`）、`新規登録_…`（31。`:1566`〜`1569`） | **見えることは確かめている**（`#contents #btnMain1`〜`5` の `ToBeVisibleAsync`）。**フッタの中にあることは確かめていない**（`#contents` はフッタを含むコンテンツ全体なので、フッタの外でも通る） | **足す（C-2）**。画面の初期表示の確かめ 1 つに足せば足りる（31 は新規登録の遷移の確かめ。重複して足さない） |
| 受注詳細 | `#btnMain1` 削除（出荷日が無ければ活性、あれば非活性）、`#btnMain2`〜`5`（非活性） | `詳細_メインボタンと編集と削除の活性と状況`（3。`OrdTfDetailScreenTests.cs:336`〜`343`） | **見えることは確かめている**（`:339`・`:342`）。**フッタの中にあることは確かめていない**（同上） | **足す（C-1）** |
| 遷移だけのボタン（`#btnEdit`・`#btnBack`・`#btnNew`） | フッタに無い（メインボタンに含めない） | `#footer-buttons #btnEdit`・`#btnBack`・`#btnNew` の `ToHaveCountAsync(0)`（`:353`・`:354`・`OrdTfScreenTests.cs:1561`） | 既存の確かめがある | **足さない**（重複） |

- **ケース 1 との違い**：ケース 1 は、`#contents #btnMain1` の可視の確かめも無かった（C に可視を含めて足した）。ケース 3 は既存が可視まで見ているので、**足りないのは「`#footer-buttons` の中にあること」だけ**。C は、同じ形（`#footer-buttons #btnMainN` の `ToBeVisibleAsync`）で、既存の可視と二重になるが、「中にあること」を 1 つの確かめで見られるので、ケース 1 と同じ形にそろえる。
- **WebForms の注意**：メインボタンは `footerScreen.master`（共通。範囲外）が `#footer-buttons` の中に固定で置く。**画面（`.aspx`）はボタンの位置を変えられない**ので、足した確かめが守るのは、マスタ ページの変更（別の画面を作るときの変更を含む）である。壊す確かめも、マスタ ページを一時的に書き換える（5 章）。
- `#btnMain1`〜`5` をクリックする既存のケースは、ボタンの位置を見ないので、配置の確かめにならない。
- ページングのボタン・`#btnCondClear` は、メインボタンに含まれず画面定義書の配置に従う（規約「画面共通」）。対象外。

## 4. 画面の E2E（既存のケースへの確かめの追加）

### 4.1 `OrdTfDetailScreenTests`：3 `詳細_メインボタンと編集と削除の活性と状況`（TestCase：出荷日 NULL／`2198/03/10`／`2198/04/02`）

既存の根拠（変えない）：`EV-ORD-201`・`SC-ORD-02-I02`・`ORD-T7`・`ORD-T4`・`SC-ORD-02-B01`・`SC-ORD-02-B02`・`SC-ORD-02-B06`・規約：画面共通・`DEC-ORD-78`。**根拠は足さない**（規約：画面共通は既にある）。

| 追加 | 前提 | 操作 | 期待（既存の期待の**後ろ**、メソッドの末尾に足す。3 通りの TestCase のすべてで確かめる） |
| --- | --- | --- | --- |
| C-1 | 既存と同じ（受注 1 件。出荷日は TestCase） | 既存と同じ（詳細を開く） | `#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`）。削除（`#btnMain1`）が非活性（出荷済）のときも見える。**`#btnMain1`〜`5` が `#footer-buttons` の外にあると、`#footer-buttons #btnMainN` に当たらず落ちる** |

`ExpectBeforeAsync` の強化（1 章）により、既存の `ExpectBeforeAsync("#detailList", "#btnBack")`（`SC-ORD-02-B06` の「画面下部」）は、**`#btnBack` が `#detailList` の子孫でないことも求める**ようになる（根拠は同じ `SC-ORD-02-B06`）。

### 4.2 `OrdTfScreenTests`：`初期表示_ボタン`

既存の根拠（変えない）：`EV-ORD-101`・`SC-ORD-01-B01`・`SC-ORD-01-B05`。**根拠を 1 つ足す**：`[Basis("規約：画面共通")]`（足した確かめの根拠。根拠の追加は期待値の変更に当たらない）。

| 追加 | 前提 | 操作 | 期待（既存の期待の**後ろ**、ページングの確かめの前に足す） |
| --- | --- | --- | --- |
| C-2 | 既存と同じ（K の受注 21 件） | 既存と同じ（`/Aspx/OrdTf/OrdTf.aspx` を開く） | `#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`）。**1 つでも `#footer-buttons` の外にあると落ちる** |

### 4.3 数

- **追加：ケース 0 件・テストメソッド 0 件・テストケース 0 件**（既存のメソッドの中に確かめを足し、補助メソッドを 1 つ強めるだけ）。確かめの追加：4.1 は 1 テストケースあたり 5 件（C-1）× TestCase 3 通り、4.2 は 5 件（C-2）。
- 既存の E2E のメソッド数・テストケース数は変わらない（段 2 の報告で、実際に数えた数を書く）。
- B層のテストは流さない（B層・SQL・`Shared\` を変えない）。

## 5. 段 2 の確かめ方（予定）

- **土台は要らない**（要素・画面は作成済みで、ビルドが通る）。
- **最初から通るケース**：足した確かめ（C-1・C-2）と、強めた `ExpectBeforeAsync` を通る既存の 2 回（`:356`・`:357`）のすべてが最初から通る見込み。**HEAD の実装で実測して確かめる**（見込みで書かない）。
- **壊す確かめ**（`TESTING.md` 4 の 3。1 か所ずつ一時的に壊し、足した・強めた確かめが落ちることを確かめて戻す。**戻したファイルの更新時刻を今にしてから流す**）。段 2 の報告に、壊した箇所・落ちたケース・落ち方の例（実際の `Expected`／`But was`／`Locator expected to be visible` など。壊し方が効いて意図した落ち方になっているか）・戻した後の全件の結果を書く。
  - **WebForms のページ（`.aspx`・`.master`）は実行時にコンパイルされる**ので、壊した直後の 1 回目は `GotoAsync` が長くかかる（ナビゲーションの待ち 60 秒が既にある）。足りなければ 1 回流して捨て、2 回目を記録する。

  | # | 壊す箇所 | 落ちるはずのケース | 落ちるはずの確かめ |
  | --- | --- | --- | --- |
  | 1 | `OrdTfDetail.aspx`：`#btnBack`（`<a id="btnBack" …>`）を、`#detailList`（GridView）の見出しの中へ移す（`<Columns>` の最初の列を `<asp:TemplateField HeaderText="商品名"><HeaderTemplate>` に変え、`<HeaderTemplate>` の中に `<a id="btnBack" …>` を置く。`#detailList` の `<thead>` の行の中＝子孫。文書の順では `#detailList` の後ろにも当たりうる）。元の `<div class="mt-2">` の中の `<a>` は外す（`#btnBack` を 1 つにする） | 3（TestCase 3 通りとも） | **強めた `ExpectBeforeAsync("#detailList", "#btnBack")` の `Assert`**：「#detailList が #btnBack より前にない（文書の順）」、`Expected: True`、`But was:  False`。**元の `FOLLOWING` だけを見る判定なら通ってしまう**ことを、壊す前の判定（HEAD の `FOLLOWING` だけの式）でも流して確かめる（判定の強化が効いていることの確かめ。5 章の「判定の確かめ」。テストのファイルを一時的に戻して流し、戻す）。壊した状態で既存の `#contents #btnBack` の確かめ（アクセシブル名・可視・活性）は通る見込み（実測して書く） |
  | 2 | `footerScreen.master`：`btnMain1` の 1 行を `<div id="footer-buttons">` の**外**（`</div>` の直後）へ移す | 3（TestCase 3 通りとも）・`初期表示_ボタン` | **C-1（`#footer-buttons #btnMain1` の `ToBeVisibleAsync`）・C-2**。**既存の `#contents #btnMain1` の確かめ（可視・アクセシブル名・活性）は通ることを実測で書く**（今回の穴が、既存の確かめでは見えないことの確かめ） |
  | 3 | `footerScreen.master`：`btnMain2`〜`5` の 4 行を `<div id="footer-buttons">` の外へ移す | 3（TestCase 3 通りとも）・`初期表示_ボタン` | C-1・C-2（`#btnMain2` の `ToBeVisibleAsync`）。既存の `#contents #btnMain2〜5`（可視・非活性）は通る |
  | 4 | `footerScreen.master`：`<div id="footer-buttons">` の `id` を `footer-buttons-x` に変える（フッタの囲みが無い状態） | 3（TestCase 3 通りとも）・`初期表示_ボタン` | C-1・C-2（`#footer-buttons #btnMain1`）。**既存の `#footer-buttons #btnEdit`・`#btnBack`・`#btnNew` の `ToHaveCountAsync(0)` は、囲みが無いので素通りで通ってしまう**ことを実測で書く（C が囲みの存在も確かめていることの確かめ） |

  - **マスタ ページを壊すので、壊した状態で流すのは、対象の 2 ケース（3 と `初期表示_ボタン`）だけ**。戻したら、`git status` で `footerScreen.master` が未変更を確かめる（マスタ ページは範囲外で、最終的な差分に含めない）。
  - 1 の「判定の確かめ」：強めた判定が、`FOLLOWING` だけの判定より厳しいことを、**同じ壊し方（1）で、`ExpectBeforeAsync` を元の式に一時的に戻して流し、通ってしまうこと**で確かめる（強化前の式が通る＝穴が実在した、強化後の式が落ちる＝穴が塞がった。テストのファイルを戻した後は、更新時刻を今にする）。
  - 2〜4 の壊し方は、`display:none` のような外接矩形の壊し方を使わない（既存の `#contents #btnMain1` の `ToBeVisibleAsync` が先に落ち、足した確かめだけが捕まえる壊れ方を示せないため。ケース 3 は既存が可視を見ている）。
  - ナビゲーションの待ちは既にあるので、壊す確かめは作らない（ケース 1 の決定的に落とせない理由と同じ）。
- **既存のケース**：足した後に、`OrdTfDetailScreenTests`・`OrdTfScreenTests` の既存の全テストケースを全件流して 1 件も落ちないことを確かめる（`WebForms_Sample.E2ETests`）。揺れ（時間切れ）が出たら、待ちを延ばさず単独で流し直し、そのときの時刻と、動いていたテストのプロセス（iisexpress・testhost・dotnet test・vstest）を書く。
- **B層のテストは流さない**。
- テストのファイル：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs`（`ExpectBeforeAsync` の強化・C-1）・`OrdTfScreenTests.cs`（C-2・`[Basis]` の追加）。`TestData.cs`・`MessageRows.cs`・`SubmitGuard.cs` は変えない。

## 6. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| `新規登録_…`（31）への C の追加・`#btnNew` の順の確かめの補助メソッド化 | C-2 は `初期表示_ボタン` の 1 か所に足せば足りる（3 章）。31 のインラインの順の確かめは、2 章のとおりこの回は直さない |
| ケース 3 の受注詳細で、`#btnMain1` を押したときの振る舞いの配置への依存 | 範囲外（配置だけ） |
| 受注編集・出荷・帳票画面のメインボタンの確かめ | ケース 3 に画面が無い（ケース 2 の範囲） |
| メインボタンの位置（ピクセル・行数、フッタの中での並び順） | 規約が決めていない（フッタの中にあることだけを確かめる） |
| ナビゲーションの待ち | 既にある（0 章） |
| `SC-ORD-03`〜`05` | 範囲外 |

## 7. 仕様の決定（人に上げる）

**なし**。メインボタンをフッタ部に置くことは規約「画面共通」が決めていて、決定記録に食い違う決定は無い（冒頭）。「画面下部」を「明細一覧より後で、明細一覧の中ではない」と読むのは、`SC-ORD-02-B06` の「画面下部」の文書の順での確かめ（14 回目から）の強化で、位置の定義を新たに決めない（ピクセルでの位置は期待にしない）。

## 8. 実装の決定（人に上げない。段 3 の計画に書く）

1. **補助メソッドは `OrdTfDetailScreenTests` の中に 1 つのまま**強める（共通のファイルにまとめない。ケース 1 の補助メソッドと同じ判定。14 回目の実装の決定のとおり）。
2. **C は `#footer-buttons #btnMainN` の 5 つの `ToBeVisibleAsync`**（補助メソッドにしない）。理由：2 か所（詳細・一覧）で 3 行ずつの `for`。既存の `#contents #btnMain` の `for` と同じ形で読め、ケース 1 と同じ形。
3. **段 4 の実装の変更は無い見込み**（5 章の「最初から通る」）。通らないときは、作りの誤りとして決定のレポートに書いて止まる（対象の仕様「範囲外」）。マスタ ページ・共通の部分は変えない。

## 9. 段 2 の実測（実装役。モデル claude-sonnet-5-5）

- 変えたファイル：`WebForms_Sample\WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs`（`ExpectBeforeAsync` の判定と `/// <summary>` の強化・#3 に C-1）・`OrdTfScreenTests.cs`（`初期表示_ボタン` に C-2 と `[Basis("規約：画面共通")]`）。`.aspx`・`.master`・P層・B層は変えていない（`git status` はテストの 2 ファイルだけ）。
- **差分**：削除された行は 3 行で、2 章の列挙のとおり（`ExpectBeforeAsync` の判定の式の行・`/// <summary>` の行・`初期表示_ボタン` の属性の行）。そのほかは追加だけ。`Assert.That(…)` の行・文言は変えていない。`Expect(`・`Assert.` の削除は 0 行。
- **数**：実際に数えた（trx）。`OrdTfDetailScreenTests` 29 メソッド・31 テストケース、`OrdTfScreenTests` 50 メソッド・85 テストケース。**合計 79 メソッド・116 テストケース**。足したのは確かめだけで、メソッド・テストケースは増えていない。
- **最初から通ったケース**（HEAD の実装で実測。`dotnet test … --no-build --filter`。18:53。trx は `C:\Users\nishi\AppData\Local\Temp\e2e-trx\c3s2_first.trx`）：`詳細_メインボタンと編集と削除の活性と状況`（3 通り）・`初期表示_ボタン`。**合格 4／4**。強めた `ExpectBeforeAsync`（既存の 2 回）・C-1・C-2 のすべてが最初から通った（Red にならない）。
- **壊す確かめ**（1 か所ずつ入れ、2 ケース〔4 テストケース〕を流し、戻した。結果の trx は `e2e-trx\c3s2_brk<番号>.trx`。壊すスクリプトと元のファイルの退避は `…\Temp\e2e-brk\c3brk.py`・`c3_*.orig`）：

  | # | 壊した箇所 | 結果 | 落ちた確かめ（テストのファイルの行）と落ち方 |
  | --- | --- | --- | --- |
  | 1 | `OrdTfDetail.aspx`：`#btnBack` を `#detailList` の見出し（`<asp:TemplateField><HeaderTemplate>`）の中へ移し、元の `<div class="mt-2">` の中の `<a>` を外す | 詳細 3 通りとも落ちた（`初期表示_ボタン` は通った） | 強めた `ExpectBeforeAsync("#detailList", "#btnBack")`（`OrdTfDetailScreenTests.cs:143` の `Assert`）。`#detailList が #btnBack より前にない（文書の順）`、`Expected: True`、`But was:  False`（子孫なので `CONTAINED_BY` が立つ）。失敗は 143 行だけ（既存の `#contents #btnBack` の確かめは通った） |
  | 1x | 1 と同じ壊し方で、`ExpectBeforeAsync` の判定を**強化前の式**（`FOLLOWING` だけ）に一時的に戻し、ビルドし直して流した | **詳細 3 通りとも通ってしまった**（合格 3／3） | 穴が実在したことの確かめ（強化前の判定なら、`#btnBack` が `#detailList` の中にあっても通る）。確かめたら、テストのファイルを元（強めた版）に戻して再ビルドした |
  | 2 | `footerScreen.master`：`btnMain1` の行を `<div id="footer-buttons">` の閉じタグの直後（外）へ | 詳細 3 通りと `初期表示_ボタン` の 4 件とも落ちた | C-1（`OrdTfDetailScreenTests.cs:361`）・C-2（`OrdTfScreenTests.cs:208`）。`Locator expected to be visible`、`Error: element(s) not found`、`Locator("#footer-buttons #btnMain1")`。失敗は足した `for` の行だけ（既存の `#contents #btnMain1` の可視・アクセシブル名・活性は通った） |
  | 3 | `footerScreen.master`：`btnMain2`〜`5` の 4 行を `#footer-buttons` の外へ | 4 件とも落ちた | C-1（`:361`）・C-2（`:208`）。`Locator("#footer-buttons #btnMain2")`、`element(s) not found`。既存の `#contents #btnMain2〜5` は通った |
  | 4 | `footerScreen.master`：`<div id="footer-buttons">` の id を `footer-buttons-x` に変える | 4 件とも落ちた | C-1（`:361`）・C-2（`:208`）。`Locator("#footer-buttons #btnMain1")`、`element(s) not found`。**既存の `#footer-buttons #btnEdit`・`#btnBack` の `ToHaveCountAsync(0)`（`:353`・`:354`）は、囲みが無いので素通りで通った**（失敗が `:361` だけであることで確かめた） |

  - 失敗の場所は、どれも強めた判定の `Assert`（`:143`）か、足した確かめの `for` の行だけ。意図した落ち方になっている。
  - 壊したビュー・マスタ ページの ASP.NET のコンパイルは通った（1 の `TemplateField` を含む）。壊した直後の 1 回目で `GotoAsync` が時間切れになった回は無かった（ナビゲーションの待ち 60 秒で足りた）。
- **戻した後**：5 回とも（壊す 1〜4 と 1x）、退避した元のファイルをコピーし、更新時刻を今にした。**毎回 `git status` で、`.aspx`・`.master` が未変更であることを確かめた**（差分はテストの 2 ファイルと、司令役の決定のレポートだけ）。1x のあと、テストのプロジェクトを再ビルドした（エラー 0）。
- **全件**（ケース 3 の E2E。クラスごと。`--no-build`。trx は `e2e-trx\c3s2_full_OrdTfDetailScreenTests.trx`・`c3s2_full_OrdTfScreenTests.trx`）：`OrdTfDetailScreenTests` 合格 31／31（18:57〜19:00。2 分 8 秒）、`OrdTfScreenTests` 合格 85／85（19:00〜19:06。5 分 25 秒）。合計 116 テストケース・失敗 0。**揺れて落ちたものなし**。
- **動いていたほかのプロセス**：始め（18:53）・全件の前（18:57）は、iisexpress・testhost・dotnet test・vstest とも 0 件（外のものも無し）。全件の後（19:07）は、`dotnet.exe`（MSBuild のノード。PID 5568。19:04 開始。テストのプロセスではない）だけ。重なりも揺れも無かった。
- データ：始め（18:53）と終わり（19:07）に、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（始めの値のまま）を確かめた。
