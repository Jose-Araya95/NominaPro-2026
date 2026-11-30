import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolicitudService } from '../../../core/services/solicitud.service';
import { AuthService } from '../../../core/services/auth.service';
import {
  CrearVacacionDto,
  MovimientoVacacion,
  SaldoVacaciones,
  VacacionSolicitud
} from '../../../core/models/solicitud.models';
import {
  DetalleSolicitudItem,
  SolicitudDetalleModalComponent
} from '../components/solicitud-detalle-modal.component';

@Component({
  selector: 'app-mis-vacaciones',
  standalone: true,
  imports: [CommonModule, FormsModule, SolicitudDetalleModalComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h3 class="fw-bold mb-0"><i class="bi bi-sun me-2 text-warning"></i>Mis Vacaciones</h3>
        <small class="text-muted">Consultá tu saldo disponible, movimientos y solicitá días de vacaciones.</small>
      </div>
      <button class="btn btn-primary" (click)="abrirNuevo()">
        <i class="bi bi-plus-circle me-1"></i>Solicitar Vacaciones
      </button>
    </div>

    @if (mensajeExito()) {
      <div class="alert alert-success alert-dismissible fade show">
        {{ mensajeExito() }}
        <button type="button" class="btn-close" (click)="mensajeExito.set(null)"></button>
      </div>
    }
    @if (error()) {
      <div class="alert alert-danger alert-dismissible fade show">
        {{ error() }}
        <button type="button" class="btn-close" (click)="error.set(null)"></button>
      </div>
    }

    <!-- Tarjetas de Saldo -->
    @if (saldo(); as s) {
      <div class="row g-3 mb-4">
        <div class="col-md-3">
          <div class="card shadow-sm border-0 bg-white h-100">
            <div class="card-body">
              <div class="small text-muted">Días Acumulados</div>
              <div class="fs-3 fw-bold text-primary">{{ s.diasAcumulados | number:'1.2-2' }}</div>
              <div class="small text-muted">{{ s.semanasLaboradas | number:'1.1-1' }} semanas ({{ s.diasPor50Semanas }} d / 50 sem)</div>
            </div>
          </div>
        </div>
        <div class="col-md-3">
          <div class="card shadow-sm border-0 bg-white h-100">
            <div class="card-body">
              <div class="small text-muted">Días Disfrutados</div>
              <div class="fs-3 fw-bold text-secondary">{{ s.diasDisfrutados | number:'1.2-2' }}</div>
              <div class="small text-muted">Aprobados y descontados</div>
            </div>
          </div>
        </div>
        <div class="col-md-3">
          <div class="card shadow-sm border-0 bg-white h-100">
            <div class="card-body">
              <div class="small text-muted">En Solicitudes Pendientes</div>
              <div class="fs-3 fw-bold text-warning">{{ s.diasEnSolicitudesPendientes | number:'1.2-2' }}</div>
              <div class="small text-muted">Reservados por aprobación</div>
            </div>
          </div>
        </div>
        <div class="col-md-3">
          <div class="card shadow-sm border-success h-100">
            <div class="card-body">
              <div class="small text-muted">Saldo Disponible</div>
              <div class="fs-3 fw-bold text-success">{{ s.saldoDisponible | number:'1.2-2' }}</div>
              <div class="small text-muted">Días hábiles disponibles</div>
            </div>
          </div>
        </div>
      </div>
    }

    @if (mostrarFormulario()) {
      <div class="card shadow-sm mb-4 border-primary">
        <div class="card-header bg-primary text-white fw-semibold">
          {{ editandoId() ? 'Editar Solicitud de Vacaciones' : 'Nueva Solicitud de Vacaciones' }}
        </div>
        <div class="card-body">
          <div class="row g-3 align-items-end">
            <div class="col-md-4">
              <label class="form-label fw-semibold">Fecha inicio</label>
              <input type="date" class="form-control" [(ngModel)]="form.fechaInicio" />
            </div>
            <div class="col-md-4">
              <label class="form-label fw-semibold">Fecha fin</label>
              <input type="date" class="form-control" [(ngModel)]="form.fechaFin" />
            </div>
            <div class="col-md-4 d-flex gap-2 justify-content-end">
              <button class="btn btn-outline-secondary" (click)="cerrarFormulario()">Cancelar</button>
              <button class="btn btn-primary" [disabled]="guardando()" (click)="guardar()">
                {{ guardando() ? 'Guardando...' : (editandoId() ? 'Actualizar' : 'Enviar Solicitud') }}
              </button>
            </div>
          </div>
          <div class="form-text mt-2">
            El sistema descuenta únicamente días hábiles según tu horario asignado y excluye los feriados registrados.
          </div>
        </div>
      </div>
    }

    <!-- Tabs: Solicitudes vs Movimientos -->
    <ul class="nav nav-tabs mb-3">
      <li class="nav-item">
        <button
          class="nav-link"
          [class.active]="tabActiva() === 'solicitudes'"
          (click)="tabActiva.set('solicitudes')"
        >
          <i class="bi bi-list-check me-1"></i>Mis Solicitudes ({{ vacaciones().length }})
        </button>
      </li>
      <li class="nav-item">
        <button
          class="nav-link"
          [class.active]="tabActiva() === 'movimientos'"
          (click)="tabActiva.set('movimientos')"
        >
          <i class="bi bi-arrow-left-right me-1"></i>Movimientos de Saldo ({{ movimientos().length }})
        </button>
      </li>
    </ul>

    @if (tabActiva() === 'solicitudes') {
      <div class="card shadow-sm">
        <div class="table-responsive">
          <table class="table table-hover align-middle mb-0">
            <thead class="table-light">
              <tr>
                <th>Inicio</th>
                <th>Fin</th>
                <th>Días hábiles</th>
                <th>Estado</th>
                <th>Aprobador</th>
                <th class="text-end">Acciones</th>
              </tr>
            </thead>
            <tbody>
              @if (cargando()) {
                <tr>
                  <td colspan="6" class="text-center py-4 text-muted">Cargando solicitudes...</td>
                </tr>
              } @else if (vacaciones().length === 0) {
                <tr>
                  <td colspan="6" class="text-center py-4 text-muted">No hay solicitudes de vacaciones registradas.</td>
                </tr>
              } @else {
                @for (v of vacaciones(); track v.id) {
                  <tr>
                    <td class="fw-semibold">{{ v.fechaInicio }}</td>
                    <td class="fw-semibold">{{ v.fechaFin }}</td>
                    <td>{{ v.diasSolicitados }} día(s)</td>
                    <td>
                      <span class="badge" [ngClass]="badgeEstado(v.estado)">{{ v.estado }}</span>
                    </td>
                    <td class="small">{{ v.aprobadorNombre || '—' }}</td>
                    <td class="text-end">
                      <div class="btn-group btn-group-sm">
                        <button class="btn btn-outline-secondary" title="Ver detalle" (click)="verDetalle(v)">
                          <i class="bi bi-eye"></i>
                        </button>
                        @if (v.estado === 'Pendiente') {
                          <button class="btn btn-outline-primary" title="Editar" (click)="editar(v)">
                            <i class="bi bi-pencil"></i>
                          </button>
                          <button class="btn btn-outline-danger" title="Cancelar" (click)="cancelar(v)">
                            <i class="bi bi-x-lg"></i>
                          </button>
                        }
                      </div>
                    </td>
                  </tr>
                }
              }
            </tbody>
          </table>
        </div>
      </div>
    } @else {
      <div class="card shadow-sm">
        <div class="table-responsive">
          <table class="table table-hover align-middle mb-0">
            <thead class="table-light">
              <tr>
                <th>Fecha</th>
                <th>Tipo de movimiento</th>
                <th>Días</th>
                <th>Descripción</th>
              </tr>
            </thead>
            <tbody>
              @if (movimientos().length === 0) {
                <tr>
                  <td colspan="4" class="text-center py-4 text-muted">No hay movimientos registrados.</td>
                </tr>
              } @else {
                @for (m of movimientos(); track m.id) {
                  <tr>
                    <td class="small">{{ m.fecha | date:'dd/MM/yyyy HH:mm':'-0600' }}</td>
                    <td>
                      <span
                        class="badge"
                        [ngClass]="m.tipoMovimiento === 'Acumulado' ? 'bg-success' : 'bg-info text-dark'"
                      >
                        {{ m.tipoMovimiento }}
                      </span>
                    </td>
                    <td class="fw-bold">
                      {{ m.tipoMovimiento === 'Acumulado' ? '+' : '-' }}{{ m.dias | number:'1.2-2' }}
                    </td>
                    <td class="small text-muted">{{ m.descripcion || '—' }}</td>
                  </tr>
                }
              }
            </tbody>
          </table>
        </div>
      </div>
    }

    <app-solicitud-detalle-modal
      [item]="detalleSeleccionado()"
      [puedeResolver]="false"
      (cerrar)="detalleSeleccionado.set(null)"
    />
  `
})
export class MisVacacionesComponent implements OnInit {
  private solicitudService = inject(SolicitudService);
  private authService = inject(AuthService);

  vacaciones = signal<VacacionSolicitud[]>([]);
  movimientos = signal<MovimientoVacacion[]>([]);
  saldo = signal<SaldoVacaciones | null>(null);
  cargando = signal(false);
  guardando = signal(false);
  mostrarFormulario = signal(false);
  editandoId = signal<string | null>(null);
  tabActiva = signal<'solicitudes' | 'movimientos'>('solicitudes');
  error = signal<string | null>(null);
  mensajeExito = signal<string | null>(null);
  detalleSeleccionado = signal<DetalleSolicitudItem | null>(null);

  form: CrearVacacionDto = {
    fechaInicio: '',
    fechaFin: ''
  };

  ngOnInit(): void {
    this.cargarTodo();
  }

  cargarTodo(): void {
    const empleadoId = this.authService.currentUser()?.empleadoId;
    if (!empleadoId) return;

    this.cargando.set(true);
    this.solicitudService.getVacaciones({ empleadoId }).subscribe({
      next: (data) => {
        this.vacaciones.set(data);
        this.cargando.set(false);
      },
      error: (err) => {
        this.error.set(err.error?.mensaje || 'Error al cargar solicitudes.');
        this.cargando.set(false);
      }
    });

    this.solicitudService.getSaldoVacaciones(empleadoId).subscribe({
      next: (s) => this.saldo.set(s)
    });

    this.solicitudService.getMovimientosVacaciones(empleadoId).subscribe({
      next: (m) => this.movimientos.set(m)
    });
  }

  abrirNuevo(): void {
    this.editandoId.set(null);
    this.form = { fechaInicio: '', fechaFin: '' };
    this.mostrarFormulario.set(true);
  }

  editar(v: VacacionSolicitud): void {
    this.editandoId.set(v.id);
    this.form = { fechaInicio: v.fechaInicio, fechaFin: v.fechaFin };
    this.mostrarFormulario.set(true);
  }

  cerrarFormulario(): void {
    this.mostrarFormulario.set(false);
    this.editandoId.set(null);
  }

  guardar(): void {
    this.error.set(null);
    if (!this.form.fechaInicio || !this.form.fechaFin) {
      this.error.set('Seleccione la fecha de inicio y fin.');
      return;
    }

    this.guardando.set(true);
    const id = this.editandoId();
    const obs = id
      ? this.solicitudService.actualizarVacacion(id, this.form)
      : this.solicitudService.crearVacacion(this.form);

    obs.subscribe({
      next: () => {
        this.guardando.set(false);
        this.cerrarFormulario();
        this.mensajeExito.set(id ? 'Solicitud actualizada.' : 'Solicitud de vacaciones enviada.');
        this.cargarTodo();
      },
      error: (err) => {
        this.guardando.set(false);
        this.error.set(err.error?.mensaje || 'No se pudo guardar la solicitud.');
      }
    });
  }

  cancelar(v: VacacionSolicitud): void {
    if (!confirm('¿Está seguro de cancelar esta solicitud de vacaciones?')) return;
    this.solicitudService.cancelarVacacion(v.id).subscribe({
      next: () => {
        this.mensajeExito.set('Solicitud cancelada.');
        this.cargarTodo();
      },
      error: (err) => this.error.set(err.error?.mensaje || 'No se pudo cancelar.')
    });
  }

  verDetalle(v: VacacionSolicitud): void {
    this.detalleSeleccionado.set({ tipo: 'vacacion', datos: v });
  }

  badgeEstado(estado: string): string {
    switch (estado) {
      case 'Aprobada':
        return 'bg-success';
      case 'Rechazada':
        return 'bg-danger';
      case 'Cancelada':
        return 'bg-secondary';
      default:
        return 'bg-warning text-dark';
    }
  }
}
