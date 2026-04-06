using StackExchange.Redis;

namespace WebShortLink
{
    public class HeaderInfo
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string ImageUrl { get; set; }
        public string RedirectUrl { get; set; }
    }
    public class RedisHelper
    {
        private static ConnectionMultiplexer _connection;
        private static readonly object _lock = new object();
        private static readonly string connectionString = GetConnectionString();

        private static void EnsureConnection()
        {
            if (_connection == null || !_connection.IsConnected)
            {
                lock (_lock)
                {
                    if (_connection == null || !_connection.IsConnected)
                    {
                        _connection = ConnectionMultiplexer.Connect(connectionString);
                    }
                }
            }
        }

        private static string GetConnectionString()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

            IConfigurationRoot configuration = builder.Build();
            string configConnectionString = configuration.GetSection("ConnectionStrings:ServerRedis").Value;

            return !string.IsNullOrEmpty(configConnectionString) ? configConnectionString : "127.0.0.1";
        }

        public static async Task<bool> InsertDataToRedisAsync(int db, string key, string value, TimeSpan? expiryTime = null)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                return await database.StringSetAsync(key, value, expiryTime);
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - InsertDataToRedis: ", ex);
                return false;
            }
        }

        public static async Task<string> GetDataFromRedisAsync(int db, string key)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                return await database.StringGetAsync(key);
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - GetDataFromRedis: ", ex);
                return null;
            }
        }

        public static async Task<bool> DeleteDataFromRedisAsync(int db, string key)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                return await database.KeyDeleteAsync(key);
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - DeleteDataFromRedis: ", ex);
                return false;
            }
        }

        public static async Task<bool> UpdateDataInRedisAsync(int db, string key, string newValue)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                if (await database.KeyExistsAsync(key))
                {
                    return await database.StringSetAsync(key, newValue);
                }
                return false;
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - UpdateDataInRedis: ", ex);
                return false;
            }
        }

        public static async Task<List<string>> GetAllKeysFromRedisAsync(int dbNumber = 0)
        {
            try
            {
                EnsureConnection();
                IServer server = _connection.GetServer(_connection.GetEndPoints()[0]);
                var keys = server.Keys(database: dbNumber).Select(k => (string)k).ToList();
                return keys;
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - GetAllKeysFromRedis: ", ex);
                return null;
            }
        }

        public static async Task<List<string>> GetAllValuesFromRedisQueueAsync(string queueName)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase();
                long queueLength = await database.ListLengthAsync(queueName);
                return (await database.ListRangeAsync(queueName, 0, queueLength - 1)).ToStringArray().ToList();
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - GetAllValuesFromRedisQueue: ", ex);
                return null;
            }
        }

        public static async Task<bool> EnqueueDataToRedisQueueAsync(int db, string queueName, string value)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                await database.ListRightPushAsync(queueName, value);
                return true;
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - EnqueueDataToRedisQueue: ", ex);
                return false;
            }
        }

        public static async Task<string> DequeueDataFromRedisQueueAsync(int db, string queueName)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                return await database.ListLeftPopAsync(queueName);
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - DequeueDataFromRedisQueue: ", ex);
                return "";
            }
        }

        public static async Task<long> GetRedisQueueLengthAsync(int db, string queueName)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                return await database.ListLengthAsync(queueName);
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - GetRedisQueueLength: ", ex);
                return -1;
            }
        }

        public static async Task<bool> InsertHashAsync(int db, string key, Dictionary<string, string> values)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                var hashEntries = values.Select(kv => new HashEntry(kv.Key, kv.Value)).ToArray();
                await database.HashSetAsync(key, hashEntries);
                return true;
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - InsertHashAsync: ", ex);
                return false;
            }
        }

        public static async Task<Dictionary<string, string>> GetHashAsync(int db, string key)
        {
            try
            {
                EnsureConnection();
                IDatabase database = _connection.GetDatabase(db);
                var hashEntries = await database.HashGetAllAsync(key);
                return hashEntries.ToDictionary(
                    x => x.Name.ToString(),
                    x => x.Value.ToString());
            }
            catch (Exception ex)
            {
                Utils.Log("RedisHelper.cs - GetHashAsync: ", ex);
                return null;
            }
        }
    }
}
