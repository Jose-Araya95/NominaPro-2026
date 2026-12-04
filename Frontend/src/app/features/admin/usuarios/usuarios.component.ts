import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { UsuarioService } from '../../../core/services/usuario.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { CreateUsuarioDto, UpdateUsuarioDto, Usuario } from '../../../core/models/usuario.models';
import { Empleado } from '../../../core/models/empleado.models';

@Component({
  selector: 'app-usuarios',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Usuarios y Roles del Sistema</h4>
        <small class="text-muted">Control de acceso y vinculación con expedientes de empleados</small>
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
      <div class="col-lg-4">
        <div class="card border-0 shadow-sm">
          <div class="card-header bg-white fw-bold">
            {{ editingId() ? 'Editar Usuario' : 'Crear Usuario' }}
          </div>
          <div class="card-body">
            <form [formGroup]="form" (ngSubmit)="guardar()">
              <div class="mb-3">
                <label class="form-label small fw-semibold">Empleado Vinculado</label>
                <select class="form-select form-select-sm" formControlName="empleadoId">
                  <option value="" disabled>-- Seleccione un empleado --</option>
                  @for (emp of empleadosDisponibles(); track emp.id) {
                    <option [value]="emp.id">{{ emp.nombre }} ({{ emp.identificacion }})</option>
                  }
                </select>
              </div>

              <div class="mb-3">
                <label class="form-label small fw-semibold">Correo Electrónico</label>
                <input type="email" class="form-control form-control-sm" formControlName="correo" placeholder="usuario@nominapro.com" />
              </div>

              <div class="mb-3">
                <label class="form-label small fw-semibold">
                  {{ editingId() ? 'Nueva Contraseña (dejar en blanco para mantener)' : 'Contraseña' }}
                </label>
                <input type="password" class="form-control form-control-sm" formControlName="password" placeholder="Mínimo 6 caracteres" />
              </div>

              <div class="mb-3">
                <label class="form-label small fw-semibold">Rol de Acceso</label>
                <select class="form-select form-select-sm" formControlName="rol">
                  <option value="Empleado">Empleado</option>
                  <option value="Jefatura">Jefatura</option>
                  <option value="RRHHNomina">RRHHNomina</option>
                </select>
              </div>

              <div class="d-flex gap-2">
                <button type="submit" class="btn btn-primary btn-sm flex-grow-1" [disabled]="saving()">
                  {{ editingId() ? 'Actualizar Usuario' : 'Guardar Usuario' }}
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

      <!-- Tabla de Usuarios -->
      <div class="col-lg-8">
        <div class="card border-0 shadow-sm">
          <div class="card-body p-0">
            <div class="table-responsive">
              <table class="table table-hover align-middle mb-0 small">
                <thead class="table-light">
                  <tr>
                    <th>Correo</th>
                    <th>Empleado Asociado</th>
                    <th>Rol</th>
                    <th>Estado</th>
                    <th class="text-end">Acciones</th>
                  </tr>
                </thead>
                <tbody>
                  @for (usr of usuarios(); track usr.id) {
                    <tr>
                      <td class="fw-semibold">{{ usr.correo }}</td>
                      <td>{{ usr.empleadoNombre }}</td>
                      <td>
                        <span
                          class="badge"
                          [class.bg-primary]="usr.rol === 'RRHHNomina'"
                          [class.bg-warning]="usr.rol === 'Jefatura'"
                          [class.text-dark]="usr.rol === 'Jefatura'"
                          [class.bg-secondary]="usr.rol === 'Empleado'"
                        >
                          {{ usr.rol }}
                        </span>
                      </td>
                      <td>
                        <span
                          class="badge"
                          [class.bg-success]="usr.activo"
                          [class.bg-danger]="!usr.activo"
                        >
                          {{ usr.activo ? 'Activo' : 'Inactivo' }}
                        </span>
                      </td>
                      <td class="text-end">
                        <div class="d-inline-flex gap-1">
                          <button
                            type="button"
                            class="btn btn-sm btn-outline-primary"
                            title="Editar usuario"
                            (click)="editar(usr)"
                          >
                            <i class="bi bi-pencil"></i>
                          </button>
                          <button
                            type="button"
                            class="btn btn-sm"
                            [class.btn-outline-danger]="usr.activo"
                            [class.btn-outline-success]="!usr.activo"
                            [title]="usr.activo ? 'Desactivar usuario' : 'Activar usuario'"
                            [disabled]="togglingId() === usr.id"
                            (click)="cambiarEstado(usr)"
                          >
                            <i
                              class="bi"
                              [class.bi-person-x]="usr.activo"
                              [class.bi-person-check]="!usr.activo"
                            ></i>
                          </button>
                        </div>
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
export class UsuariosComponent implements OnInit {
  private fb = inject(FormBuilder);
  private usuarioService = inject(UsuarioService);
  private empleadoService = inject(EmpleadoService);

  usuarios = signal<Usuario[]>([]);
  empleados = signal<Empleado[]>([]);
  editingId = signal<string | null>(null);
  saving = signal(false);
  togglingId = signal<string | null>(null);
  mensaje = signal<string | null>(null);
  error = signal<string | null>(null);

  empleadosDisponibles = computed(() => {
    const editId = this.editingId();
    const usuarioEditando = editId
      ? this.usuarios().find((u) => u.id === editId) ?? null
      : null;

    const idsAsignados = new Set(
      this.usuarios()
        .filter((u) => u.empleadoId && u.id !== editId)
        .map((u) => u.empleadoId!)
    );

    return this.empleados().filter((emp) => {
      if (usuarioEditando?.empleadoId && emp.id === usuarioEditando.empleadoId) {
        return true;
      }
      return emp.activo && !idsAsignados.has(emp.id);
    });
  });

  form = this.fb.group({
    empleadoId: ['', Validators.required],
    correo: ['', [Validators.required, Validators.email]],
    password: [''],
    rol: ['Empleado' as 'Empleado' | 'Jefatura' | 'RRHHNomina', Validators.required]
  });

  ngOnInit(): void {
    this.cargarDatos();
  }

  cargarDatos(): void {
    this.usuarioService.getAll().subscribe((data) => this.usuarios.set(data));
    this.empleadoService.getAll().subscribe((data) => this.empleados.set(data));
  }

  editar(usr: Usuario): void {
    this.editingId.set(usr.id);
    this.form.patchValue({
      empleadoId: usr.empleadoId ?? '',
      correo: usr.correo,
      password: '',
      rol: usr.rol
    });
  }

  cancelarEdicion(): void {
    this.editingId.set(null);
    this.form.reset({
      empleadoId: '',
      correo: '',
      password: '',
      rol: 'Empleado'
    });
  }

  cambiarEstado(usr: Usuario): void {
    const nuevoEstado = !usr.activo;
    this.togglingId.set(usr.id);
    this.error.set(null);

    this.usuarioService.cambiarEstado(usr.id, nuevoEstado).subscribe({
      next: () => {
        this.togglingId.set(null);
        this.mensaje.set(
          nuevoEstado ? 'Usuario activado correctamente.' : 'Usuario desactivado correctamente.'
        );
        this.cargarDatos();
      },
      error: (err: any) => {
        this.togglingId.set(null);
        this.error.set(err.error?.mensaje || 'Error al cambiar el estado del usuario.');
      }
    });
  }

  guardar(): void {
    if (this.form.invalid) {
      this.error.set('Seleccioná un empleado, ingresá un correo válido y elegí un rol.');
      return;
    }

    const val = this.form.getRawValue();
    const id = this.editingId();

    if (!id && (!val.password || val.password.length < 6)) {
      this.error.set('La contraseña es obligatoria y debe tener al menos 6 caracteres.');
      return;
    }

    if (id && val.password && val.password.length < 6) {
      this.error.set('Si ingresás una nueva contraseña, debe tener al menos 6 caracteres.');
      return;
    }

    this.saving.set(true);
    this.error.set(null);

    let request$: Observable<unknown>;
    if (id) {
      const dto: UpdateUsuarioDto = {
        empleadoId: val.empleadoId!,
        correo: val.correo!,
        password: val.password ? val.password : null,
        rol: val.rol!
      };
      request$ = this.usuarioService.update(id, dto);
    } else {
      const dto: CreateUsuarioDto = {
        empleadoId: val.empleadoId!,
        correo: val.correo!,
        password: val.password!,
        rol: val.rol!
      };
      request$ = this.usuarioService.create(dto);
    }

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.mensaje.set(id ? 'Usuario actualizado correctamente.' : 'Usuario creado correctamente.');
        this.cancelarEdicion();
        this.cargarDatos();
      },
      error: (err: any) => {
        this.saving.set(false);
        this.error.set(err.error?.mensaje || 'Error al guardar el usuario.');
      }
    });
  }
}
