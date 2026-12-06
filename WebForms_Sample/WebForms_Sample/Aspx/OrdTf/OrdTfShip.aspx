<%@ Page Language="C#" MasterPageFile="~/Aspx/Common/Master/footerScreen.master" AutoEventWireup="true" ValidateRequest="false" Inherits="WebForms_Sample.Aspx.OrdTf.OrdTfShip" Codebehind="OrdTfShip.aspx.cs" %>
<%@ Register Assembly="OpenTouryo.CustomControl" Namespace="Touryo.Infrastructure.CustomControl" TagPrefix="cc1" %>

<asp:Content ID="cphHeaderScripts" ContentPlaceHolderID="cphHeaderScripts" Runat="Server">
    <!-- Head 部の ContentPlaceHolder -->
</asp:Content>

<%-- 出荷ステータス更新（SC-ORD-04）。受注一覧・受注詳細から ShowModalScreen の子画面（別のウィンドウ）として開く。
     サーバ コントロールの id は ClientIDMode="Static" で、画面定義の id のまま出す。
     ValidateRequest="false"：送料に < を含む入力が来ても要求の検証で止めずに受け取る（B層が形式の違反にする）。出力は必ずエンコードする（Web.config は変えない）。
     フッタ部のメインボタン 5 つはマスタにある（btnMain1 出荷確定／出荷情報を更新・btnMain2 出荷取消。残りは非活性）。
     閉じる（btnShipClose。B03）は、メインボタンに含めずコンテンツの末尾に置く（規約「画面共通」）。 --%>
<asp:Content ID="ContentPlaceHolder_A" ContentPlaceHolderID="ContentPlaceHolder_A" Runat="Server">
    <h5>出荷ステータス更新</h5>

    <%-- 共通メッセージ領域：子画面に留まったときのエラー。1 件 1 行、エラーは text-danger。領域自身は class を持たない。
         行はコードビハインドが InnerHtml に出す。項目単位の違反は項目の直下に出し、ここには出さない（DEC-CMN-05） --%>
    <div id="messageArea" ClientIDMode="Static" runat="server"></div>

    <%-- 表示項目（SC-ORD-04-I01〜I04） --%>
    <table class="table table-sm table-bordered">
        <tr><th>受注 ID</th><td><asp:Label ID="shipOrderId" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>現在の状況</th><td><asp:Label ID="shipStatus" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>顧客名</th><td><asp:Label ID="shipCustomerName" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>要求納期</th><td><asp:Label ID="shipRequiredDate" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
    </table>

    <%-- 入力項目（SC-ORD-04-I05〜I07）。必須の表示名の末尾は「＊」。出荷日は日付の入力（type="date"。値は yyyy-MM-dd）。
         送料は type="number" にしない（不正値を入れて違反を確かめるため） --%>
    <div class="row">
        <div class="form-group col-4">
            <asp:Label ID="shipShippedDateLabel" runat="server" AssociatedControlID="shipShippedDate" Text="出荷日＊"></asp:Label>
            <asp:TextBox ID="shipShippedDate" ClientIDMode="Static" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="shipShippedDateError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-4">
            <asp:Label ID="shipShipViaLabel" runat="server" AssociatedControlID="shipShipVia" Text="配送業者＊"></asp:Label>
            <asp:DropDownList ID="shipShipVia" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:DropDownList>
            <asp:Label ID="shipShipViaError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-4">
            <asp:Label ID="shipFreightLabel" runat="server" AssociatedControlID="shipFreight" Text="送料"></asp:Label>
            <asp:TextBox ID="shipFreight" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="shipFreightError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
    </div>

    <%-- 在庫引落の内訳（SC-ORD-04-I08。未出荷のときだけ）。見出しは thead（コードビハインドで指定）。在庫が足りない行は強調する（table-danger） --%>
    <asp:GridView ID="shipStockList" ClientIDMode="Static" runat="server" AutoGenerateColumns="false"
        UseAccessibleHeader="true" EnableViewState="true" AllowPaging="false" AllowSorting="false" ShowHeaderWhenEmpty="true"
        CssClass="table table-sm table-bordered" GridLines="None" BorderWidth="0">
        <Columns>
            <asp:BoundField DataField="ProductName" HeaderText="商品名" ItemStyle-CssClass="ship-product" />
            <asp:BoundField DataField="Quantity" HeaderText="数量" ItemStyle-CssClass="ship-qty" />
            <asp:BoundField DataField="Stock" HeaderText="現在庫数" ItemStyle-CssClass="ship-stock" />
        </Columns>
    </asp:GridView>

    <%-- 閉じる（B03）。メインボタンではない（フッタ部の外）。常時活性。入力途中の日付があっても、ブラウザの標準の入力検査で止めない（formnovalidate。決定 1） --%>
    <div class="mt-2">
        <cc1:WebCustomButton ID="btnShipClose" ClientIDMode="Static" runat="server" Text="閉じる" CssClass="btn btn-secondary" formnovalidate="formnovalidate" />
    </div>
</asp:Content>

<asp:Content ID="cphFooterScripts" ContentPlaceHolderID="cphFooterScripts" Runat="Server">
    <!-- Footer 部の ContentPlaceHolder -->
    <script type="text/javascript">
        // 出荷日（#shipShippedDate）の入力途中の値（validity.badInput。ブラウザは空として送る）、または yyyy-MM-dd に合わない値（5 桁以上の年）の検査。
        // 確定（btnMain1）・取消（btnMain2）の click を、文書の捕捉の段階で受ける（ボタン自身・ブラウザの標準の入力検査・onSubmit〔Fx_OnSubmit〕より先に動く）。
        //  ・確定：該当すれば送信を止めて項目の直下に形式の違反を出す（未入力として扱わない）。送信の処理（Fx_OnSubmit）は呼ばない
        //    （呼ぶと送信済みの印と処理中ダイアログが残る）。
        //  ・取消：止めない（決定 1）。入力途中の日付があることは、サーバが知れない（空として届く）ので、hidden（dateBad）で送る
        //    （確認の「いいえ」の後に、項目の直下へ形式の違反を出すため。決定 5）。
        // 閉じる（btnShipClose）は止めない。
        (function () {
            var MSG_DATE = '日付は yyyy/MM/dd の形式で指定してください。';
            var main = document.getElementById('btnMain1');
            var form = main ? main.form : document.forms[0];
            if (!form) return;

            function isBad() {
                var v = document.getElementById('shipShippedDate');
                return !!(v && (!!v.validity.badInput || (v.value !== '' && !/^[0-9]{4}-[0-9]{2}-[0-9]{2}$/.test(v.value))));
            }
            function send(bad) {
                var h = form.elements['dateBad'];
                if (!h) { h = document.createElement('input'); h.type = 'hidden'; h.name = 'dateBad'; form.appendChild(h); }
                h.value = bad ? 'shipShippedDate' : '';
            }

            document.addEventListener('click', function (e) {
                var t = e.target;
                var b = t && t.closest ? t.closest('#btnMain1, #btnMain2') : null;
                if (!b) return;
                var bad = isBad();
                send(bad);
                if (b.id !== 'btnMain1') return;   // 取消は止めない
                var err = document.getElementById('shipShippedDateError');
                if (err) err.textContent = bad ? MSG_DATE : '';
                if (bad) {
                    e.preventDefault();
                    e.stopImmediatePropagation();
                }
            }, true);
        })();
    </script>
</asp:Content>
