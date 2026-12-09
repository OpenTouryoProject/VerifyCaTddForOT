# 受注一覧（OrdTf）
[共通の決まり](./cmn-testfirst.md)に従い、受注一覧画面の次の範囲を、テスト先行で作る。

## 作る範囲（仕様の ID）
- 画面：`SC-ORD-01`（`I01`〜`I08`、`B01`、`B05`）
- イベント：`EV-ORD-101`（ページ読み込み。選択肢の構築を含む）・`EV-ORD-102`（受注の検索）・`EV-ORD-104`（一覧のページ切替）・
  `EV-ORD-105`（一覧の並べ替え。**画面（P層）と画面の E2E はケース2（MVC_Sample_Core）だけに作る**。ケース1・ケース3 には作らない。
  並べ替えられる列は `LLD/UI_ElementsAndEventList/Orders.md` の `SC-ORD-01-I06` の列の表の「並べ替え」が「可」の列。B層は `Shared\` を共用するので、
  `OrdTfBusiness` の並べ替えの対応と B層のテストは、ケース2 で足す〔`docs/plan/cmn-testfirst.md`「B層を共用する構成」〕）
- あわせて読む：`LLD/EventSpec/Orders.md` の「共通の処理」（受注検索クエリ・状況の判定・選択肢の構築）、`LLD/TableSchema/Orders.md` の業務ルール、
  `LLD/Decisions/Common.md`・`LLD/Decisions/Orders.md`

範囲外（作らない）：`EV-ORD-103`（条件クリア）・詳細への遷移・新規登録・出荷更新（`EV-ORD-106`〜`108`）、
他の画面から戻ったときの一覧状態の復元（画面遷移 F-2。詳細の画面が無いため）。範囲外の項目・ボタンは置かない。
`EV-ORD-106`・`107` と F-2 の復元は、[受注詳細（OrdTfDetail）](./test3-testfirst-OrdTfDetail.md)で作る（OpenTouryoProject/OpenTouryoCodingAgentAssets#22）。
`EV-ORD-108` は、[出荷ステータス更新ダイアログ（OrdTfShip）](./test3-testfirst-OrdTfShip.md)で作る（#22 の 3 回目）。

## 名前（固定）
ProgramID は **`OrdTf`**（テスト先行。トランザクション2 の `Ord` と衝突させない）。

| 対象 | 名前 |
| --- | --- |
| 業務コードクラス | `OrdTfBusiness`（`MyFcBaseLogic` を継承。D層は、1 つの表への CRUD〔一覧の条件検索を除く〕は D層自動生成ツールで生成した Dao〔`DaoOrders` など。[OrdTfGenDao](./test3-testfirst-OrdTfGenDao.md)〕、ほか〔一覧の検索・登録・選択肢・結ぶ読み取り・ロック付きの読み取り・在庫の増減〕は CmnDao） |
| B層のルート メソッド | `MethodName` = `OrdTfInit`（選択肢）・`OrdTfSearch`（検索。ページは `PageNo`） |
| 引数クラス・戻り値クラス | `OrdTfParameterValue`・`OrdTfReturnValue` |
| テストのプロジェクト・クラス | `<Webプロジェクト名>.Tests`・`OrdTfBusinessTests`、`<Webプロジェクト名>.E2ETests`・`OrdTfScreenTests`（B層を共用する構成では、`OrdTfBusinessTests` は `Shared\WSServer_sample.Tests\`） |
| テスト仕様 | `docs/spec/test3-testfirst-OrdTf-<フレームワーク>-tests.md`（例 `…-OrdTf-mvc-core-tests.md`） |
| 計画 | `docs/plan/test3-testfirst-OrdTf-<フレームワーク>.md` |
| 決定のレポート | `docs/spec/test3-testfirst-OrdTf-<フレームワーク>-decisions.md`（司令役が書き、人の判断を対話で聞いて書き込む） |
