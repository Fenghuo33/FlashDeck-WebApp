<%@ Page Title="Edit profile - FlashDeck" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="True" CodeBehind="EditProfile.aspx.cs" Inherits="FlashDeck.EditProfile" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Edit profile</h1>
    <asp:Label ID="lblSuccess" runat="server" CssClass="success" EnableViewState="false" />
    <asp:Label ID="lblError" runat="server" CssClass="error" EnableViewState="false" />
    <p class="muted">Last login: <asp:Label ID="lblLastLogin" runat="server" /> &middot;
        Decks: <asp:Label ID="lblDecks" runat="server" /> &middot;
        Upvotes received: <asp:Label ID="lblUpvotes" runat="server" /></p>

    <label for="<%= fuPic.ClientID %>">Profile picture</label>
    <img id="imgPic" runat="server" class="avatar" alt="Profile picture" />
    <div id="divInitial" runat="server" class="avatar avatar-initial"></div>
    <asp:FileUpload ID="fuPic" runat="server" accept="image/png,image/jpeg,image/gif" />
    <span class="muted">JPG, PNG or GIF, up to 2 MB.</span>
    <span id="picNote" class="muted" style="display:none">Preview only, not saved yet.</span>
    <span id="picMsg" class="field-error"></span>

    <label for="<%= txtUsername.ClientID %>">Username</label>
    <asp:TextBox ID="txtUsername" runat="server" Enabled="false" />
    <span class="muted">Username cannot be changed.</span>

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

    <h2>Change password (optional)</h2>
    <p class="muted">Leave these empty to keep your current password.</p>

    <label for="<%= txtCurrent.ClientID %>">Current password</label>
    <asp:TextBox ID="txtCurrent" runat="server" TextMode="Password" MaxLength="64" />

    <label for="<%= txtNew.ClientID %>">New password</label>
    <asp:TextBox ID="txtNew" runat="server" TextMode="Password" MaxLength="64" />
    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtNew" Display="Dynamic" CssClass="field-error" ValidationExpression="^(?=.*[A-Za-z])(?=.*\d).{8,64}$" ErrorMessage="At least 8 characters, with a letter and a number." />

    <label for="<%= txtConfirm.ClientID %>">Confirm new password</label>
    <asp:TextBox ID="txtConfirm" runat="server" TextMode="Password" MaxLength="64" />
    <asp:CompareValidator runat="server" ControlToValidate="txtConfirm" ControlToCompare="txtNew" Display="Dynamic" CssClass="field-error" ErrorMessage="Passwords do not match." />

    <div class="form-actions">
        <asp:Button ID="btnSave" runat="server" Text="Save changes" OnClick="btnSave_Click" />
    </div>

    <script>
        (function () {
            var input = document.getElementById('<%= fuPic.ClientID %>');
            var img = document.getElementById('<%= imgPic.ClientID %>');
            var initial = document.getElementById('<%= divInitial.ClientID %>');
            var note = document.getElementById('picNote');
            var msg = document.getElementById('picMsg');
            var okTypes = ['image/jpeg', 'image/png', 'image/gif'];
            var maxBytes = 2 * 1024 * 1024;

            // remember what the page showed before the user picked a file
            var origSrc = img.getAttribute('src');
            var origImgDisplay = img.style.display;
            var origInitialDisplay = initial.style.display;

            function revert() {
                if (origSrc) { img.src = origSrc; } else { img.removeAttribute('src'); }
                img.style.display = origImgDisplay;
                initial.style.display = origInitialDisplay;
                note.style.display = 'none';
            }

            input.addEventListener('change', function () {
                msg.textContent = '';
                var f = input.files && input.files[0];
                if (!f) { revert(); return; }
                if (okTypes.indexOf(f.type) < 0) {
                    msg.textContent = 'Please choose a JPG, PNG or GIF file.';
                    input.value = ''; revert(); return;
                }
                if (f.size > maxBytes) {
                    msg.textContent = 'The picture must be 2 MB or smaller.';
                    input.value = ''; revert(); return;
                }
                img.src = URL.createObjectURL(f);
                img.style.display = 'block';
                initial.style.display = 'none';
                note.style.display = 'inline';
            });
        })();
    </script>
</asp:Content>
