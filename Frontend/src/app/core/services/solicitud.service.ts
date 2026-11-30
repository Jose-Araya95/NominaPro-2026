import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CrearHoraExtraDto,
  CrearPermisoDto,
  CrearVacacionDto,
  HoraExtraFiltro,
  HoraExtraSolicitud,
  MovimientoVacacion,
  PermisoFiltro,
  PermisoSolicitud,
  ReporteHorasExtras,
  ResolucionSolicitudDto,
  SaldoVacaciones,
  VacacionFiltro,
  VacacionSolicitud
} from '../models/solicitud.models';

@Injectable({
  providedIn: 'root'
})
export class SolicitudService {
  private http = inject(HttpClient);
  private api = environment.apiUrl;

  // ------------------------------------------------------------------
  // Permisos
  // ------------------------------------------------------------------

  crearPermiso(dto: CrearPermisoDto): Observable<PermisoSolicitud> {
    return this.http.post<PermisoSolicitud>(`${this.api}/permisos`, dto);
  }

  getPermisos(filtro: PermisoFiltro = {}): Observable<PermisoSolicitud[]> {
    return this.http.get<PermisoSolicitud[]>(`${this.api}/permisos`, {
      params: this.construirParams(filtro)
    });
  }

  getPermisoById(id: string): Observable<PermisoSolicitud> {
    return this.http.get<PermisoSolicitud>(`${this.api}/permisos/${id}`);
  }

  actualizarPermiso(id: string, dto: CrearPermisoDto): Observable<PermisoSolicitud> {
    return this.http.put<PermisoSolicitud>(`${this.api}/permisos/${id}`, dto);
  }

  cancelarPermiso(id: string): Observable<PermisoSolicitud> {
    return this.http.patch<PermisoSolicitud>(`${this.api}/permisos/${id}/cancelar`, {});
  }

  aprobarPermiso(id: string, dto: ResolucionSolicitudDto = {}): Observable<PermisoSolicitud> {
    return this.http.patch<PermisoSolicitud>(`${this.api}/permisos/${id}/aprobar`, dto);
  }

  rechazarPermiso(id: string, dto: ResolucionSolicitudDto): Observable<PermisoSolicitud> {
    return this.http.patch<PermisoSolicitud>(`${this.api}/permisos/${id}/rechazar`, dto);
  }

  // ------------------------------------------------------------------
  // Vacaciones
  // ------------------------------------------------------------------

  crearVacacion(dto: CrearVacacionDto): Observable<VacacionSolicitud> {
    return this.http.post<VacacionSolicitud>(`${this.api}/vacaciones`, dto);
  }

  getVacaciones(filtro: VacacionFiltro = {}): Observable<VacacionSolicitud[]> {
    return this.http.get<VacacionSolicitud[]>(`${this.api}/vacaciones`, {
      params: this.construirParams(filtro)
    });
  }

  getVacacionById(id: string): Observable<VacacionSolicitud> {
    return this.http.get<VacacionSolicitud>(`${this.api}/vacaciones/${id}`);
  }

  actualizarVacacion(id: string, dto: CrearVacacionDto): Observable<VacacionSolicitud> {
    return this.http.put<VacacionSolicitud>(`${this.api}/vacaciones/${id}`, dto);
  }

  cancelarVacacion(id: string): Observable<VacacionSolicitud> {
    return this.http.patch<VacacionSolicitud>(`${this.api}/vacaciones/${id}/cancelar`, {});
  }

  aprobarVacacion(id: string, dto: ResolucionSolicitudDto = {}): Observable<VacacionSolicitud> {
    return this.http.patch<VacacionSolicitud>(`${this.api}/vacaciones/${id}/aprobar`, dto);
  }

  rechazarVacacion(id: string, dto: ResolucionSolicitudDto): Observable<VacacionSolicitud> {
    return this.http.patch<VacacionSolicitud>(`${this.api}/vacaciones/${id}/rechazar`, dto);
  }

  getSaldoVacaciones(empleadoId: string): Observable<SaldoVacaciones> {
    return this.http.get<SaldoVacaciones>(`${this.api}/vacaciones/saldo/${empleadoId}`);
  }

  getMovimientosVacaciones(empleadoId: string): Observable<MovimientoVacacion[]> {
    return this.http.get<MovimientoVacacion[]>(`${this.api}/vacaciones/movimientos/${empleadoId}`);
  }

  // ------------------------------------------------------------------
  // Horas Extras
  // ------------------------------------------------------------------

  crearHoraExtra(dto: CrearHoraExtraDto): Observable<HoraExtraSolicitud> {
    return this.http.post<HoraExtraSolicitud>(`${this.api}/horas-extras`, dto);
  }

  getHorasExtras(filtro: HoraExtraFiltro = {}): Observable<HoraExtraSolicitud[]> {
    return this.http.get<HoraExtraSolicitud[]>(`${this.api}/horas-extras`, {
      params: this.construirParams(filtro)
    });
  }

  getHoraExtraById(id: string): Observable<HoraExtraSolicitud> {
    return this.http.get<HoraExtraSolicitud>(`${this.api}/horas-extras/${id}`);
  }

  actualizarHoraExtra(id: string, dto: CrearHoraExtraDto): Observable<HoraExtraSolicitud> {
    return this.http.put<HoraExtraSolicitud>(`${this.api}/horas-extras/${id}`, dto);
  }

  cancelarHoraExtra(id: string): Observable<HoraExtraSolicitud> {
    return this.http.patch<HoraExtraSolicitud>(`${this.api}/horas-extras/${id}/cancelar`, {});
  }

  aprobarHoraExtra(id: string, dto: ResolucionSolicitudDto = {}): Observable<HoraExtraSolicitud> {
    return this.http.patch<HoraExtraSolicitud>(`${this.api}/horas-extras/${id}/aprobar`, dto);
  }

  rechazarHoraExtra(id: string, dto: ResolucionSolicitudDto): Observable<HoraExtraSolicitud> {
    return this.http.patch<HoraExtraSolicitud>(`${this.api}/horas-extras/${id}/rechazar`, dto);
  }

  getReporteHorasExtras(filtro: HoraExtraFiltro = {}): Observable<ReporteHorasExtras> {
    return this.http.get<ReporteHorasExtras>(`${this.api}/horas-extras/reporte`, {
      params: this.construirParams(filtro)
    });
  }

  private construirParams(filtros: object): HttpParams {
    let params = new HttpParams();
    Object.entries(filtros as Record<string, unknown>).forEach(([clave, valor]) => {
      if (valor !== null && valor !== undefined && valor !== '') {
        params = params.set(clave, String(valor));
      }
    });
    return params;
  }
}
