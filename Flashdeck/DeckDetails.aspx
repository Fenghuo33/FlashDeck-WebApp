<%@ Page Title="Deck - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="DeckDetails.aspx.cs" Inherits="FlashDeck.DeckDetails" %>
<%@ Import Namespace="FlashDeck" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="Content/community.css?v=3" rel="stylesheet" />
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">
    <svg class="cm-sprite" aria-hidden="true" focusable="false">
        <symbol id="cm-i-up" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M12 19V5m0 0-6 6m6-6 6 6" /></symbol>
        <symbol id="cm-i-chat" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round"><path d="M4 5h16v11H9l-5 4z" /></symbol>
    </svg>

    <nav class="cm-crumbs" aria-label="Breadcrumb">
        <a href="Community.aspx">Community library</a><span aria-hidden="true">/</span>
        <span aria-current="page"><asp:Literal ID="litCrumb" runat="server" Text="Deck" /></span>
    </nav>

    <asp:Label ID="lblError" runat="server" CssClass="cm-alert" EnableViewState="false" />
    <asp:Label ID="lblMessage" runat="server" CssClass="cm-toast" EnableViewState="false" />

    <asp:Panel ID="pnlMissing" runat="server" CssClass="cm-empty" Visible="false">
        <strong>This deck is not on the shelves</strong>
        It may have been removed, made private by its owner, or it is still waiting for review.
        <p><a class="btn" href="Community.aspx">Back to the library</a></p>
    </asp:Panel>

    <asp:Panel ID="pnlDeck" runat="server">
        <asp:Panel ID="pnlNotPublic" runat="server" CssClass="cm-note" Visible="false">
            <asp:Literal ID="litNotPublic" runat="server" />
        </asp:Panel>

        <div class="cm-detail" style="<%= DeckCss %>">
            <article class="cm-record">
                <div class="cm-cat-top">
                    <span class="cm-callno"><asp:Literal ID="litCallNo" runat="server" /></span>
                    <asp:Literal ID="litBadge" runat="server" />
                </div>
                <h1><asp:Literal ID="litTitle" runat="server" /></h1>
                <p class="cm-record-by">
                    <asp:Literal ID="litAvatar" runat="server" />
                    <span>by <b><asp:Literal ID="litAuthor" runat="server" /></b><br /><small><asp:Literal ID="litDates" runat="server" /></small></span>
                </p>
                <p class="cm-desc"><asp:Literal ID="litDesc" runat="server" /></p>
                <asp:Literal ID="litTags" runat="server" />
                <ul class="cm-figures">
                    <li><b><asp:Literal ID="litCards" runat="server" /></b><span>Cards</span></li>
                    <li><b><asp:Literal ID="litVotes" runat="server" /></b><span>Upvotes</span></li>
                    <li><b><asp:Literal ID="litThreads" runat="server" /></b><span>Discussions</span></li>
                    <li><b><asp:Literal ID="litSaves" runat="server" /></b><span>Saved by</span></li>
                </ul>
            </article>

            <aside class="cm-side" aria-label="Actions">
                <asp:LinkButton ID="lbUpvote" runat="server" OnClick="lbUpvote_Click" CausesValidation="false" />
                <asp:HyperLink ID="hlLoginVote" runat="server" CssClass="cm-upvote is-off" NavigateUrl="~/Login.aspx" />
                <asp:Literal ID="litOwnerVotes" runat="server" />

                <asp:Button ID="btnSaveCopy" runat="server" CssClass="btn" OnClick="btnSaveCopy_Click" CausesValidation="false" Width="100%" />
                <asp:HyperLink ID="hlLoginSave" runat="server" CssClass="btn" NavigateUrl="~/Login.aspx" Text="Log in to save a copy" />
                <asp:HyperLink ID="hlManage" runat="server" CssClass="btn" Text="Manage my cards" />
                <a class="btn btn-secondary" href="#discuss"><svg class="cm-ico"><use href="#cm-i-chat" /></svg> Discussions</a>
                <p class="cm-side-note"><asp:Literal ID="litSaveNote" runat="server" /></p>
            </aside>
        </div>

        <%-- ===== the cards ===== --%>
        <div class="cm-section-head">
            <h2>Inside this deck</h2>
            <button type="button" class="cm-flipall" id="cmFlipAll" aria-pressed="false">Show all answers</button>
        </div>
        <p class="cm-hint" style="margin: -6px 0 14px;">Click a card to turn it over. Try answering before you look.</p>
        <ol class="cm-flips" id="cmFlips">
            <asp:Repeater ID="rptCards" runat="server">
                <ItemTemplate>
                    <li class="cm-flip" tabindex="0" role="button" aria-label='<%# "Card " + (Container.ItemIndex + 1) + ". Press Enter to flip." %>'>
                        <div class="cm-flip-inner">
                            <div class="cm-face cm-face-front"><span class="cm-face-n">Q<%# Container.ItemIndex + 1 %></span><%# Server.HtmlEncode(Eval("Question").ToString()) %></div>
                            <div class="cm-face cm-face-back"><span class="cm-face-n">A<%# Container.ItemIndex + 1 %></span><%# Server.HtmlEncode(Eval("Answer").ToString()) %></div>
                        </div>
                    </li>
                </ItemTemplate>
            </asp:Repeater>
        </ol>
        <asp:Literal ID="litMoreCards" runat="server" />

        <%-- ===== discussions about this deck ===== --%>
        <div class="cm-section-head" id="discuss">
            <h2>Discussions <asp:Literal ID="litThreadCount" runat="server" /></h2>
            <a href="Forum.aspx">All discussions &rarr;</a>
        </div>

        <ul class="cm-threads">
            <asp:Repeater ID="rptThreads" runat="server">
                <ItemTemplate>
                    <li class='<%# Convert.ToBoolean(Eval("IsHidden")) ? "cm-thread is-hidden" : "cm-thread" %>'>
                        <%# CommunityTools.Avatar(Eval("Username"), Eval("ProfilePic"), "cm-av--md") %>
                        <div>
                            <h3><a href='<%# "Thread.aspx?threadId=" + Eval("ThreadId") %>'><%# Server.HtmlEncode(Eval("Title").ToString()) %></a>
                                <%# Convert.ToBoolean(Eval("IsHidden")) ? "<span class=\"cm-badge cm-badge--hidden\">Hidden</span>" : "" %></h3>
                            <p class="cm-excerpt"><%# CommunityTools.Excerpt(Eval("Body"), 180) %></p>
                            <p class="cm-meta"><span>by <b><%# Server.HtmlEncode(Eval("Username").ToString()) %></b></span><span><%# CommunityTools.TimeAgo(Eval("LastActivity")) %></span></p>
                        </div>
                        <span class='<%# Convert.ToInt32(Eval("Replies")) == 0 ? "cm-bubble is-zero" : "cm-bubble" %>'><%# Eval("Replies") %><small><%# Convert.ToInt32(Eval("Replies")) == 1 ? "reply" : "replies" %></small></span>
                    </li>
                </ItemTemplate>
            </asp:Repeater>
        </ul>
        <asp:Panel ID="pnlNoThreads" runat="server" CssClass="cm-noreplies" Visible="false">
            Nobody has started a discussion about this deck yet. Spotted a mistake or have an idea? Be the first.
        </asp:Panel>

        <asp:Panel ID="pnlCompose" runat="server">
            <details class="cm-compose-box" <%= ComposeOpen %> style="margin-top: 18px;">
                <summary>Start a discussion about this deck</summary>
                <asp:Panel ID="pnlComposeBody" runat="server" CssClass="cm-compose-body" DefaultButton="btnPost" data-shortcut-scope="1">
                    <div class="cm-field">
                        <label for="<%= txtThreadTitle.ClientID %>">Title</label>
                        <asp:TextBox ID="txtThreadTitle" runat="server" MaxLength="150" data-max="150" placeholder="e.g. Card 3 has the wrong answer" />
                        <asp:RequiredFieldValidator ID="rfvThreadTitle" runat="server" ControlToValidate="txtThreadTitle" ValidationGroup="thread"
                            Display="Dynamic" CssClass="field-error" ErrorMessage="Give the discussion a title." />
                        <asp:RegularExpressionValidator ID="revThreadTitle" runat="server" ControlToValidate="txtThreadTitle" ValidationGroup="thread"
                            ValidationExpression="^[\s\S]{5,150}$" Display="Dynamic" CssClass="field-error" ErrorMessage="The title needs 5 to 150 characters." />
                    </div>
                    <div class="cm-field">
                        <label for="<%= txtThreadBody.ClientID %>">What do you want to say?</label>
                        <asp:TextBox ID="txtThreadBody" runat="server" TextMode="MultiLine" Rows="5" data-max="2000" data-grow="1"
                            placeholder="Be specific: which card, what is wrong, or what could be added." />
                        <asp:RequiredFieldValidator ID="rfvThreadBody" runat="server" ControlToValidate="txtThreadBody" ValidationGroup="thread"
                            Display="Dynamic" CssClass="field-error" ErrorMessage="Write a few words first." />
                        <asp:RegularExpressionValidator ID="revThreadBody" runat="server" ControlToValidate="txtThreadBody" ValidationGroup="thread"
                            ValidationExpression="^[\s\S]{10,2000}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Write between 10 and 2000 characters." />
                    </div>
                    <asp:Button ID="btnPost" runat="server" Text="Post discussion" OnClick="btnPost_Click" ValidationGroup="thread" data-primary="1" />
                    <span class="cm-hint" style="margin-left: 10px;"><span class="cm-kbd">Ctrl</span> + <span class="cm-kbd">Enter</span> also posts</span>
                </asp:Panel>
            </details>
        </asp:Panel>

        <asp:Panel ID="pnlLoginToPost" runat="server" CssClass="cm-loginprompt" Visible="false" style="margin-top: 18px;">
            <p><strong>Want to join in?</strong> Log in to start a discussion or reply.</p>
            <a class="btn" href="Login.aspx">Log in</a>
        </asp:Panel>
    </asp:Panel>

    <script src="Scripts/community.js"></script>
</asp:Content>
