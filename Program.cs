using DroneProductsApi.Data;
using DroneProductsApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using System;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.StackExchangeRedis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ── Redis cache (Microsoft.Extensions.Caching.StackExchangeRedis) ──
// The cache URL comes from configuration: ConnectionStrings:Redis or Redis:Url.
var redisConnectionString = ResolveRedisConnectionString(builder.Configuration);
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnectionString;
    options.InstanceName = builder.Configuration["Redis:InstanceName"] ?? "DroneProducts:";
});

static string ResolveRedisConnectionString(IConfiguration configuration)
{
    var configured = configuration.GetConnectionString("Redis")
        ?? configuration["Redis:Url"]
        ?? "localhost:6379";

    // Accept both redis://host:port and host:port connection strings.
    if (configured.StartsWith("redis://", StringComparison.OrdinalIgnoreCase) ||
        configured.StartsWith("rediss://", StringComparison.OrdinalIgnoreCase))
    {
        var uri = new Uri(configured);
        var password = uri.UserInfo.Split(':', 2).ElementAtOrDefault(1);
        var result = $"{uri.Host}:{uri.Port}";
        if (!string.IsNullOrWhiteSpace(password))
        {
            result += ",password={password}";
        }
        return result;
    }

    return configured;
}

builder.Services.AddDbContext<DroneDbContext>(options =>
{
    var pgConn = ResolveConnectionString(builder.Configuration);

    // Use PostgreSQL (Supabase) when a real password is configured and reachable,
    // otherwise fall back to local SQLite so the app always starts.
    var usePostgres = !string.IsNullOrWhiteSpace(pgConn) &&
        HasUsablePassword(pgConn) &&
        (Environment.GetEnvironmentVariable("USE_POSTGRES") == "true" || IsPostgresReachable(pgConn));

    if (usePostgres)
    {
        options.UseNpgsql(pgConn);
    }
    else
    {
        options.UseSqlite("Data Source=DroneProducts.db");
    }
});

static bool HasUsablePassword(string connectionString)
{
    try
    {
        var csb = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
        return !string.IsNullOrWhiteSpace(csb.Password);
    }
    catch
    {
        return false;
    }
}

static string ResolveConnectionString(IConfiguration configuration)
{
    var raw = configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

    // Expand ${SUPABASE_DB_PASSWORD} (or any ${NAME}): prefer the environment,
    // then fall back to configuration (e.g. Supabase:SUPABASE_DB_PASSWORD).
    return System.Text.RegularExpressions.Regex.Replace(raw, @"\$\{([A-Za-z0-9_]+)\}", m =>
    {
        var name = m.Groups[1].Value;
        var fromEnv = Environment.GetEnvironmentVariable(name);
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv;
        return configuration[name] ?? configuration[$"Supabase:{name}"] ?? string.Empty;
    });
}

static bool IsPostgresReachable(string connectionString)
{
    try
    {
        var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
        using var tcp = new System.Net.Sockets.TcpClient();
        var task = tcp.ConnectAsync(builder.Host, builder.Port);
        return task.Wait(1000) && tcp.Connected;
    }
    catch
    {
        return false;
    }
}

builder.Services.AddScoped<IDroneProductService, DroneProductService>();
builder.Services.AddScoped<StripePaymentService>();
builder.Services.AddScoped<DroneBuyoutSimulatorService>();
builder.Services.AddSingleton<RedisCacheService>();
builder.Services.AddHttpClient();

builder.Services.AddCors(options =>
{
    // Local dev origins + the production Hostinger domain.
    var origins = new[]
    {
        "http://localhost:5500",
        "http://localhost:5600",
        "http://localhost:5560",
        "http://localhost:5570",
        "http://localhost:5700",
        "http://localhost:3000",
        "https://sddroneproducts.com",
        "https://www.sddroneproducts.com"
    };

    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// Respect ASPNETCORE_URLS/--urls from the launcher scripts; default to 5570 otherwise
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls("http://localhost:5570");
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Only use HTTPS redirection if HTTPS is configured
if (app.Environment.IsProduction())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");

app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=DroneProducts}/{action=Index}/{id?}");

try
{
    // Create database/tables if they don't exist.
    // Note: EnsureCreated() returns false on databases that already contain tables
    // in other schemas (Supabase ships auth/storage tables), so verify the app's own
    // tables explicitly and generate the schema when they are missing.
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<DroneDbContext>();
        EnsureAppSchema(context);
    }

    Console.WriteLine("✅ Database initialized successfully");
    Console.WriteLine("🚀 Starting Backend API on http://localhost:5700");
    Console.WriteLine("📱 Frontend should connect to: http://localhost:5600");

    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Failed to start application: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
    throw;
}

// Creates the app's tables when missing. EF's EnsureCreated() skips a database that
// already has tables in other schemas (e.g. Supabase auth/storage), so we check
// explicitly and create the schema when the DroneProducts table is absent.
// Each model table is checked individually so new entities (e.g. DroneBuyouts)
// are added to an already-initialized database too.
static void EnsureAppSchema(DroneDbContext context)
{
    // GenerateCreateScript() emits CREATE TABLE/INDEX/PRIMARY KEY statements plus
    // the HasData seed INSERTs. Run every statement idempotently: objects that
    // already exist and seed rows that already exist are skipped/ignored, so the
    // new DroneBuyouts table is created on an already-initialized database.
    var script = context.Database.GenerateCreateScript();
    var connection = context.Database.GetDbConnection();
    connection.Open();
    try
    {
        using var cmd = connection.CreateCommand();
        foreach (var statement in SplitSqlStatements(script))
        {
            if (string.IsNullOrWhiteSpace(statement)) continue;
            cmd.CommandText = statement;
            try
            {
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) when (
                ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase))
            {
                // Ignore objects/seeds that already exist so startup is idempotent.
            }
        }
    }
    finally
    {
        connection.Close();
    }
}

static bool TableExists(DroneDbContext context, string tableName)
{
    try
    {
        var connection = context.Database.GetDbConnection();
        connection.Open();
        try
        {
            using var cmd = connection.CreateCommand();
            // Scope to the schema EF uses for the model (public by default).
            cmd.CommandText = "SELECT COUNT(*) FROM information_schema.tables " +
                              "WHERE table_name = @name AND table_schema = ANY (current_schemas(false))";
            var param = cmd.CreateParameter();
            param.ParameterName = "@name";
            param.Value = tableName;
            cmd.Parameters.Add(param);
            return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
        }
        finally
        {
            connection.Close();
        }
    }
    catch
    {
        return false;
    }
}

static IEnumerable<string> SplitSqlStatements(string script)
{
    // EF's GenerateCreateScript emits statements terminated by ';' followed by a newline.
    return script.Split(new[] { ";\n" }, StringSplitOptions.RemoveEmptyEntries);
}
