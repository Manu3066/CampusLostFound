using System.Data;
using System.Data.SqlClient;

namespace CampusLostFound;

// ---------------------------------------------------------------
//  MY REPORTS  (student tracks own reports + own claims)
// ---------------------------------------------------------------
public class MyReportsPage : UserControl
{
    private readonly DataGridView gridReports = new() { Dock = DockStyle.Fill };
    private readonly DataGridView gridClaims = new() { Dock = DockStyle.Fill };

    public MyReportsPage()
    {
        BackColor = Theme.Bg;
        Grids.Style(gridReports);
        Grids.Style(gridClaims);
        GridExtras.ColorStatus(gridReports);

        // --- middle: my reports
        var reportsHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32, 0, 32, 8), BackColor = Theme.Bg };
        reportsHost.Controls.Add(gridReports);
        var reportsBar = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Theme.Bg };
        reportsBar.Controls.Add(UI.Lbl("My Reports", 0, 8, 13, true));
        var btnDelete = UI.Btn("Delete Selected Report", 640, 4, 200, 36);
        btnDelete.BackColor = Color.FromArgb(220, 60, 90);
        btnDelete.Click += (s, e) => DeleteSelected();
        reportsBar.Controls.Add(btnDelete);
        reportsHost.Controls.Add(reportsBar);

        // --- bottom: my claims
        var claimsHost = new Panel { Dock = DockStyle.Bottom, Height = 250, Padding = new Padding(32, 0, 32, 16), BackColor = Theme.Bg };
        claimsHost.Controls.Add(gridClaims);
        var claimsBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Theme.Bg };
        claimsBar.Controls.Add(UI.Lbl("My Claims", 0, 6, 13, true));
        claimsHost.Controls.Add(claimsBar);

        // --- top: title
        var header = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Theme.Bg };
        header.Controls.Add(UI.Lbl("My Reports", 32, 24, 20, true));
        header.Controls.Add(UI.Lbl("Track everything you reported and every claim you made.", 34, 62, 10, false, Theme.Muted));

        // order matters: Fill first, then Bottom, then Top
        Controls.Add(reportsHost);
        Controls.Add(claimsHost);
        Controls.Add(header);

        LoadData();
    }

    private void LoadData()
    {
        try
        {
            gridReports.DataSource = DbHelper.GetTable(
                @"SELECT i.ItemID AS [ID], i.ItemName AS [Item], i.ItemType AS [Type], i.Category,
                         i.Location, i.ItemDate AS [Date], i.Status,
                         (SELECT COUNT(*) FROM Claims c WHERE c.ItemID = i.ItemID AND c.Status = 'Pending') AS [Pending Claims]
                  FROM Items i WHERE i.UserID = @u
                  ORDER BY i.CreatedAt DESC, i.ItemID DESC",
                new SqlParameter("@u", Session.UserID));
            if (gridReports.Columns.Contains("ID")) gridReports.Columns["ID"]!.Visible = false;
            if (gridReports.Columns.Contains("Date")) gridReports.Columns["Date"]!.DefaultCellStyle.Format = "dd MMM yyyy";

            gridClaims.DataSource = DbHelper.GetTable(
                @"SELECT c.ClaimID AS [ID], i.ItemName AS [Item], i.Location,
                         c.ClaimDate AS [Claimed On], c.Status AS [Claim Status]
                  FROM Claims c JOIN Items i ON i.ItemID = c.ItemID
                  WHERE c.ClaimantID = @u
                  ORDER BY c.ClaimDate DESC",
                new SqlParameter("@u", Session.UserID));
            if (gridClaims.Columns.Contains("ID")) gridClaims.Columns["ID"]!.Visible = false;
            if (gridClaims.Columns.Contains("Claimed On")) gridClaims.Columns["Claimed On"]!.DefaultCellStyle.Format = "dd MMM yyyy";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Could not load your reports");
        }
    }

    private void DeleteSelected()
    {
        if (gridReports.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select one of your reports first.");
            return;
        }
        var row = gridReports.SelectedRows[0];
        if (row.Cells["Status"].Value?.ToString() != "Open")
        {
            MessageBox.Show("Only reports with status Open can be deleted.");
            return;
        }
        if (MessageBox.Show("Delete this report?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            DbHelper.Execute("DELETE FROM Items WHERE ItemID=@i AND UserID=@u",
                new SqlParameter("@i", Convert.ToInt32(row.Cells["ID"].Value)),
                new SqlParameter("@u", Session.UserID));
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }
}

// ---------------------------------------------------------------
//  ADMIN PANEL  (Claim Management)
//  Tab 1: approve / reject claims     Tab 2: all reports
// ---------------------------------------------------------------
public class AdminPage : UserControl
{
    private readonly DataGridView gridClaims = new() { Dock = DockStyle.Fill };
    private readonly DataGridView gridItems = new() { Dock = DockStyle.Fill };

    public AdminPage()
    {
        BackColor = Theme.Bg;
        Grids.Style(gridClaims);
        Grids.Style(gridItems);
        GridExtras.ColorStatus(gridItems);

        var btnApprove = UI.Btn("Approve Claim", 0, 0, 180, 40);
        btnApprove.BackColor = Color.FromArgb(30, 160, 100);
        btnApprove.Click += (s, e) => Decide(true);

        var btnReject = UI.Btn("Reject Claim", 0, 0, 180, 40);
        btnReject.BackColor = Color.FromArgb(220, 60, 90);
        btnReject.Click += (s, e) => Decide(false);

        var btnReturned = UI.Btn("Mark as Returned", 0, 0, 180, 40);
        btnReturned.BackColor = Color.FromArgb(30, 160, 100);
        btnReturned.Click += (s, e) => MarkReturned();

        var btnDelete = UI.Btn("Delete Report", 0, 0, 180, 40);
        btnDelete.BackColor = Color.FromArgb(220, 60, 90);
        btnDelete.Click += (s, e) => DeleteItem();

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10.5f) };
        tabs.TabPages.Add(MakeTab("Claims", gridClaims, btnApprove, btnReject));
        tabs.TabPages.Add(MakeTab("All Reports", gridItems, btnReturned, btnDelete));

        var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32, 0, 32, 24), BackColor = Theme.Bg };
        host.Controls.Add(tabs);

        var header = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Theme.Bg };
        header.Controls.Add(UI.Lbl("Claim Management", 32, 24, 20, true));
        header.Controls.Add(UI.Lbl("Admin only: review claims, mark items returned and remove bad reports.", 34, 62, 10, false, Theme.Muted));

        // order matters: Fill first, then Top
        Controls.Add(host);
        Controls.Add(header);

        LoadData();
    }

    private static TabPage MakeTab(string title, DataGridView grid, params Button[] buttons)
    {
        var page = new TabPage(title)
        {
            BackColor = Color.White,
            UseVisualStyleBackColor = false,
            Padding = new Padding(12)
        };
        page.Controls.Add(grid);

        var bar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White };
        int x = 0;
        foreach (var b in buttons)
        {
            b.Location = new Point(x, 6);
            bar.Controls.Add(b);
            x += 190;
        }
        page.Controls.Add(bar);   // added last, so it docks at the top
        return page;
    }

    private void LoadData()
    {
        try
        {
            gridClaims.DataSource = DbHelper.GetTable(
                @"SELECT c.ClaimID AS [ID], i.ItemID AS [ItemID], i.ItemName AS [Item], i.Location,
                         u.FullName AS [Claimant], u.Email, c.Explanation,
                         c.ClaimDate AS [Date], c.Status
                  FROM Claims c
                  JOIN Items i ON i.ItemID = c.ItemID
                  JOIN Users u ON u.UserID = c.ClaimantID
                  ORDER BY CASE WHEN c.Status = 'Pending' THEN 0 ELSE 1 END, c.ClaimDate DESC");
            if (gridClaims.Columns.Contains("ID")) gridClaims.Columns["ID"]!.Visible = false;
            if (gridClaims.Columns.Contains("ItemID")) gridClaims.Columns["ItemID"]!.Visible = false;
            if (gridClaims.Columns.Contains("Explanation")) gridClaims.Columns["Explanation"]!.FillWeight = 220;
            if (gridClaims.Columns.Contains("Date")) gridClaims.Columns["Date"]!.DefaultCellStyle.Format = "dd MMM yyyy";

            gridItems.DataSource = DbHelper.GetTable(
                @"SELECT i.ItemID AS [ID], i.ItemName AS [Item], i.ItemType AS [Type], i.Category,
                         i.Location, i.ItemDate AS [Date], i.Status, u.FullName AS [Reported By]
                  FROM Items i JOIN Users u ON u.UserID = i.UserID
                  ORDER BY i.CreatedAt DESC, i.ItemID DESC");
            if (gridItems.Columns.Contains("ID")) gridItems.Columns["ID"]!.Visible = false;
            if (gridItems.Columns.Contains("Date")) gridItems.Columns["Date"]!.DefaultCellStyle.Format = "dd MMM yyyy";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Could not load admin data");
        }
    }

    private void Decide(bool approve)
    {
        if (gridClaims.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a claim first.");
            return;
        }
        var row = gridClaims.SelectedRows[0];
        if (row.Cells["Status"].Value?.ToString() != "Pending")
        {
            MessageBox.Show("This claim was already decided.");
            return;
        }
        int claimId = Convert.ToInt32(row.Cells["ID"].Value);
        int itemId = Convert.ToInt32(row.Cells["ItemID"].Value);

        try
        {
            if (approve)
            {
                // approve this claim, reject other pending claims on the same item, mark item Claimed
                DbHelper.Execute(
                    @"SET XACT_ABORT ON;
                      BEGIN TRAN;
                      UPDATE Claims SET Status='Approved' WHERE ClaimID=@c;
                      UPDATE Claims SET Status='Rejected' WHERE ItemID=@i AND ClaimID<>@c AND Status='Pending';
                      UPDATE Items  SET Status='Claimed'  WHERE ItemID=@i;
                      COMMIT;",
                    new SqlParameter("@c", claimId), new SqlParameter("@i", itemId));
            }
            else
            {
                DbHelper.Execute("UPDATE Claims SET Status='Rejected' WHERE ClaimID=@c",
                    new SqlParameter("@c", claimId));
            }
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }

    private void MarkReturned()
    {
        if (gridItems.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a report first.");
            return;
        }
        var row = gridItems.SelectedRows[0];
        if (row.Cells["Status"].Value?.ToString() == "Returned")
        {
            MessageBox.Show("This item is already marked as returned.");
            return;
        }
        try
        {
            DbHelper.Execute("UPDATE Items SET Status='Returned' WHERE ItemID=@i",
                new SqlParameter("@i", Convert.ToInt32(row.Cells["ID"].Value)));
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }

    private void DeleteItem()
    {
        if (gridItems.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select a report first.");
            return;
        }
        var row = gridItems.SelectedRows[0];
        string name = row.Cells["Item"].Value?.ToString() ?? "this report";
        if (MessageBox.Show("Delete \"" + name + "\" and its claims permanently?", "Confirm delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            DbHelper.Execute("DELETE FROM Items WHERE ItemID=@i",
                new SqlParameter("@i", Convert.ToInt32(row.Cells["ID"].Value)));
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }
}

// ---------------------------------------------------------------
//  SETTINGS  (edit profile + change password)
// ---------------------------------------------------------------
public class SettingsPage : UserControl
{
    private readonly TextBox txtName = UI.Txt(28, 48, 464);
    private readonly TextBox txtEmail = UI.Txt(28, 118, 464);
    private readonly TextBox txtPhone = UI.Txt(28, 188, 464);
    private readonly TextBox txtCurrent = UI.Txt(28, 360, 464, true);
    private readonly TextBox txtNew = UI.Txt(28, 430, 464, true);

    public SettingsPage()
    {
        BackColor = Theme.Bg;
        AutoScroll = true;

        Controls.Add(UI.Lbl("Settings", 32, 24, 20, true));
        Controls.Add(UI.Lbl("Update your profile and password.", 34, 62, 10, false, Theme.Muted));

        var card = new RoundedPanel { Location = new Point(32, 96), Size = new Size(520, 560) };

        card.Controls.Add(UI.Lbl("Full name", 28, 24, 10, true));
        card.Controls.Add(txtName);
        card.Controls.Add(UI.Lbl("Email (cannot be changed)", 28, 94, 10, true));
        txtEmail.ReadOnly = true;
        txtEmail.BackColor = Color.FromArgb(240, 238, 250);
        card.Controls.Add(txtEmail);
        card.Controls.Add(UI.Lbl("Phone", 28, 164, 10, true));
        card.Controls.Add(txtPhone);

        var btnSave = UI.Btn("Save Profile", 28, 236, 464, 42);
        btnSave.Click += (s, e) => SaveProfile();
        card.Controls.Add(btnSave);

        card.Controls.Add(UI.Lbl("Change password", 28, 304, 13, true, Theme.Primary));
        card.Controls.Add(UI.Lbl("Current password", 28, 336, 10, true));
        card.Controls.Add(txtCurrent);
        card.Controls.Add(UI.Lbl("New password (min 6 characters)", 28, 406, 10, true));
        card.Controls.Add(txtNew);

        var btnPass = UI.Btn("Change Password", 28, 488, 464, 42);
        btnPass.Click += (s, e) => ChangePassword();
        card.Controls.Add(btnPass);

        Controls.Add(card);

        try
        {
            var dt = DbHelper.GetTable("SELECT FullName, Email, Phone FROM Users WHERE UserID=@u",
                new SqlParameter("@u", Session.UserID));
            if (dt.Rows.Count > 0)
            {
                txtName.Text = dt.Rows[0]["FullName"].ToString();
                txtEmail.Text = dt.Rows[0]["Email"].ToString();
                txtPhone.Text = dt.Rows[0]["Phone"].ToString();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Could not load profile");
        }
    }

    private void SaveProfile()
    {
        if (txtName.Text.Trim() == "")
        {
            MessageBox.Show("Name cannot be empty.");
            return;
        }
        try
        {
            DbHelper.Execute("UPDATE Users SET FullName=@n, Phone=@p WHERE UserID=@u",
                new SqlParameter("@n", txtName.Text.Trim()),
                new SqlParameter("@p", txtPhone.Text.Trim()),
                new SqlParameter("@u", Session.UserID));
            Session.FullName = txtName.Text.Trim();
            MessageBox.Show("Profile saved. The welcome name updates next time you log in.", "Done");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }

    private void ChangePassword()
    {
        if (txtNew.Text.Length < 6)
        {
            MessageBox.Show("New password must be at least 6 characters.");
            return;
        }
        try
        {
            int ok = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Users WHERE UserID=@u AND PasswordHash=@h",
                new SqlParameter("@u", Session.UserID),
                new SqlParameter("@h", DbHelper.Hash(txtCurrent.Text))));
            if (ok == 0)
            {
                MessageBox.Show("Current password is wrong.");
                return;
            }

            DbHelper.Execute("UPDATE Users SET PasswordHash=@h WHERE UserID=@u",
                new SqlParameter("@h", DbHelper.Hash(txtNew.Text)),
                new SqlParameter("@u", Session.UserID));
            txtCurrent.Clear();
            txtNew.Clear();
            MessageBox.Show("Password changed!", "Done");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }
}
