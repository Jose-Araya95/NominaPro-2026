import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolicitudService } from '../../../core/services/solicitud.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { AuthService } from '../../../core/services/auth.service';
import { TipoPermiso } from '../../../core/models/catalogo.models';
import { CrearPermisoDto, PermisoSolicitud } from '../../../core/models/solicitud.models';
import {
  DetalleSolicitudItem,
  SolicitudDetalleModalComponent
} from '../components/solicitud-detalle-modal.component';

@Component({
  selector: 'app-mis-permisos',
  standalone: true,
  imports: [CommonModule, FormsModule, SolicitudDetalleModalComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h3 class="fw-bold mb-0"><i class="bi bi-calendar2-check me-2 text-primary"></i>Mis Permisos</h3>
        <small class="text-muted">Solicitá permisos laborales y consultá el estado de tus gestiones.</small>
      </div>
      <button class="btn btn-primary" (click)="abrirNuevo()">
        <i class="bi bi-plus-circle me-1"></i>Solicitar Permiso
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

    @if (mostrarFormulario()) {
      <div class="card shadow-sm mb-4 border-primary">
        <div class="card-header bg-primary text-white fw-semibold">
          {{ editandoId() ? 'Editar Solicitud de Permiso' : 'Nueva Solicitud de Permiso' }}
        </div>
        <div class="card-body">
          <div class="row g-3">
            <div class="col-md-4">
              <label class="form-label fw-semibold">Tipo de permiso</label>
              <select class="form-select" [(ngModel)]="form.tipoPermisoId">
                <option value="">Seleccione...</option>
                @for (t of tiposPermiso(); track t.id) {
                  <option [value]="t.id">{{ t.nombre }}</option>
                }
              </select>
            </div>
            <div class="col-md-4">
              <label class="form-label fw-semibold">Fecha y hora inicio</label>
              <input type="datetime-local" class="form-control" [(ngModel)]="form.fechaHoraInicio" />
            </div>
            <div class="col-md-4">
              <label class="form-label fw-semibold">Fecha y hora fin</label>
              <input type="datetime-local" class="form-control" [(ngModel)]="form.fechaHoraFin" />
            </div>
            <div class="col-md-8">
              <label class="form-label fw-semibold">Motivo</label>
              <input
                type="text"
                class="form-control"
                [(ngModel)]="form.motivo"
                placeholder="Describa el motivo del permiso..."
              />
            </div>
            <div class="col-md-4 d-flex align-items-end">
              <div class="form-check form-switch mb-2">
                <input
                  class="form-check-input"
                  type="checkbox"
                  id="chkGoce"
                  [(ngModel)]="form.conGoceSalario"
                />
                <label class="form-check-label fw-semibold" for="chkGoce">
                  Con goce salarial
                </label>
              </div>
            </div>
          </div>
          <div class="d-flex justify-content-end gap-2 mt-3">
            <button class="btn btn-outline-secondary" (click)="cerrarFormulario()">Cancelar</button>
            <button class="btn btn-primary" [disabled]="guardando()" (click)="guardar()">
              {{ guardando() ? 'Guardando...' : (editandoId() ? 'Actualizar' : 'Enviar Solicitud') }}
            </button>
          </div>
        </div>
      </div>
    }

    <!-- Filtros -->
    <div class="card shadow-sm mb-3">
      <div class="card-body row g-2 align-items-end">
        <div class="col-md-3">
          <label class="form-label small text-muted mb-1">Estado</label>
          <select class="form-select form-select-sm" [(ngModel)]="filtroEstado">
            <option value="">Todos</option>
            <option value="Pendiente">Pendiente</option>
            <option value="Aprobada">Aprobada</option>
            <option value="Rechazada">Rechazada</option>
            <option value="Cancelada">Cancelada</option>
          </select>
        </div>
        <div class="col-md-3">
          <label class="form-label small text-muted mb-1">Tipo</label>
          <select class="form-select form-select-sm" [(ngModel)]="filtroTipo">
            <option value="">Todos</option>
            @for (t of tiposPermiso(); track t.id) {
              <option [value]="t.id">{{ t.nombre }}</option>
            }
          </select>
        </div>
        <div class="col-md-2">
          <label class="form-label small text-muted mb-1">Desde</label>
          <input type="date" class="form-control form-control-sm" [(ngModel)]="filtroDesde" />
        </div>
        <div class="col-md-2">
          <label class="form-label small text-muted mb-1">Hasta</label>
          <input type="date" class="form-control form-control-sm" [(ngModel)]="filtroHasta" />
        </div>
        <div class="col-md-2 d-flex gap-1">
          <button class="btn btn-sm btn-outline-primary flex-grow-1" (click)="cargarPermisos()">Filtrar</button>
          <button class="btn btn-sm btn-outline-secondary" (click)="limpiarFiltros()">Limpiar</button>
        </div>
      </div>
    </div>

    <!-- Tabla -->
    <div class="card shadow-sm">
      <div class="table-responsive">
        <table class="table table-hover align-middle mb-0">
          <thead class="table-light">
            <tr>
              <th>Tipo</th>
              <th>Inicio</th>
              <th>Fin</th>
              <th>Goce</th>
              <th>Estado</th>
              <th>Aprobador</th>
              <th class="text-end">Acciones</th>
            </tr>
          </thead>
          <tbody>
            @if (cargando()) {
              <tr>
                <td colspan="7" class="text-center py-4 text-muted">Cargando solicitudes...</td>
              </tr>
            } @else if (permisos().length === 0) {
              <tr>
                <td colspan="7" class="text-center py-4 text-muted">No hay solicitudes de permisos registradas.</td>
              </tr>
            } @else {
              @for (p of permisos(); track p.id) {
                <tr>
                  <td class="fw-semibold">{{ p.tipoPermisoNombre }}</td>
                  <td class="small">{{ p.fechaHoraInicio | date:'dd/MM/yyyy HH:mm':'-0600' }}</td>
                  <td class="small">{{ p.fechaHoraFin | date:'dd/MM/yyyy HH:mm':'-0600' }}</td>
                  <td>
                    <span class="badge" [ngClass]="p.conGoceSalario ? 'bg-info text-dark' : 'bg-light text-dark border'">
                      {{ p.conGoceSalario ? 'Con goce' : 'Sin goce' }}
                    </span>
                  </td>
                  <td>
                    <span class="badge" [ngClass]="badgeEstado(p.estado)">{{ p.estado }}</span>
                  </td>
                  <td class="small">{{ p.aprobadorNombre || '—' }}</td>
                  <td class="text-end">
                    <div class="btn-group btn-group-sm">
                      <button class="btn btn-outline-secondary" title="Ver detalle" (click)="verDetalle(p)">
                        <i class="bi bi-eye"></i>
                      </button>
                      @if (p.estado === 'Pendiente') {
                        <button class="btn btn-outline-primary" title="Editar" (click)="editar(p)">
                          <i class="bi bi-pencil"></i>
                        </button>
                        <button class="btn btn-outline-danger" title="Cancelar solicitud" (click)="cancelar(p)">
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

    <app-solicitud-detalle-modal
      [item]="detalleSeleccionado()"
      [puedeResolver]="false"
      (cerrar)="detalleSeleccionado.set(null)"
    />
  `
})
export class MisPermisosComponent implements OnInit {
  private solicitudService = inject(SolicitudService);
  private catalogoService = inject(CatalogoService);
  private authService = inject(AuthService);

  permisos = signal<PermisoSolicitud[]>([]);
  tiposPermiso = signal<TipoPermiso[]>([]);
  cargando = signal(false);
  guardando = signal(false);
  mostrarFormulario = signal(false);
  editandoId = signal<string | null>(null);
  error = signal<string | null>(null);
  mensajeExito = signal<string | null>(null);
  detalleSeleccionado = signal<DetalleSolicitudItem | null>(null);

  filtroEstado = '';
  filtroTipo = '';
  filtroDesde = '';
  filtroHasta = '';

  form: CrearPermisoDto = {
    tipoPermisoId: '',
    fechaHoraInicio: '',
    fechaHoraFin: '',
    motivo: '',
    conGoceSalario: true
  };

  ngOnInit(): void {
    this.catalogoService.getTiposPermiso().subscribe({
      next: (res) => this.tiposPermiso.set(res)
    });
    this.cargarPermisos();
  }

  cargarPermisos(): void {
    this.cargando.set(true);
    const empleadoId = this.authService.currentUser()?.empleadoId ?? undefined;
    this.solicitudService
      .getPermisos({
        empleadoId,
        estado: this.filtroEstado || undefined,
        tipoPermisoId: this.filtroTipo || undefined,
        fechaInicio: this.filtroDesde || undefined,
        fechaFin: this.filtroHasta || undefined
      })
      .subscribe({
        next: (data) => {
          this.permisos.set(data);
          this.cargando.set(false);
        },
        error: (err) => {
          this.error.set(err.error?.mensaje || 'Error al cargar los permisos.');
          this.cargando.set(false);
        }
      });
  }

  limpiarFiltros(): void {
    this.filtroEstado = '';
    this.filtroTipo = '';
    this.filtroDesde = '';
    this.filtroHasta = '';
    this.cargarPermisos();
  }

  abrirNuevo(): void {
    this.editandoId.set(null);
    this.form = {
      tipoPermisoId: '',
      fechaHoraInicio: '',
      fechaHoraFin: '',
      motivo: '',
      conGoceSalario: true
    };
    this.mostrarFormulario.set(true);
  }

  editar(p: PermisoSolicitud): void {
    this.editandoId.set(p.id);
    this.form = {
      tipoPermisoId: p.tipoPermisoId,
      fechaHoraInicio: this.toDatetimeLocal(p.fechaHoraInicio),
      fechaHoraFin: this.toDatetimeLocal(p.fechaHoraFin),
      motivo: p.motivo,
      conGoceSalario: p.conGoceSalario
    };
    this.mostrarFormulario.set(true);
  }

  cerrarFormulario(): void {
    this.mostrarFormulario.set(false);
    this.editandoId.set(null);
  }

  guardar(): void {
    this.error.set(null);
    if (!this.form.tipoPermisoId || !this.form.fechaHoraInicio || !this.form.fechaHoraFin || !this.form.motivo.trim()) {
      this.error.set('Complete todos los campos requeridos.');
      return;
    }

    this.guardando.set(true);
    const id = this.editandoId();
    const obs = id
      ? this.solicitudService.actualizarPermiso(id, this.form)
      : this.solicitudService.crearPermiso(this.form);

    obs.subscribe({
      next: () => {
        this.guardando.set(false);
        this.cerrarFormulario();
        this.mensajeExito.set(id ? 'Permiso actualizado correctamente.' : 'Solicitud de permiso enviada.');
        this.cargarPermisos();
      },
      error: (err) => {
        this.guardando.set(false);
        this.error.set(err.error?.mensaje || 'No se pudo guardar la solicitud.');
      }
    });
  }

  cancelar(p: PermisoSolicitud): void {
    if (!confirm('¿Está seguro de cancelar esta solicitud pendiente?')) return;
    this.solicitudService.cancelarPermiso(p.id).subscribe({
      next: () => {
        this.mensajeExito.set('Solicitud cancelada.');
        this.cargarPermisos();
      },
      error: (err) => this.error.set(err.error?.mensaje || 'No se pudo cancelar.')
    });
  }

  verDetalle(p: PermisoSolicitud): void {
    this.detalleSeleccionado.set({ tipo: 'permiso', datos: p });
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

  private toDatetimeLocal(iso: string): string {
    const d = new Date(iso);
    const cr = new Date(d.getTime() - 6 * 60 * 60 * 1000);
    return cr.toISOString().slice(0, 16);
  }
}
