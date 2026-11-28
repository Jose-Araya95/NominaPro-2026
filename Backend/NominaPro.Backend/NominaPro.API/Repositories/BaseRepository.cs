using MongoDB.Bson;
using MongoDB.Driver;
using NominaPro.API.Repositories.Interfaces;

namespace NominaPro.API.Repositories
{
    public class BaseRepository<T> : IBaseRepository<T> where T : class
    {
        private readonly IMongoCollection<T> _collection;

        public BaseRepository(IMongoDatabase database, string collectionName)
        {
            _collection = database.GetCollection<T>(collectionName);
        }

        public async Task<List<T>> GetAllAsync() =>
            await _collection.Find(_ => true).ToListAsync();

        public async Task<T?> GetByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out var objectId)) return null;
            var filter = Builders<T>.Filter.Eq("_id", objectId);
            return await _collection.Find(filter).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(T entity) =>
            await _collection.InsertOneAsync(entity);

        public async Task<bool> UpdateAsync(string id, T entity)
        {
            if (!ObjectId.TryParse(id, out var objectId)) return false;
            var filter = Builders<T>.Filter.Eq("_id", objectId);
            var result = await _collection.ReplaceOneAsync(filter, entity);
            return result.MatchedCount > 0;
        }
    }
}