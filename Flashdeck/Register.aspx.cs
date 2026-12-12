using FlashDeck;
using System;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

namespace FlashDeck
{
    public partial class Register : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Stop the browser showing a cached copy of this page when Back is pressed.
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            if (SessionHelper.IsLoggedIn) Response.Redirect("~/Default.aspx");
        }

        protected void cvDob_ServerValidate(object source, ServerValidateEventArgs args)
        {
            DateTime dob;
            args.IsValid = DateTime.TryParseExact(args.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dob)
                && dob <= DateTime.Today.AddYears(-13)
                && dob >= DateTime.Today.AddYears(-120);
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            // A stale form (reached with Back) must not create an account while someone is logged in.
            if (SessionHelper.IsLoggedIn) Response.Redirect("~/Default.aspx");

            if (!Page.IsValid) return;

            string username = txtUsername.Text.Trim();
            string email = txtEmail.Text.Trim().ToLower();
            DateTime dob = DateTime.ParseExact(txtDob.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

            try
            {
                int taken = Convert.ToInt32(DbHelper.Scalar(
                    "SELECT COUNT(*) FROM Users WHERE Username = @u OR Email = @e",
                    DbHelper.P("@u", username), DbHelper.P("@e", email)));
                if (taken > 0)
                {
                    lblError.Text = "That username or email is already registered.";
                    return;
                }

                string salt = PasswordHelper.NewSalt();
                string hash = PasswordHelper.Hash(txtPassword.Text, salt);

                // Role is never taken from the form: new accounts are always 'User'.
                DbHelper.Insert(
                    "INSERT INTO Users (Username, Email, PasswordHash, Salt, FullName, DateOfBirth, Country) " +
                    "VALUES (@u, @e, @h, @s, @n, @d, @c)",
                    DbHelper.P("@u", username), DbHelper.P("@e", email),
                    DbHelper.P("@h", hash), DbHelper.P("@s", salt),
                    DbHelper.P("@n", txtFullName.Text.Trim()), DbHelper.P("@d", dob),
                    DbHelper.P("@c", ddlCountry.SelectedValue));

                Response.Redirect("~/Login.aspx?registered=1", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
            }
        }
    }
}
