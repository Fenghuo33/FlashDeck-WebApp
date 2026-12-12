<%@ Page Title="Admin - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="Admin.aspx.cs" Inherits="FlashDeck.Admin" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Decks waiting for approval</h1>
    <asp:Label ID="lblMessage" runat="server" CssClass="success" EnableViewState="false" />
    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />
    <asp:Label ID="lblEmpty" runat="server" CssClass="muted" Text="No decks are waiting for approval." Visible="false" />

    <asp:GridView ID="gvPending" runat="server" AutoGenerateColumns="false" CssClass="grid"
        GridLines="None" DataKeyNames="DeckId" OnRowCommand="gvPending_RowCommand">
        <Columns>
            <asp:BoundField DataField="Title" HeaderText="Title" />
            <asp:BoundField DataField="Username" HeaderText="Owner" />
            <asp:BoundField DataField="Tags" HeaderText="Tags" />
            <asp:BoundField DataField="CardCount" HeaderText="Cards" />
            <asp:BoundField DataField="CreatedAt" HeaderText="Created" DataFormatString="{0:yyyy-MM-dd}" />
            <asp:TemplateField>
                <ItemTemplate>
                    <asp:LinkButton runat="server" Text="View cards" CommandName="ViewCards" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false" />
                    &nbsp;|&nbsp;
                    <asp:LinkButton runat="server" Text="Approve" CommandName="Approve" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false" />
                    &nbsp;|&nbsp;
                    <asp:LinkButton runat="server" Text="Reject" CommandName="Reject" CommandArgument='<%# Eval("DeckId") %>' CausesValidation="false"
                        OnClientClick="return confirm('Reject this deck?');" />
                </ItemTemplate>
            </asp:TemplateField>
        </Columns>
    </asp:GridView>

    <asp:Panel ID="pnlCards" runat="server" Visible="false">
        <h2>Cards in: <asp:Label ID="lblDeckTitle" runat="server" /></h2>
        <asp:GridView ID="gvCards" runat="server" AutoGenerateColumns="false" CssClass="grid" GridLines="None">
            <Columns>
                <asp:BoundField DataField="Question" HeaderText="Question" />
                <asp:BoundField DataField="Answer" HeaderText="Answer" />
            </Columns>
        </asp:GridView>
    </asp:Panel>

    <hr />
    <h1>Users</h1>
    <asp:Label ID="lblUserMsg" runat="server" CssClass="success" EnableViewState="false" />
    <asp:Label ID="lblUserError" runat="server" CssClass="error" EnableViewState="false" />
    <asp:Panel ID="pnlSearch" runat="server" DefaultButton="btnSearch" CssClass="searchrow">
        <asp:TextBox ID="txtSearch" runat="server" MaxLength="100" placeholder="Search username, email or name" />
        <asp:DropDownList ID="ddlRole" runat="server">
            <asp:ListItem Value="" Text="All roles" />
            <asp:ListItem Value="Admin" Text="Admin" />
            <asp:ListItem Value="User" Text="User" />
        </asp:DropDownList>
        <asp:DropDownList ID="ddlStatus" runat="server">
            <asp:ListItem Value="" Text="All statuses" />
            <asp:ListItem Value="Active" Text="Active" />
            <asp:ListItem Value="Deactivated" Text="Deactivated" />
            <asp:ListItem Value="Locked" Text="Locked" />
        </asp:DropDownList>
        <asp:Button ID="btnSearch" runat="server" Text="Search" OnClick="btnSearch_Click" CausesValidation="false" />
        <asp:Button ID="btnClear" runat="server" Text="Clear" CssClass="btn-secondary" OnClick="btnClear_Click" CausesValidation="false" />
    </asp:Panel>
    <asp:Label ID="lblCount" runat="server" CssClass="muted" EnableViewState="false" />

    <asp:GridView ID="gvUsers" runat="server" AutoGenerateColumns="false" CssClass="grid"
        GridLines="None" DataKeyNames="UserId" OnRowCommand="gvUsers_RowCommand"
        AllowPaging="true" PageSize="10" OnPageIndexChanging="gvUsers_PageIndexChanging"
        AllowSorting="true" OnSorting="gvUsers_Sorting"
        EmptyDataText="No users match your search.">
        <Columns>
            <asp:BoundField DataField="Username" HeaderText="Username" SortExpression="Username" />
            <asp:BoundField DataField="Email" HeaderText="Email" />
            <asp:BoundField DataField="Role" HeaderText="Role" />
            <asp:TemplateField HeaderText="Active">
                <ItemTemplate><%# (bool)Eval("IsActive") ? "Yes" : "No" %></ItemTemplate>
            </asp:TemplateField>
            <asp:TemplateField HeaderText="Locked">
                <ItemTemplate><%# Convert.ToInt32(Eval("IsLocked")) == 1 ? "Yes" : "No" %></ItemTemplate>
            </asp:TemplateField>
            <asp:BoundField DataField="LastLoginAt" HeaderText="Last login" SortExpression="LastLoginAt" DataFormatString="{0:yyyy-MM-dd HH:mm}" NullDisplayText="Never" />
            <asp:TemplateField>
                <ItemTemplate>
                    <asp:LinkButton runat="server" CommandName="ToggleRole" CommandArgument='<%# Eval("UserId") %>' CausesValidation="false"
                        Text='<%# (string)Eval("Role") == "Admin" ? "Make user" : "Make admin" %>'
                        OnClientClick="return confirm('Change this user\'s role?');" />
                    &nbsp;|&nbsp;
                    <asp:LinkButton runat="server" CommandName="ToggleActive" CommandArgument='<%# Eval("UserId") %>' CausesValidation="false"
                        Text='<%# (bool)Eval("IsActive") ? "Deactivate" : "Activate" %>' />
                    <asp:LinkButton runat="server" CommandName="Unlock" CommandArgument='<%# Eval("UserId") %>' CausesValidation="false"
                        Text="&nbsp;|&nbsp;Unlock" Visible='<%# Convert.ToInt32(Eval("IsLocked")) == 1 %>' />
                </ItemTemplate>
            </asp:TemplateField>
        </Columns>
        <PagerStyle CssClass="pager" />
    </asp:GridView>
</asp:Content>
