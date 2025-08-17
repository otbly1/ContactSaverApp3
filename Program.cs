using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Spectre.Console;
using System.Data.SQLite; // for SQLite support

class Contact
{
    public string Name;
    public string Email;
    public string Phone;
}

class Program
{
    static List<Contact> contacts = new List<Contact>();
    static string dbPath; // path to the database
    static string connStr; // connection string

    static void Main()
    {
        AnsiConsole.MarkupLine("[bold green]Welcome to the Contact Manager![/]");

        Console.Write("Enter database file path (or press Enter to use default): ");
        string inputPath = Console.ReadLine();
        dbPath = string.IsNullOrWhiteSpace(inputPath) ? "contacts.db" : inputPath;
        connStr = $"Data Source={dbPath};Version=3;";

        InitDatabase(); //  create table if not exists
        LoadContactsFromDB();

        AnsiConsole.MarkupLine($"[blue]Database path:[/] {Path.GetFullPath(dbPath)}");

        Run();
        SaveContactsToDB(); //  save contacts to DB before exit

        AnsiConsole.MarkupLine("[bold red]Goodbye![/]");
    }

    static void Run()
    {
        string input;
        do
        {
            ShowMenu();
            input = Console.ReadLine();
            HandleInput(input);
        } while (input != "5");
    }

    static void ShowMenu()
    {
        AnsiConsole.Write(new Panel("[bold yellow]Choose an option[/]")
            .Border(BoxBorder.Double)
            .Expand());

        AnsiConsole.MarkupLine("[bold cyan]1.[/] Add");
        AnsiConsole.MarkupLine("[bold cyan]2.[/] View");
        AnsiConsole.MarkupLine("[bold cyan]3.[/] Update");
        AnsiConsole.MarkupLine("[bold cyan]4.[/] Delete");
        AnsiConsole.MarkupLine("[bold cyan]5.[/] Exit");
        Console.Write("Your choice: ");
    }

    static void HandleInput(string input)
    {
        switch (input)
        {
            case "1": AddContact(); break;
            case "2": ShowContacts(); break;
            case "3": UpdateContact(); break;
            case "4": DeleteContact(); break;
            case "5": break;
            default: AnsiConsole.MarkupLine("[red]Invalid option.[/]"); break;
        }
    }

    static void AddContact()
    {
        Console.Write("Name: ");
        string name = Console.ReadLine();
        Console.Write("Email: ");
        string email = Console.ReadLine();
        Console.Write("Phone: ");
        string phone = Console.ReadLine();

        bool hasError = false;

        if (!IsValidEmail(email))
        {
            AnsiConsole.MarkupLine("[red]Invalid email format.[/]");
            hasError = true;
        }
        if (!IsValidPhone(phone))
        {
            AnsiConsole.MarkupLine("[red]Invalid phone number.[/]");
            hasError = true;
        }

        if (hasError) return;

        contacts.Add(new Contact { Name = name, Email = email, Phone = phone });
        AnsiConsole.MarkupLine("[green]Contact added![/]");
    }

    static void ShowContacts()
    {
        if (contacts.Count == 0)
        {
            AnsiConsole.MarkupLine("[italic red]No contacts found.[/]");
            return;
        }

        var table = new Table();
        table.AddColumn("[yellow]No.[/]");
        table.AddColumn("[yellow]Name[/]");
        table.AddColumn("[yellow]Email[/]");
        table.AddColumn("[yellow]Phone[/]");

        for (int i = 0; i < contacts.Count; i++)
        {
            var c = contacts[i];
            table.AddRow((i + 1).ToString(), c.Name, c.Email, c.Phone);
        }

        AnsiConsole.Write(table);
    }

    static void UpdateContact()
    {
        ShowContacts();
        int i = GetIndex("Number to update");
        if (i == -1) return;

        var c = contacts[i];
        Console.Write($"Name ({c.Name}): ");
        string name = Console.ReadLine();
        Console.Write($"Email ({c.Email}): ");
        string email = Console.ReadLine();
        Console.Write($"Phone ({c.Phone}): ");
        string phone = Console.ReadLine();

        bool hasError = false;

        if (!string.IsNullOrWhiteSpace(email) && !IsValidEmail(email))
        {
            AnsiConsole.MarkupLine("[red]Invalid email.[/]");
            hasError = true;
        }
        if (!string.IsNullOrWhiteSpace(phone) && !IsValidPhone(phone))
        {
            AnsiConsole.MarkupLine("[red]Invalid phone.[/]");
            hasError = true;
        }

        if (hasError) return;

        c.Name = string.IsNullOrWhiteSpace(name) ? c.Name : name;
        c.Email = string.IsNullOrWhiteSpace(email) ? c.Email : email;
        c.Phone = string.IsNullOrWhiteSpace(phone) ? c.Phone : phone;
        AnsiConsole.MarkupLine("[green]Contact updated.[/]");
    }

    static void DeleteContact()
    {
        ShowContacts();
        int i = GetIndex("Number to delete");
        if (i == -1) return;

        contacts.RemoveAt(i);
        AnsiConsole.MarkupLine("[green]Contact deleted.[/]");
    }

    static bool IsValidEmail(string email)
    {
        string pattern = @"^[a-zA-Z0-9_.+-]+@[a-zA-Z0-9-]+\.[a-zA-Z0-9-.]+$";
        return Regex.IsMatch(email, pattern);
    }

    static bool IsValidPhone(string phone)
    {
        string pattern = @"^(?:\+966|00966|0)?5[0-9](?:[\s-]?\d+)*$";
        return Regex.IsMatch(phone, pattern);
    }

    static int GetIndex(string message)
    {
        Console.Write(message + ": ");
        if (int.TryParse(Console.ReadLine(), out int i) && i >= 1 && i <= contacts.Count)
            return i - 1;

        AnsiConsole.MarkupLine("[red]Invalid index.[/]");
        return -1;
    }

    //  SQLite methods
    static void InitDatabase()
{
    if (!File.Exists(dbPath))
        SQLiteConnection.CreateFile(dbPath);//if the file doesn’t exist, it creates a new SQLite database file.

    var conn = new SQLiteConnection(connStr);
    conn.Open();

    string sql = @"CREATE TABLE IF NOT EXISTS Contacts (
                      Id INTEGER PRIMARY KEY AUTOINCREMENT,
                      Name TEXT NOT NULL,
                      Email TEXT NOT NULL,
                      Phone TEXT NOT NULL
                   )";

    var cmd = new SQLiteCommand(sql, conn);
    cmd.ExecuteNonQuery();//executes the SQL command (used for commands that don’t return data, like CREATE TABLE).

    conn.Close();//closes the database connection to free resources.
}

static void LoadContactsFromDB()
{
    contacts.Clear();
    var conn = new SQLiteConnection(connStr);
    conn.Open();

    var cmd = new SQLiteCommand("SELECT Name, Email, Phone FROM Contacts", conn);//SQL query to fetch all contacts.
    var reader = cmd.ExecuteReader();

    while (reader.Read())
    {
        contacts.Add(new Contact
        {
            Name = reader["Name"].ToString(),
            Email = reader["Email"].ToString(),
            Phone = reader["Phone"].ToString()
        });
    }

    conn.Close();
}

static void SaveContactsToDB()
{
    var conn = new SQLiteConnection(connStr);
    conn.Open();

    // Remove all old records
    new SQLiteCommand("DELETE FROM Contacts", conn).ExecuteNonQuery();

    // Save new ones
    foreach (var c in contacts)
    {
        var cmd = new SQLiteCommand("INSERT INTO Contacts (Name, Email, Phone) VALUES (@Name, @Email, @Phone)", conn);
        cmd.Parameters.AddWithValue("@Name", c.Name);//placeholders (@Name, @Email, @Phone
        cmd.Parameters.AddWithValue("@Email", c.Email);
        cmd.Parameters.AddWithValue("@Phone", c.Phone);
        cmd.ExecuteNonQuery();
    }

    conn.Close();
}

}
