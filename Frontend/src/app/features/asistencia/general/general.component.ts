import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/services/auth.service';
import { AsistenciaService } from '../../../core/services/asistencia.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { Empleado } from '../../../core/models/empleado.models';
import { Departamento } from '../../../core/models/catalogo.models';
import { AsistenciaFiltros, RegistroAsistencia } from '../../../core/models/asistencia.models';
import { AsistenciaFiltrosComponent } from '../components/asistencia-filtros.component';

@Component({
  selector: 'app-asistencia-general',
  standalone: true,
  imports: [CommonModule, AsistenciaFiltrosComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Asistencia General</h4>
        <small class="text-muted">Marcaciones de los colaboradores con incidencias detectadas</small>
      </div>
    </div>

    @if (error()) {
      <div class="alert alert-danger alert-dismissible fade show py-2 small" role="alert">
        <i class="bi bi-exclamation-triangle-fill me-1"></i> {{ error() }}
        <button type="button" class="btn-close btn-sm" (click)="error.set(null)"></button>
      </div>
    }

    <app-asistencia-filtros
      [empleados]="empleados()"
      [departamentos]="departamentos()"
      [cargando]="cargando()"
      (filtros)="aplicarFiltros($event)"
    />

    <div class="row g-2 mb-3">
      <div class="col-6 col-lg-3">
        <div class="card border-0 shadow-sm">
          <div class="card-body py-2">
            <div class="text-muted small">Registros</div>
            <div class="fs-5 fw-bold">{{ registros().length }}</div>
          </div>
        </div>
      </div>
      <div class="col-6 col-lg-3">
        <div class="card border-0 shadow-sm">
          <div class="card-body py-2">
            <div class="text-muted small">Horas trabajadas</div>
            <div class="fs-5 fw-bold">{{ totalHoras() | number: '1.2-2' }}</div>
          </div>
        </div>
      </div>
      <div class="col-6 col-lg-3">
        <div class="card border-0 shadow-sm">
          <div class="card-body py-2">
            <div class="text-muted small">Tardías</div>
            <div class="fs-5 fw-bold text-warning">{{ totalTardias() }}</div>
          </div>
        </div>
      </div>
      <div class="col-6 col-lg-3">
        <div class="card border-0 shadow-sm">
          <div class="card-body py-2">
            <div class="text-muted small">Salidas anticipadas</div>
            <div class="fs-5 fw-bold text-danger">{{ totalSalidasAnticipadas() }}</div>
          </div>
        </div>
      </div>
    </div>

    <div class="card border-0 shadow-sm">
      <div class="card-body p-0">
        @if (cargando()) {
          <div class="p-3 text-center text-muted small">
            <span class="spinner-border spinner-border-sm me-2"></span>Cargando asistencia...
          </div>
        } @else if (registros().length === 0) {
          <div class="p-3 text-center text-muted small">No hay marcaciones para el período seleccionado.</div>
        } @else {
          <div class="table-responsive">
            <table class="table table-hover align-middle mb-0 small">
              <thead class="table-light">
                <tr>
                  <th>Empleado</th>
                  <th>Fecha</th>
                  <th>Entrada</th>
                  <th>Salida</th>
                  <th>Horas</th>
                  <th>Estado</th>
                  <th>Incidencias</th>
                </tr>
              </thead>
              <tbody>
                @for (registro of registros(); track registro.fecha + '-' + registro.empleadoId + '-' + (registro.entradaId ?? registro.salidaId ?? 'x')) {
                  <tr>
                    <td>
                      <div class="fw-semibold">{{ registro.empleadoNombre }}</div>
                      <div class="text-muted" style="font-size: 0.75rem;">{{ registro.departamentoNombre }}</div>
                    </td>
                    <td>
                      <div>{{ registro.fecha }}</div>
                      <div class="text-muted" style="font-size: 0.72rem;">{{ registro.diaSemana }}</div>
                    </td>
                    <td>
                      @if (registro.horaEntrada) {
                        <span [class.text-danger]="registro.esTardia" [class.fw-semibold]="registro.esTardia">
                          {{ registro.horaEntrada | date: 'HH:mm' : '-0600' }}
                        </span>
                      } @else {
                        <span class="text-muted">—</span>
                      }
                    </td>
                    <td>
                      @if (registro.horaSalida) {
                        <span [class.text-danger]="registro.esSalidaAnticipada" [class.fw-semibold]="registro.esSalidaAnticipada">
                          {{ registro.horaSalida | date: 'HH:mm' : '-0600' }}
                        </span>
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
export class AsistenciaGeneralComponent implements OnInit {
  authService = inject(AuthService);
  private asistenciaService = inject(AsistenciaService);
  private empleadoService = inject(EmpleadoService);
  private catalogoService = inject(CatalogoService);

  registros = signal<RegistroAsistencia[]>([]);
  empleados = signal<Empleado[]>([]);
  departamentos = signal<Departamento[]>([]);
  cargando = signal(false);
  error = signal<string | null>(null);
  filtros = signal<AsistenciaFiltros>({});

  totalHoras = computed(() => this.registros().reduce((total, r) => total + r.horasTrabajadas, 0));
  totalTardias = computed(() => this.registros().filter((r) => r.esTardia).length);
  totalSalidasAnticipadas = computed(() => this.registros().filter((r) => r.esSalidaAnticipada).length);

  ngOnInit(): void {
    this.cargarCatalogos();
    this.cargar();
  }

  aplicarFiltros(filtros: AsistenciaFiltros): void {
    this.filtros.set(filtros);
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.error.set(null);

    this.asistenciaService.getAsistenciaGeneral(this.filtros()).subscribe({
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
      case 'Feriado':
        return 'bg-primary';
      default:
        return 'bg-secondary';
    }
  }

  private cargarCatalogos(): void {
    this.catalogoService.getDepartamentos().subscribe({
      next: (departamentos) => this.departamentos.set(departamentos),
      error: () => this.departamentos.set([])
    });

    this.empleadoService.getAll().subscribe({
      next: (empleados) => {
        const usuario = this.authService.currentUser();
        if (usuario?.rol === 'Jefatura') {
          this.empleados.set(
            empleados.filter(
              (e) => e.jefaturaId === usuario.empleadoId || e.id === usuario.empleadoId
            )
          );
        } else {
          this.empleados.set(empleados);
        }
      },
      error: () => this.empleados.set([])
    });
  }

  private mensajeError(err: any): string {
    return err?.error?.mensaje || err?.error?.title || 'No fue posible cargar la asistencia.';
  }
}
