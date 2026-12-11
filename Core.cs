using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace CampusLostFound;

// Colors used everywhere (purple / blue accents, white background)
public static class Theme
{
    public static readonly Color Primary = Color.FromArgb(108, 76, 230);
    public static readonly Color Sidebar = Color.FromArgb(46, 32, 110);
    public static readonly Color SidebarActive = Color.FromArgb(108, 76, 230);
    public static readonly Color Bg = Color.FromArgb(246, 245, 255);
    public static readonly Color Text = Color.FromArgb(40, 40, 60);
    public static readonly Color Muted = Color.FromArgb(120, 120, 145);
}

// Remembers who is logged in
public static class Session
{
    public static int UserID;
    public static string FullName = "";
    public static string Role = "Student";
    public static bool IsAdmin => Role == "Admin";
}

// All database work goes through here (ADO.NET)
public static class DbHelper
{
    public const string ConnStr =
        @"Server=(localdb)\MSSQLLocalDB;Database=LostFoundDB;Trusted_Connection=True;";

    public static DataTable GetTable(string sql, params SqlParameter[] ps)
    {
        using var con = new SqlConnection(ConnStr);
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddRange(ps);
        using var da = new SqlDataAdapter(cmd);
        var dt = new DataTable();
        da.Fill(dt);
        return dt;
    }

    public static int Execute(string sql, params SqlParameter[] ps)
    {
        using var con = new SqlConnection(ConnStr);
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddRange(ps);
        con.Open();
        return cmd.ExecuteNonQuery();
    }

    public static object? Scalar(string sql, params SqlParameter[] ps)
    {
        using var con = new SqlConnection(ConnStr);
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddRange(ps);
        con.Open();
        return cmd.ExecuteScalar();
    }

    // SHA-256 hex (uppercase) - matches the admin/student rows in the SQL script
    public static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}

// Small helpers so every screen looks the same
public static class UI
{
    public static Label Lbl(string text, int x, int y, float size = 10, bool bold = false, Color? color = null)
        => new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            UseMnemonic = false,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color ?? Theme.Text,
            BackColor = Color.Transparent
        };

    public static TextBox Txt(int x, int y, int w, bool password = false)
        => new TextBox
        {
            Location = new Point(x, y),
            Width = w,
            Font = new Font("Segoe UI", 11),
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = password
        };

    public static Button Btn(string text, int x, int y, int w, int h = 42)
    {
        var b = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, h),
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Primary,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }
}
