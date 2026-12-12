<%@ Page Title="Register - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="Register.aspx.cs" Inherits="FlashDeck.Register" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Create an account</h1>
    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />

    <label for="<%= txtUsername.ClientID %>">Username</label>
    <asp:TextBox ID="txtUsername" runat="server" MaxLength="30" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtUsername" Display="Dynamic" CssClass="field-error" ErrorMessage="Username is required." />
    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtUsername" Display="Dynamic" CssClass="field-error" ValidationExpression="^[A-Za-z0-9_]{3,30}$" ErrorMessage="Use 3-30 letters, numbers or underscores." />

    <label for="<%= txtFullName.ClientID %>">Full name</label>
    <asp:TextBox ID="txtFullName" runat="server" MaxLength="100" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtFullName" Display="Dynamic" CssClass="field-error" ErrorMessage="Full name is required." />

    <label for="<%= txtEmail.ClientID %>">Email</label>
    <asp:TextBox ID="txtEmail" runat="server" MaxLength="100" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEmail" Display="Dynamic" CssClass="field-error" ErrorMessage="Email is required." />
    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtEmail" Display="Dynamic" CssClass="field-error" ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" ErrorMessage="Enter a valid email address." />

    <label for="<%= txtDob.ClientID %>">Date of birth</label>
    <asp:TextBox ID="txtDob" runat="server" TextMode="Date" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtDob" Display="Dynamic" CssClass="field-error" ErrorMessage="Date of birth is required." />
    <asp:CustomValidator runat="server" ControlToValidate="txtDob" Display="Dynamic" CssClass="field-error" OnServerValidate="cvDob_ServerValidate" ErrorMessage="Enter a valid date of birth (you must be at least 13)." />

    <label for="<%= ddlCountry.ClientID %>">Country</label>
    <asp:DropDownList ID="ddlCountry" runat="server">
        <asp:ListItem Value="" Text="Select country" />
        <asp:ListItem>Malaysia</asp:ListItem>
        <asp:ListItem>Singapore</asp:ListItem>
        <asp:ListItem>Indonesia</asp:ListItem>
        <asp:ListItem>Thailand</asp:ListItem>
        <asp:ListItem>Philippines</asp:ListItem>
        <asp:ListItem>Vietnam</asp:ListItem>
        <asp:ListItem>India</asp:ListItem>
        <asp:ListItem>China</asp:ListItem>
        <asp:ListItem>Japan</asp:ListItem>
        <asp:ListItem>South Korea</asp:ListItem>
        <asp:ListItem>Australia</asp:ListItem>
        <asp:ListItem>United Kingdom</asp:ListItem>
        <asp:ListItem>United States</asp:ListItem>
        <asp:ListItem>Canada</asp:ListItem>
        <asp:ListItem>Other</asp:ListItem>  
    </asp:DropDownList>
    <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlCountry" InitialValue="" Display="Dynamic" CssClass="field-error" ErrorMessage="Select your country." />

    <label for="<%= txtPassword.ClientID %>">Password</label>
    <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" MaxLength="64" />
    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPassword" Display="Dynamic" CssClass="field-error" ErrorMessage="Password is required." />
    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtPassword" Display="Dynamic" CssClass="field-error" ValidationExpression="^(?=.*[A-Za-z])(?=.*\d).{8,64}$" ErrorMessage="At least 8 characters, with a letter and a number." />

    <label for="<%= txtConfirm.ClientID %>">Confirm password</label>
    <asp:TextBox ID="txtConfirm" runat="server" TextMode="Password" MaxLength="64" />
    <asp:CompareValidator runat="server" ControlToValidate="txtConfirm" ControlToCompare="txtPassword" Display="Dynamic" CssClass="field-error" ErrorMessage="Passwords do not match." />

    <div class="form-actions">
        <asp:Button ID="btnRegister" runat="server" Text="Register" OnClick="btnRegister_Click" />
    </div>
    <p class="muted">Already have an account? <a href="Login.aspx">Log in</a></p>
</asp:Content>
