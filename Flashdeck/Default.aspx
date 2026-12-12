<%@ Page Title="FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="Default.aspx.cs" Inherits="FlashDeck._Default" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />

    <%-- Visitors who are not logged in --%>
    <asp:Panel ID="pnlGuest" runat="server">
        <h1>Better questions. Brighter minds.</h1>
        <p>FlashDeck is a place to make flashcard decks, study them, and share them with other students.</p>
        <p class="muted"><asp:Label ID="lblCommunityCount" runat="server" /></p>
        <div class="form-actions">
            <a class="btn" href="Register.aspx">Create an account</a>
            <a class="btn btn-secondary" href="Login.aspx">Log in</a>
            <a class="btn btn-secondary" href="Community.aspx">Browse community decks</a>
        </div>

        <h2>How it works</h2>
        <ol>
            <li>Make a deck and add your questions and answers.</li>
            <li>Study it: read the question, flip the card, check yourself.</li>
            <li>Share it with a link, or submit it to the community library.</li>
        </ol>
    </asp:Panel>

    <%-- Logged-in users --%>
    <asp:Panel ID="pnlUser" runat="server">
        <h1>Welcome back, <asp:Label ID="lblName" runat="server" /></h1>
        <p class="muted"><asp:Label ID="lblSummary" runat="server" /></p>

        <asp:Panel ID="pnlAdmin" runat="server" Visible="false">
            <p class="notice"><asp:Label ID="lblPending" runat="server" /> <a href="Admin.aspx">Review them</a></p>
        </asp:Panel>

        <div class="form-actions">
            <a class="btn" href="MyDecks.aspx">My decks</a>
            <a class="btn btn-secondary" href="Community.aspx">Community</a>
            <a class="btn btn-secondary" href="Import.aspx">Import a deck</a>
        </div>

        <h2>Your recent decks</h2>
        <asp:GridView ID="gvRecent" runat="server" AutoGenerateColumns="false" CssClass="grid" GridLines="None"
            EmptyDataText="You have no decks yet. Open My decks to create your first one.">
            <Columns>
                <asp:BoundField DataField="Title" HeaderText="Title" />
                <asp:BoundField DataField="Tags" HeaderText="Tags" />
                <asp:BoundField DataField="Status" HeaderText="Status" />
                <asp:TemplateField>
                    <ItemTemplate>
                        <a href='<%# "Study.aspx?deckId=" + Eval("DeckId") %>'>Study</a>
                        &nbsp;|&nbsp;
                        <a href='<%# "ManageCards.aspx?deckId=" + Eval("DeckId") %>'>Edit cards</a>
                    </ItemTemplate>
                </asp:TemplateField>
            </Columns>
        </asp:GridView>
    </asp:Panel>
</asp:Content>
