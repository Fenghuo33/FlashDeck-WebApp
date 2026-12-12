<%@ Page Language="C#" %>
<script runat="server">
    protected void Page_Load(object sender, EventArgs e)
    {
        FlashDeck.SessionHelper.Logout();
        Response.Redirect("~/Default.aspx");
    }
</script>
