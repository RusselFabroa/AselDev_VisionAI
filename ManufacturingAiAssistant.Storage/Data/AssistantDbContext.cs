using Microsoft.EntityFrameworkCore;
using ManufacturingAiAssistant.Storage.Models;

namespace ManufacturingAiAssistant.Storage.Data
{
    public class AssistantDbContext : DbContext
    {
        public DbSet<AnalysisHistoryRecord> AnalysisHistory { get; set; } = null!;

        private readonly string _dbPath;

        public AssistantDbContext()
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ManufacturingAiAssistant");
            Directory.CreateDirectory(folder);
            _dbPath = Path.Combine(folder, "assistant.db");
        }

        public AssistantDbContext(DbContextOptions<AssistantDbContext> options)
            : base(options)
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ManufacturingAiAssistant");
            Directory.CreateDirectory(folder);
            _dbPath = Path.Combine(folder, "assistant.db");
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite($"Data Source={_dbPath}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AnalysisHistoryRecord>(entity =>
            {
                entity.HasIndex(e => e.Timestamp);
                entity.HasIndex(e => e.Severity);
                entity.HasIndex(e => e.AssistantMode);
            });
        }

        public void EnsureCompatibleSchema()
        {
            Database.EnsureCreated();

            var connection = Database.GetDbConnection();
            var shouldClose = connection.State == System.Data.ConnectionState.Closed;
            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                var columns = GetAnalysisHistoryColumns(connection);
                AddColumnIfMissing(columns, connection, "AssistantMode", "TEXT NOT NULL DEFAULT ''");
                AddColumnIfMissing(columns, connection, "UserInstruction", "TEXT NOT NULL DEFAULT ''");
                AddColumnIfMissing(columns, connection, "ContextPartCount", "INTEGER NOT NULL DEFAULT 0");
                AddColumnIfMissing(columns, connection, "OcrWordCount", "INTEGER NOT NULL DEFAULT 0");
                AddColumnIfMissing(columns, connection, "OcrLineCount", "INTEGER NOT NULL DEFAULT 0");
                AddColumnIfMissing(columns, connection, "OcrLanguageTag", "TEXT NOT NULL DEFAULT ''");
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        private static HashSet<string> GetAnalysisHistoryColumns(System.Data.Common.DbConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA table_info('AnalysisHistory');";
            using var reader = command.ExecuteReader();

            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }

            return columns;
        }

        private static void AddColumnIfMissing(HashSet<string> columns, System.Data.Common.DbConnection connection, string columnName, string definition)
        {
            if (columns.Contains(columnName))
            {
                return;
            }

            using var command = connection.CreateCommand();
            command.CommandText = $"ALTER TABLE AnalysisHistory ADD COLUMN {columnName} {definition};";
            command.ExecuteNonQuery();
            columns.Add(columnName);
        }
    }
}
