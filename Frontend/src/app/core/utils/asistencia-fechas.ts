const ZONA_COSTA_RICA = 'America/Costa_Rica';

export function fechaLocalCR(fecha: Date = new Date()): string {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: ZONA_COSTA_RICA,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit'
  }).format(fecha);
}

export function horaLocalCR(fecha: Date = new Date()): string {
  return new Intl.DateTimeFormat('es-CR', {
    timeZone: ZONA_COSTA_RICA,
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false
  }).format(fecha);
}

export function fechaHoraLocalCR(fecha: Date = new Date()): string {
  return new Intl.DateTimeFormat('es-CR', {
    timeZone: ZONA_COSTA_RICA,
    dateStyle: 'medium',
    timeStyle: 'medium'
  }).format(fecha);
}

/**
 * Convierte un ISO UTC del backend a un valor compatible con
 * <input type="datetime-local"> en hora de Costa Rica (sin zona).
 */
export function aInputLocalCR(iso: string): string {
  const fecha = new Date(iso);
  if (Number.isNaN(fecha.getTime())) return '';

  const partes = new Intl.DateTimeFormat('en-CA', {
    timeZone: ZONA_COSTA_RICA,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  }).formatToParts(fecha);

  const valor = (tipo: string) => partes.find((p) => p.type === tipo)?.value ?? '00';
  return `${valor('year')}-${valor('month')}-${valor('day')}T${valor('hour')}:${valor('minute')}`;
}

export function mesActualCR(): number {
  return Number(
    new Intl.DateTimeFormat('en-CA', { timeZone: ZONA_COSTA_RICA, month: '2-digit' }).format(new Date())
  );
}

export function anioActualCR(): number {
  return Number(
    new Intl.DateTimeFormat('en-CA', { timeZone: ZONA_COSTA_RICA, year: 'numeric' }).format(new Date())
  );
}

export const MESES = [
  { valor: 1, nombre: 'Enero' },
  { valor: 2, nombre: 'Febrero' },
  { valor: 3, nombre: 'Marzo' },
  { valor: 4, nombre: 'Abril' },
  { valor: 5, nombre: 'Mayo' },
  { valor: 6, nombre: 'Junio' },
  { valor: 7, nombre: 'Julio' },
  { valor: 8, nombre: 'Agosto' },
  { valor: 9, nombre: 'Setiembre' },
  { valor: 10, nombre: 'Octubre' },
  { valor: 11, nombre: 'Noviembre' },
  { valor: 12, nombre: 'Diciembre' }
];
