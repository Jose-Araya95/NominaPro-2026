import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { AsistenciaService } from '../../../core/services/asistencia.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { Empleado } from '../../../core/models/empleado.models';
import { Departamento } from '../../../core/models/catalogo.models';
import {
  AsistenciaFiltros,
  MarcaAsistencia,
  RegistroAsistencia
} from '../../../core/models/asistencia.models';
import { AsistenciaFiltrosComponent } from '../components/asistencia-filtros.component';
import { aInputLocalCR } from '../../../core/utils/asistencia-fechas';

@Component({
  selector: 'app-ajustar-asistencia',
  standalone: true,
  imports: [CommonModule, RouterLink, AsistenciaFiltrosComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Ajustar Asistencia</h4>
        <small class="text-muted">Corrección manual de marcaciones con justificación obligatoria</small>
      </div>
      <a routerLink="/asistencia/ajustes/historial" class="btn btn-sm btn-outline-secondary">
        <i class="bi bi-clock-history me-1"></i>Historial de ajustes
      </a>
    </div>

    @if (mensaje()) {
      <div class="alert alert-success alert-dismissible fade show py-2 small" role="alert">
        <i class="bi bi-check-circle-fill me-1"></i> {{ mensaje() }}
        <button type="button" class="btn-close btn-sm" (click)="mensaje.set(null)"></button>
      </div>
    }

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

    @if (marcaSeleccionada(); as marca) {
      <div class="card border-0 shadow-sm mb-3 border-start border-4 border-primary">
        <div class="card-body">
          <div class="d-flex justify-content-between align-items-start">
            <div>
              <div class="fw-bold">Ajustar marcación de {{ marca.empleadoNombre }}</div>
              <small class="text-muted">
                {{ marca.tipoMarca }} registrada el
                {{ marca.fechaHora | date: 'dd/MM/yyyy HH:mm:ss' : '-0600' }}
                (hora Costa Rica)
              </small>
            </div>
            <button type="button" class="btn-close" aria-label="Cerrar" (click)="cancelar()"></button>
          </div>

          <div class="row g-2 mt-2">
            <div class="col-md-4">
              <label class="form-label small fw-semibold mb-1">Nueva fecha y hora</label>
              <input
                type="datetime-local"
                class="form-control form-control-sm"
                [value]="nuevaFechaHora()"
                (change)="nuevaFechaHora.set($any($event.target).value)"
              />
              <div class="form-text" style="font-size: 0.7rem;">Se interpreta en hora de Costa Rica.</div>
            </div>
            <div class="col-md-6">
              <label class="form-label small fw-semibold mb-1">Justificación *</label>
              <input
                type="text"
                class="form-control form-control-sm"
                maxlength="500"
                placeholder="Motivo del ajuste (mínimo 5 caracteres)"
                [value]="justificacion()"
                (input)="justificacion.set($any($event.target).value)"
              />
            </div>
            <div class="col-md-2 d-flex align-items-end">
              <button class="btn btn-primary btn-sm w-100" [disabled]="guardando()" (click)="guardar()">
                @if (guardando()) {
                  <span class="spinner-border spinner-border-sm me-1"></span>
                } @else {
                  <i class="bi bi-save me-1"></i>
                }
                Guardar
              </button>
            </div>
          </div>
        </div>
      </div>
    }

    <div class="card border-0 shadow-sm">
      <div class="card-header bg-white fw-bold">Marcaciones del período</div>
      <div class="card-body p-0">
        @if (cargando()) {
          <div class="p-3 text-center text-muted small">
            <span class="spinner-border spinner-border-sm me-2"></span>Cargando marcaciones...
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
                  <th>Estado</th>
                </tr>
              </thead>
              <tbody>
                @for (registro of registros(); track registro.fecha + '-' + registro.empleadoId + '-' + (registro.entradaId ?? registro.salidaId ?? 'x')) {
                  <tr>
                    <td>
                      <div class="fw-semibold">{{ registro.empleadoNombre }}</div>
                      <div class="text-muted" style="font-size: 0.75rem;">{{ registro.departamentoNombre }}</div>
                    </td>
                    <td>{{ registro.fecha }}</td>
                    <td>
                      @if (registro.entradaId) {
                        <button class="btn btn-sm btn-outline-primary" (click)="seleccionar(registro.entradaId)">
                          <i class="bi bi-pencil me-1"></i>
                          {{ registro.horaEntrada | date: 'HH:mm:ss' : '-0600' }}
                        </button>
                      } @else {
                        <span class="text-muted">—</span>
                      }
                    </td>
                    <td>
                      @if (registro.salidaId) {
                        <button class="btn btn-sm btn-outline-danger" (click)="seleccionar(registro.salidaId)">
                          <i class="bi bi-pencil me-1"></i>
                          {{ registro.horaSalida | date: 'HH:mm:ss' : '-0600' }}
                        </button>
                      } @else {
                        <span class="text-muted">—</span>
                      }
                    </td>
                    <td>
                      <span class="badge" [ngClass]="claseEstado(registro.estado)">{{ registro.estado }}</span>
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
export class AjustarAsistenciaComponent implements OnInit {
  authService = inject(AuthService);
  private asistenciaService = inject(AsistenciaService);
  private empleadoService = inject(EmpleadoService);
  private catalogoService = inject(CatalogoService);

  registros = signal<RegistroAsistencia[]>([]);
  empleados = signal<Empleado[]>([]);
  departamentos = signal<Departamento[]>([]);
  cargando = signal(false);
  guardando = signal(false);
  error = signal<string | null>(null);
  mensaje = signal<string | null>(null);
  filtros = signal<AsistenciaFiltros>({});

  marcaSeleccionada = signal<MarcaAsistencia | null>(null);
  nuevaFechaHora = signal('');
  justificacion = signal('');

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

  seleccionar(id: string | null | undefined): void {
    if (!id) return;

    this.error.set(null);
    this.mensaje.set(null);

    this.asistenciaService.getMarca(id).subscribe({
      next: (marca) => {
        this.marcaSeleccionada.set(marca);
        this.nuevaFechaHora.set(aInputLocalCR(marca.fechaHora));
        this.justificacion.set('');
      },
      error: (err) => this.error.set(this.mensajeError(err))
    });
  }

  cancelar(): void {
    this.marcaSeleccionada.set(null);
    this.nuevaFechaHora.set('');
    this.justificacion.set('');
  }

  guardar(): void {
    const marca = this.marcaSeleccionada();
    if (!marca) return;

    if (!this.nuevaFechaHora()) {
      this.error.set('Debe indicar la nueva fecha y hora.');
      return;
    }

    if (this.justificacion().trim().length < 5) {
      this.error.set('La justificación es obligatoria y debe tener al menos 5 caracteres.');
      return;
    }

    const confirmado = confirm(
      `¿Confirma el ajuste de la marcación ${marca.tipoMarca} de ${marca.empleadoNombre}?\n\n` +
        `Fecha anterior: ${new Date(marca.fechaHora).toLocaleString('es-CR', { timeZone: 'America/Costa_Rica' })}\n` +
        `Fecha nueva: ${this.nuevaFechaHora().replace('T', ' ')}`
    );

    if (!confirmado) return;

    this.guardando.set(true);
    this.error.set(null);
    this.mensaje.set(null);

    this.asistenciaService
      .ajustarMarca(marca.id, {
        fechaHoraNueva: this.nuevaFechaHora(),
        justificacion: this.justificacion().trim()
      })
      .subscribe({
        next: (respuesta) => {
          this.guardando.set(false);
          this.mensaje.set(respuesta?.mensaje || 'Marcación ajustada correctamente.');
          this.cancelar();
          this.cargar();
        },
        error: (err) => {
          this.guardando.set(false);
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
      next: (empleados) => this.empleados.set(empleados),
      error: () => this.empleados.set([])
    });
  }

  private mensajeError(err: any): string {
    return err?.error?.mensaje || err?.error?.title || 'No fue posible completar la operación.';
  }
}
