# 受注一覧・ケース 5（OrdTfListCase5）
[共通の決まり](./cmn-testfirst.md)に従い、ケース 5（WSClientWin_sample。3 層 C/S の Windows Forms）に受注一覧（`SC-ORD-01`）を作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 31 回目）。
ケース 5 の受注管理は、画面ごとに 1 回ずつ回す（この回：受注一覧。後の回：受注詳細・編集・出荷ダイアログ・帳票）。**この回で、Windows Forms の画面の E2E の書き方も決める**（作者の判断：FlaUI〔UIA3〕で、実際に exe を起動して操作する）。

## 作るケース
**ケース 5（`WS_sample\WSClient_sample\WSClientWin_sample`・net48）だけ。**
- 3 層：クライアント（WSClientWin_sample）→ 通信制御 → サービスのホスト（`WS_sample\ServiceInterface\ASPNETWebService`。IIS Express）→ B層（`WS_sample\WSServer_sample`。`Shared\` の `OrdTfBusiness` をリンク済み）。
- **B層は作成済み**（ケース 1〜3 と共用。`Shared\WSServer_sample.Tests\`）。変えない見込み。変えたときは、B層のテストを net10.0 → net48 の順に（同時にでなく）全件流す（`docs/plan/cmn-testfirst.md`「B層を共用する構成」）。
- ケース 1〜3 は直さない。

## 作る範囲
仕様は NorthwindDbSampleSpec のブランチ `proxy/ord-management`（版は司令役への指示に書く）。**`SC-ORD-01` の今の仕様（本文と、これまでのすべての決定記録）から起こす。**
ケース 1〜3 の受注一覧は 31 回の間に決定を足しながら作ったが、ケース 5 はその結果に一度に合わせる。

1. **受注一覧の画面**（`SC-ORD-01`）：検索条件・検索・一覧・ページング（ページ番号の入力を含む）・並べ替え・共通メッセージ領域。`EV-ORD-101`〜`105` と、受注一覧に当たる決定記録（`LLD/Decisions/Common.md`・`Orders.md`）。
   - 受注一覧に無い画面（詳細・編集・出荷・帳票）への遷移（新規・詳細・出荷のボタン、`EV-ORD-106` など）は、**後の回で作る**。ボタンを置くかは段 1 で決める（置くなら押せない状態にする）。
   - 一覧の状態を画面をまたいで保つこと（詳細から戻ったとき）も後の回。
2. **起動**：[規約](./cmn-framework.md)「WindowsForms」のとおり、`Program.cs` から起動した選択ダイアログの結果で初期画面を振り分け、「受注一覧」を選べるようにする。既存のサンプルの画面（`Form1` など）とログインは消さない。
   画面端に通信制御のサービス論理名を選ぶドロップダウンを置く（規約）。**E2E は ASP.NET WebAPI（`protocol="5"`）の論理名で流す。**
3. **Windows Forms の画面の E2E**（この回で決める）：
   - プロジェクト：`WS_sample\WSClient_sample\WSClientWin_sample.E2ETests\`（net48・NUnit。`[Basis]`・`[TearDown]` の後始末は Web の E2E と同じ。検出器は `*.E2ETests/` を見張る）。
   - 道具：FlaUI（UIA3）。クライアントの exe を起動し、コントロールの `Name`（UIA の AutomationId）で探す。値の入力・ボタン・選択は、できるだけ UIA のパターン（Value・Invoke・SelectionItem・Grid）で行い、マウス・キーボードの模擬は、仕様がキー操作を決めているとき（ページ番号の Enter など）だけにする。
   - サーバ：テストがホスト（ASPNETWebService）を IIS Express で起動し、終わりに止める（**テストが起動したプロセスだけを止める**。ほかの IIS Express・exe を止めない）。
   - 待ち：固定の時間を待たない（`Thread.Sleep` を使わない）。状態に着いたことを条件で待つ（FlaUI の `Retry`・待ちの部品）。サーバの呼び出しの後は、画面が変わったことの印を待つ。
   - **テストはデスクトップに窓を開く。** 流している間に人が操作すると揺れる。揺れたときは、デスクトップの操作との重なりも疑う（決定のレポートの「E2E の揺れ」に書く）。
   - `TESTING.md` 2 の表に、Windows Forms の画面の E2E の行を足す（何を確かめるか・書き方。スキルが無いので、書き方はこの回のテスト仕様の章を指す）。
   - 書き方（起動・探し方・待ち・後始末・プロセスの扱い）を、テスト仕様の 1 章に、後でスキルにできる形でまとめる。
4. **Windows Forms で仕様の読みが分かれる所**：仕様と規約の多くは Web を前提に書かれている。次は、段 1 で、仕様と規約から期待が決まるかを確かめ、決まらなければ決定に上げる（ほかにも見つけたら同じ）。
   - 共通メッセージ領域の作り（コントロール）と、種類（情報・警告・エラー）の区別（規約は Web だけ行ごとの class と決めている）
   - 多重クリックの抑止（サーバの呼び出しの間のボタン・画面の扱い）
   - 日付の入力のコントロール（文字の入力か `DateTimePicker` か）と、入力途中・形式の違反の扱い（`DEC-CMN-12`・`14` など）
   - 一覧（`DataGridView`）の列見出しでの並べ替え（`EV-ORD-105`。コントロールの既定の並べ替えでなく、サーバの並べ替えにするか）
   - 確認・知らせのダイアログ（規約は `MessageBox`）
   決定の記録先は、仕様の決定なら決定記録、Windows Forms の作り方なら規約（`cmn-framework.md`「WindowsForms」）。

確かめ方：共通のレビューの観点 `docs/plan/cmn-testfirst-review.md` と、この回の観点（`docs/plan/test3-testfirst-OrdTfListCase5-review.md`）。

あわせて読む：[規約](./cmn-framework.md)「画面共通」・「WindowsForms」、スキル `opentouryo-layer-p-winforms-screen`・`opentouryo-layer-p-winforms-event`・`opentouryo-winforms-crud-screens`・`opentouryo-transmission`・`opentouryo-p-call-business`、ケース 1〜3 の受注一覧のテスト仕様（`docs/spec/test3-testfirst-OrdTf-mvc-core-tests.md` など）。
**テストの期待はケース 1〜3 の実装ではなく、仕様と規約から起こす**（ケース 1〜3 のテスト仕様は参考。写すときは、このケースのテスト仕様の表と 1 件ずつ突き合わせる）。
**`LLD/ImplementationNotes`（実装の記録）はテストの根拠にしない。**

範囲外（作らない）：受注一覧のほかの画面とそこへの遷移、ケース 1〜3、B層の変更（足りないものが見つかったら、B層のテストから足す）、WCF（`protocol="4"`）での確かめ、Web の E2E。

## 期待値の変更
無い（新しいケースだけ）。

## データを書き換えるテスト
- 受注一覧は検索・並べ替え・ページ移動だけで、書き換えない見込み。並べ替えの NULL の行（`DEC-ORD-13`）などに要るデータを足すなら、テストが作って後片付けで消す。既存の行は書き換えない。
- **件数は `scripts/db-counts.ps1` で確かめる**（[規約](./cmn-framework.md)「データベース」。実装役・レビュー役とも、テストの前後に）。始めの値は、受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21・受注 ID の最大 11077。
- 流し方と外の E2E の待ち方は、`docs/plan/cmn-testfirst.md` の決まり文句のとおり（Windows Forms の E2E でも同じ）。

接続先は RowVersion 付きの `Northwind2`（[規約](./cmn-framework.md)「データベース」。ホストの設定で確かめる）。

## 名前（固定）
ProgramID は **`OrdTf`**。

| 対象 | 名前 |
| --- | --- |
| P層（ケース 5・Windows Forms） | `WS_sample\WSClient_sample\WSClientWin_sample\` の下に受注一覧の Form（`OrdTf` を含む名前）と、規約の BaseForm（無ければ作る）。`Program.cs` の選択ダイアログ |
| B層 | `Shared\Business\OrdTfBusiness.cs`（作成済み。変えない見込み） |
| テストのクラス | `WS_sample\WSClient_sample\WSClientWin_sample.E2ETests\OrdTfScreenTests.cs`（全件の時間を見てクラスを分けてよい） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTfListCase5-winforms-tests.md` |
| 計画 | `docs/plan/test3-testfirst-OrdTfListCase5-winforms.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTfListCase5-decisions.md`（司令役が書き、判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける） |
