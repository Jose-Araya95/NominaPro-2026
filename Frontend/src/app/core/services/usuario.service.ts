import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateUsuarioDto, UpdateUsuarioDto, Usuario } from '../models/usuario.models';

@Injectable({
  providedIn: 'root'
})
export class UsuarioService {
  private http = inject(HttpClient);
  private api = `${environment.apiUrl}/Usuarios`;

  getAll(): Observable<Usuario[]> {
    return this.http.get<Usuario[]>(this.api);
  }

  create(dto: CreateUsuarioDto): Observable<Usuario> {
    return this.http.post<Usuario>(this.api, dto);
  }

  update(id: string, dto: UpdateUsuarioDto): Observable<void> {
    return this.http.put<void>(`${this.api}/${id}`, dto);
  }

  cambiarEstado(id: string, activo: boolean): Observable<Usuario> {
    return this.http.patch<Usuario>(`${this.api}/${id}/estado`, { activo });
  }
}

