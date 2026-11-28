export interface Usuario {
  id: string;
  empleadoId?: string | null;
  empleadoNombre: string;
  correo: string;
  rol: 'Empleado' | 'Jefatura' | 'RRHHNomina';
}

export interface CreateUsuarioDto {
  empleadoId?: string | null;
  correo: string;
  password: string;
  rol: 'Empleado' | 'Jefatura' | 'RRHHNomina';
}

export interface UpdateUsuarioDto {
  empleadoId?: string | null;
  correo: string;
  password?: string | null;
  rol: 'Empleado' | 'Jefatura' | 'RRHHNomina';
}
