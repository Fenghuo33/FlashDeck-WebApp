<%@ Page Title="My decks - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="MyDecks.aspx.cs" Inherits="FlashDeck.MyDecks" %>
<%@ Import Namespace="FlashDeck" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <%-- a handwriting font, only for the small "pen" notes on this page --%>
    <link href="https://fonts.googleapis.com/css2?family=Caveat:wght@600;700&display=swap" rel="stylesheet" />
    <link href="Content/decks.css" rel="stylesheet" />
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">
    <%-- icon set, used with <svg><use href="#..."/></svg> --%>
    <svg class="dk-sprite" aria-hidden="true" focusable="false">
        <symbol id="dk-i-plus" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><path d="M12 5v14M5 12h14" /></symbol>
        <symbol id="dk-i-search" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><circle cx="11" cy="11" r="7" /><path d="m20 20-3.5-3.5" /></symbol>
        <symbol id="dk-i-dots" viewBox="0 0 24 24" fill="currentColor"><circle cx="5" cy="12" r="1.8" /><circle cx="12" cy="12" r="1.8" /><circle cx="19" cy="12" r="1.8" /></symbol>
        <symbol id="dk-i-cards" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><rect x="3" y="7" width="14" height="12" rx="2" /><path d="M7 7V5h14v12h-4" /></symbol>
        <symbol id="dk-i-play" viewBox="0 0 24 24" fill="currentColor"><path d="M8 5.5v13l10.5-6.5z" /></symbol>
        <symbol id="dk-i-edit" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M4 20h4L19 9l-4-4L4 16z" /><path d="m13.5 6.5 4 4" /></symbol>
        <symbol id="dk-i-link" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round"><path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1" /><path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1" /></symbol>
        <symbol id="dk-i-export" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M12 4v11m0 0-4-4m4 4 4-4M5 20h14" /></symbol>
        <symbol id="dk-i-copy" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round"><rect x="8" y="8" width="12" height="12" rx="2" /><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2" /></symbol>
        <symbol id="dk-i-send" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round"><path d="M4 12 20 4l-6 16-3-7z" /></symbol>
        <symbol id="dk-i-undo" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M9 14 4 9l5-5" /><path d="M4 9h10a6 6 0 0 1 0 12h-3" /></symbol>
        <symbol id="dk-i-eye" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z" /><circle cx="12" cy="12" r="3" /></symbol>
        <symbol id="dk-i-trash" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3" /></symbol>
        <symbol id="dk-i-up" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 19V5m0 0-6 6m6-6 6 6" /></symbol>
    </svg>

    <header class="dk-desktop">
        <div class="dk-title">
            <h1>My decks</h1>
            <p class="dk-scribble"><svg class="dk-scribble-arrow" viewBox="0 0 60 30" aria-hidden="true"><path d="M58 6C40 2 18 4 6 20m0 0 1-11m-1 11 10-2" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" /></svg><asp:Literal ID="litScribble" runat="server" /></p>
        </div>
        <a class="dk-sticky" href="DeckEdit.aspx">
            <span class="dk-tape" aria-hidden="true"></span>
            <strong>+ New deck</strong>
            <small>start a new topic</small>
        </a>
    </header>

    <asp:Label ID="lblError" runat="server" CssClass="dk-alert" EnableViewState="false" />
    <asp:Label ID="lblMessage" runat="server" CssClass="dk-toast" EnableViewState="false" />

    <%-- ===== user has at least one deck ===== --%>
    <asp:Panel ID="pnlDesk" runat="server">
        <%-- the numbers are markings on a wooden ruler lying on the desk --%>
        <ul class="dk-ruler" aria-label="Your numbers">
            <li><b class="dk-countup"><asp:Literal ID="litDecks" runat="server" /></b><span>decks</span></li>
            <li><b class="dk-countup"><asp:Literal ID="litCards" runat="server" /></b><span>cards written</span></li>
            <li><b class="dk-countup"><asp:Literal ID="litLive" runat="server" /></b><span>live in community</span>
                <small><asp:Literal ID="litReview" runat="server" /></small></li>
            <li><b class="dk-countup"><asp:Literal ID="litUpvotes" runat="server" /></b><span>upvotes earned</span></li>
        </ul>

        <%-- search written on a ruled line, with the sort beside it --%>
        <asp:Panel ID="pnlToolbar" runat="server" CssClass="dk-findrow" DefaultButton="btnSearch">
            <div class="dk-search">
                <svg class="dk-pencil" viewBox="0 0 24 24" aria-hidden="true"><path d="M3 21l1.5-5L16 4.5a2.1 2.1 0 0 1 3 3L7.5 19z" fill="#f2c230" stroke="#1f1a3d" stroke-width="1.6" stroke-linejoin="round" /><path d="M14 6.5l3 3" stroke="#1f1a3d" stroke-width="1.6" /><path d="M3 21l1.5-5 3 3z" fill="#1f1a3d" /></svg>
                <label for="<%= txtSearch.ClientID %>" class="dk-sr">Search your decks</label>
                <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" placeholder="find a deck or a tag..." autocomplete="off" />
                <asp:Button ID="btnSearch" runat="server" Text="Find" CssClass="dk-findbtn" OnClick="btnSearch_Click" CausesValidation="false" />
            </div>
            <div class="dk-sort">
                <label for="<%= ddlSort.ClientID %>">Sorted by</label>
                <asp:DropDownList ID="ddlSort" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlSort_SelectedIndexChanged">
                    <asp:ListItem Value="new" Text="newest first" />
                    <asp:ListItem Value="az" Text="title, A to Z" />
                    <asp:ListItem Value="cards" Text="most cards" />
                    <asp:ListItem Value="old" Text="oldest first" />
                </asp:DropDownList>
            </div>
        </asp:Panel>

        <%-- tags as paper luggage tags --%>
        <asp:Panel ID="pnlTagBar" runat="server" CssClass="dk-tagline">
            <span class="dk-pen">filed under</span>
            <asp:Repeater ID="rptTags" runat="server" OnItemCommand="rptTags_ItemCommand">
                <ItemTemplate>
                    <asp:LinkButton runat="server" CommandName="Tag" CommandArgument='<%# Eval("Tag") %>' CausesValidation="false"
                        CssClass='<%# (string)Eval("Tag") == CurrentTag ? "dk-luggage on" : "dk-luggage" %>'><%# Server.HtmlEncode((string)Eval("Tag")) %><i><%# Eval("Uses") %></i></asp:LinkButton>
                </ItemTemplate>
            </asp:Repeater>
        </asp:Panel>

        <%-- status filters are divider tabs sticking out of the top of the drawer --%>
        <nav class="dk-dividers" aria-label="Filter by status">
            <asp:LinkButton ID="lbAll" runat="server" CommandArgument="" OnCommand="Status_Command" CausesValidation="false" />
            <asp:LinkButton ID="lbPrivate" runat="server" CommandArgument="Private" OnCommand="Status_Command" CausesValidation="false" />
            <asp:LinkButton ID="lbPending" runat="server" CommandArgument="Pending" OnCommand="Status_Command" CausesValidation="false" />
            <asp:LinkButton ID="lbApproved" runat="server" CommandArgument="Approved" OnCommand="Status_Command" CausesValidation="false" />
            <asp:LinkButton ID="lbRejected" runat="server" CommandArgument="Rejected" OnCommand="Status_Command" CausesValidation="false" />
        </nav>

        <div class="dk-drawer">
        <p class="dk-resultline" role="status">
            <asp:Literal ID="litResult" runat="server" />
            <asp:LinkButton ID="lbClear" runat="server" Text="Clear filters" OnClick="lbClear_Click" CausesValidation="false" Visible="false" />
        </p>

        <ul class="dk-grid">
            <li>
                <a class="dk-new" href="DeckEdit.aspx">
                    <span class="dk-new-plus"><svg class="dk-ico"><use href="#dk-i-plus" /></svg></span>
                    <strong>Start a new deck</strong>
                    <small>Name it, pick a colour, add cards</small>
                </a>
            </li>
            <asp:Repeater ID="rptDecks" runat="server" OnItemCommand="rptDecks_ItemCommand">
                <ItemTemplate>
                    <li class="dk-deck" style='<%# DeckTools.CoverStyle(Eval("CoverColour"), Eval("DeckId")) %>'>
                        <article class="dk-card">
                            <header class="dk-cover">
                                <span class='<%# "dk-stamp dk-stamp--" + Eval("Status").ToString().ToLower() %>'><%# DeckTools.StatusLabel(Eval("Status")) %></span>
                                <p class="dk-count"><svg class="dk-ico"><use href="#dk-i-cards" /></svg><%# DeckTools.CardCountText(Eval("CardCount")) %></p>
                                <h3><a href='<%# "ManageCards.aspx?deckId=" + Eval("DeckId") %>'><%# Server.HtmlEncode(Eval("Title").ToString()) %></a></h3>
                            </header>
                            <div class="dk-body">
                                <%# DeckTools.DescriptionHtml(Eval("Description")) %>
                                <%# DeckTools.TagChips(Eval("Tags"), 4) %>
                                <p class="dk-meta">
                                    <span title="Upvotes from the community"><svg class="dk-ico"><use href="#dk-i-up" /></svg><%# Eval("Upvotes") %></span>
                                    <span>Made <%# Eval("CreatedAt", "{0:d MMM yyyy}") %></span>
                                </p>
                            </div>
                            <footer class="dk-foot">
                                <%# StudyButton(Eval("DeckId"), Eval("CardCount")) %>
                                <a class="btn btn-secondary" href='<%# "ManageCards.aspx?deckId=" + Eval("DeckId") %>'>Cards</a>
                                <details class="dk-more">
                                    <summary aria-label="More actions for this deck" title="More actions"><svg class="dk-ico"><use href="#dk-i-dots" /></svg></summary>
                                    <div class="dk-menu">
                                        <a href='<%# "DeckEdit.aspx?deckId=" + Eval("DeckId") %>'><svg class="dk-ico"><use href="#dk-i-edit" /></svg>Edit details</a>
                                        <a href='<%# "Share.aspx?deckId=" + Eval("DeckId") %>'><svg class="dk-ico"><use href="#dk-i-link" /></svg>Share with a link</a>
                                        <a href='<%# "Export.aspx?deckId=" + Eval("DeckId") %>'><svg class="dk-ico"><use href="#dk-i-export" /></svg>Export to a file</a>
                                        <asp:LinkButton runat="server" CommandName="Duplicate" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false"><svg class="dk-ico"><use href="#dk-i-copy" /></svg>Duplicate</asp:LinkButton>
                                        <asp:LinkButton runat="server" CommandName="Submit" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false"
                                            Visible='<%# DeckTools.CanSubmit(Eval("Status")) %>'><svg class="dk-ico"><use href="#dk-i-send" /></svg>Submit to community</asp:LinkButton>
                                        <asp:LinkButton runat="server" CommandName="Withdraw" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false"
                                            Visible='<%# DeckTools.CanWithdraw(Eval("Status")) %>'><svg class="dk-ico"><use href="#dk-i-undo" /></svg>Make private again</asp:LinkButton>
                                        <%# CommunityLink(Eval("DeckId"), Eval("Status")) %>
                                        <hr />
                                        <asp:LinkButton runat="server" CommandName="Remove" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false" CssClass="dk-danger"
                                            OnClientClick="return dkConfirm(this, {title: 'Delete this deck?', text: 'All of its cards, share links and discussions go with it. This cannot be undone.', ok: 'Delete deck'});"><svg class="dk-ico"><use href="#dk-i-trash" /></svg>Delete deck</asp:LinkButton>
                                    </div>
                                </details>
                            </footer>
                        </article>
                    </li>
                </ItemTemplate>
            </asp:Repeater>
        </ul>

        <asp:Panel ID="pnlNoMatch" runat="server" CssClass="dk-nomatch" Visible="false">
            <p>No decks match these filters.</p>
        </asp:Panel>
        </div>
    </asp:Panel>

    <%-- ===== brand new user, no decks at all ===== --%>
    <asp:Panel ID="pnlEmpty" runat="server" CssClass="dk-empty" Visible="false">
        <div class="dk-empty-art" aria-hidden="true"><span></span><span></span><span>?</span></div>
        <h2>Your desk is empty</h2>
        <p class="muted">A deck holds the cards for one topic. Make your first one now and you can start adding questions straight after.</p>
        <a class="btn dk-btn-lg" href="DeckEdit.aspx"><svg class="dk-ico"><use href="#dk-i-plus" /></svg>Create my first deck</a>
        <p class="muted" style="margin-top: 16px;">Got a deck file from a friend? <a href="Import.aspx">Import it</a> instead.</p>
    </asp:Panel>

    <script src="Scripts/decks.js"></script>
</asp:Content>
