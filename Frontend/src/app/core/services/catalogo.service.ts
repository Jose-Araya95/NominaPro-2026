import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Departamento,
  Feriado,
  MotivoLiquidacion,
  ParametroLey,
  TipoHoraExtra,
  TipoPermiso
} from '../models/catalogo.models';

@Injectable({
  providedIn: 'root'
})
export class CatalogoService {
  private http = inject(HttpClient);
  private api = environment.apiUrl;

  // Departamentos
  getDepartamentos(): Observable<Departamento[]> {
    return this.http.get<Departamento[]>(`${this.api}/departamentos`);
  }
  createDepartamento(data: Departamento): Observable<Departamento> {
    return this.http.post<Departamento>(`${this.api}/departamentos`, data);
  }
  updateDepartamento(id: string, data: Departamento): Observable<void> {
    return this.http.put<void>(`${this.api}/departamentos/${id}`, data);
  }

  // Tipos de Permiso
  getTiposPermiso(): Observable<TipoPermiso[]> {
    return this.http.get<TipoPermiso[]>(`${this.api}/tipos-permiso`);
  }
  createTipoPermiso(data: TipoPermiso): Observable<TipoPermiso> {
    return this.http.post<TipoPermiso>(`${this.api}/tipos-permiso`, data);
  }
  updateTipoPermiso(id: string, data: TipoPermiso): Observable<void> {
    return this.http.put<void>(`${this.api}/tipos-permiso/${id}`, data);
  }

  // Tipos de Hora Extra
  getTiposHoraExtra(): Observable<TipoHoraExtra[]> {
    return this.http.get<TipoHoraExtra[]>(`${this.api}/tipos-hora-extra`);
  }
  createTipoHoraExtra(data: TipoHoraExtra): Observable<TipoHoraExtra> {
    return this.http.post<TipoHoraExtra>(`${this.api}/tipos-hora-extra`, data);
  }
  updateTipoHoraExtra(id: string, data: TipoHoraExtra): Observable<void> {
    return this.http.put<void>(`${this.api}/tipos-hora-extra/${id}`, data);
  }

  // Motivos de Liquidación
  getMotivosLiquidacion(): Observable<MotivoLiquidacion[]> {
    return this.http.get<MotivoLiquidacion[]>(`${this.api}/motivos-liquidacion`);
  }
  createMotivoLiquidacion(data: MotivoLiquidacion): Observable<MotivoLiquidacion> {
    return this.http.post<MotivoLiquidacion>(`${this.api}/motivos-liquidacion`, data);
  }
  updateMotivoLiquidacion(id: string, data: MotivoLiquidacion): Observable<void> {
    return this.http.put<void>(`${this.api}/motivos-liquidacion/${id}`, data);
  }

  // Feriados
  getFeriados(): Observable<Feriado[]> {
    return this.http.get<Feriado[]>(`${this.api}/feriados`);
  }
  createFeriado(data: Feriado): Observable<Feriado> {
    return this.http.post<Feriado>(`${this.api}/feriados`, data);
  }
  updateFeriado(id: string, data: Feriado): Observable<void> {
    return this.http.put<void>(`${this.api}/feriados/${id}`, data);
  }

  // Parámetros de Ley
  getParametrosLey(): Observable<ParametroLey[]> {
    return this.http.get<ParametroLey[]>(`${this.api}/parametros-ley`);
  }
  createParametroLey(data: ParametroLey): Observable<ParametroLey> {
    return this.http.post<ParametroLey>(`${this.api}/parametros-ley`, data);
  }
  updateParametroLey(id: string, data: ParametroLey): Observable<void> {
    return this.http.put<void>(`${this.api}/parametros-ley/${id}`, data);
  }
}
