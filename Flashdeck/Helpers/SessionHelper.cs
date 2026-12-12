using System.Web;
using System.Web.UI;

namespace FlashDeck
{
    // Wraps the agreed session keys: userId (int), username (string), role ("User" or "Admin"),
    // profilePic (string path or null).
    public static class SessionHelper
    {
        private static System.Web.SessionState.HttpSessionState S { get { return HttpContext.Current.Session; } }

        public static bool IsLoggedIn { get { return S["userId"] != null; } }
        public static bool IsAdmin { get { return IsLoggedIn && (S["role"] as string) == "Admin"; } }

        // Only read after checking IsLoggedIn / calling RequireLogin.
        public static int UserId { get { return (int)S["userId"]; } }
        public static string Username { get { return S["username"] as string; } }

        // "~/ProfilePic/5.png" style path, or null when the user has no picture.
        public static string ProfilePic { get { return S["profilePic"] as string; } }

        // Call once after a successful login.
        public static void SetLogin(int userId, string username, string role)
        {
            S["userId"] = userId;
            S["username"] = username;
            S["role"] = role;
        }

        public static void SetProfilePic(string path)
        {
            S["profilePic"] = path;
        }

        public static void Logout()
        {
            S.Clear();
            S.Abandon();
        }

        // First line of Page_Load (or the start of a button handler) on pages that need a logged-in user.
        // Sends the visitor to Login and remembers where they were, so Login can bring them back.
        public static void RequireLogin(Page page)
        {
            if (!IsLoggedIn) RedirectToLogin(page);
        }

        // First line of Page_Load on admin pages.
        public static void RequireAdmin(Page page)
        {
            if (!IsLoggedIn) RedirectToLogin(page);
            else if (!IsAdmin) page.Response.Redirect("~/Default.aspx");
        }

        private static void RedirectToLogin(Page page)
        {
            page.Response.Redirect("~/Login.aspx?returnUrl=" + HttpUtility.UrlEncode(page.Request.RawUrl));
        }

        // True only for a path on THIS site, like "/Study.aspx?deckId=3".
        // Rejects full URLs (http://...), "//host", "/\host", "javascript:" and anything with line breaks,
        // so the returnUrl parameter cannot be used to send people to another website.
        public static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            if (url[0] != '/') return false;
            if (url.Length > 1 && (url[1] == '/' || url[1] == '\\')) return false;
            if (url.IndexOf('\\') >= 0) return false;
            foreach (char c in url)
            {
                if (c < 32 || c == 127) return false;
            }
            return true;
        }

        // Returns the url if it is local, otherwise the fallback (for example "~/Default.aspx").
        public static string SafeReturnUrl(string url, string fallback)
        {
            return IsLocalUrl(url) ? url : fallback;
        }
    }
}