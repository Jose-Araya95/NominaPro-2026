import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Observable } from 'rxjs';
import { SolicitudService } from '../../../core/services/solicitud.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { Empleado } from '../../../core/models/empleado.models';
import { TipoHoraExtra, TipoPermiso } from '../../../core/models/catalogo.models';
import {
  HoraExtraSolicitud,
  PermisoSolicitud,
  VacacionSolicitud
} from '../../../core/models/solicitud.models';
import {
  DetalleSolicitudItem,
  SolicitudDetalleModalComponent,
  TipoSolicitudTab
} from '../components/solicitud-detalle-modal.component';

@Component({
  selector: 'app-gestion-solicitudes',
  standalone: true,
  imports: [CommonModule, FormsModule, SolicitudDetalleModalComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h3 class="fw-bold mb-0">
          <i class="bi bi-inboxes me-2 text-primary"></i>
          {{ soloEquipo ? 'Solicitudes del Equipo' : 'Administración de Solicitudes' }}
        </h3>
        <small class="text-muted">
          {{
            soloEquipo
              ? 'Revisá, aprobá o rechazá las solicitudes de tus colaboradores a cargo.'
              : 'Administrá y filtrá todas las solicitudes de permisos, vacaciones y horas extras.'
          }}
        </small>
      </div>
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

    <!-- Tabs por tipo -->
    <ul class="nav nav-tabs mb-3">
      <li class="nav-item">
        <button
          class="nav-link"
          [class.active]="tabActiva() === 'permiso'"
          (click)="cambiarTab('permiso')"
        >
          Permisos ({{ permisos().length }})
        </button>
      </li>
      <li class="nav-item">
        <button
          class="nav-link"
          [class.active]="tabActiva() === 'vacacion'"
          (click)="cambiarTab('vacacion')"
        >
          Vacaciones ({{ vacaciones().length }})
        </button>
      </li>
      <li class="nav-item">
        <button
          class="nav-link"
          [class.active]="tabActiva() === 'horaExtra'"
          (click)="cambiarTab('horaExtra')"
        >
          Horas Extras ({{ horasExtras().length }})
        </button>
      </li>
    </ul>

    <!-- Filtros -->
    <div class="card shadow-sm mb-3">
      <div class="card-body row g-2 align-items-end">
        <div class="col-md-3">
          <label class="form-label small text-muted mb-1">Colaborador</label>
          <select class="form-select form-select-sm" [(ngModel)]="filtroEmpleadoId">
            <option value="">Todos</option>
            @for (e of empleados(); track e.id) {
              <option [value]="e.id">{{ e.nombre }}</option>
            }
          </select>
        </div>
        <div class="col-md-2">
          <label class="form-label small text-muted mb-1">Estado</label>
          <select class="form-select form-select-sm" [(ngModel)]="filtroEstado">
            <option value="">Todos</option>
            <option value="Pendiente">Pendiente</option>
            <option value="Aprobada">Aprobada</option>
            <option value="Rechazada">Rechazada</option>
            <option value="Cancelada">Cancelada</option>
          </select>
        </div>
        @if (tabActiva() === 'permiso') {
          <div class="col-md-2">
            <label class="form-label small text-muted mb-1">Tipo permiso</label>
            <select class="form-select form-select-sm" [(ngModel)]="filtroTipoPermisoId">
              <option value="">Todos</option>
              @for (t of tiposPermiso(); track t.id) {
                <option [value]="t.id">{{ t.nombre }}</option>
              }
            </select>
          </div>
        } @else if (tabActiva() === 'horaExtra') {
          <div class="col-md-2">
            <label class="form-label small text-muted mb-1">Tipo extra</label>
            <select class="form-select form-select-sm" [(ngModel)]="filtroTipoHoraExtraId">
              <option value="">Todos</option>
              @for (t of tiposHoraExtra(); track t.id) {
                <option [value]="t.id">{{ t.nombre }}</option>
              }
            </select>
          </div>
        }
        <div class="col-md-2">
          <label class="form-label small text-muted mb-1">Desde</label>
          <input type="date" class="form-control form-control-sm" [(ngModel)]="filtroDesde" />
        </div>
        <div class="col-md-2">
          <label class="form-label small text-muted mb-1">Hasta</label>
          <input type="date" class="form-control form-control-sm" [(ngModel)]="filtroHasta" />
        </div>
        <div class="col-md-1 d-flex gap-1">
          <button class="btn btn-sm btn-primary w-100" (click)="cargarDatos()">
            <i class="bi bi-search"></i>
          </button>
        </div>
      </div>
    </div>

    <!-- Listado según pestaña -->
    <div class="card shadow-sm">
      <div class="table-responsive">
        @if (tabActiva() === 'permiso') {
          <table class="table table-hover align-middle mb-0">
            <thead class="table-light">
              <tr>
                <th>Colaborador</th>
                <th>Tipo</th>
                <th>Inicio</th>
                <th>Fin</th>
                <th>Goce</th>
                <th>Estado</th>
                <th class="text-end">Acciones</th>
              </tr>
            </thead>
            <tbody>
              @if (cargando()) {
                <tr><td colspan="7" class="text-center py-4 text-muted">Cargando...</td></tr>
              } @else if (permisos().length === 0) {
                <tr><td colspan="7" class="text-center py-4 text-muted">No hay permisos para mostrar.</td></tr>
              } @else {
                @for (p of permisos(); track p.id) {
                  <tr>
                    <td>
                      <div class="fw-semibold">{{ p.empleadoNombre }}</div>
                      <div class="small text-muted">{{ p.departamentoNombre }}</div>
                    </td>
                    <td>{{ p.tipoPermisoNombre }}</td>
                    <td class="small">{{ p.fechaHoraInicio | date:'dd/MM/yyyy HH:mm':'-0600' }}</td>
                    <td class="small">{{ p.fechaHoraFin | date:'dd/MM/yyyy HH:mm':'-0600' }}</td>
                    <td>
                      <span class="badge" [ngClass]="p.conGoceSalario ? 'bg-info text-dark' : 'bg-light text-dark border'">
                        {{ p.conGoceSalario ? 'Con goce' : 'Sin goce' }}
                      </span>
                    </td>
                    <td><span class="badge" [ngClass]="badgeEstado(p.estado)">{{ p.estado }}</span></td>
                    <td class="text-end">
                      <button class="btn btn-sm btn-outline-primary" (click)="abrirDetalle('permiso', p)">
                        <i class="bi bi-eye me-1"></i>{{ p.estado === 'Pendiente' ? 'Revisar' : 'Detalle' }}
                      </button>
                    </td>
                  </tr>
                }
              }
            </tbody>
          </table>
        } @else if (tabActiva() === 'vacacion') {
          <table class="table table-hover align-middle mb-0">
            <thead class="table-light">
              <tr>
                <th>Colaborador</th>
                <th>Inicio</th>
                <th>Fin</th>
                <th>Días hábiles</th>
                <th>Estado</th>
                <th class="text-end">Acciones</th>
              </tr>
            </thead>
            <tbody>
              @if (cargando()) {
                <tr><td colspan="6" class="text-center py-4 text-muted">Cargando...</td></tr>
              } @else if (vacaciones().length === 0) {
                <tr><td colspan="6" class="text-center py-4 text-muted">No hay vacaciones para mostrar.</td></tr>
              } @else {
                @for (v of vacaciones(); track v.id) {
                  <tr>
                    <td>
                      <div class="fw-semibold">{{ v.empleadoNombre }}</div>
                      <div class="small text-muted">{{ v.departamentoNombre }}</div>
                    </td>
                    <td>{{ v.fechaInicio }}</td>
                    <td>{{ v.fechaFin }}</td>
                    <td class="fw-semibold">{{ v.diasSolicitados }}</td>
                    <td><span class="badge" [ngClass]="badgeEstado(v.estado)">{{ v.estado }}</span></td>
                    <td class="text-end">
                      <button class="btn btn-sm btn-outline-primary" (click)="abrirDetalle('vacacion', v)">
                        <i class="bi bi-eye me-1"></i>{{ v.estado === 'Pendiente' ? 'Revisar' : 'Detalle' }}
                      </button>
                    </td>
                  </tr>
                }
              }
            </tbody>
          </table>
        } @else {
          <table class="table table-hover align-middle mb-0">
            <thead class="table-light">
              <tr>
                <th>Colaborador</th>
                <th>Fecha</th>
                <th>Horario</th>
                <th>Tipo</th>
                <th>Horas validadas</th>
                <th>Monto</th>
                <th>Estado</th>
                <th class="text-end">Acciones</th>
              </tr>
            </thead>
            <tbody>
              @if (cargando()) {
                <tr><td colspan="8" class="text-center py-4 text-muted">Cargando...</td></tr>
              } @else if (horasExtras().length === 0) {
                <tr><td colspan="8" class="text-center py-4 text-muted">No hay horas extras para mostrar.</td></tr>
              } @else {
                @for (h of horasExtras(); track h.id) {
                  <tr>
                    <td>
                      <div class="fw-semibold">{{ h.empleadoNombre }}</div>
                      <div class="small text-muted">{{ h.departamentoNombre }}</div>
                    </td>
                    <td>{{ h.fecha }}</td>
                    <td class="small">{{ h.horaInicio }} - {{ h.horaFin }}</td>
                    <td>{{ h.tipoHoraExtraNombre }} ({{ h.recargo }}x)</td>
                    <td class="fw-bold text-primary">{{ h.horasValidadas | number:'1.2-2' }} h</td>
                    <td class="fw-bold text-success">₡{{ h.montoCalculado | number:'1.2-2' }}</td>
                    <td><span class="badge" [ngClass]="badgeEstado(h.estado)">{{ h.estado }}</span></td>
                    <td class="text-end">
                      <button class="btn btn-sm btn-outline-primary" (click)="abrirDetalle('horaExtra', h)">
                        <i class="bi bi-eye me-1"></i>{{ h.estado === 'Pendiente' ? 'Revisar' : 'Detalle' }}
                      </button>
                    </td>
                  </tr>
                }
              }
            </tbody>
          </table>
        }
      </div>
    </div>

    <app-solicitud-detalle-modal
      [item]="detalleSeleccionado()"
      [puedeResolver]="true"
      [procesando]="procesando()"
      (cerrar)="detalleSeleccionado.set(null)"
      (aprobar)="resolverAprobacion($event)"
      (rechazar)="resolverRechazo($event)"
    />
  `
})
export class GestionSolicitudesComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private solicitudService = inject(SolicitudService);
  private empleadoService = inject(EmpleadoService);
  private catalogoService = inject(CatalogoService);

  soloEquipo = false;

  tabActiva = signal<TipoSolicitudTab>('permiso');
  permisos = signal<PermisoSolicitud[]>([]);
  vacaciones = signal<VacacionSolicitud[]>([]);
  horasExtras = signal<HoraExtraSolicitud[]>([]);
  empleados = signal<Empleado[]>([]);
  tiposPermiso = signal<TipoPermiso[]>([]);
  tiposHoraExtra = signal<TipoHoraExtra[]>([]);

  cargando = signal(false);
  procesando = signal(false);
  error = signal<string | null>(null);
  mensajeExito = signal<string | null>(null);
  detalleSeleccionado = signal<DetalleSolicitudItem | null>(null);

  filtroEmpleadoId = '';
  filtroEstado = 'Pendiente';
  filtroTipoPermisoId = '';
  filtroTipoHoraExtraId = '';
  filtroDesde = '';
  filtroHasta = '';

  ngOnInit(): void {
    this.soloEquipo = !!this.route.snapshot.data['soloEquipo'];
    if (!this.soloEquipo) {
      this.filtroEstado = '';
    }

    this.empleadoService.getAll().subscribe({
      next: (res) => this.empleados.set(res)
    });
    this.catalogoService.getTiposPermiso().subscribe({
      next: (res) => this.tiposPermiso.set(res)
    });
    this.catalogoService.getTiposHoraExtra().subscribe({
      next: (res) => this.tiposHoraExtra.set(res)
    });

    this.cargarDatos();
  }

  cambiarTab(tab: TipoSolicitudTab): void {
    this.tabActiva.set(tab);
  }

  cargarDatos(): void {
    this.cargando.set(true);
    this.error.set(null);

    const baseFiltro = {
      empleadoId: this.filtroEmpleadoId || undefined,
      estado: this.filtroEstado || undefined,
      fechaInicio: this.filtroDesde || undefined,
      fechaFin: this.filtroHasta || undefined,
      soloEquipo: this.soloEquipo
    };

    this.solicitudService
      .getPermisos({ ...baseFiltro, tipoPermisoId: this.filtroTipoPermisoId || undefined })
      .subscribe({
        next: (data) => {
          this.permisos.set(data);
          this.cargando.set(false);
        },
        error: (err) => {
          this.error.set(err.error?.mensaje || 'Error al cargar permisos.');
          this.cargando.set(false);
        }
      });

    this.solicitudService.getVacaciones(baseFiltro).subscribe({
      next: (data) => this.vacaciones.set(data)
    });

    this.solicitudService
      .getHorasExtras({ ...baseFiltro, tipoHoraExtraId: this.filtroTipoHoraExtraId || undefined })
      .subscribe({
        next: (data) => this.horasExtras.set(data)
      });
  }

  abrirDetalle(tipo: TipoSolicitudTab, datos: PermisoSolicitud | VacacionSolicitud | HoraExtraSolicitud): void {
    this.detalleSeleccionado.set({ tipo, datos });
  }

  resolverAprobacion(payload: { observacion?: string }): void {
    const detalle = this.detalleSeleccionado();
    if (!detalle) return;

    this.procesando.set(true);
    const id = detalle.datos.id;
    const req$: Observable<unknown> =
      detalle.tipo === 'permiso'
        ? this.solicitudService.aprobarPermiso(id, payload)
        : detalle.tipo === 'vacacion'
          ? this.solicitudService.aprobarVacacion(id, payload)
          : this.solicitudService.aprobarHoraExtra(id, payload);

    req$.subscribe({
      next: () => {
        this.procesando.set(false);
        this.detalleSeleccionado.set(null);
        this.mensajeExito.set('Solicitud aprobada correctamente.');
        this.cargarDatos();
      },
      error: (err) => {
        this.procesando.set(false);
        this.error.set(err.error?.mensaje || 'No se pudo aprobar la solicitud.');
      }
    });
  }

  resolverRechazo(payload: { observacion: string }): void {
    const detalle = this.detalleSeleccionado();
    if (!detalle) return;

    this.procesando.set(true);
    const id = detalle.datos.id;
    const req$: Observable<unknown> =
      detalle.tipo === 'permiso'
        ? this.solicitudService.rechazarPermiso(id, payload)
        : detalle.tipo === 'vacacion'
          ? this.solicitudService.rechazarVacacion(id, payload)
          : this.solicitudService.rechazarHoraExtra(id, payload);

    req$.subscribe({
      next: () => {
        this.procesando.set(false);
        this.detalleSeleccionado.set(null);
        this.mensajeExito.set('Solicitud rechazada.');
        this.cargarDatos();
      },
      error: (err) => {
        this.procesando.set(false);
        this.error.set(err.error?.mensaje || 'No se pudo rechazar la solicitud.');
      }
    });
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
