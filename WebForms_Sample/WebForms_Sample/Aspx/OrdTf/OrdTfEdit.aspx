<%@ Page Language="C#" MasterPageFile="~/Aspx/Common/Master/footerScreen.master" AutoEventWireup="true" ValidateRequest="false" Inherits="WebForms_Sample.Aspx.OrdTf.OrdTfEdit" Codebehind="OrdTfEdit.aspx.cs" %>
<%@ Register Assembly="OpenTouryo.CustomControl" Namespace="Touryo.Infrastructure.CustomControl" TagPrefix="cc1" %>

<asp:Content ID="cphHeaderScripts" ContentPlaceHolderID="cphHeaderScripts" Runat="Server">
    <!-- Head 部の ContentPlaceHolder -->
    <style>
        #lineList td { vertical-align: top; }
        .line-product-error, .line-unitprice-error, .line-discount-error, .line-quantity-error { display: block; font-size: 0.85em; }
    </style>
</asp:Content>

<%-- 受注詳細・登録・編集（SC-ORD-03）。サーバ コントロールの id は ClientIDMode="Static" で、画面定義の id のまま出す
     （明細の行の中は、同じ id が並ばないよう AutoID にし、CSS の class で指す）。
     接頭辞（btn・ddl・txt・gvw など）で始まる id は、フレームワークがイベントを自動結線する。入力欄・明細の行の部品には接頭辞を付けず、
     値を変える操作（顧客・商品の選択、単価・割引率・数量・送料の確定）は AutoPostBack のイベント（OnSelectedIndexChanged・OnTextChanged）で受ける。
     今の入力・読み込み時の明細・自動で入れた出荷先などは、コードビハインドの画面モデルを ViewState に持つ。
     ValidateRequest="false"：< を含む入力を要求の検証で止めずに受け取る（出力は必ずエンコードする。Web.config は変えない）。 --%>
<asp:Content ID="ContentPlaceHolder_A" ContentPlaceHolderID="ContentPlaceHolder_A" Runat="Server">
    <%-- 共通メッセージ領域：1 件 1 行、種類は行ごとの class（エラー text-danger・警告 text-warning・情報 text-info）。
         並びはエラー → 警告 → 情報。領域自身は class を持たない。行はコードビハインドが InnerHtml に出す --%>
    <div id="messageArea" ClientIDMode="Static" runat="server"></div>

    <%-- 受注情報（SC-ORD-03-I01〜I09） --%>
    <div class="row">
        <div class="form-group col-6">
            <label>受注 ID</label>
            <div><asp:Label ID="orderId" ClientIDMode="Static" runat="server"></asp:Label></div>
        </div>
    </div>
    <div class="row">
        <div class="form-group col-6">
            <asp:Label ID="CustomerIDLabel" runat="server" AssociatedControlID="CustomerID" Text="顧客＊"></asp:Label>
            <asp:DropDownList ID="CustomerID" ClientIDMode="Static" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="CustomerID_Changed"></asp:DropDownList>
            <asp:Label ID="CustomerIDError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-6">
            <asp:Label ID="EmployeeIDLabel" runat="server" AssociatedControlID="EmployeeID" Text="担当者＊"></asp:Label>
            <asp:DropDownList ID="EmployeeID" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:DropDownList>
            <asp:Label ID="EmployeeIDError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
    </div>
    <div class="row">
        <div class="form-group col-6">
            <label>顧客電話番号</label>
            <div><asp:Label ID="customerPhone" ClientIDMode="Static" runat="server"></asp:Label></div>
        </div>
        <div class="form-group col-6">
            <label>顧客住所</label>
            <div><asp:Label ID="customerAddress" ClientIDMode="Static" runat="server"></asp:Label></div>
        </div>
    </div>
    <div class="row">
        <div class="form-group col-3">
            <asp:Label ID="OrderDateLabel" runat="server" AssociatedControlID="OrderDate" Text="受注日＊"></asp:Label>
            <asp:TextBox ID="OrderDate" ClientIDMode="Static" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="OrderDateError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-3">
            <asp:Label ID="RequiredDateLabel" runat="server" AssociatedControlID="RequiredDate" Text="要求納期"></asp:Label>
            <asp:TextBox ID="RequiredDate" ClientIDMode="Static" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="RequiredDateError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-3">
            <asp:Label ID="ShipViaLabel" runat="server" AssociatedControlID="ShipVia" Text="配送業者"></asp:Label>
            <asp:DropDownList ID="ShipVia" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:DropDownList>
            <asp:Label ID="ShipViaError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-3">
            <asp:Label ID="FreightLabel" runat="server" AssociatedControlID="Freight" Text="送料"></asp:Label>
            <%-- 単一行のテキスト（abc などの不正値も入る型。type=number にしない）。確定（change）でポストバックして合計を再計算する --%>
            <asp:TextBox ID="Freight" ClientIDMode="Static" runat="server" CssClass="form-control" AutoPostBack="true" OnTextChanged="Freight_Changed" autocomplete="off"></asp:TextBox>
            <asp:Label ID="FreightError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
    </div>

    <%-- 出荷先情報（SC-ORD-03-I10〜I15） --%>
    <div class="row">
        <div class="form-group col-6">
            <asp:Label ID="ShipNameLabel" runat="server" AssociatedControlID="ShipName" Text="出荷先名称"></asp:Label>
            <asp:TextBox ID="ShipName" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="ShipNameError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-6">
            <asp:Label ID="ShipAddressLabel" runat="server" AssociatedControlID="ShipAddress" Text="出荷先住所"></asp:Label>
            <asp:TextBox ID="ShipAddress" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="ShipAddressError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
    </div>
    <div class="row">
        <div class="form-group col-3">
            <asp:Label ID="ShipCityLabel" runat="server" AssociatedControlID="ShipCity" Text="出荷先市区町村"></asp:Label>
            <asp:TextBox ID="ShipCity" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="ShipCityError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-3">
            <asp:Label ID="ShipRegionLabel" runat="server" AssociatedControlID="ShipRegion" Text="出荷先地域"></asp:Label>
            <asp:TextBox ID="ShipRegion" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="ShipRegionError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-3">
            <asp:Label ID="ShipPostalCodeLabel" runat="server" AssociatedControlID="ShipPostalCode" Text="出荷先郵便番号"></asp:Label>
            <asp:TextBox ID="ShipPostalCode" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="ShipPostalCodeError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
        <div class="form-group col-3">
            <asp:Label ID="ShipCountryLabel" runat="server" AssociatedControlID="ShipCountry" Text="出荷先国"></asp:Label>
            <asp:TextBox ID="ShipCountry" ClientIDMode="Static" runat="server" CssClass="form-control"></asp:TextBox>
            <asp:Label ID="ShipCountryError" ClientIDMode="Static" runat="server" CssClass="text-danger"></asp:Label>
        </div>
    </div>

    <%-- 明細行追加（SC-ORD-03-B01。明細表の上部。常時活性）。入力支援なので、メインボタンに含めない（規約「画面共通」） --%>
    <div class="mb-2 mt-2">
        <cc1:WebCustomButton ID="btnAddLine" ClientIDMode="Static" runat="server" Text="明細行追加" CssClass="btn btn-outline-primary" />
    </div>

    <%-- 受注明細情報（SC-ORD-03-I16〜I18）。明細入力表は GridView（見出しは thead）。今の入力は ViewState で持ち、ポストバックのたびにコードビハインドが
         モデルから描き直す。行の中の部品は、接頭辞（btn・ddl・txt など）を付けず、同じ id が並ばないよう AutoID にする --%>
    <asp:GridView ID="lineList" ClientIDMode="Static" runat="server" AutoGenerateColumns="false"
        UseAccessibleHeader="true" EnableViewState="true" AllowPaging="false" AllowSorting="false" ShowHeaderWhenEmpty="true"
        CssClass="table table-sm table-bordered" GridLines="None" BorderWidth="0"
        OnRowDataBound="LineList_RowDataBound" OnRowCommand="LineList_RowCommand">
        <Columns>
            <asp:TemplateField HeaderText="商品＊">
                <ItemTemplate>
                    <asp:DropDownList ID="lineProduct" ClientIDMode="AutoID" runat="server" CssClass="form-control line-product" AutoPostBack="true" OnSelectedIndexChanged="LineProduct_Changed"></asp:DropDownList>
                    <asp:Label ID="lineProductError" ClientIDMode="AutoID" runat="server" CssClass="line-product-error text-danger"></asp:Label>
                </ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="単価＊">
                <ItemTemplate>
                    <asp:TextBox ID="lineUnitPrice" ClientIDMode="AutoID" runat="server" CssClass="form-control line-unitprice" AutoPostBack="true" OnTextChanged="LineUnitPrice_Changed" autocomplete="off"></asp:TextBox>
                    <asp:Label ID="lineUnitPriceError" ClientIDMode="AutoID" runat="server" CssClass="line-unitprice-error text-danger"></asp:Label>
                </ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="割引率＊">
                <ItemTemplate>
                    <asp:TextBox ID="lineDiscount" ClientIDMode="AutoID" runat="server" CssClass="form-control line-discount" AutoPostBack="true" OnTextChanged="LineDiscount_Changed" autocomplete="off"></asp:TextBox>
                    <asp:Label ID="lineDiscountError" ClientIDMode="AutoID" runat="server" CssClass="line-discount-error text-danger"></asp:Label>
                </ItemTemplate>
            </asp:TemplateField>
            <asp:BoundField DataField="Price" HeaderText="価格" ItemStyle-CssClass="line-price text-end" />
            <asp:TemplateField HeaderText="数量＊">
                <ItemTemplate>
                    <asp:TextBox ID="lineQuantity" ClientIDMode="AutoID" runat="server" CssClass="form-control line-quantity" AutoPostBack="true" OnTextChanged="LineQuantity_Changed" autocomplete="off"></asp:TextBox>
                    <asp:Label ID="lineQuantityError" ClientIDMode="AutoID" runat="server" CssClass="line-quantity-error text-danger"></asp:Label>
                </ItemTemplate>
            </asp:TemplateField>
            <asp:BoundField DataField="Stock" HeaderText="在庫" ItemStyle-CssClass="line-stock text-end" />
            <asp:BoundField DataField="Amount" HeaderText="明細金額" ItemStyle-CssClass="line-amount text-end" />
            <asp:TemplateField HeaderText="操作">
                <ItemTemplate>
                    <%-- 行削除（SC-ORD-03-B02。明細表の各行。1 行のときは非活性）。ポストバックして、行を減らして描き直す --%>
                    <asp:Button ID="lineRemove" ClientIDMode="AutoID" runat="server" Text="行削除" CommandName="RemoveLine" CssClass="btn btn-sm btn-outline-danger line-remove" />
                </ItemTemplate>
            </asp:TemplateField>
        </Columns>
    </asp:GridView>
    <table class="table table-sm table-bordered w-auto">
        <tr><th>小計</th><td class="text-end"><asp:Label ID="subtotal" ClientIDMode="Static" runat="server"></asp:Label></td></tr>
        <tr><th>合計</th><td class="text-end"><asp:Label ID="total" ClientIDMode="Static" runat="server" CssClass="fw-bold"></asp:Label></td></tr>
    </table>

    <%-- キャンセル（SC-ORD-03-B04。画面下部）。遷移だけのボタンで、メインボタンに含めない。未保存の変更があるときは確認する（F-3） --%>
    <div class="mt-2">
        <%-- キャンセルは入力を捨てる送信なので、入力途中の日付でもブラウザの標準の入力検査で止めない（formnovalidate。決定 8） --%>
        <cc1:WebCustomButton ID="btnCancel" ClientIDMode="Static" runat="server" Text="キャンセル" CssClass="btn btn-secondary" formnovalidate="formnovalidate" />
    </div>
</asp:Content>

<asp:Content ID="cphFooterScripts" ContentPlaceHolderID="cphFooterScripts" Runat="Server">
    <!-- Footer 部の ContentPlaceHolder -->
    <script type="text/javascript">
        // 日付（#OrderDate・#RequiredDate）の入力途中の値（validity.badInput。ブラウザは空として送る）、または yyyy-MM-dd に合わない値（5 桁以上の年）の検査。
        // 値を反映・保存するすべての送信（保存・明細行追加・行削除のボタン、および AutoPostBack の __doPostBack）の前に行い、
        // 該当すれば送信を止めて項目の直下に形式の違反として出す（未入力として扱わない）。送信の処理（フォームの onSubmit の Fx_OnSubmit）は呼ばない。
        // 止めないときは何もせず、そのまま onSubmit が Fx_OnSubmit を呼ぶ。
        // キャンセルは入力を捨てる送信なので止めない。ただし入力途中の日付があることはサーバが知れない（空として届く）ので、
        // すべての送信の前に、該当する欄を hidden（dateBad）で送る（確認の「変更あり」の判定と、「いいえ」の後の形式の違反の表示に使う）。
        (function () {
            var MSG_DATE = '日付は yyyy/MM/dd の形式で指定してください。';
            var FIELDS = ['OrderDate', 'RequiredDate'];
            var main = document.getElementById('btnMain1');
            var form = main ? main.form : document.forms[0];
            if (!form) return;

            function scan() {
                var bad = [];
                FIELDS.forEach(function (f) {
                    var v = document.getElementById(f);
                    if (v && (!!v.validity.badInput || (v.value !== '' && !/^[0-9]{4}-[0-9]{2}-[0-9]{2}$/.test(v.value)))) bad.push(f);
                });
                return bad;
            }
            function show(bad) {
                FIELDS.forEach(function (f) {
                    var err = document.getElementById(f + 'Error');
                    if (err) err.textContent = bad.indexOf(f) >= 0 ? MSG_DATE : '';
                });
            }
            function send(bad) {
                var h = form.elements['dateBad'];
                if (!h) { h = document.createElement('input'); h.type = 'hidden'; h.name = 'dateBad'; form.appendChild(h); }
                h.value = bad.join(',');
            }

            // ボタンの click を、文書の捕捉の段階で受ける（ボタン自身の onclick・ブラウザの標準の入力検査・onSubmit〔Fx_OnSubmit〕より先に動く）
            document.addEventListener('click', function (e) {
                var t = e.target;
                var b = t && t.closest ? t.closest('#btnMain1, #btnAddLine, .line-remove, #btnCancel') : null;
                if (!b) return;
                var bad = scan();
                send(bad);
                if (b.id === 'btnCancel') return;   // 入力を捨てる送信は止めない
                show(bad);
                if (bad.length > 0) {
                    e.preventDefault();
                    e.stopImmediatePropagation();
                }
            }, true);

            // AutoPostBack（顧客・商品の選択、送料・単価・割引率・数量の確定）は __doPostBack を通る
            var orig = window.__doPostBack;
            if (typeof orig === 'function') {
                window.__doPostBack = function (target, argument) {
                    var bad = scan();
                    send(bad);
                    if (String(target).indexOf('btnCancel') < 0) {
                        show(bad);
                        if (bad.length > 0) return;
                    }
                    return orig.apply(this, arguments);
                };
            }
        })();
    </script>
</asp:Content>
