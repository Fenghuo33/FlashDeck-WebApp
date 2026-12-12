using FlashDeck;
using System;
using System.Data;
using System.Web;

namespace FlashDeck
{
    public partial class Login : System.Web.UI.Page
    {
        private const int MaxAttempts = 5;
        private const int LockMinutes = 10;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Stop the browser showing a cached copy of this page when Back is pressed.
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

            // Redirect only on a normal visit. A submitted form must still be processed,
            // so someone can switch accounts from a stale Login page.
            if (!IsPostBack && SessionHelper.IsLoggedIn)
                Response.Redirect(SessionHelper.SafeReturnUrl(Request.QueryString["returnUrl"], "~/Default.aspx"));

            if (!IsPostBack && Request.QueryString["registered"] == "1")
            {
                lblSuccess.Text = "Account created. Please log in.";
            }
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            DataRow user;
            try
            {
                DataTable dt = DbHelper.GetTable(
                    "SELECT UserId, Username, PasswordHash, Salt, Role, IsActive, FailedLogins, LockedUntil, ProfilePic " +
                    "FROM Users WHERE Username = @u",
                    DbHelper.P("@u", txtUsername.Text.Trim()));
                if (dt.Rows.Count != 1)
                {
                    lblError.Text = "Invalid username or password.";
                    return;
                }
                user = dt.Rows[0];

                int uid = (int)user["UserId"];

                // 1. locked?
                if (user["LockedUntil"] != DBNull.Value && (DateTime)user["LockedUntil"] > DateTime.Now)
                {
                    int mins = (int)Math.Ceiling(((DateTime)user["LockedUntil"] - DateTime.Now).TotalMinutes);
                    lblError.Text = "Too many failed attempts. Try again in " + mins + " minute(s).";
                    return;
                }

                // 2. wrong password -> count the failure, lock at the limit
                if (!PasswordHelper.Verify(txtPassword.Text, user["Salt"].ToString(), user["PasswordHash"].ToString()))
                {
                    int fails = (int)user["FailedLogins"] + 1;
                    if (fails >= MaxAttempts)
                    {
                        DbHelper.Execute("UPDATE Users SET FailedLogins = 0, LockedUntil = DATEADD(MINUTE, @m, GETDATE()) WHERE UserId = @id",
                            DbHelper.P("@m", LockMinutes), DbHelper.P("@id", uid));
                    }
                    else
                    {
                        DbHelper.Execute("UPDATE Users SET FailedLogins = @f WHERE UserId = @id",
                            DbHelper.P("@f", fails), DbHelper.P("@id", uid));
                    }
                    lblError.Text = "Invalid username or password.";
                    return;
                }

                // 3. correct password but deactivated
                if (!(bool)user["IsActive"])
                {
                    lblError.Text = "This account has been deactivated. Please contact an administrator.";
                    return;
                }

                // 4. success
                DbHelper.Execute("UPDATE Users SET FailedLogins = 0, LockedUntil = NULL, LastLoginAt = GETDATE() WHERE UserId = @id",
                    DbHelper.P("@id", uid));
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
                return;
            }

            string role = user["Role"].ToString();
            Session.Clear();
            SessionHelper.SetLogin((int)user["UserId"], user["Username"].ToString(), role);
            SessionHelper.SetProfilePic(user["ProfilePic"] == DBNull.Value ? null : user["ProfilePic"].ToString());

            // Back to the page they were trying to reach; otherwise the usual landing page.
            string fallback = role == "Admin" ? "~/Admin.aspx" : "~/MyDecks.aspx";
            Response.Redirect(SessionHelper.SafeReturnUrl(Request.QueryString["returnUrl"], fallback));
        }
    }
}