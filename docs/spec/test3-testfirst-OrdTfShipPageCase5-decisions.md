# ケース 5 の出荷ダイアログからの戻りで、保持したページが無くなる道の E2E を足す（OrdTfShipPageCase5）の決定のレポート

対象：[対象の仕様](./test3-testfirst-OrdTfShipPageCase5.md)。ケース 5（`WSClientWin_sample`）だけ。段 1（テスト仕様）→ 段 2（`OrdTfShipScreenTests`・`OrdTfShipSaveTests`・`OrdTfShipCancelTests`・`OrdTfShipCloseTests` に、出荷ダイアログからの戻りで保持したページが無くなる道の E2E を足す）を回す。
足したテストが最初から通れば、壊す確かめで落ちることを示して段 2 の承認とする。作りが合っていなかったときだけ段 3・4。ケース 1〜3 は直さない。B層は変えない。
仕様：NorthwindDbSampleSpec@384b3d2（ブランチ proxy/ord-management）。規約：[cmn-framework.md](./cmn-framework.md)「画面共通」・「WindowsForms」。
判断は[代行の取り決め](../plan/cmn-testfirst-proxy.md)で受ける（OpenTouryoProject/OpenTouryoCodingAgentAssets#22 の 43 回目）。代行が決めたことは「決めた者：代行」と書く。

## 触れる単位（QUALITY.md 1 節）

| 単位 | リスク | 人が必ず見る箇所 |
| --- | --- | --- |
| テストの補助（`WSClientWin_sample.E2ETests`。UIA の E2E。出荷の 4 クラスに足すテストと、足すなら補助） | 低 | 原則として見ない。ただし既存の補助（`OrdTfShipTestBase`・`OrdTfTestBase`・`Ui`・`ClientApp`・`CountingProxy`）の振る舞いと、既存の `SW50`・`SW54` を変えないこと |
| P層の画面（ケース 5 の受注一覧 `OrdTfList`・受注詳細 `OrdTfDetail`・出荷ダイアログ `OrdTfShip`。作りが合っていなかったときだけ直す） | 中 | 一覧の状態の保持（DEC-ORD-51・52・28・111・113）、エラーの表示（`ERR-NOTFOUND`）、完了の知らせ（DEC-ORD-91・DEC-CMN-17・20） |
| B層の業務ロジック（`Shared\Business\OrdTfBusiness.cs`） | **高** | 変えない（範囲外） |
| すべての画面に効く共通の部分（設定 `app.config` など） | 中〜高 | 範囲外（変えない） |

期待値の変更：**無い見込み**（足すだけ）。既存のケースの Assert を外す・緩めるなら、理由をテスト仕様に書き、コミットに `Expectation-Change:`（理由に OpenTouryoProject/OpenTouryoCodingAgentAssets#22）と、突き合わせ役 `opentouryo-expectation-reviewer` の `Reviewed-with:` を付ける。

テストのデータ：Northwind2 の始めの値は 受注 830・明細 2155・顧客 91・商品 77・在庫の合計 3119・未出荷 21（受注 ID の最大は 11077。進むので比べない）。2026-12-20 16:38 に `scripts/db-counts.ps1` で確かめた（コンテナ `localservicesondocker-sqlserver-1` は Up 2 days・再起動の方針 `no`。作者の指示で変えない）。

この回の決まり（作者の方針）：画面の作りは、仕様・規約・性能・保守で決める。**E2E で読めるかを、作りを選ぶ理由にしない。** 読めない所は目で見る確認に回す。決定の依頼の推奨の理由にも「E2E で読めるか」を使わない（実装役・レビュー役への指示にも入れた）。

## 前の回から引き継ぐこと（[OrdTfShipNotFoundKept の決定のレポート](./test3-testfirst-OrdTfShipNotFoundKept-decisions.md)・[OrdTfShipCase5 の決定のレポート](./test3-testfirst-OrdTfShipCase5-decisions.md)ほか）

- この回の範囲は、40 回目の (d) と 41 回目の (b)（ケース 5 の、出荷ダイアログからの戻りで保持したページが無くなる道）。作者が決めた。
- 期待の根拠は DEC-ORD-111（ERR-NOTFOUND で保持したページが無くなっていたら最終ページを表示し、保持しているページ番号も最終ページ）・DEC-ORD-113（確定・取消・閉じるの成功の後の再検索でも同じ）・DEC-ORD-91（成功の後の詳細の再読み込みの ERR-NOTFOUND ではエラーと完了の 2 行）。DEC-ORD-112（違反と受注が無いことの先後は定めない）も読ませる。保持しているページ番号は「前へ」・詳細からの「復帰」で確かめる（40・41 回目の Web と同じ）。道の選び方は 39 回目の DEC-ORD-106 の線。
- 成功の後の道では、操作の間にテストが作ったほかの受注を消してページを無くす（41 回目の O-1 と同じ考え方）。仕掛け（中継 `CountingProxy` の `HoldMs` など）と意図した道を通っていることの確かめ方は段 1 で決めさせる。
- 42 回目の後に直したもの（push 済み。f42ab9a）：実装役の定義に「範囲の取り決めを変える必要が出たら、変える前に報告で上げる」、レビュー役の定義に「判定を返す前に、自分の組み立てが残した待機の MSBuild のノードも止める」、司令役の手順に「一時ファイルは scratchpad の中だけ・標準入力を待つコマンドを書かない」。
- 段 1 に「期待 → それを落とす壊し方」の対応と、壊す確かめの流しの分け方・長さの見積もりを書かせる（`opentouryo-test-e2e-desktop` と、`opentouryo-test-e2e-web` の `references/break-checks.md` を読ませる）。デスクトップの E2E は 1 ケースが長いので、1 回 2 分ほどの分け方は Web より細かくなる見込み。
- テストのデータの件数は `scripts/db-counts.ps1` で取る（実装役・レビュー役にも渡す）。
- 全件の流しは最後のレビュー役の 1 回だけ。重ねて起動させない。外の E2E が動いていたら終わるまで待つ。起動の前の確かめは流しと別のコマンドで行う。
- コンテナの再起動の方針：`no` のまま（作者の指示）。止まっていたら `docker start localservicesondocker-sqlserver-1` で起こし、件数を確かめる。`Start-Services.ps1`・`Reboot-Services.ps1` は使わない。
- Windows Forms の E2E はデスクトップの操作で揺れる。流す前後を人に知らせる。RDP の窓は出したまま（最小化・切断しない）。ShellExperienceHost のハンドルは `opentouryo-test-e2e-desktop` のとおりに扱う（着手のとき 646）。
- 既知の揺れ（ケース 5。38 回目）：SW-25・SW-05・SW-61（どれも「投げた入力がダイアログに届かない」形。1 回目に落ち、流し直しで合格）。

## 仕様の決定

（段 1 の後に書く）

## 時間（司令役の記録）

時刻は司令役が取ったもの。取れなかった区間は「記録なし」。

| 段 | 開始 → 終了 | 内訳 |
| --- | --- | --- |
| 着手の確かめ | 12-20 記録なし（16:38:20 より前）→ 16:45 | 手順・取り決め・対象の仕様・観点・42 回目と 38 回目の決定のレポートを読む → コンテナ Up 2 days・restart=no（変えない。作者の指示）→ 件数は始めの値どおり（16:38:37）→ テストのプロセス（iisexpress・testhost・vstest・dotnet・node・msbuild・aspnet_compiler・WSClientWin・WSServer）・外の E2E：無し。物理メモリの空き約 8.3 GB。ShellExperienceHost のハンドル 646。仕様のクローンは proxy/ord-management の 384b3d2（変更無し）。verify は 33bd1fe（この回の範囲・観点。未 push）→ 決定のレポートを作った |
