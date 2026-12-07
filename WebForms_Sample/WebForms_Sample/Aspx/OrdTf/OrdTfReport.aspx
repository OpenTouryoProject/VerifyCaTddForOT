<%@ Page Language="C#" MasterPageFile="~/Aspx/Common/Master/footerScreen.master" AutoEventWireup="true" Inherits="WebForms_Sample.Aspx.OrdTf.OrdTfReport" Codebehind="OrdTfReport.aspx.cs" %>
<%@ Register Assembly="OpenTouryo.CustomControl" Namespace="Touryo.Infrastructure.CustomControl" TagPrefix="cc1" %>

<asp:Content ID="cphHeaderScripts" ContentPlaceHolderID="cphHeaderScripts" Runat="Server">
    <%-- 印刷の対象から除く（EV-ORD-503 手順 1・DEC-ORD-64・97）。マスタ ページ・共通の CSS は変えず、この画面の中に置く --%>
    <style>
        @media print {
            #reportType, #reportTypeLabel, #btnPrint, #btnBack, .page-header, .nav-side-menu, #footer-buttons { display: none !important; }
        }
    </style>
</asp:Content>

<%-- 受注帳票プレビュー（SC-ORD-05）。サーバ コントロールの id は ClientIDMode="Static" で、画面定義の id のまま出す。
     帳票は GET だけ・入力なし。種別の切替は script（クライアントだけ。DB を読み直さない＝EV-ORD-502）、印刷は window.print()（EV-ORD-503）。
     フッタのメインボタン 5 つはマスタの既定のまま（すべて非活性）。印刷（btnPrint）・戻る（btnBack）はメインボタンに含めず、画面上部に置く（規約「画面共通」）。
     btn で始まる id のサーバ コントロールはフレームワークが型を確かめる（HtmlButton は不可）ので、btnPrint・btnBack はサーバ コントロールにしない。 --%>
<asp:Content ID="ContentPlaceHolder_A" ContentPlaceHolderID="ContentPlaceHolder_A" Runat="Server">
    <%-- 共通メッセージ領域（正常な表示では空。一覧・詳細と同じ形：1 件 1 行・領域自身は class を持たない） --%>
    <div id="messageArea" ClientIDMode="Static" runat="server"></div>

    <%-- 帳票種別（I01。表示名は必須の「＊」付き＝DEC-ORD-97）・印刷（B01）・戻る（B02）。画面上部。印刷時は非表示 --%>
    <div class="mb-3">
        <label id="reportTypeLabel" for="reportType">帳票種別＊</label>
        <select id="reportType" class="form-select d-inline-block w-auto">
            <option value="delivery"<%= this.IsInvoice ? "" : " selected=\"selected\"" %>>納品書</option>
            <option value="invoice"<%= this.IsInvoice ? " selected=\"selected\"" : "" %>>請求書</option>
        </select>
        <button type="button" id="btnPrint" class="btn btn-primary" onclick="window.print();">印刷</button>
        <a id="btnBack" class="btn btn-secondary" href="<%= this.BackHref %>">戻る</a>
    </div>

    <%-- 帳票（印刷の対象）。DB から来る文字列は、コードビハインドが HtmlEncode を通して入れる --%>
    <div id="reportBody">
        <h2><asp:Label ID="reportTitle" ClientIDMode="Static" runat="server"></asp:Label></h2>
        <table class="table table-sm table-borderless w-auto">
            <tr><th>発行日</th><td><asp:Label ID="issueDate" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr><th>受注 ID</th><td><asp:Label ID="orderId" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr><th>宛先</th><td><asp:Label ID="shipTo" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr><th>受注日</th><td><asp:Label ID="orderDate" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr id="rowShippedDate" class="<%= this.IsInvoice ? "d-none" : "" %>"><th>出荷日</th><td><asp:Label ID="shippedDate" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr id="rowShipper" class="<%= this.IsInvoice ? "d-none" : "" %>"><th>配送業者</th><td><asp:Label ID="shipperName" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr><th>担当者名</th><td><asp:Label ID="employeeName" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr id="rowDueDate" class="<%= this.IsInvoice ? "" : "d-none" %>"><th>支払期限</th><td><asp:Label ID="dueDate" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        </table>

        <%-- 明細（SC-ORD-05-I10）。一覧は GridView。見出しは thead（コードビハインドで HeaderRow.TableSection を指定）。明細が無くても見出しは出す --%>
        <asp:GridView ID="reportLines" ClientIDMode="Static" runat="server" AutoGenerateColumns="false"
            UseAccessibleHeader="true" EnableViewState="true" AllowPaging="false" AllowSorting="false" ShowHeaderWhenEmpty="true"
            CssClass="table table-sm table-bordered" GridLines="None" BorderWidth="0">
            <Columns>
                <asp:BoundField DataField="ProductName" HeaderText="商品名" />
                <asp:BoundField DataField="UnitPrice" HeaderText="単価" />
                <asp:BoundField DataField="Discount" HeaderText="割引率" />
                <asp:BoundField DataField="Price" HeaderText="価格" />
                <asp:BoundField DataField="Quantity" HeaderText="数量" />
                <asp:BoundField DataField="Amount" HeaderText="明細金額" />
            </Columns>
        </asp:GridView>
        <table class="table table-sm table-bordered w-auto">
            <tr><th>小計</th><td class="text-end"><asp:Label ID="subtotal" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr><th>送料</th><td class="text-end"><asp:Label ID="freight" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
            <tr><th>合計</th><td class="text-end"><asp:Label ID="total" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        </table>
    </div>
</asp:Content>

<asp:Content ID="cphFooterScripts" ContentPlaceHolderID="cphFooterScripts" Runat="Server">
    <%-- 帳票種別の切替（EV-ORD-502）。サーバへ要求を出さず、タイトルと出荷日・配送業者・支払期限の表示だけを切り替える（EV-ORD-501 手順 7 と同じ規則） --%>
    <script type="text/javascript">
        (function () {
            'use strict';
            var select = document.getElementById('reportType');
            if (!select) { return; }
            function toggle(id, show) {
                var row = document.getElementById(id);
                if (row) { row.classList.toggle('d-none', !show); }
            }
            function apply() {
                var invoice = select.value === 'invoice';
                document.getElementById('reportTitle').textContent = select.options[select.selectedIndex].text;
                toggle('rowShippedDate', !invoice);   // 納品書のみ
                toggle('rowShipper', !invoice);       // 納品書のみ
                toggle('rowDueDate', invoice);        // 請求書のみ
            }
            select.addEventListener('change', apply);
            // ブラウザが選択を復元したとき（戻る・再読み込み）も、選択に表示を合わせる
            window.addEventListener('pageshow', apply);
            apply();
        })();
    </script>
</asp:Content>
