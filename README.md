# 🔎 Campus Lost & Found System

A desktop application for college students to report lost items, report found items, search for missing belongings and claim them, with an admin panel to review everything. Built with **C# Windows Forms**, **ADO.NET** and **SQL Server LocalDB**.

Its special feature is the **Match Finder**: when a student reports a lost item, the app automatically looks for found items with similar details and shows a *"Possible Match Found!"* alert.

---

## 📸 Screenshots

### Login

<img width="979" height="628" alt="image" src="https://github.com/user-attachments/assets/8c9ef15d-f4d1-4b8e-9b3b-352564995589" />


### Dashboard

<img width="979" height="624" alt="image" src="https://github.com/user-attachments/assets/b4e53eda-745c-46c8-bd40-d9209441c2f3" />


### Report a Lost Item

<img width="979" height="624" alt="image" src="https://github.com/user-attachments/assets/a0e0165f-0a7e-4442-924f-7a4c9b5f7dcf" />


### Report a Found Item

<img width="979" height="627" alt="image" src="https://github.com/user-attachments/assets/3febaaa4-9f76-4987-83e2-a7b651b97bd2" />


### Browse Items (search and filters)

<img width="979" height="624" alt="image" src="https://github.com/user-attachments/assets/c8824fbe-e31f-4aed-996a-30196b581707" />


### Match Finder

<img width="979" height="623" alt="image" src="https://github.com/user-attachments/assets/54103074-31a1-415d-b449-0f5e2092f7e4" />


### My Reports (reports and claims)

<img width="979" height="625" alt="image" src="https://github.com/user-attachments/assets/46a3d6aa-62f7-4181-9ad4-a519b7982a36" />


---

## ✨ Features

**For students**
- Register and log in (passwords stored as SHA-256 hashes)
- Dashboard with live statistics: total lost, total found, items returned, pending claims, and recent reports
- Report a lost item or a found item (name, category, description, location, date, contact)
- Browse all items with search by name and filters for type (Lost/Found), category and status
- Claim a found item by explaining why it belongs to you
- Track your own reports and claims in **My Reports**
- Edit your profile and change your password

**For admins**
- View all reports
- Approve or reject claims (approving one claim automatically rejects the others for that item)
- Mark items as returned
- Delete inappropriate reports

**⭐ Match Finder**
- Instant pop-up right after submitting a lost report if a similar found item exists
- A dedicated page listing all possible matches with a match percentage

---

## 🧠 How the Match Finder works

No AI is needed, just simple rules and SQL. A found item is a *possible match* for a lost item when:

1. the **category** is the same (required), **and**
2. at least **two more** of these agree:
   - the **location** is the same
   - the **date** is within 2 days
   - the **item name** is similar (one name contains the other)

Each agreeing rule is worth 25%, so a perfect match shows **100%**.

> Example: Lost "Black Wallet" at College Canteen on 5 Dec, and Found "Black Wallet" at College Canteen on 5 Dec, gives a **100% match** on category, location, date and name.

---

## 🛠️ Tech Stack

| Part | Technology |
|---|---|
| Language | C# |
| UI | .NET 8 Windows Forms (UI built in code, with a custom purple theme and rounded cards) |
| Database | SQL Server LocalDB |
| Data access | ADO.NET (`System.Data.SqlClient`, parameterized queries) |
| IDE | Visual Studio 2022 |

---

## 🗄️ Database

Three tables (full script in [`Database/LostFoundDB.sql`](Database/LostFoundDB.sql)):

- **Users**: `UserID`, `FullName`, `Email` (unique), `Phone`, `PasswordHash`, `Role` (Student/Admin)
- **Items**: `ItemID`, `ItemName`, `Category`, `Description`, `Location`, `ItemDate`, `ItemType` (Lost/Found), `Status` (Open/Claimed/Returned), `ContactInfo`, `UserID`, `CreatedAt`
- **Claims**: `ClaimID`, `ItemID`, `ClaimantID`, `Explanation`, `Status` (Pending/Approved/Rejected), `ClaimDate`

---

## 🚀 How to run

**You need:** Windows, Visual Studio 2022 with the *.NET desktop development* workload, and SQL Server LocalDB.

1. Clone or download this repository.
2. Open **`CampusLostFound.sln`** in Visual Studio.
3. Open **View > SQL Server Object Explorer**, right-click `(localdb)\MSSQLLocalDB` > **New Query**, paste the contents of `Database/LostFoundDB.sql` and run it (green play arrow). This creates the database, tables and demo data.
4. Press **F5** to run.

### Demo logins

| Role | Email | Password |
|---|---|---|
| Admin | `admin@college.edu` | `admin123` |
| Student | `student@college.edu` | `student123` |

> If your LocalDB instance has a different name, change the connection string in `Core.cs` (`DbHelper.ConnStr`).

---

## 📁 Project structure

```
CampusLostFound/
├── Core.cs          # Theme colors, session, database helper (ADO.NET), UI helpers
├── AuthForms.cs     # Login and Register forms
├── MainForm.cs      # Main window with sidebar navigation
├── Pages.cs         # Dashboard, Report Lost / Report Found
├── Pages2.cs        # Browse Items, Claim dialog, Match Finder
├── Pages3.cs        # My Reports, Admin panel, Settings
├── Program.cs       # Entry point
└── app.ico          # Application icon
Database/
└── LostFoundDB.sql  # Database creation + demo data
```

---

## 🔒 Security notes

- Passwords are hashed with SHA-256 (never stored in plain text)
- All SQL uses **parameterized queries**, which prevents SQL injection
- Admin-only screens are hidden from students

---

## 🔮 Future scope

- Photo upload for items
- Email or SMS notifications when a match is found
- "Forgot password" flow and salted password hashing (e.g. PBKDF2/bcrypt)
- Smarter matching (keyword similarity on descriptions)
- Move database code out of the screens into a separate data layer

---

## 👤 Author

Manasa Pillai, BSC Computer Science, S.I.W.S wadala
[GitHub](https://github.com/Manu3066/) · [LinkedIn](https://www.linkedin.com/in/manasa-pillai-841231419/)
