# One-time admin provisioning

Do not run this tool until database backup, target database, and operator approval have been verified. The tool does not run a migration and never changes an existing account's role.

1. Set `YERBUL_ADMIN_CONNECTION_STRING` in your private shell/session to a SQL Server connection string with an explicit database name. Do not put the secret in source control or shell history.
2. Review the server/database printed by the tool before confirmation.
3. When authorized, run `dotnet run --project tools/ProvisionAdmin -- --create-first` from the repository root.
4. Enter a new email and a unique password of at least 16 characters. Confirm the exact target and email at the prompt.
5. Remove the connection string from the session after use. Keep the admin credentials in a password manager.

The tool inserts one new `Users` row with `Role = 'admin'` and BCrypt password hash. It refuses an email that already exists and stops if any admin already exists. Admin login uses the existing login form. No admin profile is required by the first version of the admin panel.
