import { Component, input, output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  HistorialEstado,
  HoraExtraSolicitud,
  PermisoSolicitud,
  VacacionSolicitud
} from '../../../core/models/solicitud.models';

export type TipoSolicitudTab = 'permiso' | 'vacacion' | 'horaExtra';

export interface DetalleSolicitudItem {
  tipo: TipoSolicitudTab;
  datos: PermisoSolicitud | VacacionSolicitud | HoraExtraSolicitud;
}

@Component({
  selector: 'app-solicitud-detalle-modal',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    @if (item(); as detalle) {
      <div class="modal d-block bg-dark bg-opacity-50" tabindex="-1" role="dialog">
        <div class="modal-dialog modal-lg modal-dialog-scrollable">
          <div class="modal-content shadow">
            <div class="modal-header">
              <h5 class="modal-title fw-bold">
                <i class="bi bi-file-earmark-text me-2 text-primary"></i>
                Detalle de Solicitud
                @if (detalle.tipo === 'permiso') {
                  <span class="badge bg-info text-dark ms-2">Permiso</span>
                } @else if (detalle.tipo === 'vacacion') {
                  <span class="badge bg-primary ms-2">Vacaciones</span>
                } @else {
                  <span class="badge bg-warning text-dark ms-2">Horas Extras</span>
                }
              </h5>
              <button type="button" class="btn-close" (click)="cerrar.emit()"></button>
            </div>

            <div class="modal-body">
              <!-- Encabezado con fotografía y datos del colaborador -->
              <div class="d-flex align-items-center gap-3 p-3 bg-light rounded border mb-3">
                @if (detalle.datos.empleadoFotoBase64) {
                  <img
                    [src]="detalle.datos.empleadoFotoBase64"
                    alt="Foto colaborador"
                    class="rounded-circle border object-fit-cover"
                    style="width: 64px; height: 64px;"
                  />
                } @else {
                  <div
                    class="rounded-circle bg-secondary text-white d-flex align-items-center justify-content-center fw-bold"
                    style="width: 64px; height: 64px; font-size: 1.4rem;"
                  >
                    {{ detalle.datos.empleadoNombre.charAt(0) }}
                  </div>
                }
                <div class="flex-grow-1">
                  <div class="fw-bold fs-5">{{ detalle.datos.empleadoNombre }}</div>
                  <div class="text-muted small">
                    Cédula: {{ detalle.datos.empleadoIdentificacion || 'N/D' }} ·
                    Departamento: {{ detalle.datos.departamentoNombre || 'N/D' }}
                  </div>
                </div>
                <span class="badge fs-6" [ngClass]="badgeEstado(detalle.datos.estado)">
                  {{ detalle.datos.estado }}
                </span>
              </div>

              <!-- Información específica según tipo -->
              <div class="row g-3 mb-3">
                @if (detalle.tipo === 'permiso') {
                  @let p = asPermiso(detalle.datos);
                  <div class="col-md-6">
                    <div class="small text-muted">Tipo de permiso</div>
                    <div class="fw-semibold">{{ p.tipoPermisoNombre }}</div>
                  </div>
                  <div class="col-md-6">
                    <div class="small text-muted">Goce salarial</div>
                    <div class="fw-semibold">{{ p.conGoceSalario ? 'Con goce salarial' : 'Sin goce salarial' }}</div>
                  </div>
                  <div class="col-md-6">
                    <div class="small text-muted">Inicio</div>
                    <div class="fw-semibold">{{ p.fechaHoraInicio | date:'dd/MM/yyyy HH:mm':'-0600' }}</div>
                  </div>
                  <div class="col-md-6">
                    <div class="small text-muted">Fin</div>
                    <div class="fw-semibold">{{ p.fechaHoraFin | date:'dd/MM/yyyy HH:mm':'-0600' }}</div>
                  </div>
                  <div class="col-12">
                    <div class="small text-muted">Motivo</div>
                    <div class="p-2 bg-light rounded border">{{ p.motivo }}</div>
                  </div>
                } @else if (detalle.tipo === 'vacacion') {
                  @let v = asVacacion(detalle.datos);
                  <div class="col-md-4">
                    <div class="small text-muted">Fecha inicio</div>
                    <div class="fw-semibold">{{ v.fechaInicio }}</div>
                  </div>
                  <div class="col-md-4">
                    <div class="small text-muted">Fecha fin</div>
                    <div class="fw-semibold">{{ v.fechaFin }}</div>
                  </div>
                  <div class="col-md-4">
                    <div class="small text-muted">Días hábiles solicitados</div>
                    <div class="fw-bold text-primary">{{ v.diasSolicitados }} día(s)</div>
                  </div>
                } @else {
                  @let h = asHoraExtra(detalle.datos);
                  <div class="col-md-4">
                    <div class="small text-muted">Fecha</div>
                    <div class="fw-semibold">{{ h.fecha }}</div>
                  </div>
                  <div class="col-md-4">
                    <div class="small text-muted">Horario</div>
                    <div class="fw-semibold">{{ h.horaInicio }} - {{ h.horaFin }}</div>
                  </div>
                  <div class="col-md-4">
                    <div class="small text-muted">Tipo y recargo</div>
                    <div class="fw-semibold">{{ h.tipoHoraExtraNombre }} ({{ h.recargo }}x)</div>
                  </div>
                  <div class="col-md-6">
                    <div class="small text-muted">Horas validadas en asistencia</div>
                    <div class="fw-bold text-primary">{{ h.horasValidadas | number:'1.2-2' }} h</div>
                  </div>
                  <div class="col-md-6">
                    <div class="small text-muted">Monto estimado</div>
                    <div class="fw-bold text-success">₡{{ h.montoCalculado | number:'1.2-2' }}</div>
                  </div>
                  <div class="col-12">
                    <div class="small text-muted">Justificación</div>
                    <div class="p-2 bg-light rounded border">{{ h.justificacion }}</div>
                  </div>
                }

                @if (detalle.datos.aprobadorNombre) {
                  <div class="col-md-6">
                    <div class="small text-muted">Resuelto por</div>
                    <div class="fw-semibold">{{ detalle.datos.aprobadorNombre }}</div>
                  </div>
                }
                @if (detalle.datos.fechaResolucion) {
                  <div class="col-md-6">
                    <div class="small text-muted">Fecha de resolución</div>
                    <div class="fw-semibold">{{ detalle.datos.fechaResolucion | date:'dd/MM/yyyy HH:mm':'-0600' }}</div>
                  </div>
                }
                @if (detalle.datos.observacion) {
                  <div class="col-12">
                    <div class="small text-muted">Observación de resolución</div>
                    <div class="p-2 bg-light rounded border">{{ detalle.datos.observacion }}</div>
                  </div>
                }
              </div>

              <!-- Historial de estados -->
              <h6 class="fw-bold mt-4 mb-2">
                <i class="bi bi-clock-history me-1"></i>Historial de Estados
              </h6>
              <div class="table-responsive">
                <table class="table table-sm table-bordered align-middle mb-0">
                  <thead class="table-light">
                    <tr>
                      <th>Fecha</th>
                      <th>Cambio</th>
                      <th>Responsable</th>
                      <th>Observación</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (h of detalle.datos.historialEstados; track $index) {
                      <tr>
                        <td class="small">{{ h.fecha | date:'dd/MM/yyyy HH:mm':'-0600' }}</td>
                        <td>
                          @if (h.estadoAnterior) {
                            <span class="text-muted small">{{ h.estadoAnterior }} → </span>
                          }
                          <span class="badge" [ngClass]="badgeEstado(h.estadoNuevo)">{{ h.estadoNuevo }}</span>
                        </td>
                        <td class="small">{{ h.usuarioNombre }}</td>
                        <td class="small text-muted">{{ h.observacion || '—' }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>

              <!-- Acciones de aprobación/rechazo -->
              @if (puedeResolver() && detalle.datos.estado === 'Pendiente') {
                <div class="mt-4 p-3 border rounded bg-light">
                  <label class="form-label fw-semibold">
                    Observación de resolución
                    <span class="text-muted fw-normal small">(obligatoria para rechazar)</span>
                  </label>
                  <textarea
                    class="form-control mb-2"
                    rows="2"
                    [(ngModel)]="observacion"
                    placeholder="Ingrese una observación o motivo..."
                  ></textarea>
                  @if (errorLocal()) {
                    <div class="text-danger small mb-2">{{ errorLocal() }}</div>
                  }
                  <div class="d-flex justify-content-end gap-2">
                    <button
                      class="btn btn-danger"
                      [disabled]="procesando()"
                      (click)="confirmarRechazo()"
                    >
                      <i class="bi bi-x-circle me-1"></i>Rechazar
                    </button>
                    <button
                      class="btn btn-success"
                      [disabled]="procesando()"
                      (click)="confirmarAprobacion()"
                    >
                      <i class="bi bi-check-circle me-1"></i>Aprobar
                    </button>
                  </div>
                </div>
              }
            </div>

            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" (click)="cerrar.emit()">Cerrar</button>
            </div>
          </div>
        </div>
      </div>
    }
  `
})
export class SolicitudDetalleModalComponent {
  item = input<DetalleSolicitudItem | null>(null);
  puedeResolver = input<boolean>(false);
  procesando = input<boolean>(false);

  cerrar = output<void>();
  aprobar = output<{ observacion?: string }>();
  rechazar = output<{ observacion: string }>();

  observacion = '';
  errorLocal = signal<string | null>(null);

  asPermiso(d: unknown): PermisoSolicitud {
    return d as PermisoSolicitud;
  }

  asVacacion(d: unknown): VacacionSolicitud {
    return d as VacacionSolicitud;
  }

  asHoraExtra(d: unknown): HoraExtraSolicitud {
    return d as HoraExtraSolicitud;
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

  confirmarAprobacion(): void {
    this.errorLocal.set(null);
    this.aprobar.emit({ observacion: this.observacion.trim() || undefined });
    this.observacion = '';
  }

  confirmarRechazo(): void {
    const obs = this.observacion.trim();
    if (!obs) {
      this.errorLocal.set('Debe indicar una observación para rechazar la solicitud.');
      return;
    }
    this.errorLocal.set(null);
    this.rechazar.emit({ observacion: obs });
    this.observacion = '';
  }
}
