export interface Departamento {
  id?: string;
  nombre: string;
  descripcion: string;
}

export interface TipoPermiso {
  id?: string;
  nombre: string;
  descripcion: string;
}

export interface TipoHoraExtra {
  id?: string;
  nombre: string;
  recargo: number;
}

export interface MotivoLiquidacion {
  id?: string;
  nombre: string;
  descripcion: string;
}

export interface Feriado {
  id?: string;
  nombre: string;
  fecha: string;
}

export interface ParametroLey {
  id?: string;
  tipo: string;
  nombre: string;
  valor: number;
  limiteInferior?: number | null;
  limiteSuperior?: number | null;
}
