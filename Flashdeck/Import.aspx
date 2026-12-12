<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Import.aspx.cs" Inherits="FlashDeck.Import" Title="Import - FlashDeck" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Import cards</h1>

    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />

    <%-- No view state, so the summary is gone on the next postback --%>
    <asp:Panel ID="pnlDone" runat="server" Visible="false" EnableViewState="false">
        <p class="success"><asp:Literal ID="litDone" runat="server" Mode="Encode" /></p>
        <asp:Panel ID="pnlSkipped" runat="server" Visible="false" CssClass="muted">
            <asp:Literal ID="litSkipped" runat="server" Mode="Encode" />
        </asp:Panel>
        <asp:Panel ID="pnlReset" runat="server" Visible="false" CssClass="notice">This deck was Approved. It is Private again and has to be approved again.</asp:Panel>
        <asp:Panel ID="pnlShortened" runat="server" Visible="false" CssClass="notice">Some deck details were too long and were shortened.</asp:Panel>
        <nav class="form-actions">
            <asp:HyperLink ID="hlStudy" runat="server" Text="Study this deck" />
            <asp:HyperLink ID="hlEdit" runat="server" Text="Edit cards" />
            <a href="<%= ResolveUrl("~/MyDecks.aspx") %>">My decks</a>
        </nav>
    </asp:Panel>

    <label for="<%= ddlTarget.ClientID %>">Add the cards to</label>
    <asp:DropDownList ID="ddlTarget" runat="server">
        <asp:ListItem Value="0" Text="Create a new deck from this file" Selected="True" />
    </asp:DropDownList>
    <p class="notice">Importing into an Approved deck sets it back to Private, so it has to be approved again.</p>

    <label for="<%= fuImport.ClientID %>">File to import</label>
    <asp:FileUpload ID="fuImport" runat="server" accept=".json,application/json" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="fuImport" Display="Dynamic" CssClass="field-error" ErrorMessage="Choose a file to import." />
    <asp:CustomValidator runat="server" ControlToValidate="fuImport" Display="Dynamic" CssClass="field-error" ClientValidationFunction="checkJsonName" OnServerValidate="cvFile_ServerValidate" ErrorMessage="Only .json files exported from FlashDeck can be imported." />

    <div class="form-actions">
        <asp:Button ID="btnImport" runat="server" Text="Import" CssClass="btn" OnClick="btnImport_Click" />
        <a class="btn btn-secondary" href="<%= ResolveUrl("~/MyDecks.aspx") %>">Back to My decks</a>
    </div>

    <script>
        function checkJsonName(source, args) {
            args.IsValid = /\.json$/i.test(args.Value);
        }
    </script>

</asp:Content>
