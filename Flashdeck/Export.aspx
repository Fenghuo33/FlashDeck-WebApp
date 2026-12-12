<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Export.aspx.cs" Inherits="FlashDeck.Export" Title="Export deck - FlashDeck" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Export deck</h1>

    <asp:Label ID="lblError" runat="server" CssClass="error" Visible="false" />

    <nav class="form-actions">
        <asp:HyperLink ID="hlShare" runat="server" Text="Back to Share" />
        <asp:HyperLink ID="hlMyDecks" runat="server" NavigateUrl="~/MyDecks.aspx" Text="Back to My decks" />
    </nav>

</asp:Content>
