export type TipoMarca = 'Entrada' | 'Salida';

export type EstadoAsistencia =
  | 'Completa'
  | 'Incompleta'
  | 'EnCurso'
  | 'Ausente'
  | 'NoLaboral'
  | 'Feriado';

export interface MarcaAsistencia {
  id: string;
  empleadoId: string;
  empleadoNombre: string;
  departamentoId: string;
  departamentoNombre: string;
  tipoMarca: TipoMarca;
  fechaHora: string;
  esTardia: boolean;
  esSalidaAnticipada: boolean;
  minutosDesviacion: number;
}

export interface RegistroAsistencia {
  empleadoId: string;
  empleadoNombre: string;
  departamentoId: string;
  departamentoNombre: string;
  fecha: string;
  diaSemana: string;
  horaEntrada: string | null;
  horaSalida: string | null;
  horarioEntrada: string;
  horarioSalida: string;
  horasTrabajadas: number;
  estado: EstadoAsistencia;
  esTardia: boolean;
  esSalidaAnticipada: boolean;
  minutosTardia: number;
  minutosSalidaAnticipada: number;
  entradaId?: string | null;
  salidaId?: string | null;
  observaciones: string[];
}

export interface ResumenEmpleado {
  empleadoId: string;
  empleadoNombre: string;
  departamentoId: string;
  departamentoNombre: string;
  diasLaborables: number;
  diasLaborados: number;
  tardias: number;
  salidasAnticipadas: number;
  ausenciasJustificadas: number;
  ausenciasInjustificadas: number;
  jornadasIncompletas: number;
  horasTrabajadas: number;
  horasOrdinarias: number;
  horasExtraEstimadas: number;
  notaClasificacion: string;
}

export interface TotalesResumen {
  diasLaborables: number;
  diasLaborados: number;
  tardias: number;
  salidasAnticipadas: number;
  ausenciasJustificadas: number;
  ausenciasInjustificadas: number;
  jornadasIncompletas: number;
  horasTrabajadas: number;
  horasOrdinarias: number;
  horasExtraEstimadas: number;
}

export interface ResumenMensual {
  mes: number;
  anio: number;
  desde: string;
  hasta: string;
  resumenes: ResumenEmpleado[];
  totales: TotalesResumen;
  notaClasificacion: string;
}

export interface AjusteAsistencia {
  id: string;
  marcaId: string;
  empleadoId: string;
  empleadoNombre: string;
  tipoMarca: string;
  fechaHoraAnterior: string;
  fechaHoraNueva: string;
  justificacion: string;
  modificadoPor: string;
  modificadoPorNombre: string;
  modificadoPorCorreo: string;
  fechaModificacion: string;
}

export interface AsistenciaFiltros {
  empleadoId?: string | null;
  departamentoId?: string | null;
  fechaInicio?: string | null;
  fechaFin?: string | null;
  mes?: number | null;
  anio?: number | null;
  tipoMarca?: string | null;
}

export interface AjusteFiltros {
  empleadoId?: string | null;
  marcaId?: string | null;
  fechaInicio?: string | null;
  fechaFin?: string | null;
  mes?: number | null;
  anio?: number | null;
}

export interface AjustarMarcaDto {
  fechaHoraNueva: string;
  justificacion: string;
}
