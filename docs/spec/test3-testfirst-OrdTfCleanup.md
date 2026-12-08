# 受注管理の 3 ケースの片付け（OrdTfCleanup）
[共通の決まり](./cmn-testfirst.md)に従い、受注管理の画面が 3 ケースそろった後の片付けをする（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 24 回目）。
片付けるのは、21〜23 回目の「見てほしいこと」と目で見る確認で、作者が直すと決めた 3 つ。**仕様（本文・決定記録）は変えない。**

## 作るケース
**ケース1（MVC_Sample）→ ケース3（WebForms_Sample）→ ケース2（MVC_Sample_Core）の順**に、ケースごとに回す（同時にでなく）。

| 直すこと | ケース 1 | ケース 3 | ケース 2 |
| --- | --- | --- | --- |
| A. 出荷ステータス更新の子画面のマスタ | － | ○ | － |
| B. 帳票種別の表示名（`DEC-ORD-97`） | － | － | ○ |
| C. テストの仕掛けの部品を共通にまとめる | ○ | ○ | ○ |

範囲を書く前に、代行役が 3 ケースの今の作りを確かめた：
- **A**：ケース 3 の出荷ステータス更新（`Aspx/OrdTf/OrdTfShip.aspx`。`ShowModalScreen` で別のウィンドウに開く子画面）は、ふつうの画面と同じ `footerScreen.master` を使っていて、ヘッダ・左メニュー・ページのフッタ（「Powered by OpenTouryo」の帯）が出る。目で見る確認で作者が見つけた。
  - 規約（[cmn-framework.md](./cmn-framework.md)「画面共通」「WebForms」。e2e3050）に、ダイアログ（子画面を含む）はヘッダ・左メニュー・ページのフッタを持たず、コンテンツとフッタ部のメインボタン 5 つだけにすること、WebForms の子画面は子画面用の Master Page を使うことを足した。
  - 見本のマスタに、ヘッダ・左メニューを持たないものは無い（`testBlankScreen.master`・`testBlankScreenNoJs.master` も持つ）。新しく作る。
  - ケース 1・2 の出荷ダイアログは `Layout = null` で重ねて出し、ダイアログの中のフッタ部（`ship-footer`）にメインボタン 5 つと閉じるを置いている。これに合わせる。
- **B**：ケース 1・3 の帳票は、帳票種別の表示名 `<label id="reportTypeLabel" for="reportType">帳票種別＊</label>` を出し、印刷では表示名も除いている（`DEC-ORD-97`。23 回目）。ケース 2（`Views/OrdTf/Report.cshtml`）は 23 回目より前に作ったので、表示名が無い。印刷で隠す並びにも `#reportTypeLabel` が無い。
- **C**：3 ケースとも、編集のクラス（`OrdTfEditScreenTests`）と出荷のクラス（`OrdTfShipScreenTests`）に、同じ形の仕掛けの部品が 1 つずつある（22 回目に写した）。仕掛けの中の例外を控える `hookError`、TearDown でそれを失敗にする行、route を終わらせる `FinishRouteAsync`（ケース 3 は名前が違う所がある）。片方だけを直すとずれる。

## 回し方
1. **段 1（テスト仕様）**：ケースごとに、直す箇所・新しい期待・まとめた部品の形・壊す確かめを書き、レビュー役の承認を受ける。
   - A：子画面に、ヘッダ（`.page-header`）・左メニュー（`.nav-side-menu`）・ページのフッタ（`footer`）が無いこと、メインボタン 5 つ（`#btnMain1`〜`#btnMain5`）とコンテンツがあることを確かめるケースを、出荷のクラスに足す。
   - B：ケース 1 の RC-1・RC-2（表示名が見えて「帳票種別＊」）と、印刷で隠すものの並び（`#reportTypeLabel` を含む）の期待を、ケース 2 の同じテストに足す。
   - C：部品をまとめる先（テストのプロジェクトの中の 1 か所）と形を決める。期待を確かめる行は変えない。
2. **段 2（Red）**：A・B の新しい期待が、今の作りで期待どおりの理由で落ちることを確かめる。C は期待を変えないので、Red は無い。
3. **段 3（実装）**：
   - A：子画面用のマスタ（例：`Aspx/Common/Master/dialogScreen.master`。`.cs`・`.designer.cs` も）を作り、`OrdTfShip.aspx` をこれに替える。
     - 持つもの：`form`、コンテンツ、フッタ部のメインボタン 5 つ（id は今のまま `btnMain1`〜`5`。子画面は別のウィンドウなのでぶつからない）、Open 棟梁の隠し項目（`ChildScreenType` など。`footerScreen.master` の「FxCode」の部分）、フレームワークの script。
     - 持たないもの：ヘッダ、左メニュー、ページのフッタ。
     - net48 の csproj の `Content`・`Compile` に新しいファイルを足す（共通のレビューの観点の段 4）。
     - 閉じる（`btnShipClose`）の置き場は今のまま。
   - B：ケース 1 と同じ表示名を出し、印刷で隠す並びに足す。
   - C：部品をまとめ、編集・出荷の両クラスから使う。
4. **壊す確かめ（C）**：まとめた部品で、編集・出荷の仕掛けの中で一時的に例外を投げ、時間切れでなく TearDown の失敗が原因を指して落ちることを、両クラスで 1 つずつ確かめてから、一時の変更を消す。
5. **段 4（全件）**：そのケースの E2E の全件を、テストのクラスで分けて流す。レビュー役の承認の後、**司令役がコミットする**（`Tested-with: e2e`・`Reviewed-with:`。A・B は期待を足すので `Expectation-Change:` を付ける）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点。

あわせて読む：
- 23 回目の範囲・テスト仕様（`docs/spec/test3-testfirst-OrdTfReportCase13*.md`）。
- 22 回目の範囲・決定のレポート（`docs/spec/test3-testfirst-OrdTfShipHook*.md`）。
- 規約の「画面共通」「WebForms」（e2e3050 の差分）。
- 目で見る確認の一覧（`docs/plan/test3-testfirst-OrdTf-visual-check.md`）。

範囲外（作らない）：
- 作者が今のままと決めたもの：
  - 一覧へ移すエラーの行を文言で見分けること（21 回目の要レビュー 3。決定のレポートに既知の制約として書いてある）。
  - ケース 1 の種別の切替の「サーバへの要求 0 件」の期待（23 回目の要レビュー 3）。
  - エンコードのケースの根拠（23 回目の要レビュー 4）。
- `DEC-ORD-98`（廃番の商品を含む受注の出荷。作りとテストは変えない）。
- MVC の出荷ダイアログ、閉じるの置き場、`SubmitGuard.cs`、Windows Forms。
- ほかに直したい所を見つけたら、直さずに決定のレポートに書く。

## 期待値の変更
- 足す：A のケース（ケース 3）、B の表示名と印刷で隠す並び（ケース 2）。
- 変えない：既存の期待を確かめる行と `[Basis]`。C で期待の行に差分があれば差し戻す。

## データを書き換えるテスト
- 出荷・編集のクラスは `Orders`・`Order Details` などを書き換える。**テストは、テストが自分で作った受注・明細・商品（と顧客）だけを書き換える・消す**。既存の受注（830 件）・商品（77 件）は書き換えない。作った行は、テストが落ちても後片付けで消す（壊す確かめの後も）。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。
  - 始めの値は、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077（この回の前に初期化し直した）。
  - 受注 ID の最大は進む（IDENTITY）ので比べない。**在庫の合計と未出荷の件数が始めと同じか**を必ず見る。
- 全件の流しは 1 回だけ起動し、起動の前に同じテストのプロセスが残っていないことを確かめる（`docs/plan/cmn-testfirst.md`）。

接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」）。

## 名前（固定）
| 対象 | 名前 |
| --- | --- |
| テストのクラス | 作成済みの `OrdTfShipScreenTests`・`OrdTfEditScreenTests`・`OrdTfReportScreenTests`（各ケースの `*.E2ETests\`）を直す。まとめた部品の名前は段 1 で決める |
| 子画面用のマスタ（ケース 3） | `Aspx/Common/Master/dialogScreen.master`（`.cs`・`.designer.cs`） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfCleanup-mvc-tests.md`（ケース 1）・`-webforms-tests.md`（ケース 3）・`-mvc-core-tests.md`（ケース 2） |
| 計画 | `docs/plan/test3-testfirst-OrdTfCleanup-mvc.md`・`-webforms.md`・`-mvc-core.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfCleanup-decisions.md`（3 ケースで 1 つ。司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
