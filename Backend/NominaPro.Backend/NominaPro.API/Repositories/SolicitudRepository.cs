using MongoDB.Driver;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;

namespace NominaPro.API.Repositories
{
    public class SolicitudRepository : ISolicitudRepository
    {
        private readonly IMongoCollection<SolicitudPermiso> _permisos;
        private readonly IMongoCollection<SolicitudVacacion> _vacaciones;
        private readonly IMongoCollection<MovimientoVacacion> _movimientos;
        private readonly IMongoCollection<SolicitudHoraExtra> _horasExtras;

        public SolicitudRepository(IMongoDatabase database)
        {
            _permisos = database.GetCollection<SolicitudPermiso>("solicitudesPermisos");
            _vacaciones = database.GetCollection<SolicitudVacacion>("solicitudesVacaciones");
            _movimientos = database.GetCollection<MovimientoVacacion>("movimientosVacaciones");
            _horasExtras = database.GetCollection<SolicitudHoraExtra>("solicitudesHorasExtras");
        }

        // ------------------------------------------------------------------
        // Permisos
        // ------------------------------------------------------------------

        public async Task<SolicitudPermiso?> GetPermisoByIdAsync(string id) =>
            await _permisos.Find(p => p.Id == id).FirstOrDefaultAsync();

        public async Task<List<SolicitudPermiso>> GetPermisosAsync(
            IEnumerable<string>? empleadosIds = null,
            DateTime? desdeUtc = null,
            DateTime? hastaUtcExclusivo = null,
            string? estado = null,
            string? tipoPermisoId = null)
        {
            var builder = Builders<SolicitudPermiso>.Filter;
            var filtros = new List<FilterDefinition<SolicitudPermiso>>();

            if (empleadosIds != null)
            {
                var ids = empleadosIds.Distinct().ToList();
                if (ids.Count == 0) return new List<SolicitudPermiso>();
                filtros.Add(builder.In(p => p.EmpleadoId, ids));
            }

            if (desdeUtc.HasValue)
                filtros.Add(builder.Gte(p => p.FechaHoraFin, desdeUtc.Value));

            if (hastaUtcExclusivo.HasValue)
                filtros.Add(builder.Lt(p => p.FechaHoraInicio, hastaUtcExclusivo.Value));

            if (!string.IsNullOrWhiteSpace(estado))
                filtros.Add(builder.Eq(p => p.Estado, estado));

            if (!string.IsNullOrWhiteSpace(tipoPermisoId))
                filtros.Add(builder.Eq(p => p.TipoPermisoId, tipoPermisoId));

            var filter = filtros.Count == 0 ? builder.Empty : builder.And(filtros);
            return await _permisos
                .Find(filter)
                .SortByDescending(p => p.FechaCreacion)
                .ToListAsync();
        }

        public async Task<List<SolicitudPermiso>> GetPermisosActivosEnRangoAsync(
            string empleadoId,
            DateTime inicioUtc,
            DateTime finUtc,
            string? excluirId = null)
        {
            var builder = Builders<SolicitudPermiso>.Filter;
            var filtros = new List<FilterDefinition<SolicitudPermiso>>
            {
                builder.Eq(p => p.EmpleadoId, empleadoId),
                builder.In(p => p.Estado, new[] { EstadosSolicitud.Pendiente, EstadosSolicitud.Aprobada }),
                builder.Lt(p => p.FechaHoraInicio, finUtc),
                builder.Gt(p => p.FechaHoraFin, inicioUtc)
            };

            if (!string.IsNullOrWhiteSpace(excluirId))
                filtros.Add(builder.Ne(p => p.Id, excluirId));

            return await _permisos.Find(builder.And(filtros)).ToListAsync();
        }

        public async Task<SolicitudPermiso> CreatePermisoAsync(SolicitudPermiso permiso)
        {
            await _permisos.InsertOneAsync(permiso);
            return permiso;
        }

        public async Task UpdatePermisoAsync(SolicitudPermiso permiso) =>
            await _permisos.ReplaceOneAsync(p => p.Id == permiso.Id, permiso);

        // ------------------------------------------------------------------
        // Vacaciones
        // ------------------------------------------------------------------

        public async Task<SolicitudVacacion?> GetVacacionByIdAsync(string id) =>
            await _vacaciones.Find(v => v.Id == id).FirstOrDefaultAsync();

        public async Task<List<SolicitudVacacion>> GetVacacionesAsync(
            IEnumerable<string>? empleadosIds = null,
            DateTime? desdeUtc = null,
            DateTime? hastaUtcExclusivo = null,
            string? estado = null)
        {
            var builder = Builders<SolicitudVacacion>.Filter;
            var filtros = new List<FilterDefinition<SolicitudVacacion>>();

            if (empleadosIds != null)
            {
                var ids = empleadosIds.Distinct().ToList();
                if (ids.Count == 0) return new List<SolicitudVacacion>();
                filtros.Add(builder.In(v => v.EmpleadoId, ids));
            }

            if (desdeUtc.HasValue)
                filtros.Add(builder.Gte(v => v.FechaFin, desdeUtc.Value));

            if (hastaUtcExclusivo.HasValue)
                filtros.Add(builder.Lt(v => v.FechaInicio, hastaUtcExclusivo.Value));

            if (!string.IsNullOrWhiteSpace(estado))
                filtros.Add(builder.Eq(v => v.Estado, estado));

            var filter = filtros.Count == 0 ? builder.Empty : builder.And(filtros);
            return await _vacaciones
                .Find(filter)
                .SortByDescending(v => v.FechaCreacion)
                .ToListAsync();
        }

        public async Task<List<SolicitudVacacion>> GetVacacionesActivasEnRangoAsync(
            string empleadoId,
            DateTime inicioUtc,
            DateTime finUtc,
            string? excluirId = null)
        {
            var builder = Builders<SolicitudVacacion>.Filter;
            var filtros = new List<FilterDefinition<SolicitudVacacion>>
            {
                builder.Eq(v => v.EmpleadoId, empleadoId),
                builder.In(v => v.Estado, new[] { EstadosSolicitud.Pendiente, EstadosSolicitud.Aprobada }),
                builder.Lte(v => v.FechaInicio, finUtc),
                builder.Gte(v => v.FechaFin, inicioUtc)
            };

            if (!string.IsNullOrWhiteSpace(excluirId))
                filtros.Add(builder.Ne(v => v.Id, excluirId));

            return await _vacaciones.Find(builder.And(filtros)).ToListAsync();
        }

        public async Task<SolicitudVacacion> CreateVacacionAsync(SolicitudVacacion vacacion)
        {
            await _vacaciones.InsertOneAsync(vacacion);
            return vacacion;
        }

        public async Task UpdateVacacionAsync(SolicitudVacacion vacacion) =>
            await _vacaciones.ReplaceOneAsync(v => v.Id == vacacion.Id, vacacion);

        // ------------------------------------------------------------------
        // Movimientos de Vacaciones
        // ------------------------------------------------------------------

        public async Task<List<MovimientoVacacion>> GetMovimientosVacacionesAsync(string empleadoId) =>
            await _movimientos
                .Find(m => m.EmpleadoId == empleadoId)
                .SortByDescending(m => m.Fecha)
                .ToListAsync();

        public async Task<MovimientoVacacion> CreateMovimientoVacacionAsync(MovimientoVacacion movimiento)
        {
            await _movimientos.InsertOneAsync(movimiento);
            return movimiento;
        }

        // ------------------------------------------------------------------
        // Horas Extras
        // ------------------------------------------------------------------

        public async Task<SolicitudHoraExtra?> GetHoraExtraByIdAsync(string id) =>
            await _horasExtras.Find(h => h.Id == id).FirstOrDefaultAsync();

        public async Task<List<SolicitudHoraExtra>> GetHorasExtrasAsync(
            IEnumerable<string>? empleadosIds = null,
            DateTime? desdeUtc = null,
            DateTime? hastaUtcExclusivo = null,
            string? estado = null,
            string? tipoHoraExtraId = null)
        {
            var builder = Builders<SolicitudHoraExtra>.Filter;
            var filtros = new List<FilterDefinition<SolicitudHoraExtra>>();

            if (empleadosIds != null)
            {
                var ids = empleadosIds.Distinct().ToList();
                if (ids.Count == 0) return new List<SolicitudHoraExtra>();
                filtros.Add(builder.In(h => h.EmpleadoId, ids));
            }

            if (desdeUtc.HasValue)
                filtros.Add(builder.Gte(h => h.Fecha, desdeUtc.Value));

            if (hastaUtcExclusivo.HasValue)
                filtros.Add(builder.Lt(h => h.Fecha, hastaUtcExclusivo.Value));

            if (!string.IsNullOrWhiteSpace(estado))
                filtros.Add(builder.Eq(h => h.Estado, estado));

            if (!string.IsNullOrWhiteSpace(tipoHoraExtraId))
                filtros.Add(builder.Eq(h => h.TipoHoraExtraId, tipoHoraExtraId));

            var filter = filtros.Count == 0 ? builder.Empty : builder.And(filtros);
            return await _horasExtras
                .Find(filter)
                .SortByDescending(h => h.Fecha)
                .ThenByDescending(h => h.FechaCreacion)
                .ToListAsync();
        }

        public async Task<List<SolicitudHoraExtra>> GetHorasExtrasActivasEnFechaAsync(
            string empleadoId,
            DateTime fechaInicioUtc,
            DateTime fechaFinUtcExclusivo,
            string? excluirId = null)
        {
            var builder = Builders<SolicitudHoraExtra>.Filter;
            var filtros = new List<FilterDefinition<SolicitudHoraExtra>>
            {
                builder.Eq(h => h.EmpleadoId, empleadoId),
                builder.In(h => h.Estado, new[] { EstadosSolicitud.Pendiente, EstadosSolicitud.Aprobada }),
                builder.Gte(h => h.Fecha, fechaInicioUtc),
                builder.Lt(h => h.Fecha, fechaFinUtcExclusivo)
            };

            if (!string.IsNullOrWhiteSpace(excluirId))
                filtros.Add(builder.Ne(h => h.Id, excluirId));

            return await _horasExtras.Find(builder.And(filtros)).ToListAsync();
        }

        public async Task<SolicitudHoraExtra> CreateHoraExtraAsync(SolicitudHoraExtra horaExtra)
        {
            await _horasExtras.InsertOneAsync(horaExtra);
            return horaExtra;
        }

        public async Task UpdateHoraExtraAsync(SolicitudHoraExtra horaExtra) =>
            await _horasExtras.ReplaceOneAsync(h => h.Id == horaExtra.Id, horaExtra);
    }
}
