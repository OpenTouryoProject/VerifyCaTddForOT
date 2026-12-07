<%@ Page Language="C#" MasterPageFile="~/Aspx/Common/Master/footerScreen.master" AutoEventWireup="true" Inherits="WebForms_Sample.Aspx.OrdTf.OrdTfReport" Codebehind="OrdTfReport.aspx.cs" %>
<%@ Register Assembly="OpenTouryo.CustomControl" Namespace="Touryo.Infrastructure.CustomControl" TagPrefix="cc1" %>

<asp:Content ID="cphHeaderScripts" ContentPlaceHolderID="cphHeaderScripts" Runat="Server">
    <!-- Head 部の ContentPlaceHolder -->
</asp:Content>

<%-- 受注帳票プレビュー（SC-ORD-05）。OrdTfReportCase13 段 2：開ける最小の土台（要素なし）。段 4 で作る。 --%>
<asp:Content ID="ContentPlaceHolder_A" ContentPlaceHolderID="ContentPlaceHolder_A" Runat="Server">
</asp:Content>

<asp:Content ID="cphFooterScripts" ContentPlaceHolderID="cphFooterScripts" Runat="Server">
</asp:Content>
