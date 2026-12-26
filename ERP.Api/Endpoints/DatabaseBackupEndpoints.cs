using System.Diagnostics;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ERP.Api.Endpoints;

public static class DatabaseBackupEndpoints
{
    public static IEndpointRouteBuilder MapDatabaseBackupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/administration/database-backup", Download)
            .WithName("DownloadDatabaseBackup")
            .RequireAuthorization(policy => policy.RequireRole("Super Admin"));
        return endpoints;
    }

    private static async Task<IResult> Download(
        HttpContext context,
        InventraDbContext database,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("ERP.Api.DatabaseBackup");
        var connection = new NpgsqlConnectionStringBuilder(database.Database.GetDbConnection().ConnectionString);
        if (string.IsNullOrWhiteSpace(connection.Host) || string.IsNullOrWhiteSpace(connection.Database))
            throw new InvalidOperationException("The PostgreSQL connection must include a host and database name.");

        var filePath = Path.Combine(Path.GetTempPath(), $"inventra-backup-{Guid.NewGuid():N}.sql");
        var keepFileUntilResponseCompletes = false;
        using var process = new Process { StartInfo = CreateStartInfo(connection, filePath) };
        var processStarted = false;

        try
        {
            processStarted = process.Start();
            if (!processStarted)
                throw new InvalidOperationException("Could not start pg_dump.");

            var errorOutput = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            var error = await errorOutput;
            if (process.ExitCode != 0)
            {
                logger.LogError("pg_dump exited with code {ExitCode}: {Error}", process.ExitCode, error);
                return Results.Problem("Database backup failed. Check the API logs for details.", statusCode: StatusCodes.Status500InternalServerError);
            }

            if (!File.Exists(filePath) || new FileInfo(filePath).Length == 0)
            {
                logger.LogError("pg_dump completed without creating a backup file.");
                return Results.Problem("Database backup failed. Check the API logs for details.", statusCode: StatusCodes.Status500InternalServerError);
            }

            context.Response.OnCompleted(() =>
            {
                File.Delete(filePath);
                return Task.CompletedTask;
            });
            keepFileUntilResponseCompletes = true;
            var fileName = $"inventra-erp-backup-{DateTime.UtcNow:yyyyMMdd-HHmmss}.sql";
            return Results.File(filePath, "application/sql", fileName);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (processStarted && !process.HasExited)
                process.Kill(entireProcessTree: true);
            throw;
        }
        finally
        {
            if (processStarted && !process.HasExited)
                process.Kill(entireProcessTree: true);
            if (!keepFileUntilResponseCompletes && File.Exists(filePath))
                File.Delete(filePath);
        }
    }

    private static ProcessStartInfo CreateStartInfo(NpgsqlConnectionStringBuilder connection, string filePath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "pg_dump",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("--format=plain");
        startInfo.ArgumentList.Add("--no-owner");
        startInfo.ArgumentList.Add("--no-privileges");
        startInfo.ArgumentList.Add("--no-password");
        startInfo.ArgumentList.Add("--file");
        startInfo.ArgumentList.Add(filePath);

        startInfo.Environment["PGHOST"] = connection.Host;
        startInfo.Environment["PGPORT"] = connection.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        startInfo.Environment["PGDATABASE"] = connection.Database;
        startInfo.Environment["PGUSER"] = connection.Username;
        var sslMode = connection.SslMode.ToString();
        startInfo.Environment["PGSSLMODE"] = sslMode switch
        {
            "VerifyCA" => "verify-ca",
            "VerifyFull" => "verify-full",
            var mode => mode.ToLowerInvariant()
        };
        if (sslMode is "VerifyCA" or "VerifyFull")
        {
            var rootCertificate = connection.TryGetValue("Root Certificate", out var configuredRootCertificate)
                ? configuredRootCertificate?.ToString()
                : null;
            startInfo.Environment["PGSSLROOTCERT"] = string.IsNullOrWhiteSpace(rootCertificate)
                ? "/etc/ssl/certs/ca-certificates.crt"
                : rootCertificate;
        }
        if (!string.IsNullOrEmpty(connection.Password))
            startInfo.Environment["PGPASSWORD"] = connection.Password;
        if (connection.TryGetValue("Channel Binding", out var channelBinding) && channelBinding is not null)
            startInfo.Environment["PGCHANNELBINDING"] = channelBinding.ToString()?.ToLowerInvariant();
        return startInfo;
    }
}
