<%@ Page Language="C#" MasterPageFile="~/Aspx/Common/Master/footerScreen.master" AutoEventWireup="true" Inherits="WebForms_Sample.Aspx.OrdTf.OrdTfDetail" Codebehind="OrdTfDetail.aspx.cs" %>
<%@ Register Assembly="OpenTouryo.CustomControl" Namespace="Touryo.Infrastructure.CustomControl" TagPrefix="cc1" %>

<asp:Content ID="cphHeaderScripts" ContentPlaceHolderID="cphHeaderScripts" Runat="Server">
    <!-- Head 部の ContentPlaceHolder -->
</asp:Content>

<%-- 受注詳細・照会（SC-ORD-02）。サーバ コントロールの id は ClientIDMode="Static" で、画面定義の id のまま出す。
     照会モードなので入力欄は置かない（ラベルと表だけ）。削除はマスタ上のメインボタン btnMain1 から確認ダイアログ（YES/NO）を経て行う。
     編集（btnEdit。画面上部）・一覧へ戻る（btnBack。画面下部）は遷移だけのボタンで、メインボタンに含めない（規約「画面共通」）。 --%>
<asp:Content ID="ContentPlaceHolder_A" ContentPlaceHolderID="ContentPlaceHolder_A" Runat="Server">
    <%-- 共通メッセージ領域：1 件 1 行、種類は行ごとの class（エラー text-danger・警告 text-warning・情報 text-info）。並びはエラー → 警告 → 情報。
         領域自身は class を持たない。行はコードビハインドが InnerHtml に出す --%>
    <div id="messageArea" ClientIDMode="Static" runat="server"></div>

    <%-- 編集（B01。画面上部。出荷済は非活性＝ORD-T4）。押すとポストバックし、出荷日を読み直して判定する（EV-ORD-202）。
         接頭辞 btn の id は、フレームワークが型を確かめる（HtmlButton は不可＝ControlTypeError）ので WebCustomButton にする --%>
    <div class="mb-2">
        <cc1:WebCustomButton ID="btnEdit" ClientIDMode="Static" runat="server" Text="編集" CssClass="btn btn-primary" />
        <%-- 出荷更新（SC-ORD-02-B03。画面上部。常時活性）。押すとクリックの中で出荷ステータス更新の子画面（SC-ORD-04）を開く（コードビハインドが
             OnClientClick に起動の script を入れる。script が false を返すので送信しない）。遷移だけのボタンで、メインボタンに含めない --%>
        <cc1:WebCustomButton ID="btnShip" ClientIDMode="Static" runat="server" Text="出荷更新" CssClass="btn btn-primary" />
        <%-- 納品書（B04）・請求書（B05）（EV-ORD-204。画面上部。常時活性）。受注 ID と帳票種別を渡して帳票（SC-ORD-05）へ遷移するだけの GET のリンク。
             詳細は受注を読み直さない（検証なし。受注が無ければ遷移先の帳票が ERR-NOTFOUND を扱う＝EV-ORD-501）。遷移だけのボタンで、メインボタンに含めない（規約「画面共通」） --%>
        <a id="btnDelivery" class="btn btn-primary" href="OrdTfReport.aspx?id=<%= this.ReportOrderId %>&amp;type=delivery">納品書</a>
        <a id="btnInvoice" class="btn btn-primary" href="OrdTfReport.aspx?id=<%= this.ReportOrderId %>&amp;type=invoice">請求書</a>
    </div>

    <%-- 受注情報（SC-ORD-02-I01〜I10） --%>
    <table class="table table-sm table-bordered">
        <tr><th>受注 ID</th><td><asp:Label ID="orderId" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>状況</th><td><asp:Label ID="status" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>顧客名</th><td><asp:Label ID="customerName" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>顧客電話番号</th><td><asp:Label ID="customerPhone" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>顧客住所</th><td colspan="3"><asp:Label ID="customerAddress" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>担当者名</th><td><asp:Label ID="employeeName" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>配送業者</th><td><asp:Label ID="shipperName" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>受注日</th><td><asp:Label ID="orderDate" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>要求納期</th><td><asp:Label ID="requiredDate" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>出荷日</th><td><asp:Label ID="shippedDate" ClientIDMode="Static" runat="server"></asp:Label></td><td colspan="2"></td></tr>
    </table>

    <%-- 出荷先情報（SC-ORD-02-I11〜I16） --%>
    <table class="table table-sm table-bordered">
        <tr><th>出荷先名称</th><td><asp:Label ID="shipName" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>出荷先住所</th><td><asp:Label ID="shipAddress" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>出荷先市区町村</th><td><asp:Label ID="shipCity" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>出荷先地域</th><td><asp:Label ID="shipRegion" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>出荷先郵便番号</th><td><asp:Label ID="shipPostalCode" ClientIDMode="Static" runat="server"></asp:Label></td>
            <th>出荷先国</th><td><asp:Label ID="shipCountry" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
    </table>

    <%-- 受注明細情報（SC-ORD-02-I17〜I20）。一覧は GridView。見出しは thead（コードビハインドで HeaderRow.TableSection を指定）。
         削除の確認（1 回目のポストバックは DB を読まない）をまたぐので、ViewState で持ち越す（毎回バインドし直さない）。
         明細が無い受注でも見出しは出す（ShowHeaderWhenEmpty） --%>
    <asp:GridView ID="detailList" ClientIDMode="Static" runat="server" AutoGenerateColumns="false"
        UseAccessibleHeader="true" EnableViewState="true" AllowPaging="false" AllowSorting="false" ShowHeaderWhenEmpty="true"
        CssClass="table table-sm table-bordered" GridLines="None" BorderWidth="0">
        <Columns>
            <asp:BoundField DataField="ProductName" HeaderText="商品名" />
            <asp:BoundField DataField="UnitPrice" HeaderText="単価" />
            <asp:BoundField DataField="Discount" HeaderText="割引率" />
            <asp:BoundField DataField="Price" HeaderText="価格" />
            <asp:BoundField DataField="Quantity" HeaderText="数量" />
            <asp:BoundField DataField="Stock" HeaderText="在庫" />
            <asp:BoundField DataField="Amount" HeaderText="明細金額" />
        </Columns>
    </asp:GridView>
    <table class="table table-sm table-bordered w-auto">
        <tr><th>小計</th><td class="text-end"><asp:Label ID="subtotal" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>送料</th><td class="text-end"><asp:Label ID="freight" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>合計</th><td class="text-end"><asp:Label ID="total" ClientIDMode="Static" runat="server" CssClass="fw-bold"></asp:Label></td></tr>
    </table>

    <%-- 一覧へ戻る（B06。画面下部。保持された一覧状態を復元する＝EV-ORD-206。状態を変えない遷移なので GET のリンク。決定のレポート 決定 2） --%>
    <div class="mt-2">
        <a id="btnBack" class="btn btn-secondary" href="OrdTf.aspx?back=1">一覧へ戻る</a>
    </div>
</asp:Content>

<asp:Content ID="cphFooterScripts" ContentPlaceHolderID="cphFooterScripts" Runat="Server">
    <!-- Footer 部の ContentPlaceHolder -->
</asp:Content>
