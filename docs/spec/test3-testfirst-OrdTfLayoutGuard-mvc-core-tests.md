# テスト仕様：配置の確かめの穴とナビゲーションの待ちの片付け・ケース 2 OrdTfLayoutGuard（ケース2：MVC_Sample_Core ＝ net10.0 ASP.NET Core MVC）

起こした仕様の版：NorthwindDbSampleSpec@de77dfc（ブランチ proxy/ord-management。本文 `LLD/UI_ElementsAndEventList/Orders.md`・`HLD/Common.md`・`LLD/EventSpec/Orders.md` と、決定記録 `LLD/Decisions/Orders.md`・`LLD/Decisions/Common.md` を合わせて読んだ。**フッタのメインボタンは、画面定義書・決定記録に配置が書かれていない**〔`フッタ`・`メインボタン` を全文検索した。当たるのは `DEC-ORD-64`（帳票の印刷でフッタを除くか）だけで、「フッタが画面定義書に無い」ことを述べている〕ので、フッタの配置の根拠は規約になる。`LLD/ImplementationNotes*`（実装の記録）は根拠にしていない）
規約：`docs/spec/cmn-framework.md` の「画面共通」（VerifyCaTddForOT@a71046b。`cmn-framework.md` の最後の変更。「すべての画面のメインボタンはフッタ部に 5 つ配置し」「ダイアログ（元画面に重ねて表示する画面）も『画面』に含め、メインボタンはダイアログのフッタ部に 5 つ配置する」「このボタンはコンテンツのフッタ部に出るようにする」）・「MVC」、`docs/spec/cmn-testfirst.md`、`docs/spec/test3-testfirst-OrdTfLayoutGuard.md`（「直す範囲」1〜3）、E2E のスキル `opentouryo-test-e2e-web`（VerifyCaTddForOT@815a7a7。ナビゲーションの待ち）
前の回のテスト仕様：[受注一覧](./test3-testfirst-OrdTf-mvc-core-tests.md)・[受注詳細](./test3-testfirst-OrdTfDetail-mvc-core-tests.md)・[受注登録・編集](./test3-testfirst-OrdTfEdit-mvc-core-tests.md)・[出荷ダイアログ](./test3-testfirst-OrdTfShip-mvc-core-tests.md)・[帳票](./test3-testfirst-OrdTfReport-mvc-core-tests.md)（承認・実装済み。**この文書は、その E2E のケース 5 つに確かめを足し、5 クラスの準備に 1 行足す**。書いていないケースは変えない）。形の参考：同じ回のケース 1・3 の [テスト仕様](./test3-testfirst-OrdTfLayoutGuard-mvc-tests.md)・[テスト仕様](./test3-testfirst-OrdTfLayoutGuard-webforms-tests.md)（**形の参考だけ。期待は規約から起こし、ケース 2 の作り〔メインボタンは各ビューの `@section FooterButtonsSection` が `_Layout.cshtml` の `#footer-buttons` の中に出す。出荷ダイアログだけは専用の 5 つ〕に合わせて突き合わせた**）。決定のレポート：[test3-testfirst-OrdTfLayoutGuard-decisions.md](./test3-testfirst-OrdTfLayoutGuard-decisions.md)（司令役が書く）

対象：（1）ナビゲーションの待ち（E2E の 5 クラスの準備）、（2）文書の順の補助メソッドの穴の有無（15 回目の終わり 2。ケース 2 に同じ形があるか）、（3）メインボタンがコンテンツのフッタ `#footer-buttons`（出荷ダイアログはダイアログの中）にあること・使うメインボタンが見えること（受注一覧・受注詳細・受注登録・編集・出荷ダイアログ・帳票。15 回目の終わり 3）。
範囲外は対象の仕様のとおり（作り〔P層・B層〕の変更、`SC-ORD-03`〜`05` のケース 1・3 への追加、`_Layout.cshtml`・共通の JS・CSS の変更）。

> **この回の根拠の ID**：（3）は規約「画面共通」（ケース 2 の既存のケースの根拠の書き方に合わせ、`Basis("cmn-framework.md の画面共通")`）。ナビゲーションの待ちは仕様の期待ではなく、テストの書き方（E2E のスキル）なので根拠は付けない。既存のケースの根拠は変えない（足すだけ。まだ付いていないケースに 1 つ足す）。

## 0. 進め方の前提

- 作るのは、**既存の E2E のケースへの確かめの追加（5 件）と、準備の 1 行の追加（5 クラス）だけ**。新しいケース・新しいクラス・新しい補助データ・新しい補助メソッドは作らない。変えるファイルは `MVC_Sample_Core\MVC_Sample.E2ETests\` の `OrdTfScreenTests.cs`・`OrdTfDetailScreenTests.cs`・`OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs`・`OrdTfReportScreenTests.cs` の 5 つ。
- **P層・B層・SQL・`Shared\`・ビューは変えない見込み**。今の作りが満たす見込み（`_Layout.cshtml` の `#footer-buttons` が `FooterButtonsSection` を描画。`Index.cshtml`・`Detail.cshtml`・`Edit.cshtml`・`Report.cshtml` が `@section FooterButtonsSection` に `#btnMain1`〜`#btnMain5` を置く。`Ship.cshtml` は `Layout = null` のダイアログで、`#shipDialog` の中の `<div class="ship-footer">` に `#shipMain1`〜`#shipMain5` を置く）。**足した確かめは最初から通る**（Red にならない）ので、段 2 は、実装の該当箇所を 1 か所ずつ一時的に壊して失敗を確かめる形で行う（`TESTING.md` 4 の 3。5 章）。
- **Core のビューは `dotnet run` のビルドでコンパイルされる**（`AppHost` が `dotnet run --no-launch-profile` で起動する）。壊した状態の確かめは、壊したビューをビルドして起動するので、1 回目は時間がかかる（`AppHost` は 3 分まで起動を待つ）。戻した後も同じ（ビルドし直し）。
- テストのプロジェクト・アプリの起動・ログイン・ブラウザ（Edge）・日付の範囲（E2E は 2198 年）・並行実行は、前の回のとおり。
- **データを書き換えるテストは無い**（足すのは表示の確かめだけ。DB に何も入れ・消しをしない）。始めと終わりに、受注 830 件・明細 2155 件・顧客 91 件・商品 77 件、既存の商品の在庫の合計 3119・未出荷 21 件・受注 ID の最大 11077 が同じか確かめる手順は、計画に入れる（テスト仕様の範囲外）。接続先は RowVersion 付きの `Northwind2`。
- **期待値の変更は無い**（2 章）。足すだけなので `Expectation-Change:` は要らない。

## 1. テストが固定する契約（実装の決定。振る舞いは変えない）

| 対象 | 指定 |
| --- | --- |
| ナビゲーションの待ち | 5 クラスの `[SetUp]` で `page.SetDefaultTimeout(5000);` の**直後**に `page.SetDefaultNavigationTimeout(60000);` を足す（理由のコメントを 1 行付ける。ケース 3〔`WebForms_Sample.E2ETests\OrdTfDetailScreenTests.cs:60`〜`61`〕と同じ形）。`Expect` の待ち（既定 5000 ms）・明示の待ち（`Timeout = 10000` など）は変えない。**この設定に従うのは、`GotoAsync`・`ReloadAsync`（`OrdTfDetailScreenTests.cs:335`・`OrdTfEditScreenTests.cs:842`・`OrdTfShipScreenTests.cs:548`・`879`）・`WaitForLoadStateAsync`（`LoadState.NetworkIdle`。5 クラスに 15 か所〔Detail 3・Edit 2・Report 6・一覧 3・Ship 1〕と、`DateInput.cs:47` の 1 か所。同じ `page` なので 60 秒に従う）などのナビゲーション系の待ち**。時間切れを期待にしたケースは無い（`TimeoutException` を捕まえていない。`catch (PlaywrightException)` は、`FillAsync`〔`OrdTfScreenTests.cs:924`・`990`・`1347`。ナビゲーションでない既定の待ち 5 秒のまま〕・route のハンドラ〔`SubmitGuard.cs:65`〕・領域の読み取り〔`MessageRows.cs:125`〕にあり、ナビゲーションの待ちの時間切れを受けていない）ので、期待は弱まらない |
| 「メインボタンがフッタの中にある・見える」（受注一覧・詳細・登録・編集・帳票） | `Expect(Loc("#footer-buttons #btnMain" + i)).ToBeVisibleAsync()`（i = 1〜5）。`#footer-buttons` の子孫であること（セレクタの子孫結合子）と、見えること（幅・高さのある外接矩形）を 1 つの確かめで見る。**既存の `#contents #btnMain`・`#btnMain`・`ToBeEnabledAsync`・`ToBeDisabledAsync` は、`#contents` がフッタを含むコンテンツ全体である・id だけを見る・非表示でも通るので、フッタの外に置かれても、見えなくても通る**（今回の穴）。`Loc("#footer-buttons #btnMain1")` が複数に当たれば strict mode の違反で落ちる（id の重複も落ちる） |
| 「出荷ダイアログのメインボタンが見える」 | `Expect(Loc("#shipDialog #shipMain" + i)).ToBeVisibleAsync()`（i = 1・2。3〜5 は既存が `Expect(Loc("#shipMain" + i)).ToBeVisibleAsync()` で確かめている）。**ダイアログのフッタ部を示す要素の仕様は無い**（`Ship.cshtml` の `ship-footer` は実装の class で、仕様・規約にない）ので、`.ship-footer` を使わず、**ダイアログの中にある（`#shipDialog` の子孫）こと**（既存の `ToHaveCountAsync(1)`）と、見えることを確かめる |
| 既存の確かめ | 変えない・消さない。足した確かめは、既存のメインボタンの確かめの**直後**に置く（4 章の表の「置き場所」） |
| 要素の id | 前の回のとおり。**id・class の追加・変更は無い** |

## 2. 前の回のケースの変更（期待値の変更）：なし（確かめた）

| 既存の対象 | 変えること | 既存の期待との関係 |
| --- | --- | --- |
| 5 クラスの `[SetUp]` | 準備の 1 行（ナビゲーションの待ち）を足す | 期待ではない（待ちだけ）。検証の行ではないので、期待値の変更に当たらない |
| `OrdTfScreenTests` の `初期表示_ボタン` | 4 章の C-I を足す。`[Basis("cmn-framework.md の画面共通")]` を 1 つ足す | 既存のボタンの確かめの後ろ・ページングの前に足す。変えない |
| `OrdTfDetailScreenTests` の `詳細_メインボタンと編集の活性`（TestCase 2 つ） | 4 章の C-D を、メソッドの末尾に足す | 既存の確かめの後ろに足す。変えない |
| `OrdTfEditScreenTests` の `登録_初期表示` | 4 章の C-E を、既存のメインボタンの確かめ（`#btnMain2〜5` の非活性の行）の直後に足す。`[Basis("cmn-framework.md の画面共通")]` を 1 つ足す | 既存の確かめの後ろに足す。変えない |
| `OrdTfShipScreenTests` の `一覧_出荷更新で元画面の上に重ねて表示される` | 4 章の C-S を、メソッドの末尾に足す。`[Basis("cmn-framework.md の画面共通")]` を 1 つ足す | 既存の確かめの後ろに足す。変えない |
| `OrdTfReportScreenTests` の `帳票_メインボタン` | 4 章の C-R を、既存の `for` の直後に足す | 既存の確かめの後ろに足す。変えない |

- 結論：**変わる期待は無い**。ケース数は増えない。既存の期待を**弱めない**ことを、段 2 でレビュー役が差分で確かめる（`git diff` で削除された行が、`[Basis]` を足す属性の行〔3 行〕だけであること。準備の 1 行・確かめは追加だけ）。
- **同じ形が他にあるか（対象の仕様の「直す範囲」2）**：ケース 2 の E2E 5 クラスに、**文書の順の補助メソッドは無い**（`compareDocumentPosition`・`DOCUMENT_POSITION`・`文書の順` を 5 ファイルで検索した。`EvaluateAsync` は `OrdTfReportScreenTests.cs:451` の `window.__printCount` だけ）。**直すものは無い**（作らない。ケース 2 に「画面上部・下部」の順の確かめを足すのは範囲外）。

## 3. 洗い出し：メインボタンを持つ画面で、フッタの中・見えることを確かめているか

ケース 2 のメインボタンを持つ画面は、標準のレイアウト（`_Layout.cshtml` の `#footer-buttons`）の 4 つのビュー（受注一覧・受注詳細・受注登録／編集〔`Edit.cshtml` が登録と編集の両方〕・帳票）と、専用のフッタを持つ出荷ダイアログ。`#contents #btnMain`・`#btnMain`・`#footer-buttons`・`#shipMain` を使う確かめの全件を、5 ファイルで検索して突き合わせた。

| 画面 | メインボタン | 既存の確かめ | フッタの中にあること | 見えること | 足すか |
| --- | --- | --- | --- | --- | --- |
| 受注一覧（`Index.cshtml`） | `#btnMain1` 検索（活性）、`#btnMain2`〜`5`（非活性） | `初期表示_ボタン`（`OrdTfScreenTests.cs:193`〜`198`） | **確かめていない**（`#contents` はフッタを含む） | 2〜5 は `#contents` の中で可視。**1 は可視を確かめていない**（アクセシブル名・活性だけ） | **足す（C-I）** |
| 受注詳細（`Detail.cshtml`） | `#btnMain1` 削除（出荷日が無ければ活性、あれば非活性）、`#btnMain2`〜`5`（非活性） | `詳細_メインボタンと編集の活性`（`OrdTfDetailScreenTests.cs:241`〜`247`） | **確かめていない**（同上） | 2〜5 は可視。**1 は確かめていない** | **足す（C-D）** |
| 受注登録・編集（`Edit.cshtml`） | `#btnMain1` 保存（活性）、`#btnMain2`〜`5`（非活性） | `登録_初期表示`（`OrdTfEditScreenTests.cs:230`〜`232`）。ほかに `#btnMain1` を押すだけ | **確かめていない**（1 は `#contents` の中の活性と、`#btnMain1` のキャプションだけ。2〜5 は `#btnMain` の非活性だけ） | **確かめていない**（1〜5 のどれも。`ToBeDisabledAsync` は非表示でも通る） | **足す（C-E）** |
| 帳票（`Report.cshtml`） | `#btnMain1`〜`5` すべて非活性（機能トランザクションのボタンが無い。決定 1〔OrdTfReport の決定のレポート〕） | `帳票_メインボタン`（`OrdTfReportScreenTests.cs:502`〜`507`）、`印刷_フッタのボタンも除く`（`#footer-buttons` の可視・印刷で非表示。囲みだけ） | **確かめていない**（`#footer-buttons` の可視は囲みだけで、ボタンが中にあるかは見ない） | 1〜5 とも `#contents` の中で可視 | **足す（C-R）**（使うメインボタンは無いが、5 つがフッタにあることは規約） |
| 出荷ダイアログ（`Ship.cshtml`。`Layout = null`） | `#shipMain1` 出荷確定／出荷情報を更新（常に活性）、`#shipMain2` 出荷取消（出荷済のとき活性）、`#shipMain3`〜`5`（非活性）。別に `#btnShipClose` 閉じる（メインボタンでない） | `一覧_出荷更新で元画面の上に重ねて表示される`（`OrdTfShipScreenTests.cs:287`〜`293`）：`#shipDialog #shipMainN` の個数 1・`#footer-buttons #shipMainN` の個数 0・`#shipMain3`〜`5` の可視・非活性 | ダイアログの中にあることは確かめている（`#shipDialog #shipMainN` の個数 1。標準のフッタに無いこととも合う） | **1・2 は確かめていない**（3〜5 だけ可視）。1・2 は押す確かめが多数あるが、押せることは見えることの確かめにならない（押す前の `ToBeEnabledAsync` は非表示でも通る） | **足す（C-S）**（1・2 の可視。使うメインボタン） |
| 遷移だけのボタン（`#btnEdit`・`#btnBack`・`#btnNew`・`#btnCancel`・`#btnShip`・`#btnPrint` ほか） | フッタに無い（メインボタンに含めない） | `#footer-buttons #btnXxx` の `ToHaveCountAsync(0)`（`OrdTfDetailScreenTests.cs:255`・`256`・`491`・`OrdTfEditScreenTests.cs:234`・`OrdTfReportScreenTests.cs:405`・`406`・`510`・`527`・`OrdTfShipScreenTests.cs:309` ほか） | 既存の確かめがある | — | **足さない**（重複） |

- `#btnMain1`〜`5` をクリックする既存のケースは、ボタンの位置を見ないので、配置の確かめにならない（クリックの前の `ToBeEnabledAsync` は、非表示でも通る。Playwright のクリックは見えることを待つので、見えなければクリックが時間切れで落ちるが、それは配置の確かめを意図したものではなく、フッタの外にあっても押せる）。
- **出荷ダイアログのメインボタンの「フッタ部」**：規約は「ダイアログのフッタ部に 5 つ」とするが、ダイアログのフッタ部を示す要素・id は仕様に無い（実装の class `ship-footer` は仕様の外）。**ダイアログの中にある・見える**までを確かめる（1 章）。位置（ダイアログの下部）は、`SC-ORD-04` の画面定義書の「配置」〔決定 1〔OrdTfShip の決定のレポート〕の答え 3：ダイアログの下部〕から文書の順を確かめることもできるが、**この回の対象の仕様「直す範囲」3 は「`#footer-buttons` の中にあること・使うものが見えること」で、ダイアログの位置は含まない**ので作らない（位置は OrdTfShip の決定のレポート「終わり 1」で人の目の確認にした。6 章）。
- ページングのボタン・`#btnCondClear`・各画面の入力支援のボタン（`#btnAddLine` ほか）は、メインボタンに含まれず画面定義書の配置に従う（規約「画面共通」）。対象外。

## 4. 画面の E2E（既存のケースへの確かめの追加）

| 追加 | 画面・ケース | 前提・操作 | 置き場所 | 期待（既存の期待の**後ろ**に足す） |
| --- | --- | --- | --- | --- |
| C-I | `OrdTfScreenTests`：`初期表示_ボタン`（`EV-ORD-101`・`SC-ORD-01-B01`・`B05`。**根拠に `Basis("cmn-framework.md の画面共通")` を 1 つ足す**） | 既存と同じ（K の受注 21 件。`/OrdTf` を開く） | 既存の `for`（`#btnMain2〜5`）の直後、ページングの確かめの前 | `#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`）。**1 つでも `#footer-buttons` の外にある・見えないと落ちる** |
| C-D | `OrdTfDetailScreenTests`：`詳細_メインボタンと編集の活性`（TestCase：出荷日 NULL／`2198/03/10`。根拠に規約：画面共通は既にある） | 既存と同じ（受注 1 件。出荷日は TestCase。詳細を開く） | メソッドの末尾（`#footer-buttons #btnBack` の `ToHaveCountAsync(0)` の後ろ） | `#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`）。削除（`#btnMain1`）が非活性（出荷済）のときも見える。2 通りの TestCase のどちらでも確かめる |
| C-E | `OrdTfEditScreenTests`：`登録_初期表示`（`EV-ORD-301` ほか。**根拠に `Basis("cmn-framework.md の画面共通")` を 1 つ足す**） | 既存と同じ（登録の画面を開く） | 既存の `for (int i = 2; …) … #btnMain` の行の直後（`#btnCancel` の確かめの前） | `#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`） |
| C-S | `OrdTfShipScreenTests`：`一覧_出荷更新で元画面の上に重ねて表示される`（`EV-ORD-108`・`F-5`・`決定 1`〔OrdTfShip の決定のレポート。テストの Basis の文字列は変えない〕。**根拠に `Basis("cmn-framework.md の画面共通")` を 1 つ足す**） | 既存と同じ（一覧を検索して出荷ダイアログを開く） | メソッドの末尾（`#shipMain3〜5` の `for` の後ろ） | `#shipDialog #shipMain1`・`#shipDialog #shipMain2` がそれぞれ**見える**（`ToBeVisibleAsync`）。2 は未出荷なので非活性だが見える |
| C-R | `OrdTfReportScreenTests`：`帳票_メインボタン`（`Basis("cmn-framework.md の画面共通")`・`決定 1`〔OrdTfReport の決定のレポート。Basis の文字列は変えない〕は既にある） | 既存と同じ（納品書を開く） | 既存の `for` の直後（印刷の確かめの前） | `#footer-buttons #btnMain1`〜`#btnMain5` の 5 つがそれぞれ**見える**（`ToBeVisibleAsync`）。すべて非活性・キャプションなしでも見える |

### 4.1 数

- **追加：ケース 0 件・テストメソッド 0 件・テストケース 0 件・補助メソッド 0 件**（既存のメソッドの中に確かめを足すだけ）。確かめの追加：C-I 5 件、C-D 5 件 × TestCase 2 通り、C-E 5 件、C-S 2 件、C-R 5 件。
- 既存の E2E のメソッド数・テストケース数は変わらない（段 2 の報告で、実際に数えた数を書く）。
- B層のテストは流さない（B層・SQL・`Shared\` を変えない）。

## 5. 段 2 の確かめ方（予定）

- **土台は要らない**（要素・画面は作成済みで、ビルドが通る）。
- **最初から通るケース**：足した確かめ（C-I・C-D・C-E・C-S・C-R）のすべてが最初から通る見込み。**HEAD の実装で実測して確かめる**（見込みで書かない）。
- **壊す確かめ**（`TESTING.md` 4 の 3。1 か所ずつ一時的に壊し、足した確かめが落ちることを確かめて戻す。**戻したファイルの更新時刻を今にしてから流す**）。段 2 の報告に、壊した箇所・落ちたケース・落ち方の例（実際の `Locator expected to be visible`・`element(s) not found` など。壊し方が効いて意図した落ち方になっているか）・戻した後の全件の結果を書く。**壊すたびに `dotnet run` がビルドし直すので、1 回目は起動に時間がかかる**（`AppHost` は 3 分まで待つ。足りなければ決定のレポートに書く）。

  | # | 壊す箇所（`MVC_Sample_Core\MVC_Sample\Views\OrdTf\`。1 か所ずつ。戻してから次） | 落ちるはずのケース | 落ちるはずの確かめ |
  | --- | --- | --- | --- |
  | 1 | `Detail.cshtml`：削除のボタン（`#btnMain1`。`form="OrdTfDeleteForm"` を持つので本文に置いても送信できる）を `@section FooterButtonsSection` の外（本文。`#messageArea` の近く）へ移す | `詳細_メインボタンと編集の活性`（2 通りとも） | C-D（`#footer-buttons #btnMain1` の `ToBeVisibleAsync`）。**既存の `#contents #btnMain1` のアクセシブル名・活性（`:241`〜`243`）は通ることを実測で書く** |
  | 2 | `Detail.cshtml`：`#btnMain2`〜`5` の `@for` をセクションの外へ | 同上（2 通りとも） | C-D（`#btnMain2`）。既存の `#contents #btnMain2〜5` は通る |
  | 3 | `Index.cshtml`：検索の `#btnMain1` をセクションの外（フォームの後ろ）へ | `初期表示_ボタン` | C-I（`#btnMain1`）。既存の `#contents #btnMain1`（`:193`・`:194`）は通る |
  | 4 | `Index.cshtml`：`#btnMain1` に `style="width:0;height:0;padding:0;border:0;overflow:hidden"` を付ける（アクセシブル名・活性は保ち、外接矩形だけ空にする） | `初期表示_ボタン` | C-I の `#btnMain1` の `ToBeVisibleAsync` **だけ**（既存の `:193`・`:194` は通る。ケース 2 の既存は 1 の可視を見ていない＝今回の穴） |
  | 5 | `Edit.cshtml`：保存の `#btnMain1` をセクションの外へ | `登録_初期表示` | C-E（`#btnMain1`）。既存の `#contents #btnMain1` の活性（`:230`）・キャプション（`:231`）は通る |
  | 6 | `Edit.cshtml`：`#btnMain3` に同じ `style` を付ける（`#btnMain2`〜`5` の `@for` の中で、`i == 3` のときだけ） | `登録_初期表示` | C-E の `#btnMain3` の `ToBeVisibleAsync` **だけ**。既存の `#btnMain3` の非活性（`:232`。`ToBeDisabledAsync` は非表示でも通る）は通る |
  | 7 | `Report.cshtml`：`#btnMain1`〜`5` の `@for` をセクションの外へ | `帳票_メインボタン`（`印刷_フッタのボタンも除く` は、予定では囲みだけ見るので通るとしたが、実測は、ボタンが空になった囲みが見えなくなって落ちた。9 章） | C-R（`#btnMain1`）。既存の `#contents #btnMain` の可視・非活性（`:504`・`:505`）は通る |
  | 8 | `Ship.cshtml`：`#shipMain1` に同じ `style` を付ける | `一覧_出荷更新で元画面の上に重ねて表示される` | C-S の `#shipDialog #shipMain1` の `ToBeVisibleAsync` **だけ**（既存の `ToHaveCountAsync(1)`・`#shipMain3〜5` の確かめは通る） |
  | 9 | `Ship.cshtml`：`#shipMain2` に同じ `style` を付ける（`id="shipMain2"` の 1 行） | 同上 | C-S の `#shipDialog #shipMain2` の `ToBeVisibleAsync` **だけ** |

  - 壊した状態で流すのは、その壊し方が効くケースだけ（1・2：詳細。3・4：一覧。5・6：登録。7：帳票。8・9：出荷）。戻したら、`git status` で `Views\` が未変更を確かめる。
  - 4・6・8・9 は、`display:none` でなく、アクセシブル名・活性を保ったまま外接矩形を空にする壊し方（`display:none` だと既存の `ToHaveAccessibleNameAsync` などが先に落ち、足した確かめだけが捕まえる壊れ方を示せないため。ケース 1・3 と同じ）。
  - **ナビゲーションの待ちの壊す確かめは作らない**（コンパイル・起動の時間による揺れで、決定的に落とせない。ケース 1 と同じ）。段 2 の確かめは、差分で 5 クラスの `SetUp` に足した行が `SetDefaultNavigationTimeout(60000)` だけであること（レビュー役が確かめる）と、壊す確かめの 1 回目（ビルドし直し）で `GotoAsync` が時間切れにならないことの観察とする。
- **既存のケース**：足した後に、5 クラスの既存の全テストケースを、クラスごとに全件流して 1 件も落ちないことを確かめる（`MVC_Sample_Core\MVC_Sample.E2ETests`。`dotnet test <csproj>`）。揺れ（時間切れ）が出たら、待ちを延ばさず単独で流し直し、そのときの時刻と、動いていたテストのプロセス（iisexpress・testhost・dotnet test・vstest・dotnet run のアプリ）を書く。
- **B層のテストは流さない**。
- テストのファイル：5 クラス（確かめの追加・`[Basis]` の追加・準備の 1 行）。`TestData.cs`・`MessageRows.cs`・`SubmitGuard.cs`・`DateInput.cs` は変えない。

## 6. 作らないケースと理由

| 対象 | 理由 |
| --- | --- |
| 文書の順の補助メソッドの強化 | ケース 2 に補助メソッドが無い（2 章）。「画面上部・下部」の順の確かめを足すのは範囲外 |
| 出荷ダイアログの「フッタ部」の位置（`#shipMain1`〜`5` が `#btnShipClose` と同じ行にある・ダイアログの下部にある） | 対象の仕様「直す範囲」3 の範囲外（`#footer-buttons` の中にあること・使うものが見えること）。ダイアログのフッタ部を示す仕様上の要素が無く、実装の class（`ship-footer`）は根拠にしない。位置（ダイアログの下部。`SC-ORD-04-B01`〜`B03`）は、OrdTfShip の決定のレポート（[test3-testfirst-OrdTfShip-mvc-core-decisions.md](./test3-testfirst-OrdTfShip-mvc-core-decisions.md)）の「終わり 1」で、E2E でなく人の目で見る確認にした。必要なら、仕様の決定として人に上げる（7 章） |
| 受注詳細の `#btnMain1`〜`5` を押したときの振る舞いの配置への依存 | 範囲外（配置だけ） |
| ケース 2 の「受注詳細から出荷ダイアログを開いた状態」のフッタの確かめ（`詳細_出荷更新で元画面の上に重ねて表示される`） | C-D が詳細の標準のフッタを確かめ、C-S がダイアログのメインボタンを確かめる。ダイアログを重ねた状態の詳細の `#btnMain1`（`OrdTfShipScreenTests.cs:325`）は、ダイアログ表示中の元画面で、フッタの位置の確かめではない。重複して足さない |
| メインボタンの位置（ピクセル・行数、フッタの中での並び順） | 規約が決めていない（フッタの中にあることだけを確かめる） |
| ナビゲーションの待ちの失敗を再現するケース | 決定的に作れない（5 章） |
| `SC-ORD-03`〜`05` | 範囲外 |

## 7. 仕様の決定（人に上げる）

**なし**。メインボタンをフッタ部に置くことは規約「画面共通」が決めていて、決定記録に食い違う決定は無い（冒頭）。「見える」ことは、メインボタンがフッタに「配置される」（規約）ことの確かめで、位置の定義を新たに決めない。**出荷ダイアログのフッタ部の位置（6 章）は、この回の対象外で、作らない**（位置は OrdTfShip の決定のレポート「終わり 1」で人の目の確認にした。E2E にするなら、ダイアログのフッタ部の定義を仕様の決定として人に上げる）。

## 8. 実装の決定（人に上げない。段 3 の計画に書く）

1. **既存のケースに足す形にした**（ケースを足す形にしない）。理由：同じ画面を開く手間が増えず、ケースの数・Basis の組を変えない（ケース 1・3 と同じ）。壊す確かめで、足した確かめが**実際に落ちる**ことを 5 章の表で確かめる。
2. **確かめは `#footer-buttons #btnMainN`（出荷ダイアログは `#shipDialog #shipMainN`）の `ToBeVisibleAsync`**（補助メソッドにしない。ケース 1・3 と同じ形）。
3. **段 4 の実装の変更は無い見込み**（5 章の「最初から通る」）。通らないときは、作りの誤りとして決定のレポートに書いて止まる（対象の仕様「範囲外」）。

## 9. 段 2 の実測（実装役。モデル claude-sonnet-5-5）

- 変えたファイル：`MVC_Sample_Core\MVC_Sample.E2ETests\` の `OrdTfScreenTests.cs`・`OrdTfDetailScreenTests.cs`・`OrdTfEditScreenTests.cs`・`OrdTfShipScreenTests.cs`・`OrdTfReportScreenTests.cs`（5 クラスの `[SetUp]` に `SetDefaultNavigationTimeout(60000)` とコメント 1 行・C-I・C-D・C-E・C-S・C-R・`[Basis]` の追加 3 つ）。ビュー・P層・B層は変えていない（`git status` はテストの 5 ファイルだけ）。
- **差分**：削除された行は 3 行（`初期表示_ボタン`・`登録_初期表示`〔2 行目の `Basis` の行〕・`一覧_出荷更新で…` の属性の行を、`Basis("cmn-framework.md の画面共通")` を足した行で置き換えた。元の `Basis` は全部残っている）。そのほかは追加だけ。`Expect(`・`Assert.` の削除・変更は 0 行。
- **数**：実際に数えた（trx）。**合計 221 メソッド・282 テストケース**。クラスごと：`OrdTfDetailScreenTests` 28 メソッド・29 テストケース、`OrdTfScreenTests` 58 メソッド・106 テストケース、`OrdTfEditScreenTests` 69 メソッド・75 テストケース、`OrdTfShipScreenTests` 49 メソッド・51 テストケース、`OrdTfReportScreenTests` 17 メソッド・21 テストケース。足したのは確かめだけで、メソッド・テストケースは増えていない。
- **最初から通ったケース**（HEAD の実装で実測。`dotnet test … --no-build --filter`。19:42。trx は `C:\Users\nishi\AppData\Local\Temp\e2e-trx\c2s2_first.trx`）：`詳細_メインボタンと編集の活性`（2 通り）・`初期表示_ボタン`・`登録_初期表示`・`帳票_メインボタン`・`一覧_出荷更新で元画面の上に重ねて表示される`。**合格 6／6**。足した確かめ（C-I・C-D・C-E・C-S・C-R）のすべてが最初から通った（Red にならない）。
- **壊す確かめ**（`Views\OrdTf\` を 1 か所ずつ壊し、その壊し方が効くケースを流し、戻した。`dotnet run` がビルドし直して起動する。trx は `e2e-trx\c2s2_brk<番号>.trx`。壊すスクリプトと元のビューの退避は `…\Temp\e2e-brk\c2brk.py`・`c2_*.orig`。**どの回も、ビルド・起動と `GotoAsync` が時間切れにならなかった**）：

  | # | 壊した箇所 | 結果 | 落ちた確かめ（テストのファイルの行）と落ち方 |
  | --- | --- | --- | --- |
  | 1 | `Detail.cshtml`：削除の `#btnMain1` をセクションの外（`_OrdTfMessages` の描画の直後）へ | 詳細 2 通りとも落ちた | C-D（`OrdTfDetailScreenTests.cs:261`）。`Locator expected to be visible`、`Error: element(s) not found`、`Locator("#footer-buttons #btnMain1")`。失敗は 261 行だけで、既存の `#contents #btnMain1` の確かめ（`:241`〜`243`）は通った |
  | 2 | `Detail.cshtml`：`#btnMain2`〜`5` の `@for` をセクションの外へ | 詳細 2 通りとも落ちた | C-D（`:261`）。`Locator("#footer-buttons #btnMain2")`、`element(s) not found`。既存の `#contents #btnMain2〜5` は通った |
  | 3 | `Index.cshtml`：検索の `#btnMain1` をセクションの外（`FooterScriptsSection` の前）へ | `初期表示_ボタン` が落ちた | C-I（`OrdTfScreenTests.cs:204`）。`Locator("#footer-buttons #btnMain1")`、`element(s) not found`。既存の `#contents #btnMain1` は通った |
  | 4 | `Index.cshtml`：`#btnMain1` に `style="width:0;height:0;padding:0;border:0;overflow:hidden"` | `初期表示_ボタン` が落ちた | C-I の `#btnMain1`（`:204`）。`Locator expected to be visible`、`locator resolved to <button type="submit" id="btnMain1" form="OrdTfForm" … >検索</button>`、`unexpected value "hidden"`。既存の `:193`・`:194` は通った |
  | 5 | `Edit.cshtml`：保存の `#btnMain1` をセクションの外（`lineTemplate` の前）へ | `登録_初期表示` が落ちた | C-E（`OrdTfEditScreenTests.cs:237`）。`Locator("#footer-buttons #btnMain1")`、`element(s) not found`。既存の `#contents #btnMain1` の活性・キャプションは通った |
  | 6 | `Edit.cshtml`：`#btnMain3` だけに同じ `style`（`i == 3` のとき） | `登録_初期表示` が落ちた | C-E の `#btnMain3`（`:237`）。`locator resolved to <button type="button" id="btnMain3" disabled="disabled" class="btn btn-secondary"></button>`、`unexpected value "hidden"`。既存の `#btnMain3` の非活性の確かめは通った（非表示でも通る＝今回の穴） |
  | 7 | `Report.cshtml`：`#btnMain1`〜`5` の `@for` をセクションの外へ | `帳票_メインボタン` が落ちた。**`印刷_フッタのボタンも除く` も落ちた**（予定の表では「通る」と書いたが、実測は違った） | C-R（`OrdTfReportScreenTests.cs:512`）。`Locator("#footer-buttons #btnMain1")`、`element(s) not found`。**`印刷_フッタのボタンも除く`（`:488`、既存）は、`#footer-buttons` の `ToBeVisibleAsync` で `unexpected value "hidden"`（`<div id="footer-buttons">` が空になり、高さ 0）で落ちた**。ボタンが空になったフッタの囲みは、既存の確かめでも見えなくなる（予定の「囲みだけを見るので通る」は誤り）。C-R が落ちることには影響しない |
  | 8 | `Ship.cshtml`：`#shipMain1` に同じ `style`（`flex` の中の幅 0） | `一覧_出荷更新で元画面の上に重ねて表示される` が落ちた | C-S（`OrdTfShipScreenTests.cs:299`）。`Locator expected to be visible`、`locator resolved to <button type="button" id="shipMain1" class="btn btn-primary">出荷確定</button>`、`unexpected value "hidden"`（**`flex` の中でも幅・高さ 0 で `hidden` になることを実測した**）。既存の確かめ（個数・`#shipMain3〜5`）は通った |
  | 9 | `Ship.cshtml`：`#shipMain2` に同じ `style` | 同上 | C-S（`:299`）。`locator resolved to <button type="button" id="shipMain2" disabled="disabled" class="btn btn-danger">出荷取消</button>`、`unexpected value "hidden"` |

  - 失敗の場所は、足した確かめの `for` の行（C-D `:261`・C-I `:204`・C-E `:237`・C-R `:512`・C-S `:299`）。7 の `印刷_フッタのボタンも除く`（`:488`）だけが例外（上記）。意図した落ち方になっている（`element(s) not found` はフッタの外に出した 1〜3・5・7、`unexpected value "hidden"` は外接矩形を空にした 4・6・8・9）。
  - 壊したビューの Razor のコンパイル・起動は、1〜9 とも通った（6 の `Html.Raw` の三項演算子を含む）。
- **戻した後**：9 回とも、退避した元のファイルをコピーして更新時刻を今にした。**`git status` で `Views\` が未変更であることを確かめた**（差分はテストの 5 ファイルだけ）。
- **全件**（ケース 2 の E2E。クラスごと。`--no-build`。trx は `e2e-trx\c2s2_full_<クラス>.trx`）：`OrdTfDetailScreenTests` 合格 29／29（19:48〜19:49。1 分 13 秒）、`OrdTfScreenTests` 合格 106／106（19:49〜19:55。5 分 35 秒）、`OrdTfEditScreenTests` 合格 75／75（19:55〜19:58。2 分 40 秒）、`OrdTfShipScreenTests` 合格 51／51（19:58〜20:00。1 分 50 秒）、`OrdTfReportScreenTests` 合格 21／21（20:00〜20:01。36 秒）。合計 282 テストケース・失敗 0。**揺れて落ちたものなし**。
- **動いていたほかのプロセス**：始め（19:42）・全件の前（19:48）・全件の後（20:01）とも、iisexpress・testhost・dotnet test・vstest・`dotnet run` のアプリは 0 件（外のものも無し）。重なりも揺れも無かった。
- データ：始め（19:42）と終わり（20:01）に、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（始めの値のまま）を確かめた。
