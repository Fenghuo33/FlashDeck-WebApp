<%@ Page Title="Cards - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="ManageCards.aspx.cs" Inherits="FlashDeck.ManageCards" %>
<%@ Import Namespace="FlashDeck" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="Content/decks.css" rel="stylesheet" />
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">
    <svg class="dk-sprite" aria-hidden="true" focusable="false">
        <symbol id="dk-i-cards" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><rect x="3" y="7" width="14" height="12" rx="2" /><path d="M7 7V5h14v12h-4" /></symbol>
        <symbol id="dk-i-play" viewBox="0 0 24 24" fill="currentColor"><path d="M8 5.5v13l10.5-6.5z" /></symbol>
        <symbol id="dk-i-edit" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M4 20h4L19 9l-4-4L4 16z" /><path d="m13.5 6.5 4 4" /></symbol>
        <symbol id="dk-i-trash" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3" /></symbol>
        <symbol id="dk-i-grip" viewBox="0 0 24 24" fill="currentColor"><circle cx="9" cy="6" r="1.6" /><circle cx="15" cy="6" r="1.6" /><circle cx="9" cy="12" r="1.6" /><circle cx="15" cy="12" r="1.6" /><circle cx="9" cy="18" r="1.6" /><circle cx="15" cy="18" r="1.6" /></symbol>
    </svg>

    <nav class="dk-crumbs" aria-label="Breadcrumb">
        <a href="MyDecks.aspx">My decks</a><span aria-hidden="true">/</span>
        <span aria-current="page"><asp:Literal ID="litCrumb" runat="server" /></span>
    </nav>

    <header class="dk-deckbar" style="<%= CoverStyle %>">
        <div class="dk-deckbar-text">
            <p class="dk-count"><svg class="dk-ico"><use href="#dk-i-cards" /></svg><asp:Literal ID="litCount" runat="server" /></p>
            <h1><asp:Literal ID="litTitle" runat="server" /></h1>
        </div>
        <asp:Label ID="lblStamp" runat="server" CssClass="dk-stamp" />
        <div class="dk-deckbar-actions">
            <asp:HyperLink ID="hlStudy" runat="server" CssClass="btn dk-btn-light"><svg class="dk-ico"><use href="#dk-i-play" /></svg>Study</asp:HyperLink>
            <asp:HyperLink ID="hlDetails" runat="server" CssClass="btn dk-btn-ghost">Deck details</asp:HyperLink>
        </div>
    </header>

    <asp:Label ID="lblError" runat="server" CssClass="dk-alert" EnableViewState="false" />
    <asp:Label ID="lblMessage" runat="server" CssClass="dk-toast" EnableViewState="false" />
    <asp:Panel ID="pnlLiveNote" runat="server" CssClass="dk-note" Visible="false">
        This deck is <strong>live</strong> in the community. Adding, editing or deleting a card sends it back to the admin for a quick review.
        Reordering is fine.
    </asp:Panel>

    <div class="dk-layout">
        <%-- ===== left: write a card ===== --%>
        <section class="dk-editor" aria-labelledby="dkEditorTitle" data-shortcut-scope>
            <asp:Panel ID="pnlEditor" runat="server" CssClass="dk-panel" DefaultButton="btnSaveCard">
                <div class="dk-panel-head">
                    <h2 id="dkEditorTitle"><asp:Literal ID="litEditorTitle" runat="server" /></h2>
                    <asp:LinkButton ID="lbCancelEdit" runat="server" CssClass="dk-link" Text="Cancel editing" OnClick="lbCancelEdit_Click" CausesValidation="false" Visible="false" />
                </div>
                <asp:HiddenField ID="hfCardId" runat="server" />

                <div class="dk-field">
                    <label for="<%= txtQuestion.ClientID %>">Question</label>
                    <asp:TextBox ID="txtQuestion" runat="server" TextMode="MultiLine" Rows="3" data-max="500" data-mirror="front"
                        placeholder="What does the mitochondrion do?" />
                    <asp:RequiredFieldValidator ID="rfvQuestion" runat="server" ControlToValidate="txtQuestion" ValidationGroup="card"
                        Display="Dynamic" CssClass="field-error" ErrorMessage="Write the question." />
                    <asp:RegularExpressionValidator ID="revQuestion" runat="server" ControlToValidate="txtQuestion" ValidationGroup="card"
                        ValidationExpression="^[\s\S]{0,500}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Keep the question under 500 characters." />
                    <asp:CustomValidator ID="cvDuplicate" runat="server" ControlToValidate="txtQuestion" ValidationGroup="card"
                        OnServerValidate="cvDuplicate_ServerValidate" Display="Dynamic" CssClass="field-error"
                        ErrorMessage="This deck already has a card with exactly this question." />
                </div>

                <div class="dk-field">
                    <label for="<%= txtAnswer.ClientID %>">Answer</label>
                    <asp:TextBox ID="txtAnswer" runat="server" TextMode="MultiLine" Rows="4" data-max="1000" data-mirror="back"
                        placeholder="It produces energy (ATP) for the cell." />
                    <asp:RequiredFieldValidator ID="rfvAnswer" runat="server" ControlToValidate="txtAnswer" ValidationGroup="card"
                        Display="Dynamic" CssClass="field-error" ErrorMessage="Write the answer." />
                    <asp:RegularExpressionValidator ID="revAnswer" runat="server" ControlToValidate="txtAnswer" ValidationGroup="card"
                        ValidationExpression="^[\s\S]{0,1000}$" Display="Dynamic" CssClass="field-error" ErrorMessage="Keep the answer under 1000 characters." />
                </div>

                <div class="dk-flip" data-flip tabindex="0" role="button" aria-label="Card preview. Press Enter to flip it.">
                    <div class="dk-flip-inner">
                        <div class="dk-face dk-face-front"><span class="dk-face-label">Question</span><p data-mirror-target="front" data-empty="Your question shows here"></p></div>
                        <div class="dk-face dk-face-back"><span class="dk-face-label">Answer</span><p data-mirror-target="back" data-empty="...and the answer on the back"></p></div>
                    </div>
                </div>
                <p class="dk-flip-hint">Click the card to flip it &middot; <span class="dk-kbd">Ctrl</span> + <span class="dk-kbd">Enter</span> saves</p>

                <div class="form-actions">
                    <asp:Button ID="btnSaveCard" runat="server" OnClick="btnSaveCard_Click" ValidationGroup="card" data-primary="1" />
                </div>
            </asp:Panel>

            <details class="dk-panel dk-bulk" <%= BulkOpen %>>
                <summary>Quick add several cards</summary>
                <p class="dk-hint">One card per line, written as <strong>question | answer</strong>. Two columns copied from Excel work too.</p>
                <asp:TextBox ID="txtBulk" runat="server" TextMode="MultiLine" Rows="6" placeholder="hablar | to speak&#10;comer | to eat&#10;vivir | to live" />
                <asp:RequiredFieldValidator ID="rfvBulk" runat="server" ControlToValidate="txtBulk" ValidationGroup="bulk"
                    Display="Dynamic" CssClass="field-error" ErrorMessage="Paste or type at least one line." />
                <asp:Button ID="btnBulk" runat="server" Text="Add these cards" CssClass="btn-secondary" OnClick="btnBulk_Click" ValidationGroup="bulk" />
            </details>
        </section>

        <%-- ===== right: the cards in this deck ===== --%>
        <section aria-labelledby="dkListTitle">
            <div class="dk-list-head">
                <h2 id="dkListTitle">Cards <span class="dk-pill"><asp:Literal ID="litListCount" runat="server" /></span></h2>
                <asp:Panel ID="pnlFilter" runat="server" CssClass="dk-filter">
                    <input type="search" id="dkCardFilter" placeholder="Filter cards" aria-label="Filter cards" />
                </asp:Panel>
            </div>
            <p class="dk-hint" id="dkDragHint">Drag <svg class="dk-ico"><use href="#dk-i-grip" /></svg> to change the order. Study mode uses this order.</p>

            <ol class="dk-cards" id="dkCards">
                <asp:Repeater ID="rptCards" runat="server" OnItemCommand="rptCards_ItemCommand">
                    <ItemTemplate>
                        <li class='<%# (int)Eval("CardId") == EditingCardId ? "dk-cardrow is-editing" : "dk-cardrow" %>' data-id='<%# Eval("CardId") %>'>
                            <span class="dk-handle" title="Drag to reorder"><svg class="dk-ico"><use href="#dk-i-grip" /></svg></span>
                            <span class="dk-num"><%# Container.ItemIndex + 1 %></span>
                            <div>
                                <p class="dk-q"><%# Server.HtmlEncode(Eval("Question").ToString()) %></p>
                                <p class="dk-a"><%# Server.HtmlEncode(Eval("Answer").ToString()) %></p>
                            </div>
                            <div class="dk-rowactions">
                                <asp:LinkButton runat="server" CommandName="EditCard" CommandArgument='<%# Eval("CardId") %>' CssClass="dk-icon"
                                    ToolTip="Edit this card" CausesValidation="false"><svg class="dk-ico"><use href="#dk-i-edit" /></svg><span class="dk-sr">Edit</span></asp:LinkButton>
                                <asp:LinkButton runat="server" CommandName="DeleteCard" CommandArgument='<%# Eval("CardId") %>' CssClass="dk-icon dk-danger"
                                    ToolTip="Delete this card" CausesValidation="false"
                                    OnClientClick="return dkConfirm(this, {title: 'Delete this card?', text: 'This cannot be undone.', ok: 'Delete card'});"><svg class="dk-ico"><use href="#dk-i-trash" /></svg><span class="dk-sr">Delete</span></asp:LinkButton>
                            </div>
                        </li>
                    </ItemTemplate>
                </asp:Repeater>
            </ol>
            <p id="dkNoMatch" class="dk-hint" hidden>No cards match that filter.</p>

            <asp:Panel ID="pnlNoCards" runat="server" CssClass="dk-nocards" Visible="false">
                <strong>No cards yet</strong>
                Write your first question on the left. Short questions with one clear answer work best.
            </asp:Panel>

            <div class="dk-orderbar" id="dkOrderBar" data-field="<%= hfOrder.ClientID %>" role="status">
                <span>You changed the order.</span>
                <button type="button" class="dk-btn-text" id="dkUndoOrder">Undo</button>
                <asp:Button ID="btnSaveOrder" runat="server" Text="Save order" OnClick="btnSaveOrder_Click" CausesValidation="false" />
                <asp:HiddenField ID="hfOrder" runat="server" />
            </div>
        </section>
    </div>

    <script src="https://cdnjs.cloudflare.com/ajax/libs/Sortable/1.15.2/Sortable.min.js"></script>
    <script src="Scripts/decks.js"></script>
</asp:Content>
