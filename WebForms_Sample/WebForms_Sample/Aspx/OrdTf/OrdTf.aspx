<%@ Page Language="C#" MasterPageFile="~/Aspx/Common/Master/footerScreen.master" AutoEventWireup="true" Inherits="WebForms_Sample.Aspx.OrdTf.OrdTf" Codebehind="OrdTf.aspx.cs" %>
<%@ Register Assembly="OpenTouryo.CustomControl" Namespace="Touryo.Infrastructure.CustomControl" TagPrefix="cc1" %>

<asp:Content ID="cphHeaderScripts" ContentPlaceHolderID="cphHeaderScripts" Runat="Server">
    <!-- Head 部の ContentPlaceHolder -->
</asp:Content>

<%-- コンテンツ部（SC-ORD-01）。サーバ コントロールの id は ClientIDMode="Static" で、画面定義の id のまま出す。
     接頭辞（btn・ddl・txt・gvw など）で始まる id は、フレームワークがイベントを自動結線する。
     入力欄・一覧には接頭辞を付けない（変更・行のイベントは使わない）。ページ移動の 4 つのボタンだけ btn を付ける。 --%>
<asp:Content ID="ContentPlaceHolder_A" ContentPlaceHolderID="ContentPlaceHolder_A" Runat="Server">
    <%-- 共通メッセージ領域：同時に当たるメッセージをすべて出す。1 件 1 行、種類は行ごとの class
         （エラー text-danger・情報 text-info）。並びはエラー → 情報。領域自身は class を持たない。
         行はコードビハインドが InnerHtml に出す（RenderMessages） --%>
    <div id="messageArea" ClientIDMode="Static" runat="server"></div>

    <%-- 見えない送信元（画面の script が click する）。接頭辞 btn でフレームワークが Click を自動結線する（UOC_btnSortGo_Click・UOC_btnPageGo_Click）。
         見出しの並べ替え（EV-ORD-105）とページ番号の Enter（DEC-CMN-08）の送信元。フォームの onSubmit（二重送信の防止）を通る。
         btnPageGo は #pageNo の直前・直後をページ移動のボタンにするため、ページ移動の並びの外に置く --%>
    <asp:HiddenField ID="sortKey" ClientIDMode="Static" runat="server" />
    <cc1:WebCustomButton ID="btnSortGo" ClientIDMode="Static" runat="server" Text="" style="display:none" TabIndex="-1" />
    <cc1:WebCustomButton ID="btnPageGo" ClientIDMode="Static" runat="server" Text="" style="display:none" TabIndex="-1" />

    <%-- 受注 ID の選択（EV-ORD-106）の送信元。一覧の受注 ID のリンクの script が、受注 ID を openId に入れて btnOpenGo を押す
         （見えない送信元。UOC_btnOpenGo_Click が詳細の URL を返す＝Redirect。フォームの onSubmit〔二重送信の防止〕を通る） --%>
    <asp:HiddenField ID="openId" ClientIDMode="Static" runat="server" />
    <cc1:WebCustomButton ID="btnOpenGo" ClientIDMode="Static" runat="server" Text="" style="display:none" TabIndex="-1" />

    <%-- 新規登録（SC-ORD-01-B03。一覧の上部。常時活性）。遷移だけのボタンで、メインボタンに含めない（規約「画面共通」）。
         選ぶと、保持された一覧状態（最後に実行した検索の条件。DEC-ORD-86）のまま、受注登録（mode=new）の URL へ遷移する（EV-ORD-107） --%>
    <div class="mb-2">
        <cc1:WebCustomButton ID="btnNew" ClientIDMode="Static" runat="server" Text="新規登録" CssClass="btn btn-primary btn-sm" />
    </div>

    <%-- 検索条件の領域（SC-ORD-01-I01〜I05 と、入力支援の条件クリア B02。検索結果は含まない） --%>
    <div id="searchArea">
    <div class="row">
        <div class="form-group col-6">
            <label for="CustomerID">顧客</label>
            <asp:DropDownList ID="CustomerID" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:DropDownList>
        </div>
        <div class="form-group col-6">
            <label for="EmployeeID">担当者</label>
            <asp:DropDownList ID="EmployeeID" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:DropDownList>
        </div>
    </div>
    <div class="row">
        <div class="form-group col-4">
            <label for="OrderDateFrom">受注日（開始）</label>
            <asp:TextBox ID="OrderDateFrom" ClientIDMode="Static" runat="server" CssClass="form-control" placeholder="yyyy/MM/dd"></asp:TextBox>
            <asp:Label ID="OrderDateFromError" ClientIDMode="Static" runat="server" CssClass="text-danger" Text=""></asp:Label>
        </div>
        <div class="form-group col-4">
            <label for="OrderDateTo">受注日（終了）</label>
            <asp:TextBox ID="OrderDateTo" ClientIDMode="Static" runat="server" CssClass="form-control" placeholder="yyyy/MM/dd"></asp:TextBox>
            <asp:Label ID="OrderDateToError" ClientIDMode="Static" runat="server" CssClass="text-danger" Text=""></asp:Label>
        </div>
        <div class="form-group col-4">
            <label for="ShippedStatus">出荷状況</label>
            <asp:DropDownList ID="ShippedStatus" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:DropDownList>
        </div>
    </div>
    <%-- 条件クリア（SC-ORD-01-B02。入力支援のボタンなので、メインボタン〔フッタの 5 つ〕に含めず、検索条件の領域に置く。規約「画面共通」。
         EV-ORD-103：条件・並べ替え・ページを初期に戻して条件なしで検索し直す。接頭辞 btn でフレームワークが Click を自動結線する〔UOC_btnClear_Click〕） --%>
    <div class="mb-2">
        <cc1:WebCustomButton ID="btnClear" ClientIDMode="Static" runat="server" Text="条件クリア" CssClass="btn btn-outline-secondary btn-sm" />
    </div>
    </div>

    <%-- 検索結果（SC-ORD-01-I06〜I08） --%>
    <div>
        <asp:Label ID="totalCount" ClientIDMode="Static" runat="server" Text=""></asp:Label>
    </div>
    <%-- 一覧は GridView。見出しは thead、データ行は tbody に出す（コードビハインドで HeaderRow.TableSection を指定）。
         0 件のとき行を出さない（EmptyData を指定しない）が、見出しは出す（ShowHeaderWhenEmpty。0 件でも見出しの並べ替えを選べる。DEC-ORD-17）。
         並べ替え可の 7 列の見出しには、コードビハインドが見出しのリンク（#sort + 列のキー）を差し込む（EnableViewState=false で毎回バインドし直すので、
         見出しのイベントは GridView のイベントを使わず、リンクの script が見えない送信元 btnSortGo を押す）。組み込みのページングは使わず、毎回バインドし直す。 --%>
    <asp:GridView ID="orderList" ClientIDMode="Static" runat="server" AutoGenerateColumns="false"
        UseAccessibleHeader="true" EnableViewState="false" AllowPaging="false" AllowSorting="false" ShowHeaderWhenEmpty="true"
        CssClass="table table-sm table-bordered" GridLines="None" BorderWidth="0">
        <Columns>
            <asp:BoundField DataField="OrderID" HeaderText="受注 ID" />
            <asp:BoundField DataField="CustomerName" HeaderText="顧客名" />
            <asp:BoundField DataField="EmployeeName" HeaderText="担当者名" />
            <asp:BoundField DataField="OrderDate" HeaderText="受注日" />
            <asp:BoundField DataField="RequiredDate" HeaderText="要求納期" />
            <asp:BoundField DataField="ShippedDate" HeaderText="出荷日" />
            <asp:BoundField DataField="ShipperName" HeaderText="配送業者" />
            <asp:BoundField DataField="TotalAmount" HeaderText="合計金額" />
            <asp:BoundField DataField="Status" HeaderText="状況" />
            <%-- 操作（SC-ORD-01-I06 の 10 列目。並べ替えない）。各行のセルに、コードビハインドが出荷更新のボタン（button.btn-ship）を入れる --%>
            <asp:BoundField DataField="Op" HeaderText="操作" />
        </Columns>
    </asp:GridView>

    <%-- ページ移動（SC-ORD-01-B05。先頭・前・［ページ番号 #pageNo］・次・末尾。ボタンは該当方向にページが存在するときだけ活性。
         #pageNo は今のページ番号を出し、1 ページ以下でも活性。接頭辞を付けない（変更のイベントは使わない）。Enter は画面の script が処理する） --%>
    <div>
        <asp:Label ID="pageInfo" ClientIDMode="Static" runat="server" Text=""></asp:Label>
        <cc1:WebCustomButton ID="btnPageFirst" ClientIDMode="Static" runat="server" Text="先頭" CssClass="btn btn-outline-primary btn-sm" />
        <cc1:WebCustomButton ID="btnPagePrev" ClientIDMode="Static" runat="server" Text="前へ" CssClass="btn btn-outline-primary btn-sm" />
        <asp:TextBox ID="pageNo" ClientIDMode="Static" runat="server" CssClass="form-control form-control-sm d-inline-block" Width="5em" autocomplete="off"></asp:TextBox>
        <cc1:WebCustomButton ID="btnPageNext" ClientIDMode="Static" runat="server" Text="次へ" CssClass="btn btn-outline-primary btn-sm" />
        <cc1:WebCustomButton ID="btnPageLast" ClientIDMode="Static" runat="server" Text="末尾" CssClass="btn btn-outline-primary btn-sm" />
    </div>
</asp:Content>

<asp:Content ID="cphFooterScripts" ContentPlaceHolderID="cphFooterScripts" Runat="Server">
    <!-- Footer 部の ContentPlaceHolder -->
    <script type="text/javascript">
        // 受注 ID のリンク：選んだ受注 ID を入れて、見えない送信元 btnOpenGo を押す（フォームの onSubmit〔Fx_OnSubmit〕を通る）。
        function OrdTfOpen(id) {
            document.getElementById('openId').value = id;
            document.getElementById('btnOpenGo').click();
            return false;
        }

        // 見出しのリンク：並べ替える列のキーを入れて、見えない送信元 btnSortGo を押す（フォームの onSubmit〔Fx_OnSubmit〕を通る）。
        function OrdTfSort(key) {
            document.getElementById('sortKey').value = key;
            document.getElementById('btnSortGo').click();
            return false;
        }

        // ページ番号の入力欄（#pageNo）で Enter：整数なら送信元 btnPageGo を押してページ移動する。
        // マスタページのフォームは defaultbutton="btnMain1" なので、何もしないと Enter は検索ボタンを押す。そこで既定の動作を止める。
        // 空・整数でない値は移らず、今のページ番号に戻す（メッセージは出さない。DEC-CMN-08）。
        // 送信を止めるときは、送信の処理 Fx_OnSubmit（フォームの onSubmit）を呼ばない（送信済みの印と処理中ダイアログを残さない）。
        (function () {
            var box = document.getElementById('pageNo');
            var go = document.getElementById('btnPageGo');
            if (!box || !go) return;
            box.addEventListener('keydown', function (e) {
                if (e.key !== 'Enter' && e.keyCode !== 13) return;
                e.preventDefault();
                if (!/^-?[0-9]+$/.test(box.value)) {
                    box.value = box.getAttribute('data-current');
                    return;
                }
                go.click();
            });
        })();
    </script>
</asp:Content>
