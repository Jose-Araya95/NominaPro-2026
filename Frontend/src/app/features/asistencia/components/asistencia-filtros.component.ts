import { Component, input, output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Departamento } from '../../../core/models/catalogo.models';
import { Empleado } from '../../../core/models/empleado.models';
import { AsistenciaFiltros } from '../../../core/models/asistencia.models';
import { anioActualCR, mesActualCR, MESES } from '../../../core/utils/asistencia-fechas';

@Component({
  selector: 'app-asistencia-filtros',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="card border-0 shadow-sm mb-3">
      <div class="card-body py-3">
        <div class="row g-2 align-items-end">
          @if (mostrarEmpleado()) {
            <div class="col-md-3">
              <label class="form-label small fw-semibold mb-1">Empleado</label>
              <select
                class="form-select form-select-sm"
                [value]="empleadoId()"
                (change)="empleadoId.set($any($event.target).value)"
              >
                <option value="">Todos</option>
                @for (emp of empleados(); track emp.id) {
                  <option [value]="emp.id">{{ emp.nombre }}</option>
                }
              </select>
            </div>
          }

          @if (mostrarDepartamento()) {
            <div class="col-md-3">
              <label class="form-label small fw-semibold mb-1">Departamento</label>
              <select
                class="form-select form-select-sm"
                [value]="departamentoId()"
                (change)="departamentoId.set($any($event.target).value)"
              >
                <option value="">Todos</option>
                @for (dep of departamentos(); track dep.id) {
                  <option [value]="dep.id">{{ dep.nombre }}</option>
                }
              </select>
            </div>
          }

          @if (mostrarTipoMarca()) {
            <div class="col-md-2">
              <label class="form-label small fw-semibold mb-1">Tipo de marca</label>
              <select
                class="form-select form-select-sm"
                [value]="tipoMarca()"
                (change)="tipoMarca.set($any($event.target).value)"
              >
                <option value="">Todas</option>
                <option value="Entrada">Entrada</option>
                <option value="Salida">Salida</option>
              </select>
            </div>
          }

          @if (mostrarMesAnio()) {
            <div class="col-md-2">
              <label class="form-label small fw-semibold mb-1">Mes</label>
              <select
                class="form-select form-select-sm"
                [value]="mes()"
                (change)="mes.set(+$any($event.target).value)"
              >
                @for (m of meses; track m.valor) {
                  <option [value]="m.valor">{{ m.nombre }}</option>
                }
              </select>
            </div>
            <div class="col-md-2">
              <label class="form-label small fw-semibold mb-1">Año</label>
              <input
                type="number"
                class="form-control form-control-sm"
                min="2000"
                max="2100"
                [value]="anio()"
                (change)="anio.set(+$any($event.target).value)"
              />
            </div>
          }

          @if (mostrarRangoFechas()) {
            <div class="col-md-2">
              <label class="form-label small fw-semibold mb-1">Desde</label>
              <input
                type="date"
                class="form-control form-control-sm"
                [value]="fechaInicio()"
                (change)="fechaInicio.set($any($event.target).value)"
              />
            </div>
            <div class="col-md-2">
              <label class="form-label small fw-semibold mb-1">Hasta</label>
              <input
                type="date"
                class="form-control form-control-sm"
                [value]="fechaFin()"
                (change)="fechaFin.set($any($event.target).value)"
              />
            </div>
          }

          <div class="col-md-auto d-flex gap-2">
            <button class="btn btn-primary btn-sm" [disabled]="cargando()" (click)="aplicar()">
              <i class="bi bi-search me-1"></i>Filtrar
            </button>
            <button class="btn btn-outline-secondary btn-sm" [disabled]="cargando()" (click)="limpiar()">
              Limpiar
            </button>
          </div>
        </div>
      </div>
    </div>
  `
})
export class AsistenciaFiltrosComponent {
  empleados = input<Empleado[]>([]);
  departamentos = input<Departamento[]>([]);
  mostrarEmpleado = input(true);
  mostrarDepartamento = input(true);
  mostrarTipoMarca = input(false);
  mostrarMesAnio = input(false);
  mostrarRangoFechas = input(true);
  cargando = input(false);

  filtros = output<AsistenciaFiltros>();

  meses = MESES;
  empleadoId = signal('');
  departamentoId = signal('');
  tipoMarca = signal('');
  mes = signal(mesActualCR());
  anio = signal(anioActualCR());
  fechaInicio = signal('');
  fechaFin = signal('');

  aplicar(): void {
    const filtros: AsistenciaFiltros = {};

    if (this.mostrarEmpleado()) filtros.empleadoId = this.empleadoId() || null;
    if (this.mostrarDepartamento()) filtros.departamentoId = this.departamentoId() || null;
    if (this.mostrarTipoMarca()) filtros.tipoMarca = this.tipoMarca() || null;

    if (this.mostrarMesAnio()) {
      filtros.mes = this.mes();
      filtros.anio = this.anio();
    } else if (this.mostrarRangoFechas()) {
      filtros.fechaInicio = this.fechaInicio() || null;
      filtros.fechaFin = this.fechaFin() || null;
    }

    this.filtros.emit(filtros);
  }

  limpiar(): void {
    this.empleadoId.set('');
    this.departamentoId.set('');
    this.tipoMarca.set('');
    this.fechaInicio.set('');
    this.fechaFin.set('');
    this.mes.set(mesActualCR());
    this.anio.set(anioActualCR());

    this.filtros.emit(
      this.mostrarMesAnio()
        ? { mes: this.mes(), anio: this.anio() }
        : {}
    );
  }
}
