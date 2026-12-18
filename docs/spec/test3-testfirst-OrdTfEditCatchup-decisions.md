# ケース 1〜3 に DEC-ORD-106・107・109・DEC-CMN-20 のテストを足す（OrdTfEditCatchup）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfEditCatchup.md)。ケース 1（`MVC_Sample`）→ ケース 3（`WebForms_Sample`）→ ケース 2（`MVC_Sample_Core`）の順に、ケースごとに、ケース 5 の 35〜38 回目で決めた決定（DEC-ORD-106・107・109、DEC-CMN-20）のテストを足す。
段 1（テスト仕様）→ 段 2（テスト。最初から通るなら、壊す確かめで意図した期待の行で落ちることを示して承認）→ 作りが合っていなかったときだけ段 3・4。ケース 5 は直さない。B層は変えない見込み。
仕様：NorthwindDbSampleSpec@1b9cfe8（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「MVC」・「Web Forms」。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 39 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| P層の画面（3 ケースの受注登録・編集 `OrdTfEdit`・受注詳細 `OrdTfDetail`・出荷ダイアログ `OrdTfShip` の E2E を足す。画面は作りが合っていなかったときだけ直す） | 中 | 入力の検証（`VAL-*`。送料の空）、エラーの表示（`ERR-*`。出荷済・ERR-NOTFOUND）、状態を変える要求の CSRF 対策（作りを直すなら） |
| テストの補助（各ケースの `*.E2ETests`。Playwright の E2E） | 低 | 原則として見ない |
| B層の業務ロジック（`Shared\Business\OrdTfBusiness.cs`） | **高** | 変えない見込み（変えたら、B層のテストから足し、net10.0 → net48 の順に全件流す） |
| すべての画面に効く共通の部分（`_Layout.cshtml`・マスタ ページ・共通の JS・CSS・設定） | 中〜高 | 範囲外（変えない） |

期待値の変更：**無い見込み**（足す・強めるだけ。DEC-ORD-107 の既存のケースは期待を足す）。既存のケースの Assert を外す・緩めるなら、理由をテスト仕様に書き、コミットに `Expectation-Change:`（理由に OpenTouryoProject/OpenTouryoCodingAgentAssets#22）と、突き合わせ役 `opentouryo-expectation-reviewer` の `Reviewed-with:` を付ける。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（受注 ID の最大は 11077。進むので比べない）。2026-12-19 03:20 に `scripts/db-counts.ps1` で確かめた（コンテナ `localservicesondocker-sqlserver-1` は Up 34 時間・再起動の方針 `no`）。

## 前の回から引き継ぐこと（[OrdTfShipCase5 の決定のレポート](./test3-testfirst-OrdTfShipCase5-decisions.md)ほか）

- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。件数は上の始めの値。
- 全件の流しを重ねて起動させない。外の E2E と外のリポジトリの組み立てが動いていたら終わるまで待つ（手順の決まり文句を実装役・レビュー役に渡す）。
- 全件の流しは、1 ケースにつき最後のレビュー役の 1 回だけ（手順の「全件を流す回数」の表と箇条、「テストだけを直す回」を実装役・レビュー役に渡す）。
- コンテナの再起動の方針：`no` のまま（作者の指示）。止まっていたら `docker start localservicesondocker-sqlserver-1` で起こし、件数を確かめる。`Start-Services.ps1`・`Reboot-Services.ps1` は使わない。コンテナ・Northwind2 が無いときは人に上げる。
- この回の E2E は Web（Playwright）。ほかの E2E（外のリポジトリを含む）と重ねて流さない。揺れは、流しごとに、外の作業・デスクトップの操作との重なりとあわせて書く。
- DEC-CMN-20（受注詳細の再読み込みで前の操作の知らせを消す。NorthwindDbSampleSpec@1b9cfe8）が、ケース 1〜3 に当たるかを確かめる（38 回目の決定 2）。DEC-CMN-18・19（Windows Forms の窓・表のセル）は、Web に当たるかを確かめるだけ（当たるなら決定に上げる）。
- 38 回目の後に直したもの（push 済み）：手順の段 2 と実装役の定義に「テストの補助（窓・要素の探し方）を変えたら、変えた補助で読む先が正しいことを、Red の段で既存の画面を使って確かめる」。スキル `opentouryo-test-e2e-desktop`・`opentouryo-layer-p-winforms-*` に子画面・行のボタン列の知見（この回は Web なので直接は使わない）。
- 既知の揺れ（Web）：34 回目（OrdTfFlakyFix）で A（帳票の要求の記録の競合）・B（編集の保存の時間切れ）を直し、3 ケースの全件で揺れ 0。今は既知の揺れは無い。

## 仕様の決定

（段 1 の後に書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-19 03:20:24 → 03:22 | 手順・取り決め・対象の仕様・観点・38 回目の決定のレポートを読む → コンテナ Up 34 時間・restart=no（変えない。作者の指示）→ 件数は始めの値どおり → **`aspnet_state` が Stopped だった（StartMode は Manual）。司令役が `Start-Service` で起こした（Running・42424 で待ち受け）** → テストのプロセス（iisexpress・testhost・vstest・dotnet・node・msbuild）・外の E2E：無し。物理メモリの空き約 8.2 GB。仕様のクローンは proxy/ord-management の 1b9cfe8（origin と一致）。verify は 7e75bb5（この回の範囲・観点。未 push）→ 決定のレポートを書き始め、コミット・push（7e75bb5 と一緒に） |
