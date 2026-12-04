import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DocumentoNomina, ResumenNomina } from '../models/nomina.models';

@Injectable({ providedIn: 'root' })
export class NominaService {
  private http = inject(HttpClient);
  private base = environment.apiUrl + '/';

  consultar<T>(ruta: string) {
    return firstValueFrom(this.http.get<T>(this.base + ruta));
  }

  reporte(filtro: Record<string, string>) {
    const params = Object.fromEntries(Object.entries(filtro).filter(([, valor]) => valor));
    return firstValueFrom(this.http.get<ResumenNomina[]>(this.base + 'planillas/reporte', { params }));
  }

  crear(recurso: string, datos: object) {
    return firstValueFrom(this.http.post<DocumentoNomina>(this.base + recurso, datos));
  }

  transicion(recurso: string, id: string, accion: 'calcular' | 'aprobar' | 'pagar') {
    const url = this.base + recurso + '/' + id + '/' + accion;
    return firstValueFrom(accion === 'calcular' ? this.http.post(url, {}) : this.http.patch(url, {}));
  }

  pdf(recurso: string, id: string) {
    return firstValueFrom(this.http.get(this.base + recurso + '/' + id + '/pdf', {responseType: 'blob'}));
  }
}
