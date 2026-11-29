using MongoDB.Bson;
using MongoDB.Driver;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;

namespace NominaPro.API.Repositories
{
    public class MarcaAsistenciaRepository : IMarcaAsistenciaRepository
    {
        private readonly IMongoCollection<MarcaAsistencia> _marcas;
        private readonly IMongoCollection<AjusteAsistencia> _ajustes;

        public MarcaAsistenciaRepository(IMongoDatabase database)
        {
            _marcas = database.GetCollection<MarcaAsistencia>("marcasAsistencia");
            _ajustes = database.GetCollection<AjusteAsistencia>("ajustesAsistencia");
        }

        public async Task<MarcaAsistencia?> GetByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;
            return await _marcas.Find(m => m.Id == id).FirstOrDefaultAsync();
        }

        public async Task<List<MarcaAsistencia>> GetByIdsAsync(IEnumerable<string> ids)
        {
            var validos = ids.Where(i => ObjectId.TryParse(i, out _)).Distinct().ToList();
            if (validos.Count == 0) return new List<MarcaAsistencia>();

            return await _marcas.Find(Builders<MarcaAsistencia>.Filter.In(m => m.Id, validos)).ToListAsync();
        }

        public async Task<MarcaAsistencia?> GetUltimaMarcaAsync(string empleadoId)
        {
            if (!ObjectId.TryParse(empleadoId, out _)) return null;

            return await _marcas
                .Find(m => m.EmpleadoId == empleadoId)
                .SortByDescending(m => m.FechaHora)
                .Limit(1)
                .FirstOrDefaultAsync();
        }

        public async Task<List<MarcaAsistencia>> GetByEmpleadoAsync(
            string empleadoId,
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo)
        {
            if (!ObjectId.TryParse(empleadoId, out _)) return new List<MarcaAsistencia>();

            var filtros = new List<FilterDefinition<MarcaAsistencia>>
            {
                Builders<MarcaAsistencia>.Filter.Eq(m => m.EmpleadoId, empleadoId)
            };
            AgregarRangoFecha(filtros, desdeUtc, hastaUtcExclusivo);

            return await _marcas
                .Find(Builders<MarcaAsistencia>.Filter.And(filtros))
                .SortBy(m => m.FechaHora)
                .ToListAsync();
        }

        public async Task<List<MarcaAsistencia>> GetByEmpleadosAsync(
            IReadOnlyCollection<string> empleadosIds,
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo)
        {
            var validos = empleadosIds.Where(i => ObjectId.TryParse(i, out _)).Distinct().ToList();
            if (validos.Count == 0) return new List<MarcaAsistencia>();

            var filtros = new List<FilterDefinition<MarcaAsistencia>>
            {
                Builders<MarcaAsistencia>.Filter.In(m => m.EmpleadoId, validos)
            };
            AgregarRangoFecha(filtros, desdeUtc, hastaUtcExclusivo);

            return await _marcas
                .Find(Builders<MarcaAsistencia>.Filter.And(filtros))
                .SortBy(m => m.FechaHora)
                .ToListAsync();
        }

        public async Task<List<MarcaAsistencia>> GetAllAsync(
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo,
            string? empleadoId = null)
        {
            var filtros = new List<FilterDefinition<MarcaAsistencia>>();

            if (!string.IsNullOrWhiteSpace(empleadoId))
            {
                if (!ObjectId.TryParse(empleadoId, out _)) return new List<MarcaAsistencia>();
                filtros.Add(Builders<MarcaAsistencia>.Filter.Eq(m => m.EmpleadoId, empleadoId));
            }

            AgregarRangoFecha(filtros, desdeUtc, hastaUtcExclusivo);

            var filtro = filtros.Count == 0
                ? FilterDefinition<MarcaAsistencia>.Empty
                : Builders<MarcaAsistencia>.Filter.And(filtros);

            return await _marcas.Find(filtro).SortBy(m => m.FechaHora).ToListAsync();
        }

        public async Task CreateAsync(MarcaAsistencia marca) =>
            await _marcas.InsertOneAsync(marca);

        public async Task<bool> UpdateFechaHoraAsync(string id, DateTime fechaHoraUtc)
        {
            if (!ObjectId.TryParse(id, out _)) return false;

            var update = Builders<MarcaAsistencia>.Update
                .Set(m => m.FechaHora, DateTime.SpecifyKind(fechaHoraUtc, DateTimeKind.Utc));

            var resultado = await _marcas.UpdateOneAsync(m => m.Id == id, update);
            return resultado.MatchedCount > 0;
        }

        public async Task CreateAjusteAsync(AjusteAsistencia ajuste) =>
            await _ajustes.InsertOneAsync(ajuste);

        public async Task<List<AjusteAsistencia>> GetAjustesAsync(
            string? empleadoId,
            string? marcaId,
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo)
        {
            var filtros = new List<FilterDefinition<AjusteAsistencia>>();

            if (!string.IsNullOrWhiteSpace(empleadoId))
            {
                if (!ObjectId.TryParse(empleadoId, out _)) return new List<AjusteAsistencia>();
                filtros.Add(Builders<AjusteAsistencia>.Filter.Eq(a => a.EmpleadoId, empleadoId));
            }

            if (!string.IsNullOrWhiteSpace(marcaId))
            {
                if (!ObjectId.TryParse(marcaId, out _)) return new List<AjusteAsistencia>();
                filtros.Add(Builders<AjusteAsistencia>.Filter.Eq(a => a.MarcaId, marcaId));
            }

            if (desdeUtc.HasValue)
                filtros.Add(Builders<AjusteAsistencia>.Filter.Gte(a => a.FechaModificacion, desdeUtc.Value));

            if (hastaUtcExclusivo.HasValue)
                filtros.Add(Builders<AjusteAsistencia>.Filter.Lt(a => a.FechaModificacion, hastaUtcExclusivo.Value));

            var filtro = filtros.Count == 0
                ? FilterDefinition<AjusteAsistencia>.Empty
                : Builders<AjusteAsistencia>.Filter.And(filtros);

            return await _ajustes
                .Find(filtro)
                .SortByDescending(a => a.FechaModificacion)
                .ToListAsync();
        }

        private static void AgregarRangoFecha(
            ICollection<FilterDefinition<MarcaAsistencia>> filtros,
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo)
        {
            if (desdeUtc.HasValue)
                filtros.Add(Builders<MarcaAsistencia>.Filter.Gte(m => m.FechaHora, desdeUtc.Value));

            if (hastaUtcExclusivo.HasValue)
                filtros.Add(Builders<MarcaAsistencia>.Filter.Lt(m => m.FechaHora, hastaUtcExclusivo.Value));
        }
    }
}
