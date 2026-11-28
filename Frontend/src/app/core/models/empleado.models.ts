export interface HorarioEmpleado {
  horaEntrada: string;
  horaSalida: string;
  diasLaborales: string[];
}

export interface Empleado {
  id: string;
  identificacion: string;
  nombre: string;
  departamentoId: string;
  departamentoNombre: string;
  puesto: string;
  jefaturaId?: string | null;
  jefaturaNombre?: string | null;
  fechaIngreso: string;
  salarioBase: number;
  tipoJornada: string;
  horario: HorarioEmpleado;
  fotoBase64?: string | null;
  activo: boolean;
}

export interface CreateEmpleadoDto {
  identificacion: string;
  nombre: string;
  departamentoId: string;
  puesto: string;
  jefaturaId?: string | null;
  fechaIngreso: string;
  salarioBase: number;
  tipoJornada: string;
  horario: HorarioEmpleado;
  fotoBase64?: string | null;
}

export interface UpdateEmpleadoDto extends CreateEmpleadoDto {
  activo: boolean;
}
