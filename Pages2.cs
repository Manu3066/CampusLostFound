using System.Data;
using System.Data.SqlClient;

namespace CampusLostFound;

// Colors the Status column text (Open / Claimed / Returned) in any grid
public static class GridExtras
{
    public static void ColorStatus(DataGridView grid)
    {
        grid.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.Value == null) return;
            if (grid.Columns[e.ColumnIndex].Name != "Status") return;
            e.CellStyle.ForeColor = e.Value.ToString() switch
            {
                "Open" => Theme.Primary,
                "Claimed" => Color.FromArgb(235, 130, 20),
                "Returned" => Color.FromArgb(30, 160, 100),
                _ => Theme.Text
            };
        };
    }
}

// Small popup where the student explains why the item is theirs
[System.ComponentModel.DesignerCategory("Code")]
public class ClaimDialog : Form
{
    private readonly TextBox txt = new();

    public string Explanation => txt.Text.Trim();

    public ClaimDialog(string itemName)
    {
        Text = "Claim Item";
        ClientSize = new Size(460, 330);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;

        Controls.Add(UI.Lbl("Claim: " + itemName, 24, 20, 14, true));
        Controls.Add(UI.Lbl("Explain why this item belongs to you (color, marks, what is inside...)", 24, 62, 9.5f, false, Theme.Muted));

        txt.Location = new Point(24, 92);
        txt.Size = new Size(412, 150);
        txt.Multiline = true;
        txt.ScrollBars = ScrollBars.Vertical;
        txt.Font = new Font("Segoe UI", 11);
        txt.BorderStyle = BorderStyle.FixedSingle;
        txt.MaxLength = 500;
        Controls.Add(txt);

        var btn = UI.Btn("Submit Claim", 24, 262, 412, 44);
        btn.Click += (s, e) =>
        {
            if (txt.Text.Trim().Length < 10)
            {
                MessageBox.Show("Please write a few words to explain why this item is yours.");
                return;
            }
            DialogResult = DialogResult.OK;   // closes the dialog
        };
        Controls.Add(btn);
    }
}

// The claim rules + saving, used by both Browse Items and Match Finder
public static class ClaimHelper
{
    public static void Start(IWin32Window owner, int itemId)
    {
        try
        {
            var dt = DbHelper.GetTable(
                "SELECT ItemName, ItemType, Status, UserID FROM Items WHERE ItemID=@i",
                new SqlParameter("@i", itemId));

            if (dt.Rows.Count == 0) { MessageBox.Show("Item not found."); return; }
            var r = dt.Rows[0];

            if (r["ItemType"].ToString() != "Found")
            {
                MessageBox.Show("You can only claim items that were reported as FOUND.");
                return;
            }
            if (r["Status"].ToString() != "Open")
            {
                MessageBox.Show("This item is no longer open for claims.");
                return;
            }
            if ((int)r["UserID"] == Session.UserID)
            {
                MessageBox.Show("You reported this item yourself, so you cannot claim it.");
                return;
            }

            int existing = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Claims WHERE ItemID=@i AND ClaimantID=@u AND Status='Pending'",
                new SqlParameter("@i", itemId), new SqlParameter("@u", Session.UserID)));
            if (existing > 0)
            {
                MessageBox.Show("You already have a pending claim for this item.");
                return;
            }

            using var dlg = new ClaimDialog(r["ItemName"].ToString() ?? "");
            if (dlg.ShowDialog(owner) != DialogResult.OK) return;

            DbHelper.Execute(
                "INSERT INTO Claims (ItemID, ClaimantID, Explanation) VALUES (@i, @u, @x)",
                new SqlParameter("@i", itemId),
                new SqlParameter("@u", Session.UserID),
                new SqlParameter("@x", dlg.Explanation));

            MessageBox.Show("Claim submitted! The admin will review it.", "Done");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }
}

// ---------------------------------------------------------------
//  BROWSE ITEMS  (search + filters + claim)
// ---------------------------------------------------------------
public class BrowsePage : UserControl
{
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtSearch = UI.Txt(32, 116, 230);
    private readonly ComboBox cmbType = MakeCombo(278, 100, "All", "Lost", "Found");
    private readonly ComboBox cmbCat = MakeCombo(394, 140, "All", "Wallet", "Phone", "Keys", "Bag", "Books",
                                                 "ID Card", "Laptop", "Electronics", "Clothing", "Other");
    private readonly ComboBox cmbStatus = MakeCombo(550, 110, "All", "Open", "Claimed", "Returned");

    private static ComboBox MakeCombo(int x, int w, params string[] items)
    {
        var c = new ComboBox
        {
            Location = new Point(x, 116),
            Width = w,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10.5f)
        };
        c.Items.AddRange(items);
        c.SelectedIndex = 0;
        return c;
    }

    public BrowsePage()
    {
        BackColor = Theme.Bg;

        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(32, 0, 32, 24), BackColor = Theme.Bg };
        Grids.Style(grid);
        GridExtras.ColorStatus(grid);
        gridHost.Controls.Add(grid);

        var header = new Panel { Dock = DockStyle.Top, Height = 170, BackColor = Theme.Bg };
        header.Controls.Add(UI.Lbl("Browse Items", 32, 24, 20, true));
        header.Controls.Add(UI.Lbl("Search and filter every lost and found report.", 34, 62, 10, false, Theme.Muted));
        header.Controls.Add(UI.Lbl("Search by item name", 32, 92, 9, false, Theme.Muted));
        header.Controls.Add(UI.Lbl("Type", 278, 92, 9, false, Theme.Muted));
        header.Controls.Add(UI.Lbl("Category", 394, 92, 9, false, Theme.Muted));
        header.Controls.Add(UI.Lbl("Status", 550, 92, 9, false, Theme.Muted));
        header.Controls.Add(txtSearch);
        header.Controls.Add(cmbType);
        header.Controls.Add(cmbCat);
        header.Controls.Add(cmbStatus);
        header.Controls.Add(UI.Lbl("Select a row, then click Claim This Item (only FOUND items can be claimed).", 32, 148, 9, false, Theme.Muted));

        var btnClaim = UI.Btn("Claim This Item", 676, 108, 170, 40);
        btnClaim.Click += (s, e) => ClaimSelected();
        header.Controls.Add(btnClaim);

        // order matters: Fill first, then Top
        Controls.Add(gridHost);
        Controls.Add(header);

        // search again whenever a filter changes
        txtSearch.TextChanged += (s, e) => LoadData();
        cmbType.SelectedIndexChanged += (s, e) => LoadData();
        cmbCat.SelectedIndexChanged += (s, e) => LoadData();
        cmbStatus.SelectedIndexChanged += (s, e) => LoadData();

        LoadData();
    }

    private void LoadData()
    {
        try
        {
            grid.DataSource = DbHelper.GetTable(
                @"SELECT i.ItemID AS [ID], i.ItemName AS [Item], i.ItemType AS [Type], i.Category,
                         i.Location, i.ItemDate AS [Date], i.Status, i.Description,
                         u.FullName AS [Reported By]
                  FROM Items i
                  JOIN Users u ON u.UserID = i.UserID
                  WHERE i.ItemName LIKE @s
                    AND (@t = 'All' OR i.ItemType = @t)
                    AND (@c = 'All' OR i.Category = @c)
                    AND (@st = 'All' OR i.Status = @st)
                  ORDER BY i.ItemDate DESC, i.ItemID DESC",
                new SqlParameter("@s", "%" + txtSearch.Text.Trim() + "%"),
                new SqlParameter("@t", cmbType.Text),
                new SqlParameter("@c", cmbCat.Text),
                new SqlParameter("@st", cmbStatus.Text));

            if (grid.Columns.Contains("ID")) grid.Columns["ID"]!.Visible = false;
            if (grid.Columns.Contains("Date")) grid.Columns["Date"]!.DefaultCellStyle.Format = "dd MMM yyyy";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Could not load items");
        }
    }

    private void ClaimSelected()
    {
        if (grid.SelectedRows.Count == 0)
        {
            MessageBox.Show("Select an item in the table first.");
            return;
        }
        int id = Convert.ToInt32(grid.SelectedRows[0].Cells["ID"].Value);
        ClaimHelper.Start(this, id);
        LoadData();
    }
}

// ---------------------------------------------------------------
//  MATCH FINDER  (the special feature)
//  A found item is a "possible match" for a lost item when the
//  category is the same AND at least 2 more things agree:
//  location, date (within 2 days), item name.
// ---------------------------------------------------------------
public class MatchPage : UserControl
{
    public MatchPage()
    {
        BackColor = Theme.Bg;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(32, 8, 32, 24),
            BackColor = Theme.Bg
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Theme.Bg };
        header.Controls.Add(UI.Lbl("Match Finder", 32, 24, 20, true));
        header.Controls.Add(UI.Lbl(
            Session.IsAdmin ? "Possible matches between ALL lost and found reports."
                            : "Possible matches for the items YOU reported lost.",
            34, 62, 10, false, Theme.Muted));

        // order matters: Fill first, then Top
        Controls.Add(flow);
        Controls.Add(header);

        try { FindMatches(flow); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Could not search for matches"); }
    }

    private void FindMatches(FlowLayoutPanel flow)
    {
        var dt = DbHelper.GetTable(
            @"SELECT l.ItemName AS LostName, l.Location AS LostLoc, l.ItemDate AS LostDate,
                     f.ItemID AS FoundID, f.ItemName AS FoundName, f.Location AS FoundLoc,
                     f.ItemDate AS FoundDate
              FROM Items l
              JOIN Items f ON f.ItemType = 'Found' AND f.Status = 'Open' AND f.Category = l.Category
              WHERE l.ItemType = 'Lost' AND l.Status = 'Open'
                AND (@admin = 1 OR l.UserID = @u)",
            new SqlParameter("@admin", Session.IsAdmin ? 1 : 0),
            new SqlParameter("@u", Session.UserID));

        var matches = new List<(int FoundId, string Text, string Detail, string Reasons, int Percent)>();

        foreach (DataRow r in dt.Rows)
        {
            string lostName = r["LostName"].ToString() ?? "";
            string foundName = r["FoundName"].ToString() ?? "";
            string lostLoc = r["LostLoc"].ToString() ?? "";
            string foundLoc = r["FoundLoc"].ToString() ?? "";
            DateTime lostDate = (DateTime)r["LostDate"];
            DateTime foundDate = (DateTime)r["FoundDate"];

            var reasons = new List<string> { "category" };
            if (string.Equals(lostLoc.Trim(), foundLoc.Trim(), StringComparison.OrdinalIgnoreCase))
                reasons.Add("location");
            if (Math.Abs((lostDate - foundDate).TotalDays) <= 2)
                reasons.Add("date");
            if (foundName.Contains(lostName, StringComparison.OrdinalIgnoreCase) ||
                lostName.Contains(foundName, StringComparison.OrdinalIgnoreCase))
                reasons.Add("item name");

            if (reasons.Count < 3) continue;   // not similar enough

            matches.Add((
                (int)r["FoundID"],
                "A " + foundName.ToLower() + " was reported found near " + foundLoc + " on " + foundDate.ToString("dd MMM yyyy") + ".",
                "Your lost item: " + lostName + " (" + lostLoc + ", " + lostDate.ToString("dd MMM yyyy") + ")",
                "Matching: " + string.Join(", ", reasons),
                reasons.Count * 25));
        }

        if (matches.Count == 0)
        {
            flow.Controls.Add(UI.Lbl("No matches yet. Report a lost item, or check back after new found reports arrive.",
                0, 0, 11, false, Theme.Muted));
            return;
        }

        foreach (var m in matches.OrderByDescending(x => x.Percent))
        {
            var card = new RoundedPanel { Size = new Size(780, 140), Margin = new Padding(0, 0, 0, 16) };
            card.Controls.Add(UI.Lbl("✨ Possible Match Found!", 24, 14, 13, true, Theme.Primary));
            card.Controls.Add(UI.Lbl(m.Percent + "% match", 640, 16, 11, true, Color.FromArgb(30, 160, 100)));
            card.Controls.Add(UI.Lbl(m.Text, 24, 48, 10.5f, false));
            card.Controls.Add(UI.Lbl(m.Detail, 24, 76, 9.5f, false, Theme.Muted));
            card.Controls.Add(UI.Lbl(m.Reasons, 24, 102, 10, true, Color.FromArgb(30, 160, 100)));

            int foundId = m.FoundId;
            var btn = UI.Btn("Claim this item", 604, 84, 150, 38);
            btn.Click += (s, e) => ClaimHelper.Start(this, foundId);
            card.Controls.Add(btn);

            flow.Controls.Add(card);
        }
    }
}
