import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AsistenciaService } from '../../../core/services/asistencia.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { AjusteAsistencia, AjusteFiltros, AsistenciaFiltros } from '../../../core/models/asistencia.models';
import { Empleado } from '../../../core/models/empleado.models';
import { AsistenciaFiltrosComponent } from '../components/asistencia-filtros.component';

@Component({
  selector: 'app-ajustes-historial',
  standalone: true,
  imports: [CommonModule, RouterLink, AsistenciaFiltrosComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Historial de Ajustes</h4>
        <small class="text-muted">Trazabilidad de las correcciones manuales de marcaciones</small>
      </div>
      <a routerLink="/asistencia/ajustes" class="btn btn-sm btn-outline-primary">
        <i class="bi bi-pencil-square me-1"></i>Ajustar asistencia
      </a>
    </div>

    @if (error()) {
      <div class="alert alert-danger alert-dismissible fade show py-2 small" role="alert">
        <i class="bi bi-exclamation-triangle-fill me-1"></i> {{ error() }}
        <button type="button" class="btn-close btn-sm" (click)="error.set(null)"></button>
      </div>
    }

    <app-asistencia-filtros
      [empleados]="empleados()"
      [mostrarDepartamento]="false"
      [cargando]="cargando()"
      (filtros)="aplicarFiltros($event)"
    />

    <div class="card border-0 shadow-sm">
      <div class="card-body p-0">
        @if (cargando()) {
          <div class="p-3 text-center text-muted small">
            <span class="spinner-border spinner-border-sm me-2"></span>Cargando ajustes...
          </div>
        } @else if (ajustes().length === 0) {
          <div class="p-3 text-center text-muted small">No hay ajustes registrados para el período seleccionado.</div>
        } @else {
          <div class="table-responsive">
            <table class="table table-hover align-middle mb-0 small">
              <thead class="table-light">
                <tr>
                  <th>Empleado</th>
                  <th>Marcación</th>
                  <th>Fecha anterior</th>
                  <th>Fecha nueva</th>
                  <th>Justificación</th>
                  <th>Modificado por</th>
                  <th>Fecha de modificación</th>
                </tr>
              </thead>
              <tbody>
                @for (ajuste of ajustes(); track ajuste.id) {
                  <tr>
                    <td class="fw-semibold">{{ ajuste.empleadoNombre }}</td>
                    <td>
                      <span class="badge" [class.bg-success]="ajuste.tipoMarca === 'Entrada'" [class.bg-danger]="ajuste.tipoMarca === 'Salida'" [class.bg-secondary]="!ajuste.tipoMarca">
                        {{ ajuste.tipoMarca || 'Marca' }}
                      </span>
                      <div class="text-muted" style="font-size: 0.7rem;" [title]="ajuste.marcaId">
                        {{ ajuste.marcaId }}
                      </div>
                    </td>
                    <td>{{ ajuste.fechaHoraAnterior | date: 'dd/MM/yyyy HH:mm:ss' : '-0600' }}</td>
                    <td class="fw-semibold">{{ ajuste.fechaHoraNueva | date: 'dd/MM/yyyy HH:mm:ss' : '-0600' }}</td>
                    <td style="max-width: 260px;">{{ ajuste.justificacion }}</td>
                    <td>
                      <div>{{ ajuste.modificadoPorNombre }}</div>
                      <div class="text-muted" style="font-size: 0.72rem;">{{ ajuste.modificadoPorCorreo }}</div>
                    </td>
                    <td>{{ ajuste.fechaModificacion | date: 'dd/MM/yyyy HH:mm:ss' : '-0600' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </div>
    </div>
  `
})
export class AjustesHistorialComponent implements OnInit {
  private asistenciaService = inject(AsistenciaService);
  private empleadoService = inject(EmpleadoService);

  ajustes = signal<AjusteAsistencia[]>([]);
  empleados = signal<Empleado[]>([]);
  cargando = signal(false);
  error = signal<string | null>(null);
  filtros = signal<AjusteFiltros>({});

  ngOnInit(): void {
    this.empleadoService.getAll().subscribe({
      next: (empleados) => this.empleados.set(empleados),
      error: () => this.empleados.set([])
    });

    this.cargar();
  }

  aplicarFiltros(filtros: AsistenciaFiltros): void {
    this.filtros.set({
      empleadoId: filtros.empleadoId,
      fechaInicio: filtros.fechaInicio,
      fechaFin: filtros.fechaFin
    });
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.error.set(null);

    this.asistenciaService.getAjustes(this.filtros()).subscribe({
      next: (ajustes) => {
        this.ajustes.set(ajustes);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.error.set(this.mensajeError(err));
      }
    });
  }

  private mensajeError(err: any): string {
    return err?.error?.mensaje || err?.error?.title || 'No fue posible cargar el historial de ajustes.';
  }
}
