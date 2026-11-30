using NominaPro.API.DTOs.Solicitudes;
using NominaPro.API.Entities;
using NominaPro.API.Helpers;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Services
{
    public class SolicitudConsultaService : ISolicitudConsultaService
    {
        private readonly ISolicitudRepository _solicitudRepo;

        public SolicitudConsultaService(ISolicitudRepository solicitudRepo)
        {
            _solicitudRepo = solicitudRepo;
        }

        public async Task<List<DiaJustificadoDto>> ObtenerPermisosYVacacionesAprobadasAsync(
            IEnumerable<string> empleadosIds,
            DateOnly desde,
            DateOnly hasta)
        {
            var ids = empleadosIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
            if (ids.Count == 0 || desde > hasta)
                return new List<DiaJustificadoDto>();

            var desdeUtc = HoraCostaRica.InicioDiaUtc(desde);
            var hastaUtcExclusivo = HoraCostaRica.FinDiaUtcExclusivo(hasta);

            var permisosTask = _solicitudRepo.GetPermisosAsync(
                empleadosIds: ids,
                desdeUtc: desdeUtc,
                hastaUtcExclusivo: hastaUtcExclusivo,
                estado: EstadosSolicitud.Aprobada);

            var vacacionesTask = _solicitudRepo.GetVacacionesAsync(
                empleadosIds: ids,
                desdeUtc: desdeUtc,
                hastaUtcExclusivo: hastaUtcExclusivo,
                estado: EstadosSolicitud.Aprobada);

            await Task.WhenAll(permisosTask, vacacionesTask);

            var resultado = new List<DiaJustificadoDto>();

            foreach (var p in permisosTask.Result)
            {
                var inicio = HoraCostaRica.FechaLocal(p.FechaHoraInicio);
                var fin = HoraCostaRica.FechaLocal(p.FechaHoraFin);
                if (fin < inicio) fin = inicio;

                resultado.Add(new DiaJustificadoDto
                {
                    EmpleadoId = p.EmpleadoId,
                    FechaInicio = inicio,
                    FechaFin = fin,
                    Origen = "Permiso",
                    ConGoceSalario = p.ConGoceSalario
                });
            }

            foreach (var v in vacacionesTask.Result)
            {
                var inicio = HoraCostaRica.FechaLocal(v.FechaInicio);
                var fin = HoraCostaRica.FechaLocal(v.FechaFin);
                if (fin < inicio) fin = inicio;

                resultado.Add(new DiaJustificadoDto
                {
                    EmpleadoId = v.EmpleadoId,
                    FechaInicio = inicio,
                    FechaFin = fin,
                    Origen = "Vacacion",
                    ConGoceSalario = true
                });
            }

            return resultado;
        }
    }
}
