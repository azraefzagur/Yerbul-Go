using System.Data;
using System.Net.Mail;
using Microsoft.Data.SqlClient;

if (args.Length != 1 || args[0] != "--create-first") {
    Console.Error.WriteLine("Usage: dotnet run --project tools/ProvisionAdmin -- --create-first");
    return 1;
}

var connectionString = Environment.GetEnvironmentVariable("YERBUL_ADMIN_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString)) {
    Console.Error.WriteLine("YERBUL_ADMIN_CONNECTION_STRING is required.");
    return 1;
}

var target = new SqlConnectionStringBuilder(connectionString);
if (string.IsNullOrWhiteSpace(target.InitialCatalog)) {
    Console.Error.WriteLine("The connection string must name an explicit database.");
    return 1;
}

Console.WriteLine($"Target server: {target.DataSource}; database: {target.InitialCatalog}");
Console.Write("New admin email: ");
var email = Console.ReadLine()?.Trim();
if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || !MailAddress.TryCreate(email, out var address) || address.Address != email) {
    Console.Error.WriteLine("Invalid email address.");
    return 1;
}

static string ReadSecret(string prompt) {
    Console.Write(prompt);
    var characters = new List<char>();
    while (true) {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter) break;
        if (key.Key == ConsoleKey.Backspace && characters.Count > 0) { characters.RemoveAt(characters.Count - 1); continue; }
        if (!char.IsControl(key.KeyChar)) characters.Add(key.KeyChar);
    }
    Console.WriteLine();
    return new string(characters.ToArray());
}

var password = ReadSecret("New admin password (at least 16 characters): ");
var confirmation = ReadSecret("Repeat password: ");
if (password.Length < 16 || password != confirmation) {
    Console.Error.WriteLine("Password is too short or confirmation does not match.");
    return 1;
}

Console.Write($"Type CREATE {email} to confirm: ");
if (Console.ReadLine() != $"CREATE {email}") {
    Console.Error.WriteLine("Cancelled.");
    return 1;
}

await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();
await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
try {
    await using var adminCheck = new SqlCommand("SELECT COUNT(1) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE Role = 'admin'", connection, transaction);
    if ((int)(await adminCheck.ExecuteScalarAsync())! != 0) {
        Console.Error.WriteLine("An admin account already exists. This tool creates only the first admin.");
        await transaction.RollbackAsync();
        return 1;
    }

    await using var existsCommand = new SqlCommand("SELECT COUNT(1) FROM dbo.Users WHERE Email = @Email", connection, transaction);
    existsCommand.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;
    if ((int)(await existsCommand.ExecuteScalarAsync())! != 0) {
        Console.Error.WriteLine("The email already belongs to an account. Existing accounts are never promoted.");
        await transaction.RollbackAsync();
        return 1;
    }

    var hash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    await using var insertCommand = new SqlCommand(@"INSERT INTO dbo.Users
        (Email, PasswordHash, Role, PreferredLang, EmailConfirmed, IsActive, CreatedAt, UpdatedAt)
        VALUES (@Email, @PasswordHash, 'admin', 'tr', 0, 1, SYSUTCDATETIME(), SYSUTCDATETIME())", connection, transaction);
    insertCommand.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;
    insertCommand.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 512).Value = hash;
    await insertCommand.ExecuteNonQueryAsync();
    await transaction.CommitAsync();
    Console.WriteLine("New admin account created. No existing account was modified.");
    return 0;
} catch {
    await transaction.RollbackAsync();
    throw;
}
