import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { AsistenciaService } from '../../../core/services/asistencia.service';
import { AsistenciaFiltros, RegistroAsistencia } from '../../../core/models/asistencia.models';
import { AsistenciaFiltrosComponent } from '../components/asistencia-filtros.component';

@Component({
  selector: 'app-historial-asistencia',
  standalone: true,
  imports: [CommonModule, RouterLink, AsistenciaFiltrosComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Historial de Asistencia</h4>
        <small class="text-muted">Entradas, salidas, horas trabajadas e incidencias</small>
      </div>
      <a routerLink="/asistencia/mi-asistencia" class="btn btn-sm btn-outline-primary">
        <i class="bi bi-clock me-1"></i>Mi asistencia
      </a>
    </div>

    @if (error()) {
      <div class="alert alert-danger alert-dismissible fade show py-2 small" role="alert">
        <i class="bi bi-exclamation-triangle-fill me-1"></i> {{ error() }}
        <button type="button" class="btn-close btn-sm" (click)="error.set(null)"></button>
      </div>
    }

    <app-asistencia-filtros
      [mostrarEmpleado]="false"
      [mostrarDepartamento]="false"
      [cargando]="cargando()"
      (filtros)="aplicarFiltros($event)"
    />

    <div class="d-flex justify-content-end mb-2">
      <div class="form-check form-switch small">
        <input
          class="form-check-input"
          type="checkbox"
          id="mostrarNoLaborales"
          [checked]="mostrarNoLaborales()"
          (change)="mostrarNoLaborales.set($any($event.target).checked)"
        />
        <label class="form-check-label" for="mostrarNoLaborales">Mostrar días no laborales</label>
      </div>
    </div>

    <div class="card border-0 shadow-sm">
      <div class="card-body p-0">
        @if (cargando()) {
          <div class="p-3 text-center text-muted small">
            <span class="spinner-border spinner-border-sm me-2"></span>Cargando historial...
          </div>
        } @else if (registrosVisibles().length === 0) {
          <div class="p-3 text-center text-muted small">No hay registros para el período seleccionado.</div>
        } @else {
          <div class="table-responsive">
            <table class="table table-hover align-middle mb-0 small">
              <thead class="table-light">
                <tr>
                  <th>Fecha</th>
                  <th>Entrada</th>
                  <th>Salida</th>
                  <th>Horas</th>
                  <th>Estado</th>
                  <th>Incidencias</th>
                </tr>
              </thead>
              <tbody>
                @for (registro of registrosVisibles(); track registro.fecha + '-' + (registro.entradaId ?? registro.salidaId ?? 'x')) {
                  <tr>
                    <td>
                      <div class="fw-semibold">{{ registro.fecha }}</div>
                      <div class="text-muted" style="font-size: 0.75rem;">{{ registro.diaSemana }}</div>
                    </td>
                    <td>
                      @if (registro.horaEntrada) {
                        <span [class.text-danger]="registro.esTardia" [class.fw-semibold]="registro.esTardia">
                          {{ registro.horaEntrada | date: 'HH:mm:ss' : '-0600' }}
                        </span>
                        <div class="text-muted" style="font-size: 0.7rem;">Prog. {{ registro.horarioEntrada }}</div>
                      } @else {
                        <span class="text-muted">—</span>
                      }
                    </td>
                    <td>
                      @if (registro.horaSalida) {
                        <span [class.text-danger]="registro.esSalidaAnticipada" [class.fw-semibold]="registro.esSalidaAnticipada">
                          {{ registro.horaSalida | date: 'HH:mm:ss' : '-0600' }}
                        </span>
                        <div class="text-muted" style="font-size: 0.7rem;">Prog. {{ registro.horarioSalida }}</div>
                      } @else {
                        <span class="text-muted">—</span>
                      }
                    </td>
                    <td class="fw-semibold">{{ registro.horasTrabajadas | number: '1.2-2' }}</td>
                    <td>
                      <span class="badge" [ngClass]="claseEstado(registro.estado)">{{ registro.estado }}</span>
                    </td>
                    <td>
                      @if (registro.esTardia) {
                        <span class="badge bg-warning text-dark me-1">Tardía {{ registro.minutosTardia }} min</span>
                      }
                      @if (registro.esSalidaAnticipada) {
                        <span class="badge bg-warning text-dark me-1">Salida anticipada {{ registro.minutosSalidaAnticipada }} min</span>
                      }
                      @for (observacion of registro.observaciones; track observacion) {
                        <div class="text-muted" style="font-size: 0.72rem;">{{ observacion }}</div>
                      }
                      @if (!registro.esTardia && !registro.esSalidaAnticipada && registro.observaciones.length === 0) {
                        <span class="text-muted">—</span>
                      }
                    </td>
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
export class HistorialAsistenciaComponent implements OnInit {
  private authService = inject(AuthService);
  private asistenciaService = inject(AsistenciaService);

  registros = signal<RegistroAsistencia[]>([]);
  cargando = signal(false);
  error = signal<string | null>(null);
  filtros = signal<AsistenciaFiltros>({});
  mostrarNoLaborales = signal(false);

  registrosVisibles = computed(() =>
    this.mostrarNoLaborales()
      ? this.registros()
      : this.registros().filter((r) => r.estado !== 'NoLaboral')
  );

  ngOnInit(): void {
    this.cargar();
  }

  aplicarFiltros(filtros: AsistenciaFiltros): void {
    this.filtros.set(filtros);
    this.cargar();
  }

  cargar(): void {
    const empleadoId = this.authService.currentUser()?.empleadoId;
    if (!empleadoId) {
      this.error.set('Tu usuario no está vinculado a un empleado. Contactá a Recursos Humanos.');
      return;
    }

    this.cargando.set(true);
    this.error.set(null);

    this.asistenciaService.getAsistenciaEmpleado(empleadoId, this.filtros()).subscribe({
      next: (registros) => {
        this.registros.set(registros);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.error.set(this.mensajeError(err));
      }
    });
  }

  claseEstado(estado: string): string {
    switch (estado) {
      case 'Completa':
        return 'bg-success';
      case 'Incompleta':
        return 'bg-warning text-dark';
      case 'EnCurso':
        return 'bg-info text-dark';
      case 'Ausente':
        return 'bg-danger';
      case 'Justificado':
        return 'bg-info text-dark';
      case 'Feriado':
        return 'bg-primary';
      default:
        return 'bg-secondary';
    }
  }

  private mensajeError(err: any): string {
    return err?.error?.mensaje || err?.error?.title || 'No fue posible cargar el historial.';
  }
}
