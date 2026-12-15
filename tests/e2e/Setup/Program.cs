using Dapper;
using Microsoft.Data.SqlClient;

// Phase 2A isolated-database setup. Creates a synthetic admin, business
// owner, and customer account directly in the isolated test database.
//
// SAFETY: refuses to run unless the connection string's database name begins
// with `YerbulDB_IntegrationTest_`. The operational `YerbulDB` database can
// never be touched by this tool.
if (args.Length < 1)
{
    Console.Error.WriteLine("usage: Setup <connection-string>");
    return 2;
}

var connString = args[0];
var cs = new SqlConnectionStringBuilder(connString);
var db = cs.InitialCatalog;
if (!db.StartsWith("YerbulDB_IntegrationTest_", StringComparison.Ordinal))
{
    Console.Error.WriteLine($"SAFETY: refusing to seed database '{db}' - integration-test prefix required.");
    return 3;
}

const string adminEmail    = "e2e-admin@yerbulgo.test";
const string ownerAEmail   = "e2e-owner-a@yerbulgo.test";
const string ownerBEmail   = "e2e-owner-b@yerbulgo.test";
const string customerEmail = "e2e-customer@yerbulgo.test";

const string adminPassword    = "E2E-Admin-Password-9876!";
const string ownerAPassword   = "E2E-OwnerA-Password-1234!";
const string ownerBPassword   = "E2E-OwnerB-Password-1234!";
const string customerPassword = "E2E-Customer-Password-1234!";

using var connection = new SqlConnection(connString);
await connection.OpenAsync();

string Hash(string plain) => BCrypt.Net.BCrypt.HashPassword(plain, 11);

async Task<int> EnsureUserAsync(string email, string hash, string role)
{
    var existingId = await connection.ExecuteScalarAsync<int?>(
        "SELECT Id FROM dbo.Users WHERE Email = @Email", new { Email = email });
    if (existingId.HasValue) return existingId.Value;

    var id = await connection.ExecuteScalarAsync<int>(@"
        INSERT INTO dbo.Users (Email, PasswordHash, Role, PreferredLang, EmailConfirmed, IsActive, CreatedAt, UpdatedAt)
        OUTPUT INSERTED.Id
        VALUES (@Email, @Hash, @Role, 'tr', 1, 1, SYSUTCDATETIME(), SYSUTCDATETIME())",
        new { Email = email, Hash = hash, Role = role });

    await connection.ExecuteAsync(@"
        INSERT INTO dbo.Profiles (UserId, MembershipNumber, AccountType, FullName, CreatedAt, UpdatedAt)
        VALUES (@UserId, NEXT VALUE FOR seq_MembershipNumber, @AccountType, @FullName,
                SYSUTCDATETIME(), SYSUTCDATETIME())",
        new {
            UserId = id,
            AccountType = role == "business_owner" ? "business" : "individual",
            FullName = email
        });
    return id;
}

var adminId    = await EnsureUserAsync(adminEmail,    Hash(adminPassword),    "admin");
var ownerAId   = await EnsureUserAsync(ownerAEmail,   Hash(ownerAPassword),   "business_owner");
var ownerBId   = await EnsureUserAsync(ownerBEmail,   Hash(ownerBPassword),   "business_owner");
var customerId = await EnsureUserAsync(customerEmail, Hash(customerPassword), "user");

Console.WriteLine($"Database: {db}");
Console.WriteLine($"admin        id={adminId}    email={adminEmail}");
Console.WriteLine($"owner A      id={ownerAId}   email={ownerAEmail}");
Console.WriteLine($"owner B      id={ownerBId}   email={ownerBEmail}");
Console.WriteLine($"customer     id={customerId} email={customerEmail}");

var counts = await connection.QueryAsync<(string, int)>(@"
    SELECT 'Users' AS N, COUNT(*) AS C FROM dbo.Users UNION ALL
    SELECT 'Profiles', COUNT(*) FROM dbo.Profiles UNION ALL
    SELECT 'Businesses', COUNT(*) FROM dbo.Businesses UNION ALL
    SELECT 'Cities', COUNT(*) FROM dbo.Cities UNION ALL
    SELECT 'ActiveCategories', COUNT(*) FROM dbo.Categories WHERE IsActive = 1");
foreach (var (name, count) in counts) Console.WriteLine($"  {name,-20} {count}");

return 0;
