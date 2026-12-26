using Npgsql;

var connStr = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=postgres";
try
{
    await using var conn = new NpgsqlConnection(connStr);
    await conn.OpenAsync();
    Console.WriteLine("Connected successfully!");
    await using var cmd = new NpgsqlCommand("SELECT current_database(), current_user", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine($"  Database: {reader[0]}, User: {reader[1]}");
}
catch (Exception ex)
{
    Console.WriteLine($"Connection failed: {ex.Message}");
    Console.WriteLine($"SqlState: {(ex as PostgresException)?.SqlState}");
    
    // Try without password (trust auth on localhost)
    Console.WriteLine("\nTrying trust auth...");
    var trustConnStr = "Host=localhost;Port=5432;Database=vectors;Username=postgres;TrustServer=true";
    try
    {
        await using var conn = new NpgsqlConnection(trustConnStr);
        await conn.OpenAsync();
        Console.WriteLine("Trust auth works!");
    }
    catch (Exception ex2)
    {
        Console.WriteLine($"Trust auth also failed: {ex2.Message}");
    }
}
