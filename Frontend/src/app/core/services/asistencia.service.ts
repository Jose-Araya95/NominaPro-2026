import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AjusteAsistencia,
  AjusteFiltros,
  AjustarMarcaDto,
  AsistenciaFiltros,
  MarcaAsistencia,
  RegistroAsistencia,
  ResumenMensual
} from '../models/asistencia.models';

@Injectable({
  providedIn: 'root'
})
export class AsistenciaService {
  private http = inject(HttpClient);
  private api = `${environment.apiUrl}/Asistencia`;

  registrarEntrada(): Observable<MarcaAsistencia> {
    return this.http.post<MarcaAsistencia>(`${this.api}/entrada`, {});
  }

  registrarSalida(): Observable<MarcaAsistencia> {
    return this.http.post<MarcaAsistencia>(`${this.api}/salida`, {});
  }

  getMisMarcas(filtros: AsistenciaFiltros = {}): Observable<MarcaAsistencia[]> {
    return this.http.get<MarcaAsistencia[]>(`${this.api}/mis-marcas`, {
      params: this.construirParams(filtros)
    });
  }

  getAsistenciaGeneral(filtros: AsistenciaFiltros = {}): Observable<RegistroAsistencia[]> {
    return this.http.get<RegistroAsistencia[]>(this.api, {
      params: this.construirParams(filtros)
    });
  }

  getMarca(id: string): Observable<MarcaAsistencia> {
    return this.http.get<MarcaAsistencia>(`${this.api}/${id}`);
  }

  getAsistenciaEmpleado(
    empleadoId: string,
    filtros: AsistenciaFiltros = {}
  ): Observable<RegistroAsistencia[]> {
    return this.http.get<RegistroAsistencia[]>(`${this.api}/empleado/${empleadoId}`, {
      params: this.construirParams(filtros)
    });
  }

  getResumenMensual(filtros: AsistenciaFiltros = {}): Observable<ResumenMensual> {
    return this.http.get<ResumenMensual>(`${this.api}/resumen-mensual`, {
      params: this.construirParams(filtros)
    });
  }

  ajustarMarca(id: string, dto: AjustarMarcaDto): Observable<{ mensaje: string }> {
    return this.http.put<{ mensaje: string }>(`${this.api}/${id}/ajustar`, dto);
  }

  getAjustes(filtros: AjusteFiltros = {}): Observable<AjusteAsistencia[]> {
    return this.http.get<AjusteAsistencia[]>(`${this.api}/ajustes`, {
      params: this.construirParams(filtros)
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
