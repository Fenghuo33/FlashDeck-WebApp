<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="SharedView.aspx.cs" Inherits="FlashDeck.SharedView" Title="Shared deck - FlashDeck" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Label ID="lblError" runat="server" CssClass="error" Visible="false" />

    <asp:Panel ID="pnlUnavailable" runat="server" Visible="false">
        <h1>Shared deck</h1>
        <p class="notice">This shared link is not available. It may have been cancelled or typed incorrectly.</p>
        <nav class="form-actions">
            <a href="<%= ResolveUrl("~/Community.aspx") %>">Browse the community</a>
        </nav>
    </asp:Panel>

    <asp:Panel ID="pnlDeck" runat="server" Visible="false">
        <asp:Panel ID="pnlSaved" runat="server" Visible="false">
            <p>
                <asp:Label runat="server" CssClass="success" Text="Saved. A private copy is now in My decks." />
                <a href="<%= ResolveUrl("~/MyDecks.aspx") %>">Go to My decks</a>
            </p>
        </asp:Panel>

        <article>
            <header>
                <h1><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h1>
                <asp:PlaceHolder ID="phDescription" runat="server">
                    <p><asp:Literal ID="litDescription" runat="server" Mode="Encode" /></p>
                </asp:PlaceHolder>
                <asp:PlaceHolder ID="phTags" runat="server">
                    <p class="muted">Tags: <asp:Literal ID="litTags" runat="server" Mode="Encode" /></p>
                </asp:PlaceHolder>
                <p class="muted">Shared by <asp:Literal ID="litOwner" runat="server" Mode="Encode" /></p>
                <p class="muted"><asp:Label ID="lblCardCount" runat="server" /></p>
            </header>

            <nav class="form-actions">
                <asp:HyperLink ID="hlStudy" runat="server" CssClass="btn" Text="Study this deck" />
            </nav>

            <section>
                <asp:Panel ID="pnlOwner" runat="server">
                    <p class="notice">This is your own deck. <a href="<%= ResolveUrl("~/MyDecks.aspx") %>">Go to My decks</a></p>
                </asp:Panel>

                <asp:Panel ID="pnlGuest" runat="server">
                    <p class="notice">
                        Log in or register to save a copy of this deck to your own collection.
                        <a href="<%= ResolveUrl("~/Login.aspx") %>?returnUrl=<%= HttpUtility.UrlEncode(Request.RawUrl) %>">Log in</a>
                        <a href="<%= ResolveUrl("~/Register.aspx") %>">Register</a>
                    </p>
                </asp:Panel>

                <asp:Panel ID="pnlSave" runat="server">
                    <div class="form-actions">
                        <asp:Button ID="btnSave" runat="server" Text="Save to my collection" CssClass="btn btn-secondary" OnClick="btnSave_Click" />
                    </div>
                </asp:Panel>
            </section>

            <section>
                <h2>Cards</h2>
                <asp:Panel ID="pnlNoCards" runat="server">
                    <p class="notice">This deck has no cards yet.</p>
                </asp:Panel>
                <asp:GridView ID="gvCards" runat="server" CssClass="grid" AutoGenerateColumns="false" EnableViewState="false">
                    <Columns>
                        <asp:BoundField DataField="Question" HeaderText="Question" HtmlEncode="true" />
                        <asp:BoundField DataField="Answer" HeaderText="Answer" HtmlEncode="true" />
                    </Columns>
                </asp:GridView>
            </section>
        </article>
    </asp:Panel>

</asp:Content>
