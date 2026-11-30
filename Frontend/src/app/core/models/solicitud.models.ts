export type EstadoSolicitud = 'Pendiente' | 'Aprobada' | 'Rechazada' | 'Cancelada';

export interface HistorialEstado {
  estadoAnterior?: string | null;
  estadoNuevo: string;
  usuarioId: string;
  usuarioNombre: string;
  observacion?: string | null;
  fecha: string;
}

export interface ResolucionSolicitudDto {
  observacion?: string | null;
}

// ------------------------------------------------------------------
// Permisos
// ------------------------------------------------------------------

export interface CrearPermisoDto {
  tipoPermisoId: string;
  fechaHoraInicio: string;
  fechaHoraFin: string;
  motivo: string;
  conGoceSalario: boolean;
}

export interface PermisoFiltro {
  empleadoId?: string;
  fechaInicio?: string;
  fechaFin?: string;
  estado?: string;
  tipoPermisoId?: string;
  soloEquipo?: boolean;
}

export interface PermisoSolicitud {
  id: string;
  empleadoId: string;
  empleadoNombre: string;
  empleadoIdentificacion: string;
  departamentoId: string;
  departamentoNombre: string;
  empleadoFotoBase64?: string | null;
  tipoPermisoId: string;
  tipoPermisoNombre: string;
  fechaHoraInicio: string;
  fechaHoraFin: string;
  horasSolicitadas: number;
  motivo: string;
  conGoceSalario: boolean;
  estado: EstadoSolicitud;
  aprobadorId?: string | null;
  aprobadorNombre?: string | null;
  observacion?: string | null;
  fechaCreacion: string;
  fechaResolucion?: string | null;
  historialEstados: HistorialEstado[];
}

// ------------------------------------------------------------------
// Vacaciones
// ------------------------------------------------------------------

export interface CrearVacacionDto {
  fechaInicio: string;
  fechaFin: string;
}

export interface VacacionFiltro {
  empleadoId?: string;
  fechaInicio?: string;
  fechaFin?: string;
  estado?: string;
  soloEquipo?: boolean;
}

export interface VacacionSolicitud {
  id: string;
  empleadoId: string;
  empleadoNombre: string;
  empleadoIdentificacion: string;
  departamentoId: string;
  departamentoNombre: string;
  empleadoFotoBase64?: string | null;
  fechaInicio: string;
  fechaFin: string;
  diasSolicitados: number;
  estado: EstadoSolicitud;
  aprobadorId?: string | null;
  aprobadorNombre?: string | null;
  observacion?: string | null;
  fechaCreacion: string;
  fechaResolucion?: string | null;
  historialEstados: HistorialEstado[];
}

export interface SaldoVacaciones {
  empleadoId: string;
  empleadoNombre: string;
  fechaIngreso: string;
  semanasLaboradas: number;
  diasPor50Semanas: number;
  diasAcumulados: number;
  diasDisfrutados: number;
  diasEnSolicitudesPendientes: number;
  saldoDisponible: number;
}

export interface MovimientoVacacion {
  id: string;
  empleadoId: string;
  tipoMovimiento: string;
  dias: number;
  fecha: string;
  solicitudId?: string | null;
  descripcion?: string | null;
}

// ------------------------------------------------------------------
// Horas Extras
// ------------------------------------------------------------------

export interface CrearHoraExtraDto {
  fecha: string;
  horaInicio: string;
  horaFin: string;
  tipoHoraExtraId: string;
  justificacion: string;
}

export interface HoraExtraFiltro {
  empleadoId?: string;
  departamentoId?: string;
  fechaInicio?: string;
  fechaFin?: string;
  estado?: string;
  tipoHoraExtraId?: string;
  soloEquipo?: boolean;
}

export interface HoraExtraSolicitud {
  id: string;
  empleadoId: string;
  empleadoNombre: string;
  empleadoIdentificacion: string;
  departamentoId: string;
  departamentoNombre: string;
  empleadoFotoBase64?: string | null;
  fecha: string;
  horaInicio: string;
  horaFin: string;
  tipoHoraExtraId: string;
  tipoHoraExtraNombre: string;
  recargo: number;
  justificacion: string;
  estado: EstadoSolicitud;
  aprobadorId?: string | null;
  aprobadorNombre?: string | null;
  observacion?: string | null;
  horasValidadas: number;
  montoCalculado: number;
  fechaCreacion: string;
  fechaResolucion?: string | null;
  historialEstados: HistorialEstado[];
}

export interface ReporteHoraExtraEmpleado {
  empleadoId: string;
  empleadoNombre: string;
  departamentoId: string;
  departamentoNombre: string;
  cantidadSolicitudes: number;
  aprobadas: number;
  pendientes: number;
  rechazadas: number;
  totalHorasValidadas: number;
  totalMontoAprobado: number;
}

export interface ReporteHorasExtras {
  desde: string;
  hasta: string;
  totalSolicitudes: number;
  totalHoras: number;
  totalMonto: number;
  porEmpleado: ReporteHoraExtraEmpleado[];
}
