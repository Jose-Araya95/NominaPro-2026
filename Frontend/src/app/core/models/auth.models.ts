export interface LoginRequest {
  correo: string;
  password: string;
}

export interface UserProfile {
  id: string;
  empleadoId?: string | null;
  nombre: string;
  correo: string;
  rol: 'Empleado' | 'Jefatura' | 'RRHHNomina';
}

export interface LoginResponse {
  token: string;
  expiracion: string;
  usuario: UserProfile;
}
