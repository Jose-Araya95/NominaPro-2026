import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolicitudService } from '../../../core/services/solicitud.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { Empleado } from '../../../core/models/empleado.models';
import { Departamento } from '../../../core/models/catalogo.models';
import { ReporteHorasExtras } from '../../../core/models/solicitud.models';

@Component({
  selector: 'app-reporte-horas-extras',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="mb-3">
      <h3 class="fw-bold mb-0"><i class="bi bi-graph-up-arrow me-2 text-primary"></i>Reporte de Horas Extras</h3>
      <small class="text-muted">Consultá el resumen de horas extras aprobadas y montos por colaborador, departamento y periodo.</small>
    </div>

    @if (error()) {
      <div class="alert alert-danger">{{ error() }}</div>
    }

    <div class="card shadow-sm mb-3">
      <div class="card-body row g-2 align-items-end">
        <div class="col-md-3">
          <label class="form-label small text-muted mb-1">Departamento</label>
          <select class="form-select form-select-sm" [(ngModel)]="filtroDepartamentoId">
            <option value="">Todos</option>
            @for (d of departamentos(); track d.id) {
              <option [value]="d.id">{{ d.nombre }}</option>
            }
          </select>
        </div>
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
          <label class="form-label small text-muted mb-1">Desde</label>
          <input type="date" class="form-control form-control-sm" [(ngModel)]="filtroDesde" />
        </div>
        <div class="col-md-2">
          <label class="form-label small text-muted mb-1">Hasta</label>
          <input type="date" class="form-control form-control-sm" [(ngModel)]="filtroHasta" />
        </div>
        <div class="col-md-2">
          <button class="btn btn-sm btn-primary w-100" (click)="cargarReporte()">Generar Reporte</button>
        </div>
      </div>
    </div>

    @if (reporte(); as rep) {
      <div class="row g-3 mb-3">
        <div class="col-md-4">
          <div class="card shadow-sm border-0">
            <div class="card-body">
              <div class="small text-muted">Total de solicitudes</div>
              <div class="fs-3 fw-bold">{{ rep.totalSolicitudes }}</div>
              <div class="small text-muted">Periodo: {{ rep.desde }} al {{ rep.hasta }}</div>
            </div>
          </div>
        </div>
        <div class="col-md-4">
          <div class="card shadow-sm border-0">
            <div class="card-body">
              <div class="small text-muted">Horas extras aprobadas</div>
              <div class="fs-3 fw-bold text-primary">{{ rep.totalHoras | number:'1.2-2' }} h</div>
            </div>
          </div>
        </div>
        <div class="col-md-4">
          <div class="card shadow-sm border-0">
            <div class="card-body">
              <div class="small text-muted">Monto total aprobado</div>
              <div class="fs-3 fw-bold text-success">₡{{ rep.totalMonto | number:'1.2-2' }}</div>
            </div>
          </div>
        </div>
      </div>

      <div class="card shadow-sm">
        <div class="table-responsive">
          <table class="table table-hover align-middle mb-0">
            <thead class="table-light">
              <tr>
                <th>Colaborador</th>
                <th>Departamento</th>
                <th class="text-center">Solicitudes</th>
                <th class="text-center">Aprobadas</th>
                <th class="text-center">Pendientes</th>
                <th class="text-center">Rechazadas</th>
                <th class="text-end">Horas Aprobadas</th>
                <th class="text-end">Monto Aprobado</th>
              </tr>
            </thead>
            <tbody>
              @if (rep.porEmpleado.length === 0) {
                <tr>
                  <td colspan="8" class="text-center py-4 text-muted">No hay registros en el periodo seleccionado.</td>
                </tr>
              } @else {
                @for (item of rep.porEmpleado; track item.empleadoId) {
                  <tr>
                    <td class="fw-semibold">{{ item.empleadoNombre }}</td>
                    <td class="small">{{ item.departamentoNombre }}</td>
                    <td class="text-center">{{ item.cantidadSolicitudes }}</td>
                    <td class="text-center"><span class="badge bg-success">{{ item.aprobadas }}</span></td>
                    <td class="text-center"><span class="badge bg-warning text-dark">{{ item.pendientes }}</span></td>
                    <td class="text-center"><span class="badge bg-danger">{{ item.rechazadas }}</span></td>
                    <td class="text-end fw-bold text-primary">{{ item.totalHorasValidadas | number:'1.2-2' }} h</td>
                    <td class="text-end fw-bold text-success">₡{{ item.totalMontoAprobado | number:'1.2-2' }}</td>
                  </tr>
                }
              }
            </tbody>
          </table>
        </div>
      </div>
    }
  `
})
export class ReporteHorasExtrasComponent implements OnInit {
  private solicitudService = inject(SolicitudService);
  private empleadoService = inject(EmpleadoService);
  private catalogoService = inject(CatalogoService);

  reporte = signal<ReporteHorasExtras | null>(null);
  empleados = signal<Empleado[]>([]);
  departamentos = signal<Departamento[]>([]);
  error = signal<string | null>(null);

  filtroEmpleadoId = '';
  filtroDepartamentoId = '';
  filtroDesde = '';
  filtroHasta = '';

  ngOnInit(): void {
    this.empleadoService.getAll().subscribe({ next: (res) => this.empleados.set(res) });
    this.catalogoService.getDepartamentos().subscribe({ next: (res) => this.departamentos.set(res) });
    this.cargarReporte();
  }

  cargarReporte(): void {
    this.error.set(null);
    this.solicitudService
      .getReporteHorasExtras({
        empleadoId: this.filtroEmpleadoId || undefined,
        departamentoId: this.filtroDepartamentoId || undefined,
        fechaInicio: this.filtroDesde || undefined,
        fechaFin: this.filtroHasta || undefined
      })
      .subscribe({
        next: (data) => this.reporte.set(data),
        error: (err) => this.error.set(err.error?.mensaje || 'Error al generar el reporte.')
      });
  }
}
