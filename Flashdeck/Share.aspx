<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Share.aspx.cs" Inherits="FlashDeck.Share" Title="Share deck - FlashDeck" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Label ID="lblError" runat="server" CssClass="error" Visible="false" />

    <asp:Panel ID="pnlShare" runat="server" Visible="false">
        <h1>Share: <asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h1>

        <asp:Label ID="lblSuccess" runat="server" CssClass="success" Visible="false" />

        <p>A share link lets anyone who has it view this deck and study its cards, even without an account. It works whatever the status of the deck. Only you can create, replace or cancel the link, and a cancelled or replaced link stops working at once.</p>

        <asp:Panel ID="pnlNoLink" runat="server">
            <p class="notice">Sharing is off for this deck. Nobody can open it with a link right now.</p>
            <div class="form-actions">
                <asp:Button ID="btnCreate" runat="server" Text="Create share link" CssClass="btn" OnClick="btnCreate_Click" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlActive" runat="server">
            <label for="<%= txtLink.ClientID %>">Share link</label>
            <asp:TextBox ID="txtLink" runat="server" ReadOnly="true" />
            <div class="form-actions">
                <button type="button" class="btn btn-secondary" onclick="copyLink(this);">Copy link</button>
                <asp:Button ID="btnRegenerate" runat="server" Text="Generate new link" CssClass="btn btn-secondary" OnClientClick="return confirm('Generate a new link? The old link will stop working.');" OnClick="btnRegenerate_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancel sharing" CssClass="btn btn-danger" OnClientClick="return confirm('Cancel sharing? The current link will stop working.');" OnClick="btnCancel_Click" />
            </div>

            <script>
                function copyLink(button) {
                    var box = document.getElementById('<%= txtLink.ClientID %>');

                    function done() {
                        button.textContent = 'Copied';
                        setTimeout(function () { button.textContent = 'Copy link'; }, 1500);
                    }

                    function selectAndCopy() {
                        box.select();
                        document.execCommand('copy');
                        done();
                    }

                    if (navigator.clipboard && navigator.clipboard.writeText) {
                        navigator.clipboard.writeText(box.value).then(done, selectAndCopy);
                    } else {
                        selectAndCopy();
                    }
                }
            </script>
        </asp:Panel>

        <asp:Panel ID="pnlCancelled" runat="server">
            <hr />
            <p class="muted"><asp:Label ID="lblCancelled" runat="server" /></p>
            <div class="form-actions">
                <asp:Button ID="btnRemoveCancelled" runat="server" Text="Remove cancelled links" CssClass="btn btn-secondary" OnClientClick="return confirm('Permanently remove the cancelled links? This cannot be undone.');" OnClick="btnRemoveCancelled_Click" />
            </div>
        </asp:Panel>

        <nav class="form-actions">
            <asp:HyperLink ID="hlMyDecks" runat="server" NavigateUrl="~/MyDecks.aspx" Text="Back to My decks" />
            <asp:HyperLink ID="hlStudy" runat="server" Text="Study this deck" />
            <asp:HyperLink ID="hlExport" runat="server" Text="Download deck as a file" />
        </nav>
    </asp:Panel>

</asp:Content>
