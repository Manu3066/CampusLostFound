using System.Data.SqlClient;

namespace CampusLostFound;

public class LoginForm : Form
{
    private readonly TextBox txtEmail = UI.Txt(380, 190, 340);
    private readonly TextBox txtPass = UI.Txt(380, 268, 340, true);

    public LoginForm()
    {
        Text = "Campus Lost & Found - Login";
        ClientSize = new Size(800, 480);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.White;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        // Purple panel on the left
        var left = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = Theme.Primary };
        left.Controls.Add(UI.Lbl("Campus", 36, 140, 28, true, Color.White));
        left.Controls.Add(UI.Lbl("Lost & Found", 36, 190, 28, true, Color.White));
        left.Controls.Add(UI.Lbl("Find what you lost.\nReturn what you found.", 38, 260, 11, false, Color.FromArgb(225, 220, 255)));
        Controls.Add(left);

        // Right side form
        Controls.Add(UI.Lbl("Welcome back", 380, 80, 22, true));
        Controls.Add(UI.Lbl("Log in to continue", 382, 128, 10, false, Theme.Muted));
        Controls.Add(UI.Lbl("Email", 380, 164, 10, true));
        Controls.Add(txtEmail);
        Controls.Add(UI.Lbl("Password", 380, 242, 10, true));
        Controls.Add(txtPass);

        var btnLogin = UI.Btn("Login", 380, 330, 340);
        btnLogin.Click += (s, e) => DoLogin();
        Controls.Add(btnLogin);
        AcceptButton = btnLogin;   // pressing Enter = click Login

        var link = new LinkLabel
        {
            Text = "New student? Create an account",
            Location = new Point(380, 392),
            AutoSize = true,
            LinkColor = Theme.Primary,
            Font = new Font("Segoe UI", 10)
        };
        link.Click += (s, e) => new RegisterForm().ShowDialog(this);
        Controls.Add(link);
    }

    private void DoLogin()
    {
        try
        {
            var dt = DbHelper.GetTable(
                "SELECT UserID, FullName, Role FROM Users WHERE Email=@e AND PasswordHash=@p",
                new SqlParameter("@e", txtEmail.Text.Trim()),
                new SqlParameter("@p", DbHelper.Hash(txtPass.Text)));

            if (dt.Rows.Count == 0)
            {
                MessageBox.Show("Wrong email or password.", "Login failed");
                return;
            }

            var r = dt.Rows[0];
            Session.UserID = (int)r["UserID"];
            Session.FullName = r["FullName"].ToString() ?? "";
            Session.Role = r["Role"].ToString() ?? "Student";

            Hide();
            var main = new MainForm();
            main.FormClosed += (s, e) => Close();
            main.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }
}

public class RegisterForm : Form
{
    private readonly TextBox txtName = UI.Txt(40, 104, 340);
    private readonly TextBox txtEmail = UI.Txt(40, 170, 340);
    private readonly TextBox txtPhone = UI.Txt(40, 236, 340);
    private readonly TextBox txtPass = UI.Txt(40, 302, 340, true);
    private readonly TextBox txtConfirm = UI.Txt(40, 368, 340, true);

    public RegisterForm()
    {
        Text = "Create Account";
        ClientSize = new Size(420, 510);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;

        Controls.Add(UI.Lbl("Create your account", 40, 24, 18, true));
        Controls.Add(UI.Lbl("Full name", 40, 80, 10, true));
        Controls.Add(txtName);
        Controls.Add(UI.Lbl("Email", 40, 146, 10, true));
        Controls.Add(txtEmail);
        Controls.Add(UI.Lbl("Phone (optional)", 40, 212, 10, true));
        Controls.Add(txtPhone);
        Controls.Add(UI.Lbl("Password (min 6 characters)", 40, 278, 10, true));
        Controls.Add(txtPass);
        Controls.Add(UI.Lbl("Confirm password", 40, 344, 10, true));
        Controls.Add(txtConfirm);

        var btn = UI.Btn("Create Account", 40, 430, 340);
        btn.Click += (s, e) => DoRegister();
        Controls.Add(btn);
        AcceptButton = btn;
    }

    private void DoRegister()
    {
        if (txtName.Text.Trim() == "" || txtEmail.Text.Trim() == "" || txtPass.Text == "")
        {
            MessageBox.Show("Name, email and password are required.");
            return;
        }
        if (txtPass.Text.Length < 6)
        {
            MessageBox.Show("Password must be at least 6 characters.");
            return;
        }
        if (txtPass.Text != txtConfirm.Text)
        {
            MessageBox.Show("Passwords do not match.");
            return;
        }

        try
        {
            DbHelper.Execute(
                "INSERT INTO Users (FullName, Email, Phone, PasswordHash, Role) VALUES (@n,@e,@ph,@p,'Student')",
                new SqlParameter("@n", txtName.Text.Trim()),
                new SqlParameter("@e", txtEmail.Text.Trim()),
                new SqlParameter("@ph", txtPhone.Text.Trim()),
                new SqlParameter("@p", DbHelper.Hash(txtPass.Text)));

            MessageBox.Show("Account created! You can log in now.");
            Close();
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            MessageBox.Show("This email is already registered.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database error");
        }
    }
}
