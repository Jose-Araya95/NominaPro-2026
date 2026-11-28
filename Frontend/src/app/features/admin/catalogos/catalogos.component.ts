import { Component, OnInit, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CatalogoService } from '../../../core/services/catalogo.service';
import {
  Departamento,
  Feriado,
  MotivoLiquidacion,
  ParametroLey,
  TipoHoraExtra,
  TipoPermiso
} from '../../../core/models/catalogo.models';

type CatalogoTab = 'departamentos' | 'permisos' | 'extras' | 'liquidaciones' | 'feriados' | 'ley';

@Component({
  selector: 'app-catalogos',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Catálogos y Parámetros de Ley</h4>
        <small class="text-muted">Administración centralizada de tablas base y reglas legales</small>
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

    <!-- Pestañas de navegación -->
    <ul class="nav nav-tabs mb-4">
      <li class="nav-item">
        <button class="nav-link" [class.active]="activeTab() === 'departamentos'" (click)="selectTab('departamentos')">
          Departamentos
        </button>
      </li>
      <li class="nav-item">
        <button class="nav-link" [class.active]="activeTab() === 'permisos'" (click)="selectTab('permisos')">
          Tipos de Permiso
        </button>
      </li>
      <li class="nav-item">
        <button class="nav-link" [class.active]="activeTab() === 'extras'" (click)="selectTab('extras')">
          Horas Extras
        </button>
      </li>
      <li class="nav-item">
        <button class="nav-link" [class.active]="activeTab() === 'liquidaciones'" (click)="selectTab('liquidaciones')">
          Motivos Liquidación
        </button>
      </li>
      <li class="nav-item">
        <button class="nav-link" [class.active]="activeTab() === 'feriados'" (click)="selectTab('feriados')">
          Feriados
        </button>
      </li>
      <li class="nav-item">
        <button class="nav-link" [class.active]="activeTab() === 'ley'" (click)="selectTab('ley')">
          Parámetros de Ley
        </button>
      </li>
    </ul>

    <div class="row g-4">
      <!-- Formulario de Registro / Edición -->
      <div class="col-lg-4">
        <div class="card border-0 shadow-sm">
          <div class="card-header bg-white fw-bold">
            {{ editingId() ? 'Editar Registro' : 'Nuevo Registro' }}
          </div>
          <div class="card-body">
            <form [formGroup]="form" (ngSubmit)="guardar()">
              @if (activeTab() === 'ley') {
                <div class="mb-3">
                  <label class="form-label small fw-semibold">Tipo de Parámetro</label>
                  <select class="form-select" formControlName="tipo">
                    <option value="CargaSocial">CargaSocial</option>
                    <option value="ImpuestoRenta">ImpuestoRenta</option>
                    <option value="Vacaciones">Vacaciones</option>
                    <option value="Otro">Otro</option>
                  </select>
                </div>
              }

              <div class="mb-3">
                <label class="form-label small fw-semibold">Nombre</label>
                <input type="text" class="form-control" formControlName="nombre" placeholder="Ej. Tecnología / CCSS" />
              </div>

              @if (activeTab() === 'departamentos' || activeTab() === 'permisos' || activeTab() === 'liquidaciones') {
                <div class="mb-3">
                  <label class="form-label small fw-semibold">Descripción</label>
                  <textarea class="form-control" rows="2" formControlName="descripcion"></textarea>
                </div>
              }

              @if (activeTab() === 'extras') {
                <div class="mb-3">
                  <label class="form-label small fw-semibold">Factor de Recargo (ej. 1.5 o 2.0)</label>
                  <input type="number" step="0.01" class="form-control" formControlName="recargo" />
                </div>
              }

              @if (activeTab() === 'feriados') {
                <div class="mb-3">
                  <label class="form-label small fw-semibold">Fecha</label>
                  <input type="date" class="form-control" formControlName="fecha" />
                </div>
              }

              @if (activeTab() === 'ley') {
                <div class="mb-3">
                  <label class="form-label small fw-semibold">Valor / Porcentaje (%)</label>
                  <input type="number" step="0.01" class="form-control" formControlName="valor" />
                </div>
                <div class="row g-2 mb-3">
                  <div class="col-6">
                    <label class="form-label small fw-semibold">Límite Inferior (₡)</label>
                    <input type="number" class="form-control" formControlName="limiteInferior" placeholder="Opcional" />
                  </div>
                  <div class="col-6">
                    <label class="form-label small fw-semibold">Límite Superior (₡)</label>
                    <input type="number" class="form-control" formControlName="limiteSuperior" placeholder="Opcional" />
                  </div>
                </div>
              }

              <div class="d-flex gap-2">
                <button type="submit" class="btn btn-primary flex-grow-1" [disabled]="saving()">
                  {{ editingId() ? 'Actualizar' : 'Guardar' }}
                </button>
                @if (editingId()) {
                  <button type="button" class="btn btn-outline-secondary" (click)="cancelarEdicion()">
                    Cancelar
                  </button>
                }
              </div>
            </form>
          </div>
        </div>
      </div>

      <!-- Tabla de Registros -->
      <div class="col-lg-8">
        <div class="card border-0 shadow-sm">
          <div class="card-body p-0">
            <div class="table-responsive">
              <table class="table table-hover align-middle mb-0">
                <thead class="table-light">
                  <tr>
                    @if (activeTab() === 'ley') { <th>Tipo</th> }
                    <th>Nombre</th>
                    @if (activeTab() === 'departamentos' || activeTab() === 'permisos' || activeTab() === 'liquidaciones') {
                      <th>Descripción</th>
                    }
                    @if (activeTab() === 'extras') { <th>Recargo</th> }
                    @if (activeTab() === 'feriados') { <th>Fecha</th> }
                    @if (activeTab() === 'ley') {
                      <th>Valor</th>
                      <th>Tramo (₡)</th>
                    }
                    <th class="text-end">Acciones</th>
                  </tr>
                </thead>
                <tbody>
                  @if (activeTab() === 'departamentos') {
                    @for (item of departamentos(); track item.id) {
                      <tr>
                        <td class="fw-semibold">{{ item.nombre }}</td>
                        <td class="text-muted small">{{ item.descripcion }}</td>
                        <td class="text-end">
                          <button class="btn btn-sm btn-outline-primary" (click)="editar(item)">
                            <i class="bi bi-pencil"></i>
                          </button>
                        </td>
                      </tr>
                    }
                  }

                  @if (activeTab() === 'permisos') {
                    @for (item of tiposPermiso(); track item.id) {
                      <tr>
                        <td class="fw-semibold">{{ item.nombre }}</td>
                        <td class="text-muted small">{{ item.descripcion }}</td>
                        <td class="text-end">
                          <button class="btn btn-sm btn-outline-primary" (click)="editar(item)">
                            <i class="bi bi-pencil"></i>
                          </button>
                        </td>
                      </tr>
                    }
                  }

                  @if (activeTab() === 'extras') {
                    @for (item of tiposHoraExtra(); track item.id) {
                      <tr>
                        <td class="fw-semibold">{{ item.nombre }}</td>
                        <td><span class="badge bg-secondary">{{ item.recargo }}x</span></td>
                        <td class="text-end">
                          <button class="btn btn-sm btn-outline-primary" (click)="editar(item)">
                            <i class="bi bi-pencil"></i>
                          </button>
                        </td>
                      </tr>
                    }
                  }

                  @if (activeTab() === 'liquidaciones') {
                    @for (item of motivosLiquidacion(); track item.id) {
                      <tr>
                        <td class="fw-semibold">{{ item.nombre }}</td>
                        <td class="text-muted small">{{ item.descripcion }}</td>
                        <td class="text-end">
                          <button class="btn btn-sm btn-outline-primary" (click)="editar(item)">
                            <i class="bi bi-pencil"></i>
                          </button>
                        </td>
                      </tr>
                    }
                  }

                  @if (activeTab() === 'feriados') {
                    @for (item of feriados(); track item.id) {
                      <tr>
                        <td class="fw-semibold">{{ item.nombre }}</td>
                        <td>{{ item.fecha | date:'dd/MM/yyyy':'UTC' }}</td>
                        <td class="text-end">
                          <button class="btn btn-sm btn-outline-primary" (click)="editar(item)">
                            <i class="bi bi-pencil"></i>
                          </button>
                        </td>
                      </tr>
                    }
                  }

                  @if (activeTab() === 'ley') {
                    @for (item of parametrosLey(); track item.id) {
                      <tr>
                        <td><span class="badge bg-info text-dark">{{ item.tipo }}</span></td>
                        <td class="fw-semibold">{{ item.nombre }}</td>
                        <td>{{ item.valor }}</td>
                        <td class="small text-muted">
                          @if (item.limiteInferior !== null || item.limiteSuperior !== null) {
                            {{ item.limiteInferior | number }} - {{ item.limiteSuperior ? (item.limiteSuperior | number) : 'En adelante' }}
                          } @else {
                            N/A
                          }
                        </td>
                        <td class="text-end">
                          <button class="btn btn-sm btn-outline-primary" (click)="editar(item)">
                            <i class="bi bi-pencil"></i>
                          </button>
                        </td>
                      </tr>
                    }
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
export class CatalogosComponent implements OnInit {
  private fb = inject(FormBuilder);
  private catalogoService = inject(CatalogoService);

  activeTab = signal<CatalogoTab>('departamentos');
  editingId = signal<string | null>(null);
  saving = signal(false);
  mensaje = signal<string | null>(null);
  error = signal<string | null>(null);

  departamentos = signal<Departamento[]>([]);
  tiposPermiso = signal<TipoPermiso[]>([]);
  tiposHoraExtra = signal<TipoHoraExtra[]>([]);
  motivosLiquidacion = signal<MotivoLiquidacion[]>([]);
  feriados = signal<Feriado[]>([]);
  parametrosLey = signal<ParametroLey[]>([]);

  form = this.fb.group({
    tipo: ['CargaSocial'],
    nombre: ['', Validators.required],
    descripcion: [''],
    recargo: [1.5],
    fecha: [''],
    valor: [0],
    limiteInferior: [null as number | null],
    limiteSuperior: [null as number | null]
  });

  ngOnInit(): void {
    this.cargarTodo();
  }

  cargarTodo(): void {
    this.catalogoService.getDepartamentos().subscribe((d) => this.departamentos.set(d));
    this.catalogoService.getTiposPermiso().subscribe((d) => this.tiposPermiso.set(d));
    this.catalogoService.getTiposHoraExtra().subscribe((d) => this.tiposHoraExtra.set(d));
    this.catalogoService.getMotivosLiquidacion().subscribe((d) => this.motivosLiquidacion.set(d));
    this.catalogoService.getFeriados().subscribe((d) => this.feriados.set(d));
    this.catalogoService.getParametrosLey().subscribe((d) => this.parametrosLey.set(d));
  }

  selectTab(tab: CatalogoTab): void {
    this.activeTab.set(tab);
    this.cancelarEdicion();
    this.mensaje.set(null);
    this.error.set(null);
  }

  editar(item: any): void {
    this.editingId.set(item.id);
    this.form.patchValue({
      tipo: item.tipo ?? 'CargaSocial',
      nombre: item.nombre ?? '',
      descripcion: item.descripcion ?? '',
      recargo: item.recargo ?? 1.5,
      fecha: item.fecha ? item.fecha.substring(0, 10) : '',
      valor: item.valor ?? 0,
      limiteInferior: item.limiteInferior ?? null,
      limiteSuperior: item.limiteSuperior ?? null
    });
  }

  cancelarEdicion(): void {
    this.editingId.set(null);
    this.form.reset({
      tipo: 'CargaSocial',
      nombre: '',
      descripcion: '',
      recargo: 1.5,
      fecha: '',
      valor: 0,
      limiteInferior: null,
      limiteSuperior: null
    });
  }

  guardar(): void {
    if (this.form.invalid) {
      this.error.set('El nombre es obligatorio.');
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    const val = this.form.getRawValue();
    const id = this.editingId();
    const tab = this.activeTab();

    let request$: Observable<unknown>;

    if (tab === 'departamentos') {
      const dto = { nombre: val.nombre!, descripcion: val.descripcion || '' };
      request$ = id
        ? this.catalogoService.updateDepartamento(id, dto)
        : this.catalogoService.createDepartamento(dto);
    } else if (tab === 'permisos') {
      const dto = { nombre: val.nombre!, descripcion: val.descripcion || '' };
      request$ = id
        ? this.catalogoService.updateTipoPermiso(id, dto)
        : this.catalogoService.createTipoPermiso(dto);
    } else if (tab === 'extras') {
      const dto = { nombre: val.nombre!, recargo: Number(val.recargo) };
      request$ = id
        ? this.catalogoService.updateTipoHoraExtra(id, dto)
        : this.catalogoService.createTipoHoraExtra(dto);
    } else if (tab === 'liquidaciones') {
      const dto = { nombre: val.nombre!, descripcion: val.descripcion || '' };
      request$ = id
        ? this.catalogoService.updateMotivoLiquidacion(id, dto)
        : this.catalogoService.createMotivoLiquidacion(dto);
    } else if (tab === 'feriados') {
      if (!val.fecha) {
        this.saving.set(false);
        this.error.set('Seleccioná la fecha del feriado.');
        return;
      }
      const dto = { nombre: val.nombre!, fecha: val.fecha };
      request$ = id
        ? this.catalogoService.updateFeriado(id, dto)
        : this.catalogoService.createFeriado(dto);
    } else {
      const dto: ParametroLey = {
        tipo: val.tipo!,
        nombre: val.nombre!,
        valor: Number(val.valor),
        limiteInferior: val.limiteInferior !== null && val.limiteInferior !== undefined ? Number(val.limiteInferior) : null,
        limiteSuperior: val.limiteSuperior !== null && val.limiteSuperior !== undefined ? Number(val.limiteSuperior) : null
      };
      request$ = id
        ? this.catalogoService.updateParametroLey(id, dto)
        : this.catalogoService.createParametroLey(dto);
    }

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.mensaje.set(id ? 'Registro actualizado correctamente.' : 'Registro creado correctamente.');
        this.cancelarEdicion();
        this.cargarTodo();
      },
      error: (err: any) => {
        this.saving.set(false);
        this.error.set(err.error?.mensaje || 'Ocurrió un error al guardar el registro.');
      }
    });
  }
}
