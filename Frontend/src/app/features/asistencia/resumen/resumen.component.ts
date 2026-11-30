import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../../core/services/auth.service';
import { AsistenciaService } from '../../../core/services/asistencia.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { Empleado } from '../../../core/models/empleado.models';
import { Departamento } from '../../../core/models/catalogo.models';
import { AsistenciaFiltros, ResumenMensual } from '../../../core/models/asistencia.models';
import { AsistenciaFiltrosComponent } from '../components/asistencia-filtros.component';
import { anioActualCR, mesActualCR } from '../../../core/utils/asistencia-fechas';

@Component({
  selector: 'app-resumen-asistencia',
  standalone: true,
  imports: [CommonModule, AsistenciaFiltrosComponent],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Resumen Mensual de Asistencia</h4>
        <small class="text-muted">Indicadores para nómina y horas extras</small>
      </div>
      @if (resumen(); as data) {
        <span class="badge bg-dark">{{ data.desde }} al {{ data.hasta }}</span>
      }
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
      [mostrarMesAnio]="true"
      [mostrarRangoFechas]="false"
      [cargando]="cargando()"
      (filtros)="aplicarFiltros($event)"
    />

    @if (resumen(); as data) {
      <div class="row row-cols-2 row-cols-md-3 row-cols-xl-4 g-2 mb-3">
        <div class="col">
          <div class="card border-0 shadow-sm h-100">
            <div class="card-body py-2">
              <div class="text-muted small">Días laborados</div>
              <div class="fs-5 fw-bold">{{ data.totales.diasLaborados }}</div>
              <div class="text-muted" style="font-size: 0.7rem;">de {{ data.totales.diasLaborables }} laborables</div>
            </div>
          </div>
        </div>
        <div class="col">
          <div class="card border-0 shadow-sm h-100">
            <div class="card-body py-2">
              <div class="text-muted small">Tardías</div>
              <div class="fs-5 fw-bold text-warning">{{ data.totales.tardias }}</div>
            </div>
          </div>
        </div>
        <div class="col">
          <div class="card border-0 shadow-sm h-100">
            <div class="card-body py-2">
              <div class="text-muted small">Salidas anticipadas</div>
              <div class="fs-5 fw-bold text-danger">{{ data.totales.salidasAnticipadas }}</div>
            </div>
          </div>
        </div>
        <div class="col">
          <div class="card border-0 shadow-sm h-100">
            <div class="card-body py-2">
              <div class="text-muted small">Ausencias justificadas</div>
              <div class="fs-5 fw-bold text-success">{{ data.totales.ausenciasJustificadas }}</div>
            </div>
          </div>
        </div>
        <div class="col">
          <div class="card border-0 shadow-sm h-100">
            <div class="card-body py-2">
              <div class="text-muted small">Ausencias injustificadas</div>
              <div class="fs-5 fw-bold text-danger">{{ data.totales.ausenciasInjustificadas }}</div>
            </div>
          </div>
        </div>
        <div class="col">
          <div class="card border-0 shadow-sm h-100">
            <div class="card-body py-2">
              <div class="text-muted small">Horas trabajadas</div>
              <div class="fs-5 fw-bold">{{ data.totales.horasTrabajadas | number: '1.2-2' }}</div>
            </div>
          </div>
        </div>
        <div class="col">
          <div class="card border-0 shadow-sm h-100">
            <div class="card-body py-2">
              <div class="text-muted small">Horas extra estimadas</div>
              <div class="fs-5 fw-bold text-info">{{ data.totales.horasExtraEstimadas | number: '1.2-2' }}</div>
            </div>
          </div>
        </div>
      </div>

      <div class="card border-0 shadow-sm">
        <div class="card-body p-0">
          @if (cargando()) {
            <div class="p-3 text-center text-muted small">
              <span class="spinner-border spinner-border-sm me-2"></span>Calculando resumen...
            </div>
          } @else if (data.resumenes.length === 0) {
            <div class="p-3 text-center text-muted small">No hay empleados para el período seleccionado.</div>
          } @else {
            <div class="table-responsive">
              <table class="table table-hover align-middle mb-0 small">
                <thead class="table-light">
                  <tr>
                    <th>Empleado</th>
                    <th>Departamento</th>
                    <th class="text-center">Laborables</th>
                    <th class="text-center">Laborados</th>
                    <th class="text-center">Tardías</th>
                    <th class="text-center">Sal. anticipadas</th>
                    <th class="text-center">Aus. justificadas</th>
                    <th class="text-center">Aus. injustificadas</th>
                    <th class="text-center">Jornadas incompletas</th>
                    <th class="text-end">Horas trab.</th>
                    <th class="text-end">Horas ord.</th>
                    <th class="text-end">Horas extra</th>
                  </tr>
                </thead>
                <tbody>
                  @for (fila of data.resumenes; track fila.empleadoId) {
                    <tr>
                      <td class="fw-semibold">{{ fila.empleadoNombre }}</td>
                      <td>{{ fila.departamentoNombre }}</td>
                      <td class="text-center">{{ fila.diasLaborables }}</td>
                      <td class="text-center">{{ fila.diasLaborados }}</td>
                      <td class="text-center">
                        <span class="badge" [class.bg-warning]="fila.tardias > 0" [class.text-dark]="fila.tardias > 0" [class.bg-light]="fila.tardias === 0" [class.text-muted]="fila.tardias === 0">
                          {{ fila.tardias }}
                        </span>
                      </td>
                      <td class="text-center">
                        <span class="badge" [class.bg-danger]="fila.salidasAnticipadas > 0" [class.bg-light]="fila.salidasAnticipadas === 0" [class.text-muted]="fila.salidasAnticipadas === 0">
                          {{ fila.salidasAnticipadas }}
                        </span>
                      </td>
                      <td class="text-center">{{ fila.ausenciasJustificadas }}</td>
                      <td class="text-center">
                        <span class="badge" [class.bg-danger]="fila.ausenciasInjustificadas > 0" [class.bg-light]="fila.ausenciasInjustificadas === 0" [class.text-muted]="fila.ausenciasInjustificadas === 0">
                          {{ fila.ausenciasInjustificadas }}
                        </span>
                      </td>
                      <td class="text-center">{{ fila.jornadasIncompletas }}</td>
                      <td class="text-end fw-semibold">{{ fila.horasTrabajadas | number: '1.2-2' }}</td>
                      <td class="text-end">{{ fila.horasOrdinarias | number: '1.2-2' }}</td>
                      <td class="text-end text-info fw-semibold">{{ fila.horasExtraEstimadas | number: '1.2-2' }}</td>
                    </tr>
                  }
                </tbody>
                <tfoot class="table-light fw-semibold">
                  <tr>
                    <td colspan="2">Totales</td>
                    <td class="text-center">{{ data.totales.diasLaborables }}</td>
                    <td class="text-center">{{ data.totales.diasLaborados }}</td>
                    <td class="text-center">{{ data.totales.tardias }}</td>
                    <td class="text-center">{{ data.totales.salidasAnticipadas }}</td>
                    <td class="text-center">{{ data.totales.ausenciasJustificadas }}</td>
                    <td class="text-center">{{ data.totales.ausenciasInjustificadas }}</td>
                    <td class="text-center">{{ data.totales.jornadasIncompletas }}</td>
                    <td class="text-end">{{ data.totales.horasTrabajadas | number: '1.2-2' }}</td>
                    <td class="text-end">{{ data.totales.horasOrdinarias | number: '1.2-2' }}</td>
                    <td class="text-end">{{ data.totales.horasExtraEstimadas | number: '1.2-2' }}</td>
                  </tr>
                </tfoot>
              </table>
            </div>
          }
        </div>
      </div>
    } @else if (cargando()) {
      <div class="card border-0 shadow-sm">
        <div class="card-body p-4 text-center text-muted small">
          <span class="spinner-border spinner-border-sm me-2"></span>Calculando resumen...
        </div>
      </div>
    }
  `
})
export class ResumenAsistenciaComponent implements OnInit {
  authService = inject(AuthService);
  private asistenciaService = inject(AsistenciaService);
  private empleadoService = inject(EmpleadoService);
  private catalogoService = inject(CatalogoService);

  resumen = signal<ResumenMensual | null>(null);
  empleados = signal<Empleado[]>([]);
  departamentos = signal<Departamento[]>([]);
  cargando = signal(false);
  error = signal<string | null>(null);
  filtros = signal<AsistenciaFiltros>({ mes: mesActualCR(), anio: anioActualCR() });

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

    this.asistenciaService.getResumenMensual(this.filtros()).subscribe({
      next: (resumen) => {
        this.resumen.set(resumen);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.error.set(this.mensajeError(err));
      }
    });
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
    return err?.error?.mensaje || err?.error?.title || 'No fue posible calcular el resumen.';
  }
}
