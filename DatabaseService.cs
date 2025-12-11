using LocationTracker.Models;
using SQLite;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LocationTracker.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection? _database;
        private const string DatabaseName = "LocationTracker.db";

        public DatabaseService()
        {
        }

        private async Task Init()
        {
            if (_database != null)
                return;

            var databasePath = Path.Combine(
                FileSystem.AppDataDirectory,
                DatabaseName);

            _database = new SQLiteAsyncConnection(databasePath);
            await _database.CreateTableAsync<LocationData>();
        }

        public async Task<List<LocationData>> GetAllLocations()
        {
            await Init();
            return await _database!.Table<LocationData>().ToListAsync();
        }

        public async Task<LocationData> GetLocation(int id)
        {
            await Init();
            return await _database!.GetAsync<LocationData>(id);
        }

        public async Task<int> SaveLocation(LocationData location)
        {
            await Init();
            if (location.Id != 0)
                return await _database!.UpdateAsync(location);
            else
                return await _database!.InsertAsync(location);
        }

        public async Task<int> DeleteLocation(int id)
        {
            await Init();
            return await _database!.DeleteAsync<LocationData>(id);
        }

        public async Task<int> DeleteAllLocations()
        {
            await Init();
            return await _database!.DeleteAllAsync<LocationData>();
        }

        public async Task<List<LocationData>> GetLocationsInTimeRange(DateTime startTime, DateTime endTime)
        {
            await Init();
            return await _database!.Table<LocationData>()
                .Where(l => l.Timestamp >= startTime && l.Timestamp <= endTime)
                .ToListAsync();
        }

        public async Task<LocationData?> GetLastLocation()
        {
            await Init();
            var locations = await _database!.Table<LocationData>()
                .OrderByDescending(l => l.Timestamp)
                .Take(1)
                .ToListAsync();
            
            return locations.FirstOrDefault();
        }
    }
}
