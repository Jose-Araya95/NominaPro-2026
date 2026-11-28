import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { CatalogoService } from '../../../core/services/catalogo.service';
import { CreateEmpleadoDto, Empleado, UpdateEmpleadoDto } from '../../../core/models/empleado.models';
import { Departamento } from '../../../core/models/catalogo.models';

@Component({
  selector: 'app-empleados',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Gestión de Empleados</h4>
        <small class="text-muted">Expediente base, salario, horario y jerarquía organizacional</small>
      </div>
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

    <div class="row g-4">
      <!-- Formulario -->
      <div class="col-lg-5">
        <div class="card border-0 shadow-sm">
          <div class="card-header bg-white fw-bold">
            {{ editingId() ? 'Editar Empleado' : 'Registrar Nuevo Empleado' }}
          </div>
          <div class="card-body">
            <form [formGroup]="form" (ngSubmit)="guardar()">
              <div class="row g-2 mb-2">
                <div class="col-md-5">
                  <label class="form-label small fw-semibold">Identificación</label>
                  <input type="text" class="form-control form-control-sm" formControlName="identificacion" placeholder="1-1234-5678" />
                </div>
                <div class="col-md-7">
                  <label class="form-label small fw-semibold">Nombre Completo</label>
                  <input type="text" class="form-control form-control-sm" formControlName="nombre" placeholder="Nombre y apellidos" />
                </div>
              </div>

              <div class="row g-2 mb-2">
                <div class="col-md-6">
                  <label class="form-label small fw-semibold">Departamento</label>
                  <select class="form-select form-select-sm" formControlName="departamentoId">
                    <option value="">Seleccione...</option>
                    @for (dep of departamentos(); track dep.id) {
                      <option [value]="dep.id">{{ dep.nombre }}</option>
                    }
                  </select>
                </div>
                <div class="col-md-6">
                  <label class="form-label small fw-semibold">Puesto</label>
                  <input type="text" class="form-control form-control-sm" formControlName="puesto" placeholder="Ej. Desarrollador" />
                </div>
              </div>

              <div class="row g-2 mb-2">
                <div class="col-md-6">
                  <label class="form-label small fw-semibold">Jefatura Directa</label>
                  <select class="form-select form-select-sm" formControlName="jefaturaId">
                    <option value="">Sin jefatura directa</option>
                    @for (emp of empleados(); track emp.id) {
                      @if (emp.id !== editingId() && emp.activo) {
                        <option [value]="emp.id">{{ emp.nombre }}</option>
                      }
                    }
                  </select>
                </div>
                <div class="col-md-6">
                  <label class="form-label small fw-semibold">Fecha de Ingreso</label>
                  <input type="date" class="form-control form-control-sm" formControlName="fechaIngreso" />
                </div>
              </div>

              <div class="row g-2 mb-2">
                <div class="col-md-6">
                  <label class="form-label small fw-semibold">Salario Base (₡)</label>
                  <input type="number" class="form-control form-control-sm" formControlName="salarioBase" />
                </div>
                <div class="col-md-6">
                  <label class="form-label small fw-semibold">Tipo de Jornada</label>
                  <select class="form-select form-select-sm" formControlName="tipoJornada">
                    <option value="Tiempo Completo">Tiempo Completo</option>
                    <option value="Medio Tiempo">Medio Tiempo</option>
                    <option value="Por Horas">Por Horas</option>
                  </select>
                </div>
              </div>

              <!-- Horario -->
              <div class="border rounded p-2 mb-2 bg-light">
                <div class="small fw-semibold mb-1">Horario Laboral</div>
                <div class="row g-2 mb-2">
                  <div class="col-6">
                    <label class="form-label small mb-0">Entrada</label>
                    <input type="time" class="form-control form-control-sm" formControlName="horaEntrada" />
                  </div>
                  <div class="col-6">
                    <label class="form-label small mb-0">Salida</label>
                    <input type="time" class="form-control form-control-sm" formControlName="horaSalida" />
                  </div>
                </div>
                <div class="d-flex flex-wrap gap-2">
                  @for (dia of diasDisponibles; track dia) {
                    <div class="form-check form-check-inline m-0">
                      <input
                        class="form-check-input"
                        type="checkbox"
                        [id]="'dia-' + dia"
                        [checked]="diasSeleccionados().includes(dia)"
                        (change)="toggleDia(dia)"
                      />
                      <label class="form-check-label small" [for]="'dia-' + dia">{{ dia.slice(0, 3) }}</label>
                    </div>
                  }
                </div>
              </div>

              <!-- Fotografía Base64 -->
              <div class="mb-2">
                <label class="form-label small fw-semibold">Fotografía (opcional, máx. 1 MB)</label>
                <input type="file" class="form-control form-control-sm" accept="image/*" (change)="onFileSelected($event)" />
                @if (fotoPreview()) {
                  <div class="mt-2 d-flex align-items-center gap-2">
                    <img [src]="fotoPreview()" alt="Vista previa" class="rounded-circle border" style="width: 48px; height: 48px; object-fit: cover;" />
                    <button type="button" class="btn btn-sm btn-outline-danger" (click)="fotoPreview.set(null)">Quitar foto</button>
                  </div>
                }
              </div>

              @if (editingId()) {
                <div class="form-check form-switch mb-3">
                  <input class="form-check-input" type="checkbox" id="empActivo" formControlName="activo" />
                  <label class="form-check-label small fw-semibold" for="empActivo">Empleado Activo</label>
                </div>
              }

              <div class="d-flex gap-2 mt-3">
                <button type="submit" class="btn btn-primary btn-sm flex-grow-1" [disabled]="saving()">
                  {{ editingId() ? 'Actualizar Empleado' : 'Registrar Empleado' }}
                </button>
                @if (editingId()) {
                  <button type="button" class="btn btn-outline-secondary btn-sm" (click)="cancelarEdicion()">
                    Cancelar
                  </button>
                }
              </div>
            </form>
          </div>
        </div>
      </div>

      <!-- Tabla de Empleados -->
      <div class="col-lg-7">
        <div class="card border-0 shadow-sm">
          <div class="card-body p-0">
            <div class="table-responsive">
              <table class="table table-hover align-middle mb-0 small">
                <thead class="table-light">
                  <tr>
                    <th>Colaborador</th>
                    <th>Departamento / Puesto</th>
                    <th>Salario</th>
                    <th>Estado</th>
                    <th class="text-end">Acciones</th>
                  </tr>
                </thead>
                <tbody>
                  @for (emp of empleados(); track emp.id) {
                    <tr>
                      <td>
                        <div class="d-flex align-items-center gap-2">
                          @if (emp.fotoBase64) {
                            <img [src]="emp.fotoBase64" alt="Foto" class="rounded-circle border" style="width: 34px; height: 34px; object-fit: cover;" />
                          } @else {
                            <div class="bg-secondary text-white rounded-circle d-flex align-items-center justify-content-center fw-bold" style="width: 34px; height: 34px; font-size: 0.75rem;">
                              {{ emp.nombre.charAt(0) }}
                            </div>
                          }
                          <div>
                            <div class="fw-semibold">{{ emp.nombre }}</div>
                            <div class="text-muted" style="font-size: 0.75rem;">{{ emp.identificacion }}</div>
                          </div>
                        </div>
                      </td>
                      <td>
                        <div>{{ emp.departamentoNombre }}</div>
                        <div class="text-muted" style="font-size: 0.75rem;">{{ emp.puesto }}</div>
                      </td>
                      <td class="fw-semibold">₡{{ emp.salarioBase | number:'1.0-0' }}</td>
                      <td>
                        <span class="badge" [class.bg-success]="emp.activo" [class.bg-secondary]="!emp.activo">
                          {{ emp.activo ? 'Activo' : 'Inactivo' }}
                        </span>
                      </td>
                      <td class="text-end text-nowrap">
                        <button class="btn btn-sm btn-outline-primary me-1" title="Editar" (click)="editar(emp)">
                          <i class="bi bi-pencil"></i>
                        </button>
                        @if (emp.activo) {
                          <button class="btn btn-sm btn-outline-danger" title="Inactivar" (click)="inactivar(emp)">
                            <i class="bi bi-person-x"></i>
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </div>
    </div>
  `
})
export class EmpleadosComponent implements OnInit {
  private fb = inject(FormBuilder);
  private empleadoService = inject(EmpleadoService);
  private catalogoService = inject(CatalogoService);

  empleados = signal<Empleado[]>([]);
  departamentos = signal<Departamento[]>([]);
  editingId = signal<string | null>(null);
  saving = signal(false);
  mensaje = signal<string | null>(null);
  error = signal<string | null>(null);
  fotoPreview = signal<string | null>(null);

  diasDisponibles = ['Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado', 'Domingo'];
  diasSeleccionados = signal<string[]>(['Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes']);

  form = this.fb.group({
    identificacion: ['', Validators.required],
    nombre: ['', Validators.required],
    departamentoId: ['', Validators.required],
    puesto: ['', Validators.required],
    jefaturaId: [''],
    fechaIngreso: ['', Validators.required],
    salarioBase: [500000, [Validators.required, Validators.min(1)]],
    tipoJornada: ['Tiempo Completo', Validators.required],
    horaEntrada: ['08:00', Validators.required],
    horaSalida: ['17:00', Validators.required],
    activo: [true]
  });

  ngOnInit(): void {
    this.cargarDatos();
  }

  cargarDatos(): void {
    this.empleadoService.getAll().subscribe((data) => this.empleados.set(data));
    this.catalogoService.getDepartamentos().subscribe((data) => this.departamentos.set(data));
  }

  toggleDia(dia: string): void {
    const actual = this.diasSeleccionados();
    if (actual.includes(dia)) {
      this.diasSeleccionados.set(actual.filter((d) => d !== dia));
    } else {
      this.diasSeleccionados.set([...actual, dia]);
    }
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0) return;

    const file = input.files[0];
    if (file.size > 1024 * 1024) {
      this.error.set('La fotografía no debe superar 1 MB.');
      input.value = '';
      return;
    }

    const reader = new FileReader();
    reader.onload = () => this.fotoPreview.set(reader.result as string);
    reader.readAsDataURL(file);
  }

  editar(emp: Empleado): void {
    this.editingId.set(emp.id);
    this.fotoPreview.set(emp.fotoBase64 ?? null);
    this.diasSeleccionados.set(emp.horario?.diasLaborales ?? ['Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes']);

    this.form.patchValue({
      identificacion: emp.identificacion,
      nombre: emp.nombre,
      departamentoId: emp.departamentoId,
      puesto: emp.puesto,
      jefaturaId: emp.jefaturaId ?? '',
      fechaIngreso: emp.fechaIngreso ? emp.fechaIngreso.substring(0, 10) : '',
      salarioBase: emp.salarioBase,
      tipoJornada: emp.tipoJornada,
      horaEntrada: emp.horario?.horaEntrada ?? '08:00',
      horaSalida: emp.horario?.horaSalida ?? '17:00',
      activo: emp.activo
    });
  }

  cancelarEdicion(): void {
    this.editingId.set(null);
    this.fotoPreview.set(null);
    this.diasSeleccionados.set(['Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes']);
    this.form.reset({
      identificacion: '',
      nombre: '',
      departamentoId: '',
      puesto: '',
      jefaturaId: '',
      fechaIngreso: '',
      salarioBase: 500000,
      tipoJornada: 'Tiempo Completo',
      horaEntrada: '08:00',
      horaSalida: '17:00',
      activo: true
    });
  }

  guardar(): void {
    if (this.form.invalid || this.diasSeleccionados().length === 0) {
      this.error.set('Completá los campos obligatorios y seleccioná al menos un día laboral.');
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    const val = this.form.getRawValue();
    const id = this.editingId();

    const basePayload: CreateEmpleadoDto = {
      identificacion: val.identificacion!,
      nombre: val.nombre!,
      departamentoId: val.departamentoId!,
      puesto: val.puesto!,
      jefaturaId: val.jefaturaId ? val.jefaturaId : null,
      fechaIngreso: val.fechaIngreso!,
      salarioBase: Number(val.salarioBase),
      tipoJornada: val.tipoJornada!,
      horario: {
        horaEntrada: val.horaEntrada!,
        horaSalida: val.horaSalida!,
        diasLaborales: this.diasSeleccionados()
      },
      fotoBase64: this.fotoPreview()
    };

    let request$: Observable<unknown>;
    if (id) {
      const updatePayload: UpdateEmpleadoDto = { ...basePayload, activo: !!val.activo };
      request$ = this.empleadoService.update(id, updatePayload);
    } else {
      request$ = this.empleadoService.create(basePayload);
    }

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.mensaje.set(id ? 'Empleado actualizado correctamente.' : 'Empleado registrado correctamente.');
        this.cancelarEdicion();
        this.cargarDatos();
      },
      error: (err: any) => {
        this.saving.set(false);
        this.error.set(err.error?.mensaje || 'Error al guardar el empleado.');
      }
    });
  }

  inactivar(emp: Empleado): void {
    if (!confirm(`¿Seguro que deseas inactivar a ${emp.nombre}?`)) return;
    this.empleadoService.inactivar(emp.id).subscribe({
      next: () => {
        this.mensaje.set(`Empleado ${emp.nombre} inactivado.`);
        this.cargarDatos();
      },
      error: (err: any) => {
        this.error.set(err.error?.mensaje || 'No se pudo inactivar el empleado.');
      }
    });
  }
}
