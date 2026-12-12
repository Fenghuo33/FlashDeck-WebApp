<%@ Page Title="Forum - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="Forum.aspx.cs" Inherits="FlashDeck.Forum" %>
<%@ Import Namespace="FlashDeck" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <%-- newspaper type: a blackletter masthead and a classic headline face --%>
    <link href="https://fonts.googleapis.com/css2?family=UnifrakturMaguntia&family=Playfair+Display:ital,wght@0,700;0,900;1,400;1,700&display=swap" rel="stylesheet" />
    <link href="Content/community.css?v=3" rel="stylesheet" />
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Label ID="lblError" runat="server" CssClass="cm-alert" EnableViewState="false" />
    <asp:Label ID="lblMessage" runat="server" CssClass="cm-toast" EnableViewState="false" />

    <%-- the whole forum is printed as one newspaper page --%>
    <div class="np-sheet">
        <header class="np-mast">
            <div class="np-ears">
                <span>Vol. I &middot; No. <asp:Literal ID="litIssue" runat="server" /></span>
                <span><asp:Literal ID="litDate" runat="server" /></span>
                <span>Free to read &middot; members may write</span>
            </div>
            <h1 class="np-title">The Common Room</h1>
            <p class="np-motto">Questions, corrections &amp; good ideas about the decks in the <a href="Community.aspx">community library</a></p>

            <div class="np-strip">
                <asp:Panel ID="pnlSearch" runat="server" CssClass="np-search" DefaultButton="btnSearch">
                    <label for="<%= txtSearch.ClientID %>">Search the archive</label>
                    <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" placeholder="a word, a title or a deck" />
                    <asp:Button ID="btnSearch" runat="server" Text="Go" OnClick="btnSearch_Click" CausesValidation="false" />
                </asp:Panel>
            </div>
        </header>

        <nav class="np-sections" aria-label="Sort discussions">
            <asp:Literal ID="litTabs" runat="server" />
            <asp:HyperLink ID="hlHidden" runat="server" CssClass="np-admin" Visible="false" />
        </nav>
        <div class="np-resultline" role="status"><asp:Literal ID="litResult" runat="server" /></div>

        <div class="np-layout">
            <%-- ===== the stories ===== --%>
            <div>
                <div class="np-stories">
                    <asp:Repeater ID="rptThreads" runat="server">
                        <ItemTemplate>
                            <article class='<%# StoryCss(Container.ItemIndex, Eval("IsHidden"), Eval("Replies")) %>' style='<%# CommunityTools.DeckStyle(Eval("CoverColour"), Eval("DeckId")) %>'>
                                <a class="np-kicker" href='<%# "DeckDetails.aspx?deckId=" + Eval("DeckId") %>'><%# Server.HtmlEncode(Eval("DeckTitle").ToString()) %></a>
                                <h2><a href='<%# "Thread.aspx?threadId=" + Eval("ThreadId") %>'><%# Server.HtmlEncode(Eval("Title").ToString()) %></a></h2>
                                <p class="np-byline">
                                    <%# CommunityTools.Avatar(Eval("Username"), Eval("ProfilePic"), "cm-av--sm") %>
                                    <span>By <b><%# Server.HtmlEncode(Eval("Username").ToString()) %></b> &middot; <%# CommunityTools.TimeAgo(Eval("CreatedAt")) %></span>
                                    <%# Convert.ToBoolean(Eval("IsHidden")) ? "<span class=\"cm-badge cm-badge--hidden\">Hidden</span>" : "" %>
                                </p>
                                <p class="np-excerpt"><%# CommunityTools.Excerpt(Eval("Body"), Container.ItemIndex == 0 ? 360 : 170) %></p>
                                <p class="np-foot">
                                    <%# ReplyNote(Eval("Replies"), Eval("LastActivity")) %>
                                    <a class="np-more" href='<%# "Thread.aspx?threadId=" + Eval("ThreadId") %>'>Read &amp; reply &rarr;</a>
                                </p>
                            </article>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>

                <asp:Panel ID="pnlNone" runat="server" CssClass="np-empty" Visible="false">
                    <strong>Stop the presses</strong>
                    <asp:Literal ID="litNone" runat="server" />
                </asp:Panel>
                <div class="np-more-row"><asp:HyperLink ID="hlMore" runat="server" CssClass="np-older" Text="Older discussions &rarr;" /></div>
            </div>

            <%-- ===== side column ===== --%>
            <aside class="np-side" aria-label="Write and catch up">
                <asp:Panel ID="pnlCompose" runat="server" CssClass="np-letter">
                    <h2>Have your say</h2>
                    <p class="np-letter-sub">Spotted a mistake in a deck, or have an idea? Write it here.</p>
                    <asp:Panel ID="pnlComposeBody" runat="server" DefaultButton="btnPost" data-shortcut-scope="1">
                        <div class="cm-field">
                            <label for="<%= ddlDeck.ClientID %>">About the deck</label>
                            <asp:DropDownList ID="ddlDeck" runat="server" />
                            <asp:RequiredFieldValidator ID="rfvDeck" runat="server" ControlToValidate="ddlDeck" InitialValue="" ValidationGroup="thread"
                                Display="Dynamic" CssClass="field-error" ErrorMessage="Pick the deck you want to talk about." />
                        </div>
                        <div class="cm-field">
                            <label for="<%= txtTitle.ClientID %>">Headline</label>
                            <asp:TextBox ID="txtTitle" runat="server" MaxLength="150" data-max="150" placeholder="Could we add integration by parts?" />
                            <asp:RequiredFieldValidator ID="rfvTitle" runat="server" ControlToValidate="txtTitle" ValidationGroup="thread"
                                Display="Dynamic" CssClass="field-error" ErrorMessage="Give the discussion a headline." />
                            <asp:RegularExpressionValidator ID="revTitle" runat="server" ControlToValidate="txtTitle" ValidationGroup="thread"
                                ValidationExpression="^[\s\S]{5,150}$" Display="Dynamic" CssClass="field-error" ErrorMessage="The headline needs 5 to 150 characters." />
                        </div>
                        <div class="cm-field">
                            <label for="<%= txtBody.ClientID %>">Your letter</label>
                            <asp:TextBox ID="txtBody" runat="server" TextMode="MultiLine" Rows="6" data-max="2000" data-grow="1" CssClass="np-lined"
                                placeholder="Dear everyone, card 3 says..." />
                            <asp:RequiredFieldValidator ID="rfvBody" runat="server" ControlToValidate="txtBody" ValidationGroup="thread"
                                Display="Dynamic" CssClass="field-error" ErrorMessage="Write a few words first." />
                            <asp:RegularExpressionValidator ID="revBody" runat="server" ControlToValidate="txtBody" ValidationGroup="thread"
                                ValidationExpression="^[\s\S]{10,2000}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Write between 10 and 2000 characters." />
                        </div>
                        <asp:Button ID="btnPost" runat="server" Text="Send to print" CssClass="np-send" OnClick="btnPost_Click" ValidationGroup="thread" data-primary="1" />
                        <p class="np-letter-sub" style="margin-top: 8px;"><span class="cm-kbd">Ctrl</span> + <span class="cm-kbd">Enter</span> also sends</p>
                    </asp:Panel>
                </asp:Panel>

                <asp:Panel ID="pnlLoginToPost" runat="server" CssClass="np-letter" Visible="false">
                    <h2>Have your say</h2>
                    <p class="np-letter-sub">Anyone can read The Common Room. Log in to start a discussion or reply.</p>
                    <a class="np-send" href="Login.aspx">Log in to write</a>
                </asp:Panel>

                <asp:Panel ID="pnlWaiting" runat="server" CssClass="np-box">
                    <h2>Awaiting a reply</h2>
                    <ol class="np-waiting">
                        <asp:Repeater ID="rptWaiting" runat="server">
                            <ItemTemplate>
                                <li><a href='<%# "Thread.aspx?threadId=" + Eval("ThreadId") %>'><%# Server.HtmlEncode(Eval("Title").ToString()) %></a>
                                    <small><%# Server.HtmlEncode(Eval("DeckTitle").ToString()) %> &middot; <%# CommunityTools.TimeAgo(Eval("CreatedAt")) %></small></li>
                            </ItemTemplate>
                        </asp:Repeater>
                    </ol>
                    <p class="np-letter-sub" style="margin: 8px 0 0;">Know the answer? You could make someone's day.</p>
                </asp:Panel>
            </aside>
        </div>
    </div>

    <script src="Scripts/community.js"></script>
</asp:Content>
