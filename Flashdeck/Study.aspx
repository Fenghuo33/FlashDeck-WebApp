<%@ Page Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Study.aspx.cs" Inherits="FlashDeck.Study" Title="Study - FlashDeck" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Label ID="lblError" runat="server" CssClass="error" Visible="false" />

    <%-- Shown when the deck id is bad, the deck does not exist, or the viewer is not allowed in --%>
    <asp:Panel ID="pnlMessage" runat="server" Visible="false">
        <h1>Study</h1>
        <p class="notice"><asp:Literal ID="litMessage" runat="server" Mode="Encode" /></p>
        <nav class="form-actions">
            <a href="<%= ResolveUrl("~/MyDecks.aspx") %>">Go to My decks</a>
            <a href="<%= ResolveUrl("~/Community.aspx") %>">Browse the community</a>
        </nav>
    </asp:Panel>

    <asp:Panel ID="pnlStudy" runat="server" Visible="false">
        <h1><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h1>

        <asp:Panel ID="pnlNoCards" runat="server" Visible="false">
            <p class="notice">This deck has no cards yet, so there is nothing to study.</p>
        </asp:Panel>

        <section id="secCard" runat="server" aria-label="Flashcard">
            <p class="muted"><asp:Label ID="lblCounter" runat="server" /></p>

            <div id="boxQuestion" runat="server" class="studybox"><asp:Literal ID="litQuestion" runat="server" Mode="Encode" /></div>
            <div id="boxAnswer" runat="server" class="studybox answer"><asp:Literal ID="litAnswer" runat="server" Mode="Encode" /></div>

            <div class="form-actions">
                <asp:Button ID="btnPrev" runat="server" Text="Previous" CssClass="btn btn-secondary" OnClick="btnPrev_Click" />
                <button type="button" class="btn" onclick="flipCard();">Flip</button>
                <asp:Button ID="btnNext" runat="server" Text="Next" CssClass="btn btn-secondary" OnClick="btnNext_Click" />
            </div>

            <label><asp:CheckBox ID="chkAnswerFirst" runat="server" AutoPostBack="true" OnCheckedChanged="chkAnswerFirst_CheckedChanged" /> Show answer first</label>

            <script>
                function flipCard() {
                    var question = document.getElementById('<%= boxQuestion.ClientID %>');
                    var answer = document.getElementById('<%= boxAnswer.ClientID %>');
                    question.hidden = !question.hidden;
                    answer.hidden = !answer.hidden;
                }
            </script>
        </section>

        <nav class="form-actions">
            <asp:HyperLink ID="hlMyDecks" runat="server" NavigateUrl="~/MyDecks.aspx" Text="Back to My decks" Visible="false" />
            <asp:HyperLink ID="hlCommunity" runat="server" NavigateUrl="~/Community.aspx" Text="Back to Community" Visible="false" />
            <asp:HyperLink ID="hlShared" runat="server" Text="Back to shared deck" Visible="false" />
        </nav>
    </asp:Panel>

</asp:Content>
