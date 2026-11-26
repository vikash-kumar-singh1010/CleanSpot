
using MongoDB.Driver;
using MongoDB.Bson;
using CleanSpot.Models;

namespace CleanSpot.Services
{
    public class MongoDbService
    {
        private readonly IMongoDatabase _database;

        public MongoDbService(IConfiguration configuration)
        {
            var connectionString =
                configuration.GetConnectionString("MongoDb");

            var databaseName =
                configuration["DatabaseSettings:DatabaseName"];

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    "MongoDB connection string is missing.");

            if (string.IsNullOrWhiteSpace(databaseName))
                throw new InvalidOperationException(
                    "MongoDB database name is missing.");

            var settings =
                MongoClientSettings.FromConnectionString(connectionString);

            // Allow .NET to negotiate TLS automatically.
            settings.ServerSelectionTimeout =
                TimeSpan.FromSeconds(30);

            settings.ConnectTimeout =
                TimeSpan.FromSeconds(30);

            var client = new MongoClient(settings);

            _database = client.GetDatabase(databaseName);
        }

        public IMongoDatabase Database => _database;

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                await _database.RunCommandAsync<BsonDocument>(
                    new BsonDocument("ping", 1));

                Console.WriteLine("MongoDB Connected Successfully!");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("MongoDB Connection Failed!");
                Console.WriteLine(ex.ToString());
                return false;
            }
        }

        public async Task<List<User>> GetUsersAsync()
        {
            var collection =
                _database.GetCollection<User>("Users");

            return await collection.Find(
                FilterDefinition<User>.Empty
            ).ToListAsync();
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            var collection =
                _database.GetCollection<User>("Users");

            return await collection.Find(
                user => user.Email == email
            ).FirstOrDefaultAsync();
        }

        public async Task CreateUserAsync(User user)
        {
            var collection =
                _database.GetCollection<User>("Users");

            await collection.InsertOneAsync(user);
        }

        public async Task CreateReportAsync(Report report)
        {
            var collection =
                _database.GetCollection<Report>("Reports");

            await collection.InsertOneAsync(report);
        }

        public async Task<List<Report>> GetReportsByUserIdAsync(
            string userId)
        {
            var collection =
                _database.GetCollection<Report>("Reports");

            return await collection
                .Find(report => report.UserId == userId)
                .SortByDescending(report => report.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Report>> GetAllReportsAsync()
        {
            var collection =
                _database.GetCollection<Report>("Reports");

            return await collection
                .Find(FilterDefinition<Report>.Empty)
                .SortByDescending(report => report.CreatedAt)
                .ToListAsync();
        }

        public async Task<Report?> GetReportByIdAsync(string reportId)
        {
            if (!ObjectId.TryParse(reportId, out _))
                return null;

            var collection =
                _database.GetCollection<Report>("Reports");

            return await collection
                .Find(report => report.Id == reportId)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> UpdateReportStatusAsync(
            string reportId,
            string status,
            string note)
        {
            if (!ObjectId.TryParse(reportId, out _))
                return false;

            var collection =
                _database.GetCollection<Report>("Reports");

            var updatedAt = DateTime.UtcNow;

            var historyEntry = new ReportStatusUpdate
            {
                Status = status,
                UpdatedAt = updatedAt,
                Note = note.Trim()
            };

            var update = Builders<Report>.Update
                .Set(report => report.Status, status)
                .Push(report => report.StatusHistory, historyEntry);

            var result = await collection.UpdateOneAsync(
                report => report.Id == reportId,
                update
            );

            return result.ModifiedCount > 0;
        }

        public async Task<bool> AssignReportDepartmentAsync(
            string reportId,
            string department,
            string assignedBy)
        {
            if (!ObjectId.TryParse(reportId, out _))
                return false;

            if (string.IsNullOrWhiteSpace(department))
                return false;

            if (string.IsNullOrWhiteSpace(assignedBy))
                return false;

            var collection =
                _database.GetCollection<Report>("Reports");

            var assignedAt = DateTime.UtcNow;

            var update = Builders<Report>.Update
                .Set(report => report.AssignedDepartment, department.Trim())
                .Set(report => report.AssignedAt, assignedAt)
                .Set(report => report.AssignedBy, assignedBy.Trim());

            var result = await collection.UpdateOneAsync(
                report => report.Id == reportId,
                update
            );

            return result.MatchedCount > 0;
        }
    }
}
