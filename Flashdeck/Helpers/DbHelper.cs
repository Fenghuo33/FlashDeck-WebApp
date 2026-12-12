using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace FlashDeck
{
    // Shared database helper. Reads the connection string named "ConnectionString" from Web.config.
    // ALWAYS pass values as parameters (@name). Never join strings into SQL.
    public static class DbHelper
    {
        private static string ConnStr
        {
            get { return ConfigurationManager.ConnectionStrings["ConnectionString"].ConnectionString; }
        }

        // Make a parameter. Null becomes DBNull so optional columns (Description, Tags) work.
        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        // SELECT that returns rows.
        public static DataTable GetTable(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        // INSERT / UPDATE / DELETE. Returns the number of rows affected.
        public static int Execute(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        // SELECT that returns a single value (e.g. COUNT). Returns null if no row.
        public static object Scalar(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = new SqlConnection(ConnStr))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                if (ps != null) cmd.Parameters.AddRange(ps);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result == DBNull.Value ? null : result;
            }
        }

        // INSERT that returns the new identity ID (e.g. the new DeckId).
        public static int Insert(string sql, params SqlParameter[] ps)
        {
            object id = Scalar(sql + "; SELECT CAST(SCOPE_IDENTITY() AS INT);", ps);
            return id == null ? 0 : Convert.ToInt32(id);
        }
    }
}
