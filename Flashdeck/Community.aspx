<%@ Page Title="Community library - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="Community.aspx.cs" Inherits="FlashDeck.Community" %>
<%@ Import Namespace="FlashDeck" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="Content/community.css?v=3" rel="stylesheet" />
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">
    <svg class="cm-sprite" aria-hidden="true" focusable="false">
        <symbol id="cm-i-up" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M12 19V5m0 0-6 6m6-6 6 6" /></symbol>
        <symbol id="cm-i-chat" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round"><path d="M4 5h16v11H9l-5 4z" /></symbol>
        <symbol id="cm-i-copy" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round"><rect x="8" y="8" width="12" height="12" rx="2" /><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2" /></symbol>
        <symbol id="cm-i-clock" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round"><circle cx="12" cy="12" r="8" /><path d="M12 8v4l3 2" /></symbol>
    </svg>

    <asp:Label ID="lblError" runat="server" CssClass="cm-alert" EnableViewState="false" />
    <asp:Label ID="lblMessage" runat="server" CssClass="cm-toast" EnableViewState="false" />

    <section class="cm-hero" aria-labelledby="cmHeroTitle">
        <div>
            <p class="cm-eyebrow"><asp:Literal ID="litHeroStats" runat="server" /></p>
            <h1 id="cmHeroTitle">The community <em>library</em></h1>
            <p class="cm-hero-lead">Decks written by other students and checked by our admins. Upvote the good ones, talk about them, and save a copy to study yourself.</p>
            <asp:Panel ID="pnlSearch" runat="server" CssClass="cm-hero-search" DefaultButton="btnSearch">
                <label class="cm-sr" for="<%= txtSearch.ClientID %>">Search the library</label>
                <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" placeholder="Search decks, topics or authors" />
                <asp:Button ID="btnSearch" runat="server" Text="Search" OnClick="btnSearch_Click" CausesValidation="false" />
            </asp:Panel>
        </div>
        <nav class="cm-shelf" aria-label="Most upvoted decks">
            <asp:Repeater ID="rptShelf" runat="server">
                <ItemTemplate><a class="cm-spine" href='<%# "DeckDetails.aspx?deckId=" + Eval("DeckId") %>' style='<%# SpineStyle(Container.DataItem) %>'
                    title='<%# Server.HtmlEncode(Eval("Title").ToString()) %>'><%# Server.HtmlEncode(Eval("Title").ToString()) %></a></ItemTemplate>
            </asp:Repeater>
            <asp:Literal ID="litGhostBooks" runat="server" />
        </nav>
    </section>

    <div class="cm-layout">
        <div>
            <%-- sort, tag and search live in the URL (Community.aspx?tag=biology&sort=new) so a filtered view can be bookmarked or shared --%>
            <nav class="cm-tabs" aria-label="Sort the library">
                <asp:Literal ID="litTabs" runat="server" />
            </nav>

            <div class="cm-resultline" role="status">
                <span><asp:Literal ID="litResult" runat="server" /></span>
                <asp:Literal ID="litFilterChips" runat="server" />
            </div>

            <ul class="cm-cats">
                <asp:Repeater ID="rptDecks" runat="server" OnItemCommand="rptDecks_ItemCommand">
                    <ItemTemplate>
                        <li>
                            <article class="cm-cat" style='<%# CommunityTools.DeckStyle(Eval("CoverColour"), Eval("DeckId")) %>'>
                                <div class="cm-cat-top">
                                    <span class="cm-callno"><%# CommunityTools.CallNumber(Eval("DeckId")) %></span>
                                    <asp:LinkButton runat="server" CommandName="Vote" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false"
                                        Visible='<%# CanVote(Eval("OwnerId")) %>'
                                        CssClass='<%# Convert.ToInt32(Eval("Voted")) == 1 ? "cm-vote is-on" : "cm-vote" %>'
                                        ToolTip='<%# Convert.ToInt32(Eval("Voted")) == 1 ? "Remove your upvote" : "Upvote this deck" %>'><svg class="cm-ico"><use href="#cm-i-up" /></svg><%# Eval("Votes") %></asp:LinkButton>
                                    <%# CanVote(Eval("OwnerId")) ? "" : VoteBadge(Eval("OwnerId"), Eval("Votes")) %>
                                </div>
                                <h3><a href='<%# "DeckDetails.aspx?deckId=" + Eval("DeckId") %>'><%# Server.HtmlEncode(Eval("Title").ToString()) %></a></h3>
                                <p class="cm-by"><%# CommunityTools.Avatar(Eval("Username"), Eval("ProfilePic"), "cm-av--sm") %> by <b><%# Server.HtmlEncode(Eval("Username").ToString()) %></b> &middot; <%# CommunityTools.Plural(Eval("CardCount"), "card") %></p>
                                <p class="cm-desc"><%# Server.HtmlEncode(Eval("Description").ToString()) %></p>
                                <%# CommunityTools.TagLinks(Eval("Tags"), 3) %>
                                <div class="cm-cat-foot">
                                    <span><svg class="cm-ico"><use href="#cm-i-chat" /></svg><%# CommunityTools.Plural(Eval("ThreadCount"), "discussion") %></span>
                                    <span title="Times other students saved a copy"><svg class="cm-ico"><use href="#cm-i-copy" /></svg>saved <%# Eval("Saves") %>&times;</span>
                                    <span><svg class="cm-ico"><use href="#cm-i-clock" /></svg><%# CommunityTools.TimeAgo(Eval("CreatedAt")) %></span>
                                </div>
                            </article>
                        </li>
                    </ItemTemplate>
                </asp:Repeater>
            </ul>

            <asp:Panel ID="pnlNone" runat="server" CssClass="cm-empty" Visible="false">
                <strong>Nothing on this shelf</strong>
                <asp:Literal ID="litNone" runat="server" />
            </asp:Panel>

            <div class="cm-more">
                <asp:HyperLink ID="hlMore" runat="server" CssClass="btn btn-secondary" Text="Show more decks" />
            </div>
        </div>

        <aside aria-label="Browse the library">
            <asp:Panel ID="pnlCloud" runat="server" CssClass="cm-box">
                <h2>Browse by tag</h2>
                <div class="cm-cloud">
                    <asp:Repeater ID="rptCloud" runat="server">
                        <ItemTemplate><a href='<%# TagUrl((string)Eval("Tag")) %>' class='<%# (string)Eval("Tag") == CurrentTag ? "on" : "" %>'
                            style='<%# "font-size:" + Eval("Size") + "rem" %>' title='<%# CommunityTools.Plural(Eval("Uses"), "deck") %>'><%# Server.HtmlEncode((string)Eval("Tag")) %></a></ItemTemplate>
                    </asp:Repeater>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlRanks" runat="server" CssClass="cm-box">
                <h2>Top contributors</h2>
                <ol class="cm-ranks">
                    <asp:Repeater ID="rptRanks" runat="server">
                        <ItemTemplate>
                            <li><%# CommunityTools.Avatar(Eval("Username"), Eval("ProfilePic"), "") %>
                                <span class="cm-name"><%# Server.HtmlEncode(Eval("Username").ToString()) %></span>
                                <small><%# CommunityTools.Plural(Eval("Votes"), "upvote") %></small></li>
                        </ItemTemplate>
                    </asp:Repeater>
                </ol>
            </asp:Panel>

            <section class="cm-box">
                <h2>Latest discussions</h2>
                <ul class="cm-mini">
                    <asp:Repeater ID="rptLatest" runat="server">
                        <ItemTemplate>
                            <li><a href='<%# "Thread.aspx?threadId=" + Eval("ThreadId") %>'><%# Server.HtmlEncode(Eval("Title").ToString()) %></a>
                                <small><%# Server.HtmlEncode(Eval("Username").ToString()) %> on <%# Server.HtmlEncode(Eval("DeckTitle").ToString()) %> &middot; <%# CommunityTools.Plural(Eval("Replies"), "reply", "replies") %></small></li>
                        </ItemTemplate>
                    </asp:Repeater>
                </ul>
                <asp:Literal ID="litNoTalk" runat="server" Text="<p class='cm-hint'>No discussions yet.</p>" Visible="false" />
                <a class="cm-box-link" href="Forum.aspx">Open the forum &rarr;</a>
            </section>

            <asp:Panel ID="pnlJoin" runat="server" CssClass="cm-box" Visible="false">
                <h2>Share your own</h2>
                <p class="cm-hint" style="margin-top: 0;">Make an account to upvote, join discussions and put your own decks on these shelves.</p>
                <a class="btn" href="Register.aspx" style="margin-top: 10px;">Create an account</a>
            </asp:Panel>
        </aside>
    </div>

    <script src="Scripts/community.js"></script>
</asp:Content>
