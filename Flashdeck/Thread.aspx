<%@ Page Title="Discussion - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="Thread.aspx.cs" Inherits="FlashDeck.Thread" %>
<%@ Import Namespace="FlashDeck" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="https://fonts.googleapis.com/css2?family=UnifrakturMaguntia&family=Playfair+Display:ital,wght@0,700;0,900;1,400;1,700&display=swap" rel="stylesheet" />
    <link href="Content/community.css?v=3" rel="stylesheet" />
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">
    <asp:Label ID="lblError" runat="server" CssClass="cm-alert" EnableViewState="false" />
    <asp:Label ID="lblMessage" runat="server" CssClass="cm-toast" EnableViewState="false" />

    <div class="np-sheet">
        <%-- small masthead, same paper as the forum --%>
        <header class="np-mast np-mast--small">
            <div class="np-ears">
                <a href="Forum.aspx">&larr; Back to the front page</a>
                <span><asp:Literal ID="litDate" runat="server" /></span>
            </div>
            <p class="np-title"><a href="Forum.aspx">The Common Room</a></p>
        </header>
        <nav class="np-sections np-crumbs" aria-label="Breadcrumb">
            <a href="Forum.aspx">Forum</a>
            <asp:Literal ID="litCrumbDeck" runat="server" />
            <span aria-current="page"><asp:Literal ID="litCrumb" runat="server" Text="Discussion" /></span>
        </nav>

        <asp:Panel ID="pnlMissing" runat="server" CssClass="np-empty" Visible="false">
            <strong>Not in this edition</strong>
            This discussion may have been deleted, or a moderator removed it.
            <p><a class="np-older" href="Forum.aspx">Back to the front page &rarr;</a></p>
        </asp:Panel>

        <asp:Panel ID="pnlThread" runat="server" CssClass="np-layout">
            <div>
                <%-- ===== the opening post, printed as the article ===== --%>
                <article id="cmPost" class="<%= PostCss %>" style="<%= DeckCss %>">
                    <asp:Literal ID="litKicker" runat="server" />

                    <asp:Panel ID="pnlPostView" runat="server">
                        <h1 class="np-headline"><asp:Literal ID="litPostTitle" runat="server" /></h1>
                    </asp:Panel>

                    <p class="np-byline np-byline--lg">
                        <asp:Literal ID="litPostAvatar" runat="server" />
                        <span>By <b><asp:Literal ID="litPostAuthor" runat="server" /></b> &middot; <asp:Literal ID="litPostWhen" runat="server" /></span>
                        <asp:Literal ID="litPostBadges" runat="server" />
                    </p>

                    <asp:PlaceHolder ID="phPostBody" runat="server">
                        <p class="np-body np-dropcap"><asp:Literal ID="litPostBody" runat="server" /></p>
                    </asp:PlaceHolder>

                    <asp:Panel ID="pnlPostEdit" runat="server" CssClass="np-letter np-edit" Visible="false" DefaultButton="btnSaveThread">
                        <h2>Edit your discussion</h2>
                        <div class="cm-field">
                            <label for="<%= txtEditTitle.ClientID %>">Headline</label>
                            <asp:TextBox ID="txtEditTitle" runat="server" MaxLength="150" data-max="150" />
                            <asp:RequiredFieldValidator ID="rfvEditTitle" runat="server" ControlToValidate="txtEditTitle" ValidationGroup="editthread"
                                Display="Dynamic" CssClass="field-error" ErrorMessage="The headline cannot be empty." />
                            <asp:RegularExpressionValidator ID="revEditTitle" runat="server" ControlToValidate="txtEditTitle" ValidationGroup="editthread"
                                ValidationExpression="^[\s\S]{5,150}$" Display="Dynamic" CssClass="field-error" ErrorMessage="The headline needs 5 to 150 characters." />
                        </div>
                        <div class="cm-field">
                            <label for="<%= txtEditBody.ClientID %>">Your letter</label>
                            <asp:TextBox ID="txtEditBody" runat="server" TextMode="MultiLine" Rows="6" data-max="2000" data-grow="1" CssClass="np-lined" />
                            <asp:RequiredFieldValidator ID="rfvEditBody" runat="server" ControlToValidate="txtEditBody" ValidationGroup="editthread"
                                Display="Dynamic" CssClass="field-error" ErrorMessage="The message cannot be empty." />
                            <asp:RegularExpressionValidator ID="revEditBody" runat="server" ControlToValidate="txtEditBody" ValidationGroup="editthread"
                                ValidationExpression="^[\s\S]{10,2000}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Write between 10 and 2000 characters." />
                        </div>
                        <div class="np-edit-actions">
                            <asp:Button ID="btnSaveThread" runat="server" Text="Reprint with changes" CssClass="np-send" OnClick="btnSaveThread_Click" ValidationGroup="editthread" />
                            <asp:LinkButton ID="lbCancelThread" runat="server" Text="Cancel" OnClick="lbCancelThread_Click" CausesValidation="false" />
                        </div>
                    </asp:Panel>

                    <div class="np-tools">
                        <asp:LinkButton ID="lbEditThread" runat="server" Text="Edit" OnClick="lbEditThread_Click" CausesValidation="false" />
                        <asp:LinkButton ID="lbHideThread" runat="server" OnClick="lbHideThread_Click" CausesValidation="false" />
                        <asp:LinkButton ID="lbDeleteThread" runat="server" Text="Delete discussion" CssClass="np-danger" OnClick="lbDeleteThread_Click" CausesValidation="false"
                            OnClientClick="return cmConfirm(this, {title: 'Delete this discussion?', text: 'The post and every reply under it are removed for good.', ok: 'Delete'});" />
                    </div>
                </article>

                <%-- ===== replies, printed as letters ===== --%>
                <h2 class="np-letters-head"><span>Replies</span> <em><asp:Literal ID="litReplyCount" runat="server" /></em></h2>

                <ol class="np-letters">
                    <asp:Repeater ID="rptReplies" runat="server" OnItemCommand="rptReplies_ItemCommand">
                        <ItemTemplate>
                            <li id='<%# "c" + Eval("CommentId") %>' class='<%# ReplyCss(Container.DataItem) %>'>
                                <p class="np-letter-from">
                                    <%# CommunityTools.Avatar(Eval("Username"), Eval("ProfilePic"), "cm-av--sm") %>
                                    <b><%# Server.HtmlEncode(Eval("Username").ToString()) %></b>
                                    <%# Badges(Container.DataItem) %>
                                    <span class="np-when"><%# CommunityTools.TimeAgo(Eval("CreatedAt")) %></span>
                                </p>

                                <asp:PlaceHolder runat="server" Visible='<%# !IsEditing(Eval("CommentId")) %>'>
                                    <p class="np-body"><%# Server.HtmlEncode(Eval("Body").ToString()) %></p>
                                </asp:PlaceHolder>

                                <asp:Panel runat="server" CssClass="np-edit" Visible='<%# IsEditing(Eval("CommentId")) %>'>
                                    <asp:TextBox ID="txtEditReply" runat="server" TextMode="MultiLine" Rows="4" data-max="1000" data-grow="1" CssClass="np-lined" Text='<%# Eval("Body") %>' />
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEditReply" ValidationGroup="editreply"
                                        Display="Dynamic" CssClass="field-error" ErrorMessage="A reply cannot be empty." />
                                    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtEditReply" ValidationGroup="editreply"
                                        ValidationExpression="^[\s\S]{1,1000}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Keep replies under 1000 characters." />
                                    <div class="np-edit-actions">
                                        <asp:Button runat="server" Text="Save reply" CssClass="np-send" CommandName="SaveEdit" CommandArgument='<%# Eval("CommentId") %>' ValidationGroup="editreply" />
                                        <asp:LinkButton runat="server" Text="Cancel" CommandName="CancelEdit" CausesValidation="false" />
                                    </div>
                                </asp:Panel>

                                <div class="np-tools">
                                    <asp:LinkButton runat="server" Text="Edit" CommandName="Edit" CommandArgument='<%# Eval("CommentId") %>' CausesValidation="false"
                                        Visible='<%# CanEdit(Container.DataItem) %>' />
                                    <asp:LinkButton runat="server" CommandName="Hide" CommandArgument='<%# Eval("CommentId") %>' CausesValidation="false"
                                        Visible='<%# CommunityTools.CanModerate() %>' Text='<%# Convert.ToBoolean(Eval("IsHidden")) ? "Show again" : "Hide" %>' />
                                    <asp:LinkButton runat="server" Text="Delete" CommandName="Remove" CommandArgument='<%# Eval("CommentId") %>' CausesValidation="false" CssClass="np-danger"
                                        Visible='<%# CanDelete(Container.DataItem) %>'
                                        OnClientClick="return cmConfirm(this, {title: 'Delete this reply?', text: 'This cannot be undone.', ok: 'Delete'});" />
                                </div>
                            </li>
                        </ItemTemplate>
                    </asp:Repeater>
                </ol>
                <asp:Panel ID="pnlNoReplies" runat="server" CssClass="np-quiet" Visible="false">
                    No replies yet. If you know the answer, you could make someone's day.
                </asp:Panel>
            </div>

            <%-- ===== side column ===== --%>
            <aside class="np-side" aria-label="Reply and deck">
                <asp:Panel ID="pnlReply" runat="server" CssClass="np-letter" DefaultButton="btnReply" data-shortcut-scope="1">
                    <h2>Write a reply</h2>
                    <p class="np-letter-sub">Replying as <asp:Literal ID="litMyAvatar" runat="server" /></p>
                    <div class="cm-field">
                        <label class="cm-sr" for="<%= txtReply.ClientID %>">Your reply</label>
                        <asp:TextBox ID="txtReply" runat="server" TextMode="MultiLine" Rows="6" data-max="1000" data-grow="1" CssClass="np-lined" placeholder="Dear OP, ..." />
                        <asp:RequiredFieldValidator ID="rfvReply" runat="server" ControlToValidate="txtReply" ValidationGroup="reply"
                            Display="Dynamic" CssClass="field-error" ErrorMessage="Write something before posting." />
                        <asp:RegularExpressionValidator ID="revReply" runat="server" ControlToValidate="txtReply" ValidationGroup="reply"
                            ValidationExpression="^[\s\S]{2,1000}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Replies need 2 to 1000 characters." />
                    </div>
                    <asp:Button ID="btnReply" runat="server" Text="Send to print" CssClass="np-send" OnClick="btnReply_Click" ValidationGroup="reply" data-primary="1" />
                    <p class="np-letter-sub" style="margin: 8px 0 0;"><span class="cm-kbd">Ctrl</span> + <span class="cm-kbd">Enter</span> also sends</p>
                </asp:Panel>
                <asp:Panel ID="pnlLoginToReply" runat="server" CssClass="np-letter" Visible="false">
                    <h2>Write a reply</h2>
                    <p class="np-letter-sub">Anyone can read this discussion. Log in to reply.</p>
                    <a class="np-send" href="Login.aspx">Log in to write</a>
                </asp:Panel>
                <asp:Panel ID="pnlClosed" runat="server" CssClass="np-letter" Visible="false">
                    <h2>Replies closed</h2>
                    <p class="np-letter-sub" style="margin: 0;">This discussion is hidden from members, so no new replies can be added.</p>
                </asp:Panel>

                <asp:Literal ID="litDeckRef" runat="server" />
            </aside>
        </asp:Panel>
    </div>

    <script src="Scripts/community.js"></script>
</asp:Content>
