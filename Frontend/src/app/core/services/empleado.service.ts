import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateEmpleadoDto, Empleado, UpdateEmpleadoDto } from '../models/empleado.models';

@Injectable({
  providedIn: 'root'
})
export class EmpleadoService {
  private http = inject(HttpClient);
  private api = `${environment.apiUrl}/Empleados`;

  getAll(): Observable<Empleado[]> {
    return this.http.get<Empleado[]>(this.api);
  }

  getById(id: string): Observable<Empleado> {
    return this.http.get<Empleado>(`${this.api}/${id}`);
  }

  create(dto: CreateEmpleadoDto): Observable<Empleado> {
    return this.http.post<Empleado>(this.api, dto);
  }

  update(id: string, dto: UpdateEmpleadoDto): Observable<void> {
    return this.http.put<void>(`${this.api}/${id}`, dto);
  }

  inactivar(id: string): Observable<void> {
    return this.http.patch<void>(`${this.api}/${id}/inactivar`, {});
  }
}
