import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolicitudService } from '../../../core/services/solicitud.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { AuthService } from '../../../core/services/auth.service';
import { TipoHoraExtra } from '../../../core/models/catalogo.models';
import { CrearHoraExtraDto, HoraExtraSolicitud } from '../../../core/models/solicitud.models';
import {
  DetalleSolicitudItem,
  SolicitudDetalleModalComponent
} from '../components/solicitud-detalle-modal.component';

@Component({
  selector: 'app-mis-horas-extras',
  standalone: true,
  imports: [CommonModule, FormsModule, SolicitudDetalleModalComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h3 class="fw-bold mb-0"><i class="bi bi-clock-fill me-2 text-primary"></i>Mis Horas Extras</h3>
        <small class="text-muted">Registrá solicitudes de horas extras validadas contra tus marcas de asistencia.</small>
      </div>
      <button class="btn btn-primary" (click)="abrirNuevo()">
        <i class="bi bi-plus-circle me-1"></i>Solicitar Horas Extras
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
          {{ editandoId() ? 'Editar Solicitud de Horas Extras' : 'Nueva Solicitud de Horas Extras' }}
        </div>
        <div class="card-body">
          <div class="row g-3">
            <div class="col-md-3">
              <label class="form-label fw-semibold">Fecha</label>
              <input type="date" class="form-control" [(ngModel)]="form.fecha" />
            </div>
            <div class="col-md-2">
              <label class="form-label fw-semibold">Hora inicio</label>
              <input type="time" class="form-control" [(ngModel)]="form.horaInicio" />
            </div>
            <div class="col-md-2">
              <label class="form-label fw-semibold">Hora fin</label>
              <input type="time" class="form-control" [(ngModel)]="form.horaFin" />
            </div>
            <div class="col-md-5">
              <label class="form-label fw-semibold">Tipo de hora extra</label>
              <select class="form-select" [(ngModel)]="form.tipoHoraExtraId">
                <option value="">Seleccione...</option>
                @for (t of tiposHoraExtra(); track t.id) {
                  <option [value]="t.id">{{ t.nombre }} (recargo {{ t.recargo }}x)</option>
                }
              </select>
            </div>
            <div class="col-12">
              <label class="form-label fw-semibold">Justificación</label>
              <textarea
                class="form-control"
                rows="2"
                [(ngModel)]="form.justificacion"
                placeholder="Detalle las labores realizadas durante las horas extras..."
              ></textarea>
            </div>
          </div>
          <div class="form-text mt-2">
            Las horas solicitadas se validan automáticamente contra tus marcas de entrada y salida en asistencia.
          </div>
          <div class="d-flex justify-content-end gap-2 mt-3">
            <button class="btn btn-outline-secondary" (click)="cerrarFormulario()">Cancelar</button>
            <button class="btn btn-primary" [disabled]="guardando()" (click)="guardar()">
              {{ guardando() ? 'Validando...' : (editandoId() ? 'Actualizar' : 'Enviar Solicitud') }}
            </button>
          </div>
        </div>
      </div>
    }

    <div class="card shadow-sm">
      <div class="table-responsive">
        <table class="table table-hover align-middle mb-0">
          <thead class="table-light">
            <tr>
              <th>Fecha</th>
              <th>Horario</th>
              <th>Tipo</th>
              <th>Horas validadas</th>
              <th>Monto estimado</th>
              <th>Estado</th>
              <th class="text-end">Acciones</th>
            </tr>
          </thead>
          <tbody>
            @if (cargando()) {
              <tr>
                <td colspan="7" class="text-center py-4 text-muted">Cargando solicitudes...</td>
              </tr>
            } @else if (horasExtras().length === 0) {
              <tr>
                <td colspan="7" class="text-center py-4 text-muted">No hay solicitudes de horas extras registradas.</td>
              </tr>
            } @else {
              @for (h of horasExtras(); track h.id) {
                <tr>
                  <td class="fw-semibold">{{ h.fecha }}</td>
                  <td class="small">{{ h.horaInicio }} - {{ h.horaFin }}</td>
                  <td>{{ h.tipoHoraExtraNombre }} ({{ h.recargo }}x)</td>
                  <td class="fw-bold text-primary">{{ h.horasValidadas | number:'1.2-2' }} h</td>
                  <td class="fw-bold text-success">₡{{ h.montoCalculado | number:'1.2-2' }}</td>
                  <td>
                    <span class="badge" [ngClass]="badgeEstado(h.estado)">{{ h.estado }}</span>
                  </td>
                  <td class="text-end">
                    <div class="btn-group btn-group-sm">
                      <button class="btn btn-outline-secondary" title="Ver detalle" (click)="verDetalle(h)">
                        <i class="bi bi-eye"></i>
                      </button>
                      @if (h.estado === 'Pendiente') {
                        <button class="btn btn-outline-primary" title="Editar" (click)="editar(h)">
                          <i class="bi bi-pencil"></i>
                        </button>
                        <button class="btn btn-outline-danger" title="Cancelar" (click)="cancelar(h)">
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
export class MisHorasExtrasComponent implements OnInit {
  private solicitudService = inject(SolicitudService);
  private catalogoService = inject(CatalogoService);
  private authService = inject(AuthService);

  horasExtras = signal<HoraExtraSolicitud[]>([]);
  tiposHoraExtra = signal<TipoHoraExtra[]>([]);
  cargando = signal(false);
  guardando = signal(false);
  mostrarFormulario = signal(false);
  editandoId = signal<string | null>(null);
  error = signal<string | null>(null);
  mensajeExito = signal<string | null>(null);
  detalleSeleccionado = signal<DetalleSolicitudItem | null>(null);

  form: CrearHoraExtraDto = {
    fecha: '',
    horaInicio: '',
    horaFin: '',
    tipoHoraExtraId: '',
    justificacion: ''
  };

  ngOnInit(): void {
    this.catalogoService.getTiposHoraExtra().subscribe({
      next: (res) => this.tiposHoraExtra.set(res)
    });
    this.cargarHorasExtras();
  }

  cargarHorasExtras(): void {
    this.cargando.set(true);
    const empleadoId = this.authService.currentUser()?.empleadoId ?? undefined;
    this.solicitudService.getHorasExtras({ empleadoId }).subscribe({
      next: (data) => {
        this.horasExtras.set(data);
        this.cargando.set(false);
      },
      error: (err) => {
        this.error.set(err.error?.mensaje || 'Error al cargar horas extras.');
        this.cargando.set(false);
      }
    });
  }

  abrirNuevo(): void {
    this.editandoId.set(null);
    this.form = {
      fecha: '',
      horaInicio: '',
      horaFin: '',
      tipoHoraExtraId: '',
      justificacion: ''
    };
    this.mostrarFormulario.set(true);
  }

  editar(h: HoraExtraSolicitud): void {
    this.editandoId.set(h.id);
    this.form = {
      fecha: h.fecha,
      horaInicio: h.horaInicio,
      horaFin: h.horaFin,
      tipoHoraExtraId: h.tipoHoraExtraId,
      justificacion: h.justificacion
    };
    this.mostrarFormulario.set(true);
  }

  cerrarFormulario(): void {
    this.mostrarFormulario.set(false);
    this.editandoId.set(null);
  }

  guardar(): void {
    this.error.set(null);
    if (!this.form.fecha || !this.form.horaInicio || !this.form.horaFin || !this.form.tipoHoraExtraId || !this.form.justificacion.trim()) {
      this.error.set('Complete todos los campos requeridos.');
      return;
    }

    this.guardando.set(true);
    const id = this.editandoId();
    const obs = id
      ? this.solicitudService.actualizarHoraExtra(id, this.form)
      : this.solicitudService.crearHoraExtra(this.form);

    obs.subscribe({
      next: () => {
        this.guardando.set(false);
        this.cerrarFormulario();
        this.mensajeExito.set(id ? 'Solicitud actualizada.' : 'Solicitud de horas extras enviada.');
        this.cargarHorasExtras();
      },
      error: (err) => {
        this.guardando.set(false);
        this.error.set(err.error?.mensaje || 'No se pudo guardar la solicitud.');
      }
    });
  }

  cancelar(h: HoraExtraSolicitud): void {
    if (!confirm('¿Está seguro de cancelar esta solicitud de horas extras?')) return;
    this.solicitudService.cancelarHoraExtra(h.id).subscribe({
      next: () => {
        this.mensajeExito.set('Solicitud cancelada.');
        this.cargarHorasExtras();
      },
      error: (err) => this.error.set(err.error?.mensaje || 'No se pudo cancelar.')
    });
  }

  verDetalle(h: HoraExtraSolicitud): void {
    this.detalleSeleccionado.set({ tipo: 'horaExtra', datos: h });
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
