namespace CampusLostFound;

public class MainForm : Form
{
    private readonly Panel content = new() { Dock = DockStyle.Fill, BackColor = Theme.Bg };
    private readonly List<Button> navButtons = new();

    public MainForm()
    {
        Text = "Campus Lost & Found";
        ClientSize = new Size(1150, 700);
        MinimumSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        // ----- top bar -----
        var top = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White };
        top.Controls.Add(UI.Lbl("Welcome, " + Session.FullName, 24, 10, 13, true));
        top.Controls.Add(UI.Lbl(Session.Role, 26, 38, 9, false, Theme.Muted));

        // ----- sidebar -----
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 240, BackColor = Theme.Sidebar };
        sidebar.Controls.Add(UI.Lbl("Lost & Found", 24, 26, 16, true, Color.White));
        sidebar.Controls.Add(UI.Lbl("Campus", 26, 56, 9, false, Color.FromArgb(200, 190, 255)));

        var items = new List<(string Icon, string Name)>
        {
            ("🏠", "Dashboard"),
            ("🔎", "Report Lost"),
            ("📦", "Report Found"),
            ("📋", "Browse Items"),
            ("✨", "Match Finder"),
            ("📝", "My Reports")
        };
        if (Session.IsAdmin) items.Add(("🛡", "Claim Management"));
        items.Add(("⚙", "Settings"));

        int y = 100;
        foreach (var (icon, name) in items)
        {
            var b = new Button
            {
                Text = "   " + icon + "   " + name,
                Location = new Point(0, y),
                Size = new Size(240, 46),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Theme.Sidebar,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10.5f),
                Cursor = Cursors.Hand,
                Tag = name
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (s, e) => Navigate((Button)s!);
            sidebar.Controls.Add(b);
            navButtons.Add(b);
            y += 48;
        }

        var logout = new Button
        {
            Text = "   🚪   Logout",
            Dock = DockStyle.Bottom,
            Height = 50,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(34, 22, 86),
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10.5f),
            Cursor = Cursors.Hand
        };
        logout.FlatAppearance.BorderSize = 0;
        logout.Click += (s, e) => Application.Restart();
        sidebar.Controls.Add(logout);

        // Order matters: fill first, then top bar, then sidebar
        Controls.Add(content);
        Controls.Add(top);
        Controls.Add(sidebar);

        Navigate(navButtons[0]);
    }

    private void Navigate(Button btn)
    {
        foreach (var b in navButtons) b.BackColor = Theme.Sidebar;
        btn.BackColor = Theme.SidebarActive;

        content.Controls.Clear();
        string name = (string)btn.Tag!;

        UserControl page = name switch
        {
            "Dashboard" => new DashboardPage(),
            "Report Lost" => new ReportItemPage("Lost"),
            "Report Found" => new ReportItemPage("Found"),
            "Browse Items" => new BrowsePage(),
            "Match Finder" => new MatchPage(),
            "My Reports" => new MyReportsPage(),
            "Claim Management" => new AdminPage(),
            "Settings" => new SettingsPage(),
            _ => new PlaceholderPage(name)
        };
        page.Dock = DockStyle.Fill;
        content.Controls.Add(page);
    }

    private void InitializeComponent()
    {

    }
}

// Temporary empty page - shows the page name only
public class PlaceholderPage : UserControl
{
    public PlaceholderPage(string title)
    {
        BackColor = Theme.Bg;
        Controls.Add(UI.Lbl(title, 32, 28, 20, true));
        Controls.Add(UI.Lbl("This screen will be built next.", 34, 72, 10, false, Theme.Muted));
    }
}
