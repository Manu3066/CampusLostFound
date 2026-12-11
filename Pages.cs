using System.Data;
using System.Data.SqlClient;
using System.Drawing.Drawing2D;

namespace CampusLostFound;

// A white card with rounded corners (used on many screens)
public class RoundedPanel : Panel
{
    public int Radius { get; set; } = 16;
    public Color Fill { get; set; } = Color.White;

    public RoundedPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int d = Radius * 2;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        using var br = new SolidBrush(Fill);
        e.Graphics.FillPath(br, path);
        using var pen = new Pen(Color.FromArgb(230, 226, 250));
        e.Graphics.DrawPath(pen, path);
    }
}

// Gives every DataGridView the same clean purple style
public static class Grids
{
    public static void Style(DataGridView g)
    {
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.MultiSelect = false;
        g.RowHeadersVisible = false;
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = Color.White;
        g.GridColor = Color.FromArgb(235, 232, 250);
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 38;
        g.ColumnHeadersDefaultCellStyle.BackColor = Theme.Primary;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Primary;
        g.RowTemplate.Height = 34;
        g.DefaultCellStyle.Font = new Font("Segoe UI", 10);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(230, 224, 255);
        g.DefaultCellStyle.SelectionForeColor = Theme.Text;
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 249, 255);
    }
}

// ---------------------------------------------------------------
//  DASHBOARD  (stat cards + recent reports + admin shortcut)
// ---------------------------------------------------------------
public class DashboardPage : UserControl
{
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly Label lblLost;
    private readonly Label lblFound;
    private readonly Label lblReturned;
    private readonly Label lblPending;

    public DashboardPage()
    {
        BackColor = Theme.Bg;

        // bottom part: the table of recent reports
        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32, 0, 32, 24), BackColor = Theme.Bg };
        Grids.Style(grid);
        GridExtras.ColorStatus(grid);
        gridHost.Controls.Add(grid);

        // top part: title + 4 stat cards
        var header = new Panel { Dock = DockStyle.Top, Height = 250, BackColor = Theme.Bg };
        header.Controls.Add(UI.Lbl("Dashboard", 32, 24, 20, true));
        header.Controls.Add(UI.Lbl("Here is what is happening on campus today.", 34, 62, 10, false, Theme.Muted));
        header.Controls.Add(UI.Lbl("Recent Reports", 32, 206, 13, true));

        lblLost = AddCard(header, 32, "Total Lost Items", Color.FromArgb(220, 60, 90));
        lblFound = AddCard(header, 247, "Total Found Items", Theme.Primary);
        lblReturned = AddCard(header, 462, "Items Returned", Color.FromArgb(30, 160, 100));
        lblPending = AddCard(header, 677, "Pending Claims", Color.FromArgb(235, 130, 20));

        // admin shortcut: mark the selected report as returned
        if (Session.IsAdmin)
        {
            var btn = UI.Btn("Mark Selected as Returned", 620, 200, 220, 36);
            btn.BackColor = Color.FromArgb(30, 160, 100);
            btn.Click += (s, e) => MarkReturned();
            header.Controls.Add(btn);
        }

        // order matters: Fill first, then Top
        Controls.Add(gridHost);
        Controls.Add(header);

        LoadData();
    }

    private static Label AddCard(Panel parent, int x, string caption, Color color)
    {
        var card = new RoundedPanel { Location = new Point(x, 96), Size = new Size(200, 96) };
        var value = UI.Lbl("0", 18, 10, 26, true, color);
        card.Controls.Add(value);
        card.Controls.Add(UI.Lbl(caption, 20, 58, 10, false, Theme.Muted));
        parent.Controls.Add(card);
        return value;
    }

    private static int Count(string sql) => Convert.ToInt32(DbHelper.Scalar(sql));

    private void LoadData()
    {
        try
        {
            lblLost.Text = Count("SELECT COUNT(*) FROM Items WHERE ItemType='Lost'").ToString();
            lblFound.Text = Count("SELECT COUNT(*) FROM Items WHERE ItemType='Found'").ToString();
            lblReturned.Text = Count("SELECT COUNT(*) FROM Items WHERE Status='Returned'").ToString();
            lblPending.Text = Count("SELECT COUNT(*) FROM Claims WHERE Status='Pending'").ToString();

            grid.DataSource = DbHelper.GetTable(
                @"SELECT TOP 10 ItemID AS [ID], ItemName AS [Item], ItemType AS [Type], Category,
                         Location, ItemDate AS [Date], Status
                  FROM Items ORDER BY CreatedAt DESC, ItemID DESC");
            if (grid.Columns.Contains("ID")) grid.Columns["ID"]!.Visible = false;
            if (grid.Columns.Contains("Date")) grid.Columns["Date"]!.DefaultCellStyle.Format = "dd MMM yyyy";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Could not load dashboard");
        }
    }

    private void MarkReturned()
    {
        if (grid.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a report in the table first.");
            return;
        }
        var row = grid.SelectedRows[0];
        if (row.Cells["Status"].Value?.ToString() == "Returned")
        {
            MessageBox.Show("This item is already marked as returned.");
            return;
        }
        try
        {
            DbHelper.Execute("UPDATE Items SET Status='Returned' WHERE ItemID=@i",
                new SqlParameter("@i", Convert.ToInt32(row.Cells["ID"].Value)));
            LoadData();   // refreshes the cards and the table
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }
}

// ---------------------------------------------------------------
//  REPORT LOST / REPORT FOUND  (same form, type = "Lost" or "Found")
//  After a LOST report is saved, we instantly look for a match.
// ---------------------------------------------------------------
public class ReportItemPage : UserControl
{
    private readonly string type;
    private readonly Font inputFont = new Font("Segoe UI", 11);

    private readonly TextBox txtName = UI.Txt(28, 48, 260);
    private readonly ComboBox cmbCategory = new();
    private readonly ComboBox cmbLocation = new();
    private readonly DateTimePicker dtp = new();
    private readonly TextBox txtContact = UI.Txt(28, 188, 544);
    private readonly TextBox txtDesc = new();

    public ReportItemPage(string type)
    {
        this.type = type;
        bool lost = type == "Lost";
        BackColor = Theme.Bg;
        AutoScroll = true;

        Controls.Add(UI.Lbl(lost ? "Report a Lost Item" : "Report a Found Item", 32, 24, 20, true));
        Controls.Add(UI.Lbl(
            lost ? "Tell us what you lost. We will check if someone has found it."
                 : "Thank you for helping! Describe what you found and where.",
            34, 62, 10, false, Theme.Muted));

        var card = new RoundedPanel { Location = new Point(32, 96), Size = new Size(600, 440) };

        // --- row 1: name + category
        card.Controls.Add(UI.Lbl("Item name *", 28, 24, 10, true));
        txtName.MaxLength = 100;
        card.Controls.Add(txtName);

        card.Controls.Add(UI.Lbl("Category *", 312, 24, 10, true));
        cmbCategory.Location = new Point(312, 48);
        cmbCategory.Width = 260;
        cmbCategory.Font = inputFont;
        cmbCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbCategory.Items.AddRange(new object[]
            { "Wallet", "Phone", "Keys", "Bag", "Books", "ID Card", "Laptop", "Electronics", "Clothing", "Other" });
        card.Controls.Add(cmbCategory);

        // --- row 2: location + date
        card.Controls.Add(UI.Lbl(lost ? "Where did you lose it? *" : "Where did you find it? *", 28, 94, 10, true));
        cmbLocation.Location = new Point(28, 118);
        cmbLocation.Width = 260;
        cmbLocation.Font = inputFont;
        cmbLocation.DropDownStyle = ComboBoxStyle.DropDown;   // can pick OR type
        cmbLocation.Items.AddRange(new object[]
            { "College Canteen", "Library", "Classroom", "Computer Lab", "Hostel", "Playground", "Parking", "Main Gate", "Auditorium" });
        card.Controls.Add(cmbLocation);

        card.Controls.Add(UI.Lbl(lost ? "Date lost *" : "Date found *", 312, 94, 10, true));
        dtp.Location = new Point(312, 118);
        dtp.Width = 260;
        dtp.Font = inputFont;
        dtp.Format = DateTimePickerFormat.Long;
        dtp.MaxDate = DateTime.Today;
        card.Controls.Add(dtp);

        // --- row 3: contact
        card.Controls.Add(UI.Lbl("Contact details (phone or email) *", 28, 164, 10, true));
        card.Controls.Add(txtContact);

        // --- row 4: description
        card.Controls.Add(UI.Lbl(
            lost ? "Description (color, brand, marks)"
                 : "Description (leave out one secret detail so the real owner can prove it)",
            28, 234, 10, true));
        txtDesc.Location = new Point(28, 258);
        txtDesc.Size = new Size(544, 90);
        txtDesc.Multiline = true;
        txtDesc.ScrollBars = ScrollBars.Vertical;
        txtDesc.Font = inputFont;
        txtDesc.BorderStyle = BorderStyle.FixedSingle;
        txtDesc.MaxLength = 500;
        card.Controls.Add(txtDesc);

        var btn = UI.Btn(lost ? "Submit Lost Report" : "Submit Found Report", 28, 372, 544, 46);
        btn.Click += (s, e) => Submit();
        card.Controls.Add(btn);

        Controls.Add(card);

        // pre-fill contact with the user's phone number
        try
        {
            txtContact.Text = DbHelper.Scalar("SELECT Phone FROM Users WHERE UserID=@u",
                new SqlParameter("@u", Session.UserID))?.ToString() ?? "";
        }
        catch { /* not important */ }
    }

    private void Submit()
    {
        if (txtName.Text.Trim() == "" || cmbCategory.SelectedIndex < 0 ||
            cmbLocation.Text.Trim() == "" || txtContact.Text.Trim() == "")
        {
            MessageBox.Show("Please fill item name, category, location and contact details.", "Missing details");
            return;
        }

        // remember the values before the form is cleared (needed for the match check)
        string name = txtName.Text.Trim();
        string category = cmbCategory.Text;
        string location = cmbLocation.Text.Trim();
        DateTime date = dtp.Value.Date;

        try
        {
            DbHelper.Execute(
                @"INSERT INTO Items (ItemName, Category, Description, Location, ItemDate, ItemType, ContactInfo, UserID)
                  VALUES (@n, @c, @d, @l, @dt, @t, @ct, @u)",
                new SqlParameter("@n", name),
                new SqlParameter("@c", category),
                new SqlParameter("@d", txtDesc.Text.Trim()),
                new SqlParameter("@l", location),
                new SqlParameter("@dt", date),
                new SqlParameter("@t", type),
                new SqlParameter("@ct", txtContact.Text.Trim()),
                new SqlParameter("@u", Session.UserID));

            MessageBox.Show("Your " + type.ToLower() + " report was submitted successfully!", "Done");

            txtName.Clear();
            txtDesc.Clear();
            cmbCategory.SelectedIndex = -1;
            cmbLocation.Text = "";
            dtp.Value = DateTime.Today;

            // instant Match Finder check (lost reports only)
            if (type == "Lost") CheckForMatch(name, category, location, date);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }

    // Same rule as the Match Finder page: same category + at least 2 of
    // (same location, date within 2 days, similar item name)
    private static void CheckForMatch(string name, string category, string location, DateTime date)
    {
        try
        {
            var dt = DbHelper.GetTable(
                @"SELECT TOP 1 f.ItemName, f.Location, f.ItemDate
                  FROM Items f
                  WHERE f.ItemType = 'Found' AND f.Status = 'Open' AND f.Category = @c
                    AND ( (CASE WHEN f.Location = @l THEN 1 ELSE 0 END)
                        + (CASE WHEN ABS(DATEDIFF(day, f.ItemDate, @d)) <= 2 THEN 1 ELSE 0 END)
                        + (CASE WHEN f.ItemName LIKE '%' + @n + '%' OR @n LIKE '%' + f.ItemName + '%' THEN 1 ELSE 0 END)
                        ) >= 2
                  ORDER BY f.ItemDate DESC",
                new SqlParameter("@c", category),
                new SqlParameter("@l", location),
                new SqlParameter("@d", date),
                new SqlParameter("@n", name));

            if (dt.Rows.Count == 0) return;

            var r = dt.Rows[0];
            MessageBox.Show(
                "A " + r["ItemName"].ToString()!.ToLower() + " was reported found near " + r["Location"] +
                " on " + ((DateTime)r["ItemDate"]).ToString("dd MMM yyyy") + ".\n\n" +
                "Open Match Finder from the sidebar to see the details and claim it.",
                "Possible Match Found!", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch
        {
            // the report is already saved; a failed match check must not bother the user
        }
    }
}
