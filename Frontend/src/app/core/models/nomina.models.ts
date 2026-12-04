export interface Rubro {
  concepto: string;
  monto: number;
  deduccion: boolean;
}
export interface DocumentoNomina {
  id: string;
  estado: string;
}
export interface Planilla extends DocumentoNomina {
  desde: string;
  hasta: string;
  frecuencia: string;
}
export interface DetallePlanilla {
  id: string;
  nombre: string;
  departamento: string;
  desde: string;
  hasta: string;
  diasVacaciones: number;
  baseImponible: number;
  rubros: Rubro[];
  neto: number;
}
export interface Liquidacion extends DocumentoNomina {
  nombre: string;
  motivo: string;
  fechaSalida: string;
  pendienteDesde: string;
  rubros: Rubro[];
  neto: number;
}
export interface Boleta {
  id: string;
  detalle: DetallePlanilla;
}
export interface ResumenNomina {
  planillaId: string;
  desde: string;
  hasta: string;
  departamento: string;
  empleados: number;
  ingresos: number;
  deducciones: number;
  neto: number;
}
