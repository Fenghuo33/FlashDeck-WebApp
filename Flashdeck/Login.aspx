<%@ Page Title="Log in - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="Login.aspx.cs" Inherits="FlashDeck.Login" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Log in</h1>
    <asp:Label ID="lblSuccess" runat="server" CssClass="success" EnableViewState="false" />
    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />

    <label for="<%= txtUsername.ClientID %>">Username</label>
    <asp:TextBox ID="txtUsername" runat="server" MaxLength="30" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtUsername" Display="Dynamic" CssClass="field-error" ErrorMessage="Username is required." />

    <label for="<%= txtPassword.ClientID %>">Password</label>
    <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" MaxLength="64" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPassword" Display="Dynamic" CssClass="field-error" ErrorMessage="Password is required." />

    <div class="form-actions">
        <asp:Button ID="btnLogin" runat="server" Text="Log in" OnClick="btnLogin_Click" />
    </div>
    <p class="muted">No account yet? <a href="Register.aspx">Register</a></p>
</asp:Content>
