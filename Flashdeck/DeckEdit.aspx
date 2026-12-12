<%@ Page Title="Deck details - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="DeckEdit.aspx.cs" Inherits="FlashDeck.DeckEdit" %>
<%@ Import Namespace="FlashDeck" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="Content/decks.css" rel="stylesheet" />
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">
    <svg class="dk-sprite" aria-hidden="true" focusable="false">
        <symbol id="dk-i-cards" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><rect x="3" y="7" width="14" height="12" rx="2" /><path d="M7 7V5h14v12h-4" /></symbol>
        <symbol id="dk-i-play" viewBox="0 0 24 24" fill="currentColor"><path d="M8 5.5v13l10.5-6.5z" /></symbol>
    </svg>

    <nav class="dk-crumbs" aria-label="Breadcrumb">
        <a href="MyDecks.aspx">My decks</a><span aria-hidden="true">/</span>
        <asp:Literal ID="litCrumbDeck" runat="server" />
        <span aria-current="page"><asp:Literal ID="litCrumbHere" runat="server" /></span>
    </nav>

    <header class="dk-head">
        <div>
            <p class="dk-eyebrow"><asp:Literal ID="litEyebrow" runat="server" /></p>
            <h1><asp:Literal ID="litHeading" runat="server" /></h1>
        </div>
        <asp:HyperLink ID="hlCards" runat="server" CssClass="btn dk-btn-lg" Visible="false" />
    </header>

    <asp:Label ID="lblError" runat="server" CssClass="dk-alert" EnableViewState="false" />
    <asp:Label ID="lblMessage" runat="server" CssClass="dk-toast" EnableViewState="false" />
    <asp:Panel ID="pnlLiveNote" runat="server" CssClass="dk-note" Visible="false">
        This deck is <strong>live</strong> in the community. If you change the title, description or tags it goes back to the admin for a quick review.
        Changing only the colour is fine.
    </asp:Panel>

    <div class="dk-edit">
        <div>
            <asp:Panel ID="pnlForm" runat="server" CssClass="dk-panel" DefaultButton="btnSave">
                <div class="dk-field">
                    <label for="<%= txtTitle.ClientID %>">Title</label>
                    <asp:TextBox ID="txtTitle" runat="server" MaxLength="100" data-max="100" data-preview="title"
                        placeholder="e.g. Organic chemistry: reactions" autocomplete="off" />
                    <asp:RequiredFieldValidator ID="rfvTitle" runat="server" ControlToValidate="txtTitle" ValidationGroup="deck"
                        Display="Dynamic" CssClass="field-error" ErrorMessage="Give your deck a title." />
                    <asp:RegularExpressionValidator ID="revTitle" runat="server" ControlToValidate="txtTitle" ValidationGroup="deck"
                        ValidationExpression="^[\s\S]{3,100}$" Display="Dynamic" CssClass="field-error" ErrorMessage="The title needs 3 to 100 characters." />
                    <asp:CustomValidator ID="cvTitle" runat="server" ControlToValidate="txtTitle" ValidationGroup="deck"
                        OnServerValidate="cvTitle_ServerValidate" Display="Dynamic" CssClass="field-error"
                        ErrorMessage="You already have a deck with this title. Pick another so you can tell them apart." />
                </div>

                <div class="dk-field">
                    <label for="<%= txtDesc.ClientID %>">Description <span class="muted" style="font-weight: 400;">(optional)</span></label>
                    <asp:TextBox ID="txtDesc" runat="server" TextMode="MultiLine" Rows="4" data-max="500" data-preview="desc"
                        placeholder="What is in this deck, and who is it for?" />
                    <asp:RegularExpressionValidator ID="revDesc" runat="server" ControlToValidate="txtDesc" ValidationGroup="deck"
                        ValidationExpression="^[\s\S]{0,500}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Keep the description under 500 characters." />
                </div>

                <div class="dk-field">
                    <label for="<%= txtTags.ClientID %>">Tags <span class="muted" style="font-weight: 400;">(up to 5, separated by commas)</span></label>
                    <asp:TextBox ID="txtTags" runat="server" MaxLength="200" data-preview="tags" placeholder="biology, exam, year 1" autocomplete="off" />
                    <asp:RegularExpressionValidator ID="revTags" runat="server" ControlToValidate="txtTags" ValidationGroup="deck"
                        ValidationExpression="^[A-Za-z0-9 ,\-]*$" Display="Dynamic" CssClass="field-error"
                        ErrorMessage="Tags can only use letters, numbers, spaces and hyphens." />
                    <asp:CustomValidator ID="cvTags" runat="server" ControlToValidate="txtTags" ValidationGroup="deck"
                        ClientValidationFunction="dkValidateTags" OnServerValidate="cvTags_ServerValidate"
                        Display="Dynamic" CssClass="field-error" ErrorMessage="Use 5 tags or fewer, each up to 24 characters." />
                    <asp:Panel ID="pnlSuggest" runat="server" CssClass="dk-suggest-row">
                        <span>Your tags:</span>
                        <asp:Repeater ID="rptSuggest" runat="server">
                            <ItemTemplate><button type="button" class="dk-suggest" data-tag='<%# Server.HtmlEncode((string)Container.DataItem) %>'>#<%# Server.HtmlEncode((string)Container.DataItem) %></button></ItemTemplate>
                        </asp:Repeater>
                    </asp:Panel>
                </div>

                <div class="dk-field">
                    <label>Cover colour</label>
                    <div class="dk-swatches" data-swatches data-field="<%= hfColour.ClientID %>">
                        <asp:Repeater ID="rptSwatches" runat="server">
                            <ItemTemplate><button type="button" class="dk-swatch" style='<%# "--c:" + Eval("Hex") + ";--ink:" + Eval("Ink") %>'
                                data-colour='<%# Eval("Hex") %>' title='<%# Eval("Name") %>' aria-label='<%# Eval("Name") %>' aria-pressed="false"></button></ItemTemplate>
                        </asp:Repeater>
                        <label class="dk-swatch-custom" title="Pick any colour">
                            <span class="dk-sr">Pick any colour</span>
                            <input type="color" id="dkCustomColour" value="#4a3a8c" />
                        </label>
                    </div>
                    <asp:HiddenField ID="hfColour" runat="server" />
                </div>

                <div class="form-actions">
                    <asp:Button ID="btnSave" runat="server" OnClick="btnSave_Click" ValidationGroup="deck" />
                    <asp:HyperLink ID="hlCancel" runat="server" CssClass="btn btn-secondary" Text="Cancel" />
                </div>
            </asp:Panel>

            <%-- only when editing an existing deck --%>
            <asp:Panel ID="pnlCommunity" runat="server" CssClass="dk-panel" Visible="false">
                <h2>Community library</h2>
                <p class="dk-hint">Public decks are checked by an admin first. You can take a deck back at any time.</p>
                <ol class="dk-steps">
                    <li class="<%= StepClass(1) %>" data-n="1">Private<small>Only you</small></li>
                    <li class="<%= StepClass(2) %>" data-n="2"><%= Step2Label %><small><%= Step2Note %></small></li>
                    <li class="<%= StepClass(3) %>" data-n="3">Live<small>Anyone can find it</small></li>
                </ol>
                <p><asp:Literal ID="litCommunityNote" runat="server" /></p>
                <div class="dk-community-actions">
                    <asp:Button ID="btnSubmit" runat="server" Text="Submit for review" OnClick="btnSubmit_Click" CausesValidation="false" />
                    <asp:Button ID="btnWithdraw" runat="server" Text="Make private again" CssClass="btn-secondary" OnClick="btnWithdraw_Click" CausesValidation="false" />
                    <asp:HyperLink ID="hlLive" runat="server" Text="View it in the community" />
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlDanger" runat="server" CssClass="dk-danger-zone" Visible="false">
                <div>
                    <h2>Delete this deck</h2>
                    <p><asp:Literal ID="litDeleteNote" runat="server" /></p>
                </div>
                <asp:Button ID="btnDelete" runat="server" Text="Delete deck" CssClass="btn-danger" OnClick="btnDelete_Click" CausesValidation="false" />
            </asp:Panel>
        </div>

        <aside class="dk-preview" aria-label="Live preview">
            <p class="dk-eyebrow">Live preview</p>
            <div class="dk-deck" id="dkPreview" style="<%= PreviewStyle %>">
                <article class="dk-card">
                    <header class="dk-cover">
                        <span class="dk-stamp dk-stamp--<%= PreviewStatusClass %>"><%= PreviewStatusLabel %></span>
                        <p class="dk-count"><svg class="dk-ico"><use href="#dk-i-cards" /></svg><%= PreviewCardText %></p>
                        <h3 id="dkPrevTitle">Untitled deck</h3>
                    </header>
                    <div class="dk-body">
                        <p class="dk-desc" id="dkPrevDesc"></p>
                        <ul class="dk-tags" id="dkPrevTags"></ul>
                    </div>
                    <footer class="dk-foot">
                        <span class="btn"><svg class="dk-ico"><use href="#dk-i-play" /></svg>Study</span>
                        <span class="btn btn-secondary">Cards</span>
                    </footer>
                </article>
            </div>
        </aside>
    </div>

    <script src="Scripts/decks.js"></script>
    <script>
        // the delete button needs the deck name for the confirm dialog
        (function () {
            var btn = document.getElementById('<%= btnDelete.ClientID %>');
            if (!btn) return;
            btn.addEventListener('click', function (e) {
                var title = document.querySelector('[data-preview=title]');
                if (!window.dkConfirm(btn, {
                    title: 'Delete this deck?',
                    name: title ? title.defaultValue : '',
                    text: 'All of its cards, share links and discussions go with it. This cannot be undone.',
                    ok: 'Delete deck'
                })) { e.preventDefault(); }
            });
        })();
    </script>
</asp:Content>
