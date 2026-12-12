using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Web.UI.WebControls;
using FlashDeck;

namespace FlashDeck
{
    public partial class EditProfile : System.Web.UI.Page
    {
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".gif" };
        private const int MaxPicBytes = 2 * 1024 * 1024;

        protected void Page_Load(object sender, EventArgs e)
        {
            SessionHelper.RequireLogin(this);
            if (!IsPostBack)
            {
                LoadProfile();
                if (Request.QueryString["saved"] == "1") lblSuccess.Text = "Profile updated.";
            }
        }

        private void LoadProfile()
        {
            try
            {
                int uid = SessionHelper.UserId;
                DataTable dt = DbHelper.GetTable(
                    "SELECT Username, Email, FullName, DateOfBirth, Country, ProfilePic, LastLoginAt FROM Users WHERE UserId = @id",
                    DbHelper.P("@id", uid));
                if (dt.Rows.Count != 1) return;
                DataRow r = dt.Rows[0];

                txtUsername.Text = r["Username"].ToString();
                txtEmail.Text = r["Email"].ToString();
                txtFullName.Text = r["FullName"].ToString();
                if (r["DateOfBirth"] != DBNull.Value)
                    txtDob.Text = ((DateTime)r["DateOfBirth"]).ToString("yyyy-MM-dd");
                ListItem li = ddlCountry.Items.FindByValue(r["Country"].ToString());
                if (li != null) ddlCountry.SelectedValue = li.Value;

                lblLastLogin.Text = r["LastLoginAt"] == DBNull.Value ? "never"
                    : ((DateTime)r["LastLoginAt"]).ToString("yyyy-MM-dd HH:mm");
                lblDecks.Text = Convert.ToString(DbHelper.Scalar("SELECT COUNT(*) FROM Decks WHERE OwnerId = @id", DbHelper.P("@id", uid)));
                lblUpvotes.Text = Convert.ToString(DbHelper.Scalar(
                    "SELECT COUNT(*) FROM Upvotes u JOIN Decks d ON d.DeckId = u.DeckId WHERE d.OwnerId = @id",
                    DbHelper.P("@id", uid)));

                // initial letter shown when there is no picture (also used by the preview script)
                string uname = r["Username"].ToString();
                divInitial.InnerText = uname.Length > 0 ? uname.Substring(0, 1).ToUpper() : "?";

                string pic = r["ProfilePic"].ToString();
                string fullPath = pic.Length > 0 ? Server.MapPath(pic) : null;
                if (fullPath != null && File.Exists(fullPath))
                {
                    imgPic.Src = ResolveUrl(pic) + "?v=" + File.GetLastWriteTime(fullPath).Ticks;   // new file = new URL, no stale cache
                    imgPic.Style["display"] = "block";
                    divInitial.Style["display"] = "none";
                }
                else
                {
                    imgPic.Style["display"] = "none";
                    divInitial.Style["display"] = "block";
                }
            }
            catch (Exception)
            {
                lblError.Text = "Could not load your profile.";
            }
        }

        protected void cvDob_ServerValidate(object source, ServerValidateEventArgs args)
        {
            DateTime dob;
            args.IsValid = DateTime.TryParseExact(args.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dob)
                && dob <= DateTime.Today.AddYears(-13)
                && dob >= DateTime.Today.AddYears(-120);
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            int uid = SessionHelper.UserId;
            string email = txtEmail.Text.Trim().ToLower();
            DateTime dob = DateTime.ParseExact(txtDob.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            bool changePassword = txtNew.Text.Length > 0;

            try
            {
                // email unique?
                int taken = Convert.ToInt32(DbHelper.Scalar(
                    "SELECT COUNT(*) FROM Users WHERE Email = @e AND UserId <> @id",
                    DbHelper.P("@e", email), DbHelper.P("@id", uid)));
                if (taken > 0)
                {
                    lblError.Text = "That email is already used by another account.";
                    return;
                }

                // password change: check current password first
                string salt = null, hash = null;
                if (changePassword)
                {
                    DataTable cur = DbHelper.GetTable("SELECT PasswordHash, Salt FROM Users WHERE UserId = @id", DbHelper.P("@id", uid));
                    if (cur.Rows.Count != 1 ||
                        !PasswordHelper.Verify(txtCurrent.Text, cur.Rows[0]["Salt"].ToString(), cur.Rows[0]["PasswordHash"].ToString()))
                    {
                        lblError.Text = "Current password is incorrect.";
                        return;
                    }
                    salt = PasswordHelper.NewSalt();
                    hash = PasswordHelper.Hash(txtNew.Text, salt);
                }

                // picture upload (checked before anything is saved)
                string picPath = null;
                if (fuPic.HasFile)
                {
                    string ext = Path.GetExtension(fuPic.FileName).ToLower();
                    if (Array.IndexOf(AllowedExt, ext) < 0)
                    {
                        lblError.Text = "Profile picture must be a JPG, PNG or GIF file.";
                        return;
                    }
                    if (fuPic.PostedFile.ContentLength > MaxPicBytes)
                    {
                        lblError.Text = "Profile picture must be 2 MB or smaller.";
                        return;
                    }
                    string folder = Server.MapPath("~/ProfilePic/");
                    Directory.CreateDirectory(folder);
                    foreach (string old in Directory.GetFiles(folder, uid + ".*")) File.Delete(old);
                    fuPic.SaveAs(Path.Combine(folder, uid + ext));      // file name = user id, never the uploaded name
                    picPath = "~/ProfilePic/" + uid + ext;
                }

                string sql = "UPDATE Users SET FullName = @n, Email = @e, DateOfBirth = @d, Country = @c, ProfilePic = COALESCE(@p, ProfilePic)";
                if (changePassword) sql += ", PasswordHash = @h, Salt = @s";
                sql += " WHERE UserId = @id";

                if (changePassword)
                    DbHelper.Execute(sql, DbHelper.P("@n", txtFullName.Text.Trim()), DbHelper.P("@e", email), DbHelper.P("@d", dob),
                        DbHelper.P("@c", ddlCountry.SelectedValue), DbHelper.P("@p", picPath),
                        DbHelper.P("@h", hash), DbHelper.P("@s", salt), DbHelper.P("@id", uid));
                else
                    DbHelper.Execute(sql, DbHelper.P("@n", txtFullName.Text.Trim()), DbHelper.P("@e", email), DbHelper.P("@d", dob),
                        DbHelper.P("@c", ddlCountry.SelectedValue), DbHelper.P("@p", picPath), DbHelper.P("@id", uid));

                // keep the header picture in sync, then redirect so the header and page reload fresh
                // (false + CompleteRequest so the catch below does not swallow the redirect)
                if (picPath != null) SessionHelper.SetProfilePic(picPath);
                Response.Redirect("~/EditProfile.aspx?saved=1", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception)
            {
                lblError.Text = "Something went wrong. Please try again.";
            }
        }
    }
}
